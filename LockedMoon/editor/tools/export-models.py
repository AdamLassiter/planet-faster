"""Copies the look of the game's own models from the installed game, so that the map editor can show them. They stay on this computer: don't publish them.
usage: python export-models.py <game dir> <output folder>        needs UnityPy (see editor.ps1)"""
import os, re, struct, sys
import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

game, out = sys.argv[1:3]
only = [n for n in os.environ.get('LOCKEDMOON_ONLY', '').split(',') if n] # names, or flora: just those
wanted = sys.argv[3:] # for trying things out: number of a scene, colon, name of something in it
data = os.path.join(game, 'Planet Crafter_Data')
os.makedirs(out, exist_ok=True)
# What the ruins use, and more to choose from. By the game's names for things.
BUILDINGS = '''pod Biolab Desktop1 Desktop2 BedSimple BedDouble Table1 TableSmall Chair1 Chair2 Sofa Locker1 Shelves1 Counter1 Fridge1 Server1 Trashcan1 Toilet1 Shower1 Faucet1 CookingStation1
Container1 Container2 CraftStation1 CraftStation2 Drill1 Drill2 Drill3 Drill4 Heater1 Heater2 Heater3 Heater4 EnergyGenerator1 EnergyGenerator2 EnergyGenerator3 EnergyGenerator4 OreExtractor1 OreExtractor2
GasExtractor1 WaterCollector1 ComAntenna Beacon Fence FenceRounded Foundation Stairs LightBoxMedium VegetableGrower1 Farm1 RocketMap1 DroneStation1 OreBreaker1 VehicleCrafter1 LaunchPlatform TradePlatform1
RecyclingMachine WindTurbine1 Pooltable1 JukeBox1 ArcadeMachine1 FlowerPot1 TreePlanter Fireplace ScreenMap1 TrashMetalsScraps1 TrashMetalsCanisters1 TrashElectronics1 TrashAluminiumScraps1 canister
ProceduralWreckContainer1 GoldenContainer WreckSafe WreckServer Fish1Hatched Fish4Hatched Fish9Hatched Fish13Hatched'''.split()
HIDDEN = ('Trigger', 'Deconstruct', 'Snap', 'Volumes', 'Canvas')
# In the buildings from the game's scenes doors stand open and there is nothing to take, like in Borrowed.cs.
GATE = 'WorldDoorClosed'
LEAVES = ('Door_Left', 'Door_Right', 'Door_Bar', 'WorldContainer', 'WreckServer', 'WreckSafe', 'WorldLadder', 'Cockpit_Platform')

env = UnityPy.load(os.path.join(data, 'resources.assets'), os.path.join(data, 'sharedassets0.assets'))
main = next(v for k, v in env.files.items() if k.endswith('resources.assets'))
read = lambda o: o.read(check_read=False)

def rotation(q):
    x, y, z, w = q.x, q.y, q.z, q.w
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])

materials, pictures = {}, {}
def picture(pointer):
    """Saves a texture once and returns its name."""
    if not pointer or not pointer.m_PathID: return ''
    try: o = pointer.deref()
    except Exception: return ''
    key = (o.assets_file.name, o.path_id)
    if key not in pictures:
        try:
            t = read(o); image = t.image.convert('RGBA'); image.thumbnail((512, 512))
            name = ''.join(c if c.isalnum() else '_' for c in t.m_Name) + '_%x' % (o.path_id & 0xffff) + '.png'
            image.save(os.path.join(out, name)); pictures[key] = name
        except Exception as e: print('no picture', repr(e)[:80]); pictures[key] = ''
    return pictures[key]

