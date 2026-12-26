"""Giảm lưới một công trình dựng bằng Meshy thành .glb cho game: lưới mới, một ảnh màu 1024 px đã vẽ sẵn bóng kẽ.

Cần Blender 5.3 (hoặc `pip install bpy`):
    python tools/art/prepare_building.py BLD_001 nguon.glb Client/art/buildings/BLD_001.glb [luoi-nhe.glb]
Có lưới nhẹ làm sẵn thì chỉ trải UV và vẽ ảnh màu lại lên lưới đó. Giảm lưới tự động hợp với khối lớn, dễ làm hỏng nhà có nhiều lá
và hàng rào nhỏ.
Sau đó: godot --headless --path Client -s res://tools/import_buildings.gd -- BLD_001
"""
import math
import sys

import bpy  # phải nạp trước bmesh khi chạy ngoài Blender
import bmesh
import numpy as np

# Cạnh đáy dài nhất (m) và số tam giác. Trần trong game là 3.000.
SIZES = {"BLD_001": (4.5, 3000), "BLD_002": (1.5, 2200), "BLD_011": (1.5, 2400), "BLD_012": (1.5, 2200), "BLD_017": (2.9, 2500)}
DEFAULT = (2.5, 2600)
# Vùng giữ nhiều tam giác hơn, theo x, y, z của Blender: sừng rồng trên mái hồi và ống khói, đồ nhỏ dễ vỡ.
KEEP = {"BLD_001": [((-0.3, 0.3), (-1.9, 1.9), (2.95, 9.0)), ((-1.5, -0.45), (-0.2, 0.9), (2.85, 9.0))],
        # Bàn ghế đá trước sân và hai chum cạnh cửa.
        "BLD_017": [((-9.0, 9.0), (-9.0, -0.687), (-1.0, 9.0)), ((-0.7, -0.38), (-0.57, -0.26), (-1.0, 0.4)), ((0.38, 0.7), (-0.57, -0.26), (-1.0, 0.4))]}
# Đồ bày ngoài tấm nền, về phía trước mức y này (Blender): không tính vào mép nền, để nguyên màu và hình.
OUTSIDE = {"BLD_017": -0.687}
# Cỡ ô (m) khi phải bọc lại lưới: bản gốc nhiều mảnh rời như chùm hoa thì giảm thẳng sẽ rách. 0 là không bọc.
VOXEL = 0.0
BAKE = 2048
PICTURE = 1024
SOFT_ANGLE = math.radians(38)
# Màu cỏ trong ảnh, để mép nền cát tan vào đảo.
GRASS = np.array([0x9A, 0xB4, 0x62], np.float32) / 255
FADE = 0.13  # phần của nửa cạnh đáy


def select(*objects):
    bpy.ops.object.select_all(action="DESELECT")
    for item in objects:
        item.select_set(True)
    bpy.context.view_layer.objects.active = objects[-1]


def points(mesh):
    out = np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.vertices.foreach_get("co", out)
    return out.reshape(-1, 3)


def load(path, side):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=path)
    bodies = [o for o in bpy.data.objects if o.type == "MESH"]
    select(*bodies)
    if len(bodies) > 1:
        bpy.ops.object.join()
    body = bpy.context.view_layer.objects.active
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    at = points(body.data)
    low, high = at.min(0), at.max(0)
    middle = (low + high) / 2
    middle[2] = low[2]
    at = (at - middle) * (side / max((high - low)[:2]))
    body.data.vertices.foreach_set("co", at.ravel())
    body.data.update()
    return body


def decimate(body, target, group=""):
    step = body.modifiers.new("less", "DECIMATE")
    step.ratio = min(1.0, target / sum(len(p.vertices) - 2 for p in body.data.polygons))
    step.use_collapse_triangulate = True
    if group:
        step.vertex_group = group
        step.vertex_group_factor = 1.0
    bpy.ops.object.modifier_apply(modifier="less")


