"""The outlines of the letters a license plate can show (A-Z, digits, the dash and accented Latin capitals), read from the four fonts it offers, for File > Export 3D model
(ModelExport draws them as real shapes; the app's own text is squares with the letters in a picture).

    python -I Tools/PlateLetters/bake.py      (needs fontTools; run from the project folder after changing a plate font)

Writes Assets/ProtobotRebuilt/Resources/Plate Letters.txt: "font <name>", then a line per character:
<char>|x,y x,y ...|x,y ... (one ring per |, 1/1000 of the font's em, y up; solid rings run clockwise, holes the other way).
"""
import unicodedata
from fontTools.ttLib import TTFont
from fontTools.pens.recordingPen import DecomposingRecordingPen

FONTS = [("Bold", "Assets/ProtobotRebuilt/Fonts/Inter/Inter-Bold.ttf"), ("Medium", "Assets/ProtobotRebuilt/Fonts/Inter/Inter-Medium.ttf"),
         ("Regular", "Assets/ProtobotRebuilt/Fonts/Inter/Inter-Regular.ttf"), ("Classic", "Assets/TextMesh Pro/Fonts/LiberationSans.ttf")]
OUT = "Assets/ProtobotRebuilt/Resources/Plate Letters.txt"
STEPS = 4   # straight pieces per curve


def quad(a, b, c):
    return [((1 - t) ** 2 * a[0] + 2 * (1 - t) * t * b[0] + t * t * c[0], (1 - t) ** 2 * a[1] + 2 * (1 - t) * t * b[1] + t * t * c[1])
            for t in (i / STEPS for i in range(1, STEPS + 1))]


def rings(glyphs, name):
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
            if pts[-1] is None:   # a ring of curve points only
                pts = pts[:-1]
                start = ((pts[-1][0] + pts[0][0]) / 2, (pts[-1][1] + pts[0][1]) / 2)
                now, pts = [start], pts + [start]
            for i in range(len(pts) - 1):
                end = pts[i + 1] if i == len(pts) - 2 else ((pts[i][0] + pts[i + 1][0]) / 2, (pts[i][1] + pts[i + 1][1]) / 2)
                now += quad(now[-1], pts[i], end)
            if len(pts) == 1:
                now.append(pts[0])
        elif op == "curveTo":
            raise ValueError("cubic curves aren't read")
        elif op in ("closePath", "endPath"):
            out.append(now)
            now = []
    return out


def tidy(ring, em):
    r = []
    for x, y in ring:
        p = (round(x * 1000 / em), round(y * 1000 / em))
        if not r or r[-1] != p:
            r.append(p)
    while len(r) > 1 and r[0] == r[-1]:
        r.pop()
    # points on a straight line between their neighbours add nothing
    i = 0
    while len(r) > 3 and i < len(r):
        a, b, c = r[i - 1], r[i], r[(i + 1) % len(r)]
        if (b[0] - a[0]) * (c[1] - a[1]) == (b[1] - a[1]) * (c[0] - a[0]):
            r.pop(i)
        else:
            i += 1
    return r


lines = []
for title, path in FONTS:
    font = TTFont(path)
    em, cmap, glyphs = font["head"].unitsPerEm, font.getBestCmap(), font.getGlyphSet()
    lines.append("font " + title)
    n = 0
    for code in sorted(cmap):
        ch = chr(code)
        if not (ch == "-" or (code < 0x100 and unicodedata.category(ch) in ("Lu", "Nd"))):
            continue
        shape = [tidy(r, em) for r in rings(glyphs, cmap[code])]
        lines.append(ch + "".join("|" + " ".join("%d,%d" % p for p in r) for r in shape if len(r) > 2))
        n += 1
    print(title, n, "characters, em", em)
with open(OUT, "w", encoding="utf-8", newline="\n") as f:
    f.write("\n".join(lines) + "\n")
