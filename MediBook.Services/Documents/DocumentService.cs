using MapsterMapper;
using MedicBook.Model.Constants;
using MedicBook.Model.Enums;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Auth;
using MedicBook.Services.BaseServices;
using MedicBook.Services.Database;
using MedicBook.Services.Database.Entities;
using MedicBook.Services.Files;
using MedicBook.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.Documents;

public interface IDocumentService : IService<DocumentResponse, DocumentSearchObject>
{
    Task<DocumentResponse> UploadAsync(DocumentUploadRequest request, byte[] data, string fileName, CancellationToken ct = default);
    Task<FileContent> DownloadAsync(int id, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<DocumentResponse> SetVerificationAsync(int id, DocumentVerificationStatus status, CancellationToken ct = default);
}

public class DocumentService : BaseService<DocumentResponse, DocumentSearchObject, Document>, IDocumentService
{
    private readonly ICurrentUser _currentUser;
    private readonly IPatientAccessService _patientAccess;

    public DocumentService(MediBookDbContext context, IMapper mapper,
                           ICurrentUser currentUser, IPatientAccessService patientAccess)
        : base(context, mapper)
    {
        _currentUser = currentUser;
        _patientAccess = patientAccess;
    }

    protected override string EntityDisplayName => "Dokument";

    // Lista i detalji
    protected override IQueryable<Document> AddFilter(DocumentSearchObject search, IQueryable<Document> query)
    {
        if (_currentUser.IsInRole(Roles.Patient))
        {
            var patientId = _currentUser.PatientId;
            query = query.Where(d => d.PatientId == patientId);
        }
        else if (_currentUser.IsInRole(Roles.Doctor))
        {
            // Doktor: pacijenti koje lijeci, ali BEZ dokumenata identiteta (AC T-063).
            var doctorId = _currentUser.DoctorId;
            query = query.Where(d =>
                !d.DocumentType.IsIdentityDocument &&
                Context.Appointments.Any(a => a.DoctorId == doctorId && a.PatientId == d.PatientId));
        }

        if (search.PatientId is not null)
        {
            query = query.Where(d => d.PatientId == search.PatientId);
        }
        if (search.DocumentTypeId is not null)
        {
            query = query.Where(d => d.DocumentTypeId == search.DocumentTypeId);
        }
        if (search.VerificationStatus is not null)
        {
            query = query.Where(d => d.VerificationStatus == search.VerificationStatus);
        }
        if (search.IsIdentityDocument is not null)
        {
            query = query.Where(d => d.DocumentType.IsIdentityDocument == search.IsIdentityDocument);
        }
        if (!string.IsNullOrWhiteSpace(search.FTS))
        {
            var text = search.FTS.Trim();
            query = query.Where(d => d.FileName.Contains(text) || (d.Description != null && d.Description.Contains(text)));
        }

        return query;
    }

    protected override IQueryable<Document> ApplyOrdering(IQueryable<Document> query) => query.OrderByDescending(d => d.UploadedAt);

    public override async Task<DocumentResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var item = await base.GetByIdAsync(id, ct);
        await EnsureCanViewAsync(item.PatientId, item.IsIdentityDocument, ct);
        return item;
    }

    // Upload
    public async Task<DocumentResponse> UploadAsync(DocumentUploadRequest request, byte[] data, string fileName, CancellationToken ct = default)
    {
        var documentType = await Context.DocumentTypes
            .Where(t => t.Id == request.DocumentTypeId)
            .Select(t => new { t.Id, t.IsIdentityDocument })
            .FirstOrDefaultAsync(ct) ?? throw new RequestValidationException("documentTypeId", "Tip dokumenta ne postoji.");

        // Licnu kartu postavlja sam pacijent; nije medicinski dokument koji unosi doktor.
        if (documentType.IsIdentityDocument && !_currentUser.IsInRole(Roles.Patient))
        {
            throw new ForbiddenException("Dokument identiteta postavlja sam pacijent.");
        }

        var patientId = await ResolveUploadPatientAsync(request.PatientId, ct);

        if(request.AppointmentId is not null && 
            !await Context.Appointments.AnyAsync(a => a.Id == request.AppointmentId && a.PatientId == patientId, ct))
        {
            throw new RequestValidationException("appointmentId", "Termin ne postoji ili ne pripada ovom pacijentu.");
        }

        // Stvarni tip fajla iz sadrzaja; Content-Type klijenta se ignorise.
        var contentType = FileValidator.ValidateDocument(data);


        var document = new Document
        {
            PatientId = patientId,
            DocumentTypeId = documentType.Id,
            AppointmentId = request.AppointmentId,
            UploadedByUserId = _currentUser.RequireUserId(),
            FileName = CleanFileName(fileName),
            ContentType = contentType,
            SizeBytes = data.Length,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            UploadedAt = DateTime.UtcNow,
            VerificationStatus = documentType.IsIdentityDocument
                ? DocumentVerificationStatus.Pending
                : DocumentVerificationStatus.NotRequired,
            Content = new DocumentContent { Data = data }
        };

        // Metapodaci i sadrzaj u jednoj transakciji (jedan SaveChanges).
        Context.Documents.Add(document);
        await Context.SaveChangesAsync(ct);

        return await GetByIdAsync(document.Id, ct);
    }

