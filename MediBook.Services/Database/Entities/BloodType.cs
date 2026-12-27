namespace MediBook.Services.Database.Entities;

public class BloodType : IEntity
{
    public int Id { get; set; }

    /// <summary>A+, A-, B+, B-, AB+, AB-, 0+, 0-</summary>
    public string Name { get; set; } = string.Empty;
}