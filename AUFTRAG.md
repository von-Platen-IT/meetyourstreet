# Auftrag an Zoo Code

Kennung: MYS-08-14
Freigabe: BEREIT
Auto-Weiter: JA

## WP-08k · NFA-05/U9: die vier Kontrast-Funde beheben

Rolle: **Umsetzung (kleine Farbberichtigung in `app.css` per Bootstrap-Variablen) + Prüffall + Dokument.** **MYS-08-13 ist geprüft und bestanden** (WP-08j): Der objektive Kontrast-Anteil von NFA-05 wurde aus den **ausgelieferten** Oberflächendateien gemessen (Prüffall `tests/Mys.Tests/KontrastTests.cs`, Protokoll `docs/wp-08j-kontrast.md`). Eigene Prüfung durch Hermes: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` **391 gesamt/390 erfolgreich/1 fehlgeschlagen/0 übersprungen**; der eine Durchfall ist `KontrastTests.KontrastPaareHaltenAA` und nennt **vier Funde**, die nachgerechnet stimmen:

1. `hell focus-ring`: 1,41 < 3,0
2. `dunkel btn-outline-primary`: 3,43 < 4,5
3. `dunkel btn-outline-secondary`: 3,29 < 4,5
4. `dunkel focus-ring`: 1,29 < 3,0

Die Farbänderung war in `MYS-08-13` ausdrücklich **verboten** („Fällt ein Farbpaar durch, ist das ein Fund im Bericht … der Umbau wäre ein eigener Auftrag"). Genau dieser Umbau wird jetzt beauftragt (Entscheidung E-MYS-122, `[ENT]`). NFA-05/U9 verlangt „Kontrast nach WCAG AA / Fokus deutlich sichtbar" — gemessen ist nicht gehalten.

### Ziel

1. **`src/Mys.Web/wwwroot/app.css` — Fokusring berichtigen.** Die Regel `outline: 3px solid var(--bs-focus-ring-color)` (Zeilen 27–38) bleibt inhaltlich stehen; die Farbe kommt aus einer **vorhandenen Bootstrap-Variablen**, nicht aus einem Literal:
   - `:root { --bs-focus-ring-color: var(--bs-emphasis-color); }`
   - `[data-bs-theme=dark] { --bs-focus-ring-color: var(--bs-emphasis-color); }`
   - Wirkung (eigene Nachrechnung, im Prüffall nachzuweisen): hell `#000` auf `#fff` = **21:1**, dunkel `#fff` auf `#212529` = **15,4:1**, beide ≥ 3:1 (U9: Fokus deutlich sichtbar). Zwei Deklarationen sind nötig, weil `app.css` eine `var()`-Angabe sonst nur einmal (auf `:root`) auflöst; die dunkle Zeile hat gleiche Spezifität und steht **später** als `:root` (Reihenfolge im Blatt ist bindend).
   - Der Kommentar in `app.css` Zeile 1–2 („keine eigenen Farbwerte") bleibt **wahr** und wird nicht aufgeweicht.
2. **`src/Mys.Web/wwwroot/app.css` — dunkle Outline-Schaltflächen anheben.** In der dunklen Darstellung haben `.btn-outline-*` den hellen Textwert (`#0d6efd`/`#6c757d`/`#dc3545`) und fallen auf `#212529` unter 4,5:1. Nur **Text- und Rahmenfarbe** berichtigen, aus vorhandenen Bootstrap-Variablen:
   - `[data-bs-theme=dark] .btn-outline-primary { --bs-btn-color: var(--bs-link-color); --bs-btn-border-color: var(--bs-link-color); }`
   - `[data-bs-theme=dark] .btn-outline-secondary { --bs-btn-color: var(--bs-secondary-color); --bs-btn-border-color: var(--bs-secondary-color); }`
   - `[data-bs-theme=dark] .btn-outline-danger { --bs-btn-color: var(--bs-danger-text-emphasis); --bs-btn-border-color: var(--bs-danger-text-emphasis); }`
   - Wirkung (dunkle Darstellung, eigene Nachrechnung): `--bs-link-color` `#6ea8fe` = **6,39:1**, `--bs-secondary-color` `rgba(222,226,230,0.75)` = **7,31:1**, `--bs-danger-text-emphasis` `#ea868f` = **6,10:1**, alle ≥ 4,5:1. Der Spezifitätsunterschied (`0,2,0` gegen die Bibliotheksregel `0,1,0`) genügt; Hover-/Aktiv-Werte der Bibliothek bleiben unberührt und halten (heller Text auf farbigem Grund).
   - Die **helle** Darstellung bleibt unverändert (4,50/4,69/4,53 halten AA).
3. **`tests/Mys.Tests/KontrastTests.cs` — die wirksamen Werte messen.** Der Prüffall liest bisher nur `bootstrap.min.css`. Er muss künftig den **wirksamen** Wert bestimmen: zuerst den Themenblock aus `bootstrap.min.css`, danach die Überschreibungen aus `app.css` darüberlegen (Schlüssel für Schlüssel; `app.css` wird in jeder Vorlage **nach** `bootstrap.min.css` geladen, also gewinnt es). Für die Schaltflächen ebenso die `app.css`-Blöcke `[data-bs-theme=dark] .btn-outline-*` einbeziehen.
   - Die Paarliste bleibt wie bisher und wird um **`.btn-outline-danger`** (hell und dunkel) ergänzt — diese Klasse kommt im Bestand 16× vor und war nicht gemessen.
   - Beispiel und Gegenbeispiel bleiben als eigener Prüffall (`KontrastRechnungBeispielUndGegenbeispiel`).
   - Der Wächter `Assert.DoesNotContain("#", appCss)` bleibt stehen und muss **weiter tragen** (kein Hex-Literal in `app.css`).
   - **Alle Paare halten nach der Berichtigung AA; die Prüfliste endet grün (0 fehlgeschlagen).** Sollte ein Paar weiter durchfallen, ist das ein **Fund im Bericht** (Paar und Verhältnis nennen) — **nicht** stillschweigend die Schwelle senken und **nicht** das Paar aus der Liste nehmen.
4. **Protokoll `docs/wp-08k-kontrast-behebung.md` (neu):** Aufbau, je Paar Vorher/Nachher (hell und dunkel) mit Verhältnis und Schwelle, die verwendeten Bootstrap-Variablen, Ergebnis (gehalten), die Zahlen aus dem Testlauf, Grenzen (kein Browser/Rendering, Textsuche und Rechnung in den ausgelieferten Dateien). In `docs/wp-08j-kontrast.md` § 3 nur einen knappen **Verweis** auf die Behebung ergänzen (die Messung selbst bleibt dort stehen wie sie ist).
5. **`docs/08-abnahmeprotokoll.md` — nur § 1 und § 4, nur die Zeile NFA-05:** beide Zeilen auf **gehalten** setzen („Kontrast AA gemessen **und gehalten**", Fundstellen `docs/wp-08j-kontrast.md`, `docs/wp-08k-kontrast-behebung.md`, `tests/Mys.Tests/KontrastTests.cs`) und in § 1 die **Zeilenverweise auf `app.css`** nachziehen, falls sich die Zeilennummern durch die neuen Blöcke verschieben; der Kennzeichnungs-Zusatz „objektive Teile belegt (außer Kontrast-Messung)" entfällt für NFA-05. **Der Personenteil bleibt `offen`.**
6. **`README.md` § 7.1 — nur die Zeile NFA-05:** den Beleg-Stand auf „gemessen und gehalten" setzen, `[ENT] E-MYS-121`/`E-MYS-122` nennen und den Zusatz „vier Paare verfehlen AA" durch den erreichten Stand ersetzen (Muster: Zeile NFA-03 führt ihren Beleg mit `[ENT]`).
7. **Aufräumen:** keine neue Tabelle (der Prüffall braucht nur die ausgelieferten Dateien); die Aufräum-Blöcke (`DROP … CASCADE`) in `tests/Mys.Tests/*.cs` **unverändert** lassen. **Keine** Probecontainer, **kein** Browser, **kein** RWI-Lauf.
8. **`docs/entscheidungen.md`:** nichts ändern — Hermes führt die Datei. E-MYS-122 ist von Hermes bereits eingetragen.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen" ändern. **Keine** Änderung an `src/Mys.Web/wwwroot/lib/bootstrap/bootstrap.min.css` (abgelegte Bibliothek, UI-02 — die Prüfsumme muss unverändert bleiben), **keine** sonstige Änderung in `src/`, **keine** in `db/`. Kein Eingriff ins RWI-Original `~/webprojects/rwi`, kein fremdes Projekt, kein Git-Befehl.
- In `app.css` **keine** eigenen Farbwerte: nur `var(...)` auf Bootstrap-Variablen. Kein Hex-Literal, kein `rgb()`, keine Farbnamen — sonst schlägt der Wächter im Prüffall an (und die Regel aus uistructure.md Zeile 14 wäre verletzt).
- **Keine neue Tabelle.** Nachzählen mit `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` und melden (unverändert gegenüber dem letzten Stand: 46).
- Keine Zugangsdaten, keine echten Betreiberangaben; **keine** Farbwerte erfinden — die Verhältnisse werden gerechnet, nicht abgeschrieben.
- Nur Bezeichner nennen, die es wirklich gibt. Vor dem Schreiben gegen `src/Mys.Web/wwwroot/app.css`, `src/Mys.Web/wwwroot/index.html` (Ladereihenfolge `bootstrap.min.css` → `app.css`), `tests/Mys.Tests/KontrastTests.cs`, `docs/08-abnahmeprotokoll.md` § 1/§ 4 und `README.md` § 7.1 prüfen.
- **Selbstnachweis:** `dotnet build Mys.slnx` **und** `dotnet test --solution Mys.slnx` selbst ausführen (eigene Prüfdatenbank, Container `mys-mys-db-1`, Port 5435; Passwort vorher per `ALTER USER mys PASSWORD …` setzen und denselben Wert in `MYS_TEST_CONNECTION` verwenden). Zahlen nennen: Erwartung **391 gesamt/391 erfolgreich/0 fehlgeschlagen/0 übersprungen** (der bisher einzige Durchfall wird grün; neue Fälle für `.btn-outline-danger` kommen hinzu, dann entsprechend mehr gesamt).
- **Grenze dieses Pakets:** die echten Browser-, Geräte- und Personenproben (NFA-05-Personenteil, M20, M25/M26, M43/M44/M46/M47/M48 im echten Browser/Gerät) und der Einbau in `buergerlobby.org` (M28) bleiben **äußere Grenzen** (Bernd). Stufe 2/3 (M22, M24, M29–M31, M39–M42) ist **nicht** Teil dieses Auftrags. Ein Umbau über die vier Farbwerte hinaus (Layout, Klassennamen, Skripte) ist **nicht** Teil dieses Auftrags.

### Erlaubte Änderungen

`src/Mys.Web/wwwroot/app.css`, `tests/Mys.Tests/KontrastTests.cs`, `docs/wp-08k-kontrast-behebung.md` (neu), `docs/wp-08j-kontrast.md` (§ 3 Verweis), `docs/08-abnahmeprotokoll.md` (§ 1 und § 4 Zeile NFA-05), `README.md` (§ 7.1 nur NFA-05-Zeile), `BERICHT.md`.

### Abnahme

- `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` **grün ohne Durchfall** mit eigener Prüfdatenbank (Zahlen nennen; gegenüber 391/390/1 verbessert). Die vier Funde sind behoben und im Prüffall mit Verhältnis belegt; `.btn-outline-danger` ist als Paar aufgenommen (hell und dunkel), Beispiel/Gegenbeispiel der Rechenfunktion bleibt.
- In `app.css` steht **kein** eigener Farbwert (nur `var()` auf Bootstrap-Variablen); `bootstrap.min.css` ist **byte-gleich** geblieben (Prüfsumme gegen UI-02 unverändert).
- `docs/wp-08k-kontrast-behebung.md` nennt je Paar Vorher/Nachher mit Verhältnis, Schwelle und Ergebnis; `docs/08-abnahmeprotokoll.md` § 1 und § 4 Zeile NFA-05 stimmen überein und stehen auf **gehalten**, Personenteil weiter `offen`; `README.md` § 7.1 nur die NFA-05-Zeile mit `[ENT] E-MYS-122`.
- RWI-Original `~/webprojects/rwi` und `~/webprojects/buergerlobby` unberührt (leerer `git status --short`); keine Probecontainer zurückgelassen; keine neue Tabelle.
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
