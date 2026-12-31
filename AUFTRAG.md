# Auftrag an Zoo Code

Kennung: MYS-12-05
Freigabe: BEREIT
Auto-Weiter: JA

## WP-12-05 · Wortwahl der Oberfläche („Aushang" → „Beitrag", rein textlich)

Rolle: **Doku, Oberflächentexte, Oberflächentests.** Grundlage: **E-MYS-144** (Wortwahl der Stufe 2),
**E-MYS-148** (Zuschnitt: 12-05 = reine Textarbeit), **E-MYS-149** (Abnahme 12-04, Umfang dieses
Pakets), `uistructure.md` § 1.1 (Wörterliste), `README.md` § 1.8.

**Dieses Paket ändert ausschließlich sichtbare Texte und die Prüfungen darauf.** Kein Eingriff in
`db/mys-schema.sql`, `datastructure.md`, `src/Mys.Data/**`, `src/Mys.Core/**`, keine neuen Endpunkte,
keine neuen Felder, keine neue Tabelle. Beleg: `grep -l "DROP[[:space:]]*TABLE IF EXISTS"
tests/Mys.Tests/*.cs | wc -l` bleibt **47**. Tabellen- und Schnittstellennamen bleiben unverändert
(`beitrag`, `/api/mys/v1/beitraege`, Feld `beitrag_id`). Keine Rückfrage an den Betreiber;
fachliche Zweifel selbst entscheiden und im Bericht mit `[ENT]` begründen.

**Nicht in diesem Paket:** RWI-Anbindung Stufe 2 (12-06), Verlauf mit inline-Antworten und
Tagestrennern (12-07), jede funktionale Änderung, jede Umformulierung, die über den Wortersatz
hinausgeht (Satzbau bleibt, nur das Wort wechselt).

### 0. Doku zuerst

1. **`uistructure.md` § 1.1 Wörterliste (Z. 24–31):** Tabelle bleibt; darunter den Satz ergänzen:
   „Umgesetzt in der Oberfläche mit `MYS-12-05` (31.12.2026); geprüft durch `WortwahlTests`."
   Fassung **0.28 → 0.29**, Stand `31.12.2026`.
2. **`README.md` § 1.8, Wortwahl-Absatz (Z. 214–217):** bestehenden `[ENT]`-Absatz um den Halbsatz
   „— umgesetzt mit `MYS-12-05` (nur Oberflächentexte; Tabellen und Schnittstelle unverändert)"
   ergänzen. Die Nummerierungszeile (Z. 219–223) bleibt **unverändert** (12-05 steht dort schon).
   Fassung **0.10 → 0.11**.
3. **`docs/01-mys-schnittstelle.md`:** nur die **Bezeichnung des Vorgangs**, nicht Pfade, Felder oder
   Zusicherungen: Z. 25 `Anlegen (Aushang)` → `Anlegen (Beitrag)`, Z. 95 `Beispiele Aushang` →
   `Beispiele Beitrag`, Z. 116 `Anlegen (Aushang)` → `Anlegen (Beitrag)`. Alle Pfade, Codes und
   Feldnamen bleiben Zeichen für Zeichen gleich. Fassung **0.22 → 0.23**.
4. **Nicht anfassen:** `docs/07-abnahme-durch-bernd.md`, `docs/08-abnahmeprotokoll.md`,
   `docs/wp-*.md`, `docs/beitrag-*.md`, `abbildung-rwi.md` (Prüfgeschichte, bleibt wie sie ist).

### 1. Oberfläche — genau diese Stellen, nur das Wort

Ersetzung ist **Aushang → Beitrag** (Einzahl und Mehrzahl), `Pinnwand → Nachbarschaft` bzw.
`Neuigkeiten` nach § 1.1. Satzbau, Zeilenumbrüche und Attribute bleiben sonst unverändert.

| Datei | Zeile | bisher | neu |
|---|---|---|---|
| `schreiben.html` | 6 | `<title>Aushang schreiben</title>` | `<title>Beitrag schreiben</title>` |
| `schreiben.html` | 24 | `Aushang schreiben` (h1) | `Beitrag schreiben` |
| `schreiben.html` | 45 | `Neuer Aushang` | `Neuer Beitrag` |
| `schreiben.html` | 64 | `… nicht in den Aushang.` | `… nicht in den Beitrag.` |
| `schreiben.html` | 79 | `Dein Aushang steht jetzt in der Nachbarschaft.` | `Dein Beitrag steht jetzt in der Nachbarschaft.` |
| `schreiben.html` | 88 | `Dein Aushang ist gespeichert …` | `Dein Beitrag ist gespeichert …` |
| `schreiben.html` | 145 | `aria-label="Dein Aushang"` | `aria-label="Dein Beitrag"` |
| `schreiben.html` | 244 | Fußzeile `Aushang schreiben` | `Beitrag schreiben` |
| `beitrag.html` | 211 | `… nur der Aushang; die Gruppe bleibt intern.` | `… nur der Beitrag; die Gruppe bleibt intern.` |
| `termine.html` | 125 | `Aushang öffnen` | `Beitrag öffnen` |
| `index.html` | 204 | `… keinen Aushang.` | `… keinen Beitrag.` |
| `index.html` | 236 | `Schreib den ersten Aushang.` | `Schreib den ersten Beitrag.` |
| `initiative.html` | 79 | `Zum Aushang` | `Zum Beitrag` |
| `initiative.html` | 93 | `… nur der Aushang; …` | `… nur der Beitrag; …` |
| `gespraeche.html` | 80 | `Zum Aushang` | `Zum Beitrag` |
| `gespraeche.html` | 103 | `Zum Aushang` | `Zum Beitrag` |
| `schreiben.js` | 1 | Kopfkommentar `A4 Aushang schreiben` | `A4 Beitrag schreiben` |
| `schreiben.js` | 368 | `Dein Aushang muss zwischen 10 und 2.000 Zeichen lang sein.` | `Dein Beitrag muss …` |
| `schreiben.js` | 450 | `Der Aushang konnte nicht gesendet werden. …` | `Der Beitrag konnte nicht gesendet werden. …` |
| `beitrag.js` | 447 | `… veröffentlichten Aushang; …` | `… veröffentlichten Beitrag; …` |
| `beitrag.js` | 866 | `Den eigenen Aushang kannst du nicht blockieren.` | `Den eigenen Beitrag kannst du nicht blockieren.` |

