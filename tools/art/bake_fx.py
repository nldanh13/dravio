"""Nướng hình 3D thành ảnh nhiều khung cho hiệu ứng trận (Client/assets/fx). Màu do shader nhuộm theo nguyên tố.
crystal, crag là khối có mặt phẳng (R: có khối, G: độ sáng từng mặt, B: cạnh sắc).
Chạy: python3 tools/art/bake_fx.py Client/assets/fx [crystal crag]    Cần numpy, opencv-python-headless."""
import sys
import cv2
import numpy as np


def solid(shapes, size, side=384):
    """Vẽ các khối lồi có mặt phẳng, nhìn chếch xuống như camera trận. Mỗi khối là danh sách mặt (pháp tuyến, độ xa) và gốc.
    R: có khối, G: độ sáng từng mặt, B: cạnh sắc."""
    y, x = np.mgrid[0:side, 0:side].astype(np.float32)
    x, y = (x / side - 0.5) * 2, (0.88 - y / side) * 2
    pitch = np.deg2rad(28)
    right, up, back = np.array([1, 0, 0]), np.array([0, np.cos(pitch), -np.sin(pitch)]), np.array([0, np.sin(pitch), np.cos(pitch)])
    lamp = np.array([-0.55, 0.7, 0.45])
    lamp = lamp / np.linalg.norm(lamp)
    top = np.full_like(x, -1e6)
    body, lit, rim = np.zeros_like(x), np.zeros_like(x), np.zeros_like(x)
    for normals, reach, root in shapes:
        ox, oy, oz = (x * right[i] + y * up[i] - root[i] for i in range(3))
        near, far = np.full_like(x, 1e6), np.full_like(x, -1e6)
        runner, shade = np.full_like(x, 1e6), np.zeros_like(x)
        for n, d in zip(normals, reach):
            along = float(n @ back)
            left = d - (ox * n[0] + oy * n[1] + oz * n[2])
            if abs(along) < 1e-5:
                near = np.where(left < 0, -1e6, near)
                continue
            z = left / along
            if along > 0:
                first = z < near
                runner = np.where(first, near, np.minimum(runner, z))
                shade = np.where(first, 0.5 + 0.5 * float(n @ lamp), shade)
                near = np.where(first, z, near)
            else:
                far = np.maximum(far, z)
        # Phần chìm dưới đất không vẽ.
        high = oy + near * back[1] + root[1]
        on = (near > far) & (high > 0) & (near > top)
        top = np.where(on, near, top)
        body = np.where(on, 1.0, body)
        lit = np.where(on, shade * (0.72 + 0.28 * np.clip(high / 0.7, 0, 1)), lit)
        rim = np.where(on, np.clip(1 - (runner - near) / 0.022, 0, 1) + np.clip(1 - (near - far) / 0.03, 0, 1), rim)
    im = np.dstack([np.clip(rim, 0, 1), lit, body]).astype(np.float32)
    im = cv2.resize(im, size, interpolation=cv2.INTER_AREA)
    im[..., :2] /= np.maximum(im[..., 2:], 0.02)
    return np.clip(im, 0, 1)


def spike(rng, root, lean, tall, wide, sides, sharp):
    """Một mũi nhọn nhiều mặt: thân lăng trụ hơi thon, đầu vát."""
    axis = np.array([lean[0], 1.0, lean[1]])
    axis /= np.linalg.norm(axis)
    u = np.cross(axis, [0.3, 0.1, 1.0])
    u /= np.linalg.norm(u)
    v = np.cross(axis, u)
    normals, reach = [], []
    turn = rng.uniform(0, 6)
    for i in range(sides):
        a = turn + i * 2 * np.pi / sides + rng.uniform(-0.12, 0.12)
        out = u * np.cos(a) + v * np.sin(a)
        for slope, at in ((0.09, 0.0), (sharp, 1.0)):
            n = out + axis * slope
            size = np.linalg.norm(n)
            tip = tall * rng.uniform(0.9, 1.0)
            d = wide * rng.uniform(0.85, 1.05) if at == 0 else tip * slope
            normals.append(n / size)
            reach.append(d / size)
    return normals, reach, root


def grown(seed, sides, sharp, slim, count):
    frames = []
    for n in range(9):
        rng = np.random.default_rng(seed)
        shapes = []
        for i in range(count):
            a = i * 2.399 + 0.6
            far = 0.0 if i == 0 else 0.16 + 0.36 * ((i * 0.37) % 1.0)
            tall = (1.32 if i == 0 else 1.05 - far * 1.1) * rng.uniform(0.85, 1.1)
            own = np.clip((n + 1) / 8 * 1.5 - far * 0.8, 0, 1)
            y = own - 1
            grow = max(0.02, 1 + 2.7 * y ** 3 + 1.7 * y * y)
            root = np.array([np.cos(a) * far, 0, np.sin(a) * far * 0.8])
            lean = (np.cos(a) * far * 1.25 + rng.uniform(-0.06, 0.06), np.sin(a) * far * 0.9)
            shapes.append(spike(rng, root, lean, tall * grow, tall * slim * rng.uniform(0.85, 1.2) * min(1, grow + 0.2), sides, sharp))
        frames.append(solid(shapes, (192, 192)))
    return frames, 3


def crystal():
    """Cụm tinh thể băng trồi lên."""
    return grown(2, 6, 0.42, 0.135, 11)


def crag():
    """Mỏm đá trồi lên."""
    return grown(12, 5, 0.75, 0.26, 9)


if __name__ == "__main__":
    for name in sys.argv[2:] or ["crystal", "crag"]:
        frames, cols = globals()[name]()
        h, w = frames[0].shape[:2]
        rows = -(-len(frames) // cols)
        sheet = np.zeros((rows * h, cols * w, 3), np.float32)
        for i, im in enumerate(frames):
            sheet[(i // cols) * h:(i // cols + 1) * h, (i % cols) * w:(i % cols + 1) * w] = im
        cv2.imwrite(f"{sys.argv[1]}/{name}.png", np.clip(sheet * 255, 0, 255).astype(np.uint8))
        print(name, sheet.shape, len(frames))
