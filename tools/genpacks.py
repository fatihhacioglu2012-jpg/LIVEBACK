#!/usr/bin/env python3
"""LIVEBACK yerel paket üreteci.

Kullanım:  python3 tools/genpacks.py
Çıktı:     src/Liveback/packs/*.livepack  (zip biçiminde paket dosyaları)

Bir .livepack dosyası:
  manifest.json            -> sahne tanımı (ad, fps, renkler, katmanlar, efektler)
  frames/<ad>_<NN>.txt     -> karakter kareleri (manifest'te {i} ile eşleşir)
"""
import io
import json
import math
import os
import random
import zipfile

import colorsys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "src", "Liveback", "packs")

GW, GH = 240, 67
RAMP = " .·:;+=xX#"
DENSERAMP = "  ...,,,--~~:;=+*?##"

def hexlerp(a, b, t):
    a = [int(a[i:i+2], 16) for i in (1, 3, 5)]
    b = [int(b[i:i+2], 16) for i in (1, 3, 5)]
    return "#" + "".join(f"{round(x + (y - x) * t):02X}" for x, y in zip(a, b))

def ramp_colors(ramp, c_from, c_to):
    return {ch: hexlerp(c_from, c_to, i / max(1, len(ramp) - 1)) for i, ch in enumerate(ramp)}

def pad(frame):
    frame = list(frame)
    w = max((len(l) for l in frame), default=0)
    return [l.ljust(w) for l in frame]

def to_text(frame):
    return "\n".join(pad(frame)) + "\n"

def write_pack(pack_id, manifest, frames):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, pack_id + ".livepack")
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        z.writestr("manifest.json", json.dumps(manifest, indent=2, ensure_ascii=False))
        for name, text in frames.items():
            z.writestr(name, text)
    print("wrote", path, f"({os.path.getsize(path)} bytes)")


# ---------------------------------------------------------------- let it happen
def gen_let_it_happen():
    n = 24
    frames = {}
    for f in range(n):
        t = f / n * 2 * math.pi
        rows = []
        for y in range(GH):
            row = []
            for x in range(GW):
                dx = (x - GW / 2) / (GW / 2)
                dy = (y - GH / 2) / (GH / 2)
                dx *= 1.9
                r = math.hypot(dx, dy)
                th = math.atan2(dy, dx)
                v = math.sin(r * 6.5 - th * 3.0 + t)
                fade = max(0.0, 1.0 - r * 0.75)
                v = (v + 1) / 2 * fade
                idx = int(v * (len(RAMP) - 1) + 0.5)
                row.append(RAMP[idx])
            rows.append("".join(row))
        frames[f"frames/swirl_{f:02d}.txt"] = to_text(rows)

    lyric = "♪  Let it happen, let it happen  ♪        TAME IMPALA — CURRENTS        "
    frames["frames/lyrics_00.txt"] = to_text([lyric])

    ramp_map = ramp_colors(RAMP, "#15122a", "#cfc4ff")
    # en parlak karakteri altın yap (Currents kapağındaki turuncu titremeyi anımsatır)
    ramp_map["#"] = "#ffb46b"

    manifest = {
        "format": 1,
        "id": "let-it-happen",
        "name": "Let It Happen",
        "author": "Tame Impala",
        "description": "Currents girdabının karakterlerle çizilmiş, nefes alan hali. "
                       "Alt bantta şarkı sözü kayar. Sözleri özelleştirmek için paket "
                       "içindeki frames/lyrics_00.txt dosyasını düzenleyin.",
        "fps": 14,
        "background": "#07060d",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {
                "source": "frames/swirl_{i}.txt",
                "frames": n,
                "frameRate": 10,
                "gravity": "center",
                "offsetY": -4,
                "map": ramp_map,
                "effects": [
                    {"type": "shimmer", "speed": 0.35, "strength": 0.35},
                    {"type": "pulse", "speed": 0.18, "strength": 0.3},
                ],
            },
            {
                "source": "frames/lyrics_00.txt",
                "frames": 1,
                "gravity": "bottom",
                "offsetY": -6,
                "color": "#e8d8a8",
                "effects": [
                    {"type": "scroll", "speed": 9, "axis": "x"},
                    {"type": "shimmer", "speed": 0.5, "strength": 0.2},
                ],
            },
        ],
        "particles": [
            {"type": "stars", "count": 90, "chars": ["·", "+"], "colors": ["#9a90ff", "#fff3d6"],
             "speedMin": 0.5, "speedMax": 2.0, "twinkle": True, "seed": 7},
        ],
    }
    write_pack("let-it-happen", manifest, frames)


# ----------------------------------------------------------------- matrix rain
def gen_matrix_rain():
    rnd = random.Random(42)
    glyphs = "ｱｲｳｴｵｶｷｸｹｺｻｼｽｾｿ0123456789<>/=+-"
    rows = []
    for y in range(GH):
        row = []
        for x in range(GW):
            if rnd.random() < 0.22:
                row.append(rnd.choice(glyphs))
            else:
                row.append(" ")
        rows.append("".join(row))
    manifest = {
        "format": 1,
        "id": "matrix-rain",
        "name": "Matrix Yağmuru",
        "author": "LIVEBACK",
        "description": "Yeşil dijital yağmur; arkada soluk karakter dokusu titreşir.",
        "fps": 15,
        "background": "#020403",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {
                "source": "frames/noise_00.txt",
                "frames": 1,
                "gravity": "center",
                "color": "#0d3018",
                "effects": [{"type": "shimmer", "speed": 1.1, "strength": 0.9}],
            },
        ],
        "particles": [
            {"type": "rain", "count": 110, "chars": list(glyphs[:20]),
             "colors": ["#1d5c28"], "speedMin": 8, "speedMax": 14, "wind": 0.6, "twinkle": False, "seed": 11},
            {"type": "rain", "count": 70, "chars": list(glyphs[:20]),
             "colors": ["#39ff6e", "#7dffa2"], "speedMin": 16, "speedMax": 30, "wind": 0.6, "twinkle": False, "seed": 12},
        ],
    }
    write_pack("matrix-rain", manifest, {"frames/noise_00.txt": to_text(rows)})


