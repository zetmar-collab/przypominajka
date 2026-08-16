# -*- coding: utf-8 -*-
"""
Generuje komplet grafik wymaganych przez pakiet MSIX / Microsoft Store.
Wynik: packaging/Assets/*.png  (bez zewnetrznych bibliotek)

Rysunek pochodzi z tools/make_icon.py - ta sama ikona co w .exe.
"""
import os
import struct
import sys
import zlib

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_icon import draw, png  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "packaging", "Assets")

TLO = (255, 255, 255)          # kafelki Store nie moga byc przezroczyste w podgladzie
SKALE = [100, 125, 150, 200, 400]

# nazwa bazowa -> (szerokosc, wysokosc) w skali 100%
KAFLE = {
    "Square44x44Logo": (44, 44),
    "Square71x71Logo": (71, 71),
    "Square150x150Logo": (150, 150),
    "Square310x310Logo": (310, 310),
    "Wide310x150Logo": (310, 150),
    "StoreLogo": (50, 50),
    "SplashScreen": (620, 300),
}

# dodatkowe rozmiary ikony na pasku zadan / w liscie aplikacji
TARGETSIZE = [16, 24, 32, 48, 256]


def plotno(w, h, przezroczyste=False):
    tlo = (0, 0, 0, 0) if przezroczyste else (*TLO, 255)
    return [[tlo] * w for _ in range(h)]


def wstaw(plotno_px, glif, ox, oy):
    """Nakłada glif (RGBA) na płótno z prostym alpha-blendingiem."""
    h = len(glif)
    w = len(glif[0])
    for y in range(h):
        for x in range(w):
            r, g, b, a = glif[y][x]
            if a == 0:
                continue
            py, px = oy + y, ox + x
            if not (0 <= py < len(plotno_px) and 0 <= px < len(plotno_px[0])):
                continue
            if a == 255:
                plotno_px[py][px] = (r, g, b, 255)
            else:
                dr, dg, db, da = plotno_px[py][px]
                k = a / 255.0
                plotno_px[py][px] = (
                    int(r * k + dr * (1 - k)),
                    int(g * k + dg * (1 - k)),
                    int(b * k + db * (1 - k)),
                    max(da, a),
                )


def kafel(w, h, przezroczyste=False, wypelnienie=0.62):
    """Kafel z wycentrowanym glifem zajmującym `wypelnienie` krótszego boku."""
    bok = max(8, int(min(w, h) * wypelnienie))
    glif = draw(bok)
    px = plotno(w, h, przezroczyste)
    wstaw(px, glif, (w - bok) // 2, (h - bok) // 2)
    return px


def zapisz(nazwa, w, h, przezroczyste=False, wypelnienie=0.62):
    px = kafel(w, h, przezroczyste, wypelnienie)
    dane = png_prostokat(px, w, h)
    sciezka = os.path.join(OUT, nazwa)
    with open(sciezka, "wb") as f:
        f.write(dane)
    return sciezka


def png_prostokat(px, w, h):
    """png() z make_icon.py obsluguje tylko kwadraty - tu wersja W x H."""
    raw = b"".join(b"\x00" + b"".join(struct.pack("4B", *p) for p in row) for row in px)

    def chunk(tag, data):
        c = tag + data
        return struct.pack(">I", len(data)) + c + struct.pack(">I", zlib.crc32(c) & 0xFFFFFFFF)

    return (b"\x89PNG\r\n\x1a\n"
            + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(raw, 9))
            + chunk(b"IEND", b""))


def main():
    os.makedirs(OUT, exist_ok=True)
    ile = 0

    for baza, (w, h) in KAFLE.items():
        for skala in SKALE:
            sw = max(1, round(w * skala / 100))
            sh = max(1, round(h * skala / 100))
            zapisz(f"{baza}.scale-{skala}.png", sw, sh)
            ile += 1
        # wersja bez sufiksu skali (fallback dla starszych narzedzi)
        zapisz(f"{baza}.png", w, h)
        ile += 1

    # ikony aplikacji w konkretnych rozmiarach + wersje bez podkladki
    for ts in TARGETSIZE:
        zapisz(f"Square44x44Logo.targetsize-{ts}.png", ts, ts, wypelnienie=0.86)
        zapisz(f"Square44x44Logo.targetsize-{ts}_altform-unplated.png", ts, ts,
               przezroczyste=True, wypelnienie=0.86)
        ile += 2

    print(f"OK: {ile} plikow -> {OUT}")


if __name__ == "__main__":
    main()
