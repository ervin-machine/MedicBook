using MediBook.Model.Requests;
using MediBook.Model.Responses;
using MediBook.Model.SearchObjects;
using MediBook.Services.DocumentTypes;

namespace MediBook.API.Controllers;

public class DocumentTypesController
    : ReferenceDataController<DocumentTypeResponse, DocumentTypeSearchObject, DocumentTypeUpsertRequest, DocumentTypeUpsertRequest>
{
    public DocumentTypesController(IDocumentTypeService service) : base(service)
    {
    }
}