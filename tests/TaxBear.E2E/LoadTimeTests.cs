using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Ladezeit des Fragebogens (spec.md, Abschnitt 6): leerer Cache, 10 Mbit/s, 100 ms Latenz, CPU vierfach verlangsamt.
/// Ein Bericht ohne Grenzwert, weil solche Messungen schwanken (Entscheidungsprotokoll). Der Test scheitert nur,
/// wenn der Fragebogen nicht bedienbar wird oder die Drosselung nicht greift. «Bedienbar» heisst: «Weiter» ist da;
/// das ist erst nach den Katalogen aller angebotenen Steuerjahre der Fall. Bericht: TestResults/e2e/ladezeit.md
/// </summary>
public sealed class LoadTimeTests(StackFixture stack, ITestOutputHelper output)
{
    private const int Runs = 5;
    private const int BitsPerSecond = 10_000_000;
    private const int LatencyMs = 100;
    private const int CpuSlowdown = 4;

    // Hält im Browser fest, wann «Weiter» erscheint (bedienbar), wann geklickt wurde und das LCP.
    private const string Probe = """
        window.taxbear = { ready: null, click: null, lcp: null };
        new MutationObserver((_, observer) => {
          if ([...document.querySelectorAll('button')].some(b => b.textContent.trim() === 'Weiter')) {
            window.taxbear.ready = performance.now();
            observer.disconnect();
          }
        }).observe(document, { childList: true, subtree: true });
        document.addEventListener('click', () => { window.taxbear.click ??= performance.now(); }, true);
        new PerformanceObserver(list => { window.taxbear.lcp = list.getEntries().at(-1).startTime; })
          .observe({ type: 'largest-contentful-paint', buffered: true });
        """;

    private const string TransferredBytes = """
        () => performance.getEntriesByType('navigation').concat(performance.getEntriesByType('resource'))
          .reduce((sum, entry) => sum + entry.transferSize, 0)
        """;

    private const string DocumentWaitingTime = """
        () => { const n = performance.getEntriesByType('navigation')[0]; return n.responseStart - n.requestStart; }
        """;

    // Die Requests für die Kataloge aller angebotenen Steuerjahre, unabhängig von der Jahreswahl (CLAUDE.md, Datenschutz):
    // Dauer vom ersten Request bis zur letzten Antwort, Grösse und Steuerjahre. Seit Task 5.4b lädt sie der Browser über
    // die Preload-Links der Seite vor, und der Client nutzt diese Antworten.
    private const string ClientCatalogs = """
        () => {
          const entries = performance.getEntriesByType('resource')
            .filter(entry => new URL(entry.name).pathname.startsWith('/api/catalog'));
          return {
            endMs: entries.length === 0 ? 0 : Math.max(...entries.map(e => e.responseEnd)),
            ms: entries.length === 0 ? 0 : Math.max(...entries.map(e => e.responseEnd)) - Math.min(...entries.map(e => e.startTime)),
            bytes: entries.reduce((sum, entry) => sum + entry.transferSize, 0),
            decodedBytes: entries.reduce((sum, entry) => sum + entry.decodedBodySize, 0),
            years: entries.map(entry => new URL(entry.name).pathname.split('/')[3]).filter(year => year).sort().join(', '),
          };
        }
        """;

    // Wann die letzte Datei von WebAssembly angekommen ist: Runtime, Assemblies und ICU liegen alle unter /_framework/.
    private const string WebAssemblyLoaded = """
        () => Math.max(0, ...performance.getEntriesByType('resource')
          .filter(entry => new URL(entry.name).pathname.startsWith('/_framework/'))
          .map(entry => entry.responseEnd))
        """;

