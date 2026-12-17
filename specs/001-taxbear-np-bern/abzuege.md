# Abzüge: Angaben je Abzug

Spec 001 · Natürliche Personen Kanton Bern · Stand 2026-12-16

Diese Datei hält je Abzug fest, was die Quellen sagen: Ort in der Steuererklärung, Ziffer der Veranlagungsverfügung, Bedingungen, Belege, Bezug und Steuerart, getrennt nach Kanton (Kantons- und Gemeindesteuern) und Bund (direkte Bundessteuer). Sie ist die Arbeitsgrundlage für das Katalogformat (Task 1.5) und für die Parameter und Abzugsangaben (Tasks 1.6 bis 1.8). Entscheid für die eigene Datei: plan.md, Entscheidungsprotokoll vom 2026-12-10.

| Teil | Task | Stand |
|---|---|---|
| Erwerb und Allgemeines | 1.2 | erfasst |
| Familie | 1.3 | erfasst |
| Selbständige | 1.4 | erfasst |
| Grundstücke im Privatvermögen | 7.7 | erfasst |

Katalog 2026: Die Einträge der Abschnitte A bis H (Task 1.6), I bis K (Task 1.7) sowie L und «Beiträge an die 2. Säule, die nicht im Lohnausweis stehen» (Task 1.8) und M (Task 7.7) stehen mit Parametern, Texten und Quellen in `catalog/2026/`, noch nicht verifiziert; Abschnitt I steht als Bedingungen bei den Abzügen, die er betrifft. Werte, die für 2026 nur die Wegleitung 2025 nennt, bleiben bis zur Wegleitung 2026 leer: vier bei den Berufskosten (Task 1.6) sowie der Stichtag für den ersten Geschäftsabschluss und die Umsatzgrenze für die vereinfachte Buchhaltung (Task 1.8; Entscheidungsprotokoll vom 2026-12-11). Die Checkliste Geschäftsaufwand fehlt deshalb bis dahin in der öffentlichen App. Angaben, die nur für eine Steuerhoheit gelten, sind im Katalog als Unterschied, einseitig oder gleichwertig gekennzeichnet (Task 1.8c; Lesehilfe).

Grundsätze:

- Keine Beträge, Prozentsätze, Grenzwerte, Altersgrenzen oder Fristen. Die Werte erfasst Task 1.6 mit Quelle, Fundstelle und Prüfsumme in den Parameterdateien. Hier stehen nur die vorgesehenen Namen der Parameter; das Format legt Task 1.5 fest.
- Nichts in dieser Datei ist verifiziert. Verifiziert wird im Katalog, je Abzug und Parameter, durch Sandro (plan.md, Abschnitt 3).
- Grundlage ist das Steuerjahr 2026. Was sich 2027 ändert, steht je Abzug unter «2027» und ausführlich in plan.md, Abschnitt 4b.
- Weichen Quellen voneinander ab oder ist etwas unklar, verweist der Abzug unter «Offen», «Entschieden» oder «Fragen» auf eine Frage am Schluss; die Entscheide stehen dort und im Entscheidungsprotokoll.

## Lesehilfe

| Feld | Bedeutung |
|---|---|
| Kennung | Arbeitsname des Abzugs; die IDs legt Task 1.5 fest. |
| Art | «Eingabe»: Die Person macht den Abzug in der Steuererklärung geltend. «Automatisch»: Die Steuerverwaltung gewährt ihn von Amtes wegen (Übersicht 2026, Fussnote 2). «Hinweis» und «Checkliste» (Abschnitt L): TaxBear zeigt Angaben aus den Quellen ohne Berechnung. Dazu, ob der Betrag pauschal oder effektiv bestimmt wird. |
| Bezug | «Person»: je steuerpflichtige Person, bei Ehepaaren je Ehegatte. «Haushalt»: einmal je Steuererklärung. «Kind»: je Kind, ganz oder hälftig nach der Zuordnung in Abschnitt I. «Unterstützte Person»: je Person, für die der Unterstützungsabzug zulässig ist. |
| Steuerart | Einkommen oder Vermögen. |
| Ort | Abschnitt in der Gliederung der Wegleitung 2025 («Kapitel > Unterkapitel», nach ihrem Inhaltsverzeichnis) und Ziffer des Papierformulars nach ihrem «Inhaltsverzeichnis nach Formularen», mit Seite. TaxInfo verweist in derselben Form, z. B. «Ziffer 5.4 der Steuererklärung oder Wegleitung > Abzüge > Krankheits- und Unfallkosten» (TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim», Ziffer 1). Solange die Wegleitung 2026 fehlt, gilt der Vermerk «gemäss Wegleitung 2025» (AK-3.2). Ob die Gliederung den Abschnitten in TaxMe-Online entspricht, prüft Sandro bei der Verifizierung stichprobenweise (Frage 1). Den Ort in TaxMe-Online nennt der Katalog in einem eigenen Feld (`taxme`, Tasks 7.6 und 7.6b), belegt mit Bildschirmfotos der Demoversion von TaxMe-Online 2026. |
| Ziffer VV | Ziffer der Veranlagungsverfügung, nur wenn eine Quelle sie nennt (Übersicht 2026, Spalte «Ziffer», Fussnote 1); sonst «–». |
| Parameter | vorgesehene Namen, ohne Werte; «(Kanton)» oder «(Bund)», wenn es den Parameter nur bei einer Steuerhoheit gibt. |
| Unterschiede Kanton und Bund | belegte Unterschiede: Die Quellen regeln den Punkt bei Kanton und Bund verschieden, oder es gibt ihn nur bei einer Steuerhoheit; dazu verschiedene Beträge und Steuerarten. Nur sie lösen in der App den Vermerk «Kanton und Bund unterschiedlich» aus (AK-3.3); im Katalog `comparison: difference` (Entscheidungsprotokoll vom 2026-12-11, Task 1.8c). |
| Einseitig | Punkte, die nur die Quellen einer Seite nennen, während die der anderen dazu schweigen; kein Unterschied. Die App zeigt sie mit «Steht nur in Quellen des Kantons.» bzw. «Steht nur in Quellen des Bundes.»; im Katalog `comparison: one_sided`. Zu welcher Seite eine Quelle gehört, sagt das Präfix ihrer ID (`be-` Kanton, `ch-` Bund), wie der Herausgeber; die Wegleitung des Kantons gehört zum Kanton, auch wenn sie beide Steuern erklärt. |

Kanton und Bund werden in derselben bernischen Steuererklärung deklariert; Wegleitung 2025 und Übersicht 2026 nennen je Abzug die Regeln beider Steuerhoheiten (z. B. WL 2025, S. 175, 188 und 198). Die Wegleitung 2a der ESTV gehört zum Formular 2a des Bundes. Sie dient hier als Fundstelle für die Regeln des Bundes; ihre Verfahrenshinweise (z. B. «Belege beifügen», Formular 9) betreffen das Formular 2a, nicht die bernische Steuererklärung.

Quellen, Kurzform und ID im Register `catalog/2026/sources.yaml`:

| Kurzform | ID |
|---|---|
| Übersicht 2026 | `be-abzuege-2026`, Seite 2 «Abzüge 2026 auf einen Blick» |
| WL 2025 | `be-wegleitung-np-2025` |
| StG | `be-stg` |
| BKV | `be-bkv` |
| TaxInfo «Berufliche Vorsorge» | `be-taxinfo-berufliche-vorsorge` |
| TaxInfo «Krankheits- und Unfallkosten» | `be-taxinfo-krankheits-unfallkosten` |
| TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim» | `be-taxinfo-alters-pflegeheim` |
| TaxInfo «Behinderungsbedingte Kosten» | `be-taxinfo-behinderungsbedingte-kosten` |
| TaxInfo «Private Nutzung eines Geschäftsfahrzeugs» | `be-taxinfo-geschaeftsfahrzeug` |
| MB 6 | `be-mb06-trennung-scheidung-konkubinat`, Merkblatt 6 «Trennung / Scheidung / Konkubinat» |
| MB 12 | `be-mb12-familienbesteuerung`, Merkblatt 12 «Besteuerung von Familien» |
| TaxInfo «Abzug für Alleinstehende mit eigenem Haushalt» | `be-taxinfo-alleinstehende` |
| TaxInfo «Kinderdrittbetreuungskosten» | `be-taxinfo-kinderdrittbetreuung` |
| TaxInfo «Auswärtige Ausbildung bzw. zusätzliche Ausbildungskosten» | `be-taxinfo-auswaertige-ausbildung` |
| TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung» | `be-taxinfo-unterhalt-getrennte-veranlagung` |
| TaxInfo «Konkubinat - Haushaltsgemeinschaften» | `be-taxinfo-konkubinat` |
| TaxInfo «Unterstützungsbedürftige erwerbsunfähige Personen» | `be-taxinfo-unterstuetzung` |
| TaxInfo «Versicherungsabzug» | `be-taxinfo-versicherungsabzug` |
| TaxInfo «Berufsorientierte Aus- und Weiterbildung» | `be-taxinfo-weiterbildung` |
| AbV | `be-abv`, Abschreibungsverordnung des Kantons |
| TaxInfo «Beiträge an die Säule 3a (gebundene Vorsorge)» | `be-taxinfo-saeule-3a` |
| TaxInfo «Persönliche Beiträge von selbstständig Erwerbstätigen an die 2. Säule» | `be-taxinfo-bv-selbstaendige` |
| TaxInfo «Selbstständige Erwerbstätigkeit» | `be-taxinfo-selbstaendige-erwerbstaetigkeit` |
| TaxInfo «Spesen» | `be-taxinfo-spesen` |
| TaxInfo «Sofortabschreibungen» | `be-taxinfo-sofortabschreibungen` |
| TaxInfo «Abschreibungen bei Abweichung von Handels- und Steuerbilanz» | `be-taxinfo-abschreibungen-abweichung` |
| TaxInfo «Rückstellungen» | `be-taxinfo-rueckstellungen` |
| TaxInfo «Wertberichtigung auf Forderungen (Delkredere)» | `be-taxinfo-delkredere` |
| TaxInfo «Verlustvortrag bei Selbstständigerwerbenden (Einzelfirmen, Personengesellschaften)» | `be-taxinfo-verlustvortrag` |
| TaxInfo «Privatanteil Versicherungsprämien bei Einzelunternehmen bzw. land- und forstwirtschaftlichem Betrieb» | `be-taxinfo-privatanteil-versicherungen` |
| TaxInfo «Privatanteil Beratungs- und Anwaltskosten» | `be-taxinfo-privatanteil-beratung` |
| TaxInfo «Steuerliche Behandlung von Leasingverträgen bei geschäftlichen Betrieben» | `be-taxinfo-leasing` |
| TaxInfo «Aufbewahrungspflicht» | `be-taxinfo-aufbewahrungspflicht` |
| TaxInfo «Abzugsfähigkeit von Bussen und Bestechungsgeldern» | `be-taxinfo-bussen` |
| TaxInfo «Ausbildungskosten im Studium und in der Berufslehre» | `be-taxinfo-ausbildungskosten-studium` |
| TaxInfo «Zweitausbildung» | `be-taxinfo-zweitausbildung` |
| TaxInfo «Zweiverdienerabzug» | `be-taxinfo-zweiverdienerabzug` |
| TaxInfo «Abzug für Mitarbeit» | `be-taxinfo-abzug-mitarbeit` |
| WL 2a | `ch-wegleitung-2a-2026` |
| DBG | `ch-dbg` |
| EFD-VO | `ch-berufskostenverordnung` |
| KS 11, KS 18a, KS 30, KS 42 | `ch-ks-11`, `ch-ks-18a`, `ch-ks-30`, `ch-ks-42` |
| BVV 3 | `ch-bvv3` |
| BVG | `ch-bvg` |
| MB N1 | `ch-mb-n1-2007`, Merkblatt N 1/2007 «Naturalbezüge von Selbstständigerwerbenden»; gilt auch für den Kanton (WL 2025, S. 41, 54 und 57) |
| MB A | `ch-mb-a-1995-geschaeftsbetriebe`, Merkblatt A/1995 «Abschreibungen auf dem Anlagevermögen geschäftlicher Betriebe» |

## Übersicht

| Abzug | Kennung | Art | Bezug | Steuerart | Ziffer VV | Papierformular | Kanton | Bund |
|---|---|---|---|---|---|---|---|---|
| Fahrkosten | `fahrkosten` | Eingabe | Person | Einkommen | 6.1 | 6.1 | ja | ja |
| Auswärtige Verpflegung, inkl. Schicht- und Nachtarbeit | `auswaertige-verpflegung` | Eingabe, pauschal | Person | Einkommen | 6.2 | 6.2 | ja | ja |
| Auswärtiger Wochenaufenthalt | `wochenaufenthalt` | Eingabe | Person | Einkommen | 6.3 (Verpflegung) | 6.3 | ja | ja |
| Übrige Berufskosten | `uebrige-berufskosten` | Eingabe, pauschal oder effektiv | Person | Einkommen | 6.4 | 6.4 | ja | ja |
| Berufskosten Nebenerwerb | `berufskosten-nebenerwerb` | Eingabe, pauschal oder effektiv | Person | Einkommen | 6.5 | 6.5 | ja | ja |
| Berufsorientierte Aus- und Weiterbildung | `weiterbildung` | Eingabe, effektiv | Person | Einkommen | 6.6 | 6.6 | ja | ja |
| Säule 3a | `saeule-3a` | Eingabe | Person | Einkommen | 1.1 | 1.1 | ja | ja |
| Säule 3a: Einkauf (Nachzahlung) | `saeule-3a-einkauf` | Eingabe | Person | Einkommen | – | offen | ja | ja |
| Einkauf in die Pensionskasse | `pk-einkauf` | Eingabe | Person | Einkommen | – | 1.1 | ja | ja |
| Beiträge an die 2. Säule, die nicht im Lohnausweis stehen | `bv-beitraege` | Eingabe | Person | Einkommen | – | 1.1 | ja | ja |
| AHV/IV/EO-Beiträge Nichterwerbstätiger | `ahv-nichterwerbstaetige` | Eingabe | Person | Einkommen | – | 2.3 | ja | ja |
| Versicherungsabzug, inkl. Zuschläge je Kind oder unterstützte Person | `versicherungsabzug` | Eingabe; Kanton mit Vorsorge fester Betrag, sonst effektiv bis Höchstbetrag | Haushalt; Zuschlag je Kind, beim Bund auch je unterstützte Person | Einkommen | 4.2 | 4.2 | ja | ja |
| Krankheits- und Unfallkosten | `krankheitskosten` | Eingabe, effektiv oder pauschal | Haushalt | Einkommen | 5.4 | 5.4 | ja | ja |
| Behinderungsbedingte Kosten | `behinderungskosten` | Eingabe, effektiv oder pauschal | Haushalt | Einkommen | – | 5.5 | ja | ja |
| Vergabungen | `vergabungen` | Eingabe | Haushalt | Einkommen | 5.3 | 5.3 | ja | ja |
| Mitgliederbeiträge und Zuwendungen an politische Parteien | `parteibeitraege` | Eingabe | Kanton: Person; Bund: Haushalt | Einkommen | 4.4 | 4.4 | ja | ja |
| Private Schuldzinsen | `schuldzinsen` | Eingabe | Haushalt | Einkommen | – | 4.3 | ja | ja |
| Allgemeiner Abzug | `allgemeiner-abzug` | automatisch | Haushalt | Einkommen | – | – | ja | – |
| Abzug für Verheiratete | `verheiratetenabzug` | automatisch | Haushalt | Einkommen; Kanton auch Vermögen | – | 1.2 (Zivilstand) | ja | ja |
| Zweiverdienerabzug, inkl. Abzug für Mitarbeit | `zweiverdienerabzug` | automatisch | Haushalt | Einkommen | 2.1 | 1.2 (Mitarbeit) | ja | ja |
| Abzug für kleine bis mittlere Einkommen | `kleine-einkommen` | automatisch | Haushalt | Einkommen | – | – | ja | – |
| Abzug für Alleinstehende mit eigenem Haushalt, inkl. Kinder-Haushaltsabzug | `alleinstehende` | Eingabe (Frage), fester Betrag | Haushalt; Zuschlag je Kind | Einkommen | 1.2 | 1.2 | ja | – |
| Kinderabzug | `kinderabzug` | Eingabe (Angaben zum Kind), fester Betrag | Kind | Einkommen; Kanton auch Vermögen | 2.1 | 2.1 | ja | ja |
| Kinderdrittbetreuung | `kinderdrittbetreuung` | Eingabe, effektiv bis Höchstbetrag | Kind | Einkommen | 2.1 | 2.1 | ja | ja |
| Auswärtige Ausbildung bzw. zusätzliche Ausbildungskosten | `auswaertige-ausbildung` | Eingabe, effektiv bis Höchstbetrag | Kind | Einkommen | 2.1 | 2.1 | ja | – |
| Unterhaltsbeiträge an den Ehegatten | `unterhalt-ehegatte` | Eingabe, effektiv | Person | Einkommen | – | 5.1 | ja | ja |
| Kinderalimente | `kinderalimente` | Eingabe, effektiv | Kind | Einkommen | – | 5.1 | ja | ja |
| Unterstützungsabzug | `unterstuetzungsabzug` | Eingabe, fester Betrag bei Mindestleistung | unterstützte Person | Einkommen | 5.2 | 5.2 | ja | ja |
| Sozialversicherungsbeiträge der Inhaberin oder des Inhabers (Selbständige) | `sozialversicherung-selbstaendige` | Hinweis, ohne Berechnung | Person | Einkommen | – | Formular 9 (Personalaufwand) | ja | ja |
| Checkliste Geschäftsaufwand (Selbständige) | `checkliste-geschaeftsaufwand` | Checkliste, ohne Beträge | Person, je selbständige Erwerbstätigkeit | Einkommen | – | Formular 9 und Hilfsblatt | ja | ja |
| Kosten für Grundstücke im Privatvermögen | `grundstueckskosten` | Hinweis, ohne Berechnung | Haushalt | Einkommen | – | 7.2 | ja | ja |

Aufteilung: Teil Erwerb und Allgemeines (Task 1.2) sind die Abschnitte A bis H ohne die Zuschläge zum Versicherungsabzug. Teil Familie (Task 1.3) sind die Abschnitte I bis K, die Zuschläge zum Versicherungsabzug in Abschnitt C und die Aufteilung der Zuschläge je Kind in den Abschnitten C und G. Teil Selbständige (Task 1.4) sind Abschnitt L, der Eintrag «Beiträge an die 2. Säule, die nicht im Lohnausweis stehen» in Abschnitt B und die Zeilen «Selbständige» in den übrigen Einträgen. Entscheide: Entscheidungsprotokoll vom 2026-12-10 und 2026-12-11. Den Katalog erfassen die Tasks 1.6 bis 1.8 dagegen nach ganzen Einträgen: Task 1.6 die Abschnitte A bis H vollständig, mit Zuschlägen, ihrer Aufteilung und den Zeilen «Selbständige»; Task 1.7 die Abschnitte I bis K; Task 1.8 Abschnitt L und «Beiträge an die 2. Säule, die nicht im Lohnausweis stehen» (Entscheidungsprotokoll vom 2026-12-11).

## A Berufskosten

Gemeinsam für alle Berufskosten:

- Nur bei unselbständiger Erwerbstätigkeit (BKV Art. 1 Abs. 1; EFD-VO, Titel und Art. 1 Abs. 1). Abziehbar sind Aufwendungen, die für die Erzielung der Erwerbseinkünfte erforderlich sind und in einem direkten ursächlichen Zusammenhang dazu stehen, beim Kanton ausdrücklich der Einkünfte des gleichen Steuerjahres (BKV Art. 2 Abs. 1; EFD-VO Art. 1 Abs. 1; WL 2025, S. 175).
- Nicht abziehbar sind Kosten, die die Arbeitgeberin oder Dritte übernommen haben, der durch die berufliche Stellung bedingte Mehraufwand (Standesauslagen) und die Aufwendungen für den Unterhalt der Person und ihrer Familie (BKV Art. 2 Abs. 3 Bst. a, b und d; EFD-VO Art. 1 Abs. 2; WL 2025, S. 175; WL 2a, Ziffer 10).
- Die Berufskosten sind höchstens bis zum Betrag des Nettolohns abziehbar (WL 2025, S. 175).
- Die Abzüge stehen jedem unselbständig erwerbenden Ehegatten zu (EFD-VO Art. 2). Bei Mitarbeit im Beruf, Geschäft oder Gewerbe des anderen Ehegatten nur, wenn ein Arbeitsverhältnis besteht und darüber mit den Sozialversicherungen abgerechnet wird (BKV Art. 4; EFD-VO Art. 2; WL 2a, Ziffer 10). Bei Mitarbeit ohne Lohn zeigt TaxBear die Berufskosten ohne Weiterbildung als «Bitte prüfen» (Entscheidungsprotokoll vom 2026-12-12).
- Die Teilpauschalen des Kantons sind die Ansätze, die das EFD für die direkte Bundessteuer festsetzt (BKV Art. 6 Abs. 2; EFD-VO Art. 3 und Anhang). Die Parameter werden trotzdem je Steuerhoheit erfasst, mit dieser Verweiskette als Fundstelle.
- Bei Erwerbstätigkeit während eines Teils des Jahres oder in Teilzeit werden die Pauschalen angemessen gekürzt (BKV Art. 6 Abs. 3; beim Bund EFD-VO Art. 7 Abs. 2 für die übrigen Berufskosten und WL 2a, Ziffer 10 für alle Abzüge, auch im Nebenberuf). Um wie viel, sagt keine Quelle. TaxBear fragt beim Haupterwerb danach (`person.part_time`) und zeigt dann bei den übrigen Berufskosten und der Velopauschale keinen Betrag; Pauschalen je Tag kürzen sich über die Arbeitstage (Entscheidungsprotokoll vom 2026-12-12; Frage 29).
- Homeoffice: Für Arbeitstage, für die effektive Kosten für ein Arbeitszimmer geltend gemacht werden, gibt es keinen Abzug für Fahrkosten und für auswärtige Verpflegung (TaxInfo «Homeoffice bei unselbständiger Erwerbstätigkeit», Hinweis). Einen eigenen Abzug für Homeoffice gibt es nicht; Arbeitszimmer und EDV zählen zu den übrigen Berufskosten (ebenda). TaxBear rechnet den Kilometeransatz und die Pauschalen für die Verpflegung mit den Arbeitstagen ohne Homeoffice-Tage (Entscheidungsprotokoll vom 2026-12-12).
- Die Wegleitung nimmt bei ganzjähriger Vollzeit in der Regel eine feste Anzahl Arbeitstage an, bei Teilzeit entsprechend weniger (WL 2025, S. 179, 180 und 181). Parameter: `berufskosten.arbeitstage_vollzeit` (Kanton).

### Fahrkosten

- Kennung: `fahrkosten`
- Art: Eingabe. Öffentlicher Verkehr effektiv. Private Fahrzeuge: Jahrespauschale für Fahrrad, Motorfahrrad und Motorrad mit gelbem Kontrollschild, Ansatz pro Kilometer für Motorrad mit weissem Kontrollschild und Auto (EFD-VO, Anhang Ziffer 2; WL 2025, S. 176 und 179). Die Steuerverwaltung kürzt automatisch auf den Höchstbetrag (WL 2025, S. 175).
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Berufskosten > «Fahrrad, Motorfahrrad, Motorrad mit gelbem Kontrollschild», «Fahrkosten Öffentlicher Verkehr», «Fahrkosten für private Motorfahrzeuge» und «Berechnung der Fahrkosten» (S. 176–179); Formular 6, Ziffer 6.1
- Ziffer VV: 6.1 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 31 Abs. 1 Bst. a und Abs. 2, BKV Art. 7 und 7a; Bund DBG Art. 26 Abs. 1 Bst. a, EFD-VO Art. 5, 5a und Anhang Ziffer 2, WL 2a, Ziffer 10
- Bedingungen:
  1. Fahrten zwischen Wohn- und Arbeitsstätte; mit öffentlichen Verkehrsmitteln die tatsächlichen Kosten (BKV Art. 7 Abs. 1; EFD-VO Art. 5 Abs. 2 Bst. a; WL 2025, S. 177).
  2. Privates Fahrzeug: grundsätzlich nur die Kosten des öffentlichen Verkehrs (BKV Art. 7 Abs. 2; WL 2025, S. 178). Die Kosten des privaten Fahrzeugs nur, wenn kein öffentliches Verkehrsmittel zur Verfügung steht oder dessen Benützung objektiv nicht zumutbar ist (BKV Art. 7 Abs. 3; EFD-VO Art. 5 Abs. 2 Bst. b). Die Wegleitung 2025 nennt als Gründe: kein öffentliches Verkehrsmittel, Krankheit oder Gebrechlichkeit, beträchtliche Entfernung zur nächsten Haltestelle, zeitlicher Mehraufwand mit dem öffentlichen Verkehr über einer Schwelle pro Tag (S. 178). Die Wegleitung 2a nennt als Beispiele Gebrechlichkeit, beachtenswerte Entfernung von der nächsten Haltestelle und ungünstigen Fahrplan (Ziffer 10).
  3. Generalabonnement oder Streckenabonnement der Arbeitgeberin, das für die Arbeit nötig ist (Lohnausweis, Kreuz im Feld F): kein Abzug für den öffentlichen Verkehr. Ist es Lohnbestandteil (kein Kreuz im Feld F) oder zahlt die Arbeitgeberin eine Entschädigung für die Arbeitswegkosten, sind die Kosten des öffentlichen Verkehrs abziehbar, die ohne diese Leistung angefallen wären (WL 2025, S. 177).
  4. Geschäftsfahrzeug, das unentgeltlich auch privat genutzt wird: Mit der pauschalen Berechnung der privaten Nutzung ist der Fahrkostenabzug ausgeschlossen (BKV Art. 7a Abs. 1 Bst. b). Fahrkosten sind nur abziehbar, wenn stattdessen der effektive Wert der privaten Nutzung als Einkommen deklariert und im Bordbuch nachgewiesen wird (BKV Art. 7a Abs. 2; WL 2025, S. 178; TaxInfo «Private Nutzung eines Geschäftsfahrzeugs»). Beim Bund tritt die pauschale Berechnung an die Stelle der Abrechnung über die tatsächlichen Kosten der privaten Nutzung und des Fahrkostenabzugs (EFD-VO Art. 5a Abs. 1).
  5. Je Arbeitstag einmal Hin- und Rückweg; Abweichung nur bei besonderen Verhältnissen, z. B. bei einem Unterbruch von einer Mindestdauer zwischen zwei Arbeitseinsätzen am gleichen Tag (WL 2025, S. 179). Fahrten über Mittag höchstens bis zum vollen Abzug für auswärtige Verpflegung (BKV Art. 7 Abs. 4; WL 2a, Ziffer 10).
  6. Höhere Kosten des privaten Fahrzeugs: beim Kanton mit vollständigen Belegen (StG Art. 31 Abs. 2; WL 2025, S. 179). Beim Bund nur der Kilometeransatz; bei höheren Kosten «Bitte prüfen» (Frage 8).
  7. Für Arbeitstage, für die effektive Kosten für ein Arbeitszimmer geltend gemacht werden, keine Fahrkosten (TaxInfo «Homeoffice bei unselbständiger Erwerbstätigkeit», Hinweis).
- Belege: bei effektiven Kosten des privaten Fahrzeugs vollständige Belege (WL 2025, S. 179); Lohnausweis, Feld F (WL 2025, S. 177); beim Geschäftsfahrzeug das Bordbuch (BKV Art. 7a Abs. 2; WL 2025, S. 178).
- Parameter: `fahrkosten.max`, `fahrkosten.pauschale_gelbes_kontrollschild`, `fahrkosten.km_ansatz_motorrad_weiss`, `fahrkosten.km_ansatz_auto`, `fahrkosten.mehraufwand_oev_stunden` (Kanton), `fahrkosten.unterbruch_stunden` (Kanton), `berufskosten.arbeitstage_vollzeit` (Kanton)
- Unterschiede Kanton und Bund: Höchstbetrag (Übersicht 2026, Zeile 6.1; StG Art. 31 Abs. 1 Bst. a; DBG Art. 26 Abs. 1 Bst. a); höhere Kosten des privaten Fahrzeugs: beim Kanton mit vollständigen Belegen, beim Bund nur der Kilometeransatz, weil die EFD-VO den Nachweis höherer Kosten nur bei den Pauschalen nach Art. 7 Abs. 1 und Art. 10 vorsieht (Bedingung 6; StG Art. 31 Abs. 2; EFD-VO Art. 4).
- Einseitig: Die Gründe für das private Fahrzeug, darunter den zeitlichen Mehraufwand mit dem öffentlichen Verkehr, umschreibt jede Seite in ihrer eigenen Wegleitung (Bedingung 2). Die Zahl der Arbeitstage, die Regel von einem Hin- und Rückweg je Arbeitstag mit der Mindestdauer des Unterbruchs (Bedingung 5) und das Bordbuch (Belege) nennen nur die Quellen des Kantons.
- Entschieden: Frage 8 (siehe Bedingung 6).
- 2027: keine Änderung bekannt (BKV ohne künftige Fassung, EFD-VO ohne Fassung 2027, Stand 2026-12-10).

### Auswärtige Verpflegung, inkl. Schicht- und Nachtarbeit

- Kennung: `auswaertige-verpflegung`
- Art: Eingabe, nur pauschal; Nachweis höherer Kosten ausgeschlossen (BKV Art. 8 Abs. 2; EFD-VO Art. 6 Abs. 1)
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Berufskosten > Auswärtige Verpflegung (S. 180); Formular 6, Ziffer 6.2
- Ziffer VV: 6.2 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 31 Abs. 1 Bst. b («Verpflegung ausserhalb der Wohnstätte und bei Schichtarbeit»), BKV Art. 8; Bund DBG Art. 26 Abs. 1 Bst. b, EFD-VO Art. 6 und Anhang Ziffer 1 Bst. a, WL 2a, Ziffer 10
- Bedingungen:
  1. Eine Hauptmahlzeit kann wegen grosser Entfernung zwischen Wohn- und Arbeitsstätte oder wegen kurzer Essenspause nicht zu Hause eingenommen werden (BKV Art. 8 Abs. 1 Bst. a; EFD-VO Art. 6 Abs. 1 Bst. a), oder
  2. durchgehende Schicht- oder Nachtarbeit (BKV Art. 8 Abs. 1 Bst. b; EFD-VO Art. 6 Abs. 1 Bst. b). Gestaffelte (unregelmässige) Arbeitszeit ist gleichgestellt, wenn beide Hauptmahlzeiten nicht zur üblichen Zeit zu Hause eingenommen werden können (BKV Art. 8 Abs. 5; EFD-VO Art. 6 Abs. 4; WL 2a, Ziffer 10). Die Wegleitung 2025 lässt eine der beiden Hauptmahlzeiten genügen (S. 180); es gilt die BKV, die Abweichung erscheint als Hinweis bei «Bitte prüfen» (Entscheidungsprotokoll vom 2026-12-10).
  3. Halber Abzug, wenn die Arbeitgeberin die Verpflegung anders als in bar verbilligt (Abgabe von Gutscheinen; die Wegleitung nennt Lunch-Checks) oder eine Kantine, ein Personalrestaurant oder eine Gaststätte der Arbeitgeberin genutzt werden kann (BKV Art. 8 Abs. 3; EFD-VO Art. 6 Abs. 2; WL 2025, S. 180).
  4. Kein Abzug mangels Mehrkosten, wenn die Arbeitgeberin bei der Bewertung von Naturalbezügen die Ansätze der Steuerbehörden unterschreitet oder sich die Person zu Preisen unter diesen Ansätzen verpflegen kann (BKV Art. 8 Abs. 4; EFD-VO Art. 6 Abs. 3); die Wegleitung 2a nennt dafür einen Höchstpreis der Hauptmahlzeit (Ziffer 10). Kein Abzug, wenn Spesen die Kosten abgelten (WL 2025, S. 180). Kostet die Hauptmahlzeit höchstens diesen Preis, zeigt TaxBear beim Bund «nicht anwendbar» und beim Kanton «Bitte prüfen», weil die Quellen des Kantons keinen Betrag nennen (Entscheidungsprotokoll vom 2026-12-12).
  5. Nicht zusätzlich zur Verpflegung beim Wochenaufenthalt (Kanton WL 2025, S. 181: «anstelle der Kosten für auswärtige Verpflegung»; Bund EFD-VO Art. 6 Abs. 6, WL 2a, Ziffer 10).
  6. Für Arbeitstage, für die effektive Kosten für ein Arbeitszimmer geltend gemacht werden, keine Kosten für auswärtige Verpflegung (TaxInfo «Homeoffice bei unselbständiger Erwerbstätigkeit», Hinweis).
- Belege: Bei Schicht- oder Nachtarbeit bescheinigt die Arbeitgeberin auf Verlangen die Anzahl Tage und den Arbeitsort (BKV Art. 8 Abs. 6; EFD-VO Art. 6 Abs. 5).
- Parameter: `verpflegung.pauschale_tag`, `verpflegung.pauschale_jahr`, `verpflegung.pauschale_tag_verbilligt`, `verpflegung.pauschale_jahr_verbilligt`, `verpflegung.preisgrenze_mahlzeit` (Bund), `berufskosten.arbeitstage_vollzeit` (Kanton)
- Unterschiede Kanton und Bund: keine (BKV und EFD-VO gleichlautend); Abweichung der Wegleitung 2025 siehe Bedingung 2.
- Einseitig: Den Höchstpreis der Mahlzeit nennt nur die Wegleitung 2a (Bedingung 4), die Zahl der Arbeitstage nur die Wegleitung des Kantons.
- 2027: keine Änderung bekannt (wie Fahrkosten).

