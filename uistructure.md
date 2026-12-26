# MeetYourStreet · uistructure.md

**Fassung:** 0.8 · **Stand:** 23.12.2026 · **Rolle:** Oberfläche · **Rang:** höchster Rang für die Oberfläche (README § 5.1, U0)

**Geltungsbereich:** WP-00c. Verbindliche Grundlage der Oberfläche für Stufe 1. A1–A11 als knappe Übersicht mit Zuordnung zu M43–M48; **A2 und A3 im Detail**. Keine Vorlagen, keine Skripte, keine Programmierung, keine erfundenen Prüfsummen.

**Quellen:** README §§ 1.5, 3.8–3.9, 6, 7.2; VORAB-PLAN.md WP-00c; AGENTS.md U0. **Regel U0:** Jede Änderung an der Oberfläche beginnt hier — vor Vorlage, Stil und Verhalten.

## 1. Grundsätze und Grenzen

- **Mobiltelefon zuerst.** Schmale Bildschirme ab 320 CSS-Pixeln sind der Ausgangspunkt; der Rechner ergänzt, nicht umgekehrt.
- **Einfach, freundlich, gut lesbar.** Einfache deutsche Beschriftungen (U6, P6). Keine Fachsprache in der Oberfläche.
- **Bootstrap und Alpine.js**, örtlich unter `lib/` (U7). Keine neuen Abhängigkeiten, keine fremden Server (P5, NFA-04). Fassung und Prüfsumme werden erst nach echter Prüfung in WP-01 eingetragen; hier stehen **keine erfundenen Werte**.
- **Nur Bootstrap-Klassen und Bausteine aus dieser Datei** (U1). Keine eigenen Farbwerte oder Stilangaben in Vorlagen.
- **Keine Fachlogik im Browser** (U2). Der Browser zeigt und schickt; Regeln und Rechte prüft der Dienst.
- **Kein Dokumentenmodell, keine Nutzertexte als Auszeichnung** (U3). Alpine-Bindung statt eingefügtes HTML.
- **Vier Zustände je Ansicht:** leer, lädt, Fehler, gefüllt (U4).
- **Hell und Dunkel** über das Bootstrap-Thema; Wahl bleibt erhalten (U5).
- **Kein sozialer Druck:** keine Lesebestätigung, kein „schreibt gerade“, kein „zuletzt online“, keine Zahl, die drängt (U8, P5).
- **Ohne Maus bedienbar:** Grundschrift ≥ 16 px, Ziele ≥ 44 px, Kontrast WCAG AA, Fokus sichtbar, nichts nur bei Mausberührung sichtbar (U9).

## 2. Gemeinsamer Aufbau

### 2.1 Fünf Bereiche nach README § 6.3

| Bereich | Was ich dort tun kann | Einstieg |
|---|---|---|
| **Meine Nachbarschaft** | Neuigkeiten lesen, fragen, warnen, Ort wechseln | A2, Startseite |
| **Nachbarschaftshilfe** | „Ich suche“ oder „Ich biete“ wählen; offene Gesuche zuerst | A2 mit Filter, kein zweiter Bestand |
| **Gemeinsam aktiv** | „Wer hat Lust auf …?“ veröffentlichen, Initiativen entdecken oder fortsetzen | A2 mit Filter, A10 |
| **Veranstaltungen** | Heute, Wochenende oder Zeitraum wählen; kostenlose Angebote finden | A11 |
| **Gespräche** | Anfragen beantworten und Absprachen wiederfinden | A8 |

