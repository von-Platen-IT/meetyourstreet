# Protokoll WP-05c Teil 1: Initiative und Mitgliedschaft — Datenhaltung, Kern und Abläufe (M33, M37)

Kennung: MYS-05C-01 · Rolle: Datenhaltung (V0) und Kern · 26.12.2026

## Umfang

Umgesetzt sind die Tabellen `initiative` und `initiative_mitglied` nach `datastructure.md` Teil 4
§ 40, die Kernregeln und die Abläufe für Gründen, Beitreten, Austreten, Abschließen/Weiterführen
und Schließen. **Keine** HTTP-Endpunkte, **kein** SignalR, **kein** RWI-Aufruf, **keine**
Oberfläche, **keine** Terminwahl und kein Kalender, **kein** Nachrichtenversand im Gruppenraum.
`src/Mys.Web`, `README.md`, `datastructure.md`, `uistructure.md`, `abbildung-rwi.md` und
`docs/entscheidungen.md` blieben unverändert.

## Bausteine

- `db/mys-schema.sql`: Tabellen `initiative` und `initiative_mitglied` vor `gespraech` angelegt;
  `gespraech.initiative_id` hat jetzt die Fremdschlüsselbedingung auf `initiative`. Indizes nach
  § 45: `ix_initiative_zustand`, `ux_initiative_mitglied_aktiv` (partiell, `gueltig_bis IS NULL`),
  `ix_initiative_mitglied_konto`, `ix_initiative_mitglied_rolle`; `ursprung_beitrag_id` eindeutig.
- `src/Mys.Core/InitiativeRegeln.cs` (neu): Zustände (`aktiv`, `abgeschlossen`, `geschlossen`),
  Rollen (`mitglied`, `leitung`), `IstZustand`, `IstRolle`, `IstUebergangErlaubt`,
  `TitelZielGueltig`, `NimmtNeueMitgliederAn`, `DarfLesenUndSchreiben`, `DarfLeitung`,
  `LeitungGueltig`. Kommentar und Regel halten fest: eine Zusage (M32) ist kein Beitritt.
- `src/Mys.Data/InitiativeEintrag.cs` (neu): `InitiativeEintrag` und
  `InitiativeMitgliedEintrag` mit den Feldern aus § 40.
- `src/Mys.Data/InitiativeRepository.cs` (neu): `AnlegenAsync` (Initiative, Leitung-Mitgliedschaft
  und Gruppenraum in einer Transaktion), `LesenAsync`, `ZuUrsprungsbeitragAsync`,
  `ListeAktiverAsync`, `MitgliedAnlegenAsync`, `AktivesMitgliedAsync`, `MitgliedLesenAsync`,
  `MitgliederAsync`, `AustrittAsync`, `ZustandSetzenAsync`, `TitelZielSetzenAsync`,
  `LeitungSetzenAsync`, `AlleMitgliedschaftenBeendenAsync`, `ErgebnisBeitragSetzenAsync`,
  `GruppenraumAsync`.
- `src/Mys.Data/InitiativeAblaeufe.cs` (neu): `GruendenAsync`, `BeitretenAsync`, `AustretenAsync`,
  `TitelZielAendernAsync`, `AbschliessenAsync`, `WeiterfuehrenAsync`, `SchliessenAsync`. Alle
  Abläufe rufen nur die vorhandenen Repositories auf.
- `tests/Mys.Tests/InitiativeTests.cs` (neu): 18 Tests mit echter Prüfdatenbank.
- In allen vorhandenen `tests/Mys.Tests/*.cs` die `DROP TABLE IF EXISTS …`-Zeile um
  `initiative_mitglied, initiative` ergänzt (nur diese Zeile).

