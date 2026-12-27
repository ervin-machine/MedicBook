namespace MediBook.Services.Database.Entities;

public class DocumentType : IEntity
{
    public int Id { get; set; }

    /// <summary>Nalaz, RTG snimak, EKG, Licna karta...</summary>
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsIdentityDocument { get; set; }
}