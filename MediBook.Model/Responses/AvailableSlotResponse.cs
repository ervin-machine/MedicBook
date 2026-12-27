namespace MediBook.Model.Responses;

/// <summary>Slobodan termin. Vrijeme je lokalno vrijeme ordinacije.</summary>
public class AvailableSlotResponse
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}