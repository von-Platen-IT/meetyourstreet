# Auftrag an Zoo Code

Kennung: MYS-13-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-13-01 · Doku: Bernds Papier „Sichtbarkeit der Beiträge“ — Treffpunkte, Relevanz, Gruppen, private Beziehungen im RWI

Rolle: **Nur Unterlagen.** Kein Programmcode, keine Tests, keine Migration, keine Oberflächenänderung.
Erlaubte Dateien: `README.md`, `uistructure.md`, `datastructure.md`, `docs/01-mys-schnittstelle.md`,
`docs/entscheidungen.md`. `docs/06`, `docs/07`, `docs/08`, `AUFTRAG.md`, `BERICHT.md` bleiben unberührt.
Keine Rückfrage an den Betreiber; wo der Auftrag eine Lücke lässt, selbst entscheiden und im Bericht als
`[ENT]` mit Begründung nennen. Grundlage sind zwei Papiere des Betreibers:
`/home/bernd/Dokumente/MeetYourStreet/Sichtbarkeit der Beiträge.md` (die Anforderung) und
`Arbeitsplan Treffpunkte und Sichtbarkeit.md` (Reihenfolge). Planungsseite:
`http://100.123.74.18:8080/mys-treffpunkte-plan.html`. Beide Papiere **nicht** verändern.

**Der RWI steht seit RWI-12-1/RWI-12-2 auf Vertrag 2.5** (129 Prüfungen grün, `meta.schema` 2.5,
23 Bezugsarten, `verbindungen`/`verbindungen_oeffentlich`, `PUT` mit `quelle` nur mit `X-Rwi-Schluessel` → 401).
Die mys-Unterlagen sind an dieser Stelle noch auf 2.4 — das zieht dieser Auftrag nach.

### 0. Zuerst belegen, dann schreiben (Bestandsaufnahme)

Führe die Suchen aus und lege die Trefferzahl im Bericht ab; jeder Treffer wird entweder fortgeschrieben
oder ausdrücklich als Altbegriff stehen gelassen:

- `grep -n "Pinnwand" README.md uistructure.md datastructure.md docs/01-mys-schnittstelle.md`
- `grep -n "Aushang" README.md uistructure.md datastructure.md` (Altbegriff, wird **nicht** flächendeckend ersetzt)
- `grep -n "für dich" README.md uistructure.md`
- `grep -n "Ranking\|Empfehlung" README.md uistructure.md`
- `grep -n "E-MYS-151\|E-MYS-158" README.md datastructure.md docs/01-mys-schnittstelle.md docs/entscheidungen.md`

Bekannte Gegenstellen (Zeilenstand 01.01.2027, vorher mit `grep` bestätigen — Zeilennummern können wandern):
`README.md` 34 („digitales Dorfzentrum, die Pinnwand ist der Eingang“), 49–51 („landet auf der Pinnwand
seines Ortes“), 68 (Tabelle „Was ordnet die Liste?“), 72/75/80 („Die Nachricht ist ein Aushang am Ort“,
„Pinnwand zuerst, Gespräch danach“), 118/128 (Pinnwand-Vergleich), 221 (Wortwahl-Absatz: „Pinnwand“ ist
gestrichen), 228 (Paketliste 12-06A), 255/260 (P5 „kein Ranking, keine Empfehlungen“), 518/574/588/592
(Pinnwand im Ortskapitel), 717/734 (RWI-Abbildung, „trägt die Pinnwand vollständig“), 852–854 (A2/A3/A4
in der Ansichtenliste), 875, 893 (NFA-01 „Antwortzeit Pinnwand“).

### 1. `docs/entscheidungen.md` — acht neue Entscheidungen

Form wie die vorhandenen Einträge (Datum, Frage, Wahl, Begründung, verworfene Alternative), Datum
**01.01.2027**, Verfasser „Hermes“. Nummern sind verbindlich: **E-MYS-178 … E-MYS-185** (177 ist belegt).
Zusätzlich E-MYS-151 als **abgelöst** kennzeichnen (Eintrag nicht löschen, eine Zeile „abgelöst durch
E-MYS-178“ ergänzen) und bei E-MYS-158 („Reichweite ist Anzeigeregel, kein Zugriffsschutz“) fortschreiben,
dass eine öffentliche Verlautbarung weiterhin über die Adresse für jeden lesbar ist.

