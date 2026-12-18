# Plan 002 – TaxBear: Redesign, Dark Mode und Demo

Bezieht sich auf: `spec.md` Version 0.1. Was hier nicht steht, regelt Plan 001.

## 1. Grundsätze

- Plan 001 gilt weiter, vor allem Architektur und Render-Modi (Abschnitt 1), Datenschutz und Sicherheit (Abschnitt 6) und UI und Texte (Abschnitt 7). Dieser Plan beschreibt nur, was sich ändert.
- Nur eigene Dateien aus dem eigenen Origin: CSS, SVG und ein kleines JavaScript. Kein CSS-Framework, keine Komponentenbibliothek (z. B. MudBlazor oder Fluent UI), keine npm-Pakete und kein Build-Schritt für CSS. Grund: Jede zusätzliche Bibliothek im Client verlängert die Ladezeit des Fragebogens, die schon über dem Ziel liegt (Spec 001, «Offene Fragen»), und bringt ihr eigenes Erscheinungsbild mit.
- Systemschrift wie heute; eine eigene Schrift nur nach Entscheid im Entwurf (Task 2.1).
- Das Markup bleibt semantisch wie in Plan 001, Abschnitt 7: Überschriften, `fieldset` und `legend`, Live-Regionen, Fokusführung. Tests passen sich dem neuen Markup an, das geprüfte Verhalten bleibt.
- Kleine Schritte: Jeder Task ändert einen Bereich der Oberfläche und zeigt in seinem Pull Request Bildschirmfotos vorher und nachher.

## 2. Demo-Modus

### Einstellung und Verhalten

- Der Demo-Modus ist die bestehende Einstellung `TAXBEAR_SHOW_UNVERIFIED=true`, lokal wie auf dem Server. Sie liefert schon heute Entwürfe und nicht verifizierte Angaben mit Vermerk (Plan 001, Abschnitt 8). Neu:
  - `docker-compose.prod.yml` setzt sie nicht mehr fest auf `false`; auf dem Server gilt der Wert aus `.env`, leer gilt wie bisher als `false`.
  - Die Texte nennen den Modus «Demo» statt «Entwicklungsmodus», auch lokal. Ein eigener Modus nur für die Entwicklung brächte eine zweite Einstellung und keinen Nutzen.
  - Der Hinweis aus AK-1.2 steht im Layout in der Kopfzeile unter dem Namen, also auf jeder Seite, auch im Fragebogen und auf den Fehlerseiten. Die Hinweise auf der Startseite, auf «So funktioniert TaxBear» und im Fragebogen entfallen. Die Checkliste behält ihren, weil der Druck die Kopfzeile weglässt.
  - Jede Antwort trägt `X-Robots-Tag: noindex, nofollow`, auch Fehler (AK-1.4).
- Ein Steuerjahr ohne Fragekarten bietet `CatalogExport.OfferedYears` nie an (AK-1.3). Die E2E-Tests, die zwei Steuerjahre brauchen (Wahl des Steuerjahrs, Tastatur, Barrierefreiheit), spielen bis Task 001/1.11 im Browser einen zweiten Katalog ein: den Katalog 2026 als 2027, über `page.RouteAsync` für `/api/catalog` und `/api/catalog/2027`.

### Texte

| Stelle | heute | neu |
|---|---|---|
| Hinweis auf jeder Seite (`Pages.resx`, `DevMode`) | «Entwicklungsmodus: Diese Seite zeigt auch Entwürfe und nicht verifizierte Angaben.» | «Demo: Die Angaben sind noch nicht geprüft und können Fehler enthalten.» |
| Vermerk auf Karten (`Texts.resx`, `NoteUnverified`) | «Nicht verifiziert» | «Nicht geprüft» |
| Hinweis in der Checkliste (`Texts.resx`, `ChecklistDevMode`, neu `ChecklistDemo`) | «Entwicklungsmodus: Diese Checkliste enthält Entwürfe und nicht verifizierte Angaben.» | «Demo: Diese Checkliste beruht auf Angaben, die noch nicht geprüft sind.» |
| Hinweis im Fragebogen (`Texts.resx`, `DevMode`) | «Entwicklungsmodus: Dieser Fragebogen nutzt Entwürfe und nicht verifizierte Angaben.» | entfällt; es gilt der Hinweis in der Kopfzeile |
| Steuerjahr im Fragebogen und auf der Startseite | «Steuerjahr 2026 (Steuererklärung 2027) – Entwurf», «Entwurf, …» | unverändert |

