# Auftrag an Zoo Code

Kennung: MYS-11-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-11-0 · mys-Vertrag der RWI-Zusammenarbeit fortschreiben (nur Dokumente)

Rolle: **Dokumentation, kein Programmcode.** Grundlage: Betreiberentscheidungen 31.12.2026
`docs/entscheidungen.md` **E-MYS-140** (jede Verknüpfung öffentlicher Inhalte wird RWI-Verhältnis),
**E-MYS-141** (RWI bildet nur Beziehungen ab, keine Inhalte; Knoten sind Verweise auf Datensätze,
anwendungsintern über `quelle` + `schluessel`, geschlossene Welt) und **E-MYS-142** (Doku-Pflicht:
WP-11 beginnt mit der Vertragsdoku; Begriffe einheitlich). WP-10 (`MYS-10-01..03`) ist abgeschlossen
(E-MYS-143: 407/407 Tests grün, `sw.js` `'v6'`).

### Ziel

Den **mys-Anteil** des künftigen Vertrags schriftlich festlegen, damit der RWI-Lauf (eigener Ordner
`~/webprojects/rwi`, nicht Teil dieses Auftrags) und danach `MYS Stufe 2` gegen einen prüfbaren Text
arbeiten können. Reine Beschreibung des **Zielbilds**; was noch nicht gebaut ist, wird ausdrücklich als
geplant (`[VOR]` bzw. „geplant") gekennzeichnet.

1. **`README.md`:** In § 1 (Leitbild/Grundsätze) einen Abschnitt **„Zusammenarbeit mit dem RWI — mys
   führt die Inhalte, der RWI die Beziehungen"** einfügen: RWI = Graph und Register (Knoten = Verweise,
   Verhältnisse = Kanten), mys = Texte, Konten, Rechte, Moderation, Gruppen, private Nachrichten.
   Dazu ein kurzer Abschnitt **„Was in mys bleibt und was der RWI führt"** mit zwei Listen (bleibt:
   Beitragstext, Antworttext, Konto, Sitzung, Moderation, Meldung, Gruppe/Teilnehmer, Nachricht,
   Terminwahl-Stimmen; führt der RWI: Verknüpfungen wie Kommentar→Aushang, Kommentar→Kommentar,
   Initiative→Ursprung, Termin→Aushang — je als Verhältnis). Verweis auf E-MYS-140/141 und auf den
   RWI-Lauf (WP-11) sowie auf `datastructure.md` und `docs/01-mys-schnittstelle.md`. `[ENT]` setzen.
   Die bestehenden Aussagen zu E1/E2 (zwei Ablagen) und zum RWI-Ausfall nicht widersprechen, sondern
   fortschreiben.
2. **`datastructure.md`:** Neuer Abschnitt **„RWI-Bezug (Zielbild, geplant)"** mit
   - der Regel für **anwendungsinterne Knoten**: `quelle = 'mys'`, `schluessel = '<art>:<id>'`
     (Beispiele: `beitrag:4711`, `gespraech:12`, `nachricht:987`, `initiative:3`, `termin:5`),
     `guid = UUIDv5` über die Zeichenkette `mys|<art>:<id>` (ohne URL, ohne Heimatadresse) —
     deterministisch, doppelfrei, unabhängig vom Umzug; öffentliche Beiträge behalten zusätzlich ihre
     URL-Kennung wie heute;
   - einer Tabelle **„Bestand in mys → Zielbild RWI"** je Tabelle: `beitrag.elternbeitrag_id` →
     `baum`/`kommentar` (`eltern_guid`, `position` in Zehnerschritten), `gespraech`/
     `gespraech_teilnehmer`/`nachricht` → `graph`/`chat_teilnehmer` bzw. `baum`/`chat_nachricht`,
     `initiative`/`initiative_mitglied`, `termin`/`terminwahl`, `hilfegesuch`/`zusage` — jeweils mit
     Spalte „bleibt lokal (Inhalt)" und „wird Verhältnis (Bezug)";
   - dem Satz, dass **mys die Wahrheit über Inhalte und Rechte** behält und der RWI nur Verweise und
     Verhältnisse führt, sowie dass private Verhältnisse (Gruppen, Gespräche, Moderation) **nicht**
     exportiert werden;
   - einem Hinweis auf den **Widerruf**: Löschen eines Beitrags trägt ihn aus allen Verhältnissen aus
     (Zielbild, Nachhol-Liste bei RWI-Ausfall).
