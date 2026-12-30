using MapsterMapper;
using MedicBook.Model.Constants;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Auth;
using MedicBook.Services.BaseServices;
using MedicBook.Services.Database;
using MedicBook.Services.Database.Entities;
using MedicBook.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.PatientInsurances;

public interface IPatientInsuranceService
    : ICRUDService<PatientInsuranceResponse, PatientInsuranceSearchObject, PatientInsuranceInsertRequest, PatientInsuranceUpdateRequest>
{
}

public class PatientInsuranceService
    : BaseCRUDService<PatientInsuranceResponse, PatientInsuranceSearchObject, PatientInsurance,
                      PatientInsuranceInsertRequest, PatientInsuranceUpdateRequest>,
      IPatientInsuranceService
{
    private readonly ICurrentUser _currentUser;
    private readonly IPatientAccessService _patientAccess;

    public PatientInsuranceService(MediBookDbContext context, IMapper mapper,
                                   ICurrentUser currentUser, IPatientAccessService patientAccess)
        : base(context, mapper)
    {
        _currentUser = currentUser;
        _patientAccess = patientAccess;
    }

    protected override string EntityDisplayName => "Osiguranje";

    protected override IQueryable<PatientInsurance> AddFilter(PatientInsuranceSearchObject search, IQueryable<PatientInsurance> query)
    {
        if (_currentUser.IsInRole(Roles.Patient))
        {
            var patientId = _currentUser.PatientId;
            query = query.Where(i => i.PatientId == patientId);
        }
        else if (_currentUser.IsInRole(Roles.Doctor))
        {
            var doctorId = _currentUser.DoctorId;
            query = query.Where(i => Context.Appointments.Any(a => a.DoctorId == doctorId && a.PatientId == i.PatientId));
        }

        if (search.PatientId is not null)
        {
            query = query.Where(i => i.PatientId == search.PatientId);
        }
        return query;
    }

    protected override IQueryable<PatientInsurance> ApplyOrdering(IQueryable<PatientInsurance> query) =>
        query.OrderByDescending(i => i.ValidUntil);

    public override async Task<PatientInsuranceResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var item = await base.GetByIdAsync(id, ct);
        await _patientAccess.EnsureCanViewPatientAsync(item.PatientId, ct);
        return item;
    }

    protected override async Task BeforeInsertAsync(PatientInsuranceInsertRequest request, PatientInsurance entity, CancellationToken ct)
    {
        if (_currentUser.IsInRole(Roles.Patient))
        {
            entity.PatientId = _currentUser.PatientId!.Value;
        }
        else if (_currentUser.IsInRole(Roles.Admin))
        {
            if (request.PatientId is null || !await Context.Patients.AnyAsync(p => p.Id == request.PatientId, ct))
            {
                throw new RequestValidationException("patientId", "Odaberite postojećeg pacijenta.");
            }
            entity.PatientId = request.PatientId.Value;
        }
        else
        {
            throw new ForbiddenException("Osiguranje unosi pacijent ili administrator.");
        }

        await ValidateAsync(entity, ct);
    }

    protected override async Task BeforeUpdateAsync(PatientInsuranceUpdateRequest request, PatientInsurance entity, CancellationToken ct)
    {
        EnsureCanManage(entity.PatientId);
        await ValidateAsync(entity, ct);
    }

    protected override Task BeforeDeleteAsync(PatientInsurance entity, CancellationToken ct)
    {
        EnsureCanManage(entity.PatientId);
        return Task.CompletedTask;
    }

    private async Task ValidateAsync(PatientInsurance entity, CancellationToken ct)
    {
        entity.InsuranceProvider = entity.InsuranceProvider.Trim();
        entity.PolicyNumber = entity.PolicyNumber.Trim().ToUpperInvariant();

        if (entity.ValidFrom is not null && entity.ValidFrom > entity.ValidUntil)
        {
            throw new RequestValidationException("validUntil", "Datum završetka mora biti nakon datuma početka.");
        }

        await EnsureUniqueAsync(
            x => x.PatientId == entity.PatientId && x.PolicyNumber == entity.PolicyNumber && x.Id != entity.Id,
            "policyNumber", "Ova polica je već unesena.", ct);
    }

    private void EnsureCanManage(int patientId)
    {
        if (_currentUser.IsInRole(Roles.Admin))
        {
            return;
        }
        if (_currentUser.IsInRole(Roles.Patient) && _currentUser.PatientId == patientId)
        {
            return;
        }
        throw new ForbiddenException("Možete mijenjati samo svoje podatke o osiguranju.");
    }
}