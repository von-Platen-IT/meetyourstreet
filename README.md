# MeetYourStreet (mys) — Pflichtenheft

**Fassung:** 0.38 · **Stand:** 02.01.2027 · **Verfasser:** Hermes Agent für Bernd von Platen

**Neu: Nachbarschaftsradius und Bestandsnachzug (MYS-13-08, E-MYS-196/197)** – der Umgebungsradius ist eine Systemeinstellung `MeetYourStreet:Nachbarschaft:RadiusM` (Vorgabe 8000 m, Bereich 1000–50000 m), `GET /api/mys/v1/meta` nennt ihn additiv als `nachbarschaft.radiusM`, und `GET /orte/{id}/nachbarn` schneidet danach ab. Der Bestandsnachzug in den RWI läuft als Werkzeug `tools/Mys.Nachzug` (idempotent, `--probelauf`, `--grenze`, `--art`), nicht im Dienststart.

**Neu: Kontaktliste und Sperre im RWI (MYS-13-07, E-MYS-195)** – angenommene Kontaktanfragen erscheinen als Kontakte; ein Klick öffnet die Unterhaltung, eine Sperre zeigt „Schreiben nicht möglich". Als RWI-Verhältnisse gehen `kontakt`, `blockiert`, `chat_teilnehmer` und `chat_zu` hinaus; `chat_nachricht` bleibt ungenutzt.

**Neu: Gruppen (MYS-13-06, E-MYS-185)** – Nachbarn legen an ihrem Ort Gruppen an (öffentlich kommentierbar, öffentlich lesbar oder privat), treten bei und verlassen sie; der Gruppentreffpunkt zeigt die Beiträge der Gruppe, die nicht auf dem Ortstreffpunkt erscheinen. Mitgliedschaft geht als geschlossenes RWI-Verhältnis `mitglied_von` hinaus.

**Neu: Veröffentlichungsreihenfolge (E29), RWI-Ausfall, Gruppenleitung, Verfasserzuordnung (E30)** – §§ 3.5, 5.3–5.5, M01, M33, E25, E29, E30. Für Zoo Code: [Arbeitsvertrag](AGENTS.md) → [Auftrag je Durchgang](VORAB-PLAN.md) → [Prüfplan](plans/06-echtzeit-pwa.md). Planungsstand, noch keine Implementierung.

> **Vom Aushang zum gemeinsamen Handeln.** Erfolg heißt, dass Nachbarn einander helfen, sich treffen und vor Ort etwas verändern. Der Weg dorthin steht in § 1.5, die Abnahme in § 7.2.

**Entschieden:** E1 zwei Ablagen · E2 angeschlossen · E3 zwei Achsen (Ort, Zeit) ·
E7 Herkunft sichtbar · E8 Ort der Wahrheit auch für die Oberfläche · E9 eigene Domain ·
E13 Start im Kreis Heinsberg, später weltweit · **E21 keine Domain im Modell (Heimatadresse als
Einstellung der Instanz, § 3.6)** · **E22 kein Eingriff ins RWI — Umzugslauf statt domainfreier
Kennung (§ 5.6)** · **E23 Lizenz MIT** · **E29 sichern, indexieren, veröffentlichen** ·
**E30 keine personenbezogene Benutzerkennung im RWI** · **Open Source: fremde Betreiber
ausdrücklich vorgesehen (§ 3.7)**. Einzelheiten in § 12, das Protokoll in § 14.

Dies ist der **Auftrag** des Projekts: der geplante Funktionsumfang, die Grundsätze und die offenen
Entscheidungen. Es ist **kein** Technik-Handbuch und **keine** Datenstruktur-Datei — die entstehen
daraus (siehe § 10.1). Bei Widerspruch gilt diese Datei für den **Umfang**, die Strukturdateien für die
**Form**.

**Kennzeichnungen** (durchgängig):

| Zeichen | Bedeutung |
|---|---|
| `[ENT]` | **entschieden** — Vorgabe des Auftraggebers, wird nicht mehr verhandelt |
| `[VOR]` | **Vorschlag** des Agenten — zur Annahme, Ablehnung oder Änderung |
| `[OFF]` | **ungeklärt** — braucht eine Entscheidung; steht auch in der Entscheidungsliste (§ 12) |

---

## In sechs Zeilen

1. MeetYourStreet ist ein **digitales Dorfzentrum**. Der Ortstreffpunkt ist der Eingang.
2. Öffentliche Aushänge findet man nach **Ort und Zeit**, ohne einer Gruppe beizutreten.
3. Der **Inhalt** liegt bei mys, die **Auffindbarkeit** im **RWI** (Real-World-Index, NuGet-Pakete).
4. Es ist die **erste eigene Anwendung auf dem RWI** und gleichzeitig **das erste Frontend**, das als
   NuGet-Paket in fremde Projekte (z. B. `buergerlobby.org`) eingebaut werden kann.
5. **Stufe 1** ist eine für Mobiltelefone gestaltete, installierbare Browseranwendung. Separate
   Anwendungen für Android und iPhone erst nach Auswertung des Probelaufs (M29).
6. **Einfachheit vor Genialität:** wenig Bedienteile, keine persönliche Empfehlung, keine Werbung, kein Zwang.

---

## 1. Was MeetYourStreet ist

Eine Anwendung, in der Menschen, **die sich nicht kennen**, Informationen aus ihrer **Nachbarschaft**
veröffentlichen und darüber ins Gespräch kommen. Der Einstieg ist der eigene Ort: Wer sich anmeldet,
gibt seine Postleitzahl an und landet auf dem **Ortstreffpunkt seines Ortes**. Von dort kann man in andere
Orte hineinschauen, öffentlich antworten, nach Zustimmung privat weiterreden oder aus einem
Aushang eine Initiative gründen.

**Die Adressaten sind ausdrücklich nicht „Nutzer", sondern Nachbarn.** Viele sind älter und mit
Chat-Programmen nicht vertraut. Wer eine Waschmaschine abzugeben hat, eine Bank sucht, einen Termin
ankündigen oder vor einem Betrugsversuch an der Haustür warnen will, soll das in zwei Minuten können,
ohne etwas zu lernen.

### 1.1 Der Unterschied zu bestehenden Chat-Programmen `[ENT]`

Das ist der Kern des Vorhabens und gehört an den Anfang, weil sich daraus fast jede Entscheidung
ableitet:

| Frage | Bestehendes Chat-Programm | MeetYourStreet |
|---|---|---|
| Woran hängt eine Nachricht? | an einem **Raum**, dem man beigetreten ist | an einem **Ort** |
| Wie findet man etwas? | über die Mitgliedschaft | über den Ort, die Art und die Zeit |
| Wer ist beteiligt? | wer eingeladen wurde | wer dort wohnt |
| Was ordnet die Liste? | Reihenfolge des Eintreffens, teils Empfehlung | **Chronologie** und **Art** |
| Was tut die Anwendung? | sie hält zum Bleiben | sie **hilft und lässt wieder gehen** |
| Was passiert mit Altdaten? | sie scrollen weg | sie bleiben **auffindbar** |

**Die Nachricht ist ein Aushang am Ort, kein Beitrag in einem Raum.** Deshalb steht der Ortstreffpunkt am
Anfang — und nicht ein Chatfenster.

> **Ortstreffpunkt zuerst, Gespräch danach.** `[VOR]`

### 1.2 Das Problem, das diese Anwendung hat `[VOR]`

Ein Nachbarschaftsnetz leidet nicht an zu viel Technik, sondern an **zu wenig Nachbarn am ersten Tag**.
Ein Chatfenster mit fünf Teilnehmern ist leer und damit uninteressant; ein Ortstreffpunkt mit fünf Beiträgen
ist **nützlich**. Daraus folgt die wichtigste Produktentscheidung dieses Entwurfs:

> **Die Anwendung muss auch dann etwas wert sein, wenn fast niemand mitmacht.** `[VOR]`

Das erreicht der Entwurf auf drei Wegen:

1. **Lesen ohne Konto.** Der Ortstreffpunkt eines Ortes ist öffentlich einsehbar. Wer nichts schreiben will,
   muss sich nicht anmelden — die Hürde zum ersten Nutzen ist null.
2. **Die Art trägt den Nutzen.** Ein Aushang ist nach **Art** gekennzeichnet (Nachricht, Frage, Gesuch,
   Biete, Verschenke, Termin, Warnung, Verloren/Gefunden). „Biete Leiter" ist auch dann nützlich, wenn
   es die einzige Zeile des Tages ist; ein leeres Chatfenster ist es nicht.
3. **Der Ort ist vorbefüllt.** Wo etwas stattfindet (Sperrung, Termin, Fundstück), ist die Angabe des
   Ortes keine Zusatzarbeit, sondern die halbe Nachricht.

### 1.3 Die Mission in einem Satz `[VOR]`

> MeetYourStreet macht das, was im Ort passiert, **auffindbar** und **besprechbar** — für Menschen,
> die sich vorher nicht kannten.

**Was daraus folgt und was ausdrücklich nicht:** keine Reichweite um der Reichweite willen, keine
Werbung, keine Ranglisten, keine Datenweitergabe. Dieses Projekt dient der **Zivilgesellschaft im
Kreis Heinsberg**, nicht dem Aufmerksamkeitsmarkt. Solange diese Anwendung „erfolgreich" heißt, weil
sie viele Menschen lange **beschäftigt**, ist sie schiefgelaufen; sie ist erfolgreich, wenn die
Leute ihr Anliegen loswerden und wieder **weg** sind.

---

### 1.4 Zwei Achsen: Ort und Zeit `[ENT]`

Der Bestand ist **einer**; angesehen wird er aus **zwei** Richtungen. Keine Achse ist ein eigener
Datenort, und keine Achse ist eine Sonderfall-Ansicht.

| Achse | Frage | Mittel | Stufe |
|---|---|---|---|
| **Ort** (wo?) | In welcher Nachbarschaft? | Anker und Umkreis, Ortswechsel, Orte in der Nähe | 1 |
| **Zeit** (wann?) | Von wann? | heute, letzte 7 Tage, freier Zeitraum, älter — die Liste bleibt **immer chronologisch** | 1 |

**Warum die Zeit eine eigene Achse ist:** Auf einem Ortstreffpunkt ist „gestern" schnell weit weg. Wer wissen
will, was **heute** gilt, darf nicht durch Vorwochen blättern müssen — Termine und Warnungen verlieren
sonst ihre Wirkung. Die Zeit steckt im RWI ohnehin im Index (`zelle, time_von` und `zelle, zeitscheibe,
time_von`); die Achse holt nur heraus, was der Entwurf schon trägt.

**Die Art bleibt die grobe Einteilung:** Die **Art** ist eine geschlossene, kleine Liste (Gesuch, Biete,
Warnung …) und beantwortet „was für ein Aushang ist das". Ein freies **Thema** (ein Bündel zu einem
Anliegen) ist **nicht** Teil von Stufe 1 — es entfällt nach Betreiberentscheidung vom 31.12.2026
(E-MYS-139) und bleibt eine spätere Möglichkeit.

**Der Unterschied zur Nachricht in einem Raum bleibt bestehen:** Ein Aushang am Ort (P2) steht im
Mittelpunkt; man tritt keinem Raum bei, um etwas sagen zu dürfen.

---

### 1.5 Vom Aushang zum gemeinsamen Handeln `[ENT]`

> **Orsbeck:** „Auf dem Weg zum Spielplatz liegt überall Müll. Wer geht am Samstag eine Stunde mit sammeln?“

Lea veröffentlicht den Aushang. Ben antwortet öffentlich: „Ich kann Greifzangen besorgen.“
Erst als er **„Ich mache mit“** wählt, erklärt er seine Teilnahme. Lea macht aus dem Aushang
mit einem Griff die Initiative „Sauberer Spielplatz“. Ben bestätigt seinen Beitritt. Wer nur
kommentiert hat, wird weder aufgenommen noch angeschrieben.

Die Gruppe stimmt über zwei Uhrzeiten ab. Lea bestätigt den Termin und veröffentlicht den
Treffpunkt am Spielplatzeingang im Ortskalender. Die interne Absprache, wer wen abholt, bleibt
privat. Nach der Aktion schreibt Lea öffentlich: „Sechs Säcke gesammelt. Die Stadt holt sie ab.“
Die Gruppe kann weitermachen oder die Initiative abschließen.

```mermaid
flowchart LR
    A[Aushang] --> B[Öffentlich antworten]
    A --> C[Hilfe anbieten]
    C --> D[Privat absprechen]
    D --> E[Erledigt]
    A --> F[Initiative gründen]
    F --> G[Beitreten und Termin finden]
    G --> H[Gemeinsam handeln]
    H --> I[Ergebnis teilen]
```

**Der kurze Weg bleibt kurz.** Wer eine Leiter ausleiht, braucht keine Gruppe. Wer „Wer hat Lust
auf einen Spaziergang?“ schreibt, braucht keinen Verein. Die gleiche Eingabemaske genügt. Erst
die gewählte Handlung öffnet weitere Felder. Niemand muss Einsamkeit oder Hilfsbedürftigkeit
im Profil angeben.

### 1.6 Was im Ort besser wird `[VOR]`

Im Probelauf im Kreis Heinsberg fragen wir: Fand jemand Hilfe? Haben sich bisher Fremde getroffen?
Welche Initiative hat etwas erreicht? Was blieb unbeantwortet? Als Belege dienen freiwillige
Rückmeldungen und veröffentlichte Ergebnisse. Eine Zusage belegt keine Teilnahme, ein abgelaufener
Termin keine Begegnung. Keine Auswertung privater Gespräche, keine Personenranglisten, keine
zusätzliche Nutzerverfolgung. Ein Gespräch mit den Beteiligten reicht für den ersten Probelauf.

### 1.7 Zusammenarbeit mit dem RWI — mys führt die Inhalte, der RWI die Beziehungen `[ENT]`

Grundlage sind die Betreiberentscheidungen vom 31.12.2026 (E-MYS-140, E-MYS-141) und vom 01.01.2027
(E-MYS-178). Der **RWI** ist **Register und Graph**: **Knoten** sind Verweise auf Datensätze der
Anwendungen, **Verhältnisse** sind Kanten zwischen Knoten. **mys** führt die **Inhalte**: Texte, Konten,
Rechte, Moderation, Gruppen und private Nachrichten. **Alle Beziehungen gehören in den RWI** — auch
private (Kontakt, Gesprächsteilnehmer, Gruppenmitglied, Sperre) werden als RWI-Verhältnisse zwischen
**pseudonymen anwendungsinternen Knoten** abgebildet (`quelle` = `mys`, `schluessel` = z. B.
`konto:<id>`, `gespraech:<id>`, `gruppe:<id>`, `sichtbarkeit` = `geschlossen`). **Inhalte, Texte,
Konten, Rechte und Moderation bleiben immer in mys** (E-MYS-178). Der RWI bildet nur Beziehungen ab,
keine Inhalte (E-MYS-141). Die **anwendungsinternen Knoten** werden über `quelle` + `schluessel`
gebildet und bleiben eine **geschlossene Welt** (E-MYS-141).

Der **RWI steht auf Vertrag 2.5** (129 Prüfungen grün, `meta.schema` 2.5, 23 Bezugsarten,
`verbindungen`/`verbindungen_oeffentlich`, `PUT` mit `quelle` nur mit `X-Rwi-Schluessel` → 401). Das ist
das **Zielbild**; was noch nicht gebaut ist, steht ausdrücklich als geplant. Den Schreibweg für
Verhältnisse schafft der RWI-Lauf (WP-11, eigener Ordner). Die mys-Seite des Vertrags steht in
`datastructure.md` § 52 und § 53 (Zielbild) und in `docs/01-mys-schnittstelle.md` § 10.
Kommentarverhältnisse werden seit `MYS-12-06A` geschrieben (Naht `IRwiVerhaeltnisse`, Nachhol-Liste
`rwi_nachhol`); die Treffpunkt-Verhältnisse `verfasser`, `standort_von` und `thema` seit `MYS-13-02A`,
`mitglied_von` seit `MYS-13-06` und die privaten Verhältnisse `kontakt`, `blockiert`,
`chat_teilnehmer` und `chat_zu` seit `MYS-13-07` (E-MYS-178, E-MYS-195). `chat_nachricht` bleibt
ungenutzt, weil Nachrichten Inhalte sind; der Bestandsnachzug folgt mit `MYS-13-08`.

#### Was in mys bleibt und was der RWI führt

| Bleibt in mys (Inhalt) | Führt der RWI (Bezug) |
|---|---|
| Beitragstext, Antworttext | Verknüpfungen wie Kommentar→Beitrag, Kommentar→Kommentar — je als Verhältnis |
| Konto, Sitzung, Mitgliedschaft, Zusage | — (kontobezogen, E30; `[ENT]` E-MYS-153) |
| Initiative, Termin, Hilfegesuch | — (der öffentliche Beitrag selbst ist der Knoten, kein zweites Verhältnis; `[ENT]` E-MYS-153) |
| Gruppe/Teilnehmer, Nachricht | **Inhalte** bleiben in mys; **Beziehungen** (Gruppenmitglied, Gesprächsteilnehmer, Kontakt, Sperre) gehen als geschlossene RWI-Verhältnisse zwischen pseudonymen Knoten hinaus (E-MYS-178) |
| Terminwahl-Stimmen | — |

Die bestehenden Aussagen zu **E1/E2** (zwei Ablagen) und zum **RWI-Ausfall** (§ 3.5) bleiben
unverändert gültig; dieser Abschnitt schreibt sie fort und hebt sie nicht auf.

### 1.8 Leitbild der Oberfläche (Stufe 2) — leicht, wie ein Chat-Client `[ENT]`

Grundlage ist die Betreiberentscheidung **E-MYS-144** (31.12.2026): mys ist eine leichte
Kommunikationsplattform mit Chat-Gefühl. Drei Grundsätze tragen die Stufe-2-Oberfläche:

