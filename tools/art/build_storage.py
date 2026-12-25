"""Dựng Kho (BLD_008) và Kho tinh thể (BLD_011) theo ảnh mẫu của chủ dự án, vì hai nhà này chưa có bản Meshy.

    python tools/art/build_storage.py BLD_008 Client/art/buildings/BLD_008.glb
Mỗi nhà được dựng hai bản trong một lượt: bản chi tiết (từng viên ngói, tấm ván) để lấy màu và bóng kẽ, bản nhẹ để vào game.
Có tệp Meshy thì dùng prepare_building.py thay cho tệp này.
"""
import math
import os
import random
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prepare_building as prepare

STONE = (0.53, 0.55, 0.58)
WOOD = (0.50, 0.29, 0.15)
PLANK = (0.76, 0.52, 0.28)
IRON = (0.30, 0.21, 0.19)
STEEL = (0.33, 0.34, 0.37)
CREAM = (0.90, 0.83, 0.68)
PLASTER = (0.90, 0.81, 0.62)
SAND = (0.88, 0.73, 0.51)
CLOTH = (0.94, 0.88, 0.74)
SACK = (0.80, 0.65, 0.42)
TILE = (0.29, 0.47, 0.72)
CRYSTAL = (0.55, 0.78, 0.90)
DARK = (0.20, 0.13, 0.09)

HIGH, LOW, BOTH = 1, 2, 3


def turn(axis, degrees):
    a = math.radians(degrees)
    c, s = math.cos(a), math.sin(a)
    i, j = [(1, 2), (2, 0), (0, 1)][axis]
    out = np.eye(3)
    out[i, i] = out[j, j] = c
    out[i, j], out[j, i] = -s, s
    return out


