# Auftrag an Zoo Code

Kennung: MYS-13-06
Freigabe: BEREIT
Auto-Weiter: JA

## WP-13-06 · Gruppen (anlegen, Namen, Rechte, Gruppentreffpunkt, Mitglieder)

Rolle: **Code (Dienst, Oberfläche, Prüfungen, Doku).** Keine Änderung an `~/webprojects/rwi`; kein
RWI-Auftrag nötig (`mitglied_von` steht im Katalog 2.5 als Art 15, `verbindungen` kommt im
Knotenabruf). **Zwei neue Tabellen** (`gruppe`, `gruppe_mitglied`) und **eine neue Spalte**
(`beitrag.gruppe_id`) — keine weitere. Kein neues NuGet-Paket, keine Bibliothek, keine KI, keine
Karten, kein Push-Versand.
Keine Rückfrage an den Betreiber; wo der Auftrag eine Lücke lässt, selbst entscheiden und im Bericht
als `[ENT]` mit Begründung nennen.
Grundlage: `uistructure.md` § 23 / A16, `datastructure.md` § 59.4, E-MYS-185, Bernds Papier
„Sichtbarkeit der Beiträge“ (Abschnitt „Nichtöffentliche Nachrichten“).

**Ausgangslage (belegt, nicht neu zu bauen):** `beitrag` hat `treffpunktart`, `kreis`, `ort_id`,
`elternbeitrag_id`, `zustand`; `POST /api/mys/v1/beitraege` legt Beiträge an (Indexierung, RWI,
Idempotenz); `GET /api/mys/v1/beitraege` bedient A2/A14 (`ordnung=neu|relevanz`, `art`, `von`,
`bis`, `limit`, Keyset, `hatMehr`); `ort.html`/`ort.js` ist der Ortstreffpunkt (A14). **Es gibt
keine Tabelle `gruppe`, keine Gruppenendpunkte, keine Seite A16** (`grep -rn "gruppe"
src/Mys.Data src/Mys.Web | grep -iv "art = 'gruppe'\|initiative"` → nur das alte
Initiative-Gespräch `gespraech.art = 'gruppe'`, das bleibt unberührt).

## Teil A · Datenstruktur

1. **`gruppe`** in `db/mys-schema.sql` (neuer Abschnitt im 13-02-Teil, mit `IF NOT EXISTS`):
   `gruppe_id uuid PRIMARY KEY DEFAULT uuidv7()`, `name text NOT NULL` (Prüfung im Dienst: 3–80
   Zeichen, keine reinen Leerzeichen), `name_norm text NOT NULL`, `sichtbarkeit text NOT NULL CHECK
   (sichtbarkeit IN ('oeffentlich_kommentierbar','oeffentlich_lesbar','privat'))`,
   `ersteller_konto_id uuid NOT NULL REFERENCES konto(konto_id)`, `ort_id uuid NOT NULL REFERENCES
   ort(ort_id)`, `angelegt_am timestamptz NOT NULL`, `geloescht_am timestamptz NULL`.
   Teilindex **`ux_gruppe_name_norm`** `UNIQUE (name_norm) WHERE sichtbarkeit <> 'privat' AND
   geloescht_am IS NULL` (E-MYS-185), Index `ix_gruppe_ort` auf `(ort_id)`.
   `name_norm` = `lower(trim(name))` mit zusammengezogenen Leerzeichen (Umlaute bleiben, wie sie
   sind) — dieselbe Regel im Dienst, nicht in der Datenbank.
2. **`gruppe_mitglied`**: `gruppe_id uuid NOT NULL REFERENCES gruppe(gruppe_id) ON DELETE CASCADE`,
   `konto_id uuid NOT NULL REFERENCES konto(konto_id) ON DELETE CASCADE`, `rolle text NOT NULL
   CHECK (rolle IN ('ersteller','moderator','mitglied'))`, `beitritt_am timestamptz NOT NULL`,
   `PRIMARY KEY (gruppe_id, konto_id)`.
3. **`beitrag.gruppe_id uuid NULL REFERENCES gruppe(gruppe_id)`** per `ALTER TABLE beitrag ADD COLUMN
   IF NOT EXISTS`, dazu `CREATE INDEX IF NOT EXISTS ix_beitrag_gruppe ON beitrag (gruppe_id) WHERE
   gruppe_id IS NOT NULL`. Ein Beitrag mit `gruppe_id` gehört zum Gruppentreffpunkt; er erscheint
   **nicht** auf A2 und A14 (die Abfragen dort um `gruppe_id IS NULL` ergänzen).
4. **Aufräum-Blöcke:** beide neuen Tabellen in **jede** der 60 Prüfdateien mit Aufräum-Block
   (`grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` = 60), Reihenfolge:
   `beitrag` vor `gruppe` löschen (`gruppe_mitglied` zuerst, dann `gruppe`) — sonst scheitert der
   nächste Lauf am Fremdverweis. `TreffpunkteRwiTests` mitziehen, wenn es die Liste dort braucht.

## Teil B · Dienst (Endpunkte)

