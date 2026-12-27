using System;
using System.Collections.Generic;
using UnityEngine;

namespace JiangeTD
{
    public enum Faction
    {
        Wei = 0,
        Shu = 1
    }

    public enum UnitType
    {
        Cavalry = 0,   // 骑兵 HP 100
        Shield = 1,    // 盾兵 HP 200
        Archer = 2,    // 弓兵 HP 80
        Spearman = 3,  // 枪兵 HP 150
        SiegeRam = 4,  // 器械(攻城车) HP 1000
        General = 5    // 大将 HP 2000
    }

    public enum DifficultyLevel
    {
        Low = 0,     // 低 (标准 100% / 100%)
        Medium = 1,  // 中 (COC进阶电竞: 攻方 90%, 守方 110%)
        High = 2     // 高 (COC传奇321电竞: 攻方 80%, 守方 125%)
    }

    public enum BattleState
    {
        Preparation = 0,
        IntroEntrance = 1,
        CombatPreGate = 2,
        GateBreachedTransition = 3,
        CombatJiange = 4,
        Victory = 5,
        Defeat = 6
    }

    public enum PassiveEffectType
    {
        AllArmyAttackUp,          // 关羽 / 曹操: 全军攻击 +10%
        EnemyDefenseDown,         // 张飞: 敌军全体防御 -5%
        CavalrySpeedUp,           // 张辽: 骑兵移动速度 +10%
        SpearCavAttackSpeedUp,    // 赵云 / 夏侯渊: 枪骑/弓骑攻速 +10%
        DamageReductionAll,       // 诸葛亮 / 郭嘉: 全军/大将减伤 +10%
        CavalryCleaveUp,          // 马超: 骑兵伤害 +12%
        ArcherRangeAndAtkUp,      // 黄忠: 弓兵攻击与射程 +10%
        BalancedAtkDefUp,         // 姜维 / 徐晃: 全军攻防 +5%
        HighGroundAmbushDamageUp, // 魏延: 高处伏击伤害 +12%
        ChainSkillDamageUp,       // 庞统 / 司马懿: 技能伤害 +12%
        AllArmyMaxHpUp,           // 法正 / 张郃: 全军生命上限 +10%
        ThornsReflect,            // 夏侯惇: 受击反弹 8%
        SingleTargetFocusUp,      // 许褚: 单体伤害 +15%
        SiegeAndShieldGuard       // 典韦: 盾兵与器械免伤 +10%
    }

    public enum ActiveSkillPattern
    {
        DragonBladeSweep,   // 关羽: 过关斩将 (直线宽幅青龙刀气斩)
        ThunderRoarStun,    // 张飞: 当阳喝断 (大范围声波震击+眩晕破甲)
        SevenPierces,       // 赵云: 七进七出 (7段高速银枪穿梭连刺)
        RedCliffsFirestorm, // 诸葛亮: 火烧赤壁 (放火烧多名敌军+持续灼烧)
        CavalryStampede,    // 马超/张辽: 铁骑突袭斩
        SnipeHeavyTarget,   // 黄忠/夏侯渊: 烈弓狙击/箭雨
        TacticalDrain,      // 司马懿/姜维/庞统: 奇谋法阵/连锁火计
        BerserkShockwave,   // 夏侯惇/许褚/典韦/徐晃: 重武破阵横扫
        RallyAndHeal        // 曹操/法正/郭嘉/张郃/魏延: 战阵号令/回血护盾/奇袭
    }

    [Serializable]
    public class GeneralDefinition
    {
        public string id;
        public string displayName;
        public string displayNameEn;
        public string courtesyTitle;
        public string courtesyTitleEn;
        public Faction faction;
        public string portraitResource;
        public UnitType preferredTroop;

        public string activeSkillName;
        public string activeSkillNameEn;
        public string battleCry;
        public string battleCryEn;
        public string activeSkillDesc;
        public string activeSkillDescEn;
        public float cooldownSeconds = 10.0f;
        public ActiveSkillPattern skillPattern;
        public Color vfxPrimaryColor;
        public string skillSfxResource;
        public string skillVoiceResource;

        public string passiveSkillName;
        public string passiveSkillNameEn;
        public string passiveSkillDesc;
        public string passiveSkillDescEn;
        public PassiveEffectType passiveType;
        public float passiveValue;
        public int recruitGoldCost;

        public string GetName(bool en) => en && !string.IsNullOrEmpty(displayNameEn) ? displayNameEn : displayName;
        public string GetTitle(bool en) => en && !string.IsNullOrEmpty(courtesyTitleEn) ? courtesyTitleEn : courtesyTitle;
        public string GetActiveName(bool en) => en && !string.IsNullOrEmpty(activeSkillNameEn) ? activeSkillNameEn : activeSkillName;
        public string GetBattleCry(bool en) => en && !string.IsNullOrEmpty(battleCryEn) ? battleCryEn : battleCry;
        public string GetActiveDesc(bool en) => en && !string.IsNullOrEmpty(activeSkillDescEn) ? activeSkillDescEn : activeSkillDesc;
        public string GetPassiveName(bool en) => en && !string.IsNullOrEmpty(passiveSkillNameEn) ? passiveSkillNameEn : passiveSkillName;
        public string GetPassiveDesc(bool en) => en && !string.IsNullOrEmpty(passiveSkillDescEn) ? passiveSkillDescEn : passiveSkillDesc;
    }

