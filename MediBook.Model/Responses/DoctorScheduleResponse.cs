namespace MediBook.Model.Responses;

public class DoctorScheduleResponse
{
    public int Id { get; set; }
    public int DoctorId { get; set; }

    /// <summary>U JSON-u kao tekst: "Monday", "Tuesday"... (JsonStringEnumConverter iz E2).</summary>
    public DayOfWeek DayOfWeek { get; set; }

    /// <summary>U JSON-u kao "08:00:00".</summary>
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int SlotDurationMinutes { get; set; }

    /// <summary>Koliko termina stane u interval; desktop ga prikazuje uz raspored.</summary>
    public int SlotCount => (int)(EndTime - StartTime).TotalMinutes / Math.Max(SlotDurationMinutes, 1);
}