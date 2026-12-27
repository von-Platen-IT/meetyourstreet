# Rückmeldung von Zoo Code

Kennung: MYS-06-17
Status: FERTIG

Geänderte Dateien:
- `uistructure.md` (Fassung 0.13, Stand 27.12.2026; § 5.2 Punkt 7, § 5.4 Zeile 3a und Absatz „Bedienbar sind …“, § 5.5 „Zusage“, § 5.6, § 5.7 Zustände)
- `src/Mys.Web/wwwroot/beitrag.html` („Ich mache mit“ bedienbar, Zusageliste-Bereich, Zusage-Meldungen)
- `src/Mys.Web/wwwroot/beitrag.js` (`zeigeMitmachen`, `zusageUmschalten`, `zusagelisteLaden`)
- `src/Mys.Web/HilfeEndpunkte.cs` (`ZusageEintragAntwort.Anzeigename`, `Mappe`, `ZusageAblaeufeAus` mit `KontoRepository`)
- `src/Mys.Data/ZusageAblaeufe.cs` (`ZusageListenEintrag`, `AnzeigenameAsync` über `KontoRepository`, optionaler Konstruktorparameter)
- `tests/Mys.Tests/OberflaecheTests.cs` (Prüffall `BeitragsseiteZusagenUndZusagelisteNurFuerVerfasser`, Hilfsmethode `VeroeffentlichtenBeitragAnlegenAsync`, `bestaetigt`-Parameter)

Prüfung und Ergebnis:
- `dotnet build Mys.slnx`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` mit `MYS_TEST_CONNECTION` auf `mys_test` (Container `mys-mys-db-1`, Port 5435, Passwort per `ALTER USER` gesetzt): **316 gesamt, 316 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (3m 15s). Davon 1 neuer Prüffall in `OberflaecheTests.cs`; die bisherigen 315 bleiben grün.

Noch nicht geprüft:
- Keine Geräteprobe (kein Gerätetest gefordert).

Blockierende Frage:
- Keine.
