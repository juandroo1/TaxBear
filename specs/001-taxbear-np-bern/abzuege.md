# Abzüge: Angaben je Abzug

Spec 001 · Natürliche Personen Kanton Bern · Stand 2026-12-10

Diese Datei hält je Abzug fest, was die Quellen sagen: Ort in der Steuererklärung, Ziffer der Veranlagungsverfügung, Bedingungen, Belege, Bezug und Steuerart, getrennt nach Kanton (Kantons- und Gemeindesteuern) und Bund (direkte Bundessteuer). Sie ist die Arbeitsgrundlage für das Katalogformat (Task 1.5) und für die Parameter und Abzugsangaben (Tasks 1.6 bis 1.8). Entscheid für die eigene Datei: plan.md, Entscheidungsprotokoll vom 2026-12-10.

| Teil | Task | Stand |
|---|---|---|
| Erwerb und Allgemeines | 1.2 | diese Fassung |
| Familie | 1.3 | folgt |
| Selbständige | 1.4 | folgt |

Grundsätze:

- Keine Beträge, Prozentsätze, Grenzwerte oder Fristen. Die Werte erfasst Task 1.6 mit Quelle, Fundstelle und Prüfsumme in den Parameterdateien. Hier stehen nur die vorgesehenen Namen der Parameter; das Format legt Task 1.5 fest.
- Nichts in dieser Datei ist verifiziert. Verifiziert wird im Katalog, je Abzug und Parameter, durch Sandro (plan.md, Abschnitt 3).
- Grundlage ist das Steuerjahr 2026. Was sich 2027 ändert, steht je Abzug unter «2027» und ausführlich in plan.md, Abschnitt 4b.
- Weichen Quellen voneinander ab oder ist etwas unklar, verweist der Abzug unter «Offen», «Entschieden» oder «Fragen» auf eine Frage am Schluss; die Entscheide stehen dort und im Entscheidungsprotokoll.

## Lesehilfe

| Feld | Bedeutung |
|---|---|
| Kennung | Arbeitsname des Abzugs; die IDs legt Task 1.5 fest. |
| Art | «Eingabe»: Die Person macht den Abzug in der Steuererklärung geltend. «Automatisch»: Die Steuerverwaltung gewährt ihn von Amtes wegen (Übersicht 2026, Fussnote 2). Dazu, ob der Betrag pauschal oder effektiv bestimmt wird. |
| Bezug | «Person»: je steuerpflichtige Person, bei Ehepaaren je Ehegatte. «Haushalt»: einmal je Steuererklärung. «Kind»: je Kind (Teil Familie). |
| Steuerart | Einkommen oder Vermögen. |
| Ort | Abschnitt in der Gliederung der Wegleitung 2025 («Kapitel > Unterkapitel», nach ihrem Inhaltsverzeichnis) und Ziffer des Papierformulars nach ihrem «Inhaltsverzeichnis nach Formularen», mit Seite. TaxInfo verweist in derselben Form, z. B. «Ziffer 5.4 der Steuererklärung oder Wegleitung > Abzüge > Krankheits- und Unfallkosten» (TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim», Ziffer 1). Solange die Wegleitung 2026 fehlt, gilt der Vermerk «gemäss Wegleitung 2025» (AK-3.2). Ob die Gliederung den Abschnitten in TaxMe-Online entspricht, prüft Sandro bei der Verifizierung stichprobenweise (Frage 1). |
| Ziffer VV | Ziffer der Veranlagungsverfügung, nur wenn eine Quelle sie nennt (Übersicht 2026, Spalte «Ziffer», Fussnote 1); sonst «–». |
| Parameter | vorgesehene Namen, ohne Werte; «(Kanton)» oder «(Bund)», wenn es den Parameter nur bei einer Steuerhoheit gibt. |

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
| WL 2a | `ch-wegleitung-2a-2026` |
| DBG | `ch-dbg` |
| EFD-VO | `ch-berufskostenverordnung` |
| KS 11, KS 18a, KS 42 | `ch-ks-11`, `ch-ks-18a`, `ch-ks-42` |
| BVV 3 | `ch-bvv3` |
| BVG | `ch-bvg` |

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
| AHV/IV/EO-Beiträge Nichterwerbstätiger | `ahv-nichterwerbstaetige` | Eingabe | Person | Einkommen | – | 2.3 | ja | ja |
| Versicherungsabzug (Grundbetrag) | `versicherungsabzug` | Eingabe, auf Höchstbetrag gekürzt | Haushalt | Einkommen | 4.2 | 4.2 | ja | ja |
| Krankheits- und Unfallkosten | `krankheitskosten` | Eingabe, effektiv oder pauschal | Haushalt | Einkommen | 5.4 | 5.4 | ja | ja |
| Behinderungsbedingte Kosten | `behinderungskosten` | Eingabe, effektiv oder pauschal | Haushalt | Einkommen | – | 5.5 | ja | ja |
| Vergabungen | `vergabungen` | Eingabe | Haushalt | Einkommen | 5.3 | 5.3 | ja | ja |
| Mitgliederbeiträge und Zuwendungen an politische Parteien | `parteibeitraege` | Eingabe | Kanton: Person; Bund: Haushalt | Einkommen | 4.4 | 4.4 | ja | ja |
| Private Schuldzinsen | `schuldzinsen` | Eingabe | Haushalt | Einkommen | – | 4.3 | ja | ja |
| Allgemeiner Abzug | `allgemeiner-abzug` | automatisch | Haushalt | Einkommen | – | – | ja | – |
| Abzug für Verheiratete | `verheiratetenabzug` | automatisch | Haushalt | Einkommen; Kanton auch Vermögen | – | 1.2 (Zivilstand) | ja | ja |
| Zweiverdienerabzug, inkl. Abzug für Mitarbeit | `zweiverdienerabzug` | automatisch | Haushalt | Einkommen | 2.1 | 1.2 (Mitarbeit) | ja | ja |
| Abzug für kleine bis mittlere Einkommen | `kleine-einkommen` | automatisch | Haushalt | Einkommen | – | – | ja | – |

Nicht in diesem Teil: Abzug für Alleinstehende, Kinderabzug, Kinderdrittbetreuung, auswärtige Ausbildung, Unterhaltsbeiträge, Unterstützungsabzug und die Zuschläge zum Versicherungsabzug je Kind oder unterstützte Person (Teil Familie, Task 1.3); periodische Beiträge an die 2. Säule, Säule 3a und Einkauf für Selbständige, Sozialversicherungsbeiträge und Geschäftsaufwand (Teil Selbständige, Task 1.4). Entscheid: Entscheidungsprotokoll vom 2026-12-10.