### Auswärtiger Wochenaufenthalt

- Kennung: `wochenaufenthalt`
- Art: Eingabe; Verpflegung pauschal (Nachweis höherer Kosten ausgeschlossen), Unterkunft effektiv, Heimfahrten als Fahrkosten
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Berufskosten > Auswärtiger Wochenaufenthalt (S. 181); Formular 6, Ziffer 6.3
- Ziffer VV: 6.3 für die Verpflegung (Übersicht 2026, Zeile «Verpflegungskosten bei auswärtigem Wochenaufenthalt»); für Unterkunft und Heimfahrten nennt keine Quelle eine Ziffer: «–»
- Rechtsgrundlage: Kanton StG Art. 31, BKV Art. 2 Abs. 2 und Art. 12; Bund DBG Art. 26, EFD-VO Art. 9 und Anhang Ziffer 1 Bst. b, WL 2a, Ziffer 10
- Bedingungen:
  1. Die Person bleibt an den Arbeitstagen am Arbeitsort und muss dort übernachten, kehrt aber regelmässig für die freien Tage an den steuerlichen Wohnsitz zurück (BKV Art. 12 Abs. 1; EFD-VO Art. 9 Abs. 1; WL 2025, S. 181).
  2. Unterkunft: die ortsüblichen Kosten für ein Zimmer (BKV Art. 12 Abs. 3; EFD-VO Art. 9 Abs. 3; WL 2a, Ziffer 10: «nur ein Zimmer (nicht eine Wohnung)»). Die Wegleitung 2025 nennt «ein Zimmer, ein Studio oder eine Einzimmerwohnung» (S. 181); es gilt die BKV, die Abweichung erscheint als Hinweis bei «Bitte prüfen» (Entscheidungsprotokoll vom 2026-12-10).
  3. Verpflegung: Pauschale für den Wochenaufenthalt (BKV Art. 12 Abs. 2; EFD-VO Art. 9 Abs. 2); gekürzt, wenn für eine der beiden täglichen Hauptmahlzeiten nur der halbe Abzug zulässig ist (EFD-VO, Anhang, Fussnote 19; WL 2025, S. 181). Sie gilt anstelle der Pauschale für auswärtige Verpflegung (WL 2025, S. 181). Beim Kanton laut Wegleitung nur, wenn die auswärtige Unterkunft keine Kochgelegenheit hat (WL 2025, S. 181); BKV und EFD-VO nennen diese Bedingung nicht (Frage 3).
  4. Fahrkosten: die Kosten der regelmässigen Heimkehr an den steuerlichen Wohnsitz und die Fahrkosten zum Arbeitsort, beim Bund ausdrücklich zwischen auswärtiger Unterkunft und Arbeitsstätte, zusammen bis zum Höchstbetrag der Fahrkosten (BKV Art. 12 Abs. 4 mit Art. 7 Abs. 5; EFD-VO Art. 9 Abs. 4). Für die Heimkehr in der Regel nur die Kosten des öffentlichen Verkehrs; das private Fahrzeug nur, wenn der öffentliche Verkehr nicht zumutbar ist (WL 2025, S. 181; WL 2a, Ziffer 10).
  5. Beim Bund nicht gleichzeitig mit dem Abzug für auswärtige Verpflegung oder für Schicht- und Nachtarbeit (EFD-VO Art. 6 Abs. 6; WL 2a, Ziffer 10).
- Belege: Die Quellen nennen keine besonderen Belege; das Feld bleibt leer (Frage 9).
- Parameter: `wochenaufenthalt.verpflegung_tag`, `wochenaufenthalt.verpflegung_jahr`, `wochenaufenthalt.verpflegung_tag_gekuerzt`, `wochenaufenthalt.verpflegung_jahr_gekuerzt`, `berufskosten.arbeitstage_vollzeit` (Kanton); Höchstbetrag der Fahrkosten über `fahrkosten.max`
- Unterschiede Kanton und Bund: Höchstbetrag der Fahrkosten.
- Einseitig: Die Kochgelegenheit (Bedingung 3; Frage 3) und die Zahl der Arbeitstage nennt nur die Wegleitung des Kantons; dass der Abzug auch nicht gleichzeitig mit dem für Schicht- und Nachtarbeit gilt, nur die Quellen des Bundes (Bedingung 5). Dass die Pauschale an die Stelle der für auswärtige Verpflegung tritt, sagt auch die Wegleitung des Kantons (Bedingung 3).
- Entschieden: Frage 3 (nach der Kochgelegenheit fragen; bei «ja» «Bitte prüfen» mit Hinweis).
- 2027: keine Änderung bekannt (wie Fahrkosten).

### Übrige Berufskosten

- Kennung: `uebrige-berufskosten`
- Art: Eingabe; Pauschale (Prozent des Nettolohns, mit Mindest- und Höchstbetrag, automatisch berechnet) oder effektive Kosten (BKV Art. 9 Abs. 3; EFD-VO Art. 4 und 7 Abs. 1; WL 2025, S. 182 und 183)
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Berufskosten > Übrige Berufskosten, mit «Pauschalabzug übrige Berufskosten» und «Effektive Kosten» (S. 182–186); Formular 6, Ziffer 6.4
- Ziffer VV: 6.4 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 31 Abs. 1 Bst. c und e und Abs. 2, BKV Art. 9 und 10; Bund DBG Art. 26 Abs. 1 Bst. c und Abs. 2, EFD-VO Art. 4, 7 und Anhang Ziffer 1, WL 2a, Ziffer 10
- Bedingungen:
  1. Für die Berufsausübung erforderliche Auslagen, z. B. Berufswerkzeuge (inkl. EDV), Fachliteratur, privates Arbeitszimmer, Berufskleider, besonderer Schuh- und Kleiderverschleiss, Schwerarbeit (BKV Art. 9 Abs. 1; EFD-VO Art. 7 Abs. 1), dazu Beiträge an Pari- und Gimafonds (WL 2025, S. 182 und 184).
  2. Arbeitszimmer in der Privatwohnung nur, wenn am Arbeitsort keine zumutbare Möglichkeit für die Berufsarbeit besteht, in der Wohnung ein Zimmer dafür ausgeschieden ist und es hauptsächlich und regelmässig für einen wesentlichen Teil der Berufsarbeit genutzt wird (BKV Art. 9 Abs. 2; WL 2025, S. 184). Bloss gelegentliche berufliche Arbeiten zu Hause begründen keinen Abzug (WL 2a, Ziffer 10).
  3. Computer und Software: nur im Anschaffungsjahr, nur bei hauptsächlicher und regelmässiger beruflicher Nutzung und wenn die Arbeitgeberin keine zur Verfügung stellt; abzüglich eines Privatanteils, beim Kanton ein fester Prozentsatz (WL 2025, S. 184), beim Bund ein angemessener Anteil, in der Regel innerhalb einer Spanne (WL 2a, Ziffer 10).
  4. Berufskleider beim Bund nur bei besonderem Verschleiss; Kosten für repräsentative Kleidung gelten als Standesauslagen und sind nicht abziehbar (WL 2a, Ziffer 10).
  5. Mit der Pauschale sind keine effektiven Kosten zusätzlich abziehbar (WL 2025, S. 183; WL 2a, Ziffer 10). Ausnahmen: Rückgabe von Mitarbeiterbeteiligungen an die Arbeitgeberin, Rückzahlung von Bundesbeiträgen (SBFI) für eidgenössische Prüfungen an die Arbeitgeberin und, nur beim Kanton, Mitgliederbeiträge an Berufsverbände; beim Bund sind diese in der Pauschale enthalten (WL 2025, S. 183, 185 und 186).
  6. Mitgliederbeiträge an Berufsverbände, wenn die Mitgliedschaft mit der Erwerbstätigkeit zusammenhängt (BKV Art. 10; StG Art. 31 Abs. 1 Bst. e; WL 2025, S. 184).
- Belege: Effektive Kosten sind nachzuweisen (BKV Art. 6 Abs. 1), beim Bund die gesamten tatsächlichen Auslagen und deren berufliche Notwendigkeit (EFD-VO Art. 4); bei Mitarbeiterbeteiligungen die Bescheinigung der Arbeitgeberin (WL 2025, S. 185).
- Parameter: `uebrige_berufskosten.pauschale_prozent`, `uebrige_berufskosten.pauschale_min`, `uebrige_berufskosten.pauschale_max`, `uebrige_berufskosten.privatanteil_edv_prozent` (Kanton), `uebrige_berufskosten.privatanteil_edv_von` und `uebrige_berufskosten.privatanteil_edv_bis` (Bund)
- Unterschiede Kanton und Bund: Mitgliederbeiträge an Berufsverbände neben der Pauschale nur beim Kanton; Privatanteil EDV fest beim Kanton, als Spanne beim Bund.
- Einseitig: Die Einschränkung bei den Berufskleidern nennt nur die Wegleitung 2a (Bedingung 4).
- 2027: keine Änderung bekannt (wie Fahrkosten).

### Berufskosten Nebenerwerb

- Kennung: `berufskosten-nebenerwerb`
- Art: Eingabe; Pauschale (Prozent der Einkünfte aus dem Nebenerwerb, mit Mindest- und Höchstbetrag, nicht höher als diese Einkünfte; automatisch berechnet) oder effektive Kosten, diese zusammen mit denen des Haupterwerbs (WL 2025, S. 187). Beim Bund sind die Nebeneinkünfte das Nettoeinkommen nach Abzug der Sozialversicherungsbeiträge (WL 2a, Ziffer 10; EFD-VO, Anhang Ziffer 1: «Nettoeinkünfte»).
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Berufskosten > Berufskosten Nebenerwerb (S. 187); Formular 6, Ziffer 6.5
- Ziffer VV: 6.5 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 31 Abs. 1 und 2, BKV Art. 13; Bund DBG Art. 26 Abs. 1 und 2, EFD-VO Art. 4, 10 und Anhang Ziffer 1, WL 2a, Ziffer 10
- Bedingungen:
  1. Unselbständige Nebenerwerbstätigkeit (BKV Art. 13; WL 2025, S. 187). Ein Nebenerwerb liegt nur vor, wenn die Tätigkeit zusätzlich zu einer Haupterwerbstätigkeit, bei einem anderen Unternehmen, in einem anderen Tätigkeitsfeld und mit geringfügigem Zusatzeinkommen ausgeübt wird; sonst gelten mehrere Tätigkeiten je als Haupterwerb (WL 2025, S. 28).
  2. Nachweis höherer Kosten vorbehalten (BKV Art. 13; EFD-VO Art. 10).
- Belege: bei effektiven Kosten beim Bund die gesamten tatsächlichen Auslagen und deren berufliche Notwendigkeit (EFD-VO Art. 4); weitere Belege nennen die bernischen Quellen nicht.
- Parameter: `nebenerwerb.pauschale_prozent`, `nebenerwerb.pauschale_min`, `nebenerwerb.pauschale_max`
- Unterschiede Kanton und Bund: keine.
- Einseitig: Dass die Pauschale von den Nettoeinkünften nach Abzug der Sozialversicherungsbeiträge berechnet wird (Zeile «Art»), und die Belege bei effektiven Kosten nennen nur die Quellen des Bundes. Die BKV übernimmt die Ansätze des EFD (BKV Art. 6 Abs. 2 und Art. 13), die Wegleitung 2025 spricht vom «gesamten Nebenerwerbseinkommen» (S. 187); Task 7.1 prüft das mit der Wegleitung 2026.
- 2027: keine Änderung bekannt (wie Fahrkosten).
- Hinweis: Sitzungsgelder: Ein Betrag je Sitzung gilt als Unkostenersatz (BKV Art. 14). Das betrifft die Einkünfte, nicht einen Abzug; nicht im Umfang.

### Berufsorientierte Aus- und Weiterbildungskosten

- Kennung: `weiterbildung`
- Art: Eingabe, effektive Kosten bis zum Höchstbetrag; kein Pauschalabzug (KS 42, Ziffer 4.2)
- Bezug: Person; beim Bund ausdrücklich je Ehegatte und je eingetragene Partnerin oder eingetragener Partner (KS 42, Ziffern 4.2 und 4.3); beim Kanton nennt keine Quelle den Bezug, auch TaxInfo nicht (Frage 2) · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Berufsorientierte Aus- und Weiterbildungskosten (S. 188); Formular 6, Ziffer 6.6
- Ziffer VV: 6.6 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 1 Bst. n; Bund DBG Art. 33 Abs. 1 Bst. j, KS 42, WL 2a, Ziffer 15; TaxInfo «Berufsorientierte Aus- und Weiterbildung» (Kanton und Bund); TaxInfo «Ausbildungskosten im Studium und in der Berufslehre», Ziffern 1.1 und 2.1
- Bedingungen:
  1. Selbst getragene Kosten einer berufsorientierten Aus- oder Weiterbildung, inkl. Umschulung, für die aktuelle oder eine künftige selbständige oder unselbständige Tätigkeit (WL 2025, S. 188; KS 42, Ziffer 4.4; TaxInfo «Berufsorientierte Aus- und Weiterbildung», Ziffer 1). Die Person muss mit dem erlernten Wissen ihren Lebensunterhalt bestreiten können und wollen (WL 2025, S. 188; TaxInfo, Ziffer 1).
  2. Es liegt ein erster Abschluss auf Sekundarstufe II vor (Matura, Fachmatur, eidgenössisches Berufsattest, eidgenössisches Fähigkeitszeugnis, Fachmittelschulausweis), oder die Person hat das Mindestalter erreicht und es geht nicht um Kosten bis zum ersten Abschluss auf Sekundarstufe II (StG Art. 38 Abs. 1 Bst. n; DBG Art. 33 Abs. 1 Bst. j; WL 2025, S. 188). TaxInfo stellt auf das Alter im Zeitpunkt der Bildungsmassnahme ab (Ziffer 1). Erreicht eine Person ohne Abschluss das Mindestalter erst im Steuerjahr, zeigt TaxBear «Bitte prüfen», weil nur Kosten ab dem Geburtstag zählen (Entscheidungsprotokoll vom 2026-12-12).
  3. Kein Abzug für Kurse im Hobbybereich, z. B. Tanz-, Mal- oder Sportkurse (WL 2025, S. 188; TaxInfo, Ziffer 1).
  4. Abziehbar sind grundsätzlich Kosten mit Rechnungsdatum im Steuerjahr; Teilrechnungen ohne eigenes Datum im Zeitpunkt der Fälligkeit. Leistungen Dritter (Arbeitgeberin, Arbeitslosenversicherung, Stipendien) werden abgezogen (WL 2025, S. 188). Akontorechnungen und Ratenzahlungen berechtigen nicht zum Abzug (TaxInfo, Ziffer 2).
  5. Beim Bund ist kein Zusammenhang mit Erwerbseinkünften nötig; der Abzug ist auch ohne Erwerbseinkommen möglich (KS 42, Ziffer 4.2). Notwendige Nebenkosten, z. B. Fahrten zum Ort der Weiterbildung, nur innerhalb des Höchstbetrags (KS 42, Ziffer 4.3).
  6. Kosten, die die Arbeitgeberin trägt, sind kein steuerbarer Lohn und nicht abziehbar (TaxInfo, Ziffern 4 und 5). Muss die Person solche Kosten zurückzahlen, kann sie den Abzug im Jahr der Rückzahlung geltend machen, höchstens bis zum Höchstbetrag je Kalenderjahr, in dem die Kosten angefallen sind. Zurückerstattete Lohnkosten für die Arbeitszeit während der Weiterbildung sind übrige Berufskosten (TaxInfo, Ziffer 6).
  7. Studium: Studierende können die selbst getragenen Kosten ihres Studiums mit diesem Abzug geltend machen (TaxInfo «Ausbildungskosten im Studium und in der Berufslehre», Ziffer 1.1). Berufslehre: Wer noch keinen Abschluss auf Sekundarstufe II hat, kann die Kosten der theoretischen Ausbildung an der Berufsschule nicht abziehen; selbst getragene Kosten der praktischen Ausbildung kann die lernende Person als Berufskosten geltend machen (Ziffer 2.1). Tragen die Eltern die Kosten: Eintrag «Auswärtige Ausbildung bzw. zusätzliche Ausbildungskosten».
- Belege: Rechnungen und Belege über Leistungen Dritter (WL 2025, S. 188).
- Parameter: `weiterbildung.max`, `weiterbildung.mindestalter`
- Unterschiede Kanton und Bund: Höchstbetrag (Übersicht 2026, Zeile 6.6; TaxInfo, Ziffer 2).
- Einseitig: Den Bezug je Ehegatte, den Abzug ohne Erwerbseinkommen und die Nebenkosten innerhalb des Höchstbetrags nennt nur das KS 42 (Bedingung 5; Frage 2).
- Entschieden: Frage 2 (beim Kanton Höchstbetrag je Person; «Bitte prüfen», wenn beide Ehegatten Kosten haben).
- 2027: Bund neuer Höchstbetrag (kalte Progression); Kanton laut Übersicht 2027 unverändert (plan.md, Abschnitt 4b).
- Selbständige: Kosten im Zusammenhang mit der selbständigen Erwerbstätigkeit sind geschäftsmässig begründeter Aufwand ohne Höchstbetrag; für andere Aus- und Weiterbildungen gilt allenfalls dieser Abzug mit Höchstbetrag (TaxInfo, Ziffer 3; Abschnitt L, Checkliste, Posten 18).

## B Vorsorge

### Säule 3a

- Kennung: `saeule-3a`
- Art: Eingabe; Höchstbetrag mit oder ohne Pensionskasse (Übersicht 2026, Zeile 1.1)
- Bezug: Person; sind beide Ehegatten oder beide eingetragenen Partnerinnen oder Partner erwerbstätig und leisten Beiträge, kann jede Person den Abzug für sich beanspruchen (BVV 3 Art. 7 Abs. 2) · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Beiträge 2. Säule, Säule 3a sowie AHV/IV/EO-Beiträge von Nichterwerbstätigen > Beiträge Säule 3a (gebundene Vorsorge) (S. 192); Formular 1, Ziffer 1.1 («Beiträge an die Säule 3a»)
- Ziffer VV: 1.1 (Übersicht 2026)
- Rechtsgrundlage: StG Art. 38 Abs. 1 Bst. e; DBG Art. 33 Abs. 1 Bst. e; BVV 3 Art. 7 und 8 (gilt für die direkten Steuern von Bund, Kantonen und Gemeinden); KS 18a, Ziffern 5.1 bis 5.5 und 5.7; WL 2a, Ziffer 13; TaxInfo «Beiträge an die Säule 3a (gebundene Vorsorge)», Ziffern 1, 2, 4.1 und 4.2; Info «Nachträgliche ordentliche Veranlagung (NOV)», S. 1
- Bedingungen:
  1. Erwerbseinkommen oder Erwerbsersatzeinkommen im Steuerjahr (WL 2025, S. 192; BVV 3 Art. 7 Abs. 1: «Arbeitnehmer und Selbständigerwerbende»). Beim Bund zudem AHV/IV-pflichtig; bei vorübergehendem Unterbruch der Erwerbstätigkeit (z. B. Militärdienst, Arbeitslosigkeit, Krankheit) bleibt der Abzug möglich; kein Abzug, wenn die Erwerbstätigkeit einen Verlust ergibt (WL 2a, Ziffer 13).
  2. Mit Pensionskasse (Mitglied einer Vorsorgeeinrichtung nach Art. 80 BVG): bis zum kleinen Höchstbetrag. Ohne Pensionskasse: bis zu einem Prozentsatz des Erwerbseinkommens, höchstens bis zum grossen Höchstbetrag (BVV 3 Art. 7 Abs. 1 Bst. a und b; KS 18a, Ziffern 5.4 und 5.5). Massgebliches Erwerbseinkommen: bei Angestellten der Bruttolohn nach Abzug der Beiträge an AHV, IV, EO und ALV, bei Selbständigen der Saldo der Erfolgsrechnung nach Abzug der persönlichen Beiträge an AHV, IV und EO (WL 2025, S. 192; KS 18a, Ziffer 5.5). Ohne Pensionskasse rechnet TaxBear den Höchstbetrag nur für Selbständige ohne Lohn und ohne Erwerbsersatzeinkommen; sonst zeigt es die Berechnungsweise (Entscheidungsprotokoll vom 2026-12-12, Task 2.4).
  3. Abziehbar sind nur Beiträge, die im Steuerjahr tatsächlich einbezahlt wurden (WL 2a, Ziffer 13), und zwar zu einem Zeitpunkt, in dem die Person noch erwerbstätig ist (KS 18a, Ziffer 5.7 Bst. e). Beim Kanton: BVV 3 Art. 7 Abs. 1; TaxInfo «Beiträge an die Säule 3a», Ziffer 4.1 (nach der Pensionierung grundsätzlich keine Einzahlungen mehr; in den Beispielen Abzug, «sofern Einzahlung bis» zum Ende der Anstellung bzw. des Jahres erfolgte) (Task 1.8b).
  4. Beiträge längstens bis zu einer Frist nach Erreichen des Referenzalters (BVV 3 Art. 7 Abs. 3). Nach dem Referenzalter nur bei weiterer Erwerbstätigkeit; der Höchstbetrag hängt dann davon ab, ob die Person noch aktiv bei einer Vorsorgeeinrichtung versichert ist (kleiner Höchstbetrag) oder nur noch passiv als Rentenbezügerin oder Rentenbezüger (Prozentsatz des Erwerbseinkommens bis zum grossen Höchstbetrag) (KS 18a, Ziffer 5.7 Bst. f). Die Wegleitung 2025 nennt dafür Altersjahre für Frauen und Männer (S. 192); massgebend ist die Verordnung.
  5. Im Jahr, in dem die Erwerbstätigkeit endet, ist der volle Beitrag möglich (BVV 3 Art. 7 Abs. 4; KS 18a, Ziffer 5.7 Bst. e).
  6. Bei Mitarbeit im Beruf oder Betrieb des Ehegatten ist eine Säule 3a für den mithelfenden Ehegatten nur zulässig, wenn ein Arbeitsverhältnis über die eheliche Beistandspflicht hinaus nachgewiesen wird und auf seinem Einkommen AHV/IV-Beiträge auf seinen Namen abgerechnet werden (KS 18a, Ziffer 5.7 Bst. a). Wer eine IV-Rente bezieht und daneben ein AHV-pflichtiges Erwerbseinkommen erzielt, kann eine Säule 3a bilden (KS 18a, Ziffer 5.7 Bst. c). Beide Fälle nennt nur das KS 18a; im Katalog gelten sie deshalb nur für den Bund (Task 1.8b).
  7. Zu hohe Beiträge sind nicht abziehbar. Die Veranlagungsverfügung weist das aus, und die Steuerverwaltung fordert die Person danach schriftlich auf, das Vorsorgekonto bereinigen zu lassen (TaxInfo «Beiträge an die Säule 3a», Ziffer 2).
- Belege: Bescheinigung der Bank oder Versicherung; ohne sie kein Abzug (WL 2025, S. 192; BVV 3 Art. 8 Abs. 1).
- Parameter: `saeule3a.max_mit_pk`, `saeule3a.max_ohne_pk`, `saeule3a.prozent_ohne_pk`, `saeule3a.jahre_nach_referenzalter`
- Unterschiede Kanton und Bund: keine; BVV 3 gilt für beide.
- Einseitig: Die AHV/IV-Pflicht (Bedingung 1), Bedingung 6, die IV-Rente neben einem AHV-pflichtigen Erwerbseinkommen und die Einzahlungsfrist Selbständiger nennen nur Quellen des Bundes; im Katalog gelten sie nur für den Bund (Task 1.8b).
- 2027: neue Höchstbeträge (plan.md, Abschnitt 4b).
- Tipp fürs nächste Jahr `einzahlen` (Task 4.1b; Entscheidungsprotokoll vom 2026-12-14): wenn die Person im Steuerjahr sicher zu Beiträgen berechtigt ist und keine Beiträge angibt. Sicher berechtigt heisst: Erwerbseinkommen oder Erwerbsersatzeinkommen, keine offene Antwort und kein «Bitte prüfen» zur Berechtigung, und das Steuerjahr liegt nicht nach dem Jahr, in dem sie das Referenzalter erreicht. Der Text nennt die Gutschrift bis Ende des Jahres, den Höchstbetrag des Jahres, die Voraussetzung des Erwerbseinkommens und die Frist nach dem Referenzalter (KS 18a, Ziffern 3 und 5.1; BVV 3 Art. 7 Abs. 1 und 3; TaxInfo «Beiträge an die Säule 3a», Ziffern 1 und 4.1).
- Selbständige:
  - Massgebend ist der Anschluss an eine Vorsorgeeinrichtung der 2. Säule. Wer selbständig ist und für einen unselbständigen Nebenerwerb einer 2. Säule angehört, hat nur den kleinen Höchstbetrag; nach einer Freistellung von der obligatorischen Versicherung für den Nebenerwerb (BVV 2 Art. 1j Abs. 1 Bst. c) gilt der grosse (KS 18a, Ziffer 5.7 Bst. b; TaxInfo «Beiträge an die Säule 3a», Ziffer 1.1).
  - Erwerbseinkommen aus selbständiger Tätigkeit ist der Saldo der Erfolgsrechnung nach den steuerlichen Berichtigungen, nach Abzug der persönlichen AHV/IV/EO-Beiträge, aber ohne Abzug von Beiträgen an anerkannte Vorsorgeformen; dazu gehören auch realisierte Wertzuwachsgewinne auf dem Geschäftsvermögen. Ergibt die Erwerbstätigkeit einen Verlust, gibt es keinen Abzug (KS 18a, Ziffer 5.5; TaxInfo «Beiträge an die Säule 3a», Ziffer 1.2).
  - Auch wer das Geschäftsjahr per Ende Kalenderjahr abschliesst, muss die Beiträge bis Ende des Kalenderjahres einzahlen (KS 18a, Ziffer 5.5). Nur in Quellen des Bundes; beim Kanton gilt Bedingung 3 (Task 1.8b).
  - Wechsel zwischen unselbständiger und selbständiger Tätigkeit im Steuerjahr: für die Zeit mit Pensionskasse bis zum kleinen Höchstbetrag, für die Zeit der Selbständigkeit ohne Pensionskasse bis zum Prozentsatz des selbständigen Erwerbseinkommens, wenn für das Steuerjahr ein Jahresabschluss erstellt ist; insgesamt höchstens der grosse Höchstbetrag (KS 18a, Ziffer 5.7 Bst. g; TaxInfo «Beiträge an die Säule 3a», Ziffer 4.2).
  - Sind die Beiträge in der Geschäftsbuchhaltung verbucht, werden sie als Erfolgskorrektur erfasst und zusätzlich unter «Abzüge / Beiträge 2. Säule / Säule 3a sowie AHV / IV / EO-Beiträge Nichterwerbstätiger» mit Beleg deklariert (WL 2025, S. 55 und 189; Abschnitt L).
  - Quellenbesteuerte Personen machen Beiträge über die nachträgliche ordentliche Veranlagung geltend (KS 18a, Ziffer 5.7 Bst. d; Info «Nachträgliche ordentliche Veranlagung (NOV)», S. 1, «NOV auf Antrag»).

### Säule 3a: Einkauf (Nachzahlung)

- Kennung: `saeule-3a-einkauf`
- Art: Eingabe
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund (BVV 3 Art. 7a gilt für die direkten Steuern von Bund, Kantonen und Gemeinden)
- Ort: offen. Die Wegleitung 2025 nennt den Einkauf nicht, weil er erstmals im Steuerjahr 2026 möglich ist; der Ort folgt mit der Wegleitung 2026 (Frage 4).
- Ziffer VV: – (Die Übersicht 2026 nennt den Einkauf nicht.)
- Rechtsgrundlage: BVV 3 Art. 7a, 7b und 8 Abs. 2, Übergangsbestimmung zur Änderung vom 6. November 2024; KS 18a, Ziffer 5.6; WL 2a, Ziffer 13; StG Art. 38 Abs. 1 Bst. e; DBG Art. 33 Abs. 1 Bst. e; TaxInfo «Beiträge an die Säule 3a (gebundene Vorsorge)», Ziffer 3
- Bedingungen (BVV 3 Art. 7a; KS 18a, Ziffer 5.6):
  1. Im Einkaufsjahr ist die Person zu Beiträgen an die Säule 3a berechtigt und zahlt den für sie zulässigen ordentlichen Beitrag vollständig ein (BVV 3 Art. 7a Abs. 1 Bst. c).
  2. In den Jahren der Rückblickfrist vor dem Einkauf hat sie nicht alle zulässigen Beiträge einbezahlt (BVV 3 Art. 7a Abs. 1 Bst. a). Ausgleichen lassen sich nur Lücken ab dem Jahr, in dem die Änderung vom 6. November 2024 in Kraft trat (Übergangsbestimmung; KS 18a, Ziffer 5.6). Im Steuerjahr 2026 kommt deshalb nur ein Lückenjahr in Frage.
  3. In den Jahren mit Lücke war die Person zu Beiträgen berechtigt und hatte ein AHV-pflichtiges Einkommen (BVV 3 Art. 7a Abs. 1 Bst. b und Art. 7b Abs. 2 Bst. b).
  4. Je Einkaufsjahr höchstens bis zum kleinen Höchstbetrag, auch ohne Pensionskasse, und nicht mehr als die Summe der Lücken (BVV 3 Art. 7a Abs. 2; KS 18a, Ziffer 5.6). Die Begrenzung gilt auch für Selbständige ohne Pensionskasse und auch, wenn im Jahr der Lücke keine Beiträge an die 2. Säule geleistet wurden; Einkaufsjahr ist das Jahr, in dem die Nachzahlung tatsächlich erfolgt (TaxInfo «Beiträge an die Säule 3a», Ziffer 3).
  5. Jede Jahreslücke nur mit einem Einkauf; ein Einkauf kann mehrere Lücken ausgleichen (BVV 3 Art. 7a Abs. 3). Der Einkauf muss nicht in dieselbe Police oder Vereinbarung gehen wie die ordentlichen Beiträge (KS 18a, Ziffer 5.6).
  6. Kein Einkauf nach Bezug der Altersleistung; jeder Bezug ab einer Frist vor dem Referenzalter gilt als Altersleistung (BVV 3 Art. 7a Abs. 4 und Art. 3 Abs. 1; KS 18a, Ziffer 5.6). Nach dem Referenzalter nur mit Erwerbstätigkeit und längstens bis zur Frist nach Art. 7 Abs. 3 (BVV 3 Art. 7a Abs. 5; KS 18a, Ziffern 5.6 und 5.7 Bst. f).
  7. Schriftlicher Antrag an die Einrichtung der Säule 3a mit den Angaben und Bestätigungen nach BVV 3 Art. 7b Abs. 1 und 2; sind die Voraussetzungen erfüllt, genehmigt die Einrichtung die Annahme (BVV 3 Art. 7b Abs. 3).
- Belege: Bescheinigung der Einrichtung mit den Angaben nach BVV 3 Art. 7b Abs. 1 Bst. a bis c (Höhe des Einkaufs, Lückenjahre und ausgeglichene Beträge, in diesen Jahren bereits geleistete Beiträge) und dem Datum des Einkaufs (BVV 3 Art. 8 Abs. 2). Was die Steuerverwaltung verlangt, zeigt erst die Wegleitung 2026.
- Parameter: `saeule3a.max_mit_pk` (Höchstbetrag je Einkaufsjahr; statt eines eigenen Parameters `saeule3a_einkauf.max_je_jahr`), `saeule3a_einkauf.rueckblick_jahre`, `saeule3a_einkauf.erstes_luecken_jahr`, `saeule3a.vorbezug_jahre_vor_referenzalter`, `saeule3a.jahre_nach_referenzalter` (Frist nach dem Referenzalter, Bedingung 6); Entscheidungsprotokoll vom 2026-12-11; dazu `saeule3a.max_ohne_pk` und `saeule3a.prozent_ohne_pk`, mit denen die Regel den vollen ordentlichen Beitrag ohne Pensionskasse prüft (Bedingung 1; Entscheidungsprotokoll vom 2026-12-12, Task 2.4)
- Unterschiede Kanton und Bund: keine.
- Entschieden: Frage 4 (Ort leer bis zur Wegleitung 2026).
- Tipp fürs nächste Jahr `luecke_ausgleichen` (Task 4.1b; Entscheidungsprotokoll vom 2026-12-14): wenn die Person im Steuerjahr sicher zu Beiträgen berechtigt ist (wie beim Tipp der Säule 3a), das Steuerjahr nicht vor `saeule3a_einkauf.erstes_luecken_jahr` liegt und sie keine Beiträge oder weniger als ihren Höchstbetrag einbezahlt hat. Ist der Betrag oder der Höchstbetrag offen, gibt es keinen Tipp. Der Text nennt die Voraussetzungen des Einkaufs ohne Beträge, weil der Höchstbetrag des Einkaufsjahrs gilt (BVV 3 Art. 7a und 7b; KS 18a, Ziffer 5.6; TaxInfo «Beiträge an die Säule 3a», Ziffern 3 bis 3.2).
- 2027: zwei Lückenjahre möglich; Höchstbetrag 2027 (plan.md, Abschnitt 4b).

### Einkauf in die Pensionskasse

