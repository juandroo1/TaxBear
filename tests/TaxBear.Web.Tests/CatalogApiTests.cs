using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using TaxBear.Catalog;
using TaxBear.Domain.Catalog;
using TaxBear.Tests.Shared;
using TaxBear.Web.Catalog;

namespace TaxBear.Web.Tests;

/// <summary>
/// Katalog-API mit dem erfundenen Testkatalog 2099 (Task 1.9): angebotene Steuerjahre (AK-1.2), öffentlich nur vollständig
/// verifizierte Abzüge (AK-6.2), im Demo-Modus (<c>TAXBEAR_SHOW_UNVERIFIED=true</c>) alles, markiert; Prüfung beim Start.
/// </summary>
public sealed class CatalogApiTests(PostgresServer postgres) : IDisposable
{
    private const string LoadedNothing = "Katalog geladen. Angebotene Steuerjahre: keine.";

    private const string ShowsUnverifiedWarning =
        "TAXBEAR_SHOW_UNVERIFIED=true: Demo-Modus. Die Katalog-API liefert auch Entwürfe und nicht verifizierte Angaben, gekennzeichnet.";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public async Task Draft_catalog_is_not_offered_publicly()
    {
        await using var factory = Factory(showUnverified: string.Empty);
        using var client = factory.CreateClient();

        var index = await CatalogApi.GetAsync(client, CatalogEndpoints.Path, CatalogContractJsonContext.Default.CatalogIndex);

        Assert.False(index.IncludesUnverified);
        Assert.Empty(index.Years);
        await CatalogApi.AssertNotOfferedAsync(client, "/api/catalog/2099");
        Assert.Contains(new LogEntry(CatalogSetup.LogCategory, LogLevel.Information, LoadedNothing), factory.Logs.Entries);
        Assert.DoesNotContain(factory.Logs.Entries, entry => entry.Category == CatalogSetup.LogCategory && entry.Level >= LogLevel.Warning);
    }

    /// <summary>AK-6.2: Öffentlich nur der vollständig verifizierte Abzug; AK-1.2: Stand der Daten im Index.</summary>
    [Fact]
    public async Task Published_catalog_offers_only_fully_verified_deductions_and_verified_parameters()
    {
        fixture.VerifyParameter("be", "testabzug.max", "2099-06-10");
        fixture.VerifyParameter("be", "testabzug.stichtag", "2099-06-11");
        fixture.VerifyParameter("ch", "testabzug.max", "2099-06-12");
        fixture.VerifyDeduction("testabzug", "2099-06-20");
        fixture.Publish();
        await using var factory = Factory(showUnverified: string.Empty);
        using var client = factory.CreateClient();

        var index = await CatalogApi.GetAsync(client, CatalogEndpoints.Path, CatalogContractJsonContext.Default.CatalogIndex);
        var catalog = await CatalogApi.GetAsync(client, "/api/catalog/2099", CatalogContractJsonContext.Default.TaxYearCatalog);

        Assert.False(index.IncludesUnverified);
        Assert.Equal(new OfferedTaxYear(2099, "published", "2099-06-20"), Assert.Single(index.Years));
        Assert.Equal("published", catalog.Status);
        Assert.Equal("2099-06-20", catalog.DataAsOf);
        Assert.False(catalog.IncludesUnverified);
        var deduction = Assert.Single(catalog.Deductions);
        Assert.Equal("testabzug", deduction.Id);
        Assert.True(deduction.Verified);
        Assert.Equal(["testabzug.max", "testabzug.stichtag"], catalog.Parameters["be"].Select(parameter => parameter.Key));
        Assert.Equal(["testabzug.max"], catalog.Parameters["ch"].Select(parameter => parameter.Key));
        Assert.Equal(6, catalog.Questions.Count);
        Assert.Contains(
            new LogEntry(CatalogSetup.LogCategory, LogLevel.Information, "Katalog geladen. Angebotene Steuerjahre: 2099 (published, Einträge: 1)."),
            factory.Logs.Entries);
    }

    [Fact]
    public async Task Show_unverified_offers_the_draft_and_warns_in_the_log()
    {
        await using var factory = Factory(showUnverified: "true");
        using var client = factory.CreateClient();

        var index = await CatalogApi.GetAsync(client, CatalogEndpoints.Path, CatalogContractJsonContext.Default.CatalogIndex);

        Assert.True(index.IncludesUnverified);
        Assert.Equal(new OfferedTaxYear(2099, "draft", null), Assert.Single(index.Years));
        Assert.Contains(new LogEntry(CatalogSetup.LogCategory, LogLevel.Warning, ShowsUnverifiedWarning), factory.Logs.Entries);
        Assert.Contains(
            new LogEntry(CatalogSetup.LogCategory, LogLevel.Information, "Katalog geladen. Angebotene Steuerjahre: 2099 (draft, Einträge: 2)."),
            factory.Logs.Entries);
    }

