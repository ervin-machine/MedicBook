using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Specializations;

namespace MediBook.API.Controllers;

public class SpecializationsController
    : ReferenceDataController<SpecializationResponse, SpecializationSearchObject, SpecializationUpsertRequest, SpecializationUpsertRequest>
{
    public SpecializationsController(ISpecializationService service) : base(service)
    {
    }
}