# Auftrag an Zoo Code

Kennung: MYS-08-13
Freigabe: BEREIT
Auto-Weiter: JA

## WP-08j · NFA-05 Kontrast AA (objektiver Teil) messen und belegen

Rolle: **Nachweis (objektiv, ohne Browser) + Dokument**. **MYS-08-12 ist geprüft und bestanden** (WP-08i): Der Zusammenspiel-Prüffall aus README § 7.2 (Fall Orsbeck) ist auf Endpunkt-Ebene grün (`tests/Mys.Tests/ZusammenspielTests.cs`), Gast und unbeteiligtes Konto sehen Aushang, freigegebenen Termin und Ergebnis, aber nicht Zusagen, Stimmen/Summen oder Gruppenraum; die Hilfe ohne Gruppe trägt eine M23-Anfrage ohne Freitext; eine Zusage belegt keine Teilnahme; die RWI-Karte trägt keine personenbezogene Kennung. Eigene Prüfung: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler, `dotnet test --solution Mys.slnx` **389 gesamt/389 erfolgreich/0 fehlgeschlagen/0 übersprungen**; § 4 richtiggestellt, § 1 unverändert; `git status --short` in `~/webprojects/rwi` und `~/webprojects/buergerlobby` leer.

Damit ist **Stufe 1 bis auf Personen-/Geräteproben abgeschlossen**. Offen bleibt in `docs/08-abnahmeprotokoll.md` § 1/§ 4 zu **NFA-05** derzeit „Kontrast AA im Testbestand nicht separat gemessen (nur Bootstrap-Standardfarben, kein eigener Prüflauf)". Das ist ein **objektiver, prüfbarer Muss-Anteil** (NFA-05 und U9 verlangen „Kontrast nach WCAG AA"), der **keinen** Browser, kein Gerät und keine Person braucht — er wird in diesem Paket gemessen und belegt (Entscheidung E-MYS-121, `[ENT]`).

### Ziel

1. **Neuer Prüffall `tests/Mys.Tests/KontrastTests.cs`** (neu) — den objektiven Kontrast-Anteil von NFA-05/U9 aus den **ausgelieferten** Oberflächendateien messen. Aufbau wie im vorhandenen Bestand: `WebApplicationFactory<Program>` und die Prüfklasse aus `tests/Mys.Tests/OberflaecheTests.cs` (Muster `TestAnwendung`, `EigenePfade`, `BibliotheksPfade`), die Dateien über den Testclient abrufen (`app.Client.GetStringAsync(pfad)`), nicht aus dem Quellpfad:
   - `GET /app.css` (eigene Stile) und `GET /lib/bootstrap/bootstrap.min.css` (Bootstrap 5.3.3, örtlich).
   - Aus dem Text die Farbwerte der dunklen und der hellen Darstellung ziehen: Bootstrap legt die Variablen in `:root` (hell) und `[data-bs-theme=dark]` ab; die ausgelieferte Datei führt die Farbwerte als Hex-Literale. Über die Variablen die konkreten Vordergrund/Hintergrund-Paare bestimmen und **WCAG-2.x-Kontrastverhältnis** berechnen: `--bs-body-color` auf `--bs-body-bg`; Textfarbe auf `--bs-btn-bg` für `.btn-primary`, `.btn-secondary`, `.btn-outline-*`; `--bs-link-color` auf `--bs-body-bg`; sekundärer Text (`--bs-secondary-color`) auf `--bs-body-bg`; `.form-control`-Text auf `--bs-body-bg`; `.nav-link` und `.list-group-item`; die Fokusfarbe `--bs-focus-ring-color` gegen die Umgebung (Bedienbarkeit U9). Je Paar **hell und dunkel**.
   - Schwellen nach WCAG AA: **≥ 4,5:1** für normalen Text, **≥ 3:1** für großen Text (≥ 24 px bzw. ≥ 19 px fett) und für Bedienelement-Grenzen/Fokus. Prüffälle mit `Assert.True(verhaeltnis >= schwelle, $"{paar}: {verhaeltnis:F2}")`, sodass ein Durchfall das Paar und den Wert nennt.
   - **Beispiel und Gegenbeispiel:** mindestens ein Paar, das die Schwelle hält (Beispiel), und die Rechenfunktion selbst gegen einen Gegenfall (z. B. schwarz auf weiß ≈ 21:1, gleiche Farbe auf sich ≈ 1:1) geprüft — die Rechnung darf nicht stillschweigend falsch sein.
2. **Protokoll `docs/wp-08j-kontrast.md`** (neu): Aufbau (Dateien, Quelle der Farbwerte, Herkunft aus der abgelegten Fassung), je Paar die gemessenen Verhältnisse für **hell und dunkel**, die angewandte Schwelle, Ergebnis (gehalten/verfehlt); die Zahlen aus dem Testlauf; Grenzen (kein Browser, kein Rendering — Textsuche/Rechnung in den ausgelieferten Dateien, wie schon bei NFA-04 belegt).
3. **`docs/08-abnahmeprotokoll.md` — nur zwei Zeilen:**
   - § 1 Zeile **NFA-05**: „Kontrast AA im Testbestand nicht separat gemessen" durch den tatsächlichen Stand ersetzen (Kontrast AA gemessen, WP-08j, Fundstelle `docs/wp-08j-kontrast.md` und Prüffall); Kennzeichnung „objektive Teile belegt (außer Kontrast-Messung)" entsprechend anpassen; der **Personenteil bleibt offen**.
   - § 4 Zeile **NFA-05**: die Angabe „Kontrast AA nicht separat gemessen" richtigstellen (belegt, WP-08j). Keine weitere Änderung in § 1 oder § 4.
