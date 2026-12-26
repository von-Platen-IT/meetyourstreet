# Auftrag an Zoo Code

Kennung: MYS-03-05
Freigabe: BEREIT
Auto-Weiter: JA

## WP-03 · Konto, Teil 5: Anzeigename ändern — fehlender Endpunkt (Code) und Oberflächenbindung

Rolle: Datenhaltung, Schnittstellen und Oberfläche. Teil 4 (`MYS-03-04`) hat A6 „Mein Konto" in `uistructure.md` definiert und dabei offen gemeldet (UI-07), dass Teil 3 keinen Endpunkt zum Ändern des Anzeigenamens gebaut hat. `datastructure.md` § 14 führt `anzeigename` ausdrücklich als „änderbar" (M15). Diese Lücke wird jetzt geschlossen: ein kleiner Endpunkt samt Datenzugriff und Test, danach die Bindung in `uistructure.md` festziehen.

**Erlaubte Änderungen (nur diese Dateien):**
- `src/Mys.Data/KontoRepository.cs` — neue Methode `AktualisiereAnzeigenameAsync(Guid kontoId, string anzeigename, CancellationToken)` (UPDATE auf `konto.anzeigename`; keine Schemaänderung, keine neue Spalte).
- `src/Mys.Web/KontoEndpunkte.cs` — neue Route `POST /api/mys/v1/konto/anzeigename` mit `SitzungFilter`, Anfrage-Record `AnzeigenameAnfrage(string? Anzeigename)`; nach Trim leerer Name → `400`; Erfolg → `204`; ohne gültige Sitzung über `SitzungFilter` abgewiesen.
- `tests/Mys.Tests/KontoEndpunkteTests.cs` — je ein Test für Erfolg (`204`, Wert tatsächlich geändert) und Gegenfall (leerer Name `400`; ohne gültige Sitzung abgewiesen).
- `uistructure.md` — § 7.5 Anzeigename auf den neuen Endpunkt (Erfolg `204`, Fehler `400`) binden; UI-07 in § 10 von `[OFF]` auf `[ENT]` setzen; § 11 Abnahme um die Zeile ergänzen, dass A6 ohne offene Endpunktlücke dasteht; Fassung und Stand fortschreiben.
- `docs/entscheidungen.md` — **nicht** ändern; E-MYS-08 ist dort bereits eingetragen.

**Ausgeschlossen:** keine Schemaänderung (`datastructure.md` und `db/mys-schema.sql` bleiben unangetastet — die Spalte existiert, nur der Wert wird geändert); kein Anzeigename im RWI; keine weitere Ansicht; keine Vorlagen, Skripte oder Prüfsummen in `uistructure.md`; keine Zugangsdaten; kein `README.md`, kein `abbildung-rwi.md`; keine Änderung am RWI.

**Fachliche Vorgabe (entschieden, E-MYS-08):** Der Name wird serverseitig getrimmt; leer oder nur Leerzeichen → `400`. Ein Höchstmaß wird nicht erfunden (die Spalte ist `Text` ohne Längengrenze in `datastructure.md` § 14). Der Endpunkt nutzt `SitzungFilter` wie `/wohnort` und ändert ausschließlich das eigene Konto (`konto_id` aus dem Sitzungskontext).

**Schritte:**
1. Voraussetzungen prüfen: `datastructure.md` § 14 (`anzeigename` änderbar), `KontoRepository.AktualisiereOrtAsync` als Muster, `KontoEndpunkte`-Gruppe als Muster.
2. Zuerst einen gezielt fehlschlagenden Test zeigen (Name ändern → noch nicht möglich), dann Methode und Route minimal umsetzen, erneut prüfen.
3. `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank ausführen und die Zahlen melden.
4. `uistructure.md` wie oben fortschreiben.

**Abnahme:** Alle bisherigen Konto-Endpunkt-Tests weiter grün; neue Tests grün (Erfolg `204` mit tatsächlich geändertem Wert; leerer Name `400`; ohne Sitzung abgewiesen); `anzeigename` in der Datenbank per Stichprobe tatsächlich geändert; `uistructure.md` § 7.5 nennt den Endpunkt, UI-07 steht auf `[ENT]`; keine anderen Dateien geändert.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
