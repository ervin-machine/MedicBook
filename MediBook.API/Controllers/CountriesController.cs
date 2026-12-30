using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Countries;

namespace MediBook.API.Controllers;

public class CountriesController
    : ReferenceDataController<CountryResponse, CountrySearchObject, CountryUpsertRequest, CountryUpsertRequest>
{
    public CountriesController(ICountryService service) : base(service)
    {
    }
}