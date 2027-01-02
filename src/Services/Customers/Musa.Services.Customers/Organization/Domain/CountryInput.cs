using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Organization;

public record CountryInput(string CountryCode, string Name, string Continent);
