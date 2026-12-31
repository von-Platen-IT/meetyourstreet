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

## MYS-06-09 · A3 Antwort anlegen (M08 schreibend, M16; A3) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-09; Bericht `FERTIG`,
  blockierende Frage „keine".
- **Änderungsumfang:** die Sicherung `24d462f` (01:00) umfasst genau `uistructure.md`,
  `src/Mys.Web/wwwroot/beitrag.html`, `beitrag.js`, `tests/Mys.Tests/OberflaecheTests.cs` sowie
  `AUFTRAG.md`, `BERICHT.md`, `docs/entscheidungen.md` (E-MYS-60) und dieses Protokoll;
  `BeitragEndpunkte.cs`, `BeitragAblaeufe.cs`, `datastructure.md`, `README.md` und `abbildung-rwi.md`
  blieben unberührt.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,8 s), selbst ausgeführt.
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` gesetzt) — **306 gesamt, 306 erfolgreich, 0
  fehlgeschlagen, 0 übersprungen** (3m 07s). Der Bericht nennt genau diese Zahlen; gegenüber dem
  vorigen Stand (305) kam **eine** Prüfung hinzu
  (`AntwortformularWirdAusgeliefertUndAntwortOhneSitzungIst401`).
- **Gegenprobe genau ein Schreibweg:** `grep -n "method:"` über `beitrag.js` liefert **eine**
  Fundstelle (`POST`); kein `PATCH`/`DELETE`, kein RWI-Aufruf; `BeitragEndpunkte.cs` unverändert.
- **Gegenprobe Formular:** `beitrag.html` trägt Textfeld (`rows=4`, `minlength=10`, `maxlength=2000`),
  „Öffentlich für alle" und „Antwort senden"; das Formular steht **unter** dem Verlauf und nur im
  Zustand „gefüllt" (`x-show="zustand === 'gefuellt'"`); der Knopf „Antworten" in der Aktionsleiste
  ist bedienbar (`@click="zumAntwortfeld()"`), alle übrigen Aktionen bleiben `disabled` mit „folgt".
- **Gegenprobe Schlüssel:** `antwortSchluessel` entsteht erst beim Senden, wird bei Netzfehler **nicht**
  zurückgesetzt (derselbe Schlüssel geht erneut mit) und nach jedem anderen Ausgang verworfen; kein
  Zugriff auf `localStorage` in `beitrag.js`.
- **Gegenprobe Zustände:** `201` → „Deine Antwort steht jetzt im Verlauf.", Feld geleert, Verlauf über
  `verlaufLaden(true)` neu gelesen, ohne den Zustand auf „lädt" zurückzusetzen; `503` → „Deine Antwort
  ist gespeichert und erscheint, sobald der Finder wieder erreichbar ist.", Code `503` klein darunter,
  kein Neuladen; `401` → Konto verworfen, Formular dadurch sichtbar-abgeschaltet; übrige Codes über
  `Mys.fehlerAus` mit technischem Code.
- **Gegenprobe Wirt:** `grep -n "innerHTML\|http://\|https://"` über `beitrag.html` und `beitrag.js` —
  **kein Treffer**; Nutzertext ausschließlich über `x-text`/`x-model`.
- **Nachtrag gelesen:** `uistructure.md` § 5.2 Punkt 4 (Antwortformular) und Punkt 7 („Antworten" aus
  der abgeschalteten Liste entfernt), § 5.4 („bedienbar sind ‚Antworten' (2) und ‚Weiterempfehlen' (6)",
  Ziffernfolge auf 3–5, 7–9 angepasst), § 5.5 (Schlüsselbindung), § 5.7 (drei neue Zustände) und § 10
  UI-01 auf `[ENT]` mit Fundstelle `docs/01-mys-schnittstelle.md` § 2 sind vorhanden.
- **Offen (kein Mangel):** Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur,
  Hell/Dunkel) bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).

## MYS-06-10 · A4 Aushang schreiben (M06 schreibend, M16; A4) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-10; Bericht `FERTIG`,
  blockierende Frage „keine".
- **Änderungsumfang:** `find -newermt '-30 hours'` über den Baum zeigte für diesen Lauf genau
  `uistructure.md`, `src/Mys.Web/wwwroot/index.html`, `schreiben.html`, `schreiben.js` und
  `tests/Mys.Tests/OberflaecheTests.cs` — genau die erlaubte Liste. `BeitragEndpunkte.cs`,
  `BeitragAblaeufe.cs`, `datastructure.md`, `README.md`, `abbildung-rwi.md` und
  `docs/entscheidungen.md` blieben in diesem Lauf unberührt (die Einträge um 01:09 stammen von Hermes).
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,6 s), selbst ausgeführt.
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` gesetzt) — **307 gesamt, 307 erfolgreich, 0
  fehlgeschlagen, 0 übersprungen** (3m 09s). Der Bericht nennt genau diese Zahlen; gegenüber dem
  vorigen Stand (306) kam **eine** Prüfung hinzu
  (`SchreibseiteWirdAusgeliefertUndAushangOhneSitzungIst401`).
- **Gegenprobe Formular:** `schreiben.html` trägt `<select id="aushang-art">` mit genau den acht Arten
  aus E-MYS-61 und README § 11 (Nachricht, Frage, Gesuch, Biete, Verschenke, Termin, Warnung,
  Verloren/Gefunden), `<textarea rows="5" minlength="10" maxlength="2000">`, „Öffentlich für alle"
  und „Aushang veröffentlichen"; **kein** Ortsfeld und **kein** Thema-Feld.
- **Gegenprobe genau ein Schreibweg:** `schreiben.js` enthält drei `fetch`-Aufrufe (Kopfzustand,
  Konto, Senden) und davon genau **einen** mit `method: 'POST'` auf `Mys.API_BASIS + '/beitraege'`,
  der ausschließlich `text`, `art` und `idempotenz_schluessel` sendet; kein PATCH/DELETE, kein
  RWI-Aufruf, keine Änderung an `BeitragEndpunkte.cs`.
- **Gegenprobe Feldnamen:** der Endpunkt antwortet laut `BeitragEndpunkte.cs` Zeile 16–19 mit
  `beitrag_id`, `zustand`, `veroeffentlicht_am` — genau die Namen, die `schreiben.js` liest; die
  Anfrage trifft `BeitragAnlegenAnfrage` unverändert.
- **Gegenprobe Schlüssel:** `schluesselErzeugen()` nutzt `crypto.randomUUID()` mit Rückfall über
  `crypto.getRandomValues`; der Schlüssel wird **nur** im Netzfehler-Zweig (`catch`) nicht
  zurückgesetzt (derselbe Schlüssel geht erneut mit) und nach `200/201`, `503` und jedem anderen
  Ausgang verworfen; **kein** `localStorage`-Zugriff in `schreiben.js`.
- **Gegenprobe Zustände:** `201` **und** `zustand === 'veroeffentlicht'` → „Dein Aushang steht jetzt in
  der Nachbarschaft.", Feld geleert, Verweis „Aushang öffnen" auf `/beitrag.html?id=<beitrag_id>`; ein
  anderer Zustand sowie `503` → Ausfallsatz mit Code `503` klein darunter, kein Verweis; `401` → Konto
  verworfen, Formular dadurch sichtbar-abgeschaltet; `400`, `403`, `409` über `Mys.fehlerAus` mit
  technischem Code, Text bleibt stehen.
- **Gegenprobe Gast:** `darfSchreiben()` verlangt `zustand === 'aktiv'` **und**
  `ortszugehoerigkeit_status === 'bestaetigt'`; ohne das sind alle Felder und der Knopf `disabled` und
  es steht „Zum Schreiben brauchst du ein Konto mit bestätigtem Ort." — kein Aufruf.
- **Gegenprobe Wirt:** `grep -c "innerHTML\|http://\|https://"` über `schreiben.html` und
  `schreiben.js` — **0 Treffer**; beide Dateien stehen in `EigenePfade` und laufen damit durch
  `AusgelieferteDateienTragenKeineAdresseUndKeineBetreiberangabe` (auch „Orsbeck" und
  Betreiberangaben).
- **Nachtrag gelesen:** `uistructure.md` § 12.1–§ 12.8 sind am Ende angehängt (keine Umnummerierung von
  § 6–11); § 3 Zeile A4 trägt „Detail in § 12"; § 4.2 Punkt 6 und § 4.4 Zeile 6 führen den bedienbaren
  Knopf „Schreiben" nach `/schreiben.html`; `index.html` trägt den Verweis, der Leerzustand
  „Schreib den ersten Aushang." bleibt Text.
- **Offen (kleine Korrektur, gebündelt in MYS-06-11):** § 12.7 nennt einen Platzhalter „Aushang wird
  gesendet …" und einen Knopf „Erneut versuchen", die die Seite noch nicht zeigt.
- **Offen (kein Mangel):** Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur,
  Hell/Dunkel) bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).

## MYS-06-11 · A1 Ankommen bauen (M02–M04; A1) und zwei kleine Korrekturen an A4 — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-11; Bericht `FERTIG`,
  blockierende Frage „keine".
- **Änderungsumfang:** die Sicherung `d20fb22` (01:30) umfasst genau `BERICHT.md`, `uistructure.md`,
  `src/Mys.Web/wwwroot/anmelden.html` (neu), `anmelden.js` (neu), `index.html`, `schreiben.html` und
  `tests/Mys.Tests/OberflaecheTests.cs` — genau die erlaubte Liste; `KontoEndpunkte.cs`, `Sitzung.cs`,
  `datastructure.md`, `README.md`, `abbildung-rwi.md`, `docs/entscheidungen.md` und
  `docs/wp-06-pruefprotokoll.md` blieben unberührt.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,6 s), selbst ausgeführt.
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` gesetzt) — **308 gesamt, 308 erfolgreich, 0
  fehlgeschlagen, 0 übersprungen** (3m 14s). Der Bericht nennt genau diese Zahlen; gegenüber dem
  vorigen Stand (307) kam **eine** Prüfung hinzu (`AnmeldeseiteWirdAusgeliefertUndKontoWegeOhneSitzung`).
- **Gegenprobe Feldnamen:** `KontoEndpunkte.cs` Zeile 13–21 liefert `email`, `passwort`, `anzeigename`,
  `ortId`, `geraeteKennung`, `token`, `neuesPasswort` — genau die JSON-Namen, die `anmelden.js` sendet;
  kein Feld umbenannt, keine Anfrage an einen anderen Endpunkt.
- **Gegenprobe Endpunkte:** `anmelden.js` ruft ausschließlich `/konto/registrierung`,
  `/konto/bestaetigung`, `/konto/anmeldung`, `/konto/passwort-reset`,
  `/konto/passwort-reset/bestaetigen`, `/konto/abmeldung`, `GET /konto` und `GET /orte` an; kein PATCH,
  kein DELETE, kein RWI-Aufruf.
- **Gegenprobe Statuscodes:** `201`/`400`/`409` (Registrierung), `204`/`400` (Bestätigung),
  `200`/`401` (Anmeldung), `202` (Reset-Anforderung), `204`/`400` (Reset-Abschluss), `204` (Abmelden,
  `SitzungFilter` → `401`) — in `anmelden.js` genau so behandelt, deckungsgleich mit
  `KontoEndpunkte.cs`.
- **Gegenprobe Rückweg:** `weiterPfad()` nimmt nur Pfade mit führendem `/` ohne zweiten Schrägstrich
  und ohne Rückwärtsschrägstrich an, Vorgabe `/`; nach `200` wird der Kopf über `GET /konto` gelesen,
  nicht aus der Anmeldeantwort (E-MYS-56, E-MYS-62).
- **Gegenprobe „Angemeldet bleiben":** `geraeteKennung` geht nur bei gesetztem Schalter mit; die
  Sitzungsdauer setzt der Dienst; kein Ablaufdatum im Browser; Passwort und Token nie im lokalen
  Speicher (nur `mys.geraet`).
- **Gegenprobe Wirt:** `grep` über `anmelden.html` und `anmelden.js` — **kein** `http://`/`https://`,
  **kein** `innerHTML`, **kein** Katalog-Ortsname und **keine** Betreiberangabe; beide Dateien stehen in
  `EigenePfade` und laufen durch `AusgelieferteDateienTragenKeineAdresseUndKeineBetreiberangabe`.
- **Gegenprobe A4-Korrektur:** `schreiben.html` zeigt bei `laeuft` „Aushang wird gesendet …" und im
  Fehlerzweig einen Knopf „Erneut versuchen"; Erfolgs- und `503`-Fall unverändert.
- **Nachtrag gelesen:** `uistructure.md` § 3 Zeile A1 trägt „(Detail in § 6)"; § 6.2 Punkt 8, § 6.3,
  § 6.4 Punkt 4 und § 6.5 tragen die E-MYS-62-Zusätze; § 6.7 blieb unverändert.
- **Offen (kleine Korrektur, gebündelt in MYS-06-12):** § 6.4 Punkt 7 (Zeile „Abmelden") trägt den
  Hinweis „steht in A1, solange A6 fehlt (E-MYS-62)" noch nicht; nur § 6.2 Punkt 8 trägt ihn. Mit dem
  Bau von A6 (MYS-06-12) wird die Notiz ohnehin neu gefasst.
- **Offen (kein Mangel):** Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel)
  bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).

## MYS-06-12 · A6 „Mein Konto" bauen (M02–M04; A6) und die gebündelte Korrektur aus MYS-06-11 — geprüft am 27.12.2026, übernommen mit einem Mangel (Nachbesserung in MYS-06-13)

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-12; Bericht `FERTIG`,
  blockierende Frage „keine".
