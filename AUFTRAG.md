# Auftrag an Zoo Code

Kennung: MYS-05C-05
Freigabe: BEREIT
Auto-Weiter: JA

## WP-05c · Teil 5: Öffentlicher Ortskalender — Tagesliste und Zeitraum lesen (A11, M17, M35)

Voraussetzung: WP-05c Teil 1–4 sind abgenommen. Tabelle `termin` (§29), `TerminRepository`
(Daten, inkl. `ListeOeffentlicherAsync`) und die Schreibvorgänge aus Teil 4 bestehen bereits.
Dieses Paket ergänzt den **lesenden** Vorgang der M35-Zeile: die öffentliche Tagesliste (A11) und
die Zeitraum-Abfrage (heute/Wochenende/Zeitraum) in Ortszeit. **Kein** Schreiben, **kein** SignalR,
**keine** Oberfläche, **keine** Terminwahl/Gruppe, **keine** Warnungen aus dem RWI,
**kein neues Tabellenfeld**, **keine** Änderung an `datastructure.md` und `uistructure.md`.

**Vorab — genau lesen:** `README.md` M35 und M17 (Zeile „Was läuft gerade?“); `datastructure.md` §29
(Felder; „Zeiträume und Zeitzonen“: `beginn_am < Zeitraumende` und `ende_am > Zeitraumbeginn`,
nächster Beginn zuerst) und §31 (Index `termin(ort_id, sichtbarkeit, beginn_am, termin_id)`,
Sortierung); `docs/01-mys-schnittstelle.md` §2; `uistructure.md` A11; `docs/entscheidungen.md`
E-MYS-41, E-MYS-44 (Lesevorgang hierhin vertagt) und die neue E-MYS-45; die vorhandenen Muster
`src/Mys.Web/HilfeEndpunkte.cs` (Listen-GET), `src/Mys.Data/TerminRepository.cs`,
`src/Mys.Web/TerminEndpunkte.cs`.

**Erlaubte Änderungen (nur diese Dateien):**

- `src/Mys.Web/TerminEndpunkte.cs` — den neuen Lese-Endpunkt ergänzen (statische Klasse, `Basis`,
  Gruppenfilter mit `CacheControl: no-store` bleiben). Neuer Antwort-Record `TerminListeAntwort`
  (`termine` als Liste des vorhandenen `TerminAntwort`) als `sealed record`.
- `src/Mys.Data/TerminRepository.cs` — nur falls nötig eine reine Lesemethode ergänzen;
  `ListeOeffentlicherAsync` besteht bereits und wird genutzt. Bestehende Schreibmethoden unverändert.
- `docs/01-mys-schnittstelle.md` — **eine** neue Zeile im Bereich der Terminvorgänge:
  „Öffentlicher Ortskalender (Tagesliste/Zeitraum)“ mit `GET /api/mys/v1/termine` (bestätigt,
  E-MYS-45). Sonst unverändert.
- `docs/entscheidungen.md` — **neue** Entscheidung `E-MYS-45` am Ende (Datum, Frage, Wahl, Begründung,
  verworfene Alternative) gemäß unten; zusätzlich **eine** Zeile, die die Formulierung in E-MYS-42 zur
  Transaktion richtig stellt (siehe „Korrektur“).
- `src/Mys.Data/TerminAblaeufe.cs` — **nur** den Satz im Klassenkommentar von `AnlegenAsync`, der
  „in einer Datenbanktransaktion“ behauptet, gemäß „Korrektur“ berichtigen. Keine Verhaltensänderung.
- `tests/Mys.Tests/TerminEndpunktTests.cs` — neue Fälle für den Lese-Endpunkt (je Zeile der
  Abnahmetabelle Beispiel und Gegenbeispiel).

**Der Lese-Endpunkt (genau so):**

`GET /api/mys/v1/termine?ort_id={guid}&von={JJJJ-MM-TT}&bis={JJJJ-MM-TT}&zeitzone={IANA}`
- `SitzungFilter` an diesem Endpunkt (gültige Sitzung genügt; **keine** Ortszugehörigkeit nötig).
- `ort_id` Pflicht. `von`/`bis` sind lokale Daten; fehlen **beide** → der heutige Tag in `zeitzone`.
  Nur einer gesetzt oder `bis < von` → `400`. Ungültiges `ort_id` → `400`.
- `zeitzone` optional, Standard `Europe/Berlin`; ungültig → `400` (über `TerminRegeln.IstZeitzoneGueltig`).
- Fenster in UTC über die IANA-Zeitzone (`TimeZoneInfo`): `von` 00:00 bis `bis`+1 Tag 00:00 **in
  Ortszeit**. Zurückgegeben werden öffentliche Termine, die das Fenster **überlappen**
  (`beginn_am < Fensterende` und `ende_am > Fensteranfang`) über `ListeOeffentlicherAsync`.
