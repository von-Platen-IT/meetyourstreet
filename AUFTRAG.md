# Auftrag an Zoo Code

Kennung: MYS-06-15
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 15: A11 „Veranstaltungen“ lesen (M17, M35; A11) und die gebündelte Nachbesserung aus MYS-06-14

Rolle: Oberfläche. Teil 14 (MYS-06-14) ist geprüft und im Übrigen übernommen: A8 ist gebaut
(`gespraeche.html`/`gespraeche.js`), der Empfänger wird in `POST /api/mys/v1/kontaktanfragen` aus
`bezugBeitragId` abgeleitet (eigener Aushang → `400`), beide Listen tragen `gegenueberAnzeigename`,
A3 zeigt genau eine der beiden Hauptaktionen, die Startseite verweist auf `/gespraeche.html`;
**313 Prüffälle grün** (von Hermes selbst reproduziert: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler,
`dotnet test --solution Mys.slnx` 313 gesamt, 313 erfolgreich, 0 übersprungen). **Zwei kleine Mängel
bleiben** und werden hier als eigene Punkte nachgeholt: das Zeichen `[ENT]` fehlt in § 13 und im
Nachtrag § 5.4 (Punkt 1 c), und der Sitzungsprüffall (c) widerruft nur die **eigene** Sitzung, nicht
die eines anderen Geräts desselben Kontos (Punkt 5).

Die Entscheidungen für A11 stehen in **E-MYS-66** in `docs/entscheidungen.md` — dort bereits
protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: keine Ansicht A5, A7, A9, A10; **kein** Anlegen, Bearbeiten oder Absagen
von Terminen (eigenes Paket; nur lesend); kein SignalR, keine Echtzeit, keine Installation/PWA; keine
neue Tabelle, keine Schema- oder Migrationsänderung; keine Änderung an `README.md`,
`datastructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md` oder `docs/wp-06-pruefprotokoll.md`;
kein neuer Endpunkt, kein umbenannter Weg und kein umbenanntes Antwortfeld; kein RWI-Aufruf, keine
Git-Befehle, keine fremden Server.

**Vorab — genau lesen:**

- `uistructure.md` § 2.1 (Bereich „Veranstaltungen“), § 2.2 (Ortswechsel), § 2.4 (Gast/Nachbar),
  § 3 (Zeile A11), § 8 (gemeinsame Zustände), § 9 (Gegenproben 1, 2 und 4), § 10, § 13 (Muster für
  einen Detailabschnitt).
- `docs/entscheidungen.md` **E-MYS-66**, E-MYS-42 bis E-MYS-45, E-MYS-52; `docs/01-mys-schnittstelle.md`
  § 2 (Zeilen „Öffentlicher Ortskalender (Tagesliste/Zeitraum)“, „Pinnwand lesen“) und § 5 (Rollen).
- `src/Mys.Web/TerminEndpunkte.cs` (`ListeAsync`, `Mappe`, `TerminAntwort`, `TerminListeAntwort`),
  `src/Mys.Web/BeitragEndpunkte.cs` (Pinnwandliste mit `art`, `von`, `bis`).
- `src/Mys.Web/wwwroot/gespraeche.html` und `gespraeche.js` (Muster: Kopf mit Ort/Zustand/Rückweg,
  Zustände, Fehlersatz mit technischem Code, Helfer aus `app.js`), `app.js` (Helfer unter `window.Mys`),
  `index.html` (Bereichsleiste), `app.css`.
