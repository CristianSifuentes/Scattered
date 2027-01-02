namespace Musa.Services.Customers.Organization;

public record BranchInput(string Name, string City, int CountryId, string Address, bool IsActive = true);
