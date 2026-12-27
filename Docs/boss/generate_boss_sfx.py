#!/usr/bin/env python3
"""
Standalone Procedural Dark-Fantasy Boss SFX Generator for ThungLungVanMoc (Map 1D)
Outputs 6 mono, 44100 Hz, 16-bit PCM WAV files peak-normalized to -1.0 dBFS into output_boss_sfx/.

Uses numpy/scipy if installed for faster synthesis; automatically falls back to pure
Python standard library (wave, math, random, struct) if numpy is not available.

Usage (run strictly OUTSIDE Unity's Assets/ folder):
    python generate_boss_sfx.py
"""

import math
import os
import random
import struct
import wave

SAMPLE_RATE = 44100
TARGET_PEAK_DB = -1.0
TARGET_PEAK = 10.0 ** (TARGET_PEAK_DB / 20.0)  # ~0.89125
OUTPUT_DIR = "output_boss_sfx"

try:
    import numpy as np
    try:
        from scipy import signal as sp_signal
        HAS_SCIPY = True
    except ImportError:
        HAS_SCIPY = False
    HAS_NUMPY = True
except ImportError:
    HAS_NUMPY = False
    HAS_SCIPY = False


def clamp(v, lo=-1.0, hi=1.0):
    return lo if v < lo else (hi if v > hi else v)


def smooth_step(x):
    x = clamp(x, 0.0, 1.0)
    return x * x * (3.0 - 2.0 * x)


class Biquad:
    """Direct Form II Transposed biquad filter (lowpass, highpass, bandpass)."""
    def __init__(self):
        self.b0 = 1.0
        self.b1 = 0.0
        self.b2 = 0.0
        self.a1 = 0.0
        self.a2 = 0.0
        self.z1 = 0.0
        self.z2 = 0.0

    def reset(self):
        self.z1 = 0.0
        self.z2 = 0.0

    def set_coeffs(self, mode, freq, q=0.7071):
        freq = max(18.0, min(SAMPLE_RATE * 0.48, freq))
        q = max(0.15, q)
        w0 = 2.0 * math.pi * freq / SAMPLE_RATE
        cos_w0 = math.cos(w0)
        sin_w0 = math.sin(w0)
        alpha = sin_w0 / (2.0 * q)
        a0 = 1.0 + alpha
        inv_a0 = 1.0 / a0

        if mode == "lp":
            self.b0 = ((1.0 - cos_w0) * 0.5) * inv_a0
            self.b1 = (1.0 - cos_w0) * inv_a0
            self.b2 = self.b0
        elif mode == "hp":
            self.b0 = ((1.0 + cos_w0) * 0.5) * inv_a0
            self.b1 = -(1.0 + cos_w0) * inv_a0
            self.b2 = self.b0
        elif mode == "bp":
            self.b0 = alpha * inv_a0
            self.b1 = 0.0
            self.b2 = -alpha * inv_a0
        else:
            raise ValueError(f"Unknown mode: {mode}")

        self.a1 = (-2.0 * cos_w0) * inv_a0
        self.a2 = (1.0 - alpha) * inv_a0

    def process_sample(self, x):
        y = self.b0 * x + self.z1
        self.z1 = self.b1 * x - self.a1 * y + self.z2
        self.z2 = self.b2 * x - self.a2 * y
        return y


def apply_static_filter(buf, mode, freq, q=0.7071):
    if HAS_NUMPY and HAS_SCIPY:
        nyq = SAMPLE_RATE * 0.5
        f = max(18.0, min(nyq * 0.96, freq))
        w0 = 2.0 * math.pi * f / SAMPLE_RATE
        cos_w0 = math.cos(w0)
        sin_w0 = math.sin(w0)
        alpha = sin_w0 / (2.0 * max(0.15, q))
        a0 = 1.0 + alpha
        if mode == "lp":
            b = np.array([(1 - cos_w0) * 0.5, 1 - cos_w0, (1 - cos_w0) * 0.5]) / a0
        elif mode == "hp":
            b = np.array([(1 + cos_w0) * 0.5, -(1 + cos_w0), (1 + cos_w0) * 0.5]) / a0
        elif mode == "bp":
            b = np.array([alpha, 0.0, -alpha]) / a0
        else:
            raise ValueError(mode)
        a = np.array([1.0, -2.0 * cos_w0 / a0, (1.0 - alpha) / a0])
        return sp_signal.lfilter(b, a, np.asarray(buf, dtype=np.float64)).tolist()
    flt = Biquad()
    flt.set_coeffs(mode, freq, q)
    return [flt.process_sample(x) for x in buf]


