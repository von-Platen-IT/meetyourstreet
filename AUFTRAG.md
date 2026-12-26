# Auftrag an Zoo Code

Kennung: MYS-06-07
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 7: Oberflächengerüst und Pinnwand lesen (M05, M12, M13, M01, M10/M11; A2)

Rolle: Oberfläche + Gerüst. Teil 6 (Eigenes Konto lesen, MYS-06-06) ist abgenommen. Die öffentlichen
Lesewege für A2 stehen (`GET /beitraege`, `GET /orte`, `GET /orte/{id}/nachbarn`, `GET /meta`,
`GET /konto`). Jetzt entsteht die **erste Browseransicht**: A2 „Meine Nachbarschaft" (Startseite) als
**öffentlich lesbare** Pinnwand samt gemeinsamem Gerüst (Kopf, Bereichsleiste, Hell/Dunkel).
Die fachlichen Festlegungen stehen in **E-MYS-57** und **E-MYS-58** (`docs/entscheidungen.md`, dort
bereits protokolliert — **nicht** ändern).

**Kein** SignalR, **kein** „Neue Beiträge anzeigen", **keine** Echtzeit, **keine** Installation/PWA,
**kein** Schreiben (A4), **keine** Anmeldung (A1), **keine** Beitragsansicht (A3), **keine** neue
Tabelle, **keine** Schema- oder Migrationsänderung, **keine** Änderung an bestehenden Endpunkten oder
Antwortfeldern, **kein** RWI-Aufruf, **keine** Änderung am RWI.

**Vorab — genau lesen:**

