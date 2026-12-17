using System.Globalization;
using System.Text.RegularExpressions;

using TaxBear.Tests.Shared;

namespace TaxBear.Web.Tests.Content;

/// <summary>
/// Entwurf für das Redesign (Spec 002, Task 2.1; AK-3.1): Jede Farbe steht einmal mit <c>light-dark()</c> in den
/// Variablen, die Paare erfüllen WCAG 2.1 AA in beiden Darstellungen (Text 4.5:1, Rahmen, Symbole und Fokus 3:1), und die
/// Datei nutzt nur Eigenes: keine Schriften, Bilder, Skripte oder Stile von anderswo.
/// </summary>
public sealed partial class DraftTests
{
    private const string Draft = "specs/002-redesign-demo/entwurf/index.html";

    private static readonly string Html = File.ReadAllText(RepositoryLayout.PathOf(Draft));

    /// <summary>Vordergrund, Hintergrund und Mindestkontrast, wie sie im Entwurf zusammen vorkommen.</summary>
    public static TheoryData<string, string, double> Pairs
    {
        get
        {
            var pairs = new TheoryData<string, string, double>();
            string[] text = ["--bg", "--surface", "--surface-2", "--primary-soft", "--error-soft", "--notice", "--demo", "--likely-soft", "--check-soft", "--auto-soft", "--tip-soft"];
            foreach (var background in text)
            {
                pairs.Add("--text", background, 4.5);
            }

            foreach (var background in new[] { "--bg", "--surface", "--surface-2", "--primary-soft", "--notice", "--demo" })
            {
                pairs.Add("--muted", background, 4.5);       // Erklärungen, Beschriftungen, Quellen
            }

            foreach (var background in new[] { "--bg", "--surface", "--surface-2", "--primary-soft", "--notice", "--error-soft", "--check-soft" })
            {
                pairs.Add("--primary", background, 4.5);     // Links, «Ändern» bei offenen Antworten, «Neu laden»
            }

            foreach (var background in new[] { "--bg", "--surface", "--primary-soft", "--check-soft" })
            {
                pairs.Add("--primary-strong", background, 4.5);  // Links und Knöpfe unter der Maus
            }

            pairs.Add("--on-primary", "--primary", 4.5);          // Hauptknöpfe
            pairs.Add("--on-primary", "--primary-strong", 4.5);   // Hauptknöpfe unter der Maus
            foreach (var background in new[] { "--bg", "--surface", "--surface-2", "--error-soft" })
            {
                pairs.Add("--error", background, 4.5);       // Fehlermeldungen, auch im Meldeformular
            }

            foreach (var background in new[] { "--bg", "--surface", "--surface-2" })
            {
                pairs.Add("--border", background, 3.0);      // Rahmen von Feldern, Knöpfen und Umschalter
                pairs.Add("--focus", background, 3.0);       // Fokus
            }

            foreach (var background in new[] { "--notice", "--surface", "--bg" })
            {
                pairs.Add("--notice-line", background, 3.0); // Linie und Symbol der Hinweise
            }

            foreach (var background in new[] { "--demo", "--surface", "--bg" })
            {
                pairs.Add("--demo-line", background, 3.0);   // Linie und Symbol der Demo
            }

            foreach (var group in new[] { "--likely", "--check", "--auto", "--tip" })
            {
                pairs.Add(group, "--surface", 3.0);          // Symbole der Gruppen
                pairs.Add(group, $"{group}-soft", 3.0);
                pairs.Add(group, "--bg", 3.0);
            }

            return pairs;
        }
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void Colors_have_enough_contrast_in_light_and_dark_mode(string foreground, string background, double minimum)
    {
        var colors = Colors();
        Assert.True(colors.ContainsKey(foreground), $"{foreground} fehlt in den Variablen.");
        Assert.True(colors.ContainsKey(background), $"{background} fehlt in den Variablen.");

        var light = Contrast(colors[foreground].Light, colors[background].Light);
        var dark = Contrast(colors[foreground].Dark, colors[background].Dark);
        Assert.True(light >= minimum, $"hell: {foreground} auf {background} hat {light:0.00}:1, verlangt sind {minimum}:1.");
        Assert.True(dark >= minimum, $"dunkel: {foreground} auf {background} hat {dark:0.00}:1, verlangt sind {minimum}:1.");
    }

    [Fact]
    public void Every_color_is_a_variable_with_a_light_and_a_dark_value()
    {
        var style = Style();
        var root = RootBlock().Match(style);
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

    private static string Style()
    {
        var style = StyleBlock().Match(Html);
        Assert.True(style.Success, "Der Entwurf hat keinen Block <style>.");
        return style.Groups[1].Value;
    }

    private static Dictionary<string, (string Light, string Dark)> Colors() =>
        LightDark().Matches(RootBlock().Match(Style()).Value)
            .ToDictionary(match => match.Groups[1].Value, match => (match.Groups[2].Value, match.Groups[3].Value), StringComparer.Ordinal);

    /// <summary>Kontrast nach WCAG 2.1 aus der relativen Leuchtdichte der beiden Farben.</summary>
    private static double Contrast(string first, string second)
    {
        var (a, b) = (Luminance(first), Luminance(second));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double Channel(int offset)
        {
            var value = int.Parse(hex.AsSpan(offset, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(1)) + (0.7152 * Channel(3)) + (0.0722 * Channel(5));
    }

    [GeneratedRegex(@"<style>([\s\S]*?)</style>")]
    private static partial Regex StyleBlock();

    [GeneratedRegex(@":root \{[^}]*\}")]
    private static partial Regex RootBlock();

    [GeneratedRegex(@"(--[a-z0-9-]+): light-dark\((#[0-9a-f]{6}), (#[0-9a-f]{6})\);")]
    private static partial Regex LightDark();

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
