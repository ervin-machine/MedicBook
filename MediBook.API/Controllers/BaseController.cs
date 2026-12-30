using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>
/// Bazni kontroler za citanje: GET lista i GET po Id-u.
/// Abstraktan je, pa ga ASP.NET ne registruje sam; rute dobija tek konkretan kontroler.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public abstract class BaseController<TModel, TSearch> : ControllerBase
    where TSearch : BaseSearchObject
{
    protected readonly IService<TModel, TSearch> Service;

    protected BaseController(IService<TModel, TSearch> service)
    {
        Service = service;
    }

    [HttpGet]
    public virtual Task<PagedResult<TModel>> Get([FromQuery] TSearch search, CancellationToken ct)
        => Service.GetAsync(search, ct);

    [HttpGet("{id:int}")]
    public virtual Task<TModel> GetById(int id, CancellationToken ct)
        => Service.GetByIdAsync(id, ct);
}
