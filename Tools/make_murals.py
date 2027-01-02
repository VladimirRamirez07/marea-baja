"""Paints the murals of Puerto Calma from scratch. Nothing is copied or downloaded.

Usage: python Tools/make_murals.py [output folder]
Needs numpy and Pillow.
"""
import math
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

SCALE = 2
NIGHT, DEEP, TEAL, AQUA = (22, 42, 66), (20, 82, 110), (36, 134, 140), (116, 200, 190)
CREAM, SUN, CORAL, PINK, GREEN = (247, 232, 200), (250, 190, 76), (232, 94, 66), (238, 140, 140), (64, 132, 84)


class Wall:
    def __init__(self, width, height, color):
        self.w, self.h = width, height
        self.image = Image.new("RGB", (width * SCALE, height * SCALE), color)
        self.pen = ImageDraw.Draw(self.image)

    def shape(self, points, color):
        self.pen.polygon([(x * SCALE, y * SCALE) for x, y in points], fill=color)

    def circle(self, x, y, r, color, squash=1.0):
        self.pen.ellipse([(x - r) * SCALE, (y - r * squash) * SCALE, (x + r) * SCALE, (y + r * squash) * SCALE], fill=color)

    def line(self, points, color, width):
        pts = [(x * SCALE, y * SCALE) for x, y in points]
        self.pen.line(pts, fill=color, width=int(width * SCALE), joint="curve")
        r = width * SCALE / 2
        for x, y in (pts[0], pts[-1]):
            self.pen.ellipse([x - r, y - r, x + r, y + r], fill=color)

    def waves(self, top, color, size, length, phase=0.0, crest=None):
        line = [(x, top + math.sin(x / length * math.tau + phase) * size + math.sin(x / length * 2.7 * math.tau + phase) * size * 0.3) for x in range(-4, self.w + 8, 4)]
        self.shape(line + [(self.w + 8, self.h + 4), (-4, self.h + 4)], color)
        if crest:
            self.line(line, crest, max(3, size * 0.35))

    def rays(self, x, y, inner, outer, count, color):
        for i in range(count):
            a = i * math.tau / count
            b = math.tau / count * 0.28
            self.shape([(x + math.cos(a - b) * inner, y + math.sin(a - b) * inner), (x + math.cos(a) * outer, y + math.sin(a) * outer), (x + math.cos(a + b) * inner, y + math.sin(a + b) * inner)], color)

    def fish(self, x, y, size, body, stripe, side=1, tilt=0.0):
        def at(px, py):
            c, s = math.cos(tilt), math.sin(tilt)
            px *= side
            return x + (px * c - py * s) * size, y + (px * s + py * c) * size
        outline = [at(math.cos(t) * 1.0, math.sin(t) * 0.48 * (1 - 0.18 * math.cos(t))) for t in np.linspace(0, math.tau, 40)]
        self.shape([at(-0.85, 0), at(-1.5, -0.5), at(-1.32, 0), at(-1.5, 0.5)], stripe)
        self.shape([at(-0.25, -0.4), at(0.1, -0.82), at(0.4, -0.38)], stripe)
        self.shape(outline, body)
        for k in (-0.45, -0.1, 0.25):
            self.line([at(k, -0.36), at(k + 0.1, 0), at(k, 0.36)], stripe, size * 0.09)
        ex, ey = at(0.62, -0.1)
        self.circle(ex, ey, size * 0.13, CREAM)
        self.circle(ex, ey, size * 0.07, NIGHT)

    def finish(self, path, seed):
        """Smooths the edges and lets the sun and the salt eat some of the paint."""
        image = self.image.resize((self.w, self.h), Image.LANCZOS)
        rng = np.random.default_rng(seed)

        def noise(cells):
            small = Image.fromarray((rng.random((max(2, self.h * cells // self.w), cells)) * 255).astype(np.uint8))
            return np.asarray(small.resize((self.w, self.h), Image.BICUBIC), dtype=np.float32) / 255
        pixels = np.asarray(image, dtype=np.float32) / 255
        tone = 0.9 + 0.2 * (0.6 * noise(9) + 0.4 * noise(60))
        pixels *= tone[..., None]
        chips = 0.5 * noise(26) + 0.3 * noise(90) + 0.2 * noise(260)
        mask = np.clip((chips - 0.74) * 14, 0, 1)[..., None]
        pixels = pixels * (1 - mask) + np.array([0.74, 0.70, 0.62]) * mask
        Image.fromarray((np.clip(pixels, 0, 1) * 255).astype(np.uint8)).save(path, quality=90)
        print(path, image.size)


def harbor():
    """Sunrise over the bay, for the lookout."""
    wall = Wall(1024, 1024, (244, 150, 104))
    for i in range(12):
        t = i / 11
        color = tuple(int(a + (b - a) * t) for a, b in zip((52, 74, 124), (250, 178, 110)))
        wall.shape([(0, i * 48), (1024, i * 48), (1024, (i + 1) * 48 + 2), (0, (i + 1) * 48 + 2)], color)
    wall.rays(512, 560, 210, 470, 26, (252, 206, 128))
    wall.circle(512, 560, 215, CORAL)
    wall.circle(512, 560, 176, SUN)
    wall.shape([(0, 600), (130, 430), (250, 560), (330, 500), (470, 640), (0, 640)], (58, 92, 104))
    wall.shape([(1024, 620), (930, 450), (830, 560), (720, 490), (600, 640), (1024, 640)], (44, 76, 96))
    wall.waves(622, DEEP, 9, 260, 0.4, AQUA)
    wall.shape([(330, 640), (700, 640), (640, 742), (400, 742)], CREAM)
    wall.shape([(330, 640), (700, 640), (688, 664), (344, 664)], CORAL)
    wall.line([(508, 640), (508, 380)], (94, 60, 44), 12)
    wall.shape([(522, 390), (522, 616), (676, 616)], CREAM)
    wall.shape([(494, 430), (494, 616), (376, 616)], PINK)
    wall.waves(716, TEAL, 16, 320, 1.6, AQUA)
    wall.waves(806, DEEP, 20, 250, 3.1, TEAL)
    wall.waves(900, NIGHT, 18, 300, 0.2, TEAL)
    wall.fish(210, 872, 52, SUN, CORAL, 1, -0.2)
    wall.fish(820, 858, 62, PINK, CREAM, -1, 0.15)
    for x, y, s in ((210, 210, 40), (300, 160, 28), (760, 200, 44), (860, 270, 30)):
        wall.line([(x - s, y - s * 0.35), (x - s * 0.4, y - s * 0.55), (x, y), (x + s * 0.4, y - s * 0.55), (x + s, y - s * 0.35)], CREAM, 7)
    return wall


def turtle():
    """A sea turtle among flowers, for a big blue wall."""
    wall = Wall(1536, 1024, (30, 104, 128))
    rng = random.Random(4)
    for i in range(7):
        wall.waves(90 + i * 150, tuple(int(c * (1 - i * 0.07)) for c in (40, 128, 146)), 26, 420, i * 1.3)
    for _ in range(70):
        wall.circle(rng.uniform(0, 1536), rng.uniform(0, 1024), rng.uniform(3, 11), (126, 206, 200))

    def leaf(x, y, angle, length, color, vein):
        c, s = math.cos(angle), math.sin(angle)
        pts = [(x + (t * c - w * s) * length, y + (t * s + w * c) * length) for t, w in [(0, 0), (0.2, 0.14), (0.5, 0.2), (0.8, 0.11), (1, 0), (0.8, -0.11), (0.5, -0.2), (0.2, -0.14)]]
        wall.shape(pts, color)
        wall.line([(x, y), (x + c * length * 0.9, y + s * length * 0.9)], vein, 5)
    for x, y, a in ((60, 1010, -1.2), (150, 1030, -0.8), (20, 900, -0.5), (1480, 1010, -2.0), (1390, 1040, -2.4), (1520, 890, -2.7), (1500, 20, 2.4), (1420, -10, 2.0), (30, 10, 0.8), (130, -10, 1.1)):
        leaf(x, y, a, 270, GREEN, (128, 184, 96))
    shell = (760, 500)

    def flipper(points, color):
        wall.shape(points, color)
    skin, spot = (150, 190, 112), (84, 136, 84)
    flipper([(980, 360), (1130, 170), (1290, 120), (1330, 170), (1200, 320), (1060, 440)], skin)
    flipper([(960, 640), (1090, 800), (1230, 880), (1270, 830), (1160, 700), (1040, 570)], skin)
    flipper([(560, 350), (440, 250), (380, 262), (430, 370), (540, 440)], skin)
    flipper([(560, 650), (440, 750), (380, 738), (430, 630), (540, 560)], skin)
    wall.circle(1120, 500, 92, skin, 0.84)
    for x, y, r in ((1180, 210, 17), (1240, 170, 13), (1120, 270, 19), (1150, 780, 17), (1210, 840, 12), (1090, 720, 18), (430, 300, 12), (430, 700, 12), (1150, 540, 14), (1100, 560, 11)):
        wall.circle(x, y, r, spot)
    wall.circle(1160, 468, 17, NIGHT)
    wall.circle(1165, 462, 6, CREAM)
    wall.circle(*shell, 300, (92, 58, 48), 0.80)
    wall.circle(*shell, 272, (206, 116, 62), 0.80)
    for ring, count, size in ((0, 1, 92), (168, 6, 76)):
        for i in range(count):
            a = i * math.tau / count + 0.52
            x, y = shell[0] + math.cos(a) * ring, shell[1] + math.sin(a) * ring * 0.8
            hexagon = [(x + math.cos(k * math.tau / 6) * size, y + math.sin(k * math.tau / 6) * size * 0.8) for k in range(6)]
            wall.shape(hexagon, SUN if (i + count) % 2 else CORAL)
            wall.line(hexagon + hexagon[:1], (92, 58, 48), 12)
            wall.circle(x, y, size * 0.34, CREAM, 0.8)

    def flower(x, y, r, petals, heart):
        for i in range(6):
            a = i * math.tau / 6
            wall.circle(x + math.cos(a) * r * 0.62, y + math.sin(a) * r * 0.62, r * 0.45, petals)
        wall.circle(x, y, r * 0.34, heart)
    for x, y, r, p in ((170, 840, 74, CORAL), (70, 760, 50, PINK), (280, 950, 54, SUN), (1400, 860, 76, PINK), (1300, 970, 54, CORAL), (1470, 740, 46, SUN), (1420, 150, 62, CORAL), (1330, 60, 42, PINK), (120, 150, 62, SUN), (230, 70, 42, CORAL)):
        flower(x, y, r, p, CREAM if p != SUN else CORAL)
    return wall


def heron():
    """A heron and a night moon, for the shipyard side."""
    wall = Wall(1024, 1024, (28, 44, 74))
    wall.circle(660, 330, 250, (246, 214, 150))
    wall.circle(660, 330, 218, CREAM)
    for x, y, r in ((590, 260, 34), (720, 400, 46), (700, 250, 20), (610, 400, 22)):
        wall.circle(x, y, r, (236, 216, 176))
    rng = random.Random(2)
    for _ in range(60):
        wall.circle(rng.uniform(0, 1024), rng.uniform(0, 560), rng.uniform(2, 5), CREAM)
    wall.waves(770, TEAL, 12, 300, 0.5, AQUA)
    wall.waves(860, DEEP, 15, 260, 2.2, TEAL)
    wall.waves(950, NIGHT, 12, 330, 1.0, TEAL)
    for x, lean in ((70, 20), (130, -14), (180, 26), (880, -22), (940, 12), (990, -16)):
        wall.line([(x, 1010), (x + lean, 560)], GREEN, 10)
        wall.line([(x + lean * 0.8, 660), (x + lean, 560)], (132, 82, 52), 24)
    body, wing = (190, 214, 222), (96, 138, 164)
    wall.line([(440, 690), (446, 860), (430, 900)], SUN, 11)
    wall.line([(500, 690), (512, 800), (470, 862), (474, 900)], SUN, 11)
    wall.shape([(300, 690), (360, 560), (480, 510), (590, 540), (600, 620), (520, 700), (400, 716), (250, 790)], body)
    wall.shape([(250, 790), (350, 610), (480, 560), (560, 590), (500, 670), (390, 710)], wing)
    for i in range(4):
        wall.line([(300 + i * 46, 745 - i * 22), (420 + i * 34, 620 - i * 8)], NIGHT, 6)
    wall.line([(575, 560), (650, 490), (600, 400), (560, 330), (610, 262)], body, 42)
    wall.circle(628, 252, 42, body)
    wall.shape([(650, 232), (806, 262), (650, 276)], SUN)
    wall.shape([(600, 226), (500, 196), (610, 250)], NIGHT)
    wall.circle(640, 244, 8, NIGHT)
    return wall


def shoal():
    """A band of fish that repeats along the sea wall."""
    wall = Wall(2048, 256, (238, 222, 186))
    wall.shape([(0, 0), (2048, 0), (2048, 26), (0, 26)], TEAL)
    wall.shape([(0, 230), (2048, 230), (2048, 256), (0, 256)], TEAL)
    points = [(x, 128 + math.sin(x / 2048 * math.tau * 4) * 46) for x in range(-8, 2064, 8)]
    wall.line(points, AQUA, 22)
    wall.line([(x, y + 26) for x, y in points], (72, 158, 170), 9)
    bodies = [(CORAL, CREAM), (SUN, CORAL), (DEEP, AQUA), (PINK, CORAL)]
    for i in range(8):
        x = 128 + i * 256
        body, stripe = bodies[i % 4]
        wall.fish(x, 122 + (18 if i % 2 else -14), 50, body, stripe, 1 if i % 3 else -1, 0.14 if i % 2 else -0.14)
        for k in range(3):
            wall.circle(x + 100 + k * 16, 82 - k * 13 + (i % 2) * 34, 9 - k * 2, DEEP)
    return wall


if __name__ == "__main__":
    folder = Path(sys.argv[1] if len(sys.argv) > 1 else "Assets/_Project/Art/Murals")
    folder.mkdir(parents=True, exist_ok=True)
    for seed, (name, paint) in enumerate({"Harbor": harbor, "Turtle": turtle, "Heron": heron, "Shoal": shoal}.items()):
        paint().finish(folder / f"{name}.jpg", seed)
