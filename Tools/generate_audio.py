import math
import os
import random
import struct
import wave

SAMPLE_RATE = 44100


def save_wav(filepath, samples):
    os.makedirs(os.path.dirname(filepath), exist_ok=True)
    peak = max((abs(s) for s in samples), default=1.0)
    scale = 0.88 / peak if peak > 0.88 else 1.0
    buf = bytearray()
    for s in samples:
        v = int(max(-1.0, min(1.0, s * scale)) * 32767.0)
        buf.extend(struct.pack('<h', v))
    with wave.open(filepath, 'wb') as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(bytes(buf))
    print(f"Generated audio: {os.path.basename(filepath)} ({len(samples)/SAMPLE_RATE:.2f}s)")


def env_adsr(t, dur, a=0.01, d=0.08, s=0.6, r=0.15):
    if t < 0 or t >= dur:
        return 0.0
    if t < a:
        return t / max(a, 1e-5)
    if t < a + d:
        return 1.0 - (1.0 - s) * ((t - a) / max(d, 1e-5))
    if t < dur - r:
        return s
    return s * max(0.0, (dur - t) / max(r, 1e-5))


def generate_bgm_jiange_war(out_dir):
    # 16-second seamless loopable ancient Chinese war BGM (D minor pentatonic: D, F, G, A, C)
    dur = 16.0
    n = int(dur * SAMPLE_RATE)
    samples = [0.0] * n
    beat_dur = 0.5  # 120 BPM

    # Guqin / Pipa melody notes (freq, start_beat, length_beats, amp)
    D3, F3, G3, A3, C4 = 146.83, 174.61, 196.00, 220.00, 261.63
    D4, F4, G4, A4, C5, D5 = 293.66, 349.23, 392.00, 440.00, 523.25, 587.33

    melody = [
        (D4, 0, 1.5, 0.34), (A3, 1.5, 0.5, 0.26), (F4, 2.0, 1.0, 0.32), (G4, 3.0, 1.0, 0.30),
        (A4, 4.0, 2.0, 0.38), (G4, 6.0, 1.0, 0.28), (F4, 7.0, 1.0, 0.28),
        (D4, 8.0, 1.5, 0.35), (F4, 9.5, 0.5, 0.26), (G4, 10.0, 1.0, 0.32), (A4, 11.0, 1.0, 0.34),
        (C5, 12.0, 1.5, 0.38), (A4, 13.5, 0.5, 0.30), (G4, 14.0, 2.0, 0.34),
        (D5, 16.0, 1.5, 0.40), (C5, 17.5, 0.5, 0.30), (A4, 18.0, 1.0, 0.35), (G4, 19.0, 1.0, 0.32),
        (F4, 20.0, 1.5, 0.36), (G4, 21.5, 0.5, 0.28), (A4, 22.0, 2.0, 0.36),
        (G4, 24.0, 1.0, 0.32), (F4, 25.0, 1.0, 0.32), (D4, 26.0, 1.0, 0.34), (C4, 27.0, 1.0, 0.30),
        (D4, 28.0, 4.0, 0.42),
    ]

    # Render plucked Guqin/Pipa + Dizi flute harmonics
    for freq, sb, lb, amp in melody:
        st = int(sb * beat_dur * SAMPLE_RATE)
        ln = int(lb * beat_dur * SAMPLE_RATE)
        for i in range(ln):
            idx = (st + i) % n
            t = i / SAMPLE_RATE
            # Plucked string decay
            pluck_env = math.exp(-3.2 * t) * min(1.0, t / 0.004)
            sig = (
                0.60 * math.sin(2 * math.pi * freq * t)
                + 0.28 * math.sin(2 * math.pi * freq * 2.0 * t) * math.exp(-5.0 * t)
                + 0.12 * math.sin(2 * math.pi * freq * 3.0 * t) * math.exp(-8.0 * t)
            ) * pluck_env * amp
            # Subtle bamboo flute sustain on longer notes
            if lb >= 1.5:
                vib = 1.0 + 0.004 * math.sin(2 * math.pi * 5.5 * t)
                flute_env = env_adsr(t, lb * beat_dur, 0.08, 0.1, 0.55, 0.15)
                sig += 0.16 * amp * flute_env * (
                    0.75 * math.sin(2 * math.pi * freq * vib * t)
                    + 0.25 * math.sin(2 * math.pi * freq * 2.0 * vib * t)
                )
            samples[idx] += sig

    # War drum (Zhangu) pattern every 4 beats: beats 0, 1.5, 2.0, 3.0, 3.5
    rng = random.Random(42)
    drum_hits = []
    for bar in range(8):
        b0 = bar * 4.0
        drum_hits.extend([(b0 + 0.0, 0.52), (b0 + 1.5, 0.28), (b0 + 2.0, 0.42), (b0 + 3.0, 0.30), (b0 + 3.5, 0.24)])

    for beat, amp in drum_hits:
        st = int(beat * beat_dur * SAMPLE_RATE)
        ln = int(0.38 * SAMPLE_RATE)
        for i in range(ln):
            idx = (st + i) % n
            t = i / SAMPLE_RATE
            f_drop = 58.0 + 62.0 * math.exp(-26.0 * t)
            body = math.sin(2 * math.pi * f_drop * t) * math.exp(-7.5 * t)
            skin = (rng.uniform(-1, 1)) * math.exp(-38.0 * t) * 0.35
            samples[idx] += amp * (body + skin)

    # Low drone bass (D2 = 73.42 Hz, A2 = 110 Hz)
    for i in range(n):
        t = i / SAMPLE_RATE
        drone = 0.11 * math.sin(2 * math.pi * 73.42 * t) + 0.06 * math.sin(2 * math.pi * 110.0 * t)
        samples[i] += drone

    save_wav(os.path.join(out_dir, "bgm_jiange_war.wav"), samples)


