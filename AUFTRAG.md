# Auftrag an Zoo Code

Kennung: MYS-06-13
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 13: Gezieltes Abmelden eines Geräts in A6 (Korrektur aus MYS-06-12)

Rolle: Schnittstelle (Web) und Oberfläche. Teil 12 (MYS-06-12) ist geprüft und im Übrigen übernommen:
A6 `/konto.html` mit `konto.js` wird ausgeliefert, die Nachtragsstellen in `uistructure.md` stimmen,
309 Prüffälle grün (von Hermes selbst reproduziert: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler,
`dotnet test --solution Mys.slnx` 309 gesamt, 309 erfolgreich, 0 übersprungen). **Ein Mangel bleibt:**
Der Knopf „Abmelden" in jeder Sitzungszeile ruft `POST /api/mys/v1/konto/abmeldung` an; dieser Weg beendet
die **eigene** Sitzung und löscht das Cookie. Ein Klick auf die Zeile eines fremden Geräts meldet damit den
Bediener selbst ab, während das fremde Gerät angemeldet bleibt — Widerspruch zu `uistructure.md` § 7.4
Zeile 6 („Diese Sitzung wird beendet") und zu README § 7.2 / `datastructure.md` („gezieltes Abmelden eines
Geräts").

Die Entscheidung steht in **neu E-MYS-64** in `docs/entscheidungen.md` — dort bereits protokolliert,
**nicht** ändern.

**Kein** weiteres Schreiben: keine Ansicht A5, A7–A11, kein SignalR, keine Echtzeit, keine
Installation/PWA, keine neue Tabelle, keine Schema- oder Migrationsänderung, **keine** Umbenennung
bestehender Endpunkte oder Antwortfelder, kein RWI-Aufruf, keine Änderung am RWI, keine Git-Befehle.

**Vorab — genau lesen:**

- `uistructure.md` § 7.2 Punkt 5, § 7.4 Zeilen 6 und 7, § 7.5 (Zeilen „Sitzungen", „Abmelden",
  „Alle Sitzungen abmelden"), § 7.7, § 10 (UI-09).
- `docs/entscheidungen.md` E-MYS-63, **E-MYS-64**.
- `src/Mys.Web/KontoEndpunkte.cs` — der `Map(...)`-Block, `SitzungenAsync`, `AbmeldungAsync`,
  `AlleAbmeldungAsync`, `SitzungAntwort`, `SitzungKontextAus`, `SitzungCookie`; `src/Mys.Web/Sitzung.cs`
  (`SitzungFilter` → `401`).
- `src/Mys.Data/SitzungRepository.cs` (`ListeJeKontoAsync`, `WiderrufenAsync`),
  `src/Mys.Data/SitzungEintrag.cs` (`KontoId`), `src/Mys.Data/KontoAblaeufe.cs` (`AbmeldenAsync(sitzungId)`).
- `src/Mys.Web/wwwroot/konto.js` (`sitzungAbmelden`, `sitzungenLaden`, `alleSitzungenAbmelden`) und
  `konto.html` (Sitzungsliste).
- `tests/Mys.Tests/OberflaecheTests.cs`.
- Hinweis: `docs/01-mys-schnittstelle.md` § 2 führt die Sitzungswege noch als Vorschlag
  (`/api/mys/v1/sitzungen/…`). Maßgeblich sind die gebauten Wege unter `/api/mys/v1/konto` (E-MYS-64);
  diese Datei wird hier **nicht** geändert.

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**), nur § 7.5: die Zeile „Sitzungen" um den Satz
   ergänzen, dass jede Zeile mit ihrer `sitzungId` bedient wird; darunter eine neue Zeile
   „**Sitzung abmelden (je Gerät):** `DELETE /api/mys/v1/konto/sitzungen/{sitzungId}`; Antwort `204`,
   sonst `404`; widerruft die genannte Sitzung, auch wenn sie nicht die eigene ist; war es die eigene,
   wird zusätzlich das Cookie gelöscht (`[ENT]`, `docs/entscheidungen.md` E-MYS-64)."
   § 7.2, § 7.4, § 7.7 und § 10 bleiben **unverändert**.
2. `src/Mys.Web/KontoEndpunkte.cs` — **ergänzen**, nichts umbenennen und kein bestehendes Antwortfeld
   ändern: in der Gruppe `gruppe.MapDelete("/sitzungen/{sitzungId:guid}", SitzungAbmeldenAsync)
   .AddEndpointFilter<SitzungFilter>();` und die Methode
   `SitzungAbmeldenAsync(Guid sitzungId, HttpContext http, IKontoAblaeufe ablaeufe,
   SitzungRepository sitzungen, IHostEnvironment environment, CancellationToken cancellationToken)`:
   die Sitzungen des Aufrufers über `sitzungen.ListeJeKontoAsync(kontext.Konto.KontoId)` laden; ist
   `sitzungId` nicht darunter → `ProblemHelfer.Fehler(http, 404, "sitzung_nicht_gefunden",
   "Sitzung nicht gefunden", …)`; sonst `await ablaeufe.AbmeldenAsync(sitzungId, cancellationToken)`;
   war `sitzungId` die eigene Sitzung, zusätzlich `SitzungCookie.Loesche(http, environment.IsProduction())`;
   Antwort `Results.NoContent()`. Eine fremde, geratene `sitzungId` darf **nichts** widerrufen.
3. `src/Mys.Web/wwwroot/konto.js` — nur `sitzungAbmelden(s)` umstellen auf
   `DELETE Mys.API_BASIS + '/konto/sitzungen/' + encodeURIComponent(s.sitzungId)`; `204` → Sitzungsliste
   neu laden und „Die Sitzung ist beendet."; `404` → Satz mit technischem Code `404`; `401` →
   Weiterleitung zu A1. `abmelden()` (Knopf am Ende) bleibt auf `POST /konto/abmeldung`,
   `alleSitzungenAbmelden()` auf `POST /konto/abmeldung/alle`. Sonst nichts: kein weiterer Endpunkt,
   kein `innerHTML` mit Fremdtext, kein `http://`/`https://`, kein Passwort und kein Token im lokalen
   Speicher.
4. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an den
   Aufräum-Blöcken der übrigen Testdateien; geprüft: derzeit 38 Dateien mit `DROP TABLE`-Blöcken):
   `DELETE /api/mys/v1/konto/sitzungen/{beliebige Guid}` ohne Sitzung → `401`; `konto.js` trägt
   `/konto/sitzungen/` und weiterhin kein `http://`/`https://`. Die vorhandenen 309 Prüffälle bleiben grün.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Eigene Sitzung | `DELETE /api/mys/v1/konto/sitzungen/{eigene sitzungId}` → `204`, Cookie gelöscht, nächster Aufruf `GET /api/mys/v1/konto` → `401` | `POST /api/mys/v1/konto/abmeldung` bleibt unverändert `204` mit Cookie-Löschung |
