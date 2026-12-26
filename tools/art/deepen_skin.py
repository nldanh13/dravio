"""Làm da rồng nhập từ .glb có khối hơn, chỉ bằng nét vẽ sẵn có: vảy nổi khỏi kẽ, sừng, gai, móng sáng dần về ngọn.

Không thêm hình khối, không thêm việc cho máy: mọi thứ nướng vào ảnh màu. Lưới, xương và clip giữ nguyên.
 1. Nét vẽ: tăng tương phản ở cỡ vảy, con nào đã rõ thì tăng ít. Chỗ tối ngả lạnh, chỗ sáng ngả ấm.
 2. Hình khối: tối ở chỗ khuất (nách, dưới cằm, kẽ gai), sáng ở gờ và đầu nhọn, bụng dưới tối nhẹ.
Mỗi tệp chỉ chạy được một lần, trước fit_lids.py và paint_eyes.py.
Chạy: python tools/art/deepen_skin.py DRG_002 [DRG_003 ...], bỏ trống là mọi loài chưa làm.
"""
import io
import json
import math
import struct
import sys
from pathlib import Path

import bpy  # noqa: F401  (mathutils đi kèm bpy)
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from PIL import Image

import fit_lids
from fit_lids import DRAGONS, KINDS, WIDTH

MARK = "deepened"
# Độ tương phản muốn có ở cỡ vảy (nét ở phân vị 75), và mức tăng tối thiểu, tối đa.
CRISP, LEAST, MOST = 0.11, 0.15, 1.4
RAYS, REACH = 48, 0.3
SHADE = np.array((0.70, 0.74, 0.92))
LIGHT = np.array((1.0, 0.95, 0.80))


def deepen(name: str) -> None:
    path = DRAGONS / (name + ".glb")
    raw = path.read_bytes()
    size = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + size])
    data = bytearray(raw[28 + size:])
    if doc["asset"].get("extras", {}).get(MARK):
        print(name, "đã làm rồi, bỏ qua")
        return

    def read(index: int) -> np.ndarray:
        item = doc["accessors"][index]
        start = doc["bufferViews"][item["bufferView"]].get("byteOffset", 0) + item.get("byteOffset", 0)
        return np.frombuffer(data, KINDS[item["componentType"]], item["count"] * WIDTH[item["type"]], start).reshape(-1, WIDTH[item["type"]])

    look = doc["materials"][0]["pbrMetallicRoughness"]
    picture = doc["images"][doc["textures"][look["baseColorTexture"]["index"]]["source"]]
    view = doc["bufferViews"][picture["bufferView"]]
    start = view.get("byteOffset", 0)
    paint = np.array(Image.open(io.BytesIO(bytes(data[start:start + view["byteLength"]]))).convert("RGB")).astype(np.float32) / 255
    spots, uv, corners = fit_lids.body(doc, read, 0)
    forms = np.stack(shape(spots.astype(float), corners), 1)
    baked, used = spread(forms, uv, corners, paint.shape[0])
    dark, ridge, under = (baked[:, :, i] for i in range(3))

    tone = paint @ np.array((0.299, 0.587, 0.114), np.float32)
    fine, wide = tone - blur(tone, used, 2.2), tone - blur(tone, used, 8)
    now = float(np.percentile(np.abs(wide[used]), 75))
    gain = float(np.clip((CRISP - now) / max(now, 0.01), LEAST, MOST))
    detail = np.clip(0.55 * gain * fine + gain * wide, -0.2, 0.14)
    level = np.clip((tone + detail) / np.maximum(tone, 0.02), 0.45, 1.45)
    fresh = paint * level[:, :, None]
    # Kẽ sẫm giữ màu đậm thay vì xám đi.
    grey = (fresh @ np.array((0.299, 0.587, 0.114), np.float32))[:, :, None]
    fresh = grey + (fresh - grey) * (1 + 0.9 * np.clip(-detail * 4, 0, 0.5) + 0.06)[:, :, None]
    deep = np.clip(0.62 * dark + 0.16 * under, 0, 0.6)[:, :, None]
    fresh = fresh * (1 - deep * (1 - SHADE * 0.42))
    glow = np.clip(ridge, 0, 1)[:, :, None] * 0.44
    fresh = fresh + (LIGHT - fresh) * glow * np.clip(fresh.max(2, keepdims=True) * 1.3, 0.25, 1)
    fresh = np.where(used[:, :, None], fresh, paint)
    out = io.BytesIO()
    Image.fromarray((np.clip(fresh, 0, 1) * 255).round().astype(np.uint8)).save(out, "PNG")
    doc["asset"].setdefault("extras", {})[MARK] = 1
    picture["mimeType"] = "image/png"
    fit_lids.write(path, doc, data, {picture["bufferView"]: out.getvalue()})
    print(name, "tương phản %.3f, tăng %.2f" % (now, gain))


