# Auftrag an Zoo Code

Kennung: MYS-06-28
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06a · Teil 1: Der Echtzeitkanal — Sitzungsanmeldung, Empfänger und der private Hinweis (M43, M45; T-01/T-05 dienstseitig)

Teil 27 (MYS-06-27) ist geprüft und übernommen: **349 Prüffälle grün** (von Hermes selbst reproduziert:
`dotnet build Mys.slnx` 0 Warnungen/0 Fehler; `dotnet test --solution Mys.slnx` 349 gesamt, 349 erfolgreich,
0 übersprungen). **WP-06 ist damit abgeschlossen** (Stichwortsuche M18 und Vorlage M38 sind gebaut).

Mit diesem Auftrag beginnt **WP-06a** (SignalR, M43/M45) gemäß `plans/06-echtzeit-pwa.md`. Die Entscheidung
zur Aufteilung und zur Form des Kanals steht in **E-MYS-91** in `docs/entscheidungen.md` — dort bereits
protokolliert, **nicht** ändern. WP-06a wird geteilt: **Teil 1 (dieses Paket)** baut den Kanal selbst
(Anmeldung, Empfängerbestimmung, Ereignis, Rechteprüfung bei der Zustellung) und führt ihn am **privaten**
Weg (Nachricht im Gespräch) mit dem Bereich `inbox` durch; **Teil 2** folgt danach für
`board`/`calendar`/`poll` und füllt die Zeile API-05.

**Ziel (README § 3.8, M43):** REST speichert und liest; SignalR meldet **nur**, dass sich etwas geändert hat.
Ein anmeldepflichtiger Endpunkt `realtime` relativ zur konfigurierten API-Basis (Standard
`/api/mys/v1/realtime`). **Eine** Verbindung je geöffnetem, angemeldetem Fenster, nicht je Raum. Ereignis
`Changed` mit genau **einem** Bereich (`inbox`, `board`, `calendar`, `poll`) und **keinen** Inhalten (keine
Texte, Namen, Orts-, Gruppen-, Empfänger- oder Beitragskennungen). Empfänger bestimmt **allein** der Dienst
aus gültiger Sitzung und aktuellen Rechten; keine freie Raumwahl per Kennung; Gruppen sind nur ein
Zustellungsweg, kein Recht. Erst nach **erfolgreicher** Speicherung melden (E29). Bei Zustellfehler **nicht**
erneut speichern.

**Ziel M45 (dienstseitig):** Nach Abmeldung, Sitzungsende, Austritt oder Sperre endet die Zustellung; ein
Verbindungsende allein genügt **nicht** für Rechteentzug — die Rechte werden bei **jeder** Zustellung erneut
geprüft.

**Erlaubte Änderungen (nur diese Dateien):**

1. `src/Mys.Web/Realtime/` (**neu**) — der Kanal liegt in `Mys.Web`, **nicht** in `Mys.Api`:
   - `EchtzeitHub` (SignalR) **ohne** vom Browser aufrufbare Schreibmethode (nur die Verbindung selbst).
     Beim Verbinden wird die Sitzung aus dem vorhandenen Cookie `mys_sitzung` gelesen und wie in
     `src/Mys.Web/Sitzung.cs` (`SitzungFilter`) geprüft (`LadenNachSchluesselAsync`,
     `SitzungRegeln.IstGueltig`, `KontoRegeln.DarfAnmelden`); **keine** neue Anmeldung, **keine** Kennung
     im Aufruf. Fehlende/ungültige Sitzung → die Verbindung wird abgelehnt.
   - Ein Hinweisgeber (z. B. `EchtzeitHinweise`) mit einer Methode wie
     `MeldeAsync(string bereich, IEnumerable<Guid> kontoIds)`, die `Changed` mit genau dem Feld `bereich`
     an die Verbindungen **genau** dieser Konten sendet (Gruppe je `konto_id`), **keine** Rundsendung.
   - **Rechteprüfung bei jeder Zustellung:** vor dem Senden prüfen, ob die Sitzung des Empfängers noch
     gültig ist; ist sie es nicht, wird die Verbindung beendet und nichts gesendet. Ein Verbindungsende
     allein entzieht keine Rechte.
   - **Keine** Tabelle, **kein** zweiter Prozess (Gruppen nur im Speicher), **kein** neues Paket im Dienst
     (der SignalR-Server liegt im Shared Framework `Microsoft.AspNetCore.App`, den `Mys.Web` bereits führt).
2. `src/Mys.Web/DependencyInjection.cs` — `services.AddSignalR()` in `AddMysWeb` und die Zuordnung des Hubs
   `endpoints.MapHub<EchtzeitHub>("/api/mys/v1/realtime")` in `MapMysApi` (an der vorhandenen Stelle der
   Endpunkt-Zuordnung, relativ zur konfigurierten API-Basis); die Verdrahtung in `src/Mys.Api/Program.cs`
   bleibt unverändert bzw. ruft nur die vorhandene Erweiterung.
3. `src/Mys.Web/KontaktEndpunkte.cs` — nach **erfolgreicher** Speicherung einer Nachricht
   (`NachrichtAblaufStatus.Erfolg` in `NachrichtSendenAsync`) **einmal** den Hinweis `inbox` an den
   Empfänger auslösen (den anderen Teilnehmer des Gesprächs). Bei `Wiederholt` (idempotente Wiederholung)
   **kein** zweiter Hinweis; bei Fehlschlag **kein** Hinweis. Der Hinweis trägt **keine** Inhalte und
   wiederholt den Schreibvorgang **nicht**. Die Speicherlogik in `src/Mys.Data/PrivatAblaeufe.cs` bleibt
   unverändert.
