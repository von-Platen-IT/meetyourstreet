# Auftrag an Zoo Code

Kennung: MYS-06-06
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 6: Eigenes Konto lesen (M03, M04, M05-Kopf; A1/A2/A6) — `GET /api/mys/v1/konto`

Rolle: Daten + Web. Teil 5 (Einzelner Beitrag samt Antworten, MYS-06-05) ist abgenommen. Die
öffentlichen Leseendpunkte für A2 stehen (`GET /beitraege`, `GET /orte`, `GET /orte/{id}/nachbarn`,
`GET /meta`). Vor der Oberfläche fehlt noch der **Kopf für den angemeldeten Fall**: nach dem Neuladen
(M04) braucht die Oberfläche den eigenen **Anzeigenamen** (M05 je Zeile), den **Heim-Ort** und den
**Ortszugehörigkeits-Zustand** (M03 im Kopf sichtbar). Diese Angaben stecken nur in der Tabelle
`konto`; dafür gibt es bisher **keinen** Leseweg (`GET /api/mys/v1/konto` fehlt). Die fachliche
Festlegung steht in **E-MYS-56** (`docs/entscheidungen.md`, dort bereits protokolliert — **nicht**
ändern). E-MYS-54 bleibt: der Heimatort kommt **nicht** in `/meta`.

**Kein** SignalR, **keine** Oberfläche/Vorlage, **keine** neue Tabelle (daher **keine** Änderung an
`db/mys-schema.sql` und **keine** Änderung an den Aufräum-Blöcken der Tests), **keine** Migration,
**keine** Änderung an `/meta`, **keine** Veröffentlichung im Netz, **kein** RWI-Aufruf, **keine**
Änderung am RWI.

**Vorab — genau lesen:**

- `src/Mys.Web/KontoEndpunkte.cs` — die Gruppe `Basis` (`/api/mys/v1/konto`), der `no-store`-Filter,
  `SitzungFilter`, `SitzungKontextAus(http)` (liefert u. a. `Konto.KontoId`), `FuehreAus`,
  `ProblemHelfer.Fehler`. Muster „gültige Sitzung“ vs. „kein Recht“.
- `src/Mys.Data/KontoRepository.cs` — `LadenAsync(Guid kontoId)` liefert `KontoEintrag` (u. a.
  `Anzeigename`, `OrtId`, `OrtszugehoerigkeitStatus`, `Zustand`).
- `src/Mys.Data/OrtRepository.cs` — `LesenAsync(Guid ortId)` liefert den Ortsnamen (Muster:
  `BeitragVerlaufAblaeufe.OrtsnameAsync`).
- `src/Mys.Data/KontoEintrag.cs`; `db/mys-schema.sql` Tabelle `konto` (Spalten `anzeigename`,
  `ort_id`, `ortszugehoerigkeit_status`, `zustand`).
- `uistructure.md` § 6.5/§ 7.5 (A1/A6 binden an `/api/mys/v1/konto`), § 4.5 (A2-Kopf);
  `README.md` § 7.2 M03/M04/M05; `docs/01-mys-schnittstelle.md` § 2.
