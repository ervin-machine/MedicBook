using MedicBook.Contracts.Messaging;
using MedicBook.Services.Database;
using MedicBook.Services.Messaging;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.Notifications;

/// <summary>
/// Sve obavijesti o terminima idu kroz ovaj servis. U dijelu 2 ovdje dodajemo
/// i in-app notifikacije i SignalR, bez izmjena u AppointmentService i PaymentService.
/// </summary>
public interface IAppointmentNotifier
{
    Task AppointmentCreatedAsync(int appointmentId, CancellationToken ct = default);
    Task AppointmentRejectedAsync(int appointmentId, string reason, CancellationToken ct = default);
    Task RefundProcessedAsync(int appointmentId, decimal amount, string currency, CancellationToken ct = default);

    /// <summary>True ako je podsjetnik objavljen (pa se termin smije oznaciti kao ReminderSent).</summary>
    Task<bool> AppointmentReminderAsync(int appointmentId, CancellationToken ct = default);
}

public class AppointmentNotifier : IAppointmentNotifier
{
    private readonly MediBookDbContext _db;
    private readonly IMessagePublisher _publisher;

    public AppointmentNotifier(MediBookDbContext db, IMessagePublisher publisher)
    {
        _db = db;
        _publisher = publisher;
    }

    public async Task AppointmentCreatedAsync(int appointmentId, CancellationToken ct = default)
    {
        var info = await LoadInfoAsync(appointmentId, ct);
        await _publisher.PublishAsync(QueueNames.AppointmentCreated, new AppointmentCreatedMessage(info), ct);
    }

    public async Task AppointmentRejectedAsync(int appointmentId, string reason, CancellationToken ct = default)
    {
        var info = await LoadInfoAsync(appointmentId, ct);
        await _publisher.PublishAsync(QueueNames.AppointmentRejected, new AppointmentRejectedMessage(info, reason), ct);
    }

    public async Task RefundProcessedAsync(int appointmentId, decimal amount, string currency, CancellationToken ct = default)
    {
        var info = await LoadInfoAsync(appointmentId, ct);
        await _publisher.PublishAsync(QueueNames.RefundProcessed, new RefundProcessedMessage(info, amount, currency), ct);
    }

    public async Task<bool> AppointmentReminderAsync(int appointmentId, CancellationToken ct = default)
    {
        var info = await LoadInfoAsync(appointmentId, ct);
        return await _publisher.PublishAsync(QueueNames.AppointmentReminder, new AppointmentReminderMessage(info), ct);
    }

    /// <summary>Jedan upit: sve sto email treba (pacijent, doktor, specijalizacija, adresa, grad).</summary>
    private Task<AppointmentInfo> LoadInfoAsync(int appointmentId, CancellationToken ct) =>
        _db.Appointments
            .AsNoTracking()
            .Where(a => a.Id == appointmentId)
            .Select(a => new AppointmentInfo(
                a.Id,
                a.Patient.User.Email!,
                a.Patient.User.FirstName + " " + a.Patient.User.LastName,
                a.Doctor.User.FirstName + " " + a.Doctor.User.LastName,
                a.Doctor.Specialization.Name,
                a.StartTime,
                a.Doctor.OfficeAddress,
                a.Doctor.City.Name))
            .FirstAsync(ct);
}