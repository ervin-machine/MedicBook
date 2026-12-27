namespace MediBook.Model.Enums;

public enum PaymentStatus
{
    /// <summary>PaymentIntent kreiran, ceka se potvrda od Stripea (webhook).</summary>
    Pending = 1,
    Paid = 2,
    Failed = 3,
    Refunded = 4
}