Der gewählte Ort bleibt beim Wechsel zwischen den öffentlichen Bereichen erhalten. Gespräche gehören zum Konto. Ein gemeinsamer Knopf **„Schreiben“** öffnet A4 mit passender Vorauswahl.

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
| **A1 Ankommen** | Anmelden, Konto anlegen, bestätigen | 1 | M02–M04, M27 | M46 (Installation), M48 (Fremdeinbau) |
| **A2 Meine Nachbarschaft** | Pinnwand des Heim-Ortes, Filter nach Art, Orte in der Nähe | 1 | M01, M05, M10–M13, M16, M19, M32, M34, M43, M44 | M43, M44, M45, M46, M47, M48 |
| **A3 Beitrag** | ein Aushang mit Antworten, feste Adresse zum Teilen | 1 | M06–M09, M14, M16, M23, M25, M32–M34, M43–M45 | M43, M44, M45, M46, M47, M48 |
| **A4 Aushang schreiben** | Text, Art, Ort — drei Angaben, mehr nicht | 1 | M06, M16, M27 | M48 |
| **A5 Fremder Ort** | hineinschauen, deutlich sichtbar als Gast | 1 | M10, M11, M16 | M48 |
| **A6 Mein Konto** | Anzeigename, Ort, Erscheinungsbild, Abmelden, Löschung | 1 | M02–M04, M15, M19 | M45, M48 |
| **A7 Thema** | Bündel zu einem Anliegen; Stufe 1 als Zuordnung am Beitrag | 1 (leicht), 2 (voll) | M14 | M48 |
| **A8 Gespräche** | Anfragen, Einzelgespräche und Gruppen mit klarer Anzeige des Empfängerkreises | 1 | M23, M25–M27, M43–M45 | M43, M44, M45, M48 |
| **A9 Moderation** | vertraulicher Meldeeingang, Entscheidung und Begründung; nur Berechtigte | 1 | M25–M27 | M45, M48 |
| **A10 Initiative** | öffentliche Einladung und Ergebnis; getrennt davon interne Absprachen und Terminwahl | 1 | M32–M37, M43–M45 | M43, M44, M45, M48 |
| **A11 Kalender** | Termine als Tagesliste, keine komplizierte Monatsansicht auf dem Telefon | 1 | M17, M35, M43, M44 | M43, M44, M48 |

**M43–M48 im Überblick:** M43 SignalR (A2, A3, A8, A10, A11); M44 Wiederanschluss (A2, A3, A8, A10, A11); M45 Rechtewechsel (A2, A3, A6, A8, A9, A10); M46 Installation (A1, A2, A3); M47 Netzausfall und Aktualisierung (A2, A3); M48 Fremdeinbau (alle Ansichten).

## 4. A2 Meine Nachbarschaft — Detail

### 4.1 Zweck und Zugriff

- **Zweck:** Pinnwand des Heim-Ortes, neueste zuerst; Filter nach Art und Zeit; Orte in der Nähe; Einstieg in Hilfe, Initiativen und Kalender.
- **Zugriff:** Gast liest öffentliche Beiträge; Nachbar mit bestätigter Ortszugehörigkeit darf schreiben, antworten, zusagen und Kontakt anfragen. Ohne Konto kein Schreiben; kein Zwang zu Konto oder Installation beim Lesen.

### 4.2 Skizze für schmale Bildschirme (320–430 CSS-Pixel)

1. **Kopf:** „Meine Nachbarschaft“ · Ort („Orsbeck“) · Zustand (mys/RWI) · Knopf „Ort wechseln“.
2. **Bereichsleiste:** Meine Nachbarschaft · Nachbarschaftshilfe · Gemeinsam aktiv · Veranstaltungen · Gespräche.
3. **Filterzeile:** Art (Mehrfachauswahl) · Zeitachse (heute / 7 Tage / Zeitraum / älter) · „Orte in der Nähe“.
4. **Hinweisstreifen:** „Neue Beiträge anzeigen“ (ohne Sprung der Leseposition) · bei RWI-Ausfall der RWI-Hinweis · bei unterbrochener Echtzeit der Echtzeitstatus.
5. **Liste:** je Beitrag Art, Zeit, Anzeigename, Textanfang; ein Griff öffnet A3. „Ältere laden“ am Ende.
6. **Schreiben:** ein gemeinsamer Knopf „Schreiben“ öffnet A4 mit passender Vorauswahl.

### 4.3 Unterschiede am Rechner

- Zweispaltig: links die Liste, rechts ein ruhiger Bereich für Filter und „Orte in der Nähe“.
- Die Bereichsleiste bleibt oben sichtbar; der Ort im Kopf bleibt sichtbar.
- Die Liste bleibt chronologisch, neueste zuerst; die Leseposition springt bei neuen Beiträgen nicht.