def generate_sfx_ram_hit(out_dir):
    dur = 0.85
    n = int(dur * SAMPLE_RATE)
    rng = random.Random(101)
    samples = []
    for i in range(n):
        t = i / SAMPLE_RATE
        thud_f = 46.0 + 90.0 * math.exp(-22.0 * t)
        thud = 0.85 * math.sin(2 * math.pi * thud_f * t) * math.exp(-5.5 * t)
        wood_crack = 0.55 * rng.uniform(-1, 1) * math.exp(-18.0 * t)
        creak = 0.22 * math.sin(2 * math.pi * (180 + 40 * math.sin(35 * t)) * t) * math.exp(-4.5 * t)
        samples.append(thud + wood_crack + creak)
    save_wav(os.path.join(out_dir, "sfx_ram_hit.wav"), samples)


def generate_sfx_gate_shatter(out_dir):
    dur = 3.0
    n = int(dur * SAMPLE_RATE)
    rng = random.Random(202)
    samples = [0.0] * n
    # Huge initial breach explosion + staggered timber/stone collapse bursts
    bursts = [(0.0, 1.0), (0.18, 0.75), (0.45, 0.65), (0.85, 0.55), (1.35, 0.42), (1.9, 0.30)]
    for bt, amp in bursts:
        st = int(bt * SAMPLE_RATE)
        for i in range(n - st):
            t = i / SAMPLE_RATE
            rumble = 0.65 * math.sin(2 * math.pi * (38.0 + 55.0 * math.exp(-8.0 * t)) * t) * math.exp(-1.9 * t)
            debris = 0.60 * rng.uniform(-1, 1) * math.exp(-4.2 * t)
            crack = 0.30 * math.sin(2 * math.pi * (320.0 * math.exp(-12.0 * t)) * t) * math.exp(-15.0 * t)
            samples[st + i] += amp * (rumble + debris + crack)
    save_wav(os.path.join(out_dir, "sfx_gate_shatter.wav"), samples)


