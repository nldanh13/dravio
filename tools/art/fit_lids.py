"""Đặt lại mí mắt của rồng nhập từ .glb: áp sát da đúng chỗ con mắt đã vẽ, và lấy màu da quanh mắt.

Chỉ dời các đỉnh của Lids_LOD0..2 và tô lại ô mí trong ảnh màu; thân, xương và clip giữ nguyên.
Chạy: python tools/art/fit_lids.py DRG_028 [DRG_029 ...], bỏ trống là làm mọi loài trong EYES.
"""
import io
import json
import math
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image

DRAGONS = Path(__file__).resolve().parents[2] / "Client/art/dragons"
KINDS = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
# Ô mí trong ảnh màu 1024: tâm và bán kính (điểm ảnh) của đĩa mà UV của mí trỏ vào.
TILE = (144, 976, 42)
# Loài mà chỗ ấy đã có da thì đặt ô mí ở chỗ trống khác.
TILES = {"016": (473, 80, 42)}
# Mỗi mắt: tâm trên da (x, y, z), hướng nhìn (độ, quanh trục đứng), nửa rộng, nửa cao, độ nghiêng (độ, theo chiều kim đồng hồ).
EYES = {
    "002": [(-0.163, 1.019, 1.003, -4.0, 0.083, 0.058, -2), (0.143, 1.011, 0.863, 54.5, 0.083, 0.058, 5)],
    "003": [(-0.11, 1.172, 0.773, -51.1, 0.063, 0.047, 20), (0.108, 1.172, 0.869, 7.4, 0.063, 0.047, -12)],
    "004": [(-0.135, 1.067, 0.81, -51.4, 0.077, 0.061, 5), (0.147, 1.079, 0.931, 7.1, 0.077, 0.061, -5)],
    "005": [(-0.13, 1.089, 0.885, -46.8, 0.066, 0.044, 8), (0.123, 1.086, 0.977, 11.7, 0.066, 0.044, -5)],
    "006": [(-0.124, 1.052, 0.756, -53.2, 0.075, 0.058, 15), (0.123, 1.055, 0.868, 5.3, 0.075, 0.058, -12)],
    "007": [(-0.121, 1.093, 0.794, -53.6, 0.073, 0.06, 5), (0.134, 1.095, 0.909, 4.9, 0.073, 0.06, -5)],
    "008": [(-0.114, 1.136, 0.826, -44.2, 0.07, 0.051, 15), (0.114, 1.136, 0.888, 14.3, 0.07, 0.051, -15)],
    "009": [(-0.118, 1.057, 0.802, -50.8, 0.068, 0.052, 18), (0.114, 1.058, 0.899, 7.7, 0.068, 0.052, -15)],
    "010": [(-0.11, 1.047, 0.808, -54.5, 0.067, 0.051, 15), (0.118, 1.047, 0.908, 4.0, 0.067, 0.051, -15)],
    "011": [(-0.142, 1.023, 0.914, -26.9, 0.06, 0.045, 8), (0.121, 1.027, 0.975, 31.6, 0.06, 0.045, -10)],
    "012": [(-0.107, 0.967, 0.929, -47.7, 0.054, 0.043, 10), (0.168, 0.97, 0.975, 10.8, 0.054, 0.043, -10)],
    "013": [(-0.12, 0.851, 0.866, -31.3, 0.055, 0.036, 12), (0.096, 0.858, 0.92, 27.2, 0.055, 0.036, -10)],
    "014": [(-0.163, 1.023, 0.935, -29.2, 0.053, 0.039, 8), (0.155, 1.022, 0.935, 29.2, 0.053, 0.039, -8)],
    "015": [(-0.151, 1.019, 0.855, -29.2, 0.058, 0.038, 8), (0.149, 1.02, 0.859, 29.2, 0.058, 0.038, -8)],
    "016": [(-0.184, 1.189, 1.173, -51.4, 0.082, 0.08, 0), (0.121, 1.189, 1.176, 51.4, 0.082, 0.08, 0)],
    "017": [(-0.189, 1.13, 1.134, -56.0, 0.07, 0.054, 14), (0.089, 1.13, 1.133, 56.0, 0.07, 0.054, -14)],
    "018": [(-0.265, 1.027, 1.03, -32.0, 0.074, 0.061, 8), (0.075, 1.029, 1.035, 28.0, 0.074, 0.061, -8)],
    "019": [(-0.19, 1.142, 1.12, -32.0, 0.062, 0.053, 10), (0.085, 1.136, 0.956, 28.0, 0.062, 0.053, -12)],
    "020": [(-0.268, 1.082, 0.979, -30.0, 0.076, 0.049, 20), (0.046, 1.082, 0.981, 30.0, 0.076, 0.049, -22)],
    "021": [(-0.074, 1.147, 0.643, -37.6, 0.049, 0.042, 10), (0.087, 1.15, 0.645, 20.9, 0.049, 0.042, -10)],
    "022": [(-0.098, 1.217, 0.382, -38.0, 0.056, 0.045, 15), (0.114, 1.219, 0.366, 38.0, 0.056, 0.045, -12)],
    "023": [(-0.078, 0.979, 0.255, -29.2, 0.053, 0.036, 10), (0.078, 0.98, 0.243, 29.2, 0.053, 0.036, -12)],
    "024": [(-0.094, 1.141, 0.42, -29.2, 0.059, 0.049, 10), (0.086, 1.141, 0.416, 29.2, 0.059, 0.049, -8)],
    "025": [(-0.083, 1.037, 0.281, -29.2, 0.054, 0.041, 10), (0.082, 1.046, 0.28, 29.2, 0.054, 0.041, -8)],
    "026": [(-0.09, 1.129, 0.733, -75.1, 0.068, 0.059, 5), (0.1, 1.128, 0.92, -16.6, 0.068, 0.059, -5)],
    "027": [(-0.172, 1.209, 0.773, -36.5, 0.073, 0.066, 0), (0.14, 1.197, 0.914, 22.0, 0.073, 0.066, -5)],
    "028": [(-0.153, 1.134, 0.689, -29.6, 0.063, 0.059, 0), (0.131, 1.128, 0.842, 28.9, 0.063, 0.059, -5)],
    "029": [(-0.157, 1.221, 0.807, -37.3, 0.066, 0.056, 0), (0.151, 1.213, 0.964, 21.2, 0.066, 0.056, 0)],
    "030": [(-0.159, 1.16, 0.791, -32.2, 0.078, 0.055, 18), (0.152, 1.128, 0.91, 26.3, 0.078, 0.055, -8)],
}
# Mí nổi khỏi da chừng này ở viền và ở giữa.
EDGE, MIDDLE = 0.004, 0.012
GRID = 96


