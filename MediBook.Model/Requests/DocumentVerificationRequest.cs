using System.ComponentModel.DataAnnotations;
using MediBook.Model.Enums;

namespace MediBook.Model.Requests;

public class DocumentVerificationRequest
{
    /// <summary>"Verified" ili "Rejected".</summary>
    [Required(ErrorMessage = "Status je obavezan.")]
    public DocumentVerificationStatus? Status { get; set; }
}