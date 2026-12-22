# Usability-Test (Tasks 6.4 und 6.4b)

Leitfaden für den Usability-Test von TaxBear. Der Test misst das Qualitätsziel «Dauer» aus spec.md, Abschnitt 6: Ohne Beträge brauchen die Personen im Median weniger als 5 Minuten, im Test mit mindestens 3 Personen. Er zeigt ausserdem, wo Personen im Fragebogen und in der Auswertung zögern, Fehler machen oder etwas falsch verstehen. Die Entscheide dazu stehen im Entscheidungsprotokoll von plan.md vom 2026-12-16.

Sandro leitet die Sitzungen. Claude wertet die Protokolle aus, erstellt die Issues und trägt die Ergebnisse ein (Task 6.4b).

## Ziele

1. Die Zeit für den Fragebogen ohne Beträge messen (Aufgabe 1).
2. Stellen finden, an denen Personen zögern, Fehler machen oder etwas falsch verstehen (Aufgaben 1 bis 5).
3. Prüfen, ob klar ist, dass TaxBear keine Steuerberatung und kein offizielles Angebot ist (CLAUDE.md, «Leitplanken»; Nachfragen 4 und 5).

Die fachliche Richtigkeit prüft der Test nicht. Die Angaben sind Entwürfe; sie prüft Sandro mit den Quellen und, falls möglich, eine Fachperson (Task 7.1b).

## Teilnehmende

- Mindestens 3, besser 5 Personen; niemand, der an TaxBear mitgearbeitet hat.
- Gemischt nach Erwerb: angestellt, selbständig, in Rente oder nicht erwerbstätig.
- Mindestens eine Person, die verheiratet ist oder Kinder hat, und mindestens eine, die ihre Steuererklärung selten oder nie selbst ausfüllt.
- Der Fragebogen endet schon bei der Karte «Steuerpflicht» für Personen ohne Wohnsitz im Kanton Bern, für Personen, die nur während eines Teils des Jahres 2026 steuerpflichtig sind, und für quellenbesteuerte Personen ohne nachträgliche ordentliche Veranlagung. Wer nicht im Kanton Bern wohnt, gibt deshalb einen Wohnsitz im Kanton Bern an und beantwortet den Rest für die eigene Situation.

## Vorbereitung

1. Den lokalen Stack auf Sandros Laptop mit Entwürfen starten; dafür steht in `.env` `TAXBEAR_SHOW_UNVERIFIED=true`:

   ```bash
   docker compose up -d --build
   docker compose ps      # db und web healthy
   ```

   TaxBear läuft dann unter `http://127.0.0.1:8081` (Port aus `WEB_HOST_PORT`). Jede Seite zeigt oben «Demo: Die Angaben sind noch nicht geprüft und können Fehler enthalten.»
2. Bereitlegen: eine Stoppuhr, die fünf Aufgaben auf je einem Zettel (Wortlaut unten) und für jede Person eine Protokollvorlage.
3. Vor jeder Sitzung ein neues privates Fenster öffnen (InPrivate bzw. Inkognito) mit `http://127.0.0.1:8081`: nur dieser Tab, Zoom 100 %, Benachrichtigungen aus.

## Ablauf einer Sitzung

Eine Sitzung dauert etwa 30 Minuten:

1. Begrüssung (5 Minuten): den Text unten vorlesen und das Einverständnis einholen.
2. Aufgabe 1 mit Zeitmessung (etwa 10 Minuten).
3. Aufgaben 2 bis 5 (etwa 10 Minuten).
4. Nachfragen (5 Minuten).
5. Danach alle privaten Fenster schliessen. So verschwinden die Antworten, auch wenn die Person «Fortschritt auf diesem Gerät speichern» gewählt hat.

### Begrüssung

Zum Vorlesen:

> Danke, dass du mitmachst. Wir testen TaxBear, nicht dich: Wenn etwas nicht klappt, liegt es an TaxBear.
>
> Bitte sag laut, was du denkst, was du suchst und was dich überrascht. Ich helfe nur, wenn du nicht mehr weiterkommst. Bei der ersten Aufgabe messe ich die Zeit; nimm dir trotzdem die Zeit, die du brauchst.
>
> Beantworte die Fragen für deine eigene Situation. Was du nicht zeigen möchtest, darfst du erfinden. Deine Antworten bleiben in diesem Browserfenster und verschwinden, wenn ich es schliesse. Ich notiere keine Antworten und mache keine Aufnahmen.
>
> TaxBear ist noch nicht fertig geprüft. Die Hinweise «Demo», «Entwurf», «Nicht geprüft» und «[Wert fehlt]» kannst du übergehen. Verwende die Ergebnisse aber nicht für deine Steuererklärung.
>
> Du kannst jederzeit aufhören. Ist das für dich in Ordnung?

### Während der Sitzung

