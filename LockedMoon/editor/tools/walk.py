"""Walks through the places that are made of the game's own buildings, and checks that every note and chest can be reached from outside.
usage: python walk.py <folder> <models> [place ...]      The folder is what the tests write when LOCKEDMOON_PLACES names it; the models are in Assets/Game~.
With LOCKEDMOON_PICTURES it also draws what can be reached. With LOCKEDMOON_SOLID, a folder that export-models.py wrote while that was set,
it walks among what stops somebody instead of what can be seen."""
import os, struct, subprocess, sys
from collections import deque
import numpy as np

folder, models = sys.argv[1:3]
names = sys.argv[3:] or sorted(f[:-7] for f in os.listdir(folder) if f.endswith('.things')) + sorted(f[:-7] for f in os.listdir(folder) if f.endswith('.beside')) + ['The mine']
CELL, STEP, HEAD = 0.25, 0.62, 1.85
if len(names) > 1:
    failed = 0; todo = list(names); running = []
    while todo or running:
        while todo and len(running) < 3: running.append(subprocess.Popen([sys.executable, '-I', os.path.abspath(__file__), folder, models, todo.pop(0)], stdout=subprocess.PIPE))
        one = running.pop(0); print(one.communicate()[0].decode('utf8'), end=''); failed += one.returncode != 0
    print('ALL REACHED' if not failed else f'{failed} PLACES FAILED'); sys.exit(failed)

name = names[0]
def triangles(folder, file):
    b = open(os.path.join(folder, file + '.model'), 'rb').read(); at = 0; out = []
    def get(form):
        nonlocal at; r = struct.unpack_from(form, b, at); at += struct.calcsize(form); return r
    for _ in range(get('<i')[0]):
        n, subs = get('<ii'); v = np.frombuffer(b, '<f4', n * 3, at).reshape(-1, 3); at += n * 32
        for _ in range(subs): c = get('<i4f')[0]; l = get('<i')[0]; at += l; t = np.frombuffer(b, '<i4', c, at); at += c * 4; out.append(v[t].reshape(-1, 3, 3))
    return np.concatenate(out).astype(float)

solid = os.environ.get('LOCKEDMOON_SOLID')
def model(file):
    t = triangles(models, file); p = t.reshape(-1, 3); lo, hi = p.min(0), p.max(0)
    if solid: t = triangles(solid, file) if os.path.exists(os.path.join(solid, file + '.model')) else np.zeros((0, 3, 3))
    return t - np.array([(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2])

def place(line):
    """The triangles of something where it stands: west, up, north."""
    t = known[line[1]] if line[1] in known else known.setdefault(line[1], model(line[1]))
    w, n, up, turn, tilt, size = map(float, line[2:8]); c, s, ct, st = np.cos(np.radians(turn)), np.sin(np.radians(turn)), np.cos(np.radians(tilt)), np.sin(np.radians(tilt))
    x, y, z = t[..., 0] * size, t[..., 1] * size, t[..., 2] * size; y, z = y * ct - z * st, y * st + z * ct
    return np.stack([w - x * s + z * c, up + y, n + x * c + z * s], -1)

def samples(p, step=0.2):
    """Points all over some triangles."""
    out = []; e, g = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]; long = np.maximum(np.maximum(np.linalg.norm(e, axis=1), np.linalg.norm(g, axis=1)), np.linalg.norm(e - g, axis=1)); parts = np.clip((long / step).astype(int) + 1, 1, 120)
    for m in np.unique(parts):
        k = parts == m; a, b = np.meshgrid(np.arange(m + 1), np.arange(m + 1)); keep = a + b <= m; a, b = a[keep] / m, b[keep] / m
        out.append((p[k, None, 0] + e[k, None] * a[None, :, None] + g[k, None] * b[None, :, None]).reshape(-1, 3))
    return np.concatenate(out) if out else np.zeros((0, 3))

