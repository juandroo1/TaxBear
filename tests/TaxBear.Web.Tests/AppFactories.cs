using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace TaxBear.Web.Tests;

/// <summary>Die App wie im Container. Ohne Angabe startet WebApplicationFactory in Development.</summary>
public sealed class ProductionAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment(Environments.Production);
}

/// <summary>Die App wie bei <c>dotnet run</c> auf dem Entwicklungsrechner.</summary>
public sealed class DevelopmentAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment(Environments.Development);
}
