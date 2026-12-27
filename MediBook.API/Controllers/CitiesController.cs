using MediBook.Model.Requests;
using MediBook.Model.Responses;
using MediBook.Model.SearchObjects;
using MediBook.Services.Cities;

namespace MediBook.API.Controllers;

public class CitiesController
    : ReferenceDataController<CityResponse, CitySearchObject, CityUpsertRequest, CityUpsertRequest>
{
    public CitiesController(ICityService service) : base(service)
    {
    }
}