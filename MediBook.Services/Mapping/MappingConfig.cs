using Mapster;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Services.Database.Entities;
using MedicBook.Model.Enums;

namespace MediBook.Services.Mapping;

/// <summary>
/// Pravila mapiranja koja Mapster ne moze sam pogoditi.
/// Polja s istim imenom mapiraju se automatski, pa ovdje ide samo ono sto odstupa.
/// </summary>
public class MappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Id se nikad ne preuzima iz requesta, nego iz rute (PUT /api/countries/5).
        config.NewConfig<CountryUpsertRequest, Country>()
            .Ignore(dest => dest.Id);

        // Ime, email i telefon su na korisniku (Users), a ne na doktoru.
        config.NewConfig<Doctor, DoctorResponse>()
            .Map(dest => dest.FirstName, src => src.User.FirstName)
            .Map(dest => dest.LastName, src => src.User.LastName)
            .Map(dest => dest.UserName, src => src.User.UserName)
            .Map(dest => dest.Email, src => src.User.Email)
            .Map(dest => dest.PhoneNumber, src => src.User.PhoneNumber)
            .Map(dest => dest.HasImage, src => src.Image != null);
        
        // Termini
        // StatusCode, StatusName i StatusColorHex Mapster popuni sam (Status.Code, Status.Name, Status.ColorHex).
        config.NewConfig<Appointment, AppointmentResponse>()
            .Map(dest => dest.PatientName, src => src.Patient.User.FirstName + " " + src.Patient.User.LastName)
            .Map(dest => dest.DoctorName, src => src.Doctor.User.FirstName + " " + src.Doctor.User.LastName)
            .Map(dest => dest.SpecializationName, src => src.Doctor.Specialization.Name)
            .Map(dest => dest.HasReview, src => src.Review != null)
            .Map(dest => dest.HasMedicalRecord, src => src.MedicalRecord != null);

        config.NewConfig<Appointment, AppointmentDetailsResponse>()
            .Inherits<Appointment, AppointmentResponse>()
            .Map(dest => dest.DoctorOfficeAddress, src => src.Doctor.OfficeAddress)
            .Map(dest => dest.DoctorCityName, src => src.Doctor.City.Name)
            .Map(dest => dest.MedicalRecordId, src => src.MedicalRecord != null ? src.MedicalRecord.Id : (int?)null)
            .Map(dest => dest.PaymentStatus,
                 src => src.Payments.OrderByDescending(p => p.CreatedAt).Select(p => (PaymentStatus?)p.Status).FirstOrDefault())
            .Map(dest => dest.PaymentFailureMessage,
                 src => src.Payments.OrderByDescending(p => p.CreatedAt).Select(p => p.FailureMessage).FirstOrDefault())
            .Map(dest => dest.History, src => src.StatusHistory.OrderBy(h => h.ChangedAt));

        // OldStatusName, NewStatusName i NewStatusColorHex: flattening iz OldStatus/NewStatus.
        config.NewConfig<AppointmentStatusHistory, AppointmentStatusHistoryResponse>()
            .Map(dest => dest.ChangedByName,
                 src => src.ChangedByUser != null ? src.ChangedByUser.FirstName + " " + src.ChangedByUser.LastName : null);
        
        // ---- Medicinski zapisi i recepti ----
        config.NewConfig<MedicalRecord, MedicalRecordResponse>()
            .Map(dest => dest.PatientName, src => src.Patient.User.FirstName + " " + src.Patient.User.LastName)
            .Map(dest => dest.DoctorName, src => src.Doctor.User.FirstName + " " + src.Doctor.User.LastName)
            .Map(dest => dest.SpecializationName, src => src.Doctor.Specialization.Name)
            .Map(dest => dest.AppointmentStartTime, src => src.Appointment != null ? src.Appointment.StartTime : (DateTime?)null)
            .Map(dest => dest.PrescriptionCount, src => src.Prescriptions.Count);

        // Items se mapiraju sami: PrescriptionItem -> PrescriptionItemResponse imaju ista imena polja.
        config.NewConfig<Prescription, PrescriptionResponse>()
            .Map(dest => dest.PatientName, src => src.Patient.User.FirstName + " " + src.Patient.User.LastName)
            .Map(dest => dest.DoctorName, src => src.Doctor.User.FirstName + " " + src.Doctor.User.LastName);
    
    
        // ---- Dokumenti ----
        // DocumentTypeName: flattening (DocumentType.Name). Sadrzaj fajla (Content) se NE dira.
        config.NewConfig<Document, DocumentResponse>()
            .Map(dest => dest.PatientName, src => src.Patient.User.FirstName + " " + src.Patient.User.LastName)
            .Map(dest => dest.IsIdentityDocument, src => src.DocumentType.IsIdentityDocument)
            .Map(dest => dest.UploadedByName, src => src.UploadedByUser.FirstName + " " + src.UploadedByUser.LastName)
            .Map(dest => dest.VerifiedByName,
                 src => src.VerifiedByUser != null ? src.VerifiedByUser.FirstName + " " + src.VerifiedByUser.LastName : null);
        
        config.NewConfig<PatientInsurance, PatientInsuranceResponse>()
            .Map(dest => dest.PatientName, src => src.Patient.User.FirstName + " " + src.Patient.User.LastName);

        // ---- Recenzije ----
        config.NewConfig<Review, ReviewResponse>()
            .Map(dest => dest.DoctorName, src => src.Doctor.User.FirstName + " " + src.Doctor.User.LastName)
            .Map(dest => dest.PatientDisplayName,
                 src => src.Patient.User.FirstName + " " + src.Patient.User.LastName.Substring(0, 1) + ".");
    }
}