# ---------------------------------------------------------------- ocean waves
def gen_ocean():
    n = 24
    frames = {}
    ramp = " .·:;~=+*"
    cmap = ramp_colors(ramp, "#0a1c33", "#7fd8ff")
    for f in range(n):
        t = f / n * 2 * math.pi
        rows = []
        for y in range(GH):
            row = []
            for x in range(GW):
                horizon = int(GH * 0.42)
                if y < horizon:
                    # gökyüzü + ay
                    dy = (x - GW * 0.72)
                    dyy = (y - GH * 0.14)
                    d = math.hypot(dy, dyy)
                    row.append("@" if d < 4.2 else ("·" if rnd2(x, y) else " "))
                else:
                    depth = (y - horizon) / (GH - horizon)
                    wv = math.sin(x * 0.11 + t * 2 * (0.5 + depth) + depth * 4)
                    wv2 = math.sin(x * 0.043 - t * 1.3 + depth * 2)
                    v = (wv * 0.6 + wv2 * 0.4 + 1) / 2
                    idx = int(v * (len(ramp) - 1) * (0.35 + depth * 0.75))
                    idx = min(len(ramp) - 1, idx)
                    row.append(ramp[idx] if v > 0.72 - depth * 0.45 else " ")
            rows.append("".join(row))
        frames[f"frames/sea_{f:02d}.txt"] = to_text(rows)
    manifest = {
        "format": 1,
        "id": "ocean-nights",
        "name": "Okyanus Gecesi",
        "author": "LIVEBACK",
        "description": "Ay ışığında katman katman ilerleyen dalgalar.",
        "fps": 12,
        "background": "#050b14",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {"source": "frames/sea_{i}.txt", "frames": n, "frameRate": 10,
             "gravity": "center", "map": {**cmap, "@": "#fff7e0", "·": "#d8e6ff"}},
        ],
        "particles": [
            {"type": "stars", "count": 60, "chars": ["·", "+"], "colors": ["#cfe4ff"],
             "speedMin": 0.4, "speedMax": 1.6, "twinkle": True, "seed": 3},
        ],
    }
    write_pack("ocean-nights", manifest, frames)

def rnd2(x, y):
    return ((x * 73856093) ^ (y * 19349663)) % 97 < 3


# -------------------------------------------------------------------- campfire
def gen_campfire():
    n = 40
    rnd = random.Random(9)
    W, H = 120, GH
    frames = []
    ramp = " ..·:;=+*xX#@"
    cmap = ramp_colors(ramp, "#1a0b06", "#ffd9a0")
    heat = [[0.0] * W for _ in range(H)]
    for f in range(n):
        for x in range(W):
            heat[H - 1][x] = rnd.random() * (1.0 if abs(x - W / 2) < W * 0.18 else 0.35)
        for y in range(H - 1):
            for x in range(W):
                src = heat[y + 1][x]
                side = heat[y + 1][max(0, x - 1)] * 0.35 + heat[y + 1][min(W - 1, x + 1)] * 0.35
                v = (src * 0.5 + side * 0.7) - rnd.random() * 0.22
                heat[y][x] = max(0.0, min(1.0, v))
        rows = []
        for y in range(H):
            row = []
            for x in range(W):
                v = heat[y][x]
                idx = int(v * (len(ramp) - 1) + 0.5)
                row.append(ramp[idx] if v > 0.05 else " ")
            rows.append("".join(row))
        frames.append(to_text(rows))
    # döngü kusursuzluğu önemli değil (alev doğası gereği rastgele)
    manifest = {
        "format": 1,
        "id": "campfire",
        "name": "Kamp Ateşi",
        "author": "LIVEBACK",
        "description": "Huzurlu bir gece kamp ateşi; közler yukarı süzülür.",
        "fps": 14,
        "background": "#0a0604",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {"source": "frames/fire_{i}.txt", "frames": n, "frameRate": 14,
             "gravity": "bottom", "offsetY": -2, "map": cmap},
        ],
        "particles": [
            {"type": "float", "count": 26, "chars": ["·", "*", "."],
             "colors": ["#ffb35c", "#ff7847"], "speedMin": 4, "speedMax": 9,
             "wind": 0.8, "sway": 3, "twinkle": True, "seed": 5},
            {"type": "stars", "count": 50, "chars": ["·"], "colors": ["#8a93a6"],
             "speedMin": 0.3, "speedMax": 1.2, "twinkle": True, "seed": 6},
        ],
    }
    frames_d = {f"frames/fire_{i:02d}.txt": t for i, t in enumerate(frames)}
    write_pack("campfire", manifest, frames_d)


