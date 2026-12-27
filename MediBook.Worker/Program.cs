using MediBook.Contracts.Configuration;
using MediBook.Worker;

// Worker treba RabbitMQ (da prima poruke) i SMTP (da salje emailove).
EnvSettings.Load();
EnvSettings.EnsureRequired(EnvSettings.RabbitMqKeys, EnvSettings.SmtpKeys);

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.IncludeScopes = true;
    options.SingleLine = true;
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
});

builder.Services.AddHostedService<NotificationWorker>();

var host = builder.Build();
host.Run();