### 4.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Ort wählen / wechseln | Pinnwand des gewählten Ortes; Rückweg in einem Griff |
| 2 | Filter Art / Zeit | Liste neu laden; leeres Ergebnis wird erklärt (M12, M13) |
| 3 | „Orte in der Nähe“ | Liste der Orte im Umkreis; ein Griff zum Wechseln (M11) |
| 4 | „Neue Beiträge anzeigen“ | Neue Beiträge werden oben eingefügt, ohne die Leseposition zu verschieben (M43) |
| 5 | „Ältere laden“ | Nächste Seite ohne Doppeleinträge (M05) |
| 6 | „Schreiben“ | A4 mit passender Vorauswahl |
| 7 | „Ich helfe“ / „Ich mache mit“ | Je nach Art die passende Hauptaktion; „Ich helfe“ sendet eine Kontaktanfrage nach M23; „Ich mache mit“ ist eine Zusage, kein Beitritt (M32, M34) |
| 8 | „Weiterempfehlen“ | Kopiert nur den öffentlichen Verweis |
| 9 | „Danke“ | Persönliche Rückmeldung ohne öffentlichen Zähler |

### 4.5 Datenbindungen

- **Zustand im Kopf:** `GET /api/mys/v1/meta` (M01) — mys und RWI erreichbar; Hinweis bei RWI-Ausfall.
- **Pinnwand:** Beiträge des gewählten Ortes mit Art, Zeit, Anzeigename, Textanfang; Filter nach Art und Zeitraum; „Ältere laden“ über den letzten Eintrag (Keyset, keine Doppeleinträge).
- **Orte:** Ortssuche nach PLZ oder Ortsname; „Orte in der Nähe“ aus dem Ortskatalog (M10, M11).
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
2. **Beitrag:** Art, Zeit, Anzeigename, Text; bei fremdem Ort die Herkunft („aus Wassenberg“); bei Bearbeitung ein Hinweis („bearbeitet“).
3. **Hauptaktion:** genau **eine** passende Hauptaktion neben „Antworten“ (z. B. „Ich helfe“ oder „Ich mache mit“).
4. **Antworten:** chronologisch; öffentliche Antworten mit Anzeigename und Text; gelöschte Elternbeiträge als neutraler Platzhalter ohne Namen und Text, Antworten bleiben erhalten.
5. **Weitere Aktionen:** „Privater Kontakt“ (M23), „Melden“ (M25), „Blockieren“ (M25), „Bearbeiten“/„Löschen“ nur beim eigenen Beitrag.
6. **Empfängerkreis:** vor dem Senden ausdrücklich „Öffentlich für alle“, „Nur für Mitglieder“ oder Name des Gegenübers.

### 5.3 Unterschiede am Rechner

- Zweispaltig: links der Beitrag und die Antworten, rechts die Aktionen und der Empfängerkreis.
- Die Hauptaktion bleibt neben „Antworten“ sichtbar; weitere Aktionen sind ruhig darunter.
- Die Leseposition bleibt bei neuen Antworten erhalten; neue Antworten werden über einen Hinweis angeboten.

### 5.4 Reihenfolge und Aktionen

| Reihenfolge | Aktion | Wirkung |
|---|---|---|
| 1 | Beitrag lesen | Art, Zeit, Anzeigename, Text, Ort, Herkunft, Bearbeitungshinweis |
| 2 | „Antworten“ | Öffentliche Antwort; Antwort auf Antwort möglich; chronologisch (M08) |
| 3 | Hauptaktion | „Ich helfe“ sendet Kontaktanfrage nach M23; „Ich mache mit“ ist Zusage, kein Beitritt (M32, M34) |
| 4 | „Beitritt“ (nur Initiative) | Beitritt zur Initiative; Zusage ist kein Beitritt (M33) |
| 5 | „Privater Kontakt“ | Kontaktanfrage nach M23; erst nach Annahme schreiben |
| 6 | „Weiterempfehlen“ | Kopiert nur den öffentlichen Verweis |
| 7 | „Danke“ | Persönliche Rückmeldung ohne öffentlichen Zähler |
| 8 | „Melden“ / „Blockieren“ | Vertrauliche Meldung; Blockieren wirkt sofort (M25) |
| 9 | „Bearbeiten“ / „Löschen“ | Nur eigener Beitrag; Löschen entfernt Text und Verfasserzuordnung (M09, ZM5) |

