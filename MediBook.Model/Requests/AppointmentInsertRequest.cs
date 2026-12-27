using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>
/// Pacijent ne salje svoj Id (dolazi iz tokena) ni cijenu (uzima se od doktora).
/// StartTime je lokalno vrijeme ordinacije, BEZ "Z" na kraju: "2027-01-04T09:00:00".
/// </summary>
public class AppointmentInsertRequest
{
    [Required(ErrorMessage = "Doktor je obavezan.")]
    public int? DoctorId { get; set; }

    [Required(ErrorMessage = "Termin je obavezan.")]
    public DateTime? StartTime { get; set; }

    [Required(ErrorMessage = "Razlog posjete je obavezan.")]
    [MaxLength(500, ErrorMessage = "Razlog može imati najviše 500 znakova.")]
    public string Reason { get; set; } = string.Empty;
}