import sys, random, math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
# Draws Assets/Scenes/Stages/Stage01Sprites/Stage01Street.png (20 ppu, world x -25..25, z -14..14).
# Usage: python Tools/draw_stage01_street.py <out.png> Assets/Sprites/KookminGate
OUT = sys.argv[1]; GATE = sys.argv[2]
PPU = 20
X0, X1, Z0, Z1 = -25.0, 25.0, -14.0, 14.0
W, H = int((X1 - X0) * PPU), int((Z1 - Z0) * PPU)
R = random.Random(11); NR = np.random.default_rng(11)

def P(x, z): return (int(round((x - X0) * PPU)), int(round((Z1 - z) * PPU)))
def box(x0, x1, z0, z1):
    a, b = P(x0, z1); c, d = P(x1, z0); return [a, b, c - 1, d - 1]

img = Image.new('RGBA', (W, H), (0, 0, 0, 255))
arr = np.zeros((H, W, 4), np.uint8); arr[..., 3] = 255

def fill_tex(r, fn):
    x0, y0, x1, y1 = r
    x0, y0 = max(0, x0), max(0, y0); x1, y1 = min(W - 1, x1), min(H - 1, y1)
    if x1 < x0 or y1 < y0: return
    yy, xx = np.mgrid[y0:y1 + 1, x0:x1 + 1]
    arr[y0:y1 + 1, x0:x1 + 1, :3] = fn(xx, yy)

# ---------- grass everywhere ----------
def grass(xx, yy):
    n = NR.random(xx.shape)
    base = np.array([86, 148, 66]); out = np.empty(xx.shape + (3,), np.uint8); out[:] = base
    blob = (np.sin(xx * 0.07) + np.cos(yy * 0.09 + xx * 0.03)) > 1.1
    out[blob] = [76, 136, 58]
    out[n < 0.12] = [70, 128, 54]; out[n > 0.93] = [108, 170, 80]; out[n > 0.985] = [140, 196, 98]
    return out
fill_tex([0, 0, W - 1, H - 1], grass)

