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
  - `docker-compose.prod.yml` setzt sie nicht mehr fest auf `false`; auf dem Server gilt der Wert aus `.env`, leer gilt wie bisher als `false`. Das ändert erst Task 1.2 zusammen mit dem Passwort, damit der Server nie Entwürfe ohne Passwort zeigen kann.
  - Die Texte nennen den Modus «Demo» statt «Entwicklungsmodus», auch lokal. Ein eigener Modus nur für die Entwicklung brächte eine zweite Einstellung und keinen Nutzen.
  - Der Hinweis aus AK-1.2 steht im Layout unter der Kopfzeile, also auf jeder Seite, auch im Fragebogen und auf den Fehlerseiten. Die Hinweise auf der Startseite, auf «So funktioniert TaxBear» und im Fragebogen entfallen. Die Checkliste behält ihren, weil der Druck die Kopfzeile weglässt.
  - Jede Antwort trägt `X-Robots-Tag: noindex, nofollow`, auch Fehler und die Aufforderung zur Anmeldung.
- Ein Steuerjahr ohne Fragekarten bietet `CatalogExport.OfferedYears` nie an (AK-1.3). Die E2E-Tests, die zwei Steuerjahre brauchen (Wahl des Steuerjahrs, Tastatur, Barrierefreiheit), spielen bis Task 001/1.11 im Browser einen zweiten Katalog ein: den Katalog 2026 als 2027, über `page.RouteAsync` für `/api/catalog` und `/api/catalog/2027`.

### Texte

| Stelle | heute | neu |
|---|---|---|
| Hinweis auf jeder Seite (`Pages.resx`, `DevMode`) | «Entwicklungsmodus: Diese Seite zeigt auch Entwürfe und nicht verifizierte Angaben.» | «Demo: Die Angaben sind noch nicht geprüft und können Fehler enthalten.» |
| Vermerk auf Karten (`Texts.resx`, `NoteUnverified`) | «Nicht verifiziert» | «Nicht geprüft» |
| Hinweis in der Checkliste (`Texts.resx`, `DevMode`) | «Entwicklungsmodus: Dieser Fragebogen nutzt Entwürfe und nicht verifizierte Angaben.» | «Demo: Diese Checkliste beruht auf Angaben, die noch nicht geprüft sind.» |
| Steuerjahr im Fragebogen und auf der Startseite | «Steuerjahr 2026 (Steuererklärung 2027) – Entwurf», «Entwurf, …» | unverändert |

### Zugang mit Passwort

- `TAXBEAR_DEMO_PASSWORD` in `.env`. Ist es gesetzt, verlangt die App für jede Antwort eine Anmeldung nach HTTP Basic (RFC 7617) mit dem Benutzernamen `demo` und diesem Passwort. Ohne gültige Anmeldung antwortet sie mit `401`, `WWW-Authenticate: Basic realm="TaxBear Demo", charset="UTF-8"` und den üblichen Security-Headern.
- Die Anmeldung prüft die App, nicht Caddy: Wie Security-Header und Rate-Limiting (Plan 001, Abschnitt 6) lässt sie sich so mit Integrationstests prüfen und lokal ausprobieren.
- Ausnahmen:
  - `/health`, für den Healthcheck im Container.
  - `POST /api/stats/event`: Der Browser schickt die Nachrichten für die Nutzungszahlen ohne Anmeldedaten und ohne Cookie (`BrowserRequestCredentials.Omit` in `StatsClient`; Plan 001, Abschnitt 6).
  - Die Runtime von WebAssembly lädt ihre Dateien mit `credentials: "include"` bzw. `"same-origin"` (`dotnet.js`), also mit Anmeldung. Der Task prüft das mit E2E-Tests für alle Requests des Browsers; wo die Anmeldung fehlt, nimmt er den Pfad aus oder passt den Request an, ohne Cookies mitzuschicken.
