"""Writes PlanetFaster/src/Tweaks/Places.bin: which place is where on each planet, for the PlaceNames tweak.
usage: python place-names.py <game dir> [cache folder]        needs UnityPy and numpy; takes about a minute

The game cuts its planets into sectors, each in a scene of its own. Their triggers overlap by hundreds of metres, so a place is
where a sector's own rocks and buildings stand. Names are those of planet-crafter.fandom.com, matched by the coordinates and
connections given there. Magnetaris has none there, so its names are the game's own names for the sectors, made readable."""
import os, struct, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np

CELL = (40, 30, 40)

# Sector -> place. Sectors that are missing here have no name of their own: what stands around them decides.
NAMES = {
'Prime': '''
Start=Starting Valley; Grey=Aluminum Hills; Pilars=Central Plateau; BetweenGreyAndCanyons=Central Plateau; Ship_B_Interior_Sector=Central Plateau
Canyons=Labyrinth Canyons; Caves=Iridium Mine; EntryCave=Iridium Mine; CavesTop=Balcony; Spikes=Cracked Spires; Cave-Spikes=Osmium-Iridium Cave
Bassins=Sulfur Fields; Cave-Top=Osmium Cave; Cave-Dunes=Osmium Cave; Cave-SandFalls=Osmium Cave; Cave-ArchsA=Pulsar Quartz Cave; Cave-Grotte=Zeolite Cave; Cave-Big=Super Alloy Cave
Cave-IridiumCanyons=Iridium Cave; Cave-Volcano-to-River=Iridium Cave; Cave-Uranium=Uranium Cave; Cave-Uranium2=Uranium Cave; Cave-Iklhass=Ikhlas' Cave
Archs=Arches; ArchsAccessMont=Sand Falls; Dunes=Dune Desert; Ship_E_Interior_Sector=Dune Desert; GrandCanyon=The Grand Rift
GrassLand_01=Grasslands; GrassLand_02=Grasslands; GrassLand_03_center=Grasslands; ProceduralWreck-Grassland=Grasslands; Mont=The Highlands; Mont-Sub=The Highlands; ProceduralWreck-Mont=The Highlands
StarGate=Gate Desert; StarGate-Interior=Gate Desert; OrangeDesert=Gate Desert; ProceduralWreck-OrangeDesert=Gate Desert; Redfalls=Red Falls; Ship_B_Interior_Sector_2=Red Falls
BlackDesert=Wasteland; BlackDesert-Under=Wasteland; MeteorField=Meteor Field; Crater=Meteor Crater; Crater-Under=Meteor Crater; Beach=Beach; Cascades=Cascades; ProceduralWreck-Cascades=Cascades
Waterfalls=Waterfall; Waterfalls-Behind=Waterfall; Ship_H_Interior_Sector=Waterfall; Volcano=Volcano; Volcano-Interior=Volcano; Volcano-Under=Volcano; ToxicCave=Toxic Caves; LushDesert=Lush Desert
Under-ShroomRiver=Mushroom River; Underground-Entry1=Mushroom River; Underground-Entry2=Mushroom River; Underground-Wardens=Ancient City; Rainbow_Cave=Rainbow Caves
Cenote-Exterior=Cenote; Cenote-Interior=Cenote; Cenote-Top=Cenote; Cenote-Wardens-Ruin=Cenote; Cenote-Space-Ship-Crash=Cenote; Ship_Crash_Cenote_Interior_Sector=Cenote
Cave-CascadeToCenote=Cenote; ParadiseLost=Lost Paradise; ParadiseLost-Entry=Lost Paradise; ParadiseLost-Inside=Lost Paradise; Ship_A_Interior_Sector=Steep Hill''',
'Humble': '''
TubePlains=Coral Valley; CentralFields=Coral Valley; AerialsPlains=Coral Valley; Amphitheatre=Dune Crater; DomeHills=Black Rift; DeadLands=Black Rift; Crossroads=Empty Valley
Ship_Humble_B_Interior=Black Rift; ReverseTubes=Coral Caverns; IceMountain=Frozen Caverns; IceMountainUraniumCave=Frozen Caverns; IceValley=Frozen Caverns; IceCaves=Frozen Caverns; Glacier=Frozen Caverns
Ship_Humble_C_Interior_Sector=Frozen Caverns; SulfurPlate=Sulfur Waterfalls; SulfurLakes=Sulfur Waterfalls; ShipArrival=Frozen Plateau; Ship_Humble_A_Interior=Frozen Plateau
ForestCave=Underground Caverns; ForestCave_Dome=Underground Caverns; ForestCave_Volcano=Underground Caverns; CrystalFields=Crystal Field; ProceduralWreck-CrystalFields3=Crystal Field
Island=Sea of Fog; OceanBay=Sea of Fog; TheWells=Lava Caverns; TheWells-Iridium_Cave=Lava Caverns; PulsarArea=Lava Caverns; BioluminescentCave=Dark Cavern; UndergroundLake=Golden Tree Cavern
Volcano=Volcano; VolcanoTop=Volcano; VolcanoCaves=Volcano Caverns; FloatingRocks=Zeolite Crater; GiantForest=Forest Crater; ProceduralWreck-GiantForest=Forest Crater
CliffBeach=Rocky Beach; ProceduralWreck-FinalShip=Rocky Beach; StarrySeas=Purple Biome''',
'Selenea': '''
City01_Construct=Rocky Valley; City01_Enviro=Rocky Valley; ProceduralWreck-Selenea-Cave=Rocky Valley; InterCityValley=Sulfur River; Rivers=Hydra Channel; Lake=Hydra Channel
City02_Mine=Blazar Mine; City02_Mine_Top=Blazar Mine; City02_Enviro=Rocky Dunes; BaseKoa=Osmium Plains; City03_SpatialPort=Aether Peak; City03_SpatialPortExterior=Aether Peak
City03_SpatialPortCityEntrance=Aether Peak; Telepherique=Aether Peak; Hills=Silent Plains; ProceduralWreck-Selenea-River=Silent Plains; Canyon=Obsidian Crack
City04_FarmsDomeTree=Whisper Valley; City04_FarmsDomeVegetables=Whisper Valley; City04_FarmsDomeWheat=Whisper Valley; City04_FarmsExterior=Whisper Valley; City04_FarmsCorridor=Whisper Valley; City04_FarmsMain=Whisper Valley''',
'Aqualis': '''
Atoll=Atoll; AtollEast=Sand Ring; AtollSouth=Lakes Island; AtollWest=Circles of the Gods; ErodedPlateaux=Eroded Arches; FrontierIslands=Frontier Islands; GiantShells=Giant Shells
LowPlatforms=Low Platforms; RisingReefs=Rising Reefs; SulfuricIslands=Sulfuric Islands; TowerIslands=Tower Islands''',
'Toxicity': '''
StartingArea=Toxic Plains; OfficeTower=Toxic Plains; TrainLineA=Toxic Plains; WasteDisposal1-Craters=Pipe Plant; TrainCave=Train Cave; TrainCaveExit=Extraction Vehicles
ExtractionVehiclesNorth=Extraction Vehicles; ExtractionVehiclesSouth=Extraction Vehicles; LittleLake=Extraction Vehicles; AroundMiningPit=Little Lake; WhiteQuarry=White Quarry
AmberDeadForest=Amber Dead Forest; ResearchCenter=Amber Dead Forest; MycelliumCaves=Mycelium Caves; ADFtoMycelliumCave=Mycelium Caves
MiningPit=Research Center; MiningPitMiddle=Research Center; MiningPitDepth=Research Center; MiningP_HumanCave=Research Center; MiningP_OrganicCave=Research Center; RailWayMiningPitToStart=Research Center
OrganicPlatformsNorth=Organic Platforms; OrganicPlatformsSouth=Organic Platforms; RailMiningPitToOrganicPlateaux=Organic Platforms; FongusRift=Fungus Rift; PrisonLac=Fungus Rift; Rail-FongusRift-MiningPit=Fungus Rift
Prison=Prison; Prison_Gare=Prison; Prison_Interior=Prison; PrisonCliffs=Prison; PrisonSwampTransitions=Prison; Rail-FongusRift-Prison=Prison; SporeTower=Spore Tower; Mangrove=Mangrove
WasteDisposal3=Purification Complex; WasteD3GareStation=Purification Complex
Dam=Dam; DamEntrance=Dam; DamFactory=Dam; DamFarms=Dam; DamRooftop=Dam; DamTurbineSewer=Dam; DamShortcut=Dam''',
'Skeo': '''
AmberCave=Amber Tunnel; BaobabFields=Red Baobab Forest; LittleBaobab=Red Baobab Forest; BaobaRocks=Osmium Cascades; CliffBay=Waterfall Cave; CliffBayEroded=Coral Cave; CliffBayBeach=Pillar Beach
FloatingSands=Golden Desert; FossilCanyonNorth=Tropical Canyons; FossilCanyonEast=Tropical Canyons; FossilCanyonWest=Tropical Canyons; FossilCave=Spine Valley; FossilizedDesert=Orange Oasis
UpCanyonToDesert=Skeletal Dunes; IceCave=Extinct Lair; MagnetarCrater=Magnetar Crater; MountainHead=Dragons Field; Umbrella=Cocoa Lakes; Waterfalls=Waterfall Lake; Worm=Worm Pit; BodyWorm=Worm Pit
LittleCraneCave=Little Skull Cave; ScientistPost=Scientists' Post; HighWaterfall=High Waterfall; MountainSpine=Mountain Spine''',
'Magnetaris': '''
IslandPortal=Portal Island; IslandArchive=Archive Island; IslandArchiveGardens=Archive Island; IslandArchiveMainHall=Archive Island; IslandArchiveLibrary=Archive Island; IslandArchiveEntrance=Archive Island
Fracture=The Fracture; CrystalHills=Crystal Hills; DesertRepulsion=Repulsion Desert; DesertAttraction=Attraction Desert; RiftMountain=Rift Mountain; Rift=The Rift; SaltedSea=Salted Sea
Dumpsite=The Dumpsite; DumpsiteProceduralWreck=The Dumpsite; DumpsiteProceduralWreck2=The Dumpsite; LostCity=Lost City; DeepCanyon=Deep Canyon; UpperCanyon=Upper Canyon; ColoredCraters=Colored Craters
MainCity=Main City; MiddleMontain=Middle Mountain; DeadFields=Dead Fields; TradingSpacePort=Trading Spaceport; LigthningMaze=Lightning Maze'''}

