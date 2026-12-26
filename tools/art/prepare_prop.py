"""Giảm lưới một vật nhỏ dựng bằng Meshy (trứng, cây, đá, giàn giáo) thành .glb cho game, dùng chung các bước với công trình.

Cần Blender 5.3 (hoặc `pip install bpy`):
    python tools/art/prepare_prop.py OakTree nguon.glb Client/art/props/OakTree.glb
Sau đó: godot --headless --path Client -s res://tools/import_buildings.gd -- OakTree
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import prepare_building as kit

# Cạnh đáy dài nhất (m), số tam giác, cạnh ảnh (px).
SIZES = {
    "Scaffold_2": (1.9, 1800, 512),
    "Scaffold_3": (2.9, 2600, 1024),
    # Nhiều thanh mảnh nhất; ít hơn thì thanh gỗ rách thành mảnh nhọn. Cả đảo chỉ có một Nhà chính.
    "Scaffold_5": (4.9, 7000, 1024),
    "OakTree": (1.9, 1000, 512),
    "PineTree": (1.5, 900, 512),
    "FlowerBush": (0.95, 600, 512),
    "MossyRock": (1.9, 700, 512),
    "FenceLantern": (1.9, 900, 512),
    "ShoreDock": (2.9, 2200, 1024),
    "TreasureChest": (0.9, 1000, 512),
}
EGG = (0.8, 700, 512)



if __name__ == "__main__":
    name, origin, target = sys.argv[1:4]
    side, triangles, picture = EGG if name.startswith("Egg_") else SIZES[name]
    kit.PICTURE = picture
    # Giàn giáo có nền đất như công trình; vật khác đứng thẳng trên cỏ.
    grounded = name.startswith("Scaffold_")
    if not grounded:
        kit.melt_edge = lambda *given: None
    source = kit.load(origin, side)
    body = kit.reduce(source, name, triangles)
    kit.unwrap(body)
    color, open_air = kit.bake(source, body, side)
    kit.paint(body, color, open_air)
    if grounded:
        kit.lay_rim(body)
    kit.export(body, target)
