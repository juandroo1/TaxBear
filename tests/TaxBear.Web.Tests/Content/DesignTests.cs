using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using TaxBear.Tests.Shared;

namespace TaxBear.Web.Tests.Content;

/// <summary>
/// Beary als SVG (Task 5.4; Entscheidungsprotokoll vom 2026-12-15): eine eigene Zeichnung aus Formen und Farben, ohne
/// Skripte, Stile, eingebettete oder fremde Inhalte. So bleibt sie unter der CSP harmlos, auch wenn jemand die Datei direkt
/// öffnet, und jede Füllung mit Verlauf findet ihren Verlauf.
/// </summary>
public sealed partial class BearyPictureTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    private static readonly string[] Shapes = ["svg", "defs", "radialGradient", "stop", "circle", "ellipse", "rect", "path"];

    public static TheoryData<string, int, int> Pictures => new()
    {
        { "beary.svg", 200, 150 },
        { "beary-head.svg", 120, 120 },
    };

    [Theory]
    [MemberData(nameof(Pictures))]
    public void Beary_is_drawn_from_shapes_only(string file, int width, int height)
    {
        var picture = XDocument.Load(RepositoryLayout.PathOf($"src/TaxBear.Web/wwwroot/{file}"));
        var root = picture.Root!;

        Assert.Equal(Svg + "svg", root.Name);
        Assert.Equal($"0 0 {width} {height}", (string?)root.Attribute("viewBox"));
        Assert.Equal([width.ToString(CultureInfo.InvariantCulture), height.ToString(CultureInfo.InvariantCulture)], [(string?)root.Attribute("width"), (string?)root.Attribute("height")]);
        Assert.All(root.DescendantsAndSelf(), element =>
        {
            Assert.Equal(Svg, element.Name.Namespace);
            Assert.Contains(element.Name.LocalName, Shapes);
            Assert.DoesNotContain(element.Attributes(), attribute =>
                attribute.Name.LocalName.StartsWith("on", StringComparison.OrdinalIgnoreCase)
                || attribute.Name.LocalName is "href" or "style" or "class");
        });

        var gradients = root.Descendants(Svg + "radialGradient").Select(gradient => (string?)gradient.Attribute("id")).ToHashSet(StringComparer.Ordinal);
        var references = root.Descendants().Attributes().SelectMany(attribute => Reference().Matches(attribute.Value)).Select(match => match.Groups[1].Value).ToList();
        Assert.NotEmpty(references);
        Assert.All(references, reference => Assert.Contains(reference, gradients));
    }

    [GeneratedRegex(@"url\(#([A-Za-z]+)\)")]
    private static partial Regex Reference();
}

/// <summary>
/// Farben und Variablen in app.css (Spec 002, Task 2.2; AK-2.6, AK-3.1): dieselben Variablen wie im freigegebenen Entwurf,
/// jede Farbe einmal mit <c>light-dark()</c>, die Paare nach WCAG 2.1 AA in beiden Darstellungen (Text 4.5:1, Rahmen,
/// Symbole und Fokus 3:1). Welche Hälfte gilt, legt <c>color-scheme</c> fest: das Gerät, <c>data-theme</c> auf <c>html</c>
/// oder der Druck; das prüft ThemeTests im Browser.
/// </summary>
public sealed partial class PaletteTests
{
    private static readonly string Css = File.ReadAllText(RepositoryLayout.PathOf(Palette.AppCss));

    public static TheoryData<string, string, double> Pairs => Palette.Pairs();

    [Theory]
    [MemberData(nameof(Pairs))]
    public void Colors_have_enough_contrast_in_light_and_dark_mode(string foreground, string background, double minimum)
    {
        var colors = Palette.Colors(Css);
        Assert.True(colors.ContainsKey(foreground), $"{foreground} fehlt in den Variablen.");
        Assert.True(colors.ContainsKey(background), $"{background} fehlt in den Variablen.");

        var light = Palette.Contrast(colors[foreground].Light, colors[background].Light);
        var dark = Palette.Contrast(colors[foreground].Dark, colors[background].Dark);
        Assert.True(light >= minimum, $"hell: {foreground} auf {background} hat {light:0.00}:1, verlangt sind {minimum}:1.");
        Assert.True(dark >= minimum, $"dunkel: {foreground} auf {background} hat {dark:0.00}:1, verlangt sind {minimum}:1.");
    }

