# Auftrag an Zoo Code

Kennung: MYS-06-16
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 16: A9 „Moderation“ bauen (M25–M27; A9), „Melden“ auf A3 und die gebündelte Kleinigkeit aus § 11

Rolle: Oberfläche. Teil 15 (MYS-06-15) ist geprüft und **vollständig** übernommen: A11 ist gebaut
(`termine.html`/`termine.js`), die Bereichsleiste verweist auf `/termine.html`, und beide
Nachbesserungen aus MYS-06-14 sind erledigt (`[ENT]` in § 13.1 und § 5.4; Fall (c) widerruft die
Sitzung des **zweiten** Geräts von einem **dritten**). **314 Prüffälle grün** (von Hermes selbst
reproduziert: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler, `dotnet test --solution Mys.slnx`
314 gesamt, 314 erfolgreich, 0 übersprungen).

Die Entscheidungen für A9 stehen in **E-MYS-67** in `docs/entscheidungen.md` — dort bereits
protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: keine Ansicht A5, A7, A10; kein Anlegen, Bearbeiten oder Löschen von
Meldungen aus A9 heraus (nur lesen und entscheiden); **kein** „Blockieren“ (bleibt abgeschaltet);
kein SignalR, keine Echtzeit, keine Installation/PWA; keine neue Tabelle, keine Schema- oder
Migrationsänderung; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md` oder `docs/wp-06-pruefprotokoll.md`; keine Änderung an `MeldeEndpunkte.cs`,
`KontoEndpunkte.cs`, `BeitragEndpunkte.cs` oder anderen Endpunktdateien; kein neuer Endpunkt, kein
umbenannter Weg und kein umbenanntes Antwortfeld; kein RWI-Aufruf, keine Git-Befehle, keine fremden
Server.

**Vorab — genau lesen:**

- `uistructure.md` § 2.1 (Bereichsleiste), § 2.2 (Ortswechsel), § 2.4 (Gast/Nachbar), § 3 (Zeile A9),
  § 8 (gemeinsame Zustände), § 9 (Gegenproben 1 und 4), § 10, § 11, § 13 und § 14 (Muster für einen
  Detailabschnitt).
- `docs/entscheidungen.md` **E-MYS-67**, E-MYS-23 bis E-MYS-26; `docs/01-mys-schnittstelle.md` § 2
  (Zeilen „Melden“, „Meldeeingang“, „Meldung ansehen“, „Entscheiden“) und § 5 (Rollen).
- `src/Mys.Web/MeldeEndpunkte.cs` (`MeldenAsync`, `MeldeeingangAsync`, `MeldungAnsehenAsync`,
  `EntscheidenAsync`, `MeldungEintragAntwort`, `EntscheidungAnfrage`), `src/Mys.Core/MeldeRegeln.cs`
  (Ziel-Arten, Meldungszustände), `src/Mys.Core/ModerationsRegeln.cs` (Entscheidungen `ausblenden` /
  `sperren` / `keine_massnahme`, Rolle `moderator`).
- `src/Mys.Web/wwwroot/gespraeche.html`/`gespraeche.js` und `termine.html`/`termine.js` (Muster: Kopf
  mit Ort/Zustand/Rückweg, Zustände, Fehlersatz mit technischem Code, Helfer aus `app.js`),
  `beitrag.html`/`beitrag.js` (der abgeschaltete Knopf „Melden“), `app.js` (Helfer unter `window.Mys`),
  `index.html` (Bereichsleiste), `app.css`.
- `tests/Mys.Tests/OberflaecheTests.cs` (`EigenePfade`,
  `TerminseiteWirdAusgeliefertUndKalenderOhneSitzung` als Muster), `tests/Mys.Tests/MeldeEndpunktTests.cs`
  (`ModeratorRolleAnlegenAsync`, `RegistriereUndMeldeAnAsync`,
  `MeldeeingangAnsehenEntscheidenNurFuerModerator` als Muster).

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**), ohne Umnummerierung von § 4–14:
   a. Kopf: **Fassung 0.12**, **Stand 27.12.2026**; im Geltungsbereich die im Detail beschriebenen
      Ansichten nennen: **A1, A2, A3, A4, A6, A8, A9 und A11**.
   b. § 3: Zeile A9 erhält „(Detail in § 15)“.
   c. § 11: in der Aufzählung „A1, A2, A3 und A6 sind mit Zweck, Zugriff, … beschrieben“ die Ansichten
      **A4, A8, A9 und A11** ergänzen (gebündelte Kleinigkeit aus MYS-06-15; nur die Liste, kein neuer
      Inhalt).
   d. Neuer Abschnitt **§ 15 „A9 Moderation — Detail“** mit § 15.1–15.8 nach dem Muster von § 14:
      Zweck und Zugriff (Gast/Nachbar: kein Zugriff; nur ein Konto mit der Rolle `moderator` sieht den
      Meldeeingang; `401` → A1, `403` → Hinweis; der Dienst prüft bei jedem Zugriff, V4); Skizze für
      320–430 CSS-Pixel (Kopf „Moderation“ mit Ort, Zustand und Rückweg `/`; Liste der offenen
      Meldungen mit Grund, Ziel-Art, Ziel-Kennung und Zeit; je Meldung ein Entscheidungsweg mit
      `entscheidung` und Pflichtfeld `begruendung`; leer/lädt/Fehler/gefüllt); Unterschiede am Rechner
      (einspaltige Liste, Entscheidungsweg darunter; **kein** eigener Eintrag in der Bereichsleiste);
      Reihenfolge und Aktionen (**nur lesen und entscheiden**: Liste laden, Meldung öffnen,
      Entscheidung senden, „Erneut versuchen“); Datenbindungen (genaue Wege und Antwortfelder:
      `GET /api/mys/v1/meldungen` → Liste der offenen Meldungen; `GET /api/mys/v1/meldungen/{meldung_id}`
      → eine Meldung; `POST /api/mys/v1/meldungen/{meldung_id}/entscheidung` mit
      `{ entscheidung, begruendung }` → `200`; die Antwortfelder sind **camelCase** (`meldungId`,
      `melderKontoId`, `zielArt`, `zielId`, `grund`, `zustand`, `erstelltAm`, `bearbeitetAm`,
      `entscheidung`, `entschiedenVonKontoId`, `entschiedenAm`), weil `MeldungEintragAntwort` keine
      `JsonPropertyName`-Attribute trägt; die Vorprüfung im Browser dient nur der Anzeige, geprüft
      wird im Dienst, V4); Rechte und Sichtbarkeit (nur Berechtigte; keine Meldung und keine meldende
      Person für Nicht-Berechtigte; keine Konto-Kennung anzeigen, wo sie nicht nötig ist; keine
      Lesebestätigung, kein „zuletzt online“, U8/M19); Zustände (leer „Zurzeit liegen keine offenen
      Meldungen vor.“ mit Rückweg, lädt, Fehler mit Satz und technischem Code klein darunter, gefüllt;
      `401` → A1; `403` → „Der Meldeeingang ist nur für die Moderation sichtbar.“); Tastatur, Fokus,
      Kontrast, Sichtbarkeit (Ziele ≥ 44 px, Grundschrift ≥ 16 px, Statusmeldungen auch für Tastatur
      und Screenreader).
2. `src/Mys.Web/wwwroot/moderation.html` (**neu**) und `moderation.js` (**neu**) — die Ansicht A9 nach
   `uistructure.md` § 15: Kopf „Moderation“ mit Ort, Zustand (mys/RWI), Rückweg `/` und Hell/Dunkel wie
   in `termine.html`; beim Laden `GET /api/mys/v1/meldungen`; die Liste zeigt je Meldung Grund,
   Ziel-Art, Ziel-Kennung und Zeit (Helfer `Mys.zeitText`); je Meldung die Wahl `ausblenden` /
   `sperren` / `keine_massnahme` und ein Pflichtfeld „Begründung“ mit Knopf „Entscheidung senden“ →
   `POST /api/mys/v1/meldungen/{meldung_id}/entscheidung` mit `{ entscheidung, begruendung }`; `200` →
   die Meldung verschwindet aus der Liste; leer/lädt/Fehler/gefüllt; jeder Fehler als Satz in einfacher
   Sprache mit technischem Code klein darunter (M16); `401` → Weiterleitung nach A1
   (`/anmelden.html`); `403` → der Satz „Der Meldeeingang ist nur für die Moderation sichtbar.“ (kein
   Umweg über A1); `400` (fehlende Begründung) und `409` (bereits entschieden) mit verständlichem
   Satz; kein `innerHTML` mit Fremdtext, kein `x-html`, kein `http://`/`https://`, kein Passwort und
   kein Token im lokalen Speicher (nur Ort und Thema wie bisher), keine Lesebestätigung, kein „zuletzt
   online“ (U8, M19); Helfer aus `app.js` (`window.Mys`) benutzen, nicht doppelt schreiben.
