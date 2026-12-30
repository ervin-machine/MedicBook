using Mapster;
using MapsterMapper;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Database;
using MedicBook.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.BaseServices;

public abstract class BaseService<TModel, TSearch, TDbEntity> : IService<TModel, TSearch>
    where TSearch : BaseSearchObject
    where TDbEntity : class, IEntity
{
    protected readonly MediBookDbContext Context;
    protected readonly IMapper Mapper;

    protected BaseService(MediBookDbContext context, IMapper mapper)
    {
        Context = context;
        Mapper = mapper;
    }

    protected virtual string EntityDisplayName => typeof(TDbEntity).Name;

    public virtual async Task<PagedResult<TModel>> GetAsync(TSearch search, CancellationToken ct = default)
    {
        var query = Context.Set<TDbEntity>().AsNoTracking();
        query = AddInclude(query);
        query = AddFilter(search, query);

        var totalCount = await query.CountAsync(ct);

        query = ApplyOrdering(search, query);

        var page = search.GetPage();
        var pageSize = search.GetPageSize();
        if (!search.RetrieveAll)
        {
            query = query.Skip((page - 1) * pageSize).Take(pageSize);
        }

        // Projekcija: SQL SELECT samo kolona koje TModel treba (nema ucitavanja slika i sl.).
        var items = await query.ProjectToType<TModel>(Mapper.Config).ToListAsync(ct);

        return new PagedResult<TModel>
        {
            Items = items,
            TotalCount = totalCount,
            Page = search.RetrieveAll ? 1 : page,
            PageSize = search.RetrieveAll ? totalCount : pageSize
        };
    }

    public virtual async Task<TModel> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var item = await AddInclude(Context.Set<TDbEntity>().AsNoTracking())
            .Where(x => x.Id == id)
            .ProjectToType<TModel>(Mapper.Config)
            .FirstOrDefaultAsync(ct);

        if (item is null)
        {
            throw new NotFoundException($"{EntityDisplayName} s Id {id} ne postoji.");
        }

        return item;
    }

    protected virtual IQueryable<TDbEntity> AddFilter(TSearch search, IQueryable<TDbEntity> query) => query;

    protected virtual IQueryable<TDbEntity> AddInclude(IQueryable<TDbEntity> query) => query;

    /// <summary>Sortiranje koje zavisi od parametara pretrage (npr. "po ocjeni"). Default poziva verziju bez parametara.</summary>
    protected virtual IQueryable<TDbEntity> ApplyOrdering(TSearch search, IQueryable<TDbEntity> query) => ApplyOrdering(query);

    protected virtual IQueryable<TDbEntity> ApplyOrdering(IQueryable<TDbEntity> query) => query.OrderBy(x => x.Id);
}