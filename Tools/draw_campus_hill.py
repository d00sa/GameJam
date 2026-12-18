# Draws Assets/Sprites/KookminGate/CampusHill.png: the climb from the Kookmin gate up to 미래관.
# World area x -24..24, z 12..36 at 20 ppu; the path continues GateHillWalk's top edge.
# Usage: python Tools/draw_campus_hill.py <out.png> Assets/Sprites/KookminGate
# Keep path_center / HALF / PLAZA / BUILDING in step with CampusHillBuilder (scene colliders).
import sys, os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT, GATE = sys.argv[1], sys.argv[2]
PPU = 20
X0, X1, Z0, Z1 = -24.0, 24.0, 12.0, 36.0
W, H = int((X1 - X0) * PPU), int((Z1 - Z0) * PPU)
R = random.Random(5); NR = np.random.default_rng(5)

PATH_START, PATH_END = 12.9, 24.5
HALF = 3.05
PLAZA = (-21.0, 1.5, 24.5, 28.0)        # x0, x1, z0, z1
BUILDING_Z = 28.0


def path_center(z):
    t = min(max((z - PATH_START) / (PATH_END - PATH_START), 0.0), 1.0)
    return -9.7 + 4.0 * math.sin(math.pi * t)


def P(x, z): return (int(round((x - X0) * PPU)), int(round((Z1 - z) * PPU)))
def wz(py): return Z1 - (py + 0.5) / PPU
def wx(px): return X0 + (px + 0.5) / PPU


# ---------------------------------------------------------------- grass bank
yy, xx = np.mgrid[0:H, 0:W]
arr = np.empty((H, W, 3), np.int16); arr[:] = (79, 129, 81)
blob = (np.sin(xx * 0.06 + yy * 0.02) + np.cos(yy * 0.08 - xx * 0.03)) > 1.0
arr[blob] = (82, 124, 78)
n = NR.random((H, W))
arr[n < 0.10] = (67, 116, 81); arr[n > 0.92] = (97, 145, 78); arr[n > 0.98] = (108, 153, 81)

