# Rückmeldung von Zoo Code

Kennung: MYS-12-18
Status: FERTIG

## Auftrag

WP-12-18 · Termin im Beitrag: Zeitraum sichtbar, Absage durch den Verfasser

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-162.

## Umsetzung

- **Lese-Feld:** `BeitragVerlaufKopf` trägt `termin` (`BeitragTerminKopf?`, JSON `termin`, `null` bei anderen Arten) — `src/Mys.Data/BeitragVerlaufAblaeufe.cs` Z. 29, 36–44. Gefüllt in `VerlaufLesenAsync` nur bei `art = 'Termin'` über `TerminRepository.LesenJeBeitragAsync` (Z. 134–152); `TerminRepository` im Konstruktor (Z. 81, 88, 94) und in `src/Mys.Data/DependencyInjection.cs` Z. 27 registriert. `Zeitpunkt.AlsUtcText` für die Zeitpunkte.
- **Beitragsseite:** `beitrag.html` Z. 94–101 (Zeile „Termin“ mit „Ganztägig“/„<Beginn> bis <Ende>“, Abzeichen „Abgesagt“, „Absagegrund“), Z. 222–224 (Knopf „Termin absagen“), Z. 226–243 (Feld „Grund (freiwillig)“). `beitrag.js` Z. 277–345 (`darfTerminAbsagen`, `terminZeitraumText`, `terminAbsagen` mit `POST /api/mys/v1/termine/{termin_id}/absagen`, Z. 317; `400`/`403`/`404` über `Mys.fehlerAus` mit Code klein darunter).
- **A11/A3:** `uistructure.md` Z. 704 fortgeschrieben („Lesen; Anlegen im Composer, Absagen im eigenen Beitrag“), A3 § 5.4/§ 5.5 ergänzt; `termine.html` Satz „Eigene Termine lassen sich im Beitrag absagen.“
- **`sw.js`:** `FASSUNG = 'v19'` (Z. 9); Fassungsprüfungen in `OberflaecheTests.cs`, `KontoVoreinstellungenOberflaecheTests.cs`, `VerlaufOberflaecheTests.cs` mitgezogen. Gegenprobe `grep -rn "v18" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → leer.
- **Doku:** `docs/01-mys-schnittstelle.md` (Fassung 0.32, `termin` in `GET /beitraege/{beitrag_id}`), `datastructure.md` § 29 (Fassung 0.19, Verlaufskopf trägt den Termin, keine neue Spalte), `uistructure.md` (Fassung 0.40, UI-02 Prüfsummen), `README.md` § 1.8 und Paketliste um 12-18.

## Prüfung

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit eigener frischer Prüfdatenbank (temporärer Postgres-19-Container): **477 gesamt, 0 fehlgeschlagen, 0 übersprungen**.
- Neue Prüfdatei `tests/Mys.Tests/TerminAbsageTests.cs` mit 6 Fällen (a)–(f), alle bestanden.

## Fehlende Nachweise

- Keine. Kein neuer Endpunkt, keine Tabelle, keine Spalte, keine Änderung unter `src/Mys.Core/Rwi/`, kein RWI-Aufruf, kein `scripts/`-Eingriff.