    /// <summary>Ein fehlerhafter Katalog wird nie ausgeliefert: web startet nicht, noch bevor es die Datenbank migriert.</summary>
    [Fact]
    public async Task Start_fails_before_the_migrations_when_the_catalog_has_errors()
    {
        fixture.Replace("deductions.yaml", "source: be-test-merkblatt, locator: \"Ziffer 10\"", "source: be-gibt-es-nicht, locator: \"Ziffer 10\"");
        var issues = CatalogValidator.Validate(fixture.Directory, CatalogFixture.Today).Issues;
        Assert.NotEmpty(issues);
        await using var factory = Factory(showUnverified: "true");

        var exception = Assert.Throws<InvalidOperationException>(factory.Start);

        Assert.Equal(
            string.Join(Environment.NewLine, [CatalogStore.FailureMessage(issues.Count), .. issues.Select(issue => issue.ToString())]),
            exception.Message);
        Assert.StartsWith($"Der Katalog hat {issues.Count} Fehler; web startet nicht. Details mit «catalog validate».", exception.Message, StringComparison.Ordinal);
        Assert.Contains("be-gibt-es-nicht", exception.Message, StringComparison.Ordinal);
        await using var db = factory.CreateDbContext();
        Assert.Empty(await db.Database.GetAppliedMigrationsAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("1")]
    [InlineData("true;")]
    public async Task Start_fails_with_an_invalid_show_unverified_value(string value)
    {
        await using var factory = Factory(showUnverified: value);

        var exception = Assert.Throws<InvalidOperationException>(factory.Start);

        Assert.Equal($"TAXBEAR_SHOW_UNVERIFIED muss true oder false sein, nicht «{value}».", exception.Message);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("  ", false)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    [InlineData("true", true)]
    [InlineData("TRUE", true)]
    public void Show_unverified_is_off_unless_set_to_true(string? value, bool expected) =>
        Assert.Equal(expected, CatalogSetup.ShowUnverified(value));

    private CatalogAppFactory Factory(string showUnverified) => new(postgres, showUnverified, fixture.Directory);
}

/// <summary>
/// Die App mit dem Testkatalog 2099 als Entwurf im Demo-Modus (<c>TAXBEAR_SHOW_UNVERIFIED=true</c>), für alle Tests der
/// Klasse.
/// </summary>
public sealed class DraftCatalogApp : IAsyncDisposable
{
    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public DraftCatalogApp(PostgresServer postgres)
    {
        Factory = new CatalogAppFactory(postgres, "true", fixture.Directory);
        Expected = JsonSerializer.SerializeToUtf8Bytes(
            CatalogExport.Export(CatalogValidator.Validate(fixture.Directory, CatalogFixture.Today).Years.Single(), includeUnverified: true),
            CatalogContractJsonContext.Default.TaxYearCatalog);
    }

    /// <summary>Das JSON, das die API für 2099 liefern muss: der Export des Testkatalogs mit allen Angaben.</summary>
    internal byte[] Expected { get; }

    internal CatalogAppFactory Factory { get; }

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        fixture.Dispose();
    }
}

/// <summary>HTTP der Katalog-API: JSON, 404 als Problem, ETag und 304, Kompression, Security-Header.</summary>
public sealed class CatalogApiHttpTests(DraftCatalogApp app) : IClassFixture<DraftCatalogApp>
{
    private const string YearPath = "/api/catalog/2099";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Catalog_is_the_export_of_the_catalog_files()
    {
        using var client = app.Factory.CreateClient();

        using var response = await client.GetAsync(YearPath, Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("utf-8", response.Content.Headers.ContentType?.CharSet);
        Assert.Empty(response.Content.Headers.ContentEncoding);
        Assert.Equal(app.Expected, await response.Content.ReadAsByteArrayAsync(Cancellation));
    }

    [Fact]
    public async Task Years_that_are_not_offered_are_not_found()
    {
        using var client = app.Factory.CreateClient();

        foreach (var year in new[] { "2098", "2100", "02099", "+2099", "2099.0", "abc", "99999999999" })
        {
            await CatalogApi.AssertNotOfferedAsync(client, $"{CatalogEndpoints.Path}/{year}");
        }
    }

    /// <summary>Der Browser fragt mit dem ETag nach; ändert sich nichts, kommt 304 ohne Inhalt.</summary>
    [Fact]
    public async Task Browser_revalidates_with_the_etag()
    {
        using var client = app.Factory.CreateClient();
        using var first = await client.GetAsync(YearPath, Cancellation);
        var etag = first.Headers.ETag;
        Assert.NotNull(etag);
        Assert.True(etag.IsWeak);
        Assert.True(first.Headers.CacheControl?.NoCache);
        Assert.Contains("Accept-Encoding", first.Headers.Vary);

        foreach (var (ifNoneMatch, expected) in new[]
        {
            (etag.ToString(), HttpStatusCode.NotModified),
            (etag.Tag, HttpStatusCode.NotModified),
            ("*", HttpStatusCode.NotModified),
            ($"W/\"anders\", {etag}", HttpStatusCode.NotModified),
            ("W/\"anders\"", HttpStatusCode.OK),
        })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, YearPath);
            request.Headers.TryAddWithoutValidation("If-None-Match", ifNoneMatch);
            using var response = await client.SendAsync(request, Cancellation);

            Assert.True(expected == response.StatusCode, $"If-None-Match: {ifNoneMatch} → {response.StatusCode}");
            Assert.Equal(etag, response.Headers.ETag);
            Assert.True(response.Headers.CacheControl?.NoCache);
            if (expected == HttpStatusCode.NotModified)
            {
                Assert.Empty(await response.Content.ReadAsByteArrayAsync(Cancellation));
            }
        }
    }

