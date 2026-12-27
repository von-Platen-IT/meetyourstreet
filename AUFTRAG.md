# Auftrag an Zoo Code

Kennung: MYS-06-23
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 23: A10 „Initiative“ (Teil 1) — die öffentliche Einladung lesen, beitreten und austreten

Rolle: Dienst und Oberfläche in **einem** Paket — die Seite ist ohne den neuen Lese-Endpunkt nicht prüfbar.
Teil 22 (MYS-06-22) ist geprüft und **vollständig** übernommen: A3 „Initiative gründen“ ist bedienbar, der
Aushang trägt `initiative_id`, `initiative_titel` und `initiative_mitglied`. **334 Prüffälle grün** (von Hermes
selbst reproduziert: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` 334 gesamt,
334 erfolgreich, 0 übersprungen).

Die Entscheidungen für dieses Paket stehen in **E-MYS-81** und **E-MYS-82** in `docs/entscheidungen.md` — dort
bereits protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: **keine** Leitungswerkzeuge (kein `abschliessen`, kein `weiterfuehren`, kein
Ergebnis-Formular, kein Aufruf `POST …/ergebnis`); **keine** Terminwahl, kein Kalender; **kein** Gruppenraum,
keine private Nachricht; **keine** Mitgliederliste, **keine** Mitgliederzahl und keine Konto-Kennung nach außen;
**keine** Titel-/Zieländerung; **kein** SignalR, keine Echtzeit, keine Installation/PWA; **kein RWI-Aufruf und
keine Änderung an der Indexkarte**; **kein neuer Schreibweg, keine neue Tabelle, keine Schema- oder
Migrationsänderung**; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md`; keine Umbenennung vorhandener Wege oder Antwortfelder;
keine Änderung an `KontoEndpunkte.cs`, `MeldeEndpunkte.cs`, `InitiativeAblaeufe.cs`, `KontaktEndpunkte.cs`,
`HilfeEndpunkte.cs`, `TerminEndpunkte.cs`, `TerminwahlEndpunkte.cs`, `OrteEndpunkte.cs`, `MetaEndpunkte.cs`,
`BeitragEndpunkte.cs`, `BeitragVerlaufAblaeufe.cs`, `BeitragAblaeufe.cs`, `BeitragRepository.cs`,
`SperreRepository.cs`, `PinnwandAblaeufe.cs`, `ThemaEndpunkte.cs`, `ThemaAblaeufe.cs`, `ThemaRepository.cs`,
`ThemaRegeln.cs`, `app.js`, `schreiben.*`, `thema.*`, `index.*`, `konto.*`, `gespraeche.*`, `termine.*`,
`moderation.*`, `anmelden.*`, `db/mys-schema.sql` oder anderen Dateien; keine Git-Befehle, keine fremden Server.

**Vorab — genau lesen:**

- `src/Mys.Data/InitiativeRepository.cs`: **`LesenAsync(Guid initiativeId)`** (Zeilen 92–97, `SELECT *` →
  `InitiativeEintrag`) und **`AktivesMitgliedAsync(Guid initiativeId, Guid kontoId)`** (Zeilen 155–166, aktive
  Mitgliedschaft, `gueltig_bis IS NULL`) stehen **fertig**; `MitgliederAsync` wird **nicht** benutzt
  (Mitgliederliste bleibt intern). Die Zustandswerte stehen in `src/Mys.Core/InitiativeRegeln.cs`
  (`ZustandAktiv`, `ZustandAbgeschlossen`, `ZustandGeschlossen`).
- `src/Mys.Web/InitiativeEndpunkte.cs`: die Map-Gruppe (Zeilen 41–62, gemeinsamer Kopf `Cache-Control: no-store`),
  `FuehreAus` (Zeilen 331–345), `ProblemHelfer.Fehler`, `SitzungFilter`; die **bestehenden** Wege
  `POST /initiativen`, `POST/DELETE …/mitglieder`, `abschliessen`, `weiterfuehren`, `ergebnis` bleiben
  unverändert. `GruendenAsync` (Zeilen 65–104) als Muster für die Statuscode-Abbildung.
- `src/Mys.Web/BeitragEndpunkte.cs`: `EinzelbeitragAsync` (Zeilen 442–462, öffentlicher Lese-Endpunkt **ohne**
  `SitzungFilter`) und `OptionaleKontoIdAsync` (Zeilen 469–489) als Muster für einen öffentlichen Weg mit
  optionaler Sitzung — der Helfer ist `private`, also in `InitiativeEndpunkte.cs` klein nachbauen.
- `src/Mys.Web/wwwroot/beitrag.html` und `beitrag.js` als Muster: Kopf mit Zurück/Ort/mys-RWI-Badges/
  „Weiterempfehlen“/Hell-Dunkel, Zustände nach U4, Meldungen mit technischem Code klein darunter (M16),
  `window.Mys` (`Mys.API_BASIS`, `Mys.fehlerAus`, `Mys.zeitText`, `Mys.setzeThema`, `Mys.speichereThema`).
- `uistructure.md` § 3 (Zeile A10), § 11, § 16 (A7) als Muster für den neuen § 17; `docs/01-mys-schnittstelle.md`
  Tabellenkopf und die Zeile „Initiative gründen“.
- `tests/Mys.Tests/InitiativeEndpunktTests.cs` (`RegistriereUndMeldeAnAsync`, `MitCookie`,
  `InitiativeGruendenAsync`, die Aufräum-Blöcke) und `tests/Mys.Tests/OberflaecheTests.cs`
  (`BeitrittOberflaeche_A3`, `VeroeffentlichtenBeitragAnlegenAsync`) als Muster.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Web/InitiativeEndpunkte.cs` — **ein** neuer Lese-Endpunkt, öffentlich, **ohne** `SitzungFilter`:
   `GET /api/mys/v1/initiativen/{initiativeId:guid}`.
   - Antwort `200` mit `initiative_id`, `titel`, `ziel`, `zustand`, `ursprung_beitrag_id`,
     `ergebnis_beitrag_id`, `erstellt_am`, `abgeschlossen_am`, `geschlossen_am`, `mitglied`, `leitung`;
     leere Zeitpunkte und ein fehlender Ergebnisbeitrag als `null`; `mitglied`/`leitung` sind **nur** für den
     Anrufer wahr (Gast: beide `false`).
   - **Keine** Mitgliederliste, **keine** Mitgliederzahl, **keine** Konto-Kennung, keine internen Texte.
   - `200` auch bei `zustand = abgeschlossen` oder `geschlossen` (M37: bleibt als Ergebnis auffindbar);
     `404` bei unbekannter `initiative_id`. Die bestehenden Wege und Antwortfelder bleiben unverändert.
2. `src/Mys.Web/wwwroot/initiative.html` und `initiative.js` (**neu**) — die Ansicht A10 „Initiative“:
   - Kopf wie A3 („Zurück zur Nachbarschaft“, Ort, Zustand mys/RWI, „Weiterempfehlen“, Hell/Dunkel).
   - Gefüllt: **Titel** als Überschrift, **Ziel**, der Zustand in einfacher Sprache („Diese Initiative läuft.“ /
     „Diese Initiative ist abgeschlossen.“ / „Diese Initiative wurde geschlossen.“), ein Verweis „Zum Aushang“
     auf `/beitrag.html?id=<ursprung_beitrag_id>`, bei vorhandenem Ergebnis ein Verweis „Zum Ergebnis“ auf
     `/beitrag.html?id=<ergebnis_beitrag_id>`, der Hinweis „Öffentlich sichtbar ist nur der Aushang; die Gruppe
     bleibt intern.“ und die Knöpfe „Beitritt“/„Austritt“ über die **vorhandenen** Wege
     `POST /api/mys/v1/initiativen/{initiative_id}/mitglieder` und
     `DELETE /api/mys/v1/initiativen/{initiative_id}/mitglieder/{konto_id}` (eigene `konto_id` aus
     `GET /api/mys/v1/konto`, Muster aus `beitrag.js`).
   - „Beitritt“ **nur** bei `zustand = aktiv`; bei `abgeschlossen`/`geschlossen` steht statt des Knopfes
     „Diese Initiative nimmt keine neuen Mitglieder auf.“ (M37); „Austritt“ bleibt für Mitglieder möglich.
   - Vier Zustände nach U4: **lädt**, **Fehler** (Satz in einfacher Sprache, technischer Code klein darunter,
     „Erneut versuchen“), **unbekannt** (`404`: „Diese Initiative gibt es nicht oder ist nicht mehr sichtbar.“
     mit Rückweg) und **gefüllt**; dazu die Zustände „Beitritt gesendet (`201`/`200`)“, „Austritt vollzogen
     (`204`)“ und „nicht erlaubt (`401`/`403`/`404`/`409`)“ wie auf A3.
   - **Kein** `localStorage`, **kein** `innerHTML`, **kein** `window.confirm`, keine absolute Adresse, keine
     Fachlogik; nur `window.Mys` und die örtlichen Bibliotheken (`/lib/bootstrap/…`, `/lib/alpinejs/…`).
3. `src/Mys.Web/wwwroot/beitrag.html` — `initiative_titel` wird **Verweis** auf
   `/initiative.html?id=<initiative_id>` (nur wenn `initiative_id` vorhanden); der Text bleibt daneben stehen
   (E-MYS-82 `[ENT]`).
4. `src/Mys.Web/wwwroot/beitrag.js` — **Einzeiler-Korrektur:** der Fehlersatz bei `403` beim Gründen nennt beide
   Gründe: „Eine Initiative entsteht nur aus deinem eigenen, veröffentlichten Aushang; Titel und Ziel dürfen
   nicht leer sein.“ (der Dienst antwortet `403` auch bei leerem Titel/leerem Ziel). Der `400`-Zweig bleibt als
   Rückfall erhalten.
5. `uistructure.md` — **Nachtrag** (U0), **Fassung 0.19**, **Stand 27.12.2026**, ohne Umnummerierung von § 4–§ 16:
   a. **Neuer § 17 „A10 Initiative — Detail“** mit den Unterabschnitten 17.1 Zweck und Zugriff, 17.2 Skizze für
      schmale Bildschirme (320–430 CSS-Pixel), 17.3 Unterschiede am Rechner, 17.4 Reihenfolge und Aktionen,
      17.5 Datenbindungen, 17.6 Rechte und Sichtbarkeit, 17.7 Zustände, 17.8 Tastatur, Fokus, Kontrast,
      Sichtbarkeit — im Aufbau wie § 16 (A7). Inhalt: Zweck (öffentliche Einladung und Ergebnis, interne
      Absprachen und Terminwahl getrennt; M33, M37), Zugriff (Gast liest, Nachbar mit bestätigtem Ort tritt bei),
      der neue Lese-Endpunkt mit seinen Codes, `mitglied`/`leitung`, der Hinweis „Öffentlich sichtbar ist nur der
      Aushang; die Gruppe bleibt intern.“, die Aktionen „Beitritt“/„Austritt“, die Zustände aus Punkt 2 und
      ausdrücklich als **nicht** zu diesem Abschnitt gehörig: Mitgliederliste, Terminwahl, Ergebnis-Formular,
      `abschliessen`/`weiterfuehren` (Teil 2). Kennung **E-MYS-81 `[ENT]`**.
   b. **§ 11 Abnahme und Gegenprobe:** die Zeile „A1–A4, A6–A9, A11 und A7 …“ um **A10** ergänzen.
   c. **Geltungsbereich im Kopf:** A10 in die Aufzählung der im Detail beschriebenen Ansichten aufnehmen.
   d. **§ 5.5** (Zeile „Initiative“): E-MYS-80 → **E-MYS-82 `[ENT]`** — der Titel ist jetzt ein Verweis auf
      `/initiative.html?id=<initiative_id>`; außerdem den Verweis `(§ 15.6)` für „die Mitgliederliste bleibt
      intern“ auf **§ 17.6** umstellen (dort steht die Regel; § 15.6 gehört zu A9).
   e. **§ 5.4 Zeile 4a und § 5.7** (Zustand „Initiative nicht gegründet“): den `403`-Satz wie in Punkt 4 fassen.
   f. § 4, § 6–§ 16 inhaltlich unverändert lassen; die A10-Übersichtszeile in § 3 bleibt unverändert stehen.
6. `docs/01-mys-schnittstelle.md` — neue Zeile **„Initiative lesen“**
   (`GET /api/mys/v1/initiativen/{initiative_id}`; Aufrufer Gast/Nachbar, kein Recht, keine Eingabe, `200` mit
   den Feldern aus Punkt 1, wiederholbar, `404` unbekannt, öffentlich, Hinweisbereich `board`) in der Tabelle der
   Vorgänge; Kopf **Fassung 0.10**, **Stand 27.12.2026**; die Aufzählung „Gegenrichtung mitgedacht“ um
   „Initiative lesen“ ergänzen. Die Zeile „Initiative gründen“ bleibt unverändert.
7. `tests/Mys.Tests/InitiativeEndpunktTests.cs` (**nur** ergänzen, nicht umbauen) und
   `tests/Mys.Tests/OberflaecheTests.cs` (erweitern): je ein Prüffall für den Lese-Endpunkt und für die
   Oberfläche, mit Beispiel und Gegenbeispiel. **Keine** neue Tabelle — ein Eintrag in den Aufräum-Blöcken ist
   **nicht** nötig (die Listen sind je Datei dupliziert und bleiben unverändert).

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Lesen | `GET /initiativen/{id}` → `200` mit `titel`, `ziel`, `zustand = aktiv`, `ursprung_beitrag_id`; Gast: `mitglied` **false** | unbekannte Kennung → `404`; ein angemeldetes Mitglied liest `mitglied: true`; **keine** Konto-Kennung und **keine** Mitgliederliste in der Antwort |
| Zustand | abgeschlossene und geschlossene Initiative → `200` (M37: bleibt auffindbar) | eine `geschlossen`e Initiative nimmt **keinen** Beitritt mehr an (`403`/`409`, unverändert) |
| Oberfläche | `initiative.html`/`initiative.js` tragen `'/initiativen/'`, `ursprung_beitrag_id`, Titel, Ziel, den Zustandssatz, den Verweis `/beitrag.html?id=` und „Beitritt“ nur bei `aktiv`; `beitrag.html` trägt `/initiative.html?id=` | kein `localStorage`, kein `innerHTML`, kein `window.confirm`, keine absolute Adresse; **kein** `abschliessen`, `weiterfuehren`, `ergebnis`, **keine** Mitgliederliste, keine Terminwahl; `thema.*`, `schreiben.*`, `konto.*`, `index.*` unverändert |
| Unterlagen | neuer § 17 mit E-MYS-81 `[ENT]`; § 5.5 mit E-MYS-82 `[ENT]`; Kopf Fassung 0.19; `docs/01` Fassung 0.10 mit der Zeile „Initiative lesen“ | § 4 und § 6–§ 16 bleiben inhaltlich unverändert; keine Datei außerhalb der Liste angefasst |
| Frühere Pakete bleiben | Gründen (MYS-06-22), Beitritt (MYS-06-21), Thema (MYS-06-20), Blockieren (MYS-06-19), „Bearbeiten“/„Löschen“ (MYS-06-18), „Ich mache mit“ (MYS-06-17) und Melden (MYS-06-16) funktionieren unverändert | die bestehenden Wege `POST /initiativen`, `…/mitglieder`, `abschliessen`, `weiterfuehren`, `ergebnis` behalten Weg, Codes und Felder |

**Ausgeschlossen:** kein Leitungswerkzeug, kein Ergebnis-Formular, keine Terminwahl, kein Kalender, kein
Gruppenraum, keine private Nachricht, keine Mitgliederliste oder -zahl, keine Titel-/Zieländerung, kein SignalR,
keine Echtzeit, keine Installation/PWA, kein RWI-Aufruf, keine Indexkarten-Änderung, kein neuer Schreibweg,
keine neue Tabelle, keine Schema-/Migrationsänderung, keine Umbenennung von Wegen oder Antwortfeldern, keine
Git-Befehle, keine fremden Server. Nur bei echt offener fachlicher Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort —
vor dem Lauf selbst setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"`
und genau diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 334 Prüffälle grün (von Hermes
reproduziert: 334 gesamt, 334 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests getrennt
melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-23**, danach Stopp.
