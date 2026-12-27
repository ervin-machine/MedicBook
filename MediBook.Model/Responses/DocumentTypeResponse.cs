namespace MediBook.Model.Responses;

public class DocumentTypeResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsIdentityDocument { get; set; }
}