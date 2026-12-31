# Rückmeldung von Zoo Code

Kennung: MYS-12-06A
Status: FERTIG

## Auftrag

WP-12-06A: RWI-Verhältnisse schreiben (Naht, Dienstschlüssel, Kommentar-Thread, ohne Oberfläche) —
Doku zuerst (`datastructure.md` § 52, `db/mys-schema.sql`, `docs/01` § 10, `README.md` § 1.7/1.8,
`docs/06`), dann Kern (`IRwiVerhaeltnisse`, Kennungsrechnung nach Z4), Web (`HttpRwiVerhaeltnisse`,
`X-Rwi-Schluessel`), Daten (`rwi_nachhol`, `RwiNachholRepository`, `RwiVerhaeltnisAblaeufe`,
Haken in `BeitragAblaeufe`) und die Prüfungen in `tests/Mys.Tests/RwiVerhaeltnisTests.cs`.
Nicht in diesem Paket: geschlossene Unterhaltungen (12-06B), Oberfläche (`sw.js` bleibt `'v9'`),
`IRwiZugriff` unverändert. Einzelheiten in `AUFTRAG.md` (Kennung MYS-12-06A).

## Umsetzung

**Doku zuerst**
- `datastructure.md` Z. 3 (Fassung 0.10 → 0.11), § 52 ab Z. 978: gebauter Stand, Tabelle `rwi_nachhol` mit Spalten und Indizes, Rechenweg der Verhältnis-Kennung, Träger/Mitglied, Eintragung erst nach Veröffentlichung.
- `db/mys-schema.sql` Z. 692–716: `CREATE TABLE IF NOT EXISTS rwi_nachhol` mit allen Spalten, `ix_rwi_nachhol_offen`, `ux_rwi_nachhol_offen`.
- `docs/01-mys-schnittstelle.md` Z. 3 (Fassung 0.23 → 0.24), Z. 26 „Pinnwand lesen“ → „Beiträge lesen“, Z. 115 „reine Ansicht A2 (Pinnwand, ‚Ältere laden‘)“ → „(Beiträge, ‚Ältere laden‘)“, § 10 ab Z. 256 auf den gebauten Stand (Naht `IRwiVerhaeltnisse`, Nachhol-Liste, `[ENT] E-MYS-150`).
- `README.md` Z. 3 (Fassung 0.11 → 0.12), § 1.7 Z. 181–186 um den Satz zu Kommentarverhältnissen/`12-06B` ergänzt, § 1.8 Z. 219–225 `12-06` in `12-06A` und `12-06B` aufgeteilt.
- `docs/06-betrieb-fuer-fremde.md` Z. 3 (Kopfzeile Fassung 0.0.1 ergänzt), Z. 112 Zeile `MeetYourStreet:RwiDienstschluessel` / `MeetYourStreet__RwiDienstschluessel`.

**Kern**
- `src/Mys.Core/Rwi/IRwiVerhaeltnisse.cs` (neu, Z. 1–50): `RwiVerhaeltnisErgebnis`, `RwiVerhaeltnis`, `RwiMitglied`, `IRwiVerhaeltnisse`.
- `src/Mys.Core/Rwi/VerhaeltnisKennung.cs` (neu, Z. 1–45): UUIDv5 nach Z4, `Kommentar(Guid elternbeitragId)`.

**Web**
- `src/Mys.Web/Rwi/HttpRwiVerhaeltnisse.cs` (neu, Z. 1–160): HTTP-Umsetzung, `X-Rwi-Schluessel` je Anfrage, camelCase-Rumpf, Fehlerabbildung.
- `src/Mys.Web/Rwi/HttpRwiZugriff.cs` Z. 21–28: optionaler Dienstschlüssel, Kopfzeile über `DefaultRequestHeaders`.
- `src/Mys.Web/DependencyInjection.cs` Z. 37–48: `IRwiVerhaeltnisse` nur mit tauglicher `RwiAdresse`, Schlüssel aus `MeetYourStreet:RwiDienstschluessel`.

**Daten und Ablauf**
- `src/Mys.Data/RwiNachholRepository.cs` (neu, Z. 1–100): `EintragenAsync` (idempotent), `OffeneLesenAsync`, `VersuchenAsync`.
- `src/Mys.Data/RwiVerhaeltnisAblaeufe.cs` (neu, Z. 1–160): `EinreihenAntwortAsync`, `EinreihenWiderrufAsync`, `NachholenAsync` (bei `NichtGefunden` einmal `VerhaeltnisAnlegenAsync` und erneut anhängen; kein Fehler nach außen).
- `src/Mys.Data/BeitragAblaeufe.cs` Z. 54–70 (Feld/Konstruktor mit optionalem `RwiVerhaeltnisAblaeufe?`), Z. 327–365 (`VeroeffentlichenAsync` reiht nach Erfolg ein), Z. 375–415 (`WiderrufenAsync` reiht nach Erfolg ein), Z. 547–560 (fehlertolerante Hilfsmethode).
- `src/Mys.Data/DependencyInjection.cs` Z. 24–40: `RwiNachholRepository`, `RwiVerhaeltnisAblaeufe`, `IRwiVerhaeltnisse` in `BeitragAblaeufe`.

