using Microsoft.Extensions.DependencyInjection;

using TaxBear.Web.Client.Catalogs;
using TaxBear.Web.Client.Feedback;
using TaxBear.Web.Client.State;
using TaxBear.Web.Client.Statistics;

namespace TaxBear.Web.Client;

public static class ClientServiceCollectionExtensions
{
    /// <summary>
    /// Dienste des WebAssembly-Clients. Der Server registriert sie ebenfalls, damit das Prerendering sie auflösen kann; dort
    /// zeigt der Fragebogen nur den Ladezustand und nutzt weder den Katalog noch den Speicher.
    /// </summary>
    public static IServiceCollection AddTaxBearClientServices(this IServiceCollection services)
    {
        // Texte der Bedienung aus Resources/Texts.resx (Entscheidungsprotokoll vom 2026-12-14, Task 3.2).
        services.AddLocalization();

        // Scoped: im Browser ein Exemplar für die ganze Laufzeit des Clients, auf dem Server eines pro Request.
        // So hält der Server nie einen Zustand, den sich Requests teilen.
        services.AddScoped<QuestionnaireState>();
        services.AddScoped<CatalogClient>();
        services.AddScoped<FeedbackClient>();
        services.AddScoped<StatsClient>();
        services.AddScoped<DocumentTitle>();
        return services;
    }
}
