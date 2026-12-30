using MedicBook.Contracts.Configuration;
using MedicBook.Services.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MediBook.API;

/// <summary>
/// Koristi ga samo alat "dotnet ef" pri kreiranju migracija.
/// Cita isti .env kao aplikacija, pa nema dupliranog connection stringa.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MediBookDbContext>
{
    public MediBookDbContext CreateDbContext(string[] args)
    {
        EnvSettings.Load();

        var options = new DbContextOptionsBuilder<MediBookDbContext>()
            .UseSqlServer(EnvSettings.SqlConnectionString())
            .Options;

        return new MediBookDbContext(options);
    }
}
