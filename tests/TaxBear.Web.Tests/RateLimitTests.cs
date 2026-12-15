using System.Globalization;
using System.Net;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using TaxBear.Tests.Shared;
using TaxBear.Web.Catalog;
using TaxBear.Web.Security;

namespace TaxBear.Web.Tests;

/// <summary>
/// Rate-Limiting (Tasks 5.2 und 5.3, AK-8.1; Entscheidungsprotokoll vom 2026-12-15): je Adresse für die Katalog-API, die
/// Meldungen und die Nachrichten für die Nutzungszahlen, dazu eine Gesamtgrenze der Meldungen; Seiten, Dateien und
/// <c>/health</c> ohne Grenze. Jeder Test startet seine eigene App mit kleinen Grenzen.
/// </summary>
public sealed class RateLimitTests(PostgresServer postgres) : IDisposable
{
    private readonly CatalogFixture fixture = CatalogFixture.Create();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => fixture.Dispose();

    /// <summary>Die Grenzen aus dem Entscheidungsprotokoll vom 2026-12-15.</summary>
    [Fact]
    public void Limits_are_the_decided_ones()
    {
        var settings = new RateLimitSettings();

        Assert.Equal(new RateLimit(300, TimeSpan.FromMinutes(1)), settings.Catalog);
        Assert.Equal(new RateLimit(5, TimeSpan.FromMinutes(10)), settings.Feedback);
        Assert.Equal(new RateLimit(100, TimeSpan.FromHours(1)), settings.FeedbackTotal);
        Assert.Equal(new RateLimit(30, TimeSpan.FromMinutes(10)), settings.Statistics);
    }

    /// <summary>
    /// Die Datenschutzerklärung sagt «höchstens eine Viertelstunde»: Eine Adresse bleibt bis 10 s nach dem Ende ihres
    /// Zeitfensters im Arbeitsspeicher. Die Gesamtgrenze kennt keine Adressen.
    /// </summary>
    [Fact]
    public void Addresses_stay_in_memory_at_most_a_quarter_hour()
    {
        var settings = new RateLimitSettings();

        Assert.True(settings.Catalog.Window + TimeSpan.FromSeconds(10) <= TimeSpan.FromMinutes(15));
        Assert.True(settings.Feedback.Window + TimeSpan.FromSeconds(10) <= TimeSpan.FromMinutes(15));
        Assert.True(settings.Statistics.Window + TimeSpan.FromSeconds(10) <= TimeSpan.FromMinutes(15));
    }