def material(pointer):
    """Colour and picture of a material."""
    try: o = pointer.deref()
    except Exception: return (0.6, 0.6, 0.6, 1.0, '')
    key = (o.assets_file.name, o.path_id)
    if key not in materials:
        colour, name = (1.0, 1.0, 1.0, 1.0), ''
        try:
            p = read(o).m_SavedProperties
            textures = dict(p.m_TexEnvs); colours = dict(p.m_Colors)
            for slot in ('_BaseMap', '_MainTex', '_BaseColorMap', '_Albedo', '_AlbedoMap', '_BaseTexture', '_Texture', '_Diffuse', '_MainTexture'):
                if slot in textures and textures[slot].m_Texture.m_PathID: name = picture(textures[slot].m_Texture)
                if name: break
            for slot in ('_BaseColor', '_Color', '_MainColor'):
                if slot in colours: c = colours[slot]; colour = (min(1, c.r), min(1, c.g), min(1, c.b), 1.0); break
        except Exception as e: print('no material', repr(e)[:80])
        materials[key] = (*colour, name)
    return materials[key]

def geometry(pointer):
    mesh = read(pointer.deref())
    h = MeshHandler(mesh); h.process()
    v = np.array(h.m_Vertices, dtype=np.float32).reshape(-1, 3)
    n = np.array(h.m_Normals, dtype=np.float32).reshape(len(v), -1)[:, :3] if h.m_Normals is not None and len(h.m_Normals) else np.zeros_like(v)
    uv = np.array(h.m_UV0, dtype=np.float32).reshape(len(v), -1)[:, :2] if h.m_UV0 is not None and len(h.m_UV0) else np.zeros((len(v), 2), np.float32)
    parts = [np.array(t, dtype=np.int32).reshape(-1) for t in h.get_triangles()]
    return mesh.m_Name, v, n, uv, parts

def write(path, parts):
    """parts: list of (vertices, normals, uvs, [(triangles, material)])"""
    text = lambda s: struct.pack('<i', len(s.encode())) + s.encode()
    with open(path, 'wb') as f:
        f.write(struct.pack('<i', len(parts)))
        for v, n, uv, subs in parts:
            f.write(struct.pack('<ii', len(v), len(subs))); f.write(v.astype('<f4').tobytes()); f.write(n.astype('<f4').tobytes()); f.write(uv.astype('<f4').tobytes())
            for t, (r, g, b, a, name) in subs: f.write(struct.pack('<i4f', len(t), r, g, b, a)); f.write(text(name)); f.write(t.astype('<i4').tobytes())

SOLID = os.environ.get('LOCKEDMOON_SOLID') # what stops somebody, instead of what can be seen: for walk.py
def solids(go, follow, m, at, parts):
    for c in go.m_Component:
        o = follow(c.component)
        if o is None or o.type.name not in ('BoxCollider', 'MeshCollider', 'CapsuleCollider', 'SphereCollider'): continue
        r = read(o)
        if r.m_IsTrigger or not getattr(r, 'm_Enabled', True): continue
        grey = (0.6, 0.6, 0.6, 1.0, '')
        if o.type.name == 'MeshCollider':
            if not r.m_Mesh.m_PathID: continue
            _, v, n, uv, subs = geometry(r.m_Mesh); parts.append((v @ m.T + at, n, uv, [(x, grey) for x in subs if len(x)])); continue
        centre = np.array([r.m_Center.x, r.m_Center.y, r.m_Center.z])
        if o.type.name == 'BoxCollider': half = np.array([r.m_Size.x, r.m_Size.y, r.m_Size.z]) / 2
        else: half = np.full(3, r.m_Radius); half[getattr(r, 'm_Direction', 0)] = max(r.m_Radius, getattr(r, 'm_Height', 0) / 2)
        v = np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]) * half + centre
        t = np.array([0,1,3, 0,3,2, 4,6,7, 4,7,5, 0,4,5, 0,5,1, 2,3,7, 2,7,6, 0,2,6, 0,6,4, 1,5,7, 1,7,3])
        parts.append((v @ m.T + at, np.zeros((8, 3), np.float32), np.zeros((8, 2), np.float32), [(t, grey)]))

LITTER = re.findall(r'"([^"]+)"', re.search(r'Litter = \{(.+?)\};', open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'src', 'Stock.cs'), encoding='utf-8-sig').read()).group(1))