- `tests/Mys.Tests/OberflaecheTests.cs` (`EigenePfade`, `GesprachsseiteWirdAusgeliefertUndKontaktWegeOhneSitzung`
  als Muster), `tests/Mys.Tests/TerminEndpunktTests.cs` (`TageslisteUndAndererOrt`,
  `UeberMitternachtUndFolgetag`, `AbendterminMorgensUndStandardHeute`, `SortierungNaechsterBeginnUndTerminId`,
  `SichtbarkeitUndAbsageSichtbar`, `ZugriffOhneUndMitSitzung`), `tests/Mys.Tests/PinnwandFilterEndpunktTests.cs`.

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**), ohne Umnummerierung von § 4–13:
   a. Kopf: **Fassung 0.11**, **Stand 27.12.2026**; im Geltungsbereich die im Detail beschriebenen
      Ansichten nennen: **A1, A2, A3, A4, A6, A8 und A11**.
   b. § 3: Zeile A11 erhält „(Detail in § 14)“.
   c. § 13.1 und § 5.4 (Zeilen 3 und 5 sowie der Absatz darunter): den Marker **`[ENT]`** neben dem
      vorhandenen Verweis auf E-MYS-65 ergänzen — nur die Kennzeichnung, kein neuer Inhalt
      (Nachbesserung aus MYS-06-14).
   d. Neuer Abschnitt **§ 14 „A11 Kalender — Detail“** mit § 14.1–14.8 nach dem Muster von § 13:
      Zweck und Zugriff (Gast: die Kalenderliste verlangt eine gültige Sitzung nach E-MYS-45; ohne
      Sitzung führt der Weg nach A1; öffentliche Termin-Aushänge bleiben über die Pinnwand ohne Konto
      lesbar); Skizze für 320–430 CSS-Pixel (Kopf „Veranstaltungen“ mit Ort, Zustand und Rückweg zur
      Nachbarschaft `/`; Zeitwahl „Heute“, „Wochenende“, „Zeitraum“ mit zwei Datumsfeldern; Bereich
      „Heute im Ort“ aus den heute beginnenden oder laufenden Terminen **und** den heute
      veröffentlichten Warnungen; Terminliste mit Titel, Beginn und Ende in Ortszeit, Ort/Veranstalter,
      Kennzeichen „kostenlos“ und Filter, abgesagte Termine gekennzeichnet mit `absage_grund`;
      leer/lädt/Fehler/gefüllt); Unterschiede am Rechner (zweispaltig: links Zeitwahl und Tagesübersicht,
      rechts die Liste; **kein** Monatsraster); Reihenfolge und Aktionen (**nur lesend**: Zeitwahl,
      Warnungen öffnen, Termin öffnen, „Erneut versuchen“); Datenbindungen (genaue Wege und
      Antwortfelder: `GET /api/mys/v1/termine?ort_id=&von=&bis=&zeitzone=`, Antwort `{ termine: [ … ] }`
      mit `termin_id`, `beitrag_id`, `ort_id`, `titel`, `beschreibung`, `beginn_am`, `ende_am`,
      `zeitzone`, `ganztaetig`, `kostenlos`, `veranstalter`, `sichtbarkeit`, `zustand`, `absage_am`,
      `absage_grund`, `erstellt_am`, `zuletzt_geaendert_am`; Warnungen über die Pinnwandliste mit
      `art=Warnung` und `von`/`bis` von heute; der im Kopf gewählte Ort (`Mys.leseOrt()`), sonst der
      Heim-Ort aus `GET /api/mys/v1/konto`; die Vorprüfung im Browser dient nur der Anzeige, geprüft
      wird im Dienst, V4); Rechte und Sichtbarkeit (nur öffentliche Termine, keine internen Angaben,
      keine Teilnehmer- oder Zusagelisten, keine fremde Kennung, kein „jetzt läuft“ als Zwang); Zustände
      (leer „Heute ist nichts eingetragen.“ mit Rückweg, lädt, Fehler mit Satz und technischem Code klein
      darunter, gefüllt; `401` → A1; `400` bei ungültigem Zeitraum mit verständlichem Satz); Tastatur,
      Fokus, Kontrast, Sichtbarkeit (Tagesliste, kein horizontales Rollen bei 320 Pixeln, Ziele ≥ 44 px,
      Grundschrift ≥ 16 px, Statusmeldungen auch für Tastatur und Screenreader).
   e. § 2.1: der Einstieg „Veranstaltungen“ nennt den bedienbaren Weg `/termine.html`.
2. `src/Mys.Web/wwwroot/termine.html` (**neu**) und `termine.js` (**neu**) — die Ansicht A11 nach
   `uistructure.md` § 14: Kopf „Veranstaltungen“ mit Ort, Zustand (mys/RWI), Rückweg `/` und
   Hell/Dunkel wie in `gespraeche.html`; Zeitwahl „Heute“ (Vorauswahl), „Wochenende“ (kommender
   Samstag und Sonntag; fällt heute auf Sa oder So, der laufende Samstag und Sonntag), „Zeitraum“ mit
   zwei Datumsfeldern (`type="date"`), die **gemeinsam** gesendet werden; Bereich „Heute im Ort“ nur
   bei der Wahl „Heute“: die Termine des Tages und die heute veröffentlichten Warnungen mit Verweis
   auf den Aushang (`/beitrag.html?id=…`); Terminliste mit Titel, Beginn und Ende in Ortszeit (Helfer
   `Mys.zeitText`), Ort/Veranstalter, Kennzeichen „kostenlos“ und einem Filter „Nur kostenlose
   Termine“, abgesagte Termine deutlich gekennzeichnet mit dem Absagegrund; leer/lädt/Fehler/gefüllt;
   jeder Fehler als Satz in einfacher Sprache mit technischem Code klein darunter (M16); `401` →
   Weiterleitung nach A1 (`/anmelden.html`); `400` → Satz „Der gewählte Zeitraum ist nicht gültig.“;
   kein `innerHTML` mit Fremdtext, kein `x-html`, kein `http://`/`https://`, kein Passwort und kein
   Token im lokalen Speicher (nur Ort und Thema wie bisher), keine Lesebestätigung, kein „zuletzt
   online“ (U8, M19); Helfer aus `app.js` (`window.Mys`) benutzen, nicht doppelt schreiben.