- **Änderungsumfang:** die erlaubte Liste ist eingehalten — `uistructure.md`, `src/Mys.Web/wwwroot/konto.html`
  (neu), `konto.js` (neu), `anmelden.html`, `index.html`, `tests/Mys.Tests/OberflaecheTests.cs`.
  `KontoEndpunkte.cs`, `datastructure.md`, `README.md`, `abbildung-rwi.md` und `docs/entscheidungen.md`
  blieben unberührt (keine neue Tabelle, keine Schemaänderung).
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,7 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` gesetzt) — **309 gesamt, 309 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (3m 09s). Der Bericht nennt genau diese Zahlen; gegenüber dem vorigen Stand (308) kam
  **eine** Prüfung hinzu (`KontoseiteWirdAusgeliefertUndKontoWegeOhneSitzung`).
- **Gegenprobe Seite:** `GET /konto.html` → `200` `text/html`; der Prüffall fordert „Mein Konto",
  „Anzeigename", „Ort wechseln", „Sitzungen", „Konto endgültig löschen" und „Abmelden" an — alle vorhanden.
  Unbekannte Datei weiterhin `404`. Kein zweiter Kontoweg aus A1 heraus.
- **Gegenprobe Verweise:** `anmelden.html` Zeile 39 und `index.html` Zeile 23 tragen einen bedienbaren
  Verweis „Mein Konto" auf `/konto.html`; der Verweis in A2 ist mit `x-show="konto"` nur mit Sitzung
  sichtbar, „Anmelden" nur ohne Sitzung.
- **Gegenprobe Feldnamen:** `EigenesKontoAntwort` liefert `konto_id`, `anzeigename`, `ort_id`, `ort`,
  `ortszugehoerigkeit_status`, `zustand`; `konto.js` liest genau `ort_id`, `ort`, `anzeigename`,
  `ortszugehoerigkeit_status`. Die Anfragen senden `anzeigename`, `neueOrtId` + `weg`, `bestaetigungId` +
  `ortId` — deckungsgleich mit `AnzeigenameAnfrage`, `WohnortAnfrage`, `OrtsbestaetigungAnfrage`.
  `SitzungAntwort` wird mangels abweichender Nennungsregel als camelCase ausgeliefert; `konto.js` liest
  `sitzungId`, `geraetKennung`, `zuletztGesehenAm`, `gueltigBis`, `widerrufenAm` entsprechend.
- **Gegenprobe Endpunkte:** `konto.js` spricht ausschließlich `GET /konto`, `GET /konto/sitzungen`,
  `POST /konto/anzeigename`, `POST /konto/wohnort`, `POST /konto/ortsbestaetigung`,
  `POST /konto/abmeldung`, `POST /konto/abmeldung/alle`, `DELETE /konto/konto` und `GET /orte` an — kein
  weiterer Endpunkt, kein RWI-Aufruf. `GET /konto/sitzungen` und `DELETE /konto/konto` ohne Sitzung → `401`.
- **Gegenprobe Kontolöschung:** der Knopf ist mit `:disabled="laeuft || loeschWort !== 'LÖSCHEN'"`
  gesperrt, das Feld ist nicht vorausgewählt; die Warnung steht sichtbar darüber. Kein versehentliches
  Löschen möglich.
- **Gegenprobe Zustände:** Platzhalter „Kontodaten werden geladen …" bei `zustand === 'laedt'`, gesperrte
  Knöpfe über `laeuft`, Fehlerzweig mit Satz, technischem Code klein darunter und „Erneut versuchen"; bei
  `401` führt der Weg zu A1. § 7.7 blieb unverändert.
- **Gegenprobe Wirt:** `konto.html`/`konto.js` stehen in `EigenePfade` und laufen durch
  `AusgelieferteDateienTragenKeineAdresseUndKeineBetreiberangabe` — kein `http://`/`https://`, kein
  `innerHTML`, kein Katalog-Ortsname („Orsbeck"), keine Betreiberangabe.
- **Nachtrag gelesen:** `uistructure.md` § 3 Zeile A6 trägt „(Detail in § 7)"; § 6.2 Punkt 8 und § 6.4
  Punkt 7 tragen „„Abmelden" steht in A1 und in A6 „Mein Konto" (E-MYS-62, E-MYS-63)"; § 7.5 nennt die
  ausgelieferten Feldnamen und `DELETE /api/mys/v1/konto/konto`; § 10 führt UI-08 und UI-09 auf `[ENT]`
  (E-MYS-63), UI-03, UI-05 und UI-06 bleiben `[VOR]`.
- **Mangel (Nachbesserung MYS-06-13):** Der Knopf „Abmelden" je Sitzungszeile ruft
  `POST /api/mys/v1/konto/abmeldung` an (`konto.js`, `sitzungAbmelden`), obwohl die Zeile eine **andere**
  Sitzung meint. Dieser Weg widerruft die eigene Sitzung und löscht das Cookie; der anschließende
  `GET /konto/sitzungen` liefert `401` und leitet zu A1. Ein Klick auf ein fremdes Gerät meldet damit den
  Bediener selbst ab, das fremde Gerät bleibt angemeldet — das widerspricht § 7.4 Zeile 6 („Diese Sitzung
  wird beendet") und README § 7.2 / `datastructure.md` („gezieltes Abmelden eines Geräts"). Entscheidung
  und Korrekturweg: E-MYS-64, Auftrag MYS-06-13.
- **Offen (kein Mangel):** Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel)
  bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).

## MYS-06-13 · Gezieltes Abmelden eines Geräts in A6 (Korrektur aus MYS-06-12) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-13; Bericht `FERTIG`,
  blockierende Frage „keine".
- **Änderungsumfang:** `find -newermt '-4 hours'` über den Baum zeigt für diesen Lauf genau
  `uistructure.md` (01:53), `src/Mys.Web/KontoEndpunkte.cs` (01:53), `src/Mys.Web/wwwroot/konto.js`
  (01:53) und `tests/Mys.Tests/OberflaecheTests.cs` (01:57) — genau die erlaubte Liste; die Einträge
  um 01:52 (`AUFTRAG.md`, `docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`) stammen von Hermes.
  `datastructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md` und
  `docs/wp-06-pruefprotokoll.md` blieben in diesem Lauf unberührt.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,3 s), selbst ausgeführt.
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` selbst gesetzt) — **310 gesamt, 310 erfolgreich,
  0 fehlgeschlagen, 0 übersprungen** (3m 12s). Der Bericht nennt genau diese Zahlen; gegenüber dem
  vorigen Stand (309) kam **eine** Prüfung hinzu
  (`SitzungAbmeldenOhneSitzungIst401UndKontoJsNutzenNeuenWeg`).
- **Gegenprobe Endpunkt:** `KontoEndpunkte.cs` Zeile 83–84 hängt
  `gruppe.MapDelete("/sitzungen/{sitzungId:guid}", SitzungAbmeldenAsync)` mit `SitzungFilter` in die
  Gruppe `/api/mys/v1/konto`; ohne Sitzung → `401`. `SitzungAbmeldenAsync` lädt
  `ListeJeKontoAsync(kontext.Konto.KontoId)`; ist die Kennung nicht darunter → `404`
  `sitzung_nicht_gefunden` mit dem Text „Die Sitzung besteht nicht oder gehoert nicht zu diesem Konto."
  — eine fremde, geratene Kennung widerruft damit **nichts** und verrät nichts über fremde Konten (V4).
- **Gegenprobe Widerruf:** `KontoAblaeufe.AbmeldenAsync(sitzungId)` ruft
  `SitzungRepository.WiderrufenAsync(sitzungId, „abgemeldet")`, das genau eine Zeile setzt
  (`WHERE sitzung_id = @SitzungId AND widerrufen_am IS NULL`); andere Sitzungen desselben Kontos
  bleiben unberührt. Ein zweites Abmelden derselben Sitzung trifft keine offene Zeile mehr →
  `AbmeldenAsync` liefert `false` → `404` mit „Die Sitzung ist bereits beendet oder besteht nicht
  mehr." (kein `500`). War es die eigene Sitzung, wird zusätzlich `SitzungCookie.Loesche` gerufen;
  sonst bleibt das Cookie des Bedieners gültig.
- **Gegenprobe Browser:** `konto.js` `sitzungAbmelden(s)` sendet
  `DELETE Mys.API_BASIS + '/konto/sitzungen/' + encodeURIComponent(s.sitzungId)`; `204` → Liste neu
  laden und „Die Sitzung ist beendet."; `401` → Weiterleitung nach A1; `404` → Satz mit technischem
  Code `404`; Netzfehler → Satz mit Code `netz`. `abmelden()` bleibt auf `POST /konto/abmeldung`,
  `alleSitzungenAbmelden()` auf `POST /konto/abmeldung/alle`. Kein `http://`/`https://`, kein
  `innerHTML` (die Sammelprüfung `AusgelieferteDateienTragenKeineAdresseUndKeineBetreiberangabe`
  läuft über `konto.js` und bleibt grün).
- **Gegenprobe Unterlagen:** `uistructure.md` § 7.5 trägt die neue Zeile „**Sitzung abmelden (je
  Gerät):** `DELETE /api/mys/v1/konto/sitzungen/{sitzungId}` … (`[ENT]`, E-MYS-64)"; § 7.2, § 7.4
  (Zeile 6 unverändert „Diese Sitzung wird beendet"), § 7.7 und § 10 (UI-09 unverändert `[ENT]`) sind
  unberührt; `KontoEndpunkte.cs` hat keinen Weg verloren (`/abmeldung`, `/abmeldung/alle`,
  `/sitzungen`, `/konto` unverändert vorhanden).
- **Mangel (Nachbesserung, gebündelt in MYS-06-14):** Die Abnahmetabelle des Auftrags verlangt zu
  jedem Fall **Beispiel und Gegenbeispiel mit echter Sitzung** (eigene Sitzung → `204` mit
  Cookie-Löschung und folgendem `GET /konto` → `401`; Sitzung eines zweiten Geräts desselben Kontos →
  `204`, eigene Sitzung bleibt gültig; Sitzung eines fremden Kontos → `404` und unverändert; dieselbe
  Sitzung zweimal → `404`). Der Bericht nennt diese vier Fälle selbst als „noch nicht geprüft";
  umgesetzt sind nur der `401`-Fall ohne Sitzung und der Inhalt von `konto.js`. Geprüft ist der Weg
  damit nur lesend, nicht im Ablauf. Muster für die fehlenden Fälle steht bereit in
  `tests/Mys.Tests/KontoEndpunkteTests.cs` (`RegistriereUeberEndpunktAsync`, `MeldeAnAsync`,
  `MitCookie`, `AbmeldenEinerSitzungLaesstAndereGueltig`).
- **Offen (kein Mangel):** Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel)
  bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).

## MYS-06-14 · A8 „Gespräche“ bauen (M23, M27; A8) und die gebündelte Nachbesserung aus MYS-06-13 — geprüft am 27.12.2026, übernommen mit zwei kleinen Mängeln (gebündelt in MYS-06-15)

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-14; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find . -newermt '-6 hours' -type f` (ohne `bin/`, `obj/`, `.git/`) zeigt für
  diesen Lauf genau `uistructure.md` (02:13), `docs/01-mys-schnittstelle.md` (02:13),
  `src/Mys.Web/KontaktEndpunkte.cs` (02:14), `src/Mys.Web/wwwroot/beitrag.html` (02:14), `beitrag.js`
  (02:14), `gespraeche.html` (02:14), `gespraeche.js` (02:14), `index.html` (02:14),
  `tests/Mys.Tests/OberflaecheTests.cs` (02:14), `KontaktEndpunktTests.cs` (02:15),
  `KontoEndpunkteTests.cs` (02:21) — genau die erlaubte Liste; die Einträge um 02:12 (`AUFTRAG.md`,
  `docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`) und 02:25 (`BERICHT.md`) stammen von
  Hermes bzw. aus der Rückmeldung. `datastructure.md`, `README.md`, `abbildung-rwi.md` blieben
  unberührt; keine neue Tabelle, kein Migrationsschritt. `beitrag.js` war in der Dateiliste des
  Auftrags nicht genannt, seine Änderung ist aber die Voraussetzung für Punkt 5 („Der Knopf sendet
  `POST /api/mys/v1/kontaktanfragen` …“) — Lücke des Auftrags, kein Mangel der Umsetzung.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,6 s), selbst ausgeführt.
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` selbst gesetzt) — **313 gesamt, 313 erfolgreich,
  0 fehlgeschlagen, 0 übersprungen** (3m 13s). Der Bericht nennt genau diese Zahlen; gegenüber dem
  vorigen Stand (310) kamen **drei** Prüfungen hinzu
  (`GespraechsseiteWirdAusgeliefertUndKontaktWegeOhneSitzung`,
  `KontaktanfrageNurMitBezugUndAnzeigeDesGegenuebers`, `SitzungAbmeldenJeGeraetUeberEndpunkt`).
- **Gegenprobe Unterlagen (U0):** `uistructure.md` trägt § 13 „A8 Gespräche — Detail“ mit § 13.1–13.8
  (Zweck/Zugriff, Skizze 320–430 px, Rechner, Reihenfolge mit sieben Aktionen, Datenbindungen,
  Rechte/Sichtbarkeit, Zustände, Tastatur); § 3 Zeile A8 nennt „(Detail in § 13)“; § 5.4 Zeilen 3 und 5
  nennen `POST /api/mys/v1/kontaktanfragen` mit `bezugBeitragId`, ohne `anKontoId` und ohne Text, der
  Absatz darunter trennt bedienbar (2, 3 „nur bei Art Gesuch“, 5, 6) von sichtbar-abgeschaltet mit
  „folgt“ (3 „Ich mache mit“, 4, 7, 8, 9); § 2.1 nennt für „Gespräche“ den Weg `/gespraeche.html`.
  `docs/01-mys-schnittstelle.md` § 2 nennt in der Zeile „Kontakt anfragen“ den abgeleiteten Empfänger
  („eigener Beitrag → `400`“) und in den Zeilen „Eigene Kontaktanfragen“/„Eigene Gespräche“
  `gegenueberAnzeigename`. Kein Endpunkt und kein Antwortfeld wurde umbenannt; alle elf Wege der
  Kontaktgruppe sind unverändert vorhanden.