    /// <summary>
    /// Abschnitt 1 des Entwurfs steht unverändert in app.css: die Variablen, <c>data-theme</c> und «Bewegung reduzieren».
    /// Einzige Änderung ist <c>vw</c> statt <c>cqi</c>, weil die App die Breite des Fensters nimmt statt die eines Rahmens
    /// (Entwurf, «Umsetzung»). Ändert sich ein Wert, ändert der Entwurf mit (Entscheidungsprotokoll vom 2026-12-18).
    /// </summary>
    [Fact]
    public void Variables_are_the_ones_of_the_draft()
    {
        var draft = Palette.DraftCss();
        var expected = Declarations(Palette.RootBlock(draft).Value)
            .ToDictionary(declaration => declaration.Key, declaration => declaration.Value.Replace("cqi", "vw", StringComparison.Ordinal), StringComparer.Ordinal);

        var actual = Declarations(Palette.RootBlock(Css).Value);
        Assert.True(expected.Count >= 50, $"Nur {expected.Count} Variablen im Entwurf.");
        Assert.Equal(expected.OrderBy(pair => pair.Key, StringComparer.Ordinal), actual.OrderBy(pair => pair.Key, StringComparer.Ordinal));
        Assert.DoesNotMatch(@"\dcqi\b", Css);

        Assert.Equal(Normalized(ThemeBlock().Matches(draft)), Normalized(ThemeBlock().Matches(Css)));
        Assert.Equal(2, ThemeBlock().Matches(Css).Count);
        Assert.Equal(Normalized(ReducedMotion().Matches(draft)), Normalized(ReducedMotion().Matches(Css)));
        Assert.Single(ReducedMotion().Matches(Css));
    }

    /// <summary>
    /// Task 2.7 hat den Block «Übergang» gelöscht (Entscheidungsprotokoll vom 2026-12-18): Keine Regel gibt dem Markup die
    /// Abstände des Browsers zurück, und keine hängt davon ab, welche Hülle in <c>main</c> steht.
    /// </summary>
    [Fact]
    public void The_transition_block_is_gone()
    {
        Assert.DoesNotContain("revert", Css, StringComparison.Ordinal);
        Assert.DoesNotMatch(@":has\(\s*>\s*\.hero", Css);
        Assert.DoesNotContain("Übergang bis", Css, StringComparison.Ordinal);
    }

    /// <summary>
    /// Farben stehen nur in <c>:root</c>, paarweise in <c>light-dark()</c>, der Schatten mit Deckkraft. Das Gerät wirkt nur
    /// über <c>color-scheme: light dark</c>, nicht über eine Media Query; sonst gälte sie auch mit <c>data-theme</c>.
    /// </summary>
    [Fact]
    public void Every_color_is_a_variable_with_a_light_and_a_dark_value()
    {
        var root = Palette.RootBlock(Css);
        Assert.True(root.Success, "Der Block :root mit den Variablen fehlt.");
        Assert.Contains("color-scheme: light dark;", root.Value, StringComparison.Ordinal);

        var pairs = AnyLightDark().Matches(root.Value).Count;
        Assert.True(pairs >= 25, $"Nur {pairs} Farben mit light-dark().");
        Assert.Equal(2 * pairs, HexColor().Matches(root.Value).Count);
        Assert.DoesNotContain("prefers-color-scheme", Css, StringComparison.Ordinal);
    }

    /// <summary>
    /// Ausserhalb von <c>:root</c> keine Farbe als Hexwert, Name oder Funktion, sonst gälte sie in beiden Darstellungen.
    /// Das gälte auch für CSS von Komponenten (<c>*.razor.css</c>); seit Spec 002, Task 2.4 steht alles in app.css.
    /// </summary>
    [Fact]
    public void Rules_take_their_colors_from_the_variables()
    {
        var sheets = ComponentStyleSheets().Prepend(Palette.AppCss).ToArray();

        var found = sheets.SelectMany(sheet => Colors(sheet).Select(color => $"{sheet}: {color}")).ToArray();
        Assert.True(found.Length == 0, $"Farben ausserhalb der Variablen: {string.Join("; ", found)}");
    }

    /// <summary>
    /// Jede Variable, die eine Regel nutzt, ist deklariert: in app.css, im CSS einer Komponente oder im Attribut
    /// <c>style</c> einer Komponente. Sonst fiele <c>var()</c> nach einem Tippfehler still auf den Standardwert zurück.
    /// </summary>
    [Fact]
    public void Rules_use_only_declared_variables()
    {
        var styles = ComponentStyleSheets()
            .Select(sheet => File.ReadAllText(RepositoryLayout.PathOf(sheet)))
            .Prepend(Css)
            .Concat(SourceTree.Files("*.razor").SelectMany(file => InlineStyle().Matches(File.ReadAllText(RepositoryLayout.PathOf(file))).Select(match => match.Groups[1].Value + ";")))
            .ToArray();

        var declared = styles.SelectMany(style => Declaration().Matches(style).Select(match => match.Groups[1].Value)).ToHashSet(StringComparer.Ordinal);
        var used = styles.SelectMany(style => Usage().Matches(style).Select(match => match.Groups[1].Value)).ToHashSet(StringComparer.Ordinal);

        Assert.True(used.Count >= 20, $"Nur {used.Count} Variablen genutzt.");
        var missing = used.Where(name => !declared.Contains(name)).Order(StringComparer.Ordinal).ToArray();
        Assert.True(missing.Length == 0, $"Genutzt, aber nirgends deklariert: {string.Join(", ", missing)}");
    }

