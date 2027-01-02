using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Sales.Copias;

public class ProductCopy { public int ProductId { get; set; } public string ProductCode { get; set; } = ""; public string Name { get; set; } = ""; public decimal Price { get; set; } public bool IsActive { get; set; } }
