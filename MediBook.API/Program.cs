using MediBook.API.Extensions;
using MediBook.API.Middleware;
using MediBook.Contracts.Configuration;
using MediBook.Services;
using MediBook.Services.Database;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using MediBook.API.Auth;
using MediBook.Services.Auth;

// 1) Konfiguracija: ucitaj .env i odmah prekini start ako nesto nedostaje (T-002).
EnvSettings.Load();
EnvSettings.EnsureRequired(
    EnvSettings.DatabaseKeys,
    EnvSettings.JwtKeys,
    EnvSettings.RabbitMqKeys,
    EnvSettings.StripeKeys);

var jwtSettings = JwtSettings.FromEnvironment();

var builder = WebApplication.CreateBuilder(args);

// 2) Logovanje: jedna linija po poruci, s vremenom i scope-om (TraceId, UserId...) (T-004).
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.IncludeScopes = true;
    options.SingleLine = true;
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
});

// 3) Baza: connection string se slaze iz .env; retry za trenutke kad SQL Server jos nije spreman (T-003).
builder.Services.AddDbContext<MediBookDbContext>(options =>
    options.UseSqlServer(EnvSettings.SqlConnectionString(), sql => sql.EnableRetryOnFailure(maxRetryCount: 5)));

// 4) Servisi, kontroleri, jedinstven format validacijskih gresaka (T-004, T-006).
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddMediBookServices();
builder.Services.AddMediBookIdentity();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        // Enumi idu kao tekst ("Desktop", "Pending"), a ne kao brojevi: citljivije u Flutteru i Swaggeru.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = ValidationResponseFactory.Create);

// 5) JWT autentifikacija i Swagger s dugmetom Authorize (T-005). Izdavanje tokena dolazi u E2.
builder.Services.AddMediBookJwt(jwtSettings);
builder.Services.AddAuthorization();
builder.Services.AddMediBookAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddMediBookSwagger();
builder.Services.AddMediBookAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

var app = builder.Build();

// Redoslijed je bitan: greske se hvataju najspolja, a logovanje zahtjeva ide
// nakon autentifikacije da bi u logu bio i UserId.
app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Namjerno NEMA app.UseHttpsRedirection(): upute za predaju traze HTTP pristup API-ju.
app.UseAuthentication();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseAuthorization();

app.MapControllers();

await app.ApplyMigrationsAsync();

app.Run();