PIPE = ('P_Reactor_02', 'P_Pipes_Insert_03', 'P_Grid_Plateform_02', 'P_Wall_Normal_04', 'WreckPilar', 'GoldenContainer')
def crossing(lines):
    """Small things that stand in each other or in a wall."""
    all = [(l, p) for l, p in ((l, place(l)) for l in lines if l[0] == 'prop') if len(p)]; seen = set(); tables = ('Table', 'Desktop')
    for i, (l, p) in enumerate(all):
        q = known[l[1]].reshape(-1, 3); size = float(l[7]); lo, hi = q.min(0) * size, q.max(0) * size
        if max(hi - lo) > 7.5 or l[1] in PIPE: continue
        w, n, up, turn, tilt = map(float, l[2:7]); c, s, ct, st = np.cos(np.radians(turn)), np.sin(np.radians(turn)), np.cos(np.radians(tilt)), np.sin(np.radians(tilt)); far = np.linalg.norm(hi - lo)
        for j, (o, r) in enumerate(all):
            if i == j or o[1] in PIPE and o[1] != 'P_Pipes_Insert_03' or (j, i) in seen: continue
            near = r[(np.abs(r[..., 0].min(1) + r[..., 0].max(1) - 2 * w) < np.ptp(r[..., 0], axis=1) + 2 * far) & (np.abs(r[..., 2].min(1) + r[..., 2].max(1) - 2 * n) < np.ptp(r[..., 2], axis=1) + 2 * far)]
            if not len(near): continue
            f = samples(near, 0.12) - (w, up, n); x, z = -f[:, 0] * s + f[:, 2] * c, f[:, 0] * c + f[:, 2] * s; y, z = f[:, 1] * ct + z * st, -f[:, 1] * st + z * ct
            slack = 0.45 if l[1].startswith('Chair') and o[1].startswith(tables) or o[1].startswith('Chair') and l[1].startswith(tables) else 0.12
            hit = (x > lo[0] + slack) & (x < hi[0] - slack) & (z > lo[2] + slack) & (z < hi[2] - slack) & (y > 0.2) & (y < hi[1] - 0.1)
            if hit.sum() > 3: seen.add((i, j)); fail(f'{l[1]} at {w:.1f} {n:.1f} stands in {o[1]} at {float(o[2]):.1f} {float(o[3]):.1f} ({hit.sum()})')

known, bad = {}, 0
def fail(what): global bad; bad += 1; print(f'FAIL {name}: {what}')
if name == 'The mine':
    lines = [l.rstrip('\n').split('\t') for l in open(os.path.join(folder, name + '.ways'), encoding='utf8')]
    s = np.concatenate([samples(place(l)) for l in lines if l[0] == 'prop']); steps = 0
    for l in lines:
        if l[0] != 'way': continue
        w, n, up, dw, dn, half = map(float, l[2:8]); f = s[(np.abs(s[:, 0] - w) < half + 1) & (np.abs(s[:, 2] - n) < half + 1) & (s[:, 1] > up + 0.35) & (s[:, 1] < up + 1.9)] - (w, 0, n); steps += 1
        along, side = f[:, 0] * dw + f[:, 2] * dn, -f[:, 0] * dn + f[:, 2] * dw; side = side[np.abs(along) < 0.35]
        if not any(not np.any(np.abs(side - o) < 0.4) for o in np.arange(-half + 0.5, half - 0.4, 0.1)): fail(f'nobody gets through the {l[1]} at {w:.1f} {n:.1f}')
    crossing(lines); print(f'The mine: {steps} steps'); sys.exit(1 if bad else 0)

if os.path.exists(os.path.join(folder, name + '.beside')):
    lines = [l.rstrip('\n').split('\t') for l in open(os.path.join(folder, name + '.beside'), encoding='utf8')]
    crossing(lines); print(f'{name}: {len(lines)} things'); sys.exit(1 if bad else 0)

