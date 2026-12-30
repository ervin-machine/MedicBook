using MapsterMapper;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.BaseServices;
using MedicBook.Services.Database;
using MedicBook.Services.Database.Entities;
using MedicBook.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.BloodTypes;

public interface IBloodTypeService
    : ICRUDService<BloodTypeResponse, BloodTypeSearchObject, BloodTypeUpsertRequest, BloodTypeUpsertRequest>
{
}

public class BloodTypeService
    : BaseCRUDService<BloodTypeResponse, BloodTypeSearchObject, BloodType, BloodTypeUpsertRequest, BloodTypeUpsertRequest>,
      IBloodTypeService
{
    public BloodTypeService(MediBookDbContext context, IMapper mapper) : base(context, mapper)
    {
    }

    protected override string EntityDisplayName => "Krvna grupa";

    protected override IQueryable<BloodType> AddFilter(BloodTypeSearchObject search, IQueryable<BloodType> query)
    {
        if (!string.IsNullOrWhiteSpace(search.FTS))
        {
            query = query.Where(x => x.Name.Contains(search.FTS));
        }
        return query;
    }

    protected override IQueryable<BloodType> ApplyOrdering(IQueryable<BloodType> query) => query.OrderBy(x => x.Name);

    protected override Task BeforeInsertAsync(BloodTypeUpsertRequest request, BloodType entity, CancellationToken ct)
        => ValidateAsync(entity, ct);

    protected override Task BeforeUpdateAsync(BloodTypeUpsertRequest request, BloodType entity, CancellationToken ct)
        => ValidateAsync(entity, ct);

    private Task ValidateAsync(BloodType entity, CancellationToken ct)
    {
        entity.Name = entity.Name.Trim().ToUpperInvariant();
        return EnsureUniqueAsync(x => x.Name == entity.Name && x.Id != entity.Id,
                                 "name", "Ta krvna grupa već postoji.", ct);
    }

    protected override async Task BeforeDeleteAsync(BloodType entity, CancellationToken ct)
    {
        var patients = await Context.Patients.CountAsync(p => p.BloodTypeId == entity.Id, ct);
        if (patients > 0)
        {
            throw new UserException($"Krvnu grupu ima {patients} pacijenata i ne može se obrisati.");
        }
    }
}