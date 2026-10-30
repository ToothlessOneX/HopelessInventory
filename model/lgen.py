# Hopeless Inventory -- Inventory Manager model: a rugged laptop, built to David's reference photo (2026-10-29):
# thick black body, open lid tilted back, thick bezel with camera bump and top latch, big rubber corner bumpers on
# lid and base, black keyboard, touchpad with two buttons, carry handle along the front under the base, port doors
# on the left side, vents on the right. Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.
# Model space: unit cube -1..1, -Z = front, +Y = up, +X = right. Writes mesh.txt + HI_Detail atlas (PNG + BC7 DDS).
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lhelpers as H

OUT = sys.argv[1] if len(sys.argv) > 1 else "out"
TILT = 15.0                      # lid tilted back from vertical (photo: about 105 degrees open)
os.makedirs(OUT, exist_ok=True)
A = H.A
H.REG.update({
    "dark":   (0, 0, 256, 256),      # body: black matte plastic (also the default face of every atlas box)
    "rubber": (256, 0, 512, 256),    # bumpers: very dark, rougher, low gloss
    "keys":   (0, 256, 1024, 640),   # keyboard
    "pad":    (512, 0, 768, 160),    # touchpad
    "padbtn": (512, 160, 768, 224),  # two touchpad buttons
    "vent":   (768, 0, 1024, 128),   # slots
    "door":   (768, 128, 1024, 256), # port door with latch
    "palm":   (0, 640, 512, 896),    # palm rest with the Hopeless Engineering mark
    "bezel":  (512, 640, 768, 768),  # screen bezel (slightly lighter matte)
    "cam":    (768, 640, 896, 704),  # camera bump with privacy slider
    "white":  (896, 640, 1024, 704), # power LED (material Emissive: the game tints it by block state)
    "ribs":   (512, 768, 1024, 1024),# lid back: raised ribs
    "hinge":  (0, 896, 512, 1024),
})
F_B = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
def font(sz): return ImageFont.truetype(F_B, sz)