1. **Voreinstellungen je Konto.** Wer schreibt, schreibt Text und sendet. Bezug/Art, Ort, Zeit und
   Empfängerkreis kommen aus den persönlichen Voreinstellungen des Kontos; sie sind änderbar, aber
   nie Pflicht. (gebaut mit `MYS-12-02`/`12-08`)
2. **Chat-Gefühl.** Die Eingabezeile steht unten, wächst mit dem Text, Enter sendet, ein Senden-Pfeil
   löst aus. Der Eintrag erscheint sofort, Antworten stehen inline, Tagestrenner gliedern den
   Verlauf. Kein Formulargefühl. (gebaut mit `MYS-12-03`/`12-07`)
3. **Erst Menschen, dann Region.** Die Start-Übersicht **„Für dich"** zeigt oben neue Nachrichten und
   Unterhaltungen, darunter regionale Neuigkeiten (Heimatort und Nachbarorte). Benachrichtigungen
   folgen derselben Reihenfolge. (Start gebaut mit `MYS-12-04`; Benachrichtigungen gebaut mit
   `MYS-12-16`, E-MYS-160) Termine aus dem Composer werden als Kalendereintrag angelegt, ganztägig
   in Ortszeit (gebaut mit `MYS-12-17`); im Beitrag sichtbar, Absage durch den Verfasser (gebaut mit
   `MYS-12-18`), Ändern im eigenen Beitrag, gebaut mit `MYS-12-19`; A11 zeigt nur Termine lesbarer
   Beiträge, Löschen nimmt den Termin mit (gebaut mit `MYS-12-20`).

**Wortwahl der Oberfläche (E-MYS-179):** Einzelner Eintrag = **Beitrag** (öffentlich) oder
**Nachricht** (geschlossen); jede Seite, auf der Einträge stehen, heißt **Treffpunkt**:
*persönlicher Treffpunkt*, *Ortstreffpunkt*, *Thementreffpunkt*, *Gruppentreffpunkt*. **„Pinnwand" ist
gestrichen**, „Aushang" bleibt Altbegriff (nur in Erklärungen „früher Aushang/Pinnwand"),
*Verlautbarung*, *Hashtag*, *Lesung*, *Relevanz* bleiben. „Nachbarschaft"/„Neuigkeiten" bleiben als
Bereichsnamen. Tabellennamen und Schnittstelle bleiben unverändert (`beitrag`) — umgesetzt mit
`MYS-12-05` (nur Oberflächentexte; Tabellen und Schnittstelle unverändert). `[ENT]`

**Treffpunkte und Relevanz (E-MYS-181):** Der **Ortstreffpunkt** zeigt seine Beiträge in einer festen,
für alle gleichen Reihenfolge: (1) Beiträge der letzten 24 Stunden, (2) danach die Zahl der Lesungen
absteigend, (3) danach die Verbundenheit des Verfassers (Zahl seiner RWI-Verhältnisse, aus
`verbindungen` des Knotens), (4) zuletzt die Veröffentlichungszeit, neueste zuerst. Kein
Personen-Ranking, keine Auswertung des Leseverhaltens über den Zähler hinaus; die Regel steht sichtbar
als ein Satz über der Liste. Lesungen zählen nur angemeldete Konten, je Konto und Beitrag einmal, die
eigene Lesung des Verfassers zählt nicht (E-MYS-180). Der **persönliche Treffpunkt** (`/person/<konto-kennung>`)
zeigt die Beiträge des Kontos ohne Verlautbarungen (E-MYS-182); eine **Verlautbarung**
(`treffpunktart = nur_ort`) erscheint nur auf dem Ortstreffpunkt, bleibt aber öffentlich lesbar
(E-MYS-183). **Hashtags** (`#wort`, normiert, höchstens fünf je Beitrag) und **Gruppen** (drei
Sichtbarkeiten, Name eindeutig nur für öffentliche Gruppen) folgen E-MYS-184/185.

