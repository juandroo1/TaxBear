using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

using TaxBear.Tests.Shared;

namespace TaxBear.E2E;

/// <summary>
/// Katalog-API im laufenden Stack (Task 1.9): Das Image enthält die Kataloge aller Steuerjahre. Angeboten sind die
/// veröffentlichten (AK-1.2), im Demo-Modus (<c>TAXBEAR_SHOW_UNVERIFIED=true</c>) auch Entwürfe, nie ein Steuerjahr ohne
/// Fragekarten (Spec 002, AK-1.3); die Antworten kommen komprimiert und mit ETag.
/// </summary>
public sealed partial class CatalogApiTests(StackFixture stack)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Api_offers_the_years_of_its_mode_that_have_question_cards()
    {
        using var client = new HttpClient { BaseAddress = stack.BaseUrl };

        var (includesUnverified, offered) = await IndexAsync(client);

        var repository = RepositoryYears();
        Assert.Equal(repository.Where(year => (includesUnverified || year.Published) && year.HasCards).Select(year => year.TaxYear), offered);
        foreach (var year in repository)
        {
            using var response = await client.GetAsync($"/api/catalog/{year.TaxYear}", Cancellation);
            if (offered.Contains(year.TaxYear))
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                using var catalog = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(Cancellation));
                Assert.Equal(year.TaxYear, catalog.RootElement.GetProperty("taxYear").GetInt32());
                Assert.Equal(includesUnverified, catalog.RootElement.GetProperty("includesUnverified").GetBoolean());
            }
            else
            {
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            }
        }
    }

    /// <summary>Der Browser erhält Brotli und fragt mit dem ETag nach; ohne Änderung kommt 304.</summary>
    [Fact]
    public async Task Api_answers_compressed_and_revalidates_with_the_etag()
    {
        using var client = new HttpClient { BaseAddress = stack.BaseUrl };
        var (_, offered) = await IndexAsync(client);

        foreach (var path in offered.Select(year => $"/api/catalog/{year}").Prepend("/api/catalog"))
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.TryAddWithoutValidation("Accept-Encoding", "gzip, deflate, br, zstd");
            using var response = await client.SendAsync(request, Cancellation);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(["br"], response.Content.Headers.ContentEncoding);
            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
            Assert.True(response.Headers.CacheControl?.NoCache, path);
            var etag = response.Headers.ETag;
            Assert.NotNull(etag);
            Assert.True(etag.IsWeak, path);
            await using (var body = new BrotliStream(await response.Content.ReadAsStreamAsync(Cancellation), CompressionMode.Decompress))
            {
                using var json = await JsonDocument.ParseAsync(body, cancellationToken: Cancellation);
                Assert.Equal(JsonValueKind.Object, json.RootElement.ValueKind);
            }

            using var again = new HttpRequestMessage(HttpMethod.Get, path);
            again.Headers.IfNoneMatch.Add(etag);
            using var revalidated = await client.SendAsync(again, Cancellation);

            Assert.Equal(HttpStatusCode.NotModified, revalidated.StatusCode);
            Assert.Equal(etag, revalidated.Headers.ETag);
        }
    }

    private static async Task<(bool IncludesUnverified, List<int> Years)> IndexAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/catalog", Cancellation);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var index = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(Cancellation));
        return (
            index.RootElement.GetProperty("includesUnverified").GetBoolean(),
            [.. index.RootElement.GetProperty("years").EnumerateArray().Select(year => year.GetProperty("taxYear").GetInt32())]);
    }

    /// <summary>
    /// Steuerjahre im Repository mit ihrem Status aus <c>catalog.yaml</c> und ob <c>questions.yaml</c> Fragekarten hat,
    /// aufsteigend.
    /// </summary>
    private static List<(int TaxYear, bool Published, bool HasCards)> RepositoryYears() =>
    [
        .. Directory.GetDirectories(RepositoryLayout.PathOf("catalog"))
            .Select(Path.GetFileName)
            .Where(name => name is not null && YearFolder().IsMatch(name))
            .Select(name => (
                TaxYear: int.Parse(name!, CultureInfo.InvariantCulture),
                Published: Status().Match(File.ReadAllText(RepositoryLayout.PathOf($"catalog/{name}/catalog.yaml"))).Groups[1].Value == "published",
                HasCards: HasCards(File.ReadAllText(RepositoryLayout.PathOf($"catalog/{name}/questions.yaml")))))
            .OrderBy(year => year.TaxYear),
    ];

    // Ohne Fragekarten steht in questions.yaml «cards: []», sonst folgt eine Liste.
    private static bool HasCards(string questions)
    {
        Assert.Matches(CardsKey(), questions);
        return !EmptyCards().IsMatch(questions);
    }

    [GeneratedRegex(@"^\d{4}$")]
    private static partial Regex YearFolder();

    [GeneratedRegex(@"^status:\s*(\S+)", RegexOptions.Multiline)]
    private static partial Regex Status();

    [GeneratedRegex(@"^cards:", RegexOptions.Multiline)]
    private static partial Regex CardsKey();

    [GeneratedRegex(@"^cards:[ \t]*\[[ \t]*\][ \t]*$", RegexOptions.Multiline)]
    private static partial Regex EmptyCards();
}
