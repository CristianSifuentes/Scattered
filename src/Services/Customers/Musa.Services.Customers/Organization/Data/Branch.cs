using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Organization;

public class Branch
{
    public int BranchId { get; set; }
    public string Name { get; set; } = null!;
    public string City { get; set; } = null!;
    public int CountryId { get; set; }
    public string Address { get; set; } = null!;
    public bool IsActive { get; set; }
}
