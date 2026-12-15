using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

using TaxBear.Web.Client;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Requests nur an den eigenen Server (CSP connect-src 'self'): die Kataloge, auf «Senden» eine Meldung (Task 5.2) und je
// Fragebogen die zwei Nachrichten für die Nutzungszahlen (Task 5.3).
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddTaxBearClientServices();

await builder.Build().RunAsync();
