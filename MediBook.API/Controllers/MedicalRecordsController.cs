using MediBook.Model.Constants;
using MediBook.Model.Requests;
using MediBook.Model.Responses;
using MediBook.Model.SearchObjects;
using MediBook.Services.MedicalRecords;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>
/// Citanje: svaki prijavljeni korisnik, servis filtrira po vlasnistvu.
/// Unos, izmjena i brisanje: samo doktor (servis jos provjerava da je autor).
/// </summary>
public class MedicalRecordsController
    : BaseCRUDController<MedicalRecordResponse, MedicalRecordSearchObject, MedicalRecordInsertRequest, MedicalRecordUpdateRequest>
{
    public MedicalRecordsController(IMedicalRecordService service) : base(service)
    {
    }

    [Authorize(Roles = Roles.Doctor)]
    public override Task<ActionResult<MedicalRecordResponse>> Insert([FromBody] MedicalRecordInsertRequest request, CancellationToken ct)
        => base.Insert(request, ct);

    [Authorize(Roles = Roles.Doctor)]
    public override Task<MedicalRecordResponse> Update(int id, [FromBody] MedicalRecordUpdateRequest request, CancellationToken ct)
        => base.Update(id, request, ct);

    [Authorize(Roles = Roles.Doctor)]
    public override Task<IActionResult> Delete(int id, CancellationToken ct)
        => base.Delete(id, ct);
}