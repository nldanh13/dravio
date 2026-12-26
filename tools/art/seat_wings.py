"""Gắn lại cánh, chân và đuôi của ba loài bị nhầm xương hàng loạt, để hai cánh khép, mở riêng từng bên.

Rồng 009: cả hai cánh cùng bám xương cánh trái. Rồng 021: nửa trong của cánh bám cổ, cả đuôi bám một đốt.
Rồng 026: chân sau bên phải bám hẳn vào hông.
mend_weights.py không sửa được vì cánh mỏng và xa xương nên không nhận đủ nhiệt; ở đây chia theo chỗ đứng của từng đỉnh.
Hình lúc nghỉ, tên xương không đổi. Chạy sau mend_weights.py, trước free_legs.py; mỗi tệp chỉ chạy một lần.
Chạy: python tools/art/seat_wings.py [DRG_009 DRG_021 DRG_026]
"""
import json
import struct
import sys

import numpy as np

import fit_lids
from fit_lids import DRAGONS, KINDS, WIDTH
from free_legs import ramp


def ember(spots: np.ndarray, table: np.ndarray, at) -> None:
    """Cánh nằm bên phải thân thì theo xương phải; cánh tay chia theo điểm soi gương ở cánh trái."""
    middle = 0.1
    left, fore = at("wing_l_upper"), at("wing_l_fore")
    right, far = at("wing_r_upper"), at("wing_r_fore")
    wing = table[:, [left, fore, right, far]].sum(1)
    here = (wing > 0) & (spots[:, 0] < middle)
    kept = np.nonzero((wing > 0.5) & ~here)[0]
    if len(kept) == 0 or not here.any():
        return
    ratio = (table[kept, fore] + table[kept, far]) / wing[kept]
    flipped = spots[here] * (-1, 1, 1) + (2 * middle, 0, 0)
    gaps = ((flipped[:, None] - spots[kept][None]) ** 2).sum(2)
    near = np.argsort(gaps, axis=1)[:, :6]
    share = ratio[near].mean(1)
    # Màng cánh phải đang chia nửa cho hông và ngực; trên lưng thì trả hẳn cho cánh.
    grip = np.where(spots[here, 1] > 0.8, np.maximum(ramp(wing[here], (0.1, 0.4)), wing[here]), wing[here])
    others = np.delete(np.arange(table.shape[1]), [left, fore, right, far])
    table[np.ix_(here, others)] *= ((1 - grip) / np.maximum(1 - wing[here], 1e-9))[:, None]
    wing[here] = grip
    table[here, right], table[here, far] = wing[here] * (1 - share), wing[here] * share
    table[here, left] = table[here, fore] = 0
    # Hàng gai giữa lưng không thuộc cánh nào.
    apart = ramp(np.abs(spots[:, 0] - 0.07), (0.05, 0.13))
    for bone in (left, fore, right, far):
        table[:, at("chest")] += table[:, bone] * (1 - apart)
        table[:, bone] *= apart


def gale(spots: np.ndarray, table: np.ndarray, at) -> None:
    out = np.abs(spots[:, 0])
    grip = ramp(out, (0.15, 0.29)) * ramp(spots[:, 1], (0.42, 0.52)) * (spots[:, 2] > 0.1)
    fore = ramp(out, (0.4, 0.62))
    table *= (1 - grip)[:, None]
    for side, own in (("l", spots[:, 0] > 0), ("r", spots[:, 0] <= 0)):
        for title in ("upper", "lower"):
            table[:, at("wing_%s_%s" % (side, title))] *= own
        table[own, at("wing_%s_upper" % side)] += (grip * (1 - fore))[own]
        table[own, at("wing_%s_lower" % side)] += (grip * fore)[own]
    bones = [at("tail_01"), at("tail_02"), at("tip")]
    # Hông và lông đuôi quét sát đất cũng dính vào chân; phía sau ống chân thì không có gì của chân.
    legs = [at("leg_%s_%s" % (side, title)) for side in "lr" for title in ("thigh", "shin")]
    back = -spots[:, 2] - 0.8 * np.maximum(spots[:, 1] - 0.2, 0)
    behind, far = ramp(back, (-0.02, 0.08)), ramp(-spots[:, 2], (0.2, 0.35))
    stray = table[:, legs].sum(1) * behind
    table[:, at("pelvis")] += stray * (1 - far)
    tail = table[:, bones].sum(1) + stray * far
    table[:, legs] *= (1 - behind)[:, None]
    second, tip = ramp(-spots[:, 2], (0.42, 0.56)), ramp(-spots[:, 2], (0.62, 0.78))
    table[:, bones] = tail[:, None] * np.stack([1 - second, second * (1 - tip), second * tip], 1)


def tide(spots: np.ndarray, table: np.ndarray, at) -> None:
    upper, lower = at("fin_hr_upper"), at("fin_hr_lower")
    own = [at("pelvis"), upper, lower]
    held = table[:, own].sum(1)
    x, y, z = spots.T
    side = 1 - ramp(y, (0.2, 0.26)) * (1 - ramp(-x, (0.02, 0.14)))
    grip = side * (1 - ramp(y, (0.26, 0.5))) * ramp(-z, (0.06, 0.15)) * ramp(z, (-0.5, -0.43)) * (x < 0.12)
    shin = 1 - ramp(y, (0.13, 0.29))
    table[:, own] = held[:, None] * np.stack([1 - grip, grip * (1 - shin), grip * shin], 1)


def seat(name: str, fix) -> None:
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
    for node in doc["nodes"]:
        if "mesh" not in node or node["name"].split("_")[0] in ("Eyes", "Lids"):
            continue
        for part in doc["meshes"][node["mesh"]]["primitives"]:
            spots = read(part["attributes"]["POSITION"]).astype(float)
            bones, weights = read(part["attributes"]["JOINTS_0"]), read(part["attributes"]["WEIGHTS_0"])
            table = np.zeros((len(bones), len(joints)))
            np.add.at(table, (np.arange(len(bones))[:, None], bones.astype(int)), weights)
            fix(spots, table, joints.index)
            best = np.argsort(-table, axis=1)[:, :4]
            shares = np.take_along_axis(table, best, 1)
            shares /= shares.sum(1, keepdims=True)
            weights[:] = shares
            bones[:] = np.where(shares > 0, best, 0)
    fit_lids.write(path, doc, data, {})
    print(name, "đã gắn lại")


FIXES = {"DRG_009": ember, "DRG_021": gale, "DRG_026": tide}

if __name__ == "__main__":
    for dragon in sys.argv[1:] or FIXES:
        seat(dragon, FIXES[dragon])
