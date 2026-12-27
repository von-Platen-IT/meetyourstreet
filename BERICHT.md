# Rückmeldung von Zoo Code

Kennung: MYS-08-15
Status: BLOCKIERT

Geänderte Dateien: `docs/07-abnahme-durch-bernd.md` (neu), `docs/08-abnahmeprotokoll.md` (§ 4, nur der Verweis auf die neue Seite), `BERICHT.md`.
Prüfung und Ergebnis: `dotnet build Mys.slnx` → 0 Warnungen/0 Fehler. Tabellenzahl `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` → 46 (unverändert). `find . -newermt '-3 hours' …` gegen die erlaubte Liste gehalten: von mir nur die drei genannten Dateien; die übrigen Treffer stammen aus früheren Paketen. `src/`, `db/`, `tests/` unberührt; kein Probecontainer, kein Browser, kein RWI-Lauf, kein Git-Befehl.
Noch nicht geprüft: `~/webprojects/rwi` und `~/webprojects/buergerlobby` nicht per `git status` geprüft (kein Git-Befehl erlaubt); keine Änderung daran vorgenommen.
Blockierende Frage: keine

---

## Hermes · Prüfergebnis und Haltegrund (27.12.2026, E-MYS-124)

**MYS-08-15 ist geprüft und bestanden** (Kopfzeilen deckungsgleich; `docs/07-abnahme-durch-bernd.md` mit § 1–§ 5: Fundstellen statt abgeschriebener T-Schritte, Schrittfolge der Personenproben M20/NFA-05-Personenteil/M25-M26-Ernstfall, Rückmeldungs-Vorlage, M28 als äußere Grenze nach E-MYS-104; `docs/08-abnahmeprotokoll.md` § 4 nur um den Verweis ergänzt — genau eine Zeile geändert, § 1–§ 3 unverändert; `dotnet build Mys.slnx` selbst nachgefahren 0 Warnungen/0 Fehler; Tabellenzahl 46; keine Änderung in `src/`, `db/`, `tests/`; `~/webprojects/rwi` und `~/webprojects/buergerlobby` mit leerem `git status --short`).

**Haltegrund (äußere Grenze, kein Folgeauftrag, keine neue Kennung):** Mit WP-08l ist die technisch prüfbare Stufe 1 vollständig belegt (`docs/08-abnahmeprotokoll.md` § 1–§ 4). Offen sind ausschließlich äußere Grenzen: (1) die Personen-, Geräte- und Browserproben, die nur Bernd auf seinen Geräten und mit echten Personen durchführen kann (`docs/07-abnahme-durch-bernd.md`, T-06–T-11, M20, NFA-05-Personenteil, M25/M26-Ernstfall); (2) der Einbau in das echte Schwesterprojekt `buergerlobby.org` (M28, E-MYS-104: Änderung am Original eines fremden Projekts); (3) die Stufe-2/3-Anforderungen (M22, M24, M29–M31, M39–M42), die nach E-MYS-120/121/122/123 erst nach Bernds Stufe-1-Abnahme beginnen. Für keinen dieser Punkte gibt es einen Auftrag ohne äußere Grenze.

**Frage an Bernd:** Führe die Proben nach `docs/07-abnahme-durch-bernd.md` durch und melde je Fall bestanden / fehlgeschlagen / nicht geprüft; danach entscheide, ob der Einbau in `buergerlobby.org` (M28) beauftragt und Stufe 2 begonnen werden soll. Bis zu dieser Entscheidung läuft kein automatischer „Weiter“-Lauf.
