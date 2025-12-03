using Microsoft.AspNetCore.Mvc;
using MembershipService.Services;
using Shared.Events;
using System.Diagnostics;
using System.Net.Http.Json;

namespace MembershipService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MembershipsController : ControllerBase
{
    private readonly MembershipDataService _dataService;
    private readonly RabbitMQPublisher _publisher;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<MembershipsController> _logger;
    private static readonly ActivitySource ActivitySource = new("MembershipService");

    public MembershipsController(
        MembershipDataService dataService,
        RabbitMQPublisher publisher,
        IHttpClientFactory httpClientFactory,
        ILogger<MembershipsController> logger)
    {
        _dataService = dataService;
        _publisher = publisher;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    // --- Методи для ReportingService (Синхронні запити) ---
    [HttpGet("customer/{customerId}/active")]
    public IActionResult GetCustomerMemberships(int customerId)
    {
        using var activity = ActivitySource.StartActivity("GetActiveMemberships");
        activity?.SetTag("customer.id", customerId);
        var active = _dataService.GetCustomerActiveMemberships(customerId);
        _logger.LogInformation("Retrieved {Count} active memberships for customer {Id}", active.Count, customerId);
        return Ok(active);
    }

    [HttpGet("customers")]
    public IActionResult GetAllCustomers()
    {
        var customers = _dataService.GetAllCustomers();
        return Ok(customers.Take(50).Select(c => new { c.Id, c.FullName }));
    }

    // --------------------------------------------------------------------------------------------------
    // --- ПОРІВНЯЛЬНА ФУНКЦІЯ: Покупка абонемента: СИНХРОННИЙ ПІДХІД (REST call) ---
    // --------------------------------------------------------------------------------------------------
    [HttpPost("sync")]
    public async Task<IActionResult> PurchaseSync([FromBody] PurchaseRequest request)
    {
        using var activity = ActivitySource.StartActivity("PurchaseMembershipSync");
        activity?.SetTag("approach", "synchronous");
        var stopwatch = Stopwatch.StartNew();

        var customer = _dataService.GetCustomerById(request.CustomerId);
        if (customer == null) return NotFound($"Customer with ID {request.CustomerId} not found");

        // 1. Критична операція: Додавання абонемента в БД
        var membership = _dataService.AddMembership(request.CustomerId, request.MembershipType, request.Price);
        _logger.LogInformation("Membership added: {Customer} - {Type}", customer.FullName, request.MembershipType);

        try
        {
            // 2. Блокуючий виклик до NotificationAPI
            var httpClient = _httpClientFactory.CreateClient();
            var notificationApiUrl = Environment.GetEnvironmentVariable("NotificationAPI__Url") ?? "http://localhost:5003";
            var notificationRequest = new
            {
                customer.Id,
                customerName = customer.FullName,
                customerEmail = customer.Email,
                membershipType = request.MembershipType,
                price = request.Price
            };

            var response = await httpClient.PostAsJsonAsync($"{notificationApiUrl}/api/notify", notificationRequest);

            if (response.IsSuccessStatusCode)
            {
                stopwatch.Stop();
                _logger.LogInformation("SYNC approach: Membership purchased and notification sent in {Ms}ms", stopwatch.ElapsedMilliseconds);

                return Ok(new
                {
                    message = "Membership purchased and notification sent (SYNCHRONOUS)",
                    membershipId = membership.Id,
                    approach = "sync",
                    elapsedMs = stopwatch.ElapsedMilliseconds,
                    membership = new { customer.FullName, membership.TypeName, membership.Price }
                });
            }
            else
            {
                // Збій нотифікації: Абонемент додано, але сповіщення не відправлено. Клієнт бачить помилку.
                _logger.LogWarning("NotificationAPI returned {Status}", response.StatusCode);
                return StatusCode(500, "Membership added but notification failed");
            }
        }
        catch (Exception ex)
        {
            // Збій з'єднання: Абонемент додано, але сповіщення не відправлено. Клієнт бачить помилку.
            stopwatch.Stop();
            _logger.LogError(ex, "Failed to call NotificationAPI (took {Ms}ms)", stopwatch.ElapsedMilliseconds);
            return StatusCode(500, $"Membership added but notification failed: {ex.Message}");
        }
    }

    // --------------------------------------------------------------------------------------------------
    // --- ПОРІВНЯЛЬНА ФУНКЦІЯ: Покупка абонемента: АСИНХРОННИЙ ПІДХІД (Event-Driven) ---
    // --------------------------------------------------------------------------------------------------
    [HttpPost("async")]
    public async Task<IActionResult> PurchaseAsync([FromBody] PurchaseRequest request)
    {
        using var activity = ActivitySource.StartActivity("PurchaseMembershipAsync");
        activity?.SetTag("approach", "asynchronous");
        var stopwatch = Stopwatch.StartNew();

        var customer = _dataService.GetCustomerById(request.CustomerId);
        if (customer == null) return NotFound($"Customer with ID {request.CustomerId} not found");

        // 1. Критична операція: Додавання абонемента в БД
        var membership = _dataService.AddMembership(request.CustomerId, request.MembershipType, request.Price);
        _logger.LogInformation("Membership added: {Customer} - {Type}", customer.FullName, request.MembershipType);

        // 2. Неблокуюча операція: Публікація події в RabbitMQ
        var purchaseEvent = new MembershipPurchasedEvent
        {
            MembershipId = membership.Id,
            CustomerId = customer.Id,
            CustomerName = customer.FullName,
            CustomerEmail = customer.Email,
            MembershipType = membership.TypeName,
            Price = membership.Price,
            Timestamp = DateTime.UtcNow
        };
        await _publisher.PublishMembershipPurchasedAsync(purchaseEvent);

        stopwatch.Stop();
        _logger.LogInformation("ASYNC approach: Membership added and event published in {Ms}ms", stopwatch.ElapsedMilliseconds);

        // 3. Негайне повернення відповіді клієнту
        return Ok(new
        {
            message = "Membership purchased, notification will be sent (ASYNCHRONOUS)",
            membershipId = membership.Id,
            approach = "async",
            elapsedMs = stopwatch.ElapsedMilliseconds,
            membership = new { customer.FullName, membership.TypeName, membership.Price }
        });
    }
}

public class PurchaseRequest
{
    public int CustomerId { get; set; }
    public string MembershipType { get; set; } = string.Empty;
    public decimal Price { get; set; }
}