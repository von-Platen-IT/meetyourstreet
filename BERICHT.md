# Rückmeldung von Zoo Code

Kennung: MYS-09-09
Status: BLOCKIERT

## Auftrag

WP-09m: Befunde B1 (Zeitpunkte mit Zeitzonen-Offset erzeugen 500) und B3 (Hilfegesuch-Antwort mit
Default-Zeitpunkten) aus dem Durchlauf MYS-09-08 beheben. B2 bleibt bewusst unverändert. Einzelheiten
in `AUFTRAG.md` (Kennung MYS-09-09).

## Ergebnis

### Geänderte Dateien

- `src/Mys.Data/Zeitpunkt.cs` (neu): `Zeitpunkt.NachUtc(DateTimeOffset)` und `Zeitpunkt.NachUtc(DateTimeOffset?)`.
- `src/Mys.Data/TerminRepository.cs`: `AnlegenAsync`, `AnlegenMitTransaktionAsync` (`BeginnAm`, `EndeAm`,
  `AbgesagtAm`), `BearbeitenAsync` (`beginnAm`, `endeAm`), `ZustandSetzenAsync` (`abgesagtAm`) über
  `Zeitpunkt.NachUtc`; Lesezugriffe unverändert.
- `src/Mys.Data/TerminwahlRepository.cs`: `VorschlagAnlegenAsync` (`BeginnAm`, `EndeAm`) über
  `Zeitpunkt.NachUtc`; übrige Schreibstellen unverändert.
- `src/Mys.Web/HilfeEndpunkte.cs`: `EroeffnenAsync` liest den angelegten Datensatz per
  `HilfegesuchRepository.LesenAsync(ergebnis.HilfegesuchId!.Value)` und gibt ihn über `Mappe(...)` zurück;
  `201` neu / `200` vorhanden bleibt über `ergebnis.Neu`.
- `tests/Mys.Tests/TerminwahlEndpunktTests.cs`, `tests/Mys.Tests/TerminEndpunktTests.cs`,
  `tests/Mys.Tests/HilfeEndpunktTests.cs`: je ein neuer Prüffall.
- `BERICHT.md`.

### Fundstellen alt/neu

- **B1 Terminwahl:** `TerminwahlRepository.VorschlagAnlegenAsync` übergab `eintrag` mit Offset direkt an
  Npgsql (`timestamp with time zone`). Neu: `eintrag.BeginnAm`/`eintrag.EndeAm` vor dem INSERT über
  `Zeitpunkt.NachUtc`.
- **B1 Ortskalender:** `TerminRepository.AnlegenAsync`/`AnlegenMitTransaktionAsync` übergaben `eintrag`
  unverändert; `BearbeitenAsync` und `ZustandSetzenAsync` übergaben `beginnAm`/`endeAm`/`abgesagt` unverändert.
  Neu: jeweils `Zeitpunkt.NachUtc` an der Schreibstelle.
- **B3 Hilfegesuch:** `HilfeEndpunkte.EroeffnenAsync` baute `HilfegesuchAntwort` mit zwei `default` für
  `EroeffnetAm`/`StandGeaendertAm`. Neu: Datensatz per `LesenAsync` laden und über `Mappe` abbilden.

### Prüfungen

- `dotnet build Mys.slnx`: **0 Warnungen, 0 Fehler**.
- `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank `mys_test` (Container `mys-mys-db-1`,
  Port 5435): **407 gesamt, 407 erfolgreich, 0 fehlgeschlagen, 0 übersprungen** (6m 17s). Stand vorher
  404 gesamt; +3 neue Fälle, keine gefallen.
- Neue Tabellen: keine. `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = **46**
  (unverändert).
- `FASSUNG` in `src/Mys.Web/wwwroot/sw.js` unverändert `'v4'`; keine Positivlisten-Datei geändert.

### Prüffälle (Beispiel / Gegenbeispiel)

