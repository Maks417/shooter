# ADR-159: rigs the unrigged "SF Operator (CC0)" soldier (britdawgmasterfunk, CC-BY 4.0) for the game.
#
#   blender --background --factory-startup --python Tools/blender/rig_sf_operator.py -- <sf_operator_cc0.glb> <out dir> [<review dir>]
#
# Reads the Sketchfab .glb, scales it to 1.84 m with the soles on the ground, builds a humanoid skeleton from the
# measured landmarks below (fingers are found on the mesh), skins the body with Blender's automatic (bone heat)
# weights, the helmet and its pads rigidly to the head and the vest by transfer from the body under it, then writes
# sf_operator.fbx and 1024 px colour/normal PNGs (plus a desert recolour of each colour map for the second team) to
# the out dir. With a review dir it also renders test poses. Nothing here is tuned by hand in Blender's UI.
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Vector, Matrix

argv = sys.argv[sys.argv.index('--') + 1:]
SOURCE, OUT = argv[0], argv[1]
REVIEW = argv[2] if len(argv) > 2 else None
HEIGHT = 1.84
TEXTURE = 1024

# Joint positions as fractions of the body height: x to the character's left, y to the back, z up.
SPINE = [('Hips', (0, 0.0, 0.535)), ('Spine', (0, 0.0, 0.60)), ('Spine1', (0, 0.0, 0.67)), ('Spine2', (0, 0.005, 0.745)),
         ('Neck', (0, 0.012, 0.835)), ('Head', (0, 0.0, 0.878))]
HEAD_TOP = (0, 0.0, 0.99)
CLAVICLE, SHOULDER, ELBOW, WRIST = (0.035, 0.012, 0.80), (0.105, 0.02, 0.775), (0.205, 0.035, 0.695), (0.297, 0.002, 0.622)
HIP, KNEE, ANKLE, TOE, TOE_TIP = (0.052, 0.0, 0.515), (0.08, 0.014, 0.285), (0.092, 0.045, 0.045), (0.094, -0.035, 0.012), (0.095, -0.075, 0.012)
HEAD_RIGID_FROM = 0.89      # body vertices above this height follow the head only (face, eyes, teeth)
FINGER_FROM = 0.060         # distance past the wrist from which the four separate finger prongs are searched
KNUCKLES = 0.052            # distance past the wrist of the knuckle line
FINGERS = ['Index', 'Middle', 'Ring', 'Pinky']
OBJECTS = {'Object_7': 'SfOp_Body', 'Object_6': 'SfOp_Vest', 'Object_4': 'SfOp_Helmet', 'Object_5': 'SfOp_HelmetPads'}
MATERIALS = {'Material.002': 'sfop_body', 'Material.003': 'sfop_vest', 'Material.004': 'sfop_helmet', 'Material': 'sfop_pads'}
DESERT = np.array([0.80, 0.66, 0.46])


def P(f, side=1.0):
    return Vector((f[0] * side * HEIGHT, f[1] * HEIGHT, f[2] * HEIGHT))


def activate(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SOURCE)
meshes = {OBJECTS[o.name]: o for o in bpy.context.scene.objects if o.type == 'MESH'}
if set(meshes) != set(OBJECTS.values()): raise RuntimeError('Unexpected mesh objects: ' + str(sorted(meshes)))

# World space, metres, soles at z = 0.
for name, obj in meshes.items():
    world = obj.matrix_world.copy()
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)
    obj.data.transform(world)
    obj.name = name; obj.data.name = name
low = min(v.co.z for o in meshes.values() for v in o.data.vertices)
high = max(v.co.z for o in meshes.values() for v in o.data.vertices)
fit = Matrix.Scale(HEIGHT / (high - low), 4) @ Matrix.Translation((0, 0, -low))
for obj in meshes.values():
    obj.data.transform(fit); obj.data.update()
for obj in [o for o in bpy.context.scene.objects if o.type != 'MESH']:
    bpy.data.objects.remove(obj)
body = meshes['SfOp_Body']


