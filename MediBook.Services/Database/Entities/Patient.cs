namespace MediBook.Services.Database.Entities;

public class Patient : IEntity
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public DateOnly DateOfBirth { get; set; }
    public string? Address { get; set; }

    public int CityId { get; set; }
    public City City { get; set; } = null!;

    public int? BloodTypeId { get; set; }
    public BloodType? BloodType { get; set; }

    public byte[]? Image { get; set; }
    public string? ImageContentType { get; set; }
}