class Kit:
    """Gom mảnh vào hai lưới. Mỗi mảnh nhớ màu và tọa độ riêng để vẽ vân gỗ, vân đá."""

    def __init__(self):
        self.bags = {HIGH: ([], [], [], []), LOW: ([], [], [], [])}
        self.count = {HIGH: 0, LOW: 0}
        self.random = random.Random(8)

    def add(self, points, faces, color, where=BOTH, grain=0, vary=0.05):
        points = np.asarray(points, float)
        shift = np.array([self.random.uniform(-40, 40) for _ in range(3)])
        light = 1 + self.random.uniform(-vary, vary)
        tone = [min(1.0, c * light) for c in color]
        # Trục 0 của tọa độ vân luôn chạy dọc thớ.
        local = np.roll(points - points.mean(0), -grain, axis=1) + shift
        for level in (HIGH, LOW):
            if where & level:
                bag = self.bags[level]
                bag[0].extend(points.tolist())
                bag[1].extend([[i + self.count[level] for i in f] for f in faces])
                bag[2].extend([tone] * len(points))
                bag[3].extend(local.tolist())
                self.count[level] += len(points)

    def box(self, middle, size, color, where=BOTH, spin=None, grain=None, taper=1.0, **more):
        size = np.asarray(size, float)
        corners = np.array([(x, y, z) for z in (-0.5, 0.5) for y in (-0.5, 0.5) for x in (-0.5, 0.5)]) * size
        corners[4:, :2] *= taper
        if grain is None:
            grain = int(np.argmax(size))
        if spin is not None:
            corners = corners @ np.asarray(spin).T
        self.add(corners + middle, [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (1, 3, 7, 5), (3, 2, 6, 7), (2, 0, 4, 6)], color, where, grain, **more)

    def beam(self, a, b, wide, tall, color, where=BOTH, **more):
        a, b = np.asarray(a, float), np.asarray(b, float)
        way = (b - a) / np.linalg.norm(b - a)
        side = np.cross((0, 0, 1), way) if abs(way[2]) < 0.95 else np.array((1.0, 0, 0))
        side /= np.linalg.norm(side)
        self.box((a + b) / 2, (np.linalg.norm(b - a), wide, tall), color, where, spin=np.stack([way, side, np.cross(way, side)], 1), grain=0, **more)

    def lathe(self, middle, rings, sides, color, where=BOTH, start=0.0, axis=2, **more):
        """Khối tròn xoay: rings là danh sách (bán kính, cao)."""
        points, faces = [], []
        for radius, height in rings:
            for i in range(sides):
                a = start + 2 * math.pi * i / sides
                points.append((radius * math.cos(a), radius * math.sin(a), height))
        for r in range(len(rings) - 1):
            for i in range(sides):
                j = (i + 1) % sides
                faces.append((r * sides + i, r * sides + j, (r + 1) * sides + j, (r + 1) * sides + i))
        faces.append(tuple(range(sides))[::-1])
        faces.append(tuple((len(rings) - 1) * sides + i for i in range(sides)))
        points = np.roll(np.array(points), axis + 1, axis=1) if axis != 2 else np.array(points)
        self.add(points + middle, faces, color, where, axis, **more)

    def sweep(self, path, sections, color, where=BOTH, **more):
        """Kéo mặt cắt dọc đường: sections[i] là danh sách điểm 3D của mặt cắt thứ i."""
        n = len(sections[0])
        points = [p for section in sections for p in section]
        faces = [tuple(range(n))[::-1], tuple((len(sections) - 1) * n + i for i in range(n))]
        for s in range(len(sections) - 1):
            for i in range(n):
                j = (i + 1) % n
                faces.append((s * n + i, s * n + j, (s + 1) * n + j, (s + 1) * n + i))
        self.add(points, faces, color, where, path, **more)

    def stones(self, a, b, out, height, rows, wide, depth):
        """Tường đá xếp so le từ a tới b, mặt ngoài hướng out. Bản nhẹ chỉ là một khối."""
        a, b, out = (np.asarray(v, float) for v in (a, b, out))
        length = np.linalg.norm(b - a)
        way = (b - a) / length
        spin = np.stack([way, -out, np.array((0, 0, 1.0))], 1)
        self.box((a + b) / 2 + (0, 0, height / 2) + out * depth * 0.35, (length, depth, height), STONE, LOW, spin=spin)
        tall = height / rows
        for row in range(rows):
            at = -wide * 0.5 * (row % 2)
            while at < length - 0.01:
                size = wide * self.random.uniform(0.8, 1.25)
                low, high = max(at, 0), min(at + size, length)
                if high - low > 0.02:
                    middle = a + way * (low + high) / 2 + out * (depth * 0.35 + self.random.uniform(-0.004, 0.006))
                    self.box(middle + (0, 0, tall * (row + 0.5)), (high - low - 0.008, depth, tall - 0.007), STONE, HIGH, spin=spin, vary=0.11)
                at += size
        self.box((a + b) / 2 + (0, 0, height / 2), (length, depth * 0.8, height * 0.96), tuple(c * 0.55 for c in STONE), HIGH, spin=spin)

    def ground(self, half_x, half_y):
        """Nền cát mép lượn, dốc thoải ra đất."""
        n = 24
        points, faces = [(0, 0, 0.045)], []
        for reach, height in ((0.86, 0.045), (1.0, 0.0)):
            for i in range(n):
                a = 2 * math.pi * i / n
                c, s = math.cos(a), math.sin(a)
                far = reach * (abs(c) ** 7 + abs(s) ** 7) ** (-1 / 7) * (1 + 0.02 * math.sin(a * 5) + 0.015 * math.cos(a * 9))
                points.append((c * far * half_x, s * far * half_y, height))
        for i in range(n):
            j = (i + 1) % n
            faces.append((0, 1 + i, 1 + j))
            faces.append((1 + i, 1 + n + i, 1 + n + j, 1 + j))
        self.add(points, faces, SAND, vary=0)
        for _ in range(14):
            x, y = self.random.uniform(-0.85, 0.85) * half_x, self.random.uniform(-0.85, 0.85) * half_y
            r = self.random.uniform(0.012, 0.03)
            self.lathe((x, y, 0.04), [(r, 0), (r * 0.7, r * 0.6)], 7, tuple(c * 0.86 for c in SAND), HIGH)

    def mesh(self, level, name):
        points, faces, colors, grains = self.bags[level]
        out = bpy.data.meshes.new(name)
        out.from_pydata(points, [], faces)
        body = bpy.data.objects.new(name, out)
        bpy.context.collection.objects.link(body)
        for title, values in (("tone", colors), ("grain", grains)):
            layer = out.attributes.new(title, "FLOAT_VECTOR", "POINT")
            layer.data.foreach_set("vector", np.array(values, np.float32).ravel())
        prepare.select(body)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        return body