def reduce(source, name, triangles):
    body = source.copy()
    body.data = source.data.copy()
    body.name = body.data.name = name
    bpy.context.collection.objects.link(body)
    select(body)
    body.data.materials.clear()
    while body.data.uv_layers:
        body.data.uv_layers.remove(body.data.uv_layers[0])
    shape = bmesh.new()
    shape.from_mesh(body.data)
    bmesh.ops.remove_doubles(shape, verts=shape.verts, dist=1e-5)
    shape.to_mesh(body.data)
    shape.free()
    if VOXEL:
        wrap = body.modifiers.new("wrap", "REMESH")
        wrap.mode = "VOXEL"
        wrap.voxel_size = VOXEL
        bpy.ops.object.modifier_apply(modifier="wrap")
    decimate(body, 60000)
    group = ""
    if name in KEEP:
        # Trọng số thấp thì bị giảm ít hơn.
        group = "less"
        at = points(body.data)
        kept = np.zeros(len(at), bool)
        for box in KEEP[name]:
            kept |= np.all([(at[:, i] >= box[i][0]) & (at[:, i] <= box[i][1]) for i in range(3)], axis=0)
        weights = body.vertex_groups.new(name=group)
        weights.add([int(i) for i in np.nonzero(~kept)[0]], 1.0, "REPLACE")
        weights.add([int(i) for i in np.nonzero(kept)[0]], 0.25, "REPLACE")
    decimate(body, triangles, group)
    if group:
        body.vertex_groups.clear()
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_smooth_by_angle(angle=SOFT_ANGLE)
    return body


def unwrap(body):
    select(body)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.003, area_weight=0.3, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, margin=0.004)
    bpy.ops.object.mode_set(mode="OBJECT")


def show_color(source):
    """Vật liệu của bản gốc chỉ còn phát ra màu, để bake không dính ánh sáng."""
    for skin in source.data.materials:
        tree = skin.node_tree
        base = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"]
        glow = tree.nodes.new("ShaderNodeEmission")
        if base.links:
            tree.links.new(base.links[0].from_socket, glow.inputs[0])
        else:
            glow.inputs[0].default_value = base.default_value
        tree.links.new(glow.outputs[0], next(n for n in tree.nodes if n.type == "OUTPUT_MATERIAL").inputs[0])


