using MapsterMapper;
using MediBook.Model.Exceptions;
using MediBook.Model.Requests;
using MediBook.Model.Responses;
using MediBook.Model.SearchObjects;
using MediBook.Services.BaseServices;
using MediBook.Services.Database;
using MediBook.Services.Database.Entities;
using MediBook.Services.Interfaces;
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