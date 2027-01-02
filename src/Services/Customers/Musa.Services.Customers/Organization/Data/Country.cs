using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Organization;

public class Country
{
    public int CountryId { get; set; }
    public string CountryCode { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Continent { get; set; } = null!;
    public bool IsActive { get; set; } = true;   // D28: retirar en vez de borrar
}