def finger_chains(side):
    """Finger joints from the mesh: each of the four prongs past the knuckles, and the thumb at the front of the palm."""
    wrist = P(WRIST, side)
    verts = [v for v in body.data.vertices if v.co.x * side > wrist.x * side - 0.004 and v.co.z < P(SHOULDER).z]
    along = (wrist - P(ELBOW, side)).normalized()
    t = [(v.co - wrist).dot(along) for v in verts]
    # Vertices are split along UV seams, so prongs are joined by position, not by index.
    key = [(round(v.co.x, 4), round(v.co.y, 4), round(v.co.z, 4)) for v in verts]
    index_of = {v.index: i for i, v in enumerate(verts)}
    prongs, cut = None, 0.0
    for step in range(0, 12):
        cut = (FINGER_FROM + step * 0.0025) * HEIGHT
        keep = set(i for i in range(len(verts)) if t[i] > cut)
        parent = {}
        def find(k):
            while parent.setdefault(k, k) != k:
                parent[k] = parent.setdefault(parent[k], parent[k]); k = parent[k]
            return k
        for e in body.data.edges:
            a, b = index_of.get(e.vertices[0]), index_of.get(e.vertices[1])
            if a in keep and b in keep: parent[find(key[a])] = find(key[b])
        groups = {}
        for i in keep: groups.setdefault(find(key[i]), []).append(verts[i].co)
        found = sorted([g for g in groups.values() if len(g) >= 6], key=lambda g: sum(p.y for p in g) / len(g))
        if len(found) == 4: prongs = found; break
    if prongs is None: raise RuntimeError('Four finger prongs not found on side %d' % side)
    knuckle_back = cut - KNUCKLES * HEIGHT
    chains = {}
    for name, points in zip(FINGERS, prongs):
        pts = np.array([tuple(p) for p in points]); centre = pts.mean(axis=0)
        axis = Vector(np.linalg.svd(pts - centre)[2][0]).normalized()
        if axis.dot(along) < 0: axis = -axis
        proj = (pts - centre) @ np.array(axis)
        tip = Vector(centre) + axis * float(proj.max())
        base = Vector(centre) + axis * (float(proj.min()) - knuckle_back)
        chains[name] = [base, base.lerp(tip, 0.45), base.lerp(tip, 0.74), tip]
    front = [v.co for i, v in enumerate(verts) if t[i] < 0.058 * HEIGHT and v.co.y < wrist.y - 0.034 * HEIGHT]
    if len(front) < 6: raise RuntimeError('Thumb not found on side %d' % side)
    tip = min(front, key=lambda p: p.y)
    base = wrist + along * 0.014 * HEIGHT + Vector((0, -0.016 * HEIGHT, 0))
    chains['Thumb'] = [base, base.lerp(tip, 0.40), base.lerp(tip, 0.72), tip]
    return chains, along


# Skeleton.
arm_data = bpy.data.armatures.new('SfOpRig')
rig = bpy.data.objects.new('SfOpRig', arm_data)
bpy.context.scene.collection.objects.link(rig)
activate(rig)
bpy.ops.object.mode_set(mode='EDIT')
bones = arm_data.edit_bones


def bone(name, head, tail, parent=None):
    b = bones.new(name); b.head = head; b.tail = tail
    if parent is not None: b.parent = bones[parent]
    return b


for i, (name, at) in enumerate(SPINE):
    tail = P(SPINE[i + 1][1]) if i + 1 < len(SPINE) else P(HEAD_TOP)
    bone(name, P(at), tail, SPINE[i - 1][0] if i > 0 else None)
finger_report = {}
for prefix, side in (('Left', 1.0), ('Right', -1.0)):
    bone(prefix + 'Shoulder', P(CLAVICLE, side), P(SHOULDER, side), 'Spine2')
    bone(prefix + 'Arm', P(SHOULDER, side), P(ELBOW, side), prefix + 'Shoulder')
    bone(prefix + 'ForeArm', P(ELBOW, side), P(WRIST, side), prefix + 'Arm')
    chains, along = finger_chains(side)
    knuckles = chains['Middle'][0]
    bone(prefix + 'Hand', P(WRIST, side), knuckles, prefix + 'ForeArm')
    for finger, joints in chains.items():
        for k in range(3):
            bone('%sHand%s%d' % (prefix, finger, k + 1), joints[k], joints[k + 1], prefix + 'Hand' if k == 0 else '%sHand%s%d' % (prefix, finger, k))
    finger_report[prefix] = {f: [tuple(round(c / HEIGHT, 3) for c in j) for j in joints] for f, joints in chains.items()}
    bone(prefix + 'UpLeg', P(HIP, side), P(KNEE, side), 'Hips')
    bone(prefix + 'Leg', P(KNEE, side), P(ANKLE, side), prefix + 'UpLeg')
    bone(prefix + 'Foot', P(ANKLE, side), P(TOE, side), prefix + 'Leg')
    bone(prefix + 'ToeBase', P(TOE, side), P(TOE_TIP, side), prefix + 'Foot')
bpy.ops.object.mode_set(mode='OBJECT')
for side, chains in finger_report.items(): print('FINGERS', side, chains)

# Body: automatic weights, then the head is made rigid and anything bone heat missed takes its nearest bone.
activate(body); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
segments = [(b.name, b.head_local.copy(), b.tail_local.copy()) for b in arm_data.bones]


