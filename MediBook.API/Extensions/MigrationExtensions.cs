using MedicBook.Services.Database;
using MedicBook.Services.Database.Seed;
using Microsoft.EntityFrameworkCore;

namespace MediBook.API.Extensions;

public static class MigrationExtensions
{
    /// <summary>
    /// Pri startu: primijeni migracije, pa napuni praznu bazu testnim podacima.
    /// Zato docker compose up na cistoj masini daje spreman sistem bez rucnih koraka (T-003, T-011, T-013).
    /// </summary>
    public static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<MediBookDbContext>>();
        var db = scope.ServiceProvider.GetRequiredService<MediBookDbContext>();

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        logger.LogInformation("Primjenjujem {Count} migracija na bazu {Database}", pending.Count, db.Database.GetDbConnection().Database);

        await db.Database.MigrateAsync();
        await DataSeeder.SeedAsync(db, logger);

        logger.LogInformation("Baza je spremna");
    }
}