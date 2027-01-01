"""Makes every sound and song of Marea Baja from scratch. Nothing is recorded or downloaded.

Usage: python Tools/make_sounds.py [output folder]
Needs numpy, scipy and ffmpeg.
"""
import os
import subprocess
import sys

import numpy as np
from scipy import signal
from scipy.io import wavfile

RATE = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Audio")
rng = np.random.default_rng(7)


# Tools

def save(name, wave, peak=0.8, quality=5):
    wave = np.asarray(wave, dtype=float)
    wave = wave - wave.mean(axis=0)
    wave = wave / max(1e-9, np.abs(wave).max()) * peak
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name)
    wavfile.write(path + ".wav", RATE, (wave * 32767).astype(np.int16))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", path + ".wav", "-c:a", "libvorbis", "-q:a", str(quality), path + ".ogg"], check=True)
    os.remove(path + ".wav")


def span(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def noise(seconds, low=20, high=20000, slope=0.0):
    """Noise between two frequencies. It repeats without a cut, because it is made from whole waves."""
    n = int(seconds * RATE)
    freq = np.fft.rfftfreq(n, 1 / RATE)
    shape = 1 / (1 + (low / np.maximum(freq, 1)) ** 6) / (1 + (freq / high) ** 6)
    shape *= np.maximum(freq, 20) ** (-slope)
    wave = np.fft.irfft(shape * np.exp(2j * np.pi * rng.random(len(freq))), n)
    return wave / np.abs(wave).max()


def swell(seconds, cycles, sharp=1.0, phase=0.0):
    t = span(seconds)
    return (0.5 - 0.5 * np.cos(2 * np.pi * (cycles * t / seconds + phase))) ** sharp


def decay(seconds, half):
    return np.exp(-span(seconds) * np.log(2) / half)


def attack(wave, seconds):
    n = max(1, int(seconds * RATE))
    wave[:n] *= np.linspace(0, 1, n)
    return wave


def fade(wave, seconds=0.01):
    n = min(len(wave), int(seconds * RATE))
    wave[-n:] *= np.linspace(1, 0, n)
    return wave


def add(target, wave, at, gain=1.0):
    """Adds a wave at a second. What passes the end goes back to the start, so loops stay closed."""
    start = int(at * RATE)
    index = (start + np.arange(len(wave))) % len(target)
    np.add.at(target, index, wave * gain)


def put(target, wave, at, gain=1.0):
    start = int(at * RATE)
    end = min(len(target), start + len(wave))
    if end > start:
        target[start:end] += wave[:end - start] * gain


def band(wave, low, high, order=2):
    return signal.sosfilt(signal.butter(order, [low, high], "band", fs=RATE, output="sos"), wave)


def low(wave, cut, order=2):
    return signal.sosfilt(signal.butter(order, cut, "low", fs=RATE, output="sos"), wave)


def high(wave, cut, order=2):
    return signal.sosfilt(signal.butter(order, cut, "high", fs=RATE, output="sos"), wave)


def tone(freq, seconds, harmonics=(1.0,), vibrato=0.0, speed=5.0):
    t = span(seconds)
    freq = np.broadcast_to(np.asarray(freq, dtype=float), t.shape) * (1 + vibrato * np.sin(2 * np.pi * speed * t))
    phase = 2 * np.pi * np.cumsum(freq) / RATE
    return sum(a * np.sin(phase * (k + 1)) for k, a in enumerate(harmonics))


def metal(freqs, seconds, half):
    return sum(tone(f, seconds) * decay(seconds, half / (1 + i * 0.35)) / (1 + i * 0.4) for i, f in enumerate(freqs))


def room(wave, seconds=0.5, wet=0.25, bright=5000):
    tail = low(rng.standard_normal(int(seconds * RATE)) * decay(seconds, seconds / 7), bright)
    tail /= np.sqrt((tail ** 2).sum())
    return np.concatenate([wave, np.zeros(len(tail) - 1)]) + wet * signal.fftconvolve(wave, tail)


# Ambience

def ambience():
    s = 20
    waves = 0.25 + 0.75 * np.maximum(swell(s, 3, 1.8), 0.85 * swell(s, 2, 2.4, 0.37))
    foam = np.roll(waves, int(0.9 * RATE)) ** 2.2
    save("Sea", noise(s, 40, 700, 0.5) * waves * 1.2 + noise(s, 1200, 9000, 0.35) * foam * 0.55, 0.7)

    s = 14
    river = noise(s, 200, 2600, 0.4) * (0.8 + 0.2 * swell(s, 5))
    for _ in range(420):
        f = rng.uniform(350, 1300)
        d = rng.uniform(0.02, 0.06)
        add(river, tone(np.linspace(f, f * rng.uniform(1.1, 1.5), int(d * RATE)), d) * np.hanning(int(d * RATE)), rng.uniform(0, s), rng.uniform(0.03, 0.13))
    save("River", river, 0.6)

    s = 12
    rain = noise(s, 900, 11000, 0.25) * 0.55 + noise(s, 200, 1500, 0.5) * 0.25
    for _ in range(2600):
        d = rng.uniform(0.003, 0.012)
        drop = rng.standard_normal(int(d * RATE)) * np.hanning(int(d * RATE))
        add(rain, drop, rng.uniform(0, s), rng.uniform(0.02, 0.22))
    save("Rain", rain, 0.7)

    roof = noise(s, 120, 1300, 0.4) * 0.5
    for _ in range(1700):
        f, d = rng.uniform(260, 1100), rng.uniform(0.012, 0.03)
        add(roof, tone(f, d) * decay(d, d / 5), rng.uniform(0, s), rng.uniform(0.03, 0.2))
    save("RainRoof", roof, 0.65)

    s = 18
    wind = noise(s, 120, 500, 0.6) * (0.35 + 0.65 * swell(s, 2, 1.4)) + noise(s, 500, 1100, 0.6) * 0.5 * swell(s, 3, 2.5, 0.2)
    save("Wind", wind, 0.55)

    s = 12
    night = noise(s, 3500, 7000) * 0.035
    for voice in range(5):
        f, period, gain = rng.uniform(4000, 5100), s / rng.integers(13, 21), rng.uniform(0.12, 0.45)
        for k in range(round(s / period)):
            for pulse in range(3):
                d = 0.026
                add(night, tone(f, d) * np.hanning(int(d * RATE)), k * period + voice * 0.31 + pulse * 0.042, gain)
    for k in range(5):
        for croak in range(2):
            d = 0.16
            frog = tone(np.linspace(620, 840, int(d * RATE)), d, (1, 0.5, 0.3)) * (0.5 + 0.5 * signal.square(2 * np.pi * 62 * span(d))) * np.hanning(int(d * RATE))
            add(night, low(frog, 2200), k * 2.4 + 0.9 + croak * 0.24 + rng.uniform(0, 0.5), 0.14)
    save("Night", night, 0.5)

    s = 22
    birds = noise(s, 1500, 6000, 0.5) * 0.012
    for _ in range(17):
        at, f, gain, kind = rng.uniform(0, s), rng.uniform(2300, 4300), rng.uniform(0.15, 0.6), rng.integers(3)
        for k in range(rng.integers(2, 7)):
            d = (0.07, 0.13, 0.05)[kind]
            x = np.linspace(0, 1, int(d * RATE))
            bend = (1 + 0.28 * np.sin(np.pi * x), 1.25 - 0.4 * x, 1 + 0.12 * np.sin(6 * np.pi * x))[kind]
            add(birds, tone(f * bend * (1 - 0.03 * k), d, (1, 0.12)) * np.hanning(len(x)), at + k * d * 1.7, gain)
    save("Birds", birds, 0.45)

    s = 4
    save("LampHum", tone(120, s, (1, 0.55, 0.35, 0.3, 0.14, 0.2)) * 0.5 + noise(s, 2000, 6000) * 0.05, 0.4)
    buzz = signal.sawtooth(2 * np.pi * 120 * span(s)) * (0.75 + 0.25 * swell(s, 9))
    save("NeonBuzz", band(buzz, 400, 4200) + noise(s, 3000, 8000) * 0.08, 0.4)
    save("Fridge", tone(50, s, (1, 0.7, 0.4, 0.2)) * 0.5 + noise(s, 80, 500, 0.5) * 0.35, 0.45)
    s = 6
    save("Fan", noise(s, 90, 1100, 0.5) * (0.8 + 0.2 * np.sin(2 * np.pi * 11 * span(s))) + tone(92, s, (1, 0.4)) * 0.12, 0.5)

    s = 5
    bubbles = noise(s, 200, 900, 0.5) * 0.18
    for _ in range(150):
        f, d = rng.uniform(180, 620), rng.uniform(0.03, 0.09)
        add(bubbles, tone(np.linspace(f, f * 1.9, int(d * RATE)), d) * np.hanning(int(d * RATE)), rng.uniform(0, s), rng.uniform(0.1, 0.5))
    save("Bubbles", bubbles, 0.6)

    s = 4.8
    t = span(s)
    sweep = 820 + 420 * np.where((t * 2 / s) % 1 < 0.72, ((t * 2 / s) % 1) / 0.72, (1 - (t * 2 / s) % 1) / 0.28)
    # A whole number of waves, so the end meets the start.
    sweep *= round(sweep.sum() / RATE) / (sweep.sum() / RATE)
    save("Siren", tone(sweep, s, (1, 0.3, 0.16, 0.05)), 0.6)


# Short sounds

def thump(f0, f1, seconds, half):
    return tone(np.geomspace(f0, f1, int(seconds * RATE)), seconds) * decay(seconds, half)


def steps():
    for i in range(4):
        v = rng.uniform(0.9, 1.12)
        d = 0.16
        heel = band(rng.standard_normal(int(d * RATE)), 300 * v, 1900 * v) * decay(d, 0.011)
        toe = np.zeros(int(d * RATE))
        put(toe, band(rng.standard_normal(int(0.07 * RATE)), 900 * v, 4200) * decay(0.07, 0.008), 0.055 + 0.008 * rng.random(), 0.45)
        save(f"StepStone{i + 1}", fade(heel + toe + 0.5 * thump(150 * v, 70, d, 0.018)), 0.6)

        d = 0.2
        plank = metal([165 * v, 262 * v, 410 * v], d, 0.03) * 0.5 + band(rng.standard_normal(int(d * RATE)), 200, 1100) * decay(d, 0.012)
        save(f"StepWood{i + 1}", fade(plank + 0.7 * thump(120 * v, 62, d, 0.03)), 0.6)

        d = 0.24
        envelope = np.hanning(int(d * RATE)) ** 1.4
        grains = rng.standard_normal(int(d * RATE)) * (rng.random(int(d * RATE)) > 0.55)
        save(f"StepSand{i + 1}", fade(band(grains, 500 * v, 4200 * v) * envelope), 0.45)

        rustle = band(rng.standard_normal(int(d * RATE)), 1500 * v, 7500) * envelope * (0.5 + 0.5 * np.abs(noise(d, 20, 70)))
        save(f"StepGrass{i + 1}", fade(rustle + 0.5 * thump(95, 60, d, 0.03)), 0.45)

        d = 0.3
        splash = band(rng.standard_normal(int(d * RATE)), 700, 6500) * decay(d, 0.035)
        for _ in range(7):
            f = rng.uniform(600, 1900)
            put(splash, tone(np.linspace(f, f * 1.5, int(0.03 * RATE)), 0.03) * np.hanning(int(0.03 * RATE)), rng.uniform(0.02, 0.2), 0.35)
        save(f"StepWet{i + 1}", fade(attack(splash, 0.004) + 0.5 * thump(130, 70, d, 0.02), 0.05), 0.6)
    save("Land", fade(thump(130, 48, 0.25, 0.04) + 0.4 * band(rng.standard_normal(int(0.25 * RATE)), 200, 1600) * decay(0.25, 0.02)), 0.7)


def objects():
    d = 0.75
    door = np.zeros(int(d * RATE))
    put(door, metal([1900, 2750, 4100], 0.08, 0.012), 0.0, 0.35)
    put(door, metal([1500, 2300], 0.08, 0.012), 0.07, 0.3)
    creak = low(signal.sawtooth(2 * np.pi * np.cumsum(np.linspace(85, 150, int(0.45 * RATE)) * (1 + 0.1 * noise(0.45, 20, 60))) / RATE), 2600)
    put(door, band(creak, 400, 2400) * np.hanning(len(creak)), 0.14, 0.45)
    save("DoorOpen", room(door, 0.35, 0.3), 0.5)

    d = 0.5
    door = np.zeros(int(d * RATE))
    put(door, thump(150, 60, 0.3, 0.035) + 0.5 * band(rng.standard_normal(int(0.3 * RATE)), 150, 1400) * decay(0.3, 0.02), 0.16)
    put(door, metal([1700, 2600, 3900], 0.1, 0.014), 0.2, 0.3)
    save("DoorClose", room(door, 0.35, 0.35), 0.7)

    d = 1.5
    shutter = band(rng.standard_normal(int(d * RATE)), 500, 5000) * 0.1
    for k in range(25):
        put(shutter, metal(np.array([430, 790, 1270, 2150]) * rng.uniform(0.94, 1.06), 0.12, 0.018) + 0.5 * band(rng.standard_normal(int(0.12 * RATE)), 800, 6000) * decay(0.12, 0.012), 0.02 + k * 0.055, rng.uniform(0.35, 0.7))
    put(shutter, thump(110, 50, 0.3, 0.05), 1.38, 1.1)
    save("Shutter", room(fade(shutter, 0.1), 0.6, 0.35), 0.7)

    click = np.zeros(int(0.09 * RATE))
    put(click, band(rng.standard_normal(int(0.02 * RATE)), 1500, 7000) * decay(0.02, 0.0018), 0)
    put(click, band(rng.standard_normal(int(0.03 * RATE)), 900, 5000) * decay(0.03, 0.0025), 0.022, 0.8)
    save("Switch", click, 0.5)

    d = 0.16
    save("Pickup", fade(tone(np.geomspace(420, 880, int(d * RATE)), d, (1, 0.2)) * np.hanning(int(d * RATE)) + 0.3 * band(rng.standard_normal(int(d * RATE)), 1500, 6000) * decay(d, 0.015)), 0.45)
    save("Drop", fade(tone(np.geomspace(520, 210, int(d * RATE)), d) * np.hanning(int(d * RATE)) * 0.7 + thump(170, 80, d, 0.02)), 0.5)
    save("Select", fade(attack(tone(1250, 0.05, (1, 0.3)) * decay(0.05, 0.007), 0.001)), 0.3)
    save("Click", fade(attack(tone(820, 0.07, (1, 0.4, 0.2)) * decay(0.07, 0.009), 0.001) + 0.3 * thump(300, 160, 0.07, 0.01)), 0.4)

    def coin(f, d=0.5):
        return metal([f, f * 1.51, f * 2.32, f * 3.1], d, 0.05)
    cash = np.zeros(int(0.8 * RATE))
    for k, f in enumerate([2350, 2790, 3130]):
        put(cash, coin(f), 0.055 * k, 0.5)
    for k in range(5):
        put(cash, band(rng.standard_normal(int(0.05 * RATE)), 1800, 8000) * np.hanning(int(0.05 * RATE)), 0.1 + k * 0.06, 0.28)
    save("CashIn", fade(cash, 0.1), 0.5)
    cash = np.zeros(int(0.5 * RATE))
    for k in range(4):
        put(cash, band(rng.standard_normal(int(0.07 * RATE)), 1400, 7000) * np.hanning(int(0.07 * RATE)), k * 0.07, 0.8)
    put(cash, coin(1900, 0.25), 0.24, 0.25)
    save("CashOut", fade(cash, 0.05), 0.4)

    message = np.zeros(int(0.9 * RATE))
    for at in (0, 0.17):
        put(message, low(signal.square(2 * np.pi * 155 * span(0.11)), 700) * np.hanning(int(0.11 * RATE)), at, 0.4)
    for at, f in ((0.32, 1047), (0.42, 1568)):
        put(message, attack(metal([f, f * 2, f * 3.01], 0.45, 0.07), 0.003), at, 0.35)
    save("Message", fade(message, 0.1), 0.45)
    d = 0.2
    rise = tone(np.geomspace(480, 960, int(d * RATE)), d, (1, 0.25)) * np.hanning(int(d * RATE))
    save("PhoneOpen", rise, 0.3)
    save("PhoneClose", rise[::-1], 0.3)

    press = np.zeros(int(0.45 * RATE))
    put(press, band(rng.standard_normal(int(0.16 * RATE)), 2000, 9000) * np.hanning(int(0.16 * RATE)), 0, 0.3)
    put(press, thump(140, 52, 0.25, 0.035) + 0.5 * metal([310, 520, 870], 0.25, 0.03), 0.13)
    put(press, band(rng.standard_normal(int(0.1 * RATE)), 2500, 9000) * np.hanning(int(0.1 * RATE)), 0.27, 0.25)
    save("Press", press, 0.65)

    def bells(notes, gap, d=0.9, half=0.14):
        wave = np.zeros(int((gap * len(notes) + d) * RATE))
        for k, f in enumerate(notes):
            put(wave, attack(metal([f, f * 2.01, f * 3.98], d, half), 0.002), k * gap, 0.6)
        return room(wave, 0.6, 0.3)
    save("MixGood", bells([659, 880, 1319], 0.09), 0.5)
    save("MixBad", room(attack(tone(np.linspace(240, 165, int(0.45 * RATE)), 0.45, (1, 0.5, 0.35)) * decay(0.45, 0.13), 0.005), 0.3, 0.2), 0.45)
    save("Sleep", bells([784, 659, 523, 392], 0.24, 1.6, 0.3), 0.45)
    save("Morning", bells([523, 659, 784, 1047], 0.16, 1.4, 0.25), 0.45)
    save("Owned", bells([523, 659, 784, 1047, 1319], 0.08, 1.2, 0.2), 0.5)

    d = 0.4
    dig = np.zeros(int(d * RATE))
    for at in (0, 0.15):
        grains = rng.standard_normal(int(0.2 * RATE)) * (rng.random(int(0.2 * RATE)) > 0.6)
        put(dig, band(grains, 300, 2800) * np.hanning(int(0.2 * RATE)) ** 1.5, at)
    save("Plant", dig, 0.5)
    d = 1.3
    water = noise(d, 600, 5200, 0.3) * np.hanning(int(d * RATE)) ** 0.5 * 0.45
    for _ in range(90):
        f = rng.uniform(450, 1700)
        put(water, tone(np.linspace(f, f * 1.6, int(0.035 * RATE)), 0.035) * np.hanning(int(0.035 * RATE)), rng.uniform(0.05, 1.2), rng.uniform(0.1, 0.4))
    save("Water", fade(water, 0.2), 0.5)
    d = 0.6
    leaves = np.zeros(int(d * RATE))
    for at in (0, 0.13, 0.27):
        put(leaves, band(rng.standard_normal(int(0.14 * RATE)), 1800, 9000) * np.hanning(int(0.14 * RATE)), at, 0.5)
        put(leaves, metal([1319, 2637], 0.3, 0.05), at + 0.05, 0.2)
    save("Harvest", fade(leaves, 0.05), 0.5)

    chest = np.zeros(int(0.5 * RATE))
    put(chest, band(low(signal.sawtooth(2 * np.pi * np.cumsum(np.linspace(70, 125, int(0.3 * RATE))) / RATE), 2000), 300, 1800) * np.hanning(int(0.3 * RATE)), 0.03, 0.5)
    put(chest, metal([1250, 1980], 0.08, 0.012), 0, 0.3)
    save("ChestOpen", room(chest, 0.25, 0.25), 0.45)
    chest = thump(165, 72, 0.3, 0.03) + 0.45 * metal([240, 395], 0.3, 0.025)
    save("ChestClose", room(fade(chest), 0.25, 0.25), 0.6)

    d = 3.2
    t = span(d)
    engine = low(signal.sawtooth(2 * np.pi * np.cumsum(38 + 26 * np.minimum(t / 1.8, 1)) / RATE), 420) + 0.35 * noise(d, 60, 700, 0.5)
    bus = engine * np.minimum(t / 0.5, 1) * np.minimum((d - t) / 1.2, 1)
    put(bus, band(rng.standard_normal(int(0.5 * RATE)), 2500, 11000) * decay(0.5, 0.1), 0.0, 0.35)
    save("Bus", bus, 0.6)


def town():
    d = 0.9
    whistle = tone(2350 * (1 + 0.035 * signal.sawtooth(2 * np.pi * 34 * span(d))), d, (1, 0.3)) + 0.25 * noise(d, 2000, 6000)
    envelope = np.where(span(d) < 0.22, 1, np.where(span(d) < 0.3, 0, 1)) * np.minimum(span(d) / 0.01, 1)
    save("Whistle", room(fade(low(whistle * envelope, 8000), 0.1), 0.8, 0.35), 0.5)
    alert = np.zeros(int(0.7 * RATE))
    put(alert, attack(tone(311, 0.5, (1, 0.5, 0.3)) * decay(0.5, 0.12), 0.004), 0)
    put(alert, attack(tone(440, 0.5, (1, 0.5, 0.3)) * decay(0.5, 0.12), 0.004), 0.11)
    save("Noticed", room(alert, 0.5, 0.3), 0.45)
    bell = metal([392, 521, 660, 931, 1320, 1870], 3.4, 0.55)
    bell = attack(bell, 0.003)
    twice = np.zeros(int(5.2 * RATE))
    put(twice, bell, 0)
    put(twice, bell, 1.6, 0.9)
    save("Bell", fade(room(twice, 1.2, 0.3), 0.3), 0.55)
    cuffs = np.zeros(int(0.7 * RATE))
    for k in range(7):
        put(cuffs, metal(np.array([2100, 3300, 4700]) * rng.uniform(0.95, 1.05), 0.1, 0.012), 0.03 * k + (0.18 if k > 3 else 0), 0.5)
    save("Cuffs", room(cuffs, 0.3, 0.25), 0.5)

    for i in range(2):
        gull = np.zeros(int(1.9 * RATE))
        for k in range(3 + i):
            d = 0.34 - 0.03 * k
            x = np.linspace(0, 1, int(d * RATE))
            cry = tone((1150 + 90 * i) * (1 + 0.45 * np.sin(np.pi * x ** 0.6)) * (1 - 0.18 * x), d, (1, 0.8, 0.55, 0.3, 0.2), 0.02, 27)
            put(gull, cry * np.hanning(len(x)) ** 0.7, k * 0.4, 0.8 - 0.1 * k)
        save(f"Gull{i + 1}", room(fade(band(gull, 700, 6000), 0.1), 0.9, 0.5, 4000), 0.45)

        dog = np.zeros(int(1.5 * RATE))
        for k in range(2 + i):
            d = 0.17
            x = np.linspace(0, 1, int(d * RATE))
            bark = signal.sawtooth(2 * np.pi * np.cumsum((430 - 120 * i) * (1 + 0.5 * np.sin(np.pi * x)) * (1 + 0.06 * noise(d, 50, 300))) / RATE) + 0.5 * rng.standard_normal(len(x))
            put(dog, band(bark, 350, 2300) * np.hanning(len(x)) ** 0.6, k * 0.34)
        save(f"Dog{i + 1}", room(dog, 0.9, 0.6, 2500), 0.5)

        d = 6.0
        t = span(d)
        thunder = noise(d, 25, 240, 0.7) * (np.exp(-t / 1.6) + 0.6 * np.exp(-((t - 1.1 - i * 0.5) / 0.5) ** 2) + 0.35 * np.exp(-((t - 2.5) / 0.7) ** 2))
        crack = noise(d, 300, 3500, 0.5) * np.exp(-t / 0.22) * (0.5 - 0.3 * i)
        save(f"Thunder{i + 1}", fade(attack(thunder + crack, 0.03 + 0.2 * i), 1.0), 0.8)

    d = 5.0
    t = span(d)
    close = np.exp(-((t - 2.4) / 0.8) ** 2)
    save("CarPass", fade(attack((noise(d, 150, 2400, 0.4) + 0.4 * low(signal.sawtooth(2 * np.pi * np.cumsum(np.where(t < 2.4, 74, 66)) / RATE), 500)) * close, 0.3), 0.3), 0.5)
    rooster = np.zeros(int(2.0 * RATE))
    for at, d, f0, f1 in ((0, 0.16, 620, 760), (0.2, 0.14, 780, 820), (0.37, 0.2, 820, 980), (0.6, 0.75, 1020, 640)):
        put(rooster, tone(np.linspace(f0, f1, int(d * RATE)), d, (1, 0.9, 0.7, 0.4, 0.3), 0.015, 22) * np.hanning(int(d * RATE)) ** 0.5, at, 0.7)
    save("Rooster", room(rooster, 1.0, 0.5, 3000), 0.4)

    d = 1.4
    sparkle = np.zeros(int(d * RATE))
    for k in range(14):
        put(sparkle, attack(metal([880 * 2 ** (k * 2 / 12)], 0.35, 0.06), 0.002), k * 0.05, 0.3)
    save("Effect", room(sparkle, 0.9, 0.5), 0.45)

    # Six syllables without words. Everybody in town speaks this way.
    vowels = {"a": (760, 1250), "e": (480, 1850), "i": (310, 2250), "o": (500, 900), "u": (340, 780), "ae": (640, 1600)}
    for i, (f1, f2) in enumerate(vowels.values()):
        d = 0.115
        x = np.linspace(0, 1, int(d * RATE))
        source = signal.sawtooth(2 * np.pi * np.cumsum(175 * (1 + 0.1 * np.sin(np.pi * x))) / RATE) + 0.06 * rng.standard_normal(len(x))
        voice = band(source, f1 * 0.82, f1 * 1.2, 1) + 0.6 * band(source, f2 * 0.88, f2 * 1.12, 1) + 0.25 * low(source, 300)
        if i % 2 == 0:
            put(voice, band(rng.standard_normal(int(0.02 * RATE)), 1500, 6000) * np.hanning(int(0.02 * RATE)), 0, 0.25)
        save(f"Voice{i + 1}", voice * np.hanning(len(x)) ** 0.6, 0.5)


# Music

NOTES = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "A#": 10, "B": 11}