    public struct LevelConfig
    {
        public int levelIndex;
        public int waveCount;
        public float enemyAtkMult;
        public float enemyHpMult;
        public float enemySpeedMult;
        public bool hasEliteTroops;
        public float resourceLootMult;
    }

    public static class CombatRules
    {
        public const float CityGateMaxHp = 20000f;
        public const float SiegeRamGateHitDamage = 2000f;
        public const int RequiredRamHitsToBreakGate = 10;
        public const float GateBreakScreenShakeDuration = 3.0f;
        public const float UniversalSkillCooldown = 10.0f;

        public static float GetBaseHp(UnitType type)
        {
            switch (type)
            {
                case UnitType.Cavalry:  return 100f;
                case UnitType.Shield:   return 200f;
                case UnitType.Archer:   return 80f;
                case UnitType.Spearman: return 150f;
                case UnitType.SiegeRam: return 4500f; // 覆铁重型攻城冲车 4500 HP
                case UnitType.General:  return 2000f;
                default:                return 100f;
            }
        }

        public static float GetBaseAttack(UnitType type)
        {
            switch (type)
            {
                case UnitType.Cavalry:  return 24f;
                case UnitType.Shield:   return 16f;
                case UnitType.Archer:   return 22f;
                case UnitType.Spearman: return 21f;
                case UnitType.SiegeRam: return 10f; // Against units minimal; against City Gate deals 2000 fixed!
                case UnitType.General:  return 68f;
                default:                return 18f;
            }
        }

        public static float GetBaseDefense(UnitType type)
        {
            switch (type)
            {
                case UnitType.Cavalry:  return 8f;
                case UnitType.Shield:   return 18f;
                case UnitType.Archer:   return 5f;
                case UnitType.Spearman: return 11f;
                case UnitType.SiegeRam: return 15f;
                case UnitType.General:  return 26f;
                default:                return 8f;
            }
        }

        public static float GetBaseMoveSpeed(UnitType type)
        {
            switch (type)
            {
                case UnitType.Cavalry:  return 4.4f;
                case UnitType.Shield:   return 2.3f;
                case UnitType.Archer:   return 2.6f;
                case UnitType.Spearman: return 2.7f;
                case UnitType.SiegeRam: return 1.85f;
                case UnitType.General:  return 3.6f;
                default:                return 2.5f;
            }
        }

        public static float GetBaseAttackRange(UnitType type, bool isOnHighCliff)
        {
            switch (type)
            {
                case UnitType.Archer:
                    return isOnHighCliff ? 15.5f : 8.2f;
                case UnitType.General:
                    return isOnHighCliff ? 18.5f : 3.2f; // 城楼与高崖大将超远距远程斩击/飞矢支援，确保覆盖城门内外敌军！
                case UnitType.Spearman:
                    return isOnHighCliff ? 13.0f : 2.3f; // 城墙/高崖枪兵投掷滚石飞矛远距伏击!
                case UnitType.Cavalry:
                    return 2.1f;
                case UnitType.Shield:
                    return 1.85f;
                case UnitType.SiegeRam:
                    return 2.9f;
                default:
                    return 2.0f;
            }
        }

        public static string GetUnitTypeChineseName(UnitType type)
        {
            switch (type)
            {
                case UnitType.Cavalry:  return "骑兵";
                case UnitType.Shield:   return "盾兵";
                case UnitType.Archer:   return "弓兵";
                case UnitType.Spearman: return "枪兵";
                case UnitType.SiegeRam: return "器械";
                case UnitType.General:  return "大将";
                default:                return "士兵";
            }
        }

        public static string GetUnitTypeName(UnitType type, bool en)
        {
            if (!en) return GetUnitTypeChineseName(type);
            switch (type)
            {
                case UnitType.Cavalry:  return "Cavalry";
                case UnitType.Shield:   return "Shield";
                case UnitType.Archer:   return "Archer";
                case UnitType.Spearman: return "Spear";
                case UnitType.SiegeRam: return "Siege";
                case UnitType.General:  return "General";
                default:                return "Troop";
            }
        }

        public static LevelConfig GetLevelConfig(int level)
        {
            switch (level)
            {
                case 2:
                    return new LevelConfig
                    {
                        levelIndex = 2,
                        waveCount = 4,
                        enemyAtkMult = 1.18f,
                        enemyHpMult = 1.15f,
                        enemySpeedMult = 1.15f,
                        hasEliteTroops = false,
                        resourceLootMult = 1.45f
                    };
                case 3:
                    return new LevelConfig
                    {
                        levelIndex = 3,
                        waveCount = 5,
                        enemyAtkMult = 1.38f,
                        enemyHpMult = 1.35f,
                        enemySpeedMult = 1.28f,
                        hasEliteTroops = true,
                        resourceLootMult = 2.00f
                    };
                default:
                    return new LevelConfig
                    {
                        levelIndex = 1,
                        waveCount = 3,
                        enemyAtkMult = 1.00f,
                        enemyHpMult = 1.00f,
                        enemySpeedMult = 1.00f,
                        hasEliteTroops = false,
                        resourceLootMult = 1.00f
                    };
            }
        }

