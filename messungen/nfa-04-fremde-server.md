# NFA-04 · Keine fremden Server (WP-08a, MYS-08-01)

## Aufbau

- `Mys.Api` im Release-Build auf `http://127.0.0.1:5080`, ohne `RwiAdresse`.
- Die ausgelieferten Dateien der Startseite werden per `curl` geladen und nach `https?://` durchsucht:
  `index.html`, `app.css`, `app.js`, `js/pwa.js`, `js/echtzeit.js`, `manifest.webmanifest`,
  `lib/bootstrap/bootstrap.min.css`, `lib/bootstrap/bootstrap.bundle.min.js`,
  `lib/signalr/signalr.min.js`, `lib/alpinejs/alpine.min.js`.
- Prozentkodierte Namensräume (`http%3A//`) werden getrennt gelistet und als **kein Fremdaufruf** gekennzeichnet.

## Reproduktionsbefehl

```sh
sh messungen/messlauf.sh
```

Einzeln (bei laufender API): `sh messungen/nfa-04-fremde-server.sh`.

## Rohausgabe (Auszug aus `messungen/rohausgabe.txt`)

```
=== NFA-04 Fremde Server ===
index.html: keine fremde Adresse (https?://)
app.css: keine fremde Adresse (https?://)
app.js: keine fremde Adresse (https?://)
js/pwa.js: keine fremde Adresse (https?://)
js/echtzeit.js: keine fremde Adresse (https?://)
manifest.webmanifest: keine fremde Adresse (https?://)
lib/bootstrap/bootstrap.min.css: keine fremde Adresse (https?://)
lib/bootstrap/bootstrap.min.css: prozentkodierter Namensraum (http%3A//, kein Fremdaufruf):
  http%3A//www.w3.org/2000/svg
lib/bootstrap/bootstrap.bundle.min.js: keine fremde Adresse (https?://)
lib/signalr/signalr.min.js: keine fremde Adresse (https?://)
lib/alpinejs/alpine.min.js: keine fremde Adresse (https?://)
```

## Ist-Soll-Vergleich

| Prüfung | Soll | Ist | Bewertung |
|---|---|---|---|
| fremde Adressen (`https?://`) in den ausgelieferten Startseitendateien | keine | keine Treffer | eingehalten |
| prozentkodierter SVG-Namensraum | kein Fremdaufruf | `http%3A//www.w3.org/2000/svg` in `bootstrap.min.css` (23 Vorkommen) | als Namensraum gekennzeichnet, kein Fremdaufruf |

## Ehrliche Lesart

- Der Befund stützt die Aussage, dass die ausgelieferten statischen Dateien der Startseite keine fremde Adresse enthalten und damit kein CDN, keine fremde Schriftart, keine Statistik und kein Zählpixel eingebunden ist.
- Der Befund stützt **nicht** einen vollständigen Netzwerk-Mitschnitt im Browser: Geprüft wurde per Textsuche in den ausgelieferten Dateien, nicht per Browser-Netzwerkprotokoll. Die API-Aufrufe der Seite sind relativ zur eigenen Adresse; die RWI-Erreichbarkeit prüft der Dienst serverseitig, nicht der Browser.
- Grenze der Messung: synthetische Textsuche in den ausgelieferten Dateien, kein echter Browser, kein Lasttest der fertigen Anlage. Die Messung belegt die Richtung, nicht die Endwerte.
