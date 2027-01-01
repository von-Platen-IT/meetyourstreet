# Rueckmeldung von Zoo Code

Kennung: MYS-12-28
Status: FERTIG

## Auftrag

WP-12-28 · Die Antwort erbt die Reichweite ihres Beitrags

Der vollstaendige Auftrag steht in AUFTRAG.md (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in docs/entscheidungen.md als E-MYS-172.

## Umsetzung

- Vererbung beim Anlegen: `src/Mys.Data/BeitragAblaeufe.cs` Z. 225 (`Kreis = elternteil.Kreis,` direkt hinter `Art = elternteil.Art,`).
- Enum-Wert: `src/Mys.Data/BeitragAblaeufe.cs` Z. 15 (`ReichweiteGeerbt` als letzter Wert).
- Pruefung im Ablauf: `src/Mys.Data/BeitragAblaeufe.cs` Z. 512–515 (nach der Verfasserpruefung, vor `kreisWert`).
- Endpunktfall: `src/Mys.Web/BeitragEndpunkte.cs` Z. 505–508 (`400`, Satz „Die Reichweite einer Antwort folgt ihrem Beitrag.“).
- Doku: `docs/01-mys-schnittstelle.md` Z. 29 und 31; `datastructure.md` § 55 (Z. 1075); `uistructure.md` Z. 226; `README.md` § 1.8 (Z. 237). Keine Schema-, RWI-, `scripts/`- oder Oberflaechendatei geaendert; `sw.js` bleibt `v23`.

## Prueffaelle (7 neu)

- `tests/Mys.Tests/BeitragTests.cs` Z. 370–392 (a), Z. 394–416 (b), Z. 418–447 (c).
- `tests/Mys.Tests/BeitragBearbeitenEndpunktTests.cs` Z. 549–570 (d), Z. 572–588 (e), Z. 590–606 (f).
- `tests/Mys.Tests/BeitragAntwortTests.cs` Z. 530–546 (201 traegt geerbten `kreis`).

## Pruefung

- `dotnet build Mys.slnx -c Release`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx -c Release` in frischer Pruefdatenbank `mys_test_1228`: **531 gesamt / 0 fehlgeschlagen / 531 erfolgreich / 0 uebersprungen** (9m 45s).
- Rechnung: alte Gesamtzahl 524 + 7 neue Prueffaelle = 531.
- Fehlende Nachweise: keine.
