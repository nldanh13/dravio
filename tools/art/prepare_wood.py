"""Blender 5.3, background mode. Prepare the owner's DRG_001 reference for Wings to Light."""
import argparse
import hashlib
import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

# The anatomical masks and eye centres below are specific to this sculpt.
SOURCE_SHA = "96f43b0abe5273103a019a3ba12c678460b479af4a17e1813b9a6d488a816920"
SIZE = 1024
FRONT_LEG_Y = -.40
EYES = [(-.057, -.371, .520, -.68), (.081, -.412, .520, .24)]


def active(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def smooth(a, b, value):
    x = min(1., max(0., (value - a) / (b - a)))
    return x * x * (3 - 2 * x)


def ramp(a, b, value):
    t = np.clip((value - a) / (b - a), 0., 1.)
    return t * t * (3 - 2 * t)


def welded(obj):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.00001)
    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def simplify(source, name, target):
    obj = bpy.data.objects.new(name, source.data.copy())
    bpy.context.collection.objects.link(obj)
    active(obj)
    mod = obj.modifiers.new("Reduce", "DECIMATE")
    mod.ratio = target / len(obj.data.polygons)
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=mod.name)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def unwrap(obj):
    # A single atlas. Leave a strip for the two blink states.
    active(obj)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(75), island_margin=.0015,
                             area_weight=.35, correct_aspect=False, scale_to_bounds=True)
    bpy.ops.object.mode_set(mode="OBJECT")
    for loop in obj.data.uv_layers.active.data:
        loop.uv = (loop.uv.x * .99 + .005, loop.uv.y * .892 + .103)


