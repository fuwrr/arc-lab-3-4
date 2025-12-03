using ReportingService.Services;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

// Додавання необхідних сервісів
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Реєстрація MembershipServiceClient та HttpClient. 
// AddHttpClient автоматично інструментується OpenTelemetry.
builder.Services.AddHttpClient<MembershipServiceClient>();

// Налаштування OpenTelemetry
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation() // Для трасування викликів до MembershipService
        .AddSource("ReportingService") // Власний ActivitySource
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("ReportingService"))
        .AddConsoleExporter() // Експорт трас у консоль
    );

var app = builder.Build();

// Конфігурація Middleware
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Report Service API v1");
    c.RoutePrefix = "swagger";
});

app.MapGet("/", () => Results.Redirect("/swagger"));
app.UseAuthorization();
app.MapControllers();

Console.WriteLine("╔═══════════════════════════════════════╗");
Console.WriteLine("║      REPORTING SERVICE STARTED        ║");
Console.WriteLine("╚═══════════════════════════════════════╝");
Console.WriteLine("Swagger UI: http://localhost:5002/swagger");
Console.WriteLine("OpenTelemetry: Console Exporter enabled");
Console.WriteLine();

// Запуск на порті 5002
app.Run("http://0.0.0.0:5002");