"""Giảm lưới một vật nhỏ hoặc kẻ địch dựng bằng Meshy (trứng, cây, đá, giàn giáo, trang trí, quái PvE) thành .glb cho game, dùng chung các bước với công trình.

Cần Blender 5.3 (hoặc `pip install bpy`):
    python tools/art/prepare_prop.py OakTree nguon.glb Client/art/props/OakTree.glb
Sau đó: godot --headless --path Client -s res://tools/import_buildings.gd -- OakTree
Kẻ địch: python tools/art/prepare_prop.py ENM_007 nguon.glb Client/art/enemies/ENM_007.glb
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
    "FallenTree": (1.9, 900, 512),
    # Đồ ngày lễ ở góc Nhà chính, mỗi lúc chỉ có một.
    "ChristmasTree": (1.35, 1600, 512),
    "PumpkinTrio": (1.4, 1200, 512),
    "TetBlossom": (1.25, 2400, 1024),
    "HeartBlossom": (1.15, 1400, 512),
    "StarLantern": (0.95, 800, 512),
    "BalloonGift": (0.75, 1200, 512),
    # Cờ của Nhà liên minh, dựng sẵn lên công trình (PROPS trong import_buildings.gd).
    "AllianceBanner": (0.52, 500, 512),
    # Vật cảnh hai bên sân đấu, mỗi vùng một món (BattleShore.SIDES).
    "Arena_forest": (2.5, 1600, 1024),
    "Arena_shore": (2.4, 1600, 1024),
    "Arena_cave": (2.5, 1500, 1024),
    "Arena_ridge": (2.8, 1800, 1024),
    "Arena_ruins": (2.5, 1700, 1024),
}
WRAPPED = {"TetBlossom": 0.012}
# Trang trí đảo: sáu loại trong mỗi bộ (hoa, cây, đèn, tượng, cờ, đá cảnh). Tượng đứng trên 2 × 2 ô, còn lại một ô.
DECOR = [(0.95, 900, 512), (1.0, 900, 512), (0.62, 800, 512), (1.9, 1400, 512), (0.62, 700, 512), (0.9, 500, 512)]
DECOR_SIZES = {"DEC_015": (0.95, 900, 512), "DEC_023": (0.95, 700, 512), "DEC_027": (0.8, 1000, 512)}
EGG = (0.8, 700, 512)
# Kẻ địch PvE đặt trong art/enemies: chiều cao (m) ngang hình nặn cũ để không đổi khung trận đánh; thân dài thì chặn ở FOE_LONG.
FOES = {
    "ENM_001": 1.0, "ENM_002": 1.45, "ENM_003": 1.4, "ENM_004": 1.1, "ENM_005": 1.55, "ENM_006": 1.5, "ENM_008": 0.98, "ENM_009": 1.3, "ENM_013": 1.7, "ENM_016": 1.45,
    "ENM_007": 1.45, "ENM_010": 1.5, "ENM_011": 1.1, "ENM_012": 1.3, "ENM_014": 1.55, "ENM_015": 1.5, "ENM_017": 1.6, "ENM_018": 1.4,
    "ENM_019": 1.75, "ENM_020": 1.6, "ENM_021": 1.35, "ENM_022": 1.75, "ENM_023": 1.6, "ENM_024": 1.7, "ENM_025": 1.75,
}
FOE_LONG = 2.3
# Loài bay lơ lửng: khoảng hở dưới chân (m).
HOVER = {"ENM_003": 0.2, "ENM_016": 0.12}
FOE = (3000, 1024)
# Người trên đảo cao bằng PersonModel.HEIGHT, kể cả mũ. Gắn xương ở bước sau bằng rig_person.py.
PERSON = (1.75, 2600, 512)
# Đồ cầm tay của nhân vật cốt truyện: đèn đò, cuộn sổ, gậy. Số đầu là chiều cao.
HELD = {"PER_P1": (0.3, 500, 256), "PER_P2": (0.24, 500, 256), "PER_P3": (1.15, 500, 256)}


def side_for(path, tall):
    """Cạnh đáy ứng với chiều cao mong muốn."""
    at = kit.points(kit.load(path, 1.0).data)
    return min(tall / (at[:, 2].max() - at[:, 2].min()), FOE_LONG)


def size_of(name, path):
    if name in FOES:
        return (side_for(path, FOES[name]), *FOE)
    if name.startswith("PER_"):
        tall, *rest = HELD.get(name, PERSON)
        return (side_for(path, tall), *rest)
    if name.startswith("Egg_"):
        return EGG
    if name.startswith("DEC_"):
        return DECOR_SIZES.get(name, DECOR[(int(name[4:]) - 1) % len(DECOR)])
    return SIZES[name]


if __name__ == "__main__":
    name, origin, target = sys.argv[1:4]
    side, triangles, picture = size_of(name, origin)
    kit.PICTURE = picture
    kit.VOXEL = WRAPPED.get(name, 0.0)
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
    for vertex in body.data.vertices:
        vertex.co.z += HOVER.get(name, 0.0)
    kit.export(body, target)