    private static IEnumerable<string> Colors(string sheet)
    {
        string rules;
        if (sheet == Palette.AppCss)
        {
            var root = Palette.RootBlock(Css);
            rules = Css.Remove(root.Index, root.Length);
        }
        else
        {
            rules = File.ReadAllText(RepositoryLayout.PathOf(sheet));
        }

        return HexColor().Matches(rules).Concat(NamedColor().Matches(rules)).Concat(ColorFunction().Matches(rules)).Select(match => match.Value);
    }

    /// <summary>Das CSS der Komponenten aller Projekte unter <c>src</c>.</summary>
    private static IEnumerable<string> ComponentStyleSheets() => SourceTree.Files("*.razor.css");

    /// <summary>Die Variablen eines Blocks mit ihrem Wert, Leerraum zusammengefasst.</summary>
    private static Dictionary<string, string> Declarations(string block) =>
        Declaration().Matches(block).ToDictionary(match => match.Groups[1].Value, match => Whitespace().Replace(match.Groups[2].Value.Trim(), " "), StringComparer.Ordinal);

    private static string[] Normalized(MatchCollection blocks) => [.. blocks.Select(block => Whitespace().Replace(block.Value, " "))];

    [GeneratedRegex(@"(--[a-z0-9-]+):\s*([^;]+);")]
    private static partial Regex Declaration();

    [GeneratedRegex(@"var\(\s*(--[a-z0-9-]+)")]
    private static partial Regex Usage();

    [GeneratedRegex(@"\bstyle=""([^""]*)""")]
    private static partial Regex InlineStyle();

    [GeneratedRegex(@":root\[data-theme=""(?:light|dark)""\] \{[^}]*\}")]
    private static partial Regex ThemeBlock();

    [GeneratedRegex(@"@media \(prefers-reduced-motion: reduce\) \{\s*:root \{[^}]*\}\s*\}")]
    private static partial Regex ReducedMotion();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"light-dark\(#[0-9a-f]{6}(?:[0-9a-f]{2})?, #[0-9a-f]{6}(?:[0-9a-f]{2})?\)")]
    private static partial Regex AnyLightDark();

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b")]
    private static partial Regex HexColor();

    [GeneratedRegex(@"(?<=:[^;{}]*)\b(?:white|black|red|yellow|lightyellow|green|blue|gray|grey)\b")]
    private static partial Regex NamedColor();

    [GeneratedRegex(@"\b(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch|color)\(")]
    private static partial Regex ColorFunction();
}

/// <summary>
/// Bewegung in app.css (Spec 002, AK-3.6 und AK-4.1): Die einzige Animation ist das Wippen von Beary auf der
/// Ladeanzeige. Sie steht nur in <c>@media (prefers-reduced-motion: no-preference)</c>, damit mit «Bewegung reduzieren»
/// nichts wippt, und nimmt Dauer, Kurve und Weg aus den Variablen. Ladeanzeige und Wippen stehen wie im Entwurf
/// (Variante A). Dass Beary im Browser wippt und mit «Bewegung reduzieren» still steht, prüft ThemeTests; die Übergänge
/// setzt «Bewegung reduzieren» über <c>--duration</c> auf 0 ms (PaletteTests).
/// </summary>
public sealed partial class MotionTests
{
    private static readonly string Css = WithoutComments(File.ReadAllText(RepositoryLayout.PathOf(Palette.AppCss)));

    [Fact]
    public void The_only_animation_floats_beary_while_loading_and_only_without_reduced_motion()
    {
        var draft = WithoutComments(Palette.DraftCss());

        var animation = Assert.Single(Animation().Matches(Css));
        var block = Assert.Single(NoPreference().Matches(Css));
        Assert.InRange(animation.Index, block.Index, block.Index + block.Length);
        Assert.Equal(
            ".loading-beary { animation: beary-float var(--float-duration) var(--float-ease) infinite; }",
            Normalized(block.Groups["rules"].Value));
        Assert.Contains("animation: beary-float var(--float-duration) var(--float-ease) infinite;", draft, StringComparison.Ordinal);

        Assert.Equal(["beary-float"], Keyframes().Matches(Css).Select(match => match.Groups["name"].Value));
        Assert.Equal(Normalized(Keyframes().Match(draft).Value), Normalized(Keyframes().Match(Css).Value));
        foreach (var selector in new[] { ".loading-step", ".loading-beary" })
        {
            Assert.Equal(Normalized(Rule(draft, selector)), Normalized(Rule(Css, selector)));
        }
    }

