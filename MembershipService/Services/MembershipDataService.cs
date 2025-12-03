using Shared.Models;

namespace MembershipService.Services;

public class MembershipDataService
{
    private readonly List<Customer> _customers;
    private readonly List<Membership> _memberships;
    private int _nextMembershipId;

    public MembershipDataService()
    {
        Console.WriteLine("Generating sport complex data...");
        _customers = DataGenerator.GenerateCustomers(totalCustomers: 500);
        _memberships = DataGenerator.GenerateInitialMemberships(_customers);
        _nextMembershipId = _memberships.Any() ? _memberships.Max(m => m.Id) + 1 : 1;
        Console.WriteLine($"Generated {_customers.Count} customers, {_memberships.Count} initial memberships.");
    }

    public Customer? GetCustomerById(int id) => _customers.FirstOrDefault(c => c.Id == id);
    public List<Customer> GetAllCustomers() => _customers;
    public List<Membership> GetAllMemberships() => _memberships;

    public List<Membership> GetCustomerActiveMemberships(int customerId) =>
        _memberships.Where(m => m.CustomerId == customerId && m.IsActive && m.EndDate > DateTime.UtcNow).ToList();

    public Membership AddMembership(int customerId, string typeName, decimal price)
    {
        var newMembership = new Membership
        {
            Id = _nextMembershipId++,
            CustomerId = customerId,
            TypeName = typeName,
            Price = price,
            PurchaseDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddYears(1), // Припускаємо 1 рік для простоти
            IsActive = true
        };
        _memberships.Add(newMembership);
        return newMembership;
    }
}