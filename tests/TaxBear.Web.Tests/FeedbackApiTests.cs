using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using TaxBear.Data;
using TaxBear.Domain.Feedback;
using TaxBear.Tests.Shared;
using TaxBear.Web.Feedback;
using TaxBear.Web.Security;

using FeedbackRow = TaxBear.Data.Feedback;

namespace TaxBear.Web.Tests;

/// <summary>
/// <c>POST /api/feedback</c> mit dem erfundenen Testkatalog 2099 (Task 5.2, AK-5.1; Entscheidungsprotokoll vom
/// 2026-12-15): Gespeichert werden genau Text, Art, Abzug, Steuerjahr und der Zeitpunkt des Servers. Alles andere lehnt der
/// Server ab, ohne etwas zu speichern, und nichts davon kommt ins Log.
/// </summary>
public sealed class FeedbackApiTests(FeedbackApp app) : IClassFixture<FeedbackApp>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>Bodies, die keine Meldung sind: weitere, fehlende oder doppelte Felder, falsche Typen, kein JSON.</summary>
    public static TheoryData<string> Unreadable => new()
    {
        """{"year":2099,"kind":"missing","ruleId":null,"message":"x","answers":{"einkommen":85000}}""",
        """{"year":2099,"kind":"missing","ruleId":null,"message":"x","ip":"203.0.113.1"}""",
        """{"year":2099,"kind":"missing","message":"x"}""",
        """{"year":2099,"kind":"missing","ruleId":null}""",
        """{"kind":"missing","ruleId":null,"message":"x"}""",
        """{"year":2099,"year":2098,"kind":"missing","ruleId":null,"message":"x"}""",
        """{"Year":2099,"kind":"missing","ruleId":null,"message":"x"}""",
        """{"year":2099,"kind":null,"ruleId":null,"message":"x"}""",
        """{"year":2099,"kind":"missing","ruleId":null,"message":null}""",
        """{"year":"2099","kind":"missing","ruleId":null,"message":"x"}""",
        """{"year":2099.5,"kind":"missing","ruleId":null,"message":"x"}""",
        """{"year":2099,"kind":"missing","ruleId":null,"message":["x"]}""",
        """[]""",
        """null""",
        """x""",
        "",
    };

    /// <summary>Meldungen, die der Server liest, aber nicht annimmt: das Feld und der Fehler dazu.</summary>
    public static TheoryData<string, string, string> Invalid => new()
    {
        { FeedbackApi.Json(2098, "missing", null, "x"), "year", FeedbackValidation.YearError },
        { FeedbackApi.Json(2026, "missing", null, "x"), "year", FeedbackValidation.YearError },
        { FeedbackApi.Json(2099, "other", null, "x"), "kind", FeedbackValidation.KindError },
        { FeedbackApi.Json(2099, "Wrong", "testabzug", "x"), "kind", FeedbackValidation.KindError },
        { FeedbackApi.Json(2099, "", null, "x"), "kind", FeedbackValidation.KindError },
        { FeedbackApi.Json(2099, "wrong", null, "x"), "ruleId", FeedbackValidation.RuleMissingError },
        { FeedbackApi.Json(2099, "wrong", "", "x"), "ruleId", FeedbackValidation.RuleMissingError },
        { FeedbackApi.Json(2099, "wrong", "gibt-es-nicht", "x"), "ruleId", FeedbackValidation.RuleUnknownError },
        { FeedbackApi.Json(2099, "wrong", "TESTABZUG", "x"), "ruleId", FeedbackValidation.RuleUnknownError },
        { FeedbackApi.Json(2099, "wrong", "testabzug ", "x"), "ruleId", FeedbackValidation.RuleUnknownError },
        { FeedbackApi.Json(2099, "missing", "testabzug", "x"), "ruleId", FeedbackValidation.RuleNotExpectedError },
        { FeedbackApi.Json(2099, "missing", "", "x"), "ruleId", FeedbackValidation.RuleNotExpectedError },
        { FeedbackApi.Json(2099, "missing", null, ""), "message", FeedbackValidation.MessageEmptyError },
        { FeedbackApi.Json(2099, "missing", null, " \r\n\t \n"), "message", FeedbackValidation.MessageEmptyError },
        { FeedbackApi.Json(2099, "missing", null, new string('a', 1001)), "message", FeedbackValidation.MessageTooLongError },
        { FeedbackApi.Json(2099, "missing", null, string.Concat(Enumerable.Repeat("😀", 500)) + "a"), "message", FeedbackValidation.MessageTooLongError },
        { FeedbackApi.Json(2099, "missing", null, "Farbe \u001b[31mrot"), "message", FeedbackValidation.MessageControlError },
        { FeedbackApi.Json(2099, "missing", null, "Null \0 Byte"), "message", FeedbackValidation.MessageControlError },
        { FeedbackApi.Json(2099, "missing", null, "Glocke \u0007"), "message", FeedbackValidation.MessageControlError },
        { FeedbackApi.Json(2099, "missing", null, "Löschen \u007f"), "message", FeedbackValidation.MessageControlError },
        { FeedbackApi.Json(2099, "missing", null, "Steuerfolge \u009b31m"), "message", FeedbackValidation.MessageControlError },
    };

    [Fact]
    public async Task Saves_text_kind_rule_year_and_the_time_of_the_server()
    {
        var marker = FeedbackApi.Marker();

        using var response = await SendAsync(FeedbackApi.Json(2099, "wrong", "testabzug", $"  {marker}\r\nZweite Zeile\rDritte\tmit Tabulator\n  "));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync(Cancellation));
        Assert.False(response.Headers.Contains("Set-Cookie"));
        var row = await SingleAsync(marker);
        Assert.Equal(2099, row.Year);
        Assert.Equal(FeedbackKind.Wrong, row.Kind);
        Assert.Equal("testabzug", row.RuleId);
        Assert.Equal($"{marker}\nZweite Zeile\nDritte\tmit Tabulator", row.Message);
        Assert.Equal(FeedbackStatus.New, row.Status);
        Assert.Equal(new DateTimeOffset(2099, 6, 30, 12, 0, 0, TimeSpan.Zero), row.CreatedAt);
    }

    [Fact]
    public async Task Saves_a_missing_deduction_without_a_rule()
    {
        var marker = FeedbackApi.Marker();

        using var response = await SendAsync(FeedbackApi.Json(2099, "missing", null, marker));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var row = await SingleAsync(marker);
        Assert.Equal(FeedbackKind.Missing, row.Kind);
        Assert.Null(row.RuleId);
        Assert.Equal(marker, row.Message);
    }

    /// <summary>
    /// Höchstens 1'000 Zeichen, gezählt wie <c>maxlength</c> im Browser: in UTF-16, Zeilenumbrüche als ein Zeichen, ohne
    /// Leerzeichen am Rand.
    /// </summary>
    [Theory]
    [InlineData("a", 1000, "")]
    [InlineData("😀", 500, "")]
    [InlineData("a", 998, "\r\nb")]
    [InlineData("a", 998, "\rb")]
    [InlineData("a", 1000, "  \r\n ")]
    public async Task Takes_1000_characters_counted_like_the_browser(string character, int count, string end)
    {
        var marker = FeedbackApi.Marker();
        var message = marker + string.Concat(Enumerable.Repeat(character, count)).Substring(marker.Length) + end;

        using var response = await SendAsync(FeedbackApi.Json(2099, "missing", null, message));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(FeedbackSubmission.MessageMaxLength, (await SingleAsync(marker)).Message.Length);
    }

    /// <summary>Der Client maskiert alles ausser ASCII als <c>\uXXXX</c>; auch so passen 1'000 Zeichen in den Body.</summary>
    [Fact]
    public async Task Takes_1000_characters_even_if_every_one_comes_escaped()
    {
        var marker = FeedbackApi.Marker();
        var json = FeedbackApi.Json(2099, "wrong", "test-checkliste", marker + new string('ä', 1000 - marker.Length));
        Assert.True(Encoding.UTF8.GetByteCount(json) > 5800, json.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));

        using var response = await SendAsync(json);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.EndsWith("ää", (await SingleAsync(marker)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Unreadable))]
    public async Task Rejects_bodies_that_are_no_feedback(string body)
    {
        var before = await CountAsync();

        using var response = await SendAsync(body);

        var problem = await FeedbackApi.ProblemAsync(response, HttpStatusCode.BadRequest, FeedbackEndpoints.InvalidTitle);
        Assert.False(problem.RootElement.TryGetProperty("errors", out _));
        Assert.Equal(before, await CountAsync());
    }

    [Theory]
    [MemberData(nameof(Invalid))]
    public async Task Rejects_invalid_feedback_and_names_the_field(string body, string field, string error)
    {
        var before = await CountAsync();

        using var response = await SendAsync(body);

        var problem = await FeedbackApi.ProblemAsync(response, HttpStatusCode.BadRequest, FeedbackEndpoints.InvalidTitle);
        Assert.Equal(new[] { (field, error) }, Errors(problem));
        Assert.Equal(before, await CountAsync());
    }

    [Fact]
    public async Task Names_every_invalid_field()
    {
        using var response = await SendAsync(FeedbackApi.Json(2098, "other", "testabzug", " "));

        var problem = await FeedbackApi.ProblemAsync(response, HttpStatusCode.BadRequest, FeedbackEndpoints.InvalidTitle);
        Assert.Equal(
            new[] { ("kind", FeedbackValidation.KindError), ("message", FeedbackValidation.MessageEmptyError), ("year", FeedbackValidation.YearError) },
            Errors(problem).OrderBy(error => error.Field, StringComparer.Ordinal));
    }

    /// <summary>Nur JSON: Formulare anderer Websites schicken kein JSON, und JSON von dort braucht einen Preflight.</summary>
    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/x-www-form-urlencoded")]
    [InlineData("multipart/form-data; boundary=x")]
    [InlineData("application/xml")]
    [InlineData(null)]
    public async Task Takes_only_json(string? contentType)
    {
        var before = await CountAsync();
        using var client = app.Factory.CreateClient();
        using var request = FeedbackApi.Post(FeedbackApi.Json(2099, "missing", null, FeedbackApi.Marker()));
        request.Content!.Headers.ContentType = contentType is null ? null : MediaTypeHeaderValue.Parse(contentType);

        using var response = await client.SendAsync(request, Cancellation);

        await FeedbackApi.ProblemAsync(response, HttpStatusCode.UnsupportedMediaType, FeedbackEndpoints.UnsupportedMediaTypeTitle);
        Assert.Equal(before, await CountAsync());
    }

    /// <summary>JSON auch ohne Zeichensatz; ein Antiforgery-Token braucht es nicht.</summary>
    [Theory]
    [InlineData("application/json")]
    [InlineData("application/json; charset=utf-8")]
    public async Task Takes_json_without_an_antiforgery_token(string contentType)
    {
        var marker = FeedbackApi.Marker();
        using var client = app.Factory.CreateClient();
        using var request = FeedbackApi.Post(FeedbackApi.Json(2099, "missing", null, marker));
        request.Content!.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);

        using var response = await client.SendAsync(request, Cancellation);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(marker, (await SingleAsync(marker)).Message);
    }

    /// <summary>Höchstens 16 KB, auch wenn der Client die Länge nicht ankündigt.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Takes_at_most_16_kilobytes(bool announcesLength)
    {
        var marker = FeedbackApi.Marker();
        var json = FeedbackApi.Json(2099, "missing", null, marker);
        // Der entschiedene Wert, nicht die Konstante aus dem Code: Sonst wüchse der Test mit, wenn sie sich ändert.
        const int limit = 16 * 1024;
        var exact = Encoding.UTF8.GetBytes(json + new string(' ', limit - Encoding.UTF8.GetByteCount(json)));
        var tooLarge = Encoding.UTF8.GetBytes(json.Replace(marker, FeedbackApi.Marker(), StringComparison.Ordinal) + new string(' ', exact.Length + 1 - json.Length));
        Assert.Equal(limit, exact.Length);
        Assert.Equal(limit + 1, tooLarge.Length);
        var before = await CountAsync();

        using (var response = await SendBytesAsync(tooLarge, announcesLength))
        {
            await FeedbackApi.ProblemAsync(response, HttpStatusCode.RequestEntityTooLarge, FeedbackEndpoints.TooLargeTitle);
            Assert.Equal(before, await CountAsync());
        }

        using (var response = await SendBytesAsync(exact, announcesLength))
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal(marker, (await SingleAsync(marker)).Message);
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
        var before = await CountAsync();
        using var client = app.Factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), FeedbackEndpoints.Path)
        {
            Content = method == "GET" ? null : new StringContent(FeedbackApi.Json(2099, "missing", null, "x"), Encoding.UTF8, "application/json"),
        };

        using var response = await client.SendAsync(request, Cancellation);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(mediaType, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(before, await CountAsync());
    }

    /// <summary>Weder Text noch Abzug noch Adresse kommen ins Log, auch nicht bei abgelehnten Meldungen (CLAUDE.md, Datenschutz).</summary>
    [Fact]
    public async Task Logs_neither_text_nor_rule_nor_address()
    {
        var marker = FeedbackApi.Marker();
        const string Address = "198.51.100.23";
        var before = app.Factory.Logs.Entries.Count;

        using (var response = await SendAsync(FeedbackApi.Json(2099, "wrong", "test-checkliste", marker), Address))
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        using (var response = await SendAsync(FeedbackApi.Json(2099, "wrong", "test-checkliste", marker + "\u0007"), Address))
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        using (var response = await SendAsync(FeedbackApi.Json(2099, "wrong", "test-checkliste", marker) + "}", Address))
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var logged = app.Factory.Logs.Entries.Skip(before).Select(entry => entry.Message).ToList();
        Assert.DoesNotContain(logged, message => message.Contains(marker, StringComparison.Ordinal));
        Assert.DoesNotContain(logged, message => message.Contains(Address, StringComparison.Ordinal));
        Assert.DoesNotContain(logged, message => message.Contains("test-checkliste", StringComparison.Ordinal));
    }

    private static IEnumerable<(string Field, string Error)> Errors(JsonDocument problem) =>
        problem.RootElement.GetProperty("errors").EnumerateObject()
            .SelectMany(field => field.Value.EnumerateArray().Select(error => (field.Name, error.GetString()!)));

    private async Task<HttpResponseMessage> SendAsync(string json, string? address = null)
    {
        using var client = app.Factory.CreateClient();
        using var request = FeedbackApi.Post(json, address);
        return await client.SendAsync(request, Cancellation);
    }

    private async Task<HttpResponseMessage> SendBytesAsync(byte[] body, bool announcesLength)
    {
        using var client = app.Factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, FeedbackEndpoints.Path)
        {
            Content = announcesLength ? new ByteArrayContent(body) : new UnknownLengthContent(body),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
        Assert.Equal(announcesLength ? body.Length : null, request.Content.Headers.ContentLength);
        return await client.SendAsync(request, Cancellation);
    }

    private async Task<FeedbackRow> SingleAsync(string marker)
    {
        await using var db = app.Factory.CreateDbContext();
        return await db.Feedback.AsNoTracking().SingleAsync(row => row.Message.StartsWith(marker), Cancellation);
    }

    private async Task<int> CountAsync()
    {
        await using var db = app.Factory.CreateDbContext();
        return await db.Feedback.CountAsync(Cancellation);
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

/// <summary>Tests der Meldungen, die eine eigene App brauchen.</summary>
public sealed class FeedbackApiOwnAppTests(PostgresServer postgres) : IDisposable
{
    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    /// <summary>Öffentlich nur verifizierte Abzüge (AK-6.2): Zu einem ausgeblendeten Abzug nimmt der Server keine Meldung an.</summary>
    [Fact]
    public async Task Rule_must_be_in_the_catalog_as_served()
    {
        fixture.VerifyParameter("be", "testabzug.max", "2099-06-10");
        fixture.VerifyParameter("be", "testabzug.stichtag", "2099-06-11");
        fixture.VerifyParameter("ch", "testabzug.max", "2099-06-12");
        fixture.VerifyDeduction("testabzug", "2099-06-20");
        fixture.Publish();
        await using var factory = new CatalogAppFactory(postgres, string.Empty, fixture.Directory);
        using var client = factory.CreateClient();

        using (var request = FeedbackApi.Post(FeedbackApi.Json(2099, "wrong", "test-checkliste", "Ausgeblendet")))
        using (var response = await client.SendAsync(request, TestContext.Current.CancellationToken))
        {
            var problem = await FeedbackApi.ProblemAsync(response, HttpStatusCode.BadRequest, FeedbackEndpoints.InvalidTitle);
            Assert.Equal(FeedbackValidation.RuleUnknownError, problem.RootElement.GetProperty("errors").GetProperty("ruleId")[0].GetString());
        }

        using (var request = FeedbackApi.Post(FeedbackApi.Json(2099, "wrong", "testabzug", "Verifiziert")))
        using (var response = await client.SendAsync(request, TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        await using var db = factory.CreateDbContext();
        Assert.Equal(new string?[] { "testabzug" }, await db.Feedback.Select(row => row.RuleId).ToListAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Kann der Server nicht speichern, antwortet er mit einem Problem; im Log steht, dass es nicht ging, aber weder Text
    /// noch Abzug noch Adresse, auch nicht in den Ausnahmen von EF und Npgsql.
    /// </summary>
    [Fact]
    public async Task Failed_save_is_a_problem_without_the_text_in_the_log()
    {
        await using var factory = new CatalogAppFactory(postgres, "true", fixture.Directory);
        factory.Start();
        await using (var db = factory.CreateDbContext())
        {
            await db.Database.ExecuteSqlRawAsync("DROP TABLE feedback", TestContext.Current.CancellationToken);
        }

        var marker = FeedbackApi.Marker();
        using var client = factory.CreateClient();
        using var request = FeedbackApi.Post(FeedbackApi.Json(2099, "wrong", "test-checkliste", marker), "198.51.100.42");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await FeedbackApi.ProblemAsync(response, HttpStatusCode.InternalServerError, FeedbackEndpoints.SaveFailedTitle);
        Assert.Contains(
            new LogEntry(FeedbackEndpoints.LogCategory, LogLevel.Error, "Eine Meldung konnte nicht gespeichert werden."),
            factory.Logs.Entries);
        Assert.NotEmpty(factory.Logs.Exceptions);
        var logged = factory.Logs.Entries.Select(entry => entry.Message).Concat(factory.Logs.Exceptions).ToList();
        foreach (var secret in new[] { marker, "198.51.100.42", "test-checkliste" })
        {
            Assert.DoesNotContain(logged, text => text.Contains(secret, StringComparison.Ordinal));
        }
    }
}

/// <summary>Die App mit dem Testkatalog 2099 als Entwurf und Grenzen, die die Tests der Klasse nicht erreichen.</summary>
public sealed class FeedbackApp : IAsyncLifetime
{
    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public FeedbackApp(PostgresServer postgres)
    {
        Factory = new CatalogAppFactory(postgres, "true", fixture.Directory)
        {
            TestServices = services => services.Configure<RateLimitSettings>(settings =>
            {
                settings.Feedback = new RateLimit(10_000, TimeSpan.FromMinutes(10));
                settings.FeedbackTotal = new RateLimit(10_000, TimeSpan.FromHours(1));
            }),
        };
    }

    internal CatalogAppFactory Factory { get; }

    /// <summary>
    /// Startet die App vor dem ersten Test: Erst ihr Start legt die Tabelle an, und manche Tests zählen die Meldungen,
    /// bevor sie eine Anfrage schicken. Welcher Test zuerst läuft, hängt von der Reihenfolge ab.
    /// </summary>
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

/// <summary>Hilfen für Anfragen an <c>POST /api/feedback</c>.</summary>
internal static class FeedbackApi
{
    /// <summary>Ein Text, den es nur einmal gibt, um die Meldung in der Datenbank und im Log zu finden.</summary>
    public static string Marker() => $"Meldung {Guid.NewGuid():N}";

    /// <summary>Die Meldung als JSON, so wie der Client sie schickt.</summary>
    public static string Json(int year, string kind, string? ruleId, string message) =>
        JsonSerializer.Serialize(new FeedbackSubmission(year, kind, ruleId, message), FeedbackJsonContext.Default.FeedbackSubmission);

    /// <param name="address">Adresse des Clients für das Rate-Limiting; ohne kennt der Test-Server keine.</param>
    public static HttpRequestMessage Post(string json, string? address = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, FeedbackEndpoints.Path)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        if (address is not null)
        {
            request.Headers.Add(ClientAddressFilter.Header, address);
        }

        return request;
    }

    /// <summary>Ein Problem im JSON (RFC 9457) mit Status und Titel.</summary>
    public static async Task<JsonDocument> ProblemAsync(HttpResponseMessage response, HttpStatusCode status, string title)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(title, problem.RootElement.GetProperty("title").GetString());
        Assert.Equal((int)status, problem.RootElement.GetProperty("status").GetInt32());
        return problem;
    }
}
