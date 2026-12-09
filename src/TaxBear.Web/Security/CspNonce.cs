using System.Security.Cryptography;

namespace TaxBear.Web.Security;

/// <summary>
/// Nonce der Content-Security-Policy für einen Request. Liegt in den Features des HttpContext, damit sie auch
/// für Fehler- und 404-Seiten gilt, die mit einem eigenen DI-Scope neu ausgeführt werden.
/// </summary>
internal sealed class CspNonceFeature(string value)
{
    public string Value { get; } = value;

    // Hex statt Base64: Ein «+» würde im HTML-Attribut als Entität ausgegeben.
    public static CspNonceFeature Create() => new(Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16)));
}

internal static class CspNonceHttpContextExtensions
{
    public static string? GetCspNonce(this HttpContext context) => context.Features.Get<CspNonceFeature>()?.Value;
}
