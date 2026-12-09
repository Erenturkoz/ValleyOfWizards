"""Deterministic synthesis of the elemental sound effects used by Buyucu Arena.

Usage (from the repo root):  python -I tools/synth_sfx.py [output_dir]
Writes 44.1 kHz, 16-bit, mono WAV files (peak -3 dBFS) to
Assets/_Project/Audio/Generated/ by default. Needs Python 3 + numpy only.
"""
import os
import sys
import wave

import numpy as np

SR = 44100
PEAK = 10 ** (-3 / 20)  # -3 dBFS
SEED = 20261209


# ---------------------------------------------------------------- helpers
def t_axis(dur):
    return np.arange(int(SR * dur)) / SR


def biquad(x, kind, freq, q=0.707):
    """RBJ biquad filter (lp, hp, bp) written out sample by sample."""
    w0 = 2 * np.pi * freq / SR
    alpha = np.sin(w0) / (2 * q)
    cw = np.cos(w0)
    if kind == "lp":
        b = [(1 - cw) / 2, 1 - cw, (1 - cw) / 2]
    elif kind == "hp":
        b = [(1 + cw) / 2, -(1 + cw), (1 + cw) / 2]
    elif kind == "bp":
        b = [alpha, 0.0, -alpha]
    else:
        raise ValueError(kind)
    a0 = 1 + alpha
    a1, a2 = -2 * cw / a0, (1 - alpha) / a0
    b0, b1, b2 = b[0] / a0, b[1] / a0, b[2] / a0
    y = np.zeros(len(x))
    x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        xi = x[i]
        yi = b0 * xi + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        y[i] = yi
        x2, x1 = x1, xi
        y2, y1 = y1, yi
    return y


def sweep_bandpass(x, f_start, f_end, q, block=256):
    """Band-pass whose centre moves from f_start to f_end (block-wise, state carried)."""
    y = np.zeros(len(x))
    s = [0.0, 0.0, 0.0, 0.0]  # x1 x2 y1 y2
    n = len(x)
    for start in range(0, n, block):
        f = f_start + (f_end - f_start) * start / max(1, n)
        w0 = 2 * np.pi * f / SR
        alpha = np.sin(w0) / (2 * q)
        a0 = 1 + alpha
        b0, b2 = alpha / a0, -alpha / a0
        a1, a2 = -2 * np.cos(w0) / a0, (1 - alpha) / a0
        x1, x2, y1, y2 = s
        for i in range(start, min(n, start + block)):
            xi = x[i]
            yi = b0 * xi + b2 * x2 - a1 * y1 - a2 * y2
            y[i] = yi
            x2, x1 = x1, xi
            y2, y1 = y1, yi
        s = [x1, x2, y1, y2]
    return y


def noise(rng, n):
    return rng.standard_normal(n)


def adsr_exp(n, attack, decay_tau):
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return a * np.exp(-t / decay_tau)


def fade(x, fin=0.005, fout=0.02):
    x = x.copy()
    ni, no = int(SR * fin), int(SR * fout)
    if ni:
        x[:ni] *= np.linspace(0, 1, ni)
    if no:
        x[-no:] *= np.linspace(1, 0, no)
    return x


def normalise(x):
    p = np.max(np.abs(x))
    return x * (PEAK / p) if p > 0 else x


def make_loop(x, n, xfade):
    """x has n + xfade samples; blend the tail into the head so the loop is seamless."""
    out = x[:n].copy()
    ramp = np.linspace(0, 1, xfade)
    out[:xfade] = out[:xfade] * np.sqrt(ramp) + x[n:n + xfade] * np.sqrt(1 - ramp)
    return out


def crackle_burst(rng, n, f, q, tau):
    """Short decaying bandpassed noise burst, length n samples."""
    b = biquad(noise(rng, n), "bp", f, q)
    return b * np.exp(-np.arange(n) / SR / tau)


def scatter(out, rng, count, length, fn, lo=0.0, hi=1.0):
    n = len(out)
    for _ in range(count):
        pos = int(rng.uniform(lo, hi) * (n - length))
        amp = rng.uniform(0.3, 1.0)
        out[pos:pos + length] += amp * fn()