### Zugang

- Die Demo ist öffentlich, ohne Passwort (Entscheidungsprotokoll). Vor Fehlern schützen der Hinweis auf jeder Seite, der Vermerk auf jeder Karte und in der Checkliste und `noindex`.

### Server und CI

- `.env` auf dem Server: `TAXBEAR_SHOW_UNVERIFIED=true`; danach wie im README, «Updates». Befehle auf dem Server nur mit Sandros Freigabe (Task 1.2).
- CI, «Produktions-Stack prüfen»: Bisher prüft der Schritt, dass trotz `TAXBEAR_SHOW_UNVERIFIED=true` keine Entwürfe erscheinen. Neu läuft der Produktions-Stack wie auf dem Server als Demo:
  - die Startseite mit dem Hinweis und der Index mit dem Entwurf 2026;
  - `X-Robots-Tag` auf Seiten, API und Fehlern.
  - Dass ohne Demo-Modus nur Veröffentlichtes erscheint, prüfen weiterhin die Integrationstests.
- Die E2E-Tests laufen wie bisher mit `TAXBEAR_SHOW_UNVERIFIED=true`, also im Demo-Modus, auch der Datenschutztest.
- Ende der Demo: Mit der Veröffentlichung (Task 001/7.1b) setzt Sandro `TAXBEAR_SHOW_UNVERIFIED=false`. Ob `docker-compose.prod.yml` danach wieder fest `false` setzt, entscheidet er dann.

## 3. Design-System

Vorlage ist der freigegebene Entwurf `specs/002-redesign-demo/entwurf/index.html` (Task 2.1, AK-3.1). Er legt Werte, Layout, Komponenten und Texte der Bedienung fest; dieser Abschnitt beschreibt, wie die App sie umsetzt.

- Variablen in `app.css` (Design-Tokens), gruppiert nach:
  - Farben, nach ihrer Aufgabe benannt: Hintergrund, Flächen, Text, gedämpfter Text, Rahmen, Linien, Hauptfarbe, Fokus, Fehler, Hinweis, Demo und der Status der Gruppen. Jede Farbe steht einmal, hell und dunkel mit `light-dark()`. `color-scheme` auf `:root` legt fest, welche Hälfte gilt:
    - `light dark` folgt dem Gerät (ohne Attribut, also «System»);
    - `data-theme="light"` bzw. `"dark"` auf `<html>` legt sie fest;
    - im Druck gilt immer `light`.

    So entfällt die Media Query `prefers-color-scheme` aus Task 001/5.4. `light-dark()` gehört seit 2024 zur Baseline der Browser.
  - Schrift: Systemschrift, Grössen mit `clamp()`, die mit der Breite wachsen, Zeilenhöhen und Gewichte.
  - Abstände in einer Stufenfolge, Radien, Schatten (dunkel eher hellere Flächen als Schatten), Dauer und Kurven von Übergängen.
- Umbruchpunkte in `rem`, damit sie mit dem Zoom mitgehen: bis 40rem Smartphone, ab 40rem Tablet, ab 64rem Desktop. Gemessen wird auf 390, 768 und 1280 px. Die Inhaltsbreite wächst bis rund 72rem; Lesetext bleibt bei höchstens 65 bis 75 Zeichen.
- `PaletteTests` liest die Farbpaare aus `app.css` und prüft beide Hälften (AK-2.6).
- Symbole: wenige eigene SVG-Symbole (z. B. Info, Warnung, Häkchen, Pfeil, Drucker, Sonne, Mond, Bildschirm) mit `currentColor`, dekorativ mit `aria-hidden="true"`.
- Beary: Ein SVG in `<img>` folgt nur der Einstellung des Geräts, nicht dem Umschalter. Beary steht deshalb auf einer eigenen runden Fläche, die in beiden Darstellungen trägt (Entwurf, Variante A); die Dateien `beary.svg` und `beary-head.svg` bleiben.
- Bewegung: Übergänge bis 200 ms für Aufklappen, Hover und Fokus; mit `prefers-reduced-motion: reduce` keine.
- Ladeanzeige des Fragebogens (AK-3.6): Das Prerendering zeigt statt des Textes ein Skelett der Fragekarte aus reinem CSS. Der Text bleibt für Screenreader erhalten (`role="status"`).
- Komponenten (Plan 001, Abschnitt 7):
  - Kopfzeile mit Beary, Name, Umschalter und Demo-Hinweis; Fussleiste; Startseite;
  - Hinweisboxen (Info, Warnung, Demo, Fehler); Knöpfe; Eingaben (Auswahl, Kästchen, Beträge in CHF);
  - Fragekarte mit Fortschritt, Hilfe als Symbol mit Blase und Fehlern; Themenwahl; «Deine Daten»;
  - Auswertung mit Übersicht der Gruppen, Ergebnis- und Tippkarten zum Auf- und Zuklappen, zugeklappt mit Kurzfassung, Kanton und Bund, Vermerken, Belegen, Orten und Quellen; Meldeformular;
  - Checkliste am Bildschirm und im Druck.
