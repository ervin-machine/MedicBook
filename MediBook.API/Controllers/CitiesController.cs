using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Cities;

namespace MediBook.API.Controllers;

public class CitiesController
    : ReferenceDataController<CityResponse, CitySearchObject, CityUpsertRequest, CityUpsertRequest>
{
    public CitiesController(ICityService service) : base(service)
    {
    }
}