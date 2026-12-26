# WP-00a · Prüfbericht Bestand

Stand 0.8 · Grundlage: `README.md` §§ 3.5, 3.8, 3.9, 5.3–5.5, 12 und M01, M23, M33, M43–M48. Bestandsprüfung und Nachführung nach Abnahme, keine Architektur.

## Einordnung

- **Entschieden `[ENT]`:** Zwei Ablagen (E1), RWI nur Indexkarte (§ 3.5), REST speichert / SignalR meldet (§ 3.8), Browser zuerst (§ 3.9), keine Domain im Modell (E21), Umzugslauf statt RWI-Änderung (E22), Echtzeit in Stufe 1 (E26), keine Systemmeldungen vorerst (E28).
- **Vorgeschlagen `[VOR]`:** P4-Reihenfolge Karte zuerst (§ 3.5, durch E29 überholt), ZM1–ZM9 (§ 5.5), Vertragsentwurf `realtime` (§ 3.8), PWA-Verhalten (§ 3.9).
- **Offen `[OFF]`:** E25 (Leitung/Löschfristen; Leitung inzwischen entschieden), E28 (nur als „nicht vorziehen“), E29 (Abbruch nach Indexierung; inzwischen entschieden), O3 (RWI-Schreibschutz).

## Risiken

| Nr. | Fundstelle | Schaden | Kleinste Korrektur | Nachweis | Blockiert |
|---|---|---|---|---|---|
| R1 | § 3.5 P4, ZM2, E29 | Karte ohne Text: ZM2 trägt nur „Inhalt ohne Karte“ nach, nicht „Karte ohne Inhalt“. Verwaiste Karte bleibt auffindbar, Text verloren, Ausgang unklar. | E29 entscheiden: Auftrag mit Text vor erstem Netzaufruf dauerhaft in mys sichern, Karte anlegen, erst nach Textablage sichtbar schalten, idempotent fortsetzen. Alternative: verwaiste Karte widerrufen und Fehlschlag melden. ZM2 um Gegenrichtung ergänzen. | Abbruchtest zwischen Karten-PUT und Textablage; Wiederanlauf stellt Zustand her oder widerruft Karte; keine sichtbare Karte ohne Text. | WP-00b, WP-05 |
| R2 | M01, § 3.5, § 5.4, § 3.8 | M01 verspricht „Pinnwand bleibt lesbar“, doch die Pinnwand kommt aus dem RWI-Feed. Bei RWI-Ausfall fehlt die Entdeckung; „lesbar“ gilt nur für bereits bekannte Ortsbeiträge. RWI-Ausfall ≠ SignalR- ≠ Netzausfall. | M01 präzisieren: bekannte Ortsbeiträge aus mys bleiben lesbar, keine vollständige Umkreissuche vortäuschen, drei Ausfallarten getrennt behandeln. | Test mit gestopptem RWI: bekannte Beiträge lesbar, Hinweis sichtbar, keine trügerische Umkreissuche. | WP-00c, WP-05 |
| R3 | M23, M33, E25, § 5.4 | Freigabe, Entzug, Leitung und Löschfristen ungeklärt; Gefahr, fremde Mitgliedschaften ins RWI zu spiegeln oder Gruppeninhalte unbegrenzt zu halten. | E25 entscheiden (Leitung nur mit Zustimmung übergeben, sonst Raum schließen; gelöschten Aushang nicht wiederherstellen; Löschfristen für Gruppeninhalte und Meldungen). Klarstellen: Mitgliedschaften nie ins RWI. | Vertragstest mit Austritt, Leitungsrückzug, Löschfrist; Prüfung, dass kein RWI-Schreibweg für Gruppen existiert. | WP-00b, WP-05a/05c, WP-06 |
| R4 | ZM5, § 5.3, ZM6 | RWI widerruft statt zu löschen; leere Fundstelle bleibt lesbar. `meta_owner` ist dauerhafte Kontokennung in der Karte. ZM5-Prüffall deckt nur mys-Löschung, nicht die RWI-Karte. Widerspruch zu Löschzusage/Datensparsamkeit. | Entscheiden, ob `meta_owner` pseudonym/widerrufbar ist oder entfällt; Löschfolge in ZM5 auf RWI-Karte ausdehnen (widerrufen + Personenbezug entfernen). Keine persönlichen Daten im Index voraussetzen. | Prüffall: nach Löschen Karte widerrufen und ohne Personenbezug; Kartenabfrage liefert keine Kontokennung. | WP-00b, WP-05 |
| R5 | M43–M48, § 3.8, § 3.9 | Pfad (M48), Zielgruppe (M43/M45), Wiederanschluss (M44), Zwischenspeicher (M47), Abschaltung (M48) könnten ohne Gegenversuch bleiben; E28 könnte vorgezogen werden. | Je M43–M48 einen Gegenversuch zuordnen (T-01–T-11 in `plans/06-echtzeit-pwa.md`, hier nicht gelesen); E28 ausdrücklich nicht vorziehen. | Zuordnungstabelle M43–M48 → T-01–T-11 mit Gegenversuch; Prüfung, dass E28 nicht in Stufe 1 enthalten ist. | WP-00c, WP-06a–e |

## Wichtigste Entscheidung mit Empfehlung

**E29 (Abbruch nach erfolgreicher Indexierung)** blockiert WP-00b. Empfehlung: unveröffentlichten Auftrag samt Text vor dem ersten Netzaufruf dauerhaft in mys sichern, Indexkarte anlegen, erst nach Textablage sichtbar schalten und idempotent fortsetzen; ZM2 um die Gegenrichtung „Karte ohne Inhalt“ ergänzen. Alternative: verwaiste Karte widerrufen und den Nutzer ausdrücklich über den Fehlschlag informieren.

## Entscheidbare Frage

Soll E29 gemäß Empfehlung (Sichern vor Netzaufruf, Karte vor Sichtbarkeit, idempotente Fortsetzung) entschieden werden, bevor WP-00b beginnt?

## Überarbeitung nach Abnahme (Fassung 0.8)

WP-00a wurde abgenommen. Die Planungsdokumente wurden ohne Programmierung und ohne Änderung am RWI nachgezogen:

- **R1:** E29 entschieden; § 3.5 samt Ablaufdiagramm, ZM2, M06, M43, WP-05 und § 12 angepasst.
- **R2:** M01, § 3.5, § 5.4 und § 3.8 präzisiert: bekannte Ortsbeiträge über die mys-Datenbank lesbar, keine vollständige Umkreissuche, RWI-Ausfall getrennt von SignalR- und Netzausfall.
- **R3:** M33 und E25: Leitung nur mit Zustimmung, sonst Gruppe schließen; Löschfristen bleiben offen; § 5.4 und WP-05a/05c: keine Mitgliedschaften im RWI.
- **R4:** E30 entschieden; § 3.5, § 5.3, § 5.4, ZM5, ZM6 und M09: keine personenbezogene Benutzerkennung im RWI, Verfasserzuordnung nur in mys.
- **R5:** `plans/06-echtzeit-pwa.md` auf 0.8 nachgezogen; T-01–T-11 auf Vollständigkeit geprüft, T-01–T-03 ergänzt, E28 bleibt außerhalb von Stufe 1.

Geänderte Pfade: `README.md`, `plans/06-echtzeit-pwa.md`, `VORAB-PLAN.md`, `AGENTS.md`, `plans/00-pruefung.md`. Keine Änderung am RWI, keine Programmierung.
