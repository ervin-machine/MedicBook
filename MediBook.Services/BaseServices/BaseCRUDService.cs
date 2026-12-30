using System.Linq.Expressions;
using MapsterMapper;
using MedicBook.Model.Exceptions;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Database;
using MedicBook.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.BaseServices;

public abstract class BaseCRUDService<TModel, TSearch, TDbEntity, TInsert, TUpdate>
    : BaseService<TModel, TSearch, TDbEntity>, ICRUDService<TModel, TSearch, TInsert, TUpdate>
    where TSearch : BaseSearchObject
    where TDbEntity : class, IEntity
{
    private const int ForeignKeyViolation = 547;

    protected BaseCRUDService(MediBookDbContext context, IMapper mapper) : base(context, mapper)
    {
    }

    public virtual async Task<TModel> InsertAsync(TInsert request, CancellationToken ct = default)
    {
        var entity = Mapper.Map<TDbEntity>(request!);
        await BeforeInsertAsync(request, entity, ct);

        Context.Set<TDbEntity>().Add(entity);
        await Context.SaveChangesAsync(ct);

        // Ponovo ucitaj s AddInclude, da odgovor sadrzi i povezane podatke (npr. naziv drzave uz grad).
        return await GetByIdAsync(entity.Id, ct);
    }

    public virtual async Task<TModel> UpdateAsync(int id, TUpdate request, CancellationToken ct = default)
    {
        var entity = await Context.Set<TDbEntity>().FindAsync(new object[] { id }, ct)
            ?? throw new NotFoundException($"{EntityDisplayName} s Id {id} ne postoji.");

        Mapper.Map(request!, entity);
        await BeforeUpdateAsync(request, entity, ct);

        await Context.SaveChangesAsync(ct);

        return await GetByIdAsync(entity.Id, ct);
    }

    public virtual async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await Context.Set<TDbEntity>().FindAsync(new object[] { id }, ct)
            ?? throw new NotFoundException($"{EntityDisplayName} s Id {id} ne postoji.");

        await BeforeDeleteAsync(entity, ct);

        Context.Set<TDbEntity>().Remove(entity);
        try
        {
            await Context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: ForeignKeyViolation })
        {
            throw new UserException($"{EntityDisplayName} se koristi u drugim zapisima i ne može se obrisati.");
        }
    }

    protected virtual Task BeforeInsertAsync(TInsert request, TDbEntity entity, CancellationToken ct) => Task.CompletedTask;

    protected virtual Task BeforeUpdateAsync(TUpdate request, TDbEntity entity, CancellationToken ct) => Task.CompletedTask;

    protected virtual Task BeforeDeleteAsync(TDbEntity entity, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Baca validacijsku gresku za dato polje ako postoji zapis koji zadovoljava uslov.</summary>
    protected async Task EnsureUniqueAsync(Expression<Func<TDbEntity, bool>> duplicate, string field, string message, CancellationToken ct)
    {
        if (await Context.Set<TDbEntity>().AnyAsync(duplicate, ct))
        {
            throw new RequestValidationException(field, message);
        }
    }
}