def lighting(mesh, tree):
    """Cosine-weighted AO and signed curvature on the welded high resolution surface."""
    directions = []
    for k in range(48):
        r = math.sqrt((k + .5) / 48)
        directions.append(Vector((r * math.cos(k * 2.39996323), r * math.sin(k * 2.39996323),
                                  math.sqrt(1 - r * r))))
    neighbours = [[] for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        neighbours[a].append(b)
        neighbours[b].append(a)
    result = []
    for v in mesh.vertices:
        n = v.normal
        start = v.co + .00045 * n
        rotation = n.to_track_quat('Z', 'Y')
        blocked = near = 0
        for direction in directions:
            distance = tree.ray_cast(start, rotation @ direction, .095)[3]
            if distance is not None:
                blocked += 1
                near += max(0., 1. - distance / .030)
        offsets = [v.co - mesh.vertices[j].co for j in neighbours[v.index]]
        curve = sum(delta.normalized().dot(n) for delta in offsets) / max(1, len(offsets))
        result.append((blocked / len(directions), curve, near / len(directions), n.z))
    return np.array(result)


def surface_samples(low, split=True):
    """Rasterize texel centres into low-poly triangles in object space."""
    atlas = np.array([l.uv[:] for l in low.uv_layers.active.data]).reshape(-1, 3, 2) * SIZE - .5
    points = np.array([v.co[:] for v in low.vertices])
    tris = np.array([f.vertices[:] for f in low.polygons])
    out = np.full((SIZE, SIZE, 3), np.nan, dtype=np.float32)
    # Smart-project can fold a UV island over itself (notably at the right
    # front knee). Keep the larger face, move only overlapping triangles into
    # the unused strip to the right of the blink tiles, with mip padding.
    x, y, row = 200, 5, 0
    moved = 0
    sizes = np.prod(np.ptp(atlas, axis=1), axis=1)
    for face in np.argsort(-sizes, kind='stable'):
        tri = tris[face]
        a, b, c = atlas[face]
        left, bottom = np.ceil(np.minimum(np.minimum(a, b), c)).astype(int)
        right, top = np.floor(np.maximum(np.maximum(a, b), c)).astype(int)
        if right < left or top < bottom:
            continue
        j, i = np.mgrid[bottom:top + 1, left:right + 1]
        m, n = b - a, c - a
        det = m[0] * n[1] - n[0] * m[1]
        if abs(det) < 1e-7:
            continue
        u = ((i-a[0])*n[1] - (j-a[1])*n[0]) / det
        v = ((j-a[1])*m[0] - (i-a[0])*m[1]) / det
        use = (u >= 0) & (v >= 0) & (u + v <= 1)
        inside = (u > 1e-5) & (v > 1e-5) & (u + v < 1 - 1e-5)
        if np.isfinite(out[j[inside], i[inside], 0]).any():
            if not split:
                raise ValueError("Unresolved overlapping body UVs")
            uv = atlas[face] - atlas[face].min(axis=0)
            w, h = np.ceil(uv.max(axis=0)).astype(int)
            if x + w > SIZE - 5:
                x, y, row = 200, y + row + 10, 0
            if y + h > 95:
                raise ValueError("Overlapping faces exceed the reserved atlas strip")
            for loop, coord in zip(low.polygons[int(face)].loop_indices, uv):
                low.uv_layers.active.data[loop].uv = (coord + [x, y]) / SIZE
            x += w + 10
            row = max(row, h)
            moved += 1
            continue
        out[j[use], i[use]] = np.stack([1-u[use]-v[use], u[use], v[use]], axis=1) @ points[tri]
    if moved:
        print("Repacked", moved, "overlapping triangles")
        return surface_samples(low, split=False)
    return out


def bake(high, low, image):
    """Transfer paint and geometric lighting without baking eye shadows onto the head."""
    points = np.array([v.co[:] for v in high.vertices])
    tris = np.array([f.vertices[:] for f in high.polygons])
    atlas = np.array([l.uv[:] for l in high.uv_layers.active.data]).reshape(-1, 3, 2)
    tree = BVHTree.FromPolygons(points, tris, all_triangles=True)
    light = lighting(high, tree)
    samples = surface_samples(low)
    valid = np.isfinite(samples[:, :, 0])
    coords = samples[valid]
    print("Bake", len(coords), "pixels", flush=True)
    # Closest point projection also works in narrow areas between the leaves and antlers.
    hits = [tree.find_nearest(q) for q in coords]
    pos = np.array([p[:] for p, _, _, _ in hits])
    ids = np.array([i for _, _, i, _ in hits])
    del hits
    a, b, c = points[tris[ids]].transpose(1, 0, 2)
    cross = np.cross(b-a, c-a)

    def area(x, y):
        return np.einsum('ij,ij->i', np.cross(x-pos, y-pos), cross)

    weights = np.stack([area(b,c), area(c,a), area(a,b)], axis=1)
    weights /= np.maximum(weights.sum(1, keepdims=True), 1e-24)
    uv = np.einsum('ni,nij->nj', weights, atlas[ids])
    ao, curvature, near, up = np.einsum('ni,nij->nj', weights, light[tris[ids]]).T
    buf = np.empty(len(image.pixels), dtype='f')
    image.pixels.foreach_get(buf)
    width, height = image.size
    original = buf.reshape(height, width, 4)
    u, v = (np.clip(uv, 0, 1) * [width-1, height-1]).round().astype(int).T
    rgb = original[v, u, :3]
    # Keep the painted strokes. Shift the green half-tones towards teal, with
    # indigo in the deepest folds and yellow at the exposed tips. Work in linear RGB.
    x, y, z = pos.T
    red, green, blue = rgb.T
    leaf_colour = ramp(-.05, .18, (green - red) / (green + red + .004))
    sprout = np.maximum(ramp(.53, .66, z), ramp(.10, .32, y) * ramp(.28, .40, z))
    scales = ramp(.21, .33, z) * ramp(-.36, -.18, y)
    leaves = leaf_colour * np.maximum(sprout, scales)
    bark = (1 - leaf_colour) * ramp(.585, .665, z) * ramp(-.04, -.16, y)
    claw = (1 - leaf_colour) * ramp(.06, .018, z)
    # The short rays find the seam at the base of a leaf or antler without
    # darkening an entire leg just because it sits under the belly.
    seam = np.clip(near * .98 + np.clip(-curvature * 2.4, 0., .42), 0., 1.)
    top = ramp(-.70, .85, up)
    cool = np.clip(.48 * ao + .42 * seam + .60 * (1. - top), 0., 1.)
    warm = top * (1. - ao) * (1. - seam)
    hue = (cool * (.64 + .36 * leaf_colour))[:, None]
    rgb = rgb * (1. - hue * [.52, .24, -.25])
    rgb += hue * green[:, None] * [.015, .015, .39]
    rgb += (hue ** 2) * [.013, .013, .037]
    rgb *= 1. + warm[:, None] * [.27, .075, -.11]
    # Grain follows the direction of the antlers. Keep it inside the wood,
    # and reserve the broad, soft colour changes for the scales and skin.
    grain = np.sin(430 * x + 73 * z + 3 * np.sin(38 * y + 32 * z))
    edge = np.clip(curvature * .68, -.10, .15)
    rgb *= (1 + edge + bark * (.078 * grain - .038))[:, None]
    rgb *= (1 - .40 * ao - .30 * seam)[:, None]
    # ORM R stores residual crevice occlusion, G stores the surface finish.
    # Nothing on the dragon is metallic. Only the open eye gets a gloss lobe.
    finish = .94 - .077 * leaves + bark * (.037 + .018 * grain) - .13 * claw
    surface = np.stack([1 - .40 * seam, finish, np.zeros_like(x)], axis=1)
    for x, y, z, angle in EYES:
        d = (pos - [x, y, z]) / [.043, .045, .038]
        blend = np.clip((1.15 - np.linalg.norm(d, axis=1)) * 5, 0, 1)[:, None]
        rgb = rgb * (1-blend) + blend * [.087, .152, .031]
    paint = np.zeros((SIZE, SIZE, 4), dtype='f')
    paint[:, :, 3] = 1
    paint[valid, :3] = rgb
    # Reduced triangles can span wider gaps than the old nine-pixel margin.
    # Extend each UV island up to its nearest neighbour without changing painted texels.
    padded = np.pad(valid, 1, mode="edge")
    interior = padded[:-2, 1:-1] & padded[2:, 1:-1] & padded[1:-1, :-2] & padded[1:-1, 2:]
    ys, xs = np.nonzero(valid & ~interior)
    border = KDTree(len(xs))
    for i, (x, y) in enumerate(zip(xs, ys)):
        border.insert((float(x), float(y), 0.), i)
    border.balance()
    empty_y, empty_x = np.nonzero(~valid)
    nearest = [border.find((float(x), float(y), 0.))[1] for x, y in zip(empty_x, empty_y)]
    paint[empty_y, empty_x] = paint[ys[nearest], xs[nearest]]
    orm = np.ones_like(paint)
    orm[valid, :3] = surface
    orm[empty_y, empty_x] = orm[ys[nearest], xs[nearest]]
    orm[:96, :192, :3] = [1., .94, 0.]
    # The shared atlas includes one painted iris and one closed eyelid.
    yy, xx = np.mgrid[0:96, 0:96]
    x, z = (xx - 47.5)/42., (yy - 47.5)/42.
    radius = np.hypot(x, z)
    eye = paint[:96, :96, :3]
    eye[:] = [.023, .009, .005]
    iris = radius < .79
    eye[iris] = ((.6 - .43*z[iris])[:,None] * [1., .44, .068])
    eye[radius < .48] = [.014, .006, .003]
    eye[(x+.21)**2+(z-.31)**2 < .172**2] = [1, .99, .94]
    eye[(x-.29)**2+(z+.22)**2 < .069**2] = [1, .91, .62]
    orm[:96, :96, 1] = .15
    lid = paint[:96, 96:192, :3]
    lid[:] = (1 + z[:, :, None]*.32) * [.091, .171, .033]
    lid[np.abs(z - .33*x*x + .18) < .075] = [.023, .012, .006]
    return paint, orm



def prepare(source):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source))
    high = next(o for o in bpy.context.scene.objects if o.type=='MESH')
    image = next(i for i in bpy.data.images if "basecolor" in i.name.lower())
    welded(high)
    low = simplify(high, "Wood_LOD0", 4040)
    unwrap(low)
    paint, orm = bake(high.data, low.data, image)
    bpy.data.objects.remove(high, do_unlink=True)
    return low, paint, orm


