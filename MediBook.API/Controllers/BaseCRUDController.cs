using MedicBook.Model.SearchObjects;
using MedicBook.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>
/// Bazni CRUD kontroler: dodaje POST, PUT i DELETE na bazni kontroler za citanje.
/// Referentne tabele (drzave, gradovi, specijalizacije...) su tako po jedna kratka klasa.
/// </summary>
public abstract class BaseCRUDController<TModel, TSearch, TInsert, TUpdate> : BaseController<TModel, TSearch>
    where TSearch : BaseSearchObject
{
    protected new readonly ICRUDService<TModel, TSearch, TInsert, TUpdate> Service;

    protected BaseCRUDController(ICRUDService<TModel, TSearch, TInsert, TUpdate> service) : base(service)
    {
        Service = service;
    }

    [HttpPost]
    public virtual async Task<ActionResult<TModel>> Insert([FromBody] TInsert request, CancellationToken ct)
    {
        var created = await Service.InsertAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:int}")]
    public virtual Task<TModel> Update(int id, [FromBody] TUpdate request, CancellationToken ct)
        => Service.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    public virtual async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await Service.DeleteAsync(id, ct);
        return NoContent();
    }
}
