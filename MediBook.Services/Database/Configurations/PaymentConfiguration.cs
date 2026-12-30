using MedicBook.Services.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediBook.Services.Database.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", t =>
            t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0"));
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Amount).HasPrecision(10, 2);
        builder.Property(x => x.Currency).IsRequired().HasMaxLength(3);
        builder.Property(x => x.StripePaymentIntentId).IsRequired().HasMaxLength(100);
        builder.Property(x => x.StripeRefundId).HasMaxLength(100);
        builder.Property(x => x.FailureMessage).HasMaxLength(500);

        builder.HasOne(x => x.Appointment)
            .WithMany(a => a.Payments)
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Webhook trazi placanje po Stripe Id-u; unique sprjecava dupli zapis istog intenta.
        builder.HasIndex(x => x.StripePaymentIntentId).IsUnique();
        builder.HasIndex(x => x.AppointmentId);
    }
}