# -------------------------------------------------------------- starfield warp
def gen_starfield():
    n = 36
    rnd = random.Random(21)
    stars = [(rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.random()) for _ in range(150)]
    ramp = " .·+=xX#"
    cmap = ramp_colors(ramp, "#3a4a80", "#ffffff")
    frames = {}
    for f in range(n):
        t = f / n
        rows = []
        for y in range(GH):
            row = []
            for x in range(GW):
                row.append(" ")
            rows.append(row)
        for sx, sy, sz0 in stars:
            z = (sz0 + t) % 1.0
            depth = 1.0 - z
            px = GW / 2 + sx * depth * GW * 1.1
            py = GH / 2 + sy * depth * GH * 1.1
            if 0 <= int(px) < GW and 0 <= int(py) < GH:
                v = depth
                idx = int(v * (len(ramp) - 1) + 0.5)
                # iz: merkeze doğru geriye doğru birkaç hücre
                steps = int(depth * 6)
                for s in range(steps + 1):
                    zx = px - (px - GW / 2) * s * 0.06
                    zy = py - (py - GH / 2) * s * 0.06
                    if 0 <= int(zx) < GW and 0 <= int(zy) < GH:
                        vi = max(0, idx - s)
                        rows[int(zy)][int(zx)] = ramp[vi]
        frames[f"frames/warp_{f:02d}.txt"] = to_text("".join(r) for r in rows)
    manifest = {
        "format": 1,
        "id": "starfield-warp",
        "name": "Yıldız Sıçraması",
        "author": "LIVEBACK",
        "description": "Hiperuzay: merkeze doğru akan yıldız izleri.",
        "fps": 18,
        "background": "#030410",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {"source": "frames/warp_{i}.txt", "frames": n, "frameRate": 18,
             "gravity": "center", "map": cmap},
        ],
    }
    write_pack("starfield-warp", manifest, frames)


# ------------------------------------------------------------ aurora borealis
def gen_aurora():
    n = 24
    ramp = " .·:;=+*x#"
    frames = {}
    for f in range(n):
        t = f / n * 2 * math.pi
        rows = []
        for y in range(GH):
            row = []
            for x in range(GW):
                band = math.sin(x * 0.03 + math.sin(x * 0.011 + t) * 2.2 + t * 0.9)
                center = GH * 0.30 + band * GH * 0.12
                d = (y - center) / (GH * 0.22)
                fall = max(0.0, 1.0 - abs(d))
                fall *= fall
                shimmer = 0.65 + 0.35 * math.sin(x * 0.16 + t * 2.1)
                v = fall * shimmer
                idx = int(v * (len(ramp) - 1) + 0.5)
                row.append(ramp[idx] if v > 0.06 else " ")
            rows.append("".join(row))
        frames[f"frames/aurora_{f:02d}.txt"] = to_text(rows)
    manifest = {
        "format": 1,
        "id": "aurora-nights",
        "name": "Kutup Işıkları",
        "author": "LIVEBACK",
        "description": "Göktaşları gibi dalgalanan yeşil-menekşe ışık perdeleri.",
        "fps": 12,
        "background": "#04060c",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {"source": "frames/aurora_{i}.txt", "frames": n, "frameRate": 10,
             "gravity": "center", "color": "#7dffb0",
             "effects": [{"type": "colorCycle", "colors": ["#7dffb0", "#6be3ff", "#b98bff", "#7dffb0"],
                          "speed": 0.05},
                         {"type": "shimmer", "speed": 0.4, "strength": 0.25}]},
        ],
        "particles": [
            {"type": "stars", "count": 110, "chars": ["·", "+", "*"], "colors": ["#e6f0ff"],
             "speedMin": 0.3, "speedMax": 1.8, "twinkle": True, "seed": 13},
        ],
    }
    write_pack("aurora-nights", manifest, frames)


# ------------------------------------------------------------------ neon drive
def gen_neon_drive():
    n = 24
    ramp = " .·:;=+*#"
    cmap = ramp_colors(ramp, "#3d1052", "#ff5fa2")
    frames = {}
    sun_ramp = " .·:+*x#"
    sun_map = ramp_colors(sun_ramp, "#ff2d55", "#ffd166")
    for f in range(n):
        t = f / n
        rows = [[" "] * GW for _ in range(GH)]
        # güneş (üst merkez, tarama çizgili)
        scx, scy, sr = GW / 2, GH * 0.24, GH * 0.16
        for y in range(GH):
            for x in range(GW):
                d = math.hypot((x - scx) * 0.55, y - scy)
                if d < sr:
                    if int((y - scy + sr) * 0.9) % 4 in (2, 3) and y > scy:
                        continue
                    v = 1.0 - d / sr
                    idx = int(v * (len(sun_ramp) - 1) + 0.5)
                    rows[y][x] = sun_ramp[idx]
        # ufuk çizgisi
        hor = int(GH * 0.46)
        # perspektif dikey çizgiler (kaybolma noktası merkez)
        for k in range(-12, 13):
            x_end = GW / 2 + k * (GW / 14)
            for s in range(hor, GH):
                frac = (s - hor) / (GH - hor)
                px = int(GW / 2 + k * (GW / 14) * frac * frac * 1.15)
                if 0 <= px < GW:
                    rows[s][px] = "#"
        # yatay çizgiler (izleyiciye doğru akan)
        for i in range(14):
            frac = (i / 14 + t) % 1.0
            y = int(hor + (GH - hor) * (frac ** 2.6))
            if hor < y < GH:
                for x in range(GW):
                    rows[y][x] = "+" if rows[y][x] == " " else rows[y][x]
        frames[f"frames/grid_{f:02d}.txt"] = to_text("".join(r) for r in rows)
    manifest = {
        "format": 1,
        "id": "neon-drive",
        "name": "Neon Sürüş",
        "author": "LIVEBACK",
        "description": "Retrowave: taramalı güneş, ufka akan ızgara yollar.",
        "fps": 14,
        "background": "#0b0417",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {"source": "frames/grid_{i}.txt", "frames": n, "frameRate": 12,
             "gravity": "center", "map": {**cmap, "#": "#ff5fa2", "+": "#8a5cff"}},
        ],
    }
    write_pack("neon-drive", manifest, frames)