Die Stufe-2-Pakete sind nach E-MYS-146 verbindlich nummeriert: **12-01** Leitbild-Dokument
(erledigt), **12-02** Konto-Voreinstellungen (gebaut), **12-03** Eingabe wie Chat-Client (gebaut),
**12-04** Start „Für dich" mit Benachrichtigungs-Reihenfolge (gebaut), **12-05** Wortwahl der
Oberfläche („Aushang" → „Beitrag") (gebaut), **12-06A** RWI-Anbindung Stufe 2
(Kommentarverhältnisse) (gebaut), **12-07** Verlauf mit inline-Antworten und Tagestrennern (gebaut),
**12-08** A6-Seite ‚Meine Voreinstellungen' (gebaut), **12-09** Vertragsschluss (gebaut), **12-10**
Doku-Nachlauf (gebaut), **12-11** Bereichsleiste (gebaut), **12-12** Schreiben kennt den Bereich
(gebaut), **12-13** „Danke" ohne Zähler (gebaut), **12-14** Reichweite (gebaut), **12-15**
Reichweite sichtbar (gebaut), **12-16** Benachrichtigungen (gebaut), **12-17** Termine aus dem
Composer, ganztägig in Ortszeit (gebaut), **12-18** Termin im Beitrag sichtbar, Absage durch den
Verfasser (gebaut), **12-19** Termin ändern im eigenen Beitrag (gebaut), **12-20** A11 zeigt nur
Termine lesbarer Beiträge, Löschen nimmt den Termin mit (gebaut), **12-21** eine Absage erreicht
die Zusager (gebaut), **12-22** eine Erinnerung vor dem Termin (gebaut), **12-23** eine Antwort auf den eigenen Beitrag wird gemeldet (gebaut), **12-24** eine offene Kontaktanfrage wird gemeldet (gebaut), **12-25** eine Kontaktanfrage lässt sich annehmen oder ablehnen (gebaut), **12-26** blockierte Personen sehen und wieder freigeben (gebaut), **12-27** die Reichweite eines Beitrags nachträglich ändern (gebaut), **12-28** die Antwort erbt die Reichweite ihres Beitrags (gebaut), **12-29** Ungelesen am eigenen Ort, Teil 1: Datenstruktur und Dienst (gebaut), **12-30** Ungelesen am eigenen Ort, Teil 2: Anzeige in „Für dich" (gebaut), **12-31** Fähigkeiten und Leihangebote, Teil 1: Datenstruktur und Dienst (gebaut), **12-32** Fähigkeiten und Leihangebote, Teil 2: Liste und Eingabe (gebaut), **12-33** eine Fähigkeit oder ein Leihangebot ist am Beitrag zu sehen (gebaut). Was noch nicht
gebaut ist, ist mit `[VOR]` gekennzeichnet. Die Oberfläche regelt das Zielbild in `uistructure.md`
(A12 „Für dich", A4-Zielbild, A6-Voreinstellungen).

Die Stufe-2.5-Pakete (E-MYS-178 … 185): **13-01** Doku (gebaut), **13-02** Daten und Dienst
(gebaut), **13-02A** RWI-Knoten und Verhältnisse `verfasser`, `standort_von`, `thema` (gebaut),
**13-03** Thementreffpunkt (gebaut), **13-04** persönlicher Treffpunkt und Ortstreffpunkt (gebaut),
**13-05** Relevanz, Lesungen, Filter und Stichwortsuche auf A14 (gebaut), **13-06** Gruppe,
**13-07** Kontakte, **13-08** Radius und Nachzug. `[VOR]`

---

## 2. Die Grundsätze und ihre Prüffragen

Jede spätere Entscheidung wird an diesen Sätzen gemessen. Sie stehen bewusst oben und nicht als
Fußnote. `[VOR]`

| Nr. | Grundsatz | Prüffrage |
|---|---|---|
| **P0** | **Nützlich vor lebendig.** | Hilft diese Funktion jemandem, der **allein** in seinem Ort anfängt? |
| **P1** | **Öffentliches gehört ins RWI, Privates nie.** | Kann dieser Inhalt an eine öffentliche Adresse hängen, und darf er **widerrufen statt gelöscht** werden? |
| **P2** | **Der Ort trägt die Nachricht, nicht die Beziehung.** | Findet man das noch, wenn man den Absender **nicht** kennt? |
| **P3** | **Die Postleitzahl benennt die Nachbarschaft, sie begrenzt sie nicht.** | Schließt die Regel jemanden aus, der **direkt neben dem Ortsschild** wohnt? |
| **P4** | **Erst sichern, dann indexieren, dann veröffentlichen.** | Bleibt der Beitrag erhalten und ohne Dublette, wenn der Vorgang zwischen den Schritten abbricht? |
| **P5** | **Die Anwendung hilft, sie bindet nicht.** Kein sozialer Druck, **keine persönliche Empfehlung**, keine Werbung, keine fremden Server. Die Reihenfolge des Ortstreffpunkts folgt einer für alle gleichen, offen erklärten Regel (§ 1.8). | Verlässt eine Angabe über den Nutzer unser Haus? Macht eine Anzeige Druck, **länger** zu bleiben? |
| **P6** | **Verständlichkeit ist Teil der Funktion.** | Versteht es jemand, der noch **nie** ein Chat-Programm benutzt hat? |

**Zur Begründung von P5** — sie ist die Abgrenzung, die dieses Projekt überhaupt rechtfertigt:
**keine** Lesebestätigung, **kein** „schreibt gerade", **kein** „zuletzt online", **keine**
Freundschaftszahlen, **keine persönliche Empfehlung**, **keine** Endlos-Schleife, **keine** Werbung,
**kein** Aufruf an einen fremden Server (kein CDN, keine fremde Schriftart, keine Zählpixel).
Ein Ortsobmann braucht keine Überwachung, und ein Nachbar braucht keine Reaktionspflicht.
Die **eine** Ausnahme wird ausdrücklich benannt und begründet: der **Ungelesen-Zähler am eigenen Ort**
(§ 7, M24, Stufe 2) — er dient dem Wiederfinden, nicht dem Antreiben. Die feste, offen erklärte
Reihenfolge des Ortstreffpunkts (E-MYS-181) ist **keine** persönliche Empfehlung und kein Ranking von
Personen; sie gilt für alle gleich. `[VOR]`

---

## 3. Der technische Aufbau

### 3.1 Technologie-Stack `[ENT]`

Derselbe wie beim RWI und beim RWI-Testclient — **ein Muster, mehrere Projekte**:

| Baustein | Wahl | Anmerkung |
|---|---|---|
| Laufzeit | **.NET 10 LTS**, C# | wie RWI |
| Datenbank | **PostgreSQL 19** im Container | eine **eigene** Datenbank für mys |
| Datenzugriff | **Dapper + einfaches SQL** | kein EF Core für Abfragen, wie RWI (V1) |
| Schnittstelle | ASP.NET Core **Minimal API** | wie RWI |
| Aussehen | **Bootstrap 5.3.x** | kein eigenes Farb- und Formensystem |
| Zustand und Aufrufe | **Alpine.js 3.14.x** | kein Übersetzungsschritt, kein Bundler |
| Erscheinungsbild hell/dunkel | Bootstrap-Thema (`data-bs-theme`) | kein zweites Farbenspiel |
| Echtzeit | **ASP.NET Core SignalR** | Änderungen melden, keine zweite Schreibschnittstelle (§ 3.8) |
| Oberfläche zuerst | **Browser und PWA** | eine Oberfläche mit Bootstrap und Alpine.js (§ 3.9) |
| später | Getrennte Anwendungen für Android und iPhone | nur bei belegtem Bedarf nach dem Probelauf |

**Die genauen Fassungsnummern werden beim Paketieren festgenagelt und *nachgesehen*, nicht behauptet**
(wie beim Testclient: Fassung **und** Prüfsumme der örtlich abgelegten Bibliotheken in der Datei
`uistructure.md`). Solange sie nicht dort stehen, ist die Angabe „5.3.x" eine Absicht.

**Verboten** (vom Testclient übernommen): npm, Bundler, TypeScript, ein eigenes Farb- und Formensystem,
direkter Zugriff auf das Dokumentenmodell (`document.getElementById`).

### 3.2 Die Schichten `[VOR]`

Einbahnig, wie beim RWI: `Core → Data → Web → Api`. Der Browser spricht **nur** mit mys.

```mermaid
flowchart TD
    B["Browser oder installierte PWA"]
    H["Mys.Api oder fremder Wirt"]
    A["Mys.Web: REST und SignalR"]
    C["Mys.Core: Fachregeln"]
    D["Mys.Data: Dapper und SQL"]
    MD[("mys-Datenbank")]
    Z["IRwiZugriff"]
    R["Rwi.Api /api/v1"]
    RD[("RWI-Datenbank")]
    H -->|registriert| A
    B -->|REST| A
    A -->|SignalR: Hinweise| B
    A --> C
    A --> D
    D --> C
    D --> MD
    A --> Z
    Z -->|HTTP| R
    R --> RD
```

**Drei Regeln, die daraus folgen:**

1. **Der Browser spricht nie mit dem RWI.** Er verwendet nur mys auf derselben Herkunft, einschließlich
   des SignalR-Endpunkts unterhalb des API-Pfads. Der RWI bleibt separat geschützt (§ 5.4).
2. **Der Verbindungsweg zum RWI liegt nie im Browser** und nie in der Oberfläche — nur in der
   Konfiguration des Dienstes (dieselbe Trennung, die der RWI für seinen Testclient fordert, V11).
3. **Kein mys-Feld bildet ein RWI-Feld nach.** Was der RWI weiß, wird dort gelesen und nicht kopiert.

### 3.3 Die Pakete `[VOR]`

Ziel ist der Einbau in fremde Projekte über NuGet `[ENT]`. Vorgeschlagen wird dieselbe Aufteilung wie
beim RWI und beim Blogmodul, mit dem Präfix `ItKuemmerer.MeetYourStreet`:

| Paket | Inhalt | Abhängigkeit |
|---|---|---|
| `ItKuemmerer.MeetYourStreet.Core` | Fachregeln, Ableitungen, Zugriffsnaht | `ItKuemmerer.Rwi.Core` |
| `ItKuemmerer.MeetYourStreet.Data` | Persistenz, `AddMysData()` | Core |
| `ItKuemmerer.MeetYourStreet.Web` | Endpunkte `AddMysWeb()` + `MapMysApi()` **und die Oberfläche** | Data |
| `Mys.Api` | der Host für Entwicklung und eigene Installation | Web |

**Der Kern des Einbaus:** Die Oberfläche ist eine **Klassenbibliothek mit statischen Webinhalten**
(Razor Class Library). Sie liegt als Datei (`wwwroot`) **im Paket** und wird vom Wirt unter einem
eigenen Pfad ausgeliefert. Der Wirt muss dafür **nichts** kopieren und **keinen** Bauschritt fahren:

```mermaid
flowchart LR
    P["Paket<br/>ItKuemmerer.MeetYourStreet.Web"]
    W["Wirt, z. B. buergerlobby.org"]
    S1["Oberflaeche unter<br/>/_content/... oder /mys"]
    S2["Endpunkte unter<br/>/api/mys/v1"]
    P -->|"dotnet add package"| W
    W --> S1
    W --> S2
```

**Regeln für den Einbau**, übernommen aus dem Hausstandard der eigenen Pakete:

- **Eigener Konfigurationsabschnitt** `MeetYourStreet:` — der Wirt darf nichts überschreiben müssen,
  und mys darf dem Wirt nichts überschreiben (`ConnectionStrings`, `Api` des Wirtes bleiben unberührt).
  Dazu gehört die **Heimatadresse** der Instanz (§ 3.6) — die einzige Stelle, an der eine Domain
  überhaupt vorkommt.
- **Eigene Registrierung** `AddMeetYourStreet(configuration)` und `MapMeetYourStreet(app)`.
- **Kleinkram bleibt innen** (`internal`), öffentliche Fläche klein halten, Fassung nach **SemVer**.
- **Die Oberfläche ist die Naht, nicht die Innerei:** Der Wirt sieht nur „hier ist die Anwendung".
- **Benutzerverwaltung:** eigenständig (`eigenstaendig`) oder über eine bestehende Wirtsverwaltung (`wirt`); die Naht `IKontoQuelle` bildet externe Kennungen auf `konto_id` ab. Extern verwaltete Konten benötigen kein eigenes Passwort und keine zweite Registrierung; keine automatische Zusammenführung über gleiche E-Mail.
- **Beweis durch einen echten Verbraucher:** Der Einbau gilt erst als gelungen, wenn ein **fremdes**
  Projekt (Zielprobe: `buergerlobby.org`) das Paket zieht, startet und die Oberfläche bedienen kann —
  nicht, wenn `dotnet pack` durchläuft.

### 3.4 Zwei Betriebsformen, in Stufe 1 wird **eine** gebaut `[VOR]`

| Betriebsform | Wie | Wann |
|---|---|---|
| **angeschlossen** | mys spricht ein laufendes `Rwi.Api` über `/api/v1` an | **Stufe 1** — wird gebaut |
| **mitgeliefert** | mys hostet das RWI im **eigenen** Prozess (gleiche Anlage, eine Installation) | später — nur als **Naht** vorgesehen |

Der Unterschied sitzt **allein** hinter der einen Schnittstelle `IRwiZugriff`. In Stufe 1 gibt es genau
**eine** Umsetzung (HTTP-Klient). Die zweite Form wird **nicht auf Vorrat gebaut** — sie würde nur
getestet werden müssen, ohne dass jemand sie braucht. Die Kosten der angeschlossenen Form sind ehrlich
benannt: **in der Entwicklung laufen zwei Dienste** (`Rwi.Api` und `Mys.Api`).

### 3.5 Wo die Inhalte liegen — die tragende Entscheidung `[VOR]`

**Der RWI ist von seiner Idee her kein Speicher für Inhalte, sondern eine Kartei: „Ein Objekt ist eine
Indexkarte — Zeiger auf den Inhalt, nicht der Inhalt selbst."** Genau so wird er hier benutzt:

| Gegenstand | Ort | Warum |
|---|---|---|
| **Auffindbarkeit** eines öffentlichen Beitrags: Adresse, Zeit, Ort, Art, Verhältnis | **RWI** (Indexkarte) | dafür ist er gebaut; dafür hat er die Indizes; **keine personenbezogene Benutzerkennung** (E30) |
| **Text** eines Beitrags, Verfasser, Zustand | **mys** | der RWI kennt keinen Text — mit Absicht (§ 5.4); Verfasserzuordnung ausschließlich in mys |
| **Konto**, Ort-Katalog, Sitzungen, Meldungen | **mys** | Zugangsdaten gehören nie in eine öffentliche Kartei |
| **Private Nachrichten** | **mys**, nie ins RWI | siehe P1 |

**Der RWI ist der Finder, mys ist die Quelle.** Fällt das RWI aus, bleiben **bekannte Ortsbeiträge
über die mys-Datenbank lesbar** — es fehlt die Entdeckung, nicht der Inhalt; eine vollständige
Umkreissuche wird nicht vorgetäuscht. RWI-Ausfall ist weder SignalR- noch Netzausfall. Das ist eine
bewusst erwünschte Eigenschaft.

**Die Reihenfolge ist verbindlich (P4, E29):**

```mermaid
sequenceDiagram
    participant N as Nachbar
    participant M as Mys.Api
    participant R as Rwi.Api
    N->>M: Beitrag absenden
    M->>M: Adresse bilden (Permalink)
    M->>M: unveröffentlichten Beitrag samt Text dauerhaft sichern
    M->>R: PUT /api/v1/rwi (Karte anlegen)
    R-->>M: 201, Kennung
    M->>M: Beitrag veröffentlichen (sichtbar schalten)
    M-->>N: "steht oben im Ortstreffpunkt"
    M-->>M: SignalR-Hinweis nach erfolgreicher Speicherung
```

**Entschieden (E29):** Ein unveröffentlichter Beitrag wird **zuerst dauerhaft in mys gesichert**,
dann indexiert, anschließend veröffentlicht und erst danach löst der Dienst den SignalR-Hinweis aus.
Wiederholungen desselben Auftrags erzeugen **keine Duplikate** (idempotente Fortsetzung). Die
RWI-Kennung lässt sich mit `ItKuemmerer.Rwi.Core` aus der Adresse nachrechnen, der Inhalt dagegen
nicht; deshalb liegt der Text vor dem ersten Netzaufruf in mys. Die Unsichtbarkeit noch nicht
veröffentlichter Beiträge gewährleistet **mys**; der RWI wird nicht als Garant dafür vorausgesetzt.
Eine Karte ohne veröffentlichten Inhalt wird beim Abgleich nachgetragen oder widerrufen.

---

### 3.6 Die Heimatadresse — keine Domain im Modell `[ENT]`

**Vorgabe:** mys soll später als Anwendung auf **fremden Servern** laufen, deren Adresse wir heute nicht
kennen. **Also darf Modell und Index nicht an unserem Domainnamen hängen.**

**Was dazu im Quelltext nachgesehen wurde** (nicht vermutet):

- Die Kennung ist **UUIDv5 der kanonischen Adresse** (`Rwi.Core/Ableitung/Kennung.cs`).
- Der Kanonisierer des RWI nimmt **nur `http` oder `https` mit einem Rechnernamen** an und weist alles
  andere mit `400` ab (`Rwi.Core/Url/Kanonisierer.cs`).
- **Daraus folgt hart:** Jede Adresse im Sinne des RWI hat *immer* einen Rechnernamen. Eine ganz
  **domainfreie Kennung gibt es in Fassung v1 nicht** — sie wäre eine Änderung am RWI-Vertrag (E22).

**Die Auflösung:** Nicht die Kennung wird domainfrei, sondern **die Domain wird eine Einstellung der
Instanz**.

| Wer | kennt welche Adresse | woher |
|---|---|---|
| die **Software** (Code, Schema, Startinhalt, Vorlagen) | **keine** | — |
| die **Instanz** (eine Installation irgendwo) | **ihre eigene** — die *Heimatadresse* | Konfiguration `MeetYourStreet:Heimatadresse` |

| Nr. | Regel | Beleg |
|---|---|---|
| **A1** | **Keine Adresse in Code, Schema, Startinhalt, Migration oder Vorlage.** Die Heimatadresse kommt ausschließlich aus der Konfiguration; jede Adresse wird daraus zusammengesetzt | Suche über den **gebauten** Stand findet kein `http://`/`https://` außer in Vorlagen und Prüfungen |
| **A2** | **Prüfungen benutzen die Platzhalteradresse `mys.test`** (RFC 6761 hat `.test` dafür reserviert) | unsere Domain steht in keinem Prüffall |
| **A3** | Die Heimatadresse wird **vor dem ersten Beitrag** der Instanz gesetzt und bleibt dann fest | Abnahmefall im Betriebshandbuch |
| **A4** | Eine **frische** Installation setzt ihre eigene Adresse, und ihre Kennungen entstehen neu — die Software ist domainfrei austauschbar | Prüflauf: dieselbe Anwendung unter zwei Adressen, je eigene Datenbank |
| **A5** | **Kein Ersatzwert für die Heimatadresse.** Fehlt sie, **verweigert der Dienst den Start** mit einer klaren Meldung; er fällt **nicht still** auf eine Vorgabe zurück (dieselbe Haltung wie RWI-Z2: es gibt keine Ersatzwerte) | Prüffall: Start ohne Heimatadresse bricht ab |

**Der eine ehrliche Preis:** Weil die Kennung aus der Adresse folgt, ist der **Index einer Instanz an
ihre eigene Adresse gebunden**. Wer eine bestehende Instanz später unter einer anderen Domain
weiterbetreiben will, braucht einen **Umzugslauf**, der alle Kennungen neu berechnet und ablegt (E22);
die alte Adresse bleibt als leere Fundstelle zurück. Das ist die Folge des RWI-Entwurfs „Kennung =
Adresse" und **richtig so**: die Adresse sagt, **wo** ein Inhalt zu Hause ist. Es ist keine
Einschränkung der Software, sondern eine Eigenschaft eines Bestands.

**Warum das mit dem Verbund zusammenpasst** (und der RWI-Gedanke trägt): Ein gespiegeltes Objekt
**behält die Adresse seines Ursprungs** („bleibt beim Spiegeln gleich"), der spiegelnde Knoten rechnet
also **dieselbe** Kennung. Und der Knoten steht **nicht** in der Kennung, sondern in den Metadaten
(`meta_herkunft`): **die Kennung sagt *was*, die Metadaten sagen *wo*** (RWI-Regel V8). Genau dafür ist
diese Trennung da.

**Zwei Nebengewinne, die aus dem Kanonisierer folgen:** Rechner und Schema werden klein geschrieben,
Standardport und Fragment fallen weg. `HTTPS://MeetYourStreet.de:443/b/x` und
`https://meetyourstreet.de/b/x` ergeben **dieselbe** Kennung — Schreibweisen erzeugen also keine
Doppelkennungen.

**Und eine praktische Folge:** Entwicklungs- und Produktionsinstanz haben verschiedene Adressen und
damit **verschiedene Kennungen**. Testdaten dürfen deshalb **nicht** in die Produktion gehoben werden —
oder nur über den Umzugslauf. `[VOR]`

---

### 3.7 Offen für fremde Betreiber (Open Source) `[ENT]`

**Vorgabe:** mys ist **Open Source** — der Quelltext ist öffentlich, und ein **Fremder** soll es auf
seinem Server für seine Nachbarschaft betreiben können, ohne uns zu fragen.

Daraus folgen sieben Dinge, die man sonst übersieht:

| Nr. | Folge | Umsetzung |
|---|---|---|
| **O1** | **Keine Betreiberangaben im ausgelieferten Programm.** Ein fremder Betreiber darf nicht auf unseren Namen, unsere Anschrift und unser Impressum stoßen | Betreibername, Anschrift, Impressum, Kontakt und die Seite „Über" sind **Konfiguration** (`MeetYourStreet:Betreiber`); im Quelltext steht ein leerer Platzhalter, **nie** ein echter Wert. Die **Softwarenennung** (geonames CC BY 4.0, verwendete Bibliotheken) bleibt fest und unabhängig vom Betreiber |
| **O2** | **Keine Adresse im Programm** (Regel A1) wird zur **Außenwirkung**: ein Fremder würde sonst in **unseren** Index veröffentlichen | A1–A5 und ZM8; Beleg: Suche über den gebauten Stand |
| **O3** | **Eine Betriebsanleitung für Fremde** — wer uns nicht fragen kann, muss installieren, den Ortskatalog einlesen, die Heimatadresse setzen und die Betreiberangaben eintragen können | `docs/06-betrieb-fuer-fremde.md`; Abnahme ist **NFA-11**: eine Installation nach dieser Anleitung, ohne Rückfrage |
| **O4** | **`AGENTS.md` ist das Übergabestück** — der Vertrag, an dem ein fremder Entwickler oder ein **anderer Coding-Agent** entlangarbeitet | `AGENTS.md` gehört in WP-00 und trägt Grundsätze (P0–P6), Oberflächenregeln (U0–U9), Adressregeln (A1–A5) und Verbote |
| **O5** | **Die Lizenz** ist gewählt und muss technisch hinterlegt sein | **MIT** (E23) — Datei `LICENSE` liegt im Projektordner; zusätzlich `PackageLicenseExpression=MIT` in `Directory.Build.props`, damit auch die nupkg-Dateien die Lizenz tragen |
| **O6** | **Keine Geheimnisse im Repo** (NFA-08) und ein benannter Weg für Sicherheitsmeldungen | `SECURITY.md` mit Kontaktweg |
| **O7** | Der **Name** — ein Fremder betreibt „MeetYourStreet" für seinen Ort | **MIT regelt den Quelltext, nicht den Namen.** Die Marke bleibt beim Urheber; ein fremder Betreiber darf den Namen führen, aber keine Rechte daraus ableiten. Das ist bewusst so und der Preis der freien Lizenz |

**Der praktische Nutzen dieses Abschnitts:** Er ist die Prüfliste, an der sich entscheidet, ob mys
wirklich **übertragbar** ist. Jeder Punkt ist nachprüfbar — keiner ist eine Absichtserklärung.

---

### 3.8 Echtzeit in der geöffneten Anwendung `[ENT]`

**REST speichert und liest. SignalR meldet nur, dass sich etwas geändert hat.** Beispiel: Ben schreibt
Lea. Der Dienst prüft die Kontaktfreigabe, speichert und bestätigt Ben die Nachricht. Leas geöffnete
Anwendung erhält einen Hinweis und lädt die Änderung mit ihren aktuellen Rechten nach. Schlägt der
Hinweis fehl, bleibt die Nachricht gespeichert. Eine erneute Zustellung des Hinweises verdoppelt sie nicht.

**Vertragsentwurf für die erste Stufe `[VOR]`:**

- Ein gemeinsamer, anmeldepflichtiger Endpunkt `realtime` relativ zur konfigurierten API-Basis
  (Standard `/api/mys/v1/realtime`). Eine Verbindung je geöffnetem, angemeldetem Fenster, nicht je Raum.
  Gäste lesen öffentliche Seiten über REST. Zunächst ein Anwendungsprozess, keine zusätzlichen Dienste.
- Ein Ereignis `Changed` mit genau einem Bereich: `inbox`, `board`, `calendar` oder `poll`.
  Keine Texte, Namen, Orts-, Gruppen-, Empfänger- oder Beitragskennungen. Empfänger bestimmt allein
  der Dienst aus gültiger Sitzung, Instanz und aktuellen Rechten. Keine freie Raumwahl per Kennung.
  Gruppen sind ein Zustellungsweg, keine Berechtigung. Für private Vorgänge keine Rundsendung.
- Erst nach erfolgreicher Speicherung und Veröffentlichung melden (E29). Änderungen bündeln, offene Ansicht
  nachladen; beim Ortstreffpunkt „Neue Beiträge anzeigen“ statt die Leseposition zu verschieben.
  Gesprächsverlauf anhand stabiler Nachrichtenkennungen zusammenführen. Bei erneuter Übertragung
  desselben Schreibauftrags dieselbe Anforderungskennung verwenden und serverseitig je Konto
  entdoppeln. Bei unklarem Ausgang zunächst abgleichen, nicht blind erneut senden.
- Beim ersten Verbindungsfehler **und** nach Abbruch begrenzt mit wachsenden Abständen neu verbinden.
  Bei Rückkehr in den Vordergrund, Wiederverbindung und manuellem Aktualisieren aktuellen Stand über
  REST laden, auch ohne Signal. Gelöschtes entfernen, geänderte Rechte beachten, bei veraltetem
  Änderungsstand die betroffene Ansicht neu aufbauen. Kein permanentes Abfragen aller Kanäle.
- Nach Abmeldung, Sitzungsende, Austritt oder Sperre Zustellung entsprechend beenden, lokale
  Anzeige bereinigen und ausstehende Antworten der alten Sitzung verwerfen. Keine Lesebestätigung.
  SignalR-Ausfall bedeutet **nicht** Netzausfall; RWI-Ausfall ist weder SignalR- noch Netzausfall. Bei erreichbarer API bleibt Schreiben möglich.

### 3.9 Eine Webanwendung, freiwillig installierbar `[ENT]`

**Browser zuerst.** Ein geteilter Aushang öffnet sich direkt, ohne Konto oder Installation.
Die PWA verwendet dieselben Ansichten, dieselbe Anmeldung und dieselben Rechte. Niemand muss
installieren. Erst die Browserabläufe prüfen, danach die Installation als Erweiterung von Stufe 1.

| Situation | Verhalten |
|---|---|
| Unterwegs | Ab 320 CSS-Pixeln Breite ohne horizontales Rollen. Bei geöffneter Tastatur bleiben Eingabe und Senden erreichbar. |
| Installation | Über HTTPS, lokal für Entwicklung auch `localhost`. Manifest mit stabiler `id`, `name`, `short_name`, `lang`, `start_url`, `scope`, `display: standalone`, Symbolen mit 192 und 512 Pixeln, zusätzlich maskierbarer Variante und Apple-Symbol. Keine Kennung eines Kontos in der Startadresse. |
| Einbau als Paket | Der Wirt gibt die Installation ausdrücklich frei. Manifest, Startadresse und `sw.js` unter dem freigegebenen Anwendungspfad ausliefern, etwa `/verein/mys/`. Keine Übernahme von `/`, keine Änderung eines vorhandenen Hintergrunddienstes des Wirts. Bei Konflikt nur Browserbetrieb. |
| Ohne Netz | Nur eigene, ausdrücklich freigegebene, versionierte Programmdateien und eine neutrale Ersatzseite speichern. Navigation zuerst ans Netz; nur bei echtem Netzfehler Ersatzseite mit „Erneut versuchen“. Keine maskierten Serverfehler. Kein Versand und keine Warteschlange ohne Netz. |
| Vertrauliche Daten | Keine Inhalte, angemeldeten Seiten, API-, SignalR- oder Anmeldeantworten im Anwendungsspeicher des Hintergrunddienstes. Private Antworten mit `Cache-Control: no-store`. Keine Texte oder Sitzungsdaten in dauerhaftem JavaScript-Speicher. Zurücknavigation nach Abmeldung darf keine private Ansicht zeigen. |
| Aktualisierung | Speicher je Anwendungspfad und Fassung trennen. Nur eigene alte Bestände entfernen. Neue Fassung anbieten, niemals ungesendeten Text durch erzwungenes Neuladen verlieren. Deaktivierung mit Abmeldung des eigenen Hintergrunddienstes erproben. |

**Geschlossene Anwendung:** SignalR ersetzt keine Systembenachrichtigungen. In Stufe 1 weder
Berechtigungen dafür anfragen noch Geräte registrieren. Web-Push wäre ein eigener späterer Auftrag
(E28), weil Browseranbieter als Zustelldienste beteiligt sein können. P5 und NFA-04 bleiben gültig.

---

## 4. Die Orte — die Postleitzahl als Anker `[ENT]`/`[VOR]`

### 4.1 Die Quelle `[ENT]`

Grundlage sind die **Postleitzahldaten von geonames.org** `[ENT]`. Für Deutschland die Datei mit
Postleitzahl, Ortsnamen, Verwaltungsnamen und Koordinaten; für andere Länder später die weltweite Datei.

- **Lizenz beachten:** geonames steht unter **CC BY 4.0** — die Nennung („Geodaten: geonames.org,
  CC BY 4.0") gehört ins Impressum und auf die Seite „Über diese Anwendung". Das ist keine
  Höflichkeit, sondern Bedingung. `[VOR]`
- **Der Katalog wird eingespielt, nicht beim Start geladen** — der Start einer Anwendung darf keinen
  zweiten Weg zur Datenhaltung öffnen (RWI-Lehre, V9). Ein eigenes Werkzeug liest die Datei ein.
- **Abgeleitetes entsteht beim Einlesen** (V2): die Rasterzelle des Ortes wird beim Import berechnet,
  nicht in der Abfrage.

### 4.2 Die Nachbarschaft ist ein Umkreis, keine Grenze `[VOR]`

Die Postleitzahl liefert einen **Anker** (Breite/Länge). Die angezeigte Nachbarschaft ist der
**Umkreis um diesen Anker** — nicht der amtliche Zuschnitt des Postleitgebiets.

**Warum das richtig ist und nicht nur bequem:**
1. Der RWI rechnet ohnehin in Zellen und Umkreisen; ein Umkreis trifft seinen Entwurf genau.
2. Amtliche Postleitgrenzen laufen **durch Dörfer**. Eine Grenze würde Nachbarn trennen, und das
   widerspricht dem Zweck (P3). Wer in Hilfarth wohnt, den Ortstreffpunkt von Orsbeck liest und in Wassenberg
   einkauft, darf nicht an einer Grenze hängen bleiben.
3. Exakte Postleitflächen sind mit geonames **nicht** zu haben — sie bräuchten ein anderes Werk mit
   Flächendaten. Ein Umkreis erreicht dasselbe Ziel ohne diese Abhängigkeit. `[OFF]`

**Also:** je Ort ein Anker und ein **Umkreis in Kilometern**. Vorgeschlagen wird ein Standardwert
(Ordentlichkeit vor Genauigkeit: ein fester Standard, je Ort änderbar) und eine **Nachbarort-Liste**,
die beim Import aus dem Katalog berechnet wird („Orte in der Nähe"). `[VOR]`

**Systemeinstellung (MYS-13-08, `[ENT]` E-MYS-196):** Der angezeigte Nachbarschaftsradius ist
`MeetYourStreet:Nachbarschaft:RadiusM` (ganze Zahl in Metern, Vorgabe **8000**, erlaubt **1000–50000**;
ungültiger Wert verweigert den Start). Er schneidet `GET /orte/{id}/nachbarn` ab und steht additiv in
`GET /api/mys/v1/meta` als `nachbarschaft.radiusM`; kein Konto-Radius.

### 4.3 Die Postleitzahl ist keine Identität `[VOR]`

Übernommen aus dem Nachbarprojekt: **die Postleitzahl ordnet zu, sie identifiziert nichts.** Der Grund
ist praktisch, nicht theoretisch:

- **Eine PLZ, mehrere Orte** — der Normalfall. Der Ortstreffpunkt gehört dann allen gemeinsam.
- **Ein Ort, mehrere PLZ** — ebenfalls häufig.
- **PLZ-Formate sind Ländersache** — Deutschland 5 Ziffern, Österreich und die Schweiz 4, die
  Niederlande Buchstaben und Ziffern. Die PLZ ist deshalb **Text**, kein Zahlenfeld. `[VOR]`
- **Identität trägt die Adresse des Ortstreffpunkts** (§ 5.3). Angezeigt wird die PLZ, gefunden wird über die
  Adresse — dieselbe Trennung wie beim RWI zwischen Kennung und Anzeige.

---

### 4.4 Der Weg: Kreis Heinsberg → Europa → weltweit `[ENT]`

**Startregion für Inhalt und Werbung ist der Kreis Heinsberg** — aber der **Katalog** deckt von Anfang
an ganz Deutschland ab, damit ein Umzug niemanden aussperrt. Später Europa, danach weltweit, **soweit
geonames es trägt**.

**Was das für den Ortskatalog sofort bedeutet** (drei Punkte, die nichts kosten, aber später eine
Wanderung des Bestands ersparen):

1. **geonames liefert Postleitzahlen je Land** (eigene Dateien), nicht in einer weltweiten Liste. Der
   Zugang zum Ort ist deshalb **Land + Postleitzahl** — die Postleitzahl allein ist kein Schlüssel.
2. **Nicht jedes Land hat Postleitzahlen** (es sind rund 80 von etwa 250). Deshalb darf der Begriff
   **„Ort" nicht an der Postleitzahl hängen**: der Ort trägt eine **eigene Kennung**, `land` + `plz`
   sind **ein** Zugang dazu. Für die weltweite Stufe wird die **geonames-Kennung** als zweiter Zugang
   mitgeführt (sie verbindet Ort, Verwaltung und Verwandtschaft über Ländergrenzen hinweg).
3. **„Ort" ist nicht „Postleitzahl".** Wer die beiden gleichsetzt, muss den Bestand umbauen, sobald der
   erste Ort ohne Postleitzahl dazukommt.

**Was das heute *nicht* kostet:** keine einzige Funktion. Zwei Spalten mehr im Katalog und die
Disziplin, die beiden Begriffe auseinanderzuhalten. `[OFF]` (E18, E20)

**Verwaltungscodes** werden über eine **versionierte, länderspezifische Datendatei** vereinheitlicht;
es gibt **keine fest programmierten Zuordnungen**. Unbekannte Codes bleiben überprüfbar offen
(ORT-09, `datastructure.md`).

**Die Quelldatei wird mitgeliefert, nicht nachgeladen** (P5 — kein fremder Server), mit
**Prüfsumme** und Nennung: *Geodaten: geonames.org, CC BY 4.0*.

---

## 5. Die Daten

### 5.1 Wo die Wahrheit steht `[ENT]`/`[VOR]`

Entschieden ist die **Vorgabe** `[ENT]`: *„analog zum RWI gibt es einen single-point-of-truth für das
Datenbankschema **und das UI** im Projekt mit den gleichen strengen Regeln"*. Vorgeschlagen ist die
Ausgestaltung `[VOR]` — und der RWI hat für seinen Bauplan eine Strukturdatei, für seine Oberfläche
aber keine; mys braucht beides:

| Datei | Rolle | Rang |
|---|---|---|
| **`datastructure.md`** | **Definition** der mys-Datenbank (Konto, Orte, Inhalte, Privates) | höchster Rang für Daten |
| **`uistructure.md`** | **Definition der Oberfläche** (Ansichten, Zustände, Bausteine, Bindungen) | höchster Rang für die Oberfläche |
| **`abbildung-rwi.md`** | wie mys-Fachbegriffe auf die neun RWI-Klassen **abgebildet** werden | erklärt, definiert nicht — der RWI-Vertrag bleibt beim RWI |
| `db/mys-schema.sql` | ausführbare Form von `datastructure.md`, darf nie abweichen | daraus abgeleitet |
| `docs/…` | Begründungen, Betrieb, Messwerte | erklärt |
| **`README.md`** (diese Datei) | **der Auftrag** — Umfang und Grundsätze | oberste Instanz für den Umfang |

**Die Regel V0 des RWI gilt hier wortgleich, zweimal:**

> **Vor jeder Änderung prüfen, ob sie die Datenstruktur berührt. Berührt sie sie, bekommt
> `datastructure.md` als erstes den Nachtrag — vor SQL, Migration und Code.** Dasselbe für die
> Oberfläche mit `uistructure.md`: **vor** der Vorlage, **vor** dem Stil. `[VOR]`

**Und die Gegenprobe in beide Richtungen:** kein Feld im SQL, das in `datastructure.md` fehlt — und
keines in der Strukturdatei, das im SQL fehlt. Dasselbe zwischen `uistructure.md` und den Vorlagen.

**Eine Sache wird hier ausdrücklich *nicht* getan:** das **RWI-Schema wird nicht in mys wiederholt**
und mys spielt es auch nicht ein. mys ist Verbraucher des RWI, nicht dessen Betreiber. Sonst gäbe es
zwei Orte für dieselbe Struktur — genau das, was dieses Vorgehen verhindern soll. `[VOR]`

### 5.2 Was mys selbst hält — Umriss `[VOR]`

**Nur der Umriss steht hier.** Die Feldlisten entstehen in `datastructure.md`, nicht im Pflichtenheft —
sonst gibt es zwei Orte für die Struktur.

| Tabelle (Vorschlag) | Zweck |
|---|---|
| `konto` | Konto: Betriebsart, E-Mail (bei externen Konten optional), Anzeigename, Passwort-Hash (nur eigenständig), Ort (`ort_id`), Zustand |
| `konto_bestaetigung` | laufende Bestätigungen (E-Mail, Passwort-Reset, Ortszugehörigkeit an `ort_id`; Weg, Frist, Kennzeichen) |
| `sitzung` | angemeldete Sitzungen je Gerät (mehrere Geräte, gezieltes Abmelden) |
| `rolle` | Rollen (z. B. Moderator, Hüter, Betreiber) |
| `konto_rolle` | Zuordnung Konto ↔ Rolle mit Gültigkeit |
| `konto_extern` | externe Kennung für die Einbindung in fremde Benutzerverwaltungen |
| `ort` | der Ortskatalog aus geonames: eigene Kennung, Land, Ortsname, Verwaltung, Anker, Zelle, Umkreis, Quelle |
| `ort_plz` | Zuordnung Ort ↔ Postleitzahl (n:m), mehrere Orte je PLZ und mehrere PLZ je Ort |
| `ort_nachbar` | „Orte in der Nähe" (aus dem Katalog abgeleitet, geografisch begrenzt) |
| `ort_quelle` | stabile Quellenzuordnung (Quelle + Quellschlüssel → Ort) für wiederholbare Importe und Quellenwechsel |
| `beitrag` | öffentlicher Beitrag: stabile Kennung, Text, Verfasser (nur mys), Ort, Art, Zustand, **Elternbeitrag**, RWI-Kennung, Veröffentlichungszeit, Terminzeit, Zeitzone |
| `hilfegesuch` | Stand des Gesuchs (`gesucht`, `hilfe_gefunden`, `erledigt`), Bezug zum Beitrag; keine öffentliche Nennung der helfenden Person |
| `termin` | Ortskalender: Beginn, Ende, Ort, Zeitzone, Absage, Sichtbarkeit; getrennt davon die interne Terminabstimmung (späterer Teil) |
| `kontaktanfrage` | Kontaktanfrage mit Bezug, Zustand und ohne freien Nachrichtentext; nur in mys |
| `gespraech` | Einzel- oder Gruppengespräch; Teilnehmer mit Gültigkeit; nur in mys |
| `nachricht` | Nachricht mit fortlaufender Sequenz; lückenloses Nachladen; nur in mys |
| `initiative` | Initiative: eigene Kennung, Ursprungsbeitrag, Titel, Ziel, Leitung, Mitgliedschaft, Abschluss, optionaler Ergebnisbeitrag; Zusage ist kein Beitritt |
| `zusage` | Teilnahmezusagen; Zusage ist kein Beitritt |
| `terminwahl` | interne Terminwahl mit Vorschlägen und Stimmen; getrennte Freigabe eines öffentlichen Termins ohne interne Angaben |
| `meldung` | vertrauliche Meldungen; nur Berechtigte |
| `sperre` | Blockierungen; wirken sofort gegen neue Anfragen, Einladungen und direkte Nachrichten |
| `moderationsentscheidung` | protokollierte Moderationsentscheidungen; nur Berechtigte |
| Gespräche | Kontaktanfragen, Zustimmung/Ablehnung/Rücknahme, Einzel- und Gruppengespräche, Nachrichten mit Sequenz; nur in mys |
| Schutz | Vertrauliche Meldungen, Sperren, Moderationsentscheidungen; keine Lesebestätigung, keine Anwesenheitsüberwachung |

**Grenze zum RWI:** Nur öffentliche Aushänge, ausdrücklich veröffentlichte Termine und Ergebnisbeiträge
erhalten Indexkarten. Die öffentliche Einladung bleibt der ursprüngliche Aushang. Interne Räume,
Mitgliedschaften, Anfragen, Stimmen, Zusagen, Aufgaben und Treffpunkte geschlossener Gruppen erhalten
keine Karte. Verknüpfungen innerhalb von mys verwenden eigene stabile Kennungen, nicht die wechselnden
RWI-Kennungen (§ 5.6).

**Zwei Vereinfachungen, die bewusst so gewählt sind:**

1. **Eine Antwort ist ein Beitrag mit einem Elternbeitrag.** Dieselbe Tabelle, kein zweiter Begriff,
   kein Sonderfall. Ein Baum entsteht daraus von allein. `[VOR]`
2. **Der Zustand eines Beitrags ist ein Wert, keine gelöschte Zeile** — sichtbar, wartbar, prüfbar.

### 5.3 Die Abbildung auf das RWI — Vorschlag `[VOR]`

| mys-Begriff | RWI (Klasse/Feld) | Wert bei mys |
|---|---|---|
| öffentlicher Beitrag | `RWI.url` | **Permalink** der Beitragsseite (unveränderlich) |
| | `RWI.guid` | **UUIDv5** der Adresse — von mys mit `ItKuemmerer.Rwi.Core` berechnet |
| | `Time.von`, `Time.bis` | gewöhnlicher Aushang: Veröffentlichung als Zeitpunkt; öffentlicher Termin: tatsächlicher Beginn und Ende in UTC. Veröffentlichungszeit bleibt in mys separat erhalten |
| | `Location.lat/lon` | **Anker des Ortes** aus dem Katalog |
| | `ObjectType` | die **Art** (Pflicht bei mys, im RWI optional) |
| | `ObjectRelation.vorgaenger` | der Elternbeitrag einer Antwort |
| | `MetaData.meta_owner` | **keine personenbezogene Benutzerkennung** (E30); Verfasserzuordnung ausschließlich in mys. Technische Instanzkennung nur, falls der bestehende RWI-Vertrag sie verlangt |
| | `MetaData.meta_erstellt` | Zeitpunkt der Karte |
| Löschen eines Beitrags | `DELETE /api/v1/rwi/{guid}` | **widerrufen** (Karte verschwindet aus Suchen) **und** Text sowie Verfasserzuordnung in mys löschen; die Karte trägt keine personenbezogene Kennung (E30) |
| ein Thema (Stufe 1) | — | **entfällt** (Betreiberentscheidung 31.12.2026, E-MYS-139) |
| ein Thema (Stufe 2) | kein zusätzlicher RWI-Schreibweg | Öffentliche Beiträge bleiben einzeln auffindbar. Themen abonnieren und Beiträge bündeln übernimmt mys. |
| ein Ort | — | **kein RWI-Objekt**: der Ort ist ein Anker und eine Ansicht, kein Aushang |
| private Nachricht | — | **kein RWI-Objekt**: der Inhalt der Unterhaltung bleibt in mys; die **Beziehungen** (Gesprächsteilnehmer, Kontakt, Sperre) gehen als geschlossene RWI-Verhältnisse zwischen pseudonymen Knoten hinaus (E-MYS-178; abgelöst E-MYS-151) |

**Der Permalink ist der wichtigste Punkt in dieser Tabelle.** Weil die Kennung aus der Adresse
berechnet wird, ist **das Modell an keine Domain gebunden, aber die Kennung eines Objekts an die
Adresse seiner Instanz** (§ 3.6). Die Heimatadresse ist deshalb eine **Einstellung**, steht in keinem
Code und in keinem Schema, und wird **vor dem ersten Beitrag** der Instanz gesetzt (Regeln A1–A4).

### 5.4 Was mys vom RWI braucht — und was der Vertrag heute nicht hergibt `[VOR]`

Das ist der Ertrag der ersten echten Anwendung: **was sie nicht aufrufen kann, ist nicht fertig.**
Geprüft gegen `docs/02-api-vertrag.md` (Stand 17.12.2026):

| Bedarf | Stand im RWI-Vertrag | Wirkung |
|---|---|---|
| Beitrag anlegen/ergänzen (`PUT /api/v1/rwi` mit Adresse, Zeit, Ort, Art, Vorgänger; Eigner nur als technische Instanzkennung, falls der Vertrag sie verlangt) | **vorhanden** | keine personenbezogene Benutzerkennung im RWI (E30) |
| Beitrag lesen, über die Adresse auflösen (`/rwi/{guid}`, `/rwi/by-url`) | **vorhanden** | — |
| Ortstreffpunkt eines Ortes (`GET /api/v1/feed` mit Anker, Umkreis, Zeitfenster, Art, Anzahl) | **vorhanden** | trägt den Ortstreffpunkt vollständig; bei RWI-Ausfall bleiben bekannte Ortsbeiträge über die mys-Datenbank lesbar (M01) |
| „Was läuft gerade?“ (`GET /api/v1/now`) | **vorhanden** | Momentaufnahme. Für M17 und M35 den Zeitraum des Ortskalenders in mys abfragen, nicht nur den aktuellen Zeitpunkt. |
| Arten lesen (`GET /api/v1/types`) | **vorhanden** (nur lesen) | **die Arten selbst müssen im RWI als Startinhalt stehen** — sonst kann mys sie nicht zuordnen |
| Beitrag widerrufen (`DELETE /api/v1/rwi/{guid}`) | **vorhanden** | — |
| **Inhaltstext im Feed** | **fehlt — mit Absicht** | **kein Mangel:** der RWI ist eine Kartei. mys holt die Texte aus der eigenen Ablage, verknüpft über die Kennung |
| Gruppen lesen und Mitgliedschaften schreiben | nicht benötigt | mys führt die Gruppen selbst und prüft bei jedem Zugriff die aktuelle Mitgliedschaft. Fremde Mitgliedschaften werden **nie** ins RWI gespiegelt. |
| **Zugangsschutz der Schreibwege** | **offen** (O3 des RWI) | **die schärfste offene Stelle** — siehe unten |

**Die offene Stelle, die vor dem ersten öffentlichen Betrieb geklärt sein muss** `[OFF]`:
Der RWI-Vertrag v1 hat **keine Anmeldung** und damit einen **offenen Schreibweg**. Für mys ist das
beherrschbar, **weil nur der mys-Dienst schreibt** — aber nur solange der RWI **nicht** frei erreichbar
ist. Daraus folgen drei Bedingungen, die in die Betriebsdokumentation gehören:

1. Der RWI wird **nicht** ins offene Netz gestellt, sondern nur für den mys-Dienst erreichbar gebunden.
2. Der RWI erlaubt **kein CORS** (der Browser spricht ihn nie an).
3. **Vor** dem ersten öffentlichen Betrieb ist die RWI-Entscheidung O3 zu treffen. Bis dahin ist mys
   nur lokal oder im Tailnet zu betreiben.

**Erfreuliches Ergebnis der Prüfung:** **Stufe 1 kommt mit dem heutigen RWI-Vertrag aus.** Es wird
nichts am RWI geändert, um anzufangen — und genau deshalb ist mys ein tauglicher erster Verbraucher:
Er deckt auf, was fehlt, statt es zu umgehen.

#### Fortschreibung auf den RWI-Vertrag 2.5 `[ENT]`

Die Tabelle oben stammt aus `MYS-11-01` (vor `RWI-11-2/11-3`). Der **jetzige RWI-Vertrag 2.5**
(E-MYS-145, fortgeschrieben) liefert für die Abbildung der Beziehungen (E-MYS-140/141/178):

- **Schema:** `meta.schema` 2.5, **23 Bezugsarten** (`verfasser`, `thema`, `kontakt` symmetrisch,
  `blockiert` u. a.).
- **Anwendungsinterne Knoten:** `quelle` + `schluessel` (UUIDv5 mit Präfix `anwendung:`), Welt
  `sichtbarkeit = geschlossen` **oder** `oeffentlich` (Z13: interne Knoten dürfen öffentlich sein);
  nur Knoten mit `quelle` + `schluessel` sind bekannt.
- **Verhältnisse:** `relation_art`-Katalog (`GET /api/v1/relation-arten`), `PUT/DELETE
  /api/v1/relations/{guid}`, `GET /api/v1/relations/{guid}` mit `ordnung=ab`, `seitPosition`,
  `gesamt`, `hatMehr`, `GET /api/v1/relations?rwi=…`.
- **Mitglieder:** **`POST/DELETE /api/v1/relations/{guid}/mitglieder`** — einzelnes Anhängen und
  Austragen, idempotent, Position `MAX+10`.
- **Knotenabruf:** `verbindungen`/`verbindungen_oeffentlich` im Knotenabruf.
- **Schlüssel:** `X-Rwi-Schluessel` (`Rwi:Dienstschluessel`) weist den Dienst aus; `PUT` mit `quelle`
  nur mit `X-Rwi-Schluessel` (sonst `401`).

Fundstellen im RWI: `datastructure.md` Fassungszeile 2.5 und Z13, `docs/02-api-vertrag.md`
(`X-Rwi-Schluessel`). Unbelegtes ist als Vorschlag zu behandeln.

**Was jetzt noch fehlt** `[OFF]`: ein **Schlüssel je Anwendung** (heute ein gemeinsamer
Dienstschlüssel). Bis dahin gilt die Bedingung aus § 5.4: der RWI bleibt nur für den mys-Dienst
erreichbar, kein CORS, kein offenes Netz.

### 5.5 Zusicherungen (Vorschlag) `[VOR]`

| Nr. | Zusicherung | Beleg |
|---|---|---|
| **ZM1** | Zu jedem öffentlichen Beitrag existiert eine Indexkarte; `guid` ist **immer** die UUIDv5 der Adresse. | Prüffall: mys rechnet dieselbe Kennung wie `GET /api/v1/rwi/by-url` |
| **ZM2** | Reihenfolge **sichern, indexieren, veröffentlichen** (E29). Ein Inhalt ohne Karte wird vom Abgleichlauf nachgetragen. Die Unsichtbarkeit noch nicht veröffentlichter Beiträge gewährleistet **mys**; der RWI wird nicht als Garant dafür vorausgesetzt. Wiederholungen erzeugen keine Duplikate. | Prüffall: Abbruch nach Indexierung vor Veröffentlichung; mys zeigt den unveröffentlichten Beitrag nicht an, unabhängig vom RWI-Zustand; Wiederanlauf veröffentlicht einmal oder widerruft die Karte; Betrieb ohne RWI, danach Abgleich, danach auffindbar |
| **ZM3** | Zu jedem öffentlichen Beitrag gehören **Ort, Zeit und Art**. mys macht sich Pflicht, was der RWI offenlässt. | Prüffall: Absenden ohne Art wird abgewiesen |
| **ZM4** | Ein privater Inhalt hat **nie** eine öffentliche Kennung und **nie** eine Indexkarte. | Prüffall: Abfrage der privaten Tabelle fördert keine Kennung zutage |
| **ZM5** | Löschen eines Beitrags heißt **widerrufen** (RWI, Z10) **und** **Text sowie Verfasserzuordnung entfernen** (mys). Die RWI-Karte trägt keine personenbezogene Benutzerkennung (E30). | Prüffall: Beitrag ist aus dem Feed weg, der Personenbezug ist aus mys gelöscht, die Karte enthält keine Kontokennung |
| **ZM6** | Eine Adresse enthält **keine Personennamen**; die Indexkarte enthält **keine personenbezogene Benutzerkennung** (E30). | Prüffall: Adressen von 100 Beiträgen enthalten keinen Anzeigenamen; Kartenabfrage liefert keine Kontokennung |
| **ZM7** | Der Anzeigename ist änderbar, die Kennung des Kontos nicht. | Prüffall: Namensänderung lässt alle Beiträge auffindbar |
| **ZM8** | **Keine Anwendungsadresse in Code, Schema, Startinhalt und Vorlage**, **kein Ersatzwert** für die Heimatadresse (§ 3.6, A1/A2/A5); Prüfungen benutzen `mys.test`. | Suche über den gebauten Stand; Start ohne Heimatadresse bricht ab |
| **ZM9** | Ein **Umzugslauf** trägt alle Kennungen einer Instanz auf eine neue Heimatadresse nach. | Prüffall: kleine Datenmenge, Adresse tauschen, jede Kennung nachrechnen |

**ZM6 hat einen ernsten Hintergrund.** Der RWI widerruft, statt zu löschen — die **leere Fundstelle**
bleibt lesbar. Das ist für einen Ortstreffpunkt richtig und für die Datensparsamkeit unschädlich, **solange
die Adresse selbst keine Personendaten trägt**. Ein Anzeigename in der Adresse wäre eine dauerhafte
Veröffentlichung, die sich nicht zurücknehmen lässt. Deshalb: **Adressen tragen Zufallskennzeichen,
keine Namen.**

---

### 5.6 Der Umzugslauf — wenn eine Instanz die Adresse wechselt `[ENT]`

**Entschieden (E22):** Es wird **nichts am RWI geändert**. Muss eine **bestehende** Instanz unter eine
andere Adresse ziehen, gibt es dafür einen **Umzugslauf** — nicht eine domainfreie Kennung.

**Ablauf, in dieser Reihenfolge:**

| Schritt | Was geschieht | Warum in dieser Reihenfolge |
|---|---|---|
| 1 | **Schreibsperre** für die Instanz (keine neuen Beiträge) | der Bestand muss stillhalten, sonst entstehen Lücken |
| 2 | **Neue Heimatadresse** setzen | ab hier entstehen neue Adressen und neue Kennungen |
| 3 | Für jedes öffentliche Objekt die **neue Karte anlegen** (`PUT /api/v1/rwi`) | Karte anlegen, bevor die neue Adresse veröffentlicht wird (E29) |
| 4 | Danach die **alte Karte widerrufen** (`DELETE`) | erst nach der neuen, sonst ist das Objekt kurzzeitig unauffindbar |
| 5 | Die **Kennung in mys umschreiben** | die eigene Ablage folgt der Karte |
| 6 | **Kontrolle:** Anzahl der Karten vorher = nachher, jede neue Kennung nachgerechnet | Prüffall ZM9 |

**Was der Umzug *nicht* anfassen muss — und das ist der Gewinn der Trennung (P1):** **Konten und private
Nachrichten haben keine aus einer Adresse abgeleitete Kennung.** Sie überstehen den Umzug unbeschadet.
Umgezogen wird **nur, was öffentlich ist**.

**Was der Umzug nicht heilen kann:** Verweise von außen — geteilte Links, Suchmaschinen, ein Ausdruck
am Laternenpfahl — zeigen auf die **alten** Adressen. `[ENT]` Abhilfe: eine **Weiterleitungstabelle**,
die der Umzugslauf mitschreibt (alte Adresse → neue Kennung), und die der Dienst eine Zeit lang
bedient (301 auf die neue Adresse, E-MYS-115). Ohne sie laufen alte Verweise ins Leere; der Inhalt ist über die neue Adresse weiterhin da.

**Zugehöriges Werkzeug:** `tools/Mys.Umzug/` — wie `tools/Mys.Ortskatalog/` ein **eigener Aufruf** und
**kein** Startvorgang (dieselbe Haltung wie RWI-V9: kein zweiter Weg zur Datenhaltung). `[VOR]`

---

## 6. Die Oberfläche

### 6.1 Die Regeln der Oberfläche `[VOR]`

Entsprechung zu den nicht verhandelbaren Regeln des RWI — mit **U0** als Gegenstück zu V0. **U0 selbst
ist `[ENT]`** (Vorgabe des Auftraggebers: ein Ort der Wahrheit auch für die Oberfläche); die übrigen
Regeln sind Vorschlag:

| Nr. | Regel | Warum |
|---|---|---|
| **U0** | **`uistructure.md` ist der einzige Ort der Wahrheit für die Oberfläche.** Vor jeder Änderung prüfen: berührt sie die Oberfläche? Wenn ja, bekommt `uistructure.md` **als erstes** den Nachtrag — vor der Vorlage, vor dem Stil. | Sonst gibt es zwei Oberflächen: die geplante und die gebaute. |
| U1 | **Nur Bootstrap-Klassen und die Bausteine aus `uistructure.md`.** Kein eigenes Farb- und Formensystem, **keine Farbwerte** und **keine Stilangaben** in der Vorlage. | Ein zweites Gestaltungssystem ist ein zweites Projekt. |
| U2 | **Keine Fachlogik im Browser.** Der Browser **zeigt** und **schickt**; jede Regel steht im Dienst. | Nur so kann Stufe 3 (mobile Anwendung) dieselben Regeln benutzen. |
| U3 | **Kein Zugriff auf das Dokumentenmodell**, und Nutzertexte **nie** als Auszeichnung einsetzen (Alpine-Bindung statt eingefügtes HTML). | Fremder Text im Beitrag ist die häufigste Angriffsstelle eines Ortstreffpunkts. |
| U4 | **Jede Ansicht hat vier Zustände:** leer, lädt, Fehler, gefüllt — alle vier in `uistructure.md` beschrieben. | Ein leerer Bildschirm ist der häufigste Fehler und der schlimmste für diese Zielgruppe. |
| U5 | **Hell und Dunkel** über das Bootstrap-Thema; die Wahl bleibt erhalten. Kein zweites Farbenspiel. | Wunsch des Auftraggebers, mit den vorhandenen Mitteln. |
| U6 | **Deutsch in der Oberfläche** (einfache Sprache), Bezeichner im Code englisch. | Wie beim RWI — und P6. |
| U7 | **Bibliotheken örtlich** unter `lib/`, mit **Fassung und Prüfsumme** in `uistructure.md`. | Kein fremder Server (P5), und nachvollziehbar, was läuft. |
| U8 | **Kein sozialer Druck in der Oberfläche:** keine Lesebestätigung, kein „schreibt gerade", kein „zuletzt online", keine Zahl, die zu einer Handlung drängt. | Grundsatz P5, hier eingelöst. |
| U9 | **Ohne Maus bedienbar**, Grundschrift nicht kleiner als 16 px, Ziele nicht kleiner als 44 px, Kontrast nach WCAG AA, nichts nur bei Berührung mit der Maus sichtbar. | P6 — und die Zielgruppe. |

### 6.2 Die Ansichten — Vorschlag `[VOR]`

| | Ansicht | Zweck | Stufe |
|---|---|---|---|
| A1 | **Ankommen** (Anmelden, Konto anlegen, bestätigen) | Zugang in wenigen Feldern | 1 |
| A2 | **Meine Nachbarschaft** (Startseite) | Ortstreffpunkt des Heim-Ortes, Filter nach Art, Orte in der Nähe | 1 |
| A3 | **Beitrag** | ein Aushang mit seinen Antworten, feste Adresse zum Teilen | 1 |
| A4 | **Aushang schreiben** | Text, optional Art, optional Ort, optional Zeit — mehr nicht (`[ENT]` E-MYS-139) | 1 |
| A5 | **Fremder Ort** | hineinschauen, deutlich sichtbar als Gast | 1 |
| A6 | **Mein Konto** | Anzeigename, Ort, Erscheinungsbild, Abmelden, Löschung | 1 |
| A7 | **Thema** | **entfällt** (Betreiberentscheidung 31.12.2026, E-MYS-139); in Stufe 2 ggf. mit eigener Adresse und „verfolgen" | — |
| A8 | **Gespräche** | Anfragen, Einzelgespräche und Gruppen mit klarer Anzeige des Empfängerkreises | 1 |
| A9 | **Moderation** | vertraulicher Meldeeingang, Entscheidung und Begründung; nur für Berechtigte | 1 |
| A10 | **Initiative** | öffentliche Einladung und Ergebnis; getrennt davon interne Absprachen und Terminwahl | 1 |
| A11 | **Kalender** | Termine als Tagesliste, keine komplizierte Monatsansicht auf dem Telefon | 1 |

### 6.3 Fünf Wege durch denselben Ort

| Bereich | Was ich dort tun kann | Einstieg |
|---|---|---|
| **Meine Nachbarschaft** | Neuigkeiten lesen, fragen, warnen, Ort wechseln | A2, Startseite |
| **Nachbarschaftshilfe** | „Ich suche“ oder „Ich biete“ wählen; offene Gesuche zuerst | A2 mit Filter, kein zweiter Bestand |
| **Gemeinsam aktiv** | „Wer hat Lust auf …?“ veröffentlichen, Initiativen entdecken oder fortsetzen | A2 mit Filter, A10 |
| **Veranstaltungen** | Heute, Wochenende oder Zeitraum wählen; kostenlose Angebote finden | A11 |
| **Gespräche** | Anfragen beantworten und Absprachen wiederfinden | A8 |

Der gewählte Ort bleibt beim Wechsel zwischen den öffentlichen Bereichen erhalten. Gespräche
gehören zum Konto. Ein gemeinsamer Knopf **„Schreiben“** öffnet A4 mit passender Vorauswahl.
Je Aushang steht neben „Antworten“ nur eine passende Hauptaktion, etwa „Ich helfe“ oder
„Ich mache mit“. „Weiterempfehlen“ kopiert nur den öffentlichen Verweis. „Ich weiß etwas dazu“
öffnet eine Antwort, „Danke“ bleibt eine persönliche Rückmeldung ohne öffentlichen Zähler.
Vor dem Senden steht ausdrücklich **„Öffentlich für alle“**, **„Nur für Mitglieder“** oder der
Name des Gegenübers. Beim Wechsel des Empfängerkreises wird kein fremder Text übernommen.

---

## 7. Das Pflichtenheft

**Prio:** **M** = Muss (ohne dies ist die Stufe nicht abnahmefähig) · **S** = Soll · **K** = Kann.
**Stufe:** 1 = Browser mit Hilfe und Initiativen, 2 = Ausbau, 3 = mobil und Einbau.
Die Nummern bleiben bei einem Stufenwechsel erhalten. Maßgeblich ist die Überschrift, nicht die Nummer.

### 7.1 Nicht-funktionale Anforderungen

| Nr. | Anforderung | Ziel / Beleg |
|---|---|---|
| NFA-01 | **Antwortzeit Ortstreffpunkt** | ≤ 300 ms im mys-Anteil bei 1.000 Beiträgen eines Ortes; RWI-Aufruf ≤ 150 ms. Messlauf, Spanne berichten |
| NFA-02 | **Ausbaustufe** | 200 gleichzeitige Leser, 20 Beitragseingänge je Sekunde. Belegt (WP-08g; `docs/08-abnahmeprotokoll.md` § 1) |
| NFA-03 | **Erste Anzeige** | ≤ 1 s, ≤ 200 KB ausgeliefert (ohne Bilder), auf einer langsamen Leitung. Ausgeliefert = auf der Leitung; komprimiert gemessen ([ENT] E-MYS-109) |
| NFA-04 | **Keine fremden Server** | Kein Aufruf an einen Dritten: kein CDN, keine fremde Schriftart, keine Statistik, kein Zählpixel. Prüfbar: Netzwerkliste beim Laden ist leer bis auf die eigene Adresse |
| NFA-05 | **Bedienbarkeit** | Tastatur, Kontrast AA, ≥ 16 px, Ziele ≥ 44 px, keine Maus-Abhängigkeit; Abnahme mit einer Person ohne Chat-Erfahrung. Kontrast AA gemessen und gehalten ([ENT] E-MYS-121, E-MYS-122; `docs/wp-08j-kontrast.md`, `docs/wp-08k-kontrast-behebung.md`, `tests/Mys.Tests/KontrastTests.cs`) |
| NFA-06 | **Bibliotheken** | örtlich, Fassung und Prüfsumme in `uistructure.md` vermerkt |
| NFA-07 | **Datensparsamkeit** | Pflicht sind **nur** E-Mail (bei eigenständiger Benutzerverwaltung), Anzeigename und Ort (Land + PLZ oder Ortssuche; auch Länder ohne PLZ). Bei externer Wirtsverwaltung ist die E-Mail optional; die Identität liegt bei der Wirtsverwaltung. Keine Weitergabe, keine Auswertung, Auskunft und Löschung auf Verlangen |
| NFA-08 | **Keine Geheimnisse im Repo** | keine Zugangsdaten, keine `.env`; Vorlage `.env.example` eingecheckt |
| NFA-09 | **Fehler** | immer eine verständliche Meldung mit Vorschlag; **nie** ein leerer Bildschirm |
| NFA-10 | **Sprache** | Oberfläche Deutsch in einfacher Sprache; Bezeichner und Befehle englisch |
| NFA-11 | **Fremdbetrieb** | Eine Installation nach `docs/06-betrieb-fuer-fremde.md` gelingt **ohne Rückfrage**: Ortskatalog einlesen, Heimatadresse setzen, Betreiberangaben setzen, starten. Das ausgelieferte Programm enthält **keine** Angabe über uns (§ 3.7, O1/O2) |

### 7.2 Stufe 1 — Browser-Anwendung

| Nr. | Prio | Funktion | Akzeptanzkriterium (prüfbar) |
|---|---|---|---|
| M01 | M | **Zustand im Kopf**: mys und RWI | Aus `GET /api/mys/v1/meta` ist ablesbar, ob beide erreichbar sind; ist das RWI weg, steht ein **Hinweis** da und **bekannte Ortsbeiträge bleiben über die mys-Datenbank lesbar**; eine vollständige Umkreissuche wird nicht vorgetäuscht. RWI-Ausfall ist weder SignalR- noch Netzausfall. |
| M02 | M | **Konto anlegen** | Bei eigenständiger Benutzerverwaltung: E-Mail, Passwort (zweimal), Anzeigename, Ort (Land + PLZ oder Ortssuche; auch Länder ohne PLZ). Bei externer Wirtsverwaltung keine E-Mail-Pflicht und keine zweite Registrierung. Doppelte E-Mail wird **abgewiesen** mit Meldung; ohne Ortswahl **kein** Abschluss |
| M03 | M | **Ort bestätigen** | Vor der Bestätigung: Lesen ja, Schreiben nein — der Zustand ist im Kopf sichtbar. Die Bestätigung ist an die `ort_id` gebunden; ein Wohnortwechsel macht sie ungültig. Weg nach E6 |
| M04 | M | **Anmelden, Abmelden, angemeldet bleiben** | Nach dem Neuladen ist die Anmeldung noch da; nach Abmelden sofort weg |
| M05 | M | **Meine Nachbarschaft** | Ortstreffpunkt des Heim-Ortes, **neueste zuerst**; je Zeile Art, Zeit, Anzeigename, Textanfang; „Ältere laden" funktioniert ohne Doppeleinträge |
| M06 | M | **Aushang schreiben** | Text (10–2.000 Zeichen); Art optional (Standard `nicht_bestimmt`), optional Ortsangabe und Zeit (`[ENT]` E-MYS-139); Ort = Anker des gewählten Ortes. Der Beitrag wird zuerst dauerhaft in mys gesichert, dann indexiert, anschließend veröffentlicht; Wiederholungen erzeugen keine Duplikate (E29). Nach dem Absenden steht der Beitrag **oben** |
| M07 | M | **Beitrag lesen** | je Beitrag eine **eigene Adresse** (Permalink), mit Art, Ort, Zeit (soweit angegeben), Anzeigename, Text |
| M08 | M | **Antworten** | Antwort hängt am Beitrag, erscheint in dessen Verlauf, chronologisch; eine Antwort auf eine Antwort ist möglich |
| M09 | M | **Eigenen Beitrag löschen** | Nach Bestätigung ist der Beitrag **sofort** aus dem Ortstreffpunkt verschwunden **und** Text sowie Verfasserzuordnung in mys gelöscht (ZM5); die RWI-Karte trägt keine personenbezogene Kennung (E30) |
| M10 | M | **In fremden Orten umsehen** | Ortssuche nach PLZ **oder** Ortsname; Treffer nennen Name, PLZ, Landkreis und Region, damit gleichnamige Orte unterscheidbar sind (E-MYS-125); der Ortstreffpunkt des fremden Ortes ist lesbar; es ist **deutlich sichtbar**, dass es nicht der eigene Ort ist; der Rückweg gelingt in **einem** Griff |
| M11 | M | **Orte in der Nähe** | Liste der Orte im Umkreis aus dem Katalog, ein Griff zum Wechseln |
| M12 | M | **Die Zeitachse** | Umschaltbar: heute / letzte 7 Tage / freier Zeitraum / älter. Die Liste bleibt **immer chronologisch**, neueste zuerst; ein leerer Zeitraum wird **erklärt** |
| M13 | M | **Der Art-Filter** | Mehrfachauswahl der Arten; leeres Ergebnis wird **erklärt**, nicht leer gelassen |
| M14 | — | **Die Themen** (leichte Form) | **entfällt** (Betreiberentscheidung 31.12.2026, E-MYS-139) |
| M15 | M | **Erscheinungsbild** | hell/dunkel umschaltbar, Wahl bleibt nach dem Neuladen |
| M16 | M | **Verständliche Meldungen** | Jeder Fehler (auch 400, 404, 409 des RWI) erscheint als Satz in einfacher Sprache mit Vorschlag; der technische Code steht **klein** darunter |
| M17 | M | **Heute im Ort** | Tagesübersicht aus M35 und aktuell gültigen Warnungen. Ein heute Abend beginnender Termin erscheint bereits morgens. „Jetzt“ allein genügt dafür nicht. |
| M18 | S | **Stichwortsuche** | Suche über die **eigene** Ablage (Text) innerhalb des gewählten Ortes und Zeitraums; der RWI hat keine Volltextsuche (§ 5.4) |
| M19 | S | **Kein sozialer Druck** | Prüflauf: die Oberfläche übermittelt **keine** Lesezeiten, kein „schreibt gerade", kein „zuletzt online" (U8) |
| M20 | S | **Bedienbarkeit** | Abnahme mit einer Person über 60 ohne Chat-Erfahrung: Konto, Aushang, Antwort ohne fremde Hilfe |
| M21 | M | **Naht für den Einbau** | Die Oberfläche liegt im Paket und wird vom Host ausgeliefert; Pfad und Abschnitt `MeetYourStreet:` sind einstellbar (§ 3.3) |

#### Schutz und Gespräche – vor der ersten öffentlichen Freigabe

| Nr. | Prio | Funktion | Akzeptanzkriterium |
|---|---|---|---|
| M23 | M | **Privater Kontakt** | Eine Anfrage zeigt Absender und Bezug, keinen freien Nachrichtentext. Erst nach Annahme können beide schreiben. Ablehnen, zurückziehen, beenden und löschen sind möglich. Nach Ablehnung keine erneute Anfrage zum selben Kontakt ohne Freigabe. Löschfristen für private Nachrichten bleiben offen (E25). |
| M25 | M | **Melden und blockieren** | Beiträge, Gruppenbeiträge, Nachrichten und Anfragen sind vertraulich meldbar. Blockieren wirkt sofort gegen neue Anfragen, Einladungen und direkte Nachrichten. Im gemeinsamen Raum werden Beiträge des blockierten Kontos für die blockierende Person ausgeblendet; auf die verbleibende gemeinsame Sichtbarkeit wird hingewiesen. |
| M26 | M | **Moderation** | Berechtigte sehen Meldung und gezielt beigefügten Inhalt, nicht das ganze private Gespräch. Sie können Inhalte ausblenden, Konten sperren und Entscheidungen begründen. Unberechtigte können weder Meldung noch meldende Person abrufen. |
| M27 | M | **Zutritt** | Gäste lesen nur öffentliche Inhalte. Schreiben und Mitmachen erfordern ein freigeschaltetes Konto. Auch ein bekannter Verweis öffnet kein fremdes Gespräch. |

#### Hilfe, Initiativen und Begegnungen

| Nr. | Prio | Funktion | Akzeptanzkriterium |
|---|---|---|---|
| M32 | M | **Ich mache mit** | Zusage und Rücknahme sind mit je einem Griff möglich. Doppelte Betätigung erzeugt keine zweite Zusage. Nur die Organisation sieht die Zusageliste. Eine Zusage allein öffnet weder Gruppe noch Privatgespräch. |
| M33 | M | **Initiative gründen** | Der Verfasser macht aus einem bestehenden Aushang eine Initiative. Titel und Ziel werden vorgeschlagen; der ursprüngliche Verweis und öffentliche Antworten bleiben erhalten. Interessierte erhalten eine Einladung. Weitere Nachbarn können selbst beitreten. Nur Mitglieder lesen und schreiben im Gruppenraum. Austritt beendet den Zugriff sofort. Die Leitung wird nur mit Zustimmung übertragen; andernfalls wird die Gruppe geschlossen. Löschfristen für Gruppeninhalte bleiben offen (E25). |
| M34 | M | **Nachbarschaftshilfe** | „Ich helfe“ sendet eine Kontaktanfrage nach M23. Nur die suchende Person stellt von **Gesucht** auf **Hilfe gefunden** und danach **Erledigt**. Nur „Gesucht“ erscheint in der offenen Liste. Bei Ausfall ist Wiederöffnen möglich. Keine öffentliche Nennung der helfenden Person. |
| M35 | M | **Ortskalender** | Nachbarn können auch für Vereine und Einrichtungen Termine mit Beginn, Ende, Ort und optional „kostenlos“ einstellen. Heute, Wochenende und Zeitraum berücksichtigen die Ortszeit und überlappende Termine. Nächster Beginn zuerst. Änderungen ersetzen den Eintrag; Absagen sind am alten Verweis sichtbar. |
| M36 | M | **Termin finden** | Die Leitung schlägt mindestens zwei Zeiten vor. Mitglieder markieren passende Zeiten und können ihre Auswahl ändern. Je Person und Zeit zählt nur eine Stimme. Nur die Gruppe sieht die Summen. Die Leitung bestätigt einen Termin, zunächst intern. Eine Veröffentlichung erfordert eine gesonderte Vorschau und Bestätigung ohne Namen oder Stimmen. |
| M37 | M | **Ergebnis und Abschluss** | Die Leitung kann einen eigenen öffentlichen Ergebnistext verfassen, eine Initiative abschließen oder weiterführen. Abgeschlossene Initiativen verschwinden aus „Mitmachen“, bleiben als Ergebnis auffindbar und nehmen keine neuen Mitglieder auf. Keine automatische Veröffentlichung interner Texte. |
| M38 | S | **Wer hat Lust auf …?** | Eine Vorlage für Spaziergang, Spieleabend oder gemeinsame Fahrt genügt. Mitmachen ist ohne Gruppenbildung möglich. Eine private Abholadresse gehört ins freigegebene Gespräch, nicht in den Aushang. |

#### Echtzeit und Installation – Stufe 1

| Nr. | Prio | Funktion | Akzeptanzkriterium |
|---|---|---|---|
| M43 | M | **SignalR** | Neue Nachricht im geöffneten Gespräch ohne Neuladen, Hinweis bei Ortsbeitrag, aktualisierter Termin und Abstimmungsstand. Kein Signal vor erfolgreicher Speicherung und Veröffentlichung (E29). T-01/02. |
| M44 | M | **Wiederanschluss** | Nach Unterbrechung und doppeltem Hinweis stimmt die Ansicht mit REST überein. Bei gestörtem Echtzeitkanal bleibt die Anwendung bedienbar. T-03/04. |
| M45 | M | **Rechtewechsel** | Nach Austritt, Sperre, Sitzungsende oder Kontowechsel keine unberechtigten Hinweise, Inhalte oder alten Antworten. T-05. |
| M46 | M | **Installation** | Geteilter Verweis ohne Installation lesbar. Start vom Startbildschirm auf Android und iPhone im eigenen Fenster, normale Browsernutzung bleibt möglich. T-06/07. |
| M47 | M | **Netzausfall und Aktualisierung** | Neutrale Ersatzseite nach vorherigem Onlinebesuch, keine privaten Speicherreste, kein doppelter Versand, kein Verlust durch erzwungenes Aktualisieren. T-08/09. |
| M48 | M | **Fremdeinbau** | Unter abweichendem Unterpfad funktionieren API, SignalR und freigegebene Installation. Bei deaktivierter PWA bleibt der Wirt unangetastet. T-10/11. |

Prüffälle und Messprotokoll: [plans/06-echtzeit-pwa.md](plans/06-echtzeit-pwa.md). Die Abnahme erfolgt erst nach den getrennten Schritten WP-06a bis WP-06e.

**Abnahme im Zusammenspiel:** Den Fall Orsbeck (§ 1.5) mit Leitung, Mitglied und unbeteiligtem Gast
durchspielen. Der Gast sieht Einladung, freigegebenen Termin und Ergebnis, nie Zusagen, Abstimmung
oder Gruppenverlauf. Danach die Leiter ausleihen, Hilfe wieder öffnen und abschließen – ohne Gruppe.
Bei beiden Fällen die an den RWI übermittelten Daten auf private Angaben prüfen.

### 7.3 Stufe 2 — Was aktive Nachbarschaften zusätzlich brauchen `[VOR]`

Die Stufe-2-Funktionen folgen dem Leitbild aus § 1.8 (E-MYS-144). Die ersten Pakete sind:
**Konto-Voreinstellungen**, **Eingabe wie Chat-Client**, **Start „Für dich"**,
**Benachrichtigungs-Reihenfolge vorbereiten**, **RWI-Anbindung** (Kommentare/Chats). `[VOR]`

**Stufe 2.5 — Treffpunkte, Relevanz, Gruppen, private Beziehungen im RWI (WP-13, E-MYS-178 … 185):**
**13-01** Doku (gebaut), **13-02** Daten und Dienst (gebaut), **13-02A** RWI-Knoten und Verhältnisse
`verfasser`, `standort_von`, `thema` (gebaut), **13-03** Thementreffpunkt (gebaut), **13-04**
persönlicher Treffpunkt und Ortstreffpunkt (gebaut), **13-05** Relevanz, Lesungen, Filter und
Stichwortsuche auf A14 (gebaut), **13-06** Gruppe, **13-07** Kontakte, **13-08** Radius und Nachzug.
Das **Grundgerüst** sind 13-01 … 13-05. `[VOR]`

| Nr. | Prio | Funktion | Akzeptanzkriterium |
|---|---|---|---|
| M22 | S | **Themen verfolgen** | Ein öffentliches Thema hat eine eigene Adresse und lässt sich ortsübergreifend verfolgen und abbestellen. Das verleiht keine Gruppenrechte. |
| M24 | S | **Ungelesen am Ort** | Nur der eigene Zugang zeigt neue Beiträge seit dem letzten Besuch. Keine Lesebestätigung für andere. |
| M39 | S | **Aufgaben teilen** | Mitglieder übernehmen Aufgaben, geben sie zurück oder kennzeichnen sie als erledigt. Die Liste bleibt intern. |
| M40 | S | **Fähigkeiten und Leihangebote** | Freiwillige, widerrufbare Angebote wie „Fahrrad reparieren“ oder „Bohrmaschine verleihen“ sind im Ort suchbar. Kontakt nur über M23, keine öffentliche Anschrift oder Verfügbarkeitsliste. |
| M41 | S | **Bürgerideen** | Vorschläge können diskutiert und unverbindlich unterstützt werden. Eine Stimme je Konto und Vorschlag, zurücknehmbar. Keine amtliche Abstimmung oder Rangliste. Aus einer Idee kann über M33 eine Initiative entstehen. |
| M42 | K | **Brücke zur Bürgerlobby** | Die Initiative kann einen freigegebenen öffentlichen Vorschlag verlinken. Keine automatische Übernahme von Konten, Stimmen oder Mitgliedschaften. |

### 7.4 Stufe 3 — Einbau und mobil

| Nr. | Prio | Funktion | Akzeptanzkriterium |
|---|---|---|---|
| M28 | M | **Einbau in ein fremdes Projekt** | `buergerlobby.org` zieht das Paket, startet, bedient die Oberfläche — **echter Verbraucher**, nicht nur `dotnet pack` (Hausstandard der Pakete) |
| M29 | K | **Mobile App** | Die App benutzt **dieselbe** Schnittstelle `/api/mys/v1`; **keine** Fachlogik wird im Browser dupliziert (U2 macht das möglich) |
| M30 | K | **Föderation** | Ein zweiter Knoten betreibt seine Region; Auffindbarkeit über das RWI, Inhalt beim jeweiligen Knoten (die RWI-Idee von Kennung und Knoten) |
| M31 | S | **Weitere Länder** | Der Ortskatalog nimmt einen weiteren Sprachraum auf, **ohne Umbau**: Land, Postleitzahl und geonames-Kennung sind schon getrennt geführt (§ 4.4) |

### 7.5 Was mys ausdrücklich **nicht** tut `[VOR]`

- **Keine Landkarte.** Karten sind ein eigenes Vorhaben. Der Ort ist Text und Umkreis.
- **Keine persönliche Empfehlung, kein Personen-Ranking, keine Auswertung.** Die Übersicht
  **„Für dich"** folgt einer **festen Reihenfolge** (erst Nachrichten, dann regionale Neuigkeiten,
  jeweils chronologisch) — keine persönliche Auswahl, keine Gewichtung. Die **feste, offen erklärte
  Reihenfolge des Ortstreffpunkts** (E-MYS-181) ist erlaubt; eine persönliche Empfehlung, Werbung,
  Endlos-Schleife und Zählung von Freundschaften bleiben ausgeschlossen. `[ENT]`
- **Keine Werbung, keine Auswertung, keine Weitergabe von Angaben.**
- **Inhalte** (Texte, Nachrichten) gehen nie in den RWI (P1, E30). Die **Beziehungen** — auch die
  privaten (Kontakt, Gesprächsteilnehmer, Gruppenmitglied, Sperre) — gehen als geschlossene
  RWI-Verhältnisse zwischen pseudonymen Knoten hinaus (E-MYS-178; abgelöst E-MYS-151).
- **Keine Anmeldung über fremde Dienste** (kein „Anmelden mit …") — ein fremder Dienst wäre ein
  fremder Server und eine Datenweitergabe an Dritte (P5). `[VOR]`
- **Keine Bild- oder Videoanhänge in Stufe 1.** Sie bringen Speicher, Moderation, Urheberrecht und
  Kinderschutz ins Haus — für einen Anfang zu viel. Ausdrücklich als **Soll für Stufe 2** vorgemerkt,
  mit Entscheidung vorher. `[OFF]`
- **Keine Veröffentlichung ohne Ortszugehörigkeit.** Lesen ja, schreiben nein (M03, M27).
- **Keine Domain im Modell** (§ 3.6): die **Software** hängt an keiner Adresse, die Heimatadresse ist
  Einstellung der **Instanz** (ZM8) — also darf sie auch in keinem Startinhalt, keiner Migration und
  keiner Vorlage stehen.

---

## 8. Zugang, Missbrauch und Datenschutz

### 8.1 Zwei Stufen der Teilnahme `[VOR]`

| Stufe | Wer | Darf |
|---|---|---|
| **Gast** | jeder, ohne Konto | öffentliche Aushänge, Einladungen, Termine und Ergebnisse lesen |
| **Nachbar** | Konto mit **bestätigter Ortszugehörigkeit** | schreiben, antworten, mitmachen, Kontakt anfragen; private Gespräche nur nach Zustimmung |

**Mitgliedschaft ist eine zusätzliche Berechtigung je Initiative.** Vor Beitritt ist sichtbar, wer
mitlesen darf. Die Mitgliederliste ist nur intern sichtbar. Ein offener Beitritt ist kein vertraulicher
Rahmen für sensible Angaben. Absprachen über persönliche Hilfe gehören ins Einzelgespräch.
Eine Blockierung macht öffentliche Aushänge nicht unsichtbar für Gäste. Mit „privat“ ist hier die
Zugriffsbeschränkung gemeint, keine Zusage einer Ende-zu-Ende-Verschlüsselung.

**Warum die Bestätigung nicht weggelassen werden darf:** Ein Ortstreffpunkt mit offenem Schreibweg wird
innerhalb von Tagen mit Werbung und Unsinn gefüllt — der Nutzen (P0) wäre sofort zerstört, und ältere
Nachbarn verlassen zuerst. Die Ortszugehörigkeit ist die **Gemeinschaftsbindung**, die diesen Dienst
von einem beliebigen Gästebuch unterscheidet. `[VOR]`

### 8.2 Drei Wege zur Bestätigung `[VOR]`

1. **Bürgschaft eines Nachbarn** — ein bereits bestätigter Nachbar desselben Ortes bürgt. Kostenlos,
   wächst von allein, und die Gemeinschaft entscheidet selbst mit.
2. **Postkarte mit Kennzeichen** an die angegebene Anschrift. Kostet ein Porto und ist für
   Maschinenschreiber unüberwindbar — das wirksamste Mittel gegen Massenanmeldung.
3. **Mündliche Freischaltung** durch die Moderation, telefonisch oder persönlich.

**Der dritte Weg ist hier kein Notbehelf, sondern eine Stärke:** Der Betreiber fährt als mobiler
IT-Dienst ohnehin zu den Leuten in den Kreis Heinsberg. Ein Anruf oder ein Besuch schlägt jedes
technische Verfahren, wo es um Vertrauen geht — und es ist der Weg, den die Zielgruppe am besten
versteht (P6). `[VOR]`

**Reihenfolge der Umsetzung:** Weg 1 in Stufe 1 (sofort umsetzbar, keine Kosten), Weg 3 als
Übergangslösung von Hand, Weg 2 alsbald für alles Weitere. `[OFF]`

### 8.3 Herkunft sichtbar machen statt Zutritt verweigern `[VOR]`

**Darf ein Nachbar in einem fremden Ort schreiben?** Vorschlag: **Ja — aber sichtbar als Gast dieser
Nachbarschaft.** Am Beitrag steht, aus welchem Ort er kommt („aus Wassenberg").

Das ist derselbe Gedanke, den der RWI bei seinen Objekten verfolgt: **die Herkunft steht offen in den
Metadaten, sie ist kein versteckter Schalter.** Eine harte Sperre würde den Umzug, den Zweitwohnsitz,
den Wochenendpendler und den Fall „mein Anliegen betrifft den Nachbarort" treffen — echte Fälle, die
kein Missbrauch sind. Offenheit erzeugt Selbstkontrolle; eine stumme Wand erzeugt Ausweichen.

**Missbrauch begegnet man stattdessen mit:** Längenbegrenzung, Drosselung des Schreibwegs je Konto,
Meldeweg, Blockierung, und der Möglichkeit, einen Ort vorübergehend auf „nur bestätigte Nachbarn
schreiben" zu stellen. `[OFF]` (Entscheidung E7)

### 8.4 Datenschutz in einfachen Sätzen `[VOR]`

- **Erhoben wird das Nötigste:** E-Mail, Anzeigename, Ort (Land + PLZ oder Ortssuche). Bei extern verwalteten Konten ist die E-Mail optional; die Identität liegt bei der Wirtsverwaltung. Kein Name, keine Straße, kein
  Geburtsdatum, kein Standort des Geräts.
- **Nichts geht an Dritte.** Keine fremden Server, keine Statistik, kein Zählpixel (NFA-04).
- **Privates bleibt privat** — es liegt nicht dort, wo Öffentliches liegt (P1, ZM4).
- **Löschung ist möglich und echt**: Konto löschbar; personenbezogene Felder werden geleert; öffentliche Beiträge werden widerrufen und ihr
  Text gelöscht (ZM5); private Nachrichten verschwinden ganz. Pseudonymisierung und Anonymisierung werden unterschieden: Eine verbleibende Kennung ist pseudonym, nicht anonym. Anonymisierung erfordert die tatsächliche Entfernung der identifizierenden Verknüpfungen; Fristablauf allein genügt nicht.
- **Auskunft auf Verlangen**, in verständlicher Form.
- **geonames-Nennung** (CC BY 4.0) im Impressum und unter „Über diese Anwendung".
- **Pflichtangaben**: Impressum nach der Gewerbe-Anschrift, Nutzungsbedingungen und
  Datenschutzerklärung **vor** dem ersten öffentlichen Betrieb. `[OFF]` (E14)

---

## 9. Arbeitspakete (Fahrplan) `[VOR]`

**Kleine Schritte, je Paket ein grüner Bau und ein Commit** — wie beim RWI.

| Paket | Ziel | Nachweis |
|---|---|---|
| **WP-00** | Verträge und Orte der Wahrheit: `AGENTS.md` (Grundsätze P0–P6, Regeln U0–U9, Adressregeln A1–A5), `datastructure.md`, `uistructure.md`, Entscheidungen E1–E30 auf Voraussetzungen für die jeweilige Stufe geprüft | die drei Dateien stehen und tragen dieselbe Fassung im Kopf |
| **WP-01** | Gerüst: `Mys.slnx`, vier Projekte, `Directory.Build.props` und `global.json` wie beim RWI, `compose.yaml` (PostgreSQL 19), Bindeglied zu den RWI-Paketen in `nuget.config`, **Heimatadresse als Konfiguration** | Bau ohne Warnungen; Prüfläufe grün — **und die Zahl der übergangenen Tests wird mitgelesen** (RWI-Lehre); **Suche über den gebauten Stand findet keine feste Adresse** (ZM8) |
| **WP-02** | Ortskatalog: geonames einlesen (Land, Postleitzahl, geonames-Kennung), Tabelle `ort`, Zelle beim Import, Umkreis, Nachbarorte | ≥ 8.000 deutsche PLZ eingelesen; Stichproben gegen die Quelldatei geprüft; die Anlage nimmt weitere Länder **ohne Umbau** auf (§ 4.4) |
| **WP-03** | Konto: anlegen, anmelden, Sitzung, Ortszuordnung, Zustand | Prüfläufe **mit** Gegenproben (doppelte E-Mail, ohne Ort, ohne Bestätigung) |
| **WP-04** | RWI-Zugriff: `IRwiZugriff`, HTTP-Klient, Auswertung der Fehlerantworten, **Kennungsgleichheit** | Prüffall ZM1 gegen `GET /api/v1/rwi/by-url` |
| **WP-05** | Beiträge: sichern, indexieren, veröffentlichen, Abgleichlauf, Widerruf | Prüffälle ZM2, ZM5; Abbruch nach Indexierung, Betrieb ohne RWI und Wiederherstellung |
| **WP-05a** | Zustimmung, Einzelgespräche, Meldungen, Sperren, Moderation | M23, M25–M27; Gegenproben mit abgelehnter Anfrage und unbefugtem Konto; Löschfristen nach E25 |
| **WP-05b** | Nachbarschaftshilfe und Zusagen | M32, M34; Rücknahme, Wiederöffnung und doppelte Betätigung prüfen |
| **WP-05c** | Initiative, Gruppenraum, Terminwahl, Kalender und Ergebnis | M33, M35–M37; Austritt, Leitung mit/ohne Zustimmung, Absage und getrennte Sichtbarkeit prüfen; keine Mitgliedschaften im RWI |
| **WP-06** | Browseransichten A1–A11 in Einzelschritten, zuerst ohne Echtzeit und Installation | § 7.2 bis M38 prüfen, einschließlich beider Abläufe und M20 |
| **WP-06a–06e** | SignalR, Wiederanschluss, Installation, Netzausfall, Einbauprobe gemäß `plans/06-echtzeit-pwa.md` | M43–M48 und T-01–T-11 (Vollständigkeit in `plans/06-echtzeit-pwa.md` geprüft). Keine öffentliche Freigabe vor Schutzfunktionen, § 5.4, E14 und E25. |
| **WP-07** | Paketierung und Einbau | `dotnet pack`, Verbraucherprobe mit `buergerlobby.org` (M28) |
| **WP-08** | Abnahme und Messlauf | NFA-01 und NFA-03 gemessen, Spanne berichtet, Abnahmeprotokoll |
| **WP-09** | **Fremdbetrieb und Umzug:** `docs/06-betrieb-fuer-fremde.md`, `LICENSE`, `SECURITY.md`, `tools/Mys.Umzug/`, Weiterleitungstabelle | Prüffall ZM9 auf einer kleinen Datenmenge; eine Installation nach der Anleitung **ohne Rückfrage** (NFA-11) |
| **WP-13** | **Treffpunkte, Relevanz, Gruppen, private Beziehungen im RWI (Stufe 2.5, E-MYS-178 … 185):** 13-01 Doku, 13-02 Daten und Dienst, 13-02A RWI-Knoten und Verhältnisse, 13-03 … 13-06 Oberfläche, 13-07 Kontakte, 13-08 Radius und Nachzug; Grundgerüst = 13-01 … 13-05 | Zielbild in `datastructure.md` § 59, `uistructure.md` A13–A16; RWI-Vertrag 2.5 |

**Reihenfolge-Begründung:** WP-00 vor allem — denn die beiden Strukturdateien sind der Ort, an dem
dieses Projekt entschieden wird. Wer mit dem Bau anfängt, hat die Struktur nachträglich passend
geschrieben.

---

## 10. Dateien und Ordner — Vorschlag `[VOR]`

```
mys/
  README.md            dieses Pflichtenheft (der Auftrag)
  AGENTS.md            Projektvertrag: Grundsaetze P0-P6, Regeln U0-U9, Verbote
  datastructure.md     Ort der Wahrheit fuer die mys-Datenbank
  uistructure.md       Ort der Wahrheit fuer die Oberflaeche
  abbildung-rwi.md     wie mys-Fach auf die neun RWI-Klassen abgebildet wird
  db/mys-schema.sql    ausfuehrbare Form von datastructure.md
  compose.yaml         PostgreSQL 19 (nur mys-Datenbank)
  Directory.Build.props, global.json, nuget.config, Mys.slnx
  src/Mys.Core/        Fachregeln und Ableitungen  (ItKuemmerer.Rwi.Core)
  src/Mys.Data/        Persistenz (Dapper)        AddMysData()
  src/Mys.Web/         Endpunkte + Oberflaeche     AddMysWeb(), MapMysApi()
  src/Mys.Api/         Host fuer Entwicklung
  tests/Mys.Tests/     Prueflaeufe
  tools/Mys.Ortskatalog/  Einlesen der geonames-Daten
  tools/Mys.Umzug/     Umzugslauf bei Adresswechsel (Abschnitt 5.6)
  docs/                Begruendungen, Betrieb, Messwerte
  docs/06-betrieb-fuer-fremde.md  Anleitung fuer fremde Betreiber (Abschnitt 3.7)
  LICENSE              die gewaehlte Lizenz (E23)
  SECURITY.md          Weg fuer Sicherheitsmeldungen
  plans/               Arbeitspakete und Berichte
  artifacts/           die nupkg-Dateien
```

**Die Oberfläche liegt in `src/Mys.Web/wwwroot/`** — dort, wo sie für das Paket gebraucht wird, und
**nicht** in einem eigenen Ordner, der erst kopiert werden müsste. Ein Kopierschritt wäre ein zweiter
Ort für dieselbe Oberfläche — genau der Fehler, den U0 verhindert. `[VOR]`

### 10.1 Was als Nächstes aus dieser Datei wächst

**Diese Datei und die drei Strukturdateien sind zusammen das Übergabestück.** Wer mys baut — ein
Mensch oder ein Coding-Agent, hier oder an einem ganz anderen Ort — braucht nichts, was nur im
Gespräch gesagt wurde. Deshalb steht jede getroffene Entscheidung in § 12 mit ihrer Begründung, und
jede noch offene Frage bleibt sichtbar stehen.

| Datei | Wann | Inhalt |
|---|---|---|
| `AGENTS.md` | WP-00 | Vertrag: Grundsätze, Regeln, Verbote — Gegenstück zu `AGENTS.md` des RWI |
| `datastructure.md` | WP-00 | Feldlisten, Typen, Indizes, Zusicherungen ZM1–ZM7 der mys-Datenbank |
| `uistructure.md` | WP-00 | Ansichten A1–A11, ihre vier Zustände, die Bausteine, die Bindungen, Fassung und Prüfsummen der Bibliotheken |
| `abbildung-rwi.md` | WP-00 | die Tabelle aus § 5.3 ausgeführt, mit URL-Mustern |

**Was hier bewusst *nicht* steht:** Feldlisten. Das Pflichtenheft plant den Umfang; die Strukturdatei
definiert die Form. Stünden sie hier, gäbe es zwei Orte für dieselbe Struktur.

### 10.2 Nachbarprojekte und Quellen

| Projekt/Quelle | Verhältnis |
|---|---|
| `~/webprojects/rwi` | das **RWI** — Grundlage, Vertrag, NuGet-Pakete |
| `~/webprojects/rwi-testclient` | der Prüfwerkzeug-Client des RWI (V11: eigenes Projekt, keine geteilte Datenbank) |
| `~/webprojects/blogmodul` | Hausstandard für eigene NuGet-Pakete (Bau, Tests, Fassungen) |
| `buergerlobby` | Schwesterprojekt (regionaler Index, Föderation) — und **Zielprobe** für den Einbau |
| geonames.org | Ortsdaten, CC BY 4.0 |

---

## 11. Begriffe

**Ein Wort, eine Bedeutung.** Vier Wörter dieses Entwurfs sind Verwechslungsgefahr und werden deshalb
hier festgelegt:

| Begriff | Bedeutung — und was er **nicht** ist |
|---|---|
| **Ort** | ein Eintrag des Ortskatalogs: Land, Postleitzahl, Ortsname, Anker, Umkreis. Träger der Nachbarschaft |
| **Treffpunkt** | jede Seite, auf der Einträge stehen: *persönlicher Treffpunkt* (`/person/<konto-kennung>`), *Ortstreffpunkt*, *Thementreffpunkt* (`/thema/<tag>`), *Gruppentreffpunkt*. „Pinnwand" ist gestrichen (E-MYS-179) |
| **Verlautbarung** | ein Beitrag mit `treffpunktart = nur_ort`: erscheint nur auf dem Ortstreffpunkt, bleibt aber öffentlich lesbar (E-MYS-183) |
| **Hashtag** | `#wort` im Text, normiert auf Kleinbuchstaben und Buchstaben/Ziffern, höchstens fünf je Beitrag (E-MYS-184) |
| **Lesung** | das einmalige Öffnen eines Beitrags durch ein angemeldetes Konto; je Konto und Beitrag einmal gezählt, Gäste und der Verfasser zählen nicht (E-MYS-180) |
| **Relevanz** | die feste, für alle gleiche Reihenfolge des Ortstreffpunkts: letzte 24 Stunden, Lesungen, Verbundenheit, Veröffentlichungszeit (E-MYS-181) |
| **Gruppe** | ein Gruppentreffpunkt mit drei Sichtbarkeiten (`oeffentlich_kommentierbar`, `oeffentlich_lesbar`, `privat`); Name eindeutig nur für öffentliche Gruppen (E-MYS-185) |
| **Verbundenheit** | die Zahl der RWI-Verhältnisse eines Verfassers, aus `verbindungen` des Knotens (E-MYS-181) |
| **Fähigkeit** | ein freiwilliges, widerrufbares Angebot (M40), etwa „Fahrrad reparieren" oder „Bohrmaschine verleihen" |
| **Beitrag** | ein Aushang. **Auch eine Antwort ist ein Beitrag** (mit Elternbeitrag) — kein eigener Begriff, kein Sonderfall |
| **Art** | die grobe Einteilung eines Beitrags (Nachricht, Frage, Gesuch, Biete, Verschenke, Termin, Warnung, Verloren/Gefunden). Entspricht dem `ObjectType` des RWI |
| **Indexkarte** | das **RWI-Objekt** zu einem Beitrag: Adresse, Zeit, Ort, Art, Verhältnis. **Nicht** die Darstellung in der Oberfläche — das ist die **Kachel** |
| **Kachel** | ein Kasten in der Oberfläche. *Karte* allein ist der Landkarte vorbehalten und wird hier nicht gebraucht |
| **Nachbar** | ein angemeldetes Konto mit **bestätigter** Ortszugehörigkeit |
| **Gast** | wer ohne Konto liest |
| **Thema** | bündelt öffentliche Beiträge zum selben Gegenstand, ohne Mitgliedschaft — **nicht** Teil von Stufe 1 (E-MYS-139) |
| **Initiative** | Menschen, die gemeinsam ein konkretes Ziel verfolgen; die Einladung ist öffentlich, die Abstimmung intern |
| **Zusage** | zurücknehmbare Bereitschaft mitzumachen, keine Mitgliedschaft oder private Kontaktfreigabe |
| **Termin** | Zeitpunkt einer geplanten Begegnung, unabhängig vom Tag der Veröffentlichung |
| **Widerrufen** | die RWI-Form des Löschens: die Indexkarte verschwindet aus Suchen, bleibt aber lesbar. Bei mys kommt das **Entfernen des Textes** hinzu (ZM5) |
| **Fundstelle** | der Platz im RWI, den eine Adresse belegt. Nach einem Widerruf ist sie **leer**, aber vorhanden |
| **Umkreis** | die Nachbarschaft, in Kilometern um den Anker. **Nicht** eine Postleitgrenze |

---

## 12. Entscheidungsliste

Offene Fragen bleiben sichtbar stehen, statt still zu verschwinden.

| Nr. | Frage | Stand | Entscheidung / Tendenz |
|---|---|---|---|
| **E1** | Liegt der Inhalt bei mys und die Auffindbarkeit im RWI — oder alles in mys? | **`[ENT]`** | **Zwei Ablagen.** Auffindbarkeit im RWI (Indexkarte), Inhalt bei mys. Grundsatz P1 |
| **E2** | Betriebsform in Stufe 1: angeschlossen oder mitgeliefert? | **`[ENT]`** | **angeschlossen** — mys spricht ein laufendes RWI über `/api/v1` an. Die mitgelieferte Form bleibt **Naht**, wird nicht gebaut |
| **E3** | Ist der Ortstreffpunkt rein geografisch? | **`[ENT]`** | **Nein — zwei Achsen: geografisch und nach Zeit** (§ 1.4). Kein eigenes RWI-Objekt je Ort. Das freie Thema entfällt in Stufe 1 (E-MYS-139) |
| **E4** | Nachbarschaft als Umkreis statt Postleitgrenze — und welcher Standardumkreis? | `[OFF]` | **Umkreis**, P3. Wert je Ort im Katalog, Vorschlag 8 km, änderbar |
| **E5** | Antworten über den Elternbeitrag (mys) oder über ein Verhältnis im RWI? | `[OFF]` | **Elternbeitrag im RWI** (`vorgaenger`) **und** Verlauf aus mys — Stufe 1 ohne neue RWI-Anforderung |
| **E6** | Welcher Weg der Ortsbestätigung zuerst? | `[OFF]` | **Bürgschaft** zuerst, **von Hand** übergangsweise, **Postkarte** alsbald |
| **E7** | Darf ein Nachbar in einem fremden Ort schreiben? | **`[ENT]`** | **Ja, aber sichtbar gekennzeichnet** („aus Wassenberg") — § 8.3 |
| **E8** | Eigene Datei `uistructure.md` als Ort der Wahrheit der Oberfläche? | **`[ENT]`** | **Ja** — **Vorgabe des Auftraggebers** („single-point-of-truth für das Datenbankschema **und das UI** … mit den gleichen strengen Regeln"). Ohne sie gäbe es keinen Oberflächen-Ort der Wahrheit, nur Vorlagen |
| **E9** | Adresse und Name der Anwendung | **`[ENT]` / teils `[OFF]`** | **Eigene Domain** (nicht unter `it-kuemmerer.de`) und Paketpräfix **`ItKuemmerer.MeetYourStreet`**. **Welche Domain, ist noch offen (E17)** |
| **E10** | Adressmuster der Beiträge und Kennzeichen | `[OFF]` | **Zufallskennzeichen** statt Namen, ZM6 — keine Personennamen in Adressen |
| **E11** | Welche Arten gehören in Stufe 1? | **`[ENT]`** | die acht aus § 11, **ohne** Sonderfälle; später erweiterbar: Nachricht, Frage, Gesuch, Biete, Verschenke, Termin, Warnung, Verloren/Gefunden (E-MYS-61) |
| **E12** | Wann sind private Nachrichten möglich? | **`[ENT]`** | **Stufe 1**, nach Zustimmung. Melden, Blockieren und Moderation sind Voraussetzung (M23, M25–M27). |
| **E13** | Wird bundesweit gestartet oder in einem Ort? | **`[ENT]`** | **Start im Kreis Heinsberg** (Inhalt und Werbung), Ausbau über **Europa**, später **weltweit, soweit geonames es trägt**. Der **Katalog** deckt trotzdem von Anfang an ganz Deutschland ab (§ 4.4) |
| **E14** | Betrieb, Moderation und Pflichtangaben vor dem Start | `[OFF]` | Impressum, Nutzungsbedingungen, Datenschutzerklärung, Hüter-Rolle, Meldungen **vor** dem ersten öffentlichen Tag |
| **E15** | Anhänge (Bilder) — Stufe 1 oder 2? | `[OFF]` | **nicht in Stufe 1** (§ 7.5) |
| **E16** | Wie kommen die **Arten** in den RWI-Katalog? | `[OFF]` | als **Startinhalt/Migration des RWI** — **nicht** als Laufzeit-Schreibweg (§ 5.4) |
| **E17** | **Unter welcher Adresse geht die erste Instanz ins Netz?** | `[OFF]` | **Keine Frage der Software**, sondern der ersten Instanz (§ 3.6) — und **nicht mehr dringlich**, weil eine frische Installation jede Adresse annehmen kann. Geprüft am 21.12.2026 (RDAP): `meetyourstreet.de` **frei**, `meet-your-street.de` frei, `nachbarstreff.de` frei, `meetyourstreet.org` **vergeben** |
| **E18** | Ortsschlüssel für die weltweite Stufe: Land + PLZ jetzt, geonames-Kennung später? | `[OFF]` | **beides im Ort mitführen**, den Ort **nicht** an die Postleitzahl binden (§ 4.4) |
| **E19** | Thema in zwei Gestalten — leicht (Stufe 1) und voll (Stufe 2)? | `[OFF]` | **entfällt für Stufe 1** (Betreiberentscheidung 31.12.2026, E-MYS-139); Stufe 2 (M22) bleibt offen |
| **E20** | Länder **ohne** Postleitzahl | `[OFF]` | später über die geonames-Orte; der Begriff „Ort" darf nicht an der PLZ hängen (§ 4.4) |
| **E21** | Hängt die Software an unserer Domain? | **`[ENT]`** | **Nein.** Die Heimatadresse ist Einstellung der **Instanz** (§ 3.6), keine Adresse in Code, Schema, Startinhalt oder Vorlage (Regeln A1–A4, ZM8) |
| **E22** | Wird eine **domainfreie Kennung** angestrebt (Änderung am RWI)? | **`[ENT]`** | **Nein — Umzugslauf.** Es wird **nichts** am RWI geändert. Muss eine bestehende Instanz die Adresse wechseln, trägt ein **Umzugslauf** alle Kennungen nach (§ 5.6) |
| **E23** | **Welche Lizenz?** | **`[ENT]`** | **MIT** (21.12.2026). Einfachste Wahl, passend zu „möglichst simpel" und zum NuGet-Umfeld: jeder darf mys betreiben, ändern und weitergeben — auch gewerblich. `LICENSE` liegt im Projektordner; `PackageLicenseExpression=MIT` gehört in `Directory.Build.props`. **Bewusst in Kauf genommen:** MIT verlangt **keine** Weitergabe von Änderungen (dafür wäre AGPL nötig), und sie regelt den **Quelltext, nicht den Namen** (§ 3.7, O7) |
| **E24** | Was gehört zum ersten gemeinschaftlichen Einsatz? | **`[ENT]`** | Mitmachen, Initiative samt Gruppenraum, Nachbarschaftshilfe, Ortskalender und Terminwahl (§ 7.2). Der Ortstreffpunkt bleibt der Einstieg. |
| **E25** | Was passiert bei Rückzug der Leitung oder Löschung des ursprünglichen Aushangs? | **`[ENT]` / teils `[OFF]`** | **Entschieden:** Leitung nur mit Zustimmung übertragen, sonst Gruppe schließen; gelöschten Aushang nicht wiederherstellen. **Offen:** Löschfristen für Gruppeninhalte, private Nachrichten und Meldungen vor Freigabe festlegen. |
| **E26** | Echtzeit? | `[ENT]` | SignalR für die geöffnete Anwendung, REST bleibt maßgeblich. Preis: dauerhafte Verbindungen und Wiederanschluss prüfen. |
| **E27** | Eigene Anwendungen parallel bauen? | `[ENT]` | Erst Browser und installierbare PWA aus einer Oberfläche. Geräteproben bleiben erforderlich. Separate Anwendungen erst nach Auswertung des Bedarfs. |
| **E28** | Systemmeldungen bei geschlossener Anwendung? | `[OFF]` | Vorerst aus. Vor einer Ausnahme von P5 und NFA-04 Zustelldienste, Datenschutz, freiwillige Einwilligung je Gerät, Widerruf und neutrale Meldung ohne Textvorschau klären. |
| **E29** | Wie bleibt ein Beitrag nach einem Abbruch erhalten? | **`[ENT]`** | **Entschieden:** unveröffentlichten Beitrag zuerst dauerhaft in mys sichern, dann indexieren, anschließend veröffentlichen und erst danach SignalR auslösen. Wiederholungen erzeugen keine Duplikate. P4, § 3.5, ZM2 und WP-05 sind entsprechend umgesetzt. |
| **E30** | Welche Benutzerkennung steht im RWI? | **`[ENT]`** | **Keine personenbezogene Benutzerkennung im RWI.** Verfasserzuordnung ausschließlich in mys. Technische Instanzkennung nur, falls erforderlich und mit dem bestehenden RWI-Vertrag vereinbar. |

---

## 13. Was dieses Dokument noch nicht kann

Ehrlich benannt, damit es beim Weiterarbeiten nicht als fertig gelesen wird:

1. **Keine Feldlisten, keine Typen, keine Indizes.** Sie gehören in `datastructure.md` (WP-00).
2. **Keine Ansichtsdetails.** Sie gehören in `uistructure.md` (WP-00).
3. **Keine geprüften Zahlen.** NFA-01 bis NFA-03 sind **Vorgaben**, keine Messungen. Belegt wird in
   WP-08 — gemessen, mit Spanne, nicht behauptet.
4. **Die Fassungen der Bibliotheken sind noch nicht nachgesehen** (§ 3.1) — sie werden beim
   Paketieren festgenagelt und in `uistructure.md` vermerkt.
5. **Der Einbau ist noch nicht erprobt.** Dass die Oberfläche als Paket in einem fremden Projekt
   läuft, ist der **Plan** — bewiesen ist er erst mit einem echten Verbraucher (M28).
6. **Die RWI-Entscheidung O3 ist offen.** Solange gilt die Betriebsbedingung aus § 5.4:
   **nicht ins offene Netz.**

---

## 14. Änderungsprotokoll

**0.38 · 02.01.2027** — `MYS-13-08`: Systemeinstellung `MeetYourStreet:Nachbarschaft:RadiusM` (Vorgabe 8000, Bereich 1000–50000), `meta.nachbarschaft.radiusM`, Radius-Filter auf `/orte/{id}/nachbarn`, Werkzeug `tools/Mys.Nachzug` (idempotent, `--probelauf`, `--grenze`, `--art`), Doppelnummern E-MYS-141/142/144/145 aufgelöst (§§ 4.2, 14; `datastructure.md` § 61).

**0.35 · 01.01.2027** — `MYS-13-05`: Relevanzsortierung `ordnung=relevanz` mit Seiten (`seite`, `hatMehr`), Tabelle `konto_verbundenheit` als Spiegel der RWI-Verbindungszahl, `KnotenLesenAsync` in `IRwiVerhaeltnisse`, Relevanz-Satz, Filter „Zeitachse"/„Art" und Stichwortsuche auf A14, Lesungsaufruf in `beitrag.js`, `sw.js` `v29`; Paketliste 13-05 (§§ 1.8, 7.3).

**0.34 · 01.01.2027** — `MYS-13-04`: Persönlicher Treffpunkt `GET /api/mys/v1/personen/{kontoId}/beitraege`, Konto-Kopf `GET /api/mys/v1/personen/{kontoId}`, `verfasser_konto_id` am Einzelbeitrag, Seiten `/person/<konto-kennung>` und `ort.html`, Schalter „Nur auf dem Ortstreffpunkt veröffentlichen" im Composer, Kennzeichnung der Verlautbarung, Nav-Eintrag „Ortstreffpunkt"; Paketliste 13-04 (§§ 1.8, 7.3).

**0.33 · 01.01.2027** — `MYS-13-03`: Thementreffpunkt `GET /api/mys/v1/themen/{tag}`, Seite `/thema/<tag>`, anklickbare Hashtags, `HashtagRegeln.Normiere`; Paketliste 13-03 (§§ 1.8, 7.3).

**0.32 · 01.01.2027** — `MYS-13-02A`: RWI-Knoten (`mys|konto`, `mys|ort`, `mys|thema`) und die Verhältnisse `verfasser`, `standort_von`, `thema` samt Nachhol-Liste `rwi_knoten_nachhol`; Paketliste 13-02A (§§ 1.8, 7.3), WP-Tabelle auf `datastructure.md` § 59 richtiggestellt.

**0.30 · 01.01.2027** — Treffpunkte, Relevanz, Gruppen, private Beziehungen im RWI (E-MYS-178 … 185): alle Beziehungen auch privat im RWI, Wortwahl Treffpunkt („Pinnwand" gestrichen), Lesungen, Relevanz ohne persönliche Empfehlung, persönlicher Treffpunkt, Verlautbarung, Hashtags, Gruppen; E-MYS-151 abgelöst, E-MYS-158 fortgeschrieben; RWI-Vertrag 2.5 (§§ 1.7, 1.8, 2/P5, 5.3, 5.4, 7.3, 7.5, 9, 11).

**0.8 · 21.12.2026** — WP-00a abgenommen. E29 entschieden (sichern, indexieren, veröffentlichen, SignalR; idempotent), RWI-Ausfall (M01, § 3.5), Gruppenleitung (M33, E25), keine personenbezogene Benutzerkennung im RWI (E30, § 5.3, ZM5/ZM6), T-01–T-11 auf Vollständigkeit geprüft. Keine Änderung am RWI.

**0.7 · 21.12.2026** — SignalR und PWA für Stufe 1 (§§ 3.8–3.9, M43–M48, E26–E28). Architektur und Arbeitspakete aktualisiert. `AGENTS.md`, `VORAB-PLAN.md` und `plans/06-echtzeit-pwa.md` für die schrittweise Übergabe ergänzt. Die Abnahme ist offen.

**0.6 · 21.12.2026** — Digitales Dorfzentrum mit fünf Bereichen, Beispiel Orsbeck und zwei Abnahmefällen. M23 und M25–M27 in die erste Stufe vorgezogen, M32–M42 ergänzt. Interne Gruppen bleiben in mys. E12 und E24 entschieden, E25 offen. Arbeitspakete WP-05a bis WP-05c ergänzt.

| Fassung | Datum | Änderung |
|---|---|---|
| 0.1 | 21.12.2026 | Erster Wurf: Grundsätze P0–P6, Aufbau (§ 3), Orte (§ 4), Daten (§ 5), Oberfläche (§ 6), Pflichtenheft M01–M28, Entscheidungsliste E1–E16 |
| 0.2 | 21.12.2026 | **Entschieden: E1 (zwei Ablagen), E2 (angeschlossen), E3 (drei Achsen Ort/Zeit/Thema), E7 (Herkunft sichtbar), E9 (eigene Domain, Paketpräfix), E13 (Start im Kreis Heinsberg, später weltweit).** Neu: § 1.4 „Drei Achsen" · § 4.4 „Kreis Heinsberg → Europa → weltweit" mit dem Ortskatalog, der **nicht** an der Postleitzahl hängt · **freie Themen** in Stufe 1 als leichte Form, Tabelle `thema` (§ 5.2), Abbildung auf das RWI (§ 5.3) · Pflichtenheft neu numeriert **M01–M31** (neu: M12 Zeitachse, M14 Themen, M31 weitere Länder) · Entscheidungen **E17–E20** aufgenommen, E17 mit geprüfter Domainlage |
| 0.3 | 21.12.2026 | **Anforderung des Auftraggebers: Modell und Index dürfen nicht am Domainnamen hängen** (die Anwendung soll auf fremden Servern laufen, deren Adresse unbekannt ist). Nachgesehen im RWI-Quelltext: der Kanonisierer nimmt **nur `http`/`https` mit Rechnernamen** an, die Kennung ist UUIDv5 genau dieser Adresse — eine domainfreie Kennung gäbe es nur mit einer RWI-Änderung. Deshalb neu: **§ 3.6 „Die Heimatadresse — keine Domain im Modell"** mit den **Adressregeln A1–A4** (keine Adresse in Code/Schema/Startinhalt/Vorlage; Prüfungen mit `mys.test`; Adresse je Instanz aus der Konfiguration), den Zusicherungen **ZM8/ZM9**, dem **Umzugslauf** als Ausweg für eine bestehende Instanz und der Feststellung, dass ein gespiegeltes Objekt seine Ursprungsadresse behält (Kennung sagt *was*, Metadaten sagen *wo*). § 5.3 neu gefasst, E17 entschärft (die Adresse ist keine Frage der Software), **E21 entschieden**, **E22** aufgenommen |
| 0.4 | 21.12.2026 | **Zwei Entscheidungen des Auftraggebers:** *Open Source* und *Umzugslauf statt Eingriff ins RWI*. Neu: **§ 3.7 „Offen für fremde Betreiber"** mit den sieben Folgen O1–O7 (keine Betreiberangaben und keine Adresse im Programm, Betriebsanleitung für Fremde, `AGENTS.md` als Übergabestück, Lizenz, Sicherheitsweg, Name) · **A5** (kein Ersatzwert für die Heimatadresse — der Dienst verweigert den Start) · **§ 5.6 „Der Umzugslauf"** mit dem sechsstufigen Ablauf, der Weiterleitungstabelle und der Feststellung, dass **Konten und private Nachrichten** vom Umzug unberührt bleiben · **NFA-11** (Fremdbetrieb ohne Rückfrage) · **WP-09** · **E22 entschieden**, **E23 Lizenz** aufgenommen (Vorschlag MIT) |
| 0.5 | 21.12.2026 | **E23 entschieden: Lizenz MIT.** Datei `LICENSE` im Projektordner angelegt (Urheberzeile: Bernd von Platen, IT-Kümmerer); `PackageLicenseExpression=MIT` folgt in `Directory.Build.props` (WP-01). **O5** und **O7** nachgezogen: MIT verlangt **keine** Weitergabe von Änderungen und regelt den **Quelltext, nicht den Namen** — die Marke bleibt beim Urheber. Damit ist **keine** der tragenden Fragen mehr offen |
