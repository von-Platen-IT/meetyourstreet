# MeetYourStreet · uistructure.md

**Fassung:** 0.52 · **Stand:** 01.01.2027 · **Rolle:** Oberfläche · **Rang:** höchster Rang für die Oberfläche (README § 5.1, U0)

**Geltungsbereich:** WP-00c und WP-03 (Teil 4). Verbindliche Grundlage der Oberfläche für Stufe 1. A1–A11 als knappe Übersicht mit Zuordnung zu M43–M48; **A1, A2, A3, A4, A6, A8, A9, A10 und A11 im Detail**. Keine Vorlagen, keine Skripte, keine Programmierung, keine erfundenen Prüfsummen.

**Leitbild Stufe 2 (E-MYS-144):** Die Stufe-1-Abschnitte gelten bis zur Umsetzung der Stufe-2-Pakete (12-01 … 12-05) weiter. Zielbild-Abschnitte sind mit `[VOR]`/`[ENT]` markiert: **A12 „Für dich"** (§ 19), das **A4-Zielbild „Eingabe wie ein Chat-Client"** (§ 12.9) und die **A6-Voreinstellungen** (§ 7.9). Die Wortwahl der Oberfläche steht in § 1.

**Quellen:** README §§ 1.5, 3.8–3.9, 6, 7.2; VORAB-PLAN.md WP-00c; AGENTS.md U0. **Regel U0:** Jede Änderung an der Oberfläche beginnt hier — vor Vorlage, Stil und Verhalten.

## 1. Grundsätze und Grenzen

- **Mobiltelefon zuerst.** Schmale Bildschirme ab 320 CSS-Pixeln sind der Ausgangspunkt; der Rechner ergänzt, nicht umgekehrt.
- **Einfach, freundlich, gut lesbar.** Einfache deutsche Beschriftungen (U6, P6). Keine Fachsprache in der Oberfläche.
- **Bootstrap und Alpine.js**, örtlich unter `lib/` (U7). Keine neuen Abhängigkeiten, keine fremden Server (P5, NFA-04). Die Oberfläche wird als **statische Dateien** aus `src/Mys.Web/wwwroot/` ausgeliefert (E-MYS-58); Fassung und Prüfsumme stehen in § 10 (UI-02).
- **Nur Bootstrap-Klassen und Bausteine aus dieser Datei** (U1). Keine eigenen Farbwerte oder Stilangaben in Vorlagen.
- **Keine Fachlogik im Browser** (U2). Der Browser zeigt und schickt; Regeln und Rechte prüft der Dienst.
- **Kein Dokumentenmodell, keine Nutzertexte als Auszeichnung** (U3). Alpine-Bindung statt eingefügtes HTML.
- **Vier Zustände je Ansicht:** leer, lädt, Fehler, gefüllt (U4).
- **Hell und Dunkel** über das Bootstrap-Thema; Wahl bleibt erhalten (U5).
- **Kein sozialer Druck:** keine Lesebestätigung, kein „schreibt gerade“, kein „zuletzt online“, keine Zahl, die drängt (U8, P5).
- **Ohne Maus bedienbar:** Grundschrift ≥ 16 px, Ziele ≥ 44 px, Kontrast WCAG AA, Fokus sichtbar, nichts nur bei Mausberührung sichtbar (U9).

### 1.1 Wörterliste der Oberfläche `[ENT]`

| Stufe-2-Wort | Bedeutung | Stufe-1-Wort (abgelöst) |
|---|---|---|
| **Beitrag** | öffentlich sichtbarer Inhalt | „Aushang" |
| **Nachricht** | geschlossener Inhalt (nur Empfängerkreis) | — |
| **Unterhaltung** | Chat-Verlauf | — |
| **Nachbarschaft** / **Neuigkeiten** | Bereichsnamen (bleiben) | — |
| **Treffpunkt** | jede Seite, auf der Einträge stehen | „Pinnwand" (gestrichen) |
| **persönlicher Treffpunkt** | Beiträge eines Kontos (`/person/<konto-kennung>`) | — |
| **Ortstreffpunkt** | Beiträge eines Ortes | „Pinnwand" (gestrichen) |
| **Thementreffpunkt** | Beiträge zu einem Hashtag (`/thema/<tag>`) | — |
| **Gruppentreffpunkt** | Beiträge einer Gruppe | — |
| **Verlautbarung** | Beitrag nur auf dem Ortstreffpunkt (`treffpunktart = nur_ort`) | — |
| **Hashtag** | `#wort` im Text, normiert, höchstens fünf je Beitrag | — |
| **Lesung** | einmaliges Öffnen eines Beitrags durch ein angemeldetes Konto | — |
| **Relevanz** | feste, für alle gleiche Reihenfolge des Ortstreffpunkts | — |