# ----------------------------------------------------------------- rainy city
def gen_rainy_city():
    rnd = random.Random(77)
    rows = [[" "] * GW for _ in range(GH)]
    hor = GH
    x = 0
    while x < GW:
        w = rnd.randint(8, 22)
        h = rnd.randint(8, int(GH * 0.5))
        for bx in range(x, min(GW, x + w)):
            for by in range(GH - h, GH):
                rows[by][bx] = "#"
                if rnd.random() < 0.28 and by > GH - h + 1 and bx > x and bx < x + w - 1:
                    rows[by][bx] = rnd.choice(["o", "O", "."])
        x += w + rnd.randint(0, 2)
    manifest = {
        "format": 1,
        "id": "rainy-city",
        "name": "Yağmurlu Şehir",
        "author": "LIVEBACK",
        "description": "Gece silueti, titreyen pencereler ve camdan akan yağmur.",
        "fps": 15,
        "background": "#07080d",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {"source": "frames/city_00.txt", "frames": 1, "gravity": "bottom",
             "map": {"#": "#11131c", "O": "#ffd166", "o": "#b8860b", ".": "#4a4326"},
             "effects": [{"type": "flicker", "speed": 3, "strength": 0.5, "chance": 0.004}]},
        ],
        "particles": [
            {"type": "rain", "count": 170, "chars": ["|", "i", "."], "colors": ["#4d6b8a"],
             "speedMin": 18, "speedMax": 34, "wind": 4, "twinkle": False, "seed": 31},
        ],
    }
    write_pack("rainy-city", manifest, {"frames/city_00.txt": to_text("".join(r) for r in rows)})


# -------------------------------------------------------------- plasma nebula
def gen_plasma():
    n = 32
    ramp = " ..··::;;==++**xxXX##@@"
    frames = {}
    for f in range(n):
        t = f / n * 2 * math.pi
        rows = []
        for y in range(GH):
            row = []
            for x in range(GW):
                u, v = x / GW * 2 - 1, y / GH * 2 - 1
                v *= 1.9
                val = (math.sin(u * 3.1 + t)
                       + math.sin((u + v) * 2.3 - t * 0.7)
                       + math.sin(math.hypot(u, v) * 5.0 + t * 1.4))
                val = (val / 3 + 1) / 2
                idx = int(val * (len(ramp) - 1) + 0.5)
                row.append(ramp[idx])
            rows.append("".join(row))
        frames[f"frames/plasma_{f:02d}.txt"] = to_text(rows)
    cmap = ramp_colors(ramp, "#0b0620", "#c7b8ff")
    mid = len(ramp) // 2
    for i in range(mid):
        cmap[ramp[i + mid]] = hexlerp("#5a2bd8", "#ff7ab8", i / max(1, mid - 1))
    manifest = {
        "format": 1,
        "id": "plasma-nebula",
        "name": "Plazma Bulutsusu",
        "author": "LIVEBACK",
        "description": "Menekşe-pembe dolaşan plazma alanı.",
        "fps": 12,
        "background": "#060312",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {"source": "frames/plasma_{i}.txt", "frames": n, "frameRate": 8,
             "gravity": "center", "map": cmap,
             "effects": [{"type": "shimmer", "speed": 0.3, "strength": 0.3}]},
        ],
    }
    write_pack("plasma-nebula", manifest, frames)


# ---------------------------------------------------------------- winter snow
def gen_winter():
    rnd = random.Random(5)
    rows = [[" "] * GW for _ in range(GH)]
    for layer, (scale, char, base) in enumerate([(0.55, "^", 30), (0.8, "A", 22), (1.1, "^", 14)]):
        x = rnd.randint(-6, 6)
        while x < GW:
            h = int(rnd.randint(8, 16) * scale)
            for dy in range(h):
                width = max(1, int((h - dy) * 0.8 * scale))
                for dx in range(-width, width + 1):
                    px, py = x + dx, GH - dy - 1
                    if 0 <= px < GW and 0 <= py < GH:
                        rows[py][px] = char if (dy + dx) % 3 else "|"
            x += max(6, int(18 * scale)) + rnd.randint(0, 6)
    manifest = {
        "format": 1,
        "id": "winter-snow",
        "name": "Kış Gecesi",
        "author": "LIVEBACK",
        "description": "Çam ormanı silueti ve rahatlatan kar yağışı.",
        "fps": 12,
        "background": "#0a0e1a",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {"source": "frames/pines_00.txt", "frames": 1, "gravity": "bottom",
             "map": {"^": "#16281e", "A": "#0f1d16", "|": "#243c2c"}},
        ],
        "particles": [
            {"type": "snow", "count": 160, "chars": ["·", "*", "+"], "colors": ["#e8f2ff"],
             "speedMin": 2.5, "speedMax": 7, "wind": 1.6, "sway": 4, "twinkle": True, "seed": 17},
        ],
    }
    write_pack("winter-snow", manifest, {"frames/pines_00.txt": to_text("".join(r) for r in rows)})



