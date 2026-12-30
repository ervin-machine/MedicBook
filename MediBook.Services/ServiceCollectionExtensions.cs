using Mapster;
using MapsterMapper;
using MedicBook.Services.Auth;
using MedicBook.Services.Countries;
using MedicBook.Services.Database;
using MedicBook.Services.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using MedicBook.Services.AppointmentStatuses;
using MedicBook.Services.BloodTypes;
using MedicBook.Services.Cities;
using MedicBook.Services.DocumentTypes;
using MedicBook.Services.Specializations;
using MedicBook.Services.Doctors;
using MedicBook.Services.Appointments;
using MedicBook.Services.MedicalRecords;
using MedicBook.Services.Prescriptions;
using MedicBook.Services.Documents;
using MedicBook.Services.PatientInsurances;
using MedicBook.Services.Payments;
using MedicBook.Services.Reviews;
using MedicBook.Services.Messaging;
using MedicBook.Services.Notifications;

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
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddSingleton<IMessagePublisher, RabbitMqPublisher>();
        services.AddScoped<IAppointmentNotifier, AppointmentNotifier>();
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