    [Theory]
    [InlineData(null, RateLimits.UnknownClient)]
    [InlineData("203.0.113.9", "203.0.113.9")]
    [InlineData("127.0.0.1", "127.0.0.1")]
    [InlineData("::ffff:203.0.113.9", "203.0.113.9")]
    [InlineData("2001:db8:1:2:3:4:5:6", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:3::1", "2001:db8:1:3::/64")]
    [InlineData("fe80::1%3", "fe80::/64")]
    [InlineData("::1", "::/64")]
    public void Client_key_takes_ipv4_as_is_and_ipv6_per_64_network(string? address, string expected) =>
        Assert.Equal(expected, RateLimits.ClientKey(address is null ? null : IPAddress.Parse(address)));

    [Fact]
    public async Task Feedback_is_limited_per_address()
    {
        await using var factory = App(feedback: new RateLimit(2, TimeSpan.FromMinutes(10)));
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "203.0.113.10"));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "203.0.113.10"));
        using (var request = FeedbackApi.Post(Valid(), "203.0.113.10"))
        using (var response = await client.SendAsync(request, Cancellation))
        {
            await AssertTooManyAsync(response, TimeSpan.FromMinutes(10));
        }

        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "203.0.113.11"));
        Assert.Equal(3, await CountAsync(factory));
        var logged = factory.Logs.Entries.Select(entry => entry.Message).ToList();
        Assert.DoesNotContain(logged, message => message.Contains("203.0.113.1", StringComparison.Ordinal));
    }

    /// <summary>IPv6 je /64-Netz, IPv4 in IPv6 wie IPv4.</summary>
    [Fact]
    public async Task Feedback_limit_groups_ipv6_per_64_network()
    {
        await using var factory = App(feedback: new RateLimit(1, TimeSpan.FromMinutes(10)));
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "2001:db8:1:2::1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostAsync(client, "2001:db8:1:2:ffff:ffff:ffff:ffff"));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "2001:db8:1:3::1"));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "::ffff:203.0.113.20"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostAsync(client, "203.0.113.20"));
        Assert.Equal(3, await CountAsync(factory));
    }

    /// <summary>
    /// Die Gesamtgrenze zählt nur Meldungen, die das Limit je Adresse und die Prüfung bestanden haben: Sonst könnte eine
    /// Adresse mit ungültigen Meldungen allen anderen das Melden verwehren.
    /// </summary>
    [Fact]
    public async Task Total_limit_counts_only_accepted_feedback()
    {
        await using var factory = App(feedback: new RateLimit(3, TimeSpan.FromMinutes(10)), total: new RateLimit(2, TimeSpan.FromHours(1)));
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, "203.0.113.30", FeedbackApi.Json(2099, "missing", null, " ")));
        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, "203.0.113.30", FeedbackApi.Json(2098, "missing", null, "x")));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "203.0.113.30"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostAsync(client, "203.0.113.30"));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "203.0.113.31"));
        using (var request = FeedbackApi.Post(Valid(), "203.0.113.32"))
        using (var response = await client.SendAsync(request, Cancellation))
        {
            await AssertTooManyAsync(response, TimeSpan.FromHours(1));
        }

        Assert.Equal(2, await CountAsync(factory));
    }

    /// <summary>Die Nachrichten für die Nutzungszahlen je Adresse; Katalog und Meldungen haben ihre eigenen Grenzen.</summary>
    [Fact]
    public async Task Usage_events_are_limited_per_address()
    {
        await using var factory = App(statistics: new RateLimit(2, TimeSpan.FromMinutes(10)));
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, "203.0.113.60"));
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, "203.0.113.60"));
        using (var request = UsageApi.Post(UsageApi.Started, "203.0.113.60"))
        using (var response = await client.SendAsync(request, Cancellation))
        {
            await AssertTooManyAsync(response, TimeSpan.FromMinutes(10));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await PostUsageAsync(client, "203.0.113.60", UsageApi.Completed));
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, "203.0.113.61"));
        Assert.Equal(HttpStatusCode.OK, await GetAsync(client, CatalogEndpoints.Path, "203.0.113.60"));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "203.0.113.60"));
        await using var db = factory.CreateDbContext();
        Assert.Equal(3, await db.DailyStats.SumAsync(stat => stat.Started + stat.Completed, Cancellation));
    }

    [Fact]
    public async Task Catalog_api_is_limited_per_address()
    {
        await using var factory = App(catalog: new RateLimit(2, TimeSpan.FromMinutes(1)));
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, await GetAsync(client, CatalogEndpoints.Path, "203.0.113.40"));
        Assert.Equal(HttpStatusCode.OK, await GetAsync(client, $"{CatalogEndpoints.Path}/2099", "203.0.113.40"));
        using (var request = Get($"{CatalogEndpoints.Path}/2099", "203.0.113.40"))
        using (var response = await client.SendAsync(request, Cancellation))
        {
            await AssertTooManyAsync(response, TimeSpan.FromMinutes(1));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await GetAsync(client, CatalogEndpoints.Path, "203.0.113.40"));
        Assert.Equal(HttpStatusCode.OK, await GetAsync(client, CatalogEndpoints.Path, "203.0.113.41"));

        // Die Meldungen und die Nachrichten für die Nutzungszahlen haben ihre eigenen Grenzen.
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "203.0.113.40"));
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, "203.0.113.40"));
    }

    /// <summary>Seiten, Dateien und <c>/health</c> bleiben ohne Grenze, auch wenn die Adresse ihre Grenzen erreicht hat.</summary>
    [Fact]
    public async Task Pages_files_and_health_are_not_limited()
    {
        await using var factory = App(
            catalog: new RateLimit(1, TimeSpan.FromMinutes(1)),
            feedback: new RateLimit(1, TimeSpan.FromMinutes(10)),
            statistics: new RateLimit(1, TimeSpan.FromMinutes(10)));
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, await GetAsync(client, CatalogEndpoints.Path, "203.0.113.50"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await GetAsync(client, CatalogEndpoints.Path, "203.0.113.50"));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, "203.0.113.50"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostAsync(client, "203.0.113.50"));
        Assert.Equal(HttpStatusCode.NoContent, await PostUsageAsync(client, "203.0.113.50"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostUsageAsync(client, "203.0.113.50"));

        foreach (var path in new[] { "/", "/fragebogen", "/so-funktioniert-taxbear", "/datenschutz", "/impressum", "/health", "/app.css" })
        {
            for (var i = 0; i < 3; i++)
            {
                Assert.Equal(HttpStatusCode.OK, await GetAsync(client, path, "203.0.113.50"));
            }
        }
    }

    private static string Valid() => FeedbackApi.Json(2099, "missing", null, FeedbackApi.Marker());

    private static async Task<HttpStatusCode> PostAsync(HttpClient client, string address, string? json = null)
    {
        using var request = FeedbackApi.Post(json ?? Valid(), address);
        using var response = await client.SendAsync(request, Cancellation);
        return response.StatusCode;
    }

    private static async Task<HttpStatusCode> PostUsageAsync(HttpClient client, string address, string json = UsageApi.Started)
    {
        using var request = UsageApi.Post(json, address);
        using var response = await client.SendAsync(request, Cancellation);
        return response.StatusCode;
    }

    private static HttpRequestMessage Get(string path, string address)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(ClientAddressFilter.Header, address);
        return request;
    }

    private static async Task<HttpStatusCode> GetAsync(HttpClient client, string path, string address)
    {
        using var request = Get(path, address);
        using var response = await client.SendAsync(request, Cancellation);
        return response.StatusCode;
    }

    /// <summary>429 als Problem, mit <c>Retry-After</c> in Sekunden und den Security-Headern.</summary>
    private static async Task AssertTooManyAsync(HttpResponseMessage response, TimeSpan window)
    {
        await FeedbackApi.ProblemAsync(response, HttpStatusCode.TooManyRequests, RateLimits.TooManyRequestsTitle);
        var retryAfter = int.Parse(Assert.Single(response.Headers.GetValues("Retry-After")), NumberStyles.None, CultureInfo.InvariantCulture);
        Assert.InRange(retryAfter, 1, (int)window.TotalSeconds);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.True(response.Headers.Contains("Content-Security-Policy"));
    }

    private static async Task<int> CountAsync(CatalogAppFactory factory)
    {
        await using var db = factory.CreateDbContext();
        return await db.Feedback.CountAsync(Cancellation);
    }

    private CatalogAppFactory App(RateLimit? catalog = null, RateLimit? feedback = null, RateLimit? total = null, RateLimit? statistics = null) =>
        new(postgres, "true", fixture.Directory)
        {
            TestServices = services => services.Configure<RateLimitSettings>(settings =>
            {
                settings.Catalog = catalog ?? settings.Catalog;
                settings.Feedback = feedback ?? settings.Feedback;
                settings.FeedbackTotal = total ?? settings.FeedbackTotal;
                settings.Statistics = statistics ?? settings.Statistics;
            }),
        };
}
