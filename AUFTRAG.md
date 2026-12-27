# Auftrag an Zoo Code

Kennung: MYS-06-19
Freigabe: BEREIT
Auto-Weiter: JA

## WP-06 · Teil 19: A3 „Blockieren“ (M25) — einen Nachbarn blockieren und die Blockierung aufheben

Rolle: Oberfläche, mit **einer** kleinen Diensterweiterung (Punkt 2). Teil 18 (MYS-06-18) ist geprüft und
**vollständig** übernommen: „Bearbeiten“ und „Löschen“ des eigenen Beitrags sind bedienbar, das Feld
`eigener_beitrag` ist gebaut. **317 Prüffälle grün** (von Hermes selbst reproduziert: `dotnet build Mys.slnx`
0 Warnungen/0 Fehler, `dotnet test --solution Mys.slnx` 317 gesamt, 317 erfolgreich, 0 übersprungen).

Die Entscheidungen für dieses Paket stehen in **E-MYS-71** und **E-MYS-72** in `docs/entscheidungen.md` —
dort bereits protokolliert, **nicht** ändern.

**Kein** weiteres Schreiben: kein „Beitritt“, kein „Danke“; keine Ansicht A5, A7 oder A10 als eigene Seite;
kein SignalR, keine Echtzeit, keine Installation/PWA; keine neue Tabelle, keine Schema- oder
Migrationsänderung; keine Änderung an `README.md`, `datastructure.md`, `abbildung-rwi.md`,
`docs/entscheidungen.md`, `docs/wp-06-pruefprotokoll.md` oder `docs/01-mys-schnittstelle.md`; **keine**
Änderung an `BeitragEndpunkte.cs`, `HilfeEndpunkte.cs`, `KontoEndpunkte.cs`, `InitiativeEndpunkte.cs`,
`KontaktEndpunkte.cs`, `SperreRepository.cs` oder anderen Dateien **außer** `MeldeEndpunkte.cs` und der
Klasse `SperreAblaeufe` in `MeldeAblaeufe.cs` (Punkt 2); kein RWI-Aufruf, keine Git-Befehle, keine fremden
Server.

**Vorab — genau lesen:**

- `uistructure.md` § 5.2 Punkte 5 und 7, § 5.4 Zeile 8 und der Absatz „Bedienbar sind …“, § 5.5, § 5.6,
  § 5.7, § 15.6 (keine Konto-Kennung anzeigen).
- `docs/entscheidungen.md` **E-MYS-71**, **E-MYS-72**, E-MYS-65 (Bezug statt Konto-Kennung), E-MYS-24
  (eine Sperre wirkt in beide Richtungen).
- `src/Mys.Web/MeldeEndpunkte.cs` (`SperrenAnfrage`, `SperrenAsync` → `201` mit `sperre_id`, `409` bei
  bestehender Sperre, `AufhebenAsync` → `204`, `403` bei fremder Sperre), `src/Mys.Data/MeldeAblaeufe.cs`
  (`SperreAblaeufe.SperrenAsync`, `AufhebenAsync`), `src/Mys.Data/SperreRepository.cs`
  (`AktiveSperreAsync`), `src/Mys.Data/BeitragRepository.cs` (`LesenAsync(Guid beitragId)` liefert
  `BeitragEintrag.VerfasserKontoId`).
- `src/Mys.Web/wwwroot/beitrag.html`/`beitrag.js` (Muster: `meldungSenden`, `kontaktAnfragen`,
  `loeschenFragen`/`loeschenBestaetigen`, Zustände, Fehlersatz mit technischem Code, Helfer aus `app.js`),
  `src/Mys.Web/wwwroot/app.css`.
- `tests/Mys.Tests/OberflaecheTests.cs` (`BeitragsseiteBearbeitenUndLoeschenNurFuerVerfasser`,
  `VeroeffentlichtenBeitragAnlegenAsync`, `RegistriereUndMeldeAnAsync`, `MitCookie` als Muster),
  `tests/Mys.Tests/MeldeEndpunktTests.cs` (Sperren und Aufheben als Muster).

**Erlaubte Änderungen (nur diese Dateien):**