def texture(folder, name, pixels, colour):
    image = bpy.data.images.new(name, SIZE, SIZE, alpha=False)
    image.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'
    image.file_format = 'PNG'
    image.filepath_raw = str(folder / (name + ".png"))
    image.pixels.foreach_set(pixels.ravel())
    image.save()
    image.pack()
    return image


def painted(name, albedo, orm):
    mat = bpy.data.materials.new(name)
    tree = mat.node_tree
    shader = tree.nodes.get("Principled BSDF")
    colour = tree.nodes.new('ShaderNodeTexImage')
    colour.image = albedo
    colour.location = (-640, 320)
    packed = tree.nodes.new('ShaderNodeTexImage')
    packed.image = orm
    packed.location = (-640, 0)
    split = tree.nodes.new('ShaderNodeSeparateColor')
    split.location = (-270, 0)
    tree.links.new(colour.outputs["Color"], shader.inputs["Base Color"])
    tree.links.new(packed.outputs["Color"], split.inputs["Color"])
    # glTF packs AO, roughness and metallic into a single image.
    group = bpy.data.node_groups.get("glTF Material Output")
    if group is None:
        group = bpy.data.node_groups.new("glTF Material Output", "ShaderNodeTree")
        group.interface.new_socket(name="Occlusion", in_out="INPUT", socket_type="NodeSocketFloat")
    occlusion = tree.nodes.new("ShaderNodeGroup")
    occlusion.node_tree = group
    occlusion.location = (0, -420)
    tree.links.new(split.outputs["Red"], occlusion.inputs["Occlusion"])
    tree.links.new(split.outputs["Green"], shader.inputs["Roughness"])
    tree.links.new(split.outputs["Blue"], shader.inputs["Metallic"])
    return mat


