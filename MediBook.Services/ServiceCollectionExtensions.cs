using Mapster;
using MapsterMapper;
using MediBook.Services.Auth;
using MediBook.Services.Countries;
using MediBook.Services.Database;
using MediBook.Services.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using MediBook.Services.AppointmentStatuses;
using MediBook.Services.BloodTypes;
using MediBook.Services.Cities;
using MediBook.Services.DocumentTypes;
using MediBook.Services.Specializations;
using MediBook.Services.Doctors;
using MediBook.Services.Appointments;
using MediBook.Services.MedicalRecords;
using MediBook.Services.Prescriptions;
using MediBook.Services.Documents;
using MediBook.Services.PatientInsurances;

namespace MediBook.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMediBookServices(this IServiceCollection services)
    {
        var mapsterConfig = TypeAdapterConfig.GlobalSettings;
        mapsterConfig.Scan(typeof(ServiceCollectionExtensions).Assembly);
        services.AddSingleton(mapsterConfig);
        services.AddScoped<IMapper, ServiceMapper>();

        services.AddScoped<ICountryService, CountryService>();
        services.AddScoped<ICityService, CityService>();
        services.AddScoped<ISpecializationService, SpecializationService>();
        services.AddScoped<IBloodTypeService, BloodTypeService>();
        services.AddScoped<IDocumentTypeService, DocumentTypeService>();
        services.AddScoped<IAppointmentStatusService, AppointmentStatusService>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IDoctorScheduleService, DoctorScheduleService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IPatientAccessService, PatientAccessService>();
        services.AddScoped<IMedicalRecordService, MedicalRecordService>();
        services.AddScoped<IPrescriptionService, PrescriptionService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IPatientInsuranceService, PatientInsuranceService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }

    public static IServiceCollection AddMediBookIdentity(this IServiceCollection services)
    {
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;

                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<MediBookDbContext>()
            .AddErrorDescriber<BosnianIdentityErrorDescriber>();

        return services;
    }
}