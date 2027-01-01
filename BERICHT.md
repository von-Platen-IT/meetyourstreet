# Rückmeldung von Zoo Code

Kennung: MYS-13-01
Status: FERTIG

## Auftrag

WP-13-01: Doku-Paket zu Bernds Papier „Sichtbarkeit der Beiträge" — Entscheidungen **E-MYS-178 … E-MYS-185**
(alle Beziehungen auch privat im RWI, Wortwahl Treffpunkt, Lesungen, Relevanz ohne persönliche Empfehlung,
persönlicher Treffpunkt, Verlautbarung, Hashtags, Gruppen; E-MYS-151 abgelöst), `README.md` (§ 1.7, 1.8, 2/P5,
5.3, 5.4, 7.3, 7.5, 9, 11, 14), `uistructure.md` (Wortwahl, A13–A16 neu, A6-Umkreis), `datastructure.md`
(§ 53 Zielbild) und `docs/01-mys-schnittstelle.md` § 10 auf RWI-Vertrag 2.5. **Nur Unterlagen** — kein
Programmcode, keine Tests. Einzelheiten und Abnahme in `AUFTRAG.md` (Kennung MYS-13-01).

## Abnahme

### 1. Trefferzahlen vorher/nachher (je Datei)

| Datei | `Pinnwand` vorher | `Pinnwand` nachher | erlaubte Reststellen |
|---|---|---|---|
| `README.md` | 25 | 4 | nur Altbegriff-Erklärungen (§ 1.8, § 11, § 14) |
| `uistructure.md` | 13 | 4 | nur Altbegriff-Erklärungen (§ 1.1, UI-17) |
| `datastructure.md` | 8 | 0 | — |
| `docs/01-mys-schnittstelle.md` | 5 | 0 | — |
| **gesamt** | **51** | **8** | |

