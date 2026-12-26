"""Cho rồng nhập từ .glb một đôi mắt sắc nét: lưới mắt mỏng áp lên con mắt đã vẽ, dùng ô ảnh riêng nên rõ gấp ba da.

Lưới gắn vào xương "eyes" nên chớp mắt theo clip sẵn có. Da quanh mắt được tô bóng cho mắt nằm trong hốc.
Chỗ và cỡ mắt lấy ở EYES của fit_lids.py; màu và dáng ở LOOKS dưới đây. Mỗi tệp chỉ chạy được một lần.
Chạy: python tools/art/paint_eyes.py DRG_002 [DRG_003 ...], bỏ trống là mọi loài chưa có lưới mắt.
"""
import io
import json
import math
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

import fit_lids
from fit_lids import DRAGONS, EYES, GRID, KINDS, WIDTH

# Tròng tối, tròng sáng, con ngươi ("tròn" hoặc "khe"), mi trên hạ xuống (0 = mở tròn), lòng trắng (None = mắt phát sáng, không có lòng trắng).
WHITE = (250, 244, 232)
LOOKS = {
    "002": ((70, 92, 14), (214, 220, 84), "tròn", 0.28, WHITE),
    "003": ((122, 72, 8), (255, 206, 72), "tròn", 0.16, WHITE),
    "004": ((84, 24, 150), (206, 132, 255), "tròn", 0.05, WHITE),
    "005": ((104, 52, 12), (250, 172, 70), "tròn", 0.3, (238, 222, 190)),
    "006": ((140, 44, 4), (255, 176, 48), "tròn", 0.14, WHITE),
    "007": ((26, 74, 128), (136, 212, 255), "tròn", 0.06, WHITE),
    "008": ((176, 92, 0), (255, 234, 78), "khe", 0.26, None),
    "009": ((116, 56, 10), (255, 188, 84), "tròn", 0.18, WHITE),
    "010": ((56, 22, 104), (190, 138, 255), "tròn", 0.2, WHITE),
    "011": ((110, 58, 14), (255, 178, 88), "tròn", 0.26, (232, 218, 200)),
    "012": ((14, 104, 76), (158, 255, 208), "tròn", 0.2, (226, 240, 226)),
    "013": ((186, 20, 0), (255, 214, 60), "khe", 0.32, None),
    "014": ((84, 44, 6), (244, 186, 92), "tròn", 0.24, (238, 222, 192)),
    "015": ((8, 92, 140), (160, 255, 255), "khe", 0.26, None),
    "016": ((52, 96, 4), (206, 255, 62), "tròn", 0.02, WHITE),
    "017": ((0, 96, 100), (104, 255, 232), "tròn", 0.12, WHITE),
    "018": ((34, 50, 146), (150, 208, 255), "tròn", 0.04, WHITE),
    "019": ((24, 84, 142), (172, 226, 255), "tròn", 0.1, WHITE),
    "020": ((152, 16, 108), (255, 156, 232), "khe", 0.3, None),
    "021": ((116, 48, 6), (244, 156, 62), "tròn", 0.12, WHITE),
    "022": ((16, 44, 78), (112, 182, 240), "tròn", 0.06, WHITE),
    "023": ((122, 54, 0), (255, 190, 62), "tròn", 0.26, WHITE),
    "024": ((138, 26, 0), (255, 150, 44), "tròn", 0.14, WHITE),
    "025": ((20, 74, 84), (160, 244, 236), "tròn", 0.2, WHITE),
    "026": ((16, 52, 122), (112, 188, 255), "tròn", 0.04, WHITE),
    "027": ((0, 86, 74), (98, 240, 192), "tròn", 0.02, WHITE),
    "028": ((8, 36, 126), (98, 180, 255), "tròn", 0.02, WHITE),
    "029": ((30, 86, 108), (184, 238, 250), "tròn", 0.04, WHITE),
    "030": ((2, 112, 126), (150, 255, 242), "khe", 0.16, None),
}
# Số cạnh và các vòng của mỗi con mắt ở ba mức chi tiết.
SHAPES = ((14, (0.55, 1.0)), (10, (1.0,)), (6, (1.0,)))
# Mắt nổi khỏi da chừng này ở viền và ở giữa; mí của fit_lids nằm cao hơn khi khép.
EDGE, MIDDLE = 0.003, 0.009
# Bán kính ô mắt trong ảnh 1024: lấy cỡ lớn nhất còn chỗ trống. MARGIN là lề quanh ô.
RADII, MARGIN = (45, 41, 37, 33), 5


