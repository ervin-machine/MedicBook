using MedicBook.Model.Constants;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Services.Doctors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>
/// Sve rute su ugnijezdjene pod doktora: /api/doctors/{doctorId}/...
/// Citanje: svaki prijavljeni korisnik (mobilna prikazuje radno vrijeme na profilu doktora, T-144).
/// Izmjene: admin i doktor; servis jos provjerava da doktor mijenja samo svoje.
/// </summary>
[ApiController]
[Route("api/doctors/{doctorId:int}")]
public class DoctorSchedulesController : ControllerBase
{
    private const string AdminOrDoctor = Roles.Admin + "," + Roles.Doctor;

    private readonly IDoctorScheduleService _service;

    public DoctorSchedulesController(IDoctorScheduleService service)
    {
        _service = service;
    }

    [HttpGet("schedules")]
    public Task<List<DoctorScheduleResponse>> GetSchedules(int doctorId, CancellationToken ct)
        => _service.GetForDoctorAsync(doctorId, ct);

    [HttpPost("schedules")]
    [Authorize(Roles = AdminOrDoctor)]
    public async Task<ActionResult<DoctorScheduleResponse>> InsertSchedule(int doctorId, [FromBody] DoctorScheduleUpsertRequest request, CancellationToken ct)
    {
        var created = await _service.InsertAsync(doctorId, request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("schedules/{scheduleId:int}")]
    [Authorize(Roles = AdminOrDoctor)]
    public Task<DoctorScheduleResponse> UpdateSchedule(int doctorId, int scheduleId, [FromBody] DoctorScheduleUpsertRequest request, CancellationToken ct)
        => _service.UpdateAsync(doctorId, scheduleId, request, ct);

    [HttpDelete("schedules/{scheduleId:int}")]
    [Authorize(Roles = AdminOrDoctor)]
    public async Task<IActionResult> DeleteSchedule(int doctorId, int scheduleId, CancellationToken ct)
    {
        await _service.DeleteAsync(doctorId, scheduleId, ct);
        return NoContent();
    }

    /// <summary>GET /api/doctors/1/available-slots?date=2027-01-15</summary>
    [HttpGet("available-slots")]
    public Task<List<AvailableSlotResponse>> GetAvailableSlots(int doctorId, [FromQuery] DateOnly? date, CancellationToken ct)
    {
        if (date is null)
        {
            throw new RequestValidationException("date", "Datum je obavezan (format YYYY-MM-DD).");
        }
        return _service.GetAvailableSlotsAsync(doctorId, date.Value, ct);
    }
}