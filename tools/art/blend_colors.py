"""Phối lại màu da rồng nhập từ .glb: mỗi loài một bảng màu, chuyển sắc dần từ lưng xuống chân.

Nắng trên đảo làm màu da sáng và gắt hơn ảnh gốc, còn ánh sáng gần như phẳng, nên phần chuyển sắc phải nằm trong ảnh màu.
Mỗi điểm ảnh được kéo từ các màu gốc gần nó nhất sang màu mới tương ứng; độ sáng tối tương đối giữ nguyên nên nét vảy
còn đủ. Chỗ tối ngả lạnh. Ô mí đổi theo màu da ở tầm mắt, ô mắt giữ nguyên. Lưới, xương và clip không đổi.
Chạy cuối cùng, sau paint_eyes.py. Mỗi tệp chỉ chạy được một lần.
Chạy: python tools/art/blend_colors.py DRG_002 [DRG_003 ...], bỏ trống là mọi loài trong LOOKS chưa làm.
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
    top: float  # Từ độ cao này trở lên là màu lưng; sát đất là màu chân.
    colors: dict[str, tuple[str, ...]]  # Màu gốc: các màu mới từ lưng xuống chân.
    bands: float = 0.0  # Vân ngang như vách đá, chỉ cho Rồng Sa Thạch.


LOOKS = {
    "DRG_002": Look(1.2, {"#636f2f": ("#62702a", "#4d6b33", "#2f5a45"), "#8cb140": ("#a3ae4a", "#8fae5a"), "#ba9c62": ("#e0cf98",)}),
    "DRG_003": Look(1.4, {"#48682c": ("#285a4c", "#376f55", "#668b4c"), "#a0c368": ("#93c699", "#c6d688"), "#7a6238": ("#8a6a3a",)}),
    "DRG_004": Look(1.15, {"#741889": ("#3d2a6b", "#5b3a86", "#8d5a9e"), "#fa5885": ("#b03a5c", "#e2756f"), "#fccdaf": ("#f8deb4",), "#cf907e": ("#d9a27c",)}),
    "DRG_005": Look(1.4, {"#3f3c0e": ("#4a3a1c", "#543c22", "#4a3226"), "#5d7b12": ("#6f8a2c", "#4f7a3c"), "#8e6839": ("#a8763f", "#b98d58"), "#a1a245": ("#b7b257",)}),
    "DRG_006": Look(1.4, {"#a34530": ("#7a1f22", "#a93a26", "#d2682c"), "#f49463": ("#f2a553", "#f8c878"), "#5b2418": ("#40161c",)}),
    "DRG_007": Look(1.4, {"#86b4e0": ("#6f93c9", "#8db4dc", "#b9d3e6"), "#7f94aa": ("#7488ad", "#93aac4"), "#eae5d6": ("#fbf3e2", "#f6dfd3"), "#beb5a7": ("#d6bfae",)}),
    "DRG_008": Look(1.35, {"#262a7d": ("#1d2250", "#2b3f7c", "#2f6d95"), "#17172e": ("#17172e",), "#5b61b4": ("#5a78c0",), "#db9746": ("#dd8f35",), "#fedc55": ("#ffd75c",)}),
    "DRG_009": Look(1.4, {"#a24822": ("#b0584a", "#c67f45", "#d6a45a"), "#efa16c": ("#f4c293", "#fbe0b0"), "#64230c": ("#74392f",)}),
    "DRG_010": Look(1.35, {"#522566": ("#2b2352", "#4a2f68", "#8a4a72"), "#dc90b4": ("#e08a86", "#efb58f"), "#fdb9e1": ("#f7c9a4",)}),
    "DRG_011": Look(1.1, {"#766662": ("#66707a", "#7d7468", "#8a7253"), "#b89472": ("#cdb48a", "#dcc9a0")}),
    "DRG_012": Look(1.1, {"#755c45": ("#4a4357", "#5f5058", "#7d6254"), "#ad8a62": ("#b8946c",), "#73e1a1": ("#7fdcc0", "#5fc3b4"), "#3a8257": ("#2b7a7c",)}),
    "DRG_013": Look(1.0, {"#493432": ("#2f2a35", "#3b2f38", "#55383a"), "#877b79": ("#79707c",), "#ef401d": ("#ff8a2a", "#f2551f"), "#96261b": ("#b8321c",)}),
    "DRG_014": Look(1.05, {"#835a35": ("#8a3f2c", "#a9653a", "#c29a5c"), "#d19d69": ("#d8935c", "#ecc88a")}, 0.2),
    "DRG_015": Look(1.05, {"#4c8097": ("#7fb0c8", "#4c7fa6", "#3d5f92"), "#94c3d4": ("#dcf0f2", "#9fcbe0")}),
    "DRG_016": Look(1.3, {"#549d98": ("#1d5f86", "#23809a", "#2f9d92"), "#93b8ba": ("#8cc3cf", "#a8d8c8"), "#a1dad2": ("#cfeedd",)}),
    "DRG_017": Look(1.3, {"#508a88": ("#526489", "#66869d", "#7da7a4"), "#92c0bd": ("#9fb5cf", "#c4d9d4"), "#abdacf": ("#e2ecee",)}),
    "DRG_018": Look(1.25, {"#5f6c9e": ("#34305f", "#4a4886", "#6b69a8"), "#a6a4c6": ("#a48fd0", "#c3a4d6"), "#d7cfe4": ("#f0dcd8",)}),
    "DRG_019": Look(1.3, {"#748092": ("#71778f", "#898fa6", "#a9abbd"), "#c2c4bf": ("#cdd1db",), "#e8e7dc": ("#f7eccb",)}),
    "DRG_020": Look(1.3, {"#3b3646": ("#27243c", "#352a49", "#4b2f56"), "#906f83": ("#a44a78", "#8a4a86"), "#b18c9d": ("#d987a0",)}),
    "DRG_021": Look(1.25, {"#69755b": ("#4c756a", "#66917a", "#8aa67a"), "#a7b68e": ("#a2bf9f", "#c3cfa2"), "#dbdeac": ("#f2ebc4",)}),
    "DRG_022": Look(1.3, {"#9aa4ad": ("#8fa9cc", "#a4b9d3"), "#e1e9ed": ("#f6f4ee", "#e8eef4"), "#585e65": ("#51689a",)}),
    "DRG_023": Look(1.05, {"#8d6129": ("#a86a1c", "#b98b2c", "#5a4a8c"), "#cbae80": ("#f0cf74", "#f2dca4"), "#4d4b6d": ("#4a3f97",)}),
    "DRG_024": Look(1.3, {"#a47434": ("#c8702a", "#c98a34", "#b5562c"), "#e3bd71": ("#f6cf6c", "#f7dc98"), "#4a2b0f": ("#6b2a1c",)}),
    "DRG_025": Look(1.2, {"#848587": ("#737f8c", "#8f98a2", "#aa9aa3"), "#c8c0c5": ("#d2d5dc", "#ead9dc"), "#514948": ("#4f5263",)}),
    "DRG_026": Look(1.2, {"#316ea2": ("#1c3f7a", "#1f6695", "#2f9aa3"), "#72d9f0": ("#7fdcd0", "#e6efc9"), "#aca199": ("#e0c89a",)}),
    "DRG_027": Look(1.3, {"#c1685f": ("#b8413f", "#cf6350", "#e08d68"), "#b4b1ad": ("#f5e3c6",), "#99d6c4": ("#6fcabb", "#a2dcc2"), "#496e64": ("#23706f",)}),
    "DRG_028": Look(1.25, {"#135a88": ("#17386f", "#1a5788", "#1c7f96"), "#5796a0": ("#63a6b4",), "#b1ddde": ("#eef6ec",)}),
    "DRG_029": Look(1.2, {"#3d718d": ("#4a6f8a", "#638ca3", "#8aabb5"), "#87aeb8": ("#a9c3cc",), "#bfe1e6": ("#eff3f0",), "#c19f7d": ("#e6d3ae",)}),
    "DRG_030": Look(1.3, {"#0b4673": ("#171c44", "#1f2f5e", "#243f70"), "#499099": ("#4f9fb0",), "#88ddd9": ("#8ce6da",), "#68b6b7": ("#63bdc6",)}),
}
# Chỗ tối nhất ngả sang xanh tím chừng này (hai trục a, b của OKLab chia cho độ sáng).
COOL = np.array((0.05, -0.10))
# sRGB tuyến tính sang OKLab (Björn Ottosson).
CONES = np.array(((0.4122214708, 0.5363325363, 0.0514459929), (0.2119034982, 0.6806995451, 0.1073969566), (0.0883024619, 0.2817188376, 0.6299787005)))
AXES = np.array(((0.2104542553, 0.7936177850, -0.0040720468), (1.9779984951, -2.4285922050, 0.4505937099), (0.0259040371, 0.7827717662, -0.8086757660)))


def blend(name: str) -> None:
    path = DRAGONS / (name + ".glb")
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
    # Ô mí không thuộc lưới thân: coi như da ở tầm mắt.
    tile = TILES.get(name[-3:], TILE)
    rows, columns = np.mgrid[:paint.shape[0], :paint.shape[1]]
    lid = (np.hypot(columns - tile[0], rows - tile[1]) < tile[2] + 5) & ~used
    places[lid] = EYES[name[-3:]][0][:3]
    used |= lid
    paint[used] = recolor(paint[used], places[used], LOOKS[name])
    out = io.BytesIO()
    Image.fromarray(paint).save(out, "PNG")
    doc["asset"].setdefault("extras", {})[MARK] = 1
    picture["mimeType"] = "image/png"
    fit_lids.write(path, doc, data, {picture["bufferView"]: out.getvalue()})
    print(name, "đã phối màu")


def recolor(colors: np.ndarray, places: np.ndarray, look: Look) -> np.ndarray:
    """Màu mới của từng điểm da, theo màu cũ và chỗ của nó trên thân."""
    old = to_lab(colors)
    height = np.clip((places[:, 1] - 0.1) / (look.top - 0.1), 0, 1)
    if look.bands:
        waves = np.sin(places[:, 1] * 38 + 0.8 * np.sin(places[:, 0] * 5 + places[:, 2] * 4))
        height = np.clip(height + look.bands * waves, 0, 1)
    source = np.array([swatch(color) for color in look.colors])
    hue, source_hue = tint(old), tint(source)
    # Gần màu gốc nào thì theo màu mới của nó; xét sắc là chính, độ sáng chỉ phụ.
    away = ((hue[:, None] - source_hue) ** 2).sum(2) + 0.06 * (old[:, None, 0] - source[:, 0]) ** 2
    pull = 1 / (away + 4e-4) ** 2
    pull /= pull.sum(1, keepdims=True)
    fresh_hue, level = hue.copy(), np.zeros(len(old))
    for i, stops in enumerate(look.colors.values()):
        target = ramp(stops, height)
        fresh_hue += pull[:, i:i + 1] * (tint(target) - source_hue[i])
        level += pull[:, i] * target[:, 0] / source[i, 0]
    light = np.clip(old[:, 0] * level, 0, 0.985)
    fresh_hue += np.clip(np.median(light) - light, 0, 0.35)[:, None] * COOL
    return to_rgb(np.column_stack((light, fresh_hue * light[:, None])))


def ramp(stops: tuple[str, ...], height: np.ndarray) -> np.ndarray:
    """Màu ở mỗi độ cao (1 là lưng, 0 là chân)."""
    shades = np.array([swatch(color) for color in stops])
    steps = np.linspace(1, 0, len(stops))
    return np.stack([np.interp(height, steps[::-1], shades[::-1, k]) for k in range(3)], 1)


def swatch(color: str) -> np.ndarray:
    return to_lab(np.array([int(color[i:i + 2], 16) for i in (1, 3, 5)]))


def tint(shade: np.ndarray) -> np.ndarray:
    """Sắc không phụ thuộc độ sáng, để nét tối của cùng một màu vẫn được nhận ra."""
    return shade[..., 1:] / np.maximum(shade[..., :1], 0.05)


def to_lab(colors: np.ndarray) -> np.ndarray:
    part = colors / 255
    part = np.where(part <= 0.04045, part / 12.92, ((part + 0.055) / 1.055) ** 2.4)
    return np.cbrt(part @ CONES.T) @ AXES.T


def to_rgb(shade: np.ndarray) -> np.ndarray:
    part = np.clip((shade @ np.linalg.inv(AXES).T) ** 3 @ np.linalg.inv(CONES).T, 0, 1)
    part = np.where(part <= 0.0031308, part * 12.92, 1.055 * part ** (1 / 2.4) - 0.055)
    return (part * 255).round().astype(np.uint8)


if __name__ == "__main__":
    for dragon in sys.argv[1:] or LOOKS:
        blend(dragon)
