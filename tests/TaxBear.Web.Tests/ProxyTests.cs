using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using TaxBear.Tests.Shared;
using TaxBear.Web.Catalog;
using TaxBear.Web.Security;

namespace TaxBear.Web.Tests;

/// <summary>
/// Betrieb hinter Caddy (Task 6.1; Entscheidungsprotokoll vom 2026-12-15): Die App nimmt <c>X-Forwarded-For</c> und
/// <c>X-Forwarded-Proto</c> nur von der Adresse in <c>TAXBEAR_TRUSTED_PROXY</c> an, und ihre Logs nennen keinen Client.
/// Von welcher Adresse eine Anfrage kommt, setzt im Test der Header <see cref="ClientAddressFilter.Header"/>. Ohne ihn
/// kennt der Test-Server keine Adresse, und ASP.NET Core nähme dann die Forwarded Headers jeder Anfrage an.
/// </summary>
public sealed class ProxyTests(PostgresServer postgres) : IDisposable
{
    /// <summary>Die feste Adresse von Caddy im Netz «proxy» (<c>docker-compose.prod.yml</c>).</summary>
    private const string Proxy = "172.30.249.2";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => fixture.Dispose();

    /// <summary>Auch wenn Kestrel die Adresse von Caddy als IPv4 in IPv6-Form meldet.</summary>
    [Theory]
    [InlineData(Proxy)]
    [InlineData("::ffff:" + Proxy)]
    public async Task Through_the_proxy_the_limit_counts_per_forwarded_client(string from)
    {
        await using var factory = App(Proxy);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, from, "203.0.113.20"));
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, from, "203.0.113.20"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostUsageAsync(client, from, "203.0.113.20"));

        // Ein anderer Client hinter demselben Proxy hat seine eigene Grenze.
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, from, "203.0.113.21"));
    }

    /// <summary>Wer eine fremde Adresse vorgibt, bleibt bei der Grenze seiner eigenen, auch localhost.</summary>
    [Theory]
    [InlineData(Proxy, "203.0.113.30")]
    [InlineData(Proxy, "127.0.0.1")]
    [InlineData(Proxy, "::1")]
    [InlineData("", "127.0.0.1")]
    [InlineData("", "::1")]
    [InlineData("  ", "127.0.0.1")]
    public async Task Forwarded_headers_from_other_addresses_are_ignored(string trustedProxy, string from)
    {
        await using var factory = App(trustedProxy);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, from, "203.0.113.31"));
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, from, "203.0.113.32"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostUsageAsync(client, from, "203.0.113.33"));
    }

    /// <summary>
    /// <c>ASPNETCORE_FORWARDEDHEADERS_ENABLED=true</c>, wie es manche Anleitungen für Docker empfehlen, schaltet in ASP.NET
    /// Core die Forwarded Headers für jede Adresse ein. Es gilt trotzdem nur <c>TAXBEAR_TRUSTED_PROXY</c>.
    /// </summary>
    [Theory]
    [InlineData("", "203.0.113.35")]
    [InlineData("", "127.0.0.1")]
    [InlineData(Proxy, "203.0.113.35")]
    public async Task Forwarded_headers_enabled_in_aspnet_core_still_need_the_trusted_proxy(string trustedProxy, string from)
    {
        await using var app = App(trustedProxy);
        await using var factory = app.WithWebHostBuilder(builder => builder.UseSetting("FORWARDEDHEADERS_ENABLED", "true"));
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, from, "203.0.113.36"));
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, from, "203.0.113.37"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostUsageAsync(client, from, "203.0.113.38"));
    }

    /// <summary>
    /// Die App liest nur den letzten Eintrag in <c>X-Forwarded-For</c>, den der Proxy selbst setzt (ForwardLimit 1), auch
    /// wenn dort die Adresse des Proxys steht. Caddy übernimmt das <c>X-Forwarded-For</c> des Clients ohnehin nicht.
    /// </summary>
    [Theory]
    [InlineData("203.0.113.50")]
    [InlineData(Proxy)]
    public async Task Only_the_last_forwarded_address_counts(string last)
    {
        await using var factory = App(Proxy);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, Proxy, $"198.51.100.1, {last}"));
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, Proxy, $"198.51.100.2, {last}"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostUsageAsync(client, Proxy, $"198.51.100.3, {last}"));
    }

    /// <summary>Caddy meldet HTTPS mit <c>X-Forwarded-Proto</c>; HSTS gilt dann ein Jahr.</summary>
    [Fact]
    public async Task Https_forwarded_by_the_proxy_gets_hsts_for_a_year()
    {
        await using var factory = App(Proxy);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://taxbear.test") });

        using var request = Get("/", Proxy, "203.0.113.40", "https");
        using var response = await client.SendAsync(request, Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("max-age=31536000", SecurityHeadersTests.SingleHeader(response, "Strict-Transport-Security"));
    }

    [Theory]
    [InlineData(Proxy, "203.0.113.41")]
    [InlineData(Proxy, "127.0.0.1")]
    [InlineData("", "127.0.0.1")]
    public async Task Https_forwarded_by_others_gets_no_hsts(string trustedProxy, string from)
    {
        await using var factory = App(trustedProxy);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://taxbear.test") });

        using var request = Get("/", from, "203.0.113.42", "https");
        using var response = await client.SendAsync(request, Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(" ", null)]
    [InlineData(Proxy, Proxy)]
    [InlineData(" " + Proxy + " ", Proxy)]
    [InlineData("fd00::2", "fd00::2")]
    public void Trusted_proxy_is_an_ip_address_or_empty(string? value, string? expected) =>
        Assert.Equal(expected is null ? null : IPAddress.Parse(expected), ProxySetup.TrustedProxy(value));

    /// <summary>«172.30.249» läse .NET als 172.30.0.249; Port, Netz und Name sind keine Adresse.</summary>
    [Theory]
    [InlineData("caddy")]
    [InlineData("172.30.249")]
    [InlineData("172.30.249.2:443")]
    [InlineData("172.30.249.0/29")]
    public async Task Start_fails_before_the_migrations_with_an_invalid_trusted_proxy(string value)
    {
        await using var factory = App(value);

        var exception = Assert.Throws<InvalidOperationException>(factory.Start);

        Assert.Equal($"TAXBEAR_TRUSTED_PROXY muss eine IP-Adresse sein, nicht «{value}».", exception.Message);
        await using var db = factory.CreateDbContext();
        Assert.Empty(await db.Database.GetAppliedMigrationsAsync(Cancellation));
    }

    /// <summary>
    /// Logs ohne Nutzerdaten (Task 6.1): Mit den Stufen aus <c>appsettings.json</c> nennt kein Eintrag die Adresse des
    /// Clients hinter dem Proxy, auch nicht bei 404, abgelehnten Meldungen und 429.
    /// </summary>
    [Fact]
    public async Task Logs_name_no_client_address()
    {
        const string Client = "203.0.113.77";
        await using var factory = App(Proxy);
        using var client = factory.CreateClient();

        foreach (var path in (string[])["/", "/gibt-es-nicht", CatalogEndpoints.Path])
        {
            using var request = Get(path, Proxy, Client, "https");
            using var response = await client.SendAsync(request, Cancellation);
        }

        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, Proxy, Client));
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, Proxy, Client));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostUsageAsync(client, Proxy, Client));
        Assert.Equal(HttpStatusCode.BadRequest, await PostFeedbackAsync(client, Client, "{}"));
        Assert.Equal(HttpStatusCode.NoContent, await PostFeedbackAsync(client, Client, FeedbackApi.Json(2099, "missing", null, FeedbackApi.Marker())));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostFeedbackAsync(client, Client, FeedbackApi.Json(2099, "missing", null, FeedbackApi.Marker())));

        // Gegenprobe: Die App hat den Client hinter dem Proxy erkannt, sonst prüfte der Test nichts.
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, Proxy, "203.0.113.78"));
        Assert.NotEmpty(factory.Logs.Entries);
        Assert.DoesNotContain(factory.Logs.Entries, entry => entry.Message.Contains(Client, StringComparison.Ordinal));
        Assert.DoesNotContain(factory.Logs.Exceptions, text => text.Contains(Client, StringComparison.Ordinal));
    }

    private static HttpRequestMessage Get(string path, string from, string forwardedFor, string forwardedProto)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(ClientAddressFilter.Header, from);
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        request.Headers.Add("X-Forwarded-Proto", forwardedProto);
        return request;
    }

    private static async Task<HttpStatusCode> PostUsageAsync(HttpClient client, string from, string forwardedFor)
    {
        using var request = UsageApi.Post(UsageApi.Started, from);
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        using var response = await client.SendAsync(request, Cancellation);
        return response.StatusCode;
    }

    private static async Task<HttpStatusCode> PostFeedbackAsync(HttpClient client, string forwardedFor, string json)
    {
        using var request = FeedbackApi.Post(json, Proxy);
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        using var response = await client.SendAsync(request, Cancellation);
        return response.StatusCode;
    }

    private CatalogAppFactory App(string trustedProxy) =>
        new(postgres, "true", fixture.Directory)
        {
            TrustedProxy = trustedProxy,
            TestServices = services => services.Configure<RateLimitSettings>(settings =>
            {
                settings.Statistics = new RateLimit(2, TimeSpan.FromMinutes(10));
                settings.Feedback = new RateLimit(2, TimeSpan.FromMinutes(10));
            }),
        };
}
