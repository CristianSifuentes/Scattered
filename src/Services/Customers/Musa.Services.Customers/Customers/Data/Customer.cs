using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Customers;

public class Customer
{
    public int CustomerId { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public int CountryId { get; set; }
    public string City { get; set; } = null!;
    public int CustomerTypeId { get; set; }
    public DateOnly RegisteredOn { get; set; }
    public bool IsActive { get; set; }
}
