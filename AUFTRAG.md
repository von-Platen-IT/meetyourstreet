# Auftrag an Zoo Code

Kennung: MYS-06-12
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 12: A6 „Mein Konto" bauen (M02–M04 vollständig; A6) und die gebündelte Korrektur aus MYS-06-11

Rolle: Oberfläche. Teil 11 (MYS-06-11) ist abgenommen: A1 `/anmelden.html` meldet an, legt an,
bestätigt und setzt das Passwort über die **vorhandenen** Konto-Endpunkte, 308 Prüffälle grün (von
Hermes selbst reproduziert). Jetzt entsteht die Ansicht **A6 „Mein Konto"** als neue statische Seite
`/konto.html` mit `konto.js` — Anzeigename ändern, Wohnort wechseln, Ortszugehörigkeit bestätigen,
Erscheinungsbild, Sitzungen, Kontolöschung, Abmelden. Die Konto-Endpunkte sind **vorhanden**
(`src/Mys.Web/KontoEndpunkte.cs`, MYS-03-03) und werden **nicht** geändert. Dazu die eine gebündelte
Kleinkorrektur aus der Abnahme von MYS-06-11 (§ 6.4 Punkt 7).

Die fachlichen Festlegungen stehen in **neu E-MYS-63** in `docs/entscheidungen.md` — dort bereits
protokolliert, **nicht** ändern. Die Ansicht selbst ist in `uistructure.md` § 7 vollständig
beschrieben; § 7.5 nennt die Endpunkte und Feldnamen, § 7.7 die Zustände.

**Kein** weiteres Schreiben: **keine** Ansicht A5 „Fremder Ort", A7–A11, **kein** SignalR, **keine**
Echtzeit, **keine** Installation/PWA (M46 folgt in WP-06c), **keine** neue Tabelle, **keine** Schema-
oder Migrationsänderung, **keine** Änderung an bestehenden Endpunkten oder Antwortfeldern, **kein**
RWI-Aufruf, **keine** Änderung am RWI, **keine** Git-Befehle.

**Vorab — genau lesen:**

- `uistructure.md` § 2.3, § 2.4, § 3 (Zeile A6), § 6.2, § 6.4, § 7.1–§ 7.8, § 8, § 10, § 11.
- `docs/entscheidungen.md` E-MYS-06, E-MYS-56, E-MYS-62, **E-MYS-63**.
- `docs/01-mys-schnittstelle.md` § 2, Zeilen „Eigenes Konto lesen", „Anzeigename ändern", „Wohnort
  wechseln", „Ortszugehörigkeit bestätigen", „Sitzungen", „Abmelden", „Alle Sitzungen abmelden",
  „Konto löschen", „Ortssuche".
- `src/Mys.Web/KontoEndpunkte.cs` — die Anfrage- und Antwort-Datensätze (`AnzeigenameAnfrage`,
  `WohnortAnfrage`, `OrtsbestaetigungAnfrage`, `SitzungAntwort`, `EigenesKontoAntwort`) sowie
  `EigenesKontoAsync`, `AnzeigenameAendernAsync`, `WohnortAsync`, `OrtsbestaetigungAsync`,
  `SitzungenAsync`, `AbmeldungAsync`, `AlleAbmeldungAsync`, `KontoLoeschenAsync`; `src/Mys.Web/Sitzung.cs`
  (`SitzungFilter` → `401`).
- `src/Mys.Web/wwwroot/anmelden.html`, `anmelden.js` (Muster), `index.html`, `app.js` (Helfer unter
  `window.Mys`).
