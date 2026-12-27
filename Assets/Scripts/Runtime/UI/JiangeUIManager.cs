using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JiangeTD
{
    public class JiangeUIManager : MonoBehaviour
    {
        public static JiangeUIManager Instance { get; private set; }

        // Dark Wuxia (Black Myth: Wukong / Where Winds Meet / Phantom Blade Zero) Color Palette
        private static readonly Color ColInkBg = new Color(0.055f, 0.062f, 0.078f, 0.94f);
        private static readonly Color ColCardSlate = new Color(0.10f, 0.115f, 0.145f, 0.95f);
        private static readonly Color ColCardSelected = new Color(0.18f, 0.15f, 0.09f, 0.98f);
        private static readonly Color ColAntiqueGold = new Color(0.82f, 0.67f, 0.36f, 1.0f);
        private static readonly Color ColBrightGold = new Color(0.96f, 0.84f, 0.52f, 1.0f);
        private static readonly Color ColCrimsonSeal = new Color(0.52f, 0.13f, 0.11f, 0.96f);
        private static readonly Color ColColdWhite = new Color(0.91f, 0.90f, 0.87f, 1.0f);
        private static readonly Color ColMutedAsh = new Color(0.60f, 0.60f, 0.58f, 1.0f);

        public Canvas RootCanvas { get; private set; }
        public GameObject PrepScreenPanel { get; private set; }
        public GameObject SettingsModalPanel { get; private set; }
        public GameObject BattleHudPanel { get; private set; }
        public GameObject SkillCutInPanel { get; private set; }
        public GameObject ResultModalPanel { get; private set; }
        public GameObject HeritageModalPanel { get; private set; }
        public GameObject QuitConfirmModalPanel { get; private set; }
        public GameObject DifficultySuggestModalPanel { get; private set; }

        public bool IsCutInShowing => SkillCutInPanel != null && SkillCutInPanel.activeSelf;
        public string LastCutInBattleCry { get; private set; } = "";

        private Font _titleFont;
        private Font _bodyFont;
        private readonly Dictionary<string, Sprite> _portraitCache = new Dictionary<string, Sprite>();

        // Top Bar Labels
        private Text _resourceText;
        private Text _difficultyBadgeText;
        private Text _gateAndWaveStatusText;
        private Text _prepBtnText;
        private Text _speedBtnText;
        private Text _pauseBtnText;
        private Text _langBtnText;

        // Prep Screen Widgets
        private Text _prepHeaderText;
        private Text _prepSubText;
        private Text _introReplayBtnText;
        private Text _heritageBtnText;
        private Text _heritageTitleText;
        private Text _heritageBodyText;
        private Text _heritageCloseBtnText;
        private IntroVideoController _introVideo;
        private Text _leftUpgradeHeaderText;
        private Text _counterInfoText;
        private Text _rightGeneralsHeaderText;
        private Text _startBattleBtnText;
        private Text _atkUpgradeBtnText;
        private Text _defUpgradeBtnText;
        private Text _hpUpgradeBtnText;
        private Text _armyExpandBtnText;
        private Button _atkUpgradeBtn;
        private Button _defUpgradeBtn;
        private Button _hpUpgradeBtn;
        private Button _armyExpandBtn;
        private Text _atkUpgradeInfoText;
        private Text _defUpgradeInfoText;
        private Text _hpUpgradeInfoText;
        private Text _armyExpandInfoText;
        private Text _selectedDetailText;
        private readonly List<GeneralCardWidgets> _shuCardWidgets = new List<GeneralCardWidgets>();
        private readonly DeploySlotWidgets[] _deploySlots = new DeploySlotWidgets[3];
        private readonly Button[] _levelButtons = new Button[3];
        private readonly Image[] _levelLockIcons = new Image[3];
        private readonly Button[] _prepDiffButtons = new Button[3];
        private Text _prepDiffHeaderText;
        private Text _prepDiffDescText;
        private int _activeDeploySlotIndex = -1;
        private string _inspectedGeneralId = "shu_guanyu";

        // Clash Royale Drag-and-Drop General Reorder / Equip State
        private RectTransform _dragGhostRect;
        private Image _dragGhostPortrait;
        private Text _dragGhostName;
        private Outline _dragGhostOutline;
        private bool _isDraggingGeneral;
        private string _dragGeneralId;
        private int _dragSourceSlot = -1;
        private float _emptySlotWarnTimer;

        private class DeploySlotWidgets
        {
            public RectTransform rect;
            public Image bg;
            public Outline outline;
            public Image portrait;
            public Text plusSignText;
            public Text nameText;
            public Text slotBadgeText;
        }

        // Battle HUD Widgets
        private Text _weiHudHeaderText;
        private Text _shuHudHeaderText;
        private Text _camHintText;
        private Text _grainCounterText;
        private readonly Button[] _deployTroopButtons = new Button[4];
        private readonly Outline[] _deployTroopOutlines = new Outline[4];
        private readonly Text[] _deployTroopLabels = new Text[4];
        private GameObject _waveIntelBanner;
        private Text _waveIntelText;
        private Coroutine _waveIntelCoroutine;
        private readonly List<HudSkillSlotWidgets> _hudSkillSlots = new List<HudSkillSlotWidgets>();
        private readonly List<Image> _weiGeneralPortraits = new List<Image>();
        private readonly List<Text> _weiGeneralNames = new List<Text>();
        private readonly List<SlotAnimOverlay> _weiSlotOverlays = new List<SlotAnimOverlay>();
        private Text _autoCastBtnText;

        // Settings Extra Labels
        private Text _settingsTitleText;
        private Text _settingsCloseBtnText;
        private Text _diffHeaderText;
        private Text _audioHeaderText;
        private Text _bgmLabelText;
        private Text _sfxLabelText;
        private Text _voiceLabelText;
        private Text _keyHeaderText;
        private Text _modalLangBtnText;
        private readonly List<Text> _keyRowLabelTexts = new List<Text>();
        private Text _resultPrepBtnText;
        private Text _resultReplayBtnText;

        // Skill Cut-In Widgets (Extended animated presentation with in-box weapon/action FX!)
        private RectTransform _cutInContainer;
        private RectTransform _cutInPortraitStage;
        private Image _cutInAuraImg;
        private Image _cutInPortraitImg;
        private Image _cutInWeaponPrimaryImg;
        private Image _cutInWeaponSecondaryImg;
        private Image _cutInFlashSweepImg;
        private Text _cutInGeneralNameText;
        private Text _cutInBattleCryText;
        private Image _cutInAccentStrip;
        private Coroutine _cutInCoroutine;

        // Procedural Crisp Action Weapon & VFX Sprites for Skill Cut-In & Skill Slots
        private Sprite _spriteSword;
        private Sprite _spriteBow;
        private Sprite _spriteArrow;
        private Sprite _spriteSpear;
        private Sprite _spriteFan;
        private Sprite _spriteSlashArc;
        private Sprite _spriteShockRing;
        private Sprite _spriteRadialGlow;
        private Sprite _spritePadlock;

        private enum SkillActionAnimType
        {
            RaiseSword,   // 举剑 / 挥刀斩击
            DrawBow,      // 拉弓射箭
            SpearThrust,  // 挺枪连刺
            FanFireCast,  // 羽扇引火 / 奇谋阵法
            ThunderRoar   // 怒吼重击 / 破阵
        }

        private class SlotAnimOverlay
        {
            public RectTransform portraitRect;
            public Image glowBg;
            public Image weaponPrimary;
            public Image weaponSecondary;
            public Outline cardOutline;
            public Coroutine activeCoroutine;
        }

        // Gate Breach Warning Banner
        private GameObject _gateBreachBanner;
        private Text _gateBreachBannerText;

        // Settings Widgets
        private readonly Button[] _diffButtons = new Button[3];
        private Text _diffRuleDescText;
        private Slider _bgmSlider;
        private Text _bgmValueText;
        private Slider _sfxSlider;
        private Text _sfxValueText;
        private Slider _voiceSlider;
        private Text _voiceValueText;
        private readonly Dictionary<string, Text> _keybindButtonLabels = new Dictionary<string, Text>();
        private string _waitingRebindAction;

        // Result Modal Widgets (Distinct Animated Victory Gold vs Defeat Blood-Red!)
        private Image _resultBackdrop;
        private Image _resultDialogBg;
        private RectTransform _resultDialogRect;
        private Outline _resultDialogOutline;
        private Image _resultGlowImg;
        private Image _resultInnerBodyBg;
        private Text _resultTitleText;
        private Text _resultBodyText;
        private Coroutine _resultAnimCoroutine;

        // 5-Consecutive-Defeat Difficulty Suggest Modal
        private Text _diffSuggestTitleText;
        private Text _diffSuggestBodyText;
        private Button _diffSuggestLowerBtn;
        private Text _diffSuggestLowerBtnText;
        private Text _diffSuggestKeepBtnText;

        // ESC Quit Confirmation Modal Widgets
        private Text _quitTitleText;
        private Text _quitBodyText;
        private Text _quitYesBtnText;
        private Text _quitNoBtnText;
        private bool _wasPausedBeforeQuitModal;

        private class GeneralCardWidgets
        {
            public string generalId;
            public Image cardBg;
            public Outline cardOutline;
            public Text nameLabel;
            public Text statusBadge;
            public Button actionBtn;
            public Text actionBtnLabel;
            public GameObject recommendBadge;
            public Text recommendBadgeText;
        }

        private class HudSkillSlotWidgets
        {
            public GameObject root;
            public Image portrait;
            public Image cooldownOverlay;
            public Text nameText;
            public Text skillAndCdText;
            public Text keyBadgeText;
            public Button castButton;
            public SlotAnimOverlay animOverlay;
        }

        private void Awake()
        {
            Instance = this;
            LoadFonts();
            BuildProceduralActionSprites();
            EnsureEventSystem();
            BuildEntireUI();
        }

        private void Start()
        {
            BindEvents();
            RefreshAllUI();
        }

        private void LoadFonts()
        {
            _titleFont = Resources.Load<Font>("Fonts/TitleCalligraphy");
            _bodyFont = Resources.Load<Font>("Fonts/BodyOrientalSerif");
            if (_titleFont == null)
                _titleFont = Font.CreateDynamicFontFromOSFont(new[] { "KaiTi", "STKaiti", "Microsoft YaHei", "SimHei" }, 30);
            if (_bodyFont == null)
                _bodyFont = Font.CreateDynamicFontFromOSFont(new[] { "FangSong", "SimSun", "Microsoft YaHei", "SimHei" }, 20);
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private void BindEvents()
        {
            if (PlayerProgressionManager.Instance != null)
            {
                PlayerProgressionManager.Instance.OnProgressionChanged += RefreshAllUI;
            }
            if (BattleManager.Instance != null)
            {
                BattleManager.Instance.OnSkillCutInTriggered += ShowSkillCutInAnimation;
                BattleManager.Instance.OnGateBreachBannerTriggered += ShowGateBreachBanner;
                BattleManager.Instance.OnBattleEnded += HandleBattleEnded;
                BattleManager.Instance.OnWaveIntelAnnounced += ShowWaveIntelBanner;
            }
        }

        private void OnDestroy()
        {
            if (PlayerProgressionManager.Instance != null)
                PlayerProgressionManager.Instance.OnProgressionChanged -= RefreshAllUI;
            if (BattleManager.Instance != null)
            {
                BattleManager.Instance.OnSkillCutInTriggered -= ShowSkillCutInAnimation;
                BattleManager.Instance.OnGateBreachBannerTriggered -= ShowGateBreachBanner;
                BattleManager.Instance.OnBattleEnded -= HandleBattleEnded;
                BattleManager.Instance.OnWaveIntelAnnounced -= ShowWaveIntelBanner;
            }
        }

        private void Update()
        {
            // Listen for custom key rebinding press when waiting in Settings menu
            if (!string.IsNullOrEmpty(_waitingRebindAction) && SettingsModalPanel != null && SettingsModalPanel.activeSelf)
            {
                foreach (KeyCode kc in Enum.GetValues(typeof(KeyCode)))
                {
                    if (kc == KeyCode.None || kc == KeyCode.Mouse0 || kc == KeyCode.Mouse1) continue;
                    if (Input.GetKeyDown(kc))
                    {
                        ApplyNewKeybind(_waitingRebindAction, kc);
                        _waitingRebindAction = null;
                        AudioManager.Instance?.PlayUiClick();
                        RefreshSettingsUI();
                        RefreshBattleHudStatic();
                        break;
                    }
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (DifficultySuggestModalPanel != null && DifficultySuggestModalPanel.activeSelf)
                {
                    DifficultySuggestModalPanel.SetActive(false);
                }
                else if (QuitConfirmModalPanel != null && QuitConfirmModalPanel.activeSelf)
                {
                    CloseQuitConfirmModal();
                }
                else if (HeritageModalPanel != null && HeritageModalPanel.activeSelf)
                {
                    HeritageModalPanel.SetActive(false);
                }
                else if (SettingsModalPanel != null && SettingsModalPanel.activeSelf)
                {
                    _waitingRebindAction = null;
                    SettingsModalPanel.SetActive(false);
                }
                else
                {
                    OpenQuitConfirmModal();
                }
            }

            UpdateClashRoyaleDragAnimations();
            UpdateLiveBattleHud();
        }

        private void UpdateClashRoyaleDragAnimations()
        {
            float t = Time.unscaledTime;
            Color clashYellow = new Color(1.0f, 0.92f, 0.22f, 1.0f);

            if (_isDraggingGeneral)
            {
                if (_dragGhostRect != null && _dragGhostRect.gameObject.activeSelf)
                {
                    float sway = Mathf.Sin(t * 17f) * 4.8f;
                    _dragGhostRect.localRotation = Quaternion.Euler(0f, 0f, sway);
                    _dragGhostRect.localScale = Vector3.one * (1.07f + 0.025f * Mathf.Sin(t * 12f));
                    if (_dragGhostOutline != null)
                        _dragGhostOutline.effectColor = Color.Lerp(clashYellow, Color.white, 0.5f + 0.5f * Mathf.Sin(t * 14f));
                }

                int hoveredSlot = FindDeploySlotUnderScreenPoint(Input.mousePosition);
                for (int i = 0; i < 3; i++)
                {
                    var sw = _deploySlots[i];
                    if (sw == null || sw.rect == null) continue;
                    bool isHover = i == hoveredSlot;
                    float slotSway = Mathf.Sin(t * 15f + i * 1.1f) * (isHover ? 3.2f : 1.8f);
                    sw.rect.localRotation = Quaternion.Euler(0f, 0f, slotSway);
                    sw.rect.localScale = Vector3.one * (isHover ? 1.055f : 1.015f);
                    if (sw.outline != null)
                    {
                        sw.outline.effectColor = isHover
                            ? Color.Lerp(clashYellow, Color.white, 0.45f + 0.45f * Mathf.Sin(t * 16f))
                            : clashYellow;
                        sw.outline.effectDistance = isHover ? new Vector2(4.2f, -4.2f) : new Vector2(3.0f, -3.0f);
                    }
                    if (sw.bg != null)
                    {
                        sw.bg.color = isHover
                            ? new Color(0.32f, 0.26f, 0.06f, 0.98f)
                            : new Color(0.16f, 0.14f, 0.06f, 0.96f);
                    }
                }
            }
            else if (_emptySlotWarnTimer > 0f)
            {
                _emptySlotWarnTimer -= Time.unscaledDeltaTime;
                for (int i = 0; i < 3; i++)
                {
                    var sw = _deploySlots[i];
                    if (sw == null || sw.rect == null) continue;
                    if (_emptySlotWarnTimer > 0f)
                    {
                        sw.rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 24f + i) * 3.5f);
                        if (sw.outline != null) sw.outline.effectColor = clashYellow;
                    }
                    else
                    {
                        sw.rect.localRotation = Quaternion.identity;
                        sw.rect.localScale = Vector3.one;
                        if (sw.outline != null) sw.outline.effectDistance = new Vector2(1.5f, -1.5f);
                    }
                }
                if (_emptySlotWarnTimer <= 0f) RefreshPrepScreen();
            }
        }

        // ======================================================================
        // BUILD FULL DARK-GOLD WUXIA UI HIERARCHY
        // ======================================================================
        private void BuildEntireUI()
        {
            var canvasGo = new GameObject("JiangeDarkWuxiaCanvas");
            canvasGo.transform.SetParent(transform, false);
            RootCanvas = canvasGo.AddComponent<Canvas>();
            RootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RootCanvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildTopStatusBar(canvasGo.transform);
            BuildBattleHud(canvasGo.transform);
            BuildWaveIntelBanner(canvasGo.transform);
            BuildSkillCutInOverlay(canvasGo.transform);
            BuildGateBreachAlertBanner(canvasGo.transform);
            BuildPrepAndUpgradeScreen(canvasGo.transform);
            BuildSettingsModal(canvasGo.transform);
            BuildResultModal(canvasGo.transform);
            BuildDifficultySuggestModal(canvasGo.transform);
            BuildHeritageModal(canvasGo.transform);
            BuildQuitConfirmModal(canvasGo.transform);
            BuildGeneralDragGhost(canvasGo.transform);

            PrepScreenPanel.SetActive(true);
            BattleHudPanel.SetActive(false);
            SettingsModalPanel.SetActive(false);
            SkillCutInPanel.SetActive(false);
            ResultModalPanel.SetActive(false);
            DifficultySuggestModalPanel.SetActive(false);
            HeritageModalPanel.SetActive(false);
            QuitConfirmModalPanel.SetActive(false);
            if (_dragGhostRect != null) _dragGhostRect.gameObject.SetActive(false);
            _gateBreachBanner.SetActive(false);
            if (_waveIntelBanner != null) _waveIntelBanner.SetActive(false);

            _introVideo = GetComponent<IntroVideoController>();
            if (_introVideo == null) _introVideo = gameObject.AddComponent<IntroVideoController>();
            _introVideo.Initialize(canvasGo.transform, _titleFont, _bodyFont, true);
        }

        private bool IsEn => PlayerProgressionManager.Instance == null || PlayerProgressionManager.Instance.State.useEnglish;

        private string L(string en, string zh) => IsEn ? en : zh;

        private string GetGeneralNameLoc(GeneralDefinition def)
        {
            if (def == null) return "";
            if (!IsEn) return def.displayName;
            switch (def.id)
            {
                case "shu_guanyu":     return "Guan Yu";
                case "shu_zhangfei":   return "Zhang Fei";
                case "shu_zhaoyun":    return "Zhao Yun";
                case "shu_zhugeliang": return "Zhuge Liang";
                case "shu_machao":     return "Ma Chao";
                case "shu_huangzhong": return "Huang Zhong";
                case "shu_jiangwei":   return "Jiang Wei";
                case "shu_weiyan":     return "Wei Yan";
                case "shu_pangtong":   return "Pang Tong";
                case "shu_fazheng":    return "Fa Zheng";
                case "wei_caocao":     return "Cao Cao";
                case "wei_zhangliao":  return "Zhang Liao";
                case "wei_simayi":     return "Sima Yi";
                case "wei_xiahoudun":  return "Xiahou Dun";
                case "wei_xuchu":      return "Xu Chu";
                case "wei_dianwei":    return "Dian Wei";
                case "wei_xiahouyuan": return "Xiahou Yuan";
                case "wei_xuhuang":    return "Xu Huang";
                case "wei_zhanghe":    return "Zhang He";
                case "wei_guojia":     return "Guo Jia";
                default:               return def.displayName;
            }
        }

        private string GetSkillNameLoc(GeneralDefinition def)
        {
            if (def == null) return "";
            if (!IsEn) return def.activeSkillName;
            switch (def.id)
            {
                case "shu_guanyu":     return "Slay Through Gates";
                case "shu_zhangfei":   return "Roar of Dangyang";
                case "shu_zhaoyun":    return "Seven-In Seven-Out";
                case "shu_zhugeliang": return "Fire of Red Cliffs";
                case "shu_machao":     return "Xiliang Stampede";
                case "shu_huangzhong": return "Deadeye Snipe";
                case "shu_jiangwei":   return "Jiange Blade";
                case "shu_weiyan":     return "Cliff Ambush";
                case "shu_pangtong":   return "Chain Inferno";
                case "shu_fazheng":    return "Patient Rally";
                default:               return def.activeSkillName;
            }
        }

        private void ToggleLanguage()
        {
            if (PlayerProgressionManager.Instance == null) return;
            PlayerProgressionManager.Instance.State.useEnglish = !PlayerProgressionManager.Instance.State.useEnglish;
            PlayerProgressionManager.Instance.Save();
            AudioManager.Instance?.PlayUiClick();
            RefreshAllUI();
        }

        private void BuildTopStatusBar(Transform parent)
        {
            var topBar = CreatePanel("TopResourceBar", parent, new Color(0.04f, 0.045f, 0.055f, 0.94f), ColAntiqueGold);
            SetAnchorStretchTop(topBar.rectTransform, 64f);

            _resourceText = CreateText("ResourceCounters", topBar.transform, "Wood: 1500   Iron: 1500   Gold: 2500", _bodyFont, 21, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(_resourceText.rectTransform, new Vector2(0f, 0f), new Vector2(0.32f, 1f), new Vector2(22f, 0f), Vector2.zero);

            _gateAndWaveStatusText = CreateText("GateWaveStatus", topBar.transform, "Battle of Jiange · Preparation", _titleFont, 24, ColColdWhite, TextAnchor.MiddleCenter);
            SetRect(_gateAndWaveStatusText.rectTransform, new Vector2(0.32f, 0f), new Vector2(0.59f, 1f), Vector2.zero, Vector2.zero);

            _difficultyBadgeText = CreateText("DiffBadge", topBar.transform, "Diff: Low", _bodyFont, 18, ColAntiqueGold, TextAnchor.MiddleRight);
            SetRect(_difficultyBadgeText.rectTransform, new Vector2(0.59f, 0f), new Vector2(0.705f, 1f), Vector2.zero, new Vector2(-10f, 0f));

            var prepBtn = CreateGoldButton("BtnOpenPrep", topBar.transform, "Prepare", 17, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                PrepScreenPanel.SetActive(!PrepScreenPanel.activeSelf);
                RefreshAllUI();
            });
            SetRect(prepBtn.GetComponent<RectTransform>(), new Vector2(0.71f, 0.15f), new Vector2(0.78f, 0.85f), Vector2.zero, Vector2.zero);
            _prepBtnText = prepBtn.GetComponentInChildren<Text>();

            var speedBtn = CreateGoldButton("BtnSpeed", topBar.transform, "1x Speed", 17, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                BattleManager.Instance?.CycleBattleSpeed();
                RefreshTopBar();
            });
            SetRect(speedBtn.GetComponent<RectTransform>(), new Vector2(0.785f, 0.15f), new Vector2(0.845f, 0.85f), Vector2.zero, Vector2.zero);
            _speedBtnText = speedBtn.GetComponentInChildren<Text>();

            var pauseBtn = CreateGoldButton("BtnPause", topBar.transform, "Pause", 17, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                BattleManager.Instance?.TogglePause();
                RefreshTopBar();
            });
            SetRect(pauseBtn.GetComponent<RectTransform>(), new Vector2(0.85f, 0.15f), new Vector2(0.902f, 0.85f), Vector2.zero, Vector2.zero);
            _pauseBtnText = pauseBtn.GetComponentInChildren<Text>();

            // ENG / 中文 Toggle Icon Button
            var langBtn = CreateGoldButton("BtnLangToggle", topBar.transform, "", 14, false, ToggleLanguage);
            SetRect(langBtn.GetComponent<RectTransform>(), new Vector2(0.907f, 0.15f), new Vector2(0.958f, 0.85f), Vector2.zero, Vector2.zero);
            _langBtnText = langBtn.GetComponentInChildren<Text>();
            var langIconTex = Resources.Load<Texture2D>("Textures/icon_lang_toggle");
            if (langIconTex != null)
            {
                var lIcon = new GameObject("LangToggleIcon").AddComponent<Image>();
                lIcon.transform.SetParent(langBtn.transform, false);
                lIcon.sprite = Sprite.Create(langIconTex, new Rect(0, 0, langIconTex.width, langIconTex.height), new Vector2(0.5f, 0.5f));
                lIcon.preserveAspect = true;
                SetRect(lIcon.rectTransform, new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.88f), Vector2.zero, Vector2.zero);
            }
            else
            {
                _langBtnText.text = "EN/中";
            }

            // Gear Setting Icon Button (replaces text "设置")
            var setBtn = CreateGoldButton("BtnSettings", topBar.transform, "", 16, true, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                SettingsModalPanel.SetActive(!SettingsModalPanel.activeSelf);
                RefreshSettingsUI();
            });
            SetRect(setBtn.GetComponent<RectTransform>(), new Vector2(0.963f, 0.15f), new Vector2(0.993f, 0.85f), Vector2.zero, Vector2.zero);
            var gearTex = Resources.Load<Texture2D>("Textures/icon_settings");
            if (gearTex != null)
            {
                var iconImg = new GameObject("SettingsGearIcon").AddComponent<Image>();
                iconImg.transform.SetParent(setBtn.transform, false);
                iconImg.sprite = Sprite.Create(gearTex, new Rect(0, 0, gearTex.width, gearTex.height), new Vector2(0.5f, 0.5f));
                iconImg.preserveAspect = true;
                SetRect(iconImg.rectTransform, new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.86f), Vector2.zero, Vector2.zero);
            }
            else
            {
                setBtn.GetComponentInChildren<Text>().text = "⚙";
            }
        }

        private void BuildPrepAndUpgradeScreen(Transform parent)
        {
            var panelImg = CreatePanel("PrepAndUpgradeScreen", parent, ColInkBg, ColAntiqueGold);
            PrepScreenPanel = panelImg.gameObject;
            SetRect(panelImg.rectTransform, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.92f), Vector2.zero, Vector2.zero);

            // Header Title + Intro Replay & Heritage (SDG 11.4) Buttons
            _prepHeaderText = CreateText("PrepTitle", PrepScreenPanel.transform, "Jiange Pass · Army Upgrades & General Selection", _titleFont, 26, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(_prepHeaderText.rectTransform, new Vector2(0.025f, 0.90f), new Vector2(0.37f, 0.98f), Vector2.zero, Vector2.zero);

            var introBtn = CreateGoldButton("BtnIntroVideo", PrepScreenPanel.transform, "▶ Intro Video", 15, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                _introVideo?.OpenAndPlay();
            });
            SetRect(introBtn.GetComponent<RectTransform>(), new Vector2(0.375f, 0.908f), new Vector2(0.470f, 0.972f), Vector2.zero, Vector2.zero);
            _introReplayBtnText = introBtn.GetComponentInChildren<Text>();

            var heritageBtn = CreateGoldButton("BtnHeritageInfo", PrepScreenPanel.transform, "Heritage (SDG 11.4)", 15, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (HeritageModalPanel != null)
                {
                    HeritageModalPanel.SetActive(true);
                    HeritageModalPanel.transform.SetAsLastSibling();
                    RefreshHeritageModal();
                }
            });
            SetRect(heritageBtn.GetComponent<RectTransform>(), new Vector2(0.477f, 0.908f), new Vector2(0.585f, 0.972f), Vector2.zero, Vector2.zero);
            _heritageBtnText = heritageBtn.GetComponentInChildren<Text>();

            _prepSubText = CreateText("PrepSubtitle", PrepScreenPanel.transform, "Ambush Mountain Road · Defend City Gate · Hold Jiange Pass", _bodyFont, 15, ColMutedAsh, TextAnchor.MiddleRight);
            SetRect(_prepSubText.rectTransform, new Vector2(0.592f, 0.90f), new Vector2(0.975f, 0.98f), Vector2.zero, Vector2.zero);

            // LEFT PANEL: Upgrades & Troop Counter Wheel
            var leftCard = CreatePanel("LeftUpgradeCard", PrepScreenPanel.transform, ColCardSlate, ColAntiqueGold);
            SetRect(leftCard.rectTransform, new Vector2(0.02f, 0.03f), new Vector2(0.31f, 0.88f), Vector2.zero, Vector2.zero);

            _leftUpgradeHeaderText = CreateText("LeftHeader", leftCard.transform, "— Army Upgrades —", _titleFont, 25, ColBrightGold, TextAnchor.MiddleCenter);
            SetRect(_leftUpgradeHeaderText.rectTransform, new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.975f), Vector2.zero, Vector2.zero);

            _atkUpgradeInfoText = BuildUpgradeRow(leftCard.transform, 0.892f, "Upgrade ATK", out _atkUpgradeBtn, out _atkUpgradeBtnText, () =>
            {
                if (PlayerProgressionManager.Instance.TryUpgradeAttack()) AudioManager.Instance?.PlayUiClick();
            }, 0.102f);
            _defUpgradeInfoText = BuildUpgradeRow(leftCard.transform, 0.782f, "Upgrade DEF", out _defUpgradeBtn, out _defUpgradeBtnText, () =>
            {
                if (PlayerProgressionManager.Instance.TryUpgradeDefense()) AudioManager.Instance?.PlayUiClick();
            }, 0.102f);
            _hpUpgradeInfoText = BuildUpgradeRow(leftCard.transform, 0.672f, "Upgrade HP", out _hpUpgradeBtn, out _hpUpgradeBtnText, () =>
            {
                if (PlayerProgressionManager.Instance.TryUpgradeHealth()) AudioManager.Instance?.PlayUiClick();
            }, 0.102f);
            _armyExpandInfoText = BuildUpgradeRow(leftCard.transform, 0.562f, "Expand Army", out _armyExpandBtn, out _armyExpandBtnText, () =>
            {
                if (PlayerProgressionManager.Instance.TryExpandArmyCount()) AudioManager.Instance?.PlayUiClick();
            }, 0.102f);

            // Pre-Battle Difficulty Selector Box (Must be chosen BEFORE Battle; locked once battle starts!)
            var diffBox = CreatePanel("PrepDifficultyBox", leftCard.transform, new Color(0.07f, 0.08f, 0.11f, 0.96f), ColBrightGold);
            SetRect(diffBox.rectTransform, new Vector2(0.05f, 0.245f), new Vector2(0.95f, 0.445f), Vector2.zero, Vector2.zero);

            _prepDiffHeaderText = CreateText("PrepDiffHeader", diffBox.transform, "Battle Difficulty (Pre-Battle)", _titleFont, 18, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(_prepDiffHeaderText.rectTransform, new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);

            string[] prepDiffLabels = { "Low", "Medium", "High" };
            for (int di = 0; di < 3; di++)
            {
                DifficultyLevel capturedDiff = (DifficultyLevel)di;
                float dx0 = 0.03f + di * 0.32f;
                var db = CreateGoldButton("BtnPrepDiff_" + capturedDiff, diffBox.transform, prepDiffLabels[di], 15, false, () =>
                {
                    if (BattleManager.Instance != null && BattleManager.Instance.IsBattleActive) return;
                    PlayerProgressionManager.Instance.State.difficulty = capturedDiff;
                    PlayerProgressionManager.Instance.Save();
                    AudioManager.Instance?.PlayUiClick();
                    RefreshAllUI();
                });
                SetRect(db.GetComponent<RectTransform>(), new Vector2(dx0, 0.36f), new Vector2(dx0 + 0.30f, 0.69f), Vector2.zero, Vector2.zero);
                _prepDiffButtons[di] = db;
            }

            _prepDiffDescText = CreateText("PrepDiffDesc", diffBox.transform, "", _bodyFont, 13, ColColdWhite, TextAnchor.MiddleCenter);
            SetRect(_prepDiffDescText.rectTransform, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.34f), Vector2.zero, Vector2.zero);

            // Counter & Base HP Reference Box
            var counterBox = CreatePanel("CounterInfoBox", leftCard.transform, new Color(0.06f, 0.07f, 0.09f, 0.95f), ColAntiqueGold);
            SetRect(counterBox.rectTransform, new Vector2(0.05f, 0.025f), new Vector2(0.95f, 0.232f), Vector2.zero, Vector2.zero);
            _counterInfoText = CreateText("CounterText", counterBox.transform, "", _bodyFont, 13, ColColdWhite, TextAnchor.MiddleCenter);
            SetRect(_counterInfoText.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);

            // RIGHT PANEL: Top Level Selector + 3 Deployment Slots (with '+') + Bottom 10 Shu Generals
            var rightCard = CreatePanel("RightGeneralsCard", PrepScreenPanel.transform, ColCardSlate, ColAntiqueGold);
            SetRect(rightCard.rectTransform, new Vector2(0.325f, 0.03f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero);

            _rightGeneralsHeaderText = CreateText("RightHeader", rightCard.transform, "— Deploy 3 Generals (Click '+' Slot then pick below) —", _titleFont, 22, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(_rightGeneralsHeaderText.rectTransform, new Vector2(0.025f, 0.915f), new Vector2(0.58f, 0.985f), Vector2.zero, Vector2.zero);

            // Level 1 / Level 2 (Locked) / Level 3 (Locked) Campaign Selector Pills with crisp Padlock Badge!
            for (int lv = 1; lv <= 3; lv++)
            {
                int capturedLv = lv;
                float lx0 = 0.59f + (lv - 1) * 0.132f;
                var lvBtn = CreateGoldButton("BtnLevel_" + lv, rightCard.transform, $"Level {lv}", 15, false, () =>
                {
                    var prog = PlayerProgressionManager.Instance;
                    if (capturedLv <= prog.State.maxUnlockedLevel)
                    {
                        prog.State.currentLevel = capturedLv;
                        prog.Save();
                        AudioManager.Instance?.PlayUiClick();
                        RefreshAllUI();
                    }
                    else
                    {
                        AudioManager.Instance?.PlayUiClick();
                        if (_selectedDetailText != null)
                        {
                            _selectedDetailText.text = IsEn
                                ? $"[LOCKED] Level {capturedLv} is locked! Defeat Level {capturedLv - 1} first to unlock Level {capturedLv}."
                                : $"【未解锁】第 {capturedLv} 关尚未解锁！请先通关第 {capturedLv - 1} 关即可解锁第 {capturedLv} 关。";
                        }
                    }
                });
                SetRect(lvBtn.GetComponent<RectTransform>(), new Vector2(lx0, 0.92f), new Vector2(lx0 + 0.125f, 0.985f), Vector2.zero, Vector2.zero);

                // Crisp Padlock Icon overlaid on locked levels (Lv.2 & Lv.3 until unlocked!)
                var lockImg = CreateOverlayImage("LockIcon", lvBtn.transform, _spritePadlock, new Color(0.95f, 0.78f, 0.32f, 0.95f));
                SetRect(lockImg.rectTransform, new Vector2(0.04f, 0.14f), new Vector2(0.28f, 0.86f), Vector2.zero, Vector2.zero);
                _levelLockIcons[lv - 1] = lockImg;
                _levelButtons[lv - 1] = lvBtn;
            }

            // TOP ROW: 3 Active Deployment Slots (Empty shows '+' sign; click to select slot or clear)
            for (int sIdx = 0; sIdx < 3; sIdx++)
            {
                int capturedSlot = sIdx;
                float sx0 = 0.025f + sIdx * 0.322f;
                var slotPanel = CreatePanel("DeploySlot_" + sIdx, rightCard.transform, ColInkBg, ColBrightGold);
                SetRect(slotPanel.rectTransform, new Vector2(sx0, 0.725f), new Vector2(sx0 + 0.305f, 0.905f), Vector2.zero, Vector2.zero);

                var sPort = new GameObject("SlotPortrait").AddComponent<Image>();
                sPort.transform.SetParent(slotPanel.transform, false);
                sPort.preserveAspect = true;
                SetRect(sPort.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.40f, 0.92f), Vector2.zero, Vector2.zero);

                var plusTxt = CreateText("PlusSign", slotPanel.transform, "+", _titleFont, 46, ColBrightGold, TextAnchor.MiddleCenter);
                SetRect(plusTxt.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.40f, 0.92f), Vector2.zero, Vector2.zero);

                var sName = CreateText("SlotGenName", slotPanel.transform, "Empty Slot", _titleFont, 21, ColBrightGold, TextAnchor.MiddleLeft);
                SetRect(sName.rectTransform, new Vector2(0.44f, 0.48f), new Vector2(0.95f, 0.88f), Vector2.zero, Vector2.zero);

                var sBadge = CreateText("SlotBadge", slotPanel.transform, "Click '+' to assign", _bodyFont, 15, ColMutedAsh, TextAnchor.MiddleLeft);
                SetRect(sBadge.rectTransform, new Vector2(0.44f, 0.12f), new Vector2(0.95f, 0.48f), Vector2.zero, Vector2.zero);

                var slotBtn = slotPanel.gameObject.AddComponent<Button>();
                slotBtn.onClick.AddListener(() =>
                {
                    if (_isDraggingGeneral) return;
                    var prog = PlayerProgressionManager.Instance;
                    bool hasGen = capturedSlot < prog.State.selectedShuGenerals.Count && !string.IsNullOrEmpty(prog.State.selectedShuGenerals[capturedSlot]);
                    if (hasGen && _activeDeploySlotIndex != capturedSlot)
                    {
                        // First click on occupied slot selects it for swap (or clears if already active)
                        _activeDeploySlotIndex = capturedSlot;
                    }
                    else if (hasGen && _activeDeploySlotIndex == capturedSlot)
                    {
                        prog.ClearShuGeneralSlot(capturedSlot);
                        _activeDeploySlotIndex = capturedSlot;
                    }
                    else
                    {
                        _activeDeploySlotIndex = capturedSlot;
                    }
                    AudioManager.Instance?.PlayUiClick();
                    RefreshPrepScreen();
                });

                // Drag handle on top slot so equipped generals can be dragged left/right to reorder & auto-swap!
                var slotDrag = slotPanel.gameObject.AddComponent<GeneralDragHandle>();
                slotDrag.sourceSlotIndex = capturedSlot;

                _deploySlots[sIdx] = new DeploySlotWidgets
                {
                    rect = slotPanel.rectTransform,
                    bg = slotPanel,
                    outline = slotPanel.GetComponent<Outline>(),
                    portrait = sPort,
                    plusSignText = plusTxt,
                    nameText = sName,
                    slotBadgeText = sBadge
                };
            }

            // BOTTOM GRID: 10 Shu Generals (5x2)
            _shuCardWidgets.Clear();
            var shuList = GeneralDatabase.ShuGenerals;
            for (int i = 0; i < shuList.Count; i++)
            {
                var def = shuList[i];
                int row = i / 5;
                int col = i % 5;
                float x0 = 0.025f + col * 0.192f;
                float x1 = x0 + 0.180f;
                float y1 = row == 0 ? 0.705f : 0.445f;
                float y0 = y1 - 0.245f;

                var card = CreatePanel("ShuCard_" + def.id, rightCard.transform, ColInkBg, ColAntiqueGold);
                SetRect(card.rectTransform, new Vector2(x0, y0), new Vector2(x1, y1), Vector2.zero, Vector2.zero);

                var portraitImg = new GameObject("Portrait").AddComponent<Image>();
                portraitImg.transform.SetParent(card.transform, false);
                portraitImg.sprite = LoadPortraitSprite(def.portraitResource);
                portraitImg.preserveAspect = true;
                SetRect(portraitImg.rectTransform, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);

                string capturedId = def.id;
                var inspectBtn = portraitImg.gameObject.AddComponent<Button>();
                inspectBtn.onClick.AddListener(() =>
                {
                    if (_isDraggingGeneral) return;
                    _inspectedGeneralId = capturedId;
                    var prog = PlayerProgressionManager.Instance;
                    if (prog.IsGeneralUnlocked(capturedId))
                    {
                        int targetSlot = _activeDeploySlotIndex >= 0 ? _activeDeploySlotIndex : prog.State.selectedShuGenerals.IndexOf("");
                        if (targetSlot < 0) targetSlot = 0;
                        prog.AssignShuGeneralToSlot(targetSlot, capturedId);
                        _activeDeploySlotIndex = -1;
                    }
                    AudioManager.Instance?.PlayUiClick();
                    RefreshPrepScreen();
                });

                // Drag handle on portrait & card so players can drag generals directly up into the 3 top slots!
                var cardDrag = portraitImg.gameObject.AddComponent<GeneralDragHandle>();
                cardDrag.generalId = capturedId;
                cardDrag.sourceSlotIndex = -1;

                // Top-Right Corner RED "推荐" (Recommended High Win-Rate) Badge!
                var recBadge = CreatePanel("RecommendBadge", card.transform, new Color(0.14f, 0.02f, 0.02f, 0.92f), new Color(1.0f, 0.22f, 0.18f, 0.95f));
                recBadge.raycastTarget = false;
                SetRect(recBadge.rectTransform, new Vector2(0.60f, 0.80f), new Vector2(0.97f, 0.97f), Vector2.zero, Vector2.zero);
                var recTxt = CreateText("RecLabel", recBadge.transform, "推荐", _titleFont, 15, new Color(1.0f, 0.22f, 0.18f, 1.0f), TextAnchor.MiddleCenter);
                recTxt.fontStyle = FontStyle.Bold;
                recTxt.raycastTarget = false;
                SetRect(recTxt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                var nameLbl = CreateText("GenName", card.transform, def.displayNameEn, _titleFont, 19, ColBrightGold, TextAnchor.MiddleLeft);
                SetRect(nameLbl.rectTransform, new Vector2(0.06f, 0.16f), new Vector2(0.56f, 0.30f), Vector2.zero, Vector2.zero);

                var badgeLbl = CreateText("Badge", card.transform, "Ready", _bodyFont, 14, ColAntiqueGold, TextAnchor.MiddleRight);
                SetRect(badgeLbl.rectTransform, new Vector2(0.50f, 0.16f), new Vector2(0.94f, 0.30f), Vector2.zero, Vector2.zero);

                var actBtn = CreateGoldButton("CardActionBtn", card.transform, "Deploy", 14, false, () =>
                {
                    _inspectedGeneralId = capturedId;
                    var prog = PlayerProgressionManager.Instance;
                    if (!prog.IsGeneralUnlocked(capturedId))
                    {
                        prog.TryRecruitGeneral(capturedId);
                    }
                    else
                    {
                        int targetSlot = _activeDeploySlotIndex >= 0 ? _activeDeploySlotIndex : prog.State.selectedShuGenerals.IndexOf("");
                        if (targetSlot >= 0 && !prog.State.selectedShuGenerals.Contains(capturedId))
                        {
                            prog.AssignShuGeneralToSlot(targetSlot, capturedId);
                            _activeDeploySlotIndex = -1;
                        }
                        else
                        {
                            prog.ToggleSelectShuGeneral(capturedId);
                        }
                    }
                    AudioManager.Instance?.PlayUiClick();
                    RefreshPrepScreen();
                });
                SetRect(actBtn.GetComponent<RectTransform>(), new Vector2(0.07f, 0.02f), new Vector2(0.93f, 0.155f), Vector2.zero, Vector2.zero);

                _shuCardWidgets.Add(new GeneralCardWidgets
                {
                    generalId = def.id,
                    cardBg = card,
                    cardOutline = card.GetComponent<Outline>(),
                    nameLabel = nameLbl,
                    statusBadge = badgeLbl,
                    actionBtn = actBtn,
                    actionBtnLabel = actBtn.GetComponentInChildren<Text>(),
                    recommendBadge = recBadge.gameObject,
                    recommendBadgeText = recTxt
                });
            }

            // Selected General Skill Detail Bar + Crimson Start Battle Button ("Start" / "开始战斗")
            var detailBox = CreatePanel("GeneralSkillDetail", rightCard.transform, new Color(0.05f, 0.06f, 0.08f, 0.96f), ColAntiqueGold);
            SetRect(detailBox.rectTransform, new Vector2(0.025f, 0.025f), new Vector2(0.71f, 0.18f), Vector2.zero, Vector2.zero);

            _selectedDetailText = CreateText("SkillDetailText", detailBox.transform, "", _bodyFont, 16, ColColdWhite, TextAnchor.MiddleLeft);
            SetRect(_selectedDetailText.rectTransform, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), Vector2.zero, Vector2.zero);

            var startBattleBtn = CreateGoldButton("BtnStartBattle", rightCard.transform, "Start", 28, true, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                var prog = PlayerProgressionManager.Instance;
                if (prog != null && prog.GetDeployedGeneralCount() == 0)
                {
                    _emptySlotWarnTimer = 0.85f;
                    if (_selectedDetailText != null)
                    {
                        _selectedDetailText.text = IsEn
                            ? "<color=#FF4444><b>[Deploy Required]</b></color> Drag or click at least 1 Shu General into the 3 top slots above before starting battle!"
                            : "<color=#FF4444><b>【请先点将出征】</b></color>上方 3 个出战槽位当前为空！请拖动下方大将到上方槽位，或先点击上方 '+' 槽位再选大将上阵。";
                    }
                    return;
                }
                _introVideo?.CloseAndSkip();
                if (HeritageModalPanel != null) HeritageModalPanel.SetActive(false);
                if (DifficultySuggestModalPanel != null) DifficultySuggestModalPanel.SetActive(false);
                PrepScreenPanel.SetActive(false);
                ResultModalPanel.SetActive(false);
                BattleHudPanel.SetActive(true);
                BattleManager.Instance?.StartNewBattle();
                RefreshAllUI();
            });
            SetRect(startBattleBtn.GetComponent<RectTransform>(), new Vector2(0.73f, 0.03f), new Vector2(0.975f, 0.175f), Vector2.zero, Vector2.zero);
            _startBattleBtnText = startBattleBtn.GetComponentInChildren<Text>();
        }

        private Text BuildUpgradeRow(Transform parent, float topY, string btnTitle, out Button upgradeBtn, out Text btnLabel, Action onClick, float rowHeight = 0.125f)
        {
            var row = CreatePanel("Row_" + btnTitle, parent, new Color(0.07f, 0.08f, 0.10f, 0.95f), ColAntiqueGold);
            SetRect(row.rectTransform, new Vector2(0.05f, topY - rowHeight), new Vector2(0.95f, topY), Vector2.zero, Vector2.zero);

            var info = CreateText("Info", row.transform, "", _bodyFont, 16, ColColdWhite, TextAnchor.MiddleLeft);
            info.supportRichText = true;
            SetRect(info.rectTransform, new Vector2(0.04f, 0.06f), new Vector2(0.64f, 0.94f), Vector2.zero, Vector2.zero);

            upgradeBtn = CreateGoldButton("Btn_" + btnTitle, row.transform, btnTitle, 16, false, onClick);
            SetRect(upgradeBtn.GetComponent<RectTransform>(), new Vector2(0.66f, 0.16f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero);
            btnLabel = upgradeBtn.GetComponentInChildren<Text>();
            return info;
        }

        private void BuildGeneralDragGhost(Transform parent)
        {
            var ghost = CreatePanel("GeneralDragGhostCard", parent, new Color(0.20f, 0.16f, 0.05f, 0.96f), new Color(1f, 0.92f, 0.22f, 1f));
            _dragGhostRect = ghost.rectTransform;
            _dragGhostRect.anchorMin = new Vector2(0.5f, 0.5f);
            _dragGhostRect.anchorMax = new Vector2(0.5f, 0.5f);
            _dragGhostRect.pivot = new Vector2(0.5f, 0.5f);
            _dragGhostRect.sizeDelta = new Vector2(165f, 200f);

            _dragGhostOutline = ghost.GetComponent<Outline>();
            if (_dragGhostOutline != null) _dragGhostOutline.effectDistance = new Vector2(4.5f, -4.5f);

            var cg = ghost.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            _dragGhostPortrait = new GameObject("GhostPortrait").AddComponent<Image>();
            _dragGhostPortrait.transform.SetParent(ghost.transform, false);
            _dragGhostPortrait.preserveAspect = true;
            _dragGhostPortrait.raycastTarget = false;
            SetRect(_dragGhostPortrait.rectTransform, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);

            _dragGhostName = CreateText("GhostName", ghost.transform, "", _titleFont, 21, new Color(1f, 0.94f, 0.45f, 1f), TextAnchor.MiddleCenter);
            _dragGhostName.raycastTarget = false;
            SetRect(_dragGhostName.rectTransform, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.23f), Vector2.zero, Vector2.zero);
        }

        public void BeginGeneralDrag(string generalId, int sourceSlotIndex, PointerEventData eventData)
        {
            var prog = PlayerProgressionManager.Instance;
            if (prog == null) return;

            if (sourceSlotIndex >= 0)
            {
                if (sourceSlotIndex >= prog.State.selectedShuGenerals.Count) return;
                generalId = prog.State.selectedShuGenerals[sourceSlotIndex];
            }
            if (string.IsNullOrEmpty(generalId) || !prog.IsGeneralUnlocked(generalId)) return;

            var def = GeneralDatabase.GetById(generalId);
            if (def == null) return;

            _isDraggingGeneral = true;
            _dragGeneralId = generalId;
            _dragSourceSlot = sourceSlotIndex;
            _inspectedGeneralId = generalId;

            if (_dragGhostRect != null)
            {
                _dragGhostPortrait.sprite = LoadPortraitSprite(def.portraitResource);
                _dragGhostName.text = def.GetName(IsEn);
                _dragGhostRect.gameObject.SetActive(true);
                _dragGhostRect.SetAsLastSibling();
                UpdateGeneralDrag(eventData);
            }
            AudioManager.Instance?.PlayUiClick();
        }

        public void UpdateGeneralDrag(PointerEventData eventData)
        {
            if (!_isDraggingGeneral || _dragGhostRect == null || RootCanvas == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                RootCanvas.transform as RectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPos);
            _dragGhostRect.anchoredPosition = localPos;
        }

        public void EndGeneralDrag(PointerEventData eventData)
        {
            if (!_isDraggingGeneral) return;
            int targetSlot = FindDeploySlotUnderScreenPoint(eventData.position);
            var prog = PlayerProgressionManager.Instance;

            if (prog != null)
            {
                if (targetSlot >= 0)
                {
                    if (_dragSourceSlot >= 0)
                    {
                        if (_dragSourceSlot != targetSlot)
                            prog.SwapShuGeneralSlots(_dragSourceSlot, targetSlot);
                    }
                    else
                    {
                        prog.AssignShuGeneralToSlot(targetSlot, _dragGeneralId);
                    }
                    AudioManager.Instance?.PlayUiClick();
                }
                else if (_dragSourceSlot >= 0)
                {
                    // Dragged out of top 3 slots -> remove from active slot
                    prog.ClearShuGeneralSlot(_dragSourceSlot);
                    AudioManager.Instance?.PlayUiClick();
                }
            }

            _isDraggingGeneral = false;
            _dragGeneralId = null;
            _dragSourceSlot = -1;
            _activeDeploySlotIndex = -1;

            if (_dragGhostRect != null) _dragGhostRect.gameObject.SetActive(false);
            for (int i = 0; i < 3; i++)
            {
                var sw = _deploySlots[i];
                if (sw == null || sw.rect == null) continue;
                sw.rect.localRotation = Quaternion.identity;
                sw.rect.localScale = Vector3.one;
                if (sw.outline != null) sw.outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
            RefreshPrepScreen();
        }

        private int FindDeploySlotUnderScreenPoint(Vector2 screenPoint)
        {
            for (int i = 0; i < 3; i++)
            {
                var sw = _deploySlots[i];
                if (sw == null || sw.rect == null) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(sw.rect, screenPoint, null))
                    return i;
            }
            return -1;
        }

        private void BuildBattleHud(Transform parent)
        {
            BattleHudPanel = new GameObject("BattleTacticalHUD");
            var rt = BattleHudPanel.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            SetRect(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // BOTTOM-LEFT (Attacking Side = Cao Wei, marching from Left!): Enemy Cao Wei 3 Random Generals Card
            var weiBox = CreatePanel("EnemyWeiGeneralsHud", BattleHudPanel.transform, ColInkBg, new Color(0.36f, 0.58f, 0.90f, 0.95f));
            SetRect(weiBox.rectTransform, new Vector2(0.015f, 0.02f), new Vector2(0.265f, 0.19f), Vector2.zero, Vector2.zero);

            _weiHudHeaderText = CreateText("WeiHudTitle", weiBox.transform, "Attacker · Wei Vanguard (3)", _titleFont, 18, new Color(0.58f, 0.80f, 1.0f), TextAnchor.MiddleLeft);
            SetRect(_weiHudHeaderText.rectTransform, new Vector2(0.04f, 0.77f), new Vector2(0.96f, 0.98f), Vector2.zero, Vector2.zero);

            _weiGeneralPortraits.Clear();
            _weiGeneralNames.Clear();
            _weiSlotOverlays.Clear();
            for (int i = 0; i < 3; i++)
            {
                float x0 = 0.03f + i * 0.322f;
                var slotFrame = CreatePanel("WeiGenFrame_" + i, weiBox.transform, new Color(0.07f, 0.09f, 0.14f, 0.95f), new Color(0.35f, 0.54f, 0.84f, 0.8f));
                SetRect(slotFrame.rectTransform, new Vector2(x0, 0.21f), new Vector2(x0 + 0.295f, 0.75f), Vector2.zero, Vector2.zero);
                slotFrame.gameObject.AddComponent<RectMask2D>();

                var glow = CreateOverlayImage("SlotGlow", slotFrame.transform, _spriteRadialGlow, new Color(0.4f, 0.7f, 1f, 0f));
                SetRect(glow.rectTransform, new Vector2(-0.15f, -0.15f), new Vector2(1.15f, 1.15f), Vector2.zero, Vector2.zero);

                var pImg = new GameObject("WeiGenP_" + i).AddComponent<Image>();
                pImg.transform.SetParent(slotFrame.transform, false);
                pImg.preserveAspect = true;
                SetRect(pImg.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);
                _weiGeneralPortraits.Add(pImg);

                var wp1 = CreateOverlayImage("SlotWeapon1", slotFrame.transform, _spriteSword, new Color(1f, 1f, 1f, 0f));
                SetRect(wp1.rectTransform, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero);
                var wp2 = CreateOverlayImage("SlotWeapon2", slotFrame.transform, _spriteSlashArc, new Color(1f, 1f, 1f, 0f));
                SetRect(wp2.rectTransform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);

                _weiSlotOverlays.Add(new SlotAnimOverlay
                {
                    portraitRect = pImg.rectTransform,
                    glowBg = glow,
                    weaponPrimary = wp1,
                    weaponSecondary = wp2,
                    cardOutline = slotFrame.GetComponent<Outline>()
                });

                var nTxt = CreateText("WeiGenN_" + i, weiBox.transform, "-", _bodyFont, 15, ColColdWhite, TextAnchor.MiddleCenter);
                SetRect(nTxt.rectTransform, new Vector2(x0 - 0.01f, 0.02f), new Vector2(x0 + 0.305f, 0.21f), Vector2.zero, Vector2.zero);
                _weiGeneralNames.Add(nTxt);
            }

            // BOTTOM-FAR-RIGHT: Auto-cast Toggle & Camera Controls Hint ("自动技能放在最右边")
            var ctrlBox = CreatePanel("RightBattleControls", BattleHudPanel.transform, ColInkBg, ColAntiqueGold);
            SetRect(ctrlBox.rectTransform, new Vector2(0.802f, 0.02f), new Vector2(0.985f, 0.19f), Vector2.zero, Vector2.zero);

            var autoBtn = CreateGoldButton("BtnAutoSkill", ctrlBox.transform, "Auto Skill: OFF", 17, false, () =>
            {
                var prog = PlayerProgressionManager.Instance;
                prog.State.autoCastShuSkills = !prog.State.autoCastShuSkills;
                prog.Save();
                AudioManager.Instance?.PlayUiClick();
                RefreshBattleHudStatic();
            });
            SetRect(autoBtn.GetComponent<RectTransform>(), new Vector2(0.07f, 0.52f), new Vector2(0.93f, 0.90f), Vector2.zero, Vector2.zero);
            _autoCastBtnText = autoBtn.GetComponentInChildren<Text>();

            _camHintText = CreateText("CamHint", ctrlBox.transform, "[A/D] Pan Battlefield\n[Scroll] Zoom Camera", _bodyFont, 14, ColMutedAsh, TextAnchor.MiddleCenter);
            SetRect(_camHintText.rectTransform, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.48f), Vector2.zero, Vector2.zero);

            // BOTTOM-CENTER-RIGHT (Defending Side = Shu Han): Player's 3 Active Shu Generals Skill Bar
            var skillBar = CreatePanel("ShuSkillsHudBar", BattleHudPanel.transform, ColInkBg, ColBrightGold);
            SetRect(skillBar.rectTransform, new Vector2(0.278f, 0.02f), new Vector2(0.790f, 0.205f), Vector2.zero, Vector2.zero);

            _shuHudHeaderText = CreateText("ShuHudTitle", skillBar.transform, "Defender · Shu Han Generals (Click / Q·W·E)", _titleFont, 17, ColBrightGold, TextAnchor.MiddleRight);
            SetRect(_shuHudHeaderText.rectTransform, new Vector2(0.03f, 0.80f), new Vector2(0.98f, 0.99f), Vector2.zero, Vector2.zero);

            _hudSkillSlots.Clear();
            for (int i = 0; i < 3; i++)
            {
                int slotIdx = i;
                float x0 = 0.018f + i * 0.326f;
                var slotCard = CreatePanel("ShuSkillSlot_" + i, skillBar.transform, ColCardSlate, ColAntiqueGold);
                SetRect(slotCard.rectTransform, new Vector2(x0, 0.07f), new Vector2(x0 + 0.312f, 0.80f), Vector2.zero, Vector2.zero);

                // Masked portrait stage inside the skill slot so character lunges & weapon VFX animate cleanly inside the cell!
                var stage = CreatePanel("PortraitStage", slotCard.transform, new Color(0.06f, 0.07f, 0.09f, 0.96f), ColAntiqueGold);
                SetRect(stage.rectTransform, new Vector2(0.035f, 0.07f), new Vector2(0.39f, 0.93f), Vector2.zero, Vector2.zero);
                stage.gameObject.AddComponent<RectMask2D>();

                var slotGlow = CreateOverlayImage("SlotGlow", stage.transform, _spriteRadialGlow, new Color(1f, 0.82f, 0.35f, 0f));
                SetRect(slotGlow.rectTransform, new Vector2(-0.18f, -0.18f), new Vector2(1.18f, 1.18f), Vector2.zero, Vector2.zero);

                var port = new GameObject("Portrait").AddComponent<Image>();
                port.transform.SetParent(stage.transform, false);
                port.preserveAspect = true;
                SetRect(port.rectTransform, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.97f), Vector2.zero, Vector2.zero);

                var swp1 = CreateOverlayImage("SlotWeapon1", stage.transform, _spriteSword, new Color(1f, 1f, 1f, 0f));
                SetRect(swp1.rectTransform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);

                var swp2 = CreateOverlayImage("SlotWeapon2", stage.transform, _spriteSlashArc, new Color(1f, 1f, 1f, 0f));
                SetRect(swp2.rectTransform, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.98f), Vector2.zero, Vector2.zero);

                var cdMask = new GameObject("CdOverlay").AddComponent<Image>();
                cdMask.transform.SetParent(stage.transform, false);
                cdMask.color = new Color(0f, 0f, 0f, 0.72f);
                cdMask.raycastTarget = false;
                SetRect(cdMask.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                var nm = CreateText("Name", slotCard.transform, "关羽", _titleFont, 21, ColBrightGold, TextAnchor.MiddleLeft);
                SetRect(nm.rectTransform, new Vector2(0.42f, 0.60f), new Vector2(0.77f, 0.94f), Vector2.zero, Vector2.zero);

                var keyTxt = CreateText("KeyBadge", slotCard.transform, "[Q]", _bodyFont, 16, ColAntiqueGold, TextAnchor.MiddleRight);
                SetRect(keyTxt.rectTransform, new Vector2(0.74f, 0.60f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero);

                var skTxt = CreateText("SkillState", slotCard.transform, "过关斩将 · 就绪", _bodyFont, 15, ColColdWhite, TextAnchor.MiddleLeft);
                SetRect(skTxt.rectTransform, new Vector2(0.42f, 0.08f), new Vector2(0.96f, 0.58f), Vector2.zero, Vector2.zero);

                var btn = slotCard.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    if (BattleManager.Instance != null && BattleManager.Instance.TryCastShuGeneralSkill(slotIdx))
                    {
                        AudioManager.Instance?.PlayUiClick();
                    }
                });

                _hudSkillSlots.Add(new HudSkillSlotWidgets
                {
                    root = slotCard.gameObject,
                    portrait = port,
                    cooldownOverlay = cdMask,
                    nameText = nm,
                    skillAndCdText = skTxt,
                    keyBadgeText = keyTxt,
                    castButton = btn,
                    animOverlay = new SlotAnimOverlay
                    {
                        portraitRect = port.rectTransform,
                        glowBg = slotGlow,
                        weaponPrimary = swp1,
                        weaponSecondary = swp2,
                        cardOutline = slotCard.GetComponent<Outline>()
                    }
                });
            }
            // TACTICAL COUNTER TROOP DEPLOYMENT BAR right above Shu Skill Bar (Deploy [1]Cav [2]Shield [3]Archer [4]Spearman!)
            var deployBar = CreatePanel("ShuDeployTroopBar", BattleHudPanel.transform, new Color(0.045f, 0.052f, 0.068f, 0.94f), ColAntiqueGold);
            SetRect(deployBar.rectTransform, new Vector2(0.278f, 0.214f), new Vector2(0.790f, 0.282f), Vector2.zero, Vector2.zero);

            _grainCounterText = CreateText("GrainCounter", deployBar.transform, "Grain: 120", _titleFont, 19, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(_grainCounterText.rectTransform, new Vector2(0.015f, 0.05f), new Vector2(0.195f, 0.95f), Vector2.zero, Vector2.zero);

            UnitType[] deployTypes = { UnitType.Cavalry, UnitType.Shield, UnitType.Archer, UnitType.Spearman };
            string[] defaultLabels = { "[1] Cavalry\n> Shield (40)", "[2] Shield\n> Archer (40)", "[3] Archer\n> Spear (40)", "[4] Spearman\n> Cav (40)" };
            for (int ti = 0; ti < 4; ti++)
            {
                UnitType capturedType = deployTypes[ti];
                float tx0 = 0.205f + ti * 0.196f;
                var dBtn = CreateGoldButton("BtnDeploy_" + capturedType, deployBar.transform, defaultLabels[ti], 14, false, () =>
                {
                    BattleManager.Instance?.TryDeployShuTacticalSquad(capturedType);
                });
                SetRect(dBtn.GetComponent<RectTransform>(), new Vector2(tx0, 0.08f), new Vector2(tx0 + 0.188f, 0.92f), Vector2.zero, Vector2.zero);
                _deployTroopButtons[ti] = dBtn;
                _deployTroopOutlines[ti] = dBtn.GetComponent<Outline>();
                _deployTroopLabels[ti] = dBtn.GetComponentInChildren<Text>();
            }
        }

        private void BuildWaveIntelBanner(Transform parent)
        {
            var panel = CreatePanel("WaveIntelBanner", parent, new Color(0.10f, 0.07f, 0.04f, 0.94f), ColBrightGold);
            _waveIntelBanner = panel.gameObject;
            SetRect(panel.rectTransform, new Vector2(0.20f, 0.845f), new Vector2(0.80f, 0.915f), Vector2.zero, Vector2.zero);

            _waveIntelText = CreateText("WaveIntelText", _waveIntelBanner.transform, "", _titleFont, 24, ColBrightGold, TextAnchor.MiddleCenter);
            SetRect(_waveIntelText.rectTransform, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f), Vector2.zero, Vector2.zero);
        }

        private void ShowWaveIntelBanner(int wave, int totalWaves, UnitType enemyTroop, UnitType counterTroop)
        {
            if (_waveIntelBanner == null || _waveIntelText == null) return;
            bool en = IsEn;
            string enemyName = CombatRules.GetUnitTypeName(enemyTroop, en);
            string counterName = CombatRules.GetUnitTypeName(counterTroop, en);
            int keyNum = counterTroop == UnitType.Cavalry ? 1 : (counterTroop == UnitType.Shield ? 2 : (counterTroop == UnitType.Archer ? 3 : 4));

            _waveIntelText.text = en
                ? $"⚔ WAVE {wave}/{totalWaves} SCOUT: Wei {enemyName.ToUpper()} Vanguard!  →  Deploy [{keyNum}] {counterName} to Counter (+50% DMG)"
                : $"⚔ 第{wave}/{totalWaves}波军情：曹魏【{enemyName}】主力来袭！ →  速派 [{keyNum}] {counterName} 克制（+50%伤害）";

            if (_waveIntelCoroutine != null) StopCoroutine(_waveIntelCoroutine);
            _waveIntelCoroutine = StartCoroutine(WaveIntelBannerRoutine());
        }

        private IEnumerator WaveIntelBannerRoutine()
        {
            _waveIntelBanner.SetActive(true);
            _waveIntelBanner.transform.SetAsLastSibling();
            yield return new WaitForSecondsRealtime(4.5f);
            if (_waveIntelBanner != null) _waveIntelBanner.SetActive(false);
        }

        // ======================================================================
        // 2D GENERAL PORTRAIT SKILL CUT-IN OVERLAY (ATTACKER=LEFT, DEFENDER=RIGHT!)
        // Extended dramatic duration + animated weapon/action choreography inside portrait box!
        // ======================================================================
        private void BuildSkillCutInOverlay(Transform parent)
        {
            var banner = CreatePanel("Skill2DCutInOverlay", parent, new Color(0.04f, 0.045f, 0.065f, 0.95f), ColBrightGold);
            SkillCutInPanel = banner.gameObject;
            _cutInContainer = banner.rectTransform;
            SetRect(_cutInContainer, new Vector2(0.41f, 0.54f), new Vector2(0.99f, 0.86f), Vector2.zero, Vector2.zero);

            // Dynamic sweeping kinetic light band across the skill banner
            _cutInFlashSweepImg = CreateOverlayImage("KineticFlashSweep", SkillCutInPanel.transform, _spriteRadialGlow, new Color(1f, 0.86f, 0.45f, 0f));
            SetRect(_cutInFlashSweepImg.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

            _cutInAccentStrip = CreatePanel("FactionAccentStrip", SkillCutInPanel.transform, ColCrimsonSeal, ColBrightGold);
            SetRect(_cutInAccentStrip.rectTransform, new Vector2(0.978f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

            // Masked Portrait Action Stage where the character raises sword / draws bow / thrusts spear!
            var stagePanel = CreatePanel("CutInPortraitStage", SkillCutInPanel.transform, new Color(0.07f, 0.075f, 0.10f, 0.98f), ColBrightGold);
            _cutInPortraitStage = stagePanel.rectTransform;
            stagePanel.gameObject.AddComponent<RectMask2D>();
            SetRect(_cutInPortraitStage, new Vector2(0.695f, 0.05f), new Vector2(0.968f, 0.95f), Vector2.zero, Vector2.zero);

            _cutInAuraImg = CreateOverlayImage("CutInPortraitAura", _cutInPortraitStage, _spriteRadialGlow, new Color(1f, 0.82f, 0.35f, 0.65f));
            SetRect(_cutInAuraImg.rectTransform, new Vector2(-0.18f, -0.18f), new Vector2(1.18f, 1.18f), Vector2.zero, Vector2.zero);

            _cutInPortraitImg = new GameObject("CutIn2DPortrait").AddComponent<Image>();
            _cutInPortraitImg.transform.SetParent(_cutInPortraitStage, false);
            _cutInPortraitImg.preserveAspect = true;
            SetRect(_cutInPortraitImg.rectTransform, new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.96f), Vector2.zero, Vector2.zero);

            _cutInWeaponPrimaryImg = CreateOverlayImage("CutInActionWeapon1", _cutInPortraitStage, _spriteSword, new Color(1f, 1f, 1f, 0f));
            SetRect(_cutInWeaponPrimaryImg.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero);

            _cutInWeaponSecondaryImg = CreateOverlayImage("CutInActionWeapon2", _cutInPortraitStage, _spriteSlashArc, new Color(1f, 1f, 1f, 0f));
            SetRect(_cutInWeaponSecondaryImg.rectTransform, new Vector2(0.0f, 0.0f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero);

            _cutInGeneralNameText = CreateText("CutInGenName", SkillCutInPanel.transform, "蜀汉 · 关羽", _bodyFont, 24, ColAntiqueGold, TextAnchor.LowerRight);
            SetRect(_cutInGeneralNameText.rectTransform, new Vector2(0.035f, 0.64f), new Vector2(0.675f, 0.93f), Vector2.zero, Vector2.zero);

            _cutInBattleCryText = CreateText("CutInBattleCry", SkillCutInPanel.transform, "过关斩将！", _titleFont, 58, ColBrightGold, TextAnchor.MiddleRight);
            var shadow = _cutInBattleCryText.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.92f);
            shadow.effectDistance = new Vector2(3f, -3f);
            SetRect(_cutInBattleCryText.rectTransform, new Vector2(0.03f, 0.10f), new Vector2(0.675f, 0.64f), Vector2.zero, Vector2.zero);
        }

        public void ShowSkillCutInAnimation(GeneralDefinition general, Faction faction)
        {
            if (general == null || SkillCutInPanel == null) return;
            bool en = IsEn;
            LastCutInBattleCry = general.GetBattleCry(en);

            _cutInPortraitImg.sprite = LoadPortraitSprite(general.portraitResource);
            string facName = faction == Faction.Shu ? L("Defender · Shu Han", "守方 · 蜀汉大将") : L("Attacker · Cao Wei", "攻方 · 曹魏大将");
            _cutInGeneralNameText.text = $"{facName} · {general.GetName(en)}  [{general.GetActiveName(en)}]";
            _cutInBattleCryText.text = general.GetBattleCry(en);
            _cutInBattleCryText.color = Color.Lerp(general.vfxPrimaryColor, ColBrightGold, 0.35f);
            _cutInAccentStrip.color = faction == Faction.Shu ? ColCrimsonSeal : new Color(0.14f, 0.30f, 0.60f, 0.98f);

            // Mirror Cut-In interior cleanly:
            // Attacker (Wei) = LEFT side of screen (portrait on LEFT facing right!)
            // Defender (Shu) = RIGHT side of screen (portrait on RIGHT facing left!)
            if (faction == Faction.Wei)
            {
                SetRect(_cutInAccentStrip.rectTransform, new Vector2(0f, 0f), new Vector2(0.022f, 1f), Vector2.zero, Vector2.zero);
                SetRect(_cutInPortraitStage, new Vector2(0.032f, 0.05f), new Vector2(0.305f, 0.95f), Vector2.zero, Vector2.zero);
                SetRect(_cutInGeneralNameText.rectTransform, new Vector2(0.325f, 0.64f), new Vector2(0.965f, 0.93f), Vector2.zero, Vector2.zero);
                SetRect(_cutInBattleCryText.rectTransform, new Vector2(0.325f, 0.10f), new Vector2(0.97f, 0.64f), Vector2.zero, Vector2.zero);
                _cutInGeneralNameText.alignment = TextAnchor.LowerLeft;
                _cutInBattleCryText.alignment = TextAnchor.MiddleLeft;
            }
            else
            {
                SetRect(_cutInAccentStrip.rectTransform, new Vector2(0.978f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                SetRect(_cutInPortraitStage, new Vector2(0.695f, 0.05f), new Vector2(0.968f, 0.95f), Vector2.zero, Vector2.zero);
                SetRect(_cutInGeneralNameText.rectTransform, new Vector2(0.035f, 0.64f), new Vector2(0.675f, 0.93f), Vector2.zero, Vector2.zero);
                SetRect(_cutInBattleCryText.rectTransform, new Vector2(0.03f, 0.10f), new Vector2(0.675f, 0.64f), Vector2.zero, Vector2.zero);
                _cutInGeneralNameText.alignment = TextAnchor.LowerRight;
                _cutInBattleCryText.alignment = TextAnchor.MiddleRight;
            }

            if (_cutInCoroutine != null) StopCoroutine(_cutInCoroutine);
            SkillCutInPanel.SetActive(true);
            _cutInCoroutine = StartCoroutine(AnimateCutInSlide(general, faction));

            // Also animate the character right inside their bottom HUD skill slot card!
            TriggerBottomHudSlotAction(general, faction);
        }

        private void TriggerBottomHudSlotAction(GeneralDefinition general, Faction faction)
        {
            var bm = BattleManager.Instance;
            if (bm == null || general == null || !gameObject.activeInHierarchy) return;

            if (faction == Faction.Shu)
            {
                for (int i = 0; i < bm.ActiveShuGenerals.Count && i < _hudSkillSlots.Count; i++)
                {
                    if (bm.ActiveShuGenerals[i] != null && bm.ActiveShuGenerals[i].id == general.id)
                    {
                        var ov = _hudSkillSlots[i].animOverlay;
                        if (ov != null)
                        {
                            if (ov.activeCoroutine != null) StopCoroutine(ov.activeCoroutine);
                            ov.activeCoroutine = StartCoroutine(AnimatePortraitActionInBox(ov, general, faction, 2.20f));
                        }
                        break;
                    }
                }
            }
            else
            {
                for (int i = 0; i < bm.ActiveWeiGenerals.Count && i < _weiSlotOverlays.Count; i++)
                {
                    if (bm.ActiveWeiGenerals[i] != null && bm.ActiveWeiGenerals[i].id == general.id)
                    {
                        var ov = _weiSlotOverlays[i];
                        if (ov != null)
                        {
                            if (ov.activeCoroutine != null) StopCoroutine(ov.activeCoroutine);
                            ov.activeCoroutine = StartCoroutine(AnimatePortraitActionInBox(ov, general, faction, 2.20f));
                        }
                        break;
                    }
                }
            }
        }

        private static SkillActionAnimType GetSkillActionStyle(GeneralDefinition def)
        {
            if (def == null) return SkillActionAnimType.RaiseSword;
            switch (def.skillPattern)
            {
                case ActiveSkillPattern.SnipeHeavyTarget:
                    return SkillActionAnimType.DrawBow;
                case ActiveSkillPattern.SevenPierces:
                case ActiveSkillPattern.CavalryStampede:
                    return SkillActionAnimType.SpearThrust;
                case ActiveSkillPattern.RedCliffsFirestorm:
                case ActiveSkillPattern.TacticalDrain:
                    return SkillActionAnimType.FanFireCast;
                case ActiveSkillPattern.ThunderRoarStun:
                    return SkillActionAnimType.ThunderRoar;
                case ActiveSkillPattern.BerserkShockwave:
                    return (def.id == "wei_xuchu" || def.id == "wei_dianwei") ? SkillActionAnimType.ThunderRoar : SkillActionAnimType.RaiseSword;
                case ActiveSkillPattern.RallyAndHeal:
                    return def.id == "wei_caocao" ? SkillActionAnimType.RaiseSword : SkillActionAnimType.FanFireCast;
                default:
                    return SkillActionAnimType.RaiseSword;
            }
        }

        private IEnumerator AnimateCutInSlide(GeneralDefinition general, Faction faction)
        {
            // Attacker (Wei) flashes in from LEFT; Defender (Shu) flashes in from RIGHT!
            Vector2 targetMin = faction == Faction.Wei ? new Vector2(0.01f, 0.54f) : new Vector2(0.41f, 0.54f);
            Vector2 targetMax = faction == Faction.Wei ? new Vector2(0.59f, 0.86f) : new Vector2(0.99f, 0.86f);
            float slideDir = faction == Faction.Wei ? -0.60f : 0.60f;
            float facingSign = faction == Faction.Wei ? 1f : -1f; // Wei faces Right (+1), Shu faces Left (-1)

            SkillActionAnimType style = GetSkillActionStyle(general);
            Color vfxCol = general.vfxPrimaryColor;
            ConfigureActionOverlaySprites(_cutInWeaponPrimaryImg, _cutInWeaponSecondaryImg, style, vfxCol);

            // Reset transforms cleanly before choreography
            ResetActionOverlayTransforms(_cutInPortraitImg.rectTransform, _cutInWeaponPrimaryImg, _cutInWeaponSecondaryImg, _cutInAuraImg);
            _cutInBattleCryText.rectTransform.localScale = Vector3.one;

            // Phase 1: Kinetic Slide-In (0.22s)
            float slideDur = 0.22f;
            float t = 0f;
            while (t < slideDur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / slideDur);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p);
                float offset = Mathf.Lerp(slideDir, 0f, ease);
                SetRect(_cutInContainer, targetMin + new Vector2(offset, 0f), targetMax + new Vector2(offset, 0f), Vector2.zero, Vector2.zero);
                if (_cutInFlashSweepImg != null)
                    _cutInFlashSweepImg.color = new Color(vfxCol.r, vfxCol.g, vfxCol.b, (1f - p) * 0.48f);
                yield return null;
            }
            SetRect(_cutInContainer, targetMin, targetMax, Vector2.zero, Vector2.zero);

            // Phase 2: Extended Animated Character Action Choreography inside the Portrait Box (1.98s)!
            float actionDur = 1.98f;
            t = 0f;
            while (t < actionDur)
            {
                t += Time.unscaledDeltaTime;
                float norm = Mathf.Clamp01(t / actionDur);

                ApplyActionChoreographyFrame(
                    style, norm, facingSign, vfxCol,
                    _cutInPortraitImg.rectTransform,
                    _cutInWeaponPrimaryImg,
                    _cutInWeaponSecondaryImg,
                    _cutInAuraImg,
                    1.0f);

                // Battle-cry calligraphy text punch at peak strike moment (~0.24..0.38)
                float cryPunch = 1.0f + 0.14f * Mathf.Exp(-Mathf.Pow((norm - 0.26f) / 0.08f, 2f));
                _cutInBattleCryText.rectTransform.localScale = Vector3.one * cryPunch;

                // Subtle banner flash pulse on strike peak
                if (_cutInFlashSweepImg != null)
                {
                    float flash = Mathf.Exp(-Mathf.Pow((norm - 0.27f) / 0.07f, 2f)) * 0.42f;
                    _cutInFlashSweepImg.color = new Color(vfxCol.r, vfxCol.g, vfxCol.b, flash);
                }
                yield return null;
            }

            // Phase 3: Smooth Kinetic Slide-Out (0.25s -> Total ~2.45s dramatic showcase!)
            float outDur = 0.25f;
            t = 0f;
            while (t < outDur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / outDur);
                float ease = p * p;
                float offset = Mathf.Lerp(0f, slideDir, ease);
                SetRect(_cutInContainer, targetMin + new Vector2(offset, 0f), targetMax + new Vector2(offset, 0f), Vector2.zero, Vector2.zero);
                yield return null;
            }

            ResetActionOverlayTransforms(_cutInPortraitImg.rectTransform, _cutInWeaponPrimaryImg, _cutInWeaponSecondaryImg, _cutInAuraImg);
            _cutInBattleCryText.rectTransform.localScale = Vector3.one;
            SkillCutInPanel.SetActive(false);
        }

        private IEnumerator AnimatePortraitActionInBox(SlotAnimOverlay ov, GeneralDefinition general, Faction faction, float totalDur)
        {
            SkillActionAnimType style = GetSkillActionStyle(general);
            Color vfxCol = general.vfxPrimaryColor;
            float facingSign = faction == Faction.Wei ? 1f : -1f;
            ConfigureActionOverlaySprites(ov.weaponPrimary, ov.weaponSecondary, style, vfxCol);

            Color origOutline = ov.cardOutline != null ? ov.cardOutline.effectColor : ColAntiqueGold;
            float t = 0f;
            while (t < totalDur)
            {
                t += Time.unscaledDeltaTime;
                float norm = Mathf.Clamp01(t / totalDur);
                ApplyActionChoreographyFrame(
                    style, norm, facingSign, vfxCol,
                    ov.portraitRect, ov.weaponPrimary, ov.weaponSecondary, ov.glowBg, 0.52f);

                if (ov.cardOutline != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(norm * Mathf.PI * 6f);
                    ov.cardOutline.effectColor = Color.Lerp(vfxCol, ColBrightGold, pulse);
                }
                yield return null;
            }

            ResetActionOverlayTransforms(ov.portraitRect, ov.weaponPrimary, ov.weaponSecondary, ov.glowBg);
            if (ov.cardOutline != null) ov.cardOutline.effectColor = origOutline;
            ov.activeCoroutine = null;
        }

        private void ConfigureActionOverlaySprites(Image wp1, Image wp2, SkillActionAnimType style, Color vfxCol)
        {
            if (wp1 == null || wp2 == null) return;
            switch (style)
            {
                case SkillActionAnimType.RaiseSword:
                    wp1.sprite = _spriteSword;
                    wp2.sprite = _spriteSlashArc;
                    break;
                case SkillActionAnimType.DrawBow:
                    wp1.sprite = _spriteBow;
                    wp2.sprite = _spriteArrow;
                    break;
                case SkillActionAnimType.SpearThrust:
                    wp1.sprite = _spriteSpear;
                    wp2.sprite = _spriteSlashArc;
                    break;
                case SkillActionAnimType.FanFireCast:
                    wp1.sprite = _spriteFan;
                    wp2.sprite = _spriteShockRing;
                    break;
                case SkillActionAnimType.ThunderRoar:
                    wp1.sprite = _spriteShockRing;
                    wp2.sprite = _spriteShockRing;
                    break;
            }
            wp1.color = new Color(1f, 1f, 1f, 0f);
            wp2.color = new Color(vfxCol.r, vfxCol.g, vfxCol.b, 0f);
        }

        private static void ResetActionOverlayTransforms(RectTransform portraitRt, Image wp1, Image wp2, Image aura)
        {
            if (portraitRt != null)
            {
                portraitRt.anchoredPosition = Vector2.zero;
                portraitRt.localRotation = Quaternion.identity;
                portraitRt.localScale = Vector3.one;
            }
            if (wp1 != null)
            {
                wp1.rectTransform.anchoredPosition = Vector2.zero;
                wp1.rectTransform.localRotation = Quaternion.identity;
                wp1.rectTransform.localScale = Vector3.one;
                wp1.color = new Color(1f, 1f, 1f, 0f);
            }
            if (wp2 != null)
            {
                wp2.rectTransform.anchoredPosition = Vector2.zero;
                wp2.rectTransform.localRotation = Quaternion.identity;
                wp2.rectTransform.localScale = Vector3.one;
                wp2.color = new Color(1f, 1f, 1f, 0f);
            }
            if (aura != null)
            {
                aura.rectTransform.localScale = Vector3.one;
                aura.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        /// <summary>
        /// Drives per-frame character motion & animated weapon/energy overlay inside a portrait box
        /// (Raise Sword & Slash, Draw Bow & Shoot Arrow, Rapid Spear Thrusts, Fan Fire Cast, Thunder Roar).
        /// </summary>
        private static void ApplyActionChoreographyFrame(
            SkillActionAnimType style,
            float norm,
            float facing,
            Color vfxCol,
            RectTransform portraitRt,
            Image wp1,
            Image wp2,
            Image aura,
            float motionScale)
        {
            if (portraitRt == null) return;
            float amp = 26f * motionScale;

            // Pulsing backdrop aura behind the general
            if (aura != null)
            {
                float auraAlpha = Mathf.Sin(norm * Mathf.PI) * (0.58f + 0.22f * Mathf.Sin(norm * Mathf.PI * 5f));
                aura.color = new Color(vfxCol.r, vfxCol.g, vfxCol.b, Mathf.Clamp01(auraAlpha));
                aura.rectTransform.localScale = Vector3.one * (0.95f + 0.25f * Mathf.Sin(norm * Mathf.PI * 2f));
            }

            switch (style)
            {
                case SkillActionAnimType.RaiseSword:
                    // 0.00..0.24: Raise Sword high overhead! | 0.24..0.44: Explosive diagonal cleave! | 0.44..1.0: Heroic hold + sheen
                    if (norm < 0.24f)
                    {
                        float p = norm / 0.24f;
                        float ease = 1f - (1f - p) * (1f - p);
                        portraitRt.anchoredPosition = new Vector2(-facing * amp * 0.45f * ease, amp * 0.65f * ease);
                        portraitRt.localRotation = Quaternion.Euler(0f, 0f, facing * 9f * ease);
                        portraitRt.localScale = Vector3.one * (1f + 0.14f * ease);

                        if (wp1 != null)
                        {
                            wp1.color = new Color(1f, 0.96f, 0.82f, Mathf.Clamp01(p * 1.6f));
                            wp1.rectTransform.anchoredPosition = new Vector2(-facing * amp * 0.25f, amp * Mathf.Lerp(-0.4f, 0.85f, ease));
                            wp1.rectTransform.localRotation = Quaternion.Euler(0f, 0f, facing * Mathf.Lerp(-10f, 58f, ease));
                            wp1.rectTransform.localScale = new Vector3(facing * (0.9f + 0.25f * ease), 0.9f + 0.25f * ease, 1f);
                        }
                        if (wp2 != null) wp2.color = new Color(vfxCol.r, vfxCol.g, vfxCol.b, 0f);
                    }
                    else if (norm < 0.46f)
                    {
                        float p = (norm - 0.24f) / 0.22f;
                        float ease = p * p;
                        portraitRt.anchoredPosition = new Vector2(facing * Mathf.Lerp(-amp * 0.45f, amp * 0.85f, ease), Mathf.Lerp(amp * 0.65f, -amp * 0.15f, ease));
                        portraitRt.localRotation = Quaternion.Euler(0f, 0f, facing * Mathf.Lerp(9f, -11f, ease));
                        portraitRt.localScale = Vector3.one * (1.14f + 0.08f * Mathf.Sin(p * Mathf.PI));

                        if (wp1 != null)
                        {
                            wp1.color = new Color(1f, 0.98f, 0.88f, 1f);
                            wp1.rectTransform.anchoredPosition = new Vector2(facing * Mathf.Lerp(-amp * 0.25f, amp * 0.95f, ease), Mathf.Lerp(amp * 0.85f, -amp * 0.55f, ease));
                            wp1.rectTransform.localRotation = Quaternion.Euler(0f, 0f, facing * Mathf.Lerp(58f, -72f, ease));
                            wp1.rectTransform.localScale = new Vector3(facing * 1.20f, 1.20f, 1f);
                        }
                        if (wp2 != null)
                        {
                            float arcAlpha = Mathf.Sin(p * Mathf.PI) * 0.98f;
                            wp2.color = new Color(vfxCol.r, vfxCol.g, vfxCol.b, arcAlpha);
                            wp2.rectTransform.anchoredPosition = new Vector2(facing * amp * 0.35f * p, 0f);
                            wp2.rectTransform.localRotation = Quaternion.Euler(0f, 0f, facing * Mathf.Lerp(32f, -38f, p));
                            wp2.rectTransform.localScale = new Vector3(facing * (0.85f + 0.55f * p), 0.85f + 0.55f * p, 1f);
                        }
                    }
                    else
                    {
                        float p = (norm - 0.46f) / 0.54f;
                        float breathe = Mathf.Sin(p * Mathf.PI * 2f) * 0.03f;
                        portraitRt.anchoredPosition = new Vector2(facing * Mathf.Lerp(amp * 0.85f, amp * 0.20f, p), Mathf.Lerp(-amp * 0.15f, amp * 0.08f, p));
                        portraitRt.localRotation = Quaternion.Euler(0f, 0f, facing * Mathf.Lerp(-11f, -2f, p));
                        portraitRt.localScale = Vector3.one * (1.12f - 0.06f * p + breathe);
                        if (wp1 != null)
                        {
                            wp1.color = new Color(1f, 0.95f, 0.78f, Mathf.Clamp01(1f - p * 1.15f));
                            wp1.rectTransform.anchoredPosition = new Vector2(facing * amp * 0.75f, -amp * 0.35f);
                            wp1.rectTransform.localRotation = Quaternion.Euler(0f, 0f, facing * -62f);
                            wp1.rectTransform.localScale = new Vector3(facing * 1.10f, 1.10f, 1f);
                        }
                        if (wp2 != null) wp2.color = new Color(vfxCol.r, vfxCol.g, vfxCol.b, Mathf.Max(0f, (0.35f - p) * 1.5f));
                    }
                    break;

                case SkillActionAnimType.DrawBow:
                    // 0.00..0.34: Draw Bow & Charge Arrow! | 0.34..0.58: Release blazing arrow streak across box! | 0.58..1.0: Follow-through
                    if (norm < 0.34f)
                    {
                        float p = norm / 0.34f;
                        float jitter = Mathf.Sin(norm * 85f) * 2.2f * p * motionScale; // Bowstring tension tremble!
                        portraitRt.anchoredPosition = new Vector2(-facing * amp * 0.65f * p + jitter, amp * 0.20f * p);
                        portraitRt.localRotation = Quaternion.Euler(0f, 0f, facing * 8f * p);
                        portraitRt.localScale = Vector3.one * (1f + 0.13f * p);

                        if (wp1 != null)
                        {
                            // Curved War Bow held forward
                            wp1.color = new Color(1f, 0.90f, 0.58f, Mathf.Clamp01(p * 2f));
                            wp1.rectTransform.anchoredPosition = new Vector2(facing * amp * 0.55f, amp * 0.08f);
                            wp1.rectTransform.localRotation = Quaternion.identity;
                            wp1.rectTransform.localScale = new Vector3(facing * 1.05f, 1.05f, 1f);
                        }
                        if (wp2 != null)
                        {
                            // Glowing arrow pulling steadily back along bowstring!
                            wp2.color = Color.Lerp(vfxCol, Color.white, p * 0.65f);
                            wp2.rectTransform.anchoredPosition = new Vector2(facing * Mathf.Lerp(amp * 0.55f, -amp * 0.35f, p) + jitter, amp * 0.08f);
                            wp2.rectTransform.localRotation = Quaternion.identity;
                            wp2.rectTransform.localScale = new Vector3(facing * (0.95f + 0.25f * p), 0.95f + 0.25f * p, 1f);
                        }
                    }
                    else if (norm < 0.58f)
                    {
                        float p = (norm - 0.34f) / 0.24f;
                        float recoil = Mathf.Sin(p * Mathf.PI);
                        portraitRt.anchoredPosition = new Vector2(facing * (-amp * 0.65f + amp * 1.10f * p), amp * 0.15f * recoil);
                        portraitRt.localRotation = Quaternion.Euler(0f, 0f, facing * Mathf.Lerp(8f, -5f, p));
                        portraitRt.localScale = Vector3.one * (1.13f + 0.06f * recoil);

                        if (wp1 != null)
                        {
                            wp1.color = new Color(1f, 0.90f, 0.58f, 1f - p * 0.4f);
                            wp1.rectTransform.anchoredPosition = new Vector2(facing * amp * 0.50f, amp * 0.08f);
                            wp1.rectTransform.localScale = new Vector3(facing * 1.05f, 1.05f, 1f);
                        }
                        if (wp2 != null)
                        {
                            // Blazing arrow streaks cleanly across the skill box!
                            wp2.color = new Color(1f, 0.96f, 0.72f, 1f - p * 0.35f);
                            wp2.rectTransform.anchoredPosition = new Vector2(facing * Mathf.Lerp(-amp * 0.30f, amp * 3.8f, p), amp * 0.10f);
                            wp2.rectTransform.localScale = new Vector3(facing * (1.25f + 0.65f * p), 1.15f, 1f);
                        }
                    }
                    else
                    {
                        float p = (norm - 0.58f) / 0.42f;
                        portraitRt.anchoredPosition = new Vector2(facing * Mathf.Lerp(amp * 0.45f, amp * 0.12f, p), 0f);
                        portraitRt.localRotation = Quaternion.Euler(0f, 0f, facing * Mathf.Lerp(-5f, 0f, p));
                        portraitRt.localScale = Vector3.one * (1.10f - 0.05f * p);
                        if (wp1 != null) wp1.color = new Color(1f, 0.90f, 0.58f, Mathf.Clamp01(0.6f - p));
                        if (wp2 != null) wp2.color = new Color(1f, 1f, 1f, 0f);
                    }
                    break;

                case SkillActionAnimType.SpearThrust:
                    // 4 rapid silver dragon spear thrusts darting across the portrait box!
                    {
                        float cycle = norm * 4.0f;
                        int idx = Mathf.Min(3, Mathf.FloorToInt(cycle));
                        float cp = cycle - idx;
                        float jab = Mathf.Sin(cp * Mathf.PI);
                        float yAlt = (idx % 2 == 0 ? 1f : -1f) * amp * 0.35f;
                        float angAlt = (idx % 2 == 0 ? 12f : -12f);

                        portraitRt.anchoredPosition = new Vector2(facing * amp * (0.15f + 0.85f * jab), yAlt * 0.35f);
                        portraitRt.localRotation = Quaternion.Euler(0f, 0f, -facing * 7f * jab);
                        portraitRt.localScale = Vector3.one * (1.06f + 0.12f * jab);

                        if (wp1 != null)
                        {
                            float fade = norm < 0.85f ? 1f : Mathf.Clamp01((1f - norm) / 0.15f);
                            wp1.color = new Color(0.92f, 0.98f, 1f, fade * (0.55f + 0.45f * jab));
                            wp1.rectTransform.anchoredPosition = new Vector2(facing * Mathf.Lerp(-amp * 0.75f, amp * 1.25f, jab), yAlt);
                            wp1.rectTransform.localRotation = Quaternion.Euler(0f, 0f, facing * angAlt);
                            wp1.rectTransform.localScale = new Vector3(facing * (1.10f + 0.30f * jab), 1.05f, 1f);
                        }
                        if (wp2 != null)
                        {
                            wp2.color = new Color(vfxCol.r, vfxCol.g, vfxCol.b, jab * 0.80f);
                            wp2.rectTransform.anchoredPosition = new Vector2(facing * amp * 0.65f * jab, yAlt);
                            wp2.rectTransform.localRotation = Quaternion.Euler(0f, 0f, facing * (angAlt - 18f));
                            wp2.rectTransform.localScale = new Vector3(facing * (0.9f + 0.45f * jab), 0.9f + 0.45f * jab, 1f);
                        }
                    }
                    break;

                case SkillActionAnimType.FanFireCast:
                    // Regal levitation + sweeping carved feather fan + blazing rotating rune/flame ring!
                    {
                        float lift = Mathf.Sin(norm * Mathf.PI);
                        float sweep = Mathf.Sin(norm * Mathf.PI * 2.5f);
                        portraitRt.anchoredPosition = new Vector2(facing * amp * 0.25f * sweep, amp * 0.42f * lift);
                        portraitRt.localRotation = Quaternion.Euler(0f, 0f, -facing * 4f * sweep);
                        portraitRt.localScale = Vector3.one * (1.04f + 0.12f * lift);

                        if (wp1 != null)
                        {
                            wp1.color = new Color(1f, 0.96f, 0.86f, Mathf.Clamp01(lift * 1.45f));
                            wp1.rectTransform.anchoredPosition = new Vector2(facing * amp * (0.25f + 0.55f * sweep), amp * 0.15f);
                            wp1.rectTransform.localRotation = Quaternion.Euler(0f, 0f, facing * (-32f + 78f * (0.5f + 0.5f * sweep)));
                            wp1.rectTransform.localScale = new Vector3(facing * 1.05f, 1.05f, 1f);
                        }
                        if (wp2 != null)
                        {
                            float ringP = (norm * 1.8f) % 1.0f;
                            wp2.color = new Color(vfxCol.r, vfxCol.g, vfxCol.b, (1f - ringP) * 0.92f * Mathf.Clamp01(lift * 1.5f));
                            wp2.rectTransform.anchoredPosition = Vector2.zero;
                            wp2.rectTransform.localRotation = Quaternion.Euler(0f, 0f, norm * 240f * facing);
                            wp2.rectTransform.localScale = Vector3.one * (0.55f + 1.15f * ringP);
                        }
                    }
                    break;

                case SkillActionAnimType.ThunderRoar:
                    // Fierce war-cry swell + intense portrait tremor + dual expanding thunder shockwave rings!
                    {
                        float roarEnv = Mathf.Sin(norm * Mathf.PI);
                        float shake = (norm > 0.12f && norm < 0.72f) ? 1f : 0.25f;
                        float sx = Mathf.Sin(norm * 120f) * 6.5f * shake * motionScale;
                        float sy = Mathf.Cos(norm * 95f) * 5.0f * shake * motionScale;
                        portraitRt.anchoredPosition = new Vector2(sx, amp * 0.22f * roarEnv + sy);
                        portraitRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(norm * 75f) * 4.5f * shake);
                        portraitRt.localScale = Vector3.one * (1.04f + 0.20f * roarEnv);

                        if (wp1 != null)
                        {
                            float r1 = (norm * 2.2f) % 1.0f;
                            wp1.color = new Color(vfxCol.r, vfxCol.g, vfxCol.b, (1f - r1) * 0.95f * roarEnv);
                            wp1.rectTransform.anchoredPosition = Vector2.zero;
                            wp1.rectTransform.localScale = Vector3.one * (0.45f + 1.35f * r1);
                        }
                        if (wp2 != null)
                        {
                            float r2 = ((norm * 2.2f) + 0.5f) % 1.0f;
                            wp2.color = new Color(1f, 0.92f, 0.55f, (1f - r2) * 0.85f * roarEnv);
                            wp2.rectTransform.anchoredPosition = Vector2.zero;
                            wp2.rectTransform.localScale = Vector3.one * (0.45f + 1.35f * r2);
                        }
                    }
                    break;
            }
        }

        private static Image CreateOverlayImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var img = new GameObject(name).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        // ======================================================================
        // PROCEDURAL CRISP 128x128 ACTION WEAPON & VFX SPRITES (ZERO MISSING ASSETS)
        // ======================================================================
        private void BuildProceduralActionSprites()
        {
            _spriteSword = BuildActionSprite(128, (u, v) =>
            {
                // Sleek diagonal ancient Chinese sword / crescent blade pointing upper-right
                float dx = u - 0.5f, dy = v - 0.5f;
                // Rotate -45 deg into blade space (bx along blade, by perpendicular)
                float bx = (dx + dy) * 0.7071f;
                float by = (-dx + dy) * 0.7071f;
                // Blade body (bx from -0.18 to +0.58) with slight crescent belly near tip
                float curve = 0.045f * Mathf.Sin(Mathf.Clamp01((bx + 0.18f) / 0.76f) * Mathf.PI);
                float tipTaper = bx > 0.32f ? Mathf.Clamp01(1f - (bx - 0.32f) / 0.26f) : 1f;
                float halfW = (0.042f + 0.022f * Mathf.Clamp01((bx - 0.15f) / 0.25f)) * tipTaper;
                if (bx >= -0.18f && bx <= 0.58f && Mathf.Abs(by - curve) <= halfW)
                {
                    float edge = 1f - Mathf.Abs(by - curve) / Mathf.Max(0.005f, halfW);
                    return new Color(0.92f + 0.08f * edge, 0.96f + 0.04f * edge, 1.0f, Mathf.Clamp01(edge * 2.2f));
                }
                // Golden crossguard around bx = -0.18
                if (Mathf.Abs(bx + 0.18f) <= 0.032f && Mathf.Abs(by) <= 0.145f)
                    return new Color(0.98f, 0.80f, 0.32f, 1f);
                // Crimson-gold hilt (bx from -0.44 to -0.18)
                if (bx >= -0.44f && bx < -0.18f && Mathf.Abs(by) <= 0.028f)
                    return new Color(0.75f, 0.20f, 0.14f, 1f);
                if (Mathf.Sqrt((bx + 0.45f) * (bx + 0.45f) + by * by) <= 0.045f)
                    return new Color(0.98f, 0.82f, 0.35f, 1f);
                return Color.clear;
            });

            _spriteBow = BuildActionSprite(128, (u, v) =>
            {
                // Curved Three Kingdoms recurve war bow facing right (+u) with taut bowstring
                float dx = u - 0.45f, dy = v - 0.5f;
                float r = Mathf.Sqrt(dx * dx * 1.45f + dy * dy);
                if (dx > -0.06f && Mathf.Abs(r - 0.37f) < 0.032f && Mathf.Abs(dy) < 0.41f)
                {
                    float glow = 1f - Mathf.Abs(r - 0.37f) / 0.032f;
                    return new Color(0.96f, 0.78f, 0.36f, Mathf.Clamp01(glow * 1.8f));
                }
                // Taut bowstring at dx = -0.05
                if (Mathf.Abs(dx + 0.05f) < 0.011f && Mathf.Abs(dy) < 0.36f)
                    return new Color(1f, 0.96f, 0.82f, 0.90f);
                return Color.clear;
            });

            _spriteArrow = BuildActionSprite(128, (u, v) =>
            {
                float dy = Mathf.Abs(v - 0.5f);
                // Glowing arrow shaft pointing right
                if (u >= 0.10f && u <= 0.78f && dy <= 0.022f)
                    return new Color(1f, 0.92f, 0.62f, 1f);
                // Sharp triangular arrowhead (0.76 -> 0.96)
                if (u > 0.74f && u <= 0.96f)
                {
                    float hw = (1f - (u - 0.74f) / 0.22f) * 0.095f;
                    if (dy <= hw) return new Color(1f, 0.98f, 0.90f, 1f);
                }
                // Crimson fletching feathers (0.08 -> 0.24)
                if (u >= 0.06f && u <= 0.24f)
                {
                    float fBand = Mathf.Abs(dy - (0.02f + (0.24f - u) * 0.45f));
                    if (fBand < 0.026f) return new Color(0.96f, 0.32f, 0.18f, 0.95f);
                }
                return Color.clear;
            });

            _spriteSpear = BuildActionSprite(128, (u, v) =>
            {
                float dy = Mathf.Abs(v - 0.5f);
                if (u >= 0.04f && u <= 0.66f && dy <= 0.022f)
                    return new Color(0.76f, 0.60f, 0.36f, 0.95f);
                // Crimson tassel collar
                if (u >= 0.56f && u <= 0.67f && dy <= 0.075f * (1f - Mathf.Abs(u - 0.61f) / 0.07f))
                    return new Color(0.95f, 0.22f, 0.16f, 0.98f);
                // Silver Dragon spearhead
                if (u >= 0.66f && u <= 0.98f)
                {
                    float t = (u - 0.66f) / 0.32f;
                    float hw = Mathf.Sin(Mathf.Pow(t, 0.65f) * Mathf.PI) * 0.085f;
                    if (dy <= hw) return new Color(0.88f, 0.96f, 1.0f, 1f);
                }
                return Color.clear;
            });

            _spriteFan = BuildActionSprite(128, (u, v) =>
            {
                // Carved Zhuge Liang feather fan radiating from bottom-left pivot
                float dx = u - 0.32f, dy = v - 0.25f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                // Handle
                if (r < 0.20f && Mathf.Abs(ang - 42f) < 12f)
                    return new Color(0.88f, 0.72f, 0.34f, 1f);
                // Feather fan arc (angles 5° to 85°)
                if (r >= 0.16f && r <= 0.62f && ang >= 5f && ang <= 85f)
                {
                    float featherRib = 0.72f + 0.28f * Mathf.Sin(ang * 0.65f);
                    float edge = Mathf.Clamp01((0.62f - r) / 0.06f);
                    return new Color(0.95f * featherRib, 0.94f * featherRib, 0.90f * featherRib, edge * 0.96f);
                }
                return Color.clear;
            });

            _spriteSlashArc = BuildActionSprite(128, (u, v) =>
            {
                // Blazing curved crescent slash energy sweep!
                float dx = u - 0.38f, dy = v - 0.50f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float arcFade = Mathf.Clamp01(Mathf.Cos(ang * 1.15f));
                if (arcFade <= 0.02f) return Color.clear;
                float thickness = 0.095f * arcFade;
                float dist = Mathf.Abs(r - 0.40f);
                if (dist < thickness)
                {
                    float core = 1f - dist / thickness;
                    return new Color(1f, 0.98f, 0.90f, Mathf.Pow(core, 0.7f) * arcFade);
                }
                return Color.clear;
            });

            _spriteShockRing = BuildActionSprite(128, (u, v) =>
            {
                float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f));
                float dOuter = Mathf.Abs(r - 0.42f);
                float dInner = Mathf.Abs(r - 0.31f);
                float a = Mathf.Clamp01(1f - dOuter / 0.048f) + 0.55f * Mathf.Clamp01(1f - dInner / 0.028f);
                return a > 0.02f ? new Color(1f, 0.97f, 0.88f, Mathf.Clamp01(a)) : Color.clear;
            });

            _spriteRadialGlow = BuildActionSprite(96, (u, v) =>
            {
                float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.85f);
                return new Color(1f, 1f, 1f, a);
            });

            _spritePadlock = BuildActionSprite(64, (u, v) =>
            {
                float dx = u - 0.5f;
                if (Mathf.Abs(dx) <= 0.30f && v >= 0.14f && v <= 0.56f)
                {
                    float khR = Mathf.Sqrt(dx * dx + (v - 0.39f) * (v - 0.39f));
                    if (khR < 0.065f || (Mathf.Abs(dx) < 0.032f && v >= 0.24f && v <= 0.39f))
                        return new Color(0.10f, 0.08f, 0.06f, 1f);
                    return new Color(0.95f, 0.78f, 0.34f, 1f);
                }
                if (v >= 0.52f)
                {
                    float sr = Mathf.Sqrt(dx * dx + (v - 0.56f) * (v - 0.56f));
                    if (sr >= 0.14f && sr <= 0.24f)
                        return new Color(0.88f, 0.82f, 0.68f, 1f);
                }
                return Color.clear;
            });
        }

        private static Sprite BuildActionSprite(int size, Func<float, float, Color> pixelFn)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    pixels[y * size + x] = pixelFn(u, v);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private void BuildGateBreachAlertBanner(Transform parent)
        {
            var panel = CreatePanel("GateBreachWarningBanner", parent, new Color(0.38f, 0.07f, 0.06f, 0.94f), ColBrightGold);
            _gateBreachBanner = panel.gameObject;
            SetRect(panel.rectTransform, new Vector2(0.22f, 0.81f), new Vector2(0.78f, 0.90f), Vector2.zero, Vector2.zero);

            _gateBreachBannerText = CreateText("BreachText", _gateBreachBanner.transform,
                "城门告破！曹魏军团大呼「冲啊！」杀入剑阁防线！", _titleFont, 32, ColBrightGold, TextAnchor.MiddleCenter);
            SetRect(_gateBreachBannerText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        private void ShowGateBreachBanner()
        {
            if (_gateBreachBanner == null) return;
            if (_gateBreachBannerText != null)
            {
                _gateBreachBannerText.text = L(
                    "GATE BREACHED! Cao Wei charges into Jiange Pass!",
                    "城门告破！曹魏军团大呼「冲啊！杀啊！」杀入剑阁防线！");
            }
            StartCoroutine(ShowBannerRoutine());
        }

        private IEnumerator ShowBannerRoutine()
        {
            _gateBreachBanner.SetActive(true);
            yield return new WaitForSeconds(3.2f);
            if (_gateBreachBanner != null) _gateBreachBanner.SetActive(false);
        }

        // ======================================================================
        // SETTINGS MODAL (DIFFICULTY, BGM/SFX SLIDERS, KEYBIND REMAPPING)
        // ======================================================================
        private void BuildSettingsModal(Transform parent)
        {
            var modal = CreatePanel("SettingsModal", parent, new Color(0.04f, 0.045f, 0.058f, 0.97f), ColAntiqueGold);
            SettingsModalPanel = modal.gameObject;
            SetRect(modal.rectTransform, new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.88f), Vector2.zero, Vector2.zero);

            _settingsTitleText = CreateText("SettingsTitle", SettingsModalPanel.transform, "Settings  |  Difficulty · Audio · Keybinds", _titleFont, 34, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(_settingsTitleText.rectTransform, new Vector2(0.04f, 0.88f), new Vector2(0.62f, 0.97f), Vector2.zero, Vector2.zero);

            var modalLangBtn = CreateGoldButton("BtnModalLang", SettingsModalPanel.transform, "Language: English", 17, false, ToggleLanguage);
            SetRect(modalLangBtn.GetComponent<RectTransform>(), new Vector2(0.63f, 0.89f), new Vector2(0.79f, 0.96f), Vector2.zero, Vector2.zero);
            _modalLangBtnText = modalLangBtn.GetComponentInChildren<Text>();

            var closeBtn = CreateGoldButton("BtnCloseSettings", SettingsModalPanel.transform, "✕", 24, true, () =>
            {
                _waitingRebindAction = null;
                AudioManager.Instance?.PlayUiClick();
                SettingsModalPanel.SetActive(false);
            });
            closeBtn.GetComponent<Image>().color = new Color(0.75f, 0.12f, 0.12f, 0.98f);
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.91f, 0.895f), new Vector2(0.965f, 0.965f), Vector2.zero, Vector2.zero);
            _settingsCloseBtnText = closeBtn.GetComponentInChildren<Text>();
            _settingsCloseBtnText.color = Color.white;

            // LEFT COLUMN: Difficulty (Low / Medium / High) + Audio Sliders (BGM / SFX)
            _diffHeaderText = CreateText("DiffHeader", SettingsModalPanel.transform, "Difficulty (COC Legend Stat Scaling)", _titleFont, 23, ColAntiqueGold, TextAnchor.MiddleLeft);
            SetRect(_diffHeaderText.rectTransform, new Vector2(0.04f, 0.77f), new Vector2(0.48f, 0.84f), Vector2.zero, Vector2.zero);

            string[] diffNames = { "Low", "Medium", "High" };
            for (int i = 0; i < 3; i++)
            {
                DifficultyLevel lv = (DifficultyLevel)i;
                float x0 = 0.04f + i * 0.148f;
                var dBtn = CreateGoldButton("BtnDiff_" + lv, SettingsModalPanel.transform, diffNames[i], 19, false, () =>
                {
                    if (BattleManager.Instance != null && BattleManager.Instance.IsBattleActive)
                    {
                        AudioManager.Instance?.PlayUiClick();
                        RefreshSettingsUI();
                        return;
                    }
                    PlayerProgressionManager.Instance.State.difficulty = lv;
                    PlayerProgressionManager.Instance.Save();
                    AudioManager.Instance?.PlayUiClick();
                    RefreshSettingsUI();
                    RefreshPrepScreen();
                    RefreshTopBar();
                });
                SetRect(dBtn.GetComponent<RectTransform>(), new Vector2(x0, 0.65f), new Vector2(x0 + 0.135f, 0.75f), Vector2.zero, Vector2.zero);
                _diffButtons[i] = dBtn;
            }

            _diffRuleDescText = CreateText("DiffRuleDesc", SettingsModalPanel.transform, "", _bodyFont, 16, ColColdWhite, TextAnchor.MiddleLeft);
            SetRect(_diffRuleDescText.rectTransform, new Vector2(0.04f, 0.53f), new Vector2(0.47f, 0.63f), Vector2.zero, Vector2.zero);

            _audioHeaderText = CreateText("AudioHeader", SettingsModalPanel.transform, "Audio Volume", _titleFont, 23, ColAntiqueGold, TextAnchor.MiddleLeft);
            SetRect(_audioHeaderText.rectTransform, new Vector2(0.04f, 0.43f), new Vector2(0.45f, 0.50f), Vector2.zero, Vector2.zero);

            BuildAudioSliderRow(SettingsModalPanel.transform, "BGM Volume", 0.32f, out _bgmLabelText, out _bgmSlider, out _bgmValueText, val =>
            {
                var prog = PlayerProgressionManager.Instance;
                prog.State.bgmVolume = val;
                AudioManager.Instance?.ApplySettings(prog.State.bgmVolume, prog.State.sfxVolume, prog.State.voiceVolume);
                prog.Save();
                _bgmValueText.text = Mathf.RoundToInt(val * 100f) + "%";
            });

            BuildAudioSliderRow(SettingsModalPanel.transform, "SFX Volume", 0.21f, out _sfxLabelText, out _sfxSlider, out _sfxValueText, val =>
            {
                var prog = PlayerProgressionManager.Instance;
                prog.State.sfxVolume = val;
                AudioManager.Instance?.ApplySettings(prog.State.bgmVolume, prog.State.sfxVolume, prog.State.voiceVolume);
                prog.Save();
                _sfxValueText.text = Mathf.RoundToInt(val * 100f) + "%";
            });

            BuildAudioSliderRow(SettingsModalPanel.transform, "Voice Volume", 0.10f, out _voiceLabelText, out _voiceSlider, out _voiceValueText, val =>
            {
                var prog = PlayerProgressionManager.Instance;
                prog.State.voiceVolume = val;
                AudioManager.Instance?.ApplySettings(prog.State.bgmVolume, prog.State.sfxVolume, prog.State.voiceVolume);
                prog.Save();
                _voiceValueText.text = Mathf.RoundToInt(val * 100f) + "%";
            });

            // RIGHT COLUMN: Customizable Keybindings
            _keyHeaderText = CreateText("KeyHeader", SettingsModalPanel.transform, "Keybindings (Click button then press any key)", _titleFont, 23, ColAntiqueGold, TextAnchor.MiddleLeft);
            SetRect(_keyHeaderText.rectTransform, new Vector2(0.52f, 0.77f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero);

            (string id, string label)[] rows =
            {
                ("skill1", "General 1 Skill"),
                ("skill2", "General 2 Skill"),
                ("skill3", "General 3 Skill"),
                ("pause",  "Tactical Pause"),
                ("speed",  "Battle Speed"),
                ("cam",    "Reset Camera")
            };

            _keybindButtonLabels.Clear();
            _keyRowLabelTexts.Clear();
            for (int i = 0; i < rows.Length; i++)
            {
                float top = 0.74f - i * 0.11f;
                string actId = rows[i].id;
                var rLbl = CreateText("KeyLbl_" + actId, SettingsModalPanel.transform, rows[i].label, _bodyFont, 18, ColColdWhite, TextAnchor.MiddleLeft);
                SetRect(rLbl.rectTransform, new Vector2(0.52f, top - 0.09f), new Vector2(0.76f, top), Vector2.zero, Vector2.zero);
                _keyRowLabelTexts.Add(rLbl);

                var kBtn = CreateGoldButton("KeyBtn_" + actId, SettingsModalPanel.transform, "[Q]", 19, false, () =>
                {
                    _waitingRebindAction = actId;
                    AudioManager.Instance?.PlayUiClick();
                    RefreshSettingsUI();
                });
                SetRect(kBtn.GetComponent<RectTransform>(), new Vector2(0.77f, top - 0.085f), new Vector2(0.95f, top - 0.005f), Vector2.zero, Vector2.zero);
                _keybindButtonLabels[actId] = kBtn.GetComponentInChildren<Text>();
            }
        }

        private void BuildAudioSliderRow(Transform parent, string title, float y0, out Text labelText, out Slider slider, out Text valText, Action<float> onChanged)
        {
            labelText = CreateText("Lbl_" + title, parent, title, _bodyFont, 18, ColColdWhite, TextAnchor.MiddleLeft);
            SetRect(labelText.rectTransform, new Vector2(0.04f, y0), new Vector2(0.21f, y0 + 0.09f), Vector2.zero, Vector2.zero);

            var sliderGo = new GameObject("Slider_" + title);
            var srt = sliderGo.AddComponent<RectTransform>();
            srt.SetParent(parent, false);
            SetRect(srt, new Vector2(0.22f, y0 + 0.025f), new Vector2(0.41f, y0 + 0.065f), Vector2.zero, Vector2.zero);

            var bg = CreatePanel("Bg", sliderGo.transform, new Color(0.15f, 0.16f, 0.20f, 1f), ColAntiqueGold);
            SetRect(bg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var fillArea = new GameObject("FillArea").AddComponent<RectTransform>();
            fillArea.SetParent(sliderGo.transform, false);
            SetRect(fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var fill = new GameObject("Fill").AddComponent<Image>();
            fill.color = ColAntiqueGold;
            fill.transform.SetParent(fillArea, false);
            SetRect(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fill.rectTransform;
            slider.targetGraphic = bg;
            slider.onValueChanged.AddListener(v => onChanged(v));

            valText = CreateText("Val_" + title, parent, "80%", _bodyFont, 19, ColBrightGold, TextAnchor.MiddleRight);
            SetRect(valText.rectTransform, new Vector2(0.415f, y0), new Vector2(0.475f, y0 + 0.09f), Vector2.zero, Vector2.zero);
        }

        private void BuildQuitConfirmModal(Transform parent)
        {
            var backdrop = CreatePanel("QuitConfirmModal", parent, new Color(0.01f, 0.012f, 0.02f, 0.78f), new Color(0f, 0f, 0f, 0f));
            QuitConfirmModalPanel = backdrop.gameObject;
            SetRect(backdrop.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var dialog = CreatePanel("QuitConfirmDialog", backdrop.transform, new Color(0.05f, 0.055f, 0.075f, 0.98f), ColBrightGold);
            SetRect(dialog.rectTransform, new Vector2(0.32f, 0.34f), new Vector2(0.68f, 0.66f), Vector2.zero, Vector2.zero);

            _quitTitleText = CreateText("QuitTitle", dialog.transform, "Exit Game?", _titleFont, 38, ColBrightGold, TextAnchor.MiddleCenter);
            SetRect(_quitTitleText.rectTransform, new Vector2(0.08f, 0.66f), new Vector2(0.92f, 0.90f), Vector2.zero, Vector2.zero);

            _quitBodyText = CreateText("QuitBody", dialog.transform, "Are you sure you want to exit Jiange: Three Kingdoms?", _bodyFont, 21, ColColdWhite, TextAnchor.MiddleCenter);
            SetRect(_quitBodyText.rectTransform, new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.65f), Vector2.zero, Vector2.zero);

            var yesBtn = CreateGoldButton("BtnQuitYes", dialog.transform, "Yes · Quit", 22, true, ConfirmQuitGame);
            SetRect(yesBtn.GetComponent<RectTransform>(), new Vector2(0.10f, 0.11f), new Vector2(0.47f, 0.31f), Vector2.zero, Vector2.zero);
            _quitYesBtnText = yesBtn.GetComponentInChildren<Text>();

            var noBtn = CreateGoldButton("BtnQuitNo", dialog.transform, "No · Cancel", 22, false, CloseQuitConfirmModal);
            SetRect(noBtn.GetComponent<RectTransform>(), new Vector2(0.53f, 0.11f), new Vector2(0.90f, 0.31f), Vector2.zero, Vector2.zero);
            _quitNoBtnText = noBtn.GetComponentInChildren<Text>();
        }

        public void OpenQuitConfirmModal()
        {
            if (QuitConfirmModalPanel == null) return;
            AudioManager.Instance?.PlayUiClick();
            if (BattleManager.Instance != null)
            {
                _wasPausedBeforeQuitModal = BattleManager.Instance.IsPaused;
                if (!_wasPausedBeforeQuitModal && BattleHudPanel != null && BattleHudPanel.activeSelf)
                    BattleManager.Instance.TogglePause();
            }
            RefreshQuitConfirmModal();
            QuitConfirmModalPanel.SetActive(true);
            QuitConfirmModalPanel.transform.SetAsLastSibling();
        }

        public void CloseQuitConfirmModal()
        {
            if (QuitConfirmModalPanel == null) return;
            AudioManager.Instance?.PlayUiClick();
            QuitConfirmModalPanel.SetActive(false);
            if (BattleManager.Instance != null && !_wasPausedBeforeQuitModal && BattleManager.Instance.IsPaused)
            {
                BattleManager.Instance.TogglePause();
            }
            RefreshTopBar();
        }

        private void ConfirmQuitGame()
        {
            AudioManager.Instance?.PlayUiClick();
            PlayerProgressionManager.Instance?.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void RefreshQuitConfirmModal()
        {
            if (_quitTitleText != null) _quitTitleText.text = L("Exit Game?", "是否退出游戏？");
            if (_quitBodyText != null)
                _quitBodyText.text = L(
                    "Are you sure you want to quit Jiange: Three Kingdoms?",
                    "确定要退出《剑阁风云：三国战略塔防》吗？");
            if (_quitYesBtnText != null) _quitYesBtnText.text = L("Yes · Quit", "确认退出 (Yes)");
            if (_quitNoBtnText != null) _quitNoBtnText.text = L("No · Cancel", "否认 / 取消 (No)");
        }

        private void BuildResultModal(Transform parent)
        {
            _resultBackdrop = CreatePanel("ResultSettlementModal", parent, new Color(0.02f, 0.02f, 0.03f, 0.72f), new Color(0f, 0f, 0f, 0f));
            ResultModalPanel = _resultBackdrop.gameObject;
            SetRect(_resultBackdrop.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            _resultGlowImg = CreateOverlayImage("ResultRadialGlow", ResultModalPanel.transform, _spriteRadialGlow, new Color(1f, 0.88f, 0.25f, 0.45f));
            SetRect(_resultGlowImg.rectTransform, new Vector2(0.16f, 0.08f), new Vector2(0.84f, 0.92f), Vector2.zero, Vector2.zero);

            _resultDialogBg = CreatePanel("ResultDialogCard", ResultModalPanel.transform, new Color(0.94f, 0.78f, 0.22f, 0.96f), new Color(1f, 0.95f, 0.45f, 1f));
            _resultDialogRect = _resultDialogBg.rectTransform;
            _resultDialogOutline = _resultDialogBg.GetComponent<Outline>();
            if (_resultDialogOutline != null) _resultDialogOutline.effectDistance = new Vector2(4f, -4f);
            SetRect(_resultDialogRect, new Vector2(0.24f, 0.20f), new Vector2(0.76f, 0.80f), Vector2.zero, Vector2.zero);

            _resultTitleText = CreateText("ResultTitle", _resultDialogBg.transform, "大获全胜！", _titleFont, 54, Color.white, TextAnchor.MiddleCenter);
            _resultTitleText.fontStyle = FontStyle.Bold;
            SetRect(_resultTitleText.rectTransform, new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);

            _resultInnerBodyBg = CreatePanel("ResultInnerBody", _resultDialogBg.transform, new Color(0.08f, 0.06f, 0.03f, 0.86f), ColBrightGold);
            SetRect(_resultInnerBodyBg.rectTransform, new Vector2(0.05f, 0.25f), new Vector2(0.95f, 0.73f), Vector2.zero, Vector2.zero);

            _resultBodyText = CreateText("ResultBody", _resultInnerBodyBg.transform, "", _bodyFont, 20, ColColdWhite, TextAnchor.MiddleCenter);
            _resultBodyText.supportRichText = true;
            SetRect(_resultBodyText.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), Vector2.zero, Vector2.zero);

            var btnPrep = CreateGoldButton("BtnReturnPrep", _resultDialogBg.transform, "Upgrades & Generals", 20, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (_resultAnimCoroutine != null) StopCoroutine(_resultAnimCoroutine);
                ResultModalPanel.SetActive(false);
                if (DifficultySuggestModalPanel != null) DifficultySuggestModalPanel.SetActive(false);
                PrepScreenPanel.SetActive(true);
                AudioManager.Instance?.StartWarBgm();
                RefreshAllUI();
            });
            SetRect(btnPrep.GetComponent<RectTransform>(), new Vector2(0.08f, 0.06f), new Vector2(0.46f, 0.20f), Vector2.zero, Vector2.zero);
            _resultPrepBtnText = btnPrep.GetComponentInChildren<Text>();

            var btnRetry = CreateGoldButton("BtnReplay", _resultDialogBg.transform, "Battle Again", 20, true, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (_resultAnimCoroutine != null) StopCoroutine(_resultAnimCoroutine);
                ResultModalPanel.SetActive(false);
                if (DifficultySuggestModalPanel != null) DifficultySuggestModalPanel.SetActive(false);
                PrepScreenPanel.SetActive(false);
                BattleHudPanel.SetActive(true);
                BattleManager.Instance?.StartNewBattle();
                RefreshAllUI();
            });
            SetRect(btnRetry.GetComponent<RectTransform>(), new Vector2(0.54f, 0.06f), new Vector2(0.92f, 0.20f), Vector2.zero, Vector2.zero);
            _resultReplayBtnText = btnRetry.GetComponentInChildren<Text>();
        }

        private void BuildDifficultySuggestModal(Transform parent)
        {
            var backdrop = CreatePanel("DifficultySuggestModal", parent, new Color(0.02f, 0.01f, 0.015f, 0.80f), new Color(0f, 0f, 0f, 0f));
            DifficultySuggestModalPanel = backdrop.gameObject;
            SetRect(backdrop.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var dialog = CreatePanel("DiffSuggestDialog", backdrop.transform, new Color(0.10f, 0.07f, 0.06f, 0.98f), new Color(1.0f, 0.78f, 0.24f, 1.0f));
            SetRect(dialog.rectTransform, new Vector2(0.28f, 0.30f), new Vector2(0.72f, 0.70f), Vector2.zero, Vector2.zero);

            _diffSuggestTitleText = CreateText("DiffSuggestTitle", dialog.transform, "连续战败 5 场 · 是否调整难度？", _titleFont, 32, new Color(1.0f, 0.86f, 0.32f, 1f), TextAnchor.MiddleCenter);
            SetRect(_diffSuggestTitleText.rectTransform, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.93f), Vector2.zero, Vector2.zero);

            _diffSuggestBodyText = CreateText("DiffSuggestBody", dialog.transform, "", _bodyFont, 20, ColColdWhite, TextAnchor.MiddleCenter);
            SetRect(_diffSuggestBodyText.rectTransform, new Vector2(0.06f, 0.31f), new Vector2(0.94f, 0.69f), Vector2.zero, Vector2.zero);

            _diffSuggestLowerBtn = CreateGoldButton("BtnLowerDiff", dialog.transform, "Lower Difficulty", 20, true, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                var prog = PlayerProgressionManager.Instance;
                if (prog != null)
                {
                    if (prog.State.difficulty > DifficultyLevel.Low)
                        prog.State.difficulty = (DifficultyLevel)((int)prog.State.difficulty - 1);
                    prog.ResetConsecutiveDefeats();
                }
                DifficultySuggestModalPanel.SetActive(false);
                ResultModalPanel.SetActive(false);
                PrepScreenPanel.SetActive(true);
                AudioManager.Instance?.StartWarBgm();
                RefreshAllUI();
            });
            SetRect(_diffSuggestLowerBtn.GetComponent<RectTransform>(), new Vector2(0.08f, 0.09f), new Vector2(0.47f, 0.26f), Vector2.zero, Vector2.zero);
            _diffSuggestLowerBtnText = _diffSuggestLowerBtn.GetComponentInChildren<Text>();

            var keepBtn = CreateGoldButton("BtnKeepDiff", dialog.transform, "Keep Difficulty", 20, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                PlayerProgressionManager.Instance?.ResetConsecutiveDefeats();
                DifficultySuggestModalPanel.SetActive(false);
            });
            SetRect(keepBtn.GetComponent<RectTransform>(), new Vector2(0.53f, 0.09f), new Vector2(0.92f, 0.26f), Vector2.zero, Vector2.zero);
            _diffSuggestKeepBtnText = keepBtn.GetComponentInChildren<Text>();
        }

        private void ShowDifficultySuggestIfNeeded()
        {
            var prog = PlayerProgressionManager.Instance;
            if (prog == null || DifficultySuggestModalPanel == null) return;
            if (prog.State.consecutiveDefeats < 5) return;

            bool canLower = prog.State.difficulty > DifficultyLevel.Low;
            string curDiff = prog.State.difficulty == DifficultyLevel.High
                ? L("High", "高难度")
                : (prog.State.difficulty == DifficultyLevel.Medium ? L("Medium", "中难度") : L("Low", "低难度"));
            string nextDiff = prog.State.difficulty == DifficultyLevel.High ? L("Medium", "中难度") : L("Low", "低难度");

            if (canLower)
            {
                _diffSuggestTitleText.text = L($"5 Consecutive Defeats · Lower Difficulty?", $"已连续战败 {prog.State.consecutiveDefeats} 场 · 是否降低难度？");
                _diffSuggestBodyText.text = IsEn
                    ? $"You have lost {prog.State.consecutiveDefeats} battles in a row on [{curDiff}] difficulty.\n\nWould you like to lower difficulty to [{nextDiff}] (slower, less HP/ATK enemies) and return to Prep Camp?"
                    : $"检测到您已在【{curDiff}】下连续战败 {prog.State.consecutiveDefeats} 场。\n\n是否为您下调难度至【{nextDiff}】（敌军移速、血量与攻击降低）并返回备战营整军？";
                _diffSuggestLowerBtnText.text = L($"Lower to {nextDiff}", $"降至{nextDiff}");
                _diffSuggestKeepBtnText.text = L("Keep Current", "保持当前难度");
            }
            else
            {
                _diffSuggestTitleText.text = L($"5 Consecutive Defeats · Tactical Tip", $"已连续战败 {prog.State.consecutiveDefeats} 场 · 军师献策");
                _diffSuggestBodyText.text = IsEn
                    ? "You are already on [Low] difficulty.\n\nTip: Upgrade your Army ATK/HP, deploy Generals marked with the red [REC] badge, and press 1-4 during battle to counter the incoming wave!"
                    : "当前已是【低难度】。\n\n建议返回备战营强化全军攻防生命、选用右上角标注红色「推荐」的高胜率武将，并在开战后根据顶部军情速报按 1-4 派遣克制兵种！";
                _diffSuggestLowerBtnText.text = L("Go to Upgrades", "前往备战强化");
                _diffSuggestKeepBtnText.text = L("Dismiss", "我知道了");
            }

            DifficultySuggestModalPanel.SetActive(true);
            DifficultySuggestModalPanel.transform.SetAsLastSibling();
        }

        private void BuildHeritageModal(Transform parent)
        {
            var modal = CreatePanel("HeritageInfoModal", parent, new Color(0.04f, 0.045f, 0.06f, 0.97f), ColBrightGold);
            HeritageModalPanel = modal.gameObject;
            SetRect(modal.rectTransform, new Vector2(0.16f, 0.14f), new Vector2(0.84f, 0.86f), Vector2.zero, Vector2.zero);

            _heritageTitleText = CreateText("HeritageTitle", HeritageModalPanel.transform,
                "Cultural Heritage · Jiange Pass (UN SDG 11.4)", _titleFont, 32, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(_heritageTitleText.rectTransform, new Vector2(0.04f, 0.86f), new Vector2(0.86f, 0.96f), Vector2.zero, Vector2.zero);

            var closeX = CreateGoldButton("BtnCloseHeritageX", HeritageModalPanel.transform, "✕", 22, true, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                HeritageModalPanel.SetActive(false);
            });
            closeX.GetComponent<Image>().color = new Color(0.75f, 0.12f, 0.12f, 0.98f);
            SetRect(closeX.GetComponent<RectTransform>(), new Vector2(0.91f, 0.875f), new Vector2(0.965f, 0.95f), Vector2.zero, Vector2.zero);
            closeX.GetComponentInChildren<Text>().color = Color.white;

            var bodyBox = CreatePanel("HeritageBodyBox", HeritageModalPanel.transform, ColCardSlate, ColAntiqueGold);
            SetRect(bodyBox.rectTransform, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero);

            _heritageBodyText = CreateText("HeritageBody", bodyBox.transform, "", _bodyFont, 21, ColColdWhite, TextAnchor.UpperLeft);
            SetRect(_heritageBodyText.rectTransform, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero);

            var backBtn = CreateGoldButton("BtnCloseHeritage", HeritageModalPanel.transform, "Return to Preparation", 20, true, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                HeritageModalPanel.SetActive(false);
            });
            SetRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.35f, 0.04f), new Vector2(0.65f, 0.13f), Vector2.zero, Vector2.zero);
            _heritageCloseBtnText = backBtn.GetComponentInChildren<Text>();
        }

        private void RefreshHeritageModal()
        {
            if (HeritageModalPanel == null) return;
            if (_heritageTitleText != null)
                _heritageTitleText.text = L("Cultural Heritage · Jiange Pass (UN SDG 11.4)", "文化遗产 · 剑阁蜀道（联合国 SDG 11.4）");
            if (_heritageCloseBtnText != null)
                _heritageCloseBtnText.text = L("Return to Preparation", "返回备战界面");
            if (_heritageBodyText != null)
            {
                _heritageBodyText.text = IsEn
                    ? "[1. Historic Landmark — Jiange Pass (Jianmen Pass)]\n" +
                      "Located along the ancient Shu Roads (Shudao) in Sichuan, Jiange Pass is a 2,000-year-old mountain fortress famed as \"one defender holding the gate against ten thousand.\" During the late Three Kingdoms era, Shu Han general Jiang Wei held this narrow canyon against Wei forces.\n\n" +
                      "[2. Alignment with UN SDG 11 (Target 11.4)]\n" +
                      "Target 11.4 calls for strengthening efforts to protect and safeguard the world's cultural and natural heritage. Traditional textbooks often fail to engage younger audiences—this game turns historic geography, architecture, and tactics into an interactive digital heritage experience.\n\n" +
                      "[3. Why It Matters]\n" +
                      "• Cliffside Ambush & Gate Architecture: Recreated in Blender 4.3 to highlight ancient defensive engineering.\n" +
                      "• Digital Cultural Preservation: Combines calligraphic typography, traditional guqin-inspired audio, and 20 historical figures so players appreciate and value heritage landmarks."
                    : "【一、千年关隘遗址 —— 剑门关（剑阁古蜀道）】\n" +
                      "剑阁（今四川剑门关）是古蜀道上的咽喉要塞，素有「一夫当关，万夫莫开」之称。三国后期，蜀汉名将姜维曾依托剑阁险峻的峡谷与关城防御曹魏大军，留下流传千古的守御传奇。\n\n" +
                      "【二、与联合国 SDG 11（目标 11.4）的联系】\n" +
                      "SDG 11.4 旨在「加强努力保护和捍卫世界文化与自然遗产」。相比枯燥的静态文字，本作以 3D 立体地形、关城建筑、水墨书法与古琴战鼓音效，让年轻玩家在互动体验中认识古蜀道与三国历史文化地标的价值。\n\n" +
                      "【三、核心文化设计亮点】\n" +
                      "• 古蜀道悬崖伏击与关城工事：使用 Blender 4.3 还原山道地形与城门攻防结构。\n" +
                      "• 数字化非遗与历史记忆：通过二十位历史名将、传统书法字体与国风视听语言，激发玩家探索并保护文化遗产的意识。";
            }
        }

        private void HandleBattleEnded(BattleState finalState, LootReward loot)
        {
            if (ResultModalPanel == null) return;
            bool isVictory = finalState == BattleState.Victory;
            ResultModalPanel.SetActive(true);
            ResultModalPanel.transform.SetAsLastSibling();

            if (_resultPrepBtnText != null) _resultPrepBtnText.text = L("Upgrades & Generals", "返回军备强化与招募");
            if (_resultReplayBtnText != null) _resultReplayBtnText.text = L("Battle Again", "再次迎战曹军");

            if (isVictory && loot != null)
            {
                // Radiant BRIGHT YELLOW / GOLD Victory Dialog!
                if (_resultBackdrop != null) _resultBackdrop.color = new Color(0.16f, 0.12f, 0.02f, 0.68f);
                if (_resultDialogBg != null) _resultDialogBg.color = new Color(0.98f, 0.84f, 0.24f, 0.97f);
                if (_resultDialogOutline != null) _resultDialogOutline.effectColor = new Color(1.0f, 0.98f, 0.58f, 1.0f);
                if (_resultInnerBodyBg != null) _resultInnerBodyBg.color = new Color(0.14f, 0.10f, 0.02f, 0.88f);
                if (_resultGlowImg != null) _resultGlowImg.color = new Color(1.0f, 0.92f, 0.30f, 0.58f);

                _resultTitleText.text = L("★ VICTORY AT JIANGE! ★", "★ 大 获 全 胜 · 剑阁大捷！ ★");
                _resultTitleText.color = new Color(0.20f, 0.09f, 0.01f, 1.0f);
                _resultBodyText.text = IsEn
                    ? $"All invading Cao Wei forces annihilated!\n\n<color=#FFE45E><b>[Loot Rewards]</b></color>\nWood +{loot.wood}    Iron +{loot.iron}    Gold +{loot.gold}\n(Use Wood & Iron to upgrade ATK/DEF/HP, Gold to recruit Generals & expand troops)\n\n[UN SDG 11.4 Cultural Heritage] You safeguarded historic Jiange Pass!"
                    : $"成功全歼进犯曹魏军团，守住剑阁天险！\n\n<color=#FFE45E><b>【战利品掉落】</b></color>\n木材 +{loot.wood}    铁矿 +{loot.iron}    金币 +{loot.gold}\n（可用于升级军队攻/防/血，招募新大将与扩充兵力）\n\n【SDG 11.4 文化遗产守护】你成功守住了千年古关剑阁！";
            }
            else
            {
                // Dramatic BLOOD-RED "败北" Defeat Dialog!
                if (_resultBackdrop != null) _resultBackdrop.color = new Color(0.18f, 0.01f, 0.015f, 0.78f);
                if (_resultDialogBg != null) _resultDialogBg.color = new Color(0.46f, 0.03f, 0.04f, 0.98f);
                if (_resultDialogOutline != null) _resultDialogOutline.effectColor = new Color(1.0f, 0.15f, 0.14f, 1.0f);
                if (_resultInnerBodyBg != null) _resultInnerBodyBg.color = new Color(0.12f, 0.02f, 0.025f, 0.90f);
                if (_resultGlowImg != null) _resultGlowImg.color = new Color(0.88f, 0.06f, 0.06f, 0.52f);

                _resultTitleText.text = L("DEFEAT · JIANGE FALLEN", "败  北");
                _resultTitleText.color = new Color(1.0f, 0.86f, 0.84f, 1.0f);
                int streak = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.State.consecutiveDefeats : 1;
                _resultBodyText.text = IsEn
                    ? $"Cao Wei forces broke through Jiange Pass! Shu Han defeated.\n(Consecutive Defeats: {streak})\n\nReturn to Upgrades to strengthen your army, deploy red [REC] Generals, and counter incoming waves."
                    : $"曹魏军团突破剑阁关隘防线，蜀汉战败！（连续战败：{streak} 场）\n\n建议返回军备界面强化军队攻防生命、上阵右上角红色「推荐」大将，并针对军情速报派遣克制兵种后再战。";
            }

            if (_resultAnimCoroutine != null) StopCoroutine(_resultAnimCoroutine);
            _resultAnimCoroutine = StartCoroutine(AnimateResultDialogRoutine(isVictory));
            RefreshTopBar();
        }

        private IEnumerator AnimateResultDialogRoutine(bool isVictory)
        {
            if (_resultDialogRect == null) yield break;

            // Entrance: Victory = bouncy radiant scale pop; Defeat = heavy blood-red slam + shiver tremor!
            float dur = isVictory ? 0.42f : 0.36f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / dur);
                if (isVictory)
                {
                    // Elastic pop-in
                    float sc = p < 0.7f
                        ? Mathf.Lerp(0.55f, 1.08f, p / 0.7f)
                        : Mathf.Lerp(1.08f, 1.0f, (p - 0.7f) / 0.3f);
                    _resultDialogRect.localScale = Vector3.one * sc;
                    _resultDialogRect.localRotation = Quaternion.identity;
                }
                else
                {
                    // Heavy dramatic slam + horizontal tremor
                    float sc = Mathf.Lerp(1.32f, 1.0f, 1f - (1f - p) * (1f - p));
                    float shake = (1f - p) * 2.4f * Mathf.Sin(t * 58f);
                    _resultDialogRect.localScale = Vector3.one * sc;
                    _resultDialogRect.localRotation = Quaternion.Euler(0f, 0f, shake);
                }
                yield return null;
            }
            _resultDialogRect.localScale = Vector3.one;
            _resultDialogRect.localRotation = Quaternion.identity;

            // After 5 consecutive defeats, show the helpful Difficulty Adjustment Prompt!
            bool prompted = false;
            float idleT = 0f;
            while (ResultModalPanel != null && ResultModalPanel.activeSelf)
            {
                idleT += Time.unscaledDeltaTime;
                if (!isVictory && !prompted && idleT >= 0.95f)
                {
                    prompted = true;
                    ShowDifficultySuggestIfNeeded();
                }

                if (isVictory)
                {
                    // Radiant shimmering golden halo rotation & pulsing bright yellow border!
                    if (_resultGlowImg != null)
                    {
                        _resultGlowImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, idleT * 18f);
                        float gPulse = 0.48f + 0.18f * Mathf.Sin(idleT * 4.2f);
                        _resultGlowImg.color = new Color(1.0f, 0.92f, 0.28f, gPulse);
                    }
                    if (_resultDialogOutline != null)
                    {
                        _resultDialogOutline.effectColor = Color.Lerp(new Color(1f, 0.88f, 0.18f), Color.white, 0.5f + 0.5f * Mathf.Sin(idleT * 5.0f));
                    }
                    _resultTitleText.rectTransform.localScale = Vector3.one * (1.0f + 0.035f * Mathf.Sin(idleT * 3.8f));
                }
                else
                {
                    // Slow ominous crimson pulse on Defeat dialog!
                    if (_resultGlowImg != null)
                    {
                        float rPulse = 0.36f + 0.22f * Mathf.Sin(idleT * 2.4f);
                        _resultGlowImg.color = new Color(0.92f, 0.05f, 0.05f, rPulse);
                    }
                    if (_resultDialogOutline != null)
                    {
                        _resultDialogOutline.effectColor = Color.Lerp(new Color(0.65f, 0.05f, 0.05f), new Color(1f, 0.22f, 0.18f), 0.5f + 0.5f * Mathf.Sin(idleT * 3.2f));
                    }
                }
                yield return null;
            }
        }

        // ======================================================================
        // REFRESH METHODS
        // ======================================================================
        public void RefreshAllUI()
        {
            RefreshTopBar();
            RefreshPrepScreen();
            RefreshBattleHudStatic();
            RefreshSettingsUI();
            RefreshHeritageModal();
            RefreshQuitConfirmModal();
            _introVideo?.RefreshLabels();
        }

        private void RefreshTopBar()
        {
            var prog = PlayerProgressionManager.Instance;
            if (prog == null) return;
            var s = prog.State;

            if (_resourceText != null)
                _resourceText.text = IsEn
                    ? $"Wood: {s.wood}   Iron: {s.iron}   Gold: {s.gold}"
                    : $"木材: {s.wood}    铁矿: {s.iron}    金币: {s.gold}";

            if (_difficultyBadgeText != null)
            {
                string dn = IsEn
                    ? (s.difficulty == DifficultyLevel.Low ? "Low" : (s.difficulty == DifficultyLevel.Medium ? "Med" : "High"))
                    : (s.difficulty == DifficultyLevel.Low ? "低 (标准)" : (s.difficulty == DifficultyLevel.Medium ? "中 (进阶)" : "高 (传奇)"));
                _difficultyBadgeText.text = L($"Diff: {dn}", $"难度：{dn}");
            }

            if (_prepBtnText != null) _prepBtnText.text = L("Prepare", "备战/强化");
            if (_langBtnText != null) _langBtnText.text = IsEn ? "ENG / 中文" : "中文 / ENG";

            if (BattleManager.Instance != null)
            {
                if (_speedBtnText != null)
                    _speedBtnText.text = $"{BattleManager.Instance.BattleSpeedMultiplier:0}x " + L("Speed", "倍速");
                if (_pauseBtnText != null)
                    _pauseBtnText.text = BattleManager.Instance.IsPaused ? L("Resume", "继续") : L("Pause", "暂停");
            }
        }

        private void RefreshPrepScreen()
        {
            var prog = PlayerProgressionManager.Instance;
            if (prog == null || PrepScreenPanel == null) return;

            if (_prepHeaderText != null)
                _prepHeaderText.text = L("Jiange Pass · Upgrades & General Selection", "剑阁风云 · 军备强化与点将出征");
            if (_introReplayBtnText != null)
                _introReplayBtnText.text = L("▶ Intro Video", "▶ 片头动画");
            if (_heritageBtnText != null)
                _heritageBtnText.text = L("Heritage (SDG 11.4)", "剑阁史迹 (SDG 11.4)");
            if (_prepSubText != null)
                _prepSubText.text = L("Ambush Mountain Road · Defend Gate · Hold Jiange Pass", "左路蜀道设伏 · 中门拒守冲车 · 死守剑阁天险（曹军突破剑阁即战败）");
            if (_leftUpgradeHeaderText != null)
                _leftUpgradeHeaderText.text = L("— Army Upgrades —", "— 军备强化 —");
            if (_rightGeneralsHeaderText != null)
                _rightGeneralsHeaderText.text = L("— 3 Active Slots (Drag or Click '+' to Deploy & Swap) —", "— 点将出征（拖动大将上阵/左右换位，或点 '+' 槽位选择）—");
            if (_startBattleBtnText != null)
                _startBattleBtnText.text = L("Start", "开始战斗");

            // Update Level 1 / 2 / 3 Selector Buttons with explicit Lock UI!
            for (int lv = 1; lv <= 3; lv++)
            {
                var lb = _levelButtons[lv - 1];
                if (lb == null) continue;
                bool unlocked = lv <= prog.State.maxUnlockedLevel;
                bool active = lv == prog.State.currentLevel;
                lb.GetComponent<Image>().color = active ? ColCrimsonSeal : (unlocked ? ColCardSlate : new Color(0.06f, 0.065f, 0.08f, 0.85f));
                if (_levelLockIcons[lv - 1] != null)
                    _levelLockIcons[lv - 1].gameObject.SetActive(!unlocked);
                var lTxt = lb.GetComponentInChildren<Text>();
                if (lTxt != null)
                {
                    lTxt.text = unlocked ? L($"Lv.{lv}", $"第{lv}关") : L($"   Lv.{lv} Lock", $"   第{lv}关 锁");
                    lTxt.color = unlocked ? ColBrightGold : ColMutedAsh;
                }
            }

            // Update Pre-Battle Difficulty Buttons (Locked if battle is already active!)
            bool inBattle = BattleManager.Instance != null && BattleManager.Instance.IsBattleActive;
            if (_prepDiffHeaderText != null)
            {
                _prepDiffHeaderText.text = inBattle
                    ? L("Difficulty (Locked in Battle)", "游戏难度（战斗中已锁定）")
                    : L("Battle Difficulty (Pre-Battle)", "战前难度选择（进战后锁定）");
            }
            string[] prepDiffNames = IsEn
                ? new[] { "Low", "Medium", "High" }
                : new[] { "低(标准)", "中(进阶)", "高(地狱)" };
            for (int diffIdx = 0; diffIdx < 3; diffIdx++)
            {
                if (_prepDiffButtons[diffIdx] == null) continue;
                bool sel = (int)prog.State.difficulty == diffIdx;
                _prepDiffButtons[diffIdx].interactable = !inBattle;
                _prepDiffButtons[diffIdx].GetComponent<Image>().color = sel ? ColCrimsonSeal : (inBattle ? new Color(0.07f, 0.07f, 0.08f, 0.65f) : ColCardSlate);
                _prepDiffButtons[diffIdx].GetComponentInChildren<Text>().text = prepDiffNames[diffIdx];
            }
            if (_prepDiffDescText != null)
            {
                CombatRules.GetDifficultyEnemyScaling(prog.State.difficulty, out float eHp, out float eAtk, out float eSpd, out float lootM);
                _prepDiffDescText.text = IsEn
                    ? $"Enemy HP {Mathf.RoundToInt(eHp * 100)}% · ATK {Mathf.RoundToInt(eAtk * 100)}% · SPD {Mathf.RoundToInt(eSpd * 100)}% · Loot {lootM:0.0}x"
                    : $"敌军 血量{Mathf.RoundToInt(eHp * 100)}% · 攻击{Mathf.RoundToInt(eAtk * 100)}% · 速度{Mathf.RoundToInt(eSpd * 100)}% · 掉落{lootM:0.0}x";
            }

            // Update Top 3 Deployment Slots (showing General portrait OR '+' when empty)
            for (int sIdx = 0; sIdx < 3; sIdx++)
            {
                var sw = _deploySlots[sIdx];
                if (sw == null) continue;
                string gId = sIdx < prog.State.selectedShuGenerals.Count ? prog.State.selectedShuGenerals[sIdx] : "";
                var def = !string.IsNullOrEmpty(gId) ? GeneralDatabase.GetById(gId) : null;
                bool isEditing = _activeDeploySlotIndex == sIdx;

                sw.bg.color = isEditing ? ColCardSelected : ColInkBg;
                if (sw.outline != null)
                    sw.outline.effectColor = isEditing ? ColBrightGold : ColAntiqueGold;

                if (def != null)
                {
                    sw.portrait.gameObject.SetActive(true);
                    sw.portrait.sprite = LoadPortraitSprite(def.portraitResource);
                    sw.plusSignText.gameObject.SetActive(false);
                    sw.nameText.text = def.GetName(IsEn);
                    sw.slotBadgeText.text = isEditing
                        ? L("Pick below, drag to swap, or click to clear", "点下方替换 / 左右拖动换位 / 再点清空")
                        : L($"Slot {sIdx + 1} · {def.GetActiveName(IsEn)} (Drag to swap)", $"出战位{sIdx + 1} · {def.GetActiveName(IsEn)}（可拖动换位）");
                }
                else
                {
                    sw.portrait.gameObject.SetActive(false);
                    sw.plusSignText.gameObject.SetActive(true);
                    sw.nameText.text = L($"Slot {sIdx + 1} (Empty)", $"出战位 {sIdx + 1} (空)");
                    sw.slotBadgeText.text = isEditing
                        ? L("Click or drag a General here!", "请点击或拖动下方大将上阵！")
                        : L("Drag General here or click '+'", "拖动大将至此 或 点击 '+' 选择");
                }
            }

            if (_counterInfoText != null)
            {
                _counterInfoText.text = IsEn
                    ? "[Unit Counters & Base HP]\nCavalry(100) > Shield(200) > Archer(80)\nArcher(80) > Spearman(150) > Cavalry(100)\nAll Units > Siege Ram(4500 HP / 2000 Gate Dmg)\nGenerals(2000 HP / 10s CD) · City Gate(20000 HP)"
                    : "【三战兵种克制与基础兵力】\n骑兵(100) → 克盾兵(200) → 克弓兵(80)\n弓兵(80) → 克枪兵(150) → 克骑兵(100)\n全战兵克器械(重甲攻城车4500血/撞门2000血)\n大将(2000血/双技能10秒CD) · 城门(20000血)";
            }

            // Upgrade rows with BOLD RED (MAX) + Gray Disabled Button when max level reached!
            string maxTag = "<color=#FF3333><b>(MAX)</b></color>";
            string maxSub = IsEn ? "<color=#FF4D4D><b>Max Level Reached</b></color>" : "<color=#FF4D4D><b>已达最高等级，无法继续升级</b></color>";

            prog.GetAttackUpgradeCost(out int aw, out int ai);
            _atkUpgradeInfoText.text = prog.IsAttackMaxed
                ? (IsEn
                    ? $"Army ATK Lv.{prog.State.attackUpgradeLevel} {maxTag} (+{prog.State.attackUpgradeLevel * 8}%)\n{maxSub}"
                    : $"全军攻击 Lv.{prog.State.attackUpgradeLevel} {maxTag} (+{prog.State.attackUpgradeLevel * 8}%)\n{maxSub}")
                : (IsEn
                    ? $"Army ATK Lv.{prog.State.attackUpgradeLevel} (+{prog.State.attackUpgradeLevel * 8}%)\nCost: Wood {aw} / Iron {ai}"
                    : $"全军攻击 Lv.{prog.State.attackUpgradeLevel} (+{prog.State.attackUpgradeLevel * 8}%)\n消耗: 木材 {aw} / 铁 {ai}");
            ApplyUpgradeButtonState(_atkUpgradeBtn, _atkUpgradeBtnText, prog.IsAttackMaxed, L("Upgrade ATK", "强化攻击"));

            prog.GetDefenseUpgradeCost(out int dw, out int di);
            _defUpgradeInfoText.text = prog.IsDefenseMaxed
                ? (IsEn
                    ? $"Army DEF Lv.{prog.State.defenseUpgradeLevel} {maxTag} (+{prog.State.defenseUpgradeLevel * 8}%)\n{maxSub}"
                    : $"全军防御 Lv.{prog.State.defenseUpgradeLevel} {maxTag} (+{prog.State.defenseUpgradeLevel * 8}%)\n{maxSub}")
                : (IsEn
                    ? $"Army DEF Lv.{prog.State.defenseUpgradeLevel} (+{prog.State.defenseUpgradeLevel * 8}%)\nCost: Wood {dw} / Iron {di}"
                    : $"全军防御 Lv.{prog.State.defenseUpgradeLevel} (+{prog.State.defenseUpgradeLevel * 8}%)\n消耗: 木材 {dw} / 铁 {di}");
            ApplyUpgradeButtonState(_defUpgradeBtn, _defUpgradeBtnText, prog.IsDefenseMaxed, L("Upgrade DEF", "强化防御"));

            prog.GetHealthUpgradeCost(out int hw, out int hi);
            _hpUpgradeInfoText.text = prog.IsHealthMaxed
                ? (IsEn
                    ? $"Army HP Lv.{prog.State.healthUpgradeLevel} {maxTag} (+{prog.State.healthUpgradeLevel * 10}%)\n{maxSub}"
                    : $"全军生命 Lv.{prog.State.healthUpgradeLevel} {maxTag} (+{prog.State.healthUpgradeLevel * 10}%)\n{maxSub}")
                : (IsEn
                    ? $"Army HP Lv.{prog.State.healthUpgradeLevel} (+{prog.State.healthUpgradeLevel * 10}%)\nCost: Wood {hw} / Iron {hi}"
                    : $"全军生命 Lv.{prog.State.healthUpgradeLevel} (+{prog.State.healthUpgradeLevel * 10}%)\n消耗: 木材 {hw} / 铁 {hi}");
            ApplyUpgradeButtonState(_hpUpgradeBtn, _hpUpgradeBtnText, prog.IsHealthMaxed, L("Upgrade HP", "强化生命"));

            int armyGold = prog.GetExpandArmyGoldCost();
            _armyExpandInfoText.text = prog.IsExtraArmyMaxed
                ? (IsEn
                    ? $"Army Size Lv.{prog.State.extraArmyCountLevel} {maxTag} (+{prog.State.extraArmyCountLevel * 2} squads)\n{maxSub}"
                    : $"驻防扩编 Lv.{prog.State.extraArmyCountLevel} {maxTag} (+{prog.State.extraArmyCountLevel * 2}队)\n{maxSub}")
                : (IsEn
                    ? $"Army Size Lv.{prog.State.extraArmyCountLevel} (+{prog.State.extraArmyCountLevel * 2} squads)\nCost: Gold {armyGold}"
                    : $"驻防扩编 Lv.{prog.State.extraArmyCountLevel} (+{prog.State.extraArmyCountLevel * 2}队)\n消耗: 金币 {armyGold}");
            ApplyUpgradeButtonState(_armyExpandBtn, _armyExpandBtnText, prog.IsExtraArmyMaxed, L("Expand Army", "扩充兵力"));

            foreach (var cw in _shuCardWidgets)
            {
                var def = GeneralDatabase.GetById(cw.generalId);
                bool unlocked = prog.IsGeneralUnlocked(cw.generalId);
                bool selected = prog.State.selectedShuGenerals.Contains(cw.generalId);
                bool recommended = CombatRules.IsGeneralRecommendedForLevel(cw.generalId, prog.State.currentLevel);

                cw.cardBg.color = selected ? ColCardSelected : ColInkBg;
                if (cw.cardOutline != null)
                    cw.cardOutline.effectColor = selected ? ColBrightGold : new Color(0.45f, 0.38f, 0.22f, 0.75f);
                if (cw.nameLabel != null)
                    cw.nameLabel.text = GetGeneralNameLoc(def);
                if (cw.recommendBadge != null)
                {
                    cw.recommendBadge.SetActive(recommended);
                    if (cw.recommendBadgeText != null)
                        cw.recommendBadgeText.text = L("REC", "推荐");
                }

                if (!unlocked)
                {
                    cw.statusBadge.text = L("Locked", "未招募");
                    cw.statusBadge.color = ColMutedAsh;
                    cw.actionBtnLabel.text = L($"Recruit ({def.recruitGoldCost}G)", $"招募 ({def.recruitGoldCost}金)");
                }
                else if (selected)
                {
                    cw.statusBadge.text = L("★ Active", "★ 出战");
                    cw.statusBadge.color = ColBrightGold;
                    cw.actionBtnLabel.text = L("Remove", "下阵");
                }
                else
                {
                    cw.statusBadge.text = L("Ready", "待命");
                    cw.statusBadge.color = ColColdWhite;
                    cw.actionBtnLabel.text = L("Select", "选为出战");
                }
            }

            var inspected = GeneralDatabase.GetById(_inspectedGeneralId) ?? GeneralDatabase.ShuGenerals[0];
            int deployedCount = 0;
            foreach (var sg in prog.State.selectedShuGenerals) if (!string.IsNullOrEmpty(sg)) deployedCount++;
            string recReason = CombatRules.GetRecommendedReason(inspected.id, prog.State.currentLevel, IsEn);
            string recLine = string.IsNullOrEmpty(recReason) ? "" : $"  <color=#FF4040><b>{recReason}</b></color>";

            _selectedDetailText.supportRichText = true;
            _selectedDetailText.text = IsEn
                ? $"[{inspected.GetName(true)} · {inspected.GetTitle(true)}] (Deployed {deployedCount}/3){recLine}\nActive [{inspected.GetActiveName(true)}] (CD: 10s) — Cry: \"{inspected.GetBattleCry(true)}\" | {inspected.GetActiveDesc(true)}\nPassive [{inspected.GetPassiveName(true)}] — {inspected.GetPassiveDesc(true)}"
                : $"【{inspected.displayName} · {inspected.courtesyTitle}】 (已选出战 {deployedCount}/3){recLine}\n主动技能【{inspected.activeSkillName}】(CD: 10秒) — 呐喊：「{inspected.battleCry}」 {inspected.activeSkillDesc}\n被动技能【{inspected.passiveSkillName}】 — {inspected.passiveSkillDesc}";
        }

        private void ApplyUpgradeButtonState(Button btn, Text btnLabel, bool isMaxed, string normalText)
        {
            if (btn == null) return;
            btn.interactable = !isMaxed;
            var img = btn.GetComponent<Image>();
            var outline = btn.GetComponent<Outline>();
            if (isMaxed)
            {
                if (img != null) img.color = new Color(0.24f, 0.24f, 0.26f, 0.88f);
                if (outline != null) outline.effectColor = new Color(0.42f, 0.42f, 0.45f, 0.72f);
                if (btnLabel != null)
                {
                    btnLabel.text = L("MAX", "已满级 (MAX)");
                    btnLabel.color = new Color(0.68f, 0.68f, 0.70f, 1.0f);
                }
            }
            else
            {
                if (img != null) img.color = new Color(0.13f, 0.145f, 0.18f, 0.96f);
                if (outline != null) outline.effectColor = ColAntiqueGold;
                if (btnLabel != null)
                {
                    btnLabel.text = normalText;
                    btnLabel.color = ColBrightGold;
                }
            }
        }

        private void RefreshBattleHudStatic()
        {
            var prog = PlayerProgressionManager.Instance;
            var bm = BattleManager.Instance;
            if (prog == null) return;

            if (_weiHudHeaderText != null)
                _weiHudHeaderText.text = L("Attacker · Wei Vanguard (3)", "攻方 · 曹魏进犯三将");
            if (_shuHudHeaderText != null)
                _shuHudHeaderText.text = L("Defender · Shu Han Generals (Click / Q·W·E)", "守方 · 蜀汉大将技能（点击 / Q·W·E 释放）");
            if (_camHintText != null)
                _camHintText.text = L("[A/D] Pan Battlefield\n[Scroll] Zoom Camera", "[A/D] 巡视山路·城门·剑阁\n[滚轮] 缩放战场镜头");
            if (_autoCastBtnText != null)
                _autoCastBtnText.text = prog.State.autoCastShuSkills
                    ? L("Auto Skill: ON", "自动技能：开")
                    : L("Auto Skill: OFF", "自动技能：关");

            if (bm == null) return;

            // Enemy Wei 3 generals
            for (int i = 0; i < 3; i++)
            {
                if (i < bm.ActiveWeiGenerals.Count)
                {
                    var wg = bm.ActiveWeiGenerals[i];
                    _weiGeneralPortraits[i].gameObject.SetActive(true);
                    _weiGeneralPortraits[i].sprite = LoadPortraitSprite(wg.portraitResource);
                    _weiGeneralPortraits[i].color = Color.white;
                    _weiGeneralNames[i].text = GetGeneralNameLoc(wg);
                    _weiGeneralNames[i].color = ColColdWhite;
                }
                else
                {
                    _weiGeneralPortraits[i].gameObject.SetActive(false);
                    _weiGeneralNames[i].text = "-";
                }
            }

            KeyCode[] keys =
            {
                prog.State.keyBindings.skill1Key,
                prog.State.keyBindings.skill2Key,
                prog.State.keyBindings.skill3Key
            };

            for (int i = 0; i < 3; i++)
            {
                var slot = _hudSkillSlots[i];
                slot.keyBadgeText.text = $"[{keys[i]}]";
                if (i < bm.ActiveShuGenerals.Count)
                {
                    var sg = bm.ActiveShuGenerals[i];
                    slot.root.SetActive(true);
                    slot.portrait.sprite = LoadPortraitSprite(sg.portraitResource);
                    slot.nameText.text = GetGeneralNameLoc(sg);
                }
                else
                {
                    slot.root.SetActive(false);
                }
            }
        }

        private void UpdateLiveBattleHud()
        {
            var bm = BattleManager.Instance;
            if (bm == null) return;

            if (_gateAndWaveStatusText != null && bm.CityGate != null)
            {
                if (bm.CurrentState == BattleState.Preparation)
                {
                    _gateAndWaveStatusText.text = L("Battle of Jiange · Preparation", "剑阁守御战 · 备战整军");
                }
                else
                {
                    string gateStr = bm.CityGate.IsBreached
                        ? L("Gate Breached (Hold Jiange!)", "城门已破 (死守剑阁!)")
                        : L($"Gate {(int)bm.CityGate.CurrentHp}/{(int)bm.CityGate.MaxHp}", $"中路城门 {(int)bm.CityGate.CurrentHp}/{(int)bm.CityGate.MaxHp}");
                    _gateAndWaveStatusText.text = L($"Lv.{bm.CurrentLevel} Wave {Mathf.Max(1, bm.CurrentWave)}/{bm.TotalWaves}  |  {gateStr}", $"第{bm.CurrentLevel}关 第{Mathf.Max(1, bm.CurrentWave)}/{bm.TotalWaves}波  |  {gateStr}");
                }
            }

            if (BattleHudPanel == null || !BattleHudPanel.activeSelf) return;

            for (int i = 0; i < _hudSkillSlots.Count; i++)
            {
                if (i >= bm.ActiveShuGeneralUnits.Count) continue;
                var slot = _hudSkillSlots[i];
                var unit = bm.ActiveShuGeneralUnits[i];
                if (unit == null || unit.IsDead)
                {
                    slot.cooldownOverlay.fillAmount = 1f;
                    slot.cooldownOverlay.gameObject.SetActive(true);
                    slot.skillAndCdText.text = L("Fallen", "已阵亡");
                    continue;
                }

                float cd = unit.ActiveSkillCooldownRemaining;
                string skName = GetSkillNameLoc(unit.GeneralDef);
                if (cd > 0.05f)
                {
                    slot.cooldownOverlay.gameObject.SetActive(true);
                    slot.skillAndCdText.text = IsEn ? $"{skName}\nCD: {cd:0.0}s" : $"{skName}\n冷却: {cd:0.0}秒";
                }
                else
                {
                    slot.cooldownOverlay.gameObject.SetActive(false);
                    slot.skillAndCdText.text = IsEn ? $"{skName}\n★ Ready" : $"{skName}\n★ 点击释放";
                }
            }

            // Update Tactical Counter Troop Deployment Bar (Command Grain & Recommended Counter Highlight!)
            if (_grainCounterText != null)
            {
                _grainCounterText.text = IsEn
                    ? $"Grain: {Mathf.FloorToInt(bm.BattleGrain)}/{(int)BattleManager.MaxBattleGrain}"
                    : $"军粮: {Mathf.FloorToInt(bm.BattleGrain)}/{(int)BattleManager.MaxBattleGrain}";
            }
            UnitType[] dTypes = { UnitType.Cavalry, UnitType.Shield, UnitType.Archer, UnitType.Spearman };
            string[] enLbls = { "[1] Cavalry\n> Shield (40)", "[2] Shield\n> Archer (40)", "[3] Archer\n> Spear (40)", "[4] Spearman\n> Cav (40)" };
            string[] zhLbls = { "[1] 派骑兵\n克盾兵 (40)", "[2] 派盾兵\n克弓兵 (40)", "[3] 派弓兵\n克枪兵 (40)", "[4] 派枪兵\n克骑兵 (40)" };
            bool canAfford = bm.BattleGrain >= BattleManager.DeploySquadGrainCost;
            for (int ti = 0; ti < 4; ti++)
            {
                if (_deployTroopButtons[ti] == null) continue;
                bool recommended = bm.CurrentWave > 0 && dTypes[ti] == bm.RecommendedCounterTroop;
                _deployTroopButtons[ti].interactable = canAfford && bm.IsBattleActive;
                _deployTroopButtons[ti].GetComponent<Image>().color = !canAfford
                    ? new Color(0.08f, 0.085f, 0.10f, 0.80f)
                    : (recommended ? new Color(0.32f, 0.22f, 0.06f, 0.98f) : ColCardSlate);
                if (_deployTroopOutlines[ti] != null)
                    _deployTroopOutlines[ti].effectColor = recommended && canAfford
                        ? Color.Lerp(ColBrightGold, new Color(1f, 0.96f, 0.65f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f))
                        : ColAntiqueGold;
                if (_deployTroopLabels[ti] != null)
                {
                    string prefix = recommended ? "★ " : "";
                    _deployTroopLabels[ti].text = prefix + (IsEn ? enLbls[ti] : zhLbls[ti]);
                    _deployTroopLabels[ti].color = canAfford ? (recommended ? ColBrightGold : ColColdWhite) : ColMutedAsh;
                }
            }

            // 同步曹魏大将头像状态：阵亡后像蜀汉大将一样变成暗灰色并标注「已阵亡 / Fallen」
            for (int i = 0; i < _weiGeneralPortraits.Count; i++)
            {
                if (i >= bm.ActiveWeiGeneralUnits.Count) continue;
                var weiUnit = bm.ActiveWeiGeneralUnits[i];
                if (weiUnit != null && weiUnit.IsDead)
                {
                    _weiGeneralPortraits[i].color = new Color(0.24f, 0.24f, 0.26f, 0.85f);
                    _weiGeneralNames[i].text = GetGeneralNameLoc(weiUnit.GeneralDef) + L(" (Dead)", " (阵亡)");
                    _weiGeneralNames[i].color = ColMutedAsh;
                }
                else if (weiUnit != null)
                {
                    _weiGeneralPortraits[i].color = Color.white;
                    _weiGeneralNames[i].text = GetGeneralNameLoc(weiUnit.GeneralDef);
                    _weiGeneralNames[i].color = ColColdWhite;
                }
            }
        }

        private void RefreshSettingsUI()
        {
            var prog = PlayerProgressionManager.Instance;
            if (prog == null || SettingsModalPanel == null) return;
            var s = prog.State;

            if (_settingsTitleText != null) _settingsTitleText.text = L("Settings  |  Difficulty · Audio · Keybinds", "系统设置  |  难度 · 音频 · 键位");
            if (_modalLangBtnText != null) _modalLangBtnText.text = IsEn ? "Language: ENG" : "语言：中文";
            if (_settingsCloseBtnText != null) _settingsCloseBtnText.text = "✕";
            bool inBattle = BattleManager.Instance != null && BattleManager.Instance.IsBattleActive;
            if (_diffHeaderText != null)
                _diffHeaderText.text = inBattle
                    ? L("Difficulty (LOCKED during Battle)", "游戏难度（战斗中已锁定，不可修改）")
                    : L("Difficulty (Enemy Speed · HP · ATK)", "游戏难度（越难敌军越快、越肉、攻击越高）");
            if (_audioHeaderText != null) _audioHeaderText.text = L("Audio Volume", "音频设置");
            if (_bgmLabelText != null) _bgmLabelText.text = L("BGM Volume", "背景音乐 (BGM)");
            if (_sfxLabelText != null) _sfxLabelText.text = L("SFX Volume", "战场音效 (SFX)");
            if (_voiceLabelText != null) _voiceLabelText.text = L("Voice Volume", "武将配音 (Voice)");
            if (_keyHeaderText != null) _keyHeaderText.text = L("Keybindings (Click button then press key)", "键位设置（点击右侧按键框后按任意键绑定）");

            bool inBattleLock = BattleManager.Instance != null && BattleManager.Instance.IsBattleActive;
            string[] diffBtnTxts = IsEn
                ? new[] { "Low (100%)", "Med (+30%)", "High (+65%)" }
                : new[] { "低 (标准)", "中 (+30%)", "高 (+65%)" };

            for (int i = 0; i < 3; i++)
            {
                bool active = (int)s.difficulty == i;
                if (_diffButtons[i] != null)
                {
                    _diffButtons[i].interactable = !inBattleLock;
                    _diffButtons[i].GetComponent<Image>().color = active ? ColCrimsonSeal : (inBattleLock ? new Color(0.07f, 0.07f, 0.08f, 0.65f) : ColCardSlate);
                    _diffButtons[i].GetComponentInChildren<Text>().text = diffBtnTxts[i];
                }
            }

            string[] keyLabels = IsEn
                ? new[] { "General 1 Skill", "General 2 Skill", "General 3 Skill", "Tactical Pause", "Battle Speed", "Reset Camera" }
                : new[] { "大将一技能释放", "大将二技能释放", "大将三技能释放", "战术暂停 / 继续", "战斗倍速切换", "战场镜头复位" };
            for (int i = 0; i < _keyRowLabelTexts.Count && i < keyLabels.Length; i++)
            {
                if (_keyRowLabelTexts[i] != null) _keyRowLabelTexts[i].text = keyLabels[i];
            }

            CombatRules.GetDifficultyEnemyScaling(s.difficulty, out float eHp, out float eAtk, out float eSpd, out float lootM);
            if (_diffRuleDescText != null)
            {
                string lockNote = inBattleLock ? L(" [Locked in battle]", " 【战斗中锁定】") : "";
                _diffRuleDescText.text = IsEn
                    ? $"Wei Enemy: HP {Mathf.RoundToInt(eHp * 100)}% | ATK {Mathf.RoundToInt(eAtk * 100)}% | Speed {Mathf.RoundToInt(eSpd * 100)}% | Loot {lootM:0.0}x{lockNote}"
                    : $"敌军强化：生命 {Mathf.RoundToInt(eHp * 100)}% | 攻击 {Mathf.RoundToInt(eAtk * 100)}% | 速度 {Mathf.RoundToInt(eSpd * 100)}% | 掉落 {lootM:0.0}x{lockNote}";
            }

            if (_bgmSlider != null) _bgmSlider.SetValueWithoutNotify(s.bgmVolume);
            if (_bgmValueText != null) _bgmValueText.text = Mathf.RoundToInt(s.bgmVolume * 100f) + "%";
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(s.sfxVolume);
            if (_sfxValueText != null) _sfxValueText.text = Mathf.RoundToInt(s.sfxVolume * 100f) + "%";
            if (_voiceSlider != null) _voiceSlider.SetValueWithoutNotify(s.voiceVolume);
            if (_voiceValueText != null) _voiceValueText.text = Mathf.RoundToInt(s.voiceVolume * 100f) + "%";

            SetKeyLabel("skill1", s.keyBindings.skill1Key);
            SetKeyLabel("skill2", s.keyBindings.skill2Key);
            SetKeyLabel("skill3", s.keyBindings.skill3Key);
            SetKeyLabel("pause", s.keyBindings.pauseKey);
            SetKeyLabel("speed", s.keyBindings.speedToggleKey);
            SetKeyLabel("cam", s.keyBindings.resetCameraKey);
        }

        private void SetKeyLabel(string actId, KeyCode kc)
        {
            if (_keybindButtonLabels.TryGetValue(actId, out var lbl) && lbl != null)
            {
                lbl.text = _waitingRebindAction == actId ? "请按键..." : $"[ {kc} ]";
            }
        }

        public void ApplyNewKeybind(string actionId, KeyCode newKey)
        {
            var kb = PlayerProgressionManager.Instance.State.keyBindings;
            switch (actionId)
            {
                case "skill1": kb.skill1Key = newKey; break;
                case "skill2": kb.skill2Key = newKey; break;
                case "skill3": kb.skill3Key = newKey; break;
                case "pause":  kb.pauseKey = newKey; break;
                case "speed":  kb.speedToggleKey = newKey; break;
                case "cam":    kb.resetCameraKey = newKey; break;
            }
            PlayerProgressionManager.Instance.Save();
        }

        // ======================================================================
        // UI HELPER BUILDERS
        // ======================================================================
        public Sprite LoadPortraitSprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (_portraitCache.TryGetValue(resourcePath, out var sp) && sp != null)
                return sp;

            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;
            var created = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            _portraitCache[resourcePath] = created;
            return created;
        }

        private static Image CreatePanel(string name, Transform parent, Color bgCol, Color borderGold)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bgCol;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(borderGold.r, borderGold.g, borderGold.b, 0.62f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return img;
        }

        private static Text CreateText(string name, Transform parent, string content, Font font, int size, Color color, TextAnchor align)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            var dropShadow = go.AddComponent<Shadow>();
            dropShadow.effectColor = new Color(0f, 0f, 0f, 0.88f);
            dropShadow.effectDistance = new Vector2(1.2f, -1.2f);
            return txt;
        }

        private Button CreateGoldButton(string name, Transform parent, string label, int fontSize, bool isCrimsonPrimary, Action onClick)
        {
            Color bg = isCrimsonPrimary ? ColCrimsonSeal : new Color(0.13f, 0.145f, 0.18f, 0.96f);
            var img = CreatePanel(name, parent, bg, ColAntiqueGold);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var txt = CreateText("Label", img.transform, label, isCrimsonPrimary ? _titleFont : _bodyFont, fontSize, ColBrightGold, TextAnchor.MiddleCenter);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return btn;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static void SetAnchorStretchTop(RectTransform rt, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
        }
    }

    /// <summary>
    /// Clash Royale-style drag handler for deploying Generals from the roster to the 3 top slots
    /// and dragging between the 3 top slots to reorder / auto-swap positions.
    /// </summary>
    public class GeneralDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public string generalId;
        public int sourceSlotIndex = -1;

        public void OnBeginDrag(PointerEventData eventData)
        {
            JiangeUIManager.Instance?.BeginGeneralDrag(generalId, sourceSlotIndex, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            JiangeUIManager.Instance?.UpdateGeneralDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            JiangeUIManager.Instance?.EndGeneralDrag(eventData);
        }
    }
}