def neutral(point):
    """Centre the hips and the forward-facing head independently, blend at the neck."""
    x, y, z = point
    neck = smooth(.32, .49, z) * smooth(-.02, -.16, y)
    side = (x + .29*y + .018) * (1-neck) + (.96*(x-.012) - .28*(y+.39))*neck
    along = (y - .16*x) * (1-neck) + (.28*(x-.012) + .96*(y+.39)-.39)*neck
    return Vector((side*2.08, along*2.08-.036, z*2.08))


# Blender coordinates. Match the forest hierarchy in tools/models/dragon_import.gd.
def rig():
    arm = bpy.data.armatures.new("Forest")
    obj = bpy.data.objects.new("Armature", arm)
    bpy.context.collection.objects.link(obj)
    active(obj)
    bpy.ops.object.mode_set(mode='EDIT')
    joints = {
        'root': (None, (0, 0, 0)),
        'pelvis': ('root', (0, .30, .52)),
        'chest': ('pelvis', (0, -.24, .55)),
        'neck_01': ('chest', (0, -.446, .68)),
        'head': ('neck_01', (0, -.605, .942)),
        'eyes': ('head', (0, -.724, 1.082)),
        'lids': ('head', (0, -.724, 1.082)),
        'horns': ('head', (0, -.57, 1.27)),
        'tail_01': ('pelvis', neutral((-.094, .284, .30))),
        'tail_02': ('tail_01', neutral((-.162, .37, .28))),
        'tail_03': ('tail_02', neutral((-.192, .414, .38))),
        'tail_04': ('tail_03', neutral((-.177, .405, .486))),
        'tip': ('tail_04', neutral((-.15, .40, .56))),
    }
    for side, sign in [('l', 1), ('r', -1)]:
        for front, parent, y in [('f', 'chest', FRONT_LEG_Y), ('h', 'pelvis', .35)]:
            base = 'leg_' + front + side
            joints[base+'_upper'] = (parent, (.24*sign, y, .44))
            joints[base+'_lower'] = (base+'_upper', (.29*sign, y+.04, .214))
    for name, (parent, at) in joints.items():
        bone = arm.edit_bones.new(name)
        bone.head = at
        bone.tail = bone.head + Vector((0, -.072, 0))
        if parent:
            bone.parent = arm.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    return obj


