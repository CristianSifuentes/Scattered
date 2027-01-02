using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Customers;

public record CustomerTypeInput(string Name, string? Description);
