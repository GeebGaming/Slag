"""Simulates a ground fire with Blender's fluid solver and saves a sheet of 64 looping frames for the flames in the game: Resources/Tex/fx_firesheet.png.
Red is how hot the fire is seen from the front, green the same fire from the side, so two flames next to each other do not match.
Run: blender -b --factory-startup --python-exit-code 1 -P Tools/Fire/make_fire.py -- <work folder> [quick]     The quick run writes only look.png, a contact sheet."""
import sys, os, math, time, shutil
import bpy, numpy as np
AV = sys.argv[sys.argv.index('--') + 1:]; WORK = os.path.abspath(AV[0]); Q = 'quick' in AV; T0 = time.time(); HERE = os.path.dirname(os.path.abspath(__file__))
WARM, N, MIX = 44, 64, 16; WIDE, TALL = 3.4, 5.6; CELL = 256; VW, VH = 2.7, 4.0  # the part the picture shows
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
import addon_utils; addon_utils.enable('cycles')
S.frame_start = 1; S.frame_end = WARM + N + MIX; S.render.fps = 30
def add(op, **k): op(**k); return bpy.context.object
D = add(bpy.ops.mesh.primitive_cube_add, size=1, location=(0, 0, TALL / 2)); D.scale = (WIDE, WIDE, TALL); bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
m = D.modifiers.new('f', 'FLUID'); m.fluid_type = 'DOMAIN'; d = m.domain_settings; d.domain_type = 'GAS'; d.resolution_max = 72 if Q else 144; cache = os.path.join(WORK, 'cache'); shutil.rmtree(cache, True); d.cache_directory = cache; d.cache_type = 'ALL'; d.cache_frame_start = 1; d.cache_frame_end = S.frame_end
d.vorticity = .22; d.alpha = -1.5; d.beta = 6.5; d.burning_rate = .27; d.flame_smoke = .3; d.flame_vorticity = .55; d.flame_ignition = 1.25; d.flame_max_temp = 2.6; d.use_dissolve_smoke = True; d.dissolve_speed = 8; d.use_adaptive_timesteps = True; d.cfl_condition = 3; d.time_scale = 1.15
for b in ('front', 'back', 'left', 'right', 'top', 'bottom'): setattr(d, 'use_collision_border_' + b, b == 'bottom')
if not Q: d.use_noise = True; d.noise_scale = 2; d.noise_strength = .7; d.noise_pos_scale = 1.6
# several burners that flare up and die down on their own, so the fire is made of separate licks
rng = np.random.default_rng(5); spots = [(0, 0, .3)] + [(.5 * math.cos(a), .5 * math.sin(a), rng.uniform(.12, .22)) for a in np.arange(6) * 1.047 + .3]
for i, (x, y, r) in enumerate(spots):
    o = add(bpy.ops.mesh.primitive_cylinder_add, radius=r, depth=.1, vertices=20, location=(x, y, .09)); o.hide_render = True; f = o.modifiers.new('f', 'FLUID'); f.fluid_type = 'FLOW'; f = f.flow_settings; f.flow_type = 'FIRE'; f.flow_behavior = 'INFLOW'; f.use_initial_velocity = True; f.velocity_coord = (0, 0, 2.2); f.surface_distance = .5
    for k in range(1, S.frame_end, 5): f.fuel_amount = float(np.clip(1.0 + .75 * math.sin(k * (.19 + .05 * i) + i * 2) + rng.normal(0, .25), .15, 2)); f.keyframe_insert('fuel_amount', frame=k)