## A Berufskosten

Gemeinsam für alle Berufskosten:

- Nur bei unselbständiger Erwerbstätigkeit (BKV Art. 1 Abs. 1; EFD-VO, Titel und Art. 1 Abs. 1). Abziehbar sind Aufwendungen, die für die Erzielung der Erwerbseinkünfte erforderlich sind und in einem direkten ursächlichen Zusammenhang dazu stehen, beim Kanton ausdrücklich der Einkünfte des gleichen Steuerjahres (BKV Art. 2 Abs. 1; EFD-VO Art. 1 Abs. 1; WL 2025, S. 175).
- Nicht abziehbar sind Kosten, die die Arbeitgeberin oder Dritte übernommen haben, der durch die berufliche Stellung bedingte Mehraufwand (Standesauslagen) und die Aufwendungen für den Unterhalt der Person und ihrer Familie (BKV Art. 2 Abs. 3 Bst. a, b und d; EFD-VO Art. 1 Abs. 2; WL 2025, S. 175; WL 2a, Ziffer 10).
- Die Berufskosten sind höchstens bis zum Betrag des Nettolohns abziehbar (WL 2025, S. 175).
- Die Abzüge stehen jedem unselbständig erwerbenden Ehegatten zu (EFD-VO Art. 2). Bei Mitarbeit im Beruf, Geschäft oder Gewerbe des anderen Ehegatten nur, wenn ein Arbeitsverhältnis besteht und darüber mit den Sozialversicherungen abgerechnet wird (BKV Art. 4; EFD-VO Art. 2; WL 2a, Ziffer 10).
- Die Teilpauschalen des Kantons sind die Ansätze, die das EFD für die direkte Bundessteuer festsetzt (BKV Art. 6 Abs. 2; EFD-VO Art. 3 und Anhang). Die Parameter werden trotzdem je Steuerhoheit erfasst, mit dieser Verweiskette als Fundstelle.
- Bei Erwerbstätigkeit während eines Teils des Jahres oder in Teilzeit werden die Pauschalen angemessen gekürzt (BKV Art. 6 Abs. 3; beim Bund EFD-VO Art. 7 Abs. 2 für die übrigen Berufskosten und WL 2a, Ziffer 10 für alle Abzüge, auch im Nebenberuf).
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
- Belege: bei effektiven Kosten des privaten Fahrzeugs vollständige Belege (WL 2025, S. 179); Lohnausweis, Feld F (WL 2025, S. 177); beim Geschäftsfahrzeug das Bordbuch (BKV Art. 7a Abs. 2; WL 2025, S. 178).
- Parameter: `fahrkosten.max`, `fahrkosten.pauschale_gelbes_kontrollschild`, `fahrkosten.km_ansatz_motorrad_weiss`, `fahrkosten.km_ansatz_auto`, `fahrkosten.mehraufwand_oev_stunden` (Kanton), `fahrkosten.unterbruch_stunden` (Kanton), `berufskosten.arbeitstage_vollzeit`
- Unterschiede Kanton und Bund: Höchstbetrag (Übersicht 2026, Zeile 6.1; StG Art. 31 Abs. 1 Bst. a; DBG Art. 26 Abs. 1 Bst. a); Gründe für das private Fahrzeug unterschiedlich umschrieben (Bedingung 2); Nachweis höherer Kosten (Bedingung 6).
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
  4. Kein Abzug mangels Mehrkosten, wenn die Arbeitgeberin bei der Bewertung von Naturalbezügen die Ansätze der Steuerbehörden unterschreitet oder sich die Person zu Preisen unter diesen Ansätzen verpflegen kann (BKV Art. 8 Abs. 4; EFD-VO Art. 6 Abs. 3); die Wegleitung 2a nennt dafür einen Höchstpreis der Hauptmahlzeit (Ziffer 10). Kein Abzug, wenn Spesen die Kosten abgelten (WL 2025, S. 180).
  5. Nicht zusätzlich zur Verpflegung beim Wochenaufenthalt (Kanton WL 2025, S. 181: «anstelle der Kosten für auswärtige Verpflegung»; Bund EFD-VO Art. 6 Abs. 6, WL 2a, Ziffer 10).
- Belege: Bei Schicht- oder Nachtarbeit bescheinigt die Arbeitgeberin auf Verlangen die Anzahl Tage und den Arbeitsort (BKV Art. 8 Abs. 6; EFD-VO Art. 6 Abs. 5).
- Parameter: `verpflegung.pauschale_tag`, `verpflegung.pauschale_jahr`, `verpflegung.pauschale_tag_verbilligt`, `verpflegung.pauschale_jahr_verbilligt`, `verpflegung.preisgrenze_mahlzeit` (Bund), `berufskosten.arbeitstage_vollzeit`
- Unterschiede Kanton und Bund: keine in den Bedingungen (BKV und EFD-VO gleichlautend); Abweichung der Wegleitung 2025 siehe Bedingung 2; den Höchstpreis der Mahlzeit nennt nur die Wegleitung 2a (Bedingung 4).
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
- Parameter: `wochenaufenthalt.verpflegung_tag`, `wochenaufenthalt.verpflegung_jahr`, `wochenaufenthalt.verpflegung_tag_gekuerzt`, `wochenaufenthalt.verpflegung_jahr_gekuerzt`, `berufskosten.arbeitstage_vollzeit`; Höchstbetrag der Fahrkosten über `fahrkosten.max`
- Unterschiede Kanton und Bund: Höchstbetrag der Fahrkosten; Bedingung Kochgelegenheit nur in der Wegleitung des Kantons.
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
- Unterschiede Kanton und Bund: keine in den Bedingungen.
- 2027: keine Änderung bekannt (wie Fahrkosten).
- Hinweis: Sitzungsgelder: Ein Betrag je Sitzung gilt als Unkostenersatz (BKV Art. 14). Das betrifft die Einkünfte, nicht einen Abzug; nicht im Umfang.

### Berufsorientierte Aus- und Weiterbildungskosten

