# Auftrag an Zoo Code

Kennung: MYS-12-20
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-20 · A11 zeigt nur Termine, die auch lesbar sind — und ein gelöschter Termin verschwindet ganz

Rolle: **eine Abfrage, ein Löschpfad, Prüffälle, Doku.** Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Migration.
Grundlage: `datastructure.md` § 29/§ 31; `uistructure.md` § 14.1; `docs/01-mys-schnittstelle.md`; `docs/entscheidungen.md` **E-MYS-164**.
`docs/entscheidungen.md`, `AUFTRAG.md` und `BERICHT.md` sind **nicht** Teil des Pakets.

### Ausgangslage (vorher lesen, im Bericht mit Zeilen belegen)
1. `TerminRepository.ListeOeffentlicherAsync` (`src/Mys.Data/TerminRepository.cs` Z. 172–187) liest
   `SELECT * FROM termin` mit `ort_id`, `sichtbarkeit = 'oeffentlich'` und dem Zeitfenster — **ohne**
   Verbindung zum Beitrag. Die Pinnwand (`BeitragRepository.PinnwandAsync`, Z. 452–500) und die Suche
   (Z. 574–625) prüfen dagegen `b.zustand = 'veroeffentlicht'`, `moderationsentscheidung = 'ausblenden'`,
   `sperre` und die Reichweite (`b.kreis = 'nachbarschaft'`, wenn der gelesene Ort nicht der Heimatort
   des Lesers ist).
2. Löschen ist weich: `BeitragRepository.LoeschenAsync` (Z. 743 ff.) setzt `zustand = 'widerrufen'`,
   `text = NULL`, `verfasser_konto_id = NULL`. Für `termin` gibt es **keinen** Löschweg
   (`grep -rn "FROM termin" src/` zeigt nur Leseabfragen; `TerminRepository` hat keine Löschmethode).
   Titel, Beschreibung, Veranstalter und Zeitraum eines gelöschten Beitrags bleiben also gespeichert
   und erscheinen weiter in A11; „Termin öffnen" führt auf einen Beitrag, den der Verlauf nicht mehr
   liefert (`BeitragRepository.VerlaufAsync` Z. 360–380 filtert `zustand = 'veroeffentlicht'`).