def paint_eyes(name: str) -> None:
    path = DRAGONS / (name + ".glb")
    raw = path.read_bytes()
    size = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + size])
    data = bytearray(raw[28 + size:])
    if any(node["name"].startswith("Eyes_") for node in doc["nodes"]):
        print(name, "đã có mắt, bỏ qua")
        return

    def read(index: int) -> np.ndarray:
        item = doc["accessors"][index]
        start = doc["bufferViews"][item["bufferView"]].get("byteOffset", 0) + item.get("byteOffset", 0)
        return np.frombuffer(bytes(data), KINDS[item["componentType"]], item["count"] * WIDTH[item["type"]], start).reshape(-1, WIDTH[item["type"]])

    eye_index, eye_material = next((i, m) for i, m in enumerate(doc["materials"]) if "eye" in m["name"].lower())
    look = eye_material["pbrMetallicRoughness"]
    pictures = [doc["images"][doc["textures"][look[key]["index"]]["source"]] for key in ("baseColorTexture", "metallicRoughnessTexture")]
    paints = []
    for picture in pictures:
        view = doc["bufferViews"][picture["bufferView"]]
        start = view.get("byteOffset", 0)
        paints.append(np.array(Image.open(io.BytesIO(bytes(data[start:start + view["byteLength"]]))).convert("RGB")))
    paint, surface = paints
    if surface.shape != paint.shape:
        surface = np.array(Image.fromarray(surface).resize(paint.shape[1::-1], Image.NEAREST))
    skin = doc["skins"][0]
    joint = [doc["nodes"][i]["name"] for i in skin["joints"]].index("eyes")
    spots, uv, corners = fit_lids.body(doc, read, 0)
    dark, light, pupil, lid, white = LOOKS[name[-3:]]
    eyes = EYES[name[-3:]]
    ahead = sum(eye[3] for eye in eyes) / 2
    tiles = free_tiles(doc, read, paint.shape[0])
    frames = []
    for eye, tile in zip(eyes, tiles):
        x, y, z, facing, wide, tall, tilt = eye
        turn, lean = math.radians(facing), math.radians(-tilt)
        front = np.array([math.sin(turn), 0, math.cos(turn)])
        right, up = np.array([front[2], 0, -front[0]]), np.array([0.0, 1, 0])
        along = right * math.cos(lean) + up * math.sin(lean)
        above = up * math.cos(lean) - right * math.sin(lean)
        reach = max(wide, tall) * 1.5
        depth = fit_lids.seen_from(spots, corners, np.array([x, y, z]), right, up, front, reach)[0]
        frames.append((np.array([x, y, z]), along, above, front, depth, reach, right, up))
        tone = socket(paint, spots, uv, corners, eye, along, above, front, lid)
        # Tròng dịch về phía mũi, vì hai mắt nằm hai bên đầu mà cùng nhìn ra trước.
        inward = wide * float(np.clip(-0.42 * math.sin(math.radians(facing - ahead)), -0.22, 0.22))
        draw_eye(paint, tile, wide, tall, lid, dark, light, pupil, white, inward, tone)
        half = tile[2] + MARGIN
        rows, columns = np.mgrid[tile[1] - half:tile[1] + half, tile[0] - half:tile[0] + half]
        ring = np.hypot(columns + 0.5 - tile[0], rows + 0.5 - tile[1]) / tile[2]
        surface[rows, columns, 0] = 255
        surface[rows, columns, 1] = np.where(ring < 0.9, 30, 150)
        surface[rows, columns, 2] = 0
    levels = [i for i in range(3) if any(node["name"].endswith("_LOD%d" % i) for node in doc["nodes"])]
    for level in levels:
        add_mesh(doc, data, level, frames, eyes, tiles, lid, joint, eye_index, paint.shape[0])
    changed = {}
    for picture, image in zip(pictures, (paint, surface)):
        out = io.BytesIO()
        Image.fromarray(image).save(out, "PNG")
        changed[picture["bufferView"]] = out.getvalue()
        picture["mimeType"] = "image/png"
    fit_lids.write(path, doc, data, changed)
    print(name, "ô mắt", tiles)


def outline(angle, lid: float):
    """Viền mắt hình hạnh nhân trong ô vuông -1..1: khóe hơi nhọn, mi trên hạ theo lid."""
    high = np.sin(angle)
    return np.cos(angle), np.sign(high) * np.abs(high) ** 1.15 * np.where(high > 0, 1 - lid, 1.0)