- **E-MYS-178 — Alle Beziehungen gehören in den RWI.** Auch private Beziehungen (Kontakt, Gesprächs-
  teilnehmer, Gruppenmitglied, Sperre) werden als RWI-Verhältnisse zwischen **pseudonymen anwendungs-
  internen Knoten** abgebildet (`quelle` = `mys`, `schluessel` = z. B. `konto:<id>`, `gespraech:<id>`,
  `gruppe:<id>`, `sichtbarkeit` = `geschlossen`); **Inhalte, Texte, Konten, Rechte und Moderation bleiben
  immer in mys**. Grund: Bernds Papier, Grundregel. Verworfen: private Beziehungen lokal lassen (hätte zwei
  Wahrheiten für dieselbe Beziehung).
- **E-MYS-179 — Wortwahl der Oberfläche.** Einzelner Eintrag = **Beitrag** (öffentlich) oder **Nachricht**
  (geschlossen); jede Seite, auf der Einträge stehen, heißt **Treffpunkt**: *persönlicher Treffpunkt*,
  *Ortstreffpunkt*, *Thementreffpunkt*, *Gruppentreffpunkt*. **„Pinnwand“ ist gestrichen**, „Aushang“ bleibt
  Altbegriff (nur in Erklärungen „früher Aushang/Pinnwand“), *Verlautbarung*, *Hashtag*, *Lesung*,
  *Relevanz* bleiben. (Betreiber, 01.01.2027)
- **E-MYS-180 — Lesungen zählen.** Nur angemeldete Konten, je Konto und Beitrag **einmal**, Gäste zählen
  nicht, die eigene Lesung des Verfassers zählt nicht, mehrfaches Öffnen zählt nicht doppelt. Gespeichert
  als Zeile (`beitrag_id`, `konto_id`), der Zähler wird gezählt, nicht als Spalte geführt.
- **E-MYS-181 — Relevanz der Ortstreffpunkt, keine persönliche Empfehlung.** Feste, für alle gleiche
  Reihenfolge: (1) Beiträge der letzten 24 Stunden, (2) danach die Zahl der Lesungen absteigend, (3) danach
  die Verbundenheit des Verfassers (Zahl seiner RWI-Verhältnisse, aus `verbindungen` des Knotens),
  (4) zuletzt die Veröffentlichungszeit, neueste zuerst. Kein Personen-Ranking, keine Auswertung des
  Leseverhaltens über den Zähler hinaus; die Regel steht sichtbar als ein Satz über der Liste.
- **E-MYS-182 — Persönlicher Treffpunkt.** Adresse `/person/<konto-kennung>` (kein wählbarer Benutzername,
  keine neue Kennung nach außen), öffentlich lesbar wie ein Beitrag, enthält die Beiträge des Kontos mit
  `treffpunktart = persoenlich_und_ort`; Verlautbarungen erscheinen dort **nicht**.
- **E-MYS-183 — Verlautbarung.** Schalter im Composer „Nur auf dem Ortstreffpunkt veröffentlichen“ ⇒
  `treffpunktart = nur_ort`; der Beitrag fehlt auf dem persönlichen Treffpunkt, bleibt aber öffentlich
  (auch über die Adresse für Gäste lesbar). Nur Konten mit Heimatort dürfen veröffentlichen; gelesen und
  kommentiert werden darf auf jedem Ortstreffpunkt.
- **E-MYS-184 — Hashtags.** `#wort` im Text, Groß-/Kleinschreibung und Sonderzeichen werden ignoriert
  (normiert auf Kleinbuchstaben, nur Buchstaben/Ziffern), höchstens fünf je Beitrag, mehrere erlaubt.
  KI-Hashtags sind nur als Platzhalter vorgesehen (`quelle = ki` in `beitrag_hashtag`); im Grundgerüst
  vergibt **keine** KI Hashtags.
