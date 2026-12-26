# Auftrag an Zoo Code

Kennung: MYS-03-04
Freigabe: BEREIT
Auto-Weiter: JA

## WP-03 · Konto, Teil 4: Oberfläche definieren (nur `uistructure.md`, kein Vorlagencode)

Rolle: Oberfläche. Die Teile 1–3 (`MYS-03-01` Datenhaltung/Regeln, `MYS-03-02` Abläufe im Kern, `MYS-03-03` HTTP-Endpunkte und Anmeldung) sind abgenommen. Teil 4 legt **vor** der Umsetzung die beiden Konto-Ansichten im Detail fest, die in § 3 bisher nur als Übersichtszeile stehen: **A1 Ankommen** (Registrierung abschließen, E-Mail bestätigen, Anmelden, Passwort-Reset) und **A6 Mein Konto** (Anzeigename, Ort/Zugehörigkeit, Erscheinungsbild, Sitzungen und Abmelden, Wohnortwechsel, Kontolöschung). Vorbild ist der WP-00c-Abschnitt zu A2 (§ 4) und A3 (§ 5). Weiterhin **keine** Vorlagen, Skripte, Programmierung oder erfundenen Prüfsummen (U0, U1).

**Erlaubte Änderungen:** nur `uistructure.md` — neue Detailabschnitte für A1 und A6 nach dem Muster von § 4 und § 5; die Fassung/Stand-Zeile; § 7 geplante Gegenproben um Konto-Fälle ergänzen; § 8 offene Entscheidungen fortschreiben; § 9 Abnahme erweitern. **Sonst nichts** — kein Quelltext, keine Vorlage, keine Stildatei, kein `README.md`, kein `datastructure.md`, keine Änderung am RWI.

**Bindung an den tatsächlichen Stand:** Die Ansichten binden an die in `MYS-03-03` gebauten Endpunkte (Basis `/api/mys/v1/konto`: `POST /registrierung`, `POST /bestaetigung`, `POST /anmeldung`, `POST /abmeldung`, `POST /abmeldung/alle`, `GET /sitzungen`, `POST /passwort-reset`, `POST /passwort-reset/bestaetigen`, `POST /wohnort`, `POST /ortsbestaetigung`, `DELETE /konto`) und an die Sitzung als httpOnly-Cookie `mys_sitzung` (E-MYS-06). Diese Endpunkte sind der feste Stand; die Beschreibung darf sie nicht umbenennen.

**Schritte:**
1. **A1 Ankommen — Detail** (Muster § 4/§ 5): Zweck und Zugriff (Gast, ohne Konto lesbar, kein Zwang); Skizze für schmale Bildschirme (320–430 CSS-Pixel); Unterschiede am Rechner; Reihenfolge und Aktionen (Konto anlegen, E-Mail bestätigen, anmelden, Passwort-Reset anfordern und abschließen, „angemeldet bleiben", abmelden); Datenbindungen je Handlung an die Endpunkte aus Teil 3; Rechte und Sichtbarkeit; die vier Zustände leer/lädt/Fehler/gefüllt (U4); Tastatur, Fokus, Kontrast, Sichtbarkeit (U9). Einfache deutsche Beschriftungen (U6).
2. **A6 Mein Konto — Detail:** Zweck und Zugriff (Nachbar mit gültiger Sitzung; V4); Anzeigename und Ort ändern (Wohnortwechsel über `POST /wohnort`, Ortszugehörigkeit bestätigen über `POST /ortsbestaetigung`); Erscheinungsbild hell/dunkel (U5, örtliche Wahl ohne Kontozwang); Sitzungsliste mit Geräten und Abmelden bzw. „alle Sitzungen abmelden" (`GET /sitzungen`, `POST /abmeldung`, `POST /abmeldung/alle`); Kontolöschung (`DELETE /konto`) mit deutlicher Warnung und einfacher Bestätigung ohne versehentliches Auslösen; die vier Zustände; Tastatur/Fokus/Kontrast/Sichtbarkeit.
3. **Zugehörigkeit prüfen:** Jede Ansicht den M-Anforderungen aus § 3 zuordnen — A1: M02–M04, M27 (und M46 Installation); A6: M02–M04, M15, M19 (und M45 Rechtewechsel, M48 Fremdeinbau). Die Rechtewechsel-Folge (M45) für A6 ausdrücklich behandeln: nach Abmelden, Sperre oder Sitzungsende sind keine alten Kontodaten mehr sichtbar.
4. **§ 9 Abnahme fortschreiben:** A1 und A6 sind mit Zweck, Zugriff, Skizze schmal, Unterschieden am Rechner, Reihenfolge und Aktionen, Datenbindungen, Rechten und Sichtbarkeit, vier Zuständen sowie Tastatur/Fokus/Kontrast/Sichtbarkeit beschrieben und M43–M48 zugeordnet; kein Widerspruch zu A2/A3; keine Vorlagen, keine Skripte, keine erfundenen Prüfsummen.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