def hz(note):
    if isinstance(note, str):
        note = 12 * (int(note[-1]) + 1) + NOTES[note[:-1]]
    return 440 * 2 ** ((note - 69) / 12)


def pluck(f, seconds, bright=0.5):
    """A string: a short noise that goes around and loses its high part on every turn."""
    n = int(seconds * RATE)
    turn = RATE / f - 0.5
    size = int(turn)
    rest = turn - size
    burst = np.zeros(n)
    burst[:size] = low(rng.uniform(-1, 1, size), 1500 + 7000 * bright, 1)
    # The last two weights tune the string between two samples.
    feedback = np.zeros(size + 3)
    feedback[0] = 1
    feedback[size] = -0.498 * (1 - rest)
    feedback[size + 1] = -0.498
    feedback[size + 2] = -0.498 * rest
    return fade(signal.lfilter([1], feedback, burst), 0.03) * 1.4


def marimba(f, seconds=0.7):
    return attack(tone(f, seconds) * decay(seconds, 0.13) + 0.35 * tone(f * 3.93, seconds) * decay(seconds, 0.03) + 0.1 * tone(f * 9.2, seconds) * decay(seconds, 0.012), 0.002)


def keys(f, seconds):
    t = span(seconds)
    bell = np.sin(2 * np.pi * f * 2 * t) * np.exp(-t * 5) * 1.3
    return fade(attack(np.sin(2 * np.pi * f * t + bell) * np.exp(-t * 1.5), 0.004), 0.06)


