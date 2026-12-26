"""Phối lại màu da rồng nhập từ .glb: mỗi loài một bảng màu, mặt sáng và ấm, lưng sẫm hơn cùng tông, má hồng.

Theo ảnh mẫu Duy Anh gửi ngày 26/12/2026. Nắng trên đảo làm màu da sáng và gắt hơn ảnh gốc mà gần như không tạo khối, nên
phần chuyển sắc phải nằm trong ảnh màu. Mỗi điểm ảnh được kéo từ các màu gốc gần nó nhất sang màu mới tương ứng, còn nét
vảy giữ nguyên. Ô mí đổi theo màu da ở tầm mắt, ô mắt giữ nguyên. Lưới, xương và clip không đổi.
Chạy cuối cùng, sau paint_eyes.py. Mỗi tệp chỉ chạy được một lần.
Chạy: python tools/art/blend_colors.py DRG_001 [DRG_002 ...], bỏ trống là mọi loài chưa làm.
"""
import io
import json
import struct
import sys
from typing import NamedTuple

import numpy as np
from PIL import Image

import fit_lids
from deepen_skin import spread
from fit_lids import DRAGONS, EYES, KINDS, TILE, TILES, WIDTH

MARK = "blended"


class Look(NamedTuple):
    # Màu gốc trong ảnh: màu muốn thấy trên đảo ở thân và lưng, rồi ở mặt. Một màu là dùng cho cả con.
    colors: dict[str, tuple[str, ...]]
    blush: float = 0.8  # Má hồng; loài dữ thì không có.