- Sortierung: `beginn_am` aufsteigend, dann `termin_id` aufsteigend (§29/§31).
- Antwort `200` mit `{ "termine": [ … ] }`; je Eintrag `TerminAntwort` (bereits vorhanden). Abgesagte
  Termine erscheinen mit `zustand = "abgesagt"` und `absage_grund` (M35: Absage am alten Verweis
  sichtbar). Nur `sichtbarkeit = "oeffentlich"`.
- `401` ohne Sitzung; `400` bei ungültiger Eingabe. **Kein** RWI-Aufruf, **kein** SignalR.

**E-MYS-45 (in `docs/entscheidungen.md` zu protokollieren):**

- **Frage:** Wie liest die öffentliche Tagesliste (A11/M17) die Termine des Ortskalenders (M35) — über
  eine Tages-/Zeitraum-Abfrage in Ortszeit oder über eine Momentaufnahme („jetzt“)?
- **Wahl:** `GET /api/mys/v1/termine` mit `ort_id`, lokalem `von`/`bis` (Standard: heute) und optionaler
  `zeitzone` (Standard `Europe/Berlin`); der Dienst rechnet das Fenster in UTC um und liefert
  überlappende öffentliche Termine, nächster Beginn zuerst, abgesagte inklusive (`absage_grund`). Eine
  gültige Sitzung genügt; kein RWI-Aufruf. Nur lesend.
- **Begründung:** §29 verlangt die Zeitraum-Abfrage in Ortszeit und überlappende Termine, M35 nennt
  heute/Wochenende/Zeitraum, M17 „ein heute Abend beginnender Termin erscheint bereits morgens“. Eine
  Momentaufnahme („jetzt“) erfasst einen abends beginnenden Termin morgens nicht.
- **Verworfen:** nur `now` liefern (Tagesabfrage fehlte); eine Monatsansicht (A11 will eine Tagesliste);
  die Zeitzone je Ort aus der Tabelle ableiten (§29 führt keine Orts-Zeitzone — das wäre eine
  `datastructure.md`-Änderung und gehört in ein eigenes Paket).

**Korrektur (klein, mit diesem Paket):** Der Bericht zu Teil 4 und der Klassenkommentar von
`TerminAblaeufe.AnlegenAsync` behaupten, Beitrag und Termin liefen „in einer Datenbanktransaktion“.
Tatsächlich läuft die Terminzeile über `TerminRepository.AnlegenMitTransaktionAsync`, während der
Terminbeitrag über den unveränderten `BeitragAblaeufe.AnlegenAsync` (eigene Verbindung) gesichert wird;
bei Abbruch entfernt der Code einen neu angelegten Beitrag über `BeitragAblaeufe.LoeschenAsync`, und
ein bei hartem Abbruch zurückgebliebener Terminbeitrag ohne Termin heilt über einen erneuten Aufruf mit
demselben `idempotenz_schluessel` nach (derselbe Beitrag, dann entsteht der Termin). Den Satz in
E-MYS-42 und den Klassenkommentar so richtig stellen. **Keine** Verhaltensänderung am Code.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Tagesliste | Termin am 01.07. um 16:00 Ortszeit → `GET …?ort_id=&von=2026-07-01&bis=2026-07-01` → `200`, Termin enthalten | Termin eines anderen Ortes → nicht enthalten |
| Überlappung/über Mitternacht | Termin 23:00–01:00 über die Tagesgrenze → an beiden Tagen enthalten | Termin am Folgetag → am Vortag nicht enthalten |
| Abendtermin morgens | Abendtermin des Tages → ab der Tagesliste des Morgens enthalten (Tagesfenster, nicht „jetzt“) | — |
| Sichtbarkeit | `sichtbarkeit = oeffentlich` → enthalten | `sichtbarkeit = intern` → nicht enthalten |
| Absage sichtbar | abgesagter Termin → `zustand = abgesagt`, `absage_grund` gesetzt | — |
| Sortierung | zwei Termine → nächster Beginn zuerst | gleicher Beginn → nach `termin_id` |
| Eingabe | fehlende Zeitangaben → heutiger Tag (Standard) | nur `von` gesetzt → `400`; `zeitzone = Mars/Base` → `400` |
| Zugriff | ohne Sitzung → `401` | gültige Sitzung → `200` |

**Ausgeschlossen:** kein Schreiben am Termin, kein SignalR/Hintergrunddienst, keine Terminwahl
(`terminwahl`, `thema`), keine Warnungen/`now` aus dem RWI, keine Änderung an `README.md`,
`uistructure.md`, `abbildung-rwi.md`, `datastructure.md`, `db/mys-schema.sql`, `src/Mys.Core` und an
`BeitragAblaeufe.cs`. Nur bei einer echt offenen fachlichen Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren — sonst nichts erfinden.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-db`, Port 5435). Ausgelassene Tests getrennt
melden. Bericht in `BERICHT.md` mit Kennung **MYS-05C-05**, danach Stopp.