- **Gegenprobe Empfänger aus dem Bezug:** `KontaktEndpunkte.AnfragenAsync` ermittelt den Empfänger nur,
  wenn `anKontoId` fehlt und `bezugBeitragId` gesetzt ist: `BeitragRepository.LesenAsync` →
  `VerfasserKontoId`; fehlender Beitrag oder Verfasser → `404` `konto_nicht_gefunden`, eigener Beitrag
  → `400` `eingabe` („Zu einem eigenen Aushang ist keine Kontaktanfrage noetig.“); alle übrigen Fälle
  (`201`, `403` bei Sperre, `403` `nicht_bestaetigt`, `404`) unverändert. An
  `KontaktAblaeufe.StellenAsync` geht als `hinweis` **`null`**, und `hinweis` kommt im gesamten
  `wwwroot` nicht vor — kein freier Text vor der Annahme (M23).
- **Gegenprobe Anzeige des Gegenübers:** `KontaktanfrageEintragAntwort` und `GespraechAntwort` tragen
  zusätzlich `GegenueberAnzeigename` (JSON `gegenueberAnzeigename`, `string?`); gefüllt in
  `EigeneAnfragenAsync` (jeweils andere Seite von `von_konto_id`/`an_konto_id`) und in
  `EigeneGespraecheAsync` (`kontaktanfrage_id` → `KontaktanfrageRepository.LesenAsync` → andere Seite →
  `KontoRepository.LadenAsync` → `Anzeigename`), `null` wenn nicht ermittelbar; keine Konto-Kennung der
  anderen Seite wird zusätzlich ausgeliefert.
- **Gegenprobe Oberfläche A8:** `gespraeche.html` trägt Kopf mit Ort, Zustand und Rückweg, die Bereiche
  „Anfragen“ (eingehend mit „Annehmen“/„Ablehnen“, ausgehend mit „Zurückziehen“, kein Textfeld) und
  „Gespräche“, den Verlauf mit Platzhalter „Diese Nachricht wurde gelöscht.“ ohne Text und der
  Kennzeichnung „bearbeitet“, ein Eingabefeld `minlength="10" maxlength="2000"`, den sichtbaren
  Empfängerkreis „Nur für dich und <Anzeigename>“ und „Gespräch beenden“. `gespraeche.js` sendet
  `POST /gespraeche/{id}/nachrichten` mit `text` und `idempotenz_schluessel`, behält den Schlüssel
  **nur** im Netzfehler-Zweig (sonst `nachrichtSchluessel = null`), erzeugt ihn mit
  `crypto.randomUUID()` und Rückfall über `crypto.getRandomValues` und legt ihn **nicht** in
  `localStorage`; `401` → `/anmelden.html`; `403` beim Laden setzt den Hinweis „Zum Schreiben brauchst
  du ein Konto mit bestätigtem Ort.“ Kein `innerHTML`, kein `x-html`, kein `http://`/`https://`, keine
  Lesebestätigung, kein „zuletzt online“; die Helfer kommen aus `app.js` (`Mys.API_BASIS`,
  `Mys.fehlerAus`, `Mys.zeitText`, `Mys.leseOrt`).
- **Gegenprobe A3:** `beitrag.html` zeigt von den beiden Aktionen genau **eine**: „Ich helfe“ nur bei
  `art === 'Gesuch'`, „Privater Kontakt“ sonst (`x-show`); „Ich mache mit“, „Beitritt“, „Danke“,
  „Melden“, „Blockieren“, „Bearbeiten“, „Löschen“ bleiben `disabled`/`aria-disabled` mit „folgt“.
  `beitrag.js` sendet `POST /kontaktanfragen` mit **nur** `{ bezugBeitragId: this.beitragId }`; `201` →
  „Deine Anfrage ist unterwegs.“ mit Verweis `/gespraeche.html`; der Hinweis „Zum Kontakt brauchst du
  ein Konto mit bestätigtem Ort.“ steht bei fehlender Bestätigung.
- **Gegenprobe Einstieg:** `index.html` trägt in der Bereichsleiste den Verweis „Gespräche“ auf
  `/gespraeche.html`, nur mit Sitzung sichtbar (`x-show="konto"`).
- **Gegenprobe Prüffälle:** `OberflaecheTests.GespraechsseiteWirdAusgeliefertUndKontaktWegeOhneSitzung`
  prüft `200`/`text/html`, „Anfragen“ und „Gespräche“, die Skriptinhalte `/kontaktanfragen` und
  `/gespraeche/`, den Startseitenverweis, den bedienbaren Knopf „Ich helfe“ und `401` für alle vier
  Wege ohne Sitzung. `KontaktEndpunktTests.KontaktanfrageNurMitBezugUndAnzeigeDesGegenuebers` prüft
  `201` mit abgeleitetem Empfänger, `gegenueberAnzeigename` auf beiden Seiten (Anna/Bernd), den eigenen
  Aushang → `400` ohne zweite Zeile (`count(*)` vorher/nachher), den unbekannten Bezug → `404` und
  `gegenueberAnzeigename` in `GET /gespraeche` nach dem Annehmen. Der `409`-Fall („gleicher Schlüssel,
  abweichender Inhalt“) ist auf Ablaufebene in
  `PrivatTests.SendenVergibtFortlaufendeSequenzUndIdempotenzOhneDuplikat` belegt; die Endpunktabbildung
  ist eine Zeile im `switch`.
- **Gegenprobe Sitzungen (Nachbesserung aus MYS-06-13):** `SitzungAbmeldenJeGeraetUeberEndpunkt` prüft
  (a) eigene Sitzung → `204`, danach `GET /konto` mit demselben Cookie `401`, Zeile widerrufen mit
  Grund `abgemeldet`; (b) dieselbe Kennung ein zweites Mal → `404` (kein `500`); (c) zweites Gerät →
  `204`, zweites Gerät `401`, ein drittes Gerät bleibt `200`; (d) Sitzung eines fremden Kontos → `404`,
  die fremde Sitzung bleibt offen (`widerrufen_am IS NULL`). Der Endpunkt selbst
  (`KontoEndpunkte.SitzungAbmeldenAsync`) prüft die Kennung gegen `ListeJeKontoAsync` (fremde Kennung →
  `404` `sitzung_nicht_gefunden`) und löscht das Cookie nur bei der eigenen Sitzung — der Weg ist
  richtig gebaut, nur nicht vollständig belegt (Mangel 2).
- **Mangel 1 (klein, gebündelt in MYS-06-15):** Die Abnahmetabelle verlangt, dass **§ 13 und der
  Nachtrag in § 5.4 `[ENT]` tragen**. Beide Stellen verweisen nur mit „(… E-MYS-65)“ auf die
  Entscheidung; das Zeichen `[ENT]` fehlt dort (`grep -n "\[ENT\]" uistructure.md` findet acht Treffer,
  keinen in § 5.4 oder § 13).
- **Mangel 2 (klein, gebündelt in MYS-06-15):** Der Prüffall (c) widerruft die Sitzung des zweiten
  Geräts mit dem Cookie **dieses** Geräts und belegt damit erneut nur das Abmelden der eigenen Sitzung.
  Der Kern des in MYS-06-13 gebauten Wegs („widerruft die genannte Sitzung, auch wenn sie nicht die
  eigene ist“, § 7.5 / E-MYS-64) bleibt ohne Prüffall mit **abweichender** aufrufender Sitzung.
- **Beobachtung (kein Mangel):** README § 7.1 lässt Gäste Termine lesen; die Kalenderliste
  (`GET /api/mys/v1/termine`) verlangt nach E-MYS-45 eine gültige Sitzung. Der öffentliche Weg für
  Gäste bleibt die Pinnwand (Aushänge der Art „Termin“) — für A11 in E-MYS-66 festgehalten.
- **Offen (kein Mangel):** Geräteproben (Browser 320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel,
  Tastatur und Screenreader) bleiben für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).

## MYS-06-15 · A11 „Veranstaltungen“ lesen (M17, M35; A11) und die gebündelte Nachbesserung aus MYS-06-14 — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-15; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find . -newermt '-6 hours' -type f` (ohne `bin/`, `obj/`, `.git/`,
  `TestResults/`) zeigt für diesen Lauf genau `uistructure.md` (02:34), `src/Mys.Web/wwwroot/index.html`
  (02:35), `termine.html` (02:35), `termine.js` (02:35), `tests/Mys.Tests/KontoEndpunkteTests.cs`
  (02:35) und `OberflaecheTests.cs` (02:35) — genau die erlaubte Liste. Die Einträge um 02:33
  (`AUFTRAG.md`, `docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`) stammen von Hermes, der
  Eintrag 02:39 (`BERICHT.md`) aus der Rückmeldung. `README.md` (01:09, vor dem Lauf),
  `datastructure.md` (26.12.), `abbildung-rwi.md` (24.12.), `src/Mys.Web/TerminEndpunkte.cs` (26.12.)
  und `BeitragEndpunkte.cs` (26.12.) blieben unberührt; keine neue Tabelle, kein Migrationsschritt.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,8 s), selbst ausgeführt.
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` selbst gesetzt) — **314 gesamt, 314 erfolgreich,
  0 fehlgeschlagen, 0 übersprungen** (3m 16s). Der Bericht nennt genau diese Zahlen; gegenüber dem
  vorigen Stand (313) kam **eine** Prüfung hinzu
  (`TerminseiteWirdAusgeliefertUndKalenderOhneSitzung`).
- **Gegenprobe Unterlagen (U0):** `uistructure.md` trägt § 14 „A11 Kalender — Detail“ mit § 14.1–14.8
  (Zweck/Zugriff, Skizze 320–430 px, Rechner zweispaltig ohne Monatsraster, Reihenfolge mit den
  Aktionen Zeitwahl/Warnungen öffnen/Termin öffnen/„Erneut versuchen“, Datenbindungen, Rechte,
  Zustände, Tastatur); § 3 Zeile A11 nennt „(Detail in § 14)“; § 2.1 nennt für „Veranstaltungen“ den
  Weg `/termine.html`; Kopf trägt **Fassung 0.11**, **Stand 27.12.2026**, Geltungsbereich
  **A1, A2, A3, A4, A6, A8 und A11 im Detail**. § 14.5 bindet
  `GET /api/mys/v1/termine?ort_id=&von=&bis=&zeitzone=` (Antwort `{ termine: [ … ] }` mit den in der
  Ansicht gebundenen Feldern) und die Warnungen über `GET /api/mys/v1/beitraege?ort_id=&art=Warnung&von=&bis=`
  (E-MYS-51, E-MYS-52). Kein Endpunkt und kein Antwortfeld wurde umbenannt; `TerminEndpunkte.cs` und
  `BeitragEndpunkte.cs` unverändert.
- **Gegenprobe Nachbesserung 1 (`[ENT]`):** `§ 13.1` („… (M23, M27; E-MYS-65 `[ENT]`).“) und `§ 5.4`
  (Zeilen 3 und 5: „… (M23, E-MYS-65 `[ENT]`)“) sowie der Absatz darunter („… ohne Ziel und ohne
  Aufruf `[ENT]`.“) tragen jetzt das Zeichen; die Zeileninhalte blieben sonst unverändert.
- **Gegenprobe Nachbesserung 2 (Sitzung):** `KontoEndpunkteTests.SitzungAbmeldenJeGeraetUeberEndpunkt`
  prüft Fall (c) jetzt mit **drittem** Gerät: `DELETE /konto/sitzungen/{sitzung2}` **mit `cookie3`** →
  `204`; danach zweites Gerät `GET /konto` mit `cookie2` → `401`, drittes Gerät mit `cookie3` → `200`.
  Die Fälle (a) eigene Sitzung → `204` + `401` + Widerrufsgrund `abgemeldet`, (b) dieselbe Kennung ein
  zweites Mal → `404` und (d) fremdes Konto → `404`, fremde Sitzung bleibt offen, sind unverändert.
- **Gegenprobe Oberfläche A11:** `termine.html` trägt Kopf mit Ort, Zustand (mys/RWI), Rückweg `/`
  und Hell/Dunkel, die Zeitwahl „Heute“ (Vorauswahl) / „Wochenende“ / „Zeitraum“ mit zwei
  `type="date"`-Feldern, den Bereich „Heute im Ort“ (nur bei „Heute“) aus Terminen **und** heute
  veröffentlichten Warnungen mit Verweis `/beitrag.html?id=…`, die Terminliste mit Beginn/Ende in
  Ortszeit, Ort/Veranstalter, Kennzeichen „kostenlos“, Filter „Nur kostenlose Termine“ und
  Kennzeichnung abgesagter Termine mit `absage_grund`; leer/lädt/Fehler/gefüllt sind vorhanden, der
  Fehlersatz nennt den technischen Code klein darunter (M16). `termine.js` sendet
  `GET /termine?ort_id=&von=&bis=&zeitzone=Europe/Berlin`; „Wochenende“ rechnet den kommenden Samstag
  und Sonntag (heute Sa/So → der laufende Samstag und Sonntag), „Zeitraum“ sendet `von` und `bis`
  gemeinsam; `401` → `/anmelden.html`, `400` → „Der gewählte Zeitraum ist nicht gültig.“ Kein
  `innerHTML`, kein `x-html`, kein `http://`/`https://`, kein Passwort und kein Token im lokalen
  Speicher; die Helfer kommen aus `app.js` (`Mys.API_BASIS`, `Mys.leseOrt`, `Mys.zeitText`,
  `Mys.fehlerAus`).
- **Gegenprobe Einstieg:** `index.html` trägt in der Bereichsleiste
  `<a class="nav-link" href="/termine.html">Veranstaltungen</a>`; die übrigen abgeschalteten Einträge
  („Nachbarschaftshilfe“, „Gemeinsam aktiv“) bleiben `disabled`/`aria-disabled`.