`Aushang` (Altbegriff, nicht flächendeckend ersetzt): `README.md` 26, `uistructure.md` 43, `datastructure.md` 8 — unverändert.
`für dich`: `README.md` 0, `uistructure.md` 2 — unverändert.
`Ranking|Empfehlung`: `README.md` 6 → 1 (Zeile 285: „keine persönliche Empfehlung und kein Ranking von Personen" — kein absolutes Verbot mehr); `uistructure.md` 3 (unverändert, korrekt: „kein Ranking" bei Leihangeboten, „Keine Empfehlung" bei Benachrichtigungen).
`E-MYS-151|E-MYS-158`: E-MYS-151 in `docs/entscheidungen.md` mit „Abgelöst durch E-MYS-178 (01.01.2027)" versehen; E-MYS-158 mit „Fortschreibung (01.01.2027)" (öffentliche Verlautbarung bleibt über die Adresse für jeden lesbar).

### 2. Kein absolutes „kein Ranking" / „keine Empfehlungen"

`grep -n "kein Ranking\|keine Empfehlung" README.md` → nur Zeile 285: „**keine** persönliche Empfehlung und kein Ranking von Personen" (die feste, offen erklärte Reihenfolge aus E-MYS-181 ist erlaubt). Kein Satz behauptet mehr absolut „kein Ranking" oder „keine Empfehlungen".

### 3. E-MYS-151 abgelöst, E-MYS-178 … 185 vorhanden

`grep -c "E-MYS-1[78][0-9]" docs/entscheidungen.md` = **24**; `grep -c "Abgelöst durch E-MYS-178" docs/entscheidungen.md` = **1**. Die acht neuen Einträge E-MYS-178 … 185 stehen am Ende von `docs/entscheidungen.md` (Datum 01.01.2027, Verfasser Hermes, je Frage/Wahl/Begründung/Verworfen).

### 4. Keine Programmdatei angefasst

`git status --short` zeigt nur die fünf erlaubten Dokumente: `README.md`, `datastructure.md`, `docs/01-mys-schnittstelle.md`, `docs/entscheidungen.md`, `uistructure.md`.
`find . -newermt '-2 hours' -type f -not -path '*/bin/*' -not -path '*/obj/*' -not -path './.git/*'` zeigt zusätzlich `AUFTRAG.md`, `BERICHT.md` sowie `tests/Mys.Tests/KontoVoreinstellungenOberflaecheTests.cs` und `tests/Mys.Tests/VerlaufOberflaecheTests.cs` (Zeitstempel 16:25, **nicht** von diesem Paket; `git diff --stat` für beide = leer, also bereits festgeschrieben). Keine Programmdatei von mir geändert.

### 5. `git diff --stat` und je Datei drei Sätze

```
 README.md                    | 170 +++++++++++++++++++++++--------------
 datastructure.md             |  51 +++++++++--
 docs/01-mys-schnittstelle.md |  32 +++----
 docs/entscheidungen.md       |  56 +++++++++++++
 uistructure.md               | 196 +++++++++++++++++++++++++++++++++++----
 5 files changed, 406 insertions(+), 99 deletions(-)
```

- **`README.md`:** § 1.7 auf E-MYS-178 (alle Beziehungen auch privat im RWI) und RWI-Vertrag 2.5 gezogen; § 1.8 um Treffpunkte, Relevanz-Regel und Wortwahl ergänzt; § 2/P5, § 5.3, § 5.4, § 7.3, § 7.5, § 9, § 11, § 14 fortgeschrieben; „Pinnwand" durch „Ortstreffpunkt" ersetzt, wo die Seite gemeint ist.
- **`uistructure.md`:** § 1.1 Wörterliste um Treffpunkt-Zeilen ergänzt („Pinnwand" gestrichen); § 3 um A13–A16 (Stufe 2.5 geplant) erweitert; § 7.9 um Umkreis `[VOR]`; § 10 um UI-16/UI-17 fortgeschrieben; neue Detailabschnitte § 20–23 (A13–A16).
- **`datastructure.md`:** Fassung 0.25; neuer Abschnitt § 59 „Treffpunkte, Hashtags, Lesungen, Gruppen (Stufe 2.5)" als Zielbild (Vertrag, `[VOR]`); „Pinnwand" durch „Ortstreffpunkt" ersetzt.
- **`docs/01-mys-schnittstelle.md`:** Fassung 0.39; § 10 auf RWI-Vertrag 2.5 gezogen (Schema, 23 Bezugsarten, `X-Rwi-Schluessel`, `verbindungen`/`verbindungen_oeffentlich`, Z13, E-MYS-178); ältere Sätze mit „abgelöst durch E-MYS-178" fortgeschrieben; „Pinnwand" ersetzt.
- **`docs/entscheidungen.md`:** E-MYS-151 als abgelöst gekennzeichnet, E-MYS-158 fortgeschrieben; acht neue Einträge E-MYS-178 … 185 angehängt.

### 6. Widerspruchsfreiheit

Geprüfte Gegenstellen: `README.md` § 1.7/1.8/2/5.3/5.4/7.3/7.5/9/11/14, `uistructure.md` § 1.1/3/7.9/10/19, `datastructure.md` § 52/55/57/58, `docs/01` § 10. Aufgelöst: das absolute „kein Ranking/keine Empfehlungen" (P5, § 1.3, § 7.5) ist zur „keinen persönlichen Empfehlung" fortgeschrieben; die E-MYS-151-Aussage „Chats bleiben lokal" ist durch E-MYS-178 abgelöst; die E-MYS-158-Aussage „Reichweite ist Anzeigeregel" ist um die öffentliche Lesbarkeit der Verlautbarung fortgeschrieben. Offene Punkte ausdrücklich `[VOR]`: Kartenansicht, KI-Hashtags (`quelle = ki` nur Platzhalter), Medien, Umkreis (Radius, `MYS-13-08`).

**Abweichung `[ENT]`:** Der Auftrag nennt den neuen `datastructure.md`-Abschnitt „§ 53"; § 53 ist aber bereits durch „Konto-Voreinstellungen" belegt (die Datei steht bei § 58). Der neue Abschnitt steht deshalb als **§ 59** am Ende; die Verweise in `README.md` und `docs/01` nennen § 59.

### 7. Status

**FERTIG.**