4. `docs/01-mys-schnittstelle.md` — Kopf **Fassung 0.15**, **Stand 27.12.2026**: die Zeile „Echtzeit“ (§ 2)
   auf **gebaut/`[ENT]`** setzen (Pfad `realtime` unter der API-Basis, Anmeldung per Sitzung, Ereignis
   `Changed` mit **einem** Bereich, keine Inhalte, Empfänger serverseitig, erst nach Speicherung); § 5
   (Echtzeit) um Anmeldung (Sitzung) und Rechteprüfung **je Zustellung** ergänzen und den Bereich `inbox`
   als gebaut kennzeichnen. **API-05** bleibt für Teil 2 offen (jetzt nur `inbox` belegt); die übrigen
   Zeilen, Wege und Antwortcodes bleiben unverändert.
5. `tests/Mys.Tests/EchtzeitTests.cs` (**neu**) — Prüffälle mit **echter** Anlage über die Endpunkte (Muster
   `RegistriereUeberEndpunktAsync`, `MeldeAnAsync(geraet:)`, `MitCookie` aus
   `tests/Mys.Tests/KontoEndpunkteTests.cs`) und einem **echten** SignalR-Client über die
   `WebApplicationFactory` (`Factory.Server.CreateHandler()` als `HttpMessageHandlerFactory`, das
   Sitzungscookie mitgeben), je Beispiel und Gegenbeispiel:
   - `PrivaterHinweisErreichtNurDenEmpfaenger` (T-01 dienstseitig): zwei angemeldete Sitzungen A und B, ein
     unbeteiligtes Konto C und ein Gast; A sendet B eine Nachricht → B erhält **genau einen** `Changed` mit
     `bereich = "inbox"`; C und der Gast erhalten **keinen** Hinweis. **Gegenbeispiel:** scheitert die
     Speicherung (Versand-/Speicherfehler), kommt **kein** Hinweis; die Nutzlast trägt **keine** Texte,
     Namen oder Kennungen (nur `bereich`); **keine** Lesebestätigung; ein Verbindungsversuch **ohne**
     gültige Sitzung wird abgelehnt.
   - `RechtewechselBeendetDieZustellung` (M45, T-05 dienstseitig): nach **Abmelden** von B erhält B
     **keinen** weiteren Hinweis (eine danach gesendete Nachricht löst keinen Hinweis an B aus).
     **Gegenbeispiel:** eine weiterhin gültige zweite Sitzung desselben Kontos (anderes Gerät) erhält den
     Hinweis weiterhin; ein Verbindungsende **allein** (ohne Rechteentzug) beendet die Zustellung **nicht**.
6. `tests/Mys.Tests/Mys.Tests.csproj` — **nur** hier ist für die Prüfung das Paket
   `Microsoft.AspNetCore.SignalR.Client` (Fassung passend zu .NET 10, wie die vorhandenen
   `Microsoft.AspNetCore.*`-Pakete) zulässig. **Kein** anderes Paket, **keine** Änderung an
   `src/`-Projektdateien.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Kanal | Verbindung nur mit gültiger Sitzung; eine Verbindung je Fenster | fehlende/ungültige Sitzung → Verbindung abgelehnt; keine browser-aufrufbare Schreibmethode |
| Empfänger (T-01) | A→B: nur B erhält **einen** `inbox`-Hinweis | C und der Gast erhalten keinen Hinweis |
| Nutzlast | nur `Changed` mit **einem** `bereich` | keine Texte, Namen, Orts-/Gruppen-/Empfänger-/Beitragskennungen; keine Lesebestätigung |
| Ausfall | Speicherung gelingt → Hinweis danach, genau einmal | Speicherung scheitert → kein Hinweis, kein zweites Speichern; idempotente Wiederholung → kein zweiter Hinweis |
| Rechte (M45, T-05) | nach Abmelden/Sitzungsende kein weiterer Hinweis | weiterhin gültige Sitzung eines anderen Geräts erhält weiter; Verbindungsende allein entzieht keine Rechte |
| Unterlagen | `docs/01` Fassung 0.15, realtime-Zeile `[ENT]`, § 5 mit Anmeldung/Rechteprüfung | keine Datei außerhalb der Liste angefasst |
| Frühere Pakete bleiben | MYS-06-27 und alle früheren Pakete funktionieren unverändert | `datastructure.md`, `README.md`, `db/mys-schema.sql`, `abbildung-rwi.md`, `docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md` bleiben unverändert |

**Ausgeschlossen:** keine neue Tabelle, keine Schema- oder Migrationsänderung (keine Tabelle für
Verbindungen), kein RWI-Aufruf, keine PWA, keine Oberfläche in `wwwroot/` (das ist WP-06b), keine Änderung an
`datastructure.md`, `README.md`, `abbildung-rwi.md`, `db/mys-schema.sql`, `docs/entscheidungen.md`,
`docs/wp-06-pruefprotokoll.md`; keine Git-Befehle, keine fremden Server; kein Eintrag unter `scripts/`.
Es entstehen **keine** neuen Tabellen, die Aufräum-Blöcke (`… CASCADE`) in `tests/Mys.Tests/*.cs` bleiben
unverändert. Nur bei echt offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md`
protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort — vor dem Lauf selbst
setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 349 Prüffälle grün; die neuen kommen hinzu.
Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-28**, danach Stopp.
