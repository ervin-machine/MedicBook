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

namespace MediBook.Services.Countries;

public interface ICountryService
    : ICRUDService<CountryResponse, CountrySearchObject, CountryUpsertRequest, CountryUpsertRequest>
{
}

/// <summary>
/// Primjer kako izgleda konkretan servis: nasljeduje bazni CRUD i dodaje
/// samo ono sto je specificno za drzave (pretraga, sortiranje, jedinstven naziv).
/// </summary>
public class CountryService
    : BaseCRUDService<CountryResponse, CountrySearchObject, Country, CountryUpsertRequest, CountryUpsertRequest>,
      ICountryService
{
    public CountryService(MediBookDbContext context, IMapper mapper) : base(context, mapper)
    {
    }

    protected override string EntityDisplayName => "Država";

    protected override IQueryable<Country> AddFilter(CountrySearchObject search, IQueryable<Country> query)
    {
        if (!string.IsNullOrWhiteSpace(search.FTS))
        {
            query = query.Where(x => x.Name.Contains(search.FTS));
        }
        return query;
    }

    protected override IQueryable<Country> ApplyOrdering(IQueryable<Country> query) => query.OrderBy(x => x.Name);

    protected override Task BeforeInsertAsync(CountryUpsertRequest request, Country entity, CancellationToken ct)
        => NormalizeAndCheckUniqueAsync(entity, ct);

    protected override Task BeforeUpdateAsync(CountryUpsertRequest request, Country entity, CancellationToken ct)
        => NormalizeAndCheckUniqueAsync(entity, ct);

    protected override async Task BeforeDeleteAsync(Country entity, CancellationToken ct)
    {
        var cityCount = await Context.Cities.CountAsync(c => c.CountryId == entity.Id, ct);
        if (cityCount > 0) {
            throw new UserException($"Država ima {cityCount} gradova i ne može se obrisati. Prvo obrišite njene gradove.");
        }
    }

    private async Task NormalizeAndCheckUniqueAsync(Country entity, CancellationToken ct)
    {
        entity.Name = entity.Name.Trim();

        var exists = await Context.Countries.AnyAsync(x => x.Name == entity.Name && x.Id != entity.Id, ct);
        if (exists)
        {
            throw new RequestValidationException(nameof(CountryUpsertRequest.Name), "Država s tim nazivom već postoji.");
        }
    }
}
