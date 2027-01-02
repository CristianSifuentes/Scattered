using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Customers;

public class CustomerType
{
    public int CustomerTypeId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;   // D28: retirar en vez de borrar
}
