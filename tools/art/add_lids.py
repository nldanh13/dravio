"""Thêm xương mắt, xương mí và lưới mí cho rồng .glb chưa có (DRG_016, 017), để chúng chớp mắt như các loài khác.

Xương mới không giữ đỉnh nào của thân, nên dáng và clip cũ không đổi. Thân bớt vài chục tam giác nhỏ nhất để
cả con vẫn dưới mức cho phép. Chạy trước fit_lids.py (đặt mí đúng chỗ) và paint_eyes.py.
Chạy: python tools/art/add_lids.py DRG_016 DRG_017
"""
import json
import math
import struct
import sys

import numpy as np

import fit_lids
from fit_lids import DRAGONS, EYES, KINDS, TILE, TILES, WIDTH
from paint_eyes import add

LIMIT = 4500
# Mí: vòng ngoài và vòng trong của mỗi đĩa; mắt sẽ thêm sau.
SIDES, RINGS, EYE_FACES = 14, (0.55, 1.0), 84


def add_lids(name: str) -> None:
    path = DRAGONS / (name + ".glb")
    raw = path.read_bytes()
    size = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + size])
    data = bytearray(raw[28 + size:])
    titles = [node["name"] for node in doc["nodes"]]
    if "lids" in titles:
        print(name, "đã có mí, bỏ qua")
        return

    def read(index: int) -> np.ndarray:
        item = doc["accessors"][index]
        start = doc["bufferViews"][item["bufferView"]].get("byteOffset", 0) + item.get("byteOffset", 0)
        return np.frombuffer(bytes(data), KINDS[item["componentType"]], item["count"] * WIDTH[item["type"]], start).reshape(-1, WIDTH[item["type"]])

    skin = doc["skins"][0]
    item = doc["accessors"][skin["inverseBindMatrices"]]
    start = doc["bufferViews"][item["bufferView"]].get("byteOffset", 0) + item.get("byteOffset", 0)
    binds = np.frombuffer(bytes(data), np.float32, item["count"] * 16, start).reshape(-1, 4, 4)
    head = titles.index("head")
    rest = np.linalg.inv(binds[skin["joints"].index(head)].T)
    eyes = EYES[name[-3:]]
    middle = np.mean([eye[:3] for eye in eyes], axis=0) - (0, 0, 0.08)
    local = np.linalg.inv(rest) @ np.append(middle, 1)
    bind = np.eye(4, dtype=np.float32)
    bind[:3, 3] = -(rest[:3, :3].T @ middle)
    bind[:3, :3] = rest[:3, :3].T
    for title in ("eyes", "lids"):
        doc["nodes"].append({"name": title, "translation": [float(value) for value in local[:3]]})
        doc["nodes"][head].setdefault("children", []).append(len(doc["nodes"]) - 1)
        skin["joints"].append(len(doc["nodes"]) - 1)
    fresh = np.concatenate([binds, np.stack([bind.T, bind.T])]).astype(np.float32)
    skin["inverseBindMatrices"] = add(doc, data, fresh.reshape(-1, 16), "MAT4", 34962)
    del doc["bufferViews"][-1]["target"]

    body = next(node for node in doc["nodes"] if "mesh" in node)
    part = doc["meshes"][body["mesh"]]["primitives"][0]
    corners = read(part["indices"]).reshape(-1, 3).astype(int)
    lids = 2 * SIDES * (2 * len(RINGS) - 1)
    thin(doc, data, part, read(part["attributes"]["POSITION"]), corners, len(corners) + lids + EYE_FACES - LIMIT)

    paint = doc["materials"][0]
    doc["materials"].append(json.loads(json.dumps(paint)) | {"name": "Eye"})
    tile = TILES.get(name[-3:], TILE)
    points, places, faces = [], [], []
    for eye in eyes:
        first = len(points)
        for ring in (0.0,) + RINGS:
            for k in range(SIDES if ring else 1):
                angle = 2 * math.pi * k / SIDES
                # fit_lids dời từng đỉnh vào chỗ; ở đây chỉ cần đứng đúng bên trái hay phải.
                points.append(eye[:3])
                places.append(((tile[0] + ring * math.cos(angle) * tile[2]) / 1024, (tile[1] - ring * math.sin(angle) * tile[2]) / 1024))
        for k in range(SIDES):
            after = (k + 1) % SIDES
            inner, outer = first + 1, first + 1 + SIDES
            faces += [(first, inner + k, inner + after), (inner + k, outer + k, outer + after), (inner + k, outer + after, inner + after)]
    joints = np.zeros((len(points), 4), np.uint8)
    joints[:, 0] = len(skin["joints"]) - 1
    weights = np.zeros((len(points), 4), np.float32)
    weights[:, 0] = 1
    spots = np.array(points, np.float32)
    doc["meshes"].append({"name": "Lids_LOD0", "primitives": [{"attributes": {
        "POSITION": add(doc, data, spots, "VEC3", 34962),
        "NORMAL": add(doc, data, np.tile(np.array((0, 0, 1), np.float32), (len(points), 1)), "VEC3", 34962),
        "TEXCOORD_0": add(doc, data, np.array(places, np.float32), "VEC2", 34962),
        "JOINTS_0": add(doc, data, joints, "VEC4", 34962),
        "WEIGHTS_0": add(doc, data, weights, "VEC4", 34962),
    }, "indices": add(doc, data, np.array(faces, np.uint16).reshape(-1), "SCALAR", 34963), "material": 0}]})
    doc["nodes"].append({"name": "Lids_LOD0", "mesh": len(doc["meshes"]) - 1, "skin": 0})
    doc["scenes"][0]["nodes"].append(len(doc["nodes"]) - 1)
    fit_lids.write(path, doc, data, {})
    print(name, "đã thêm xương mắt, xương mí và", lids, "tam giác mí")


