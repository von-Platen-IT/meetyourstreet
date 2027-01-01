# Rückmeldung von Zoo Code

Kennung: MYS-12-17
Status: FERTIG

## Auftrag

WP-12-17 · „Art: Termin" wird ein echter Kalendereintrag — Beginn, Ende, ganztägig in Ortszeit

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-161.

## Bericht

### Ausgangslage (belegt)
1. `src/Mys.Web/wwwroot/schreiben.js` `aushangSenden()` (Z. 389 ff.) sendete immer `POST /beitraege`; die Art-Auswahl `Termin` in `schreiben.html` (Z. 152 ff.) erzeugte keinen `termin`-Datensatz.
2. `POST /api/mys/v1/termine` (`TerminEndpunkte.cs` Z. 87 → `TerminAblaeufe.AnlegenAsync`) legt Beitrag und Termin an und antwortet `{ termin_id, beitrag_id }` (Z. 39–41).
3. `ganztaegig` wurde nur gespeichert (`db/mys-schema.sql` Z. 583); es gab keine Regel und keine Anzeige; `datastructure.md` Z. 659 führte BEITRAG-07 als `[VOR]`.
4. Die Tagesabfrage rechnete bereits in Ortszeit (`TerminEndpunkte.cs` Z. 156–159); A11 zeigte nur „bis <Uhrzeit>" (`termine.html` Z. 150).

### Umsetzung
- **Kernregel:** `TerminRegeln.IstGanztagsZeitraumGueltig(beginn, ende, zeitzone)` in `src/Mys.Core/TerminRegeln.cs` (Z. 39): Beginn 00:00 und Ende 00:00 des Folgetags in der Zeitzone, Tageslänge 23–25 h.
- **Dienst:** Regel zweifach angewendet — `TerminEndpunkte.AnlegenAsync` (Z. 196, eigene `400`-Antwort mit dem geforderten Wortlaut) und `TerminAblaeufe.AnlegenAsync` (Z. 106) sowie `BearbeitenAsync` (Z. 255) als `TerminAblaufFehler.Eingabe`; `TerminAblaufFehler` unverändert.
- **Composer:** `schreiben.html` Block bei `art === 'Termin'` (Beginn, Ende, Ganztägig, „Beginn und Ende sind Pflicht."); `schreiben.js` sendet bei `art === 'Termin'` `POST /termine` mit `{ ort_id, titel, beschreibung, beginn_am, ende_am, zeitzone, ganztaegig, sichtbarkeit: 'oeffentlich', idempotenz_schluessel }`; `titel` = erster Absatz (Trim, 1–200), `beschreibung` = voller Text; ISO-8601 mit Versatz aus dem Gerät; `zeitzone` aus `Intl` (Ersatz `Europe/Berlin`); bei `ganztaegig` lokale Mitternacht und 00:00 des Folgetags; fehlende Zeiten → „Bitte gib Beginn und Ende an." ohne Aufruf; `400` zeigt `detail` + Code, `409` wie bei `/beitraege`; Erfolg zeigt Bestätigung mit Verweis auf `beitrag.html?id=<beitrag_id>`.
- **Anzeige A11:** `termine.js` `zeitraumText(t)` („Ganztägig" bzw. „bis <Uhrzeit>"); `termine.html` Z. 150 umgestellt.
- **`sw.js`:** `FASSUNG = 'v18'`; Fassungsprüfungen in `OberflaecheTests.cs`, `KontoVoreinstellungenOberflaecheTests.cs`, `VerlaufOberflaecheTests.cs` auf `v18` mitgezogen.
- **Prüffälle:** neue Datei `tests/Mys.Tests/TerminGanztagsTests.cs` mit sechs Fällen (a)–(f).
- **Doku:** `datastructure.md` (Fassung 0.18, BEITRAG-07 `[ENT]`, Zeile `ganztaegig`), `uistructure.md` (Fassung 0.39, A4 § 12.9, A11 § 14.2, UI-02 mit Prüfsummen), `README.md` (Fassung 0.23, § 1.8 Punkt 3, Paketliste 12-17), `docs/01-mys-schnittstelle.md` (Fassung 0.31, POST `/termine`, beide `400`-Fälle).

### Prüfungen
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit frischer Prüfdatenbank `mys_test_1217` (Port 5435): **471 gesamt, 0 fehlgeschlagen, 0 übersprungen** (Ausgangslage 465 + 6 neue Fälle).
- `grep`-Belege: `IstGanztagsZeitraumGueltig` in `TerminRegeln.cs:39`, `TerminAblaeufe.cs:106` und `:255`, `TerminEndpunkte.cs:196`; `'/termine'` in `schreiben.js:500`; „Ganztägig" in `termine.js:283`; `FASSUNG = 'v18'` in `sw.js:9`; Gegenprobe `grep -rn "v17" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → kein Treffer.
- Prüfsummen (sha256sum): `schreiben.html` `78513b95f71e760603522eaf64c8a7b1c7a02d0a114a4c48db3fc623e08dbdcb`, `schreiben.js` `3b1b54c2d6d19452b20380a824c5fc6a51b825109f05012136c91a3be50cda8b`, `termine.js` `e477873937b313a1f5aadf8d9e695ea7a647025f02606744dc1f913d0755f186`, `sw.js` `7b347fc5101647907546c41efecc89be62d8d55ff3fff651c4312f4fb80a2132`.

### Fehlende Nachweise
Keine.
