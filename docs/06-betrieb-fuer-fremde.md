# MeetYourStreet · Betriebsanleitung für fremde Betreiber

**Fassung:** 0.0.1 · **Stand:** 31.12.2026

Diese Anleitung richtet sich an Menschen, die MeetYourStreet auf einem eigenen Server für ihre
Nachbarschaft betreiben wollen und uns nicht fragen können. Sie führt in fünf Schritten durch die
Einrichtung: **installieren, Ortskatalog einlesen, Heimatadresse setzen, Betreiberangaben eintragen,
starten**. Die Abnahme ist **NFA-11**: eine Installation nach dieser Anleitung ohne Rückfrage.

Alle Befehle und Schalter in dieser Anleitung gibt es im Projekt wirklich. Was noch nicht vorhanden
ist, steht ausdrücklich als **geplant** dabei.

## 1. Voraussetzungen

- **.NET SDK 10** (siehe `global.json`).
- **PostgreSQL 19** — die Datei `compose.yaml` startet einen passenden Container `mys-db` auf Port
  `5435` mit der Datenbank `mys` und dem Benutzer `mys`. Das Kennwort kommt aus der Umgebungsvariable
  `MYS_DB_PASSWORD`.
- **Quellordner** des Projekts oder die fertigen Pakete aus `artifacts/`
  (`ItKuemmerer.MeetYourStreet.Core`, `.Data`, `.Web` als `.nupkg`).
- **Ortsdaten von geonames.org** (Lizenz CC BY 4.0): je Land eine `dump`-Datei und eine `zip`-Datei,
  zum Beispiel `DE.zip` von `https://download.geonames.org/export/dump/` und
  `https://download.geonames.org/export/zip/`.

## 2. Installieren (Bau und Prüfung)

Im Quellordner:

```
dotnet build Mys.slnx
dotnet test --solution Mys.slnx
```

Die Tests brauchen eine **eigene, leere Prüfdatenbank**; sie legen das Schema selbst an und räumen
ihre Tabellen wieder ab. Die Verbindungszeichenfolge kommt aus der Umgebungsvariable
`MYS_TEST_CONNECTION` (nicht aus `ConnectionStrings__Mys`), damit die Tests nicht die Datenbank der
Instanz berühren. Fehlt sie, bricht der Testlauf mit `MYS_TEST_CONNECTION fehlt.` ab.

Der Start erfolgt über das Projekt `src/Mys.Api`:

```
dotnet run --project src/Mys.Api
```

Der Dienst wendet beim Start **kein** Datenbankschema an. Das Schema wird im nächsten Schritt
ausdrücklich mit `--schema` eingespielt.

## 3. Ortskatalog einlesen

Der Ortskatalog ist ein **eigener Aufruf** und **kein** Startvorgang. Das Werkzeug liegt in
`tools/Mys.Ortskatalog`. Es liest die geonames-Dateien und schreibt Orte, Postleitzahlen und
Nachbarorte in die Datenbank. Mit `--schema` wendet es zuvor `db/mys-schema.sql` an.

Die Verbindungszeichenfolge kommt aus der Umgebungsvariable `MYS_CONNECTION` (alternativ aus einer
anderen Variablen, die mit `--connection-env NAME` benannt wird):

```
MYS_CONNECTION="<Verbindungszeichenfolge>" \
  dotnet run --project tools/Mys.Ortskatalog -- \
  --land DE --dump <pfad/DE-dump.zip> --zip <pfad/DE-zip.zip> --schema
```

Schalter des Werkzeugs:

| Schalter | Wirkung |
|---|---|
| `--land` | Ländercode mit zwei Buchstaben, z. B. `DE` (Pflicht) |
| `--dump` | Pfad zur geonames-`dump`-Datei (Pflicht) |
| `--zip` | Pfad zur geonames-`zip`-Datei (Pflicht) |
| `--schema` | wendet `db/mys-schema.sql` vor dem Import an |
| `--connection-env` | Name der Umgebungsvariablen mit der Verbindungszeichenfolge (Standard `MYS_CONNECTION`) |
| `--help` | zeigt den Aufruf |

Der Import ist atomar: bei einem Fehler bleibt der alte Stand erhalten. Ein erneuter Lauf mit
denselben Dateien legt keine Dubletten an.

## 4. Heimatadresse setzen

Die **Heimatadresse** ist die eigene Adresse der Instanz, unter der sie im Netz erscheint, zum
Beispiel `https://nachbarschaft.example.org`. Sie wird über den Schlüssel
`MeetYourStreet:Heimatadresse` gesetzt (als Umgebungsvariable `MeetYourStreet__Heimatadresse`).

