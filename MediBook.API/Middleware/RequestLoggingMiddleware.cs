using System.Diagnostics;
using System.Security.Claims;

namespace MediBook.API.Middleware;

/// <summary>
/// Otvara log scope za svaki zahtjev (TraceId, UserId, metoda, putanja), pa svaka
/// log poruka nastala tokom zahtjeva, i u servisima, nosi te podatke.
/// Na kraju loguje status i trajanje. Iz loga se tako moze pratiti jedan zahtjev od pocetka do kraja.
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var scope = new Dictionary<string, object>
        {
            ["TraceId"] = context.TraceIdentifier,
            ["UserId"] = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonimni",
            ["Method"] = context.Request.Method,
            ["Path"] = context.Request.Path.Value ?? string.Empty
        };

        using (_logger.BeginScope(scope))
        {
            var stopwatch = Stopwatch.StartNew();
            try
            {
                await _next(context);
                _logger.LogInformation(
                    "{Method} {Path}{Query} -> {StatusCode} za {ElapsedMs} ms",
                    context.Request.Method, context.Request.Path, context.Request.QueryString,
                    context.Response.StatusCode, stopwatch.ElapsedMilliseconds);
            }
            catch
            {
                // Status jos nije postavljen; ExceptionMiddleware ce ga postaviti i logovati detalje.
                _logger.LogWarning(
                    "{Method} {Path}{Query} prekinut greskom nakon {ElapsedMs} ms",
                    context.Request.Method, context.Request.Path, context.Request.QueryString, stopwatch.ElapsedMilliseconds);
                throw;
            }
        }
    }
}
