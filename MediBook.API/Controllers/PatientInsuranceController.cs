using MedicBook.Model.Constants;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.PatientInsurances;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>Citanje: pacijent, doktor koji ga lijeci, admin. Izmjene: pacijent (svoje) i admin.</summary>
public class PatientInsurancesController
    : BaseCRUDController<PatientInsuranceResponse, PatientInsuranceSearchObject, PatientInsuranceInsertRequest, PatientInsuranceUpdateRequest>
{
    private const string PatientOrAdmin = Roles.Patient + "," + Roles.Admin;

    public PatientInsurancesController(IPatientInsuranceService service) : base(service)
    {
    }

    [Authorize(Roles = PatientOrAdmin)]
    public override Task<ActionResult<PatientInsuranceResponse>> Insert([FromBody] PatientInsuranceInsertRequest request, CancellationToken ct)
        => base.Insert(request, ct);

    [Authorize(Roles = PatientOrAdmin)]
    public override Task<PatientInsuranceResponse> Update(int id, [FromBody] PatientInsuranceUpdateRequest request, CancellationToken ct)
        => base.Update(id, request, ct);

    [Authorize(Roles = PatientOrAdmin)]
    public override Task<IActionResult> Delete(int id, CancellationToken ct)
        => base.Delete(id, ct);
}