- **Offen (kein Mangel):** die Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur,
  Hell/Dunkel, Tastatur und Screenreader) bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
- **Kleinigkeit für den Folgeauftrag (gebündelt in MYS-06-16):** `uistructure.md` § 11 zählt in der
  Abnahme nur „A1, A2, A3 und A6“ als beschrieben auf; A4, A8 und A11 sind es inzwischen auch, A9
  kommt hinzu.

## MYS-06-16 · A9 „Moderation“ bauen (M25–M27; A9), „Melden“ auf A3 und die gebündelte Kleinigkeit aus § 11 — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-16; Bericht `FERTIG`,
  blockierende Frage „Keine“.
- **Änderungsumfang:** `find . -newermt '-30 minutes'` über den Baum zeigte für diesen Lauf genau
  `uistructure.md`, `src/Mys.Web/wwwroot/moderation.html` (neu), `moderation.js` (neu), `beitrag.html`,
  `beitrag.js` und `tests/Mys.Tests/OberflaecheTests.cs` — genau die erlaubte Liste. `docs/entscheidungen.md`,
  `docs/wp-06-pruefprotokoll.md` und `AUFTRAG.md` (02:48) sind Hermes-eigene Dateien; `MeldeEndpunkte.cs`,
  `KontoEndpunkte.cs`, `BeitragEndpunkte.cs`, `datastructure.md`, `README.md` und `abbildung-rwi.md`
  blieben unberührt.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,3 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` gesetzt) — **315 gesamt, 315 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (3m 19s). Der Bericht nennt genau diese Zahlen; gegenüber dem vorigen Stand (314) kam
  **eine** Prüfung hinzu (`ModerationsseiteWirdAusgeliefertUndMeldeeingangNurFuerModerator`).
- **Gegenprobe Unterlagen (U0):** `uistructure.md` trägt § 15 „A9 Moderation — Detail“ mit § 15.1–15.8
  (Zweck/Zugriff, Skizze 320–430 px, Rechner einspaltig ohne Bereichsleisteneintrag, Reihenfolge mit
  Liste laden/Meldung öffnen/Entscheidung senden/„Erneut versuchen“, Datenbindungen, Rechte, Zustände,
  Tastatur); § 3 Zeile A9 nennt „(Detail in § 15)“; § 11 zählt jetzt „A1, A2, A3, A4, A6, A8, A9 und A11“
  auf (gebündelte Kleinigkeit aus MYS-06-15); Kopf trägt **Fassung 0.12**, **Stand 27.12.2026**,
  Geltungsbereich **A1–A4, A6, A8, A9, A11 im Detail**. Der `git diff` gegen MYS-06-15 zeigt genau vier
  Stellen (Kopf, § 3-Zeile A9, § 11-Liste, neuer § 15); § 4–§ 14 blieben inhaltlich unverändert.
- **Gegenprobe Zugriff (M26/V4):** `moderation.js` lädt beim Start `GET /api/mys/v1/meldungen`; `401`
  führt nach `/anmelden.html`, `403` zeigt „Der Meldeeingang ist nur für die Moderation sichtbar.“ ohne
  Umweg über A1. Der Dienst prüft selbst (`MeldeeingangAsync` → `IstModeratorAsync`, nur `zustand = 'offen'`),
  kein Rollenfeld im Browser.
- **Gegenprobe Entscheidung:** je Meldung Wahl `ausblenden`/`sperren`/`keine_massnahme` und Pflichtfeld
  „Begründung“; `POST /meldungen/{meldung_id}/entscheidung` mit `{ entscheidung, begruendung }`; `200`
  entfernt die Meldung aus der Liste; `400` (fehlende Begründung) und `409` (bereits entschieden) mit
  verständlichem Satz; `403` zeigt den Satz aus 15.1.
- **Gegenprobe Felder:** `MeldungEintragAntwort` trägt keine `JsonPropertyName`-Attribute; `moderation.js`
  bindet die camelCase-Felder `meldungId`, `zielArt`, `zielId`, `grund`, `erstelltAm` (Zeit über
  `Mys.zeitText`). Kein Endpunkt und kein Feld umbenannt.
- **Gegenprobe Melden auf A3:** `beitrag.html`/`beitrag.js` senden `POST /api/mys/v1/meldungen` mit
  `{ zielArt: "beitrag", zielId: <beitragId>, grund }`; `201` → „Danke, die Meldung ist vertraulich
  eingegangen.“, `403` → Hinweis, `401` → `/anmelden.html`. „Blockieren“ bleibt `disabled`/`aria-disabled`
  mit „folgt“.
- **Gegenprobe Oberfläche:** kein `innerHTML`, kein `x-html`, kein `http://`/`https://` in
  `moderation.html`, `moderation.js`, `beitrag.html` und `beitrag.js` (selbst per `grep` geprüft);
  `index.html` bekam **keinen** Bereichsleisteneintrag (`Assert.DoesNotContain("/moderation.html", start)`).
- **Offen (kein Mangel):** die Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel,
  Tastatur und Screenreader) bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
- **Nächster Schritt:** Folgeauftrag **MYS-06-17** (A3 „Ich mache mit“, Zusage und Zusageliste, M32;
  Entscheidung E-MYS-68).

## MYS-06-17 · A3 „Ich mache mit“ (Zusage, M32) und die Zusageliste der Organisation — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-17; Bericht `FERTIG`,
  blockierende Frage „Keine“.
- **Änderungsumfang:** `find . -newermt '-8 hours'` über den Baum zeigte für diesen Lauf genau
  `uistructure.md`, `src/Mys.Web/wwwroot/beitrag.html`, `beitrag.js`, `src/Mys.Web/HilfeEndpunkte.cs`,
  `src/Mys.Data/ZusageAblaeufe.cs` und `tests/Mys.Tests/OberflaecheTests.cs` (03:05–03:06) — genau die
  erlaubte Liste; `BERICHT.md` (03:10) ist die Rückmeldung. `AUFTRAG.md`, `docs/entscheidungen.md` und
  `docs/wp-06-pruefprotokoll.md` (03:04) sind Hermes-eigene Dateien. `BeitragEndpunkte.cs`,
  `MeldeEndpunkte.cs`, `KontoEndpunkte.cs`, `InitiativeEndpunkte.cs`, `KontaktEndpunkte.cs`,
  `datastructure.md`, `README.md`, `abbildung-rwi.md` und `docs/01-mys-schnittstelle.md` blieben unberührt.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,4 s), von Hermes selbst reproduziert.
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher selbst per `ALTER USER` gesetzt) — **316 gesamt, 316 erfolgreich,
  0 fehlgeschlagen, 0 übersprungen** (3m 20s), selbst reproduziert; die Zahlen des Berichts stimmen.
  Gegenüber 315 kam **eine** Prüfung hinzu (`BeitragsseiteZusagenUndZusagelisteNurFuerVerfasser`).
- **Gegenprobe Zusage (M32):** `beitrag.js` sendet `POST /api/mys/v1/beitraege/{beitrag_id}/zusagen` ohne
  Inhalt; `201`/`200` → der Knopf wird zu „Zusage zurücknehmen“, `DELETE` → `204`; `401` →
  `/anmelden.html`; `403` → „Zum Mitmachen brauchst du ein Konto mit bestätigtem Ort.“; `404` → „Diesen
  Beitrag gibt es nicht oder er ist nicht mehr sichtbar.“ Jeder Fehler steht als Satz in einfacher Sprache
  mit technischem Code klein darunter (M16).
- **Gegenprobe Abgrenzung („Eine Zusage belegt keine Teilnahme“):** `ZusageAblaeufe.ZusagenAsync` berührt
  ausschließlich die Tabelle `zusage` — kein Gruppenbeitritt, keine Kontaktfreigabe, kein RWI-Aufruf;
  `beitrag.html` lässt „Beitritt“, „Danke“, „Blockieren“, „Bearbeiten“ und „Löschen“ unverändert
  `disabled`/`aria-disabled` mit „folgt“. Die Sichtbarkeit folgt E-MYS-68: bei „Gesuch“ und „Warnung“
  erscheint „Ich mache mit“ nicht (`zeigeMitmachen()`).
- **Gegenprobe Zusageliste:** `GET /beitraege/{beitrag_id}/zusagen`; `ZusageRegeln.DarfZusagelisteLesen`
  lässt nur den Verfasser durch; `ZusageRepository.ZusagelisteAsync` liest `WHERE zustand = 'zugesagt'`;
  `HilfeEndpunkte.Mappe` füllt das neue Feld `anzeigename` (camelCase, `ZusageEintragAntwort`); die
  Vorlage zeigt Anzeigename und `Mys.zeitText(z.zugesagtAm)` — **keine** Konto-Kennung. `403` → der
  Bereich bleibt verborgen, `404` → „Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.“
  Prüffall `BeitragsseiteZusagenUndZusagelisteNurFuerVerfasser` (ohne Sitzung `401`, ohne bestätigten Ort
  `403`, Verfasser `200` mit `anzeigename`, Dritter `403`).
- **Gegenprobe Oberfläche:** kein `innerHTML`, kein `x-html`, kein `http://`/`https://` und kein
  `localStorage` in `beitrag.html`/`beitrag.js` (selbst per `grep` geprüft).
- **Gegenprobe Unterlagen (U0):** `uistructure.md` Kopf **Fassung 0.13**, **Stand 27.12.2026**; § 5.2
  Punkt 7, § 5.4 Zeile 3a und der Absatz „Bedienbar sind …“, § 5.5 „Zusage“, § 5.6 und § 5.7 (zwei neue
  Zustandszeilen) tragen `[ENT]` (E-MYS-68). Die Abschnittszählung § 4 bis § 15 ist unverändert; § 5 hat
  nur die Zeile 3a bekommen.
- **Mangel 1 (klein, gebündelt in MYS-06-18):** § 5.2 Punkt 7 und der Absatz „Bedienbar sind …“ in § 5.4
  führen „Melden“ weiter als sichtbar-abgeschaltet mit „folgt“, obwohl „Melden“ auf A3 seit MYS-06-16
  bedienbar ist (`beitrag.html`, Knopf „Meldung senden“). Der Auftrag MYS-06-17 hat diese Zeilen bewusst
  unberührt gelassen („die übrigen Aktionen bleiben folgt“); die Berichtigung wird gebündelt nachgeholt.
- **Beobachtung (kein Mangel):** `BeitragRepository.LesenAsync` liefert jeden Beitrag, auch einen Entwurf;
  ein `POST /zusagen` auf einen Entwurf wäre damit möglich (nur dem Verfasser bekannt, ohne öffentliche
  Wirkung). Vorbestehend aus MYS-06-14, nicht Teil dieses Pakets; für die Diensthärtung vorgemerkt.
- **Beobachtung (kein Mangel):** Nach dem Neuladen beginnt der Knopf wieder als „Ich mache mit“, weil es
  keinen Leseweg für die eigene Zusage gibt (die Liste ist der Organisation vorbehalten). Der Dienst
  bleibt idempotent (`200`, keine zweite Zusage) — als E-MYS-70 festgehalten.
- **Offen (kein Mangel):** die Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel,
  Tastatur und Screenreader) bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
- **Nächster Schritt:** Folgeauftrag **MYS-06-18** (A3 „Bearbeiten“/„Löschen“ des eigenen Beitrags, M09;
  Entscheidungen E-MYS-69 und E-MYS-70, plus Mangel 1).

## MYS-06-18 · A3 „Bearbeiten“ und „Löschen“ des eigenen Beitrags (M09; A3) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-18; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find -newermt '-6 hours'` über den Baum zeigte für diesen Lauf genau
  `uistructure.md`, `src/Mys.Data/BeitragVerlaufAblaeufe.cs`, `src/Mys.Web/wwwroot/beitrag.html`,
  `beitrag.js` und `tests/Mys.Tests/OberflaecheTests.cs` — genau die erlaubte Liste. `git diff` gegen den
  Stand MYS-06-17 (`2bd5c03`) zeigt keine Änderung an `src/Mys.Web/BeitragEndpunkte.cs`; `README.md`,
  `datastructure.md`, `abbildung-rwi.md` und `docs/01-mys-schnittstelle.md` blieben unberührt.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,8 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` gesetzt) — **317 gesamt, 317 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (3m 17s). Der Bericht nennt genau diese Zahlen; gegenüber dem vorigen Stand (316) kam
  **eine** Prüfung hinzu (`BeitragsseiteBearbeitenUndLoeschenNurFuerVerfasser`).
- **Gegenprobe Sichtbarkeit:** `beitrag.html` zeigt „Bearbeiten“ und „Löschen“ nur bei
  `beitrag.eigener_beitrag === true` (`x-show`); „Beitritt“, „Danke“ und „Blockieren“ bleiben
  `disabled`/`aria-disabled` mit „folgt“.
- **Gegenprobe Diensterweiterung:** `BeitragVerlaufKopf.EigenerBeitrag` trägt
  `[property: JsonPropertyName("eigener_beitrag")]`, gefüllt aus `leserKontoId == kopf.VerfasserKontoId`,
  `false`, wenn `leserKontoId` leer ist; der Datensatz trägt **keine** Konto-Kennung.
- **Gegenprobe Wege:** `beitrag.js` sendet `PATCH` und `DELETE` an
  `Mys.API_BASIS + '/beitraege/' + encodeURIComponent(beitragId)`; `401` → `/anmelden.html`; `400`/`403`/`404`
  als Satz mit technischem Code; Löschen mit Rückfrage in der Seite (kein `window.confirm`), `204` →
  `window.location.assign('/')`. Kein `innerHTML`, kein `http://`/`https://`, kein neuer `localStorage`-Eintrag.