# ---------------------------------------------------------------- F-35 görevi
def _line(c, x0, y0, x1, y1, ch):
    dx, dy = abs(x1 - x0), abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx - dy
    while True:
        if 0 <= y0 < len(c) and 0 <= x0 < len(c[0]):
            c[y0][x0] = ch
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 > -dy:
            err -= dy; x0 += sx
        if e2 < dx:
            err += dx; y0 += sy

def _blit(c, art, ox, oy):
    for y, row in enumerate(art):
        for x, ch in enumerate(row):
            if ch == ' ':
                continue
            px, py = ox + x, oy + y
            if 0 <= px < len(c[0]) and 0 <= py < len(c):
                c[py][px] = ch

def _txt(c, s, x, y):
    for i, ch in enumerate(s):
        if ch != ' ' and 0 <= y < len(c) and 0 <= x + i < len(c[0]):
            c[y][x + i] = ch

def _jet_side():
    c = [[' '] * 46 for _ in range(10)]
    _line(c, 10, 0, 14, 3, '+')
    _line(c, 10, 0, 8, 4, '+')
    _line(c, 8, 4, 20, 3, '+')
    _line(c, 34, 3, 44, 5, '+')
    _line(c, 44, 5, 40, 7, '+')
    _line(c, 40, 7, 26, 8, '+')
    _line(c, 26, 8, 24, 7, '+')
    _line(c, 24, 8, 14, 8, '+')
    _line(c, 14, 8, 4, 7, '+')
    _line(c, 4, 7, 1, 6, '+')
    _line(c, 1, 6, 1, 4, '+')
    _line(c, 1, 4, 8, 4, '+')
    for y in (4, 5):
        for x in range(3, 40):
            if c[y][x] == ' ': c[y][x] = '='
    for y in (6, 7):
        for x in range(6, 38):
            if c[y][x] == ' ': c[y][x] = '#'
    _line(c, 1, 4, 0, 6, '+')
    _line(c, 0, 6, 8, 6, '+')
    _line(c, 12, 6, 30, 6, '=')
    _line(c, 30, 6, 33, 5, '=')
    _line(c, 20, 3, 22, 1, '+')
    _line(c, 22, 1, 30, 1, '+')
    _line(c, 30, 1, 32, 3, '+')
    _line(c, 21, 2, 31, 2, '#')
    _line(c, 36, 4, 38, 6, '+')
    _line(c, 33, 4, 34, 6, '+')
    return c

def _jet_top():
    c = [[' '] * 15 for _ in range(17)]
    _line(c, 6, 0, 6, 16, '+')
    for y in range(1, 16):
        c[y][5] = '+'; c[y][7] = '+'
        if 2 <= y <= 15: c[y][6] = '='
    c[3][5] = '#'; c[3][6] = '#'; c[3][7] = '#'
    _line(c, 5, 5, 0, 10, '+')
    _line(c, 7, 5, 14, 10, '+')
    for y in range(6, 10):
        lo = max(0, 5 - (y - 5))
        hi = min(14, 7 + (y - 5))
        for x in range(lo + 1, hi):
            if c[y][x] == ' ': c[y][x] = '='
    _line(c, 0, 10, 4, 10, '+')
    _line(c, 14, 10, 10, 10, '+')
    _line(c, 5, 12, 1, 15, '+')
    _line(c, 7, 12, 13, 15, '+')
    _line(c, 1, 15, 4, 15, '+')
    _line(c, 13, 15, 10, 15, '+')
    for x in (5, 6, 7): c[16][x] = '#'
    return c

FLAME = ["({ ", "((!", "({ "]

