"""Runs the tests in the game's own Mono runtime, in this process. Does not need or touch a running game.
usage: python run.py <game dir> <BepInEx core dir>"""
import ctypes as C, os, sys
game, core = map(os.path.abspath, sys.argv[1:3])
here = os.path.dirname(os.path.abspath(__file__)); root = os.path.dirname(here)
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
a = m.mono_domain_assembly_open(d, b(os.path.join(out, 'PlanetFaster.Tests.dll'))); assert a, 'test assembly not found'
k = C.c_void_p(m.mono_class_from_name(C.c_void_p(m.mono_assembly_get_image(C.c_void_p(a))), b'PlanetFaster.Tests', b'Tests'))
x = C.c_void_p()
r = m.mono_runtime_invoke(C.c_void_p(m.mono_class_get_method_from_name(k, b'Run', 0)), None, None, C.byref(x))
code = 2 if x.value or not r else C.c_int.from_address(m.mono_object_unbox(C.c_void_p(r))).value
sys.stdout.flush(); os._exit(min(code, 3))
