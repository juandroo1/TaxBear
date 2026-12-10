using System.Globalization;

using TaxBear.Tests.Shared;

using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Liest das Quellenregister <c>catalog/&lt;jahr&gt;/sources.yaml</c> für die Tests.
/// Lader und Schema des Katalogs folgen mit Task 1.5; bis dahin prüfen die Tests das Register direkt.
/// </summary>
internal static class SourceRegister
{
    public const string FileName = "sources.yaml";

    private static readonly IDeserializer Deserializer = new DeserializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance)
        .Build();

    /// <summary>Steuerjahre, für die es ein Quellenregister gibt, aufsteigend.</summary>
    public static int[] Years() =>
        [.. Directory.EnumerateDirectories(RepositoryLayout.PathOf("catalog"))
            .Where(directory => File.Exists(Path.Combine(directory, FileName)))
            .Select(directory => ParseYear(Path.GetFileName(directory)))
            .Order()];

    /// <summary>Liest das Register eines Steuerjahres. Unbekannte Felder brechen das Lesen ab.</summary>
    public static SourceRegisterDocument Load(int year)
    {
        var path = RepositoryLayout.PathOf(Path.Combine("catalog", year.ToString(CultureInfo.InvariantCulture), FileName));
        using var reader = File.OpenText(path);

        return Deserializer.Deserialize<SourceRegisterDocument?>(reader)
            ?? throw new InvalidOperationException($"{path} ist leer.");
    }

    private static int ParseYear(string folder) =>
        folder.Length == 4 && int.TryParse(folder, NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            ? year
            : throw new InvalidOperationException($"Der Ordner catalog/{folder} enthält ein Quellenregister, ist aber kein Steuerjahr.");
}

/// <summary>Inhalt von <c>sources.yaml</c>. Felder fehlen als <c>null</c>, damit die Tests sie melden können.</summary>
internal sealed class SourceRegisterDocument
{
    public int? TaxYear { get; set; }

    public List<SourceEntry>? Sources { get; set; }
}

/// <summary>Eine Quelle im Register.</summary>
internal sealed class SourceEntry
{
    public string? Id { get; set; }

    public string? Title { get; set; }

    public string? Publisher { get; set; }

    public List<string>? Jurisdictions { get; set; }

    public string? Kind { get; set; }

    public string? Version { get; set; }

    public string? Url { get; set; }

    public string? Retrieved { get; set; }

    public string? MediaType { get; set; }

    public long? Size { get; set; }

    public string? Sha256 { get; set; }

    public string? ArchiveFile { get; set; }

    public string? ArchiveUrl { get; set; }

    public string? ArchiveNote { get; set; }

    public List<string>? Topics { get; set; }

    public string? Note { get; set; }
}
