using MedicBook.Model.Constants;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

/// <summary>
/// Bazni kontroler za sifarnike:
/// - GET lista i GET po Id-u su javni (forma za registraciju i filteri ih trebaju i prije logina),
/// - POST, PUT i DELETE samo za admina.
/// </summary>
[Authorize(Roles = Roles.Admin)]
public abstract class ReferenceDataController<TModel, TSearch, TInsert, TUpdate> 
    : BaseCRUDController<TModel, TSearch, TInsert, TUpdate>
    where TSearch : BaseSearchObject
    {
        protected ReferenceDataController(ICRUDService<TModel, TSearch, TInsert, TUpdate> service) : base(service)
        {
        }

        [AllowAnonymous]
        public override Task<PagedResult<TModel>> Get([FromQuery] TSearch search, CancellationToken ct = default) 
            => base.Get(search, ct);
        
        [AllowAnonymous]
        public override Task<TModel> GetById(int id, CancellationToken ct = default) 
            => base.GetById(id, ct);
    }