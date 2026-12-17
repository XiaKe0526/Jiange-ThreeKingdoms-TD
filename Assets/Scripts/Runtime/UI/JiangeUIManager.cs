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
        private Text _speedBtnText;
        private Text _pauseBtnText;

        // Prep Screen Widgets
        private Text _atkUpgradeInfoText;
        private Text _defUpgradeInfoText;
        private Text _hpUpgradeInfoText;
        private Text _armyExpandInfoText;
        private Text _selectedDetailText;
        private readonly List<GeneralCardWidgets> _shuCardWidgets = new List<GeneralCardWidgets>();
        private string _inspectedGeneralId = "shu_guanyu";

        // Battle HUD Widgets
        private readonly List<HudSkillSlotWidgets> _hudSkillSlots = new List<HudSkillSlotWidgets>();
        private readonly List<Image> _weiGeneralPortraits = new List<Image>();
        private readonly List<Text> _weiGeneralNames = new List<Text>();
        private Text _autoCastBtnText;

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

        private void BuildTopStatusBar(Transform parent)
        {
            var topBar = CreatePanel("TopResourceBar", parent, new Color(0.04f, 0.045f, 0.055f, 0.94f), ColAntiqueGold);
            SetAnchorStretchTop(topBar.rectTransform, 64f);

            _resourceText = CreateText("ResourceCounters", topBar.transform, "木材: 300   铁矿: 300   金币: 500", _bodyFont, 22, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(_resourceText.rectTransform, new Vector2(0f, 0f), new Vector2(0.36f, 1f), new Vector2(26f, 0f), Vector2.zero);

            _gateAndWaveStatusText = CreateText("GateWaveStatus", topBar.transform, "剑阁守御战 · 备战整军", _titleFont, 25, ColColdWhite, TextAnchor.MiddleCenter);
            SetRect(_gateAndWaveStatusText.rectTransform, new Vector2(0.36f, 0f), new Vector2(0.64f, 1f), Vector2.zero, Vector2.zero);

            _difficultyBadgeText = CreateText("DiffBadge", topBar.transform, "难度：低 (标准)", _bodyFont, 19, ColAntiqueGold, TextAnchor.MiddleRight);
            SetRect(_difficultyBadgeText.rectTransform, new Vector2(0.64f, 0f), new Vector2(0.76f, 1f), Vector2.zero, new Vector2(-12f, 0f));

            var prepBtn = CreateGoldButton("BtnOpenPrep", topBar.transform, "备战/强化", 18, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                PrepScreenPanel.SetActive(!PrepScreenPanel.activeSelf);
                RefreshAllUI();
            });
            SetRect(prepBtn.GetComponent<RectTransform>(), new Vector2(0.765f, 0.15f), new Vector2(0.835f, 0.85f), Vector2.zero, Vector2.zero);

            var speedBtn = CreateGoldButton("BtnSpeed", topBar.transform, "1x 倍速", 18, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                BattleManager.Instance?.CycleBattleSpeed();
                RefreshTopBar();
            });
            SetRect(speedBtn.GetComponent<RectTransform>(), new Vector2(0.84f, 0.15f), new Vector2(0.895f, 0.85f), Vector2.zero, Vector2.zero);
            _speedBtnText = speedBtn.GetComponentInChildren<Text>();

            var pauseBtn = CreateGoldButton("BtnPause", topBar.transform, "暂停", 18, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                BattleManager.Instance?.TogglePause();
                RefreshTopBar();
            });
            SetRect(pauseBtn.GetComponent<RectTransform>(), new Vector2(0.90f, 0.15f), new Vector2(0.942f, 0.85f), Vector2.zero, Vector2.zero);
            _pauseBtnText = pauseBtn.GetComponentInChildren<Text>();

            var setBtn = CreateGoldButton("BtnSettings", topBar.transform, "设置", 18, true, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                SettingsModalPanel.SetActive(!SettingsModalPanel.activeSelf);
                RefreshSettingsUI();
            });
            SetRect(setBtn.GetComponent<RectTransform>(), new Vector2(0.946f, 0.15f), new Vector2(0.99f, 0.85f), Vector2.zero, Vector2.zero);
        }

        private void BuildPrepAndUpgradeScreen(Transform parent)
        {
            var panelImg = CreatePanel("PrepAndUpgradeScreen", parent, ColInkBg, ColAntiqueGold);
            PrepScreenPanel = panelImg.gameObject;
            SetRect(panelImg.rectTransform, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.92f), Vector2.zero, Vector2.zero);

            // Header Title
            var header = CreateText("PrepTitle", PrepScreenPanel.transform, "剑阁风云 · 军备强化与点将出征", _titleFont, 36, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(header.rectTransform, new Vector2(0.025f, 0.90f), new Vector2(0.65f, 0.98f), Vector2.zero, Vector2.zero);

            var sub = CreateText("PrepSubtitle", PrepScreenPanel.transform, "左路蜀道设伏 · 中门拒守冲车 · 死守剑阁天险（曹军突破剑阁即战败）", _bodyFont, 19, ColMutedAsh, TextAnchor.MiddleRight);
            SetRect(sub.rectTransform, new Vector2(0.48f, 0.90f), new Vector2(0.975f, 0.98f), Vector2.zero, Vector2.zero);

            // LEFT PANEL: Upgrades & Troop Counter Wheel
            var leftCard = CreatePanel("LeftUpgradeCard", PrepScreenPanel.transform, ColCardSlate, ColAntiqueGold);
            SetRect(leftCard.rectTransform, new Vector2(0.02f, 0.03f), new Vector2(0.31f, 0.88f), Vector2.zero, Vector2.zero);

            var leftTitle = CreateText("LeftHeader", leftCard.transform, "— 军备强化 —", _titleFont, 28, ColBrightGold, TextAnchor.MiddleCenter);
            SetRect(leftTitle.rectTransform, new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.98f), Vector2.zero, Vector2.zero);

            _atkUpgradeInfoText = BuildUpgradeRow(leftCard.transform, 0.77f, "强化攻击", () =>
            {
                if (PlayerProgressionManager.Instance.TryUpgradeAttack()) AudioManager.Instance?.PlayUiClick();
            });
            _defUpgradeInfoText = BuildUpgradeRow(leftCard.transform, 0.63f, "强化防御", () =>
            {
                if (PlayerProgressionManager.Instance.TryUpgradeDefense()) AudioManager.Instance?.PlayUiClick();
            });
            _hpUpgradeInfoText = BuildUpgradeRow(leftCard.transform, 0.49f, "强化生命", () =>
            {
                if (PlayerProgressionManager.Instance.TryUpgradeHealth()) AudioManager.Instance?.PlayUiClick();
            });
            _armyExpandInfoText = BuildUpgradeRow(leftCard.transform, 0.35f, "扩充兵力", () =>
            {
                if (PlayerProgressionManager.Instance.TryExpandArmyCount()) AudioManager.Instance?.PlayUiClick();
            });

            // Counter & Base HP Reference Box
            var counterBox = CreatePanel("CounterInfoBox", leftCard.transform, new Color(0.06f, 0.07f, 0.09f, 0.95f), ColAntiqueGold);
            SetRect(counterBox.rectTransform, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.31f), Vector2.zero, Vector2.zero);
            var counterTxt = CreateText("CounterText", counterBox.transform,
                "【三战兵种克制与基础兵力】\n" +
                "骑兵(100) → 克盾兵(200) → 克弓兵(80)\n" +
                "弓兵(80) → 克枪兵(150) → 克骑兵(100)\n" +
                "全战兵克器械(攻城车1000血/撞门2000血)\n" +
                "大将(2000血/双技能10秒CD) · 城门(20000血)",
                _bodyFont, 16, ColColdWhite, TextAnchor.MiddleCenter);
            SetRect(counterTxt.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);

            // RIGHT PANEL: 10 Shu Generals 5x2 Grid ("点将出征 3/10")
            var rightCard = CreatePanel("RightGeneralsCard", PrepScreenPanel.transform, ColCardSlate, ColAntiqueGold);
            SetRect(rightCard.rectTransform, new Vector2(0.325f, 0.03f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero);

            var rightTitle = CreateText("RightHeader", rightCard.transform, "— 点将出征（蜀汉十将选三应战 · 金币可招募新大将）—", _titleFont, 26, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(rightTitle.rectTransform, new Vector2(0.03f, 0.91f), new Vector2(0.97f, 0.985f), Vector2.zero, Vector2.zero);

            _shuCardWidgets.Clear();
            var shuList = GeneralDatabase.ShuGenerals;
            for (int i = 0; i < shuList.Count; i++)
            {
                var def = shuList[i];
                int row = i / 5;
                int col = i % 5;
                float x0 = 0.025f + col * 0.192f;
                float x1 = x0 + 0.180f;
                float y1 = row == 0 ? 0.89f : 0.54f;
                float y0 = y1 - 0.33f;

                var card = CreatePanel("ShuCard_" + def.id, rightCard.transform, ColInkBg, ColAntiqueGold);
                SetRect(card.rectTransform, new Vector2(x0, y0), new Vector2(x1, y1), Vector2.zero, Vector2.zero);

                var portraitImg = new GameObject("Portrait").AddComponent<Image>();
                portraitImg.transform.SetParent(card.transform, false);
                portraitImg.sprite = LoadPortraitSprite(def.portraitResource);
                portraitImg.preserveAspect = true;
                SetRect(portraitImg.rectTransform, new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);

                string capturedId = def.id;
                var inspectBtn = portraitImg.gameObject.AddComponent<Button>();
                inspectBtn.onClick.AddListener(() =>
                {
                    _inspectedGeneralId = capturedId;
                    AudioManager.Instance?.PlayUiClick();
                    RefreshPrepScreen();
                });

                var nameLbl = CreateText("GenName", card.transform, def.displayName, _titleFont, 22, ColBrightGold, TextAnchor.MiddleLeft);
                SetRect(nameLbl.rectTransform, new Vector2(0.08f, 0.15f), new Vector2(0.56f, 0.28f), Vector2.zero, Vector2.zero);

                var badgeLbl = CreateText("Badge", card.transform, "出战中", _bodyFont, 15, ColAntiqueGold, TextAnchor.MiddleRight);
                SetRect(badgeLbl.rectTransform, new Vector2(0.50f, 0.15f), new Vector2(0.93f, 0.28f), Vector2.zero, Vector2.zero);

                var actBtn = CreateGoldButton("CardActionBtn", card.transform, "上阵", 15, false, () =>
                {
                    _inspectedGeneralId = capturedId;
                    var prog = PlayerProgressionManager.Instance;
                    if (!prog.IsGeneralUnlocked(capturedId))
                    {
                        prog.TryRecruitGeneral(capturedId);
                    }
                    else
                    {
                        prog.ToggleSelectShuGeneral(capturedId);
                    }
                    AudioManager.Instance?.PlayUiClick();
                    RefreshPrepScreen();
                });
                SetRect(actBtn.GetComponent<RectTransform>(), new Vector2(0.07f, 0.02f), new Vector2(0.93f, 0.145f), Vector2.zero, Vector2.zero);

                _shuCardWidgets.Add(new GeneralCardWidgets
                {
                    generalId = def.id,
                    cardBg = card,
                    cardOutline = card.GetComponent<Outline>(),
                    statusBadge = badgeLbl,
                    actionBtn = actBtn,
                    actionBtnLabel = actBtn.GetComponentInChildren<Text>()
                });
            }

            // Selected General Skill Detail Bar + Crimson Start Battle Button
            var detailBox = CreatePanel("GeneralSkillDetail", rightCard.transform, new Color(0.05f, 0.06f, 0.08f, 0.96f), ColAntiqueGold);
            SetRect(detailBox.rectTransform, new Vector2(0.025f, 0.025f), new Vector2(0.71f, 0.18f), Vector2.zero, Vector2.zero);

            _selectedDetailText = CreateText("SkillDetailText", detailBox.transform, "", _bodyFont, 18, ColColdWhite, TextAnchor.MiddleLeft);
            SetRect(_selectedDetailText.rectTransform, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), Vector2.zero, Vector2.zero);

            var startBattleBtn = CreateGoldButton("BtnStartBattle", rightCard.transform, "出征迎敌 · 镇守剑阁", 26, true, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                PrepScreenPanel.SetActive(false);
                ResultModalPanel.SetActive(false);
                BattleHudPanel.SetActive(true);
                BattleManager.Instance?.StartNewBattle();
                RefreshAllUI();
            });
            SetRect(startBattleBtn.GetComponent<RectTransform>(), new Vector2(0.73f, 0.03f), new Vector2(0.975f, 0.175f), Vector2.zero, Vector2.zero);
        }

        private Text BuildUpgradeRow(Transform parent, float topY, string btnTitle, Action onClick)
        {
            var row = CreatePanel("Row_" + btnTitle, parent, new Color(0.07f, 0.08f, 0.10f, 0.95f), ColAntiqueGold);
            SetRect(row.rectTransform, new Vector2(0.05f, topY - 0.12f), new Vector2(0.95f, topY), Vector2.zero, Vector2.zero);

            var info = CreateText("Info", row.transform, "", _bodyFont, 17, ColColdWhite, TextAnchor.MiddleLeft);
            SetRect(info.rectTransform, new Vector2(0.04f, 0.06f), new Vector2(0.66f, 0.94f), Vector2.zero, Vector2.zero);

            var btn = CreateGoldButton("Btn_" + btnTitle, row.transform, btnTitle, 17, false, onClick);
            SetRect(btn.GetComponent<RectTransform>(), new Vector2(0.68f, 0.16f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero);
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

            var weiHeader = CreateText("WeiHudTitle", weiBox.transform, "曹魏进犯三将（随机出战）", _titleFont, 20, new Color(0.55f, 0.78f, 1.0f), TextAnchor.MiddleLeft);
            SetRect(weiHeader.rectTransform, new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero);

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

            var hint = CreateText("CamHint", ctrlBox.transform, "[A/D] 巡视山路·城门·剑阁\n[滚轮] 缩放战场镜头", _bodyFont, 15, ColMutedAsh, TextAnchor.MiddleCenter);
            SetRect(hint.rectTransform, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.48f), Vector2.zero, Vector2.zero);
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
            LastCutInBattleCry = general.battleCry;

            _cutInPortraitImg.sprite = LoadPortraitSprite(general.portraitResource);
            string facName = faction == Faction.Shu ? "蜀汉大将" : "曹魏大将";
            _cutInGeneralNameText.text = $"{facName} · {general.displayName}  【{general.activeSkillName}】";
            _cutInBattleCryText.text = general.battleCry;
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

            var title = CreateText("SettingsTitle", SettingsModalPanel.transform, "系统设置  |  难度 · 音频 · 键位", _titleFont, 36, ColBrightGold, TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, new Vector2(0.04f, 0.88f), new Vector2(0.80f, 0.97f), Vector2.zero, Vector2.zero);

            var closeBtn = CreateGoldButton("BtnCloseSettings", SettingsModalPanel.transform, "保存并返回 [ESC]", 18, true, () =>
            {
                _waitingRebindAction = null;
                AudioManager.Instance?.PlayUiClick();
                SettingsModalPanel.SetActive(false);
            });
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.80f, 0.89f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);

            // LEFT COLUMN: Difficulty (Low / Medium / High) + Audio Sliders (BGM / SFX)
            var diffTitle = CreateText("DiffHeader", SettingsModalPanel.transform, "游戏难度（COC 传奇321电竞攻守阶梯修正）", _titleFont, 24, ColAntiqueGold, TextAnchor.MiddleLeft);
            SetRect(diffTitle.rectTransform, new Vector2(0.04f, 0.77f), new Vector2(0.48f, 0.84f), Vector2.zero, Vector2.zero);

            string[] diffNames = { "低 (标准)", "中 (进阶)", "高 (传奇)" };
            for (int i = 0; i < 3; i++)
            {
                DifficultyLevel lv = (DifficultyLevel)i;
                float x0 = 0.04f + i * 0.148f;
                var dBtn = CreateGoldButton("BtnDiff_" + lv, SettingsModalPanel.transform, diffNames[i], 20, false, () =>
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

            _diffRuleDescText = CreateText("DiffRuleDesc", SettingsModalPanel.transform, "", _bodyFont, 17, ColColdWhite, TextAnchor.MiddleLeft);
            SetRect(_diffRuleDescText.rectTransform, new Vector2(0.04f, 0.53f), new Vector2(0.47f, 0.63f), Vector2.zero, Vector2.zero);

            var audioHeader = CreateText("AudioHeader", SettingsModalPanel.transform, "音频设置", _titleFont, 24, ColAntiqueGold, TextAnchor.MiddleLeft);
            SetRect(audioHeader.rectTransform, new Vector2(0.04f, 0.42f), new Vector2(0.45f, 0.49f), Vector2.zero, Vector2.zero);

            BuildAudioSliderRow(SettingsModalPanel.transform, "背景音乐 (BGM)", 0.30f, out _bgmSlider, out _bgmValueText, val =>
            {
                var prog = PlayerProgressionManager.Instance;
                prog.State.bgmVolume = val;
                AudioManager.Instance?.ApplySettings(prog.State.bgmVolume, prog.State.sfxVolume);
                prog.Save();
                _bgmValueText.text = Mathf.RoundToInt(val * 100f) + "%";
            });

            BuildAudioSliderRow(SettingsModalPanel.transform, "战场音效 (SFX)", 0.16f, out _sfxSlider, out _sfxValueText, val =>
            {
                var prog = PlayerProgressionManager.Instance;
                prog.State.sfxVolume = val;
                AudioManager.Instance?.ApplySettings(prog.State.bgmVolume, prog.State.sfxVolume);
                prog.Save();
                _sfxValueText.text = Mathf.RoundToInt(val * 100f) + "%";
            });

            // RIGHT COLUMN: Customizable Keybindings ("可以调键位")
            var keyHeader = CreateText("KeyHeader", SettingsModalPanel.transform, "键位设置（点击右侧按键框后按任意键绑定）", _titleFont, 24, ColAntiqueGold, TextAnchor.MiddleLeft);
            SetRect(keyHeader.rectTransform, new Vector2(0.52f, 0.77f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero);

            (string id, string label)[] rows =
            {
                ("skill1", "大将一技能释放"),
                ("skill2", "大将二技能释放"),
                ("skill3", "大将三技能释放"),
                ("pause",  "战术暂停 / 继续"),
                ("speed",  "战斗倍速切换"),
                ("cam",    "战场镜头复位")
            };

            _keybindButtonLabels.Clear();
            for (int i = 0; i < rows.Length; i++)
            {
                float top = 0.74f - i * 0.11f;
                string actId = rows[i].id;
                var rLbl = CreateText("KeyLbl_" + actId, SettingsModalPanel.transform, rows[i].label, _bodyFont, 19, ColColdWhite, TextAnchor.MiddleLeft);
                SetRect(rLbl.rectTransform, new Vector2(0.52f, top - 0.09f), new Vector2(0.76f, top), Vector2.zero, Vector2.zero);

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

        private void BuildAudioSliderRow(Transform parent, string title, float y0, out Slider slider, out Text valText, Action<float> onChanged)
        {
            var lbl = CreateText("Lbl_" + title, parent, title, _bodyFont, 19, ColColdWhite, TextAnchor.MiddleLeft);
            SetRect(lbl.rectTransform, new Vector2(0.04f, y0), new Vector2(0.21f, y0 + 0.09f), Vector2.zero, Vector2.zero);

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

            var btnPrep = CreateGoldButton("BtnReturnPrep", ResultModalPanel.transform, "返回军备强化与招募", 21, false, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                ResultModalPanel.SetActive(false);
                PrepScreenPanel.SetActive(true);
                RefreshAllUI();
            });
            SetRect(btnPrep.GetComponent<RectTransform>(), new Vector2(0.10f, 0.08f), new Vector2(0.47f, 0.23f), Vector2.zero, Vector2.zero);

            var btnRetry = CreateGoldButton("BtnReplay", ResultModalPanel.transform, "再次迎战曹军", 21, true, () =>
            {
                AudioManager.Instance?.PlayUiClick();
                ResultModalPanel.SetActive(false);
                PrepScreenPanel.SetActive(false);
                BattleHudPanel.SetActive(true);
                BattleManager.Instance?.StartNewBattle();
                RefreshAllUI();
            });
            SetRect(btnRetry.GetComponent<RectTransform>(), new Vector2(0.53f, 0.08f), new Vector2(0.90f, 0.23f), Vector2.zero, Vector2.zero);
        }

        private void HandleBattleEnded(BattleState finalState, LootReward loot)
        {
            if (ResultModalPanel == null) return;
            ResultModalPanel.SetActive(true);

            if (finalState == BattleState.Victory && loot != null)
            {
                _resultTitleText.text = "剑阁大捷 · 曹军败退！";
                _resultTitleText.color = ColBrightGold;
                _resultBodyText.text =
                    $"成功全歼进犯曹魏军团，守住剑阁天险！\n\n" +
                    $"【战利品掉落】\n" +
                    $"木材 +{loot.wood}    铁矿 +{loot.iron}    金币 +{loot.gold}\n" +
                    $"（可用于升级军队攻/防/血，招募新大将与扩充兵力）";
            }
            else
            {
                _resultTitleText.text = "剑阁失守 · GAME OVER";
                _resultTitleText.color = new Color(0.95f, 0.32f, 0.26f, 1f);
                _resultBodyText.text =
                    "曹魏军团突破剑阁关隘防线，蜀汉战败！\n\n" +
                    "建议返回军备界面强化军队攻防生命、调整出战大将克制阵容后再战。";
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
                _resourceText.text = $"木材: {s.wood}    铁矿: {s.iron}    金币: {s.gold}";

            if (_difficultyBadgeText != null)
            {
                string dn = s.difficulty == DifficultyLevel.Low ? "低 (标准)"
                    : (s.difficulty == DifficultyLevel.Medium ? "中 (进阶)" : "高 (传奇)");
                _difficultyBadgeText.text = $"难度：{dn}";
            }

            if (BattleManager.Instance != null)
            {
                if (_speedBtnText != null)
                    _speedBtnText.text = $"{BattleManager.Instance.BattleSpeedMultiplier:0}x 倍速";
                if (_pauseBtnText != null)
                    _pauseBtnText.text = BattleManager.Instance.IsPaused ? "继续" : "暂停";
            }
        }

        private void RefreshPrepScreen()
        {
            var prog = PlayerProgressionManager.Instance;
            if (prog == null || PrepScreenPanel == null) return;

            prog.GetAttackUpgradeCost(out int aw, out int ai);
            _atkUpgradeInfoText.text = $"全军攻击 Lv.{prog.State.attackUpgradeLevel} (+{prog.State.attackUpgradeLevel * 8}%)\n消耗: 木材 {aw} / 铁 {ai}";

            prog.GetDefenseUpgradeCost(out int dw, out int di);
            _defUpgradeInfoText.text = $"全军防御 Lv.{prog.State.defenseUpgradeLevel} (+{prog.State.defenseUpgradeLevel * 8}%)\n消耗: 木材 {dw} / 铁 {di}";

            prog.GetHealthUpgradeCost(out int hw, out int hi);
            _hpUpgradeInfoText.text = $"全军生命 Lv.{prog.State.healthUpgradeLevel} (+{prog.State.healthUpgradeLevel * 10}%)\n消耗: 木材 {hw} / 铁 {hi}";

            int armyGold = prog.GetExpandArmyGoldCost();
            _armyExpandInfoText.text = $"驻防扩编 Lv.{prog.State.extraArmyCountLevel} (+{prog.State.extraArmyCountLevel * 2}队)\n消耗: 金币 {armyGold}";

            foreach (var cw in _shuCardWidgets)
            {
                var def = GeneralDatabase.GetById(cw.generalId);
                bool unlocked = prog.IsGeneralUnlocked(cw.generalId);
                bool selected = prog.State.selectedShuGenerals.Contains(cw.generalId);

                cw.cardBg.color = selected ? ColCardSelected : ColInkBg;
                if (cw.cardOutline != null)
                    cw.cardOutline.effectColor = selected ? ColBrightGold : new Color(0.45f, 0.38f, 0.22f, 0.75f);

                if (!unlocked)
                {
                    cw.statusBadge.text = "未招募";
                    cw.statusBadge.color = ColMutedAsh;
                    cw.actionBtnLabel.text = $"招募 ({def.recruitGoldCost}金)";
                }
                else if (selected)
                {
                    cw.statusBadge.text = "★ 出战";
                    cw.statusBadge.color = ColBrightGold;
                    cw.actionBtnLabel.text = "下阵";
                }
                else
                {
                    cw.statusBadge.text = "待命";
                    cw.statusBadge.color = ColColdWhite;
                    cw.actionBtnLabel.text = "选为出战";
                }
            }

            var inspected = GeneralDatabase.GetById(_inspectedGeneralId) ?? GeneralDatabase.ShuGenerals[0];
            _selectedDetailText.text =
                $"【{inspected.displayName} · {inspected.courtesyTitle}】 (已选出战 {prog.State.selectedShuGenerals.Count}/3)\n" +
                $"主动技能【{inspected.activeSkillName}】(CD: 10秒) — 呐喊：「{inspected.battleCry}」 {inspected.activeSkillDesc}\n" +
                $"被动技能【{inspected.passiveSkillName}】 — {inspected.passiveSkillDesc}";
        }

        private void RefreshBattleHudStatic()
        {
            var prog = PlayerProgressionManager.Instance;
            var bm = BattleManager.Instance;
            if (prog == null) return;

            if (_autoCastBtnText != null)
                _autoCastBtnText.text = prog.State.autoCastShuSkills ? "自动技能：开" : "自动技能：关";

            if (bm == null) return;

            // Enemy Wei 3 generals
            for (int i = 0; i < 3; i++)
            {
                if (i < bm.ActiveWeiGenerals.Count)
                {
                    var wg = bm.ActiveWeiGenerals[i];
                    _weiGeneralPortraits[i].gameObject.SetActive(true);
                    _weiGeneralPortraits[i].sprite = LoadPortraitSprite(wg.portraitResource);
                    _weiGeneralNames[i].text = wg.displayName;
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
                    slot.nameText.text = sg.displayName;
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
                string gateStr = bm.CityGate.IsBreached
                    ? "城门已破 (死守剑阁!)"
                    : $"中路城门 {(int)bm.CityGate.CurrentHp}/{(int)bm.CityGate.MaxHp}";
                _gateAndWaveStatusText.text = $"第 {Mathf.Max(1, bm.CurrentWave)}/{bm.TotalWaves} 波曹军   |   {gateStr}";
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
                    slot.skillAndCdText.text = "已阵亡";
                    continue;
                }

                float cd = unit.ActiveSkillCooldownRemaining;
                if (cd > 0.05f)
                {
                    slot.cooldownOverlay.gameObject.SetActive(true);
                    slot.skillAndCdText.text = $"{unit.GeneralDef.activeSkillName}\n冷却: {cd:0.0}秒";
                }
                else
                {
                    slot.cooldownOverlay.gameObject.SetActive(false);
                    slot.skillAndCdText.text = $"{unit.GeneralDef.activeSkillName}\n★ 点击释放";
                }
            }
        }

        private void RefreshSettingsUI()
        {
            var prog = PlayerProgressionManager.Instance;
            if (prog == null || SettingsModalPanel == null) return;
            var s = prog.State;

            for (int i = 0; i < 3; i++)
            {
                bool active = (int)s.difficulty == i;
                if (_diffButtons[i] != null)
                    _diffButtons[i].GetComponent<Image>().color = active ? ColCrimsonSeal : ColCardSlate;
            }

            CombatRules.GetDifficultyMultipliers(s.difficulty, out float atkM, out float defM, out float lootM);
            if (_diffRuleDescText != null)
            {
                _diffRuleDescText.text =
                    $"当前修正：进攻曹军数值 {Mathf.RoundToInt(atkM * 100)}%  |  守城蜀军数值 {Mathf.RoundToInt(defM * 100)}%  |  战利品掉落 {lootM:0.0}x";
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
