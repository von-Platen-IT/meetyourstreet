# Rückmeldung von Zoo Code

Kennung: MYS-12-16
Status: FERTIG

## Auftrag

WP-12-16 · Benachrichtigungen: Hinweiszeile „Neu seit deinem letzten Besuch" in fester Reihenfolge

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-160.

## Befund

- `konto` (`db/mys-schema.sql` Z. 127–162) hatte kein Feld für „zuletzt gesehen"; die Start-Übersicht zeigte keinen Hinweis auf Neues seit dem letzten Besuch.
- Ungelesene Nachrichten liefert `GespraechRepository.EigeneAktiveAsync` (Z. 182 ff.) je Gespräch als `ungelesen` (Z. 197).
- Beiträge ab einem Zeitpunkt liefert `PinnwandAblaeufe.PinnwandLesenAsync(...)` mit `von` (Z. 58–67).
- `app.js` lud Nachrichten in `nachrichtenLaden()` (Z. 433 ff.); `index.html` begann den Hauptbereich mit Block 1 (Z. 108).

## Umsetzung

- `db/mys-schema.sql` Z. 145: Spalte `benachrichtigungen_gesehen_am timestamptz` direkt nach `zuletzt_angemeldet_am`; keine neue Tabelle.
- `src/Mys.Data/BenachrichtigungAblaeufe.cs` (neu): `BenachrichtigungZeile`, `BenachrichtigungListe`, `BenachrichtigungenLesenAsync` (Schwelle `benachrichtigungen_gesehen_am` sonst `erstellt_am`; Nachrichten verdichtet aus `EigeneAktiveAsync`, Neuigkeiten aus `PinnwandLesenAsync` mit `von: Schwelle` und Filter `veroeffentlicht_am > Schwelle`; `nachrichten` vor `neuigkeiten` strukturell), `GesehenMarkierenAsync`.
- `src/Mys.Web/BenachrichtigungEndpunkte.cs` (neu): `GET /api/mys/v1/benachrichtigungen` (Sitzung Pflicht, 401 sonst) und `POST /api/mys/v1/benachrichtigungen/gesehen` (204); kein Gastweg, `Cache-Control: no-store`.
- `src/Mys.Web/DependencyInjection.cs` Z. 61: `BenachrichtigungEndpunkte.Map(endpoints);`.
- `src/Mys.Web/wwwroot/index.html` Z. 108–120: Hinweiszeile über Block 1, nur angemeldet und `gesamt > 0`, zuerst Nachrichten, dann Neuigkeiten, Knopf „Als gelesen markieren".
- `src/Mys.Web/wwwroot/app.js`: `hinweise` im Zustand, `hinweiseLaden()` in `init()` nach `nachrichtenLaden()`, `hinweiseGelesenMarkieren()` (POST, danach neu laden).
- `src/Mys.Web/wwwroot/sw.js` Z. 9: `FASSUNG = 'v17'`.
- `tests/Mys.Tests/BenachrichtigungTests.cs` (neu): vier Fälle (401 ohne Sitzung; Nachricht + Beitrag mit Summe und Reihenfolge; Beitrag vor Schwelle fehlt; POST gesehen → 204, danach `gesamt = 0` und `gesehen_am` gesetzt).
- Fassungsprüfungen auf `v17` gezogen: `tests/Mys.Tests/OberflaecheTests.cs`, `tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs` und zusätzlich `tests/Mys.Tests/VerlaufOberflaecheTests.cs` (nicht in der Dateiliste genannt, aber für die geforderte Gegenprobe „kein `v16`" nötig).
- Doku: `datastructure.md` (Fassung 0.17, Spalte + Löschfolge), `uistructure.md` (Fassung 0.38, § 19.9 gebaut mit `MYS-12-16`, UI-02 um Prüfsummen ergänzt), `README.md` (Fassung 0.22, § 1.8 Punkt 3, Paketliste um 12-16), `docs/01-mys-schnittstelle.md` (Fassung 0.30, beide Endpunkte).
- Prüfsummen (SHA-256): `index.html` `a1085f70e9492205217469839be4c5e0b5ce46493afcd674624ad986520c3b25`, `app.js` `0e981ea05e1924020f721384615725f6cebb9a7260ea4ebe1aa2f8b838123aad`, `sw.js` `91a1f8bb82c41311f4fd18ef3251a262fac47f7eb27af2896d25cc4a23edb7a7`.

## Prüfungen

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit frischer Prüfdatenbank `mys_test_1216_voll2` (Port 5435): **465 gesamt, 465 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (Ausgangslage 461 + 4 neue Fälle).
- `grep`-Belege: `benachrichtigungen_gesehen_am` in `db/mys-schema.sql` Z. 145 und `datastructure.md` Z. 297/303; `FASSUNG = 'v17'` in `sw.js` Z. 9; Gegenprobe `grep -rn "v16" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → kein Treffer; `BenachrichtigungEndpunkte.Map` in `DependencyInjection.cs` Z. 61.

## Offene Punkte

- `tests/Mys.Tests/VerlaufOberflaecheTests.cs` musste für die Fassungsprüfung mitgezogen werden, obwohl sie nicht in der Dateiliste stand; ohne sie wäre die Gegenprobe „kein `v16`" rot.
- Fachliche Abweichung: `GesehenMarkierenAsync` setzt nur `konto.benachrichtigungen_gesehen_am`; ungelesene Nachrichten bleiben bis zum Lesen im Gespräch in der Hinweiszeile (so im Auftrag beschrieben).