- Vergleich in konstanter Zeit (SHA-256 beider Werte, `CryptographicOperations.FixedTimeEquals`). Weder das Passwort noch der Header `Authorization` kommen ins Log.
- Fehlversuche je IP-Adresse begrenzt, z. B. 10 pro Minute, mit `429` wie das übrige Rate-Limiting; die Werte stehen in `RateLimitSettings`.
- Hinter Caddy (`TAXBEAR_TRUSTED_PROXY` gesetzt, also mit `docker-compose.prod.yml`) startet web mit `TAXBEAR_SHOW_UNVERIFIED=true` nur, wenn `TAXBEAR_DEMO_PASSWORD` mindestens 16 Zeichen hat (AK-1.6). Lokal bleibt das Passwort freiwillig.
- Das Passwort erzeugt Sandro zufällig, z. B. mit `openssl rand -base64 24`, und gibt es Testpersonen persönlich weiter. Die Datenschutzerklärung ändert sich dafür nicht: Der Browser schickt das Passwort mit, TaxBear speichert es nicht.

### Server und CI

- `.env` auf dem Server: `TAXBEAR_SHOW_UNVERIFIED=true` und `TAXBEAR_DEMO_PASSWORD=…`; danach wie im README, «Updates». Befehle auf dem Server nur mit Sandros Freigabe (Task 1.3).
- CI, «Produktions-Stack prüfen»: Bisher prüft der Schritt, dass trotz `TAXBEAR_SHOW_UNVERIFIED=true` keine Entwürfe erscheinen. Neu läuft der Produktions-Stack wie auf dem Server als Demo mit Passwort:
  - ohne Anmeldung `401` mit Security-Headern und `X-Robots-Tag`, `/health` ohne Anmeldung erreichbar;
  - mit Anmeldung die Startseite mit dem Hinweis und der Index mit dem Entwurf 2026;
  - ohne Passwort startet web nicht.
  - Dass ohne Demo-Modus nur Veröffentlichtes erscheint, prüfen weiterhin die Integrationstests.
- E2E-Tests mit Passwort über `HttpCredentials` des Browser-Kontexts. Der Datenschutztest läuft im Demo-Modus mit Passwort.
- Ende der Demo: Mit der Veröffentlichung (Task 001/7.1b) setzt Sandro `TAXBEAR_SHOW_UNVERIFIED=false` und entfernt das Passwort. Ob `docker-compose.prod.yml` danach wieder fest `false` setzt, entscheidet er dann.

## 3. Design-System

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
- Beary: Ein SVG in `<img>` folgt nur der Einstellung des Geräts, nicht dem Umschalter. Beary kommt deshalb als Inline-SVG mit Farben aus den Variablen oder auf eine eigene Fläche, die in beiden Darstellungen trägt. Der Entwurf entscheidet.
- Bewegung: Übergänge bis 200 ms für Aufklappen, Hover und Fokus; mit `prefers-reduced-motion: reduce` keine.
- Ladeanzeige des Fragebogens (AK-3.6): Das Prerendering zeigt statt des Textes ein Skelett der Fragekarte aus reinem CSS. Der Text bleibt für Screenreader erhalten (`role="status"`).
- Komponenten (Plan 001, Abschnitt 7):
  - Kopfzeile mit Beary, Name, Umschalter und Demo-Hinweis; Fussleiste; Startseite;
  - Hinweisboxen (Info, Warnung, Demo, Fehler); Knöpfe; Eingaben (Auswahl, Kästchen, Beträge in CHF);
  - Fragekarte mit Fortschritt, Hilfe und Fehlern; Themenwahl; «Deine Daten»;
  - Auswertung mit Übersicht der Gruppen, Ergebnis- und Tippkarten, Kanton und Bund, Vermerken, Belegen, Orten und Quellen; Meldeformular;
  - Checkliste am Bildschirm und im Druck.