- Übersicht der Gruppen (AK-3.3): Knöpfe statt Links mit `#`, weil Blazor Links abfängt und sonst die Adresse ändert. Der Knopf scrollt zur Gruppe und setzt den Fokus auf ihren Titel.
- Hilfe «Warum fragen wir das?» (Task 2.5): ein Knopf mit dem Symbol Info am Ende der Frage, mit `aria-expanded` und `aria-controls`, statt `<details>`. Mit der Maus erscheint der Text nach kurzer Verzögerung in einer Blase über dem Inhalt darunter, auch die Blase selbst lässt sich mit der Maus erreichen. Ein Klick oder Tipp hält sie offen; ein zweiter Klick, ein Tipp auf die Blase, ein Klick daneben oder Escape schliesst sie (WCAG 1.4.13). Offen ist immer nur eine. Bei Fragen mit Optionen zeigt `aria-labelledby` des `fieldset` nur auf den Text der Frage, damit der Knopf nicht zum Namen der Gruppe gehört.
- Ergebniskarten (Task 2.6): Muster «Accordion» der WAI-ARIA Authoring Practices, der Titel als Knopf in der Überschrift mit `aria-expanded` und `aria-controls`. Beim Öffnen der Auswertung sind alle Karten zugeklappt. Zugeklappt zeigt eine Karte Titel, Vermerke und je Steuerhoheit eine Kurzfassung aus Status und Betrag, die aus den Zellen der Karte kommt; Tipps haben keine Kurzfassung. Ein Klick irgendwo auf die zugeklappte Karte öffnet sie, ausser beim Markieren von Text, ohne Fläche über dem Inhalt.

## 4. Umschalter für die Darstellung

- Markup im `MainLayout` (Static SSR, also auch auf Inhaltsseiten ohne WebAssembly), oben rechts in der Kopfzeile:
  - ab Tablet (40rem) eine Gruppe von drei Radioknöpfen «System», «Hell» und «Dunkel», je mit Symbol, und der Beschriftung «Darstellung»;
  - auf dem Smartphone stattdessen ein runder Knopf mit dem Symbol der aktuellen Wahl. Jeder Klick schaltet weiter: «System», «Hell», «Dunkel», wieder «System». Sein Name nennt die Wahl, z. B. «Darstellung: Hell», und der Fokus bleibt auf ihm. Ob Screenreader den neuen Namen nach dem Klick vorlesen, prüft Task 2.3; sonst meldet eine Live-Region die Wahl.

  Der Server rendert beide mit `hidden`; das Skript zeigt sie und setzt die aktuelle Wahl (AK-2.5).
- Skript `wwwroot/theme.js`, im `<head>` vor dem CSS und blockierend geladen, damit die Darstellung vor dem ersten Zeichnen feststeht (AK-2.4). Es:
  - liest `localStorage["taxbear.darstellung"]` (`hell` oder `dunkel`) und setzt `data-theme` auf `<html>`; ohne Eintrag oder ohne Zugriff auf den Speicher setzt es kein Attribut, also gilt «System»;
  - verbindet die Radioknöpfe und den Knopf: «Hell» und «Dunkel» schreiben den Eintrag, «System» entfernt ihn;
  - übernimmt Änderungen aus anderen Tabs über das Ereignis `storage`.
