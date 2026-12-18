using System.Text.RegularExpressions;

using TaxBear.Tests.Shared;

namespace TaxBear.Web.Tests.Content;

/// <summary>
/// Entwurf für das Redesign (Spec 002, Task 2.1; AK-3.1): Jede Farbe steht einmal mit <c>light-dark()</c> in den
/// Variablen, die Paare erfüllen WCAG 2.1 AA in beiden Darstellungen (Text 4.5:1, Rahmen, Symbole und Fokus 3:1), und die
/// Datei nutzt nur Eigenes: keine Schriften, Bilder, Skripte oder Stile von anderswo. Dieselben Paare prüft PaletteTests
/// in app.css.
/// </summary>
public sealed partial class DraftTests
{
    private static readonly string Html = File.ReadAllText(RepositoryLayout.PathOf(Palette.Draft));

    public static TheoryData<string, string, double> Pairs => Palette.Pairs();

    [Theory]
    [MemberData(nameof(Pairs))]
    public void Colors_have_enough_contrast_in_light_and_dark_mode(string foreground, string background, double minimum)
    {
        var colors = Palette.Colors(Palette.DraftCss());
        Assert.True(colors.ContainsKey(foreground), $"{foreground} fehlt in den Variablen.");
        Assert.True(colors.ContainsKey(background), $"{background} fehlt in den Variablen.");

        var light = Palette.Contrast(colors[foreground].Light, colors[background].Light);
        var dark = Palette.Contrast(colors[foreground].Dark, colors[background].Dark);
        Assert.True(light >= minimum, $"hell: {foreground} auf {background} hat {light:0.00}:1, verlangt sind {minimum}:1.");
        Assert.True(dark >= minimum, $"dunkel: {foreground} auf {background} hat {dark:0.00}:1, verlangt sind {minimum}:1.");
    }

    [Fact]
    public void Every_color_is_a_variable_with_a_light_and_a_dark_value()
    {
        var style = Palette.DraftCss();
        var root = Palette.RootBlock(style);
        Assert.True(root.Success, "Der Block :root mit den Variablen fehlt.");
        Assert.Contains("color-scheme: light dark;", root.Value, StringComparison.Ordinal);

        // In :root stehen Farben nur paarweise in light-dark(), der Schatten mit Deckkraft; ausserhalb von :root gibt es keine.
        var pairs = AnyLightDark().Matches(root.Value).Count;
        Assert.True(pairs >= 25, $"Nur {pairs} Farben mit light-dark().");
        Assert.Equal(2 * pairs, HexColor().Matches(root.Value).Count);

        var rules = style.Remove(root.Index, root.Length);
        Assert.Empty(HexColor().Matches(rules).Select(match => match.Value));
        Assert.Empty(ColorFunction().Matches(rules).Select(match => match.Value));
        Assert.Empty(NamedColor().Matches(rules).Select(match => match.Value));
    }

    [Fact]
    public void Every_variable_in_use_is_defined()
    {
        var defined = Definition().Matches(Html).Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        var used = Usage().Matches(Html).Select(match => match.Groups[1].Value)
            .Concat(TableToken().Matches(Html).SelectMany(match => match.Groups[1].Value.Split(' ')).Where(token => token.StartsWith("--", StringComparison.Ordinal)))
            .Distinct(StringComparer.Ordinal);

        var undefined = used.Where(name => !defined.Contains(name)).ToList();
        Assert.Empty(undefined);
    }

    [Fact]
    public void Draft_uses_only_its_own_content()
    {
        // Nichts lädt von anderswo: keine Attribute src und srcset, keine Elemente, die Fremdes einbinden, keine Importe.
        Assert.DoesNotMatch(@"\ssrc(set)?\s*=", Html);
        foreach (var element in new[] { "<link", "<iframe", "<object", "<embed", "<base", "<img", "<video", "<audio", "@import", "@font-face" })
        {
            Assert.DoesNotContain(element, Html, StringComparison.OrdinalIgnoreCase);
        }

        // Das Skript holt nichts nach und schickt nichts weg.
        foreach (var call in new[] { "fetch(", "XMLHttpRequest", "import(", "WebSocket", "EventSource", "sendBeacon", "Worker(" })
        {
            Assert.DoesNotContain(call, Html, StringComparison.Ordinal);
        }

        // Links und Verweise zeigen nur auf Stellen in der Datei.
        var links = Href().Matches(Html).Select(match => match.Groups[1].Value).Where(target => !target.StartsWith('#')).ToList();
        Assert.Empty(links);
        var urls = UrlReference().Matches(Html).Select(match => match.Groups[1].Value).Where(target => !target.StartsWith('#')).ToList();
        Assert.Empty(urls);
    }

    [Fact]
    public void Every_reference_points_to_an_element_of_the_draft()
    {
        var ids = Id().Matches(Html).Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        var targets = Href().Matches(Html).Select(match => match.Groups[1].Value)
            .Concat(UrlReference().Matches(Html).Select(match => match.Groups[1].Value))
            .Select(target => target.TrimStart('#'))
            .Concat(TemplateList().Matches(Html).SelectMany(match => match.Groups[1].Value.Split(' ')).Where(part => part.StartsWith("tpl-", StringComparison.Ordinal)))
            .Distinct(StringComparer.Ordinal);

        var missing = targets.Where(target => !ids.Contains(target)).ToList();
        Assert.Empty(missing);
    }

    [Fact]
    public void Ids_are_unique_in_the_page_and_in_each_template()
    {
        // Das Skript hängt an die IDs jeder Kopie einer Vorlage ein eigenes Suffix; eindeutig sein müssen sie in der Seite
        // und innerhalb jeder Vorlage.
        var page = Template().Replace(Html, match => match.Groups[1].Value + match.Groups[3].Value);
        var duplicates = Duplicates(page)
            .Concat(Template().Matches(Html).SelectMany(match => Duplicates(match.Groups[2].Value)))
            .ToList();
        Assert.Empty(duplicates);
    }

    private static IEnumerable<string> Duplicates(string html) =>
        Id().Matches(html)
            .GroupBy(match => match.Groups[1].Value, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

    [GeneratedRegex(@"light-dark\(#[0-9a-f]{6}(?:[0-9a-f]{2})?, #[0-9a-f]{6}(?:[0-9a-f]{2})?\)")]
    private static partial Regex AnyLightDark();

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b")]
    private static partial Regex HexColor();

    [GeneratedRegex(@"(?<=:[^;{}]*)\b(?:white|black|red|yellow|lightyellow|green|blue|gray|grey)\b")]
    private static partial Regex NamedColor();

    [GeneratedRegex(@"\b(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch|color)\(")]
    private static partial Regex ColorFunction();

    [GeneratedRegex(@"(--[a-z0-9-]+)\s*:")]
    private static partial Regex Definition();

    [GeneratedRegex(@"var\((--[a-z0-9-]+)")]
    private static partial Regex Usage();

    [GeneratedRegex(@"data-(?:token|check)=""([^""]+)""")]
    private static partial Regex TableToken();

    [GeneratedRegex(@"\shref=""([^""]*)""")]
    private static partial Regex Href();

    [GeneratedRegex(@"url\(([^)]*)\)")]
    private static partial Regex UrlReference();

    [GeneratedRegex(@"\sid=""([^""]+)""")]
    private static partial Regex Id();

    [GeneratedRegex(@"data-(?:pair|frame|print)=""([^""]+)""")]
    private static partial Regex TemplateList();

    [GeneratedRegex(@"(<template id=""[^""]+"">)([\s\S]*?)(</template>)")]
    private static partial Regex Template();
}
