using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;

namespace MediBook.Services.Interfaces;

/// <summary>Citanje: lista s pretragom i paginacijom + jedan zapis po Id-u.</summary>
public interface IService<TModel, in TSearch>
    where TSearch : BaseSearchObject
{
    Task<PagedResult<TModel>> GetAsync(TSearch search, CancellationToken ct = default);
    Task<TModel> GetByIdAsync(int id, CancellationToken ct = default);
}

/// <summary>Citanje + dodavanje, izmjena i brisanje.</summary>
public interface ICRUDService<TModel, in TSearch, in TInsert, in TUpdate> : IService<TModel, TSearch>
    where TSearch : BaseSearchObject
{
    Task<TModel> InsertAsync(TInsert request, CancellationToken ct = default);
    Task<TModel> UpdateAsync(int id, TUpdate request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