- Übersicht der Gruppen (AK-3.3): Knöpfe statt Links mit `#`, weil Blazor Links abfängt und sonst die Adresse ändert. Der Knopf scrollt zur Gruppe und setzt den Fokus auf ihren Titel.

## 4. Umschalter für die Darstellung

- Markup im `MainLayout` (Static SSR, also auch auf Inhaltsseiten ohne WebAssembly): eine Gruppe von drei Radioknöpfen «System», «Hell» und «Dunkel» mit der Beschriftung «Darstellung», auf schmalen Bildschirmen als Symbole mit zugänglichem Namen. Der Server rendert sie mit `hidden`; das Skript zeigt sie und setzt die aktuelle Wahl (AK-2.5).
- Skript `wwwroot/theme.js`, im `<head>` vor dem CSS und blockierend geladen, damit die Darstellung vor dem ersten Zeichnen feststeht (AK-2.4). Es:
  - liest `localStorage["taxbear.darstellung"]` (`hell` oder `dunkel`) und setzt `data-theme` auf `<html>`; ohne Eintrag oder ohne Zugriff auf den Speicher setzt es kein Attribut, also gilt «System»;
  - verbindet die Radioknöpfe: «Hell» und «Dunkel» schreiben den Eintrag, «System» entfernt ihn;
  - übernimmt Änderungen aus anderen Tabs über das Ereignis `storage`.
- Enhanced Navigation: Blazor gleicht beim Seitenwechsel das Dokument ab. Ob `data-theme` auf `<html>` dabei bleibt, prüft der Task gegen die aktuelle Doku und mit E2E-Tests. Bleibt es nicht, setzt das Skript es nach dem Ereignis `enhancedload` neu, ebenso die Wahl im neu gerenderten Umschalter.
- CSP: Das Skript kommt vom eigenen Origin und braucht keine Ausnahme. Einziges Inline-Skript bleibt die Import-Map mit Nonce (Plan 001, Abschnitt 6).
- Kein Cookie und kein Request (AK-2.2, AK-2.3). «Daten löschen» lässt den Eintrag stehen.
- Datenschutzerklärung (AK-2.7), neuer Absatz: «Darstellung: Wählst du «Hell» oder «Dunkel», speichert dein Browser diese Wahl im localStorage unter «taxbear.darstellung», damit TaxBear beim nächsten Besuch gleich so erscheint. Die Wahl verlässt deinen Browser nicht. Mit «System» entfernst du den Eintrag wieder.»

## 5. Tests und Prüfung

- Bestehende Tests bleiben grün. Geändert wird nur, was am Markup hängt (Selektoren, Klassen), nicht das geprüfte Verhalten.
- `PaletteTests` für hell und dunkel (Abschnitt 3).
- bUnit: Kopfzeile mit Umschalter und Demo-Hinweis, Übersicht der Gruppen, Ladeanzeige.
- Integrationstests (`WebApplicationFactory`): Demo-Modus, Passwort mit Ausnahmen und Fehlversuchen, `X-Robots-Tag`, Startprüfung hinter Caddy, Steuerjahre ohne Fragekarten.
- E2E-Tests der Darstellung (`ThemeTests`): Wahl, Reload, Seitenwechsel, Fragebogen, neuer Tab, anderer Tab, Druck hell, kein Aufblitzen (das Attribut steht, bevor `DOMContentLoaded` feuert).
- E2E-Tests der Barrierefreiheit: alle Seiten und Zustände auf 390, 768 und 1280 px, je hell und dunkel. Heute prüfen sie 390 px hell, 390 px dunkel und 1280 px hell (Plan 001, Abschnitt 7).
- Bildschirmfotos (spec.md, Abschnitt 5, «Prüfbarkeit»): Die E2E-Tests legen Bilder aller Seiten und Zustände in `TestResults/e2e/bilder/` ab. Die CI lädt sie wie den Ladezeitbericht mit `actions/upload-artifact` hoch.
- Ladezeit: lokal im Wechsel mit dem Stand vor Task 2.2, A B A B, je 5 Durchläufe, wie in Plan 001, Abschnitt 1; Lighthouse der Startseite von Hand.
- Von Hand in jedem Task: 390, 768 und 1280 px, hell und dunkel, nur mit Tastatur (CLAUDE.md, «Definition of Done»).

