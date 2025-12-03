using Microsoft.AspNetCore.Mvc;
using ReportingService.Services;
using System.Diagnostics;

namespace ReportingService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly MembershipServiceClient _membershipServiceClient;
    private readonly ILogger<ReportsController> _logger;
    private static readonly ActivitySource ActivitySource = new("ReportingService");

    public ReportsController(MembershipServiceClient membershipServiceClient, ILogger<ReportsController> logger)
    {
        _membershipServiceClient = membershipServiceClient;
        _logger = logger;
    }

    [HttpGet("customer/{customerId}/sales")]
    public async Task<IActionResult> GetCustomerSales(int customerId)
    {
        using var activity = ActivitySource.StartActivity("GetCustomerSalesReports");
        activity?.SetTag("customer.id", customerId);
        _logger.LogInformation("Generating sales report for customer {Id}", customerId);

        // 1. Синхронний виклик MembershipService через клієнт
        var memberships = await _membershipServiceClient.GetCustomerMembershipsAsync(customerId);

        if (memberships == null || !memberships.Any())
        {
            _logger.LogWarning("No active memberships found for customer {Id}", customerId);
            return NotFound($"No active memberships found for customer {customerId}");
        }

        var totalSpent = memberships.Sum(m => m.Price);
        var activeMemberships = memberships.Count(m => m.IsActive);
        var membershipTypeStatistics = memberships
            .GroupBy(m => m.TypeName)
            .Select(g => new
            {
                type = g.Key,
                count = g.Count(),
                totalPrice = g.Sum(x => x.Price)
            })
            .OrderByDescending(x => x.totalPrice)
            .ToList();

        // Імітуємо отримання імені клієнта
        var allCustomers = await _membershipServiceClient.GetAllCustomersAsync();
        var customerName = allCustomers?.FirstOrDefault(c => c.Id == customerId)?.FullName ?? $"Customer {customerId}";


        var report = new
        {
            customerId,
            customerName,
            summary = new
            {
                totalMemberships = memberships.Count,
                activeMemberships,
                totalSpent = Math.Round(totalSpent, 2),
                highestPriceMembership = memberships.Max(m => m.Price)
            },
            membershipStatistics = membershipTypeStatistics,
            details = memberships
                .OrderByDescending(m => m.PurchaseDate)
                .Select(m => new
                {
                    m.TypeName,
                    m.Price,
                    m.PurchaseDate,
                    m.EndDate,
                    m.IsActive
                })
        };

        _logger.LogInformation(
            "Report generated: Active {Active}, Spent {Total}",
            activeMemberships,
            Math.Round(totalSpent, 2)
        );
        return Ok(report);
    }
}