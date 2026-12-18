#!/usr/bin/env python3
"""Offline generator for the FLORA diagnostic test signals (POLISH X1).

Original synthetic fixtures: 48 kHz, mono, PCM16. Deterministic (seed 144).
Run:  python3 -I generate_test_signals.py [output_dir]
Definitions follow POLISH_PLAN.md "Audio · offline numerical probes".
"""
import sys
import wave
from pathlib import Path

import numpy as np

SR = 48000
SEED = 144
BPM = 120.0
BEAT = 60.0 / BPM          # 0.5 s
SIXTEENTH = BEAT / 4.0     # 0.125 s
MIX_HEADROOM = 0.7         # fixed gain so the summed mix peaks below 1.0
TONES_HZ =(40, 120, 350, 1000, 3000, 6000, 12000)


def write_wav(path, x):
    x = np.clip(x, -1.0, 1.0)
    pcm = np.round(x * 32767.0).astype("<i2")
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def kick(n, rng):
    out = np.zeros(n)
    t = np.arange(n) / SR
    b = np.mod(t, BEAT)
    return 0.65 * np.sin(2 * np.pi * (48 * b + 2.1 * (1 - np.exp(-43 * b)))) * np.exp(-14 * b)


def snare(n, rng):
    noise = rng.uniform(-1, 1, n)
    t = np.arange(n) / SR
    out = np.zeros(n)
    beat_len = int(BEAT * SR)
    for k in range(int(np.ceil(n / beat_len))):
        if k % 4 not in (1, 3):           # beats 2 and 4 of each bar
            continue
        s = k * beat_len
        e = min(n, s + beat_len)
        tt = np.arange(e - s) / SR
        env = np.exp(-31 * tt)
        out[s:e] = (0.35 * noise[s:e] + 0.2 * np.sin(2 * np.pi * 200 * tt)) * env
    return out


def hihat(n, rng):
    noise = rng.uniform(-1, 1, n)
    hp = np.diff(noise, prepend=0.0)       # first-difference = high-pass
    step = int(SIXTEENTH * SR)
    out = np.zeros(n)
    for s in range(0, n, step):
        e = min(n, s + step)
        tt = np.arange(e - s) / SR
        out[s:e] = 0.12 * hp[s:e] * np.exp(-82 * tt)
    return out


def pad(n):
    t = np.arange(n) / SR
    return 0.12 * np.sin(2 * np.pi * 220 * t)


def log_sweep(dur, amp=0.3, f0=20.0, f1=20000.0):
    t = np.arange(int(dur * SR)) / SR
    k = np.log(f1 / f0) / dur
    phase = 2 * np.pi * f0 * (np.exp(k * t) - 1) / k
    return amp * np.sin(phase)


def tones(amp=0.3, dur=3.0, gap=1.0):
    parts = []
    for f in TONES_HZ:
        t = np.arange(int(dur * SR)) / SR
        parts.append(amp * np.sin(2 * np.pi * f * t))
        parts.append(np.zeros(int(gap * SR)))
    return np.concatenate(parts)


def main():
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parent
    out.mkdir(parents=True, exist_ok=True)
    n16 = 16 * SR
    rng = np.random.default_rng(SEED)
    # kick, snare, hihat share one stream in the plan's probe: snare first, then hat.
    sn = snare(n16, rng)
    hh = hihat(n16, rng)
    kk = kick(n16, rng)
    mix = MIX_HEADROOM * (kk + sn + hh + pad(n16))   # raw peak 1.38 would clip

    write_wav(out / "sweep_20_20k_20s.wav", log_sweep(20.0))
    write_wav(out / "tones_40_120_350_1k_3k_6k_12k.wav", tones())
    write_wav(out / "kick_120bpm.wav", kick(16 * SR, rng))
    write_wav(out / "snare_120bpm.wav", sn)
    write_wav(out / "hihat_16ths.wav", hh)
    write_wav(out / "silence_10s.wav", np.zeros(10 * SR))
    write_wav(out / "mix_loop_16s.wav", mix)
    print("wrote 7 files to", out)


if __name__ == "__main__":
    main()