- **Gegenprobe Prüffall:** `BeitragsseiteBearbeitenUndLoeschenNurFuerVerfasser` prüft `eigener_beitrag`
  `true` für den Verfasser und `false` für einen Dritten, `PATCH` ohne Sitzung `401`, fremd `403`, eigen
  `200` mit `bearbeitet_am`, `DELETE` eigen `204`, fremd `403`; `beitrag.js` trägt `'PATCH'`, `'DELETE'` und
  `/beitraege/`.
- **Unterlagen:** `uistructure.md` Kopf Fassung 0.14, Stand 27.12.2026; § 5.2 Punkte 5 und 7, § 5.4 Zeile 9
  und Absatz „Bedienbar sind …“, § 5.5 (Feld `eigener_beitrag`, neue Zeile „Bearbeiten / Löschen“), § 5.6
  und § 5.7 (neue Zustände, E-MYS-70-Satz) sind vorhanden. Die Diff-Hunks liegen nur bei Kopf (Zeile 1),
  § 5.2 (164), § 5.4/§ 5.5 (187), § 5.6 (206) und § 5.7 (225); § 4 und § 6–§ 15 bleiben unverändert.
- **Offen (kein Mangel):** Geräteprobe (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel) bleibt für WP-06e.

## MYS-06-19 · A3 „Blockieren" (M25) — einen Nachbarn blockieren und die Blockierung aufheben — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-19; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find . -newermt '-4 hours' -type f` über den Baum zeigte für diesen Lauf genau
  `uistructure.md`, `src/Mys.Web/MeldeEndpunkte.cs`, `src/Mys.Data/MeldeAblaeufe.cs`,
  `src/Mys.Web/wwwroot/beitrag.html`, `beitrag.js` und `tests/Mys.Tests/OberflaecheTests.cs` — genau die
  erlaubte Liste. Die übrigen Treffer (`AUFTRAG.md`, `BERICHT.md`, `docs/entscheidungen.md`,
  `docs/wp-06-pruefprotokoll.md`) sind Hermes-eigene Dateien aus der Auftragszeit und abgezogen.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (19,4 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`,
  Port 5435, Passwort vorher per `ALTER USER` gesetzt) — **318 gesamt, 318 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (3m 19s). Der Bericht nennt genau diese Zahlen; gegenüber dem vorigen Stand (317) kam
  **eine** Prüfung hinzu (`BeitragsseiteBlockierenUndAufheben`).
- **Gegenprobe Dienst (V2/V4):** `SperrenAnfrage` trägt zusätzlich `Guid? BezugBeitragId`; genau einer der
  beiden Werte ist Pflicht, fehlt beides → `400`. `SperreAblaeufe.SperrenUeberBeitragAsync` löst den
  **Verfasser** über `BeitragRepository.LesenAsync` → `VerfasserKontoId` auf; unbekannter oder nicht
  veröffentlichter Beitrag → `404` (`NichtGefunden`), eigener Beitrag → `400` (`Abgewiesen`), sonst
  `201` mit `sperreId`, `409` bei bestehender Sperre unverändert. Die Auflösung liegt im Dienst, nicht im
  Browser; `AufhebenAsync`, `SperreRepository.cs` und die Moderation sind unberührt.
- **Gegenprobe Oberfläche:** `beitrag.html` zeigt den Knopf „Blockieren“ nur bei
  `!eigenerBeitrag()` und schaltet ihn ohne Konto ab (`:disabled="!darfBlockieren()"`); der Hinweis
  „Zum Blockieren brauchst du ein Konto mit bestätigtem Ort.“ erscheint sichtbar. Die Rückfrage steht **in
  der Seite** („Diesen Nachbarn blockieren?“ mit „Ja, blockieren“ und „Abbrechen“); `201` → „Du hast
  diesen Nachbarn blockiert.“ mit Knopf „Blockierung aufheben“ (`DELETE /sperren/{id}` → `204` →
  „Blockierung aufgehoben.“). Fehlersätze: `400` eigener Aushang, `403` ohne bestätigten Ort, `404`
  unbekannter Beitrag, `409` bereits blockiert, `401` → `/anmelden.html`; jeder mit technischem Code klein
  darunter (M16). `beitrag.js` enthält **kein** `window.confirm`, kein `innerHTML`, keinen
  `localStorage`-Eintrag und keine absolute Adresse (selbst per `grep` geprüft).
- **Gegenprobe Prüffall:** `BeitragsseiteBlockierenUndAufheben` prüft Blockieren ohne Sitzung `401`,
  als Nachbar `201` mit `sperreId`, Aufheben einer fremden Sperre `403`, Aufheben der eigenen `204`,
  Blockieren des eigenen Beitrags `400`, unbekannten Beitrag `404`; `beitrag.js` trägt `'/sperren'` und
  `'bezugBeitragId'`.
- **Unterlagen:** `uistructure.md` Kopf Fassung 0.15, Stand 27.12.2026; § 5.2 Punkt 5 „Blockieren“
  bedienbar, Punkt 7 führt nur noch „Beitritt“ und „Danke“ als sichtbar-abgeschaltet mit „folgt“;
  § 5.4 Zeile 8 und der Absatz „Bedienbar sind …“; § 5.5 „Blockieren“ ohne neues Antwortfeld; § 5.6;
  § 5.7 drei neue Zustände („Blockiert (`201`)“, „Blockierung aufgehoben (`204`)“, „Blockieren nicht
  erlaubt (`400`/`401`/`403`/`404`/`409`)“). § 4 und § 6–§ 15 bleiben inhaltlich unverändert.
- **Mangel 1 (klein, gebündelt in MYS-06-20):** der Abnahmefall „schon gesperrt → `409`“ hat keinen
  eigenen Prüffall; weder der Beitragsweg noch der direkte Weg prüft `409`. Wird als Prüffall
  „Sperren besteht bereits“ in den Folgeauftrag gebündelt.
- **Kleinigkeit (gebündelt in MYS-06-20):** § 5.4 Zeile 8, § 5.5 und § 5.7 nennen das Antwortfeld
  `sperre_id`; der Dienst liefert tatsächlich `sperreId` (camelCase, wie `zusageId` in § 5.5). Der
  Wortlaut wird im Folgeauftrag angeglichen.
- **Beobachtung (kein Mangel):** nach `409` kennt die Seite keine `sperreId` und zeigt nur den Hinweis —
  so im Auftrag beschlossen (E-MYS-72); das Aufheben einer bestehenden Sperre bleibt A6/A10 vorbehalten.
- **Offen (kein Mangel):** die Geräteprobe (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel,
  Tastatur und Screenreader) bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
- **Nächster Schritt:** Folgeauftrag **MYS-06-20** (A7 „Thema“, M14; Entscheidungen E-MYS-73 bis E-MYS-75,
  plus die gebündelte Kleinigkeit).

## MYS-06-20 · A7 „Thema“ (M14) — Thema zuordnen und die Themenseite lesen — abgenommen am 27.12.2026

> **Hinweis (31.12.2026):** M14/A7 „Thema“ entfällt in Stufe 1 (Betreiberentscheidung, E-MYS-139) und wurde mit
> MYS-10-01 aus Schema, Code, Oberfläche und Tests entfernt. Der folgende datierte Prüfstand bleibt als Nachweis
> des damaligen Pakets stehen.

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-20; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find . -newermt '-6 hours' -type f` über den Baum zeigte im Fenster 03:52–04:06 genau
  `uistructure.md`, `db/mys-schema.sql`, die `DROP`-Blöcke in `tests/Mys.Tests/*.cs`, `src/Mys.Core/ThemaRegeln.cs`,
  `src/Mys.Data/ThemaRepository.cs`, `ThemaAblaeufe.cs`, `BeitragAblaeufe.cs`, `BeitragRepository.cs`,
  `BeitragVerlaufAblaeufe.cs`, `DependencyInjection.cs`, `src/Mys.Web/BeitragEndpunkte.cs`, `ThemaEndpunkte.cs`,
  `DependencyInjection.cs`, `wwwroot/schreiben.html`/`schreiben.js`/`beitrag.html`/`beitrag.js`/`thema.html`/`thema.js`,
  `tests/Mys.Tests/ThemaEndpunktTests.cs` und `OberflaecheTests.cs` — genau die erlaubte Liste. Die übrigen Treffer
  (`AUFTRAG.md`, `BERICHT.md`, `docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`) sind Hermes-eigene Dateien
  aus der Auftragszeit. `README.md`, `datastructure.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`,
  `KontoEndpunkte.cs`, `MeldeEndpunkte.cs`, `InitiativeEndpunkte.cs`, `KontaktEndpunkte.cs`, `HilfeEndpunkte.cs`,
  `TerminEndpunkte.cs`, `TerminwahlEndpunkte.cs`, `OrteEndpunkte.cs`, `MetaEndpunkte.cs`, `SperreRepository.cs`,
  `PinnwandAblaeufe.cs` blieben im Fenster unberührt. `scripts/` blieb unberührt (`find -newermt` leer).
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (19,3 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port 5435,
  Passwort vorher per `ALTER USER` gesetzt) — **330 gesamt, 330 erfolgreich, 0 fehlgeschlagen, 0 übersprungen**
  (3m 35s). Der Bericht nennt genau diese Zahlen; gegenüber dem vorigen Stand (318) kamen **zwölf** Prüfungen hinzu.
- **Gegenprobe Schema:** `db/mys-schema.sql` § „thema“ deckt sich mit `datastructure.md` § 27 (Spalten `thema_id`,
  `name`, `name_normalisiert` eindeutig, `erstellt_am`, `erstellt_von_konto_id` Fremdverweis auf `konto`, `zustand`);
  **kein** Fremdschlüssel an `beitrag.thema_id`, keine andere Tabelle geändert.
- **Gegenprobe Aufräum-Blöcke:** alle **40** Dateien mit `DROP … CASCADE` in `tests/Mys.Tests/*.cs` führen `thema`
  in der Liste (selbst per `grep` geprüft) — der vorige Stand nannte 39, die neue Datei `ThemaEndpunktTests.cs` ist
  die 40.
- **Gegenprobe Dienst (V2/V4):** `ThemaAblaeufe` bindet nur `ThemaRepository` ein — **kein** RWI-Aufruf, kein SignalR;
  `ZuordnenAsync` normalisiert (Trimmen, Mehrfach-Leerzeichen, kleingeschrieben, ß→ss) und legt bei Bedarf neu an
  (`zustand = aktiv`), sonst das vorhandene Thema; `ThemenseiteAsync` liefert `null` bei unbekanntem Thema, bei
  `zustand ≠ aktiv` und bei **null** veröffentlichten Beiträgen. `ThemaRepository.BeitraegeAsync` filtert
  `zustand = 'veroeffentlicht'`, sortiert `veroeffentlicht_am DESC, beitrag_id DESC`, über alle Orte, ohne
  Sitzungsfilter.
- **Gegenprobe Endpunkt:** `ThemaEndpunkte` ist eine reine `MapGet`-Route `/themen/{themaId:guid}`; unbekannt/leer →
  `404` mit dem Satz „Dieses Thema gibt es nicht oder es hat keine Beitraege mehr.“; keine Konto-Kennung, kein
  Schreibweg. `BeitragEndpunkte` erweitert nur `thema` in Anfragen (`400` „Das Thema muss 2 bis 60 Zeichen haben.“).
- **Gegenprobe Oberfläche:** `thema.js` liest `Mys.API_BASIS + '/themen/' + encodeURIComponent(themaId)`; **kein**
  `localStorage`, **kein** `innerHTML`, **kein** `window.confirm`, keine absolute Adresse (selbst per `grep` geprüft,
  rc=1). A4 sendet `thema` (`minlength="2"`/`maxlength="60"`), A3 zeigt den Verweis `/thema.html?id=` und belegt das
  Bearbeiten-Feld vor; `thema.html` wird als statische Datei aus `wwwroot` ausgeliefert.
- **Gegenprobe Abnahmefälle:** `ThemaEndpunktTests.cs` prüft Anlegen mit Thema (`201`, Einzelbeitrag trägt
  `thema_id`/`thema_name`), andere Schreibweise → kein zweites Thema, zu kurzes Thema → `400`, Bearbeiten setzt neues
  Thema (`200`), `PATCH` ohne `thema` lässt die Zuordnung unverändert, Dritter `403` / ohne Sitzung `401`, Themenseite
  über **zwei** Orte (neueste zuerst, `anzahl`), unveröffentlichter Beitrag **nicht** enthalten, unbekannt `404`,
  letzter Beitrag widerrufen `404`; `OberflaecheTests.ThemaOberflaeche_A4_A3_A7` deckt A4/A3/A7 ab (Gast liest ohne
  Konto). Der gebündelte Prüffall `SperrenBestehtBereits_409` (zweimal blockieren → `409`; direkter Weg mit
  `blockiertesKontoId` → ebenfalls `409`) ist vorhanden und grün.
- **Unterlagen:** `uistructure.md` Kopf Fassung 0.16, Stand 27.12.2026; § 3 A7 „(Detail in § 16)“ und der A5-Satz;
  § 5.2/§ 5.5/§ 5.7/§ 12 nachgezogen; § 11 um A7 ergänzt; neuer § 16 mit 16.1–16.8; das Antwortfeld `sperre_id` in
  § 5.4 Zeile 8/§ 5.5/§ 5.7 auf **`sperreId`** angeglichen (nur der Pfad `{sperre_id}` bleibt, er ist eine
  Wegangabe, kein Antwortfeld).
- **Offen (kein Mangel):** die Geräteprobe (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel, Tastatur und
  Screenreader) bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
- **Kleinigkeit (gebündelt in MYS-06-21):** die Zeile „Beitreten“ in `docs/01-mys-schnittstelle.md` § 2 nennt einen
  `idempotenz_schluessel`, den der umgesetzte Weg nicht entgegennimmt — wird in MYS-06-21 angeglichen (E-MYS-78).
- **Nächster Schritt:** Folgeauftrag **MYS-06-21** (A3 „Beitritt“ zur Initiative, M33; Entscheidungen E-MYS-76 bis
  E-MYS-78).

## MYS-06-21 · A3 „Beitritt“ zur Initiative (M33) — Initiative am Beitrag erkennen, beitreten und austreten — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-21; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find . -newermt '-6 hours' -type f` über den Baum zeigte im Fenster 04:17–04:27 genau
  `uistructure.md` (04:18), `docs/01-mys-schnittstelle.md` (04:18), `src/Mys.Data/BeitragVerlaufAblaeufe.cs`
  (04:18), `src/Mys.Data/DependencyInjection.cs` (04:23), `src/Mys.Web/wwwroot/beitrag.html` (04:18),
  `beitrag.js` (04:18), `tests/Mys.Tests/InitiativeEndpunktTests.cs` (04:19) und `OberflaecheTests.cs` (04:19)
  — genau die erlaubte Liste. Die Einträge um 04:17 (`AUFTRAG.md`, `docs/entscheidungen.md`,
  `docs/wp-06-pruefprotokoll.md`) sind Hermes-eigene Dateien aus der Auftragszeit, `BERICHT.md` (04:27) ist die
  Rückmeldung. `README.md`, `datastructure.md`, `abbildung-rwi.md`, `BeitragEndpunkte.cs`,
  `InitiativeEndpunkte.cs`, `InitiativeAblaeufe.cs`, `InitiativeRepository.cs`, `ThemaEndpunkte.cs` und
  `db/mys-schema.sql` blieben unberührt; keine neue Tabelle, kein Migrationsschritt; `scripts/` blieb unberührt
  (`find -newermt` leer).
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (19,3 s), von Hermes selbst reproduziert.
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port 5435,
  Passwort vorher selbst per `ALTER USER` gesetzt) — **332 gesamt, 332 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (3m 38s), selbst reproduziert; die Zahlen des Berichts stimmen. Gegenüber dem vorigen Stand
  (330) kamen **zwei** Prüfungen hinzu: `OberflaecheTests.BeitrittOberflaeche_A3` und
  `InitiativeEndpunktTests.BeitragTraegtInitiativeKennungUndMitgliedschaft`.
