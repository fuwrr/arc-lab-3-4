using Shared.Models;
using System.Text.Json;

namespace ReportingService.Services;

public class MembershipServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MembershipServiceClient> _logger;

    public MembershipServiceClient(HttpClient httpClient, ILogger<MembershipServiceClient> logger)
    {
        _httpClient = httpClient;
        // Налаштування BaseAddress для виклику MembershipService (порт 5001)
        var membershipServiceUrl = Environment.GetEnvironmentVariable("MembershipService__Url") ?? "http://localhost:5001";
        _httpClient.BaseAddress = new Uri(membershipServiceUrl);
        _logger = logger;
    }

    public async Task<List<Membership>?> GetCustomerMembershipsAsync(int customerId)
    {
        try
        {
            _logger.LogInformation("Requesting active memberships for customer {Id} from MembershipService", customerId);
            // Синхронний виклик до MembershipService
            var response = await _httpClient.GetAsync($"/api/memberships/customer/{customerId}/active");

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("MembershipService returned {StatusCode}", response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var memberships = JsonSerializer.Deserialize<List<Membership>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            _logger.LogInformation("Retrieved {Count} memberships for customer {Id}", memberships?.Count ?? 0, customerId);
            return memberships;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get memberships from MembershipService");
            return null;
        }
    }

    public async Task<List<Customer>?> GetAllCustomersAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/memberships/customers");
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content.ReadAsStringAsync();
            // Використовуємо анонімний тип для спрощення, оскільки MembershipService повертає лише Id та FullName
            return JsonSerializer.Deserialize<List<Customer>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get customers from MembershipService");
            return null;
        }
    }
}