def nearest_bone(p):
    best, best_d = None, 1e9
    for name, a, b in segments:
        ab = b - a; u = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
        d = (p - (a + ab * u)).length
        if d < best_d: best, best_d = name, d
    return best


def group(obj, name):
    return obj.vertex_groups.get(name) or obj.vertex_groups.new(name=name)


unweighted = 0
head_from = HEAD_RIGID_FROM * HEIGHT
for v in body.data.vertices:
    total = sum(g.weight for g in v.groups)
    if v.co.z > head_from:
        for g in list(v.groups): body.vertex_groups[g.group].remove([v.index])
        group(body, 'Head').add([v.index], 1.0, 'REPLACE')
    elif total < 1e-4:
        unweighted += 1
        group(body, 'Head' if v.co.z > P(SPINE[4][1]).z else nearest_bone(v.co)).add([v.index], 1.0, 'REPLACE')
print('BODY unweighted after bone heat:', unweighted, 'of', len(body.data.vertices))

# Helmet (with its headset) and helmet pads ride the head.
for name in ('SfOp_Helmet', 'SfOp_HelmetPads'):
    obj = meshes[name]
    group(obj, 'Head').add([v.index for v in obj.data.vertices], 1.0, 'REPLACE')

# The vest takes the weights of the body surface under it, so the two never slide apart.
vest = meshes['SfOp_Vest']
for g in body.vertex_groups: group(vest, g.name)
activate(vest)
transfer = vest.modifiers.new('weights', 'DATA_TRANSFER')
transfer.object = body
transfer.use_vert_data = True
transfer.data_types_verts = {'VGROUP_WEIGHTS'}
transfer.vert_mapping = 'POLYINTERP_NEAREST'
transfer.layers_vgroup_select_src = 'ALL'
transfer.layers_vgroup_select_dst = 'NAME'
bpy.ops.object.modifier_apply(modifier=transfer.name)
# The vest is stiff: arms and legs do not pull it. Their share goes to the upper chest (arms) or hips (legs).
for v in vest.data.vertices:
    moved = {}
    for g in list(v.groups):
        name = vest.vertex_groups[g.group].name
        target = 'Spine2' if ('Arm' in name or 'Shoulder' in name or 'Hand' in name) else 'Hips' if ('Leg' in name or 'Foot' in name or 'Toe' in name) else 'Spine2' if name in ('Neck', 'Head') else None
        if target is None: continue
        moved[target] = moved.get(target, 0.0) + g.weight
        vest.vertex_groups[g.group].remove([v.index])
    for target, weight in moved.items(): group(vest, target).add([v.index], weight, 'ADD')

for name, obj in meshes.items():
    if obj.parent != rig:
        obj.parent = rig
        modifier = obj.modifiers.new('Armature', 'ARMATURE'); modifier.object = rig
    activate(obj)
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    for v in obj.data.vertices:
        if sum(g.weight for g in v.groups) < 0.99: raise RuntimeError('Vertex without full weight in ' + name)

# Textures: 1024 px colour and normal maps under stable names; a desert recolour of the green cloth for team two.
os.makedirs(OUT, exist_ok=True)


def save(image, name):
    image.filepath_raw = os.path.join(OUT, name + '.png'); image.file_format = 'PNG'; image.save()


for material in list(bpy.data.materials):
    stem = MATERIALS.get(material.name)
    if stem is None: continue
    tree = material.node_tree
    shader = next(n for n in tree.nodes if n.type == 'BSDF_PRINCIPLED')
    colour = shader.inputs['Base Color'].links[0].from_node.image if shader.inputs['Base Color'].links else None
    normal_node = shader.inputs['Normal'].links[0].from_node if shader.inputs['Normal'].links else None
    normal = normal_node.inputs['Color'].links[0].from_node.image if normal_node is not None else None
    for node in [n for n in tree.nodes if n != shader and n.type != 'OUTPUT_MATERIAL']: tree.nodes.remove(node)
    material.name = stem
    shader.inputs['Metallic'].default_value = 0.0
    shader.inputs['Roughness'].default_value = 0.75
    if colour is None:
        # The helmet pads and chin strap ship without a texture or colour (white in the file); they are drawn black.
        shader.inputs['Base Color'].default_value = (0.03, 0.03, 0.03, 1.0)
        continue
    shader.inputs['Base Color'].default_value = (1.0, 1.0, 1.0, 1.0)  # the FBX writer stores this as the tint of the map
    colour.scale(TEXTURE, TEXTURE); colour.name = stem + '_color'; save(colour, stem + '_color')
    node = tree.nodes.new('ShaderNodeTexImage'); node.image = colour
    tree.links.new(node.outputs['Color'], shader.inputs['Base Color'])
    pixels = np.array(colour.pixels[:], dtype=np.float32).reshape(-1, 4)
    r, g, b = pixels[:, 0], pixels[:, 1], pixels[:, 2]
    cloth = (g > r * 1.03) & (g > b * 1.03)
    luminance = 0.3 * r + 0.59 * g + 0.11 * b
    desert = pixels.copy()
    desert[cloth, :3] = np.clip(luminance[cloth, None] * 1.75 * DESERT[None, :], 0.0, 1.0)
    second = bpy.data.images.new(stem + '_color_desert', TEXTURE, TEXTURE, alpha=False)
    second.pixels = desert.reshape(-1).tolist(); save(second, stem + '_color_desert')
    if normal is not None:
        normal.scale(TEXTURE, TEXTURE); normal.name = stem + '_normal'; save(normal, stem + '_normal')
        image_node = tree.nodes.new('ShaderNodeTexImage'); image_node.image = normal; normal.colorspace_settings.name = 'Non-Color'
        map_node = tree.nodes.new('ShaderNodeNormalMap')
        tree.links.new(image_node.outputs['Color'], map_node.inputs['Color'])
        tree.links.new(map_node.outputs['Normal'], shader.inputs['Normal'])

bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
for obj in meshes.values(): obj.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'sf_operator.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
                         add_leaf_bones=False, bake_anim=False, path_mode='STRIP', mesh_smooth_type='FACE', use_armature_deform_only=False,
                         apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y')
print('EXPORTED', sum(len(o.data.vertices) for o in meshes.values()), 'vertices,', sum(len(o.data.polygons) for o in meshes.values()), 'faces,', len(arm_data.bones), 'bones')

if REVIEW:
    os.makedirs(REVIEW, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'; scene.display.shading.color_type = 'TEXTURE'
    scene.render.resolution_x = 700; scene.render.resolution_y = 900
    camera_data = bpy.data.cameras.new('review'); camera_data.type = 'ORTHO'; camera_data.ortho_scale = HEIGHT * 1.15
    camera = bpy.data.objects.new('review', camera_data); scene.collection.objects.link(camera); scene.camera = camera
    pose = rig.pose.bones

    def turn(name, x=0.0, y=0.0, z=0.0):
        """Rotates a bone about the world axes (degrees), whatever its roll."""
        b = pose[name]
        b.rotation_mode = 'QUATERNION'
        bpy.context.view_layer.update()
        world = (Matrix.Rotation(math.radians(z), 4, 'Z') @ Matrix.Rotation(math.radians(y), 4, 'Y') @ Matrix.Rotation(math.radians(x), 4, 'X'))
        m = b.matrix.copy(); at = m.translation.copy()
        m = Matrix.Translation(at) @ world @ Matrix.Translation(-at) @ m
        b.matrix = m
        bpy.context.view_layer.update()

    def reset():
        for b in pose: b.matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update()

    def shot(name):
        for view, location, rotation in (('front', (0, -6, HEIGHT / 2), (math.pi / 2, 0, 0)), ('side', (6, 0, HEIGHT / 2), (math.pi / 2, 0, math.pi / 2)),
                                         ('back', (0, 6, HEIGHT / 2), (math.pi / 2, 0, math.pi))):
            camera.location = location; camera.rotation_euler = rotation
            scene.render.filepath = os.path.join(REVIEW, name + '_' + view + '.png')
            bpy.ops.render.render(write_still=True)

    shot('rest')
    # Rifle hold: both arms forward, elbows bent.
    turn('LeftArm', y=-31); turn('LeftArm', z=75); turn('LeftForeArm', z=35)
    turn('RightArm', y=31); turn('RightArm', z=-60); turn('RightForeArm', z=-80)
    for prefix in ('Left', 'Right'):
        for finger in FINGERS:
            for k in (1, 2, 3):
                b = pose['%sHand%s%d' % (prefix, finger, k)]; b.rotation_mode = 'XYZ'
        bpy.context.view_layer.update()
    shot('aim')
    reset()
    # Crouch: thighs forward, knees bent, torso leaning.
    for prefix in ('Left', 'Right'):
        turn(prefix + 'UpLeg', x=-80); turn(prefix + 'Leg', x=100)
    turn('Spine', x=-20)
    shot('crouch')
    reset()
    # Stride and arms overhead.
    turn('LeftUpLeg', x=-45); turn('LeftLeg', x=30); turn('RightUpLeg', x=30); turn('RightLeg', x=40)
    turn('LeftArm', y=-120); turn('RightArm', y=120); turn('Head', z=50)
    shot('stride')
