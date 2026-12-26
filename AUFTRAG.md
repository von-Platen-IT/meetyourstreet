# Auftrag an Zoo Code

Kennung: MYS-05C-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05c · Teil 1: Initiative und Mitgliedschaft — Datenhaltung, Kern und Abläufe (M33, M37)

Rolle: Datenhaltung (V0) und Kern. WP-05b ist mit MYS-05B-02 abgenommen. Dieser Teil legt die beiden
Tabellen `initiative` und `initiative_mitglied` nach `datastructure.md` Teil 4 § 40 an, dazu die
Kernregeln und die Abläufe für **Gründen, Beitreten, Austreten, Abschließen/Weiterführen und
Schließen**. **Keine** HTTP-Endpunkte, **kein** SignalR, **kein** RWI-Aufruf, **keine** Oberfläche,
**keine** Terminwahl und kein Kalender (M35/M36 folgen später), **kein** Nachrichtenversand im
Gruppenraum (Nachrichten sind bereits vorhanden und bleiben unberührt).

**Vorab — Schritt 0:** `datastructure.md` Teil 4 § 40, § 38 und § 45 sind maßgeblich; es wird **kein**
neues Feld erfunden. `db/mys-schema.sql` ist die ausführbare Form; die Gegenprobe erfolgt in beide
Richtungen (keine Spalte im SQL, die in § 40 fehlt, und keine Spalte dort, die im SQL fehlt).

**Erlaubte Änderungen (nur diese Dateien):**
- `db/mys-schema.sql` — die Tabellen `initiative` und `initiative_mitglied` anlegen (Spalten, Typen,
  Prüfungen und Indizes genau nach § 40/§ 45); die Tabellen **vor** `gespraech` oder per `ALTER TABLE`
  so anlegen, dass der vorhandene Fremdverweis `gespraech.initiative_id` gültig wird — den Kommentar
  „Fremdverweis auf initiative folgt mit WP-05c…“ entfernen und die Fremdschlüsselbedingung setzen.
  Suchwege/Indizes nach § 45: `initiative(zustand, erstellt_am, initiative_id)`,
  `initiative(ursprung_beitrag_id)` (eindeutig), `initiative_mitglied(konto_id, gueltig_bis)`,
  `initiative_mitglied(initiative_id, rolle, gueltig_bis)`. Eindeutig: `ursprung_beitrag_id`;
  aktive Mitgliedschaft je `(initiative_id, konto_id)`.
- `src/Mys.Core/InitiativeRegeln.cs` — **neu**, im Stil von `ZusageRegeln.cs`/`HilfeRegeln.cs`:
  Zustände (`aktiv`, `abgeschlossen`, `geschlossen`), Rollen (`mitglied`, `leitung`),
  `IstZustand`/`IstRolle`, zulässige Zustandsübergänge, `TitelZielGueltig` (nicht leer),
  `NimmtNeueMitgliederAn` (nur `aktiv`), `DarfLesenUndSchreiben` (nur aktive Mitgliedschaft),
  `DarfLeitung` sowie `LeitungGueltig`. Eine **Zusage ist kein Beitritt** (M32) — hier ausdrücklich
  als Kommentar und Regel festhalten.
- `src/Mys.Data/InitiativeEintrag.cs` — **neu**: `InitiativeEintrag` und
  `InitiativeMitgliedEintrag` (Felder wie § 40, inkl. `rolle`, `gueltig_von`, `gueltig_bis`,
  `ausgetreten_am`, `beitritt_am`).
- `src/Mys.Data/InitiativeRepository.cs` — **neu**: `AnlegenAsync` legt die Initiative **und** die
  Leitung-Mitgliedschaft **und** den Gruppenraum an (in einer Transaktion); `LesenAsync`,
  `ZuUrsprungsbeitragAsync`, `ListeAktiverAsync`, `MitgliedAnlegenAsync` (neue Zeile mit neuer
  `gueltig_von`; keine zweite **aktive** Zeile), `AktivesMitgliedAsync`, `MitgliedLesenAsync`,
  `MitgliederAsync` (nach `beitritt_am`, dann `konto_id`), `AustrittAsync` (setzt
  `gueltig_bis`/`ausgetreten_am`), `ZustandSetzenAsync`, `LeitungSetzenAsync` (nur auf ein aktives
  Mitglied), `AlleMitgliedschaftenBeendenAsync`, `ErgebnisBeitragSetzenAsync`.
- `src/Mys.Data/InitiativeAblaeufe.cs` — **neu**, im Stil von `ZusageAblaeufe.cs`:
  `GruendenAsync` (nur aus **eigenem, veröffentlichtem** Beitrag; Titel/Ziel als Vorschlag aus dem
  Beitragstext, änderbar; **idempotent** — ein zweiter Aufruf liefert dieselbe Initiative, kein
  zweites `ursprung_beitrag_id`), `BeitretenAsync` (nur solange `aktiv`; idempotent, keine zweite
  aktive Mitgliedschaft), `AustretenAsync` (idempotent; beendet den Zugriff sofort, beendet auch die
  Gruppenteilnahme `gespraech_teilnehmer`), `TitelZielAendernAsync` (nur Leitung),
  `AbschliessenAsync` (nur Leitung; setzt `abgeschlossen_am`; optional ein eigener, bereits
  **veröffentlichter** Beitrag als `ergebnis_beitrag_id`; keine automatische Veröffentlichung),
  `WeiterfuehrenAsync` (nur Leitung; `abgeschlossen` → `aktiv`), `SchliessenAsync` (nur Leitung;
  setzt `geschlossen_am`, beendet alle Mitgliedschaften und den Gruppenraum). Alle Abläufe rufen nur
  die vorhandenen Repositories auf.
