# Auftrag an Zoo Code

Kennung: MYS-12-09
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-09 · Vertrag schließen: die drei offenen Zeilen in `datastructure.md` § 52 gegen das wirkliche Schema prüfen

Rolle: **reine Doku.** Grundlage: **E-MYS-140** (Vollständigkeitsregel), **E-MYS-141** (RWI führt nur
Beziehungen), **E-MYS-151**, **E-MYS-153** (Entscheidung, von Hermes bereits in `docs/entscheidungen.md`
geschrieben — **diese Datei ist nicht Teil des Pakets und bleibt unberührt**).

**Kein Programmcode, keine Prüfdatei, keine Änderung an `sw.js`, `db/mys-schema.sql`, am Dienst oder an
der Oberfläche.** Kein Build nötig (nichts Kompiliertes ändert sich); der Bericht belegt die Änderungen
per `grep` und Zeilenangabe.

**Warum:** § 52 verspricht in drei Zeilen Verhältnisse, die das gebaute Schema nicht hergibt. Doppelte
Wahrheit im Vertrag ist laut E-MYS-144 ausdrücklich zu vermeiden.

### 0. Befund (im Bericht bestätigen — nachprüfen, nicht neu erfinden)

1. `termin.beitrag_id` ist `NOT NULL UNIQUE` (`db/mys-schema.sql` Z. 573): ein Termin **ist** sein
   öffentlicher Beitrag; „Termin→Aushang" wäre ein Verweis auf sich selbst.
2. `hilfegesuch.beitrag_id` ist `NOT NULL UNIQUE` (Z. 534): dasselbe.
3. `initiative.ursprung_beitrag_id` ist `NOT NULL UNIQUE` (Z. 363), und der Dienst liest die Initiative
   über genau diese Spalte (`src/Mys.Data/InitiativeRepository.cs` Z. 103:
   `SELECT * FROM initiative WHERE ursprung_beitrag_id = @Id`) — die Initiative **ist** ihr
   Ursprungsbeitrag; „Initiative→Ursprung" hat keinen zweiten Knoten.
4. `initiative_mitglied.konto_id` (Z. 383) und `zusage.konto_id` (Z. 555) sind personenbezogen — E30
   verbietet personenbezogene Kennungen im RWI.
5. `terminwahl.initiative_id` (Z. 604) gehört zur **internen** Terminwahl (`uistructure.md` § 18) — P1:
   bleibt lokal.

### 1. Die Regel, die ab jetzt im Vertrag steht (E-MYS-153)

**Nur Verhältnisse zwischen zwei verschiedenen öffentlichen Knoten und ohne personenbezogene Kennung
werden geschrieben. Alles andere bleibt lokal.** Jede künftige Zeile muss diesen Satz bestehen.

### 2. `datastructure.md` (Fassung **0.12 → 0.13**)

- **§ 52 Kopfzeile (Z. 978)** ersetzen:
  `## 52. RWI-Bezug (gebaut: Kommentarverhältnisse; alle übrigen Verknüpfungen bleiben lokal)`
- **Z. 1013–1015** (die drei offenen Zeilen) ersetzen — je mit Grund und `[ENT]` E-MYS-153:
  - `| `initiative` / `initiative_mitglied` | Titel, Ziel, Zustand, Mitgliedschaft — die Initiative **ist** ihr Ursprungsbeitrag (`ursprung_beitrag_id` UNIQUE), Mitglieder sind kontobezogen (E30) | bleibt lokal — kein Verhältnis (`[ENT]` E-MYS-153) |`
  - `| `termin` / `terminwahl` | Termin, Vorschläge, Stimmen — der Termin **ist** sein öffentlicher Beitrag (`beitrag_id` UNIQUE), die Terminwahl ist intern (P1) | bleibt lokal — kein Verhältnis (`[ENT]` E-MYS-153) |`
  - `| `hilfegesuch` / `zusage` | Stand, Hinweis, Zusage — das Hilfegesuch **ist** sein öffentlicher Beitrag (`beitrag_id` UNIQUE), die Zusage ist kontobezogen (E30) | bleibt lokal — kein Verhältnis (`[ENT]` E-MYS-153) |`