**Sie ist Pflicht und hat keinen Ersatzwert (Regel A5, README § 3.6).** Fehlt sie oder ist sie keine
absolute `http`- oder `https`-Adresse mit Rechnernamen, **verweigert der Dienst den Start** mit einer
klaren Meldung. Er fällt nicht still auf eine Vorgabe zurück. Das ist Absicht: Kennungen werden aus
der Adresse abgeleitet, und eine geratene Adresse würde falsche Kennungen erzeugen.

Die Heimatadresse wird **vor dem ersten Beitrag** gesetzt und bleibt dann fest (Regel A3). Eine
frische Installation setzt ihre eigene Adresse; ihre Kennungen entstehen neu (Regel A4).

## 5. Betreiberangaben eintragen

Im ausgelieferten Programm steht **kein** Betreiberwert (Regel O1, README § 3.7). Der fremde
Betreiber trägt seine eigenen Angaben über diese Schlüssel ein (als Umgebungsvariablen mit doppeltem
Unterstrich):

| Schlüssel | Umgebungsvariable |
|---|---|
| `MeetYourStreet:Betreiber:Name` | `MeetYourStreet__Betreiber__Name` |
| `MeetYourStreet:Betreiber:Anschrift` | `MeetYourStreet__Betreiber__Anschrift` |
| `MeetYourStreet:Betreiber:Impressum` | `MeetYourStreet__Betreiber__Impressum` |
| `MeetYourStreet:Betreiber:Kontakt` | `MeetYourStreet__Betreiber__Kontakt` |

Die Softwarenennung (geonames CC BY 4.0, verwendete Bibliotheken) bleibt fest und unabhängig vom
Betreiber.

## 6. Weitere Einstellungen

