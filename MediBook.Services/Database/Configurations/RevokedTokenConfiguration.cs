using MedicBook.Services.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediBook.Services.Database.Configurations;

public class RevokedTokenConfiguration : IEntityTypeConfiguration<RevokedToken>
{
    public void Configure(EntityTypeBuilder<RevokedToken> builder)
    {
        builder.ToTable("RevokedTokens");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Jti).IsRequired().HasMaxLength(100);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Provjerava se na SVAKOM zahtjevu, pa mora biti indeksirano.
        builder.HasIndex(x => x.Jti).IsUnique();
        builder.HasIndex(x => x.ExpiresAt);   // ciscenje isteklih
    }
}