        /// <summary>
        /// 《三国志·战略版》兵种克制关系：
        /// 骑兵 -> 盾兵 -> 弓兵 -> 枪兵 -> 骑兵 (克制 1.50x，被克 0.68x)
        /// 任意战斗兵种均克制 器械/攻城兵 (1.45x)，器械克制城墙
        /// </summary>
        public static float GetCounterMultiplier(UnitType attacker, UnitType defender)
        {
            if (defender == UnitType.SiegeRam && attacker != UnitType.SiegeRam)
                return 1.45f;
            if (attacker == UnitType.SiegeRam && defender != UnitType.SiegeRam)
                return 0.65f;

            if (attacker == UnitType.Cavalry && defender == UnitType.Shield)   return 1.50f;
            if (attacker == UnitType.Shield && defender == UnitType.Archer)    return 1.50f;
            if (attacker == UnitType.Archer && defender == UnitType.Spearman)  return 1.50f;
            if (attacker == UnitType.Spearman && defender == UnitType.Cavalry) return 1.50f;

            if (attacker == UnitType.Shield && defender == UnitType.Cavalry)   return 0.68f;
            if (attacker == UnitType.Archer && defender == UnitType.Shield)    return 0.68f;
            if (attacker == UnitType.Spearman && defender == UnitType.Archer)  return 0.68f;
            if (attacker == UnitType.Cavalry && defender == UnitType.Spearman) return 0.68f;

            return 1.00f;
        }

        /// <summary>
        /// Returns the exact counter unit type against an incoming enemy archetype.
        /// </summary>
        public static UnitType GetCounterUnitType(UnitType enemyType)
        {
            switch (enemyType)
            {
                case UnitType.Cavalry:  return UnitType.Spearman;
                case UnitType.Shield:   return UnitType.Cavalry;
                case UnitType.Archer:   return UnitType.Shield;
                case UnitType.Spearman: return UnitType.Archer;
                default:                return UnitType.Cavalry;
            }
        }

        /// <summary>
        /// Damage dealt to the Central City Gate per hit: SiegeRam deals 2000 (10 hits),
        /// regular combat troops also chip the gate for smaller damage!
        /// </summary>
        public static float GetTroopGateDamage(UnitType type)
        {
            switch (type)
            {
                case UnitType.SiegeRam: return SiegeRamGateHitDamage; // 2000
                case UnitType.General:  return 220f;
                case UnitType.Cavalry:  return 90f;
                case UnitType.Spearman: return 80f;
                case UnitType.Shield:   return 75f;
                case UnitType.Archer:   return 45f;
                default:                return 60f;
            }
        }

        /// <summary>
        /// 难度梯度修正：难度越高，敌军移动越快、生命值越厚、攻击力越高，同时战利品掉落越丰厚！
        /// </summary>
        public static void GetDifficultyEnemyScaling(
            DifficultyLevel level,
            out float enemyHpMult,
            out float enemyAtkMult,
            out float enemySpeedMult,
            out float lootMult)
        {
            switch (level)
            {
                case DifficultyLevel.Medium:
                    enemyHpMult = 1.30f;
                    enemyAtkMult = 1.25f;
                    enemySpeedMult = 1.18f;
                    lootMult = 1.4f;
                    break;
                case DifficultyLevel.High:
                    enemyHpMult = 1.65f;
                    enemyAtkMult = 1.50f;
                    enemySpeedMult = 1.35f;
                    lootMult = 1.9f;
                    break;
                default:
                    enemyHpMult = 1.00f;
                    enemyAtkMult = 1.00f;
                    enemySpeedMult = 1.00f;
                    lootMult = 1.0f;
                    break;
            }
        }

        /// <summary>
        /// Backwards-compatible difficulty multiplier accessor:
        /// attackerMult = enemy HP/ATK power scaling (increases with difficulty), defenderMult = 1.0f.
        /// </summary>
        public static void GetDifficultyMultipliers(DifficultyLevel level, out float attackerMult, out float defenderMult, out float lootMult)
        {
            GetDifficultyEnemyScaling(level, out float hpM, out float atkM, out _, out lootMult);
            attackerMult = (hpM + atkM) * 0.5f;
            defenderMult = 1.00f;
        }

        /// <summary>
        /// High win-rate recommended Shu Han generals for each campaign level (highlighted with red "推荐" badge).
        /// </summary>
        public static bool IsGeneralRecommendedForLevel(string generalId, int level)
        {
            if (string.IsNullOrEmpty(generalId)) return false;
            switch (level)
            {
                case 2:
                    return generalId == "shu_zhaoyun" || generalId == "shu_zhugeliang" || generalId == "shu_huangzhong";
                case 3:
                    return generalId == "shu_huangzhong" || generalId == "shu_jiangwei" || generalId == "shu_fazheng" || generalId == "shu_zhugeliang";
                default:
                    return generalId == "shu_guanyu" || generalId == "shu_zhangfei" || generalId == "shu_zhugeliang";
            }
        }

