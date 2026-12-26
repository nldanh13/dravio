"""Nhuộm lại quần áo và mũ của hai thủ lĩnh cho trang phục ngày lễ; mặt, tóc và da giữ nguyên.

    python tools/art/dress_person.py
Đọc Client/art/people/PER_01.glb và PER_02.glb, ghi PER_0x_<ngày lễ>.png cạnh đó. Chạy import_people.gd sau cùng.
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy
import numpy as np
import prepare_building as kit

FOLDER = Path(__file__).resolve().parents[2] / "Client/art/people"
# Áo hoặc váy, dải mũ, mũ, quần, lá trên áo; None là giữ màu cũ.
LOOKS = {
    "tet": ("d8392f", "ffd34f", None, "7d2a22", "ffd34f"),
    "halloween": ("6a52a8", "f0a13a", "4a3d78", "3c3160", "f0a13a"),
    "christmas": ("d43f35", "f7f3ea", "d43f35", "2f7d4f", "f7f3ea"),
}


def dye(color, mask, wanted):
    """Đổi sang màu mới mà giữ đậm nhạt đã vẽ."""
    if wanted is None or not mask.any():
        return
    tone = np.array([int(wanted[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255
    light = color.max(-1)
    color[mask] = np.clip(tone * (light[mask] / np.median(light[mask]))[:, None], 0, 1)


def parts(name, color, height):
    r, g, b = np.maximum(color[..., 0], 1e-3), np.maximum(color[..., 1], 1e-3), color[..., 2]
    on_hat, on_body = height > 1.25, height < 0.99
    straw = (height > 1.05) & (g / r > 0.7) & (b / g < 0.73) & (r > 0.4)  # vành mũ sau gáy thấp ngang tai
    teal = b > r * 1.1
    if name == "PER_01":
        band = on_hat & (g / r < 0.68) & (b / g < 0.68) & (r > 0.5)
        return on_body & (g / r < 0.68) & (b / g > 0.82) & (r > 0.35), band, straw, None, None
    leaf = on_body & (height > 0.5) & (g > r * 1.06)
    shirt = on_body & (height > 0.47) & (g / r > 0.86) & (b / r > 0.72) & ~leaf & (r > 0.4)
    return shirt, on_hat & teal, straw, on_body & (height <= 0.5) & teal, leaf


def main():
    for name in ("PER_01", "PER_02"):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=str(FOLDER / (name + ".glb")))
        body = next(o for o in bpy.data.objects if o.type == "MESH" and o.data.materials)
        picture = next(n.image for n in body.data.materials[0].node_tree.nodes if n.type == "TEX_IMAGE")
        side = picture.size[0]
        pixels = np.empty(side * side * 4, np.float32)
        picture.pixels.foreach_get(pixels)
        plain = pixels.reshape(side, side, 4)
        kit.BAKE = side
        height = kit.places(body)[..., 2]
        # Viền nới quanh mảnh UV thuộc về mảnh gần nhất.
        for _ in range(6):
            for way in ((0, 1), (0, -1), (1, 0), (-1, 0)):
                near = np.roll(height, way, (0, 1))
                height = np.where(np.isnan(height), near, height)
        height = np.nan_to_num(height, nan=1.1)
        for feast, tones in LOOKS.items():
            made = plain.copy()
            for mask, tone in zip(parts(name, plain[..., :3], height), tones):
                if mask is not None:
                    face = made[..., :3]
                    dye(face, mask, tone)
                    made[..., :3] = face
            out = bpy.data.images.new(feast, side, side, alpha=False)
            out.pixels.foreach_set(made.ravel())
            out.filepath_raw = str(FOLDER / f"{name}_{feast}.png")
            out.file_format = "PNG"
            out.save()


main()