- Kennung: `pk-einkauf`
- Art: Eingabe
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Beiträge 2. Säule, Säule 3a sowie AHV/IV/EO-Beiträge von Nichterwerbstätigen > Einkauf 2. Säule (Pensionskasse) (S. 190); Formular 1, Ziffer 1.1 («Beiträge an die 2. Säule, die nicht im Lohnausweis ausgewiesen sind», S. 190 ff.)
- Ziffer VV: – (keine Quelle nennt eine Ziffer)
- Rechtsgrundlage: StG Art. 38 Abs. 1 Bst. d; DBG Art. 33 Abs. 1 Bst. d; BVG Art. 79b; TaxInfo «Berufliche Vorsorge», Ziffern 1.2 und 2.4; für Selbständige TaxInfo «Persönliche Beiträge von selbstständig Erwerbstätigen an die 2. Säule», Ziffer 2.2
- Bedingungen:
  1. Einmalige Beiträge (Einkäufe) im Rahmen des BVG (WL 2025, S. 190; TaxInfo «Berufliche Vorsorge», Ziffer 1.2).
  2. Höchstens bis zur Höhe der reglementarischen Leistungen (BVG Art. 79b Abs. 1). Den möglichen Einkauf berechnet die Vorsorgeeinrichtung (Vorsorgeausweis); sie vermindert ihn um Freizügigkeitsguthaben, um Guthaben der Säule 3a über einem Grenzwert und nach einer (Früh-)Pensionierung in einer anderen Pensionskasse um das dort massgebliche Altersguthaben bzw. das ausbezahlte Alterskapital (WL 2025, S. 190; TaxInfo «Berufliche Vorsorge», Ziffer 1.2).
  3. Nur Einkäufe, die nicht schon im Lohnausweis stehen (WL 2025, S. 190).
  4. Freiwillige Einkäufe erst, wenn Vorbezüge für Wohneigentum zurückbezahlt sind (BVG Art. 79b Abs. 3; TaxInfo «Berufliche Vorsorge», Ziffer 1.2).
  5. Der Abzug ist auch zulässig, wenn im gleichen Jahr Bezüge aus der Säule 3a erfolgten (TaxInfo «Berufliche Vorsorge», Ziffer 1.2).
  6. Hinweis: Leistungen aus einem Einkauf dürfen während einer Sperrfrist nicht als Kapital bezogen werden (BVG Art. 79b Abs. 3). Jeder Kapitalbezug in dieser Frist gilt steuerlich als missbräuchlich, auch wenn Einkauf und Bezug verschiedene Vorsorgeeinrichtungen betreffen; ausgenommen sind Wiedereinkäufe nach einer Scheidung (BVG Art. 79b Abs. 4) und Einkäufe zur Finanzierung einer AHV-Überbrückungsrente (TaxInfo «Berufliche Vorsorge», Ziffer 2.4).
  7. Für Personen, die noch nie einer Vorsorgeeinrichtung angehört haben, und für Personen, die eine Leistung der beruflichen Vorsorge beziehen oder bezogen haben, regelt der Bundesrat den Einkauf (BVG Art. 79b Abs. 2). Für Personen, die aus dem Ausland zuziehen und noch nie einer Vorsorgeeinrichtung in der Schweiz angehört haben, ist der Einkauf beschränkt (TaxInfo «Berufliche Vorsorge», Ziffer 1.2). TaxBear zeigt dazu einen Erklärtext, keine eigene Regel.
- Belege: Den möglichen Einkauf nennt der persönliche Vorsorgeausweis (WL 2025, S. 190). Eine Einzahlungsbestätigung nennen die bernischen Quellen nicht ausdrücklich; TaxBear zeigt sie deshalb nicht (Frage 9).
- Parameter: `pk_einkauf.sperrfrist_jahre` (nur für den Hinweis; der Betrag folgt aus Vorsorgeausweis und Einzahlung)
- Unterschiede Kanton und Bund: keine.
- 2027: BVG Art. 79b unverändert (Wortvergleich der Fassungen ab 1. Januar 2025 und ab 1. Januar 2027); die Fassung 2027 ändert nur Grenzbeträge (Art. 2, 7, 8 und 46) und Fundstellen in Fussnoten. Sie steht im Register 2027 (`ch-bvg`, Task 1.10).
- Selbständige: Einkäufe sind kein Geschäftsaufwand, sondern ein persönlicher Abzug; Beiträge, die zum Zweck eines Einkaufs bezahlt werden, gelten grundsätzlich als Arbeitnehmerbeiträge. Der Entscheid des Bundesgerichts, wonach Selbständige für die AHV auch die Hälfte der Einkäufe als Geschäftsaufwand geltend machen können, ist für das Steuerrecht nicht relevant (TaxInfo «Persönliche Beiträge von selbstständig Erwerbstätigen an die 2. Säule», Ziffer 2.2). Als Geschäftsaufwand verbuchte Einkäufe sind zusätzlich unter «andere nicht zulässige Aufwendungen» zu erfassen (WL 2025, S. 190).

### Beiträge an die 2. Säule, die nicht im Lohnausweis stehen

- Kennung: `bv-beitraege`
- Art: Eingabe; abziehbar ist der ganze Betrag, das Gesetz nennt keinen Höchstbetrag (StG Art. 38 Abs. 1 Bst. d; DBG Art. 33 Abs. 1 Bst. d). Die Erwerbssituation prüft TaxBear nicht; Selbständige geben nur den Arbeitnehmeranteil an. Ob die Beiträge verbucht sind, fragt TaxBear nicht; Bedingung 5 steht auf der Karte (Entscheidungsprotokoll vom 2026-12-13, Task 2.10).
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Beiträge 2. Säule, Säule 3a sowie AHV/IV/EO-Beiträge von Nichterwerbstätigen > Beiträge 2. Säule (Pensionskasse) (S. 191); Formular 1, Ziffer 1.1 («Beiträge an die 2. Säule, die nicht im Lohnausweis ausgewiesen sind», S. 190 ff.). Sind die persönlichen Beiträge in der Geschäftsbuchhaltung enthalten, werden sie bei den Angaben zur selbständigen Erwerbstätigkeit als Erfolgskorrektur erfasst und von dort automatisch als Abzug übernommen (S. 189).
- Ziffer VV: – (Die Übersicht 2026 führt den Abzug nicht.)
- Rechtsgrundlage: StG Art. 38 Abs. 1 Bst. d; DBG Art. 33 Abs. 1 Bst. d; BVG Art. 4, 44 und 66 Abs. 1; TaxInfo «Persönliche Beiträge von selbstständig Erwerbstätigen an die 2. Säule»; TaxInfo «Privatanteil Versicherungsprämien bei Einzelunternehmen bzw. land- und forstwirtschaftlichem Betrieb»
- Bedingungen:
  1. Periodische Beiträge an die 2. Säule im Rahmen des BVG. Beiträge, die in einem Lohnausweis stehen, berücksichtigt die Steuerverwaltung automatisch; anzugeben sind nur die übrigen (WL 2025, S. 191).
  2. Selbständige sind der obligatorischen beruflichen Vorsorge nicht unterstellt und können sich freiwillig versichern (BVG Art. 4 Abs. 1; TaxInfo «Persönliche Beiträge …», Ziffer 1): ohne Personal ausschliesslich bei der Vorsorgeeinrichtung ihres Berufes oder bei der Auffangeinrichtung (BVG Art. 44; Ziffer 1.1), mit Personal auch bei der Vorsorgeeinrichtung ihrer Angestellten (Ziffer 1.2). Sie können sich auch nur in der weitergehenden Vorsorge versichern (BVG Art. 4 Abs. 3; Ziffer 1.1).
  3. Kollektivität: Neben der selbständig erwerbenden Person müssen effektiv weitere Personen im gleichen Vorsorgeplan versichert sein; ein Einzelanschluss an eine Sammeleinrichtung ist nicht zulässig (TaxInfo «Persönliche Beiträge …», Ziffer 1.3, mit Verweis auf BVV 2 Art. 1c Abs. 2).
  4. Bei Selbständigen ist nur der Arbeitnehmeranteil ein persönlicher Abzug (StG Art. 38 Abs. 1 Bst. d; DBG Art. 33 Abs. 1 Bst. d; TaxInfo «Persönliche Beiträge …», Ziffer 2.2). Der Arbeitgeberanteil ist Geschäftsaufwand: der gleiche Anteil, den die Inhaberin oder der Inhaber für das Personal leistet, ohne Personal nach der paritätischen Beitragsfinanzierung ein fester Anteil der ordentlichen periodischen Beiträge (BVG Art. 66 Abs. 1; WL 2025, S. 47; TaxInfo «Persönliche Beiträge …», Ziffer 2.1; TaxInfo «Privatanteil Versicherungsprämien …»).
  5. Sind die persönlichen Beiträge in der Geschäftsbuchhaltung enthalten, gehören sie als Erfolgskorrektur zu den Angaben zur selbständigen Erwerbstätigkeit und werden automatisch als Abzug übernommen (WL 2025, S. 189).
  6. Weicht das Geschäftsjahr vom Kalenderjahr ab und wird der Beitrag zwischen dem Abschlussdatum und dem Jahresende verbucht und bezahlt, zählt der Arbeitgeberanteil zum Aufwand des Geschäftsjahres, das für die folgende Steuerperiode massgebend ist; der Arbeitnehmeranteil mindert das Einkommen des laufenden Steuerjahres (TaxInfo «Persönliche Beiträge …», Ziffer 3). TaxBear zeigt dazu einen Hinweis.
- Belege: Die gesichteten Quellen nennen keine besonderen Belege; das Feld bleibt leer (Frage 9).
- Parameter: `bv_selbstaendige.arbeitgeberanteil_ohne_personal` (fester Anteil ohne Personal; nur für den Erklärtext)
- Unterschiede Kanton und Bund: keine; TaxInfo nennt StG und DBG (Ziffer 2.2).
- 2027: BVG Art. 4, 44 und 66 unverändert in den Fassungen ab 1. Januar 2025 und ab 1. Januar 2027 (plan.md, Abschnitt 4b).
- Einkäufe: Eintrag «Einkauf in die Pensionskasse». Sozialversicherungsbeiträge und Geschäftsaufwand: Abschnitt L.

### AHV/IV/EO-Beiträge Nichterwerbstätiger

- Kennung: `ahv-nichterwerbstaetige`
- Art: Eingabe; abziehbar ist der ganze Betrag, das Gesetz nennt keinen Höchstbetrag (StG Art. 38 Abs. 1 Bst. d und f; DBG Art. 33 Abs. 1 Bst. d und f). Die Erwerbssituation prüft TaxBear nicht, weil die Frage Nichterwerbstätigkeit und unbezahlten Erwerbsunterbruch selbst nennt; die Bedingungen stehen auf der Karte (Entscheidungsprotokoll vom 2026-12-13, Task 2.9).
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Beiträge 2. Säule, Säule 3a sowie AHV/IV/EO-Beiträge von Nichterwerbstätigen > AHV/IV/EO-Beiträge von Nichterwerbstätigen (S. 193); Formular 2, Ziffer 2.3 («Erwerbsunterbruch, AHV/IV/EO-Beiträge Nichterwerbstätiger»; das Inhaltsverzeichnis nennt S. 32 und 192, der Text steht auf S. 32 und 193)
- Ziffer VV: – (keine Quelle nennt eine Ziffer)
- Rechtsgrundlage: StG Art. 38 Abs. 1 Bst. d und f; DBG Art. 33 Abs. 1 Bst. d und f; WL 2a, Ziffer 15
- Bedingungen:
  1. Beiträge an AHV, IV und EO, die die Person wegen Nichterwerbstätigkeit oder wegen eines unbezahlten Erwerbsunterbruchs geleistet hat (WL 2025, S. 193).
  2. Ein Erwerbsunterbruch liegt nur vor, wenn in der erwerbslosen Zeit keine Ersatzeinkünfte (z. B. Arbeitslosenversicherung, Erwerbsausfallentschädigung) bezogen wurden (WL 2025, S. 32).
- Belege: Die Quellen nennen keine besonderen Belege; das Feld bleibt leer (Frage 9).
- Parameter: keine.
- Unterschiede Kanton und Bund: keine.
- 2027: keine Änderung bekannt.

## C Versicherungen

### Versicherungsabzug, inkl. Zuschläge je Kind oder unterstützte Person

- Kennung: `versicherungsabzug`
- Art: Eingabe der Prämien; die Summe aus Prämien und Sparzinsen wird automatisch auf den zulässigen Abzug gekürzt (WL 2025, S. 194). Bund: immer die effektiven Kosten bis zum Höchstbetrag, kein Pauschalabzug (TaxInfo «Versicherungsabzug», Abschnitt «Direkte Bundessteuer»). Kanton: mit Abzug von Beiträgen an die 2. Säule oder die Säule 3a ein fester Betrag, unabhängig von den effektiven Prämien; ohne solche Abzüge die effektiven Kosten bis zum höheren Höchstbetrag (StG Art. 38 Abs. 1 Bst. g Ziff. 1 bis 3; TaxInfo «Versicherungsabzug», Abschnitt «Kantons- und Gemeindesteuer»: «(fix)» bzw. «bis … (effektiv)»; Übersicht 2026, Zeile 4.2)
- Bezug: Haushalt (Beträge für Verheiratete «zusammen» und für übrige Personen: StG Art. 38 Abs. 1 Bst. g Ziff. 1; beim Bund für das Ehepaar insgesamt: KS 30, Ziffer 7); Zuschlag je Kind, beim Bund auch je unterstützte Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Prämien für Krankenkasse, Invaliden- und Unfallversicherung, Säule 3b sowie erhaltene Zinsen aus Sparkapitalien (S. 194–197); Formular 4, Ziffer 4.2 (S. 171 und 194 ff.). Die Zuschläge folgen aus den Angaben zu Kindern und unterstützten Personen (Abschnitte J und K).
- Ziffer VV: 4.2 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 1 Bst. g, Art. 40 Abs. 8 und 9; Bund DBG Art. 33 Abs. 1 Bst. g und Abs. 1bis, WL 2a, Ziffer 14, KS 30, Ziffer 7; TaxInfo «Versicherungsabzug»; MB 12, Ziffern 4 und 8
- Bedingungen:
  1. Prämien für Krankenkasse, private Unfall- und Invalidenversicherung, abzüglich erhaltener Prämienverbilligungen (WL 2025, S. 195; TaxInfo «Versicherungsabzug»; KS 30, Ziffer 7). Prämien der Säule 3b werden unter «Übriges Vermögen / Kapital- und Rentenversicherungen (Säule 3b)» erfasst (WL 2025, S. 196). Zinsen aus Sparkapitalien werden automatisch aus den Angaben zu Bankkonten, Obligationen und Kassenscheinen sowie privaten Darlehen übernommen (WL 2025, S. 197). Die Prämien der Säule 3b zählen in den Abzug (StG Art. 38 Abs. 1 Bst. g; DBG Art. 33 Abs. 1 Bst. g; WL 2a, Ziffer 14; TaxInfo «Versicherungsabzug», Einleitung; Frage 24).
  2. Höchstbetrag je nach Zivilstand: Verheiratete oder übrige Personen (StG Art. 38 Abs. 1 Bst. g Ziff. 1 und 2; DBG Art. 33 Abs. 1 Bst. g). Beim Bund gelten Verwitwete, Geschiedene, Getrennte und Ledige als übrige Personen, auch Einelternfamilien; massgebend sind die Verhältnisse am Ende des Steuerjahres (WL 2a, Ziffer 14).
  3. Höherer Höchstbetrag für Steuerpflichtige, die keine Beiträge an die 2. Säule oder die Säule 3a abziehen (StG Art. 38 Abs. 1 Bst. g Ziff. 3; DBG Art. 33 Abs. 1bis Bst. a; WL 2a, Ziffer 14; TaxInfo «Versicherungsabzug»; Übersicht 2026, Zeile 4.2 «mit / ohne Pensionskasse oder Säule 3a»). Ehepaare, in denen nur eine Person vorsorgt: Frage 5. Ob beim Kanton ohne Vorsorge der feste Betrag als Mindestbetrag gilt: Frage 15. Beiträge an AHV, IV und EO, auch die von Nichterwerbstätigen, zählen dabei nicht als Beiträge an die Vorsorge: Das DBG nennt «Beiträge nach Absatz 1 Buchstaben d und e», wozu dem Wortlaut nach auch Beiträge an AHV und IV gehören; die Wegleitung 2a (Ziffer 14) und das StG nennen nur die 2. Säule und die Säule 3a (Entscheidungsprotokoll vom 2026-12-13, Task 2.9).
  4. Zuschlag je Kind, für das ein Kinderabzug zulässig ist, beim Kanton und beim Bund (StG Art. 38 Abs. 1 Bst. g Ziff. 4; DBG Art. 33 Abs. 1bis Bst. b; WL 2a, Ziffer 14; TaxInfo «Versicherungsabzug»; MB 12, Ziffer 4). Wer nur den halben Kinderabzug geltend machen kann, erhält den halben Zuschlag (TaxInfo «Versicherungsabzug»; MB 12, Ziffer 4; KS 30, Ziffer 7). Beim Kanton teilen sich die Eltern den Zuschlag auch, wenn für ein gemeinsames volljähriges Kind der eine den Kinderabzug und der andere den Unterstützungsabzug hat (StG Art. 40 Abs. 9; MB 12, Ziffer 4). Wem der Kinderabzug zusteht, regelt Abschnitt I.
  5. Zuschlag je unterstützte Person nur beim Bund, für jede Person, für die der Unterstützungsabzug zulässig ist (DBG Art. 33 Abs. 1bis Bst. b; TaxInfo «Versicherungsabzug»; MB 12, Ziffer 8 und ergänzende Hinweise zu den Ziffern 13 und 14).
  6. Bund, gemeinsames volljähriges Kind in Ausbildung, beide Eltern leisten Unterhalt: Beide können den Zuschlag geltend machen, wenn sie die Voraussetzungen des Kinder- bzw. Unterstützungsabzugs erfüllen und nachweisen, dass sie abzugsfähige Versicherungsprämien für das Kind bezahlt haben; gelingt der Nachweis nur einem, erhält nur dieser den Zuschlag (KS 30, Ziffern 14.10.2 und 14.13.2). MB 12 nennt den Prämiennachweis nicht (Frage 12).
- Belege: Die Quellen nennen keine besonderen Belege; der berücksichtigte Betrag steht in der Veranlagungsverfügung (WL 2025, S. 194). Beim Bund für den Zuschlag nach Bedingung 6 der Nachweis der Prämien (KS 30, Ziffer 14.10.2).
- Parameter: `versicherungsabzug.verheiratet_mit_vorsorge`, `versicherungsabzug.verheiratet_ohne_vorsorge`, `versicherungsabzug.uebrige_mit_vorsorge`, `versicherungsabzug.uebrige_ohne_vorsorge`, `versicherungsabzug.zuschlag_kind`, `versicherungsabzug.zuschlag_unterstuetzte_person` (Bund); für den Anteil am Kinderabzug auch `kinder.volljaehrigkeit_alter`, `kinderabzug.volljaehrig_einkommen_grenze`, `kinderabzug.volljaehrig_vermoegen_grenze` und `kinderabzug.richtalter_erstausbildung` (Kanton), für die Berechtigung zur Säule 3a `saeule3a.max_mit_pk`, `saeule3a.max_ohne_pk`, `saeule3a.prozent_ohne_pk` und `saeule3a.jahre_nach_referenzalter` (Entscheidungsprotokoll vom 2026-12-13); für den Unterstützungsabzug von Kindern und unterstützten Personen auch `unterstuetzungsabzug.betrag`, `unterstuetzung.einkommen_grenze_alleinstehend`, `unterstuetzung.einkommen_grenze_verheiratet`, `unterstuetzung.einkommen_zuschlag_kind` und `unterstuetzung.vermoegen_grenze` (Entscheidungsprotokoll vom 2026-12-13, Task 2.8)
- Unterschiede Kanton und Bund: Kanton mit Vorsorge fester Betrag, Bund immer effektiv; Beträge; Zuschlag je unterstützte Person nur beim Bund; Aufteilung beim volljährigen Kind (Bedingungen 4 und 6).
- Einseitig: Wer als übrige Person gilt, nennt nur die Wegleitung 2a; den Nachweis der Prämien für ein volljähriges Kind nur das KS 30; den privaten Anteil der Versicherungen Selbständiger nur TaxInfo (Abschnitt L).
- Selbständige: Prämien der Inhaberin oder des Inhabers für Krankenkasse, Kollektivversicherung, reine Todesfallrisikoversicherung und Lebensversicherungen sind ganz oder teilweise Privataufwand; den privaten Anteil macht die Person in diesem Abzug geltend (TaxInfo «Privatanteil Versicherungsprämien bei Einzelunternehmen bzw. land- und forstwirtschaftlichem Betrieb», Fussnote 2 der Tabelle; Abschnitt L).
- Entschieden: Frage 5 (höherer Höchstbetrag nur, wenn in der gemeinsamen Steuererklärung keine Vorsorgebeiträge abgezogen werden, sonst der tiefere mit «Bitte prüfen»), Frage 24 (die Prämien der Säule 3b zählen) und Frage 15 (beim Kanton gilt der feste Betrag auch ohne Vorsorge als Mindestbetrag; bis zur Wegleitung 2026 mit Hinweis).
- 2027: keine Änderung in DBG und StG; Beträge aus den Quellen 2027 bestätigen (Task 1.11).

## D Gesundheit

### Krankheits- und Unfallkosten

- Kennung: `krankheitskosten`
- Art: Eingabe, effektive Kosten; Pauschale bei Zöliakie (Kanton) bzw. bei andauernder, lebensnotwendiger Diät (Bund); abziehbar nur der Teil über dem Selbstbehalt, den die Steuerverwaltung berechnet (WL 2025, S. 204; TaxInfo «Krankheits- und Unfallkosten», Ziffer 3)
- Bezug: Haushalt (eigene Kosten, Kosten der Kinder mit Kinderabzug und der unterhaltenen Personen) · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Krankheits- und Unfallkosten (S. 204); Formular 5, Ziffer 5.4
- Ziffer VV: 5.4 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 38a Abs. 1 Bst. b; Bund DBG Art. 33 Abs. 1 Bst. h, KS 11 (Ziffern 3 und 5), WL 2a, Ziffer 21.1; TaxInfo «Krankheits- und Unfallkosten», «Aufenthalt in einem Alters- oder Pflegeheim»
- Bedingungen:
  1. Kosten im Steuerjahr in Rechnung gestellt und selbst getragen, nicht von Krankenkasse oder anderen (WL 2025, S. 204; KS 11, Ziffer 5.1). Kinder, für die kein Kinderabzug mehr gewährt wird, machen ihre Kosten selbst geltend (WL 2025, S. 204).
  2. Kosten für Massnahmen zur Erhaltung oder Wiederherstellung der körperlichen oder psychischen Gesundheit, z. B. ärztliche Behandlung, Spital, Medikamente, Impfungen, medizinische Apparate, Brillen und Kontaktlinsen, Therapien (WL 2025, S. 204; KS 11, Ziffer 3.2); Zahnbehandlungen ohne rein kosmetische, ärztlich verordnete Medikamente und ärztlich verordnete, von der Krankenkasse anerkannte Heilmassnahmen (TaxInfo «Krankheits- und Unfallkosten», Ziffern 4.1 und 4.2).
  3. Krankheitsbedingte Pflegekosten, nicht aber der Anteil für Haushaltführung, Unterkunft und Verpflegung (TaxInfo «Krankheits- und Unfallkosten», Ziffern 4.3 und 5); unentgeltlich erbrachte Pflege ist nicht abziehbar (KS 11, Ziffer 3.2.6).
  4. Nicht abziehbar: Kosten ohne unmittelbaren Zusammenhang mit der Krankheit (z. B. Fahrten zur Ärztin, Besuche), Prävention und körperliches Wohlbefinden (z. B. Fitness-Abonnement, nicht ärztlich verordnete Medikamente), Krankenkassenprämien (WL 2025, S. 204; TaxInfo «Krankheits- und Unfallkosten», Ziffer 5). Ausnahmen: Dentalhygiene (TaxInfo, Ziffer 4.4); effektive Transportkosten (z. B. Taxi, Krankenwagen, Rega), wenn wegen der Krankheit oder des Unfalls weder der öffentliche Verkehr noch ein privates Fahrzeug benützt werden kann (TaxInfo, Ziffer 5).
  5. Pflegekosten im Heim für Personen ohne Behinderung: als Krankheitskosten; als Pflegekosten gelten bis zur Grenze der Behinderung die gesamten Heimkosten abzüglich der Kosten der untersten Pflegestufe, und weitere Krankheitskosten werden hinzugerechnet (TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim», Ziffer 2). KS 11, Ziffer 3.2.7, beschreibt es so: Heimkosten sind grundsätzlich Lebenshaltungskosten, separat in Rechnung gestellte Pflegekosten sind Krankheitskosten. Ab der Grenze gelten die Heimkosten als behinderungsbedingt (siehe dort).
  6. Kanton: Bei Zöliakie eine Pauschale ohne Nachweis der tatsächlichen Kosten, mit einmaligem ärztlichem Attest (WL 2025, S. 204; TaxInfo «Krankheits- und Unfallkosten», Ziffer 2); andere Mehrkosten einer Ernährungsumstellung (z. B. Diät) effektiv (TaxInfo, Ziffer 4.3). Bund: Mehrkosten einer ärztlich angeordneten, lebensnotwendigen Diät; bei andauernder Diät anstelle der effektiven Kosten eine Pauschale, nicht aber bei Diabetes (KS 11, Ziffer 3.2.10).
  7. Abziehbar ist nur der Teil über dem Selbstbehalt, einem Prozentsatz der um die Aufwendungen verminderten Einkünfte (StG Art. 38a Abs. 1 Bst. b; DBG Art. 33 Abs. 1 Bst. h; KS 11, Ziffer 5.3). Wegleitung und TaxInfo nennen diese Basis «Reineinkommen»: das Bruttoeinkommen abzüglich der Aufwendungen und der allgemeinen Abzüge (WL 2025, S. 204; TaxInfo, Ziffer 3). Die selbst getragenen Kosten werden im vollen Umfang deklariert; den Selbstbehalt berechnet die Steuerverwaltung (TaxInfo, Ziffer 3).
- Belege: Zusammenstellung der Kosten; Arztzeugnisse, Rechnungen und Belege der Krankenkasse aufbewahren und auf Verlangen einreichen (TaxInfo «Krankheits- und Unfallkosten», Ziffer 2); Nachweis nach KS 11, Ziffer 6.
- Parameter: `krankheitskosten.selbstbehalt_prozent`, `krankheitskosten.pauschale_zoeliakie` (Kanton), `krankheitskosten.pauschale_diaet` (Bund), `behinderung.pflegestufe_ohne_behinderung_bis` (Bedingung 5; Kanton seit dem Entscheidungsprotokoll vom 2026-12-11, Bund seit dem vom 2026-12-13); für den Anteil am Kinderabzug auch `kinder.volljaehrigkeit_alter`, `kinderabzug.volljaehrig_einkommen_grenze`, `kinderabzug.volljaehrig_vermoegen_grenze` und `kinderabzug.richtalter_erstausbildung` (Kanton) (Entscheidungsprotokoll vom 2026-12-13)
- Unterschiede Kanton und Bund: Pauschale (Kanton nur Zöliakie, Bund andauernde, lebensnotwendige Diäten ausser Diabetes); Umschreibung der Pflegekosten im Heim (Bedingung 5).
- Hinweis: Eine Diät allein ist keine Behinderung (TaxInfo «Behinderungsbedingte Kosten», Ziffer 2.1).
- Fragen: Pauschale für ein Kind mit halbem Kinderabzug (Frage 35; entschieden: «Bitte prüfen» ohne Betrag).
- 2027: Beim Bund gilt KS 11a statt KS 11 (KS 11a, Ziffer 7). Kanton: TaxInfo «Krankheits- und Unfallkosten» nennt KS 11a nur unter «Vgl. auch» («ab Steuerjahr 2027»); der Text der Seite folgt noch KS 11. Beim Kanton gelten deshalb StG und TaxInfo wie bisher; wo KS 11a abweicht (Liste unten), zeigt TaxBear «Bitte prüfen» mit Hinweis auf beide Quellen (Entscheidungsprotokoll vom 2026-12-11; Task 7.5 prüft es mit der Wegleitung 2027). Änderungen gegenüber KS 11 (Wortvergleich der beiden Fassungen):
  - Nicht abziehbar sind neu ausdrücklich Kosten, die ein Spitalaufenthalt einspart (z. B. Spitalkostenbeiträge für die Verpflegung), und Komfort ohne medizinische Indikation (z. B. Hotellerie der halbprivaten oder privaten Abteilung, Zimmer-Upgrade). Augenlasern ist neu als Beispiel abziehbarer Kosten genannt (Ziffer 3.1).
  - Heilbehandlungen: neu auch Ernährungsberatung und -therapie; eine ärztliche Verordnung setzt eine vorgängige konkrete Anordnung voraus, eine allgemeine Empfehlung genügt nicht (Ziffer 3.2.2).
  - Alternativmedizin: neu umschrieben als Komplementärmedizin und Behandlungen kantonal anerkannter Naturheilpraktikerinnen und Naturheilpraktiker; Voraussetzung ist, dass eine nach kantonaler Praxis anerkannte Person die Behandlung durchführt (KS 11: verordnet) (Ziffer 3.2.4).
  - Heim: Bei einem Pflegebedarf «bis» zu einer Anzahl Minuten (KS 11: «weniger als») gilt der Heimaufenthalt als nicht medizinisch indiziert (Ziffer 3.2.7; Frage 6).
  - Fortpflanzungshilfen: auch das Einfrieren von Eizellen; nur wenn krankheitsbedingt, medizinisch indiziert und nach dem FMedG zulässig (Ziffer 3.2.8).
  - Ernährung: «Besondere Ernährungskosten» (Sonderernährung) statt Diäten; eine allgemein empfohlene, gesundheitsbewusste Ernährung ist nicht abziehbar. Die Pauschale gilt je erkrankte Person, ohne die Bedingung «andauernd» und ohne Ausschluss bei Diabetes; sie wird beim Selbstbehalt berücksichtigt und entfällt, wenn Ergänzungsleistungen die Kosten decken (Ziffern 3.2.10, 5.1 und 5.3).
  - Kosten aus Bescheinigungen der Krankenkasse, die keine Krankheits- oder Unfallkosten im Sinne des Kreisschreibens sind, sind nicht abziehbar (Ziffer 5.1).
  - Kinder: ausdrücklich auch die Krankheits- und Unfallkosten minderjähriger oder in Ausbildung stehender Kinder (Ziffer 5.2.1).
  - Nachweis: zusätzlich Zahlungsnachweise und Verfügungen der Sozialversicherungsträger (Ziffer 6).
  - Parameter: Die Pauschale für Diäten wird zur Pauschale für besondere Ernährung, mit neuem Betrag (Name in Task 1.5).

### Behinderungsbedingte Kosten

- Kennung: `behinderungskosten`
- Art: Eingabe; effektive Kosten ohne Selbstbehalt oder, je nach Art der Behinderung, eine Pauschale (WL 2025, S. 205 und 207; KS 11, Ziffern 4.4 und 5.3; TaxInfo «Behinderungsbedingte Kosten», Ziffern 1 und 3.4)
- Bezug: Haushalt (eigene Kosten, Kosten der Kinder mit Kinderabzug und der unterhaltenen Personen); Pauschalen je Person mit Behinderung · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Behinderungsbedingte Kosten / Pflegekosten, mit «Heimaufenthalt» und «Pauschalabzug» (S. 205–207); Formular 5, Ziffer 5.5
- Ziffer VV: – (Die Übersicht 2026 führt den Abzug nicht; TaxInfo nennt nur die Ziffer 5.5 der Steuererklärung.)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 1 Bst. i; Bund DBG Art. 33 Abs. 1 Bst. hbis, KS 11 (Ziffern 4 und 5), WL 2a, Ziffer 15; TaxInfo «Behinderungsbedingte Kosten», «Aufenthalt in einem Alters- oder Pflegeheim»
- Bedingungen:
  1. Person mit Behinderung im Sinne des Behindertengleichstellungsgesetzes. In jedem Fall: Bezug von IV-Leistungen, Hilflosenentschädigung oder Hilfsmitteln; Heimbewohnende und Spitex-Patientinnen und -Patienten ab einem Pflege- und Betreuungsaufwand von einer Mindestzahl Minuten pro Tag, bei Heimbewohnenden ab einer Pflegestufe; Hörverlust und Sehbehinderung ab den Schwellen der Quellen (WL 2025, S. 205 und 206; KS 11, Ziffer 4.1; TaxInfo «Behinderungsbedingte Kosten», Ziffer 2.1). Eine Seh- oder Hörschwäche, die eine Brille oder ein Hörgerät einfach behebt, ist keine Behinderung (TaxInfo, Ziffer 2.1).
  2. Kosten, die durch die Behinderung verursacht sind, z. B. ambulante Pflege, Pflege im Heim oder in Tagesstrukturen, Therapien, Haushaltshilfe und Kinderbetreuung, Transporte zum Arzt, zur Therapie oder zur Tagesstätte (WL 2025, S. 205; KS 11, Ziffer 4.3; TaxInfo, Ziffer 3.3). Nicht abziehbar sind Lebenshaltungskosten: Nahrung, Kleidung, Unterkunft, Gesundheitspflege, Freizeit und Vergnügen, Luxusausgaben (WL 2025, S. 205 und 206).
  3. Abgrenzung zu den Krankheitskosten: Gesundheitskosten gelten nur als behinderungsbedingt, wenn sie ihre Ursache in der Behinderung haben; sonst sind sie Krankheitskosten mit Selbstbehalt (TaxInfo, Ziffer 3.2).
  4. Heim: Ab der Grenze gelten die gesamten Heimkosten abzüglich einer Pauschale für Lebenshaltungskosten als behinderungsbedingt; unter der Grenze bei Personen mit Behinderung nur, wenn der Heimaufenthalt direkt auf die Behinderung zurückgeht (WL 2025, S. 206; TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim», Ziffer 3). Tiefere tatsächliche Lebenshaltungskosten werden mit Belegen berücksichtigt; bei sehr hohen Heimkosten in einem eigentlichen Luxusheim behält sich die Steuerverwaltung vor, den Anteil der Lebenshaltungskosten zu erhöhen (TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim», Ziffer 3).
  5. Nur Kosten, die im Steuerjahr in Rechnung gestellt und nicht von Krankenkasse oder anderen übernommen wurden (WL 2025, S. 205; KS 11, Ziffer 5.1; TaxInfo, Ziffer 4).
  6. Pauschalen anstelle der effektiven Kosten bei Hilflosenentschädigung (leichten, mittleren, schweren Grades), bei Dialyse, bei Gehörlosigkeit und bei Blindheit; damit sind sämtliche behinderungsbedingten Kosten abgegolten, zusätzliche Pflege- oder Heimkosten sind nicht abziehbar, und Leistungen Dritter werden nicht abgezogen (WL 2025, S. 207; TaxInfo, Ziffer 3.4; KS 11, Ziffer 4.4). Die Pauschale für Blinde nennen nur Wegleitung und TaxInfo, nicht KS 11 (Frage 11). Deklariert werden der Betrag und der Vermerk «Pauschale» mit ihrer Bezeichnung (TaxInfo, Ziffer 3.4).
  7. Unterhaltene Personen: Kosten nur, soweit sie den Unterstützungsabzug übersteigen, und nur effektiv (TaxInfo, Ziffer 2.2; KS 11, Ziffer 5.2.2; TaxInfo «Unterstützungsbedürftige erwerbsunfähige Personen», Ziffer 7.4; Abschnitt K). Die Pauschalen gelten laut TaxInfo nur für minderjährige Kinder (Ziffer 2.2), laut KS 11 auch für Kinder in Ausbildung (Ziffer 5.2.1); die Quellen zum Teil Familie äussern sich dazu nicht (Frage 10). Kinder und geschiedene oder getrennt lebende Ehegatten, für die Unterhaltsbeiträge abgezogen werden, gelten nicht als unterhaltene Personen (TaxInfo, Ziffer 2.2). Beim Kanton gilt der Unterstützungsabzug auch für die Mehrkosten behinderter Nachkommen (StG Art. 40 Abs. 5 Satz 2; Abschnitt K).
  8. Kein Selbstbehalt (KS 11, Ziffer 5.3; TaxInfo, Ziffer 1).