1. `uistructure.md` — **Nachtrag** (U0, **als erstes**), ohne Umnummerierung von § 4–15:
   a. Kopf: **Fassung 0.15**, **Stand 27.12.2026**; Geltungsbereich unverändert lassen.
   b. § 5.2 Punkt 5: „Blockieren“ **bedienbar** beschreiben; § 5.2 Punkt 7: „Blockieren“ aus der Reihe der
      sichtbar-abgeschalteten Aktionen herausnehmen (dort bleiben nur „Beitritt“ und „Danke“ mit „folgt“).
   c. § 5.4 Zeile 8 und der Absatz „Bedienbar sind …“: „Blockieren“ als bedienbar führen; Weg und Codes
      nennen (siehe Punkt 2).
   d. § 5.5 „Beitrag“: **kein** neues Antwortfeld; die Blockierung wird über den Beitragsbezug ausgelöst
      (`bezugBeitragId`); die Antwort trägt weiterhin **keine** Konto-Kennung.
   e. § 5.6: „Blockieren“ erfordert eine bestätigte Ortszugehörigkeit (`403` sonst); wirkt sofort; richtet
      sich gegen den Verfasser; der eigene Aushang lässt sich nicht blockieren (`400`); keine Konto-Kennung
      wird angezeigt.
   f. § 5.7: neue Zustände „Blockiert (`201`)“, „Blockierung aufgehoben (`204`)“ und „Blockieren nicht
      erlaubt (`400`/`401`/`403`/`404`/`409`)“.
2. `src/Mys.Web/MeldeEndpunkte.cs` und die Klasse `SperreAblaeufe` in `src/Mys.Data/MeldeAblaeufe.cs` —
   **eine** kleine Diensterweiterung:
   - `SperrenAnfrage` erhält zusätzlich `Guid? BezugBeitragId` (neben `BlockiertesKontoId`). Genau einer der
     beiden Werte ist Pflicht; fehlt beides → `400`.
   - Ist `BlockiertesKontoId` leer und `BezugBeitragId` gesetzt, löst der Dienst den **Verfasser** des
     Beitrags auf (`BeitragRepository.LesenAsync` → `VerfasserKontoId`); der Beitrag muss veröffentlicht
     sein, sonst `404`. Ist der Verfasser die eigene Person → `400`. Die Antwort bleibt `201` mit
     `sperre_id`; `409` bei bestehender Sperre unverändert.
   - Die Auflösung gehört in den Dienst (V2/V4), nicht in die Oberfläche; dafür darf `SperreAblaeufe` einen
     `BeitragRepository` erhalten (Konstruktoranpassung an der Aufrufstelle in `MeldeEndpunkte.cs` erlaubt).
     Kein Weg und kein Antwortfeld wird umbenannt; `AufhebenAsync`, `SperreRepository.cs` und die Moderation
     bleiben unverändert.
3. `src/Mys.Web/wwwroot/beitrag.html` und `beitrag.js` — „Blockieren“ bedienbar machen (E-MYS-71, E-MYS-72):
   - Knopf „Blockieren“ ist bedienbar nur mit Konto (gültige Sitzung); ohne Konto erscheint er
     sichtbar-abgeschaltet mit dem Hinweis „Zum Blockieren brauchst du ein Konto mit bestätigtem Ort.“ Beim
     **eigenen** Aushang (`beitrag.eigener_beitrag === true`) erscheint er **nicht**. „Beitritt“ und „Danke“
     bleiben unverändert `disabled`/`aria-disabled` mit „folgt“.
   - Rückfrage **in der Seite** („Diesen Nachbarn blockieren?“ mit „Ja, blockieren“ und „Abbrechen“;
     **kein** `window.confirm`) → `POST /api/mys/v1/sperren` mit `{ bezugBeitragId: <beitragId> }`; `201` →
     Hinweis „Du hast diesen Nachbarn blockiert.“ und Knopf „Blockierung aufheben“
     (`DELETE /api/mys/v1/sperren/{sperreId}` → `204` → „Blockierung aufgehoben.“). `409` → „Zwischen euch
     besteht bereits eine Blockierung.“; `403` → „Zum Blockieren brauchst du ein Konto mit bestätigtem Ort.“;
     `404` → „Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.“; `401` → `/anmelden.html`;
     jeder Fehler als Satz in einfacher Sprache mit technischem Code klein darunter (M16). Der Beitrag bleibt
     lesbar; **kein** `localStorage`-Eintrag, kein `innerHTML`, kein `window.confirm`; Helfer aus `app.js`
     (`window.Mys`) benutzen.