- **E-MYS-185 — Gruppen.** Drei Sichtbarkeiten: `oeffentlich_kommentierbar`, `oeffentlich_lesbar`, `privat`
  (nur Mitglieder). Der Name ist **eindeutig, solange die Gruppe öffentlich ist**; private Gruppen dürfen
  jeden Namen tragen. Öffentliche Gruppen erscheinen auf dem Ortstreffpunkt ihres Ortes. Inhalte bleiben in
  mys; Mitgliedschaft und Gruppenbezug gehen als geschlossene RWI-Verhältnisse hinaus (E-MYS-178).

### 2. `README.md` fortschreiben

- **§ 1.7** (Zusammenarbeit mit dem RWI): den Satz „kein Privatnachrichten-Verkehr über den RWI“ ersetzen
  durch die Regel aus E-MYS-178 — **Inhalte nie, Beziehungen immer** (auch private, geschlossen, zwischen
  pseudonymen internen Knoten). RWI-Stand **2.5** nennen.
- **§ 1.8** (Leitbild der Oberfläche): um die Treffpunkte ergänzen (persönlich, Ort, Thema, Gruppe), um die
  Relevanz-Regel aus E-MYS-181 und um die Wortwahl aus E-MYS-179. Der bestehende Satz zur festen
  Reihenfolge ohne Ranking wird zur vollständigen Regel (vier Stufen).
- **§ 2, P5 und der Absatz danach** (Zeilen ~255/260): „kein Ranking, keine Empfehlungen“ → „**keine
  persönliche Empfehlung**; die Reihenfolge der Ortstreffpunkt folgt einer für alle gleichen, offen
  erklärten Regel (§ 1.8)“. Der Satz darf nicht mehr absolut „kein Ranking“ behaupten — sonst steht
  doppelte Wahrheit im Vertrag.
- **§ 5.3 und § 5.4** (Zeilen ~702/~725): auf **RWI-Vertrag 2.5** ziehen: `meta.schema` 2.5,
  23 Bezugsarten (`verfasser`, `thema`, `kontakt` symmetrisch, `blockiert`), interne Knoten dürfen
  `oeffentlich` **oder** `geschlossen` sein (Z13), `verbindungen`/`verbindungen_oeffentlich` im
  Knotenabruf, `PUT` mit `quelle` nur mit `X-Rwi-Schluessel` (401). Fundstellen im RWI:
  `datastructure.md` Fassungszeile 2.5 (Zeile ~408) und Z13 (Zeile ~355), `docs/02-api-vertrag.md`
  (X-Rwi-Schluessel, Zeilen ~183/215/222/232). Unbelegtes als Vorschlag markieren.
- **§ 7.3** (Stufe 2) und **§ 9** (Fahrplan): die Pakete **WP-13** aufnehmen (13-01 Doku … 13-08 Nachzug;
  Grundgerüst = 13-01 … 13-05). Keine erfundenen Kennungen, nur die aus diesem Auftrag.
- **§ 7.5** („Was mys ausdrücklich nicht tut“): „für dich“-Liste und „kein Ranking“ fortschreiben —
  eine feste Reihenfolge ist erlaubt (E-MYS-181), eine persönliche Empfehlung, Werbung, Endlos-Schleife und
  Zählung von Freundschaften bleiben ausgeschlossen.
- **§ 11 Begriffe**: Treffpunkt (persönlich/Ort/Thema/Gruppe), Verlautbarung, Hashtag, Lesung, Relevanz,
  Gruppe, Verbundenheit, Fähigkeit — je ein Satz.
- **§ 14 Änderungsprotokoll**: eine Zeile mit Datum 01.01.2027 und Verweis auf E-MYS-178 … 185.
- Wortwahl-Treffer aus § 0: „Pinnwand“ überall dort ersetzen, wo es die Seite meint (Ortsseite =
  Ortstreffpunkt); „Aushang“ nur da lassen, wo es als Altbegriff erklärt wird.

### 3. `uistructure.md` fortschreiben

