using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>
/// Polja forme za upload (bez samog fajla). API ga prosiruje poljem IFormFile,
/// jer Model projekat ne zna za ASP.NET tipove.
/// </summary>
public class DocumentUploadRequest
{
    [Required(ErrorMessage = "Tip dokumenta je obavezan.")]
    public int? DocumentTypeId { get; set; }

    /// <summary>Pacijent ga ne salje (dolazi iz tokena); doktor i admin moraju.</summary>
    public int? PatientId { get; set; }

    public int? AppointmentId { get; set; }

    [MaxLength(500, ErrorMessage = "Opis može imati najviše 500 znakova.")]
    public string? Description { get; set; }
}