def fit(name: str) -> None:
    path = DRAGONS / (name + ".glb")
    raw = path.read_bytes()
    size = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + size])
    data = bytearray(raw[28 + size:])

    def read(index: int) -> np.ndarray:
        item = doc["accessors"][index]
        view = doc["bufferViews"][item["bufferView"]]
        wide = WIDTH[item["type"]]
        assert view.get("byteStride", wide * KINDS[item["componentType"]]().nbytes) == wide * KINDS[item["componentType"]]().nbytes
        return np.frombuffer(data, KINDS[item["componentType"]], item["count"] * wide, view.get("byteOffset", 0) + item.get("byteOffset", 0)).reshape(-1, wide)

    paint_index = next(m for m in doc["materials"] if m["name"].startswith("Paint"))["pbrMetallicRoughness"]["baseColorTexture"]["index"]
    picture = doc["images"][doc["textures"][paint_index]["source"]]
    view = doc["bufferViews"][picture["bufferView"]]
    start = view.get("byteOffset", 0)
    image = Image.open(io.BytesIO(bytes(data[start:start + view["byteLength"]])))
    paint = np.array(image)
    tile = TILES.get(name[-3:], TILE)
    around = []
    moved = []
    for level in range(3):
        if not any(node["name"] == "Lids_LOD%d" % level for node in doc["nodes"]):
            continue
        spots, uv, corners = body(doc, read, level)
        lids = next(node for node in doc["nodes"] if node["name"] == "Lids_LOD%d" % level)
        part = doc["meshes"][lids["mesh"]]["primitives"][0]
        old = read(part["attributes"]["POSITION"]).copy()
        disc = (read(part["attributes"]["TEXCOORD_0"]) * paint.shape[0] - tile[:2]) / (tile[2], -tile[2])
        middle = old[:, 0].mean()
        fresh, normals = old.copy(), read(part["attributes"]["NORMAL"]).copy()
        # Đĩa ít cạnh thì cạnh lõm vào trong ê-líp, nên nới ra cho phủ hết mắt.
        sides = np.unique(np.round(np.degrees(np.arctan2(*disc[np.hypot(*disc.T) > 0.9].T)))).size
        spread = 1.02 / math.cos(math.pi / max(sides, 5))
        for left in (True, False):
            x, y, z, facing, wide, tall, tilt = EYES[name[-3:]][0 if left else 1]
            turn, lean = math.radians(facing), math.radians(-tilt)
            front = np.array([math.sin(turn), 0, math.cos(turn)])
            right, up = np.array([front[2], 0, -front[0]]), np.array([0.0, 1, 0])
            reach = max(wide, tall) * 1.5
            depth, hit, share = seen_from(spots, corners, np.array([x, y, z]), right, up, front, reach)
            mine = np.nonzero((old[:, 0] < middle) == left)[0]
            u, v = (disc[mine] * (wide * spread, tall * spread)).T
            across, above = u * math.cos(lean) - v * math.sin(lean), u * math.sin(lean) + v * math.cos(lean)
            column = np.clip(((across / reach + 1) * GRID / 2).astype(int), 0, GRID - 1)
            row = np.clip(((1 - above / reach) * GRID / 2).astype(int), 0, GRID - 1)
            high = np.array([crown(depth, r, c) for r, c in zip(row, column)])
            rim = np.clip(np.hypot(*disc[mine].T), 0, 1)
            high += EDGE + (MIDDLE - EDGE) * (1 - rim ** 2)
            fresh[mine] = np.array([x, y, z]) + np.outer(across, right) + np.outer(above, up) + np.outer(high, front)
            bend = front + np.outer(u / wide * 0.35, right) + np.outer(v / tall * 0.35, up)
            normals[mine] = bend / np.linalg.norm(bend, axis=1, keepdims=True)
            if level == 0:
                rows, columns = np.mgrid[0:GRID, 0:GRID]
                a, b = ((columns + 0.5) * 2 / GRID - 1) * reach, (1 - (rows + 0.5) * 2 / GRID) * reach
                ring = np.hypot((a * math.cos(lean) + b * math.sin(lean)) / wide, (b * math.cos(lean) - a * math.sin(lean)) / tall)
                near = (ring > 1.1) & (ring < 1.45) & (hit >= 0)
                place = np.clip(((uv[corners[hit[near]]] * share[near][:, :, None]).sum(1) * paint.shape[0]).astype(int), 0, paint.shape[0] - 1)
                around.append(paint[place[:, 1], place[:, 0], :3])
        moved.append((part, fresh, normals))
    for part, fresh, normals in moved:
        read(part["attributes"]["POSITION"])[:] = fresh
        read(part["attributes"]["NORMAL"])[:] = normals
        item = doc["accessors"][part["attributes"]["POSITION"]]
        item["min"], item["max"] = fresh.min(0).tolist(), fresh.max(0).tolist()
    skin = np.median(np.concatenate(around), axis=0)
    draw_lid(paint, skin, tile)
    out = io.BytesIO()
    Image.fromarray(paint).save(out, "PNG")
    write(path, doc, data, {picture["bufferView"]: out.getvalue()})
    picture["mimeType"] = "image/png"
    print(name, "màu mí", skin.astype(int).tolist())


