# -*- coding: utf-8 -*-
"""Generuje src/Przypominajka/app.ico (bez zewnetrznych bibliotek)."""
import os, struct, zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "src", "Przypominajka", "app.ico")

ACCENT = (37, 99, 235)      # niebieski
ACCENT_D = (29, 78, 216)
WHITE = (255, 255, 255)
RED = (220, 38, 38)


def draw(size):
    px = [[(0, 0, 0, 0)] * size for _ in range(size)]
    s = size
    m = max(1, s // 16)                       # margines
    r = max(2, s // 6)                        # promien zaokraglenia
    x0, y0, x1, y1 = m, m + max(1, s // 12), s - m - 1, s - m - 1

    def inside(x, y):
        if x < x0 or x > x1 or y < y0 or y > y1:
            return False
        for cx, cy in ((x0 + r, y0 + r), (x1 - r, y0 + r), (x0 + r, y1 - r), (x1 - r, y1 - r)):
            if (x < x0 + r) == (cx == x0 + r) and (y < y0 + r) == (cy == y0 + r):
                if (x < x0 + r or x > x1 - r) and (y < y0 + r or y > y1 - r):
                    if (x - cx) ** 2 + (y - cy) ** 2 > r * r:
                        return False
        return True

    head = y0 + max(3, s // 4)
    maska = [[inside(x, y) for x in range(s)] for y in range(s)]
    for y in range(s):
        for x in range(s):
            if maska[y][x]:
                px[y][x] = (*(ACCENT if y <= head else WHITE), 255)

    # obrys - bez niego biały korpus kalendarza znika na białym tle kafelka Store
    t = max(1, s // 22)
    for y in range(s):
        for x in range(s):
            if not maska[y][x]:
                continue
            brzeg = False
            for dy in range(-t, t + 1):
                for dx in range(-t, t + 1):
                    ny, nx = y + dy, x + dx
                    if not (0 <= ny < s and 0 <= nx < s) or not maska[ny][nx]:
                        brzeg = True
                        break
                if brzeg:
                    break
            if brzeg:
                px[y][x] = (*ACCENT_D, 255)

    # kolczyki kalendarza
    for cx in (x0 + (x1 - x0) // 3, x0 + 2 * (x1 - x0) // 3):
        for y in range(max(0, y0 - max(1, s // 12)), y0 + max(1, s // 24) + 1):
            for x in range(cx - max(1, s // 24), cx + max(1, s // 24) + 1):
                if 0 <= x < s and 0 <= y < s:
                    px[y][x] = (*ACCENT_D, 255)

    # czerwona kropka = przypomnienie
    dr = max(2, s // 7)
    dcx, dcy = x1 - dr, y1 - dr
    for y in range(s):
        for x in range(s):
            if (x - dcx) ** 2 + (y - dcy) ** 2 <= dr * dr:
                px[y][x] = (*RED, 255)
    return px


def png(px, size):
    raw = b"".join(b"\x00" + b"".join(struct.pack("4B", *p) for p in row) for row in px)

    def chunk(tag, data):
        c = tag + data
        return struct.pack(">I", len(data)) + c + struct.pack(">I", zlib.crc32(c) & 0xFFFFFFFF)

    return (b"\x89PNG\r\n\x1a\n"
            + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(raw, 9))
            + chunk(b"IEND", b""))


def main():
    sizes = [16, 24, 32, 48, 64, 128, 256]
    imgs = [(s, png(draw(s), s)) for s in sizes]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    header = struct.pack("<HHH", 0, 1, len(imgs))
    offset = 6 + 16 * len(imgs)
    entries, blobs = b"", b""
    for s, data in imgs:
        entries += struct.pack("<BBBBHHII", s if s < 256 else 0, s if s < 256 else 0,
                               0, 0, 1, 32, len(data), offset)
        offset += len(data)
        blobs += data
    with open(OUT, "wb") as f:
        f.write(header + entries + blobs)
    print("OK ->", OUT)


if __name__ == "__main__":
    main()
