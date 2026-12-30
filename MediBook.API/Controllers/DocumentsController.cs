using MedicBook.API.Models;
using MedicBook.Model.Constants;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>
/// Sve rute traze prijavu (fallback policy); servis provjerava pristup po pacijentu.
/// Za razliku od slike doktora, preuzimanje NIJE anonimno: to su medicinski podaci.
/// </summary>
public class DocumentsController : BaseController<DocumentResponse, DocumentSearchObject>
{
    private readonly IDocumentService _service;

    public DocumentsController(IDocumentService service) : base(service)
    {
        _service = service;
    }

    [HttpPost]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<ActionResult<DocumentResponse>> Upload([FromForm] DocumentUploadForm form, CancellationToken ct)
    {
        if (form.File is null || form.File.Length == 0)
        {
            throw new RequestValidationException("file", "Odaberite fajl.");
        }

        using var stream = new MemoryStream();
        await form.File.CopyToAsync(stream, ct);

        var created = await _service.UploadAsync(form, stream.ToArray(), form.File.FileName, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var file = await _service.DownloadAsync(id, ct);
        return File(file.Data, file.ContentType, file.FileName);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPut("{id:int}/verification")]
    [Authorize(Roles = Roles.Admin)]
    public Task<DocumentResponse> SetVerification(int id, [FromBody] DocumentVerificationRequest request, CancellationToken ct)
        => _service.SetVerificationAsync(id, request.Status!.Value, ct);
}