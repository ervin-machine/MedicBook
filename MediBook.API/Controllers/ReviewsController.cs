using MedicBook.Model.Constants;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>Citanje: svi prijavljeni. Ocjenjivanje: pacijent. Brisanje: admin (moderacija).</summary>
public class ReviewsController : BaseController<ReviewResponse, ReviewSearchObject>
{
    private readonly IReviewService _service;

    public ReviewsController(IReviewService service) : base(service)
    {
        _service = service;
    }

    [HttpPost]
    [Authorize(Roles = Roles.Patient)]
    public async Task<ActionResult<ReviewResponse>> Create([FromBody] ReviewInsertRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}