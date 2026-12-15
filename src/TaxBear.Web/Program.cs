using TaxBear.Web.Catalog;
using TaxBear.Web.Cli;
using TaxBear.Web.Client;
using TaxBear.Web.Components;
using TaxBear.Web.Content;
using TaxBear.Web.Database;
using TaxBear.Web.Feedback;
using TaxBear.Web.Security;
using TaxBear.Web.Statistics;

if (args is [HealthCheckCommand.Name, ..])
{
    return await HealthCheckCommand.RunAsync(args[1..], Console.Out);
}

if (args is [CatalogCommand.Name, ..])
{
    return CatalogCommand.Run(args[1..], Console.Out);
}

if (args is [FeedbackCommand.Name, ..])
{
    return await FeedbackCommand.RunAsync(args[1..], Console.Out);
}

if (args is [StatsCommand.Name, ..])
{
    return await StatsCommand.RunAsync(args[1..], Console.Out);
}

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

// Auch auf dem Server, damit das Prerendering der WebAssembly-Seiten die Dienste auflösen kann. Der HttpClient dient nur
// dazu, dass der CatalogClient sich auflösen lässt; beim Prerendering lädt der Fragebogen nichts.
builder.Services.AddTaxBearClientServices();
builder.Services.AddHttpClient();
builder.Services.AddHealthChecks();
builder.Services.AddTaxBearCatalog();
builder.Services.AddTaxBearContent();
builder.Services.AddTaxBearDatabase();
builder.Services.AddTaxBearRateLimits();
builder.Services.AddTaxBearProxy();

var app = builder.Build();

// Zuerst der Katalog: Hat er Fehler, startet web nicht, und ein fehlerhafter Katalog wird nie ausgeliefert (Task 1.9).
app.LoadCatalog();

// Als erste Middleware, damit Rate-Limiting und HSTS hinter Caddy den Client und HTTPS sehen (Task 6.1). Ein ungültiger
// Wert in TAXBEAR_TRUSTED_PROXY verhindert schon hier den Start.
app.UseTaxBearForwardedHeaders();

// Vor dem Start des Servers: `web` wird erst healthy, wenn die DB auf dem Stand der Migrationen ist.
await app.MigrateDatabaseAsync();

// Gleich danach, damit jede Antwort die Header bekommt, auch Fehler- und 404-Seiten.
app.UseSecurityHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

// Nach dem Routing, das WebApplication an den Anfang stellt: Die Richtlinien hängen an den Endpunkten der APIs (Task 5.2).
app.UseRateLimiter();

app.MapHealthChecks("/health");
app.MapCatalogApi();
app.MapFeedbackApi();
app.MapStatisticsApi();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(TaxBear.Web.Client._Imports).Assembly);

await app.RunAsync();
return 0;