- Kennung: `weiterbildung`
- Art: Eingabe, effektive Kosten bis zum Höchstbetrag; kein Pauschalabzug (KS 42, Ziffer 4.2)
- Bezug: Person; beim Bund ausdrücklich je Ehegatte und je eingetragene Partnerin oder eingetragener Partner (KS 42, Ziffern 4.2 und 4.3); beim Kanton offen (Frage 2) · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Berufsorientierte Aus- und Weiterbildungskosten (S. 188); Formular 6, Ziffer 6.6
- Ziffer VV: 6.6 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 1 Bst. n; Bund DBG Art. 33 Abs. 1 Bst. j, KS 42, WL 2a, Ziffer 15
- Bedingungen:
  1. Selbst getragene Kosten einer berufsorientierten Aus- oder Weiterbildung, inkl. Umschulung, für die aktuelle oder eine künftige selbständige oder unselbständige Tätigkeit (WL 2025, S. 188; KS 42, Ziffer 4.4). Die Person muss mit dem erlernten Wissen ihren Lebensunterhalt bestreiten können und wollen (WL 2025, S. 188).
  2. Es liegt ein erster Abschluss auf Sekundarstufe II vor (Matura, Fachmatur, eidgenössisches Berufsattest, eidgenössisches Fähigkeitszeugnis, Fachmittelschulausweis), oder die Person hat das Mindestalter erreicht und es geht nicht um Kosten bis zum ersten Abschluss auf Sekundarstufe II (StG Art. 38 Abs. 1 Bst. n; DBG Art. 33 Abs. 1 Bst. j; WL 2025, S. 188).
  3. Kein Abzug für Kurse im Hobbybereich, z. B. Tanz-, Mal- oder Sportkurse (WL 2025, S. 188).
  4. Abziehbar sind grundsätzlich Kosten mit Rechnungsdatum im Steuerjahr; Teilrechnungen ohne eigenes Datum im Zeitpunkt der Fälligkeit. Leistungen Dritter (Arbeitgeberin, Arbeitslosenversicherung, Stipendien) werden abgezogen (WL 2025, S. 188).
  5. Beim Bund ist kein Zusammenhang mit Erwerbseinkünften nötig; der Abzug ist auch ohne Erwerbseinkommen möglich (KS 42, Ziffer 4.2). Notwendige Nebenkosten, z. B. Fahrten zum Ort der Weiterbildung, nur innerhalb des Höchstbetrags (KS 42, Ziffer 4.3).
- Belege: Rechnungen und Belege über Leistungen Dritter (WL 2025, S. 188).
- Parameter: `weiterbildung.max`, `weiterbildung.mindestalter`
- Unterschiede Kanton und Bund: Höchstbetrag (Übersicht 2026, Zeile 6.6); Bezug je Ehegatte beim Kanton offen.
- Offen: Frage 2 (klärt Task 1.3).
- 2027: Bund neuer Höchstbetrag (kalte Progression); Kanton laut Übersicht 2027 unverändert (plan.md, Abschnitt 4b).

## B Vorsorge

### Säule 3a

- Kennung: `saeule-3a`
- Art: Eingabe; Höchstbetrag mit oder ohne Pensionskasse (Übersicht 2026, Zeile 1.1)
- Bezug: Person; sind beide Ehegatten oder beide eingetragenen Partnerinnen oder Partner erwerbstätig und leisten Beiträge, kann jede Person den Abzug für sich beanspruchen (BVV 3 Art. 7 Abs. 2) · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Beiträge 2. Säule, Säule 3a sowie AHV/IV/EO-Beiträge von Nichterwerbstätigen > Beiträge Säule 3a (gebundene Vorsorge) (S. 192); Formular 1, Ziffer 1.1 («Beiträge an die Säule 3a»)
- Ziffer VV: 1.1 (Übersicht 2026)
- Rechtsgrundlage: StG Art. 38 Abs. 1 Bst. e; DBG Art. 33 Abs. 1 Bst. e; BVV 3 Art. 7 und 8 (gilt für die direkten Steuern von Bund, Kantonen und Gemeinden); KS 18a, Ziffern 5.1 bis 5.5 und 5.7; WL 2a, Ziffer 13
- Bedingungen:
  1. Erwerbseinkommen oder Erwerbsersatzeinkommen im Steuerjahr (WL 2025, S. 192; BVV 3 Art. 7 Abs. 1: «Arbeitnehmer und Selbständigerwerbende»). Beim Bund zudem AHV/IV-pflichtig; bei vorübergehendem Unterbruch der Erwerbstätigkeit (z. B. Militärdienst, Arbeitslosigkeit, Krankheit) bleibt der Abzug möglich; kein Abzug, wenn die Erwerbstätigkeit einen Verlust ergibt (WL 2a, Ziffer 13).
  2. Mit Pensionskasse (Mitglied einer Vorsorgeeinrichtung nach Art. 80 BVG): bis zum kleinen Höchstbetrag. Ohne Pensionskasse: bis zu einem Prozentsatz des Erwerbseinkommens, höchstens bis zum grossen Höchstbetrag (BVV 3 Art. 7 Abs. 1 Bst. a und b; KS 18a, Ziffern 5.4 und 5.5). Das massgebliche Erwerbseinkommen beschreibt WL 2025, S. 192.
  3. Abziehbar sind nur Beiträge, die im Steuerjahr tatsächlich einbezahlt wurden (WL 2a, Ziffer 13), und zwar zu einem Zeitpunkt, in dem die Person noch erwerbstätig ist (KS 18a, Ziffer 5.7 Bst. e).
  4. Beiträge längstens bis zu einer Frist nach Erreichen des Referenzalters (BVV 3 Art. 7 Abs. 3). Nach dem Referenzalter nur bei weiterer Erwerbstätigkeit; der Höchstbetrag hängt dann davon ab, ob die Person noch aktiv bei einer Vorsorgeeinrichtung versichert ist (kleiner Höchstbetrag) oder nur noch passiv als Rentenbezügerin oder Rentenbezüger (Prozentsatz des Erwerbseinkommens bis zum grossen Höchstbetrag) (KS 18a, Ziffer 5.7 Bst. f). Die Wegleitung 2025 nennt dafür Altersjahre für Frauen und Männer (S. 192); massgebend ist die Verordnung.
  5. Im Jahr, in dem die Erwerbstätigkeit endet, ist der volle Beitrag möglich (BVV 3 Art. 7 Abs. 4; KS 18a, Ziffer 5.7 Bst. e).
  6. Bei Mitarbeit im Beruf oder Betrieb des Ehegatten ist eine Säule 3a für den mithelfenden Ehegatten nur zulässig, wenn ein Arbeitsverhältnis über die eheliche Beistandspflicht hinaus nachgewiesen wird und auf seinem Einkommen AHV/IV-Beiträge auf seinen Namen abgerechnet werden (KS 18a, Ziffer 5.7 Bst. a). Wer eine IV-Rente bezieht und daneben ein AHV-pflichtiges Erwerbseinkommen erzielt, kann eine Säule 3a bilden (KS 18a, Ziffer 5.7 Bst. c).