w = add(bpy.ops.object.effector_add, type='TURBULENCE', location=(0, 0, 1.5)); w.field.strength = .9; w.field.size = .7; w.field.flow = 0
bpy.context.view_layer.objects.active = D
with bpy.context.temp_override(object=D, active_object=D, scene=S): bpy.ops.fluid.bake_all()
print('BAKED', round(time.time() - T0), flush=True)
M = bpy.data.materials.new('v'); M.use_nodes = True; t = M.node_tree; t.nodes.clear(); out = t.nodes.new('ShaderNodeOutputMaterial'); em = t.nodes.new('ShaderNodeEmission'); at = t.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'flame'; t.links.new(at.outputs['Fac'], em.inputs['Strength']); t.links.new(em.outputs[0], out.inputs['Volume']); D.data.materials.clear(); D.data.materials.append(M)
c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = VH; cam = bpy.data.objects.new('c', c); bpy.context.collection.objects.link(cam); S.camera = cam
W = S.world or bpy.data.worlds.new('w'); S.world = W; W.use_nodes = True; W.node_tree.nodes['Background'].inputs[1].default_value = 0
S.render.engine = 'CYCLES'; P = bpy.context.preferences.addons['cycles'].preferences; P.compute_device_type = 'OPTIX'; P.get_devices()
for x in P.devices: x.use = x.type == 'OPTIX'
S.cycles.device = 'GPU'; S.cycles.samples = 24 if Q else 48; S.cycles.use_denoising = False; S.cycles.max_bounces = 0; S.cycles.volume_step_rate = .6; H = 416; S.render.resolution_x = int(H * VW / VH); S.render.resolution_y = H; S.render.resolution_percentage = 100; S.render.film_transparent = True; S.render.use_persistent_data = True
S.render.image_settings.file_format = 'OPEN_EXR'; S.render.image_settings.color_mode = 'RGBA'; S.render.image_settings.color_depth = '32'; S.view_settings.view_transform = 'Raw'; tmp = os.path.join(WORK, 'f.exr')
def shoot(frame, side):
    S.frame_set(frame); a = side * math.pi / 2; cam.location = (math.sin(a) * 15, -math.cos(a) * 15, VH / 2 + .06); cam.rotation_euler = (math.pi / 2, 0, a); S.render.filepath = tmp; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(tmp); b = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(b); w, h = im.size; bpy.data.images.remove(im); b = b.reshape(h, w, 4)[..., 0]
    ys, xs = (np.arange(CELL) + .5) / CELL * h - .5, (np.arange(CELL) + .5) / CELL * w - .5; b = np.array([np.interp(xs, np.arange(w), r) for r in b]); return np.array([np.interp(ys, np.arange(h), r) for r in b.T]).T  # bottom row first
step = 4 if Q else 1; sheet = np.zeros((2, N, CELL, CELL), np.float32)
for side in range(2):
    late = {i: shoot(WARM + N + i, side) for i in range(0, MIX, step)}
    for i in range(0, N, step): a = shoot(WARM + i, side); sheet[side, i] = a if i >= MIX else a * (i / MIX) + late[i] * (1 - i / MIX)  # the end runs into the start
top = np.percentile(sheet[sheet > .02 * sheet.max()], 98); sheet = 1 - np.exp(-sheet / top * 1.5)
e = np.clip(np.minimum(np.arange(CELL), CELL - 1 - np.arange(CELL)) / 12, 0, 1); e = e * e * (3 - 2 * e); sheet *= e[None, None, None, :]; up = np.clip((CELL - 1 - np.arange(CELL)) / 20, 0, 1) ; up *= np.clip((np.arange(CELL) + 1) / 9, 0, 1); sheet *= up[None, None, :, None]  # soft where it stands on the ground
def png(a, path): im = bpy.data.images.new('s', a.shape[1], a.shape[0], alpha=True, float_buffer=False); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(a.astype(np.float32).ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save()
pick = [i for i in range(0, N, 4)][:16]; look = np.zeros((CELL * 2, CELL * 8, 4), np.float32); look[..., 3] = 1
for j, i in enumerate(pick): y, x = 1 - j // 8, j % 8; h = sheet[j // 8 % 2, i]; look[y * CELL:(y + 1) * CELL, x * CELL:(x + 1) * CELL, :3] = np.stack([np.clip(h * 2.2, 0, 1), np.clip(h * 1.7 - .35, 0, 1), np.clip(h * 2 - 1.2, 0, 1)], -1)
png(look, os.path.join(WORK, 'look.png'))
if not Q:
    big = np.zeros((CELL * 8, CELL * 8, 4), np.float32); big[..., 3] = 1
    for i in range(N): y, x = 7 - i // 8, i % 8; big[y * CELL:(y + 1) * CELL, x * CELL:(x + 1) * CELL, 0] = sheet[0, i]; big[y * CELL:(y + 1) * CELL, x * CELL:(x + 1) * CELL, 1] = sheet[1, i]
    png(big, os.path.join(WORK, 'fx_firesheet.png'))
shutil.rmtree(cache, True); print('DONE', round(time.time() - T0), 'top', top, 'filled', float((sheet > .1).mean()), flush=True)
