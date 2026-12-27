# Rückmeldung von Zoo Code

Kennung: MYS-06-16
Status: FERTIG

Geänderte Dateien:
- `uistructure.md` (Fassung 0.12, Stand 27.12.2026; Geltungsbereich A1–A4, A6, A8, A9, A11; § 3 Zeile A9 „(Detail in § 15)“; § 11 Liste A4, A8, A9, A11; neuer § 15 mit § 15.1–15.8, `[ENT]` E-MYS-67)
- `src/Mys.Web/wwwroot/moderation.html` (neu)
- `src/Mys.Web/wwwroot/moderation.js` (neu)
- `src/Mys.Web/wwwroot/beitrag.html` („Melden“ bedienbar: Pflichtfeld „Grund“, Knopf „Meldung senden“; „Blockieren“ bleibt `disabled` mit „folgt“)
- `src/Mys.Web/wwwroot/beitrag.js` (`meldungSenden()` → `POST /api/mys/v1/meldungen` mit `{ zielArt: "beitrag", zielId, grund }`; `201` Danke-Satz, `403` Hinweis, `401` → `/anmelden.html`)
- `tests/Mys.Tests/OberflaecheTests.cs` (`moderation.html`/`moderation.js` in `EigenePfade`; Prüffall `ModerationsseiteWirdAusgeliefertUndMeldeeingangNurFuerModerator`)

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` (eigene Prüfdatenbank, Container `mys-mys-db-1`, Port 5435): 315 gesamt, 315 erfolgreich, 0 fehlgeschlagen, 0 übersprungen.

Noch nicht geprüft:
- Keine Geräteprobe (kein Gerätetest gefordert).

Blockierende Frage:
- Keine.