- Nichts erklären und nichts zeigen. Neutral nachfragen, z. B. «Was denkst du gerade?» oder «Was erwartest du hier?».
- Nur helfen, wenn die Person nicht mehr weiterkommt, und die Hilfe im Protokoll vermerken.
- Notieren, wo die Person zögert, nachfragt, «Warum fragen wir das?» öffnet, «Weiss nicht» wählt, zurückgeht oder eine Fehlermeldung erhält; dazu den Titel der Karte oder die Stelle in der Auswertung.

## Aufgaben

Die Person erhält jede Aufgabe auf einem eigenen Zettel und liest sie vor.

### Aufgabe 1: Fragebogen, mit Zeitmessung

> Du möchtest wissen, welche Steuerabzüge für dich in Frage kommen. Beantworte die Fragen für deine Situation im Jahr 2026. Lass die Felder für Beträge in Franken leer.

- Die Sitzung beginnt auf der Startseite; den Weg zum Fragebogen («Zum Fragebogen») findet die Person selbst.
- Die Stoppuhr läuft ab der Karte «Steuerjahr», also nach dem Laden, bis die Überschrift «Deine Auswertung» erscheint. Die Ladezeit zählt nicht; für sie gilt ein eigenes Ziel (spec.md, Abschnitt 6, «Performance»).
- Felder für Beträge haben vor dem Eingabefeld die Einheit «CHF»; sie bleiben leer. Andere Zahlen, z. B. Kilometer, Arbeitstage oder die Anzahl Kinder, gehören zu den Fragen; die Person darf sie schätzen.
- Erscheint «Hier endet der Fragebogen», zählt die Zeit nicht für den Median. Die Karte notieren; war es ein Versehen, mit «Zurück» weitermachen.

### Aufgabe 2: Ort und Belege

> Wähle in deiner Auswertung einen Abzug. Wo trägst du ihn in der Steuererklärung ein, und welche Belege brauchst du dafür?

- Gelöst, wenn die Person bei einem Abzug «Bedingungen, Belege und Quellen» öffnet und den «Ort in der Steuererklärung» und die «Belege» nennt.
- Beobachten: Versteht die Person «Kanton» und «Bund», die «Ziffer in der Veranlagungsverfügung» und den Vermerk «gemäss Wegleitung 2025»? Versteht sie den Unterschied zwischen «Wahrscheinlich möglich», «Bitte prüfen» und «Erhältst du automatisch»?

### Aufgabe 3: Betrag ergänzen

> Ergänze bei einem Abzug einen Betrag – ein ausgedachter genügt – und schau, was sich in der Auswertung ändert.

- Gelöst, wenn die Person über «Ändern» bei «Deine Antworten» zur Karte kommt, einen Betrag einträgt, mit «Zur Auswertung» oder «Weiter» zurückkehrt und beim Abzug «Abziehbar» oder «Berechnung» findet.
- Nicht jeder Abzug fragt nach einem Betrag. Wählt die Person einen ohne, notieren, wie sie damit umgeht.

### Aufgabe 4: Fehlenden Abzug melden

> Dir fällt ein Abzug ein, der in der Liste fehlt. Melde ihn TaxBear.

- Gelöst, wenn die Person unter «Fehlt ein Abzug?» mit «Abzug fehlt» eine Meldung schreibt und «Danke! Deine Meldung ist gespeichert.» erscheint.
- Die Meldung landet in der lokalen Datenbank auf Sandros Laptop, nicht auf dem Server.

### Aufgabe 5: Liste aufbewahren

> Du möchtest deine Liste später wieder ansehen, z. B. wenn du deine Steuererklärung ausfüllst. Wie machst du das?

- Gelöst mit «Checkliste zum Drucken» und «Drucken oder als PDF speichern» oder mit «Fortschritt auf diesem Gerät speichern». Beides zählt; notieren, welchen Weg die Person nimmt.
- Das Druckfenster darf sie abbrechen; gedruckt werden muss nichts.

## Nachfragen

1. «Was war unklar oder schwierig?»
2. «Gab es eine Frage, die du nicht beantworten konntest oder wolltest?»
3. «Hast du in der Auswertung etwas vermisst oder nicht verstanden?»
4. «Was macht TaxBear, und was macht es nicht?» Erwartet: TaxBear zeigt Abzüge, die in Frage kommen; es ist keine Steuerberatung und füllt keine Steuererklärung aus.
5. «Wer, denkst du, bietet TaxBear an?» Erwartet: kein offizielles Angebot des Kantons oder der Steuerverwaltung.
6. «Würdest du TaxBear für deine nächste Steuererklärung nutzen? Warum, oder warum nicht?»

## Datenschutz

