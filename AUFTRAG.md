# Auftrag an Zoo Code

Kennung: MYS-08-08
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09d · Echte Fremdinstallation nach der Betriebsanleitung

Rolle: **Nachweis + Dokument**. **MYS-08-07 ist geprüft und bestanden** (WP-09c): `WeiterleitungRepository` hat den lesenden Zugriff `FindeNachAlterAdresseAsync` (Nachschlagen über den Primärschlüssel `alte_adresse`, geschrieben wird weiterhin nur im Umzugslauf); `src/Mys.Web/WeiterleitungAuslieferung.cs` antwortet auf die alte Adresse mit **301** und `Location: neue_adresse` (nur GET/HEAD, öffentlich ohne Sitzungszwang, pfadbasis-beachtet); eingehängt in `Einbau.cs` **vor** `MysOberflaeche.Verdrahte`; sechs Prüffälle; README § 5.6 auf `[ENT]`; `dotnet build` 0/0 und `dotnet test` **387/387** selbst nachgefahren. Dieses Paket schließt **WP-09** mit dem Nachweis **NFA-11**: eine Installation nach `docs/06-betrieb-fuer-fremde.md` gelingt **ohne Rückfrage**. **Änderungen am RWI, an dessen Quelltext oder an einem fremden Projekt sind verboten.**

### Ziel

1. **Anleitung auf den Stand bringen — `docs/06-betrieb-fuer-fremde.md` § 8** ("Umzug bei Adresswechsel"): der Satz, `tools/Mys.Umzug/` und die Weiterleitungstabelle seien „**geplant und noch nicht vorhanden**", ist veraltet (sie sind seit WP-09b/WP-09c vorhanden). Ersetze ihn durch den tatsächlichen Stand: `tools/Mys.Umzug/` ist vorhanden (wie `tools/Mys.Ortskatalog` ein **eigener Aufruf**, **kein** Startvorgang), die Weiterleitungstabelle wird vom Umzugslauf mitschrieben und der **Dienst liefert sie aus** (301 auf die neue Adresse, E-MYS-115). Nur diesen Absatz ändern; keine weiteren Umfangsänderungen.
2. **Echte Fremdinstallation nach der Anleitung** in einer **Kopie** unter `~/mys-verbraucherprobe/fremdinstallation/mys` (Kopie des mys-Quellordners per `rsync -a --exclude bin --exclude obj --exclude .git`). Eigene Datenbank `mys_fremd`, eigene Container mit Präfix `mys-probe-` und eigenem Port (nicht `mys-mys-db-1`, nicht Port 5435 — der läuft). Der Quellordner `~/webprojects/mys` (nur lesend kopieren) sowie `~/webprojects/rwi` und `~/webprojects/buergerlobby` bleiben unberührt; Nachweis über leeren `git -C ~/webprojects/mys status --short` und `git -C ~/webprojects/buergerlobby status --short`.
3. **Die Anleitung Schritt für Schritt befolgen** und je Schritt belegen: § 2 bauen/prüfen (`dotnet build Mys.slnx`, `dotnet test --solution Mys.slnx`), § 3 Ortskatalog mit `--schema` (mindestens **ein** Land), § 4 Heimatadresse setzen, § 5 Betreiberangaben setzen, § 7 starten. Belege: die Startseite lädt unter der gesetzten Heimatadresse; `GET /api/mys/v1/meta` meldet mys und RWI wie erwartet; mindestens ein Ort aus dem Katalog ist über die Schnittstelle lesbar.
4. **Gegenprobe Regel A5**: Start **ohne** `MeetYourStreet__Heimatadresse` → der Dienst **verweigert den Start**; die Meldung wörtlich nennen.
5. **Rückfrage-Prüfung (NFA-11):** Notiere jede Stelle, an der die Anleitung nicht ausreichte und eine Rückfrage nötig gewesen wäre. Reichte sie durchweg aus, ist genau das der Beleg. Reichte sie an einer Stelle nicht, bessere **nur** `docs/06-betrieb-fuer-fremde.md` im nötigen Umfang nach und nenne die Stelle.
6. **Nachweise:** Abschnitt **WP-09d** in `docs/wp-09-pruefprotokoll.md`; in `docs/08-abnahmeprotokoll.md` (§ 1) die Zeile **NFA-11** von `offen` auf **belegt** setzen mit Fundstelle; `BERICHT.md`.
7. **`docs/entscheidungen.md`**: E-MYS-116 ist von Hermes bereits eingetragen — nur prüfen, nicht doppelt anlegen.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen" ändern. **Kein** Eingriff ins RWI, kein RWI-Quelltext, kein fremdes Projekt (gearbeitet wird ausschließlich in der Kopie unter `~/mys-verbraucherprobe/`).
- **Kein** Programmcode in diesem Paket; **keine** neue Tabelle; **kein** Git-Befehl.
- Keine Zugangsdaten, keine echten Betreiberangaben in den Dateien; Probecontainer nach der Prüfung stoppen.
- Nur Bezeichner nennen, die es wirklich gibt. Vor dem Schreiben gegen `src/Mys.Api/Program.cs`, `tools/Mys.Ortskatalog`, `tools/Mys.Umzug`, `src/Mys.Core/Heimatadresse.cs`, `db/mys-schema.sql` und die Konfigurationsschlüssel `MeetYourStreet__Heimatadresse`, `MeetYourStreet__Betreiber__*`, `ConnectionStrings__Mys` prüfen.

### Erlaubte Änderungen

`docs/06-betrieb-fuer-fremde.md`, `docs/08-abnahmeprotokoll.md` (nur die Zeile NFA-11), `docs/wp-09-pruefprotokoll.md`, `BERICHT.md`; die Kopie unter `~/mys-verbraucherprobe/fremdinstallation/` (außerhalb des Repos).

### Abnahme

- `docs/06-betrieb-fuer-fremde.md` § 8 beschreibt den **vorhandenen** Stand: Werkzeug und Weiterleitungstabelle vorhanden, Auslieferung durch den Dienst — **keine** „geplant"-Aussage mehr über etwas Vorhandenes.
- NFA-11 belegt: eine Installation nach der Anleitung gelang **ohne Rückfrage**; Belege (Startseite, `GET /api/mys/v1/meta`, mindestens ein Ort lesbar; A5-Gegenprobe) genannt.
- `docs/08-abnahmeprotokoll.md` Zeile NFA-11 auf **belegt** mit Fundstelle.
- `~/webprojects/mys` (nur kopiert), `~/webprojects/buergerlobby` und `~/webprojects/rwi` unberührt (leerer `git status --short`).
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
