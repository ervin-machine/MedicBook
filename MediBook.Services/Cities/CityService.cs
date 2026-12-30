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

namespace MediBook.Services.Cities;

public interface ICityService
    : ICRUDService<CityResponse, CitySearchObject, CityUpsertRequest, CityUpsertRequest>
    {
    }

public class CityService
    : BaseCRUDService<CityResponse, CitySearchObject, City, CityUpsertRequest, CityUpsertRequest>,
    ICityService
{
    public CityService(MediBookDbContext context, IMapper mapper) : base(context, mapper)
    {
    }

    protected override string EntityDisplayName => "Grad";

    protected override IQueryable<City> AddInclude(IQueryable<City> query) => query.Include(x => x.Country);

    protected override IQueryable<City> AddFilter(CitySearchObject search, IQueryable<City> query)
    {
        if (!string.IsNullOrWhiteSpace(search.FTS))
        {
            query = query.Where(x => x.Name.Contains(search.FTS));
        }
        if (search.CountryId is not null)
        {
            query = query.Where(x => x.CountryId  == search.CountryId);
        }

        return query;
    }

    protected override IQueryable<City> ApplyOrdering(IQueryable<City> query) => query.OrderBy(x => x.Name);

    protected override Task BeforeInsertAsync(CityUpsertRequest request, City entity, CancellationToken ct)
        => ValidateAsync(entity, ct);

    protected override Task BeforeUpdateAsync(CityUpsertRequest request, City entity, CancellationToken ct)
        => ValidateAsync(entity, ct);

    private async Task ValidateAsync(City entity, CancellationToken ct)
    {
        entity.Name = entity.Name.Trim();

        if (!await Context.Countries.AnyAsync(c => c.Id == entity.CountryId, ct))
        {
            throw new RequestValidationException("countryId", "Odabrana država ne postoji.");
        }

        await EnsureUniqueAsync(
            x => x.CountryId == entity.CountryId && x.Name == entity.Name && x.Id != entity.Id,
            "name", "Grad s tim nazivom već postoji u odabranoj državi.", ct);
    }

    protected override async Task BeforeDeleteAsync(City entity, CancellationToken ct)
    {
        var doctors = await Context.Doctors.CountAsync(d => d.CityId == entity.Id, ct);
        var patients = await Context.Patients.CountAsync(p => p.CityId == entity.Id, ct);

        if (doctors + patients > 0)
        {
            throw new UserException($"Grad se koristi kod {doctors} doktora i {patients} pacijenata i ne može se obrisati.");
        }
    }
}
