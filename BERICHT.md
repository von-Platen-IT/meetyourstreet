# Rückmeldung von Zoo Code

Kennung: MYS-12-25
Status: FERTIG

## Auftrag

WP-12-25 · Kontaktanfrage annehmen oder ablehnen — eigene Seite

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-169.

## Ergebnis

- **Neue Seite:** `src/Mys.Web/wwwroot/kontaktanfragen.html` — `h1` „Kontaktanfragen“ Z. 24, Alpine-Bereich `kontaktanfragen` Z. 19, Zustände lädt/leer/fehler/gefüllt, Listen „An dich“ und „Von dir“, kein Eingabefeld.
- **Neues Skript:** `src/Mys.Web/wwwroot/kontaktanfragen.js` — `Alpine.data('kontaktanfragen', …)` Z. 11; lädt `/konto` und `/kontaktanfragen`, teilt nach `vonKontoId == konto_id`, sortiert absteigend nach `erstelltAm`; `annehmen` leitet mit `gespraechId` auf `./gespraeche.html?gespraech=…` weiter, `ablehnen`/`zurueckziehen` melden „Erledigt.“.
- **Link im Hinweisbalken:** `src/Mys.Web/wwwroot/index.html` Z. 115 (`<a class="link-primary" href="./kontaktanfragen.html" …>`), nur der Anfragen-Block.
- **Knopf im Gesprächskopf:** `src/Mys.Web/wwwroot/gespraeche.html` Z. 25 (`./kontaktanfragen.html`).
- **Service Worker:** `src/Mys.Web/wwwroot/sw.js` Z. 9 `FASSUNG = 'v21'`, Z. 35 `kontaktanfragen.js` in `POSITIVLISTE` (alphabetisch nach `konto.js`); `kontaktanfragen.html` nicht gelistet.
- **Doku:** `uistructure.md` § 19.10 Z. 1060, UI-02 Z. 478 (MYS-12-25), Fassung 0.46; `docs/01-mys-schnittstelle.md` Z. 40–44 Oberflächenweg ergänzt, Fassung 0.38; `README.md` § 1.8 Z. 237 Paket 12-25, Fassung 0.29. **`datastructure.md` bleibt unverändert** (keine Datenänderung).
- **Prüffälle:** `tests/Mys.Tests/OberflaecheTests.cs` — `KontaktanfragenSeiteWirdAusgeliefert`, `KontaktanfragenSkriptUndSwFassung`, `KontaktanfragenLinkInStartUndGespraechen`; bestehende `v20`-Erwartungen in `OberflaecheTests.cs`, `VerlaufOberflaecheTests.cs`, `KontoVoreinstellungenOberflaecheTests.cs` auf `v21` nachgezogen.

## Prüfsummen (sha256sum)

- `kontaktanfragen.html` `03a9aaeecc2b029c784526f38f6d85330d45858b0f62bd748285a61795bd7936`
- `kontaktanfragen.js` `6fc899a47228cca326df52e69fb83dbeaada78aa33c58115f23f17bed7a42dd3`
- `index.html` `0839a0b285ebf2b75913fc8c2b00f3abdea7dd47804518df42689016b92feb3e`
- `gespraeche.html` `aa07d1e2d74fd4b1459e5d0d0f7c0388bfb1233735f4b2a3d1b65e0f01cb7523`
- `sw.js` Fassung `v21` `3c575050568b0a9d888b3411d32c3fa658d012c8be8403b979fd453bad05a10d`

## Prüfung

- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- Voller Prüflauf mit frischer eigener Prüfdatenbank `mys_test` (Port 5435): **515 gesamt, 515 erfolgreich, 0 fehlgeschlagen, 0 übersprungen**.
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.