5. **`POST /api/mys/v1/gruppen`** (angemeldet, Konto `aktiv`, Ort bestätigt): Rumpf
   `{ name, sichtbarkeit, ortId? }`; `ortId` fehlt ⇒ Ort des Kontos. Der Ersteller wird sofort
   Mitglied mit `rolle = 'ersteller'`. Antwort `201` mit `gruppeId`, `name`, `sichtbarkeit`,
   `ortId`, `mitgliederzahl: 1`, `mitglied: true`. Fehler: `400` `eingabe` (Name leer/zu kurz/zu
   lang, unbekannte `sichtbarkeit`, `ortId` unbekannt), `409` `konflikt` bei gleichem `name_norm`
   einer bestehenden **öffentlichen** Gruppe mit dem Satz „Eine öffentliche Gruppe mit diesem Namen
   gibt es schon. Bitte wähle einen anderen Namen.“, `403` ohne bestätigten Ort.
6. **`GET /api/mys/v1/gruppen?ort_id=…`** (auch ohne Sitzung lesbar): öffentliche Gruppen des Ortes
   plus **alle** Gruppen, in denen der Anrufer Mitglied ist; Felder `gruppeId`, `name`,
   `sichtbarkeit`, `ortId`, `mitgliederzahl`, `mitglied`. Private Gruppen Fremder erscheinen nicht.
7. **`GET /api/mys/v1/gruppen/{gruppeId}`**: Kopf wie oben; privat und kein Mitglied ⇒ `404`
   (nicht `403` — kein Verrat der Existenz).
8. **`GET /api/mys/v1/gruppen/{gruppeId}/beitraege`**: veröffentlichte Beiträge der Gruppe,
   **dieselbe Zeilenform und derselbe Keyset-Weg** wie `GET /api/mys/v1/beitraege?ordnung=neu`
   (`vor_veroeffentlicht_am`/`vor_beitrag_id`, `limit` 1–50), Ausblendung/Sperre wie dort. Rechte:
   privat ⇒ nur Mitglieder (`404` sonst), öffentlich ⇒ jeder.
9. **`POST /api/mys/v1/gruppen/{gruppeId}/beitritt`** (angemeldet): öffentliche Gruppe ⇒ `201`
   (neu) bzw. `200` (schon Mitglied), `rolle = 'mitglied'`; private Gruppe ⇒ `403` mit dem Satz
   „Diese Gruppe ist privat. Die Mitglieder werden vom Ersteller aufgenommen.“; unbekannt/`404`.
10. **`DELETE /api/mys/v1/gruppen/{gruppeId}/beitritt`**: `204`, kein Mitglied ⇒ `404`; der
    Ersteller kann nicht austreten (⇒ `409` mit „Der Ersteller kann die Gruppe nicht verlassen.
    Lösche die Gruppe, wenn sie nicht mehr gebraucht wird.“).
11. **`GET /api/mys/v1/gruppen/{gruppeId}/mitglieder`**: privat ⇒ nur Mitglieder (`404` sonst);
    Felder `kontoId`, `anzeigename`, `rolle`, `beitrittAm` — **keine** E-Mail, keine Ortsangabe.
12. **`POST /api/mys/v1/gruppen/{gruppeId}/mitglieder`** `{ kontoId }` und
    **`DELETE /api/mys/v1/gruppen/{gruppeId}/mitglieder/{kontoId}`**: nur Ersteller oder Moderator
    (`403` sonst); der Ersteller ist unentfernbar (`409`). Aufnehmen in eine öffentliche Gruppe ist
    erlaubt und wirkt wie ein Beitritt (`201`/`200`).
13. **Beitrag in einer Gruppe:** `POST /api/mys/v1/beitraege` bekommt das **optionale** Feld
    `gruppeId`. Schreibrecht: `oeffentlich_kommentierbar` ⇒ jedes Konto mit bestätigtem Ort;
    `oeffentlich_lesbar` und `privat` ⇒ nur Mitglieder (`403`). Ein Gruppenbeitrag trägt
    `ort_id` der Gruppe, wird wie jeder Beitrag indexiert (RWI-Vertrag unverändert), erscheint aber
    nur im Gruppentreffpunkt. `kreis`/`treffpunktart` bleiben unverändert gespeichert und werden für
    Gruppenbeiträge nicht ausgewertet.
14. **A2 und A14 unverändert** außer der Ausblendung `beitrag.gruppe_id IS NULL`; die
    Relevanzsortierung, Filter und Suche aus `13-05` bleiben, wie sie sind.

## Teil C · RWI (nur Verhältnisse, keine Inhalte)

15. **Mitgliedschaft als geschlossenes Verhältnis `mitglied_von`** (Art 15 im Katalog 2.5):
    Träger = Konto-Knoten `KnotenKennung.Konto(kontoId)`, Mitglied = Gruppen-Knoten
    `mys|gruppe:<gruppe_id>` (neu in `KnotenKennung`), `rolle = 'mitglied'`, Bezeichnung
    „Mitglied von“. Anlegen beim Beitritt/Aufnehmen, austragen beim Verlassen/Entfernen — über
    `NachholenAsync` wie `verfasser`/`standort_von` (nicht über einen zweiten Schreibweg), mit
    Eintrag in `rwi_knoten_nachhol` bei RWI-Ausfall. Der Gruppen-Knoten ist `geschlossen`
    (E-MYS-178); **keine** Inhalte, keine Namen, keine Mitgliederzahlen hinaus.