def bass(f, seconds):
    return fade(attack(low(tone(f, seconds, (1, 0.5, 0.22, 0.1)), 900) * decay(seconds, 0.5), 0.006), 0.03)


def pad(f, seconds):
    t = span(seconds)
    wave = sum(signal.sawtooth(2 * np.pi * f * (1 + d) * t + p) for d, p in ((-0.004, 0), (0.0035, 1.3), (0.0005, 2.1)))
    edge = np.minimum(np.minimum(t / (seconds * 0.25), (seconds - t) / (seconds * 0.25)), 1)
    return low(wave, 950) * edge * 0.3


def organ(f, seconds):
    wave = sum(signal.square(2 * np.pi * f * (1 + d) * span(seconds), 0.35) for d in (-0.003, 0.003))
    return fade(attack(band(wave, 250, 3600), 0.008), 0.03) * 0.4


def kick():
    return thump(135, 44, 0.32, 0.06)


def snare(soft=0.5):
    return band(rng.standard_normal(int(0.2 * RATE)), 900, 7500) * decay(0.2, 0.025 + 0.02 * (1 - soft)) * 0.6 + thump(210, 150, 0.2, 0.025) * 0.5


def rim():
    return metal([820, 1710], 0.06, 0.008)


def shaker(length=0.06):
    n = int(length * RATE)
    return band(rng.standard_normal(n), 4500, 12000) * np.hanning(n) * 0.5