Zusätzlich: `grep -rn "Aushang\|Pinnwand" src/Mys.Web/wwwroot --include=*.html --include=*.js`
muss danach **leer** sein (auch `lib/` bleibt unberührt). Stehen irgendwo noch „Pinnwand"-Reste
(Überschriften, Navigation, Fußzeilen), werden sie nach § 1.1 zu **Nachbarschaft** (Ortsübersicht)
bzw. **Neuigkeiten**; gibt es keine, im Bericht „keine Treffer" schreiben. Texte, die der **Dienst**
ausliefert (`src/Mys.Web/*Endpunkte.cs`), sind **nicht** Teil dieses Pakets — nur wenn dort ein
sichtbarer Satz „Aushang" enthält, nimm ihn mit und nenne die Zeile.

**Nicht umbenennen:** Testdaten und Kommentare in `tests/Mys.Tests/*.cs` (z. B.
`"Ein gueltiger Aushang fuer den Ort."`) sind keine Oberflächentexte und bleiben stehen; ebenso
`MYS-*`-Kennungen, Protokolldateien und der Begriff im RWI.

### 2. Ablagefassung

`src/Mys.Web/wwwroot/sw.js` Z. 9: `var FASSUNG = 'v8';` → **`'v9'`** (geänderte Texte müssen den
Nutzer erreichen, sonst liefert die Ablage die alten Dateien).

### 3. Prüfungen

- Neue Datei `tests/Mys.Tests/WortwahlTests.cs`, Muster `tests/Mys.Tests/OberflaecheTests.cs`
  (gleiche `Factory`/`MitCookie`-Helfer, gleicher Aufräum-Block `DROP[[:space:]]*TABLE IF EXISTS`;
  die Datei darf die Zählung 47 **nicht** verändern, weil sie keine Tabelle anlegt):
  1. **Kein Stufe-1-Wort in den Seiten:** für `/` (`index.html`), `/schreiben.html`, `/beitrag.html`,
     `/initiative.html`, `/termine.html`, `/gespraeche.html` gilt `Assert.DoesNotContain("Aushang")`
     und `Assert.DoesNotContain("Pinnwand")` im ausgelieferten HTML.
  2. **Kein Stufe-1-Wort in den Skripten:** `app.js`, `schreiben.js`, `beitrag.js`, `initiative.js`,
     `termine.js`, `gespraeche.js` — dasselbe `DoesNotContain`, ausgeliefert über `wwwroot`.
  3. **Gegenprobe (das neue Wort ist da):** `schreiben.html` enthält `Beitrag schreiben`,
     `Neuer Beitrag` und `aria-label="Dein Beitrag"`; `initiative.html` enthält `Zum Beitrag`;
     `index.html` enthält `Schreib den ersten Beitrag.`.
- `tests/Mys.Tests/OberflaecheTests.cs`: die Prüfungen, die alte Texte festhalten, auf die neuen
  Texte ziehen — Z. 866, 919, 921, 1157, 1321 (`Assert.Contains`) sowie die drei
  `Assert.DoesNotContain("Aushang veröffentlichen", …)` (Z. 273, 1192, 1205), die künftig
  `Assert.DoesNotContain("Aushang", …)` prüfen. Die Prüfung der Ablagefassung
  (`SwFassungIstV8`) auf **`'v9'`** umstellen (Datei und Testnamen mitziehen, z. B.
  `SwFassungIstV9`).
- `dotnet build Mys.slnx` ohne Warnung und Fehler; voller Lauf mit eigener Prüfdatenbank
  (`MYS_TEST_CONNECTION=…Port=5435…`), Zahl **> 424** und 0 fehlgeschlagen.

### 4. Bericht

Je Änderung **Datei und Zeile** nennen, die drei `grep`-Belege (leere Trefferliste in `wwwroot`,
`FASSUNG = 'v9'`, Aufräum-Blöcke 47 = 47), Testergebnis mit Gesamtzahl, und `[ENT]` für jede eigene
Entscheidung (z. B. gewählte Übersetzung eines Randtextes). Zahl der geänderten Dateien nennen.
