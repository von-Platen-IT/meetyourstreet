# Rückmeldung von Zoo Code

Kennung: MYS-12-13
Status: FERTIG

## Auftrag

WP-12-13 · „Danke" wird ein echter Knopf (lokale Rückmeldung ohne Zähler)

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-157.

## Befund

1. `src/Mys.Web/wwwroot/beitrag.html` Z. 197 trug die Attrappe
   `<button type="button" class="btn btn-outline-secondary" disabled aria-disabled="true">Danke <span class="small">(folgt)</span></button>` — bestätigt.
2. `beitrag.html` Z. 176–188 trägt „Ich helfe" bei `art === 'Gesuch'` und „Ich mache mit"/„Zusage zurücknehmen" für `zeigeMitmachen()` — UI-03 war inhaltlich gebaut, stand in § 10 aber auf `[VOR]` — bestätigt.
3. `beitrag.js`: Zustandsblock ab Z. 23, `zugesagt: false` Z. 55, `beitrittLaeuft` Z. 60; kein Zustand für „Danke" — bestätigt.
4. `sw.js` Z. 9 stand auf `v13`; `beitrag.html` und `beitrag.js` stehen in der Positivliste — bestätigt.

## Umsetzung

- `src/Mys.Web/wwwroot/beitrag.html`: nur der Danke-Knopf (Z. 197) durch den neuen Schalter ersetzt (`:class`, `x-show` nur für fremde Beiträge, `:aria-pressed`, `@click="dankeUmschalten()"`, `x-text` „Danke gesagt"/„Danke"); kein `disabled`, kein `aria-disabled`, kein `(folgt)`.
- `src/Mys.Web/wwwroot/beitrag.js`: `dankeGesagt: false,` im Zustandsblock (Z. 56) und Methode `dankeUmschalten()` direkt unter `zusageUmschalten()` (Z. 315–317); kein `fetch`, kein `localStorage`, kein `Mys.`-Aufruf.
- `src/Mys.Web/wwwroot/sw.js`: nur `var FASSUNG = 'v13';` → `'v14';` (Z. 9).
- `tests/Mys.Tests/OberflaecheTests.cs`: zwei neue Prüffälle `DankeKnopfIstBedienbarUndOhneZaehler` und `DankeOhneAblage`; Fassungsprüfung auf `v14` umgestellt und Methodenname `SwFassungIstV13` → `SwFassungIstV14`; die zwei Altprüfungen `InitiativeGruendenOberflaeche_A3` und `BeitrittOberflaeche_A3` prüften noch die alte Attrappe `Danke <span class="small">(folgt)</span>` und wurden auf `dankeUmschalten()` + `DoesNotContain("(folgt)")` umgestellt.
- `tests/Mys.Tests/VerlaufOberflaecheTests.cs` und `tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs`: Fassung auf `v14` umgestellt, Methodenname `ServiceWorkerTraegtFassungV13` → `ServiceWorkerTraegtFassungV14`.
- `uistructure.md` (Fassung 0.34 → 0.35): UI-05 und UI-03 auf `[ENT]` mit Stand-Text; UI-02 um die Prüfsummen für `MYS-12-13` ergänzt (`beitrag.html`, `beitrag.js`, `sw.js` Fassung `v14`), alte Zeilen unverändert.
- `README.md` (Fassung 0.18 → 0.19): in der Paketliste § 1.8 `12-13` „Danke" ohne Zähler (gebaut) angehängt.
- `docs/01-mys-schnittstelle.md` und `datastructure.md`: **unberührt** (kein Endpunkt, kein Feld, keine Schemaänderung).

## Prüfungen

- `dotnet build Mys.slnx`: erfolgreich, **0 Warnungen, 0 Fehler**.
- `dotnet test --solution Mys.slnx` mit eigener leerer Prüfdatenbank `mys_test_zoo4` (Container `mys-mys-db-1`, Port 5435, `MYS_TEST_CONNECTION`): **454 gesamt, 454 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (7m 32s). Ausgangslage 452, +2 neue Prüffälle.
- Zwischenlauf vor Anpassung der zwei Altprüfungen: 454 gesamt, 452 erfolgreich, 2 fehlgeschlagen (`InitiativeGruendenOberflaeche_A3`, `BeitrittOberflaeche_A3` — beide wegen der alten `(folgt)`-Erwartung); danach behoben und im Endlauf grün.
- Keine neue Tabelle → keine zusätzlichen Aufräum-Blöcke.

## Belege (grep)

- `grep -n "dankeUmschalten\|Danke gesagt\|aria-pressed" src/Mys.Web/wwwroot/beitrag.html` → Z. 201 `:aria-pressed`, Z. 202 `@click="dankeUmschalten()"`, Z. 203 `x-text="dankeGesagt ? 'Danke gesagt' : 'Danke'"`.
- `grep -n "dankeGesagt\|dankeUmschalten" src/Mys.Web/wwwroot/beitrag.js` → Z. 56 `dankeGesagt: false,`, Z. 315 `dankeUmschalten() {`, Z. 316 `this.dankeGesagt = !this.dankeGesagt;`.
- `grep -n "FASSUNG = " src/Mys.Web/wwwroot/sw.js` → Z. 9 `var FASSUNG = 'v14';`.
- `grep -n "Fassung:" README.md uistructure.md` → `README.md` Z. 3 `0.19`, `uistructure.md` Z. 3 `0.35`.
- `grep -n "| UI-03 |\|| UI-05 |" uistructure.md` → Z. 477 UI-03 `[ENT]`, Z. 479 UI-05 `[ENT]`.
- `grep -o "MYS-12-13[^|]*" uistructure.md` → UI-02-Eintrag mit `beitrag.html` `0055468657c175a815f3ddf2033a825c26c9db172bc426169afb63505148145a`, `beitrag.js` `b46b08890d573a9c637cab2a0871907c7167e4956153485a8f65dc85aa4ded0b`, `sw.js` Fassung `v14` `a77857fc2dee78786332d6374e12dc9090c8302721762a98cf8c2a41864b6063`.
- Gegenprobe 1: `grep -n "(folgt)" src/Mys.Web/wwwroot/beitrag.html` → kein Treffer.
- Gegenprobe 2: `grep -rn "v13" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → kein Treffer.
- Gegenprobe 3: `grep -n "dankeGesagt" src/Mys.Web/wwwroot/beitrag.js` → genau zwei Stellen (Z. 56 Zustand, Z. 316 Methode).

## Offene Punkte

Keine. Keine neuen `[ENT]`-Nummern erfunden; nur E-MYS-127 und E-MYS-157 zitiert.
