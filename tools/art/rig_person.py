"""Gắn bảy xương của PersonModel vào một người đã giảm lưới bằng prepare_prop.py.

    python tools/art/prepare_prop.py PER_01 nguon.glb /tmp/PER_01.glb
    python tools/art/rig_person.py PER_01 /tmp/PER_01.glb Client/art/people/PER_01.glb
    godot --headless --path Client -s res://tools/import_people.gd -- PER_01
Bản gốc đứng dang tay chữ A, mặt về -Y của Blender. Tay được hạ xuống sát thân hơn vì các clip trong game tính từ dáng buông tay.
"""
import math
import sys

import bpy
import numpy as np

BONES = ["hips", "chest", "head", "arm_l", "arm_r", "leg_l", "leg_r"]
PARENTS = [-1, 0, 1, 1, 1, 0, 0]
HIPS, CHEST, HEAD, ARM_L, ARM_R, LEG_L, LEG_R = range(7)
# Vai (x, z) và gấu váy, tạp dề hoặc áo dài; dưới gấu là chân trần hoặc quần. 0 là mặc quần.
SHAPES = {
    "PER_01": ((0.20, 0.87), 0.30),
    "PER_02": ((0.20, 0.88), 0.0),
    "PER_03": ((0.20, 0.87), 0.0),
    "PER_04": ((0.20, 0.87), 0.22),
    "PER_05": ((0.25, 0.86), 0.29),
    "PER_06": ((0.20, 0.87), 0.20),
    "PER_07": ((0.22, 0.86), 0.33),
}
# Tóc buộc hai bên thõng xuống ngang vai, râu dài quá cổ, áo choàng phủ ngoài chân.
PIGTAILS = ("PER_01", "PER_04")
BEARD = "PER_05"
CAPE = "PER_07"
NECK = 1.0
WAIST = 0.46
LEG = 0.1
SPREAD = math.radians(45)  # tay chữ A lệch khỏi phương thẳng đứng
LOWER = math.radians(27)
SWAY = 0.55  # váy đi theo chân chừng này


def ramp(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def weigh(name, at):
    """Trọng số từng đỉnh theo bảy xương, mỗi hàng cộng lại bằng 1."""
    x, y, z = at.T
    (out, up), hem = SHAPES[name]
    left = np.zeros((len(at), 7), np.float32)
    head = ramp(NECK - 0.03, NECK + 0.03, z)
    if name in PIGTAILS:
        head = np.maximum(head, (abs(x) > 0.22) * ramp(0.88, 0.9, z))
    if name == BEARD:
        head = np.maximum(head, (y < -0.1) * (abs(x) < 0.22) * ramp(0.88, 0.92, z))
    along = (abs(x) - out) * math.sin(SPREAD) + (up - z) * math.cos(SPREAD)
    above = (abs(x) - out) * math.cos(SPREAD) - (up - z) * math.sin(SPREAD)
    arm = ramp(-0.03, 0.09, along) * ramp(-0.13, -0.07, above + 0.2 * np.maximum(along, 0)) * (1 - head)
    if name == CAPE:
        arm = arm * ramp(0.36, 0.5, z)  # vạt áo choàng dưới bàn tay buông theo người, không theo tay
    if hem:
        bare = z < hem - 0.015
        leg = np.where(bare, 1.0, SWAY * ramp(WAIST + 0.05, hem, z))
        side = np.where(bare, x > 0, ramp(-0.15, 0.15, x))
    else:
        leg = ramp(WAIST, WAIST - 0.12, z)
        side = ramp(-0.02, 0.02, x)
    chest = ramp(WAIST, WAIST + 0.14, z)
    if name == CAPE:
        cloak = (abs(x) > 0.3) & (z > 0.12) | ((abs(x) > 0.21) | (y > 0.11)) & (z > 0.24)
        leg, chest = np.where(cloak, 0.0, leg), np.where(cloak, 1.0, chest)
    leg = leg * (1 - arm) * (1 - head)
    trunk = np.clip(1 - head - arm - leg, 0, 1)
    left[:, HEAD] = head
    left[:, ARM_L], left[:, ARM_R] = arm * (x > 0), arm * (x <= 0)
    left[:, LEG_L], left[:, LEG_R] = leg * side, leg * (1 - side)
    left[:, CHEST], left[:, HIPS] = trunk * chest, trunk * (1 - chest)
    return left / left.sum(1, keepdims=True)


def lower_arms(at, weights, shoulder):
    for bone, sign in ((ARM_L, 1), (ARM_R, -1)):
        joint = np.array([shoulder[0] * sign, 0, shoulder[1]])
        turn = LOWER * sign
        spin = np.array([[math.cos(turn), 0, -math.sin(turn)], [0, 1, 0], [math.sin(turn), 0, math.cos(turn)]])
        spin = spin.T
        at += weights[:, bone, None] * ((at - joint) @ spin.T + joint - at)


if __name__ == "__main__":
    name, origin, target = sys.argv[1:4]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=origin)
    body = next(o for o in bpy.data.objects if o.type == "MESH")
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    at = np.empty(len(body.data.vertices) * 3, np.float32)
    body.data.vertices.foreach_get("co", at)
    at = at.reshape(-1, 3)
    weights = weigh(name, at)
    shoulder = SHAPES[name][0]
    joints = [(0, WAIST), (0, 0.5), (0, NECK), shoulder, (-shoulder[0], shoulder[1]), (LEG, 0.42), (-LEG, 0.42)]
    lower_arms(at, weights, shoulder)
    body.data.vertices.foreach_set("co", at.ravel())
    body.data.update()
    for i, bone in enumerate(BONES):
        group = body.vertex_groups.new(name=bone)
        for vertex in np.nonzero(weights[:, i] > 0.004)[0]:
            group.add([int(vertex)], float(weights[vertex, i]), "REPLACE")
    frame = bpy.data.objects.new("Rig", bpy.data.armatures.new("Rig"))
    bpy.context.collection.objects.link(frame)
    bpy.context.view_layer.objects.active = frame
    bpy.ops.object.mode_set(mode="EDIT")
    made = []
    for i, (x, z) in enumerate(joints):
        bone = frame.data.edit_bones.new(BONES[i])
        bone.head, bone.tail = (x, 0, z), (x, 0, z + 0.1)
        bone.parent = made[PARENTS[i]] if PARENTS[i] >= 0 else None
        made.append(bone)
    bpy.ops.object.mode_set(mode="OBJECT")
    body.parent = frame
    body.modifiers.new("Rig", "ARMATURE").object = frame
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.gltf(filepath=target, export_format="GLB", use_selection=True, export_yup=True, export_animations=False)
    print("%s: %d đỉnh" % (name, len(at)))
