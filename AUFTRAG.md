# Auftrag an Zoo Code

Kennung: MYS-06-05
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 5: Einzelnen Beitrag samt Antworten lesen (M07, M08; A3) — `GET /api/mys/v1/beitraege/{beitrag_id}`

Rolle: Web/Datenhaltung. Teil 4 (Zustand im Kopf, MYS-06-04) ist abgenommen. A3 „Beitrag“ braucht den
**festen Permalink** eines Aushangs (M07) samt seinem **chronologischen Antwortverlauf** (M08). Die
fachliche Festlegung steht in **E-MYS-55** (`docs/entscheidungen.md`, dort bereits protokolliert —
**nicht** ändern).

Das ist **keine** Schema- und **keine** Migrationsänderung und **keine** neue Tabelle.

**Vorab — genau lesen:**

- `src/Mys.Web/BeitragEndpunkte.cs` — das Muster: die vorhandene Gruppe `Basis`, der `no-store`-Filter,
  `FuehreAus`, `ProblemHelfer.Fehler`, `Results.Json`, die öffentliche `MapGet("/beitraege", PinnwandAsync)`
  **ohne** `SitzungFilter`, `OptionaleKontoIdAsync`.
- `src/Mys.Data/PinnwandAblaeufe.cs` — Muster für einen lesenden Ablauf (Anzeigename aus `konto`, kein
  Schreibweg).
- `src/Mys.Data/BeitragRepository.cs` — `PinnwandAsync` (Veröffentlicht-Filter, Moderations-/Sperrfilter
  per `NOT EXISTS`), `LesenAsync`.
- `src/Mys.Data/DependencyInjection.cs` — dort sind die Abläufe registriert (`PinnwandAblaeufe`).
- `db/mys-schema.sql` Tabelle `beitrag` (Spalten `veroeffentlicht_am`, `bearbeitet_am`,
  `elternbeitrag_id`, `ort_id`, `verfasser_konto_id`, `zustand`; Index `ix_beitrag_antworten`).
- `README.md` M07/M08 (§ 7.2); `uistructure.md` § 5 (A3, besonders § 5.2 Ziff. 2/4, § 5.5, § 5.7);
  `docs/01-mys-schnittstelle.md` § 2.