# ---------- paving ----------
def paving(xx, yy, tile=(16, 8), base=(206, 198, 182), seed=0):
    tw, th = tile
    row = yy // th
    off = (row % 2) * (tw // 2)
    col = (xx + off) // tw
    h = (row * 73856093 ^ col * 19349663 ^ seed) % 1000
    tone = (h % 13) - 6
    out = np.empty(xx.shape + (3,), np.int16)
    out[..., 0] = base[0] + tone; out[..., 1] = base[1] + tone; out[..., 2] = base[2] + tone
    edge = ((yy % th) == 0) | (((xx + off) % tw) == 0)
    out[edge] -= 26
    hi = ((yy % th) == 1) & ~edge
    out[hi] += 8
    n = NR.random(xx.shape); out[n < 0.04] -= 12
    return np.clip(out, 0, 255).astype(np.uint8)

# station sidewalk + shop plaza + south sidewalk
fill_tex(box(-25, 25, -1.98, 4.48), lambda x, y: paving(x, y))
fill_tex(box(-17.75, 17.75, 4.15, 10.75), lambda x, y: paving(x, y, (12, 12), (198, 190, 174), 5))
fill_tex(box(-25, 25, -12.0, -10.0), lambda x, y: paving(x, y))

# ---------- road ----------
def asphalt(xx, yy):
    n = NR.random(xx.shape)
    out = np.empty(xx.shape + (3,), np.int16); out[:] = (80, 86, 100)
    out[n < 0.25] -= 6; out[n > 0.9] += 7; out[n > 0.99] += 18
    patch = (np.sin(xx * 0.021 + 1) * np.cos(yy * 0.05) > 0.82)
    out[patch] -= 8
    return np.clip(out, 0, 255).astype(np.uint8)
fill_tex(box(-25, 25, -10.0, -1.95), asphalt)
img = Image.fromarray(arr, 'RGBA'); d = ImageDraw.Draw(img)

# cracks
for _ in range(26):
    x, y = R.randrange(W), R.randrange(P(0, -2.3)[1], P(0, -9.7)[1])
    pts = [(x, y)]
    for _ in range(R.randint(4, 9)):
        x += R.randint(-4, 4); y += R.randint(-2, 2); pts.append((x, y))
    d.line(pts, fill=(62, 66, 78))

# curbs (north curb at -1.95, south curb at -10)
d.rectangle(box(-25, 25, -1.98, -1.72), fill=(214, 212, 204)); d.line([0, P(0, -1.98)[1], W, P(0, -1.98)[1]], fill=(150, 148, 142))
d.rectangle(box(-25, 25, -2.2, -1.98), fill=(58, 62, 74))  # gutter shadow
d.rectangle(box(-25, 25, -10.26, -10.0), fill=(214, 212, 204)); d.line([0, P(0, -10.0)[1], W, P(0, -10.0)[1]], fill=(150, 148, 142))
# grass verge at the far south
d.rectangle(box(-25, 25, -12.35, -12.0), fill=(70, 120, 56))

def dashes(z, color, x0=-25, x1=25, dash=1.6, gap=1.4, th=0.12, skip=()):
    x = x0
    while x < x1:
        if not any(a <= x <= b for a, b in skip):
            r = box(x, min(x + dash, x1), z - th / 2, z + th / 2); d.rectangle(r, fill=color)
            for _ in range(3):  # wear
                d.point((R.randint(r[0], r[2]), R.randint(r[1], r[3])), fill=(150, 150, 150))
        x += dash + gap
YEL, WHT = (232, 190, 70), (226, 226, 216)
CROSS = (14.88, 17.73)
for z in (-5.92, -6.1):  # double yellow centre line
    for a, b in ((-25, CROSS[0] - 0.3), (CROSS[1] + 0.3, 25)):
        d.rectangle(box(a, b, z - 0.05, z + 0.05), fill=YEL)
dashes(-8.0, WHT, skip=[(CROSS[0] - 1.6, CROSS[1] + 0.3)])
d.rectangle(box(-25, 25, -9.78, -9.7), fill=WHT)  # south edge line
# bus bay: yellow zig-zag box with BUS stencil
bx0, bx1, bz0, bz1 = -9.6, -0.65, -4.36, -2.2
d.rectangle(box(bx0, bx1, bz0, bz0 + 0.1), fill=YEL)
d.rectangle(box(bx1 - 0.1, bx1, bz0, bz1), fill=YEL); d.rectangle(box(bx0, bx0 + 0.1, bz0, bz1), fill=YEL)
zz = []
x = bx0
while x < bx1 - 0.6:
    zz += [P(x, bz0 + 0.1), P(x + 0.45, bz1 - 0.1)]; x += 0.9
d.line(zz, fill=YEL, width=2)
try: fb = ImageFont.truetype('C:/Windows/Fonts/malgunbd.ttf', 22)
except OSError: fb = ImageFont.truetype('C:/Windows/Fonts/malgun.ttf', 22)
d.fontmode = '1'
txt = '버스정류장'; c = P(-5.1, -3.3); tw = d.textlength(txt, font=fb)
d.rectangle([c[0] - tw / 2 - 6, c[1] - 15, c[0] + tw / 2 + 6, c[1] + 14], fill=(80, 86, 100))
d.text((c[0] - tw / 2, c[1] - 16), txt, font=fb, fill=(232, 190, 70))

# crosswalk + stop lines
for i, z in enumerate(np.arange(-9.6, -2.1, 0.86)):
    r = box(CROSS[0], CROSS[1], z, z + 0.48); d.rectangle(r, fill=(236, 236, 226))
    for _ in range(12): d.point((R.randint(r[0], r[2]), R.randint(r[1], r[3])), fill=(190, 190, 184))
d.rectangle(box(CROSS[0] - 0.8, CROSS[0] - 0.65, -5.85, -2.1), fill=WHT)
d.rectangle(box(CROSS[1] + 0.65, CROSS[1] + 0.8, -9.7, -6.15), fill=WHT)

# tactile strips: along the north curb (with crossing pad) and at the stop
def tactile(r, dots=True):
    d.rectangle(r, fill=(226, 184, 66))
    for xx in range(r[0] + 2, r[2], 4):
        for yy in range(r[1] + 2, r[3], 4):
            d.point((xx, yy), fill=(246, 210, 100))
tactile(box(-25, 25, -1.55, -1.3))
tactile(box(CROSS[0], CROSS[1], -1.72, -1.0))
tactile(box(CROSS[0], CROSS[1], -11.0, -10.26))
tactile(box(-9.0, -1.8, -1.3, -0.95))

# ---------- paste helper ----------
cache = {}
def sprite(name):
    if name not in cache: cache[name] = Image.open(os.path.join(GATE, f'Gate{name}.png')).convert('RGBA')
    return cache[name]
def paste(name, x, z, anchor='bottom', flip=False):
    s = sprite(name)
    if flip: s = s.transpose(Image.FLIP_LEFT_RIGHT)
    cx, cy = P(x, z)
    if anchor == 'bottom': img.alpha_composite(s, (cx - s.width // 2, cy - s.height))
    else: img.alpha_composite(s, (cx - s.width // 2, cy - s.height // 2))

# drains along curbs
for x in (-21, -13.5, 3.5, 11, 21.5):
    paste('Drain', x, -2.6, 'center')
for x in (-18, -4, 8.5, 20):
    paste('Drain', x, -9.5, 'center')

# ---------- shops ----------
def text_center(t, x, z, size, color, bold=True):
    f = ImageFont.truetype('C:/Windows/Fonts/malgunbd.ttf' if bold else 'C:/Windows/Fonts/malgun.ttf', size)
    c = P(x, z); w = d.textlength(t, font=f)
    d.text((c[0] - w / 2, c[1] - size * 0.7), t, font=f, fill=color)

def shop(x0, x1, main, dark, light, awning2, kind):
    # shadow
    d.rectangle(box(x0 + 0.25, x1 + 0.45, 4.15, 10.35), fill=(150, 144, 132))
    # roof (flat roof seen from above) with tiles and parapet
    rr = box(x0, x1, 6.45, 10.55)
    d.rectangle(rr, fill=dark)
    inner = box(x0 + 0.25, x1 - 0.25, 6.7, 10.3)
    d.rectangle(inner, fill=main)
    for yy in range(inner[1] + 5, inner[3], 6):
        d.line([inner[0], yy, inner[2], yy], fill=tuple(max(0, c - 14) for c in main))
    for xx in range(inner[0] + 9, inner[2], 18):
        d.line([xx, inner[1], xx, inner[3]], fill=tuple(max(0, c - 8) for c in main))
    d.line([inner[0], inner[1], inner[2], inner[1]], fill=light)
    # roof furniture: AC units + vent pipe
    for ax in (x1 - 2.4, x1 - 1.2):
        r = box(ax - 0.45, ax + 0.45, 9.05, 9.75); d.rectangle(r, fill=(210, 212, 214), outline=(90, 94, 104))
        cx, cy = (r[0] + r[2]) // 2, (r[1] + r[3]) // 2; d.ellipse([cx - 5, cy - 5, cx + 5, cy + 5], outline=(120, 124, 134))
        d.line([cx - 4, cy, cx + 4, cy], fill=(120, 124, 134))
    r = box(x0 + 0.8, x0 + 1.4, 9.3, 9.9); d.ellipse(r, fill=(160, 164, 170), outline=(90, 94, 104))
    # sign board on the roof edge
    sx = (x0 + x1) / 2
    sr = box(sx - 1.6, sx + 1.6, 6.6, 7.75); d.rectangle(sr, fill=(40, 46, 60), outline=light)
    # facade
    fr = box(x0 + 0.05, x1 - 0.05, 4.45, 6.45); d.rectangle(fr, fill=(222, 206, 172))
    for yy in range(fr[1] + 4, fr[3], 5):
        d.line([fr[0], yy, fr[2], yy], fill=(206, 190, 158))
    d.rectangle(box(x0, x1, 6.3, 6.5), fill=dark)  # gutter
    # striped awning
    ar = box(x0 + 0.1, x1 - 0.1, 5.7, 6.3)
    for i, xx in enumerate(range(ar[0], ar[2] + 1, 6)):
        d.rectangle([xx, ar[1], min(xx + 5, ar[2]), ar[3]], fill=main if i % 2 == 0 else awning2)
    for xx in range(ar[0], ar[2], 6):
        d.pieslice([xx, ar[3] - 3, xx + 6, ar[3] + 3], 0, 180, fill=main)
    d.line([ar[0], ar[3] + 2, ar[2], ar[3] + 2], fill=(140, 120, 96))
    # windows with goods
    door = (sx - 0.68, sx + 0.68)
    for wx0, wx1 in ((x0 + 0.6, door[0] - 0.6), (door[1] + 0.6, x1 - 0.6)):
        if wx1 - wx0 < 1: continue
        wr = box(wx0, wx1, 4.65, 5.65); d.rectangle(wr, fill=(46, 52, 66))
        g = [wr[0] + 2, wr[1] + 2, wr[2] - 2, wr[3] - 2]; d.rectangle(g, fill=(126, 176, 196))
        for xx in range(g[0] + 2, g[2] - 2, 5):
            h = R.randint(4, 9)
            d.rectangle([xx, g[3] - h, xx + 3, g[3]], fill=R.choice(kind['goods']))
        d.line([g[0], g[1] + 2, g[0] + 6, g[1]], fill=(210, 236, 244)); d.line([g[0] + 3, g[1] + 6, g[0] + 12, g[1]], fill=(190, 224, 236))
        d.line([g[0], (g[1] + g[3]) // 2, g[2], (g[1] + g[3]) // 2], fill=(200, 210, 210))
    # door
    dr = box(door[0], door[1], 4.45, 5.8); d.rectangle(dr, fill=(46, 52, 66))
    gd = [dr[0] + 2, dr[1] + 2, dr[2] - 2, dr[3]]
    if kind.get('closed'):
        d.rectangle(gd, fill=(150, 154, 160))
        for yy in range(gd[1] + 2, gd[3], 3): d.line([gd[0], yy, gd[2], yy], fill=(118, 122, 130))
        r2 = box(sx - 0.45, sx + 0.45, 5.0, 5.3); d.rectangle(r2, fill=(250, 246, 230), outline=(160, 40, 40))
    else:
        d.rectangle(gd, fill=(126, 176, 196)); d.line([(gd[0] + gd[2]) // 2, gd[1], (gd[0] + gd[2]) // 2, gd[3]], fill=(70, 80, 96))
        d.rectangle([gd[2] - 6, (gd[1] + gd[3]) // 2, gd[2] - 4, (gd[1] + gd[3]) // 2 + 4], fill=(240, 220, 150))
    # entry mat
    d.rectangle(box(sx - 0.84, sx + 0.84, 3.8, 4.32), fill=kind['mat'], outline=tuple(max(0, c - 40) for c in kind['mat']))
    # A-frame board / extras
    for ex, ez, item in kind.get('extras', []):
        item(ex, ez)

def flowerpot(x, z):
    r = box(x - 0.35, x + 0.35, z, z + 0.55); d.rectangle(r, fill=(150, 90, 60), outline=(96, 56, 38))
    c = P(x, z + 0.75); d.ellipse([c[0] - 9, c[1] - 8, c[0] + 9, c[1] + 8], fill=(60, 130, 60), outline=(38, 90, 42))
    for _ in range(5): d.point((c[0] + R.randint(-6, 6), c[1] + R.randint(-5, 5)), fill=R.choice([(240, 100, 120), (250, 220, 90)]))
def aboard(x, z, color=(60, 50, 40)):
    r = box(x - 0.35, x + 0.35, z, z + 0.8); d.rectangle(r, fill=color, outline=(30, 26, 22))
    d.line([r[0] + 3, r[1] + 5, r[2] - 3, r[1] + 5], fill=(240, 240, 230)); d.line([r[0] + 3, r[1] + 9, r[2] - 5, r[1] + 9], fill=(240, 240, 230))
def bins(x, z):
    for i, col in enumerate([(70, 140, 220), (240, 200, 60), (90, 170, 90)]):
        r = box(x + i * 0.45, x + i * 0.45 + 0.4, z, z + 0.6); d.rectangle(r, fill=col, outline=(40, 44, 54))
def table(x, z):
    c = P(x, z); d.ellipse([c[0] - 9, c[1] - 9, c[0] + 9, c[1] + 9], fill=(250, 250, 244), outline=(120, 110, 100))
    for ox, oy in ((-13, 0), (13, 0)): d.ellipse([c[0] + ox - 4, c[1] + oy - 4, c[0] + ox + 4, c[1] + oy + 4], fill=(150, 100, 70))

shop(-16.6, -7.6, (58, 150, 132), (34, 76, 74), (150, 210, 196), (236, 240, 232),
     {'goods': [(240, 80, 80), (250, 210, 70), (90, 170, 240), (250, 250, 250), (120, 200, 110)], 'mat': (58, 150, 132),
      'extras': [(-15.6, 3.7, bins), (-9.0, 3.7, aboard)]})
shop(-4.12, 4.12, (184, 108, 92), (96, 54, 48), (236, 180, 160), (246, 232, 210),
     {'goods': [(120, 80, 50), (240, 230, 200), (200, 150, 100), (160, 110, 70)], 'mat': (150, 80, 66),
      'extras': [(1.9, 3.7, aboard), (-2.2, 3.7, flowerpot)]})
shop(7.7, 16.6, (196, 148, 84), (100, 72, 40), (246, 214, 160), (250, 240, 220),
     {'goods': [(240, 80, 80), (80, 120, 220), (250, 200, 60), (120, 200, 120), (240, 240, 240)], 'mat': (150, 110, 60),
      'closed': True, 'extras': [(15.4, 3.7, flowerpot)]})

# ---------- planters (stone box + azalea) ----------
for x0, x1, z0, z1 in ((-6.99, -5.17, 5.47, 6.43), (5.17, 6.99, 5.47, 6.43), (-13.19, -11.37, 0.47, 1.43), (10.66, 12.48, 0.47, 1.43)):
    r = box(x0, x1, z0, z1); d.rectangle(r, fill=(176, 170, 160), outline=(110, 104, 96))
    d.rectangle([r[0] + 3, r[1] + 3, r[2] - 3, r[3] - 3], fill=(110, 80, 56))
    az = sprite('Azalea').resize((r[2] - r[0] - 2, int((r[2] - r[0] - 2) * 46 / 102)), Image.NEAREST)
    img.alpha_composite(az, (r[0] + 1, r[3] - az.height - 2))

# ---------- bus stop shelter ----------
sh = box(-8.6, -2.2, -0.8, 1.51)
d.rectangle(box(-8.44, -2.09, -0.8, 1.2), fill=(160, 154, 142))           # shadow
d.rectangle(box(-8.4, -2.4, 0.66, 0.94), fill=(52, 60, 76))              # back wall base
gr = box(-8.34, -2.46, -0.1, 0.72); d.rectangle(gr, fill=(150, 196, 210))  # glass back panel
for xx in range(gr[0], gr[2], 24): d.line([xx, gr[1], xx, gr[3]], fill=(70, 80, 96))
d.line([gr[0] + 4, gr[3] - 2, gr[0] + 16, gr[1] + 2], fill=(220, 240, 246))
ad = box(-3.6, -2.55, -0.05, 0.68); d.rectangle(ad, fill=(250, 246, 226), outline=(52, 60, 76))  # ad light box
d.rectangle([ad[0] + 3, ad[1] + 3, ad[2] - 3, ad[1] + 7], fill=(40, 90, 170)); d.rectangle([ad[0] + 3, ad[1] + 9, ad[2] - 8, ad[1] + 11], fill=(200, 60, 60))
b = box(-7.23, -3.8, -0.19, 0.08); d.rectangle(b, fill=(200, 150, 90), outline=(110, 74, 40))   # bench
for xx in range(b[0] + 2, b[2], 5): d.line([xx, b[1] + 1, xx, b[3] - 1], fill=(176, 126, 72))
for px_ in (-8.32, -2.48):  # posts
    d.rectangle(box(px_ - 0.12, px_ + 0.12, -0.48, -0.16), fill=(52, 60, 76))
cr = box(-8.6, -2.2, 0.45, 1.51); d.rectangle(cr, fill=(40, 120, 112), outline=(30, 40, 52))   # canopy
d.rectangle([cr[0] + 2, cr[1] + 2, cr[2] - 2, cr[1] + 5], fill=(130, 200, 186))
for xx in range(cr[0] + 10, cr[2] - 4, 14): d.line([xx, cr[1] + 6, xx, cr[3] - 2], fill=(32, 96, 90))
text_center('길음역', -5.4, 1.0, 12, (246, 240, 220))
# stop sign pole (route map)
d.rectangle(box(-1.6, -1.5, -0.79, 0.05), fill=(60, 66, 78))
sg = box(-2.02, -1.08, -0.16, 0.52); d.rectangle(sg, fill=(40, 90, 170), outline=(24, 30, 44))
d.rectangle([sg[0] + 2, sg[1] + 2, sg[2] - 2, sg[1] + 5], fill=(240, 196, 70))
text_center('BUS', -1.55, 0.12, 8, (255, 255, 255))

# ---------- lamps along the sidewalk ----------
for x in (-20.5, -10.5, 8.0, 19.0):
    paste('Lamp', x, -1.0, 'center')

# ---------- greenery: hedges, trees ----------
# low trimmed hedge behind the shop row
hr = box(-17.75, 17.75, 10.75, 11.25); d.rectangle(hr, fill=(52, 112, 56), outline=(34, 80, 40))
for xx in range(hr[0] + 2, hr[2], 5): d.point((xx, hr[1] + 3), fill=(84, 150, 80)); d.point((xx + 2, hr[1] + 6), fill=(70, 136, 70))
trees = [('Oak', -21.4, 6.2), ('Pine', -23.2, 10.9), ('Oak', 21.2, 6.4), ('Pine', 23.3, 11.0)]
for x in (-15.5, -9.0, -2.0, 4.5, 11.0, 16.0):   # flowering shrubs along the back hedge
    paste('Azalea', x, 12.4, flip=R.random() < 0.5)
for name, x, z in sorted(trees, key=lambda t: -t[2]):
    paste(name, x, z, flip=R.random() < 0.5)
for x, z in ((-23.5, 5.0), (23.2, 5.0)):
    paste('Azalea', x, z)
# low shrubs on the south verge (kept off the road)
for x in range(-23, 24, 4):
    c = P(x + R.uniform(-0.5, 0.5), -12.6); d.ellipse([c[0] - 14, c[1] - 6, c[0] + 14, c[1] + 6], fill=(60, 126, 58), outline=(38, 88, 42))
    for _ in range(4): d.point((c[0] + R.randint(-10, 10), c[1] + R.randint(-3, 3)), fill=(240, 160, 170))

img.convert('RGB').save(OUT)
print(W, H)