- **Terminwahl mit Offset** (`VorschlaegeMitOffsetWerdenUtc`): zwei Vorschläge in `+01:00` → **200**,
  `GET /api/mys/v1/terminwahl/{id}` nennt `09:00+01:00` als `08:00Z` (Ende `10:00Z`) — bestanden.
  Gegenbeispiel: Vorschlag mit `Z` → **200**, Zeitpunkt unverändert — bestanden.
- **Termin mit Offset** (`TerminMitOffsetWirdUtc`): `POST /api/mys/v1/termine` mit `+01:00` → **201**,
  `LesenAsync` zeigt `08:00Z`/`10:00Z` — bestanden. Gegenbeispiel: `PATCH /api/mys/v1/termine/{id}` mit
  Offset → **200**, gleicher Zeitpunkt in UTC — bestanden.
- **Hilfegesuch** (`EroeffnenLiefertEchteZeitpunkte`): `POST .../hilfegesuch` → **201**, `eroeffnetAm` und
  `standGeaendertAm` sind nicht `0001-01-01` und stimmen mit der Zeile in `hilfegesuch` überein; zweiter
  Aufruf → **200** mit demselben `hilfegesuchId` und denselben Zeitpunkten — bestanden. Gegenbeispiel:
  fremder Beitrag → **403** `kein_recht` — bestanden.

### Abweichungen

- Keine. Bestehende Prüffälle mussten nicht angepasst werden.

### Blockierende Frage

- Keine.

## Hermes · Prüfergebnis und Haltegrund (29.12.2026)

**Prüfung: bestanden.** Kopfzeilen deckungsgleich, keine blockierende Frage; nur die erlaubten Dateien
geändert (`Zeitpunkt.cs` neu, `TerminRepository.cs`, `TerminwahlRepository.cs`, `HilfeEndpunkte.cs`,
drei Prüfdateien); `Zeitpunkt.cs` ist die einzige Umrechnungsstelle; `sw.js` unverändert `FASSUNG = 'v4'`,
Aufräum-Blöcke 46. Selbst nachgefahren: `dotnet build Mys.slnx` 0/0, `dotnet test --solution Mys.slnx`
**407/407 grün**. Zusätzlich am laufenden Dienst belegt (Release neu gebaut, `mys-demo` neu gestartet,
`durchlauf0908.py` wiederholt, 52 Aufrufe, kein 500): Terminwahl mit `+01:00` → 200 und `08:00Z`,
Hilfegesuch → 201 mit echten Zeitpunkten. Einzelheiten in `docs/entscheidungen.md` E-MYS-137.

**Haltegrund (äußere Grenze: Zugangsdaten).** Die Veröffentlichung auf GitHub ist freigegeben, aber auf
dieser VM nicht ausführbar: `gh` ist nicht installiert (kein `apt`-Paket, kein Snap, nichts in `~/bin`),
`~/.config/gh/hosts.yml` enthält keinen Token, `~/.git-credentials` und `~/.netrc` fehlen. Ein Git-Push
ginge per SSH-Schlüssel (`ssh -T git@github.com` → „Hi von-Platen-IT!“), das Umbenennen des archivierten
Repos und das Anlegen von `von-Platen-IT/meetyourstreet` verlangen aber die GitHub-Schnittstelle.

**Frage an Bernd:** Soll ich veröffentlichen, sobald ein Zugang vorhanden ist — bitte `gh` bereitstellen
und einmal anmelden (`sudo apt install gh` bzw. die offizielle Archivdatei, danach `gh auth login` als
`von-Platen-IT`)? Alternativ genügt ein Token in `~/.config/gh/hosts.yml`. Bis dahin bleibt das Projekt
unveröffentlicht; am Programm ist nichts mehr zu tun.

**Offen für deine Geräteprobe (Stufe 1):** M20 (Person über 60), M25/M26 (Ernstfall Meldung/Moderation),
M43/M44 (echte Wiederverbindung), M46/M47 (Installation, Netzausfall), M48 (echter Wirt), PWA/TLS im
Tailnet. Testinstanz: `http://100.84.91.21:5088/` mit dem Stand von MYS-09-09.
