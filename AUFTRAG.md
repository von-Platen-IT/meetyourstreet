# Auftrag an Zoo Code

Kennung: MYS-06-14
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 14: A8 „Gespräche" bauen (M23, M27; A8) und die gebündelte Nachbesserung aus MYS-06-13

Rolle: Schnittstelle (Web) und Oberfläche. Teil 13 (MYS-06-13) ist geprüft und im Übrigen übernommen:
der neue Weg `DELETE /api/mys/v1/konto/sitzungen/{sitzungId}` ist gebaut, `konto.js` nutzt ihn,
`uistructure.md` § 7.5 trägt den Nachtrag mit `[ENT]`, 310 Prüffälle grün (von Hermes selbst
reproduziert: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler, `dotnet test --solution Mys.slnx` 310
gesamt, 310 erfolgreich, 0 übersprungen). **Ein Mangel bleibt:** die Abnahmetabelle verlangt zu jedem
Fall Beispiel **und** Gegenbeispiel mit echter Sitzung (eigene Sitzung → `204` mit Cookie-Löschung und
folgendem `GET /konto` → `401`; Sitzung eines zweiten Geräts desselben Kontos → `204`, eigene Sitzung
bleibt gültig; Sitzung eines fremden Kontos → `404` und unverändert; dieselbe Sitzung zweimal → `404`).
Der Bericht nennt diese vier Fälle selbst als „noch nicht geprüft"; umgesetzt sind nur der `401`-Fall
ohne Sitzung und der Inhalt von `konto.js`. Sie werden hier als **eigener Prüffall** nachgeholt
(Punkt 9 unten).

Die Entscheidungen für A8 stehen in **E-MYS-65** in `docs/entscheidungen.md` — dort bereits
protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: keine Ansicht A5, A7, A9–A11, kein SignalR, keine Echtzeit, keine
Installation/PWA, keine neue Tabelle, keine Schema- oder Migrationsänderung, keine Umbenennung
bestehender Endpunkte oder Antwortfelder, kein RWI-Aufruf, keine Änderung am RWI, keine Git-Befehle,
keine fremden Server. **Kein Gruppenraum** (M33 gehört zu A10). In A3 bleiben „Ich mache mit",
„Beitritt", „Melden"/„Blockieren", „Danke" und „Bearbeiten"/„Löschen" unverändert sichtbar-abgeschaltet
mit dem Zusatz „folgt"; ihre Pakete kommen später.

**Vorab — genau lesen:**

