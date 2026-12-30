using MedicBook.Model.Enums;

namespace MediBook.Model.SearchObjects;

/// <summary>Filteri desktop liste (doktor, datum, status) i mobilne liste (status, nadolazeci/prosli).</summary>
public class AppointmentSearchObject : BaseSearchObject
{
    public int? DoctorId { get; set; }
    public int? PatientId { get; set; }
    public AppointmentStatusEnum? Status { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }

    /// <summary>true: samo buduci (najblizi prvi); false: samo prosli (najnoviji prvi); null: svi.</summary>
    public bool? Upcoming { get; set; }
}