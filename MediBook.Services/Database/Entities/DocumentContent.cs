namespace MediBook.Services.Database.Entities;

/// <summary>Bajtovi fajla. Primarni kljuc je ujedno FK na Document (dijele isti Id).</summary>
public class DocumentContent
{
    public int DocumentId { get; set; }
    public Document Document { get; set; } = null!;

    public byte[] Data { get; set; } = [];
}