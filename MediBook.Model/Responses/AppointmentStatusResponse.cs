namespace MediBook.Model.Responses;

public class AppointmentStatusResponse
{
    public int Id { get; set; }

    /// <summary>Sistemski kod (Pending, Confirmed...). Klijent po njemu odlucuje logiku, a ne po nazivu.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string ColorHex { get; set; } = string.Empty;
}