def generate_sfx_wei_charge_shout(out_dir):
    # War horn ("号角") + layered male battle-cry formant roar ("冲啊！")
    dur = 2.4
    n = int(dur * SAMPLE_RATE)
    rng = random.Random(303)
    samples = [0.0] * n
    for i in range(n):
        t = i / SAMPLE_RATE
        # Ancient bronze war horn (0.0 -> 2.2s)
        horn_env = env_adsr(t, 2.2, 0.12, 0.2, 0.75, 0.45)
        hf = 146.83 * (1.0 + 0.03 * math.sin(4.0 * t))
        horn = horn_env * 0.42 * (
            0.55 * math.sin(2 * math.pi * hf * t)
            + 0.30 * math.sin(2 * math.pi * hf * 2 * t)
            + 0.15 * math.sin(2 * math.pi * hf * 3 * t)
        )
        # Crowd battle roar ("Chong — Ahhh!" two-syllable formant surge at 0.25s and 0.75s)
        roar = 0.0
        if 0.22 <= t < 0.70:
            rt = t - 0.22
            renv = env_adsr(rt, 0.48, 0.05, 0.08, 0.8, 0.12)
            roar += renv * 0.48 * (
                0.5 * math.sin(2 * math.pi * 165 * t)
                + 0.3 * math.sin(2 * math.pi * 520 * t)
                + 0.35 * rng.uniform(-1, 1)
            )
        if 0.72 <= t < 2.15:
            rt = t - 0.72
            renv = env_adsr(rt, 1.43, 0.06, 0.15, 0.85, 0.40)
            pitch = 195.0 - 25.0 * (rt / 1.43)
            roar += renv * 0.55 * (
                0.45 * math.sin(2 * math.pi * pitch * t)
                + 0.30 * math.sin(2 * math.pi * 730 * t)
                + 0.25 * math.sin(2 * math.pi * 1150 * t)
                + 0.38 * rng.uniform(-1, 1)
            )
        samples[i] = horn + roar
    save_wav(os.path.join(out_dir, "sfx_wei_charge_shout.wav"), samples)


def generate_skill_sfx(out_dir):
    rng = random.Random(404)

    # 1. Guan Yu - Green Dragon Crescent Slash (sweeping blade resonance + dragon chime)
    dur = 1.4
    samples = []
    for i in range(int(dur * SAMPLE_RATE)):
        t = i / SAMPLE_RATE
        whoosh = 0.55 * rng.uniform(-1, 1) * env_adsr(t, 0.65, 0.05, 0.1, 0.7, 0.25) * math.sin(2 * math.pi * (240 + 400 * t) * t)
        ring = 0.50 * math.sin(2 * math.pi * 587.33 * t) * math.exp(-2.8 * t) + 0.30 * math.sin(2 * math.pi * 880.0 * t) * math.exp(-3.5 * t)
        bass = 0.45 * math.sin(2 * math.pi * (95 * math.exp(-4 * t) + 45) * t) * math.exp(-3.0 * t)
        samples.append(whoosh + ring + bass)
    save_wav(os.path.join(out_dir, "sfx_skill_guanyu.wav"), samples)

    # 2. Zhang Fei - Dangyang Thunder Roar (sonic shockwave + sub-bass shatter)
    dur = 1.5
    samples = []
    for i in range(int(dur * SAMPLE_RATE)):
        t = i / SAMPLE_RATE
        quake = 0.70 * math.sin(2 * math.pi * (75.0 + 45.0 * math.exp(-6 * t)) * t) * math.exp(-2.0 * t)
        roar = 0.55 * (0.6 * math.sin(2 * math.pi * 145 * t) + 0.4 * rng.uniform(-1, 1)) * env_adsr(t, 1.3, 0.03, 0.15, 0.75, 0.35)
        samples.append(quake + roar)
    save_wav(os.path.join(out_dir, "sfx_skill_zhangfei.wav"), samples)

    # 3. Zhao Yun - Seven-In Seven-Out (7 rapid metallic spear thrusts)
    dur = 1.4
    n = int(dur * SAMPLE_RATE)
    samples = [0.0] * n
    for hit in range(7):
        st = int(hit * 0.16 * SAMPLE_RATE)
        for i in range(min(int(0.24 * SAMPLE_RATE), n - st)):
            t = i / SAMPLE_RATE
            f = 660.0 + hit * 55.0
            clang = 0.52 * math.sin(2 * math.pi * f * t) * math.exp(-16.0 * t)
            swish = 0.42 * rng.uniform(-1, 1) * math.exp(-22.0 * t)
            samples[st + i] += clang + swish
    save_wav(os.path.join(out_dir, "sfx_skill_zhaoyun.wav"), samples)

    # 4. Zhuge Liang - Fire of Red Cliffs (meteor whoosh + roaring flames)
    dur = 1.8
    samples = []
    for i in range(int(dur * SAMPLE_RATE)):
        t = i / SAMPLE_RATE
        fire = 0.55 * rng.uniform(-1, 1) * env_adsr(t, 1.8, 0.08, 0.2, 0.75, 0.45)
        low_flame = 0.50 * math.sin(2 * math.pi * (110 + 35 * math.sin(19 * t)) * t) * env_adsr(t, 1.7, 0.05, 0.2, 0.7, 0.4)
        burst = 0.45 * math.sin(2 * math.pi * (280 * math.exp(-5 * t) + 60) * t) * math.exp(-3.5 * t)
        samples.append(fire * 0.55 + low_flame + burst)
    save_wav(os.path.join(out_dir, "sfx_skill_zhugeliang.wav"), samples)

    # 5. Generic Heroic Cut-in Gong & Blade Draw
    dur = 1.2
    samples = []
    for i in range(int(dur * SAMPLE_RATE)):
        t = i / SAMPLE_RATE
        gong = (
            0.50 * math.sin(2 * math.pi * 196.0 * t)
            + 0.30 * math.sin(2 * math.pi * 293.66 * t)
            + 0.20 * math.sin(2 * math.pi * 446.0 * t)
        ) * math.exp(-2.6 * t)
        shing = 0.25 * math.sin(2 * math.pi * (1200 + 500 * t) * t) * math.exp(-7.0 * t)
        samples.append(gong + shing)
    save_wav(os.path.join(out_dir, "sfx_skill_generic.wav"), samples)


