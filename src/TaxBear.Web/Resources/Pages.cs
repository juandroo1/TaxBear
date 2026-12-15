namespace TaxBear.Web.Resources;

/// <summary>
/// Texte der Startseite, der Kopf- und Fussleiste, der Inhalts- und der Fehlerseiten in <c>Pages.resx</c> (Deutsch),
/// gelesen mit <c>IStringLocalizer&lt;Pages&gt;</c>; Französisch kommt später als <c>Pages.fr.resx</c>
/// (Entscheidungsprotokoll vom 2026-12-14, Task 5.1; Kopfzeile und Fehlerseiten seit Task 5.4). Die Klasse dient nur
/// als Schlüssel für die Ressourcen. In Komponenten heisst sie <c>PageTexts</c> (<c>_Imports.razor</c>), weil
/// <c>Pages</c> dort auch der Namensraum der Seiten ist.
/// </summary>
public sealed class Pages;
