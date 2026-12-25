# TaxBear

[![CI](https://github.com/juandroo1/TaxBear/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/juandroo1/TaxBear/actions/workflows/ci.yml)

TaxBear ist eine Web-App für natürliche Personen im Kanton Bern: angestellt, selbständig oder nicht erwerbstätig. Sie stellt einige einfache Fragen und listet danach die Steuerabzüge auf, die man in der Steuererklärung geltend machen kann, für die Kantons- und Gemeindesteuern und für die direkte Bundessteuer.

> **Hinweis:** TaxBear ist keine Steuerberatung und füllt keine Steuererklärung aus. TaxBear ist kein Angebot der Steuerverwaltung des Kantons Bern oder der Eidgenössischen Steuerverwaltung. Ob ein Abzug gewährt wird, entscheidet die Steuerverwaltung bei der Veranlagung.

## Überblick

### Architektur

TaxBear ist eine Blazor-App auf .NET 10 und läuft in Docker. Die Seiten Start, «So funktioniert TaxBear», Datenschutz und Impressum liefert der Server fertig aus (Static SSR). Fragebogen, Regeln und Auswertung laufen als WebAssembly im Browser und holen vom Server nur den öffentlichen Katalog. Die Datenbank enthält nur die Meldungen aus dem Feedback-Formular und die Tageszähler der Nutzungszahlen, nicht den Katalog. Mehr dazu in `plan.md`, Abschnitt 1.

```mermaid
flowchart TB
    subgraph browser["Browser"]
        client["Fragebogen, Regeln und Auswertung<br/>WebAssembly"]
        storage[("sessionStorage,<br/>localStorage nur auf Wunsch")]
        client <-->|"Antworten"| storage
    end
    subgraph server["Server"]
        caddy["Caddy: TLS, nur in Produktion"]
        web["web: ASP.NET Core<br/>Seiten, APIs, CLI"]
        catalog["Katalog: YAML-Dateien im Image"]
        db[("db: PostgreSQL<br/>Meldungen und Tageszähler")]
    end
    caddy -->|"Kataloge aller angebotenen Steuerjahre"| client
    client -->|"Feedback: Text, Art, Abzug, Steuerjahr<br/>Nutzungszahlen: gestartet, abgeschlossen"| caddy
    caddy <--> web
    catalog -->|"beim Start geprüft"| web
    web --> db
```

Die Kataloge holt der Browser mit `GET /api/catalog` und `GET /api/catalog/{jahr}` für jedes angebotene Steuerjahr, unabhängig von der Wahl und von den Antworten. `POST /api/feedback` und `POST /api/stats/event` schicken nur, was im Diagramm steht. Die Projekte:

- `src/TaxBear.Domain`: Antwortmodell, Bedingungen, Regeln und Auswertung, ohne Abhängigkeiten; läuft im Browser und in den Tests gleich.
- `src/TaxBear.Web.Client`: Fragebogen, Auswertung und Checkliste als WebAssembly.
- `src/TaxBear.Web`: Server mit Seiten, Katalog-, Feedback- und Statistik-API, Security-Headern, Rate-Limiting, `/health` und den CLI-Befehlen.
- `src/TaxBear.Catalog`: liest und prüft den Katalog, nur auf dem Server und in der CLI.
- `src/TaxBear.Data`: Datenbank mit EF Core und Migrationen.

### Datenschutz

- Antworten und Beträge verlassen den Browser nicht, auch nicht in Webadressen oder Logs. Sie liegen im sessionStorage des Tabs und im localStorage nur, wenn man «Fortschritt auf diesem Gerät speichern» ankreuzt; «Daten löschen» leert beide.
- Wählt man «Hell» oder «Dunkel», speichert der Browser nur diese Wahl im localStorage unter `taxbear.darstellung`. Sie verlässt den Browser nicht; «System» entfernt den Eintrag, und «Daten löschen» lässt ihn stehen.
- Der Browser lädt immer dieselben Dateien: die Seiten, die Anwendung und die Kataloge aller angebotenen Steuerjahre, unabhängig von den Antworten.
- Keine Tracking-Cookies, keine Analyse- oder Werbedienste und keine Schriften oder Skripte von Dritten. Ein technisch notwendiges Cookie schützt Formulare vor gefälschten Anfragen.
- Meldungen aus dem Feedback-Formular speichern Text, Art, Abzug, Steuerjahr und Zeitpunkt, aber keine Antworten und keine IP-Adressen. Die Nutzungszahlen sind anonyme Tageszähler für gestartete und abgeschlossene Fragebogen.
- Es gibt kein Access-Log, und die Logmeldungen enthalten weder IP-Adressen noch Antworten. Für das Rate-Limiting hält `web` die IP-Adresse höchstens eine Viertelstunde im Arbeitsspeicher.
- Der Server steht bei netcup in Nürnberg (Deutschland). Jedes Backup der Datenbank verschwindet spätestens 14 Tage nach seiner Entstehung; Kopien ausserhalb des Servers gibt es nicht.

Die Datenschutzerklärung der App steht unter `/datenschutz`, die Begründungen in `plan.md`, Abschnitt 6.

### Regel- und Katalogmodell

1. **Antworten:** Der Fragebogen füllt das Antwortmodell (`TaxpayerProfile`) mit Haushalt, Personen, Kindern und unterstützten Personen. Ein Feld kann auch «nicht gefragt» oder «weiss nicht» sein.
2. **Regeln:** Je Abzug gibt es eine Regel in C# (`src/TaxBear.Domain/Rules/`). Sie liest die Antworten und die Parameter des gewählten Steuerjahrs und liefert je Steuerhoheit, Steuerart und Bezug, etwa je Person, eine Zeile mit Status und, wo bestimmbar, Höchstbetrag und abziehbarem Betrag, dazu Berechnungsweg und Quellen. Im C#-Code steht keine Zahl aus dem Steuerrecht.
3. **Katalog:** In `catalog/<jahr>/` liegen je Steuerjahr die Parameter für Kanton und Bund, die Angaben der Abzüge mit Ort in der Steuererklärung und in TaxMe-Online, Ziffer der Veranlagungsverfügung, Bedingungen, Belegen und Texten, die Fragen und das Quellenregister. Jeder Wert und jede Angabe nennt eine Quelle mit Fundstelle.
4. **Verifizierung:** Claude erfasst Werte und Angaben; verifiziert werden sie nur von Sandro, mit einem Fingerprint, der bei jeder Änderung verfällt. Die öffentliche App zeigt nur Abzüge, deren Angaben und Parameter alle verifiziert sind.
5. **Auswertung:** je Abzug eine Ergebniskarte in den Gruppen «Wahrscheinlich möglich», «Bitte prüfen» (mit der offenen Frage) und «Erhältst du automatisch», mit Kanton und Bund nebeneinander; dazu Tipps fürs nächste Jahr. Die Karten sind zu Beginn zugeklappt und zeigen eine Kurzfassung, eine Übersicht führt zu den Gruppen.

Mehr dazu in den Abschnitten «Katalog», «Quellen» und «Fallbeispiele» und in `plan.md`, Abschnitt 3.

### Design und Darstellung

Das Design folgt dem Entwurf `specs/002-redesign-demo/entwurf/index.html`, den Sandro am 17. Dezember 2026 freigegeben hat (Spec 002). Es kommt ohne Bibliotheken, Schriften und Symbole von Dritten aus.

- **Gestaltung:** Farben, Schrift, Abstände, Formen, Schatten und Bewegung stehen als Variablen in `src/TaxBear.Web/wwwroot/app.css`, gleich wie im Entwurf; jede Farbe hat einen hellen und einen dunklen Wert (`light-dark()`). Alles Aussehen steht in `app.css`, die Komponenten haben kein eigenes CSS. Die Schrift ist die des Systems, die Symbole sind eigene, und Beary sitzt in der Kopfzeile auf einer runden Fläche.
- **Layout:** Der Inhalt ist höchstens 72rem breit, mit einem Rand, der mit der Breite wächst. Auf Smartphone und Tablet steht alles in einer Spalte; Fragebogen, Auswertung, Checkliste und Inhaltsseiten sind höchstens 46rem breit. Ab Desktop (64rem) steht Beary auf der Startseite neben dem Text, im Fragebogen stehen links Titel, Fortschritt und «Deine Daten» und rechts die Karte, in der Auswertung links Checkliste und Übersicht, die beim Scrollen stehen bleiben, und rechts die Gruppen. Die Checkliste bleibt auf allen Breiten eine Spalte in der Mitte.
- **Darstellung:** In der Kopfzeile jeder Seite stehen «System», «Hell» und «Dunkel», auf dem Smartphone ein runder Knopf, der weiterschaltet. Die Wahl wirkt sofort, ohne Request, auf allen Seiten und in allen Tabs des Browsers. Sie steht im localStorage unter `taxbear.darstellung` (Abschnitt «Datenschutz»); ohne JavaScript folgt die Seite dem Gerät. Gedruckt ist alles hell, auch mit «Dunkel», mit Rahmen statt Flächen und ohne Knöpfe; die gedruckte Checkliste nennt die Adressen der Quellen.
- **Fragebogen:** «Warum fragen wir das?» ist ein Symbol am Ende der Frage. Mit der Maus erscheint die Blase nach einer kurzen Pause, ein Klick oder Tipp heftet sie an; ein zweiter Klick, ein Tipp auf die Blase, ein Klick daneben oder Escape schliesst sie (`wwwroot/help.js`). Beim Laden steht Beary auf seiner runden Fläche in der Karte, darunter der Text «Der Fragebogen wird geladen …»; er wippt langsam, mit «Bewegung reduzieren» steht er still (Task 002/4.3).
- **Auswertung:** Ergebnis- und Tippkarten sind zu Beginn zugeklappt und zeigen Titel, Vermerke und eine Kurzfassung mit Status und Betrag je Steuerhoheit. Der Titel ist ein Knopf, und ein Klick irgendwo auf eine zugeklappte Karte klappt sie auf, ausser beim Markieren von Text (`wwwroot/evaluation.js`). Offene Karten bleiben offen, wenn man zur Checkliste und zurück geht, und sind nach dem Neuladen wieder zu. Die Übersicht der Gruppen führt zum Titel jeder Gruppe, ohne die Adresse zu ändern.
- **Fehler:** Unerwartete Fehler meldet eine Leiste am unteren Rand mit «Neu laden» und Schliessen. Sie deckt nichts zu: Solange sie steht, scrollt der Fokus nicht hinter sie, und am Ende der Seite steht sie unter der Fussleiste.
- **Barrierefreiheit:** WCAG 2.1 AA auf allen Seiten und in allen Zuständen, hell und dunkel: keine Befunde «critical» oder «serious» mit axe; Bedienung nur mit Tastatur, mit sichtbarem Fokusring und ohne verdeckte Elemente; Ziele mindestens 44 × 44 px; kein waagrechtes Scrollen bei 400 % Zoom und mit Text auf 200 %. Das Ergebnis der Gesamtprüfung steht in `specs/002-redesign-demo/plan.md`, Abschnitt 5 (Task 002/3.1).

### Demo

Solange kein Katalog veröffentlicht ist, zeigt TaxBear Fragen und Auswertung nur als Demo, mit `TAXBEAR_SHOW_UNVERIFIED=true` in `.env`, lokal wie auf dem Server. Dann steht oben auf jeder Seite das Band «Demo: Die Angaben sind noch nicht geprüft und können Fehler enthalten.», jede nicht verifizierte Karte trägt «Nicht geprüft», und Suchmaschinen nehmen die Seiten nicht auf (`X-Robots-Tag`). Angeboten werden dann auch Entwürfe, aber nur Steuerjahre mit Fragekarten. Der Server unter taxbear.duckdns.org läuft seit dem 17. Dezember 2026 als Demo. Mehr dazu im Abschnitt «Katalog-API».

## Stand

In Entwicklung. Version 1 wird eine kostenlose Demo für die Steuerjahre 2026 und 2027.

Fertig:

- **Katalog 2026:** Abzüge zu Erwerb und Allgemeinem, zur Familie und für Selbständige sowie ein Hinweis zu den Kosten für Grundstücke im Privatvermögen, alle mit Quellen, abgeglichen mit der Wegleitung 2026 (Task 7.1) und seit dem 23. Dezember 2026 verifiziert (Task 7.1d), aber noch nicht veröffentlicht. Die Angaben je Abzug entstehen in `specs/001-taxbear-np-bern/abzuege.md`. Den Ort in TaxMe-Online nennen 28 der 31 Einträge, erhoben in der Demoversion von TaxMe-Online 2026 (Tasks 7.6 und 7.6b).
- **Regeln:** für alle Einträge des Katalogs 2026 (Tasks 2.3 bis 2.10 und 7.7), geprüft mit 32 Fallbeispielen für 2026 und 39 für 2027 (Task 2.13), mit Eigenschaftstests mit Zufallsprofilen und mit einem Vergleich der Auswertung vor dem Ende des Fragebogens mit den Antworten danach (Task 002/4.5).
- **Fragebogen** unter `/fragebogen`: 16 Fragekarten mit 160 Fragen und 3 Enden für Personen, für die TaxBear nicht passt; eine Frage je Schritt mit der Stelle, z. B. «Haushalt, Frage 2 von 4», und einem Balken für den Fortschritt im ganzen Fragebogen (Task 002/4.4); nach den Fragen zum Haushalt führt «Zur Auswertung» aus jedem Schritt zur Auswertung, offene Fragen gelten dort als «Weiss nicht» (Task 002/4.5); Themenwahl, Hilfetexte und eine Übersicht zum Ändern früherer Antworten. Die Antworten bleiben im sessionStorage des Tabs, auf Wunsch auch im localStorage, und «Daten löschen» leert beide (Tasks 3.1 bis 3.3).
- **Auswertung:** Ergebniskarten mit Spalten für Kanton und Bund, zugeklappt mit Bedingungen, Belegen, Ort in der Steuererklärung und in TaxMe-Online, Ziffer der Veranlagungsverfügung und Quellen; Tipps fürs nächste Jahr zur Säule 3a; eine Checkliste zum Drucken oder als PDF, ohne die Antworten (Tasks 4.1 bis 4.2 und 7.6).
- **Seiten und Rückmeldungen:** Start mit dem Stand der Daten je Steuerjahr, «So funktioniert TaxBear», Datenschutz und Impressum; «Fehler melden» und «Abzug fehlt», ausgelesen per CLI; anonyme Nutzungszahlen; Beary als Maskottchen und Farben nach der Einstellung des Geräts (Tasks 5.1 bis 5.4).
- **Tests im Browser:** E2E-Tests mit dem Referenzfall und den Personas 1 bis 4, ein Datenschutztest mit eindeutigen Testwerten, die Wahl des Steuerjahrs, eine axe-Prüfung aller Seiten und Zustände auf 390, 768 und 1280 px, hell und dunkel, mit Bildschirmfotos als Artefakt der CI, und ein Rundgang mit Tab in jedem Zustand, auch bei 400 % Zoom (Tasks 4.3 und 5.4, Tasks 002/2.2 und 002/3.1).
- **Betrieb:** Produktions-Stack mit Caddy und TLS, tägliches Backup der Datenbank und ein Server bei netcup (Tasks 6.1 bis 6.3).
- **Neues Steuerjahr:** der Ablauf im gleichnamigen Abschnitt (Task 7.3). Das Quellenregister 2027 enthält die Quellen, die für 2027 schon vorliegen, und der Katalog 2027 die Parameter, 30 Abzüge und Hinweise und die Fragen (Tasks 1.11a, 1.11b und 2.12). 174 Parameter und 28 Abzüge hat ein KI-Agent im Auftrag von Sandro an den Quellen geprüft (Vermerk `by: ki-agent`, Task 7.4a); offen sind zwei Abzüge mit Befund und zehn Parameter ohne Wert. Die Regeln bilden die Änderungen 2027 ab, z. B. das Kreisschreiben Nr. 11a zu Krankheits- und behinderungsbedingten Kosten beim Bund. 39 Fallbeispiele prüfen sie (Task 2.13). Es fehlt die Checkliste Geschäftsaufwand (Task 7.5).
- **Demo:** Mit `TAXBEAR_SHOW_UNVERIFIED=true` zeigt TaxBear auch Entwürfe und nicht Verifiziertes, deutlich markiert; der Server unter taxbear.duckdns.org läuft seit dem 17. Dezember 2026 als Demo (Tasks 002/1.1 und 002/1.2; Abschnitt «Demo»).
- **Redesign:** Alle Seiten, der Fragebogen, die Auswertung und die Checkliste stehen im Design des freigegebenen Entwurfs, mit einem Umschalter für hell und dunkel, der Hilfe als Symbol mit Blase und Ergebniskarten zum Auf- und Zuklappen. In der Gesamtprüfung meldet axe keine Befunde «critical» oder «serious», die Bedienung nur mit Tastatur geht in allen Zuständen, auch bei 400 % Zoom, und der Fragebogen ist direkt aufgerufen rund 0.1 s später bedienbar als vor dem Redesign, ein Rest, den Sandro am 18. Dezember 2026 bestätigt hat (Tasks 002/2.1 bis 002/3.1; Abschnitt «Design und Darstellung»). Die Hilfe schliesst mit einem Tipp auf die Blase oder daneben auch in WebKit (Task 002/3.3). Der Server zeigt das Redesign mit dieser Korrektur seit dem 20. Dezember 2026 (Tasks 002/3.2 und 002/3.4).
- **Fragebogen Schritt für Schritt:** Beary beim Laden, eine Frage je Schritt, «Weiter» unten rechts und «Zur Auswertung» nach den Fragen zum Haushalt (Tasks 002/4.1 bis 002/4.5). Die Gesamtprüfung fand keine Befunde «critical» oder «serious», auch nicht in den einzelnen Schritten des Referenzfalls und der Personas; das Wippen von Beary beim Laden kostet unter der Drosselung der Messung 0.1 bis 0.3 s (Task 002/4.6). Der Server zeigt diesen Stand seit dem 22. Dezember 2026, geprüft in Chromium und WebKit (Task 002/4.7). Damit ist Spec 002 umgesetzt.

Offen:

- **Katalog 2026:** Falls möglich eine Prüfung durch eine Fachperson und die Veröffentlichung (Task 7.1b). Bis dahin zeigt die App Fragen und Auswertung nur im Demo-Modus (Abschnitt «Katalog-API»).
- **Katalog 2027:** die Korrektur von zwei Befunden (Task 7.4b), die Prüfung der neuen und geänderten Werte durch eine Person, danach die Veröffentlichung (Task 7.4) und der Abgleich mit der Wegleitung 2027 (Task 7.5).
- **Weiteres:** Usability-Test (Task 6.4b), Bildschirmfotos in diesem README (Task 7.2b) und der Abgleich des Orts in TaxMe-Online mit der Demoversion 2026, sobald die Steuerverwaltung sie verlinkt (Task 7.6c).

## Starten mit Docker

Voraussetzungen: Docker mit Docker Compose.

```bash
cp .env.example .env          # einmalig: POSTGRES_PASSWORD setzen und dasselbe Passwort in ConnectionStrings__Default
docker compose up -d --build  # db und web
docker compose ps             # beide «healthy»
docker compose down           # stoppen, die Daten bleiben im Volume
```

Die App läuft unter http://127.0.0.1:8080, `GET /health` meldet den Zustand. Ist Port 8080 belegt, in `.env` einen anderen `WEB_HOST_PORT` setzen. Die Datenbank ist lokal unter `127.0.0.1:5433` erreichbar (`DB_HOST_PORT`).

Impressum und Datenschutz nennen den Betreiber aus `TAXBEAR_OPERATOR_NAME`, `TAXBEAR_OPERATOR_ADDRESS` und `TAXBEAR_OPERATOR_EMAIL` in `.env`. Sind sie leer, steht dort, dass die Angaben folgen. Auf dem Server trägt sie der Betreiber in `.env` ein (Abschnitt «Server einrichten»).

Beim Start migriert `web` die Datenbank auf den neusten Stand, bevor die App Anfragen annimmt. Beim allerersten Start mit leerer Datenbank stehen im Log zwei harmlose Meldungen: ein `fail` zu `SELECT … FROM "__EFMigrationsHistory"` (ein bekannter Fehlalarm des Npgsql-Providers für EF Core 10, [efcore.pg#3407](https://github.com/npgsql/efcore.pg/issues/3407)) und die Warnung `No XML encryptor configured`, wenn der erste Schlüssel von Data Protection in der Datenbank entsteht.

## Produktion

Auf einem Server läuft TaxBear hinter [Caddy](https://caddyserver.com/) mit TLS (Task 6.1). `docker-compose.prod.yml` ergänzt dafür `docker-compose.yml`:

- Caddy (`caddy:2.11.9`, Konfiguration in `caddy/Caddyfile`) holt das Zertifikat bei Let's Encrypt, leitet HTTP auf HTTPS um und gibt alles an `web` weiter. Ein Access-Log schreibt Caddy nicht, und in seinen übrigen Meldungen fehlen Adresse, Port und Header des Clients. Die Antworten nennen weder `Server` noch `Via`; nur wenn `web` nicht antwortet, schreibt Caddy den Fehler selbst, mit `Server: Caddy`, und protokolliert ihn.
- `backup` sichert die Datenbank beim Start und jede Nacht um 03:00 in den Ordner `BACKUP_DIR` (Abschnitt «Backup und Wiederherstellung»).
- `db`, `web` und `backup` haben keine Ports nach aussen und kein Internet. `web` nimmt Forwarded Headers nur von Caddy an (`TAXBEAR_TRUSTED_PROXY`, fest in `docker-compose.prod.yml`); so zählt das Rate-Limiting je Client, und HSTS erkennt HTTPS.
- `TAXBEAR_SHOW_UNVERIFIED` kommt wie lokal aus `.env`. Mit `true` läuft der Server als Demo (Spec 002; Abschnitt «Katalog-API»). Den Header `X-Robots-Tag` setzt `web`; die Umleitung von HTTP und der 502 von Caddy tragen ihn nicht, Suchmaschinen nehmen beides ohnehin nicht auf.
- Alle Dienste starten nach einem Neustart des Servers wieder. Docker behält je Dienst höchstens 3 × 10 MB Logs.

In `.env` auf dem Server kommt zur Vorlage hinzu:

```bash
COMPOSE_FILE=docker-compose.yml:docker-compose.prod.yml   # alle docker-compose-Befehle gelten dann für beide Dateien
TAXBEAR_DOMAIN=taxbear.example                            # Domain, deren DNS-Eintrag auf den Server zeigt
```

Die Ports 80 und 443 (TCP, 443 auch UDP für HTTP/3) müssen offen sein. Gestartet wird wie lokal mit `docker compose up -d --build`; die Befehle für Feedback und Nutzungszahlen bleiben gleich. Wie der Server eingerichtet ist, steht im Abschnitt «Server einrichten».

Auf dem eigenen Rechner lässt sich der Produktions-Stack mit `taxbear.localhost` und dem internen Zertifikat von Caddy prüfen. Er läuft als eigenes Projekt neben dem lokalen Stack und braucht kein Internet für das Zertifikat:

```bash
export COMPOSE_PROJECT_NAME=taxbear-prod COMPOSE_PATH_SEPARATOR=: COMPOSE_FILE=docker-compose.yml:docker-compose.prod.yml
export TAXBEAR_DOMAIN=taxbear.localhost CADDY_HTTP_PUBLISH=127.0.0.1:8088 CADDY_HTTPS_PUBLISH=127.0.0.1:8443
docker compose up -d --build --wait
docker compose cp caddy:/data/caddy/pki/authorities/local/root.crt /tmp/caddy-root.crt
curl -sS -D - -o /dev/null --cacert /tmp/caddy-root.crt --resolve taxbear.localhost:8443:127.0.0.1 https://taxbear.localhost:8443/   # Header; unter Windows zusätzlich --ssl-no-revoke
docker compose down -v
unset COMPOSE_PROJECT_NAME COMPOSE_PATH_SEPARATOR COMPOSE_FILE TAXBEAR_DOMAIN CADDY_HTTP_PUBLISH CADDY_HTTPS_PUBLISH
```

Die Backups bleiben danach im Ordner `backups`. Unter Linux gehören sie der UID 999 und lassen sich nur mit `sudo rm -r backups` löschen. Die CI prüft denselben Stack bei jedem Lauf (Abschnitt «CI»).

## Server einrichten

TaxBear läuft auf einem VPS von netcup (Task 6.3; Entscheidungsprotokoll vom 2026-12-15): Tarif «VPS Lite 1 G12.5s» mit 2 vCores, 4 GB RAM und 80 GB SSD, Ubuntu 26.04 LTS. Der Server baut die App selbst aus einem Klon dieses Repos; der Build braucht rund 1,5 GB RAM, der laufende Stack rund 200 MB.

Beim Anbieter, mit dem Konto des Betreibers:

1. Den Tarif mit «IPv4 + IPv6 Connectivity» und ohne «Automatisches Backup» bestellen. Den Standort (Nürnberg, Wien oder Amsterdam; heute Nürnberg) teilt netcup zu; er steht in der Datenschutzerklärung (`PrivacyHosting` in `src/TaxBear.Web/Resources/Pages.resx`).
2. Im Customer Control Panel unter «Stammdaten» > «Auftragsverarbeitung» den AV-Vertrag abschliessen. Erst damit stimmt der Satz der Datenschutzerklärung, dass netcup die Daten nur im Auftrag des Betreibers bearbeitet.
3. Im Server Control Panel Ubuntu 26.04 LTS installieren und dabei den eigenen SSH-Schlüssel hinterlegen. Fehlt er auf dem Server, mit dem Passwort von netcup nachtragen, unter Windows in der PowerShell: `Get-Content $env:USERPROFILE\.ssh\id_ed25519.pub | ssh root@<IPv4-Adresse> "umask 077; mkdir -p ~/.ssh && cat >> ~/.ssh/authorized_keys"`. Beim ersten Verbinden den Fingerabdruck des Servers mit dem in der Begrüssung von netcup vergleichen.
4. Die Domain einrichten, ohne `www`: heute `taxbear.duckdns.org` bei DuckDNS mit der IPv4-Adresse des Servers (A-Eintrag). Einen AAAA-Eintrag mit der IPv6-Adresse gibt es vorerst nicht (Entscheidungsprotokoll vom 2026-12-16).

Keine Snapshots und kein Backup von netcup: Sie enthielten die Datenbank samt Backups und blieben länger als die 14 Tage, die die Datenschutzerklärung nennt.

Auf dem Server als root, zuerst Ubuntu:

```bash
apt update && apt full-upgrade -y
apt install -y ca-certificates curl git openssl ufw unattended-upgrades
# Sicherheitsupdates täglich von selbst; verlangt eines einen Neustart, startet der Server um 04:00 neu.
echo 'unattended-upgrades unattended-upgrades/enable_auto_updates boolean true' | debconf-set-selections
dpkg-reconfigure -f noninteractive unattended-upgrades
printf '%s\n' 'Unattended-Upgrade::Automatic-Reboot "true";' 'Unattended-Upgrade::Automatic-Reboot-Time "04:00";' \
  > /etc/apt/apt.conf.d/52taxbear
# SSH nur mit Schlüssel
printf '%s\n' 'PasswordAuthentication no' 'KbdInteractiveAuthentication no' 'PermitRootLogin prohibit-password' \
  > /etc/ssh/sshd_config.d/10-taxbear.conf
sshd -t && systemctl reload ssh
# Firewall: nur SSH, HTTP und HTTPS, 443 auch über UDP für HTTP/3; ohne Log, es enthielte die Adressen blockierter Verbindungen
ufw allow 22/tcp && ufw allow 80/tcp && ufw allow 443/tcp && ufw allow 443/udp && ufw logging off && ufw --force enable
```

Docker umgeht `ufw` bei veröffentlichten Ports ([Doku von Docker](https://docs.docker.com/engine/network/packet-filtering-firewalls/)); deshalb veröffentlicht in Produktion nur Caddy Ports. Docker kommt aus dem Repository von Docker ([Anleitung für Ubuntu](https://docs.docker.com/engine/install/ubuntu/)), nicht aus dem von Ubuntu:

```bash
apt remove $(dpkg --get-selections docker.io docker-compose docker-compose-v2 docker-doc docker-buildx podman-docker containerd runc | cut -f1)
install -m 0755 -d /etc/apt/keyrings
curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
chmod a+r /etc/apt/keyrings/docker.asc
cat > /etc/apt/sources.list.d/docker.sources <<EOF
Types: deb
URIs: https://download.docker.com/linux/ubuntu
Suites: $(. /etc/os-release && echo "${UBUNTU_CODENAME:-$VERSION_CODENAME}")
Components: stable
Architectures: $(dpkg --print-architecture)
Signed-By: /etc/apt/keyrings/docker.asc
EOF
apt update && apt install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
```

Dann TaxBear, mit der eigenen Domain statt `taxbear.example` (heute `taxbear.duckdns.org`):

```bash
git clone https://github.com/juandroo1/TaxBear.git /opt/taxbear && cd /opt/taxbear
cp .env.example .env && chmod 600 .env
password="$(openssl rand -hex 24)"
sed -i -e "s/^POSTGRES_PASSWORD=$/POSTGRES_PASSWORD=$password/" \
       -e "s/^\(ConnectionStrings__Default=.*;Password=\)$/\1$password/" \
       -e "s/^# COMPOSE_FILE=/COMPOSE_FILE=/" \
       -e "s/^TAXBEAR_DOMAIN=$/TAXBEAR_DOMAIN=taxbear.example/" .env
nano .env                              # TAXBEAR_OPERATOR_NAME, _ADDRESS und _EMAIL eintragen
docker compose up -d --build --wait    # baut web und startet caddy, web, db und backup
docker compose ps
```

Vom eigenen Rechner aus prüfen; Datenschutz und Impressum zeigen den Betreiber und den Standort des Servers:

```bash
curl -sS -D - -o /dev/null https://taxbear.example/   # 200 mit Strict-Transport-Security und Content-Security-Policy, ohne Server und Via; als Demo mit X-Robots-Tag
curl -sS -D - -o /dev/null http://taxbear.example/    # 308 auf https://
curl -sS https://taxbear.example/health               # Healthy
```

Bis der Katalog 2026 veröffentlicht ist, läuft der Server als Demo (Spec 002, Task 002/1.2): Jede Seite zeigt den Hinweis «Demo», jede Antwort von `web` trägt `X-Robots-Tag: noindex, nofollow`, und die Katalog-API liefert den Entwurf 2026. Mit `false` statt `true` endet die Demo (Task 7.1b):

```bash
cd /opt/taxbear
sed -i "s/^TAXBEAR_SHOW_UNVERIFIED=.*/TAXBEAR_SHOW_UNVERIFIED=true/" .env
docker compose up -d --wait                    # erstellt web und db neu, weil beide .env lesen
curl -sS https://taxbear.example/api/catalog   # vom eigenen Rechner: "includesUnverified":true mit dem Entwurf 2026
```

Mit einem AAAA-Eintrag muss Caddy die Adressen von IPv6-Clients sehen, sonst teilen sich alle IPv6-Clients die Grenzen des Rate-Limitings (Entscheidungsprotokoll vom 2026-12-15). Heute gibt es keinen AAAA-Eintrag, und alle Clients kommen über IPv4 (Entscheidungsprotokoll vom 2026-12-16). Kommt einer dazu, zeigt das eine Verbindung über IPv6, die offen bleibt:

```bash
# eigener Rechner, offen lassen
openssl s_client -6 -quiet -connect taxbear.example:443 -servername taxbear.example
# Server: Verbindungen im Netzwerk-Namespace von Caddy
nsenter -t "$(docker inspect -f '{{.State.Pid}}' "$(docker compose ps -q caddy)")" -n ss -tn state established '( sport = :443 )'
```

Als Gegenstelle muss die öffentliche IPv6-Adresse des eigenen Rechners erscheinen, keine Adresse eines Docker-Netzes (`172.…`, `fd…`).

Updates, etwa einmal im Monat; Sicherheitsupdates von Ubuntu kommen täglich von selbst:

```bash
cd /opt/taxbear
apt update && apt full-upgrade -y          # Ubuntu und Docker
git pull
docker compose pull --ignore-buildable     # neue Fassungen von postgres und caddy
docker compose build --pull                # web mit den neusten Basis-Images
docker compose up -d --wait
docker compose exec -w /etc/caddy caddy caddy reload   # Caddy liest einen geänderten Caddyfile
docker compose restart backup              # backup liest ein geändertes db/backup.sh
docker image prune -f && docker builder prune -f --filter until=168h
```

Compose erstellt einen Container nur neu, wenn sich sein Image oder seine Einstellungen ändern. Einen geänderten `caddy/Caddyfile` und ein geändertes `db/backup.sh` übernehmen Caddy und `backup` deshalb erst mit den zwei Befehlen danach; Caddy ohne Unterbruch, `backup` mit einem Backup beim Start.

Nach einem Neustart des Servers starten alle Dienste von selbst wieder.

## Backup und Wiederherstellung

In Produktion sichert der Dienst `backup` die Datenbank mit `pg_dump` (Task 6.2, AK-8.2): beim Start und jede Nacht um 03:00 Schweizer Zeit. Scheitert ein Backup, versucht er es stündlich wieder. Er nutzt dasselbe Image wie `db` und das Skript `db/backup.sh`.

- Die Backups liegen auf dem Server im Ordner `BACKUP_DIR` aus `.env` (Standard `./backups`, neben `docker-compose.yml`). Weil das ein Ordner ist und kein Volume, löscht `docker compose down -v` zwar die Datenbank, aber nicht die Backups.
- Sie enthalten die Meldungen und die Schlüssel von Data Protection. Ordner und Backups gehören im Container dem Benutzer `postgres`, auf dem Server der UID 999, und sind nur für ihn lesbar.
- Jedes Backup verschwindet spätestens 14 Tage, nachdem es entstanden ist, so wie es die Datenschutzerklärung sagt. Dafür räumt `backup` mindestens stündlich auf; ist der Dienst gestoppt, löscht er auch nichts.
- `docker compose ps` zeigt `backup` als `unhealthy`, wenn das neuste Backup älter als 26 Stunden ist; den Grund nennt `docker compose logs backup`.
- Eine Kopie ausserhalb des Servers gibt es nicht, auch keine Snapshots und kein Backup von netcup (Task 6.3; Entscheidungsprotokoll vom 2026-12-15): Sie blieben länger als 14 Tage.

```bash
docker compose run --rm backup once                                 # ein Backup jetzt, z. B. vor einem Update
docker compose run --rm backup list                                 # die Backups, Zeitpunkt im Namen, mit Grösse
docker compose cp backup:/backups/taxbear-2026-12-16-030000.dump .   # ein Backup vom Server holen
```

Wiederherstellen:

```bash
docker compose stop web backup
docker compose run --rm backup restore taxbear-2026-12-16-030000.dump
docker compose up -d
```

`restore` ersetzt den ganzen Inhalt der Datenbank durch das Backup, in einer Transaktion: Ist das Backup beschädigt oder scheitert etwas, bleibt die Datenbank, wie sie war. Solange `web` oder `backup` laufen, bricht `restore` ab. Danach migriert `web` die Datenbank beim Start auf den neusten Stand, und `backup` sichert den wiederhergestellten Stand. Meldungen, die der Betreiber nach dem Backup gelöscht hat, sind wieder da und müssen noch einmal gelöscht werden (Abschnitt «Feedback»).

Dieselben Befehle gelten nach einem verlorenen Volume und auf einem neuen Server; `docker compose run` startet `db` dann mit einer leeren Datenbank. Liegt das Backup nicht im Ordner `BACKUP_DIR`, kommt es zuerst dorthin, z. B. mit `sudo cp`; `backup` übergibt es beim nächsten Befehl an `postgres`.

Die CI prüft Backup und Wiederherstellung mit diesen Befehlen bei jedem Lauf (Abschnitt «CI»).

## Entwicklung

Voraussetzungen: .NET SDK 10.0.400 oder neuer (siehe `global.json`), Git, Docker mit Docker Compose.

```bash
dotnet build -warnaserror
dotnet format --verify-no-changes
dotnet format tests/TaxBear.E2E/TaxBear.E2E.csproj --verify-no-changes
dotnet test                       # Unit-, Komponenten-, API- und Datenbanktests (braucht Docker)
dotnet run --project src/TaxBear.Web
```

`dotnet test` braucht ein laufendes Docker: Die Tests der App starten ein eigenes PostgreSQL im Container (Testcontainers, dasselbe Image wie `db`) und geben es danach wieder frei.

### `dotnet run` mit der lokalen Datenbank

`dotnet run` nutzt die Datenbank aus dem Docker-Stack. Die Verbindung liegt in den User Secrets von `TaxBear.Web`, ausserhalb des Repos (unter Windows `%APPDATA%\Microsoft\UserSecrets\`), und wird nur in Development geladen. Einmalig, mit dem Passwort aus `.env`:

```bash
docker compose up -d db
dotnet user-secrets set "ConnectionStrings:Default" "Host=127.0.0.1;Port=5433;Database=taxbear;Username=taxbear;Password=<POSTGRES_PASSWORD aus .env>" --project src/TaxBear.Web
dotnet run --project src/TaxBear.Web
```

### Migrationen

Die Migrationen liegen in `src/TaxBear.Data/Migrations`. Nach einer Änderung am Modell:

```bash
dotnet tool restore                                           # einmalig: dotnet-ef aus dotnet-tools.json
dotnet ef migrations add <Name> --project src/TaxBear.Data
```

Ein Test schlägt fehl, solange eine Modelländerung in keiner Migration steht. Angewendet werden die Migrationen beim Start von `web`.

### E2E-Tests

Die E2E-Tests (Playwright) laufen gegen den gestarteten Docker-Stack und liegen nicht in der Solution:

```bash
docker compose up -d --build
dotnet test tests/TaxBear.E2E
```

Die Tests bedienen den Fragebogen. Solange kein Katalog veröffentlicht ist, bietet der Stack dafür nur im Demo-Modus ein Steuerjahr an, mit `TAXBEAR_SHOW_UNVERIFIED=true` in `.env`; nach der Änderung `docker compose up -d web`. Fehlt der Wert, melden die Tests das zu Beginn. Die CI setzt ihn im Job «Docker-Stack» (Entscheidungsprotokoll vom 2026-12-14). Seit Task 1.11b bietet der Stack im Demo-Modus 2026 und 2027 an. Bietet er nur ein Steuerjahr an, spielen die Tests für die Wahl des Steuerjahrs, die Tastatur und die Barrierefreiheit im Browser denselben Katalog als zweites ein (`SecondTaxYear`). `DemoModeTests` prüft den Hinweis oben auf jeder Seite und `X-Robots-Tag` (Task 002/1.1). Die Auswertung öffnen die Tests mit dem gespeicherten Stand des Referenzfalls in `tests/TaxBear.E2E/Data/referenzfall-2026.json`. Ändern sich Fragen oder das Format des Speichers, meldet `dotnet test` das in `EvaluationPageTests` und legt die neue Fassung zum Kopieren ab. Die Auswertung vor dem Ende des Fragebogens öffnen sie mit dem Stand nach «Zur Auswertung» beim Nettolohn des Referenzfalls in `tests/TaxBear.E2E/Data/referenzfall-2026-nettolohn.json`; ihn hält `EarlyEvaluationPageTests` ebenso aktuell (Spec 002, Task 4.5). Beim Test der Checkliste zählt ein Ersatz für `window.print` nur mit, damit kein Druckfenster den Test anhält; das PDF im Format A4 erzeugt Chromium mit `page.PdfAsync`. `EvaluationTests` prüft dazu die Karten zum Auf- und Zuklappen mit Maus und Tastatur: Markierter Text klappt keine Karte auf, offene Karten überstehen den Weg zur Checkliste und zurück, und nach dem Neuladen sind alle wieder zu. Ausserdem führt die Übersicht der Gruppen zum Titel jeder Gruppe, ohne die Adresse zu ändern (Task 002/2.6).

Den ganzen Fragebogen gehen die Tests nach Drehbüchern in `tests/TaxBear.E2E/Data/drehbuecher/` durch: je Karte ihre Schritte, je Schritt die Stelle wie «Haushalt, Frage 2 von 4» und die Klicks bzw. Eingaben (Spec 002, Task 4.4), am Schluss die erwartete Auswertung. Es gibt sie für den Referenzfall, die Personas 1 bis 4 und den Datenschutztest (Persona 2 mit eindeutigen Testwerten statt ihrer Beträge). `BrowserScriptTests` in TaxBear.Web.Tests erzeugt sie mit dem Treiber der bUnit-Tests aus den Fallbeispielen. Ändern sich Fragen, Texte oder Regeln, meldet `dotnet test` das und legt die neue Fassung zum Kopieren ab. Der Datenschutztest zeichnet alle Requests mit Headern und Bodys und alle WebSocket-Frames auf und darf darin keinen Testwert finden.

`FeedbackTests` meldet mit den Testwerten des Datenschutztests einen Fehler und einen fehlenden Abzug, mit der Tastatur auf 390 px. Die Tests fangen `POST /api/feedback` im Browser ab und antworten selbst, damit nichts in die Datenbank kommt und wiederholte Läufe nicht ins Rate-Limiting geraten (Task 5.2).

`PreloadTests` ruft den Fragebogen direkt und über die Startseite auf. Der Test prüft, dass der Browser den Index, die Kataloge und das Modul `resource-collection.js` je einmal lädt, die Kataloge über die Preload-Links der Seite, und dass der Client diese Antworten nutzt (Task 5.4b). Dazu prüft er, dass der Fortschritt, den Blazor beim Laden auf `<html>` setzt, nicht vererbt wird; sonst berechnete der Browser für jede geladene Datei den Stil der ganzen Seite neu (Task 002/2.5). Beary auf der Ladeanzeige lädt der Browser einmal, mit Fingerprint und über die Startseite aus dem Cache; nach dem Wechsel zu WebAssembly zeigt die neue Ladeanzeige dasselbe, schon geladene Bild (Task 002/4.3).

`ContentPagesTests` geht über die Fussleiste mit der Tastatur auf 390 px zu Startseite, «So funktioniert TaxBear», Datenschutz und Impressum. Der Test prüft, dass dabei nur der eigene Origin und nur das Antiforgery-Cookie vorkommen und die Antworten im Fragebogen nach einem Besuch des Datenschutzes bleiben (Task 5.1). Dazu geht er über die Kopfzeile zur Startseite (Task 5.4).

`AccessibilityTests` prüft mit axe (Paket Deque.AxeCore.Playwright) die Inhaltsseiten, die Fehlerseiten, die Meldung bei unerwarteten Fehlern, die Zustände des Fragebogens (Ladeanzeige, Fehler beim Laden der Kataloge, kein Steuerjahr, kein Speicher im Browser, der Schritt zum Steuerjahr mit und ohne Wahl, je ein Schritt für jeden Fragetyp: Ja oder Nein, Auswahl, Anzahl, Mehrfachauswahl, Betrag mit «Weiss nicht», Zahl mit Fehlermeldung, die Themenwahl mit offener Hilfe und die Folgefrage eines Themas, dazu offene Hilfe, die Rückfrage «Daten löschen», das Ende des Fragebogens und gelöschte Daten), die Auswertung mit zugeklappten und mit offenen Karten, das Meldeformular, auch nach dem Senden mit und ohne Erfolg, und die Checkliste, auch im Druck, dazu Auswertung und Checkliste vor dem Ende des Fragebogens mit offenen Fragen, je auf 390, 768 und 1280 px, hell und dunkel (Task 5.4, Tasks 002/2.2, 002/2.4 bis 002/2.7, 002/3.1, 002/4.4 und 002/4.5). Die Antworten des Servers für die Fehler spielt der Test im Browser ein. Befunde «critical» und «serious» lassen den Test scheitern; alle Befunde stehen im Bericht `TestResults/e2e/barrierefreiheit.md`, den die CI in die Zusammenfassung des Laufs übernimmt. In den hellen Ansichten prüft der Test zudem, dass nichts waagrecht scrollt: mit Schrift auf 200 % und auf 390 px auch bei 400 % Zoom, also 320 × 256 px (WCAG 1.4.4 und 1.4.10). Dazu geht er dort in jedem Zustand am Bildschirm mit Tab durch die ganze Seite, auf 390 px auch bei 400 % Zoom, und prüft bei jedem Halt: Der Fokusring ist sichtbar, das Element steht ganz im Fenster und ist nicht verdeckt, Knöpfe, Felder und Links in Navigationen messen mindestens 44 × 44 px (Spec 002, AK-3.5), und der Fokus verlässt am Ende die Seite, ohne vorher zu einem Element zurückzukommen. In jedem Zustand legt er ein Bild der ganzen Seite in `TestResults/e2e/bilder/` ab, je Zustand ein Ordner mit einem Bild je Ansicht; die CI lädt sie als Artefakt `bilder` hoch.

`ThemeTests` prüft, dass die Farben der Einstellung des Geräts folgen, ausser `data-theme` auf `html` legt sie fest, dass der Druck hell bleibt, dass «Bewegung reduzieren» die Übergänge abschaltet (Task 002/2.2) und dass Beary auf der Ladeanzeige des Fragebogens wippt, mit «Bewegung reduzieren» aber still steht (Task 002/4.3).

`PageDesignTests` prüft die Seiten im Layout des Entwurfs auf 390, 768, 1280 und 1600 px: Beary auf seiner runden Fläche in der gewählten Darstellung, auch wenn das Gerät die andere zeigt; Name, Umschalter, Inhalt, Demo-Band und Fussleiste bündig mit dem Rahmen; auf der Startseite Beary ab Desktop neben dem Text; Inhalts- und Fehlerseiten in einer Spalte in der Mitte; den Fragebogen in einer Spalte von höchstens 46rem, ab Desktop in zwei Spalten, mit «Weiter» unten rechts in der Karte (Task 002/4.2) und beim Laden mit Beary in der Mitte der Karte über dem Text (Task 002/4.3); die Auswertung ebenso in einer Spalte, ab Desktop mit Checkliste und Übersicht links, die beim Scrollen stehen bleiben; die Checkliste auf allen Breiten in einer Spalte, die Adressen der Quellen nur im Druck; Links, Knöpfe, die Titel der Karten, die Zeilen der Belege und die Felder der Antworten mindestens 44 px hoch (Tasks 002/2.4 bis 002/2.7).

`HelpTests` prüft «Warum fragen wir das?» als Symbol mit Blase: Mit der Maus öffnet sie sich und bleibt, solange die Maus auf Symbol oder Blase steht; Klick, Tipp, Enter und Leertaste heften sie an; ein zweiter Klick, ein Tipp auf die Blase, ein Klick daneben und Escape schliessen sie; offen ist höchstens eine. Die Blase liegt über dem Inhalt, ohne dass sich die Karte ändert, bei Beträgen unter der Beschriftung über dem Eingabefeld; die Fläche zum Klicken misst 44 × 44 px, auch wo sie in das Feld darunter ragt, und in der Themenwahl steht sie direkt unter dem Feld des Themas, auch mit offenen Folgefragen. Nach einem Seitenwechsel ohne Neuladen wirkt die Hilfe weiter (Task 002/2.5).

`ThemeSwitchTests` prüft den Umschalter: die Gruppe auf 768 und 1280 px, den Knopf auf 320 und 390 px mit Name, Live-Region und Tastatur, die Wahl nach Reload, Seitenwechsel, im Fragebogen und in anderen Tabs, ohne Request und ohne Cookie. Er prüft auch, dass schon das erste Bild in der gewählten Darstellung erscheint, wenn `theme.js` langsam lädt, dass der Umschalter schon im ersten Bild mit der Wahl steht und `theme.js` danach nichts mehr an ihm ändert, dass der Druck mit «Dunkel» hell bleibt, dass ohne JavaScript der Umschalter fehlt, dass ohne Speicher die Wahl im Tab gilt und dass «Daten löschen» sie stehen lässt (Task 002/2.3).

Beim ersten Lauf lädt Playwright die Headless-Shell von Chromium ins Benutzerprofil (unter Windows `%LOCALAPPDATA%\ms-playwright`, rund 300 MB). Die Adresse des Stacks kommt aus `WEB_HOST_PORT` in `.env`; `TAXBEAR_BASE_URL` überschreibt sie. Die Ladezeitmessung (gedrosselt auf 10 Mbit/s, 100 ms Latenz und vierfach langsamere CPU) schreibt ihren Bericht nach `TestResults/e2e/ladezeit.md`. Er nennt die Zeit, bis der Fragebogen bedienbar ist, wann WebAssembly und die Kataloge geladen sind und wie lange es danach bis bedienbar dauert (Task 5.4b). Für das Ziel von 5 s zählt die lokale Messung im Wechsel mit `main`: abwechselnd `main` und den Branch bauen (`docker compose up -d --build`) und je einmal `LoadTimeTests` laufen lassen, A B A B. Die CI berichtet nur, weil ihre Werte für denselben Code stark schwanken (plan.md, Abschnitt 1, «Ladezeit»).

Den Largest Contentful Paint der Startseite misst Lighthouse im Mobilprofil, von Hand und nicht in der CI (Task 5.4). Gegen den laufenden Stack, mit installiertem Chrome und dem Port aus `WEB_HOST_PORT`:

```bash
npx lighthouse@13.8.0 http://127.0.0.1:8080/ --only-categories=performance --chrome-flags="--headless=new"
```

`npx` lädt Lighthouse von npm. Massgebend ist der Median aus drei Läufen; das Ergebnis steht in `plan.md`, Abschnitt 1, «Ladezeit».

## Quellen

Beträge, Grenzen und Bedingungen kommen aus offiziellen Quellen: Unterlagen der Steuerverwaltung des Kantons Bern und der Eidgenössischen Steuerverwaltung sowie Gesetzestexte. Das Register `catalog/<jahr>/sources.yaml` nennt je Quelle Titel, Fassung, URL, Abrufdatum, SHA-256 und, falls es einen gibt, einen Link ins Internet Archive.

Quellen ohne Jahr, etwa Kreisschreiben, Merkblätter oder TaxInfo-Seiten, stehen in jedem Register, für dessen Steuerjahr sie gelten. Für jedes neue Register werden sie neu abgerufen. Ist die Datei unverändert, übernimmt das Register des Folgejahrs den Eintrag mit Prüfsumme und Link ins Internet Archive, nur das Abrufdatum ist neu; das Archiv des Folgejahrs enthält dieselbe Datei. Das Register 2027 nennt noch das Abrufdatum aus dem Register 2026 und vermerkt den erneuten Abruf (Entscheidungsprotokoll vom 2026-12-16). `dotnet test` prüft, dass solche Kopien bis auf ein neueres Abrufdatum gleich bleiben und dass jede Quelle nach den Angaben zu ihrer Fassung im Steuerjahr gilt. `catalog validate` verlangt ein Abrufdatum ab dem Vorjahr des Steuerjahrs; das Register eines Steuerjahrs lässt sich deshalb frühestens am 1. Januar des Vorjahrs anlegen.

Die Dateien selbst liegen nicht im Repo, sondern im Ordner `TaxBear-quellen/<jahr>/` neben dem Repo, ein Ordner je Steuerjahr; jede Datei heisst wie die ID ihrer Quelle. So lässt sich das Archiv prüfen:

```bash
for jahr in 2026 2027; do (cd ../TaxBear-quellen/$jahr && sha256sum -c SHA256SUMS); done
```

`dotnet test` vergleicht Archiv und Register, wenn der Ordner vorhanden ist; sonst, etwa in der CI, gelten diese Tests als übersprungen. Liegt das Archiv anderswo, legt `TAXBEAR_SOURCES_DIR` den Ordner fest, der die Jahresordner enthält.

Im Jahresordner liegen nur Dateien aus dem Register. Ersetzt eine neue Datei eine archivierte, etwa die Bildschirmfotos von TaxMe-Online 2026 die von 2025, kommt die alte mit ihrer Prüfsumme nach `TaxBear-quellen/ersetzt/<jahr>/` und lässt sich dort ebenso prüfen.

TaxMe-Online ist eine Anwendung und keine Datei. Ihre Quelle (Art `anwendung`, z. B. `be-taxme-online-2026`) ist deshalb eine ZIP-Datei mit Bildschirmfotos der Seiten aus der öffentlichen Demoversion, mit erfundenen Daten, dazu ihren Prüfsummen (`SHA256SUMS.txt`) und einer Liste, welches Bild welchen Abzug belegt (`inhalt.md`). Die Quellenliste der App verlinkt die Demoversion; dort lassen sich die Pfade selbst ansehen.

## Katalog

Je Steuerjahr liegt der Katalog in `catalog/<jahr>/`: `catalog.yaml` (Status und Steuerhoheiten), `parameters.be.yaml` und `parameters.ch.yaml` (Beträge, Grenzen und Sätze), `deductions.yaml` (Angaben der Abzüge), `questions.yaml` (Fragen) und das Quellenregister `sources.yaml`. Parameter und Abzüge nennen ihre Quellen mit der ID aus dem Register des eigenen Steuerjahrs und der Fundstelle. Die JSON-Schemas in `catalog/schemas/` beschreiben die Dateien; Editoren mit YAML-Unterstützung (z. B. VS Code mit der Erweiterung «YAML» von Red Hat) prüfen damit schon beim Schreiben. Aufbau und Regeln: `plan.md`, Abschnitt 3.

Texte der Abzüge nennen Beträge, Prozentsätze, Fristen und Altersgrenzen nie als Zahl, sondern als Platzhalter für einen Parameter, z. B. `{be:fahrkosten.max}` für den Kanton oder `{ch:fahrkosten.max}` für den Bund. Die App setzt den Wert mit seiner Einheit ein; ein neues Steuerjahr braucht so nur neue Parameter. Bei einer Altersgrenze setzt die App nur die Zahl ein, damit der Text den Wortlaut der Quelle übernimmt, z. B. «das `{be:kinderdrittbetreuung.alter_unter}`. Altersjahr noch nicht vollendet»; darauf folgt immer ein Punkt oder «Jahre».

Texte für «Bitte prüfen» stehen beim Abzug unter `messages`. Texte für den Berechnungsweg stehen unter `calculations`; ihre Platzhalter `{name}` stehen für Werte, die die Regel liefert, z. B. `{kosten}` oder `{hoechstbetrag}`, und nicht für Parameter, weil derselbe Text für Kanton und Bund gilt. Ohne Beträge erklärt der Text `berechnungsweise`, wie gerechnet wird.

Den Ort in der Steuererklärung nennt ein Abzug unter `location`, mit dem Jahr der Wegleitung (`guide_year`). Den Ort in TaxMe-Online nennt er unter `taxme`: Pfad im Menü, auf Wunsch ein Abschnitt oder Feld auf der Seite (`detail`), das Jahr von TaxMe-Online (`taxme_year`), Quelle und Fundstelle. Beide Jahre sind das Steuerjahr oder, solange Wegleitung bzw. TaxMe-Online des Steuerjahrs fehlen, das Vorjahr; dann zeigt die App «gemäss Wegleitung <Jahr>» bzw. «gemäss TaxMe-Online <Jahr>» (AK-3.2). Ohne `taxme` zeigt die App den Abzug trotzdem, nur ohne Ort in TaxMe-Online.

`catalog validate` prüft alle Steuerjahre: Schema, Verweise auf Parameter und Quellen, Platzhalter in den Texten, Zielfelder und Bedingungen der Fragen gegen das Antwortmodell (Felder, Typen, Werte, Einheiten, Grenzen der Eingaben), nur Quellen aus dem Register des eigenen Steuerjahrs, die Jahre von Wegleitung und TaxMe-Online, für den Ort in TaxMe-Online eine Quelle der Art `anwendung`, für jede Steuerhoheit einer Angabe mindestens eine Quelle dieser Steuerhoheit, die Kennzeichnung `comparison` der Angaben, die nur für einen Teil der Steuerhoheiten gelten (Unterschied, einseitig oder gleichwertig; abzuege.md, Lesehilfe), das Register selbst und die Verifizierungen. Zum Ablauf der Fragen prüft er: Alle Fragen einer Karte gelten für den Haushalt oder für dieselbe Art von Eintrag (`repeat`), jede Karte hat Fragen, Bedingungen und Enden lesen nur Antworten früherer Fragen, Enden folgen auf eine Karte zum Haushalt und nennen eine Quelle aus dem Register, jede Regel, deren Abzug im Katalog des Jahres steht, bekommt für jedes ihrer Eingabefelder eine Frage, und jede Frage dient einer Regel, einer Bedingung oder einem Ende. Bei Fehlern nennt der Befehl Datei, Zeile und Stelle und endet mit Exitcode 1.

```bash
dotnet run --project src/TaxBear.Web -- catalog validate      # Katalog im Repo
docker compose run --rm --no-deps web catalog validate         # Katalog im Image
```

### Verifizieren

Die öffentliche App zeigt nur Abzüge, die mit allen ihren Parametern verifiziert sind (AK-6.2). Den Vermerk setzt nur Sandro nach eigener Prüfung. Ausnahme im Auftrag von Sandro: Einträge des Katalogs 2027 mit `by: ki-agent` hat ein KI-Agent geprüft (Entscheidungsprotokoll von Plan 001, 2026-12-25). So setzt Sandro einen Vermerk:

1. `dotnet run --project src/TaxBear.Web -- catalog fingerprint <jahr> <be|ch|deduction> <id>` ausführen, z. B. `catalog fingerprint 2026 be fahrkosten.max` für einen Parameter oder `catalog fingerprint 2026 deduction fahrkosten` für einen Abzug. Der Befehl zeigt die Quellen mit URL, Prüfsumme und Archivdatei, die geprüften Angaben und den Fingerprint.
2. Die Angaben mit der archivierten Quelle in `TaxBear-quellen/<jahr>/` vergleichen.
3. Stimmt alles, die vorgeschlagene Zeile `verified: { by: sandro, at: …, fingerprint: "…" }` anstelle von `verified: null` eintragen und `catalog validate` ausführen.

Ändert sich danach etwas am Eintrag oder an einer seiner Quellen im Register, verfällt die Verifizierung, und `catalog validate` meldet einen Fehler (AK-6.4). Kommentare, die Reihenfolge der Felder und die Schreibweise von Zahlen (`0.70` statt `0.7`) zählen nicht. Hat ein Eintrag Fehler, die nichts mit der Verifizierung zu tun haben, zeigt `catalog fingerprint` zuerst diese.

### Katalog-API

`web` prüft den Katalog beim Start wie `catalog validate`. Hat er Fehler, startet `web` nicht und nennt die Fehler im Log. Danach liefert die App:

- `GET /api/catalog`: die angebotenen Steuerjahre mit Status und Stand der Daten (jüngstes Verifizierungsdatum).
- `GET /api/catalog/<jahr>`: den Katalog eines angebotenen Steuerjahrs als JSON, mit Fragen, Abzügen, Parametern und den Quellen, auf die sie verweisen. Notizen, Verifizierungsvermerke und Angaben zur Archivierung bleiben auf dem Server. Für ein Steuerjahr, das nicht angeboten wird, kommt 404.

Angeboten wird ein Steuerjahr, sobald sein `catalog.yaml` den Status `published` hat und sein `questions.yaml` Fragekarten. Ein Steuerjahr ohne Fragekarten bietet die App nie an, auch im Demo-Modus nicht (Spec 002, AK-1.3). Ohne Demo-Modus liefert die API nur Abzüge, die mit allen ihren Parametern verifiziert sind, und nur verifizierte Parameter (AK-6.2). Solange beide Kataloge Entwürfe sind, bietet die App ohne Demo-Modus kein Steuerjahr an.

Der Demo-Modus zeigt alles, lokal wie auf dem Server (Spec 002): `TAXBEAR_SHOW_UNVERIFIED=true` in `.env` setzen und `web` neu starten (`docker compose up -d web`); bei `dotnet run` die Umgebungsvariable setzen. Dann liefert die API auch Entwürfe und Unverifiziertes; jeder Abzug und jeder Parameter trägt `verified`, und beim Start steht eine Warnung im Log. Jede Seite zeigt oben «Demo: Die Angaben sind noch nicht geprüft und können Fehler enthalten.», jede nicht verifizierte Ergebnis- und Tippkarte trägt «Nicht geprüft», und die gedruckte Checkliste nennt die Demo selbst. Jede Antwort von `web` trägt `X-Robots-Tag: noindex, nofollow`, damit Suchmaschinen die Demo nicht aufnehmen.

```bash
curl -s http://127.0.0.1:8080/api/catalog                     # angebotene Steuerjahre
curl -s --compressed http://127.0.0.1:8080/api/catalog/2026    # Katalog 2026, falls angeboten
```

Die Antworten entstehen beim Start einmal und liegen im Speicher, auch mit Brotli und gzip komprimiert. Der Browser fragt mit dem ETag jedes Mal nach und lädt einen Katalog nur neu, wenn er sich geändert hat. Ein geänderter Katalog gilt erst mit einem neuen Image.

## Feedback

In der Auswertung meldet «Fehler melden» einen Fehler zu einem Abzug oder Tipp, «Abzug fehlt» einen fehlenden Abzug. `POST /api/feedback` speichert nur Steuerjahr, Art (`wrong` oder `missing`), Abzug, Text und Zeitpunkt, keine IP-Adresse und keine Antworten aus dem Fragebogen. Gelesen werden die Meldungen nur per CLI im Container:

```bash
docker compose run --rm web feedback list                 # neue Meldungen, die älteste zuerst
docker compose run --rm web feedback list --all           # auch die erledigten
docker compose run --rm web feedback done <id> [<id> …]   # als erledigt markieren
```

Die IDs stehen in der Liste. Ist eine davon unbekannt, ändert `feedback done` nichts. Zeitpunkte stehen in UTC; Steuer- und Richtungszeichen im Text zeigt die CLI als `\uXXXX`. Einzelne Meldungen löscht der Betreiber vorerst per SQL, z. B. wenn eine Person das verlangt (Benutzer und Datenbank aus `POSTGRES_USER` und `POSTGRES_DB` in `.env`):

```bash
docker compose exec db psql -U taxbear -d taxbear -c "DELETE FROM feedback WHERE id = '<id>';"
```

In den Backups bleibt die Meldung danach höchstens 14 Tage (Abschnitt «Backup und Wiederherstellung»).

Die App begrenzt Anfragen je IP-Adresse (IPv6 je /64-Netz): an die Katalog-API 300 pro Minute, an `POST /api/feedback` 5 in 10 Minuten und an `POST /api/stats/event` 30 in 10 Minuten, dazu höchstens 100 gespeicherte Meldungen pro Stunde insgesamt. Darüber antwortet sie mit `429` und `Retry-After`. Die Werte stehen in `src/TaxBear.Web/Security/RateLimits.cs`; die IP-Adresse bleibt nur im Arbeitsspeicher. Hinter Caddy zählt die Adresse, die Caddy weitergibt (Abschnitt «Produktion»).

## Nutzungszahlen

TaxBear zählt je Tag, wie viele Fragebogen gestartet und wie viele abgeschlossen werden (AK-8.3). Dafür schickt der Browser je Fragebogen höchstens zwei Nachrichten an `POST /api/stats/event`: `{"event":"started"}` nach dem ersten «Weiter» und `{"event":"completed"}`, wenn die Person zum ersten Mal die Auswertung oder «Hier endet der Fragebogen» erreicht. Sie enthalten weder Steuerjahr noch Antworten, und der Browser schickt dabei kein Cookie mit. Der Server erhöht damit nur die Zähler des Tages in Schweizer Zeit. Gelesen werden die Zahlen nur per CLI im Container:

```bash
docker compose run --rm web stats list         # die letzten 30 Tage, der älteste zuerst, mit Total
docker compose run --rm web stats list --all   # alle Tage
```

Die E2E-Tests beantworten die Nachrichten im Browser selbst; nur der Datenschutztest lässt sie bis zum Server durch. Ein Lauf der E2E-Tests erhöht die Zähler deshalb um je 1, der CI-Schritt «Statistik per CLI» noch einmal um je 1.

## Fallbeispiele

Die Fallbeispiele liegen in `tests/cases/<jahr>/`, eine YAML-Datei je Fall: ein Profil mit den Antworten und je Regel die erwarteten Zeilen mit Begründung, Quelle und Fundstelle. Je Steuerjahr gibt es mindestens 30 Fälle, sobald keine Regel mehr als offen gilt (siehe unten): 32 für 2026 und 39 für 2027. Die erwarteten Werte kommen aus den Quellen des Jahres: Claude wählt die Profile und leitet die Werte her, Sandro prüft und bestätigt sie im Pull Request. Für 2027 hat Claude die Profile aus 2026 übernommen, Jahrgänge und Grenzfälle dem Steuerjahr angepasst (`plan.md`, Abschnitt 4; Task 2.13). `dotnet test` vergleicht die erwarteten Werte mit den Regeln und den Werten im Katalog des Repos, auch unverifizierten, und prüft die Abdeckung: Jede Regel braucht bei jeder Steuerhoheit, bei der es sie gibt, einen erfüllten und einen nicht erfüllten Fall. Regeln, deren Fälle noch fehlen, stehen in `tests/cases/<jahr>/coverage-pending.yaml`. Kann eine Regel bei einer Steuerhoheit nach den Quellen nie erfüllt oder nie nicht erfüllt sein, steht das mit Grund und Quellen in `tests/cases/<jahr>/coverage-exceptions.yaml`; deckt ein Fall die Seite doch ab, meldet `dotnet test`, dass die Ausnahme zu streichen ist. Aufbau und Regeln: `plan.md`, Abschnitt 4, «Fallbeispiele». Was `limit` und `deductible` in den Erwartungen bedeuten, legen die Konventionen K1 bis K5 im Entscheidungsprotokoll fest (Eintrag vom 2026-12-12).

Nach den Fragen zum Haushalt führt «Zur Auswertung» aus jedem Schritt zur Auswertung; offene Fragen gelten dort als «Weiss nicht», offene Beträge bleiben leer (Spec 002, AK-4.4). Ob das der Auswertung mit allen Antworten widerspricht, prüft `EarlyEvaluationTests`: für jedes Fallbeispiel an jeder Stelle, an der der Knopf steht, gegen die Antworten des Falls, gegen jede Antwort auf die nächste Frage und gegen jede einzelne Antwort auf jede offene Frage. Widerspruch heisst: Ein Abzug steht früh unter «Wahrscheinlich möglich» oder «Erhältst du automatisch» und später anders, ein Abzug kommt später neu dazu, ein Betrag, den sie früh in einer dieser beiden Gruppen nennt, ändert sich, oder ein Tipp fällt weg. Spätere Beträge bleiben auf beiden Seiten leer (Plan 002, Entscheidungsprotokoll vom 2026-12-21). Der Test rechnet auf allen Kernen, mit der Server-Speicherbereinigung (`ServerGarbageCollection` in `TaxBear.Domain.Tests.csproj`); lokal dauert er rund 30 bis 45 s.

```yaml
# yaml-language-server: $schema=../case.schema.json
title: "Angestellt, ledig"
profile:
  marital_status: single            # fehlendes Feld: nicht gefragt; unknown: weiss nicht
  persons:
    - employment: [employed_main]
expected:
  fahrkosten:                       # ID des Abzugs in deductions.yaml
    reason: "…"
    sources:
      - { source: be-abzuege-2026, locator: "Ziffer …" }
    lines:
      - { jurisdiction: be, tax_kind: income, scope: "person:1", status: likely, limit: … }
  saeule-3a:
    reason: "…"
    sources:
      - { source: ch-bvv3, locator: "Art. …" }
    lines: []
    tips:                           # erwartete Tipps fürs nächste Jahr, Schlüssel unter tips in deductions.yaml
      - { scope: "person:1", tip: einzahlen }
```

Die Felder und ihre Werte beschreibt `tests/cases/case.schema.json`; Editoren mit YAML-Unterstützung prüfen damit schon beim Schreiben. Die Datei entsteht aus dem Antwortmodell; ändert sich das Modell, meldet `dotnet test`, dass sie veraltet ist, und legt die neue Fassung im Ausgabeordner ab. Alle Felder mit Art, Werten, Einheit und Grenzen listet `tests/cases/README.md`, dazu eine Lesehilfe; auch diese Liste hält ein Test mit dem Antwortmodell gleich.

Der Lader prüft auch, ob die erwarteten Zeilen zu `deductions.yaml` passen: Steuerhoheit und Steuerart nur, wo es den Abzug gibt, sonst `not_offered`; `automatic` nur, wo der Abzug `automatic: true` hat; ein erwarteter Tipp nur mit einem Schlüssel, den der Abzug unter `tips` hat. Die Tipps vergleicht `dotnet test` genau: Eine Regel liefert die Tipps, die der Fall nennt, und keine anderen, auch bei Regeln, die der Fall nicht aufführt. Jeder Tipp im Katalog braucht mindestens einen Fall, der ihn erwartet, ausser seine Regel steht noch in `coverage-pending.yaml`. Erwartungen zu Regeln, die es noch nicht gibt, prüft `dotnet test` nur auf das Format; die Werte prüft die Regel, sobald es sie gibt.

Jede Regel hat zudem eigene Tests in `tests/TaxBear.Domain.Tests/Rules/`. Sie rechnen mit erfundenen Parameterwerten, aber mit den Texten des Katalogs im Repo, und prüfen bei jeder Auswertung den Vertrag der Regeln und ihre Eingabefelder. So decken sie auch Sonderfälle wie «weiss nicht» ab, für die es kein Fallbeispiel gibt.

Eigenschaftstests in `tests/TaxBear.Domain.Tests/Properties/` werten jede Regel mit 1000 Zufallsprofilen je Steuerjahr und den Werten im Katalog des Repos aus. Die Profile entstehen mit festem Startwert aus dem Antwortmodell: Jedes Feld ist zufällig «nicht gefragt», «weiss nicht» oder ein Wert in seinen Grenzen, Beträge liegen oft genau auf einem Parameterwert oder 1 daneben. Jede Regel muss für jedes Profil den Vertrag einhalten, z. B. kein abziehbarer Betrag über dem Höchstbetrag und keine Zeile ohne Quelle mit Fundstelle, und darf keinen Fehler werfen. Schlägt ein Profil fehl, nennt die Meldung den Startwert und das Profil. Ein weiterer Test prüft, dass jede Regel im Katalog Quellen mit Fundstelle hat, auch für ihre Parameter (Entscheidungsprotokoll vom 2026-12-13).

Tests in `tests/TaxBear.Domain.Tests/Questionnaire/` gehen jeden Fall durch die Fragen des Katalogs im Repo, so wie der Fragebogen sie zeigt (`QuestionFlow`): Kein Fall endet vorzeitig, jede Antwort, die der Fragebogen übernimmt, passt zu ihrer sichtbaren Frage, und mit den übernommenen Antworten liefern alle Regeln dieselbe Auswertung wie mit dem ganzen Fall. Für den Referenzfall und die Personas zählen sie die Fragekarten nach AK-2.4: höchstens 12 bzw. 25, mit der Karte zum Steuerjahr und ohne Beträge (Entscheidungsprotokoll vom 2026-12-14). Ein Komponententest in `tests/TaxBear.Web.Tests/Questionnaire/CaseDriveTests.cs` geht jeden Fall zudem über die Bedienelemente der Seite `/fragebogen` durch und vergleicht die Ergebnisse aller Regeln mit denen des ganzen Falls; dafür beantworten die Fälle jede Frage, die eine Antwort verlangt (`tests/cases/README.md`). Danach vergleicht er die Gruppen, Karten und Spalten der Auswertung auf der Seite mit der Auswertung des Falls. Tests in `tests/TaxBear.Domain.Tests/Evaluation/` prüfen, dass jede erwartete Zeile jedes Falls auf einer Karte in der richtigen Gruppe steht und jede offene Antwort zu einer sichtbaren Frage führt.

## Neues Steuerjahr

So kommt ein Steuerjahr dazu, z. B. 2028 neben 2026 und 2027. Die Schritte sind Tasks in `tasks.md`, für 2027 die Tasks 1.1b und 1.10 (Register), 1.11a und 1.11b (Katalog), 2.12 (Regeln), 2.13 (Fallbeispiele), 7.4 (Veröffentlichen) sowie 7.1 und 7.5 (Wegleitungen), 7.6b und 7.6c (TaxMe-Online). Pull Requests, die Quellen, Parameter oder Regeln ändern, tragen das Label `fachlich`. Ein Probelauf mit dem Katalog 2027 hat den Ablauf geprüft (Task 7.3).

1. **Register und Archiv:** `catalog/<jahr>/sources.yaml` und `TaxBear-quellen/<jahr>/` mit `SHA256SUMS` anlegen, frühestens am 1. Januar des Vorjahrs (siehe «Quellen»).
   - Quellen mit Jahr in der Fassung für das neue Steuerjahr, z. B. die Übersicht der Abzüge von TaxInfo, die Beträge des BSV und das Rundschreiben der ESTV zur kalten Progression.
   - Gesetze und Verordnungen in der Fassung, die im Steuerjahr gilt; gelten in einem Jahr zwei Fassungen, beide (wie die BVV 3 im Jahr 2027).
   - Quellen ohne Jahr neu abrufen und die Prüfsumme vergleichen. Ist die Datei gleich, den Eintrag des Vorjahrs mit neuem Abrufdatum übernehmen; sonst einen neuen Eintrag mit der neuen Fassung anlegen. Was im neuen Jahr nicht mehr gilt, kommt nicht ins Register (wie das Kreisschreiben Nr. 11 ab 2027).
   - Fehlt die Wegleitung des neuen Jahres, kommt die des Vorjahrs als vorläufige Quelle für den Ort in der Steuererklärung dazu (AK-3.2).
   - Für den Ort in TaxMe-Online Bildschirmfotos aus der Demoversion von TaxMe-Online des neuen Jahres oder, solange sie fehlt, des Vorjahrs, als ZIP-Datei (siehe «Quellen»).
2. **Änderungen ermitteln:** Gesetze, Verordnungen, Kreisschreiben und die Übersichten der Abzüge beider Jahre vergleichen. Das Ergebnis steht in `plan.md` in einem Abschnitt «Katalog Steuerjahr <jahr>» (Muster: Abschnitt 4b) und in `abzuege.md` je Abzug unter «<jahr>:».
3. **Katalog übernehmen:** Die Dateien des Vorjahrs ausser `sources.yaml` kopieren; in `catalog.yaml` `tax_year` und `status: draft` setzen und `published_on` entfernen. Dann:
   - Jeden Parameter mit einer Quelle aus dem neuen Register neu erfassen. Fehlt die Quelle, bleibt `value: null`, nie der Wert des Vorjahrs; `source` und `locator` sind trotzdem Pflicht und zeigen dann, wo der Wert im Vorjahr steht. Eine Wegleitung des Vorjahrs, die es dafür braucht, kommt mit einem Vermerk ins Register (für 2027 die Wegleitung 2a 2026 der ESTV). Ein Test hält die Änderungen gegenüber dem Vorjahr und die leeren Werte fest (Muster: `Catalog2027Tests`).
   - Die Quellen der Abzüge und Fragen auf das neue Register umstellen, z. B. `be-abzuege-2026` auf `be-taxinfo-ueberblick-abzuege-2027` oder `ch-ks-11` auf `ch-ks-11a`, und die Fundstellen prüfen. Jede Angabe, die sich auf eine Wegleitung des Vorjahrs stützt, an den neuen Quellen prüfen: Der Text bleibt, wo eine sie trägt; sonst kürzen oder weglassen und die Liste für den Abgleich mit der neuen Wegleitung in `abzuege.md` führen (für 2027 Abschnitt O). Den Ort in der Steuererklärung aus der Wegleitung des neuen Jahres oder, solange sie fehlt, des Vorjahrs übernehmen (`guide_year`); ältere Wegleitungen sind keine Quelle mehr. Ebenso den Ort in TaxMe-Online (`taxme_year`); gibt es Bildschirmfotos keines der beiden Jahre, entfällt das Feld `taxme`, bis sie vorliegen.
   - Jede Verifizierung auf `verified: null` setzen. Der Fingerprint enthält das Steuerjahr; kopierte Vermerke sind ungültig.
   - Texte und Vermerke, die das Jahr nennen, anpassen, z. B. die Frage «Wohnst du bzw. wohnt ihr Ende 2026 im Kanton Bern?». Das prüft kein Test.
   - Ändert sich mehr als ein Betrag, etwa eine Bedingung, braucht die Regel eine Anpassung. Sie richtet sich nach dem Katalog des Jahres, nie nach einer Jahreszahl: Was es nur in einem Teil der Jahre gibt, weist sie als `Variants` aus, erkannt an einem Parameter des Abzugs, oder sie prüft, ob der Abzug eine Meldung führt (`plan.md`, Abschnitt 3, «Regeln»). Fallbeispiele für geänderte Regeln kommen gleich mit.
   - `catalog validate` meldet Quellen, die im neuen Register fehlen, Quellen, deren Eintrag eine Steuerhoheit nicht nennt, für die der Katalog sie nutzt, ein `guide_year` oder `taxme_year` ausser dem Steuerjahr und dem Vorjahr und kopierte Verifizierungen.
4. **Fallbeispiele:** `tests/cases/<jahr>/coverage-pending.yaml` nennt zuerst alle Regeln; solange eine Regel dort steht, verlangt `dotnet test` für sie und ihre Tipps keinen Fall. Die übrigen Fälle kommen dann zusammen, insgesamt mindestens 30: die Profile des Vorjahrs übernehmen und die erwarteten Werte aus den neuen Quellen herleiten; Sandro bestätigt sie im Pull Request (`plan.md`, Abschnitt 4, «Fallbeispiele»). `birth_year` und `reference_age_year` um ein Jahr verschieben, sonst ist jede Person ein Jahr älter; Grenzfälle auf die neuen Beträge setzen. Ausnahmen der Abdeckung stehen mit Quellen des neuen Jahres in `coverage-exceptions.yaml`. Jede abgedeckte Regel verlässt die Liste.
5. **Tests nachführen:** Tests, die den Stand der Kataloge im Repo festhalten, passt derselbe Pull Request an: die Liste der Steuerjahre in `RepositoryCatalogTests`, die Wahl des Steuerjahrs in `FragebogenTests` und die angebotenen Steuerjahre in `RepositoryPreloadTests` (alle Kataloge sind Entwürfe). Komponenten- und E2E-Tests mit Fällen und Drehbüchern laufen mit 2026 (`RepositoryCatalogs.TaxYear` und `Questionnaire.TaxYear`). Bietet der Stack zwei Steuerjahre an, spielt `SecondTaxYear` in den E2E-Tests kein zweites ein, und `TaxYearTests` überspringt den Test mit einem Steuerjahr.
6. **Verifizieren und veröffentlichen:** Sandro verifiziert Parameter und Abzüge (siehe «Verifizieren»). Danach in `catalog.yaml` `status: published` und `published_on` setzen. Die App bietet das Jahr dann von selbst an, ohne Einstellung in `.env`, und zeigt die verifizierten Abzüge.
7. **Wegleitung und TaxMe-Online des Jahres abgleichen,** sobald sie erscheinen: Ort in der Steuererklärung, Bedingungen und Belege, dazu der Ort in TaxMe-Online mit neuen Bildschirmfotos. Ändert sich eine Angabe, verfällt ihre Verifizierung. Ersetzte Archivdateien kommen nach `TaxBear-quellen/ersetzt/<jahr>/` (siehe «Quellen»).
8. **Doku nachführen:** «Stand» und die Prüfung des Archivs unter «Quellen» in diesem README, dazu `spec.md`, `plan.md` und `CLAUDE.md`.

Wann ein älteres Steuerjahr aus dem Angebot fällt, ist offen (`spec.md`, «Offene Fragen»).

## CI

GitHub Actions (`.github/workflows/ci.yml`) prüft jeden Pull Request auf `main` und jeden Push auf `main`; manuell lässt sich die CI unter «Actions» starten. Beide Jobs sind Pflicht für `main`:

- **Build und Tests:** Build ohne Warnungen, `dotnet format` für die Solution und `tests/TaxBear.E2E`, `catalog validate`, `dotnet test` mit den Datenbanktests über Testcontainers.
- **Docker-Stack:** `.env` aus `.env.example` mit zufälligem Passwort im Demo-Modus (`TAXBEAR_SHOW_UNVERIFIED=true`, bis ein Katalog veröffentlicht ist), Images bauen, `catalog validate` gegen das Image, Stack starten und warten, bis `db` und `web` healthy sind, danach die E2E-Tests: Personas, Datenschutz, Wahl des Steuerjahrs, Feedback, Sicherheit, Barrierefreiheit, Darstellung, Zustand, Tastatur und Demo-Modus. Den Bericht der axe-Prüfung zeigt die Zusammenfassung des Laufs; die Bildschirmfotos aller Seiten und Zustände stehen im Artefakt `bilder`. Der Schritt «Feedback per CLI» schickt eine Meldung mit curl, liest sie mit `feedback list` und markiert sie mit `feedback done` als erledigt. Der Schritt «Statistik per CLI» schickt je eine Nachricht `started` und `completed` mit curl und prüft mit `stats list --all`, dass beide Totale um 1 steigen. Die Ladezeitmessung läuft mit, bricht die CI aber nicht ab; ihr Bericht steht in der Zusammenfassung des Laufs und als Artefakt `ladezeit`. Zum Schluss startet der Job den Produktions-Stack mit Caddy, wie auf dem Server über `COMPOSE_FILE` in `.env`, mit `taxbear.localhost` und dem internen Zertifikat von Caddy. Der Schritt «Produktions-Stack prüfen» prüft HTTPS mit HSTS und CSP ohne `Server` und `Via`, die Umleitung von HTTP und die Demo mit `TAXBEAR_SHOW_UNVERIFIED=true` aus `.env`: den Hinweis auf der Startseite und der Seite «nicht gefunden», `X-Robots-Tag` auf Seiten, API und Fehlern, den Entwurf 2026 in der Katalog-API und kein Steuerjahr ohne Fragekarten. Dazu prüft er, dass ein gefälschtes `X-Forwarded-For` das Rate-Limiting nicht umgeht, dass `web`, `db` und `backup` das Internet nicht erreichen und dass nach einem 502 und einem Fehler im TLS-Handshake weder Client-Adresse noch User-Agent noch `X-Forwarded-For` in den Logs stehen. Der Schritt «Backup und Wiederherstellung prüfen» nutzt die Befehle aus dem Abschnitt «Backup und Wiederherstellung». Er prüft das Backup beim Start und von Hand, die Rechte, die Zeitzone, die Aufbewahrung und den Healthcheck. Dazu kommt, dass `restore` abbricht, solange `web` läuft, und dass ein beschädigtes Backup oder ein Fehler beim Einspielen die Datenbank nicht ändert. Wiederhergestellt wird einmal über eine geänderte Datenbank und einmal nach `docker compose down -v` aus einem hineinkopierten Backup; danach sind die Meldung und die Nutzungszahlen aus dem Backup wieder da.

Die Actions sind per Commit-SHA fixiert. Dependabot schlägt einmal im Monat in einem Pull Request Updates dafür vor.

## Arbeitsweise

TaxBear entsteht nach Spec-driven Development. Die Quelle der Wahrheit liegt in den Specs unter `specs/`, je Spec mit `spec.md` (Was und Warum), `plan.md` (Wie) und `tasks.md` (Umsetzungsschritte):

- `specs/001-taxbear-np-bern/`: Version 1 für natürliche Personen im Kanton Bern, dazu `abzuege.md` (Angaben je Abzug aus den Quellen) und `usability-test.md` (Ablauf des Usability-Tests). Der Katalog 2026 ist mit der Wegleitung 2026 abgeglichen (Task 7.1) und verifiziert (Task 7.1d).
- `specs/002-redesign-demo/`: Redesign, Umschalter für hell und dunkel, Demo-Modus auf dem Server und Fragebogen Schritt für Schritt (US-4, ab Version 0.2). Sie ist seit dem 22. Dezember 2026 umgesetzt.

Aktiv ist Spec 001. Als Nächstes korrigiert Task 7.4b die zwei Befunde aus der Prüfung des Katalogs 2027 durch einen KI-Agenten (Task 7.4a), dann folgt nach einer Prüfung der neuen und geänderten Werte durch eine Person Task 7.4; Task 6.4b braucht Testpersonen, Task 7.5 die Wegleitung 2027. Vor der Veröffentlichung des Katalogs 2026 (Task 7.1b) steht der Abgleich mit TaxMe-Online 2026 an, sobald die Steuerverwaltung es verlinkt (Task 7.6c). Tasknummern ohne Spec meinen in diesem README Spec 001. Die Arbeitsregeln für Claude Code stehen in `CLAUDE.md`.

Jeder Task läuft gleich ab; in Claude Code startet ihn `/next-task` (`.claude/commands/next-task.md`):

1. Claude legt einen Branch `task/<spec>-<nr>-<kurzname>` an, z. B. `task/002-1.1-demo`, fasst den Task mit den betroffenen Akzeptanzkriterien zusammen und nennt bei steuerlichem Inhalt die Quellen mit Fundstellen.
2. Claude schlägt einen Plan vor. Sandro gibt ihn frei und entscheidet offene Fragen.
3. Claude setzt den Task mit Tests um, prüft Build, Format, Tests, Katalog und Docker-Stack, hakt ihn in `tasks.md` ab und eröffnet einen Pull Request, bei Regeln, Parametern oder Quellen mit dem Label `fachlich`.
4. Sandro mergt den Pull Request nach grüner CI.

Weicht ein Task vom Plan ab, steht das zuerst im Entscheidungsprotokoll der `plan.md` seiner Spec, mit Datum, Entscheidung und Grund. Ideen für später sammelt `spec.md` unter «Offene Fragen». Werte und Angaben aus offiziellen Quellen erfasst Claude; verifiziert werden sie nur von Sandro (Abschnitt «Verifizieren»).

## Lizenz

MIT, siehe `LICENSE`.
