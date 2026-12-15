namespace TaxBear.Web.Content;

/// <summary>
/// Angaben zum Betreiber für Impressum und Datenschutz, aus <c>.env</c>; leer in <c>.env.example</c>, eingetragen fürs
/// Deployment (Entscheidungsprotokoll vom 2026-12-14, Task 5.1). So stehen sie nicht in der öffentlichen Git-Geschichte,
/// und Kopien des Codes zeigen nicht die Angaben von Sandro. Leere Werte gelten als nicht gesetzt.
/// </summary>
internal sealed record OperatorInfo(string? Name, string? Address, string? Email)
{
    public const string NameSetting = "TAXBEAR_OPERATOR_NAME";

    public const string AddressSetting = "TAXBEAR_OPERATOR_ADDRESS";

    public const string EmailSetting = "TAXBEAR_OPERATOR_EMAIL";

    /// <summary>Keine Angabe gesetzt; die Seiten sagen dann, dass die Angaben folgen.</summary>
    public bool IsEmpty => Name is null && Address is null && Email is null;

    public static OperatorInfo From(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return new OperatorInfo(Value(configuration[NameSetting]), Value(configuration[AddressSetting]), Value(configuration[EmailSetting]));
    }

    private static string? Value(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>Dienste der Inhaltsseiten (Task 5.1).</summary>
internal static class ContentSetup
{
    public static IServiceCollection AddTaxBearContent(this IServiceCollection services)
    {
        services.AddSingleton(provider => OperatorInfo.From(provider.GetRequiredService<IConfiguration>()));
        return services;
    }
}
