"""The letters the plastic editor's Text tool cuts (Polycarbonate/SketchText), as outlines.

    python -I Tools/SketchLetters/bake.py [preview.png]    (needs fontTools, numpy, matplotlib; run from the project folder)

Writes Assets/ProtobotRebuilt/Resources/Sketch Letters.txt: "font <name>", then a line per character:
<char>|<advance>|x,y x,y ...|x,y ...   (one ring per |, 1/1000 of the em, y up).
Block, Slab, Condensed: the app's own fonts (Inter and Roboto, OFL and Apache). Gothic: the capitals and small letters are the
bold Fraktur of the STIX fonts (SIL Open Font License; matplotlib carries them); it has no figures, so those are drawn here with a
broad pen held at a slant, as a scribe writes them.
"""
import os
import sys
import numpy as np
import matplotlib
matplotlib.use("Agg")
import contourpy
from fontTools.ttLib import TTFont
from fontTools.pens.recordingPen import DecomposingRecordingPen

STIX = os.path.join(os.path.dirname(matplotlib.__file__), "mpl-data", "fonts", "ttf", "STIXGeneralBol.ttf")
BASE = "Assets/ProtobotRebuilt/Fonts/"
FONTS = [("Block", BASE + "Inter/Inter-Bold.ttf"), ("Condensed", BASE + "Roboto Condensed/RobotoCondensed-Bold.ttf"), ("Slab", BASE + "Roboto Slab/RobotoSlab-ExtraBold.ttf")]
OUT = "Assets/ProtobotRebuilt/Resources/Sketch Letters.txt"
CHARS = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 -.,!?#&'/:+()"
STEPS = 5


def flat(glyphs, name):
    pen = DecomposingRecordingPen(glyphs)
    glyphs[name].draw(pen)
    out, now = [], []
    for op, args in pen.value:
        if op == "moveTo":
            now = [args[0]]
        elif op == "lineTo":
            now.append(args[0])
        elif op == "qCurveTo":
            pts = list(args)
            ons = []
            for i in range(len(pts) - 1):
                end = pts[i + 1] if i == len(pts) - 2 else ((pts[i][0] + pts[i + 1][0]) / 2, (pts[i][1] + pts[i + 1][1]) / 2)
                ons.append((pts[i], end))
            for c, e in ons:
                a = now[-1]
                for k in range(1, STEPS + 1):
                    t = k / STEPS
                    now.append(((1 - t) ** 2 * a[0] + 2 * (1 - t) * t * c[0] + t * t * e[0], (1 - t) ** 2 * a[1] + 2 * (1 - t) * t * c[1] + t * t * e[1]))
        elif op in ("closePath", "endPath"):
            if len(now) > 2:
                out.append(now)
            now = []
    return out


# ------------------------------------------------------------------ the gothic figures

W, H, S = 700, 900, 2        # units, and samples per unit


def pen(strokes, nib=132, angle=42, thin=32):
    """Sweeps a flat nib (nib wide, thin thick, held at the angle) along each stroke's points."""
    ys, xs = np.mgrid[0:H * S, 0:W * S] / S
    ys = ys - 100
    a = np.radians(angle)
    along, across = np.array([np.cos(a), np.sin(a)]), np.array([-np.sin(a), np.cos(a)])
    ink = np.full(xs.shape, 1e9)
    for stroke in strokes:
        pts = curve(stroke)
        for p, q in zip(pts[:-1], pts[1:]):
            n = max(1, int(np.hypot(q[0] - p[0], q[1] - p[1]) / 3))
            for k in range(n + 1):
                c = (p[0] + (q[0] - p[0]) * k / n, p[1] + (q[1] - p[1]) * k / n)
                x0, x1 = int(max(0, (c[0] - 90) * S)), int(min(W * S, (c[0] + 90) * S))
                y0, y1 = int(max(0, (c[1] + 10) * S)), int(min(H * S, (c[1] + 190) * S))
                dx, dy = xs[y0:y1, x0:x1] - c[0], ys[y0:y1, x0:x1] - c[1]
                u, v = np.abs(dx * along[0] + dy * along[1]) - nib / 2, np.abs(dx * across[0] + dy * across[1]) - thin / 2
                ink[y0:y1, x0:x1] = np.minimum(ink[y0:y1, x0:x1], np.maximum(u, v))
    lines = contourpy.contour_generator(xs, ys, ink).lines(0.0)
    return [simple([tuple(p) for p in line[:-1]]) for line in lines if len(line) > 20]


def curve(points):
    """A stroke: points, with ("c", x, y) a control point of a quadratic curve to the next one."""
    out, i = [points[0]], 1
    while i < len(points):
        p = points[i]
        if p[0] == "c":
            a, c, e = out[-1], p[1:], points[i + 1]
            for k in range(1, 13):
                t = k / 12
                out.append(((1 - t) ** 2 * a[0] + 2 * (1 - t) * t * c[0] + t * t * e[0], (1 - t) ** 2 * a[1] + 2 * (1 - t) * t * c[1] + t * t * e[1]))
            i += 2
        else:
            out.append(p)
            i += 1
    return out


