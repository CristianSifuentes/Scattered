using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Customers;

public record CustomerInput(string FirstName, string LastName, string Email, string? Phone, int CountryId, string City,
    int CustomerTypeId, bool IsActive = true);