def make_atlas():
    rng = np.random.default_rng(11)
    BODY, RUB = (30, 31, 33), (20, 20, 22)
    cm = Image.new("RGBA", (A, A), BODY + (10,))          # alpha = metalness (plastic: almost none)
    ad = Image.new("RGBA", (A, A), (255, 0, 0, 0))         # R = AO, G = emissive, B = paint mask (0: stays black, like the photo)
    gl = np.full((A, A), 105, np.uint8)                    # gloss
    d = ImageDraw.Draw(cm); e = ImageDraw.Draw(ad)
    def R(n): return H.REG[n]
    # rubber
    d.rectangle(R("rubber"), fill=RUB + (0,)); x0, y0, x1, y1 = R("rubber"); gl[y0:y1, x0:x1] = 60
    # keyboard: deck + 6 rows of keys, US layout, small white legends
    x0, y0, x1, y1 = R("keys"); d.rectangle((x0, y0, x1, y1), fill=(16, 16, 18, 0)); gl[y0:y1, x0:x1] = 90
    rows = [["Esc", "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12", "Del"],
            ["`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=", "Bksp"],
            ["Tab", "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]", "\\"],
            ["Caps", "A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'", "Enter"],
            ["Shift", "Z", "X", "C", "V", "B", "N", "M", ",", ".", "/", "Shift"],
            ["Ctrl", "Fn", "Win", "Alt", "", "Alt", "Ctrl", "<", "v", ">"]]
    wide = {"Bksp": 1.9, "Tab": 1.5, "\\": 1.4, "Caps": 1.8, "Enter": 2.15, "Shift": 2.4, "": 6.0, "Del": 1.0, "Esc": 1.0}
    pad = 10; rh = (y1 - y0 - 2 * pad) / 6.0
    for ri, row in enumerate(rows):
        ws = [wide.get(k, 1.0) for k in row]; unit = (x1 - x0 - 2 * pad) / sum(ws); x = x0 + pad
        for k, w in zip(row, ws):
            kx0, ky0 = x + 3, y0 + pad + ri * rh + (5 if ri else 9); kx1, ky1 = x + w * unit - 3, y0 + pad + (ri + 1) * rh - 3
            if ri == 0: ky1 -= 6
            d.rounded_rectangle((kx0, ky0, kx1, ky1), 5, fill=(40, 41, 44, 0)); d.rounded_rectangle((kx0 + 2, ky0 + 2, kx1 - 2, ky1 - 6), 4, fill=(46, 47, 51, 0))
            gl[int(ky0):int(ky1), int(kx0):int(kx1)] = 120
            if k: d.text((kx0 + 7, ky0 + 5), k, font=font(15 if len(k) > 2 else 19), fill=(205, 208, 214, 0))
            x += w * unit
    # touchpad + buttons
    x0, y0, x1, y1 = R("pad"); d.rectangle((x0, y0, x1, y1), fill=(24, 25, 27, 0)); d.rectangle((x0 + 3, y0 + 3, x1 - 3, y1 - 3), outline=(48, 49, 52, 0), width=3); gl[y0:y1, x0:x1] = 140
    x0, y0, x1, y1 = R("padbtn"); d.rectangle((x0, y0, x1, y1), fill=(22, 23, 25, 0)); mx = (x0 + x1) // 2
    for a, b in ((x0 + 4, mx - 3), (mx + 3, x1 - 4)): d.rounded_rectangle((a, y0 + 6, b, y1 - 6), 6, fill=(44, 45, 48, 0))
    # vents
    x0, y0, x1, y1 = R("vent"); d.rectangle((x0, y0, x1, y1), fill=(28, 29, 31, 0))
    for i in range(9):
        yy = y0 + 10 + i * 13; d.rounded_rectangle((x0 + 14, yy, x1 - 14, yy + 7), 3, fill=(8, 8, 9, 0)); e.rectangle((x0 + 14, yy, x1 - 14, yy + 7), fill=(90, 0, 0, 0))
    # port door: rubber flap, ribbed grip, latch, small icons (USB, HDMI)
    x0, y0, x1, y1 = R("door"); d.rounded_rectangle((x0 + 4, y0 + 4, x1 - 4, y1 - 4), 10, fill=RUB + (0,)); gl[y0:y1, x0:x1] = 55
    for i in range(6): d.rectangle((x0 + 20 + i * 10, y0 + 30, x0 + 25 + i * 10, y1 - 30), fill=(36, 36, 38, 0))
    d.rounded_rectangle((x1 - 70, y0 + 44, x1 - 24, y1 - 44), 6, fill=(52, 53, 56, 0))
    d.text((x0 + 100, y0 + 52), "USB  HDMI  LAN", font=font(13), fill=(120, 122, 128, 0))
    # palm rest: matte, Hopeless Engineering mark at the right
    x0, y0, x1, y1 = R("palm"); d.rectangle((x0, y0, x1, y1), fill=BODY + (0,))
    d.text((x1 - 230, y0 + 26), "HOPELESS ENGINEERING", font=font(16), fill=(110, 112, 118, 0))
    # bezel, camera, LED
    x0, y0, x1, y1 = R("bezel"); d.rectangle((x0, y0, x1, y1), fill=(26, 27, 29, 0)); gl[y0:y1, x0:x1] = 120
    x0, y0, x1, y1 = R("cam"); d.rectangle((x0, y0, x1, y1), fill=RUB + (0,)); d.rounded_rectangle((x0 + 18, y0 + 18, x1 - 18, y1 - 18), 10, fill=(44, 45, 48, 0))
    d.ellipse((x0 + 48, y0 + 22, x0 + 68, y0 + 42), fill=(5, 6, 10, 0)); d.ellipse((x0 + 54, y0 + 28, x0 + 60, y0 + 34), fill=(40, 60, 110, 0))
    x0, y0, x1, y1 = R("white"); d.rectangle((x0, y0, x1, y1), fill=(235, 240, 235, 0)); e.rectangle((x0, y0, x1, y1), fill=(255, 255, 0, 0))
    # lid back ribs
    x0, y0, x1, y1 = R("ribs"); d.rectangle((x0, y0, x1, y1), fill=BODY + (0,))
    for i in range(7):
        yy = y0 + 18 + i * 34; d.rectangle((x0 + 30, yy, x1 - 30, yy + 14), fill=(38, 39, 42, 0))
    # hinge barrel
    x0, y0, x1, y1 = R("hinge")
    for i in range(y1 - y0):
        c = int(22 + 26 * math.sin(math.pi * i / (y1 - y0))); d.line((x0, y0 + i, x1, y0 + i), fill=(c, c, c + 2, 30))
    # grain on everything that is not emissive
    arr = np.asarray(cm).astype(np.int16)
    noise = rng.normal(0, 2.2, (A, A, 1)).astype(np.int16)
    em = np.asarray(ad)[..., 1] > 100
    arr[..., :3] = np.where(em[..., None], arr[..., :3], np.clip(arr[..., :3] + noise, 0, 255))
    cm = Image.fromarray(arr.astype(np.uint8), "RGBA")
    ng = np.zeros((A, A, 4), np.uint8); ng[..., 0] = 128; ng[..., 1] = 128; ng[..., 2] = 255; ng[..., 3] = gl
    return cm, Image.fromarray(ng, "RGBA"), ad

