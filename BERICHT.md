# Rückmeldung von Zoo Code

Kennung: MYS-06-27
Status: FERTIG

Geänderte Dateien:
- src/Mys.Data/BeitragRepository.cs (SucheAsync: veröffentlichte Beiträge des Ortes, ILIKE-Teilzeichenkette, von/bis auf veroeffentlicht_am, neueste zuerst, Limit, Moderations-/Sperrfilter)
- src/Mys.Web/BeitragEndpunkte.cs (GET /api/mys/v1/suche ohne Sitzungspflicht, SucheAntwort mit treffer in PinnwandZeile-Form, 400 bei ungültiger Eingabe)
- src/Mys.Web/wwwroot/index.html (Suchbereich „Stichwortsuche“ mit id="stichwort", „Suchen“, „Filter zurücksetzen“, Ergebnisliste in Pinnwand-Darstellung, erklärter Leerzustand)
- src/Mys.Web/wwwroot/app.js (Startseitenlogik A2: stichwortSuchen sendet /suche?q=…&ort_id=…&von=…&bis=… über encodeURIComponent; Zustände leer/400/Netzfehler; sucheZuruecksetzen)
- src/Mys.Web/wwwroot/schreiben.html (Vorlage „Wer hat Lust auf …?“ mit drei Knöpfen und Hinweis zur Abholadresse)
- src/Mys.Web/wwwroot/schreiben.js (vorlageSetzen belegt nur das Textfeld vor, kein fetch)
- uistructure.md (Fassung 0.22, Stand 27.12.2026: § 3 A2/A4, § 4 Stichwortsuche, § 11, § 12 Vorlage M38)
- docs/01-mys-schnittstelle.md (Fassung 0.14, Stand 27.12.2026: Zeile Stichwortsuche auf den gebauten Weg)
- tests/Mys.Tests/SucheEndpunktTests.cs (neu: StichwortsucheFindetNurVeroeffentlichteBeitraegeDesOrtes, StichwortsucheGrenztAufDenZeitraumEin)
- tests/Mys.Tests/OberflaecheTests.cs (StichwortsucheOberflaeche_A2, VorlageOberflaeche_A4)

Prüfung und Ergebnis:
- dotnet build Mys.slnx: 0 Warnungen, 0 Fehler
- dotnet test --solution Mys.slnx (eigene Prüfdatenbank, Container mys-mys-db-1, Port 5435): 349 gesamt, 349 erfolgreich, 0 fehlgeschlagen, 0 übersprungen (vorher 345, +4 neue)

Noch nicht geprüft:
- Keine Geräteprobe im Browser (nur ausgelieferte Dateien und Endpunkt über Tests geprüft)
- Abweichung vom Auftrag: eine Datei `index.js` existiert nicht; die Startseitenlogik A2 liegt laut E-MYS-59 in `app.js` (dort auch die bestehende Ort-/Thema-Speicherung im localStorage). Die Suchlogik wurde daher in `app.js` ergänzt; der Oberflächentest prüft `/` und `/app.js` (ohne innerHTML/window.confirm/absolute Adresse; localStorage ist in app.js Bestand für Ort/Thema, E-MYS-57).

Blockierende Frage:
- Keine.
