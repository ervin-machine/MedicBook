using MedicBook.Model.Enums;
using MedicBook.Services.Database;
using MedicBook.Services.Notifications;
using Microsoft.EntityFrameworkCore;

namespace MediBook.API.BackgroundJobs;

/// <summary>
/// Svakih 15 minuta: potvrdjeni termini koji pocinju u narednih 24h i jos nemaju podsjetnik
/// dobijaju poruku, a zatim ReminderSent = true, pa svaki termin dobija podsjetnik tacno jednom.
/// </summary>
public class AppointmentReminderJob : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AppointmentReminderJob> _logger;

    public AppointmentReminderJob(IServiceScopeFactory scopeFactory, ILogger<AppointmentReminderJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await SendDueRemindersAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Greska u jednom krugu ne smije ugasiti servis; pokusace ponovo za 15 minuta.
                _logger.LogError(ex, "Slanje podsjetnika nije uspjelo");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SendDueRemindersAsync(CancellationToken ct)
    {
        // BackgroundService je singleton, a DbContext je scoped: za svaki krug novi scope.
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MediBookDbContext>();
        var notifier = scope.ServiceProvider.GetRequiredService<IAppointmentNotifier>();

        var now = DateTime.Now;
        var until = now.AddHours(24);
        const int confirmed = (int)AppointmentStatusEnum.Confirmed;

        var dueIds = await db.Appointments
            .Where(a => a.StatusId == confirmed && !a.ReminderSent && a.StartTime > now && a.StartTime <= until)
            .Select(a => a.Id)
            .ToListAsync(ct);

        var sent = 0;
        foreach (var id in dueIds)
        {
            // Oznaci tek kad je poruka zaista objavljena; inace pokusaj u sljedecem krugu.
            if (await notifier.AppointmentReminderAsync(id, ct))
            {
                await db.Appointments
                    .Where(a => a.Id == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(a => a.ReminderSent, true), ct);
                sent++;
            }
        }

        if (dueIds.Count > 0)
        {
            _logger.LogInformation("Podsjetnici: {Sent}/{Due} objavljeno", sent, dueIds.Count);
        }
    }
}