- Enhanced Navigation: Blazor gleicht beim Seitenwechsel das Dokument ab. Ob `data-theme` auf `<html>` dabei bleibt, prüft der Task gegen die aktuelle Doku und mit E2E-Tests. Bleibt es nicht, setzt das Skript es nach dem Ereignis `enhancedload` neu, ebenso die Wahl im neu gerenderten Umschalter.
- CSP: Das Skript kommt vom eigenen Origin und braucht keine Ausnahme. Einziges Inline-Skript bleibt die Import-Map mit Nonce (Plan 001, Abschnitt 6).
- Kein Cookie und kein Request (AK-2.2, AK-2.3). «Daten löschen» lässt den Eintrag stehen.
- Datenschutzerklärung (AK-2.7), neuer Absatz: «Darstellung: Wählst du «Hell» oder «Dunkel», speichert dein Browser diese Wahl im localStorage unter «taxbear.darstellung», damit TaxBear beim nächsten Besuch gleich so erscheint. Die Wahl verlässt deinen Browser nicht. Mit «System» entfernst du den Eintrag wieder.»

## 5. Tests und Prüfung

- Bestehende Tests bleiben grün. Geändert wird nur, was am Markup hängt (Selektoren, Klassen), nicht das geprüfte Verhalten.
- `PaletteTests` für hell und dunkel (Abschnitt 3).
- `DraftTests` prüft den Entwurf: Kontraste aller Farbpaare hell und dunkel, jede Farbe als Variable mit `light-dark()`, nur eigene Inhalte, gültige Verweise und eindeutige IDs (Task 2.1).
- bUnit: Kopfzeile mit Umschalter und Demo-Hinweis, Übersicht der Gruppen, Ladeanzeige, Hilfe als Symbol, Ergebniskarten zum Auf- und Zuklappen mit Kurzfassung.
- Integrationstests (`WebApplicationFactory`): Demo-Modus, `X-Robots-Tag`, Steuerjahre ohne Fragekarten.
- E2E-Tests der Darstellung (`ThemeTests`): Ab Task 2.2 prüfen sie, dass die Farben dem Gerät und `data-theme` folgen, der Druck hell bleibt und «Bewegung reduzieren» die Übergänge abschaltet. Task 2.3 ergänzt die Wahl, auf dem Smartphone mit dem Knopf, Reload, Seitenwechsel, Fragebogen, neuer Tab, anderer Tab, Druck hell mit gewählter Darstellung und kein Aufblitzen (das Attribut steht, bevor `DOMContentLoaded` feuert).
- E2E-Tests der Bedienung: die Hilfe mit Maus, Klick, Tastatur und Escape (Task 2.5), die Ergebniskarten mit Klick und Tastatur (Task 2.6).
- E2E-Tests der Barrierefreiheit: alle Seiten und Zustände auf 390, 768 und 1280 px, je hell und dunkel; bis Task 2.1 waren es 390 px hell, 390 px dunkel und 1280 px hell (Plan 001, Abschnitt 7). Ab Task 2.2 prüfen sie in jedem Zustand auch, dass nichts waagrecht scrollt: auf 320 px (WCAG 1.4.10) und auf 390, 768 und 1280 px mit Schrift auf 200 % (WCAG 1.4.4; AK-3.4).
- Bildschirmfotos (spec.md, Abschnitt 5, «Prüfbarkeit»): Die E2E-Tests legen Bilder aller Seiten und Zustände in `TestResults/e2e/bilder/` ab, je Zustand ein Ordner mit einem Bild je Ansicht. Die CI lädt sie wie den Ladezeitbericht mit `actions/upload-artifact` hoch, als Artefakt «bilder».
- Ladezeit: lokal im Wechsel mit dem Stand vor Task 2.2, A B A B, je 5 Durchläufe, wie in Plan 001, Abschnitt 1; Lighthouse der Startseite von Hand. Die Ergebnisse stehen dort unter «Ladezeit».
- Von Hand in jedem Task: 390, 768 und 1280 px, hell und dunkel, nur mit Tastatur (CLAUDE.md, «Definition of Done»).

## 6. Reihenfolge

1. Demo (Tasks 1.1 und 1.2), weil Sandro TaxBear jetzt ausprobieren will; sie braucht kein Redesign.
2. Entwurf (Task 2.1) vor jedem Code des Redesigns; Sandro gibt ihn frei.
3. Grundlagen und Umschalter (Tasks 2.2 und 2.3), dann die Bereiche (Tasks 2.4 bis 2.7), zuletzt die Gesamtprüfung (Task 3.1) und der Server (Task 3.2).
4. Erscheint die Wegleitung 2026 als PDF, hat Task 001/7.1 Vorrang (spec.md, Abschnitt 3).

## 7. Risiken

