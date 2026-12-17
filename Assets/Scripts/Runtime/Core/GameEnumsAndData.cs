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
        public string courtesyTitle;
        public Faction faction;
        public string portraitResource;
        public UnitType preferredTroop;

        public string activeSkillName;
        public string battleCry;
        public string activeSkillDesc;
        public float cooldownSeconds = 10.0f;
        public ActiveSkillPattern skillPattern;
        public Color vfxPrimaryColor;
        public string skillSfxResource;

        public string passiveSkillName;
        public string passiveSkillDesc;
        public PassiveEffectType passiveType;
        public float passiveValue;
        public int recruitGoldCost;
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
                case UnitType.SiegeRam: return 1000f;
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
                    return isOnHighCliff ? 11.5f : 8.2f;
                case UnitType.General:
                    return isOnHighCliff ? 9.5f : 3.2f;
                case UnitType.Spearman:
                    return isOnHighCliff ? 7.8f : 2.3f; // High cliff ambushers hurl javelins/boulders!
                case UnitType.Cavalry:
                    return 2.1f;
                case UnitType.Shield:
                    return 1.85f;
                case UnitType.SiegeRam:
                    return 2.8f;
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

        /// <summary>
        /// 《三国志·战略版》兵种克制关系：
        /// 骑兵 -> 盾兵 -> 弓兵 -> 枪兵 -> 骑兵 (克制 1.20x，被克 0.85x)
        /// 任意战斗兵种均克制 器械 (1.20x)
        /// </summary>
        public static float GetCounterMultiplier(UnitType attacker, UnitType defender)
        {
            if (defender == UnitType.SiegeRam && attacker != UnitType.SiegeRam)
                return 1.20f;
            if (attacker == UnitType.SiegeRam && defender != UnitType.SiegeRam)
                return 0.75f;

            if (attacker == UnitType.Cavalry && defender == UnitType.Shield)   return 1.20f;
            if (attacker == UnitType.Shield && defender == UnitType.Archer)    return 1.20f;
            if (attacker == UnitType.Archer && defender == UnitType.Spearman)  return 1.20f;
            if (attacker == UnitType.Spearman && defender == UnitType.Cavalry) return 1.20f;

            if (attacker == UnitType.Shield && defender == UnitType.Cavalry)   return 0.85f;
            if (attacker == UnitType.Archer && defender == UnitType.Shield)    return 0.85f;
            if (attacker == UnitType.Spearman && defender == UnitType.Archer)  return 0.85f;
            if (attacker == UnitType.Cavalry && defender == UnitType.Spearman) return 0.85f;

            return 1.00f;
        }

        /// <summary>
        /// COC 传奇/321电竞阶梯难度修正：攻击方(曹魏)属性降低，防守方(蜀汉)属性提高
        /// </summary>
        public static void GetDifficultyMultipliers(DifficultyLevel level, out float attackerMult, out float defenderMult, out float lootMult)
        {
            switch (level)
            {
                case DifficultyLevel.Low:
                    attackerMult = 1.00f;
                    defenderMult = 1.00f;
                    lootMult = 1.0f;
                    break;
                case DifficultyLevel.Medium:
                    attackerMult = 0.90f;
                    defenderMult = 1.10f;
                    lootMult = 1.3f;
                    break;
                case DifficultyLevel.High:
                    attackerMult = 0.80f;
                    defenderMult = 1.25f;
                    lootMult = 1.6f;
                    break;
                default:
                    attackerMult = 1.00f;
                    defenderMult = 1.00f;
                    lootMult = 1.0f;
                    break;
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
                    id = "shu_guanyu", displayName = "关羽", courtesyTitle = "美髯公·武圣", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_01_guanyu", preferredTroop = UnitType.Cavalry,
                    activeSkillName = "过关斩将", battleCry = "过关斩将！",
                    activeSkillDesc = "青龙偃月刀气横扫敌阵，对路径曹军造成巨额斩击伤害",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.DragonBladeSweep,
                    vfxPrimaryColor = new Color(0.18f, 0.95f, 0.52f), skillSfxResource = "Audio/sfx_skill_guanyu",
                    passiveSkillName = "威震华夏", passiveSkillDesc = "增加己方全军队 10% 攻击力",
                    passiveType = PassiveEffectType.AllArmyAttackUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "shu_zhangfei", displayName = "张飞", courtesyTitle = "万人敌·燕人", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_02_zhangfei", preferredTroop = UnitType.Shield,
                    activeSkillName = "当阳喝断", battleCry = "当阳喝断！",
                    activeSkillDesc = "怒吼声波震荡山谷，重创周围曹军并造成 1.8 秒震慑眩晕",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.ThunderRoarStun,
                    vfxPrimaryColor = new Color(1.0f, 0.76f, 0.22f), skillSfxResource = "Audio/sfx_skill_zhangfei",
                    passiveSkillName = "燕人咆哮", passiveSkillDesc = "减少敌方全军队 5% 防御力",
                    passiveType = PassiveEffectType.EnemyDefenseDown, passiveValue = 0.05f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "shu_zhaoyun", displayName = "赵云", courtesyTitle = "常山赵子龙", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_03_zhaoyun", preferredTroop = UnitType.Spearman,
                    activeSkillName = "七进七出", battleCry = "七进七出！",
                    activeSkillDesc = "银龙亮银枪在敌阵高速穿梭突刺 7 次，无视 30% 防御",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.SevenPierces,
                    vfxPrimaryColor = new Color(0.75f, 0.92f, 1.0f), skillSfxResource = "Audio/sfx_skill_zhaoyun",
                    passiveSkillName = "一身是胆", passiveSkillDesc = "增加己方枪兵与骑兵 10% 攻击速度",
                    passiveType = PassiveEffectType.SpearCavAttackSpeedUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "shu_zhugeliang", displayName = "诸葛亮", courtesyTitle = "卧龙丞相", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_04_zhugeliang", preferredTroop = UnitType.Archer,
                    activeSkillName = "火烧赤壁", battleCry = "火烧赤壁！",
                    activeSkillDesc = "召唤烈焰天火引燃多名曹军士兵，造成爆发火伤与持续灼烧",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RedCliffsFirestorm,
                    vfxPrimaryColor = new Color(1.0f, 0.34f, 0.08f), skillSfxResource = "Audio/sfx_skill_zhugeliang",
                    passiveSkillName = "神机妙算", passiveSkillDesc = "己方全军受到伤害降低 10%",
                    passiveType = PassiveEffectType.DamageReductionAll, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "shu_machao", displayName = "马超", courtesyTitle = "锦马超·神威", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_05_machao", preferredTroop = UnitType.Cavalry,
                    activeSkillName = "铁骑驱驰", battleCry = "西凉铁骑，杀！",
                    activeSkillDesc = "率领铁骑残影践踏山路敌群，造成范围冲击伤害",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.CavalryStampede,
                    vfxPrimaryColor = new Color(0.88f, 0.84f, 1.0f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "槊血纵横", passiveSkillDesc = "增加己方骑兵 12% 伤害",
                    passiveType = PassiveEffectType.CavalryCleaveUp, passiveValue = 0.12f, recruitGoldCost = 200
                },
                new GeneralDefinition {
                    id = "shu_huangzhong", displayName = "黄忠", courtesyTitle = "定军老将", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_06_huangzhong", preferredTroop = UnitType.Archer,
                    activeSkillName = "百步穿杨", battleCry = "百步穿杨！",
                    activeSkillDesc = "锁定敌方最高血量目标(优先攻城车/大将)射出破甲烈箭",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.SnipeHeavyTarget,
                    vfxPrimaryColor = new Color(1.0f, 0.62f, 0.18f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "定军扬威", passiveSkillDesc = "增加己方弓兵 10% 攻击力与射程",
                    passiveType = PassiveEffectType.ArcherRangeAndAtkUp, passiveValue = 0.10f, recruitGoldCost = 200
                },
                new GeneralDefinition {
                    id = "shu_jiangwei", displayName = "姜维", courtesyTitle = "麒麟儿·剑阁统帅", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_07_jiangwei", preferredTroop = UnitType.Spearman,
                    activeSkillName = "义胆雄心", battleCry = "死守剑阁，寸土不让！",
                    activeSkillDesc = "剑阁统帅剑气爆发，打击多目标并削弱其攻防",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.TacticalDrain,
                    vfxPrimaryColor = new Color(0.32f, 0.90f, 0.68f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "继志北伐", passiveSkillDesc = "己方全军攻击与防御各提升 5%",
                    passiveType = PassiveEffectType.BalancedAtkDefUp, passiveValue = 0.05f, recruitGoldCost = 250
                },
                new GeneralDefinition {
                    id = "shu_weiyan", displayName = "魏延", courtesyTitle = "嗜血奇兵", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_08_weiyan", preferredTroop = UnitType.Shield,
                    activeSkillName = "奇兵绝道", battleCry = "奇兵绝道，斩！",
                    activeSkillDesc = "高崖奇兵突袭敌群造成重伤流血并恢复自身生命",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.BerserkShockwave,
                    vfxPrimaryColor = new Color(0.85f, 0.18f, 0.18f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "威谋靡亢", passiveSkillDesc = "高处伏击平台上的蜀军伤害提高 12%",
                    passiveType = PassiveEffectType.HighGroundAmbushDamageUp, passiveValue = 0.12f, recruitGoldCost = 250
                },
                new GeneralDefinition {
                    id = "shu_pangtong", displayName = "庞统", courtesyTitle = "凤雏谋主", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_09_pangtong", preferredTroop = UnitType.Archer,
                    activeSkillName = "连环火计", battleCry = "铁索连环，俱焚！",
                    activeSkillDesc = "施放铁索连环火焰冲击波，在密集曹军之间弹射爆燃",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RedCliffsFirestorm,
                    vfxPrimaryColor = new Color(0.95f, 0.45f, 0.15f), skillSfxResource = "Audio/sfx_skill_zhugeliang",
                    passiveSkillName = "凤雏奇策", passiveSkillDesc = "己方主动技能伤害提高 12%",
                    passiveType = PassiveEffectType.ChainSkillDamageUp, passiveValue = 0.12f, recruitGoldCost = 300
                },
                new GeneralDefinition {
                    id = "shu_fazheng", displayName = "法正", courtesyTitle = "蜀汉辅翼", faction = Faction.Shu,
                    portraitResource = "Portraits/shu_10_fazheng", preferredTroop = UnitType.Shield,
                    activeSkillName = "以逸待劳", battleCry = "以逸待劳，固若金汤！",
                    activeSkillDesc = "恢复己方全军生命值并加固防线士气",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RallyAndHeal,
                    vfxPrimaryColor = new Color(0.45f, 0.95f, 0.55f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "定军谋略", passiveSkillDesc = "增加己方全军 10% 最大生命值",
                    passiveType = PassiveEffectType.AllArmyMaxHpUp, passiveValue = 0.10f, recruitGoldCost = 300
                }
            };

            _weiGenerals = new List<GeneralDefinition>
            {
                new GeneralDefinition {
                    id = "wei_caocao", displayName = "曹操", courtesyTitle = "魏武帝·乱世奸雄", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_01_caocao", preferredTroop = UnitType.Cavalry,
                    activeSkillName = "天下归心", battleCry = "周公吐哺，天下归心！",
                    activeSkillDesc = "号令曹魏三军恢复生命并激昂突进",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RallyAndHeal,
                    vfxPrimaryColor = new Color(0.55f, 0.45f, 1.0f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "乱世奸雄", passiveSkillDesc = "增加曹魏全军 10% 攻击力",
                    passiveType = PassiveEffectType.AllArmyAttackUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_zhangliao", displayName = "张辽", courtesyTitle = "威震逍遥津", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_02_zhangliao", preferredTroop = UnitType.Cavalry,
                    activeSkillName = "突袭逍遥", battleCry = "张文远在此，突袭！",
                    activeSkillDesc = "双戟疾风突刺，重创前方拦路守军",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.CavalryStampede,
                    vfxPrimaryColor = new Color(0.32f, 0.72f, 1.0f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "陷阵突击", passiveSkillDesc = "增加曹魏骑兵 10% 移动速度",
                    passiveType = PassiveEffectType.CavalrySpeedUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_simayi", displayName = "司马懿", courtesyTitle = "冢虎·鹰视狼顾", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_03_simayi", preferredTroop = UnitType.Archer,
                    activeSkillName = "鹰视狼顾", battleCry = "鹰视狼顾，奇谋噬心！",
                    activeSkillDesc = "暗影法阵侵蚀高崖与前排蜀军并汲取兵力",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.TacticalDrain,
                    vfxPrimaryColor = new Color(0.62f, 0.25f, 0.95f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "用武通神", passiveSkillDesc = "曹魏主动技能伤害提高 12%",
                    passiveType = PassiveEffectType.ChainSkillDamageUp, passiveValue = 0.12f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_xiahoudun", displayName = "夏侯惇", courtesyTitle = "独目苍狼", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_04_xiahoudun", preferredTroop = UnitType.Cavalry,
                    activeSkillName = "拔矢啖睛", battleCry = "父精母血，拔矢啖睛！",
                    activeSkillDesc = "狂怒血枪横扫周围蜀军造成范围伤害",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.BerserkShockwave,
                    vfxPrimaryColor = new Color(0.92f, 0.20f, 0.24f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "刚烈清俭", passiveSkillDesc = "曹魏部队受击反弹 8% 近战伤害",
                    passiveType = PassiveEffectType.ThornsReflect, passiveValue = 0.08f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_xuchu", displayName = "许褚", courtesyTitle = "虎痴猛将", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_05_xuchu", preferredTroop = UnitType.Shield,
                    activeSkillName = "裸衣血战", battleCry = "虎痴许仲康，裸衣血战！",
                    activeSkillDesc = "巨锤砸击震裂大地，重创面前守军",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.BerserkShockwave,
                    vfxPrimaryColor = new Color(0.95f, 0.55f, 0.15f), skillSfxResource = "Audio/sfx_skill_zhangfei",
                    passiveSkillName = "虎痴锁敌", passiveSkillDesc = "对单一目标聚焦伤害提高 15%",
                    passiveType = PassiveEffectType.SingleTargetFocusUp, passiveValue = 0.15f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_dianwei", displayName = "典韦", courtesyTitle = "古之恶来", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_06_dianwei", preferredTroop = UnitType.Shield,
                    activeSkillName = "古之恶来", battleCry = "古之恶来，谁敢近前！",
                    activeSkillDesc = "双铁戟旋风斩杀周围敌兵并掩护攻城器械",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.BerserkShockwave,
                    vfxPrimaryColor = new Color(0.85f, 0.35f, 0.18f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "折冲死战", passiveSkillDesc = "曹魏盾兵与攻城器械免伤提高 10%",
                    passiveType = PassiveEffectType.SiegeAndShieldGuard, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_xiahouyuan", displayName = "夏侯渊", courtesyTitle = "疾行猎豹", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_07_xiahouyuan", preferredTroop = UnitType.Archer,
                    activeSkillName = "虎步关右", battleCry = "虎步关右，神速破敌！",
                    activeSkillDesc = "向高崖伏击蜀军倾泻疾风连珠箭雨",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.SnipeHeavyTarget,
                    vfxPrimaryColor = new Color(0.40f, 0.85f, 1.0f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "神速奔袭", passiveSkillDesc = "曹魏弓骑部队攻击速度提高 10%",
                    passiveType = PassiveEffectType.SpearCavAttackSpeedUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_xuhuang", displayName = "徐晃", courtesyTitle = "周亚夫之风", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_08_xuhuang", preferredTroop = UnitType.Shield,
                    activeSkillName = "长驱直入", battleCry = "长驱直入，破营拔寨！",
                    activeSkillDesc = "开山大斧劈斩前方敌阵，破除护甲防御",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.DragonBladeSweep,
                    vfxPrimaryColor = new Color(0.88f, 0.72f, 0.32f), skillSfxResource = "Audio/sfx_skill_guanyu",
                    passiveSkillName = "亚夫之风", passiveSkillDesc = "曹魏全军攻防各提升 5%",
                    passiveType = PassiveEffectType.BalancedAtkDefUp, passiveValue = 0.05f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_zhanghe", displayName = "张郃", courtesyTitle = "巧变名将", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_09_zhanghe", preferredTroop = UnitType.Spearman,
                    activeSkillName = "巧变善阵", battleCry = "巧变善阵，兵贵神速！",
                    activeSkillDesc = "变阵强化周围曹军恢复力与突破能力",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RallyAndHeal,
                    vfxPrimaryColor = new Color(0.38f, 0.65f, 0.98f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "大戟统领", passiveSkillDesc = "增加曹魏全军 10% 生命上限",
                    passiveType = PassiveEffectType.AllArmyMaxHpUp, passiveValue = 0.10f, recruitGoldCost = 0
                },
                new GeneralDefinition {
                    id = "wei_guojia", displayName = "郭嘉", courtesyTitle = "鬼才奉孝", faction = Faction.Wei,
                    portraitResource = "Portraits/wei_10_guojia", preferredTroop = UnitType.Archer,
                    activeSkillName = "十胜十败", battleCry = "十胜十败，算无遗策！",
                    activeSkillDesc = "寒星奇策鼓舞魏军并治愈受损兵力",
                    cooldownSeconds = 10f, skillPattern = ActiveSkillPattern.RallyAndHeal,
                    vfxPrimaryColor = new Color(0.52f, 0.88f, 1.0f), skillSfxResource = "Audio/sfx_skill_generic",
                    passiveSkillName = "遗计定辽", passiveSkillDesc = "曹魏全军受到伤害降低 10%",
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
        public List<TerrainVec3> jiangeAmbushSlots = new List<TerrainVec3>();
        public List<TerrainVec3> groundGarrisonSlots = new List<TerrainVec3>();
    }
}
