# WP-08k · NFA-05 Kontrast AA (Behebung der vier Funde)

**Paket:** MYS-08-14 · **Rolle:** Umsetzung (Farbberichtigung in `app.css` per Bootstrap-Variablen) + Prüffall + Dokument · **Entscheidung:** E-MYS-122 (`[ENT]`)

## 1. Aufbau

Die vier Funde aus WP-08j (`docs/wp-08j-kontrast.md`) werden in `src/Mys.Web/wwwroot/app.css` behoben. Die Farben kommen ausschließlich aus vorhandenen Bootstrap-Variablen (`var(...)`); `app.css` enthält weiterhin kein Hex-Literal, kein `rgb()` und keinen Farbnamen. `bootstrap.min.css` bleibt unverändert (abgelegte Bibliothek, UI-02).

Der Prüffall `tests/Mys.Tests/KontrastTests.cs` bestimmt künftig den **wirksamen** Wert: zuerst den Themenblock aus `bootstrap.min.css`, danach die Überschreibungen aus `app.css` (Schlüssel für Schlüssel; `app.css` wird in jeder Vorlage nach `bootstrap.min.css` geladen und gewinnt). Für die Outline-Schaltflächen werden die `app.css`-Blöcke `[data-bs-theme=dark] .btn-outline-*` einbezogen. Die Paarliste ist um `.btn-outline-danger` (hell und dunkel) ergänzt. Beispiel und Gegenbeispiel der Rechenfunktion bleiben als eigener Prüffall (`KontrastRechnungBeispielUndGegenbeispiel`).

## 2. Verwendete Bootstrap-Variablen

| Zweck | Selektor in `app.css` | Variable | Wert (Bootstrap) |
|---|---|---|---|
| Fokusring hell | `:root` | `--bs-focus-ring-color: var(--bs-emphasis-color)` | `--bs-emphasis-color` `#000` |
| Fokusring dunkel | `[data-bs-theme=dark]` | `--bs-focus-ring-color: var(--bs-emphasis-color)` | `--bs-emphasis-color` `#fff` |
| Outline primary dunkel | `[data-bs-theme=dark] .btn-outline-primary` | `--bs-btn-color`, `--bs-btn-border-color: var(--bs-link-color)` | `--bs-link-color` `#6ea8fe` |
| Outline secondary dunkel | `[data-bs-theme=dark] .btn-outline-secondary` | `--bs-btn-color`, `--bs-btn-border-color: var(--bs-secondary-color)` | `--bs-secondary-color` `rgba(222,226,230,0.75)` |
| Outline danger dunkel | `[data-bs-theme=dark] .btn-outline-danger` | `--bs-btn-color`, `--bs-btn-border-color: var(--bs-danger-text-emphasis)` | `--bs-danger-text-emphasis` `#ea868f` |

Die helle Darstellung bleibt unverändert. Die dunkle Fokusring-Zeile steht später als `:root` und hat gleiche Spezifität; die Reihenfolge im Blatt ist bindend.

## 3. Messung je Paar (Vorher/Nachher)

Schwellen nach WCAG AA: **≥ 4,5:1** für normalen Text, **≥ 3:1** für Fokus.

### Helle Darstellung (`:root,[data-bs-theme=light]`)

| Paar | Vordergrund | Hintergrund | Vorher | Nachher | Schwelle | Ergebnis |
|---|---|---|---|---|---|---|
| focus-ring | `--bs-focus-ring-color` `#000` | `--bs-body-bg` `#fff` | 1,41 | **21,00** | 3,0 | gehalten |
| btn-outline-primary | `--bs-btn-color` `#0d6efd` | `--bs-body-bg` `#fff` | 4,50 | 4,50 | 4,5 | gehalten |
| btn-outline-secondary | `--bs-btn-color` `#6c757d` | `--bs-body-bg` `#fff` | 4,69 | 4,69 | 4,5 | gehalten |
| btn-outline-danger | `--bs-btn-color` `#dc3545` | `--bs-body-bg` `#fff` | 4,53 | 4,53 | 4,5 | gehalten |

### Dunkle Darstellung (`[data-bs-theme=dark]`)

| Paar | Vordergrund | Hintergrund | Vorher | Nachher | Schwelle | Ergebnis |
|---|---|---|---|---|---|---|
| focus-ring | `--bs-focus-ring-color` `#fff` | `--bs-body-bg` `#212529` | 1,29 | **15,43** | 3,0 | gehalten |
| btn-outline-primary | `--bs-btn-color` `#6ea8fe` | `--bs-body-bg` `#212529` | 3,43 | **6,39** | 4,5 | gehalten |
| btn-outline-secondary | `--bs-btn-color` `rgba(222,226,230,0.75)` | `--bs-body-bg` `#212529` | 3,29 | **7,31** | 4,5 | gehalten |
| btn-outline-danger | `--bs-btn-color` `#ea868f` | `--bs-body-bg` `#212529` | 4,53 | **6,10** | 4,5 | gehalten |

Die übrigen Paare (body, link, secondary, btn-primary, btn-secondary, form-control, nav-link, list-group-item) sind unverändert und halten AA (Werte siehe `docs/wp-08j-kontrast.md` § 2).

## 4. Ergebnis

Alle Paare halten nach der Berichtigung AA; die Prüfliste endet grün (0 fehlgeschlagen). Die vier Funde aus WP-08j sind behoben. `.btn-outline-danger` ist als Paar aufgenommen (hell und dunkel). Der Wächter `Assert.DoesNotContain("#", appCss)` trägt weiter.

## 5. Testlauf

- `dotnet build Mys.slnx`: 0 Warnungen, 0 Fehler.
- `dotnet test --solution Mys.slnx` (eigene Prüfdatenbank, Container `mys-mys-db-1`, Port 5435): **391 gesamt / 391 erfolgreich / 0 fehlgeschlagen / 0 übersprungen** (Dauer 6m 02s). Der bisher einzige Durchfall `KontrastTests.KontrastPaareHaltenAA` ist grün. Die neuen Paare `.btn-outline-danger` (hell und dunkel) laufen innerhalb dieses Testfalls; die Gesamtzahl bleibt daher 391.

## 6. Grenzen

Kein Browser, kein Rendering: Die Messung ist eine Textsuche und Rechnung in den ausgelieferten Dateien (wie bei WP-08j). Sie bildet keine Überlagerungen, Transparenzen über Bildern oder gerenderte Zustände ab. Die Personenprobe (NFA-05-Personenteil) bleibt offen.
