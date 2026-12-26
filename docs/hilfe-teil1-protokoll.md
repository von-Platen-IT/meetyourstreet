# Protokoll WP-05b Teil 1: Nachbarschaftshilfe und Zusagen (M32, M34)

Kennung: MYS-05B-01 · Rolle: Kern-Regeln, Datenhaltung/Zugriff · 26.12.2026

## Umfang

Umgesetzt sind die zwei Tabellen `hilfegesuch` und `zusage` nach `datastructure.md` § 28 und § 41
sowie die Kernregeln und Abläufe für Nachbarschaftshilfe (M34) und Zusagen (M32; E-MYS-29,
E-MYS-30). **Kein** Endpunkt, **keine** Route, **keine** Oberfläche, **kein** SignalR, **kein**
RWI-Aufruf, keine Initiative und keine Terminwahl. Keine weitere Tabelle, keine neue Löschfrist.

## Bausteine

- `db/mys-schema.sql`: die zwei Tabellen `hilfegesuch` (eindeutig `beitrag_id`, Standprüfung,
  `geschlossen_am` bei `erledigt`) und `zusage` (eine Zeile je `(beitrag_id, konto_id)`,
  `zurueckgezogen_am` bei `zurueckgezogen`), Fremdverweise auf `beitrag` und `konto` sowie die
  Indizes `ix_hilfegesuch_offen` und `ix_zusage_beitrag` aus § 31/§ 45.
- `src/Mys.Core/HilfeRegeln.cs` (neu): Standskonstanten (`gesucht`, `hilfe_gefunden`, `erledigt`),
  Übergangsprüfung und die reine Sichtbarkeitsregel `ErscheintInOffenerListe` (nur `gesucht`).
- `src/Mys.Core/ZusageRegeln.cs` (neu): Zustandskonstanten (`zugesagt`, `zurueckgezogen`) und die
  reine Regel `DarfZusagelisteLesen` (nur der Verfasser des Beitrags).
- `src/Mys.Data/HilfegesuchRepository.cs` (neu): Anlegen, Lesen, Lesen je Beitrag, offene Liste
  (`stand = 'gesucht'`), optimistisches Setzen des Standes.
- `src/Mys.Data/ZusageRepository.cs` (neu): Zusagen/Umschalten je `(beitrag_id, konto_id)` ohne
  zweite Zeile, Rücknahme, Lesen, Zusageliste je Beitrag.
- `src/Mys.Data/HilfeAblaeufe.cs` (neu): Eröffnen (nur aus eigenem, veröffentlichtem Beitrag,
  idempotent), `hilfe_gefunden`, erledigen, wiedereröffnen, Rücknahme; nur die suchende Person.
- `src/Mys.Data/ZusageAblaeufe.cs` (neu): zusagen, zurücknehmen, Zusageliste (nur Organisation).
- `tests/Mys.Tests/HilfeZusageTests.cs` (neu): 8 Tests zu Schema, Eröffnen, Idempotenz, Stand und
  Zeitpunkten, offener Liste, Zusage/Rücknahme/Reaktivierung, Zusageliste und RWI-Freiheit.
- `tests/Mys.Tests/*.cs` (vorhanden): je Datei die `DROP TABLE`-Liste um `hilfegesuch` und `zusage`
  mit `CASCADE` ergänzt (Schritt 0).

## Übergänge: Beispiel und Gegenbeispiel

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Eröffnen | Eigener, veröffentlichter Beitrag eröffnet ein Hilfegesuch. (Test `EroeffnenNurAusEigenemVeroeffentlichtenBeitrag`) | Fremder Beitrag und unveröffentlichter eigener Beitrag werden abgewiesen. |
| Zweiter Eröffnungsversuch | Liefert dasselbe Hilfegesuch, `Neu = false`, eine Zeile. (Test `ZweiterEroeffnungsversuchErzeugtKeinZweitesHilfegesuch`) | — |
| Stand ändern | Nur die suchende Person; `gesucht` → `hilfe_gefunden` → `erledigt` setzt `geschlossen_am`; Wiederöffnen setzt `wiedereroeffnet_am`; Rücknahme `hilfe_gefunden` → `gesucht`. (Test `NurSuchendePersonAendertStandUndZeitpunkteWerdenGesetzt`) | Ein Dritter wird abgewiesen. |
| Offene Liste | Nur `stand = 'gesucht'` erscheint. (Test `OffeneListeNurGesucht`) | `hilfe_gefunden` und `erledigt` erscheinen nicht. |
| Zusage | Doppelte Betätigung erzeugt keine zweite Zusage; Rücknahme setzt `zurueckgezogen`; erneutes Zusagen reaktiviert dieselbe Zeile. (Test `ZusageDoppelteBetoetigungRuecknahmeUndReaktivierung`) | Es entsteht keine zweite Zeile. |
| Zusageliste | Nur der Verfasser (Organisation) sieht sie. (Test `ZusagelisteNurVerfasserSiehtSie`) | Ein Dritter wird abgewiesen und sieht eine leere Liste. |
| Kein RWI-Aufruf | `HilfeAblaeufe`/`ZusageAblaeufe` halten keinen `IRwiZugriff`. (Test `HilfeZusageAblaeufeNutzenKeinenRwiZugriff`) | — |

## Ausgeführte Prüfläufe

- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **159 gesamt, 159 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (58,7 s).
  Davon 8 neue Tests in `tests/Mys.Tests/HilfeZusageTests.cs`; die bisherigen 151 Tests bleiben grün.

## Offene Punkte

- Endpunkt, Route, Oberfläche und SignalR folgen in späteren Paketen.
- Initiative, Gruppenraum, Terminwahl und Kalender folgen mit WP-05c.