# The wiki divides some sectors further: planet, sector, a rule for x (north) and z (west), place.
SPLITS = [
    ('Prime', 'Bassins', lambda x, z: z > 1480, 'Sand Falls'),
    ('Prime', 'Archs', lambda x, z: (x > 550) & (z < 1960), 'Sand Falls'),
    ('Prime', 'Start', lambda x, z: (x < 420) & (z > 850), 'Steep Hill'),
    ('Toxicity', 'WasteDisposal1-Craters', lambda x, z: x > 1650, 'Sulfur Canyon'),
    ('Selenea', 'Rivers', lambda x, z: x < 700, 'Cascade Plateau'),
]
# Open ground without a sector: planet, x, y, z, place.
MORE = [('Selenea', x, y, z, 'Moon Dunes') for x in range(1240, 1760, 80) for z in range(1300, 1760, 80) for y in (0, 100, 200)]

def scenes(data):
    import UnityPy
    for o in UnityPy.load(data + 'globalgamemanagers').objects:
        if o.type.name == 'BuildSettings': return [(i, p) for i, p in enumerate(o.read(check_read=False).scenes) if '/Sectors/' in p]

def stand(job):
    """Where the solid things of one scene stand."""
    import UnityPy
    file, scene = job
    objects = next(iter(UnityPy.load(file).files.values())).objects
    transforms = {i: o.read(check_read=False) for i, o in objects.items() if o.type.name == 'Transform'}
    of = {t.m_GameObject.path_id: i for i, t in transforms.items()}
    known = {}
    def world(i):
        if i not in known:
            t = transforms[i]; q, s, p = t.m_LocalRotation, t.m_LocalScale, t.m_LocalPosition; x, y, z, w = q.x, q.y, q.z, q.w
            m = np.eye(4)
            m[:3, :3] = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]) * np.array([s.x, s.y, s.z])
            m[:3, 3] = p.x, p.y, p.z
            known[i] = world(t.m_Father.path_id) @ m if t.m_Father.path_id in transforms else m
        return known[i]
    at = {kind: [world(of[g])[:3, 3] for o in objects.values() if o.type.name in kind for g in [o.read(check_read=False).m_GameObject.path_id] if g in of] for kind in (('MeshCollider', 'BoxCollider'), ('MeshRenderer',))}
    found = next((p for p in at.values() if len(p) > 3), [])
    return scene, np.unique(np.round(np.array(found).reshape(-1, 3)), axis=0).astype(np.int16)

