"""Bỏ khối lửa dính ở đuôi khỏi .glb của rồng để game đốt lửa động vào đó.

Chỉ viết lại danh sách tam giác; xương, clip, UV và ảnh giữ nguyên. Chạy: python tools/art/cut_flame.py vào.glb ra.glb
Tam giác là lửa khi nằm sau thân, trên cao và có màu cam tới vàng rực.
"""
import io
import json
import struct
import sys
from collections import defaultdict

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

KINDS = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def main(source: str, target: str) -> None:
    raw = open(source, "rb").read()
    size = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + size])
    data = bytearray(raw[28 + size:])

    def read(index):
        item = doc["accessors"][index]
        view = doc["bufferViews"][item["bufferView"]]
        assert "byteStride" not in view or view["byteStride"] == WIDTH[item["type"]] * KINDS[item["componentType"]]().nbytes
        start = view.get("byteOffset", 0) + item.get("byteOffset", 0)
        values = np.frombuffer(bytes(data), KINDS[item["componentType"]], item["count"] * WIDTH[item["type"]], start)
        return values.reshape(-1, WIDTH[item["type"]]), start

    for node in doc["nodes"]:
        if "mesh" not in node or "_LOD" not in node["name"] or node["name"].split("_")[0] in ("Eyes", "Lids"):
            continue
        for part in doc["meshes"][node["mesh"]]["primitives"]:
            spots = read(part["attributes"]["POSITION"])[0]
            uv = read(part["attributes"]["TEXCOORD_0"])[0]
            corners, start = read(part["indices"])
            corners = corners.reshape(-1, 3)
            material = doc["materials"][part["material"]]["pbrMetallicRoughness"]["baseColorTexture"]["index"]
            view = doc["bufferViews"][doc["images"][doc["textures"][material]["source"]]["bufferView"]]
            begin = view.get("byteOffset", 0)
            paint = np.asarray(Image.open(io.BytesIO(bytes(data[begin:begin + view["byteLength"]]))).convert("RGB")) / 255.0
            middle = uv[corners].mean(1, keepdims=True)
            samples = np.concatenate([middle, (uv[corners] + middle) / 2], 1)
            pixel = np.clip((samples * paint.shape[0]).astype(int), 0, paint.shape[0] - 1)
            color = paint[pixel[..., 1], pixel[..., 0]].mean(1)
            at = spots[corners].mean(1)
            # glTF: mặt rồng nhìn về +Z, cao theo +Y.
            zone = (at[:, 2] < -0.72) & (at[:, 1] > 0.5)
            fire = zone & (color[:, 0] > 0.85) & (color[:, 2] < 0.3)
            welded = np.unique(spots.round(4), axis=0, return_inverse=True)[1].ravel()[corners]
            if not fire.any():
                continue
            fire = settle(welded, fire, zone)
            if node["name"].endswith("_LOD0"):
                clean(doc, data, view, paint, uv, corners[zone & ~fire])
            kept = corners[~fire]
            data[start:start + kept.nbytes] = kept.tobytes()
            doc["accessors"][part["indices"]]["count"] = int(kept.size)
            for name in ("min", "max"):
                doc["accessors"][part["indices"]].pop(name, None)
            rest = spots[np.unique(corners[~fire & zone])]
            if node["name"].endswith("_LOD0"):
                # Lửa cháy ở điểm gắn này nên dời nó về chót đuôi thật.
                next(other for other in doc["nodes"] if other["name"] == "sk_tail_tip")["translation"] = rest[rest[:, 1].argmax()].tolist()
            print(node["name"], "bỏ", int(fire.sum()), "tam giác, còn", len(kept), "| chót đuôi", rest[rest[:, 1].argmax()].round(3).tolist(), "| lửa", spots[np.unique(corners[fire])].min(0).round(2).tolist(), spots[np.unique(corners[fire])].max(0).round(2).tolist())

    text = json.dumps(doc, separators=(",", ":"), ensure_ascii=False).encode()
    text += b" " * (-len(text) % 4)
    open(target, "wb").write(struct.pack("<4sII", b"glTF", 2, 28 + len(text) + len(data)) + struct.pack("<I4s", len(text), b"JSON") + text + struct.pack("<I4s", len(data), b"BIN\0") + data)


def clean(doc, data, view, paint, uv, faces):
    """Vệt lửa vẽ lem sang da đuôi: tô lại bằng màu da quanh đó."""
    size = paint.shape[0]
    mask = Image.new("L", (size, size))
    draw = ImageDraw.Draw(mask)
    for corner in uv[faces] * size:
        draw.polygon([tuple(point) for point in corner], fill=255, outline=255)
    tail = np.asarray(mask) > 0
    hot = tail & (paint[..., 0] > 0.75) & (paint[..., 1] > paint[..., 2] * 1.75) & (paint[..., 2] < 0.36)
    grown = np.asarray(Image.fromarray(hot.astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(7))) > 0
    skin = np.median(paint[tail & ~grown], axis=0)
    fixed = paint.copy()
    fixed[grown & tail] = skin
    # Viền ngoài các mảng da cũng cần đổi, nếu không ảnh thu nhỏ vẫn kéo màu lửa vào.
    print("tô lại", int((grown & tail).sum()), "điểm ảnh, màu da", skin.round(2).tolist())
    out = io.BytesIO()
    Image.fromarray((fixed * 255).round().astype(np.uint8)).save(out, "PNG")
    data.extend(b"\0" * (-len(data) % 4))
    view["byteOffset"], view["byteLength"] = len(data), out.tell()
    data.extend(out.getvalue())
    data.extend(b"\0" * (-len(data) % 4))
    doc["buffers"][0]["byteLength"] = len(data)
    for image in doc["images"]:
        if doc["bufferViews"][image["bufferView"]] is view:
            image["mimeType"] = "image/png"


def settle(faces, fire, zone):
    """Đa số hàng xóm là lửa thì cũng là lửa; mảnh vụn rời còn sót quanh lửa cũng bỏ."""
    sides = defaultdict(list)
    for index, face in enumerate(faces):
        for a, b in zip(face, np.roll(face, -1)):
            sides[(min(a, b), max(a, b))].append(index)
    near = defaultdict(set)
    for shared in sides.values():
        for index in shared:
            near[index].update(shared)
            near[index].discard(index)
    for _ in range(4):
        fire = np.array([sum(fire[j] for j in near[i]) * 2 >= len(near[i]) + (0 if fire[i] else 1) if near[i] else fire[i] for i in range(len(faces))])
    seen = fire.copy()
    for first in range(len(faces)):
        if seen[first]:
            continue
        group, wait = [], [first]
        seen[first] = True
        while wait:
            index = wait.pop()
            group.append(index)
            for other in near[index]:
                if not seen[other]:
                    seen[other] = True
                    wait.append(other)
        if len(group) < len(faces) * 0.01 and zone[group].all():
            fire[group] = True
    return fire


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