- `uistructure.md` § 2.1 (Bereich „Gespräche"), § 2.3 (sichtbarer Empfängerkreis), § 2.4 (Gast/Nachbar),
  § 3 (Zeile A8), § 5.4 (Zeilen 3 und 5 und der Absatz darunter), § 5.5, § 8 (gemeinsame Zustände),
  § 10, § 12 (Muster für einen Detailabschnitt).
- `docs/entscheidungen.md` E-MYS-27, E-MYS-28, **E-MYS-65**; `docs/01-mys-schnittstelle.md` § 2
  (Zeilen „Kontakt anfragen" bis „Gespräch beenden").
- `datastructure.md` § 37 (`kontaktanfrage`), § 38 (`gespraech`, `gespraech_teilnehmer`),
  § 39 (`nachricht`).
- `src/Mys.Web/KontaktEndpunkte.cs` (ganz), `src/Mys.Data/KontaktanfrageRepository.cs`
  (`LesenAsync`, `EigeneOffeneAsync`), `GespraechRepository.cs` (`EigeneAktiveAsync`, `LesenAsync`),
  `NachrichtRepository.cs`, `BeitragRepository.LesenAsync`, `KontoRepository.LadenAsync`.
- `src/Mys.Web/wwwroot/beitrag.html` (Aktionszeile, derzeit Zeilen 120–135), `beitrag.js`, `app.js`
  (Helfer unter `window.Mys`), `index.html` (Bereichsleiste), `konto.js` (Muster für Zustände,
  Fehlertext mit technischem Code, `crypto.randomUUID()` mit Rückfall).
- `tests/Mys.Tests/OberflaecheTests.cs` (`EigenePfade`), `tests/Mys.Tests/KontaktEndpunktTests.cs`
  (`RegistriereUndMeldeAnAsync`, `KontaktanfrageStellenAsync`, `GespraechStartenAsync`),
  `tests/Mys.Tests/KontoEndpunkteTests.cs` (`RegistriereUeberEndpunktAsync`, `MeldeAnAsync`,
  `MitCookie`, `AbmeldenEinerSitzungLaesstAndereGueltig`).

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**), ohne Umnummerierung von § 4–12:
   a. § 3: Zeile A8 erhält „(Detail in § 13)".
   b. Neuer Abschnitt **§ 13 „A8 Gespräche — Detail"** mit § 13.1–13.8 nach dem Muster von § 12:
      Zweck und Zugriff (Gast: kein Zugriff, kein Zwang zu Konto oder Installation beim Lesen
      öffentlicher Aushänge; Nachbar mit bestätigter Ortszugehörigkeit: eigene Anfragen und Gespräche;
      ein bekannter Verweis öffnet kein fremdes Gespräch, M27); Skizze für 320–430 CSS-Pixel (Kopf
      „Gespräche" mit Ort, Zustand und Rückweg zur Nachbarschaft; Bereich **Anfragen** — eingehende
      offene Anfragen mit Anzeigename des Absenders, Bezug als bedienbarer Verweis auf
      `/beitrag.html?id=<beitrag_id>`, Zeitpunkt, Knöpfe „Annehmen" und „Ablehnen"; ausgehende offene
      Anfragen mit Anzeigename des Empfängers und Knopf „Zurückziehen"; kein Textfeld in der Anfrage,
      M23; Bereich **Gespräche** — eigene aktive Gespräche mit Anzeigename des Gegenübers, Zeitpunkt
      und letzter Sequenz, Knopf „Öffnen"; geöffnetes Gespräch mit chronologischem Verlauf,
      Eingabefeld und Knopf „Senden", „Gespräch beenden" und „Löschen" an der eigenen Nachricht);
      Unterschiede am Rechner (zweispaltig: links Anfragen und Gespräche, rechts der Verlauf);
      Reihenfolge und Aktionen; Datenbindungen (genaue Wege und Antwortfelder, einschließlich
      `gegenueberAnzeigename` und des abgeleiteten Empfängers); Rechte und Sichtbarkeit (nur eigene
      Anfragen und Gespräche, keine fremde Kennung, keine Lesebestätigung, kein „schreibt gerade",
      kein „zuletzt online", U8/M19); Zustände (leer, lädt, Fehler, gefüllt; `401` → A1; `403`
      `nicht_bestaetigt` → Hinweis „Zum Schreiben brauchst du ein Konto mit bestätigtem Ort.");
      Tastatur, Fokus, Kontrast, Sichtbarkeit.
   c. § 5.4: Zeile 3 und Zeile 5 werden auf die gebauten Wege umgestellt; der Absatz darunter nennt als
      bedienbar „Antworten" (2), „Ich helfe" (3, **nur** bei Art „Gesuch"), „Privater Kontakt" (5) und
      „Weiterempfehlen" (6) und führt „Ich mache mit" (3), „Beitritt" (4), „Danke" (7),
      „Melden"/„Blockieren" (8) sowie „Bearbeiten"/„Löschen" (9) weiter als sichtbar-abgeschaltet mit
      „folgt".
   d. § 2.1: der Einstieg „Gespräche" nennt den bedienbaren Weg `/gespraeche.html`.
2. `docs/01-mys-schnittstelle.md` — **Nachtrag** § 2, nur diese Stellen: in der Zeile „Kontakt
   anfragen" ergänzen, dass `anKontoId` fehlen darf, wenn `bezugBeitragId` gesetzt ist — dann ist der
   Empfänger der Verfasser dieses Beitrags (eigener Beitrag → `400`); in den Zeilen „Eigene
   Kontaktanfragen" und „Eigene Gespräche" ergänzen, dass die Antwort zusätzlich
   `gegenueberAnzeigename` trägt (Anzeigename der anderen Seite, `null`, wenn nicht ermittelbar).
   Kein neuer Endpunkt, kein Feld umbenannt, keine weiteren Zeilen.
3. `src/Mys.Web/KontaktEndpunkte.cs` — **ergänzen**, nichts umbenennen, keinen bestehenden Weg
   entfernen:
   a. In `AnfragenAsync`: fehlt `anKontoId` (leer) und ist `bezugBeitragId` gesetzt, ermittelt der
      Dienst den Empfänger aus `BeitragRepository.LesenAsync(bezugBeitragId)` → `VerfasserKontoId`;
      fehlt der Beitrag oder sein Verfasser → `404` `konto_nicht_gefunden` mit dem vorhandenen Text
      „Das Empfaenger-Konto besteht nicht."; ist der Verfasser der Aufrufer selbst → `400` `eingabe`
      mit dem Satz „Zu einem eigenen Aushang ist keine Kontaktanfrage noetig." Alle übrigen Fälle
      (`201`, `403` bei Sperre, `403` `nicht_bestaetigt`, `404`) bleiben unverändert; ein `hinweis`
      wird nicht entgegengenommen und nicht gesendet.
   b. `KontaktanfrageEintragAntwort` und `GespraechAntwort` erhalten **zusätzlich** das Feld
      `GegenueberAnzeigename` (JSON-Name `gegenueberAnzeigename`, `string?`). Gefüllt in
      `EigeneAnfragenAsync` (die jeweils andere Seite von `von_konto_id`/`an_konto_id`) und in
      `EigeneGespraecheAsync` (`kontaktanfrage_id` → `KontaktanfrageRepository.LesenAsync` → andere
      Seite → `KontoRepository.LadenAsync` → `Anzeigename`); `null`, wenn nicht ermittelbar. **Keine**
      Konto-Kennung der anderen Seite wird ausgeliefert (V4). Kein zweiter Endpunkt, kein zweiter Weg.
4. `src/Mys.Web/wwwroot/gespraeche.html` (**neu**) und `gespraeche.js` (**neu**) — die Ansicht A8 nach
   `uistructure.md` § 13: Kopf „Gespräche" mit Ort, Zustand und Rückweg zur Nachbarschaft (`/`);
   Bereich „Anfragen" (eingehend: Anzeigename, Bezug als Verweis auf `/beitrag.html?id=…`, Zeitpunkt,
   „Annehmen"/„Ablehnen"; ausgehend: „Zurückziehen"; **kein** Textfeld, kein freier Text — M23);
   Bereich „Gespräche" (eigene aktive Gespräche, „Öffnen"); geöffnetes Gespräch mit chronologischem
   Verlauf (Anzeigename, Zeit, Text; gelöschte Nachricht als neutraler Platzhalter ohne Text
   „Diese Nachricht wurde gelöscht."; bearbeitete Nachricht gekennzeichnet) und Eingabefeld
   (10–2.000 Zeichen) mit sichtbarem Empfängerkreis „Nur für dich und <Anzeigename>" (§ 2.3), Knopf
   „Senden" mit `idempotenz_schluessel` je Sendeversuch (`crypto.randomUUID()`, Rückfall über
   `crypto.getRandomValues`; derselbe Schlüssel bleibt **nur** im Netzfehler-Zweig, sonst wird er
   verworfen; **nie** im `localStorage`), „Gespräch beenden", „Löschen" an der eigenen Nachricht.
   Zustände leer/lädt/Fehler/gefüllt; jeder Fehler als Satz in einfacher Sprache mit technischem Code
   klein darunter (M16); `401` → Weiterleitung nach A1; `403` `nicht_bestaetigt` → Hinweis „Zum
   Schreiben brauchst du ein Konto mit bestätigtem Ort."; kein `innerHTML` mit Fremdtext, kein
   `http://`/`https://`, keine Lesebestätigung, kein „schreibt gerade", kein „zuletzt online" (U8,
   M19); Helfer aus `app.js` (`window.Mys`) benutzen, nicht doppelt schreiben.
5. `src/Mys.Web/wwwroot/beitrag.html` — in der Aktionszeile genau **einen** der beiden abgeschalteten
   Knöpfe bedienbar machen: bei Art „Gesuch" „Ich helfe", bei allen anderen Arten „Privater Kontakt";
   der jeweils andere wird **nicht** gezeigt. Der Knopf sendet `POST /api/mys/v1/kontaktanfragen` mit
   `bezugBeitragId` (die geladene `beitrag_id`) und **ohne** `anKontoId` und ohne Text; `201` → Satz
   „Deine Anfrage ist unterwegs." mit bedienbarem Verweis auf `/gespraeche.html`; `400`, `403`, `404`,
   `409` über `Mys.fehlerAus` mit technischem Code klein darunter; `401` → A1. Ohne Konto mit
   bestätigter Ortszugehörigkeit bleibt der Knopf abgeschaltet mit „Zum Kontakt brauchst du ein Konto
   mit bestätigtem Ort." (M03, M27). Alle übrigen Aktionen der Zeile bleiben unverändert.
6. `src/Mys.Web/wwwroot/index.html` — in der Bereichsleiste ein bedienbarer Verweis „Gespräche" auf
   `/gespraeche.html`, nur mit Sitzung sichtbar (`x-show="konto"`). Sonst nichts.
7. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an
   den Aufräum-Blöcken der übrigen Testdateien; geprüft: derzeit 38 Dateien mit `DROP TABLE`-Blöcken):
   `gespraeche.html` und `gespraeche.js` in `EigenePfade` aufnehmen (damit greifen die beiden
   bestehenden Sammelprüfungen); ein Prüffall
   „GespraechsseiteWirdAusgeliefertUndKontaktWegeOhneSitzung": `GET /gespraeche.html` → `200`
   `text/html`, trägt „Anfragen" und „Gespräche"; `gespraeche.js` trägt `/kontaktanfragen` und
   `/gespraeche/`; `POST /api/mys/v1/kontaktanfragen`, `GET /api/mys/v1/kontaktanfragen`,
   `GET /api/mys/v1/gespraeche` und `GET /api/mys/v1/gespraeche/<beliebige Guid>/nachrichten` ohne
   Sitzung → `401`; `index.html` trägt `/gespraeche.html`; `beitrag.html` trägt „Ich helfe" **ohne**
   `disabled`. Die vorhandenen 310 Prüffälle bleiben grün.
8. `tests/Mys.Tests/KontaktEndpunktTests.cs` — **erweitern**: ein Prüffall
   „KontaktanfrageNurMitBezugUndAnzeigeDesGegenuebers": Anfrage mit `bezugBeitragId` und **ohne**
   `anKontoId` → `201`; die Anfrage erscheint beim Empfänger in `GET /kontaktanfragen` mit
   `gegenueberAnzeigename` des Absenders und beim Absender mit `gegenueberAnzeigename` des Empfängers;
   Gegenproben: derselbe Aufruf auf einen **eigenen** Aushang → `400` und keine zweite Anfrage; ein
   unbekannter `bezugBeitragId` → `404`; nach „annehmen" trägt `GET /gespraeche` ebenfalls
   `gegenueberAnzeigename`. Die vorhandenen Prüffälle bleiben grün.
9. `tests/Mys.Tests/KontoEndpunkteTests.cs` — **erweitern** (Nachbesserung aus MYS-06-13; Muster
   `RegistriereUeberEndpunktAsync`, `MeldeAnAsync(geraet: …)`, `MitCookie`,
   `AbmeldenEinerSitzungLaesstAndereGueltig`): ein Prüffall
   „SitzungAbmeldenJeGeraetUeberEndpunkt" mit vier Fällen: (a) `DELETE /api/mys/v1/konto/sitzungen/
   {eigene Sitzung}` → `204`, danach `GET /api/mys/v1/konto` mit demselben Cookie → `401` und die
   Sitzungszeile ist widerrufen (`widerrufen_am IS NOT NULL`, Grund `abgemeldet`); (b) dieselbe
   Kennung ein zweites Mal → `404` (kein `500`); (c) `DELETE …/{Kennung des zweiten Geräts desselben
   Kontos}` → `204`, das zweite Gerät ist `401`, das erste bleibt `200`; (d) `DELETE …/{Kennung einer
   Sitzung eines fremden Kontos}` → `404`, die fremde Sitzung bleibt offen. Die vorhandenen Prüffälle
   bleiben grün.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Anfrage aus A3 | „Ich helfe" auf einem fremden Gesuch → `POST /kontaktanfragen` mit `bezugBeitragId`, ohne `anKontoId` und ohne Text → `201`; der Empfänger sieht die offene Anfrage mit Anzeigename und Bezug | derselbe Aufruf auf einen **eigenen** Aushang → `400`, keine Anfrage; ein `hinweis` wird nirgends gesendet |
| Annehmen/Ablehnen | Empfänger nimmt an → `200` mit `gespraechId`, das Gespräch erscheint in `GET /gespraeche` mit `gegenueberAnzeigename`; beide können schreiben | Ablehnen erzeugt **kein** Gespräch; ein Nicht-Empfänger → `403`; eine unbekannte Kennung → `404`; kein freier Text vor der Annahme (M23) |
| Nachricht | Senden mit `idempotenz_schluessel` → `201` mit `sequenz`; gleicher Schlüssel und gleicher Inhalt → dieselbe Nachricht; Löschen der eigenen Nachricht → `204`, Platzhalter ohne Text, Sequenz bleibt | abweichender Inhalt zum selben Schlüssel → `409`; fremde Nachricht löschen → `403`; bekannter Verweis auf ein fremdes Gespräch → `403`/`404` (M27) |
| Oberfläche | `/gespraeche.html` wird ausgeliefert und trägt Anfragen, Gespräche, Verlauf und Eingabefeld; Empfängerkreis steht vor dem Senden sichtbar da | kein `innerHTML`, kein `http://`/`https://`, kein Passwort und kein Token im lokalen Speicher, keine Lesebestätigung, kein „zuletzt online" (U8, M19) |
| Sitzungen (Nachbesserung) | die vier Fälle aus Punkt 9 sind echte Prüffälle mit Sitzung und grün | die vorhandenen Prüffälle aus MYS-06-12/06-13 bleiben unverändert und grün |
| Unterlagen | § 13 und der Nachtrag in § 5.4 tragen `[ENT]` (E-MYS-65); § 2 der Schnittstellendatei nennt `gegenueberAnzeigename` und den abgeleiteten Empfänger | § 7.2, § 7.4, § 7.5, § 7.7 und § 10 bleiben unverändert; kein Endpunkt und kein Antwortfeld umbenannt |

**Ausgeschlossen:** keine Ansicht A5, A7, A9–A11, kein Gruppenraum, kein SignalR, keine Echtzeit,
keine Installation/PWA, keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md` oder `docs/wp-06-pruefprotokoll.md`, keine neue Tabelle, keine Schema- oder
Migrationsänderung, keine Umbenennung von Endpunkten oder Antwortfeldern, kein RWI-Aufruf, keine
Git-Befehle, keine fremden Server. Nur bei echt offener fachlicher Frage selbst entscheiden und in
`docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 310 Prüffälle grün (von Hermes
reproduziert: 310 gesamt, 310 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests
getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-14**, danach Stopp.
