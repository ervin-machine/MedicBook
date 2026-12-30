using MedicBook.Services.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediBook.Services.Database.Configurations;

public class MedicalRecordConfiguration : IEntityTypeConfiguration<MedicalRecord>
{
    public void Configure(EntityTypeBuilder<MedicalRecord> builder)
    {
        builder.ToTable("MedicalRecords");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Diagnosis).IsRequired().HasMaxLength(500);
        builder.Property(x => x.Findings).HasMaxLength(4000);
        builder.Property(x => x.Therapy).HasMaxLength(2000);

        builder.HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Najvise jedan zapis po pregledu.
        builder.HasOne(x => x.Appointment)
            .WithOne(a => a.MedicalRecord)
            .HasForeignKey<MedicalRecord>(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Historija pacijenta, najnovije prvo (T-060, T-152).
        builder.HasIndex(x => new { x.PatientId, x.CreatedAt });
    }
}