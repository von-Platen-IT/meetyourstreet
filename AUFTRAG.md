# Auftrag an Zoo Code

Kennung: MYS-05A-04
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05a · Teil 4: Ausblende-Wirkung und Endpunkte (M25, M26, M27)

Rolle: Kern-Regeln, Datenhaltung/Zugriff, Schnittstellen (HTTP). WP-05a Teil 3 (MYS-05A-03) ist abgenommen. Jetzt fehlt die Wirkung von M25/M26 im gemeinsamen Raum (Ausblenden) und die offenen HTTP-Endpunkte für Melden, Blockieren und Moderation. **Kein** SignalR, **kein** RWI-Aufruf, **keine** Oberfläche und keine Vorlage (folgt mit WP-06), **keine** neue Tabelle. Die Löschfristen bleiben offen (GESPRAECH-01, GESPRAECH-02). Der Hinweis auf die verbleibende gemeinsame Sichtbarkeit (M25) ist Oberfläche und folgt mit WP-06.

**Vorab — Schritt 0:** Es entsteht **keine** neue Tabelle. Prüfe mit `grep -rn "DROP TABLE" tests/`, dass die vorhandenen Listen unverändert bleiben (keine Ergänzung nötig).

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Core/ModerationsRegeln.cs` — ergänzen: Rollen-/Zielartbezug sowie eine reine Sichtbarkeitsregel (z. B. Ausblendgrund-Konstanten `blockiert`/`moderiert`), im Stil der bestehenden Datei. Kein Datenbank- oder Oberflächenbezug (V2).
- `src/Mys.Data/BeitragRepository.cs` — `PinnwandAsync` um den lesenden Kontobezug (`Guid? leserKontoId`) erweitern und das Ausblenden anwenden (siehe Vorgabe). Keine zweite, abweichende Signatur derselben Methode.
- `src/Mys.Data/SichtbarkeitsAblaeufe.cs` — **neu**. Eine klar benannte Ablaufklasse (`SichtbarkeitsAblaeufe`), die `BeitragRepository` und `SperreRepository` zusammenführt und die Pinnwand für eine lesende Person bzw. einen Gast liefert. Ergebnistypen frei.
- `src/Mys.Web/MeldeEndpunkte.cs` — **neu**. Endpunkte unter `/api/mys/v1` nach dem Muster von `KontoEndpunkte.cs` (Sitzungsfilter, `Cache-Control: no-store` für private Antworten, Problem Details).
- `src/Mys.Web/DependencyInjection.cs` — nur `MapMysApi` um `MeldeEndpunkte.Map(endpoints);` ergänzen.
- `tests/Mys.Tests/MeldeEndpunktTests.cs` — **neu**. Im Stil von `KontoEndpunkteTests.cs` (echter Host über `WebApplicationFactory`). Decke die Prüfläufe der Abnahme ab.
- `tests/Mys.Tests/*.cs` (vorhanden) — nur falls Schritt 0 es verlangt; sonst unverändert.
- `datastructure.md` — **nur** § 48: die Zeile GESPRAECH-03 von `[OFF]` auf `[ENT]` setzen (unbefristet bis Aufhebung, sofortige Wirkung — bereits entschieden mit E-MYS-24). Sonst keine Änderung.
- `docs/01-mys-schnittstelle.md` — § 2: drei Zeilen ergänzen („Meldeeingang“, „Meldung ansehen“, „Entscheiden“, siehe Vorgabe); § 4: die Zeile „Moderation“ unverändert lassen, die Rechteprüfung über die aktive Rolle `moderator` im Fließtext unter der Tabelle ergänzen; § 7: die Zeilen API-01 und API-04 für diese Vorgänge als bestätigt kennzeichnen (übrige Vorschläge offen lassen). Keine anderen Abschnitte.
- `docs/melde-teil4-protokoll.md` — **neu**. Beispiel und Gegenbeispiel je Fall, Nachweis mit Zahlen, keine Zugangsdaten.

**Ausgeschlossen:** kein SignalR; keine Oberfläche und keine Vorlage; keine Änderung an `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/entscheidungen.md`; keine Änderung am RWI-Projekt; kein `IRwiZugriff`-Aufruf; keine neue Tabelle; keine Änderung an den beitrag-Zuständen (§ 26); keine Löschfrist erfinden; keine Änderung an `db/mys-schema.sql`.

**Fachliche Vorgabe (entschieden, `[ENT]`, E-MYS-26):**
- **Ausblenden im gemeinsamen Raum.** Ein Beitrag fehlt in der Pinnwand, wenn **eine** der beiden Bedingungen zutrifft:
  (1) Die lesende Person hat eine **aktive** Sperre gegen den Verfasser (`sperre.sperrer_konto_id` = lesende Person, `sperre.gesperrtes_konto_id` = `beitrag.verfasser_konto_id`, `gueltig_bis IS NULL`). Nur die blockierende Person sieht den Beitrag des blockierten Kontos nicht; für alle anderen bleibt er sichtbar (M25).
  (2) Eine **aktive** Moderationsentscheidung `ausblenden` (`moderationsentscheidung.entscheidung = 'ausblenden'`, `gueltig_bis IS NULL`) zu einer entschiedenen Meldung mit `meldung.ziel_art = 'beitrag'` und `meldung.ziel_id = beitrag_id` liegt vor. Dann ist der Beitrag **für alle** ausgeblendet, auch für Gäste (M26).
  Die Pinnwand bleibt sonst unverändert: nur `zustand = 'veroeffentlicht'`, Keyset über `(veroeffentlicht_am, beitrag_id)`, stabile Sortierung. Gäste (kein Kontobezug) erhalten nur Bedingung (2).
- **Endpunkte** (Basis `/api/mys/v1`, JSON, Problem Details; Sitzung als httpOnly-Cookie `mys_sitzung`, V4):
  1. `POST /meldungen` — melden; Recht: gültige Sitzung + bestätigte Ortszugehörigkeit; Eingabe Ziel-Art, Ziel-ID, Grund; `201`; vertraulich.
  2. `POST /sperren` — blockieren; Recht: gültige Sitzung + bestätigte Ortszugehörigkeit; Eingabe blockiertes Konto; `201`; wirkt sofort.
  3. `DELETE /sperren/{sperre_id}` — aufheben; Recht: nur die sperrende Person; `204`.
  4. `GET /meldungen` — Meldeeingang (offene Meldungen); Recht: aktive Rolle `moderator`; `200` mit Liste (Grund, meldende Person, `ziel_art`, `ziel_id`, Zustand, Zeiten); sonst `403`.
  5. `GET /meldungen/{meldung_id}` — eine Meldung; Recht: aktive Rolle `moderator`; `200`/`404`/`403`.
  6. `POST /meldungen/{meldung_id}/entscheidung` — entscheiden; Recht: aktive Rolle `moderator`; Eingabe `entscheidung` (`ausblenden`/`sperren`/`keine_massnahme`) und `begruendung` (Pflicht); `200`; bei `sperren` wird das betroffene Konto gesperrt. Ruft `ModerationsAblaeufe` auf, baut die Kernregeln nicht nach (V2).
  Die Rechteprüfung sitzt im Dienst (V4). Nicht-Berechtigte erhalten `403`, ohne Meldung oder meldende Person preiszugeben. `401` ohne gültige Sitzung.
- Die Ausblende-Wirkung wird **beim Lesen** abgeleitet; `beitrag` erhält kein neues Feld, die Zustände aus § 26 bleiben unberührt.

**Schritte:**
1. Voraussetzungen lesen: `AGENTS.md`; `datastructure.md` § 43, § 45, § 48; README § 7.2 (M25–M27); `docs/01-mys-schnittstelle.md` § 2–4, § 7; `docs/moderations-protokoll.md` als Stilvorbild.
2. Zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-db`, Port 5435) ausführen und die Zahlen melden (übersprungene getrennt).

**Abnahme:** Bisherige 138 Tests bleiben grün; neue Tests grün:
- Blockieren blendet aus: hat A eine aktive Sperre gegen B, enthält die Pinnwand für A den Beitrag von B nicht; für einen unbeteiligten Nachbarn und für einen Gast bleibt er sichtbar (Gegenprobe).
- Moderativ ausblenden wirkt für alle: nach einer Entscheidung `ausblenden` erscheint der Beitrag in keiner Pinnwand, auch nicht für Gäste.
- Unbelegte Beiträge und Beiträge eines nicht blockierten Verfassers bleiben sichtbar (Gegenprobe gegen zu viel Verstecken).
- Endpunkte: Melden und Sperren nur mit gültiger Sitzung und bestätigter Ortszugehörigkeit (`401`/`403`); Aufheben nur durch die sperrende Person; Meldeeingang, Ansehen und Entscheiden nur für einen aktiven `moderator` (`403` sonst); keine Meldung und keine meldende Person für Nicht-Berechtigte.
- Kein `IRwiZugriff`-Aufruf in diesem Paket; keine neue Tabelle.
Keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
