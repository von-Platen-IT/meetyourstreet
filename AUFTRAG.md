# Auftrag an Zoo Code

Kennung: MYS-08-07
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09c · Dienst-seitige Auslieferung der Weiterleitung

Rolle: **Programm + Nachweis**. **MYS-08-06 ist geprüft und bestanden**: `datastructure.md` § 50 (Tabelle `weiterleitung`, 5 Spalten) und `db/mys-schema.sql` (`CREATE TABLE weiterleitung`, Primärschlüssel `alte_adresse`, Fremdverweis `beitrag_id` auf `beitrag`, Index `ix_weiterleitung_beitrag`) sind deckungsgleich; `src/Mys.Data/Umzug/` (`UmzugAblauf` mit den sechs Schritten aus README § 5.6, RWI-Ansprache nur über `IRwiZugriff`); `tools/Mys.Umzug/` (`--alt/--neu/--connection-env/--rwi-adresse/--probelauf/--help`, Eintrag unter `/tools/` in `Mys.slnx`); `tests/Mys.Tests/UmzugTests.cs` (ZM9 + drei Gegenproben); Selbstnachweis: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler, `dotnet test --solution Mys.slnx` 381 gesamt/381 erfolgreich/0 fehlgeschlagen, `weiterleitung` in 44/44 Aufräum-Blöcken; `tools/Mys.Umzug --help` nennt alle Schalter. Dieses Paket setzt **WP-09** fort: die **Auslieferung** der Weiterleitung durch den Dienst (README § 5.6 „die der Dienst eine Zeit lang bedient", E22, E-MYS-115). **Änderungen am RWI, an dessen Quelltext oder an einem fremden Projekt sind verboten.**

### Ziel

1. **`src/Mys.Data/Umzug/WeiterleitungRepository.cs`**: einen **lesenden** Zugriff ergänzen — `FindeNachAlterAdresseAsync(string alteAdresse)` → `WeiterleitungEintrag?` (oder `null`), Nachschlagen über den Primärschlüssel `alte_adresse`. Geschrieben wird die Tabelle weiterhin **ausschließlich** im Umzugslauf (Schritt 5).
2. **Neue Auslieferung in `src/Mys.Web/`** (z. B. `WeiterleitungAuslieferung.cs`): trifft eine Anfrage mit ihrer **vollständigen Adresse** (Schema + Host + Pfadbasis + Pfad, gebildet aus `Request.Scheme`, `Request.Host`, `Request.PathBase`, `Request.Path`) eine Zeile in `weiterleitung.alte_adresse`, antwortet mys mit **301 Moved Permanently** und Kopfzeile `Location: neue_adresse`. Nur **GET und HEAD**; **kein Sitzungszwang** (öffentlich); eine Abfrage wird **nicht** übernommen. Jede andere Anfrage wird unverändert weitergereicht.
3. **Einhängen** in `src/Mys.Web/Einbau.cs` in `UseMeetYourStreet` **vor** `MysOberflaeche.Verdrahte` (also vor den statischen Inhalten), damit auch die Startseite bzw. die Beitragsadresse erfasst wird. Im Einbau mit Pfadbasis wirkt die Umleitung **nur innerhalb der mys-Pfadbasis**; fremde Wirtspfade bleiben unberührt (README § 3.9).
4. **Prüfungen** in `tests/Mys.Tests/WeiterleitungAuslieferungTests.cs` (Muster: bestehende Endpunkt-Tests über die Fabrik): eine Weiterleitung schreiben (kleiner Bestand + Umzugslauf **oder** eine direkte Zeile), dann `GET` auf die **alte** Adresse mit dem **Host der alten Heimatadresse** → **301**, `Location` = neue Adresse. Gegenproben: (a) unbekannte Adresse → **keine** Umleitung; (b) die **neue** Adresse → normale Auslieferung, keine Umleitung; (c) `POST` auf die alte Adresse → **keine** Umleitung; (d) ein Objekt ohne `weiterleitung`-Zeile (privates) → nichts wird durchgelassen.
5. **`README.md` § 5.6**: in der Zeile zur Abhilfe (heute `[VOR]` Abhilfe: eine **Weiterleitungstabelle**) die Kennzeichnung auf `[ENT]` setzen und in einem Halbsatz die Auslieferung durch den Dienst benennen (E-MYS-115). Nur diese Zeile; keine weiteren Umfangsänderungen.
6. **`docs/entscheidungen.md`**: E-MYS-115 ist von Hermes bereits eingetragen — nur prüfen, nicht doppelt anlegen.

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen" ändern. **Kein** Eingriff ins RWI, kein RWI-Quelltext, kein fremdes Projekt.
- **Keine neue Tabelle** in diesem Paket. Der Aufräum-Block-Eintrag ist daher nur zu **prüfen** (die Zahl bleibt 44 Dateien mit `DROP … TABLE IF EXISTS` und 44 mit `weiterleitung`); wird wider Erwarten eine Tabelle ergänzt, gilt die alte Regel — jeder Aufräum-Block in `tests/Mys.Tests/*.cs` braucht den Eintrag.
- Die Umleitung ist **öffentlich** und **ohne Personenbezug** (E30): die Tabelle trägt nur Adressen und die neue Kennung; **private Objekte** (Konten, Nachrichten) erhalten keine Zeile und werden nicht umgeleitet (README § 5.6).
- Die Umleitung ist **kein** RWI-Schreibweg (P1, E22); die alte RWI-Karte bleibt widerrufen, das RWI wird nicht angerührt.
- Nur Bezeichner, Dateien und Spalten nennen, die es wirklich gibt. Vor dem Schreiben gegen `src/Mys.Web/Einbau.cs` (`UseMeetYourStreet`), `src/Mys.Web/Oberflaeche.cs` (`MysOberflaeche.Verdrahte`), `src/Mys.Data/Umzug/WeiterleitungRepository.cs`, `src/Mys.Data/Umzug/WeiterleitungEintrag.cs`, `datastructure.md` § 50 und `Permalink.Bilde` (`{Heimatadresse}/b/{beitrag_id:D}`) prüfen.
- Keine Geheimnisse, keine echten Betreiberangaben, keine festen Adressen im Code (A1–A5, ZM8); die Adressen kommen aus der Tabelle bzw. der Konfiguration.
- Keine Git-Befehle.

### Erlaubte Änderungen

`src/Mys.Data/Umzug/WeiterleitungRepository.cs`, `src/Mys.Web/WeiterleitungAuslieferung.cs` (neu), `src/Mys.Web/Einbau.cs`, `tests/Mys.Tests/`, `README.md` (nur § 5.6, die `[ENT]`-Zeile), `docs/wp-09-pruefprotokoll.md`, `BERICHT.md`.

### Abnahme

- `dotnet build Mys.slnx` ohne Fehler, `dotnet test --solution Mys.slnx` grün — die Zahl im Bericht nennen; die vorgewiesenen Werte sind selbst nachzufahren.
- Beleg: alte Adresse → **301** auf die neue Adresse (mit dem Host der alten Heimatadresse); unbekannte Adresse, die neue Adresse und `POST` werden **nicht** umgeleitet; private Objekte unberührt.
- Der Umzugslauf und `--probelauf` aus MYS-08-06 bleiben unverändert (Bericht bestätigt es).
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
