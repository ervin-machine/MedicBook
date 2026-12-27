using MediBook.Model.Requests;
using MediBook.Model.Responses;
using MediBook.Model.SearchObjects;
using MediBook.Services.BloodTypes;

namespace MediBook.API.Controllers;

public class BloodTypesController
    : ReferenceDataController<BloodTypeResponse, BloodTypeSearchObject, BloodTypeUpsertRequest, BloodTypeUpsertRequest>
{
    public BloodTypesController(IBloodTypeService service) : base(service)
    {
    }
}