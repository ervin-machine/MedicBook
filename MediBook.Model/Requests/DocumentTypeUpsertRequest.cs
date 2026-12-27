using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

public class DocumentTypeUpsertRequest
{
    [Required(ErrorMessage = "Naziv je obavezan.")]
    [MaxLength(100, ErrorMessage = "Naziv može imati najviše 100 znakova.")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Opis može imati najviše 500 znakova.")]
    public string? Description { get; set; }

    /// <summary>True: dokument ovog tipa ide adminu na verifikaciju identiteta.</summary>
    public bool IsIdentityDocument { get; set; }
}