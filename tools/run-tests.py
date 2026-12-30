"""Runs a mod's tests in the game's own Mono runtime, in a few processes side by side. Does not need or touch a running game.
usage: python run-tests.py <game dir> <BepInEx core dir> <mod>
The mod is the name of its folder. For PlanetFaster, set PLANETFASTER_SAVE to a copy of a save file to also check that autosaves write the same text."""
import ctypes as C, os, subprocess, sys
mod = sys.argv[3]
if mod == 'PlanetFaster' and 'PLANETFASTER_PARTS' not in os.environ:
    # One process per group, side by side. The measurement runs alone afterwards, so the others don't slow it down.
    groups = ['small,save'] + [','.join(f'{p}{i}' for i in pair for p in ('items', 'placed', 'supplies', 'recipes')) for pair in ((1, 2), (3, 4), (5, 6))] # starting a process takes a while, so few big groups
    start = lambda parts: subprocess.Popen([sys.executable, *sys.argv], env={**os.environ, 'PLANETFASTER_PARTS': parts}, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
    failed, seen = [], set()
    def finish(parts, process):
        out = process.communicate()[0].decode('utf-8', 'replace').splitlines()
        if process.returncode or 'ALL PASSED' not in out: failed.append(parts)
        for line in out: # every process checks the fingerprints and patches; show them once
            if line.startswith(('HASH ', 'patched ')) and line in seen: continue
            seen.add(line)
            if line and line != 'ALL PASSED' and 'FAILURES' not in line: print(line)
    for parts, process in [(g, start(g)) for g in groups]: finish(parts, process)
    finish('speed', start('speed'))
    print('FAILED: ' + ' '.join(failed) if failed else 'ALL PASSED')
    sys.exit(1 if failed else 0)
if mod == 'LockedMoon' and 'LOCKEDMOON_PARTS' not in os.environ:
    running = [(p, subprocess.Popen([sys.executable, *sys.argv], env={**os.environ, 'LOCKEDMOON_PARTS': p}, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)) for p in ('shape', 'ores', 'places', 'growth', 'regions')]
    failed = []
    for part, process in running:
        try: out = process.communicate(timeout=100)[0].decode('utf-8', 'replace').splitlines()
        except subprocess.TimeoutExpired: process.kill(); out = [f'FAIL {part} hangs']
        if process.returncode or 'ALL PASSED' not in out: failed.append(part)
        for line in out:
            if line and line != 'ALL PASSED' and 'FAILURES' not in line: print(line)
    print('FAILED: ' + ' '.join(failed) if failed else 'ALL PASSED')
    sys.exit(1 if failed else 0)
game, core = map(os.path.abspath, sys.argv[1:3])
root = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), mod); here = os.path.join(root, 'tests')
managed = os.path.join(game, 'Planet Crafter_Data', 'Managed')
m = C.CDLL(os.path.join(game, 'MonoBleedingEdge', 'EmbedRuntime', 'mono-2.0-bdwgc.dll'))
for f in ('mono_jit_init_version', 'mono_domain_assembly_open', 'mono_assembly_get_image', 'mono_class_from_name',
          'mono_class_get_method_from_name', 'mono_runtime_invoke', 'mono_object_unbox'):
    getattr(m, f).restype = C.c_void_p
b = lambda s: s.encode()
out = os.path.join(here, 'bin', 'Release', 'net472')
m.mono_set_dirs(b(managed), b(os.path.join(game, 'MonoBleedingEdge', 'etc')))
m.mono_set_assemblies_path(b(';'.join([managed, core, os.path.join(root, 'bin', 'Release', 'net472'), out])))
d = C.c_void_p(m.mono_jit_init_version(b'tests', b'v4.0.30319'))
# UnityEngine.Object's type initialiser asks the engine for this offset; nothing in the tests uses it.
stub = C.CFUNCTYPE(C.c_int)(lambda: 0)
m.mono_add_internal_call(b'UnityEngine.Object::GetOffsetOfInstanceIDInCPlusPlusObject', stub)
a = m.mono_domain_assembly_open(d, b(os.path.join(out, mod + '.Tests.dll'))); assert a, 'test assembly not found'
k = C.c_void_p(m.mono_class_from_name(C.c_void_p(m.mono_assembly_get_image(C.c_void_p(a))), b(mod + '.Tests'), b'Tests'))
x = C.c_void_p()
r = m.mono_runtime_invoke(C.c_void_p(m.mono_class_get_method_from_name(k, b'Run', 0)), None, None, C.byref(x))
code = 2 if x.value or not r else C.c_int.from_address(m.mono_object_unbox(C.c_void_p(r))).value
sys.stdout.flush(); os._exit(min(code, 3))