def brush():
    """Màu vẽ tay: loang nhẹ, thớ dọc, cạnh sáng hơn mặt."""
    skin = bpy.data.materials.new("brush")
    skin.use_nodes = True
    tree = skin.node_tree
    make, link = tree.nodes.new, tree.links.new
    tone, grain = make("ShaderNodeAttribute"), make("ShaderNodeAttribute")
    tone.attribute_name, grain.attribute_name = "tone", "grain"
    stretch = make("ShaderNodeVectorMath")
    stretch.operation = "MULTIPLY"
    stretch.inputs[1].default_value = (2.2, 15, 15)
    link(grain.outputs["Vector"], stretch.inputs[0])

    def noise(source, size, detail):
        node = make("ShaderNodeTexNoise")
        node.inputs["Scale"].default_value = size
        node.inputs["Detail"].default_value = detail
        link(source, node.inputs["Vector"])
        return node.outputs[0]

    def math_node(kind, a, b, c=None):
        node = make("ShaderNodeMath")
        node.operation = kind
        for slot, value in enumerate((a, b, c)):
            if value is None:
                continue
            if isinstance(value, (int, float)):
                node.inputs[slot].default_value = value
            else:
                link(value, node.inputs[slot])
        return node.outputs[0]

    streak = math_node("MULTIPLY_ADD", noise(stretch.outputs[0], 1.6, 3), 0.34, 0.83)
    cloud = math_node("MULTIPLY_ADD", noise(grain.outputs["Vector"], 4.5, 2), 0.36, 0.82)
    soft, plain, dot = make("ShaderNodeBevel"), make("ShaderNodeNewGeometry"), make("ShaderNodeVectorMath")
    soft.samples = 8
    soft.inputs["Radius"].default_value = 0.014
    dot.operation = "DOT_PRODUCT"
    link(soft.outputs[0], dot.inputs[0])
    link(plain.outputs["True Normal"], dot.inputs[1])
    edge = math_node("MULTIPLY", math_node("SUBTRACT", 1.0, dot.outputs["Value"]), 1.0)
    lift = math_node("MULTIPLY_ADD", edge, 0.9, 1.0)
    light = math_node("MULTIPLY", math_node("MULTIPLY", streak, cloud), lift)
    scale = make("ShaderNodeVectorMath")
    scale.operation = "SCALE"
    # Màu ghi theo sRGB; ShaderNodeGamma đưa về tuyến tính.
    gamma = make("ShaderNodeGamma")
    gamma.inputs[1].default_value = 2.2
    link(tone.outputs["Vector"], scale.inputs[0])
    link(light, scale.inputs["Scale"])
    link(scale.outputs[0], gamma.inputs[0])
    link(gamma.outputs[0], next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"])
    return skin


def arc(radius, tall, steps, start=0.0, stop=180.0):
    return [(radius * math.cos(math.radians(start + (stop - start) * i / steps)), tall * math.sin(math.radians(start + (stop - start) * i / steps))) for i in range(steps + 1)]


# ── Kho ─────────────────────────────────────────────────────────────────────

def warehouse(kit):
    long, front, back, floor, top = 0.98, -0.42, 0.78, 0.24, 0.86
    mid, reach = (front + back) / 2, (back - front) / 2
    kit.ground(1.25, 1.12)
    # Móng đá và tường trát.
    kit.stones((-long, front, 0.03), (long, front, 0.03), (0, -1, 0), floor, 2, 0.2, 0.09)
    kit.stones((-long, back, 0.03), (-long, front, 0.03), (-1, 0, 0), floor, 2, 0.2, 0.09)
    kit.stones((long, front, 0.03), (long, back, 0.03), (1, 0, 0), floor, 2, 0.2, 0.09)
    kit.stones((long, back, 0.03), (-long, back, 0.03), (0, 1, 0), floor, 2, 0.2, 0.09)
    kit.box((0, mid, (0.1 + top) / 2), (long * 2, reach * 2, top - 0.1), PLASTER, vary=0)
    for x in (-long, long):
        for y in (front, back):
            kit.box((x, y, 0.16), (0.2, 0.2, 0.3), STONE, taper=0.9)
            kit.box((x, y, 0.57), (0.12, 0.12, 0.58), WOOD)
        kit.box((x, mid, top - 0.02), (0.11, reach * 2, 0.11), WOOD)
        kit.box((x, mid, 0.55), (0.09, 0.09, 0.6), WOOD, HIGH if x > 0 else HIGH)
        for side in (-1, 1):
            kit.beam((x, mid + side * (reach - 0.05), 0.6), (x, mid + side * (reach - 0.26), 0.82), 0.07, 0.07, WOOD, HIGH)
    for y in (front, back):
        kit.box((0, y, top - 0.02), (long * 2 + 0.1, 0.12, 0.12), WOOD)
        kit.box((0, y, 0.56), (0.1, 0.1, 0.56), WOOD)
        for x in (-long, long):
            kit.beam((x - math.copysign(0.05, x), y, 0.6), (x - math.copysign(0.27, x), y, 0.82), 0.07, 0.07, WOOD, HIGH)
    # Mái vòm ván gỗ, nóc chạy theo X.
    wide, tall = reach + 0.05, 0.62
    steps = 12
    curve = arc(wide, tall, steps)
    kit.sweep(0, [[(x, mid - c, top + s) for c, s in curve] for x in (-long, long)], PLANK, LOW, vary=0)
    kit.sweep(0, [[(x, mid - c * 0.965, top + s * 0.965) for c, s in curve] for x in (-long, long)], tuple(c * 0.42 for c in PLANK), HIGH)
    for i in range(steps):
        a, b = np.array(curve[i]), np.array(curve[i + 1])
        way = (b - a) / np.linalg.norm(b - a)
        out = np.array((way[1], -way[0]))
        at = -long + (0.32 if i % 2 else 0.0)
        cuts = [-long] + [x for x in np.arange(at, long, 0.64) if -long + 0.05 < x < long - 0.05] + [long]
        for low, high in zip(cuts, cuts[1:]):
            lift = kit.random.uniform(-0.003, 0.006)
            pair = [a + way * 0.007 + out * lift, b - way * 0.007 + out * lift]
            deep = [p - out * 0.035 for p in pair]
            section = [pair[0], pair[1], deep[1], deep[0]]
            kit.sweep(0, [[(x, mid - c, top + s) for c, s in section] for x in (low + 0.004, high - 0.004)], PLANK, HIGH, vary=0.09)

    def hoop(x, thick, inner, outer, color, count=10, where=BOTH):
        inside, outside = arc(wide + inner, tall + inner, count), arc(wide + outer, tall + outer, count)
        sections = []
        for (c0, s0), (c1, s1) in zip(inside, outside):
            sections.append([(x - thick / 2, mid - c0, top + s0), (x + thick / 2, mid - c0, top + s0), (x + thick / 2, mid - c1, top + s1), (x - thick / 2, mid - c1, top + s1)])
        kit.sweep(1, sections, color, where)

    for x in (-0.52, 0.0, 0.52):
        hoop(x, 0.085, -0.02, 0.03, IRON)
        for degrees in (14, 38, 64, 90, 116, 142, 166):
            c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
            kit.lathe((x, mid - c * (wide + 0.028), top + s * (tall + 0.028)), [(0.021, -0.012), (0.017, 0.012), (0.006, 0.018)], 8, tuple(v * 1.25 for v in IRON), HIGH)
    for side in (-1, 1):
        x = side * (long + 0.03)
        hoop(x, 0.13, -0.07, 0.065, CREAM, 12, LOW)
        # Đá viền cắt thành từng đoạn.
        for part in range(7):
            begin, end = 180 * part / 7 + 0.7, 180 * (part + 1) / 7 - 0.7
            inside, outside = arc(wide - 0.07, tall - 0.07, 4, begin, end), arc(wide + 0.065, tall + 0.065, 4, begin, end)
            kit.sweep(1, [[(x - 0.065, mid - c0, top + s0), (x + 0.065, mid - c0, top + s0), (x + 0.065, mid - c1, top + s1), (x - 0.065, mid - c1, top + s1)] for (c0, s0), (c1, s1) in zip(inside, outside)], CREAM, HIGH)
        for y in (mid - wide - 0.0, mid + wide + 0.0):
            kit.box((x, y, top - 0.02), (0.17, 0.17, 0.13), CREAM)
        # Đầu hồi: vữa, vòng gỗ và nan quạt.
        x = side * (long - 0.02)
        kit.sweep(0, [[(x + d, mid - c * 0.95, top + s * 0.95) for c, s in curve] for d in (-0.02, 0.02)], PLASTER, vary=0)
        for degrees in (45, 90, 135):
            c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
            kit.beam((x + side * 0.025, mid - c * 0.12, top + 0.03), (x + side * 0.025, mid - c * wide * 0.88, top + s * tall * 0.88), 0.07, 0.035, WOOD, HIGH)
        inside, outside = arc(wide - 0.14, tall - 0.14, 14), arc(wide - 0.06, tall - 0.06, 14)
        kit.sweep(1, [[(x + side * 0.02, mid - c0, top + s0), (x + side * 0.055, mid - c0, top + s0), (x + side * 0.055, mid - c1, top + s1), (x + side * 0.02, mid - c1, top + s1)] for (c0, s0), (c1, s1) in zip(inside, outside)], WOOD, HIGH)
    # Cửa chớp ở đầu hồi trái và phải.
    for side in (-1, 1):
        x = side * (long + 0.012)
        shape = [(-0.1, 0.0), (0.1, 0.0), (0.1, 0.17)] + [(c, 0.17 + s) for c, s in arc(0.1, 0.09, 6)[1:-1]] + [(-0.1, 0.17)]
        for grow, thick, color, where in ((1.35, 0.03, WOOD, BOTH), (1.0, 0.036, DARK, HIGH)):
            kit.sweep(0, [[(x - side * 0.01 + side * d, mid + p * grow, 0.36 + (q - 0.12) * grow + 0.12) for p, q in shape] for d in (0, thick)], color, where)
        for i in range(6):
            kit.box((x + side * 0.022, mid, 0.385 + i * 0.036), (0.022, 0.19 if i < 5 else 0.14, 0.024), tuple(v * 1.2 for v in WOOD), HIGH, spin=turn(1, side * 25))
        kit.box((x + side * 0.02, mid, 0.325), (0.07, 0.32, 0.045), WOOD)
    # Cửa đôi vòm đá ở mặt trước bên phải.
    door = 0.5
    kit.sweep(1, [[(door + c, y, z) for c, z in [(0.23, 0.05), (0.23, 0.44)] + [(c, 0.44 + s) for c, s in arc(0.23, 0.23, 8)[1:-1]] + [(-0.23, 0.44), (-0.23, 0.05)]] for y in (front, front - 0.035)], WOOD, vary=0)
    for i in range(8):
        x = -0.2 + i * 0.0573
        kit.box((door + x, front - 0.036, 0.05 + (0.38 + math.sqrt(max(0, 0.053 - x * x))) / 2), (0.05, 0.02, 0.38 + math.sqrt(max(0, 0.053 - x * x))), (0.60, 0.35, 0.19), HIGH, vary=0.1)
    kit.box((door, front - 0.044, 0.34), (0.008, 0.012, 0.6), DARK, HIGH)
    for side in (-1, 1):
        for z in (0.2, 0.46):
            kit.box((door + side * 0.13, front - 0.05, z), (0.17, 0.014, 0.034), STEEL, HIGH)
        kit.lathe((door + side * 0.045, front - 0.055, 0.32), [(0.03, -0.008), (0.03, 0.008)], 12, STEEL, HIGH, axis=1)
        kit.lathe((door + side * 0.045, front - 0.06, 0.32), [(0.016, -0.008), (0.016, 0.008)], 12, WOOD, HIGH, axis=1)
        kit.box((door + side * 0.275, front - 0.03, 0.24), (0.1, 0.13, 0.42), STONE, LOW)
        for i in range(3):
            kit.box((door + side * 0.275, front - 0.03, 0.1 + i * 0.14), (0.1 + 0.012 * (i % 2), 0.13, 0.13), STONE, HIGH, vary=0.1)
    inside, outside = arc(0.225, 0.225, 8), arc(0.33, 0.33, 8)
    kit.sweep(0, [[(door + c0, front + 0.02, 0.44 + s0), (door + c0, front - 0.09, 0.44 + s0), (door + c1, front - 0.09, 0.44 + s1), (door + c1, front + 0.02, 0.44 + s1)] for (c0, s0), (c1, s1) in zip(inside, outside)], STONE, LOW)
    for part in range(7):
        begin, end = 180 * part / 7 + 1.4, 180 * (part + 1) / 7 - 1.4
        kit.sweep(0, [[(door + c0, front + 0.02, 0.44 + s0), (door + c0, front - 0.09, 0.44 + s0), (door + c1, front - 0.09, 0.44 + s1), (door + c1, front + 0.02, 0.44 + s1)] for (c0, s0), (c1, s1) in zip(arc(0.225, 0.225, 2, begin, end), arc(0.33, 0.33, 2, begin, end))], STONE, HIGH, vary=0.1)
    # Sân lát đá trước nhà.
    kit.box((0, -0.67, 0.045), (1.96, 0.42, 0.07), STONE, LOW)
    kit.box((0, -0.67, 0.04), (1.94, 0.40, 0.06), tuple(c * 0.6 for c in STONE), HIGH)
    for row in range(3):
        x = -0.98 - 0.09 * (row % 2)
        while x < 0.97:
            size = kit.random.uniform(0.15, 0.25)
            low, high = max(x, -0.98), min(x + size, 0.98)
            if high - low > 0.03:
                kit.box(((low + high) / 2, -0.53 - row * 0.14, 0.045), (high - low - 0.01, 0.13, 0.07 + kit.random.uniform(0, 0.008)), STONE, HIGH, vary=0.1)
            x += size
    # Mái bạt trên hai cột, dưới là hàng hóa.
    for x in (-0.72, -0.05):
        kit.box((x, -0.8, 0.33), (0.055, 0.055, 0.56), WOOD)
        kit.box((x, -0.8, 0.6), (0.085, 0.085, 0.06), WOOD)
    rows = []
    for j in range(4):
        y = -0.45 - 0.13 * j
        rows.append([(-0.77 + 0.77 * i / 4, y, 0.75 - 0.055 * j - 0.045 * math.sin(math.pi * i / 4) * (0.5 + j / 3) - 0.02 * math.sin(math.pi * j / 3)) for i in range(5)])
    kit.sweep(0, [row + [(x, y, z - 0.02) for x, y, z in row[::-1]] for row in rows], CLOTH)
    for x, y, z, size, spin in ((-0.63, -0.6, 0.185, 0.21, 6), (-0.6, -0.59, 0.385, 0.18, -10), (-0.42, -0.56, 0.165, 0.17, 14)):
        around = turn(2, spin)
        kit.box((x, y, z), (size, size, size), PLANK, LOW, spin=around)
        kit.box((x, y, z), (size * 0.93,) * 3, tuple(c * 0.75 for c in PLANK), HIGH, spin=around)
        for a in (-1, 1):
            for b in (-1, 1):
                for axis in range(3):
                    at, bar = np.zeros(3), np.full(3, size * 0.16)
                    at[(axis + 1) % 3], at[(axis + 2) % 3], bar[axis] = a * size * 0.44, b * size * 0.44, size * 1.01
                    kit.box(around @ at + (x, y, z), bar, PLANK, HIGH, spin=around)
        for face in (0, 1):
            across = around @ turn(2, -90 * face)
            kit.box(across @ np.array((0, -size * 0.475, 0)) + (x, y, z), (size * 1.1, size * 0.05, size * 0.15), PLANK, HIGH, spin=across @ turn(1, 45), grain=0)
    barrel = [(0.075, 0.0), (0.098, 0.09), (0.098, 0.15), (0.075, 0.24)]
    kit.lathe((-0.2, -0.6, 0.08), barrel, 9, (0.58, 0.35, 0.18))
    for ring in (0.03, 0.09, 0.15, 0.21):
        r = np.interp(ring, [z for _, z in barrel], [r for r, _ in barrel]) + 0.004
        kit.lathe((-0.2, -0.6, 0.08), [(r, ring - 0.011), (r, ring + 0.011)], 18, STEEL, HIGH)
    for x, y, r in ((-0.44, -0.74, 0.07), (-0.31, -0.76, 0.062)):
        kit.lathe((x, y, 0.08), [(r * 0.8, 0), (r * 1.1, r * 0.6), (r * 0.8, r * 1.5), (r * 0.3, r * 1.8), (r * 0.55, r * 2.15)], 8, SACK)
        kit.lathe((x, y, 0.08 + r * 1.74), [(r * 0.38, 0), (r * 0.38, r * 0.16)], 10, WOOD, HIGH)


# ── Kho tinh thể ────────────────────────────────────────────────────────────

def vault(kit):
    kit.ground(0.77, 0.77)
    half = math.pi / 8

    def corner(i, radius, z):
        a = half + i * math.pi / 4
        return np.array((radius * math.cos(a), radius * math.sin(a), z))

    base, rail, eave = 0.52, 0.28, 0.98
    kit.lathe((0, 0, 0.03), [(base * 0.99, 0), (base * 0.97, 0.08)], 8, tuple(c * 0.92 for c in STONE), start=half)
    front = 5  # mặt có cửa, hướng −Y
    for i in range(8):
        a, b = corner(i, base, 0.03), corner(i + 1, base, 0.03)
        middle = (a + b) / 2
        out = middle * (1, 1, 0) / np.linalg.norm(middle[:2])
        post = corner(i, base - 0.02, 0)
        tilt = turn(2, 22.5 + 45 * i)
        kit.box(post + (0, 0, 0.13), (0.13, 0.13, 0.22), STONE, spin=tilt, taper=0.82)
        kit.box(post + (0, 0, 0.62), (0.062, 0.062, 0.78), WOOD, spin=tilt)
        high_a, high_b = corner(i, base - 0.02, eave - 0.03), corner(i + 1, base - 0.02, eave - 0.03)
        kit.beam(high_a, high_b, 0.05, 0.055, WOOD)
        # Dải nan mắt cáo dưới mái.
        low_a, low_b = high_a - (0, 0, 0.13), high_b - (0, 0, 0.13)
        kit.beam(low_a, low_b, 0.045, 0.04, WOOD, HIGH)
        kit.beam((high_a + low_a) / 2, (high_b + low_b) / 2, 0.035, 0.15, WOOD, LOW)
        kit.beam((high_a + low_a) / 2 - out * 0.012, (high_b + low_b) / 2 - out * 0.012, 0.01, 0.13, tuple(c * 0.55 for c in WOOD), HIGH)
        for k in range(5):
            for lean in (-1, 1):
                at = low_a + (low_b - low_a) * (k + 0.5) / 5
                step = (low_b - low_a) / 10 * lean
                kit.beam(at - step + (0, 0, 0.015), at + step + (0, 0, 0.115), 0.022, 0.018, tuple(min(1, c * 1.25) for c in WOOD), HIGH)
        if i == front:
            for step in range(2):
                kit.box(middle + out * (0.03 + 0.085 * step) + (0, 0, 0.06 - 0.03 * step), (0.26, 0.1, 0.12 - 0.06 * step), STONE, spin=turn(2, 0))
            continue
        kit.stones(a, b, out, rail - 0.05, 3, 0.13, 0.08)
        kit.beam(corner(i, base - 0.01, rail), corner(i + 1, base - 0.01, rail), 0.075, 0.04, WOOD)
    # Bệ đá và cụm tinh thể.
    kit.lathe((0, 0, 0.1), [(0.17, 0), (0.17, 0.05), (0.13, 0.08), (0.13, 0.15), (0.18, 0.18), (0.18, 0.22)], 10, STONE)
    for x, y, lean_x, lean_y, r, tall in ((0, 0, 0, 0, 0.13, 0.5), (-0.14, -0.1, -16, 12, 0.062, 0.26), (0.14, -0.09, 16, 11, 0.058, 0.23), (0.05, 0.14, 5, -12, 0.055, 0.26)):
        shape = [(r * 0.75, 0), (r, tall * 0.25), (r * 0.95, tall * 0.68), (0.002, tall)]
        points = np.array([(q * math.cos(k * math.pi / 3), q * math.sin(k * math.pi / 3), z) for q, z in shape for k in range(6)]) @ (turn(1, lean_x) @ turn(0, lean_y)).T
        faces = [(s * 6 + k, s * 6 + (k + 1) % 6, s * 6 + 6 + (k + 1) % 6, s * 6 + 6 + k) for s in range(3) for k in range(6)]
        for face in faces:
            kit.add(points[list(face)] + (x, y, 0.31), [(0, 1, 2, 3)], CRYSTAL, vary=0.13)
    # Mái tám mặt lõm nhẹ, ngói men xanh, gờ đá trắng.
    profile = [(0.70, eave - 0.05), (0.52, eave + 0.09), (0.335, eave + 0.26), (0.135, eave + 0.52)]
    smooth = lambda t: (np.interp(t, (0, 1, 2, 3), [p[0] for p in profile]), np.interp(t, (0, 1, 2, 3), [p[1] for p in profile]))
    for i in range(8):
        points = [corner(i + k, r, z) for r, z in profile for k in (0, 1)]
        kit.add(points, [(2 * s, 2 * s + 1, 2 * s + 3, 2 * s + 2) for s in range(3)], TILE, LOW, vary=0)
        under = [p - (0, 0, 0.045) for p in points]
        kit.add(under, [(2 * s, 2 * s + 1, 2 * s + 3, 2 * s + 2) for s in range(3)], tuple(c * 0.4 for c in TILE), HIGH)
        kit.add([points[0], points[1], points[1] * (0.93, 0.93, 1) - (0, 0, 0.05), points[0] * (0.93, 0.93, 1) - (0, 0, 0.05)], [(0, 1, 2, 3)], WOOD)
        rows = 8
        for row in range(rows):
            (r0, z0), (r1, z1) = smooth(3 * row / rows), smooth(3 * (row + 1.18) / rows)
            a0, b0, a1, b1 = corner(i, r0, z0), corner(i + 1, r0, z0), corner(i, r1, z1), corner(i + 1, r1, z1)
            count = max(2, round(np.linalg.norm(b0 - a0) / 0.088))
            normal = np.cross(b0 - a0, a1 - a0)
            normal /= np.linalg.norm(normal)
            normal *= math.copysign(1, normal[2])
            for k in range(count):
                section = lambda p, q, lift: [p + (q - p) * (k + 0.03 + 0.94 * u / 6) / count + normal * (lift + 0.013 * math.sin(math.pi * u / 6)) for u in range(7)]
                low, high = section(a0, b0, 0.006), section(a1, b1, -0.006)
                low += [p - normal * 0.02 for p in low[::-1]]
                high += [p - normal * 0.02 for p in high[::-1]]
                kit.sweep(1, [low, high], TILE, HIGH, vary=0.1)
        # Gờ mái, đuôi vểnh.
        spine = [corner(i, r, z) for r, z in [(0.76, eave + 0.035), (0.70, eave - 0.03)] + profile[1:]]
        side = np.array((-math.sin(half + i * math.pi / 4), math.cos(half + i * math.pi / 4), 0))
        sections = [[p - side * w, p + side * w, p + side * w * 0.8 + (0, 0, h), p - side * w * 0.8 + (0, 0, h)] for p, w, h in zip(spine, (0.018, 0.034, 0.03, 0.026, 0.022), (0.03, 0.055, 0.04, 0.036, 0.034))]
        kit.sweep(0, sections, CREAM, LOW)
        for s in range(4):
            pieces = 1 if s == 0 else 2
            for k in range(pieces):
                ends = [[np.array(p) + (np.array(q) - np.array(p)) * t for p, q in zip(sections[s], sections[s + 1])] for t in ((k + 0.03) / pieces, (k + 0.97) / pieces)]
                kit.sweep(0, ends, CREAM, HIGH, vary=0.06)
    top = eave + 0.5
    kit.lathe((0, 0, top), [(0.17, 0), (0.165, 0.055), (0.115, 0.06), (0.105, 0.115), (0.06, 0.12)], 8, CREAM, start=half)
    kit.lathe((0, 0, top + 0.16), [(0.025, -0.05), (0.055, -0.025), (0.062, 0.005), (0.045, 0.04), (0.012, 0.058)], 10, CREAM)


if __name__ == "__main__":
    given = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    name, target = given[:2]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    parts = Kit()
    {"BLD_008": warehouse, "BLD_011": vault}[name](parts)
    fine = parts.mesh(HIGH, "fine")
    fine.data.materials.append(brush())
    light = parts.mesh(LOW, name)
    prepare.select(light)
    bpy.ops.object.shade_smooth_by_angle(angle=prepare.SOFT_ANGLE)
    print("Bản nhẹ %d tam giác" % sum(len(p.vertices) - 2 for p in light.data.polygons))
    if len(given) > 2:
        bpy.ops.wm.save_as_mainfile(filepath=given[2])
    prepare.finish(fine, light, prepare.SIZES.get(name, prepare.DEFAULT)[0], target)
