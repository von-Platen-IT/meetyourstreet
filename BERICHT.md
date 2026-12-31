# Rückmeldung von Zoo Code

Kennung: MYS-12-10
Status: FERTIG

## Auftrag

WP-12-10 · Vertrag schließen, zweiter Durchgang: die Unterhaltungs-Zeilen aus dem Vertrag nehmen

Der vollständige Auftrag steht in `AUFTRAG.md` (Freigabe: BEREIT, Auto-Weiter: JA).

## Bericht

### Befund bestätigt

- `datastructure.md` Z. 980 endete mit „… folgen mit `12-06B` und späteren Paketen." — bestätigt.
- `README.md` Z. 195 (Tabelle „Was in mys bleibt und was der RWI führt") versprach RWI-Beziehungen für Unterhaltungen — bestätigt.
- `README.md` Z. 706 (Zeile „private Nachricht") versprach anwendungsinterne Knoten — bestätigt.
- `README.md` Z. 989–991 („Keine Werbung …") versprach RWI-Beziehungen geschlossener Unterhaltungen — bestätigt.
- Gegenstellen `datastructure.md` Z. 1017 und `README.md` Z. 186 unverändert vorhanden.

### Änderungen

- `datastructure.md` Fassung 0.13 → 0.14 (Z. 3); Z. 980 letzter Satz ersetzt durch die Regel nach E-MYS-151/153. Sonst nichts geändert (Z. 1013–1017 unverändert).
- `README.md` Fassung 0.15 → 0.16 (Z. 3); Z. 195, Z. 706, Z. 989–991 ersetzt; Paketliste § 1.8 (Z. 221–227) fortgeschrieben: 12-02, 12-03, 12-04, 12-05, 12-06A mit „(gebaut)", 12-09 Vertragsschluss „(gebaut)" aufgenommen; 12-10 nicht eingetragen. Z. 186 unverändert.
- `BERICHT.md` Status IN_ARBEIT → FERTIG.

### Nachweise (`grep -n`)

- `datastructure.md:3` — `**Fassung:** 0.14`
- `datastructure.md:980` — „Die übrigen Verhältnisse entstehen nur, wenn zwei verschiedene öffentliche Knoten ohne personenbezogene Kennung zu verknüpfen sind; Gespräche werden nicht exportiert (`[ENT]` E-MYS-151), für Initiative, Termin, Terminwahl, Hilfegesuch und Zusage entstehen keine Verhältnisse (`[ENT]` E-MYS-153)."
- `README.md:3` — `**Fassung:** 0.16`
- `README.md:195` — `| Gruppe/Teilnehmer, Nachricht | **Inhalte und Beziehungen** bleiben in mys — ein Gespräch ist kein öffentlicher Inhalt, Teilnehmer wären nur personenbezogen abbildbar (P1, E30; `[ENT]` E-MYS-151) |`
- `README.md:707` — `| private Nachricht | — | **kein RWI-Objekt**, auch kein Beziehungsgeflecht: Inhalt und Beziehungen der Unterhaltung bleiben in mys (P1, E30; `[ENT]` E-MYS-151) |` (durch die Fortschreibung der Paketliste um eine Zeile nach unten gerückt)
- `README.md:990–991` — „- **Inhalte** (Texte, Nachrichten) und die **Beziehungen** geschlossener Unterhaltungen gehen nie in den RWI (P1, E30; `[ENT]` E-MYS-151). Der RWI führt nur Verhältnisse öffentlicher Knoten."
- `README.md:221–227` — Paketliste mit „(gebaut)" bei 12-02, 12-03, 12-04, 12-05, 12-06A und 12-09 Vertragsschluss.

### Gegenproben

1. `grep -rn "12-06B" --include="*.md" .` → Treffer nur in `docs/entscheidungen.md` (nicht Teil des Pakets) und in `AUFTRAG.md` selbst (zitiert den Begriff im Auftragstext; nicht geändert). In `README.md` und `datastructure.md` kein Treffer.
2. `grep -n "anwendungsinterne Knoten" README.md` → kein Treffer.
3. `grep -n "in den RWI geschrieben" README.md datastructure.md` → `README.md:186` und `datastructure.md:1017` (der exakte Suchstring mit „nicht" trifft wegen der Fettung `**nicht**` nicht; die Aussage steht unverändert an beiden Stellen).

### Nicht geändert

`docs/01-mys-schnittstelle.md`, `uistructure.md`, `docs/entscheidungen.md`, `db/mys-schema.sql`, jeder Quelltext, jede Prüfdatei, `sw.js`. Kein Build nötig (reine Doku).

### Offene Punkte

Keine.
