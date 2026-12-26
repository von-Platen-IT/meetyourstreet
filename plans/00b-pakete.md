# WP-00b · Paketaufteilung für die nächsten Durchgänge

Stand 0.8 · 22.12.2026 · Grundlage: `README.md`, `datastructure.md`, `plans/00b-pruefung.md`. Nur Planungsdokumente, kein SQL, keine Migration, keine Programmierung, keine Änderung am RWI.

Die bisherige Aufgabe wird in zwölf kleine Pakete geteilt. Jedes Paket hat ein überprüfbares Ergebnis und wird einzeln abgenommen. Reihenfolge: Block A (Ortskatalog nachbessern), Block B (Konten nachbessern), Block C (Teil 3 öffentliche Beiträge).

## Block A · Nachbesserung Ortskatalog (Teil 1)

| Paket | Inhalt | Betroffene Dateien | Nachweis / Abnahme |
|---|---|---|---|
| WP-00b-01 | ORT-09 entscheiden: versionierte, länderspezifische Datendatei; Deutschland-Mapping `BW=01 BY=02 HB=03 HH=04 HE=05 NI=06 NW=07 RP=08 SL=09 SH=10 BB=11 MV=12 SN=13 ST=14 TH=15 BE=16`; keine fest programmierten Zuordnungen; unbekannte Codes bleiben offen. | `datastructure.md` § 7, § 10; `README.md` § 4.4/§ 5.2 falls nötig | ORT-09 auf `[ENT]`; Mapping vollständig; unbekannte Codes als offen beschrieben. |
| WP-00b-02 | Importreihenfolge korrigieren: erst sämtliche Gültigkeiten und Deaktivierungen abschließen, danach Nachbarschaften berechnen. Bei mehrdeutiger Quellenzuordnung keinen neuen Ort automatisch erzeugen. | `datastructure.md` § 5, § 6, § 9 | Ablauf und Regeln widerspruchsfrei; Gegenbeispiele für Mehrdeutigkeit und Reihenfolge. |
| WP-00b-03 | Teil 1 in `README.md` und `datastructure.md` abgleichen; Prüfbericht ergänzen. | `README.md`, `datastructure.md`, `plans/00b-pruefung.md` | Keine Widersprüche; Suche nach SQL-Syntax ohne Treffer. |

## Block B · Nachbesserung Konten (Teil 2)

| Paket | Inhalt | Betroffene Dateien | Nachweis / Abnahme |
|---|---|---|---|
| WP-00b-04 | Pflichtfelder und Löschregeln widerspruchsfrei; gelöschte Konten ohne unnötige personenbezogene Daten; Pseudonymisierung und Anonymisierung unterscheiden; UUID allein garantiert keine Anonymität. | `datastructure.md` § 14, § 21; `README.md` § 8.4 | Löschfolge und Feldpflichten widerspruchsfrei; Beispiel/Gegenbeispiel. |
| WP-00b-05 | Zwei Betriebsarten: eigenständige Benutzerverwaltung und Einbindung in bestehende Wirtsverwaltung. Extern verwaltete Konten ohne eigenes Passwort und ohne zweite Registrierung. Keine automatische Zusammenführung über gleiche E-Mail. | `datastructure.md` § 13, § 14, § 18, § 20; `README.md` § 3.3/§ 5.2 | Betriebsart-Regeln; `passwort_hash` für externe Konten leer erlaubt; explizite Verknüpfung statt E-Mail-Abgleich. |
| WP-00b-06 | Ortsbestätigung an die zu bestätigende `ort_id` binden; Wohnortwechsel macht alte Bestätigungen ungültig; Registrierung auch für Länder ohne PLZ ermöglichen. | `datastructure.md` § 14, § 15, § 20; `README.md` § 7.2 M02/M03 | `konto_bestaetigung.ort_id`; Statusregeln; M02 ohne PLZ-Zwang. |
| WP-00b-07 | Teil 2 in `README.md` und `datastructure.md` abgleichen; Prüfbericht ergänzen. | `README.md`, `datastructure.md`, `plans/00b-pruefung.md` | Keine Widersprüche; Suche nach SQL-Syntax ohne Treffer. |

## Block C · WP-00b Teil 3 (öffentliche Beiträge)

| Paket | Inhalt | Betroffene Dateien | Nachweis / Abnahme |
|---|---|---|---|
| WP-00b-08 | Grundmodell `beitrag`: stabile interne Kennung, Verfasser, Zustand, E29-Reihenfolge (sichern, indexieren, veröffentlichen, SignalR), E30-Datenschutz, wiederholbare Veröffentlichung ohne Duplikate, RWI-Ausfall und Wiederanlauf. | `datastructure.md` neuer Teil 3; `README.md` § 5.2 | Spalten einzeln; Beispiel/Gegenbeispiel; offene Punkte. |
| WP-00b-09 | Antworten und Themen: `beitrag.elternbeitrag_id`, `thema`, Zuordnung; chronologische Sortierung; effizientes Nachladen älterer Beiträge (Keyset). | `datastructure.md` Teil 3 | Spalten, Suchwege, Sortierung, Beispiel/Gegenbeispiel. |
| WP-00b-10 | Hilfegesuche und Termine: Zustände, Zeiträume, internationale Zeitzonen, Trennung Veröffentlichungszeit und Terminzeit, Absage, Sichtbarkeit. | `datastructure.md` Teil 3 | Spalten, Zustandsregeln, Beispiel/Gegenbeispiel. |
| WP-00b-11 | Bearbeitung, Löschung, Widerruf und spätere Initiative: Zustandsübergänge, RWI-Widerruf und Textlöschung, Bearbeitung ohne Identitätsverlust, Bezug zur späteren Initiative; keine privaten Nachrichten und Gruppen. | `datastructure.md` Teil 3 | Zustandsregeln, Löschfolgen, Beispiel/Gegenbeispiel. |
| WP-00b-12 | `README.md` § 5.2 und betroffene M-Zeilen angleichen; Prüfbericht aktualisieren; Abschlussprüfung. | `README.md`, `datastructure.md`, `plans/00b-pruefung.md` | Prüfbericht; Suche nach SQL-Syntax ohne Treffer; keine Programmierung, keine RWI-Änderung. |

## Arbeitsweise je Paket

1. Voraussetzungen und vorhandene Änderungen prüfen.
2. Nur die genannten Planungsdokumente bearbeiten.
3. Ergebnis gegen die Abnahme prüfen (Spalten einzeln, Beispiel/Gegenbeispiel, offene Punkte markiert).
4. Kurzer Bericht, danach Stopp. Kein automatischer Folgeauftrag.
