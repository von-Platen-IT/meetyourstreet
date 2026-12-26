# MeetYourStreet · Übergabe an DeepSeek in Zoo Code

Stand 0.8 · 21.12.2026 · WP-00a abgenommen. Grundlage: `README.md` §§ 5–10. Noch keine Anwendung. Dieser Plan teilt die Arbeit auf, er ersetzt nicht die Vorgaben.

## 0. Start mit kleinem Kontext

Öffne `~/webprojects/mys` als Ordner in VS Code. Für den ersten Durchgang den vorhandenen Planungsmodus wählen, keine weiteren Modelle beauftragen. Die Rollen unten sind Aufgaben, keine erforderlichen Erweiterungen. Diesen Text als erste Nachricht verwenden:

> Lies AGENTS.md und VORAB-PLAN.md bis einschließlich WP-00b. Bearbeite ausschließlich WP-00b im Projektordner. Lies nur die dort genannten Teile der README.md. Lege den ersten Teil der `datastructure.md` (Ortskatalog und geografische Zuordnung) an, prüfe die Voraussetzungen und liefere den geforderten Nachweis. Keine Implementierung, kein Gerüst, kein Git-Eingriff, keine Delegation.

Später pro neuem Gespräch: **„Lies AGENTS.md. Bearbeite nur [Paketkennung] aus VORAB-PLAN.md, prüfe die Voraussetzungen und liefere den geforderten Nachweis. Danach Stopp.“** Bei WP-06a bis WP-06e zusätzlich den jeweiligen Abschnitt in `plans/06-echtzeit-pwa.md` nennen. Gezielte Suche nach Überschriften und Kennungen, keine langen Protokolle oder Komplettausgaben.

| Reihenfolge | Rolle | Ziel und Nachweis |
|---|---|---|
| WP-00a | Planung | abgenommen: Widersprüche geprüft, Entscheidungen E25/E29/E30 vorgelegt |
| WP-00b bis d | Datenhaltung, Oberfläche, Schnittstellen | Je ein überprüfbares Vertragsdokument |
| WP-01 | Gerüst | Erster reproduzierbarer Bau mit Test |
| WP-02 bis WP-05c | Umsetzung | Jeweils eine Fachfunktion und Gegenprobe |
| WP-06 | Oberfläche | Mobil nutzbare Browserabläufe ohne Echtzeit |
| WP-06a bis e | Umsetzung und Prüfung | SignalR und PWA, T-01 bis T-11 |
| WP-07 bis WP-09 | Paketierung und Betrieb | Verbraucherprobe, Messung, Fremdbetrieb |

## WP-00a · Bestandsprüfung (abgenommen)

Abgenommen am 21.12.2026. Bericht: `plans/00-pruefung.md`. Ergebnis in `README.md` Fassung 0.8 nachgezogen:

| Risiko | Ergebnis |
|---|---|
| P4, ZM2: Abbruch nach erfolgreicher Indexierung | E29 entschieden: sichern, indexieren, veröffentlichen, SignalR; idempotent. § 3.5, ZM2, WP-05 nachgezogen. |
| M01 bei ausgefallenem RWI | Bekannte Ortsbeiträge über die mys-Datenbank lesbar; keine vollständige Umkreissuche; RWI-Ausfall getrennt von SignalR- und Netzausfall. M01, § 3.5, § 5.4 nachgezogen. |
| M23/M33 und E25 | Leitung nur mit Zustimmung übertragen, sonst Gruppe schließen; Löschfristen offen (E25); keine Mitgliedschaften im RWI. M23, M33, § 5.4, WP-05a/05c nachgezogen. |
| ZM5 und § 5.3 | E30 entschieden: keine personenbezogene Benutzerkennung im RWI; Verfasserzuordnung nur in mys. § 5.3, ZM5, ZM6, M09 nachgezogen. |
| M43–M48 | T-01–T-11 auf Vollständigkeit geprüft; T-01–T-03 ergänzt; E28 bleibt außerhalb von Stufe 1. `plans/06-echtzeit-pwa.md` auf 0.8 nachgezogen. |

## WP-00b · Datenhaltung

Nach Klärung der betroffenen Fragen: nur `datastructure.md` nach README §§ 5, 7.2 und 8. Erst Ortskatalog, dann Konto/Sitzung, dann Aushänge, zuletzt Gespräche und Initiativen – je Bereich ein Durchgang. Beschreibe Schlüssel, Gültigkeit, Löschfolgen, Suchwege, Eindeutigkeit wiederholter Aufträge und stabile Sortierung. Keine Tabellen für SignalR-Verbindungen oder Gerätebenachrichtigungen auf Vorrat. Kein SQL. Abnahme: für jeden Bereich je ein Beispiel und Gegenbeispiel, jede Spalte einzeln, offene Punkte markiert.

## WP-00c · Oberfläche

Nur `uistructure.md`, README §§ 3.8–3.9, 6 und M43–M48. Zuerst gemeinsame Zustände und A2/A3, danach je Auftrag eine weitere Ansicht. Pro Ansicht Zweck, Zugriff, leer/lädt/Fehler/gefüllt, Aktionen, Tastatur, mobile Darstellung und Sichtbarkeit festhalten. Netz- und Echtzeitstatus unabhängig behandeln. Abnahme: A1–A11 und M43–M48 zugeordnet, Quellen und Prüfsummen erst nach echter Prüfung eintragen. Keine Vorlagen oder Skripte.

## WP-00d · Schnittstellen

Nur `abbildung-rwi.md` und `docs/01-mys-schnittstelle.md`, getrennte Durchgänge. README §§ 3.2–3.9, 5, 7. Pro Vorgang festlegen: Aufrufer, Recht, Eingabe, Erfolg, Wiederholung, Fehler, Sichtbarkeit, Hinweisbereich. RWI-Vertrag nur anhand bereitgestellter Quellen bestätigen, sonst als ungeprüft markieren. Abnahme: kein privater RWI-Schreibvorgang, kein zweiter Schreibweg, keine erfundenen Endpunkte; jede Muss-Funktion einem Vorgang oder einer reinen Ansicht zugeordnet.

## WP-01 · Gerüst – erst nach Freigabe

Rolle Gerüst. README §§ 3.1–3.4, 3.6, 9–10. Nur `Mys.slnx`, Projektdateien unter `src/` und `tests/`, Baukonfiguration, `.gitignore`, `.env.example`, `compose.yaml`, ein kleiner echter Test. Erst SDK und Paketquellen prüfen, dann Verweise und MIT-Paketangabe, dann Bau und Test mit Microsoft.Testing.Platform. Keine Fachfunktionen, keine fremde Datenbank starten. Abnahme: Befehle aus AGENTS.md erfolgreich, mindestens ein Test ausgeführt, ZM8 geprüft. Bei fehlendem Paket anhalten.

## Weitere Durchgänge

Ab WP-02 ist README § 9 der Paketkatalog. Je Auftrag nur **eine** dort genannte Funktion und ihre Gegenprobe: erst Vertrag lesen, betroffene Pfade nennen, Test vor Umsetzung, Ergebnis prüfen. Bei WP-06 pro Ansicht arbeiten. Erst nach bestandener Browserprobe den [Detailplan](plans/06-echtzeit-pwa.md) einsetzen. WP-06e verwendet einen kleinen lokalen Verbraucher im Projekt; WP-07 ersetzt das nicht. Änderungen am echten Schwesterprojekt nur mit gesondertem Auftrag. Keine Produktivfreigabe aus einem bestandenen Einzeltest ableiten.
