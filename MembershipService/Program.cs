using MembershipService.Services;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OpenTelemetry;

var builder = WebApplication.CreateBuilder(args);

// Додавання необхідних сервісів
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Реєстрація власних сервісів
builder.Services.AddSingleton<MembershipDataService>();
builder.Services.AddSingleton<RabbitMQPublisher>();
builder.Services.AddHttpClient(); // Для синхронного виклику NotificationAPI

// Налаштування OpenTelemetry
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation() // Для трасування викликів до NotificationAPI
        .AddSource("MembershipService") // Власний ActivitySource
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("MembershipService"))
        .AddOtlpExporter()
    );

var app = builder.Build();

// Ініціалізація даних при запуску
var dataService = app.Services.GetRequiredService<MembershipDataService>();
Console.WriteLine($"Data initialized: {dataService.GetAllCustomers().Count} customers, {dataService.GetAllMemberships().Count} memberships.\n");

// Конфігурація Middleware
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Membership Service API v1");
    c.RoutePrefix = "swagger";
});

app.MapGet("/", () => Results.Redirect("/swagger"));
app.UseAuthorization();
app.MapControllers();

Console.WriteLine("╔═══════════════════════════════════════╗");
Console.WriteLine("║      MEMBERSHIP SERVICE STARTED       ║");
Console.WriteLine("╚═══════════════════════════════════════╝");
Console.WriteLine("Swagger UI: http://localhost:5001/swagger");
Console.WriteLine("OpenTelemetry: Console Exporter enabled");
Console.WriteLine();

// Запуск на порті 5001
app.Run("http://0.0.0.0:5001");