- Im Absatz **„Wahrheit und Rechte"** (Z. 1017) hinter dem Satz zu Gesprächen ergänzen:
  „Aus demselben Grund entstehen für Initiative, Termin, Terminwahl, Hilfegesuch und Zusage keine
  Verhältnisse (`[ENT]` E-MYS-153): der öffentliche Knoten ist jeweils der Beitrag selbst, und
  Mitglieder wie Zusagen sind kontobezogen (E30)."
- Die Regel aus Abschnitt 1 als eigenen Satz direkt darunter aufnehmen (ein Satz, keine neue Überschrift).

### 3. `README.md` (Fassung **0.14 → 0.15**)

- **Z. 183** den Verweis auf den neuen § 52-Titel ziehen.
- **Tabelle Z. 193/194** (zwei Spalten: „Bleibt in mys (Inhalt)" | „Führt der RWI (Bezug)") ersetzen:
  - `| Konto, Sitzung, Mitgliedschaft, Zusage | — (kontobezogen, E30; `[ENT]` E-MYS-153) |`
  - `| Initiative, Termin, Hilfegesuch | — (der öffentliche Beitrag selbst ist der Knoten, kein zweites Verhältnis; `[ENT]` E-MYS-153) |`
- Die Zeile zur Gruppe/Unterhaltung (Z. 195) und die Zeile „Terminwahl-Stimmen" bleiben unverändert.

### 4. `docs/01-mys-schnittstelle.md` (Fassung **0.26 → 0.27**)

- **§ 10 Kopfzeile (Z. 256)** ersetzen:
  `## 10. RWI-Anbindung (Kommentarverhältnisse gebaut; alle übrigen Verknüpfungen bleiben lokal)`
- Im Einleitungssatz (Z. 258) den Halbsatz „Initiative, Termin und Hilfe folgen in eigenen Paketen"
  ersetzen durch: „für Initiative, Termin, Terminwahl, Hilfegesuch und Zusage entstehen keine
  Verhältnisse, weil der öffentliche Knoten jeweils der Beitrag selbst ist und Mitglieder wie Zusagen
  kontobezogen sind (E30, `[ENT]` E-MYS-153)."
- Keinen Endpunkt, keinen Feldnamen, keinen Code ändern.

### 5. `uistructure.md` (Fassung **0.31 → 0.32**) — nur zwei Buchhaltungszeilen

- **Z. 96**, Zeile **A12 „Für dich"**: Spalte Zustand „2 `[VOR]`" → „2 (gebaut)" — die Start-Übersicht
  ist mit `MYS-12-04` gebaut, das `[VOR]` ist dort stehen geblieben.
- **Z. 987** (§ 19.1, „Bindung"): „die Bindung für ungelesene Nachrichten entsteht mit Paket 12-04" →
  „die Bindung für ungelesene Nachrichten liefert der Dienst seit `MYS-12-04`".
- Sonst nichts in `uistructure.md` — insbesondere § 19.9 bleibt `[VOR]` (Pushweg ist Stufe 3).

### 6. Erlaubter Änderungsumfang (nicht mehr)

`datastructure.md`, `README.md`, `docs/01-mys-schnittstelle.md`, `uistructure.md`, `BERICHT.md`.
Nichts sonst — kein `docs/entscheidungen.md`, kein Quellcode, keine Prüfdatei, kein `sw.js`.

### 7. Abnahme und Bericht

- Belegen mit `grep -n`: § 52-Titel, die drei neuen Zeilen, der neue Satz in „Wahrheit und Rechte", die
  README-Zeilen, die docs/01-Kopfzeile und der neue Halbsatz, die zwei `uistructure.md`-Zeilen.
- Gegenprobe: `grep -n "geplant)" datastructure.md README.md docs/01-mys-schnittstelle.md` liefert an
  diesen Stellen **keinen** Treffer mehr; `grep -c "als Verhältnis" README.md` nennt nur noch die
  Kommentarzeile.
- Fassungsnummern in allen vier Dateien hochziehen und im Bericht nennen; Zeilenbereiche je Datei;
  keine neuen `[ENT]`-Nummern erfinden (nur E-MYS-153 zitieren, die Entscheidung selbst steht schon).
- Offene Punkte nur, wenn wirklich eine äußere Grenze erreicht ist.
