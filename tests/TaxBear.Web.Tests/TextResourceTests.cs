using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

using TaxBear.Tests.Shared;
using TaxBear.Web.Client.Resources;
using TaxBear.Web.Client.State;

using PageTexts = TaxBear.Web.Resources.Pages;

namespace TaxBear.Web.Tests;

/// <summary>
/// Texte für Nutzer stehen in Ressourcen (CLAUDE.md): die Bedienung des Fragebogens in Texts.resx des Clients
/// (Entscheidungsprotokoll vom 2026-12-14, Task 3.2), Startseite, Fussleiste und Inhaltsseiten in Pages.resx des Servers
/// (Task 5.1). Jeder Schlüssel, den der Code liest, steht in der Datei, jeder Schlüssel der Datei wird gelesen, und der
/// Code findet ihn.
/// </summary>
public sealed partial class TextResourceTests
{
    private static readonly ResourceSet Client = new("Client", "src/TaxBear.Web.Client", typeof(Texts));

    private static readonly ResourceSet Server = new("Server", "src/TaxBear.Web", typeof(PageTexts));

    public static TheoryData<string> Sets => [Client.Name, Server.Name];

    [Theory]
    [MemberData(nameof(Sets))]
    public void Every_key_the_code_reads_exists_and_every_key_is_read(string set)
    {
        var resources = Set(set);
        var sources = resources.SourceFiles().Select(File.ReadAllText).ToList();
        var used = sources.SelectMany(source => KeyAccess().Matches(source)).Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);

