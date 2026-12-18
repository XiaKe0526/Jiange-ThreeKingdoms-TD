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
        private Text _leftUpgradeHeaderText;
        private Text _counterInfoText;
        private Text _rightGeneralsHeaderText;
        private Text _startBattleBtnText;
        private Text _atkUpgradeBtnText;
        private Text _defUpgradeBtnText;
        private Text _hpUpgradeBtnText;
        private Text _armyExpandBtnText;
        private Text _atkUpgradeInfoText;
        private Text _defUpgradeInfoText;
        private Text _hpUpgradeInfoText;
        private Text _armyExpandInfoText;
        private Text _selectedDetailText;
        private readonly List<GeneralCardWidgets> _shuCardWidgets = new List<GeneralCardWidgets>();
        private readonly DeploySlotWidgets[] _deploySlots = new DeploySlotWidgets[3];
        private readonly Button[] _levelButtons = new Button[3];
        private int _activeDeploySlotIndex = -1;
        private string _inspectedGeneralId = "shu_guanyu";

        private class DeploySlotWidgets
        {
            public Image bg;
            public Outline outline;
            public Image portrait;
            public Text plusSignText;
            public Text nameText;
            public Text slotBadgeText;
        }

        // Battle HUD Widgets
        private Text _weiHudHeaderText;
        private Text _camHintText;
        private readonly List<HudSkillSlotWidgets> _hudSkillSlots = new List<HudSkillSlotWidgets>();
        private readonly List<Image> _weiGeneralPortraits = new List<Image>();
        private readonly List<Text> _weiGeneralNames = new List<Text>();
        private Text _autoCastBtnText;

        // Settings Extra Labels
        private Text _settingsTitleText;
        private Text _settingsCloseBtnText;
        private Text _diffHeaderText;
        private Text _audioHeaderText;
        private Text _bgmLabelText;
        private Text _sfxLabelText;
        private Text _keyHeaderText;
        private Text _modalLangBtnText;
        private readonly List<Text> _keyRowLabelTexts = new List<Text>();
        private Text _resultPrepBtnText;
        private Text _resultReplayBtnText;

        // Skill Cut-In Widgets
        private RectTransform _cutInContainer;
        private Image _cutInPortraitImg;
        private Text _cutInGeneralNameText;
        private Text _cutInBattleCryText;
        private Image _cutInAccentStrip;
        private Coroutine _cutInCoroutine;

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
        private readonly Dictionary<string, Text> _keybindButtonLabels = new Dictionary<string, Text>();
        private string _waitingRebindAction;

        // Result Modal Widgets
        private Text _resultTitleText;
        private Text _resultBodyText;

        private class GeneralCardWidgets
        {
            public string generalId;
            public Image cardBg;
            public Outline cardOutline;
            public Text nameLabel;
            public Text statusBadge;
            public Button actionBtn;
            public Text actionBtnLabel;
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
        }

        private void Awake()
        {
            Instance = this;
            LoadFonts();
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

            if (Input.GetKeyDown(KeyCode.Escape) && SettingsModalPanel != null)
            {
                SettingsModalPanel.SetActive(!SettingsModalPanel.activeSelf);
                RefreshSettingsUI();
            }

            UpdateLiveBattleHud();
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
            BuildSkillCutInOverlay(canvasGo.transform);
            BuildGateBreachAlertBanner(canvasGo.transform);
            BuildPrepAndUpgradeScreen(canvasGo.transform);
            BuildSettingsModal(canvasGo.transform);
            BuildResultModal(canvasGo.transform);

            PrepScreenPanel.SetActive(true);
            BattleHudPanel.SetActive(false);
            SettingsModalPanel.SetActive(false);
            SkillCutInPanel.SetActive(false);
            ResultModalPanel.SetActive(false);
            _gateBreachBanner.SetActive(false);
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

            // Header Title
            _prepHeaderText = CreateText("PrepTitle", PrepScreenPanel.transform, "Jiange Pass · Army Upgrades & General Selection", _titleFont, 34, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(_prepHeaderText.rectTransform, new Vector2(0.025f, 0.90f), new Vector2(0.56f, 0.98f), Vector2.zero, Vector2.zero);

            _prepSubText = CreateText("PrepSubtitle", PrepScreenPanel.transform, "Ambush Mountain Road · Defend City Gate · Hold Jiange Pass", _bodyFont, 18, ColMutedAsh, TextAnchor.MiddleRight);
            SetRect(_prepSubText.rectTransform, new Vector2(0.48f, 0.90f), new Vector2(0.975f, 0.98f), Vector2.zero, Vector2.zero);

            // LEFT PANEL: Upgrades & Troop Counter Wheel
            var leftCard = CreatePanel("LeftUpgradeCard", PrepScreenPanel.transform, ColCardSlate, ColAntiqueGold);
            SetRect(leftCard.rectTransform, new Vector2(0.02f, 0.03f), new Vector2(0.31f, 0.88f), Vector2.zero, Vector2.zero);

            _leftUpgradeHeaderText = CreateText("LeftHeader", leftCard.transform, "— Army Upgrades —", _titleFont, 26, ColBrightGold, TextAnchor.MiddleCenter);
            SetRect(_leftUpgradeHeaderText.rectTransform, new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.98f), Vector2.zero, Vector2.zero);

            _atkUpgradeInfoText = BuildUpgradeRow(leftCard.transform, 0.77f, "Upgrade ATK", out _atkUpgradeBtnText, () =>
            {
                if (PlayerProgressionManager.Instance.TryUpgradeAttack()) AudioManager.Instance?.PlayUiClick();
            });
            _defUpgradeInfoText = BuildUpgradeRow(leftCard.transform, 0.63f, "Upgrade DEF", out _defUpgradeBtnText, () =>
            {
                if (PlayerProgressionManager.Instance.TryUpgradeDefense()) AudioManager.Instance?.PlayUiClick();
            });
            _hpUpgradeInfoText = BuildUpgradeRow(leftCard.transform, 0.49f, "Upgrade HP", out _hpUpgradeBtnText, () =>
            {
                if (PlayerProgressionManager.Instance.TryUpgradeHealth()) AudioManager.Instance?.PlayUiClick();
            });
            _armyExpandInfoText = BuildUpgradeRow(leftCard.transform, 0.35f, "Expand Army", out _armyExpandBtnText, () =>
            {
                if (PlayerProgressionManager.Instance.TryExpandArmyCount()) AudioManager.Instance?.PlayUiClick();
            });

            // Counter & Base HP Reference Box
            var counterBox = CreatePanel("CounterInfoBox", leftCard.transform, new Color(0.06f, 0.07f, 0.09f, 0.95f), ColAntiqueGold);
            SetRect(counterBox.rectTransform, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.31f), Vector2.zero, Vector2.zero);
            _counterInfoText = CreateText("CounterText", counterBox.transform, "", _bodyFont, 15, ColColdWhite, TextAnchor.MiddleCenter);
            SetRect(_counterInfoText.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);

            // RIGHT PANEL: Top Level Selector + 3 Deployment Slots (with '+') + Bottom 10 Shu Generals
            var rightCard = CreatePanel("RightGeneralsCard", PrepScreenPanel.transform, ColCardSlate, ColAntiqueGold);
            SetRect(rightCard.rectTransform, new Vector2(0.325f, 0.03f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero);

            _rightGeneralsHeaderText = CreateText("RightHeader", rightCard.transform, "— Deploy 3 Generals (Click '+' Slot then pick below) —", _titleFont, 22, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(_rightGeneralsHeaderText.rectTransform, new Vector2(0.025f, 0.915f), new Vector2(0.58f, 0.985f), Vector2.zero, Vector2.zero);

            // Level 1 / Level 2 / Level 3 Campaign Selector Pills
            for (int lv = 1; lv <= 3; lv++)
            {
                int capturedLv = lv;
                float lx0 = 0.59f + (lv - 1) * 0.132f;
                var lvBtn = CreateGoldButton("BtnLevel_" + lv, rightCard.transform, $"Level {lv}", 16, false, () =>
                {
                    var prog = PlayerProgressionManager.Instance;
                    if (capturedLv <= prog.State.maxUnlockedLevel)
                    {
                        prog.State.currentLevel = capturedLv;
                        prog.Save();
                        AudioManager.Instance?.PlayUiClick();
                        RefreshAllUI();
                    }
                });
                SetRect(lvBtn.GetComponent<RectTransform>(), new Vector2(lx0, 0.92f), new Vector2(lx0 + 0.125f, 0.98f), Vector2.zero, Vector2.zero);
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

                _deploySlots[sIdx] = new DeploySlotWidgets
                {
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
                        if (targetSlot >= 0)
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
                    actionBtnLabel = actBtn.GetComponentInChildren<Text>()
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
                PrepScreenPanel.SetActive(false);
                ResultModalPanel.SetActive(false);
                BattleHudPanel.SetActive(true);
                BattleManager.Instance?.StartNewBattle();
                RefreshAllUI();
            });
            SetRect(startBattleBtn.GetComponent<RectTransform>(), new Vector2(0.73f, 0.03f), new Vector2(0.975f, 0.175f), Vector2.zero, Vector2.zero);
            _startBattleBtnText = startBattleBtn.GetComponentInChildren<Text>();
        }

        private Text BuildUpgradeRow(Transform parent, float topY, string btnTitle, out Text btnLabel, Action onClick)
        {
            var row = CreatePanel("Row_" + btnTitle, parent, new Color(0.07f, 0.08f, 0.10f, 0.95f), ColAntiqueGold);
            SetRect(row.rectTransform, new Vector2(0.05f, topY - 0.12f), new Vector2(0.95f, topY), Vector2.zero, Vector2.zero);

            var info = CreateText("Info", row.transform, "", _bodyFont, 16, ColColdWhite, TextAnchor.MiddleLeft);
            SetRect(info.rectTransform, new Vector2(0.04f, 0.06f), new Vector2(0.64f, 0.94f), Vector2.zero, Vector2.zero);

            var btn = CreateGoldButton("Btn_" + btnTitle, row.transform, btnTitle, 16, false, onClick);
            SetRect(btn.GetComponent<RectTransform>(), new Vector2(0.66f, 0.16f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero);
            btnLabel = btn.GetComponentInChildren<Text>();
            return info;
        }

        private void BuildBattleHud(Transform parent)
        {
            BattleHudPanel = new GameObject("BattleTacticalHUD");
            var rt = BattleHudPanel.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            SetRect(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Bottom-Left: Enemy Cao Wei 3 Random Generals Card
            var weiBox = CreatePanel("EnemyWeiGeneralsHud", BattleHudPanel.transform, ColInkBg, ColAntiqueGold);
            SetRect(weiBox.rectTransform, new Vector2(0.015f, 0.02f), new Vector2(0.28f, 0.17f), Vector2.zero, Vector2.zero);

            _weiHudHeaderText = CreateText("WeiHudTitle", weiBox.transform, "Wei Vanguard (Random 3)", _titleFont, 19, new Color(0.55f, 0.78f, 1.0f), TextAnchor.MiddleLeft);
            SetRect(_weiHudHeaderText.rectTransform, new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero);

            _weiGeneralPortraits.Clear();
            _weiGeneralNames.Clear();
            for (int i = 0; i < 3; i++)
            {
                float x0 = 0.04f + i * 0.32f;
                var pImg = new GameObject("WeiGenP_" + i).AddComponent<Image>();
                pImg.transform.SetParent(weiBox.transform, false);
                pImg.preserveAspect = true;
                SetRect(pImg.rectTransform, new Vector2(x0, 0.22f), new Vector2(x0 + 0.27f, 0.73f), Vector2.zero, Vector2.zero);
                _weiGeneralPortraits.Add(pImg);

                var nTxt = CreateText("WeiGenN_" + i, weiBox.transform, "-", _bodyFont, 15, ColColdWhite, TextAnchor.MiddleCenter);
                SetRect(nTxt.rectTransform, new Vector2(x0 - 0.02f, 0.02f), new Vector2(x0 + 0.29f, 0.22f), Vector2.zero, Vector2.zero);
                _weiGeneralNames.Add(nTxt);
            }

            // Bottom-Center: Player's 3 Active Shu Generals Skill Bar (10s Cooldown + Hotkey Badges Q/W/E)
            var skillBar = CreatePanel("ShuSkillsHudBar", BattleHudPanel.transform, ColInkBg, ColAntiqueGold);
            SetRect(skillBar.rectTransform, new Vector2(0.30f, 0.02f), new Vector2(0.77f, 0.19f), Vector2.zero, Vector2.zero);

            _hudSkillSlots.Clear();
            for (int i = 0; i < 3; i++)
            {
                int slotIdx = i;
                float x0 = 0.02f + i * 0.325f;
                var slotCard = CreatePanel("ShuSkillSlot_" + i, skillBar.transform, ColCardSlate, ColAntiqueGold);
                SetRect(slotCard.rectTransform, new Vector2(x0, 0.08f), new Vector2(x0 + 0.305f, 0.92f), Vector2.zero, Vector2.zero);

                var port = new GameObject("Portrait").AddComponent<Image>();
                port.transform.SetParent(slotCard.transform, false);
                port.preserveAspect = true;
                SetRect(port.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.36f, 0.92f), Vector2.zero, Vector2.zero);

                var cdMask = new GameObject("CdOverlay").AddComponent<Image>();
                cdMask.transform.SetParent(port.transform, false);
                cdMask.color = new Color(0f, 0f, 0f, 0.72f);
                SetRect(cdMask.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                var nm = CreateText("Name", slotCard.transform, "关羽", _titleFont, 22, ColBrightGold, TextAnchor.MiddleLeft);
                SetRect(nm.rectTransform, new Vector2(0.40f, 0.62f), new Vector2(0.76f, 0.94f), Vector2.zero, Vector2.zero);

                var keyTxt = CreateText("KeyBadge", slotCard.transform, "[Q]", _bodyFont, 17, ColAntiqueGold, TextAnchor.MiddleRight);
                SetRect(keyTxt.rectTransform, new Vector2(0.74f, 0.62f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero);

                var skTxt = CreateText("SkillState", slotCard.transform, "过关斩将 · 就绪", _bodyFont, 16, ColColdWhite, TextAnchor.MiddleLeft);
                SetRect(skTxt.rectTransform, new Vector2(0.40f, 0.10f), new Vector2(0.96f, 0.60f), Vector2.zero, Vector2.zero);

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
                    castButton = btn
                });
            }

            // Bottom-Right: Auto-cast Toggle & Camera Controls Hint
            var ctrlBox = CreatePanel("RightBattleControls", BattleHudPanel.transform, ColInkBg, ColAntiqueGold);
            SetRect(ctrlBox.rectTransform, new Vector2(0.785f, 0.02f), new Vector2(0.985f, 0.17f), Vector2.zero, Vector2.zero);

            var autoBtn = CreateGoldButton("BtnAutoSkill", ctrlBox.transform, "自动技能：关", 18, false, () =>
            {
                var prog = PlayerProgressionManager.Instance;
                prog.State.autoCastShuSkills = !prog.State.autoCastShuSkills;
                prog.Save();
                AudioManager.Instance?.PlayUiClick();
                RefreshBattleHudStatic();
            });
            SetRect(autoBtn.GetComponent<RectTransform>(), new Vector2(0.07f, 0.52f), new Vector2(0.93f, 0.90f), Vector2.zero, Vector2.zero);
            _autoCastBtnText = autoBtn.GetComponentInChildren<Text>();

            _camHintText = CreateText("CamHint", ctrlBox.transform, "[A/D] Pan Battlefield\n[Scroll] Zoom Camera", _bodyFont, 15, ColMutedAsh, TextAnchor.MiddleCenter);
            SetRect(_camHintText.rectTransform, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.48f), Vector2.zero, Vector2.zero);
        }

        // ======================================================================
        // 2D GENERAL PORTRAIT SKILL CUT-IN OVERLAY ("2d人物闪出来并且喊")
        // ======================================================================
        private void BuildSkillCutInOverlay(Transform parent)
        {
            var banner = CreatePanel("Skill2DCutInOverlay", parent, new Color(0.04f, 0.045f, 0.06f, 0.93f), ColBrightGold);
            SkillCutInPanel = banner.gameObject;
            _cutInContainer = banner.rectTransform;
            SetRect(_cutInContainer, new Vector2(0.0f, 0.54f), new Vector2(0.56f, 0.84f), Vector2.zero, Vector2.zero);

            _cutInAccentStrip = CreatePanel("FactionAccentStrip", SkillCutInPanel.transform, ColCrimsonSeal, ColBrightGold);
            SetRect(_cutInAccentStrip.rectTransform, new Vector2(0f, 0f), new Vector2(0.022f, 1f), Vector2.zero, Vector2.zero);

            _cutInPortraitImg = new GameObject("CutIn2DPortrait").AddComponent<Image>();
            _cutInPortraitImg.transform.SetParent(SkillCutInPanel.transform, false);
            _cutInPortraitImg.preserveAspect = true;
            SetRect(_cutInPortraitImg.rectTransform, new Vector2(0.035f, 0.04f), new Vector2(0.28f, 0.96f), Vector2.zero, Vector2.zero);

            _cutInGeneralNameText = CreateText("CutInGenName", SkillCutInPanel.transform, "蜀汉 · 关羽", _bodyFont, 24, ColAntiqueGold, TextAnchor.LowerLeft);
            SetRect(_cutInGeneralNameText.rectTransform, new Vector2(0.31f, 0.64f), new Vector2(0.96f, 0.93f), Vector2.zero, Vector2.zero);

            _cutInBattleCryText = CreateText("CutInBattleCry", SkillCutInPanel.transform, "过关斩将！", _titleFont, 58, ColBrightGold, TextAnchor.MiddleLeft);
            var shadow = _cutInBattleCryText.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.92f);
            shadow.effectDistance = new Vector2(3f, -3f);
            SetRect(_cutInBattleCryText.rectTransform, new Vector2(0.31f, 0.10f), new Vector2(0.98f, 0.64f), Vector2.zero, Vector2.zero);
        }

        public void ShowSkillCutInAnimation(GeneralDefinition general, Faction faction)
        {
            if (general == null || SkillCutInPanel == null) return;
            bool en = IsEn;
            LastCutInBattleCry = general.GetBattleCry(en);

            _cutInPortraitImg.sprite = LoadPortraitSprite(general.portraitResource);
            string facName = faction == Faction.Shu ? L("Shu Han", "蜀汉大将") : L("Cao Wei", "曹魏大将");
            _cutInGeneralNameText.text = $"{facName} · {general.GetName(en)}  [{general.GetActiveName(en)}]";
            _cutInBattleCryText.text = general.GetBattleCry(en);
            _cutInBattleCryText.color = Color.Lerp(general.vfxPrimaryColor, ColBrightGold, 0.35f);
            _cutInAccentStrip.color = faction == Faction.Shu ? ColCrimsonSeal : new Color(0.14f, 0.28f, 0.56f, 0.98f);

            if (_cutInCoroutine != null) StopCoroutine(_cutInCoroutine);
            SkillCutInPanel.SetActive(true);
            _cutInCoroutine = StartCoroutine(AnimateCutInSlide(faction));
        }

        private IEnumerator AnimateCutInSlide(Faction faction)
        {
            // Shu flashes in from Left; Wei flashes in from Right!
            Vector2 targetMin = faction == Faction.Shu ? new Vector2(0.01f, 0.56f) : new Vector2(0.43f, 0.56f);
            Vector2 targetMax = faction == Faction.Shu ? new Vector2(0.57f, 0.85f) : new Vector2(0.99f, 0.85f);
            float slideDir = faction == Faction.Shu ? -0.55f : 0.55f;

            float t = 0f;
            while (t < 0.18f)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / 0.18f);
                float ease = 1f - (1f - p) * (1f - p);
                float offset = Mathf.Lerp(slideDir, 0f, ease);
                SetRect(_cutInContainer, targetMin + new Vector2(offset, 0f), targetMax + new Vector2(offset, 0f), Vector2.zero, Vector2.zero);
                yield return null;
            }
            SetRect(_cutInContainer, targetMin, targetMax, Vector2.zero, Vector2.zero);
            yield return new WaitForSecondsRealtime(1.15f);
            SkillCutInPanel.SetActive(false);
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
                    PlayerProgressionManager.Instance.State.difficulty = lv;
                    PlayerProgressionManager.Instance.Save();
                    AudioManager.Instance?.PlayUiClick();
                    RefreshSettingsUI();
                    RefreshTopBar();
                });
                SetRect(dBtn.GetComponent<RectTransform>(), new Vector2(x0, 0.65f), new Vector2(x0 + 0.135f, 0.75f), Vector2.zero, Vector2.zero);
                _diffButtons[i] = dBtn;
            }

            _diffRuleDescText = CreateText("DiffRuleDesc", SettingsModalPanel.transform, "", _bodyFont, 16, ColColdWhite, TextAnchor.MiddleLeft);
            SetRect(_diffRuleDescText.rectTransform, new Vector2(0.04f, 0.53f), new Vector2(0.47f, 0.63f), Vector2.zero, Vector2.zero);

            _audioHeaderText = CreateText("AudioHeader", SettingsModalPanel.transform, "Audio Volume", _titleFont, 23, ColAntiqueGold, TextAnchor.MiddleLeft);
            SetRect(_audioHeaderText.rectTransform, new Vector2(0.04f, 0.42f), new Vector2(0.45f, 0.49f), Vector2.zero, Vector2.zero);

            BuildAudioSliderRow(SettingsModalPanel.transform, "BGM Volume", 0.30f, out _bgmLabelText, out _bgmSlider, out _bgmValueText, val =>
            {
                var prog = PlayerProgressionManager.Instance;
                prog.State.bgmVolume = val;
                AudioManager.Instance?.ApplySettings(prog.State.bgmVolume, prog.State.sfxVolume);
                prog.Save();
                _bgmValueText.text = Mathf.RoundToInt(val * 100f) + "%";
            });

            BuildAudioSliderRow(SettingsModalPanel.transform, "SFX Volume", 0.16f, out _sfxLabelText, out _sfxSlider, out _sfxValueText, val =>
            {
                var prog = PlayerProgressionManager.Instance;
                prog.State.sfxVolume = val;
                AudioManager.Instance?.ApplySettings(prog.State.bgmVolume, prog.State.sfxVolume);
                prog.Save();
                _sfxValueText.text = Mathf.RoundToInt(val * 100f) + "%";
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

        private void BuildResultModal(Transform parent)
        {
            var modal = CreatePanel("ResultSettlementModal", parent, new Color(0.04f, 0.045f, 0.06f, 0.96f), ColBrightGold);
            ResultModalPanel = modal.gameObject;
            SetRect(modal.rectTransform, new Vector2(0.26f, 0.24f), new Vector2(0.74f, 0.76f), Vector2.zero, Vector2.zero);

            _resultTitleText = CreateText("ResultTitle", ResultModalPanel.transform, "守御剑阁 · 大捷！", _titleFont, 46, ColBrightGold, TextAnchor.MiddleCenter);
            SetRect(_resultTitleText.rectTransform, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.92f), Vector2.zero, Vector2.zero);

            _resultBodyText = CreateText("ResultBody", ResultModalPanel.transform, "", _bodyFont, 22, ColColdWhite, TextAnchor.MiddleCenter);
            SetRect(_resultBodyText.rectTransform, new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.68f), Vector2.zero, Vector2.zero);

            var btnPrep = CreateGoldButton("BtnReturnPrep", ResultModalPanel.transform, "Upgrades & Generals", 20, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                ResultModalPanel.SetActive(false);
                PrepScreenPanel.SetActive(true);
                RefreshAllUI();
            });
            SetRect(btnPrep.GetComponent<RectTransform>(), new Vector2(0.10f, 0.08f), new Vector2(0.47f, 0.23f), Vector2.zero, Vector2.zero);
            _resultPrepBtnText = btnPrep.GetComponentInChildren<Text>();

            var btnRetry = CreateGoldButton("BtnReplay", ResultModalPanel.transform, "Battle Again", 20, true, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                ResultModalPanel.SetActive(false);
                PrepScreenPanel.SetActive(false);
                BattleHudPanel.SetActive(true);
                BattleManager.Instance?.StartNewBattle();
                RefreshAllUI();
            });
            SetRect(btnRetry.GetComponent<RectTransform>(), new Vector2(0.53f, 0.08f), new Vector2(0.90f, 0.23f), Vector2.zero, Vector2.zero);
            _resultReplayBtnText = btnRetry.GetComponentInChildren<Text>();
        }

        private void HandleBattleEnded(BattleState finalState, LootReward loot)
        {
            if (ResultModalPanel == null) return;
            ResultModalPanel.SetActive(true);

            if (_resultPrepBtnText != null) _resultPrepBtnText.text = L("Upgrades & Generals", "返回军备强化与招募");
            if (_resultReplayBtnText != null) _resultReplayBtnText.text = L("Battle Again", "再次迎战曹军");

            if (finalState == BattleState.Victory && loot != null)
            {
                _resultTitleText.text = L("VICTORY AT JIANGE PASS!", "剑阁大捷 · 曹军败退！");
                _resultTitleText.color = ColBrightGold;
                _resultBodyText.text = IsEn
                    ? $"All invading Cao Wei forces annihilated!\n\n[Loot Rewards]\nWood +{loot.wood}    Iron +{loot.iron}    Gold +{loot.gold}\n(Use Wood & Iron to upgrade ATK/DEF/HP, Gold to recruit Generals & expand troops)"
                    : $"成功全歼进犯曹魏军团，守住剑阁天险！\n\n【战利品掉落】\n木材 +{loot.wood}    铁矿 +{loot.iron}    金币 +{loot.gold}\n（可用于升级军队攻/防/血，招募新大将与扩充兵力）";
            }
            else
            {
                _resultTitleText.text = L("JIANGE BREACHED · GAME OVER", "剑阁失守 · GAME OVER");
                _resultTitleText.color = new Color(0.95f, 0.32f, 0.26f, 1f);
                _resultBodyText.text = IsEn
                    ? "Cao Wei forces broke through Jiange Pass! Shu Han defeated.\n\nReturn to Upgrades to strengthen your army and adjust your 3 Generals."
                    : "曹魏军团突破剑阁关隘防线，蜀汉战败！\n\n建议返回军备界面强化军队攻防生命、调整出战大将克制阵容后再战。";
            }
            RefreshTopBar();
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
            if (_prepSubText != null)
                _prepSubText.text = L("Ambush Mountain Road · Defend Gate · Hold Jiange Pass", "左路蜀道设伏 · 中门拒守冲车 · 死守剑阁天险（曹军突破剑阁即战败）");
            if (_leftUpgradeHeaderText != null)
                _leftUpgradeHeaderText.text = L("— Army Upgrades —", "— 军备强化 —");
            if (_rightGeneralsHeaderText != null)
                _rightGeneralsHeaderText.text = L("— 3 Active Slots (Click '+' then pick below) —", "— 点将出征（点击上方 '+' 槽位再选下方大将）—");
            if (_startBattleBtnText != null)
                _startBattleBtnText.text = L("Start", "开始战斗");

            // Update Level 1 / 2 / 3 Selector Buttons
            for (int lv = 1; lv <= 3; lv++)
            {
                var lb = _levelButtons[lv - 1];
                if (lb == null) continue;
                bool unlocked = lv <= prog.State.maxUnlockedLevel;
                bool active = lv == prog.State.currentLevel;
                lb.GetComponent<Image>().color = active ? ColCrimsonSeal : (unlocked ? ColCardSlate : new Color(0.07f, 0.07f, 0.08f, 0.7f));
                var lTxt = lb.GetComponentInChildren<Text>();
                if (lTxt != null)
                {
                    lTxt.text = unlocked ? L($"Lv.{lv}", $"第{lv}关") : L($"Lv.{lv} 🔒", $"第{lv}关🔒");
                    lTxt.color = unlocked ? ColBrightGold : ColMutedAsh;
                }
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
                        ? L("Pick below or click again to clear", "点击下方大将替换 / 再点清空")
                        : L($"Slot {sIdx + 1} · {def.GetActiveName(IsEn)}", $"出战位{sIdx + 1} · {def.GetActiveName(IsEn)}");
                }
                else
                {
                    sw.portrait.gameObject.SetActive(false);
                    sw.plusSignText.gameObject.SetActive(true);
                    sw.nameText.text = L($"Slot {sIdx + 1} (Empty)", $"出战位 {sIdx + 1} (空)");
                    sw.slotBadgeText.text = isEditing
                        ? L("Now select a General below!", "请点击下方大将上阵！")
                        : L("Click '+' to deploy", "点击 '+' 选择大将");
                }
            }

            if (_atkUpgradeBtnText != null) _atkUpgradeBtnText.text = L("Upgrade ATK", "强化攻击");
            if (_defUpgradeBtnText != null) _defUpgradeBtnText.text = L("Upgrade DEF", "强化防御");
            if (_hpUpgradeBtnText != null) _hpUpgradeBtnText.text = L("Upgrade HP", "强化生命");
            if (_armyExpandBtnText != null) _armyExpandBtnText.text = L("Expand Army", "扩充兵力");

            if (_counterInfoText != null)
            {
                _counterInfoText.text = IsEn
                    ? "[Unit Counters & Base HP]\nCavalry(100) > Shield(200) > Archer(80)\nArcher(80) > Spearman(150) > Cavalry(100)\nAll Units > Siege Ram(4500 HP / 2000 Gate Dmg)\nGenerals(2000 HP / 10s CD) · City Gate(20000 HP)"
                    : "【三战兵种克制与基础兵力】\n骑兵(100) → 克盾兵(200) → 克弓兵(80)\n弓兵(80) → 克枪兵(150) → 克骑兵(100)\n全战兵克器械(重甲攻城车4500血/撞门2000血)\n大将(2000血/双技能10秒CD) · 城门(20000血)";
            }

            prog.GetAttackUpgradeCost(out int aw, out int ai);
            _atkUpgradeInfoText.text = IsEn
                ? $"Army ATK Lv.{prog.State.attackUpgradeLevel} (+{prog.State.attackUpgradeLevel * 8}%)\nCost: Wood {aw} / Iron {ai}"
                : $"全军攻击 Lv.{prog.State.attackUpgradeLevel} (+{prog.State.attackUpgradeLevel * 8}%)\n消耗: 木材 {aw} / 铁 {ai}";

            prog.GetDefenseUpgradeCost(out int dw, out int di);
            _defUpgradeInfoText.text = IsEn
                ? $"Army DEF Lv.{prog.State.defenseUpgradeLevel} (+{prog.State.defenseUpgradeLevel * 8}%)\nCost: Wood {dw} / Iron {di}"
                : $"全军防御 Lv.{prog.State.defenseUpgradeLevel} (+{prog.State.defenseUpgradeLevel * 8}%)\n消耗: 木材 {dw} / 铁 {di}";

            prog.GetHealthUpgradeCost(out int hw, out int hi);
            _hpUpgradeInfoText.text = IsEn
                ? $"Army HP Lv.{prog.State.healthUpgradeLevel} (+{prog.State.healthUpgradeLevel * 10}%)\nCost: Wood {hw} / Iron {hi}"
                : $"全军生命 Lv.{prog.State.healthUpgradeLevel} (+{prog.State.healthUpgradeLevel * 10}%)\n消耗: 木材 {hw} / 铁 {hi}";

            int armyGold = prog.GetExpandArmyGoldCost();
            _armyExpandInfoText.text = IsEn
                ? $"Army Size Lv.{prog.State.extraArmyCountLevel} (+{prog.State.extraArmyCountLevel * 2} squads)\nCost: Gold {armyGold}"
                : $"驻防扩编 Lv.{prog.State.extraArmyCountLevel} (+{prog.State.extraArmyCountLevel * 2}队)\n消耗: 金币 {armyGold}";

            foreach (var cw in _shuCardWidgets)
            {
                var def = GeneralDatabase.GetById(cw.generalId);
                bool unlocked = prog.IsGeneralUnlocked(cw.generalId);
                bool selected = prog.State.selectedShuGenerals.Contains(cw.generalId);

                cw.cardBg.color = selected ? ColCardSelected : ColInkBg;
                if (cw.cardOutline != null)
                    cw.cardOutline.effectColor = selected ? ColBrightGold : new Color(0.45f, 0.38f, 0.22f, 0.75f);
                if (cw.nameLabel != null)
                    cw.nameLabel.text = GetGeneralNameLoc(def);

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

            _selectedDetailText.text = IsEn
                ? $"[{inspected.GetName(true)} · {inspected.GetTitle(true)}] (Deployed {deployedCount}/3)\nActive [{inspected.GetActiveName(true)}] (CD: 10s) — Cry: \"{inspected.GetBattleCry(true)}\" | {inspected.GetActiveDesc(true)}\nPassive [{inspected.GetPassiveName(true)}] — {inspected.GetPassiveDesc(true)}"
                : $"【{inspected.displayName} · {inspected.courtesyTitle}】 (已选出战 {deployedCount}/3)\n主动技能【{inspected.activeSkillName}】(CD: 10秒) — 呐喊：「{inspected.battleCry}」 {inspected.activeSkillDesc}\n被动技能【{inspected.passiveSkillName}】 — {inspected.passiveSkillDesc}";
        }

        private void RefreshBattleHudStatic()
        {
            var prog = PlayerProgressionManager.Instance;
            var bm = BattleManager.Instance;
            if (prog == null) return;

            if (_weiHudHeaderText != null)
                _weiHudHeaderText.text = L("Wei Vanguard (Random 3)", "曹魏进犯三将（随机出战）");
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
            if (_diffHeaderText != null) _diffHeaderText.text = L("Difficulty (COC Legend Stat Scaling)", "游戏难度（COC 传奇321电竞攻守阶梯修正）");
            if (_audioHeaderText != null) _audioHeaderText.text = L("Audio Volume", "音频设置");
            if (_bgmLabelText != null) _bgmLabelText.text = L("BGM Volume", "背景音乐 (BGM)");
            if (_sfxLabelText != null) _sfxLabelText.text = L("SFX Volume", "战场音效 (SFX)");
            if (_keyHeaderText != null) _keyHeaderText.text = L("Keybindings (Click button then press key)", "键位设置（点击右侧按键框后按任意键绑定）");

            string[] diffBtnTxts = IsEn
                ? new[] { "Low (100%)", "Med (90/110%)", "High (80/125%)" }
                : new[] { "低 (标准)", "中 (进阶)", "高 (传奇)" };

            for (int i = 0; i < 3; i++)
            {
                bool active = (int)s.difficulty == i;
                if (_diffButtons[i] != null)
                {
                    _diffButtons[i].GetComponent<Image>().color = active ? ColCrimsonSeal : ColCardSlate;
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

            CombatRules.GetDifficultyMultipliers(s.difficulty, out float atkM, out float defM, out float lootM);
            if (_diffRuleDescText != null)
            {
                _diffRuleDescText.text = IsEn
                    ? $"Scaling: Wei ATK/HP {Mathf.RoundToInt(atkM * 100)}%  |  Shu ATK/HP {Mathf.RoundToInt(defM * 100)}%  |  Loot {lootM:0.0}x"
                    : $"当前修正：进攻曹军数值 {Mathf.RoundToInt(atkM * 100)}%  |  守城蜀军数值 {Mathf.RoundToInt(defM * 100)}%  |  战利品掉落 {lootM:0.0}x";
            }

            if (_bgmSlider != null) _bgmSlider.SetValueWithoutNotify(s.bgmVolume);
            if (_bgmValueText != null) _bgmValueText.text = Mathf.RoundToInt(s.bgmVolume * 100f) + "%";
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(s.sfxVolume);
            if (_sfxValueText != null) _sfxValueText.text = Mathf.RoundToInt(s.sfxVolume * 100f) + "%";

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
}