lines = [l.rstrip('\n').split('\t') for l in open(os.path.join(folder, name + '.things'), encoding='utf8')]
west, north, reach = map(float, lines[0][1:4]); m = int(lines[0][4]); cell = float(lines[0][5])
ground = np.fromfile(os.path.join(folder, name + '.ground'), '<f4').reshape(m, m)
taken = np.fromfile(os.path.join(folder, name + '.taken'), 'u1').reshape(m, m)
count = int(2 * reach / CELL); low_w, low_n = west - reach, north - reach
f = (np.arange(count) + 0.5) * CELL / cell; i0 = np.clip(f.astype(int), 0, m - 2); fr = np.clip(f - i0, 0, 1)
a = ground[i0] * (1 - fr)[:, None] + ground[i0 + 1] * fr[:, None]
floor = a[:, i0] * (1 - fr) + a[:, i0 + 1] * fr
rows = []
walls = {}
crossing(lines)
for line in lines[1:]:
    if line[0] != 'prop': continue
    try: t = known[line[1]] if line[1] in known else known.setdefault(line[1], model(line[1]))
    except FileNotFoundError: fail(f'there is no {line[1]}'); continue
    w, n, up, turn, tilt, size = map(float, line[2:8])
    c, s, ct, st = np.cos(np.radians(turn)), np.sin(np.radians(turn)), np.cos(np.radians(tilt)), np.sin(np.radians(tilt))
    x, y, z = t[..., 0] * size, t[..., 1] * size, t[..., 2] * size; y, z = y * ct - z * st, y * st + z * ct
    p = np.stack([w - x * s + z * c, up + y, n + x * c + z * s], -1) # west, up, north
    if not len(p): continue
    box = p.reshape(-1, 3); span = np.ptp(box, axis=0)
    if max(span) > 6: # nothing large on a road, in a cave or on a lamp
        g = lambda v, l: np.clip(((v - l) / cell).astype(int), 0, m - 1)
        high = floor[np.clip(((box[:, 0] - low_w) / CELL).astype(int), 0, count - 1), np.clip(((box[:, 2] - low_n) / CELL).astype(int), 0, count - 1)]
        near = (box[:, 1] < high + 5) & (box[:, 1] > high - 0.5)
        hit = np.bitwise_or.reduce(taken[g(box[near, 0], low_w), g(box[near, 2], low_n)]) if near.any() else 0
        for bit, what in ((1, 'on a road'), (2, 'at a cave'), (4, 'on a lamp'), (8, 'on rocks')):
            if hit & bit: fail(f'{line[1]} at {w:.0f} {n:.0f} stands {what}')
    rows.append(p)
    # Large things stand on all their feet.
    if max(span) > 6 and not line[1].startswith(('Ship', 'WreckPilar', 'P_Pipes', 'P_Crane', 'P_Grid', 'P_Wall', 'P_Small_Tower')) and abs(tilt) < 1 and 'Sea' not in name:
        low = box[box[:, 1] < box[:, 1].min() + 0.4]; gap = low[:, 1] - floor[np.clip(((low[:, 0] - low_w) / CELL).astype(int), 0, count - 1), np.clip(((low[:, 2] - low_n) / CELL).astype(int), 0, count - 1)]
        if gap.max() > 0.55: fail(f'{line[1]} at {w:.0f} {n:.0f} has a foot {gap.max():.1f} m above the ground')
extra = os.path.join(folder, ('Scenes' if name.startswith('Scene ') else name) + '.solid')
if os.path.exists(extra): # what was made for the place
    p = np.fromfile(extra, '<f4').reshape(-1, 3, 3).astype(float); p = p[(np.abs(p[:, 0, 0] - west) < reach) & (np.abs(p[:, 0, 2] - north) < reach)]
    if len(p): rows.append(p)
