using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Microsoft.Net.Http.Headers;

using TaxBear.Catalog;
using TaxBear.Domain.Catalog;

namespace TaxBear.Web.Catalog;

/// <summary>
/// Der Katalog, wie ihn die API ausliefert (Task 1.9): beim Start einmal geprüft, exportiert, als JSON serialisiert und
/// komprimiert. Er ändert sich nur mit einem neuen Image (Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
internal sealed class CatalogStore
{
    private CatalogStore(
        bool includesUnverified,
        IReadOnlyList<TaxYearCatalog> catalogs,
        CatalogResponse index,
        IReadOnlyDictionary<int, CatalogResponse> years)
    {
        IncludesUnverified = includesUnverified;
        Catalogs = catalogs;
        Index = index;
        Years = years;
    }

    /// <summary>Demo-Modus (<c>TAXBEAR_SHOW_UNVERIFIED=true</c>, Spec 002): liefert auch Entwürfe und nicht verifizierte Angaben.</summary>
    public bool IncludesUnverified { get; }

    /// <summary>
    /// Die Kataloge der angebotenen Steuerjahre, aufsteigend, wie die API sie liefert. Startseite und «So funktioniert
    /// TaxBear» lesen daraus Stand der Daten und Quellen (Task 5.1).
    /// </summary>
    public IReadOnlyList<TaxYearCatalog> Catalogs { get; }

    /// <summary>Antwort von <c>GET /api/catalog</c>.</summary>
    public CatalogResponse Index { get; }

    /// <summary>Antworten von <c>GET /api/catalog/{jahr}</c> der angebotenen Steuerjahre.</summary>
    public IReadOnlyDictionary<int, CatalogResponse> Years { get; }

    /// <summary>Prüft und exportiert den Katalog. Hat er Fehler, bricht der Start mit allen Fehlern in der Meldung ab.</summary>
    /// <param name="today">Heutiges Datum (UTC) für die Prüfung der Datumsangaben.</param>
    public static CatalogStore Load(string directory, bool includeUnverified, DateOnly today, ILogger logger)
    {
        var result = CatalogValidator.Validate(directory, today);
        if (!result.IsValid)
        {
            // Die Fehler stehen in der Meldung, weil der Start damit endet; das Log könnte sie nicht mehr schreiben.
            var message = new StringBuilder(FailureMessage(result.Issues.Count));
            foreach (var issue in result.Issues)
            {
                message.AppendLine().Append(issue);
            }

            throw new InvalidOperationException(message.ToString());
        }

        if (includeUnverified)
        {
            CatalogLog.ShowsUnverified(logger);
        }

        var catalogs = CatalogExport.OfferedYears(result, includeUnverified)
            .Select(year => CatalogExport.Export(year, includeUnverified))
            .ToList();
        var index = new CatalogIndex(includeUnverified, [.. catalogs.Select(CatalogExport.Offered)]);

        CatalogLog.Loaded(
            logger,
            catalogs.Count == 0
                ? "keine"
                : string.Join(", ", catalogs.Select(catalog => $"{catalog.TaxYear} ({catalog.Status}, Einträge: {catalog.Deductions.Count})")));

        return new CatalogStore(
            includeUnverified,
            catalogs.AsReadOnly(),
            CatalogResponse.Create(JsonSerializer.SerializeToUtf8Bytes(index, CatalogContractJsonContext.Default.CatalogIndex)),
            catalogs.ToDictionary(
                catalog => catalog.TaxYear,
                catalog => CatalogResponse.Create(JsonSerializer.SerializeToUtf8Bytes(catalog, CatalogContractJsonContext.Default.TaxYearCatalog))));
    }

    /// <summary>Erste Zeile der Meldung, wenn der Katalog Fehler hat.</summary>
    internal static string FailureMessage(int issues) =>
        $"Der Katalog hat {issues} Fehler; web startet nicht. Details mit «catalog validate».";
}

/// <summary>
/// Eine Antwort der Katalog-API: das JSON, dazu mit Brotli und gzip komprimiert, und ihr ETag. Das ETag ist schwach, weil
/// alle Codierungen dasselbe JSON tragen (RFC 9110, Abschnitt 8.8.1).
/// </summary>
internal sealed class CatalogResponse
{
    private CatalogResponse(byte[] json)
    {
        Json = json;
        Brotli = Compress(json, stream => new BrotliStream(stream, CompressionLevel.SmallestSize, leaveOpen: true));
        Gzip = Compress(json, stream => new GZipStream(stream, CompressionLevel.SmallestSize, leaveOpen: true));
        ETag = new EntityTagHeaderValue($"\"{Convert.ToHexStringLower(SHA256.HashData(json))}\"", isWeak: true);
    }

    public byte[] Json { get; }

    public byte[] Brotli { get; }

    public byte[] Gzip { get; }

    public EntityTagHeaderValue ETag { get; }

    public static CatalogResponse Create(byte[] json) => new(json);

    private static byte[] Compress(byte[] data, Func<Stream, Stream> compressor)
    {
        using var output = new MemoryStream();
        using (var stream = compressor(output))
        {
            stream.Write(data);
        }

        return output.ToArray();
    }
}

/// <summary>Meldungen beim Laden des Katalogs; sie enthalten nie Nutzereingaben.</summary>
internal static partial class CatalogLog
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "TAXBEAR_SHOW_UNVERIFIED=true: Demo-Modus. Die Katalog-API liefert auch Entwürfe und nicht verifizierte Angaben, gekennzeichnet.")]
    public static partial void ShowsUnverified(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Katalog geladen. Angebotene Steuerjahre: {Offered}.")]
    public static partial void Loaded(ILogger logger, string offered);
}
