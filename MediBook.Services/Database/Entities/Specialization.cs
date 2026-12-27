namespace MediBook.Services.Database.Entities;

public class Specialization : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// Kljucne rijeci odvojene zarezom, npr. "srce, pritisak, EKG, aritmija".
    /// Ulaz za TF-IDF u content-based recommenderu (E10, pitanje P-07).
    /// </summary>
    public string? Keywords { get; set; }
}