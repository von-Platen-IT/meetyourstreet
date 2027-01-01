# Rueckmeldung von Zoo Code

Kennung: MYS-12-32
Status: FERTIG

## Auftrag

WP-12-32 · Fähigkeiten und Leihangebote, Teil 2: Liste und Eingabe in der Oberfläche

Der vollstaendige Auftrag steht in AUFTRAG.md (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in docs/entscheidungen.md als E-MYS-176.

## Umsetzung

- `src/Mys.Web/wwwroot/index.html` Z. 263–299: Abschnitt „Fähigkeiten und Leihangebote" in der
  `aria-live`-Sektion über der Beitragsliste, `x-show="bereich === 'hilfe' && konto"`, Suchfeld,
  Knöpfe „Suchen"/„Alle"/„Fähigkeiten"/„Leihen"/„Zurücksetzen", Zustände `laedt`/`leer`/`fehler`/
  `gefuellt`, Zeile mit Abzeichen, Gegenstand, Anzeigename, Zeit und „Beitrag öffnen".
- `src/Mys.Web/wwwroot/app.js` Z. 384–388 Zustand (`leihangebote`, `leihSuche`, `leihArt`,
  `leihZustand`, `leihFehler`); Z. 849–896 `leihangeboteLaden()` (ohne Konto/Ort sofort `aus`,
  `ort`/`art`/`suche` als Abfrage, `suche` getrimmt und auf 80 Zeichen gekürzt, `401` still,
  sonst `fehler` über `Mys.fehlerAus`); Aufruf in `init()` Z. 431 und in `ortWaehlen()` Z. 955.
- `src/Mys.Web/wwwroot/schreiben.html` Z. 136–140 Knopf „Leihangebot: <span x-text="leihangebotLabel()">"
  mit `@click="editorOeffnen('leihangebot')"`; Z. 269–284 Block `editorOffen === 'leihangebot'` mit
  `select` `leihangebot-art`, `input` `leihangebot-gegenstand` (`maxlength="80"`) und Knopf
  „Kein Leihangebot"; Z. 80 Hinweiszeile `leihangebotHinweis` in der Erfolgsmeldung.
- `src/Mys.Web/wwwroot/schreiben.js` Z. 42–44 Zustand; Z. 150–161 `formularZuruecksetzen()` leert
  die Felder; Z. 163–173 `leihangebotLabel()`/`leihangebotZuruecksetzen()`; Z. 497–504 Prüfung
  „Der Gegenstand muss 3 bis 80 Zeichen haben." vor dem Senden; Z. 562–564 zweiter Aufruf
  `leihangebotSpeichern()` nach `201/200` und nur bei `daten.beitrag_id` und gültigem Gegenstand;
  Z. 598–618 `POST /beitraege/{id}/leihangebot`, bei Erfolg „ Leihangebot gespeichert." und
  Zurücksetzen, sonst Hinweis „Der Beitrag ist veröffentlicht. Das Leihangebot konnte nicht
  gespeichert werden." ohne zweiten Versuch und ohne `ausfall`.
- `src/Mys.Web/wwwroot/sw.js` Z. 9: `FASSUNG = 'v25'`.
- `tests/Mys.Tests/OberflaecheTests.cs` Z. 1225, 1574, 1606, 1626 auf `v25`; Z. 1642–1663 neue
  Methode `LeihangeboteInDerNachbarschaftshilfe`.
- Doku: `uistructure.md` Z. 1023 (A12), Z. 601 (A4-Zielbild), Z. 478 (UI-02 Prüfsummen);
  `README.md` Z. 237 Eintrag `**12-32** Fähigkeiten und Leihangebote, Teil 2: Liste und Eingabe (gebaut)`.
- Prüfsummen (SHA-256): `index.html` `56c86381c5f574aadb5a0031a636d257585fbea23fa54ea2376810d69e62c763`,
  `app.js` `9d2d20e40460b3dfce170f940527d91c446d3d4dc90617d6a9aaf2c8a903607f`,
  `schreiben.html` `cb6530173893543b6c8e37339e03b876788805da98d4a880a91997d957d60942`,
  `schreiben.js` `c117a1b76cdb33041e8bd63dca0d8a2d20c8e4c41255f8067d0673e74e91f4b7`,
  `sw.js` Fassung `v25` `3a905286479aa5d3498f99f77f68eb2e86e3a749ffe0fb6e8fbe049a66e2a915`.

## Pruefung

- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in frischer Prüfdatenbank
  `mys_test_1232_final` (Container `mys-mys-db-1`, Port 5435, Schema aus `db/mys-schema.sql`):
  **546 gesamt, 546 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (10m 37s).
  Rechnung: 545 + 1 neuer Test `LeihangeboteInDerNachbarschaftshilfe` = 546.
- Gegenproben (belegt im Code):
  - Gast: Abschnitt `x-show="bereich === 'hilfe' && konto"` (index.html Z. 263), `leihangeboteLaden()`
    bricht ohne `konto`/`ort` vor jedem `fetch` ab (app.js Z. 850–855) — kein `/leihangebote`-Aufruf.
  - Gegenstand mit 2 Zeichen: `leihGegenstand.length > 0 && < 3` setzt `fehlerText`/`fehlerCode = '400'`
    und kehrt vor dem Senden zurück (schreiben.js Z. 497–504).
  - Scheitert der Leihangebot-Aufruf: `erfolg`/`bestaetigung` bleiben stehen, nur
    `leihangebotHinweis` wird gesetzt, kein erneuter Versuch, kein `ausfall` (schreiben.js Z. 612–617).
  - Suche und Art gehen als `URLSearchParams` an `GET /leihangebote` (app.js Z. 859–871); die
    Antwortliste wird unverändert übernommen, kein Filtern/Sortieren im Browser (Z. 887–890).
  - Leere Antwort → `leihZustand = 'leer'`; `401` → still `aus` ohne Fehlertext (app.js Z. 875–890).

## Hinweise

- Der Stand der Oberflächendateien, Tests und Doku war beim Start dieses Durchgangs bereits
  vollständig umgesetzt; geprüft wurden Prüfsummen, Fassung `v25`, Build und voller Testlauf.
- Für den Testlauf wurde das Passwort der Rolle `mys` im Prüfcontainer per `ALTER USER` auf einen
  lokalen Prüfwert gesetzt (wie in früheren Protokollen); keine Zugangsdaten protokolliert.
- `docs/01-mys-schnittstelle.md`, `src/Mys.Data/**`, `src/Mys.Web/*Endpunkte.cs`,
  `DependencyInjection.cs`, `db/mys-schema.sql`, `src/Mys.Core/**`, `scripts/`, `beitrag.html`/
  `beitrag.js` blieben unberührt.
