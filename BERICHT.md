# Rückmeldung von Zoo Code

Kennung: MYS-12-27
Status: FERTIG

## Auftrag

WP-12-27 · Reichweite nachträglich ändern — der Kreis im Bearbeiten-Formular

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-171.

## Ergebnis

### Ausgangslage (belegt)
- Der Kreis ist beim Anlegen echt: `BeitragRepository.HerkunftKreisAsync` Z. 168–181 liest `konto_voreinstellung.empfaengerkreis`, `AnlegenAsync` schreibt `kreis` im `INSERT` Z. 148, die Lesewege filtern in `BeitragRepository` Z. 498/544/622 und `TerminRepository` Z. 206.
- Das Bearbeiten-Formular (`beitrag.html` Z. 314 ff.) änderte Text, Art, Ort und Zeit, nicht den Kreis.
- Muster für optionale Felder: `BeitragEndpunkte.BearbeitenAsync` Z. 340–450 (`JsonElement`, `ValueKind != Undefined` = gesetzt).

### Umsetzung
- **Anfragefeld:** `BeitragBearbeitenAnfrage` trägt als letztes Feld `[property: JsonPropertyName("kreis")] JsonElement Kreis` — `src/Mys.Web/BeitragEndpunkte.cs` Z. 47.
- **Endpunktprüfung:** `kreisGesetzt` Z. 453, Prüfung auf Text `heimatort`/`nachbarschaft` Z. 455–473, `400` mit „kreis muss heimatort oder nachbarschaft sein." (auch `null`/`""`/ungültig); fehlt das Feld, geht `null` an den Ablauf (Z. 475–487).
- **Ablauf:** `BeitragAblaeufe.BearbeitenAsync` neuer Parameter `string? kreis = null` Z. 482, `kreisWert = kreis ?? beitrag.Kreis` Z. 517, Idempotenzvergleich um `beitrag.Kreis == kreisWert` Z. 532, Durchreichen an das Repository Z. 541.
- **Ablage:** `BeitragRepository.BearbeitenAsync` neuer Parameter `string? kreis = null` Z. 825, im `UPDATE` die Zeile `kreis = COALESCE(@Kreis, kreis),` Z. 837; `bearbeitet_am`/`zuletzt_geaendert_am`, `verfasser_konto_id` und Ausschluss `widerrufen`/`geloescht` unverändert. Kein RWI-Aufruf, `rwi_kennung` bleibt.
- **Oberfläche A3:** `beitrag.html` Z. 336–348 Feld „Reichweite" mit zwei Auswahlknöpfen „Mein Ort" (`heimatort`) und „Nachbarschaft" (`nachbarschaft`), `x-model="bearbeitenKreis"` (Z. 340/343), darunter die ehrliche Zeile „Öffentlich — mit der Adresse auch außerhalb lesbar." (Z. 347). `beitrag.js`: Zustand `bearbeitenKreis: 'nachbarschaft'` Z. 77, Vorbelegung aus `beitrag.kreis` in `bearbeitenOeffnen()` Z. 975, PATCH-Körper `kreis: this.bearbeitenKreis` Z. 1018. Nach `200` lädt `verlaufLaden(true)` neu (Z. 1029), der Reichweite-Text (Z. 165, `kreisText()` Z. 257) zeigt danach den neuen Wert.
- **Service Worker:** `src/Mys.Web/wwwroot/sw.js` Z. 9 `var FASSUNG = 'v23';` (`beitrag.js` steht in der Positivliste, `beitrag.html` bleibt draußen).
- **Doku:** `docs/01-mys-schnittstelle.md` Z. 29 (Feldliste um `kreis` ergänzt), `uistructure.md` Z. 226 (Feld „Reichweite" und ehrliche Zeile) und UI-02 Z. 478 (Prüfsummen `beitrag.html`/`beitrag.js`, `sw.js` Fassung `v23`), `datastructure.md` § 55 (Bearbeiten-Schreibweg `kreis`), `README.md` § 1.8 (Paket 12-27 als gebaut).

### Prüfsummen der geänderten Oberflächendateien
- `beitrag.html` `1ecdb7b47c5a28e6347a624224d4393b17c5a70a6eafd0276ca7d60ed1a62e93`
- `beitrag.js` `915b98786516575e343178756493b11ce0d2298c1ad3fbd48a4847c81a458470`
- `sw.js` `d54791f0c6934b3a933087e5c71932547987f0ff4a81b435d8dc1677e7efe6be`

### Neue Prüffälle (5)
- `tests/Mys.Tests/BeitragBearbeitenEndpunktTests.cs`: `Bearbeiten_kreis_aendern_200_und_ohne_kreis_unveraendert` (a+b), `Bearbeiten_kreis_ungueltig_400_und_fremder_403_kreis_bleibt` (c+d) — 2 Fälle.
- `tests/Mys.Tests/BeitragTests.cs`: `Bearbeiten_kreis_null_laesst_Spalte_unveraendert_heimatort_setzt_sie`, `Ablauf_Bearbeiten_reicht_kreis_durch` — 2 Fälle.
- `tests/Mys.Tests/OberflaecheTests.cs`: `BeitragBearbeitenFormularHatReichweiteUndSkriptSendetKreis` — 1 Fall; die bestehenden `v22`-Erwartungen auf `v23` angepasst (`OberflaecheTests.cs` 3×, `VerlaufOberflaecheTests.cs` 1×, `KontoVoreinstellungenOberflaecheTests.cs` 1×).

## Prüfung

- `dotnet build Mys.slnx -c Release`: **0 Warnungen, 0 Fehler**.
- Voller Lauf `dotnet test --solution Mys.slnx -c Release` in eigener, frischer Prüfdatenbank `mys_test_1227` (Container `mys-mys-db-1`, Port 5435): **524 gesamt, 524 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (9m 29s).
- Rechnung: alte Gesamtzahl 519 + 5 neue Prüffälle = 524.
- Nicht im Paket: keine Änderungen unter `src/Mys.Core/Rwi/`, an `db/mys-schema.sql`, an `scripts/`, an `docs/entscheidungen.md`, an `AUFTRAG.md`.
