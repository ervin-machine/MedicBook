using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

public class BloodTypeUpsertRequest
{
    [Required(ErrorMessage = "Naziv je obavezan.")]
    [RegularExpression(@"^(A|B|AB|0)[+-]$", ErrorMessage = "Krvna grupa mora biti u obliku A+, B-, AB+, 0- ...")]
    public string Name { get; set; } = string.Empty;
}