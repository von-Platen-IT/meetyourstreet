# Auftrag an Zoo Code

Kennung: MYS-08-01
Freigabe: BEREIT
Auto-Weiter: JA

## WP-08a · Messlauf (NFA-01, NFA-03, Nebenprobe NFA-04)

Rolle: Messung/Abnahme. WP-07 ist abgenommen (`MYS-07-01`, Pakete 0.1.0, Verbraucherprobe in der Kopie grün). README § 9 führt WP-08 als ein Paket; **dieser Auftrag ist WP-08a (Messlauf)**, das **Abnahmeprotokoll folgt als eigener Auftrag (WP-08b)**. Kein Umbau der Anwendung — nur messen, belegen, berichten.

### Ziel

Die in README § 7.1 genannten Zahlen **messen** statt behaupten:

- **NFA-01:** Pinnwand ≤ 300 ms im mys-Anteil bei **1.000 Beiträgen eines Ortes**; RWI-Aufruf ≤ 150 ms.
- **NFA-03:** erste Anzeige ≤ 1 s und ≤ 200 KB ausgeliefert (**ohne Bilder**), auf einer langsamen Leitung.
- **NFA-04** (billige Nebenprobe): kein Aufruf an einen Dritten — beim Laden der Startseite keine fremde Adresse.

### Regeln (verbindlich)

1. **Spanne statt Einzelwert.** Mindestens **5 Läufe** je Messung, den Bereich berichten (nicht den besten Einzelwert), mit dem Grund („schwankt je Lauf").
2. **Doku und Rohausgabe aus demselben Lauf.** Messskript(e) **und** vollständige Rohausgabe in `messungen/` ablegen; Skriptkopf mit Aufbau und Reproduzierbefehl. Das Skript muss beim zweiten Aufruf erneut durchlaufen (Prüfstand vorher verwerfen bzw. neu aufsetzen).
3. **Gleiche Datenmenge erzwingen.** Die getroffene Zeilenzahl mit ausgeben (1.000 veröffentlichte Beiträge des Heim-Ortes, neueste zuerst).
4. **Ehrliche Lesart** je Messung: was der Befund **nicht** stützt, plus ein Satz zur Grenze der Messung (synthetisch, kein Lasttest der fertigen Anlage — belegt die Richtung, nicht die Endwerte).
5. **Kein Schönrechnen.** Wird ein Ziel verfehlt, den Ist-Wert offen nennen und den Grund nennen; die Messung nicht passend machen.

### Prüfstand

- Eigene **Messdatenbank `mys_mess`** im vorhandenen Container `mys-mys-db-1` (Port **5435**, Benutzer `mys`, Schema aus `db/mys-schema.sql`). **Nicht** die Testdatenbank `mys_pruef` benutzen (dort laufen die Prüfungen seriell). Das Passwort bei Bedarf selbst setzen (`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '…'"`) und genau diesen Wert in der Verbindungszeichenfolge verwenden.
- Ausbau: `dotnet build Mys.slnx -c Release`; dann `src/Mys.Api` mit `MeetYourStreet:Heimatadresse=http://127.0.0.1:5080`, `ASPNETCORE_URLS=http://127.0.0.1:5080`, `ConnectionStrings:Mys` auf `mys_mess` und **ohne** `RwiAdresse` starten. Nach der Messung stoppen.
- Daten: **1.000 veröffentlichte** Beiträge desselben Ortes (Spalte `veroeffentlicht_am` gesetzt, Zustand „veröffentlicht"; bei fehlendem RWI bleibt der Beitrag in mys sichtbar, README § 3.5 / E29). Der Ort muss in `ort` stehen. Anlegen über SQL ist zulässig; es muss aus dem Skript nachvollziehbar sein.
- Messung Pinnwand: `GET /api/mys/v1/beitraege?ort_id=<Ort-Guid>` (öffentlich lesbar); Zeit je Lauf mit `curl -w`, zusätzlich die Antwortgröße.
- **RWI-Aufruf (≤ 150 ms):** nur messen, wenn eine lokale RWI-Instanz **erreichbar** ist. Der RWI-Webdienst läuft derzeit nicht (nur `rwi-postgres`). Das fremde Projekt **nicht** starten und nicht ändern. Ist er nicht erreichbar, diese Teilzahl **offen mit Grund** führen, nicht als gemessen ausgeben.
- Erste Anzeige: Bytes und Zeit der ersten Anzeige **ohne Bilder** summieren (die tatsächlich geladenen Dateien der Startseite: `index.html`, `app.css`, `app.js` und die wirklich eingebundenen Dateien unter `lib/`). Die langsame Leitung nachstellen (z. B. `curl --limit-rate 50000`) und im Bericht angeben, wie gedrosselt wurde.
- NFA-04: die ausgelieferte Startseite samt `index.html`, `app.css`, `app.js` und den eingebundenen `lib/`-Dateien nach fremden Adressen durchsuchen (`https?://` außer der eigenen Adresse; der prozentkodierte SVG-Namensraum `http%3A//www.w3.org/2000/svg` und XML-Namensräume in Bibliotheksdateien sind **kein** Fremdaufruf — als solche kennzeichnen). Ergebnis mit Fund und Nicht-Fund listen.

### Erlaubte Änderungen

Nur **neue** Dateien unter `messungen/` (Skripte, Rohausgabe, Ergebnisdokumente) sowie der Bericht in `BERICHT.md`. **Keine** Änderung an `src/`, `tests/`, `db/`, `docs/01-mys-schnittstelle.md`, `uistructure.md`, `datastructure.md`, `README.md`, an Paketversionen, an der Verbraucherkopie (`~/mys-verbraucherprobe/buergerlobby`) oder am RWI. `artifacts/` bleibt unberührt. Keine neuen Tabellen, keine Schemaänderung.

### Abnahme

- `messungen/nfa-01-pinnwand.md`, `messungen/nfa-03-erste-anzeige.md`, `messungen/nfa-04-fremde-server.md` mit je: Aufbau, Reproduzierbefehl, Rohausgabe (Spanne), Ist-Soll-Vergleich, ehrliche Lesart. Die zugehörigen Skripte liegen daneben.
- `dotnet build Mys.slnx` bleibt grün (0 Warnungen, 0 Fehler). Wird nichts außerhalb `messungen/` geändert, ist ein erneuter Testlauf nicht nötig — das im Bericht ausdrücklich so sagen; andernfalls `dotnet test --solution Mys.slnx` mit eigener Prüf-DB (Soll: 375 erfolgreich, 0 Fehler) nachreichen.
- Der RWI-Anteil von NFA-01 ist gemessen **oder** offen mit Grund.
- Keine Geheimnisse, keine echten Daten, keine fremde Betreiberadresse in den Messdateien.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