**Aufräum-Blöcke**
- 47 Dateien unter `tests/Mys.Tests/` um `rwi_nachhol` im `DROP TABLE IF EXISTS`-Block ergänzt (alphabetisch nach `rolle`).

**Prüfungen**
- `tests/Mys.Tests/RwiVerhaeltnisTests.cs` (neu, Z. 1–450): 9 Prüffälle (Antwort veröffentlicht, Wiederholung, Ausfall, `NichtGefunden`, Widerruf, ohne Naht, keine Inhalte, fester UUIDv5-Vektor, Dienstschlüssel/Verdrahtung).

## Belege

- `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = **47**.
- `grep -l "DROP[[:space:]]*TABLE IF EXISTS.*rwi_nachhol" tests/Mys.Tests/*.cs | wc -l` = **47**.
- `dotnet build Mys.slnx`: **0 Warnungen, 0 Fehler**.
- Voller Lauf mit eigener Prüfdatenbank (Port 5436, `mys_test`): **437 gesamt, 0 fehlgeschlagen, 0 übersprungen** (Dauer 419 s). Die Einheit wurde direkt gefahren (`dotnet tests/Mys.Tests/bin/Debug/net10.0/Mys.Tests.dll`), weil `dotnet test --solution` im Zeitfenster nicht abschloss.
- UUIDv5-Umsetzung: eigene Datei `VerhaeltnisKennung.cs`, SHA-1, Version 5, Variante RFC 4122, `TryWriteBytes(bigEndian: true)` und `new Guid(uuidBytes, bigEndian: true)`, Namensraum `Kennung.Namensraum`, Präfix `anwendung:mys|`. Fester Vektor: `0190f0e0-0000-7000-8000-000000000001` → `27a0820e-a23e-54ef-a5cc-8366bfceab4a`; Gegenprobe `…0002` → `aa54bf88-925d-5f37-9d75-f3f29e2ac958`.
- Geänderte Dateien: **63** (5 Doku, 9 Quell-/Konfigurationsdateien, 1 neue Prüfdatei, 47 Aufräum-Blöcke, `BERICHT.md`).

## Eigene Entscheidungen `[ENT]`

- `VerhaeltnisKennung.cs` als eigene Datei statt Methoden in `Kennungsrechner.cs` (Auftrag ließ die Wahl).
- `Kennung.KennungAnwendung` fehlt im eingebundenen Paket 0.1.0; das Präfix `"anwendung:"` steht deshalb als Konstante in `VerhaeltnisKennung`.
- `LoeschenAsync` deckt den Verhältnis-Widerruf über `WiderrufenAsync` ab; kein zusätzlicher Aufruf in `LoeschenAsync`, um doppelte RWI-Aufrufe zu vermeiden.
- `HttpRwiZugriff` setzt die Kopfzeile über `DefaultRequestHeaders` im Konstruktor (gilt für jeden Aufruf); `HttpRwiVerhaeltnisse` setzt sie je Anfrage.
- `VerhaeltnisAnlegenAsync` sendet `sichtbarkeit = "oeffentlich"` und `mitglieder = []`.
- `docs/06-betrieb-fuer-fremde.md` hatte keine Fassung im Kopf; Kopfzeile `**Fassung:** 0.0.1 · **Stand:** 31.12.2026` ergänzt.
- `RwiNachholRepository.VersuchenAsync` nimmt `fehler` entgegen, erhöht `versuche` aber immer um 1 (wie im Auftrag).
- `RwiVerhaeltnisAblaeufe` reiht nur ein, wenn `rwi_kennung` als Guid lesbar ist; ungültige Kennungen werden nicht eingereiht.

## Offene Punkte (für 12-06B)

- Geschlossene Unterhaltungen (Chats) als RWI-Verhältnisse (`graph`/`chat_teilnehmer`, `baum`/`chat_nachricht`).
- Oberfläche für Kommentarverhältnisse (keine Datei unter `src/Mys.Web/wwwroot/` geändert, `sw.js` bleibt `'v9'`).
- Verlauf mit inline-Antworten (`12-07`).
- Initiative-, Termin- und Hilfe-Verhältnisse.
- `IRwiZugriff` und `Kennungsrechner.Versuche` bleiben unverändert.
