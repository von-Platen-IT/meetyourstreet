# Auftrag an Zoo Code

Kennung: MYS-06-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 1: Pinnwand lesen (M05, M12, M13; A2) — öffentlicher Leseendpunkt

Rolle: Daten + Web. Die Serverfunktionen aus WP-05/05a/05b/05c sind abgenommen. WP-06 (Browser-
ansichten A1–A11, zuerst ohne Echtzeit) beginnt auf der Dienstseite: A2 „Meine Nachbarschaft“ braucht
die **Pinnwand eines Ortes**. Die Abfrage liegt bereits fertig vor — `BeitragRepository.PinnwandAsync`
(veröffentlicht, neueste zuerst, Keyset über `(veroeffentlicht_am, beitrag_id)`, moderative
Ausblendung, Sperrfilter). Es fehlen nur der lesende Ablauf (Zuordnung des Anzeigenamens), **ein**
HTTP-Endpunkt und die Prüfläufe. Die Filter nach Art und Zeitraum (M12, M13) folgen in einem späteren
Teil, ebenso das Kopf-Feld `GET /api/mys/v1/meta` (M01).

**Kein** SignalR, **keine** Oberfläche/Vorlage, **keine** neue Tabelle (daher **keine** Änderung an
`db/mys-schema.sql` und **keine** Änderung an den Aufräum-Blöcken der Tests), **keine** Migration beim
Start, **keine** Veröffentlichung im Netz, **keine** Änderung am RWI, **kein** RWI-Aufruf.

**Vorab — genau lesen:**

- `src/Mys.Data/BeitragRepository.cs` — `PinnwandAsync(Guid ortId, DateTimeOffset? vorVeroeffentlichtAm,
  Guid? vorBeitragId, int limit, Guid? leserKontoId = null)`: veröffentlichte Beiträge des Ortes,
  `ORDER BY b.veroeffentlicht_am DESC, b.beitrag_id DESC`, Keyset-Grenze `(b.veroeffentlicht_am,
  b.beitrag_id) < (@VorAm, @VorId)`, moderative Ausblendung und — nur wenn `leserKontoId` gesetzt —
  Sperrfilter. **Diese Methode unverändert verwenden**, keine zweite Pinnwandabfrage schreiben.
- `src/Mys.Data/BeitragEintrag.cs` — `BeitragId`, `VerfasserKontoId`, `Art`, `Text`, `ElternbeitragId`,
  `VeroeffentlichtAm`.
- `src/Mys.Data/KontoRepository.cs` — `LadenAsync(Guid kontoId)` liefert `KontoEintrag` mit
  `Anzeigename` (keine zweite Kontoabfrage erfinden).
- `src/Mys.Data/BeitragAblaeufe.cs` — Muster eines Ablaufs mit eigenem Ergebnis-Record.
- `src/Mys.Data/DependencyInjection.cs` — Registrierung der Abläufe (Singleton); hier den neuen Ablauf
  ergänzen.
- `src/Mys.Web/Sitzung.cs` — `SitzungCookie.Name` (`mys_sitzung`), `SitzungFilter`, `SitzungKontext`
  (`Sitzung`, `Konto`), `SitzungRepository`. Der neue Endpunkt ist **offen** (kein `SitzungFilter`);
  eine vorhandene gültige Sitzung wird optional ausgelesen, eine fehlende oder ungültige gilt als Gast.
- `src/Mys.Web/BeitragEndpunkte.cs` — das Muster: `MapGroup(Basis)` mit `no-store`-Filter, Anfrage-/
  Antwort-Records mit `[property: JsonPropertyName(...)]`, `FuehreAus`, `ProblemHelfer.Fehler`.
  **Diese Datei ist die einzige zu ändernde Webdatei.**
- `docs/01-mys-schnittstelle.md` § 2 — die Zeilenliste der Vorgänge; hier kommt die neue Zeile
  „Pinnwand lesen“ hinzu. `README.md` § 7.2 (M05, M12, M13) und § 6.1 (A2); `uistructure.md` § 4 (A2)
  als Grundlage der Bindung.
