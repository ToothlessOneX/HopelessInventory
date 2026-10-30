# Draws sprite lists from the mod's own layout code at a given surface size (no crop). Font is a stand-in.
import sys
from PIL import Image, ImageDraw, ImageFont
def draw(path, out, w, h):
    im = Image.new("RGBA", (w, h), (0, 0, 0, 255)); d = ImageDraw.Draw(im)
    for line in open(path):
        t, data, x, y, sw, sh, col, al, rs = line.rstrip("\n").split("\t")
        x, y, sw, sh, rs = map(float, (x, y, sw, sh, rs)); c = tuple(int(v) for v in col.split(","))
        if t == "TEXTURE":
            box = [x - sw / 2, y - sh / 2, x + sw / 2, y + sh / 2]
            if data == "SquareSimple":
                if abs(rs) > 1e-4:
                    import math
                    ca, sa = math.cos(rs), math.sin(rs)
                    pts = [(x + ca * dx - sa * dy, y + sa * dx + ca * dy) for dx, dy in ((-sw/2,-sh/2),(sw/2,-sh/2),(sw/2,sh/2),(-sw/2,sh/2))]
                    d.polygon(pts, fill=c)
                else: d.rectangle(box, fill=c)
            elif data == "Circle": d.ellipse(box, fill=c)
        else:
            f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf", max(6, int(round(26 * rs))))
            d.text((x, y), data, font=f, fill=c, anchor={"LEFT": "la", "CENTER": "ma", "RIGHT": "ra"}[al])
    im.save(out)
for a in sys.argv[1:]:
    n, w, h = a.split(":"); draw(n + ".sprites", n + ".png", int(w), int(h))
