# Rückmeldung von Zoo Code

Kennung: MYS-12-15
Status: FERTIG

## Auftrag

WP-12-15 · Reichweite sichtbar machen: `kreis` in Liste, Suche und Verlauf

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-159.

## Befund

- `beitrag.kreis` ist gebaut (`db/mys-schema.sql` Z. 261), `BeitragEintrag.Kreis` (`src/Mys.Data/BeitragEintrag.cs` Z. 11) ist gefüllt.
- `PinnwandZeile` (`src/Mys.Data/PinnwandAblaeufe.cs` Z. 9–19) und `BeitragVerlaufKopf` (`src/Mys.Data/BeitragVerlaufAblaeufe.cs` Z. 10–27) trugen `kreis` nicht.
- `beitrag.html` Z. 157 behauptete statisch „Empfängerkreis: Öffentlich für alle"; `gespraeche.html` Z. 176 sagte „Empfängerkreis".

## Umsetzung

- `PinnwandZeile` und `BeitragVerlaufKopf` tragen `[property: JsonPropertyName("kreis")] string Kreis`; gefüllt an allen drei Konstruktionsstellen (`PinnwandAblaeufe.cs` Z. 98, `BeitragEndpunkte.cs` Z. 713, `BeitragVerlaufAblaeufe.cs` Z. 134).
- `beitrag.html` Z. 157: „Reichweite: <strong x-text="kreisText()"></strong> Mit der Adresse auch außerhalb lesbar."; `beitrag.js` Z. 244 `kreisText()` (`heimatort` → „Mein Ort", sonst „Mein Ort und Nachbarorte").
- `gespraeche.html` Z. 176: „Teilnehmerkreis"; Bindung `empfaengerkreisText()` unverändert.
- `sw.js` Z. 9: `FASSUNG = 'v16'`; Fassungstests in `OberflaecheTests.cs`, `VerlaufOberflaecheTests.cs`, `KontoVoreinstellungenOberflaecheTests.cs` auf `V16`/`v16` gezogen.
- Zwei bestehende Oberflächentests prüften die alte Zeile „Öffentlich für alle" in `beitrag.html` und wurden auf „Reichweite:" + „Mit der Adresse auch außerhalb lesbar." angepasst.
- Neue Datei `tests/Mys.Tests/ReichweiteAnzeigeTests.cs` mit drei Fällen (Pinnwand, Einzelbeitrag/Verlaufskopf, Suche), Aufbau wie `ReichweiteTests.cs`, keine neue Tabelle.
- Doku: `docs/01-mys-schnittstelle.md` Fassung 0.29 (Antwortfelder `kreis` bei Pinnwand, Suche, Einzelbeitrag/Verlauf), `datastructure.md` Fassung 0.16 (§ 55/56), `uistructure.md` Fassung 0.37 (A4/A8, UI-02 Prüfsummen), `README.md` Fassung 0.21 (§ 1.8 Paketliste 12-15).

## Prüfungen

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit frischer Prüfdatenbank `mys_test_1215` (Port 5435): **461 gesamt, 0 fehlgeschlagen, 0 übersprungen** (Ausgangslage 458 + 3 neue Fälle).
- `grep`-Belege: `kreis` in `PinnwandZeile` (Z. 20) und `BeitragVerlaufKopf` (Z. 28); Konstruktionsstellen `eintrag.Kreis`/`kopf.Kreis` in `PinnwandAblaeufe.cs:98`, `BeitragVerlaufAblaeufe.cs:134`, `BeitragEndpunkte.cs:713`; `FASSUNG = 'v16'` in `sw.js:9`; Gegenprobe `v15` in `sw.js`/`tests/Mys.Tests/*.cs` → kein Treffer; `Empfängerkreis` in `wwwroot/` → kein Treffer; `kreisText` in `beitrag.js:244` → Treffer.
- Prüfsummen (sha256sum): `beitrag.html` `efc613d97d3ea88a3d7cec4682988c1aedda82e2e49510298c2744651b87bdbd`, `beitrag.js` `1efaab9fb2a52d776c803917c859f39681eb8c793c991d6401756a3a01525abd`, `gespraeche.html` `0449a2898c405b22cafcd9dab7000a87a88800c4c76eb31d8af7a02636699d74`, `sw.js` `04423239849c1195971c74c8fb346d27650badd723eefd1224308cb58d4edb62`.

## Offene Punkte

Keine.