- Keine Antworten aus dem Fragebogen, keine Beträge, keine Namen und keine anderen persönlichen Angaben notieren. Zum Profil nur die groben Angaben aus der Vorlage.
- Keine Aufnahmen von Bild, Ton oder Bildschirm.
- Die Personen heissen P1, P2, P3 usw.; wer welche Nummer hat, wird nirgends festgehalten.
- Die Protokolle behält Sandro. Claude erhält nur eine Abschrift ohne persönliche Angaben; in dieses Dokument und in die Issues kommt nichts, was auf eine Person schliessen lässt.
- Nach der letzten Sitzung die Meldungen aus Aufgabe 4 mit `docker compose run --rm web feedback list` lesen und ohne persönliche Angaben abschreiben. Danach die lokale Datenbank leeren: `docker compose down -v`, dann `docker compose up -d`. Das löscht alle lokalen Meldungen und Tageszähler.

## Protokollvorlage

Für jede Person eine Kopie:

```text
P__   Datum:

Profil (zutreffendes stehen lassen)
  Erwerb: angestellt / selbständig / in Rente / nicht erwerbstätig
  verheiratet oder in eingetragener Partnerschaft: ja / nein
  Kinder: ja / nein
  füllt die Steuererklärung selbst aus: jedes Jahr / selten / nie
Gerät und Browser:

Aufgabe 1   Zeit: __ Min. __ Sek.
  Ende: «Deine Auswertung» / «Hier endet der Fragebogen» bei der Karte:
  Beobachtungen (Karte oder Stelle – was geschah – Schweregrad):
  -
Aufgabe 2   ohne Hilfe / mit Hilfe / nicht gelöst
  Beobachtungen:
Aufgabe 3   ohne Hilfe / mit Hilfe / nicht gelöst
  Beobachtungen:
Aufgabe 4   ohne Hilfe / mit Hilfe / nicht gelöst
  Beobachtungen:
Aufgabe 5   Checkliste / Speichern auf dem Gerät / anderer Weg / nicht gelöst
  Beobachtungen:

Nachfragen
  1.
  2.
  3.
  4.
  5.
  6.
Zitate (ohne persönliche Angaben):
```

## Schweregrade

- **hoch:** Die Person kommt nicht weiter, gibt auf oder versteht etwas so falsch, dass es ihr bei der Steuererklärung schaden könnte, z. B. hält sie einen Abzug unter «Bitte prüfen» für sicher.
- **mittel:** Die Person zögert deutlich, braucht einen zweiten Anlauf oder fragt nach.
- **tief:** eine Kleinigkeit, z. B. ein Wort, ein Abstand oder ein Tippfehler.

## Auswertung

In Task 6.4b:

1. Sandro schickt Claude die Abschriften der Protokolle und der Meldungen.
2. Claude berechnet den Median der Zeiten aus Aufgabe 1, nur aus den Personen, die «Deine Auswertung» erreicht haben. Gleiche Beobachtungen fasst Claude zusammen und schlägt je Erkenntnis ein Issue vor: Titel, betroffene Stelle, was geschah, wie viele Personen, Schweregrad und ein Vorschlag.
3. Sandro gibt die Liste frei. Claude legt das Label `usability` an und erstellt die Issues.
4. Claude trägt die Ergebnisse im nächsten Abschnitt ein und hakt Task 6.4b ab.

## Vorstufe: simulierter Test

Am 22. Dezember 2026 haben drei KI-Agenten die fünf Aufgaben und die Nachfragen als erfundene Personen durchgespielt: angestellt mit Familie auf dem Smartphone, selbständig mit Tastatur, in Rente mit 150 % Vergrösserung. Alle erreichten «Deine Auswertung»; Aufgabe 3 löste eine der drei nicht. Claude hat die wichtigen Beobachtungen nachgeprüft, daraus sind die Issues #79 bis #91 entstanden (Label `usability`).

Das ersetzt den Test mit Personen nicht: Zeiten lassen sich so nicht messen, und Agenten zögern und ermüden anders als Menschen. Task 6.4b bleibt deshalb offen.

## Ergebnisse

Folgen in Task 6.4b.

| Person | Erwerb | Zeit Aufgabe 1 | «Deine Auswertung» erreicht |
|---|---|---|---|
| P1 | | | |
| P2 | | | |
| P3 | | | |

Median: (Ziel unter 5 Minuten)

Issues:

## Grenzen

- Nur am Laptop: Ein echtes Smartphone fehlt, weil der lokale Stack nur auf 127.0.0.1 hört (CLAUDE.md, «Docker»). Die Ansicht mit 390 px Breite prüfen die automatischen Tests mit axe. Ein Test auf dem Smartphone ist möglich, sobald ein Katalog veröffentlicht ist.
- Entwürfe: Werte und Texte sind nicht verifiziert. Wo die Wegleitung 2026 noch fehlt, steht «[Wert fehlt]» (Task 7.1). Der Test prüft Bedienung und Verständlichkeit, nicht die fachliche Richtigkeit.
- Wenige Personen: Der Test findet grobe Probleme; eine Statistik liefert er nicht.
