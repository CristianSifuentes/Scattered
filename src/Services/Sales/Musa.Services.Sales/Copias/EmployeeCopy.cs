using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Sales.Copias;

public class EmployeeCopy { public int EmployeeId { get; set; } public int BranchId { get; set; } public string FirstName { get; set; } = ""; public string LastName { get; set; } = ""; public bool IsActive { get; set; } }
