using MediBook.Model.Constants;
using MediBook.Model.Requests;
using MediBook.Model.Responses;
using MediBook.Model.SearchObjects;
using MediBook.Services.Prescriptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

public class PrescriptionsController : BaseController<PrescriptionResponse, PrescriptionSearchObject>
{
    private readonly IPrescriptionService _service;

    public PrescriptionsController(IPrescriptionService service) : base(service)
    {
        _service = service;
    }

    [HttpPost]
    [Authorize(Roles = Roles.Doctor)]
    public async Task<ActionResult<PrescriptionResponse>> Create([FromBody] PrescriptionInsertRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }
}