using System.Net;

using TaxBear.Web.Cli;

namespace TaxBear.Web.Tests;

/// <summary><c>GET /health</c> und der CLI-Befehl <c>healthcheck</c> für den Docker-Healthcheck.</summary>
public sealed class HealthTests(ProductionAppFactory factory) : IClassFixture<ProductionAppFactory>
{
    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Healthcheck_command_succeeds_against_the_running_app()
    {
        using var output = new StringWriter();
        var url = new Uri(factory.Server.BaseAddress, "/health").ToString();

        var exitCode = await HealthCheckCommand.RunAsync([url], output, factory.Server.CreateHandler());

        Assert.Equal(0, exitCode);
        Assert.StartsWith("Healthy", output.ToString(), StringComparison.Ordinal);
    }
}

public sealed class HealthCheckCommandTests
{
    private const string Url = "http://127.0.0.1:8080/health";

    [Theory]
    [InlineData(HttpStatusCode.OK, 0)]
    [InlineData(HttpStatusCode.ServiceUnavailable, 1)]
    [InlineData(HttpStatusCode.NotFound, 1)]
    public async Task Exit_code_follows_the_status_code(HttpStatusCode status, int expected)
    {
        using var output = new StringWriter();
        using var handler = new StubHandler(_ => Task.FromResult(new HttpResponseMessage(status)));

        var exitCode = await HealthCheckCommand.RunAsync([Url], output, handler);

        Assert.Equal(expected, exitCode);
    }

    [Fact]
    public async Task Unreachable_app_is_unhealthy()
    {
        using var output = new StringWriter();
        using var handler = new StubHandler(_ => throw new HttpRequestException("Connection refused"));

        var exitCode = await HealthCheckCommand.RunAsync([Url], output, handler);

        Assert.Equal(1, exitCode);
        Assert.StartsWith("Unreachable", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Timeout_is_unhealthy()
    {
        using var output = new StringWriter();
        using var handler = new StubHandler(async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var exitCode = await HealthCheckCommand.RunAsync([Url], output, handler, TimeSpan.FromMilliseconds(100));

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public async Task Invalid_url_is_unhealthy()
    {
        using var output = new StringWriter();

        var exitCode = await HealthCheckCommand.RunAsync(["keine-url"], output);

        Assert.Equal(1, exitCode);
    }

    [Theory]
    [InlineData(null, "http://127.0.0.1:8080/health")]
    [InlineData("8080", "http://127.0.0.1:8080/health")]
    [InlineData("5000;5001", "http://127.0.0.1:5000/health")]
    [InlineData("abc", "http://127.0.0.1:8080/health")]
    public void Default_url_uses_the_first_http_port(string? httpPorts, string expected)
    {
        Assert.Equal(new Uri(expected), HealthCheckCommand.DefaultUri(httpPorts));
    }

    private sealed class StubHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            respond(cancellationToken);
    }
}
