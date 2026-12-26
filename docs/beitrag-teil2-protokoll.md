# Protokoll WP-05 Teil 2: Beitrag indexieren (Datenhaltung/Zugriff)

Kennung: MYS-05-02 · Rolle: Datenhaltung/Zugriff · 26.12.2026

## Umfang

Umgesetzt ist Schritt 2 der Reihenfolge E29: den gesicherten Beitrag über den RWI-Schreibweg
`PUT /api/v1/rwi` indexieren und den Zustand fortschreiben. Kein Veröffentlichen (`zustand` bleibt
`unveroeffentlicht`), kein SignalR, kein Abgleichlauf, kein `DELETE`/Widerruf, kein Endpunkt, keine
Oberfläche, keine Änderung an `db/mys-schema.sql`.

## Bausteine

- `Mys.Core/Rwi/IRwiZugriff.cs`: `RwiKarte` (Adresse, Veröffentlichungszeitpunkt, Anker `lat`/`lon`),
  `RwiKartenErgebnis` (`Neu`, `Ergaenzt`, `Kollision`, `Unbrauchbar`, `Ausfall`), `RwiKartenAnlage`
  und `KarteAnlegenAsync`. `AufloesenAsync` bleibt unverändert; der Kern kennt kein Netz (V2).
- `Mys.Core/Permalink.cs`: bildet `<Heimatadresse>/b/<beitrag_id>` (E-MYS-11) und prüft die
  Heimatadresse über `Heimatadresse.Pruefe` (A1/A5). Rein, ohne Datenbank und Netz.
- `Mys.Web/Rwi/HttpRwiZugriff.cs`: `PUT api/v1/rwi` mit Rumpf `{ "url", "time": { "von", "bis" },
  "location": { "lat", "lon" } }` (Unix-Sekunden, `bis = von`); `201`/`200` = Erfolg, `409` =
  Kollision, `400` = unbrauchbar, alles andere oder unlesbar = Ausfall. Die Kennung kommt aus der
  `Location`-Kopfzeile (`/api/v1/rwi/{guid}`); fehlt sie bei `200`, wird sie über
  `Kennungsrechner` aus der Adresse nachgerechnet (ZM1). Keine internen Angaben werden weitergereicht.
- `Mys.Data/BeitragRepository.cs`: `IndexierungFortschreibenAsync` setzt
  `veroeffentlichungs_status = indexiert`, `rwi_kennung`, `rwi_adresse`, `rwi_veroeffentlicht_am`
  und `zuletzt_geaendert_am`; `IndexierungFehlgeschlagenAsync` setzt `fehlgeschlagen`. Beide nur aus
  `nicht_indexiert`/`fehlgeschlagen` und nie bei `widerrufen`/`geloescht` (§ 32).
- `Mys.Data/BeitragAblaeufe.cs`: `IndexierenAsync(beitragId)` liest Beitrag und Ort, bildet den
  Permalink, ruft `IRwiZugriff.KarteAnlegenAsync` und schreibt nach E-MYS-13 fort. Ohne
  Zugriffsnaht bleibt der Beitrag unverändert.
- `Mys.Data/DependencyInjection.cs`: `BeitragAblaeufe` registriert; die Heimatadresse kommt aus
  `MeetYourStreet:Heimatadresse`, die Zugriffsnaht optional aus `IRwiZugriff`.

## Antwortcodes: Beispiel und Gegenbeispiel

