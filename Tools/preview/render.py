"""Night Shift preview: build the dumped scene in Blender, render toon-shading inputs (albedo, sun & neon light groups,
emission, depth, normals) at the game's art resolution with no anti-aliasing.  usage: render.py scene.bin out.exr W H PPU"""
import sys, struct, math, bpy, numpy as np, mathutils
src, out, W, H, PPU = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), float(sys.argv[5])
f = open(src, 'rb'); rd = lambda fmt: struct.unpack('<' + fmt, f.read(struct.calcsize('<' + fmt)))
def rstr():
    n = 0; sh = 0
    while True:
        b = f.read(1)[0]; n |= (b & 127) << sh; sh += 7
        if b < 128: break
    return f.read(n).decode()
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
def U(p): return (p[0], p[2], p[1])
nm = rd('i')[0]; allV = []; allC = []; allU = []; allT = []; base = 0
for _ in range(nm):
    nv, nt = rd('ii'); a = np.frombuffer(f.read(nv * 36), np.float32).reshape(nv, 9); t = np.frombuffer(f.read(nt * 4), np.int32)
    allV.append(a[:, 0:3]); allC.append(a[:, 3:7]); allU.append(a[:, 7:9]); allT.append(t + base); base += nv
V = np.concatenate(allV); Cc = np.concatenate(allC); UVs = np.concatenate(allU); T = np.concatenate(allT).reshape(-1, 3)
nl = rd('i')[0]; lights = [rd('8f') for _ in range(nl)]
focus = rd('3f'); strs = [rstr() for _ in range(7)]; fl = rd('12f')
sunHex, skyHex, groundHex, shadowHex, fogHex, liftHex, gradeHex = strs
sunI, sunYaw, sunPitch, fogStart, fogRange, mist, mistH, sat, rain, neon, levels, glow = fl
def hexlin(h):
    v = int(h, 16); c = [((v >> 16) & 255) / 255, ((v >> 8) & 255) / 255, (v & 255) / 255]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c]
# mesh (Unity winding is clockwise; flip for Blender)
Vb = V[:, [0, 2, 1]]
me = bpy.data.meshes.new('scene'); me.vertices.add(len(Vb)); me.vertices.foreach_set('co', Vb.ravel())
me.loops.add(T.size); me.loops.foreach_set('vertex_index', T[:, [0, 2, 1]].ravel())
me.polygons.add(len(T)); me.polygons.foreach_set('loop_start', np.arange(0, T.size, 3)); me.polygons.foreach_set('loop_total', np.full(len(T), 3))
me.update()
li = T[:, [0, 2, 1]].ravel()
col = me.color_attributes.new('col', 'FLOAT_COLOR', 'CORNER'); col.data.foreach_set('color', Cc[li].ravel())
uv = me.uv_layers.new(name='uv'); uv.data.foreach_set('uv', UVs[li].ravel())
for p in me.polygons: p.use_smooth = False
ob = bpy.data.objects.new('scene', me); sc.collection.objects.link(ob)
# atlas
raw = np.fromfile('/tmp/ns/atlas.raw', np.uint8).reshape(512, 512, 4).astype(np.float32) / 255
img = bpy.data.images.new("atlas", 512, 512, alpha=True); img.colorspace_settings.name = 'sRGB'; img.pixels.foreach_set(raw.ravel()); img.pack()
m = bpy.data.materials.new('toon'); m.use_nodes = True; ob.data.materials.append(m)
def setmode(mode):
    nt = m.node_tree; N = nt.nodes; Lk = nt.links; N.clear()
    o = N.new('ShaderNodeOutputMaterial'); at = N.new('ShaderNodeAttribute'); at.attribute_name = 'col'
    tx = N.new('ShaderNodeTexImage'); tx.image = img; tx.interpolation = 'Closest'; uvn = N.new('ShaderNodeUVMap'); uvn.uv_map = 'uv'; Lk.new(uvn.outputs[0], tx.inputs[0])
    mul = N.new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1
    Lk.new(at.outputs['Color'], mul.inputs[6]); Lk.new(tx.outputs['Color'], mul.inputs[7])
    am = N.new('ShaderNodeMath'); am.operation = 'MULTIPLY'; Lk.new(at.outputs['Alpha'], am.inputs[0]); Lk.new(tx.outputs['Alpha'], am.inputs[1])
    e1 = N.new('ShaderNodeMath'); e1.operation = 'SUBTRACT'; e1.inputs[0].default_value = 1; Lk.new(am.outputs[0], e1.inputs[1])
    em = N.new('ShaderNodeEmission')
    if mode == 'albedo': Lk.new(mul.outputs[2], em.inputs['Color']); Lk.new(em.outputs[0], o.inputs['Surface'])
    elif mode == 'emit':
        Lk.new(mul.outputs[2], em.inputs['Color']); e2 = N.new('ShaderNodeMath'); e2.operation = 'MULTIPLY'; e2.inputs[1].default_value = 7; Lk.new(e1.outputs[0], e2.inputs[0]); Lk.new(e2.outputs[0], em.inputs['Strength']); Lk.new(em.outputs[0], o.inputs['Surface'])
    elif mode == 'light':
        d = N.new('ShaderNodeBsdfDiffuse'); d.inputs['Color'].default_value = (1, 1, 1, 1); Lk.new(d.outputs[0], o.inputs['Surface'])
    elif mode == 'normal':
        g = N.new('ShaderNodeNewGeometry'); Lk.new(g.outputs['True Normal'], em.inputs['Color']); Lk.new(em.outputs[0], o.inputs['Surface'])
    elif mode == 'depth':
        cdn = N.new('ShaderNodeCameraData'); cmb = N.new('ShaderNodeCombineXYZ')
        Lk.new(cdn.outputs['View Z Depth'], cmb.inputs[0]); Lk.new(cdn.outputs['View Z Depth'], cmb.inputs[1]); Lk.new(cdn.outputs['View Z Depth'], cmb.inputs[2])
        Lk.new(cmb.outputs[0], em.inputs['Color']); Lk.new(em.outputs[0], o.inputs['Surface'])

