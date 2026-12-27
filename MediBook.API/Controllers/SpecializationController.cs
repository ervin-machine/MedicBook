using MediBook.Model.Requests;
using MediBook.Model.Responses;
using MediBook.Model.SearchObjects;
using MediBook.Services.Specializations;

namespace MediBook.API.Controllers;

public class SpecializationsController
    : ReferenceDataController<SpecializationResponse, SpecializationSearchObject, SpecializationUpsertRequest, SpecializationUpsertRequest>
{
    public SpecializationsController(ISpecializationService service) : base(service)
    {
    }
}