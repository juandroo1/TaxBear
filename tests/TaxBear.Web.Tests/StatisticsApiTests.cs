using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using TaxBear.Data;
using TaxBear.Tests.Shared;
using TaxBear.Web.Security;
using TaxBear.Web.Statistics;

namespace TaxBear.Web.Tests;

/// <summary>
/// <c>POST /api/stats/event</c> (Task 5.3, AK-8.3; Entscheidungsprotokoll vom 2026-12-15): Der Server zählt die Ereignisse
/// «started» und «completed» zum Kalendertag in Schweizer Zeit. Alles andere lehnt er ab, ohne etwas zu zählen, und nichts
/// aus einer Anfrage kommt ins Log. Jeder Test zählt an eigenen Tagen, damit die Tests der Klasse einander nicht stören.
/// </summary>
public sealed class StatisticsApiTests(StatisticsApp app) : IClassFixture<StatisticsApp>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>Bodies, die keine Nachricht für die Nutzungszahlen sind.</summary>
    public static TheoryData<string> Invalid => new()
    {
        """{"event":"Started"}""",
        """{"event":"STARTED"}""",
        """{"event":" started"}""",
        """{"event":"begun"}""",
        """{"event":""}""",
        """{"event":null}""",
        """{"event":1}""",
        """{"event":["started"]}""",
        """{"event":"started","year":2026}""",
        """{"event":"completed","answers":{"einkommen":85000}}""",
        """{"event":"started","id":"0194b8c2-5a1e-7d3f-9c4b-2e8f6a1d3c5b"}""",
        """{"event":"started","event":"completed"}""",
        """{"Event":"started"}""",
        """{}""",
        """[]""",
        """null""",
        "\"started\"",
        """{"event":"started"}x""",
        """x""",
        "",
    };

    /// <summary>
    /// Der Tag beginnt um Mitternacht in der Schweiz: im Winter um 23 Uhr UTC, im Sommer um 22 Uhr UTC. Der Tag daneben
    /// bleibt leer.
    /// </summary>
    [Theory]
    [InlineData("2026-12-15T22:59:59Z", "2026-12-15", "2026-12-16")]
    [InlineData("2026-12-17T23:00:00Z", "2026-12-18", "2026-12-17")]
    [InlineData("2027-06-30T21:59:59Z", "2027-06-30", "2027-07-01")]
    [InlineData("2027-07-02T22:00:00Z", "2027-07-03", "2027-07-02")]
    public async Task Counts_on_the_calendar_day_in_switzerland(string now, string day, string otherDay)
    {
        app.Clock.Now = DateTimeOffset.Parse(now, CultureInfo.InvariantCulture);

        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(UsageApi.Started));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(UsageApi.Completed));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(UsageApi.Started));

        var counts = await app.CountsAsync();
        Assert.Equal((2, 1), counts[DateOnly.Parse(day, CultureInfo.InvariantCulture)]);
        Assert.False(counts.ContainsKey(DateOnly.Parse(otherDay, CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Gleichzeitige Nachrichten zum selben Tag gehen nicht verloren. Zu acht gleichzeitig: Jede Anfrage braucht eine
    /// Verbindung, und der Test-Container teilt seine Verbindungen mit den Tests, die parallel laufen.
    /// </summary>
    [Fact]
    public async Task Counts_concurrent_messages_exactly()
    {
        app.Clock.Now = new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);
        using var client = app.Factory.CreateClient();
        var messages = Enumerable.Repeat(UsageApi.Started, 40).Concat(Enumerable.Repeat(UsageApi.Completed, 25)).ToList();
        var statuses = new ConcurrentBag<HttpStatusCode>();

        await Parallel.ForEachAsync(
            messages,
            new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = Cancellation },
            async (json, cancellationToken) =>
            {
                using var request = UsageApi.Post(json);
                using var response = await client.SendAsync(request, cancellationToken);
                statuses.Add(response.StatusCode);
            });

        Assert.Equal(65, statuses.Count);
        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.NoContent, status));
        Assert.Equal((40, 25), (await app.CountsAsync())[new DateOnly(2027, 1, 10)]);
    }

    [Theory]
    [MemberData(nameof(Invalid))]
    public async Task Rejects_bodies_that_are_no_usage_event(string body)
    {
        app.Clock.Now = new DateTimeOffset(2027, 1, 12, 12, 0, 0, TimeSpan.Zero);
        var before = await app.CountsAsync();
        using var client = app.Factory.CreateClient();
        using var request = UsageApi.Post(body);

        using var response = await client.SendAsync(request, Cancellation);

        await FeedbackApi.ProblemAsync(response, HttpStatusCode.BadRequest, StatisticsEndpoints.InvalidTitle);
        Assert.Equal(before, await app.CountsAsync());
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/x-www-form-urlencoded")]
    [InlineData("multipart/form-data; boundary=x")]
    [InlineData("application/xml")]
    [InlineData(null)]
    public async Task Takes_only_json(string? contentType)
    {
        app.Clock.Now = new DateTimeOffset(2027, 1, 13, 12, 0, 0, TimeSpan.Zero);
        var before = await app.CountsAsync();
        using var client = app.Factory.CreateClient();
        using var request = UsageApi.Post(UsageApi.Started);
        request.Content!.Headers.ContentType = contentType is null ? null : MediaTypeHeaderValue.Parse(contentType);

        using var response = await client.SendAsync(request, Cancellation);

        await FeedbackApi.ProblemAsync(response, HttpStatusCode.UnsupportedMediaType, StatisticsEndpoints.UnsupportedMediaTypeTitle);
        Assert.Equal(before, await app.CountsAsync());
    }

    /// <summary>JSON auch ohne Zeichensatz; ein Antiforgery-Token braucht es nicht.</summary>
    [Theory]
    [InlineData("application/json", "2027-01-14")]
    [InlineData("application/json; charset=utf-8", "2027-01-15")]
    public async Task Takes_json_without_an_antiforgery_token(string contentType, string day)
    {
        var date = DateOnly.Parse(day, CultureInfo.InvariantCulture);
        app.Clock.Now = new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
        using var client = app.Factory.CreateClient();
        using var request = UsageApi.Post(UsageApi.Completed);
        request.Content!.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);

        using var response = await client.SendAsync(request, Cancellation);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal((0, 1), (await app.CountsAsync())[date]);
    }

    /// <summary>Höchstens 1 KB, auch wenn der Client die Länge nicht ankündigt.</summary>
    [Theory]
    [InlineData(true, "2027-01-16")]
    [InlineData(false, "2027-01-17")]
    public async Task Takes_at_most_1_kilobyte(bool announcesLength, string day)
    {
        var date = DateOnly.Parse(day, CultureInfo.InvariantCulture);
        app.Clock.Now = new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
        // Der entschiedene Wert, nicht die Konstante aus dem Code: Sonst wüchse der Test mit, wenn sie sich ändert.
        const int limit = 1024;
        var exact = Encoding.UTF8.GetBytes(UsageApi.Started + new string(' ', limit - UsageApi.Started.Length));
        var tooLarge = Encoding.UTF8.GetBytes(UsageApi.Started + new string(' ', limit + 1 - UsageApi.Started.Length));
        Assert.Equal(limit, exact.Length);
        Assert.Equal(limit + 1, tooLarge.Length);

        using (var response = await SendBytesAsync(tooLarge, announcesLength))
        {
            await FeedbackApi.ProblemAsync(response, HttpStatusCode.RequestEntityTooLarge, StatisticsEndpoints.TooLargeTitle);
            Assert.False((await app.CountsAsync()).ContainsKey(date));
        }

        using (var response = await SendBytesAsync(exact, announcesLength))
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal((1, 0), (await app.CountsAsync())[date]);
        }
    }

    /// <summary>
    /// Nur POST. Auf GET zeigt der Server die Seite «nicht gefunden», weil StatusCodePages sie für die 405 ohne Inhalt
    /// ausführt; auf andere Methoden bleibt es bei 405.
    /// </summary>
    [Theory]
    [InlineData("GET", HttpStatusCode.NotFound, "text/html")]
    [InlineData("PUT", HttpStatusCode.MethodNotAllowed, null)]
    [InlineData("DELETE", HttpStatusCode.MethodNotAllowed, null)]
    [InlineData("PATCH", HttpStatusCode.MethodNotAllowed, null)]
    public async Task Takes_only_post(string method, HttpStatusCode expected, string? mediaType)
    {
        app.Clock.Now = new DateTimeOffset(2027, 1, 18, 12, 0, 0, TimeSpan.Zero);
        var before = await app.CountsAsync();
        using var client = app.Factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), StatisticsEndpoints.Path)
        {
            Content = method == "GET" ? null : new StringContent(UsageApi.Started, Encoding.UTF8, "application/json"),
        };

        using var response = await client.SendAsync(request, Cancellation);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(mediaType, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(before, await app.CountsAsync());
    }

    /// <summary>
    /// Der Server setzt kein Cookie und schreibt weder die Adresse noch etwas aus dem Body ins Log, auch nicht bei
    /// abgelehnten Nachrichten (plan.md, Abschnitt 6: keine IDs, keine Cookies).
    /// </summary>
    [Fact]
    public async Task Sets_no_cookie_and_logs_nothing_from_the_request()
    {
        app.Clock.Now = new DateTimeOffset(2027, 1, 19, 12, 0, 0, TimeSpan.Zero);
        const string Address = "198.51.100.77";
        const string Marker = "marker-4b1d9e";
        var before = app.Factory.Logs.Entries.Count;
        using var client = app.Factory.CreateClient();

        foreach (var (json, status) in new[]
        {
            (UsageApi.Started, HttpStatusCode.NoContent),
            ($$"""{"event":"{{Marker}}"}""", HttpStatusCode.BadRequest),
            ($$"""{"event":"started","{{Marker}}":1}""", HttpStatusCode.BadRequest),
        })
        {
            using var request = UsageApi.Post(json, Address);
            using var response = await client.SendAsync(request, Cancellation);
            Assert.Equal(status, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
        }

        var logged = app.Factory.Logs.Entries.Skip(before).Select(entry => entry.Message).ToList();
        Assert.DoesNotContain(logged, message => message.Contains(Marker, StringComparison.Ordinal));
        Assert.DoesNotContain(logged, message => message.Contains(Address, StringComparison.Ordinal));
    }

    private async Task<HttpStatusCode> PostAsync(string json)
    {
        using var client = app.Factory.CreateClient();
        using var request = UsageApi.Post(json);
        using var response = await client.SendAsync(request, Cancellation);
        return response.StatusCode;
    }

    private async Task<HttpResponseMessage> SendBytesAsync(byte[] body, bool announcesLength)
    {
        using var client = app.Factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, StatisticsEndpoints.Path)
        {
            Content = announcesLength ? new ByteArrayContent(body) : new UnknownLengthContent(body),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
        Assert.Equal(announcesLength ? body.Length : null, request.Content.Headers.ContentLength);
        return await client.SendAsync(request, Cancellation);
    }

    /// <summary>Body ohne angekündigte Länge, wie bei <c>Transfer-Encoding: chunked</c>.</summary>
    private sealed class UnknownLengthContent(byte[] body) : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(body).AsTask();

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }
}

