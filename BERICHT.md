# Rückmeldung von Zoo Code

Kennung: MYS-04-01
Status: FERTIG

Geänderte Dateien:
- src/Mys.Core/Rwi/IRwiZugriff.cs (neu)
- src/Mys.Core/Rwi/Kennungsrechner.cs (neu)
- src/Mys.Web/Rwi/HttpRwiZugriff.cs (neu)
- src/Mys.Web/AssemblyInfo.cs (neu, InternalsVisibleTo Mys.Tests)
- src/Mys.Web/DependencyInjection.cs (Naht nur bei tauglicher MeetYourStreet:RwiAdresse)
- .env.example (MeetYourStreet__RwiAdresse=)
- tests/Mys.Tests/RwiZugriffTests.cs (neu, 13 Testfälle)

Prüfung und Ergebnis:
- dotnet build Mys.slnx: erfolgreich, 0 Warnungen, 0 Fehler.
- dotnet test --solution Mys.slnx mit eigener Prüfdatenbank mys_test (Port 5435): 68 gesamt, 68 erfolgreich, 0 fehlgeschlagen, 0 übersprungen.
- ZM1 offline belegt: Kennungsrechner.Versuche liefert dieselbe Kennung wie Kennung.Aus(Kanonisierer.Kanonisieren(url)); Klient übernimmt die gelieferte Kennung; 404/400/500/Wurf/unlesbare Antwort und unbrauchbare URL abgedeckt; Registrierung nur bei gesetzter, absoluter http/https-Adresse.

Noch nicht geprüft:
- Echter Prüflauf gegen ein laufendes Rwi.Api (nicht Teil dieses Pakets, nicht als bestanden behauptet).

Blockierende Frage: keine
