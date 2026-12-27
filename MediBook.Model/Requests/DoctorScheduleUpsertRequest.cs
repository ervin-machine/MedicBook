using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

public class DoctorScheduleUpsertRequest
{
    [Required(ErrorMessage = "Dan je obavezan.")]
    public DayOfWeek? DayOfWeek { get; set; }

    /// <summary>Format "08:00" ili "08:00:00".</summary>
    [Required(ErrorMessage = "Početak je obavezan.")]
    public TimeOnly? StartTime { get; set; }

    [Required(ErrorMessage = "Kraj je obavezan.")]
    public TimeOnly? EndTime { get; set; }

    [Required(ErrorMessage = "Trajanje termina je obavezno.")]
    [Range(5, 240, ErrorMessage = "Trajanje termina mora biti između 5 i 240 minuta.")]
    public int? SlotDurationMinutes { get; set; }
}