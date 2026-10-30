# Workshop thumbnail: the laptop render (render.py thumb mode, real model + real screen code) on a plain background
# with the title. Saved tool. usage: python3 make_thumb.py <thumb_render.png> <out thumb.png> [size]
import sys, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
src, out = sys.argv[1], sys.argv[2]; S = int(sys.argv[3]) if len(sys.argv) > 3 else 1024
B = "/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf"
bg = Image.new("RGB", (S, S)); d = ImageDraw.Draw(bg)
for y in range(S):                                   # dark blue gradient, same colours as the mod's screens
    t = y / S; d.line([(0, y), (S, y)], fill=(int(6 + 10 * t), int(12 + 14 * t), int(24 + 26 * t)))
for x in range(0, S, S // 16): d.line([(x, 0), (x, S)], fill=(14, 26, 46))
for y in range(0, S, S // 16): d.line([(0, y), (S, y)], fill=(14, 26, 46))
glow = Image.new("L", (S, S), 0); ImageDraw.Draw(glow).ellipse((S * 0.12, S * 0.30, S * 0.88, S * 0.98), fill=90)
glow = glow.filter(ImageFilter.GaussianBlur(S / 12)); bg = Image.composite(Image.new("RGB", (S, S), (40, 110, 200)), bg, glow)
lap = Image.open(src).convert("RGBA"); bb = lap.getbbox(); lap = lap.crop(bb)
w = int(S * 0.78); h = int(lap.height * w / lap.width)
if h > S * 0.62: h = int(S * 0.62); w = int(lap.width * h / lap.height)
lap = lap.resize((w, h), Image.LANCZOS)
bg.paste(lap, ((S - w) // 2, S - h - int(S * 0.04)), lap)
d = ImageDraw.Draw(bg)
def text(t, y, size, col):
    f = ImageFont.truetype(B, size); tw = d.textlength(t, font=f)
    d.text(((S - tw) / 2 + 3, y + 3), t, font=f, fill=(0, 0, 0)); d.text(((S - tw) / 2, y), t, font=f, fill=col)
text("HOPELESS", int(S * 0.035), int(S * 0.085), (200, 225, 255))
text("INVENTORY", int(S * 0.115), int(S * 0.125), (60, 200, 110))
d.rectangle((S * 0.2, S * 0.265, S * 0.8, S * 0.268), fill=(40, 110, 200))
text("sort  -  quotas  -  refineries  -  ledger  -  touch screen", int(S * 0.282), int(S * 0.034), (200, 225, 255))
bg.save(out, optimize=True)
print(out, bg.size, os.path.getsize(out), "bytes")