    [Fact]
    public async Task Index_and_catalog_have_different_etags()
    {
        using var client = app.Factory.CreateClient();

        using var index = await client.GetAsync(CatalogEndpoints.Path, Cancellation);
        using var catalog = await client.GetAsync(YearPath, Cancellation);

        Assert.NotNull(index.Headers.ETag);
        Assert.NotEqual(index.Headers.ETag, catalog.Headers.ETag);
    }

    /// <summary>Brotli vor gzip, bei gleicher Gewichtung; das ETag ist für alle Codierungen dasselbe.</summary>
    [Theory]
    [InlineData(null, null)]
    [InlineData("identity", null)]
    [InlineData("deflate", null)]
    [InlineData("gzip", "gzip")]
    [InlineData("br", "br")]
    [InlineData("gzip, deflate, br, zstd", "br")]
    [InlineData("br;q=0.5, gzip", "gzip")]
    [InlineData("gzip;q=0.8, br;q=0.8", "br")]
    [InlineData("*", "br")]
    [InlineData("*;q=0.2, gzip;q=0.5", "gzip")]
    [InlineData("br;q=0, gzip;q=0", null)]
    [InlineData("BR", "br")]
    public async Task Catalog_is_compressed_as_the_browser_accepts(string? acceptEncoding, string? expected)
    {
        using var client = app.Factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, YearPath);
        if (acceptEncoding is not null)
        {
            request.Headers.TryAddWithoutValidation("Accept-Encoding", acceptEncoding);
        }

        using var plain = await client.GetAsync(YearPath, Cancellation);
        using var response = await client.SendAsync(request, Cancellation);

        string[] encodings = expected is null ? [] : [expected];
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(encodings, response.Content.Headers.ContentEncoding);
        Assert.Equal(plain.Headers.ETag, response.Headers.ETag);
        var body = await response.Content.ReadAsByteArrayAsync(Cancellation);
        Assert.Equal(app.Expected, CatalogApi.Decode(body, expected));
        if (expected is not null)
        {
            Assert.True(body.Length < app.Expected.Length / 3, $"{expected}: {body.Length} von {app.Expected.Length} Bytes");
        }
    }

    [Theory]
    [InlineData(CatalogEndpoints.Path)]
    [InlineData(YearPath)]
    [InlineData("/api/catalog/2098")]
    public async Task Api_responses_carry_the_security_headers(string path)
    {
        using var client = app.Factory.CreateClient();

        using var response = await client.GetAsync(path, Cancellation);

        Assert.True(response.Headers.Contains("Content-Security-Policy"), path);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }
}

/// <summary>Katalog-API mit dem Katalog im Repository, wie im Image.</summary>
public sealed class RepositoryCatalogApiTests(PostgresServer postgres)
{
    private static readonly Lazy<CatalogValidationResult> Repository = new(() =>
        CatalogValidator.Validate(RepositoryLayout.PathOf("catalog"), DateOnly.FromDateTime(DateTime.UtcNow)));

