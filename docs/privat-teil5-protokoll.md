# Protokoll WP-05a Teil 5: Endpunkte des privaten Kontaktwegs und Ausblenden privater Nachrichten (M23, M26, M27)

Kennung: MYS-05A-05 · Rolle: Schnittstellen (HTTP), Datenhaltung/Zugriff · 26.12.2026

## Umfang

Umgesetzt sind die HTTP-Endpunkte des privaten Kontaktwegs (M23: Kontaktanfragen, Gespräch,
Nachrichten) und die Wirkung einer Moderationsentscheidung `ausblenden` auf private Nachrichten
(M26). **Kein** SignalR, **kein** RWI-Aufruf, **keine** Oberfläche und keine Vorlage, **keine**
neue Tabelle. Die Datenmodelle und Abläufe aus Teil 1 (`PrivatAblaeufe.cs`) und Teil 2/3
(`MeldeAblaeufe.cs`, `ModerationsAblaeufe.cs`, `SichtbarkeitsAblaeufe.cs`) bleiben unverändert;
die Löschfristen bleiben offen (GESPRAECH-01, GESPRAECH-02).

## Bausteine

- `src/Mys.Data/NachrichtRepository.cs`: die lesenden Abfragen `VerlaufAsync`, `NachholenAsync`
  und `AusschnittAsync` blenden den Text einer Nachricht beim Lesen aus, wenn eine aktive
  Moderationsentscheidung `ausblenden` (`gueltig_bis IS NULL`) eine entschiedene Meldung mit
  `ziel_art = 'nachricht'` und `ziel_id = nachricht_id` trifft. Die `sequenz` bleibt erhalten,
  es entsteht keine Lücke; `nachricht` erhält kein neues Feld. Keine zweite Signatur.
- `src/Mys.Data/KontaktanfrageRepository.cs`: `EigeneOffeneAsync` liefert eigene offene
  Kontaktanfragen (eingehend und ausgehend), stabil sortiert nach `erstellt_am` absteigend,
  dann `kontaktanfrage_id`.
- `src/Mys.Data/GespraechRepository.cs`: `GespraechUebersichtEintrag` und `EigeneAktiveAsync`
  liefern eigene aktive Gespräche (aktive Teilnahme, `gueltig_bis IS NULL`) samt letzter Sequenz.
- `src/Mys.Web/KontaktEndpunkte.cs` (neu): Endpunkte unter `/api/mys/v1` mit Sitzungsfilter,
  `Cache-Control: no-store` und Problem Details:
  `POST /kontaktanfragen`, `POST /kontaktanfragen/{id}/annehmen`,
  `POST /kontaktanfragen/{id}/ablehnen`, `POST /kontaktanfragen/{id}/zurueckziehen`,
  `GET /kontaktanfragen`, `GET /gespraeche`, `POST /gespraeche/{id}/nachrichten`,
  `PATCH /nachrichten/{id}`, `DELETE /nachrichten/{id}`,
  `GET /gespraeche/{id}/nachrichten?vorSequenz=&nachSequenz=&limit=`,
  `POST /gespraeche/{id}/beenden`. Die Rechteprüfung sitzt im Dienst (V4); die Kernregeln
  werden über `KontaktAblaeufe`/`NachrichtAblaeufe` aufgerufen, nicht im Web nachgebaut (V2).
- `src/Mys.Web/DependencyInjection.cs`: `MapMysApi` um `KontaktEndpunkte.Map(endpoints)` ergänzt.
- `tests/Mys.Tests/KontaktEndpunktTests.cs` (neu): 6 Tests zu Rechten, Gegenproben, Ausblenden
  und fehlendem RWI-Aufruf.