- `tests/Mys.Tests/OberflaecheTests.cs`.
- README § 7.2 M02–M04, § 6.2 (A6), § 3.6 (Adressregeln A1–A5), § 3.9 (private Antworten nicht
  zwischenspeichern), § 6.1 U0/U2/U3/U5/U7.

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**), nur in § 3, § 6, § 7 und § 10:
   - § 3 Zeile A6 um „(Detail in § 7)" ergänzen (wie bei A1 und A4).
   - § 6.2 Punkt 8: die Notiz „Solange A6 „Mein Konto" fehlt, steht „Abmelden" in A1 (E-MYS-62)" durch
     „„Abmelden" steht in A1 und in A6 „Mein Konto" (E-MYS-62, E-MYS-63)" ersetzen.
   - § 6.4 Punkt 7 (Zeile „Abmelden"): denselben Hinweis „steht in A1 und in A6 „Mein Konto"
     (E-MYS-62, E-MYS-63)" ergänzen (das ist die gebündelte Korrektur aus MYS-06-11).
   - § 6.2 Punkt 8 und § 6.4: A1 bietet im Zustand „Angemeldet als …" zusätzlich den bedienbaren
     Verweis „Mein Konto" auf `/konto.html`; der Knopf „Abmelden" bleibt.
   - § 7.5: die **ausgelieferten Feldnamen** der Anfragen ergänzen (`anzeigename`, `neueOrtId`, `weg`,
     `bestaetigungId`, `ortId`) und die Antwortfelder der Sitzungsliste nennen (`sitzungId`,
     `geraetKennung`, `erstelltAm`, `zuletztGesehenAm`, `gueltigBis`, `widerrufenAm`, `widerrufenGrund`);
     Kontolöschung als `DELETE /api/mys/v1/konto/konto` (`204` oder `404`).
   - § 7.7 bleibt **wie es ist** — die Seite zeigt den Platzhalter „Kontodaten werden geladen …" und den
     Knopf „Erneut versuchen"; passe stattdessen die Seite an.
   - § 10: UI-08 („Art der einfachen Bestätigung vor Kontolöschung") und UI-09 („Anzeige der
     Gerätekennung in der Sitzungsliste") auf `[ENT]` setzen mit Fundstelle `docs/entscheidungen.md`
     E-MYS-63 und dem Stand „bestätigt und gebaut"; UI-03, UI-05 und UI-06 bleiben unverändert.
2. `src/Mys.Web/wwwroot/konto.html` (neu) — Kopf wie A1/A2 (Rückweg zur Nachbarschaft, Ort aus dem
   gemerkten Ort bzw. `GET /api/mys/v1/konto`, Zustand mys/RWI, Hell/Dunkel; **kein** Ortsname im
   Quelltext); Bereiche nach § 7.2: Anzeigename (Feld + Knopf „Speichern"), Ort und Zugehörigkeit
   (aktueller Ort, „Ort wechseln" über die Ortssuche, Hinweis auf offene Ortsbestätigung + Knopf
   „Ortszugehörigkeit bestätigen"), Erscheinungsbild (Hell/Dunkel), Sitzungen (Liste mit Gerät, zuletzt
   gesehen, gültig bis; je Sitzung „Abmelden"; darunter „Alle Sitzungen abmelden"), Kontolöschung
   (deutliche Warnung, Feld für das Bestätigungswort „LÖSCHEN", Knopf „Konto endgültig löschen", nicht
   vorausgewählt), „Abmelden"; Zustand „Angemeldet als …"; Meldungen mit technischem Code klein darunter
   (M16); während eines Aufrufs Platzhalter „Kontodaten werden geladen …" und gesperrte Knöpfe; im
   Fehlerzustand Knopf „Erneut versuchen"; ohne gültige Sitzung führt der Weg zu A1; lädt `app.js` und
   `konto.js`.
3. `src/Mys.Web/wwwroot/konto.js` (neu) — nur `GET /konto`, `GET /konto/sitzungen`,
   `POST /konto/anzeigename`, `POST /konto/wohnort`, `POST /konto/ortsbestaetigung`,
   `POST /konto/abmeldung`, `POST /konto/abmeldung/alle`, `DELETE /konto/konto` und
   `GET /orte?land=DE&plz=` / `?land=DE&name=`; Anfragefeldnamen genau wie ausgeliefert
   (`anzeigename`, `neueOrtId`, `weg`, `bestaetigungId`, `ortId`); Nutzertexte **nicht** als
   Auszeichnung (U3: `x-text`/`x-model`, **kein** `innerHTML` mit Fremdtext); **kein** `http://`/`https://`
   außer dem eigenen Ursprung; keine Fachlogik im Browser (U2); die Erscheinungsbild-Wahl über
   `Mys.leseThema`/`Mys.speichereThema`; kein Passwort, kein Token im lokalen Speicher.
4. `src/Mys.Web/wwwroot/anmelden.html` — im Zustand „Angemeldet als …" den bedienbaren Verweis
   „Mein Konto" auf `/konto.html` ergänzen; der Knopf „Abmelden" bleibt, alles Übrige unverändert.
5. `src/Mys.Web/wwwroot/index.html` — im Kopf neben dem Verweis „Anmelden" (sichtbar nur ohne Sitzung)
   den Verweis „Mein Konto" auf `/konto.html` ergänzen, sichtbar nur **mit** Sitzung; sonst nichts.
6. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an den
   Aufräum-Blöcken der übrigen Testdateien): `/konto.html` und `/konto.js` in `EigenePfade` aufnehmen;
   `GET /konto.html` → `200` `text/html` mit „Mein Konto", „Anzeigename", „Ort wechseln", „Sitzungen",
   „Konto endgültig löschen" und „Abmelden"; `konto.js` trägt `/konto/anzeigename`, `/konto/wohnort`,
   `/konto/ortsbestaetigung`, `/konto/sitzungen` und weiterhin kein `http://`/`https://`;
   `anmelden.html` und `index.html` tragen den Verweis `/konto.html`; `GET /api/mys/v1/konto/sitzungen`
   ohne Sitzung → `401`; `DELETE /api/mys/v1/konto/konto` ohne Sitzung → `401`.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Seite ausgeliefert | `GET /konto.html` → `200` `text/html` mit „Mein Konto", Anzeigename-Feld, „Ort wechseln", Erscheinungsbild, Sitzungsliste, Löschwarnung und „Abmelden" | unbekannte Datei weiterhin `404`; kein zweiter Kontoweg aus A1 heraus |
| Verweise | `anmelden.html` und `index.html` tragen einen bedienbaren Verweis „Mein Konto" auf `/konto.html` | „Anmelden" auf A2 bleibt nur ohne Sitzung sichtbar; der Leerzustand „Schreib den ersten Aushang." bleibt Text |
| Nur die vorhandenen Wege | `konto.js` spricht ausschließlich `GET /konto`, `GET /konto/sitzungen`, `POST /konto/anzeigename`, `POST /konto/wohnort`, `POST /konto/ortsbestaetigung`, `POST /konto/abmeldung`, `POST /konto/abmeldung/alle`, `DELETE /konto/konto` und `GET /orte` an | kein weiterer Endpunkt, kein RWI-Aufruf, keine Änderung an `KontoEndpunkte.cs` oder an Antwortfeldern |
| Anzeigename | `POST /konto/anzeigename` → `204`, Feld geleert, Anzeige aktualisiert, Rückmeldung in einfacher Sprache | `400` (leerer Name) → Satz mit Code `400`; kein leerer Name gespeichert, kein Erfolgssatz bei Fehlschlag |
| Wohnort und Bestätigung | „Ort wechseln" über die Ortssuche (`land=DE`) → `POST /konto/wohnort` → `200`; offene Bestätigung sichtbar; „Ortszugehörigkeit bestätigen" → `POST /konto/ortsbestaetigung` → `204` | ohne gewählten Ort kein Absenden; `400` → Satz mit Code `400`; eine Bestätigung, die nicht zum Konto gehört, wird abgewiesen (kein Erfolg behauptet) |
| Sitzungen | `GET /konto/sitzungen` → Liste mit Gerät, zuletzt gesehen, gültig bis; je Sitzung „Abmelden" → `POST /konto/abmeldung` → `204`; „Alle Sitzungen abmelden" → `POST /konto/abmeldung/alle` → `204` | leere Liste → „Noch keine weiteren Sitzungen."; `401` → Weiterleitung zu A1, keine alten Daten; kein „zuletzt online" (U8) |
| Kontolöschung | Warnung sichtbar; Knopf erst nach Eingabe von „LÖSCHEN" bedienbar; `DELETE /konto/konto` → `204`, Cookie gelöscht, Rückkehr zu A1 | ohne Bestätigungswort ist der Knopf gesperrt und es wird nichts gesendet; `404` → Satz mit Code `404`; kein versehentliches Löschen |
| Erscheinungsbild | Wahl „Hell"/„Dunkel" wechselt das Thema und bleibt erhalten (U5) | keine zweite Farbwelt, kein Kontozwang, keine Anfrage an den Dienst dafür |
| Zustände der Seite | während eines Aufrufs Platzhalter „Kontodaten werden geladen …" und gesperrte Knöpfe; Fehler mit Satz, technischem Code klein darunter und Knopf „Erneut versuchen" | kein leerer Bildschirm, keine Ausnahme in der Konsole, kein Erfolgssatz bei Fehlschlag |
| Kein Zustand des Wirts | ausgelieferte Dateien ohne `http://`/`https://`, ohne Betreiberangabe, ohne Katalog-Ortsnamen, ohne `innerHTML` mit Nutzertext | `GET /api/mys/v1/meta`, `/konto`, `/beitraege` unverändert; keine neue Tabelle, keine Schemaänderung |
| Gebündelte Korrektur | `uistructure.md` § 6.4 Punkt 7 nennt „Abmelden" in A1 **und** in A6 „Mein Konto" (E-MYS-62, E-MYS-63); § 10 führt UI-08 und UI-09 auf `[ENT]` (E-MYS-63) | § 6.7 bleibt unverändert; § 7.7 bleibt wie es ist; UI-03, UI-05 und UI-06 bleiben `[VOR]` |

**Ausgeschlossen:** keine Ansicht A5, A7–A11, kein Anzeigename an fremden Konten, kein
Melden/Blockieren/Bearbeiten/Löschen von Beiträgen, keine Bereichsleiste, kein SignalR, keine Echtzeit,
keine Installation/PWA, keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md` oder `docs/wp-06-pruefprotokoll.md`, keine Git-Befehle, keine fremden Server.
Nur bei echt offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 308 Prüffälle grün (von Hermes
reproduziert: 308 gesamt, 308 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests
getrennt melden. Die Sichtprüfung im Browser (320–430 CSS-Pixel, Bildschirmtastatur, Hell/Dunkel) folgt
gesammelt in WP-06e (`plans/06-echtzeit-pwa.md`, T-06).
Bericht in `BERICHT.md` mit Kennung **MYS-06-12**, danach Stopp.
