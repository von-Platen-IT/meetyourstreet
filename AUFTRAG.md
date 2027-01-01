# Auftrag an Zoo Code

Kennung: MYS-13-05
Freigabe: BEREIT
Auto-Weiter: JA

## WP-13-05 · Relevanzsortierung, Lesungszählung im Betrieb, Filter und Stichwortsuche auf A14

Rolle: **Code (Dienst, Oberfläche, Prüfungen, Doku).** Keine Änderung an `~/webprojects/rwi`; kein
RWI-Auftrag nötig (der Vertrag 2.5 steht, `verbindungen` ist seit `RWI-12-2` im Knotenabruf).
**Eine neue Tabelle** (`konto_verbundenheit`) — keine zweite. Kein neues NuGet-Paket, keine neue
Bibliothek, keine KI, keine Gruppen, keine Kontakte, keine Karten, keine Änderung an A2 (`app.js`)
oder an `person.html` (A13 bleibt chronologisch).
Keine Rückfrage an den Betreiber; wo der Auftrag eine Lücke lässt, selbst entscheiden und im Bericht
als `[ENT]` mit Begründung nennen.
Grundlage: `uistructure.md` § 21 / A14, `datastructure.md` § 59, E-MYS-180/181/192, Bernds Papier
„Sichtbarkeit der Beiträge“.

**Ausgangslage (belegt, nicht neu zu bauen):**
`POST /api/mys/v1/beitraege/{beitrag_id}/lesung` steht seit `MYS-13-02`
(`src/Mys.Web/BeitragEndpunkte.cs:140`); `GET /api/mys/v1/beitraege` kann bereits `ort_id`, `art`
(mehrfach), `von`, `bis`, `limit` und das Keyset (`PinnwandAsync`, `src/Mys.Web/BeitragEndpunkte.cs:585`)
und sortiert heute `veroeffentlicht_am DESC`. `ort.html`/`ort.js` zeigen die Liste neueste zuerst,
ohne Relevanz-Satz, ohne Filter, ohne Stichwortsuche. **Die Oberfläche ruft den Lesungsendpunkt
nirgends auf** (`grep -rn "lesung" src/Mys.Web/wwwroot/*.js` → kein Treffer); genau das schließt
dieses Paket.

## Teil A · Dienst

1. **`ordnung` an `GET /api/mys/v1/beitraege`:** Werte `neu` (Vorgabe, bisheriges Verhalten mit
   Keyset) und `relevanz`. Jeder andere Wert → `400` `eingabe`.
2. **Reihenfolge bei `ordnung=relevanz`** in der SQL-Abfrage, vier Stufen nach E-MYS-181:
   (1) Beiträge der letzten 24 Stunden (`veroeffentlicht_am >= jetzt - interval '24 hours'`, als
   erstes Sortierfeld absteigend), (2) `lesungen` absteigend, (3) Verbundenheit des Verfassers
   absteigend, (4) `veroeffentlicht_am` absteigend, zuletzt `beitrag_id` absteigend. Keine
   Zufallskomponente, kein `random()`, keine Gewichtung.
3. **Seiten statt Keyset:** `ordnung=relevanz` nutzt `seite` (0-basiert, `0`…`200`, Vorgabe `0`) und
   überliest `limit` wie bisher (1–50, Vorgabe 20). `vor_veroeffentlicht_am`/`vor_beitrag_id`
   zusammen mit `ordnung=relevanz` → `400`; `seite` zusammen mit `ordnung=neu` → `400`.
   Die Antwort trägt zusätzlich `seite` (Zahl) und `hatMehr` (Wahrheitswert) — **additive** Felder,
   `beitraege` und `vor` bleiben; bei `relevanz` ist `vor` `null`.
4. **Neue Tabelle `konto_verbundenheit`** in `db/mys-schema.sql` (im Abschnitt der 13-02-Tabellen,
   mit `IF NOT EXISTS` wie die Nachbarn):
   `konto_id uuid PRIMARY KEY REFERENCES konto(konto_id) ON DELETE CASCADE`,
   `verbindungen integer NOT NULL DEFAULT 0 CHECK (verbindungen >= 0)`,
   `stand_am timestamptz NOT NULL`. Keine Zählspalte am Beitrag, kein zweiter Wert.
   Das ist ein **Spiegel** des abgeleiteten RWI-Werts, keine eigene Wahrheit (`datastructure.md` § 59).
