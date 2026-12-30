namespace MediBook.Model.Responses;

/// <summary>Sve sto flutter_stripe PaymentSheet treba za jednokratno placanje.</summary>
public class PaymentIntentResponse
{
    public int PaymentId { get; set; }
    public int AppointmentId { get; set; }

    /// <summary>pi_..._secret_...: PaymentSheet ga koristi da potvrdi placanje direktno sa Stripeom.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>pk_test_...: javni kljuc, smije biti u aplikaciji.</summary>
    public string PublishableKey { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
}