Tabellennamen und Schnittstelle bleiben unverändert (`beitrag`). Die Wörterliste gilt für die Oberfläche; sie ändert keine Endpunkte oder Feldnamen.
Umgesetzt in der Oberfläche mit `MYS-12-05` (31.12.2026); geprüft durch `WortwahlTests`. **„Pinnwand" ist gestrichen** (E-MYS-179, 01.01.2027); „Aushang" bleibt Altbegriff (nur in Erklärungen „früher Aushang/Pinnwand").

## 2. Gemeinsamer Aufbau

### 2.1 Fünf Bereiche nach README § 6.3

| Bereich | Was ich dort tun kann | Einstieg |
|---|---|---|
| **Meine Nachbarschaft** | Neuigkeiten lesen, fragen, warnen, Ort wechseln | A2, Startseite |
| **Nachbarschaftshilfe** | „Ich suche“ oder „Ich biete“ wählen; offene Gesuche zuerst | A2 mit Filter (gebaut mit `MYS-12-11`), kein zweiter Bestand |
| **Gemeinsam aktiv** | „Wer hat Lust auf …?“ veröffentlichen, Initiativen entdecken oder fortsetzen | A2 mit Filter (gebaut mit `MYS-12-11`), A10 |
| **Veranstaltungen** | Heute, Wochenende oder Zeitraum wählen; kostenlose Angebote finden | A11, `/termine.html` |
| **Gespräche** | Anfragen beantworten und Absprachen wiederfinden | A8, `/gespraeche.html` |

Der gewählte Ort bleibt beim Wechsel zwischen den öffentlichen Bereichen erhalten. Gespräche gehören zum Konto. Ein gemeinsamer Knopf **„Schreiben“** öffnet A4 mit passender Vorauswahl.

Die Bereichsleiste ist der einzige Einstieg: ‚Nachbarschaftshilfe‘ setzt die Arten Gesuch, Biete und Verschenke vor, ‚Gemeinsam aktiv‘ Frage und Termin; ‚nicht bestimmt‘ bleibt in ‚Für dich‘ (`[ENT]` E-MYS-155).

### 2.2 Ortswechsel und Rückkehr

- Der Ort steht sichtbar im Kopf („Meine Nachbarschaft: Orsbeck“).
- Der Wechsel gelingt über die Ortssuche (PLZ oder Ortsname) und über „Orte in der Nähe“ (M10, M11).
- Der Rückweg zum eigenen Ort gelingt in **einem** Griff.
- In einem fremden Ort ist deutlich sichtbar, dass es nicht der eigene Ort ist („Du schaust in Wassenberg hinein“).
- Der gewählte Ort bleibt beim Wechsel zwischen den öffentlichen Bereichen erhalten; Gespräche sind kontobezogen.

### 2.3 Schreiben und sichtbarer Empfängerkreis

- Vor dem Senden steht ausdrücklich **„Öffentlich für alle“**, **„Nur für Mitglieder“** oder der **Name des Gegenübers**.
- Beim Wechsel des Empfängerkreises wird **kein fremder Text** übernommen.
- Je Aushang steht neben „Antworten“ nur **eine** passende Hauptaktion, etwa „Ich helfe“ oder „Ich mache mit“.
- „Weiterempfehlen“ kopiert nur den öffentlichen Verweis. „Ich weiß etwas dazu“ öffnet eine Antwort. „Danke“ bleibt eine persönliche Rückmeldung ohne öffentlichen Zähler.
- Öffentliche Antwort, Zusage, Beitritt und privater Kontakt sind klar getrennt (siehe A3).

### 2.4 Angemeldete Nachbarn und Gäste

- **Gast:** liest öffentliche Aushänge, Einladungen, Termine und Ergebnisse; kein Konto, keine Installation nötig.
- **Nachbar:** Konto mit bestätigter Ortszugehörigkeit; darf schreiben, antworten, mitmachen, Kontakt anfragen; private Gespräche nur nach Zustimmung.
- **Kein Zwang:** Beim Öffnen eines öffentlichen Verweises wird weder ein Konto noch eine Installation verlangt.
- **Rechte:** Der Dienst prüft bei jedem Zugriff (V4). Eine Echtzeitverbindung ist kein Zugriffsrecht.

### 2.5 Drei Störungen getrennt behandeln

| Störung | Anzeige | Verhalten |
|---|---|---|
| **RWI-Ausfall** | Hinweis im Kopf („Der Finder ist gerade nicht erreichbar“) | Bekannte Ortsbeiträge bleiben über die mys-Datenbank lesbar; keine vollständige Umkreissuche vortäuschen; RWI-Ausfall ist weder SignalR- noch Netzausfall (M01). |
| **Unterbrochene Echtzeit** | Ruhiger Status („Neue Hinweise kommen gerade nicht an“) | Anwendung bleibt bedienbar; REST bleibt maßgeblich; Wiederanschluss mit wachsenden Abständen; Abgleich nach Wiederkehr (M44). |
| **Fehlendes Netz** | Neutrale Ersatzseite nur bei echtem Netzfehler, mit „Erneut versuchen“ | Kein Versand und keine Warteschlange ohne Netz; keine privaten Speicherreste; Serverfehler bleiben erkennbar (M47). |

## 3. A1–A11: Übersicht und Zuordnung M43–M48

| Ansicht | Zweck | Stufe | Wichtige M-Anforderungen | M43–M48 |
|---|---|---|---|---|
| **A1 Ankommen** | Anmelden, Konto anlegen, bestätigen (Detail in § 6) | 1 | M02–M04, M27 | M46 (Installation), M48 (Fremdeinbau) |
| **A2 Meine Nachbarschaft** | Ortstreffpunkt des Heim-Ortes, Filter nach Art, Stichwortsuche, Orte in der Nähe | 1 | M01, M05, M10–M13, M16, M18, M19, M32, M34, M43, M44 | M43, M44, M45, M46, M47, M48 |
| **A3 Beitrag** | ein Aushang mit Antworten, feste Adresse zum Teilen | 1 | M06–M09, M16, M23, M25, M32–M34, M43–M45 | M43, M44, M45, M46, M47, M48 |
| **A4 Aushang schreiben** | Text, Art, Ort — drei Angaben, mehr nicht; Vorlage „Wer hat Lust auf …?“ (M38) (Detail in § 12) | 1 | M06, M16, M27, M38 | M48 |
| **A5 Fremder Ort** | hineinschauen, deutlich sichtbar als Gast | 1 | M10, M11, M16 | M48 |
| **A6 Mein Konto** | Anzeigename, Ort, Erscheinungsbild, Blockierte Personen, Abmelden, Löschung (Detail in § 7) | 1 | M02–M04, M15, M19 | M45, M48 |
| **A7 Thema** | **entfällt** (Betreiberentscheidung 31.12.2026, E-MYS-139) | — | — | — |
| **A8 Gespräche** | Anfragen, Einzelgespräche und Gruppen mit klarer Anzeige des Empfängerkreises (Detail in § 13) | 1 | M23, M25–M27, M43–M45 | M43, M44, M45, M48 |
| **A9 Moderation** | vertraulicher Meldeeingang, Entscheidung und Begründung; nur Berechtigte (Detail in § 15) | 1 | M25–M27 | M45, M48 |
| **A10 Initiative** | öffentliche Einladung und Ergebnis; getrennt davon interne Absprachen und Terminwahl (Terminwahl intern: § 18) | 1 | M32–M37, M43–M45 | M43, M44, M45, M48 |
| **A11 Kalender** | Termine als Tagesliste, keine komplizierte Monatsansicht auf dem Telefon (Detail in § 14) | 1 | M17, M35, M43, M44 | M43, M44, M48 |
| **A12 „Für dich"** | Start-Übersicht: erst Nachrichten, dann regionale Neuigkeiten (Detail in § 19) | 2 (gebaut) | M24 | — |
| **A13 Persönlicher Treffpunkt** | Beiträge eines Kontos (`/person/<konto-kennung>`), ohne Verlautbarungen (Detail in § 20) | 2.5 (gebaut) | M05, M16 | — |
| **A14 Ortstreffpunkt** | Beiträge eines Ortes mit Relevanz-Regel, Filtern, Lesung (Detail in § 21) | 2.5 (gebaut) | M01, M05, M10–M13, M16, M18, M23, M32–M34 | — |
| **A15 Thementreffpunkt** | Beiträge zu einem Hashtag (`/thema/<tag>`) (Detail in § 22) | 2.5 (gebaut) | M16, M18 | — |
| **A16 Gruppe** | Gruppe anlegen, Gruppentreffpunkt, Mitglieder (Detail in § 23) | 2.5 (geplant) | M16, M23, M32–M34 | — |
| **A17 Kontaktliste** | angenommene Kontakte, ein Klick zum Schreiben, Sperrzustand (Detail in § 24) | 2.5 (gebaut) | M23, M25–M27 | — |

**M43–M48 im Überblick:** M43 SignalR (A2, A3, A8, A10, A11); M44 Wiederanschluss (A2, A3, A8, A10, A11); M45 Rechtewechsel (A2, A3, A6, A8, A9, A10); M46 Installation (A1, A2, A3); M47 Netzausfall und Aktualisierung (A2, A3); M48 Fremdeinbau (alle Ansichten).

A5 hat **keine** eigene Seite — die Funktion (Ortssuche, „Orte in der Nähe“, Hinweis „Du schaust in … hinein“ samt Rückweg) liegt in A2 (E-MYS-57).

## 4. A2 Meine Nachbarschaft — Detail

### 4.1 Zweck und Zugriff

- **Zweck:** Ortstreffpunkt des Heim-Ortes, neueste zuerst; Filter nach Art und Zeit; Orte in der Nähe; Einstieg in Hilfe, Initiativen und Kalender.
- **Zugriff:** Gast liest öffentliche Beiträge; Nachbar mit bestätigter Ortszugehörigkeit darf schreiben, antworten, zusagen und Kontakt anfragen. Ohne Konto kein Schreiben; kein Zwang zu Konto oder Installation beim Lesen.

### 4.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** „Meine Nachbarschaft“ · Ort („Orsbeck“) · Zustand (mys/RWI) · Knopf „Ort wechseln“.
2. **Bereichsleiste:** Meine Nachbarschaft · Nachbarschaftshilfe · Gemeinsam aktiv · Veranstaltungen · Gespräche.
3. **Filterzeile:** Art (Mehrfachauswahl) · Zeitachse (heute / 7 Tage / Zeitraum / älter) · „Orte in der Nähe“.
3a. **Stichwortsuche (M18):** Eingabefeld „Stichwort“ (`id="stichwort"`, 2–100 Zeichen) · Knopf „Suchen“ · Knopf „Filter zurücksetzen“; Ergebnisliste in derselben Darstellung wie die Ortstreffpunktzeilen (Art, Zeit, Anzeigename, Textanfang, Verweis auf `/beitrag.html?id=…`); ein leeres Ergebnis wird erklärt („Zu diesem Stichwort gibt es in diesem Ort und Zeitraum keinen Aushang.“), nie leer gelassen.
4. **Hinweisstreifen:** „Neue Beiträge anzeigen“ (ohne Sprung der Leseposition) · bei RWI-Ausfall der RWI-Hinweis · bei unterbrochener Echtzeit der Echtzeitstatus.
5. **Liste:** je Beitrag Art, Zeit, Anzeigename, Textanfang; ein Griff öffnet A3. „Ältere laden“ am Ende. **Anzeige der Angaben (E-MYS-139):** das Art-Abzeichen erscheint nur, wenn `art ≠ nicht_bestimmt`; „Ort: <ortNennung>“ nur, wenn gesetzt, sonst bei Koordinaten „Standort: <lat>, <lon>“ (mit Punkt statt Komma, 4–5 Nachkommastellen); „Zeit: <Datum, Uhrzeit>“ in Ortszeit des Browsers, nur wenn `zeitpunktAm` gesetzt.
6. **Schreiben:** ein gemeinsamer Knopf „Schreiben“ ist bedienbar und führt nach A4 (`/schreiben.html`); die Vorauswahl folgt mit den Bereichen.
7. **Ort ohne Konto (E-MYS-57):** Der angezeigte Ort ist der im Browser gemerkte Ort (`localStorage`), gewählt über die Ortssuche oder „Orte in der Nähe“; bei gültiger Sitzung gilt der Heim-Ort aus `GET /api/mys/v1/konto` und überschreibt den gemerkten Ort. Ist kein Ort gemerkt, zeigt A2 den Zustand „Ort wählen“ und lädt keine Beiträge; es gibt keinen serverseitigen Standardort und keinen Ersatzwert (A5). Bei fremdem Ort erscheint der Hinweis „Du schaust in <Ortsname> hinein“ samt Knopf „Zurück zu meinem Ort“ (M10).

### 4.3 Unterschiede am Rechner

- Zweispaltig: links die Liste, rechts ein ruhiger Bereich für Filter und „Orte in der Nähe“.
- Die Bereichsleiste bleibt oben sichtbar; der Ort im Kopf bleibt sichtbar.
- Die Liste bleibt chronologisch, neueste zuerst; die Leseposition springt bei neuen Beiträgen nicht.

### 4.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Ort wählen / wechseln | Ortstreffpunkt des gewählten Ortes; Rückweg in einem Griff |
| 2 | Filter Art / Zeit | Liste neu laden; leeres Ergebnis wird erklärt (M12, M13) |
| 2a | „Suchen“ (Stichwortsuche) | Sendet `GET /api/mys/v1/suche?q=…&ort_id=…&von=…&bis=…` (Werte über `encodeURIComponent`); `q` ist das getrimmte Stichwort (2–100 Zeichen), `ort_id` der gewählte Ort, `von`/`bis` aus der gewählten Zeitachse (fehlt einer, gilt in dieser Richtung keine Grenze); Ergebnisliste in Ortstreffpunkt-Darstellung, neueste zuerst, höchstens 50 Treffer; „Filter zurücksetzen“ leert das Feld und die Ergebnisliste (M18) |
| 3 | „Orte in der Nähe“ | Liste der Orte im Umkreis; ein Griff zum Wechseln (M11) |
| 4 | „Neue Beiträge anzeigen“ | Neue Beiträge werden oben eingefügt, ohne die Leseposition zu verschieben (M43) |
| 5 | „Ältere laden“ | Nächste Seite ohne Doppeleinträge (M05) |
| 6 | „Schreiben“ | Bedienbarer Verweis auf A4 (`/schreiben.html`); die Vorauswahl folgt mit den Bereichen |
| 7 | „Ich helfe“ / „Ich mache mit“ | Je nach Art die passende Hauptaktion; „Ich helfe“ sendet eine Kontaktanfrage nach M23; „Ich mache mit“ ist eine Zusage, kein Beitritt (M32, M34) |
| 8 | „Weiterempfehlen“ | Kopiert nur den öffentlichen Verweis |
| 9 | „Danke“ | Persönliche Rückmeldung ohne öffentlichen Zähler |

### 4.5 Datenbindungen

- **Zustand im Kopf:** `GET /api/mys/v1/meta` (M01) — mys und RWI erreichbar; Hinweis bei RWI-Ausfall.
- **Eigenes Konto im Kopf:** Der Kopf (A2) bezieht den eigenen Anzeigenamen, den Heim-Ort und den Ortszugehörigkeits-Zustand aus `GET /api/mys/v1/konto` (E-MYS-56).
- **Ortstreffpunkt:** Beiträge des gewählten Ortes mit Art, Zeit, Anzeigename, Textanfang; Filter nach Art und Zeitraum; „Ältere laden“ über den letzten Eintrag (Keyset, keine Doppeleinträge). **Anzeige der Angaben (E-MYS-139):** Art-Abzeichen nur bei `art ≠ nicht_bestimmt`; „Ort: <ortNennung>“ nur wenn gesetzt, sonst bei Koordinaten „Standort: <lat>, <lon>“ (Punkt statt Komma, 4–5 Nachkommastellen); „Zeit: <Datum, Uhrzeit>“ in Ortszeit des Browsers, nur wenn `zeitpunktAm` gesetzt. Der Art-Filter führt zusätzlich die Option „nicht bestimmt“ (`nicht_bestimmt`).
- **Stichwortsuche (M18):** `GET /api/mys/v1/suche?q=…&ort_id=…&von=…&bis=…` (E-MYS-90); Antwort `200` mit `{ treffer: [ … ] }` in genau der Zeilenform des Ortstreffpunkts (`beitrag_id`, `art`, `text`, `anzeigename`, `veroeffentlicht_am`, `elternbeitrag_id`); nur veröffentlichte Beiträge des Ortes, Teilzeichenkette im Text ohne Beachtung der Groß-/Kleinschreibung, neueste zuerst, höchstens 50 Treffer; `von`/`bis` grenzen auf `veroeffentlicht_am` ein; kein RWI-Aufruf, kein SignalR, keine internen Angaben, keine Summen, keine Zusagen, keine Mitgliederzahl. `400` bei ungültiger Eingabe (`q` fehlt oder außerhalb 2–100 Zeichen, `ort_id` fehlt/ungültig, `von`/`bis` nicht lesbar oder `von > bis`).
- **Orte:** Ortssuche mit **einem** Suchfeld ohne „Suche nach“-Auswahl (E-MYS-127): sind alle Zeichen Ziffern (Leerzeichen erlaubt), wird nach Postleitzahl gesucht, sonst nach Ortsname; Platzhalter „z. B. 41849 oder Wassenberg“; bei leerer Eingabe „Bitte gib eine Postleitzahl oder einen Ortsnamen ein.“; „Orte in der Nähe“ aus dem Ortskatalog (M10, M11). Der angezeigte Ort ist der im Browser gemerkte Ort (`localStorage`), gewählt über die Ortssuche (`GET /api/mys/v1/orte?land=DE&plz=…` oder `&name=…`) oder „Orte in der Nähe“ (`GET /api/mys/v1/orte/{ort_id}/nachbarn`); bei gültiger Sitzung gilt der Heim-Ort aus `GET /api/mys/v1/konto` und überschreibt den gemerkten Ort (E-MYS-57). Ohne Ort der Zustand „Ort wählen“; kein serverseitiger Standardort, kein Ersatzwert (A5). **Trefferzeile (E-MYS-125):** Name · PLZ · Landkreis, Region (z. B. „Wassenberg · 41849 · Kreis Heinsberg, Nordrhein-Westfalen“); `landkreis` ist `admin3_name`, sonst `admin2_name` (E-MYS-127); fehlende Angaben entfallen, kein Platzhalter; die Namenssuche bietet nur bewohnte Orte (`feature_class = 'P'`), die PLZ-Suche unverändert alle zugeordneten Orte. Die Schaltfläche trägt den Ortsnamen samt Zusatz; die Beschriftung darf mehrzeilig sein.
- **Echtzeit:** SignalR-Endpunkt `realtime` (README § 3.8); Ereignis `Changed` mit Bereich `board`; keine Texte, Namen oder Kennungen im Hinweis. Erst nach erfolgreicher Speicherung und Veröffentlichung (E29).
- **Keine Fachlogik im Browser:** Filter, Rechte und Sichtbarkeit prüft der Dienst.

### 4.6 Rechte und Sichtbarkeit

- Gast: öffentliche Beiträge lesen; kein Schreiben, kein Mitmachen.
- Nachbar: schreiben, antworten, zusagen, Kontakt anfragen; private Gespräche nur nach Zustimmung.
- Sichtbar: Ort im Kopf, Herkunft bei fremdem Ort („aus Wassenberg“), Empfängerkreis vor dem Senden.
- Nicht sichtbar: Lesebestätigung, „schreibt gerade“, „zuletzt online“, öffentlicher Zähler für „Danke“ (U8, M19).

### 4.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Hier ist noch nichts. Schreib den ersten Aushang.“ | „Schreiben“ anbieten; Filter zurücksetzen |
| **Suche leer** | „Zu diesem Stichwort gibt es in diesem Ort und Zeitraum keinen Aushang.“ | Nie leer lassen; „Filter zurücksetzen“ bleibt bedienbar (M18) |
| **Suche `400`** | Satz in einfacher Sprache mit Vorschlag; technischer Code `400` klein darunter (M16) | Feld bleibt stehen; „Filter zurücksetzen“ bleibt bedienbar |
| **Suche Netzfehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code `netz` klein darunter (M16, NFA-09) | „Suchen“ erneut bedienbar; kein leerer Bildschirm |
| **Lädt** | Ruhiger Platzhalter mit Text („Beiträge werden geladen …“) | Kein leerer Bildschirm; keine springende Liste |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; bei RWI-Ausfall Hinweis und bekannte Beiträge aus mys |
| **Gefüllt** | Liste mit Beiträgen, Filter, „Ältere laden“ | Neue Beiträge über „Neue Beiträge anzeigen“; Leseposition bleibt |

### 4.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Bereichsleiste → Filter → Liste → „Schreiben“.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen werden auch für Tastatur und Screenreader verständlich angekündigt.
- Bei 320 Pixeln kein horizontales Rollen; bei geöffneter Bildschirmtastatur bleiben Eingabe und Senden erreichbar.

## 5. A3 Beitrag — Detail

### 5.1 Zweck und Zugriff

- **Zweck:** ein Aushang mit seinen Antworten, feste Adresse zum Teilen; Einstieg in Antwort, Zusage, Beitritt, privaten Kontakt, Melden und Blockieren.
- **Zugriff:** Gast liest öffentliche Beiträge und öffentliche Antworten; Nachbar mit bestätigter Ortszugehörigkeit darf antworten, zusagen, beitreten und Kontakt anfragen. Kein Zwang zu Konto oder Installation beim Öffnen eines öffentlichen Verweises.

### 5.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** Zurück zur Nachbarschaft · Ort · Zustand (mys/RWI) · „Weiterempfehlen“.
2. **Beitrag:** Art, Zeit, Anzeigename, Text; bei fremdem Ort die Herkunft („aus Wassenberg“); bei Bearbeitung ein Hinweis („bearbeitet“). **Anzeige der Angaben (E-MYS-139):** das Art-Abzeichen erscheint nur, wenn `art ≠ nicht_bestimmt`; „Ort: <ortNennung>“ nur, wenn gesetzt, sonst bei Koordinaten „Standort: <lat>, <lon>“ (mit Punkt statt Komma, 4–5 Nachkommastellen); „Zeit: <Datum, Uhrzeit>“ in Ortszeit des Browsers, nur wenn `zeitpunktAm` gesetzt.
3. **Hauptaktion:** genau **eine** passende Hauptaktion neben „Antworten“ (z. B. „Ich helfe“ oder „Ich mache mit“).
4. **Antworten (Verlauf wie ein Gespräch, UI-15):** chronologisch aufsteigend; öffentliche Antworten als Blase mit Anzeigename, Zeit und Text; eine Antwort auf eine Antwort wird **eine Ebene** eingerückt unter ihrer Elternantwort gezeigt (`elternbeitrag_id`), tiefere Ebenen stehen flach auf derselben Ebene; gelöschte Elternbeiträge als neutraler Platzhalter ohne Namen und Text, Antworten bleiben erhalten. **Tagestrenner** vor dem ersten Eintrag jedes Kalendertags in Ortszeit des Browsers (`Heute`, `Gestern`, sonst `TT.MM.JJJJ`) aus `veroeffentlicht_am`. **Eingabezeile unten** statt Formular: `<textarea rows="1">` (wächst mit dem Text, höchstens ~6 Zeilen), **Enter sendet**, **Umschalt+Enter** fügt einen Zeilenumbruch ein, rechts ein Senden-Pfeil (Inline-SVG, `aria-label="Antwort senden"`), sichtbarer Empfängerkreis „Öffentlich für alle“ (keine Auswahl); sendet über `POST /api/mys/v1/beitraege/{beitrag_id}/antworten` mit `text` und `idempotenz_schluessel` (E-MYS-60). Die eigene Antwort erscheint sofort als vorläufige Blase („wird gesendet …“) und wird nach `201` durch Neulesen ersetzt. Der Knopf „Antworten“ in der Aktionsleiste ist bedienbar und führt zur Eingabezeile.
5. **Weitere Aktionen:** „Privater Kontakt“ (M23), „Melden“ (M25), „Blockieren“ (M25; mit Konto bedienbar, E-MYS-71, E-MYS-72 `[ENT]`), „Bearbeiten“/„Löschen“ nur beim eigenen Aushang und dort bedienbar (E-MYS-69 `[ENT]`).
6. **Empfängerkreis:** vor dem Senden ausdrücklich „Öffentlich für alle“, „Nur für Mitglieder“ oder Name des Gegenübers.
7. **Sichtbar-abgeschaltet bis zum eigenen Paket:** Die schreibenden Aktionen aus § 5.2/§ 5.4 (Hauptaktion, privater Kontakt, „Danke“) erscheinen sichtbar, aber abgeschaltet mit dem Zusatz „folgt“ — ohne Ziel und ohne Aufruf. **Nur noch** „Danke“ erscheint sichtbar-abgeschaltet mit „folgt“. Bedienbar sind „Weiterempfehlen“, „Antworten“ (führt zum Antwortformular), „Melden“ (Meldung senden, M25; bedienbar seit MYS-06-16), „Ich mache mit“ (Zusage, kein Beitritt; bei allen Arten außer „Gesuch“ und „Warnung“; E-MYS-68 `[ENT]`), „Initiative gründen“ (nur eigener Aushang ohne `initiative_id`; E-MYS-79 `[ENT]`), „Beitritt“ (nur bei vorhandener `initiative_id`; E-MYS-76 `[ENT]`), „Blockieren“ (M25; mit Konto bedienbar, E-MYS-71, E-MYS-72 `[ENT]`) sowie „Bearbeiten“ und „Löschen“ nur beim eigenen Aushang (E-MYS-69 `[ENT]`).

### 5.3 Unterschiede am Rechner

- Zweispaltig: links der Beitrag und der Verlauf (Blasen, Tagestrenner), rechts die Aktionen und der Empfängerkreis.
- Die Hauptaktion bleibt neben „Antworten“ sichtbar; weitere Aktionen sind ruhig darunter.
- Die Eingabezeile steht unten unter dem Verlauf; Enter sendet, Umschalt+Enter fügt einen Zeilenumbruch ein.
- Die Leseposition bleibt bei neuen Antworten erhalten; neue Antworten werden über einen Hinweis angeboten.

### 5.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Beitrag lesen | Art, Zeit, Anzeigename, Text, Ort, Herkunft, Bearbeitungshinweis |
| 2 | „Antworten“ | Öffentliche Antwort; Antwort auf Antwort möglich; chronologisch (M08) |
| 3 | Hauptaktion | Bei Art „Gesuch“ „Ich helfe“, bei allen anderen Arten „Privater Kontakt“; sendet `POST /api/mys/v1/kontaktanfragen` mit `bezugBeitragId` und ohne `anKontoId` und ohne Text (M23, E-MYS-65 `[ENT]`) |
| 3a | „Ich mache mit“ | Zusage, kein Beitritt; erscheint bei allen veröffentlichten Aushängen außer den Arten „Gesuch“ und „Warnung“; sendet `POST /api/mys/v1/beitraege/{beitrag_id}/zusagen` ohne Inhalt, `201` neu / `200` schon zugesagt; Rücknahme `DELETE /api/mys/v1/beitraege/{beitrag_id}/zusagen`, `204`; öffnet weder Gruppe noch Privatgespräch (M32, E-MYS-68 `[ENT]`) |
| 4 | „Beitritt“ (nur Initiative) | Bedienbar nach E-MYS-76 `[ENT]`; erscheint nur bei vorhandener `initiative_id`; sendet `POST /api/mys/v1/initiativen/{initiative_id}/mitglieder` ohne Inhalt, `201` neu / `200` schon Mitglied; „Austritt“ `DELETE /api/mys/v1/initiativen/{initiative_id}/mitglieder/{konto_id}`, `204`; Zusage ist kein Beitritt (M33) |
| 4a | „Initiative gründen“ | Nur beim eigenen Aushang (`eigener_beitrag: true`) und **nur** ohne vorhandene `initiative_id`; Formular in der Seite mit zwei freiwilligen Feldern „Titel“ und „Ziel“ (vorbelegt mit dem Vorschlag); sendet `POST /api/mys/v1/initiativen` mit `{ ursprung_beitrag_id, titel, ziel }`, `201` neu / `200` besteht schon, beide `{ initiative_id }`; `400` ohne `ursprung_beitrag_id`, `401` ohne Sitzung, `403` → „Eine Initiative entsteht nur aus deinem eigenen, veröffentlichten Aushang; Titel und Ziel dürfen nicht leer sein.“, `404` unbekannter Beitrag, `409` Konflikt (E-MYS-79 `[ENT]`) |
| 5 | „Privater Kontakt“ | Bei allen Arten außer „Gesuch“ bedienbar; sendet `POST /api/mys/v1/kontaktanfragen` mit `bezugBeitragId` und ohne `anKontoId` und ohne Text (M23, E-MYS-65 `[ENT]`); erst nach Annahme schreiben |
| 6 | „Weiterempfehlen“ | Kopiert nur den öffentlichen Verweis |
| 7 | „Danke“ | Persönliche Rückmeldung ohne öffentlichen Zähler |
| 8 | „Melden“ / „Blockieren“ | Vertrauliche Meldung; Blockieren wirkt sofort (M25); „Blockieren“ sendet `POST /api/mys/v1/sperren` mit `{ bezugBeitragId }`, `201` mit `sperreId`, `409` bei bestehender Sperre, `403` ohne bestätigte Ortszugehörigkeit, `400` beim eigenen Aushang, `404` bei unbekanntem Beitrag; Aufheben `DELETE /api/mys/v1/sperren/{sperre_id}`, `204` (E-MYS-71, E-MYS-72 `[ENT]`) |
| 9 | „Bearbeiten“ / „Löschen“ | Nur eigener Beitrag (`eigener_beitrag: true`); „Bearbeiten“ sendet `PATCH /api/mys/v1/beitraege/{beitrag_id}` mit `{ text }`, `200` mit `beitrag_id`, `zustand`, `bearbeitet_am`; „Löschen“ sendet `DELETE /api/mys/v1/beitraege/{beitrag_id}`, `204`; ohne bestätigte Ortszugehörigkeit bleiben beide erlaubt (E-MYS-39, E-MYS-40, E-MYS-69 `[ENT]`); Löschen entfernt Text und Verfasserzuordnung (M09, ZM5) |
| 10 | „Termin absagen“ | Nur eigener Terminbeitrag (`eigener_beitrag: true`) und `termin.zustand ≠ abgesagt`; Feld „Grund (freiwillig)“; sendet `POST /api/mys/v1/termine/{termin_id}/absagen` mit `{ absage_grund }`; `200` lädt den Beitrag neu, `400`/`403`/`404` zeigt den `detail`-Text mit Code klein darunter (E-MYS-162) |
| 11 | „Termin ändern“ | Nur eigener Terminbeitrag (`eigener_beitrag: true`) und `termin.zustand ≠ abgesagt`; Felder „Titel“ (vorbelegt mit `termin.titel`), „Beginn“ und „Ende“ (`datetime-local`, Ortszeit) und Schalter „Ganztägig“ (Mitternacht bis Mitternacht des Folgetags in Ortszeit); sendet `PATCH /api/mys/v1/termine/{termin_id}` mit `titel`, `beschreibung` (= `beitrag.text`), `beginn_am`, `ende_am`, `zeitzone` (= `termin.zeitzone`), `ganztaegig`, `sichtbarkeit` (= `termin.sichtbarkeit`); `200` lädt den Beitrag neu, `400`/`403`/`404` zeigt den `detail`-Text mit Code klein darunter (E-MYS-163) |
| 12 | „Leihangebot zurückziehen“ | Nur eigener Aushang (`eigener_beitrag: true`) mit offenem Angebot (`leihangebot`); sendet `DELETE /api/mys/v1/leihangebote/{leihangebot_id}`, `204` lädt den Beitrag neu, `401` bleibt still, sonst `detail`-Text mit Code klein darunter (E-MYS-177) |

Bedienbar sind „Antworten“ (2), „Ich helfe“ (3, **nur** bei Art „Gesuch“), „Ich mache mit“ (3a, bei allen Arten außer „Gesuch“ und „Warnung“; E-MYS-68 `[ENT]`), „Initiative gründen“ (4a, **nur** beim eigenen Aushang ohne `initiative_id`; E-MYS-79 `[ENT]`), „Beitritt“ (4, **nur** bei vorhandener `initiative_id`; E-MYS-76 `[ENT]`), „Privater Kontakt“ (5), „Weiterempfehlen“ (6), „Melden“ (8, Meldung senden, M25; bedienbar seit MYS-06-16), „Blockieren“ (8, M25; mit Konto bedienbar, E-MYS-71, E-MYS-72 `[ENT]`) sowie „Bearbeiten“/„Löschen“ (9, **nur** beim eigenen Aushang; E-MYS-69 `[ENT]`). „Danke“ (7) erscheint bis zu seinem Paket sichtbar, aber abgeschaltet mit dem Zusatz „folgt“ — ohne Ziel und ohne Aufruf `[ENT]`.

### 5.5 Datenbindungen

- **Beitrag:** fester Permalink; Art, Zeit, Anzeigename, Text, Ort, Herkunft, Bearbeitungshinweis. Der Einzelbeitrag (`GET /api/mys/v1/beitraege/{beitrag_id}`) trägt zusätzlich das Feld **`eigener_beitrag`** (Wahrheitswert): `true`, wenn die Sitzung zum Verfasser gehört, sonst `false` (auch für Gäste). Es dient nur der Anzeige; geprüft wird im Dienst (V4, E-MYS-69 `[ENT]`). Die feste Adresse ist `/beitrag.html?id=<beitrag_id>` (Abfrageparameter, kein Pfadsegment; E-MYS-59). Die gemeinsamen Helfer liegen einmal in `app.js` unter `window.Mys`; die Seitenkomponenten liegen in `app.js` (A2) und `beitrag.js` (A3); `beitrag.html` lädt `app.js` und `beitrag.js` (E-MYS-59).
- **Bearbeiten / Löschen:** „Bearbeiten“ sendet `PATCH /api/mys/v1/beitraege/{beitrag_id}` mit `{ text, art, ort, zeitpunktAm, kreis }` (Text 10–2.000 Zeichen; Feld fehlt = unverändert, `null`/leer = leeren; `art` leer → `nicht_bestimmt`; `ort` als `{ name, lat, lon }` oder `null`; `zeitpunktAm` als Zeitpunkt oder `null`; `kreis` als `heimatort` oder `nachbarschaft`, Feld fehlt = unverändert, `null`/ungültig → `400`; E-MYS-139, E-MYS-171) → `200` mit `beitrag_id`, `zustand`, `bearbeitet_am`; „Löschen“ sendet `DELETE /api/mys/v1/beitraege/{beitrag_id}` → `204` (auch bei RWI-Ausfall, E-MYS-39). Beide nur beim eigenen Aushang sichtbar (`eigener_beitrag: true`); ein Dritter erhält `403`, ohne Sitzung `401`, unbekannt `404`; ohne bestätigte Ortszugehörigkeit bleiben beide erlaubt (E-MYS-39, E-MYS-40, E-MYS-69 `[ENT]`). Keine Konto-Kennung in der Antwort. Das Bearbeiten umfasst Text, Art, Ort, Zeit und Reichweite; die Ort-Auswahl folgt der von A4 („Keine Angabe“, Nachbarorte, „Anderer Ort …“, „Standort/Koordinaten“). Das Feld **„Reichweite“** steht unter „Art“ mit zwei Auswahlknöpfen „Mein Ort“ (`heimatort`) und „Nachbarschaft“ (`nachbarschaft`), vorbelegt aus `beitrag.kreis`; darunter die ehrliche Zeile „Öffentlich — mit der Adresse auch außerhalb lesbar.“ (MYS-12-27). Die Reichweite steht nur beim Kopfbeitrag; eine Antwort erbt sie und zeigt sie nur an.
- **Blockieren:** kein neues Antwortfeld; die Blockierung wird über den Beitragsbezug ausgelöst: `POST /api/mys/v1/sperren` mit `{ bezugBeitragId }` → `201` mit `sperreId`; der Dienst löst den Verfasser des Beitrags auf (V2/V4). Aufheben `DELETE /api/mys/v1/sperren/{sperre_id}` → `204`. Die Antwort trägt weiterhin **keine** Konto-Kennung (E-MYS-71, E-MYS-72 `[ENT]`).
- **Antworten (Verlauf wie ein Gespräch, UI-15):** chronologisch aufsteigend; `elternbeitrag_id`; Antwort auf Antwort eine Ebene eingerückt, tiefere Ebenen flach; gelöschter Elternbeitrag als neutraler Platzhalter ohne Namen und Text. **Tagestrenner** (`Heute`, `Gestern`, sonst `TT.MM.JJJJ`) aus `veroeffentlicht_am` in Ortszeit des Browsers, einmal in `beitrag.js` berechnet. **Eingabezeile unten** (nur Zustand „gefüllt“): `<textarea rows="1">` (wächst mit dem Text, höchstens ~6 Zeilen), Enter sendet, Umschalt+Enter fügt einen Zeilenumbruch ein, Senden-Pfeil (Inline-SVG, `aria-label="Antwort senden"`), Empfängerkreis „Öffentlich für alle“; sendet `POST /api/mys/v1/beitraege/{beitrag_id}/antworten` mit `text` und `idempotenz_schluessel` (E-MYS-60). Der Schlüssel entsteht je Sendeversuch im Browser (`crypto.randomUUID()`, Rückfall über `crypto.getRandomValues`), bleibt bei Netzfehler derselbe, wird nach Erfolg verworfen und nie im `localStorage` gehalten. **Sofort sichtbar (Optimistic UI):** die eigene Antwort erscheint sofort als vorläufige Blase („wird gesendet …“); nach `201` wird der Verlauf über `GET /api/mys/v1/beitraege/{beitrag_id}` neu gelesen und die vorläufige Blase ersetzt; bei Fehler verschwindet die vorläufige Blase, der Text bleibt im Feld. Bei RWI-Ausfall (`503`) bleibt der Verlauf unverändert und der Kopfhinweis „RWI nicht erreichbar“ steht. Die Vorprüfung (Konto vorhanden, `ortszugehoerigkeit_status = "bestaetigt"`) dient nur der Anzeige; geprüft wird im Dienst (V4).
- **Hilfegesuch:** Stand `gesucht`, `hilfe_gefunden`, `erledigt`; nur `gesucht` in der offenen Liste; keine öffentliche Nennung der helfenden Person (M34).
- **Termin:** Beginn, Ende, Ort, Zeitzone, Absage, Sichtbarkeit (M35). Der Einzelbeitrag (`GET /api/mys/v1/beitraege/{beitrag_id}`) trägt bei `art = Termin` zusätzlich das Feld **`termin`** (`termin_id`, `titel`, `beschreibung`, `beginn_am`, `ende_am`, `ganztaegig`, `zeitzone`, `sichtbarkeit`, `zustand`, `abgesagt_am`, `absage_grund`; sonst `null`). A3 zeigt „Termin“ mit „Ganztägig“ oder „<Beginn> bis <Ende>“ in Ortszeit; bei `zustand = abgesagt` das Abzeichen „Abgesagt“ und „Absagegrund: <grund>“. Nur der Verfasser (`eigener_beitrag: true`) und nur bei `zustand ≠ abgesagt` sieht „Termin absagen“; das Feld „Grund (freiwillig)“ sendet `POST /api/mys/v1/termine/{termin_id}/absagen` mit `{ absage_grund }`; `200` lädt den Beitrag neu, `400`/`403`/`404` zeigt den `detail`-Text mit Code klein darunter (E-MYS-162). Ebenso sieht nur der Verfasser bei `zustand ≠ abgesagt` „Termin ändern“; das Formular sendet `PATCH /api/mys/v1/termine/{termin_id}` mit `titel`, `beschreibung` (= `beitrag.text`), `beginn_am`, `ende_am`, `zeitzone` (= `termin.zeitzone`), `ganztaegig`, `sichtbarkeit` (= `termin.sichtbarkeit`); `200` lädt den Beitrag neu, `400`/`403`/`404` zeigt den `detail`-Text mit Code klein darunter (E-MYS-163).
- **Leihangebot:** Der Einzelbeitrag (`GET /api/mys/v1/beitraege/{beitrag_id}`) trägt zusätzlich das Feld **`leihangebot`** (`leihangebot_id`, `art`, `gegenstand`, `angeboten_am`) oder `null`; nur für angemeldete Konten, für Gäste und Antworten `null`; keine Konto-Kennung (M40, E-MYS-177). A3 zeigt das Abzeichen „Fähigkeit“ bzw. „Leihe“, den Gegenstand als kräftigen Text und „angeboten <Zeit>“; keine Zahl, keine Verfügbarkeit, kein „verliehen“. Nur der Verfasser (`eigener_beitrag: true`) sieht „Leihangebot zurückziehen“; sendet `DELETE /api/mys/v1/leihangebote/{leihangebot_id}`, `204` lädt den Beitrag neu, `401` bleibt still, sonst `detail`-Text mit Code klein darunter.
- **Zusage:** `POST /api/mys/v1/beitraege/{beitrag_id}/zusagen` ohne Inhalt, `201` neu / `200` schon zugesagt; Rücknahme `DELETE /api/mys/v1/beitraege/{beitrag_id}/zusagen`, `204`; erscheint bei allen veröffentlichten Aushängen außer den Arten „Gesuch“ und „Warnung“ (E-MYS-68 `[ENT]`); eine Zusage ist kein Beitritt und öffnet weder Gruppe noch Privatgespräch (M32). **Zusageliste:** `GET /api/mys/v1/beitraege/{beitrag_id}/zusagen` → Liste mit `zusageId`, `beitragId`, `kontoId`, `zustand`, `zugesagtAm`, `zurueckgezogenAm` und **`anzeigename`**; nur die Organisation (Verfasser) sieht sie; die Ansicht zeigt Anzeigename und Zeit, **keine** Konto-Kennung.
- **Initiative:** öffentliche Einladung und Ergebnis; interne Absprachen und Terminwahl getrennt (M33, M36, M37). Der **Einzelbeitrag** trägt zusätzlich `initiative_id`, `initiative_titel` (nur wenn der Beitrag der **Ursprungsbeitrag** einer Initiative ist; sonst leer) und `initiative_mitglied` (Wahrheitswert, nur für den Anrufer; Gast `false`) — **keine** Konto-Kennung. Der Weg zum Gründen: „Initiative gründen“ nur beim eigenen Aushang (`eigener_beitrag: true`) und **nur** ohne vorhandene `initiative_id`; sendet `POST /api/mys/v1/initiativen` mit `{ ursprung_beitrag_id, titel, ziel }`, `201` neu / `200` besteht schon, beide `{ initiative_id }` (E-MYS-79 `[ENT]`). `initiative_titel` wird auf A3 als **Verweis** auf `/initiative.html?id=<initiative_id>` gezeigt (nur wenn `initiative_id` vorhanden); der Text bleibt daneben stehen (E-MYS-82 `[ENT]`). Der Knopf „Beitritt“ erscheint **nur** bei vorhandener `initiative_id`; „Austritt“ verwendet die **eigene** `konto_id` aus `GET /api/mys/v1/konto`. Eine Zusage ist **kein** Beitritt (M32). Die Mitgliederliste bleibt intern (§ 17.6). (E-MYS-76 `[ENT]`)
- **Echtzeit:** SignalR `Changed` mit Bereich `board` oder `inbox`; keine Inhalte im Hinweis; erst nach erfolgreicher Speicherung und Veröffentlichung (E29).

### 5.6 Rechte und Sichtbarkeit

- Gast: öffentlichen Beitrag und öffentliche Antworten lesen; kein Schreiben, kein Beitritt, kein privater Kontakt.
- Nachbar: antworten, zusagen, beitreten, Kontakt anfragen; private Gespräche nur nach Zustimmung.
- „Bearbeiten“ und „Löschen“ nur beim eigenen Aushang (`eigener_beitrag: true`); ein Dritter erhält `403` (E-MYS-69 `[ENT]`).
- „Blockieren“ erfordert eine bestätigte Ortszugehörigkeit (`403` sonst); wirkt sofort; richtet sich gegen den Verfasser; der eigene Aushang lässt sich nicht blockieren (`400`); keine Konto-Kennung wird angezeigt (E-MYS-71, E-MYS-72 `[ENT]`).
- Nur Mitglieder lesen und schreiben im Gruppenraum; nur die Organisation (Verfasser) sieht die Zusageliste; keine öffentliche Nennung der helfenden Person.
- Sichtbar: Empfängerkreis vor dem Senden, Herkunft bei fremdem Ort, Bearbeitungshinweis, Absage am alten Verweis.
- Nicht sichtbar: Lesebestätigung, „schreibt gerade“, „zuletzt online“, öffentlicher Zähler für „Danke“.

### 5.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Dieser Beitrag hat noch keine Antworten.“ | „Antworten“ anbieten; Hauptaktion bleibt sichtbar |
| **Lädt** | Ruhiger Platzhalter („Beitrag wird geladen …“) | Kein leerer Bildschirm; keine springende Leseposition |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; bei RWI-Ausfall Hinweis und bekannte Inhalte aus mys |
| **Gefüllt** | Beitrag, Antworten, Aktionen, Empfängerkreis, Antwortformular | Neue Antworten über Hinweis; Leseposition bleibt |
| **Antwort gesendet (Erfolg `201`)** | Meldung „Deine Antwort steht jetzt im Verlauf.“; Feld geleert | Verlauf über `GET /api/mys/v1/beitraege/{beitrag_id}` neu lesen; die eigene Antwort erscheint chronologisch am Ende; kein Einfügen im Browser ohne Neulesen |
| **Antwort gespeichert, RWI-Ausfall (`503`)** | Meldung „Deine Antwort ist gespeichert und erscheint, sobald der Finder wieder erreichbar ist.“, technischer Code `503` klein darunter (M16); Feld geleert | Antwort **nicht** als veröffentlicht zeigen, Verlauf **nicht** neu laden; Kopfhinweis „RWI nicht erreichbar“ bleibt stehen |
| **Antwort nicht erlaubt (`401`/fehlende Bestätigung)** | Formular sichtbar-abgeschaltet mit Hinweis „Zum Antworten brauchst du ein Konto mit bestätigtem Ort.“ | Kein Aufruf, keine Ausnahme in der Konsole |
| **Zusage gesendet (`201`/`200`)** | Meldung „Deine Zusage ist gesendet.“; der Knopf wird zu „Zusage zurücknehmen“ | Doppelte Betätigung erzeugt keine zweite Zusage; eine Zusage ist kein Beitritt |
| **Zusage zurückgenommen (`204`)** | Meldung „Deine Zusage ist zurückgenommen.“; der Knopf wird wieder „Ich mache mit“ | Wiederholte Rücknahme bleibt `204` |
| **Zusage nicht erlaubt (`401`/`403`)** | `401` → Weiterleitung zu A1 (`/anmelden.html`); `403` → Hinweis „Zum Mitmachen brauchst du ein Konto mit bestätigtem Ort.“ | Kein Aufruf ohne Sitzung; der Dienst entscheidet |
| **Beitritt gesendet (`201`/`200`)** | Meldung „Dein Beitritt ist gespeichert.“; der Knopf wird zu „Austritt“ | Kopf über `GET /api/mys/v1/beitraege/{beitrag_id}` neu lesen; `initiative_mitglied: true`; doppelte Betätigung erzeugt keine zweite Mitgliedschaft (E-MYS-76 `[ENT]`) |
| **Austritt vollzogen (`204`)** | Meldung „Dein Austritt ist vollzogen.“; der Knopf wird wieder „Beitritt“ | Kopf über `GET /api/mys/v1/beitraege/{beitrag_id}` neu lesen; `initiative_mitglied: false`; wiederholter Austritt bleibt `204` (E-MYS-76 `[ENT]`) |
| **Beitritt nicht erlaubt (`401`/`403`/`404`/`409`)** | `401` → Weiterleitung zu A1 (`/anmelden.html`); `403` → „Zum Beitreten brauchst du ein Konto mit bestätigtem Ort.“; `404` → „Diese Initiative gibt es nicht mehr.“; `409` → „Der Beitritt konnte nicht gespeichert werden.“ | Satz in einfacher Sprache mit technischem Code klein darunter (M16); der Dienst entscheidet (E-MYS-76 `[ENT]`) |
| **Initiative gegründet (`201`/`200`)** | Meldung „Die Initiative ist angelegt.“; Formular geschlossen | Kopf über `GET /api/mys/v1/beitraege/{beitrag_id}` neu lesen; `initiative_titel` erscheint als Text, der Knopf „Beitritt“ wird bedienbar; doppelte Betätigung erzeugt keine zweite Initiative (E-MYS-79 `[ENT]`) |
| **Initiative nicht gegründet (`400`/`401`/`403`/`404`/`409`)** | `400` → „Für die Initiative brauchst du einen Titel und ein Ziel.“; `401` → Weiterleitung zu A1 (`/anmelden.html`); `403` → „Eine Initiative entsteht nur aus deinem eigenen, veröffentlichten Aushang; Titel und Ziel dürfen nicht leer sein.“; `404` → „Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.“; `409` → „Die Initiative konnte nicht eindeutig angelegt werden.“ | Satz in einfacher Sprache mit technischem Code klein darunter (M16); der Dienst entscheidet (E-MYS-79 `[ENT]`) |
| **Zusageliste (`200`/`403`/`404`)** | `200` → Liste mit Anzeigename und Zeit; `403` → der Bereich bleibt verborgen; `404` → „Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.“ | Nur die Organisation (Verfasser) sieht die Zusageliste; keine Konto-Kennung wird angezeigt |
| **Änderung gesendet (`200`)** | Meldung „Deine Änderung ist gespeichert.“; Bearbeitungsbereich geschlossen | Kopf über `GET /api/mys/v1/beitraege/{beitrag_id}` neu lesen; der neue Text steht da und „bearbeitet“ erscheint |
| **Beitrag gelöscht (`204`)** | Rückkehr zur Nachbarschaft (`/`) | Löschen entfernt Text und Verfasserzuordnung; auch bei RWI-Ausfall `204`, der Widerruf der Indexkarte folgt später (E-MYS-39) |
| **Bearbeiten/Löschen nicht erlaubt (`401`/`403`/`404`)** | `401` → Weiterleitung zu A1 (`/anmelden.html`); `403` → „Nur der Verfasser darf seinen Beitrag bearbeiten.“ bzw. „Nur der Verfasser darf seinen Beitrag löschen.“; `404` → „Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.“ | Satz in einfacher Sprache mit technischem Code klein darunter (M16); der Dienst entscheidet |
| **Löschen bei RWI-Ausfall (`204`, Widerruf folgt später)** | Rückkehr zur Nachbarschaft (`/`) | Der Beitrag ist in mys gelöscht; der Widerruf der Indexkarte wird vom Abgleichlauf nachgeholt (E-MYS-39) |
| **Blockiert (`201`)** | Hinweis „Du hast diesen Nachbarn blockiert.“; Knopf „Blockierung aufheben“ | Blockierung wirkt sofort; der Beitrag bleibt lesbar; keine Konto-Kennung wird angezeigt |
| **Blockierung aufgehoben (`204`)** | Hinweis „Blockierung aufgehoben.“ | Der Knopf „Blockieren“ erscheint wieder |
| **Blockieren nicht erlaubt (`400`/`401`/`403`/`404`/`409`)** | `400` → „Den eigenen Aushang kannst du nicht blockieren.“; `401` → Weiterleitung zu A1 (`/anmelden.html`); `403` → „Zum Blockieren brauchst du ein Konto mit bestätigtem Ort.“; `404` → „Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.“; `409` → „Zwischen euch besteht bereits eine Blockierung.“ | Satz in einfacher Sprache mit technischem Code klein darunter (M16); der Dienst entscheidet |
Nach E-MYS-70 beginnt der Zusage-Knopf nach dem Neuladen wieder als „Ich mache mit“; ein erneuter Griff antwortet `200` (keine zweite Zusage), und es gibt **keinen** Merker im `localStorage` `[ENT]`.

### 5.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Beitrag → Hauptaktion → Antworten → weitere Aktionen.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen auch für Tastatur und Screenreader verständlich.
- Bei 320 Pixeln kein horizontales Rollen; bei geöffneter Bildschirmtastatur bleiben Eingabe und Senden erreichbar.

## 6. A1 Ankommen — Detail

### 6.1 Zweck und Zugriff

- **Zweck:** Konto anlegen, E-Mail bestätigen, anmelden, Passwort zurücksetzen und abmelden — der Einstieg in ein Konto, ohne öffentliche Inhalte zu sperren.
- **Zugriff:** Gast; ohne Konto lesbar und bedienbar, kein Zwang. Öffentliche Verweise öffnen weiterhin ohne Anmeldung (siehe A2/A3). Erst geschützte Handlungen verlangen eine gültige Sitzung (V4).
- **Bindung:** Die Ansicht bindet an die Endpunkte aus `MYS-03-03` unter `/api/mys/v1/konto` und an die Sitzung als httpOnly-Cookie `mys_sitzung` (E-MYS-06). Die Endpunkte werden nicht umbenannt.

### 6.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** „Ankommen“ · Ort („Orsbeck“) · Zustand (mys/RWI) · Rückweg zur Nachbarschaft.
2. **Wege:** drei ruhige Reiter/Wege — „Anmelden“, „Konto anlegen“, „Passwort vergessen“; der gewählte Weg bleibt sichtbar.
3. **Anmelden:** E-Mail · Passwort · Schalter „Angemeldet bleiben“ · Knopf „Anmelden“ · Verweis „Passwort vergessen?“.
4. **Konto anlegen:** E-Mail · Passwort · Anzeigename · Ort (ein Suchfeld: Ziffernfolge = PLZ, sonst Ortsname) · Knopf „Konto anlegen“.
5. **E-Mail bestätigen:** Hinweis nach dem Anlegen („Wir haben dir eine E-Mail geschickt“) · Feld für den Bestätigungs-Token aus der E-Mail · Knopf „Bestätigen“.
6. **Passwort vergessen:** E-Mail · Knopf „Link anfordern“ · danach neutrale Rückmeldung ohne Auskunft, ob die E-Mail zu einem Konto gehört.
7. **Neues Passwort:** Feld für den Token aus der E-Mail · neues Passwort · Knopf „Passwort speichern“.
8. **Abmelden:** Knopf „Abmelden" im Konto-Bereich; nach dem Abmelden Rückkehr zu A1. „Abmelden" steht in A1 und in A6 „Mein Konto" (E-MYS-62, E-MYS-63). Im Zustand „Angemeldet als …" bietet A1 zusätzlich den bedienbaren Verweis „Mein Konto" auf `/konto.html`; der Knopf „Abmelden" bleibt.

### 6.3 Unterschiede am Rechner

- Zweispaltig: links der gewählte Weg (Anmelden, Konto anlegen, Passwort), rechts eine ruhige Seitenspalte mit kurzer Erklärung („Warum ein Konto?“) und dem Rückweg zur Nachbarschaft.
- Die drei Wege bleiben als Reiter sichtbar; der Ort im Kopf bleibt sichtbar.
- Nach erfolgreicher Anmeldung führt der Weg zurück zur zuvor geöffneten Ansicht, ohne Zwang zu einer bestimmten Seite. Der Rückweg ist `/anmelden.html?weiter=<pfad>` mit der Vorgabe `/`; angenommen werden nur Pfade der eigenen Anwendung, kein fremder Ursprung (E-MYS-62).

### 6.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | „Konto anlegen“ | E-Mail, Passwort, Anzeigename und Ort wählen; Konto wird angelegt, Bestätigungs-Token wird per E-Mail verschickt |
| 2 | „E-Mail bestätigen“ | Token aus der E-Mail eingeben; E-Mail wird bestätigt |
| 3 | „Anmelden“ | E-Mail und Passwort; bei Erfolg wird die Sitzung als httpOnly-Cookie `mys_sitzung` gesetzt |
| 4 | „Angemeldet bleiben“ | Wahl vor dem Anmelden; sendet **nur** die Gerätekennung (`geraeteKennung`), die Sitzungsdauer setzt der Dienst fest, der Browser verlängert nichts (E-MYS-62) |
| 5 | „Passwort vergessen?“ | E-Mail anfordern; neutrale Rückmeldung ohne Auskunft über Kontobestand |
| 6 | „Passwort speichern“ | Token und neues Passwort; danach erneut anmelden |
| 7 | „Abmelden" | Sitzung beenden, Cookie löschen, Rückkehr zu A1; „Abmelden" steht in A1 und in A6 „Mein Konto" (E-MYS-62, E-MYS-63) |
| 8 | „Mein Konto" | Bedienbarer Verweis auf `/konto.html` im Zustand „Angemeldet als …"; der Knopf „Abmelden" bleibt |

### 6.5 Datenbindungen

- **Ausgelieferte Feldnamen der Anfragen (E-MYS-62):** `email`, `passwort`, `anzeigename`, `ortId`, `geraeteKennung`, `token`, `neuesPasswort` — genau die JSON-Namen der Datensätze in `src/Mys.Web/KontoEndpunkte.cs`, keine Umbenennung, keine neuen Felder.
- **Konto anlegen:** `POST /api/mys/v1/konto/registrierung` mit E-Mail, Passwort, Anzeigename und Ort (`OrtId`); Antwort `201` mit Konto- und Bestätigungskennung. Fehler `400` (Eingabe/Ort fehlt) und `409` (E-Mail bereits vergeben) werden in einfacher Sprache gezeigt.
- **Eigenes Konto lesen:** Der Kopf (A1/A2) bezieht den eigenen Anzeigenamen, den Heim-Ort und den Ortszugehörigkeits-Zustand aus `GET /api/mys/v1/konto` (E-MYS-56). Nach erfolgreicher Anmeldung liest die Seite den Kopfzustand über `GET /api/mys/v1/konto`, nicht aus der Anmeldeantwort (E-MYS-62).
- **E-Mail bestätigen:** `POST /api/mys/v1/konto/bestaetigung` mit Token; Antwort `204` oder `400` (Token ungültig, abgelaufen oder verbraucht).
- **Anmelden:** `POST /api/mys/v1/konto/anmeldung` mit E-Mail, Passwort und optionaler Gerätekennung; Antwort `200` mit Konto-, Sitzungskennung und Gültigkeit; Sitzung als httpOnly-Cookie `mys_sitzung` (E-MYS-06). Fehler `401` wird allgemein gehalten („E-Mail oder Passwort ist falsch, oder das Konto ist gesperrt“).
- **Abmelden:** `POST /api/mys/v1/konto/abmeldung`; Antwort `204`, Cookie wird gelöscht.
- **Passwort-Reset anfordern:** `POST /api/mys/v1/konto/passwort-reset` mit E-Mail; Antwort `202` ohne Auskunft, ob die E-Mail zu einem Konto gehört, und ohne Token in der Antwort.
- **Testbetrieb-Link:** Bei `MeetYourStreet:Testbetrieb=true` zeigt A1 im Schritt `bestaetigen`/`neu` den Link aus `bestaetigungsLink`/`resetLink` als „Testbetrieb: Bestätigungslink öffnen“; sonst nichts.
- **Schritt und Token aus der Adresse:** `anmelden.js` übernimmt in `init()` die Adressparameter `schritt` (`bestaetigen` oder `neu`) und `token` und öffnet den passenden Schritt mit gefülltem Token.
- **Passwort-Reset abschließen:** `POST /api/mys/v1/konto/passwort-reset/bestaetigen` mit Token und neuem Passwort; Antwort `204` oder `400` (Token ungültig); danach erneut anmelden.
- **Ortssuche:** ein Suchfeld; Ziffernfolge (Leerzeichen erlaubt) → `GET /api/mys/v1/orte?land=DE&plz=`, sonst `?land=DE&name=` (E-MYS-53, E-MYS-57, E-MYS-127).
- **Keine Fachlogik im Browser:** Prüfung von E-Mail, Passwort, Token und Rechten erfolgt im Dienst; der Browser zeigt und schickt nur.

### 6.6 Rechte und Sichtbarkeit

- Gast: alle Wege in A1 bedienbar; öffentliche Inhalte bleiben ohne Konto lesbar.
- Keine Auskunft, ob eine E-Mail zu einem Konto gehört (Passwort-Reset bleibt neutral).
- Keine Anzeige von Passwörtern; Eingaben werden nicht im Klartext gespeichert.
- Sichtbar: gewählter Weg, Ort im Kopf, Zustand (mys/RWI), Rückweg zur Nachbarschaft.
- Nicht sichtbar: Kontodaten vor erfolgreicher Anmeldung, Token in der Antwort, Lesebestätigung oder „zuletzt online“ (U8, M19).

### 6.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Noch kein Konto? Leg eins an.“ | „Konto anlegen“ anbieten; Anmelden bleibt sichtbar |
| **Lädt** | Ruhiger Platzhalter („Einen Moment …“) | Kein leerer Bildschirm; Knopf gesperrt, bis Antwort da ist |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; bei `401` allgemeiner Hinweis, bei `409` Hinweis auf bestehendes Konto |
| **Gefüllt** | Gewählter Weg mit Formular und Rückmeldung | Nach Erfolg klare Bestätigung und Weiterweg (z. B. zur Nachbarschaft) |

### 6.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Wege → Formularfelder → Aktion → Rückweg.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen (Erfolg, Fehler) auch für Tastatur und Screenreader verständlich angekündigt.
- Bei 320 Pixeln kein horizontales Rollen; bei geöffneter Bildschirmtastatur bleiben Eingabe und Senden erreichbar.
- **M46 Installation:** A1 verlangt keine Installation; die Ansicht funktioniert im Browser und in der Installation gleich.
- **M48 Fremdeinbau:** A1 setzt keinen Quelltext des Wirts voraus und keine fremden Speicher voraus.

## 7. A6 Mein Konto — Detail

### 7.1 Zweck und Zugriff

- **Zweck:** Anzeigename und Ort verwalten, Erscheinungsbild wählen, Sitzungen einsehen und abmelden, Wohnort wechseln und das Konto löschen.
- **Zugriff:** Nachbar mit gültiger Sitzung (V4). Ohne gültige Sitzung führt der Weg zu A1; ein vorhandenes Cookie allein ist kein Recht. Gesperrte oder gelöschte Konten werden abgewiesen.
- **Bindung:** Die Ansicht bindet an die Endpunkte aus `MYS-03-03` unter `/api/mys/v1/konto` und an die Sitzung als httpOnly-Cookie `mys_sitzung` (E-MYS-06). Die Endpunkte werden nicht umbenannt.

### 7.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** „Mein Konto“ · Ort („Orsbeck“) · Zustand (mys/RWI) · Rückweg zur Nachbarschaft.
2. **Anzeigename:** aktueller Name · Feld zum Ändern · Knopf „Speichern“.
3. **Ort und Zugehörigkeit:** aktueller Ort · „Ort wechseln“ (ein Suchfeld: Ziffernfolge = PLZ, sonst Ortsname) · Hinweis auf offene Ortsbestätigung mit Knopf „Ortszugehörigkeit bestätigen“.
4. **Voreinstellungen:** Art, Ort (nur Anzeige), Zeitfenster, Empfängerkreis · Knopf „Voreinstellungen speichern“.
5. **Erscheinungsbild:** Wahl „Hell“ / „Dunkel“ (U5); örtliche Wahl ohne Kontozwang, bleibt erhalten.
6. **Sitzungen:** Liste der Sitzungen mit Gerät, zuletzt gesehen, gültig bis; je Sitzung „Abmelden“; darunter „Alle Sitzungen abmelden“.
7. **Konto löschen:** deutliche Warnung („Das Konto wird gelöscht. Das lässt sich nicht rückgängig machen.“) · einfache Bestätigung (z. B. Eingabe eines Bestätigungswortes) · Knopf „Konto endgültig löschen“.
8. **Abmelden:** Knopf „Abmelden“ am Ende; Rückkehr zu A1.

### 7.3 Unterschiede am Rechner

- Zweispaltig: links Anzeigename, Ort und Erscheinungsbild, rechts Sitzungen und Kontolöschung.
- Die Warnung zur Kontolöschung bleibt ruhig, aber deutlich sichtbar; die Bestätigung ist nicht vorausgewählt.
- Der Ort im Kopf bleibt sichtbar; der Rückweg zur Nachbarschaft bleibt in einem Griff.

### 7.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Anzeigename ändern | Neuer Name wird gespeichert; sichtbar in Beiträgen und Antworten |
| 2 | „Ort wechseln“ | Wohnortwechsel anstoßen; offene Ortsbestätigung wird angezeigt |
| 3 | „Ortszugehörigkeit bestätigen“ | Offene Bestätigung abschließen; Ort wird zur bestätigten Zugehörigkeit |
| 4 | Erscheinungsbild „Hell“ / „Dunkel“ | Örtliche Wahl, bleibt erhalten, ohne Kontozwang (U5) |
| 5 | Sitzungsliste ansehen | Geräte, zuletzt gesehen, gültig bis; widerrufene Sitzungen gekennzeichnet |
| 6 | „Abmelden“ (je Sitzung) | Diese Sitzung wird beendet |
| 7 | „Alle Sitzungen abmelden“ | Alle Sitzungen des Kontos werden beendet; Cookie wird gelöscht |
| 8 | „Konto endgültig löschen“ | Nach deutlicher Warnung und einfacher Bestätigung wird das Konto gelöscht; Cookie wird gelöscht |

### 7.5 Datenbindungen

- **Eigenes Konto lesen:** „Mein Konto“ (A6) bezieht den eigenen Anzeigenamen, den Heim-Ort und den Ortszugehörigkeits-Zustand aus `GET /api/mys/v1/konto` (E-MYS-56); die offene Ortsbestätigung kommt aus `GET /konto` (`ortsbestaetigungId`), der Knopf ist damit auch nach einem Neuladen bedienbar.
- **Anzeigename:** Anzeige des aktuellen Namens; Änderung über `POST /api/mys/v1/konto/anzeigename` mit `anzeigename`; der Dienst trimmt den Namen serverseitig; Antwort `204` oder `400` (leerer Name); Fehler werden in einfacher Sprache gezeigt.
- **Wohnortwechsel:** `POST /api/mys/v1/konto/wohnort` mit `neueOrtId` und optionalem `weg`; Antwort `200` mit Konto- und Bestätigungskennung.
- **Ortszugehörigkeit bestätigen:** `POST /api/mys/v1/konto/ortsbestaetigung` mit `bestaetigungId` und `ortId`; Antwort `204` oder `400` (Bestätigung ungültig oder abgelaufen).
- **Erscheinungsbild:** örtliche Wahl (U5), kein Konto-Endpunkt nötig; bleibt erhalten.
- **Sitzungen:** `GET /api/mys/v1/konto/sitzungen`; Antwortliste mit `sitzungId`, `geraetKennung`, `erstelltAm`, `zuletztGesehenAm`, `gueltigBis`, `widerrufenAm` und `widerrufenGrund`; jede Zeile wird mit ihrer `sitzungId` bedient.
- **Sitzung abmelden (je Gerät):** `DELETE /api/mys/v1/konto/sitzungen/{sitzungId}`; Antwort `204`, sonst `404`; widerruft die genannte Sitzung, auch wenn sie nicht die eigene ist; war es die eigene, wird zusätzlich das Cookie gelöscht (`[ENT]`, `docs/entscheidungen.md` E-MYS-64).
- **Abmelden:** `POST /api/mys/v1/konto/abmeldung`; Antwort `204`, Cookie wird gelöscht.
- **Alle Sitzungen abmelden:** `POST /api/mys/v1/konto/abmeldung/alle`; Antwort `204`, Cookie wird gelöscht.
- **Kontolöschung:** `DELETE /api/mys/v1/konto/konto`; Antwort `204` oder `404` (Konto nicht gefunden); Cookie wird gelöscht.
- **Keine Fachlogik im Browser:** Rechte, Sitzungsgültigkeit und Löschfolgen prüft der Dienst (V4).

### 7.6 Rechte und Sichtbarkeit

- Nur der angemeldete Nachbar sieht seine eigenen Kontodaten und Sitzungen; fremde Konten sind nicht sichtbar.
- **M45 Rechtewechsel:** Nach Abmelden, Sperre, Sitzungsende oder Kontowechsel sind keine alten Kontodaten, Sitzungen oder Namen mehr sichtbar; die Ansicht führt zu A1.
- **M48 Fremdeinbau:** A6 setzt keinen Quelltext des Wirts voraus und keine fremden Speicher voraus.
- Sichtbar: aktueller Ort, offene Ortsbestätigung, Sitzungsliste, deutliche Löschwarnung.
- Nicht sichtbar: Passwörter, fremde Sitzungen, Lesebestätigung oder „zuletzt online“ (U8, M19).

### 7.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Noch keine weiteren Sitzungen.“ | Aktuelle Sitzung bleibt sichtbar; „Abmelden“ anbieten |
| **Lädt** | Ruhiger Platzhalter („Kontodaten werden geladen …“) | Kein leerer Bildschirm; Knöpfe gesperrt, bis Antwort da ist |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; bei `401` Weiterleitung zu A1 |
| **Gefüllt** | Anzeigename, Ort, Voreinstellungen, Erscheinungsbild, Sitzungen, Löschbereich | Änderungen mit klarer Rückmeldung; Sitzungsliste aktuell |

### 7.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Anzeigename → Ort → Voreinstellungen → Erscheinungsbild → Sitzungen → Löschbereich → Abmelden.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen auch für Tastatur und Screenreader verständlich angekündigt.
- Die Kontolöschung löst nicht versehentlich aus: deutliche Warnung, einfache Bestätigung, Knopf nicht vorausgewählt.
- Bei 320 Pixeln kein horizontales Rollen; bei geöffneter Bildschirmtastatur bleiben Eingabe und Senden erreichbar.

### 7.9 Meine Voreinstellungen

Gebaut mit `MYS-12-08` (E-MYS-152). Ergänzt A6 um einen Abschnitt **„Meine Voreinstellungen"** für neue Beiträge:

- **Bezug/Art:** `art` (wie die neun Arten auf A4, Standard `nicht_bestimmt`).
- **Ort:** `ortId`/`ortName` (leer = Heimatort).
- **Zeitfenster:** `zeitVon`/`zeitBis` (`HH:mm`, leer = keine Vorbelegung).
- **Reichweite:** `empfaengerkreis` (`heimatort` | `nachbarschaft`); bestimmt, wem der Beitrag in Liste und Suche angeboten wird — nicht, wer ihn mit der Adresse lesen kann (gebaut mit `MYS-12-14`).
- **Umkreis (Radius):** `[VOR]` — ein Radius in Kilometern für die Nachbarschaft (Vorgabe aus dem Ortskatalog, je Konto änderbar); Umsetzung in `MYS-13-08`.

Die Voreinstellungen sind jederzeit änderbar und gelten für **neue** Beiträge; bestehende bleiben wie sie sind (Hinweis in der Ansicht: „gilt für neue Beiträge, bestehende bleiben wie sie sind"). Sie sind nie Pflicht — wer nur Text schreibt, sendet gültig. Die Bindung an `GET/PATCH /api/mys/v1/konto/voreinstellungen` (docs/01 § 11) steht; die Chips in A4 (§ 12.9) binden jetzt an `GET/PATCH /api/mys/v1/konto/voreinstellungen`; die Seite „Meine Voreinstellungen" in A6 bindet an dieselben Endpunkte (gebaut mit `MYS-12-08`, E-MYS-152).

## 8. Gemeinsame Zustände und Störungen

- **RWI-Ausfall:** Hinweis im Kopf; bekannte Ortsbeiträge über mys lesbar; keine vollständige Umkreissuche; RWI-Ausfall ist weder SignalR- noch Netzausfall (M01).
- **Unterbrochene Echtzeit:** Anwendung bedienbar; REST bleibt maßgeblich; Wiederanschluss mit wachsenden Abständen; Abgleich nach Wiederkehr; keine unberechtigten Hinweise nach Rechtewechsel (M44, M45).
- **Fehlendes Netz:** neutrale Ersatzseite nur bei echtem Netzfehler; kein Versand und keine Warteschlange ohne Netz; keine privaten Speicherreste; Serverfehler bleiben erkennbar (M47).
- **Neue Beiträge:** „Neue Beiträge anzeigen“ statt Sprung der Leseposition (M43).
- **Gelöschte Elternbeiträge:** neutraler Platzhalter ohne Namen und Text; Antworten bleiben erhalten (BEITRAG-01).
- **Rechtewechsel:** Nach Austritt, Sperre, Sitzungsende oder Kontowechsel keine unberechtigten Hinweise, Inhalte oder alten Antworten (M45).

## 9. Gedankliche Gegenproben (geplante Prüfungen)

Diese Gegenproben sind **geplant**; es liegen keine Geräteergebnisse vor. Sie werden in WP-06 und WP-06a–06e ausgeführt.

1. **Gast öffnet geteilten Beitrag:** Der Beitrag öffnet sich ohne Konto und ohne Installation; Empfängerkreis ist sichtbar; öffentliche Antwort, Zusage, Beitritt und privater Kontakt sind getrennt; kein Zwang zu Konto oder Installation.
2. **Nachbar wechselt Ort und kehrt zurück:** Der Ort im Kopf ändert sich; der Rückweg gelingt in einem Griff; der gewählte Ort bleibt beim Wechsel zwischen den öffentlichen Bereichen erhalten.
3. **Hilfegesuch und Initiative aus Orsbeck:** „Ich helfe“ sendet eine Kontaktanfrage nach M23, ohne öffentliche Nennung der helfenden Person; „Ich mache mit“ ist eine Zusage, kein Beitritt; die Initiative entsteht aus dem Aushang, öffentliche Antworten bleiben, ein gelöschter Ursprungsbeitrag wird nicht wiederhergestellt.
4. **320 Pixel Breite mit Bildschirmtastatur:** kein horizontales Rollen; Eingabe und Senden bleiben erreichbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
5. **Konto anlegen und bestätigen (A1):** Registrierung mit E-Mail, Passwort, Anzeigename und Ort; Bestätigungs-Token aus der E-Mail; danach Anmeldung mit httpOnly-Cookie `mys_sitzung`; ohne Bestätigung keine Anmeldung; Fehler `409` bei vergebener E-Mail in einfacher Sprache.
6. **Passwort-Reset (A1):** Anfordern liefert neutrale Rückmeldung ohne Auskunft, ob die E-Mail zu einem Konto gehört, und ohne Token in der Antwort; Abschluss mit Token und neuem Passwort; danach erneut anmelden.
7. **Wohnortwechsel und Ortsbestätigung (A6):** `POST /wohnort` erzeugt offene Bestätigung; `POST /ortsbestaetigung` schließt sie ab; der Ort im Kopf ändert sich; ohne gültige Sitzung führt der Weg zu A1.
8. **Sitzungen und Abmelden (A6):** `GET /sitzungen` zeigt Geräte und Gültigkeit; „Abmelden“ beendet eine Sitzung, „Alle Sitzungen abmelden“ beendet alle und löscht das Cookie; danach sind keine alten Kontodaten sichtbar (M45).
9. **Kontolöschung (A6):** Deutliche Warnung und einfache Bestätigung; versehentliches Auslösen ist ausgeschlossen; nach `DELETE /konto` ist das Konto gelöscht, das Cookie gelöscht und der Weg führt zu A1.
10. **Erscheinungsbild (A6):** Hell/Dunkel ist örtlich wählbar, bleibt erhalten und verlangt kein Konto (U5).
11. **Aushang mit nur Text (A4, E-MYS-139):** Wer nur Text eingibt und „Speichern“ drückt, erzeugt einen gültigen Aushang mit `art = nicht_bestimmt`, ohne Ort und ohne Zeit; A2/A3 zeigen dann kein Art-Abzeichen, keine Orts- und keine Zeitzeile. Mit gesetztem Ort erscheint „Ort: <ortNennung>“ (oder „Standort: <lat>, <lon>“), mit gesetzter Zeit „Zeit: <Datum, Uhrzeit>“ in Ortszeit des Browsers.

## 10. Offene Entscheidungen

| Nr. | Punkt | Stand | Vorschlag | Blockiert |
|---|---|---|---|---|
| UI-01 | Genaue API-Endpunkte für Ortstreffpunkt, Beitrag und Antworten | `[ENT]` | bestätigt und gebaut: `docs/01-mys-schnittstelle.md` § 2 (Ortstreffpunkt, Beitrag und Antworten); eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-18): `beitrag.html` `1762aacfea534ee650ce3652f9a400748937ad93ea23d5ae7796a56ee195141a`, `beitrag.js` `77fbe9a289569ff52069c20d59d2ca9fc687143181eba8259861f55def0f52bf`, `termine.html` `486940c4b24e5ac8356f9a25b86c5205e9fab37f0adb955a47f8c4825283e9af`, `sw.js` Fassung `v19` `005c6453413030dc716377174d9de9d5118b75d5ec57b5f31c2fe93159201e85` | — |
| UI-02 | Fassung und Prüfsumme von Bootstrap, Alpine.js und SignalR | `[ENT]` | Bootstrap 5.3.3 (`bootstrap.min.css`, `bootstrap.bundle.min.js`) und Alpine.js 3.14.8 (`alpine.min.js`) örtlich unter `wwwroot/lib/`; SHA-256: `bootstrap.min.css` `c9d46529986380c16f66d457befee50bfe41013bf3386a3b5ee1b01d6c78c6e7`, `bootstrap.bundle.min.js` `36a86aaba7ad4a1680b7a33d984a2d8322ac7d67ec9be73ceb5bbcd04da37959`, `alpine.min.js` `a3cf9bfec9f527562884363b75fb11a64e967203e3504c6f09ee60cff2ca3df8`; URL-Vorkommen in Kommentaren und SVG-Namespace wegen ZM8/P5 entfernt, Funktion unverändert; SignalR 10.0.11 (`signalr.min.js`) örtlich unter `wwwroot/lib/signalr/`; SHA-256: `signalr.min.js` `bca54a930782788f62971d90b75328dceffbbe061c09de4f1f31b20e45b5aa5e`; URL-Vorkommen in Kommentaren und Protokollprüfung (funktionsgleich aufgeteilt) wegen ZM8/P5 entfernt, Funktion unverändert; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-07): `beitrag.html` `43161dcf18ac9cb2c41903a77673895df4ae954fb3fbf1ad9db80f60b440f49e`, `beitrag.js` `0c9d1a1e997a25349c63a1054cfdcee73764571b61e639b64645354ed5a956f8`, `app.css` `f937a1aa08db7875a2640ee5fa1c145575e71e290a1883dfd8b08afc4e6b13a9`, `sw.js` Fassung `v10` `58e071d47f923ace6e33217afacc6dcc0b0eaf78d1ac03ddb8e30cf3a33ac73d`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-08): `konto.html` `7070b5692e1988fdebd816e4aa2be90c5bf05051e4611e132876337f7dbdd1c0`, `konto.js` `3833700c2101ae0cafad8fe2b0a2c7973855edbf287f0d95a739c3333f9e7ebd`, `sw.js` Fassung `v11` `0f9fca8be539a776ca6087b0adc7ebf9eb19564e21df9d58d254210e3035cff4`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-11): `index.html` `e4c4e27f362485de4d02ab90628469b0d272023f36953730b5349b3ccbd0191a`, `app.js` `eb204bebc10030f46afd5494b8a74a1274d388346052bdfae225d92b0e28816c`, `sw.js` Fassung `v12` `9ff7fd8b504ee002795d00136f1e9ca65cc2ceec5141dc0ebed94e759e46effa`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-12): `index.html` `04982d18f38369a75ff369cd4083decf35571fdfffd81cfd141c4804ae226b7b`, `schreiben.html` `36c733a03c425b30bfc4e35fe60273ee28fd9109930eae0e9319eef21a816205`, `schreiben.js` `7c125ee7e092cbdd9ba43879b914ecdb3dde2210c04994e6f208c2e50eba6680`, `sw.js` Fassung `v13` `a9d730c397dc0d06b1554ff7276382b094e569e49e3a8b5d997056cdaa9ed1ca`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-13): `beitrag.html` `0055468657c175a815f3ddf2033a825c26c9db172bc426169afb63505148145a`, `beitrag.js` `b46b08890d573a9c637cab2a0871907c7167e4956153485a8f65dc85aa4ded0b`, `sw.js` Fassung `v14` `a77857fc2dee78786332d6374e12dc9090c8302721762a98cf8c2a41864b6063`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-14): `schreiben.html` `4a8fa0b7f8553ef49e4102f24a240b4bbd0334ef5b60f999b3b3d01b9d4728e7`, `konto.html` `a6238ceca41e28d42f035bbc08ab4c49a95f6d6b0887d553fd51660029b960cf`, `sw.js` Fassung `v15` `67cedfdfedc79ae59edfeaaf6c7d4017bf94b6ba91c1a58a462805a4b9d575b0`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-15): `beitrag.html` `efc613d97d3ea88a3d7cec4682988c1aedda82e2e49510298c2744651b87bdbd`, `beitrag.js` `1efaab9fb2a52d776c803917c859f39681eb8c793c991d6401756a3a01525abd`, `gespraeche.html` `0449a2898c405b22cafcd9dab7000a87a88800c4c76eb31d8af7a02636699d74`, `sw.js` Fassung `v16` `04423239849c1195971c74c8fb346d27650badd723eefd1224308cb58d4edb62`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-16): `index.html` `a1085f70e9492205217469839be4c5e0b5ce46493afcd674624ad986520c3b25`, `app.js` `0e981ea05e1924020f721384615725f6cebb9a7260ea4ebe1aa2f8b838123aad`, `sw.js` Fassung `v17` `91a1f8bb82c41311f4fd18ef3251a262fac47f7eb27af2896d25cc4a23edb7a7`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-17): `schreiben.html` `78513b95f71e760603522eaf64c8a7b1c7a02d0a114a4c48db3fc623e08dbdcb`, `schreiben.js` `3b1b54c2d6d19452b20380a824c5fc6a51b825109f05012136c91a3be50cda8b`, `termine.js` `e477873937b313a1f5aadf8d9e695ea7a647025f02606744dc1f913d0755f186`, `sw.js` Fassung `v18` `7b347fc5101647907546c41efecc89be62d8d55ff3fff651c4312f4fb80a2132`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-19): `beitrag.html` `37bb126f52ac0451ceb57e263bd6fe3890a6babd15ada3b39d4cb431c335a3c4`, `beitrag.js` `7bc72acae62faa8f195e09259bb074185815ae8d1ce25049d179cc5b9e3f5f03`, `sw.js` Fassung `v20` `6235169d834b5e39bbbbf4a874f436cbfef3e1014078624b07d26f947a1c55e9`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-21/12-22): `index.html` `83356bc0aea02818da8b3c8f9bdcd307812a38ae8afe25779182187a3ddc753f`, `sw.js` Fassung `v20` `6235169d834b5e39bbbbf4a874f436cbfef3e1014078624b07d26f947a1c55e9`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-23): `index.html` `b9abb1bb87b69ab5ea02e9b6118a37cf7b6d6331b7cfd1ad9c8c6c02af2864a6`, `sw.js` Fassung `v20` `6235169d834b5e39bbbbf4a874f436cbfef3e1014078624b07d26f947a1c55e9`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-24): `index.html` `1577006378d411143edd2ea1f4a8d38ee43c11a026cab678dbcac98792024991`, `sw.js` Fassung `v20` `6235169d834b5e39bbbbf4a874f436cbfef3e1014078624b07d26f947a1c55e9`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-25): `kontaktanfragen.html` `03a9aaeecc2b029c784526f38f6d85330d45858b0f62bd748285a61795bd7936`, `kontaktanfragen.js` `6fc899a47228cca326df52e69fb83dbeaada78aa33c58115f23f17bed7a42dd3`, `index.html` `0839a0b285ebf2b75913fc8c2b00f3abdea7dd47804518df42689016b92feb3e`, `gespraeche.html` `aa07d1e2d74fd4b1459e5d0d0f7c0388bfb1233735f4b2a3d1b65e0f01cb7523`, `sw.js` Fassung `v21` `3c575050568b0a9d888b3411d32c3fa658d012c8be8403b979fd453bad05a10d`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-26): `blockierungen.html` `5543652e48d299ec0c9e051d02df19f7c1e07e7d06ba745349c4cf268b876c21`, `blockierungen.js` `66f5380a542b66410ffd54e5198b143febadd20d46bfb4506a3f1d10ca2abf33`, `konto.html` `81f689dfa2ba285ef0270d20728ee85f6c6a02fbadeace6f58d3b6a50eb9e084`, `sw.js` Fassung `v22` `b1006fd181fb82b097e07fc18248906312aa01bfa542fd2053a717fdfe23c69e`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-27): `beitrag.html` `1ecdb7b47c5a28e6347a624224d4393b17c5a70a6eafd0276ca7d60ed1a62e93`, `beitrag.js` `915b98786516575e343178756493b11ce0d2298c1ad3fbd48a4847c81a458470`, `sw.js` Fassung `v23` `d54791f0c6934b3a933087e5c71932547987f0ff4a81b435d8dc1677e7efe6be`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-30): `index.html` `948b8a862d9a3ba429b55a0f226536861ccee5fbd47172b3fa9dec23d4a1cbe9`, `app.js` `58ac449fdb81c49dcd75e1d259c78fba6794fb9f6097ef3ef6036857a9170df2`, `sw.js` Fassung `v24` `a37ffaca449b580f81a90f57c696eb0ec00b101359326e1d5c87d9cbfd795db3`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-32): `index.html` `56c86381c5f574aadb5a0031a636d257585fbea23fa54ea2376810d69e62c763`, `app.js` `9d2d20e40460b3dfce170f940527d91c446d3d4dc90617d6a9aaf2c8a903607f`, `schreiben.html` `cb6530173893543b6c8e37339e03b876788805da98d4a880a91997d957d60942`, `schreiben.js` `c117a1b76cdb33041e8bd63dca0d8a2d20c8e4c41255f8067d0673e74e91f4b7`, `sw.js` Fassung `v25` `3a905286479aa5d3498f99f77f68eb2e86e3a749ffe0fb6e8fbe049a66e2a915`; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-33): `beitrag.html` `30046bb287ee4ed1981355db0f71bf4bd41ff9fb74ad44fca4a29c407ed16a1a`, `beitrag.js` `c707770d97e436178172b259db3cf3ab67ce16a711c8856644e1ad111b3f6a7a`, `sw.js` Fassung `v26` `1adbcd9f5c35dc649e8b83396c606d1d033c3c0e1a244bbc0499d4675bf9a418` | — |
| UI-03 | Genaue Beschriftung der Hauptaktion je Art | `[ENT]` | gebaut — `beitrag.html` trägt „Ich helfe“ bei `Gesuch`, „Ich mache mit“/„Zusage zurücknehmen“ bei Initiative und Termin; gebucht mit `MYS-12-13` | — |
| UI-04 | Zeitachse als Filter in A2 oder eigene Ansicht | `[ENT]` | Filter in A2 (E-MYS-52); eigene Ansicht erst bei Bedarf | — |
| UI-05 | „Danke“ ohne Speicherung | `[ENT]` | gebaut mit `MYS-12-13`: lokaler Schalter je Beitrag („Danke“ / „Danke gesagt“), nur im Arbeitsspeicher, kein Zähler, keine Anzeige bei anderen, beim eigenen Beitrag nicht sichtbar (`[ENT]` E-MYS-157) | — |
| UI-06 | Genaue Fehlermeldungen in einfacher Sprache | `[VOR]` | M16-Muster; technischer Code klein darunter | WP-06 |
| UI-07 | Endpunkt zum Ändern des Anzeigenamens | `[ENT]` | `POST /api/mys/v1/konto/anzeigename` in `MYS-03-05` festgelegt; A6 zeigt und ändert den Namen ohne offene Endpunktlücke | — |
| UI-08 | Art der einfachen Bestätigung vor Kontolöschung | `[ENT]` | bestätigt und gebaut: Eingabe des Wortes „LÖSCHEN" in ein eigenes Feld, nicht vorausgewählt; Knopf erst danach bedienbar (`docs/entscheidungen.md` E-MYS-63) | — |
| UI-09 | Anzeige der Gerätekennung in der Sitzungsliste | `[ENT]` | bestätigt und gebaut: je Sitzung Gerätekennung, zuletzt gesehen, gültig bis, widerrufene gekennzeichnet; keine Standortdaten, kein „zuletzt online" (`docs/entscheidungen.md` E-MYS-63) | — |
| UI-10 | Echtzeitanschluss der Ansichten | `[ENT]` | A2, A3, A8, A10, A10-Terminwahl und A11 laden `/lib/signalr/signalr.min.js` und `/js/echtzeit.js` (E-MYS-96). A2 lädt SignalR, Echtzeit und Bootstrap-Bundle erst nach der ersten Anzeige (E-MYS-109, WP-08b); der Echtzeit-Hinweis bleibt erhalten. A2: `board`; A3: `board`/`inbox`; A8: `inbox`; A10: `board`; A10-Terminwahl: `calendar`/`poll`; A11: `calendar`; bei `mys:abgleich` liest jede Ansicht ihren Stand neu, höchstens ein Nachziehen je Ansicht (E-MYS-98, E-MYS-99). Fassung und Prüfsumme siehe UI-02 | — |
| UI-11 | Installation (Manifest, Symbole, Seitenkopf) | `[ENT]` | statisches `manifest.webmanifest` mit relativen Adressen (`id`/`start_url`/`scope` `.`, `display: standalone`, `lang: de`, `name: MeetYourStreet`, `short_name: Nachbarschaft`, `theme_color` `#0d6efd`, `background_color` `#ffffff`); Symbole `icons/icon-192.png`, `icon-512.png` (`any`) und `icons/maskable-192.png`, `maskable-512.png` (`maskable`) sowie `icons/apple-touch-icon.png`; jede `wwwroot/*.html` lädt `manifest.webmanifest`, die Symbole, `theme-color`, die Apple-Metas und `js/pwa.js` (freiwillige Installationshilfe, kein erzwungener Hinweis) (E-MYS-100); Fassung und Prüfsummen der Symbole: `icon-192.png` `54914a52936e31707928e3a9496b952f7b8482f94ba059a053593c70a4655437`, `icon-512.png` `32ca6d3b181cece5a2c3c84d27908eacf4ec056f7da32e9329ab040327d98f96`, `maskable-192.png` `385f63b420ce3e50f0d586b3505a810578a6276923332c1a70a63dbd4f466bae`, `maskable-512.png` `3982e19de1a40fd574b8ffb4f6301ad4393f683335f52f982bab86eb7ed68396`, `apple-touch-icon.png` `d41ff8e15565b802ad93c52a0eb8165959ec52ca2a939f5c788ee681a134377f` | — |
| UI-12 | Netzausfall und Versionswechsel | `[ENT]` | `sw.js` im Anwendungsstamm, relative Registrierung in `js/pwa.js` (sicherer Ursprung); Speicherfreigabe als Positivliste eigener Programmdateien und `offline.html`; Navigation netz-zuerst, Ersatzseite nur bei echtem Netzfehler (kein Ersatz bei HTTP 4xx/5xx); keine HTML-Ansichtsseiten, keine `/api/…`-, SignalR- oder Anmeldeantworten im Speicher; getrennte Fassungsspeicher `mys-app-<n>`, beim Übernehmen nur eigene alte löschen; neue Fassung wartend mit schließbarem „Aktualisieren"-Hinweis, kein erzwungenes Neuladen (E-MYS-101, E-MYS-102); **Pflichtregel (E-MYS-127):** Bei jeder Änderung an einer gelisteten Programmdatei `FASSUNG` erhöhen; sonst liefert der Browser die alten Dateien aus; die Vollständigkeit der Positivliste ist durch einen Prüffall gegen den tatsächlichen Dateibestand abgesichert (`tests/Mys.Tests/PwaOfflineTests.cs`, `PositivlisteIstVollstaendig`, `PositivlisteHatKeineTotenEintraege`; die Liste führt auch `icons/icon.svg`, Fassung `v3`) | — |
| UI-13 | Einbaupfad unter wechselndem Unterpfad | `[ENT]` | Wirt bestimmt den Einbaupfad (`MeetYourStreet:Pfadbasis`, `UsePathBase`); alle eigenen Adressen der Oberfläche relativ (HTML-Verweise ohne führenden Schrägstrich, „Zurück" = `./`); API-Basispfad einmal in `app.js` aus dem Seitenverzeichnis abgeleitet, `js/echtzeit.js` nutzt denselben; vorhandene Routen `/api/mys/v1/...` unverändert (E-MYS-103) | — |
| UI-14 | Anzeige von Art, Ort und Zeit in A2/A3 | `[ENT]` | Art-Abzeichen nur bei `art ≠ nicht_bestimmt`; „Ort: <ortNennung>“ nur wenn gesetzt, sonst bei Koordinaten „Standort: <lat>, <lon>“ (Punkt statt Komma, 4–5 Nachkommastellen); „Zeit: <Datum, Uhrzeit>“ in Ortszeit des Browsers, nur wenn `zeitpunktAm` gesetzt; Art-Filter in A2 mit Option „nicht bestimmt“ (`nicht_bestimmt`); Bearbeiten in A3 umfasst Text, Art, Ort und Zeit (E-MYS-139) | — |
| UI-15 | Verlauf auf A3 | `[ENT]` | Antworten inline (eine Ebene eingerückt unter ihrer Elternantwort, tiefere Ebenen flach); Tagestrenner „Heute“/„Gestern“/`TT.MM.JJJJ` aus `veroeffentlicht_am` in Ortszeit des Browsers; Eingabezeile unten (`<textarea rows="1">`, Enter sendet, Umschalt+Enter Zeilenumbruch, Senden-Pfeil mit `aria-label="Antwort senden"`); sofortige vorläufige Antwort (Optimistic UI, „wird gesendet …“), nach `201` durch Neulesen ersetzt; keine Fachlogik im Browser | — |
| UI-16 | Relevanz-Reihenfolge des Ortstreffpunkts | `[ENT]` | feste, für alle gleiche Reihenfolge nach E-MYS-181 (letzte 24 Stunden, Lesungen, Verbundenheit, Veröffentlichungszeit); sichtbar als ein Satz über der Liste; keine persönliche Empfehlung | — |
| UI-17 | Wortwahl Treffpunkt statt Pinnwand | `[ENT]` | „Pinnwand" ist gestrichen, „Aushang" bleibt Altbegriff (E-MYS-179); Seiten heißen Treffpunkt (persönlich, Ort, Thema, Gruppe); Umsetzung in `MYS-13-03` … `13-06` | — |

## 11. Abnahme und Gegenprobe

- A1–A11 sind als Übersicht vorhanden und M43–M48 zugeordnet.
- A1–A4, A6–A9, A10 und A11 sind mit Zweck, Zugriff, Skizze für schmale Bildschirme, Unterschieden am Rechner, Reihenfolge, Aktionen, Datenbindungen, Rechten, Zuständen, Tastatur, Fokus, Kontrast und Sichtbarkeit beschrieben.
- A2 enthält die **Stichwortsuche** (M18) mit Abfrageparametern `q`, `ort_id`, `von`, `bis`, Datenbindung `treffer` und den Zuständen leer/`400`/Netzfehler; A4 enthält die **Vorlage „Wer hat Lust auf …?“** (M38) mit drei Knöpfen, die nur das Textfeld vorbelegen, und dem Hinweis zur Abholadresse.
- Die interne Terminwahl (A10, § 18) ist mit Zweck, Zugriff, Skizze, Reihenfolge und Aktionen, Datenbindungen, Rechten und Sichtbarkeit, Zuständen sowie Tastatur und Fokus beschrieben; Summen und Stimmen bleiben intern, der öffentliche Termin trägt keine Namen und Stimmen.
- A1 ist M02–M04, M27 und M46 (Installation) zugeordnet; A6 ist M02–M04, M15, M19 und M45 (Rechtewechsel), M48 (Fremdeinbau) zugeordnet.
- Die Rechtewechsel-Folge (M45) für A6 ist ausdrücklich behandelt: nach Abmelden, Sperre oder Sitzungsende sind keine alten Kontodaten mehr sichtbar.
- A1 und A6 binden an die Endpunkte aus `MYS-03-03` unter `/api/mys/v1/konto` und an die Sitzung als httpOnly-Cookie `mys_sitzung` (E-MYS-06); die Endpunkte werden nicht umbenannt.
- A6 steht ohne offene Endpunktlücke da: der Anzeigename ist über `POST /api/mys/v1/konto/anzeigename` (Erfolg `204`, Fehler `400`) gebunden; UI-07 ist `[ENT]`.
- Kein Widerspruch zu A2/A3.
- RWI-Ausfall, unterbrochene Echtzeit und fehlendes Netz sind getrennt behandelt.
- Neue Beiträge ohne Sprung der Leseposition; gelöschte Elternbeiträge ohne Namen und Text, Antworten erhalten.
- Keine Vorlagen, keine Skripte, keine erfundenen Prüfsummen.
- Quellen und Prüfsummen werden erst nach echter Prüfung eingetragen.

## 12. A4 Aushang schreiben — Detail

### 12.1 Zweck und Zugriff

- **Zweck:** einen Aushang verfassen — der Text steht im Mittelpunkt, alles andere ist freiwillig (E-MYS-139).
- **Zugriff:** Nachbar mit gültiger Sitzung und bestätigter Ortszugehörigkeit (V4). Ohne Konto oder ohne bestätigten Ort bleibt das Formular sichtbar-abgeschaltet; der Dienst prüft bei jedem Zugriff.
- **Bindung:** Die Ansicht bindet an den vorhandenen Endpunkt `POST /api/mys/v1/beitraege` (E-MYS-36, E-MYS-139) und an die Sitzung als httpOnly-Cookie `mys_sitzung` (E-MYS-06). Der Endpunkt wird nicht geändert.

### 12.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** Rückweg zur Nachbarschaft · Ort („Orsbeck“) · Zustand (mys/RWI) · Hell/Dunkel.
2. **Text:** mehrzeiliges Textfeld (10–2.000 Zeichen) mit Beschriftung, groß und oben, Autofokus.
3. **Vorlage „Wer hat Lust auf …?“ (M38):** drei Knöpfe „Spaziergang“, „Spieleabend“, „Gemeinsame Fahrt“; ein Klick belegt nur das Textfeld vor (die Art bleibt wählbar) und sendet nichts; darunter der Hinweis „Eine private Abholadresse gehört in das Gespräch, nicht in den Aushang.“
4. **Art:** Auswahl aus `nicht bestimmt` (Wert `nicht_bestimmt`, Vorbelegung) und den acht bisherigen Arten (Nachricht, Frage, Gesuch, Biete, Verschenke, Termin, Warnung, Verloren/Gefunden); die Option „Bitte wählen“ entfällt.
5. **Ort (freiwillig):** Auswahlfeld mit „Keine Angabe (mein Ort)“ (Vorbelegung, Wert leer), den Nachbarorten des Kontos (aus `GET /api/mys/v1/orte/{ort_id}/nachbarn`, Name → `ortNennung`), „Anderer Ort …“ (zeigt ein Freitextfeld 1–120 Zeichen) und „Standort/Koordinaten“ (zeigt zwei Zahlenfelder „Breite“/„Länge“ und den Knopf „Meinen Standort verwenden“; der löst die Browser-Standortabfrage nur auf Klick aus, Fehlschlag/Ablehnung als verständlicher Satz, keine Vorratsabfrage).
6. **Zeit (freiwillig):** Eingabe Datum + Uhrzeit (`datetime-local`, Ortszeit des Browsers), leer = keine Zeit, Knopf „Zeit löschen“.
7. **Empfängerkreis:** sichtbar „Öffentlich für alle“ (keine Auswahl).
8. **Aktion:** Knopf „Speichern“ (statt „Aushang veröffentlichen“); während des Sendens gesperrt mit „Wird gespeichert …“.
9. **Meldungen:** Erfolg, RWI-Ausfall (`503`) und Fehler nach E-MYS-61, technischer Code klein darunter (M16).
10. **Rückweg:** „Zurück zur Nachbarschaft“ im Kopf und in der Seitenspalte.
11. **Ohne Konto oder ohne bestätigten Ort:** Formular sichtbar-abgeschaltet mit dem Hinweis „Zum Schreiben brauchst du ein Konto mit bestätigtem Ort.“ — kein Aufruf, keine Ausnahme in der Konsole.

### 12.3 Unterschiede am Rechner

- Zweispaltig: links das Formular, rechts eine ruhige Seitenspalte mit dem Empfängerkreis und dem Rückweg zur Nachbarschaft.
- Der Ort im Kopf bleibt sichtbar; der Rückweg zur Nachbarschaft bleibt in einem Griff.
- Der Anker des Aushangs ist der Heimatort des Kontos (E-MYS-36); „Ort“ ist eine freiwillige Angabe zur Anzeige, kein Pflichtfeld.

### 12.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Text eingeben | 10–2.000 Zeichen; bleibt bei Fehlschlag stehen; Autofokus |
| 1a | Vorlage „Spaziergang“ / „Spieleabend“ / „Gemeinsame Fahrt“ | Belegt nur das Textfeld vor; die Art bleibt wählbar; sendet nichts (kein `fetch` im Vorlagenpfad, M38) |
| 2 | Art wählen | Auswahl aus `nicht bestimmt` (Vorbelegung) und den acht bisherigen Arten; keine Pflicht |
| 3 | Ort (freiwillig) wählen | „Keine Angabe (mein Ort)“ (Vorbelegung), Nachbarort, „Anderer Ort …“ (1–120 Zeichen) oder „Standort/Koordinaten“ (Breite/Länge, „Meinen Standort verwenden“ nur auf Klick) |
| 4 | Zeit (freiwillig) eingeben | `datetime-local` in Ortszeit des Browsers; leer = keine Zeit; „Zeit löschen“ leert das Feld |
| 5 | „Speichern“ | Sendet `POST /api/mys/v1/beitraege` mit `text`, `art`, `idempotenz_schluessel` und – falls gesetzt – `ort` (`{ name, lat, lon }`) und `zeitpunktAm`; wer nur Text eingibt, erzeugt einen gültigen Aushang (`art = nicht_bestimmt`, ohne Ort, ohne Zeit) |
| 6 | Erfolg (`201`, veröffentlicht) | Meldung „Dein Aushang steht jetzt in der Nachbarschaft.“, Feld geleert, Verweis „Aushang öffnen“ auf `/beitrag.html?id=<beitrag_id>` |
| 7 | RWI-Ausfall (`503`) | Meldung „Dein Aushang ist gespeichert und erscheint, sobald der Finder wieder erreichbar ist.“, Code `503` klein darunter, Feld geleert, kein Verweis auf einen noch unsichtbaren Beitrag |

### 12.5 Datenbindungen

- **Zustand im Kopf:** `GET /api/mys/v1/meta` (M01) — mys und RWI erreichbar; Hinweis bei RWI-Ausfall.
- **Eigenes Konto:** `GET /api/mys/v1/konto` (E-MYS-56) — Anzeigename, Heim-Ort und Ortszugehörigkeits-Zustand; die Vorprüfung (Konto vorhanden, `ortszugehoerigkeit_status = "bestaetigt"`) dient nur der Anzeige, geprüft wird im Dienst (V4).
- **Nachbarorte:** `GET /api/mys/v1/orte/{ort_id}/nachbarn` (M11) — nur wenn angemeldet und Ort bestätigt; Fehler still als „keine Nachbarorte“ behandeln, das Freitextfeld bleibt.
- **Aushang anlegen:** `POST /api/mys/v1/beitraege` mit `text`, `art`, `idempotenz_schluessel` und optional `ort` (`{ name, lat, lon }`) und `zeitpunktAm` (E-MYS-36, E-MYS-139). Der Schlüssel entsteht je Sendeversuch im Browser (`crypto.randomUUID()`, Rückfall über `crypto.getRandomValues`), bleibt bei Netzfehler derselbe, wird nach Erfolg verworfen und nie im `localStorage` gehalten (E-MYS-60). Der Anker ist der Heimatort des Kontos; „Ort“ ist eine freiwillige Angabe zur Anzeige.
- **Vorlage (M38):** Die drei Knöpfe setzen nur den Text im Feld `text` (Vorbelegung, kein Senden, kein neuer Endpunkt, keine Fachlogik im Browser, U2); die Art bleibt wählbar. Der Hinweis „Eine private Abholadresse gehört in das Gespräch, nicht in den Aushang.“ steht sichtbar unter den Knöpfen.
- **Erfolg (`201`):** Meldung „Dein Aushang steht jetzt in der Nachbarschaft.“, Feld geleert, Verweis „Aushang öffnen“ auf `/beitrag.html?id=<beitrag_id>` (M07). Trägt die Antwort einen anderen Zustand als `veroeffentlicht`, gilt der Satz des Ausfallfalls (gesichert, erscheint später) — der Beitrag wird nicht als veröffentlicht gezeigt (E29).
- **RWI-Ausfall (`503`):** Meldung „Dein Aushang ist gespeichert und erscheint, sobald der Finder wieder erreichbar ist.“, technischer Code `503` klein darunter (M16), Feld geleert; kein Verweis auf einen noch unsichtbaren Beitrag.
- **Fehler:** `401` und fehlende bestätigte Ortszugehörigkeit → Formular sichtbar-abgeschaltet mit dem Hinweis „Zum Schreiben brauchst du ein Konto mit bestätigtem Ort.“; `400`, `403`, `409` zeigen den Satz aus der Antwort in einfacher Sprache mit technischem Code (M16), der Text bleibt stehen.
- **Keine Fachlogik im Browser:** Rechte, Ortszugehörigkeit und Sichtbarkeit prüft der Dienst (U2, V4).

### 12.6 Rechte und Sichtbarkeit

- Gast: kein Schreiben; das Formular bleibt sichtbar-abgeschaltet.
- Nachbar mit bestätigter Ortszugehörigkeit: darf schreiben; der Anker ist die bestätigte Ortszugehörigkeit des Kontos, „Ort“ ist eine freiwillige Angabe zur Anzeige.
- Sichtbar: Empfängerkreis „Öffentlich für alle“ vor dem Senden, Ort im Kopf, Zustand (mys/RWI), Hinweis zur Abholadresse unter der Vorlage (M38).
- Nicht sichtbar: Lesebestätigung, „schreibt gerade“, „zuletzt online“ (U8, M19).

### 12.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | Formular mit Textfeld, Vorlagen, Art-Auswahl, Ort, Zeit, Empfängerkreis und Knopf | „Speichern“ anbieten |
| **Lädt** | Ruhiger Platzhalter („Wird gespeichert …“) | Knopf gesperrt, bis Antwort da ist |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; Text bleibt stehen |
| **Gefüllt** | Formular mit Rückmeldung | Nach Erfolg klare Bestätigung und Verweis „Aushang öffnen“ |
| **Erfolg (`201`, veröffentlicht)** | Meldung „Dein Aushang steht jetzt in der Nachbarschaft.“; Feld geleert | Verweis „Aushang öffnen“ auf `/beitrag.html?id=<beitrag_id>`; kein Einfügen in den Ortstreffpunkt im Browser |
| **Gespeichert, RWI-Ausfall (`503`)** | Meldung „Dein Aushang ist gespeichert und erscheint, sobald der Finder wieder erreichbar ist.“, technischer Code `503` klein darunter (M16); Feld geleert | Aushang nicht als veröffentlicht zeigen, kein Verweis „Aushang öffnen“ |
| **Nicht erlaubt (`401`/fehlende Bestätigung)** | Formular sichtbar-abgeschaltet mit Hinweis „Zum Schreiben brauchst du ein Konto mit bestätigtem Ort.“ | Kein Aufruf, keine Ausnahme in der Konsole |

### 12.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Text → Chips (Art, Ort, Zeit, Empfängerkreis) → „Senden“ → Rückweg.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen (Erfolg, Fehler) auch für Tastatur und Screenreader verständlich angekündigt.
- Bei 320 Pixeln kein horizontales Rollen; bei geöffneter Bildschirmtastatur bleiben Eingabe und Senden erreichbar.
- **M48 Fremdeinbau:** A4 setzt keinen Quelltext des Wirts voraus und keine fremden Speicher voraus.

### 12.9 Zielbild „Eingabe wie ein Chat-Client" `[ENT]`

Zielbild Stufe 2 (E-MYS-144, Paket 12-03). Umgesetzt in `MYS-12-03`: der Ablauf mit „Speichern"-Knopf ist abgelöst; die Eingabezeile unten gilt.

- **Eingabezeile unten:** ein Feld, das mit dem Text wächst; **Enter sendet**, **Umschalt+Enter** fügt einen Zeilenumbruch ein; ein **Senden-Pfeil** löst aus.
- **Angaben als Chips:** Bezug/Art, Ort, Zeit und Empfängerkreis kommen aus den **Konto-Voreinstellungen** (§ 7.9) und stehen als änderbare Chips neben der Eingabezeile. Nichts davon ist Pflicht.
- **Sofort sichtbar:** Nach dem Senden bleibt man im Verlauf und sieht den Eintrag sofort (vorläufige Blase „wird gesendet …“, nach `201` durch Neulesen ersetzt); Antworten stehen inline (eine Ebene eingerückt unter ihrer Elternantwort); Tagestrenner (`Heute`, `Gestern`, sonst `TT.MM.JJJJ`) gliedern den Verlauf; die Eingabezeile steht unten, Enter sendet, Umschalt+Enter fügt einen Zeilenumbruch ein.
- **Kein Formulargefühl:** keine Pflichtfelder, keine getrennte Speicherseite; Rechte und Sichtbarkeit prüft weiterhin der Dienst (U2, V4).
- **Bereich und Rückweg (MYS-12-12, E-MYS-156):** Schreiben aus „Nachbarschaftshilfe" setzt `Gesuch` vor, aus „Gemeinsam aktiv" `Frage` (änderbar, Vorrang vor der Konto-Voreinstellung); der Zurück-Weg führt in den Bereich zurück (`./index.html?bereich=hilfe` bzw. `./index.html?bereich=aktiv`), sonst `./`.
- **Ehrliche Anzeige vor dem Senden (MYS-12-14, E-MYS-158):** Über dem Absende-Knopf steht der feste Satz „Öffentlich — mit der Adresse auch außerhalb lesbar." (kein Formularfeld, keine Auswahl, keine Zusage eines Zugriffsschutzes). Die Angabe „Empfängerkreis" heißt in A4 und A6 „Reichweite" mit dem Zusatz „bestimmt, wem der Beitrag in Liste und Suche angeboten wird — nicht, wer ihn mit der Adresse lesen kann".
- **Reichweite sichtbar (MYS-12-15, E-MYS-159):** Die Beitragsseite zeigt die Reichweite des Beitrags als „Reichweite: …" mit gebundenem Text (`heimatort` → „Mein Ort", sonst „Mein Ort und Nachbarorte") und dem festen Zusatz „Mit der Adresse auch außerhalb lesbar."; die Zeile bleibt eine Anzeige, keine Auswahl, kein `disabled`.
- **Termin-Felder im Composer (MYS-12-17, E-MYS-161):** Bei `art === 'Termin'` erscheint ein eigener Block mit „Beginn" und „Ende" (`<input type="datetime-local">`), einem Schalter „Ganztägig" und dem Satz „Beginn und Ende sind Pflicht."; außerhalb der Art `Termin` bleibt der Block verborgen (`x-show`). Senden ruft `POST /api/mys/v1/termine` mit `{ ort_id, titel, beschreibung, beginn_am, ende_am, zeitzone, ganztaegig, sichtbarkeit: 'oeffentlich', idempotenz_schluessel }`; `titel` ist der erste Absatz des Textes (nach Trim 1–200 Zeichen), `beschreibung` der volle Text; `beginn_am`/`ende_am` gehen als ISO-8601 mit Zeitzonen-Versatz aus dem Gerät, `zeitzone` aus `Intl.DateTimeFormat().resolvedOptions().timeZone` (Ersatzwert `Europe/Berlin`); bei `ganztaegig = true` werden aus dem Datum lokale Mitternacht und 00:00 des Folgetags. Fehlende Zeiten ergeben „Bitte gib Beginn und Ende an." ohne Aufruf; `400` zeigt den `detail`-Text mit Code klein darunter, `409` wie bei `/beitraege`. Erfolg zeigt die Bestätigung mit Verweis auf `beitrag.html?id=<beitrag_id>`.
- **Leihangebot im Composer (MYS-12-32):** freiwilliger Knopf „Leihangebot" im Composer, Art und Gegenstand, gespeichert nach dem Beitrag, Fehler lässt den Beitrag stehen.

## 13. A8 Gespräche — Detail

### 13.1 Zweck und Zugriff

- **Zweck:** offene Kontaktanfragen beantworten und eigene Einzelgespräche führen — mit klarer Anzeige des Empfängerkreises und ohne freien Text vor der Annahme (M23, M27; E-MYS-65 `[ENT]`).
- **Zugriff:** Gast hat keinen Zugriff auf A8; beim Lesen öffentlicher Aushänge besteht kein Zwang zu Konto oder Installation. Nachbar mit bestätigter Ortszugehörigkeit sieht nur die eigenen Anfragen und Gespräche. Ein bekannter Verweis öffnet kein fremdes Gespräch (M27); der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** Die Ansicht bindet an die vorhandenen Endpunkte unter `/api/mys/v1` (`kontaktanfragen`, `gespraeche`, `nachrichten`) und an die Sitzung als httpOnly-Cookie `mys_sitzung` (E-MYS-06, E-MYS-27, E-MYS-65 `[ENT]`). Kein neuer Endpunkt, kein Feld umbenannt.

### 13.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** „Gespräche“ · Ort („Orsbeck“) · Zustand (mys/RWI) · Rückweg zur Nachbarschaft (`/`).
2. **Bereich „Anfragen“:** eingehende offene Anfragen mit Anzeigename des Absenders, Bezug als bedienbarer Verweis auf `/beitrag.html?id=<beitrag_id>`, Zeitpunkt, Knöpfe „Annehmen“ und „Ablehnen“; ausgehende offene Anfragen mit Anzeigename des Empfängers und Knopf „Zurückziehen“. Kein Textfeld in der Anfrage (M23).
3. **Bereich „Gespräche“:** eigene aktive Gespräche mit Anzeigename des Gegenübers, Zeitpunkt und letzter Sequenz, Knopf „Öffnen“.
4. **Geöffnetes Gespräch:** chronologischer Verlauf (Anzeigename, Zeit, Text; gelöschte Nachricht als neutraler Platzhalter ohne Text „Diese Nachricht wurde gelöscht."; bearbeitete Nachricht gekennzeichnet), Eingabefeld (10–2.000 Zeichen) mit sichtbarem Teilnehmerkreis „Nur für dich und <Anzeigename>" (§ 2.3, gebaut mit `MYS-12-15`), Knopf „Senden", „Gespräch beenden" und „Löschen" an der eigenen Nachricht.
5. **Meldungen:** Erfolg, Fehler und Hinweis in einfacher Sprache, technischer Code klein darunter (M16).

### 13.3 Unterschiede am Rechner

- Zweispaltig: links Anfragen und Gespräche, rechts der Verlauf des geöffneten Gesprächs.
- Der Ort im Kopf bleibt sichtbar; der Rückweg zur Nachbarschaft bleibt in einem Griff.
- Die Liste bleibt chronologisch; die Leseposition springt beim Öffnen eines Gesprächs nicht.

### 13.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | „Annehmen“ (eingehende Anfrage) | `POST /api/mys/v1/kontaktanfragen/{id}/annehmen`; `200` mit `gespraechId`; das Gespräch erscheint in „Gespräche“ |
| 2 | „Ablehnen“ (eingehende Anfrage) | `POST /api/mys/v1/kontaktanfragen/{id}/ablehnen`; `200`; kein Gespräch |
| 3 | „Zurückziehen“ (ausgehende Anfrage) | `POST /api/mys/v1/kontaktanfragen/{id}/zurueckziehen`; `200` |
| 4 | „Öffnen“ (Gespräch) | Verlauf über `GET /api/mys/v1/gespraeche/{id}/nachrichten` laden |
| 5 | „Senden“ | `POST /api/mys/v1/gespraeche/{id}/nachrichten` mit `text` und `idempotenz_schluessel`; `201` mit `sequenz`; Verlauf neu lesen |
| 6 | „Löschen“ (eigene Nachricht) | `DELETE /api/mys/v1/nachrichten/{id}`; `204`; Platzhalter ohne Text, Sequenz bleibt |
| 7 | „Gespräch beenden“ | `POST /api/mys/v1/gespraeche/{id}/beenden`; `200`; Zugriff endet sofort |

### 13.5 Datenbindungen

- **Zustand im Kopf:** `GET /api/mys/v1/meta` (M01) — mys und RWI erreichbar; Hinweis bei RWI-Ausfall.
- **Eigenes Konto:** `GET /api/mys/v1/konto` (E-MYS-56) — Anzeigename, Heim-Ort und Ortszugehörigkeits-Zustand; die Vorprüfung dient nur der Anzeige, geprüft wird im Dienst (V4).
- **Eigene Kontaktanfragen:** `GET /api/mys/v1/kontaktanfragen`; Antwortliste mit `kontaktanfrageId`, `vonKontoId`, `anKontoId`, `bezugBeitragId`, `zustand`, `erstelltAm`, `beantwortetAm`, `beendetAm`, `hinweis` und zusätzlich `gegenueberAnzeigename` (Anzeigename der anderen Seite, `null`, wenn nicht ermittelbar; E-MYS-65). Eingehend/ausgehend wird aus `anKontoId` gegen die eigene Konto-Kennung abgeleitet; keine Konto-Kennung der anderen Seite wird angezeigt (V4).
- **Eigene Gespräche:** `GET /api/mys/v1/gespraeche`; Antwortliste mit `gespraechId`, `art`, `kontaktanfrageId`, `erstelltAm`, `letzteSequenz` und zusätzlich `gegenueberAnzeigename` (E-MYS-65).
- **Nachrichtenverlauf:** `GET /api/mys/v1/gespraeche/{id}/nachrichten`; Liste mit `nachrichtId`, `gespraechId`, `absenderKontoId`, `text`, `gesendetAm`, `bearbeitetAm`, `geloeschtAm`, `zustand`, `sequenz`; gelöschte oder ausgeblendete Nachrichten als Platzhalter ohne Text, Sequenz bleibt.
- **Nachricht senden:** `POST /api/mys/v1/gespraeche/{id}/nachrichten` mit `text` (10–2.000 Zeichen) und `idempotenz_schluessel`. Der Schlüssel entsteht je Sendeversuch im Browser (`crypto.randomUUID()`, Rückfall über `crypto.getRandomValues`), bleibt bei Netzfehler derselbe, wird nach Erfolg verworfen und nie im `localStorage` gehalten (E-MYS-60).
- **Nachricht löschen:** `DELETE /api/mys/v1/nachrichten/{id}`; `204`; Platzhalter ohne Text, Sequenz bleibt.
- **Gespräch beenden:** `POST /api/mys/v1/gespraeche/{id}/beenden`; `200`; Zugriff endet sofort.
- **Keine Fachlogik im Browser:** Rechte, Sichtbarkeit und Empfängerkreis prüft der Dienst (U2, V4).

### 13.6 Rechte und Sichtbarkeit

- Gast: kein Zugriff auf A8; öffentliche Aushänge bleiben ohne Konto lesbar.
- Nachbar mit bestätigter Ortszugehörigkeit: eigene Anfragen und Gespräche; ein bekannter Verweis öffnet kein fremdes Gespräch (M27).
- Sichtbar: Teilnehmerkreis „Nur für dich und <Anzeigename>" vor dem Senden, Ort im Kopf, Zustand (mys/RWI).
- Nicht sichtbar: fremde Kennung, Lesebestätigung, „schreibt gerade“, „zuletzt online“ (U8, M19).

### 13.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Hier sind noch keine Anfragen oder Gespräche.“ | „Zurück zur Nachbarschaft“ anbieten |
| **Lädt** | Ruhiger Platzhalter („Gespräche werden geladen …“) | Kein leerer Bildschirm; Knöpfe gesperrt, bis Antwort da ist |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; bei `401` Weiterleitung zu A1 |
| **Gefüllt** | Anfragen, Gespräche, geöffneter Verlauf, Eingabefeld | Nach Erfolg klare Rückmeldung; Verlauf neu lesen |
| **Nicht erlaubt (`403` `nicht_bestaetigt`)** | Hinweis „Zum Schreiben brauchst du ein Konto mit bestätigtem Ort.“ | Kein Aufruf, keine Ausnahme in der Konsole |

### 13.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Anfragen → Gespräche → Verlauf → Eingabefeld → „Senden“ → „Gespräch beenden“.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen (Erfolg, Fehler) auch für Tastatur und Screenreader verständlich angekündigt.
- Bei 320 Pixeln kein horizontales Rollen; bei geöffneter Bildschirmtastatur bleiben Eingabe und Senden erreichbar.
- **M48 Fremdeinbau:** A8 setzt keinen Quelltext des Wirts voraus und keine fremden Speicher voraus.

## 14. A11 Kalender — Detail

### 14.1 Zweck und Zugriff

- **Zweck:** Termine des Ortskalenders als Tagesliste lesen — heute, am Wochenende oder in einem Zeitraum; „Heute im Ort“ zeigt die heute beginnenden oder laufenden Termine und die heute veröffentlichten Warnungen (M17, M35; E-MYS-66 `[ENT]`). A11 zeigt nur Termine lesbarer Beiträge: veröffentlicht, nicht ausgeblendet, nicht gesperrt und in der Reichweite des Lesers; ein gelöschter Beitrag nimmt seinen Termin mit (E-MYS-164).
- **Zugriff:** Die Kalenderliste verlangt eine gültige Sitzung nach E-MYS-45; ohne Sitzung führt der Weg nach A1 (`/anmelden.html`). Öffentliche Termin-Aushänge bleiben über den Ortstreffpunkt ohne Konto lesbar (E-MYS-66, E-MYS-45). Der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** Die Ansicht bindet an den vorhandenen Endpunkt `GET /api/mys/v1/termine` (E-MYS-45) und die öffentliche Ortstreffpunktliste `GET /api/mys/v1/beitraege` (E-MYS-51, E-MYS-52) sowie an die Sitzung als httpOnly-Cookie `mys_sitzung` (E-MYS-06). Kein neuer Endpunkt, kein Feld umbenannt.

### 14.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** „Veranstaltungen“ · Ort („Orsbeck“) · Zustand (mys/RWI) · Rückweg zur Nachbarschaft (`/`) · Hell/Dunkel.
2. **Zeitwahl:** „Heute“ (Vorauswahl), „Wochenende“ (kommender Samstag und Sonntag; fällt heute auf Sa oder So, der laufende Samstag und Sonntag), „Zeitraum“ mit zwei Datumsfeldern (`type="date"`), die gemeinsam gesendet werden.
3. **Bereich „Heute im Ort“** (nur bei der Wahl „Heute“): die heute beginnenden oder laufenden Termine und die heute veröffentlichten Warnungen mit Verweis auf den Aushang (`/beitrag.html?id=…`).
4. **Terminliste:** je Termin Titel, Beginn und Ende in Ortszeit, Ort/Veranstalter, Kennzeichen „kostenlos“; abgesagte Termine deutlich gekennzeichnet mit `absage_grund`; Filter „Nur kostenlose Termine“. Ganztägige Termine zeigen „Ganztägig“ statt „bis <Uhrzeit>“ (`zeitraumText(t)`, gebaut mit `MYS-12-17`).
5. **Zustände:** leer, lädt, Fehler, gefüllt.
6. **Meldungen:** Fehler als Satz in einfacher Sprache mit technischem Code klein darunter (M16).

### 14.3 Unterschiede am Rechner

- Zweispaltig: links Zeitwahl und Tagesübersicht, rechts die Liste.
- **Kein** Monatsraster; die Tagesliste bleibt maßgeblich.
- Der Ort im Kopf bleibt sichtbar; der Rückweg zur Nachbarschaft bleibt in einem Griff.

### 14.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Zeitwahl „Heute“ / „Wochenende“ / „Zeitraum“ | Liste neu laden; „Heute“ zeigt zusätzlich „Heute im Ort“ |
| 2 | Warnung öffnen | Bedienbarer Verweis auf `/beitrag.html?id=<beitrag_id>` |
| 3 | Termin öffnen | Bedienbarer Verweis auf `/beitrag.html?id=<beitrag_id>` |
| 4 | Filter „Nur kostenlose Termine“ | Blendet kostenpflichtige Termine aus, ohne die übrigen zu verändern |
| 5 | „Erneut versuchen“ | Lädt die Liste erneut |

Lesen; Anlegen im Composer, Ändern und Absagen im eigenen Beitrag. Kein Bearbeiten in A11.

### 14.5 Datenbindungen

- **Zustand im Kopf:** `GET /api/mys/v1/meta` (M01) — mys und RWI erreichbar; Hinweis bei RWI-Ausfall.
- **Eigenes Konto:** `GET /api/mys/v1/konto` (E-MYS-56) — Anzeigename, Heim-Ort und Ortszugehörigkeits-Zustand; die Vorprüfung dient nur der Anzeige, geprüft wird im Dienst (V4).
- **Ort:** der im Kopf gewählte Ort (`Mys.leseOrt()`), sonst der Heim-Ort aus `GET /api/mys/v1/konto`.
- **Terminliste:** `GET /api/mys/v1/termine?ort_id=&von=&bis=&zeitzone=` (E-MYS-45); Antwort `{ termine: [ … ] }` mit `termin_id`, `beitrag_id`, `ort_id`, `titel`, `beschreibung`, `beginn_am`, `ende_am`, `zeitzone`, `ganztaetig`, `kostenlos`, `veranstalter`, `sichtbarkeit`, `zustand`, `absage_am`, `absage_grund`, `erstellt_am`, `zuletzt_geaendert_am`; nächster Beginn zuerst, überlappende öffentliche Termine, abgesagte inklusive.
- **Warnungen:** `GET /api/mys/v1/beitraege?ort_id=&art=Warnung&von=&bis=` (E-MYS-51, E-MYS-52) mit `von`/`bis` von heute in Ortszeit.
- **Keine Fachlogik im Browser:** Rechte, Sichtbarkeit und Zeitraum prüft der Dienst (U2, V4).

### 14.6 Rechte und Sichtbarkeit

- Gast: kein Zugriff auf die Kalenderliste; `GET /termine` → `401`, die Ansicht führt nach A1. Öffentliche Termin-Aushänge bleiben über den Ortstreffpunkt ohne Konto lesbar (E-MYS-66, E-MYS-45).
- Nachbar mit gültiger Sitzung: liest die öffentlichen Termine des Ortes.
- Sichtbar: Ort im Kopf, Zustand (mys/RWI), Absagegrund, Kennzeichen „kostenlos“.
- Nicht sichtbar: interne Termine, Teilnehmer- oder Zusagelisten, fremde Kennung, Lesebestätigung, „zuletzt online“ (U8, M19); kein „jetzt läuft“ als Zwang.

### 14.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Heute ist nichts eingetragen.“ | Rückweg zur Nachbarschaft anbieten |
| **Lädt** | Ruhiger Platzhalter („Termine werden geladen …“) | Kein leerer Bildschirm |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; bei `401` Weiterleitung zu A1; bei `400` Satz „Der gewählte Zeitraum ist nicht gültig.“ |
| **Gefüllt** | Zeitwahl, „Heute im Ort“ (bei „Heute“), Terminliste, Filter | Liste nach Zeitwahl neu laden |

### 14.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Zeitwahl → „Heute im Ort“ → Terminliste → Filter → Rückweg.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen auch für Tastatur und Screenreader verständlich angekündigt.
- Bei 320 Pixeln kein horizontales Rollen; Tagesliste, kein Monatsraster.
- **M48 Fremdeinbau:** A11 setzt keinen Quelltext des Wirts voraus und keine fremden Speicher voraus.

## 15. A9 Moderation — Detail

### 15.1 Zweck und Zugriff

- **Zweck:** den vertraulichen Meldeeingang lesen und über offene Meldungen entscheiden — mit Entscheidung und Begründung; nur Berechtigte (M25–M27; E-MYS-67 `[ENT]`).
- **Zugriff:** Gast und Nachbar ohne Moderatorrolle haben keinen Zugriff; nur ein Konto mit der Rolle `moderator` sieht den Meldeeingang. Ohne gültige Sitzung (`401`) führt der Weg nach A1 (`/anmelden.html`); mit Sitzung, aber ohne Rolle `moderator` (`403`) erscheint der Hinweis „Der Meldeeingang ist nur für die Moderation sichtbar.“ Der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** Die Ansicht bindet an die vorhandenen Endpunkte unter `/api/mys/v1` (`meldungen`, `meldungen/{meldung_id}`, `meldungen/{meldung_id}/entscheidung`) und an die Sitzung als httpOnly-Cookie `mys_sitzung` (E-MYS-06, E-MYS-67 `[ENT]`). Kein neuer Endpunkt, kein Feld umbenannt.

### 15.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** „Moderation“ · Ort („Orsbeck“) · Zustand (mys/RWI) · Rückweg zur Nachbarschaft (`/`) · Hell/Dunkel.
2. **Liste der offenen Meldungen:** je Meldung Grund, Ziel-Art, Ziel-Kennung und Zeit (Helfer `Mys.zeitText`).
3. **Entscheidungsweg je Meldung:** Wahl `entscheidung` (`ausblenden` / `sperren` / `keine_massnahme`) und Pflichtfeld „Begründung“ (`begruendung`) mit Knopf „Entscheidung senden“.
4. **Zustände:** leer, lädt, Fehler, gefüllt.
5. **Meldungen:** Fehler als Satz in einfacher Sprache mit technischem Code klein darunter (M16).

### 15.3 Unterschiede am Rechner

- Einspaltige Liste; der Entscheidungsweg steht unter der jeweiligen Meldung.
- **Kein** eigener Eintrag in der Bereichsleiste: der Browser kennt die Rolle nicht (`GET /api/mys/v1/konto` trägt kein Rollenfeld); die Seite ist über die Adresse `/moderation.html` erreichbar (E-MYS-67 `[ENT]`).
- Der Ort im Kopf bleibt sichtbar; der Rückweg zur Nachbarschaft bleibt in einem Griff.

### 15.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Liste laden | `GET /api/mys/v1/meldungen`; offene Meldungen mit Grund, Ziel-Art, Ziel-Kennung und Zeit |
| 2 | Meldung öffnen | `GET /api/mys/v1/meldungen/{meldung_id}`; eine Meldung |
| 3 | „Entscheidung senden“ | `POST /api/mys/v1/meldungen/{meldung_id}/entscheidung` mit `{ entscheidung, begruendung }`; `200` → die Meldung verschwindet aus der Liste |
| 4 | „Erneut versuchen“ | Lädt die Liste erneut |

Nur lesen und entscheiden: kein Anlegen, Bearbeiten oder Löschen von Meldungen aus A9 heraus; kein „Blockieren“ (bleibt abgeschaltet).

### 15.5 Datenbindungen

- **Zustand im Kopf:** `GET /api/mys/v1/meta` (M01) — mys und RWI erreichbar; Hinweis bei RWI-Ausfall.
- **Eigenes Konto:** `GET /api/mys/v1/konto` (E-MYS-56) — Anzeigename, Heim-Ort und Ortszugehörigkeits-Zustand; die Vorprüfung dient nur der Anzeige, geprüft wird im Dienst (V4).
- **Meldeeingang:** `GET /api/mys/v1/meldungen` → Liste der offenen Meldungen; Antwortfelder sind **camelCase** (`meldungId`, `melderKontoId`, `zielArt`, `zielId`, `grund`, `zustand`, `erstelltAm`, `bearbeitetAm`, `entscheidung`, `entschiedenVonKontoId`, `entschiedenAm`), weil `MeldungEintragAntwort` keine `JsonPropertyName`-Attribute trägt (E-MYS-67 `[ENT]`).
- **Meldung ansehen:** `GET /api/mys/v1/meldungen/{meldung_id}` → eine Meldung mit denselben camelCase-Feldern.
- **Entscheidung:** `POST /api/mys/v1/meldungen/{meldung_id}/entscheidung` mit `{ entscheidung, begruendung }` → `200`; `entscheidung` ist `ausblenden`, `sperren` oder `keine_massnahme`; `begruendung` ist Pflicht. `400` (fehlende Begründung oder unbekannte Entscheidung) und `409` (bereits entschieden) mit verständlichem Satz.
- **Keine Fachlogik im Browser:** Die Vorprüfung im Browser dient nur der Anzeige; Rechte, Entscheidung und Sichtbarkeit prüft der Dienst (U2, V4).

### 15.6 Rechte und Sichtbarkeit

- Gast und Nachbar ohne Moderatorrolle: kein Zugriff; `401` → A1, `403` → Hinweis „Der Meldeeingang ist nur für die Moderation sichtbar.“
- Nur ein Konto mit der Rolle `moderator` sieht den Meldeeingang; keine Meldung und keine meldende Person für Nicht-Berechtigte.
- Keine Konto-Kennung anzeigen, wo sie nicht nötig ist.
- Sichtbar: Ort im Kopf, Zustand (mys/RWI), Grund, Ziel-Art, Ziel-Kennung, Zeit, Entscheidungsweg.
- Nicht sichtbar: Lesebestätigung, „schreibt gerade“, „zuletzt online“ (U8, M19).

### 15.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Zurzeit liegen keine offenen Meldungen vor.“ mit Rückweg | Rückweg zur Nachbarschaft anbieten |
| **Lädt** | Ruhiger Platzhalter („Meldungen werden geladen …“) | Kein leerer Bildschirm; Knöpfe gesperrt, bis Antwort da ist |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; bei `401` Weiterleitung zu A1; bei `403` der Satz „Der Meldeeingang ist nur für die Moderation sichtbar.“ (kein Umweg über A1) |
| **Gefüllt** | Liste der offenen Meldungen mit Entscheidungsweg | Nach `200` verschwindet die Meldung aus der Liste |

### 15.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Liste → Entscheidungsweg je Meldung → Rückweg.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen auch für Tastatur und Screenreader verständlich angekündigt.
- Bei 320 Pixeln kein horizontales Rollen; bei geöffneter Bildschirmtastatur bleiben Eingabe und Senden erreichbar.
- **M48 Fremdeinbau:** A9 setzt keinen Quelltext des Wirts voraus und keine fremden Speicher voraus.

## 17. A10 Initiative — Detail

### 17.1 Zweck und Zugriff

- **Zweck:** die öffentliche Einladung und das Ergebnis einer Initiative lesen — Titel, Ziel, Zustand in einfacher Sprache, Verweis auf den Aushang und bei vorhandenem Ergebnisbeitrag auf das Ergebnis; Einstieg in Beitritt und Austritt (M33, M37; E-MYS-81 `[ENT]`). Interne Absprachen und Terminwahl bleiben getrennt und sind **nicht** Teil dieses Abschnitts; die Terminwahl steht in § 18.
- **Zugriff:** Gast liest A10 ohne Konto und ohne Installation; kein Sitzungsfilter, kein Zwang zu Konto oder Installation. Nachbar mit bestätigter Ortszugehörigkeit tritt bei und tritt aus. Der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** Die Ansicht bindet an den reinen Leseweg `GET /api/mys/v1/initiativen/{initiative_id}` (E-MYS-81 `[ENT]`). Kein Schreibweg außer den vorhandenen Wegen `POST`/`DELETE …/mitglieder`, kein RWI-Aufruf, kein SignalR. Die feste Adresse ist `/initiative.html?id=<initiative_id>` (Abfrageparameter, kein Pfadsegment).

### 17.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** Zurück zur Nachbarschaft (`/`) · Ort („Orsbeck“) · Zustand (mys/RWI) · „Weiterempfehlen“ · Hell/Dunkel.
2. **Überschrift:** der Titel (`titel`).
3. **Ziel:** das Ziel (`ziel`).
4. **Zustandssatz:** „Diese Initiative läuft.“ / „Diese Initiative ist abgeschlossen.“ / „Diese Initiative wurde geschlossen.“
5. **Verweise:** „Zum Aushang“ auf `/beitrag.html?id=<ursprung_beitrag_id>`; bei vorhandenem Ergebnisbeitrag „Zum Ergebnis“ auf `/beitrag.html?id=<ergebnis_beitrag_id>`.
6. **Hinweis:** „Öffentlich sichtbar ist nur der Aushang; die Gruppe bleibt intern.“
7. **Aktionen:** „Beitritt“ nur bei `zustand = aktiv`; bei `abgeschlossen`/`geschlossen` steht statt des Knopfes „Diese Initiative nimmt keine neuen Mitglieder auf.“ (M37); „Austritt“ bleibt für Mitglieder möglich.
8. **Zustände:** lädt, Fehler, unbekannt (`404`), gefüllt; Meldungen mit technischem Code klein darunter (M16).

### 17.3 Unterschiede am Rechner

- Einspaltige Ansicht; der Kopf bleibt oben sichtbar, der Rückweg zur Nachbarschaft bleibt in einem Griff.
- Kein Monatsraster, keine Karte, keine Mitgliederliste; die Ansicht bleibt ruhig und lesbar.
- Der Ort im Kopf bleibt sichtbar; der Zustand (mys/RWI) bleibt sichtbar.

### 17.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Initiativseite laden | `GET /api/mys/v1/initiativen/{initiative_id}`; `200` mit `initiative_id`, `titel`, `ziel`, `zustand`, `ursprung_beitrag_id`, `ergebnis_beitrag_id`, `erstellt_am`, `abgeschlossen_am`, `geschlossen_am`, `mitglied`, `leitung` |
| 2 | „Zum Aushang“ | Bedienbarer Verweis auf `/beitrag.html?id=<ursprung_beitrag_id>` |
| 3 | „Zum Ergebnis“ | Bedienbarer Verweis auf `/beitrag.html?id=<ergebnis_beitrag_id>`, nur bei vorhandenem Ergebnisbeitrag |
| 4 | „Beitritt“ | Nur bei `zustand = aktiv`; sendet `POST /api/mys/v1/initiativen/{initiative_id}/mitglieder` ohne Inhalt, `201` neu / `200` schon Mitglied |
| 5 | „Austritt“ | Nur für Mitglieder; sendet `DELETE /api/mys/v1/initiativen/{initiative_id}/mitglieder/{konto_id}` mit der **eigenen** `konto_id` aus `GET /api/mys/v1/konto`, `204` |
| 6 | „Erneut versuchen“ | Lädt die Initiativseite erneut |

**Nicht** zu diesem Abschnitt gehörig: Mitgliederliste, Mitgliederzahl, Terminwahl. Das Ergebnis-Formular sowie `abschliessen` und `weiterfuehren` gehören jetzt zu § 17.9. Keine Konto-Kennung nach außen.

### 17.5 Datenbindungen

- **Zustand im Kopf:** `GET /api/mys/v1/meta` (M01) — mys und RWI erreichbar; Hinweis bei RWI-Ausfall.
- **Ort:** der im Kopf gewählte Ort (`Mys.leseOrt()`), sonst der Heim-Ort aus `GET /api/mys/v1/konto` (E-MYS-56); die Vorprüfung dient nur der Anzeige, geprüft wird im Dienst (V4).
- **Initiative:** `GET /api/mys/v1/initiativen/{initiative_id}` (E-MYS-81 `[ENT]`); Antwort `{ initiative_id, titel, ziel, zustand, ursprung_beitrag_id, ergebnis_beitrag_id, erstellt_am, abgeschlossen_am, geschlossen_am, mitglied, leitung }`; leere Zeitpunkte und ein fehlender Ergebnisbeitrag als `null`; `mitglied`/`leitung` nur für den Anrufer wahr (Gast: beide `false`); **keine** Mitgliederliste, **keine** Mitgliederzahl, **keine** Konto-Kennung; `200` auch bei `abgeschlossen`/`geschlossen` (M37), `404` unbekannt; **kein** Sitzungsfilter.
- **Beitritt/Austritt:** die **vorhandenen** Wege `POST /api/mys/v1/initiativen/{initiative_id}/mitglieder` und `DELETE /api/mys/v1/initiativen/{initiative_id}/mitglieder/{konto_id}`; die eigene `konto_id` kommt aus `GET /api/mys/v1/konto` (Muster aus A3).
- **Keine Fachlogik im Browser:** Sichtbarkeit und Rechte prüft der Dienst (U2, V4).

### 17.6 Rechte und Sichtbarkeit

- Gast: liest A10 ohne Konto und ohne Installation; kein Sitzungsfilter; `mitglied` und `leitung` sind `false`.
- Nachbar mit bestätigter Ortszugehörigkeit: tritt bei und tritt aus; ohne Bestätigung `403`.
- Leitung: darf das Ergebnis verfassen und die Initiative abschließen sowie eine abgeschlossene Initiative weiterführen (Quelle: `docs/01` Zeilen 76–78); der Leitungsbereich erscheint nur bei `leitung: true` (§ 17.9).
- Sichtbar: Titel, Ziel, Zustandssatz, Verweis auf Aushang und Ergebnis, Hinweis „Öffentlich sichtbar ist nur der Aushang; die Gruppe bleibt intern.“, Ort im Kopf, Zustand (mys/RWI).
- Nicht sichtbar: Mitgliederliste, Mitgliederzahl, Konto-Kennung, interne Texte, Lesebestätigung, „schreibt gerade“, „zuletzt online“ (U8, M19).

### 17.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Lädt** | Ruhiger Platzhalter („Initiative wird geladen …“) | Kein leerer Bildschirm; keine springende Leseposition |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; bei RWI-Ausfall Hinweis und bekannte Inhalte aus mys |
| **Unbekannt (`404`)** | „Diese Initiative gibt es nicht oder ist nicht mehr sichtbar.“ mit technischem Code `404` klein darunter | Rückweg zur Nachbarschaft (`/`) |
| **Gefüllt** | Titel, Ziel, Zustandssatz, Verweise, Hinweis, Aktionen | `200` auch bei `abgeschlossen`/`geschlossen` (M37) |
| **Beitritt gesendet (`201`/`200`)** | Meldung „Dein Beitritt ist gespeichert.“; der Knopf wird zu „Austritt“ | Seite über `GET /api/mys/v1/initiativen/{initiative_id}` neu lesen; `mitglied: true`; doppelte Betätigung erzeugt keine zweite Mitgliedschaft |
| **Austritt vollzogen (`204`)** | Meldung „Dein Austritt ist vollzogen.“; der Knopf wird wieder „Beitritt“ (bei `aktiv`) | Seite neu lesen; `mitglied: false`; wiederholter Austritt bleibt `204` |
| **Nicht erlaubt (`401`/`403`/`404`/`409`)** | `401` → Weiterleitung zu A1 (`/anmelden.html`); `403` → „Zum Beitreten brauchst du ein Konto mit bestätigtem Ort.“; `404` → „Diese Initiative gibt es nicht mehr.“; `409` → „Der Beitritt konnte nicht gespeichert werden.“ | Satz in einfacher Sprache mit technischem Code klein darunter (M16); der Dienst entscheidet |
| **Kein Beitritt mehr (`abgeschlossen`/`geschlossen`)** | „Diese Initiative nimmt keine neuen Mitglieder auf.“ statt des Knopfes „Beitritt“ (M37) | „Austritt“ bleibt für Mitglieder möglich |

### 17.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Überschrift → Ziel → Zustandssatz → Verweise → Aktionen → Rückweg.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen auch für Tastatur und Screenreader verständlich angekündigt.
- Bei 320 Pixeln kein horizontales Rollen; kein `localStorage`, kein `innerHTML`, kein `window.confirm`, keine absolute Adresse; Helfer aus `app.js` (`window.Mys`) benutzen.
- **M48 Fremdeinbau:** A10 setzt keinen Quelltext des Wirts voraus und keine fremden Speicher voraus.

### 17.9 Leitungswerkzeuge

- **Zweck:** Die Leitung einer Initiative veröffentlicht das öffentliche Ergebnis (zweistufig mit Vorschau, E-MYS-85), schließt die Initiative ab und führt eine abgeschlossene Initiative weiter (E-MYS-86, E-MYS-87).
- **Zugriff:** nur Leitung; der Bereich erscheint ausschließlich bei `leitung: true` aus der Leseantwort. Gast und Mitglied sehen ihn nicht. Der Dienst prüft bei jedem Zugriff (V4).
- **Skizze (schmale Bildschirme):**
  1. **Überschrift:** „Leitung“.
  2. **Ergebnis:** Textfeld (`ergebnis-text`) und Knopf „Vorschau anzeigen“.
  3. **Vorschau:** der eingegebene Text so, wie er öffentlich erscheint, mit dem Hinweis „Öffentlich sichtbar ist nur dieser Text; die Gruppe bleibt intern.“ und dem Knopf „Ergebnis veröffentlichen“.
  4. **Aktionen:** „Initiative abschließen“; „Weiterführen“ nur bei `zustand = abgeschlossen`.
  5. **Meldungen:** Erfolg und Fehler in einfacher Sprache mit technischem Code klein darunter (M16).
- **Reihenfolge und Aktionen:**

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | „Vorschau anzeigen“ | Prüft den Text (10–2.000 Zeichen), zeigt die Vorschau und setzt `vorschau_bestaetigt_am` (ISO-Zeitpunkt der Bestätigung) sowie `idempotenz_schluessel` (`crypto.randomUUID()` je Formularsitzung, Muster aus `beitrag.js`/`schreiben.js`) |
| 2 | „Ergebnis veröffentlichen“ | Sendet `POST /api/mys/v1/initiativen/{initiative_id}/ergebnis` mit `{ text, vorschau_bestaetigt_am, idempotenz_schluessel }`; `201`/`200` → Meldung „Das Ergebnis ist veröffentlicht.“, Seite neu lesen, „Zum Ergebnis“ erscheint |
| 3 | „Initiative abschließen“ | Sendet `POST /api/mys/v1/initiativen/{initiative_id}/abschliessen`; bei vorhandenem Ergebnisbeitrag mit `{ ergebnis_beitrag_id }` aus der Leseantwort, sonst ohne Inhalt; `200` → Seite neu lesen (`zustand = abgeschlossen`) |
| 4 | „Weiterführen“ | Nur bei `zustand = abgeschlossen`; sendet `POST /api/mys/v1/initiativen/{initiative_id}/weiterfuehren` ohne Inhalt; `200` → Seite neu lesen (`zustand = aktiv`) |

- **Datenbindungen:** `text`, `vorschau_bestaetigt_am`, `idempotenz_schluessel` beim Ergebnis; `ergebnis_beitrag_id` aus der Leseantwort beim Abschließen. Keine Fachlogik im Browser (U2).
- **Rechte und Sichtbarkeit:** Öffentlich sichtbar ist nur der freigegebene Ergebnistext; die Gruppe bleibt intern. Der veröffentlichte Ergebnisbeitrag enthält keine Mitgliederliste, keine Mitgliederzahl, keine Konto-Kennung und keine internen Texte (E-MYS-87).
- **Zustände:** `201`/`200` Ergebnis veröffentlicht; `200` abgeschlossen; `200` weitergeführt; `401` → `/anmelden.html`; `403` → passender Leitungssatz („Nur die Leitung kann das Ergebnis veröffentlichen.“ / „… abschließen.“ / „… weiterführen.“); `404` → „Diese Initiative gibt es nicht mehr.“; `409` → „Das ist im aktuellen Zustand nicht möglich.“; Netzfehler mit Rückfalltext.
- **Tastatur/Fokus:** Ohne Maus bedienbar; Tab-Reihenfolge: Textfeld → „Vorschau anzeigen“ → „Ergebnis veröffentlichen“ → „Initiative abschließen“ → „Weiterführen“; Fokus deutlich sichtbar; Ziele ≥ 44 px; Statusmeldungen auch für Tastatur und Screenreader verständlich angekündigt; kein `localStorage`, kein `innerHTML`, kein `window.confirm`, keine absolute Adresse.

## 18. A10 Terminwahl (intern) — Detail

### 18.1 Zweck und Zugriff

- **Zweck:** die interne Terminwahl einer Initiative (M36; E-MYS-88, E-MYS-89). Die Leitung schlägt mindestens zwei Zeiten vor; Mitglieder markieren passende Zeiten (Ja/Nein, änderbar; je Person und Vorschlag eine Stimme); nur die Gruppe sieht die Summen; die Leitung bestätigt einen Vorschlag; die Veröffentlichung des öffentlichen Termins erfolgt zweistufig mit Vorschau und Bestätigung ohne Namen oder Stimmen (E29).
- **Zugriff:** nur Mitglieder und Leitung der Initiative. Gast oder Nicht-Mitglied sieht den Satz „Nur Mitglieder der Initiative können an der Terminwahl teilnehmen.“ mit Rückweg; `401` → `/anmelden.html`. Der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** Die Ansicht bindet an `GET /api/mys/v1/initiativen/{initiative_id}` (Feld `terminwahl_id`, nur für Mitglied/Leitung belegt), `GET /api/mys/v1/terminwahl/{terminwahl_id}`, `POST /api/mys/v1/initiativen/{initiative_id}/terminwahl/vorschlaege`, `PUT /api/mys/v1/terminwahl/{terminwahl_id}/stimmen/{vorschlag_id}`, `POST /api/mys/v1/terminwahl/{terminwahl_id}/bestaetigen`, `POST /api/mys/v1/terminwahl/{terminwahl_id}/verwerfen` und `POST /api/mys/v1/terminwahl/{terminwahl_id}/freigeben`. Die feste Adresse ist `/terminwahl.html?id=<initiative_id>` (Abfrageparameter, kein Pfadsegment). Kein RWI-Aufruf, kein SignalR.

### 18.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** Zurück zur Nachbarschaft (`/`) · Ort („Orsbeck“) · Zustand (mys/RWI) · Hell/Dunkel.
2. **Überschrift:** der Titel der Initiative (`titel`).
3. **Zustandssatz:** „Noch keine Terminwahl.“ / „Die Abstimmung läuft.“ / „Ein Vorschlag ist bestätigt.“ / „Die Terminwahl wurde verworfen.“
4. **Rückweg:** „Zurück zur Initiative“ auf `/initiative.html?id=<initiative_id>`.
5. **Leitung, keine Wahl:** Formular „Zeiten vorschlagen“ mit zwei oder mehr Zeilen (Beginn, Ende, Zeitzone; Standard `Europe/Berlin`), „Weitere Zeit hinzufügen“ und Knopf „Vorschläge anlegen“.
6. **Wahl vorhanden:** je Vorschlag Zeitraum und Zeitzone; bei Mitglied „Ja“ und „Nein“ (nur bei `zustand = offen`), die eigene Stimme ist erkennbar und änderbar; die Summen („Ja: … · Nein: …“) erscheinen ausschließlich auf dieser Seite; bei beendeter Abstimmung der Hinweis „Die Abstimmung ist beendet.“
7. **Leitung:** „Vorschlag bestätigen“ je Vorschlag (nur bei `zustand = offen`) und „Wahl verwerfen“.
8. **Leitung, Veröffentlichung:** bei `zustand = bestaetigt` Felder „Titel“ und „Beschreibung“ sowie „Vorschau anzeigen“; die Vorschau zeigt Titel, Beschreibung, Zeit und Ort mit dem Hinweis „Öffentlich sichtbar sind nur Titel, Beschreibung, Zeit und Ort; Namen und Stimmen bleiben intern.“ und dem Knopf „Termin veröffentlichen“.
9. **Zustände:** lädt, Fehler, unbekannt (`404`), kein Mitglied (`403`), gefüllt; Meldungen mit technischem Code klein darunter (M16).

### 18.3 Unterschiede am Rechner

- Einspaltige Ansicht; der Kopf bleibt oben sichtbar, der Rückweg zur Nachbarschaft bleibt in einem Griff.
- Kein Monatsraster, keine Karte, keine Mitgliederliste; die Ansicht bleibt ruhig und lesbar.
- Der Ort im Kopf bleibt sichtbar; der Zustand (mys/RWI) bleibt sichtbar.

### 18.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Terminwahlseite laden | `GET /api/mys/v1/initiativen/{initiative_id}`; `200` mit `titel`, `mitglied`, `leitung`, `terminwahl_id`; ist `terminwahl_id` belegt, `GET /api/mys/v1/terminwahl/{terminwahl_id}` mit `vorschlaege` und `summen` |
| 2 | „Vorschläge anlegen“ | Nur Leitung ohne Wahl; sendet `POST /api/mys/v1/initiativen/{initiative_id}/terminwahl/vorschlaege` mit `{ vorschlaege: [ { beginn_am, ende_am, zeitzone } ] }` (mindestens zwei Zeilen, Zeiten als ISO-Zeichenketten, Zeitzone Standard `Europe/Berlin`); `200` mit `terminwahl_id` → Seite neu lesen |
| 3 | „Ja“ / „Nein“ | Nur Mitglied bei `zustand = offen`; sendet `PUT /api/mys/v1/terminwahl/{terminwahl_id}/stimmen/{vorschlag_id}` mit `{ stimme: 'ja' \| 'nein' }`; `200` → Seite neu lesen; die eigene Stimme ist erkennbar und änderbar |
| 4 | „Vorschlag bestätigen“ | Nur Leitung bei `zustand = offen`; sendet `POST /api/mys/v1/terminwahl/{terminwahl_id}/bestaetigen` mit `{ gewaehlter_vorschlag_id }`; `200` → Seite neu lesen (`zustand = bestaetigt`, `gewaehlter_vorschlag_id`) |
| 5 | „Wahl verwerfen“ | Nur Leitung bei `zustand = offen`; sendet `POST /api/mys/v1/terminwahl/{terminwahl_id}/verwerfen`; `200` → Seite neu lesen |
| 6 | „Vorschau anzeigen“ | Nur Leitung bei `zustand = bestaetigt`; zeigt genau den öffentlichen Termin (Titel, Beschreibung, Beginn, Ende, Ort) mit dem Hinweis „Öffentlich sichtbar sind nur Titel, Beschreibung, Zeit und Ort; Namen und Stimmen bleiben intern.“ und setzt `vorschau_bestaetigt_am` (ISO-Zeitpunkt der Bestätigung) |
| 7 | „Termin veröffentlichen“ | Sendet `POST /api/mys/v1/terminwahl/{terminwahl_id}/freigeben` mit `{ vorschau_bestaetigt_am, titel, beschreibung }`; `201` neu / `200` → Meldung „Der Termin ist veröffentlicht.“, Seite neu lesen, Verweis auf `/termine.html` |
| 8 | „Erneut versuchen“ | Lädt die Terminwahlseite erneut |

### 18.5 Datenbindungen

- **Zustand im Kopf:** `GET /api/mys/v1/meta` (M01) — mys und RWI erreichbar; Hinweis bei RWI-Ausfall.
- **Ort:** der im Kopf gewählte Ort (`Mys.leseOrt()`), sonst der Heim-Ort aus `GET /api/mys/v1/konto` (E-MYS-56); die Vorprüfung dient nur der Anzeige, geprüft wird im Dienst (V4).
- **Initiative:** `GET /api/mys/v1/initiativen/{initiative_id}`; `titel`, `mitglied`, `leitung`, `terminwahl_id` (nur für Mitglied/Leitung belegt, sonst `null`; `null` auch ohne Wahl oder nach `verwerfen`).
- **Wahl:** `GET /api/mys/v1/terminwahl/{terminwahl_id}`; Antwort `{ terminwahl_id, initiative_id, zustand, erstellt_am, bestaetigt_am, gewaehlter_vorschlag_id, vorschlaege: [ { vorschlag_id, beginn_am, ende_am, zeitzone } ], summen: [ { vorschlag_id, ja, nein } ] }`.
- **Vorschläge:** `{ vorschlaege: [ { beginn_am, ende_am, zeitzone } ] }`; **Stimme:** `{ stimme }`; **Bestätigen:** `{ gewaehlter_vorschlag_id }`; **Freigeben:** `{ vorschau_bestaetigt_am, titel, beschreibung }`.
- **Keine Fachlogik im Browser:** Rechte, Zustand und Sichtbarkeit prüft der Dienst (U2, V4).

### 18.6 Rechte und Sichtbarkeit

- Gast oder Nicht-Mitglied: kein Zugriff; Satz „Nur Mitglieder der Initiative können an der Terminwahl teilnehmen.“ mit Rückweg; `403`.
- Mitglied: liest Wahl und Summen, stimmt ab (nur bei `zustand = offen`); die eigene Stimme ist erkennbar und änderbar.
- Leitung: schlägt vor, bestätigt, verwirft und veröffentlicht den öffentlichen Termin zweistufig.
- **Summen und Stimmen bleiben intern:** Sie erscheinen ausschließlich auf dieser Seite (nur für die Gruppe), nie öffentlich, nie auf A3 oder A10. Der öffentliche Termin trägt **keine** Namen und **keine** Stimmen; öffentlich sichtbar sind nur Titel, Beschreibung, Zeit und Ort (E29, E-MYS-89).
- Nicht sichtbar: Mitgliederliste, Mitgliederzahl, Konto-Kennung, einzelne Stimmen anderer, Lesebestätigung (U8, M19).

### 18.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Lädt** | Ruhiger Platzhalter („Terminwahl wird geladen …“) | Kein leerer Bildschirm; keine springende Leseposition |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; bei RWI-Ausfall Hinweis und bekannte Inhalte aus mys |
| **Unbekannt (`404`)** | „Diese Terminwahl gibt es nicht mehr.“ mit technischem Code `404` klein darunter | Rückweg zur Nachbarschaft (`/`) |
| **Kein Mitglied (`403`)** | „Nur Mitglieder der Initiative können an der Terminwahl teilnehmen.“ mit technischem Code `403` klein darunter | Rückweg zur Initiative |
| **Gefüllt** | Vorschläge, Summen, Aktionen je Rolle | `200`; bei `zustand = offen` Stimmen und Bestätigen, bei `bestaetigt` Veröffentlichung, bei `verworfen` Hinweis |
| **Vorschläge angelegt (`200`)** | Seite neu lesen; Wahl `offen` mit Vorschlägen | Erneuter Aufruf nutzt dieselbe offene Wahl |
| **Stimme gesetzt (`200`)** | Seite neu lesen; eigene Stimme erkennbar | Wechsel `ja`/`nein` überschreibt die eigene Stimme |
| **Bestätigt (`200`)** | Seite neu lesen; `zustand = bestaetigt`, `gewaehlter_vorschlag_id` | Veröffentlichungsformular erscheint für die Leitung |
| **Veröffentlicht (`201`/`200`)** | Meldung „Der Termin ist veröffentlicht.“; Verweis auf `/termine.html` | Seite neu lesen; Wiederholung liefert denselben Termin |
| **Nicht erlaubt (`400`/`401`/`403`/`404`/`409`)** | `401` → `/anmelden.html`; `403` → passender Mitglieds-/Leitungssatz; `404` → „Diese Terminwahl gibt es nicht mehr.“; `409` → „Das ist im aktuellen Zustand nicht möglich.“; `400` → Satz aus der Antwort | Satz in einfacher Sprache mit technischem Code klein darunter (M16); der Dienst entscheidet |
| **Netzfehler** | Rückfalltext in einfacher Sprache mit technischem Code `netz` | „Erneut versuchen“ |

### 18.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Überschrift → Zustandssatz → Rückweg → Vorschläge/Stimmen/Bestätigen → Veröffentlichung → Rückweg.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen auch für Tastatur und Screenreader verständlich angekündigt.
- Bei 320 Pixeln kein horizontales Rollen; kein `localStorage`, kein `innerHTML`, kein `window.confirm`, keine absolute Adresse; Helfer aus `app.js` (`window.Mys`) benutzen.
- **M48 Fremdeinbau:** A10 Terminwahl setzt keinen Quelltext des Wirts voraus und keine fremden Speicher voraus.

## 19. A12 „Für dich" — Detail `[ENT]`

Zielbild Stufe 2 (E-MYS-144, Paket 12-04). Die Start-Übersicht folgt einer **festen Reihenfolge** — keine persönliche Auswahl, keine Gewichtung. Umgesetzt in `MYS-12-04`.

### 19.1 Zweck und Zugriff

- **Zweck:** Start-Übersicht „Für dich" — erst neue Nachrichten/Unterhaltungen, dann regionale Neuigkeiten (Heimatort und Nachbarorte).
- **Zugriff:** Nachbar mit gültiger Sitzung sieht beide Blöcke; **Gäste sehen nur Block 2** (regionale Neuigkeiten). Der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** Die Ansicht bindet an die vorhandenen Endpunkte für Beiträge und Gespräche; die Bindung für ungelesene Nachrichten liefert der Dienst seit `MYS-12-04`.

### 19.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** „Für dich" · Ort („Orsbeck") · Zustand (mys/RWI) · Hell/Dunkel.
2. **Block 1 „Nachrichten":** Unterhaltungen mit ungelesenen Nachrichten; je Zeile Name, Vorschau, Zähler, Zeit. Leer: „Noch keine Nachrichten".
3. **Block 2 „Regionale Neuigkeiten":** Beiträge aus Heimatort und Nachbarorten, chronologisch. Leer: „Noch nichts Neues in deiner Nachbarschaft".
4. **Schreiben:** gemeinsamer Knopf „Schreiben" öffnet A4 mit passender Vorauswahl.

### 19.3 Unterschiede am Rechner

- Zweispaltig: links Block 1 „Nachrichten", rechts Block 2 „Regionale Neuigkeiten"; die Reihenfolge bleibt in der Lesefolge erhalten.
- Der Ort im Kopf bleibt sichtbar; der Rückweg zur Nachbarschaft bleibt in einem Griff.

### 19.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Block 1 „Nachrichten" | Unterhaltungen mit ungelesenen Nachrichten, je Zeile Name, Vorschau, Zähler, Zeit; Klick öffnet die Unterhaltung (A8) |
| 2 | Block 2 „Regionale Neuigkeiten" | Beiträge aus Heimatort und Nachbarorten, chronologisch; Klick öffnet den Beitrag (A3) |
| 3 | „Schreiben" | öffnet A4 mit passender Vorauswahl (gebaut mit `MYS-12-12`): „Für dich" → `./schreiben.html`, „Nachbarschaftshilfe" → `./schreiben.html?bereich=hilfe` (Art `Gesuch`), „Gemeinsam aktiv" → `./schreiben.html?bereich=aktiv` (Art `Frage`); Bereichsangabe hat Vorrang vor der Konto-Voreinstellung, die Art bleibt änderbar (`[ENT]` E-MYS-156) |

### 19.5 Datenbindungen

- **Block 1 „Nachrichten":** liest `GET /api/mys/v1/gespraeche` (Feld `ungelesen`); Zeilen nur mit `ungelesen > 0`; Klick öffnet `./gespraeche.html?gespraech=<id>` und setzt beim Öffnen `POST /api/mys/v1/gespraeche/{id}/gelesen`; Zähler je Unterhaltung (M24 Ungelesen am Ort passt zum Nachrichten-Zähler).
- **Block 2 „Regionale Neuigkeiten":** Beiträge aus Heimatort und Nachbarorten, chronologisch; nutzt die bestehenden Beitragswege.
- **Ungelesen am Ort:** Quelle ist `GET /api/mys/v1/orte/{ort_id}/ungelesen` (`{ anzahl, seit }`); die Anzeige ist gebaut mit `MYS-12-30`: Hinweiszeile über der Liste (nur bei `anzahl > 0`), Knopf „Alles als gelesen markieren" setzt `POST /api/mys/v1/orte/{ort_id}/gelesen`; die Zahl wird nur angezeigt, nie an andere gesendet. Kein Zähler für andere, kein „zuletzt online".
- **Fähigkeiten und Leihangebote (M40):** gebaut mit `MYS-12-31` (Dienst) und `MYS-12-32` (Abschnitt im Bereich Nachbarschaftshilfe, Quelle `GET /api/mys/v1/leihangebote`, Suche und Art über die Abfrage, Zeile mit Abzeichen, Gegenstand, Anzeigename, Zeit, „Beitrag öffnen"; Kontakt über den Beitrag/M23; kein Ranking, keine Verfügbarkeit); Teil 3 mit `MYS-12-33` (Anzeige am Beitrag).
- **Keine Fachlogik im Browser:** Rechte und Sichtbarkeit prüft der Dienst (U2, V4).

### 19.6 Rechte und Sichtbarkeit

- **Gast:** sieht nur Block 2 (regionale Neuigkeiten); Block 1 bleibt ausgeblendet.
- **Nachbar:** sieht beide Blöcke in der festen Reihenfolge.
- Sichtbar: Ort im Kopf, Zustand (mys/RWI), leere Zustände benannt.
- Nicht sichtbar: Lesebestätigung, „schreibt gerade", „zuletzt online" (U8, M19).

### 19.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Noch keine Nachrichten" (Block 1) / „Noch nichts Neues in deiner Nachbarschaft" (Block 2) | jeweils eigener leerer Zustand |
| **Lädt** | Ruhiger Platzhalter („Wird geladen …") | kein leerer Bildschirm |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen"; bei `401` Weiterleitung zu A1 |
| **Gefüllt** | Block 1 und Block 2 in fester Reihenfolge | Chronologie, keine Gewichtung |

### 19.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Block 1 → Block 2 → „Schreiben".
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen auch für Tastatur und Screenreader verständlich angekündigt.
- Bei 320 Pixeln kein horizontales Rollen.

### 19.9 Benachrichtigungen `[ENT]`

Vorgabe für die spätere Mobil-Fassung: Benachrichtigungen folgen derselben Reihenfolge — **persönliche Nachricht zuerst, regionale Neuigkeit danach**. Keine Empfehlung, keine Gewichtung; die Reihenfolge ist fest.

Gebaut mit `MYS-12-16` (E-MYS-160): Hinweiszeile über Block 1 in `index.html`, nur angemeldet und nur bei `gesamt > 0`; Wortlaut „Neu seit deinem letzten Besuch:“, zuerst Nachrichten, dann Neuigkeiten, daneben Knopf „Als gelesen markieren“; `app.js` lädt `/api/mys/v1/benachrichtigungen` und sendet `POST /api/mys/v1/benachrichtigungen/gesehen`; `sw.js` Fassung `v17`.

Gebaut mit `MYS-12-21` (E-MYS-165): feste Reihenfolge **Nachrichten, Absagen, Neuigkeiten**; die Absage („Termin abgesagt“) sieht nur, wer zugesagt hat; drittes Template zwischen Nachrichten und Neuigkeiten in `index.html`; `sw.js` Fassung `v20`.

Gebaut mit `MYS-12-22` (E-MYS-166): feste Reihenfolge **Nachrichten, Erinnerungen, Absagen, Neuigkeiten**; die Erinnerung („Termin steht bevor“) sieht nur, wer zugesagt hat, ab 24 Stunden vor dem Beginn; sie verschwindet mit dem Lesestand („Als gelesen markieren“); viertes Template zwischen Nachrichten und Absagen in `index.html`; `sw.js` Fassung `v20`.

Gebaut mit `MYS-12-23` (E-MYS-167): feste Reihenfolge **Nachrichten, Antworten, Erinnerungen, Absagen, Neuigkeiten**; die Antwort („Neue Antworten auf deine Beiträge“) sieht nur, wessen eigener Beitrag beantwortet wurde, seit dem Lesestand; fünftes Template zwischen Nachrichten und Erinnerungen in `index.html`; `sw.js` Fassung `v20`.

Gebaut mit `MYS-12-24` (E-MYS-168): feste Reihenfolge **Nachrichten, Kontaktanfragen, Antworten, Erinnerungen, Absagen, Neuigkeiten**; die Kontaktanfrage („Neue Kontaktanfragen“) sieht nur, wer Empfänger einer offenen Anfrage ist, seit dem Lesestand; sechstes Template zwischen Nachrichten und Antworten in `index.html`; `sw.js` Fassung `v20`.

### 19.10 Kontaktanfragen `[ENT]`

- **Zweck:** offene Kontaktanfragen annehmen oder ablehnen und eigene Anfragen zurückziehen — ohne freien Text und ohne Eingabefeld vor der Annahme (M23, M27; E-MYS-65, E-MYS-169).
- **Zugriff:** nur Nachbar mit bestätigter Ortszugehörigkeit; `401` führt zu `./anmelden.html`, `403 nicht_bestaetigt` zeigt den Hinweis „Deine Ortszugehörigkeit ist noch nicht bestätigt.“ mit Link `./konto.html`. Der Dienst prüft bei jedem Zugriff (V4).
- **Reihenfolge:** zwei Listen — **„An dich“** (eingehend) und **„Von dir“** (ausgehend); je Liste absteigend nach `erstelltAm`. Je Zeile `gegenueberAnzeigename` (leer → „Unbekannt“) und `erstelltAm` in Ortszeit.
- **Zustände:** lädt, leer („Keine offenen Kontaktanfragen.“), Fehler (Satz mit „Erneut versuchen“), gefüllt.
- **Rechte:** nur der Empfänger nimmt an oder lehnt ab, nur der Absender zieht zurück. Die Annahme führt mit `gespraechId` direkt zu `./gespraeche.html?gespraech=<gespraechId>`; Ablehnen und Zurückziehen melden „Erledigt.“ und die Zeile verschwindet.
- **Kein freier Text:** vor der Annahme wird nichts geschrieben (E-MYS-65).
- **Wege:** `kontaktanfragen.html`/`kontaktanfragen.js`; Link im Hinweisbalken von `index.html` (Gruppe „Kontaktanfragen“), Knopf „Kontaktanfragen“ im Kopf von `gespraeche.html`; `sw.js` Fassung `v21`.

### 19.11 Blockierte Personen `[ENT]`

- **Zweck:** eigene aktive Blockierungen sehen und wieder freigeben — der Rückweg zur Wirkung aus M25 (E-MYS-170, WP-12-26).
- **Zugriff:** gültige Sitzung; **keine** bestätigte Ortszugehörigkeit nötig (wie beim Aufheben). `401` führt zu `./anmelden.html`. Der Dienst prüft bei jedem Zugriff (V4).
- **Zeilen:** je Zeile `anzeigename` (leer → „Unbekannt“), `erstelltAm` in Ortszeit und ein Knopf **„Freigeben“**; absteigend nach `erstelltAm`. Keine Konto-Kennung in der Antwort, kein fremder Eintrag. Darüber der feste Satz: „Blockierte Personen können dir keine Kontaktanfragen und keine Nachrichten schicken; ihre Beiträge werden dir nicht mehr angezeigt.“
- **Zustände:** lädt, leer („Du hast niemanden blockiert.“), Fehler (Satz mit „Erneut versuchen“), gefüllt.
- **Rechte:** nur die sperrende Person sieht und löst ihre Sperre; „Freigeben“ sendet `DELETE /api/mys/v1/sperren/<sperreId>`, bei `204` verschwindet die Zeile und „Freigegeben.“ erscheint; der Knopf ist während des Aufrufs `disabled`.
- **Kein freier Text:** kein Eingabefeld.
- **Wege:** `blockierungen.html`/`blockierungen.js`; Karte „Blockierte Personen“ in `konto.html` mit Knopf `./blockierungen.html`; `sw.js` Fassung `v22`.

## 20. A13 Persönlicher Treffpunkt — Detail

Zielbild Stufe 2.5 (E-MYS-182). Umgesetzt in `MYS-13-04`.

### 20.1 Zweck und Zugriff

- **Zweck:** die Beiträge eines Kontos auf einer eigenen Seite (`/person/<konto-kennung>`), öffentlich lesbar wie ein Beitrag.
- **Zugriff:** Gast und Nachbar lesen; kein wählbarer Benutzername, keine neue Kennung nach außen. Der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** die Ansicht bindet an die vorhandenen Beitragswege; die Konto-Kennung steht in der Adresse. Kopf aus `GET /api/mys/v1/personen/{kontoId}`, Liste aus `GET /api/mys/v1/personen/{kontoId}/beitraege`.

### 20.2 Bedienteile mit sichtbarem Text

1. **Kopf:** Anzeigename · Heimatort („Orsbeck") · Zustand (mys/RWI) · Hell/Dunkel.
2. **Verweis „Antworten":** `[VOR]` (E-MYS-191, folgt in eigenem Paket).
3. **Liste:** die Beiträge des Kontos mit `treffpunktart = persoenlich_und_ort`; Verlautbarungen erscheinen **nicht**. Je Zeile Art-Abzeichen (nur bei `art ≠ nicht_bestimmt`), Zeit, Anzeigename, Textanfang, Verweis `/beitrag.html?id=…`; „Ältere laden" über das Keyset.
4. **Verweis „Alle Beiträge des Ortes":** führt zu A14 (`ort.html`); ohne Heimatort ausgeblendet.

### 20.3 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Noch keine Beiträge." | ruhiger Hinweis, kein leerer Bildschirm |
| **Gast** | Liste lesbar, kein Schreiben | kein Zwang zu Konto oder Installation |
| **Kein Ort** | Kopf ohne Heimatort | Liste bleibt lesbar |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag (M16) | „Erneut versuchen" |

### 20.4 Abnahmepunkte

- Verlautbarungen fehlen auf dem persönlichen Treffpunkt.
- Der Verweis „Alle Beiträge des Ortes" führt zu A14.
- Die Adresse enthält die Konto-Kennung, keinen Anzeigenamen.
- Der Verweis „Antworten" ist `[VOR]` (E-MYS-191).

### 20.5 Gegenproben

1. **Verlautbarung:** Ein Beitrag mit `treffpunktart = nur_ort` erscheint auf A14, aber nicht auf A13.
2. **Gast:** Ein Gast öffnet `/person/<konto-kennung>` ohne Konto und sieht die Beiträge.

## 21. A14 Ortstreffpunkt — Detail

Zielbild Stufe 2.5 (E-MYS-181, E-MYS-183). Umgesetzt in `MYS-13-04`; Relevanz-Satz, Filter und Stichwortsuche umgesetzt in `MYS-13-05`.

### 21.1 Zweck und Zugriff

- **Zweck:** die Beiträge eines Ortes in der festen Relevanz-Reihenfolge (E-MYS-181).
- **Zugriff:** Gast liest; Nachbar mit bestätigter Ortszugehörigkeit darf schreiben, antworten und eine Lesung auslösen (E-MYS-180). Der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** die Ansicht bindet an die vorhandenen Beitragswege und den Lesungs-Endpunkt (`GET /api/mys/v1/beitraege?ort_id=…`).

### 21.2 Bedienteile mit sichtbarem Text

1. **Kopf:** Ort („Orsbeck") · Zustand (mys/RWI) · Hell/Dunkel.
2. **Relevanz-Satz:** sichtbarer Text über der Liste, wörtlich: „Zuerst, was in den letzten 24 Stunden kam. Danach die meistgelesenen Beiträge, dann die von gut vernetzten Nachbarn, dann die neuesten." (ein Satz, kein Zähler, keine Zahl). Umgesetzt in `MYS-13-05`.
3. **Liste:** je Zeile Art-Abzeichen, Zeit, Anzeigename (Verweis auf `/person/<verfasser_konto_id>`, nur wenn die Kennung in der Antwort steht), Textanfang mit anklickbaren Hashtags, Verweis `/beitrag.html?id=…`; geladen über `ordnung=relevanz` und `seite` (0-basiert), „Weitere laden" erhöht `seite` um 1 und hört bei `hatMehr = false` auf; ein Filterwechsel setzt `seite` auf 0. Umgesetzt in `MYS-13-05`.
4. **Filter:** Filterpanel wie A2 mit denselben sichtbaren Beschriftungen: „Zeitachse" (Alle Zeiträume, Heute, Letzte 7 Tage, Zeitraum mit „Von"/„Bis", Älter) und „Art" (Mehrfachauswahl, Beschriftung über `artLabel`); sie wirken über die vorhandenen Parameter `art`, `von`, `bis`. Stichwortsuche wie A2: „Stichwort", Knopf „Suchen", Knopf „Filter zurücksetzen", Aufruf `GET /api/mys/v1/suche?q=…&ort_id=…` mit demselben `von`/`bis`; Treffer in derselben Zeilendarstellung; Zustände „Suche läuft …", Fehlersatz mit Code, leerer Satz. Umgesetzt in `MYS-13-05`.
5. **Verlautbarungen:** Zeilen mit `treffpunktart = nur_ort` tragen sichtbar die Kennzeichnung „Nur auf dem Ortstreffpunkt".
6. **Verweis „Beitrag schreiben":** führt zu A4 mit Vorauswahl (`schreiben.html?nur_ort=1`); nur sichtbar, wenn die Sitzung schreiben darf (E-MYS-183).

### 21.3 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Noch keine Beiträge in diesem Ort." | ruhiger Hinweis |
| **Gast** | Liste lesbar, keine Lesung gezählt | kein Zwang zu Konto |
| **Kein Ort** | Kopf ohne Ort, „Ort wählen" mit Ortsspeicher wie A2 | Liste bleibt lesbar |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag (M16) | „Erneut versuchen" |

### 21.4 Abnahmepunkte

- Die Reihenfolge folgt den vier Stufen aus E-MYS-181 und ist sichtbar erklärt. Umgesetzt in `MYS-13-05`.
- Eine Lesung wird nur für angemeldete Konten gezählt, je Konto und Beitrag einmal; die eigene Lesung des Verfassers zählt nicht. Umgesetzt in `MYS-13-05`.
- Verlautbarungen sind gekennzeichnet und bleiben über die Adresse öffentlich lesbar.

### 21.5 Gegenproben

1. **Doppelte Lesung:** Zweimaliges Öffnen desselben Beitrags durch dasselbe Konto zählt nur eine Lesung. Umgesetzt in `MYS-13-05`.
2. **Verlautbarung:** Ein Beitrag mit `treffpunktart = nur_ort` erscheint auf A14, fehlt auf A13, bleibt aber als Gast über die Adresse lesbar.

## 22. A15 Thementreffpunkt — Detail

Zielbild Stufe 2.5 (E-MYS-184). Umgesetzt in `MYS-13-03`.

### 22.1 Zweck und Zugriff

- **Zweck:** die Beiträge zu einem Hashtag (`/thema/<tag>`).
- **Zugriff:** Gast und Nachbar lesen; der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** die Ansicht bindet an die vorhandenen Beitragswege; Hashtags im Text sind anklickbar.

### 22.2 Bedienteile mit sichtbarem Text

1. **Kopf:** „Thema #<tag>" · Zustand (mys/RWI) · Hell/Dunkel.
2. **Umschalter „nur mein Ort / überall":** „nur mein Ort" sendet das `ort_id` des angezeigten Ortes, „überall" sendet `ueberall=true`; ohne bekannten Ort ist der Umschalter ausgeblendet und die Liste wird ortsübergreifend geladen.
3. **Liste:** Beiträge mit dem Hashtag in denselben Zeilen wie der Ortstreffpunkt (Art-Abzeichen nur bei `art ≠ nicht_bestimmt`, Zeit, Anzeigename, Textanfang, Verweis `/beitrag.html?id=…`), „Ältere laden" über das Keyset.
4. **Hashtags im Text:** `#wort` ist ein Verweis auf `/thema/<normiertes wort>`; der Text wird als Textknoten eingesetzt, die Verweise daneben gehängt (kein HTML aus Beitragstext).

### 22.3 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Zu diesem Thema gibt es noch keine Beiträge." | erklärt sich selbst |
| **Gast** | Liste lesbar | kein Zwang zu Konto |
| **Kein Ort** | Umschalter „nur mein Ort" ausgeblendet | Liste bleibt lesbar |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag (M16) | „Erneut versuchen" |

### 22.4 Abnahmepunkte

- Der leere Zustand erklärt sich.
- Hashtags im Text sind anklickbar und führen zu A15.
- Der Umschalter „nur mein Ort / überall" wirkt.
- Die Seite ist unter `/thema/<tag>` erreichbar; `#Hilfe` und `#hilfe` führen zum selben Thementreffpunkt.

### 22.5 Gegenproben

1. **Normierung:** `#Hilfe` und `#hilfe` führen zum selben Thementreffpunkt.
2. **Gast:** Ein Gast öffnet `/thema/<tag>` ohne Konto und sieht die Beiträge.

## 23. A16 Gruppe — Detail

Zielbild Stufe 2.5 (E-MYS-185). Umgesetzt in `MYS-13-06`.

### 23.1 Zweck und Zugriff

- **Zweck:** eine Gruppe anlegen und ihren Gruppentreffpunkt mit Beiträgen und Mitgliederliste nutzen.
- **Zugriff:** Nachbar mit gültiger Sitzung legt an und tritt bei; die Sichtbarkeit (`oeffentlich_kommentierbar`, `oeffentlich_lesbar`, `privat`) regelt Lesen und Kommentieren. Der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** die Ansicht bindet an die vorhandenen Beitragswege und die Gruppen-Endpunkte.

### 23.2 Bedienteile mit sichtbarem Text

1. **Gruppe anlegen:** Name, Sichtbarkeit, Ort.
2. **Gruppentreffpunkt:** Beiträge der Gruppe.
3. **Mitgliederliste:** Mitglieder der Gruppe.
4. **Knöpfe „Beitreten" / „Verlassen":** Mitgliedschaft ändern.
5. **Namensprüfung:** Namensgleichheit bei öffentlichen Gruppen wird vor dem Anlegen geprüft und verständlich gemeldet (E-MYS-185).

### 23.3 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Noch keine Beiträge in dieser Gruppe." | ruhiger Hinweis |
| **Gast** | öffentliche Gruppe lesbar, kein Beitreten | kein Zwang zu Konto |
| **Kein Ort** | Anlegen ohne Ort nicht möglich | verständlicher Hinweis |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag (M16) | „Erneut versuchen" |

### 23.4 Abnahmepunkte

- Namensgleichheit bei öffentlichen Gruppen wird vor dem Anlegen geprüft und verständlich gemeldet.
- Private Gruppen sind nur für Mitglieder sichtbar.
- Öffentliche Gruppen erscheinen auf dem Ortstreffpunkt ihres Ortes.

### 23.5 Gegenproben

1. **Doppelter Name:** Eine zweite öffentliche Gruppe mit demselben Namen wird vor dem Anlegen abgewiesen; eine private Gruppe darf denselben Namen tragen.
2. **Beitreten/Verlassen:** „Beitreten" nimmt in die Mitgliederliste auf, „Verlassen" entfernt; die Mitgliedschaft geht als geschlossenes RWI-Verhältnis hinaus (E-MYS-178).

## 24. A17 Kontaktliste — Detail

Zielbild Stufe 2.5 (E-MYS-195). Umgesetzt in `MYS-13-07`.

### 24.1 Zweck und Zugriff

- **Zweck:** angenommene Kontakte sehen und mit einem Klick eine Unterhaltung öffnen.
- **Zugriff:** nur angemeldet mit bestätigter Ortszugehörigkeit; der Dienst prüft bei jedem Zugriff (V4).
- **Bindung:** `GET /api/mys/v1/kontakte` und `POST /api/mys/v1/kontakte/{kontoId}/gespraech`; Einstieg über die Bereichsleiste („Kontakte"), den persönlichen Treffpunkt (Knopf „Schreiben" bei bestehendem Kontakt, sonst „Kontaktanfrage") und die Kontaktanfrage-Seite (nach dem Annehmen zur Kontaktliste).

### 24.2 Bedienteile mit sichtbarem Text

1. **Kontaktliste:** Anzeigename, Ort und Knopf „Schreiben".
2. **Sperrzustand:** „Schreiben nicht möglich", Knopf deaktiviert; der Kontakt bleibt sichtbar.
3. **Leerer Zustand:** „Noch keine Kontakte — aus einer angenommenen Kontaktanfrage wird ein Kontakt".
4. **Mehr laden:** erscheint, solange `hatMehr` gilt.

### 24.3 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Noch keine Kontakte — aus einer angenommenen Kontaktanfrage wird ein Kontakt" | ruhiger Hinweis |
| **Lädt** | „Kontakte werden geladen …" | ruhiger Hinweis |
| **Gesperrt** | „Schreiben nicht möglich" | Knopf deaktiviert, Kontakt bleibt sichtbar |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag (M16) | „Erneut versuchen" |

### 24.4 Abnahmepunkte

- Ein Klick auf „Schreiben" öffnet die vorhandene Unterhaltung oder legt sie an und wechselt nach `gespraeche.html`.
- Eine Sperre in irgendeiner Richtung zeigt „Schreiben nicht möglich" und verhindert das Öffnen (`403`).
- Kontakte entstehen nur über eine angenommene Kontaktanfrage.

### 24.5 Gegenproben

1. **Doppelter Klick:** Ein zweiter Aufruf von `POST …/gespraech` liefert dieselbe `gespraechId`.
2. **Gesperrt:** Nach einer Sperre bleibt der Kontakt in der Liste, der Knopf ist deaktiviert.

**Änderungsprotokoll:** 0.52 · 01.01.2027 — `MYS-13-07`: A17 Kontaktliste in der Übersicht und als Abschnitt § 24, Seiten `kontakte.html`/`kontakte.js`, Eintrag „Kontakte" in der Bereichsleiste, Knopf „Schreiben"/„Kontaktanfrage" auf dem persönlichen Treffpunkt, Kontaktanfrage-Seite verlinkt nach dem Annehmen auf die Kontaktliste. 0.51 · 01.01.2027 — `MYS-13-06`: A16 ohne `[VOR]`, „Umgesetzt in `MYS-13-06`", Seiten `gruppen.html`/`gruppe.html`, Abschnitt „Gruppen an diesem Ort" auf A14, `?gruppe=` im Composer. 0.50 · 01.01.2027 — `MYS-13-05`: A14 Relevanz-Satz, Filter „Zeitachse"/„Art" und Stichwortsuche ohne `[VOR]`, „Umgesetzt in `MYS-13-05`", Abnahmepunkte 21.4 und Gegenprobe 21.5.1 ohne `[VOR]`, Satz „Die Liste sortiert bis `13-05` neueste zuerst" gestrichen.
