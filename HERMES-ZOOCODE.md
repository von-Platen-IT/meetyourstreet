# Hermes und Zoo Code · Zusammenarbeit über Dateien

**Bernd hat Hermes die Federführung während der Entwicklung übergeben. Hermes entscheidet, plant, prüft und führt die Kette. Zoo Code bearbeitet genau einen Auftrag. Bernd prüft das Ergebnis am Ende.** Beide lesen und schreiben im selben Projektordner. Es gibt keine direkte Verbindung zwischen den Modellen, keinen Hintergrunddienst und keine automatische Fortsetzung. Ein Modellwechsel erfordert keinen neuen Auftrag.

## Nach einem Modellwechsel

Einmal im neuen Hermes-Gespräch für MeetYourStreet eingeben:

> Arbeite auf meinem Ubuntu-Rechner in `/home/bernd/webprojects/mys` mit `device="user"`. Lies `HERMES-ZOOCODE.md` und den Übergabeabschnitt in `AGENTS.md`. Übernimm die Rolle von Hermes. Prüfen.

Das Modell benötigt Dateizugriff auf diesen Rechner. Fehlt er, **anhalten** – keine zweite Projektkopie auf dem Hermes-Rechner anlegen. Der laufende Stand steht in den Dateien, nicht im alten Gespräch. Bei mys gilt in der Planungsphase: nur Dokumente, keine Programmierung, keine Migration, keine Änderung am RWI. `README.md` bestimmt den Umfang, `datastructure.md` das Datenmodell und `uistructure.md` die Oberfläche. Den nächsten Abschnitt aus `VORAB-PLAN.md` ableiten, nicht blind den dortigen Einstiegsauftrag wiederholen.

## Zwei Wörter im Alltag

| Bernd schreibt | Was dann passiert |
|---|---|
| **Weiter** in Zoo Code | Zoo Code liest die Dateien neu, bearbeitet das freigegebene Paket, schreibt den Bericht und hält an. |
| **Prüfen** in Hermes | Hermes vergleicht Auftrag, Bericht und tatsächliches Ergebnis. Es legt entweder eine Entscheidung vor oder bereitet das nächste Paket vor. |

Ein neuer Zoo-Code-Dialog kennt die Abmachung eventuell noch nicht. Einmal schreiben: „Lies `AGENTS.md`, Abschnitt Übergabe per Datei, und befolge ihn. Weiter.“ Nur verwenden, wenn ein Auftrag startbereit ist.

## Automatik (Stufe 1–3)

| Teil | Ort | Wirkung |
|---|---|---|
| Wächter | Hermes-Cronjob `mys Prüfung`, alle 10 Min. | prüft nur bei geändertem Status (`FERTIG`, `BLOCKIERT`); gleicher Stand → kein Modellaufruf |
| Prüfung | derselbe Job | legt neuen Auftrag an oder nur eine Entscheidungsfrage vor |
| Weiter | VM-Skript `scripts/zoo_auto_weiter.py`, Crontab jede Minute | sendet „Weiter“ an Zoo Code, **nur** wenn `AUFTRAG.md` `Freigabe: BEREIT` **und** `Auto-Weiter: JA` trägt, `BERICHT.md` dieselbe Kennung mit `Status: AUSSTEHEND` hat und die Kennung noch nicht gestartet wurde |
| Sicherung | `scripts/git-autocommit.sh`, alle 5 Min. | commitet jede Änderung |

- **Federführung:** Hermes trifft offene fachliche Entscheidungen selbst (praktisch, einfach, im Sinn des Pflichtenhefts) und protokolliert jede in `docs/entscheidungen.md` (Datum, Frage, Wahl, Begründung, verworfene Alternative); in den Unterlagen gilt die Wahl als `[ENT]`. Deshalb trägt jeder neue Auftrag `Auto-Weiter: JA`.
- **Halt nur bei äußeren Grenzen:** Geld/Kosten, Zugangsdaten, Veröffentlichung/Produktivbetrieb, Änderungen außerhalb des Projekts (RWI, fremde Repos), drohender Datenverlust, unklare Rechts-/Sicherheitslage. Dann keine neue Kennung, nur knappe Frage an Bernd.
- Notbremse: Datei `~/mys-ipc/HALT` anlegen (stoppt „Weiter“), Hermes-Job pausieren (stoppt die Prüfung). Tagesgrenze 12 automatische Starts, Protokoll `~/mys-ipc/auto.log`.
- Die Schnittstelle nutzt die eingebaute Zoo-Code-IPC (Unix-Socket `~/mys-ipc/zoo.sock`), aktiv nur, wenn VS Code mit `ROO_CODE_IPC_SOCKET_PATH` gestartet wurde (Desktop-Verknüpfung `~/.local/share/applications/code_code.desktop` und `~/.config/environment.d/`). Ohne laufendes VS Code mit dieser Umgebung tut die Automatik nichts.
- **Fensterbindung:** „Weiter“ landet über den Socket in dem Fenster, dessen Zoo-Code-Panel den Socket bedient. Dort muss der Projektordner `/home/bernd/webprojects/mys` geöffnet sein; in einem leeren Fenster ohne Ordner startet die Aufgabe im nicht vorhandenen `~/Desktop` und der Auftrag bleibt liegen. VS Code deshalb über die vorbereitete Verknüpfung starten (`~/.config/environment.d/90-mys-zoocode-ipc.conf` und `code_code.desktop` setzen `ROO_CODE_IPC_SOCKET_PATH`). Nach einem Neustart von VS Code erscheint der Socket mit dem Fenster neu; die Kennung wird in `state.json` nur bei erfolgreicher Antwort (`taskStartResponse`) vermerkt, sonst versucht das Skript es jede Minute erneut.
- Ein Modellwechsel, Neustart von VS Code oder ein geschlossenes Fenster brechen die Kette nicht; sie läuft erst weiter, wenn obige Bedingungen wieder erfüllt sind.