- **§ 1 Wortwahl**: Tabelle um die Treffpunkt-Zeilen ergänzen, „Pinnwand“ als gestrichen markieren
  (`Nachbarschaft`/`Neuigkeiten` bleiben als Bereichsnamen).
- **§ 3 Übersicht A1–A11**: vier Zeilen **A13 persönlicher Treffpunkt**, **A14 Ortstreffpunkt**,
  **A15 Thementreffpunkt**, **A16 Gruppe** mit Stufe `2.5 (geplant)` und M-Kennungen nur, wo sie schon
  existieren (M01, M05, M10–M13, M16, M18, M23, M32–M34) — keine neuen M-Nummern erfinden.
- Neue Detailabschnitte am Ende (Muster von § 19 „A12 Für dich“): **§ 20 A13**, **§ 21 A14**, **§ 22 A15**,
  **§ 23 A16**. Je Abschnitt: Zweck, Bedienteile mit sichtbarem Text, Zustände (leer, Gast, kein Ort),
  Abnahmepunkte, zwei Gegenproben. Inhalte:
  - A13: Beiträge des Kontos, Kopf mit Anzeigename und Heimatort, Verweis auf Antworten; keine
    Verlautbarungen; Verweis „Alle Beiträge des Ortes“ → A14.
  - A14: Liste mit Überschrift (falls vorhanden) und den **ersten 200 Zeichen**, Klick öffnet A3 und zählt
    eine Lesung (nur angemeldet, E-MYS-180); ein Satz erklärt die Reihenfolge (E-MYS-181); Filter nach Art,
    Zeitraum und Thema, Stichwortsuche wie A2; Verlautbarungen sind als solche gekennzeichnet; Schalter
    „Nur auf dem Ortstreffpunkt veröffentlichen“ führt zu A4 mit Vorauswahl (E-MYS-183).
  - A15: `/thema/<tag>` mit Umschalter „nur mein Ort / überall“; leerer Zustand erklärt sich; Hashtags im
    Text sind anklickbar (E-MYS-184).
  - A16: Gruppe anlegen (Name, Sichtbarkeit, Ort), Gruppentreffpunkt mit Beiträgen, Mitgliederliste,
    „Beitreten“/„Verlassen“; Namensgleichheit bei öffentlichen Gruppen wird vor dem Anlegen geprüft und
    verständlich gemeldet (E-MYS-185).
- **§ 7 A6**: bei „Meine Voreinstellungen“ den **Umkreis** (Radius) als `[VOR]` ergänzen, Umsetzung in
  `MYS-13-08`.
- **§ 10 Offene Entscheidungen**: Einträge zu „Ranking“/„Pinnwand“ fortschreiben statt stehen lassen
  (Verweis auf E-MYS-179/181).

### 4. `datastructure.md` — Zielbild als Vertrag, `[VOR]`

Neuer Abschnitt **§ 53 „Treffpunkte, Hashtags, Lesungen, Gruppen (Stufe 2.5)“** am Ende, mit der
Kennzeichnung „Vertrag; umgesetzt in MYS-13-02 (Daten und Dienst), 13-03 … 13-06 (Oberfläche), 13-07
(Kontakte), 13-08 (Radius, Nachzug)“. Kein SQL, das schon gebaut wäre — Zielbild in der Sprache der
vorhandenen Abschnitte:

- `beitrag.treffpunktart text NOT NULL DEFAULT 'persoenlich_und_ort'`, `CHECK IN ('persoenlich_und_ort','nur_ort')`;
  `nur_ort` = Verlautbarung (E-MYS-183).
- `beitrag.ueberschrift text NULL` (höchstens 120 Zeichen, optional) — die Liste zeigt Überschrift
  (falls vorhanden) und die ersten 200 Zeichen.
- `hashtag(id bigint, tag text NOT NULL UNIQUE, angelegt_am timestamptz)`; `tag` normiert (klein, nur
  Buchstaben/Ziffern, ohne `#`).
- `beitrag_hashtag(beitrag_id, hashtag_id, quelle text NOT NULL CHECK IN ('user','ki'), PRIMARY KEY (beitrag_id, hashtag_id))`,
  höchstens fünf Zeilen mit `quelle = 'user'` je Beitrag (Regel im Dienst).