LOOKS = {
    "DRG_001": Look({"#4f7a34": ("#82aa4e", "#b8d474"), "#2f5a4a": ("#5f9a52",), "#7a4a2a": ("#a8703f",), "#cbb08a": ("#f6e6ae",), "#8a7a34": ("#9cb850",)}),
    "DRG_002": Look({"#636f2f": ("#97b84a", "#cade70"), "#8cb140": ("#b4c850", "#d6e47c"), "#ba9c62": ("#f6e6ae",)}),
    "DRG_003": Look({"#48682c": ("#78a85a", "#b2d886"), "#a0c368": ("#bcdc8c", "#dcee9c"), "#7a6238": ("#b98a50",)}),
    "DRG_004": Look({"#741889": ("#8463ad", "#c3a0d8"), "#fa5885": ("#e8657a", "#f58f98"), "#fccdaf": ("#fcefc4",), "#cf907e": ("#efcb9c",)}),
    "DRG_005": Look({"#3f3c0e": ("#8a6840", "#c09a62"), "#5d7b12": ("#8fb04c", "#b9d36c"), "#8e6839": ("#c08e58", "#e2ba80"), "#a1a245": ("#d0d27c",)}),
    "DRG_006": Look({"#a34530": ("#d0523a", "#f78a55"), "#f49463": ("#fcc377", "#fde3a0"), "#5b2418": ("#8a3a38",)}),
    "DRG_007": Look({"#86b4e0": ("#8db8e6", "#c4e2f6"), "#7f94aa": ("#a6bfda", "#cfe2ee"), "#eae5d6": ("#fdf6e2",), "#beb5a7": ("#ecdcc4",)}),
    "DRG_008": Look({"#262a7d": ("#3c62ac", "#78a8e2"), "#17172e": ("#33406c",), "#5b61b4": ("#93b4ea",), "#db9746": ("#f5bd55",), "#fedc55": ("#fde67c",)}, blush=0.0),
    "DRG_009": Look({"#a24822": ("#e08a50", "#fbc27a"), "#efa16c": ("#fcd6a0", "#feeec0"), "#64230c": ("#a8523c",)}),
    "DRG_010": Look({"#522566": ("#6b5296", "#a98acb"), "#dc90b4": ("#f0a8a4", "#f8cbb0"), "#fdb9e1": ("#fbd8c4",)}),
    "DRG_011": Look({"#766662": ("#8d9396", "#c2bba8"), "#b89472": ("#e6d0a2", "#f3e4ba")}),
    "DRG_012": Look({"#755c45": ("#8a6f66", "#c3a388"), "#ad8a62": ("#e0be92",), "#73e1a1": ("#84e6c8", "#aef2d8"), "#3a8257": ("#3f9c94",)}),
    "DRG_013": Look({"#493432": ("#5c4a50", "#8a6a66"), "#877b79": ("#a3949a",), "#ef401d": ("#ff9a3c", "#ffb650"), "#96261b": ("#dd5230",)}, blush=0.0),
    "DRG_014": Look({"#835a35": ("#c2754a", "#eabb7c"), "#d19d69": ("#f3d092", "#fae8b4")}),
    "DRG_015": Look({"#4c8097": ("#5e9cca", "#a6dbef"), "#94c3d4": ("#c4e8f3", "#e6f7f8")}),
    "DRG_016": Look({"#549d98": ("#3398b0", "#7fd2cc"), "#93b8ba": ("#a6dcda", "#cdeedc"), "#a1dad2": ("#eef6d8",)}),
    "DRG_017": Look({"#508a88": ("#4f9ca3", "#a4dac8"), "#92c0bd": ("#a9d9d6", "#d6eedd"), "#abdacf": ("#f8f2d0",)}),
    "DRG_018": Look({"#5f6c9e": ("#6a62ae", "#a99bdc"), "#a6a4c6": ("#c4a8e2", "#dcc4ee"), "#d7cfe4": ("#fae8dc",)}),
    "DRG_019": Look({"#748092": ("#98a2bd", "#d3d9e6"), "#c2c4bf": ("#dfe3ec",), "#e8e7dc": ("#fcf2cc",)}),
    "DRG_020": Look({"#3b3646": ("#544a6a", "#85709c"), "#906f83": ("#c56c98", "#e093b4"), "#b18c9d": ("#eea4b8",)}, blush=0.0),
    "DRG_021": Look({"#69755b": ("#74b094", "#b2dcae"), "#a7b68e": ("#bfdcae", "#dcecbc"), "#dbdeac": ("#f9f2cc",)}),
    "DRG_022": Look({"#9aa4ad": ("#b2cbe6", "#d8e8f4"), "#e1e9ed": ("#f2f6fa", "#fdfaf2"), "#585e65": ("#7f9cc4",)}),
    "DRG_023": Look({"#8d6129": ("#dd9a3a", "#f8d060"), "#cbae80": ("#fbe9a6",), "#4d4b6d": ("#8472cc",)}),
    "DRG_024": Look({"#a47434": ("#ee9a40", "#fcc75c"), "#e3bd71": ("#fbdc84", "#feedb0"), "#4a2b0f": ("#a8562e",)}),
    "DRG_025": Look({"#848587": ("#aab0b6", "#dadfe2"), "#c8c0c5": ("#e6e5e8", "#f4eae8"), "#514948": ("#7f8088",)}),
    "DRG_026": Look({"#316ea2": ("#3288c4", "#7ccbec"), "#72d9f0": ("#b9ece2", "#f8f2c8"), "#aca199": ("#f3e2ba",)}),
    "DRG_027": Look({"#c1685f": ("#e66d5e", "#fba488"), "#b4b1ad": ("#fcefd2",), "#99d6c4": ("#8adcca", "#bceedc"), "#496e64": ("#3f9690",)}),
    "DRG_028": Look({"#135a88": ("#2a74ae", "#5fb2dc"), "#5796a0": ("#86cbdc",), "#b1ddde": ("#eefaf2",)}),
    "DRG_029": Look({"#3d718d": ("#7aa8c6", "#bfdeea"), "#87aeb8": ("#bcdce8",), "#bfe1e6": ("#f8f8f0",), "#c19f7d": ("#f3e2bc",)}),
    "DRG_030": Look({"#0b4673": ("#2f4a86", "#5c86bc"), "#499099": ("#62bccb",), "#88ddd9": ("#a0f2e4",), "#68b6b7": ("#7ad6d8",)}, blush=0.0),
}
# Nắng đảo nhân màu trong ảnh lên chừng này (đỏ, lục, lam tuyến tính), đo trên hình tô một màu phẳng.
SUN = np.array((1.68, 1.68, 1.46))
# Chỗ tối ngả lạnh chừng này (hai trục a, b của OKLab chia cho độ sáng).
COOL = np.array((-0.02, -0.07))
# Giữ lại chừng này độ tương phản của nét vẽ, cho da mịn hơn.
CONTRAST = 0.88
CHEEK = "#f2937e"
# Rồng Mộc có tệp riêng và lưới mắt riêng: tâm mắt lấy từ lưới, còn hướng và cỡ như mọi loài.
WOOD = "DRG_001"
WOOD_FACING, WOOD_EYE = 35.0, (0.09, 0.08)
# sRGB tuyến tính sang OKLab (Björn Ottosson).
CONES = np.array(((0.4122214708, 0.5363325363, 0.0514459929), (0.2119034982, 0.6806995451, 0.1073969566), (0.0883024619, 0.2817188376, 0.6299787005)))
AXES = np.array(((0.2104542553, 0.7936177850, -0.0040720468), (1.9779984951, -2.4285922050, 0.4505937099), (0.0259040371, 0.7827717662, -0.8086757660)))