def ghost(go, follow):
    """Arrows and the like, which a building only has while somebody chooses its place."""
    for c in go.m_Component:
        o = follow(c.component)
        if o is not None and o.type.name == 'MonoBehaviour':
            try:
                if read(read(o).m_Script.deref()).m_ClassName == 'DestroyIfNotInGhost': return True
            except Exception: pass
    return False

def model(root, size=None, name=''):
    file = root.assets_file
    def follow(p): return file.objects[p.m_PathID] if p.m_FileID == 0 and p.m_PathID in file.objects else None
    coarse, parts = set(), []
    def scan(t):
        g = read(t); go = read(follow(g.m_GameObject))
        for c in go.m_Component:
            o = follow(c.component)
            if o is not None and o.type.name == 'LODGroup':
                lods = read(o).m_LODs
                first = {r.renderer.m_PathID for r in lods[0].renderers} if lods else set()
                for l in lods[1:]: coarse.update(r.renderer.m_PathID for r in l.renderers if r.renderer.m_PathID not in first)
        for c in g.m_Children: scan(follow(c))
    def walk(t, m, at, top):
        g = read(t); go = read(follow(g.m_GameObject))
        if not top:
            if not go.m_IsActive and go.m_Name != 'Ship_B_reference' or go.m_Name.startswith(HIDDEN if size is None or name == GATE else HIDDEN + LEAVES) or name.startswith('Ship_B_Interior') and any(go.m_Name == l or not l.endswith(')') and go.m_Name.startswith(l + ' (') for l in LITTER) or name == 'P_Corridor_Small_01' and go.m_Name.endswith(' (1)') or size is None and ghost(go, follow): return
            p, s = g.m_LocalPosition, g.m_LocalScale
            at = at + m @ np.array([p.x, p.y, p.z]); m = m @ rotation(g.m_LocalRotation) @ np.diag([s.x, s.y, s.z])
        if SOLID: solids(go, follow, m, at, parts)
        filters = renderers = None
        for c in go.m_Component:
            o = follow(c.component)
            if o is None: continue
            if o.type.name == 'MeshFilter': filters = o
            if o.type.name == 'MeshRenderer': renderers = o
        if not SOLID and filters is not None and renderers is not None and renderers.path_id not in coarse and read(filters).m_Mesh.m_PathID:
            r = read(renderers)
            if getattr(r, 'm_Enabled', True):
                try:
                    _, v, n, uv, subs = geometry(read(filters).m_Mesh)
                    n = n @ np.linalg.inv(m); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9
                    if np.linalg.det(m) < 0: subs = [x.reshape(-1, 3)[:, ::-1].reshape(-1) for x in subs]
                    looks = [material(x) for x in r.m_Materials] or [(0.6, 0.6, 0.6, 1.0, '')]
                    parts.append((v @ m.T + at, n, uv, [(x, looks[min(i, len(looks) - 1)]) for i, x in enumerate(subs) if len(x)]))
                except Exception as e: print('no mesh in', go.m_Name, repr(e)[:80])
        for c in g.m_Children: walk(follow(c), m, at, False)
    scan(root); walk(root, np.eye(3) if size is None else np.diag(size), np.zeros(3), True)
    return parts

plain = lambda name: re.sub(r'( \(\d+\))*$', '', name).strip()

def much(level, t):
    """The most complete one, and the largest of those: Borrowed.cs chooses the same."""
    count, todo, size, up = 0, [t], 1.0, t
    while todo: x = todo.pop(); count += 1; todo += [level.objects[c.m_PathID] for c in read(x).m_Children if c.m_PathID in level.objects]
    while up is not None: s = read(up).m_LocalScale; size *= s.x * s.y * s.z; up = level.objects.get(read(up).m_Father.m_PathID)
    return count * 1000 + min(900, round(abs(size), 2))