tri = np.concatenate(rows) if rows else np.zeros((0, 3, 3))
column = {}
for a, b, c in tri:
    x0, x1 = min(a[0], b[0], c[0]), max(a[0], b[0], c[0]); z0, z1 = min(a[2], b[2], c[2]), max(a[2], b[2], c[2])
    if x0 < low_w or x1 > low_w + 2 * reach or z0 < low_n or z1 > low_n + 2 * reach: continue
    d = (b[0] - a[0]) * (c[2] - a[2]) - (c[0] - a[0]) * (b[2] - a[2])
    if abs(d) > 1e-9:
        i = np.arange(int(np.ceil((x0 - low_w) / CELL - .5)), int(np.floor((x1 - low_w) / CELL - .5)) + 1); k = np.arange(int(np.ceil((z0 - low_n) / CELL - .5)), int(np.floor((z1 - low_n) / CELL - .5)) + 1)
        if len(i) and len(k):
            X = low_w + (i + .5)[:, None] * CELL; Z = low_n + (k + .5)[None, :] * CELL
            u = ((X - a[0]) * (c[2] - a[2]) - (c[0] - a[0]) * (Z - a[2])) / d; v = ((b[0] - a[0]) * (Z - a[2]) - (X - a[0]) * (b[2] - a[2])) / d
            q = (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6); h = a[1] + u * (b[1] - a[1]) + v * (c[1] - a[1])
            for r, s in zip(*np.nonzero(q)): column.setdefault((i[r], k[s]), []).append(h[r, s])
    e, g = b - a, c - a; normal = np.cross(e, g); l = np.linalg.norm(normal)
    if l < 1e-9 or abs(normal[1] / l) > 0.7: continue
    m_ = max(1, int(max(np.linalg.norm(e), np.linalg.norm(g), np.linalg.norm(c - b)) / 0.2) + 1)
    p, q = np.meshgrid(np.arange(m_ + 1), np.arange(m_ + 1)); keep = p + q <= m_; s = a + e * (p[keep] / m_)[:, None] + g * (q[keep] / m_)[:, None]
    for i, k, y in zip(((s[:, 0] - low_w) / CELL).astype(int), ((s[:, 2] - low_n) / CELL).astype(int), s[:, 1]): walls.setdefault((i, k), []).append(y)
stand = {}
def at(i, k):
    """Heights where somebody can stand there."""
    if (i, k) in stand: return stand[i, k]
    g = float(floor[i, k]); h = sorted([y for y in column.get((i, k), []) if y > g - 0.02] + [g]); w = walls.get((i, k)); out = []
    for y in h:
        if frozen[i, k] and y < 102: continue
        if any(y + 0.1 < o < y + HEAD for o in h) or w and any(y + 0.7 < o < y + 1.7 for o in w): continue
        if not out or y - out[-1] > 0.1: out.append(y)
        else: out[-1] = y
    stand[i, k] = out; return out
frozen = (taken[np.clip(((np.arange(count) + 0.5) * CELL / cell).astype(int), 0, m - 1)][:, np.clip(((np.arange(count) + 0.5) * CELL / cell).astype(int), 0, m - 1)] & 16) > 0 # solid ice
rough = np.hypot(*np.gradient(floor, CELL)) > 1.2 # too steep to walk on
starts = [(i, k) for go in (lambda r: (int(count * 0.5), count - 3 - r), lambda r: (3 + r, int(count * 0.5)), lambda r: (count - 4 - r, int(count * 0.5)), lambda r: (int(count * 0.5), 3 + r)) for i, k in [next(((i, k) for i, k in map(go, range(count - 8)) if not rough[i, k] and at(i, k)), (None, None))] if i is not None]
def reached(start):
    seen = {(*start, at(*start)[0])}; todo = deque(seen)
    while todo:
        i, k, y = todo.popleft()
        for p, q in ((i + 1, k), (i - 1, k), (i, k + 1), (i, k - 1)):
            if not (0 <= p < count and 0 <= q < count): continue
            for o in at(p, q):
                if o - y < STEP and y - o < 1.6 and (p, q, o) not in seen and not (rough[p, q] and o < floor[p, q] + 0.05 and o > y): seen.add((p, q, o)); todo.append((p, q, o))
    return seen
# From the first side from which one gets around at all: a side can end in a hole.
start = starts[0]; seen = reached(start)
for other in starts[1:]:
    if len(seen) > count * count * 0.2: break
    if any(p[0] == other[0] and p[1] == other[1] for p in seen): continue
    more = reached(other)
    if len(more) > len(seen): start, seen = other, more