def udir(pitch, yaw):
    p, y = math.radians(pitch), math.radians(yaw)
    return np.array([math.cos(p) * math.sin(y), -math.sin(p), math.cos(p) * math.cos(y)])
def udirup(pitch, yaw):
    p, y = math.radians(pitch), math.radians(yaw); return np.array([math.sin(p) * math.sin(y), math.cos(p), math.sin(p) * math.cos(y)])
vl = sc.view_layers[0]
for g in ('sun', 'pts'): vl.lightgroups.add(name=g)
s = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN')); sc.collection.objects.link(s)
s.data.color = hexlin(sunHex); s.data.energy = sunI * math.pi; s.data.angle = 0
d = udir(sunPitch, sunYaw); s.rotation_mode = 'QUATERNION'; s.rotation_quaternion = mathutils.Vector(U(d)).to_track_quat('-Z', 'Y'); s.lightgroup = 'sun'
fx, fy, fz = focus; n = 0
for (x, y, z, r, g, b, rng, inten) in lights:
    if abs(x - fx) > 70 or abs(z - fz) > 70: continue
    L = bpy.data.objects.new('L', bpy.data.lights.new('L', 'POINT')); sc.collection.objects.link(L)
    L.location = U((x, y, z)); L.data.color = (r, g, b); L.data.energy = 39.5 * inten * neon * 3.5; L.data.use_custom_distance = True; L.data.cutoff_distance = rng * 1.3; L.data.shadow_soft_size = 0; L.lightgroup = 'pts'; n += 1
print('lights', n)
wo = bpy.data.worlds.new('W'); sc.world = wo; wo.use_nodes = True; wo.node_tree.nodes['Background'].inputs['Strength'].default_value = 0
import os
PIT = float(os.environ.get('PITCH', 42)); YAW = float(os.environ.get('YAW', 32))
cf = udir(PIT, YAW); cu = udirup(PIT, YAW)
cd = bpy.data.cameras.new('C'); cd.type = 'ORTHO'; cd.ortho_scale = max(W, H) / PPU; cd.clip_start = 1; cd.clip_end = 400
co = bpy.data.objects.new('C', cd); sc.collection.objects.link(co); sc.camera = co
pos = np.array(focus) - cf * 120
co.location = U(pos); co.rotation_mode = 'QUATERNION'; co.rotation_quaternion = mathutils.Vector(U(cf)).to_track_quat('-Z', 'Y')
sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_adaptive_sampling = False; sc.cycles.use_denoising = False; sc.cycles.device = 'CPU'; sc.cycles.filter_width = .01
sc.cycles.max_bounces = 0; sc.render.resolution_x = W; sc.render.resolution_y = H; sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = 'OPEN_EXR'; sc.render.image_settings.color_depth = '32'
sc.view_settings.view_transform = 'Standard'
allL = [x for x in sc.objects if x.type == 'LIGHT']
def go(mode, which):
    setmode(mode)
    for L in allL: L.hide_render = not (which == 'all' or (which == 'sun' and L.name == 'Sun') or (which == 'pts' and L.name != 'Sun'))
    sc.cycles.samples = (64 if which == 'pts' else 16) if mode == 'light' else 1
    sc.render.filepath = out + '.' + mode + ('_' + which if mode == 'light' else '') + '.exr'
    bpy.ops.render.render(write_still=True)
for mode, which in (('albedo', ''), ('emit', ''), ('normal', ''), ('depth', ''), ('light', 'sun'), ('light', 'pts')): go(mode, which)
import json; json.dump(dict(sky=skyHex, ground=groundHex, shadow=shadowHex, fog=fogHex, lift=liftHex, grade=gradeHex, sunI=sunI, fogStart=fogStart, fogRange=fogRange, mist=mist, mistH=mistH, sat=sat, rain=rain, levels=levels, glow=glow, sun=sunHex), open(out + '.json', 'w'))
print('wrote', out)
