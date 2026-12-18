# Draws Stage02 classroom and hallway floor art in the Kookmin gate pixel style.
# Usage: python Tools/draw_stage02_rooms.py <out_dir>
#   -> Stage02Classroom.png (world x -18..18, z -10.5..10.5) and
#      Stage02Hallway.png / Stage02Cafeteria.png (world x -23..23, z -13..13), all 20 ppu.
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont

PPU = 20
OUTLINE = (40, 46, 60)
FONT = 'C:/Windows/Fonts/malgunbd.ttf'


class Canvas:
    def __init__(self, x0, x1, z0, z1, seed):
        self.x0, self.x1, self.z0, self.z1 = x0, x1, z0, z1
        self.W, self.H = int((x1 - x0) * PPU), int((z1 - z0) * PPU)
        self.arr = np.zeros((self.H, self.W, 3), np.uint8)
        self.R = random.Random(seed); self.NR = np.random.default_rng(seed)
        self.img = None; self.d = None

    def P(self, x, z): return (int(round((x - self.x0) * PPU)), int(round((self.z1 - z) * PPU)))

    def box(self, x0, x1, z0, z1):
        a, b = self.P(x0, z1); c, d = self.P(x1, z0); return [a, b, c - 1, d - 1]

    def tex(self, r, fn):
        x0, y0, x1, y1 = r
        x0, y0 = max(0, x0), max(0, y0); x1, y1 = min(self.W - 1, x1), min(self.H - 1, y1)
        yy, xx = np.mgrid[y0:y1 + 1, x0:x1 + 1]
        self.arr[y0:y1 + 1, x0:x1 + 1] = fn(xx, yy)

    def to_image(self):
        self.img = Image.fromarray(self.arr, 'RGB').convert('RGBA'); self.d = ImageDraw.Draw(self.img); self.d.fontmode = '1'

    def rect(self, x0, x1, z0, z1, fill, outline=None):
        r = self.box(x0, x1, z0, z1); self.d.rectangle(r, fill=fill, outline=outline); return r

    def text(self, t, x, z, size, color):
        f = ImageFont.truetype(FONT, size); c = self.P(x, z); w = self.d.textlength(t, font=f)
        self.d.text((c[0] - w / 2, c[1] - size * 0.7), t, font=f, fill=color)

    def shade(self, r, alpha=70, color=(20, 24, 34)):
        ov = Image.new('RGBA', self.img.size, (0, 0, 0, 0)); ImageDraw.Draw(ov).rectangle(r, fill=color + (alpha,))
        self.img.alpha_composite(ov)

    def light(self, poly, alpha=40, color=(255, 244, 200), clip=None):
        ov = Image.new('RGBA', self.img.size, (0, 0, 0, 0)); ImageDraw.Draw(ov).polygon(poly, fill=color + (alpha,))
        if clip is not None:
            mask = Image.new('L', self.img.size, 0); ImageDraw.Draw(mask).rectangle(clip, fill=255)
            ov.putalpha(Image.fromarray(np.minimum(np.array(ov.getchannel('A')), np.array(mask))))
        self.img.alpha_composite(ov)

    def save(self, path): self.img.convert('RGB').save(path)


def dark(c, k=24): return tuple(max(0, v - k) for v in c)
def lite(c, k=24): return tuple(min(255, v + k) for v in c)


def noise_fill(base, NR, spread=6):
    def fn(xx, yy):
        out = np.empty(xx.shape + (3,), np.int16); out[:] = base
        n = NR.random(xx.shape); out[n < 0.2] -= spread; out[n > 0.9] += spread
        return np.clip(out, 0, 255).astype(np.uint8)
    return fn


