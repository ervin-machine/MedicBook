using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.DocumentTypes;

namespace MediBook.API.Controllers;

public class DocumentTypesController
    : ReferenceDataController<DocumentTypeResponse, DocumentTypeSearchObject, DocumentTypeUpsertRequest, DocumentTypeUpsertRequest>
{
    public DocumentTypesController(IDocumentTypeService service) : base(service)
    {
    }
}