    /// <summary>
    /// AK-1.2: Öffentlich angeboten sind genau die veröffentlichten Steuerjahre mit Fragekarten (Spec 002, AK-1.3); Entwürfe
    /// gibt es nicht.
    /// </summary>
    [Fact]
    public async Task Public_api_offers_exactly_the_published_years()
    {
        await using var factory = new CatalogAppFactory(postgres, showUnverified: string.Empty);
        using var client = factory.CreateClient();

        var index = await CatalogApi.GetAsync(client, CatalogEndpoints.Path, CatalogContractJsonContext.Default.CatalogIndex);

        Assert.False(index.IncludesUnverified);
        Assert.Equal(
            Repository.Value.Years.Where(year => year.Catalog?.Status == CatalogExport.Published && HasCards(year)).Select(year => year.TaxYear),
            index.Years.Select(year => year.TaxYear));
        foreach (var offered in index.Years)
        {
            var catalog = await CatalogApi.GetAsync(client, $"{CatalogEndpoints.Path}/{offered.TaxYear}", CatalogContractJsonContext.Default.TaxYearCatalog);
            Assert.All(catalog.Deductions, deduction => Assert.True(deduction.Verified));
            Assert.All(catalog.Parameters.Values.SelectMany(list => list), parameter => Assert.True(parameter.Verified));
        }

        foreach (var other in Repository.Value.Years.Where(year => !index.Years.Any(offered => offered.TaxYear == year.TaxYear)))
        {
            await CatalogApi.AssertNotOfferedAsync(client, $"{CatalogEndpoints.Path}/{other.TaxYear}");
        }
    }

    /// <summary>
    /// Demo-Modus (Spec 002, Task 1.1): jedes Steuerjahr mit Fragekarten, auch Entwürfe, mit allen Einträgen. Ein Steuerjahr
    /// ohne Fragekarten wie der leere Entwurf 2027 nicht (Spec 002, AK-1.3).
    /// </summary>
    [Fact]
    public async Task Demo_mode_offers_every_year_with_question_cards_with_all_entries()
    {
        await using var factory = new CatalogAppFactory(postgres, showUnverified: "true");
        using var client = factory.CreateClient();

        var index = await CatalogApi.GetAsync(client, CatalogEndpoints.Path, CatalogContractJsonContext.Default.CatalogIndex);

        Assert.True(index.IncludesUnverified);
        Assert.Contains(2026, index.Years.Select(year => year.TaxYear));
        Assert.Equal(Repository.Value.Years.Where(HasCards).Select(year => year.TaxYear), index.Years.Select(year => year.TaxYear));
        foreach (var year in Repository.Value.Years.Where(year => !HasCards(year)))
        {
            await CatalogApi.AssertNotOfferedAsync(client, $"{CatalogEndpoints.Path}/{year.TaxYear}");
        }

        foreach (var year in Repository.Value.Years.Where(HasCards))
        {
            var catalog = await CatalogApi.GetAsync(client, $"{CatalogEndpoints.Path}/{year.TaxYear}", CatalogContractJsonContext.Default.TaxYearCatalog);
            Assert.Equal(year.Deductions!.Deductions.Select(deduction => deduction.Id), catalog.Deductions.Select(deduction => deduction.Id));
            Assert.Equal(year.Questions!.Questions.Count, catalog.Questions.Count);
            Assert.True(catalog.IncludesUnverified);
        }
    }

    private static bool HasCards(CatalogYearResult year) => year.Questions is { Cards.Count: > 0 };
}

/// <summary>Aufrufe der Katalog-API in den Tests.</summary>
internal static class CatalogApi
{
    public static async Task<T> GetAsync<T>(HttpClient client, string path, JsonTypeInfo<T> type)
    {
        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode}");
        Assert.Equal(new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" }, response.Content.Headers.ContentType);
        return JsonSerializer.Deserialize(await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken), type)
            ?? throw new InvalidOperationException($"{path} lieferte null.");
    }

    /// <summary>404 als Problem im JSON (RFC 9457), nicht die HTML-Seite «nicht gefunden».</summary>
    public static async Task AssertNotOfferedAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{path}: {response.StatusCode}");
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(CatalogEndpoints.NotOfferedTitle, problem.RootElement.GetProperty("title").GetString());
        Assert.Equal(404, problem.RootElement.GetProperty("status").GetInt32());
    }

    public static byte[] Decode(byte[] body, string? encoding)
    {
        if (encoding is null)
        {
            return body;
        }

        using var input = new MemoryStream(body);
        using Stream decoder = encoding == "br"
            ? new BrotliStream(input, CompressionMode.Decompress)
            : new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        decoder.CopyTo(output);
        return output.ToArray();
    }
}