4. `tests/Mys.Tests/OberflaecheTests.cs` — **erweitern** (keine neue Tabelle → **keine** Änderung an den
   Aufräum-Blöcken der übrigen Testdateien): ein Prüffall
   „BeitragsseiteBlockierenUndAufheben“: `beitrag.js` trägt `'/sperren'` und `'bezugBeitragId'`; Blockieren
   ohne Sitzung → `401`; als Nachbar → `201` mit `sperre_id`; Aufheben der eigenen Sperre → `204`; Aufheben
   einer fremden Sperre → `403`; Blockieren des **eigenen** Beitrags → `400`; unbekannter Beitrag → `404`.
   Die vorhandenen 317 Prüffälle bleiben grün.

**Abnahme (jeder Fall Beispiel und Gegenbeispiel):**

| Fall | Beispiel | Gegenbeispiel |
|---|---|---|
| Blockieren | ein Nachbar blockiert den Verfasser über den Beitrag → `201` mit `sperre_id` | ohne Sitzung → `401`; ohne bestätigten Ort → `403`; eigener Beitrag → `400`; unbekannter Beitrag → `404`; schon gesperrt → `409` |
| Aufheben | der Blockierende hebt mit der eigenen `sperre_id` auf → `204` | fremde Sperre → `403`; unbekannte Sperre → `404` |
| Sichtbarkeit | „Blockieren“ ist nur mit Konto bedienbar; beim eigenen Aushang erscheint es **nicht** | Gast sieht „Blockieren“ sichtbar-abgeschaltet mit Hinweis; „Beitritt“ und „Danke“ bleiben `disabled` mit „folgt“ |
| Felder | die Sperre wird über `bezugBeitragId` ausgelöst; die Antwort ist `201` mit `sperre_id` | **keine** Konto-Kennung in der Antwort; kein Weg und kein Antwortfeld umbenannt |
| Frühere Pakete bleiben | Melden (MYS-06-16), „Ich mache mit“ (MYS-06-17) und „Bearbeiten“/„Löschen“ (MYS-06-18) funktionieren unverändert | § 5.2 Punkt 7 nennt „Blockieren“ bedienbar und nur „Beitritt“/„Danke“ weiter „folgt“ |
| Unterlagen | § 5 nennt „Blockieren“ bedienbar und trägt `[ENT]` (E-MYS-71, E-MYS-72); Kopf trägt Fassung 0.15, Stand 27.12.2026 | § 4 und § 6–§ 15 bleiben inhaltlich unverändert; keine Endpunktdatei außer `MeldeEndpunkte.cs` angefasst |

**Ausgeschlossen:** kein „Beitritt“, kein „Danke“; keine Ansicht A5, A7 oder A10 als eigene Seite; kein
Anlegen eines Beitrags aus A3 heraus; kein SignalR, keine Echtzeit, keine Installation/PWA; keine Änderung
an `README.md`, `datastructure.md`, `abbildung-rwi.md`, `docs/entscheidungen.md`,
`docs/wp-06-pruefprotokoll.md` oder `docs/01-mys-schnittstelle.md`; keine neue Tabelle, keine Schema- oder
Migrationsänderung; keine Änderung an `BeitragEndpunkte.cs`, `HilfeEndpunkte.cs`, `KontoEndpunkte.cs`,
`InitiativeEndpunkte.cs`, `KontaktEndpunkte.cs`, `SperreRepository.cs` oder anderen Endpunktdateien; keine
Umbenennung von Wegen oder Antwortfeldern; kein RWI-Aufruf, keine Git-Befehle, keine fremden Server. Nur bei
echt offener fachlicher Frage selbst entscheiden und in `docs/entscheidungen.md` protokollieren.

**Prüfung am Ende:** `dotnet build Mys.slnx`; `dotnet test --solution Mys.slnx` mit eigener
Prüfdatenbank (`MYS_TEST_CONNECTION`, Container `mys-mys-db-1`, Port 5435). Die Rolle `mys` hat oft
kein nutzbares Passwort — vor dem Lauf selbst setzen:
`docker exec mys-mys-db-1 psql -U mys -d postgres -c "ALTER USER mys PASSWORD '<wert>';"` und genau
diesen Wert in `MYS_TEST_CONNECTION` verwenden. Derzeit sind 317 Prüffälle grün (von Hermes
reproduziert: 317 gesamt, 317 erfolgreich, 0 übersprungen); die neuen kommen hinzu. Ausgelassene Tests
getrennt melden. Bericht in `BERICHT.md` mit Kennung **MYS-06-19**, danach Stopp.
