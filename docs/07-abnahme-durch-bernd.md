# Abnahme durch Bernd · Sammelseite der äußeren Grenzen

**Fassung:** 0.8 · **Stand:** 27.12.2026 · **Rolle:** Dokument · **Paket:** WP-08l (MYS-08-15)

**Zweck:** Diese Seite bündelt die noch offenen Personen-, Geräte- und Browserproben der Stufe 1 an
einer Stelle. Sie **bereitet die Abnahme durch Bernd vor** und **ersetzt sie nicht** (`[ENT]`
E-MYS-123). Sie ist eine Vorlage zum Ausfüllen; die Abnahme selbst bleibt Bernds Entscheidung.

## 1. Stand

Stufe 1 ist technisch belegt; die Belege stehen in `docs/08-abnahmeprotokoll.md` § 1–§ 4. Offen sind
ausschließlich die **äußeren Grenzen**: Personen-, Geräte- und Browserproben, die nur Bernd auf seinen
Geräten und mit echten Personen durchführen kann, sowie der Einbau in das fremde Schwesterprojekt
`buergerlobby.org` (M28, gesonderter Auftrag nach E-MYS-104). Die Soll-/Kann-Anforderungen der
Stufe 2/3 sind nicht Teil der Stufe-1-Abnahme.

## 2. Rest-Tabelle

Je offener Rest eine Zeile. Die Schritte der T-Fälle stehen im Prüfkatalog von
`plans/06-echtzeit-pwa.md` (Zeilen T-01…T-11) und im Abschnitt „Offen" von `plans/06-nachweis.md`
(siehe auch `docs/wp-06e-pruefprotokoll.md`); sie werden hier **nicht** wiederholt.

| Anforderung/Fall | Fundstelle der Schritte | Was Bernd festhält |
|---|---|---|
| M20 (Bedienbarkeit mit einer Person über 60 ohne Chat-Erfahrung) | § 3 dieser Seite (Personenprobe) | Ergebnis der Personenprobe, Beobachtungen, Beleg |
| NFA-05-Personenteil (Abnahme mit einer Person ohne Chat-Erfahrung) | § 3 dieser Seite (Personenprobe) | Ergebnis der Personenprobe, Beobachtungen, Beleg |
| M25/M26 (Melden/Blockieren und Moderation im Ernstfall) | § 3 dieser Seite (Ernstfall-Probe) | Ergebnis der Ernstfall-Probe, Beobachtungen, Beleg |
| T-06 (Geräteprobe 320/390 CSS-Pixel, Bildschirmtastatur) | `plans/06-echtzeit-pwa.md`, Prüfkatalog T-06; `plans/06-nachweis.md`, „Offen" | Datum, Gerät/Browser + Version, Soll/Ist, Ergebnis, Beleg |
| T-07 (Installation auf echtem Android/iPhone) | `plans/06-echtzeit-pwa.md`, Prüfkatalog T-07; `plans/06-nachweis.md`, „Offen" | Datum, Gerät/Browser + Version, Soll/Ist, Ergebnis, Beleg |
| T-08 (echter Netzausfall, auch Hintergrunddienst ohne Netz) | `plans/06-echtzeit-pwa.md`, Prüfkatalog T-08; `plans/06-nachweis.md`, „Offen" | Datum, Gerät/Browser + Version, Soll/Ist, Ergebnis, Beleg |
| T-09 (Versionswechsel echt) | `plans/06-echtzeit-pwa.md`, Prüfkatalog T-09; `plans/06-nachweis.md`, „Offen" | Datum, Gerät/Browser + Version, Soll/Ist, Ergebnis, Beleg |
| T-10 (Einbau unter abweichendem Unterpfad im echten Browser) | `plans/06-echtzeit-pwa.md`, Prüfkatalog T-10; `plans/06-nachweis.md`, „Offen" | Datum, Gerät/Browser + Version, Soll/Ist, Ergebnis, Beleg |
| T-11 (Pfadkonflikt und Rücknahme im echten Browser) | `plans/06-echtzeit-pwa.md`, Prüfkatalog T-11; `plans/06-nachweis.md`, „Offen" | Datum, Gerät/Browser + Version, Soll/Ist, Ergebnis, Beleg |
| M28 (Einbau in `buergerlobby.org` selbst) | `docs/06-betrieb-fuer-fremde.md`; Hinweis auf E-MYS-104 (§ 5 dieser Seite) | äußere Grenze; gesonderter Auftrag, hier nur benannt |

Die T-Fälle decken M43–M48 ab (Vollständigkeit in `plans/06-echtzeit-pwa.md` geprüft).

## 3. Personenproben

Nur **künstliche Testdaten** verwenden (`plans/06-echtzeit-pwa.md`, „Prüfkatalog"). Keine echten
Nachrichten, Sitzungsdaten oder Geheimnisse in Berichte aufnehmen.

### 3.1 M20 und NFA-05-Personenteil (eine Person über 60 ohne Chat-Erfahrung)

Die Person führt die Schritte **ohne fremde Hilfe** durch; Bernd beobachtet und hält fest.

1. **Konto anlegen:** E-Mail, Passwort (zweimal), Anzeigename, Ort wählen und bestätigen.
2. **Aushang schreiben:** Text eingeben, Art wählen, absenden; der Beitrag erscheint oben.
3. **Antworten:** auf einen Beitrag antworten; die Antwort erscheint im Verlauf.

**Beobachtungsfragen:**

- Ist die Bedienung **ohne Maus** mit der Tastatur möglich?
- Ist die Schriftgröße **≥ 16 px**?
- Sind die Ziele **≥ 44 px** groß und gut treffbar?
- Ist der **Fokus deutlich sichtbar**?
- Melden sich **Fehler verständlich mit Vorschlag**?

### 3.2 M25/M26-Ernstfall (zwei Personen)

Zwei Personen: eine **meldet** einen Beitrag und **blockiert** ein Konto; eine **moderiert**.

1. Person A meldet einen Beitrag und blockiert ein Konto.
2. Person B (Moderator) öffnet die Meldung.

**Was zu beobachten ist:**

- Die moderierende Person sieht die **Meldung und den beigefügten Inhalt**, **nicht** das ganze
  private Gespräch.
- Die Blockierung wirkt gegen neue Anfragen, Einladungen und direkte Nachrichten; im gemeinsamen
  Raum wird der Beitrag des blockierten Kontos für die blockierende Person ausgeblendet.
- Unberechtigte können weder Meldung noch meldende Person abrufen.

## 4. Rückmeldung

Vorlage je Fall:

| Feld | Eintrag |
|---|---|
| Datum | |
| Geprüfte Fassung | |
| Gerät/Browser + Version | |
| Pfad | |
| Soll/Ist | |
| Ergebnis | bestanden / fehlgeschlagen / nicht geprüft |
| Beleg | |

**Kein offener Fall zählt als bestanden.** Größenemulation ersetzt kein Gerät (aus
`plans/06-echtzeit-pwa.md`).

## 5. Einbau in `buergerlobby.org` (M28)

Der Einbau in das echte Schwesterprojekt `buergerlobby.org` ist eine **äußere Grenze**: eine Änderung
außerhalb des mys-Projekts. Er bedarf eines **gesonderten Auftrags** (E-MYS-104) und wird hier nur
benannt, **nicht** ausgeführt. Die Anleitung für den fremden Betrieb steht in
`docs/06-betrieb-fuer-fremde.md`.
