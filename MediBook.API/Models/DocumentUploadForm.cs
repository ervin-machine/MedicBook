using MedicBook.Model.Requests;

namespace MediBook.API.Models;

/// <summary>Multipart forma: polja iz Model requesta + sam fajl (IFormFile postoji samo u API projektu).</summary>
public class DocumentUploadForm : DocumentUploadRequest
{
    public IFormFile? File { get; set; }
}