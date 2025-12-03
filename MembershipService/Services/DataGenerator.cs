using Shared.Models;
using System.Text;

namespace MembershipService.Services;

public class DataGenerator
{
    private static readonly Random _random = new();

    // !!! ¬»ƒ¿À≈ÕŒ  »–»À»÷ﬁ Ú‡ ‘”Õ ÷≤ﬁ Transliterate !!!
    private static readonly string[] _firstNames = { "Alex", "Max", "Dmytro", "Andriy", "Olena", "Anna", "Maria", "Diana", "Ivan", "Natalie" };
    private static readonly string[] _lastNames = { "Kovalenko", "Shevchenko", "Melnyk", "Kravchenko", "Marchenko", "Ivanenko", "Petrenko", "Savchenko" };
    private static readonly (string Name, decimal Price, int Duration)[] _membershipTypes = {
        ("Monthly Pass", 500.00m, 1), ("3-Month Subscription", 1200.00m, 3), ("Yearly VIP", 4500.00m, 12), ("Trial Day", 100.00m, 0)
    };

    public static List<Customer> GenerateCustomers(int totalCustomers = 500)
    {
        var customers = new List<Customer>();
        for (int i = 1; i <= totalCustomers; i++)
        {
            var firstName = _firstNames[_random.Next(_firstNames.Length)];
            var lastName = _lastNames[_random.Next(_lastNames.Length)];

            // “ÂÔÂ ÙÓÏÛ∫ÏÓ email, ‚ËÍÓËÒÚÓ‚Û˛˜Ë ÎË¯Â Î‡ÚËÌËˆ˛ (·ÂÁ Transliterate)
            var emailPrefix = $"{firstName.ToLower()}.{lastName.ToLower()}";

            customers.Add(new Customer
            {
                Id = i,
                FirstName = firstName,
                LastName = lastName,
                Email = $"{emailPrefix}@sport.com",
                Phone = $"0{_random.Next(50, 99)}{_random.Next(1000000, 9999999)}"
            });
        }
        return customers;
    }

    public static List<Membership> GenerateInitialMemberships(List<Customer> customers)
    {
        var memberships = new List<Membership>();
        int membershipId = 1;

        foreach (var customer in customers.Take(50))
        {
            int count = _random.Next(1, 3);
            for (int i = 0; i < count; i++)
            {
                var type = _membershipTypes[_random.Next(_membershipTypes.Length)];
                var purchaseDate = DateTime.UtcNow.AddDays(-_random.Next(1, 365));

                memberships.Add(new Membership
                {
                    Id = membershipId++,
                    CustomerId = customer.Id,
                    TypeName = type.Name,
                    Price = type.Price,
                    PurchaseDate = purchaseDate,
                    EndDate = purchaseDate.AddMonths(type.Duration).AddDays(_random.Next(0, 5)),
                    IsActive = type.Duration > 0 && (purchaseDate.AddMonths(type.Duration).AddDays(5) > DateTime.UtcNow)
                });
            }
        }
        return memberships;
    }
}