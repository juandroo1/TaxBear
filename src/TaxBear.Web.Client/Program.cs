using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

using TaxBear.Web.Client;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Requests nur an den eigenen Server (CSP connect-src 'self'): die Kataloge und auf «Senden» eine Meldung (Task 5.2).
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddTaxBearClientServices();

await builder.Build().RunAsync();