def sockets():
    for name, pos in {
        "mouth": neutral((-.015, -.493, .421)),
        "head_top": (0, -.696, 1.40),
        "chest": (0, -.635, .537),
        "hit": (0, -.22, .605),
        "tail_tip": neutral((-.194, .426, .746)),
        "ground": (0, 0, 0),
    }.items():
        marker = bpy.data.objects.new("sk_"+name, None)
        marker.location = pos
        marker.empty_display_size = .03
        bpy.context.collection.objects.link(marker)


def weights(x, y, z):
    # Blend across joint bands. The curled tail overlaps the back in side view.
    if y > .29 and z > .17:
        share = smooth(.29, .365, y) * smooth(.17, .234, z)
        if z > .4:
            share = smooth(.29, .35, y)
        t = max(0., min(4., (y-.293)*9 + max(0, z-.301)*10.9))
        keys = ['tail_01', 'tail_02', 'tail_03', 'tail_04', 'tip']
        k = min(3, int(t))
        return {'pelvis':1-share, keys[k]:share*(k+1-t), keys[k+1]:share*(t-k)}
    if y < -.065 and z > .355:
        head = smooth(.355, .458, z)
        horn = smooth(.625, .681, z)
        return {'neck_01':1-head, 'head':head*(1-horn), 'horns':horn}
    shoulder = smooth(.115, -.126, y)
    neck = shoulder * smooth(.228, .365, z) * smooth(-.065, -.174, y)
    # Keep the low belly on the trunk even below the knee (attack and stride).
    across = x + .29*y + .018
    foot = smooth(.082, .044, z)
    outer = smooth(.051, .113, abs(across))
    leg = max(foot, outer * smooth(.243, .081, z) * smooth(.015, .103, abs(y)))
    knee = smooth(.155, .067, z)
    side = 'l' if across > 0 else 'r'
    prefix = 'leg_' + ('h' if y > 0 else 'f') + side
    return {'pelvis': (1-leg)*(1-shoulder), 'chest': (1-leg)*(shoulder-neck),
            'neck_01': (1-leg)*neck, prefix+'_upper':leg*(1-knee), prefix+'_lower':leg*knee}


def bind(obj, armature, fixed=None, *, sole_height=.013):
    groups = {b.name: obj.vertex_groups.new(name=b.name) for b in armature.data.bones}
    obj.parent = armature
    obj.modifiers.new("Skin", "ARMATURE").object = armature
    for v in obj.data.vertices:
        share = {fixed: 1.} if fixed else weights(*v.co)
        total = sum(w for w in share.values() if w > .0001)
        for name, weight in share.items():
            if weight > .0001:
                groups[name].add([v.index], weight/total, 'REPLACE')
        v.co = neutral(v.co)
        if not fixed and v.co.z < sole_height:
            v.co.z = 0
            # A simplified heel behind the front hip swings below ground when the toes lift.
            if FRONT_LEG_Y < v.co.y < 0:
                v.co.y = FRONT_LEG_Y
    obj.data.update()


