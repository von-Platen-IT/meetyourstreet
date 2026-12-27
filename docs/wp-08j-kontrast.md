# WP-08j · NFA-05 Kontrast AA (objektiver Teil)

**Paket:** MYS-08-13 · **Rolle:** Nachweis (objektiv, ohne Browser) + Dokument · **Entscheidung:** E-MYS-121 (`[ENT]`)

## 1. Aufbau

Gemessen wird der objektive Kontrast-Anteil von NFA-05/U9 aus den **ausgelieferten** Oberflächendateien, nicht aus dem Quellpfad:

- `GET /lib/bootstrap/bootstrap.min.css` (Bootstrap 5.3.3, örtlich abgelegt)
- `GET /app.css` (eigene Stile; setzt keine eigenen Farbwerte, nur Bootstrap-Variablen)

Der Prüffall `tests/Mys.Tests/KontrastTests.cs` ruft beide Dateien über den Testclient (`WebApplicationFactory<Program>`, `GetStringAsync`) ab. Aus dem Text werden die Farbvariablen der hellen Darstellung (`:root,[data-bs-theme=light]`) und der dunklen Darstellung (`[data-bs-theme=dark]`) sowie die Button-, Navigations- und Listengruppen-Blöcke gelesen. Die konkreten Vordergrund/Hintergrund-Paare werden über die Variablen aufgelöst; `rgba(...)`-Werte werden mit Alpha über den Hintergrund gemischt. Das Kontrastverhältnis wird nach WCAG 2.x (relative Luminanz) berechnet.

Die Rechenfunktion ist gegen Beispiel und Gegenbeispiel geprüft (`KontrastRechnungBeispielUndGegenbeispiel`): schwarz auf weiß ≈ 21:1, gleiche Farbe auf sich ≈ 1:1.

## 2. Messung je Paar

Schwellen nach WCAG AA: **≥ 4,5:1** für normalen Text, **≥ 3:1** für Bedienelement-Grenzen/Fokus.

### Helle Darstellung (`:root,[data-bs-theme=light]`)

| Paar | Vordergrund | Hintergrund | Verhältnis | Schwelle | Ergebnis |
|---|---|---|---|---|---|
| body | `--bs-body-color` `#212529` | `--bs-body-bg` `#fff` | 15,43 | 4,5 | gehalten |
| link | `--bs-link-color` `#0d6efd` | `--bs-body-bg` `#fff` | 4,50 | 4,5 | gehalten |
| secondary | `--bs-secondary-color` `rgba(33,37,41,0.75)` | `--bs-body-bg` `#fff` | 6,76 | 4,5 | gehalten |
| btn-primary | `--bs-btn-color` `#fff` | `--bs-btn-bg` `#0d6efd` | 4,50 | 4,5 | gehalten |
| btn-secondary | `--bs-btn-color` `#fff` | `--bs-btn-bg` `#6c757d` | 4,69 | 4,5 | gehalten |
| btn-outline-primary | `--bs-btn-color` `#0d6efd` | `--bs-body-bg` `#fff` | 4,50 | 4,5 | gehalten |
| btn-outline-secondary | `--bs-btn-color` `#6c757d` | `--bs-body-bg` `#fff` | 4,69 | 4,5 | gehalten |
| form-control | `--bs-body-color` `#212529` | `--bs-body-bg` `#fff` | 15,43 | 4,5 | gehalten |
| nav-link | `--bs-nav-link-color` `#0d6efd` | `--bs-body-bg` `#fff` | 4,50 | 4,5 | gehalten |
| list-group-item | `--bs-list-group-color` `#212529` | `--bs-list-group-bg` `#fff` | 15,43 | 4,5 | gehalten |
| focus-ring | `--bs-focus-ring-color` `rgba(13,110,253,0.25)` | `--bs-body-bg` `#fff` | **1,41** | 3,0 | **verfehlt** |

### Dunkle Darstellung (`[data-bs-theme=dark]`)

| Paar | Vordergrund | Hintergrund | Verhältnis | Schwelle | Ergebnis |
|---|---|---|---|---|---|
| body | `--bs-body-color` `#dee2e6` | `--bs-body-bg` `#212529` | 11,85 | 4,5 | gehalten |
| link | `--bs-link-color` `#6ea8fe` | `--bs-body-bg` `#212529` | 6,39 | 4,5 | gehalten |
| secondary | `--bs-secondary-color` `rgba(222,226,230,0.75)` | `--bs-body-bg` `#212529` | 7,31 | 4,5 | gehalten |
| btn-primary | `--bs-btn-color` `#fff` | `--bs-btn-bg` `#0d6efd` | 4,50 | 4,5 | gehalten |
| btn-secondary | `--bs-btn-color` `#fff` | `--bs-btn-bg` `#6c757d` | 4,69 | 4,5 | gehalten |
| btn-outline-primary | `--bs-btn-color` `#0d6efd` | `--bs-body-bg` `#212529` | **3,43** | 4,5 | **verfehlt** |
| btn-outline-secondary | `--bs-btn-color` `#6c757d` | `--bs-body-bg` `#212529` | **3,29** | 4,5 | **verfehlt** |
| form-control | `--bs-body-color` `#dee2e6` | `--bs-body-bg` `#212529` | 11,85 | 4,5 | gehalten |
| nav-link | `--bs-nav-link-color` `#6ea8fe` | `--bs-body-bg` `#212529` | 6,39 | 4,5 | gehalten |
| list-group-item | `--bs-list-group-color` `#dee2e6` | `--bs-list-group-bg` `#212529` | 11,85 | 4,5 | gehalten |
| focus-ring | `--bs-focus-ring-color` `rgba(13,110,253,0.25)` | `--bs-body-bg` `#212529` | **1,29** | 3,0 | **verfehlt** |

## 3. Ergebnis

Alle Text-Paare der hellen Darstellung halten AA. In der dunklen Darstellung halten die Text-Paare bis auf die beiden Outline-Schaltflächen (`btn-outline-primary` 3,43, `btn-outline-secondary` 3,29). Die Fokusfarbe `--bs-focus-ring-color` (Bootstrap-Fokusschatten mit 25 % Deckkraft) verfehlt in beiden Darstellungen die 3:1-Schwelle (hell 1,41, dunkel 1,29).

**Funde (keine stille Korrektur in diesem Paket):**

1. `hell focus-ring`: 1,41 < 3,0
2. `dunkel btn-outline-primary`: 3,43 < 4,5
3. `dunkel btn-outline-secondary`: 3,29 < 4,5
4. `dunkel focus-ring`: 1,29 < 3,0

Ein Umbau der Farben (z. B. eigener Fokusring-Farbwert in `app.css`, dunkle Outline-Variante) ist ein eigener Auftrag; in diesem Paket wurden keine Farben geändert.

**Behebung:** Die vier Funde wurden in WP-08k (MYS-08-14) behoben; siehe `docs/wp-08k-kontrast-behebung.md`. Die Messung in diesem Dokument bleibt unverändert.

## 4. Grenzen

Kein Browser, kein Rendering: Die Messung ist eine Textsuche und Rechnung in den ausgelieferten Dateien (wie bei NFA-04 belegt). Sie bildet keine Überlagerungen, Transparenzen über Bildern oder gerenderte Zustände ab. Die Personenprobe (NFA-05-Personenteil) bleibt offen.
