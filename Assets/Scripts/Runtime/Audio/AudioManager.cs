using System.Collections.Generic;
using UnityEngine;

namespace JiangeTD
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource _bgmSource;
        private readonly List<AudioSource> _sfxSources = new List<AudioSource>();
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();

        public float BgmVolume { get; private set; } = 0.80f;
        public float SfxVolume { get; private set; } = 0.90f;
        public int TotalSfxPlayedCount { get; private set; }

        public AudioSource BgmAudioSource => _bgmSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeSources();
            PreloadAllClips();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitializeSources()
        {
            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.volume = BgmVolume;

            for (int i = 0; i < 8; i++)
            {
                var sfx = gameObject.AddComponent<AudioSource>();
                sfx.loop = false;
                sfx.playOnAwake = false;
                sfx.spatialBlend = 0f;
                _sfxSources.Add(sfx);
            }
        }

        public void PreloadAllClips()
        {
            string[] keys =
            {
                "Audio/bgm_jiange_war",
                "Audio/sfx_ram_hit",
                "Audio/sfx_gate_shatter",
                "Audio/sfx_wei_charge_shout",
                "Audio/sfx_skill_guanyu",
                "Audio/sfx_skill_zhangfei",
                "Audio/sfx_skill_zhaoyun",
                "Audio/sfx_skill_zhugeliang",
                "Audio/sfx_skill_generic",
                "Audio/sfx_arrow_shot",
                "Audio/sfx_melee_clash",
                "Audio/sfx_ui_click",
                "Audio/sfx_victory",
                "Audio/sfx_defeat"
            };
            foreach (var k in keys)
            {
                var clip = Resources.Load<AudioClip>(k);
                if (clip != null) _clipCache[k] = clip;
            }
        }

        public bool HasLoadedClip(string resourcePath)
        {
            if (_clipCache.TryGetValue(resourcePath, out var c) && c != null) return true;
            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null)
            {
                _clipCache[resourcePath] = clip;
                return true;
            }
            return false;
        }

        public void ApplySettings(float bgmVol, float sfxVol)
        {
            BgmVolume = Mathf.Clamp01(bgmVol);
            SfxVolume = Mathf.Clamp01(sfxVol);
            if (_bgmSource != null) _bgmSource.volume = BgmVolume;
        }

        public void StartWarBgm()
        {
            var clip = GetClip("Audio/bgm_jiange_war");
            if (clip == null || _bgmSource == null) return;
            _bgmSource.clip = clip;
            _bgmSource.volume = BgmVolume;
            if (!_bgmSource.isPlaying) _bgmSource.Play();
        }

        public void PlaySfx(string resourcePath, float volumeScale = 1.0f)
        {
            var clip = GetClip(resourcePath);
            if (clip == null) return;

            AudioSource chosen = _sfxSources[0];
            foreach (var src in _sfxSources)
            {
                if (!src.isPlaying)
                {
                    chosen = src;
                    break;
                }
            }
            chosen.volume = SfxVolume * Mathf.Clamp01(volumeScale);
            chosen.PlayOneShot(clip);
            TotalSfxPlayedCount++;
        }

        public void PlayRamHit() => PlaySfx("Audio/sfx_ram_hit", 0.95f);
        public void PlayGateShatter() => PlaySfx("Audio/sfx_gate_shatter", 1.0f);
        public void PlayWeiChargeShout() => PlaySfx("Audio/sfx_wei_charge_shout", 1.0f);
        public void PlayArrowShot() => PlaySfx("Audio/sfx_arrow_shot", 0.45f);
        public void PlayMeleeClash() => PlaySfx("Audio/sfx_melee_clash", 0.40f);
        public void PlayUiClick() => PlaySfx("Audio/sfx_ui_click", 0.75f);
        public void PlayVictory() => PlaySfx("Audio/sfx_victory", 1.0f);
        public void PlayDefeat() => PlaySfx("Audio/sfx_defeat", 1.0f);

        private AudioClip GetClip(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (_clipCache.TryGetValue(resourcePath, out var cached) && cached != null)
                return cached;
            var loaded = Resources.Load<AudioClip>(resourcePath);
            if (loaded != null) _clipCache[resourcePath] = loaded;
            return loaded;
        }
    }
}
