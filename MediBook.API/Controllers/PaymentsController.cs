using MedicBook.Model.Constants;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _service;

    public PaymentsController(IPaymentService service)
    {
        _service = service;
    }

    /// <summary>Mobilna: priprema PaymentSheet za termin (T-149).</summary>
    [HttpPost("intent")]
    [Authorize(Roles = Roles.Patient)]
    public Task<PaymentIntentResponse> CreateIntent([FromBody] CreatePaymentIntentRequest request, CancellationToken ct)
        => _service.CreatePaymentIntentAsync(request.AppointmentId!.Value, ct);

    /// <summary>
    /// Stripe zove ovaj endpoint. Anoniman je (Stripe nema nas JWT); autentifikacija je potpis u headeru.
    /// Tijelo se cita kao sirov tekst: potpis vazi samo za tacno te bajtove.
    /// </summary>
    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body);
        var json = await reader.ReadToEndAsync(ct);

        await _service.HandleWebhookAsync(json, Request.Headers["Stripe-Signature"], ct);
        return Ok();
    }
}