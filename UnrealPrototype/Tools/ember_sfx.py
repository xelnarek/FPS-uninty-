"""Generate deterministic mono effects for Unreal's sound wave importer."""
import array
import math
import random
import sys
import wave
from pathlib import Path

RATE = 48000
# Seconds, initial Hz, end Hz, filtered noise mix. No music or voice samples.
CUES = {
    "Cast": (.24, 710, 105, .31), "Impact": (.14, 235, 68, .47),
    "Pierce": (.39, 1030, 144, .17), "LanceHit": (.30, 124, 716, .32),
    "Scatter": (.25, 487, 78, .65), "StarHit": (.19, 1314, 658, .39),
    "Shatter": (.54, 167, 36, .58), "Dash": (.32, 132, 550, .85),
    "Hurt": (.32, 138, 46, .22), "Fallen": (1.2, 112, 31, .46),
    "Surge": (.55, 318, 1130, .13), "Select": (.10, 620, 480, .08),
    "Knight": (.54, 158, 247, .33), "Maw": (.40, 88, 52, .69),
    "Oracle": (.94, 425, 930, .12), "Bell": (1.9, 98, 98, .08),
    "Shard": (.83, 1060, 411, .22), "Cinder": (1.35, 76, 35, .58),
    "Wisp": (.72, 920, 350, .25), "Wind": (8, 0, 0, 1),
    "Heart": (1, 57, 57, 0),
}


def samples(name):
    duration, start, end, noise = CUES[name]
    n = round(duration * RATE)
    rng = random.Random("Ember/" + name)
    pcm = array.array("h")
    phase = low = mid = 0.
    for i in range(n):
        t, u = i / RATE, i / n
        raw = rng.uniform(-1, 1)
        low += .015 * (raw - low)
        mid += .32 * (raw - mid)
        phase += math.tau * (start + (end - start) * u) / RATE
        edge = min(1., t * 280, (n - 1 - i) / (RATE * .02))
        if name == "Wind":
            value = (low * 2.4 + mid * .085) * (.65 + .25 * math.sin(math.tau * u * 3))
        elif name == "Heart":
            dt = t if t < .18 else t - .18
            value = math.sin(phase) * math.sin(math.pi * min(1., dt / .125)) * (.8 if t < .18 else .52)
        elif name == "Bell":
            value = sum(g * math.sin(math.tau*f*t) * math.exp(-k*t)
                        for g, f, k in ((.44, 98, 2.2), (.23, 251, 3.1), (.15, 419, 4.3)))
            value += .08 * raw * math.exp(-55*t)
        else:
            body = .68 * math.sin(phase) + .21 * math.sin(phase * 2.013)
            grit = mid - low + .3 * raw * math.exp(-38*t)
            value = ((1-noise)*body + noise*grit) * (1-u)**1.6
            if name in ("Shatter", "Shard", "Impact", "StarHit"):
                for delay, freq in ((.017, 1941), (.041, 3357), (.072, 2580)):
                    dt = max(0., t-delay)
                    value += .15 * math.sin(math.tau*freq*dt) * math.exp(-32*dt)
        pcm.append(round(26000 * math.tanh(value) * edge))
    if sys.byteorder == "big":
        pcm.byteswap()
    return pcm.tobytes()


def write_wave(folder, name):
    path = Path(folder) / ("S_" + name + ".wav")
    with wave.open(str(path), "wb") as out:
        out.setparams((1, 2, RATE, 0, "NONE", "NONE"))
        out.writeframes(samples(name))
    return str(path)
