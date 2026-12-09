using Microsoft.Extensions.DependencyInjection;

using TaxBear.Web.Client.State;

namespace TaxBear.Web.Client;

public static class ClientServiceCollectionExtensions
{
    /// <summary>
    /// Dienste des WebAssembly-Clients. Der Server registriert sie ebenfalls, damit das Prerendering sie auflösen kann.
    /// </summary>
    public static IServiceCollection AddTaxBearClientServices(this IServiceCollection services)
    {
        // Scoped: im Browser ein Exemplar für die ganze Laufzeit des Clients, auf dem Server eines pro Request.
        // So hält der Server nie einen Zustand, den sich Requests teilen.
        services.AddScoped<QuestionnaireState>();
        return services;
    }
}