def wood_floor(NR, base=(196, 146, 102)):
    def fn(xx, yy):
        ph = 10                            # plank height (px)
        row = yy // ph
        length = 64
        off = (row * 37) % length
        col = (xx + off) // length
        h = (row * 92821 ^ col * 68917) % 997
        tone = (h % 15) - 7
        out = np.empty(xx.shape + (3,), np.int16)
        out[..., 0] = base[0] + tone; out[..., 1] = base[1] + tone; out[..., 2] = base[2] + tone // 2
        grain = (np.sin((xx + h) * 0.35 + yy * 0.9) > 0.92)
        out[grain] -= 10
        seam = (yy % ph) == 0
        out[seam] -= 34
        end = ((xx + off) % length) == 0
        out[end] -= 24
        hi = (yy % ph) == 1
        out[hi & ~end] += 9
        n = NR.random(xx.shape); out[n < 0.05] -= 8
        return np.clip(out, 0, 255).astype(np.uint8)
    return fn


def tile_floor(NR, a=(222, 214, 194), b=(208, 198, 176), size=20):
    def fn(xx, yy):
        cx, cy = xx // size, yy // size
        chk = ((cx + cy) % 2).astype(bool)
        out = np.empty(xx.shape + (3,), np.int16); out[:] = a; out[chk] = b
        h = (cx * 73856093 ^ cy * 19349663) % 11 - 5
        out += h[..., None]
        grout = ((xx % size) == 0) | ((yy % size) == 0)
        out[grout] = (170, 160, 142)
        fleck = NR.random(xx.shape); out[fleck < 0.05] -= 16; out[fleck > 0.97] += 10
        return np.clip(out, 0, 255).astype(np.uint8)
    return fn


def wall_band(c, x0, x1, z0, z1, top=(54, 64, 78), face=(222, 214, 196), trim=(150, 116, 84)):
    """A wall seen from above with its inner face showing (face toward -z)."""
    r = c.rect(x0, x1, z0, z1, face)
    for yy in range(r[1] + 6, r[3], 7):
        c.d.line([r[0], yy, r[2], yy], fill=dark(face, 8))
    c.rect(x0, x1, z0, z0 + 0.3, trim)           # skirting board
    c.d.line([r[0], c.P(0, z0 + 0.3)[1], r[2], c.P(0, z0 + 0.3)[1]], fill=dark(trim, 30))
    return r


def window_side(c, x0, x1, z0, z1):
    r = c.rect(x0, x1, z0, z1, OUTLINE)
    g = [r[0] + 2, r[1] + 2, r[2] - 2, r[3] - 2]
    c.d.rectangle(g, fill=(150, 200, 222))
    mid = (g[1] + g[3]) // 2
    c.d.line([g[0], mid, g[2], mid], fill=OUTLINE)
    for k in range(3):
        c.d.line([g[0] + 1, g[1] + 6 + k * 18, g[2] - 1, g[1] + 2 + k * 18], fill=(220, 240, 248))


def plant(c, x, z, s=1.0):
    p = c.P(x, z); w = int(9 * s)
    c.d.rectangle([p[0] - w, p[1] - int(4 * s), p[0] + w, p[1] + int(8 * s)], fill=(170, 96, 64), outline=(100, 54, 36))
    for i in range(7):
        ox, oy = c.R.randint(-14, 14) * s, c.R.randint(-22, -6) * s
        c.d.ellipse([p[0] + ox - 7 * s, p[1] + oy - 7 * s, p[0] + ox + 7 * s, p[1] + oy + 7 * s], fill=c.R.choice([(60, 132, 70), (74, 150, 80), (48, 112, 60)]), outline=(32, 80, 44))


def clock(c, x, z):
    p = c.P(x, z)
    c.d.ellipse([p[0] - 12, p[1] - 12, p[0] + 12, p[1] + 12], fill=(250, 248, 238), outline=OUTLINE, width=2)
    c.d.line([p[0], p[1], p[0], p[1] - 8], fill=OUTLINE, width=2); c.d.line([p[0], p[1], p[0] + 6, p[1] + 2], fill=(200, 60, 60), width=2)