- Belege: Kosten einzeln je Rechnung oder als Liste; bei der ersten Geltendmachung von Heimkosten eine Kopie des Tarifausweises (WL 2025, S. 205 und 206). Ärztliche Bescheinigungen, Rechnungen und Versicherungsbelege aufbewahren und nur auf Verlangen einreichen (TaxInfo, Ziffer 3.4); Nachweis nach KS 11, Ziffer 6.
- Parameter: `behinderung.pflegeminuten_tag`, `behinderung.pflegestufe_ohne_behinderung_bis` (höchste Stufe ohne Behinderung), `behinderung.hoerverlust_db`, `behinderung.sehrest_prozent`, `behinderung.heim_lebenshaltung_eine_person`, `behinderung.heim_lebenshaltung_beide_ehegatten` (Namen nach TaxInfo; Entscheidungsprotokoll vom 2026-12-11), `behinderung.pauschale_he_leicht`, `behinderung.pauschale_he_mittel`, `behinderung.pauschale_he_schwer`, `behinderung.pauschale_dialyse`, `behinderung.pauschale_gehoerlos`, `behinderung.gehoerlos_db`, `behinderung.pauschale_blind`, `behinderung.blind_sehrest_prozent` (beide: beim Bund «Bitte prüfen», Frage 11); für den Anteil am Kinderabzug auch `kinder.volljaehrigkeit_alter`, `kinderabzug.volljaehrig_einkommen_grenze`, `kinderabzug.volljaehrig_vermoegen_grenze` und `kinderabzug.richtalter_erstausbildung` (Kanton) (Entscheidungsprotokoll vom 2026-12-13); für unterhaltene Personen auch `unterstuetzungsabzug.betrag`, `unterstuetzung.einkommen_grenze_alleinstehend`, `unterstuetzung.einkommen_grenze_verheiratet`, `unterstuetzung.einkommen_zuschlag_kind` und `unterstuetzung.vermoegen_grenze` (Entscheidungsprotokoll vom 2026-12-13, Task 2.8)
- Unterschiede Kanton und Bund: Den Unterstützungsabzug für die Mehrkosten behinderter Nachkommen gibt es nur beim Kanton (StG Art. 40 Abs. 5 Satz 2; Abschnitt K). In den Kategorien laut Wegleitung und KS 11 2026 keine; offen ist, ob die Pauschale für Blinde auch beim Bund gilt; TaxBear zeigt sie dort mit «Bitte prüfen» (Frage 11). Für unterhaltene Personen zählen die Kosten über dem Unterstützungsabzug; er ist beim Kanton und beim Bund verschieden hoch (Bedingung 7; Abschnitt K).
- Einseitig: Dass die Pauschalen bei Kindern nur für minderjährige gelten, nennt nur TaxInfo (Frage 10).
- Fragen:
  - Grenze beim Heim: Nach der Pflegestufe stimmen Wegleitung und TaxInfo überein. Bei der Pflegezeit nennen Wegleitung, KS 11 und TaxInfo «Behinderungsbedingte Kosten» «mindestens» eine Anzahl Minuten, TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim» zählt im System BESA «bis» zu derselben Anzahl als ohne Behinderung (Frage 6; entschieden: nach der Pflegestufe fragen, sonst «Bitte prüfen»).
  - Pauschale für Lebenshaltungskosten im Heim: Die Wegleitung unterscheidet Alleinstehende und Ehepaare (S. 206), TaxInfo unterscheidet, ob eine oder beide Personen eines Ehepaars als behindert gelten (Frage 7; entschieden: TaxInfo folgen).
  - Pauschalen für volljährige Kinder in Ausbildung: Bedingung 7 (Frage 10; entschieden: beim Kanton nur effektive Kosten, beim Bund 2026 «Bitte prüfen», 2027 neu beurteilen).
  - Pauschale für Blinde beim Bund: Bedingung 6 (Frage 11; entschieden: beim Kanton zeigen, beim Bund «Bitte prüfen»).
  - Mehrere Pauschalen für eine Person: Bedingung 6 (Frage 34; entschieden: «Bitte prüfen» ohne Betrag).
  - Pauschale für ein Kind mit halbem Kinderabzug: Bedingung 7 (Frage 35; entschieden: «Bitte prüfen» ohne Betrag).
- 2027: Beim Bund gilt KS 11a statt KS 11 (Ziffer 7). Beim Kanton gelten StG und TaxInfo wie bisher; wo KS 11a abweicht (Liste unten), zeigt TaxBear «Bitte prüfen» mit Hinweis auf beide Quellen (Entscheidungsprotokoll vom 2026-12-11). Änderungen gegenüber KS 11 (Wortvergleich der beiden Fassungen):
  - Person mit Behinderung: Pflege- und Betreuungsaufwand «mehr als» statt «mindestens» eine Anzahl Minuten (Ziffer 4.1 Bst. d; Frage 6). Neu nennt auch das Kreisschreiben Kriterien, ab denen in der Regel eine Hör- oder Sehbehinderung vorliegt; das Kriterium für die Sehbehinderung weicht von Wegleitung 2025 und TaxInfo ab. Nachweis auch mit einem Entscheid des Sozialversicherungsträgers. Eine Beeinträchtigung, die eine Brille oder ein Hörgerät einfach behebt, gilt nur ohne einen dieser Nachweise nicht als Behinderung (Ziffer 4.1).
  - Luxusausgaben: ausdrücklich auch eine luxuriöse Unterbringung und Verpflegung (Ziffer 4.2).
  - Assistenzkosten: neu auch bei administrativen Tätigkeiten und bei der Hilfe im Haushalt; Haushaltshilfen nur noch mit ärztlicher Bescheinigung (KS 11: Bescheinigung für den uneingeschränkten Abzug, Ziffer 4.3.2); neu eine Umschreibung der Gehörlosigkeit (Schwelle des Hörverlusts oder Nachweis mit Fragebogen); Pauschale für Dolmetscherdienste für Personen ohne Hilflosenentschädigung (Ziffer 4.3.1).
  - Kinderbetreuung: nur für eigene Kinder, mit ärztlicher Bescheinigung und nur, soweit die Kosten den Abzug für Kinderdrittbetreuung übersteigen (Ziffer 4.3.2).
  - Transport: Kilometeransatz nach der EFD-VO; Fahrten zum Arbeitsplatz, soweit die Kosten den Fahrkostenabzug übersteigen (KS 11: nur als Berufskosten); Pauschale für Personen ohne Hilflosenentschädigung, die regelmässig medizinische Einrichtungen aufsuchen müssen (Ziffer 4.3.6).
  - Neu auch Assistenzhunde neben Blindenführhunden (Ziffer 4.3.7). Privatschule: Ist kein Bericht des schulpsychologischen Dienstes erhältlich, genügt ein gleichwertiges Fachgutachten (Ziffer 4.3.10).
  - Pauschalen nach Ziffer 4.4 nur noch bei Hilflosenentschädigung, mit neuen Beträgen; die Pauschalen für Gehörlose und bei Dialyse aus KS 11, Ziffer 4.4, entfallen. Die Pauschalen nach Ziffer 4.4 sind nicht mit denen nach Ziffern 4.3.1 und 4.3.6 kumulierbar (Ziffer 4.4).
  - Leistungen Dritter: Die Pauschalen nach Ziffern 3.2.10, 4.3.1 und 4.3.6 entfallen, wenn Ergänzungsleistungen die Kosten decken; neben Hilflosenentschädigungen werden auch Intensivpflegezuschläge an die effektiven Kosten angerechnet (Ziffer 5.1).
  - Kinder: Ziffer 5.2.1 erwähnt den Pauschalabzug nicht mehr (Frage 10).
  - Parameter: neue Parameter für die Kriterien der Hör- und Sehbehinderung, die Gehörlosigkeit und die Pauschalen für Dolmetscherdienste und Transporte; `behinderung.pauschale_dialyse` und `behinderung.pauschale_gehoerlos` entfallen beim Bund.

## E Zuwendungen

### Vergabungen

- Kennung: `vergabungen`
- Art: Eingabe; die Summe wird automatisch auf den zulässigen Abzug gekürzt (WL 2025, S. 199)
- Bezug: Haushalt · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Spenden an steuerbefreite Institutionen (S. 199); Formular 5, Ziffer 5.3
- Ziffer VV: 5.3 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 38a Abs. 1 Bst. a; Bund DBG Art. 33a, WL 2a, Ziffer 21.2
- Bedingungen:
  1. Freiwillige Leistungen von Geld oder anderen Vermögenswerten an juristische Personen mit Sitz in der Schweiz, die wegen öffentlicher oder gemeinnütziger Zwecke steuerbefreit sind, sowie an Bund, Kantone, Gemeinden und ihre Anstalten (StG Art. 38a Abs. 1 Bst. a; DBG Art. 33a; WL 2025, S. 199).
  2. Keine Zeitspenden (WL 2025, S. 199).
  3. Im Steuerjahr zusammen mindestens ein Mindestbetrag; höchstens ein Prozentsatz der um die Aufwendungen verminderten Einkünfte (StG Art. 38a Abs. 1 Bst. a; DBG Art. 33a), in Wegleitung und Übersicht «Reineinkommen» genannt (WL 2025, S. 199; Übersicht 2026, Zeile 5.3).
- Belege: für jede Spende ein Beleg (WL 2025, S. 199).
- Parameter: `vergabungen.min`, `vergabungen.max_prozent`
- Unterschiede Kanton und Bund: keine in den Bedingungen (Übersicht 2026, Zeile 5.3).
- 2027: keine Änderung bekannt.

### Mitgliederbeiträge und Zuwendungen an politische Parteien

- Kennung: `parteibeitraege`
- Art: Eingabe
- Bezug: Kanton je Person, bei Ehepaaren je Ehegatte bis zum Höchstbetrag; Bund einmal je Steuererklärung, auch bei Ehepaaren (WL 2025, S. 198) · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Mitgliederbeiträge und Spenden an politische Parteien (S. 198); Formular 4, Ziffer 4.4
- Ziffer VV: 4.4 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 1 Bst. m; Bund DBG Art. 33 Abs. 1 Bst. i, WL 2a, Ziffer 15
- Bedingungen:
  1. Mitgliederbeiträge und freiwillige Zuwendungen an eine Partei, die im Steuerjahr im Parteienregister eingetragen ist, in einem kantonalen Parlament vertreten ist oder in einem Kanton bei den letzten Wahlen des kantonalen Parlaments einen Mindestanteil der Stimmen erreicht hat (StG Art. 38 Abs. 1 Bst. m; DBG Art. 33 Abs. 1 Bst. i; WL 2025, S. 198).
  2. Nicht abziehbar: Spenden an einzelne Kandidierende, an Abstimmungs-, Wahl-, Initiativ- oder überparteiliche Komitees und an andere Organisationen wie Gewerkschaften oder Berufsverbände (WL 2025, S. 198).
- Belege: Die bernischen Quellen nennen keine besonderen Belege (Frage 9). Die Wegleitung 2a verlangt Belege für das Formular 2a (Ziffer 15).
- Parameter: `parteibeitraege.max`, `parteibeitraege.mindest_stimmenanteil_prozent`
- Unterschiede Kanton und Bund: Bezug (Kanton je Person, Bund je Steuererklärung) und Höchstbetrag.
- 2027: keine Änderung bekannt.

## F Private Schuldzinsen

- Kennung: `schuldzinsen`
- Art: Eingabe; der zulässige Betrag wird automatisch berechnet (WL 2025, S. 174)
- Bezug: Haushalt · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Schulden und Schuldzinsen > Schuldzinsen (S. 172–174); Formular 4, Ziffer 4.3
- Ziffer VV: – (Die Übersicht 2026 führt den Abzug nicht.)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 1 Bst. a; Bund DBG Art. 33 Abs. 1 Bst. a, WL 2a, Ziffer 11
- Bedingungen:
  1. Private Schuldzinsen wie Hypothekar-, Kredit-, Kontokorrent- und Verzugszinsen, die im Steuerjahr fällig wurden; bezahlt sein müssen sie nicht (WL 2025, S. 174).
  2. Abziehbar bis zum Betrag der steuerbaren Vermögenserträge (z. B. aus Wertschriften, Eigenmietwert, Vermietung) zuzüglich eines festen Betrags (StG Art. 38 Abs. 1 Bst. a; DBG Art. 33 Abs. 1 Bst. a; WL 2025, S. 174). Beim Bund zählen Erträge aus Beteiligungen mit Teilbesteuerung nur im steuerbaren Umfang (WL 2a, Ziffer 11).
  3. Nicht abziehbar: Leasingzinsen, auch mit Schuldzinsenausweis (WL 2025, S. 174); Baukreditzinsen, weil sie als Anlagekosten gelten (WL 2a, Ziffer 11); Zinsen auf Darlehen, die eine Kapitalgesellschaft einer massgeblich beteiligten oder ihr nahestehenden Person zu Bedingungen gewährt, die erheblich von denen unter Dritten abweichen (StG Art. 38 Abs. 1 Bst. a; DBG Art. 33 Abs. 1 Bst. a).
  4. Zinsen im Zusammenhang mit selbständiger Erwerbstätigkeit gehören in die Geschäftsbuchhaltung (WL 2025, S. 172; Abschnitt L, Checkliste, Posten 12). Umgekehrt dürfen im Finanzaufwand des Geschäfts keine privaten Schuldzinsen enthalten sein; sie gehören zu diesem Abzug (WL 2025, S. 49).
- Belege: Schulden und Zinsen per 31. Dezember im Schuldenverzeichnis angeben (WL 2025, S. 172–174); weitere Belege nennen die bernischen Quellen nicht.
- Parameter: `schuldzinsen.zuschlag` (fester Betrag über den Vermögenserträgen)
- Unterschiede Kanton und Bund: keine; StG und DBG begrenzen gleich, auf die steuerbaren Vermögenserträge mit gleichem Zuschlag (Bedingung 2). Die Wegleitung 2a erläutert dazu, dass teilbesteuerte Beteiligungserträge nur im steuerbaren Umfang zählen; im Katalog steht das in der gleichwertigen Angabe für den Bund.
- Einseitig: Die Baukreditzinsen nennt nur die Wegleitung 2a (Bedingung 3).
- 2027: keine Änderung in DBG und StG (plan.md, Abschnitt 4b).

## G Automatische Abzüge

Diese Abzüge gewährt die Steuerverwaltung von Amtes wegen (Übersicht 2026, Fussnote 2). TaxBear zeigt sie mit dem Status «automatisch»; die Person muss nichts geltend machen.

### Allgemeiner Abzug

- Kennung: `allgemeiner-abzug`
- Art: automatisch
- Bezug: Haushalt (einmal je Steuererklärung; bei Ehepaaren siehe Abzug für Verheiratete) · Steuerart: Einkommen · nur Kanton
- Ort: – (keine Eingabe)
- Ziffer VV: – (Übersicht 2026: ohne Ziffer, Fussnote 2)
- Rechtsgrundlage: StG Art. 40 Abs. 1 Satz 1
- Bedingungen: selbständig veranlagte natürliche Person; Abzug vom Reineinkommen (StG Art. 40 Abs. 1).
- Belege: keine.
- Parameter: `allgemeiner_abzug.betrag`
- Unterschiede Kanton und Bund: nur Kanton.
- 2027: Kanton neu auch ein Abzug vom Vermögen «für jede selbstständig veranlagte natürliche Person» (StG Art. 64 Abs. 1 Bst. c in der Fassung 2027); TaxBear zeigt ihn wie «Abzüge 2027 auf einen Blick» beim allgemeinen Abzug (Entscheidungsprotokoll vom 2026-12-10; plan.md, Abschnitt 4b; Task 2.12).

### Abzug für Verheiratete

- Kennung: `verheiratetenabzug`
- Art: automatisch
- Bezug: Haushalt (Ehepaar; Personen in eingetragener Partnerschaft wie Verheiratete: WL 2025, S. 12; DBG Art. 9 Abs. 1bis) · Steuerart: Kanton Einkommen und Vermögen, Bund Einkommen
- Ort: Eheleute (WL 2025, S. 11 und 12); Formular 1, Ziffer 1.2 («Zivilstand», S. 9 und 12)
- Ziffer VV: – (Übersicht 2026: ohne Ziffer, Fussnote 2)
- Rechtsgrundlage: Kanton Einkommen StG Art. 40 Abs. 1 Satz 2 (Abzug für jeden Ehegatten), Vermögen StG Art. 64 Abs. 1 Bst. a, Stichtag Art. 67 Abs. 3; Bund DBG Art. 35 Abs. 1 Bst. c und Abs. 2, WL 2a, Ziffer 23
- Bedingungen: rechtlich und tatsächlich ungetrennte Ehe (StG Art. 40 Abs. 1, Art. 64 Abs. 1 Bst. a; DBG Art. 35 Abs. 1 Bst. c); gemeinsame Steuererklärung für das ganze Jahr, auch bei Heirat im Lauf des Jahres (WL 2025, S. 11); massgebend sind die Verhältnisse am Ende der Steuerperiode (StG Art. 67 Abs. 3 für die Sozialabzüge, zu denen Art. 40 und 64 gehören; DBG Art. 35 Abs. 2).
- Belege: keine.
- Parameter: `verheiratetenabzug.einkommen`, `verheiratetenabzug.vermoegen` (Kanton)
- Unterschiede Kanton und Bund: Abzug vom Vermögen nur beim Kanton; beim Kanton entspricht der Abzug beim Einkommen dem allgemeinen Abzug für den zweiten Ehegatten (StG Art. 40 Abs. 1 Satz 2; Hinweis); Beträge.
- Hinweis: Beim Kanton entspricht der Abzug für Verheiratete beim Einkommen dem allgemeinen Abzug für den zweiten Ehegatten (StG Art. 40 Abs. 1 Satz 2). Die Übersicht 2026 zeigt ihn als eigene Zeile mit demselben Betrag; TaxBear folgt der Übersicht (zwei Zeilen) und darf den Betrag nicht doppelt zählen.
- 2027: keine Änderung in DBG und StG; Beträge aus den Quellen 2027 bestätigen (Task 1.11).

### Zweiverdienerabzug, inkl. Abzug für Mitarbeit

- Kennung: `zweiverdienerabzug`
- Art: automatisch (WL 2025, S. 13; Übersicht 2026, Fussnote 2)
- Bezug: Haushalt (Ehepaar) · Steuerart: Einkommen · Kanton und Bund
- Ort: Eheleute > «Abzug für Mitarbeit Ehepartner/-in» und «Zweiverdienerabzug» (WL 2025, S. 13); Formular 1, Ziffer 1.2 («Mitarbeit des Ehegatten im Geschäfts- oder Landwirtschaftsbetrieb des Anderen», S. 13)
- Ziffer VV: 2.1 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 2 Bst. a und b; Bund DBG Art. 33 Abs. 2, WL 2a, Ziffer 16; Bemessung bei Kanton und Bund: TaxInfo «Zweiverdienerabzug» und «Abzug für Mitarbeit»
- Bedingungen:
  1. Rechtlich und tatsächlich ungetrennte Ehe, gemeinsame Veranlagung (StG Art. 38 Abs. 2; DBG Art. 33 Abs. 2; WL 2025, S. 13).
  2. Beide Ehegatten erzielen unabhängig voneinander ein Erwerbseinkommen (StG Art. 38 Abs. 2 Bst. a; DBG Art. 33 Abs. 2; WL 2025, S. 13). Vorübergehendes Ersatzeinkommen, z. B. Erwerbsausfallentschädigungen, gilt als Erwerbseinkommen (TaxInfo «Zweiverdienerabzug», Ziffer 1; WL 2a, Ziffer 16). Beim Bund zählen Renten nicht, und es gibt keinen Abzug, wenn die Erwerbstätigkeit einen Verlust ergibt (WL 2a, Ziffer 16).
  3. Mitarbeit: Kanton, wenn ein Ehegatte regelmässig und in beträchtlichem Mass im Beruf oder Betrieb des anderen mitarbeitet (StG Art. 38 Abs. 2 Bst. b); die Wegleitung beschreibt den «Abzug für Mitarbeit» für die Mitarbeit im Geschäfts- oder Landwirtschaftsbetrieb ohne Lohn (WL 2025, S. 13). Bund bei erheblicher Mitarbeit im Beruf, Geschäft oder Gewerbe des anderen oder bei gemeinsamer selbständiger Erwerbstätigkeit: Jedem Ehegatten wird die Hälfte des gemeinsamen Erwerbseinkommens zugewiesen (DBG Art. 33 Abs. 2), sofern die Mitarbeit vertraglich vorgesehen oder durch die Natur der Tätigkeit erforderlich ist (WL 2a, Ziffer 16). Den Abzug für Mitarbeit gibt es, wenn die Ehegatten gemeinsam einen selbständigen Geschäfts- oder Landwirtschaftsbetrieb führen oder einer im Betrieb des anderen regelmässig und beträchtlich ohne Lohn mitarbeitet; beträchtlich ist die Mitarbeit, wenn einer Drittperson dafür ein Lohn mindestens in der Höhe des Abzugs bezahlt werden müsste. Die Mitarbeit ist in der Steuererklärung anzugeben (TaxInfo «Abzug für Mitarbeit», Ziffer 1).
  4. Bemessung: Kanton ein Prozentsatz des Erwerbseinkommens beider Ehegatten bis zu einem Höchstbetrag; bei Bst. a nach Abzug der Gewinnungskosten und der Abzüge nach Art. 38 Abs. 1 Bst. d bis f nicht mehr als das kleinere Erwerbseinkommen (StG Art. 38 Abs. 2). Bund ein Prozentsatz des niedrigeren Erwerbseinkommens mit Mindest- und Höchstbetrag; als Erwerbseinkommen gelten die steuerbaren Einkünfte aus Erwerbstätigkeit abzüglich der Aufwendungen nach DBG Art. 26 bis 31 und der Abzüge nach Abs. 1 Bst. d bis f (DBG Art. 33 Abs. 2). Ist das niedrigere Erwerbseinkommen kleiner als der Mindestbetrag, wird nur dieses abgezogen (WL 2a, Ziffer 16). Zum Erwerbseinkommen beider Ehegatten zählt beim Kanton der Nettolohn bzw. das steuerbare Einkommen aus selbständiger Erwerbstätigkeit, inklusive Kinder- und Familienzulagen; die Berufskosten und Beiträge gehen erst in der Kontrollrechnung beim kleineren Erwerbseinkommen ab, für die TaxInfo die Beiträge an «Pensionskassen (ohne Einkauf)» nennt (TaxInfo «Zweiverdienerabzug», Ziffer 2; Fragen 26 und 30). Bei Mitarbeit nennt TaxInfo beim Kanton keine Kontrollrechnung; beim Bund wird jedem Ehegatten die Hälfte des gemeinsamen Einkommens aus selbständiger Erwerbstätigkeit zugewiesen (TaxInfo «Abzug für Mitarbeit», Ziffer 2).
- Belege: keine.
- Parameter: `zweiverdienerabzug.prozent`, `zweiverdienerabzug.max`, `zweiverdienerabzug.min` (Bund)
- Unterschiede Kanton und Bund: Bemessung (Kanton: Erwerbseinkommen beider; Bund: niedrigeres Erwerbseinkommen) und Beträge; Umschreibung der Mitarbeit (Bedingung 3).
- Einseitig: Renten und eine Erwerbstätigkeit mit Verlust nennt nur die Wegleitung 2a (Bedingung 2).
- Entschieden: Fragen 26 und 30.
- 2027: keine Änderung in DBG und StG; Beträge aus den Quellen 2027 bestätigen (Task 1.11).
- Selbständige: Bezieht der Ehegatte für die Mitarbeit im Betrieb einen Lohn mit Lohnausweis, gilt er als Arbeitnehmer; nur dann können für ihn Beiträge an die Sozialversicherungen geleistet werden (WL 2025, S. 47). Ohne Lohn gilt der Abzug für Mitarbeit (Bedingung 3; WL 2025, S. 13). Familienzulagen für Selbständige gehören unter «Entschädigungen Erwerbsausfall», sonst werden der Abzug für Mitarbeit und der Zweiverdienerabzug nicht korrekt berechnet (WL 2025, S. 13). Säule 3a des mithelfenden Ehegatten: Abschnitt B, «Säule 3a», Bedingung 6.

### Abzug für kleine bis mittlere Einkommen

- Kennung: `kleine-einkommen`
- Art: automatisch (Übersicht 2026, Fussnote 2)
- Bezug: Haushalt; Zuschlag je Kind mit Kinderabzug · Steuerart: Einkommen · nur Kanton
- Ort: – (keine Eingabe)
- Ziffer VV: – (Übersicht 2026: ohne Ziffer)
- Rechtsgrundlage: StG Art. 40 Abs. 6 (selbständig veranlagte Personen) und Abs. 7 (Ehe); das StG nennt ihn «Abzug bei bescheidenem Einkommen» (Art. 40 Abs. 8)
- Bedingungen:
  1. Voller Abzug, solange das anrechenbare Einkommen eine Grenze nicht übersteigt; darüber sinkt der Abzug je Schritt Mehreinkommen um einen festen Betrag (StG Art. 40 Abs. 6 und 7; Übersicht 2026, «Ergänzende Hinweise»).
  2. Anrechenbar ist das steuerbare Einkommen ohne diesen Abzug plus ein Prozentsatz des steuerbaren Vermögens (StG Art. 40 Abs. 6 Bst. a und b).
  3. Zuschlag je Kind, für das der Abzug nach StG Art. 40 Abs. 3 zulässig ist (StG Art. 40 Abs. 6 und 7; Übersicht 2026; MB 12, Ziffer 6). Steht den Eltern der Kinderabzug für ein gemeinsames minderjähriges Kind je hälftig zu, oder hat für ein gemeinsames volljähriges Kind der eine den Kinderabzug und der andere den Unterstützungsabzug, machen sie den Zuschlag je hälftig geltend (StG Art. 40 Abs. 8 und 9; MB 12, ergänzende Hinweise zu den Ziffern 13 und 14; Abschnitt I).
- Belege: keine.
- Parameter: `kleine_einkommen.betrag_alleinstehend`, `kleine_einkommen.betrag_verheiratet`, `kleine_einkommen.zuschlag_kind`, `kleine_einkommen.grenze_alleinstehend`, `kleine_einkommen.grenze_verheiratet`, `kleine_einkommen.vermoegen_prozent`, `kleine_einkommen.reduktion_schritt`, `kleine_einkommen.reduktion_alleinstehend`, `kleine_einkommen.reduktion_verheiratet`; für die Zuschläge je Kind auch `kinder.volljaehrigkeit_alter`, `kinderabzug.volljaehrig_einkommen_grenze`, `kinderabzug.volljaehrig_vermoegen_grenze`, `kinderabzug.richtalter_erstausbildung` und `unterstuetzungsabzug.betrag`, `unterstuetzung.einkommen_grenze_alleinstehend`, `unterstuetzung.einkommen_grenze_verheiratet`, `unterstuetzung.einkommen_zuschlag_kind` und `unterstuetzung.vermoegen_grenze` (Entscheidungsprotokoll vom 2026-12-13, Task 2.8)
- Unterschiede Kanton und Bund: nur Kanton.
- Hinweis: Gibt die Person ihr steuerbares Einkommen und Vermögen beim Kanton an, rechnet TaxBear den Abzug, soweit die Quellen es eindeutig sagen; wo er sinkt, zeigt es nur den Höchstbetrag (Frage 36). Ohne Angabe zeigt es den vollen Abzug als Höchstbetrag mit der Berechnungsweise (spec.md, AK-2.3; Entscheidungsprotokoll vom 2026-12-13, Task 2.8).
- 2027: neue Beträge (Steuergesetzrevision 2027; plan.md, Abschnitt 4b).

## H Nichterwerbstätige und Rentnerinnen und Rentner

Ergebnis: StG und DBG kennen für Nichterwerbstätige und Rentnerinnen und Rentner keinen eigenen Abzug ausser den AHV/IV/EO-Beiträgen Nichterwerbstätiger (`ahv-nichterwerbstaetige`). Die übrigen Abzüge gelten, wenn ihre Bedingungen erfüllt sind. Für diese Gruppen wichtig:

- Wer AHV/IV/EO-Beiträge als nichterwerbstätige Person bezahlt, kann sie abziehen (`ahv-nichterwerbstaetige`; WL 2025, S. 193). Beim Versicherungsabzug zählen diese Beiträge nicht als Beiträge an die Vorsorge (Abschnitt C, Bedingung 3; Entscheidungsprotokoll vom 2026-12-13, Task 2.9).
- Säule 3a nur mit Erwerbs- oder Erwerbsersatzeinkommen und längstens bis zur Frist nach dem Referenzalter; nach dem Referenzalter hängt der Höchstbetrag davon ab, ob die Person noch aktiv bei einer Vorsorgeeinrichtung versichert ist (BVV 3 Art. 7 Abs. 1 und 3; KS 18a, Ziffer 5.7 Bst. f). Einkauf in die Säule 3a nicht mehr nach Bezug der Altersleistung (BVV 3 Art. 7a Abs. 4).
- Einkauf in die Pensionskasse: Für Personen, die eine Leistung der beruflichen Vorsorge beziehen oder bezogen haben, regelt der Bundesrat den Einkauf (BVG Art. 79b Abs. 2 Bst. b). Nach einer (Früh-)Pensionierung in einer anderen Pensionskasse vermindert sich der mögliche Einkauf; bei Weiterführung der Vorsorge über das Referenzalter hinaus bemisst er sich nach dem reglementarischen Referenzalter (TaxInfo «Berufliche Vorsorge», Ziffer 1.2; BVG Art. 33b).
- Krankheits- und Pflegekosten, Heimkosten und behinderungsbedingte Kosten (Abschnitt D).
- Berufskosten setzen Erwerbseinkünfte voraus (BKV Art. 2 Abs. 1; EFD-VO Art. 1 Abs. 1) und fallen ohne Erwerbstätigkeit weg. Den Abzug für Weiterbildung gibt es beim Bund auch ohne Erwerbseinkommen (KS 42, Ziffer 4.2).
- Der besondere Abzug nach StG Art. 41 setzt das steuerbare Einkommen auf Antrag der Gemeinde auf null, wenn die Voraussetzungen für einen Steuererlass schon bei der Veranlagung feststehen. Die Person macht ihn nicht selbst geltend; nicht im Umfang.

Gesichtete Quellen: WL 2025 (S. 32 und 189–207), StG Art. 38 bis 41, DBG Art. 33 bis 35, BVV 3, BVG Art. 33b und 79b, KS 18a, KS 42, TaxInfo «Berufliche Vorsorge». Weitere Quellen braucht es für diesen Teil nicht.

## I Familie: Grundsätze und Zuordnung

Dieser Abschnitt hält fest, welche Verhältnisse zählen und wem die Abzüge für Kinder zustehen. Die Abzüge selbst stehen in den Abschnitten J und K, die Zuschläge zum Versicherungsabzug in Abschnitt C, der Zuschlag je Kind beim Abzug für kleine bis mittlere Einkommen in Abschnitt G.

### Grundsätze

