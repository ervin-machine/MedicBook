using MedicBook.Services.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediBook.Services.Database.Configurations;

public class DoctorScheduleConfiguration : IEntityTypeConfiguration<DoctorSchedule>
{
    public void Configure(EntityTypeBuilder<DoctorSchedule> builder)
    {
        builder.ToTable("DoctorSchedules", t =>
        {
            t.HasCheckConstraint("CK_DoctorSchedules_TimeRange", "[StartTime] < [EndTime]");
            t.HasCheckConstraint("CK_DoctorSchedules_SlotDuration", "[SlotDurationMinutes] BETWEEN 5 AND 240");
        });
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.Schedules)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        // Slobodni termini (T-043) uvijek traze raspored jednog doktora za jedan dan.
        builder.HasIndex(x => new { x.DoctorId, x.DayOfWeek });
    }
}