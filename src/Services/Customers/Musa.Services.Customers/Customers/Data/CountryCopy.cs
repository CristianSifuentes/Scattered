using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Customers;

/// <summary>Copia local de los países de Organization (D4, paso 6.1), alimentada por musa.organization.</summary>
public class CountryCopy
{
    public int CountryId { get; set; }
    public string CountryCode { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