- Stichtag: Für die Sozialabzüge und ihre Zuordnung gelten die Verhältnisse am Ende des Steuerjahres (DBG Art. 35 Abs. 2; MB 12, Ziffer 2; MB 6, Ziffer 2; KS 30, Ziffer 10.1; TaxInfo «Abzug für Alleinstehende mit eigenem Haushalt», Ziffer 1). Für das Jahr, in dem ein Kind volljährig wird, gelten besondere Regeln (unten). Unterjährige Steuerpflicht gehört nicht zur Zielgruppe (spec.md, Abschnitte 3 und 7).
- Veranlagung: Ehegatten in rechtlich und tatsächlich ungetrennter Ehe werden gemeinsam veranlagt; die Heirat löst die gemeinsame Veranlagung für das ganze Jahr aus (MB 6, Ziffer 1; WL 2025, S. 11). Eingetragene Partnerschaften gelten wie Ehen (WL 2025, S. 12; DBG Art. 9 Abs. 1bis). Bei Scheidung oder bei rechtlicher oder tatsächlicher Trennung werden die Ehegatten für das ganze Jahr getrennt veranlagt (MB 6, Ziffer 2; WL 2025, S. 11; TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffer 1). Konkubinatspaare werden getrennt veranlagt (MB 6, Ziffer 1); Leistungen unter ihnen sind weder steuerbar noch abziehbar (TaxInfo «Konkubinat - Haushaltsgemeinschaften», Ziffer 2.2).
- Sicht von TaxBear: TaxBear wertet die Steuererklärung einer Person oder eines Ehepaars aus; der andere Elternteil füllt TaxBear separat aus (plan.md, Abschnitt 3). Teilen sich Eltern einen Abzug, zeigt TaxBear den eigenen Anteil.
- Kindesverhältnis: Beim Bund gibt es den Kinderabzug für leibliche und adoptierte Kinder und bei gemeinsam veranlagten Ehegatten auch für Stiefkinder; je Kind gibt es insgesamt nur einen ganzen Kinderabzug. Pflegeeltern erhalten keinen Kinderabzug, allenfalls den Unterstützungsabzug (KS 30, Ziffer 10.1; TaxInfo «Unterstützungsbedürftige erwerbsunfähige Personen», Ziffer 7.1). Die Kinderdrittbetreuung können Eltern, Stiefeltern und Pflegeeltern abziehen, Pflegeeltern nur, soweit das Pflegegeld die Kosten nicht deckt (MB 12, Ziffer 11; TaxInfo «Kinderdrittbetreuungskosten», Ziffern 2 und 3.1; KS 30, Ziffern 8.2 und 8.4.1). Stiefkinder beim Kinderabzug des Kantons: Frage 18; Pflegekinder: Frage 31.
- Obhut und elterliche Sorge: Bei den Kinderalimenten spricht das StG von Kindern «unter dessen Obhut», das DBG von Kindern «unter dessen elterlicher Sorge» (StG Art. 38 Abs. 1 Bst. c; DBG Art. 33 Abs. 1 Bst. c). Die Zuordnung unten knüpft an die elterliche Sorge, an den Ort, wo das Kind lebt bzw. gemeldet ist, und an die Unterhaltszahlungen an (MB 12, Ziffern 13 und 14; WL 2025, S. 20–23). TaxBear fragt nach diesen Merkmalen und verwendet die Begriffe der Quellen.
- Einkommen und Vermögen minderjähriger Kinder: Ihr Erwerbseinkommen versteuern die Kinder selbst; ihr übriges Einkommen und ihr Vermögen deklarieren die Eltern, bei getrennt veranlagten Eltern je nach Sorge und Obhut ein Elternteil oder beide je hälftig (WL 2025, S. 4; MB 12, Ziffer 1). Das betrifft Einkünfte und Vermögen, nicht die Abzüge; nicht im Umfang.
- Tarife: Verheiratetentarif, Elterntarif und Steuerermässigung je Kind (nur Bund) sind keine Abzüge, auch wenn MB 12 sie in den Ziffern 10, 13 und 14 zuordnet. TaxBear rechnet keine Steuer; nicht im Umfang (spec.md, Offene Fragen).

### Zuordnung bei getrennt veranlagten Eltern

Getrennt veranlagt werden getrennte, geschiedene und unverheiratete Eltern. MB 12 unterscheidet Eltern im Konkubinat, also im gemeinsamen Haushalt (Ziffer 13), und Eltern in separaten Haushalten (Ziffer 14); Wegleitung und KS 30 gliedern ebenso (WL 2025, S. 21–23; KS 30, Ziffer 14). «Kinderalimente» sind hier abziehbare Unterhaltsbeiträge für ein minderjähriges Kind (Abschnitt K).

Minderjährige Kinder (MB 12, Ziffern 3, 13.1 und 14.1; WL 2025, S. 21):

| Situation | Kinderabzug | Kinder-Haushaltsabzug (nur Kanton) | Kinderdrittbetreuung |
|---|---|---|---|
| Mit Kinderalimenten | Elternteil, der die Alimente erhält und versteuert. Wer sie abziehen kann, hat keine Abzüge nach StG Art. 40 Abs. 3 (StG Art. 40 Abs. 4) und beim Bund keinen Kinderabzug (WL 2a, «Personalien, Berufs- und Familienverhältnisse»; KS 30, Ziffer 10.2). | Konkubinat: keiner (Abschnitt J). Separate Haushalte: Elternteil, der die Alimente versteuert. | Konkubinat: grundsätzlich je hälftig. Separate Haushalte: Elternteil, bei dem das Kind lebt. |
| Ohne Kinderalimente, elterliche Sorge bei einem Elternteil | Konkubinat: Elternteil mit der elterlichen Sorge. Separate Haushalte: Elternteil, bei dem das Kind lebt (MB 12, Ziffer 14.1); MB 12, Ziffer 3, und WL 2025, S. 21, nennen den Elternteil mit der elterlichen Sorge. Frage 23. | Konkubinat: keiner. Separate Haushalte: Elternteil, bei dem das Kind lebt. | Konkubinat: laut MB 12 und TaxInfo grundsätzlich je hälftig, laut KS 30 nur der Elternteil mit der elterlichen Sorge (Frage 12). Separate Haushalte: Elternteil, bei dem das Kind lebt. |
| Ohne Kinderalimente, gemeinsame elterliche Sorge | Je hälftig, unabhängig vom Umfang der alternierenden Obhut (StG Art. 40 Abs. 3 Bst. a; DBG Art. 35 Abs. 1 Bst. a; KS 30, Ziffer 10.2). | Konkubinat: keiner. Separate Haushalte: Elternteil, bei dem das Kind lebt; lebt es abwechselnd bei beiden, je hälftig (abweichend TaxInfo, Frage 17). | Konkubinat: grundsätzlich je hälftig. Separate Haushalte: Elternteil, bei dem das Kind lebt; lebt es abwechselnd bei beiden, beide. |

- Hat im Konkubinat bei gemeinsamer elterlicher Sorge ohne Kinderalimente nur ein Elternteil ein steuerbares Einkommen, kann dieser den ganzen Kinderabzug vornehmen (WL 2025, S. 21; MB 12, Ziffer 3). Beim Bund können im Konkubinat ohne gemeinsame Sorge dem anderen Elternteil aus Billigkeitsgründen die Abzüge für das Kind gewährt werden, wenn der Elternteil mit der Sorge keine Einkünfte erzielt und der andere deshalb den Unterhalt übernimmt (KS 30, Ziffer 14.6.2).
- Kinderdrittbetreuung: Im Konkubinat und bei abwechselndem Wohnen in separaten Haushalten kann grundsätzlich jeder Elternteil die Hälfte der Kosten abziehen. Eine andere Aufteilung weisen die Eltern nach, z. B. mit übereinstimmender Deklaration oder schriftlicher Vereinbarung; zusammen dürfen sie je Kind höchstens den Höchstbetrag abziehen (MB 12, ergänzende Hinweise zu den Ziffern 13 und 14; TaxInfo «Kinderdrittbetreuungskosten», Ziffern 3.2 und 3.3). Beim Bund kann in diesen Fällen grundsätzlich jeder Elternteil höchstens die Hälfte des Höchstbetrags abziehen; KS 30 nennt dafür einen Frankenbetrag, der die Hälfte des damaligen Höchstbetrags ist. Eine andere Aufteilung müssen die Eltern begründen und nachweisen; übersteigen die Kosten beider zusammen den Höchstbetrag, werden die Abzüge im Verhältnis der nachgewiesenen Kosten gekürzt. Bei alternierender Obhut zählen nur die Kosten während der eigenen Obhut (KS 30, Ziffern 8.4.3, 8.4.4 und 14.7.2).
- Kinderalimente im Konkubinat gibt es nur mit einer von der KESB genehmigten Unterhaltsvereinbarung (MB 12, Ziffer 12 und ergänzende Hinweise zu Ziffer 13; TaxInfo «Konkubinat - Haushaltsgemeinschaften», Ziffer 3; WL 2025, S. 21 und 200). Ohne sie gelten die Zeilen «ohne Kinderalimente».
- Wo diese Zuordnung für die Antworten nichts festlegt, zeigt TaxBear «Bitte prüfen» (Entscheidungsprotokoll vom 2026-12-12, Task 2.5).

Jahr, in dem das Kind volljährig wird (MB 12, Ziffern 3, 13.2 und 14.2; WL 2025, S. 23):

- Mit Kinderalimenten: Der Kinderabzug wird tagesgenau aufgeteilt; bis zur Volljährigkeit hat ihn der Elternteil, der die Alimente versteuert, danach der Elternteil, der sie leistet. Den Kinder-Haushaltsabzug (separate Haushalte) hat der Elternteil, bei dem das Kind lebt bzw. gemeldet ist.
- Ohne Kinderalimente: Separate Haushalte: das ganze Jahr der Elternteil, bei dem das Kind lebt bzw. gemeldet ist; den Kinder-Haushaltsabzug nennt MB 12 für diesen Fall nicht (Frage 17). Konkubinat: das ganze Jahr der Elternteil mit dem höheren Reineinkommen; der andere hat den Unterstützungsabzug, sofern das Kind bei den Eltern lebt bzw. gemeldet ist.
- Beim Bund entfällt der Kinderabzug, wenn das Kind am Ende des Jahres volljährig und nicht in Ausbildung ist (KS 30, Ziffer 10.2).
- TaxBear rechnet die tagesgenaue Aufteilung nicht (Frage 14).

Volljährige Kinder in Erstausbildung (MB 12, Ziffern 3, 13.3 und 14.3; WL 2025, S. 22; KS 30, Ziffern 11, 14.10 und 14.13):

- Mit Unterhaltsleistungen (Kinderalimente oder Naturalleistungen): Den Kinderabzug hat der Elternteil, der die Leistungen erbringt; leisten beide, derjenige mit den höheren Leistungen, vermutungsweise derjenige mit dem höheren Reineinkommen. Der andere hat den Unterstützungsabzug, wenn seine Leistungen mindestens den Betrag des Abzugs erreichen (WL 2025, S. 22; KS 30, Ziffer 14.10.2); im Konkubinat, sofern das Kind bei den Eltern lebt bzw. gemeldet ist (MB 12, Ziffer 13.3).
- Ohne Unterhaltsleistungen: Separate Haushalte: der Elternteil, bei dem das Kind lebt bzw. gemeldet ist. Konkubinat: der Elternteil mit dem höheren Reineinkommen; der andere hat den Unterstützungsabzug, sofern das Kind bei den Eltern lebt bzw. gemeldet ist und seine Leistungen mindestens den Betrag des Abzugs erreichen (MB 12, Ziffer 13.3; WL 2025, S. 22).
- Unterhaltsleistungen an volljährige Kinder sind weder abziehbar noch beim Kind steuerbar (TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffer 1; MB 12, Ziffer 12; WL 2025, S. 200; WL 2a, Ziffer 12; KS 30, Ziffer 14.10.1).
- Kinder-Haushaltsabzug (separate Haushalte): Mit Unterhaltsleistungen hat ihn der Elternteil, bei dem das Kind lebt bzw. gemeldet ist (MB 12, Ziffer 14.3); TaxInfo teilt ihn hälftig, wenn der eine Elternteil den Kinder- und der andere den Unterstützungsabzug hat. Ohne Unterhaltsleistungen nennt MB 12 ihn nicht (Frage 17).

Mit dem Kinderabzug zusammenhängende Abzüge: Der Zuschlag zum Versicherungsabzug, die Ausbildungskosten und der Zuschlag beim Abzug für kleine bis mittlere Einkommen folgen dem Kinderabzug. Ist der Kinderabzug hälftig geteilt oder hat für ein gemeinsames volljähriges Kind der eine Elternteil den Kinder- und der andere den Unterstützungsabzug, machen die Eltern sie je hälftig geltend (StG Art. 40 Abs. 8 und 9; MB 12, Ziffern 4, 5 und 6 und ergänzende Hinweise zu den Ziffern 13 und 14; TaxInfo «Auswärtige Ausbildung bzw. zusätzliche Ausbildungskosten», Ziffer 2). Beim Bund folgt der Zuschlag zum Versicherungsabzug dem Kinder- bzw. dem Unterstützungsabzug (Abschnitt C, Bedingungen 4 bis 6).

Hinweise für das Antwortmodell (Task 2.1): je Kind das Kindesverhältnis (eigenes, gemeinsames, Stief- oder Pflegekind), der Jahrgang (im Jahr einer Altersgrenze auch der Geburtsmonat), Erstausbildung, Einkommen und Vermögen des volljährigen Kindes, die elterliche Sorge, wo das Kind lebt bzw. gemeldet ist (bei mir bzw. uns, beim anderen Elternteil, abwechselnd), ob Kinderalimente oder Unterhaltsleistungen fliessen und in welche Richtung, im Konkubinat die Genehmigung durch die KESB; dazu, welcher Elternteil das höhere Reineinkommen hat und wer die höheren Leistungen erbringt. Je unterstützte Person: Beziehung, Erwerbsunfähigkeit, Einkommen und Vermögen, Wohnsitz im In- oder Ausland, Sozialhilfe oder Ergänzungsleistungen, Pflegebedürftigkeit oder Heim, Höhe der Leistungen. Parameter: `kinder.volljaehrigkeit_alter` (WL 2a, «Personalien, Berufs- und Familienverhältnisse»; MB 12, Ziffer 3).

## J Kinder

### Kinderabzug

- Kennung: `kinderabzug`
- Art: Eingabe der Angaben zum Kind; fester Betrag je Kind, ganz oder hälftig (Übersicht 2026, Zeile 2.1; WL 2025, S. 21 und 22)
- Bezug: Kind · Steuerart: Kanton Einkommen und Vermögen, Bund Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Angaben zu Kindern > «Einkommen des Kindes», «Angaben zum getrennt veranlagten Elternteil», «Kind wohnt bei mir/uns?», «Kinderabzug für minderjährige Kinder» und «Kinder-/Unterstützungsabzug für volljährige Kinder» (S. 14 und 18–23); Formular 2, Ziffer 2.1 («Angaben zu Kindern», S. 14 ff.)
- Ziffer VV: 2.1 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 40 Abs. 3 Bst. a und Abs. 4, Vermögen StG Art. 64 Abs. 1 Bst. b; Bund DBG Art. 35 Abs. 1 Bst. a und Abs. 2, WL 2a, «Personalien, Berufs- und Familienverhältnisse» und Ziffer 23, KS 30, Ziffern 10.1 bis 10.3 und 14; MB 12, Ziffern 3, 13 und 14; TaxInfo «Zweitausbildung» (Kanton)
- Bedingungen:
  1. Minderjähriges Kind oder Kind in der beruflichen oder schulischen Ausbildung, für dessen Unterhalt die Person sorgt (StG Art. 40 Abs. 3 Bst. a; DBG Art. 35 Abs. 1 Bst. a). Bei volljährigen Kindern sprechen die bernischen Quellen von der Erstausbildung (MB 12, Ziffer 3; WL 2025, S. 22); KS 30 ebenso, lässt aber eine Zweitausbildung aus sachlichen Gründen zu (Ziffer 10.3; Frage 12). Beim Kanton fallen Zweit- und Zusatzausbildungen grundsätzlich nicht unter die Unterhaltspflicht der Eltern; der Kinderabzug ist in der Regel nicht zulässig. Beginnt das Kind die erste eigentliche Berufsausbildung, nachdem es bereits erwerbstätig war, ist der Abzug möglich, vorbehalten die Zumutbarkeit für die Eltern und die fehlende eigene wirtschaftliche Leistungsfähigkeit des Kindes. Für den Abschluss der ersten Ausbildung nennt TaxInfo ein Richtalter; dauert die Ausbildung nachweislich ausnahmsweise länger, gilt der Abzug auch darüber hinaus (TaxInfo «Zweitausbildung»).
  2. Volljähriges Kind: nur, wenn es auf die Unterstützung angewiesen ist. Erzielt es ein Einkommen über der Grenze (Lohn, Stipendien usw., ohne Kinderalimente) oder hat es ein Vermögen ab der Grenze (Guthaben abzüglich Schulden), gibt es weder den Kinder- noch den Unterstützungsabzug (MB 12, Ziffer 3; WL 2025, S. 18 und 22). KS 30 nennt keine Grenzen: Der Kinderabzug entfällt, wenn das Einkommen oder die Vermögenserträge den Unterhalt des Kindes erlauben; die Beiträge der Eltern müssen mindestens den Betrag des Abzugs erreichen; ein vorübergehender Unterbruch der Ausbildung schadet nicht, eine Weiterbildung genügt nicht (KS 30, Ziffer 10.3).
  3. Bei getrennt veranlagten Eltern gilt die Zuordnung nach Abschnitt I. Wer Kinderalimente abziehen kann, hat für dieses Kind keinen Kinderabzug (StG Art. 40 Abs. 4; WL 2a, «Personalien, Berufs- und Familienverhältnisse»; KS 30, Ziffer 10.2).
  4. Je Kind gibt es höchstens einen ganzen Kinderabzug (KS 30, Ziffer 10.1). Dieselbe Person erhält für dasselbe Kind nicht zusätzlich den Unterstützungsabzug (DBG Art. 35 Abs. 1 Bst. b; KS 30, Ziffer 11; MB 12, Ziffer 7; TaxInfo «Unterstützungsbedürftige erwerbsunfähige Personen», Ziffer 5).
  5. Nur Kanton: zusätzlich ein Abzug vom Vermögen für jedes Kind, für das der Kinderabzug beansprucht werden kann (StG Art. 64 Abs. 1 Bst. b; Übersicht 2026, Zeile 2.1). Bei hälftigem Kinderabzug: Frage 13.
- Belege: keine in den Quellen (Frage 9). Anzugeben sind die Angaben zum Kind, bei volljährigen Kindern zu Ausbildung und Einkommen, und bei getrennt veranlagten Eltern Name und Adresse des anderen Elternteils (WL 2025, S. 14 und 17–19).
- Parameter: `kinderabzug.betrag`, `kinderabzug.vermoegen` (Kanton), `kinderabzug.volljaehrig_einkommen_grenze`, `kinderabzug.volljaehrig_vermoegen_grenze`, `kinder.volljaehrigkeit_alter`, `kinderabzug.richtalter_erstausbildung` (Kanton). Die Grenzen nennen Wegleitung und MB 12 für die bernische Steuererklärung, ohne Kanton und Bund zu unterscheiden.
- Unterschiede Kanton und Bund: Beträge; Abzug vom Vermögen nur beim Kanton; volljährige Kinder: beim Kanton nur in der Erstausbildung, eine Zweitausbildung in der Regel nicht (TaxInfo «Zweitausbildung»), beim Bund aus sachlichen Gründen auch eine Zweitausbildung, dazu Unterhalt und Ausbildung nach KS 30, Ziffer 10.3 (Bedingungen 1 und 2; Frage 12). Die Grenzen für Einkommen und Vermögen volljähriger Kinder nennen nur die bernischen Quellen; TaxBear wendet sie bei beiden an.
- Einseitig: Kein Kinderabzug im Jahr der Volljährigkeit ohne Ausbildung, die Abzüge bei gemeinsamem Haushalt ohne gemeinsame elterliche Sorge, höchstens ein ganzer Abzug je Kind (Bedingung 4) und leibliche, adoptierte und Stiefkinder nennt nur das KS 30.
- Entschieden: Fragen 12, 13, 14, 18, 23 und 31.
- 2027: keine Änderung in DBG und StG; Beträge aus den Quellen 2027 bestätigen (Task 1.11).

### Kinderdrittbetreuung

- Kennung: `kinderdrittbetreuung`
- Art: Eingabe; nachgewiesene Kosten bis zum Höchstbetrag je Kind, automatisch gekürzt (WL 2025, S. 14; Übersicht 2026, Zeile 2.1)
- Bezug: Kind (der Höchstbetrag gilt je Kind, bei getrennt veranlagten Eltern für beide zusammen) · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Angaben zu Kindern > «Kinderdrittbetreuungskosten» und «Angaben zur betreuenden Drittperson» (S. 14 und 15); Formular 2, Ziffer 2.1
- Ziffer VV: 2.1 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 1 Bst. l; Bund DBG Art. 33 Abs. 3, WL 2a, Ziffer 15, KS 30, Ziffer 8; TaxInfo «Kinderdrittbetreuungskosten»; MB 12, Ziffern 11, 13 und 14
- Bedingungen:
  1. Das Kind hat die Altersgrenze noch nicht erreicht und lebt mit der Person, die für seinen Unterhalt sorgt, im gleichen Haushalt (StG Art. 38 Abs. 1 Bst. l; DBG Art. 33 Abs. 3; WL 2025, S. 14; TaxInfo, Ziffer 1; KS 30, Ziffern 8.2 und 8.4.1). Wegleitung und KS 30 nennen als Ende den Geburtstag, TaxInfo das Ende des Geburtsmonats, in dem das Kind das massgebende Altersjahr vollendet (WL 2025, S. 14; KS 30, Ziffer 8.2; TaxInfo, Ziffer 1; Frage 14).
  2. Die Kosten stehen in direktem Zusammenhang mit der Erwerbstätigkeit, der Ausbildung oder der Erwerbsunfähigkeit der Person und fallen während der Arbeits- oder Ausbildungszeit an (StG Art. 38 Abs. 1 Bst. l; DBG Art. 33 Abs. 3; TaxInfo, Ziffer 1; WL 2025, S. 14; WL 2a, Ziffer 15). Beim Bund verlangt die Erwerbsunfähigkeit zusätzlich Betreuungsunfähigkeit (KS 30, Ziffer 8.3; WL 2a, Ziffer 15). Laut KS 30 können Arbeitslose die Kosten für die Zeit von Kursen auf Veranlassung des RAV oder von Vorstellungsgesprächen abziehen, und als Ausbildung gelten auch die berufliche Weiterbildung und die Umschulung (KS 30, Ziffer 8.3; Frage 12).
  3. Verheiratete und Eltern im Konkubinat: beide gleichzeitig erwerbstätig, in Ausbildung oder erwerbsunfähig (TaxInfo, Ziffern 3.1 und 3.3; KS 30, Ziffern 8.4.2 und 8.4.3).
  4. Getrennt veranlagte Eltern: Aufteilung nach Abschnitt I; zusammen höchstens der Höchstbetrag je Kind (TaxInfo, Ziffern 3.2 und 3.3; MB 12, ergänzende Hinweise zu den Ziffern 13 und 14; KS 30, Ziffern 8.4.3 und 8.4.4). Bei Kindern, die nicht gemeinsame Kinder sind, nur der Elternteil mit der elterlichen Sorge (TaxInfo, Ziffer 3.3; KS 30, Ziffer 8.4.3).
  5. Abziehbar sind die selbst getragenen Kosten der tatsächlichen, entgeltlichen Betreuung durch Dritte (WL 2025, S. 14; TaxInfo, Ziffer 4.1): Kita, Tagesschule und Tageseltern; eine Nanny oder ein Au-pair, ohne die Haushaltführung, pauschal ein Anteil des Nettolohns; erstattete Auslagen von Personen im Umfeld des Kindes, z. B. die Fahrkosten der Grosseltern; ein Anteil der Kosten für Betreuungsangebote in den Schulferien, höchstens ein Betrag je Woche bzw. Wochentag, auch Freizeit- und Sportlager, wenn der Betreuungszweck im Vordergrund steht (TaxInfo, Ziffer 4.2). KS 30 nennt Kinderkrippen, Horte, Tagesmütter und Tagesfamilien, bei einer Haushaltshilfe den Anteil für die Kinderbetreuung und bei einem Internat einen angemessenen Anteil für die Betreuung (KS 30, Ziffer 8.5).
  6. Nicht abziehbar sind Verpflegung und Mittagstisch, Unterkunft und andere Kosten des Lebensunterhalts, Spielgruppe, Vereine, Aufgabenhilfe, Musikunterricht, Freizeit- und Sportlager ausserhalb der Ferienbetreuung, Babysitting in der Freizeit und Fahrkosten zur Betreuungsstätte (TaxInfo, Ziffern 4.1 und 4.3; WL 2025, S. 14; WL 2a, Ziffer 15), dazu die Betreuung durch die Eltern selbst und Schulgelder (KS 30, Ziffer 8.5). Wer fremde Kinder in Tagespflege aufnimmt, hat für sie keinen Abzug (KS 30, Ziffer 8.2).
  7. Braucht ein Elternteil wegen einer Behinderung Dritthilfe für die Kinderbetreuung, sind beim Bund die Kosten über dem Höchstbetrag allenfalls behinderungsbedingte Kosten (KS 30, Ziffer 8.3; Abschnitt D).
- Belege: Belege der Kosten (WL 2025, S. 14; beim Bund verlangt WL 2a, Ziffer 15, «nachgewiesene Kosten», sagt aber anders als bei Parteien und Behinderung nicht, dass die Belege beizufügen sind); Name und Adresse der betreuenden Person, sonst gibt es keinen Abzug (WL 2025, S. 15). Beim Bund eine Aufstellung über die Kosten und die betreuenden Personen oder Institutionen, der Grund der Drittbetreuung und unaufgefordert der Nachweis der Ausbildung oder der Erwerbsunfähigkeit (KS 30, Ziffer 8.6). Bei einer anderen als der hälftigen Aufteilung unter getrennt veranlagten Eltern der Nachweis, z. B. übereinstimmende Deklaration oder schriftliche Vereinbarung (TaxInfo, Ziffern 3.2 und 3.3; MB 12, ergänzende Hinweise zu Ziffer 13).
- Parameter: `kinderdrittbetreuung.max`, `kinderdrittbetreuung.alter_unter`, `kinderdrittbetreuung.nanny_anteil`, `kinderdrittbetreuung.ferien_anteil_prozent`, `kinderdrittbetreuung.ferien_max_woche`, `kinderdrittbetreuung.ferien_max_tag`
- Unterschiede Kanton und Bund: Höchstbetrag; Aufteilung unter getrennt veranlagten Eltern (Abschnitt I; Frage 12; beim Bund «Bitte prüfen»).
- Einseitig: Betreuungsunfähigkeit, Arbeitslose und Weiterbildung, Internat, Schulgelder, Tagespflege, Mehrkosten wegen einer Behinderung über dem Höchstbetrag und die Belege nach KS 30, Ziffer 8.6, nennen nur das KS 30 und die Wegleitung 2a (Bedingungen 2, 5, 6 und 7; Belege).
- 2027: Bund neuer Höchstbetrag (kalte Progression; plan.md, Abschnitt 4b); Kanton keine Änderung im StG.

### Auswärtige Ausbildung bzw. zusätzliche Ausbildungskosten

- Kennung: `auswaertige-ausbildung`
- Art: Eingabe; tatsächliche Mehrkosten bis zum Höchstbetrag je Kind, automatisch gekürzt (StG Art. 40 Abs. 3 Bst. b; WL 2025, S. 16)
- Bezug: Kind (ganz oder hälftig, Abschnitt I) · Steuerart: Einkommen · nur Kanton
- Ort (gemäss Wegleitung 2025): Angaben zu Kindern > «Ausbildungskosten» und «Ausbildungseinrichtung» (S. 16 und 17); Formular 2, Ziffer 2.1
- Ziffer VV: 2.1 (Übersicht 2026)
- Rechtsgrundlage: StG Art. 40 Abs. 3 Bst. b, Abs. 4, 8 und 9; MB 12, Ziffer 5; TaxInfo «Auswärtige Ausbildung bzw. zusätzliche Ausbildungskosten»; TaxInfo «Ausbildungskosten im Studium und in der Berufslehre», Ziffern 1.2 und 2.2; für Fahrkosten und Verpflegung die BKV
- Bedingungen:
  1. Die Eltern tragen die Kosten tatsächlich und können für das Kind den Kinder- oder den Unterstützungsabzug beanspruchen (TaxInfo, Ziffer 1; MB 12, Ziffer 5).
  2. Erstausbildung: Volksschule, Berufslehre, Gymnasium oder Fachmittelschule, Studium an einer Universität oder Fachhochschule (TaxInfo, Ziffer 1). Bei volljährigen Kindern gelten die Grenzen für Einkommen und Vermögen wie beim Kinderabzug; im letzten Ausbildungsjahr zählt das Einkommen bis zum Ende der Ausbildung (TaxInfo, Ziffer 1).
  3. Halber Höchstbetrag je Elternteil, wenn beide einen halben Kinderabzug haben oder der eine den Kinder- und der andere den Unterstützungsabzug (StG Art. 40 Abs. 8 und 9; MB 12, Ziffer 5; TaxInfo, Ziffer 2).
  4. Abziehbar (TaxInfo, Ziffer 4): Fahrkosten, in Kindergarten und Volksschule grundsätzlich keine, ab der Oberstufe die Velopauschale, in Berufsbildung, Mittelschule, Hochschule und höherer Berufsbildung die Kosten des öffentlichen Verkehrs oder die Velopauschale nach der BKV (4.1); Verpflegung, für Kinder bis zu einem Alter grundsätzlich keine, sonst die Tagespauschale der BKV für höchstens eine Anzahl Tage je Jahr und Ausbildungsstufe (4.2); von der Ausbildungseinrichtung vorgegebene Veranstaltungen und Reisen (4.3), Lehrbücher und Unterrichtsmaterial (4.4); IT-Geräte nach den Kriterien von 4.5; Unterricht bei Legasthenie und logopädische Massnahmen (4.6); Nachhilfe in Fächern des obligatorischen Lehrplans (4.7); Privatschule oder privater Kindergarten (4.8); Wohnkosten am Ausbildungsort nach der Praxis zum Wochenaufenthalt (4.9).
  5. Nicht abziehbar (TaxInfo, Ziffer 5): Spielgruppen und andere Kinderbetreuung vor einem Alter (für Betreuung allenfalls Kinderdrittbetreuung); Sprach-, Sport- und Musikunterricht ausserhalb des obligatorischen Lehrplans, ausser die Gebühr für ein kantonales oder nationales Talentförderprogramm mit Unterrichtsdispens; der Fahrausweis, ausser die Ausbildung schreibt ihn vor.
  6. Voraussetzung ist, dass die Eltern die Kosten tatsächlich tragen und den Kinder- oder Unterstützungsabzug beanspruchen können; bei einem volljährigen Kind gibt es diese nur in der Erstausbildung und wenn die Eltern für seinen Unterhalt sorgen. Bei einer Berufslehre zählen die Kosten der praktischen und der theoretischen Ausbildung (TaxInfo «Ausbildungskosten im Studium und in der Berufslehre», Ziffern 1.2 und 2.2). Trägt das volljährige Kind die Kosten seines Studiums selbst, macht es sie in der eigenen Steuererklärung mit dem Abzug für berufsorientierte Aus- und Weiterbildung geltend (Ziffer 1.1; Abschnitt A, Bedingung 7). Zweitausbildung: Eintrag «Kinderabzug», Bedingung 1 (TaxInfo «Zweitausbildung»).
- Belege: Kosten und Pauschalen angeben; auf Nachfrage die selbst getragenen Kosten und ihre Notwendigkeit belegen (TaxInfo, Ziffer 3), die Anzahl der Tagespauschalen allenfalls mit dem Ausbildungsplan (TaxInfo, Ziffer 4.2); Angaben zur Ausbildungseinrichtung (WL 2025, S. 17).
- Parameter: `ausbildungskosten.max`, `ausbildungskosten.keine_verpflegung_bis_lebensjahr`, `ausbildungskosten.verpflegung_tage_berufsbildung`, `ausbildungskosten.verpflegung_tage_mittelschule`, `ausbildungskosten.verpflegung_tage_hochschule`, `ausbildungskosten.betreuung_vor_alter`; Velopauschale und Verpflegung über die Parameter der Berufskosten (`fahrkosten.pauschale_gelbes_kontrollschild`, `verpflegung.pauschale_tag`, `verpflegung.pauschale_tag_verbilligt`), weil TaxInfo auf die BKV verweist (Ziffern 4.1 und 4.2); für den halben Höchstbetrag nach StG Art. 40 Abs. 9 auch `unterstuetzungsabzug.betrag`, `unterstuetzung.einkommen_grenze_alleinstehend`, `unterstuetzung.einkommen_grenze_verheiratet`, `unterstuetzung.einkommen_zuschlag_kind` und `unterstuetzung.vermoegen_grenze` (Entscheidungsprotokoll vom 2026-12-13, Task 2.8)
- Unterschiede Kanton und Bund: nur Kanton (TaxInfo, Ziffer 1; WL 2025, S. 16; Übersicht 2026).
- 2027: keine Änderung im StG; Beträge aus den Quellen 2027 bestätigen (Task 1.11).

### Abzug für Alleinstehende mit eigenem Haushalt, inkl. Kinder-Haushaltsabzug