3. `src/Mys.Web/wwwroot/beitrag.html` und `beitrag.js` — **nur** der Knopf „Melden“ (Punkt 4 aus
   E-MYS-67) wird bedienbar: an seiner Stelle ein kleiner Bereich mit einem Pflichtfeld „Grund“ und dem
   Knopf „Meldung senden“, der `POST /api/mys/v1/meldungen` mit
   `{ zielArt: "beitrag", zielId: <beitragId>, grund: <Text> }` sendet; `201` → „Danke, die Meldung ist
   vertraulich eingegangen.“; `403` (ohne bestätigte Ortszugehörigkeit) → Hinweis; `401` →
   `/anmelden.html`. „Blockieren“ bleibt `disabled`/`aria-disabled` mit „folgt“; alle übrigen Aktionen
   und der Verlauf bleiben unverändert.
4. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an
   den Aufräum-Blöcken der übrigen Testdateien): `moderation.html` und `moderation.js` in `EigenePfade`
   aufnehmen; ein Prüffall „ModerationsseiteWirdAusgeliefertUndMeldeeingangNurFuerModerator“:
   `GET /moderation.html` → `200` `text/html`, trägt „Moderation“ und „Meldungen“; `moderation.js`
   trägt `/meldungen` und `entscheidung`; `GET /api/mys/v1/meldungen` ohne Sitzung → `401`; mit einem
   Konto **ohne** Moderatorrolle → `403`; mit einem Konto **mit** Moderatorrolle (Muster
   `MeldeEndpunktTests.ModeratorRolleAnlegenAsync`) → `200`; kein `http://`/`https://` in
   `moderation.js`. Die vorhandenen 314 Prüffälle bleiben grün.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Seite | `/moderation.html` wird ausgeliefert (`200`, `text/html`) und trägt den Meldeeingang; die Startseite bekommt **keinen** neuen Bereichsleisteneintrag | kein `innerHTML`, kein `x-html`, kein `http://`/`https://`, kein Passwort und kein Token im lokalen Speicher |