- **Gegenprobe Kennung am Beitrag:** `BeitragVerlaufAblaeufe.VerlaufLesenAsync` holt
  `ZuUrsprungsbeitragAsync(kopf.BeitragId)`; nur der **Ursprungsbeitrag** trägt `initiative_id` und
  `initiative_titel`, sonst bleiben beide leer. Eine **Antwort** trägt die Felder nicht — sie stehen nur im
  `BeitragVerlaufKopf`, nicht in `BeitragVerlaufAntwort` (selbst im Code geprüft).
- **Gegenprobe Mitgliedschaftsfeld:** `initiative_mitglied` ist nur `true`, wenn `leserKontoId` gesetzt ist
  **und** `AktivesMitgliedAsync(initiative.InitiativeId, leser)` einen Eintrag liefert — Gast und Nicht-Mitglied
  `false`; **keine** Konto-Kennung im Kopf.
- **Gegenprobe Dienstweg (unverändert):** `POST /initiativen/{id}/mitglieder` → `201` neu / `200` schon Mitglied;
  `DELETE …/mitglieder/{konto_id}` → `204`; fremde `konto_id` im Pfad → `403`. `InitiativeEndpunkte.cs`,
  `InitiativeAblaeufe.cs` und `InitiativeRepository.cs` blieben unberührt.
- **Gegenprobe Oberfläche:** `beitrag.html` zeigt den Knopf „Beitritt“/„Austritt“ nur bei
  `beitrag.initiative_id`; `beitrittUmschalten()` sendet `POST` ohne Inhalt bzw. holt für den Austritt die
  **eigene** `konto_id` über `GET /api/mys/v1/konto` und sendet `DELETE`; nach `201`/`200`/`204` wird der Kopf
  über `verlaufLaden(true)` neu gelesen. Die drei Zustände aus § 5.7 stehen als Meldung/Hinweis in der Seite
  (Zeilen 287–292). `grep` über `beitrag.html` und `beitrag.js`: **kein** `localStorage`, `innerHTML`,
  `window.confirm`, `http://`, `https://` (rc=1). „Danke“ bleibt `disabled` mit „folgt“.
- **Gegenprobe Prüffälle:** `BeitrittOberflaeche_A3` prüft `beitrag.initiative_id`, `beitrag.initiative_mitglied`,
  `beitrittUmschalten()`, dass „Beitritt“ **nicht** abgeschaltet ist, `'/initiativen/'`, `'/mitglieder'` und die
  verbotenen Muster. `BeitragTraegtInitiativeKennungUndMitgliedschaft` prüft Beispiel und Gegenbeispiel: Gast
  liest `initiative_mitglied: false`; angemeldetes Nicht-Mitglied `false`, nach dem Beitritt neu gelesen `true`,
  nach dem Austritt wieder `false`; ein gewöhnlicher Aushang trägt beide Felder leer; Beitritt ohne Sitzung
  `401`, ohne bestätigten Ort `403`, unbekannte Initiative `404`, `abgeschlossen`/`geschlossen` `403`/`409`;
  Austritt mit fremder `konto_id` `403`, wiederholter Austritt `204`.
- **Gegenprobe Registrierung:** `src/Mys.Data/DependencyInjection.cs` ergänzt `GespraechRepository` und
  `InitiativeRepository`. Beide waren nötig: `BeitragVerlaufAblaeufe` bekommt jetzt `InitiativeRepository` im
  Konstruktor, und `InitiativeRepository` verlangt seinerseits `GespraechRepository`. Der Auftrag hatte
  „bereits registriert“ angenommen — das traf nicht zu; die Datei steht in der erlaubten Liste („nur wenn
  nötig“), der Eingriff ist damit gedeckt. `InitiativeAblaeufe` ist weiterhin **nicht** registriert (die
  Endpunkte bauen sie selbst) — kein Mangel dieses Pakets.
- **Gegenprobe Unterlagen (U0):** `uistructure.md` Kopf **Fassung 0.17**, **Stand 27.12.2026**; § 5.2 Punkt 7
  („Beitritt“ bedienbar, nur noch „Danke“ als „folgt“), § 5.4 Zeile 4 und der Absatz „Bedienbar sind …“, § 5.5
  Zeile „Initiative“ (drei Felder, Knopf nur bei `initiative_id`, Austritt mit eigener `konto_id`, keine
  Konto-Kennung) und § 5.7 (drei neue Zustände) tragen E-MYS-76 `[ENT]`. `docs/01-mys-schnittstelle.md` Kopf
  **Fassung 0.9**, **Stand 27.12.2026**; die Zeile „Beitreten“ ist ohne Eingabe mit `201` neu / `200` schon
  Mitglied und `{ initiative_id }` angeglichen, die Zeile „Beitrag lesen“ trägt die drei neuen Felder
  (E-MYS-78). § 4 und § 6–§ 16 bleiben inhaltlich unverändert.
- **Offen (kein Mangel):** die Geräteprobe (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel, Tastatur und
  Screenreader) bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
- **Beobachtung (kein Mangel):** Eine Initiative lässt sich bisher nur über den Dienst anlegen; die Oberfläche
  hat keinen Weg zum Gründen. Mit A3 „Initiative gründen“ (E-MYS-79) wird der Kreis geschlossen.
- **Nächster Schritt:** Folgeauftrag **MYS-06-22** (A3 „Initiative gründen“, M33 Teil 1; Entscheidungen E-MYS-79
  und E-MYS-80).

## MYS-06-22 · A3 „Initiative gründen“ (M33, Teil 1) — der Verfasser macht aus seinem Aushang eine Initiative — abgenommen am 27.12.2026

- **Auftrag:** A3/§ 5.2 Punkt 7, § 5.4 (neue Zeile 4a und der Absatz „Bedienbar sind …“), § 5.5 (Zeile
  „Initiative“), § 5.7 (zwei neue Zustände); Oberfläche `beitrag.html`/`beitrag.js`; Entscheidungen E-MYS-79 und
  E-MYS-80. Dienst und Oberfläche in **einem** Paket — der Weg `POST /api/mys/v1/initiativen` stand bereits
  vollständig in `InitiativeEndpunkte.cs` und ist **nicht** angefasst worden.
- **Bericht:** `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` 334 gesamt, 334
  erfolgreich, 0 übersprungen. **Von Hermes selbst reproduziert** (eigene Prüfdatenbank `mys_test`, Container
  `mys-mys-db-1`, Port 5435, Passwort vor dem Lauf per `ALTER USER` gesetzt): Build 0 Warnungen/0 Fehler;
  **334 gesamt, 334 erfolgreich, 0 übersprungen** (3m 39s). Die Zahlen des Berichts stimmen; gegenüber dem
  vorigen Stand (332) kamen **zwei** Prüfungen hinzu: `OberflaecheTests.InitiativeGruendenOberflaeche_A3` und
  `InitiativeEndpunktTests.GruendenMitTitelZielUndVorschlag`.
- **Gegenprobe Dienstweg (unverändert):** `GruendenAsync` in `InitiativeEndpunkte.cs` verlangt
  `ursprung_beitrag_id` (`400` sonst) und bildet den Ablauf ab: Erfolg → `201` neu / `200` besteht schon mit
  `{ initiative_id }`, `NichtGefunden` → `404`, `Konflikt` → `409`, sonst → `403`. `InitiativeAblaeufe.GruendenAsync`
  weist fremden Verfasser, unveröffentlichten Aushang und ungültigen Titel/Ziel ab, setzt für leere Felder den
  Vorschlag (`VorschlagAusBeitrag`, erste nicht leere Zeile, höchstens 120 Zeichen), legt Leitung als erstes
  Mitglied und den Gruppenraum an und ist je Ursprungsbeitrag idempotent.
- **Gegenprobe Oberfläche:** `beitrag.html` zeigt „Initiative gründen“ **nur** bei
  `beitrag.eigener_beitrag === true && !beitrag.initiative_id`; das Formular steht **in** der Seite (kein
  `window.confirm`, keine neue Seite) mit zwei freiwilligen Feldern, vorbelegt aus `vorschlagAusText()`; der
  Hinweis „Öffentlich sichtbar wird nur der Aushang; die Gruppe bleibt intern.“ steht darunter. `beitrag.js`
  sendet `POST /initiativen` mit `{ ursprung_beitrag_id, titel, ziel }`, liest nach `201`/`200` den Kopf über
  `verlaufLaden(true)` neu und bildet `401`/`403`/`404`/`409`/`400` als Sätze mit technischem Code ab. „Danke“
  bleibt `disabled` mit „folgt“. `grep` über `beitrag.html` und `beitrag.js`: **kein** `localStorage`,
  `innerHTML`, `window.confirm`, `http://`, `https://` (rc=1); **kein** `/initiative.html` (E-MYS-80).
- **Gegenprobe Prüffälle:** `GruendenMitTitelZielUndVorschlag` prüft Beispiel und Gegenbeispiel: leeres `titel`
  und leeres `ziel` → beide werden „Erste Zeile des Aushangs“; ein gefülltes Feld bleibt, das leere bekommt den
  Vorschlag; leerer Aushangtext (nur Leerzeichen) und leere Felder → `403`; ohne `ursprung_beitrag_id` → `400`.
  `InitiativeGruendenOberflaeche_A3` prüft den Knopf samt Bedingung, den Hinweistext, den Verweis auf
  `initiative_titel`, das Fehlen von `/initiative.html`, `'/initiativen'`, `ursprung_beitrag_id`, die verbotenen
  Muster und als Gegenbeispiel `401` ohne Sitzung.
- **Gegenprobe Unterlagen (U0):** `uistructure.md` Kopf **Fassung 0.18**, **Stand 27.12.2026**; § 5.2 Punkt 7
  („Initiative gründen“ bedienbar, nur noch „Danke“ als „folgt“), § 5.4 Zeile 4a und der Absatz „Bedienbar sind …“,
  § 5.5 Zeile „Initiative“ (Weg zum Gründen, `initiative_titel` als **Text**) und § 5.7 (zwei neue Zustände)
  tragen E-MYS-79/E-MYS-80 `[ENT]`. § 4 und § 6–§ 16 inhaltlich unverändert. `datastructure.md`, `abbildung-rwi.md`,
  `docs/01-mys-schnittstelle.md` und `docs/entscheidungen.md` blieben unberührt.
- **Änderungsumfang ohne Git-Befehle:** `find . -newermt '-6 hours' -type f -not -path '*/bin/*' -not -path '*/obj/*'
  -not -path './.git/*' -printf '%TH:%TM %p\n' | sort` — im Fenster des Pakets (04:36–04:46) genau die fünf
  erlaubten Dateien: `uistructure.md`, `beitrag.html`, `beitrag.js`, `OberflaecheTests.cs`,
  `InitiativeEndpunktTests.cs`. `InitiativeEndpunkte.cs`, `InitiativeAblaeufe.cs`, `db/mys-schema.sql` und die
  übrigen Dateien sind älter und blieben unberührt.
- **Kleinigkeiten (kein Mangel; in MYS-06-23 gebündelt):** (a) der Fehlersatz für `403` beim Gründen nennt nur
  „fremder oder unveröffentlichter Aushang“, der Dienst antwortet `403` aber auch bei leerem Titel/leerem Ziel —
  der Satz muss beide Gründe nennen. (b) § 5.5 verweist für „die Mitgliederliste bleibt intern“ auf `(§ 15.6)`,
  das ist A9 (Moderation); richtig ist der A10-Abschnitt.
- **Offen (kein Mangel):** die Geräteprobe (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel, Tastatur und
  Screenreader) bleibt für WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
