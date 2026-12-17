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
/// Farbwelt in app.css (Task 5.4; Entscheidungsprotokoll vom 2026-12-15): Texte mindestens 4.5:1, Rahmen und Fokus
/// mindestens 3:1, hell wie dunkel (WCAG 2.1 AA, 1.4.3 und 1.4.11). Alle Farben kommen aus den Variablen; der Dark Mode
/// setzt jede Variable neu und gilt nur am Bildschirm, damit der Druck hell bleibt.
/// </summary>
public sealed partial class PaletteTests
{
    private const string DarkMode = "@media screen and (prefers-color-scheme: dark)";

    private const string AppCss = "src/TaxBear.Web/wwwroot/app.css";

    private static readonly string Css = File.ReadAllText(RepositoryLayout.PathOf(AppCss));

    /// <summary>Vordergrund, Hintergrund, Mindestkontrast und wo das Paar vorkommt.</summary>
    public static TheoryData<string, string, double> Pairs => new()
    {
        { "--text", "--bg", 4.5 },              // Text
        { "--text", "--surface", 4.5 },         // «TaxBear» in der Kopfzeile
        { "--muted", "--bg", 4.5 },             // Hinweise, Erklärungen, Fussleiste
        { "--primary", "--bg", 4.5 },           // Links und Text der hellen Knöpfe
        { "--on-primary", "--primary", 4.5 },   // Text der Knöpfe «Weiter», «Zum Fragebogen»
        { "--on-primary", "--primary-hover", 4.5 },
        { "--error", "--bg", 4.5 },             // Fehlermeldungen
        { "--text", "--notice", 4.5 },          // Hinweise mit gelbem Hintergrund
        { "--primary", "--notice", 4.5 },       // Link «Datenschutz» im Hinweis der Startseite
        { "--text", "--demo", 4.5 },            // Demo-Hinweis, «Nicht geprüft»
        { "--border", "--bg", 3.0 },            // Rahmen der Eingabefelder und Karten
        { "--focus", "--bg", 3.0 },             // Fokus
        { "--focus", "--surface", 3.0 },        // Fokus in der Kopfzeile
        { "--likely", "--bg", 3.0 },            // Linie «Wahrscheinlich möglich»
        { "--notice-line", "--bg", 3.0 },       // Linie «Bitte prüfen»
        { "--demo-line", "--bg", 3.0 },         // Linie des Demo-Hinweises, Rahmen von «Nicht geprüft»
        { "--demo-line", "--surface", 3.0 },    // Linie des Demo-Hinweises in der Kopfzeile
    };

    [Theory]
    [MemberData(nameof(Pairs))]
    public void Colors_have_enough_contrast_in_light_and_dark_mode(string foreground, string background, double minimum)
    {
        foreach (var (mode, colors) in new[] { ("hell", Light()), ("dunkel", Dark()) })
        {
            var ratio = Contrast(colors[foreground], colors[background]);
            Assert.True(ratio >= minimum, $"{mode}: {foreground} auf {background} hat {ratio:0.00}:1, verlangt sind {minimum}:1.");
        }
    }

    [Fact]
    public void Dark_mode_sets_every_color_and_applies_only_on_screen()
    {
        Assert.Equal(Light().Keys.Order(StringComparer.Ordinal), Dark().Keys.Order(StringComparer.Ordinal));
        Assert.Single(Regex.Matches(Css, Regex.Escape(DarkMode)));
        Assert.Contains("color-scheme: dark;", DarkBlock(), StringComparison.Ordinal);
    }

    /// <summary>
    /// Ausserhalb der Variablen keine Farbe als Hexwert oder Name, sonst gälte sie auch im Dark Mode. Das gilt auch für das
    /// CSS der Komponenten (<c>*.razor.css</c>).
    /// </summary>
    [Fact]
    public void Rules_take_their_colors_from_the_variables()
    {
        var sheets = ComponentStyleSheets().Prepend(AppCss).ToArray();
        Assert.Contains("src/TaxBear.Web/Components/Layout/MainLayout.razor.css", sheets);

        var found = sheets.SelectMany(sheet => Colors(sheet).Select(color => $"{sheet}: {color}")).ToArray();
        Assert.True(found.Length == 0, $"Farben ausserhalb der Variablen: {string.Join("; ", found)}");
    }

    private static IEnumerable<string> Colors(string sheet)
    {
        var rules = sheet == AppCss
            ? Css.Replace(LightBlock(), string.Empty, StringComparison.Ordinal).Replace(DarkBlock(), string.Empty, StringComparison.Ordinal)
            : File.ReadAllText(RepositoryLayout.PathOf(sheet));
        return HexColor().Matches(rules).Concat(NamedColor().Matches(rules)).Concat(ColorFunction().Matches(rules)).Select(match => match.Value);
    }

    /// <summary>Das CSS der Komponenten aller Projekte unter <c>src</c>, ohne Build-Ausgaben.</summary>
    private static IEnumerable<string> ComponentStyleSheets() =>
        Directory.EnumerateFiles(RepositoryLayout.PathOf("src"), "*.razor.css", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(RepositoryLayout.Root, path).Replace('\\', '/'))
            .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

    private static Dictionary<string, string> Light() => Variables(LightBlock());

    private static Dictionary<string, string> Dark() => Variables(DarkBlock());

    private static string LightBlock() => RootBlock().Match(Css).Value;

    private static string DarkBlock()
    {
        var start = Css.IndexOf(DarkMode, StringComparison.Ordinal);
        Assert.True(start >= 0, $"app.css hat keinen Dark Mode, der nur am Bildschirm gilt: «{DarkMode}» fehlt.");
        return RootBlock().Match(Css, start).Value;
    }

    private static Dictionary<string, string> Variables(string block)
    {
        var variables = Variable().Matches(block).ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value, StringComparer.Ordinal);
        Assert.NotEmpty(variables);
        return variables;
    }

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

    [GeneratedRegex(@":root \{[^}]*\}")]
    private static partial Regex RootBlock();

    [GeneratedRegex(@"(--[a-z-]+): (#[0-9a-f]{6});")]
    private static partial Regex Variable();

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b")]
    private static partial Regex HexColor();

    [GeneratedRegex(@"(?<=:[^;{}]*)\b(?:white|black|red|yellow|lightyellow|green|blue|gray|grey)\b")]
    private static partial Regex NamedColor();

    [GeneratedRegex(@"\b(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch)\(")]
    private static partial Regex ColorFunction();
}
