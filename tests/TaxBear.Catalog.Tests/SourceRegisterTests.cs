using System.Globalization;
using System.Text.RegularExpressions;

namespace TaxBear.Catalog.Tests;

/// <summary>Das Quellenregister ist vollständig, eindeutig und passt zu seinem Steuerjahr (Task 1.1).</summary>
public partial class SourceRegisterTests
{
    private static readonly string[] Jurisdictions = ["be", "ch"];

    private static readonly string[] Kinds =
        ["infoblatt", "wegleitung", "merkblatt", "formular", "kreisschreiben", "rundschreiben", "gesetz", "verordnung", "taxinfo"];

    private static readonly Dictionary<string, string> ExtensionByMediaType = new(StringComparer.Ordinal)
    {
        ["application/pdf"] = ".pdf",
        ["text/html"] = ".html",
    };

    public static TheoryData<int> Years()
    {
        var years = new TheoryData<int>();
        foreach (var year in SourceRegister.Years())
        {
            years.Add(year);
        }

        return years;
    }

    [Theory]
    [MemberData(nameof(Years))]
    public void Register_belongs_to_its_tax_year(int year)
    {
        var register = SourceRegister.Load(year);

        Assert.Equal(year, register.TaxYear);
        Assert.NotEmpty(register.Sources ?? []);
    }

    [Theory]
    [MemberData(nameof(Years))]
    public void Every_source_is_complete(int year)
    {
        string[] problems = [.. SourceRegister.Load(year).Sources!.SelectMany(source => Problems(source, year))];

        Assert.True(problems.Length == 0, string.Join(Environment.NewLine, problems));
    }

    [Theory]
    [MemberData(nameof(Years))]
    public void Sources_do_not_repeat(int year)
    {
        var sources = SourceRegister.Load(year).Sources!;

        string[] repeated =
        [
            .. Repeated("ID", sources.Select(source => source.Id)),
            .. Repeated("URL", sources.Select(source => source.Url)),
            .. Repeated("SHA-256", sources.Select(source => source.Sha256)),
            .. Repeated("Archivdatei", sources.Select(source => source.ArchiveFile)),
        ];

        Assert.True(repeated.Length == 0, string.Join(Environment.NewLine, repeated));
    }

    private static List<string> Problems(SourceEntry source, int year)
    {
        var problems = new List<string>();
        void Report(string problem) => problems.Add($"{source.Id ?? "(ohne ID)"}: {problem}");

        if (source.Id is null || !IdPattern().IsMatch(source.Id))
        {
            Report("ID fehlt oder hat nicht die Form be-… bzw. ch-… (Kleinbuchstaben, Ziffern, Bindestriche)");
        }

        if (string.IsNullOrWhiteSpace(source.Title))
        {
            Report("Titel fehlt");
        }

        if (string.IsNullOrWhiteSpace(source.Publisher))
        {
            Report("Herausgeber fehlt");
        }

        if (string.IsNullOrWhiteSpace(source.Version))
        {
            Report("Fassung fehlt");
        }

        if (source.Jurisdictions is not { Count: > 0 } jurisdictions
            || jurisdictions.Except(Jurisdictions, StringComparer.Ordinal).Any()
            || jurisdictions.Distinct(StringComparer.Ordinal).Count() != jurisdictions.Count)
        {
            Report($"Steuerhoheiten fehlen, sind unbekannt oder doppelt (erlaubt: {string.Join(", ", Jurisdictions)})");
        }

        if (source.Kind is null || !Kinds.Contains(source.Kind, StringComparer.Ordinal))
        {
            Report($"Art fehlt oder ist unbekannt (erlaubt: {string.Join(", ", Kinds)})");
        }

        if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps)
        {
            Report("URL fehlt oder ist keine https-Adresse");
        }

        if (!DateOnly.TryParseExact(source.Retrieved, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var retrieved))
        {
            Report("Abrufdatum fehlt oder hat nicht die Form JJJJ-MM-TT");
        }
        else if (retrieved > DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1) || retrieved.Year < year - 1)
        {
            Report($"Abrufdatum {source.Retrieved} liegt in der Zukunft oder vor {year - 1}");
        }

        if (source.MediaType is null || !ExtensionByMediaType.TryGetValue(source.MediaType, out var extension))
        {
            Report($"Medientyp fehlt oder ist unbekannt (erlaubt: {string.Join(", ", ExtensionByMediaType.Keys)})");
        }
        else if (source.ArchiveFile != source.Id + extension)
        {
            Report($"Archivdatei muss {source.Id}{extension} heissen");
        }

        if (source.Size is not > 0)
        {
            Report("Grösse fehlt");
        }

        if (source.Sha256 is null || !Sha256Pattern().IsMatch(source.Sha256))
        {
            Report("SHA-256 fehlt oder ist nicht 64 Hex-Zeichen in Kleinbuchstaben");
        }

        if (source.ArchiveUrl is null)
        {
            if (string.IsNullOrWhiteSpace(source.ArchiveNote))
            {
                Report("Ohne Web-Archiv-Link braucht es einen Vermerk (archive_note)");
            }
        }
        else
        {
            var snapshot = SnapshotPattern().Match(source.ArchiveUrl);
            if (!snapshot.Success
                || !DateTime.TryParseExact(snapshot.Groups["timestamp"].Value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                || snapshot.Groups["original"].Value != source.Url)
            {
                Report("Web-Archiv-Link muss https://web.archive.org/web/<Zeitstempel>/<URL der Quelle> sein");
            }

            if (source.ArchiveNote is not null)
            {
                Report("Vermerk (archive_note) nur ohne Web-Archiv-Link");
            }
        }

        if (source.Topics is not { Count: > 0 } topics
            || topics.Any(topic => !SlugPattern().IsMatch(topic))
            || topics.Distinct(StringComparer.Ordinal).Count() != topics.Count)
        {
            Report("Themen fehlen, sind doppelt oder nicht in Kleinbuchstaben mit Bindestrichen");
        }

        if (source.Note is not null && string.IsNullOrWhiteSpace(source.Note))
        {
            Report("Hinweis (note) ist leer");
        }

        return problems;
    }

    private static IEnumerable<string> Repeated(string field, IEnumerable<string?> values) =>
        values
            .Where(value => value is not null)
            .GroupBy(value => value, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => $"{field} kommt mehrfach vor: {group.Key}");

    [GeneratedRegex("^(be|ch)-[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex IdPattern();

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    [GeneratedRegex("^[0-9a-f]{64}$")]
    private static partial Regex Sha256Pattern();

    [GeneratedRegex("^https://web\\.archive\\.org/web/(?<timestamp>[0-9]{14})/(?<original>.+)$")]
    private static partial Regex SnapshotPattern();
}