- Kennung: `alleinstehende`
- Art: Eingabe (Frage «Führen Sie alleine einen eigenen Haushalt?»); fester Betrag, dazu ein fester Betrag je Kind (Kinder-Haushaltsabzug); die Höhe berechnet die Veranlagung (WL 2025, S. 10; Übersicht 2026, Zeile 1.2)
- Bezug: Haushalt; Kinder-Haushaltsabzug je Kind · Steuerart: Einkommen · nur Kanton
- Ort (gemäss Wegleitung 2025): Alleinstehende (S. 10); Formular 1, Ziffer 1.2 («Führen Sie alleine einen eigenen Haushalt?», S. 10)
- Ziffer VV: 1.2 (Übersicht 2026)
- Rechtsgrundlage: StG Art. 40 Abs. 2, Abs. 3 Bst. c und Abs. 4; MB 12, Ziffer 9; TaxInfo «Abzug für Alleinstehende mit eigenem Haushalt»
- Bedingungen:
  1. Verwitwete, geschiedene oder ledige Personen sowie Ehegatten, die je einen selbständigen Wohnsitz haben oder getrennt veranlagt werden (StG Art. 40 Abs. 2; TaxInfo, Ziffern 1 und 3).
  2. Die Person führt allein, mit eigenen Kindern oder mit unterstützungsbedürftigen, erwerbsunfähigen Personen einen selbständigen Haushalt (StG Art. 40 Abs. 2; WL 2025, S. 10; TaxInfo, Ziffer 1). Kein Abzug im Konkubinat, in einer Wohngemeinschaft und wenn im Haushalt weitere Personen leben, die nicht unterstützungsbedürftig sind (TaxInfo, Ziffer 1; MB 12, Ziffer 9; WL 2025, S. 10).
  3. Kinder-Haushaltsabzug: je eigenes Kind im gleichen Haushalt, für das der Kinder- oder der Unterstützungsabzug zulässig ist (StG Art. 40 Abs. 3 Bst. c; TaxInfo, Ziffer 2; MB 12, Ziffer 9). Wer Kinderalimente abziehen kann, hat ihn nicht (StG Art. 40 Abs. 4). Aufteilung unter getrennt veranlagten Eltern: Abschnitt I und Frage 17.
  4. Gemeinsam veranlagte Ehegatten, die je einen selbständigen Haushalt führen: der Abzug je Ehegatte mit eigenem Haushalt im Kanton Bern. Führt nur einer einen eigenen Haushalt im Kanton Bern, zählt der Abzug für den Steuersatz zweimal, für das steuerbare Einkommen im Kanton Bern einmal. Der Kinder-Haushaltsabzug gilt je eigenes Kind im gleichen bernischen Haushalt (TaxInfo, Ziffer 3; MB 12, Ziffer 9).
  5. Massgebend sind die Verhältnisse am Ende des Steuerjahres (TaxInfo, Ziffer 1).
- Belege: keine; die Person beantwortet die Frage mit «ja» (WL 2025, S. 10).
- Parameter: `alleinstehende.betrag`, `alleinstehende.zuschlag_kind`; für die Prüfung, ob der Kinderabzug für ein Kind zulässig ist, auch `kinder.volljaehrigkeit_alter`, `kinderabzug.volljaehrig_einkommen_grenze`, `kinderabzug.volljaehrig_vermoegen_grenze` und `kinderabzug.richtalter_erstausbildung` (Entscheidungsprotokoll vom 2026-12-13); für den Kinder-Haushaltsabzug für ein unterstütztes eigenes Kind auch `unterstuetzungsabzug.betrag`, `unterstuetzung.einkommen_grenze_alleinstehend`, `unterstuetzung.einkommen_grenze_verheiratet`, `unterstuetzung.einkommen_zuschlag_kind` und `unterstuetzung.vermoegen_grenze` (Entscheidungsprotokoll vom 2026-12-13, Task 2.8)
- Unterschiede Kanton und Bund: nur Kanton (TaxInfo, Ziffern 1 und 2). Beim Bund gibt es keinen solchen Abzug; Alleinerziehende erhalten dort den Elterntarif (WL 2a, Ziffer 24; nicht im Umfang, Abschnitt I).
- 2027: keine Änderung in StG Art. 40; Beträge aus den Quellen 2027 bestätigen (Task 1.11). Der neue Abzug vom Vermögen nach StG Art. 64 Abs. 1 Bst. c gehört zum allgemeinen Abzug (Abschnitt G).

## K Unterhalt und Unterstützung

### Unterhaltsbeiträge an den Ehegatten

- Kennung: `unterhalt-ehegatte`
- Art: Eingabe, effektiv geleistete Beiträge
- Bezug: Person (die leistende Person) · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Bezahlte Leibrenten und Unterhaltsbeiträge > Unterhaltsbeiträge an Ehepartner/-in (S. 201); Formular 5, Ziffer 5.1 (S. 200 ff.)
- Ziffer VV: – (Die Übersicht 2026 führt den Abzug nicht.)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 1 Bst. c; Bund DBG Art. 33 Abs. 1 Bst. c, WL 2a, Ziffer 12; MB 6, Ziffer 2; TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung»
- Bedingungen:
  1. Unterhaltsbeiträge an den geschiedenen, gerichtlich oder tatsächlich getrennt lebenden Ehegatten (StG Art. 38 Abs. 1 Bst. c; DBG Art. 33 Abs. 1 Bst. c; WL 2025, S. 201; WL 2a, Ziffer 12), ab dem Jahr der Trennung (TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffer 1; MB 6, Ziffer 2). Nicht unter Konkubinatspartnern (TaxInfo «Konkubinat - Haushaltsgemeinschaften», Ziffer 2.2).
  2. Auch Naturalleistungen und indirekte Leistungen, z. B. übernommene Mietzinsen, Krankenkassenprämien, Steuern, Schuldzinsen oder andere Lebenshaltungskosten (WL 2025, S. 201; MB 6, Ziffer 2; WL 2a, Ziffer 12; TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffer 2). Überlässt die Person dem Ehegatten eine Liegenschaft oder ihren Anteil daran unentgeltlich zum Wohnen, kann sie den Mietwert als Unterhaltsbeitrag abziehen; ist kein Wohnrecht und keine Nutzniessung im Grundbuch eingetragen, versteuert sie dafür den Eigenmietwert (WL 2025, S. 201; MB 6, Ziffer 2; TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffer 2).
  3. Unterhaltsbeiträge in Form einer Kapitalabfindung sind nicht abziehbar (MB 6, Ziffer 2; WL 2a, Ziffer 12).
  4. Die Person weist nach, dass sie die Leistungen tatsächlich erbracht hat, in der Regel gestützt auf ein Urteil oder eine schriftliche Vereinbarung. Die Beiträge einer genehmigten Vereinbarung gelten als benötigter Unterhalt; für zusätzliche Leistungen gelten hohe Beweisanforderungen: eine Vereinbarung, Belege und der Nachweis, dass sie den laufenden Lebensbedarf decken, den die vereinbarten Beiträge nicht decken (TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffern 3, 3.1 und 3.2).
  5. Nicht abziehbar sind Zahlungen auf ein Konto, über das auch die zahlende Person frei verfügen kann, auch ein gemeinsames (TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffer 3).
  6. Nicht abziehbar sind Leistungen in Erfüllung anderer familienrechtlicher Unterhalts- oder Unterstützungspflichten (StG Art. 38 Abs. 1 Bst. c; DBG Art. 33 Abs. 1 Bst. c; WL 2a, Ziffer 12).
- Belege: Nachweis der Zahlungen und das Urteil oder die Vereinbarung (TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffern 3 und 3.2).
- Parameter: keine.
- Unterschiede Kanton und Bund: keine in den Bedingungen.
- Hinweis: Die empfangende Person versteuert die Beiträge (WL 2025, S. 107; MB 6, Ziffer 2; TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffern 2 und 4); das betrifft die Einkünfte, nicht im Umfang.
- 2027: keine Änderung bekannt.

### Kinderalimente

- Kennung: `kinderalimente`
- Art: Eingabe, effektiv geleistete Beiträge
- Bezug: Kind · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Bezahlte Leibrenten und Unterhaltsbeiträge > Kinderalimente (S. 200); Formular 5, Ziffer 5.1
- Ziffer VV: – (Die Übersicht 2026 führt den Abzug nicht.)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 1 Bst. c und Art. 40 Abs. 4; Bund DBG Art. 33 Abs. 1 Bst. c, WL 2a, Ziffer 12, KS 30, Ziffern 10.2 und 14; MB 12, Ziffer 12; MB 6, Ziffer 5; TaxInfo «Konkubinat - Haushaltsgemeinschaften», Ziffer 3; TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung»
- Bedingungen:
  1. Unterhaltsbeiträge an den anderen Elternteil für ein minderjähriges Kind, nur bis zur Volljährigkeit. Danach sind sie weder abziehbar noch beim Kind steuerbar; für volljährige Kinder gelten Kinder- oder Unterstützungsabzug (MB 12, Ziffer 12; MB 6, Ziffer 5; WL 2025, S. 200; WL 2a, Ziffer 12; TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffer 1). Im Jahr der Volljährigkeit: Abschnitt I und Frage 14.
  2. Separate Haushalte: an den Elternteil, unter dessen Obhut das Kind steht (alleinige elterliche Sorge); bei gemeinsamer elterlicher Sorge aufgrund einer Unterhaltsvereinbarung (WL 2025, S. 200); MB 12 nennt dafür den Fall, dass das Kind abwechselnd bei beiden Eltern lebt (Ziffer 12).
  3. Konkubinat: nur aufgrund einer von der KESB genehmigten Unterhaltsvereinbarung, die Zahlungen während des Zusammenlebens vorsieht, und nicht auf ein Konto, über das auch die zahlende Person frei verfügen kann (TaxInfo «Konkubinat - Haushaltsgemeinschaften», Ziffer 3; MB 12, Ziffer 12; WL 2025, S. 21, 107 und 200). KS 30 nennt die Genehmigung nicht (Ziffer 14.7; Frage 12).
  4. Auch Naturalleistungen wie Miete, Krankenkassenprämien oder Schuldzinsen anstelle von Barzahlungen; Kapitalabfindungen sind nicht abziehbar (WL 2a, Ziffer 12; WL 2025, S. 107).
  5. Wer Kinderalimente abziehen kann, hat für dieses Kind keinen Kinderabzug und keine weiteren Abzüge nach StG Art. 40 Abs. 3; den Kinderabzug hat der Elternteil, der die Alimente versteuert (StG Art. 40 Abs. 4; MB 12, Ziffern 13.1 und 14.1; WL 2a, «Personalien, Berufs- und Familienverhältnisse»; KS 30, Ziffer 10.2).
  6. Nicht abziehbar sind Leistungen in Erfüllung anderer familienrechtlicher Unterhalts- oder Unterstützungspflichten (StG Art. 38 Abs. 1 Bst. c; DBG Art. 33 Abs. 1 Bst. c; WL 2a, Ziffer 12).
- Belege: Nachweis der Zahlungen und das Urteil oder die Vereinbarung, im Konkubinat die Genehmigung der KESB (TaxInfo «Unterhaltsleistungen bei getrennter Veranlagung», Ziffer 3; TaxInfo «Konkubinat - Haushaltsgemeinschaften», Ziffer 3).
- Parameter: `kinder.volljaehrigkeit_alter` (Abschnitt I)
- Unterschiede Kanton und Bund: Beim Kanton entfallen für das Kind auch der Abzug für Ausbildungskosten und der Kinder-Haushaltsabzug, die es nur beim Kanton gibt (StG Art. 40 Abs. 4; Bedingung 5); Wortlaut «Obhut» im StG, «elterliche Sorge» im DBG (Abschnitt I); Genehmigung der KESB nur in den bernischen Quellen (Frage 12).
- Hinweis: Der empfangende Elternteil versteuert die Kinderalimente (WL 2025, S. 107; MB 6, Ziffer 5; MB 12, Ziffer 12); das betrifft die Einkünfte, nicht im Umfang.
- 2027: keine Änderung bekannt.

### Unterstützungsabzug

- Kennung: `unterstuetzungsabzug`
- Art: Eingabe; fester Betrag je unterstützte Person, wenn die Leistungen mindestens den Betrag des Abzugs erreichen; der deklarierte Betrag wird automatisch gekürzt (StG Art. 40 Abs. 5; DBG Art. 35 Abs. 1 Bst. b; WL 2025, S. 203; TaxInfo «Unterstützungsbedürftige erwerbsunfähige Personen», Ziffer 3)
- Bezug: unterstützte Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Leistungen an unterstützungsbedürftige erwerbsunfähige Personen (S. 203); Formular 5, Ziffer 5.2; für volljährige Kinder auch Angaben zu Kindern > «Kinder-/Unterstützungsabzug für volljährige Kinder» (S. 22)
- Ziffer VV: 5.2 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 40 Abs. 5; Bund DBG Art. 35 Abs. 1 Bst. b und Abs. 2, WL 2a, «Personalien, Berufs- und Familienverhältnisse» und Ziffer 23, KS 30, Ziffer 11; TaxInfo «Unterstützungsbedürftige erwerbsunfähige Personen»; MB 12, Ziffer 7
- Bedingungen:
  1. Die unterstützte Person ist ganz oder teilweise erwerbsunfähig, unabhängig vom eigenen Willen und für eine gewisse Dauer. Minderjährige Kinder, volljährige Kinder in Erstausbildung und Personen im Rentenalter gelten als erwerbsunfähig; Arbeitslose, Personen in Zweit- oder Weiterbildung und Personen mit Betreuungspflichten nicht (TaxInfo, Ziffer 1; DBG Art. 35 Abs. 1 Bst. b: «erwerbsunfähige oder beschränkt erwerbsfähige Person»). Die Wegleitung schreibt, Arbeitslose und Personen in Zweit- oder Weiterbildung gälten «nicht zwingend» als erwerbsunfähig (WL 2025, S. 203). KS 30 lässt den Abzug beim Bund auch für Arbeitslose und für Alleinerziehende mit vorschulpflichtigen Kindern zu, die deshalb kein ausreichendes Einkommen erzielen (Ziffer 11; Frage 12).
  2. Die unterstützte Person ist bedürftig: Ihr Einkommen übersteigt eine Grenze nicht, die vom Zivilstand abhängt und sich je Kind erhöht, bei hälftigem Abzug um die Hälfte, und ihr Reinvermögen liegt unter einer Grenze (WL 2025, S. 203; TaxInfo, Ziffer 2). Minderjährige Kinder gelten als bedürftig, wenn ihre unterhaltspflichtigen Eltern bedürftig sind; wer Sozialhilfe bezieht, gilt als bedürftig, wer Ergänzungsleistungen bezieht, nicht. Welches Einkommen zählt, regelt TaxInfo, Ziffer 2.
  3. Die Leistungen erreichen mindestens den Betrag des Abzugs; sonst gibt es keinen, auch keinen gekürzten Abzug (StG Art. 40 Abs. 5; DBG Art. 35 Abs. 1 Bst. b; TaxInfo, Ziffer 3; KS 30, Ziffer 11; WL 2025, S. 203). Der Abzug gilt je unterstützte Person; unterstützt die Person ein Ehepaar, gibt es zwei Abzüge nur, wenn ihre Leistungen den doppelten Betrag erreichen (TaxInfo, Ziffer 3). Beim Bund müssen die Leistungen unentgeltlich sein; stehen ihnen Gegenleistungen wie die Führung des Haushalts gegenüber, gibt es keinen Abzug (KS 30, Ziffer 11).
  4. Kein Abzug für den Ehegatten, die Konkubinatspartnerin oder den Konkubinatspartner und für eigene Kinder, für die die Person den Kinderabzug erhält (DBG Art. 35 Abs. 1 Bst. b; TaxInfo, Ziffer 5; MB 12, Ziffer 7; KS 30, Ziffer 11). Das gilt nur für dieselbe Person: Bei getrennt lebenden Eltern kann für dasselbe Kind der eine den Kinder- und der andere den Unterstützungsabzug erhalten (KS 30, Ziffer 11; Abschnitt I).
  5. Volljährige Kinder in Erstausbildung ohne Kinderabzug: Unterstützungsabzug bei Leistungen mindestens in der Höhe des Abzugs (TaxInfo, Ziffer 7.1; MB 12, Ziffern 7, 13.3 und 14.3; WL 2025, S. 22). Grosseltern und Pflegeeltern, wenn die unterhaltspflichtigen Eltern selbst unterstützungsbedürftig sind und keinen Kinderabzug beanspruchen; Pflegeeltern nicht für ersetzte Aufwendungen (TaxInfo, Ziffer 7.1; KS 30, Ziffer 10.1).
  6. Nur Kanton: Den gleichen Abzug gibt es für Leistungen an Nachkommen und Eltern, die dauernd pflegebedürftig sind oder auf Kosten der Person in einem Heim oder an einem Pflegeplatz leben, und für die Mehrkosten behinderter Nachkommen; für Pflegebedürftige und Heimbewohner ohne die Grenzen für Einkommen und Vermögen (StG Art. 40 Abs. 5 Satz 2; TaxInfo, Ziffer 7.5; WL 2025, S. 203).
  7. Personen im Ausland: gleiche Voraussetzungen, die Bedürftigkeit aber nach den Verhältnissen im Ausland; wer dort das ordentliche Rentenalter erreicht hat, gilt als erwerbsunfähig; hohe Anforderungen an den Nachweis, grundsätzlich mit Bank- oder Postbelegen (TaxInfo, Ziffer 7.2). Asylsuchende, die aus ausländerrechtlichen Gründen nicht arbeiten dürfen, gelten als erwerbsunfähig; andere Personen ohne Arbeitsbewilligung oder mit Aufenthalt zu Studienzwecken in der Regel nicht (TaxInfo, Ziffer 7.3).
  8. Leistungen über den Abzug hinaus sind nicht abziehbar; behinderungsbedingte Kosten der unterstützten Person, die den Abzug übersteigen, allenfalls als behinderungsbedingte Kosten (TaxInfo, Ziffer 7.4; WL 2025, S. 203; Abschnitt D, Bedingung 7).
- Belege: Nachweis der Erwerbsunfähigkeit, der Bedürftigkeit und der Zahlungen, z. B. Zahlungsbeleg oder Kontoauszug, auf Verlangen; Barbezüge und Bargeldübergaben gelten nicht als Nachweis (TaxInfo, Ziffer 4; WL 2025, S. 203). Für den Bund ist der Nachweis der Unterstützungsbedürftigkeit mit der Steuererklärung einzureichen (WL 2a, «Personalien, Berufs- und Familienverhältnisse»).
- Parameter: `unterstuetzungsabzug.betrag`, `unterstuetzung.einkommen_grenze_alleinstehend`, `unterstuetzung.einkommen_grenze_verheiratet`, `unterstuetzung.einkommen_zuschlag_kind`, `unterstuetzung.vermoegen_grenze`; der Zuschlag zum Versicherungsabzug beim Bund über `versicherungsabzug.zuschlag_unterstuetzte_person` (Abschnitt C). Die Grenzen nennen Wegleitung und TaxInfo für die bernische Steuererklärung, ohne Kanton und Bund zu unterscheiden. Für Kinder aus der Kinderliste prüft TaxBear den Kinderabzug mit `kinder.volljaehrigkeit_alter`, `kinderabzug.volljaehrig_einkommen_grenze` und `kinderabzug.volljaehrig_vermoegen_grenze`, beim Kanton auch mit `kinderabzug.richtalter_erstausbildung` (Entscheidungsprotokoll vom 2026-12-13, Task 2.8).
- Unterschiede Kanton und Bund: Betrag; Pflegefälle und Mehrkosten behinderter Nachkommen nur beim Kanton (Bedingung 6); Zuschlag zum Versicherungsabzug je unterstützte Person nur beim Bund (Abschnitt C); Arbeitslose und Alleinerziehende nach KS 30 (Frage 12), beim Kanton nach den bernischen Quellen (Frage 37).
- Einseitig: Die Unentgeltlichkeit der Leistungen (Bedingung 3) und dass nicht bedürftig ist, wer freiwillig oder ohne zwingenden Grund auf ein genügendes Einkommen verzichtet, nennt nur das KS 30, Ziffer 11; dass der Nachweis der Unterstützungsbedürftigkeit mit der Steuererklärung einzureichen ist, nur die Wegleitung 2a (Belege).
- 2027: keine Änderung in DBG und StG; Beträge aus den Quellen 2027 bestätigen (Task 1.11).

Nicht im Umfang: bezahlte Leibrenten und dauernde Lasten (StG Art. 38 Abs. 1 Bst. b; WL 2025, S. 202; Formular 5, Ziffer 5.1), weil spec.md, Abschnitt 5, sie nicht nennt (spec.md, Offene Fragen).

Gesichtete Quellen für den Teil Familie: WL 2025 (S. 4, 9–23, 107 und 194–203), WL 2a («Personalien, Berufs- und Familienverhältnisse», Ziffern 12, 14, 15, 23 und 24), StG Art. 38, 40 und 64, DBG Art. 9, 33 und 35, MB 6, MB 12, KS 30 (Ziffern 7, 8, 10, 11 und 14), die TaxInfo-Seiten der Kurzformen-Tabelle zu Familie, Unterhalt, Unterstützung, Versicherungsabzug und Weiterbildung und die Übersicht 2026.

## L Selbständige

Gemeinsam für Selbständige:

- Selbständig erwerbstätig ist, wer unter eigenem Namen und auf eigene Rechnung arbeitet, das wirtschaftliche Risiko trägt und mit der Absicht der Gewinnerzielung am Wirtschaftsverkehr teilnimmt, haupt- oder nebenberuflich (WL 2025, S. 34; StG Art. 21; DBG Art. 18). TaxInfo nennt dafür Kriterien und Indizien; entscheidend ist das Gesamtbild (TaxInfo «Selbstständige Erwerbstätigkeit», Ziffer 1).
- Fehlt der gewerbliche Charakter (Liebhaberei), liegt keine selbständige Erwerbstätigkeit vor: Verluste daraus sind nicht abziehbar, Gewinne nicht steuerbar (TaxInfo «Selbstständige Erwerbstätigkeit», Ziffer 2.3). TaxBear zeigt dazu einen Hinweis.
- Einzelunternehmen deklarieren Einkommen und Geschäftsvermögen in Formular 9 mit Ertrag, Aufwand, Erfolgskorrekturen und Bilanz (WL 2025, S. 34–67; Inhaltsverzeichnis nach Formularen, «Formular 9» und «Hilfsblatt zum Formular 9»). Personengesellschaften (Kollektiv-, Kommandit- und einfache Gesellschaften) füllen eine eigene Steuererklärung aus (WL 2025, S. 34). TaxBear zeigt Gesellschafterinnen und Gesellschaftern die privaten Abzüge und die Vorsorge wie bei Einzelunternehmen; die Checkliste weist nur darauf hin, dass der Geschäftsaufwand in Buchhaltung und Steuererklärung der Gesellschaft gehört (Entscheidungsprotokoll vom 2026-12-11).
- Land- und Forstwirtschaft (Formular 10; WL 2025, ab S. 68) gehört nicht zu Version 1; TaxBear zeigt einen Hinweis auf die Wegleitung (Entscheidungsprotokoll vom 2026-12-11).
- Geschäftsabschluss in jedem Kalenderjahr; das Geschäftsjahr muss nicht dem Kalenderjahr entsprechen. Ein Abschluss ist immer nötig bei Aufgabe der selbständigen Erwerbstätigkeit, Wegzug ins Ausland und im Todesfall. Wer die Tätigkeit nach einem Stichtag aufnimmt, erstellt den ersten Abschluss im folgenden Kalenderjahr (WL 2025, S. 36). Parameter: `geschaeftsabschluss.stichtag_erster_abschluss`.
- Buchhaltung: Bei kaufmännischer Buchhaltung gehört die unterzeichnete Jahresrechnung (Bilanz, Erfolgsrechnung, Anhang, sofern gesetzlich erforderlich) zur Steuererklärung. Bei vereinfachter Buchhaltung unter einer Umsatzgrenze ist es eine Aufstellung über Aktiven und Passiven, Einnahmen und Ausgaben sowie Privatentnahmen und -einlagen; jeder Eintrag stützt sich auf einen Beleg (WL 2025, S. 38). Parameter: `buchhaltung.umsatzgrenze_vereinfacht`.
- Aufbewahrung: Geschäftsbücher, Buchungsbelege und Jahresrechnungen bzw. die Aufstellungen der vereinfachten Buchführung sind während einer Frist aufzubewahren; sie beginnt mit dem Ablauf des Geschäftsjahres (StG Art. 167 Abs. 3; WL 2025, S. 38; TaxInfo «Aufbewahrungspflicht», Ziffer 1). Parameter: `aufbewahrung.jahre`.
- Abziehbar sind die geschäfts- oder berufsmässig begründeten Kosten (StG Art. 32 Abs. 1; DBG Art. 27 Abs. 1; WL 2025, S. 45). Den Zusammenhang mit der selbständigen Erwerbstätigkeit weist die steuerpflichtige Person nach (TaxInfo «Privatanteil Beratungs- und Anwaltskosten», Ziffer 1; TaxInfo «Private Nutzung eines Geschäftsfahrzeugs», Ziffer 4.1). Berücksichtigt werden grundsätzlich nur verbuchte Aufwendungen; zulässige Abzüge, die nicht verbucht sind, können als Erfolgskorrektur deklariert werden (WL 2025, S. 58).
- Die Berufskosten nach Abschnitt A gelten nur für unselbständige Erwerbstätigkeit (BKV Art. 1 Abs. 1; EFD-VO, Titel und Art. 1 Abs. 1). Die privaten Abzüge der Abschnitte B bis K gelten für Selbständige wie für unselbständig Erwerbende (plan.md, Abschnitt 3).
- TaxBear zeigt den Geschäftsaufwand als Checkliste ohne Beträge und Sätze (spec.md, AK-3.5); die Beträge ergeben sich aus der Buchhaltung. Die Wegleitung ergänzt die Posten mit den Ziffern des Schweizer Kontenrahmens KMU (S. 40 und 45); TaxBear übernimmt sie nicht.

Unterschiede Kanton und Bund im Teil Selbständige (Formular 9 gilt für beide):

- Wertzuwachsgewinne aus dem Verkauf bernischer Grundstücke des Geschäftsvermögens: Beim Kanton wird der veranlagte Rohgewinn abgezogen, weil er der Grundstückgewinnsteuer unterliegt; beim Bund nicht (WL 2025, S. 60). Die Regel für Verluste aus der Veräusserung von Grundstücken des Geschäftsvermögens, soweit sie sich nicht mit Grundstückgewinnen verrechnen lassen, gibt es nur beim Kanton, weil nur er die Grundstückgewinnsteuer erhebt (StG Art. 35 Abs. 4; WL 2025, S. 60; Checkliste, Posten 17).
- Mietwerte von Liegenschaften sind für Bund und Kanton verschieden; ist der verbuchte Mietertrag tiefer als der Mietwert Bund, wird die Differenz als Erfolgskorrektur deklariert (WL 2025, S. 61).
- Rücklagen anerkennt der Kanton; der Bund einzig eine betraglich beschränkte Rücklage für künftige Forschungs- und Entwicklungsaufträge an Dritte (TaxInfo «Rückstellungen», Ziffer 2.1; Checkliste, Posten 14).
- Forschung und Entwicklung: Beim Kanton gilt StG Art. 90 Abs. 3 bis 6 sinngemäss, d. h. auf Antrag ein Abzug über den geschäftsmässig begründeten Aufwand hinaus; das DBG sieht keinen solchen Abzug vor (StG Art. 32 Abs. 4; Checkliste, Posten 11).
- Abschreibungen: Beim Kanton gelten die Abschreibungsverordnung und ihre Höchstsätze, bemessen auf dem einzelnen Vermögensteil; beim Bund MB A mit eigenen Sätzen (Frage 21). Die Nachholung unterlassener Abschreibungen regeln AbV Art. 14 und MB A, Ziffer 3 verschieden. Erfolgskorrekturen für Beträge über den Höchstsätzen der Abschreibungsverordnung betreffen nur den Kanton (WL 2025, S. 56; Checkliste, Posten 13 und 20).

Gleich bei beiden, je mit eigener Quelle: der Verlustvortrag (Verlustüberschüsse berechnen Kanton und Bund getrennt, nach derselben Regel; StG Art. 35 Abs. 1; DBG Art. 31 Abs. 1; WL 2025, S. 62) und die Sofortabschreibungen (der Bund übernimmt die bernischen Beträge unverändert; TaxInfo «Sofortabschreibungen», Ziffer 2).

Einseitig im Teil Selbständige: Nur Quellen des Kantons nennen den Nachweis der geschäftsmässigen Begründung (oben, «Gemeinsam für Selbständige»), Leasing (Posten 5), die private Nutzung des Geschäftsfahrzeugs (Posten 6), die Privatanteile bei Versicherungen und Beratung (Posten 7 und 9), die Beiträge an Berufsverbände (StG Art. 32 Abs. 2 Bst. f; Posten 11), die Beibehaltung der Abschreibungsmethode mit Staffelinventaren, Korrekturen gegenüber der Handelsbilanz und den Beleg zur Sofortabschreibung (Posten 13) sowie die Wertberichtigungen (Posten 15); MB A und die übrigen Quellen des Bundes schweigen dazu (Frage 21). Im Katalog gelten diese Angaben nur für den Kanton.

### Sozialversicherungsbeiträge der Inhaberin oder des Inhabers

- Kennung: `sozialversicherung-selbstaendige`
- Art: Hinweis; Geschäftsaufwand ohne Berechnung (Entscheidungsprotokoll vom 2026-12-11). TaxBear zeigt ihn bei einem Einzelunternehmen ausserhalb der Land- und Forstwirtschaft, weil die Wegleitung die Beiträge nur dort nennt (Entscheidungsprotokoll vom 2026-12-13, Task 2.10).
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Einkommen aus Tätigkeit > Einzelunternehmen (Selbstständige Erwerbstätigkeit) > Aufwand > Personalaufwand, «Leistungen an Geschäftsinhaber/-in» (S. 47); Formular 9 und Hilfsblatt zum Formular 9, «Personalaufwand» (S. 47)
- Ziffer VV: – (Die Übersicht 2026 führt die Beiträge nicht.)
- Rechtsgrundlage: StG Art. 32 Abs. 1; DBG Art. 27 Abs. 1; TaxInfo «Privatanteil Versicherungsprämien bei Einzelunternehmen bzw. land- und forstwirtschaftlichem Betrieb»
- Bedingungen:
  1. Zum Personalaufwand gehören bei der Inhaberin oder beim Inhaber die AHV-, IV-, EO-, ALV- und FAK-Beiträge, die Beiträge an die Unfall- und Krankentaggeldversicherung und die Beiträge an die berufliche Vorsorge (WL 2025, S. 47). Von der 2. Säule ist nur der Arbeitgeberanteil Geschäftsaufwand (Abschnitt B, «Beiträge an die 2. Säule, die nicht im Lohnausweis stehen»).
  2. Die Tabelle von TaxInfo ordnet bei der Inhaberin oder beim Inhaber zu (TaxInfo «Privatanteil Versicherungsprämien …»):
     - Betriebsaufwand: AHV/IV/EO, Krankentaggeldversicherung, Unfallversicherung für mehrheitlich im Betrieb Arbeitende, eine reine Todesfallrisikoversicherung, die für den Betrieb verpfändet ist (z. B. zur Sicherung eines Kredits)
     - Privataufwand: Krankenkasse, reine Todesfallrisikoversicherung, Säule 3a, Lebensversicherungen (Erlebensfall oder gemischte Versicherung), Einkauf von Beitragsjahren in die 2. Säule
     - anteilig: Kollektivversicherung und 2. Säule (Bedingung: anerkannte Form der beruflichen Vorsorge)
     - Den privaten Anteil von Krankenkasse, Kollektivversicherung, reiner Todesfallrisikoversicherung und Lebensversicherungen macht die Person im Versicherungsabzug geltend (Fussnote 2 der Tabelle; Abschnitt C); Säule 3a, Einkäufe und den Arbeitnehmeranteil an die 2. Säule bei den Abzügen für die Vorsorge (Abschnitt B).
  3. Für einen mitarbeitenden Ehegatten können nur Beiträge an die Sozialversicherungen geleistet werden, wenn er einen Lohn mit Lohnausweis bezieht und damit als Arbeitnehmer gilt (WL 2025, S. 47).
  4. TaxBear berechnet die Beiträge nicht (Entscheidungsprotokoll vom 2026-12-11). Hinweis: «Diese Beiträge gehören als Personalaufwand in deine Buchhaltung. TaxBear berechnet sie nicht.» (Frage 19).
- Belege: Die Quellen nennen keine besonderen Belege; die Beiträge sind Teil der Buchhaltung (Grundsätze dieses Abschnitts).
- Parameter: keine.
- Unterschiede Kanton und Bund: keine; die Wegleitung unterscheidet nicht.
- Einseitig: Die Zuordnung nach der Tabelle von TaxInfo und den privaten Anteil im Versicherungsabzug nennt nur TaxInfo (Bedingung 2).
- Entschieden: Frage 19.
- 2027: StG Art. 32 und DBG Art. 27 unverändert (plan.md, Abschnitt 4b).

### Checkliste Geschäftsaufwand