def shape(spots, corners):
    """Ở mỗi đỉnh: độ khuất, độ nhô (gờ và đầu nhọn), và mặt úp xuống đất."""
    # Đỉnh bị tách ở đường nối UV được gộp lại theo chỗ đứng.
    places, same = np.unique(spots.round(4), axis=0, return_inverse=True)
    same = same.reshape(-1)
    faces = same[corners]
    faces = faces[(faces[:, 0] != faces[:, 1]) & (faces[:, 1] != faces[:, 2]) & (faces[:, 0] != faces[:, 2])]
    side = np.cross(places[faces[:, 1]] - places[faces[:, 0]], places[faces[:, 2]] - places[faces[:, 0]])
    normals = np.zeros_like(places)
    for k in range(3):
        np.add.at(normals, faces[:, k], side)
    normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-9)
    edges = np.unique(np.sort(np.concatenate([faces[:, [0, 1]], faces[:, [1, 2]], faces[:, [2, 0]]]), axis=1), axis=0)
    edges = np.concatenate([edges, edges[:, ::-1]])
    way = places[edges[:, 1]] - places[edges[:, 0]]
    way /= np.maximum(np.linalg.norm(way, axis=1, keepdims=True), 1e-9)
    bend, count = np.zeros(len(places)), np.zeros(len(places))
    np.add.at(bend, edges[:, 0], -(way * normals[edges[:, 0]]).sum(1))
    np.add.at(count, edges[:, 0], 1)
    bend /= np.maximum(count, 1)
    tree = BVHTree.FromPolygons([tuple(p) for p in places], faces.tolist())
    # Tia rải đều trên nửa cầu, dày ở hướng thẳng.
    turn = np.arange(RAYS) * math.pi * (3 - math.sqrt(5))
    tall = np.sqrt(1 - (np.arange(RAYS) + 0.5) / RAYS)
    flat = np.sqrt(1 - tall ** 2)
    dark = np.zeros(len(places))
    for i, (point, normal) in enumerate(zip(places, normals)):
        across = np.cross(normal, (1.0, 0, 0) if abs(normal[0]) < 0.8 else (0, 1.0, 0))
        across /= max(np.linalg.norm(across), 1e-9)
        ways = np.outer(flat * np.cos(turn), across) + np.outer(flat * np.sin(turn), np.cross(normal, across)) + np.outer(tall, normal)
        origin = Vector(point + normal * 0.006)
        for way in ways:
            far = tree.ray_cast(origin, Vector(way), REACH)[3]
            if far is not None:
                dark[i] += 1 - far / REACH
    dark /= RAYS
    ridge = np.clip((bend - 0.4) / 0.35, 0, 1) * (1 - np.clip(dark * 2, 0, 1))
    dark = np.clip((dark - 0.08) / 0.5, 0, 1) + 0.25 * np.clip((-bend - 0.05) / 0.4, 0, 1)
    under = np.clip(-normals[:, 1], 0, 1)
    return dark[same], ridge[same], under[same]


def spread(values, uv, corners, size: int):
    """Trải giá trị ở đỉnh ra ảnh màu, dư hai điểm ảnh ngoài mép mỗi mảnh UV."""
    out = np.zeros((size, size, values.shape[1]), np.float32)
    best = np.full((size, size), -9.0, np.float32)
    for face in corners:
        a, b, c = uv[face] * size - 0.5
        area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if abs(area) < 1e-6:
            continue
        low = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 2, 0)
        high = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 3, size)
        u, v = np.meshgrid(np.arange(low[0], high[0]), np.arange(low[1], high[1]))
        s = ((u - a[0]) * (c[1] - a[1]) - (v - a[1]) * (c[0] - a[0])) / area
        t = ((b[0] - a[0]) * (v - a[1]) - (b[1] - a[1]) * (u - a[0])) / area
        inside = np.minimum(np.minimum(s, t), 1 - s - t)
        reach = max(np.hypot(*(b - a)), np.hypot(*(c - a)), np.hypot(*(c - b)))
        depth = np.minimum(inside * abs(area) / reach, 0)
        spot = (slice(low[1], high[1]), slice(low[0], high[0]))
        better = (depth > -2.2) & (depth > best[spot])
        s, t = np.clip(s, 0, 1)[:, :, None], np.clip(t, 0, 1)[:, :, None]
        blend = np.clip(1 - s - t, 0, 1) * values[face[0]] + s * values[face[1]] + t * values[face[2]]
        best[spot][better] = depth[better]
        out[spot][better] = blend[better]
    return out, best > -9


def blur(tone, used, radius: float):
    """Làm mờ trong từng mảnh UV, không kéo màu nền trống vào."""
    reach = math.ceil(radius * 3)
    weights = np.exp(-0.5 * (np.arange(-reach, reach + 1) / radius) ** 2).astype(np.float32)
    weights /= weights.sum()

    def soft(values):
        for axis in (0, 1):
            values = sum(weight * np.roll(values, k - reach, axis) for k, weight in enumerate(weights))
        return values

    return soft(tone * used) / np.maximum(soft(used.astype(np.float32)), 0.02)


if __name__ == "__main__":
    for dragon in sys.argv[1:] or sorted(path.stem for path in DRAGONS.glob("DRG_*.glb")):
        deepen(dragon)
