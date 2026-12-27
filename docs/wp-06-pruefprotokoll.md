# Prüfprotokoll WP-06 (Oberfläche)

Stand 27.12.2026 · Dieses Protokoll führt Hermes (Federführung); Zoo Code ändert es nicht. Je Paket:
Kennung, geprüfte Dateien, Gegenproben, Messwerte. Der Auftrag selbst steht in `AUFTRAG.md`, die
Rückmeldung des Agenten in `BERICHT.md`; hier steht, was Hermes **selbst** nachgeprüft hat.

## MYS-06-08 · A3 Beitrag lesen (M07, M08 lesend, M16, M10) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-08; Bericht `FERTIG`,
  blockierende Frage „keine".
- **Änderungsumfang:** `find -newermt` über den Baum zeigte für diesen Lauf genau
  `uistructure.md`, `src/Mys.Web/wwwroot/app.js`, `beitrag.html`, `beitrag.js` und
  `tests/Mys.Tests/OberflaecheTests.cs` — genau die erlaubte Liste. `BeitragEndpunkte.cs`,
  `BeitragVerlaufAblaeufe.cs`, `datastructure.md`, `README.md`, `abbildung-rwi.md` und
  `docs/entscheidungen.md` blieben unberührt.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,8 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container
  `mys-mys-db-1`, Port 5435, Passwort vorher per `ALTER USER` gesetzt) — **305 gesamt, 305
  erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (3m 04s). Der Bericht nennt genau diese Zahlen;
  gegenüber dem vorigen Stand (304) kam **eine** Prüfung hinzu (`BeitragsseiteWirdAusgeliefertUndUnbekannterBeitragIst404`).
- **Gegenprobe Adresse:** `beitrag.js` liest die Kennung **nur** aus dem Abfrageparameter
  (`URLSearchParams`), kein Pfadsegment; der Verweis aus A2 (`index.html`) ist unverändert gültig.
- **Gegenprobe Lesen begrenzt:** `beitrag.js` ruft ausschließlich `GET` auf; kein POST/PATCH/DELETE,
  kein RWI-Aufruf; die schreibenden Aktionen sind `disabled`/`aria-disabled` mit dem Zusatz „folgt".
- **Gegenprobe M16/404:** fehlende oder ungültige `id` und die Antwort `404` ergeben den Satz
  „Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar." mit dem Code `nicht_gefunden` und
  den Rückweg zu A2 — kein leerer Bildschirm.
- **Gegenprobe Bindungen:** `GET /beitraege/{id}` liefert laut `BeitragVerlaufAblaeufe.cs` und
  `docs/01-mys-schnittstelle.md` § 2 genau `{ beitrag, antworten }` mit den in `beitrag.js`
  gebundenen Feldnamen (`art`, `text`, `anzeigename`, `veroeffentlicht_am`, `bearbeitet_am`,
  `ort_id`, `ort`, `elternbeitrag_id`).
- **Gegenprobe Wirt:** die ausgelieferten Dateien tragen kein `http://`/`https://`, keine
  Betreiberangabe und kein `innerHTML`; der Prüffall
  `AusgelieferteDateienTragenKeineAdresseUndKeineBetreiberangabe` deckt `/beitrag.html` und
  `/beitrag.js` mit ab.
- **Nachtrag gelesen:** `uistructure.md` § 4.2 Punkt 7 (Herkunft und „Zurück zu meinem Ort", M10),
  § 5.2 Punkt 7 und § 5.4 (sichtbar-abgeschaltet) sowie § 5.5 (Adresse und Dateiaufteilung,
  E-MYS-59) sind vorhanden; § 10 blieb bewusst unverändert.
- **Offen (kein Mangel):** Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur,
  Hell/Dunkel) bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06) offen.