- **Nächster Schritt:** Folgeauftrag **MYS-06-23** (A10 „Initiative“ Teil 1 — die öffentliche Einladung lesen,
  beitreten und austreten; Entscheidungen E-MYS-81 und E-MYS-82).

## MYS-06-23 · A10 „Initiative“ (Teil 1) — die öffentliche Einladung lesen, beitreten und austreten (M33, M37) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-23; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find -newermt '-8 hours'` über den Baum zeigte im Fenster des Pakets (04:56–05:07)
  genau `InitiativeEndpunkte.cs`, `initiative.html`, `initiative.js`, `beitrag.html`, `beitrag.js`,
  `uistructure.md`, `docs/01-mys-schnittstelle.md`, `InitiativeEndpunktTests.cs`, `OberflaecheTests.cs` sowie
  die Hermes-eigenen Dateien `AUFTRAG.md`, `BERICHT.md`, `docs/entscheidungen.md`,
  `docs/wp-06-pruefprotokoll.md` — genau die erlaubte Liste. Die älteren Zeitstempel (03:54–04:23) gehören zu
  den vorigen Paketen.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (19,5 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port
  5435, Passwort vorher per `ALTER USER` gesetzt) — **336 gesamt, 336 erfolgreich, 0 fehlgeschlagen, 0
  übersprungen** (3m 46s). Der Bericht nennt genau diese Zahlen; gegenüber dem vorigen Stand (334) kamen
  **zwei** Prüfungen hinzu (`InitiativeLesenOeffentlichMitMitgliedUndLeitung`,
  `InitiativeOberflaeche_A10`).
- **Gegenprobe Endpunkt:** `LesenAsync` steht ohne `SitzungFilter` in der Map-Gruppe, die weiterhin den
  gemeinsamen Kopf `Cache-Control: no-store` trägt; die Antwort trägt genau die elf vereinbarten Felder
  (`initiative_id`, `titel`, `ziel`, `zustand`, `ursprung_beitrag_id`, `ergebnis_beitrag_id`, `erstellt_am`,
  `abgeschlossen_am`, `geschlossen_am`, `mitglied`, `leitung`) und **keine** Konto-Kennung, keine
  Mitgliederliste, keine Mitgliederzahl. `mitglied`/`leitung` sind nur für den Anrufer wahr; der Prüffall
  führt Gast, Leitung, beigetretenes Mitglied sowie `abgeschlossen` und `geschlossen` (jeweils `200`, M37) und
  als Gegenbeispiel eine unbekannte Kennung (`404`) und einen Beitritt zur geschlossenen Initiative
  (`403`/`409`). `OptionaleKontoIdAsync` ist in `InitiativeEndpunkte.cs` klein nachgebaut (der Helfer in
  `BeitragEndpunkte.cs` ist `private`).
- **Gegenprobe Oberfläche:** `initiative.js`/`initiative.html` tragen `'/initiativen/'`,
  `ursprung_beitrag_id`, `ergebnis_beitrag_id`, Titel, Ziel, den Zustandssatz, `/beitrag.html?id=` und
  „Beitritt“ nur bei `aktiv`; `beitrag.html` trägt `/initiative.html?id=`; **kein** `localStorage`, kein
  `innerHTML`, kein `window.confirm`, keine absolute Adresse, **kein** `abschliessen`, `weiterfuehren` oder
  `/ergebnis`. Der `403`-Satz beim Gründen nennt jetzt beide Gründe (Korrektur aus MYS-06-22).
- **Gegenprobe Unterlagen (U0):** `uistructure.md` Kopf **Fassung 0.19**, **Stand 27.12.2026**; neuer § 17 mit
  17.1–17.8 im Aufbau von § 16; § 11 um A10 ergänzt; § 5.5 führt statt E-MYS-80 die Kennung **E-MYS-82**
  `[ENT]` und verweist für „die Mitgliederliste bleibt intern“ auf **§ 17.6**; § 5.4 Zeile 4a und § 5.7 nennen
  den erweiterten `403`-Satz. § 4 und § 6–§ 16 inhaltlich unverändert. `docs/01-mys-schnittstelle.md` Kopf
  **Fassung 0.10** mit der Zeile „Initiative lesen“ (Zeile 70) und „Initiative lesen“ in der Gegenrichtung.
- **Offen (kein Mangel):** die Geräteprobe im Browser (320–430 CSS-Pixel, Tastatur, Kontrast) bleibt für
  WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
- **Zwei Mängel gefunden (dieselbe Ursache, gebündelt in MYS-06-24):** Die Oberfläche sendet die in
  `docs/01`/`uistructure.md` genannten Feldnamen, drei Anfrage-Records tragen aber kein
  `[property: JsonPropertyName(…)]` und verlangen camelCase. Dadurch ist **A3 „Initiative gründen“**
  (`beitrag.js` Zeile 394 sendet `ursprung_beitrag_id`) und **A8 „Nachricht senden“** (`gespraeche.js` Zeile
  370 sendet `idempotenz_schluessel`) im Browser nicht benutzbar — der Dienst antwortet `400`. Belegt durch:
  (a) die Prüfungen lesen die Antwort camelCase (`initiativeId`), (b) ein Probelauf mit
  `JsonSerializerDefaults.Web` bindet `{"ursprung_beitrag_id":…}` zu `NULL` und `{"ursprungBeitragId":…}`
  richtig, (c) `grep` über `src/Mys.Api` und `src/Mys.Web` findet keine abweichende JSON-Einstellung. Die
  bisherigen Prüfungen konnten den Fehler nicht sehen: die Oberflächen-Prüfungen lesen nur den Quelltext der
  Seiten, die Endpunkt-Prüfungen senden camelCase. Entscheidungen **E-MYS-83** (dokumentierte Schreibweise
  gilt) und **E-MYS-84** („Konto anlegen“ ohne Idempotenzschlüssel — die Doku wird richtiggestellt).
- **Zählerstand:** `state.json` meldet für den 27.12.2026 **18** automatische Starts; das VM-Skript führt
  `TAGESGRENZE = 40`, `HERMES-ZOOCODE.md` nennt 12 — Abweichung nur gemeldet, nicht angeglichen.
- **Nächster Schritt:** Nachbesserungsauftrag **MYS-06-24** (die dokumentierte Schreibweise der Anfragefelder
  gilt; Prüfungen auf die Nutzlast der Oberfläche umstellen; zwei neue Prüffälle mit echter Sitzung).

## MYS-06-24 · Nachbesserung — die dokumentierte Schreibweise der Anfragefelder gilt (M33, M37; A3/A8; aus MYS-06-23) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-24; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find -newermt "2026-12-27 04:00"` über den Baum zeigte im Fenster des Pakets
  (05:20–05:27) genau `src/Mys.Web/InitiativeEndpunkte.cs`, `src/Mys.Web/KontaktEndpunkte.cs`,
  `tests/Mys.Tests/InitiativeEndpunktTests.cs`, `InitiativeErgebnisEndpunktTests.cs`,
  `TerminwahlEndpunktTests.cs`, `TerminwahlFreigabeEndpunktTests.cs`, `KontaktEndpunktTests.cs`,
  `OberflaecheTests.cs`, `docs/01-mys-schnittstelle.md`, `AGENTS.md` sowie die Hermes-eigenen Dateien
  `AUFTRAG.md`, `BERICHT.md`, `docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md` — genau die erlaubte
  Liste. Die Oberfläche (`*.html`, `*.js`) blieb unberührt; kein Eintrag unter `scripts/`.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (19,5 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port
  5435, Passwort vorher per `ALTER USER` gesetzt) — **338 gesamt, 338 erfolgreich, 0 fehlgeschlagen, 0
  übersprungen** (3m 46s). Der Bericht nennt genau diese Zahlen; gegenüber dem vorigen Stand (336) kamen
  **zwei** Prüfungen hinzu (`InitiativgruendenNimmtDieNutzlastDerOberflaeche` in `OberflaecheTests.cs`,
  `NachrichtSendenNimmtDieNutzlastDerOberflaeche` in `KontaktEndpunktTests.cs`).
- **Gegenprobe Code:** `InitiativeGruendenAnfrage` trägt jetzt `[property: JsonPropertyName("ursprung_beitrag_id")]`,
  `("titel")`, `("ziel")`, `InitiativeAbschliessenAnfrage` `("ergebnis_beitrag_id")`, `NachrichtSendenAnfrage`
  `("text")`, `("idempotenz_schluessel")` — genau die in `docs/01` und `uistructure.md` genannten Namen
  (E-MYS-83). Wege, Antwortcodes und Antwortfelder sind unverändert.
- **Gegenprobe Prüfungen:** die Nutzlasten in `InitiativeEndpunktTests.cs` (8× `ursprung_beitrag_id`, 3×
  `ergebnis_beitrag_id`), `InitiativeErgebnisEndpunktTests.cs` (2×), `TerminwahlEndpunktTests.cs` (1×),
  `TerminwahlFreigabeEndpunktTests.cs` (1×) und `KontaktEndpunktTests.cs` (2× `idempotenz_schluessel`) senden
  die dokumentierte Schreibweise; die beiden neuen Prüffälle führen Beispiel (dokumentierte Schreibweise →
  `201` mit `initiativeId` bzw. `nachrichtId`+`sequenz`) und Gegenbeispiel (camelCase → `400`) mit echter
  Sitzung und genau der Nutzlast der Seite.
- **Gegenprobe Unterlagen:** `docs/01-mys-schnittstelle.md` Kopf **Fassung 0.11**, **Stand 27.12.2026**; neuer
  Satz „Schreibweise der Anfragefelder“ in § 1; die Zeile „Konto anlegen“ nennt statt `idempotenz_schluessel`
  „kein Idempotenzschlüssel; doppelte E-Mail → `409`“ (E-MYS-84). `AGENTS.md` trägt unter „Abschluss je Paket“
  die neue Zeile zur Nutzlast der Oberfläche.
- **Kleiner Mangel (gebündelt in MYS-06-25):** in der Zeile „Konto anlegen“ in `docs/01` steht in der Spalte
  „Wiederholung“ noch „gleicher Schlüssel + gleicher Inhalt → dasselbe Konto“, obwohl die Zeile jetzt „kein
  Idempotenzschlüssel“ sagt — der Rest der Zeile wurde nicht mitgezogen (der Auftrag hatte nur die Spalte
  „Eingabe“ benannt).
- **Zählerstand:** `state.json` meldet für den 27.12.2026 **19** automatische Starts; das VM-Skript führt
  `TAGESGRENZE = 40`, `HERMES-ZOOCODE.md` nennt 12 — Abweichung erneut nur gemeldet, nicht angeglichen.
- **Nächster Schritt:** Folgeauftrag **MYS-06-25** (A10 Teil 2 — die Leitungswerkzeuge: Ergebnis
  veröffentlichen mit Vorschau, abschließen, weiterführen).

## MYS-06-25 · A10 „Initiative“ (Teil 2) — die Leitungswerkzeuge: Ergebnis veröffentlichen, abschließen, weiterführen (M33, M37) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-25; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find . -newermt '-6 hours'` über den Baum zeigte im Fenster des Pakets (05:35–05:46)
  genau `src/Mys.Web/wwwroot/initiative.html`, `initiative.js`, `uistructure.md`,
  `docs/01-mys-schnittstelle.md`, `tests/Mys.Tests/OberflaecheTests.cs` sowie die Hermes-eigenen Dateien
  `AUFTRAG.md`, `BERICHT.md`, `docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md` — genau die erlaubte
  Liste. Die älteren Zeitstempel (03:54–05:22) gehören zu den vorigen Paketen; `datastructure.md`, `README.md`,
  `db/mys-schema.sql`, `abbildung-rwi.md` und die übrigen `*.html`/`*.js` blieben unberührt; kein Eintrag
  unter `scripts/`.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (18,7 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port
  5435, Passwort vorher per `ALTER USER` gesetzt) — **341 gesamt, 341 erfolgreich, 0 fehlgeschlagen, 0
  übersprungen** (3m 49s). Der Bericht nennt genau diese Zahlen; gegenüber dem vorigen Stand (338) kamen
  **drei** Prüfungen hinzu (`ErgebnisVeroeffentlichenNimmtDieNutzlastDerOberflaeche`,
  `InitiativeAbschliessenUndWeiterfuehrenUeberDieOberflaeche`, `LeitungsbereichNurFuerDieLeitung`); der
  bestehende `InitiativeOberflaeche_A10` wurde angepasst (die drei Abwesenheitsprüfungen für
  `abschliessen`/`weiterfuehren`/`/ergebnis` entfielen, da Teil 2 sie nun liefert).
- **Gegenprobe Oberfläche:** der Leitungsbereich in `initiative.html` steht hinter
  `x-show="initiative && initiative.leitung === true"`; die Vorschau ist zweistufig („Vorschau anzeigen“ setzt
  `vorschau_bestaetigt_am` und `idempotenz_schluessel`, „Ergebnis veröffentlichen“ sendet sie);
  `weiterfuehren` erscheint nur bei `initiative.zustand === 'abgeschlossen'`; „Zum Ergebnis“ nur bei
  vorhandener `ergebnis_beitrag_id`. `initiative.js` sendet `{ text, vorschau_bestaetigt_am,
  idempotenz_schluessel }` bzw. beim Abschließen `{ ergebnis_beitrag_id }` nur bei vorhandenem Ergebnisbeitrag,
  `weiterfuehren` ohne Inhalt; `schluesselErzeugen()` nutzt `crypto.randomUUID()` mit Rückfall. **Kein**
  `localStorage`, kein `innerHTML`, kein `window.confirm`, keine absolute Adresse (im Quelltext geprüft).
