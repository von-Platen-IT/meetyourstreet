# Auftrag an Zoo Code

Kennung: MYS-08-04
Freigabe: BEREIT
Auto-Weiter: JA

## WP-08d · Abnahmeprotokoll Teil 2: M21–M48, Nachtrag NFA-05, Abnahmeempfehlung

Rolle: **Dokument + Nachweis**. **MYS-08-03 ist geprüft und bestanden**: `docs/08-abnahmeprotokoll.md` vorhanden, Kopfzeile vollständig, Tabelle über alle NFA-01–NFA-11 und M01–M20, jede Zeile mit Beleg oder `offen` mit Grund, kein erfundener Prüffall (drei Stichproben wörtlich in den genannten Quellen gefunden), keine Codeänderung. Dieses Paket setzt Teil 2 fort (E-MYS-111, E-MYS-112). **Kein Programmcode, keine Schemaänderung, kein Umbau** — nur die Protokolldatei fortschreiben.

### Ziel

Fortschreiben von `docs/08-abnahmeprotokoll.md` (Kopfzeile auf **Fassung 0.8 · 27.12.2026 · WP-08d**; Teil-1-Abschnitte unverändert lassen, außer dem Nachtrag unten):

1. Neuer **Abschnitt 3 „Muss-, Soll- und Kann-Anforderungen der Stufe 1 (M21–M48)“** als Tabelle wie in Teil 1 (Nr., Kurztext, **Beleg**, **Stand**, Bemerkung) über **alle** M21–M48 nach README § 7.2. Die Nummern M21–M48 stehen in README § 7.2 in zwei Tabellen (Muss-Zeilen M21–M48 sowie die Soll-/Kann-Zeilen M22, M24, M28–M31, M39–M42); beide heranziehen, Kennungen und Kurztexte **wörtlich** gegen die Quellenzeile halten.
   - Belege wie in Teil 1: vorhandene Prüffälle in `tests/Mys.Tests/` (Name nennen), maßgebliche Stellen in `datastructure.md`/`uistructure.md`/`docs/01-mys-schnittstelle.md`/`docs/wp-06-pruefprotokoll.md`/`docs/wp-06a…06e-pruefprotokoll.md`/`docs/wp-07-verbraucherprobe.md`, sowie `docs/entscheidungen.md` (E-Kennung) — je mit konkreter Fundstelle.
   - Was nur mit echter Installation, echtem Gerät/Browser oder einer Person abnehmbar ist (typisch M20 ist schon Teil 1; hier M25/M26-Moderation im Ernstfall, M28 Einbau in ein fremdes Projekt, M29/M30 Ausbaustufen, M43–M48 Echtzeit/Installation/Netzausfall/Fremdeinbau, Fälle mit echter Sitzung/echtem Zweitgerät), ausdrücklich als `offen` mit Grund führen und den zuständigen Arbeitspaket-Verweis (z. B. WP-06e, WP-07, WP-09) nennen.
   - **Nur vorhandene Belege nennen. Kein erfundener Prüffall, keine erfundene Fundstelle, keine Zahl ohne Quelle.**
2. Neuer **Abschnitt 4 „Abnahmeempfehlung“**: knappe Empfehlung (Stufe 1 abnehmbar ja/nein/mit Vorbehalt), Liste der noch `offenen` Anforderungen mit Grund und dem Arbeitspaket, das sie schließt, und Hinweis auf die äußeren Grenzen (echte Geräte-/Personenprobe durch Bernd, Produktivbetrieb/Veröffentlichung).
3. **Nachtrag zu Teil 1, nur die Zeile NFA-05:** NFA-05 enthält neben der Abnahme mit einer Person auch objektiv prüfbare Teile (Schriftgröße ≥ 16 px, Ziele ≥ 44 px, Kontrast AA, Bedienbarkeit ohne Maus). Ergänze in der Zeile NFA-05 einen Beleg für diese objektiven Teile **aus den ausgelieferten Dateien** (z. B. `src/Mys.Web/wwwroot/` bzw. die örtlichen Fassungen in `wwwroot/lib/`, mit Datei und Fundstelle) — oder, falls dafür kein Nachweis vorhanden ist, formuliere den Grund ausdrücklich („im Testbestand kein Prüflauf; Grund: …“). Der Personenteil bleibt `offen`.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen“ ändern. Kein Code, keine neue Tabelle, keine Änderung an `src/`, `tests/`, `datastructure.md`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `db/`, `artifacts/`, `messungen/`, am RWI oder an der Verbraucherkopie. Teil 1 bleibt inhaltlich unverändert (außer dem Nachtrag zu NFA-05).
- Belegangaben wörtlich aus dem Projekt (Dateiname + Abschnitt + Prüffallname).
- Geräte-/Browser-/Personenproben nur mit echtem Ergebnis als `belegt`; sonst `offen` mit Grund.
- Keine Geheimnisse, keine echten Daten, keine fremde Betreiberadresse in der Protokolldatei.

### Erlaubte Änderungen

`docs/08-abnahmeprotokoll.md` (fortschreiben), `BERICHT.md`.

### Abnahme

- `docs/08-abnahmeprotokoll.md` enthält die Abschnitte 3 (Tabelle über **alle** M21–M48) und 4 (Abnahmeempfehlung); Kopfzeile nennt WP-08d; jede Zeile mit Beleg oder `offen` mit Grund; keine erfundene Fundstelle (Stichprobe: drei Zeilen müssen sich in der genannten Stelle wörtlich wiederfinden).
- Nachtrag NFA-05 vorhanden: objektive Teile belegt **oder** mit ausdrücklichem Grund als nicht belegbar geführt.
- Keine Codeänderung; `dotnet build`/`dotnet test` sind dafür nicht erforderlich (werden sie ausgeführt, Ergebnis melden).
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
