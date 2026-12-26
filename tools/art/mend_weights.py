"""Gắn lại những đỉnh bám nhầm xương ở rồng nhập từ .glb, để sừng, đuôi, cánh không bị kéo giãn khi rồng cử động.

Lúc gắn xương, mỗi đỉnh lấy xương gần nhất theo đường thẳng, nên đầu sừng vươn ra sau lại bám ngực hay cánh.
Ở đây mỗi xương tỏa "nhiệt" vào những đỉnh nó thấy được từ bên trong thân, rồi nhiệt lan theo mặt lưới (bone heat).
Đỉnh nào đang bám bộ phận khác hẳn với nhiệt nhận được thì lấy theo nhiệt; đỉnh đúng rồi thì giữ nguyên.
Hình lúc nghỉ, tên xương và clip không đổi. Chạy bao nhiêu lần cũng được.
Chạy: python tools/art/mend_weights.py DRG_002 [DRG_003 ...], bỏ trống là mọi loài.
"""
import json
import struct
import sys

import bpy  # noqa: F401  (mathutils đi kèm bpy)
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

import fit_lids
from fit_lids import DRAGONS, EYES, KINDS, WIDTH

# Lệch phần chia giữa các bộ phận quá chừng này là bám nhầm.
WRONG = 0.35
HEAD = ("head", "horns", "eyes", "lids")


def part_of(title: str) -> str:
    if title in HEAD:
        return "head"
    if title.startswith(("leg_", "fin_", "wing_")):
        return title.rsplit("_", 1)[0]
    if title.startswith("tail_") or title == "tip":
        return "tail"
    # Các đốt thân rắn vốn đã chia đúng; ở họ này chỉ có sừng và bờm là bám nhầm xuống thân.
    return "trunk"


def mend(name: str) -> None:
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
    item = doc["accessors"][doc["skins"][0]["inverseBindMatrices"]]
    start = doc["bufferViews"][item["bufferView"]].get("byteOffset", 0) + item.get("byteOffset", 0)
    rests = np.linalg.inv(np.frombuffer(data, np.float32, item["count"] * 16, start).reshape(-1, 4, 4).transpose(0, 2, 1))[:, :3, 3]
    fixed = None
    for level in range(3):
        parts = [part for node in doc["nodes"] if "mesh" in node and node["name"].endswith("_LOD%d" % level)
                 and node["name"].split("_")[0] not in ("Eyes", "Lids") for part in doc["meshes"][node["mesh"]]["primitives"]]
        if not parts:
            continue
        spots = np.concatenate([read(part["attributes"]["POSITION"]) for part in parts]).astype(float)
        if level == 0:
            count, corners = 0, []
            table = np.zeros((len(spots), len(joints)))
            for part in parts:
                bones, shares = read(part["attributes"]["JOINTS_0"]), read(part["attributes"]["WEIGHTS_0"])
                assert shares.dtype == np.float32
                for k in range(4):
                    np.add.at(table, (np.arange(len(bones)) + count, bones[:, k]), shares[:, k])
                corners.append(read(part["indices"]).reshape(-1, 3).astype(int) + count)
                count += len(bones)
            table, moved = weigh(spots, np.concatenate(corners), table, joints, rests, name)
            fixed = (spots, table)
            print(name, "gắn lại", moved, "trên", len(spots), "đỉnh")
        else:
            near = np.concatenate([np.argmin(((fixed[0][None] - piece[:, None]) ** 2).sum(2), axis=1) for piece in np.array_split(spots, 16)])
            table = fixed[1][near]
        best = np.argsort(-table, axis=1)[:, :4]
        shares = np.take_along_axis(table, best, 1)
        shares /= shares.sum(1, keepdims=True)
        count = 0
        for part in parts:
            bones, weights = read(part["attributes"]["JOINTS_0"]), read(part["attributes"]["WEIGHTS_0"])
            here = slice(count, count + len(bones))
            weights[:] = shares[here]
            bones[:] = np.where(shares[here] > 0, best[here], 0)
            count += len(bones)
    fit_lids.write(path, doc, data, {})


