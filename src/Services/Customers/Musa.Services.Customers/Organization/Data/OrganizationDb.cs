using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Organization;

/// <summary>musa_organization (D3): países, sucursales y empleados, con sus FK internas.</summary>
public class OrganizationDb(DbContextOptions<OrganizationDb> options) : ContextoConOutbox(options)
{
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Employee> Employees => Set<Employee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Country>(e => { e.ToTable("Countries"); e.HasKey(c => c.CountryId); });
        modelBuilder.Entity<Branch>(e => { e.ToTable("Branches"); e.HasKey(b => b.BranchId); });
        modelBuilder.Entity<Employee>(e => { e.ToTable("Employees"); e.HasKey(x => x.EmployeeId); });
    }
}