| Fremde Sitzung desselben Kontos | `DELETE …/{sitzungId eines zweiten Geräts}` → `204`; `GET /konto/sitzungen` zeigt diese Zeile widerrufen, die eigene Sitzung bleibt gültig | `DELETE …/{sitzungId eines fremden Kontos}` → `404`; die fremde Sitzung bleibt bestehen, kein Widerruf, keine Auskunft über deren Existenz |
| Unbekannt / wiederholt | `DELETE …/{nicht vorhandene Guid}` → `404` | dieselbe Sitzung zweimal abmelden → `404`, kein `500` |
| Ohne Sitzung | `DELETE /api/mys/v1/konto/sitzungen/{beliebige Guid}` → `401` (`SitzungFilter`) | `GET /konto/sitzungen` ohne Sitzung bleibt `401` |
| Oberfläche | der Knopf je Sitzungszeile ruft den neuen Weg an; nach Erfolg Rückmeldung in einfacher Sprache, Fehler mit technischem Code klein darunter (M16) | „Abmelden" am Ende und „Alle Sitzungen abmelden" rufen weiterhin ihre alten Wege an; kein `innerHTML`, kein `http://`/`https://`, kein Feld umbenannt |
| Nachtrag | § 7.5 nennt `DELETE /api/mys/v1/konto/sitzungen/{sitzungId}` mit `[ENT]` (E-MYS-64) | § 7.2, § 7.4, § 7.7 und § 10 bleiben unverändert; `KontoEndpunkte.cs` verliert keinen bestehenden Weg |

**Ausgeschlossen:** keine Ansicht A5, A7–A11, keine Änderung an `README.md`, `datastructure.md`,
`abbildung-rwi.md`, `docs/entscheidungen.md`, `docs/01-mys-schnittstelle.md` oder
`docs/wp-06-pruefprotokoll.md`, keine Umbenennung von Endpunkten oder Antwortfeldern, kein SignalR,
keine Echtzeit, keine Installation/PWA, keine Git-Befehle, keine fremden Server. Nur bei echt offener
fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares
Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 309 Prüffälle grün (von Hermes reproduziert:
309 gesamt, 309 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests getrennt melden.
Bericht in `BERICHT.md` mit Kennung **MYS-06-13**, danach Stopp.