def xform(start, Rm, T):
    """Rotate + move every vertex written since 'start' (parts built in a local frame)."""
    for i in range(start, len(H.V)):
        p, n, t, b, uv = H.V[i]
        H.V[i] = (Rm @ p + T, Rm @ n, Rm @ t, Rm @ b, uv)

def build():
    D, E = "HI_Detail", "Emissive"
    F, BK, R, L, T, BT = (0, 0, -1), (0, 0, 1), (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0)
    box = H.cbox
    # ---------------- BASE: thick body y -0.97..-0.64, x -0.92..0.92, z -0.66..0.60
    box(D, (-0.92, -0.97, -0.66), (0.92, -0.64, 0.60), 0.035, {T: "palm"})
    # keyboard well (recessed) and keys: top face, viewer frame on +Y: up = +Z (toward the hinge)
    box(D, (-0.84, -0.66, -0.06), (0.84, -0.634, 0.46), 0.004, {T: "keys"})
    # touchpad + buttons
    box(D, (-0.24, -0.645, -0.52), (0.24, -0.638, -0.22), 0.004, {T: "pad"})
    box(D, (-0.24, -0.645, -0.60), (0.24, -0.638, -0.53), 0.004, {T: "padbtn"})
    # power LED on the palm rest, right of the touchpad
    box(E, (0.62, -0.643, -0.54), (0.67, -0.632, -0.50), 0.003, {T: "white"})
    # base corner bumpers (big rubber caps, photo: all four corners)
    for sx in (-1, 1):
        for sz in (-1, 1):
            xs = sorted((sx * 0.80, sx * 0.965)); zs = sorted((sz * (0.54 if sz < 0 else 0.48) , sz * (0.70 if sz < 0 else 0.64)))
            box(D, (xs[0], -0.99, zs[0]), (xs[1], -0.62, zs[1]), 0.04, {k: "rubber" for k in H.UP})
    # carry handle along the front, under the base (photo: thick bar with a gap to grip)
    box(D, (-0.70, -0.995, -0.84), (0.70, -0.88, -0.76), 0.03, {k: "rubber" for k in H.UP})
    for sx in (-1, 1):
        xs = sorted((sx * 0.62, sx * 0.76))
        box(D, (xs[0], -0.995, -0.80), (xs[1], -0.86, -0.64), 0.025, {k: "rubber" for k in H.UP})
    # left side: two port doors (rubber flaps) ; right side: vent + one door
    H.fbox(D, L, -0.40, 0.04, -0.94, -0.68, 0.92, 0.94, "door", bev=0.008)
    H.fbox(D, L, 0.10, 0.46, -0.94, -0.68, 0.92, 0.94, "door", bev=0.008)
    H.fbox(D, R, -0.10, 0.40, -0.93, -0.69, 0.92, 0.93, "vent")
    H.fbox(D, R, -0.50, -0.16, -0.94, -0.68, 0.92, 0.94, "door", bev=0.008)
    # feet
    for sx in (-0.6, 0.6):
        for sz in (-0.4, 0.4): box(D, (sx - 0.08, -1.0, sz - 0.06), (sx + 0.08, -0.97, sz + 0.06), 0.01, {k: "rubber" for k in H.UP})
    # hinge barrel at the back edge
    box(D, (-0.62, -0.70, 0.48), (0.62, -0.56, 0.62), 0.05, {k: "hinge" for k in H.UP})

    # ---------------- LID: built upright in a local frame (hinge axis = local X at the origin, screen faces -Z),
    # then tilted back by TILT about X and moved to the hinge.
    s0 = len(H.V)
    LH, LT = 1.20, 0.11
    box(D, (-0.92, 0.0, 0.0), (0.92, LH, LT), 0.035, {BK: "ribs"})                    # lid shell
    box(D, (-0.86, 0.04, -0.012), (0.86, LH - 0.05, 0.0), 0.012, {F: "bezel"})        # bezel face (raised)
    H.fquad("CockpitScreen_01", F, -0.80, 0.80, 0.10, 0.10 + 1.0, 0.013)               # LCD 1.60 x 1.00 = 16:10
    box(D, (-0.10, LH - 0.05, -0.03), (0.10, LH - 0.005, 0.0), 0.01, {F: "cam"})       # camera bump with privacy slider
    box(D, (-0.16, LH - 0.02, -0.04), (0.16, LH + 0.035, LT + 0.01), 0.015, {k: "rubber" for k in H.UP})   # top latch
    for sx in (-1, 1):
        for sy in (0, 1):
            xs = sorted((sx * 0.79, sx * 0.965)); ys = (-0.02, 0.17) if sy == 0 else (LH - 0.17, LH + 0.02)
            box(D, (xs[0], ys[0], -0.035), (xs[1], ys[1], LT + 0.025), 0.035, {k: "rubber" for k in H.UP})
    th = math.radians(TILT); c, s = math.cos(th), math.sin(th)
    Rm = np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
    xform(s0, Rm, np.array([0.0, -0.63, 0.49]))

