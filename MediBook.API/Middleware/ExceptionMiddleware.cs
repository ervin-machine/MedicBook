using System.Security.Claims;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Responses;

namespace MediBook.API.Middleware;

/// <summary>
/// Hvata svaku gresku i pretvara je u ErrorResponse s odgovarajucim HTTP kodom.
/// - RequestValidationException -> 400 s greskama po polju
/// - NotFoundException          -> 404
/// - UserException              -> 400 s porukom za korisnika
/// - sve ostalo                 -> 500, bez stack trace-a prema klijentu (stack trace ide u log)
/// </summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        // Redoslijed je bitan: specificnije klase nasljeduju UserException.
        var (statusCode, response) = exception switch
        {
            RequestValidationException e => (StatusCodes.Status400BadRequest, new ErrorResponse { Message = e.Message, Errors = e.Errors }),
            NotFoundException e => (StatusCodes.Status404NotFound, new ErrorResponse { Message = e.Message }),
            UnauthorizedException e => (StatusCodes.Status401Unauthorized, new ErrorResponse { Message = e.Message }),
            ForbiddenException e => (StatusCodes.Status403Forbidden, new ErrorResponse { Message = e.Message }),
            ConflictException e => (StatusCodes.Status409Conflict, new ErrorResponse { Message = e.Message }),
            UserException e => (StatusCodes.Status400BadRequest, new ErrorResponse { Message = e.Message }),
            _ => (StatusCodes.Status500InternalServerError, new ErrorResponse { Message = "Došlo je do neočekivane greške. Pokušajte ponovo." })
        };
        response.TraceId = context.TraceIdentifier;

        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonimni";

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            // Puni exception (sa stack trace-om) samo u log.
            _logger.LogError(exception,
                "Neobradena greska za {Method} {Path}{Query} | TraceId {TraceId} | UserId {UserId}",
                context.Request.Method, context.Request.Path, context.Request.QueryString, context.TraceIdentifier, userId);
        }
        else
        {
            _logger.LogWarning(
                "Poslovna greska {StatusCode} za {Method} {Path}: {Message} | TraceId {TraceId} | UserId {UserId}",
                statusCode, context.Request.Method, context.Request.Path, exception.Message, context.TraceIdentifier, userId);
        }

        if (context.Response.HasStarted)
        {
            // Odgovor je vec djelimicno poslan; ne mozemo ga vise promijeniti.
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(response);
    }
}