| Risiko | Massnahme |
|---|---|
| Die öffentliche Demo wirkt wie geprüft, jemand verlässt sich darauf | Hinweis auf jeder Seite, Vermerk auf jeder Karte und in der Checkliste, `noindex`; Ende der Demo mit der Veröffentlichung (Task 001/7.1b) |
| Blazor entfernt `data-theme` beim Seitenwechsel | E2E-Test; das Skript setzt es nach `enhancedload` neu (Abschnitt 4) |
| Die Darstellung blitzt beim Laden auf | blockierendes Skript im `<head>` vor dem CSS; E2E-Test |
| Mehr CSS verlängert die Ladezeit | Variablen statt Wiederholungen, keine Bibliotheken; Messung A B A B |
| Ein grosser Umbau bricht Verhalten | ein Bereich pro Task, bestehende E2E-, bUnit- und axe-Tests, Bildschirmfotos als Artefakt |
| Beary ist dunkel schlecht sichtbar | eigene runde Fläche (Abschnitt 3), im Entwurf in beiden Darstellungen geprüft |
| Wer die Karten zugeklappt lässt, übersieht Bedingungen und offene Punkte | Status und Beträge in der Kurzfassung, «Bitte prüfen» als eigene Gruppe; der Usability-Test (Task 001/6.4b) zeigt, ob die Karten aufgeklappt werden |

## 8. Entscheidungsprotokoll