def weigh(spots, corners, table, joints, rests, name: str):
    places, same = np.unique(spots.round(4), axis=0, return_inverse=True)
    same = same.reshape(-1)
    first = np.zeros(len(places), int)
    first[same] = np.arange(len(spots))
    share = table[first]
    faces = same[corners]
    faces = faces[(faces[:, 0] != faces[:, 1]) & (faces[:, 1] != faces[:, 2]) & (faces[:, 0] != faces[:, 2])]
    edges = np.unique(np.sort(np.concatenate([faces[:, [0, 1]], faces[:, [1, 2]], faces[:, [2, 0]]]), axis=1), axis=0)
    edges = np.concatenate([edges, bridges(places, edges)])
    face = np.mean([eye[:3] for eye in EYES[name[-3:]]], axis=0)
    warm = heat(places, faces, edges, share, joints, rests, face)
    titles = [part_of(title) for title in joints]
    names = sorted(set(titles))
    columns = [[i for i, title in enumerate(titles) if title == part] for part in names]
    now, right = (np.stack([values[:, part].sum(1) for part in columns], 1) for values in (share, warm))
    gain = (right - now).argmax(1)
    lost = (now - right).max(1) > WRONG
    # Chân nằm sát ngực, hông nên nhiệt của chân lấn vào thân: đỉnh đang theo thân thì không chuyển sang chân.
    on_trunk = now[:, names.index("trunk")] > 0.3
    lost &= ~on_trunk | ~np.isin(gain, [i for i, title in enumerate(names) if title.startswith(("leg_", "fin_"))])
    if "tail" in names:
        # Gốc đuôi cũng lấn vào hông; chỉ tin khi nhiệt của đuôi gần như trọn vẹn.
        tail, trunk = names.index("tail"), names.index("trunk")
        lost &= (gain != tail) | (now[:, trunk] < 0.5) | (right[:, tail] > 0.85)
    # Đỉnh gắn lại đi hẳn theo bộ phận chính của nó, để tai và vây má quay cùng đầu.
    right = right ** 3
    keen = np.zeros_like(warm)
    for i, part in enumerate(columns):
        keen[:, part] = warm[:, part] / np.maximum(warm[:, part].sum(1, keepdims=True), 1e-9) * right[:, [i]]
    keen /= keen.sum(1, keepdims=True)
    fresh = np.where(lost[:, None], keen, share)
    # Vùng giáp ranh giữa phần giữ và phần gắn lại được làm mượt, để không còn bậc nào bị xé.
    near = lost.copy()
    for _ in range(3):
        for a, b in (edges.T, edges.T[::-1]):
            near[a[near[b]]] = True
    count = np.maximum(np.bincount(edges.reshape(-1), minlength=len(places)), 1)[:, None]
    for _ in range(6):
        total = np.zeros_like(fresh)
        np.add.at(total, edges[:, 0], fresh[edges[:, 1]])
        np.add.at(total, edges[:, 1], fresh[edges[:, 0]])
        fresh[near] = (0.5 * fresh + 0.5 * total / count)[near]
    return fresh[same], int(lost[same].sum())


def heat(places, faces, edges, share, joints, rests, face):
    """Trọng số theo nhiệt: L w + H (w - p) = 0, giải cho từng xương."""
    segments = bones(places, share, joints, rests, face)
    side = np.cross(places[faces[:, 1]] - places[faces[:, 0]], places[faces[:, 2]] - places[faces[:, 0]])
    normals = np.zeros_like(places)
    for k in range(3):
        np.add.at(normals, faces[:, k], side)
    normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-9)
    tree = BVHTree.FromPolygons([tuple(point) for point in places], faces.tolist())
    pull, want = np.zeros(len(places)), np.zeros((len(places), len(joints)))
    targets, gaps = [], []
    for start, end in segments:
        along = end - start
        t = np.clip(((places - start) @ along) / max(along @ along, 1e-9), 0, 1)
        targets.append(start + t[:, None] * along)
        gaps.append(np.linalg.norm(places - targets[-1], axis=1))
    gaps = np.stack(gaps, 1)
    # Chót xương phụ (mắt, mí) không giữ đỉnh nào của thân.
    for i, title in enumerate(joints):
        if title in ("eyes", "lids", "root"):
            gaps[:, i] = np.inf
    for i in range(len(places)):
        for bone in np.argsort(gaps[i])[:3]:
            way = targets[bone][i] - places[i]
            far = float(np.linalg.norm(way))
            if not np.isfinite(gaps[i, bone]) or way @ normals[i] > 0:
                continue
            origin = Vector(places[i] - normals[i] * 0.004)
            hit = tree.ray_cast(origin, Vector(way), max(far - 0.02, 0.001))[3]
            if hit is None:
                pull[i] = 1 / max(far, 0.02) ** 2
                want[i, bone] = 1
                break
    length = np.maximum(np.linalg.norm(places[edges[:, 0]] - places[edges[:, 1]], axis=1), 0.004)
    flow = 1 / length ** 2
    size = len(places)
    diagonal = np.bincount(edges[:, 0], flow, size) + np.bincount(edges[:, 1], flow, size) + pull + 1e-6

    def spread(w):
        out = diagonal[:, None] * w
        np.subtract.at(out, edges[:, 0], flow[:, None] * w[edges[:, 1]])
        np.subtract.at(out, edges[:, 1], flow[:, None] * w[edges[:, 0]])
        return out

    # Gradient liên hợp, mọi xương cùng lúc, có chuẩn hóa theo đường chéo.
    w = share.copy()
    rest = pull[:, None] * want - spread(w)
    guess = rest / diagonal[:, None]
    way = guess.copy()
    power = (rest * guess).sum(0)
    for _ in range(400):
        push = spread(way)
        step = power / np.maximum((way * push).sum(0), 1e-30)
        w += step * way
        rest -= step * push
        guess = rest / diagonal[:, None]
        after = (rest * guess).sum(0)
        way = guess + way * (after / np.maximum(power, 1e-30))
        power = after
        if np.abs(rest / diagonal[:, None]).max() < 1e-4:
            break
    w = np.clip(w, 0, 1)
    w /= np.maximum(w.sum(1, keepdims=True), 1e-9)
    # Đầu và sừng là một khối cứng: chia lại phần xương sừng theo độ cao như những đỉnh đầu vốn đã đúng.
    if "horns" in joints:
        head, horns = joints.index("head"), joints.index("horns")
        both = w[:, head] + w[:, horns]
        old = share[:, head] + share[:, horns]
        sure = (both > 0.5) & (old > 0.95)
        steps = np.linspace(places[sure, 1].min(), places[sure, 1].max(), 25)
        level = np.array([np.median(share[sure, horns][np.abs(places[sure, 1] - y) < 0.04]) if (np.abs(places[sure, 1] - y) < 0.04).any() else np.nan for y in steps])
        known = ~np.isnan(level)
        level = np.maximum.accumulate(np.interp(steps, steps[known], level[known]))
        part = np.interp(places[:, 1], steps, level)
        w[:, horns], w[:, head] = both * part, both * (1 - part)
    return w


