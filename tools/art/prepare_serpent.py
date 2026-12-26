"""Đổi một Xà long có khung cổ và đuôi riêng (pelvis, neck_xx, tail_07..21) sang khung spine_xx của game.

    python3 tools/art/prepare_serpent.py <nguồn.glb> <Client/art/dragons/DRG_0xx.glb>

Lưới được chốt ở dáng cuộn nghỉ, khớp mới không xoay, trọng số của khớp thừa dồn vào khớp cha. Bỏ clip trong tệp
vì clip chung của họ viết cho khung của game. Chỉ cần numpy.
"""
import json
import struct
import sys

import numpy as np

# Khớp của game: khớp nguồn. Khớp nguồn không có ở đây thì dồn vào khớp cha gần nhất.
JOINTS = [
    ("spine_04", "pelvis"), ("spine_03", "neck_04"), ("spine_02", "neck_03"), ("spine_01", "neck_01"), ("head", "head"),
    ("spine_05", "tail_07"), ("spine_06", "tail_08"), ("spine_07", "tail_09"), ("spine_08", "tail_10"), ("spine_09", "tail_11"),
    ("spine_10", "tail_12"), ("spine_11", "tail_14"), ("spine_12", "tail_16"), ("spine_13", "tail_18"), ("spine_14", "tail_20"),
    ("tip", "tail_tip"),
]
PARENTS = {"spine_04": "root", "spine_03": "spine_04", "spine_02": "spine_03", "spine_01": "spine_02", "head": "spine_01", "spine_05": "spine_04", "tip": "spine_14"}
# Độ cao khớp gốc trong clip chung của họ (BASE_PLACES trong dragon_import.gd); để đúng số này thì game giữ nguyên cỡ.
BASE_HEIGHT = 0.21
KINDS = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDTHS = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


def read(path):
    data = open(path, "rb").read()
    size = struct.unpack("<I", data[12:16])[0]
    return json.loads(data[20:20 + size]), data[28 + size:]


def accessor(doc, blob, index):
    item = doc["accessors"][index]
    view = doc["bufferViews"][item["bufferView"]]
    kind, width = KINDS[item["componentType"]], WIDTHS[item["type"]]
    start = view.get("byteOffset", 0) + item.get("byteOffset", 0)
    step = view.get("byteStride", 0) or kind().itemsize * width
    rows = [np.frombuffer(blob, kind, width, start + i * step) for i in range(item["count"])] if step != kind().itemsize * width else None
    return np.array(rows) if rows else np.frombuffer(blob, kind, item["count"] * width, start).reshape(-1, width)


