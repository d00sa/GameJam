"""Makes the game's 8-bit music and sound effects as .wav files (no downloads)."""
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(7)

def write(path, x, level=0.7):
    # level = loudest point of the file (0..1). Small UI sounds are kept quiet on purpose.
    x = np.asarray(x, dtype=np.float64)
    peak = np.max(np.abs(x)) or 1.0
    x = x / peak * level
    data = (np.clip(x, -1, 1) * 32767).astype('<i2')
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())

def t_of(n): return np.arange(n) / SR

def onepole(x, k):
    from itertools import accumulate
    return np.fromiter(accumulate(x, lambda a, v: a + (v - a) * k), float, len(x))
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)

def square(f, n, duty=0.5, vib=0.0, vibhz=5.5):
    t = t_of(n)
    ph = np.cumsum(f * (1 + vib * np.sin(2 * np.pi * vibhz * t)) / SR)
    return np.where((ph % 1.0) < duty, 1.0, -1.0)

def soft(f, n, duty=0.5, vib=0.0, warmth=0.18):
    # square wave run through a gentle low-pass: rounder, less 'beepy'
    return onepole(square(f, n, duty, vib), warmth) * (1.2 + 0.6 * (0.18 - warmth) / 0.18)

def triangle(f, n):
    ph = (np.arange(n) * f / SR) % 1.0
    return 4 * np.abs(ph - 0.5) - 1

def noise(n): return rng.uniform(-1, 1, n)

def env(n, a=0.005, d=0.08, s=0.6, r=0.04):
    e = np.ones(n) * s
    A, D, R = int(a * SR), int(d * SR), int(r * SR)
    A = min(A, n); e[:A] = np.linspace(0, 1, A, endpoint=False) if A else e[:A]
    D2 = min(D, max(0, n - A)); e[A:A + D2] = np.linspace(1, s, D2, endpoint=False) if D2 else e[A:A + D2]
    R = min(R, n); 
    if R: e[n - R:] *= np.linspace(1, 0, R)
    return e

def lowpass(x, k):
    y = np.empty_like(x); acc = 0.0
    for i, v in enumerate(x):
        acc += (v - acc) * k; y[i] = acc
    return y


# ---------------- drums ----------------
def kick(n):
    t = t_of(n); f = 120 * np.exp(-t * 30) + 45
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 14)
def snare(n):
    t = t_of(n)
    return (noise(n) * 0.7 + np.sin(2 * np.pi * 190 * t) * 0.4) * np.exp(-t * 22)
def hat(n):
    t = t_of(n); x = noise(n); x = x - onepole(x, 0.5)
    return x * np.exp(-t * 70)

# ---------------- music ----------------
SCALES = {'major': [0, 2, 4, 5, 7, 9, 11], 'minor': [0, 2, 3, 5, 7, 8, 10],
          'phrygian': [0, 1, 3, 5, 7, 8, 10]}
CHORD_STEPS = {'I': 0, 'ii': 1, 'iii': 2, 'IV': 3, 'V': 4, 'vi': 5, 'vii': 6}