def generate_combat_and_ui_sfx(out_dir):
    rng = random.Random(505)

    # Arrow shot
    samples = []
    for i in range(int(0.28 * SAMPLE_RATE)):
        t = i / SAMPLE_RATE
        twang = 0.45 * math.sin(2 * math.pi * (310 * math.exp(-9 * t) + 120) * t) * math.exp(-14 * t)
        whistle = 0.35 * rng.uniform(-1, 1) * math.exp(-18 * t)
        samples.append(twang + whistle)
    save_wav(os.path.join(out_dir, "sfx_arrow_shot.wav"), samples)

    # Melee sword/spear clash
    samples = []
    for i in range(int(0.25 * SAMPLE_RATE)):
        t = i / SAMPLE_RATE
        clang = (
            0.45 * math.sin(2 * math.pi * 920 * t)
            + 0.35 * math.sin(2 * math.pi * 1480 * t)
            + 0.30 * rng.uniform(-1, 1)
        ) * math.exp(-20 * t)
        samples.append(clang)
    save_wav(os.path.join(out_dir, "sfx_melee_clash.wav"), samples)

    # UI click (antique bronze seal tap)
    samples = []
    for i in range(int(0.12 * SAMPLE_RATE)):
        t = i / SAMPLE_RATE
        tap = (0.55 * math.sin(2 * math.pi * 520 * t) + 0.35 * math.sin(2 * math.pi * 1040 * t)) * math.exp(-38 * t)
        samples.append(tap)
    save_wav(os.path.join(out_dir, "sfx_ui_click.wav"), samples)

    # Victory fanfare
    dur = 2.5
    n = int(dur * SAMPLE_RATE)
    samples = [0.0] * n
    chord_notes = [(293.66, 0.0), (349.23, 0.22), (440.0, 0.44), (587.33, 0.68)]
    for freq, st_sec in chord_notes:
        st = int(st_sec * SAMPLE_RATE)
        for i in range(n - st):
            t = i / SAMPLE_RATE
            samples[st + i] += 0.35 * (
                0.65 * math.sin(2 * math.pi * freq * t) + 0.35 * math.sin(2 * math.pi * freq * 2 * t)
            ) * math.exp(-1.5 * t)
    save_wav(os.path.join(out_dir, "sfx_victory.wav"), samples)

    # Defeat chord
    samples = [0.0] * n
    sad_notes = [(220.0, 0.0), (196.0, 0.45), (174.61, 0.90), (146.83, 1.35)]
    for freq, st_sec in sad_notes:
        st = int(st_sec * SAMPLE_RATE)
        for i in range(n - st):
            t = i / SAMPLE_RATE
            samples[st + i] += 0.38 * math.sin(2 * math.pi * freq * t) * math.exp(-1.8 * t)
    save_wav(os.path.join(out_dir, "sfx_defeat.wav"), samples)


if __name__ == "__main__":
    project_root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    audio_dir = os.path.join(project_root, "Assets", "Resources", "Audio")
    generate_bgm_jiange_war(audio_dir)
    generate_sfx_ram_hit(audio_dir)
    generate_sfx_gate_shatter(audio_dir)
    generate_sfx_wei_charge_shout(audio_dir)
    generate_skill_sfx(audio_dir)
    generate_combat_and_ui_sfx(audio_dir)
    print("All 13 WAV audio assets generated successfully.")