- Belege: Bescheinigung der Bank oder Versicherung; ohne sie kein Abzug (WL 2025, S. 192; BVV 3 Art. 8 Abs. 1).
- Parameter: `saeule3a.max_mit_pk`, `saeule3a.max_ohne_pk`, `saeule3a.prozent_ohne_pk`, `saeule3a.jahre_nach_referenzalter`
- Unterschiede Kanton und Bund: keine; BVV 3 gilt für beide.
- 2027: neue Höchstbeträge (plan.md, Abschnitt 4b).
- Selbständige: Erwerbseinkommen aus selbständiger Tätigkeit, Erfolgskorrektur und Wechsel zwischen unselbständiger und selbständiger Tätigkeit (KS 18a, Ziffer 5.7 Bst. b und g), Task 1.4. Quellenbesteuerte Personen machen Beiträge über die nachträgliche ordentliche Veranlagung geltend (KS 18a, Ziffer 5.7 Bst. d).

### Säule 3a: Einkauf (Nachzahlung)

- Kennung: `saeule-3a-einkauf`
- Art: Eingabe
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund (BVV 3 Art. 7a gilt für die direkten Steuern von Bund, Kantonen und Gemeinden)
- Ort: offen. Die Wegleitung 2025 nennt den Einkauf nicht, weil er erstmals im Steuerjahr 2026 möglich ist; der Ort folgt mit der Wegleitung 2026 (Frage 4).
- Ziffer VV: – (Die Übersicht 2026 nennt den Einkauf nicht.)
- Rechtsgrundlage: BVV 3 Art. 7a, 7b und 8 Abs. 2, Übergangsbestimmung zur Änderung vom 6. November 2024; KS 18a, Ziffer 5.6; WL 2a, Ziffer 13; StG Art. 38 Abs. 1 Bst. e; DBG Art. 33 Abs. 1 Bst. e
- Bedingungen (BVV 3 Art. 7a; KS 18a, Ziffer 5.6):
  1. Im Einkaufsjahr ist die Person zu Beiträgen an die Säule 3a berechtigt und zahlt den für sie zulässigen ordentlichen Beitrag vollständig ein (BVV 3 Art. 7a Abs. 1 Bst. c).
  2. In den Jahren der Rückblickfrist vor dem Einkauf hat sie nicht alle zulässigen Beiträge einbezahlt (BVV 3 Art. 7a Abs. 1 Bst. a). Ausgleichen lassen sich nur Lücken ab dem Jahr, in dem die Änderung vom 6. November 2024 in Kraft trat (Übergangsbestimmung; KS 18a, Ziffer 5.6). Im Steuerjahr 2026 kommt deshalb nur ein Lückenjahr in Frage.
  3. In den Jahren mit Lücke war die Person zu Beiträgen berechtigt und hatte ein AHV-pflichtiges Einkommen (BVV 3 Art. 7a Abs. 1 Bst. b und Art. 7b Abs. 2 Bst. b).
  4. Je Einkaufsjahr höchstens bis zum kleinen Höchstbetrag, auch ohne Pensionskasse, und nicht mehr als die Summe der Lücken (BVV 3 Art. 7a Abs. 2; KS 18a, Ziffer 5.6).
  5. Jede Jahreslücke nur mit einem Einkauf; ein Einkauf kann mehrere Lücken ausgleichen (BVV 3 Art. 7a Abs. 3). Der Einkauf muss nicht in dieselbe Police oder Vereinbarung gehen wie die ordentlichen Beiträge (KS 18a, Ziffer 5.6).
  6. Kein Einkauf nach Bezug der Altersleistung; jeder Bezug ab einer Frist vor dem Referenzalter gilt als Altersleistung (BVV 3 Art. 7a Abs. 4 und Art. 3 Abs. 1; KS 18a, Ziffer 5.6). Nach dem Referenzalter nur mit Erwerbstätigkeit und längstens bis zur Frist nach Art. 7 Abs. 3 (BVV 3 Art. 7a Abs. 5; KS 18a, Ziffern 5.6 und 5.7 Bst. f).
  7. Schriftlicher Antrag an die Einrichtung der Säule 3a mit den Angaben und Bestätigungen nach BVV 3 Art. 7b Abs. 1 und 2; sind die Voraussetzungen erfüllt, genehmigt die Einrichtung die Annahme (BVV 3 Art. 7b Abs. 3).
- Belege: Bescheinigung der Einrichtung mit den Angaben nach BVV 3 Art. 7b Abs. 1 Bst. a bis c (Höhe des Einkaufs, Lückenjahre und ausgeglichene Beträge, in diesen Jahren bereits geleistete Beiträge) und dem Datum des Einkaufs (BVV 3 Art. 8 Abs. 2). Was die Steuerverwaltung verlangt, zeigt erst die Wegleitung 2026.
- Parameter: `saeule3a_einkauf.max_je_jahr` (Verweis auf `saeule3a.max_mit_pk`), `saeule3a_einkauf.rueckblick_jahre`, `saeule3a_einkauf.erstes_luecken_jahr`, `saeule3a.vorbezug_jahre_vor_referenzalter`
- Unterschiede Kanton und Bund: keine.
- Entschieden: Frage 4 (Ort leer bis zur Wegleitung 2026).
- 2027: zwei Lückenjahre möglich; Höchstbetrag 2027 (plan.md, Abschnitt 4b).

### Einkauf in die Pensionskasse

- Kennung: `pk-einkauf`
- Art: Eingabe
- Bezug: Person · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Beiträge 2. Säule, Säule 3a sowie AHV/IV/EO-Beiträge von Nichterwerbstätigen > Einkauf 2. Säule (Pensionskasse) (S. 190); Formular 1, Ziffer 1.1 («Beiträge an die 2. Säule, die nicht im Lohnausweis ausgewiesen sind», S. 190 ff.)
- Ziffer VV: – (keine Quelle nennt eine Ziffer)
- Rechtsgrundlage: StG Art. 38 Abs. 1 Bst. d; DBG Art. 33 Abs. 1 Bst. d; BVG Art. 79b; TaxInfo «Berufliche Vorsorge», Ziffern 1.2 und 2.4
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
- 2027: BVG Art. 79b unverändert (Wortvergleich der Fassungen ab 1. Januar 2025 und ab 1. Januar 2027); die Fassung 2027 ändert nur Grenzbeträge. Die Fassung 2027 übernimmt Task 1.10 ins Register 2027.
- Selbständige: Einkauf als Geschäftsaufwand und Erfolgskorrektur, Task 1.4.