    /// <summary>Za koga se dokument postavlja: pacijent za sebe, doktor za svog pacijenta, admin za bilo kog.</summary>
    private async Task<int> ResolveUploadPatientAsync(int? requestedPatientId, CancellationToken ct)
    {
        if (_currentUser.IsInRole(Roles.Patient))
        {
            var ownId = _currentUser.PatientId!.Value;
            if (requestedPatientId is not null && requestedPatientId != ownId)
            {
                throw new ForbiddenException("Možete postavljati dokumente samo za sebe.");
            }
            return ownId;
        }

        if (requestedPatientId is null)
        {
            throw new RequestValidationException("patientId", "Pacijent je obavezan.");
        }
        if (!await Context.Patients.AnyAsync(p => p.Id == requestedPatientId, ct))
        {
            throw new RequestValidationException("patientId", "Pacijent ne postoji.");
        }

        if (_currentUser.IsInRole(Roles.Doctor) &&
            !await _patientAccess.DoctorTreatsPatientAsync(_currentUser.DoctorId!.Value, requestedPatientId.Value, ct))
        {
            throw new ForbiddenException("Možete postavljati dokumente samo za svoje pacijente.");
        }

        return requestedPatientId.Value;
    }

    /// <summary>"C:\Users\x\nalaz.pdf" -> "nalaz.pdf"; bez putanje, najvise 255 znakova.</summary>
    private static string CleanFileName(string fileName)
    {
        var name = Path.GetFileName(fileName).Trim();
        if (string.IsNullOrEmpty(name))
        {
            name = "dokument";
        }
        return name.Length > 255 ? name[^255..] : name;
    }

    // Preuzimanje
    public async Task<FileContent> DownloadAsync(int id, CancellationToken ct = default)
    {
        // Prvo samo metapodaci (bez bajtova), da provjera pristupa ne ucitava 10 MB uzalud.
        var meta = await Context.Documents
            .Where(d => d.Id == id)
            .Select(d => new { d.PatientId, d.FileName, d.ContentType, d.DocumentType.IsIdentityDocument })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException($"Dokument s Id {id} ne postoji.");

        await EnsureCanViewAsync(meta.PatientId, meta.IsIdentityDocument, ct);

        var data = await Context.DocumentContents
            .Where(c => c.DocumentId == id)
            .Select(c => c.Data)
            .FirstAsync(ct);

        return new FileContent(data, meta.ContentType, meta.FileName);
    }

    // Brisanje
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var document = await Context.Documents.FirstOrDefaultAsync(d => d.Id == id, ct)
                       ?? throw new NotFoundException($"Dokument s Id {id} ne postoji.");

        if (!_currentUser.IsInRole(Roles.Admin) && document.UploadedByUserId != _currentUser.UserId)
        {
            throw new ForbiddenException("Možete obrisati samo dokumente koje ste vi postavili.");
        }

        // DocumentContent se brise kaskadno (konfiguracija iz E1, dio 3).
        Context.Documents.Remove(document);
        await Context.SaveChangesAsync(ct);
    }

    // Verifikacija identiteta
    public async Task<DocumentResponse> SetVerificationAsync(int id, DocumentVerificationStatus status, CancellationToken ct = default)
    {
        if (status is not (DocumentVerificationStatus.Verified or DocumentVerificationStatus.Rejected))
        {
            throw new RequestValidationException("status", "Status mora biti Verified ili Rejected.");
        }

        var document = await Context.Documents.FirstOrDefaultAsync(d => d.Id == id, ct)
                       ?? throw new NotFoundException($"Dokument s Id {id} ne postoji.");

        if (document.VerificationStatus == DocumentVerificationStatus.NotRequired)
        {
            throw new UserException("Ovaj dokument nije dokument identiteta.");
        }
        if (document.VerificationStatus != DocumentVerificationStatus.Pending)
        {
            throw new UserException("Dokument je već obrađen.");
        }

        document.VerificationStatus = status;
        document.VerifiedByUserId = _currentUser.RequireUserId();
        document.VerifiedAt = DateTime.UtcNow;
        await Context.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    // Pristup
    private async Task EnsureCanViewAsync(int patientId, bool isIdentityDocument, CancellationToken ct)
    {
        if (isIdentityDocument && _currentUser.IsInRole(Roles.Doctor) && !_currentUser.IsInRole(Roles.Admin))
        {
            throw new ForbiddenException("Dokument identiteta vide samo pacijent i administrator.");
        }
        await _patientAccess.EnsureCanViewPatientAsync(patientId, ct);
    }
}