        Assert.Empty(sources.SelectMany(source => OtherAccess().Matches(source)).Select(match => match.Value));
        Assert.Empty(used.Except(resources.Texts.Keys).Order(StringComparer.Ordinal));
        Assert.Empty(resources.Texts.Keys.Except(used).Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Sets))]
    public void Texts_are_complete_and_number_their_placeholders_from_zero(string set) =>
        Assert.All(Set(set).Texts, resource =>
        {
            Assert.False(string.IsNullOrWhiteSpace(resource.Value), resource.Key);
            Assert.Equal(resource.Value.Trim(), resource.Value);
            var numbers = Placeholder().Matches(resource.Value).Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)).Distinct().Order().ToList();
            Assert.Equal(Enumerable.Range(0, numbers.Count), numbers);
        });

    [Theory]
    [MemberData(nameof(Sets))]
    public void Code_finds_every_text_in_its_resources(string set)
    {
        var resources = Set(set);
        using var provider = new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider();
        var texts = provider.GetRequiredService<IStringLocalizerFactory>().Create(resources.Type);

        Assert.All(resources.Texts, resource =>
        {
            var text = texts[resource.Key];
            Assert.False(text.ResourceNotFound, resource.Key);
            Assert.Equal(resource.Value, text.Value);
        });
    }

    /// <summary>Ein Text mit Link (<c>LinkedText</c>) hat den Platzhalter {0} genau einmal; der Linktext steht in «…Link».</summary>
    [Fact]
    public void Page_texts_with_a_link_contain_its_placeholder_once()
    {
        var links = Server.Texts.Keys.Where(key => key.EndsWith("Link", StringComparison.Ordinal)).ToList();

        Assert.Equal(["HomePrivacyLink", "ImprintSourceLink", "PrivacyContactLink"], links.Order(StringComparer.Ordinal));
        Assert.All(links, link =>
        {
            var text = Server.Texts[link[..^"Link".Length]];
            Assert.Single(Placeholder().Matches(text));
            Assert.Contains("{0}", text, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// Startseite und Inhaltsseiten nennen den Fragebogen so, wie er sich zeigt: dieselben Sätze wie im Fragebogen, die
    /// Beschriftungen von «Deine Daten» und der Name des Eintrags im Speicher des Browsers (Task 5.1).
    /// </summary>
    [Fact]
    public void Page_texts_name_the_questionnaire_as_it_shows_itself()
    {
        Assert.Equal(Client.Texts["NoTaxYear"], Server.Texts["NoTaxYear"]);
        Assert.Equal(Client.Texts["SourcesNewTab"], Server.Texts["SourcesNewTab"]);
        Assert.Equal(Client.Texts["EvaluationNotice"], Server.Texts["MethodLimitsNotice"]);
        Assert.Contains($"«{QuestionnaireState.StorageKey}»", Server.Texts["PrivacyStorageSession"], StringComparison.Ordinal);
        Assert.Contains($"«{Client.Texts["SaveOnDevice"]}»", Server.Texts["PrivacyStorageDevice"], StringComparison.Ordinal);
        Assert.Contains($"«{Client.Texts["DeleteData"]}»", Server.Texts["PrivacyStorageDelete"], StringComparison.Ordinal);
    }

    /// <summary>
    /// Die Datenschutzerklärung nennt den Eintrag der Darstellung so, wie theme.js ihn schreibt, und die Wahl mit den Namen
    /// des Umschalters (Spec 002, AK-2.7). Der Name des Knopfs auf dem Smartphone beginnt mit dem Namen der Gruppe.
    /// </summary>
    [Fact]
    public void Privacy_text_names_the_theme_entry_as_the_script_writes_it()
    {
        var script = File.ReadAllText(RepositoryLayout.PathOf("src/TaxBear.Web/wwwroot/theme.js"));
        var key = ThemeKey().Matches(script);
        var text = Server.Texts["PrivacyStorageTheme"];

        Assert.Equal("taxbear.darstellung", Assert.Single(key).Groups[1].Value);
        Assert.Contains($"«{key[0].Groups[1].Value}»", text, StringComparison.Ordinal);
        Assert.All(new[] { "ThemeLight", "ThemeDark", "ThemeSystem" }, option => Assert.Contains($"«{Server.Texts[option]}»", text, StringComparison.Ordinal));
        Assert.Equal($"{Server.Texts["ThemeLegend"]}: {{0}}", Server.Texts["ThemeCycleName"]);
    }

    private static ResourceSet Set(string name) => name == Client.Name ? Client : Server;

    /// <summary>Der Schlüssel des Eintrags im localStorage, wie theme.js ihn festlegt.</summary>
    [GeneratedRegex("""const key = '([^']+)';""")]
    private static partial Regex ThemeKey();

    /// <summary>Zugriff mit festem Schlüssel: <c>T["Weiter"]</c> in Komponenten, <c>texts["…"]</c> in Hilfsklassen.</summary>
    [GeneratedRegex("""\b(?:T|texts)\["([A-Za-z]+)"[,\]]""")]
    private static partial Regex KeyAccess();

    /// <summary>Zugriff ohne festen Schlüssel; den könnte der Test nicht prüfen.</summary>
    [GeneratedRegex("""\b(?:T|texts)\[(?!")""")]
    private static partial Regex OtherAccess();

    [GeneratedRegex("""\{(\d+)(?:[,:][^}]*)?\}""")]
    private static partial Regex Placeholder();

    /// <summary>Eine Ressourcendatei <c>Resources/&lt;Typ&gt;.resx</c> mit dem Projekt, dessen Code sie liest.</summary>
    private sealed class ResourceSet(string name, string folder, Type type)
    {
        public string Name { get; } = name;

        public string Folder { get; } = folder;

        public Type Type { get; } = type;

        public IReadOnlyDictionary<string, string> Texts { get; } = XDocument.Load(RepositoryLayout.PathOf($"{folder}/Resources/{type.Name}.resx"))
            .Root!.Elements("data")
            .ToDictionary(data => (string)data.Attribute("name")!, data => (string)data.Element("value")!, StringComparer.Ordinal);

        public IEnumerable<string> SourceFiles()
        {
            var root = RepositoryLayout.PathOf(Folder);
            return Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
                .Where(path => path.EndsWith(".razor", StringComparison.Ordinal) || path.EndsWith(".cs", StringComparison.Ordinal))
                .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
        }
    }
}