| Eingang | mit Moderatorrolle zeigt `GET /meldungen` die offenen Meldungen mit Grund, Ziel-Art, Ziel-Kennung und Zeit | ein Konto **ohne** Moderatorrolle erhält `403` und sieht keine Meldung und keine meldende Person |
| Entscheidung | `POST /meldungen/{id}/entscheidung` mit `entscheidung` und `begruendung` → `200`, die Meldung verschwindet aus der Liste | fehlende Begründung oder unbekannte Entscheidung → `400` mit verständlichem Satz; bereits entschieden → `409` |
| Felder | die Ansicht bindet die camelCase-Felder der Antwort (`meldungId`, `grund`, `zielArt`, `zielId`, `erstelltAm`) | die Anforderung `{ entscheidung, begruendung }` ist camelCase; kein Feld umbenannt |
| Melden auf A3 | „Melden“ ist bedienbar und sendet `POST /meldungen` mit `{ zielArt: "beitrag", zielId, grund }` → `201`, Danke-Satz | ohne bestätigte Ortszugehörigkeit → `403` mit Hinweis; „Blockieren“ bleibt `disabled` mit „folgt“ |
| Unterlagen | § 15 mit § 15.1–15.8 tragen `[ENT]` (E-MYS-67); § 3 Zeile A9 nennt „(Detail in § 15)“; § 11 nennt A4, A8, A9, A11; Kopf trägt Fassung 0.12, Stand 27.12.2026, Geltungsbereich A1–A4, A6, A8, A9, A11 | § 4–§ 14 bleiben inhaltlich unverändert (außer § 11 und der Kennzeichnung `[ENT]`); kein Endpunkt und kein Antwortfeld umbenannt |

**Ausgeschlossen:** keine Ansicht A5, A7, A10; kein Anlegen, Bearbeiten oder Löschen von Meldungen aus
A9 heraus; kein „Blockieren“; kein SignalR, keine Echtzeit, keine Installation/PWA; keine Änderung an
`README.md`, `datastructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md` oder
`docs/wp-06-pruefprotokoll.md`; keine neue Tabelle, keine Schema- oder Migrationsänderung; keine
Änderung an `MeldeEndpunkte.cs`, `KontoEndpunkte.cs`, `BeitragEndpunkte.cs` oder anderen
Endpunktdateien; keine Umbenennung von Wegen oder Antwortfeldern; kein RWI-Aufruf, keine Git-Befehle,
keine fremden Server. Nur bei echt offener fachlicher Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 314 Prüffälle grün (von Hermes
reproduziert: 314 gesamt, 314 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests
getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-16**, danach Stopp.
