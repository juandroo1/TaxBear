using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

using TaxBear.Web.Client;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddTaxBearClientServices();

await builder.Build().RunAsync();