- `beitrag_lesung(beitrag_id, konto_id, gelesen_am, PRIMARY KEY (beitrag_id, konto_id))`, Index auf
  `(beitrag_id)`; Zähler = `COUNT(*)`, keine Zählspalte (E-MYS-180).
- `gruppe(id, name text NOT NULL, name_norm text NOT NULL, sichtbarkeit text NOT NULL CHECK IN
  ('oeffentlich_kommentierbar','oeffentlich_lesbar','privat'), ersteller_konto_id, ort_id, angelegt_am)`;
  eindeutig nur für öffentliche Gruppen: **Teilindex** `UNIQUE (name_norm) WHERE sichtbarkeit <> 'privat'`.
  `gruppe_mitglied(gruppe_id, konto_id, rolle, beitritt_am)`.
- RWI-Verhältnisse aus mys (Träger → Mitglied): `verfasser` (Beitrag → Konto), `standort_von`
  (Beitrag → Ort), `thema` (Thema-Knoten → Beitrag), `kontakt`, `blockiert`, `chat_teilnehmer`,
  `chat_nachricht`, `chat_zu`. Interne Knoten: `mys|konto:<id>`, `mys|ort:<id>`, `mys|thema:<tag>`,
  `mys|gruppe:<id>`, `mys|gespraech:<id>`, `mys|beitrag:<id>`; Kennung UUIDv5 über `Kennung.Namensraum`
  mit `"anwendung:mys|<schluessel>"` (das NuGet-Paket 0.1.0 kennt `Kennung.AusAnwendung` nicht).
  `thema`-Knoten sind `oeffentlich`, alle übrigen `geschlossen`.
- Hinweis: `rwi_nachhol` bleibt die Nachhol-Liste; Inhalte gehen nie hinaus (E-MYS-178).

### 5. `docs/01-mys-schnittstelle.md` § 10

Auf RWI-Vertrag 2.5 ziehen: Schema, 23 Bezugsarten, `X-Rwi-Schluessel` (401 bei `PUT`/`DELETE` interner
Knoten), `verbindungen`/`verbindungen_oeffentlich`, Z13 (interne Knoten dürfen öffentlich sein), und die
neue Grundregel aus E-MYS-178 (auch private Beziehungen als geschlossene RWI-Verhältnisse). Fundstellen im
RWI nennen (Datei + Abschnitt). Ältere Sätze, die Chats und Kontakte ausdrücklich aus dem RWI heraushalten,
fortschreiben — nicht löschen, sondern mit „abgelöst durch E-MYS-178 (01.01.2027)“ versehen.

### 6. Abnahme (Pflicht im Bericht)

1. Trefferzahlen aus § 0 vorher/nachher, je Datei; `grep -c "Pinnwand"` in `README.md` und `uistructure.md`
   mit der Zahl der **erlaubten** Reststellen (nur Altbegriff-Erklärungen).
2. Beleg, dass kein Satz mehr absolut „kein Ranking“ oder „keine Empfehlungen“ behauptet
   (`grep -n "kein Ranking\|keine Empfehlung" README.md`).
3. Beleg, dass E-MYS-151 als abgelöst gekennzeichnet ist und E-MYS-178 … 185 vorhanden sind
   (`grep -c "E-MYS-1[78][0-9]" docs/entscheidungen.md`).
4. Beleg, dass **keine** Programmdatei angefasst wurde: `git status --short` und
   `find . -newermt '-2 hours' -type f -not -path '*/bin/*' -not -path '*/obj/*' -not -path './.git/*'`
   dürfen nur die fünf erlaubten Dokumente (und `AUFTRAG.md`/`BERICHT.md`) zeigen.
5. `git diff --stat`, je Datei die Änderung in drei Sätzen.
6. Ein Absatz „Widerspruchsfreiheit“: welche Gegenstellen geprüft und wie sie aufgelöst wurden; offene
   Punkte ausdrücklich benennen (z. B. Kartenansicht, KI-Hashtags, Medien — alle `[VOR]`).
7. Status `FERTIG` oder `BLOCKIERT`.
