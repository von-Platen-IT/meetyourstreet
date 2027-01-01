# Rückmeldung von Zoo Code

Kennung: MYS-12-14
Status: FERTIG

## Auftrag

WP-12-14 · Reichweite wird echt: `beitrag.kreis` statt bloßem Etikett

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).
Die Entscheidung dazu steht in `docs/entscheidungen.md` als E-MYS-158.

## Befund

- `konto_voreinstellung.empfaengerkreis` (`db/mys-schema.sql` Z. 682) war nur ein Etikett: `beitrag` (Z. 256–300) hatte keine Spalte dafür, und keine Abfrage filterte danach.
- Ein Beitrag ist über seine Adresse für jeden lesbar, auch für Gäste (`src/Mys.Web/BeitragEndpunkte.cs` Z. 93–95, `EinzelbeitragAsync`). Das bleibt so; kein Zugriffsschutz gebaut.
- `src/Mys.Data/BeitragRepository.cs` filterte in Liste und Suche nur nach `ort_id`, Zustand, Art und Zeit; die Suche `/suche` liegt in `src/Mys.Web/BeitragEndpunkte.cs` Z. 89–91.

## Umsetzung

- **Schema:** `beitrag.kreis text NOT NULL DEFAULT 'nachbarschaft' CHECK (kreis IN ('heimatort', 'nachbarschaft'))` (`db/mys-schema.sql` Z. 261). Keine neue Tabelle.
- **Herkunft:** `BeitragRepository.SichernAsync` übernimmt `kreis` aus `konto_voreinstellung.empfaengerkreis` des Verfassers (`KreisAusVoreinstellungAsync`, Z. 96/168/178); fehlt die Voreinstellung, gilt `nachbarschaft`. `BeitragEintrag.Kreis` ergänzt.
- **Filter im Dienst:** `PinnwandAsync` (beide Abfragen) und `SucheAsync` filtern serverseitig: angemeldetes Konto in fremdem Ort nur `nachbarschaft`; eigener Heimatort beide; Gäste und Konten ohne `ort_id` ungefiltert. Kommentar an der Abfrage (Z. 494/540/618) nennt die Grenze „kein Zugriffsschutz, Adresse bleibt offen".
- **Antwort:** `kreis` in `BeitragAnlegenAntwort` und `BeitragAntwortAntwort` (`src/Mys.Web/BeitragEndpunkte.cs`), kein Pflichtfeld in der Anfrage.
- **Oberfläche:** `schreiben.html` zeigt über dem Absende-Knopf „Öffentlich — mit der Adresse auch außerhalb lesbar."; „Empfängerkreis" heißt in `schreiben.html` und `konto.html` „Reichweite" mit dem erklärenden Zusatz. `sw.js` Fassung `v15`.
- **Prüffälle:** neue Datei `tests/Mys.Tests/ReichweiteTests.cs` mit vier Fällen (Spalte/Default, Übernahme `heimatort`, Filter in Liste und Suche, Offenheit als Gast über `by-url`). Fassung `V14` → `V15` in `OberflaecheTests.cs`, `VerlaufOberflaecheTests.cs`, `KontoVoreinstellungenOberflaecheTests.cs`; Textprüfungen in `OberflaecheTests.cs` und Spaltenliste in `BeitragTests.cs` mitgezogen.
- **Doku:** `datastructure.md` neuer § 55 „Reichweite eines Beitrags" und § 56 (Fassung 0.15); `uistructure.md` A6/A4 und UI-02 (Fassung 0.36); `README.md` § 1.8 Paketliste um `12-14` (Fassung 0.20); `docs/01-mys-schnittstelle.md` um `kreis` (Fassung 0.28).

## Prüfungen

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit eigener frischer Prüfdatenbank (`mys_test_…`, Port 5435): **458 gesamt, 0 fehlgeschlagen, 458 erfolgreich, 0 übersprungen** (Ausgangslage 454 + 4 neue Fälle).
- `grep`-Belege: Spalte `db/mys-schema.sql:261`; Übernahme `BeitragRepository.cs:96/168/178`; Filterstelle `BeitragRepository.cs:494/540/618`; Wortwahl `konto.html:180/192`, `schreiben.html:130/133/226/238`; `FASSUNG = 'v15'` `sw.js:9`; Gegenprobe `grep -rn "v14" src/Mys.Web/wwwroot/sw.js tests/Mys.Tests/*.cs` → kein Treffer.

## Offene Punkte

- Gegenprobe `grep -rn "Empfängerkreis" src/Mys.Web/wwwroot/` findet noch zwei Treffer: `beitrag.html:157` und `gespraeche.html:176`. Beide Dateien stehen nicht in der erlaubten Dateiliste; `gespraeche.html` meint den Empfängerkreis eines Gesprächs, nicht die Reichweite eines Beitrags. Nicht geändert.
- `tests/Mys.Tests/BeitragTests.cs` musste um `kreis` in der erwarteten Spaltenliste ergänzt werden (nicht in der Dateiliste, aber für den Schema-Test nötig).
- `datastructure.md`: § 53 war bereits durch `konto_voreinstellung` belegt; der neue Abschnitt steht als § 55/56.
- `kreis` wird in den POST-Antworten (Anlegen, Antworten) mitgeliefert; die Pinnwand-/Such-/Verlauf-Antworten (`PinnwandZeile`, `BeitragVerlaufKopf`) wurden nicht geändert, weil `PinnwandAblaeufe.cs` und `BeitragVerlaufAblaeufe.cs` nicht in der Dateiliste stehen.