4. **`README.md` § 7.1, Zeile NFA-05:** im Feld „Ziel / Beleg" den Beleg-Stand ergänzen und die Messung als `[ENT] E-MYS-121` kennzeichnen (Muster: Zeile NFA-03 führt „komprimiert gemessen ([ENT] E-MYS-109)"). Nur diese eine Zeile.
5. **Aufräumen:** keine neuen Tabellen — der Prüffall braucht **nur** die ausgelieferten Dateien, keine Datenbanktabelle; falls die Prüfklasse doch `TestAnwendung`/DB nutzt, keine Tabelle anlegen und die Aufräum-Blöcke (`DROP … CASCADE`) in `tests/Mys.Tests/*.cs` unverändert lassen. **Keine** Probecontainer, **kein** Browser, **kein** RWI-Lauf.
6. **`docs/entscheidungen.md`:** nichts ändern — Hermes führt die Datei. E-MYS-121 ist von Hermes bereits eingetragen.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen" ändern. **Keine** Änderung in `src/`, `db/` — insbesondere **nicht** in `src/Mys.Web/wwwroot/app.css` oder der Bootstrap-Datei. Fällt ein Farbpaar durch, ist das ein **Fund im Bericht**, keine stille Korrektur: keine Farbänderung in diesem Paket (die berichtigte Zeile nennt dann den verfehlten Wert; der Umbau wäre ein eigener Auftrag). Kein Eingriff ins RWI-Original `~/webprojects/rwi`, kein fremdes Projekt, kein Git-Befehl.
- **Keine neue Tabelle.** Nachzählen mit `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` und gegen die Gesamtzahl der Testdateien halten.
- **Keine Zugangsdaten, keine echten Betreiberangaben** in den Dateien; keine echten Farbwerte erfinden — die Verhältnisse werden gerechnet, nicht abgeschrieben.
- Nur Bezeichner nennen, die es wirklich gibt. Vor dem Schreiben gegen `tests/Mys.Tests/OberflaecheTests.cs` (Muster `TestAnwendung`, `EigenePfade`, `BibliotheksPfade`, `GetStringAsync`), `docs/08-abnahmeprotokoll.md` § 1 und § 4, `README.md` § 7.1 prüfen.
- **Selbstnachweis:** `dotnet build Mys.slnx` **und** `dotnet test --solution Mys.slnx` selbst ausführen (eigene Prüfdatenbank, Container `mys-mys-db-1`, Port 5435; Passwort vorher per `ALTER USER mys PASSWORD …` setzen und denselben Wert in `MYS_TEST_CONNECTION` verwenden). Zahlen nennen; gegenüber dem letzten Stand (389 gesamt/389 erfolgreich) kommen die neuen Fälle hinzu.
- **Grenze dieses Pakets:** die echten Browser-, Geräte- und Personenproben (NFA-05-Personenteil, M20, M25/M26-Ernstfall, M43/M44/M46/M47/M48 im echten Browser/Gerät) und der Einbau in `buergerlobby.org` selbst (M28) bleiben **äußere Grenzen** (Bernd). Stufe 2/3 (M22, M24, M29–M31, M39–M42) ist **nicht** Teil dieses Auftrags. Ein Umbau der Anwendung oder der Farben ist **nicht** Teil dieses Auftrags.

### Erlaubte Änderungen

`tests/Mys.Tests/KontrastTests.cs` (neu), `docs/wp-08j-kontrast.md` (neu), `docs/08-abnahmeprotokoll.md` (§ 1 NFA-05-Zeile, § 4 NFA-05-Zeile), `README.md` § 7.1 (nur NFA-05-Zeile), `BERICHT.md`.

### Abnahme

- Kontrast-Prüffälle grün, je Paar **Beispiel und Gegenbeispiel**: die Rechenfunktion gegen einen bekannten Fall geprüft; für jedes Farbpaar (hell und dunkel) das Verhältnis genannt und gegen die AA-Schwelle gehalten. Alle gemessenen Paare halten AA (oder der verfehlte Wert steht ausdrücklich mit Paar und Verhältnis im Bericht).
- `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` grün mit eigener Prüfdatenbank (Zahlen nennen; Gesamtzahl steigt gegenüber 389).
- `docs/08-abnahmeprotokoll.md` NFA-05: nur die zwei Zeilen geändert, kein Widerspruch mehr zwischen § 1 und § 4; Personenteil weiter `offen`. `README.md` § 7.1 nur die NFA-05-Zeile mit `[ENT] E-MYS-121`.
- RWI-Original `~/webprojects/rwi` und `~/webprojects/buergerlobby` unberührt (leerer `git status --short`); keine Probecontainer zurückgelassen.
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