def hat(length=0.05):
    return high(rng.standard_normal(int(length * RATE)), 7000) * decay(length, length / 5) * 0.4


class Song:
    def __init__(self, bpm, bars, beats=4):
        self.beat, self.bars, self.beats = 60 / bpm, bars, beats
        self.parts = {}

    def play(self, part, wave, bar, beat, gain=1.0, human=0.006):
        track = self.parts.setdefault(part, np.zeros(int(round(self.bars * self.beats * self.beat * RATE))))
        add(track, wave, max(0, (bar * self.beats + beat) * self.beat + rng.uniform(0, human)), gain * rng.uniform(0.9, 1.06))

    def mix(self, pans, wet, space=1.6):
        n = len(next(iter(self.parts.values())))
        out = np.zeros((n, 2))
        for name, track in self.parts.items():
            gain, pan, send = pans[name]
            # Every part gets the same strength while it sounds, and then its own level.
            window = RATE // 10
            pieces = (track[:n // window * window] ** 2).reshape(-1, window).mean(axis=1)
            track = track / max(1e-9, np.sqrt(np.percentile(pieces, 95))) * 0.1 * gain
            for side in (0, 1):
                level = np.cos((pan * (1 if side else -1) + 1) * np.pi / 4)
                tail = np.zeros(n)
                size = min(n, int(space * RATE))
                tail[:size] = low(rng.standard_normal(size) * np.exp(-np.arange(size) / RATE * 6.9 / space), 4500)
                tail /= np.sqrt((tail ** 2).sum())
                # The echo also goes around, so the song joins its own start.
                echo = np.fft.irfft(np.fft.rfft(track) * np.fft.rfft(tail), n)
                out[:, side] += level * (track + wet * send * echo)
        return np.tanh(out / np.percentile(np.abs(out), 99.9) * 1.1)


def chord(root, kind):
    shapes = {"maj7": (0, 4, 7, 11, 14), "m7": (0, 3, 7, 10, 14), "7": (0, 4, 7, 10, 14), "m": (0, 3, 7, 12, 15), "M": (0, 4, 7, 12, 16)}
    base = 12 * (int(root[-1]) + 1) + NOTES[root[:-1]]
    return [base + k for k in shapes[kind]]


def song_day():
    song = Song(92, 16)
    chords = [("C3", "maj7"), ("A2", "m7"), ("D3", "m7"), ("G2", "7"), ("F2", "maj7"), ("E3", "m7"), ("D3", "m7"), ("G2", "7")] * 2
    tune = {0: [(0, "E5"), (1.5, "G5"), (2.5, "B4")], 1: [(0.5, "C5"), (2, "E5"), (3, "D5")], 2: [(0, "F5"), (1, "E5"), (1.5, "D5"), (3, "A4")], 3: [(0.5, "B4"), (2, "D5")],
            4: [(0, "C5"), (1, "E5"), (1.5, "A5"), (3, "G5")], 5: [(0.5, "E5"), (1.5, "D5"), (2.5, "B4")], 6: [(0, "D5"), (1, "F5"), (2, "A5"), (3, "F5")], 7: [(0, "G5"), (1.5, "F5"), (2.5, "D5")],
            12: [(0, "A5"), (1.5, "G5"), (2, "E5")], 13: [(0, "G5"), (1.5, "E5"), (3, "B4")], 14: [(0.5, "D5"), (1.5, "F5"), (2.5, "E5")], 15: [(0, "D5"), (2, "B4")]}
    for bar, (root, kind) in enumerate(chords):
        notes = chord(root, kind)
        for beat in (0, 1.5, 2.5, 3.5) if bar % 2 else (0, 1, 2.5, 3):
            for k, note in enumerate(notes[1:]):
                song.play("guitar", pluck(hz(note + 12), 1.1, 0.45), bar, beat + k * 0.018, 0.5)
        for beat, step in ((0, 0), (1.5, 2), (2, 2), (3.5, 0)):
            song.play("bass", bass(hz(notes[0] - (12 if notes[0] > 47 else 0) + (7 if step else 0)), 0.8), bar, beat)
        for k in range(8):
            song.play("shaker", shaker(0.05 if k % 2 else 0.085), bar, k * 0.5, 0.6 if k % 2 else 1)
        for beat in (0, 1.5, 3) if bar % 2 == 0 else (1, 2.5):
            song.play("rim", rim(), bar, beat)
        song.play("kick", kick(), bar, 0)
        song.play("kick", kick(), bar, 2, 0.7)
        for beat, note in tune.get(bar, []):
            song.play("tune", marimba(hz(note)), bar, beat)
    save("MusicDay", song.mix({"guitar": (0.72, -0.3, 1), "bass": (1.0, 0, 0.1), "shaker": (0.22, 0.5, 0.5), "rim": (0.16, 0.3, 1), "kick": (0.45, 0, 0.1), "tune": (0.75, 0.25, 1.6)}, 0.35), 0.8, 5)


def song_night():
    song = Song(74, 16)
    chords = [("A2", "m7"), ("F2", "maj7"), ("D3", "m7"), ("E2", "7")] * 2 + [("F2", "maj7"), ("G2", "7"), ("A2", "m7"), ("A2", "m7"), ("F2", "maj7"), ("E2", "7"), ("A2", "m7"), ("E2", "7")]
    tune = {1: [(2, "E5"), (3, "C5")], 2: [(0, "D5"), (1.5, "F5"), (2.5, "E5")], 3: [(0, "B4")], 5: [(2, "A5"), (3, "G5")], 6: [(0, "F5"), (1.5, "E5"), (2.5, "D5")], 7: [(0, "E5"), (2.5, "G#4")],
            8: [(0, "A4"), (1, "C5"), (2, "E5")], 9: [(0, "D5"), (1.5, "B4")], 10: [(0, "C5"), (2, "A4")], 12: [(0, "A4"), (1, "C5"), (2, "G5")], 13: [(0, "F5"), (1.5, "E5"), (3, "B4")], 14: [(0, "A4")]}
    for bar, (root, kind) in enumerate(chords):
        notes = chord(root, kind)
        for note in notes[1:]:
            song.play("keys", keys(hz(note + 12), 2.6), bar, 0, 0.5)
            song.play("keys", keys(hz(note + 12), 1.0), bar, 2.66, 0.28)
            song.play("pad", pad(hz(note + 12), song.beat * 4.4), bar, 0)
        song.play("bass", bass(hz(notes[0]), 1.5), bar, 0)
        song.play("bass", bass(hz(notes[0] + (7 if bar % 2 else 0)), 0.9), bar, 2.33, 0.7)
        for beat in (0, 2.33):
            song.play("kick", kick(), bar, beat)
        for beat in (1, 3):
            song.play("snare", snare(0.2), bar, beat + 0.03)
        for k in range(8):
            song.play("hat", hat(0.07 if k == 5 else 0.035), bar, (k // 2) + (0.62 if k % 2 else 0), 0.5 if k % 2 else 0.9)
        for beat, note in tune.get(bar, []):
            song.play("tune", pluck(hz(note), 1.6, 0.25), bar, beat)
    n = len(song.parts["keys"])
    crackle = np.zeros(n)
    for _ in range(900):
        add(crackle, rng.standard_normal(rng.integers(8, 50)), rng.uniform(0, n / RATE), rng.uniform(0.1, 1) ** 3)
    song.parts["crackle"] = band(crackle, 900, 7000)
    save("MusicNight", song.mix({"keys": (1.0, -0.15, 1), "pad": (0.42, 0, 1), "bass": (1.05, 0, 0.1), "kick": (0.6, 0, 0.1), "snare": (0.3, 0.1, 0.9), "hat": (0.12, 0.35, 0.4), "tune": (0.45, 0.3, 1.8), "crackle": (0.05, 0, 0)}, 0.5, 2.2), 0.8, 5)


def song_chase():
    song = Song(146, 16)
    roots = ["E2", "E2", "G2", "A2", "E2", "E2", "C3", "B2"] * 2
    for bar, root in enumerate(roots):
        base = hz(root)
        for k in range(8):
            song.play("bass", low(bass(base * (2 if k in (3, 6) else 1), 0.19) + 0.35 * fade(attack(low(signal.sawtooth(2 * np.pi * base * span(0.19)), 1100), 0.004)), 1600), bar, k * 0.5, 1 if k % 2 == 0 else 0.75, 0.002)
        for beat in (0, 1.5, 2, 3.5) if bar % 2 else (0, 2, 2.5):
            song.play("kick", kick(), bar, beat, human=0.002)
        for beat in (1, 3):
            song.play("snare", snare(0.8), bar, beat, human=0.002)
        for k in range(16):
            song.play("hat", hat(0.03), bar, k * 0.25, 1 if k % 4 == 2 else 0.5, 0.002)
        for beat in (0, 0.75, 1.5) if bar % 2 == 0 else (2.5, 3.25):
            for note in (12, 15, 19):
                song.play("stab", organ(base * 2 ** ((note + 12) / 12), 0.13), bar, beat, human=0.002)
        if bar >= 8:
            for k, step in enumerate((0, 3, 7, 10, 12, 10, 7, 3)):
                song.play("tune", pluck(base * 2 ** ((step + 24) / 12), 0.35, 0.9), bar, k * 0.5, human=0.002)
        if bar % 4 == 3:
            for k in range(4):
                song.play("snare", snare(0.8), bar, 3 + k * 0.25, 0.5 + 0.12 * k, 0.002)
    save("MusicChase", song.mix({"bass": (1.15, 0, 0), "kick": (0.9, 0, 0), "snare": (0.5, 0, 0.6), "hat": (0.16, 0.3, 0.2), "stab": (0.5, -0.3, 1), "tune": (0.5, 0.35, 1)}, 0.25, 0.9), 0.85, 5)


def radio(wave):
    """The song through a small speaker."""
    mono = wave.mean(axis=1)
    twice = np.concatenate([mono, mono])
    return np.tanh(band(twice, 280, 4200) * 2.2)[len(mono):]


def song_cumbia():
    song = Song(98, 16)
    chords = [("A2", "m"), ("A2", "m"), ("D3", "m"), ("D3", "m"), ("E2", "7"), ("E2", "7"), ("A2", "m"), ("A2", "m")] * 2
    first = [[(0.5, "E5"), (1, "E5"), (1.5, "D5"), (2, "C5"), (3, "A4")], [(0.5, "C5"), (1, "D5"), (1.5, "E5"), (2.5, "A5")], [(0.5, "F5"), (1, "F5"), (1.5, "E5"), (2, "D5"), (3, "A4")], [(0.5, "D5"), (1.5, "F5"), (2.5, "A5")],
             [(0.5, "G#5"), (1, "G#5"), (1.5, "F5"), (2, "E5"), (3, "D5")], [(0.5, "B4"), (1.5, "D5"), (2.5, "E5")], [(0, "C5"), (1, "B4"), (1.5, "A4"), (2.5, "E5")], [(0, "A4")]]
    for bar, (root, kind) in enumerate(chords):
        notes = chord(root, kind)
        for beat, step in ((0, 0), (1, 2), (1.5, 1), (2, 0), (3, 2), (3.5, 1)):
            song.play("bass", bass(hz(notes[step]), 0.4), bar, beat)
        for beat in (0.5, 1.5, 2.5, 3.5):
            for note in notes[1:4]:
                song.play("chords", organ(hz(note + 12), 0.14), bar, beat)
        for beat in range(4):
            song.play("scraper", shaker(0.16), bar, beat, 1)
            song.play("scraper", shaker(0.05), bar, beat + 0.5, 0.8)
            song.play("scraper", shaker(0.05), bar, beat + 0.75, 0.8)
        for beat in (0, 2):
            song.play("kick", kick(), bar, beat)
        for beat in (1, 2.75, 3) if bar % 2 else (1, 3):
            song.play("drum", thump(330, 240, 0.16, 0.03), bar, beat)
        for beat, note in first[bar % 8]:
            f = hz(note)
            song.play("tune", organ(f, 0.3) if bar < 8 else pluck(f, 0.7, 0.8), bar, beat)
    save("RadioCumbia", radio(song.mix({"bass": (1.1, 0, 0), "chords": (0.5, 0, 0.5), "scraper": (0.3, 0, 0), "kick": (0.7, 0, 0), "drum": (0.45, 0, 0.5), "tune": (0.9, 0, 0.8)}, 0.25, 0.9)), 0.7, 4)


def song_neon():
    song = Song(106, 16)
    chords = [("A2", "m"), ("F2", "M"), ("C3", "M"), ("G2", "M")] * 4
    tune = [[(0, "E5"), (1.5, "D5"), (2, "C5")], [(0, "A4"), (2, "C5"), (3, "D5")], [(0, "E5"), (1.5, "G5"), (2.5, "E5")], [(0, "D5"), (2, "B4")]]
    for bar, (root, kind) in enumerate(chords):
        notes = chord(root, kind)
        for k in range(8):
            song.play("bass", bass(hz(notes[0]), 0.26), bar, k * 0.5, human=0.002)
        for k in range(16):
            song.play("arp", fade(attack(low(signal.square(2 * np.pi * hz(notes[(0, 1, 2, 3, 4, 3, 2, 1)[k % 8]] + 24) * span(0.14)), 3000), 0.003), 0.05), bar, k * 0.25, 0.9 if k % 4 == 0 else 0.6, 0.002)
        for note in notes[:3]:
            song.play("pad", pad(hz(note + 12), song.beat * 4.3), bar, 0)
        for beat in range(4):
            song.play("kick", kick(), bar, beat, human=0.002)
            song.play("hat", hat(0.06), bar, beat + 0.5, human=0.002)
        for beat in (1, 3):
            song.play("snare", snare(0.5), bar, beat, human=0.002)
        if bar >= 4:
            for beat, note in tune[bar % 4]:
                song.play("tune", tone(hz(note), 0.75, (1, 0.4, 0.3, 0.1), 0.006) * np.hanning(int(0.75 * RATE)) ** 0.5, bar, beat)
    save("RadioNeon", radio(song.mix({"bass": (1.1, 0, 0), "arp": (1.0, 0, 0.6), "pad": (0.5, 0, 1), "kick": (0.8, 0, 0), "hat": (0.15, 0, 0), "snare": (0.45, 0, 1), "tune": (0.8, 0, 1)}, 0.35, 1.4)), 0.7, 4)


if __name__ == "__main__":
    for part in (ambience, steps, objects, town, song_day, song_night, song_chase, song_cumbia, song_neon):
        part()
        print(part.__name__)
