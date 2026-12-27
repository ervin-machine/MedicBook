namespace MediBook.Model.SearchObjects;

/// <summary>
/// Zajednicki parametri pretrage za sve liste. Salju se kao query string:
/// GET /api/countries?fts=bos&amp;page=1&amp;pageSize=20
/// </summary>
public class BaseSearchObject
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    /// <summary>Tekst pretrage (full-text search); svaki servis sam odlucuje po kojim poljima trazi.</summary>
    public string? FTS { get; set; }

    /// <summary>Broj stranice, pocinje od 1.</summary>
    public int? Page { get; set; }

    public int? PageSize { get; set; }

    /// <summary>Vrati sve zapise bez paginacije (npr. za dropdown na formi).</summary>
    public bool RetrieveAll { get; set; }

    public int GetPage() => Page is null or < 1 ? 1 : Page.Value;

    public int GetPageSize() => Math.Clamp(PageSize ?? DefaultPageSize, 1, MaxPageSize);
}
