using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Sales.Copias;

public class BranchCopy { public int BranchId { get; set; } public string Name { get; set; } = ""; public bool IsActive { get; set; } }
