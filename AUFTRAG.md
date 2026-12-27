# Auftrag an Zoo Code

Kennung: MYS-08-05
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09a · Betriebsanleitung für fremde Betreiber und Sicherheitsweg

Rolle: **Dokument + Nachweis**. **MYS-08-04 ist geprüft und bestanden**: `docs/08-abnahmeprotokoll.md` enthält Abschnitt 3 über alle 28 Nummern M21–M48 (beide Tabellen aus README § 7.2), Abschnitt 4 (Abnahmeempfehlung) und den Nachtrag NFA-05 (objektive Teile aus `src/Mys.Web/wwwroot/app.css` belegt, Personenteil `offen`); kein Code geändert. Dieses Paket eröffnet **WP-09 (Fremdbetrieb und Umzug)** mit seinem ersten, dokumentarischen Schritt (E-MYS-113). **Kein Programmcode, keine Schemaänderung, kein Umbau** — nur zwei neue Dokumente.

### Ziel

**Neu anlegen** (beide auf Deutsch, einfache Sprache):

1. `docs/06-betrieb-fuer-fremde.md` — **Betriebsanleitung für fremde Betreiber** (README § 3.7 O3, § 5.6, § 10; Abnahme ist **NFA-11**). Sie muss einen Fremden, der uns nicht fragen kann, in die Lage versetzen: **installieren, den Ortskatalog einlesen, die Heimatadresse setzen, die Betreiberangaben eintragen und starten** — in dieser Reihenfolge, Schritt für Schritt, mit Voraussetzungen und Fehlerhilfe.
   - **Voraussetzungen** nennen: .NET SDK 10, PostgreSQL 19 (Compose-Datei `compose.yaml`), Quellordner/Pakete aus `artifacts/`.
   - **Bau und Prüfung:** die Befehle aus `AGENTS.md` (`dotnet build Mys.slnx`, `dotnet test --solution Mys.slnx`) und der Start (`src/Mys.Api`), soweit vorhanden.
   - **Ortskatalog:** der eigene Aufruf `tools/Mys.Ortskatalog` (kein Startvorgang) — nur Aufruf und Wirkung nennen, die es wirklich gibt.
   - **Heimatadresse:** `MeetYourStreet:Heimatadresse` ist **Pflicht ohne Ersatzwert** (A5, § 3.6) — der Dienst startet ohne sie nicht; erklären, was passiert und warum.
   - **Betreiberangaben:** die Schlüssel `MeetYourStreet:Betreiber:Name/Anschrift/Impressum/Kontakt` (O1, § 3.7) — im Programm steht **kein** Betreiberwert, der Fremde trägt seine eigenen ein. **Im Dokument keine echten Betreiberangaben** (keine Anschrift, kein Impressum, kein Name von Bernd).
   - **RWI-Adresse** (`MeetYourStreet:RwiAdresse`) und **Datenbankverbindung** (`ConnectionStrings__Mys`), Beispielwerte nur als leere Platzhalter wie in `.env.example`.
   - **Umzug bei Adresswechsel** (README § 5.6): die sechs Schritte in der dortigen Reihenfolge knapp beschreiben und auf das **geplante** eigene Werkzeug `tools/Mys.Umzug/` sowie die Weiterleitungstabelle verweisen — als noch nicht vorhanden kennzeichnen, nicht als vorhanden.
   - **Fehlerhilfe:** typische Startfehler (fehlende Heimatadresse, Datenbank, Ortskatalog) und der jeweils nächste Schritt.
   - **Sicherheitsweg:** Verweis auf `SECURITY.md`.

2. `SECURITY.md` — **Weg für Sicherheitsmeldungen** (README § 3.7 O6): wie eine Sicherheitslücke gemeldet wird, welcher Kontaktweg gilt, was zugesagt wird (Eingangsbestätigung, keine Ausnutzung), keine Geheimnisse.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen“ ändern. Kein Code, keine neue Tabelle, keine Änderung an `src/`, `tests/`, `datastructure.md`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `docs/08-abnahmeprotokoll.md`, `db/`, `artifacts/`, `messungen/`, am RWI oder an der Verbraucherkopie.
- **Nur Bezeichner, Dateien, Schalter und Schritte nennen, die es wirklich gibt.** Vor dem Schreiben gegen die tatsächlichen Dateien prüfen: `ls src/ tools/`, `.env.example`, `compose.yaml`, `tools/Mys.Ortskatalog/Program.cs`, `src/Mys.Api/Program.cs`, `src/Mys.Web/DependencyInjection.cs`, README § 3.6/§ 3.7/§ 5.6/§ 9/§ 10. Erfundene Schalter oder Dateien sind ein Mangel.
- Keine Geheimnisse, keine Zugangsdaten, keine echten Betreiberangaben oder Adressen im Dokument. Beispielwerte bleiben leer.
- Nur vorhandene Belege nennen; was noch nicht existiert (etwa `tools/Mys.Umzug/`), ausdrücklich als geplant kennzeichnen.

### Erlaubte Änderungen

`docs/06-betrieb-fuer-fremde.md` (neu), `SECURITY.md` (neu), `BERICHT.md`.

### Abnahme

- Beide Dateien vorhanden; `docs/06-betrieb-fuer-fremde.md` nennt für jeden NFA-11-Schritt (installieren, Ortskatalog einlesen, Heimatadresse setzen, Betreiberangaben eintragen, starten) mindestens einen konkreten, im Projekt vorhandenen Befehl/Schalter. Stichprobe: drei genannte Befehle/Dateien existieren nachweislich.
- `SECURITY.md` nennt einen Kontaktweg.
- Keine Codeänderung; `dotnet build`/`dotnet test` sind dafür nicht erforderlich (werden sie ausgeführt, Ergebnis melden).
- Keine echten Betreiberangaben und keine Geheimnisse in den neuen Dateien.
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
