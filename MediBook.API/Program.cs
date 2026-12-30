using MedicBook.API.Extensions;
using MedicBook.API.Middleware;
using MedicBook.Contracts.Configuration;
using MedicBook.Services;
using MedicBook.Services.Database;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using MedicBook.API.Auth;
using MedicBook.Services.Auth;
using MedicBook.Services.Payments;
using MedicBook.API.BackgroundJobs;

// 1) Konfiguracija: ucitaj .env i odmah prekini start ako nesto nedostaje (T-002).
EnvSettings.Load();
EnvSettings.EnsureRequired(
    EnvSettings.DatabaseKeys,
    EnvSettings.JwtKeys,
    EnvSettings.RabbitMqKeys,
    EnvSettings.StripeKeys);

var jwtSettings = JwtSettings.FromEnvironment();

var builder = WebApplication.CreateBuilder(args);

// 2) Logovanje: jedna linija po poruci, s vremenom i scope-om (TraceId, UserId...).
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.IncludeScopes = true;
    options.SingleLine = true;
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
});

// 3) Baza: connection string se slaze iz .env; retry za trenutke kad SQL Server jos nije spreman.
builder.Services.AddDbContext<MediBookDbContext>(options =>
    options.UseSqlServer(EnvSettings.SqlConnectionString(), sql => sql.EnableRetryOnFailure(maxRetryCount: 5)));

// 4) Servisi, kontroleri, jedinstven format validacijskih gresaka.
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddMediBookServices();
builder.Services.AddMediBookIdentity();
// Stripe: kljucevi iz .env, jedan StripeClient za cijelu aplikaciju.
var stripeSettings = new StripeSettings(
    EnvSettings.Get("STRIPE_SECRET_KEY"),
    EnvSettings.Get("STRIPE_PUBLISHABLE_KEY"),
    EnvSettings.Get("STRIPE_WEBHOOK_SECRET"));
builder.Services.AddSingleton(stripeSettings);
builder.Services.AddSingleton<Stripe.IStripeClient>(new Stripe.StripeClient(stripeSettings.SecretKey));
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        // Enumi idu kao tekst ("Desktop", "Pending"), a ne kao brojevi: citljivije u Flutteru i Swaggeru.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = ValidationResponseFactory.Create);

// 5) JWT autentifikacija i Swagger s dugmetom Authorize. Izdavanje tokena dolazi u E2.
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
builder.Services.AddHostedService<AppointmentReminderJob>();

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