    /// <summary>
    /// Die erste Regel mit genau diesem Selektor am Anfang einer Zeile, also ausserhalb von Media Queries.
    /// </summary>
    private static string Rule(string css, string selector)
    {
        var rule = Regex.Match(css, $@"(?m)^{Regex.Escape(selector)} \{{[^}}]*\}}");
        Assert.True(rule.Success, $"Die Regel {selector} fehlt.");
        return rule.Value;
    }

    private static string Normalized(string css) => Whitespace().Replace(css.Trim(), " ");

    private static string WithoutComments(string css) => Comment().Replace(css, string.Empty);

    [GeneratedRegex(@"\banimation(?:-[a-z-]+)?\s*:")]
    private static partial Regex Animation();

    [GeneratedRegex(@"@media \(prefers-reduced-motion: no-preference\) \{(?<rules>(?:[^{}]*\{[^{}]*\})*\s*)\}")]
    private static partial Regex NoPreference();

    [GeneratedRegex(@"@keyframes (?<name>[a-z-]+) \{(?:[^{}]*\{[^{}]*\})*\s*\}")]
    private static partial Regex Keyframes();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}

/// <summary>
/// Eigene Symbole (Spec 002, Task 2.3; plan.md, Abschnitt 3): Sie stehen im unsichtbaren SVG am Anfang jeder Seite
/// (<c>IconSprite</c>) genau so wie im freigegebenen Entwurf. Jedes Symbol, das eine Komponente mit <c>Icon</c> einbindet,
/// steht dort, und jedes dort wird genutzt.
/// </summary>
public sealed partial class IconTests
{
    private const string Sprite = "src/TaxBear.Web/Components/Layout/IconSprite.razor";

    [Fact]
    public void Icons_are_the_ones_of_the_draft()
    {
        var draft = Symbols(File.ReadAllText(RepositoryLayout.PathOf(Palette.Draft)));
        var sprite = Symbols(File.ReadAllText(RepositoryLayout.PathOf(Sprite)));

        Assert.Equal(
            ["i-bildschirm", "i-blitz", "i-chevron", "i-drucker", "i-extern", "i-fehler", "i-frage", "i-gluehbirne", "i-haekchen", "i-info", "i-kreuz", "i-mond", "i-pfeil", "i-sonne", "i-warnung"],
            sprite.Keys.Order(StringComparer.Ordinal));
        Assert.All(sprite, symbol =>
        {
            Assert.True(draft.TryGetValue(symbol.Key, out var expected), $"{symbol.Key} fehlt im Entwurf.");
            Assert.Equal(expected, symbol.Value);
        });
    }

    [Fact]
    public void Every_icon_in_the_components_exists_and_every_icon_is_used()
    {
        var defined = Symbols(File.ReadAllText(RepositoryLayout.PathOf(Sprite))).Keys.ToHashSet(StringComparer.Ordinal);
        var used = SourceTree.Files("*.razor")
            .SelectMany(file => IconUse().Matches(File.ReadAllText(RepositoryLayout.PathOf(file))))
            .Select(match => $"i-{match.Groups[1].Value}")
            .ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(used);
        Assert.Empty(used.Except(defined).Order(StringComparer.Ordinal));
        Assert.Empty(defined.Except(used).Order(StringComparer.Ordinal));
    }

    /// <summary>Die Symbole einer Datei nach ID, Leerraum zusammengefasst.</summary>
    private static Dictionary<string, string> Symbols(string markup) =>
        Symbol().Matches(markup).ToDictionary(match => match.Groups[1].Value, match => Whitespace().Replace(match.Value, " "), StringComparer.Ordinal);

    [GeneratedRegex(@"<symbol id=""(i-[a-z]+)""[^>]*>.*?</symbol>", RegexOptions.Singleline)]
    private static partial Regex Symbol();

    [GeneratedRegex(@"<Icon\b[^>]*\bName=""([a-z]+)""")]
    private static partial Regex IconUse();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}

/// <summary>Dateien der Projekte unter <c>src</c>.</summary>
internal static class SourceTree
{
    /// <summary>Die Dateien eines Musters in allen Projekten unter <c>src</c>, relativ zum Repo, ohne Build-Ausgaben.</summary>
    public static IEnumerable<string> Files(string pattern) =>
        Directory.EnumerateFiles(RepositoryLayout.PathOf("src"), pattern, SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(RepositoryLayout.Root, path).Replace('\\', '/'))
            .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
}