def matrix(node):
    x, y, z, w = node.get("rotation", (0, 0, 0, 1))
    turn = np.array([
        [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
        [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
        [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)],
    ])
    result = np.eye(4)
    result[:3, :3] = turn * np.array(node.get("scale", (1, 1, 1)))
    result[:3, 3] = node.get("translation", (0, 0, 0))
    return result


def main(source, target):
    doc, blob = read(source)
    nodes = doc["nodes"]
    above = {child: i for i, node in enumerate(nodes) for child in node.get("children", [])}

    def world(i):
        return world(above[i]) @ matrix(nodes[i]) if i in above else matrix(nodes[i])

    skin = doc["skins"][0]
    part = doc["meshes"][0]["primitives"][0]
    points, normals, uvs, weights, owners = (accessor(doc, blob, part["attributes"][n]) for n in ("POSITION", "NORMAL", "TEXCOORD_0", "WEIGHTS_0", "JOINTS_0"))
    faces = accessor(doc, blob, part["indices"]).reshape(-1)
    binds = accessor(doc, blob, skin["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1)
    moves = np.stack([world(joint) @ binds[i] for i, joint in enumerate(skin["joints"])])

    # Chốt lưới ở dáng nghỉ.
    weights = weights / weights.sum(axis=1, keepdims=True)
    blend = np.einsum("vk,vkij->vij", weights, moves[owners])
    points = np.einsum("vij,vj->vi", blend[:, :3, :3], points) + blend[:, :3, 3]
    normals = np.einsum("vij,vj->vi", blend[:, :3, :3], normals)
    normals /= np.linalg.norm(normals, axis=1, keepdims=True)

    # Dồn trọng số về khung của game.
    by_name = {nodes[joint]["name"]: joint for joint in skin["joints"]}
    slot = {by_name[old]: i for i, (_, old) in enumerate(JOINTS)}
    goal = []
    for joint in skin["joints"]:
        while joint not in slot:
            joint = above[joint]
        goal.append(slot[joint])
    full = np.zeros((len(points), len(JOINTS)))
    np.add.at(full, (np.arange(len(points))[:, None], np.array(goal)[owners]), weights)
    best = np.argsort(-full, axis=1)[:, :4]
    share = np.take_along_axis(full, best, 1)
    share /= share.sum(axis=1, keepdims=True)

    # Khớp gốc về giữa theo chiều ngang, bụng chạm đất.
    places = np.array([world(by_name[old])[:3, 3] for _, old in JOINTS])
    shift = np.array([-places[0, 0], -points[:, 1].min(), 0])
    points, places = points + shift, places + shift
    places[0, 1] = BASE_HEIGHT

    out, views, items = bytearray(), [], []

    def add(array, kind, shape, extra=None):
        while len(out) % 4:
            out.append(0)
        views.append({"buffer": 0, "byteOffset": len(out), "byteLength": array.nbytes})
        out.extend(array.tobytes())
        items.append({"bufferView": len(views) - 1, "componentType": kind, "count": len(array), "type": shape, **(extra or {})})
        return len(items) - 1

    spot = points.astype(np.float32)
    fields = {
        "POSITION": add(spot, 5126, "VEC3", {"min": spot.min(0).tolist(), "max": spot.max(0).tolist()}),
        "NORMAL": add(normals.astype(np.float32), 5126, "VEC3"),
        "TEXCOORD_0": add(uvs.astype(np.float32), 5126, "VEC2"),
        "JOINTS_0": add(best.astype(np.uint8), 5121, "VEC4"),
        "WEIGHTS_0": add(share.astype(np.float32), 5126, "VEC4"),
    }
    indices = add(faces.astype(np.uint32), 5125, "SCALAR")
    inverse = np.tile(np.eye(4, dtype=np.float32), (len(JOINTS), 1, 1))
    inverse[:, :3, 3] = -places
    inverse_at = add(inverse.transpose(0, 2, 1).copy(), 5126, "MAT4")

    title = target.rsplit("/", 1)[-1].removesuffix(".glb")
    names = [new for new, _ in JOINTS]
    made = [{"name": "root", "children": []}]
    for i, name in enumerate(names):
        parent = PARENTS.get(name, "spine_%02d" % (int(name[-2:]) - 1) if name.startswith("spine_") else "")
        up = 0 if parent == "root" else 1 + names.index(parent)
        made.append({"name": name, "translation": (places[i] - (places[up - 1] if up else 0)).tolist()})
        made[up].setdefault("children", []).append(i + 1)
    made.append({"name": title + "_LOD0", "mesh": 0, "skin": 0})

    images = []
    for i, picture in enumerate(doc["images"]):
        view = doc["bufferViews"][picture["bufferView"]]
        start = view.get("byteOffset", 0)
        while len(out) % 4:
            out.append(0)
        views.append({"buffer": 0, "byteOffset": len(out), "byteLength": view["byteLength"]})
        out.extend(blob[start:start + view["byteLength"]])
        images.append({**picture, "bufferView": len(views) - 1})
    while len(out) % 4:
        out.append(0)
    result = {
        "asset": {"version": "2.0", "generator": "prepare_serpent.py"},
        "scene": 0, "scenes": [{"nodes": [0, len(made) - 1]}], "nodes": made,
        "meshes": [{"name": title, "primitives": [{"attributes": fields, "indices": indices, "material": part["material"]}]}],
        "skins": [{"joints": list(range(1, len(names) + 1)), "inverseBindMatrices": inverse_at}],
        "materials": doc["materials"], "textures": doc["textures"], "images": images,
        "accessors": items, "bufferViews": views, "buffers": [{"byteLength": len(out)}],
    }
    if "samplers" in doc:
        result["samplers"] = doc["samplers"]
    head = json.dumps(result, separators=(",", ":")).encode()
    head += b" " * (-len(head) % 4)
    with open(target, "wb") as file:
        file.write(struct.pack("<4sII", b"glTF", 2, 28 + len(head) + len(out)))
        file.write(struct.pack("<I4s", len(head), b"JSON") + head + struct.pack("<I4s", len(out), b"BIN\0") + out)
    print("%s: %d tam giác, cao %.2f" % (title, len(faces) // 3, points[:, 1].max()))


main(*sys.argv[1:3])