def body(doc, read, level: int):
    """Đỉnh, UV và tam giác của thân ở một mức chi tiết."""
    spots, uv, corners, count = [], [], [], 0
    for node in doc["nodes"]:
        if "mesh" in node and node["name"].endswith("_LOD%d" % level) and node["name"].split("_")[0] not in ("Eyes", "Lids"):
            for part in doc["meshes"][node["mesh"]]["primitives"]:
                spots.append(read(part["attributes"]["POSITION"]))
                uv.append(read(part["attributes"]["TEXCOORD_0"]))
                corners.append(read(part["indices"]).reshape(-1, 3).astype(int) + count)
                count += len(spots[-1])
    return np.concatenate(spots), np.concatenate(uv), np.concatenate(corners)


def seen_from(spots, corners, center, right, up, front, reach: float):
    """Nhìn thẳng vào mắt trên lưới GRID x GRID: độ nhô ra trước, tam giác nào, và tỷ lệ ba đỉnh."""
    local = (spots - center) @ np.stack([right, up, front], 1)
    flat = np.stack([(local[:, 0] / reach + 1) * GRID / 2, (1 - local[:, 1] / reach) * GRID / 2], 1)
    depth, hit, share = np.full((GRID, GRID), -9.0), np.full((GRID, GRID), -1), np.zeros((GRID, GRID, 3))
    faces = flat[corners]
    inside = (faces.max(1) >= 0).all(1) & (faces.min(1) < GRID).all(1) & (np.abs(local[corners][:, :, 2]) < 0.2).all(1)
    for face in np.nonzero(inside)[0]:
        a, b, c = faces[face]
        area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        low, high = np.maximum(np.floor(faces[face].min(0)).astype(int), 0), np.minimum(np.ceil(faces[face].max(0)).astype(int) + 1, GRID)
        if abs(area) < 1e-9 or (high <= low).any():
            continue
        x, y = np.meshgrid(np.arange(low[0], high[0]) + 0.5, np.arange(low[1], high[1]) + 0.5)
        v = ((x - a[0]) * (c[1] - a[1]) - (y - a[1]) * (c[0] - a[0])) / area
        w = ((b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])) / area
        z = (1 - v - w) * local[corners[face, 0], 2] + v * local[corners[face, 1], 2] + w * local[corners[face, 2], 2]
        spot = (slice(low[1], high[1]), slice(low[0], high[0]))
        front_most = (v >= 0) & (w >= 0) & (v + w <= 1) & (z > depth[spot])
        depth[spot][front_most] = z[front_most]
        hit[spot][front_most] = face
        share[spot][front_most] = np.stack([1 - v - w, v, w], -1)[front_most]
    return depth, hit, share