def bones(places, share, joints, rests, face):
    """Đoạn thẳng của mỗi xương: tới khớp con, hoặc tới chỗ xa nhất của bộ phận nếu là xương cuối."""
    after = {}
    for i, title in enumerate(joints):
        stem, _, order = title.rpartition("_")
        nexts = {"upper": ("lower", "fore"), "thigh": ("shin",)}.get(order, ())
        if order.isdigit() and stem in ("tail", "spine"):
            # Đốt 01 của thân rắn đứng sát đầu; đuôi thì 01 sát hông.
            nexts = ("%02d" % (int(order) + 1),)
        found = [joints.index(stem + "_" + name) for name in nexts if stem + "_" + name in joints]
        if found:
            after[i] = rests[found[0]]
    for title, target in (("pelvis", "chest"), ("chest", "neck_01"), ("neck_01", "head"), ("tail_04", "tip"), ("spine_14", "tip")):
        if title in joints and target in joints:
            after[joints.index(title)] = rests[joints.index(target)]
    out = []
    for i, title in enumerate(joints):
        end = after.get(i)
        if title == "head":
            end = face
        elif title == "horns":
            end = rests[i]
        elif end is None:
            mine = share[:, i] > 0.9
            if title.startswith(("leg_", "fin_")):
                mine &= places[:, 1] < 0.12
                mine &= np.abs(places[:, 0] - rests[i][0]) < 0.2
                end = places[mine].mean(0) if mine.any() else rests[i] * (1, 0, 1)
            elif title.startswith("wing_") and mine.any():
                end = rests[i] + 0.8 * (places[mine][np.abs(places[mine, 0]).argmax()] - rests[i])
            else:
                end = rests[i]
        out.append((np.asarray(rests[i], float), np.asarray(end, float)))
    return out


def bridges(places, edges) -> np.ndarray:
    """Cạnh ảo nối các mảnh lưới rời vào mảnh gần nhất, để nhiệt lan được tới cả con."""
    owner = np.arange(len(places))
    while True:
        low = np.minimum(owner[edges[:, 0]], owner[edges[:, 1]])
        before = owner.copy()
        np.minimum.at(owner, edges[:, 0], low)
        np.minimum.at(owner, edges[:, 1], low)
        if (owner == before).all():
            break
    main = np.bincount(owner).argmax()
    joined = owner == main
    left = set(owner.tolist()) - {main}
    made = []
    while left:
        inside = np.nonzero(joined)[0]
        gaps = []
        for piece in left:
            own = np.nonzero(owner == piece)[0]
            far = ((places[own][:, None] - places[inside][None]) ** 2).sum(2)
            a, b = np.unravel_index(far.argmin(), far.shape)
            gaps.append((float(far[a, b]), int(own[a]), int(inside[b]), piece))
        gaps.sort()
        for _, a, b, piece in gaps[:max(1, len(gaps) // 3)]:
            made.append((a, b))
            joined |= owner == piece
            left.remove(piece)
    return np.array(made, int).reshape(-1, 2)


if __name__ == "__main__":
    for dragon in sys.argv[1:] or sorted(path.stem for path in DRAGONS.glob("DRG_*.glb")):
        # 016 được gắn xương tay từng đốt, không có đỉnh nào bám nhầm.
        if dragon != "DRG_016":
            mend(dragon)
