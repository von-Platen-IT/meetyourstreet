#!/usr/bin/env python3
"""Erzeugt die PWA-Symbole aus der Bildmarke (E-MYS-100, WP-06c).

Einmaliger Erzeuger, Pillow, kein Netz, keine neue Baukette.
Die erzeugten PNGs werden mitgeliefert; die Seite haengt nicht vom Erzeuger ab.
"""
from pathlib import Path

from PIL import Image, ImageDraw

BLAU = (13, 110, 253, 255)   # #0d6efd (Bootstrap-Primaer)
WEISS = (255, 255, 255, 255)
SKALA = 4  # Ueberabtastung fuer glatte Kanten

ZIEL = Path(__file__).resolve().parent.parent / "src" / "Mys.Web" / "wwwroot" / "icons"


def motiv(draw, s, faktor=1.0):
    """Zeichnet das weisse Haus-/Straszenmotiv, zentriert, optional verkleinert."""
    k = s / 512.0

    def p(x, y):
        cx = cy = 256.0
        return ((cx + (x - cx) * faktor) * k, (cy + (y - cy) * faktor) * k)

    # Dach
    draw.polygon([p(256, 110), p(110, 250), p(402, 250)], fill=WEISS)
    # Koerper
    x0, y0 = p(150, 250)
    x1, y1 = p(362, 400)
    draw.rectangle([x0, y0, x1, y1], fill=WEISS)
    # Tuer (Aussparung)
    tx0, ty0 = p(228, 300)
    tx1, ty1 = p(284, 400)
    draw.rectangle([tx0, ty0, tx1, ty1], fill=BLAU)
    # Strasze
    sx0, sy0 = p(110, 420)
    sx1, sy1 = p(402, 448)
    draw.rectangle([sx0, sy0, sx1, sy1], fill=WEISS)
    # Mittellinie der Strasze (Aussparung)
    for i in range(4):
        mx0 = 130 + i * 70
        mx1 = mx0 + 40
        a = p(mx0, 430)
        b = p(mx1, 438)
        draw.rectangle([a[0], a[1], b[0], b[1]], fill=BLAU)


def erzeuge(groesse, name, maskierbar=False, rund=True):
    s = groesse * SKALA
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    if rund:
        draw.rounded_rectangle([0, 0, s - 1, s - 1], radius=int(s * 96 / 512), fill=BLAU)
    else:
        draw.rectangle([0, 0, s - 1, s - 1], fill=BLAU)
    motiv(draw, s, 0.8 if maskierbar else 1.0)
    img = img.resize((groesse, groesse), Image.LANCZOS)
    img.save(ZIEL / name, "PNG")


def main():
    ZIEL.mkdir(parents=True, exist_ok=True)
    erzeuge(192, "icon-192.png", maskierbar=False, rund=True)
    erzeuge(512, "icon-512.png", maskierbar=False, rund=True)
    erzeuge(192, "maskable-192.png", maskierbar=True, rund=False)
    erzeuge(512, "maskable-512.png", maskierbar=True, rund=False)
    erzeuge(180, "apple-touch-icon.png", maskierbar=False, rund=False)


if __name__ == "__main__":
    main()
