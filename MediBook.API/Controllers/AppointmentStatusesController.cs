using MedicBook.Model.Constants;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.AppointmentStatuses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>
/// GET: svaki prijavljeni korisnik (fallback policy); objema aplikacijama trebaju nazivi i boje.
/// PUT: samo admin, i to samo naziv i boja. POST i DELETE ne postoje.
/// </summary>
public class AppointmentStatusesController : BaseController<AppointmentStatusResponse, AppointmentStatusSearchObject>
{
    private readonly IAppointmentStatusService _service;

    public AppointmentStatusesController(IAppointmentStatusService service) : base(service)
    {
        _service = service;
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public Task<AppointmentStatusResponse> Update(int id, [FromBody] AppointmentStatusUpdateRequest request, CancellationToken ct)
        => _service.UpdateAsync(id, request, ct);
}