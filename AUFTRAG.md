# Auftrag an Zoo Code

Kennung: MYS-06-29
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06a · Teil 1b: Antwort auf die blockierende Frage — die sechs Abgrenzungsprüfungen auf die Endpunkte einschränken (M43, M45; AGENTS.md V2, V4)

**Antwort auf die blockierende Frage aus MYS-06-28: Ja, die sechs Abgrenzungsprüfungen dürfen angepasst
werden.** Die im Auftrag MYS-06-28 zu eng gefasste Dateiliste wird hiermit erweitert. Begründung:
`AGENTS.md` **V2** weist SignalR ausdrücklich `Mys.Web` zu („`Mys.Web` liefert Endpunkte, SignalR und
statische Inhalte im Paket"), **V4** regelt nur, dass eine Echtzeitverbindung kein Zugriffsrecht ist und
SignalR nur nach erfolgreicher Speicherung hinweist. Ein Verbot von Typen mit der Endung `Hub` in der
**ganzen** Assembly war eine Sperre für die Zeit **vor** WP-06a und widerspricht jetzt dem Vertrag. Die
Absicht der sechs Prüfungen — *diese* Endpunkte lösen selbst keinen Echtzeithinweis aus — bleibt erhalten;
sie wird nur auf den jeweiligen Endpunkt-Typ eingeschränkt. Die Entscheidung steht als **E-MYS-92** in
`docs/entscheidungen.md` (dort bereits protokolliert, **nicht** ändern).

**Nichts anderes ändern.** Der in MYS-06-28 gebaute Kanal bleibt **unverändert**: `src/Mys.Web/Realtime/`
(`EchtzeitHub.cs`, `EchtzeitHinweise.cs`, `EchtzeitVerbindungen.cs`), `src/Mys.Web/DependencyInjection.cs`,
`src/Mys.Web/KontaktEndpunkte.cs`, `docs/01-mys-schnittstelle.md` (Fassung 0.15),
`tests/Mys.Tests/EchtzeitTests.cs` und `tests/Mys.Tests/Mys.Tests.csproj` werden in diesem Paket **nicht**
angefasst. Wird dort doch eine Änderung für nötig gehalten, nicht ändern, sondern im Bericht als
blockierende Frage melden.

**Erlaubte Änderungen (nur diese sechs Dateien):**

1. `tests/Mys.Tests/MetaEndpunktTests.cs` — im Fall `OeffentlichkeitUndAbgrenzung`.
2. `tests/Mys.Tests/OrteEndpunktTests.cs` — im Fall `AbgrenzungKeinSignalRKeinRwiAufruf`.
3. `tests/Mys.Tests/TerminwahlFreigabeEndpunktTests.cs` — im Fall `AbgrenzungKeinSignalR`.
4. `tests/Mys.Tests/InitiativeErgebnisEndpunktTests.cs` — im Fall `AbgrenzungKeinSignalR`.
5. `tests/Mys.Tests/PinnwandEndpunktTests.cs` — im Fall `AbgrenzungKeinSignalRKeinRwiAufruf`.
6. `tests/Mys.Tests/PinnwandFilterEndpunktTests.cs` — im Fall `ArtUndZeitraumFilterMitKeysetUndAbgrenzung`.

**Wie ändern:** Genau diese beiden Zeilen (Bezeichner je Datei angepasst)

```csharp
var webAssembly = typeof(<Endpunktklasse>).Assembly;
Assert.DoesNotContain(webAssembly.GetTypes(), t => t.Name.EndsWith("Hub", StringComparison.Ordinal));
```

werden durch eine Abgrenzung **auf den jeweiligen Endpunkt-Typ** ersetzt, nach dem Muster der bereits
grünen Fälle `BeitragEndpunktTests.KeinSignalRInBeitragEndpunkten` und
`BeitragAntwortTests.KeinSignalRInBeitragAntwortEndpunkten`: die geprüfte Endpunktklasse (z. B.
`MetaEndpunkte`) hat **kein** Feld, **keinen** Parameter und **keinen** Rückgabetyp, dessen Typname `Hub`
oder `SignalR` enthält. Die Kommentarzeile darüber wird entsprechend umgeschrieben („kein SignalR-Hub in
der Web-Assembly" → „der Endpunkt <Name> löst selbst keinen Echtzeithinweis aus: kein Hub/SignalR in seinen
Typen"). Die Assembly-Abfrage (`typeof(...).Assembly`) entfällt, sonst prüft der Fall weiter die ganze
`Mys.Web`-Assembly.

**Unverändert bleiben:** die Namen der sechs Fälle, ihre Zahl und **alle übrigen** Zusicherungen darin
(Öffentlichkeit ohne Sitzung, kein RWI-Aufruf, `IRwiZugriff` unverändert mit drei Methoden,
Keyset-Filter, Art- und Zeitraumfilter). Keine Prüfung wird gelöscht, umbenannt oder übersprungen. Die
Kanalprüfung selbst bleibt ausschließlich in `tests/Mys.Tests/EchtzeitTests.cs`.

**Abnahme:**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Bau | `dotnet build Mys.slnx` — 0 Warnungen, 0 Fehler | — |
| Prüflauf | `dotnet test --solution Mys.slnx` — **kein** Fehlschlag; die Gesamtzahl nennen (erwartet: 351 gesamt, 349 alte + 2 neue aus MYS-06-28) | kein Fall übersprungen; die Zahlen selbst nennen |
| Abgrenzung | die sechs Fälle sind grün und prüfen die Abgrenzung weiterhin (Namen der sechs Fälle im Bericht nennen) | die sechs Fälle prüfen **nicht** mehr die Assembly `Mys.Web`, sondern nur noch ihren Endpunkt-Typ |
| Umfang | nur die sechs Testdateien geändert | keine Datei unter `src/`, keine weitere Datei in `tests/Mys.Tests/` |

**Ausgeschlossen:** keine Änderung unter `src/` (auch nicht `Mys.Web/Realtime/`), keine neue Tabelle, keine
Schema- oder Migrationsänderung, kein neues Paket, keine Oberfläche, kein RWI-Aufruf, keine Änderung an
`datastructure.md`, `README.md`, `db/mys-schema.sql`, `abbildung-rwi.md`, `docs/entscheidungen.md`,
`docs/wp-06-pruefprotokoll.md`, `docs/wp-06a-pruefprotokoll.md`; keine Git-Befehle, keine fremden Server,
kein Eintrag unter `scripts/`.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank
(Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft kein nutzbares Passwort — vor dem Lauf selbst
setzen: `docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Ausgelassene Tests getrennt melden. Bericht in `BERICHT.md`
mit Kennung **MYS-06-29**, danach Stopp.