/// <summary>Tests der Nutzungszahlen, die eine eigene App brauchen.</summary>
public sealed class StatisticsApiOwnAppTests(PostgresServer postgres) : IDisposable
{
    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    /// <summary>
    /// Kann der Server nicht zählen, antwortet er mit einem Problem; im Log steht, dass es nicht ging, aber nicht die
    /// Adresse, auch nicht in den Ausnahmen von EF und Npgsql.
    /// </summary>
    [Fact]
    public async Task Failed_count_is_a_problem_without_the_address_in_the_log()
    {
        await using var factory = new CatalogAppFactory(postgres, "true", fixture.Directory);
        factory.Start();
        await using (var db = factory.CreateDbContext())
        {
            await db.Database.ExecuteSqlRawAsync("DROP TABLE daily_stats", TestContext.Current.CancellationToken);
        }

        using var client = factory.CreateClient();
        using var request = UsageApi.Post(UsageApi.Started, "198.51.100.43");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await FeedbackApi.ProblemAsync(response, HttpStatusCode.InternalServerError, StatisticsEndpoints.CountFailedTitle);
        Assert.Contains(
            new LogEntry(StatisticsEndpoints.LogCategory, LogLevel.Error, "Ein Zähler konnte nicht erhöht werden."),
            factory.Logs.Entries);
        Assert.NotEmpty(factory.Logs.Exceptions);
        var logged = factory.Logs.Entries.Select(entry => entry.Message).Concat(factory.Logs.Exceptions).ToList();
        Assert.DoesNotContain(logged, text => text.Contains("198.51.100.43", StringComparison.Ordinal));
    }
}