3. **`docs/01-mys-schnittstelle.md`:** Neuer Abschnitt **„RWI-Anbindung (Zielbild, geplant)"**:
   heutiger Stand (`IRwiZugriff.KarteAnlegenAsync` sendet nur `url`, `time`, `location`) und die
   geplante Erweiterung als Vertrag — `VerhaeltnisAnlegenAsync(art, bezeichnung, bezug)`,
   `MitgliedEintragenAsync(verhaeltnisGuid, knotenGuid, position, elternGuid, rolle)`,
   `MitgliedAustragenAsync(...)`; Kennungen deterministisch nach `datastructure.md`; Idempotenz
   (gleicher Aufruf zweimal = ein Verhältnis, ein Mitglied — kein 409-Fehler im Normalfall);
   **Verhalten bei RWI-Ausfall**: Speichern in mys gelingt weiter, der Export wird vorgemerkt und
   nachgeholt, der Nutzer sieht keinen Fehler; **Widerruf** trägt aus. Alle Feldnamen, die erst mit dem
   RWI-Lauf entstehen, als **Vorschlag** markieren (keine erfundene Zusage); Fassungszeile der Datei
   erhöhen und Stand-Datum fortschreiben.
4. **`docs/06-betrieb-fuer-fremde.md`:** Kurzer Abschnitt **„RWI-Anbindung"** (geplant): was der
   Betreiber einstellen muss (Adresse des RWI, Dienstschlüssel für geschlossene Knoten und
   Verhältnisse), dass mys auch **ohne** RWI vollständig bedienbar bleibt (Ausfallzustand), und dass
   ohne Dienstschlüssel keine anwendungsinternen Knoten gelesen werden können. Vorhandene Aussagen zur
   Heimatadresse/Betreiberangaben nicht ändern.

### Erlaubt / Ausgeschlossen

- Erlaubt: `README.md`, `datastructure.md`, `docs/01-mys-schnittstelle.md`,
  `docs/06-betrieb-fuer-fremde.md`, `BERICHT.md`.
- **Ausgeschlossen:** jeglicher Programmcode (`src/`, `wwwroot/`, `db/`, `tests/`), `uistructure.md`,
  `docs/entscheidungen.md`, Änderungen an `~/webprojects/rwi` (eigener Lauf), `demo.env`, Neustart oder
  Neuaufbau der Testinstanz (keine Codeänderung → nicht nötig).

### Abnahme (Nachweise im Bericht)

- Je Datei die eingefügten Abschnitte mit Überschrift und Zeilenzahl; `git diff --stat` der vier Dateien.
- Begriffe einheitlich verwendet (**Knoten**, **Verhältnis**, **Bezug**, **anwendungsinterner Knoten**,
  **geschlossene Welt**): `grep -c` je Begriff in den vier Dateien nennen.
- Widerspruchsfreiheit belegen: `grep -n "RWI" README.md | head -20` und die betroffenen Stellen in
  `datastructure.md` zeigen, dass die alten Aussagen (E1 zwei Ablagen, RWI-Ausfall, keine
  personenbezogene Kennung im RWI E30) weiter gelten und der neue Text sie nicht übersteuert.
- Nachweis, dass **nichts außerhalb der vier Dateien** geändert wurde:
  `find . -newermt '-3 hours' -type f -not -path '*/bin/*' -not -path '*/obj/*' -not -path './.git/*' -printf '%TH:%TM %p\n' | sort`
  (Hermes-eigene Dateien `AUFTRAG.md`, `BERICHT.md`, `docs/entscheidungen.md` abziehen).
- Kurzbericht, keine Folgeaufträge — Hermes prüft und führt weiter.
