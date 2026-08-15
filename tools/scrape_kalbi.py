# -*- coding: utf-8 -*-
"""
Pobiera bazę imienin i świąt nietypowych z kalbi.pl i zapisuje do data/*.json.
Uruchamiane RĘCZNIE, jednorazowo (lub przy odświeżaniu bazy).
Aplikacja w runtime nie łączy się z siecią - korzysta z wygenerowanych plików.

Źródła:
  https://www.kalbi.pl/kalendarz-imienin
  https://www.kalbi.pl/kalendarz-swiat-nietypowych
"""
import json
import os
import re
import sys
import time
import urllib.request
from html import unescape

BASE = "https://www.kalbi.pl/"
UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Przypominajka/1.0 (jednorazowy import danych)"

MONTHS = [
    ("styczen", 1), ("luty", 2), ("marzec", 3), ("kwiecien", 4),
    ("maj", 5), ("czerwiec", 6), ("lipiec", 7), ("sierpien", 8),
    ("wrzesien", 9), ("pazdziernik", 10), ("listopad", 11), ("grudzien", 12),
]

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA = os.path.join(ROOT, "data")


def fetch(url, retries=3):
    for attempt in range(retries):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA})
            with urllib.request.urlopen(req, timeout=30) as r:
                return r.read().decode("utf-8", errors="replace")
        except Exception as e:
            if attempt == retries - 1:
                raise
            print(f"  ponawiam ({e})", file=sys.stderr)
            time.sleep(2 + attempt * 2)


def strip_tags(s):
    return unescape(re.sub(r"<[^>]+>", "", s)).strip()


def clean_names(raw):
    out = []
    for part in re.split(r"[,;]", raw):
        n = part.strip().strip(".")
        # odsiew resztek UI ("+8", "Zobacz", puste)
        if not n or len(n) > 40 or re.search(r"\d", n):
            continue
        if n.lower() in ("i", "oraz", "wiecej", "więcej"):
            continue
        if n not in out:
            out.append(n)
    return out


def scrape_imieniny():
    result = {}
    for slug, num in MONTHS:
        url = f"{BASE}kalendarz-imienin-{slug}"
        print(f"[imieniny] {url}")
        html = fetch(url)
        cards = re.split(r'<div class="imcal-card[ "]', html)[1:]
        found = 0
        for card in cards:
            mday = re.search(r'imcal-card__num.*?>\s*(\d{1,2})\s*<', card, re.S)
            if not mday:
                continue
            day = int(mday.group(1))
            names = []
            mmain = re.search(r'<div class="imcal-card__names">(.*?)</div>', card, re.S)
            if mmain:
                names += clean_names(strip_tags(re.sub(r"<button.*?</button>", "", mmain.group(1), flags=re.S)))
            mextra = re.search(r'<div class="imcal-card__extra-names">(.*?)</div>', card, re.S)
            if mextra:
                names += clean_names(strip_tags(mextra.group(1)))
            dedup = []
            for n in names:
                if n not in dedup:
                    dedup.append(n)
            if dedup:
                result[f"{num:02d}-{day:02d}"] = dedup
                found += 1
        print(f"          dni: {found}")
        time.sleep(1.0)
    return result


def scrape_swieta():
    result = {}
    for slug, num in MONTHS:
        url = f"{BASE}kalendarz-swiat-nietypowych-{slug}"
        print(f"[swieta]   {url}")
        html = fetch(url)
        arts = re.split(r'<article class="unusual-day"', html)[1:]
        found = 0
        for art in arts:
            mid = re.search(r'id="(\d{1,2})"', art)
            if not mid:
                continue
            day = int(mid.group(1))
            titles = []
            for m in re.finditer(r"<h3>\s*<a[^>]*>(.*?)</a>\s*</h3>", art, re.S):
                t = strip_tags(m.group(1))
                t = re.sub(r"\s+", " ", t)
                if t and t not in titles:
                    titles.append(t)
            if titles:
                key = f"{num:02d}-{day:02d}"
                result.setdefault(key, [])
                for t in titles:
                    if t not in result[key]:
                        result[key].append(t)
                found += 1
        print(f"          dni: {found}")
        time.sleep(1.0)
    return result


def validate(name, d, min_days):
    problems = []
    if len(d) < min_days:
        problems.append(f"{name}: tylko {len(d)} dni (oczekiwano >= {min_days})")
    for k, v in d.items():
        if not re.fullmatch(r"\d{2}-\d{2}", k):
            problems.append(f"{name}: zly klucz {k}")
        if not v:
            problems.append(f"{name}: pusty wpis {k}")
    return problems


def main():
    os.makedirs(DATA, exist_ok=True)
    im = scrape_imieniny()
    sw = scrape_swieta()

    problems = validate("imieniny", im, 360) + validate("swieta", sw, 300)
    if "02-29" not in im:
        im["02-29"] = im.get("02-28", ["Roman", "Antonina"])
        print("UWAGA: brak 29 lutego w imieninach - uzupelniono z 28 lutego")

    for p in problems:
        print("PROBLEM: " + p, file=sys.stderr)

    with open(os.path.join(DATA, "imieniny.json"), "w", encoding="utf-8") as f:
        json.dump(im, f, ensure_ascii=False, indent=0, sort_keys=True)
    with open(os.path.join(DATA, "swieta.json"), "w", encoding="utf-8") as f:
        json.dump(sw, f, ensure_ascii=False, indent=0, sort_keys=True)

    print(f"\nOK. imieniny: {len(im)} dni, swieta nietypowe: {len(sw)} dni -> {DATA}")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