def simple(ring, off=1.6):
    """Douglas-Peucker on a closed ring."""
    def run(p):
        if len(p) < 3:
            return p
        a, b = np.array(p[0]), np.array(p[-1])
        q, d = np.array(p[1:-1]), b - a
        length = np.hypot(*d)
        far = np.abs(d[0] * (q[:, 1] - a[1]) - d[1] * (q[:, 0] - a[0])) / length if length > 1e-6 else np.hypot(*(q - a).T)
        k = int(np.argmax(far))
        return run(p[:k + 2])[:-1] + run(p[k + 1:]) if far[k] > off else [p[0], p[-1]]
    half = len(ring) // 2
    return run(ring[:half + 1])[:-1] + run(ring[half:] + ring[:1])[:-1]


T, M, B = 610, 330, 60       # the pen's middle at the top, waist and foot of a figure
FIGURES = {
    "0": [[(110, 480), (110, 190), (235, B)], [(110, 480), (235, T), (360, 480)], [(360, 480), (360, 190), (235, B)]],
    "1": [[(120, 540), (225, T + 10), (225, 130), (290, B)], [(120, B + 10), (225, 100)]],
    "2": [[(105, 500), (230, T), (345, 500), (345, 420), (110, 100)], [(95, 90), (190, 120), (270, 60), (385, 130)]],
    "3": [[(105, 540), (230, T), (335, 520), (335, 440), (200, 345)], [(200, 345), (350, 270), (350, 170), (235, B), (95, 130)]],
    "4": [[(265, T + 10), (95, 265), (95, 215)], [(85, 215), (400, 215)], [(290, 400), (290, 120), (340, B)]],
    "5": [[(125, T - 15), (125, 370)], [(110, T - 10), (215, 580), (355, T + 5)], [(125, 370), (240, 410), (350, 290), (350, 170), (230, B), (95, 130)]],
    "6": [[(345, 560), (260, T), (110, 450), (110, 180), (235, B)], [(110, 300), (240, 385), (355, 285), (355, 175), (235, B)]],
    "7": [[(95, T - 40), (190, 590), (270, 560), (375, T)], [(375, T), (205, 250), (205, B)], [(125, 330), (330, 330)]],
    "8": [[(235, T), (125, 510), (125, 440), (345, 270), (345, 160), (235, B)], [(235, T), (340, 520), (340, 450), (110, 260), (110, 160), (235, B)]],
    "9": [[(235, T), (110, 490), (110, 385), (225, 290), (350, 370)], [(235, T), (360, 480), (360, 200), (215, B), (110, 110)]],
}


def gothic():
    font = TTFont(STIX)
    cmap, glyphs = font.getBestCmap(), font.getGlyphSet()
    k = 1000 / font["head"].unitsPerEm
    out = {}
    for ch in CHARS:
        if ch.isalpha():
            name = cmap[(0x1D56C + ord(ch) - 65) if ch.isupper() else (0x1D586 + ord(ch) - 97)]
        elif ch in FIGURES:
            rings = pen([[(p[0], p[1] * 1.16, p[2]) if p[0] == "c" else (p[0] * 1.16, p[1]) for p in stroke] for stroke in FIGURES[ch]])
            low = min(p[0] for r in rings for p in r) - 28
            high = max(p[0] for r in rings for p in r) + 28
            out[ch] = (high - low, [[(x - low, y) for x, y in r] for r in rings])
            continue
        elif ord(ch) in cmap:
            name = cmap[ord(ch)]
        else:
            continue
        out[ch] = (glyphs[name].width * k, [[(x * k, y * k) for x, y in r] for r in flat(glyphs, name)])
    return out


def fonts():
    for name, path in FONTS:
        font = TTFont(path)
        cmap, glyphs = font.getBestCmap(), font.getGlyphSet()
        k = 1000 / font["head"].unitsPerEm
        yield name, {ch: (glyphs[cmap[ord(ch)]].width * k, [[(x * k, y * k) for x, y in r] for r in flat(glyphs, cmap[ord(ch)])]) for ch in CHARS if ord(ch) in cmap}
    yield "Gothic", gothic()


if __name__ == "__main__":
    made = list(fonts())
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        for name, chars in made:
            f.write("font " + name + "\n")
            for ch, (advance, rings) in chars.items():
                f.write(ch + "|" + str(round(advance)) + "".join("|" + " ".join(f"{round(x)},{round(y)}" for x, y in r) for r in rings) + "\n")
    print({n: len(c) for n, c in made}, os.path.getsize(OUT))
    if len(sys.argv) > 1:
        import matplotlib.pyplot as plt
        from matplotlib.path import Path
        from matplotlib.patches import PathPatch
        fig, ax = plt.subplots(figsize=(18, 11))
        y = 0
        for name, chars in made:
            for text in (("ABCDEFGHIJKLM", "NOPQRSTUVWXYZ", "0123456789 1234A") if name == "Gothic" else ("ABG 0123456789 -#&",)):
                x = 0
                for ch in text:
                    if ch not in chars: continue
                    adv, rings = chars[ch]
                    v, c = [], []
                    for r in rings:
                        v += [(px + x, py + y) for px, py in r] + [(0, 0)]
                        c += [Path.MOVETO] + [Path.LINETO] * (len(r) - 1) + [Path.CLOSEPOLY]
                    if v: ax.add_patch(PathPatch(Path(v, c), fc="black", lw=0))
                    x += adv
                y -= 1000
        ax.set_xlim(-100, 11500); ax.set_ylim(y + 700, 900); ax.set_aspect("equal"); ax.axis("off")
        fig.savefig(sys.argv[1], dpi=70, bbox_inches="tight")