def blend(name: str) -> None:
    path = (DRAGONS.parents[1] / "assets/models/raw" if name == WOOD else DRAGONS) / (name + ".glb")
    raw = path.read_bytes()
    size = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + size])
    data = bytearray(raw[28 + size:])
    if doc["asset"].get("extras", {}).get(MARK):
        print(name, "đã phối màu, bỏ qua")
        return

    def read(index: int) -> np.ndarray:
        item = doc["accessors"][index]
        start = doc["bufferViews"][item["bufferView"]].get("byteOffset", 0) + item.get("byteOffset", 0)
        return np.frombuffer(data, KINDS[item["componentType"]], item["count"] * WIDTH[item["type"]], start).reshape(-1, WIDTH[item["type"]])

    look = doc["materials"][0]["pbrMetallicRoughness"]
    picture = doc["images"][doc["textures"][look["baseColorTexture"]["index"]]["source"]]
    view = doc["bufferViews"][picture["bufferView"]]
    start = view.get("byteOffset", 0)
    paint = np.array(Image.open(io.BytesIO(bytes(data[start:start + view["byteLength"]]))).convert("RGB"))
    spots, uv, corners = fit_lids.body(doc, read, 0)
    places, used = spread(spots.astype(np.float32), uv, corners, paint.shape[0])
    # Mí không thuộc lưới thân: coi như da ở tầm mắt.
    if name == WOOD:
        eyes, lid = wood_face(doc, read, paint.shape[0])
    else:
        eyes = EYES[name[-3:]]
        tile = TILES.get(name[-3:], TILE)
        rows, columns = np.mgrid[:paint.shape[0], :paint.shape[1]]
        lid = np.hypot(columns - tile[0], rows - tile[1]) < tile[2] + 5
    lid &= ~used
    places[lid] = eyes[0][:3]
    used |= lid
    paint[used] = recolor(paint[used], places[used], eyes, LOOKS[name])
    out = io.BytesIO()
    Image.fromarray(paint).save(out, "PNG")
    doc["asset"].setdefault("extras", {})[MARK] = 1
    picture["mimeType"] = "image/png"
    fit_lids.write(path, doc, data, {picture["bufferView"]: out.getvalue()})
    print(name, "đã phối màu")


def wood_face(doc, read, size: int):
    """Hai mắt của Rồng Mộc theo dạng của EYES, và chỗ của mí trên ảnh màu."""
    parts = {node["name"]: doc["meshes"][node["mesh"]]["primitives"] for node in doc["nodes"] if "mesh" in node}
    spots = np.concatenate([read(part["attributes"]["POSITION"]) for part in parts["Eyes_LOD0"]])
    left = spots[:, 0] < spots[:, 0].mean()
    eyes = [(*spots[left].mean(0), -WOOD_FACING, *WOOD_EYE, 0), (*spots[~left].mean(0), WOOD_FACING, *WOOD_EYE, 0)]
    lid = np.zeros((size, size), bool)
    for part in parts["Lids_LOD0"]:
        uv = read(part["attributes"]["TEXCOORD_0"])
        lid |= spread(uv, uv, read(part["indices"]).reshape(-1, 3).astype(int), size)[1]
    return eyes, lid


