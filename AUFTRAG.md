# Auftrag an Zoo Code

Kennung: MYS-08-03
Freigabe: BEREIT
Auto-Weiter: JA

## WP-08c · Abnahmeprotokoll Teil 1: NFA-01–NFA-11 und Muss M01–M20

Rolle: **Dokument + Nachweis**. **MYS-08-02 ist geprüft und bestanden** (Umfang eingehalten, Bau selbst nachgefahren 0/0 Warnungen und Fehler, Prüflauf selbst nachgefahren 377/377, Messlauf NFA-03 selbst reproduziert: 80.652 Bytes komprimiert / 0,51–0,52 s, `Content-Encoding: br`; NFA-04 unverändert). Dieses Paket beginnt das **Abnahmeprotokoll** (README § 9 WP-08, E-MYS-111). **Kein Programmcode, keine Schemaänderung, kein Umbau** — nur eine neue Protokolldatei.

Entscheidungen E-MYS-109, E-MYS-110 und E-MYS-111 in `docs/entscheidungen.md` sind Grundlage.

### Ziel

Lege `docs/08-abnahmeprotokoll.md` an, Kopfzeile (Fassung 0.8 · 27.12.2026 · WP-08c), und führe darin **Teil 1** als Tabelle:

1. **NFA-01–NFA-11** (README § 7.1): je Anforderung — Kurztext, **Beleg** (Unterlage/Abschnitt, Prüffallname, Datei oder Messdatei mit **konkreter Fundstelle**), **Stand** (`belegt` / `offen` **mit Grund**), Bemerkung.
   - NFA-01 und NFA-03 aus `messungen/nfa-01-pinnwand-limit50.md` und `messungen/nfa-03-erste-anzeige-komprimiert.md` belegen (Zahlen aus `MYS-08-01`/`MYS-08-02`, komprimiert gemessen). NFA-01-RWI-Anteil **offen** mit Grund (RWI-Webdienst läuft nicht). NFA-02 **offen** mit Grund (Ausbaustufe, kein Lasttest in Stufe 1). NFA-04 über den Prüffall `AusgelieferteDateienTragenKeineAdresseUndKeineBetreiberangabe` und `messungen/nfa-04-fremde-server.md` belegen. NFA-06 gegen `uistructure.md` UI-02 (örtliche Fassungen, Prüfsummen). NFA-05, NFA-07–NFA-11: belegen, wo belegbar; **was nur mit einer Person oder echter Installation geht, ausdrücklich als `offen` mit Grund führen** (NFA-11 erst nach WP-09 `docs/06-betrieb-fuer-fremde.md`, das es noch nicht gibt).
2. **Muss-Anforderungen der Stufe 1, M01–M20** (README § 7.2): je Zeile wie oben; Beleg über die vorhandenen Prüffälle in `tests/Mys.Tests/` (Name nennen) und die maßgeblichen Stellen in `datastructure.md`/`uistructure.md`/`docs/01-mys-schnittstelle.md`. Wo eine Anforderung nur über eine echte Browser-/Geräteprobe abnehmbar ist, `offen` mit Grund.

**Nur vorhandene Belege nennen. Kein erfundener Prüffall, keine erfundene Fundstelle, keine Zahl ohne Quelle.** Wird eine Anforderung nicht belegt, steht `offen` dort — das ist ausdrücklich zulässig und erwünscht. Die Abschnitte M21–M48 folgen als Teil 2 (MYS-08-04).

### Regeln (verbindlich)

- Nur die Dateien aus „Erlaubte Änderungen" ändern. Kein Code, keine neue Tabelle, keine Änderung an `src/`, `tests/`, `datastructure.md`, `uistructure.md`, `README.md`, `abbildung-rwi.md`, `docs/01-mys-schnittstelle.md`, `db/`, `artifacts/`, `messungen/`, am RWI oder an der Verbraucherkopie.
- Belegangaben **wörtlich aus dem Projekt** (Dateiname + Abschnitt + Prüffallname). Kennungen M-/NFA-Nummern gegen die Quellenzeile halten.
- Geräte-/Browserproben nur mit echtem Ergebnis als `belegt`; sonst `offen`.
- Keine Geheimnisse, keine echten Daten, keine fremde Betreiberadresse in der Protokolldatei.

### Erlaubte Änderungen

`docs/08-abnahmeprotokoll.md` (neu), `BERICHT.md`.

### Abnahme

- `docs/08-abnahmeprotokoll.md` vorhanden, Kopfzeile vollständig, Tabelle über **alle** NFA-01–NFA-11 **und** M01–M20; jede Zeile mit Beleg oder `offen` mit Grund; keine erfundene Fundstelle (Stichprobe: drei Zeilen müssen sich in der genannten Stelle wörtlich wiederfinden).
- Keine Codeänderung; `dotnet build`/`dotnet test` sind dafür nicht erforderlich (werden sie ausgeführt, Ergebnis melden).
- Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
