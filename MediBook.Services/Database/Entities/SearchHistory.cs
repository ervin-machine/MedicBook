namespace MediBook.Services.Database.Entities;

/// <summary>Signal za recommender (T-100): sta je pacijent trazio, cak i kad nije nista zakazao.</summary>
public class SearchHistory : IEntity
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public string? SearchTerm { get; set; }

    public int? SpecializationId { get; set; }
    public Specialization? Specialization { get; set; }

    public int? CityId { get; set; }
    public City? City { get; set; }

    public DateTime SearchedAt { get; set; } = DateTime.UtcNow;
}