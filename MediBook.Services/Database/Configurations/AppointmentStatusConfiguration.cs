using MedicBook.Model.Enums;
using MedicBook.Services.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediBook.Services.Database.Configurations;

public class AppointmentStatusConfiguration : IEntityTypeConfiguration<AppointmentStatus>
{
    public void Configure(EntityTypeBuilder<AppointmentStatus> builder)
    {
        builder.ToTable("AppointmentStatuses");
        builder.HasKey(x => x.Id);

        // Id ne generise baza: mora odgovarati vrijednostima enuma.
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Code).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ColorHex).IsRequired().HasMaxLength(7);
        builder.HasIndex(x => x.Code).IsUnique();

        builder.HasData(
            new AppointmentStatus { Id = (int)AppointmentStatusEnum.Pending,   Code = "Pending",   Name = "Na čekanju", ColorHex = "#F59E0B" },
            new AppointmentStatus { Id = (int)AppointmentStatusEnum.Confirmed, Code = "Confirmed", Name = "Potvrđen",   ColorHex = "#3B82F6" },
            new AppointmentStatus { Id = (int)AppointmentStatusEnum.Cancelled, Code = "Cancelled", Name = "Otkazan",    ColorHex = "#EF4444" },
            new AppointmentStatus { Id = (int)AppointmentStatusEnum.Completed, Code = "Completed", Name = "Završen",    ColorHex = "#10B981" });
    }
}