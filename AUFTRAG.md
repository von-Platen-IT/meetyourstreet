# Auftrag an Zoo Code

Kennung: MYS-09-08
Freigabe: BEREIT
Auto-Weiter: JA

## WP-09l · Stufe-1-Durchlauf über die Schnittstelle: Hilfe, Gruppe mit Termin, Gespräch, Melden/Blockieren

Rolle: **Prüf- und Nachweisarbeit**. Kein Programmcode, keine Schemaänderung. `MYS-09-07` ist bestanden
(eigene Prüfung: `dotnet build Mys.slnx` 0 Warnungen/0 Fehler, `dotnet test --solution Mys.slnx`
**404/404 grün**; `Set-Cookie` über `http` **ohne** `secure`, `httponly` und `samesite` gesetzt, und
derselbe Cookie trägt danach `GET /api/mys/v1/konto` mit **200**; `FASSUNG = 'v4'` unverändert).

**Stand der Testinstanz (von Hermes gesetzt, bitte nicht ändern):** `mys-demo` hört auf
`127.0.0.1:5088` **und** `100.84.91.21:5088`; `MeetYourStreet__Heimatadresse` ist
`http://100.84.91.21:5088`, damit die Testbetrieb-Links von jedem Gerät im Tailnet gültig sind.
`meta` antwortet `{"mys":true,"rwi":true}`; `rwi-demo` läuft.

Über die laufende Instanz ist bisher belegt: Registrierung → Bestätigung → Anmeldung →
Ortsbestätigung → Aushang (E-MYS-134). **Nicht** belegt sind vier Wege, die die Abnahme tragen:
Hilfe mit Zusage, Gruppe mit Terminwahl und öffentlicher Vorschau, privates Einzelgespräch,
Melden/Blockieren.

### Ziel

Ein Durchlaufprotokoll `docs/wp-09l-durchlauf.md`, das diese vier Wege **über die HTTP-Schnittstelle
der laufenden Testinstanz** nachfährt, mit Anfrage, Antwortstatus und der geprüften Wirkung. Jede
Abweichung ist ein **Befund** (mit wörtlicher Antwort und Fundstelle in `docs/01-mys-schnittstelle.md`,
`datastructure.md` oder `uistructure.md`) — nicht stillschweigend beheben.

### Erlaubte Änderungen

- `docs/wp-09l-durchlauf.md` (**neu**): Aufbau, Aufrufe je Schritt, Statuscodes, Wirkungsprobe,
  Abweichungen/Befunde, was nicht geprüft wurde.
- `docs/08-abnahmeprotokoll.md`: **nur** Verweiszeilen auf das neue Protokoll bei den bereits
  vorhandenen Anforderungen (keine Statusänderung ohne Beleg).
- `BERICHT.md`.
- Prüfskript **außerhalb** des Projekts: `/home/bernd/mys-demo/durchlauf0908.py` (Python 3, nur
  Standardbibliothek; Passwörter nur in dieser Datei, nicht im Protokoll und nicht im Bericht).

### Ausgeschlossen

`src/`, `tests/`, `db/`, `src/Mys.Web/wwwroot/sw.js`, `scripts/`, `demo.env`, RWI und Bürgerlobby,
jede Schema- oder Programmänderung, jede Änderung an `docs/entscheidungen.md` (führt Hermes).

### Schritte (je Schritt nur die nötigen Aufrufe, keine Oberfläche)

1. **Zwei frische Konten** über `POST /api/mys/v1/konto/registrierung` (Testbetrieb liefert
   `bestaetigungsLink`); Ortsbestätigung über `GET /api/mys/v1/konto` → `ortsbestaetigungId` →
   `POST /api/mys/v1/konto/ortsbestaetigung`. Orte im Kreis Heinsberg, vorher per SQL gegen `ort_plz`
   prüfen (`feature_class='P'`). Konten A und B getrennt führen (eigene Sitzungscookies).
2. **Hilfe und Zusage:** A legt eine Nachbarschaftshilfe an, B sagt zu, B nimmt die Zusage zurück,
   B sagt ein zweites Mal zu → die doppelte Betätigung darf keine zweite Zusage erzeugen. Erwartete
   Codes aus `docs/01-mys-schnittstelle.md` belegen, nicht raten.
3. **Gruppe mit Termin:** A legt eine gemeinsame Aktion an, B tritt bei, A legt eine Terminwahl an,
   B stimmt ab, B tritt aus. Danach die **öffentliche Vorschau** desselben Themas abrufen und
   belegen, dass Teilnehmerliste, Stimmen und Austritt **nicht** darin stehen (nur das öffentliche
   Ergebnis).
4. **Privates Einzelgespräch:** A bittet B um ein Einzelgespräch zu einem Beitrag → B lehnt ab;
   Gegenprobe: A kann nicht schreiben (erwarteter Fehlercode). Zweite Anfrage zu einem anderen
   Beitrag → B stimmt zu; A und B tauschen je eine Nachricht. Belegen, dass die öffentliche Antwort
   auf den Beitrag **keine** private Freigabe erteilt.
5. **Melden/Blockieren:** B meldet einen Beitrag; B blockiert A. Gegenprobe: was A danach sieht und
   was nicht (nach `datastructure.md`/`uistructure.md`, nicht nach Vermutung).
6. **RWI-Grenze:** `GET /api/v1/feed` des RWI-Demos (mit `lat`/`lon`) zeigt den veröffentlichten
   Aushang, aber **keine** Gruppe, keine Teilnehmer, keine Abstimmung, keine Meldung und keine
   private Nachricht. Nur lesen, nichts im RWI schreiben außer dem, was mys selbst beim Aushang tut.

### Nachweise

- `dotnet build Mys.slnx` (0 Warnungen/0 Fehler) und `dotnet test --solution Mys.slnx` mit eigener
  Prüfdatenbank (Container `mys-mys-db-1`, Port 5435; Passwort vorher per
  `docker exec … psql -U mys -d postgres -c "ALTER USER mys PASSWORD …"` setzen). Stand vorher:
  **404 gesamt, alle grün**; Zahl nennen.
- `grep -l "DROP[[:space:]]*TABLE IF EXISTS" tests/Mys.Tests/*.cs | wc -l` unverändert (keine neue
  Tabelle).
- `FASSUNG` in `src/Mys.Web/wwwroot/sw.js` unverändert (`'v4'`), keine Positivlisten-Datei geändert —
  ausdrücklich im Bericht feststellen.
- Im Protokoll **keine** Passwörter, Token oder Cookie-Werte; Konten nur mit E-Mail und Anzeigename.

### Abnahme

Kurzbericht mit Testzahl, den vier gefahrenen Wegen samt Ergebnis je Weg, den gefundenen Abweichungen
(oder ausdrücklich „keine"), der Feststellung „`FASSUNG` unverändert, keine Positivlisten-Datei
geändert" und dem Hinweis, welche Schritte nicht prüfbar waren und warum. Bericht in `BERICHT.md`,
danach Stopp.
