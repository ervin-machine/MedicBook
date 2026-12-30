using MedicBook.Services.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediBook.Services.Database.Configurations;

public class PatientInsuranceConfiguration : IEntityTypeConfiguration<PatientInsurance>
{
    public void Configure(EntityTypeBuilder<PatientInsurance> builder)
    {
        builder.ToTable("PatientInsurances", t =>
            t.HasCheckConstraint("CK_PatientInsurances_Validity", "[ValidFrom] IS NULL OR [ValidFrom] <= [ValidUntil]"));
        builder.HasKey(x => x.Id);

        builder.Property(x => x.InsuranceProvider).IsRequired().HasMaxLength(150);
        builder.Property(x => x.PolicyNumber).IsRequired().HasMaxLength(50);

        builder.HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.PatientId, x.PolicyNumber }).IsUnique();
    }
}