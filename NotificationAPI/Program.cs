using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OpenTelemetry.Exporter;
using NotificationAPI.Controllers;

var builder = WebApplication.CreateBuilder(args);

// Додавання необхідних сервісів
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Налаштування OpenTelemetry
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddSource("NotificationAPI") // Власний ActivitySource
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("NotificationAPI"))
        .AddOtlpExporter()
    );

var app = builder.Build();

// Конфігурація Middleware
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Notification API v1");
    c.RoutePrefix = "swagger";
});

app.MapGet("/", () => Results.Redirect("/swagger"));
app.UseAuthorization();
app.MapControllers();

Console.WriteLine("╔═══════════════════════════════════════╗");
Console.WriteLine("║      NOTIFICATION API STARTED         ║");
Console.WriteLine("╚═══════════════════════════════════════╝");
Console.WriteLine("Swagger UI: http://localhost:5003/swagger");
Console.WriteLine("OpenTelemetry: Console Exporter enabled");
Console.WriteLine();

// Запуск на порті 5003
app.Run("http://0.0.0.0:5003");