# MeetYourStreet · Arbeitsvertrag für Zoo Code

Planungsstand 0.8 · 21.12.2026 · Nur in diesem Projekt arbeiten. Ein Auftrag = ein Paket aus `VORAB-PLAN.md`. Kein automatischer Folgeauftrag, keine Unteragenten. WP-00a ist abgenommen; der nächste Durchgang ist WP-00b. Lies nicht jedes Mal das ganze Pflichtenheft.

## Übergabe per Datei – nur für dieses Projekt

Bei Modellwechsel oder neuem Gespräch: [Kurzanleitung für Hermes und Zoo Code](HERMES-ZOOCODE.md). Maßgeblich bleiben die folgenden Regeln und der aktuelle Stand der Übergabedateien.

- **Zoo Code:** Bei Bernds ausdrücklichem „Weiter“ zuerst `AUFTRAG.md` und `BERICHT.md` lesen. Für diesen Durchgang gilt der aktuelle Datei-Auftrag als ein Paket, nicht der alte Einstiegsauftrag. Nur bei `Freigabe: BEREIT`, gleicher Kennung und `Status: AUSSTEHEND` starten. Fehlt etwas oder ist der Status anders, kurz melden und anhalten. Keine parallelen Durchgänge.
- **Zoo Code** setzt vor der Arbeit `Status: IN_ARBEIT`, am Ende `Status: FERTIG` oder `Status: BLOCKIERT` in `BERICHT.md`. Kennung erhalten, Vorlage knapp ausfüllen. Im Gespräch genügt Status und gegebenenfalls eine Frage. `AUFTRAG.md` nicht ändern. Nach Abbruch nur auf ausdrückliche Bitte fortsetzen.
- **Hermes (Federführung):** Bei „Prüfen“ oder per Wächter Kennung und Bericht lesen, betroffene Projektdateien selbst prüfen. Offene fachliche Entscheidungen trifft Hermes selbst und hält sie in `docs/entscheidungen.md` fest. Danach Folge- oder Nachbesserungsauftrag mit neuer Kennung, `Freigabe: BEREIT`, `Auto-Weiter: JA` bereitstellen und Bericht auf `AUSSTEHEND` setzen. Nur bei äußeren Grenzen (Geld, Zugangsdaten, Veröffentlichung, fremde Projekte, Datenverlust, Rechtslage) vorlegen. Laufende Aufträge nicht überschreiben.
- **Auto-Weiter:** Enthält `AUFTRAG.md` die Zeile `Auto-Weiter: JA`, startet `scripts/zoo_auto_weiter.py` den Auftrag selbst (Zoo Code erhält „Weiter“). Zoo Code behandelt das wie Bernds „Weiter“. Ohne diese Zeile startet nichts automatisch.
- **Versionierung:** `scripts/git-autocommit.sh` sichert den Stand im Zeittakt automatisch. Zoo Code führt selbst keine Git-Befehle aus (keine Commits, kein Reset, kein Checkout), damit keine fremden Änderungen überschrieben werden.
- Keine automatische Überwachung, keine automatischen Modellaufrufe und keine Folgeaufträge ohne erneutes „Weiter“. Die Dateien enthalten keine Zugangsdaten. Dieser Abschnitt ersetzt keine Freigabe für zusätzliche Arbeiten.

## Quellen der Wahrheit

- **V0 Daten:** Vor jeder Änderung Felder, Typen, Schlüssel, Indizes, Ableitungen und Zusicherungen prüfen. Nur die Rolle Datenhaltung schreibt `datastructure.md`. Reihenfolge: Definition dort → `db/mys-schema.sql` → Migration → Code. SQL ist die ausführbare Form. Gegenprobe in beide Richtungen, eine Zeile je Spalte. Ohne Nachtrag keine Abnahme, auch bei grünen Tests.
- **U0 Oberfläche:** Nur die Rolle Oberfläche schreibt `uistructure.md`. Zuerst Ansicht, Zustand, Bindung, Zugriffsrecht, Bibliotheksfassung und Prüfsumme dort festlegen, dann Vorlage, Stil und Verhalten ändern. Fehlende Definitionen melden, nicht improvisieren.
- `README.md` ist das Pflichtenheft. § 2 P0–P6, § 3.6 Adressregeln A1–A5, § 6.1 U0–U9 und § 7 gelten. **A1–A11 in § 6.2 sind Ansichten**, keine Adressregeln. `[ENT]` gilt, `[VOR]` ist ein Vorschlag, `[OFF]` keine Erlaubnis. Widersprüche vor Umsetzung kurz melden. `abbildung-rwi.md` erklärt nur die Zuordnung. Noch fehlende Dokumente entstehen in WP-00. Rollen bezeichnen Zuständigkeiten, keine installierten Sondermodi.