def bake(source, body, side):
    """Trả về màu và độ thoáng của từng điểm ảnh, đo trên bản gốc."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.world = scene.world or bpy.data.worlds.new("World")
    scene.world.light_settings.distance = side * 0.11
    skin = bpy.data.materials.new(body.name)
    skin.use_nodes = True
    body.data.materials.append(skin)
    slot = skin.node_tree.nodes.new("ShaderNodeTexImage")
    skin.node_tree.nodes.active = slot
    show_color(source)
    select(source, body)
    out = []
    for kind, samples in (("EMIT", 1), ("AO", 16)):
        slot.image = bpy.data.images.new(kind, BAKE, BAKE, alpha=True)
        slot.image.generated_color = (0, 0, 0, 0)
        scene.cycles.samples = samples
        bpy.ops.object.bake(type=kind, use_selected_to_active=True, cage_extrusion=side * 0.013, max_ray_distance=side * 0.031, margin=0, use_clear=False)
        pixels = np.empty(BAKE * BAKE * 4, np.float32)
        slot.image.pixels.foreach_get(pixels)
        out.append(pixels.reshape(BAKE, BAKE, 4))
    return out


def places(body):
    """Vị trí trong không gian của từng điểm ảnh; NaN ở chỗ không thuộc mặt nào."""
    at = points(body.data)
    out = np.full((BAKE, BAKE, 3), np.nan, np.float32)
    body.data.calc_loop_triangles()
    uv = body.data.uv_layers.active.data
    for face in body.data.loop_triangles:
        a, b, c = (np.array(uv[i].uv) * BAKE for i in face.loops)
        area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if abs(area) < 1e-9:
            continue
        low = np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 1
        high = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 2
        low, high = np.clip(low, 0, BAKE), np.clip(high, 0, BAKE)
        y, x = np.mgrid[low[1]:high[1], low[0]:high[0]]
        x, y = x + 0.5, y + 0.5
        v = ((x - a[0]) * (c[1] - a[1]) - (y - a[1]) * (c[0] - a[0])) / area
        w = ((b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])) / area
        inside = (v >= -0.02) & (w >= -0.02) & (v + w <= 1.02)
        p = [at[i] for i in face.vertices]
        spot = p[0] + v[..., None] * (p[1] - p[0]) + w[..., None] * (p[2] - p[0])
        out[low[1]:high[1], low[0]:high[0]][inside] = spot[inside]
    return out


def mend_eaves(color, spot):
    """Bản gốc của Nhà chính lem màu xương lên mép ngói mái dưới; trả lại màu ngói, chừa bốn góc và cổng."""
    x, y, z = spot[..., 0], spot[..., 1], spot[..., 2]
    r, g = color[..., 0], color[..., 1]
    pale = (r > g * 0.98) & (r > 0.42)
    level = (z > 1.4) & (z < 2.0) & (abs(abs(x) - abs(y)) > 0.45)
    wrong = pale & level & ((abs(x) > 1.55) | (y > 1.55))
    tile = np.array([0.13, 0.42, 0.40], np.float32)
    color[..., :3][wrong] = tile * (0.75 + 0.4 * r[wrong][:, None])


def melt_edge(color, spot, body):
    """Mép nền đất ngả dần sang màu cỏ, lượn nhẹ cho khỏi thẳng."""
    at = points(body.data)
    half = np.abs(at[:, :2]).max()
    edge = OUTSIDE.get(body.name, -np.inf)
    ground = at[(at[:, 2] < half * 0.09) & (at[:, 1] > edge)][:, :2]
    ring = np.array([ground[i] for i in hull(ground)])
    x, y, z = spot[..., 0], spot[..., 1], spot[..., 2]
    far = np.full(x.shape, np.inf, np.float32)
    for a, b in zip(ring, np.roll(ring, -1, 0)):
        along = (b - a) / max(np.hypot(*(b - a)), 1e-6)
        far = np.minimum(far, (y - a[1]) * along[0] - (x - a[0]) * along[1])
    u, v = x / half, y / half
    wave = np.sin(u * 7 + 2 * np.sin(v * 5)) + np.sin(v * 8 + 1.7 * np.sin(u * 6 + 1)) + 0.6 * np.sin(u * 19 + v * 13)
    fade = np.clip(1.3 - far / (half * FADE) + wave * 0.16, 0, 1)
    fade = fade * fade * (3 - 2 * fade)
    sand = (color[..., 0] > color[..., 2] * 1.12) & (color[..., 0] > 0.38)
    low = np.clip((half * 0.075 - z) / (half * 0.03), 0, 1)
    # Cạnh đứng của tấm nền luôn là màu cỏ, kể cả chỗ sẫm.
    rim = (far < half * 0.03) & (z < half * 0.05)
    amount = np.where(y > edge, np.where(rim, 1.0, fade * low * sand), 0.0)[..., None]
    color[..., :3] = np.where(np.isnan(amount), color[..., :3], color[..., :3] * (1 - amount) + GRASS * amount)


def hull(flat):
    """Đường bao lồi ngược chiều kim đồng hồ, trả về chỉ số điểm."""
    order = sorted(range(len(flat)), key=lambda i: (flat[i][0], flat[i][1]))
    out = []
    for side in (order, order[::-1]):
        part = []
        for i in side:
            while len(part) > 1 and np.linalg.det([flat[part[-1]] - flat[part[-2]], flat[i] - flat[part[-2]]]) <= 0:
                part.pop()
            part.append(i)
        out += part[:-1]
    return out


def spread(color, filled, steps=24):
    """Kéo màu ra ngoài mép từng mảnh UV để không lộ viền khi ảnh thu nhỏ."""
    weight = filled.astype(np.float32)
    color = color * weight[..., None]
    for _ in range(steps):
        total, count = np.zeros_like(color), np.zeros_like(weight)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                total += np.roll(color, (dy, dx), (0, 1))
                count += np.roll(weight, (dy, dx), (0, 1))
        fresh = (weight == 0) & (count > 0)
        color[fresh] = total[fresh] / count[fresh][:, None]
        weight[fresh] = 1
    color[weight == 0] = color[filled].mean(0)
    return color


def paint(body, color, open_air):
    filled = color[..., 3] > 0.5
    spot = places(body)
    if body.name == "BLD_001":
        mend_eaves(color, spot)
    air = np.where(open_air[..., 3] > 0.5, open_air[..., 0], 1.0)
    shade = 0.5 + 0.5 * np.clip(air, 0, 1) ** 0.8
    # Bóng ngả ấm: kênh đỏ sẫm chậm hơn kênh lam.
    color[..., :3] *= np.stack([shade ** 0.85, shade ** 0.95, shade], -1)
    melt_edge(color, spot, body)
    out = spread(np.clip(color[..., :3], 0, 1), filled)
    step = BAKE // PICTURE
    out = out.reshape(PICTURE, step, PICTURE, step, 3).mean((1, 3))
    picture = bpy.data.images.new("albedo", PICTURE, PICTURE, alpha=False)
    picture.pixels.foreach_set(np.concatenate([out, np.ones((PICTURE, PICTURE, 1))], -1).astype(np.float32).ravel())
    picture.pack()
    tree = body.data.materials[0].node_tree
    tree.nodes.clear()
    skin = tree.nodes.new("ShaderNodeBsdfPrincipled")
    skin.inputs["Roughness"].default_value = 0.96
    skin.inputs["Metallic"].default_value = 0.0
    slot = tree.nodes.new("ShaderNodeTexImage")
    slot.image = picture
    tree.links.new(slot.outputs[0], skin.inputs["Base Color"])
    tree.links.new(skin.outputs[0], tree.nodes.new("ShaderNodeOutputMaterial").inputs[0])


def export(body, path):
    select(body)
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", use_selection=True, export_yup=True, export_animations=False)
    print("%s: %d tam giác, %.2f × %.2f × %.2f m" % (body.name, sum(len(p.vertices) - 2 for p in body.data.polygons), *body.dimensions))


def fit(source, body):
    """Đặt lưới nhẹ khít lên bản gốc: chỉ dời và đổi cỡ."""
    from mathutils.bvhtree import BVHTree

    rough = source.copy()
    rough.data = source.data.copy()
    bpy.context.collection.objects.link(rough)
    select(rough)
    decimate(rough, 150000)
    tree = BVHTree.FromObject(rough, bpy.context.evaluated_depsgraph_get())
    at = points(body.data)
    for _ in range(25):
        near = np.array([tree.find_nearest(p)[0] for p in at.tolist()], np.float32)
        gap = np.linalg.norm(near - at, axis=1)
        good = gap <= np.quantile(gap, 0.8)
        a, b = at[good], near[good]
        size = ((a - a.mean(0)) * (b - b.mean(0))).sum() / ((a - a.mean(0)) ** 2).sum()
        at = (at - a.mean(0)) * size + b.mean(0)
    print("Lệch so với bản gốc: %.1f mm" % (np.median(gap) * 1000))
    body.data.vertices.foreach_set("co", at.ravel())
    body.data.update()
    bpy.data.objects.remove(rough)


def adopt(source, path, name):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    fresh = [o for o in bpy.data.objects if o not in before]
    body = next(o for o in fresh if o.type == "MESH")
    for item in fresh:
        if item != body:
            bpy.data.objects.remove(item)
    body.name = body.data.name = name
    select(body)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    body.data.materials.clear()
    while body.data.uv_layers:
        body.data.uv_layers.remove(body.data.uv_layers[0])
    shape = bmesh.new()
    shape.from_mesh(body.data)
    bmesh.ops.remove_doubles(shape, verts=shape.verts, dist=1e-5)
    shape.to_mesh(body.data)
    shape.free()
    fit(source, body)
    select(body)
    bpy.ops.object.shade_smooth_by_angle(angle=SOFT_ANGLE)
    return body


def lay_rim(body):
    """Mép tấm nền hạ sát đất và nhận sáng như mặt đất, để không thành vệt tối trên cỏ."""
    at = points(body.data)
    at[:, 2] -= at[:, 2].min()
    half = np.abs(at[:, :2]).max()
    ground = (at[:, 2] < half * 0.12) & (at[:, 1] > OUTSIDE.get(body.name, -np.inf))
    ring = at[ground][:, :2]
    ring = ring[hull(ring)]
    far = np.full(len(at), np.inf)
    for a, b in zip(ring, np.roll(ring, -1, 0)):
        along = (b - a) / max(np.hypot(*(b - a)), 1e-6)
        far = np.minimum(far, (at[:, 1] - a[1]) * along[0] - (at[:, 0] - a[0]) * along[1])
    # Mép dốc thoải xuống đất thay vì dựng đứng.
    at[ground & (far < half * 0.045), 2] = 0.004
    body.data.vertices.foreach_set("co", at.ravel())
    body.data.update()
    rim = ground & (far < half * 0.12)
    # Mặt úp xuống đất không ai thấy; hạ mép xong thì có mặt lật lên thành vệt tối.
    shape = bmesh.new()
    shape.from_mesh(body.data)
    shape.normal_update()
    bmesh.ops.delete(shape, geom=[f for f in shape.faces if f.normal.z < 0.05 and all(rim[v.index] for v in f.verts) or f.normal.z < -0.5 and all(v.co.z < half * 0.02 for v in f.verts)], context="FACES_ONLY")
    shape.to_mesh(body.data)
    shape.free()
    normals = [tuple(n.vector) for n in body.data.corner_normals]
    for face in body.data.polygons:
        if all(rim[i] for i in face.vertices):
            for corner in face.loop_indices:
                normals[corner] = (0.0, 0.0, 1.0)
    body.data.normals_split_custom_set(normals)


def finish(source, body, side, path):
    unwrap(body)
    color, open_air = bake(source, body, side)
    paint(body, color, open_air)
    lay_rim(body)
    export(body, path)


if __name__ == "__main__":
    given = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    name, origin, target = given[:3]
    size, count = SIZES.get(name, DEFAULT)
    high = load(origin, size)
    finish(high, adopt(high, given[3], name) if len(given) > 3 else reduce(high, name, count), size, target)
