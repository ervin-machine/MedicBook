namespace MediBook.Model.Responses;

/// <summary>
/// Jedinstven format svake greske koju API vraca, da bi Flutter aplikacije
/// mogle na jednom mjestu prikazati poruku (i greske po polju na formama).
/// </summary>
public class ErrorResponse
{
    public string Message { get; init; } = string.Empty;

    /// <summary>Greske po polju, npr. { "name": ["Naziv je obavezan."] }. Null ako ih nema.</summary>
    public IDictionary<string, string[]>? Errors { get; init; }

    /// <summary>Id zahtjeva; isti stoji u logu, pa se greska moze pronaci i reproducirati.</summary>
    public string? TraceId { get; set; }
}
