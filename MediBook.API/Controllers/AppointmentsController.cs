using MedicBook.Model.Constants;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>
/// Lista i detalji: svaki prijavljeni korisnik, ali servis filtrira po vlasnistvu.
/// Zakazivanje: samo pacijent (mobilna).
/// Promjene statusa i otkazivanje dolaze u E5, dio 2.
/// </summary>
[ApiController]
[Route("api/appointments")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _service;
    private const string AdminOrDoctor = Roles.Admin + "," + Roles.Doctor;

    public AppointmentsController(IAppointmentService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<PagedResult<AppointmentResponse>> Get([FromQuery] AppointmentSearchObject search, CancellationToken ct)
        => _service.GetAsync(search, ct);

    [HttpGet("{id:int}")]
    public Task<AppointmentDetailsResponse> GetDetails(int id, CancellationToken ct)
        => _service.GetDetailsAsync(id, ct);

    [HttpPost]
    [Authorize(Roles = Roles.Patient)]
    public async Task<ActionResult<AppointmentDetailsResponse>> Create([FromBody] AppointmentInsertRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }
    
    [HttpPost("{id:int}/confirm")]
    [Authorize(Roles = AdminOrDoctor)]
    public Task<AppointmentDetailsResponse> Confirm(int id, CancellationToken ct)
        => _service.ConfirmAsync(id, ct);

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = AdminOrDoctor)]
    public Task<AppointmentDetailsResponse> Reject(int id, [FromBody] RejectAppointmentRequest request, CancellationToken ct)
        => _service.RejectAsync(id, request.Reason, ct);

    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = AdminOrDoctor)]
    public Task<AppointmentDetailsResponse> Complete(int id, CancellationToken ct)
        => _service.CompleteAsync(id, ct);

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Roles.Patient)]
    public Task<AppointmentDetailsResponse> Cancel(int id, [FromBody] CancelAppointmentRequest? request, CancellationToken ct)
        => _service.CancelByPatientAsync(id, request?.Reason, ct);
}