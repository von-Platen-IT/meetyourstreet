# Protokoll WP-05a Teil 4: Ausblende-Wirkung und Endpunkte (M25, M26, M27; E-MYS-26)

Kennung: MYS-05A-04 · Rolle: Kern-Regeln, Datenhaltung/Zugriff, Schnittstellen (HTTP) · 26.12.2026

## Umfang

Umgesetzt ist die Ausblende-Wirkung im gemeinsamen Raum (M25, M26) und die offenen
HTTP-Endpunkte für Melden, Blockieren und Moderation. **Kein** SignalR, **kein** RWI-Aufruf,
**keine** Oberfläche und keine Vorlage, **keine** neue Tabelle. Die Löschfristen bleiben offen
(GESPRAECH-01, GESPRAECH-02). Der Hinweis auf die verbleibende gemeinsame Sichtbarkeit (M25)
ist Oberfläche und folgt mit WP-06.

## Bausteine

- `src/Mys.Core/ModerationsRegeln.cs`: Ausblendgrund-Konstanten `blockiert`/`moderiert`,
  `IstAusblendgrund`, `IstModerationsZielArt` und die reine Sichtbarkeitsregel
  `IstSichtbar(blockiert, moderiert)`. Kein Datenbank- oder Oberflächenbezug (V2).
- `src/Mys.Data/BeitragRepository.cs`: `PinnwandAsync` um den optionalen lesenden Kontobezug
  (`Guid? leserKontoId = null`) erweitert. Die Ausblendung wird beim Lesen abgeleitet:
  (1) aktive Sperre der lesenden Person gegen den Verfasser blendet nur für diese Person aus;
  (2) aktive Moderationsentscheidung `ausblenden` zu einer entschiedenen Meldung mit
  `ziel_art = 'beitrag'` blendet für alle aus, auch für Gäste. Keyset-Pagination und stabile
  Sortierung bleiben unverändert. Keine zweite Signatur.
- `src/Mys.Data/SichtbarkeitsAblaeufe.cs` (neu): führt `BeitragRepository` und
  `SperreRepository` zusammen und liefert die Pinnwand für eine lesende Person bzw. einen Gast.
- `src/Mys.Web/MeldeEndpunkte.cs` (neu): Endpunkte unter `/api/mys/v1` mit Sitzungsfilter,
  `Cache-Control: no-store` und Problem Details:
  `POST /meldungen`, `POST /sperren`, `DELETE /sperren/{sperre_id}`, `GET /meldungen`,
  `GET /meldungen/{meldung_id}`, `POST /meldungen/{meldung_id}/entscheidung`.
  Die Rechteprüfung sitzt im Dienst (V4); die Kernregeln werden über die Abläufe aufgerufen (V2).
- `src/Mys.Web/DependencyInjection.cs`: `MapMysApi` um `MeldeEndpunkte.Map(endpoints)` ergänzt.
- `tests/Mys.Tests/MeldeEndpunktTests.cs` (neu): 7 Tests zu Ausblenden, Gegenproben, Rechten
  und fehlendem RWI-Aufruf.
- `datastructure.md` § 48: GESPRAECH-03 von `[OFF]` auf `[ENT]` gesetzt (unbefristet bis
  Aufhebung, sofortige Wirkung; E-MYS-24). Sonst keine Änderung.
- `docs/01-mys-schnittstelle.md`: § 2 um „Meldeeingang“, „Meldung ansehen“ und „Entscheiden“
  ergänzt; § 4 um die Rechteprüfung über die aktive Rolle `moderator`; § 7 API-01 und API-04
  für diese Vorgänge als bestätigt gekennzeichnet, übrige Vorschläge offen.

## Fälle: Beispiel und Gegenbeispiel

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Blockieren blendet aus | A hat eine aktive Sperre gegen B; die Pinnwand für A enthält den Beitrag von B nicht. (Test `BlockierenBlendetNurFuerBlockierendePersonAus`) | Ein unbeteiligter Nachbar und ein Gast sehen den Beitrag von B weiterhin. |
| Moderativ ausblenden wirkt für alle | Nach einer Entscheidung `ausblenden` erscheint der Beitrag in keiner Pinnwand, auch nicht für Gäste. (Test `ModerativAusblendenWirktFuerAlle`) | — |
| Gegenprobe gegen zu viel Verstecken | Ein Beitrag eines nicht blockierten Verfassers bleibt für A sichtbar; Gäste sehen beide Beiträge. (Test `UnbelegteUndNichtBlockierteBleibenSichtbar`) | — |
| Melden und Sperren | Nur mit gültiger Sitzung und bestätigter Ortszugehörigkeit: `201`. (Test `MeldenUndSperrenNurMitSitzungUndBestaetigterOrtszugehoerigkeit`) | Ohne Sitzung `401`; mit unbestaetigter Ortszugehörigkeit `403`. |
| Aufheben | Nur die sperrende Person hebt auf: `204`. (Test `AufhebenNurDurchSperrendePerson`) | Das blockierte Konto erhält `403`. |
| Meldeeingang, Ansehen, Entscheiden | Ein aktiver `moderator` erhält `200`; unbekannte Meldung `404`. (Test `MeldeeingangAnsehenEntscheidenNurFuerModerator`) | Nicht-Berechtigte erhalten `403`, ohne Meldung oder meldende Person preiszugeben. |
| Kein RWI-Aufruf | `MeldeEndpunkte` und `SichtbarkeitsAblaeufe` halten keinen `IRwiZugriff`. (Test `KeinRwiZugriffInMeldeEndpunktenUndSichtbarkeit`) | — |

## Ausgeführte Prüfläufe

- Schritt 0: `grep -rn "DROP TABLE" tests/` — die vorhandenen Listen sind unverändert; keine
  Ergänzung nötig, weil keine neue Tabelle entsteht.
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container
  `mys-mys-db-1`, Port 5435): **145 gesamt, 145 erfolgreich, 0 fehlgeschlagen, 0 übersprungen**
  (44,8 s). Davon 7 neue Tests in `tests/Mys.Tests/MeldeEndpunktTests.cs`; die bisherigen 138
  Tests bleiben grün.
- Hinweis zur Prüfdatenbank: Das Passwort der Rolle `mys` im Container passte nicht zum
  Container-Env; es wurde in der eigenen Prüfdatenbank auf den Env-Wert gesetzt, ohne Ausgabe.

## Offene Punkte

- Löschfristen für Meldungen und Moderationsentscheidungen (GESPRAECH-02) bleiben offen; nicht
  erfunden.
- Hinweis auf die verbleibende gemeinsame Sichtbarkeit (M25) ist Oberfläche und folgt mit WP-06.
- SignalR-Hinweise, Oberfläche und Vorlage folgen mit WP-06.