3. `src/Mys.Web/wwwroot/index.html` — in der Bereichsleiste wird „Veranstaltungen“ ein bedienbarer
   Verweis auf `/termine.html` (aus dem abgeschalteten Eintrag wird ein `<a class="nav-link">`); sonst
   nichts. Die übrigen abgeschalteten Einträge bleiben unverändert.
4. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an
   den Aufräum-Blöcken der übrigen Testdateien; geprüft: derzeit 38 Dateien mit `DROP TABLE`-Blöcken):
   `termine.html` und `termine.js` in `EigenePfade` aufnehmen; ein Prüffall
   „TerminseiteWirdAusgeliefertUndKalenderOhneSitzung“: `GET /termine.html` → `200` `text/html`, trägt
   „Veranstaltungen“ und „Heute im Ort“; `termine.js` trägt `/termine`, `/beitraege` und `Warnung`;
   `GET /api/mys/v1/termine?ort_id=<beliebige Guid>` ohne Sitzung → `401`; `index.html` trägt
   `/termine.html` **ohne** `disabled`; kein `http://`/`https://` in `termine.js`. Die vorhandenen 313
   Prüffälle bleiben grün.
5. `tests/Mys.Tests/KontoEndpunkteTests.cs` — **erweitern** (Nachbesserung aus MYS-06-14): im
   Prüffall `SitzungAbmeldenJeGeraetUeberEndpunkt` den Fall (c) so ändern, dass die Sitzung des
   **zweiten** Geräts von einem **dritten** Gerät desselben Kontos widerrufen wird
   (`DELETE /api/mys/v1/konto/sitzungen/{sitzung2}` **mit `cookie3`**) → `204`; danach ist das zweite
   Gerät `401` (`GET /konto` mit `cookie2`), das dritte bleibt `200` (`GET /konto` mit `cookie3`) und
   sein Cookie bleibt gültig. Die Fälle (a), (b) und (d) bleiben unverändert; die vorhandenen
   Prüffälle bleiben grün.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Seite | `/termine.html` wird ausgeliefert (`200`, `text/html`) und trägt Zeitwahl, „Heute im Ort“ und Liste; die Startseite verweist bedienbar auf `/termine.html` | kein `innerHTML`, kein `x-html`, kein `http://`/`https://`, kein Passwort und kein Token im lokalen Speicher |
| Tagesliste | „Heute“ sendet `von`/`bis` von heute in Ortszeit und zeigt die Termine mit nächstem Beginn zuerst; „Wochenende“ sendet Samstag und Sonntag | ein Zeitraum mit nur einem Datum oder `bis` vor `von` → `400`, verständlicher Satz, kein leerer Bildschirm |
| Über Mitternacht / Abendtermin | ein abends beginnender Termin erscheint schon morgens, ein über Mitternacht laufender Termin erscheint am Tag seines Beginns | ein Termin außerhalb des Fensters erscheint **nicht**; kein Monatsraster, keine Momentaufnahme („jetzt“) |
| Absage und kostenlos | abgesagter Termin erscheint gekennzeichnet mit `absage_grund`; „kostenlos“ als Kennzeichen und Filter | Filter blendet kostenpflichtige Termine aus, ohne die übrigen zu verändern; abgesagte Termine bleiben auffindbar |
| Gast | ohne Sitzung: `GET /termine` → `401`, die Ansicht führt nach A1 | öffentliche Termin-Aushänge bleiben ohne Konto über die Pinnwand lesbar (E-MYS-66, E-MYS-45) |
| Unterlagen | § 14 mit § 14.1–14.8 tragen `[ENT]` (E-MYS-66); § 3 Zeile A11 und § 2.1 nennen `/termine.html`; Kopf trägt Fassung 0.11, Stand 27.12.2026, Geltungsbereich A1–A4, A6, A8, A11; § 13.1 und § 5.4 tragen `[ENT]` | § 4–§ 12 und § 13 bleiben inhaltlich unverändert (außer der Kennzeichnung `[ENT]`); kein Endpunkt und kein Antwortfeld umbenannt |
| Sitzungen (Nachbesserung) | Fall (c) mit drittem Gerät: `204`, zweites Gerät `401`, drittes Gerät `200` | die Fälle (a), (b), (d) bleiben unverändert und grün |

**Ausgeschlossen:** keine Ansicht A5, A7, A9, A10; kein Anlegen, Bearbeiten oder Absagen von Terminen;
kein SignalR, keine Echtzeit, keine Installation/PWA; keine Änderung an `README.md`,
`datastructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md` oder `docs/wp-06-pruefprotokoll.md`;
keine neue Tabelle, keine Schema- oder Migrationsänderung; keine Änderung an `TerminEndpunkte.cs`,
`BeitragEndpunkte.cs` oder anderen Endpunktdateien; keine Umbenennung von Wegen oder Antwortfeldern;
kein RWI-Aufruf, keine Git-Befehle, keine fremden Server. Nur bei echt offener fachlicher Frage selbst
entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 313 Prüffälle grün (von Hermes
reproduziert: 313 gesamt, 313 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests
getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-15**, danach Stopp.
