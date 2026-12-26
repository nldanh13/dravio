"""Xóa vết màu lạc ở ảnh màu của vài loài: màu bụng dính lên khuỷu chân, vệt sét bị hồng.

Mỗi vết nằm trong một vùng (xương, độ cao, phía trái hay phải) và một khoảng sắc độ riêng. Điểm ảnh trong vết đổi sang
màu đúng nhưng giữ nguyên độ sáng tối nên nét vẽ còn. Chạy sau deepen_skin.py, chạy lại không hại gì.
Chạy: python tools/art/clean_stains.py DRG_002 [DRG_003 ...], bỏ trống là mọi loài trong STAINS.
"""
import io
import json
import struct
import sys
from typing import NamedTuple

import numpy as np
from PIL import Image

import fit_lids
from deepen_skin import blur, spread
from fit_lids import DRAGONS, KINDS, WIDTH


class Stain(NamedTuple):
    side: int  # Dấu của x: phía bị lem.
    out: float  # Chỉ tính từ khoảng cách này tới giữa thân, để chừa bụng.
    bones: tuple[str, ...]
    heights: tuple[float, float]
    hues: tuple[float, float]  # Số âm là vòng qua sắc đỏ.
    color: tuple[int, int, int]
    light: float  # Nhân độ sáng, vì vết thường sáng hơn da quanh nó.


STAINS = {
    "DRG_002": Stain(-1, 0.2, ("leg_fr_",), (0.16, 0.5), (0.0, 0.19), (58, 89, 34), 0.62),
    "DRG_003": Stain(-1, 0.13, ("leg_fr_",), (0.15, 0.42), (0.0, 0.215), (52, 91, 34), 0.8),
    "DRG_008": Stain(1, 0.04, ("leg_", "pelvis", "chest", "tail_01"), (0.45, 0.9), (-0.25, 0.11), (252, 214, 72), 1.35),
    "DRG_010": Stain(-1, 0.13, ("leg_fr_",), (0.2, 0.42), (-0.17, 0.05), (65, 27, 82), 0.62),
}
TONE = np.array((0.299, 0.587, 0.114), np.float32)


def clean(name: str) -> None:
    path = DRAGONS / (name + ".glb")
    raw = path.read_bytes()
    size = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + size])
    data = bytearray(raw[28 + size:])

    def read(index: int) -> np.ndarray:
        item = doc["accessors"][index]
        start = doc["bufferViews"][item["bufferView"]].get("byteOffset", 0) + item.get("byteOffset", 0)
        return np.frombuffer(data, KINDS[item["componentType"]], item["count"] * WIDTH[item["type"]], start).reshape(-1, WIDTH[item["type"]])

    stain = STAINS[name]
    look = doc["materials"][0]["pbrMetallicRoughness"]
    picture = doc["images"][doc["textures"][look["baseColorTexture"]["index"]]["source"]]
    view = doc["bufferViews"][picture["bufferView"]]
    start = view.get("byteOffset", 0)
    paint = np.array(Image.open(io.BytesIO(bytes(data[start:start + view["byteLength"]]))).convert("RGB")).astype(np.float32)
    spots, uv, corners = fit_lids.body(doc, read, 0)
    baked, used = spread(np.column_stack((spots, held(doc, read, stain.bones))).astype(np.float32), uv, corners, paint.shape[0])
    zone = used & (baked[:, :, 3] > 0.12) & (baked[:, :, 0] * stain.side > stain.out)
    zone &= (baked[:, :, 1] > stain.heights[0]) & (baked[:, :, 1] < stain.heights[1])
    hue, rich = tint(paint)
    hue = np.where(hue > 1 + stain.hues[0], hue - 1, hue)
    spot = zone & (hue >= stain.hues[0]) & (hue < stain.hues[1]) & (rich > 0.17) & (paint @ TONE > 48)
    # Lấy dư một chút ra mép để không còn viền màu cũ.
    mix = np.clip(blur(spot.astype(np.float32), used, 1.2) * 2.5, 0, 1)[:, :, None] * zone[:, :, None]
    color = np.array(stain.color, np.float32)
    fresh = color * (paint @ TONE / (color @ TONE) * stain.light)[:, :, None]
    paint += (fresh - paint) * mix
    out = io.BytesIO()
    Image.fromarray(np.clip(paint, 0, 255).round().astype(np.uint8)).save(out, "PNG")
    picture["mimeType"] = "image/png"
    fit_lids.write(path, doc, data, {picture["bufferView"]: out.getvalue()})
    print(name, "đổi màu", int(spot.sum()), "điểm ảnh")


def held(doc, read, bones: tuple[str, ...]) -> np.ndarray:
    """Phần trọng số của mỗi đỉnh LOD0 thuộc các xương này."""
    node = next(node for node in doc["nodes"] if "mesh" in node and node["name"].endswith("_LOD0") and not node["name"].startswith(("Eyes", "Lids")))
    titles = [doc["nodes"][joint]["name"] for joint in doc["skins"][node["skin"]]["joints"]]
    wanted = np.array([title.startswith(bones) for title in titles])
    parts = []
    for piece in doc["meshes"][node["mesh"]]["primitives"]:
        joints, pull = read(piece["attributes"]["JOINTS_0"]).astype(int), read(piece["attributes"]["WEIGHTS_0"])
        parts.append((wanted[joints] * pull).sum(1))
    return np.concatenate(parts)


def tint(paint: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
    """Sắc độ (0 đến 1) và độ đậm của từng điểm ảnh."""
    high, low = paint.max(2), paint.min(2)
    gap = np.maximum(high - low, 0.001)
    red, green, blue = (paint[:, :, i] for i in range(3))
    hue = np.where(high == red, (green - blue) / gap % 6, np.where(high == green, (blue - red) / gap + 2, (red - green) / gap + 4)) / 6
    return hue, gap / np.maximum(high, 1)


if __name__ == "__main__":
    for dragon in sys.argv[1:] or STAINS:
        clean(dragon)
