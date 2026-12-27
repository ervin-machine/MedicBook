using MediBook.Model.Requests;
using MediBook.Model.Responses;
using MediBook.Model.SearchObjects;
using MediBook.Services.Countries;

namespace MediBook.API.Controllers;

public class CountriesController
    : ReferenceDataController<CountryResponse, CountrySearchObject, CountryUpsertRequest, CountryUpsertRequest>
{
    public CountriesController(ICountryService service) : base(service)
    {
    }
}