3. Folge: ein nie veröffentlichter (RWI-Ausfall), ausgeblendeter oder gelöschter Termin steht im
   öffentlichen Ortskalender — inhaltlich eine vorzeitige Veröffentlichung und ein Widerspruch zu
   README § 3.5 („Ein Abgleich darf keine Entwürfe veröffentlichen") sowie zur Zusage
   „gelöschte Beiträge ohne Namen und Text" (README § 7, M18/M20).

### Umsetzung
1. **Abfrage (`src/Mys.Data/TerminRepository.cs`):** `ListeOeffentlicherAsync` bekommt einen vierten
   Parameter `Guid? leserKontoId = null` (Vorgabe, damit bestehende Aufrufe weiter bauen) und liest
   künftig `FROM termin t JOIN beitrag b ON b.beitrag_id = t.beitrag_id`. Die Sichtbarkeitsbedingungen
   werden **wörtlich** aus `PinnwandAsync` übernommen (gleiche Teilausdrücke, gleiche Parameternamen
   `@LeserKontoId`): `b.zustand = 'veroeffentlicht'`, keine Moderationsentscheidung `ausblenden`,
   keine `sperre` des Lesers gegen den Verfasser, Reichweite `b.kreis = 'nachbarschaft'`, wenn
   `b.ort_id` nicht der Heimatort des Lesers ist. Nichts neu erfinden, nichts umformulieren.
2. **Aufrufstelle (`src/Mys.Web/TerminEndpunkte.cs`, `ListeAsync`):** die Kennung des angemeldeten
   Kontos mitgeben (Muster wie in `BearbeitenAsync`/`AbsagenAsync`; `SitzungFilter` liegt bereits vor
   dem Endpunkt). Der Antwortkörper bleibt unverändert.
3. **Löschpfad (`src/Mys.Data/BeitragRepository.cs`, `LoeschenAsync`):** in **derselben** Transaktion
   die `termin`-Zeile des Beitrags entfernen (`DELETE` mit `WHERE beitrag_id = @BeitragId`, vor dem
   `UPDATE beitrag`). Damit verschwindet Titel und Beschreibung des Termins mit dem Beitrag.
   `TerminAblaeufe.AnlegenAsync` (Rückfallweg Z. 62–65) bleibt unverändert; Absage und Bearbeiten
   brauchen keine Änderung.
4. **Oberfläche:** keine Änderung nötig. `termine.js`/`termine.html` bleiben unberührt, also bleibt
   `sw.js` bei `FASSUNG = 'v20'` — **nicht** ohne Grund hochzählen (E-MYS-127 gilt nur für geänderte
   gelistete Dateien).
5. **Doku:** `datastructure.md` § 31 (Leseweg: nur Termine veröffentlichter, nicht ausgeblendeter
   Beiträge; Löschen nimmt den Termin mit) und § 29 (Hinweis beim Löschpfad), `uistructure.md` § 14.1
   (A11 zeigt nur Termine lesbarer Beiträge), `docs/01-mys-schnittstelle.md` (`GET /termine` — Filter),
   `README.md` § 1.8 (Paketliste um `12-20`, Satz „Löschen nimmt den Termin mit"). Fassungen
   fortschreiben.

### Prüffälle (neue Datei `tests/Mys.Tests/TerminSichtbarkeitTests.cs`, Muster `TerminDatenhaltungTests.cs`/`TerminAbsageTests.cs`)
(a) Gelöschter Beitrag (`BeitragAblaeufe.LoeschenAsync`) → Termin fehlt in `ListeOeffentlicherAsync`
    **und** `SELECT count(*) FROM termin WHERE beitrag_id = @Id` ergibt 0 (Titel ist weg).
(b) Ausgeblendeter Beitrag (Moderation `ausblenden`) → Termin fehlt in der Liste.
(c) Unveröffentlichter Beitrag (`zustand = 'unveroeffentlicht'`) → Termin fehlt in der Liste.
(d) Reichweite: Termin eines Beitrags mit `kreis = 'heimatort'` → im fremden Ort für einen Leser mit
    anderem Heimatort **nicht** sichtbar, im eigenen Ort sichtbar.
(e) Sperre: ein Leser, der den Verfasser gesperrt hat, sieht dessen Termine nicht (Muster `sperre` in
    `PinnwandAsync`).
(f) Gegenprobe: veröffentlichter, nicht gesperrter Termin bleibt sichtbar; ein abgesagter Termin bleibt
    sichtbar. Die bestehenden Fälle in `TerminDatenhaltungTests.cs` müssen grün bleiben; Aufrufe ohne
    `leserKontoId` müssen weiter bauen und lesen.
Die neue Prüfdatei benutzt dasselbe Aufräum-Muster (`SchemaAnwendenAsync`, `DROP … CASCADE`) wie
`TerminDatenhaltungTests.cs`; eine neue Tabelle entsteht nicht, die vorhandenen Aufräum-Blöcke bleiben
unverändert.

### Abnahme
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Lauf mit eigener frischer Prüfdatenbank: **488 gesamt, 0 fehlgeschlagen** (482 + 6 neue Fälle).
- Belege im Bericht mit Zeilennummern: geänderte Abfrage, Aufrufstelle im Endpunkt, Löschzeile,
  `sw.js`-Stand (weiter `v20`), Gegenprobe `grep -rn "FROM termin" src/Mys.Data/TerminRepository.cs`.
- Kein neuer Endpunkt, keine Spalte, keine Tabelle, keine Änderung unter `src/Mys.Core/Rwi/`,
  kein RWI-Aufruf, kein `scripts/`-Eingriff.

### Grenzen
- Kein weicher Vermerk „Termin gelöscht" in A11 — das Löschen des Beitrags nimmt den Termin mit (E-MYS-164).
- Kein Papierkorb, keine Wiederherstellung gelöschter Termine.
- Keine Änderung am RWI-Widerruf (der Beitrag widerruft sein Verhältnis wie bisher).
- Keine Push-Erinnerung, keine Wiederholungstermine, kein Drag&Drop im Kalender.
