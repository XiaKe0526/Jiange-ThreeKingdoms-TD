using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace JiangeTD
{
    /// <summary>
    /// Plays the StreamingAssets intro cinematic via Unity VideoPlayer with pause, mute,
    /// skip, progress display, and WebGL autoplay-policy fallback controls.
    /// </summary>
    public class IntroVideoController : MonoBehaviour
    {
        public static IntroVideoController Instance { get; private set; }

        public const string VideoFileName = "JiangeIntro.mp4";

        public GameObject ModalPanel { get; private set; }
        public bool IsShowing => ModalPanel != null && ModalPanel.activeSelf;
        public bool IsPaused { get; private set; }
        public bool IsMuted { get; private set; }

        private VideoPlayer _videoPlayer;
        private AudioSource _videoAudioSource;
        private RenderTexture _renderTexture;
        private RawImage _videoRawImage;
        private AspectRatioFitter _aspectFitter;

        private Text _titleText;
        private Text _statusText;
        private Text _timeText;
        private Text _pauseBtnText;
        private Text _muteBtnText;
        private Text _skipBtnText;
        private Image _progressFill;
        private GameObject _clickToPlayOverlay;
        private Text _clickToPlayText;

        private Font _titleFont;
        private Font _bodyFont;
        private bool _wasBgmPlayingBeforeIntro;
        private bool _isPrepared;
        private float _prepareWaitTimer;
        private bool _triedMutedWebFallback;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            CleanupRenderTexture();
        }

        public void Initialize(Transform canvasRoot, Font titleFont, Font bodyFont, bool autoPlayOnStart)
        {
            _titleFont = titleFont;
            _bodyFont = bodyFont;

            BuildOverlayUI(canvasRoot);
            SetupVideoPlayer();

            if (autoPlayOnStart && !Application.isBatchMode)
            {
                OpenAndPlay();
            }
            else
            {
                ModalPanel.SetActive(false);
            }
        }

        public void OpenAndPlay()
        {
            if (ModalPanel == null || _videoPlayer == null) return;

            PauseGameBgmForIntro();

            ModalPanel.SetActive(true);
            ModalPanel.transform.SetAsLastSibling();

            IsPaused = false;
            _isPrepared = false;
            _prepareWaitTimer = 0f;
            _triedMutedWebFallback = false;

            if (_clickToPlayOverlay != null) _clickToPlayOverlay.SetActive(false);
            if (_progressFill != null) _progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);

            string baseUrl = Application.streamingAssetsPath.TrimEnd('/', '\\');
            string videoUrl = baseUrl + "/" + VideoFileName;

            _videoPlayer.Stop();
            _videoPlayer.source = VideoSource.Url;
            _videoPlayer.url = videoUrl;
            SyncAudioVolume();
            _videoPlayer.Prepare();

            RefreshLabels();
        }

        public void TogglePause()
        {
            if (_videoPlayer == null || !IsShowing) return;

            AudioManager.Instance?.PlayUiClick();
            if (!_isPrepared)
            {
                _videoPlayer.Play();
                return;
            }

            if (_videoPlayer.isPlaying)
            {
                _videoPlayer.Pause();
                IsPaused = true;
            }
            else
            {
                _videoPlayer.Play();
                IsPaused = false;
                if (_clickToPlayOverlay != null) _clickToPlayOverlay.SetActive(false);
            }
            RefreshLabels();
        }

        public void ToggleMute()
        {
            if (_videoPlayer == null) return;
            AudioManager.Instance?.PlayUiClick();
            SetMuted(!IsMuted);
            RefreshLabels();
        }

        public void CloseAndSkip()
        {
            if (_videoPlayer != null && (_videoPlayer.isPlaying || _videoPlayer.isPaused || _isPrepared))
            {
                _videoPlayer.Stop();
            }
            IsPaused = false;
            _isPrepared = false;

            if (ModalPanel != null)
                ModalPanel.SetActive(false);

            ResumeGameBgmAfterIntro();
        }

        public void RefreshLabels()
        {
            bool en = PlayerProgressionManager.Instance == null || PlayerProgressionManager.Instance.State.useEnglish;

            if (_titleText != null)
                _titleText.text = en
                    ? "Jiange: Three Kingdoms — Intro Cinematic"
                    : "剑阁风云：三国战略塔防 — 开场动画";

            if (_pauseBtnText != null)
                _pauseBtnText.text = IsPaused
                    ? (en ? "▶ Resume" : "▶ 继续")
                    : (en ? "⏸ Pause" : "⏸ 暂停");

            if (_muteBtnText != null)
                _muteBtnText.text = IsMuted
                    ? (en ? "🔇 Unmute" : "🔇 取消静音")
                    : (en ? "🔊 Mute" : "🔊 静音");

            if (_skipBtnText != null)
                _skipBtnText.text = en ? "Skip >>" : "跳过 >>";

            if (_clickToPlayText != null)
                _clickToPlayText.text = en ? "▶ Click to Play Intro Video" : "▶ 点击播放开场动画";

            if (_statusText != null)
            {
                if (!_isPrepared)
                    _statusText.text = en ? "Loading StreamingAssets video..." : "正在加载开场视频...";
                else if (IsPaused)
                    _statusText.text = en ? "Paused" : "已暂停";
                else
                    _statusText.text = en ? "Playing" : "正在播放";
            }
        }

        private void Update()
        {
            if (!IsShowing || _videoPlayer == null) return;

            var bgm = AudioManager.Instance != null ? AudioManager.Instance.BgmAudioSource : null;
            if (bgm != null && bgm.isPlaying)
            {
                _wasBgmPlayingBeforeIntro = true;
                bgm.Pause();
            }

            if (!_isPrepared)
            {
                _prepareWaitTimer += Time.unscaledDeltaTime;
                if (_prepareWaitTimer > 6.0f && _clickToPlayOverlay != null && !_clickToPlayOverlay.activeSelf)
                {
                    _clickToPlayOverlay.SetActive(true);
                }
                return;
            }

            double len = _videoPlayer.length;
            double cur = _videoPlayer.time;
            if (len > 0.01)
            {
                if (_progressFill != null)
                    _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)(cur / len)), 1f);
                if (_timeText != null)
                    _timeText.text = $"{FormatTime(cur)} / {FormatTime(len)}";
            }

            // WebGL browsers may block unmuted autoplay before first user gesture.
            if (!IsPaused && !_videoPlayer.isPlaying && !_triedMutedWebFallback && cur < 0.05)
            {
                _prepareWaitTimer += Time.unscaledDeltaTime;
                if (_prepareWaitTimer > 0.75f)
                {
                    _triedMutedWebFallback = true;
                    SetMuted(true);
                    _videoPlayer.Play();
                    if (!_videoPlayer.isPlaying && _clickToPlayOverlay != null)
                    {
                        _clickToPlayOverlay.SetActive(true);
                    }
                    RefreshLabels();
                }
            }
        }

        private void SetupVideoPlayer()
        {
            _renderTexture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            _renderTexture.Create();
            if (_videoRawImage != null)
                _videoRawImage.texture = _renderTexture;

            _videoPlayer = gameObject.AddComponent<VideoPlayer>();
            _videoPlayer.playOnAwake = false;
            _videoPlayer.isLooping = false;
            _videoPlayer.waitForFirstFrame = true;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.targetTexture = _renderTexture;
            _videoPlayer.aspectRatio = VideoAspectRatio.FitInside;

#if UNITY_WEBGL && !UNITY_EDITOR
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
#else
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _videoAudioSource = gameObject.AddComponent<AudioSource>();
            _videoAudioSource.playOnAwake = false;
            _videoAudioSource.loop = false;
            _videoAudioSource.spatialBlend = 0f;
            _videoPlayer.EnableAudioTrack(0, true);
            _videoPlayer.SetTargetAudioSource(0, _videoAudioSource);
#endif

            _videoPlayer.prepareCompleted += OnVideoPrepared;
            _videoPlayer.loopPointReached += OnVideoCompleted;
            _videoPlayer.errorReceived += OnVideoError;
        }

        private void OnVideoPrepared(VideoPlayer vp)
        {
            _isPrepared = true;
            _prepareWaitTimer = 0f;
            if (vp.width > 0 && vp.height > 0 && _aspectFitter != null)
                _aspectFitter.aspectRatio = (float)vp.width / vp.height;

            SyncAudioVolume();
            vp.Play();
            IsPaused = false;
            RefreshLabels();
        }

        private void OnVideoCompleted(VideoPlayer vp)
        {
            CloseAndSkip();
        }

        private void OnVideoError(VideoPlayer vp, string message)
        {
            Debug.LogWarning($"[IntroVideoController] VideoPlayer error: {message}");
            if (_statusText != null)
            {
                bool en = PlayerProgressionManager.Instance == null || PlayerProgressionManager.Instance.State.useEnglish;
                _statusText.text = en ? "Video playback unavailable — click Skip" : "视频无法播放，请点击跳过";
            }
            if (_clickToPlayOverlay != null)
                _clickToPlayOverlay.SetActive(true);
        }

        private void SetMuted(bool muted)
        {
            IsMuted = muted;
            if (_videoAudioSource != null)
                _videoAudioSource.mute = muted;
            if (_videoPlayer != null)
            {
                try { _videoPlayer.SetDirectAudioMute(0, muted); } catch { }
            }
        }

        private void SyncAudioVolume()
        {
            float vol = PlayerProgressionManager.Instance != null
                ? PlayerProgressionManager.Instance.State.bgmVolume
                : 0.8f;
            if (_videoAudioSource != null)
            {
                _videoAudioSource.volume = vol;
                _videoAudioSource.mute = IsMuted;
            }
            if (_videoPlayer != null)
            {
                try
                {
                    _videoPlayer.SetDirectAudioVolume(0, vol);
                    _videoPlayer.SetDirectAudioMute(0, IsMuted);
                }
                catch { }
            }
        }

        private void PauseGameBgmForIntro()
        {
            var bgm = AudioManager.Instance != null ? AudioManager.Instance.BgmAudioSource : null;
            if (bgm != null && bgm.isPlaying)
            {
                _wasBgmPlayingBeforeIntro = true;
                bgm.Pause();
            }
            else
            {
                _wasBgmPlayingBeforeIntro = false;
            }
        }

        private void ResumeGameBgmAfterIntro()
        {
            var am = AudioManager.Instance;
            if (am == null) return;
            var bgm = am.BgmAudioSource;
            if (_wasBgmPlayingBeforeIntro && bgm != null)
            {
                bgm.UnPause();
            }
            else if (bgm != null && !bgm.isPlaying)
            {
                am.StartWarBgm();
            }
            _wasBgmPlayingBeforeIntro = false;
        }

        private void CleanupRenderTexture()
        {
            if (_videoPlayer != null)
            {
                _videoPlayer.prepareCompleted -= OnVideoPrepared;
                _videoPlayer.loopPointReached -= OnVideoCompleted;
                _videoPlayer.errorReceived -= OnVideoError;
                _videoPlayer.targetTexture = null;
            }
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
                _renderTexture = null;
            }
        }

        private static string FormatTime(double seconds)
        {
            if (seconds < 0) seconds = 0;
            int total = Mathf.FloorToInt((float)seconds);
            return $"{total / 60:00}:{total % 60:00}";
        }

        private void BuildOverlayUI(Transform parent)
        {
            Color colGold = new Color(0.82f, 0.67f, 0.36f, 1.0f);
            Color colBrightGold = new Color(0.96f, 0.84f, 0.52f, 1.0f);
            Color colCrimson = new Color(0.52f, 0.13f, 0.11f, 0.96f);
            Color colBtnBg = new Color(0.13f, 0.145f, 0.18f, 0.96f);
            Color colWhite = new Color(0.91f, 0.90f, 0.87f, 1.0f);

            var modalGo = new GameObject("IntroVideoModal");
            var modalRt = modalGo.AddComponent<RectTransform>();
            modalRt.SetParent(parent, false);
            Stretch(modalRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bg = modalGo.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.025f, 0.035f, 0.97f);
            ModalPanel = modalGo;

            // Header bar
            var header = CreateBox("IntroHeader", modalGo.transform, new Color(0.05f, 0.055f, 0.07f, 0.95f), colGold);
            Stretch(header.rectTransform, new Vector2(0.04f, 0.89f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);

            _titleText = CreateLabel("IntroTitle", header.transform, "Jiange: Three Kingdoms — Intro Cinematic", _titleFont, 26, colBrightGold, TextAnchor.MiddleLeft);
            Stretch(_titleText.rectTransform, new Vector2(0.02f, 0f), new Vector2(0.75f, 1f), Vector2.zero, Vector2.zero);

            _statusText = CreateLabel("IntroStatus", header.transform, "Loading...", _bodyFont, 18, colWhite, TextAnchor.MiddleRight);
            Stretch(_statusText.rectTransform, new Vector2(0.75f, 0f), new Vector2(0.98f, 1f), Vector2.zero, Vector2.zero);

            // 16:9 Video Frame
            var frameBox = CreateBox("VideoFrameContainer", modalGo.transform, Color.black, colGold);
            Stretch(frameBox.rectTransform, new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.87f), Vector2.zero, Vector2.zero);

            var rawGo = new GameObject("VideoSurface");
            var rawRt = rawGo.AddComponent<RectTransform>();
            rawRt.SetParent(frameBox.transform, false);
            Stretch(rawRt, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            _videoRawImage = rawGo.AddComponent<RawImage>();
            _videoRawImage.color = Color.white;
            _aspectFitter = rawGo.AddComponent<AspectRatioFitter>();
            _aspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            _aspectFitter.aspectRatio = 16f / 9f;

            // Click-to-play overlay (shown if WebGL autoplay is blocked or on error)
            var ctpImg = CreateBox("ClickToPlayOverlay", frameBox.transform, new Color(0f, 0f, 0f, 0.65f), colBrightGold);
            Stretch(ctpImg.rectTransform, new Vector2(0.30f, 0.40f), new Vector2(0.70f, 0.60f), Vector2.zero, Vector2.zero);
            var ctpBtn = ctpImg.gameObject.AddComponent<Button>();
            ctpBtn.targetGraphic = ctpImg;
            ctpBtn.onClick.AddListener(() =>
            {
                _clickToPlayOverlay.SetActive(false);
                SetMuted(false);
                _videoPlayer?.Play();
                IsPaused = false;
                RefreshLabels();
            });
            _clickToPlayText = CreateLabel("Label", ctpImg.transform, "▶ Click to Play Intro Video", _titleFont, 24, colBrightGold, TextAnchor.MiddleCenter);
            Stretch(_clickToPlayText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _clickToPlayOverlay = ctpImg.gameObject;
            _clickToPlayOverlay.SetActive(false);

            // Bottom Control Bar (Progress + Pause + Mute + Skip)
            var footer = CreateBox("IntroControlsBar", modalGo.transform, new Color(0.05f, 0.055f, 0.07f, 0.96f), colGold);
            Stretch(footer.rectTransform, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.12f), Vector2.zero, Vector2.zero);

            // Progress track
            var track = CreateBox("ProgressTrack", footer.transform, new Color(0.14f, 0.15f, 0.18f, 1f), colGold);
            Stretch(track.rectTransform, new Vector2(0.02f, 0.36f), new Vector2(0.54f, 0.64f), Vector2.zero, Vector2.zero);

            var fillGo = new GameObject("ProgressFill");
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.SetParent(track.transform, false);
            Stretch(fillRt, Vector2.zero, new Vector2(0f, 1f), new Vector2(2, 2), new Vector2(-2, -2));
            _progressFill = fillGo.AddComponent<Image>();
            _progressFill.color = colBrightGold;

            _timeText = CreateLabel("TimeLabel", footer.transform, "00:00 / 00:12", _bodyFont, 18, colWhite, TextAnchor.MiddleCenter);
            Stretch(_timeText.rectTransform, new Vector2(0.55f, 0.15f), new Vector2(0.66f, 0.85f), Vector2.zero, Vector2.zero);

            var pauseBtn = CreateControlButton("BtnVideoPause", footer.transform, "⏸ Pause", colBtnBg, colGold, colBrightGold, _bodyFont, 18, TogglePause);
            Stretch(pauseBtn.GetComponent<RectTransform>(), new Vector2(0.67f, 0.16f), new Vector2(0.775f, 0.84f), Vector2.zero, Vector2.zero);
            _pauseBtnText = pauseBtn.GetComponentInChildren<Text>();

            var muteBtn = CreateControlButton("BtnVideoMute", footer.transform, "🔊 Mute", colBtnBg, colGold, colBrightGold, _bodyFont, 18, ToggleMute);
            Stretch(muteBtn.GetComponent<RectTransform>(), new Vector2(0.785f, 0.16f), new Vector2(0.885f, 0.84f), Vector2.zero, Vector2.zero);
            _muteBtnText = muteBtn.GetComponentInChildren<Text>();

            var skipBtn = CreateControlButton("BtnVideoSkip", footer.transform, "Skip >>", colCrimson, colBrightGold, colBrightGold, _titleFont, 20, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                CloseAndSkip();
            });
            Stretch(skipBtn.GetComponent<RectTransform>(), new Vector2(0.895f, 0.14f), new Vector2(0.985f, 0.86f), Vector2.zero, Vector2.zero);
            _skipBtnText = skipBtn.GetComponentInChildren<Text>();
        }

        private static Image CreateBox(string name, Transform parent, Color bg, Color border)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(border.r, border.g, border.b, 0.65f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);
            return img;
        }

        private static Text CreateLabel(string name, Transform parent, string text, Font font, int size, Color col, TextAnchor align)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = text;
            txt.fontSize = size;
            txt.color = col;
            txt.alignment = align;
            return txt;
        }

        private static Button CreateControlButton(string name, Transform parent, string label, Color bg, Color border, Color textCol, Font font, int size, Action onClick)
        {
            var img = CreateBox(name, parent, bg, border);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var txt = CreateLabel("Label", img.transform, label, font, size, textCol, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return btn;
        }

        private static void Stretch(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
        }
    }
}
