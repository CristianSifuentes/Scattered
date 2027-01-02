using System.Security.Cryptography;
using System.Text.Json;

namespace Musa.API.Public.Tienda;

/// <summary>Lo que envía un comprador invitado (spec §3). ExpectedTotal es el total que vio en pantalla.</summary>
public record Compra(string? FirstName, string? LastName, string? Email, string? Street, string? City, int CountryId,
    List<LineaDeCompra>? Lines, decimal ExpectedTotal)
{
    public Compra Limpia() => this with { FirstName = FirstName?.Trim(), LastName = LastName?.Trim(), Email = Email?.Trim(), Street = Street?.Trim(), City = City?.Trim() };
}
