"""Synthesised block sounds for GW Oil Industry (our own, no recordings): seamless mono loops, 16-bit 44.1 kHz WAV.
Run: python3 make_sounds.py  -> ../mod/Audio/GWOil/*.wav"""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "mod", "Audio", "GWOil")
rng = np.random.default_rng(7)


def t_axis(sec):
    return np.arange(int(SR * sec)) / SR


def lowpass(x, fc):
    """One-pole low pass run twice (12 dB/oct), circular so loops stay seamless."""
    a = np.exp(-2 * np.pi * fc / SR)
    for _ in range(2):
        y = np.empty_like(x); acc = 0.0
        for _pass in range(2):                       # second pass warms the filter state so the start matches the end
            for i in range(len(x)):
                acc = (1 - a) * x[i] + a * acc
                y[i] = acc
        x = y
    return x


def bandnoise(n, lo, hi):
    f = np.fft.rfft(rng.normal(size=n))
    fr = np.fft.rfftfreq(n, 1 / SR)
    f[(fr < lo) | (fr > hi)] = 0
    x = np.fft.irfft(f, n)                           # FFT noise is periodic: loops without a seam
    return x / (np.abs(x).max() + 1e-9)


def pulses(t, rate, width, jitter=0.0, shape=None):
    """Periodic combustion pulses: decaying bursts at rate Hz. Rate is snapped so whole cycles fit the loop."""
    n = len(t)
    period = n / max(1, round(rate * n / SR))
    out = np.zeros(n)
    k = 0
    while k * period < n:
        i0 = int(k * period + rng.normal(0, jitter * period))
        L = int(width * SR)
        idx = (np.arange(L) + i0) % n
        env = np.exp(-np.arange(L) / (L / 4)) * (shape[k % len(shape)] if shape else 1)
        out[idx] += env * rng.normal(1, 0.15)
        k += 1
    return out


def snap(f, sec):
    return round(f * sec) / sec                      # whole number of cycles in the loop


def tone(t, f, sec):
    return np.sin(2 * np.pi * snap(f, sec) * t)


def norm(x, peak=0.85):
    return x / (np.abs(x).max() + 1e-9) * peak


def save(name, x):
    os.makedirs(OUT, exist_ok=True)
    x = np.clip(norm(x), -1, 1)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def fade_in(x, sec):
    n = int(sec * SR); e = np.ones(len(x)); e[:n] = np.linspace(0, 1, n) ** 2
    return x * e


def fade_out(x, sec):
    n = int(sec * SR); e = np.ones(len(x)); e[-n:] = np.linspace(1, 0, n) ** 2
    return x * e


def marine_v16(sec=4.0):
    t = t_axis(sec)
    n = len(t)
    fire = pulses(t, 100, 0.012, 0.03, shape=[1, .7, .9, .6, 1, .75, .85, .65])       # V16 at 750 rpm
    body = lowpass(fire * bandnoise(n, 30, 900), 260) * 3
    rumble = 0.5 * tone(t, 50, sec) + 0.3 * tone(t, 100, sec) + 0.15 * tone(t, 12.5, sec)
    rumble *= 0.6 + 0.4 * (0.5 + 0.5 * tone(t, 12.5, sec))
    clatter = pulses(t, 200, 0.003, 0.08) * bandnoise(n, 1500, 5000) * 0.25            # valve gear
    turbo = (0.08 * tone(t, 1850, sec) + 0.05 * tone(t, 3700, sec)) * (1 + 0.1 * tone(t, 0.5, sec))
    air = bandnoise(n, 200, 3000) * 0.08
    return norm(body) + 0.55 * rumble + clatter + turbo + air


def diesel_gen(sec=3.0):
    t = t_axis(sec); n = len(t)
    fire = pulses(t, 50, 0.016, 0.04, shape=[1, .8, .95, .75])                          # inline 4 at 1500 rpm
    body = lowpass(fire * bandnoise(n, 40, 1200), 380) * 3
    knock = pulses(t, 50, 0.004, 0.02) * bandnoise(n, 1800, 6000) * 0.35                 # diesel knock
    hum = 0.35 * tone(t, 25, sec) + 0.25 * tone(t, 50, sec)
    fan = bandnoise(n, 300, 2500) * 0.12 * (1 + 0.2 * tone(t, 6, sec))
    return norm(body) + knock + hum + fan


def shaft_gen(sec=3.0):
    t = t_axis(sec); n = len(t)
    hum = 0.5 * tone(t, 60, sec) + 0.35 * tone(t, 120, sec) + 0.2 * tone(t, 180, sec) + 0.1 * tone(t, 360, sec)
    whine = 0.12 * tone(t, 940, sec) * (1 + 0.15 * tone(t, 0.67, sec))
    fan = bandnoise(n, 150, 1800) * 0.25
    return hum + whine + fan


def drive_shaft(sec=3.0):
    t = t_axis(sec); n = len(t)
    whir = bandnoise(n, 80, 700) * (0.7 + 0.3 * tone(t, 12.5, sec))
    tick = pulses(t, 12.5, 0.006, 0.0) * bandnoise(n, 2000, 6000) * 0.2
    return 0.6 * whir + tick + 0.2 * tone(t, 37.5, sec)


def tower(sec=5.0):
    t = t_axis(sec); n = len(t)
    roar = lowpass(bandnoise(n, 20, 4000), 300) * (0.8 + 0.2 * tone(t, 0.4, sec))        # burners
    bub = np.zeros(n)
    for _ in range(90):                                                                    # boiling in the column
        i0 = rng.integers(0, n); L = int(SR * rng.uniform(0.02, 0.06)); f = rng.uniform(180, 520)
        k = np.arange(L); idx = (k + i0) % n
        bub[idx] += np.sin(2 * np.pi * (f + k / L * f * 0.8) * k / SR) * np.exp(-k / (L / 3)) * rng.uniform(0.3, 1)
    flow = bandnoise(n, 400, 2500) * 0.15
    return 1.2 * norm(roar) + 0.5 * norm(bub) + flow


def pump(sec=3.0):
    t = t_axis(sec); n = len(t)
    motor = 0.35 * tone(t, 120, sec) + 0.25 * tone(t, 240, sec) + 0.15 * tone(t, 480, sec) + 0.08 * tone(t, 1440, sec)
    flow = bandnoise(n, 300, 3000) * (0.35 + 0.1 * tone(t, 3, sec))
    gear = pulses(t, 48, 0.004) * bandnoise(n, 1000, 4000) * 0.15
    return motor + flow + gear


def heater(sec=4.0):
    t = t_axis(sec); n = len(t)
    sep = 0.3 * tone(t, 160, sec) + 0.25 * tone(t, 320, sec) + 0.15 * tone(t, 1280, sec) * (1 + 0.2 * tone(t, 0.5, sec))
    steam = bandnoise(n, 2500, 9000) * (0.3 + 0.1 * tone(t, 0.75, sec))
    burble = lowpass(bandnoise(n, 20, 1000), 150) * 0.5
    return sep + steam + norm(burble) * 0.4


if __name__ == "__main__":
    for name, fn in (("GWMarineV16", marine_v16), ("GWDieselGen", diesel_gen), ("GWShaftGen", shaft_gen), ("GWDriveShaft", drive_shaft),
                     ("GWTower", tower), ("GWPump", pump), ("GWHeater", heater)):
        x = norm(fn())
        save(name + "_Loop", x)
        save(name + "_Start", fade_in(x[: SR * 1], 0.8))
        save(name + "_End", fade_out(x[: SR * 1], 0.9))
        print(name, len(x) / SR, "s")
