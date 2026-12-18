using System.Globalization;
using System.Text.RegularExpressions;

namespace TaxBear.Tests.Shared;

/// <summary>
/// Farben aus den Variablen eines Stylesheets (Spec 002, plan.md, Abschnitt 3): Jede Farbe steht einmal im Block
/// <c>:root</c>, hell und dunkel mit <c>light-dark()</c>. Dazu der Kontrast nach WCAG 2.1 und die Farbpaare, die der Entwurf
/// und die App zusammen zeigen. Wird als Datei in die Testprojekte verlinkt.
/// </summary>
internal static partial class Palette
{
    public const string AppCss = "src/TaxBear.Web/wwwroot/app.css";

    public const string Draft = "specs/002-redesign-demo/entwurf/index.html";

    /// <summary>Vordergrund, Hintergrund und Mindestkontrast, wie sie im Entwurf und in der App zusammen vorkommen.</summary>
    public static TheoryData<string, string, double> Pairs()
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

        foreach (var background in new[] { "--bg", "--surface", "--primary-soft", "--notice", "--check-soft" })
        {
            pairs.Add("--primary-strong", background, 4.5);  // Links und Knöpfe unter der Maus, auch im Hinweis der Startseite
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

    /// <summary>Der Inhalt des Blocks <c>style</c> im Entwurf.</summary>
    public static string DraftCss()
    {
        var style = StyleBlock().Match(File.ReadAllText(RepositoryLayout.PathOf(Draft)));
        if (!style.Success)
        {
            throw new InvalidOperationException("Der Entwurf hat keinen Block <style>.");
        }

        return style.Groups[1].Value;
    }

    /// <summary>Der erste Block <c>:root { … }</c>, also der mit den Variablen.</summary>
    public static Match RootBlock(string css) => Root().Match(css);

    /// <summary>Die Farben im Block <c>:root</c>: Name mit Wert für hell und für dunkel, je als <c>#rrggbb</c>.</summary>
    public static Dictionary<string, (string Light, string Dark)> Colors(string css) =>
        LightDark().Matches(RootBlock(css).Value)
            .ToDictionary(match => match.Groups[1].Value, match => (match.Groups[2].Value, match.Groups[3].Value), StringComparer.Ordinal);

    /// <summary>Kontrast nach WCAG 2.1 aus der relativen Leuchtdichte der beiden Farben.</summary>
    public static double Contrast(string first, string second)
    {
        var (a, b) = (Luminance(first), Luminance(second));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>Eine Farbe <c>#rrggbb</c>, wie <c>getComputedStyle</c> sie nennt, z. B. «rgb(243, 246, 246)».</summary>
    public static string Rgb(string hex) =>
        string.Create(CultureInfo.InvariantCulture, $"rgb({Channel(hex, 1)}, {Channel(hex, 3)}, {Channel(hex, 5)})");

    private static double Luminance(string hex)
    {
        double Linear(int offset)
        {
            var value = Channel(hex, offset) / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Linear(1)) + (0.7152 * Linear(3)) + (0.0722 * Linear(5));
    }

    private static int Channel(string hex, int offset) => int.Parse(hex.AsSpan(offset, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"<style>([\s\S]*?)</style>")]
    private static partial Regex StyleBlock();

    [GeneratedRegex(@":root \{[^}]*\}")]
    private static partial Regex Root();

    [GeneratedRegex(@"(--[a-z0-9-]+): light-dark\((#[0-9a-f]{6}), (#[0-9a-f]{6})\);")]
    private static partial Regex LightDark();
}
