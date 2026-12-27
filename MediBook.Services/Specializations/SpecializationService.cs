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

namespace MediBook.Services.Specializations;

public interface ISpecializationService
    : ICRUDService<SpecializationResponse, SpecializationSearchObject, SpecializationUpsertRequest, SpecializationUpsertRequest>
{
}

public class SpecializationService
    : BaseCRUDService<SpecializationResponse, SpecializationSearchObject, Specialization, SpecializationUpsertRequest, SpecializationUpsertRequest>,
      ISpecializationService
{
    public SpecializationService(MediBookDbContext context, IMapper mapper) : base(context, mapper)
    {
    }

    protected override string EntityDisplayName => "Specijalizacija";

    protected override IQueryable<Specialization> AddFilter(SpecializationSearchObject search, IQueryable<Specialization> query)
    {
        if (!string.IsNullOrWhiteSpace(search.FTS))
        {
            query = query.Where(x => x.Name.Contains(search.FTS));
        }
        return query;
    }

    protected override IQueryable<Specialization> ApplyOrdering(IQueryable<Specialization> query) => query.OrderBy(x => x.Name);

    protected override Task BeforeInsertAsync(SpecializationUpsertRequest request, Specialization entity, CancellationToken ct)
        => NormalizeAndValidateAsync(entity, ct);

    protected override Task BeforeUpdateAsync(SpecializationUpsertRequest request, Specialization entity, CancellationToken ct)
        => NormalizeAndValidateAsync(entity, ct);

    private async Task NormalizeAndValidateAsync(Specialization entity, CancellationToken ct)
    {
        entity.Name = entity.Name.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();
        entity.Keywords = NormalizeKeywords(entity.Keywords);

        await EnsureUniqueAsync(
            x => x.Name == entity.Name && x.Id != entity.Id,
            "name", "Specijalizacija s tim nazivom već postoji.", ct);
    }

    /// <summary>
    /// " Srce,PRITISAK , srce,, EKG " -> "srce, pritisak, ekg"
    /// Mala slova, bez praznih i ponovljenih rijeci: TF-IDF tako "Srce" i "srce" broji kao istu rijec.
    /// </summary>
    private static string? NormalizeKeywords(string? keywords)
    {
        if (string.IsNullOrWhiteSpace(keywords))
        {
            return null;
        }

        var words = keywords
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(w => w.ToLowerInvariant())
            .Distinct();

        var result = string.Join(", ", words);
        return result.Length == 0 ? null : result;
    }

    protected override async Task BeforeDeleteAsync(Specialization entity, CancellationToken ct)
    {
        var doctors = await Context.Doctors.CountAsync(d => d.SpecializationId == entity.Id, ct);
        if (doctors > 0)
        {
            throw new UserException($"Specijalizaciju ima {doctors} doktora i ne može se obrisati.");
        }
    }
}