def write_mesh(path):
    with open(path, "w") as f:
        f.write("V %d\n" % len(H.V))
        for p, n, t, b, uv in H.V:
            f.write("%.6f %.6f %.6f %.6f %.6f %.6f %.6f %.6f %.6f %.6f %.6f %.6f %.6f %.6f\n" %
                    (p[0], p[1], p[2], n[0], n[1], n[2], t[0], t[1], t[2], b[0], b[1], b[2], uv[0], uv[1]))
        for m, idx in H.PARTS.items():
            f.write("P %s %d\n" % (m, len(idx))); f.write(" ".join(map(str, idx)) + "\n")

if __name__ == "__main__":
    build()
    P = np.array([v[0] for v in H.V]); print("bounds", P.min(0).round(3), P.max(0).round(3))
    write_mesh(os.path.join(OUT, "mesh.txt"))
    cm, ng, ad = make_atlas()
    for nm, im, srgb in (("cm", cm, True), ("ng", ng, False), ("add", ad, True)):
        im.save(os.path.join(OUT, "HI_Detail_%s.png" % nm)); H.write_dds(os.path.join(OUT, "HI_Detail_%s.dds" % nm), im, srgb)
    print("vertices", len(H.V), "triangles", sum(len(i) for i in H.PARTS.values()) // 3, {k: len(v) // 3 for k, v in H.PARTS.items()})
