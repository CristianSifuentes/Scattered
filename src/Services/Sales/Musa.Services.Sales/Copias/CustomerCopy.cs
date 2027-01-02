using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Sales.Copias;

public class CustomerCopy { public int CustomerId { get; set; } public string FirstName { get; set; } = ""; public string LastName { get; set; } = ""; public string Email { get; set; } = ""; public bool IsActive { get; set; } }
