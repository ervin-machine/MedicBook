using MedicBook.Model.Constants;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Doctors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>
/// GET lista i detalji: svaki prijavljeni korisnik (fallback policy).
/// Dodavanje, izmjena, brisanje i upload slike: samo admin.
/// Slika: javna, da je Flutter moze ucitati obicnim Image.network bez tokena.
/// </summary>
public class DoctorsController
    : BaseCRUDController<DoctorResponse, DoctorSearchObject, DoctorInsertRequest, DoctorUpdateRequest>
{
    private readonly IDoctorService _doctorService;

    public DoctorsController(IDoctorService service) : base(service)
    {
        _doctorService = service;
    }

    [Authorize(Roles = Roles.Admin)]
    public override Task<ActionResult<DoctorResponse>> Insert([FromBody] DoctorInsertRequest request, CancellationToken ct)
        => base.Insert(request, ct);

    [Authorize(Roles = Roles.Admin)]
    public override Task<DoctorResponse> Update(int id, [FromBody] DoctorUpdateRequest request, CancellationToken ct)
        => base.Update(id, request, ct);

    [Authorize(Roles = Roles.Admin)]
    public override Task<IActionResult> Delete(int id, CancellationToken ct)
        => base.Delete(id, ct);

    [AllowAnonymous]
    [HttpGet("{id:int}/image")]
    public async Task<IActionResult> GetImage(int id, CancellationToken ct)
    {
        var image = await _doctorService.GetImageAsync(id, ct);
        return File(image.Data, image.ContentType);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:int}/image")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(int id, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            throw new RequestValidationException("file", "Odaberite sliku.");
        }

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, ct);
        await _doctorService.SetImageAsync(id, stream.ToArray(), ct);

        return NoContent();
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:int}/image")]
    public async Task<IActionResult> DeleteImage(int id, CancellationToken ct)
    {
        await _doctorService.DeleteImageAsync(id, ct);
        return NoContent();
    }
}