def write_wav(path, x):
    pcm = np.clip(x, -1, 1)
    pcm = (pcm * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


# ---------------------------------------------------------------- sounds
def fire_crackle_loop(rng):
    n, xf = SR * 4, SR // 4
    total = n + xf
    rumble = biquad(biquad(noise(rng, total), "lp", 400), "lp", 400) * 4
    hiss = biquad(noise(rng, total), "bp", 2500, 0.5) * 0.15
    cr = np.zeros(total)
    bl = int(SR * 0.04)
    scatter(cr, rng, 55, bl, lambda: crackle_burst(rng, bl, rng.uniform(1200, 4500), 2.0, 0.008) * 4)
    # a few louder pops
    scatter(cr, rng, 8, bl, lambda: crackle_burst(rng, bl, rng.uniform(800, 2000), 3.0, 0.012) * 8)
    x = rumble * 0.6 + hiss + cr
    return normalise(make_loop(x, n, xf))


def fire_cast(rng):
    n = int(SR * 0.6)
    t = np.arange(n) / SR
    whoosh = sweep_bandpass(noise(rng, n), 400, 2200, 1.2)
    env = np.sin(np.pi * np.clip(t / 0.6, 0, 1)) ** 1.5
    cr = np.zeros(n)
    bl = int(SR * 0.03)
    scatter(cr, rng, 22, bl, lambda: crackle_burst(rng, bl, rng.uniform(1500, 5000), 2.0, 0.006) * 3, 0.1, 1.0)
    low = biquad(noise(rng, n), "lp", 250) * np.exp(-t / 0.2) * 3
    x = whoosh * env * 3 + cr * np.exp(-t / 0.35) + low
    return normalise(fade(x, 0.01, 0.05))


def wind_gust(rng):
    n = int(SR * 0.8)
    t = np.arange(n) / SR
    x = sweep_bandpass(noise(rng, n), 500, 1800, 2.0)
    x += 0.6 * sweep_bandpass(noise(rng, n), 900, 300, 3.0)
    env = np.sin(np.pi * np.clip(t / 0.8, 0, 1)) ** 2
    return normalise(fade(x * env, 0.02, 0.06))


def water_splash(rng):
    n = int(SR * 0.6)
    t = np.arange(n) / SR
    body = biquad(noise(rng, n), "bp", 1800, 0.7) * adsr_exp(n, 0.005, 0.12)
    out = body * 1.0
    # bubble / droplet chirps: rising sine blips
    for _ in range(14):
        start = rng.uniform(0.0, 0.45)
        f0 = rng.uniform(500, 1400)
        ln = int(SR * rng.uniform(0.03, 0.07))
        i0 = int(start * SR)
        tt = np.arange(ln) / SR
        f = f0 * (1 + 3 * tt / (ln / SR))
        ph = 2 * np.pi * np.cumsum(f) / SR
        blip = np.sin(ph) * np.exp(-tt / 0.015) * rng.uniform(0.2, 0.5)
        out[i0:i0 + ln] += blip[: n - i0]
    out += biquad(noise(rng, n), "hp", 4000) * adsr_exp(n, 0.002, 0.05) * 0.3
    return normalise(fade(out, 0.002, 0.05))


def rain_loop(rng):
    n, xf = SR * 4, SR // 4
    total = n + xf
    base = biquad(biquad(noise(rng, total), "hp", 2500), "lp", 9000)
    wash = biquad(noise(rng, total), "bp", 5000, 0.5)
    drops = np.zeros(total)
    bl = int(SR * 0.012)
    scatter(drops, rng, 260, bl, lambda: crackle_burst(rng, bl, rng.uniform(3000, 8000), 1.5, 0.002) * 6)
    x = base * 0.5 + wash * 0.3 + drops
    return normalise(make_loop(x, n, xf))


def steam_hiss(rng):
    n = int(SR * 0.8)
    t = np.arange(n) / SR
    x = biquad(biquad(noise(rng, n), "hp", 3500), "hp", 3500)
    x += 0.4 * biquad(noise(rng, n), "bp", 6500, 1.0)
    env = np.clip(t / 0.04, 0, 1) * np.exp(-t / 0.28)
    return normalise(fade(x * env, 0.005, 0.08))


def frost_shimmer(rng):
    n = int(SR * 0.7)
    t = np.arange(n) / SR
    out = np.zeros(n)
    base = [2093.0, 2637.0, 3136.0, 3951.0, 5274.0]
    for i, f in enumerate(base):
        for det in (-0.004, 0.0, 0.004):  # slight detune for glassy beating
            delay = i * 0.04 + rng.uniform(0, 0.01)
            d = int(delay * SR)
            tt = t[: n - d]
            ph = rng.uniform(0, 2 * np.pi)
            s = np.sin(2 * np.pi * f * (1 + det) * tt + ph) * np.exp(-tt / (0.25 - 0.03 * i))
            out[d:] += s / (1 + 0.3 * i)
    out += biquad(noise(rng, n), "hp", 7000) * adsr_exp(n, 0.002, 0.04) * 0.4
    return normalise(fade(out, 0.003, 0.08))


def lightning_crackle(rng):
    n = int(SR * 0.5)
    t = np.arange(n) / SR
    imp = np.zeros(n)
    # random impulse bursts, denser early
    pos = np.unique((rng.beta(1.0, 2.5, 60) * (n - 1)).astype(int))
    for p in pos:
        imp[p] += rng.uniform(0.4, 1.0) * rng.choice([-1, 1])
    # resonant filter rings on each impulse
    x = biquad(imp, "bp", 2800, 8.0) * 6
    x += biquad(imp, "bp", 1100, 5.0) * 3
    x += biquad(noise(rng, n), "hp", 5000) * 0.1 * np.exp(-t / 0.15)
    env = np.exp(-t / 0.25)
    return normalise(fade(x * env, 0.001, 0.05))


def victory_chime(rng):
    dur = 1.5
    n = int(SR * dur)
    out = np.zeros(n)
    notes = [523.25, 659.25, 783.99, 1046.50]  # C5 E5 G5 C6
    partials = [(1.0, 1.0, 0.9), (2.76, 0.45, 0.55), (5.4, 0.2, 0.3), (8.93, 0.1, 0.2)]
    for i, f in enumerate(notes):
        start = int(i * 0.18 * SR)
        ln = n - start
        tt = np.arange(ln) / SR
        tone = np.zeros(ln)
        for ratio, amp, tau in partials:
            tone += amp * np.sin(2 * np.pi * f * ratio * tt) * np.exp(-tt / (tau * (1.3 if i == 3 else 0.9)))
        tone *= np.clip(tt / 0.003, 0, 1)
        out[start:] += tone * (0.8 + 0.1 * i)
    return normalise(fade(out, 0.002, 0.12))


SOUNDS = [
    ("fire_crackle_loop.wav", fire_crackle_loop, 4.0, True),
    ("fire_cast.wav", fire_cast, 0.6, False),
    ("wind_gust.wav", wind_gust, 0.8, False),
    ("water_splash.wav", water_splash, 0.6, False),
    ("rain_loop.wav", rain_loop, 4.0, True),
    ("steam_hiss.wav", steam_hiss, 0.8, False),
    ("frost_shimmer.wav", frost_shimmer, 0.7, False),
    ("lightning_crackle.wav", lightning_crackle, 0.5, False),
    ("victory_chime.wav", victory_chime, 1.5, False),
]


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(root, "Assets", "_Project", "Audio", "Generated")
    os.makedirs(out_dir, exist_ok=True)
    print(f"{'file':26} {'dur s':>6} {'peak dBFS':>10} {'loop-seam':>10}")
    for i, (name, fn, _, loop) in enumerate(SOUNDS):
        rng = np.random.default_rng(SEED + i)  # per-sound seed: order-independent
        x = fn(rng)
        write_wav(os.path.join(out_dir, name), x)
        peak = 20 * np.log10(np.max(np.abs(x)))
        seam = f"{abs(x[0] - x[-1]):.3f}" if loop else "-"
        print(f"{name:26} {len(x) / SR:6.2f} {peak:10.2f} {seam:>10}")


if __name__ == "__main__":
    main()
