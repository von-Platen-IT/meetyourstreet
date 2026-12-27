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