### AHV/IV/EO-Beiträge Nichterwerbstätiger

- Kennung: `ahv-nichterwerbstaetige`
- Art: Eingabe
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

### Versicherungsabzug (Grundbetrag)

- Kennung: `versicherungsabzug`
- Art: Eingabe der Prämien; die Summe aus Prämien und Sparzinsen wird automatisch auf den zulässigen Abzug gekürzt (WL 2025, S. 194)
- Bezug: Haushalt (Beträge für Verheiratete und für übrige Personen) · Steuerart: Einkommen · Kanton und Bund
- Ort (gemäss Wegleitung 2025): Abzüge > Prämien für Krankenkasse, Invaliden- und Unfallversicherung, Säule 3b sowie erhaltene Zinsen aus Sparkapitalien (S. 194–197); Formular 4, Ziffer 4.2 (S. 171 und 194 ff.)
- Ziffer VV: 4.2 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 1 Bst. g; Bund DBG Art. 33 Abs. 1 Bst. g und Abs. 1bis Bst. a, WL 2a, Ziffer 14
- Bedingungen:
  1. Prämien für Krankenkasse, private Unfall- und Invalidenversicherung, abzüglich erhaltener Prämienverbilligungen (WL 2025, S. 195). Prämien der Säule 3b werden unter «Übriges Vermögen / Kapital- und Rentenversicherungen (Säule 3b)» erfasst (WL 2025, S. 196). Zinsen aus Sparkapitalien werden automatisch aus den Angaben zu Bankkonten, Obligationen und Kassenscheinen sowie privaten Darlehen übernommen (WL 2025, S. 197).
  2. Höchstbetrag je nach Zivilstand: Verheiratete oder übrige Personen (StG Art. 38 Abs. 1 Bst. g Ziff. 1 und 2; DBG Art. 33 Abs. 1 Bst. g). Beim Bund gelten Verwitwete, Geschiedene, Getrennte und Ledige als übrige Personen; massgebend sind die Verhältnisse am Ende des Steuerjahres (WL 2a, Ziffer 14).
  3. Höherer Höchstbetrag für Steuerpflichtige, die keine Beiträge an die 2. Säule oder die Säule 3a abziehen (StG Art. 38 Abs. 1 Bst. g Ziff. 3; DBG Art. 33 Abs. 1bis Bst. a; WL 2a, Ziffer 14; Übersicht 2026, Zeile 4.2 «mit / ohne Pensionskasse oder Säule 3a»).
- Belege: Die Quellen nennen keine besonderen Belege; der berücksichtigte Betrag steht in der Veranlagungsverfügung (WL 2025, S. 194).
- Parameter: `versicherungsabzug.verheiratet_mit_vorsorge`, `versicherungsabzug.verheiratet_ohne_vorsorge`, `versicherungsabzug.uebrige_mit_vorsorge`, `versicherungsabzug.uebrige_ohne_vorsorge`
- Unterschiede Kanton und Bund: Beträge; Zuschläge je Kind oder unterstützte Person (Teil Familie, Task 1.3).
- Offen: Bei Ehepaaren, in denen nur eine Person vorsorgt, ist der Höchstbetrag unklar (Frage 5; klärt Task 1.3).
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
- Parameter: `krankheitskosten.selbstbehalt_prozent`, `krankheitskosten.pauschale_zoeliakie` (Kanton), `krankheitskosten.pauschale_diaet` (Bund)
- Unterschiede Kanton und Bund: Pauschale (Kanton nur Zöliakie, Bund andauernde, lebensnotwendige Diäten ausser Diabetes); Umschreibung der Pflegekosten im Heim (Bedingung 5).
- Hinweis: Eine Diät allein ist keine Behinderung (TaxInfo «Behinderungsbedingte Kosten», Ziffer 2.1).
- 2027: Beim Bund gilt KS 11a statt KS 11 (KS 11a, Ziffer 7). Kanton offen: TaxInfo «Krankheits- und Unfallkosten» verweist ab Steuerjahr 2027 auf KS 11a; ob die Wegleitung folgt, klärt Task 1.10. Änderungen gegenüber KS 11 (Wortvergleich der beiden Fassungen):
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
  7. Unterhaltene Personen: Kosten nur, soweit sie den Unterstützungsabzug übersteigen, und nur effektiv (TaxInfo, Ziffer 2.2; KS 11, Ziffer 5.2.2). Die Pauschalen gelten laut TaxInfo nur für minderjährige Kinder (Ziffer 2.2), laut KS 11 auch für Kinder in Ausbildung (Ziffer 5.2.1). Kinder und geschiedene oder getrennt lebende Ehegatten, für die Unterhaltsbeiträge abgezogen werden, gelten nicht als unterhaltene Personen (TaxInfo, Ziffer 2.2).
  8. Kein Selbstbehalt (KS 11, Ziffer 5.3; TaxInfo, Ziffer 1).
- Belege: Kosten einzeln je Rechnung oder als Liste; bei der ersten Geltendmachung von Heimkosten eine Kopie des Tarifausweises (WL 2025, S. 205 und 206). Ärztliche Bescheinigungen, Rechnungen und Versicherungsbelege aufbewahren und nur auf Verlangen einreichen (TaxInfo, Ziffer 3.4); Nachweis nach KS 11, Ziffer 6.
- Parameter: `behinderung.pflegeminuten_tag`, `behinderung.pflegestufe_ab`, `behinderung.hoerverlust_db`, `behinderung.sehrest_prozent`, `behinderung.heim_lebenshaltung_alleinstehend`, `behinderung.heim_lebenshaltung_ehepaar`, `behinderung.pauschale_he_leicht`, `behinderung.pauschale_he_mittel`, `behinderung.pauschale_he_schwer`, `behinderung.pauschale_dialyse`, `behinderung.pauschale_gehoerlos`, `behinderung.gehoerlos_db`, `behinderung.pauschale_blind`, `behinderung.blind_sehrest_prozent` (beide: beim Bund «Bitte prüfen», Frage 11)
- Unterschiede Kanton und Bund: 2026 laut Wegleitung und KS 11 keine in den Kategorien; offen ist, ob die Pauschale für Blinde auch beim Bund gilt; TaxBear zeigt sie dort mit «Bitte prüfen» (Frage 11).
- Fragen:
  - Grenze beim Heim: Nach der Pflegestufe stimmen Wegleitung und TaxInfo überein. Bei der Pflegezeit nennen Wegleitung, KS 11 und TaxInfo «Behinderungsbedingte Kosten» «mindestens» eine Anzahl Minuten, TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim» zählt im System BESA «bis» zu derselben Anzahl als ohne Behinderung (Frage 6; entschieden: nach der Pflegestufe fragen, sonst «Bitte prüfen»).
  - Pauschale für Lebenshaltungskosten im Heim: Die Wegleitung unterscheidet Alleinstehende und Ehepaare (S. 206), TaxInfo unterscheidet, ob eine oder beide Personen eines Ehepaars als behindert gelten (Frage 7; entschieden: TaxInfo folgen).
  - Pauschalen für Kinder in Ausbildung: Bedingung 7 (Frage 10; klärt Task 1.3).
  - Pauschale für Blinde beim Bund: Bedingung 6 (Frage 11; entschieden: beim Kanton zeigen, beim Bund «Bitte prüfen»).
