# NFA-03 · Erste Anzeige (WP-08a, MYS-08-01)

## Aufbau

- `Mys.Api` im Release-Build auf `http://127.0.0.1:5080`, ohne `RwiAdresse`.
- Summiert werden die tatsächlich geladenen Dateien der Startseite **ohne Bilder**, sequentiell:
  `index.html`, `app.css`, `app.js`, `js/pwa.js`, `js/echtzeit.js`, `manifest.webmanifest`,
  `lib/bootstrap/bootstrap.min.css`, `lib/bootstrap/bootstrap.bundle.min.js`,
  `lib/signalr/signalr.min.js`, `lib/alpinejs/alpine.min.js`.
- Langsame Leitung nachgestellt mit `curl --limit-rate 50000` (50.000 Bytes/s ≈ 400 kbit/s), je Datei einzeln, sequentiell.
- 5 Läufe; je Lauf Bytes und Zeit summiert.

## Reproduktionsbefehl

```sh
sh messungen/messlauf.sh
```

Einzeln (bei laufender API): `sh messungen/nfa-03-erste-anzeige.sh`.

## Rohausgabe (Auszug aus `messungen/rohausgabe.txt`)

```
=== NFA-03 Erste Anzeige ===
Drosselung: curl --limit-rate 50000 (Bytes/s), sequentiell, ohne Bilder
Dateien: index.html app.css app.js js/pwa.js js/echtzeit.js manifest.webmanifest lib/bootstrap/bootstrap.min.css lib/bootstrap/bootstrap.bundle.min.js lib/signalr/signalr.min.js lib/alpinejs/alpine.min.js
Lauf;bytes_summe;zeit_summe_s
1;452119;7.039584
2;452119;7.020199
3;452119;7.032194
4;452119;7.022418
5;452119;7.020010
```

## Ist-Soll-Vergleich

| Größe | Soll | Ist (Spanne) | Bewertung |
|---|---|---|---|
| ausgelieferte Bytes (ohne Bilder) | ≤ 200 KB | 452.119 Bytes (≈ 441,5 KiB) | **verfehlt** |
| erste Anzeige auf langsamer Leitung | ≤ 1 s | 7,02–7,04 s bei 50.000 Bytes/s | **verfehlt** |

Größenanteile (Bytes): `bootstrap.min.css` 232.832, `bootstrap.bundle.min.js` 80.680, `signalr.min.js` 47.658, `alpine.min.js` 44.742, `app.js` 17.835, `index.html` 12.535, `pwa.js` 7.434, `echtzeit.js` 6.798, `app.css` 877, `manifest.webmanifest` 728.

## Ehrliche Lesart

- Das Ziel ist **verfehlt**, nicht schöngerechnet: Die Startseite liefert ohne Bilder 452.119 Bytes aus; allein `bootstrap.min.css` überschreitet mit 232.832 Bytes die 200-KB-Grenze. Auf 50.000 Bytes/s dauert die sequentielle Ladung rund 7 s.
- Der Befund stützt **nicht** eine Aussage über die reale Ladezeit im Browser: Die Messung ist sequentiell, ohne Parallelität, ohne HTTP/2 und ohne Kompression; ein Browser kann schneller sein. Die ausgelieferte Byte-Menge ohne Bilder ist dagegen direkt gemessen.
- Grenze der Messung: synthetische Drosselung per `curl`, kein echter Browser, kein Lasttest der fertigen Anlage. Die Messung belegt die Richtung, nicht die Endwerte.
