# Auftrag an Zoo Code

Kennung: MYS-05A-05
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05a · Teil 5: Endpunkte des privaten Kontaktwegs und Ausblenden privater Nachrichten (M23, M26, M27)

Rolle: Schnittstellen (HTTP), Datenhaltung/Zugriff. WP-05a Teil 4 (MYS-05A-04) ist abgenommen. Jetzt fehlen die HTTP-Endpunkte des privaten Kontaktwegs (M23: Kontaktanfragen, Gespräch, Nachrichten) und die Wirkung einer Moderationsentscheidung `ausblenden` auf private Nachrichten (M26). **Kein** SignalR, **kein** RWI-Aufruf, **keine** Oberfläche und keine Vorlage (folgt mit WP-06), **keine** neue Tabelle. Die Datenmodelle und Abläufe aus Teil 1 (`PrivatAblaeufe.cs`) und Teil 2/3 (`MeldeAblaeufe.cs`, `ModerationsAblaeufe.cs`, `SichtbarkeitsAblaeufe.cs`) bleiben unverändert; die Löschfristen bleiben offen (GESPRAECH-01, GESPRAECH-02).

**Vorab — Schritt 0:** Es entsteht **keine** neue Tabelle. Prüfe mit `grep -rn "DROP TABLE" tests/`, dass die vorhandenen Listen unverändert bleiben (keine Ergänzung nötig).

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Web/KontaktEndpunkte.cs` — **neu**. Endpunkte unter `/api/mys/v1` nach dem Muster von `MeldeEndpunkte.cs` (Sitzungsfilter, `Cache-Control: no-store` für private Antworten, Problem Details). Kein SignalR, kein RWI.
- `src/Mys.Web/DependencyInjection.cs` — nur `MapMysApi` um `KontaktEndpunkte.Map(endpoints);` ergänzen.
- `src/Mys.Data/NachrichtRepository.cs` — die lesenden Abfragen (`VerlaufAsync`, `NachholenAsync`, `AusschnittAsync`) um die aktive Ausblendung erweitern (siehe Vorgabe). Keine zweite, abweichende Signatur einer vorhandenen Methode.
- `src/Mys.Data/KontaktanfrageRepository.cs` — nur falls noch nicht vorhanden: **eine** lesende Methode für eigene Kontaktanfragen (eingehend und ausgehend) ergänzen. Keine zweite Signatur einer vorhandenen Methode.
- `src/Mys.Data/GespraechRepository.cs` — nur falls nötig für `GET /gespraeche`: **eine** lesende Methode für eigene aktive Gespräche samt letzter Sequenz ergänzen.
- `tests/Mys.Tests/KontaktEndpunktTests.cs` — **neu**. Im Stil von `MeldeEndpunktTests.cs` (echter Host über `WebApplicationFactory`). Decke die Prüfläufe der Abnahme ab.
- `docs/01-mys-schnittstelle.md` — § 2: die Zeilen „Kontakt anfragen“, „Kontakt annehmen“ und „Kontakt ablehnen“ unverändert lassen und die fehlenden Vorgänge ergänzen: „Kontakt zurückziehen“, „Eigene Kontaktanfragen“ (`GET`), „Eigene Gespräche“ (`GET`), „Nachricht senden“, „Nachricht bearbeiten“, „Nachricht löschen“, „Nachrichtenverlauf/Nachholen“, „Gespräch beenden“. § 4 unverändert. § 7: die Zeilen API-01 und API-04 für diese Vorgänge als bestätigt kennzeichnen (übrige Vorschläge offen lassen). Keine anderen Abschnitte. Keine Änderung an § 5, § 6, § 8.
- `datastructure.md` — **nur** § 48: die Schlusszeile über die offenen Punkte korrigieren, weil GESPRAECH-03 bereits `[ENT]` ist, in der Form „Offene Punkte sind als GESPRAECH-01 und GESPRAECH-02, INITIATIVE-01 bis INITIATIVE-03, TERMINWAHL-01 und MELDUNG-01 geführt und mit `[OFF]` markiert; GESPRAECH-03 ist entschieden (`[ENT]`, E-MYS-24).“ Sonst keine Änderung.
- `docs/privat-teil5-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** kein SignalR; keine Oberfläche und keine Vorlage; keine Änderung an `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/entscheidungen.md`; keine Änderung am RWI-Projekt; kein `IRwiZugriff`-Aufruf; keine neue Tabelle; keine Änderung an den beitrag-/nachricht-Zuständen (§ 26, § 39); keine Änderung an `db/mys-schema.sql`; keine Löschfrist erfinden.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-27, E-MYS-28):**
- **Endpunkte** (Basis `/api/mys/v1`, JSON, Problem Details; Sitzung als httpOnly-Cookie `mys_sitzung`, V4; alle Rechte prüft der Dienst bei jedem Zugriff, die Kernregeln werden über `PrivatAblaeufe` aufgerufen, nicht im Web nachgebaut (V2)):
  1. `POST /kontaktanfragen` — Kontakt anfragen; Recht: gültige Sitzung + bestätigte Ortszugehörigkeit; Eingabe Empfänger-Konto, optional Bezug-Beitrag, optional `hinweis` (kein freier Nachrichtentext, M23); `201` mit `kontaktanfrage_id`; eine doppelte Betätigung erzeugt keine zweite offene Anfrage; eine aktive Sperre verhindert die Anfrage.
  2. `POST /kontaktanfragen/{id}/annehmen` — nur der Empfänger; `200`; Gespräch entsteht.
  3. `POST /kontaktanfragen/{id}/ablehnen` — nur der Empfänger; `200`.
  4. `POST /kontaktanfragen/{id}/zurueckziehen` — nur der Absender; `200`.
  5. `GET /kontaktanfragen` — nur eigene Kontaktanfragen (eingehend und ausgehend, offen); `200`; keine fremde Anfrage.
  6. `GET /gespraeche` — nur eigene aktive Gespräche samt letzter Sequenz; `200`.
  7. `POST /gespraeche/{id}/nachrichten` — Recht: aktiver Teilnehmer; Eingabe Text + `idempotenz_schluessel`; `201`; abweichender Inhalt zum Schlüssel → `409`.
  8. `PATCH /nachrichten/{id}` — nur der Absender; `200`.
  9. `DELETE /nachrichten/{id}` — nur der Absender; `204` (idempotent).
  10. `GET /gespraeche/{id}/nachrichten?vorSequenz=&nachSequenz=&limit=` — Recht: aktiver Teilnehmer; `200` mit Liste; gelöschte Nachrichten als Platzhalter ohne Text; `403` für Nicht-Teilnehmer (ein bekannter Verweis öffnet kein fremdes Gespräch, M27).
  11. `POST /gespraeche/{id}/beenden` — Recht: aktiver Teilnehmer; `200`.
  `401` ohne gültige Sitzung; `403` ohne bestätigte Ortszugehörigkeit bzw. als Nicht-Teilnehmer, ohne Inhalt preiszugeben; `404` bei unbekannter Kennung.