- `docs/01-mys-schnittstelle.md`: § 2 um „Kontakt zurückziehen“, „Eigene Kontaktanfragen“,
  „Eigene Gespräche“, „Nachricht senden“, „Nachricht bearbeiten“, „Nachricht löschen“,
  „Nachrichtenverlauf/Nachholen“ und „Gespräch beenden“ ergänzt; die Zeilen „Kontakt anfragen“,
  „Kontakt annehmen“ und „Kontakt ablehnen“ unverändert. § 7 API-01 und API-04 für diese
  Vorgänge als bestätigt gekennzeichnet, übrige Vorschläge offen.
- `datastructure.md` § 48: Schlusszeile korrigiert, weil GESPRAECH-03 bereits `[ENT]` ist.

## Fälle: Beispiel und Gegenbeispiel

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Kontakt anfragen | Nur mit gültiger Sitzung und bestätigter Ortszugehörigkeit: `201`; doppelte Betätigung erzeugt keine zweite offene Anfrage. (Test `KontaktanfrageNurMitSitzungUndBestaetigterOrtszugehoerigkeit`) | Ohne Sitzung `401`; mit unbestaetigter Ortszugehörigkeit `403`; eine aktive Sperre verhindert die Anfrage (`403`). |
| Annehmen/Ablehnen/Zurückziehen | Annehmen nur der Empfänger, Zurückziehen nur der Absender: `200`. (Test `AnnehmenAblehnenZurueckziehenNurBerechtigte`) | Ein Dritter, der Absender beim Annehmen und der Empfänger beim Zurückziehen erhalten `403`; unbekannte Kennung `404`. |
| Nachricht senden/bearbeiten/löschen | Nur aktive Teilnehmer; Bearbeiten/Löschen nur der Absender; gelöschte Nachricht bleibt als Platzhalter in der Sequenz. (Test `NachrichtSendenBearbeitenLoeschenNurTeilnehmer`) | Ein Außenstehender erhält `403`, auch mit bekannter Gesprächskennung; unbekanntes Gespräch `404`. |
| Eigene Vorgänge | `GET /kontaktanfragen` und `GET /gespraeche` liefern eigene Vorgänge samt letzter Sequenz. (Test `EigeneKontaktanfragenUndGespraecheNurEigene`) | Ein unbeteiligtes Konto sieht weder die fremde Anfrage noch das fremde Gespräch. |
| Ausblenden privater Nachrichten | Nach einer Entscheidung `ausblenden` zu einer gemeldeten Nachricht liefern Verlauf und Nachholen den Text nicht mehr (Platzhalter), die Sequenz bleibt. (Test `AusblendenWirktAufPrivateNachrichten`) | Vor der Entscheidung bleibt der Text sichtbar; eine nicht gemeldete Nachricht bleibt sichtbar. |
| Kein RWI-Aufruf | `KontaktEndpunkte` halten keinen `IRwiZugriff`. (Test `KeinRwiZugriffInKontaktEndpunkten`) | — |

## Ausgeführte Prüfläufe

- Schritt 0: `grep -rn "DROP TABLE" tests/` — die vorhandenen Listen sind unverändert; keine
  Ergänzung nötig, weil keine neue Tabelle entsteht.
- Fehlschlagender Build zuerst: `dotnet build Mys.slnx` mit `KontaktEndpunktTests.cs` vor der
  Umsetzung: `CS0246: KontaktEndpunkte nicht gefunden`.
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container
  `mys-mys-db-1`, Port 5435): **151 gesamt, 151 erfolgreich, 0 fehlgeschlagen, 0 übersprungen**
  (52,1 s). Davon 6 neue Tests in `tests/Mys.Tests/KontaktEndpunktTests.cs`; die bisherigen
  145 Tests bleiben grün.

## Offene Punkte

- Löschfristen für Nachrichten und Gespräche (GESPRAECH-01) und für Meldungen und
  Moderationsentscheidungen (GESPRAECH-02) bleiben offen; nicht erfunden.
- SignalR-Hinweise, Oberfläche und Vorlage folgen mit WP-06.