- 2027: Beim Bund gilt KS 11a statt KS 11 (Ziffer 7); Kanton offen (Task 1.10). Änderungen gegenüber KS 11 (Wortvergleich der beiden Fassungen):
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
  4. Zinsen im Zusammenhang mit selbständiger Erwerbstätigkeit gehören in die Geschäftsbuchhaltung (WL 2025, S. 172; Teil Selbständige).
- Belege: Schulden und Zinsen per 31. Dezember im Schuldenverzeichnis angeben (WL 2025, S. 172–174); weitere Belege nennen die bernischen Quellen nicht.
- Parameter: `schuldzinsen.zuschlag` (fester Betrag über den Vermögenserträgen)
- Unterschiede Kanton und Bund: Betrag des Zuschlags je Quelle; Anrechnung teilbesteuerter Beteiligungserträge beim Bund (Bedingung 2).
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
- 2027: Kanton neu auch ein Abzug vom Vermögen «für jede selbstständig veranlagte natürliche Person» (StG Art. 64 Abs. 1 Bst. c in der Fassung 2027); TaxBear zeigt ihn wie «Abzüge 2027 auf einen Blick» beim allgemeinen Abzug (Entscheidungsprotokoll vom 2026-12-10; plan.md, Abschnitt 4b; Task 2.12).

### Abzug für Verheiratete

- Kennung: `verheiratetenabzug`
- Art: automatisch
- Bezug: Haushalt (Ehepaar; Personen in eingetragener Partnerschaft wie Verheiratete: WL 2025, S. 12; DBG Art. 9 Abs. 1bis) · Steuerart: Kanton Einkommen und Vermögen, Bund Einkommen
- Ort: Eheleute (WL 2025, S. 11 und 12); Formular 1, Ziffer 1.2 («Zivilstand», S. 9 und 12)
- Ziffer VV: – (Übersicht 2026: ohne Ziffer, Fussnote 2)
- Rechtsgrundlage: Kanton Einkommen StG Art. 40 Abs. 1 Satz 2 (Abzug für jeden Ehegatten), Vermögen StG Art. 64 Abs. 1 Bst. a; Bund DBG Art. 35 Abs. 1 Bst. c und Abs. 2, WL 2a, Ziffer 23
- Bedingungen: rechtlich und tatsächlich ungetrennte Ehe (StG Art. 40 Abs. 1, Art. 64 Abs. 1 Bst. a; DBG Art. 35 Abs. 1 Bst. c); gemeinsame Steuererklärung für das ganze Jahr, auch bei Heirat im Lauf des Jahres (WL 2025, S. 11); beim Bund massgebend die Verhältnisse am Ende der Steuerperiode (DBG Art. 35 Abs. 2).
- Belege: keine.
- Parameter: `verheiratetenabzug.einkommen`, `verheiratetenabzug.vermoegen` (Kanton)
- Hinweis: Beim Kanton entspricht der Abzug für Verheiratete beim Einkommen dem allgemeinen Abzug für den zweiten Ehegatten (StG Art. 40 Abs. 1 Satz 2). Die Übersicht 2026 zeigt ihn als eigene Zeile mit demselben Betrag; TaxBear folgt der Übersicht (zwei Zeilen) und darf den Betrag nicht doppelt zählen.
- 2027: keine Änderung in DBG und StG; Beträge aus den Quellen 2027 bestätigen (Task 1.11).

### Zweiverdienerabzug, inkl. Abzug für Mitarbeit

- Kennung: `zweiverdienerabzug`
- Art: automatisch (WL 2025, S. 13; Übersicht 2026, Fussnote 2)
- Bezug: Haushalt (Ehepaar) · Steuerart: Einkommen · Kanton und Bund
- Ort: Eheleute > «Abzug für Mitarbeit Ehepartner/-in» und «Zweiverdienerabzug» (WL 2025, S. 13); Formular 1, Ziffer 1.2 («Mitarbeit des Ehegatten im Geschäfts- oder Landwirtschaftsbetrieb des Anderen», S. 13)
- Ziffer VV: 2.1 (Übersicht 2026)
- Rechtsgrundlage: Kanton StG Art. 38 Abs. 2 Bst. a und b; Bund DBG Art. 33 Abs. 2, WL 2a, Ziffer 16
- Bedingungen:
  1. Rechtlich und tatsächlich ungetrennte Ehe, gemeinsame Veranlagung (StG Art. 38 Abs. 2; DBG Art. 33 Abs. 2; WL 2025, S. 13).
  2. Beide Ehegatten erzielen unabhängig voneinander ein Erwerbseinkommen (StG Art. 38 Abs. 2 Bst. a; DBG Art. 33 Abs. 2; WL 2025, S. 13). Beim Bund sind Erwerbsausfallentschädigungen gleichgestellt, Renten nicht; kein Abzug, wenn die Erwerbstätigkeit einen Verlust ergibt (WL 2a, Ziffer 16).
  3. Mitarbeit: Kanton, wenn ein Ehegatte regelmässig und in beträchtlichem Mass im Beruf oder Betrieb des anderen mitarbeitet (StG Art. 38 Abs. 2 Bst. b); die Wegleitung beschreibt den «Abzug für Mitarbeit» für die Mitarbeit im Geschäfts- oder Landwirtschaftsbetrieb ohne Lohn (WL 2025, S. 13). Bund bei erheblicher Mitarbeit im Beruf, Geschäft oder Gewerbe des anderen oder bei gemeinsamer selbständiger Erwerbstätigkeit: Jedem Ehegatten wird die Hälfte des gemeinsamen Erwerbseinkommens zugewiesen (DBG Art. 33 Abs. 2), sofern die Mitarbeit vertraglich vorgesehen oder durch die Natur der Tätigkeit erforderlich ist (WL 2a, Ziffer 16).
  4. Bemessung: Kanton ein Prozentsatz des Erwerbseinkommens beider Ehegatten bis zu einem Höchstbetrag; bei Bst. a nach Abzug der Gewinnungskosten und der Abzüge nach Art. 38 Abs. 1 Bst. d bis f nicht mehr als das kleinere Erwerbseinkommen (StG Art. 38 Abs. 2). Bund ein Prozentsatz des niedrigeren Erwerbseinkommens mit Mindest- und Höchstbetrag; als Erwerbseinkommen gelten die steuerbaren Einkünfte aus Erwerbstätigkeit abzüglich der Aufwendungen nach DBG Art. 26 bis 31 und der Abzüge nach Abs. 1 Bst. d bis f (DBG Art. 33 Abs. 2). Ist das niedrigere Erwerbseinkommen kleiner als der Mindestbetrag, wird nur dieses abgezogen (WL 2a, Ziffer 16).