- `tests/Mys.Tests/TerminwahlFreigabeEndpunktTests.cs` und `InitiativeErgebnisEndpunktTests.cs` — das
  Prüfmuster (`WebApplicationFactory<Program>`, `MYS_TEST_CONNECTION`, Schema-Anwendung, Ort/Konto/
  Beitrag über die vorhandenen Abläufe, Gegenproben als zusätzliche Aufrufe derselben Testmethode).

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Data/PinnwandAblaeufe.cs` — **neu**. Ein lesender Ablauf, kein Schreibweg:
   - `public sealed record PinnwandZeile(Guid BeitragId, string Art, string? Text, string? Anzeigename,
     DateTimeOffset? VeroeffentlichtAm, Guid? ElternbeitragId)`
   - `public sealed record PinnwandErgebnis(IReadOnlyList<PinnwandZeile> Beitraege, DateTimeOffset?
     VorVeroeffentlichtAm, Guid? VorBeitragId)`
   - `public sealed class PinnwandAblaeufe` mit den Abhängigkeiten `BeitragRepository` und
     `KontoRepository` und **einer** öffentlichen Methode `PinnwandLesenAsync(Guid ortId, int limit,
     DateTimeOffset? vorVeroeffentlichtAm, Guid? vorBeitragId, Guid? leserKontoId = null,
     CancellationToken cancellationToken = default)`:
     1. `limit`: größer 0 und höchstens 50, sonst `ArgumentOutOfRangeException` (der Endpunkt bildet das
        auf `400` ab).
     2. `BeitragRepository.PinnwandAsync(ortId, vorVeroefflichtAm, vorBeitragId, limit, leserKontoId)`
        aufrufen.
     3. Für jede Zeile den `Anzeigename` über `KontoRepository.LadenAsync(VerfasserKontoId)` holen; ein
        fehlender `verfasser_konto_id` oder ein nicht ladbares Konto ergibt `Anzeigename = null`, ohne
        die Liste abzubrechen.
     4. `VorVeroeffentlichtAm`/`VorBeitragId` = Keyset des **letzten** gelieferten Beitrags (oder beide
        `null` bei leerer Liste), damit der Browser „Ältere laden“ ohne Doppeleinträge stellen kann.
   - Kopfkommentar mit Verweis auf `README.md` § 7.2 M05, § 6.1 A2, `uistructure.md` § 4 und E-MYS-51.
   - Kein RWI-Aufruf, kein SignalR, keine Regel zweimal schreiben (V2).
2. `src/Mys.Data/DependencyInjection.cs` — `PinnwandAblaeufe` neben den vorhandenen Abläufen als
   Singleton registrieren. Sonst unverändert.
3. `src/Mys.Web/BeitragEndpunkte.cs` — additive Ergänzungen (bestehende Endpunkte, Handler und
   Hilfsmethoden unverändert lassen):
   - **Ein** Antwort-Record `PinnwandAntwort` mit
     `[property: JsonPropertyName("beitraege")] IReadOnlyList<PinnwandZeile> Beitraege`,
     `[property: JsonPropertyName("vor")] PinnwandVor? Vor`; sowie
     `public sealed record PinnwandVor([property: JsonPropertyName("veroeffentlicht_am")]
     DateTimeOffset VeroeffentlichtAm, [property: JsonPropertyName("beitrag_id")] Guid BeitragId)`.
   - **Eine** neue Registrierung in `Map`:
     `gruppe.MapGet("/beitraege", PinnwandAsync);` — **ohne** `SitzungFilter`, damit Gäste lesen können
     (README § 3 „Lesen ohne Konto“).
   - **Ein** neuer Handler `PinnwandAsync(HttpContext http, MysDb db, PinnwandAblaeufe pinnwand,
     CancellationToken cancellationToken)` in `FuehreAus`: `ort_id` aus der Abfrage lesen und als Guid
     parsen (fehlt oder unparsebar → `ProblemHelfer.Fehler(http, 400, "eingabe", …)`); `limit` optional
     (Standard 20, Grenzen 1–50, sonst `400`); `vor_veroeffentlicht_am` und `vor_beitrag_id` nur
     **gemeinsam** (einer allein → `400`); die optionale Sitzung auslesen (Cookie wie im `SitzungFilter`,
     gültige Sitzung → `KontoId`, sonst `null`); den Ablauf aufrufen und
     `Results.Json(antwort, statusCode: 200)` liefern. `ArgumentOutOfRangeException` des Ablaufs auf
     `400` abbilden.
   - **Ein** neuer Helfer für die optionale Sitzung (eigene Methode, damit die vorhandenen schreibenden
     Handler unberührt bleiben) — Muster aus `Sitzung.cs`; fehlende/ungültige Sitzung ergibt `null`.
   - Sonst unverändert.
4. `docs/entscheidungen.md` — **eine** neue Entscheidung am Ende: `E-MYS-51 · Pinnwand lesen (M05, M12,
   M13; A2)`. **Frage:** Woher liest mys die Pinnwand eines Ortes, wer darf lesen, und wie wird „Ältere
   laden“ ohne Doppeleinträge gelöst? **Wahl:** `GET /api/mys/v1/beitraege?ort_id=&limit=&
   vor_veroeffentlicht_am=&vor_beitrag_id=`; **öffentlich** (kein Sitzungsfilter, Gäste lesen — README
   § 3 „Lesen ohne Konto“), eine vorhandene gültige Sitzung verstärkt die Ausblendung (Sperrfilter);
   Pflicht `ort_id`, `limit` 1–50 (Standard 20); Keyset über `(veroeffentlicht_am, beitrag_id)`
   (neueste zuerst, kein Offset); Antwort `{ beitraege: [ { beitrag_id, art, text, anzeigename,
   veroeffentlicht_am, elternbeitrag_id } ], vor: { veroeffentlicht_am, beitrag_id } | null }`;
   gelesen wird aus der **eigenen Ablage** (`BeitragRepository.PinnwandAsync`), der Anzeigename kommt
   aus `konto`. **Begründung:** Jeder öffentliche Beitrag der Instanz liegt auch in mys; der RWI-Feed
   (`GET /api/v1/feed`) führt nur `{guid, url}` **ohne Text** und ohne Keyset-Grenze (RWI-Vertrag v1,
   gelesen `~/webprojects/rwi/docs/02-api-vertrag.md`, Abschnitt `GET /api/v1/feed`; README § 5.4), ein
   Feed-Abruf brächte in Stufe 1 keinen zusätzlichen Inhalt, aber einen zusätzlichen Ausfallpfad; das
   entspricht M01 („bei RWI-Ausfall bleiben bekannte Ortsbeiträge über die mys-Datenbank lesbar“).
   **Verworfen:** die Pinnwand über den RWI-Feed zu holen; Offset-Pagination; Sortierung nach
   `erstellt_am` statt `veroeffentlicht_am` (maßgeblich ist die E29-Veröffentlichungszeit, A2 „neueste
   zuerst“); den Text serverseitig zu kürzen (der Browser kürzt die Anzeige, U2/U3).
5. `docs/01-mys-schnittstelle.md` — **eine** neue Zeile in § 2 (die übrigen Zeilen unverändert):
   Vorgang **Pinnwand lesen** | `GET /api/mys/v1/beitraege?ort_id=&limit=&vor_veroeffentlicht_am=&
   vor_beitrag_id=` (bestätigt, E-MYS-51) | Aufrufer Gast/Nachbar | Recht: keine | Eingabe `ort_id`,
   `limit` (1–50), Keyset des letzten Eintrags | Erfolg `200`; `{beitraege, vor}`, veröffentlichte
   Beiträge des Ortes, neueste zuerst | Wiederholung: wiederholbar, Keyset ohne Doppeleinträge | Fehler
   `400` | Sichtbarkeit öffentlich | Hinweisbereich `board`.
6. `tests/Mys.Tests/PinnwandEndpunktTests.cs` — **neu**, echter HTTP-Lauf über
   `WebApplicationFactory<Program>` (Muster `TerminwahlFreigabeEndpunktTests.cs`): Schema-Anwendung,
   Ort/Konten/Beiträge über die vorhandenen Abläufe bzw. Endpunkte, RWI-Ersatz. Fälle:
   - **Beispiel:** mehrere veröffentlichte Beiträge eines Ortes, Gast ohne Cookie → `200`; Liste
     enthält nur veröffentlichte Beiträge, **neueste zuerst**, je Zeile `beitrag_id`, `art`, `text`,
     `anzeigename`; `vor` ist das Keyset des letzten Eintrags.
   - **Ältere laden:** zweiter Aufruf mit dem gelieferten `vor` → `200`, keine Doppeleinträge, keine
     Lücke; Gesamtzahl über beide Seiten = Anzahl veröffentlichter Beiträge.
   - **Keine Vorschau:** ein unveröffentlichter und ein widerrufener Beitrag desselben Ortes erscheinen
     nicht.
   - **Moderation:** ein per Moderationsentscheidung `ausblenden` ausgeblendeter Beitrag fehlt.
   - **Sperre:** mit Sitzung des blockierenden Kontos fehlt der Beitrag des blockierten Verfassers;
     für den Gast (ohne Sitzung) ist er sichtbar.
   - **Gegenbeispiele:** `ort_id` fehlt → `400`; `ort_id` unparsebar → `400`; `limit=0` oder `limit=51`
     → `400`; nur `vor_veroeffentlicht_am` ohne `vor_beitrag_id` (und umgekehrt) → `400`; fremder Ort
     ohne Beiträge → `200` mit leerer Liste und `vor = null`.
   - **Abgrenzung:** kein SignalR (wie in `TerminwahlFreigabeEndpunktTests`: kein Typ der Web-Assembly
     mit Namensende `Hub`) und kein RWI-Aufruf (der RWI-Ersatz meldet keine Aufrufe).

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Endpunkt | `GET …/beitraege?ort_id=…` als Gast → `200` | `ort_id` fehlt → `400` |
| Inhalt | nur veröffentlichte Beiträge, neueste zuerst | unveröffentlichter/widerrufener fehlt |
| Ältere laden | Keyset liefert die nächste Seite ohne Dublette | halbes Keyset → `400` |
| Anzeigename | je Zeile Anzeigename aus `konto` | kein zweiter Weg, keine Konto-Kennung im Ergebnis |
| Moderation/Sperre | ausgeblendeter Beitrag und blockierter Verfasser fehlen | leere Liste → `200`, `vor = null` |
| Grenzen | `limit` im Bereich 1–50 | `limit=0`/`limit=51` → `400` |
| Öffentlichkeit | Lesen ohne Konto möglich | kein RWI-Aufruf, kein SignalR |

**Ausgeschlossen:** kein SignalR, keine Oberfläche/Vorlage, keine neue Tabelle (keine Änderung an
`db/mys-schema.sql` und keine Änderung an den Aufräum-Blöcken der Tests), kein `GET /api/mys/v1/meta`,
keine Filter nach Art oder Zeitraum, keine Ortssuche/„Orte in der Nähe“, keine Migration beim Start,
keine Veröffentlichung im Netz, keine Änderung an `uistructure.md`, `abbildung-rwi.md`, `README.md`
oder am RWI, kein Eingriff in andere Endpunktdateien außer `BeitragEndpunkte.cs`, keine Änderung an
bestehenden Abläufen oder an `BeitragRepository.PinnwandAsync`, keine Git-Befehle. Nur bei echt offener
fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` in der
Prüfdatenbank hat oft kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden (`Host=127.0.0.1;Port=5435;Database=mys_test;Username=mys;Password=<wert>`).
Scheitert das Sammelkommando an der Handshake-Stufe, die Testassembly direkt ausführen
(`dotnet tests/Mys.Tests/bin/Debug/net10.0/Mys.Tests.dll -noColor`) und beide Ausgaben melden.
Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-01**, danach Stopp.