## Übergänge: Beispiel und Gegenbeispiel

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Gründen | Eigener, veröffentlichter Beitrag → Initiative mit eigener `initiative_id`, eine Leitung-Mitgliedschaft, genau ein Gruppenraum (`art = gruppe`, eine Zeile), Gründer als Teilnehmer `rolle = leitung`. (Test `GruendenAusEigenemVeroeffentlichtenBeitrag`) | Fremder Beitrag → abgewiesen; unveröffentlichter eigener Beitrag → abgewiesen. (Tests `GruendenFremderBeitragAbgewiesen`, `GruendenUnveroeffentlichterBeitragAbgewiesen`) |
| Gründen idempotent | Zweiter Aufruf → dieselbe Initiative, `Neu = false`, eine Zeile. (Test `GruendenZweiterAufrufLiefertDieselbeInitiative`) | Es entsteht kein zweites `ursprung_beitrag_id`. |
| Beitreten | Erste Mitgliedschaft neu; doppelter Beitritt → keine zweite aktive Zeile. (Test `BeitretenErsteMitgliedschaftNeuUndDoppeltKeineZweiteAktiveZeile`) | Abgeschlossene oder geschlossene Initiative → abgewiesen. (Test `BeitretenAbgeschlossenOderGeschlossenAbgewiesen`) |
| Austreten | Setzt `gueltig_bis`/`ausgetreten_am`; die Gruppenteilnahme endet. (Test `AustretenSetztGueltigBisUndBeendetGruppenteilnahme`) | Erneuter Beitritt legt eine neue Zeile mit neuer `gueltig_von` an, die alte bleibt. (Test `ErneuterBeitrittNachAustrittNeueZeileAlteBleibt`) |
| Abschluss | Nur Leitung; `abgeschlossen` setzt `abgeschlossen_am`, bleibt in der Liste auffindbar. (Test `AbschlussNurLeitungUndBleibtAuffindbar`) | Ein Mitglied → abgewiesen; abgeschlossene Initiative nimmt keine neuen Mitglieder auf. |
| Ergebnisbeitrag | Eigener, bereits veröffentlichter Beitrag → `ergebnis_beitrag_id` gesetzt. (Test `AbschlussMitErgebnisbeitragNurEigenerVeroeffentlichter`) | Fremder oder unveröffentlichter Beitrag → abgewiesen; keine automatische Veröffentlichung. |
| Weiterführen | Nur Leitung; `abgeschlossen` → `aktiv`, `abgeschlossen_am` geleert. (Test `WeiterfuehrenNurLeitungAbgeschlossenZuAktiv`) | Ein Dritter → abgewiesen. |
| Schließen | Nur Leitung; `geschlossen_am` gesetzt, alle Mitgliedschaften beendet, Gruppenraum `beendet`, alle Teilnehmer beendet. (Test `SchliessenBeendetAlleMitgliedschaftenUndGruppenraum`) | Ein Mitglied → abgewiesen. |
| Titel/Ziel ändern | Nur Leitung; nicht leer. (Test `TitelZielAendernNurLeitungUndNichtLeer`) | Ein Mitglied oder leerer Titel → abgewiesen. |
| Zusage ist kein Beitritt | Zusage (M32) öffnet weder Mitgliedschaft noch Gruppenraum. (Test `ZusageOeffnetWederMitgliedschaftNochGruppenraum`) | `initiative_mitglied` und `gespraech_teilnehmer` bleiben unberührt. |
| Datengegenprobe | Jede Spalte aus § 40 ist im SQL vorhanden und umgekehrt; `gespraech.initiative_id` hat die Fremdschlüsselbedingung. (Tests `SchemaEnthaeltInitiativeUndMitgliedMitSpalten`, `GespraechInitiativeIdHatFremdschluessel`) | Doppelte aktive Mitgliedschaft wird von der Datenbank abgewiesen. (Test `DoppelteAktiveMitgliedschaftWirdVonDerDatenbankAbgewiesen`) |
| Kein RWI-Aufruf | `InitiativeAblaeufe` und `InitiativeRepository` halten kein `IRwiZugriff`-Feld. (Test `InitiativeAblaeufeNutzenKeinenRwiZugriff`) | — |

## Ausgeführte Prüfläufe

- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **182 gesamt, 182 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (1m 20s).
  Davon 18 neue Tests in `tests/Mys.Tests/InitiativeTests.cs`; die bisherigen 164 Tests bleiben grün.

## Offene Punkte

- HTTP-Endpunkte, SignalR und Oberfläche folgen in späteren Paketen.
- Leitungswechsel mit Zustimmung (INITIATIVE-02) bleibt offen; Löschfristen (INITIATIVE-01)
  bleiben `[OFF]` (Betriebsdokumentation WP-09).
- Terminwahl und Kalender (M35/M36) folgen später.