        public static string GetRecommendedReason(string generalId, int level, bool en)
        {
            if (!IsGeneralRecommendedForLevel(generalId, level)) return "";
            switch (level)
            {
                case 2:
                    return en ? "[Lv.2 Recommended · High Win-Rate vs Fast Siege]" : "【第2关推荐 · 高胜率克制疾行与攻城车】";
                case 3:
                    return en ? "[Lv.3 Recommended · High Win-Rate vs Elite Army]" : "【第3关推荐 · 高胜率克制精英曹军】";
                default:
                    return en ? "[Lv.1 Recommended · High Win-Rate Opening Lineup]" : "【第1关推荐 · 高胜率开荒铁三角】";
            }
        }
    }

    public static class GeneralDatabase
    {
        private static List<GeneralDefinition> _shuGenerals;
        private static List<GeneralDefinition> _weiGenerals;

        public static IReadOnlyList<GeneralDefinition> ShuGenerals
        {
            get
            {
                if (_shuGenerals == null) Init();
                return _shuGenerals;
            }
        }

        public static IReadOnlyList<GeneralDefinition> WeiGenerals
        {
            get
            {
                if (_weiGenerals == null) Init();
                return _weiGenerals;
            }
        }

        public static GeneralDefinition GetById(string id)
        {
            if (_shuGenerals == null) Init();
            foreach (var g in _shuGenerals) if (g.id == id) return g;
            foreach (var g in _weiGenerals) if (g.id == id) return g;
            return null;
        }