| Datum | Entscheidung | Grund |
|---|---|---|
| 2026-12-17 | Spec 001 ruht, bis die Wegleitung 2026 als PDF erscheint; bis dahin Spec 002 mit Redesign, umschaltbarem Dark Mode und Demo. Erscheint das PDF, hat Task 001/7.1 Vorrang | Die offenen Tasks von Spec 001 warten auf das PDF oder auf Sandros Verifizierung danach. Entscheid Sandro |
| 2026-12-17 | Der Server ist bis zur Veröffentlichung des Katalogs 2026 eine Demo, keine Produktion. Er zeigt Entwürfe und nicht verifizierte Angaben, gekennzeichnet; Abweichung von Spec 001, AK-1.2 und AK-6.2, nur im Demo-Modus (spec.md, Abschnitt 3) | So lässt sich TaxBear mit den Quellen von heute durchlaufen. Entscheid Sandro |
| 2026-12-17 | Nummer 002 für diese Spec. Die spätere Spec für Unternehmen bekommt ihre Nummer, wenn sie entsteht; Spec 001 und CLAUDE.md nennen sie nicht mehr «Spec 002». Ältere Einträge im Entscheidungsprotokoll von Spec 001 meinen mit «Spec 002» die Spec für Unternehmen | Die Nummern folgen der Reihenfolge, in der die Specs entstehen. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Schreibweise und Branches: «Task 001/7.1» für Tasks einer anderen Spec; Branches `task/<spec>-<nr>-<kurzname>`, z. B. `task/002-1.1-demo`; `/next-task` nimmt den ersten offenen Task der aktiven Spec (CLAUDE.md, «Arbeitsweise») | Beide Specs haben Tasks mit denselben Nummern. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Demo-Modus mit der bestehenden Einstellung `TAXBEAR_SHOW_UNVERIFIED=true` statt einer neuen; `docker-compose.prod.yml` setzt sie nicht mehr fest auf `false`. Die Texte heissen «Demo» statt «Entwicklungsmodus», auch lokal, und der Hinweis steht im Layout auf jeder Seite (Abschnitt 2) | Die Einstellung tut schon, was die Demo braucht; eine zweite brächte Kombinationen ohne Nutzen. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Die Demo ist öffentlich, ohne Passwort. Nicht geprüfte Angaben erkennt man am Hinweis auf jeder Seite und am Vermerk auf jeder Karte und in der Checkliste (spec.md, AK-1.2) | Wer TaxBear ausprobieren will, soll es ohne Hürde können. Claude hatte ein Passwort vorgeschlagen, damit nicht geprüfte Angaben zum Steuerrecht nicht öffentlich sind. Entscheid Sandro |
| 2026-12-17 | `X-Robots-Tag: noindex, nofollow` auf jeder Antwort im Demo-Modus (spec.md, AK-1.4) | Die Demo ist öffentlich; Suchmaschinen sollen nicht geprüfte Angaben zum Steuerrecht nicht in ihre Ergebnisse aufnehmen. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Ein Steuerjahr ohne Fragekarten bietet TaxBear nie an, auch nicht im Demo-Modus; die E2E-Tests für zwei Steuerjahre spielen bis Task 001/1.11 einen zweiten Katalog im Browser ein (Abschnitt 2) | Der Entwurf 2027 ist leer; wer ihn wählte, käme ohne eine Frage zu einer leeren Auswertung. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Darstellung mit drei Optionen «System», «Hell» und «Dunkel», gespeichert im localStorage unter «taxbear.darstellung», ohne Cookie; «Daten löschen» lässt die Wahl stehen; Skript `theme.js` blockierend im `<head>`; Farben mit `light-dark()` (Abschnitte 3 und 4) | Mit nur zwei Optionen käme man nicht mehr zur Einstellung des Geräts zurück. Ein Cookie wäre nicht technisch notwendig (Spec 001, AK-7.2), und die Wahl ist keine Antwort aus dem Fragebogen. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Eigenes CSS ohne Framework und ohne Komponentenbibliothek, Systemschrift, eigene SVG-Symbole (Abschnitt 1) | Ladezeit und eigenständiges Erscheinungsbild; keine Dateien von Dritten (CLAUDE.md, «Datenschutz»). Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Neu in der Auswertung: Übersicht der Gruppen mit Anzahl Einträgen und Sprung zur Gruppe (spec.md, AK-3.3) | Die Auswertung kann über 30 Karten lang sein; die Übersicht zeigt zuerst, was die Person erwartet. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | axe auf 390, 768 und 1280 px, je hell und dunkel, und Bildschirmfotos aller Seiten und Zustände als Artefakt der CI (Abschnitt 5) | Ein Redesign ändert jede Seite; Sandro soll jede Änderung ohne lokalen Stack sehen. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Reihenfolge: zuerst die Demo, dann der Entwurf, danach das Redesign Bereich für Bereich (Abschnitt 6) | Die Demo braucht kein Redesign und lässt TaxBear sofort ausprobieren; der Entwurf legt das Aussehen fest, bevor Code entsteht. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Der Usability-Test (Task 001/6.4b) folgt nach dem Redesign | Er soll das Design messen, das bleibt. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | `X-Robots-Tag` setzt web. Die Antworten, die Caddy selbst gibt, tragen ihn nicht: die Umleitung von HTTP auf HTTPS und der 502, wenn web nicht läuft. Präzisierung von AK-1.4 (Task 1.1) | Caddy kennt den Demo-Modus nicht, und Suchmaschinen nehmen weder Umleitungen noch Serverfehler auf. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | `.env.example` behält `TAXBEAR_SHOW_UNVERIFIED=false`; auf dem Server schaltet Sandro die Demo in Task 1.2 ein | Eine neue Installation soll nicht aus Versehen nicht geprüfte Angaben zeigen. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Der Demo-Hinweis steht in der Kopfzeile (`<header>`) als zweite Zeile unter dem Namen, nicht ausserhalb unter ihr (Abschnitt 2; Task 1.1) | So gehört er zum Landmark der Kopfzeile, und der Druck lässt ihn mit ihr weg; Abschnitt 3 zählt ihn ohnehin zur Kopfzeile. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Die Zeile `TAXBEAR_SHOW_UNVERIFIED=true` in `/opt/taxbear/.env` setzt Claude mit einem `sed`, nicht Sandro von Hand. Die Ausgabe zeigt nur, dass die Zeile genau einmal vorkommt, nichts sonst aus `.env` (Abweichung von Task 1.2) | Ein Schritt weniger für Sandro; Befehle auf dem Server weiterhin nur mit seiner Freigabe. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Gegen den Server laufen nur E2E-Tests, die die Nutzungszahlen und Meldungen im Browser abfangen; der Datenschutztest läuft dort nicht (Task 1.2) | Er schickt echte Nachrichten für die Nutzungszahlen und würde die Zahlen des Servers erhöhen. Im Demo-Modus läuft er in der CI und lokal. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Ergebnis von Task 1.2: taxbear.duckdns.org läuft seit dem 17. Dezember 2026 als Demo, auf dem Stand von `main` 27d1d1b. Von aussen geprüft: HTTPS mit HSTS und CSP, ohne `Server` und `Via`; auf allen Seiten, auch auf «nicht gefunden» (404), der Hinweis und `X-Robots-Tag: noindex, nofollow`, ebenso auf der Katalog-API; sie liefert nur den Entwurf 2026. 21 E2E-Tests gegen den Server grün (Referenzfall und Personas 1 bis 4, Auswertung und Checkliste, Demo-Modus, Tastatur, axe), dazu ein Durchlauf als Smartphone (390 px, Touch) und als Desktop (1280 px) bis zur Checkliste, mit «Nicht geprüft» auf jeder Karte und «[Wert fehlt]» in den Details | AK-1.1 bis AK-1.4 und AK-1.6 gelten auf dem Server. Beim Update erstellte Compose web und db neu, weil beide `.env` lesen; Caddy und backup liefen weiter |
| 2026-12-17 | Die Bildschirmfotos der Bestandsaufnahme (Task 2.1) kommen nicht ins Repo. Sandro bekommt eine Auswahl, die Befunde stehen im Entwurf; für die Vergleiche vorher und nachher fotografieren die späteren Tasks den Stand vor Task 2.2 neu | Rund 130 Bilder mit vielen MB gehören nicht in ein öffentliches Repo, das auch der Server klont. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Schrift: Systemschrift wie heute, mit feinerer Abstufung der Grössen und Ziffern gleicher Breite für Beträge; keine Webschrift (Abschnitt 1) | Spec 002 schliesst Schriften von Dritten aus (Abschnitt 6), und eine Webschrift kostet Ladezeit. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Der Entwurf ist eine einzige Datei `specs/002-redesign-demo/entwurf/index.html`; CSS, Symbole und Beary stehen darin selbst (Task 2.1) | Sandro kann sie mit Doppelklick öffnen, und Claude kann sie ihm schicken. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Beary steht in beiden Darstellungen auf einer eigenen runden Fläche, statt im SVG Farben je Darstellung zu bekommen; der Entwurf zeigt beides zum Vergleich (Abschnitt 3) | Bearys Farben bleiben, wie sie sind, und das Bild bleibt eine Datei. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Petrol bleibt die Hauptfarbe, verfeinert für hell und dunkel (Task 2.1) | Sie unterscheidet TaxBear von der Steuerverwaltung und von TaxMe, und die Farbwelt aus Task 001/5.4 bleibt erkennbar. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Entwurf freigegeben (Task 2.1, AK-3.1): `entwurf/index.html` ist die Vorlage für die Tasks 2.2 bis 2.7 (Abschnitt 3). Er legt fest: Farben, Schrift, Abstände, Formen, Schatten und Bewegung; die eigenen Symbole; Beary auf runder Fläche; das Layout je Breite, ab 64rem mit zweiter Spalte (im Fragebogen links Titel, Steuerjahr, Fortschritt und «Deine Daten», rechts die Karte; in der Auswertung links «Checkliste zum Drucken» und die Übersicht der Gruppen, die beim Scrollen stehen bleibt, rechts die Gruppen); den Umschalter oben rechts; den Demo-Hinweis als Band über die ganze Breite in der Kopfzeile; Antworten als Kacheln, die man als Ganzes anklickt; Kanton und Bund in eigenen Feldern mit Status; keine Silbentrennung; die Texte der Bedienung im Wortlaut (AK-3.7) | Sandro hat den Entwurf nach einer Runde Rückmeldungen freigegeben. Mit Silbentrennung trennte der Browser schon bei normaler Schrift, z. B. «Bun-dessteuer»; ohne sie bricht ein langes Wort nur um, wenn es allein nicht in die Zeile passt. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-17 | Rückmeldung zum Entwurf (Task 2.1): (1) Die Hilfe «Warum fragen wir das?» ist ein Symbol am Ende der Frage; ihr Text erscheint in einer Blase, mit der Maus beim Darüberfahren, sonst mit Klick oder Tipp. (2) Die Ergebniskarten sind kleiner und lassen sich auf- und zuklappen; Beschreibungen und Einzelheiten stehen in der aufgeklappten Karte. (3) Auf dem Smartphone schaltet ein Knopf oben rechts die Darstellung weiter, statt die drei Optionen zu zeigen; ändert Abschnitt 4 | Die Hilfetexte nahmen zu viel Platz, und die Karten waren zu gross. Hilfe und Einzelheiten der Karten klappten schon in Spec 001 auf (Plan 001, Abschnitt 7); neue Inhalte oder Funktionen kommen nicht dazu (spec.md, Abschnitt 6). Entscheid Sandro |
| 2026-12-17 | Einzelheiten zur Rückmeldung (Task 2.1; Abschnitte 3 und 4): (1) Die Blase liegt über dem Inhalt darunter und verschiebt ihn nicht; offen ist immer nur eine. Ein Klick oder Tipp hält sie offen; ein zweiter Klick, ein Tipp auf die Blase, ein Klick daneben oder Escape schliesst sie. (2) Beim Öffnen der Auswertung sind alle Karten zugeklappt. Zugeklappt zeigt eine Karte Titel, Vermerke wie «Nicht geprüft» und je Steuerhoheit eine Kurzfassung: «bis CHF …» bei einem Höchstbetrag, «CHF …» bei einem abziehbaren Betrag, ohne Betrag den Status in Worten; Tipps haben keine Kurzfassung. So bleiben Status und Beträge immer sichtbar (Plan 001, Eintrag vom 2026-12-14 zu den offenen Punkten auf der Ergebniskarte). Kurzbeschreibung, Berechnung, offene Punkte mit «Ändern», Bedingungen, Belege, Orte in der Steuererklärung und in TaxMe-Online, Ziffer der Veranlagungsverfügung, Quellen und «Fehler melden» stehen in der aufgeklappten Karte; die offenen Punkte stehen damit neu erst dort. (3) Ein Klick irgendwo auf die zugeklappte Karte öffnet sie, ausser beim Markieren von Text; Tastatur und Screenreader nutzen den Knopf im Titel. (4) Kein Knopf «Alle aufklappen». (5) Der Knopf auf dem Smartphone schaltet «System», «Hell», «Dunkel» und wieder «System»; sein Name nennt die Wahl, z. B. «Darstellung: Hell» | (1) Eine Blase, die den Inhalt verschiebt, liesse die Fragen schon beim Darüberfahren mit der Maus springen. (2) Auf dem Smartphone brauchen die 8 Karten des Beispiels zugeklappt zusammen etwa so viel Platz wie eine aufgeklappte. (4) spec.md, Abschnitt 6, erlaubt keine weiteren Funktionen. (5) AK-2.5 verlangt, dass der Umschalter die aktuelle Wahl nennt. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-18 | Übergang bis Task 2.7: Ein markierter Block «Übergang» in `app.css` gibt dem Markup von heute in `main` die Abstände des Browsers um Überschriften, Absätze und Listen zurück, hält es in einer Spalte von 46rem und Absätze und Listenpunkte höchstens 66 Zeichen breit (`--measure`). Die Tasks 2.4 bis 2.6 nehmen ihren Bereich aus dem Block, Task 2.7 löscht ihn. Bis dahin beginnt der Inhalt auf dem Desktop weiter rechts als der Name in der Kopfzeile (Task 2.2) | Die Grundlagen des Entwurfs setzen diese Abstände auf 0, weil seine Komponenten sie selbst regeln; das Markup von heute braucht sie noch. Ohne Spalte würden die Karten von heute auf dem Desktop bis 72rem breit. So sieht `main` nach jedem Task fertig aus, auch falls Task 001/7.1 dazwischenkommt. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-18 | `PaletteTests` hält die Variablen in `app.css` gleich wie im Entwurf, mit `vw` statt `cqi`, ebenso `data-theme` und «Bewegung reduzieren». Ändert sich eine Farbe, eine Grösse oder ein Abstand, ändert der Entwurf mit, nach einem Eintrag in diesem Protokoll (Task 2.2) | So weicht die App nicht unbemerkt vom freigegebenen Entwurf ab (AK-3.1). Vorschlag Claude, von Sandro bestätigt |
| 2026-12-18 | Bildschirmfotos (Abschnitt 5): Die Tests der Barrierefreiheit legen in jedem Zustand und jeder Ansicht ein Bild der ganzen Seite ab, rund 90 je Lauf (15 Zustände in 6 Ansichten). Die CI lädt sie als Artefakt «bilder» hoch und bewahrt sie 14 Tage auf wie den Ladezeitbericht (Task 2.2) | Die Tests besuchen ohnehin jeden Zustand in jeder Ansicht; so zeigen die Bilder genau, was axe geprüft hat. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-18 | Vorher und nachher im Pull Request (Abschnitt 1): `gh` lädt keine Bilder in einen Pull Request, und ins Repo kommen sie nicht. Der Pull Request verweist auf das Artefakt «bilder» seines Laufs; ab Task 2.3 vergleicht man es mit dem Artefakt des letzten Laufs auf `main`. Für Task 2.2 schickt Claude Sandro eine Auswahl vorher und nachher direkt (Präzisierung von Abschnitt 1) | Die CI legt die Bilder erst ab Task 2.2 ab; vom Stand davor gibt es sie nur lokal. Vorschlag Claude, von Sandro bestätigt |
