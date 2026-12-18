import math
import os
import random
import struct
import wave

ROOT = os.path.join("Assets", "Audio")
RATE = 22050
os.makedirs(ROOT, exist_ok=True)


def save(name, samples):
    with wave.open(os.path.join(ROOT, name), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        frames = (struct.pack("<h", int(max(-1, min(1, s)) * 32767)) for s in samples)
        out.writeframes(b"".join(frames))


def envelope(t, duration, attack=0.01, release=0.15):
    return min(1, t / attack) * min(1, (duration - t) / release)


# A quiet, original ambient drone with slow harmonic movement.
duration = 24
random.seed(24)
noise = [random.uniform(-1, 1) for _ in range(RATE * duration)]
music = []
for i in range(RATE * duration):
    t = i / RATE
    swell = 0.65 + 0.35 * math.sin(2 * math.pi * t / duration)
    drone = (0.42 * math.sin(2 * math.pi * 55 * t)
             + 0.24 * math.sin(2 * math.pi * 82.41 * t + 0.3)
             + 0.16 * math.sin(2 * math.pi * 110 * t + 0.8)
             + 0.08 * math.sin(2 * math.pi * 164.81 * t + math.sin(t * 0.23)))
    music.append((drone + noise[i] * 0.018) * swell * 0.38)
save("abyss_ambience.wav", music)


def sweep(name, seconds, start_hz, end_hz, grit=0.0, mix=0.22):
    count = int(RATE * seconds)
    phase = 0.0
    samples = []
    random.seed(name)
    for i in range(count):
        t = i / RATE
        f = start_hz + (end_hz - start_hz) * (t / seconds)
        phase += 2 * math.pi * f / RATE
        tone = math.sin(phase) + 0.28 * math.sin(phase * 2.01)
        tone += random.uniform(-1, 1) * grit
        samples.append(tone * envelope(t, seconds, 0.006, min(0.18, seconds * 0.55)) * mix)
    save(name, samples)


sweep("blade.wav", 0.24, 780, 170, 0.08, 0.3)
sweep("projectile.wav", 0.32, 420, 1050, 0.025, 0.24)
sweep("arcane.wav", 0.55, 180, 920, 0.035, 0.2)
