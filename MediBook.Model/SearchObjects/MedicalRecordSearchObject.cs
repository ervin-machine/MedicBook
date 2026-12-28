namespace MediBook.Model.SearchObjects;

/// <summary>FTS trazi po dijagnozi i nalazu (T-060: pretraga historije pacijenta).</summary>
public class MedicalRecordSearchObject : BaseSearchObject
{
    public int? PatientId { get; set; }
    public int? DoctorId { get; set; }
}