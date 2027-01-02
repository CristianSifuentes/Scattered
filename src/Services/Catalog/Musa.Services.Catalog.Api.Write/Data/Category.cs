using Microsoft.EntityFrameworkCore;
using Musa.Shared.Communication.Outbox;

namespace Musa.Services.Catalog.Data;

public class Category
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;   // D28: retirar en vez de borrar
}
