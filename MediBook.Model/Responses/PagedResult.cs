namespace MediBook.Model.Responses;

/// <summary>
/// Odgovor svake liste: stavke trenutne stranice + ukupan broj zapisa
/// (potreban za paginaciju na desktopu i infinite scroll na mobilnoj).
/// </summary>
public class PagedResult<T>
{
    public List<T> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}
