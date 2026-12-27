namespace MediBook.Services.Database.Entities;

public class RevokedToken : IEntity
{
    public int Id { get; set; }

    /// <summary>JWT ID (jti claim) odjavljenog tokena.</summary>
    public string Jti { get; set; } = string.Empty;

    public int UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    /// <summary>Kad token ionako istekne; nakon toga red se moze obrisati.</summary>
    public DateTime ExpiresAt { get; set; }
    public DateTime RevokedAt { get; set; } = DateTime.UtcNow;
}