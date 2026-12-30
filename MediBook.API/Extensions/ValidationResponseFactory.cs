using MedicBook.Model.Responses;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Extensions;

/// <summary>
/// Kad request ne prode atribute ([Required], [MaxLength]...), ASP.NET po defaultu vraca
/// svoj ProblemDetails format. Ovdje ga zamjenjujemo nasim ErrorResponse-om,
/// da bi sve greske API-ja imale isti oblik.
/// </summary>
public static class ValidationResponseFactory
{
    public static IActionResult Create(ActionContext context)
    {
        var errors = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .ToDictionary(
                entry => ToCamelCase(entry.Key),
                entry => entry.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

        return new BadRequestObjectResult(new ErrorResponse
        {
            Message = "Podaci nisu ispravni.",
            Errors = errors,
            TraceId = context.HttpContext.TraceIdentifier
        });
    }

    private static string ToCamelCase(string key) =>
        string.IsNullOrEmpty(key) ? key : char.ToLowerInvariant(key[0]) + key[1..];
}