- RWI: **kein Aufruf**, keine Änderung.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Data/BeitragRepository.cs` — **ergänzen** (bestehende Methoden unverändert): eine Lesemethode
   für den ganzen Verlauf, z. B. `VerlaufAsync(Guid beitragId, Guid? leserKontoId = null)`, die (a) über
   `elternbeitrag_id` den Verlaufskopf findet und (b) den Kopf samt allen veröffentlichten Nachfahren
   liefert — Kindsuche über `elternbeitrag_id` (rekursive Abfrage oder Index `ix_beitrag_antworten`).
   Moderations- und Sperrfilter **unverändert wie in `PinnwandAsync`** (`NOT EXISTS … moderations-
   entscheidung/meldung … 'ausblenden'`; `NOT EXISTS … sperre`). Kein gelöschter/widerrufener Text und
   kein ausgeblendeter Text verlässt die Abfrage.
2. `src/Mys.Data/BeitragVerlaufAblaeufe.cs` — **neu**: ein lesender Ablauf nach dem Muster von
   `PinnwandAblaeufe` (kein Schreibweg, kein RWI, kein SignalR). Er liefert ein Ergebnisrecord mit dem
   Kopf und den chronologisch **aufsteigend** nach `(veroeffentlicht_am, beitrag_id)` sortierten
   Antworten; ergänzt je Zeile den `anzeigename` aus `konto` und den `ort`-Namen aus `ort`. Ist der Kopf
   nicht `veroeffentlicht` (oder gar nicht vorhanden) → Ergebnis „nicht gefunden“; fehlender Verfasser
   oder Ort ergeben `null`, ohne abzubrechen.
3. `src/Mys.Data/DependencyInjection.cs` — **eine Zeile** in `AddMysData`, neben
   `services.AddSingleton<PinnwandAblaeufe>();`: `services.AddSingleton<BeitragVerlaufAblaeufe>();`.
4. `src/Mys.Web/BeitragEndpunkte.cs` — **ergänzen**: ein Weg
   `gruppe.MapGet("/beitraege/{beitragId:guid}", EinzelbeitragAsync)` **ohne** `SitzungFilter` (öffentlich;
   eine vorhandene gültige Sitzung verstärkt nur die Ausblendung, `OptionaleKontoIdAsync`). Antwort `200`
   mit
   `{ beitrag: { beitrag_id, art, text, anzeigename, veroeffentlicht_am, bearbeitet_am, ort_id, ort,
   elternbeitrag_id }, antworten: [ { beitrag_id, elternbeitrag_id, art, text, anzeigename,
   veroeffentlicht_am, bearbeitet_am }, … ] }`; `beitrag` = Verlaufskopf; unbekannt/Entwurf/widerrufen/
   gelöscht/ausgeblendeter Kopf → `404` (`nicht_gefunden`). Kein SignalR, keine Zählungen, kein
   RWI-Aufruf. Die neue `MapGet`-Zeile **nach** der vorhandenen `MapGet("/beitraege", …)`. Die anderen
   Wege (`POST`, `PATCH`, `DELETE`, `…/antworten`) bleiben unverändert.
5. `docs/01-mys-schnittstelle.md` — in § 2 **eine neue Zeile** „Beitrag lesen (Permalink)“ zwischen
   „Pinnwand lesen“ und „Bearbeiten“: Endpunkt `GET /api/mys/v1/beitraege/{beitrag_id}`
   **(bestätigt, E-MYS-55)**; Aufrufer Gast/Nachbar; Recht keines; Erfolg `200; { beitrag, antworten }`,
   Antworten chronologisch aufsteigend; `404` bei unbekannt/nicht veröffentlicht; öffentlich; `board`.
   Sonst nichts ändern.
6. `tests/Mys.Tests/BeitragVerlaufEndpunktTests.cs` — **neu**, echter HTTP-Lauf über
   `WebApplicationFactory<Program>` (Muster `BeitragEndpunktTests.cs`): Schema anwenden, veröffentlichten
   Aushang mit zwei Antworten anlegen, Gegenfälle. **Keine neue Tabelle** → **keine** Änderung an den
   Aufräum-Blöcken der übrigen Testdateien.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Permalink lesen | veröffentlichter Aushang mit zwei Antworten → `200`; `beitrag.beitrag_id` = Wurzelkennung; `antworten` chronologisch **aufsteigend**, `elternbeitrag_id` gesetzt | unbekannte Kennung → `404`; Entwurf (`zustand <> veroeffentlicht`) → `404` |
| Antwort-Permalink | Antwort-Kennung angefragt → `beitrag` ist die **Wurzel**, die angefragte Antwort steht in `antworten` | kein Vermischen zweier Verläufe (nur der Verlauf der angefragten Wurzel) |
| Öffentlichkeit | Gast ohne Sitzung (kein Cookie) liest → `200`; kein Sitzungszwang | Kopf durch Moderationsentscheidung `ausblenden` verdeckt → `404`; ausgeblendete oder entwurfene Antwort fehlt in `antworten`, ihr Text erscheint nirgends |
| Abgrenzung | kein gelöschter/widerrufener Text und kein Name im Ergebnis; `bearbeitet_am` `null` bei unbearbeitet | `IRwiZugriff`/`IRwiErreichbarkeit` unberührt; kein Schreibweg; `POST/PATCH/DELETE`-Zeilen unverändert; keine Schema-/Migrationsänderung |

**Ausgeschlossen:** kein SignalR, keine Oberfläche/Vorlage, keine neue Tabelle, keine Schema- oder
Migrationsänderung, keine Änderung an anderen Endpunktdateien als `BeitragEndpunkte.cs` (einzige Ausnahme:
die eine Zeile in `src/Mys.Data/DependencyInjection.cs`), keine Änderung an `README.md`,
`uistructure.md`, `datastructure.md`, `abbildung-rwi.md` oder `docs/entscheidungen.md`, keine
Git-Befehle. Nur bei echt offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md`
protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein
nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Ausgelassene Tests getrennt melden. Derzeit sind 292
Prüffälle grün; die neuen kommen hinzu.
Bericht in `BERICHT.md` mit Kennung **MYS-06-05**, danach Stopp.