- Kennung: `checkliste-geschaeftsaufwand`
- Art: Checkliste ohne Beträge und Sätze (spec.md, AK-3.5). Bei einer Personengesellschaft oder in der Land- und Forstwirtschaft zeigt TaxBear statt der Posten nur einen Hinweis, als «Bitte prüfen» (Entscheidungsprotokoll vom 2026-12-13, Task 2.10).
- Bezug: Person, je selbständige Erwerbstätigkeit · Steuerart: Einkommen · Kanton und Bund (Frage 21)
- Ort (gemäss Wegleitung 2025): Einkommen aus Tätigkeit > Einzelunternehmen (Selbstständige Erwerbstätigkeit) > Aufwand (S. 45–52) und Steuerbarer Erfolg (Erfolgskorrekturen, S. 53–62); Formular 9 und Hilfsblatt zum Formular 9
- Ziffer VV: – (Die Übersicht 2026 führt den Geschäftsaufwand nicht.)
- Rechtsgrundlage: StG Art. 32 bis 35; DBG Art. 27 bis 29 und 31; AbV; MB A; MB N1; die TaxInfo-Seiten im Register mit dem Thema `geschaeftsaufwand`
- Parameter: keine für die Posten; Sätze und Ansätze (Abschreibungen, Wertberichtigungen, Sofortabschreibungen, Privatanteile) zeigt TaxBear nicht, sondern verweist auf die Quelle. Für die Grundsätze `geschaeftsabschluss.stichtag_erster_abschluss`, `buchhaltung.umsatzgrenze_vereinfacht`, `aufbewahrung.jahre` und für die Verluste `verlustvortrag.jahre`; TaxBear zeigt diese Werte nach der Verifizierung an (Frage 22)
- Kennzeichnung: eine Checkliste für Kanton und Bund. Angaben, zu denen nur Quellen des Kantons etwas sagen, zeigt TaxBear mit dem Vermerk «Steht nur in Quellen des Kantons.»; die bekannten Unterschiede stehen am Anfang dieses Abschnitts und lösen den Vermerk «Kanton und Bund unterschiedlich» aus (Frage 21; Lesehilfe).
- 2027: StG Art. 21 und 32 bis 35 sowie DBG Art. 18, 27 bis 29 und 31 unverändert; keine künftige Fassung der AbV auf BELEX (Stand 2026-12-11). Merkblätter, Kreisschreiben und TaxInfo-Seiten ohne Jahr sind unverändert (am 2026-12-11 erneut abgerufen, Task 1.10; plan.md, Abschnitt 4b).
- Entschieden: Fragen 20, 21 und 22.

Posten. Gemeinsame Bedingung: geschäftsmässig begründet und verbucht (Grundsätze dieses Abschnitts).

1. Material- und Warenaufwand (`ga-material`): Handelswaren, Fremdleistungen, Energie zur Leistungserstellung, übriger Aufwand für Material, Handelswaren und Dienstleistungen, direkte Einkaufsspesen, Bestandesänderungen, Material- und Warenverluste und Einkaufspreisminderungen (WL 2025, S. 46). Belege: Buchungsbelege; bei vereinfachter Buchhaltung ein Inventar der Warenvorräte mit Menge, Wert und Warenart (WL 2025, S. 38).
2. Personalaufwand (`ga-personal`): Löhne, Zulagen, Erfolgs- und Treueprämien, Dienstaltersgeschenke, alle obligatorischen und freiwilligen Sozialversicherungsabgaben (AHV-, IV-, EO-, ALV- und FAK-Beiträge, Beiträge an die berufliche Vorsorge und an die Unfall- und Krankentaggeldversicherung), Naturalleistungen; übriger Personalaufwand: Personalbeschaffung, Aus- und Weiterbildung, Spesenentschädigungen (WL 2025, S. 47).
   - Beiträge an Vorsorgeeinrichtungen zugunsten des eigenen Personals nur, wenn jede zweckwidrige Verwendung ausgeschlossen ist (StG Art. 32 Abs. 2 Bst. c; DBG Art. 27 Abs. 2 Bst. c). Aus- und Weiterbildung des eigenen Personals, inkl. Umschulung (StG Art. 32 Abs. 2 Bst. e; DBG Art. 27 Abs. 2 Bst. e).
   - Naturalleistungen an das Personal zu den Ansätzen der Merkblätter N2 und N1 (Ziffer 6) der ESTV (WL 2025, S. 47; MB N2 ist nicht im Register, weil die Checkliste keine Ansätze zeigt).
   - Pauschalspesen müssen etwa den effektiven Kosten entsprechen; effektive Spesen werden gegen Originalbeleg vergütet (TaxInfo «Spesen», Ziffern 1.1 und 1.2).
   - Belege: Lohnausweise, auch mit den Spesen (TaxInfo «Spesen», Ziffer 3).
3. Leistungen an die Inhaberin oder den Inhaber (`ga-inhaber`): Sozialversicherungsbeiträge (Eintrag oben) und Arbeitgeberanteil an die 2. Säule (Abschnitt B, «Beiträge an die 2. Säule, die nicht im Lohnausweis stehen»). Mitarbeit des Ehegatten: Abschnitt G, Zweiverdienerabzug.
4. Miete und Geschäftsräume (`ga-raum`): Miete oder Pacht für Geschäftsräume, auch die Eigenmiete für Geschäftsräume in der eigenen Liegenschaft; sie ist zugleich betrieblicher Nebenertrag (WL 2025, S. 43 und 48).
   - Geschäftsliegenschaften: nur die tatsächlichen Kosten, kein Pauschalabzug; Hypothekarzinsen gehören zum Finanzaufwand, Abschreibungen zu den Abschreibungen (WL 2025, S. 51).
   - Privatwohnung in der Geschäftsliegenschaft: Als Ertrag ist mindestens der Mietwert Kanton zu verbuchen, sonst wird die Differenz als Privatanteil aufgerechnet (WL 2025, S. 43 und 54). Der Mietwert richtet sich nach den ortsüblichen Mietzinsen, bei Räumen, die geschäftlich und privat dienen, mit einem angemessenen Anteil an den Gemeinschaftsräumen (MB N1, Ziffer 2).
   - Arbeitsraum in der eigenen Wohnung: kein eigener Posten, weil keine öffentliche Quelle der Steuerverwaltung des Kantons Bern oder der ESTV ihn für Selbständige regelt; es gelten die Geschäftsräume nach WL 2025, S. 48, und die Privatanteile nach S. 54 (Frage 20).
5. Unterhalt, Reparaturen und Leasing (`ga-unterhalt-leasing`): Unterhalt, Reparaturen, Ersatz und Leasingaufwand für mobile Sachanlagen (WL 2025, S. 48).
   - Operating-Leasing: Die Leasingzahlungen sind voll abziehbar, wenn der Gegenstand geschäftlich genutzt wird (TaxInfo «Steuerliche Behandlung von Leasingverträgen …», Ziffer 2.2).
   - Finanzierungs-Leasing: Ist es bilanziert, wird das Objekt mit den steuerlich zulässigen Sätzen abgeschrieben und die Zahlung in Zins und Amortisation zerlegt; ist es nicht bilanziert, sind die Raten in der Periode ihrer Fälligkeit Aufwand, in Ausnahmefällen teilweise als Vorauszahlung zu aktivieren (Ziffern 3.2.1 und 3.2.2).
   - Liegenschaften: Kreisschreiben Nr. 29 der Schweizerischen Steuerkonferenz (Ziffer 4; nicht im Register).
6. Fahrzeuge (`ga-fahrzeug`): Fahrzeug- und Transportaufwand inkl. Versicherungen und Steuern (WL 2025, S. 48).
   - Zum Geschäftsvermögen gehören Fahrzeuge, die ganz oder vorwiegend der selbständigen Erwerbstätigkeit dienen; für diese Beurteilung zählt der Arbeitsweg als private Nutzung. Ein überwiegend privat genutztes Fahrzeug, das für den Beruf erforderlich ist (z. B. für Hausbesuche), kann ebenfalls zum Geschäftsvermögen gehören, mit einem höheren Privatanteil (TaxInfo «Private Nutzung eines Geschäftsfahrzeugs», Ziffer 4.1).
   - Privatanteil pauschal oder effektiv mit Bordbuch; die gewählte Methode ist grundsätzlich beizubehalten und nur bei einem Fahrzeugwechsel zu ändern (TaxInfo, Ziffern 4.2 und 4.3; MB N1, Ziffer 5; WL 2025, S. 54).
   - Die Kosten für den Arbeitsweg sind bei Selbständigen Geschäftsaufwand (TaxInfo, Ziffer 4.3).
   - Belege: bei effektiver Ermittlung das Bordbuch (TaxInfo, Ziffer 4.3).
7. Versicherungen, Abgaben und Gebühren (`ga-versicherungen`): Sachversicherungen, Abgaben, Gebühren und Bewilligungen (WL 2025, S. 48). Betriebshaftpflicht, Gebäudeversicherung für Betriebsgebäude und Versicherungen für Mobiliar und Motorfahrzeuge sind Betriebsaufwand, mit Ausscheidung des Privatanteils (TaxInfo «Privatanteil Versicherungsprämien …»). Versicherungen der Inhaberin oder des Inhabers: Eintrag «Sozialversicherungsbeiträge der Inhaberin oder des Inhabers».
8. Energie und Entsorgung (`ga-energie`): Strom, Wasser, Fernwärme und Entsorgung, soweit nicht im Materialaufwand enthalten (WL 2025, S. 48). Haben die Kosten für Energie und Bürotechnik (Heizung, Strom, Internet, Telefon usw.) auch privaten Nutzen, wird ein Privatanteil angerechnet (Posten 19; WL 2025, S. 54; MB N1, Ziffer 3).
9. Verwaltung, Informatik und Beratung (`ga-verwaltung`): Telefon, Internet, Porti, Fotokopien, Büromaterial, Buchführung und Beratung (WL 2025, S. 48). Beratungs- und Anwaltskosten nur, soweit ein Zusammenhang mit der geschäftlichen Tätigkeit besteht; bei gemischten Kosten wird ein Privatanteil nach Ermessen ausgeschieden; Beispiele für private und geschäftliche Kosten nennt TaxInfo (TaxInfo «Privatanteil Beratungs- und Anwaltskosten», Ziffern 1 bis 4).
10. Werbung, Kundenbetreuung und Reisen (`ga-werbung`): Werbung, Kundenbetreuung, Reisespesen und Sponsoring (WL 2025, S. 48). Private Anteile an Spesen (Reisen, Verpflegung usw.) sind Privatanteile (WL 2025, S. 54).
11. Sonstiger betrieblicher Aufwand (`ga-sonstiges`): Wirtschaftsauskünfte, Betreibungen, Betriebssicherheit und Bewachung, Forschung und Entwicklung (WL 2025, S. 48). Beiträge an Berufsverbände nennt das StG ausdrücklich (StG Art. 32 Abs. 2 Bst. f), die Aufzählung im DBG nicht (DBG Art. 27 Abs. 2, «insbesondere»). Gewinnabschöpfende Sanktionen sind abziehbar, soweit sie keinen Strafzweck haben (StG Art. 32 Abs. 2 Bst. g; DBG Art. 27 Abs. 2 Bst. f). Für den Abzug von Forschungs- und Entwicklungsaufwand ist beim Kanton StG Art. 90 Abs. 3 bis 6 sinngemäss anwendbar (StG Art. 32 Abs. 4).
12. Zinsen (`ga-zinsen`): Schuldzinsen für kurz- und langfristiges Fremdkapital, Bankspesen und Hypothekarzinsen für Liegenschaften des Geschäftsvermögens (StG Art. 32 Abs. 2 Bst. d; DBG Art. 27 Abs. 2 Bst. d; WL 2025, S. 49). Keine privaten Schuldzinsen; diese gehören zu den Schuldzinsen (Abschnitt F; WL 2025, S. 49).
13. Abschreibungen (`ga-abschreibungen`):
    - Nur geschäftsmässig begründete Abschreibungen auf Geschäftsvermögen, buchmässig oder bei vereinfachter Buchführung in besonderen Abschreibungstabellen ausgewiesen (StG Art. 33 Abs. 1; DBG Art. 28 Abs. 1; AbV Art. 2). Beim Kanton werden sie auf dem einzelnen Vermögensteil bemessen (StG Art. 33 Abs. 2), beim Bund in der Regel nach dem tatsächlichen Wert der einzelnen Vermögensteile oder verteilt auf ihre voraussichtliche Gebrauchsdauer (DBG Art. 28 Abs. 2).
    - Höchstsätze: AbV (WL 2025, S. 50); für den Bund MB A (Frage 21). Abgeschrieben wird vom Buchwert oder vom Anschaffungswert, vom Anschaffungswert nur mit reduzierten Sätzen; die gewählte Art ist über längere Zeit beizubehalten (AbV Art. 3; MB A, Fussnote 3).
    - Sofortabschreibung beim Kanton nur im Anschaffungsjahr, nur auf mobilem Sachanlagevermögen, in der Handelsbilanz verbucht und offen ausgewiesen; sie darf keinen Verlust ergeben und den steuerbaren Gewinn gegenüber dem Durchschnitt der Vorjahre nur begrenzt senken (AbV Art. 13; TaxInfo «Sofortabschreibungen», Ziffer 1.1). Der Bund übernimmt die Beträge (Ziffer 2).
    - Nachholung unterlassener Abschreibungen nur, wenn wegen schlechten Geschäftsganges nicht genügend abgeschrieben werden konnte, dargestellt mit Staffelinventaren (AbV Art. 14; MB A, Ziffer 3).
    - Übersetzte Abschreibungen kann die steuerpflichtige Person nachbuchen; sonst hält die Steuerverwaltung die steuerlichen Buchwerte fest (TaxInfo «Abschreibungen bei Abweichung von Handels- und Steuerbilanz», Ziffer 1.1). Abschreibungen über den Höchstsätzen und unzulässige Sofortabschreibungen sind Erfolgskorrekturen (WL 2025, S. 56).
    - Belege: Abschreibungstabellen, bei mehr als einem Grundstück im Geschäftsvermögen je Grundstück (WL 2025, S. 50); bei einer Sofortabschreibung eine Kopie des Abschreibungskontos (TaxInfo «Sofortabschreibungen», Ziffer 1.1).
    - Weitere TaxInfo-Seiten zu Abschreibungen, die die Wegleitung nennt (S. 50), sind nicht im Register; die Checkliste verweist auf die Wegleitung.
14. Rückstellungen und Rücklagen (`ga-rueckstellungen`):
    - Rückstellungen in den Fällen, die das Gesetz nennt, z. B. für im Geschäftsjahr bestehende Verpflichtungen mit noch unbestimmter Höhe, für Verlustrisiken auf dem Umlaufvermögen und für andere unmittelbar drohende Verlustrisiken (StG Art. 34 Abs. 1; DBG Art. 29 Abs. 1; AbV Art. 15).
    - Handelsrechtlich notwendige Rückstellungen werden anerkannt; die Berechnungsgrundlagen sind offenzulegen, die Rückstellung ist grundsätzlich zu verbuchen; wer nicht buchführungspflichtig ist, weist Bestand und Begründetheit mit Tabellen nach (TaxInfo «Rückstellungen», Ziffer 2.1). Nicht anerkannt werden Rückstellungen mit dem Charakter von Reserven, z. B. für künftige Anschaffungen oder das allgemeine Unternehmensrisiko (Ziffer 2.1).
    - Rücklagen für künftige Forschung und Entwicklung, Betriebsumstellungen und Umstrukturierungen sowie Umweltschutzmassnahmen nur beim Kanton (StG Art. 34 Abs. 2); beim Bund nur für künftige Forschungs- und Entwicklungsaufträge an Dritte, betraglich beschränkt (DBG Art. 29 Abs. 1 Bst. d; TaxInfo «Rückstellungen», Ziffer 2.1).
    - Nicht mehr begründete Rückstellungen werden dem Gewinn zugerechnet (StG Art. 34 Abs. 3; DBG Art. 29 Abs. 2). Einzelne Arten: TaxInfo «Rückstellungen», Ziffern 2.2 bis 2.15.
15. Wertberichtigungen (`ga-wertberichtigungen`): Auf Forderungen aus Lieferungen und Leistungen (Delkredere) ohne nähere Prüfung bis zu festen Höchstsätzen, getrennt nach Inland- und Auslandguthaben; besonders gefährdete Forderungen einzeln nach dem Grad der Gefährdung, nachgewiesen mit einem Verzeichnis, das Schuldner, Forderungsbetrag sowie Ursache und Grad der Gefährdung nennt; ausgewiesen in der Jahresrechnung oder im Einlageblatt (AbV Art. 16; TaxInfo «Wertberichtigung auf Forderungen (Delkredere)», Ziffern 2 und 3). Wertberichtigung auf dem Warenlager, ausgewiesen in der Jahresrechnung oder im Einlageblatt (AbV Art. 17). Wertberichtigungen über den Höchstsätzen sind Erfolgskorrekturen (WL 2025, S. 56).
16. Ausserordentlicher Aufwand (`ga-ausserordentlich`): z. B. die erstmalige Bildung des Delkredere und der privilegierten Reserven auf dem Warenlager, ausserordentliche Abschreibungen, Gründungskosten und die Bildung übriger steuerlich zulässiger Reserven und Rückstellungen (WL 2025, S. 52).
17. Verluste (`ga-verluste`): Eingetretene und verbuchte Verluste auf Geschäftsvermögen (StG Art. 32 Abs. 2 Bst. b; DBG Art. 27 Abs. 2 Bst. b). Verlustüberschüsse aus einer Anzahl vorangegangener Geschäftsjahre, soweit noch nicht berücksichtigt: zuerst mit Grundstückgewinnen aus der Veräusserung von Geschäftsliegenschaften, dann mit dem übrigen Einkommen verrechnet, die ältesten zuerst; Kanton und Bund getrennt (StG Art. 35; DBG Art. 31; WL 2025, S. 62; TaxInfo «Verlustvortrag bei Selbstständigerwerbenden …», Ziffern 1 bis 4). Mit Leistungen Dritter, die im Rahmen einer Sanierung eine Unterbilanz ausgleichen, können auch Verluste aus früheren Geschäftsjahren verrechnet werden, die noch nicht mit Einkommen verrechnet werden konnten (StG Art. 35 Abs. 3; DBG Art. 31 Abs. 2). Beim Kanton sind Verluste aus der Veräusserung von Grundstücken des Geschäftsvermögens abziehbar, soweit eine Verrechnung mit Grundstückgewinnen nicht möglich ist (StG Art. 35 Abs. 4; TaxInfo, Ziffer 3); die Angabe gilt nur für den Kanton (Frage 21). Entscheidungsprotokoll vom 2026-12-11.
18. Aus- und Weiterbildung der Inhaberin oder des Inhabers (`ga-weiterbildung`): Kosten im Zusammenhang mit der selbständigen Erwerbstätigkeit sind Geschäftsaufwand ohne Höchstbetrag; für andere Aus- und Weiterbildungen gilt allenfalls der Abzug mit Höchstbetrag (TaxInfo «Berufsorientierte Aus- und Weiterbildung», Ziffer 3; Abschnitt A).
19. Privatanteile und Naturalbezüge (`ga-privatanteile`): Nutzt die Inhaberin oder der Inhaber Geschäftsvermögen auch privat oder haben geschäftliche Aufwendungen privaten Nutzen und ist das nicht verbucht, wird der Privatanteil als Erfolgskorrektur deklariert, z. B. für Fahrzeug, Energie und Bürotechnik, Löhne des Geschäftspersonals, Versicherungen, Eigenmiete der Privatwohnung, Spesen und Beratung. Ebenso Naturalbezüge der Inhaberin oder des Inhabers und der Familie, die nicht als Ertrag verbucht sind. Bewertung zum Marktwert oder zu den Ansätzen von MB N1 (WL 2025, S. 41, 54 und 57; MB N1, Ziffern 1 bis 5).

Nicht abziehbar (`ga-nicht-abziehbar`):

- Zinsen auf dem eigenen Kapital und der Eigenlohn; sind sie als Aufwand verbucht, werden sie als Erfolgskorrektur deklariert (WL 2025, S. 45 und 59).
- Aufwendungen für die Anschaffung oder Verbesserung von Anlagevermögen; dafür gibt es Abschreibungen (WL 2025, S. 45).
- Kosten des Unterhalts der Inhaberin oder des Inhabers und der Familie, z. B. Miete oder Löhne für Hausangestellte (WL 2025, S. 45).
- Ausgaben zur Schuldentilgung (WL 2025, S. 45).
- Einkommens-, Vermögens- und Grundstückgewinnsteuern der Inhaberin oder des Inhabers (WL 2025, S. 45).
- Bestechungsgelder, Aufwendungen zur Ermöglichung von Straftaten oder als Gegenleistung dafür, Bussen und Geldstrafen sowie finanzielle Verwaltungssanktionen mit Strafzweck (StG Art. 32 Abs. 3; DBG Art. 27 Abs. 3; TaxInfo «Abzugsfähigkeit von Bussen und Bestechungsgeldern»). Bussen, Geldstrafen und finanzielle Verwaltungssanktionen ausländischer Behörden sind abziehbar, wenn die Sanktion gegen den schweizerischen Ordre public verstösst oder die steuerpflichtige Person glaubhaft darlegt, dass sie alles Zumutbare unternommen hat, um sich rechtskonform zu verhalten (StG Art. 32 Abs. 3a; DBG Art. 27 Abs. 4; TaxInfo, «Ausländische Bussen»).
- Persönliche Beiträge an die Säule 3a und Einkäufe in die 2. Säule: kein Geschäftsaufwand. Sind sie verbucht, werden sie als Erfolgskorrektur deklariert und bei den Abzügen für die Vorsorge geltend gemacht (WL 2025, S. 55, 189 und 190; Abschnitt B).
- Abschreibungen, Wertberichtigungen, Rückstellungen und Rücklagen über den Höchstsätzen der AbV sowie Neuanschaffungen über die Erfolgsrechnung, wenn eine Sofortabschreibung unzulässig ist: Erfolgskorrektur (WL 2025, S. 56).
- Verluste aus Liebhaberei (Grundsätze dieses Abschnitts).

Belege für die Checkliste insgesamt: Jahresrechnung bzw. Aufstellungen der vereinfachten Buchführung (WL 2025, S. 38), Abschreibungstabellen (StG Art. 33 Abs. 1; WL 2025, S. 50), Verzeichnis der besonders gefährdeten Forderungen (TaxInfo «Wertberichtigung auf Forderungen (Delkredere)», Ziffer 3), Kopie des Abschreibungskontos bei einer Sofortabschreibung (TaxInfo «Sofortabschreibungen», Ziffer 1.1), Bordbuch bei effektivem Privatanteil am Fahrzeug (TaxInfo «Private Nutzung eines Geschäftsfahrzeugs», Ziffer 4.3) und Tabellen zu Rückstellungen ohne Buchführungspflicht (TaxInfo «Rückstellungen», Ziffer 2.1).

## M Grundstücke im Privatvermögen

TaxBear zeigt keine Abzüge für Grundstücke, nur einen Hinweis, dass es sie gibt und wo sie stehen (spec.md, Abschnitt 7; Entscheidungsprotokoll vom 2026-12-14 und vom 2026-12-16, Task 7.7).

### Kosten für Grundstücke im Privatvermögen

- Kennung: `grundstueckskosten`
- Art: Hinweis, ohne Berechnung. TaxBear zeigt ihn, wenn auf der Karte «Themen des Haushalts» angekreuzt ist, dass die Person bzw. das Ehepaar privat ein Haus, eine Wohnung oder ein anderes Grundstück besitzt, auch ausserhalb des Kantons Bern (Frage `grundstueck`; Entscheidungsprotokoll vom 2026-12-16).
- Bezug: Haushalt · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Grundstücke/Liegenschaften im Privatvermögen > Grundstückskosten (S. 147 und 163–168); Formular 7, Ziffer 7.2
- Ziffer VV: – (Die Übersicht 2026 führt die Grundstückskosten nicht.)
- Rechtsgrundlage: Kanton StG Art. 36; Bund DBG Art. 32 Abs. 2 bis 4, WL 2a, Ziffer 8
- Bedingungen:
  1. Bei Grundstücken im Privatvermögen sind abziehbar: beim Kanton die Unterhaltskosten, die Versicherungsprämien, die Liegenschaftssteuern der Gemeinde und die Kosten der Verwaltung durch Dritte (StG Art. 36 Abs. 1), beim Bund die Unterhaltskosten, die Kosten der Instandstellung von neu erworbenen Liegenschaften, die Versicherungsprämien und die Kosten der Verwaltung durch Dritte (DBG Art. 32 Abs. 2). Dazu kommen Investitionen, die dem Energiesparen und dem Umweltschutz dienen (beim Bund bestimmt das EFD, welche), Rückbaukosten im Hinblick auf einen Ersatzneubau und die Kosten denkmalpflegerischer Arbeiten, soweit sie nicht subventioniert sind (StG Art. 36 Abs. 1a und 3; DBG Art. 32 Abs. 2 und 3). Der Hinweis nennt als Beispiele nur, was StG und DBG beide aufzählen.
  2. Statt der tatsächlichen Kosten und Prämien ein Pauschalabzug (StG Art. 36 Abs. 2; DBG Art. 32 Abs. 4), gewählt für jedes Grundstück; keinen Pauschalabzug gibt es für Grundstücke, die vorwiegend von Dritten geschäftlich genutzt werden (WL 2025, S. 163; WL 2a, Ziffer 8). Die Sätze des Pauschalabzugs nennt der Hinweis nicht.
  3. Hypothekarzinsen gehören zu den privaten Schuldzinsen (WL 2025, S. 174; Abschnitt F).
  4. Grundstücke einer Erben- oder Miteigentümergemeinschaft werden als Beteiligung an der Gemeinschaft deklariert (WL 2025, S. 147).
  5. TaxBear berechnet diese Abzüge nicht. Kurztext: «Für ein Haus, eine Wohnung oder ein anderes Grundstück in deinem Privatvermögen kannst du Kosten abziehen, z. B. für den Unterhalt. TaxBear berechnet diese Abzüge nicht.»
- Belege: Der Hinweis nennt keine.
- Parameter: keine.
- Unterschiede Kanton und Bund: In den Quellen ja: StG und DBG zählen die Kosten verschieden auf (Bedingung 1), und die Liegenschaftssteuern sind beim Bund im Pauschalabzug enthalten, beim Kanton zusätzlich abziehbar (WL 2025, S. 164 und 165). Der Hinweis nennt nur, was für beide gilt; deshalb kein Vermerk «Kanton und Bund unterschiedlich».
- Einseitig: keine; die Bedingungen 3 und 4 betreffen nur, wo etwas in der gemeinsamen Steuererklärung steht.
- 2027: StG Art. 36 und DBG Art. 32 unverändert (am 2026-12-16 mit den Fassungen 2027 aus dem Register verglichen).

## Fragen an Sandro

Fragen 1 bis 11 (Task 1.2): am 2026-12-10 alle wie empfohlen entschieden. Die Fragen 2, 5 und 10 hat Task 1.3 mit den neuen Quellen geprüft; das Ergebnis und der neue Entscheid stehen jeweils dabei. Fragen 12 bis 18 (Task 1.3): am 2026-12-10 alle wie empfohlen entschieden. Die Entscheide stehen je Frage und im Entscheidungsprotokoll. Offen ist nur noch der Ort bei Frage 4 (bis zur Wegleitung 2026). Fragen 19 bis 22 (Task 1.4): am 2026-12-11 alle wie empfohlen entschieden. Frage 23 (Task 1.7): am 2026-12-11 wie empfohlen entschieden; im Katalog 2026 umgesetzt. Frage 24 (Task 2.1b): am 2026-12-12 aufgenommen; offen bis zur Regel zum Versicherungsabzug.

1. **Ort in der Steuererklärung:** Die Quellen nennen die Gliederung der Wegleitung, aber nirgends, dass sie den Abschnitten in TaxMe-Online entspricht. Die Datei nennt deshalb «Abschnitt gemäss Wegleitung» (Entscheidungsprotokoll vom 2026-12-10, Vorschlag Claude). Bestätigst du die Bezeichnung? Entscheid (wie empfohlen): ja, und bei der Verifizierung einige Abschnitte stichprobenweise in TaxMe-Online vergleichen. Zusätzlich wünscht Sandro je Abzug den Ort in TaxMe-Online; öffentliche Quellen nennen ihn nicht, deshalb trägt Task 7.6 die Orte am Schluss zusammen (spec.md, Offene Fragen).
2. **Aus- und Weiterbildung beim Kanton:** Gilt der Höchstbetrag je Ehegatte wie beim Bund (KS 42, Ziffern 4.2 und 4.3)? Die Wegleitung 2025 sagt es nicht. Entscheid (wie empfohlen): in Task 1.3 die TaxInfo-Seite «Berufsorientierte Aus- und Weiterbildung», auf die die Wegleitung verweist (S. 188), als Quelle aufnehmen und dort nachsehen. Ergebnis Task 1.3: Auch TaxInfo nennt den Bezug nicht. StG Art. 38 Abs. 1 Bst. n und DBG Art. 33 Abs. 1 Bst. j haben denselben Wortlaut («bis zum Gesamtbetrag»); nur KS 42 legt für den Bund fest, dass der Höchstbetrag je Ehegatte gilt. Neuer Entscheid (wie empfohlen): beim Kanton den Höchstbetrag je Person zeigen und, wenn beide Ehegatten Kosten haben, «Bitte prüfen» mit Hinweis, bis die Wegleitung 2026 oder eine Auskunft der Steuerverwaltung es klärt.
3. **Wochenaufenthalt, Verpflegung beim Kanton:** Die Wegleitung 2025 knüpft die Pauschale an das Fehlen einer Kochgelegenheit (S. 181), BKV und EFD-VO nicht. Entscheid (wie empfohlen): nach der Kochgelegenheit fragen, bei «ja» «Bitte prüfen» mit Hinweis zeigen und mit der Wegleitung 2026 abgleichen.
4. **Säule 3a, Einkauf:** Den Ort in der Steuererklärung 2026 nennt erst die Wegleitung 2026; die Wegleitung 2025 kennt den Einkauf nicht, der Vermerk «gemäss Wegleitung 2025» passt also nicht. Entscheid (wie empfohlen): Ort leer lassen und den Abzug zeigen, sobald die übrigen Angaben verifiziert sind; mit der Wegleitung 2026 ergänzen.
5. **Versicherungsabzug bei Ehepaaren:** Gilt der höhere Höchstbetrag «ohne Pensionskasse oder Säule 3a», wenn nur ein Ehegatte vorsorgt? StG Art. 38 Abs. 1 Bst. g Ziff. 3, DBG Art. 33 Abs. 1bis Bst. a und WL 2a, Ziffer 14 sprechen von «Steuerpflichtigen». Entscheid (wie empfohlen): in Task 1.3 die TaxInfo-Seite «Versicherungsabzug», auf die die Wegleitung verweist (S. 194), als Quelle aufnehmen und dort nachsehen. Ergebnis Task 1.3: Keine Quelle regelt den Fall ausdrücklich. TaxInfo «Versicherungsabzug» knüpft daran an, ob «im Steuerjahr Beiträge» an die 2. Säule oder die Säule 3a «abgezogen worden sind», WL 2a, Ziffer 14, an die Beiträge im Lohnausweis und den Abzug in der Steuererklärung. Bei Verheirateten gilt der Betrag «zusammen» (StG Art. 38 Abs. 1 Bst. g Ziff. 1) bzw. für das Ehepaar insgesamt (KS 30, Ziffer 7), und Ehepaare füllen eine gemeinsame Steuererklärung aus (WL 2025, S. 11). Neuer Entscheid (wie empfohlen): den höheren Höchstbetrag nur zeigen, wenn in der gemeinsamen Steuererklärung keine Beiträge abgezogen werden; sonst den tieferen, mit «Bitte prüfen» und Hinweis, bis die Wegleitung 2026 oder eine Auskunft der Steuerverwaltung den Fall klärt.
6. **Heim, Grenze der Pflegezeit:** Nach der Pflegestufe stimmen die Quellen überein. Bei den Minuten widersprechen sie sich genau an der Grenze: Wegleitung, KS 11 und TaxInfo «Behinderungsbedingte Kosten» sagen «mindestens», TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim» zählt im System BESA «bis» zu derselben Anzahl als ohne Behinderung. Ab 2027 legt KS 11a die Grenze beim Bund so fest wie diese TaxInfo-Seite: «bis» zur Anzahl Minuten ohne, «mehr als» mit Behinderung (Ziffern 3.2.7 und 4.1). Entscheid (wie empfohlen): nach der Pflegestufe fragen, wie die Wegleitung sie nennt (S. 206), und bei anderen Einstufungssystemen oder unklarer Einstufung «Bitte prüfen» zeigen.
7. **Heim, Pauschale für Lebenshaltungskosten bei Ehepaaren:** Die Wegleitung nennt einen Betrag für Alleinstehende und einen für Ehepaare (S. 206). TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim» gibt den tieferen Betrag auch Ehepaaren, bei denen nur eine Person als behindert gilt, und den höheren nur, wenn beide als behindert gelten (Ziffer 3). Entscheid (wie empfohlen): TaxInfo folgen, weil genauer, und mit der Wegleitung 2026 abgleichen.
8. **Fahrkosten, höhere Kosten des privaten Fahrzeugs beim Bund:** Beim Kanton erlaubt das StG den Nachweis höherer Kosten (Art. 31 Abs. 2), und die Wegleitung bestätigt das (S. 179). Beim Bund sieht DBG Art. 26 Abs. 2 den Nachweis höherer Kosten nur für die übrigen Berufskosten vor, und die EFD-VO legt einen Ansatz pro Kilometer fest (Art. 5 Abs. 2 Bst. b; Anhang Ziffer 2). Die Wegleitung 2a nennt einen Abzug «bis zu» diesem Ansatz, verlangt aber allgemein den Nachweis der tatsächlichen Auslagen, wenn Abzüge die Ansätze übersteigen (Ziffer 10). Entscheid (wie empfohlen): beim Bund nur den Kilometeransatz zeigen und bei höheren Kosten «Bitte prüfen».
9. **Belege, die die bernischen Quellen nicht nennen** (Wochenaufenthalt, Einkauf in die Pensionskasse, AHV/IV/EO-Beiträge Nichterwerbstätiger, Parteibeiträge): Entscheid (wie empfohlen): nur anzeigen, was eine Quelle nennt, und das Feld sonst leer lassen, statt eigene Empfehlungen zu formulieren.
10. **Behinderungsbedingte Kosten volljähriger Kinder in Ausbildung:** KS 11 erlaubt die Pauschalen auch für Kinder in Ausbildung (Ziffer 5.2.1), TaxInfo nur für minderjährige Kinder (Ziffer 2.2). Ab 2027 erwähnt KS 11a, Ziffer 5.2.1, den Pauschalabzug nicht mehr. Entscheid (wie empfohlen): mit dem Teil Familie (Task 1.3) klären; bis dahin für volljährige Kinder nur effektive Kosten zeigen, mit Hinweis auf die abweichende Praxis. Ergebnis Task 1.3: Die Quellen zur Familie (MB 12, KS 30, TaxInfo «Unterstützungsbedürftige erwerbsunfähige Personen», Ziffer 7.4) klären die Pauschalen nicht. Neuer Entscheid (wie empfohlen): beim Kanton für volljährige Kinder nur die effektiven Kosten zeigen (TaxInfo); beim Bund 2026 «Bitte prüfen» mit Hinweis auf KS 11, Ziffer 5.2.1; für 2027 nach KS 11a in Task 1.11 neu beurteilen.
11. **Pauschale für Blinde beim Bund:** Wegleitung 2025 (S. 207) und TaxInfo «Behinderungsbedingte Kosten» (Ziffer 3.4) nennen für die bernische Steuererklärung eine Pauschale für Blinde, ohne Kanton und Bund zu unterscheiden; KS 11, Ziffer 4.4, nennt nur die Pauschalen bei Hilflosenentschädigung, für Gehörlose und bei Dialyse. Entscheid (wie empfohlen): die Pauschale beim Kanton zeigen und beim Bund «Bitte prüfen» mit Hinweis auf KS 11, bis die Wegleitung 2026 oder eine Auskunft der Steuerverwaltung es klärt.
12. **Bund: Abweichungen des KS 30 von den bernischen Quellen.** MB 12, die Wegleitung und TaxInfo gelten für die bernische Steuererklärung und unterscheiden meist nicht zwischen Kanton und Bund; das KS 30 der ESTV gilt nur für den Bund. In diesen Punkten weicht es ab:
    - Kinderdrittbetreuung im Konkubinat, elterliche Sorge bei einem Elternteil, ohne Kinderalimente: laut KS 30 nur der Elternteil mit der elterlichen Sorge (Ziffern 8.4.3 und 14.6.1), laut MB 12 und TaxInfo grundsätzlich beide je die Hälfte der Kosten.
    - Aufteilung der Kinderdrittbetreuung unter getrennt veranlagten Eltern: laut KS 30 je höchstens die Hälfte des Höchstbetrags, eine andere Aufteilung begründet und nachgewiesen (Ziffern 8.4.3 und 8.4.4); laut MB 12 und TaxInfo je die Hälfte der Kosten, zusammen höchstens der Höchstbetrag.
    - Kinderdrittbetreuung bei Arbeitslosigkeit (Kurse auf Veranlassung des RAV, Vorstellungsgespräche), bei beruflicher Weiterbildung und bei Umschulung: nur im KS 30 (Ziffer 8.3).
    - Kinderalimente im Konkubinat: Das KS 30 nennt die Genehmigung durch die KESB nicht (Ziffer 14.7).
    - Unterstützungsabzug: Das KS 30 lässt ihn auch für Arbeitslose und für Alleinerziehende mit vorschulpflichtigen Kindern zu (Ziffer 11); TaxInfo zählt Arbeitslose nicht zu den Erwerbsunfähigen (Ziffer 1), die Wegleitung «nicht zwingend» (S. 203).
    - Kinderabzug für volljährige Kinder: Das KS 30 lässt eine Zweitausbildung aus sachlichen Gründen zu (Ziffer 10.3); MB 12 und die Wegleitung sprechen von der Erstausbildung.
    - Zuschlag zum Versicherungsabzug für ein gemeinsames volljähriges Kind: Das KS 30 verlangt den Nachweis der Prämien (Ziffern 14.10.2 und 14.13.2); MB 12 nennt ihn nicht.

    Entscheid (wie empfohlen): beim Kanton den bernischen Quellen folgen; beim Bund in diesen Fällen «Bitte prüfen» mit Hinweis auf beide Quellen zeigen, bis die Wegleitung 2026 oder eine Auskunft der Steuerverwaltung es klärt.
