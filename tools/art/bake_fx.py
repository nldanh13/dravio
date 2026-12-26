"""Nướng hình 3D thành ảnh nhiều khung cho hiệu ứng trận (Client/assets/fx). Màu do shader nhuộm theo nguyên tố.
jet, burst là mô phỏng lửa ba chiều (R: độ đục, G: nhiệt, B: ánh sáng còn lọt tới từ phía trên).
crystal, crag là khối có mặt phẳng (R: có khối, G: độ sáng từng mặt, B: cạnh sắc).
Chạy: python3 tools/art/bake_fx.py Client/assets/fx [jet burst crystal crag]    Cần numpy, scipy, numba, opencv-python-headless. jet và burst mất khoảng hai phút mỗi cái."""
import sys
import cv2
import numpy as np
import scipy.fft as sf
import scipy.ndimage as nd
from numba import njit, prange


@njit(parallel=True, fastmath=True)
def advect(fields, u, v, w, dt, wall):
    """Cuốn mọi trường theo dòng chảy: nhìn ngược dt giây xem chất ở đây từ đâu tới."""
    n, depth, height, width = fields.shape
    out = np.empty_like(fields)
    for z in prange(depth):
        for y in range(height):
            for x in range(width):
                px = min(max(x - u[z, y, x] * dt, 0.0), width - 1.001)
                py = min(max(y - v[z, y, x] * dt, 0.0), height - 1.001)
                pz = min(max(z - w[z, y, x] * dt, 0.0), depth - 1.001)
                i, j, k = int(px), int(py), int(pz)
                a, b, c = px - i, py - j, pz - k
                for q in range(n):
                    f = fields[q]
                    near = (1 - b) * ((1 - a) * f[k, j, i] + a * f[k, j, i + 1]) + b * ((1 - a) * f[k, j + 1, i] + a * f[k, j + 1, i + 1])
                    far = (1 - b) * ((1 - a) * f[k + 1, j, i] + a * f[k + 1, j, i + 1]) + b * ((1 - a) * f[k + 1, j + 1, i] + a * f[k + 1, j + 1, i + 1])
                    out[q, z, y, x] = wall[z, y, x] * ((1 - c) * near + c * far)
    return out


@njit(parallel=True, fastmath=True)
def confine(u, v, w, force):
    """Giữ các xoáy nhỏ khỏi bị tan mất."""
    depth, height, width = u.shape
    cx, cy, cz, size = np.zeros_like(u), np.zeros_like(u), np.zeros_like(u), np.zeros_like(u)
    for z in prange(1, depth - 1):
        for y in range(1, height - 1):
            for x in range(1, width - 1):
                cx[z, y, x] = 0.5 * ((w[z, y + 1, x] - w[z, y - 1, x]) - (v[z + 1, y, x] - v[z - 1, y, x]))
                cy[z, y, x] = 0.5 * ((u[z + 1, y, x] - u[z - 1, y, x]) - (w[z, y, x + 1] - w[z, y, x - 1]))
                cz[z, y, x] = 0.5 * ((v[z, y, x + 1] - v[z, y, x - 1]) - (u[z, y + 1, x] - u[z, y - 1, x]))
                size[z, y, x] = np.sqrt(cx[z, y, x] ** 2 + cy[z, y, x] ** 2 + cz[z, y, x] ** 2)
    for z in prange(2, depth - 2):
        for y in range(2, height - 2):
            for x in range(2, width - 2):
                gx = size[z, y, x + 1] - size[z, y, x - 1]
                gy = size[z, y + 1, x] - size[z, y - 1, x]
                gz = size[z + 1, y, x] - size[z - 1, y, x]
                long = np.sqrt(gx * gx + gy * gy + gz * gz) + 1e-4
                u[z, y, x] += force * (gy * cz[z, y, x] - gz * cy[z, y, x]) / long
                v[z, y, x] += force * (gz * cx[z, y, x] - gx * cz[z, y, x]) / long
                w[z, y, x] += force * (gx * cy[z, y, x] - gy * cx[z, y, x]) / long