### 5.5 Datenbindungen

- **Beitrag:** fester Permalink; Art, Zeit, Anzeigename, Text, Ort, Herkunft, Bearbeitungshinweis.
- **Antworten:** chronologisch; `elternbeitrag_id`; gelöschter Elternbeitrag als neutraler Platzhalter ohne Namen und Text.
- **Thema:** optionale Zuordnung (M14); Themenseite listet das Bündel über alle Orte.
- **Hilfegesuch:** Stand `gesucht`, `hilfe_gefunden`, `erledigt`; nur `gesucht` in der offenen Liste; keine öffentliche Nennung der helfenden Person (M34).
- **Termin:** Beginn, Ende, Ort, Zeitzone, Absage, Sichtbarkeit (M35).
- **Zusage:** nur Organisation sieht die Zusageliste; Zusage ist kein Beitritt (M32).
- **Initiative:** öffentliche Einladung und Ergebnis; interne Absprachen und Terminwahl getrennt (M33, M36, M37).
- **Echtzeit:** SignalR `Changed` mit Bereich `board` oder `inbox`; keine Inhalte im Hinweis; erst nach erfolgreicher Speicherung und Veröffentlichung (E29).

### 5.6 Rechte und Sichtbarkeit

- Gast: öffentlichen Beitrag und öffentliche Antworten lesen; kein Schreiben, kein Beitritt, kein privater Kontakt.
- Nachbar: antworten, zusagen, beitreten, Kontakt anfragen; private Gespräche nur nach Zustimmung.
- Nur Mitglieder lesen und schreiben im Gruppenraum; nur die Organisation sieht die Zusageliste; keine öffentliche Nennung der helfenden Person.
- Sichtbar: Empfängerkreis vor dem Senden, Herkunft bei fremdem Ort, Bearbeitungshinweis, Absage am alten Verweis.
- Nicht sichtbar: Lesebestätigung, „schreibt gerade“, „zuletzt online“, öffentlicher Zähler für „Danke“.

### 5.7 Zustände

| Zustand | Anzeige | Verhalten |
|---|---|---|
| **Leer** | „Dieser Beitrag hat noch keine Antworten.“ | „Antworten“ anbieten; Hauptaktion bleibt sichtbar |
| **Lädt** | Ruhiger Platzhalter („Beitrag wird geladen …“) | Kein leerer Bildschirm; keine springende Leseposition |
| **Fehler** | Satz in einfacher Sprache mit Vorschlag; technischer Code klein darunter (M16) | „Erneut versuchen“; bei RWI-Ausfall Hinweis und bekannte Inhalte aus mys |
| **Gefüllt** | Beitrag, Antworten, Aktionen, Empfängerkreis | Neue Antworten über Hinweis; Leseposition bleibt |

### 5.8 Tastatur, Fokus, Kontrast, Sichtbarkeit

- Ohne Maus bedienbar; Tab-Reihenfolge: Kopf → Beitrag → Hauptaktion → Antworten → weitere Aktionen.
- Fokus deutlich sichtbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.
- Nichts nur bei Mausberührung sichtbar; Statusmeldungen auch für Tastatur und Screenreader verständlich.
- Bei 320 Pixeln kein horizontales Rollen; bei geöffneter Bildschirmtastatur bleiben Eingabe und Senden erreichbar.

## 6. Gemeinsame Zustände und Störungen

- **RWI-Ausfall:** Hinweis im Kopf; bekannte Ortsbeiträge über mys lesbar; keine vollständige Umkreissuche; RWI-Ausfall ist weder SignalR- noch Netzausfall (M01).
- **Unterbrochene Echtzeit:** Anwendung bedienbar; REST bleibt maßgeblich; Wiederanschluss mit wachsenden Abständen; Abgleich nach Wiederkehr; keine unberechtigten Hinweise nach Rechtewechsel (M44, M45).
- **Fehlendes Netz:** neutrale Ersatzseite nur bei echtem Netzfehler; kein Versand und keine Warteschlange ohne Netz; keine privaten Speicherreste; Serverfehler bleiben erkennbar (M47).
- **Neue Beiträge:** „Neue Beiträge anzeigen“ statt Sprung der Leseposition (M43).
- **Gelöschte Elternbeiträge:** neutraler Platzhalter ohne Namen und Text; Antworten bleiben erhalten (BEITRAG-01).
- **Rechtewechsel:** Nach Austritt, Sperre, Sitzungsende oder Kontowechsel keine unberechtigten Hinweise, Inhalte oder alten Antworten (M45).