def rings(x, y, lid: float):
    """Khoảng cách từ tâm tính theo viền mắt: 1 là đúng ở viền."""
    angle = np.arctan2(y / np.where(y > 0, 1 - lid, 1.0), x)
    for _ in range(4):
        # Góc tham số của viền lệch góc thật vì khóe nhọn.
        a, b = outline(angle, lid)
        angle += np.arctan2(y, x) - np.arctan2(b, a)
    a, b = outline(angle, lid)
    return np.hypot(x, y) / np.maximum(np.hypot(a, b), 1e-6)


def free_tiles(doc, read, size: int) -> list[tuple[int, int, int]]:
    """Hai ô vuông chưa lưới nào dùng tới trong ảnh màu: tâm và bán kính."""
    used = Image.new("L", (size, size))
    pen = ImageDraw.Draw(used)
    for node in doc["nodes"]:
        if "mesh" in node:
            for part in doc["meshes"][node["mesh"]]["primitives"]:
                places = read(part["attributes"]["TEXCOORD_0"]) * size
                for face in read(part["indices"]).reshape(-1, 3):
                    pen.polygon([tuple(places[i]) for i in face], fill=255, outline=255)
    taken = np.array(used) > 0
    for radius in RADII:
        side = (radius + MARGIN) * 2
        busy, found = taken.copy(), []
        while len(found) < 2:
            total = np.zeros((size + 1, size + 1), int)
            total[1:, 1:] = busy.cumsum(0).cumsum(1)
            empty = np.argwhere(total[side:, side:] - total[:-side, side:] - total[side:, :-side] + total[:-side, :-side] == 0)
            if not len(empty):
                break
            # Ô sát góc nhất, để chừa chỗ cho ô thứ hai.
            row, column = empty[np.argmin(np.minimum(empty[:, 1], size - side - empty[:, 1]) + np.minimum(empty[:, 0], size - side - empty[:, 0]))]
            busy[row:row + side, column:column + side] = True
            found.append((int(column) + side // 2, int(row) + side // 2, radius))
        if len(found) == 2:
            return found
    raise SystemExit("Ảnh màu không còn chỗ trống cho ô mắt")


def socket(paint, spots, uv, corners, eye, along, above, front, lid: float) -> np.ndarray:
    """Tô da quanh mắt: xóa phần mắt cũ thò ra, bóng mi trên, gờ sáng mi dưới. Trả về màu da ở đó."""
    size = paint.shape[0]
    x, y, z, _, wide, tall, _ = eye
    local = spots - np.array([x, y, z])
    flat = np.stack([local @ along / wide, local @ above / tall], 1)
    away = local @ front
    faces = corners[(np.abs(flat[corners]) < 2.6).all(2).any(1) & (np.abs(away[corners]) < 0.12).all(1)]
    side = np.cross(spots[faces[:, 1]] - spots[faces[:, 0]], spots[faces[:, 2]] - spots[faces[:, 0]])
    faces = faces[side @ front > 0.15 * np.linalg.norm(side, axis=1)]
    rows, columns, places = [], [], []
    for face in faces:
        a, b, c = uv[face] * size - 0.5
        area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if abs(area) < 1e-9:
            continue
        low = np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 1
        high = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 2
        u, v = np.meshgrid(np.arange(low[0], high[0]), np.arange(low[1], high[1]))
        s = ((u - a[0]) * (c[1] - a[1]) - (v - a[1]) * (c[0] - a[0])) / area
        t = ((b[0] - a[0]) * (v - a[1]) - (b[1] - a[1]) * (u - a[0])) / area
        # Lấy dư một điểm ảnh ngoài mép để đường nối không hở.
        spill = 1.5 / math.sqrt(abs(area))
        inside = (s > -spill) & (t > -spill) & (s + t < 1 + spill) & (u >= 0) & (v >= 0) & (u < size) & (v < size)
        rows.append(v[inside])
        columns.append(u[inside])
        s, t = s[inside][:, None], t[inside][:, None]
        places.append((1 - s - t) * flat[face[0]] + s * flat[face[1]] + t * flat[face[2]])
    row, column, place = np.concatenate(rows), np.concatenate(columns), np.concatenate(places)
    _, first = np.unique(row * size + column, return_index=True)
    row, column, place = row[first], column[first], place[first]
    ring = rings(place[:, 0], place[:, 1], lid)
    color = paint[row, column].astype(float)
    tone = np.median(color[(ring > 1.4) & (ring < 1.9)], axis=0)
    upper = np.clip(place[:, 1] / 0.5, 0, 1)
    cover = np.clip((1.34 - ring) / 0.2, 0, 1)[:, None]
    color = color * (1 - cover) + tone * cover
    shade = np.clip((1.55 - ring) / 0.5, 0, 1) ** 1.4 * (0.24 + 0.22 * upper)
    fold = np.exp(-((ring - 1.34) / 0.07) ** 2) * upper * 0.24
    glow = np.exp(-((ring - 1.2) / 0.09) ** 2) * np.clip(-place[:, 1] / 0.5, 0, 1) * 0.22
    color = color * (1 - shade - fold)[:, None] + (255 - color) * glow[:, None] * 0.5
    color = np.where((ring < 0.9)[:, None], tone * 0.2, color)
    paint[row, column] = np.clip(color, 0, 255).round().astype(np.uint8)
    return tone


def smooth(low: float, high: float, x):
    t = np.clip((x - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def draw_eye(paint, tile, wide: float, tall: float, lid: float, dark, light, pupil: str, white, inward: float, tone) -> None:
    """Vẽ một con mắt ở cỡ gấp bốn rồi thu nhỏ. Trục y hướng lên."""
    side = (tile[2] + MARGIN) * 2
    fine = side * 4
    rows, columns = np.mgrid[0:fine, 0:fine]
    u, v = ((columns + 0.5) / fine - 0.5) * side / tile[2], (0.5 - (rows + 0.5) / fine) * side / tile[2]
    ring, angle = np.hypot(u, v), np.arctan2(v, u)
    a, b = outline(angle, lid)
    x, y = np.minimum(ring, 1) * a * wide, np.minimum(ring, 1) * b * tall
    # Tròng ôm gần hết chiều cao của phần mắt lộ ra, mi trên che một ít.
    open_half = tall * (2 - lid) / 2
    radius = min(open_half * (1.06 if white else 1.2), wide * 0.74)
    middle = tall * -lid / 2 + open_half * 0.08
    dx, dy = (x - inward) / radius, (y - middle) / radius
    far, turn = np.hypot(dx, dy), np.arctan2(dy, dx)
    dark, light = np.array(dark, float), np.array(light, float)

    def lay(color, over, weight):
        return color * (1 - weight[..., None]) + np.asarray(over, float) * weight[..., None]

    color = np.empty((fine, fine, 3))
    if white:
        color[:] = white
        color *= (1 - 0.16 * smooth(0.4, 1, ring))[..., None]
    else:
        color[:] = dark * 0.42
        color = lay(color, dark, 1 - smooth(0.7, 1.5, far))
    # Tròng: sáng ở nửa dưới như ánh sáng xuyên qua, tia mảnh tỏa từ con ngươi, viền ngoài sẫm.
    rays = 0.5 + 0.5 * np.sin(turn * 23 + 1.7 * np.sin(turn * 7)) * smooth(0.3, 0.6, far) * smooth(1, 0.7, far)
    lit = np.clip(0.38 - 0.62 * dy + 0.16 * (rays - 0.5) + 0.12 * (1 - far), 0, 1)
    iris = dark + (light - dark) * lit[..., None]
    iris = lay(iris, light + (255 - light) * 0.35, 0.55 * np.exp(-((far - 0.68) / 0.17) ** 2) * np.clip(-dy * 1.5, 0, 1))
    iris = lay(iris, dark * 0.35, smooth(0.8, 0.97, far) * 0.85)
    color = lay(color, iris, 1 - smooth(0.96, 1.02, far))
    if pupil == "khe":
        hole = np.hypot(dx / 0.17, dy / 0.8)
        color = lay(color, dark * 0.1, 1 - smooth(0.85, 1.12, hole))
        if not white:
            color = lay(color, light + (255 - light) * 0.4, 0.5 * np.exp(-((hole - 1.5) / 0.4) ** 2) * (1 - smooth(0.6, 1, far)))
    else:
        color = lay(color, dark * 0.1, 1 - smooth(0.46, 0.54, far))
    # Mi trên đổ bóng xuống nhãn cầu.
    roof = b * tall
    drop = np.where(b > 0, (roof - y) / tall, 1.0)
    color *= (1 - 0.5 * (1 - smooth(0.0, 0.42, drop)))[..., None]
    # Hai đốm sáng cùng phía ở cả hai mắt, nên hai mắt cùng nhìn một nơi.
    top = tall * (1 - lid)
    spot = (inward - 0.3 * radius, min(middle + 0.42 * radius, top * 0.8 - 0.3 * radius))
    color = lay(color, (255, 255, 255), 1 - smooth(0.23, 0.28, np.hypot(x - spot[0], (y - spot[1]) * 0.9) / radius))
    color = lay(color, (255, 255, 255), 0.8 * (1 - smooth(0.09, 0.14, np.hypot(x - inward - 0.36 * radius, y - middle + 0.4 * radius) / radius)))
    # Đường viền mắt dày ở mi trên, mảnh ở mi dưới.
    start = 0.93 - 0.1 * np.clip(np.sin(angle) * 1.4 + 0.2, 0, 1)
    color = lay(color, np.asarray(tone) * 0.13, smooth(-0.03, 0.03, ring - start))
    image = Image.fromarray(np.clip(color, 0, 255).astype(np.uint8)).resize((side, side), Image.BOX)
    left, high = tile[0] - side // 2, tile[1] - side // 2
    paint[high:high + side, left:left + side] = np.array(image)


def add_mesh(doc, data: bytearray, level: int, frames, eyes, tiles, lid: float, joint: int, material: int, size: int) -> None:
    sides, steps = SHAPES[level]
    points, normals, places, faces = [], [], [], []
    for (center, along, above, front, depth, reach, right, up), eye, tile in zip(frames, eyes, tiles):
        first = len(points)
        wide, tall = eye[4:6]
        for ring in (0.0,) + steps:
            for k in range(sides if ring else 1):
                angle = 2 * math.pi * (k + 0.5) / sides
                a, b = (float(value) * ring for value in outline(angle, lid))
                flat = along * a * wide + above * b * tall
                column = int(np.clip((flat @ right / reach + 1) * GRID / 2, 0, GRID - 1))
                row = int(np.clip((1 - flat @ up / reach) * GRID / 2, 0, GRID - 1))
                height = fit_lids.crown(depth, row, column) + EDGE + (MIDDLE - EDGE) * (1 - ring ** 2)
                points.append(center + flat + front * height)
                bend = front + along * a * 0.5 + above * b * 0.5
                normals.append(bend / np.linalg.norm(bend))
                places.append(((tile[0] + ring * math.cos(angle) * tile[2]) / size, (tile[1] - ring * math.sin(angle) * tile[2]) / size))
        for k in range(sides):
            after = (k + 1) % sides
            faces.append((first, first + 1 + k, first + 1 + after))
            for step in range(1, len(steps)):
                inner, outer = first + 1 + (step - 1) * sides, first + 1 + step * sides
                faces += [(inner + k, outer + k, outer + after), (inner + k, outer + after, inner + after)]
    count = len(points)
    joints = np.zeros((count, 4), np.uint8)
    joints[:, 0] = joint
    weights = np.zeros((count, 4), np.float32)
    weights[:, 0] = 1
    spots = np.array(points, np.float32)
    part = {"attributes": {
        "POSITION": add(doc, data, spots, "VEC3", 34962),
        "NORMAL": add(doc, data, np.array(normals, np.float32), "VEC3", 34962),
        "TEXCOORD_0": add(doc, data, np.array(places, np.float32), "VEC2", 34962),
        "JOINTS_0": add(doc, data, joints, "VEC4", 34962),
        "WEIGHTS_0": add(doc, data, weights, "VEC4", 34962),
    }, "indices": add(doc, data, np.array(faces, np.uint16).reshape(-1), "SCALAR", 34963), "material": material}
    item = doc["accessors"][part["attributes"]["POSITION"]]
    item["min"], item["max"] = spots.min(0).tolist(), spots.max(0).tolist()
    title = "Eyes_LOD%d" % level
    doc["meshes"].append({"name": title, "primitives": [part]})
    doc["nodes"].append({"name": title, "mesh": len(doc["meshes"]) - 1, "skin": 0})
    body = next(i for i, node in enumerate(doc["nodes"]) if "mesh" in node and node["name"].endswith("_LOD%d" % level))
    holder = next((node["children"] for node in doc["nodes"] if body in node.get("children", [])), doc["scenes"][0]["nodes"])
    holder.append(len(doc["nodes"]) - 1)


def add(doc, data: bytearray, values: np.ndarray, kind: str, target: int) -> int:
    data += b"\0" * (-len(data) % 4)
    doc["bufferViews"].append({"buffer": 0, "byteOffset": len(data), "byteLength": values.nbytes, "target": target})
    data += values.tobytes()
    code = next(code for code, number in KINDS.items() if number == values.dtype)
    doc["accessors"].append({"bufferView": len(doc["bufferViews"]) - 1, "componentType": code, "count": len(values), "type": kind})
    return len(doc["accessors"]) - 1


if __name__ == "__main__":
    for dragon in sys.argv[1:] or ["DRG_" + number for number in LOOKS]:
        paint_eyes(dragon)
