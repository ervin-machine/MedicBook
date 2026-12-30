using MedicBook.Services.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediBook.Services.Database.Configurations;

public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors", t =>
        {
            t.HasCheckConstraint("CK_Doctors_ConsultationPrice", "[ConsultationPrice] >= 0");
            t.HasCheckConstraint("CK_Doctors_AvgRating", "[AvgRating] BETWEEN 0 AND 5");
        });
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OfficeAddress).HasMaxLength(200);
        builder.Property(x => x.Biography).HasMaxLength(2000);
        builder.Property(x => x.ConsultationPrice).HasPrecision(10, 2);
        builder.Property(x => x.AvgRating).HasPrecision(3, 2);
        builder.Property(x => x.ImageContentType).HasMaxLength(50);

        builder.HasOne(x => x.User)
            .WithOne(u => u.Doctor)
            .HasForeignKey<Doctor>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => x.UserId).IsUnique();

        builder.HasOne(x => x.Specialization)
            .WithMany()
            .HasForeignKey(x => x.SpecializationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.City)
            .WithMany()
            .HasForeignKey(x => x.CityId)
            .OnDelete(DeleteBehavior.Restrict);

        // Najcesci filteri u pretrazi doktora (T-040).
        builder.HasIndex(x => x.SpecializationId);
        builder.HasIndex(x => x.CityId);
    }
}