def poster(c, x, z, w, h, col):
    r = c.rect(x - w / 2, x + w / 2, z - h / 2, z + h / 2, (250, 246, 232), OUTLINE)
    c.d.rectangle([r[0] + 3, r[1] + 3, r[2] - 3, r[1] + (r[3] - r[1]) // 2], fill=col)
    for k in range(3):
        y = r[1] + (r[3] - r[1]) // 2 + 4 + k * 4
        if y < r[3] - 2: c.d.line([r[0] + 4, y, r[2] - 4 - k * 3, y], fill=(150, 150, 150))
    c.d.point(((r[0] + r[2]) // 2, r[1] + 1), fill=(220, 60, 60))


# ====================================================================== classroom
def classroom(out):
    c = Canvas(-18, 18, -10.5, 10.5, 7)
    c.tex([0, 0, c.W - 1, c.H - 1], noise_fill((40, 46, 58), c.NR, 3))
    c.tex(c.box(-12.0, 12.0, -7.5, 7.5), wood_floor(c.NR))
    c.to_image(); d = c.d

    # back wall (behind the board) shown as a face, side walls / front wall as tops
    wall_band(c, -12.5, 12.5, 7.5, 9.6)
    c.rect(-12.5, 12.5, 9.6, 9.9, (64, 74, 88))
    clock(c, -7.6, 8.65)
    poster(c, 8.0, 8.6, 1.6, 1.3, (90, 140, 200)); poster(c, 9.9, 8.6, 1.2, 1.3, (220, 120, 80))
    poster(c, -9.6, 8.6, 1.2, 1.3, (120, 180, 110))
    c.rect(-12.5, -12.0, -8.0, 7.5, (64, 74, 88)); c.rect(12.0, 12.5, -8.0, 7.5, (64, 74, 88))
    c.rect(-12.6, -12.5, -8.0, 9.9, OUTLINE); c.rect(12.5, 12.6, -8.0, 9.9, OUTLINE)
    c.rect(-12.5, 12.5, -8.0, -7.5, (64, 74, 88))
    c.rect(-12.5, 12.5, -8.1, -8.0, OUTLINE)
    # skirting inside side walls
    c.rect(-12.0, -11.85, -7.5, 7.5, (150, 116, 84)); c.rect(11.85, 12.0, -7.5, 7.5, (150, 116, 84))
    c.rect(-12.0, 12.0, -7.5, -7.38, (150, 116, 84))

    # side windows + sunlight patches on the floor from the right (east) windows
    for zc in (-5.0, 0.0, 5.0):
        window_side(c, -12.6, -11.9, zc - 1.85, zc + 1.85)
        window_side(c, 11.9, 12.6, zc - 1.85, zc + 1.85)
        a, b = c.P(11.9, zc + 1.75), c.P(11.9, zc - 1.75)
        c.light([a, b, (b[0] - 150, b[1] + 30), (a[0] - 150, a[1] + 30)], 34, clip=c.box(-12.0, 12.0, -7.5, 3.6))

    # platform / teaching area
    pr = c.rect(-7.5, 7.5, 3.66, 7.5, (150, 104, 74))
    for yy in range(pr[1] + 8, pr[3], 9): d.line([pr[0], yy, pr[2], yy], fill=(134, 92, 64))
    for xx in range(pr[0], pr[2], 40): d.line([xx, pr[1], xx, pr[3]], fill=(140, 96, 68))
    c.rect(-7.5, 7.5, 3.6, 3.8, (232, 214, 172)); c.rect(-7.5, 7.5, 3.5, 3.6, (100, 68, 48))

    # chalkboard
    c.rect(-6.0, 6.0, 5.73, 7.59, (120, 84, 54), (70, 48, 32))
    br = c.rect(-5.85, 5.85, 5.95, 7.45, (44, 96, 80))
    n = c.NR
    for _ in range(400):
        d.point((c.R.randint(br[0], br[2]), c.R.randint(br[1], br[3])), fill=(54, 108, 92))
    chalk = (226, 236, 226)
    # little sketches: lines of notes, a graph, a smiley
    for k, w in enumerate((48, 36, 42, 30)):
        y = br[1] + 7 + k * 6; d.line([br[0] + 10, y, br[0] + 10 + w, y], fill=chalk)
    gx, gy = br[2] - 70, br[3] - 6
    d.line([gx, gy, gx, gy - 26], fill=chalk); d.line([gx, gy, gx + 50, gy], fill=chalk)
    d.line([gx + 2, gy - 4, gx + 14, gy - 10, gx + 26, gy - 8, gx + 40, gy - 22], fill=(246, 196, 110))
    c.rect(-5.9, 5.9, 5.75, 5.95, (150, 110, 76))   # chalk tray
    c.rect(3.5, 3.84, 5.79, 5.9, (255, 246, 218)); c.rect(3.95, 4.15, 5.79, 5.9, (240, 140, 140))
    c.rect(4.4, 5.0, 5.77, 5.92, (220, 160, 100), OUTLINE)

    # lectern / teacher desk
    c.rect(-2.0, 2.0, 3.79, 5.07, (118, 76, 50), OUTLINE)
    tr = c.rect(-1.9, 1.9, 3.95, 4.98, (176, 120, 78))
    for yy in range(tr[1] + 4, tr[3], 5): d.line([tr[0] + 1, yy, tr[2] - 1, yy], fill=(160, 106, 68))
    c.rect(-1.9, 1.9, 3.79, 3.95, (90, 58, 40))
    c.rect(-1.42, -0.43, 4.27, 4.84, (60, 66, 80), OUTLINE); c.rect(-1.3, -0.55, 4.38, 4.75, (110, 170, 210))  # laptop
    c.rect(0.55, 1.3, 4.2, 4.8, (250, 246, 230), (180, 170, 150))   # papers
    for k in range(3): c.rect(0.65, 1.2 - k * 0.12, 4.65 - k * 0.15, 4.68 - k * 0.15, (160, 160, 170))
    p = c.P(1.65, 4.6); d.ellipse([p[0] - 4, p[1] - 4, p[0] + 4, p[1] + 4], fill=(240, 240, 236), outline=OUTLINE)  # mug

    # student desks (3 x 3) + chairs, matching colliders
    for dx in (-7.0, 0.0, 7.0):
        for dz in (1.95, -0.99, -3.93):
            c.rect(dx - 1.9, dx + 1.9, dz - 0.46, dz + 0.46, (98, 64, 44))
            t = c.rect(dx - 1.82, dx + 1.82, dz - 0.36, dz + 0.4, (206, 152, 100))
            for yy in range(t[1] + 3, t[3], 4): d.line([t[0] + 1, yy, t[2] - 1, yy], fill=(194, 140, 90))
            d.line([t[0] + 1, t[1] + 1, t[2] - 1, t[1] + 1], fill=(232, 186, 132))
            c.rect(dx - 1.82, dx + 1.82, dz - 0.46, dz - 0.36, (150, 104, 70))
            # random items on desks
            it = c.R.random()
            if it < 0.35: c.rect(dx - 1.2, dx - 0.5, dz - 0.2, dz + 0.25, (250, 246, 230), (170, 160, 140))
            elif it < 0.6: c.rect(dx + 0.4, dx + 1.1, dz - 0.15, dz + 0.25, c.R.choice([(80, 120, 200), (200, 90, 90), (90, 160, 100)]), OUTLINE)
            for cx in (dx - 0.97, dx + 0.97):
                cz = dz - 0.7 - 0.34
                c.rect(cx - 0.47, cx + 0.47, cz - 0.34, cz + 0.34, OUTLINE)
                c.rect(cx - 0.4, cx + 0.4, cz - 0.27, cz + 0.27, (110, 150, 166))
                c.rect(cx - 0.4, cx + 0.4, cz - 0.27, cz - 0.15, (84, 118, 134))
                c.rect(cx - 0.4, cx + 0.4, cz + 0.17, cz + 0.27, (148, 186, 198))

    # corner props (out of the walking lanes)
    plant(c, -11.1, 6.3); plant(c, 11.1, 6.3)
    bin_r = c.rect(10.7, 11.5, -7.3, -6.5, (90, 110, 130), OUTLINE); d.ellipse([bin_r[0] + 3, bin_r[1] + 3, bin_r[2] - 3, bin_r[3] - 3], fill=(60, 72, 86))

    # door at the bottom: threshold + mat
    c.rect(-1.3, 1.3, -8.1, -7.5, (120, 84, 54)); c.rect(-1.35, -1.23, -8.1, -7.43, OUTLINE); c.rect(1.23, 1.35, -8.1, -7.43, OUTLINE)
    m = c.rect(-1.25, 1.25, -7.48, -6.4, (84, 104, 122), OUTLINE)
    for xx in range(m[0] + 3, m[2], 4): d.line([xx, m[1] + 2, xx, m[3] - 2], fill=(70, 88, 104))
    c.save(out)


# ====================================================================== hallway
def hallway(out):
    c = Canvas(-23, 23, -13, 13, 9)
    c.tex([0, 0, c.W - 1, c.H - 1], noise_fill((40, 46, 58), c.NR, 3))
    c.tex(c.box(-20.5, 20.5, -6.0, 6.0), tile_floor(c.NR))
    c.to_image(); d = c.d

    # side bands of the floor: darker border tiles along walls
    for z0, z1 in ((3.68, 3.83), (-3.83, -3.68)):
        c.rect(-20.5, 20.5, z0, z1, (176, 146, 110))
    # back wall face (north) with notice boards etc.
    wall_band(c, -21, 21, 6.0, 8.4, face=(214, 222, 214), trim=(120, 140, 136))
    c.rect(-21, 21, 8.4, 8.7, (64, 74, 88)); c.rect(-21, 21, 8.7, 8.8, OUTLINE)
    c.rect(-21, -20.5, -6.5, 6.0, (64, 74, 88)); c.rect(20.5, 21, -6.5, 6.0, (64, 74, 88))
    c.rect(-21.1, -21, -6.6, 8.8, OUTLINE); c.rect(21, 21.1, -6.6, 8.8, OUTLINE)
    c.rect(-21, 21, -6.5, -6.0, (64, 74, 88)); c.rect(-21, 21, -6.6, -6.5, OUTLINE)
    # notice board between lockers
    nb = c.rect(-4.9, -3.6, 6.55, 7.95, (180, 132, 86), (110, 76, 48))
    nb = c.rect(3.6, 4.9, 6.55, 7.95, (180, 132, 86), (110, 76, 48))
    for nx in (-4.25, 4.25):
        for k in range(3):
            poster(c, nx - 0.3 + (k % 2) * 0.6, 7.6 - k * 0.45, 0.5, 0.42, c.R.choice([(90, 140, 200), (220, 120, 80), (120, 180, 110), (240, 200, 90)]))
    clock(c, 0, 7.4)
    poster(c, 14.5, 7.3, 1.4, 1.4, (90, 140, 200)); poster(c, 16.3, 7.3, 1.0, 1.4, (220, 120, 80))
    # fire extinguisher box + fountain near the cafeteria end
    fe = c.rect(18.6, 19.4, 6.6, 7.8, (210, 60, 56), OUTLINE)
    c.rect(18.75, 19.25, 7.35, 7.6, (255, 236, 220)); c.rect(18.85, 19.15, 6.75, 7.2, (170, 40, 40))

    # classroom door (north wall, x -18.3..-15.7)
    dr = c.rect(-18.3, -15.7, 6.0, 8.2, (150, 104, 70), OUTLINE)
    for k, xx in enumerate((-17.65, -16.35)):
        c.rect(xx - 0.55, xx + 0.55, 6.15, 8.0, (170, 120, 80), (110, 76, 48))
        c.rect(xx - 0.35, xx + 0.35, 7.2, 7.8, (150, 200, 222), OUTLINE)
    c.rect(-17.12, -17.05, 6.8, 7.1, (240, 220, 150)); c.rect(-16.95, -16.88, 6.8, 7.1, (240, 220, 150))
    c.rect(-18.35, -18.23, 5.93, 6.57, OUTLINE); c.rect(-15.77, -15.65, 5.93, 6.57, OUTLINE)
    m = c.rect(-18.3, -15.7, 4.76, 6.0, (84, 104, 122), OUTLINE)
    for xx in range(m[0] + 3, m[2], 4): d.line([xx, m[1] + 2, xx, m[3] - 2], fill=(70, 88, 104))

    # lockers (three banks against the north wall)
    for lx0 in (-12.3, -3.3, 5.7):
        c.rect(lx0, lx0 + 6.6, 4.59, 5.95, OUTLINE)
        c.rect(lx0 + 0.1, lx0 + 6.5, 4.5, 4.62, (30, 34, 44))
        for k in range(6):
            x = lx0 + 0.08 + k * 1.07
            col = (122, 160, 168) if k % 2 == 0 else (112, 150, 160)
            r = c.rect(x, x + 1.0, 4.67, 5.89, col)
            d.line([r[0], r[1], r[2], r[1]], fill=lite(col, 30)); d.line([r[0], r[1], r[0], r[3]], fill=lite(col, 14))
            for v in range(3): d.line([r[0] + 4, r[1] + 4 + v * 3, r[2] - 4, r[1] + 4 + v * 3], fill=dark(col, 30))
            c.rect(x + 0.78, x + 0.88, 4.9, 5.15, (60, 66, 80))
            c.rect(x + 0.1, x + 0.35, 5.0, 5.12, (240, 236, 220))    # name tag
    # sunlight from the south windows
    for wx in (-17.5, -12.5, -7.5, -2.5, 2.5, 7.5, 12.5, 17.5):
        a, b = c.P(wx - 1.75, -6.0), c.P(wx + 1.75, -6.0)
        c.light([a, b, (b[0] + 40, b[1] - 110), (a[0] + 40, a[1] - 110)], 30, clip=c.box(-20.5, 20.5, -6.0, 6.0))
    # south windows (in the wall)
    for wx in (-17.5, -12.5, -7.5, -2.5, 2.5, 7.5, 12.5, 17.5):
        r = c.rect(wx - 1.85, wx + 1.85, -6.59, -5.87, OUTLINE)
        g = [r[0] + 2, r[1] + 2, r[2] - 2, r[3] - 2]; d.rectangle(g, fill=(150, 200, 222))
        d.line([(g[0] + g[2]) // 2, g[1], (g[0] + g[2]) // 2, g[3]], fill=OUTLINE)
        d.line([g[0] + 6, g[3] - 1, g[0] + 16, g[1]], fill=(222, 240, 248)); d.line([g[0] + 40, g[3] - 1, g[0] + 50, g[1]], fill=(222, 240, 248))
    # plants and a bench in the south corners
    for px in (-19.8, 19.8): plant(c, px, -5.2)
    bench = c.rect(-1.6, 1.6, -5.9, -5.25, (98, 64, 44)); c.rect(-1.5, 1.5, -5.8, -5.35, (196, 140, 92))
    for xx in range(bench[0] + 5, bench[2], 6): d.line([xx, bench[1] + 3, xx, bench[3] - 3], fill=(176, 122, 78))

    # queue guide: footprints / arrows toward the cafeteria along the line
    for x in np.arange(-10.6, 19.5, 3.3):
        p = c.P(x, -1.2); d.polygon([(p[0] - 5, p[1] - 4), (p[0] + 4, p[1]), (p[0] - 5, p[1] + 4)], fill=(196, 172, 120))
    # cafeteria direction floor sign
    p = c.P(19.6, 2.2)
    d.polygon([(p[0] - 16, p[1] - 6), (p[0] + 4, p[1] - 6), (p[0] + 4, p[1] - 12), (p[0] + 18, p[1]), (p[0] + 4, p[1] + 12), (p[0] + 4, p[1] + 6), (p[0] - 16, p[1] + 6)], fill=(226, 184, 66), outline=(150, 116, 40))

    # join-here mat
    mr = c.rect(-13.92, -12.08, -1.35, 0.75, (236, 196, 90), (150, 116, 40))
    ir = c.rect(-13.75, -12.25, -1.18, 0.58, (190, 132, 70))
    for k in range(ir[1], ir[3], 8): d.line([ir[0], k, ir[2], k], fill=(176, 120, 62))
    c.text('▼', -13.0, -0.25, 18, (255, 240, 210))
    for x in (-16.9, -15.95, -15.0):
        c.rect(x - 0.28, x + 0.28, -0.39, -0.22, (176, 132, 84))
    c.save(out)


# ====================================================================== cafeteria
CAFE_TABLES = [(-11.0, 4.2), (-4.5, 4.2), (4.5, 4.2), (11.0, 4.2), (-11.0, -4.2), (-4.5, -4.2), (4.5, -4.2), (11.0, -4.2)]
CAFE_TABLE_HALF = (1.6, 0.55)   # table top half size; chairs sit above and below


def cafeteria(out):
    c = Canvas(-23, 23, -13, 13, 21)
    c.tex([0, 0, c.W - 1, c.H - 1], noise_fill((40, 46, 58), c.NR, 3))
    c.tex(c.box(-20.5, 20.5, -6.0, 6.0), tile_floor(c.NR, (226, 222, 210), (200, 212, 206), 20))
    c.to_image(); d = c.d

    # north wall: serving line seen as the wall face
    wall_band(c, -21, 21, 6.0, 8.8, face=(236, 226, 204), trim=(120, 140, 136))
    c.rect(-21, 21, 8.8, 9.1, (64, 74, 88)); c.rect(-21, 21, 9.1, 9.2, OUTLINE)
    c.rect(-21, -20.5, -6.5, 6.0, (64, 74, 88)); c.rect(20.5, 21, -6.5, 6.0, (64, 74, 88))
    c.rect(-21.1, -21, -6.6, 9.2, OUTLINE); c.rect(21, 21.1, -6.6, 9.2, OUTLINE)
    c.rect(-21, 21, -6.5, -6.0, (64, 74, 88)); c.rect(-21, 21, -6.6, -6.5, OUTLINE)
    # serving counter (stainless) with food trays, inside the wall band
    c.rect(-12.5, 18.5, 6.05, 7.3, (176, 184, 192), OUTLINE)
    c.rect(-12.4, 18.4, 6.1, 6.3, (140, 148, 158))
    for k, x in enumerate(range(-12, 18, 3)):
        r = c.rect(x + 0.2, x + 2.6, 6.45, 7.15, (110, 118, 128), OUTLINE)
        food = [(246, 236, 210), (220, 120, 70), (120, 170, 80), (250, 210, 90), (190, 70, 60), (240, 240, 232)][k % 6]
        d.rectangle([r[0] + 2, r[1] + 2, r[2] - 2, r[3] - 2], fill=food)
        for _ in range(14):
            d.point((c.R.randint(r[0] + 2, r[2] - 2), c.R.randint(r[1] + 2, r[3] - 2)), fill=dark(food, 30))
    # sneeze guard glass
    c.light([c.P(-12.5, 7.6), c.P(18.5, 7.6), c.P(18.5, 7.35), c.P(-12.5, 7.35)], 90, (200, 230, 240))
    # menu boards and lamps above the counter
    for mx in (-6.0, 3.0, 12.0):
        mb = c.rect(mx - 1.8, mx + 1.8, 7.7, 8.6, (44, 60, 54), (110, 76, 48))
        for k in range(3):
            y = mb[1] + 4 + k * 5; d.line([mb[0] + 5, y, mb[0] + 30 + c.R.randint(0, 20), y], fill=(230, 232, 220))
            d.line([mb[2] - 14, y, mb[2] - 5, y], fill=(246, 196, 110))
    # tray return + water dispenser near the door side
    c.rect(-14.8, -13.2, 6.2, 8.2, (170, 178, 186), OUTLINE)
    for k in range(5): c.rect(-14.6, -13.4, 6.4 + k * 0.32, 6.6 + k * 0.32, (120, 160, 200))
    c.rect(19.0, 20.0, 6.3, 8.0, (226, 232, 238), OUTLINE); c.rect(19.2, 19.8, 7.3, 7.8, (120, 180, 220))
    c.rect(19.35, 19.65, 6.7, 6.9, (60, 66, 80))

    # doorway (north wall, x -18.3..-15.7): open double door
    c.rect(-18.3, -15.7, 6.0, 8.6, (64, 74, 88))
    c.rect(-18.2, -15.8, 6.0, 8.4, (206, 198, 176))
    c.rect(-18.35, -18.23, 5.93, 8.6, OUTLINE); c.rect(-15.77, -15.65, 5.93, 8.6, OUTLINE)
    m = c.rect(-18.3, -15.7, 4.76, 6.0, (84, 104, 122), OUTLINE)
    for xx in range(m[0] + 3, m[2], 4): d.line([xx, m[1] + 2, xx, m[3] - 2], fill=(70, 88, 104))

    # sunlight from the south windows
    for wx in (-17.5, -12.5, -7.5, -2.5, 2.5, 7.5, 12.5, 17.5):
        a, b = c.P(wx - 1.75, -6.0), c.P(wx + 1.75, -6.0)
        c.light([a, b, (b[0] + 40, b[1] - 110), (a[0] + 40, a[1] - 110)], 30, clip=c.box(-20.5, 20.5, -6.0, 6.0))
    for wx in (-17.5, -12.5, -7.5, -2.5, 2.5, 7.5, 12.5, 17.5):
        r = c.rect(wx - 1.85, wx + 1.85, -6.59, -5.87, OUTLINE)
        g = [r[0] + 2, r[1] + 2, r[2] - 2, r[3] - 2]; d.rectangle(g, fill=(150, 200, 222))
        d.line([(g[0] + g[2]) // 2, g[1], (g[0] + g[2]) // 2, g[3]], fill=OUTLINE)
        d.line([g[0] + 6, g[3] - 1, g[0] + 16, g[1]], fill=(222, 240, 248))

    # dining tables with stools (colliders are added in the scene for these)
    hx, hz = CAFE_TABLE_HALF
    for tx, tz in CAFE_TABLES:
        for sx in (-1.0, 0.0, 1.0):
            for sz in (tz + hz + 0.4, tz - hz - 0.4):
                p = c.P(tx + sx, sz); d.ellipse([p[0] - 6, p[1] - 6, p[0] + 6, p[1] + 6], fill=(230, 120, 70), outline=OUTLINE)
                d.ellipse([p[0] - 3, p[1] - 4, p[0] + 2, p[1] - 1], fill=(250, 170, 120))
        c.rect(tx - hx - 0.08, tx + hx + 0.08, tz - hz - 0.08, tz + hz + 0.08, OUTLINE)
        t = c.rect(tx - hx, tx + hx, tz - hz, tz + hz, (238, 234, 222))
        d.line([t[0] + 1, t[1] + 1, t[2] - 1, t[1] + 1], fill=(255, 255, 250))
        c.rect(tx - hx, tx + hx, tz - hz, tz - hz + 0.12, (196, 190, 176))
        for k in range(c.R.randint(1, 3)):   # leftover trays / cups
            ox = c.R.uniform(-1.1, 0.7)
            r = c.rect(tx + ox, tx + ox + 0.5, tz - 0.25, tz + 0.15, (130, 170, 200), OUTLINE)
        p = c.P(tx + 1.2, tz + 0.2); d.ellipse([p[0] - 3, p[1] - 3, p[0] + 3, p[1] + 3], fill=(250, 250, 250), outline=(150, 150, 150))

    # the special table in the middle where the fried rice appears
    p = c.P(0, 0)
    d.ellipse([p[0] - 40, p[1] - 30, p[0] + 40, p[1] + 30], fill=(246, 214, 120), outline=(170, 120, 50), width=2)
    d.ellipse([p[0] - 34, p[1] - 24, p[0] + 34, p[1] + 24], outline=(255, 236, 170))
    for a in range(0, 360, 30):
        import math
        x1, y1 = p[0] + math.cos(math.radians(a)) * 48, p[1] + math.sin(math.radians(a)) * 36
        x2, y2 = p[0] + math.cos(math.radians(a)) * 56, p[1] + math.sin(math.radians(a)) * 42
        d.line([x1, y1, x2, y2], fill=(246, 214, 120), width=2)

    for px in (-19.8, 19.8): plant(c, px, -5.2)
    c.save(out)


if __name__ == '__main__':
    out = sys.argv[1]
    classroom(os.path.join(out, 'Stage02Classroom.png'))
    hallway(os.path.join(out, 'Stage02Hallway.png'))
    cafeteria(os.path.join(out, 'Stage02Cafeteria.png'))
    print('ok')