def apply_swept_filter(buf, mode, freq_fn, q_fn=None, update_every=16):
    flt = Biquad()
    out = [0.0] * len(buf)
    n = max(1, len(buf) - 1)
    for i, x in enumerate(buf):
        if i % update_every == 0:
            t_norm = i / n
            q = q_fn(t_norm) if q_fn else 0.9
            flt.set_coeffs(mode, freq_fn(t_norm), q)
        out[i] = flt.process_sample(x)
    return out


def make_hall_reverb(buf, wet=0.22, predelay_ms=12.0, decay=0.45, brightness=4800.0):
    """Lightweight temple-hall multi-tap + comb + damped lowpass reverb tail."""
    n = len(buf)
    predelay = int(SAMPLE_RATE * predelay_ms / 1000.0)

    # Early reflections (stone chamber)
    taps = [
        (0.011, 0.34), (0.017, -0.28), (0.023, 0.25), (0.031, -0.21),
        (0.043, 0.19), (0.059, -0.15), (0.079, 0.12), (0.107, -0.09),
    ]
    early = [0.0] * n
    for delay_s, gain in taps:
        d = int(delay_s * SAMPLE_RATE) + predelay
        if d < n:
            for i in range(d, n):
                early[i] += buf[i - d] * gain

    # 4 parallel damped feedback comb filters (Schroeder-Moorer style)
    comb_delays_ms = [29.7, 37.1, 41.3, 47.9]
    comb_sum = [0.0] * n
    for idx, d_ms in enumerate(comb_delays_ms):
        d = max(1, int(SAMPLE_RATE * d_ms / 1000.0))
        fb = min(0.84, decay * (1.0 - idx * 0.045))
        damp = 0.32
        state = 0.0
        dl = [0.0] * d
        p = 0
        for i in range(n):
            src = buf[i - predelay] if i >= predelay else 0.0
            delayed = dl[p]
            state = delayed * (1.0 - damp) + state * damp
            dl[p] = src + state * fb
            comb_sum[i] += delayed * 0.25
            p += 1
            if p >= d:
                p = 0

    reverb_sig = [early[i] * 0.45 + comb_sum[i] * 0.78 for i in range(n)]
    reverb_sig = apply_static_filter(reverb_sig, "lp", brightness, 0.707)
    reverb_sig = apply_static_filter(reverb_sig, "hp", 110.0, 0.707)

    dry_gain = 1.0 - wet * 0.35
    return [buf[i] * dry_gain + reverb_sig[i] * wet for i in range(n)]


def soft_saturate(buf, drive=1.35):
    norm = math.tanh(drive)
    return [math.tanh(x * drive) / norm for x in buf]


def remove_dc(buf):
    if not buf:
        return buf
    mean = sum(buf) / len(buf)
    return [x - mean for x in buf]