- RWI: **kein Aufruf**, keine Änderung.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Data/KontoAblaeufe.cs` — **ergänzen** (vorhandene Methoden unverändert): eine **lesende**
   Methode `KontoLesenAsync(Guid kontoId)`, die `KontoEintrag` lädt, den Ortsnamen über
   `OrtRepository.LesenAsync` ergänzt und ein Ergebnisrecord liefert (Konto-Id, Anzeigename, Ort-Id,
   Ort-Name, Ortszugehörigkeit-Status, Zustand). Ein **fehlender** Ort ergibt `ort = null` (und
   `ort_id = null`), **ohne** abzubrechen. Kein Schreibweg, kein RWI, kein SignalR. Ist der Ablauf
   heute anders benannt/aufgeteilt, hier passend einordnen — keine zweite Ablaufklasse für dieselbe
   Sache (V2).
2. `src/Mys.Web/KontoEndpunkte.cs` — **ergänzen**: der Weg `gruppe.MapGet("", EigenesKontoAsync)`,
   sodass der Endpunkt **genau** `GET /api/mys/v1/konto` ist (nicht `…/konto/`), **mit**
   `AddEndpointFilter<SitzungFilter>()`. Antwort `200` mit
   `{ konto_id, anzeigename, ort_id, ort, ortszugehoerigkeit_status, zustand }` (nur eigenes Konto;
   fehlender Ort → `ort`/`ort_id` `null`). Ohne gültige Sitzung `401` (wie die übrigen konto-Wege).
   Kein fremdes Konto, kein RWI, kein SignalR, kein Passwort/keine E-Mail im Ergebnis. Die vorhandenen
   Wege (`POST`, `DELETE`, `GET /sitzungen`) bleiben unverändert.
3. `docs/01-mys-schnittstelle.md` — in § 2 **eine neue Zeile** „Eigenes Konto lesen“ bei den
   Konto-Zeilen: Endpunkt `GET /api/mys/v1/konto` **(bestätigt, E-MYS-56)**; Aufrufer Nachbar; Recht
   nur eigenes Konto (gültige Sitzung); Eingabe —; Erfolg `200; { konto_id, anzeigename, ort_id, ort,
   ortszugehoerigkeit_status, zustand }`; wiederholbar; Fehler `401`; Sichtbarkeit nur eigenes Konto;
   Hinweisbereich —. Sonst nichts ändern.
4. `uistructure.md` — **Nachtrag** (U0, **als erstes**): in § 6.5 und § 7.5 je ein Satz, dass der Kopf
   bzw. „Mein Konto“ den eigenen Anzeigenamen, den Heim-Ort und den Ortszugehörigkeits-Zustand aus
   `GET /api/mys/v1/konto` bezieht; in § 4.5 (A2-Kopf) ebenso. Sonst nichts ändern.
5. `tests/Mys.Tests/KontoLesenEndpunktTests.cs` — **neu**, echter HTTP-Lauf über
   `WebApplicationFactory<Program>` (Muster `KontoEndpunktTests.cs` / `BeitragVerlaufEndpunktTests.cs`):
   Schema anwenden, Registrierung + Bestätigung + Anmeldung, dann `GET /api/mys/v1/konto`.
   **Keine neue Tabelle** → **keine** Änderung an den Aufräum-Blöcken der übrigen Testdateien.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Konto lesen | angemeldeter Nachbar mit Ort → `200`; `anzeigename`, `ort_id`, `ort` (Name), `ortszugehoerigkeit_status`, `zustand` gesetzt | ohne Cookie → `401`; nach `POST /api/mys/v1/konto/abmeldung` (Cookie weg) → `401` |
| Nur eigenes | Name/Ort stammen aus dem Konto der Sitzung | ein zweites Konto sieht **seinen** Anzeigenamen, nie den des ersten; keine fremde `konto_id` |
| Fehlender Ort | Konto ohne `ort_id` → `ort` `null`, kein Abbruch, `200` | leerer Anzeigename → kein Absturz |
| Abgrenzung | kein Passwort, keine E-Mail, kein Hash im Ergebnis; kein RWI-Aufruf; keine Zählungen | `/meta` unverändert (`{ mys, rwi }`); `POST`/`DELETE`-Zeilen unverändert; keine Schema-/Migrationsänderung |

**Ausgeschlossen:** kein SignalR, keine Oberfläche/Vorlage, keine neue Tabelle, keine Schema- oder
Migrationsänderung, keine Änderung an anderen Endpunktdateien als `KontoEndpunkte.cs`, keine Änderung
an `README.md`, `datastructure.md`, `abbildung-rwi.md` oder `docs/entscheidungen.md`, keine
Git-Befehle. Nur bei echt offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md`
protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Ausgelassene Tests getrennt melden. Derzeit sind 296
Prüffälle grün; die neuen kommen hinzu.
Bericht in `BERICHT.md` mit Kennung **MYS-06-06**, danach Stopp.