- **Gegenprobe Prüfungen:** die drei neuen Fälle führen Beispiel und Gegenbeispiel mit **echter Sitzung** und
  genau der Nutzlast der Seite: Ergebnis `201`/Wiederholung `200`, ohne `vorschau_bestaetigt_am` `400`,
  Nicht-Leitung `403`, unbekannte Initiative `404`; Abschließen `200` (`zustand = abgeschlossen`),
  Weiterführen `200` (`zustand = aktiv`), aus `aktiv` `409`, Nicht-Leitung `403`; die Quelltext-Prüfung
  belegt Leitungsbereich und Verbote. `TestAnwendung` erhielt einen `TestRwiZugriff` (Erfolg), damit der
  Ergebnis-Endpunkt den Beitrag anlegen kann.
- **Gegenprobe Unterlagen (U0):** `uistructure.md` Kopf **Fassung 0.20**, **Stand 27.12.2026**; neuer
  **§ 17.9 „Leitungswerkzeuge“** im Aufbau von § 17.1–17.8 mit Zweck/Zugriff, Skizze, Reihenfolge, Aktionen,
  Datenbindungen, Rechten, Zuständen und Tastatur; § 17.4 nennt das Ergebnis-Formular, `abschliessen` und
  `weiterfuehren` jetzt als zu § 17.9 gehörig; § 17.6 nennt die Quelle `docs/01` Zeilen 76–78. § 11 und
  § 4–§ 16 inhaltlich unverändert. `docs/01-mys-schnittstelle.md` Kopf **Fassung 0.12** mit den Eingabefeldern
  in den Zeilen „Ergebnis veröffentlichen“ (`text`, `vorschau_bestaetigt_am`, `idempotenz_schluessel`),
  „Initiative abschließen“ (`ergebnis_beitrag_id`) und „Initiative weiterführen“; Wege, Antwortcodes und
  Antwortfelder unverändert.
- **Offen (kein Mangel):** die Geräteprobe im Browser (320–430 CSS-Pixel, Tastatur, Kontrast) bleibt für
  WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
- **Kleiner Mangel gefunden (gebündelt in MYS-06-26):** `docs/01-mys-schnittstelle.md` nennt als
  Veröffentlichung eines Termins `POST /api/mys/v1/termine/{termin_id}/veroeffentlichen`; gebaut und geprüft
  ist `POST /api/mys/v1/terminwahl/{terminwahl_id}/freigeben` (`TerminwahlEndpunkte.cs`,
  `TerminwahlFreigabeEndpunktTests.cs`). Die Unterlage wird richtiggestellt (E-MYS-89).
- **Zählerstand:** `state.json` meldet für den 27.12.2026 **20** automatische Starts; das VM-Skript führt
  `TAGESGRENZE = 40`, `HERMES-ZOOCODE.md` nennt 12 — Abweichung nur gemeldet, nicht angeglichen.
- **Nächster Schritt:** Folgeauftrag **MYS-06-26** (A10 Teil 3 — die interne Terminwahl: Vorschläge,
  Stimmen, Bestätigen, Veröffentlichen mit Vorschau; M36).

## MYS-06-26 · A10 „Initiative“ (Teil 3) — die interne Terminwahl (M36) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-26; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find . -newermt '-5 hours'` zeigte im Fenster des Pakets (05:55–06:07) genau
  `src/Mys.Web/InitiativeEndpunkte.cs`, `src/Mys.Web/wwwroot/terminwahl.html` und `terminwahl.js` (neu),
  `initiative.html`, `initiative.js`, `uistructure.md`, `docs/01-mys-schnittstelle.md`,
  `tests/Mys.Tests/TerminwahlOberflaecheTests.cs` (neu) sowie die Hermes-eigenen Dateien `AUFTRAG.md`,
  `BERICHT.md`, `docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md` — genau die erlaubte Liste. Die
  älteren Zeitstempel (03:54–05:22) gehören zu den vorigen Paketen; `datastructure.md`, `README.md`,
  `db/mys-schema.sql`, `abbildung-rwi.md` und die übrigen `*.html`/`*.js` blieben unberührt; kein Eintrag
  unter `scripts/`.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (19,7 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port
  5435, Passwort vorher per `ALTER USER` gesetzt) — **345 gesamt, 345 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (3m 53s). Der Bericht nennt genau diese Zahlen; gegenüber dem vorigen Stand (341) kamen
  **vier** Prüfungen hinzu (`TerminwahlVorschlaegeUndStimmenUeberDieOberflaeche`,
  `TerminwahlBestaetigenUndFreigebenUeberDieOberflaeche`, `InitiativeLesenTraegtTerminwahlIdNurFuerMitglieder`,
  `TerminwahlOberflaecheZeigtSummenNurIntern`).
- **Gegenprobe Dienstnachtrag:** `InitiativeLesenAntwort` trägt `terminwahl_id` als letztes Feld; die Quelle
  ist `TerminwahlRepository.WahlZurInitiativeAsync` (`ORDER BY erstellt_am DESC, terminwahl_id DESC`),
  abgefragt nur für Mitglied/Leitung; die übrigen Felder, Wege und Antwortcodes der Zeile „Initiative lesen“
  sind unverändert (`docs/01` Zeile 71).
- **Gegenprobe Oberfläche:** `terminwahl.html`/`terminwahl.js` senden genau die Nutzlasten
  `{ vorschlaege: [ { beginn_am, ende_am, zeitzone } ] }`, `{ stimme: 'ja' | 'nein' }`,
  `{ gewaehlter_vorschlag_id }` und `{ vorschau_bestaetigt_am, titel, beschreibung }`; die **Summen** stehen
  ausschließlich auf dieser Seite; `initiative.html` trägt „Zur Terminwahl“ hinter
  `initiative.mitglied === true || initiative.leitung === true`; kein `localStorage`, kein `innerHTML`, kein
  `window.confirm`, keine absolute Adresse (im ausgelieferten Quelltext geprüft).
- **Gegenprobe Prüfungen:** Beispiel und Gegenbeispiel mit **echter** Sitzung — nur ein Vorschlag → `400`,
  Nicht-Leitung → `403`, `{ stimme: 'vielleicht' }` → `400`, Gast liest die Wahl → `403`; Bestätigen → `200`
  (`zustand = bestaetigt`), `freigeben` ohne `vorschau_bestaetigt_am` → `400`, aus `offen` → `409`,
  Wiederholung → `200` mit **demselben** `termin_id`, unbekannte Wahl → `404`; `terminwahl_id` ist für
  Mitglied/Leitung belegt, für Gast/Nicht-Mitglied und nach `verwerfen` `null`.
- **Gegenprobe Unterlagen (U0):** `uistructure.md` Kopf **Fassung 0.21**, **Stand 27.12.2026** mit neuem
  **§ 18 „A10 Terminwahl (intern) — Detail“** (§ 18.1–18.8) im Aufbau von § 17; § 3 Zeile A10 ergänzt um
  „(Terminwahl intern: § 18)“, § 11 nachgezogen, § 17.1 verweist auf § 18. `docs/01-mys-schnittstelle.md`
  Kopf **Fassung 0.13** mit `terminwahl_id` in der Zeile „Initiative lesen“ und dem **gebauten**
  `freigeben`-Weg (E-MYS-89); die Anfragefelder der Terminwahl-Zeilen sind ergänzt.
- **Offen (kein Mangel):** die Geräteprobe im Browser (320–430 CSS-Pixel, Tastatur, Kontrast) bleibt für
  WP-06e (`plans/06-echtzeit-pwa.md`, T-06) offen; M20 (Abnahme mit einer Person über 60) ist eine
  Geräteprobe und gehört zu Bernd.
- **Zählerstand:** `state.json` meldet für den 27.12.2026 **21** automatische Starts; das VM-Skript führt
  `TAGESGRENZE = 40`, `HERMES-ZOOCODE.md` nennt 12 — Abweichung nur gemeldet, nicht angeglichen. Der Lauf
  MYS-06-26 hat im Projektordner gearbeitet (`history_item.json`: `workspace`
  `/home/bernd/webprojects/mys`, `task` „Weiter“).
- **Nächster Schritt:** Folgeauftrag **MYS-06-27** (WP-06-Abschluss: Stichwortsuche M18 und Vorlage M38;
  E-MYS-90). Danach **WP-06a** (SignalR, M43).

## MYS-06-27 · WP-06-Abschluss: Stichwortsuche (M18) und Vorlage „Wer hat Lust auf …?“ (M38; A2, A4) — abgenommen am 27.12.2026

- **Kopfzeilen:** `AUFTRAG.md` und `BERICHT.md` trugen dieselbe Kennung MYS-06-27; Bericht `FERTIG`,
  blockierende Frage „keine“.
- **Änderungsumfang:** `find . -newermt '2026-12-27 06:13'` zeigte im Fenster des Pakets (06:14–06:21) genau
  `src/Mys.Data/BeitragRepository.cs`, `src/Mys.Web/BeitragEndpunkte.cs`, `src/Mys.Web/wwwroot/app.js`,
  `index.html`, `schreiben.html`, `schreiben.js`, `uistructure.md`, `docs/01-mys-schnittstelle.md`,
  `tests/Mys.Tests/SucheEndpunktTests.cs` (neu), `tests/Mys.Tests/OberflaecheTests.cs` sowie die
  Hermes-eigenen Dateien `AUFTRAG.md`, `BERICHT.md`, `docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`
  — genau die erlaubte Liste. `datastructure.md`, `README.md`, `db/mys-schema.sql`, `abbildung-rwi.md` und
  die übrigen `*.html`/`*.js` blieben unberührt; kein Eintrag unter `scripts/`.
- **Bau:** `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler (20,0 s).
- **Prüflauf:** `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank (Container `mys-mys-db-1`, Port
  5435, Passwort vorher per `ALTER USER` gesetzt) — **349 gesamt, 349 erfolgreich, 0 fehlgeschlagen,
  0 übersprungen** (3m 58s). Der Bericht nennt genau diese Zahlen; gegenüber dem vorigen Stand (345) kamen
  **vier** Prüfungen hinzu (`StichwortsucheFindetNurVeroeffentlichteBeitraegeDesOrtes`,
  `StichwortsucheGrenztAufDenZeitraumEin`, `StichwortsucheOberflaeche_A2`, `VorlageOberflaeche_A4`).
- **Gegenprobe Suche:** `BeitragEndpunkte.SucheAsync` liest `q` (Trim 2–100), `ort_id` (Pflicht-UUID),
  `von`/`bis` (optional, ISO, `RoundtripKind`); `400` bei ungültiger Eingabe; `SucheAntwort` trägt genau
  `treffer` in der **vorhandenen** Zeilenform `PinnwandZeile` (`beitrag_id`, `art`, `text`, `anzeigename`,
  `veroeffentlicht_am`, `elternbeitrag_id`). `BeitragRepository.SucheAsync` filtert
  `zustand = 'veroeffentlicht'` und `ort_id`, `text ILIKE` mit gefluchteten Wildcards (`%`, `_`, `\`),
  `veroeffentlicht_am` gegen `von`/`bis`, den Ausblende-Filter (`moderationsentscheidung`) und den
  Sperrfilter; `ORDER BY veroeffentlicht_am DESC, beitrag_id DESC LIMIT 50`. Kein RWI-Aufruf, kein SignalR.
- **Gegenprobe Oberfläche:** `index.html` trägt `id="stichwort"`, „Suchen“ und „Filter zurücksetzen“ und
  erklärt den Leerzustand („Zu diesem Stichwort gibt es in diesem Ort und Zeitraum keinen Aushang.“);
  `app.js` sendet genau `/suche?q=…&ort_id=…&von=…&bis=…` über `encodeURIComponent`; `schreiben.html` trägt
  die drei Vorlagen und den Hinweis zur Abholadresse; `schreiben.js` `vorlageSetzen` setzt nur `this.text`
  (kein `fetch`). Kein `innerHTML`, kein `window.confirm`, keine absolute Adresse im Suchpfad; `localStorage`
  bleibt allein für Ort/Thema (E-MYS-57).
- **Abweichung (kein Mangel):** der Auftrag nannte `index.js`; die Datei existiert nicht — die
  Startseitenlogik A2 liegt laut **E-MYS-59** in `app.js` (`index.html` lädt `/app.js`). Die Suchlogik wurde
  dort ergänzt; `OberflaecheTests` prüfen `/` und `/app.js`. Der Auftragstext hatte den Dateinamen falsch;
  die Umsetzung ist richtig.
- **Gegenprobe Unterlagen (U0):** `uistructure.md` Kopf **Fassung 0.22**, **Stand 27.12.2026** mit § 4
  (Stichwortsuche), § 12 (Vorlage M38) und nachgezogenen Zeilen A2/A4 in § 3 sowie § 11;
  `docs/01-mys-schnittstelle.md` Kopf **Fassung 0.14**, **Stand 27.12.2026** mit der Zeile „Stichwortsuche“
  auf dem **gebauten** Weg `GET /api/mys/v1/suche?q=…&ort_id=…&von=…&bis=…`.
- **Gegenprobe Aufräum-Blöcke:** alle 42 `tests/Mys.Tests/*.cs` mit einem Aufräum-Block nennen `thema`
  (42/42) — keine neue Tabelle, die Blöcke blieben unverändert.
- **Offen (kein Mangel):** die Geräteprobe im Browser (320–430 CSS-Pixel, Tastatur) bleibt für WP-06e
  (`plans/06-echtzeit-pwa.md`, T-06) offen.
- **Zählerstand:** `state.json` meldet für den 27.12.2026 **22** automatische Starts; das VM-Skript führt
  `TAGESGRENZE = 40`, `HERMES-ZOOCODE.md` nennt 12 — Abweichung nur gemeldet, nicht angeglichen. Der Lauf
  MYS-06-27 hat im Projektordner gearbeitet (`history_item.json`: `workspace` `/home/bernd/webprojects/mys`,
  `task` „Weiter“).
- **Nächster Schritt:** Folgeauftrag **MYS-06-28** (WP-06a Teil 1: Echtzeitkanal, Bereich `inbox`; E-MYS-91).