- Belege: keine.
- Parameter: `zweiverdienerabzug.prozent`, `zweiverdienerabzug.max`, `zweiverdienerabzug.min` (Bund)
- Unterschiede Kanton und Bund: Bemessung (Kanton: Erwerbseinkommen beider; Bund: niedrigeres Erwerbseinkommen) und Beträge; Umschreibung der Mitarbeit (Bedingung 3).
- 2027: keine Änderung in DBG und StG; Beträge aus den Quellen 2027 bestätigen (Task 1.11).
- Selbständige: Mitarbeit im Betrieb und gemeinsame selbständige Erwerbstätigkeit, Task 1.4.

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
  3. Zuschlag je Kind, für das der Kinderabzug zulässig ist (StG Art. 40 Abs. 6 und 7; Übersicht 2026). Teilen sich Eltern den Kinderabzug hälftig, machen sie auch diesen Abzug je hälftig geltend (StG Art. 40 Abs. 8; Teil Familie).
- Belege: keine.
- Parameter: `kleine_einkommen.betrag_alleinstehend`, `kleine_einkommen.betrag_verheiratet`, `kleine_einkommen.zuschlag_kind`, `kleine_einkommen.grenze_alleinstehend`, `kleine_einkommen.grenze_verheiratet`, `kleine_einkommen.vermoegen_prozent`, `kleine_einkommen.reduktion_schritt`, `kleine_einkommen.reduktion_alleinstehend`, `kleine_einkommen.reduktion_verheiratet`
- Hinweis: TaxBear kennt das steuerbare Einkommen nicht genau. Ob TaxBear den Betrag schätzt oder nur «automatisch, abhängig vom Einkommen» zeigt, entscheidet Task 2.8 (spec.md, AK-2.3).
- 2027: neue Beträge (Steuergesetzrevision 2027; plan.md, Abschnitt 4b).

## H Nichterwerbstätige und Rentnerinnen und Rentner

Ergebnis: StG und DBG kennen für Nichterwerbstätige und Rentnerinnen und Rentner keinen eigenen Abzug ausser den AHV/IV/EO-Beiträgen Nichterwerbstätiger (`ahv-nichterwerbstaetige`). Die übrigen Abzüge gelten, wenn ihre Bedingungen erfüllt sind. Für diese Gruppen wichtig:

- Wer AHV/IV/EO-Beiträge als nichterwerbstätige Person bezahlt, kann sie abziehen (`ahv-nichterwerbstaetige`; WL 2025, S. 193).
- Säule 3a nur mit Erwerbs- oder Erwerbsersatzeinkommen und längstens bis zur Frist nach dem Referenzalter; nach dem Referenzalter hängt der Höchstbetrag davon ab, ob die Person noch aktiv bei einer Vorsorgeeinrichtung versichert ist (BVV 3 Art. 7 Abs. 1 und 3; KS 18a, Ziffer 5.7 Bst. f). Einkauf in die Säule 3a nicht mehr nach Bezug der Altersleistung (BVV 3 Art. 7a Abs. 4).
- Einkauf in die Pensionskasse: Für Personen, die eine Leistung der beruflichen Vorsorge beziehen oder bezogen haben, regelt der Bundesrat den Einkauf (BVG Art. 79b Abs. 2 Bst. b). Nach einer (Früh-)Pensionierung in einer anderen Pensionskasse vermindert sich der mögliche Einkauf; bei Weiterführung der Vorsorge über das Referenzalter hinaus bemisst er sich nach dem reglementarischen Referenzalter (TaxInfo «Berufliche Vorsorge», Ziffer 1.2; BVG Art. 33b).
- Krankheits- und Pflegekosten, Heimkosten und behinderungsbedingte Kosten (Abschnitt D).
- Berufskosten setzen Erwerbseinkünfte voraus (BKV Art. 2 Abs. 1; EFD-VO Art. 1 Abs. 1) und fallen ohne Erwerbstätigkeit weg. Den Abzug für Weiterbildung gibt es beim Bund auch ohne Erwerbseinkommen (KS 42, Ziffer 4.2).
- Der besondere Abzug nach StG Art. 41 setzt das steuerbare Einkommen auf Antrag der Gemeinde auf null, wenn die Voraussetzungen für einen Steuererlass schon bei der Veranlagung feststehen. Die Person macht ihn nicht selbst geltend; nicht im Umfang.

Gesichtete Quellen: WL 2025 (S. 32 und 189–207), StG Art. 38 bis 41, DBG Art. 33 bis 35, BVV 3, BVG Art. 33b und 79b, KS 18a, KS 42, TaxInfo «Berufliche Vorsorge». Weitere Quellen braucht es für diesen Teil nicht.

## Fragen an Sandro

Entschieden am 2026-12-10: alle wie empfohlen (Entscheidungsprotokoll). Offen bleiben die Fragen 2, 5 und 10 (Task 1.3) und der Ort bei Frage 4 (bis zur Wegleitung 2026).

