using MedicBook.Model.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediBook.Services.Database.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<IdentityRole<int>>
{
    public const int AdminRoleId = 1;
    public const int DoctorRoleId = 2;
    public const int PatientRoleId = 3;

    public void Configure(EntityTypeBuilder<IdentityRole<int>> builder)
    {
        builder.HasData(
            new IdentityRole<int> { Id = AdminRoleId,   Name = Roles.Admin,   NormalizedName = "ADMIN",   ConcurrencyStamp = "1b7c2e4a-0001-4c3e-9a11-000000000001" },
            new IdentityRole<int> { Id = DoctorRoleId,  Name = Roles.Doctor,  NormalizedName = "DOCTOR",  ConcurrencyStamp = "1b7c2e4a-0002-4c3e-9a11-000000000002" },
            new IdentityRole<int> { Id = PatientRoleId, Name = Roles.Patient, NormalizedName = "PATIENT", ConcurrencyStamp = "1b7c2e4a-0003-4c3e-9a11-000000000003" });
    }
}