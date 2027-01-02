using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Customers;

/// <summary>musa_customers (D3): tipos de cliente y clientes. CountryId apunta a Organization: sin FK entre bases (D3).</summary>
public class CustomersDb(DbContextOptions<CustomersDb> options) : ContextoConOutbox(options)
{
    public DbSet<CustomerType> CustomerTypes => Set<CustomerType>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CountryCopy> Countries => Set<CountryCopy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<CustomerType>(e => { e.ToTable("CustomerTypes"); e.HasKey(t => t.CustomerTypeId); });
        modelBuilder.Entity<Customer>(e => { e.ToTable("Customers"); e.HasKey(c => c.CustomerId); });
        modelBuilder.Entity<CountryCopy>(e => { e.ToTable("CountriesCopy"); e.HasKey(c => c.CountryId); e.Property(c => c.CountryId).ValueGeneratedNever(); });
    }
}
