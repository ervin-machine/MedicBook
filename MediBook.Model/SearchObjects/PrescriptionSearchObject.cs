namespace MediBook.Model.SearchObjects;

public class PrescriptionSearchObject : BaseSearchObject
{
    public int? PatientId { get; set; }
    public int? DoctorId { get; set; }
    public int? MedicalRecordId { get; set; }
}