13. **Kanton, Abzug vom Vermögen bei hälftigem Kinderabzug:** StG Art. 64 Abs. 1 Bst. b gewährt ihn «für jedes Kind, für das der Abzug nach Artikel 40 Absatz 3 Buchstabe a beansprucht werden kann». Ob Eltern mit je einem halben Kinderabzug je den ganzen oder je den halben Abzug vom Vermögen erhalten, sagen die gesichteten Quellen nicht; StG Art. 40 Abs. 8 nennt ihn nicht. Entscheid (wie empfohlen): in diesem Fall «Bitte prüfen» mit Hinweis zeigen, bis die Wegleitung 2026 oder eine Auskunft der Steuerverwaltung es klärt.
14. **Jahr der Volljährigkeit und Altersgrenzen:**
    - Mit Kinderalimenten wird der Kinderabzug im Jahr der Volljährigkeit tagesgenau aufgeteilt (MB 12, Ziffern 13.2 und 14.2; WL 2025, S. 23), und die Kinderalimente sind nur bis zur Volljährigkeit abziehbar (MB 12, Ziffer 12).
    - Beim Bund entfällt der Kinderabzug, wenn das Kind am Ende des Jahres volljährig und nicht in Ausbildung ist (KS 30, Ziffer 10.2); die bernischen Quellen sagen das nicht ausdrücklich.
    - Kinderdrittbetreuung: Wegleitung und KS 30 nennen als Ende den Geburtstag, TaxInfo das Ende des Geburtsmonats (WL 2025, S. 14; KS 30, Ziffer 8.2; TaxInfo «Kinderdrittbetreuungskosten», Ziffer 1).

    Entscheid (wie empfohlen): nicht tagesgenau rechnen; in diesen Jahren nach dem Geburtsmonat fragen und den Abzug mit «Bitte prüfen» und einem Hinweis auf die Regel der Quelle zeigen; bei der Kinderdrittbetreuung nennt der Hinweis beide Fassungen.
15. **Kanton, Versicherungsabzug ohne Vorsorge:** Gilt der feste Betrag als Mindestbetrag, wenn die Person keine Beiträge an die 2. Säule oder die Säule 3a abzieht und ihre effektiven Prämien tiefer sind? StG Art. 38 Abs. 1 Bst. g nennt in den Ziffern 1 und 2 feste Beträge; nach Ziffer 3 «erhöht sich der Abzug» ohne solche Beiträge «auf höchstens» einen höheren Betrag. TaxInfo «Versicherungsabzug» nennt für den Kanton «einen fixen Minimalbetrag, der unabhängig der effektiv geleisteten Beiträge (pauschal) gewährt wird, also auch, wenn diese niedriger wären», führt die Beträge ohne Vorsorge in der Tabelle aber als «bis … (effektiv)». Die Wegleitung 2025 sagt es nicht (S. 194 und 195). Entscheid (wie empfohlen): so lesen, dass der feste Betrag auch ohne Vorsorge gilt und sich mit den effektiven Kosten bis zum höheren Höchstbetrag erhöht; bis zum Abgleich mit der Wegleitung 2026 mit Hinweis.
16. **Ausbildungskosten, die volljährige Kinder selbst tragen, und Zweitausbildungen:** TaxInfo «Auswärtige Ausbildung bzw. zusätzliche Ausbildungskosten» verweist dafür auf die Seiten «Ausbildungskosten im Studium und in der Berufslehre», «Zweitausbildungen» und «Berufsorientierte Aus- und Weiterbildung» (Ziffer 1). Nur die letzte ist im Register (Abschnitt A, Weiterbildung). Entscheid (wie empfohlen): die beiden anderen Seiten mit dem nächsten Task (1.4) zur Freigabe vorlegen und dann prüfen, ob sie den Weiterbildungsabzug für Studierende und Lernende ergänzen; bis dahin in diesen Fällen nur einen Hinweis zeigen. Ergebnis Task 1.4: Beide Seiten sind im Register (`be-taxinfo-ausbildungskosten-studium`, `be-taxinfo-zweitausbildung`) und ausgewertet: Weiterbildung, Bedingung 7; Auswärtige Ausbildung, Bedingung 6; Kinderabzug, Bedingung 1. Der Hinweis ist nicht mehr nötig.
17. **Kinder-Haushaltsabzug bei getrennt veranlagten Eltern in separaten Haushalten:** MB 12 gibt ihn dem Elternteil, bei dem das Kind lebt, mit Kinderalimenten für ein minderjähriges Kind dem Elternteil, der sie versteuert, und teilt ihn nur, wenn das Kind abwechselnd bei beiden Eltern lebt (Ziffer 14.1). TaxInfo «Abzug für Alleinstehende mit eigenem Haushalt» gibt Eltern mit je einem halben Kinderabzug und Eltern, von denen der eine den Kinder- und der andere den Unterstützungsabzug hat, je nur einen halben Kinder-Haushaltsabzug (Ziffer 2). StG Art. 40 Abs. 8 und 9 zählen ihn nicht zu den zusammenhängenden Abzügen, die Eltern je hälftig geltend machen. Für Kinder, die im Steuerjahr volljährig werden, und für volljährige Kinder in Erstausbildung nennt MB 12 ihn nur in den Zeilen «Mit Kinderalimenten» (Ziffern 14.2 und 14.3). Entscheid (wie empfohlen): MB 12 folgen, weil es zum Gesetzestext passt; wo TaxInfo abweicht und wo MB 12 den Abzug nicht nennt, «Bitte prüfen» mit Hinweis zeigen.
18. **Kanton, Stiefkinder beim Kinderabzug:** Das KS 30 gibt beim Bund gemeinsam veranlagten Ehegatten den Kinderabzug auch für Stiefkinder (Ziffer 10.1). StG Art. 40 Abs. 3 Bst. a, MB 12, die Wegleitung 2025 und die gesichteten TaxInfo-Seiten erwähnen Stiefkinder beim Kinderabzug nicht; Stiefeltern nennen MB 12 und TaxInfo nur bei der Kinderdrittbetreuung (MB 12, Ziffer 11; TaxInfo «Kinderdrittbetreuungskosten», Ziffern 2 und 3.1). Entscheid (wie empfohlen): beim Kanton für Stiefkinder «Bitte prüfen» mit Hinweis zeigen, bis die Wegleitung 2026 oder eine Auskunft der Steuerverwaltung es klärt.
19. **Hinweis zu den Sozialversicherungsbeiträgen Selbständiger:** TaxBear berechnet die Beiträge nicht (Entscheidungsprotokoll vom 2026-12-11). Keine Quelle im Register nennt dazu die Ausgleichskasse oder eine Beitragsverfügung; die Wegleitung sagt nur, dass die Beiträge der Inhaberin oder des Inhabers zum Personalaufwand gehören (WL 2025, S. 47). Empfehlung: Der Hinweis sagt nur, was die Steuerquellen sagen, etwa «Diese Beiträge gehören als Personalaufwand in deine Buchhaltung. TaxBear berechnet sie nicht.» Eine Quelle der AHV käme nur mit deiner Freigabe ins Register. Entscheid (wie empfohlen): Der Hinweis lautet «Diese Beiträge gehören als Personalaufwand in deine Buchhaltung. TaxBear berechnet sie nicht.» und nennt die Ausgleichskasse nicht.
20. **Arbeitsraum in der eigenen Wohnung:** Für Selbständige habe ich keine öffentliche Quelle der Steuerverwaltung des Kantons Bern oder der ESTV gefunden. TaxInfo hat dazu nur Seiten für unselbständig Erwerbende («Abzug für Arbeitszimmer bei unselbständiger Erwerbstätigkeit», «Homeoffice bei unselbständiger Erwerbstätigkeit»). Empfehlung: kein eigener Posten in der Checkliste; unter «Miete und Geschäftsräume» nur die Geschäftsräume nach WL 2025, S. 48, und die Privatanteile nach S. 54 (Entscheidungsprotokoll vom 2026-12-11: Arbeitsraum nur mit öffentlicher Quelle). Entscheid (wie empfohlen): kein eigener Posten; unter «Miete und Geschäftsräume» nur die Geschäftsräume und die Privatanteile nach der Wegleitung.
21. **Eine Checkliste für Kanton und Bund:** Formular 9 gilt für beide Steuerhoheiten, aber die AbV und mehrere TaxInfo-Seiten (z. B. Sofortabschreibungen, Rückstellungen, Delkredere, Leasing) sind Quellen des Kantons; für die Abschreibungen beim Bund gilt MB A. Empfehlung: eine gemeinsame Checkliste mit den bekannten Unterschieden (Anfang von Abschnitt L); Posten, zu denen nur Quellen des Kantons etwas sagen, sind in der Checkliste so gekennzeichnet. Entscheid (wie empfohlen): eine gemeinsame Checkliste mit den bekannten Unterschieden; Posten, zu denen nur Quellen des Kantons etwas sagen, zeigt TaxBear mit einem Vermerk.
22. **Werte in den Grundsätzen für Selbständige:** Einige Grundsätze hängen von Werten ab: Stichtag für den ersten Geschäftsabschluss, Umsatzgrenze für die vereinfachte Buchhaltung, Aufbewahrungsfrist und Anzahl Jahre für den Verlustvortrag. AK-3.5 verlangt eine Checkliste «ohne Beträge». Empfehlung: diese vier Werte als Parameter mit Quelle erfassen, von dir verifizieren lassen und anzeigen, weil sie bestimmen, ob eine Regel gilt; Sätze und Ansätze (Abschreibungen, Wertberichtigungen, Sofortabschreibungen, Privatanteile) zeigt TaxBear nicht, sondern verweist auf die Quelle. Entscheid (wie empfohlen): die vier Werte als Parameter mit Quelle erfassen und nach der Verifizierung anzeigen; Sätze und Ansätze nicht.

23. **Kinderabzug bei alleiniger elterlicher Sorge, wenn das Kind beim anderen Elternteil lebt:** Fliessen keine Kinderalimente und hat nur ein Elternteil die elterliche Sorge, geben die Wegleitung 2025 (S. 21) und MB 12, Ziffer 3, den ganzen Kinderabzug dem Elternteil mit der elterlichen Sorge, im gemeinsamen wie in getrennten Haushalten; KS 30, Ziffer 14.6.1, ebenso für den gemeinsamen Haushalt. Die Tabelle in MB 12, Ziffer 14.1, gibt ihn in getrennten Haushalten dem Elternteil, bei dem das Kind lebt. Meist ist das derselbe Elternteil; lebt das Kind aber beim Elternteil ohne Sorge, widersprechen sich die Quellen. Empfehlung: in diesem Fall «Bitte prüfen» mit Hinweis auf beide Stellen zeigen, bis die Wegleitung 2026 oder eine Auskunft der Steuerverwaltung es klärt. Entscheid (wie empfohlen): «Bitte prüfen» mit Hinweis auf beide Stellen; der Katalog 2026 enthält diesen Text (Task 1.7, Eintrag `kinderabzug`, `bitte_pruefen_sorge_wohnort`).

24. **Prämien der Säule 3b im Versicherungsabzug:** Die Wegleitung 2025 nennt die Säule 3b im Titel des Abschnitts zum Versicherungsabzug («Prämien für Krankenkasse, Invaliden- und Unfallversicherung, Säule 3b sowie erhaltene Zinsen aus Sparkapitalien», S. 194–197) und erfasst die Prämien unter «Übriges Vermögen / Kapital- und Rentenversicherungen (Säule 3b)» (S. 196). Abschnitt C, Bedingung 1, nennt sie nicht als Teil des Abzugs. Offen ist, ob die Prämien der Säule 3b beim Kanton und beim Bund in den Versicherungsabzug zählen. Das Antwortmodell hat dafür noch kein Feld; `household.insurance_premiums` nennt wie Bedingung 1 nur Krankenkasse, Unfall- und Invalidenversicherung (Task 2.1b). Empfehlung: mit der Regel zum Versicherungsabzug anhand der Rechtsgrundlagen in Abschnitt C klären; zählen die Prämien dazu, kommt ein Feld dazu. Entscheid (wie empfohlen): so; offen bis zur Regel zum Versicherungsabzug. Ergebnis Task 2.7: Die Prämien der Säule 3b zählen beim Kanton und beim Bund. StG Art. 38 Abs. 1 Bst. g nennt Beiträge «für die private Alters- und Hinterbliebenenvorsorge, Lebensversicherung und dergleichen», DBG Art. 33 Abs. 1 Bst. g «die Einlagen, Prämien und Beiträge für die Lebens-, die Kranken- und die nicht unter Buchstabe f fallende Unfallversicherung», Wegleitung 2a, Ziffer 14, «Prämien und Beiträge für Kranken-, Unfall-, Lebens- und Rentenversicherungen»; TaxInfo «Versicherungsabzug» nennt die Säule 3b ausdrücklich (Einleitung). Dafür gibt es das Feld `household.pillar_3b_premiums` (Entscheidungsprotokoll vom 2026-12-13).

Die Fragen 25 bis 28 ergaben sich beim Herleiten der Erwartungen für die ersten 8 Fallbeispiele (Task 2.2); die Fälle rechnen mit der Empfehlung.

25. **Kinderdrittbetreuung bei alternierender Obhut, Kanton (Fall `persona-4-luca`):** Wohnt das Kind abwechselnd bei beiden Elternteilen, kann jeder Elternteil die Hälfte der Kosten abziehen; eine andere Aufteilung ist nachzuweisen, die Voraussetzungen müssen für beide Elternteile erfüllt sein, und zusammen gilt höchstens der Höchstbetrag je Kind (TaxInfo «Kinderdrittbetreuungskosten», Ziffer 3.2; MB 12, Ergänzende Hinweise). Das Antwortmodell kennt nur die selbst getragenen Kosten (`child.childcare_amount`), nicht die gesamten Kosten, und nicht, ob der andere Elternteil die Voraussetzungen erfüllt. Varianten: (a) «voraussichtlich» mit dem Höchstbetrag je Kind, ohne abziehbaren Betrag; (b) bei alternierender Obhut zusätzlich die gesamten Kosten erfragen und die Hälfte rechnen; (c) die selbst getragenen Kosten als abziehbaren Betrag zeigen, was zu viel ergibt, wenn jemand mehr als die Hälfte trägt. Zudem fehlt im Eintrag `kinderdrittbetreuung` des Katalogs 2026 der Satz, dass die Voraussetzungen bei alternierender Obhut für beide Elternteile erfüllt sein müssen. Empfehlung: (a), das Antwortmodell bleibt, wie es ist; Task 2.5 ergänzt den fehlenden Satz mit TaxInfo, Ziffer 3.2. Entscheid (wie empfohlen): (a); Task 2.5 ergänzt den Satz. Seit der Aufteilung der Regeln Familie (Entscheidungsprotokoll vom 2026-12-12) ergänzt ihn Task 2.6. Erledigt mit Task 2.6.

26. **Zweiverdienerabzug beim Kanton, Grundlage der 2 Prozent (Fall `persona-2-marco-lea`):** StG Art. 38 Abs. 2 nennt 2 Prozent «vom Erwerbseinkommen beider Ehegatten», höchstens 9500, und begrenzt den Abzug in Bst. a «unter Berücksichtigung der Gewinnungskosten (Art. 31–35) und der Abzüge gemäss Absatz 1 Buchstaben d bis f» auf das kleinere Erwerbseinkommen. Die Übersicht 2026 (S. 2) sagt «2% des Gesamteinkommens». Ob die 2 Prozent vom Nettolohn oder vom Nettolohn abzüglich der Berufskosten zu rechnen sind, sagen die Quellen im Register nicht; für Marco und Lea ergäbe das 3400 oder 3298. Die Wegleitung 2025 (S. 13) verweist auf die TaxInfo-Seite «Zweiverdienerabzug», die nicht im Register steht. Empfehlung: Task 2.5 nimmt diese Seite ins Register auf und klärt damit die Grundlage; bis dahin erwartet der Fall beim Kanton «automatisch» ohne Betrag. Entscheid (wie empfohlen): so; offen bis Task 2.5. Ergebnis Task 2.5: Laut TaxInfo «Zweiverdienerabzug», Ziffer 2, zählt zum Erwerbseinkommen beider Ehegatten der Nettolohn bzw. das steuerbare Einkommen aus selbständiger Erwerbstätigkeit; die Berufskosten gehen erst in der Kontrollrechnung beim kleineren Erwerbseinkommen ab. Für Marco und Lea sind es 3400.

27. **Säule 3a ohne Pensionskasse, Grundlage bei Selbständigen (Fall `persona-3-sara`):** Ohne Pensionskasse sind höchstens 20 Prozent des Erwerbseinkommens abziehbar; bei Selbständigen ist das der Saldo der Erfolgsrechnung nach Abzug der persönlichen Beiträge an AHV, IV und EO (KS 18a, Ziffer 5.5; TaxInfo «Säule 3a», Ziffer 1.2). `person.self_employment_income` heisst «Einkommen aus selbständiger Erwerbstätigkeit; negativ bei einem Verlust» und sagt nicht, ob diese Beiträge abgezogen sind. Der Fall nimmt an, die 92000 seien nach Abzug der Beiträge. Empfehlung: Task 2.4 schärft die Beschreibung des Feldes. Entscheid (wie empfohlen): so.

28. **Grundlage für Vergabungen und den Selbstbehalt bei Krankheitskosten (Fall `persona-2-marco-lea`):** Die Grundlage ist das Einkommen nach den Aufwendungen und den allgemeinen Abzügen, aber vor den Krankheitskosten und den Vergabungen (StG Art. 38a Abs. 1; DBG Art. 33a; Wegleitung 2a, Ziffern 21.1 und 21.2: «Nettoeinkommen gemäss Ziffer 20»). Wegleitung 2025 (S. 199, 204) und Übersicht nennen sie «Reineinkommen». `household.net_income_be` und `household.net_income_ch` sind als diese Grundlage gedacht (Entscheidungsprotokoll vom 2026-12-12), ihre Beschreibung sagt aber «wie die Steuererklärung es ausweist». Der Fall rechnet mit den Feldern als Grundlage. Empfehlung: Task 2.7 schärft die Beschreibung der beiden Felder («vor Abzug der Krankheits- und Unfallkosten und der Vergabungen»). Entscheid (wie empfohlen): so. Erledigt mit Task 2.7.

Frage 29 ergab sich beim Umsetzen der Regeln Berufskosten (Task 2.3).

29. **Nebenerwerb nur während eines Teils des Jahres (Regel `berufskosten-nebenerwerb`):** Die Pauschale ist ein Prozentsatz der Einkünfte aus dem Nebenerwerb, mit Mindest- und Höchstbetrag «im Jahr» (BKV Art. 13; EFD-VO Art. 10 und Anhang Ziffer 1). Für einen Nebenerwerb während eines Teils des Jahres verlangt die Wegleitung 2a eine angemessene Kürzung (Ziffer 10), ohne zu sagen wie. TaxBear fragt nur beim Haupterwerb nach Teilzeit und unterjähriger Tätigkeit (`person.part_time`), nicht beim Nebenerwerb. Empfehlung: Die Regel rechnet die Pauschale ungekürzt; die Bedingung zur Kürzung steht auf der Karte. Bei Bedarf ergänzt eine spätere Version ein Feld für den Nebenerwerb. Entscheid (wie empfohlen): so.

Die Fragen 30 und 31 ergaben sich beim Planen der Regeln Familie I (Task 2.5).

30. **Zweiverdienerabzug beim Kanton, Einkauf in die Pensionskasse:** Bei zwei Erwerbseinkommen darf der Abzug nicht höher sein als das kleinere Erwerbseinkommen nach Abzug der Gewinnungskosten und der Abzüge nach Abs. 1 Bst. d bis f (StG Art. 38 Abs. 2 Bst. a). Bst. d nennt die «periodischen und einmaligen Beiträge» an Einrichtungen der beruflichen Vorsorge, also auch den Einkauf. TaxInfo «Zweiverdienerabzug», Ziffer 2, nennt für diese Kontrollrechnung die Beiträge an «Pensionskassen (ohne Einkauf)». Die Quellen widersprechen sich. Empfehlung: Ändert der Einkauf das Ergebnis, zeigt die Zeile «Bitte prüfen» mit einem Hinweis auf beide Quellen und ohne abziehbaren Betrag; sonst rechnet TaxBear ohne Hinweis. Entscheid (wie empfohlen): so; offen, bis eine Quelle es klärt.
31. **Pflegekinder beim Kinderabzug des Kantons:** Das StG gewährt den Kinderabzug für jedes minderjährige oder in Ausbildung stehende Kind, «für dessen Unterhalt die steuerpflichtige Person sorgt» (Art. 40 Abs. 3 Bst. a), und sagt nicht, ob ein Kindesverhältnis nötig ist. MB 12 und die Wegleitung 2025 nennen Pflegeeltern nur bei der Kinderdrittbetreuung (MB 12, Ziffer 11), nicht beim Kinderabzug. TaxInfo «Unterstützungsbedürftige erwerbsunfähige Personen», Ziffer 7.1, nennt für Pflegeeltern, die für den Unterhalt der Pflegekinder aufkommen, den Unterstützungsabzug; beim Bund erhalten Pflegeeltern keinen Kinderabzug, aber allenfalls den Unterstützungsabzug (KS 30, Ziffer 10.1). Empfehlung: beim Kanton «Bitte prüfen» mit diesem Hinweis, beim Bund nicht anwendbar. Entscheid (wie empfohlen): so; offen, bis eine Quelle es klärt.

Die Fragen 32 und 33 ergaben sich beim Planen der Regeln Familie II (Task 2.6).

32. **Kinderdrittbetreuung, Nanny oder Au-pair für mehrere Kinder:** Als Kosten der Drittbetreuung gilt pauschal ein Anteil am Nettolohn der Nanny bzw. des Au-pairs (TaxInfo «Kinderdrittbetreuungskosten», Ziffer 4.2); der Höchstbetrag gilt je Kind (TaxInfo, Ziffer 4.1; StG Art. 38 Abs. 1 Bst. l; DBG Art. 33 Abs. 3). Wie dieser Anteil auf mehrere betreute Kinder zu verteilen ist, sagen die gesichteten Quellen nicht (WL 2025, S. 14 und 15; KS 30, Ziffer 8.5). Empfehlung: Betreut die Nanny bzw. das Au-pair mehrere Kinder, für die der Abzug in Frage kommt, «Bitte prüfen» mit dem Höchstbetrag je Kind und ohne abziehbaren Betrag. Entscheid (wie empfohlen): so; offen, bis eine Quelle es klärt.
33. **Kinderalimente bei alleiniger elterlicher Sorge der zahlenden Person:** Das StG lässt Unterhaltsbeiträge an einen Elternteil für die Kinder «unter dessen Obhut» zum Abzug zu (Art. 38 Abs. 1 Bst. c), das DBG für die Kinder «unter dessen elterlicher Sorge» (Art. 33 Abs. 1 Bst. c). MB 12, Ziffer 12, nennt in separaten Haushalten Kinderalimente an den Elternteil, «unter dessen Obhut das Kind steht (alleinige elterliche Sorge)», und bei gemeinsamer elterlicher Sorge Kinderalimente aufgrund einer Unterhaltsvereinbarung. Hat die zahlende Person die elterliche Sorge allein, hat der andere Elternteil keine elterliche Sorge; ob die Kinderalimente dann abziehbar sind, sagen die Quellen nicht einheitlich. Empfehlung: «Bitte prüfen» mit einem Hinweis auf die Quellen. Entscheid (wie empfohlen): so; offen, bis eine Quelle es klärt.

Die Fragen 34 und 35 ergaben sich beim Planen der Regeln Versicherungen und Gesundheit (Task 2.7).

34. **Mehrere Pauschalen für eine Person mit Behinderung:** Wegleitung 2025 (S. 207) und TaxInfo «Behinderungsbedingte Kosten» (Ziffer 3.4) nennen die Pauschalen bei Hilflosenentschädigung, bei Dialyse, für Gehörlose und für Blinde, sagen aber nicht, ob eine Person mehrere davon zusammen abziehen kann; mit einer Pauschale sind sämtliche behinderungsbedingten Kosten abgegolten. Das KS 11 nennt die Pauschalen für Gehörlose und bei Dialyse «unabhängig vom Bezug einer Hilflosenentschädigung» (Ziffer 4.4). Empfehlung: Kommen für eine Person mehrere Pauschalen in Frage, «Bitte prüfen» ohne Betrag mit einem Hinweis auf die Quellen. Entscheid (wie empfohlen): so; offen, bis eine Quelle es klärt.
35. **Pauschale für ein Kind mit halbem Kinderabzug:** Teilen sich die Eltern den Kinderabzug, sagen die Quellen nicht, ob jeder Elternteil für das Kind die ganze oder die halbe Pauschale geltend machen kann, weder bei den Krankheitskosten (Zöliakie bzw. Diät) noch bei den behinderungsbedingten Kosten. Tatsächliche Kosten zählen so, wie die Person sie getragen hat. Empfehlung: Bei einer Pauschale für ein solches Kind «Bitte prüfen» ohne Betrag. Entscheid (wie empfohlen): so; offen, bis eine Quelle es klärt.

Die Fragen 36 bis 40 ergaben sich beim Planen der Regeln Zuwendungen und Übriges (Task 2.8).

36. **Minderung des Abzugs für kleine bis mittlere Einkommen:** StG Art. 40 Abs. 6 und 7: «Pro 2000 Franken Mehreinkommen wird der Abzug um 150 Franken vermindert», bei Verheirateten um 300 Franken; die Übersicht 2026 sagt es gleich. Ob schon ein angefangener Schritt zählt, sagt keine Quelle für 2026. Die frühere TaxInfo-Seite «Abzug für bescheidene Einkommen» (Fassung vom 08.02.2024, Beträge 2023; heute entfernt, nur noch im Web-Archiv) rechnete in ihren Beispielen je angefangene 2000 Franken und minderte die Zuschläge für Kinder mit. Empfehlung: Wo der Abzug sinkt, zeigt TaxBear den vollen Abzug als Höchstbetrag und die Berechnungsweise, ohne abziehbaren Betrag; die Lesarten unterscheiden sich um höchstens einen Schritt, und die Steuerverwaltung rechnet den Abzug selbst. Entscheid (wie empfohlen): so; offen, bis eine Quelle für das Steuerjahr es klärt.
37. **Arbeitslose und Alleinerziehende beim Kanton (Unterstützungsabzug):** TaxInfo «Unterstützungsbedürftige erwerbsunfähige Personen» (Ziffer 1): Wer arbeitslos ist, eine Zweit- oder Weiterbildung absolviert oder Betreuungspflichten wahrnimmt, gilt nicht als erwerbsunfähig. Die Wegleitung 2025 (S. 203): Arbeitslose und Personen in Zweit- oder Weiterbildung gelten «nicht zwingend» als erwerbsunfähig; Betreuungspflichten nennt sie nicht. Empfehlung: Arbeitslose «Bitte prüfen» mit Hinweis auf beide Quellen; Alleinerziehende mit Betreuungspflichten nicht erfüllt. Beim Bund bleibt es bei Frage 12. Entscheid (wie empfohlen): so.
38. **Mehrkosten behinderter Nachkommen (Unterstützungsabzug, Kanton):** StG Art. 40 Abs. 5 Satz 2 lässt den Abzug auch für die Mehrkosten behinderter Nachkommen zu. TaxInfo (Ziffer 7.5) sagt nur für dauernd pflegebedürftige Personen und für Personen im Heim oder an einem Pflegeplatz, dass die Grenzen für Einkommen und Vermögen nicht gelten. Empfehlung: «Bitte prüfen», wenn der Abzug nicht schon nach Satz 1 gilt. Entscheid (wie empfohlen): so; offen, bis eine Quelle es klärt.
39. **Behinderungsbedingte Kosten einer unterstützten Person:** TaxInfo «Behinderungsbedingte Kosten» (Ziffer 2.2) und «Unterstützungsbedürftige erwerbsunfähige Personen» (Ziffer 7.4): Die Kosten zählen nur, soweit sie den Unterstützungsabzug übersteigen. Wegleitung 2025 (S. 203): Übersteigen die Leistungen den Unterstützungsabzug, ist der Restbetrag als behinderungsbedingte Kosten abziehbar, sofern die Voraussetzungen dafür erfüllt sind. Sind die Leistungen höher als die behinderungsbedingten Kosten, weichen die Lesarten ab. Empfehlung: Kosten minus Unterstützungsabzug, wenn die Leistungen nicht höher sind als die Kosten oder fehlen; sonst «Bitte prüfen». Entscheid (wie empfohlen): so; offen, bis eine Quelle es klärt.
40. **Zuschlag für kleine Einkommen bei einem unterstützten Kind:** Das StG (Art. 40 Abs. 6 und 7) gibt den Zuschlag für jedes Kind, «für das der Abzug nach Absatz 3 zulässig ist». Ob dazu ein eigenes Kind zählt, für das nur der Kinder-Haushaltsabzug zulässig ist, weil die Person für es den Unterstützungsabzug erhält, sagen die Quellen nicht; die Übersicht 2026 nennt den Zuschlag «pro Kind». Empfehlung: «Bitte prüfen». Entscheid (wie empfohlen): so; offen, bis eine Quelle es klärt.