5. **Frischhalten des Spiegels:** bei einer Relevanz-Anfrage die Verfasser der **ersten Seite**
   (höchstens 20 verschiedene) einmal je Anfrage nachschlagen und das Ergebnis in die Tabelle
   schreiben (Upsert auf `konto_id`, `stand_am = jetzt`).
   - Aufruf: `GET {RwiAdresse}/api/v1/rwi/{guid}` mit der Kopfzeile `X-Rwi-Schluessel` (Schlüssel
     wie in `src/Mys.Web/Rwi/HttpRwiVerhaeltnisse.cs`), Kennung aus `KnotenKennung.Konto(kontoId)`.
   - Neue Methode `Task<RwiKnotenStand> KnotenLesenAsync(Guid kennung, CancellationToken)` in
     **`IRwiVerhaeltnisse`** (nicht in `IRwiZugriff`: dessen vier neue Methoden trafen damals 92
     Fundstellen in 15 Prüfdateien — dieselbe Falle nicht wieder aufmachen). Ergebnisart
     `RwiKnotenStand(RwiKnotenStandArt Art, int Verbindungen)` mit `Gefunden` | `NichtGefunden` |
     `Ausfall`; HTTP-Umsetzung in `src/Mys.Web/Rwi/HttpRwiVerhaeltnisse.cs`.
   - Grenzen: 1 s Zeitgrenze je Abruf, höchstens 20 Abrufe je Anfrage, keine Wiederholungsschleife.
     Ausfall, `401`, `403`, `404`, fremde oder unlesbare Antwort ⇒ der gespeicherte Wert bleibt
     (Vorgabe `0`), der Leser bekommt **keinen** Fehler, keine Ausnahme, kein 500; die Sortierung
     läuft mit `LEFT JOIN konto_verbundenheit` und `COALESCE(verbindungen, 0)` weiter.
   - Der Abruf ist rein lesend und überträgt keine Inhalte (nur die Knotenkennung).
6. **Lesung**: der Dienst bleibt unverändert; gezählt wird beim Öffnen der Beitragsseite (Teil B).

## Teil B · Oberfläche A14 (`ort.html`, `ort.js`)

7. **Relevanz-Satz** als sichtbarer Text über der Liste, wörtlich:
   „Zuerst, was in den letzten 24 Stunden kam. Danach die meistgelesenen Beiträge, dann die von gut
   vernetzten Nachbarn, dann die neuesten." (ein Satz, kein Zähler, keine Zahl).
8. **Liste** über `ordnung=relevanz`; „Weitere laden" erhöht `seite` um 1 (kein Keyset) und hört bei
   `hatMehr = false` auf; ein Filterwechsel setzt `seite` auf 0. Die Zeilendarstellung bleibt wie in
   `MYS-13-04` (Art-Abzeichen, Zeit, Anzeigename als Verweis, Textanfang, Kennzeichnung
   „Nur auf dem Ortstreffpunkt").
9. **Filterpanel wie A2** mit denselben sichtbaren Beschriftungen: „Zeitachse" (Alle Zeiträume,
   Heute, Letzte 7 Tage, Zeitraum mit „Von"/„Bis", Älter) und „Art" (Mehrfachauswahl, Beschriftung
   über `artLabel`). Sie wirken über die **vorhandenen** Parameter `art`, `von`, `bis` von
   `GET /api/mys/v1/beitraege`; jede Änderung lädt die erste Seite neu.
10. **Stichwortsuche wie A2**: „Stichwort", Knopf „Suchen", Knopf „Filter zurücksetzen"; Aufruf
    `GET /api/mys/v1/suche?q=…&ort_id=…` mit demselben `von`/`bis` aus der Zeitachse; Treffer in
    derselben Zeilendarstellung; Zustände „Suche läuft …", Fehlersatz mit Code, leerer Satz.
11. **Lesung zählt beim Öffnen der Beitragsseite:** in `beitrag.js` nach erfolgreichem Laden des
    Beitrags, nur wenn `konto` vorhanden und der Beitrag **nicht** der eigene ist
    (`verfasser_konto_id` ≠ `konto.konto_id`), genau ein
    `POST /api/mys/v1/beitraege/{beitrag_id}/lesung` je Seitenaufruf, ohne Rückmeldung; `401`, `404`
    und Netzfehler still verwerfen. **In Listen wird nicht gezählt** (kein Aufruf in `app.js`,
    `ort.js`, `thema.js`, `person.js`).
12. `sw.js`: `FASSUNG` `v28` → `v29`.

## Teil C · Prüfungen und Doku