class Fire:
    """Khối lửa: vận tốc u v w, độ đặc và nhiệt trên lưới. y hướng xuống như ảnh."""

    def __init__(self, width, height, depth, seed):
        self.w, self.h, self.d = width, height, depth
        self.f = np.zeros((5, depth, height, width), np.float32)
        self.z, self.y, self.x = np.meshgrid(*[np.arange(n, dtype=np.float32) for n in (depth, height, width)], indexing="ij")
        kz, ky = (2 * np.cos(2 * np.pi * sf.fftfreq(n)) for n in (depth, height))
        kx = 2 * np.cos(2 * np.pi * sf.rfftfreq(width))
        self.k = (kz[:, None, None] + ky[None, :, None] + kx[None, None, :] - 6).astype(np.float32)
        self.k[0, 0, 0] = 1
        edge = np.minimum.reduce([self.x + 8, (width - 1 - self.x) * 0.4, self.y, height - 1 - self.y, self.z, depth - 1 - self.z])
        self.wall = np.clip(edge / 7, 0, 1).astype(np.float32) ** 0.5
        self.rng = np.random.default_rng(seed)

    def shake(self, cells, power):
        """Gió loạn cỡ [cells] ô, chỉ tác động nơi có lửa."""
        for i, more in ((0, 1.0), (1, 1.3), (2, 1.3)):
            n = self.rng.random((self.d // cells + 2, self.h // cells + 2, self.w // cells + 2), np.float32) - 0.5
            n = nd.zoom(n, (self.d / n.shape[0], self.h / n.shape[1], self.w / n.shape[2]), order=1)
            self.f[i] += n * np.clip(self.f[3], 0, 1) * power * more

    def step(self, dt, swirl, swell):
        """[swell]: lửa nóng nở ra bao nhiêu."""
        u, v, w = self.f[0], self.f[1], self.f[2]
        confine(u, v, w, swirl * dt)
        div = np.roll(u, -1, 2) - u + np.roll(v, -1, 1) - v + np.roll(w, -1, 0) - w
        div -= swell * np.clip(self.f[4], 0, 1) * (self.f[3] > 0.05)
        p = sf.irfftn(sf.rfftn(div, workers=-1) / self.k, s=u.shape, workers=-1).astype(np.float32)
        u -= p - np.roll(p, 1, 2)
        v -= p - np.roll(p, 1, 1)
        w -= p - np.roll(p, 1, 0)
        self.f = advect(self.f, u.copy(), v.copy(), w.copy(), dt, self.wall)

    def view(self, size):
        """Nhìn xuyên khối từ phía trước: chỗ nóng phát sáng, chỗ đặc che phần sau."""
        dense, hot = self.f[3], self.f[4]
        sun = np.exp(-np.cumsum(dense, 1) * 0.05)
        left = np.ones((self.h, self.w), np.float32)
        body, heat, light = np.zeros_like(left), np.zeros_like(left), np.zeros_like(left)
        for k in range(self.d - 1, -1, -1):
            a = 1 - np.exp(-dense[k] * 0.16)
            body += left * a
            heat += left * a * np.clip(hot[k], 0, 1.2)
            light += left * a * sun[k]
            left *= 1 - a
        solid = np.maximum(body, 0.02)
        im = np.dstack([light / solid, heat / solid / 1.2, body])
        return np.clip(cv2.resize(im, size, interpolation=cv2.INTER_CUBIC), 0, 1)


def jet():
    """Luồng phun từ miệng ở mép trái, đập vào thân mục tiêu ở 72% bề ngang rồi cuộn quanh nó. Khung 7 chạm, khung 19 ngừng phun."""
    f = Fire(208, 104, 80, 1)
    out = []
    cy, cz, span = 54, 40, f.x / 208
    r2 = (f.y - cy) ** 2 + (f.z - cz) ** 2
    dx, dy, dz = f.x - 150, (f.y - cy) * 0.8, f.z - cz
    far = np.maximum(np.sqrt(dx * dx + dy * dy + dz * dz), 1)
    solid = np.clip((14 - far) / 2 + 0.5, 0, 1)
    dx, dy, dz = dx / far, dy / far, dz / far
    src = np.clip(1.6 * np.exp(-((f.x - 3) ** 2 / 20 + r2 / 30)), 0, 1).astype(np.float32)
    for n in range(32):
        on = n < 19
        for q in range(4):
            k = n * 4 + q
            u, v, w, d, t = f.f
            if on:
                d[:] = np.maximum(d, src * 1.3)
                t[:] = np.maximum(t, src * 1.4)
                push = 17 + 3 * np.sin(k * 1.1)
                u += src * (push - u)
                v += src * (1.6 * np.sin(k * 0.73) - v)
                w += src * (1.6 * np.cos(k * 0.91) - w)
                aim = np.exp(-r2 / (6 + span * 22) ** 2) * (f.x < 150)
                u += (aim * push * (1 - 0.35 * span) - u) * 0.2 * aim
                v += aim * (f.y - cy) * 0.04
                w += aim * (f.z - cz) * 0.04
            f.shake(14, 4.2)
            f.shake(6, 2.6)
            v -= 0.10 * t * (1 + 2 * (span > 0.6))
            into = np.minimum(u * dx + v * dy + w * dz, 0) * solid
            u -= into * dx
            v -= into * dy
            w -= into * dz
            f.step(0.55, 0.35, 0.085)
            f.f[4] *= 1 - (0.0125 if on else 0.06)
            f.f[3] *= 1 - (0.006 if on else 0.07)
        out.append(f.view((256, 128)))
    return out, 4


def burst():
    """Cú nổ có đà sang phải theo hướng đòn đánh, tâm ở (36%, 62%). Phồng hết trong một phần tư đầu, rồi rách ra và tan."""
    f = Fire(128, 128, 96, 6)
    out = []
    rng = f.rng
    ways = rng.normal(size=(60, 3))
    ways /= np.linalg.norm(ways, axis=1)[:, None]
    ways[:, 0] = ways[:, 0] * 1.0 + 0.22
    ways[:, 1] -= 0.12
    speed = rng.uniform(0.25, 1.15, 60)
    for n in range(25):
        for q in range(4):
            k = n * 4 + q
            u, v, w, d, t = f.f
            if k < 7:
                for a, p in zip(ways, speed):
                    r = k * 3.3 * p
                    g = np.exp(-((f.x - 46 - a[0] * r) ** 2 + (f.y - 79 - a[1] * r) ** 2 + (f.z - 48 - a[2] * r) ** 2) / (3.6 + 2.6 * (1.2 - p) - k * 0.2) ** 2)
                    d[:] = np.maximum(d, g * 1.3)
                    t[:] = np.maximum(t, g * 1.4)
                    u += g * a[0] * 2.2 * p
                    v += g * a[1] * 2.2 * p
                    w += g * a[2] * 2.2 * p
            f.shake(14, 3.0)
            f.shake(6, 3.6)
            v -= 0.13 * t
            f.step(0.5, 0.7, 0.075 * (k < 16))
            f.f[:3] *= 0.975
            f.f[4] *= 1 - (0.016 + 0.003 * n)
            f.f[3] *= 1 - (0.008 + 0.0035 * n)
        out.append(f.view((192, 192)))
    return out, 5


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
    for name in sys.argv[2:] or ["jet", "burst", "crystal", "crag"]:
        frames, cols = globals()[name]()
        h, w = frames[0].shape[:2]
        rows = -(-len(frames) // cols)
        sheet = np.zeros((rows * h, cols * w, 3), np.float32)
        for i, im in enumerate(frames):
            sheet[(i // cols) * h:(i // cols + 1) * h, (i % cols) * w:(i % cols + 1) * w] = im
        cv2.imwrite(f"{sys.argv[1]}/{name}.png", np.clip(sheet * 255, 0, 255).astype(np.uint8))
        print(name, sheet.shape, len(frames))
