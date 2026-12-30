using MapsterMapper;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.BaseServices;
using MedicBook.Services.Database;
using MedicBook.Services.Database.Entities;
using MedicBook.Services.Interfaces;

namespace MediBook.Services.AppointmentStatuses;

/// <summary>
/// Interfejs nudi samo citanje i izmjenu. Insert i Delete postoje u baznoj klasi,
/// ali ih kontroler ne moze pozvati jer nisu u interfejsu.
/// </summary>
public interface IAppointmentStatusService : IService<AppointmentStatusResponse, AppointmentStatusSearchObject>
{
    Task<AppointmentStatusResponse> UpdateAsync(int id, AppointmentStatusUpdateRequest request, CancellationToken ct = default);
}

public class AppointmentStatusService
    : BaseCRUDService<AppointmentStatusResponse, AppointmentStatusSearchObject, AppointmentStatus,
                      AppointmentStatusUpdateRequest, AppointmentStatusUpdateRequest>,
      IAppointmentStatusService
{
    public AppointmentStatusService(MediBookDbContext context, IMapper mapper) : base(context, mapper)
    {
    }

    protected override string EntityDisplayName => "Status";

    // Redoslijed po Id-u = redoslijed toka: Na cekanju, Potvrden, Otkazan, Zavrsen.
    protected override IQueryable<AppointmentStatus> ApplyOrdering(IQueryable<AppointmentStatus> query) => query.OrderBy(x => x.Id);

    protected override Task BeforeUpdateAsync(AppointmentStatusUpdateRequest request, AppointmentStatus entity, CancellationToken ct)
    {
        entity.Name = entity.Name.Trim();
        entity.ColorHex = entity.ColorHex.ToUpperInvariant();
        return EnsureUniqueAsync(x => x.Name == entity.Name && x.Id != entity.Id,
                                 "name", "Status s tim nazivom već postoji.", ct);
    }
}