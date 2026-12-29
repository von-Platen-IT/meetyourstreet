# Auftrag an Zoo Code

Kennung: MYS-09-04
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09h · Nachbesserung: `icons/icon.svg` in die Ablage-Positivliste, Fassung auf `v3`

Rolle: **Nachbesserung**. Befund aus der Prüfung von MYS-09-03 (29.12.2026): Der neue Prüffall
`PositivlisteIstVollstaendig` ist zu Recht rot — `icons/icon.svg` liegt unter
`src/Mys.Web/wwwroot/icons/`, steht aber nicht in der Positivliste in `src/Mys.Web/wwwroot/sw.js`.
Die Prüffälle sind damit in Ordnung; es fehlt der Eintrag.

### Entscheidung (Hermes, E-MYS-129)

1. `icons/icon.svg` wird in die Positivliste aufgenommen (sie ist die Vektorvorlage des
   Icon-Satzes und gehört zum Satz unter `icons/`).
2. Weil sich der Ablageinhalt ändert, `FASSUNG` von `'v2'` auf `'v3'` erhöhen (E-MYS-127,
   `AGENTS.md` Abschnitt „Abschluss je Paket“). Beides in **einem** Schritt, sonst liefert der
   Browser weiter die alte Ablage aus.
3. Keine Änderung an den Prüffällen, keine weitere Programmdatei, kein Schema, keine neue
   Bibliothek, kein Eingriff in `db/`, `ortsimport`, RWI oder Bürgerlobby.

### Ziel

- `src/Mys.Web/wwwroot/sw.js`: in `POSITIVLISTE` nach `'icons/apple-touch-icon.png'` die Zeile
  `'icons/icon.svg',` einfügen; `var FASSUNG = 'v3';`. Sonst **nichts** an der Datei ändern
  (Kommentare, Listenreihenfolge der übrigen Einträge, Ablauf bleiben gleich).
- `uistructure.md` (UI-12, Pflichtregel E-MYS-127): in der Klammer der Prüffälle ergänzen, dass die
  Liste auch `icons/icon.svg` führt (Fassung `v3`). Nur dieser Halbsatz, keine Umformulierung der Zeile.

### Nachweise im Bericht

- `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
  (Container `mys-mys-db-1`, Port 5435, Passwort vorher per `ALTER USER mys PASSWORD …` setzen).
  Erwartet: **alle** Prüffälle grün, insbesondere `PositivlisteIstVollstaendig` und
  `PositivlisteHatKeineTotenEintraege`; Anzahl gesamt/erfolgreich/fehlgeschlagen/übersprungen nennen.
- Zeigen, dass der Prüffall weiterhin eine **Auslassung erkennt** (kleinste Form: im Prüffall
  vorübergehend einen Eintrag aus der gelesenen Liste entfernen oder eine Kopie der Liste ohne
  `icons/icon.svg` prüfen; keine dauerhafte Änderung an den Prüffällen).
- `grep -n "FASSUNG" src/Mys.Web/wwwroot/sw.js` → `v3`; `grep -c "icon.svg" src/Mys.Web/wwwroot/sw.js` → `1`.
- Tabellenzahl unverändert: `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` (Stand 46).

### Grenzen

Kein Eingriff in `~/webprojects/rwi` oder `~/webprojects/buergerlobby`. Keine Änderung an
`src/` außer `sw.js`, keine Änderung an `tests/Mys.Tests/PwaOfflineTests.cs`. Blockierende Frage
höchstens eine; fachliche Fragen entscheidet Hermes, nicht Bernd.
