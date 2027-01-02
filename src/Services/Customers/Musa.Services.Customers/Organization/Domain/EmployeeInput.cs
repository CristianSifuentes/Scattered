using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Organization;

public record EmployeeInput(string FirstName, string LastName, string Email, int BranchId, DateOnly HireDate, string JobTitle,
    bool IsActive = true);