| Antwort | Beispiel | Gegenbeispiel |
|---|---|---|
| `201` neu | `KarteAnlegenAsync` liefert `Neu` mit Kennung aus `Location`; `IndexierenAsync` setzt `indexiert`, `rwi_kennung`, `rwi_adresse`, `rwi_veroeffentlicht_am`; `zustand` bleibt `unveroeffentlicht`. (Test `Indexieren_201_setzt_indexiert_und_laesst_zustand_unveroeffentlicht`) | Ohne Kennung in der Antwort wird nichts fortgeschrieben (`Ausfall`). |
| `200` ergänzt | `KarteAnlegenAsync` liefert `Ergaenzt`; `IndexierenAsync` setzt `indexiert`. (Test `Indexieren_200_setzt_indexiert`) | — |
| `409` Kollision | `KarteAnlegenAsync` liefert `Kollision`; `IndexierenAsync` setzt `fehlgeschlagen`, `rwi_kennung` bleibt leer. (Test `Indexieren_409_setzt_fehlgeschlagen`) | Kein `indexiert`, kein `veroeffentlicht`. |
| `400` unbrauchbar | `KarteAnlegenAsync` liefert `Unbrauchbar`; `IndexierenAsync` setzt `fehlgeschlagen`. (Test `Indexieren_400_setzt_fehlgeschlagen`) | Kein `indexiert`, kein `veroeffentlicht`. |
| Ausfall | `500` oder Wurf im Handler liefert `Ausfall`; `IndexierenAsync` lässt `nicht_indexiert` unverändert. (Tests `KarteAnlegen_500_und_Wurf_liefern_Ausfall`, `Indexieren_Ausfall_laesst_nicht_indexiert`) | Kein `fehlgeschlagen`, kein `indexiert`; der Abgleichlauf holt nach (§ 32). |

## Rumpf der Indexkarte: Beispiel und Gegenprobe

- **Beispiel:** `PUT /api/v1/rwi` trägt genau drei Felder: `url`, `time` (`von = bis` als
  Unix-Sekunden) und `location` (`lat`/`lon`). (Test `KarteAnlegen_201_liefert_Neu_mit_Kennung_aus_Location`)
- **Gegenprobe:** `typeId`, `relations` und `meta` fehlen im Rumpf (E-MYS-12, F4: keine leeren
  Felder, keine Ersatzwerte). Der Test prüft die Feldanzahl (3) und das Fehlen der drei Felder.

## Permalink: Beispiel und Gegenprobe

- **Beispiel:** `Permalink.Bilde("https://mys.test", id)` liefert `https://mys.test/b/<id>`; ein
  abschließender Schrägstrich der Heimatadresse erzeugt keinen doppelten Schrägstrich.
  (Test `Permalink_entspricht_Heimatadresse_und_beitragId`)
- **Gegenprobe:** Eine unbrauchbare Heimatadresse (`keine-adresse`) wirft
  `InvalidOperationException` (A5, kein Ersatzwert). Die `beitrag_id` ist die zufällige UUIDv7,
  keine Personendaten (ZM6).

## Verspäteter Erfolg: Beispiel und Gegenprobe

- **Beispiel:** Ein Beitrag wird widerrufen oder gelöscht, danach trifft ein Indexerfolg ein. Die
  Fortschreibung greift nicht: `veroeffentlichungs_status` bleibt `nicht_indexiert`, `rwi_kennung`
  und `rwi_adresse` bleiben leer, `zustand` bleibt `widerrufen`/`geloescht`.
  (Tests `Verspaeteter_Erfolg_bei_widerrufen_wird_verworfen`,
  `Verspaeteter_Erfolg_bei_geloescht_wird_verworfen`)
- **Gegenprobe:** Ein Erfolg bei `unveroeffentlicht` wird angenommen (siehe `201`/`200`).

## Ausgeführte Prüfläufe

- Fehlschlagender Test zuerst: `dotnet build Mys.slnx` mit `BeitragIndexierungTests.cs` vor der
  Umsetzung: `CS0246: RwiKarte`, `RwiKartenAnlage`, `BeitragAblaeufe` nicht gefunden (8 Fehler).
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **92 gesamt, 92 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (20,7 s).
  Davon 14 neue Tests in `tests/Mys.Tests/BeitragIndexierungTests.cs`; die bisherigen 78 Tests
  bleiben grün.

## Offene Punkte

- `veroeffentlicht_am` ist in Teil 2 noch nicht zwingend gesetzt. Der Ablauf verwendet es, wenn
  vorhanden; sonst den Zeitpunkt der Indexierung als `time` der Karte. Das Veröffentlichen setzt
  `veroeffentlicht_am` in Teil 3.
- Veröffentlichen (`zustand = veroeffentlicht`), SignalR, Abgleichlauf und Widerruf folgen in
  späteren Teilen.