## Grenzen

- **V1** .NET 10, PostgreSQL 19, Dapper und SQL. Eigene Prüfdatenbank, kein SQLite und keine Migration beim Start; sonst prüfen wir ein anderes System oder ändern fremde Daten.
- **V2** `Mys.Core` kennt keine Datenbank oder Oberfläche. Datenhaltung implementiert die Schnittstellen des Kerns. `Mys.Web` liefert Endpunkte, SignalR und statische Inhalte im Paket. `Mys.Api` verdrahtet nur. Der Einbau darf keinen Quelltext des Wirts voraussetzen.
- **V3** RWI ausschließlich über seine Webschnittstelle vom mys-Dienst ansprechen. `ItKuemmerer.Rwi.Core` nur für vereinbarte lokale Ableitungen. Kein Eingriff ins RWI, keine gemeinsame Datenbank. Private Daten haben dort nichts zu suchen.
- **V4** Berechtigungen prüft der Dienst bei jedem Zugriff. Eine Echtzeitverbindung ist kein Zugriffsrecht. Änderungen nur über die Webschnittstelle, SignalR nur als Hinweis nach erfolgreicher Speicherung. Für Ausfälle und Abmeldung gilt README § 3.8.
- **V5** Eine Oberfläche für Browser und Installation. Kein Speichern von Inhalten für den Betrieb ohne Netz. Der Hintergrunddienst darf weder fremde Seiten des Wirts kontrollieren noch fremde Speicher löschen (§ 3.9).
- **V6** Nur die Rolle Gerüst ändert Projektdateien und Paketversionen. Keine weiteren Dienste, Pakete oder Bauwerkzeuge auf Vorrat. Lokale Bibliotheken statt externer Laufzeitabrufe, damit Fremdbetrieb möglich bleibt.

## Verboten

Keine Geheimnisse lesen, ausgeben oder einchecken. Keine Änderungen außerhalb des Projektordners, an globalen Einstellungen, produktiven Diensten oder anderen Projekten. Kein Veröffentlichen, kein Überschreiben fremder Änderungen, keine selbständige Aufweichung der Abnahme. Kein Wechsel zu einer anderen Technik bei einem Fehler. Keine Arbeit an späteren Stufen ohne Auftrag.

## Abschluss je Paket

Erst Voraussetzungen und vorhandene Änderungen prüfen. Bei Code zuerst einen gezielten fehlschlagenden Test zeigen, dann minimal umsetzen und erneut prüfen. Nach Einrichtung der Projektmappe: `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit dem in WP-01 festgelegten Testläufer. Ausgelassene Tests getrennt melden. Geräteproben nur mit echtem Ergebnis als bestanden bezeichnen.
Prüffälle, die einen Weg der Oberfläche abdecken, senden genau die Nutzlast, die die Seite sendet (Feldnamen aus dem JavaScript), nicht eine eigene Schreibweise — sonst prüft der Prüffall einen anderen Weg als den ausgelieferten.
Wurde eine in `sw.js` gelistete Programmdatei geändert, `FASSUNG` in `src/Mys.Web/wwwroot/sw.js` erhöhen (E-MYS-127); ohne Erhöhung liefert der Browser die alten Dateien aus.

Antwort auf Deutsch, höchstens acht Zeilen: Paket, geänderte Pfade, ausgeführte Prüfung mit Ergebnis, fehlende Nachweise, höchstens eine blockierende Frage. Danach anhalten.