## 7. Gedankliche Gegenproben (geplante Prüfungen)

Diese Gegenproben sind **geplant**; es liegen keine Geräteergebnisse vor. Sie werden in WP-06 und WP-06a–06e ausgeführt.

1. **Gast öffnet geteilten Beitrag:** Der Beitrag öffnet sich ohne Konto und ohne Installation; Empfängerkreis ist sichtbar; öffentliche Antwort, Zusage, Beitritt und privater Kontakt sind getrennt; kein Zwang zu Konto oder Installation.
2. **Nachbar wechselt Ort und kehrt zurück:** Der Ort im Kopf ändert sich; der Rückweg gelingt in einem Griff; der gewählte Ort bleibt beim Wechsel zwischen den öffentlichen Bereichen erhalten.
3. **Hilfegesuch und Initiative aus Orsbeck:** „Ich helfe“ sendet eine Kontaktanfrage nach M23, ohne öffentliche Nennung der helfenden Person; „Ich mache mit“ ist eine Zusage, kein Beitritt; die Initiative entsteht aus dem Aushang, öffentliche Antworten bleiben, ein gelöschter Ursprungsbeitrag wird nicht wiederhergestellt.
4. **320 Pixel Breite mit Bildschirmtastatur:** kein horizontales Rollen; Eingabe und Senden bleiben erreichbar; Ziele ≥ 44 px; Grundschrift ≥ 16 px; Kontrast WCAG AA.

## 8. Offene Entscheidungen

| Nr. | Punkt | Stand | Vorschlag | Blockiert |
|---|---|---|---|---|
| UI-01 | Genaue API-Endpunkte für Pinnwand, Beitrag und Antworten | `[OFF]` | in WP-00d festlegen; hier nur fachliche Bindungen | WP-00d, WP-06 |
| UI-02 | Fassung und Prüfsumme von Bootstrap und Alpine.js | `[OFF]` | erst nach echter Prüfung in WP-01 eintragen; keine erfundenen Werte | WP-01, WP-06 |
| UI-03 | Genaue Beschriftung der Hauptaktion je Art | `[VOR]` | „Ich helfe“ bei Gesuch, „Ich mache mit“ bei Initiative/Veranstaltung | WP-06 |
| UI-04 | Zeitachse als Filter in A2 oder eigene Ansicht | `[VOR]` | Filter in A2; eigene Ansicht erst bei Bedarf | WP-06 |
| UI-05 | „Danke“ ohne Speicherung | `[VOR]` | lokale persönliche Rückmeldung ohne öffentlichen Zähler | WP-06 |
| UI-06 | Genaue Fehlermeldungen in einfacher Sprache | `[VOR]` | M16-Muster; technischer Code klein darunter | WP-06 |

## 9. Abnahme und Gegenprobe

- A1–A11 sind als Übersicht vorhanden und M43–M48 zugeordnet.
- A2 und A3 sind mit Zweck, Zugriff, Skizze für schmale Bildschirme, Unterschieden am Rechner, Reihenfolge, Aktionen, Datenbindungen, Rechten, Zuständen, Tastatur, Fokus, Kontrast und Sichtbarkeit beschrieben.
- RWI-Ausfall, unterbrochene Echtzeit und fehlendes Netz sind getrennt behandelt.
- Neue Beiträge ohne Sprung der Leseposition; gelöschte Elternbeiträge ohne Namen und Text, Antworten erhalten.
- Keine Vorlagen, keine Skripte, keine erfundenen Prüfsummen.
- Quellen und Prüfsummen werden erst nach echter Prüfung eingetragen.