    [Fact]
    public async Task Report_the_load_time_of_the_questionnaire()
    {
        var direct = new List<Sample>();
        var viaStartPage = new List<Sample>();
        var encodings = new ConcurrentDictionary<string, byte>();

        for (var run = 0; run < Runs; run++)
        {
            direct.Add(await MeasureDirectAsync(encodings));
            viaStartPage.Add(await MeasureViaStartPageAsync());
        }

        var report = Report(direct, viaStartPage, encodings.Keys);
        output.WriteLine(report);
        var path = RepositoryLayout.PathOf("TestResults/e2e/ladezeit.md");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, report, TestContext.Current.CancellationToken);
    }

    private async Task<Sample> MeasureDirectAsync(ConcurrentDictionary<string, byte> encodings)
    {
        await using var context = await stack.NewContextAsync();
        var page = await PrepareThrottledPageAsync(context);
        page.Response += (_, response) =>
        {
            if (response.Url.Contains("/_framework/", StringComparison.Ordinal)
                && response.Headers.TryGetValue("content-encoding", out var encoding))
            {
                encodings.TryAdd(encoding, 0);
            }
        };

        await page.GotoAsync("/fragebogen", new() { WaitUntil = WaitUntilState.Commit });
        await Expect(Weiter(page)).ToBeVisibleAsync(new() { Timeout = 60_000 });

        // Plausibilität: Ohne wirksame Drosselung wäre die Messung wertlos.
        Assert.True(await page.EvaluateAsync<double>(DocumentWaitingTime) >= LatencyMs * 0.9, "Die Netzwerkdrosselung greift nicht.");
        var ready = await page.EvaluateAsync<double>("() => window.taxbear.ready");
        var bytes = await page.EvaluateAsync<double>(TransferredBytes);
        var catalogs = await page.EvaluateAsync<JsonElement>(ClientCatalogs);
        return new Sample(
            ReadyMs: ready,
            Bytes: bytes,
            WebAssemblyMs: await page.EvaluateAsync<double>(WebAssemblyLoaded),
            Catalogs: new CatalogLoad(
                catalogs.GetProperty("endMs").GetDouble(),
                catalogs.GetProperty("ms").GetDouble(),
                catalogs.GetProperty("bytes").GetDouble(),
                catalogs.GetProperty("decodedBytes").GetDouble(),
                catalogs.GetProperty("years").GetString() ?? string.Empty,
                stack.IncludesUnverified));
    }

    private async Task<Sample> MeasureViaStartPageAsync()
    {
        await using var context = await stack.NewContextAsync();
        var page = await PrepareThrottledPageAsync(context);

        await page.GotoAsync("/");
        var lcp = await LargestContentfulPaintAsync(page);
        await Link(page, "Zum Fragebogen").ClickAsync();
        await Expect(Weiter(page)).ToBeVisibleAsync(new() { Timeout = 60_000 });

        return new Sample(
            ReadyMs: await page.EvaluateAsync<double>("() => window.taxbear.ready - window.taxbear.click"),
            LcpMs: lcp);
    }

    private static async Task<IPage> PrepareThrottledPageAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.AddInitScriptAsync(Probe);
        var cdp = await context.NewCDPSessionAsync(page);
        await cdp.SendAsync("Network.enable");
        await cdp.SendAsync("Network.emulateNetworkConditions", new()
        {
            ["offline"] = false,
            ["latency"] = LatencyMs,
            ["downloadThroughput"] = BitsPerSecond / 8,
            ["uploadThroughput"] = BitsPerSecond / 8,
        });
        await cdp.SendAsync("Emulation.setCPUThrottlingRate", new() { ["rate"] = CpuSlowdown });
        return page;
    }

    private static async Task<double> LargestContentfulPaintAsync(IPage page)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            if (await page.EvaluateAsync<double?>("() => window.taxbear.lcp") is { } lcp)
            {
                return lcp;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        return double.NaN;
    }

    private string Report(IReadOnlyList<Sample> direct, IReadOnlyList<Sample> viaStartPage, IEnumerable<string> encodings)
    {
        var invariant = CultureInfo.InvariantCulture;
        var report = new StringBuilder();
        report.AppendLine("# Ladezeit des Fragebogens");
        report.AppendLine();
        report.AppendLine(invariant, $"- Zeitpunkt: {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm} UTC");
        report.AppendLine(invariant, $"- Ziel: {stack.BaseUrl}");
        report.AppendLine(invariant, $"- Browser: Chromium {stack.Browser.Version} (headless)");
        report.AppendLine(invariant, $"- Drosselung: {BitsPerSecond / 1_000_000} Mbit/s, {LatencyMs} ms Latenz, CPU {CpuSlowdown}-fach verlangsamt, leerer Cache");
        report.AppendLine(invariant, $"- Durchläufe: {Runs}; Komprimierung der Framework-Dateien: {string.Join(", ", encodings.Order())}");
        report.AppendLine();
        report.AppendLine("| Messung | Median | Minimum | Maximum |");
        report.AppendLine("|---|---|---|---|");
        Row(report, "Fragebogen direkt aufgerufen, bis bedienbar", direct.Select(sample => sample.ReadyMs));
        Row(report, "Startseite, dann Klick auf «Zum Fragebogen», bis bedienbar", viaStartPage.Select(sample => sample.ReadyMs));
        Row(report, "Largest Contentful Paint der Startseite", viaStartPage.Select(sample => sample.LcpMs));
        Row(report, "Fragebogen direkt: WebAssembly geladen (letzte Datei aus `_framework`)", direct.Select(sample => sample.WebAssemblyMs));
        Row(report, "Fragebogen direkt: letzte Antwort der Kataloge", direct.Select(sample => sample.Catalogs!.EndMs));
        Row(report, "Kataloge aller angebotenen Steuerjahre (Index und Kataloge)", direct.Select(sample => sample.Catalogs!.Ms));
        Row(report, "Nach WebAssembly bis bedienbar", direct.Select(sample => sample.ReadyMs - sample.WebAssemblyMs));
        report.AppendLine();
        report.AppendLine(invariant, $"Übertragen bis bedienbar (Fragebogen direkt, Median): {Median(direct.Select(sample => sample.Bytes)) / 1_000_000:0.00} MB");
        var catalog = direct[0].Catalogs!;
        report.AppendLine(invariant, $"Kataloge (Median): {Median(direct.Select(sample => sample.Catalogs!.Bytes)) / 1_000:0.0} KB übertragen, {Median(direct.Select(sample => sample.Catalogs!.DecodedBytes)) / 1_000:0.0} KB entpackt; Steuerjahre: {(catalog.Years.Length == 0 ? "keine" : catalog.Years)}{(catalog.IncludesUnverified ? " (mit Entwürfen und Unverifiziertem, TAXBEAR_SHOW_UNVERIFIED=true)" : " (nur veröffentlichte)")}");
        report.AppendLine();
        report.AppendLine("Ziel aus spec.md, Abschnitt 6: Fragebogen bei leerem Cache in unter 5 s bedienbar.");
        return report.ToString();
    }

    private static void Row(StringBuilder report, string label, IEnumerable<double> milliseconds)
    {
        var values = milliseconds.Order().ToArray();
        report.AppendLine(CultureInfo.InvariantCulture, $"| {label} | {Seconds(Median(values))} | {Seconds(values[0])} | {Seconds(values[^1])} |");
    }

    private static string Seconds(double milliseconds) =>
        string.Create(CultureInfo.InvariantCulture, $"{milliseconds / 1000:0.00} s");

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    private sealed record Sample(double ReadyMs, double Bytes = 0, double LcpMs = double.NaN, double WebAssemblyMs = 0, CatalogLoad? Catalogs = null);

    private sealed record CatalogLoad(double EndMs, double Ms, double Bytes, double DecodedBytes, string Years, bool IncludesUnverified);
}