- `uistructure.md` § 1 (U1–U9), § 2.1–2.5, § 3 (A2-Zeile), § 4.1–4.8 (A2 im Detail), § 8, § 9.1/9.2/9.4.
- `docs/entscheidungen.md` E-MYS-53, E-MYS-54, E-MYS-56, **E-MYS-57**, **E-MYS-58**.
- `src/Mys.Web/BeitragEndpunkte.cs` (Listenantwort, Keyset für „Ältere laden"), `OrteEndpunkte.cs`,
  `MetaEndpunkte.cs`, `KontoEndpunkte.cs` (Kopf), `docs/01-mys-schnittstelle.md` § 2.
- `src/Mys.Api/Program.cs`, `src/Mys.Web/DependencyInjection.cs`, `src/Mys.Web/Mys.Web.csproj`.
- README § 7.2 M05, M10–M13; § 3.6 (ZM8: keine Adresse im gebauten Stand), § 3.9; § 6.3 (fünf Bereiche).

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Web/wwwroot/lib/` — **neu**: Bootstrap (CSS und JS-Bundle) und Alpine.js **örtlich**
   ablegen (offizielle Auslieferungen, **keine** CDN-Verweise, Inhalt unverändert). Je Datei die
   **SHA-256**-Prüfsumme berechnen und die Fassung festhalten.
2. `src/Mys.Web/wwwroot/app.css` — **neu**: nur Bootstrap-Klassen und -Bausteine (U1); Hell/Dunkel
   über das Bootstrap-Thema (U5); Grundschrift ≥ 16 px, Ziele ≥ 44 px, Fokus sichtbar (U9).
3. `src/Mys.Web/wwwroot/index.html` — **neu**: A2 (Startseite). Kopf: „Meine Nachbarschaft" · Ort ·
   Zustand (mys/RWI) · Knopf „Ort wechseln". Bereichsleiste mit den fünf Bereichen (README § 6.3),
   nur „Meine Nachbarschaft" aktiv; die übrigen ohne Ziel (noch nicht vorhanden). Filterzeile: Art
   (Mehrfachauswahl) und Zeitachse (heute / 7 Tage / Zeitraum / älter). Hinweisstreifen für den
   RWI-Ausfall (M01). Liste: je Beitrag Art, Zeit, Anzeigename, Textanfang und ein Verweis auf die
   feste Adresse `/beitrag.html?id=…` (A3 folgt später; der Verweis darf noch ins Leere zeigen).
   „Ältere laden" am Ende (Keyset). Fußbereich **ohne** Betreiberangaben und **ohne** fremde Verweise
   (E14 offen; A1/ZM8). Vier Zustände je Ansicht (leer/lädt/Fehler/gefüllt, U4).
4. `src/Mys.Web/wwwroot/app.js` — **neu**: Alpine-Komponenten für A2. Lädt `/api/mys/v1/meta`,
   bei gültiger Sitzung `/api/mys/v1/konto`, `/api/mys/v1/beitraege?ort_id=…` (optional `art`/`von`/`bis`),
   die Ortssuche `/api/mys/v1/orte?land=DE&name=…` bzw. `&plz=…` und „Orte in der Nähe"
   `/api/mys/v1/orte/{ort_id}/nachbarn`. Der angezeigte Ort kommt aus dem Browser bzw. aus dem Konto
   (E-MYS-57); ohne Ort der Zustand „Ort wählen". **Keine** Fachlogik im Browser (U2); Nutzertexte
   **nicht** als Auszeichnung einfügen (U3: `textContent`/Bindung, **kein** `innerHTML` mit Fremdtext);
   **kein** `http://`/`https://` außer dem eigenen Ursprung.
5. `src/Mys.Web/Oberflaeche.cs` — **neu**: kleine Verdrahtung `Verdrahte(WebApplication app)` mit
   `UseDefaultFiles()` und `UseStaticFiles()` (statische Dateien aus der Bibliothek).
6. `src/Mys.Api/Program.cs` — **eine Zeile**: `MysOberflaeche.Verdrahte(app);` vor `app.MapMysApi();`.
7. `src/Mys.Web/Mys.Web.csproj` — **nur falls nötig**: SDK auf `Microsoft.NET.Sdk.Razor` ändern,
   damit `wwwroot` als statische Webinhalte mitgeliefert und im Prüflauf ausgeliefert wird. Dies ist
   die **einzige** erlaubte Änderung an einer Projektdatei; keine anderen Pakete oder Versatzstücke.
8. `uistructure.md` — **Nachtrag** (U0, **als erstes**): in § 1 die Auslieferung als statische Dateien
   (E-MYS-58) festhalten; in § 4.2/§ 4.5 die Ortsregel für den Gast (E-MYS-57) ergänzen; in § 10
   **UI-02** von `[OFF]` auf `[ENT]` setzen und die **tatsächlich geprüfte** Fassung samt
   **Prüfsumme** eintragen; **UI-04** auf `[ENT]` (Filter in A2). Sonst nichts ändern.
9. `src/Mys.Core/KontoAblaeufe.cs` + `src/Mys.Data/KontoAblaeufe.cs` + `src/Mys.Web/KontoEndpunkte.cs`
   — **kleine Aufräumung (gebündelt)**: `KontoLesenErgebnis` und `KontoLesenAsync` in die
   Schnittstelle `IKontoAblaeufe` (Mys.Core) aufnehmen und im Endpunkt `EigenesKontoAsync` die
   Umwandlung `ablaeufe as KontoAblaeufe` **entfernen** (V2: das Web spricht die Kernschnittstelle,
   nicht die Datenhaltungsklasse). Verhalten und Antwortfelder von `GET /api/mys/v1/konto` bleiben
   gleich. Betroffene Testdateien (`KontoEndpunkteTests.cs`, `KontoLesenEndpunktTests.cs`) nur so
   weit anpassen, wie die Schnittstelle es verlangt.
10. `tests/Mys.Tests/OberflaecheTests.cs` — **neu**, echter HTTP-Lauf über `WebApplicationFactory<Program>`
    (Muster `KontoLesenEndpunktTests.cs`): `GET /` → `200` `text/html` mit „Meine Nachbarschaft";
    `GET /app.css`, `GET /app.js` und die beiden Bibliotheksdateien → `200`; die ausgelieferten
    HTML/CSS/JS-Dateien enthalten **kein** `http://`/`https://` und **keine** Betreiberangabe
    (P5/NFA-04, ZM8); `GET /api/mys/v1/meta` → `200` (Kopfquelle); `GET /gibtesnicht.html` → `404`.
    **Keine neue Tabelle** → **keine** Änderung an den Aufräum-Blöcken der übrigen Testdateien.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Auslieferung | `GET /` → `200` `text/html` mit „Meine Nachbarschaft", Kopf, Filterzeile, Liste | `GET /gibtesnicht.html` → `404`; keine Verzeichnisliste |
| Bibliothek örtlich | `/lib/bootstrap/…` und `/lib/alpinejs/…` → `200`; `uistructure.md` UI-02 trägt Fassung **und** Prüfsumme | keine ausgelieferte Datei enthält `http://`/`https://` (kein CDN, kein fremder Server) |
| Kein Zustand des Wirts | HTML/CSS/JS tragen keine Betreiberangabe, keine feste Adresse (ZM8), keinen Katalog-Ortsnamen | **kein** `innerHTML` mit Nutzertext; keine Fachlogik im Browser (U2, U3) |
| Gast und Ort | ohne Sitzung: Kopf ohne Anzeigename; Ort aus dem Browser oder Zustand „Ort wählen" (E-MYS-57) | mit Sitzung: Ort und Anzeigename aus `GET /api/mys/v1/konto` (E-MYS-56) |
| Abgrenzung | `GET /api/mys/v1/meta` → `200` `{ mys, rwi }` unverändert; `GET /api/mys/v1/konto` unverändert | kein SignalR, keine neue Tabelle, keine Änderung an Endpunkten/Antwortfeldern, kein RWI-Aufruf |

**Ausgeschlossen:** kein SignalR, keine Echtzeit, keine Installation/PWA, kein Schreiben, keine
Anmeldung (A1), keine Beitragsansicht (A3), keine neue Tabelle, keine Schema- oder Migrationsänderung,
keine Änderung an anderen Endpunktdateien als `KontoEndpunkte.cs`, keine Änderung an `README.md`,
`datastructure.md`, `abbildung-rwi.md` oder `docs/entscheidungen.md`, keine Git-Befehle, keine
fremden Server. Nur bei echt offener fachlicher Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 300 Prüffälle grün; die neuen kommen
hinzu. Ausgelassene Tests getrennt melden. Die Sichtprüfung im Browser (320–430 CSS-Pixel,
Bildschirmtastatur) folgt gesammelt in WP-06e; hier zählt die ausgelieferte Seite und ihre
Bindungen.
Bericht in `BERICHT.md` mit Kennung **MYS-06-07**, danach Stopp.