| Schlüssel | Umgebungsvariable | Bedeutung |
|---|---|---|
| `MeetYourStreet:Nachbarschaft:RadiusM` | `MeetYourStreet__Nachbarschaft__RadiusM` | Nachbarschaftsradius in Metern (ganze Zahl 1000–50000, Vorgabe 8000). Ungültiger Wert verweigert den Start. |
| `MeetYourStreet:RwiAdresse` | `MeetYourStreet__RwiAdresse` | Adresse der RWI-Webschnittstelle. Fehlt sie, startet mys trotzdem; die RWI-Anbindung bleibt dann unerreichbar. |
| `MeetYourStreet:RwiDienstschluessel` | `MeetYourStreet__RwiDienstschluessel` | Schlüssel für die geschlossene Welt des RWI (`X-Rwi-Schluessel`). Leer = kein Schlüssel wird gesendet; öffentliche Verhältnisse funktionieren auch ohne. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true`, wenn ein Stellvertreter TLS beendet; sonst erkennt der Dienst den Übertragungsweg nicht als `https` und das Sitzungscookie trägt kein `Secure`. |
| `ConnectionStrings:Mys` | `ConnectionStrings__Mys` | Verbindungszeichenfolge zur eigenen Datenbank. Fehlt sie, bricht der Start ab. |
| `MeetYourStreet:Pfadbasis` | `MeetYourStreet__Pfadbasis` | optionaler Unterpfad beim Einbau in einen fremden Wirt, z. B. `/verein/mys/`. Ohne Angabe bleibt mys an der Wurzel. |
| `MeetYourStreet:Testbetrieb` | `MeetYourStreet__Testbetrieb` | nur Entwicklung/Test: liefert `bestaetigungsLink`/`resetLink` in den Antworten; in Produktion aus lassen (Standard `false`). |
| `MeetYourStreet:Testprotokoll` | `MeetYourStreet__Testprotokoll` | nur Entwicklung/Test: schreibt eine JSON-Zeile je Anfrage; Standard `false`. |
| `MeetYourStreet:TestprotokollPfad` | `MeetYourStreet__TestprotokollPfad` | Pfad der Protokolldatei; Standard `mys-testprotokoll.jsonl` neben der Anwendung. |

**Ausbaustufe (NFA-02: 200 gleichzeitige Leser):** Für diese Gleichzeitigkeit sind zwei Einstellungen
**Pflicht** und nach der erwarteten Gleichzeitigkeit zu bemessen:

- **PostgreSQL `max_connections`** — muss über der erwarteten Zahl gleichzeitiger Verbindungen liegen
  (Vorgabe 100; für 200 gleichzeitige Leser z. B. `300`, gesetzt beim Start des Datenbankservers mit
  `-c max_connections=300`).
- **`Maximum Pool Size`** in `ConnectionStrings__Mys` — muss zur erwarteten Gleichzeitigkeit passen
  (Vorgabe 100; für 200 gleichzeitige Leser z. B. `Maximum Pool Size=250`).

Beide Werte gehören zusammen: ein größerer Pool nützt nichts, wenn die Datenbank die Verbindungen
abweist, und umgekehrt. Die Werte sind an der erwarteten Gleichzeitigkeit zu bemessen, nicht an der
Zahl der angemeldeten Personen.

Die Datei `.env.example` zeigt die Namen der Variablen mit **leeren** Platzhaltern. Dort stehen keine
Zugangsdaten und keine echten Betreiberangaben.

### RWI-Anbindung (geplant)

Die Zusammenarbeit mit dem RWI (Register und Graph: Knoten = Verweise, Verhältnisse = Kanten) ist ein
**Zielbild**; den Schreibweg für Verhältnisse schafft der RWI-Lauf (WP-11). Was der Betreiber dann
einstellen muss:

- **Adresse des RWI** — `MeetYourStreet:RwiAdresse` (heute schon vorhanden, siehe Tabelle oben).
- **Dienstschlüssel** für geschlossene Knoten und Verhältnisse (geschlossene Welt) — Schlüsselname und
  Form entstehen mit dem RWI-Lauf (Vorschlag, noch nicht festgelegt).

mys bleibt auch **ohne** RWI vollständig bedienbar (Ausfallzustand: Speichern gelingt weiter, der
Export wird vorgemerkt und nachgeholt). Ohne Dienstschlüssel können **keine anwendungsinternen Knoten**
gelesen werden. Die vorhandenen Aussagen zur Heimatadresse und zu den Betreiberangaben bleiben
unverändert.

## 7. Starten

Nachdem Datenbank, Ortskatalog, Heimatadresse und Betreiberangaben gesetzt sind:

```
dotnet run --project src/Mys.Api
```

Der Dienst liefert die Oberfläche und die Endpunkte unter `/api/mys/v1` aus. Der Zustand im Kopf
lässt sich über `GET /api/mys/v1/meta` prüfen.

## 8. Umzug bei Adresswechsel

Wechselt eine **bestehende** Instanz ihre Adresse, wird nichts am RWI geändert. Stattdessen gibt es
einen **Umzugslauf** (README § 5.6, Entscheidung E22). Die sechs Schritte in dieser Reihenfolge:

1. **Schreibsperre** für die Instanz (keine neuen Beiträge).
2. **Neue Heimatadresse** setzen.
3. Für jedes öffentliche Objekt die **neue Karte anlegen** (`PUT /api/v1/rwi`).
4. Danach die **alte Karte widerrufen** (`DELETE`).
5. Die **Kennung in mys umschreiben**.
6. **Kontrolle:** Anzahl der Karten vorher = nachher, jede neue Kennung nachgerechnet.

Konten und private Nachrichten haben keine aus einer Adresse abgeleitete Kennung und überstehen den
Umzug unbeschadet. Umgezogen wird nur, was öffentlich ist.

Das zugehörige Werkzeug `tools/Mys.Umzug/` ist vorhanden. Es ist wie `tools/Mys.Ortskatalog` ein
**eigener Aufruf** und **kein** Startvorgang. Der Umzugslauf schreibt die **Weiterleitungstabelle**
(alte Adresse → neue Adresse) mit, und der **Dienst liefert sie aus**: Ein Aufruf der alten Adresse
antwortet mit **301** auf die neue Adresse (E-MYS-115).

## 9. Fehlerhilfe

| Meldung / Symptom | Ursache | Nächster Schritt |
|---|---|---|
| `MeetYourStreet:Heimatadresse fehlt. Der Dienst verweigert den Start (A5).` | Heimatadresse nicht gesetzt | `MeetYourStreet__Heimatadresse` auf eine absolute `http`/`https`-Adresse mit Rechnernamen setzen (Schritt 4) |
| `MeetYourStreet:Heimatadresse muss eine absolute http- oder https-Adresse mit Rechnernamen sein.` | Wert ist keine gültige Adresse | Wert prüfen, z. B. `https://nachbarschaft.example.org` |
| `ConnectionStrings:Mys fehlt.` | Datenbankverbindung nicht gesetzt | `ConnectionStrings__Mys` setzen (Schritt 6) |
| `GET /api/mys/v1/meta` meldet `dienst_nicht_verfuegbar` | eigene Datenbank nicht erreichbar | Container `mys-db` starten (`compose.yaml`) und Verbindungszeichenfolge prüfen |
| Keine Orte oder Postleitzahlen auffindbar | Ortskatalog nicht eingelesen | `tools/Mys.Ortskatalog` mit `--schema` ausführen (Schritt 3) |
| `Umgebungsvariable MYS_CONNECTION mit der Verbindungszeichenfolge fehlt.` | Verbindungsvariable für den Ortsimport nicht gesetzt | `MYS_CONNECTION` setzen oder `--connection-env NAME` angeben |
| `db/mys-schema.sql nicht gefunden.` | Werkzeug nicht im Quellordner gestartet | aus dem Quellordner starten oder `--schema` weglassen, wenn das Schema schon eingespielt ist |

## 10. Sicherheitsweg

Wie eine Sicherheitslücke gemeldet wird, steht in [`SECURITY.md`](../SECURITY.md).
