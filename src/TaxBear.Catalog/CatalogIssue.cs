using System.Globalization;

namespace TaxBear.Catalog;

/// <summary>Art eines Fehlers im Katalog.</summary>
public enum CatalogIssueCode
{
    /// <summary>Ordner oder Datei fehlt oder ist unbekannt.</summary>
    Structure,

    /// <summary>Kein gültiges YAML im Katalogformat.</summary>
    Syntax,

    /// <summary>Entspricht nicht dem JSON-Schema.</summary>
    Schema,

    /// <summary>Verstösst gegen eine fachliche Prüfung, z. B. eine Quelle fehlt im Register.</summary>
    Content,

    /// <summary>Verifizierungsvermerk ungültig, z. B. weil sich der Eintrag seit der Prüfung geändert hat (AK-6.4).</summary>
    Verification,
}

/// <summary>
/// Ein Fehler im Katalog. <see cref="File"/> ist relativ zum Katalogordner und mit «/» geschrieben; Zeile und Spalte
/// beginnen bei 1 und sind 0, wenn es keine Stelle gibt (z. B. bei einer fehlenden Datei).
/// </summary>
public sealed record CatalogIssue(CatalogIssueCode Code, string File, int Line, int Column, string Pointer, string Message)
{
    public override string ToString()
    {
        var place = Line > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{File}:{Line}:{Column}")
            : File;
        return Pointer.Length > 0 ? $"{place}: {Pointer}: {Message}" : $"{place}: {Message}";
    }
}
