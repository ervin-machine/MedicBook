namespace MediBook.Services.Database.Entities;

public class Doctor : IEntity
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public int SpecializationId { get; set; }
    public Specialization Specialization { get; set; } = null!;

    public int CityId { get; set; }
    public City City { get; set; } = null!;

    /// <summary>Adresa ordinacije, ide u email potvrde termina.</summary>
    public string? OfficeAddress { get; set; }

    public string? Biography { get; set; }
    public decimal ConsultationPrice { get; set; }

    /// <summary>Prosjecna ocjena i broj recenzija; azuriraju se pri svakoj novoj recenziji (T-080).</summary>
    public decimal AvgRating { get; set; }
    public int ReviewCount { get; set; }

    /// <summary>Soft delete (P-13): obrisan doktor ostaje u historiji pregleda i izvjestajima.</summary>
    public bool IsDeleted { get; set; }

    public byte[]? Image { get; set; }
    public string? ImageContentType { get; set; }

    public ICollection<DoctorSchedule> Schedules { get; set; } = new List<DoctorSchedule>();
}