        private static void Init()
        {
            _shuGenerals = new List<GeneralDefinition>
            {
                new GeneralDefinition {
                    id = "shu_guanyu", displayName = "关羽", displayNameEn = "Guan Yu", courtesyTitle = "美髯公·武圣", courtesyTitleEn = "God of War", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_01_guanyu", preferredTroop = UnitType.Cavalry,
                    activeSkillName = "过关斩将", activeSkillNameEn = "Slay Through Gates", battleCry = "过关斩将！", battleCryEn = "Slay Through Five Gates!",
                    activeSkillDesc = "青龙偃月刀气横扫敌阵，对路径曹军造成巨额斩击伤害",
                    activeSkillDescEn = "Sweeps Green Dragon Blade aura across Wei ranks for massive slash damage",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.DragonBladeSweep,
                    vfxPrimaryColor = new Color(0.18f, 0.95f, 0.52f), skillSfxResource = "Audio/sfx_skill_guanyu", skillVoiceResource = "Audio/Voice/vo_shu_guanyu",
                    passiveSkillName = "威震华夏", passiveSkillNameEn = "Awe of Huaxia",
                    passiveSkillDesc = "增加己方全军队 10% 攻击力", passiveSkillDescEn = "Increases all allied army ATK by +10%",
                    passiveType = PassiveEffectType.AllArmyAttackUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "shu_zhangfei", displayName = "张飞", displayNameEn = "Zhang Fei", courtesyTitle = "万人敌·燕人", courtesyTitleEn = "Foe of Ten Thousand", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_02_zhangfei", preferredTroop = UnitType.Shield,
                    activeSkillName = "当阳喝断", activeSkillNameEn = "Roar of Dangyang", battleCry = "当阳喝断！", battleCryEn = "Thunder Roar at Dangyang!",
                    activeSkillDesc = "怒吼声波震荡山谷，重创周围曹军并造成 1.8 秒震慑眩晕",
                    activeSkillDescEn = "Sonic shockwave shatters nearby Wei troops and stuns them for 1.8s",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.ThunderRoarStun,
                    vfxPrimaryColor = new Color(1.0f, 0.76f, 0.22f), skillSfxResource = "Audio/sfx_skill_zhangfei", skillVoiceResource = "Audio/Voice/vo_shu_zhangfei",
                    passiveSkillName = "燕人咆哮", passiveSkillNameEn = "Yan Warcry",
                    passiveSkillDesc = "减少敌方全军队 5% 防御力", passiveSkillDescEn = "Reduces all enemy army DEF by 5%",
                    passiveType = PassiveEffectType.EnemyDefenseDown, passiveValue = 0.05f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "shu_zhaoyun", displayName = "赵云", displayNameEn = "Zhao Yun", courtesyTitle = "常山赵子龙", courtesyTitleEn = "Dragon of Changshan", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_03_zhaoyun", preferredTroop = UnitType.Spearman,
                    activeSkillName = "七进七出", activeSkillNameEn = "Seven-In Seven-Out", battleCry = "七进七出！", battleCryEn = "Seven Charges Unbroken!",
                    activeSkillDesc = "银龙亮银枪在敌阵高速穿梭突刺 7 次，无视 30% 防御",
                    activeSkillDescEn = "Pierces enemy ranks 7 times with Silver Dragon Spear, ignoring 30% DEF",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.SevenPierces,
                    vfxPrimaryColor = new Color(0.75f, 0.92f, 1.0f), skillSfxResource = "Audio/sfx_skill_zhaoyun", skillVoiceResource = "Audio/Voice/vo_shu_zhaoyun",
                    passiveSkillName = "一身是胆", passiveSkillNameEn = "Fearless Valor",
                    passiveSkillDesc = "增加己方枪兵与骑兵 10% 攻击速度", passiveSkillDescEn = "Increases allied Spearman & Cavalry ATK Speed by +10%",
                    passiveType = PassiveEffectType.SpearCavAttackSpeedUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "shu_zhugeliang", displayName = "诸葛亮", displayNameEn = "Zhuge Liang", courtesyTitle = "卧龙丞相", courtesyTitleEn = "Sleeping Dragon", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_04_zhugeliang", preferredTroop = UnitType.Archer,
                    activeSkillName = "火烧赤壁", activeSkillNameEn = "Fire of Red Cliffs", battleCry = "火烧赤壁！", battleCryEn = "Inferno of Red Cliffs!",
                    activeSkillDesc = "召唤烈焰天火引燃多名曹军士兵，造成爆发火伤与持续灼烧",
                    activeSkillDescEn = "Calls meteors to ignite multiple Wei soldiers with burst & burn damage",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RedCliffsFirestorm,
                    vfxPrimaryColor = new Color(1.0f, 0.34f, 0.08f), skillSfxResource = "Audio/sfx_skill_zhugeliang", skillVoiceResource = "Audio/Voice/vo_shu_zhugeliang",
                    passiveSkillName = "神机妙算", passiveSkillNameEn = "Divine Strategy",
                    passiveSkillDesc = "己方全军受到伤害降低 10%", passiveSkillDescEn = "Reduces all damage taken by allied army by 10%",
                    passiveType = PassiveEffectType.DamageReductionAll, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "shu_machao", displayName = "马超", displayNameEn = "Ma Chao", courtesyTitle = "锦马超·神威", courtesyTitleEn = "Splendid Ma Chao", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_05_machao", preferredTroop = UnitType.Cavalry,
                    activeSkillName = "铁骑驱驰", activeSkillNameEn = "Xiliang Stampede", battleCry = "西凉铁骑，杀！", battleCryEn = "Xiliang Cavalry, Charge!",
                    activeSkillDesc = "率领铁骑残影践踏山路敌群，造成范围冲击伤害",
                    activeSkillDescEn = "Tramples Wei formations on the mountain road with AoE shock damage",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.CavalryStampede,
                    vfxPrimaryColor = new Color(0.88f, 0.84f, 1.0f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_shu_machao",
                    passiveSkillName = "槊血纵横", passiveSkillNameEn = "Bloody Lance",
                    passiveSkillDesc = "增加己方骑兵 12% 伤害", passiveSkillDescEn = "Increases allied Cavalry damage by +12%",
                    passiveType = PassiveEffectType.CavalryCleaveUp, passiveValue = 0.12f, recruitGoldCost = 200
                },
                new GeneralDefinition {
                    id = "shu_huangzhong", displayName = "黄忠", displayNameEn = "Huang Zhong", courtesyTitle = "定军老将", courtesyTitleEn = "Veteran of Dingjun", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_06_huangzhong", preferredTroop = UnitType.Archer,
                    activeSkillName = "百步穿杨", activeSkillNameEn = "Deadeye Snipe", battleCry = "百步穿杨！", battleCryEn = "Never Misses a Shot!",
                    activeSkillDesc = "锁定敌方最高血量目标(优先攻城车/大将)射出破甲烈箭",
                    activeSkillDescEn = "Snipes highest-HP enemies (Siege Rams/Generals) with armor-piercing arrows",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.SnipeHeavyTarget,
                    vfxPrimaryColor = new Color(1.0f, 0.62f, 0.18f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_shu_huangzhong",
                    passiveSkillName = "定军扬威", passiveSkillNameEn = "Dingjun Might",
                    passiveSkillDesc = "增加己方弓兵 10% 攻击力与射程", passiveSkillDescEn = "Increases allied Archer ATK & Range by +10%",
                    passiveType = PassiveEffectType.ArcherRangeAndAtkUp, passiveValue = 0.10f, recruitGoldCost = 200
                },
                new GeneralDefinition {
                    id = "shu_jiangwei", displayName = "姜维", displayNameEn = "Jiang Wei", courtesyTitle = "麒麟儿·剑阁统帅", courtesyTitleEn = "Jiange Commander", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_07_jiangwei", preferredTroop = UnitType.Spearman,
                    activeSkillName = "义胆雄心", activeSkillNameEn = "Jiange Blade", battleCry = "死守剑阁，寸土不让！", battleCryEn = "Hold Jiange, Not One Step Back!",
                    activeSkillDesc = "剑阁统帅剑气爆发，打击多目标并削弱其攻防",
                    activeSkillDescEn = "Unleashes sword waves striking multiple foes and sapping their stats",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.TacticalDrain,
                    vfxPrimaryColor = new Color(0.32f, 0.90f, 0.68f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_shu_jiangwei",
                    passiveSkillName = "继志北伐", passiveSkillNameEn = "Northern Legacy",
                    passiveSkillDesc = "己方全军攻击与防御各提升 5%", passiveSkillDescEn = "Increases all allied army ATK & DEF by +5%",
                    passiveType = PassiveEffectType.BalancedAtkDefUp, passiveValue = 0.05f, recruitGoldCost = 250
                },
                new GeneralDefinition {
                    id = "shu_weiyan", displayName = "魏延", displayNameEn = "Wei Yan", courtesyTitle = "嗜血奇兵", courtesyTitleEn = "Fierce Vanguard", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_08_weiyan", preferredTroop = UnitType.Shield,
                    activeSkillName = "奇兵绝道", activeSkillNameEn = "Cliff Ambush", battleCry = "奇兵绝道，斩！", battleCryEn = "Ambush Strike, Cut Them Down!",
                    activeSkillDesc = "高崖奇兵突袭敌群造成重伤流血并恢复自身生命",
                    activeSkillDescEn = "High-cliff ambush cleave dealing heavy AoE damage and self-healing",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.BerserkShockwave,
                    vfxPrimaryColor = new Color(0.85f, 0.18f, 0.18f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_shu_weiyan",
                    passiveSkillName = "威谋靡亢", passiveSkillNameEn = "Highland Ambush",
                    passiveSkillDesc = "高处伏击平台上的蜀军伤害提高 12%", passiveSkillDescEn = "Increases High-Cliff & Wall Shu troops damage by +12%",
                    passiveType = PassiveEffectType.HighGroundAmbushDamageUp, passiveValue = 0.12f, recruitGoldCost = 250
                },
                new GeneralDefinition {
                    id = "shu_pangtong", displayName = "庞统", displayNameEn = "Pang Tong", courtesyTitle = "凤雏谋主", courtesyTitleEn = "Young Phoenix", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_09_pangtong", preferredTroop = UnitType.Archer,
                    activeSkillName = "连环火计", activeSkillNameEn = "Chain Inferno", battleCry = "铁索连环，俱焚！", battleCryEn = "Iron Chains, Burn Together!",
                    activeSkillDesc = "施放铁索连环火焰冲击波，在密集曹军之间弹射爆燃",
                    activeSkillDescEn = "Ignites chained firestorms bouncing across dense Wei formations",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RedCliffsFirestorm,
                    vfxPrimaryColor = new Color(0.95f, 0.45f, 0.15f), skillSfxResource = "Audio/sfx_skill_zhugeliang", skillVoiceResource = "Audio/Voice/vo_shu_pangtong",
                    passiveSkillName = "凤雏奇策", passiveSkillNameEn = "Phoenix Stratagem",
                    passiveSkillDesc = "己方主动技能伤害提高 12%", passiveSkillDescEn = "Increases all allied active skill damage by +12%",
                    passiveType = PassiveEffectType.ChainSkillDamageUp, passiveValue = 0.12f, recruitGoldCost = 300
                },
                new GeneralDefinition {
                    id = "shu_fazheng", displayName = "法正", displayNameEn = "Fa Zheng", courtesyTitle = "蜀汉辅翼", courtesyTitleEn = "Chief Strategist", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_10_fazheng", preferredTroop = UnitType.Shield,
                    activeSkillName = "以逸待劳", activeSkillNameEn = "Patient Rally", battleCry = "以逸待劳，固若金汤！", battleCryEn = "Stand Firm, Rally the Line!",
                    activeSkillDesc = "恢复己方全军生命值并加固防线士气",
                    activeSkillDescEn = "Restores 22% Max HP to all allied units and fortifies morale",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RallyAndHeal,
                    vfxPrimaryColor = new Color(0.45f, 0.95f, 0.55f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_shu_fazheng",
                    passiveSkillName = "定军谋略", passiveSkillNameEn = "Fortified Resolve",
                    passiveSkillDesc = "增加己方全军 10% 最大生命值", passiveSkillDescEn = "Increases all allied army Max HP by +10%",
                    passiveType = PassiveEffectType.AllArmyMaxHpUp, passiveValue = 0.10f, recruitGoldCost = 300
                }
            };

            _weiGenerals = new List<GeneralDefinition>
            {
                new GeneralDefinition {
                    id = "wei_caocao", displayName = "曹操", displayNameEn = "Cao Cao", courtesyTitle = "魏武帝·乱世奸雄", courtesyTitleEn = "Warlord of Wei", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_01_caocao", preferredTroop = UnitType.Cavalry,
                    activeSkillName = "天下归心", activeSkillNameEn = "Imperial Decree", battleCry = "周公吐哺，天下归心！", battleCryEn = "All Under Heaven Shall Yield!",
                    activeSkillDesc = "号令曹魏三军恢复生命并激昂突进", activeSkillDescEn = "Rallies Wei forces to recover HP and surge forward",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RallyAndHeal,
                    vfxPrimaryColor = new Color(0.55f, 0.45f, 1.0f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_wei_caocao",
                    passiveSkillName = "乱世奸雄", passiveSkillNameEn = "Hero of Chaos",
                    passiveSkillDesc = "增加曹魏全军 10% 攻击力", passiveSkillDescEn = "Increases Wei army ATK by +10%",
                    passiveType = PassiveEffectType.AllArmyAttackUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_zhangliao", displayName = "张辽", displayNameEn = "Zhang Liao", courtesyTitle = "威震逍遥津", courtesyTitleEn = "Terror of Xiaoyao", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_02_zhangliao", preferredTroop = UnitType.Cavalry,
                    activeSkillName = "突袭逍遥", activeSkillNameEn = "Xiaoyao Blitz", battleCry = "张文远在此，突袭！", battleCryEn = "Zhang Liao Strikes!",
                    activeSkillDesc = "双戟疾风突刺，重创前方拦路守军", activeSkillDescEn = "Twin halberd blitz smashing frontline defenders",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.CavalryStampede,
                    vfxPrimaryColor = new Color(0.32f, 0.72f, 1.0f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_wei_zhangliao",
                    passiveSkillName = "陷阵突击", passiveSkillNameEn = "Vanguard Assault",
                    passiveSkillDesc = "增加曹魏骑兵 10% 移动速度", passiveSkillDescEn = "Increases Wei Cavalry Move Speed by +10%",
                    passiveType = PassiveEffectType.CavalrySpeedUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_simayi", displayName = "司马懿", displayNameEn = "Sima Yi", courtesyTitle = "冢虎·鹰视狼顾", courtesyTitleEn = "Hidden Tiger", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_03_simayi", preferredTroop = UnitType.Archer,
                    activeSkillName = "鹰视狼顾", activeSkillNameEn = "Shadow Ambition", battleCry = "鹰视狼顾，奇谋噬心！", battleCryEn = "The Tiger Watches in Shadow!",
                    activeSkillDesc = "暗影法阵侵蚀高崖与前排蜀军并汲取兵力", activeSkillDescEn = "Dark sigil drains Shu defenders",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.TacticalDrain,
                    vfxPrimaryColor = new Color(0.62f, 0.25f, 0.95f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_wei_simayi",
                    passiveSkillName = "用武通神", passiveSkillNameEn = "Arcane Mastery",
                    passiveSkillDesc = "曹魏主动技能伤害提高 12%", passiveSkillDescEn = "Increases Wei skill damage by +12%",
                    passiveType = PassiveEffectType.ChainSkillDamageUp, passiveValue = 0.12f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_xiahoudun", displayName = "夏侯惇", displayNameEn = "Xiahou Dun", courtesyTitle = "独目苍狼", courtesyTitleEn = "One-Eyed Wolf", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_04_xiahoudun", preferredTroop = UnitType.Cavalry,
                    activeSkillName = "拔矢啖睛", activeSkillNameEn = "Crimson Wrath", battleCry = "父精母血，拔矢啖睛！", battleCryEn = "Unstoppable Crimson Fury!",
                    activeSkillDesc = "狂怒血枪横扫周围蜀军造成范围伤害", activeSkillDescEn = "Sweeps crimson spear in an AoE arc",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.BerserkShockwave,
                    vfxPrimaryColor = new Color(0.92f, 0.20f, 0.24f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_wei_xiahoudun",
                    passiveSkillName = "刚烈清俭", passiveSkillNameEn = "Unyielding",
                    passiveSkillDesc = "曹魏部队受击反弹 8% 近战伤害", passiveSkillDescEn = "Reflects 8% melee damage back to attackers",
                    passiveType = PassiveEffectType.ThornsReflect, passiveValue = 0.08f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_xuchu", displayName = "许褚", displayNameEn = "Xu Chu", courtesyTitle = "虎痴猛将", courtesyTitleEn = "Tiger Fool", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_05_xuchu", preferredTroop = UnitType.Shield,
                    activeSkillName = "裸衣血战", activeSkillNameEn = "Tiger Slam", battleCry = "虎痴许仲康，裸衣血战！", battleCryEn = "Face the Tiger of Wei!",
                    activeSkillDesc = "巨锤砸击震裂大地，重创面前守军", activeSkillDescEn = "Shatters the ground with a heavy warhammer",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.BerserkShockwave,
                    vfxPrimaryColor = new Color(0.95f, 0.55f, 0.15f), skillSfxResource = "Audio/sfx_skill_zhangfei", skillVoiceResource = "Audio/Voice/vo_wei_xuchu",
                    passiveSkillName = "虎痴锁敌", passiveSkillNameEn = "Locked Focus",
                    passiveSkillDesc = "对单一目标聚焦伤害提高 15%", passiveSkillDescEn = "Increases single-target damage by +15%",
                    passiveType = PassiveEffectType.SingleTargetFocusUp, passiveValue = 0.15f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_dianwei", displayName = "典韦", displayNameEn = "Dian Wei", courtesyTitle = "古之恶来", courtesyTitleEn = "Ancient Guardian", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_06_dianwei", preferredTroop = UnitType.Shield,
                    activeSkillName = "古之恶来", activeSkillNameEn = "Twin Halberd Whirl", battleCry = "古之恶来，谁敢近前！", battleCryEn = "None Shall Stand Before Me!",
                    activeSkillDesc = "双铁戟旋风斩杀周围敌兵并掩护攻城器械", activeSkillDescEn = "Whirlwind slash protecting nearby siege rams",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.BerserkShockwave,
                    vfxPrimaryColor = new Color(0.85f, 0.35f, 0.18f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_wei_dianwei",
                    passiveSkillName = "折冲死战", passiveSkillNameEn = "Siege Escort",
                    passiveSkillDesc = "曹魏盾兵与攻城器械免伤提高 10%", passiveSkillDescEn = "Grants +10% damage reduction to Wei Shields & Siege Rams",
                    passiveType = PassiveEffectType.SiegeAndShieldGuard, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_xiahouyuan", displayName = "夏侯渊", displayNameEn = "Xiahou Yuan", courtesyTitle = "疾行猎豹", courtesyTitleEn = "Swift Falcon", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_07_xiahouyuan", preferredTroop = UnitType.Archer,
                    activeSkillName = "虎步关右", activeSkillNameEn = "Gale Arrow Rain", battleCry = "虎步关右，神速破敌！", battleCryEn = "Swift as Lightning!",
                    activeSkillDesc = "向高崖伏击蜀军倾泻疾风连珠箭雨", activeSkillDescEn = "Fires rapid arrow volleys at high-HP defenders",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.SnipeHeavyTarget,
                    vfxPrimaryColor = new Color(0.40f, 0.85f, 1.0f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_wei_xiahouyuan",
                    passiveSkillName = "神速奔袭", passiveSkillNameEn = "Rapid March",
                    passiveSkillDesc = "曹魏弓骑部队攻击速度提高 10%", passiveSkillDescEn = "Increases Wei Archer & Cavalry ATK Speed by +10%",
                    passiveType = PassiveEffectType.SpearCavAttackSpeedUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_xuhuang", displayName = "徐晃", displayNameEn = "Xu Huang", courtesyTitle = "周亚夫之风", courtesyTitleEn = "Iron Discipline", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_08_xuhuang", preferredTroop = UnitType.Shield,
                    activeSkillName = "长驱直入", activeSkillNameEn = "Great Axe Cleave", battleCry = "长驱直入，破营拔寨！", battleCryEn = "Break Their Ranks!",
                    activeSkillDesc = "开山大斧劈斩前方敌阵，破除护甲防御", activeSkillDescEn = "Heavy battle-axe cleave breaking armor",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.DragonBladeSweep,
                    vfxPrimaryColor = new Color(0.88f, 0.72f, 0.32f), skillSfxResource = "Audio/sfx_skill_guanyu", skillVoiceResource = "Audio/Voice/vo_wei_xuhuang",
                    passiveSkillName = "亚夫之风", passiveSkillNameEn = "Strict Formation",
                    passiveSkillDesc = "曹魏全军攻防各提升 5%", passiveSkillDescEn = "Increases Wei ATK & DEF by +5%",
                    passiveType = PassiveEffectType.BalancedAtkDefUp, passiveValue = 0.05f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_zhanghe", displayName = "张郃", displayNameEn = "Zhang He", courtesyTitle = "巧变名将", courtesyTitleEn = "Master Tactician", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_09_zhanghe", preferredTroop = UnitType.Spearman,
                    activeSkillName = "巧变善阵", activeSkillNameEn = "Tactical Shift", battleCry = "巧变善阵，兵贵神速！", battleCryEn = "Adapt and Overwhelm!",
                    activeSkillDesc = "变阵强化周围曹军恢复力与突破能力", activeSkillDescEn = "Shifts formation to heal & empower Wei troops",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RallyAndHeal,
                    vfxPrimaryColor = new Color(0.38f, 0.65f, 0.98f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_wei_zhanghe",
                    passiveSkillName = "大戟统领", passiveSkillNameEn = "Halberdier Corps",
                    passiveSkillDesc = "增加曹魏全军 10% 生命上限", passiveSkillDescEn = "Increases Wei army Max HP by +10%",
                    passiveType = PassiveEffectType.AllArmyMaxHpUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_guojia", displayName = "郭嘉", displayNameEn = "Guo Jia", courtesyTitle = "鬼才奉孝", courtesyTitleEn = "Prodigy Strategist", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_10_guojia", preferredTroop = UnitType.Archer,
                    activeSkillName = "十胜十败", activeSkillNameEn = "Ten Victories", battleCry = "十胜十败，算无遗策！", battleCryEn = "Victory Was Foreseen!",
                    activeSkillDesc = "寒星奇策鼓舞魏军并治愈受损兵力", activeSkillDescEn = "Inspires Wei troops and restores HP",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RallyAndHeal,
                    vfxPrimaryColor = new Color(0.52f, 0.88f, 1.0f), skillSfxResource = "Audio/sfx_skill_generic", skillVoiceResource = "Audio/Voice/vo_wei_guojia",
                    passiveSkillName = "遗计定辽", passiveSkillNameEn = "Final Stratagem",
                    passiveSkillDesc = "曹魏全军受到伤害降低 10%", passiveSkillDescEn = "Reduces Wei army damage taken by 10%",
                    passiveType = PassiveEffectType.DamageReductionAll, passiveValue = 0.10f, recruitGoldCost = 0
                }
            };
        }
    }

    [Serializable]
    public class TerrainVec3
    {
        public float x;
        public float y;
        public float z;
        public Vector3 ToVector3() => new Vector3(x, y, z);
    }

    [Serializable]
    public class TerrainLayoutConfig
    {
        public TerrainVec3 weiCamp;
        public TerrainVec3 cityGate;
        public TerrainVec3 jiangeExit;
        public List<TerrainVec3> roadWaypoints = new List<TerrainVec3>();
        public List<TerrainVec3> mountainAmbushSlots = new List<TerrainVec3>();
        public List<TerrainVec3> gateTopHeroSlots = new List<TerrainVec3>();
        public List<TerrainVec3> cityWallSlots = new List<TerrainVec3>();
        public List<TerrainVec3> jiangeAmbushSlots = new List<TerrainVec3>();
        public List<TerrainVec3> groundGarrisonSlots = new List<TerrainVec3>();
    }
}