## 6. Reihenfolge

1. Demo (Tasks 1.1 bis 1.3), weil Sandro TaxBear jetzt ausprobieren will; sie braucht kein Redesign.
2. Entwurf (Task 2.1) vor jedem Code des Redesigns; Sandro gibt ihn frei.
3. Grundlagen und Umschalter (Tasks 2.2 und 2.3), dann die Bereiche (Tasks 2.4 bis 2.7), zuletzt die Gesamtprüfung (Task 3.1) und der Server (Task 3.2).
4. Erscheint die Wegleitung 2026 als PDF, hat Task 001/7.1 Vorrang (spec.md, Abschnitt 3).

## 7. Risiken

| Risiko | Massnahme |
|---|---|
| Die Demo wirkt wie geprüft, jemand verlässt sich darauf | Passwort, Hinweis auf jeder Seite, Vermerk auf jeder Karte und in der Checkliste, `noindex` |
| Blazor entfernt `data-theme` beim Seitenwechsel | E2E-Test; das Skript setzt es nach `enhancedload` neu (Abschnitt 4) |
| Die Darstellung blitzt beim Laden auf | blockierendes Skript im `<head>` vor dem CSS; E2E-Test |
| Ein Request des Browsers kommt ohne Anmeldung | E2E-Test mit Passwort; Pfad ausnehmen oder Request anpassen (Abschnitt 2) |
| Mehr CSS verlängert die Ladezeit | Variablen statt Wiederholungen, keine Bibliotheken; Messung A B A B |
| Ein grosser Umbau bricht Verhalten | ein Bereich pro Task, bestehende E2E-, bUnit- und axe-Tests, Bildschirmfotos als Artefakt |
| Beary ist dunkel schlecht sichtbar | Inline-SVG oder eigene Fläche (Abschnitt 3), im Entwurf in beiden Darstellungen gezeigt |

## 8. Entscheidungsprotokoll

