using System.Text.RegularExpressions;
using System.Xml.Linq;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

using TaxBear.Tests.Shared;
using TaxBear.Web.Client.Resources;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Die Texte der Bedienung stehen in Resources/Texts.resx (Entscheidungsprotokoll vom 2026-12-14, Task 3.2): Jeder
/// Schlüssel, den der Client liest, steht in der Datei, jeder Schlüssel der Datei wird gelesen, und der Client findet ihn.
/// </summary>
public sealed partial class TextResourceTests
{
    private const string ClientFolder = "src/TaxBear.Web.Client";

    private static readonly IReadOnlyDictionary<string, string> Resources = XDocument.Load(RepositoryLayout.PathOf($"{ClientFolder}/Resources/Texts.resx"))
        .Root!.Elements("data")
        .ToDictionary(data => (string)data.Attribute("name")!, data => (string)data.Element("value")!, StringComparer.Ordinal);

    [Fact]
    public void Every_key_the_client_reads_exists_and_every_key_is_read()
    {
        var sources = SourceFiles().Select(File.ReadAllText).ToList();
        var used = sources.SelectMany(source => KeyAccess().Matches(source)).Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);

        Assert.Empty(sources.SelectMany(source => OtherAccess().Matches(source)).Select(match => match.Value));
        Assert.Empty(used.Except(Resources.Keys).Order(StringComparer.Ordinal));
        Assert.Empty(Resources.Keys.Except(used).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Texts_are_complete_and_number_their_placeholders_from_zero()
    {
        Assert.All(Resources, resource =>
        {
            Assert.False(string.IsNullOrWhiteSpace(resource.Value), resource.Key);
            Assert.Equal(resource.Value.Trim(), resource.Value);
            var numbers = Placeholder().Matches(resource.Value).Select(match => int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).Distinct().Order().ToList();
            Assert.Equal(Enumerable.Range(0, numbers.Count), numbers);
        });
    }

    [Fact]
    public void Client_finds_every_text_in_its_resources()
    {
        using var provider = new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider();
        var texts = provider.GetRequiredService<IStringLocalizer<Texts>>();

        Assert.All(Resources, resource =>
        {
            var text = texts[resource.Key];
            Assert.False(text.ResourceNotFound, resource.Key);
            Assert.Equal(resource.Value, text.Value);
        });
    }

    private static IEnumerable<string> SourceFiles()
    {
        var root = RepositoryLayout.PathOf(ClientFolder);
        return Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".razor", StringComparison.Ordinal) || path.EndsWith(".cs", StringComparison.Ordinal))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    }

    /// <summary>Zugriff mit festem Schlüssel: <c>T["Weiter"]</c> in Komponenten, <c>texts["…"]</c> in <c>UiText</c>.</summary>
    [GeneratedRegex("""\b(?:T|texts)\["([A-Za-z]+)"[,\]]""")]
    private static partial Regex KeyAccess();

    /// <summary>Zugriff ohne festen Schlüssel; den könnte der Test nicht prüfen.</summary>
    [GeneratedRegex("""\b(?:T|texts)\[(?!")""")]
    private static partial Regex OtherAccess();

    [GeneratedRegex("""\{(\d+)(?:[,:][^}]*)?\}""")]
    private static partial Regex Placeholder();
}
