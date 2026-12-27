using Microsoft.OpenApi.Models;

namespace MediBook.API.Extensions;

public static class SwaggerExtensions
{
    public static IServiceCollection AddMediBookSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "MediBook API",
                Version = "v1",
                Description = "Platforma za zakazivanje medicinskih pregleda"
            });

            // Dugme "Authorize": token se unese jednom i salje uz svaki poziv iz Swaggera.
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Unesi samo JWT token (bez rijeci Bearer)."
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }
}
