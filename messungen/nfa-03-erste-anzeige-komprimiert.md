# NFA-03 · Erste Anzeige komprimiert (WP-08b, MYS-08-02)

## Aufbau

- `Mys.Api` im Release-Build auf `http://127.0.0.1:5080`, ohne `RwiAdresse`.
- Summiert werden die für die **erste Anzeige** tatsächlich geladenen Dateien der Startseite **ohne Bilder**, sequentiell:
  `index.html`, `app.css`, `app.js`, `js/pwa.js`, `manifest.webmanifest`,
  `lib/bootstrap/bootstrap.min.css`, `lib/alpinejs/alpine.min.js`.
- Nicht mehr zur ersten Anzeige gehören die nach der ersten Anzeige geladenen Skripte
  `lib/signalr/signalr.min.js`, `js/echtzeit.js` und `lib/bootstrap/bootstrap.bundle.min.js`
  (E-MYS-109, WP-08b). Der Echtzeit-Hinweis bleibt erhalten.
- Langsame Leitung nachgestellt mit `curl --limit-rate 50000` (50.000 Bytes/s ≈ 400 kbit/s), je Datei einzeln, sequentiell.
- Komprimiert mit `curl --compressed` (`Accept-Encoding: gzip, br`), zusätzlich unkomprimiert ohne `Accept-Encoding`.
- 5 Läufe je Betriebsart; je Lauf Bytes und Zeit summiert.

## Reproduktionsbefehl

```sh
sh messungen/messlauf.sh
```

Einzeln (bei laufender API): `sh messungen/nfa-03-erste-anzeige-komprimiert.sh`.

## Rohausgabe (Auszug aus `messungen/rohausgabe.txt`)

```
=== NFA-03 Erste Anzeige komprimiert ===
Drosselung: curl --limit-rate 50000 (Bytes/s), sequentiell, ohne Bilder
Dateien (erste Anzeige): index.html app.css app.js js/pwa.js manifest.webmanifest lib/bootstrap/bootstrap.min.css lib/alpinejs/alpine.min.js

=== Content-Encoding-Beleg ===
index.html: Content-Encoding: br
lib/bootstrap/bootstrap.min.css: Content-Encoding: br
app.js: Content-Encoding: br
lib/alpinejs/alpine.min.js: Content-Encoding: br

=== Komprimiert (curl --compressed) ===
Lauf;bytes_summe;zeit_summe_s
1;80652;0.514882
2;80652;0.515458
3;80652;0.523417
4;80652;0.514047
5;80652;0.514165

=== Unkomprimiert (ohne Accept-Encoding) ===
Lauf;bytes_summe;zeit_summe_s
1;317890;5.010300
2;317890;5.011662
3;317890;5.009374
4;317890;5.008449
5;317890;5.010228
```

## Ist-Soll-Vergleich

| Größe | Soll | Ist (Spanne) | Bewertung |
|---|---|---|---|
| ausgelieferte Bytes (ohne Bilder, komprimiert) | ≤ 200 KB | 80.652 Bytes (≈ 78,8 KiB) | **eingehalten** |
| erste Anzeige auf langsamer Leitung (komprimiert) | ≤ 1 s | 0,51–0,52 s bei 50.000 Bytes/s | **eingehalten** |
| ausgelieferte Bytes (ohne Bilder, unkomprimiert) | — | 317.890 Bytes (≈ 310,4 KiB) | Vergleichswert |
| erste Anzeige auf langsamer Leitung (unkomprimiert) | — | 5,01 s bei 50.000 Bytes/s | Vergleichswert |

- `Content-Encoding: br` (Brotli) für die statisch ausgelieferten Dateien belegt; ohne `Accept-Encoding` kein `Content-Encoding`.
- Kompression mit Rahmenwerk-Mitteln (`UseResponseCompression`, Brotli/Gzip), kein neues Fremdpaket, keine fremde Adresse (NFA-04 unverändert eingehalten).

## Ehrliche Lesart

- Das Soll NFA-03 ist mit den kleinsten Mitteln **erreicht**: 80.652 Bytes komprimiert und 0,51–0,52 s auf 50.000 Bytes/s. Die unkomprimierte Auslieferung derselben Dateien läge bei 317.890 Bytes und 5,01 s.
- Die Messung ist sequentiell, ohne Parallelität und ohne HTTP/2; ein Browser kann schneller sein. Die Byte-Menge ist direkt gemessen.
- Grenze der Messung: synthetische Drosselung per `curl`, kein echter Browser, kein Lasttest der fertigen Anlage. Die Messung belegt die Richtung, nicht die Endwerte.
