"""Nướng khói lửa thành ảnh nhiều khung cho hiệu ứng trận (Client/assets/fx).
R: độ đục, G: nhiệt (phần tự sáng), B: ánh sáng hắt từ phía trên bên trái, để khói có khối. Màu do shader nhuộm theo nguyên tố.
burst, bloom, jet là các cụm khói 3D vẽ sẵn; trail là mô phỏng chất lỏng.
crystal, crag là khối có mặt phẳng: R có khối, G độ sáng từng mặt, B cạnh sắc.
Chạy: python3 tools/art/bake_fx.py Client/assets/fx [burst bloom jet crystal crag trail]    Cần numpy, opencv-python-headless."""
import sys
import cv2
import numpy as np


class Fluid:
    def __init__(self, w, h, seed):
        self.w, self.h = w, h
        self.u = np.zeros((h, w), np.float32)
        self.v = np.zeros((h, w), np.float32)
        self.d = np.zeros((h, w), np.float32)
        self.t = np.zeros((h, w), np.float32)
        self.y, self.x = np.mgrid[0:h, 0:w].astype(np.float32)
        kx = np.fft.rfftfreq(w) * 2 * np.pi
        ky = np.fft.fftfreq(h) * 2 * np.pi
        self.k = (2 * np.cos(kx)[None, :] + 2 * np.cos(ky)[:, None] - 4).astype(np.float32)
        self.k[0, 0] = 1
        self.rng = np.random.default_rng(seed)
        edge = np.minimum.reduce([self.x, self.w - 1 - self.x, self.y, self.h - 1 - self.y])
        self.wall = np.clip(edge / 14.0, 0, 1) ** 0.5

    def noise(self, cells):
        n = self.rng.random((max(2, self.h // cells), max(2, self.w // cells)), np.float32)
        return cv2.resize(n, (self.w, self.h), interpolation=cv2.INTER_CUBIC) - 0.5

    def back(self, f, dt):
        return cv2.remap(f.astype(np.float32), self.x - self.u * dt, self.y - self.v * dt, cv2.INTER_CUBIC, borderMode=cv2.BORDER_CONSTANT)

    def step(self, dt, buoy=0.0, swirl=0.35, cool=0.0, thin=0.0):
        gx = lambda f: (np.roll(f, -1, 1) - np.roll(f, 1, 1)) * 0.5
        gy = lambda f: (np.roll(f, -1, 0) - np.roll(f, 1, 0)) * 0.5
        self.v -= buoy * self.t * dt
        # Giữ xoáy nhỏ khỏi bị tan mất.
        self.u, self.v = self.u.astype(np.float32), self.v.astype(np.float32)
        c = gx(self.v) - gy(self.u)
        nx, ny = gx(np.abs(c)), gy(np.abs(c))
        n = np.sqrt(nx * nx + ny * ny) + 1e-4
        self.u += swirl * ny / n * c * dt * 2
        self.v -= swirl * nx / n * c * dt * 2
        self.project()
        u, v = self.back(self.u, dt), self.back(self.v, dt)
        d, t = self.back(self.d, dt), self.back(self.t, dt)
        self.u, self.v = u * self.wall, v * self.wall
        self.d = np.clip(d * self.wall * (1 - thin * dt), 0, 2)
        self.t = np.clip(t * self.wall * (1 - cool * dt), 0, 2)

    def soften(self, sigma):
        self.d = cv2.GaussianBlur(self.d, (0, 0), sigma)
        self.t = cv2.GaussianBlur(self.t, (0, 0), sigma)

    def project(self):
        div = (np.roll(self.u, -1, 1) - self.u) + (np.roll(self.v, -1, 0) - self.v)
        p = np.fft.irfft2(np.fft.rfft2(div) / self.k, s=(self.h, self.w)).astype(np.float32)
        self.u -= p - np.roll(p, 1, 1)
        self.v -= p - np.roll(p, 1, 0)

    def light(self):
        """Phần ánh sáng còn lại sau khi xuyên qua khói từ trên trái."""
        soft = cv2.GaussianBlur(self.d, (0, 0), 1.2)
        shade = np.zeros_like(soft)
        for i in range(1, 15):
            m = np.float32([[1, 0, i * 1.6], [0, 1, i * 2.4]])
            shade += cv2.warpAffine(soft, m, (self.w, self.h))
        return np.exp(-shade * 0.17)

    def frame(self, size):
        im = np.dstack([self.light(), np.clip(self.t, 0, 1), np.clip(self.d, 0, 1)])
        return cv2.resize(im, size, interpolation=cv2.INTER_AREA)


def spot(f, x, y, r):
    return np.exp(-((f.x - x) ** 2 + (f.y - y) ** 2) / (r * r))


class Puffs:
    """Khói cuộn thành từng khối tròn có mặt sáng mặt tối: mỗi cụm là một mặt cầu bị vân nổi làm sần, xếp theo chiều sâu."""

    def __init__(self, w, h, seed):
        self.w, self.h = w, h
        self.rng = np.random.default_rng(seed)
        self.y, self.x = np.mgrid[0:h, 0:w].astype(np.float32)
        self.bump = self.billow()
        self.items = []

    def billow(self):
        """Vân sần kiểu bông súp lơ, lặp liền được hai chiều."""
        size, out, gain = 512, 0, 1.0
        for cells in (5, 11, 23):
            pts = (np.stack(np.meshgrid(np.arange(cells), np.arange(cells)), -1).reshape(-1, 2) + self.rng.random((cells * cells, 2))) * size / cells
            y, x = np.mgrid[0:size, 0:size].astype(np.float32)
            near = np.full((size, size), 1e9, np.float32)
            for px, py in pts:
                dx = np.abs(x - px)
                dy = np.abs(y - py)
                near = np.minimum(near, np.minimum(dx, size - dx) ** 2 + np.minimum(dy, size - dy) ** 2)
            out = out + gain * np.clip(1 - near / (size / cells * 0.85) ** 2, 0, 1)
            gain *= 0.42
        return ((out - out.min()) / (out.max() - out.min())).astype(np.float32)

    def add(self, **k):
        k["uv"] = self.rng.random(2) * 512
        k["spin"] = self.rng.uniform(-1, 1)
        self.items.append(k)

    def draw(self, size, lamp=(-0.45, -0.75, 0.5)):
        """Mỗi cụm: x, y, z, r, heat 0-1.3, gone 0-1 (đã tan bao nhiêu)."""
        top = np.full((self.h, self.w), -1e6, np.float32)
        heat = np.zeros_like(top)
        body = np.zeros_like(top)
        for k in self.items:
            r = k["r"]
            if r < 1 or k["gone"] >= 1:
                continue
            m = r * 1.35
            x0, x1 = max(0, int(k["x"] - m)), min(self.w, int(k["x"] + m) + 1)
            y0, y1 = max(0, int(k["y"] - m)), min(self.h, int(k["y"] + m) + 1)
            if x0 >= x1 or y0 >= y1:
                continue
            dx, dy = (self.x[y0:y1, x0:x1] - k["x"]) / r, (self.y[y0:y1, x0:x1] - k["y"]) / r
            c, s = np.cos(k["spin"] * k["age"]), np.sin(k["spin"] * k["age"])
            u = ((dx * c - dy * s) * 95 + k["uv"][0]) % 512
            v = ((dx * s + dy * c) * 95 + k["uv"][1] + k["age"] * 40) % 512
            n = cv2.remap(self.bump, u.astype(np.float32), v.astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP)
            d2 = dx * dx + dy * dy
            swell = 0.74 + 0.4 * n
            inside = swell * swell - d2
            # Tan từ chỗ lõm và từ mép vào, để lại những mảnh cuộn chứ không mờ đều.
            left = inside - k["gone"] * (1.15 - 0.75 * n)
            z = np.sqrt(np.clip(inside, 0, None)) * r + k["z"] + n * r * 0.22
            on = np.clip(left * r / 2.2, 0, 1)
            over = (z > top[y0:y1, x0:x1]) & (on > 0.02)
            glow = np.clip(k["heat"] * (0.55 + 0.75 * n) - 0.25 * np.clip(d2, 0, 1) * k["heat"], 0, 1)
            heat[y0:y1, x0:x1] = np.where(over, glow, heat[y0:y1, x0:x1])
            top[y0:y1, x0:x1] = np.where(over, z, top[y0:y1, x0:x1])
            body[y0:y1, x0:x1] = np.maximum(body[y0:y1, x0:x1], on)
        rise = np.where(top < -1e5, 0, top)
        rise = cv2.GaussianBlur(rise, (0, 0), 1.1)
        gx, gy = cv2.Sobel(rise, cv2.CV_32F, 1, 0) / 8, cv2.Sobel(rise, cv2.CV_32F, 0, 1) / 8
        ln = np.sqrt(gx * gx + gy * gy + 1)
        lx, ly, lz = np.array(lamp) / np.linalg.norm(lamp)
        lit = (-gx * lx - gy * ly + lz) / ln
        lit = np.clip(0.5 + 0.5 * lit, 0, 1)
        im = np.dstack([lit * body, heat * body, body]).astype(np.float32)
        im = cv2.resize(im, size, interpolation=cv2.INTER_AREA)
        # Chia lại cho độ đục để mép không bị tối.
        im[..., :2] /= np.maximum(im[..., 2:], 0.02)
        return np.clip(im, 0, 1)


def out3(x):
    return 1 - (1 - np.clip(x, 0, 1)) ** 3


def burst():
    """Cú nổ nhìn ngang: phồng nhanh, cuộn lên rồi nguội thành khói."""
    p = Puffs(480, 480, 7)
    kin = []
    for i in range(26):
        a = -np.pi * 1.06 + np.pi * 1.12 * ((i * 0.618) % 1.0)
        far = 0.3 + 0.7 * ((i * 0.381 + 0.2) % 1.0) ** 0.6
        kin.append(dict(a=a, far=far, size=p.rng.uniform(44, 74) * (1.25 - 0.5 * far), late=p.rng.uniform(0, 0.1), life=p.rng.uniform(0.62, 1.0), z=p.rng.uniform(-50, 50)))
        p.add(x=0, y=0, z=0, r=0, heat=0, gone=0, age=0)
    out = []
    for n in range(36):
        t = n / 35
        for k, it in zip(kin, p.items):
            own = np.clip((t + 0.02 - k["late"]) / (1 - k["late"]), 0, 1)
            go = out3(own * 3.4) * 0.9 + own * 0.1
            it["x"] = 240 + np.cos(k["a"]) * 150 * k["far"] * go
            it["y"] = 392 + np.sin(k["a"]) * 165 * k["far"] * go - 62 * own ** 1.3
            it["z"] = k["z"]
            it["r"] = k["size"] * (0.3 + 0.75 * out3(own * 4.5) + 0.25 * own) * (own > 0 or k["late"] == 0)
            it["heat"] = 1.75 * (1 - np.clip(own / 0.42, 0, 1)) ** 1.1
            it["gone"] = np.clip((own / k["life"] - 0.32) / 0.68, 0, 1) ** 1.15
            it["age"] = own
        out.append(p.draw((192, 192)))
    return out, 6


def bloom():
    """Vòng bụi nhìn từ trên xuống, lăn sát đất ra xung quanh."""
    p = Puffs(480, 480, 4)
    kin = []
    for i in range(30):
        kin.append(dict(a=(i + p.rng.uniform(-0.3, 0.3)) / 30 * 2 * np.pi, far=p.rng.uniform(0.72, 1.0), size=p.rng.uniform(26, 44), life=p.rng.uniform(0.65, 1.0)))
        p.add(x=0, y=0, z=p.rng.uniform(-20, 20), r=0, heat=0, gone=0, age=0)
    out = []
    for n in range(25):
        t = n / 24
        for k, it in zip(kin, p.items):
            go = 0.12 + 0.88 * out3(t * 1.5)
            it["x"] = 240 + np.cos(k["a"]) * 188 * k["far"] * go
            it["y"] = 240 + np.sin(k["a"]) * 188 * k["far"] * go
            it["r"] = k["size"] * (0.65 + 0.5 * out3(t * 2.0))
            it["heat"] = 1.6 * (1 - np.clip(t / 0.5, 0, 1))
            it["gone"] = np.clip((t / k["life"] - 0.25) / 0.75, 0, 1)
            it["age"] = t
        out.append(p.draw((160, 160)))
    return out, 5


def jet():
    """Luồng phun từ miệng: gốc ở mép trái, các cụm lớn dần khi ra xa."""
    p = Puffs(768, 384, 5)
    kin = []
    for i in range(70):
        kin.append(dict(born=i / 70 * 0.6, side=p.rng.uniform(-1, 1), size=p.rng.uniform(0.7, 1.2), z=p.rng.uniform(-30, 30)))
        p.add(x=0, y=0, z=0, r=0, heat=0, gone=0, age=0)
    out = []
    for n in range(32):
        t = n / 31
        for k, it in zip(kin, p.items):
            own = (t - k["born"]) / 0.36
            if own <= 0 or own >= 1.1:
                it["r"] = 0
                continue
            go = 1 - (1 - min(own, 1)) ** 1.7
            it["x"] = 12 + 660 * go
            it["y"] = 192 + k["side"] * (6 + 108 * go) - 14 * go * own
            it["z"] = k["z"] - 60 * go
            it["r"] = (13 + 62 * go) * k["size"]
            it["heat"] = 1.7 * (1 - np.clip(own * 0.95, 0, 1)) ** 0.75 * (1 - 0.35 * abs(k["side"]))
            it["gone"] = np.clip((own - 0.45) / 0.6, 0, 1)
            it["age"] = own
        out.append(p.draw((256, 128)))
    return out, 4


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


def trail():
    """Đuôi đạn bay: gió thổi sang trái, nguồn ở bên phải. Chạy quá đà rồi trộn đầu với cuối cho lặp được."""
    f = Fluid(512, 256, 9)
    raw = []
    for n in range(44):
        for s in range(5):
            src = spot(f, 420, 128, 26)
            f.d = np.maximum(f.d, src * 1.15)
            f.t = np.maximum(f.t, src * 1.2)
            f.u = f.u * 0.8 - 0.2 * 17.0
            f.v += f.noise(18) * f.d * 5.5
            f.u += f.noise(18) * f.d * 3.5
            f.v *= 0.97
            f.step(0.5, swirl=0.4, cool=0.05, thin=0.03)
            f.soften(0.45)
        raw.append(f.frame((256, 128)))
    raw = raw[20:]
    out = []
    for i in range(16):
        # raw[8..23] là vòng chính, nửa sau trộn dần sang raw[0..7] để nối liền về raw[8].
        k = max(0.0, (i - 7) / 9.0)
        out.append(raw[i + 8] * (1 - k) + raw[i - 8] * k)
    return out, 4


if __name__ == "__main__":
    for name in sys.argv[2:] or ["burst", "bloom", "jet", "crystal", "crag", "trail"]:
        frames, cols = globals()[name]()
        h, w = frames[0].shape[:2]
        rows = -(-len(frames) // cols)
        sheet = np.zeros((rows * h, cols * w, 3), np.float32)
        for i, im in enumerate(frames):
            sheet[(i // cols) * h:(i // cols + 1) * h, (i % cols) * w:(i % cols + 1) * w] = im
        cv2.imwrite(f"{sys.argv[1]}/{name}.png", np.clip(sheet * 255, 0, 255).astype(np.uint8))
        print(name, sheet.shape, len(frames))