def finalize_and_save(filepath, buf, fade_in_ms=2.5, fade_out_ms=28.0):
    buf = remove_dc(buf)
    buf = apply_static_filter(buf, "hp", 26.0, 0.707)

    n = len(buf)
    fi = min(n // 2, int(SAMPLE_RATE * fade_in_ms / 1000.0))
    fo = min(n // 2, int(SAMPLE_RATE * fade_out_ms / 1000.0))
    for i in range(fi):
        buf[i] *= smooth_step(i / max(1, fi))
    for i in range(fo):
        buf[n - 1 - i] *= smooth_step(i / max(1, fo))

    peak = max((abs(x) for x in buf), default=1e-9)
    if peak > 1e-9:
        scale = TARGET_PEAK / peak
        buf = [clamp(x * scale, -0.9999, 0.9999) for x in buf]

    os.makedirs(os.path.dirname(filepath), exist_ok=True)
    with wave.open(filepath, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        ints = [int(round(x * 32767.0)) for x in buf]
        wf.writeframes(struct.pack("<" + "h" * len(ints), *ints))

    rms = math.sqrt(sum(x * x for x in buf) / max(1, n))
    peak_after = max((abs(x) for x in buf), default=0.0)
    peak_db = 20.0 * math.log10(max(1e-9, peak_after))
    rms_db = 20.0 * math.log10(max(1e-9, rms))
    return n / SAMPLE_RATE, peak_db, rms_db


def brown_noise(n, rng):
    out = [0.0] * n
    acc = 0.0
    for i in range(n):
        acc = (acc + rng.uniform(-1.0, 1.0) * 0.08) * 0.985
        out[i] = acc
    peak = max((abs(x) for x in out), default=1.0)
    if peak > 1e-9:
        s = 1.0 / peak
        out = [x * s for x in out]
    return out


# ---------------------------------------------------------------------------
# 1. sfx_boss_step.wav (0.35s)
#    Heavy stone colossus footstep sub-thud + brief metallic armor plate clink
# ---------------------------------------------------------------------------
def gen_boss_step():
    rng = random.Random(101)
    dur = 0.35
    n = int(SAMPLE_RATE * dur)
    buf = [0.0] * n

    # Layer A: Massive stone colossus sub-thud (pitch drop 128Hz -> 36Hz)
    phase = 0.0
    phase2 = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        f = 36.0 + 92.0 * math.exp(-t * 28.0)
        phase += 2.0 * math.pi * f / SAMPLE_RATE
        phase2 += 2.0 * math.pi * (f * 2.03) / SAMPLE_RATE
        attack = smooth_step(t / 0.004)
        env = math.exp(-t * 14.5) * attack
        env_harm = math.exp(-t * 24.0) * attack
        buf[i] += (math.sin(phase) * 0.92 * env + math.sin(phase2) * 0.30 * env_harm)

    # Layer B: Heavy stone impact crunch (band-passed noise transient + body)
    raw_n = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    stone_low = apply_static_filter(raw_n, "bp", 260.0, 1.0)
    stone_mid = apply_static_filter(raw_n, "bp", 980.0, 1.4)
    grit = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    grit_hi = apply_static_filter(grit, "bp", 2850.0, 1.2)
    for i in range(n):
        t = i / SAMPLE_RATE
        e_low = smooth_step(t / 0.003) * math.exp(-t * 26.0)
        e_mid = smooth_step(t / 0.002) * math.exp(-t * 48.0)
        e_grit = smooth_step(t / 0.003) * math.exp(-t * 62.0)
        # tiny secondary pebble settle at 0.055s
        t2 = t - 0.055
        e_settle = math.exp(-t2 * 38.0) * smooth_step(t2 / 0.004) if t2 > 0 else 0.0
        buf[i] += (stone_low[i] * 1.15 * e_low
                   + stone_mid[i] * 0.55 * e_mid
                   + grit_hi[i] * 0.25 * (e_grit + 0.35 * e_settle))

    # Layer C: Brief metallic greave/plate clink slightly offset (+0.012s and +0.048s)
    metal_modes = [(1420.0, 0.20, 34.0), (2185.0, 0.16, 40.0), (3310.0, 0.10, 52.0), (4490.0, 0.06, 65.0)]
    for hit_t, amp_scale in [(0.012, 0.42), (0.048, 0.22)]:
        for i in range(n):
            t = i / SAMPLE_RATE - hit_t
            if t < 0:
                continue
            att = smooth_step(t / 0.0015)
            clink = 0.0
            for freq, amp, dec in metal_modes:
                clink += math.sin(2.0 * math.pi * freq * t) * amp * math.exp(-t * dec)
            buf[i] += clink * att * amp_scale

    buf = soft_saturate(buf, drive=1.45)
    buf = make_hall_reverb(buf, wet=0.16, predelay_ms=10.0, decay=0.35, brightness=3200.0)
    return buf


# ---------------------------------------------------------------------------
# 2. sfx_boss_heavy_slash.wav (0.55s)
#    Deep sweeping band-passed whoosh + metallic blade ring
# ---------------------------------------------------------------------------
def gen_boss_heavy_slash():
    rng = random.Random(202)
    dur = 0.55
    n = int(SAMPLE_RATE * dur)
    buf = [0.0] * n

    # Layer A: Dual sweeping air-whoosh (heavy polearm cleave accelerating past listener)
    n1 = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    n2 = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    whoosh_body = apply_swept_filter(
        n1, "bp",
        freq_fn=lambda u: 220.0 + 1850.0 * math.sin(math.pi * min(1.0, u * 1.65)) ** 1.4 if u < 0.6 else 180.0 + 900.0 * math.exp(-(u - 0.6) * 5.0),
        q_fn=lambda u: 1.55 - 0.35 * u
    )
    whoosh_edge = apply_swept_filter(
        n2, "bp",
        freq_fn=lambda u: 680.0 + 4200.0 * math.exp(-((u - 0.28) / 0.16) ** 2),
        q_fn=lambda u: 2.2
    )
    for i in range(n):
        t = i / SAMPLE_RATE
        # Fast build from 0 to 0.14s, forceful swoosh peak 0.14..0.24s, sharp tapered tail
        env_whoosh = smooth_step(t / 0.11) * math.exp(-max(0.0, t - 0.11) * 7.8)
        env_edge = smooth_step((t - 0.04) / 0.09) * math.exp(-max(0.0, t - 0.15) * 11.5) if t > 0.04 else 0.0
        buf[i] += whoosh_body[i] * 1.85 * env_whoosh + whoosh_edge[i] * 0.95 * env_edge

    # Layer B: Sub-weight air displacement thump at apex (t ~ 0.13s)
    phase = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE - 0.08
        if t < 0:
            continue
        f = 42.0 + 115.0 * math.exp(-t * 16.0)
        phase += 2.0 * math.pi * f / SAMPLE_RATE
        env = smooth_step(t / 0.04) * math.exp(-t * 10.5)
        buf[i] += math.sin(phase) * 0.48 * env

    # Layer C: Sharp metallic halberd/scythe blade sing (harmonic FM ring)
    blade_modes = [
        (612.0, 0.14, 7.5),
        (1198.0, 0.18, 9.0),
        (1894.0, 0.16, 11.0),
        (2742.0, 0.13, 13.5),
        (3910.0, 0.09, 17.5),
        (5420.0, 0.05, 22.0),
    ]
    for i in range(n):
        t = i / SAMPLE_RATE - 0.09
        if t < 0:
            continue
        env_m = smooth_step(t / 0.045) * math.exp(-t * 1.0)
        pitch_dip = 1.0 + 0.07 * math.exp(-t * 18.0) - 0.05 * min(1.0, t / 0.45)
        ring = 0.0
        for freq, amp, dec in blade_modes:
            mod = math.sin(2.0 * math.pi * (freq * 0.51) * t) * 0.35 * math.exp(-t * 16.0)
            ring += math.sin(2.0 * math.pi * freq * pitch_dip * t + mod) * amp * math.exp(-t * dec)
        buf[i] += ring * env_m * 0.85

    buf = soft_saturate(buf, drive=1.50)
    buf = make_hall_reverb(buf, wet=0.22, predelay_ms=11.0, decay=0.44, brightness=5800.0)
    return buf


# ---------------------------------------------------------------------------
# 3. sfx_boss_shield_block.wav (0.35s)
#    Resonant inharmonic steel tower shield clang + short icy arcane chime
# ---------------------------------------------------------------------------
def gen_boss_shield_block():
    rng = random.Random(303)
    dur = 0.35
    n = int(SAMPLE_RATE * dur)
    buf = [0.0] * n

    # Layer A: Hard melee impact transient (metal-on-metal crack + low body knock)
    raw = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    crack = apply_static_filter(raw, "hp", 1800.0, 0.8)
    knock_p = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        f_k = 72.0 + 185.0 * math.exp(-t * 44.0)
        knock_p += 2.0 * math.pi * f_k / SAMPLE_RATE
        e_knock = smooth_step(t / 0.0018) * math.exp(-t * 28.0)
        e_crack = smooth_step(t / 0.0008) * math.exp(-t * 78.0)
        buf[i] += math.sin(knock_p) * 0.62 * e_knock + crack[i] * 0.85 * e_crack

    # Layer B: Resonant inharmonic tower shield steel plate clang (FM + modal partials)
    plate_modes = [
        (388.0, 0.24, 10.5),
        (617.0, 0.28, 12.0),
        (941.0, 0.24, 13.5),
        (1462.0, 0.22, 16.0),
        (2097.0, 0.17, 19.5),
        (2815.0, 0.14, 24.0),
        (3890.0, 0.09, 31.0),
    ]
    for i in range(n):
        t = i / SAMPLE_RATE
        att = smooth_step(t / 0.0015)
        fm_env = math.exp(-t * 36.0)
        clang = 0.0
        for idx, (freq, amp, dec) in enumerate(plate_modes):
            mod = math.sin(2.0 * math.pi * (freq * 1.414) * t) * (1.15 if idx < 3 else 0.55) * fm_env
            clang += math.sin(2.0 * math.pi * freq * t + mod) * amp * math.exp(-t * dec)
        buf[i] += clang * att * 0.85

    # Layer C: Short icy-cyan arcane ward chime (sparkling consonant bell overtones)
    chime_modes = [
        (1318.5, 0.12, 11.5),  # E6
        (1975.5, 0.11, 13.0),  # B6
        (2637.0, 0.09, 15.0),  # E7
        (3951.1, 0.06, 19.0),  # B7
        (4698.6, 0.04, 23.0),  # D8-ish crystalline glint
    ]
    for i in range(n):
        t = i / SAMPLE_RATE - 0.008
        if t < 0:
            continue
        att = smooth_step(t / 0.004)
        chime = 0.0
        for freq, amp, dec in chime_modes:
            detune = math.sin(2.0 * math.pi * 6.5 * t) * 0.0015
            chime += math.sin(2.0 * math.pi * freq * (1.0 + detune) * t) * amp * math.exp(-t * dec)
        buf[i] += chime * att * 0.72

    buf = soft_saturate(buf, drive=1.45)
    buf = make_hall_reverb(buf, wet=0.22, predelay_ms=9.0, decay=0.45, brightness=7200.0)
    return buf


# ---------------------------------------------------------------------------
# 4. sfx_boss_phase_transform.wav (1.60s)
#    Crystalline shield shatter transients + rising filtered void swell + deep roar burst
# ---------------------------------------------------------------------------
def gen_boss_phase_transform():
    rng = random.Random(404)
    dur = 1.60
    n = int(SAMPLE_RATE * dur)
    buf = [0.0] * n

    # Layer A: Crystalline shield shatter (t=0.00..0.48s) — sharp glass/ice crack + cascading shards
    raw_s = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    shatter_hp = apply_static_filter(raw_s, "hp", 2600.0, 0.9)
    for i in range(n):
        t = i / SAMPLE_RATE
        e_snap = smooth_step(t / 0.0012) * math.exp(-t * 42.0)
        buf[i] += shatter_hp[i] * 0.95 * e_snap

    shard_times = [0.00, 0.025, 0.048, 0.072, 0.095, 0.125, 0.155, 0.19, 0.23, 0.28, 0.34, 0.41]
    for s_idx, st in enumerate(shard_times):
        f_base = rng.uniform(1650.0, 5200.0)
        ratios = [1.0, rng.uniform(1.42, 1.78), rng.uniform(2.1, 2.75)]
        amp_s = 0.24 * (0.90 ** (s_idx * 0.45))
        dec_s = rng.uniform(18.0, 34.0)
        start_i = int(st * SAMPLE_RATE)
        end_i = min(n, int((st + 0.30) * SAMPLE_RATE))
        for i in range(start_i, end_i):
            t = (i - start_i) / SAMPLE_RATE
            att = smooth_step(t / 0.0015)
            val = 0.0
            for r_idx, r in enumerate(ratios):
                val += math.sin(2.0 * math.pi * f_base * r * t) * (0.55 ** r_idx) * math.exp(-t * (dec_s + r_idx * 9.0))
            buf[i] += val * att * amp_s

    # Layer B: Rising dark void swell (t=0.05..1.10s) — detuned saw cluster swept through resonant LP
    swell_raw = [0.0] * n
    detunes = [55.0, 55.4, 82.4, 110.0, 110.8, 164.8]  # ominous A1/E2/A2/E3 power chord
    phases = [rng.uniform(0.0, 2.0 * math.pi) for _ in detunes]
    for i in range(n):
        t = i / SAMPLE_RATE
        rise = clamp(t / 1.02, 0.0, 1.0)
        pitch_mult = 0.65 + 0.65 * (rise ** 1.35) if t < 1.02 else 1.30 - 0.55 * min(1.0, (t - 1.02) / 0.55)
        sig = 0.0
        for d_idx, base_f in enumerate(detunes):
            phases[d_idx] += 2.0 * math.pi * base_f * pitch_mult / SAMPLE_RATE
            p = phases[d_idx] % (2.0 * math.pi)
            saw = (p / math.pi) - 1.0
            sig += saw
        env = smooth_step(t / 0.88) * (1.0 if t < 1.02 else math.exp(-(t - 1.02) * 3.8))
        swell_raw[i] = (sig / len(detunes)) * env
    swell_filt = apply_swept_filter(
        swell_raw, "lp",
        freq_fn=lambda u: 140.0 + 2600.0 * (min(1.0, u / 0.65) ** 2.2) if u < 0.65 else 2740.0 * math.exp(-(u - 0.65) * 4.5) + 120.0,
        q_fn=lambda u: 1.6 + 1.8 * min(1.0, u / 0.65)
    )
    for i in range(n):
        buf[i] += swell_filt[i] * 1.15

    # Layer C: Climax Void Roar Burst & Sub-Drop Shockwave (t=0.98..1.60s)
    roar_noise = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    roar_filt = apply_swept_filter(
        roar_noise, "bp",
        freq_fn=lambda u: 420.0 + 620.0 * math.exp(-max(0.0, u - 0.62) * 6.0) if u >= 0.60 else 280.0,
        q_fn=lambda u: 1.35
    )
    sub_p = 0.0
    growl_p = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE - 0.96
        if t < 0:
            continue
        f_sub = 30.0 + 108.0 * math.exp(-t * 9.5)
        sub_p += 2.0 * math.pi * f_sub / SAMPLE_RATE
        f_gr = 52.0 + 38.0 * math.exp(-t * 6.0) + 7.5 * math.sin(2.0 * math.pi * 29.0 * t)
        growl_p += 2.0 * math.pi * f_gr / SAMPLE_RATE
        e_hit = smooth_step(t / 0.014) * math.exp(-t * 3.1)
        e_roar = smooth_step(t / 0.035) * math.exp(-t * 3.6)
        growl = math.tanh(math.sin(growl_p) * 2.8) * 0.50
        roar_mod = 0.65 + 0.35 * math.sin(2.0 * math.pi * 23.0 * t)
        buf[i] += (math.sin(sub_p) * 0.92 * e_hit
                   + growl * 0.65 * e_roar
                   + roar_filt[i] * 1.45 * roar_mod * e_roar)

    buf = soft_saturate(buf, drive=1.65)
    buf = make_hall_reverb(buf, wet=0.28, predelay_ms=16.0, decay=0.56, brightness=5200.0)
    return buf


# ---------------------------------------------------------------------------
# 5. sfx_boss_rune_slam.wav (0.85s)
#    Booming sub-bass pitch-drop shockwave + crackle noise burst + low rumble
# ---------------------------------------------------------------------------
def gen_boss_rune_slam():
    rng = random.Random(505)
    dur = 0.85
    n = int(SAMPLE_RATE * dur)
    buf = [0.0] * n

    # Layer A: Booming arcane sub-bass pitch-drop shockwave (165Hz -> 29Hz)
    phase = 0.0
    phase_harm = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        f = 29.0 + 136.0 * math.exp(-t * 14.5)
        phase += 2.0 * math.pi * f / SAMPLE_RATE
        phase_harm += 2.0 * math.pi * (f * 2.5) / SAMPLE_RATE
        att = smooth_step(t / 0.0035)
        e_sub = att * math.exp(-t * 3.9)
        e_punch = att * math.exp(-t * 15.0)
        buf[i] += math.sin(phase) * 1.05 * e_sub + math.sin(phase_harm) * 0.32 * e_punch

    # Layer B: Sharp electric/arcane glyph detonation crackle burst
    raw_c = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    crackle_mid = apply_static_filter(raw_c, "bp", 1250.0, 1.1)
    crackle_hi = apply_static_filter(raw_c, "hp", 3400.0, 0.9)
    for i in range(n):
        t = i / SAMPLE_RATE
        e_burst = smooth_step(t / 0.002) * math.exp(-t * 14.0)
        # Random spark crackle impulses decaying over first 0.55s
        spark = 0.0
        if t < 0.62 and rng.random() < (0.018 * math.exp(-t * 3.0)):
            spark = rng.uniform(-1.0, 1.0) * 1.65 * math.exp(-t * 2.6)
        buf[i] += crackle_mid[i] * 0.85 * e_burst + crackle_hi[i] * 0.65 * e_burst + spark

    # Layer C: Heavy stone floor tremor & deep rumble tail
    bn = brown_noise(n, rng)
    rumble = apply_static_filter(bn, "lp", 175.0, 0.85)
    stone = apply_static_filter([rng.uniform(-1.0, 1.0) for _ in range(n)], "bp", 310.0, 0.9)
    for i in range(n):
        t = i / SAMPLE_RATE
        e_rumble = smooth_step(t / 0.012) * math.exp(-t * 2.8)
        e_stone = smooth_step(t / 0.004) * math.exp(-t * 7.2)
        buf[i] += rumble[i] * 1.15 * e_rumble + stone[i] * 0.52 * e_stone

    # Subtle dark rune chime ring
    rune_modes = [(293.66, 0.14, 4.8), (440.0, 0.11, 5.8), (622.25, 0.08, 7.5), (880.0, 0.05, 10.0)]  # D minor/tritone flavor
    for i in range(n):
        t = i / SAMPLE_RATE
        att = smooth_step(t / 0.006)
        ch = 0.0
        for freq, amp, dec in rune_modes:
            ch += math.sin(2.0 * math.pi * freq * t) * amp * math.exp(-t * dec)
        buf[i] += ch * att * 0.65

    buf = soft_saturate(buf, drive=1.55)
    buf = make_hall_reverb(buf, wet=0.25, predelay_ms=14.0, decay=0.52, brightness=4600.0)
    return buf


# ---------------------------------------------------------------------------
# 6. sfx_boss_death.wav (2.00s)
#    Solemn low bell/pillar chord rising shimmer + descending armor crumble noise -> 0
# ---------------------------------------------------------------------------
def gen_boss_death():
    rng = random.Random(606)
    dur = 2.00
    n = int(SAMPLE_RATE * dur)
    buf = [0.0] * n

    # Layer A: Initial soul-rupture impact boom (120Hz -> 32Hz)
    sub_p = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        f = 32.0 + 88.0 * math.exp(-t * 11.0)
        sub_p += 2.0 * math.pi * f / SAMPLE_RATE
        e = smooth_step(t / 0.008) * math.exp(-t * 2.1)
        buf[i] += math.sin(sub_p) * 0.85 * e

    # Layer B: Solemn temple bronze bell / pillar chord (D2, A2, F3, D4 + bell inharmonic partials)
    bell_freqs = [
        (73.42, 0.28, 1.35),   # D2
        (110.00, 0.24, 1.50),  # A2
        (146.83, 0.22, 1.65),  # D3
        (174.61, 0.16, 1.95),  # F3 (solemn minor)
        (220.00, 0.15, 2.10),  # A3
        (293.66, 0.11, 2.40),  # D4
        (349.23, 0.08, 2.85),  # F4
        (440.00, 0.07, 3.20),  # A4
        (523.25, 0.05, 3.60),  # slight distant bell partial
    ]
    for i in range(n):
        t = i / SAMPLE_RATE
        att = smooth_step(t / 0.015)
        chord = 0.0
        for idx, (freq, amp, dec) in enumerate(bell_freqs):
            det = 1.0 + 0.002 * math.sin(2.0 * math.pi * (0.7 + idx * 0.23) * t)
            mod = math.sin(2.0 * math.pi * (freq * 2.01) * t) * 0.28 * math.exp(-t * 3.5)
            chord += math.sin(2.0 * math.pi * freq * det * t + mod) * amp * math.exp(-t * dec)
        buf[i] += chord * att * 0.82

    # Layer C: Rising ethereal light-pillar shimmer (fades in smoothly over 0.15..0.95s, then fades clean)
    shimmer_freqs = [587.33, 880.0, 1174.66, 1396.91, 1760.0, 2349.32]
    sh_phases = [rng.uniform(0.0, 2.0 * math.pi) for _ in shimmer_freqs]
    for i in range(n):
        t = i / SAMPLE_RATE
        u = t / dur
        rise_env = smooth_step(t / 0.55) * math.exp(-max(0.0, t - 0.55) * 1.95)
        sh = 0.0
        for s_idx, f0 in enumerate(shimmer_freqs):
            f_now = f0 * (1.0 + 0.06 * u)
            sh_phases[s_idx] += 2.0 * math.pi * f_now / SAMPLE_RATE
            trem = 0.72 + 0.28 * math.sin(2.0 * math.pi * (3.2 + s_idx * 1.1) * t)
            sh += math.sin(sh_phases[s_idx]) * (0.09 / (1.0 + s_idx * 0.22)) * trem
        buf[i] += sh * rise_env * 0.90

    # Layer D: Descending heavy armor/stone crumble debris (cascading clatters + fading dust sweep)
    crumble_raw = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    crumble_filt = apply_swept_filter(
        crumble_raw, "bp",
        freq_fn=lambda u: 2400.0 * math.exp(-u * 2.2) + 220.0,
        q_fn=lambda u: 1.1
    )
    for i in range(n):
        t = i / SAMPLE_RATE
        e_cr = smooth_step((t - 0.08) / 0.14) * math.exp(-max(0.0, t - 0.22) * 1.95) if t > 0.08 else 0.0
        buf[i] += crumble_filt[i] * 0.58 * e_cr

    # Distinct armor plate drops/clatters along 0.20..1.25s
    clatter_hits = [0.22, 0.36, 0.49, 0.64, 0.78, 0.95, 1.14]
    for h_idx, ht in enumerate(clatter_hits):
        f_plate = rng.uniform(520.0, 1380.0) * (0.94 ** h_idx)
        amp_h = 0.16 * (0.82 ** h_idx)
        start_i = int(ht * SAMPLE_RATE)
        end_i = min(n, int((ht + 0.22) * SAMPLE_RATE))
        for i in range(start_i, end_i):
            t = (i - start_i) / SAMPLE_RATE
            att = smooth_step(t / 0.002)
            v = (math.sin(2.0 * math.pi * f_plate * t) * 0.6
                 + math.sin(2.0 * math.pi * (f_plate * 1.53) * t) * 0.4)
            buf[i] += v * att * amp_h * math.exp(-t * 24.0)

    # Extra smooth long tail fade to exact zero
    buf = soft_saturate(buf, drive=1.35)
    buf = make_hall_reverb(buf, wet=0.34, predelay_ms=18.0, decay=0.62, brightness=4800.0)
    return buf


def main():
    mode = "numpy+scipy" if (HAS_NUMPY and HAS_SCIPY) else ("numpy" if HAS_NUMPY else "pure-stdlib")
    print(f"Synthesizing 6 Boss SFX WAVs into ./{OUTPUT_DIR}/ ({mode}, 44100 Hz, mono, 16-bit PCM, -1.0 dBFS peak)...")
    jobs = [
        ("sfx_boss_step.wav", gen_boss_step, 2.0, 22.0),
        ("sfx_boss_heavy_slash.wav", gen_boss_heavy_slash, 4.0, 35.0),
        ("sfx_boss_shield_block.wav", gen_boss_shield_block, 1.5, 25.0),
        ("sfx_boss_phase_transform.wav", gen_boss_phase_transform, 2.0, 80.0),
        ("sfx_boss_rune_slam.wav", gen_boss_rune_slam, 2.0, 60.0),
        ("sfx_boss_death.wav", gen_boss_death, 5.0, 220.0),
    ]
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    for filename, fn, fi_ms, fo_ms in jobs:
        samples = fn()
        path = os.path.join(OUTPUT_DIR, filename)
        dur_s, peak_db, rms_db = finalize_and_save(path, samples, fi_ms, fo_ms)
        size_kb = os.path.getsize(path) / 1024.0
        print(f"  [OK] {filename:<30s} {dur_s:4.2f}s | {size_kb:6.1f} KB | peak {peak_db:+5.2f} dBFS | rms {rms_db:+6.2f} dBFS")
    print("Done! Copy the .wav files into Docs/boss/ (outside Assets/).")


if __name__ == "__main__":
    main()
