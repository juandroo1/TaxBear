using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

using TaxBear.Tests.Shared;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Archiv und Register passen zusammen (Task 1.1). Das Register liest seit Task 1.5 der Lader des Katalogs. Das Archiv
/// liegt ausserhalb des Repos, standardmässig im Ordner TaxBear-quellen neben dem Repo, sonst im Ordner aus
/// TAXBEAR_SOURCES_DIR. Fehlt der Standardordner, etwa in der CI, gelten die Tests als übersprungen.
/// </summary>
public partial class SourceArchiveTests
{
    private const string DirectoryVariable = "TAXBEAR_SOURCES_DIR";
    private const string ChecksumFile = "SHA256SUMS";

    [Theory]
    [MemberData(nameof(RepositoryCatalogTests.Years), MemberType = typeof(RepositoryCatalogTests))]
    public void Archived_files_match_the_register(int year)
    {
        var directory = ArchiveDirectory(year);
        var problems = new List<string>();

        foreach (var source in RepositoryCatalogTests.SourcesOf(year))
        {
            var path = Path.Combine(directory, source.ArchiveFile);
            if (!File.Exists(path))
            {
                problems.Add($"{source.Id}: {source.ArchiveFile} fehlt im Archiv");
                continue;
            }

            using var file = File.OpenRead(path);
            if (file.Length != source.Size)
            {
                problems.Add($"{source.Id}: Grösse {file.Length} statt {source.Size}");
            }

            var sha256 = Convert.ToHexStringLower(SHA256.HashData(file));
            if (sha256 != source.Sha256)
            {
                problems.Add($"{source.Id}: SHA-256 {sha256} statt {source.Sha256}");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Theory]
    [MemberData(nameof(RepositoryCatalogTests.Years), MemberType = typeof(RepositoryCatalogTests))]
    public void Archive_holds_only_registered_files(int year)
    {
        var directory = ArchiveDirectory(year);

        string[] expected =
            [.. RepositoryCatalogTests.SourcesOf(year).Select(source => source.ArchiveFile).Append(ChecksumFile).Order(StringComparer.Ordinal)];
        string[] actual = [.. Directory.EnumerateFiles(directory).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];

        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(RepositoryCatalogTests.Years), MemberType = typeof(RepositoryCatalogTests))]
    public void Checksum_list_matches_the_register(int year)
    {
        var directory = ArchiveDirectory(year);

        string[] expected =
            [.. RepositoryCatalogTests.SourcesOf(year).Select(source => $"{source.Sha256}  {source.ArchiveFile}").Order(StringComparer.Ordinal)];
        string[] actual =
            [.. File.ReadAllLines(Path.Combine(directory, ChecksumFile))
                .Where(line => line.Length > 0)
                .Select(line => ChecksumLine().Replace(line, "${hash}  ${file}"))
                .Order(StringComparer.Ordinal)];

        Assert.Equal(expected, actual);
    }

    private static string ArchiveDirectory(int year)
    {
        var configured = Environment.GetEnvironmentVariable(DirectoryVariable);
        var root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(RepositoryLayout.Root, "..", "TaxBear-quellen")
            : configured;
        var directory = Path.GetFullPath(Path.Combine(root, year.ToString(CultureInfo.InvariantCulture)));

        if (string.IsNullOrWhiteSpace(configured))
        {
            Assert.SkipUnless(
                Directory.Exists(directory),
                $"Quellenarchiv {directory} nicht gefunden. Der Test läuft nur lokal; einen anderen Ordner legt {DirectoryVariable} fest.");
        }

        Assert.True(Directory.Exists(directory), $"Quellenarchiv {directory} aus {DirectoryVariable} nicht gefunden.");
        return directory;
    }

    /// <summary>Zeile von <c>sha256sum</c>, im Text- («  ») oder Binärmodus (« *»).</summary>
    [GeneratedRegex("^(?<hash>[0-9a-f]{64}) [ *](?<file>.+)$")]
    private static partial Regex ChecksumLine();
}