def chord(root, scale, degree):
    sc = SCALES[scale]
    def note(i):
        return root + sc[i % 7] + 12 * (i // 7)
    return [note(degree), note(degree + 2), note(degree + 4)]

def song(name, root, scale, bpm, progression, style, bars=16, seed=1, lead_duty=0.25, swing=0.0):
    r = np.random.default_rng(seed)
    beat = 60.0 / bpm
    sixteenth = beat / 4
    total = int(bars * 4 * beat * SR)
    mix = {k: np.zeros(total + SR) for k in ('lead', 'arp', 'bass', 'drum')}
    sc = SCALES[scale]
    degs = [CHORD_STEPS[p] for p in progression]

    def put(track, start, x, gain):
        s = int(start * SR)
        mix[track][s:s + len(x)] += x * gain

    def tswing(step):
        return step * sixteenth + (swing * sixteenth if step % 2 == 1 else 0)

    # melody: motif for 2 bars, repeat with variation; phrase A A' B A
    rhythms = style['rhythms']
    lo, hi = root + 12, root + 26
    def scale_notes():
        out = []
        for o in range(-1, 4):
            for s in sc:
                m = root + 12 * o + s
                if lo <= m <= hi: out.append(m)
        return out
    pool = scale_notes()

    def make_phrase(bar0):
        notes = []
        cur = r.choice([n for n in pool if (n - root) % 12 in [(sc[degs[bar0 % len(degs)]] + k) % 12 for k in (0,)]] or pool)
        for b in range(2):
            deg = degs[(bar0 + b) % len(degs)]
            ch = [m % 12 for m in chord(root, scale, deg)]
            rh = rhythms[r.integers(len(rhythms))]
            pos = 0
            for length in rh:
                if length < 0:  # rest
                    pos += -length; continue
                strong = pos % 8 == 0
                cands = [n for n in pool if (n % 12) in ch] if strong else pool
                near = sorted(cands, key=lambda n: abs(n - cur) + r.random() * 3)
                cur = near[min(len(near) - 1, r.integers(0, 3))]
                notes.append((b * 16 + pos, length, cur))
                pos += length
        return notes

    phrases = {}
    form = style.get('form', 'AABA')
    for i, letter in enumerate(form * (bars // (2 * len(form)) + 1)):
        if i * 2 >= bars: break
        if letter not in phrases:
            phrases[letter] = make_phrase(i * 2)
        ph = phrases[letter]
        if letter == 'A' and i > 0 and r.random() < 0.5:   # small variation
            ph = [(p, l, n + (r.choice([-2, 0, 0, 2]) if j == len(ph) - 1 else 0)) for j, (p, l, n) in enumerate(ph)]
        for p, l, n in ph:
            start = (i * 2 * 16 + p)
            dur = l * sixteenth * style.get('legato', 0.9)
            nn = int(dur * SR)
            x = (soft(hz(n), nn, lead_duty, vib=0.004 if l >= 4 else 0, warmth=0.14) * 0.7 + triangle(hz(n), nn) * 0.5) * env(nn, 0.01, 0.08, 0.5, 0.05)
            put('lead', tswing(start), x, style.get('lead_gain', 0.22))

    for bar in range(bars):
        deg = degs[bar % len(degs)]
        ch = chord(root, scale, deg)
        if style.get('seventh'):
            ch = ch + [chord(root, scale, deg + 6)[0]]
        t0 = bar * 16
        # arpeggio / pad
        if style.get('arp', True):
            pat = style.get('arp_pattern', [0, 1, 2, 1])
            step = style.get('arp_step', 2)
            for i in range(0, 16, step):
                n = ch[pat[(i // step) % len(pat)]] + 12
                nn = int(step * sixteenth * 0.8 * SR)
                put('arp', tswing(t0 + i), soft(hz(n), nn, 0.25, warmth=0.1) * env(nn, 0.006, 0.05, 0.3, 0.03), style.get('arp_gain', 0.07) * 0.6)
        # tense tremolo pad: fast trembling high notes (chord 3rd and 5th)
        if style.get('tremolo'):
            nn = int(16 * sixteenth * SR); t = t_of(nn)
            pad = sum(triangle(hz(m + 24), nn) for m in ch[1:]) * (0.55 + 0.45 * np.sin(2 * np.pi * 14 * t))
            put('arp', tswing(t0), pad * env(nn, 0.05, 0.1, 0.9, 0.05), style['tremolo'])
        # bass
        bass = style['bass']
        for pos, off, length in bass:
            n = ch[0] - 12 + off
            nn = int(length * sixteenth * 0.92 * SR)
            put('bass', tswing(t0 + pos), triangle(hz(n), nn) * env(nn, 0.003, 0.05, 0.8, 0.02), 0.34)
        # drums
        for pos, kind in style.get('drums', []):
            if kind == 'k': put('drum', tswing(t0 + pos), kick(int(0.18 * SR)), 0.55)
            elif kind == 's': put('drum', tswing(t0 + pos), snare(int(0.14 * SR)), 0.28)
            elif kind == 'h': put('drum', tswing(t0 + pos), hat(int(0.04 * SR)), 0.08)
        if style.get('fill') and bar % 4 == 3:
            for p in (12, 13, 14, 15):
                put('drum', tswing(t0 + p), snare(int(0.08 * SR)), 0.18)

    out = sum(mix.values())[:total]
    # tails from the end wrap round to the start, so the loop is seamless
    tail = sum(mix.values())[total:]
    out[:len(tail)] += tail
    out = onepole(out, 0.4)
    write(os.path.join(OUT, 'BGM', name + '.wav'), out, 0.75)
    return len(out) / SR

FOUR = [(0, 'k'), (4, 's'), (8, 'k'), (12, 's')] + [(i, 'h') for i in range(0, 16, 2)]
ROCK = [(0, 'k'), (4, 's'), (6, 'k'), (8, 'k'), (12, 's')] + [(i, 'h') for i in range(0, 16, 2)]
FAST = [(0, 'k'), (4, 's'), (8, 'k'), (10, 'k'), (12, 's')] + [(i, 'h') for i in range(16)]
SOFT = [(0, 'k'), (8, 'k'), (12, 'h'), (4, 'h')]
TICK = [(0, 'k'), (8, 'h'), (4, 'h'), (12, 'h')]

R_EASY = [[4, 4, 4, 4], [2, 2, 4, 4, 4], [4, 2, 2, 8], [6, 2, 8], [4, 4, 8], [2, 2, 2, 2, 8]]
R_BUSY = [[2, 2, 2, 2, 2, 2, 4], [1, 1, 2, 2, 2, 4, 4], [2, 2, 4, 2, 2, 4], [4, 2, 2, 2, 2, 4]]
R_SLOW = [[8, 8], [4, 4, 8], [6, 2, 8], [12, 4], [4, -4, 8]]
R_SPARSE = [[4, -4, 4, -4], [2, -2, 4, -8], [-4, 4, -4, 4], [8, -8]]

lengths = {}
lengths['Title'] = song('Title', 60, 'major', 124, ['I', 'V', 'vi', 'IV'], dict(rhythms=R_EASY,
    bass=[(0, 0, 4), (4, 7, 4), (8, 12, 4), (12, 7, 4)], drums=FOUR, fill=True), seed=3)
lengths['Town'] = song('Town', 65, 'major', 104, ['I', 'vi', 'ii', 'V'], dict(rhythms=R_EASY,
    bass=[(0, 0, 3), (6, 7, 2), (8, 0, 3), (14, 7, 2)], drums=[(0, 'k'), (8, 'k'), (4, 'h'), (12, 'h'), (10, 'h')],
    arp_pattern=[0, 2, 1, 2], lead_gain=0.2), seed=11, swing=0.33)
lengths['Campus'] = song('Campus', 67, 'major', 112, ['I', 'IV', 'vi', 'V'], dict(rhythms=R_EASY,
    bass=[(0, 0, 4), (4, 0, 2), (6, 7, 2), (8, 0, 4), (12, 7, 4)], drums=FOUR), seed=21, lead_duty=0.5)
lengths['Cafeteria'] = song('Cafeteria', 62, 'major', 136, ['I', 'IV', 'V', 'IV'], dict(rhythms=R_BUSY,
    bass=[(0, 0, 2), (4, 7, 2), (8, 0, 2), (12, 7, 2)], drums=FOUR, legato=0.6, arp_step=4), seed=5)
lengths['Battle'] = song('Battle', 57, 'minor', 152, ['I', 'vi', 'vii', 'I'], dict(rhythms=R_BUSY,
    bass=[(i, 0 if i % 4 == 0 else 12 if i % 4 == 2 else 0, 2) for i in range(0, 16, 2)], drums=ROCK, fill=True,
    arp_gain=0.06), seed=9, lead_duty=0.5)
lengths['Office'] = song('Office', 60, 'major', 92, ['ii', 'V', 'I', 'vi'], dict(rhythms=R_SLOW,
    bass=[(0, 0, 6), (6, 7, 2), (8, 4, 8)], drums=SOFT, arp_pattern=[0, 1, 2, 1], arp_step=2, arp_gain=0.06,
    lead_gain=0.18), seed=13, lead_duty=0.125, swing=0.25)
# chase: dark phrygian, racing 16th bass, double "heartbeat" kicks, trembling pad -> urgent and scary
HEART = [(0, 'k'), (2, 'k'), (8, 'k'), (10, 'k'), (4, 's'), (12, 's')] + [(i, 'h') for i in range(0, 16, 2)]
lengths['Chase'] = song('Chase', 57, 'phrygian', 184, ['I', 'ii', 'I', 'vii'], dict(rhythms=R_BUSY,
    bass=[(i, 12 if i % 8 == 6 else 0, 1) for i in range(16)], drums=HEART, fill=True, arp=False,
    tremolo=0.05, lead_gain=0.2, form='AABB'), seed=41, lead_duty=0.125)
lengths['Roulette'] = song('Roulette', 57, 'minor', 108, ['I', 'IV', 'V', 'I'], dict(rhythms=R_SPARSE,
    bass=[(0, 0, 2), (4, 0, 2), (8, 0, 2), (12, 7, 2)], drums=TICK, arp_pattern=[0, 2], arp_step=4, arp_gain=0.05),
    seed=23, lead_duty=0.25)

# ---------------- sound effects ----------------
def sfx(name, x, level): write(os.path.join(OUT, 'SFX', name + '.wav'), x, level)
def blip(f, dur, duty=0.5, decay=40):
    n = int(dur * SR); t = t_of(n)
    return (soft(f, n, duty, warmth=0.12) * 0.6 + np.sin(2 * np.pi * f * t) * 0.6) * np.exp(-t * decay) * np.minimum(1, t * 400)
def seq(parts, gap=0.0):
    out = []
    for p in parts:
        out.append(p); out.append(np.zeros(int(gap * SR)))
    return np.concatenate(out)

sfx('Click', blip(900, 0.04, 0.5, 80), 0.3)
sfx('Talk', blip(520, 0.035, 0.5, 60), 0.32)
sfx('Select', seq([blip(587, 0.06, 0.5, 30), blip(784, 0.09, 0.5, 25)]), 0.25)
sfx('Cursor', blip(660, 0.03, 0.5, 90), 0.14)
sfx('Pickup', seq([blip(hz(m), 0.07, 0.5, 16) for m in (72, 76, 79)]), 0.26)
n = int(0.07 * SR); x = onepole(noise(n), 0.05) * np.exp(-t_of(n) * 55); sfx('Step', x, 0.18)
n = int(0.9 * SR); t = t_of(n); x = onepole(noise(n), 0.35) * np.exp(-t * 5)
x += sum(np.sin(2 * np.pi * (600 + 900 * rng.random()) * t) * np.exp(-np.maximum(t - d, 0) * 40) * (t > d) * 0.15
         for d in rng.uniform(0.05, 0.6, 9))
sfx('Splash', onepole(x, 0.5), 0.5)
n = int(0.25 * SR); t = t_of(n); x = onepole(noise(n) - onepole(noise(n), 0.3), 0.4) * np.exp(-t * 18); sfx('Squirt', x, 0.3)
def fanfare(notes, beat):
    parts = []
    for m, l in notes:
        nn = int(l * beat * SR)
        tone = (soft(hz(m), nn, 0.5, warmth=0.12) * 0.6 + triangle(hz(m), nn) * 0.5) * env(nn, 0.008, 0.06, 0.6, 0.08) + triangle(hz(m - 12), nn) * 0.4 * env(nn)
        parts.append(tone)
    return np.concatenate(parts)
sfx('StageClear', level=0.4, x=fanfare([(72, 0.5), (76, 0.5), (79, 0.5), (84, 1.5)], 0.18))
sfx('Clear', level=0.45, x=fanfare([(67, 0.5), (72, 0.5), (76, 0.5), (79, 1), (76, 0.5), (79, 0.5), (84, 2.5)], 0.2))
sfx('GameOver', level=0.4, x=fanfare([(67, 1), (66, 1), (65, 1), (64, 3)], 0.28))
# bus engine loop: whole number of cycles so it loops cleanly
n = SR * 2; t = t_of(n)
eng = (np.sin(2 * np.pi * 42 * t) + 0.5 * np.sin(2 * np.pi * 84 * t) + 0.25 * np.sign(np.sin(2 * np.pi * 21 * t)))
rum = onepole(noise(n), 0.02) * 3
sfx('BusEngine', (eng * 0.6 + rum) * (1 + 0.15 * np.sin(2 * np.pi * 3 * t)), 0.75)
# ---------------- professor battle ----------------
lengths['ProfessorBattle'] = song('ProfessorBattle', 59, 'minor', 164, ['I', 'vii', 'vi', 'vii'], dict(rhythms=R_BUSY,
    bass=[(i, 12 if i % 4 == 2 else 0, 2) for i in range(0, 16, 2)], drums=ROCK, fill=True, arp_step=2,
    arp_pattern=[0, 1, 2, 1], arp_gain=0.06, lead_gain=0.21, form='ABAC'), seed=31, lead_duty=0.25)

def _slide(f0, f1, n, duty, k):
    f = f0 * (f1 / f0) ** k
    ph = np.cumsum(f / SR)
    return onepole(np.where((ph % 1.0) < duty, 1.0, -1.0), 0.14)

# encounter: fast swirling run up, then a punchy hit
run = np.concatenate([blip(hz(m), 0.045, 0.5, 20) for m in (64, 67, 71, 74, 76, 79, 83, 86, 83, 86, 88, 91)])
n = int(0.5 * SR); t = t_of(n)
punch = (np.sin(2 * np.pi * np.cumsum(90 * np.exp(-t * 8) + 40) / SR) * np.exp(-t * 6) * 1.2
         + onepole(noise(n), 0.3) * np.exp(-t * 14) * 0.5
         + (soft(hz(71), n, 0.5) * 0.4 + triangle(hz(59), n) * 0.5) * np.exp(-t * 3))
sfx('Encounter', np.concatenate([run, punch]), 0.45)

n = int(0.16 * SR); t = t_of(n); w = np.sin(np.pi * t / t[-1])
sfx('Lunge', (onepole(noise(n), 0.12) * (1 - w) + onepole(noise(n), 0.37) * w) * w, 0.22)

def thump(dur, body, crunch):
    n = int(dur * SR); t = t_of(n)
    return (np.sin(2 * np.pi * np.cumsum(body * np.exp(-t * 25) + 55) / SR) * np.exp(-t * 16)
            + onepole(noise(n), 0.45) * np.exp(-t * 28) * crunch)
sfx('Hit', thump(0.25, 220, 0.9), 0.5)
sfx('HitLight', thump(0.14, 160, 0.5), 0.28)

n = int(0.22 * SR); t = t_of(n)
sfx('Miss', _slide(1400, 500, n, 0.5, np.linspace(0, 1, n)) * np.exp(-t * 9) * 0.6
    + onepole(noise(n), 0.2) * np.sin(np.pi * t / t[-1]) * 0.5, 0.22)

drain = np.concatenate([blip(hz(m), 0.035, 0.5, 60) for m in (84, 83, 81, 79, 77, 76, 74, 72, 71, 69)])
sfx('HpDrain', drain, 0.13)
sfx('Heal', seq([blip(hz(m), 0.06, 0.5, 14) for m in (72, 76, 79, 84, 88)]), 0.24)

n = int(0.7 * SR); t = t_of(n)
sfx('Faint', _slide(700, 90, n, 0.5, np.linspace(0, 1, n) ** 0.7) * np.exp(-t * 2.5), 0.32)

sfx('BattleWin', level=0.42, x=fanfare([(67, 0.5), (67, 0.5), (67, 0.5), (67, 1.5), (63, 1.5), (65, 1.5),
                                         (67, 1), (65, 0.5), (67, 3)], 0.13))
sfx('BattleLose', level=0.35, x=fanfare([(64, 1), (63, 1), (62, 1), (61, 3)], 0.22))

steps = []
for i in range(6):
    n = int(0.06 * SR); steps.append(onepole(noise(n), 0.08) * np.exp(-t_of(n) * 50)); steps.append(np.zeros(int(0.03 * SR)))
sfx('Escape', np.concatenate(steps + [_slide(900, 300, int(0.2 * SR), 0.5, np.linspace(0, 1, int(0.2 * SR))) * 0.4]), 0.22)

# ---------------- more effects ----------------
sfx('Interact', seq([blip(hz(76), 0.05, 0.5, 30), blip(hz(83), 0.09, 0.5, 22)]), 0.42)

# cutting in line: quick shuffle whoosh + a cheeky up-slide "쏙"
n = int(0.18 * SR); t = t_of(n); w = np.sin(np.pi * t / t[-1])
whoosh = onepole(noise(n), 0.3) * w
m = int(0.12 * SR)
n = int(0.32 * SR); t = t_of(n); w = np.sin(np.pi * t / t[-1]) ** 1.5
sfx('CutIn', onepole(noise(n), 0.06 + 0.1 * 0) * w, 0.3)   # just a soft "스윽"

# doom punches: heavy body hit, knock-down thud with a groan, the player getting hurt
n = int(0.22 * SR); t = t_of(n)
punch = (np.sin(2 * np.pi * np.cumsum(160 * np.exp(-t * 30) + 50) / SR) * np.exp(-t * 18) * 1.3
         + onepole(noise(n), 0.6) * np.exp(-t * 45) * 0.9)
sfx('Punch', punch, 0.7)
n = int(0.9 * SR); t = t_of(n)
groan = _slide(260, 110, n, 0.5, np.linspace(0, 1, n)) * np.exp(-t * 2.5) * 0.5
thud = np.zeros(n); k = int(0.35 * SR)
thud[k:] = (np.sin(2 * np.pi * np.cumsum(90 * np.exp(-t[:n - k] * 20) + 40) / SR) * np.exp(-t[:n - k] * 9)
            + onepole(noise(n - k), 0.3) * np.exp(-t[:n - k] * 20) * 0.6)
sfx('KnockDown', groan + thud * 1.4, 0.75)
n = int(0.3 * SR); t = t_of(n)
sfx('Hurt', thump(0.3, 120, 0.6) + _slide(420, 220, n, 0.5, np.linspace(0, 1, n)) * np.exp(-t * 9) * 0.4, 0.55)

# affection drop: sad little down-step "뚜웅"
sfx('AffectionDown', seq([blip(hz(72), 0.09, 0.5, 12), blip(hz(66), 0.22, 0.5, 7)]), 0.4)

# professor closing in: a scare stinger and a creeping loop (whole cycles so it loops)
n = int(1.6 * SR); t = t_of(n)
cluster = sum(_slide(hz(m) * 0.5, hz(m), n, 0.5, np.linspace(0, 1, n) ** 2) for m in (60, 61, 66, 67))
sting = cluster * np.minimum(1, t * 3) * np.exp(-np.maximum(t - 1.2, 0) * 8)
boom = np.sin(2 * np.pi * np.cumsum(70 * np.exp(-t * 3) + 30) / SR) * np.exp(-t * 2)
sfx('Scare', sting * 0.5 + boom, 0.6)
n = SR * 4; t = t_of(n)
drone = (np.sin(2 * np.pi * 55 * t) + 0.6 * np.sin(2 * np.pi * 58.25 * t)       # beating low tones
         + 0.25 * triangle(110 * 1.5 ** (1 / 12) ** 6, n) * (0.5 + 0.5 * np.sin(2 * np.pi * 0.25 * t)))
hiss = onepole(noise(n), 0.03) * 2 * (0.5 + 0.5 * np.sin(2 * np.pi * 0.5 * t))
sfx('Dread', drone + hiss, 0.6)

# cars on the road: an engine hum loop (pitch/volume follow the nearest car in game)
n = SR * 2; t = t_of(n)
car = (np.sign(np.sin(2 * np.pi * 60 * t)) * 0.4 + np.sin(2 * np.pi * 120 * t) * 0.5
       + onepole(noise(n), 0.05) * 2.5)
sfx('CarEngine', onepole(car, 0.25), 0.7)
n = int(0.5 * SR); t = t_of(n)
sfx('Horn', onepole(square(392, n, 0.5) + square(494, n, 0.5), 0.2) * np.minimum(1, t * 60) * np.minimum(1, (t[-1] - t) * 30), 0.35)

# paper: rustle when you grab the map, a crisp crease when a fold lands
n = int(0.35 * SR); t = t_of(n)
crinkle = noise(n) * (rng.random(n) < 0.08) * 3 + noise(n) * 0.3
sfx('PaperRustle', (crinkle - onepole(crinkle, 0.2)) * np.sin(np.pi * t / t[-1]), 0.28)
n = int(0.3 * SR); t = t_of(n)
swish = onepole(noise(n), 0.25) * np.sin(np.pi * np.minimum(t / 0.2, 1)) * (t < 0.2)
snap = np.zeros(n); k = int(0.18 * SR)
snap[k:] = (noise(n - k) - onepole(noise(n - k), 0.4)) * np.exp(-t[:n - k] * 60) * 2.2
sfx('PaperFold', swish + snap, 0.45)

# marker scribble loop: squeaky felt-tip on paper (volume follows pen speed in game)
n = SR * 1; t = t_of(n)
grain = noise(n) - onepole(noise(n), 0.3)
squeak = np.sin(2 * np.pi * np.cumsum(1900 + 500 * np.sin(2 * np.pi * 7 * t)) / SR) * 0.15
sfx('Scribble', (grain + squeak) * (0.7 + 0.3 * np.sin(2 * np.pi * 9 * t)), 0.35)

# ---------------- result screens (kept last so earlier sounds stay the same) ----------------
# game over: slow, heavy, sinking minor line -> frustrated and sad
lengths['GameOver'] = song('GameOver', 55, 'minor', 66, ['I', 'vi', 'iv' if False else 'IV', 'V'], dict(rhythms=R_SLOW,
    bass=[(0, 0, 8), (8, -2, 8)], drums=[(0, 'k'), (8, 'k')], arp_pattern=[2, 1, 0, 1], arp_step=4, arp_gain=0.05,
    tremolo=0.025, lead_gain=0.2, legato=1.0, form='ABAB'), seed=53, lead_duty=0.5)
# ending: relaxed night, swung, soft 7th chords, gentle brushed beat
lengths['Ending'] = song('Ending', 60, 'major', 78, ['IV', 'iii', 'ii', 'I'], dict(rhythms=R_SLOW + R_EASY[:2],
    bass=[(0, 0, 6), (6, 7, 2), (8, 4, 4), (12, 7, 4)], drums=[(0, 'k'), (10, 'k'), (8, 'h'), (4, 'h'), (12, 'h')],
    seventh=True, arp_pattern=[0, 2, 3, 1], arp_step=2, arp_gain=0.06, lead_gain=0.17, form='AABA'),
    seed=61, lead_duty=0.125, swing=0.4)

print({k: round(v, 1) for k, v in lengths.items()})
