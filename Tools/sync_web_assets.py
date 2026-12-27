"""
Jiange Three Kingdoms TD — Web Asset Sync Tool
Converts Unity Portraits & Audio (BGM, Organic SFX, 20 Neural General Voices)
into lightweight web-ready JPG & MP3 assets inside docs/assets/ for GitHub Pages.

Run whenever you update portraits or audio in Unity:
    python Tools/sync_web_assets.py
"""
import os
import subprocess
import sys
import imageio_ffmpeg

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
PORTRAIT_SRC = os.path.join(ROOT, "Assets", "Resources", "Portraits")
AUDIO_SRC = os.path.join(ROOT, "Assets", "Resources", "Audio")
VOICE_SRC = os.path.join(AUDIO_SRC, "Voice")

WEB_PORTRAITS = os.path.join(ROOT, "docs", "assets", "portraits")
WEB_AUDIO = os.path.join(ROOT, "docs", "assets", "audio")
WEB_VOICES = os.path.join(WEB_AUDIO, "voice")

os.makedirs(WEB_PORTRAITS, exist_ok=True)
os.makedirs(WEB_AUDIO, exist_ok=True)
os.makedirs(WEB_VOICES, exist_ok=True)

FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()

CORE_AUDIO_FILES = [
    ("bgm_jiange_war.wav", "96k", "2"),
    ("bgm_jiange_climax.wav", "96k", "2"),
    ("bgm_victory_triumph.wav", "96k", "2"),
    ("bgm_defeat_elegy.wav", "96k", "2"),
    ("sfx_arrow_shot.wav", "64k", "1"),
    ("sfx_arrow_hit.wav", "64k", "1"),
    ("sfx_heavy_sword.wav", "64k", "1"),
    ("sfx_melee_clash.wav", "64k", "1"),
    ("sfx_ram_hit.wav", "64k", "1"),
    ("sfx_gate_shatter.wav", "80k", "2"),
    ("sfx_wei_charge_shout.wav", "80k", "2"),
    ("sfx_skill_guanyu.wav", "80k", "2"),
    ("sfx_skill_zhangfei.wav", "80k", "2"),
    ("sfx_skill_zhaoyun.wav", "80k", "2"),
    ("sfx_skill_zhugeliang.wav", "80k", "2"),
    ("sfx_skill_generic.wav", "64k", "1"),
    ("sfx_ui_click.wav", "48k", "1"),
    ("sfx_victory.wav", "80k", "2"),
    ("sfx_defeat.wav", "80k", "2"),
]


def run_ffmpeg(args):
    res = subprocess.run(
        [FFMPEG, "-y", "-hide_banner", "-loglevel", "error"] + args,
        capture_output=True,
        text=True,
    )
    if res.returncode != 0:
        raise RuntimeError(f"ffmpeg failed: {res.stderr}")


def sync_portraits():
    count = 0
    for fn in sorted(os.listdir(PORTRAIT_SRC)):
        if not fn.lower().endswith(".png"):
            continue
        src = os.path.join(PORTRAIT_SRC, fn)
        dst = os.path.join(WEB_PORTRAITS, os.path.splitext(fn)[0] + ".jpg")
        run_ffmpeg(["-i", src, "-vf", "scale=256:-2", "-q:v", "4", dst])
        count += 1
    print(f"[WebSync] Synced {count} portraits -> {WEB_PORTRAITS}")


def sync_audio():
    count = 0
    for wav_name, bitrate, channels in CORE_AUDIO_FILES:
        src = os.path.join(AUDIO_SRC, wav_name)
        if not os.path.exists(src):
            print(f"[WebSync] WARN missing {src}")
            continue
        dst = os.path.join(WEB_AUDIO, os.path.splitext(wav_name)[0] + ".mp3")
        run_ffmpeg(["-i", src, "-ac", channels, "-ar", "44100", "-b:a", bitrate, dst])
        count += 1

    vcount = 0
    if os.path.isdir(VOICE_SRC):
        for fn in sorted(os.listdir(VOICE_SRC)):
            if not fn.lower().endswith(".wav"):
                continue
            src = os.path.join(VOICE_SRC, fn)
            dst = os.path.join(WEB_VOICES, os.path.splitext(fn)[0] + ".mp3")
            run_ffmpeg(["-i", src, "-ac", "1", "-ar", "44100", "-b:a", "64k", dst])
            vcount += 1

    print(f"[WebSync] Synced {count} SFX/BGM + {vcount} general voices -> {WEB_AUDIO}")


def report_total_size():
    total = 0
    for root, _, files in os.walk(os.path.join(ROOT, "docs", "assets")):
        for f in files:
            total += os.path.getsize(os.path.join(root, f))
    print(f"[WebSync] Total docs/assets size: {total / (1024 * 1024):.2f} MB")


if __name__ == "__main__":
    sync_portraits()
    sync_audio()
    report_total_size()
    print("=== [WebSync] DONE ===")