13. Neue Prüfdatei `tests/Mys.Tests/RelevanzTests.cs` mit mindestens diesen Fällen:
    (a) die vier Stufen in der richtigen Reihenfolge — vier Beiträge, die sich genau in **einer**
    Stufe unterscheiden (24-Stunden-Grenze gegen Lesungen: ein älterer Beitrag mit vielen Lesungen
    steht hinter einem frischen mit null); (b) Seiten über `seite` ohne Doppel und ohne Lücke, letzte
    Seite `hatMehr = false`; (c) `vor_*` + `ordnung=relevanz` → `400` und `seite` + `ordnung=neu` →
    `400`, unbekannte `ordnung` → `400`; (d) Ausfall der RWI-Naht ⇒ `200`, Sortierung mit
    gespeichertem Wert `0`; (e) `konto_verbundenheit` wird bei Erfolg geschrieben und beim zweiten
    Abruf überschrieben (Upsert, keine zweite Zeile); (f) Ausblendung und Sperre gelten auch bei
    `ordnung=relevanz`; (g) `art`- und `von`/`bis`-Filter zusammen mit `ordnung=relevanz`.
14. Oberflächenprüfung in `tests/Mys.Tests/OberflaecheTests.cs`: `ort.html` enthält den Relevanz-Satz
    wörtlich, die Beschriftungen „Zeitachse", „Art", „Stichwort"; `beitrag.js` enthält den
    Lesungsaufruf; `v29`. `EigenePfade` und `PwaOfflineTests` wie in `MYS-13-04` nachziehen.
15. **Aufräum-Blöcke:** die neue Tabelle `konto_verbundenheit` in **jeden** Aufräum-Block
    (`DROP … CASCADE`) der Testdateien aufnehmen; die Liste ist dupliziert, die Tests laufen seriell
    in einer Prüf-DB. Selbstprüfung im Bericht nennen:
    `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` vorher **59**, nachher
    **60**, und `grep -l "DROP[[:space:]]*TABLE IF EXISTS.*konto_verbundenheit" tests/Mys.Tests/*.cs | wc -l`
    = **60**.
16. Doku (jede Datei mit eigener Fassungsnummer +0.01 und Änderungsprotokoll-Eintrag):
    - `uistructure.md` A14: Relevanz-Satz und Filter ohne `[VOR]`, „Umgesetzt in `MYS-13-05`",
      Abnahmepunkte 21.4 und Gegenprobe 21.5.1 (doppelte Lesung) ohne `[VOR]`; Satz „Die Liste
      sortiert bis `13-05` neueste zuerst" streichen; Filterpunkt 21.2.4 auf die gebauten
      Beschriftungen ziehen.
    - `datastructure.md` § 59: neue Tabelle `konto_verbundenheit` als eigener Unterabschnitt
      (Spalten, Herkunft „Spiegel aus `verbindungen` des RWI-Knotens, höchstens 20 Abrufe je
      Relevanzseite, Ausfall ⇒ gespeicherter Wert"), Verweis bei 59.3 (Lesung) auf den Auslöser
      „Öffnen der Beitragsseite".
    - `docs/01-mys-schnittstelle.md`: Vorgang „Relevanzliste" (`ordnung`, `seite`, `hatMehr`,
      `400`-Fälle, ein lesender RWI-Abruf je Verfasser der ersten Seite, Ausfall unschädlich) und
      beim Lesungsvorgang der Satz, wer ihn auslöst.
    - `README.md`: Paketliste (§§ 1.8, 7.3) `13-05` als gebaut, Änderungsprotokoll.

## Abnahme

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- Voller Prüflauf gegen eine **frische eigene** Prüfdatenbank (`mys_test_h<HHMM>`, Port 5435,
  Passwort per `ALTER USER` aus `~/.mys-db-pw`, kein `DROP DATABASE`): grün, Vorher-Zahl **571**.
- Bericht nennt: neue Prüfungen, Aufräum-Blöcke vorher/nachher, Belegzeilen für die drei
  Kernstellen (Relevanz-SQL, RWI-Knotenabruf, Lesungsaufruf in `beitrag.js`), und dass
  `~/webprojects/rwi` unberührt blieb.

**Nicht Teil des Pakets:** Gruppen (`13-06`), Kontakte/Blockierung im RWI (`13-07`), RWI-Nachzug und
Radius-Einstellung (`13-08`), Karten, Medien, KI-Hashtags, Änderungen an A2 oder A13, Nachbesserung
der E-MYS-Doppelnummern.