def gen_f35():
    rnd = random.Random(35)
    W, H = 240, 67
    CRUISE, T1, TECH, T2, DOG, T3 = 34, 4, 45, 4, 40, 4
    N = CRUISE + T1 + TECH + T2 + DOG + T3
    JX = 150
    JET_SIDE = _jet_side()
    JET_TOP = _jet_top()

    def blank():
        return [[' '] * W for _ in range(H)]

    def to_frame(c):
        return to_text("".join(r) for r in c)

    frames_main, frames_hud, frames_alert = [], [], []

    def phase_bounds():
        return {
            "cruise": (0, CRUISE),
            "t1": (CRUISE, CRUISE + T1),
            "tech": (CRUISE + T1, CRUISE + T1 + TECH),
            "t2": (CRUISE + T1 + TECH, CRUISE + T1 + TECH + T2),
            "dog": (CRUISE + T1 + TECH + T2, CRUISE + T1 + TECH + T2 + DOG),
            "t3": (N - T3, N),
        }
    PB = phase_bounds()

    # ---- FAZ 1: SEYİR ----
    for i in range(CRUISE):
        c = blank()
        jy = 30 + round(2.5 * math.sin(2 * math.pi * (i / CRUISE) * 2))
        _blit(c, JET_SIDE, JX, jy)
        # art yakıcı alevi
        fl = FLAME if i % 2 == 0 else ["(({", "(!)(", "(({"]
        _blit(c, fl, JX - 4, jy + 4)
        # kondansasyon izi (deterministik)
        ey = jy + 5
        for k in range(1, 56):
            x = JX - 2 - 4 * k
            if x < 2: break
            yy = ey + round(2.2 * math.sin((i - k) * 0.45))
            if 0 <= yy < H:
                c[yy][x] = ':' if k < 7 else '·'
                if k % 7 == 3 and yy + 1 < H: c[yy + 1][x - 2] = '·'
        # bulutlar
        for ci, (cy, off, spd) in enumerate([(12, 0, 5), (44, 80, 3), (55, 160, 4)]):
            cx = int((W + 60 - (i * spd + off)) % (W + 60)) - 30
            for dx, dy in [(0, 0, ), (-2, 1), (2, 1), (-4, 2), (0, 2), (4, 2)]:
                px, py = cx + dx, cy + dy
                if 0 <= px < W and 0 <= py < H: c[py][px] = '%'
        # hız çizgileri
        for j in range(8):
            x = (W - (i * 13 + j * 47) % (W + 40)) - 20
            y = 6 + (j * 13) % 52
            if abs(y - jy) > 6:
                for d in range(4):
                    if 0 <= x + d < W: c[y][x + d] = '-'
        frames_main.append(to_frame(c))

    # ---- GEÇİŞ 1 ----
    for t in range(T1):
        c = blank()
        for r in range(10):
            y = (t * 7 + r * 13) % H
            x0 = (t * 61 + r * 37) % (W - 60)
            ln = 20 + (r * 29) % 60
            for d in range(ln):
                if 0 <= x0 + d < W: c[y][x0 + d] = '='
        wx = int(W * (t + 1) / T1)
        for y in range(H):
            if 0 <= wx < W: c[y][wx] = '¦'
        frames_main.append(to_frame(c))

    # ---- FAZ 2: TEKNİK ANALİZ ----
    PARTS = [
        ("DIKEY STABILIZATOR", (0, 4, 8, 15), (-9, -6), (10, 10)),
        ("KOKPIT / HMDS", (1, 3, 19, 33), (3, -8), (150, 8)),
        ("TRIZONIK KANAT", (5, 7, 9, 34), (-7, 7), (10, 52)),
        ("F135 MOTOR", (4, 8, 0, 10), (-13, 5), (10, 58)),
        ("BURUN / AESA RADAR", (3, 8, 33, 45), (10, -5), (178, 12)),
    ]
    for j in range(TECH):
        c = blank()
        # blueprint ızgarası
        for gx in range(0, W, 12):
            for gy in range(0, H, 6):
                c[gy][gx] = '.'
        # parçalar ayrılıyor
        sep = min(1.0, j / 9.0)
        wob = 2 * math.sin(2 * math.pi * j / 22)
        for name, (y0, y1, x0, x1), (dx, dy), _lbl in PARTS:
            part = [row[x0:x1] for row in JET_SIDE[y0:y1]]
            ox = 96 + round(dx * sep)
            oy = 29 + round(dy * sep) + round(wob * sep)
            _blit(c, part, ox, oy)
        # çekirdek gövde (parçalar ayrılınca soketler boş kalır)
        if sep < 0.98:
            _blit(c, JET_SIDE, 96, 29)
        # tarama sütunu
        sx = 6 + int((W - 12) * j / (TECH - 1))
        for y in range(6, H - 4):
            c[y][sx] = '¦'
        # etiketler + kılavuz çizgileri
        for name, (y0, y1, x0, x1), (dx, dy), (lx, ly) in PARTS:
            cx = 96 + round((x0 + x1) / 2 + dx * sep)
            cy = 29 + round((y0 + y1) / 2 + dy * sep) + round(wob * sep)
            steps = 8
            for s in range(steps + 1):
                px = lx + int((cx - lx) * s / steps)
                py = ly + int((cy - ly) * s / steps)
                if 0 <= px < W and 0 <= py < H and s % 2 == 0 and c[py][px] == ' ':
                    c[py][px] = '.'
            _txt(c, name, lx, ly)
        # ölçü çizgisi
        _txt(c, "+" + "-" * 44 + "+", 96, 44)
        _txt(c, "15.6 m", 112, 46)
        _txt(c, "F-35A TEKNIK GORUNUM", 96, 10)
        frames_main.append(to_frame(c))

    # ---- GEÇİŞ 2 ----
    for t in range(T2):
        c = blank()
        for r in range(12):
            y = (t * 11 + r * 7) % H
            x0 = (t * 43 + r * 53) % (W - 50)
            ln = 24 + (r * 31) % 70
            for d in range(ln):
                if 0 <= x0 + d < W: c[y][x0 + d] = '#'
        wx = W - int(W * (t + 1) / T2)
        for y in range(H):
            if 0 <= wx < W: c[y][wx] = '¦'
        frames_main.append(to_frame(c))

    # ---- FAZ 3: HAVA MUHAREBESİ ----
    def dog_jet(k):
        return 168, 33 + round(11 * math.sin(2 * math.pi * (k / DOG) * 1.25))

    mpath = []
    mx, my = 6.0, 58.0
    for k in range(DOG):
        jx, jy = dog_jet(k)
        if k < 26:
            mx += max(6.0, (jx - 6 - mx) * 0.25)
            my += (jy + 6 - my) * 0.12
        else:
            mx += 11.0
            my += (jy + 6 - my) * 0.02
        mpath.append((mx, my))

    flares = {}
    live = []
    for k in range(DOG):
        if 14 <= k <= 28 and k % 2 == 0:
            jx, jy = dog_jet(k)
            for _ in range(2):
                live.append([jx - 10, jy + 10, 0,
                             (rnd.random() * 2 - 1) * 1.6, 1.6 + rnd.random() * 1.6])
        for f in live:
            f[0] += f[3]; f[1] += f[4]; f[2] += 1; f[4] += 0.12
        live = [f for f in live if f[2] < 12 and f[1] < H]
        flares[k] = [(round(f[0]), round(f[1]), f[2]) for f in live]

    for k in range(DOG):
        c = blank()
        jx, jy = dog_jet(k)
        _blit(c, JET_TOP, jx, jy)
        # art yakıcı
        for d, ch in enumerate(["!", "(", "{"]):
            if 0 <= jy + 17 + 0 < H: c[min(H - 1, jy + 16 + d)][jx + 6 - (d % 2)] = ch
        # manevra izleri
        for kk in range(max(0, k - 6), k):
            px, py = dog_jet(kk)
            if 0 <= py + 8 < H and px - 6 >= 0: c[py + 8][px - 6] = '-'
        # füze + duman izi
        mx, my = mpath[k]
        for kk in range(max(0, k - 26), k):
            tx, ty = mpath[kk]
            tx, ty = int(tx), int(ty)
            if 0 <= tx < W - 2 and 0 <= ty < H and (k - kk) % 2 == 0:
                c[ty][tx] = '·'
        if 0 <= int(mx) < W - 3 and 0 <= int(my) < H:
            _txt(c, "==@", int(mx) - 2, int(my))
            if int(mx) - 3 >= 0: c[int(my)][int(mx) - 3] = '!'
        # flares
        for fx, fy, age in flares[k]:
            if 0 <= fx < W and 0 <= fy < H:
                c[fy][fx] = '*' if age < 7 else '·'
        frames_main.append(to_frame(c))

    # ---- GEÇİŞ 3 ----
    for t in range(T3):
        c = blank()
        for r in range(8):
            y = (t * 9 + r * 17) % H
            x0 = (t * 29 + r * 41) % (W - 40)
            ln = 18 + (r * 23) % 50
            for d in range(ln):
                if 0 <= x0 + d < W: c[y][x0 + d] = '='
        wx = int(W * (t + 1) / T3)
        for y in range(H):
            if 0 <= wx < W: c[y][wx] = '¦'
        frames_main.append(to_frame(c))

    # ---- HUD KATMANI (yeşil) ----
    for i in range(N):
        c = blank()
        # köşe parantezleri
        for (x, y, sx, sy) in [(2, 2, 1, 1), (W - 3, 2, -1, 1), (2, H - 3, 1, -1), (W - 3, H - 3, -1, -1)]:
            for d in range(14):
                if 0 <= x + sx * d < W: c[y][x + sx * d] = '-'
                if 0 <= y + sy * d < H: c[y + sy * d][x] = '|'
            c[y][x] = '+'
        _txt(c, "LIVEBACK TAKTIK GORUNTU", 6, 3)
        _txt(c, "RKT 4/4 · YKT 6.8t", W - 26, 3)
        _txt(c, "F-35A LIGHTNING II", 6, H - 4)
        alt = 25400 + round(350 * math.sin(2 * math.pi * i / N * 3))
        _txt(c, "IFL %05d ft" % alt, W - 22, H - 4)
        # mod metni
        if PB["cruise"][0] <= i < PB["cruise"][1]:
            mod = "MOD 1/3 · SEYIR · MOTOR %87"
        elif PB["t1"][0] <= i < PB["t1"][1]:
            mod = "MOD GECISI"
        elif PB["tech"][0] <= i < PB["tech"][1]:
            mod = "MOD 2/3 · TEKNIK ANALIZ"
        elif PB["t2"][0] <= i < PB["t2"][1]:
            mod = "MOD GECISI"
        elif PB["dog"][0] <= i < PB["dog"][1]:
            mod = "MOD 3/3 · HAVA MUHAREBESI"
        else:
            mod = "DONGU TAMAMLANIYOR"
        _txt(c, mod, (W - len(mod)) // 2, 3)
        # görev ilerleme çubuğu
        fill = int(30 * i / (N - 1))
        _txt(c, "[" + "#" * fill + "." * (30 - fill) + "]", (W - 32) // 2, H - 4)
        frames_hud.append(to_frame(c))

    # ---- UYARI KATMANI (kırmızı) ----
    warns = []
    for start, txt_, in [
        (PB["t1"][0], ">> TEKNIK ANALIZ MODUNA GECILIYOR <<"),
        (PB["t2"][0], "!! FÜZE ATIŞI · MANEVRA MODU !!"),
        (PB["t3"][0], ">> GÖREV DÖNGÜSÜ YENİDEN BAŞLIYOR <<"),
    ]:
        warns.append((start, start + 4, txt_))
    warns.append((PB["dog"][0], PB["dog"][0] + 6, "FÜZE KİLİDİ · KAÇ!"))
    warns.append((PB["dog"][0] + 14, PB["dog"][0] + 22, "FLARE · FLARE · FLARE"))
    for i in range(N):
        c = blank()
        for a, b, txt_ in warns:
            if a <= i < b and (i - a) % 2 == 0:
                _txt(c, txt_, (W - len(txt_)) // 2, 20)
        frames_alert.append(to_frame(c))

    main_map = {
        "#": "#5a6478",
        "=": "#aeb8d0",
        "+": "#dfe6f4",
        "/": "#8a93a6",
        "\\": "#8a93a6",
        "|": "#8a93a6",
        "_": "#8a93a6",
        "-": "#8a93a6",
        "'": "#8a93a6",
        ",": "#8a93a6",
        "!": "#ffd166",
        "(": "#ff7847",
        "{": "#ff2d55",
        "·": "#4a5568",
        ":": "#66738c",
        "%": "#243050",
        "@": "#ff5c5c",
        "*": "#ffe98a",
        ".": "#173040",
        "¦": "#39d0ff",
    }
    for ch in "ABCDEFGHIJKLMNOPQRSTUVWXYZÇĞİÖŞ0123456789":
        main_map[ch] = "#7fe8ff"

    manifest = {
        "format": 1,
        "id": "f35-mission",
        "name": "F-35 Görev Döngüsü",
        "author": "LIVEBACK",
        "description": "Üç fazlı görev döngüsü: seyir (art yakıcı, kondans izi, bulutlar), "
                       "parçalanmış teknik görünüm (ayrılan parçalar, etiketler, tarama) ve "
                       "füze atışı + kaçış manevraları (düet, flaş atım: flare).",
        "fps": 14,
        "background": "#05070c",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {"source": "frames/f35_{i}.txt", "frames": N, "frameRate": 10,
             "gravity": "center", "color": "#d8e0f0", "map": main_map,
             "effects": [{"type": "shimmer", "speed": 0.3, "strength": 0.15}]},
            {"source": "frames/f35hud_{i}.txt", "frames": N, "frameRate": 10,
             "gravity": "center", "color": "#39ff6e"},
            {"source": "frames/f35alert_{i}.txt", "frames": N, "frameRate": 10,
             "gravity": "center", "color": "#ff5c5c"},
        ],
        "particles": [
            {"type": "stars", "count": 70, "chars": ["·", "+"], "colors": ["#6a7aa0", "#39d0ff"],
             "speedMin": 0.3, "speedMax": 1.4, "twinkle": True, "seed": 41},
            {"type": "float", "count": 12, "chars": ["·"], "colors": ["#39d0ff"],
             "speedMin": 2, "speedMax": 5, "wind": 0.4, "sway": 2, "twinkle": True, "seed": 42},
        ],
    }

    frames_d = {}
    for i, t in enumerate(frames_main): frames_d[f"frames/f35_{i:03d}.txt"] = t
    for i, t in enumerate(frames_hud): frames_d[f"frames/f35hud_{i:03d}.txt"] = t
    for i, t in enumerate(frames_alert): frames_d[f"frames/f35alert_{i:03d}.txt"] = t
    write_pack("f35-mission", manifest, frames_d)

# ----------------------------------------------------------------- lofi static
def gen_lofi():
    """Gece odası hissi: kayan bulutlar + ay + ışık kirliliği olmayan sakin sahne."""
    n = 24
    ramp = " .·:;=+*"
    cmap = ramp_colors(ramp, "#141a2e", "#9fb8ff")
    frames = {}
    for f in range(n):
        t = f / n * 2 * math.pi
        rows = []
        for y in range(GH):
            row = []
            for x in range(GW):
                c1 = math.sin(x * 0.017 + t * 0.8)
                c2 = math.sin(x * 0.009 - t * 0.5 + y * 0.03)
                band = (c1 + c2) / 2
                cloud = band + 0.5 * math.sin(y * 0.08 + t)
                v = (cloud + 1.4) / 2.8
                idx = int(v * (len(ramp) - 1) + 0.5)
                row.append(ramp[idx] if v > 0.55 else " ")
            rows.append(row)
        # ay
        for y in range(int(GH * 0.08), int(GH * 0.30)):
            for x in range(int(GH * 1.1), int(GH * 1.33)):
                if 0 <= x < GW and math.hypot(x - GH * 1.21, y - GH * 0.19) < GH * 0.085:
                    rows[y][x] = "@"
        frames[f"frames/sky_{f:02d}.txt"] = to_text("".join(r) for r in rows)
    manifest = {
        "format": 1,
        "id": "lofi-night",
        "name": "Lofi Gece",
        "author": "LIVEBACK",
        "description": "Sakin bulutlar ve ay: çalışırken bakılacak gece göğü.",
        "fps": 10,
        "background": "#0a0d18",
        "font": "Consolas",
        "cell": {"width": 8, "height": 16},
        "layers": [
            {"source": "frames/sky_{i}.txt", "frames": n, "frameRate": 8,
             "gravity": "center", "map": {**cmap, "@": "#fff6d8"}},
        ],
        "particles": [
            {"type": "stars", "count": 80, "chars": ["·", "+"], "colors": ["#dfe8ff"],
             "speedMin": 0.3, "speedMax": 1.4, "twinkle": True, "seed": 23},
        ],
    }
    write_pack("lofi-night", manifest, frames)


def main():
    gen_let_it_happen()
    gen_matrix_rain()
    gen_ocean()
    gen_campfire()
    gen_starfield()
    gen_aurora()
    gen_neon_drive()
    gen_rainy_city()
    gen_winter()
    gen_lofi()
    gen_f35()

if __name__ == "__main__":
    main()