- **Ausblenden privater Nachrichten (M26).** Trifft eine **aktive** Moderationsentscheidung `ausblenden` (`gueltig_bis IS NULL`) eine entschiedene Meldung mit `ziel_art = 'nachricht'` und `ziel_id = nachricht_id`, liefern `VerlaufAsync`/`NachholenAsync`/`AusschnittAsync` den `text` dieser Nachricht nicht (Platzhalter wie bei einer gelöschten Nachricht); die `sequenz` bleibt erhalten, es entsteht keine Lücke. `nachricht` erhält kein neues Feld; die Wirkung wird beim Lesen abgeleitet.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; README § 7.2 (M23, M26, M27); `datastructure.md` § 37–39, § 44, § 48; `docs/01-mys-schnittstelle.md` § 2, § 4, § 7; `docs/melde-teil4-protokoll.md` und `docs/privat-teil1-protokoll.md` als Stilvorbild; `src/Mys.Data/PrivatAblaeufe.cs`.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene getrennt).

**Abnahme:** Bisherige 145 Tests bleiben grün; neue Tests grün:
- Kontaktanfrage nur mit gültiger Sitzung und bestätigter Ortszugehörigkeit (`401`/`403`); annehmen/ablehnen nur der Empfänger, zurückziehen nur der Absender (`403` sonst); eine doppelte Betätigung erzeugt keine zweite offene Anfrage; eine aktive Sperre verhindert die Anfrage.
- Nachricht senden/bearbeiten/löschen nur als aktiver Teilnehmer; ein Außenstehender erhält `403`, auch mit bekannter Kennung; gelöschte Nachrichten bleiben als Platzhalter in der Sequenz.
- `GET /kontaktanfragen` und `GET /gespraeche` liefern nur eigene Vorgänge (Gegenprobe: fremde bleiben unsichtbar).
- Ausblenden wirkt: nach einer Entscheidung `ausblenden` zu einer gemeldeten Nachricht liefern Verlauf und Nachholen den Text nicht mehr (Platzhalter), die Sequenz bleibt; ohne Entscheidung bleibt der Text sichtbar (Gegenprobe).
- Kein `IRwiZugriff`-Aufruf in diesem Paket; keine neue Tabelle.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