def main():
    data = os.path.join(sys.argv[1], 'Planet Crafter_Data', ''); cache = os.path.join(sys.argv[2], 'places.npz') if len(sys.argv) > 2 else None
    if cache and os.path.exists(cache): sectors = dict(np.load(cache))
    else:
        with ProcessPoolExecutor(3) as pool: sectors = dict(pool.map(stand, [(data + f'level{i}', p.split('/')[3] + '|' + p.split('/')[-1][:-6]) for i, p in scenes(data)]))
        if cache: np.savez(cache, **sectors)
    out = bytearray(struct.pack('<i', len(NAMES)))
    text = lambda s: struct.pack('<B', len(s)) + s.encode('ascii')
    for planet, table in NAMES.items():
        table = dict(e.strip().split('=') for e in table.replace('\n', ';').split(';') if e.strip())
        used, cells = set(), {}
        for key, points in sectors.items():
            if not key.startswith(planet + '|') or not len(points): continue
            sector = key.split('|')[1]
            for prefix in ('Sector-', planet + '-', planet + '_'): sector = sector[len(prefix):] if sector.startswith(prefix) else sector
            if sector not in table: print(planet, 'no name for', sector); continue
            used.add(sector); places = np.full(len(points), table[sector], dtype=object)
            for p, s, rule, place in SPLITS:
                if p == planet and s == sector: places[rule(points[:, 0], points[:, 2])] = place
            for point, place in zip(points, places): cells.setdefault(tuple(int(c // s) for c, s in zip(point, CELL)), {}).setdefault(place, []).append(point)
        for p, x, y, z, place in MORE:
            if p == planet: cells.setdefault(tuple(int(c // s) for c, s in zip((x, y, z), CELL)), {}).setdefault(place, []).append(np.array([x, y, z]))
        for sector in set(table) - used: print(planet, 'nothing stands in', sector)
        names = sorted({n for c in cells.values() for n in c}); points = []
        for c in cells.values():
            place, inside = max(c.items(), key=lambda e: len(e[1])); points.append((*np.mean(inside, axis=0).round().astype(int), names.index(place)))
        out += text(planet) + struct.pack('<B', len(names)) + b''.join(map(text, names)) + struct.pack('<i', len(points)) + b''.join(struct.pack('<hhhB', *map(int, p)) for p in points)
        print(planet, len(names), 'places,', len(points), 'points')
    file = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'PlanetFaster', 'src', 'Tweaks', 'Places.bin')
    open(file, 'wb').write(out); print(len(out), 'bytes')

if __name__ == '__main__': main()