# ---------------------------------------------------------------- path rows
for py in range(H):
    z = wz(py)
    if z < PATH_START - 1.0 or z > PATH_END + 0.3:
        continue
    cx = path_center(z)
    l, r = P(cx - HALF, z)[0], P(cx + HALF, z)[0]
    for px in range(max(0, l), min(W, r)):
        local = px - l
        if local < 5 or r - px <= 5:
            arr[py, px] = (233, 215, 172) if (local >= 1 and r - px > 1) else (152, 143, 134)
            continue
        row = py // 8
        off = (row % 2) * 8
        edge = (py % 8 == 0) or ((local + off) % 16 == 0)
        tone = ((row * 7 + (local + off) // 16 * 13) % 9) - 4
        c = np.array((190, 181, 166)) + tone
        if edge: c = np.array((173, 163, 148))
        if 9 <= local <= 13:
            c = np.array((234, 184, 84)) if (local + py) % 3 else np.array((255, 220, 128))
        arr[py, px] = c
    # steps: a shadowed riser every 2.5 units
    if int(z * 8) % 20 == 0:
        arr[py, max(0, l + 5):min(W, r - 5)] = (152, 143, 134)
    elif int(z * 8) % 20 == 1:
        arr[py, max(0, l + 5):min(W, r - 5)] = (214, 206, 190)

# ---------------------------------------------------------------- plaza
def paving(rect, base=(200, 192, 176)):
    x0, y0, x1, y1 = rect
    for py in range(y0, y1):
        for px in range(x0, x1):
            row = py // 12; off = (row % 2) * 6
            edge = (py % 12 == 0) or ((px + off) % 12 == 0)
            t = ((row * 5 + (px + off) // 12 * 11) % 7) - 3
            arr[py, px] = (173, 165, 150) if edge else (base[0] + t, base[1] + t, base[2] + t)
pl = (P(PLAZA[0], PLAZA[3])[0], P(PLAZA[0], PLAZA[3])[1], P(PLAZA[1], PLAZA[2])[0], P(PLAZA[1], PLAZA[2])[1])
paving(pl)
img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGB').convert('RGBA')
d = ImageDraw.Draw(img); d.fontmode = '1'
d.rectangle(pl, outline=(233, 215, 172), width=4)

# ---------------------------------------------------------------- building (미래관)
OUTLINE = (40, 46, 60)
bx0, bx1 = -22.0, 3.0
top = P(bx0, Z1)[1]; base = P(bx0, BUILDING_Z)[1]
d.rectangle([P(bx0, 0)[0], top, P(bx1, 0)[0], base], fill=(214, 214, 206), outline=OUTLINE)
# roof line
d.rectangle([P(bx0, 0)[0], top, P(bx1, 0)[0], top + 14], fill=(120, 128, 140), outline=OUTLINE)
# window grid
for row in range(2):
    wy = top + 24 + row * 34
    for wxp in range(P(bx0, 0)[0] + 14, P(bx1, 0)[0] - 30, 38):
        d.rectangle([wxp, wy, wxp + 26, wy + 22], fill=(120, 170, 200), outline=OUTLINE)
        d.line([wxp + 2, wy + 18, wxp + 10, wy + 3], fill=(210, 236, 246))
        d.line([wxp + 13, wy, wxp + 13, wy + 22], fill=OUTLINE)
# entrance with glass doors and canopy, centred on the path end
ex = path_center(PATH_END)
e0, e1 = P(ex - 2.6, 0)[0], P(ex + 2.6, 0)[0]
d.rectangle([e0, base - 46, e1, base], fill=(60, 70, 84), outline=OUTLINE)
for k in range(4):
    x = e0 + 4 + k * ((e1 - e0 - 8) // 4)
    d.rectangle([x, base - 40, x + (e1 - e0 - 8) // 4 - 3, base - 1], fill=(140, 196, 220), outline=OUTLINE)
d.rectangle([e0 - 10, base - 58, e1 + 10, base - 46], fill=(150, 46, 52), outline=OUTLINE)
f = ImageFont.truetype('C:/Windows/Fonts/malgunbd.ttf', 22)
t = '미래관'; tw = d.textlength(t, font=f)
sx = (P(bx0, 0)[0] + P(bx1, 0)[0]) / 2
d.rectangle([sx - tw / 2 - 10, top + 92, sx + tw / 2 + 10, top + 122], fill=(40, 46, 60))
d.text((sx - tw / 2, top + 93), t, font=f, fill=(246, 226, 170))
# building shadow on the plaza
ov = Image.new('RGBA', img.size, (0, 0, 0, 0)); ImageDraw.Draw(ov).rectangle([P(bx0, 0)[0], base, P(bx1, 0)[0], base + 10], fill=(20, 30, 30, 70))
img.alpha_composite(ov)

# ---------------------------------------------------------------- props
cache = {}
def sprite(name):
    if name not in cache: cache[name] = Image.open(os.path.join(GATE, f'Gate{name}.png')).convert('RGBA')
    return cache[name]
def paste(name, x, z, flip=False):
    s = sprite(name)
    if flip: s = s.transpose(Image.FLIP_LEFT_RIGHT)
    cx, cy = P(x, z); img.alpha_composite(s, (cx - s.width // 2, cy - s.height))

def free(x, z, margin):
    if PLAZA[2] - 1 <= z <= Z1 and PLAZA[0] - 1 <= x <= PLAZA[1] + 1: return False
    if z >= BUILDING_Z - 0.5 and bx0 - 1 <= x <= bx1 + 1: return False
    if PATH_START - 2 <= z <= PATH_END + 1 and abs(x - path_center(z)) < HALF + margin: return False
    return True

# lamps along the path, alternating sides
side = 1
z = 15.5
while z < PATH_END - 1:
    paste('Lamp', path_center(z) + side * (HALF + 0.9), z + 0.6)
    side = -side; z += 4.5
# trees: scatter on the bank, keep clear of the path and plaza
trees = []
for _ in range(400):
    x, z = R.uniform(-23.5, 23.5), R.uniform(14.5, 35.5)
    if not free(x, z, 3.4): continue
    if any((x - a) ** 2 + (z - b) ** 2 < 14 for a, b, _ in trees): continue
    trees.append((x, z, R.choice(['Pine', 'Oak', 'Maple', 'Pine'])))
    if len(trees) > 28: break
for x, z, name in sorted(trees, key=lambda t: -t[1]):
    paste(name, x, z, R.random() < 0.5)
for _ in range(24):
    x, z = R.uniform(-23, 23), R.uniform(13.5, 27)
    if free(x, z, 1.6): paste('Azalea', x, z, R.random() < 0.5)
# flower beds either side of the plaza entrance
for x in (PLAZA[0] + 1.6, PLAZA[1] - 1.6):
    paste('Azalea', x, PLAZA[2] + 0.9)

img.convert('RGB').save(OUT)
print(W, H)