def crown(depth, row: int, column: int) -> float:
    """Chỗ nhô nhất quanh một điểm, để da giữa hai đỉnh mí không chòi qua."""
    around = depth[max(row - 5, 0):row + 6, max(column - 5, 0):column + 6]
    around = around[around > -1]
    return float(np.percentile(around, 85)) if around.size else 0.0


def draw_lid(paint: np.ndarray, skin: np.ndarray, tile) -> None:
    """Mí khép: màu da, tối nhẹ dần về phía đường mi cong."""
    rows, columns = np.mgrid[tile[1] - 47:tile[1] + 48, tile[0] - 47:tile[0] + 48]
    u, v = (columns - tile[0]) / tile[2], (tile[1] - rows) / tile[2]
    line = v - (0.42 * u ** 2 - 0.42)
    shade = 1 - 0.18 * np.clip(1 - np.abs(line - 0.1) / 0.6, 0, 1) * (line > 0)
    lash = np.clip((0.11 - np.abs(line)) / 0.04, 0, 1) * np.clip((0.97 - np.abs(u)) / 0.05, 0, 1)
    # Mép mí tối dần như hốc mắt quanh nó (socket của paint_eyes.py), nên mí khép không lộ viền.
    shade *= 1 - (0.24 + 0.2 * np.clip(v * 2, 0, 1)) * np.clip((np.hypot(u, v) - 0.55) / 0.4, 0, 1)
    color = skin[None, None] * shade[:, :, None] * (1 - 0.72 * lash[:, :, None])
    paint[rows, columns, :3] = color.round().astype(np.uint8)


def write(path: Path, doc, data: bytearray, changed: dict[int, bytes]) -> None:
    """Ghi lại .glb; phần trong changed nằm đúng chỗ phần cũ để không còn byte thừa."""
    out = bytearray()
    for index, view in enumerate(doc["bufferViews"]):
        start = view.get("byteOffset", 0)
        piece = changed[index] if index in changed else bytes(data[start:start + view["byteLength"]])
        view["byteOffset"], view["byteLength"] = len(out), len(piece)
        out += piece + b"\0" * (-len(piece) % 4)
    doc["buffers"][0]["byteLength"] = len(out)
    text = json.dumps(doc, separators=(",", ":"), ensure_ascii=False).encode()
    text += b" " * (-len(text) % 4)
    path.write_bytes(struct.pack("<4sII", b"glTF", 2, 28 + len(text) + len(out)) + struct.pack("<I4s", len(text), b"JSON") + text + struct.pack("<I4s", len(out), b"BIN\0") + out)


if __name__ == "__main__":
    for dragon in sys.argv[1:] or ["DRG_" + number for number in EYES]:
        fit(dragon)