def eyes(level, armature, eye_material, lids):
    # Independent curved caps hide inside the face as the shared blink tracks scale them.
    count = (16, 10, 6)[level]
    rings = (3, 2, 1)[level]
    verts, uvs, faces = [], [], []
    for x, y, z, angle in EYES:
        normal = Vector((math.sin(angle), -math.cos(angle), 0))
        right = Vector((math.cos(angle), math.sin(angle), 0))
        centre = Vector((x,y,z))
        start = len(verts)
        for ring in range(rings+1):
            r = ring / rings
            for i in range(count if ring else 1):
                theta = math.tau*i/count
                u, v = r*math.cos(theta), r*math.sin(theta)
                bulge = (.015 if lids else .018) - (.028 if rings > 1 else .019)*r*r
                verts.append(centre + normal*bulge + right*(u*.044) + Vector((0,0,v*.040)))
                uvs.append(((48+96*int(lids)+42*u)/SIZE, (48+42*v)/SIZE))
                a = start+1+(ring-1)*count+i
                b = start+1+(ring-1)*count+(i+1)%count
                if ring==1:
                    faces.append((start,a,b))
                elif ring>1:
                    faces.extend([(a-count,a,b),(a-count,b,b-count)])
    name = ("Lids" if lids else "Eyes") + "_LOD" + str(level)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(eye_material)
    layer = mesh.uv_layers.new()
    for loop in mesh.loops:
        layer.data[loop.index].uv = uvs[loop.vertex_index]
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    obj = bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bind(obj, armature, "lids" if lids else "eyes")
    return obj


def finish(out, body, paint, orm):
    out.mkdir(parents=True, exist_ok=True)
    albedo = texture(out, "Wood_Albedo", paint, True)
    surface = texture(out, "Wood_ORM", orm, False)
    skin, hard, iris = [painted(n, albedo, surface) for n in ['WoodSkin','WoodHard','WoodEye']]
    armature = rig()
    sockets()
    bodies = [body, simplify(body, "Wood_LOD1", 1660), simplify(body, "Wood_LOD2", 416)]
    for level, obj in enumerate(bodies):
        obj.data.materials.clear()
        obj.data.materials.append(skin)
        obj.data.materials.append(hard)
        for face in obj.data.polygons:
            face.material_index = int(face.center.z > .642 and face.center.y < -.05)
        # As the mesh gets coarser, decimation raises the corners of each paw.
        # At LOD2 their heights are 20–59 mm. Leave the ankles and belly alone.
        bind(obj, armature, sole_height=(.013, .020, .060)[level])
        parts = [obj, eyes(level, armature, iris, False), eyes(level, armature, skin, True)]
        total = sum(len(part.data.polygons) for part in parts)
        print("LOD", level, total, "triangles")
        if not 0 < total <= (4500, 1800, 450)[level]:
            raise RuntimeError("LOD triangle budget exceeded")
    scene = bpy.context.scene
    scene.render.fps = 30
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.object.select_all(action='SELECT')
    target = str(out / 'DRG_001.glb')
    bpy.ops.export_scene.gltf(filepath=target, export_format='GLB', use_selection=True,
                              export_yup=True, export_animations=False, export_skins=True,
                              export_image_format='AUTO', export_apply=True)
    # Save a clean working scene. Lower levels and closed eyelids stay available for editing.
    for obj in bpy.context.scene.objects:
        if obj.name.endswith(('_LOD1','_LOD2')) or obj.name.startswith('Lids'):
            obj.hide_set(True)
            obj.hide_render = True
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'DRG_001.blend'))


def main():
    args = argparse.ArgumentParser()
    args.add_argument("source", type=Path)
    args.add_argument("out", type=Path)
    options = args.parse_args(sys.argv[sys.argv.index('--')+1:])
    if hashlib.sha256(options.source.read_bytes()).hexdigest() != SOURCE_SHA:
        args.error('This rig and paint layout are only for the original DRG_001_Wood_concept.glb')
    if not bpy.app.background:
        args.error("Run in a new Blender background process")
    finish(options.out.resolve(), *prepare(options.source.resolve()))


if __name__ == '__main__':
    main()
