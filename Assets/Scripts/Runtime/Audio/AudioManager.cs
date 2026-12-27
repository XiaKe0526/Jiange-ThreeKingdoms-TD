using System.Collections.Generic;
using UnityEngine;

namespace JiangeTD
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource _bgmSource;
        private AudioSource _bgmCrossfadeSource;
        private AudioSource _voiceSource;
        private readonly List<AudioSource> _prioritySfxSources = new List<AudioSource>();
        private readonly List<AudioSource> _combatSfxSources = new List<AudioSource>();
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, AudioClip[]> _variantCache = new Dictionary<string, AudioClip[]>();
        private readonly Dictionary<string, float> _lastPlayedTime = new Dictionary<string, float>();

        public float BgmVolume { get; private set; } = 0.80f;
        public float SfxVolume { get; private set; } = 0.90f;
        public float VoiceVolume { get; private set; } = 1.00f;
        public int TotalSfxPlayedCount { get; private set; }
        public int TotalVoicePlayedCount { get; private set; }

        public AudioSource BgmAudioSource => _bgmSource;
        public AudioSource VoiceAudioSource => _voiceSource;

        private float _duckRemaining;
        private float _duckTargetMult = 1.0f;
        private float _currentDuckMult = 1.0f;
        private bool _inClimaxBgm;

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

        private void Update()
        {
            if (_bgmSource == null) return;

            if (_duckRemaining > 0f)
            {
                _duckRemaining -= Time.unscaledDeltaTime;
                if (_duckRemaining <= 0f)
                {
                    _duckRemaining = 0f;
                    _duckTargetMult = 1.0f;
                }
            }

            if (Mathf.Abs(_currentDuckMult - _duckTargetMult) > 0.002f)
            {
                float speed = _duckTargetMult < _currentDuckMult ? 10.0f : 3.2f;
                _currentDuckMult = Mathf.MoveTowards(_currentDuckMult, _duckTargetMult, Time.unscaledDeltaTime * speed);
                _bgmSource.volume = BgmVolume * _currentDuckMult;
            }
        }

        private void InitializeSources()
        {
            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.priority = 0;
            _bgmSource.volume = BgmVolume;

            _bgmCrossfadeSource = gameObject.AddComponent<AudioSource>();
            _bgmCrossfadeSource.loop = true;
            _bgmCrossfadeSource.playOnAwake = false;
            _bgmCrossfadeSource.spatialBlend = 0f;
            _bgmCrossfadeSource.priority = 1;
            _bgmCrossfadeSource.volume = 0f;

            _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.loop = false;
            _voiceSource.playOnAwake = false;
            _voiceSource.spatialBlend = 0f;
            _voiceSource.priority = 16;
            _voiceSource.volume = VoiceVolume;

            // 4 high-priority channels reserved for General Skills, Gate Shatter, Ram Hits, Victory/Defeat
            for (int i = 0; i < 4; i++)
            {
                var src = CreateSfxChildSource($"PrioritySfx_{i}", 32, false);
                _prioritySfxSources.Add(src);
            }

            // 10 spatial-capable channels for high-frequency Arrows, Heavy Swords & Melee Clashes
            for (int i = 0; i < 10; i++)
            {
                var src = CreateSfxChildSource($"CombatSfx_{i}", 128, true);
                _combatSfxSources.Add(src);
            }
        }

        private AudioSource CreateSfxChildSource(string childName, int priority, bool allowSpatial)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = false;
            src.playOnAwake = false;
            src.priority = priority;
            src.spatialBlend = allowSpatial ? 0.60f : 0f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 14f;
            src.maxDistance = 75f;
            return src;
        }

        public void PreloadAllClips()
        {
            string[] keys =
            {
                "Audio/bgm_jiange_war",
                "Audio/bgm_jiange_climax",
                "Audio/bgm_victory_triumph",
                "Audio/bgm_defeat_elegy",
                "Audio/bgm_jiange_prep",
                "Audio/sfx_ram_hit",
                "Audio/sfx_gate_shatter",
                "Audio/sfx_wei_charge_shout",
                "Audio/sfx_skill_guanyu",
                "Audio/sfx_skill_zhangfei",
                "Audio/sfx_skill_zhaoyun",
                "Audio/sfx_skill_zhugeliang",
                "Audio/sfx_skill_generic",
                "Audio/sfx_arrow_shot",
                "Audio/sfx_arrow_hit",
                "Audio/sfx_melee_clash",
                "Audio/sfx_heavy_sword",
                "Audio/sfx_ui_click",
                "Audio/sfx_victory",
                "Audio/sfx_defeat"
            };
            foreach (var k in keys)
            {
                var clip = Resources.Load<AudioClip>(k);
                if (clip != null) _clipCache[k] = clip;
            }

            // Preload any optional numbered variants (_01.._04) dropped in by the user (e.g. Lyria / SFX pack)
            CacheVariants("Audio/sfx_arrow_shot");
            CacheVariants("Audio/sfx_arrow_hit");
            CacheVariants("Audio/sfx_melee_clash");
            CacheVariants("Audio/sfx_heavy_sword");
            CacheVariants("Audio/sfx_ram_hit");

            // Preload per-general dedicated SFX & Voice clips if present
            foreach (var g in GeneralDatabase.ShuGenerals) PreloadGeneralClips(g);
            foreach (var g in GeneralDatabase.WeiGenerals) PreloadGeneralClips(g);
        }

        private void PreloadGeneralClips(GeneralDefinition g)
        {
            if (g == null) return;
            GetClip($"Audio/sfx_skill_{g.id}");
            GetClip(g.skillSfxResource);
            GetClip(g.skillVoiceResource);
        }

        private void CacheVariants(string basePath)
        {
            var list = new List<AudioClip>();
            var baseClip = GetClip(basePath);
            if (baseClip != null) list.Add(baseClip);
            for (int i = 1; i <= 4; i++)
            {
                var variant = GetClip($"{basePath}_{i:D2}");
                if (variant != null) list.Add(variant);
            }
            if (list.Count > 0)
                _variantCache[basePath] = list.ToArray();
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
            ApplySettings(bgmVol, sfxVol, VoiceVolume);
        }

        public void ApplySettings(float bgmVol, float sfxVol, float voiceVol)
        {
            BgmVolume = Mathf.Clamp01(bgmVol);
            SfxVolume = Mathf.Clamp01(sfxVol);
            VoiceVolume = Mathf.Clamp01(voiceVol);
            if (_bgmSource != null)
                _bgmSource.volume = BgmVolume * (_duckRemaining > 0f ? _currentDuckMult : 1.0f);
            if (_voiceSource != null)
                _voiceSource.volume = VoiceVolume;
        }

        public void StartWarBgm()
        {
            _inClimaxBgm = false;
            var clip = GetClip("Audio/bgm_jiange_war");
            if (clip == null || _bgmSource == null) return;
            if (_bgmSource.clip != clip) _bgmSource.clip = clip;
            _currentDuckMult = 1.0f;
            _duckTargetMult = 1.0f;
            _duckRemaining = 0f;
            _bgmSource.volume = BgmVolume;
            if (IntroVideoController.Instance != null && IntroVideoController.Instance.IsShowing)
                return;
            if (!_bgmSource.isPlaying) _bgmSource.Play();
        }

        /// <summary>
        /// Switches to climax BGM (Audio/bgm_jiange_climax) when the City Gate breaches if that asset exists.
        /// </summary>
        public void SwitchToGateBreachClimaxBgm()
        {
            if (_inClimaxBgm || _bgmSource == null) return;
            var climaxClip = GetClip("Audio/bgm_jiange_climax");
            if (climaxClip == null) return;
            _inClimaxBgm = true;
            _bgmSource.clip = climaxClip;
            _bgmSource.volume = BgmVolume * _currentDuckMult;
            if (IntroVideoController.Instance == null || !IntroVideoController.Instance.IsShowing)
                _bgmSource.Play();
        }

        public void TriggerBgmDuck(float durationSeconds = 1.45f, float duckRatio = 0.45f)
        {
            _duckRemaining = Mathf.Max(_duckRemaining, durationSeconds);
            _duckTargetMult = Mathf.Min(_duckTargetMult, Mathf.Clamp(duckRatio, 0.20f, 0.90f));
        }

        public void PlaySfx(string resourcePath, float volumeScale = 1.0f)
        {
            PlaySfxInternal(resourcePath, volumeScale, Vector3.zero, false, true, 1.0f, 1.0f, 0f);
        }

        public void PlaySfxAt(
            string resourcePath,
            Vector3 worldPos,
            float volumeScale = 1.0f,
            bool highPriority = false,
            float pitchMin = 0.93f,
            float pitchMax = 1.07f,
            float minIntervalSeconds = 0f)
        {
            PlaySfxInternal(resourcePath, volumeScale, worldPos, !highPriority, highPriority, pitchMin, pitchMax, minIntervalSeconds);
        }

        private void PlaySfxInternal(
            string resourcePath,
            float volumeScale,
            Vector3 worldPos,
            bool useSpatialPos,
            bool highPriority,
            float pitchMin,
            float pitchMax,
            float minIntervalSeconds)
        {
            if (string.IsNullOrEmpty(resourcePath)) return;

            // Per-key throttling prevents audio clipping when 30+ units fire simultaneously
            if (minIntervalSeconds > 0f)
            {
                float now = Time.unscaledTime;
                if (_lastPlayedTime.TryGetValue(resourcePath, out float prev) && (now - prev) < minIntervalSeconds)
                    return;
                _lastPlayedTime[resourcePath] = now;
            }

            AudioClip clip = GetRandomVariantOrClip(resourcePath);
            if (clip == null) return;

            var pool = highPriority ? _prioritySfxSources : _combatSfxSources;
            if (pool.Count == 0) return;

            AudioSource chosen = pool[0];
            for (int i = 0; i < pool.Count; i++)
            {
                if (!pool[i].isPlaying)
                {
                    chosen = pool[i];
                    break;
                }
            }

            if (useSpatialPos)
            {
                chosen.transform.position = worldPos;
                chosen.spatialBlend = 0.55f;
            }
            else
            {
                chosen.transform.localPosition = Vector3.zero;
                chosen.spatialBlend = 0f;
            }

            chosen.pitch = (Mathf.Approximately(pitchMin, pitchMax)) ? pitchMin : Random.Range(pitchMin, pitchMax);
            float jitter = highPriority ? 1.0f : Random.Range(0.90f, 1.0f);
            chosen.volume = SfxVolume * Mathf.Clamp01(volumeScale) * jitter;
            chosen.PlayOneShot(clip);
            TotalSfxPlayedCount++;
        }

        /// <summary>
        /// Plays a General's skill SFX (preferring per-general clip Audio/sfx_skill_<id>) plus optional Voice-Over
        /// (Audio/Voice/vo_<id>), while ducking BGM so the heroic moment cuts through clearly.
        /// </summary>
        public void PlayGeneralSkillAudio(GeneralDefinition def, Vector3 worldPos)
        {
            if (def == null) return;

            // 1. Duck BGM briefly so Skill SFX + General Voice stands out
            TriggerBgmDuck(1.65f, 0.42f);

            // 2. Play dedicated per-general SFX if dropped in Resources, else fall back to configured skillSfxResource
            string perGeneralSfx = $"Audio/sfx_skill_{def.id}";
            string sfxToPlay = HasLoadedClip(perGeneralSfx) ? perGeneralSfx : def.skillSfxResource;
            if (string.IsNullOrEmpty(sfxToPlay) || !HasLoadedClip(sfxToPlay))
                sfxToPlay = "Audio/sfx_skill_generic";

            PlaySfxInternal(sfxToPlay, 1.0f, worldPos, false, true, 0.97f, 1.03f, 0f);

            // 3. Play General Voice Line if present (Audio/Voice/vo_shu_guanyu, etc.)
            if (!string.IsNullOrEmpty(def.skillVoiceResource))
            {
                PlayVoice(def.skillVoiceResource, 1.0f);
            }
        }

        public bool PlayVoice(string resourcePath, float volumeScale = 1.0f)
        {
            if (_voiceSource == null || string.IsNullOrEmpty(resourcePath)) return false;
            var clip = GetClip(resourcePath);
            if (clip == null) return false;

            TriggerBgmDuck(Mathf.Clamp(clip.length + 0.35f, 1.2f, 3.5f), 0.38f);
            _voiceSource.Stop();
            _voiceSource.clip = clip;
            _voiceSource.pitch = 1.0f;
            _voiceSource.volume = VoiceVolume * Mathf.Clamp01(volumeScale);
            _voiceSource.Play();
            TotalVoicePlayedCount++;
            return true;
        }

        public void PlayRamHit() => PlayRamHit(Vector3.zero);
        public void PlayRamHit(Vector3 worldPos)
        {
            TriggerBgmDuck(0.75f, 0.65f);
            PlaySfxInternal("Audio/sfx_ram_hit", 0.98f, worldPos, worldPos != Vector3.zero, true, 0.92f, 1.06f, 0f);
        }

        public void PlayGateShatter()
        {
            TriggerBgmDuck(2.8f, 0.35f);
            PlaySfxInternal("Audio/sfx_gate_shatter", 1.0f, Vector3.zero, false, true, 0.98f, 1.02f, 0f);
            SwitchToGateBreachClimaxBgm();
        }

        public void PlayWeiChargeShout()
        {
            TriggerBgmDuck(2.4f, 0.40f);
            PlaySfxInternal("Audio/sfx_wei_charge_shout", 1.0f, Vector3.zero, false, true, 0.98f, 1.03f, 0f);
        }

        public void PlayArrowShot() => PlayArrowShot(Vector3.zero);
        public void PlayArrowShot(Vector3 worldPos)
        {
            PlaySfxInternal("Audio/sfx_arrow_shot", 0.66f, worldPos, worldPos != Vector3.zero, false, 0.90f, 1.12f, 0.065f);
        }

        public void PlayArrowImpact(Vector3 worldPos)
        {
            string key = HasLoadedClip("Audio/sfx_arrow_hit") ? "Audio/sfx_arrow_hit" : null;
            if (key != null)
            {
                PlaySfxInternal(key, 0.72f, worldPos, true, false, 0.90f, 1.10f, 0.065f);
            }
        }

        public void PlayMeleeClash() => PlayMeleeClash(Vector3.zero);
        public void PlayMeleeClash(Vector3 worldPos)
        {
            PlaySfxInternal("Audio/sfx_melee_clash", 0.48f, worldPos, worldPos != Vector3.zero, false, 0.88f, 1.12f, 0.075f);
        }

        public void PlayHeavySwordClash(Vector3 worldPos)
        {
            if (HasLoadedClip("Audio/sfx_heavy_sword"))
            {
                PlaySfxInternal("Audio/sfx_heavy_sword", 0.66f, worldPos, worldPos != Vector3.zero, false, 0.88f, 1.08f, 0.085f);
            }
            else
            {
                // Lower-pitched fallback gives heavier broadsword/glaive weight immediately
                PlaySfxInternal("Audio/sfx_melee_clash", 0.60f, worldPos, worldPos != Vector3.zero, false, 0.72f, 0.86f, 0.085f);
            }
        }

        public void PlayUiClick() => PlaySfxInternal("Audio/sfx_ui_click", 0.75f, Vector3.zero, false, true, 0.97f, 1.04f, 0f);
        public void PlayVictory()
        {
            TriggerBgmDuck(2.0f, 0.45f);
            PlaySfxInternal("Audio/sfx_victory", 1.0f, Vector3.zero, false, true, 1.0f, 1.0f, 0f);
            SwitchResultBgm("Audio/bgm_victory_triumph");
        }

        public void PlayDefeat()
        {
            TriggerBgmDuck(2.0f, 0.45f);
            PlaySfxInternal("Audio/sfx_defeat", 1.0f, Vector3.zero, false, true, 1.0f, 1.0f, 0f);
            SwitchResultBgm("Audio/bgm_defeat_elegy");
        }

        private void SwitchResultBgm(string resourcePath)
        {
            if (_bgmSource == null) return;
            var clip = GetClip(resourcePath);
            if (clip == null) return;
            _inClimaxBgm = false;
            _bgmSource.clip = clip;
            _bgmSource.loop = true;
            _bgmSource.volume = BgmVolume * _currentDuckMult;
            if (IntroVideoController.Instance == null || !IntroVideoController.Instance.IsShowing)
                _bgmSource.Play();
        }

        private AudioClip GetRandomVariantOrClip(string resourcePath)
        {
            if (_variantCache.TryGetValue(resourcePath, out var variants) && variants != null && variants.Length > 0)
            {
                return variants[Random.Range(0, variants.Length)];
            }
            return GetClip(resourcePath);
        }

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
