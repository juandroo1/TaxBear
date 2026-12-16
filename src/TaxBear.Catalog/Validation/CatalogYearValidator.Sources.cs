using System.Globalization;
using System.Text.RegularExpressions;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Validation;

/// <summary>Quellenregister <c>sources.yaml</c> (bis Task 1.5 in den Tests von Task 1.1).</summary>
internal sealed partial class CatalogYearValidator
{
    private static readonly Dictionary<string, string> ExtensionByMediaType = new(StringComparer.Ordinal)
    {
        ["application/pdf"] = ".pdf",
        ["text/html"] = ".html",
        ["application/zip"] = ".zip",
    };

    private void CheckSources()
    {
        if (sources?.Document is not { } document)
        {
            return;
        }

        if (document.TaxYear != taxYear)
        {
            Report(sources, "/tax_year", $"Das Steuerjahr {document.TaxYear} passt nicht zum Ordner {folder}.");
        }

        for (var index = 0; index < document.Sources.Count; index++)
        {
            var source = document.Sources[index];
            CheckSource(source, CatalogFile<SourceRegisterDocument>.Pointer("sources", index));
            register.TryAdd(source.Id, source);
        }

        ReportRepeated(document.Sources, "id", source => source.Id);
        ReportRepeated(document.Sources, "url", source => source.Url);
        ReportRepeated(document.Sources, "sha256", source => source.Sha256);
        ReportRepeated(document.Sources, "archive_file", source => source.ArchiveFile);
    }

    private void CheckSource(SourceEntry source, string pointer)
    {
        foreach (var jurisdiction in source.Jurisdictions)
        {
            if (Jurisdictions is { } known && !known.ContainsKey(jurisdiction))
            {
                Report(sources!, $"{pointer}/jurisdictions", $"Die Steuerhoheit «{jurisdiction}» fehlt in {CatalogValidator.CatalogFile}.");
            }
        }

        if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps)
        {
            Report(sources!, $"{pointer}/url", "Die URL ist keine gültige https-Adresse.");
        }

        if (!TryParseDate(source.Retrieved, out var retrieved))
        {
            Report(sources!, $"{pointer}/retrieved", $"{source.Retrieved} ist kein gültiges Datum.");
        }
        else if (IsInFuture(retrieved) || retrieved.Year < taxYear - 1)
        {
            Report(sources!, $"{pointer}/retrieved", $"Das Abrufdatum {source.Retrieved} liegt in der Zukunft oder vor {taxYear - 1}.");
        }

        if (ExtensionByMediaType.TryGetValue(source.MediaType, out var extension) && source.ArchiveFile != source.Id + extension)
        {
            Report(sources!, $"{pointer}/archive_file", $"Die Archivdatei muss {source.Id}{extension} heissen.");
        }

        if (source.ArchiveUrl is null)
        {
            if (source.ArchiveNote is null)
            {
                Report(sources!, pointer, "Ohne Web-Archiv-Link braucht es einen Vermerk (archive_note).");
            }
        }
        else
        {
            var snapshot = Snapshot().Match(source.ArchiveUrl);
            if (!snapshot.Success
                || !DateTime.TryParseExact(
                    snapshot.Groups["timestamp"].Value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                || snapshot.Groups["original"].Value != source.Url)
            {
                Report(sources!, $"{pointer}/archive_url", "Der Web-Archiv-Link muss https://web.archive.org/web/<Zeitstempel>/<URL der Quelle> sein.");
            }

            if (source.ArchiveNote is not null)
            {
                Report(sources!, $"{pointer}/archive_note", "Ein Vermerk (archive_note) steht nur bei Quellen ohne Web-Archiv-Link.");
            }
        }
    }

    private void ReportRepeated(IReadOnlyList<SourceEntry> list, string field, Func<SourceEntry, string> value)
    {
        var first = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < list.Count; index++)
        {
            if (!first.TryAdd(value(list[index]), list[index].Id))
            {
                Report(
                    sources!,
                    CatalogFile<SourceRegisterDocument>.Pointer("sources", index, field),
                    $"Der Wert kommt mehrfach vor, zuerst bei der Quelle «{first[value(list[index])]}».");
            }
        }
    }

    /// <summary>Quelle aus dem Register des eigenen Steuerjahrs, die für mindestens eine der Steuerhoheiten gilt (AK-6.5).</summary>
    private SourceEntry? ResolveSource<T>(CatalogFile<T> file, string pointer, string id, IReadOnlyCollection<string> jurisdictions)
        where T : class
    {
        if (sources?.Document is null)
        {
            // Register fehlt oder ist fehlerhaft; das ist schon gemeldet.
            return null;
        }

        if (!register.TryGetValue(id, out var source))
        {
            Report(file, pointer, $"Die Quelle «{id}» steht nicht im Register {folder} ({CatalogValidator.SourcesFile}).");
            return null;
        }

        if (jurisdictions.Count > 0 && !source.Jurisdictions.Intersect(jurisdictions, StringComparer.Ordinal).Any())
        {
            Report(
                file,
                pointer,
                $"Die Quelle «{id}» gilt laut Register für {string.Join(", ", source.Jurisdictions)}, hier geht es um {string.Join(", ", jurisdictions)}.");
        }

        return source;
    }

    [GeneratedRegex("^https://web\\.archive\\.org/web/(?<timestamp>[0-9]{14})/(?<original>.+)$")]
    private static partial Regex Snapshot();
}