| Datum | Entscheidung | Grund |
|---|---|---|
| 2026-12-17 | Spec 001 ruht, bis die Wegleitung 2026 als PDF erscheint; bis dahin Spec 002 mit Redesign, umschaltbarem Dark Mode und Demo. Erscheint das PDF, hat Task 001/7.1 Vorrang | Die offenen Tasks von Spec 001 warten auf das PDF oder auf Sandros Verifizierung danach. Entscheid Sandro |
| 2026-12-17 | Der Server ist bis zur Veröffentlichung des Katalogs 2026 eine Demo, keine Produktion. Er zeigt Entwürfe und nicht verifizierte Angaben, gekennzeichnet; Abweichung von Spec 001, AK-1.2 und AK-6.2, nur im Demo-Modus (spec.md, Abschnitt 3) | So lässt sich TaxBear mit den Quellen von heute durchlaufen. Entscheid Sandro |
| 2026-12-17 | Nummer 002 für diese Spec. Die spätere Spec für Unternehmen bekommt ihre Nummer, wenn sie entsteht; Spec 001 und CLAUDE.md nennen sie nicht mehr «Spec 002». Ältere Einträge im Entscheidungsprotokoll von Spec 001 meinen mit «Spec 002» die Spec für Unternehmen | Die Nummern folgen der Reihenfolge, in der die Specs entstehen. Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | Schreibweise und Branches: «Task 001/7.1» für Tasks einer anderen Spec; Branches `task/<spec>-<nr>-<kurzname>`, z. B. `task/002-1.1-demo`; `/next-task` nimmt den ersten offenen Task der aktiven Spec (CLAUDE.md, «Arbeitsweise») | Beide Specs haben Tasks mit denselben Nummern. Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | Demo-Modus mit der bestehenden Einstellung `TAXBEAR_SHOW_UNVERIFIED=true` statt einer neuen; `docker-compose.prod.yml` setzt sie nicht mehr fest auf `false`. Die Texte heissen «Demo» statt «Entwicklungsmodus», auch lokal, und der Hinweis steht im Layout auf jeder Seite (Abschnitt 2) | Die Einstellung tut schon, was die Demo braucht; eine zweite brächte Kombinationen ohne Nutzen. Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | Die Demo öffnet sich nur mit Passwort: Anmeldung nach HTTP Basic in der App mit Benutzername `demo` und `TAXBEAR_DEMO_PASSWORD`; Ausnahmen `/health` und `POST /api/stats/event`; Fehlversuche begrenzt. Hinter Caddy startet web mit nicht verifizierten Angaben nur mit einem Passwort von mindestens 16 Zeichen (Abschnitt 2) | Nicht geprüfte Angaben zum Steuerrecht sollen nicht öffentlich sein (CLAUDE.md, «Fachliche Korrektheit»); die Startprüfung verhindert, dass sie aus Versehen öffentlich werden. In der App statt in Caddy, damit sich die Anmeldung mit Integrationstests prüfen lässt. Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | `X-Robots-Tag: noindex, nofollow` auf jeder Antwort im Demo-Modus | Zusätzlich zum Passwort, falls die Demo doch einmal ohne Passwort läuft, z. B. lokal. Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | Ein Steuerjahr ohne Fragekarten bietet TaxBear nie an, auch nicht im Demo-Modus; die E2E-Tests für zwei Steuerjahre spielen bis Task 001/1.11 einen zweiten Katalog im Browser ein (Abschnitt 2) | Der Entwurf 2027 ist leer; wer ihn wählte, käme ohne eine Frage zu einer leeren Auswertung. Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | Darstellung mit drei Optionen «System», «Hell» und «Dunkel», gespeichert im localStorage unter «taxbear.darstellung», ohne Cookie; «Daten löschen» lässt die Wahl stehen; Skript `theme.js` blockierend im `<head>`; Farben mit `light-dark()` (Abschnitte 3 und 4) | Mit nur zwei Optionen käme man nicht mehr zur Einstellung des Geräts zurück. Ein Cookie wäre nicht technisch notwendig (Spec 001, AK-7.2), und die Wahl ist keine Antwort aus dem Fragebogen. Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | Eigenes CSS ohne Framework und ohne Komponentenbibliothek, Systemschrift, eigene SVG-Symbole (Abschnitt 1) | Ladezeit und eigenständiges Erscheinungsbild; keine Dateien von Dritten (CLAUDE.md, «Datenschutz»). Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | Neu in der Auswertung: Übersicht der Gruppen mit Anzahl Einträgen und Sprung zur Gruppe (spec.md, AK-3.3) | Die Auswertung kann über 30 Karten lang sein; die Übersicht zeigt zuerst, was die Person erwartet. Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | axe auf 390, 768 und 1280 px, je hell und dunkel, und Bildschirmfotos aller Seiten und Zustände als Artefakt der CI (Abschnitt 5) | Ein Redesign ändert jede Seite; Sandro soll jede Änderung ohne lokalen Stack sehen. Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | Reihenfolge: zuerst die Demo, dann der Entwurf, danach das Redesign Bereich für Bereich (Abschnitt 6) | Die Demo braucht kein Redesign und lässt TaxBear sofort ausprobieren; der Entwurf legt das Aussehen fest, bevor Code entsteht. Vorschlag Claude, von Sandro zu bestätigen |
| 2026-12-17 | Der Usability-Test (Task 001/6.4b) folgt nach dem Redesign | Er soll das Design messen, das bleibt. Vorschlag Claude, von Sandro zu bestätigen |