def scenery(number, names):
    """Things from one of the game's scenes, in the size that they have there."""
    scene = UnityPy.load(os.path.join(data, f'level{number}'))
    level = next(v for k, v in scene.files.items() if k.endswith(f'level{number}'))
    best = {}
    for o in level.objects.values():
        if o.type.name != 'GameObject' or plain(o.peek_name()) not in names: continue
        g = read(o); t = level.objects.get(g.m_Component[0].component.m_PathID)
        if t is None or t.type.name != 'Transform': continue
        name = plain(g.m_Name); how = much(level, t)
        if name not in best or how > best[name][0]: best[name] = (how, t)
    for name, (_, t) in best.items():
        size, up = np.ones(3), t
        while up is not None: s = read(up).m_LocalScale; size *= (s.x, s.y, s.z); up = level.objects.get(read(up).m_Father.m_PathID)
        parts = model(t, size, name)
        if parts: write(os.path.join(out, name.strip() + '.model'), parts)
        print(name, len(parts), 'x'.join('%.1f' % v for v in np.ptp(np.concatenate([p[0] for p in parts]), axis=0)) if parts else '')

if wanted:
    for item in wanted: number, names = item.split(':'); scenery(number, names.split(','))
    sys.exit()

# What Stock.cs borrows from other scenes: its list is read, so there is only one.
scenes = next(o for o in UnityPy.load(os.path.join(data, 'globalgamemanagers')).objects if o.type.name == 'BuildSettings').read_typetree()['scenes']
numbers = {os.path.basename(s)[:-6]: i for i, s in enumerate(scenes)}
stock = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'src', 'Stock.cs'), encoding='utf-8-sig').read()
for name, names in [] if only == ['flora'] else re.findall(r'\("([^"]+)", new\[\] \{ (.+?) \}\)', stock):
    chosen = [n for n in re.findall(r'"([^"]+)"', names) if not only or n in only]
    if not chosen: continue
    if name in numbers: scenery(numbers[name], chosen)
    else: print('no scene', name)

# The game's list of buildings names the prefab of each.
prefabs = {}
for o in main.objects.values():
    if o.type.name != 'GameObject': continue
    g = read(o); t = main.objects.get(g.m_Component[0].component.m_PathID)
    if t is not None and read(t).m_Father.m_PathID == 0: prefabs[o.path_id] = (g.m_Name, t)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prefab_names import NAMES
by_name = {}
for name, t in prefabs.values(): by_name.setdefault(name, t)
done = 0
for item in BUILDINGS:
    if only and item not in only: continue
    t = by_name.get(NAMES.get(item, item))
    if t is None: print('no prefab for', item); continue
    parts = model(t)
    if parts: write(os.path.join(out, item + '.model'), parts); done += 1
    else: print('nothing to see in', item)