def recolor(colors: np.ndarray, places: np.ndarray, eyes, look: Look) -> np.ndarray:
    """Màu mới của từng điểm da, theo màu cũ và chỗ của nó trên thân."""
    old = to_lab(colors)
    middle = np.mean([eye[:3] for eye in eyes], axis=0) - (0, 0.08, 0.1)
    face = np.exp(-(np.linalg.norm(places - middle, axis=1) / 0.55) ** 2)
    # Bàn chân trước cũng sáng nhẹ, để mặt không tách khỏi thân.
    feet = np.clip(1 - places[:, 1] / 0.75, 0, 1) * 0.45 * np.clip(places[:, 2] + 0.4, 0, 1)
    bright = np.maximum(face, feet)[:, None]
    source = np.array([to_lab(swatch(color)) for color in look.colors])
    hue, source_hue = tint(old), tint(source)
    # Gần màu gốc nào thì theo màu mới của nó; xét sắc là chính, độ sáng chỉ phụ.
    away = ((hue[:, None] - source_hue) ** 2).sum(2) + 0.06 * (old[:, None, 0] - source[:, 0]) ** 2
    pull = 1 / (away + 4e-4) ** 2
    pull /= pull.sum(1, keepdims=True)
    fresh_hue, level = hue.copy(), np.zeros(len(old))
    for i, stops in enumerate(look.colors.values()):
        back, front = under_sun(stops[0]), under_sun(stops[-1])
        target = back + (front - back) * bright
        fresh_hue += pull[:, i:i + 1] * (tint(target) - source_hue[i])
        level += pull[:, i] * target[:, 0]
    light = np.clip(level * (1 + (old[:, 0] / (pull @ source[:, 0]) - 1) * CONTRAST), 0, 0.97)
    fresh_hue += np.clip(np.median(light) - light, 0, 0.3)[:, None] * COOL
    fresh = np.column_stack((light, fresh_hue * light[:, None]))
    return to_rgb(blush(fresh, places, eyes, look.blush))


def blush(shade: np.ndarray, places: np.ndarray, eyes, strength: float) -> np.ndarray:
    """Má hồng phía dưới, hơi ra ngoài mỗi mắt."""
    pink = under_sun(CHEEK)
    for (x, y, z, facing, wide, tall, _), side in zip(eyes, (-1, 1)):
        turn = np.radians(facing)
        cheek = np.array((x, y - 2 * tall, z)) + np.array((np.cos(turn), 0, -np.sin(turn))) * wide * 0.55 * side
        near = strength * np.exp(-(np.linalg.norm(places - cheek, axis=1) / (wide * 1.05)) ** 2)
        shade[:, 1:] += (pink[1:] - shade[:, 1:]) * near[:, None]
        shade[:, 0] += (np.maximum(shade[:, 0], 0.62) - shade[:, 0]) * near * 0.6
    return shade


def under_sun(color: str) -> np.ndarray:
    """Màu phải tô để dưới nắng đảo nhìn ra màu này."""
    return to_lab(to_screen(to_linear(swatch(color)) / SUN) * 255)


def swatch(color: str) -> np.ndarray:
    return np.array([int(color[i:i + 2], 16) for i in (1, 3, 5)])


def tint(shade: np.ndarray) -> np.ndarray:
    """Sắc không phụ thuộc độ sáng, để nét tối của cùng một màu vẫn được nhận ra."""
    return shade[..., 1:] / np.maximum(shade[..., :1], 0.05)


def to_linear(colors: np.ndarray) -> np.ndarray:
    part = colors / 255
    return np.where(part <= 0.04045, part / 12.92, ((part + 0.055) / 1.055) ** 2.4)


def to_screen(part: np.ndarray) -> np.ndarray:
    return np.where(part <= 0.0031308, part * 12.92, 1.055 * np.maximum(part, 0.0031308) ** (1 / 2.4) - 0.055)


def to_lab(colors: np.ndarray) -> np.ndarray:
    return np.cbrt(to_linear(colors) @ CONES.T) @ AXES.T


def to_rgb(shade: np.ndarray) -> np.ndarray:
    part = np.clip((shade @ np.linalg.inv(AXES).T) ** 3 @ np.linalg.inv(CONES).T, 0, 1)
    return (to_screen(part) * 255).round().astype(np.uint8)


if __name__ == "__main__":
    for dragon in sys.argv[1:] or LOOKS:
        blend(dragon)