def thin(doc, data: bytearray, part, spots, corners, spare: int) -> None:
    """Gộp các cạnh ngắn nhất ở giữa mảnh UV cho tới khi bớt đủ tam giác."""
    if spare <= 0:
        return
    before = len(corners)
    _, same, shared = np.unique(spots.round(5), axis=0, return_inverse=True, return_counts=True)
    split = shared[same.reshape(-1)] > 1
    edges = np.unique(np.sort(np.concatenate([corners[:, [0, 1]], corners[:, [1, 2]], corners[:, [2, 0]]]), axis=1), axis=0)
    edges = edges[np.argsort(np.linalg.norm(spots[edges[:, 0]] - spots[edges[:, 1]], axis=1))]
    touched = set()
    for keep, drop in edges.tolist():
        if split[drop]:
            keep, drop = drop, keep
        near = corners[(corners == drop).any(1)]
        if split[drop] or touched & set(near.reshape(-1).tolist()):
            continue
        moved = np.where(near == drop, keep, near)
        moved = moved[(moved[:, 0] != moved[:, 1]) & (moved[:, 1] != moved[:, 2]) & (moved[:, 0] != moved[:, 2])]
        old = np.cross(spots[near[:, 1]] - spots[near[:, 0]], spots[near[:, 2]] - spots[near[:, 0]]).sum(0)
        new = np.cross(spots[moved[:, 1]] - spots[moved[:, 0]], spots[moved[:, 2]] - spots[moved[:, 0]])
        if len(moved) != len(near) - 2 or (new @ old <= 0).any():
            continue
        corners = np.concatenate([corners[~(corners == drop).any(1)], moved])
        touched |= set(near.reshape(-1).tolist())
        if before - len(corners) >= spare:
            break
    assert before - len(corners) >= spare, "Không bớt đủ tam giác"
    # Tam giác bỏ đi thành ba góc trùng nhau thì vẫn bị đếm, nên ghi danh sách mới.
    part["indices"] = add(doc, data, corners.astype(np.uint16).reshape(-1), "SCALAR", 34963)


if __name__ == "__main__":
    for dragon in sys.argv[1:] or ("DRG_016", "DRG_017"):
        add_lids(dragon)
