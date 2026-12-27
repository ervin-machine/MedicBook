using MapsterMapper;
using MediBook.Model.Exceptions;
using MediBook.Model.Requests;
using MediBook.Model.Responses;
using MediBook.Model.SearchObjects;
using MediBook.Services.BaseServices;
using MediBook.Services.Database;
using MediBook.Services.Database.Entities;
using MediBook.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.DocumentTypes;

public interface IDocumentTypeService
    : ICRUDService<DocumentTypeResponse, DocumentTypeSearchObject, DocumentTypeUpsertRequest, DocumentTypeUpsertRequest>
{
}

public class DocumentTypeService
    : BaseCRUDService<DocumentTypeResponse, DocumentTypeSearchObject, DocumentType, DocumentTypeUpsertRequest, DocumentTypeUpsertRequest>,
      IDocumentTypeService
{
    public DocumentTypeService(MediBookDbContext context, IMapper mapper) : base(context, mapper)
    {
    }

    protected override string EntityDisplayName => "Tip dokumenta";

    protected override IQueryable<DocumentType> AddFilter(DocumentTypeSearchObject search, IQueryable<DocumentType> query)
    {
        if (!string.IsNullOrWhiteSpace(search.FTS))
        {
            query = query.Where(x => x.Name.Contains(search.FTS));
        }
        if (search.IsIdentityDocument is not null)
        {
            query = query.Where(x => x.IsIdentityDocument == search.IsIdentityDocument);
        }
        return query;
    }

    protected override IQueryable<DocumentType> ApplyOrdering(IQueryable<DocumentType> query) => query.OrderBy(x => x.Name);

    protected override Task BeforeInsertAsync(DocumentTypeUpsertRequest request, DocumentType entity, CancellationToken ct)
        => ValidateAsync(entity, ct);

    protected override Task BeforeUpdateAsync(DocumentTypeUpsertRequest request, DocumentType entity, CancellationToken ct)
        => ValidateAsync(entity, ct);

    private Task ValidateAsync(DocumentType entity, CancellationToken ct)
    {
        entity.Name = entity.Name.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();
        return EnsureUniqueAsync(x => x.Name == entity.Name && x.Id != entity.Id,
                                 "name", "Tip dokumenta s tim nazivom već postoji.", ct);
    }

    protected override async Task BeforeDeleteAsync(DocumentType entity, CancellationToken ct)
    {
        var documents = await Context.Documents.CountAsync(d => d.DocumentTypeId == entity.Id, ct);
        if (documents > 0)
        {
            throw new UserException($"Postoji {documents} dokumenata ovog tipa, pa se tip ne može obrisati.");
        }
    }
}