/// <summary>Die App mit dem Testkatalog 2099, einer Uhr, die die Tests stellen, und einer Grenze, die sie nicht erreichen.</summary>
public sealed class StatisticsApp : IAsyncLifetime
{
    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public StatisticsApp(PostgresServer postgres)
    {
        Factory = new CatalogAppFactory(postgres, "true", fixture.Directory)
        {
            TestServices = services =>
            {
                services.AddSingleton<TimeProvider>(Clock);
                services.Configure<RateLimitSettings>(settings => settings.Statistics = new RateLimit(10_000, TimeSpan.FromMinutes(10)));
            },
        };
    }

    /// <summary>Die Uhr der App; beim Start der Tag des Testkatalogs, damit seine Abrufdaten nicht in der Zukunft liegen.</summary>
    internal SettableTimeProvider Clock { get; } = new(new DateTimeOffset(CatalogFixture.Today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));

    internal CatalogAppFactory Factory { get; }

    /// <summary>Die Zähler aller Tage in der Datenbank der App.</summary>
    internal async Task<Dictionary<DateOnly, (int Started, int Completed)>> CountsAsync()
    {
        await using var db = Factory.CreateDbContext();
        var rows = await db.DailyStats.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
        return rows.ToDictionary(row => row.Day, row => (row.Started, row.Completed));
    }

    /// <summary>Startet die App vor dem ersten Test: Erst ihr Start legt die Tabelle an.</summary>
    public ValueTask InitializeAsync()
    {
        Factory.Start();
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        fixture.Dispose();
    }
}

/// <summary>Hilfen für Anfragen an <c>POST /api/stats/event</c>.</summary>
internal static class UsageApi
{
    public const string Started = """{"event":"started"}""";

    public const string Completed = """{"event":"completed"}""";

    /// <param name="address">Adresse des Clients für das Rate-Limiting; ohne kennt der Test-Server keine.</param>
    public static HttpRequestMessage Post(string json, string? address = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, StatisticsEndpoints.Path)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        if (address is not null)
        {
            request.Headers.Add(ClientAddressFilter.Header, address);
        }

        return request;
    }
}
