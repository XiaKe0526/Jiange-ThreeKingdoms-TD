/* ============================================================================
 * 剑阁风云：三国战略塔防 — Browser Web Edition (GitHub Pages Ready)
 * Full Parity with Unity 6:
 *  - Upgrade Max Levels (ATK/DEF/HP Lv.10, Garrison Lv.6) -> Bold Red (MAX) + Gray Disabled Button
 *  - Top 3 General Slots default EMPTY -> Drag up OR click slot + general;
 *    Clash Royale bright yellow glowing border + left-right wiggle; Drag Slot 1 <-> Slot 3 auto-swaps!
 *  - Per-level top-right RED "推荐" (REC) high win-rate badge on General cards
 *  - Pre-battle Difficulty selection (locked in battle); 5 Consecutive Defeats lower-difficulty prompt
 *  - Level 1 start with Level 2 & 3 lock UI; Q / W / E hotkeys; Auto-Skill on far right
 *  - Distinct Victory BGM (uplifting triumph) + Bright Yellow Animated Dialog vs
 *    Defeat BGM (low somber elegy) + Blood-Red "败北" Animated Dialog
 *  - 《三国志·战略版》 random enemy wave intel + real-time [1-4] counter squad deployment
 * ============================================================================ */

(() => {
  "use strict";

  const SAVE_KEY = "JiangeTD_WebSave_v6";
  const MAX_STAT_LV = 10;
  const MAX_ARMY_LV = 6;

  // --------------------------------------------------------------------------
  // 1. I18N STRINGS
  // --------------------------------------------------------------------------
  const I18N = {
    zh: {
      title: "剑阁风云：三国战略塔防",
      subtitle: "免 Unity / 浏览器直玩战略版",
      launch3d: "🎮 启动 Unity 3D 版",
      weiForce: "魏军",
      shuForce: "蜀军",
      cityGate: "剑阁城门",
      intelTag: "军情速报",
      weiCutin: "曹魏大将 · 攻方绝技",
      shuCutin: "蜀汉守将 · 守方绝技",
      grain: "军粮",
      unitCav: "骑兵",
      unitShd: "盾兵",
      unitArc: "弓兵",
      unitSpr: "枪兵",
      beatsShield: "克盾",
      beatsArcher: "克弓",
      beatsSpear: "克枪",
      beatsCav: "克骑",
      autoOff: "⚡ 自动技能: 关",
      autoOn: "⚡ 自动技能: 开",
      escQuit: "⎋ 撤军 (ESC)",
      prepTitle: "剑阁备战大营 · 排兵布阵",
      counterRule: "兵种克制：🔱枪兵 > 🐎骑兵 > 🛡️盾兵 > 🏹弓兵 > 🔱枪兵 ｜ 全战斗兵种 > 🪵攻城器械 > 🏰剑阁城门",
      wood: "木材",
      iron: "铁矿",
      gold: "金币",
      selectLevel: "1. 选择关卡（通关解锁下一关）",
      selectDiff: "2. 战前难度（开战后锁定不可更改）",
      armyUpgrade: "3. 蜀军军备强化",
      upgAtk: "全军攻击",
      upgDef: "全军防御",
      upgHp: "全军生命",
      upgArmy: "驻防扩编",
      maxLabel: "已达最高等级",
      maxBtn: "已满级 (MAX)",
      selectGenerals: "4. 点将出征（拖动大将上阵/左右互换，或点 '+' 槽位选择 · Q / W / E）",
      prepHint: "提示：拖动武将到上方槽位可上阵或左右换位（黄框摇晃效果）；右上角红色「推荐」为本关高胜率名将！",
      deployWarn: "⚠️ 请先将至少 1 位武将拖入上方槽位，或点击上方 '+' 槽位再选下方武将上阵！",
      startBattle: "⚔️ 开启剑阁攻防战",
      backPrep: "返回备战大营",
      nextBattle: "继续出征",
      quitTitle: "确认退出当前战局？",
      quitDesc: "当前战斗已暂停。退出将返回备战大营并重置本场进度。",
      quitNo: "取消 / No",
      quitYes: "确认退出 / Yes",
      settingsTitle: "游戏设置",
      bgmVol: "背景音乐音量",
      sfxVol: "战斗音效音量",
      voiceVol: "武将配音音量",
      settingsDiff: "难度设置",
      resetSave: "重置存档（恢复第 1 关）",
      close: "关闭",
      diffLow: "低难度",
      diffMed: "中难度",
      diffHigh: "高难度",
      diffDescLow: "标准演武：敌军 生命 100% · 攻击 100% · 移速 100% ｜ 战利品 1.0x",
      diffDescMed: "精锐曹军：敌军 生命 130% · 攻击 125% · 移速 118% ｜ 战利品 1.4x",
      diffDescHigh: "铁血死战：敌军 生命 165% · 攻击 150% · 移速 135% ｜ 战利品 1.9x",
      diffLockedInBattle: "🔒 战斗进行中已锁定难度，退出当前战局后方可在战前调整。",
      diffUnlockedNote: "开战前可自由切换，进入战场后将自动锁定。",
      lockedLevelMsg: (lv) => `🔒 请先通关第 ${lv - 1} 关以解锁第 ${lv} 关！`,
      waveIntel: (w, total, enemyName, counterName) =>
        `第 ${w}/${total} 波：魏军【${enemyName}】主力出营！建议派遣【${counterName}】克制迎击！`,
      gateBreached: "💥 剑阁城门已破！魏军全线总攻，死守剑阁关隘！",
      counterPop: "克制！",
      victoryBadge: "★ 剑阁大捷 ★",
      victoryTitle: (lv) => `大 获 全 胜 · 第 ${lv} 关告捷！`,
      victoryUnlock: (next) => ` 🔓 已解锁第 ${next} 关！`,
      defeatBadge: "剑阁失守",
      defeatTitle: "败  北",
      defeatDesc: (streak) => `曹军突破了剑阁防线！（连续战败：${streak} 场）建议强化军备、上阵右上角红色「推荐」名将，并按 1-4 派遣克制兵种！`,
      notEnoughGold: "金币不足，通关战局可获得丰厚赏金！",
      recTag: "推荐",
      slotEmpty: (i) => `出战位 ${i + 1} (空)`,
      slotEmptySub: "拖入大将 或 点 '+' 选择",
      slotEditingSub: "请点击下方大将上阵！",
      slotDragSub: "可左右拖动互换位置 / 再点清空",
    },
    en: {
      title: "Jiange: Three Kingdoms TD",
      subtitle: "Playable Browser Edition (No Unity Needed)",
      launch3d: "🎮 Launch Unity 3D WebGL",
      weiForce: "Wei",
      shuForce: "Shu",
      cityGate: "City Gate",
      intelTag: "WAVE INTEL",
      weiCutin: "Cao Wei General · Attacker Skill",
      shuCutin: "Shu Han General · Defender Skill",
      grain: "Grain",
      unitCav: "Cavalry",
      unitShd: "Shield",
      unitArc: "Archer",
      unitSpr: "Spearman",
      beatsShield: "> Shield",
      beatsArcher: "> Archer",
      beatsSpear: "> Spear",
      beatsCav: "> Cav",
      autoOff: "⚡ Auto-Skill: OFF",
      autoOn: "⚡ Auto-Skill: ON",
      escQuit: "⎋ Retreat (ESC)",
      prepTitle: "Jiange War Camp · Battle Preparation",
      counterRule: "Counters: 🔱Spear > 🐎Cav > 🛡️Shield > 🏹Archer > 🔱Spear | All > 🪵Siege Ram > 🏰City Gate",
      wood: "Wood",
      iron: "Iron",
      gold: "Gold",
      selectLevel: "1. Select Stage (Clear to Unlock Next)",
      selectDiff: "2. Pre-Battle Difficulty (Locked in Battle)",
      armyUpgrade: "3. Shu Army Upgrades",
      upgAtk: "Army ATK",
      upgDef: "Army DEF",
      upgHp: "Army HP",
      upgArmy: "Army Size",
      maxLabel: "Max Level Reached",
      maxBtn: "MAX",
      selectGenerals: "4. Deploy 3 Generals (Drag to Deploy/Swap or Click '+' · Q / W / E)",
      prepHint: "Tip: Drag generals into top slots or drag between slots to swap! Red [REC] marks top win-rate heroes for this stage.",
      deployWarn: "⚠️ Drag or click at least 1 General into the 3 top slots before starting battle!",
      startBattle: "⚔️ Start Jiange Battle",
      backPrep: "Return to Camp",
      nextBattle: "Next Battle",
      quitTitle: "Retreat from Battle?",
      quitDesc: "Battle is paused. Exiting returns to the Prep Camp and resets current wave progress.",
      quitNo: "Cancel / No",
      quitYes: "Confirm Quit / Yes",
      settingsTitle: "Settings",
      bgmVol: "BGM Volume",
      sfxVol: "SFX Volume",
      voiceVol: "Voice Volume",
      settingsDiff: "Difficulty",
      resetSave: "Reset Save (Back to Level 1)",
      close: "Close",
      diffLow: "Low",
      diffMed: "Medium",
      diffHigh: "High",
      diffDescLow: "Standard: Enemy HP 100% · ATK 100% · Speed 100% | Loot 1.0x",
      diffDescMed: "Elite Wei: Enemy HP 130% · ATK 125% · Speed 118% | Loot 1.4x",
      diffDescHigh: "Brutal Siege: Enemy HP 165% · ATK 150% · Speed 135% | Loot 1.9x",
      diffLockedInBattle: "🔒 Difficulty is locked during battle. Return to Prep Camp to change it.",
      diffUnlockedNote: "Adjustable before battle; automatically locks once battle begins.",
      lockedLevelMsg: (lv) => `🔒 Clear Level ${lv - 1} first to unlock Level ${lv}!`,
      waveIntel: (w, total, enemyName, counterName) =>
        `Wave ${w}/${total}: Wei [${enemyName}] Vanguard! Deploy [${counterName}] to Counter!`,
      gateBreached: "💥 CITY GATE SHATTERED! Hold the Jiange Pass Exit!",
      counterPop: "Counter!",
      victoryBadge: "★ VICTORY ★",
      victoryTitle: (lv) => `VICTORY · LEVEL ${lv} CLEARED!`,
      victoryUnlock: (next) => ` 🔓 Level ${next} Unlocked!`,
      defeatBadge: "JIANGE FALLEN",
      defeatTitle: "DEFEAT",
      defeatDesc: (streak) => `Cao Wei breached Jiange Pass! (Consecutive Defeats: ${streak}) Upgrade your army, deploy red [REC] heroes & counter waves!`,
      notEnoughGold: "Not enough Gold! Win battles to earn more loot.",
      recTag: "REC",
      slotEmpty: (i) => `Slot ${i + 1} (Empty)`,
      slotEmptySub: "Drag here or click '+'",
      slotEditingSub: "Pick a General below!",
      slotDragSub: "Drag left/right to swap · Click to clear",
    },
  };

  // --------------------------------------------------------------------------
  // 2. UNIT & GENERAL DATABASE (SYNCED WITH UNITY GameEnumsAndData.cs)
  // --------------------------------------------------------------------------
  const UNIT_STATS = {
    Cavalry:  { zh: "骑兵", en: "Cavalry",  hp: 100,  atk: 24, def: 8,  speed: 108, range: 30,  gateDmg: 90,   colorWei: "#4e89ff", colorShu: "#34c97a", icon: "🐎" },
    Shield:   { zh: "盾兵", en: "Shield",   hp: 200,  atk: 16, def: 18, speed: 60,  range: 26,  gateDmg: 75,   colorWei: "#3b66c4", colorShu: "#269e63", icon: "🛡️" },
    Archer:   { zh: "弓兵", en: "Archer",   hp: 80,   atk: 22, def: 5,  speed: 68,  range: 195, gateDmg: 45,   colorWei: "#6fa6ff", colorShu: "#5be097", icon: "🏹" },
    Spearman: { zh: "枪兵", en: "Spearman", hp: 150,  atk: 21, def: 11, speed: 70,  range: 34,  gateDmg: 80,   colorWei: "#4577de", colorShu: "#2eb56e", icon: "🔱" },
    SiegeRam: { zh: "攻城车", en: "SiegeRam", hp: 4500, atk: 10, def: 15, speed: 46,  range: 42,  gateDmg: 2000, colorWei: "#996534", colorShu: "#996534", icon: "🪵" },
    General:  { zh: "大将", en: "General",  hp: 2000, atk: 68, def: 26, speed: 84,  range: 48,  gateDmg: 220,  colorWei: "#79a8ff", colorShu: "#f7c852", icon: "👑" },
  };

  const SHU_GENERALS = [
    { id: "shu_guanyu",     zh: "关羽",   en: "Guan Yu",     portrait: "assets/portraits/shu_01_guanyu.jpg",     voice: "assets/audio/voice/vo_shu_guanyu.mp3",     sfx: "assets/audio/sfx_skill_guanyu.mp3",     skillZh: "过关斩将", skillEn: "Slay Through Gates", cryZh: "过关斩将！",             cryEn: "Slay Through Five Gates!", passiveZh: "全军攻击 +10%", passiveEn: "All ATK +10%",       pattern: "blade",   color: "#2ef285", cost: 0,   passive: { type: "atk", val: 0.10 } },
    { id: "shu_zhangfei",   zh: "张飞",   en: "Zhang Fei",   portrait: "assets/portraits/shu_02_zhangfei.jpg",   voice: "assets/audio/voice/vo_shu_zhangfei.mp3",   sfx: "assets/audio/sfx_skill_zhangfei.mp3",   skillZh: "当阳喝断", skillEn: "Roar of Dangyang",   cryZh: "当阳喝断！",             cryEn: "Thunder Roar at Dangyang!", passiveZh: "敌军防御 -5%",  passiveEn: "Enemy DEF -5%",      pattern: "roar",    color: "#ffc43b", cost: 0,   passive: { type: "edef", val: 0.05 } },
    { id: "shu_zhaoyun",    zh: "赵云",   en: "Zhao Yun",    portrait: "assets/portraits/shu_03_zhaoyun.jpg",    voice: "assets/audio/voice/vo_shu_zhaoyun.mp3",    sfx: "assets/audio/sfx_skill_zhaoyun.mp3",    skillZh: "七进七出", skillEn: "Seven-In Seven-Out", cryZh: "七进七出！",             cryEn: "Seven Charges Unbroken!",   passiveZh: "枪骑攻速 +10%", passiveEn: "Spear/Cav SPD +10%", pattern: "spear",   color: "#b8ebff", cost: 0,   passive: { type: "aspd", val: 0.10 } },
    { id: "shu_zhugeliang", zh: "诸葛亮", en: "Zhuge Liang", portrait: "assets/portraits/shu_04_zhugeliang.jpg", voice: "assets/audio/voice/vo_shu_zhugeliang.mp3", sfx: "assets/audio/sfx_skill_zhugeliang.mp3", skillZh: "火烧赤壁", skillEn: "Fire of Red Cliffs", cryZh: "火烧赤壁！",             cryEn: "Inferno of Red Cliffs!",    passiveZh: "全军减伤 10%",  passiveEn: "Damage Taken -10%",  pattern: "fire",    color: "#ff5c1a", cost: 0,   passive: { type: "dr", val: 0.10 } },
    { id: "shu_machao",     zh: "马超",   en: "Ma Chao",     portrait: "assets/portraits/shu_05_machao.jpg",     voice: "assets/audio/voice/vo_shu_machao.mp3",     sfx: "assets/audio/sfx_skill_generic.mp3",    skillZh: "铁骑驱驰", skillEn: "Xiliang Stampede",   cryZh: "西凉铁骑，杀！",         cryEn: "Xiliang Cavalry, Charge!",  passiveZh: "骑兵伤害 +12%", passiveEn: "Cavalry DMG +12%",   pattern: "spear",   color: "#dfd4ff", cost: 200, passive: { type: "cav", val: 0.12 } },
    { id: "shu_huangzhong", zh: "黄忠",   en: "Huang Zhong", portrait: "assets/portraits/shu_06_huangzhong.jpg", voice: "assets/audio/voice/vo_shu_huangzhong.mp3", sfx: "assets/audio/sfx_skill_generic.mp3",    skillZh: "百步穿杨", skillEn: "Deadeye Snipe",      cryZh: "百步穿杨！",             cryEn: "Never Misses a Shot!",      passiveZh: "弓兵攻程 +10%", passiveEn: "Archer ATK +10%",    pattern: "bow",     color: "#ffa02e", cost: 200, passive: { type: "arc", val: 0.10 } },
    { id: "shu_jiangwei",   zh: "姜维",   en: "Jiang Wei",   portrait: "assets/portraits/shu_07_jiangwei.jpg",   voice: "assets/audio/voice/vo_shu_jiangwei.mp3",   sfx: "assets/audio/sfx_skill_generic.mp3",    skillZh: "义胆雄心", skillEn: "Jiange Blade",       cryZh: "死守剑阁，寸土不让！",   cryEn: "Hold Jiange, Never Yield!", passiveZh: "全军攻防 +5%",  passiveEn: "All ATK/DEF +5%",    pattern: "blade",   color: "#52e5ad", cost: 250, passive: { type: "bal", val: 0.05 } },
    { id: "shu_weiyan",     zh: "魏延",   en: "Wei Yan",     portrait: "assets/portraits/shu_08_weiyan.jpg",     voice: "assets/audio/voice/vo_shu_weiyan.mp3",     sfx: "assets/audio/sfx_skill_generic.mp3",    skillZh: "奇兵绝道", skillEn: "Cliff Ambush",       cryZh: "奇兵绝道，斩！",         cryEn: "Ambush Strike!",            passiveZh: "高崖伏击 +12%", passiveEn: "Ambush DMG +12%",    pattern: "blade",   color: "#e63232", cost: 250, passive: { type: "atk", val: 0.08 } },
    { id: "shu_pangtong",   zh: "庞统",   en: "Pang Tong",   portrait: "assets/portraits/shu_09_pangtong.jpg",   voice: "assets/audio/voice/vo_shu_pangtong.mp3",   sfx: "assets/audio/sfx_skill_zhugeliang.mp3", skillZh: "连环火计", skillEn: "Chain Inferno",      cryZh: "铁索连环，俱焚！",       cryEn: "Iron Chains, Burn!",        passiveZh: "技能伤害 +12%", passiveEn: "Skill DMG +12%",     pattern: "fire",    color: "#f27426", cost: 300, passive: { type: "skill", val: 0.12 } },
    { id: "shu_fazheng",    zh: "法正",   en: "Fa Zheng",    portrait: "assets/portraits/shu_10_fazheng.jpg",    voice: "assets/audio/voice/vo_shu_fazheng.mp3",    sfx: "assets/audio/sfx_skill_generic.mp3",    skillZh: "以逸待劳", skillEn: "Patient Rally",      cryZh: "以逸待劳，固若金汤！",   cryEn: "Stand Firm, Rally!",        passiveZh: "全军生命 +10%", passiveEn: "All Max HP +10%",    pattern: "heal",    color: "#73f28c", cost: 300, passive: { type: "hp", val: 0.10 } },
  ];

  const WEI_GENERALS = [
    { id: "wei_caocao",     zh: "曹操",   en: "Cao Cao",     portrait: "assets/portraits/wei_01_caocao.jpg",     voice: "assets/audio/voice/vo_wei_caocao.mp3",     sfx: "assets/audio/sfx_skill_generic.mp3",  skillZh: "天下归心", skillEn: "Imperial Decree",   cryZh: "周公吐哺，天下归心！", cryEn: "All Under Heaven Yield!", pattern: "heal",  color: "#8c73ff" },
    { id: "wei_zhangliao",  zh: "张辽",   en: "Zhang Liao",  portrait: "assets/portraits/wei_02_zhangliao.jpg",  voice: "assets/audio/voice/vo_wei_zhangliao.mp3",  sfx: "assets/audio/sfx_skill_generic.mp3",  skillZh: "突袭逍遥", skillEn: "Xiaoyao Blitz",     cryZh: "张文远在此，突袭！",   cryEn: "Zhang Liao Strikes!",     pattern: "spear", color: "#52b8ff" },
    { id: "wei_simayi",     zh: "司马懿", en: "Sima Yi",     portrait: "assets/portraits/wei_03_simayi.jpg",     voice: "assets/audio/voice/vo_wei_simayi.mp3",     sfx: "assets/audio/sfx_skill_generic.mp3",  skillZh: "鹰视狼顾", skillEn: "Shadow Ambition",   cryZh: "鹰视狼顾，奇谋噬心！", cryEn: "The Tiger Watches!",      pattern: "fire",  color: "#9e40f2" },
    { id: "wei_xiahoudun",  zh: "夏侯惇", en: "Xiahou Dun",  portrait: "assets/portraits/wei_04_xiahoudun.jpg",  voice: "assets/audio/voice/vo_wei_xiahoudun.mp3",  sfx: "assets/audio/sfx_skill_generic.mp3",  skillZh: "拔矢啖睛", skillEn: "Crimson Wrath",     cryZh: "父精母血，拔矢啖睛！", cryEn: "Crimson Fury!",           pattern: "blade", color: "#eb333d" },
    { id: "wei_xuchu",      zh: "许褚",   en: "Xu Chu",      portrait: "assets/portraits/wei_05_xuchu.jpg",      voice: "assets/audio/voice/vo_wei_xuchu.mp3",      sfx: "assets/audio/sfx_skill_zhangfei.mp3", skillZh: "裸衣血战", skillEn: "Tiger Slam",        cryZh: "虎痴许仲康，裸衣血战！", cryEn: "Face the Tiger!",       pattern: "roar",  color: "#f28c26" },
    { id: "wei_dianwei",    zh: "典韦",   en: "Dian Wei",    portrait: "assets/portraits/wei_06_dianwei.jpg",    voice: "assets/audio/voice/vo_wei_dianwei.mp3",    sfx: "assets/audio/sfx_skill_generic.mp3",  skillZh: "古之恶来", skillEn: "Twin Halberds",     cryZh: "古之恶来，谁敢近前！", cryEn: "None Shall Pass!",        pattern: "blade", color: "#d9592e" },
    { id: "wei_xiahouyuan", zh: "夏侯渊", en: "Xiahou Yuan", portrait: "assets/portraits/wei_07_xiahouyuan.jpg", voice: "assets/audio/voice/vo_wei_xiahouyuan.mp3", sfx: "assets/audio/sfx_skill_generic.mp3",  skillZh: "虎步关右", skillEn: "Gale Arrow Rain",   cryZh: "虎步关右，神速破敌！", cryEn: "Swift as Lightning!",     pattern: "bow",   color: "#66d9ff" },
    { id: "wei_xuhuang",    zh: "徐晃",   en: "Xu Huang",    portrait: "assets/portraits/wei_08_xuhuang.jpg",    voice: "assets/audio/voice/vo_wei_xuhuang.mp3",    sfx: "assets/audio/sfx_skill_guanyu.mp3",   skillZh: "长驱直入", skillEn: "Great Axe Cleave",  cryZh: "长驱直入，破营拔寨！", cryEn: "Break Their Ranks!",      pattern: "blade", color: "#e0b852" },
    { id: "wei_zhanghe",    zh: "张郃",   en: "Zhang He",    portrait: "assets/portraits/wei_09_zhanghe.jpg",    voice: "assets/audio/voice/vo_wei_zhanghe.mp3",    sfx: "assets/audio/sfx_skill_generic.mp3",  skillZh: "巧变善阵", skillEn: "Tactical Shift",    cryZh: "巧变善阵，兵贵神速！", cryEn: "Adapt and Overwhelm!",    pattern: "heal",  color: "#61a6fa" },
    { id: "wei_guojia",     zh: "郭嘉",   en: "Guo Jia",     portrait: "assets/portraits/wei_10_guojia.jpg",     voice: "assets/audio/voice/vo_wei_guojia.mp3",     sfx: "assets/audio/sfx_skill_generic.mp3",  skillZh: "十胜十败", skillEn: "Ten Victories",     cryZh: "十胜十败，算无遗策！", cryEn: "Victory Foreseen!",       pattern: "heal",  color: "#85e0ff" },
  ];

  const LEVEL_RECOMMENDED_GENERALS = {
    1: ["shu_guanyu", "shu_zhangfei", "shu_zhugeliang"],
    2: ["shu_zhaoyun", "shu_zhugeliang", "shu_huangzhong"],
    3: ["shu_huangzhong", "shu_jiangwei", "shu_fazheng", "shu_zhugeliang"],
  };

  function isRecommendedForLevel(genId, level) {
    return (LEVEL_RECOMMENDED_GENERALS[level] || LEVEL_RECOMMENDED_GENERALS[1]).includes(genId);
  }

  const LEVEL_CONFIGS = {
    1: { waves: 3, hpMult: 1.00, atkMult: 1.00, spdMult: 1.00, lootMult: 1.00 },
    2: { waves: 4, hpMult: 1.15, atkMult: 1.18, spdMult: 1.15, lootMult: 1.45 },
    3: { waves: 5, hpMult: 1.35, atkMult: 1.38, spdMult: 1.28, lootMult: 2.00 },
  };

  const DIFF_CONFIGS = {
    0: { hpMult: 1.00, atkMult: 1.00, spdMult: 1.00, lootMult: 1.0 },
    1: { hpMult: 1.30, atkMult: 1.25, spdMult: 1.18, lootMult: 1.4 },
    2: { hpMult: 1.65, atkMult: 1.50, spdMult: 1.35, lootMult: 1.9 },
  };

  function getCounterMultiplier(atkType, defType) {
    if (defType === "SiegeRam" && atkType !== "SiegeRam") return 1.45;
    if (atkType === "SiegeRam" && defType !== "SiegeRam") return 0.65;
    if (atkType === "Cavalry" && defType === "Shield") return 1.50;
    if (atkType === "Shield" && defType === "Archer") return 1.50;
    if (atkType === "Archer" && defType === "Spearman") return 1.50;
    if (atkType === "Spearman" && defType === "Cavalry") return 1.50;
    if (atkType === "Shield" && defType === "Cavalry") return 0.68;
    if (atkType === "Archer" && defType === "Shield") return 0.68;
    if (atkType === "Spearman" && defType === "Archer") return 0.68;
    if (atkType === "Cavalry" && defType === "Spearman") return 0.68;
    return 1.0;
  }

  function getCounterUnit(enemyType) {
    switch (enemyType) {
      case "Cavalry": return "Spearman";
      case "Shield": return "Cavalry";
      case "Archer": return "Shield";
      case "Spearman": return "Archer";
      default: return "Cavalry";
    }
  }

  // --------------------------------------------------------------------------
  // 3. PERSISTENT PLAYER STATE (Default: Level 1, 3 EMPTY Top General Slots!)
  // --------------------------------------------------------------------------
  function defaultSave() {
    return {
      lang: "zh",
      currentLevel: 1,
      maxUnlockedLevel: 1,
      difficulty: 0,
      consecutiveDefeats: 0,
      wood: 1500,
      iron: 1500,
      gold: 2500,
      atkLv: 0,
      defLv: 0,
      hpLv: 0,
      armyLv: 0,
      unlockedGenerals: ["shu_guanyu", "shu_zhangfei", "shu_zhaoyun", "shu_zhugeliang"],
      selectedGenerals: ["", "", ""], // All 3 top slots default EMPTY!
      autoSkill: false,
      bgmVol: 0.65,
      sfxVol: 0.85,
      voiceVol: 1.0,
    };
  }

  function loadSave() {
    try {
      const raw = localStorage.getItem(SAVE_KEY);
      if (!raw) return defaultSave();
      const parsed = Object.assign(defaultSave(), JSON.parse(raw));
      parsed.maxUnlockedLevel = Math.max(1, Math.min(3, parsed.maxUnlockedLevel || 1));
      parsed.currentLevel = Math.max(1, Math.min(parsed.maxUnlockedLevel, parsed.currentLevel || 1));
      if (!Array.isArray(parsed.selectedGenerals) || parsed.selectedGenerals.length !== 3) {
        parsed.selectedGenerals = ["", "", ""];
      }
      return parsed;
    } catch {
      return defaultSave();
    }
  }

  let save = loadSave();
  let editingSlotIndex = -1;

  function persistSave() {
    try { localStorage.setItem(SAVE_KEY, JSON.stringify(save)); } catch {}
  }

  function getDeployedCount() {
    return save.selectedGenerals.filter((id) => !!id).length;
  }

  function assignGeneralToSlot(slotIdx, genId) {
    if (slotIdx < 0 || slotIdx >= 3) return;
    if (!save.unlockedGenerals.includes(genId)) return;
    const prevIdx = save.selectedGenerals.indexOf(genId);
    if (prevIdx >= 0 && prevIdx !== slotIdx) {
      save.selectedGenerals[prevIdx] = save.selectedGenerals[slotIdx];
    }
    save.selectedGenerals[slotIdx] = genId;
    persistSave();
  }

  function swapSlots(slotA, slotB) {
    if (slotA < 0 || slotA >= 3 || slotB < 0 || slotB >= 3 || slotA === slotB) return;
    const tmp = save.selectedGenerals[slotA];
    save.selectedGenerals[slotA] = save.selectedGenerals[slotB];
    save.selectedGenerals[slotB] = tmp;
    persistSave();
  }

  // --------------------------------------------------------------------------
  // 4. AUDIO MANAGER (War / Climax / Victory Triumph / Defeat Elegy BGM + Voices)
  // --------------------------------------------------------------------------
  const AudioSys = {
    bgms: {},
    activeBgm: null,
    duckTimer: 0,
    lastSfxTime: {},
    init() {
      if (this.bgms.war) return;
      const map = {
        war: "assets/audio/bgm_jiange_war.mp3",
        climax: "assets/audio/bgm_jiange_climax.mp3",
        victory: "assets/audio/bgm_victory_triumph.mp3",
        defeat: "assets/audio/bgm_defeat_elegy.mp3",
      };
      Object.entries(map).forEach(([k, src]) => {
        const a = new Audio(src);
        a.loop = true;
        this.bgms[k] = a;
      });
      this.applyVolumes();
    },
    playBgm(mode = "war") {
      this.init();
      Object.entries(this.bgms).forEach(([k, a]) => {
        if (k !== mode && !a.paused) { a.pause(); a.currentTime = 0; }
      });
      this.activeBgm = this.bgms[mode] || this.bgms.war;
      this.applyVolumes();
      this.activeBgm.play().catch(() => {});
    },
    stopBgm() {
      Object.values(this.bgms).forEach((a) => { a.pause(); a.currentTime = 0; });
      this.activeBgm = null;
    },
    applyVolumes() {
      const duck = this.duckTimer > 0 ? 0.35 : 1.0;
      if (this.activeBgm) this.activeBgm.volume = Math.max(0, Math.min(1, save.bgmVol * duck));
    },
    playSfx(src, minGapMs = 70, gain = 1.0) {
      if (save.sfxVol <= 0.01) return;
      const now = performance.now();
      if (this.lastSfxTime[src] && now - this.lastSfxTime[src] < minGapMs) return;
      this.lastSfxTime[src] = now;
      const a = new Audio(src);
      a.volume = Math.max(0, Math.min(1, save.sfxVol * gain));
      a.play().catch(() => {});
    },
    playVoice(src) {
      if (save.voiceVol <= 0.01 || !src) return;
      this.duckTimer = 2.6;
      this.applyVolumes();
      const a = new Audio(src);
      a.volume = Math.max(0, Math.min(1, save.voiceVol));
      a.play().catch(() => {});
    },
    tick(dt) {
      if (this.duckTimer > 0) {
        this.duckTimer = Math.max(0, this.duckTimer - dt);
        this.applyVolumes();
      }
    },
  };

  // --------------------------------------------------------------------------
  // 5. WORLD GEOMETRY
  // --------------------------------------------------------------------------
  const WORLD_W = 1280;
  const WORLD_H = 680;
  const GATE_X = 650;
  const WEI_CAMP_X = 95;
  const EXIT_X = 1215;

  function roadY(x) {
    const t = (x - WEI_CAMP_X) / (EXIT_X - WEI_CAMP_X);
    if (Math.abs(x - GATE_X) < 70) {
      const blend = Math.abs(x - GATE_X) / 70;
      const wave = Math.sin(t * Math.PI * 2.5) * 85;
      return WORLD_H * 0.50 + wave * blend * blend;
    }
    return WORLD_H * 0.50 + Math.sin(t * Math.PI * 2.5) * 85;
  }

  const CLIFF_SLOTS = [
    { x: 280, y: 185 }, { x: 420, y: 530 }, { x: 525, y: 175 },
    { x: 645, y: 215 }, { x: 645, y: 470 },
    { x: 810, y: 185 }, { x: 930, y: 520 }, { x: 1055, y: 195 },
  ];

  const TREES = [
    { x: 75, y: 110, r: 26 }, { x: 180, y: 95, r: 28 }, { x: 350, y: 92, r: 30 },
    { x: 520, y: 88, r: 24 }, { x: 760, y: 95, r: 29 }, { x: 960, y: 98, r: 27 },
    { x: 1165, y: 105, r: 31 }, { x: 95, y: 585, r: 28 }, { x: 245, y: 590, r: 25 },
    { x: 515, y: 595, r: 27 }, { x: 760, y: 595, r: 26 }, { x: 1060, y: 588, r: 30 },
  ];

  const ROCKS = [
    { x: 245, y: 245, w: 34, h: 20 }, { x: 465, y: 235, w: 30, h: 18 },
    { x: 340, y: 455, w: 36, h: 22 }, { x: 865, y: 255, w: 32, h: 19 },
    { x: 990, y: 450, w: 38, h: 22 }, { x: 1140, y: 270, w: 28, h: 18 },
  ];

  const DECOR_RELICS = [
    { x: 220, y: 310, kind: "flag" }, { x: 380, y: 440, kind: "armor" },
    { x: 540, y: 285, kind: "armor" }, { x: 565, y: 410, kind: "flag" },
    { x: 780, y: 305, kind: "flag" }, { x: 910, y: 435, kind: "armor" },
  ];

  // --------------------------------------------------------------------------
  // 6. BATTLE ENGINE STATE
  // --------------------------------------------------------------------------
  let battle = {
    active: false,
    paused: false,
    over: false,
    level: 1,
    difficulty: 0,
    gateHp: 20000,
    gateMaxHp: 20000,
    gateBreached: false,
    shakeTimer: 0,
    grain: 120,
    maxGrain: 300,
    waveIndex: 0,
    totalWaves: 3,
    waveTimer: 1.5,
    spawnQueue: [],
    waveMainTroop: "Cavalry",
    recommendedCounter: "Spearman",
    lastWaveTroop: null,
    units: [],
    projectiles: [],
    particles: [],
    floats: [],
    skillCds: [0, 0, 0],
    shuRoster: [],
    nextUnitId: 1,
    cutinTimers: { wei: 0, shu: 0 },
    cutinPatterns: { wei: "blade", shu: "blade" },
    cutinColors: { wei: "#75b1ff", shu: "#f5cf6e" },
    elapsed: 0,
    dustTimer: 0,
    totalSpawnedWavesDone: false,
  };

  function getShuPassiveBonuses() {
    const b = { atk: 0, hp: 0, def: 0, edef: 0, aspd: 0, dr: 0, cav: 0, arc: 0, skill: 0 };
    for (const g of battle.shuRoster) {
      if (!g || !g.passive) continue;
      if (g.passive.type === "bal") { b.atk += g.passive.val; b.def += g.passive.val; }
      else b[g.passive.type] = (b[g.passive.type] || 0) + g.passive.val;
    }
    b.atk += save.atkLv * 0.08;
    b.def += save.defLv * 0.08;
    b.hp += save.hpLv * 0.10;
    return b;
  }

  function spawnUnit(faction, type, x, y, opts = {}) {
    const base = UNIT_STATS[type];
    const lvCfg = LEVEL_CONFIGS[battle.level] || LEVEL_CONFIGS[1];
    const dfCfg = DIFF_CONFIGS[battle.difficulty] || DIFF_CONFIGS[0];
    const pass = getShuPassiveBonuses();

    let hp = base.hp;
    let atk = base.atk;
    let def = base.def;
    let speed = base.speed;
    let range = base.range;

    if (faction === "Wei") {
      hp *= lvCfg.hpMult * dfCfg.hpMult;
      atk *= lvCfg.atkMult * dfCfg.atkMult;
      speed *= lvCfg.spdMult * dfCfg.spdMult;
      def *= Math.max(0.5, 1 - pass.edef);
    } else {
      hp *= 1 + pass.hp;
      atk *= 1 + pass.atk + (type === "Cavalry" ? pass.cav : 0) + (type === "Archer" ? pass.arc : 0);
      def *= 1 + pass.def;
      if (opts.onCliff) range = Math.max(range, type === "General" ? 270 : 245);
    }

    const u = {
      id: battle.nextUnitId++,
      faction,
      type,
      x,
      y,
      hp,
      maxHp: hp,
      atk,
      def,
      speed,
      range,
      atkCd: Math.random() * 0.4,
      atkInterval: (type === "SiegeRam" ? 1.75 : type === "Archer" ? 1.15 : 0.95) * (faction === "Shu" && (type === "Spearman" || type === "Cavalry") ? (1 - pass.aspd) : 1),
      onCliff: !!opts.onCliff,
      mobile: !!opts.mobile,
      generalDef: opts.generalDef || null,
      skillTimer: opts.generalDef ? 6.5 + Math.random() * 4.0 : 999,
      stunTimer: 0,
      burnTimer: 0,
      hitFlash: 0,
      radius: type === "SiegeRam" ? 24 : type === "General" ? 18 : type === "Cavalry" ? 13 : 11,
      laneOffset: (Math.random() - 0.5) * 34,
    };
    battle.units.push(u);
    return u;
  }

  function startBattle() {
    if (getDeployedCount() === 0) {
      AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
      const hint = document.getElementById("prep-hint");
      hint.textContent = I18N[save.lang].deployWarn;
      hint.classList.add("warn");
      document.querySelectorAll(".deploy-slot-card").forEach((el) => {
        el.classList.add("warn-pulse");
        setTimeout(() => el.classList.remove("warn-pulse"), 850);
      });
      return;
    }

    const lvCfg = LEVEL_CONFIGS[save.currentLevel] || LEVEL_CONFIGS[1];
    const activeRoster = save.selectedGenerals.map((id) => (id ? SHU_GENERALS.find((g) => g.id === id) : null));
    battle = {
      active: true,
      paused: false,
      over: false,
      level: save.currentLevel,
      difficulty: save.difficulty, // LOCKED once battle starts!
      gateHp: 20000,
      gateMaxHp: 20000,
      gateBreached: false,
      shakeTimer: 0,
      grain: 120,
      maxGrain: 300,
      waveIndex: 0,
      totalWaves: lvCfg.waves,
      waveTimer: 1.0,
      spawnQueue: [],
      waveMainTroop: "Cavalry",
      recommendedCounter: "Spearman",
      lastWaveTroop: null,
      units: [],
      projectiles: [],
      particles: [],
      floats: [],
      skillCds: [0, 0, 0],
      shuRoster: activeRoster,
      nextUnitId: 1,
      cutinTimers: { wei: 0, shu: 0 },
      cutinPatterns: { wei: "blade", shu: "blade" },
      cutinColors: { wei: "#75b1ff", shu: "#f5cf6e" },
      elapsed: 0,
      dustTimer: 0,
      totalSpawnedWavesDone: false,
    };

    const heroSpots = [
      { x: 525, y: 175, onCliff: true },
      { x: GATE_X - 4, y: 222, onCliff: true },
      { x: GATE_X - 4, y: 462, onCliff: true },
    ];
    battle.shuRoster.forEach((g, idx) => {
      if (g) spawnUnit("Shu", "General", heroSpots[idx].x, heroSpots[idx].y, { onCliff: true, generalDef: g });
    });

    [0, 1, 5, 6].forEach((ci) => {
      const s = CLIFF_SLOTS[ci];
      spawnUnit("Shu", "Archer", s.x, s.y, { onCliff: true });
    });

    // Frontline garrison + bonus squads from 驻防扩编 (armyLv up to 6!)
    spawnUnit("Shu", "Shield", GATE_X - 75, roadY(GATE_X - 75) - 18, { mobile: true });
    spawnUnit("Shu", "Shield", GATE_X - 75, roadY(GATE_X - 75) + 18, { mobile: true });
    spawnUnit("Shu", "Spearman", GATE_X - 105, roadY(GATE_X - 105), { mobile: true });
    const bonusTypes = ["Spearman", "Shield", "Archer", "Cavalry"];
    for (let e = 0; e < save.armyLv; e++) {
      const bt = bonusTypes[e % bonusTypes.length];
      if (bt === "Archer") {
        const s = CLIFF_SLOTS[e % CLIFF_SLOTS.length];
        spawnUnit("Shu", "Archer", s.x + (e - 2) * 10, s.y + 8, { onCliff: true });
      } else {
        spawnUnit("Shu", bt, GATE_X - 88 - (e % 3) * 14, roadY(GATE_X - 90) + ((e % 2) ? 24 : -24), { mobile: true });
      }
    }

    document.getElementById("prep-overlay").classList.add("hidden");
    document.getElementById("result-modal").classList.add("hidden");
    document.getElementById("diff-suggest-modal").classList.add("hidden");
    document.getElementById("quit-modal").classList.add("hidden");
    document.getElementById("battle-top-hud").style.display = "flex";
    document.getElementById("battle-bottom-hud").classList.remove("hidden");
    document.getElementById("wave-intel-banner").classList.remove("hidden");
    renderSkillSlots();
    updateDeployButtonsUI();
    refreshSettingsDifficultyUI();

    AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 40);
    AudioSys.playBgm("war");
    scheduleNextWave();
  }

  function scheduleNextWave() {
    battle.waveIndex++;
    if (battle.waveIndex > battle.totalWaves) {
      battle.totalSpawnedWavesDone = true;
      return;
    }

    const pool = ["Cavalry", "Shield", "Archer", "Spearman"];
    let mainTroop = pool[Math.floor(Math.random() * pool.length)];
    if (mainTroop === battle.lastWaveTroop) {
      mainTroop = pool[(pool.indexOf(mainTroop) + 1 + Math.floor(Math.random() * 2)) % pool.length];
    }
    battle.lastWaveTroop = mainTroop;
    battle.waveMainTroop = mainTroop;
    battle.recommendedCounter = getCounterUnit(mainTroop);

    const supportTroop = pool[(pool.indexOf(mainTroop) + 2) % pool.length];
    const waveSize = 7 + battle.level * 2 + battle.waveIndex * 2;
    const weiGen = WEI_GENERALS[(battle.level * 3 + battle.waveIndex - 1) % WEI_GENERALS.length];

    let delay = 0.6;
    for (let i = 0; i < waveSize; i++) {
      const t = i < Math.ceil(waveSize * 0.7) ? mainTroop : supportTroop;
      battle.spawnQueue.push({ delay, type: t });
      delay += 0.65;
    }
    battle.spawnQueue.push({ delay: delay + 0.5, type: "General", generalDef: weiGen });
    battle.spawnQueue.push({ delay: delay + 1.1, type: "SiegeRam" });
    if (battle.waveIndex >= 2 || battle.level >= 2) {
      battle.spawnQueue.push({ delay: delay + 2.6, type: "SiegeRam" });
    }

    const lang = save.lang;
    document.getElementById("wave-intel-text").textContent =
      I18N[lang].waveIntel(battle.waveIndex, battle.totalWaves, UNIT_STATS[mainTroop][lang], UNIT_STATS[battle.recommendedCounter][lang]);
    updateDeployButtonsUI();
  }

  function deployShuSquad(type) {
    if (!battle.active || battle.paused || battle.over) return;
    if (battle.grain < 40) return;
    battle.grain -= 40;
    AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);

    if (type === "Archer") {
      const slots = [CLIFF_SLOTS[0], CLIFF_SLOTS[1], CLIFF_SLOTS[2], CLIFF_SLOTS[5], CLIFF_SLOTS[6]];
      for (let i = 0; i < 3; i++) {
        const s = slots[(Math.floor(Math.random() * slots.length) + i) % slots.length];
        spawnUnit("Shu", "Archer", s.x + (Math.random() - 0.5) * 38, s.y + (Math.random() - 0.5) * 24, { onCliff: true });
      }
    } else {
      const baseX = battle.gateBreached ? GATE_X + 120 : GATE_X - 55;
      for (let i = 0; i < 3; i++) {
        spawnUnit("Shu", type, baseX + (Math.random() - 0.5) * 20, roadY(baseX) + (i - 1) * 26, { mobile: true });
      }
    }
    spawnBurst(GATE_X - 30, roadY(GATE_X - 30), "#ffe275", 10);
    updateDeployButtonsUI();
  }

  function triggerShuSkill(slotIdx) {
    if (!battle.active || battle.paused || battle.over) return;
    const gen = battle.shuRoster[slotIdx];
    if (!gen || battle.skillCds[slotIdx] > 0) return;

    const pass = getShuPassiveBonuses();
    battle.skillCds[slotIdx] = 10.0;

    showCutIn("shu", gen);
    AudioSys.playSfx(gen.sfx, 50, 0.9);
    AudioSys.playVoice(gen.voice);

    const weiAlive = battle.units.filter((u) => u.faction === "Wei" && u.hp > 0);
    const dmgScale = 1 + pass.atk + pass.skill;

    if (gen.pattern === "heal") {
      battle.units.forEach((u) => {
        if (u.faction === "Shu" && u.hp > 0) {
          u.hp = Math.min(u.maxHp, u.hp + u.maxHp * 0.28);
          spawnBurst(u.x, u.y, gen.color, 6);
        }
      });
      if (!battle.gateBreached) battle.gateHp = Math.min(battle.gateMaxHp, battle.gateHp + 1500);
    } else if (gen.pattern === "bow") {
      weiAlive.sort((a, b) => b.hp - a.hp);
      weiAlive.slice(0, 3).forEach((t) => {
        applyDamage(t, 680 * dmgScale, gen.color, true);
        spawnBurst(t.x, t.y, gen.color, 14);
      });
    } else if (gen.pattern === "roar") {
      weiAlive.slice(0, 10).forEach((t) => {
        t.stunTimer = Math.max(t.stunTimer, 2.0);
        applyDamage(t, 240 * dmgScale, gen.color, false);
        spawnBurst(t.x, t.y, gen.color, 8);
      });
      battle.shakeTimer = Math.max(battle.shakeTimer, 0.45);
    } else if (gen.pattern === "fire") {
      weiAlive.slice(0, 9).forEach((t) => {
        t.burnTimer = 4.0;
        applyDamage(t, 260 * dmgScale, gen.color, false);
        spawnBurst(t.x, t.y, "#ff5c1a", 12);
      });
    } else {
      weiAlive.sort((a, b) => b.x - a.x);
      weiAlive.slice(0, 8).forEach((t) => {
        applyDamage(t, 330 * dmgScale, gen.color, false);
        spawnBurst(t.x, t.y, gen.color, 12);
      });
    }
  }

  function triggerWeiSkill(weiUnit) {
    const gen = weiUnit.generalDef;
    if (!gen) return;
    showCutIn("wei", gen);
    AudioSys.playSfx(gen.sfx, 60, 0.78);
    AudioSys.playVoice(gen.voice);

    if (gen.pattern === "heal") {
      battle.units.forEach((u) => {
        if (u.faction === "Wei" && u.hp > 0 && Math.hypot(u.x - weiUnit.x, u.y - weiUnit.y) < 220) {
          u.hp = Math.min(u.maxHp, u.hp + u.maxHp * 0.16);
          spawnBurst(u.x, u.y, gen.color, 6);
        }
      });
    } else {
      const shuTargets = battle.units
        .filter((u) => u.faction === "Shu" && u.hp > 0 && Math.hypot(u.x - weiUnit.x, u.y - weiUnit.y) < 240)
        .slice(0, 5);
      shuTargets.forEach((t) => {
        applyDamage(t, 95 * DIFF_CONFIGS[battle.difficulty].atkMult, gen.color, false);
        spawnBurst(t.x, t.y, gen.color, 9);
      });
    }
  }

  function showCutIn(side, gen) {
    const lang = save.lang;
    const panel = document.getElementById(side === "wei" ? "cutin-wei" : "cutin-shu");
    document.getElementById(`cutin-${side}-img`).src = gen.portrait;
    document.getElementById(`cutin-${side}-name`).textContent = gen[lang];
    document.getElementById(`cutin-${side}-skill`).textContent = lang === "en" ? gen.skillEn : gen.skillZh;
    document.getElementById(`cutin-${side}-cry`).textContent = `「${lang === "en" ? gen.cryEn : gen.cryZh}」`;
    panel.classList.remove("hidden");
    battle.cutinTimers[side] = 2.45;
    battle.cutinPatterns[side] = gen.pattern || "blade";
    battle.cutinColors[side] = gen.color || "#ffcf66";
  }

  function applyDamage(target, amount, color, isCrit) {
    if (!target || target.hp <= 0) return;
    const pass = getShuPassiveBonuses();
    let dmg = Math.max(4, amount - target.def * 0.35);
    if (target.faction === "Shu") dmg *= Math.max(0.5, 1 - pass.dr);
    target.hp -= dmg;
    target.hitFlash = 0.15;
    battle.floats.push({
      x: target.x + (Math.random() - 0.5) * 14,
      y: target.y - 16,
      vy: -34,
      text: `${Math.round(dmg)}`,
      color: color || (isCrit ? "#ffe169" : "#fff"),
      life: 0.85,
      big: isCrit,
    });

    if (target.hp <= 0) {
      spawnBurst(target.x, target.y, target.faction === "Wei" ? "#7bb5ff" : "#ff8578", 12);
      if (target.faction === "Wei") {
        battle.grain = Math.min(battle.maxGrain, battle.grain + (target.type === "General" || target.type === "SiegeRam" ? 45 : 12));
      }
    }
  }

  function damageCityGate(amount, x, y, isRam) {
    if (battle.gateBreached) return;
    battle.gateHp = Math.max(0, battle.gateHp - amount);
    battle.floats.push({
      x: GATE_X - 10 + (Math.random() - 0.5) * 20,
      y: WORLD_H * 0.5 - 35,
      vy: -38,
      text: `-${Math.round(amount)}`,
      color: isRam ? "#ff683b" : "#ffd27d",
      life: 0.95,
      big: isRam,
    });
    spawnBurst(GATE_X - 14, y, isRam ? "#ff9848" : "#d8bc86", isRam ? 16 : 6);
    if (isRam) {
      AudioSys.playSfx("assets/audio/sfx_ram_hit.mp3", 120, 0.95);
      battle.shakeTimer = Math.max(battle.shakeTimer, 0.35);
    } else {
      AudioSys.playSfx("assets/audio/sfx_melee_clash.mp3", 140, 0.55);
    }

    if (battle.gateHp <= 0) {
      battle.gateBreached = true;
      battle.shakeTimer = 3.0;
      AudioSys.playSfx("assets/audio/sfx_gate_shatter.mp3", 50, 1.0);
      setTimeout(() => AudioSys.playSfx("assets/audio/sfx_wei_charge_shout.mp3", 50, 1.0), 320);
      AudioSys.playBgm("climax");
      spawnBurst(GATE_X, WORLD_H * 0.5, "#ff7638", 42);
      document.getElementById("wave-intel-text").textContent = I18N[save.lang].gateBreached;
    }
  }

  function spawnBurst(x, y, color, count) {
    for (let i = 0; i < count; i++) {
      const ang = Math.random() * Math.PI * 2;
      const spd = 28 + Math.random() * 115;
      battle.particles.push({
        x, y,
        vx: Math.cos(ang) * spd,
        vy: Math.sin(ang) * spd,
        r: 2.5 + Math.random() * 4.5,
        color,
        life: 0.35 + Math.random() * 0.4,
        maxLife: 0.75,
      });
    }
  }

  // --------------------------------------------------------------------------
  // 7. UPDATE LOOP
  // --------------------------------------------------------------------------
  function updateBattle(dt) {
    AudioSys.tick(dt);
    if (!battle.active || battle.paused || battle.over) return;

    battle.elapsed += dt;
    battle.grain = Math.min(battle.maxGrain, battle.grain + 14 * dt);
    if (battle.shakeTimer > 0) battle.shakeTimer = Math.max(0, battle.shakeTimer - dt);

    battle.dustTimer -= dt;
    if (battle.dustTimer <= 0) {
      battle.dustTimer = 0.18;
      battle.particles.push({
        x: WEI_CAMP_X + 35 + Math.random() * 45,
        y: roadY(WEI_CAMP_X + 40) + (Math.random() - 0.5) * 54,
        vx: 18 + Math.random() * 24,
        vy: -10 - Math.random() * 14,
        r: 8 + Math.random() * 12,
        color: "rgba(218, 186, 132, 0.36)",
        life: 1.5,
        maxLife: 1.5,
        isDust: true,
      });
    }

    for (let i = 0; i < 3; i++) {
      if (battle.skillCds[i] > 0) battle.skillCds[i] = Math.max(0, battle.skillCds[i] - dt);
      if (save.autoSkill && battle.shuRoster[i] && battle.skillCds[i] <= 0 && battle.units.some((u) => u.faction === "Wei" && u.hp > 0)) {
        triggerShuSkill(i);
      }
    }

    ["wei", "shu"].forEach((side) => {
      if (battle.cutinTimers[side] > 0) {
        battle.cutinTimers[side] -= dt;
        drawCutInActionFX(side, 1 - battle.cutinTimers[side] / 2.45);
        if (battle.cutinTimers[side] <= 0) {
          document.getElementById(`cutin-${side}`).classList.add("hidden");
        }
      }
    });

    for (let i = battle.spawnQueue.length - 1; i >= 0; i--) {
      battle.spawnQueue[i].delay -= dt;
      if (battle.spawnQueue[i].delay <= 0) {
        const item = battle.spawnQueue.splice(i, 1)[0];
        const sy = roadY(WEI_CAMP_X) + (Math.random() - 0.5) * 34;
        spawnUnit("Wei", item.type, WEI_CAMP_X - 18, sy, { generalDef: item.generalDef });
        spawnBurst(WEI_CAMP_X + 18, sy, "rgba(222, 192, 138, 0.65)", 5);
      }
    }

    const aliveWei = battle.units.filter((u) => u.faction === "Wei" && u.hp > 0);
    if (battle.spawnQueue.length === 0 && !battle.totalSpawnedWavesDone) {
      if (aliveWei.length <= 2) battle.waveTimer -= dt * 2.2;
      else battle.waveTimer -= dt * 0.25;
      if (battle.waveTimer <= 0) {
        battle.waveTimer = 5.5;
        scheduleNextWave();
      }
    }

    for (const u of battle.units) {
      if (u.hp <= 0) continue;
      if (u.hitFlash > 0) u.hitFlash -= dt;
      if (u.burnTimer > 0) { u.burnTimer -= dt; u.hp -= 28 * dt; }
      if (u.stunTimer > 0) { u.stunTimer -= dt; continue; }
      if (u.atkCd > 0) u.atkCd -= dt;

      if (u.faction === "Wei" && u.generalDef) {
        u.skillTimer -= dt;
        if (u.skillTimer <= 0 && u.x > WEI_CAMP_X + 120) {
          u.skillTimer = 11.5;
          triggerWeiSkill(u);
        }
      }

      let bestTarget = null;
      let bestDist = Infinity;
      for (const other of battle.units) {
        if (other.hp <= 0 || other.faction === u.faction) continue;
        if (other.onCliff && u.type !== "Archer" && u.type !== "General") continue;
        const d = Math.hypot(other.x - u.x, other.y - u.y);
        if (d <= u.range + other.radius && d < bestDist) {
          bestDist = d;
          bestTarget = other;
        }
      }

      const gateDist = GATE_X - 24 - u.x;
      const canHitGate = u.faction === "Wei" && !battle.gateBreached && gateDist <= u.range + 18 && u.x < GATE_X;

      if (canHitGate && (u.type === "SiegeRam" || !bestTarget)) {
        if (u.atkCd <= 0) {
          u.atkCd = u.atkInterval;
          const gateDmg = UNIT_STATS[u.type].gateDmg * (u.type === "SiegeRam" ? 1 : DIFF_CONFIGS[battle.difficulty].atkMult);
          damageCityGate(gateDmg, u.x, u.y, u.type === "SiegeRam");
        }
        continue;
      }

      if (bestTarget) {
        if (u.atkCd <= 0) {
          u.atkCd = u.atkInterval;
          performAttack(u, bestTarget);
        }
        continue;
      }

      if (u.faction === "Wei") {
        let nextX = u.x + u.speed * dt;
        if (!battle.gateBreached && nextX > GATE_X - 26) nextX = GATE_X - 26;
        u.x = nextX;
        const targetY = roadY(u.x) + u.laneOffset;
        u.y += (targetY - u.y) * Math.min(1, dt * 4.5);

        if (battle.gateBreached && u.x >= EXIT_X) {
          finishBattle(false);
          return;
        }
      } else if (u.mobile && !u.onCliff) {
        let closestWei = null;
        let minD = Infinity;
        for (const w of aliveWei) {
          const d = Math.hypot(w.x - u.x, w.y - u.y);
          if (d < minD) { minD = d; closestWei = w; }
        }
        if (closestWei) {
          const dx = closestWei.x - u.x;
          const dy = closestWei.y - u.y;
          const dist = Math.max(1, Math.hypot(dx, dy));
          u.x += (dx / dist) * u.speed * dt;
          u.y += (dy / dist) * u.speed * dt;
        } else if (u.x > WEI_CAMP_X + 195) {
          u.x -= u.speed * 0.7 * dt;
          const ty = roadY(u.x) + u.laneOffset;
          u.y += (ty - u.y) * Math.min(1, dt * 4);
        }
      }
    }

    battle.units = battle.units.filter((u) => u.hp > 0);

    for (let i = battle.projectiles.length - 1; i >= 0; i--) {
      const p = battle.projectiles[i];
      p.t += dt / p.dur;
      if (p.t >= 1) {
        if (p.target && p.target.hp > 0) {
          applyDamage(p.target, p.dmg, p.isCounter ? "#ffe269" : "#fff", p.isCounter);
          if (p.isCounter) {
            battle.floats.push({ x: p.target.x, y: p.target.y - 30, vy: -24, text: I18N[save.lang].counterPop, color: "#ffe269", life: 0.75, big: true });
          }
          AudioSys.playSfx("assets/audio/sfx_arrow_hit.mp3", 85, 0.72);
        }
        battle.projectiles.splice(i, 1);
      }
    }

    for (let i = battle.particles.length - 1; i >= 0; i--) {
      const pt = battle.particles[i];
      pt.x += pt.vx * dt; pt.y += pt.vy * dt; pt.life -= dt;
      if (pt.life <= 0) battle.particles.splice(i, 1);
    }
    for (let i = battle.floats.length - 1; i >= 0; i--) {
      const f = battle.floats[i];
      f.y += f.vy * dt; f.life -= dt;
      if (f.life <= 0) battle.floats.splice(i, 1);
    }

    if (battle.totalSpawnedWavesDone && battle.spawnQueue.length === 0 && !battle.units.some((u) => u.faction === "Wei")) {
      finishBattle(true);
    }
  }

  function performAttack(attacker, target) {
    const mult = getCounterMultiplier(attacker.type, target.type);
    const dmg = attacker.atk * mult;
    const isCounter = mult > 1.05;

    if (attacker.type === "Archer" || attacker.onCliff) {
      AudioSys.playSfx("assets/audio/sfx_arrow_shot.mp3", 95, 0.55);
      battle.projectiles.push({
        sx: attacker.x, sy: attacker.y - 10,
        tx: target.x, ty: target.y - 6,
        t: 0, dur: 0.28,
        target, dmg, isCounter,
        color: attacker.faction === "Shu" ? "#ffe382" : "#9dc8ff",
      });
    } else {
      if (attacker.type === "General") AudioSys.playSfx("assets/audio/sfx_heavy_sword.mp3", 120, 0.65);
      else AudioSys.playSfx("assets/audio/sfx_melee_clash.mp3", 110, 0.45);
      applyDamage(target, dmg, isCounter ? "#ffe269" : "#fff", isCounter);
      if (isCounter) {
        battle.floats.push({ x: target.x, y: target.y - 30, vy: -24, text: I18N[save.lang].counterPop, color: "#ffe269", life: 0.75, big: true });
      }
      spawnBurst(target.x, target.y, isCounter ? "#ffe269" : "#ffffff", 4);
    }
  }

  function finishBattle(victory) {
    battle.over = true;
    battle.active = false;

    // Distinct Victory BGM (high uplifting triumph) vs Defeat BGM (low somber elegy)!
    AudioSys.playSfx(victory ? "assets/audio/sfx_victory.mp3" : "assets/audio/sfx_defeat.mp3", 50, 0.92);
    AudioSys.playBgm(victory ? "victory" : "defeat");

    const lang = save.lang;
    const t = I18N[lang];
    const lvCfg = LEVEL_CONFIGS[battle.level] || LEVEL_CONFIGS[1];
    const dfCfg = DIFF_CONFIGS[battle.difficulty] || DIFF_CONFIGS[0];
    const mult = lvCfg.lootMult * dfCfg.lootMult;

    const modal = document.getElementById("result-modal");
    const card = document.getElementById("result-card");
    modal.classList.remove("victory-bg", "defeat-bg");
    card.classList.remove("victory-card", "defeat-card");

    if (victory) {
      modal.classList.add("victory-bg");
      card.classList.add("victory-card");
      const wGain = Math.round(280 * mult);
      const iGain = Math.round(260 * mult);
      const gGain = Math.round(320 * mult);
      save.wood += wGain;
      save.iron += iGain;
      save.gold += gGain;
      save.consecutiveDefeats = 0;

      let unlockedMsg = "";
      if (battle.level >= save.maxUnlockedLevel && save.maxUnlockedLevel < 3) {
        save.maxUnlockedLevel = battle.level + 1;
        save.currentLevel = save.maxUnlockedLevel;
        unlockedMsg = t.victoryUnlock(save.maxUnlockedLevel);
      }
      persistSave();
      document.getElementById("result-badge").textContent = t.victoryBadge;
      document.getElementById("result-title").textContent = t.victoryTitle(battle.level);
      document.getElementById("result-desc").textContent =
        (lang === "en" ? "Cao Wei's assault was crushed at Jiange Pass!" : "曹魏大军在剑阁关前溃败而逃！") + unlockedMsg;
      document.getElementById("result-loot").textContent = `+🪵 ${wGain}   +⚒️ ${iGain}   +🪙 ${gGain}`;
    } else {
      modal.classList.add("defeat-bg");
      card.classList.add("defeat-card");
      save.consecutiveDefeats = (save.consecutiveDefeats || 0) + 1;
      const gConsol = 60;
      save.gold += gConsol;
      persistSave();
      document.getElementById("result-badge").textContent = t.defeatBadge;
      document.getElementById("result-title").textContent = t.defeatTitle;
      document.getElementById("result-desc").textContent = t.defeatDesc(save.consecutiveDefeats);
      document.getElementById("result-loot").textContent = `+🪙 ${gConsol}`;

      if (save.consecutiveDefeats >= 5) {
        setTimeout(() => showDifficultySuggestModal(), 950);
      }
    }

    modal.classList.remove("hidden");
    refreshSettingsDifficultyUI();
  }

  function showDifficultySuggestModal() {
    if (save.consecutiveDefeats < 5) return;
    const lang = save.lang;
    const canLower = save.difficulty > 0;
    const diffNamesZh = ["低难度", "中难度", "高难度"];
    const diffNamesEn = ["Low", "Medium", "High"];
    const curName = lang === "en" ? diffNamesEn[save.difficulty] : diffNamesZh[save.difficulty];
    const nextName = lang === "en" ? diffNamesEn[Math.max(0, save.difficulty - 1)] : diffNamesZh[Math.max(0, save.difficulty - 1)];

    const titleEl = document.getElementById("diff-suggest-title");
    const descEl = document.getElementById("diff-suggest-desc");
    const lowerBtn = document.getElementById("btn-suggest-lower");
    const keepBtn = document.getElementById("btn-suggest-keep");

    if (canLower) {
      titleEl.textContent = lang === "en"
        ? `${save.consecutiveDefeats} Consecutive Defeats · Lower Difficulty?`
        : `已连续战败 ${save.consecutiveDefeats} 场 · 是否调整难度？`;
      descEl.textContent = lang === "en"
        ? `You lost ${save.consecutiveDefeats} battles in a row on [${curName}]. Lower difficulty to [${nextName}] (slower, less HP/ATK enemies) and return to Prep Camp?`
        : `检测到您已在【${curName}】连续战败 ${save.consecutiveDefeats} 场。是否为您降低至【${nextName}】（敌军移速、血量与攻击降低）并返回备战营整军？`;
      lowerBtn.textContent = lang === "en" ? `Lower to ${nextName}` : `降至${nextName}`;
      keepBtn.textContent = lang === "en" ? "Keep Current" : "保持当前难度";
    } else {
      titleEl.textContent = lang === "en"
        ? `${save.consecutiveDefeats} Consecutive Defeats · Strategist Advice`
        : `已连续战败 ${save.consecutiveDefeats} 场 · 军师献策`;
      descEl.textContent = lang === "en"
        ? "You are already on [Low] difficulty. Tip: Upgrade your army, deploy red [REC] generals, and press 1-4 during battle to counter the Wave Intel!"
        : "当前已是【低难度】。建议先强化全军攻防生命、选用右上角红色「推荐」名将，并在开战后根据顶部军情速报按 1-4 派遣克制兵种！";
      lowerBtn.textContent = lang === "en" ? "Go to Upgrades" : "前往备战强化";
      keepBtn.textContent = lang === "en" ? "Dismiss" : "我知道了";
    }
    document.getElementById("diff-suggest-modal").classList.remove("hidden");
  }

  function returnToPrep() {
    battle.active = false;
    battle.paused = false;
    AudioSys.playBgm("war");
    document.getElementById("battle-top-hud").style.display = "none";
    document.getElementById("battle-bottom-hud").classList.add("hidden");
    document.getElementById("wave-intel-banner").classList.add("hidden");
    document.getElementById("cutin-wei").classList.add("hidden");
    document.getElementById("cutin-shu").classList.add("hidden");
    document.getElementById("result-modal").classList.add("hidden");
    document.getElementById("diff-suggest-modal").classList.add("hidden");
    document.getElementById("quit-modal").classList.add("hidden");
    document.getElementById("prep-overlay").classList.remove("hidden");
    renderPrepScreen();
  }

  // --------------------------------------------------------------------------
  // 8. CANVAS RENDERER
  // --------------------------------------------------------------------------
  const canvas = document.getElementById("battle-canvas");
  const ctx = canvas.getContext("2d");

  function drawScene() {
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    const rect = canvas.getBoundingClientRect();
    if (canvas.width !== Math.round(rect.width * dpr) || canvas.height !== Math.round(rect.height * dpr)) {
      canvas.width = Math.round(rect.width * dpr);
      canvas.height = Math.round(rect.height * dpr);
    }

    ctx.save();
    ctx.scale(canvas.width / WORLD_W, canvas.height / WORLD_H);

    if (battle.shakeTimer > 0) {
      const mag = Math.min(14, battle.shakeTimer * 5.5);
      ctx.translate((Math.random() - 0.5) * mag, (Math.random() - 0.5) * mag);
    }

    const bgGrad = ctx.createLinearGradient(0, 0, 0, WORLD_H);
    bgGrad.addColorStop(0, "#b89358");
    bgGrad.addColorStop(0.22, "#d8b473");
    bgGrad.addColorStop(0.50, "#e2c082");
    bgGrad.addColorStop(0.78, "#d4ae6a");
    bgGrad.addColorStop(1, "#a78249");
    ctx.fillStyle = bgGrad;
    ctx.fillRect(0, 0, WORLD_W, WORLD_H);

    ctx.fillStyle = "rgba(135, 95, 45, 0.22)";
    ctx.beginPath();
    ctx.moveTo(0, 0); ctx.lineTo(WORLD_W, 0); ctx.lineTo(WORLD_W, 135);
    ctx.quadraticCurveTo(640, 175, 0, 140); ctx.closePath(); ctx.fill();
    ctx.beginPath();
    ctx.moveTo(0, WORLD_H); ctx.lineTo(WORLD_W, WORLD_H); ctx.lineTo(WORLD_W, 545);
    ctx.quadraticCurveTo(640, 505, 0, 550); ctx.closePath(); ctx.fill();

    ctx.lineCap = "round";
    ctx.lineJoin = "round";
    ctx.strokeStyle = "#8a6d45";
    ctx.lineWidth = 76;
    ctx.beginPath();
    for (let x = WEI_CAMP_X; x <= EXIT_X; x += 20) {
      const y = roadY(x);
      if (x === WEI_CAMP_X) ctx.moveTo(x, y); else ctx.lineTo(x, y);
    }
    ctx.stroke();

    ctx.strokeStyle = "#cbb084";
    ctx.lineWidth = 60;
    ctx.stroke();

    ctx.strokeStyle = "rgba(115, 88, 52, 0.35)";
    ctx.lineWidth = 2;
    for (let x = WEI_CAMP_X + 45; x < EXIT_X - 20; x += 36) {
      const y = roadY(x);
      ctx.beginPath(); ctx.moveTo(x, y - 24); ctx.lineTo(x, y + 24); ctx.stroke();
    }

    CLIFF_SLOTS.forEach((s) => {
      ctx.fillStyle = "rgba(92, 68, 38, 0.45)";
      ctx.beginPath(); ctx.ellipse(s.x, s.y + 8, 42, 24, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = "#c9a870";
      ctx.strokeStyle = "#7c5e35";
      ctx.lineWidth = 2.5;
      ctx.beginPath(); ctx.ellipse(s.x, s.y, 38, 22, 0, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
    });

    drawWeiCamp();

    DECOR_RELICS.forEach((r) => {
      if (r.kind === "flag") {
        ctx.strokeStyle = "#5c3c1e"; ctx.lineWidth = 3;
        ctx.beginPath(); ctx.moveTo(r.x, r.y); ctx.lineTo(r.x + 12, r.y - 26); ctx.stroke();
        ctx.fillStyle = "#9c231c";
        ctx.beginPath(); ctx.moveTo(r.x + 12, r.y - 26); ctx.lineTo(r.x + 28, r.y - 20); ctx.lineTo(r.x + 9, r.y - 12); ctx.closePath(); ctx.fill();
      } else {
        ctx.fillStyle = "#5b5e66";
        ctx.beginPath(); ctx.arc(r.x, r.y, 7, 0, Math.PI * 2); ctx.fill();
        ctx.fillStyle = "#b8903d";
        ctx.fillRect(r.x + 5, r.y - 5, 9, 12);
      }
    });

    drawCityWallAndGate();
    drawJiangeExit();

    ROCKS.forEach((rk) => {
      ctx.fillStyle = "#9c7c4c";
      ctx.beginPath(); ctx.ellipse(rk.x, rk.y + 4, rk.w, rk.h, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = "#caa56a";
      ctx.beginPath(); ctx.ellipse(rk.x - 3, rk.y, rk.w * 0.88, rk.h * 0.85, 0, 0, Math.PI * 2); ctx.fill();
    });
    TREES.forEach((tr) => {
      ctx.fillStyle = "rgba(40, 30, 15, 0.25)";
      ctx.beginPath(); ctx.ellipse(tr.x + 5, tr.y + 8, tr.r * 0.95, tr.r * 0.6, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = "#314b22";
      ctx.beginPath(); ctx.arc(tr.x, tr.y, tr.r, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = "#4c6d2c";
      ctx.beginPath(); ctx.arc(tr.x - 6, tr.y - 5, tr.r * 0.68, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = "#6b8c3b";
      ctx.beginPath(); ctx.arc(tr.x + 7, tr.y - 6, tr.r * 0.45, 0, Math.PI * 2); ctx.fill();
    });

    const sorted = [...battle.units].sort((a, b) => a.y - b.y);
    sorted.forEach(drawUnit);

    battle.projectiles.forEach((p) => {
      const x = p.sx + (p.tx - p.sx) * p.t;
      const y = p.sy + (p.ty - p.sy) * p.t - Math.sin(p.t * Math.PI) * 44;
      const nx = p.sx + (p.tx - p.sx) * Math.min(1, p.t + 0.08);
      const ny = p.sy + (p.ty - p.sy) * Math.min(1, p.t + 0.08) - Math.sin(Math.min(1, p.t + 0.08) * Math.PI) * 44;
      ctx.strokeStyle = p.color;
      ctx.lineWidth = 2.4;
      ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(nx, ny); ctx.stroke();
    });

    battle.particles.forEach((pt) => {
      ctx.save();
      ctx.globalAlpha = Math.max(0, pt.life / pt.maxLife);
      ctx.fillStyle = pt.color;
      ctx.beginPath(); ctx.arc(pt.x, pt.y, pt.isDust ? pt.r * (1.4 - pt.life / pt.maxLife * 0.5) : pt.r, 0, Math.PI * 2); ctx.fill();
      ctx.restore();
    });

    battle.floats.forEach((f) => {
      ctx.save();
      ctx.globalAlpha = Math.min(1, f.life * 1.4);
      ctx.font = f.big ? "800 17px Microsoft YaHei, sans-serif" : "700 13px Microsoft YaHei, sans-serif";
      ctx.textAlign = "center";
      ctx.strokeStyle = "rgba(0,0,0,0.8)";
      ctx.lineWidth = 3;
      ctx.strokeText(f.text, f.x, f.y);
      ctx.fillStyle = f.color;
      ctx.fillText(f.text, f.x, f.y);
      ctx.restore();
    });

    ctx.restore();
  }

  function drawWeiCamp() {
    ctx.strokeStyle = "#5c3b1d";
    ctx.lineWidth = 7;
    ctx.beginPath();
    ctx.moveTo(15, 190); ctx.lineTo(148, 190); ctx.lineTo(148, 285);
    ctx.moveTo(15, 515); ctx.lineTo(148, 515); ctx.lineTo(148, 415);
    ctx.stroke();

    const tents = [{ x: 64, y: 245, r: 34 }, { x: 70, y: 455, r: 32 }, { x: 46, y: 350, r: 40 }];
    tents.forEach((t) => {
      ctx.fillStyle = "rgba(0,0,0,0.28)";
      ctx.beginPath(); ctx.ellipse(t.x + 5, t.y + 8, t.r, t.r * 0.68, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = "#2b4675";
      ctx.strokeStyle = "#c9a456";
      ctx.lineWidth = 2;
      ctx.beginPath(); ctx.arc(t.x, t.y, t.r * 0.78, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
      ctx.fillStyle = "#f0cf79";
      ctx.beginPath(); ctx.arc(t.x, t.y, 4, 0, Math.PI * 2); ctx.fill();
    });

    [282, 418].forEach((wy) => {
      ctx.fillStyle = "#6d4826";
      ctx.fillRect(134, wy - 14, 28, 28);
      ctx.strokeStyle = "#292328";
      ctx.lineWidth = 2;
      ctx.strokeRect(134, wy - 14, 28, 28);
    });

    ctx.fillStyle = "rgba(18, 30, 56, 0.88)";
    ctx.fillRect(18, 156, 92, 24);
    ctx.strokeStyle = "#79b2ff";
    ctx.strokeRect(18, 156, 92, 24);
    ctx.fillStyle = "#d9ecff";
    ctx.font = "700 12px Microsoft YaHei, sans-serif";
    ctx.textAlign = "center";
    ctx.fillText(save.lang === "en" ? "WEI CAMP" : "曹魏大营", 64, 172);
  }

  function drawCityWallAndGate() {
    ctx.fillStyle = "#8d7e66";
    ctx.strokeStyle = "#4d4336";
    ctx.lineWidth = 3;
    ctx.fillRect(GATE_X - 20, 40, 42, 250);
    ctx.strokeRect(GATE_X - 20, 40, 42, 250);
    ctx.fillRect(GATE_X - 20, 390, 42, 250);
    ctx.strokeRect(GATE_X - 20, 390, 42, 250);

    [130, 180, 235, 445, 500, 555].forEach((jy) => {
      ctx.strokeStyle = "#5c3b1e";
      ctx.lineWidth = 4;
      ctx.beginPath();
      ctx.moveTo(GATE_X - 38, jy - 12); ctx.lineTo(GATE_X - 24, jy + 12);
      ctx.moveTo(GATE_X - 38, jy + 12); ctx.lineTo(GATE_X - 24, jy - 12);
      ctx.stroke();
    });

    if (!battle.gateBreached) {
      ctx.fillStyle = "#7a1d17";
      ctx.strokeStyle = "#e3b854";
      ctx.lineWidth = 3;
      ctx.fillRect(GATE_X - 14, 290, 28, 100);
      ctx.strokeRect(GATE_X - 14, 290, 28, 100);
      ctx.fillStyle = "#f2cf6d";
      for (let r = 0; r < 4; r++) {
        ctx.beginPath(); ctx.arc(GATE_X - 5, 305 + r * 24, 3, 0, Math.PI * 2); ctx.fill();
        ctx.beginPath(); ctx.arc(GATE_X + 5, 305 + r * 24, 3, 0, Math.PI * 2); ctx.fill();
      }
      const ratio = Math.max(0, battle.gateHp / battle.gateMaxHp);
      ctx.fillStyle = "rgba(0,0,0,0.72)";
      ctx.fillRect(GATE_X - 44, 266, 88, 10);
      ctx.fillStyle = ratio > 0.4 ? "#f0b949" : "#e83f2e";
      ctx.fillRect(GATE_X - 43, 267, 86 * ratio, 8);
    } else {
      ctx.fillStyle = "#5c3622";
      for (let d = 0; d < 7; d++) {
        ctx.fillRect(GATE_X - 18 + (d * 11) % 36, 296 + d * 13, 12, 7);
      }
    }
  }

  function drawJiangeExit() {
    ctx.fillStyle = "rgba(88, 22, 18, 0.88)";
    ctx.strokeStyle = "#f2cf75";
    ctx.lineWidth = 2.5;
    ctx.fillRect(EXIT_X - 24, roadY(EXIT_X) - 52, 42, 104);
    ctx.strokeRect(EXIT_X - 24, roadY(EXIT_X) - 52, 42, 104);
    ctx.fillStyle = "#ffebb0";
    ctx.font = "800 13px Microsoft YaHei, sans-serif";
    ctx.textAlign = "center";
    ctx.fillText(save.lang === "en" ? "PASS" : "剑阁", EXIT_X - 3, roadY(EXIT_X) + 5);
  }

  function drawUnit(u) {
    const st = UNIT_STATS[u.type];
    const fill = u.hitFlash > 0 ? "#ffffff" : (u.faction === "Wei" ? st.colorWei : st.colorShu);

    ctx.fillStyle = "rgba(0,0,0,0.34)";
    ctx.beginPath(); ctx.ellipse(u.x, u.y + u.radius * 0.72, u.radius * 0.95, u.radius * 0.45, 0, 0, Math.PI * 2); ctx.fill();

    if (u.type === "SiegeRam") {
      ctx.fillStyle = "#6e4624";
      ctx.strokeStyle = "#26180c";
      ctx.lineWidth = 2.5;
      ctx.fillRect(u.x - 24, u.y - 14, 48, 28);
      ctx.strokeRect(u.x - 24, u.y - 14, 48, 28);
      ctx.fillStyle = "#b8bcc4";
      ctx.fillRect(u.x + 18, u.y - 5, 14, 10);
    } else {
      ctx.fillStyle = fill;
      ctx.strokeStyle = u.type === "General" ? "#ffdf6e" : (u.faction === "Wei" ? "#162647" : "#153824");
      ctx.lineWidth = u.type === "General" ? 3 : 2;
      ctx.beginPath(); ctx.arc(u.x, u.y, u.radius, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
    }

    if (u.stunTimer > 0) {
      ctx.strokeStyle = "#ffe55c";
      ctx.lineWidth = 2;
      ctx.beginPath(); ctx.arc(u.x, u.y - u.radius - 4, 6, 0, Math.PI * 2); ctx.stroke();
    }
    if (u.burnTimer > 0) {
      ctx.fillStyle = "rgba(255, 92, 26, 0.72)";
      ctx.beginPath(); ctx.arc(u.x, u.y - 4, u.radius * 0.55, 0, Math.PI * 2); ctx.fill();
    }

    ctx.font = u.type === "General" ? "800 12px Microsoft YaHei, sans-serif" : "12px sans-serif";
    ctx.textAlign = "center";
    ctx.fillStyle = "#fff";
    if (u.type === "General" && u.generalDef) ctx.fillText(u.generalDef[save.lang], u.x, u.y + 4);
    else ctx.fillText(st.icon, u.x, u.y + 4);

    const bw = u.type === "SiegeRam" ? 44 : u.type === "General" ? 38 : 24;
    const ratio = Math.max(0, u.hp / u.maxHp);
    ctx.fillStyle = "rgba(0,0,0,0.72)";
    ctx.fillRect(u.x - bw / 2, u.y - u.radius - 9, bw, 4.5);
    ctx.fillStyle = u.faction === "Wei" ? "#ff5c4d" : "#4ee88f";
    ctx.fillRect(u.x - bw / 2, u.y - u.radius - 9, bw * ratio, 4.5);
  }

  function drawCutInActionFX(side, t) {
    const c = document.getElementById(`cutin-${side}-fx`);
    if (!c) return;
    const x = c.getContext("2d");
    x.clearRect(0, 0, c.width, c.height);
    const pat = battle.cutinPatterns[side];
    const col = battle.cutinColors[side];

    x.save();
    x.strokeStyle = col;
    x.shadowColor = col;
    x.shadowBlur = 12;

    if (pat === "blade") {
      const sweep = Math.min(1, t * 2.2);
      x.lineWidth = 5;
      x.beginPath();
      x.arc(70, 110, 56, -Math.PI * 0.9, -Math.PI * 0.9 + sweep * Math.PI * 1.3);
      x.stroke();
    } else if (pat === "bow") {
      x.lineWidth = 3;
      x.beginPath(); x.arc(52, 96, 36, -1.1, 1.1); x.stroke();
      const ax = 30 + (t * 140) % 120;
      x.beginPath(); x.moveTo(ax - 24, 96); x.lineTo(ax + 12, 96); x.stroke();
    } else if (pat === "spear") {
      x.lineWidth = 3.5;
      for (let i = 0; i < 3; i++) {
        const p = (t * 3 + i * 0.33) % 1;
        const y = 65 + i * 32;
        x.beginPath(); x.moveTo(10 + p * 60, y); x.lineTo(65 + p * 65, y - 12); x.stroke();
      }
    } else if (pat === "roar") {
      for (let i = 0; i < 3; i++) {
        const p = (t * 2 + i * 0.33) % 1;
        x.globalAlpha = 1 - p;
        x.lineWidth = 3;
        x.beginPath(); x.arc(70, 95, 16 + p * 62, 0, Math.PI * 2); x.stroke();
      }
    } else {
      for (let i = 0; i < 6; i++) {
        const ang = t * 8 + i * (Math.PI / 3);
        const rx = 70 + Math.cos(ang) * 34;
        const ry = 95 + Math.sin(ang) * 44;
        x.fillStyle = col;
        x.beginPath(); x.arc(rx, ry, 5, 0, Math.PI * 2); x.fill();
      }
    }
    x.restore();
  }

  // --------------------------------------------------------------------------
  // 9. CLASH ROYALE POINTER DRAG-AND-DROP (MOUSE + TOUCH)
  // --------------------------------------------------------------------------
  const dragState = {
    pending: false,
    active: false,
    genId: null,
    sourceSlot: -1,
    startX: 0,
    startY: 0,
    justDragged: false,
  };

  function startPointerWatch(e, genId, sourceSlot) {
    if (e.button !== undefined && e.button !== 0) return;
    if (!genId || !save.unlockedGenerals.includes(genId)) return;
    dragState.pending = true;
    dragState.active = false;
    dragState.genId = genId;
    dragState.sourceSlot = sourceSlot;
    dragState.startX = e.clientX;
    dragState.startY = e.clientY;
  }

  function findSlotAtPoint(x, y) {
    const slots = document.querySelectorAll(".deploy-slot-card");
    for (let i = 0; i < slots.length; i++) {
      const r = slots[i].getBoundingClientRect();
      if (x >= r.left && x <= r.right && y >= r.top && y <= r.bottom) return i;
    }
    return -1;
  }

  window.addEventListener("pointermove", (e) => {
    if (!dragState.pending && !dragState.active) return;
    const dist = Math.hypot(e.clientX - dragState.startX, e.clientY - dragState.startY);
    if (!dragState.active && dist >= 8) {
      dragState.active = true;
      const gen = SHU_GENERALS.find((g) => g.id === dragState.genId);
      if (gen) {
        const ghost = document.getElementById("drag-ghost");
        document.getElementById("drag-ghost-img").src = gen.portrait;
        document.getElementById("drag-ghost-name").textContent = gen[save.lang];
        ghost.classList.remove("hidden");
        document.querySelectorAll(".deploy-slot-card").forEach((el) => el.classList.add("drag-target"));
        AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
      }
    }
    if (dragState.active) {
      const ghost = document.getElementById("drag-ghost");
      ghost.style.left = `${e.clientX}px`;
      ghost.style.top = `${e.clientY}px`;
      const hitIdx = findSlotAtPoint(e.clientX, e.clientY);
      document.querySelectorAll(".deploy-slot-card").forEach((el, idx) => {
        el.classList.toggle("drag-hover", idx === hitIdx);
      });
    }
  });

  window.addEventListener("pointerup", (e) => {
    if (!dragState.pending && !dragState.active) return;
    const wasActive = dragState.active;
    const genId = dragState.genId;
    const srcSlot = dragState.sourceSlot;

    dragState.pending = false;
    dragState.active = false;
    dragState.genId = null;
    dragState.sourceSlot = -1;

    if (wasActive) {
      dragState.justDragged = true;
      setTimeout(() => { dragState.justDragged = false; }, 60);
      document.getElementById("drag-ghost").classList.add("hidden");
      document.querySelectorAll(".deploy-slot-card").forEach((el) => el.classList.remove("drag-target", "drag-hover"));

      const hitSlot = findSlotAtPoint(e.clientX, e.clientY);
      if (hitSlot >= 0) {
        if (srcSlot >= 0) {
          if (srcSlot !== hitSlot) swapSlots(srcSlot, hitSlot); // Auto-swaps if target occupied!
        } else {
          assignGeneralToSlot(hitSlot, genId);
        }
        AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
      } else if (srcSlot >= 0) {
        // Dragged out of top slots -> unequip
        save.selectedGenerals[srcSlot] = "";
        persistSave();
        AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
      }
      editingSlotIndex = -1;
      renderPrepScreen();
    }
  });

  // --------------------------------------------------------------------------
  // 10. UI SYNC & PREP SCREEN RENDER
  // --------------------------------------------------------------------------
  function updateBattleHUD() {
    if (!battle.active) return;
    const weiCount = battle.units.filter((u) => u.faction === "Wei").length + battle.spawnQueue.length;
    const shuCount = battle.units.filter((u) => u.faction === "Shu").length;
    document.getElementById("hud-wei-count").textContent = weiCount;
    document.getElementById("hud-shu-count").textContent = shuCount;
    document.getElementById("hud-gate-text").textContent = `${Math.round(battle.gateHp)} / ${battle.gateMaxHp}`;
    document.getElementById("hud-gate-fill").style.width = `${(battle.gateHp / battle.gateMaxHp) * 100}%`;
    document.getElementById("hud-wave-pill").textContent =
      `Lv.${battle.level} · W${Math.min(battle.waveIndex, battle.totalWaves)}/${battle.totalWaves}`;

    document.getElementById("grain-text").textContent = `${Math.floor(battle.grain)} / ${battle.maxGrain}`;
    document.getElementById("grain-fill").style.width = `${(battle.grain / battle.maxGrain) * 100}%`;

    document.querySelectorAll(".deploy-btn").forEach((btn) => {
      btn.disabled = battle.grain < 40;
    });

    for (let i = 0; i < 3; i++) {
      const ov = document.getElementById(`skill-cd-${i}`);
      if (!ov) continue;
      if (battle.skillCds[i] > 0.05) {
        ov.classList.remove("hidden");
        ov.textContent = battle.skillCds[i].toFixed(1) + "s";
      } else {
        ov.classList.add("hidden");
      }
    }
  }

  function updateDeployButtonsUI() {
    document.querySelectorAll(".deploy-btn").forEach((btn) => {
      btn.classList.toggle("recommended", btn.getAttribute("data-unit") === battle.recommendedCounter);
    });
  }

  function renderSkillSlots() {
    const keys = ["Q", "W", "E"];
    const host = document.getElementById("skill-slots");
    host.innerHTML = "";
    battle.shuRoster.forEach((gen, idx) => {
      if (!gen) return;
      const btn = document.createElement("button");
      btn.className = "skill-btn";
      btn.onclick = () => triggerShuSkill(idx);
      btn.innerHTML = `
        <img src="${gen.portrait}" alt="${gen[save.lang]}" />
        <span class="skill-key">${keys[idx]}</span>
        <div class="skill-btn-content">
          <div class="skill-name">${save.lang === "en" ? gen.skillEn : gen.skillZh}</div>
          <div class="skill-hero">${gen[save.lang]}</div>
        </div>
        <div class="skill-cd-overlay hidden" id="skill-cd-${idx}"></div>
      `;
      host.appendChild(btn);
    });
  }

  function renderUpgradeRow(lvElId, subElId, btnId, curLv, maxLv, bonusStr, costText, canAfford) {
    const t = I18N[save.lang];
    const isMax = curLv >= maxLv;
    const lvEl = document.getElementById(lvElId);
    const subEl = document.getElementById(subElId);
    const btn = document.getElementById(btnId);

    if (isMax) {
      lvEl.innerHTML = `Lv.${curLv} <strong class="max-red">(MAX)</strong>`;
      subEl.innerHTML = `${bonusStr} · <span class="max-sub-red">${t.maxLabel}</span>`;
      btn.textContent = t.maxBtn;
      btn.disabled = true;
      btn.classList.add("btn-maxed");
    } else {
      lvEl.textContent = `Lv.${curLv}`;
      subEl.textContent = bonusStr;
      btn.textContent = costText;
      btn.disabled = !canAfford;
      btn.classList.remove("btn-maxed");
    }
  }

  function renderPrepScreen() {
    const lang = save.lang;
    const t = I18N[lang];
    const hint = document.getElementById("prep-hint");
    hint.classList.remove("warn");
    hint.textContent = t.prepHint;

    document.getElementById("res-wood").textContent = save.wood;
    document.getElementById("res-iron").textContent = save.iron;
    document.getElementById("res-gold").textContent = save.gold;

    // 1. Level buttons
    const lvWrap = document.getElementById("level-buttons");
    lvWrap.innerHTML = "";
    document.getElementById("level-lock-toast").textContent = "";
    [1, 2, 3].forEach((lv) => {
      const unlocked = lv <= save.maxUnlockedLevel;
      const b = document.createElement("button");
      b.className = "choice-btn" + (save.currentLevel === lv ? " active" : "") + (!unlocked ? " locked" : "");
      const label = lang === "en" ? `Level ${lv}` : `第 ${lv} 关`;
      b.innerHTML = unlocked ? `${label}<span class="lock-badge" style="color:#8ff0bc;">✓</span>` : `🔒 ${label}<span class="lock-badge">${lang === "en" ? "Locked" : "未解锁"}</span>`;
      b.onclick = () => {
        AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
        if (!unlocked) {
          document.getElementById("level-lock-toast").textContent = t.lockedLevelMsg(lv);
          return;
        }
        save.currentLevel = lv;
        persistSave();
        renderPrepScreen();
      };
      lvWrap.appendChild(b);
    });

    // 2. Pre-Battle Difficulty Buttons
    const diffWrap = document.getElementById("prep-diff-buttons");
    diffWrap.innerHTML = "";
    [t.diffLow, t.diffMed, t.diffHigh].forEach((lbl, idx) => {
      const b = document.createElement("button");
      b.className = "choice-btn" + (save.difficulty === idx ? " active" : "");
      b.textContent = lbl;
      b.onclick = () => {
        AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
        save.difficulty = idx;
        persistSave();
        renderPrepScreen();
      };
      diffWrap.appendChild(b);
    });
    document.getElementById("diff-desc-box").textContent = [t.diffDescLow, t.diffDescMed, t.diffDescHigh][save.difficulty];

    // 3. 4 Army Upgrades with BOLD RED (MAX) & Gray Disabled Buttons!
    const atkW = 80 * (save.atkLv + 1), atkI = 100 * (save.atkLv + 1);
    renderUpgradeRow("upg-atk-lv", "upg-atk-bonus", "btn-upg-atk", save.atkLv, MAX_STAT_LV, `+${save.atkLv * 8}% ATK`, `🪵${atkW} ⚒️${atkI}`, save.wood >= atkW && save.iron >= atkI);

    const defW = 100 * (save.defLv + 1), defI = 90 * (save.defLv + 1);
    renderUpgradeRow("upg-def-lv", "upg-def-bonus", "btn-upg-def", save.defLv, MAX_STAT_LV, `+${save.defLv * 8}% DEF`, `🪵${defW} ⚒️${defI}`, save.wood >= defW && save.iron >= defI);

    const hpW = 110 * (save.hpLv + 1), hpI = 70 * (save.hpLv + 1);
    renderUpgradeRow("upg-hp-lv", "upg-hp-bonus", "btn-upg-hp", save.hpLv, MAX_STAT_LV, `+${save.hpLv * 10}% HP`, `🪵${hpW} ⚒️${hpI}`, save.wood >= hpW && save.iron >= hpI);

    const armyG = 150 * (save.armyLv + 1);
    renderUpgradeRow("upg-army-lv", "upg-army-bonus", "btn-upg-army", save.armyLv, MAX_ARMY_LV, `+${save.armyLv * 2} ${lang === "en" ? "squads" : "队"}`, `🪙 ${armyG}`, save.gold >= armyG);

    // 4. Top 3 Deployment Slots (Default EMPTY '+', supports Click + Clash Royale Drag & Swap!)
    const keys = ["Q", "W", "E"];
    document.getElementById("selected-summary").textContent = `${getDeployedCount()} / 3`;
    const topSlotsWrap = document.getElementById("top-deploy-slots");
    topSlotsWrap.innerHTML = "";
    for (let sIdx = 0; sIdx < 3; sIdx++) {
      const genId = save.selectedGenerals[sIdx];
      const gen = genId ? SHU_GENERALS.find((g) => g.id === genId) : null;
      const isEdit = editingSlotIndex === sIdx;

      const slotEl = document.createElement("div");
      slotEl.className = "deploy-slot-card" + (isEdit ? " editing" : "");
      slotEl.innerHTML = `
        <span class="slot-key-pill">${keys[sIdx]}</span>
        <div class="slot-thumb">${gen ? `<img src="${gen.portrait}" alt="${gen[lang]}" />` : "+"}</div>
        <div class="slot-info">
          <div class="slot-title">${gen ? gen[lang] : t.slotEmpty(sIdx)}</div>
          <div class="slot-sub">${gen ? (isEdit ? t.slotEditingSub : t.slotDragSub) : (isEdit ? t.slotEditingSub : t.slotEmptySub)}</div>
        </div>
      `;
      if (gen) {
        slotEl.addEventListener("pointerdown", (e) => startPointerWatch(e, gen.id, sIdx));
      }
      slotEl.addEventListener("click", () => {
        if (dragState.justDragged) return;
        AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
        if (gen && editingSlotIndex === sIdx) {
          save.selectedGenerals[sIdx] = "";
          persistSave();
          editingSlotIndex = sIdx;
        } else {
          editingSlotIndex = sIdx;
        }
        renderPrepScreen();
      });
      topSlotsWrap.appendChild(slotEl);
    }

    // 5. Bottom 10 Shu Generals Grid (with Top-Right RED "推荐" badge!)
    const grid = document.getElementById("general-grid");
    grid.innerHTML = "";
    SHU_GENERALS.forEach((g) => {
      const unlocked = save.unlockedGenerals.includes(g.id);
      const selIdx = save.selectedGenerals.indexOf(g.id);
      const rec = isRecommendedForLevel(g.id, save.currentLevel);

      const card = document.createElement("div");
      card.className = "gen-card" + (selIdx >= 0 ? " selected" : "") + (!unlocked ? " locked-gen" : "");
      card.innerHTML = `
        <div class="gen-thumb">
          <img src="${g.portrait}" alt="${g[lang]}" />
          ${selIdx >= 0 ? `<span class="gen-slot-tag">${keys[selIdx]}</span>` : ""}
          ${rec ? `<span class="gen-rec-tag">${t.recTag}</span>` : ""}
          ${!unlocked ? `<span class="gen-cost-tag">🔒 🪙${g.cost}</span>` : ""}
        </div>
        <div class="gen-meta">
          <div class="gen-name">${g[lang]}</div>
          <div class="gen-skill">${lang === "en" ? g.skillEn : g.skillZh}</div>
          <div class="gen-passive">${lang === "en" ? g.passiveEn : g.passiveZh}</div>
        </div>
      `;

      if (unlocked) {
        card.addEventListener("pointerdown", (e) => startPointerWatch(e, g.id, -1));
      }
      card.addEventListener("click", () => {
        if (dragState.justDragged) return;
        AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
        if (!unlocked) {
          if (save.gold >= g.cost) {
            save.gold -= g.cost;
            save.unlockedGenerals.push(g.id);
            persistSave();
            renderPrepScreen();
          } else {
            document.getElementById("level-lock-toast").textContent = t.notEnoughGold;
          }
          return;
        }
        // Clicking equips into selected '+' slot or first empty slot (or unequips if already active and no slot chosen)
        if (editingSlotIndex >= 0) {
          assignGeneralToSlot(editingSlotIndex, g.id);
          editingSlotIndex = -1;
        } else if (selIdx >= 0) {
          save.selectedGenerals[selIdx] = "";
          persistSave();
        } else {
          const emptyIdx = save.selectedGenerals.indexOf("");
          assignGeneralToSlot(emptyIdx >= 0 ? emptyIdx : 0, g.id);
        }
        renderPrepScreen();
      });
      grid.appendChild(card);
    });

    refreshSettingsDifficultyUI();
  }

  function refreshSettingsDifficultyUI() {
    const t = I18N[save.lang];
    const locked = battle.active;
    document.getElementById("settings-diff-lock-note").textContent =
      locked ? t.diffLockedInBattle : t.diffUnlockedNote;
    const wrap = document.getElementById("settings-diff-buttons");
    wrap.innerHTML = "";
    [t.diffLow, t.diffMed, t.diffHigh].forEach((lbl, idx) => {
      const b = document.createElement("button");
      b.className = "choice-btn" + (save.difficulty === idx ? " active" : "") + (locked ? " locked" : "");
      b.textContent = (locked ? "🔒 " : "") + lbl;
      b.disabled = locked;
      b.onclick = () => {
        if (battle.active) return;
        save.difficulty = idx;
        persistSave();
        renderPrepScreen();
      };
      wrap.appendChild(b);
    });
  }

  function applyI18n() {
    const t = I18N[save.lang];
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      const key = el.getAttribute("data-i18n");
      if (typeof t[key] === "string") el.textContent = t[key];
    });
    const autoBtn = document.getElementById("btn-auto-skill");
    autoBtn.textContent = save.autoSkill ? t.autoOn : t.autoOff;
    autoBtn.classList.toggle("active", save.autoSkill);
    renderPrepScreen();
    if (battle.active) renderSkillSlots();
  }

  // --------------------------------------------------------------------------
  // 11. EVENT BINDINGS & UNITY 3D WEBGL AUTO-DETECT
  // --------------------------------------------------------------------------
  document.getElementById("btn-start-battle").onclick = startBattle;
  document.getElementById("btn-result-prep").onclick = returnToPrep;
  document.getElementById("btn-result-next").onclick = startBattle;

  document.getElementById("btn-suggest-lower").onclick = () => {
    AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
    if (save.difficulty > 0) save.difficulty--;
    save.consecutiveDefeats = 0;
    persistSave();
    returnToPrep();
  };
  document.getElementById("btn-suggest-keep").onclick = () => {
    AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
    save.consecutiveDefeats = 0;
    persistSave();
    document.getElementById("diff-suggest-modal").classList.add("hidden");
  };

  document.querySelectorAll(".deploy-btn").forEach((btn) => {
    btn.onclick = () => deployShuSquad(btn.getAttribute("data-unit"));
  });

  document.getElementById("btn-auto-skill").onclick = () => {
    save.autoSkill = !save.autoSkill;
    persistSave();
    applyI18n();
  };

  function toggleQuitModal(show) {
    if (!battle.active || battle.over) return;
    battle.paused = show;
    document.getElementById("quit-modal").classList.toggle("hidden", !show);
  }
  document.getElementById("btn-esc-quit").onclick = () => toggleQuitModal(true);
  document.getElementById("btn-quit-no").onclick = () => toggleQuitModal(false);
  document.getElementById("btn-quit-yes").onclick = returnToPrep;

  document.getElementById("btn-lang").onclick = () => {
    save.lang = save.lang === "zh" ? "en" : "zh";
    persistSave();
    applyI18n();
  };

  document.getElementById("btn-fullscreen").onclick = () => {
    if (!document.fullscreenElement) document.documentElement.requestFullscreen?.().catch(() => {});
    else document.exitFullscreen?.().catch(() => {});
  };

  document.getElementById("btn-settings").onclick = () => {
    if (battle.active) battle.paused = true;
    refreshSettingsDifficultyUI();
    document.getElementById("settings-modal").classList.remove("hidden");
  };
  document.getElementById("btn-settings-close").onclick = () => {
    document.getElementById("settings-modal").classList.add("hidden");
    if (battle.active && document.getElementById("quit-modal").classList.contains("hidden")) {
      battle.paused = false;
    }
  };

  document.getElementById("vol-bgm").value = Math.round(save.bgmVol * 100);
  document.getElementById("vol-sfx").value = Math.round(save.sfxVol * 100);
  document.getElementById("vol-voice").value = Math.round(save.voiceVol * 100);
  document.getElementById("lbl-bgm").textContent = Math.round(save.bgmVol * 100) + "%";
  document.getElementById("lbl-sfx").textContent = Math.round(save.sfxVol * 100) + "%";
  document.getElementById("lbl-voice").textContent = Math.round(save.voiceVol * 100) + "%";

  document.getElementById("vol-bgm").oninput = (e) => {
    save.bgmVol = Number(e.target.value) / 100;
    document.getElementById("lbl-bgm").textContent = e.target.value + "%";
    AudioSys.applyVolumes();
    persistSave();
  };
  document.getElementById("vol-sfx").oninput = (e) => {
    save.sfxVol = Number(e.target.value) / 100;
    document.getElementById("lbl-sfx").textContent = e.target.value + "%";
    persistSave();
  };
  document.getElementById("vol-voice").oninput = (e) => {
    save.voiceVol = Number(e.target.value) / 100;
    document.getElementById("lbl-voice").textContent = e.target.value + "%";
    persistSave();
  };

  document.getElementById("btn-reset-save").onclick = () => {
    save = defaultSave();
    editingSlotIndex = -1;
    persistSave();
    document.getElementById("settings-modal").classList.add("hidden");
    returnToPrep();
    applyI18n();
  };

  // Upgrade clicks (with Max Level enforcement)
  document.getElementById("btn-upg-atk").onclick = () => {
    if (save.atkLv >= MAX_STAT_LV) return;
    const w = 80 * (save.atkLv + 1), i = 100 * (save.atkLv + 1);
    if (save.wood < w || save.iron < i) return;
    save.wood -= w; save.iron -= i; save.atkLv++;
    AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
    persistSave(); renderPrepScreen();
  };
  document.getElementById("btn-upg-def").onclick = () => {
    if (save.defLv >= MAX_STAT_LV) return;
    const w = 100 * (save.defLv + 1), i = 90 * (save.defLv + 1);
    if (save.wood < w || save.iron < i) return;
    save.wood -= w; save.iron -= i; save.defLv++;
    AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
    persistSave(); renderPrepScreen();
  };
  document.getElementById("btn-upg-hp").onclick = () => {
    if (save.hpLv >= MAX_STAT_LV) return;
    const w = 110 * (save.hpLv + 1), i = 70 * (save.hpLv + 1);
    if (save.wood < w || save.iron < i) return;
    save.wood -= w; save.iron -= i; save.hpLv++;
    AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
    persistSave(); renderPrepScreen();
  };
  document.getElementById("btn-upg-army").onclick = () => {
    if (save.armyLv >= MAX_ARMY_LV) return;
    const g = 150 * (save.armyLv + 1);
    if (save.gold < g) return;
    save.gold -= g; save.armyLv++;
    AudioSys.playSfx("assets/audio/sfx_ui_click.mp3", 30);
    persistSave(); renderPrepScreen();
  };

  // Keyboard shortcuts
  window.addEventListener("keydown", (e) => {
    if (e.key === "Escape") {
      if (!document.getElementById("diff-suggest-modal").classList.contains("hidden")) {
        document.getElementById("diff-suggest-modal").classList.add("hidden");
        return;
      }
      if (!document.getElementById("settings-modal").classList.contains("hidden")) {
        document.getElementById("btn-settings-close").click();
        return;
      }
      if (battle.active && !battle.over) {
        const isOpen = !document.getElementById("quit-modal").classList.contains("hidden");
        toggleQuitModal(!isOpen);
      }
      return;
    }
    if (!battle.active || battle.paused || battle.over) return;
    const k = e.key.toLowerCase();
    if (k === "q") triggerShuSkill(0);
    else if (k === "w") triggerShuSkill(1);
    else if (k === "e") triggerShuSkill(2);
    else if (k === "1") deployShuSquad("Cavalry");
    else if (k === "2") deployShuSquad("Shield");
    else if (k === "3") deployShuSquad("Archer");
    else if (k === "4") deployShuSquad("Spearman");
  });

  fetch("unity-webgl/index.html", { method: "HEAD" })
    .then((res) => {
      if (res.ok) document.getElementById("btn-unity-webgl").style.display = "inline-flex";
    })
    .catch(() => {});

  let lastTs = performance.now();
  function frame(ts) {
    const dt = Math.min(0.05, (ts - lastTs) / 1000);
    lastTs = ts;
    updateBattle(dt);
    drawScene();
    updateBattleHUD();
    requestAnimationFrame(frame);
  }

  applyI18n();
  requestAnimationFrame(frame);
})();