## Welcher Stand gilt?

`AGENTS.md` ist der verbindliche Projektvertrag. Hermes schreibt `AUFTRAG.md` und legt die leere Vorlage `BERICHT.md` an. Zoo Code aktualisiert den Bericht. Beide Dateien müssen genau dieselbe aktuelle Kennung haben. Die Kennung wird nie wiederverwendet.

| Bericht | Nächster Schritt |
|---|---|
| `AUSSTEHEND` | Nur bei `Freigabe: BEREIT` und passender Kennung darf Bernds „Weiter“ starten. Zoo Code setzt zuerst `IN_ARBEIT`. |
| `IN_ARBEIT` | Nichts überschreiben. Nach einem Abbruch erst klären, ob Zoo Code noch läuft. Nur auf ausdrückliche Bitte anhand der vorhandenen Änderungen fortsetzen. |
| `BLOCKIERT` | Hermes erklärt die offene Frage mit kurzer Empfehlung. Bericht erhalten. Bernd entscheidet. |
| `FERTIG` | Bearbeitung beendet, **noch keine Abnahme**. Hermes prüft auch das Feld „Blockierende Frage“. Nicht erneut starten. |
| Datei fehlt, Kennungen verschieden oder Status unklar | Anhalten. Projektordner und letzten gesicherten Nachweis prüfen. Keine Datei auf Verdacht zurücksetzen. |

## Prüfen ohne unnötige Kosten

1. Zuerst nur beide Dateiköpfe lesen. Bei fertigem Bericht den aktuellen Auftrag und Bericht vollständig lesen, danach nur betroffene Abschnitte der Originaldateien. Keine alten Gespräche voraussetzen.
2. Je Ziel die tatsächliche Änderung und einen Gegenfall prüfen. Fundstellen nennen. Beispiel: Ist eine öffentliche Antwort möglich, ohne dass jemand damit einem privaten Gespräch zustimmt? Eine Beschreibung ist kein bestandener Programmtest.
3. Bei einer offenen Entscheidung anhalten. Sonst Nachweis im vorgesehenen Prüfprotokoll sichern, kleine Korrekturen bündeln und nur im vereinbarten Umfang weiterplanen. Kein Wechsel von Planung zu Programmierung ohne Freigabe.
4. Erst den abgeschlossenen Auftrag durch einen neuen mit frischer Kennung ersetzen, dann den neuen leeren Bericht schreiben. Beide Köpfe erneut vergleichen. Bei Unterbrechung nicht beide Dateien blind neu schreiben.
5. Kurz antworten: Ergebnis, offene Frage oder nächster Schritt. Keine Überwachung, keine automatischen Modellaufrufe, keine Zugangsdaten in den Dateien.

## Auf andere Projekte übertragen

Im jeweiligen Projektordner die Rollen, Startbedingungen und Stoppregeln in `AGENTS.md` vereinbaren. Vorhandene Projektregeln erhalten. Die folgenden Vorlagen sind Beispiele, keine aktiven Aufträge. Projektpfad, Kennung, erlaubte Dateien und Nachweise anpassen. Keine mys-Fachregeln übernehmen.

**AUFTRAG.md**

```text
Kennung: BEISPIEL-01
Freigabe: BEREIT

Ziel:
Zu lesen: nur folgende Dateien und Abschnitte
Erlaubte Änderungen:
Ausgeschlossen:
Abnahme: erwartetes Ergebnis und Gegenprobe
Bericht in BERICHT.md, danach Stopp.
```

**BERICHT.md**

```text
Kennung: BEISPIEL-01
Status: AUSSTEHEND

Geänderte Dateien:
Prüfung und Ergebnis:
Noch nicht geprüft:
Blockierende Frage:
```