# Single plants out of those, a metre high, like NatureScene.cs makes them.
def flora():
    for name, item, part in re.findall(r'\("(Nature_[^"]+)", "([^"]+)", "([^"]+)"\)', open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'src', 'Nature.cs'), encoding='utf-8-sig').read()):
        root = by_name.get(NAMES.get(item, item)); todo = [(root, np.eye(3))] if root is not None else []; found = None
        while todo and found is None:
            t, m = todo.pop(0); g = read(t); q = g.m_LocalScale; m = m @ rotation(g.m_LocalRotation) @ np.diag([q.x, q.y, q.z])
            if re.sub(r'( \(\d+\)|\(Clone\))*$', '', read(main.objects[g.m_GameObject.m_PathID]).m_Name) == part: found = (t, m); break
            todo += [(main.objects[c.m_PathID], m) for c in g.m_Children if c.m_PathID in main.objects]
        if found is None: print('no', part, 'in', item); continue
        parts = model(found[0], np.ones(3), name)
        if not parts: print('nothing to see in', part); continue
        parts = [(v @ found[1].T, n @ np.linalg.inv(found[1]), uv, subs) for v, n, uv, subs in parts]
        every = np.concatenate([p[0] for p in parts]); low, high = every.min(0), every.max(0); size = high[1] - low[1]
        foot = np.array([(low[0] + high[0]) / 2, low[1], (low[2] + high[2]) / 2])
        parts = [((v - foot) / size, n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-9), uv, subs) for v, n, uv, subs in parts]
        write(os.path.join(out, name + '.model'), parts)
        print(name, 'x'.join('%.2f' % x for x in (high - low)), sum(len(t) // 3 for p in parts for t, _ in p[3]), 'triangles')
if not only or only == ['flora']: flora()
if only: sys.exit()

# Selenea's rocks, chosen like WaymarkScene.FindRocks does.
scene = UnityPy.load(os.path.join(data, 'level7'))
level = next(v for k, v in scene.files.items() if k.endswith('level7'))
shapes, boulders, warm, cold, layers = {}, {}, None, None, None
def follow7(p): return level.objects[p.m_PathID] if p.m_FileID == 0 and p.m_PathID in level.objects else None
for o in level.objects.values():
    if o.type.name == 'Terrain' and layers is None:
        try: layers = [l for l in read(read(o).m_TerrainData.deref()).m_SplatDatabase.m_TerrainLayers if l.m_PathID][:3]
        except Exception: pass
    if o.type.name != 'GameObject': continue
    g = read(o); f = r = None
    for c in g.m_Component:
        x = follow7(c.component)
        if x is not None and x.type.name == 'MeshFilter': f = read(x)
        if x is not None and x.type.name == 'MeshRenderer': r = read(x)
    if f is None or r is None or not f.m_Mesh.m_PathID or not r.m_Materials or not r.m_Materials[0].m_PathID: continue
    try: mo = f.m_Mesh.deref(); mesh = read(mo); mat = read(r.m_Materials[0].deref())
    except Exception: continue
    size = mesh.m_LocalAABB.m_Extent; count = mesh.m_VertexData.m_VertexCount; readable = mesh.m_IsReadable
    if mesh.m_Name.startswith('MESH_LOD') and readable and count < 1000 and size.y * 2 > 3.5 and mat.m_Name.startswith(('Material_AS', 'Material_AO')) and mo.path_id not in boulders: boulders[mo.path_id] = (mesh.m_Name, count, f.m_Mesh, r.m_Materials[0])
    if not (g.m_Name.startswith('ClawRock') or mesh.m_Name.startswith('ClawRock')): continue
    if mat.m_Name.startswith('ScrapedRocks'): warm = warm or r.m_Materials[0]
    elif mat.m_Name.startswith('Ice'): cold = cold or r.m_Materials[0]
    if 60 < count < 4000 and len(mesh.m_SubMeshes) == 1 and max(size.x, size.z) < size.y * 1.3 and mo.path_id not in shapes: shapes[mo.path_id] = (mesh.m_Name, f.m_Mesh)
grey = (0.6, 0.55, 0.5, 1.0, '')
rocks = []
def rock(kind, name, pointer, look):
    _, v, n, uv, subs = geometry(pointer)
    file = 'rock-%d.model' % len(rocks)
    write(os.path.join(out, file), [(v, n, uv, [(x, look) for x in subs if len(x)])]); rocks.append(f'{kind}\t{name}\t{file}')
for name, pointer in sorted(shapes.values(), key=lambda s: s[0]): rock('claw', name, pointer, material(warm) if warm else grey)
for name, _, pointer, m in sorted(boulders.values(), key=lambda s: s[1]): rock('boulder', name, pointer, material(m))
with open(os.path.join(out, 'rocks.txt'), 'w', encoding='utf8') as f: f.write('\n'.join(rocks) + '\ncold\t' + (material(cold)[4] if cold else '') + '\t\n')
with open(os.path.join(out, 'ground.txt'), 'w', encoding='utf8') as f:
    for l in layers or []:
        l = read(l.deref()); f.write(f'{picture(l.m_DiffuseTexture)}\t{l.m_TileSize.x}\t{l.m_TileSize.y}\n')
print(f'{done} buildings, {len(rocks)} rocks, {len(pictures)} pictures')