1. **Ort in der Steuererklärung:** Die Quellen nennen die Gliederung der Wegleitung, aber nirgends, dass sie den Abschnitten in TaxMe-Online entspricht. Die Datei nennt deshalb «Abschnitt gemäss Wegleitung» (Entscheidungsprotokoll vom 2026-12-10, Vorschlag Claude). Bestätigst du die Bezeichnung? Entscheid (wie empfohlen): ja, und bei der Verifizierung einige Abschnitte stichprobenweise in TaxMe-Online vergleichen. Zusätzlich wünscht Sandro je Abzug den Ort in TaxMe-Online; öffentliche Quellen nennen ihn nicht, deshalb trägt Task 7.6 die Orte am Schluss zusammen (spec.md, Offene Fragen).
2. **Aus- und Weiterbildung beim Kanton:** Gilt der Höchstbetrag je Ehegatte wie beim Bund (KS 42, Ziffern 4.2 und 4.3)? Die Wegleitung 2025 sagt es nicht. Entscheid (wie empfohlen): in Task 1.3 die TaxInfo-Seite «Berufsorientierte Aus- und Weiterbildung», auf die die Wegleitung verweist (S. 188), als Quelle aufnehmen und dort nachsehen.
3. **Wochenaufenthalt, Verpflegung beim Kanton:** Die Wegleitung 2025 knüpft die Pauschale an das Fehlen einer Kochgelegenheit (S. 181), BKV und EFD-VO nicht. Entscheid (wie empfohlen): nach der Kochgelegenheit fragen, bei «ja» «Bitte prüfen» mit Hinweis zeigen und mit der Wegleitung 2026 abgleichen.
4. **Säule 3a, Einkauf:** Den Ort in der Steuererklärung 2026 nennt erst die Wegleitung 2026; die Wegleitung 2025 kennt den Einkauf nicht, der Vermerk «gemäss Wegleitung 2025» passt also nicht. Entscheid (wie empfohlen): Ort leer lassen und den Abzug zeigen, sobald die übrigen Angaben verifiziert sind; mit der Wegleitung 2026 ergänzen.
5. **Versicherungsabzug bei Ehepaaren:** Gilt der höhere Höchstbetrag «ohne Pensionskasse oder Säule 3a», wenn nur ein Ehegatte vorsorgt? StG Art. 38 Abs. 1 Bst. g Ziff. 3, DBG Art. 33 Abs. 1bis Bst. a und WL 2a, Ziffer 14 sprechen von «Steuerpflichtigen». Entscheid (wie empfohlen): in Task 1.3 die TaxInfo-Seite «Versicherungsabzug», auf die die Wegleitung verweist (S. 194), als Quelle aufnehmen und dort nachsehen.
6. **Heim, Grenze der Pflegezeit:** Nach der Pflegestufe stimmen die Quellen überein. Bei den Minuten widersprechen sie sich genau an der Grenze: Wegleitung, KS 11 und TaxInfo «Behinderungsbedingte Kosten» sagen «mindestens», TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim» zählt im System BESA «bis» zu derselben Anzahl als ohne Behinderung. Ab 2027 legt KS 11a die Grenze beim Bund so fest wie diese TaxInfo-Seite: «bis» zur Anzahl Minuten ohne, «mehr als» mit Behinderung (Ziffern 3.2.7 und 4.1). Entscheid (wie empfohlen): nach der Pflegestufe fragen, wie die Wegleitung sie nennt (S. 206), und bei anderen Einstufungssystemen oder unklarer Einstufung «Bitte prüfen» zeigen.
7. **Heim, Pauschale für Lebenshaltungskosten bei Ehepaaren:** Die Wegleitung nennt einen Betrag für Alleinstehende und einen für Ehepaare (S. 206). TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim» gibt den tieferen Betrag auch Ehepaaren, bei denen nur eine Person als behindert gilt, und den höheren nur, wenn beide als behindert gelten (Ziffer 3). Entscheid (wie empfohlen): TaxInfo folgen, weil genauer, und mit der Wegleitung 2026 abgleichen.
8. **Fahrkosten, höhere Kosten des privaten Fahrzeugs beim Bund:** Beim Kanton erlaubt das StG den Nachweis höherer Kosten (Art. 31 Abs. 2), und die Wegleitung bestätigt das (S. 179). Beim Bund sieht DBG Art. 26 Abs. 2 den Nachweis höherer Kosten nur für die übrigen Berufskosten vor, und die EFD-VO legt einen Ansatz pro Kilometer fest (Art. 5 Abs. 2 Bst. b; Anhang Ziffer 2). Die Wegleitung 2a nennt einen Abzug «bis zu» diesem Ansatz, verlangt aber allgemein den Nachweis der tatsächlichen Auslagen, wenn Abzüge die Ansätze übersteigen (Ziffer 10). Entscheid (wie empfohlen): beim Bund nur den Kilometeransatz zeigen und bei höheren Kosten «Bitte prüfen».
9. **Belege, die die bernischen Quellen nicht nennen** (Wochenaufenthalt, Einkauf in die Pensionskasse, AHV/IV/EO-Beiträge Nichterwerbstätiger, Parteibeiträge): Entscheid (wie empfohlen): nur anzeigen, was eine Quelle nennt, und das Feld sonst leer lassen, statt eigene Empfehlungen zu formulieren.
10. **Behinderungsbedingte Kosten volljähriger Kinder in Ausbildung:** KS 11 erlaubt die Pauschalen auch für Kinder in Ausbildung (Ziffer 5.2.1), TaxInfo nur für minderjährige Kinder (Ziffer 2.2). Ab 2027 erwähnt KS 11a, Ziffer 5.2.1, den Pauschalabzug nicht mehr. Entscheid (wie empfohlen): mit dem Teil Familie (Task 1.3) klären; bis dahin für volljährige Kinder nur effektive Kosten zeigen, mit Hinweis auf die abweichende Praxis.
11. **Pauschale für Blinde beim Bund:** Wegleitung 2025 (S. 207) und TaxInfo «Behinderungsbedingte Kosten» (Ziffer 3.4) nennen für die bernische Steuererklärung eine Pauschale für Blinde, ohne Kanton und Bund zu unterscheiden; KS 11, Ziffer 4.4, nennt nur die Pauschalen bei Hilflosenentschädigung, für Gehörlose und bei Dialyse. Entscheid (wie empfohlen): die Pauschale beim Kanton zeigen und beim Bund «Bitte prüfen» mit Hinweis auf KS 11, bis die Wegleitung 2026 oder eine Auskunft der Steuerverwaltung es klärt.
