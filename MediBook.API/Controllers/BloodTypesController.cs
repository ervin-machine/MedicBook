using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.BloodTypes;

namespace MediBook.API.Controllers;

public class BloodTypesController
    : ReferenceDataController<BloodTypeResponse, BloodTypeSearchObject, BloodTypeUpsertRequest, BloodTypeUpsertRequest>
{
    public BloodTypesController(IBloodTypeService service) : base(service)
    {
    }
}