where = {}
for i, k, y in seen: where.setdefault((i, k), []).append(y)
print(f'{name}: {len(tri)} triangles, {len(seen)} spots reached')
r = int(1.3 / CELL)
if any(l[0] == 'prop' and l[1].startswith('Ship_B') for l in lines[1:]):
    # Through a ship the way is comfortable, not only possible: 1.2 m wide everywhere.
    b = int(np.ceil(0.6 / CELL)); disc = [(p, q) for p in range(-b, b + 1) for q in range(-b, b + 1) if np.hypot(p, q) * CELL <= 0.6]; easy = {}
    def roomy(i, k, y):
        if (i, k, y) not in easy: easy[i, k, y] = all(any(abs(o - y) < 0.6 for o in where.get((i + p, k + q), ())) for p, q in disc)
        return easy[i, k, y]
    first = next(((i + p, k + q, y) for p in range(0, 40) for q in range(0, 40) for i, k in (start,) for y in where.get((i + p, k + q), ()) if roomy(i + p, k + q, y)), None)
    wide = {first} if first else set(); todo = deque(wide)
    while todo:
        i, k, y = todo.popleft()
        for p, q in ((i + 1, k), (i - 1, k), (i, k + 1), (i, k - 1)):
            for o in where.get((p, q), ()):
                if o - y < STEP and y - o < 1.6 and (p, q, o) not in wide and roomy(p, q, o): wide.add((p, q, o)); todo.append((p, q, o))
    free = {}
    for i, k, y in wide: free.setdefault((i, k), []).append(y)
    e = int(1.6 / CELL)
    for line in lines[1:]:
        if line[0] not in ('chest', 'note'): continue
        w, n, up = map(float, line[2:5]); i, k = int((w - low_w) / CELL), int((n - low_n) / CELL)
        if not any(abs(y - up) < 0.8 for p in range(i - e, i + e + 1) for q in range(k - e, k + e + 1) for y in free.get((p, q), ())): fail(f'the way to {line[0]} {line[1]} is narrow')
for line in lines[1:]:
    if line[0] == 'prop': continue
    w, n, up = map(float, line[2:5]); i, k = int((w - low_w) / CELL), int((n - low_n) / CELL)
    if not any(abs(y - up) < 0.8 for p in range(i - r, i + r + 1) for q in range(k - r, k + r + 1) for y in where.get((p, q), ())): fail(f'{line[0]} {line[1]} at {w:.1f} {n:.1f} can\'t be reached')
    under = [y for y in at(i, k) if abs(y - up) < 0.35]
    if line[0] != 'board' and not under: fail(f'{line[0]} {line[1]} at {w:.1f} {n:.1f} has nothing to stand on at {up:.1f}: {[round(y, 1) for y in at(i, k)]}')
to = os.environ.get('LOCKEDMOON_PICTURES')
if to:
    from PIL import Image, ImageDraw
    S = 4; im = np.zeros((count, count, 3), np.uint8); base = np.median(floor)
    im[...] = (np.clip(110 + (floor - base) * 12, 30, 200))[..., None]
    for (i, k), h in column.items(): im[i, k] = (150, 40, 40)
    for (i, k), h in where.items():
        top = max(h); roof = any(o > min(h) + HEAD for o in column.get((i, k), ()))
        im[i, k] = (30, 120 + min(120, int(12 * (top - floor[i, k]))), 40) if roof else (60, 60, 110 + min(140, int(25 * abs(top - floor[i, k]))))
    for (i, k), h in walls.items():
        if any(floor[i, k] + 0.8 < y < floor[i, k] + 3 for y in h): im[i, k] = im[i, k] // 3
    im = Image.fromarray(im.transpose(1, 0, 2)[::-1, ::-1]).resize((count * S, count * S), 0); d = ImageDraw.Draw(im)
    X = lambda v: (low_w + 2 * reach - v) / CELL * S; Y = lambda v: (low_n + 2 * reach - v) / CELL * S
    for v in range(int(low_w // 10 * 10), int(west + reach), 10): d.line((X(v), 0, X(v), count * S), fill=(80, 80, 80)); d.text((X(v) + 2, 2), str(v))
    for v in range(int(low_n // 10 * 10), int(north + reach), 10): d.line((0, Y(v), count * S, Y(v)), fill=(80, 80, 80)); d.text((2, Y(v) + 2), str(v))
    for line in lines[1:]:
        if line[0] == 'prop': continue
        w, n = float(line[2]), float(line[3]); d.ellipse((X(w) - 5, Y(n) - 5, X(w) + 5, Y(n) + 5), outline='yellow' if line[0] == 'note' else 'cyan', width=2); d.text((X(w) + 7, Y(n) - 5), line[1], fill='yellow')
    im.save(os.path.join(to, 'walk_' + name + '.png'))
sys.exit(1 if bad else 0)
