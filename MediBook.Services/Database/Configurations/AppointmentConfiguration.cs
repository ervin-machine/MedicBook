using MedicBook.Model.Enums;
using MedicBook.Services.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediBook.Services.Database.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments", t =>
        {
            t.HasCheckConstraint("CK_Appointments_TimeRange", "[StartTime] < [EndTime]");
            t.HasCheckConstraint("CK_Appointments_Price", "[Price] >= 0");
        });
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Reason).IsRequired().HasMaxLength(500);
        builder.Property(x => x.CancellationReason).HasMaxLength(500);
        builder.Property(x => x.Price).HasPrecision(10, 2);
        builder.Property<byte[]>("RowVersion").IsRowVersion();

        builder.HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Status)
            .WithMany()
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        // Zastita od dvostruke rezervacije (T-051) na nivou baze:
        // isti doktor ne moze imati dva AKTIVNA termina s istim pocetkom.
        var activeStatuses = $"{(int)AppointmentStatusEnum.Pending}, {(int)AppointmentStatusEnum.Confirmed}";
        builder.HasIndex(x => new { x.DoctorId, x.StartTime })
            .IsUnique()
            .HasFilter($"[StatusId] IN ({activeStatuses})")
            .HasDatabaseName("UX_Appointments_Doctor_ActiveSlot");

        // Indeksi za najcesce upite.
        builder.HasIndex(x => x.PatientId);                          // "moji pregledi"
        builder.HasIndex(x => x.StatusId);                           // filter po statusu
        builder.HasIndex(x => new { x.StatusId, x.ReminderSent, x.StartTime }); // podsjetnici
    }
}