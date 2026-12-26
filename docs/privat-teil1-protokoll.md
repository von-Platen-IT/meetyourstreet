# Protokoll WP-05a Teil 1: Einzelgespräch — Kontaktanfrage und Nachrichten (M23)

Kennung: MYS-05A-01 · Rolle: Kern-Regeln, Datenhaltung/Zugriff · 26.12.2026

## Umfang

Umgesetzt sind die vier Tabellen `kontaktanfrage`, `gespraech`, `gespraech_teilnehmer` und
`nachricht` nach `datastructure.md` § 37–39 sowie die Regeln und Abläufe für Kontaktanfragen
und Nachrichten (M23, M27; E-MYS-19 bis E-MYS-22). **Kein** Endpunkt, **keine** Route, **keine**
Oberfläche, **kein** SignalR, **kein** RWI-Aufruf. Löschfristen wurden nicht erfunden
(GESPRAECH-01 bleibt offen). Private Inhalte liegen ausschließlich in mys (P1, ZM4, E30).

## Bausteine

- `db/mys-schema.sql`: die vier Tabellen mit Spalten, fachlichen Typen (`uuid`, `timestamptz`),
  Primärschlüsseln (`nachricht`/`gespraech_teilnehmer` zusammengesetzt), Eindeutigkeiten
  (offene Anfrage je `(von_konto_id, an_konto_id, bezug_beitrag_id)`; `gespraech.kontaktanfrage_id`
  und `initiative_id`; `(gespraech_id, sequenz)`; `(absender_konto_id, idempotenz_schluessel)`),
  Fremdverweisen und den Nachlade-Indizes aus § 45. `gespraech.initiative_id` bleibt ohne
  Fremdverweis, weil die Tabelle `initiative` erst mit WP-05c entsteht; der Verweis folgt dann.
- `src/Mys.Core/PrivatRegeln.cs` (neu): Zustandskonstanten und Übergangsprüfungen für
  `kontaktanfrage` und `nachricht`, Zugriffsregel `DarfZugreifen` und die Sperre nach
  Ablehnung/Rücknahme. Kein Datenbank- oder Oberflächenbezug (V2).
- `src/Mys.Data/KontaktanfrageRepository.cs` (neu): Anlegen, Lesen, offene Anfrage,
  Richtungswechsel-Prüfung, optimistisches Setzen des Zustands.
- `src/Mys.Data/GespraechRepository.cs` (neu): `gespraech` und `gespraech_teilnehmer`, Zugriffsprüfung
  nur für aktive Teilnehmer in einem aktiven Gespräch, Beenden von Gespräch und Teilnahmen.
- `src/Mys.Data/NachrichtRepository.cs` (neu): Senden mit Sequenzvergabe `max(sequenz)+1` und
  Idempotenz in einer Transaktion, Bearbeiten, Löschen (Text geleert, `geloescht_am` gesetzt),
  Vorwärts-/Rückwärts-Nachladen und Ausschnitt für den Neuabgleich.
- `src/Mys.Data/PrivatAblaeufe.cs` (neu): `KontaktAblaeufe` (stellen, annehmen, ablehnen,
  zurückziehen, beenden) und `NachrichtAblaeufe` (senden, bearbeiten, löschen, nachholen,
  Verlauf, abgleichen) mit Ergebnistypen.
- `tests/Mys.Tests/PrivatTests.cs` (neu): 11 Tests zu Schema, Abläufen, Zugriff, Sequenz,
  Idempotenz, Platzhalter und Nachladen.
- `tests/Mys.Tests/*.cs` (vorhanden): je Datei die `DROP TABLE`-Liste um die vier neuen Tabellen
  mit `CASCADE` ergänzt (Schritt 0, E-MYS-19).

## Übergänge: Beispiel und Gegenbeispiel

| Übergang | Beispiel | Gegenbeispiel |
|---|---|---|
| Anfrage stellen (`offen`) | Absender und Bezug werden gespeichert; kein freier Nachrichtentext. (Test `AnfrageStellenZeigtAbsenderUndBezugOhneFreienText`) | Zweite Betätigung erzeugt keine zweite offene Anfrage. (Test `ZweiteBestaetigungErzeugtKeineZweiteOffeneAnfrage`) |
| Annehmen (`offen` → `angenommen`) | Genau ein Einzelgespräch und zwei Teilnehmer; `beantwortet_am` gesetzt. (Test `AnnehmenLegtGenauEinEinzelgespraechUndZweiTeilnehmerAn`) | — |
| Ablehnen (`offen` → `abgelehnt`) | Kein Gespräch; erneute Anfrage desselben Absenders ist blockiert. (Test `AblehnenErzeugtKeinGespraechUndBlockiertErneuteAnfrageOhneRichtungswechsel`) | Richtungswechsel (die ablehnende Person fragt an) öffnet wieder; danach ist die ursprüngliche Richtung erneut möglich. |
| Zurückziehen (`offen` → `zurueckgezogen`) | `zustand` gesetzt; Zugriff endet. (Test `ZurueckziehenSetztZustandUndBeendenBeendetZugriff`) | Erneute Anfrage ohne Richtungswechsel bleibt blockiert. |
| Beenden (`angenommen` → `beendet`) | Gespräch und Teilnahmen beendet; Senden wird abgewiesen. (Test `ZurueckziehenSetztZustandUndBeendenBeendetZugriff`) | — |
| Zugriff | Nur die zwei Teilnehmer lesen und schreiben. (Test `ZugriffNurFuerDieZweiTeilnehmerAuchBeiBekannterKennung`) | Ein Dritter wird auch mit bekannter Gesprächskennung abgewiesen. |
| Nachricht senden | Fortlaufende `sequenz`; derselbe Idempotenzschlüssel liefert dieselbe Nachricht. (Test `SendenVergibtFortlaufendeSequenzUndIdempotenzOhneDuplikat`) | Abweichender Inhalt mit demselben Schlüssel ist ein Konflikt. |
| Nachricht löschen | `zustand = geloescht`, `text` geleert, `geloescht_am` gesetzt; Platzhalter bleibt in der Sequenz. (Test `GeloeschteNachrichtBleibtAlsPlatzhalterInDerSequenz`) | Die nächste Nachricht erhält die nächste Sequenz, keine Lücke. |
| Nachladen | Vorwärts nach Sequenz, rückwärts absteigend, Neuabgleich übernimmt Änderung und Löschung. (Test `NachladenVorwaertsRueckwaertsUndAbgleichUebernimmtAenderungen`) | — |
| Kein RWI-Aufruf | `KontaktAblaeufe`/`NachrichtAblaeufe` halten keinen `IRwiZugriff`. (Test `PrivatAblaeufeNutzenKeinenRwiZugriff`) | — |

## Ausgeführte Prüfläufe

- Fehlschlagender Build zuerst: `dotnet build Mys.slnx` mit `PrivatTests.cs` vor der Umsetzung:
  `CS0246: KontaktAblaeufe nicht gefunden`, `CS0246: NachrichtAblaeufe nicht gefunden`.
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-db`,
  Port 5435): **128 gesamt, 128 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (36,3 s).
  Davon 11 neue Tests in `tests/Mys.Tests/PrivatTests.cs`; die bisherigen 117 Tests bleiben grün.

## Offene Punkte

- Löschfristen für Nachrichten und Gespräche (GESPRAECH-01) bleiben offen; nicht erfunden.
- Fremdverweis `gespraech.initiative_id` auf `initiative` folgt mit WP-05c.
- Endpunkt, Route, Oberfläche und SignalR folgen in späteren Paketen.
