using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace NotificationAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotifyController : ControllerBase
{
    private readonly ILogger<NotifyController> _logger;
    private static readonly ActivitySource ActivitySource = new("NotificationAPI");

    public NotifyController(ILogger<NotifyController> logger)
    {
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> SendNotification([FromBody] NotificationRequest request)
    {
        using var activity = ActivitySource.StartActivity("SendNotificationSync");
        activity?.SetTag("customer.id", request.CustomerId);
        activity?.SetTag("approach", "synchronous");

        // Симуляція реальної затримки, необхідної для виклику зовнішнього сервісу (Email/SMS провайдера)
        await Task.Delay(150);

        // Тут може бути імітація помилки (наприклад, 10% запитів падають)
        // if (new Random().Next(1, 10) == 1) 
        // {
        //     _logger.LogError("Simulated external service error for customer {Id}", request.CustomerId);
        //     return StatusCode(503, "External notification service unavailable");
        // }

        _logger.LogInformation(
            "Notification request processed (SYNC): {Customer} purchased {Type}",
            request.CustomerName,
            request.MembershipType
        );

        // Вивід у консоль для демонстрації успішного проходження
        Console.WriteLine("\n\n╔════════════════════════════════════════╗");
        Console.WriteLine("║        NOTIFICATION (SYNC VIA API)     ║");
        Console.WriteLine($"║  Customer: {request.CustomerName} (ID: {request.CustomerId})");
        Console.WriteLine($"║  Membership: {request.MembershipType} ({request.Price} UAH)");
        Console.WriteLine($"║  Result: Sent successfully");
        Console.WriteLine("╚════════════════════════════════════════╝\n\n");

        return Ok(new { message = "Notification sent successfully" });
    }
}

// DTO для вхідних даних
public class NotificationRequest
{
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string MembershipType { get; set; } = string.Empty;
    public decimal Price { get; set; }
}