16. **RWI-Ausfall ist unschädlich:** Beitritt und Beiträge werden bestätigt, die Nachhol-Liste holt
    das Verhältnis nach; die Oberfläche meldet keinen RWI-Fehler.

## Teil D · Oberfläche A16 (`gruppen.html`/`gruppen.js` und `gruppe.html`/`gruppe.js`)

17. **`gruppen.html`**: „Gruppen an diesem Ort“ (öffentliche Gruppen mit Name, Mitgliederzahl,
    Knopf „Öffnen“), „Meine Gruppen“ (alle eigenen), Formular „Gruppe anlegen“ mit „Name“,
    „Sichtbarkeit“ (Auswahl: „Öffentlich, jede Nachbarin und jeder Nachbar kann mitschreiben“ /
    „Öffentlich, nur Mitglieder schreiben“ / „Privat, nur Mitglieder sehen die Gruppe“), Knopf
    „Gruppe anlegen“; Fehlertexte aus Teil B wörtlich, Namenskonflikt am Feld.
18. **`gruppe.html`**: Kopf mit Name, Sichtbarkeitssatz, Mitgliederzahl, Knopf „Beitreten“ bzw.
    „Verlassen“ (je nach eigener Mitgliedschaft), Knopf „Beitrag schreiben“
    (`schreiben.html?gruppe=<gruppeId>`), Liste der Gruppenbeiträge in der Zeilendarstellung von A14,
    Bereich „Mitglieder“ (Anzeigename, Rolle). Leer: „Noch keine Beiträge in dieser Gruppe.“ Gast:
    öffentliche Gruppe lesbar, kein Beitreten (Knopf ausgeblendet, Satz „Zum Beitreten bitte
    anmelden.“). Private Gruppe ohne Mitgliedschaft: „Diese Gruppe ist privat.“
19. **`ort.html`**: zusätzlicher Abschnitt „Gruppen an diesem Ort“ mit den öffentlichen Gruppen des
    Ortes und Verweis auf `gruppen.html` („Alle Gruppen“). Keine Änderung an der Beitragsliste.
20. **`schreiben.html`/`schreiben.js`**: `?gruppe=<id>` zeigt im Kopf „Beitrag in der Gruppe
    ‚<Name>‘“ und sendet `gruppeId` mit; alle anderen Wege bleiben unverändert.
21. **Bereichsleiste, `sw.js`:** Eintrag „Gruppen“ in der Bereichsleiste (`index.html`), `FASSUNG`
    auf `v30` erhöhen, neue Seiten und Skripte in die Positivliste der Ablage.

## Teil E · Doku und Prüfungen

22. **Doku fortschreiben:** `datastructure.md` § 59.4 (Spalten, Teilindex, `beitrag.gruppe_id`,
    „Gebaut mit `MYS-13-06`“), `uistructure.md` § 23 / A16 (ohne `[VOR]`, „Umgesetzt in
    `MYS-13-06`“, Fassung erhöhen), `docs/01-mys-schnittstelle.md` (acht Endpunkte aus Teil B mit
    Codes), `README.md` (Fassung, Gruppenabsatz, Wortwahl „Gruppentreffpunkt“).
23. **Prüfungen:** neue `tests/Mys.Tests/GruppenTests.cs` mit mindestens: Anlegen (201, Ersteller
    Mitglied), doppelter öffentlicher Name (409), gleicher Name privat erlaubt, privat für Fremde
    unsichtbar (404 in Liste und Kopf), Beitreten/Verlassen, Ersteller kann nicht austreten (409),
    Schreibrecht je Sichtbarkeit (403-Fall), Gruppenbeitrag erscheint **nicht** in
    `GET /api/mys/v1/beitraege` und nicht in der Suche, `mitglied_von` als Verhältnis (mit
    RWI-Attrappe, wie in `RwiVerhaeltnisTests.cs`), RWI-Ausfall ⇒ Beitritt trotzdem 201 und
    Nachhol-Zeile. Eine Oberflächenprüfung in `OberflaecheTests.cs` (Seiten ausgeliefert, `v30`).
24. **Abnahme im Bericht:** `dotnet build Mys.slnx -c Release` (0 Warnungen, 0 Fehler), voller
    Prüflauf gegen eine **frische eigene** Prüfdatenbank (Port 5435, Passwort per `ALTER USER` aus
    `~/.mys-db-pw`, **kein** `DROP DATABASE`) mit Gesamtzahl vorher/nachher, Zahl der Aufräum-Blöcke
    (60, beide neuen Tabellen in jeder), `~/webprojects/rwi` unberührt (`git status --short` leer),
    geänderte Dateien und Belegzeilen mit Zeilennummer.
