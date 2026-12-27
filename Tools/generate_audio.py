"""
Studio-grade Audio, BGM, Foley SFX & 20-General Chinese Neural Voice Generator
for Jiange Three Kingdoms Tower Defense.

Generates:
  - 2 full-arrangement stereo Three Kingdoms BGM tracks (32s seamless war loop + 32s gate-breach climax loop)
  - Multi-variant realistic stereo combat SFX (bow & arrow shot/hit, heavy sword, melee clash, ram hit)
  - Dramatic gate shatter, multi-voice Wei "冲啊！杀啊！" crowd charge + bronze war horn
  - Signature general skill SFX & victory/defeat fanfares
  - All 20 Three Kingdoms Generals' spoken Chinese skill voice lines (via Microsoft Neural TTS + canyon reverb)
"""
import asyncio
import math
import os
import subprocess
import tempfile
import wave
import numpy as np

SAMPLE_RATE = 44100


# ==============================================================================
# CORE STEREO DSP UTILITIES (VECTORIZED NUMPY)
# ==============================================================================
def save_stereo_wav(filepath, stereo_lr, target_peak=0.90):
    """Save a (N, 2) float32/float64 stereo array to 16-bit 44.1kHz WAV."""
    os.makedirs(os.path.dirname(filepath), exist_ok=True)
    arr = np.asarray(stereo_lr, dtype=np.float64)
    if arr.ndim == 1:
        arr = np.stack([arr, arr], axis=-1)
    # Soft-clip limiter for punchy loudness without harsh digital distortion
    peak = float(np.max(np.abs(arr))) if arr.size else 1.0
    if peak > 1e-6:
        arr = arr * (target_peak / max(peak, target_peak))
    arr = np.tanh(arr * 1.15) / math.tanh(1.15) * target_peak
    pcm = np.clip(arr * 32767.0, -32767.0, 32767.0).astype(np.int16)
    with wave.open(filepath, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(pcm.tobytes())
    dur = len(arr) / SAMPLE_RATE
    print(f"Generated stereo WAV: {os.path.relpath(filepath)} ({dur:.2f}s)")


def one_pole_lowpass(x, cutoff_hz):
    """Fast vectorized IIR approximation via FFT lowpass filter."""
    n = len(x)
    if n == 0:
        return x
    freqs = np.fft.rfftfreq(n, 1.0 / SAMPLE_RATE)
    spec = np.fft.rfft(x)
    # Smooth 2nd-order Butterworth-like rolloff
    h = 1.0 / (1.0 + (freqs / max(cutoff_hz, 20.0)) ** 3)
    return np.fft.irfft(spec * h, n=n)


def bandpass_fft(x, low_hz, high_hz):
    n = len(x)
    if n == 0:
        return x
    freqs = np.fft.rfftfreq(n, 1.0 / SAMPLE_RATE)
    spec = np.fft.rfft(x)
    hp = (freqs / max(low_hz, 10.0)) ** 2 / (1.0 + (freqs / max(low_hz, 10.0)) ** 2)
    lp = 1.0 / (1.0 + (freqs / max(high_hz, low_hz + 50.0)) ** 3)
    return np.fft.irfft(spec * hp * lp, n=n)


def add_canyon_reverb(stereo_lr, wet=0.26, decay=0.48, extra_tail_sec=0.0):
    """Realistic stereo canyon/hall multi-tap early reflections + Schroeder feedback reverb."""
    arr = np.asarray(stereo_lr, dtype=np.float64)
    if arr.ndim == 1:
        arr = np.stack([arr, arr], axis=-1)
    if extra_tail_sec > 0:
        pad = np.zeros((int(extra_tail_sec * SAMPLE_RATE), 2), dtype=np.float64)
        arr = np.vstack([arr, pad])
    n = len(arr)
    out_l = arr[:, 0].copy()
    out_r = arr[:, 1].copy()
    mono = 0.5 * (arr[:, 0] + arr[:, 1])

    # Stereo multi-tap canyon reflections (prime-ish delays for lush non-metallic tail)
    taps_l = [(0.029, 0.36), (0.067, 0.28), (0.113, 0.22), (0.179, 0.17), (0.257, 0.12), (0.353, 0.08)]
    taps_r = [(0.037, 0.35), (0.079, 0.27), (0.127, 0.21), (0.193, 0.16), (0.277, 0.11), (0.379, 0.08)]

    wet_l = np.zeros(n, dtype=np.float64)
    wet_r = np.zeros(n, dtype=np.float64)
    for delay_s, gain in taps_l:
        d = int(delay_s * SAMPLE_RATE)
        if d < n:
            wet_l[d:] += mono[:n - d] * (gain * decay * 1.45)
    for delay_s, gain in taps_r:
        d = int(delay_s * SAMPLE_RATE)
        if d < n:
            wet_r[d:] += mono[:n - d] * (gain * decay * 1.45)

    # Darken reverb tail naturally like mountain stone walls
    wet_l = bandpass_fft(wet_l, 160.0, 3600.0)
    wet_r = bandpass_fft(wet_r, 160.0, 3600.0)

    out_l = out_l * (1.0 - wet * 0.25) + wet_l * wet
    out_r = out_r * (1.0 - wet * 0.25) + wet_r * wet
    return np.stack([out_l, out_r], axis=-1)


def karplus_strong_pluck(freq, dur_sec, decay=0.9965, brightness=0.55, seed=0):
    """Physical modeling Karplus-Strong plucked string (Guzheng / Pipa / Bowstring)."""
    n = int(dur_sec * SAMPLE_RATE)
    period = max(2, int(round(SAMPLE_RATE / max(freq, 30.0))))
    rng = np.random.default_rng(seed)
    # Warm filtered pluck excitation burst
    exc = rng.uniform(-1.0, 1.0, period)
    if brightness < 0.99:
        for _ in range(2):
            exc = 0.5 * exc + 0.5 * np.roll(exc, 1)
    buf = np.zeros(n + period, dtype=np.float64)
    buf[:period] = exc
    # Vectorized block-delay Karplus-Strong loop (super fast!)
    idx = period
    a = brightness
    b = 1.0 - brightness
    while idx < n:
        end = min(idx + period, n)
        chunk_len = end - idx
        prev = buf[idx - period:idx - period + chunk_len]
        lead = buf[idx - period - 1] if (idx - period - 1) >= 0 else buf[idx - period]
        prev_shift = np.empty_like(prev)
        prev_shift[0] = lead
        if chunk_len > 1:
            prev_shift[1:] = prev[:-1]
        buf[idx:end] = decay * (a * prev + b * prev_shift)
        idx = end
    out = buf[:n]
    # Crisp natural pick transient & smooth fadeout
    t = np.linspace(0, dur_sec, n, endpoint=False)
    fade_in = np.minimum(1.0, t / 0.003)
    fade_out = np.minimum(1.0, (dur_sec - t) / 0.04)
    return out * fade_in * fade_out


def synth_erhu_note(freq, dur_sec, amp=0.35, slide_from_freq=None, vib_hz=5.8, vib_depth=0.011):
    """Expressive bowed Chinese Erhu (二胡) with resonant wood-body formant filtering & glissando."""
    n = int(dur_sec * SAMPLE_RATE)
    t = np.linspace(0, dur_sec, n, endpoint=False)
    # Optional expressive Chinese pentatonic glissando into note
    if slide_from_freq is not None:
        slide_t = np.minimum(1.0, t / min(0.11, dur_sec * 0.35))
        ease = slide_t * slide_t * (3.0 - 2.0 * slide_t)
        f_inst = slide_from_freq + (freq - slide_from_freq) * ease
    else:
        f_inst = np.full(n, freq, dtype=np.float64)

    # Vibrato blooms gently after attack
    vib_env = np.clip((t - 0.09) / 0.18, 0.0, 1.0)
    f_inst = f_inst * (1.0 + vib_depth * vib_env * np.sin(2.0 * np.pi * vib_hz * t))
    phase = 2.0 * np.pi * np.cumsum(f_inst) / SAMPLE_RATE

    # Bowed string rich harmonics (strong 1st, 2nd, 3rd, nasal 4th & 5th)
    sig = (
        0.55 * np.sin(phase)
        + 0.32 * np.sin(2.0 * phase + 0.2)
        + 0.22 * np.sin(3.0 * phase)
        + 0.13 * np.sin(4.0 * phase)
        + 0.07 * np.sin(5.0 * phase)
    )
    # Subtle horsehair bow rosin breath
    rng = np.random.default_rng(int(freq * 100))
    rosin = bandpass_fft(rng.standard_normal(n), freq * 1.5, min(6500.0, freq * 7.0)) * 0.035
    sig = bandpass_fft(sig + rosin, 180.0, 3800.0)

    # Expressive bow swell ADSR
    att = np.minimum(1.0, t / 0.075)
    rel = np.minimum(1.0, np.maximum(0.0, (dur_sec - t) / 0.11))
    swell = 0.85 + 0.15 * np.sin(np.pi * t / max(dur_sec, 0.05))
    return sig * att * rel * swell * amp


def synth_war_drum(dur_sec=0.55, base_hz=56.0, punch_hz=125.0, amp=0.75, is_rim=False, seed=42):
    """Deep ancient Chinese Zhangu / Taiko war drum with sub-body + filtered leather slap."""
    n = int(dur_sec * SAMPLE_RATE)
    t = np.linspace(0, dur_sec, n, endpoint=False)
    rng = np.random.default_rng(seed)

    if is_rim:
        # Crisp wooden drumstick rim click (鼓边敲击)
        wood = (
            0.55 * np.sin(2 * np.pi * 640 * t)
            + 0.45 * np.sin(2 * np.pi * 1180 * t)
            + 0.30 * np.sin(2 * np.pi * 1920 * t)
        ) * np.exp(-42.0 * t)
        click = bandpass_fft(rng.standard_normal(n), 800.0, 4200.0) * np.exp(-65.0 * t) * 0.55
        return (wood + click) * amp * 0.65

    f_inst = base_hz + (punch_hz - base_hz) * np.exp(-28.0 * t)
    phase = 2.0 * np.pi * np.cumsum(f_inst) / SAMPLE_RATE
    body = np.sin(phase) * np.exp(-5.8 * t) + 0.32 * np.sin(2.0 * phase) * np.exp(-11.0 * t)
    slap = bandpass_fft(rng.standard_normal(n), 140.0, 1800.0) * np.exp(-34.0 * t) * 0.55
    sub = np.sin(2.0 * np.pi * (base_hz * 0.72) * t) * np.exp(-4.2 * t) * 0.38
    return (body + slap + sub) * amp


def synth_brass_horn(freq, dur_sec, amp=0.35):
    """Majestic ancient bronze war horn (青铜号角) with rich brass harmonics & swell."""
    n = int(dur_sec * SAMPLE_RATE)
    t = np.linspace(0, dur_sec, n, endpoint=False)
    vib = 1.0 + 0.006 * np.sin(2 * np.pi * 4.2 * t)
    phase = 2.0 * np.pi * np.cumsum(np.full(n, freq) * vib) / SAMPLE_RATE
    sig = (
        0.52 * np.sin(phase)
        + 0.36 * np.sin(2 * phase)
        + 0.24 * np.sin(3 * phase)
        + 0.16 * np.sin(4 * phase)
        + 0.09 * np.sin(5 * phase)
    )
    sig = one_pole_lowpass(sig, 1800.0)
    att = np.minimum(1.0, t / min(0.32, dur_sec * 0.25))
    rel = np.minimum(1.0, np.maximum(0.0, (dur_sec - t) / min(0.45, dur_sec * 0.30)))
    return sig * att * rel * amp


def mix_into_loop(buf_lr, mono_sig, start_sample, pan=0.0):
    """Mix a mono sound into a stereo loop buffer with wrap-around for seamless loops!"""
    n_total = len(buf_lr)
    n_sig = len(mono_sig)
    gain_l = math.cos((pan + 1.0) * math.pi * 0.25)
    gain_r = math.sin((pan + 1.0) * math.pi * 0.25)
    idx = (np.arange(n_sig) + int(start_sample)) % n_total
    buf_lr[idx, 0] += mono_sig * gain_l
    buf_lr[idx, 1] += mono_sig * gain_r


# ==============================================================================
# 1. FULL STEREO THREE KINGDOMS BGM (NORMAL WAR + GATE-BREACH CLIMAX)
# ==============================================================================
def generate_bgm_track(filepath, bpm, is_climax=False):
    beat_dur = 60.0 / bpm
    total_beats = 64  # 16 bars of 4/4 -> ~31s (normal) or ~27s (climax) rich seamless loop!
    dur = total_beats * beat_dur
    n = int(round(dur * SAMPLE_RATE))
    buf = np.zeros((n, 2), dtype=np.float64)

    # D minor pentatonic scale (古风五声商/羽调式: D, F, G, A, C)
    D2, A2 = 73.42, 110.00
    D3, F3, G3, A3, C4 = 146.83, 174.61, 196.00, 220.00, 261.63
    D4, F4, G4, A4, C5, D5, F5 = 293.66, 349.23, 392.00, 440.00, 523.25, 587.33, 698.46

    # 1) Deep String/Brass Orchestral Drone + Chord Progression (Dm -> Bb/F -> C -> Am -> Dm)
    t_all = np.linspace(0, dur, n, endpoint=False)
    bar_len = 4.0 * beat_dur
    roots = [D2, D2, 116.54, 130.81, D2, 116.54, 98.00, A2,
             D2, 116.54, 130.81, D2, 98.00, A2, 116.54, A2]
    for bar_i, root_f in enumerate(roots):
        st = int(bar_i * bar_len * SAMPLE_RATE)
        horn_pad = synth_brass_horn(root_f * 2.0, bar_len * 1.05, amp=0.22 if is_climax else 0.16)
        fifth_pad = synth_brass_horn(root_f * 3.0, bar_len * 1.05, amp=0.14 if is_climax else 0.10)
        mix_into_loop(buf, horn_pad, st, pan=-0.22)
        mix_into_loop(buf, fifth_pad, st, pan=0.22)

    # 2) Driving Physical Karplus-Strong Pipa & Guzheng Ostinato (Stereo Left & Right!)
    ostinato_pattern = [D3, A3, D4, A3, F3, C4, A3, G3] if not is_climax else [D3, D4, A3, D4, F3, C4, A3, C4]
    sub_step = 0.5 if not is_climax else 0.25  # 8th notes normal, fierce 16th-note tremolo in climax!
    step_count = int(total_beats / sub_step)
    for si in range(step_count):
        beat_pos = si * sub_step
        bar_idx = int(beat_pos // 4)
        base_note = ostinato_pattern[si % len(ostinato_pattern)]
        # Shift ostinato subtly in second half (bars 8..15)
        if bar_idx in (2, 5, 9, 14):
            base_note *= 1.189  # F / Bb color lift
        elif bar_idx in (3, 10):
            base_note *= 1.122  # C tension
        amp = (0.20 if (si % 4 == 0) else 0.12) * (1.15 if is_climax else 1.0)
        pluck = karplus_strong_pluck(base_note, sub_step * beat_dur * 2.2, decay=0.994, brightness=0.62, seed=si + 7)
        pan = -0.45 if (si % 2 == 0) else 0.45
        mix_into_loop(buf, pluck * amp, int(beat_pos * beat_dur * SAMPLE_RATE), pan=pan)

    # 3) Sweeping Guzheng Pentatonic Glissando Accents at phrase boundaries (bars 0, 4, 8, 12)
    gliss_notes = [D3, F3, G3, A3, C4, D4, F4, G4, A4, C5, D5]
    for bar_mark in (0, 8, 12):
        for gi, gf in enumerate(gliss_notes):
            g_st = int((bar_mark * 4.0 * beat_dur + gi * 0.045) * SAMPLE_RATE)
            g_sig = karplus_strong_pluck(gf, 1.35, decay=0.997, brightness=0.70, seed=500 + gi)
            mix_into_loop(buf, g_sig * 0.14, g_st, pan=-0.5 + gi * 0.1)

    # 4) Expressive Heroic Bowed Erhu Lead Melody (Section A: noble war theme; Section B: soaring climax!)
    if not is_climax:
        erhu_phrase = [
            # Bars 0-3 (Theme A)
            (D4, 0.0, 2.0, C4), (F4, 2.0, 1.0, None), (G4, 3.0, 1.0, None),
            (A4, 4.0, 2.5, G4), (G4, 6.5, 0.5, None), (F4, 7.0, 1.0, None),
            (D4, 8.0, 1.5, C4), (C4, 9.5, 0.5, None), (D4, 10.0, 1.0, None), (F4, 11.0, 1.0, None),
            (G4, 12.0, 1.5, F4), (A4, 13.5, 0.5, None), (G4, 14.0, 2.0, None),
            # Bars 4-7 (Theme A2 rising)
            (A4, 16.0, 1.5, G4), (C5, 17.5, 0.5, None), (D5, 18.0, 2.0, C5),
            (C5, 20.0, 1.0, None), (A4, 21.0, 1.0, None), (G4, 22.0, 2.0, F4),
            (F4, 24.0, 1.5, None), (G4, 25.5, 0.5, None), (A4, 26.0, 1.0, None), (F4, 27.0, 1.0, None),
            (D4, 28.0, 4.0, C4),
            # Bars 8-11 (Theme B heroic high register)
            (D5, 32.0, 2.0, C5), (C5, 34.0, 1.0, None), (A4, 35.0, 1.0, None),
            (C5, 36.0, 1.5, A4), (D5, 37.5, 0.5, None), (F5, 38.0, 2.0, D5),
            (D5, 40.0, 1.5, None), (C5, 41.5, 0.5, None), (A4, 42.0, 1.0, None), (G4, 43.0, 1.0, None),
            (A4, 44.0, 3.5, G4),
            # Bars 12-15 (Cadence back to Jiange D)
            (F4, 48.0, 1.5, None), (G4, 49.5, 0.5, None), (A4, 50.0, 1.0, None), (C5, 51.0, 1.0, None),
            (D5, 52.0, 1.5, C5), (A4, 53.5, 0.5, None), (G4, 54.0, 2.0, None),
            (F4, 56.0, 1.0, None), (D4, 57.0, 1.0, None), (C4, 58.0, 1.0, None), (A3, 59.0, 1.0, None),
            (D4, 60.0, 4.0, C4),
        ]
    else:
        erhu_phrase = [
            # Fierce Gate-Breach Last Stand soaring theme!
            (D5, 0.0, 1.5, A4), (D5, 1.5, 0.5, None), (F5, 2.0, 1.0, D5), (D5, 3.0, 1.0, None),
            (C5, 4.0, 1.5, None), (A4, 5.5, 0.5, None), (C5, 6.0, 2.0, A4),
            (D5, 8.0, 1.0, None), (C5, 9.0, 1.0, None), (A4, 10.0, 1.0, None), (G4, 11.0, 1.0, None),
            (A4, 12.0, 3.5, G4),
            (F5, 16.0, 2.0, D5), (D5, 18.0, 1.0, None), (C5, 19.0, 1.0, None),
            (D5, 20.0, 1.5, C5), (A4, 21.5, 0.5, None), (G4, 22.0, 2.0, None),
            (A4, 24.0, 1.0, None), (C5, 25.0, 1.0, None), (D5, 26.0, 1.0, None), (F5, 27.0, 1.0, None),
            (D5, 28.0, 3.5, C5),
            (A4, 32.0, 1.5, G4), (C5, 33.5, 0.5, None), (D5, 34.0, 1.0, None), (C5, 35.0, 1.0, None),
            (A4, 36.0, 1.5, None), (G4, 37.5, 0.5, None), (F4, 38.0, 2.0, None),
            (G4, 40.0, 1.0, None), (A4, 41.0, 1.0, None), (C5, 42.0, 1.0, None), (D5, 43.0, 1.0, None),
            (F5, 44.0, 3.5, D5),
            (D5, 48.0, 1.0, None), (C5, 49.0, 1.0, None), (A4, 50.0, 1.0, None), (G4, 51.0, 1.0, None),
            (A4, 52.0, 1.5, None), (F4, 53.5, 0.5, None), (G4, 54.0, 2.0, None),
            (A4, 56.0, 1.0, None), (G4, 57.0, 1.0, None), (F4, 58.0, 1.0, None), (C4, 59.0, 1.0, None),
            (D4, 60.0, 4.0, A3),
        ]

    for freq, sb, lb, slide_f in erhu_phrase:
        e_sig = synth_erhu_note(freq, lb * beat_dur, amp=0.34 if is_climax else 0.30, slide_from_freq=slide_f)
        mix_into_loop(buf, e_sig, int(sb * beat_dur * SAMPLE_RATE), pan=0.14)

    # 5) Thunderous Layered Zhangu & Taiko War Drum Percussion
    big_drum = synth_war_drum(0.58, 52.0, 130.0, amp=0.72, seed=101)
    mid_drum = synth_war_drum(0.36, 82.0, 165.0, amp=0.48, seed=102)
    rim_click = synth_war_drum(0.14, 100.0, 180.0, amp=0.40, is_rim=True, seed=103)

    for bar in range(16):
        b0 = bar * 4.0
        # Heavy downbeats
        mix_into_loop(buf, big_drum * (1.0 if bar % 2 == 0 else 0.88), int(b0 * beat_dur * SAMPLE_RATE), pan=-0.12)
        mix_into_loop(buf, big_drum * 0.78, int((b0 + 2.0) * beat_dur * SAMPLE_RATE), pan=0.12)
        # Syncopated Chinese war drum gallop
        for off, vol, p in [(1.5, 0.65, 0.28), (2.75, 0.52, -0.25), (3.5, 0.72, 0.20)]:
            mix_into_loop(buf, mid_drum * vol, int((b0 + off) * beat_dur * SAMPLE_RATE), pan=p)
        # Wooden rim beats (战场急鼓鼓边)
        for off in (0.5, 1.0, 2.5, 3.0):
            mix_into_loop(buf, rim_click * (0.85 if is_climax else 0.55), int((b0 + off) * beat_dur * SAMPLE_RATE), pan=0.35 if off < 2 else -0.35)
        # Climax double-time drum fills every 4th bar!
        if is_climax or (bar % 4 == 3):
            for fi in range(6):
                mix_into_loop(buf, mid_drum * (0.45 + 0.09 * fi), int((b0 + 2.5 + fi * 0.25) * beat_dur * SAMPLE_RATE), pan=-0.3 + fi * 0.12)

    # Apply lush canyon concert-hall stereo reverb (preserving seamless wrap by tiling)
    buf = add_canyon_reverb(buf, wet=0.28, decay=0.52)
    save_stereo_wav(filepath, buf, target_peak=0.84)


# ==============================================================================
# 2. REALISTIC MULTI-VARIANT STEREO COMBAT & SIEGE SFX
# ==============================================================================
def generate_combat_sfx(out_dir):
    # A) Organic Bow & Arrow Release + Airy "SHOOOK / FWOOSH!" Flight (ZERO metal ring!)
    for vi in range(4):
        rng = np.random.default_rng(5100 + vi * 37)
        dur = 0.32
        n = int(dur * SAMPLE_RATE)
        t = np.linspace(0, dur, n, endpoint=False)

        # 1. Soft damped wooden bow-limb & leather thumb-guard release knock (0.0 -> 0.045s, zero metal/harp ring!)
        limb_f = (145.0 + vi * 10.0) * np.exp(-52.0 * t) + 64.0
        limb_thump = np.sin(2.0 * np.pi * np.cumsum(limb_f) / SAMPLE_RATE) * np.exp(-58.0 * t) * 0.42
        leather_snap = bandpass_fft(rng.standard_normal(n), 420.0, 1750.0) * np.exp(-75.0 * t) * 0.38

        # 2. Classic cinema/YouTube "SHOOOK!" downward-swept Doppler aerodynamic arrow whoosh!
        # Multi-band time-swept air turbulence (high-pitched air slice -> mid airy rush -> low tail)
        raw_air = rng.standard_normal(n)
        pitch_shift = 1.0 + (vi - 1.5) * 0.06
        sweep_bands = [
            (0.032, 0.022, 3400.0 * pitch_shift, 6200.0 * pitch_shift, 0.58),
            (0.068, 0.030, 2100.0 * pitch_shift, 4100.0 * pitch_shift, 0.85),
            (0.112, 0.038, 1200.0 * pitch_shift, 2500.0 * pitch_shift, 0.92),
            (0.165, 0.045,  620.0 * pitch_shift, 1450.0 * pitch_shift, 0.62),
            (0.220, 0.048,  320.0 * pitch_shift,  850.0 * pitch_shift, 0.30),
        ]
        whoosh_l = np.zeros(n, dtype=np.float64)
        whoosh_r = np.zeros(n, dtype=np.float64)
        for center_t, width_t, lo_hz, hi_hz, gain in sweep_bands:
            env = np.exp(-0.5 * ((t - center_t) / width_t) ** 2)
            # Subtle goose-feather fletching flutter on the air rush
            flutter = 1.0 + 0.12 * np.sin(2.0 * np.pi * (42.0 + vi * 5.0) * t)
            band_l = bandpass_fft(raw_air, lo_hz, hi_hz) * env * flutter * gain
            band_r = bandpass_fft(rng.standard_normal(n), lo_hz, hi_hz) * env * flutter * gain
            whoosh_l += band_l
            whoosh_r += band_r

        # Smooth fast stereo pan across slight flight direction
        sig_l = limb_thump + leather_snap + whoosh_l * 1.15
        sig_r = limb_thump * 0.94 + leather_snap * 0.92 + whoosh_r * 1.15
        # Clean natural fadeout
        fade_out = np.minimum(1.0, np.maximum(0.0, (dur - t) / 0.035))
        stereo = np.stack([sig_l * fade_out, sig_r * fade_out], axis=-1)
        fname = "sfx_arrow_shot.wav" if vi == 0 else f"sfx_arrow_shot_{vi:02d}.wav"
        save_stereo_wav(os.path.join(out_dir, fname), stereo, target_peak=0.90)

    # B) Organic Visceral Arrow Hit: "THOOK! / SHOOK-THWACK!" (ZERO metal ring!)
    for vi in range(4):
        rng = np.random.default_rng(5300 + vi * 41)
        dur = 0.21
        n = int(dur * SAMPLE_RATE)
        t = np.linspace(0, dur, n, endpoint=False)

        # 1. Micro pre-impact final air zip ("sh-" 0.00 -> 0.022s) leading right into the "THOOK!"
        pre_zip = bandpass_fft(rng.standard_normal(n), 1500.0, 4800.0) * np.exp(-0.5 * ((t - 0.012) / 0.008) ** 2) * 0.42

        # 2. Iconic punchy woody/meaty "THOOK / HOOK!" dead-stop impact starting at t = 0.018s
        t_imp = np.maximum(0.0, t - 0.018)
        mask = (t >= 0.018).astype(np.float64)
        f_start = 240.0 + vi * 18.0
        f_end = 52.0 + vi * 4.0
        f_drop = f_end + (f_start - f_end) * np.exp(-62.0 * t_imp)
        phase = 2.0 * np.pi * np.cumsum(f_drop * mask) / SAMPLE_RATE
        # Deep organic target punch (pure low/mid body, rapid clean damping, zero metallic overtones!)
        thook_body = (
            0.95 * np.sin(phase) * np.exp(-26.0 * t_imp)
            + 0.35 * np.sin(2.0 * phase) * np.exp(-48.0 * t_imp)
        ) * mask

        # 3. Crisp dry wood/leather puncture "THWACK!" transient
        puncture = bandpass_fft(rng.standard_normal(n), 520.0, 2400.0) * np.exp(-62.0 * t_imp) * mask * 0.88
        crack = bandpass_fft(rng.standard_normal(n), 1100.0, 3800.0) * np.exp(-135.0 * t_imp) * mask * 0.65

        # 4. Subtle dry wooden arrow-shaft settle wobble ("tuk", heavily low-passed < 380 Hz -> pure wood!)
        wobble_t = np.maximum(0.0, t - 0.048)
        wobble_m = (t >= 0.048).astype(np.float64)
        wood_wobble = one_pole_lowpass(
            np.sin(2.0 * np.pi * (175.0 + vi * 14.0) * wobble_t) * np.exp(-34.0 * wobble_t) * wobble_m,
            380.0
        ) * 0.24

        mono = pre_zip + thook_body + puncture + crack + wood_wobble
        # Crisp tight dry stereo width (tiny 6% wood/outdoor bounce, ZERO metallic reverb!)
        stereo = add_canyon_reverb(mono, wet=0.06, decay=0.14)
        fname = "sfx_arrow_hit.wav" if vi == 0 else f"sfx_arrow_hit_{vi:02d}.wav"
        save_stereo_wav(os.path.join(out_dir, fname), stereo, target_peak=0.92)

    # C) Heavy Sword / Guandao / Broadsword Slash & Clash (Base + 3 Variants: modal steel partials + air whoosh + armor boom!)
    steel_ratios = [1.0, 2.756, 5.404, 8.933, 13.34]
    for vi in range(4):
        rng = np.random.default_rng(1400 + vi * 43)
        dur = 0.56
        n = int(dur * SAMPLE_RATE)
        t = np.linspace(0, dur, n, endpoint=False)
        # 1. Heavy air-cleave blade whoosh (0.0 -> 0.14s)
        whoosh_env = np.exp(-((t - 0.065) / 0.055) ** 2)
        whoosh = bandpass_fft(rng.standard_normal(n), 280.0, 1450.0) * whoosh_env * 0.65
        # 2. Modal forged steel impact clang starting at t = 0.07s
        t_hit = np.maximum(0.0, t - 0.068)
        hit_mask = (t >= 0.068).astype(np.float64)
        base_f = 340.0 + vi * 38.0
        clang = np.zeros(n, dtype=np.float64)
        for pi, ratio in enumerate(steel_ratios):
            f_mode = base_f * ratio
            if f_mode < 14000:
                decay_rate = 6.5 + pi * 5.2
                clang += (0.52 / (pi + 1.0)) * np.sin(2 * np.pi * f_mode * t_hit) * np.exp(-decay_rate * t_hit) * hit_mask
        # 3. Heavy sub-bass armor crunch
        crunch = np.sin(2 * np.pi * (58.0 + 95.0 * np.exp(-30.0 * t_hit)) * t_hit) * np.exp(-14.0 * t_hit) * hit_mask * 0.78
        spark = bandpass_fft(rng.standard_normal(n), 2200.0, 8500.0) * np.exp(-42.0 * t_hit) * hit_mask * 0.45
        mono = whoosh + clang * 0.75 + crunch + spark
        stereo = add_canyon_reverb(mono, wet=0.22, decay=0.38)
        fname = "sfx_heavy_sword.wav" if vi == 0 else f"sfx_heavy_sword_{vi:02d}.wav"
        save_stereo_wav(os.path.join(out_dir, fname), stereo, target_peak=0.90)

    # D) Melee Sword/Spear/Shield Clash (Base + 3 Variants)
    for vi in range(4):
        rng = np.random.default_rng(1600 + vi * 37)
        dur = 0.34
        n = int(dur * SAMPLE_RATE)
        t = np.linspace(0, dur, n, endpoint=False)
        base_f = 580.0 + vi * 65.0
        clang = np.zeros(n, dtype=np.float64)
        for pi, ratio in enumerate(steel_ratios):
            f_mode = base_f * ratio
            if f_mode < 15000:
                clang += (0.48 / (pi + 1.0)) * np.sin(2 * np.pi * f_mode * t) * np.exp(-(11.0 + pi * 6.0) * t)
        shield_thud = np.sin(2 * np.pi * (110.0 * np.exp(-24 * t) + 65.0) * t) * np.exp(-20.0 * t) * 0.48
        grit = bandpass_fft(rng.standard_normal(n), 1600.0, 7500.0) * np.exp(-48.0 * t) * 0.45
        stereo = add_canyon_reverb(clang * 0.72 + shield_thud + grit, wet=0.18, decay=0.30)
        fname = "sfx_melee_clash.wav" if vi == 0 else f"sfx_melee_clash_{vi:02d}.wav"
        save_stereo_wav(os.path.join(out_dir, fname), stereo, target_peak=0.86)

    # E) Battering Ram Slam into Fortress Gate (Base + 3 Variants)
    for vi in range(4):
        rng = np.random.default_rng(1800 + vi * 53)
        dur = 1.05
        n = int(dur * SAMPLE_RATE)
        t = np.linspace(0, dur, n, endpoint=False)
        sub_boom = np.sin(2 * np.pi * (38.0 + 78.0 * np.exp(-24.0 * t)) * t) * np.exp(-4.8 * t) * 0.95
        oak_crack = bandpass_fft(rng.standard_normal(n), 180.0, 2600.0) * np.exp(-15.0 * t) * 0.80
        iron_rattle = (
            np.sin(2 * np.pi * (290 + vi * 25) * t) + 0.6 * np.sin(2 * np.pi * (790 + vi * 40) * t)
        ) * np.exp(-12.0 * t) * 0.30
        creak = np.sin(2 * np.pi * (145.0 + 30.0 * np.sin(22.0 * t)) * t) * np.exp(-3.8 * t) * 0.18
        stereo = add_canyon_reverb(sub_boom + oak_crack + iron_rattle + creak, wet=0.32, decay=0.55)
        fname = "sfx_ram_hit.wav" if vi == 0 else f"sfx_ram_hit_{vi:02d}.wav"
        save_stereo_wav(os.path.join(out_dir, fname), stereo, target_peak=0.92)

    # F) Massive City Gate Shatter & Collapse (3.1s)
    rng = np.random.default_rng(2026)
    dur = 3.1
    n = int(dur * SAMPLE_RATE)
    buf = np.zeros((n, 2), dtype=np.float64)
    bursts = [(0.0, 1.0, 0.0), (0.16, 0.80, -0.35), (0.42, 0.72, 0.35), (0.78, 0.60, -0.25), (1.25, 0.48, 0.25), (1.78, 0.34, 0.0)]
    for bt, amp, pan in bursts:
        st = int(bt * SAMPLE_RATE)
        ln = n - st
        tb = np.linspace(0, ln / SAMPLE_RATE, ln, endpoint=False)
        rumble = np.sin(2 * np.pi * (34.0 + 62.0 * np.exp(-9.0 * tb)) * tb) * np.exp(-2.1 * tb) * 0.85
        splinters = bandpass_fft(rng.standard_normal(ln), 220.0, 4600.0) * np.exp(-4.8 * tb) * 0.78
        stone_thud = np.sin(2 * np.pi * (95.0 * np.exp(-14.0 * tb) + 42.0) * tb) * np.exp(-6.0 * tb) * 0.45
        seg = (rumble + splinters + stone_thud) * amp
        gl = math.cos((pan + 1.0) * math.pi * 0.25)
        gr = math.sin((pan + 1.0) * math.pi * 0.25)
        buf[st:, 0] += seg * gl
        buf[st:, 1] += seg * gr
    save_stereo_wav(os.path.join(out_dir, "sfx_gate_shatter.wav"), add_canyon_reverb(buf, wet=0.35, decay=0.60), target_peak=0.93)

    # G) Heroic Signature General Skill SFX (Stereo Cinematic Layered Sound Design)
    # 1. Guan Yu - Crescent Dragon Blade Wave
    dur = 1.8
    n = int(dur * SAMPLE_RATE)
    t = np.linspace(0, dur, n, endpoint=False)
    rng = np.random.default_rng(3001)
    blade_sweep = bandpass_fft(rng.standard_normal(n), 320.0, 2800.0) * np.exp(-((t - 0.28) / 0.20) ** 2) * 0.85
    dragon_ring = (0.55 * np.sin(2 * np.pi * 587.33 * t) + 0.35 * np.sin(2 * np.pi * 880.0 * t) + 0.25 * np.sin(2 * np.pi * 1618.0 * t)) * np.exp(-2.6 * t)
    bass_drop = np.sin(2 * np.pi * (48.0 + 95.0 * np.exp(-10.0 * t)) * t) * np.exp(-3.2 * t) * 0.75
    save_stereo_wav(os.path.join(out_dir, "sfx_skill_guanyu.wav"), add_canyon_reverb(blade_sweep + dragon_ring + bass_drop, wet=0.32, decay=0.55), target_peak=0.90)

    # 2. Zhang Fei - Dangyang Thunder Roar Shockwave
    dur = 1.9
    n = int(dur * SAMPLE_RATE)
    t = np.linspace(0, dur, n, endpoint=False)
    quake = np.sin(2 * np.pi * (40.0 + 75.0 * np.exp(-7.0 * t)) * t) * np.exp(-2.1 * t) * 0.95
    thunder = bandpass_fft(rng.standard_normal(n), 80.0, 1200.0) * np.exp(-2.8 * t) * 0.85
    gong = (0.45 * np.sin(2 * np.pi * 146.83 * t) + 0.32 * np.sin(2 * np.pi * 233.08 * t)) * np.exp(-2.2 * t)
    save_stereo_wav(os.path.join(out_dir, "sfx_skill_zhangfei.wav"), add_canyon_reverb(quake + thunder + gong, wet=0.35, decay=0.60), target_peak=0.92)

    # 3. Zhao Yun - 7 Silver Spear Pierces
    dur = 1.75
    n = int(dur * SAMPLE_RATE)
    buf = np.zeros((n, 2), dtype=np.float64)
    for hit in range(7):
        st = int(hit * 0.165 * SAMPLE_RATE)
        ln = min(int(0.32 * SAMPLE_RATE), n - st)
        th = np.linspace(0, ln / SAMPLE_RATE, ln, endpoint=False)
        f = 620.0 + hit * 75.0
        pierce = (0.55 * np.sin(2 * np.pi * f * th) + 0.35 * np.sin(2 * np.pi * f * 2.76 * th)) * np.exp(-14.0 * th)
        whoosh = bandpass_fft(rng.standard_normal(ln), 1200.0, 6200.0) * np.exp(-22.0 * th) * 0.55
        pan = -0.55 + (hit / 6.0) * 1.10
        gl, gr = math.cos((pan + 1) * math.pi * 0.25), math.sin((pan + 1) * math.pi * 0.25)
        buf[st:st + ln, 0] += (pierce + whoosh) * gl
        buf[st:st + ln, 1] += (pierce + whoosh) * gr
    save_stereo_wav(os.path.join(out_dir, "sfx_skill_zhaoyun.wav"), add_canyon_reverb(buf, wet=0.28, decay=0.48), target_peak=0.90)

    # 4. Zhuge Liang - Fire of Red Cliffs Meteor & Blaze
    dur = 2.1
    n = int(dur * SAMPLE_RATE)
    t = np.linspace(0, dur, n, endpoint=False)
    roar_flame = bandpass_fft(rng.standard_normal(n), 120.0, 2400.0) * np.minimum(1.0, t / 0.12) * np.exp(-1.25 * t) * 0.90
    meteor_boom = np.sin(2 * np.pi * (46.0 + 180.0 * np.exp(-14.0 * t)) * t) * np.exp(-3.4 * t) * 0.85
    crackle = bandpass_fft(rng.standard_normal(n), 3200.0, 9000.0) * (np.abs(np.sin(37.0 * t)) ** 6) * np.exp(-1.1 * t) * 0.45
    save_stereo_wav(os.path.join(out_dir, "sfx_skill_zhugeliang.wav"), add_canyon_reverb(roar_flame + meteor_boom + crackle, wet=0.34, decay=0.58), target_peak=0.90)

    # 5. Generic Heroic War Gong & Sword Unsheathe
    dur = 1.6
    n = int(dur * SAMPLE_RATE)
    t = np.linspace(0, dur, n, endpoint=False)
    gong = (
        0.55 * np.sin(2 * np.pi * 146.83 * t)
        + 0.35 * np.sin(2 * np.pi * 220.0 * t)
        + 0.25 * np.sin(2 * np.pi * 369.99 * t)
        + 0.18 * np.sin(2 * np.pi * 554.37 * t)
    ) * np.exp(-2.1 * t)
    shing = np.sin(2 * np.pi * (1450.0 + 680.0 * t) * t) * np.exp(-8.5 * t) * 0.35
    drum = synth_war_drum(0.55, 55.0, 130.0, amp=0.65, seed=3005)
    mono = gong + shing
    mono[:len(drum)] += drum
    save_stereo_wav(os.path.join(out_dir, "sfx_skill_generic.wav"), add_canyon_reverb(mono, wet=0.32, decay=0.55), target_peak=0.88)

    # H) UI Click (Crisp Antique Jade/Bronze Seal Tap)
    dur = 0.12
    n = int(dur * SAMPLE_RATE)
    t = np.linspace(0, dur, n, endpoint=False)
    tap = (0.58 * np.sin(2 * np.pi * 620 * t) + 0.35 * np.sin(2 * np.pi * 1240 * t) + 0.20 * np.sin(2 * np.pi * 2480 * t)) * np.exp(-42.0 * t)
    save_stereo_wav(os.path.join(out_dir, "sfx_ui_click.wav"), tap, target_peak=0.78)

    # I) Victory Fanfare (Bronze Bianzhong Bells + Heroic Erhu + War Drums)
    dur = 3.2
    n = int(dur * SAMPLE_RATE)
    buf = np.zeros((n, 2), dtype=np.float64)
    for idx, (f, st_s) in enumerate([(293.66, 0.0), (349.23, 0.22), (440.0, 0.44), (587.33, 0.70)]):
        st = int(st_s * SAMPLE_RATE)
        bell = karplus_strong_pluck(f, 2.2, decay=0.9985, brightness=0.75, seed=4000 + idx)
        ln = min(len(bell), n - st)
        buf[st:st + ln, 0] += bell[:ln] * 0.48
        buf[st:st + ln, 1] += bell[:ln] * 0.48
    erhu_win = synth_erhu_note(587.33, 2.2, amp=0.38, slide_from_freq=440.0)
    st_e = int(0.70 * SAMPLE_RATE)
    ln_e = min(len(erhu_win), n - st_e)
    buf[st_e:st_e + ln_e, 0] += erhu_win[:ln_e] * 0.85
    buf[st_e:st_e + ln_e, 1] += erhu_win[:ln_e] * 1.0
    drum_w = synth_war_drum(0.70, 52.0, 128.0, amp=0.80, seed=4010)
    buf[st_e:st_e + len(drum_w), 0] += drum_w
    buf[st_e:st_e + len(drum_w), 1] += drum_w
    save_stereo_wav(os.path.join(out_dir, "sfx_victory.wav"), add_canyon_reverb(buf, wet=0.35, decay=0.58), target_peak=0.90)

    # J) Defeat Stinger (Mournful Descending Erhu + Deep Hollow Gong)
    dur = 3.2
    n = int(dur * SAMPLE_RATE)
    buf = np.zeros((n, 2), dtype=np.float64)
    for f, st_s, d_s, sf in [(293.66, 0.0, 0.65, None), (261.63, 0.60, 0.65, 293.66), (220.0, 1.20, 0.70, 261.63), (146.83, 1.85, 1.30, 174.61)]:
        st = int(st_s * SAMPLE_RATE)
        en = synth_erhu_note(f, d_s, amp=0.40, slide_from_freq=sf)
        ln = min(len(en), n - st)
        buf[st:st + ln, 0] += en[:ln]
        buf[st:st + ln, 1] += en[:ln]
    t = np.linspace(0, dur, n, endpoint=False)
    sad_gong = (0.42 * np.sin(2 * np.pi * 110.0 * t) + 0.25 * np.sin(2 * np.pi * 165.0 * t)) * np.exp(-1.1 * t)
    buf[:, 0] += sad_gong
    buf[:, 1] += sad_gong
    save_stereo_wav(os.path.join(out_dir, "sfx_defeat.wav"), add_canyon_reverb(buf, wet=0.38, decay=0.62), target_peak=0.86)


# ==============================================================================
# 3. NEURAL CHINESE VOICE ACTING FOR ALL 20 GENERALS + WEI CHARGE CROWD SHOUT
# ==============================================================================
GENERAL_VOICE_SCRIPTS = [
    # Shu Han 10 Generals: (filename, voice, rate, pitch, text)
    ("vo_shu_guanyu",     "zh-CN-YunjianNeural", "+4%",  "-6Hz",  "青龙偃月，过关斩将！"),
    ("vo_shu_zhangfei",   "zh-CN-YunjianNeural", "+10%", "-12Hz", "燕人张翼德在此！当阳喝断！"),
    ("vo_shu_zhaoyun",    "zh-CN-YunxiNeural",   "+8%",  "-2Hz",  "常山赵子龙，七进七出！"),
    ("vo_shu_zhugeliang", "zh-CN-YunyangNeural", "-4%",  "-4Hz",  "东风已至，火烧赤壁！"),
    ("vo_shu_machao",     "zh-CN-YunxiNeural",   "+10%", "-4Hz",  "西凉铁骑，随我踏平敌阵，杀！"),
    ("vo_shu_huangzhong", "zh-CN-YunjianNeural", "+0%",  "-14Hz", "老夫宝刀未老，百步穿杨！"),
    ("vo_shu_jiangwei",   "zh-CN-YunxiNeural",   "+6%",  "-3Hz",  "死守剑阁，寸土不让！"),
    ("vo_shu_weiyan",     "zh-CN-YunjianNeural", "+8%",  "-8Hz",  "奇兵绝道，斩尽曹贼！"),
    ("vo_shu_pangtong",   "zh-CN-YunyangNeural", "+4%",  "-2Hz",  "铁索连环，尽数焚毁！"),
    ("vo_shu_fazheng",    "zh-CN-YunyangNeural", "+0%",  "-5Hz",  "以逸待劳，固若金汤！"),
    # Cao Wei 10 Generals
    ("vo_wei_caocao",     "zh-CN-YunjianNeural", "-2%",  "-9Hz",  "周公吐哺，天下归心！"),
    ("vo_wei_zhangliao",  "zh-CN-YunxiNeural",   "+10%", "-5Hz",  "张文远在此，全军突袭！"),
    ("vo_wei_simayi",     "zh-CN-YunyangNeural", "-6%",  "-10Hz", "鹰视狼顾，奇谋噬心！"),
    ("vo_wei_xiahoudun",  "zh-CN-YunjianNeural", "+8%",  "-10Hz", "父精母血，拔矢啖睛！"),
    ("vo_wei_xuchu",      "zh-CN-YunjianNeural", "+6%",  "-15Hz", "虎痴许仲康，裸衣血战！"),
    ("vo_wei_dianwei",    "zh-CN-YunjianNeural", "+6%",  "-14Hz", "古之恶来，谁敢近前！"),
    ("vo_wei_xiahouyuan", "zh-CN-YunxiNeural",   "+12%", "-3Hz",  "虎步关右，神速破敌！"),
    ("vo_wei_xuhuang",    "zh-CN-YunjianNeural", "+2%",  "-7Hz",  "长驱直入，破营拔寨！"),
    ("vo_wei_zhanghe",    "zh-CN-YunyangNeural", "+4%",  "-3Hz",  "巧变善阵，兵贵神速！"),
    ("vo_wei_guojia",     "zh-CN-YunxiNeural",   "+2%",  "+0Hz",  "十胜十败，算无遗策！"),
]


def decode_mp3_to_mono_numpy(mp3_path, ffmpeg_exe):
    """Use bundled imageio_ffmpeg to decode MP3 -> 44.1kHz mono float64 numpy array."""
    cmd = [
        ffmpeg_exe, "-y", "-i", mp3_path,
        "-ac", "1", "-ar", str(SAMPLE_RATE), "-f", "s16le", "-"
    ]
    res = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, check=True)
    pcm = np.frombuffer(res.stdout, dtype=np.int16).astype(np.float64) / 32768.0
    # Trim leading/trailing silence (< -38 dB) so voice triggers instantaneously on skill click!
    above = np.where(np.abs(pcm) > 0.012)[0]
    if len(above) > 0:
        s0 = max(0, int(above[0]) - int(0.015 * SAMPLE_RATE))
        s1 = min(len(pcm), int(above[-1]) + int(0.08 * SAMPLE_RATE))
        pcm = pcm[s0:s1]
    return pcm


async def generate_all_neural_voices(out_dir):
    import edge_tts
    import imageio_ffmpeg

    ffmpeg_exe = imageio_ffmpeg.get_ffmpeg_exe()
    voice_dir = os.path.join(out_dir, "Voice")
    os.makedirs(voice_dir, exist_ok=True)

    with tempfile.TemporaryDirectory() as tmpdir:
        # 1) Generate all 20 Generals' Neural Chinese Skill Voice-Overs in parallel batches
        async def synth_one(fname, voice, rate, pitch, text):
            mp3_path = os.path.join(tmpdir, fname + ".mp3")
            comm = edge_tts.Communicate(text=text, voice=voice, rate=rate, pitch=pitch)
            await comm.save(mp3_path)
            mono = decode_mp3_to_mono_numpy(mp3_path, ffmpeg_exe)
            # Warm battlefield vocal presence + canyon echo tail
            warm = mono + bandpass_fft(mono, 140.0, 420.0) * 0.28 + bandpass_fft(mono, 2200.0, 5200.0) * 0.22
            stereo = add_canyon_reverb(warm, wet=0.22, decay=0.42, extra_tail_sec=0.30)
            save_stereo_wav(os.path.join(voice_dir, fname + ".wav"), stereo, target_peak=0.93)

        # Run in batches of 5 to be polite to TTS endpoint
        for i in range(0, len(GENERAL_VOICE_SCRIPTS), 5):
            batch = GENERAL_VOICE_SCRIPTS[i:i + 5]
            await asyncio.gather(*(synth_one(*item) for item in batch))

        # 2) Generate Epic Layered Cao Wei Gate-Breach Charge Shout ("冲啊！杀啊！") + Bronze War Horn!
        crowd_specs = [
            ("wei_c1", "zh-CN-YunjianNeural", "+12%", "-8Hz",  "冲啊！杀啊！", 0.30, -0.45),
            ("wei_c2", "zh-CN-YunjianNeural", "+8%",  "-14Hz", "冲啊！破城杀敌！", 0.42, 0.45),
            ("wei_c3", "zh-CN-YunxiNeural",   "+15%", "-2Hz",  "杀啊！冲进剑阁！", 0.56, 0.0),
        ]
        total_dur = 2.85
        n_tot = int(total_dur * SAMPLE_RATE)
        buf = np.zeros((n_tot, 2), dtype=np.float64)

        # Majestic bronze war horn blast + booming battle drum
        horn = synth_brass_horn(146.83, 2.35, amp=0.52) + synth_brass_horn(220.0, 2.35, amp=0.28)
        buf[:len(horn), 0] += horn * 0.90
        buf[:len(horn), 1] += horn * 0.95
        drum = synth_war_drum(0.75, 50.0, 120.0, amp=0.80, seed=909)
        buf[:len(drum), 0] += drum
        buf[:len(drum), 1] += drum

        for tag, voice, rate, pitch, text, delay_s, pan in crowd_specs:
            mp3_path = os.path.join(tmpdir, tag + ".mp3")
            await edge_tts.Communicate(text=text, voice=voice, rate=rate, pitch=pitch).save(mp3_path)
            v_mono = decode_mp3_to_mono_numpy(mp3_path, ffmpeg_exe)
            st = int(delay_s * SAMPLE_RATE)
            ln = min(len(v_mono), n_tot - st)
            gl = math.cos((pan + 1.0) * math.pi * 0.25)
            gr = math.sin((pan + 1.0) * math.pi * 0.25)
            buf[st:st + ln, 0] += v_mono[:ln] * 0.85 * gl
            buf[st:st + ln, 1] += v_mono[:ln] * 0.85 * gr

        save_stereo_wav(
            os.path.join(out_dir, "sfx_wei_charge_shout.wav"),
            add_canyon_reverb(buf, wet=0.30, decay=0.52),
            target_peak=0.94,
        )


def synth_dizi_flute(freq, dur_sec, amp=0.28):
    """Bright soaring Chinese bamboo Dizi flute (笛子) for triumphant Victory variation."""
    n = int(dur_sec * SAMPLE_RATE)
    t = np.linspace(0, dur_sec, n, endpoint=False)
    vib = 1.0 + 0.009 * np.clip((t - 0.06) / 0.14, 0.0, 1.0) * np.sin(2.0 * np.pi * 6.2 * t)
    phase = 2.0 * np.pi * np.cumsum(np.full(n, freq) * vib) / SAMPLE_RATE
    # Clear airy bamboo fundamental + bright 2nd & subtle membrane buzz 3rd
    sig = 0.68 * np.sin(phase) + 0.24 * np.sin(2.0 * phase) + 0.09 * np.sin(3.0 * phase)
    rng = np.random.default_rng(int(freq * 37))
    breath = bandpass_fft(rng.standard_normal(n), max(800.0, freq * 1.1), min(7500.0, freq * 5.0)) * 0.055
    att = np.minimum(1.0, t / 0.045)
    rel = np.minimum(1.0, np.maximum(0.0, (dur_sec - t) / 0.09))
    return (sig + breath) * att * rel * amp


def synth_temple_bell(freq, dur_sec=3.8, amp=0.35):
    """Deep resonant ancient Chinese bronze bell (古铜大钟) for somber Defeat elegy."""
    n = int(dur_sec * SAMPLE_RATE)
    t = np.linspace(0, dur_sec, n, endpoint=False)
    sig = (
        0.55 * np.sin(2 * np.pi * freq * t) * np.exp(-0.75 * t)
        + 0.30 * np.sin(2 * np.pi * freq * 2.01 * t) * np.exp(-1.45 * t)
        + 0.18 * np.sin(2 * np.pi * freq * 2.76 * t) * np.exp(-2.3 * t)
        + 0.12 * np.sin(2 * np.pi * freq * 4.08 * t) * np.exp(-3.6 * t)
    )
    att = np.minimum(1.0, t / 0.015)
    return sig * att * amp


def generate_victory_bgm(filepath):
    """High-spirited, uplifting D-Major Pentatonic Heroic Victory variation (~14.3s seamless stereo loop)."""
    bpm = 134.0
    beat_dur = 60.0 / bpm
    total_beats = 32  # 8 triumphant bars
    dur = total_beats * beat_dur
    n = int(round(dur * SAMPLE_RATE))
    buf = np.zeros((n, 2), dtype=np.float64)

    # Bright D Major Pentatonic (D, E, F#, A, B) — radiant, heroic & soaring!
    D3, E3, Fs3, G3, A3, B3 = 146.83, 164.81, 185.00, 196.00, 220.00, 246.94
    D4, E4, Fs4, G4, A4, B4 = 293.66, 329.63, 369.99, 392.00, 440.00, 493.88
    D5, E5, Fs5, A5, B5, D6 = 587.33, 659.25, 739.99, 880.00, 987.77, 1174.66

    bar_len = 4.0 * beat_dur
    # Uplifting Major Chord Progression: D -> G -> A -> D -> Bm -> G -> A -> D
    chord_roots = [(D3, A3, Fs4), (G3, D4, B4), (A3, E4, Fs4), (D3, A3, Fs4),
                   (B3, Fs4, D5), (G3, D4, B4), (A3, E4, A4), (D3, A3, D5)]
    for bar_i, (r1, r2, r3) in enumerate(chord_roots):
        st = int(bar_i * bar_len * SAMPLE_RATE)
        mix_into_loop(buf, synth_brass_horn(r1, bar_len * 1.04, amp=0.22), st, pan=-0.28)
        mix_into_loop(buf, synth_brass_horn(r2, bar_len * 1.04, amp=0.18), st, pan=0.28)
        mix_into_loop(buf, synth_brass_horn(r3, bar_len * 0.95, amp=0.11), st, pan=0.0)

    # Sparkling celebratory Guzheng arpeggio ostinato!
    arp = [D4, Fs4, A4, D5, B4, A4, Fs4, E4]
    for si in range(int(total_beats / 0.5)):
        bp = si * 0.5
        bar_idx = int(bp // 4)
        nf = arp[si % len(arp)] * (1.122 if bar_idx in (1, 5) else (1.259 if bar_idx in (2, 6) else 1.0))
        pluck = karplus_strong_pluck(nf, 0.9, decay=0.996, brightness=0.76, seed=800 + si)
        mix_into_loop(buf, pluck * 0.17, int(bp * beat_dur * SAMPLE_RATE), pan=-0.42 if si % 2 == 0 else 0.42)

    # Grand sweeping celebratory Guzheng glissandos at bars 0 and 4
    gliss = [D4, E4, Fs4, A4, B4, D5, E5, Fs5, A5, B5, D6]
    for bm_i in (0, 4):
        for gi, gf in enumerate(gliss):
            gs = int((bm_i * 4.0 * beat_dur + gi * 0.036) * SAMPLE_RATE)
            mix_into_loop(buf, karplus_strong_pluck(gf, 1.4, decay=0.997, brightness=0.80, seed=900 + gi) * 0.16, gs, pan=-0.5 + gi * 0.1)

    # Soaring High Heroic Melody (Dizi Flute + Radiant Erhu Octave Unison!)
    melody = [
        (D5, 0.0, 1.0, A4), (E5, 1.0, 0.5, None), (Fs5, 1.5, 0.5, None), (A5, 2.0, 2.0, Fs5),
        (B5, 4.0, 1.0, A5), (A5, 5.0, 1.0, None), (Fs5, 6.0, 1.0, None), (E5, 7.0, 1.0, None),
        (Fs5, 8.0, 1.5, E5), (A5, 9.5, 0.5, None), (B5, 10.0, 1.0, None), (A5, 11.0, 1.0, None),
        (D5, 12.0, 3.5, A4),
        (A5, 16.0, 1.0, Fs5), (B5, 17.0, 1.0, None), (D6, 18.0, 2.0, B5),
        (B5, 20.0, 1.0, None), (A5, 21.0, 1.0, None), (Fs5, 22.0, 1.0, None), (E5, 23.0, 1.0, None),
        (D5, 24.0, 1.0, None), (E5, 25.0, 1.0, None), (Fs5, 26.0, 1.0, None), (A5, 27.0, 1.0, None),
        (D6, 28.0, 4.0, A5),
    ]
    for freq, sb, lb, sl in melody:
        st = int(sb * beat_dur * SAMPLE_RATE)
        mix_into_loop(buf, synth_dizi_flute(freq, lb * beat_dur, amp=0.30), st, pan=0.22)
        mix_into_loop(buf, synth_erhu_note(freq * 0.5, lb * beat_dur, amp=0.26, slide_from_freq=(sl * 0.5 if sl else None)), st, pan=-0.18)

    # Lively joyful triumph drums & celebratory rim flourishes
    drum_big = synth_war_drum(0.45, 64.0, 148.0, amp=0.64, seed=711)
    drum_mid = synth_war_drum(0.28, 96.0, 185.0, amp=0.45, seed=712)
    rim = synth_war_drum(0.12, 110.0, 200.0, amp=0.42, is_rim=True, seed=713)
    for bar in range(8):
        b0 = bar * 4.0
        mix_into_loop(buf, drum_big * 0.90, int(b0 * beat_dur * SAMPLE_RATE), pan=-0.1)
        mix_into_loop(buf, drum_mid * 0.72, int((b0 + 1.0) * beat_dur * SAMPLE_RATE), pan=0.25)
        mix_into_loop(buf, drum_big * 0.80, int((b0 + 2.0) * beat_dur * SAMPLE_RATE), pan=0.1)
        mix_into_loop(buf, drum_mid * 0.78, int((b0 + 3.0) * beat_dur * SAMPLE_RATE), pan=-0.25)
        for off in (0.5, 1.5, 2.5, 3.5):
            mix_into_loop(buf, rim * 0.65, int((b0 + off) * beat_dur * SAMPLE_RATE), pan=0.32 if off < 2 else -0.32)

    buf = add_canyon_reverb(buf, wet=0.28, decay=0.48)
    save_stereo_wav(filepath, buf, target_peak=0.86)


def generate_defeat_bgm(filepath):
    """Deep, heavy, mournful low D-Minor/Phrygian Defeat Elegy variation (~15.0s seamless stereo loop)."""
    bpm = 64.0
    beat_dur = 60.0 / bpm
    total_beats = 16  # 4 slow heavy bars (~15.0s)
    dur = total_beats * beat_dur
    n = int(round(dur * SAMPLE_RATE))
    buf = np.zeros((n, 2), dtype=np.float64)

    # Low somber D Minor / Phrygian register (deep, heavy & mournful!)
    D2, F2, G2, A2, Bb2, C3 = 73.42, 87.31, 98.00, 110.00, 116.54, 130.81
    D3, Eb3, F3, G3, A3, Bb3 = 146.83, 155.56, 174.61, 196.00, 220.00, 233.08

    bar_len = 4.0 * beat_dur
    # Brooding sub-bass horn drones: Dm -> Bbm/F -> Gm -> A(phrygian)
    drones = [(D2, A2), (Bb2 * 0.5, F2), (G2, D3 * 0.5), (A2 * 0.5, Eb3 * 0.5)]
    for bar_i, (r1, r2) in enumerate(drones):
        st = int(bar_i * bar_len * SAMPLE_RATE)
        mix_into_loop(buf, synth_brass_horn(r1, bar_len * 1.08, amp=0.32), st, pan=-0.22)
        mix_into_loop(buf, synth_brass_horn(r2, bar_len * 1.08, amp=0.20), st, pan=0.22)

    # Desolate canyon cold wind bed
    rng = np.random.default_rng(404)
    wind = bandpass_fft(rng.standard_normal(n), 180.0, 620.0) * 0.08
    t_all = np.linspace(0, dur, n, endpoint=False)
    wind *= 0.65 + 0.35 * np.sin(2 * np.pi * t_all / dur)
    buf[:, 0] += wind * 0.9
    buf[:, 1] += np.roll(wind, 4500) * 0.9

    # Slow echoing ancient bronze bell tolls on bars 0 & 2
    bell = synth_temple_bell(146.83, dur_sec=4.2, amp=0.30)
    mix_into_loop(buf, bell, 0, pan=-0.35)
    mix_into_loop(buf, synth_temple_bell(110.00, dur_sec=4.2, amp=0.28), int(8.0 * beat_dur * SAMPLE_RATE), pan=0.35)

    # Low weeping Erhu / Cello elegy melody (slow downward sighs!)
    elegy = [
        (A3, 0.0, 2.5, Bb3), (G3, 2.5, 1.5, A3),
        (F3, 4.0, 2.0, G3), (Eb3, 6.0, 1.0, F3), (D3, 7.0, 1.0, None),
        (F3, 8.0, 2.0, None), (D3, 10.0, 1.5, Eb3), (C3, 11.5, 0.5, None),
        (A2, 12.0, 1.5, C3), (Bb2, 13.5, 0.5, None), (D3, 14.0, 2.0, A2),
    ]
    for freq, sb, lb, sl in elegy:
        sig = synth_erhu_note(freq, lb * beat_dur, amp=0.34, slide_from_freq=sl, vib_hz=4.5, vib_depth=0.014)
        sig = one_pole_lowpass(sig, 1650.0)  # Dark warm melancholic timber
        mix_into_loop(buf, sig, int(sb * beat_dur * SAMPLE_RATE), pan=0.10)

    # Sparse low muffled funeral drum heartbeat
    funeral_drum = one_pole_lowpass(synth_war_drum(0.85, 42.0, 88.0, amp=0.68, seed=606), 340.0)
    for b_pos in (0.0, 2.5, 4.0, 6.5, 8.0, 10.5, 12.0, 14.5):
        mix_into_loop(buf, funeral_drum * (0.95 if b_pos % 4 == 0 else 0.60), int(b_pos * beat_dur * SAMPLE_RATE), pan=0.0)

    buf = add_canyon_reverb(buf, wet=0.38, decay=0.62)
    save_stereo_wav(filepath, buf, target_peak=0.80)


if __name__ == "__main__":
    project_root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    audio_dir = os.path.join(project_root, "Assets", "Resources", "Audio")
    print("=== 1/3 Generating Full-Arrangement Stereo Three Kingdoms BGM ===")
    generate_bgm_track(os.path.join(audio_dir, "bgm_jiange_war.wav"), bpm=124.0, is_climax=False)
    generate_bgm_track(os.path.join(audio_dir, "bgm_jiange_climax.wav"), bpm=142.0, is_climax=True)
    generate_victory_bgm(os.path.join(audio_dir, "bgm_victory_triumph.wav"))
    generate_defeat_bgm(os.path.join(audio_dir, "bgm_defeat_elegy.wav"))

    print("=== 2/3 Generating Multi-Variant Stereo Combat & Siege SFX ===")
    generate_combat_sfx(audio_dir)

    print("=== 3/3 Generating 20 Three Kingdoms Generals' Neural Chinese Voice-Overs ===")
    asyncio.run(generate_all_neural_voices(audio_dir))
    print("=== ALL BGM, MULTI-VARIANT COMBAT SFX, AND 20 GENERAL VOICE-OVERS GENERATED SUCCESSFULLY ===")
