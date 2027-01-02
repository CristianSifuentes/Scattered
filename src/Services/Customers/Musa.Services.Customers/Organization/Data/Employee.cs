using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Organization;

public class Employee
{
    public int EmployeeId { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public int BranchId { get; set; }
    public DateOnly HireDate { get; set; }
    public string JobTitle { get; set; } = null!;
    public bool IsActive { get; set; }
}
