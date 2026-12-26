# WP-06a bis WP-06e · Echtzeit und Installation

Stand 0.8 · 21.12.2026 · Auftrag und Abnahme, kein Ausführungsbericht. Vorbedingung: WP-06 im Browser über REST bestanden. Lies `AGENTS.md`, `README.md` §§ 3.8–3.9 und nur die passenden Zeilen M43–M48. Ein Durchgang pro Paket, bei Bedarf je Prüffall teilen. Pfade sind Zielpfade. Alle zugehörigen automatisierten Prüfungen unter `tests/Mys.Tests/`.

| Paket | Rolle | Muss-Nachweis |
|---|---|---|
| WP-06a | Dienst | M43, M45 · T-01/02/05 dienstseitig |
| WP-06b | Oberfläche | M43–M45 · T-01 bis T-05 zusammen |
| WP-06c | Oberfläche | M46 · T-06/07 |
| WP-06d | Oberfläche | M47 · T-08/09 |
| WP-06e | Prüfung | M48 · T-10/11 und Wiederholung im Paket |

## WP-06a · Zustellung

`src/Mys.Web/Realtime/` und bestehende Registrierung in `src/Mys.Web/`. Nicht in `Mys.Api` verstecken. Zuerst Anmeldung, Sitzungsende und Mandantentrennung prüfen. Dann eine erfolgreiche Nachrichtenänderung nach Abschluss des Schreibvorgangs mit dem Empfänger verbinden; anschließend weitere Bereiche aus § 3.8 einzeln ergänzen. Bei Zustellfehler nicht erneut speichern. Keine vom Browser aufrufbaren Schreibmethoden, keine freie Empfängerauswahl. Verbindungsende allein genügt nicht für Rechteentzug. Keine Infrastruktur für mehrere Prozesse.

## WP-06b · Anschluss und Abgleich

`src/Mys.Web/wwwroot/lib/` und `src/Mys.Web/wwwroot/js/`. Offizielle, zur Serverfassung passende vorgefertigte SignalR-Browserdatei prüfen, Lizenz und Prüfsumme gemäß U7 festhalten, dann lokal einbinden. Keine neue Baukette. Ereignisbehandlung vor Verbindungsstart registrieren. Startfehler separat behandeln: automatische Wiederverbindung allein startet eine fehlgeschlagene Erstverbindung nicht neu. Genau ein laufender Versuch, begrenzte Wartefolge, danach manuell erneut versuchen. Beim Abmelden Wiederholungen abbrechen. Abgleich nach erfolgreichem Start, Wiederkehr und Fokuswechsel. Für dieselbe Ansicht laufende Ladevorgänge bündeln und bei neuem Hinweis einmal nachziehen. Keine Speicherung privater Inhalte im Browser über die Sitzung hinaus.

## WP-06c · Installation

`src/Mys.Web/` und `src/Mys.Web/wwwroot/` für Manifest, Symbole, Seitenkopf und Installationshilfe. Zuerst Adressen aus dem tatsächlichen Einbaupfad ableiten, dann Manifest und Symbole liefern, zuletzt freiwillige Installationshilfe. Keine erzwungene Aufforderung, kein eigener Anwendungsladen. Android: Browsermenü zur Installation; iPhone: Safari → Teilen → Zum Home-Bildschirm. Fehlt ein Angebot, muss der normale Link funktionieren. Keine Annahme einer zwischen Browser und Installation geteilten Sitzung. Keine zweite Oberfläche.

## WP-06d · Netzausfall und Versionswechsel

`src/Mys.Web/wwwroot/` für Registrierung, `sw.js`, `offline.html`; Auslieferung am Anwendungspfad durch `Mys.Web`. Nicht allein unter dem Paketpfad `/_content/` registrieren. Erst erlaubte eigene Programmdateien namentlich festlegen, dann Ersatzseite ohne externe Abhängigkeit, dann Versionswechsel und Abschaltung. Nur sichere Leseabrufe aus der Freigabeliste speichern. Weder pauschale Dateiendungen noch alle erfolgreichen Antworten speichern. Fremde Dienste und Speicher unangetastet lassen. Keine Hintergrundsynchronisation, keine Gerätebenachrichtigungen.

## WP-06e · Einbauprobe

`tests/Mys.Verbraucher/` und `plans/06-nachweis.md`. Lokales Paket erzeugen, in einem getrennten Testwirt ohne Projektverweis installieren. Projektdatei nur durch Rolle Gerüst. Zuerst ausgeschaltet, dann mit Freigabe unter einem abweichenden Pfad prüfen. Keine Änderung an Bürgerlobby. Nachweis je Fall zuerst im Browser, relevante Fälle danach installiert. Fehler im Paket selbst beheben lassen, nicht durch manuelles Kopieren in den Wirt.

## Prüfkatalog

Nur künstliche Testdaten. Zwei getrennte angemeldete Sitzungen A und B, unbeteiligtes Konto C, zusätzlich ein Gast. Eine gemeinsame Initiative, eine private Unterhaltung A/B und ein nur für C sichtbarer Testinhalt. Keine echten Nachrichten, Sitzungsdaten oder Geheimnisse in Berichte aufnehmen.