- `tests/Mys.Tests/InitiativeTests.cs` — **neu**, echte Prüfdatenbank wie `HilfeZusageTests.cs`
  (Container `mys-db`, Port 5435, `MYS_TEST_CONNECTION`). Beispiel und Gegenbeispiel je Fall.
- In **allen** vorhandenen `tests/Mys.Tests/*.cs` die eine Zeile mit `DROP TABLE IF EXISTS …` um
  `initiative, initiative_mitglied` ergänzen (nur diese Zeile, ansonsten unverändert), damit das
  Schema erneut anwendbar bleibt.
- `docs/initiative-teil1-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit
  Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** keine HTTP-Endpunkte; keine Änderung an `src/Mys.Web`; kein SignalR; kein
`IRwiZugriff`-Aufruf; keine Änderung an `README.md`, `datastructure.md`, `uistructure.md`,
`abbildung-rwi.md`, `docs/entscheidungen.md`, `docs/01-mys-schnittstelle.md`; keine Terminwahl, kein
Kalender, keine Terminfreigabe (M35/M36); **kein** Leitungswechsel mit Zustimmung (Punkt
INITIATIVE-02 bleibt offen — eigener späterer Teil); keine Löschfristen erfinden (INITIATIVE-01
bleibt `[OFF]`, Betriebsdokumentation WP-09); keine Nachrichtenfunktion im Gruppenraum neu bauen.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-33, E-MYS-34):**
- **Gründen (M33).** Nur der Verfasser eines **eigenen, veröffentlichten** Beitrags gründet; ein
  fremder oder unveröffentlichter Beitrag → abgewiesen. Der Gründer ist Leitung
  (`initiative.leitung_konto_id`, `initiative_mitglied.rolle = leitung`). Mit der Gründung entsteht
  genau **ein** Gruppenraum (`gespraech.art = gruppe`, `initiative_id` gesetzt, eine Zeile), der
  Gründer als Teilnehmer `rolle = leitung`. Maßgeblich für das Lesen/Schreiben im Gruppenraum ist
  **`initiative_mitglied`**, nicht `gespraech_teilnehmer`.
- **Beitreten/Austreten (M33).** Beitreten nur solange `zustand = aktiv`; eine abgeschlossene oder
  geschlossene Initiative nimmt keine neuen Mitglieder auf. Ein doppelter Beitritt erzeugt **keine**
  zweite aktive Mitgliedschaft. Ein Austritt setzt `gueltig_bis`/`ausgetreten_am` und beendet den
  Zugriff sofort (auch `gespraech_teilnehmer`). Ein erneuter Beitritt nach Austritt legt eine **neue**
  Zeile mit neuer `gueltig_von` an; die alte bleibt erhalten.
- **Abschluss/Schließen (M37).** Nur die Leitung. `abgeschlossen` bleibt als Ergebnis auffindbar und
  nimmt keine neuen Mitglieder auf; `geschlossen` beendet alle Mitgliedschaften und den Gruppenraum.
  Ein Ergebnisbeitrag ist ein eigener, bereits veröffentlichter Beitrag; interne Texte werden **nicht**
  automatisch veröffentlicht (INITIATIVE-03 ist damit `[ENT]`).
- **Grenze (V3).** Mitgliedschaften, Initiativen, Gruppeninhalte und Zusagen liegen **ausschließlich**
  in mys; kein privater Schreibweg in den RWI; kein RWI-Aufruf in diesem Paket.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` Teil 4 § 38, § 40, § 45; `db/mys-schema.sql`
   (Tabelle `gespraech`, Ende der Datei); `src/Mys.Core/ZusageRegeln.cs`; `src/Mys.Data/ZusageAblaeufe.cs`,
   `GespraechRepository.cs`, `BeitragRepository.cs`; `tests/Mys.Tests/HilfeZusageTests.cs`.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
   (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene getrennt).

**Abnahme:** Bisherige 164 Tests bleiben grün; neue Tests grün:
- Gründen: eigener veröffentlichter Beitrag → Initiative mit eigener `initiative_id`, eine Leitung-
  Mitgliedschaft, genau ein Gruppenraum; fremder Beitrag → abgewiesen; unveröffentlichter eigener
  Beitrag → abgewiesen; zweiter Aufruf → dieselbe Initiative (keine zweite).
- Beitreten: erste Mitgliedschaft neu; doppelter Beitritt → keine zweite aktive Zeile;
  abgeschlossene/geschlossene Initiative → abgewiesen.
- Austreten: setzt `gueltig_bis`/`ausgetreten_am`; die Gruppenteilnahme endet; erneuter Beitritt legt
  eine neue Zeile an, die alte bleibt.
- Abschluss: nur Leitung; `abgeschlossen` setzt `abgeschlossen_am`, nimmt keine neuen Mitglieder auf,
  bleibt in der Liste auffindbar; `geschlossen` beendet alle Mitgliedschaften und den Gruppenraum.
- Rechte: eine Zusage (M32) öffnet weder Mitgliedschaft noch Gruppenraum (Gegenprobe).
- Datengegenprobe: jede Spalte aus § 40 ist im SQL vorhanden und umgekehrt; `gespraech.initiative_id`
  hat die Fremdschlüsselbedingung; `initiative_mitglied` hat keine doppelte aktive Zeile.
- Kein `IRwiZugriff`-Aufruf; keine Tabelle außer `initiative` und `initiative_mitglied` (und der
  Fremdschlüssel auf `gespraech`); `src/Mys.Web`, `README.md`, `datastructure.md`, `uistructure.md`,
  `abbildung-rwi.md` und `docs/entscheidungen.md` unverändert.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
