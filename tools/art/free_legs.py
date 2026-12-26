"""Cho đùi, vai của rồng nhập từ .glb cử động theo chân, để chân co duỗi ở hông và gối thay vì uốn như que cao su.

Lúc gắn xương, trọng số chân tan dần từ bàn chân lên hông: bắp đùi dính vào thân, bàn chân lại đi nửa theo đùi.
Ở đây phần chia được làm rõ lại: từ hông xuống theo hẳn chân, từ gối xuống theo hẳn cẳng, chỗ khớp vẫn chuyển mượt.
Hình lúc nghỉ, tên xương không đổi. Chạy sau mend_weights.py, trước paint_eyes.py, và mỗi tệp chỉ chạy một lần.
Chạy: python tools/art/free_legs.py DRG_002 [DRG_003 ...], bỏ trống là mọi loài có chân hoặc vây.
"""
import json
import struct
import sys

import numpy as np

import fit_lids
from fit_lids import DRAGONS, KINDS, WIDTH

# Phần chân nắm ở một đỉnh: dưới mức đầu thì trả hết cho thân, trên mức sau thì chân giữ trọn.
LEG = (0.03, 0.42)
# Trong phần của chân, cẳng nắm chừng nào: khớp gối nằm giữa hai mức này.
SHIN = (0.32, 0.66)


def ramp(x: np.ndarray, ends: tuple) -> np.ndarray:
    t = np.clip((x - ends[0]) / (ends[1] - ends[0]), 0, 1)
    return t * t * (3 - 2 * t)


def free(name: str) -> None:
    path = DRAGONS / (name + ".glb")
    raw = path.read_bytes()
    size = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + size])
    data = bytearray(raw[28 + size:])

    def read(index: int) -> np.ndarray:
        item = doc["accessors"][index]
        start = doc["bufferViews"][item["bufferView"]].get("byteOffset", 0) + item.get("byteOffset", 0)
        return np.frombuffer(data, KINDS[item["componentType"]], item["count"] * WIDTH[item["type"]], start).reshape(-1, WIDTH[item["type"]])

    joints = [doc["nodes"][i]["name"] for i in doc["skins"][0]["joints"]]
    legs = [(i, joints.index(low)) for i, title in enumerate(joints) if title.startswith(("leg_", "fin_"))
            for low in (title.replace("_upper", "_lower").replace("_thigh", "_shin"),) if low != title and low in joints]
    if not legs:
        return
    moved = 0
    for node in doc["nodes"]:
        if "mesh" not in node or node["name"].split("_")[0] in ("Eyes", "Lids"):
            continue
        for part in doc["meshes"][node["mesh"]]["primitives"]:
            bones, weights = read(part["attributes"]["JOINTS_0"]), read(part["attributes"]["WEIGHTS_0"])
            rows = np.arange(len(bones))[:, None]
            table = np.zeros((len(bones), len(joints)))
            np.add.at(table, (rows, bones.astype(int)), weights)
            table /= np.maximum(table.sum(1, keepdims=True), 1e-9)
            fresh = table.copy()
            owned = np.stack([table[:, upper] + table[:, lower] for upper, lower in legs], 1)
            total = owned.sum(1)
            # Đỉnh giữa hai chân chia theo phần cũ; mức nắm tính trên tổng để hai chân không giành nhau.
            grip = ramp(total, LEG)
            for k, (upper, lower) in enumerate(legs):
                mine = grip * owned[:, k] / np.maximum(total, 1e-9)
                shin = ramp(table[:, lower] / np.maximum(owned[:, k], 1e-9), SHIN)
                fresh[:, upper], fresh[:, lower] = mine * (1 - shin), mine * shin
            used = [i for pair in legs for i in pair]
            rest = np.delete(np.arange(len(joints)), used)
            left = table[:, rest].sum(1)
            fresh[:, rest] *= ((1 - grip) / np.maximum(left, 1e-9))[:, None]
            # Đỉnh vốn chỉ theo chân mà nay chưa đủ phần thì giữ nguyên cho chân.
            fresh /= np.maximum(fresh.sum(1, keepdims=True), 1e-9)
            best = np.argsort(-fresh, axis=1)[:, :4]
            shares = np.take_along_axis(fresh, best, 1)
            shares /= shares.sum(1, keepdims=True)
            weights[:] = shares
            bones[:] = np.where(shares > 0, best, 0)
            if node["name"].endswith("_LOD0"):
                moved += int((np.abs(fresh - table).max(1) > 0.1).sum())
    fit_lids.write(path, doc, data, {})
    print(name, "chỉnh", moved, "đỉnh ở", len(legs), "chân")


if __name__ == "__main__":
    for dragon in sys.argv[1:] or sorted(path.stem for path in DRAGONS.glob("DRG_*.glb")):
        free(dragon)