| Fall | Versuch | Erwartung |
|---|---|---|
| T-01 | A schreibt B; dann Speicherung gezielt fehlschlagen lassen. | B sieht die erste Nachricht einmal ohne Neuladen, C und Gast bekommen keinen privaten Hinweis. Beim Fehlschlag weder Hinweis noch Erfolgsmeldung. Keine Lesebestätigung. |
| T-02 | A erstellt Ortsbeitrag, ändert Termin, stimmt ab. B liest weiter unten. Zusätzlich: Abbruch nach Indexierung vor Veröffentlichung und Wiederholung desselben Auftrags. | Richtiger Bereich pro Vorgang, keine Inhaltsdaten im Signal. Neue Beiträge verschieben B nicht. Abstimmung nur für Mitglieder aktualisiert. Nach Abbruch keine sichtbare Karte ohne Text; Wiederholung erzeugt keine Dublette und kein Signal vor Veröffentlichung (E29). |
| T-03 | Nur Echtzeit vor Erststart abschalten, REST belassen. Nach Wiederkehr nochmals bei laufender Verbindung trennen. | Manuelles Lesen und Schreiben möglich. Verständlicher Status, begrenzte Versuche, anschließend wieder genau eine Verbindung je Fenster. Kein dauerhaftes Abfragen aller Kanäle. |
| T-04 | B unterbrechen; A sendet, ändert und löscht. B zurückholen, Hinweis doppelt zustellen und denselben Schreibauftrag wiederholen. | Nach Abgleich entspricht die Ansicht dem autorisierten REST-Stand, keine Dublette, kein gelöschter Text. |
| T-05 | Austritt, Sperre, Sitzungsablauf und Kontowechsel getrennt prüfen. Alte Antwort künstlich verzögern. | Kein weiterer unberechtigter Hinweis, kein Zugriff über Direktverweis, keine Altanzeige beim neuen Konto oder über Zurücknavigation. |
| T-06 | Öffentlichen Link als Gast bei 320 und 390 CSS-Pixeln öffnen; angemeldet mit Bildschirmtastatur schreiben. | Ohne Einbauaufforderung lesbar, kein seitliches Rollen, Eingabe und Senden erreichbar. |
| T-07 | Manifest und Symbole über HTTPS abrufen, auf echtem Android und iPhone installieren, schließen und erneut starten. | Richtiger Name, Symbol und Startpfad im eigenen Fenster. Nicht verfügbare Geräte als offen führen; Größenemulation ersetzt kein Gerät. |
| T-08 | Nach erfolgreichem Laden Netz wirklich trennen, neu öffnen. Danach getrennt HTTP 500 erzeugen. Speicher vor und nach Abmeldung prüfen. | Ersatzseite nur bei Netzausfall, Serverfehler bleibt erkennbar. Kein automatischer Versand, keine privaten Daten im dauerhaften Anwendungsspeicher. |
| T-09 | Neue Fassung mit ungesendetem Text anbieten, erst ablehnen, später übernehmen. | Kein erzwungener Neustart. Danach aktuelle Dateien; nur überholte eigene Speicher entfernt. |
| T-10 | Testwirt mit eigener Startseite und eigenem Hintergrunddienst, mys unter `/verein/mys/`, anderer API-Basispfad. | Richtige Adressen einschließlich SignalR-Aushandlung. mys kontrolliert nur seinen Bereich; fremde Seiten, Speicher und Registrierung unverändert. |
| T-11 | PWA deaktiviert, dann aktiviert und kontrolliert zurückgenommen; zusätzlich Pfadkonflikt simulieren. | Keine fremde Registrierung ersetzt. Eigene Registrierung nach Rücknahme entfernt, Browserbetrieb bleibt nutzbar, kein externer Laufzeitabruf. |

**Vollständigkeit (WP-00a, Fassung 0.8):** T-01–T-11 decken M43–M48 und §§ 3.8–3.9 ab. T-01 prüft zusätzlich die fehlende Lesebestätigung, T-02 den Abbruch nach Indexierung samt idempotenter Wiederholung (E29), T-03 das Verbot dauerhaften Abfragens aller Kanäle. E28 (Systemmeldungen) bleibt ausdrücklich außerhalb von Stufe 1.

**Protokoll:** je Fall Datum, geprüfte Fassung, Gerät, Browser und Version, Pfad, Soll/Ist, Ergebnis (bestanden, fehlgeschlagen, nicht geprüft) und Beleg. Bei T-01 Zeit bis zur Anzeige über mehrere Durchgänge messen und Spanne nennen. Bei T-03 Anzahl Verbindungen und Versuche nennen. NFA-03 auch mit lokaler SignalR-Datei messen. Bei T-08 nicht nur das Seitenfenster vom Netz trennen, auch der Hintergrunddienst muss ohne Netz sein. Abnahme erst nach vollständigem Nachweis; kein offener Fall zählt als bestanden.

## Nachschlagen bei Bedarf

- [Microsoft: SignalR im Browser und Wiederverbindung](https://learn.microsoft.com/aspnet/core/signalr/javascript-client?view=aspnetcore-10.0)
- [Microsoft: Benutzer und Gruppen](https://learn.microsoft.com/aspnet/core/signalr/groups?view=aspnetcore-10.0)
- [MDN: Installation](https://developer.mozilla.org/en-US/docs/Web/Progressive_web_apps/Guides/Making_PWAs_installable)
- [MDN: Registrierung und Geltungsbereich](https://developer.mozilla.org/en-US/docs/Web/API/ServiceWorkerContainer/register)
