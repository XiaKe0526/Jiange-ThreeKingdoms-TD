using NUnit.Framework;
using UnityEngine;

namespace JiangeTD.Tests.EditMode
{
    public class JiangeEditModeTests
    {
        [Test]
        public void Test01_ExactUnitAndCityGateBaseHpAndRamDamage()
        {
            // 骑兵100，盾兵200，弓兵80，枪兵150，器械1000，大将2000，城门2w，攻城车每下扣2000血，10下破门
            Assert.AreEqual(100f, CombatRules.GetBaseHp(UnitType.Cavalry), "骑兵基础血量必须为100");
            Assert.AreEqual(200f, CombatRules.GetBaseHp(UnitType.Shield), "盾兵基础血量必须为200");
            Assert.AreEqual(80f, CombatRules.GetBaseHp(UnitType.Archer), "弓兵基础血量必须为80");
            Assert.AreEqual(150f, CombatRules.GetBaseHp(UnitType.Spearman), "枪兵基础血量必须为150");
            Assert.AreEqual(4500f, CombatRules.GetBaseHp(UnitType.SiegeRam), "重甲器械(攻城车)基础血量已强化为4500");
            Assert.AreEqual(2000f, CombatRules.GetBaseHp(UnitType.General), "大将基础血量必须为2000");
            Assert.AreEqual(20000f, CombatRules.CityGateMaxHp, "城门基础血量必须为20000");
            Assert.AreEqual(2000f, CombatRules.SiegeRamGateHitDamage, "攻城车每次攻击城门必须扣2000血");
            Assert.AreEqual(10, Mathf.RoundToInt(CombatRules.CityGateMaxHp / CombatRules.SiegeRamGateHitDamage), "必须恰好10下攻破城门");
            Assert.AreEqual(3.0f, CombatRules.GateBreakScreenShakeDuration, "破门震屏必须为3秒");
        }

        [Test]
        public void Test02_ThreeKingdomsStrategyCounterRelationships()
        {
            // 三国志战略版克制循环：骑 -> 盾 -> 弓 -> 枪 -> 骑，且全战兵克制器械
            Assert.Greater(CombatRules.GetCounterMultiplier(UnitType.Cavalry, UnitType.Shield), 1.0f);
            Assert.Greater(CombatRules.GetCounterMultiplier(UnitType.Shield, UnitType.Archer), 1.0f);
            Assert.Greater(CombatRules.GetCounterMultiplier(UnitType.Archer, UnitType.Spearman), 1.0f);
            Assert.Greater(CombatRules.GetCounterMultiplier(UnitType.Spearman, UnitType.Cavalry), 1.0f);

            Assert.Less(CombatRules.GetCounterMultiplier(UnitType.Shield, UnitType.Cavalry), 1.0f);
            Assert.Less(CombatRules.GetCounterMultiplier(UnitType.Archer, UnitType.Shield), 1.0f);
            Assert.Less(CombatRules.GetCounterMultiplier(UnitType.Spearman, UnitType.Archer), 1.0f);
            Assert.Less(CombatRules.GetCounterMultiplier(UnitType.Cavalry, UnitType.Spearman), 1.0f);

            Assert.Greater(CombatRules.GetCounterMultiplier(UnitType.Cavalry, UnitType.SiegeRam), 1.0f);
            Assert.Greater(CombatRules.GetCounterMultiplier(UnitType.Shield, UnitType.SiegeRam), 1.0f);
            Assert.Greater(CombatRules.GetCounterMultiplier(UnitType.Archer, UnitType.SiegeRam), 1.0f);
            Assert.Greater(CombatRules.GetCounterMultiplier(UnitType.Spearman, UnitType.SiegeRam), 1.0f);
        }

        [Test]
        public void Test03_DifficultyScaling_HigherDifficulty_StrongerFasterEnemies()
        {
            CombatRules.GetDifficultyEnemyScaling(DifficultyLevel.Low, out float lowHp, out float lowAtk, out float lowSpd, out float lowLoot);
            CombatRules.GetDifficultyEnemyScaling(DifficultyLevel.Medium, out float medHp, out float medAtk, out float medSpd, out float medLoot);
            CombatRules.GetDifficultyEnemyScaling(DifficultyLevel.High, out float highHp, out float highAtk, out float highSpd, out float highLoot);

            Assert.AreEqual(1.0f, lowHp, 0.001f);
            Assert.AreEqual(1.0f, lowAtk, 0.001f);
            Assert.AreEqual(1.0f, lowSpd, 0.001f);

            Assert.Greater(medHp, lowHp, "中难度敌军生命应更高");
            Assert.Greater(medAtk, lowAtk, "中难度敌军攻击应更高");
            Assert.Greater(medSpd, lowSpd, "中难度敌军移速应更快");
            Assert.Greater(medLoot, lowLoot, "中难度掉落应更高");

            Assert.Greater(highHp, medHp, "高难度敌军生命应进一步提高");
            Assert.Greater(highAtk, medAtk, "高难度敌军攻击应进一步提高");
            Assert.Greater(highSpd, medSpd, "高难度敌军移速应进一步提高");
            Assert.Greater(highLoot, medLoot, "高难度掉落应进一步提高");
        }

        [Test]
        public void Test04_TwentyGenerals_Skills_Passives_BattleCries_And2DPortraits()
        {
            Assert.AreEqual(10, GeneralDatabase.ShuGenerals.Count, "蜀汉必须有10名大将");
            Assert.AreEqual(10, GeneralDatabase.WeiGenerals.Count, "曹魏必须有10名大将");

            foreach (var g in GeneralDatabase.ShuGenerals)
            {
                Assert.AreEqual(10.0f, g.cooldownSeconds, 0.001f, $"{g.displayName} CD必须为10秒");
                Assert.IsNotNull(Resources.Load<Texture2D>(g.portraitResource), $"缺失2D立绘: {g.portraitResource}");
                Assert.IsFalse(string.IsNullOrEmpty(g.skillVoiceResource), $"{g.displayName} 缺少配音槽位路径");
                Assert.IsNotNull(Resources.Load<AudioClip>(g.skillVoiceResource), $"缺失武将中文配音文件: {g.skillVoiceResource}");
            }
            foreach (var g in GeneralDatabase.WeiGenerals)
            {
                Assert.AreEqual(10.0f, g.cooldownSeconds, 0.001f, $"{g.displayName} CD必须为10秒");
                Assert.IsNotNull(Resources.Load<Texture2D>(g.portraitResource), $"缺失2D立绘: {g.portraitResource}");
                Assert.IsFalse(string.IsNullOrEmpty(g.skillVoiceResource), $"{g.displayName} 缺少配音槽位路径");
                Assert.IsNotNull(Resources.Load<AudioClip>(g.skillVoiceResource), $"缺失武将中文配音文件: {g.skillVoiceResource}");
            }

            // 校验指定武将技能与台词
            var guanyu = GeneralDatabase.GetById("shu_guanyu");
            Assert.AreEqual(PassiveEffectType.AllArmyAttackUp, guanyu.passiveType);
            Assert.AreEqual(0.10f, guanyu.passiveValue, 0.001f);
            StringAssert.Contains("过关斩将", guanyu.battleCry);

            var zhangfei = GeneralDatabase.GetById("shu_zhangfei");
            Assert.AreEqual(PassiveEffectType.EnemyDefenseDown, zhangfei.passiveType);
            Assert.AreEqual(0.05f, zhangfei.passiveValue, 0.001f);
            StringAssert.Contains("当阳喝断", zhangfei.battleCry);

            var zhaoyun = GeneralDatabase.GetById("shu_zhaoyun");
            StringAssert.Contains("七进七出", zhaoyun.battleCry);

            var zhuge = GeneralDatabase.GetById("shu_zhugeliang");
            Assert.AreEqual(ActiveSkillPattern.RedCliffsFirestorm, zhuge.skillPattern);
            StringAssert.Contains("火烧赤壁", zhuge.battleCry);

            var zhangliao = GeneralDatabase.GetById("wei_zhangliao");
            Assert.AreEqual(PassiveEffectType.CavalrySpeedUp, zhangliao.passiveType);
            Assert.AreEqual(0.10f, zhangliao.passiveValue, 0.001f);

            // 随机出3个曹魏大将不重复
            var randomWei = PlayerProgressionManager.PickRandomThreeWeiGenerals(12345);
            Assert.AreEqual(3, randomWei.Count);
            Assert.AreNotEqual(randomWei[0].id, randomWei[1].id);
            Assert.AreNotEqual(randomWei[1].id, randomWei[2].id);
            Assert.AreNotEqual(randomWei[0].id, randomWei[2].id);
        }

        [Test]
        public void Test05_AllBlender3DModels_Flags_Fonts_AndAudioClipsPresent()
        {
            string[] models =
            {
                "Models/Terrain_JiangePass",
                "Models/Prop_CityGate",
                "Models/Prop_Flag_Wei",
                "Models/Prop_Flag_Shu",
                "Models/Prop_Barricade_Juma",
                "Models/Prop_Decor_BattleArmor",
                "Models/Prop_Decor_FallenFlag",
                "Models/Unit_Cavalry",
                "Models/Unit_Shield",
                "Models/Unit_Archer",
                "Models/Unit_Spearman",
                "Models/Unit_SiegeRam",
                "Models/Unit_General"
            };
            foreach (var m in models)
            {
                Assert.IsNotNull(Resources.Load<GameObject>(m), $"缺失Blender导出3D模型: {m}");
            }

            Assert.IsNotNull(Resources.Load<Texture2D>("Textures/flag_wei"), "缺失魏军旗贴图");
            Assert.IsNotNull(Resources.Load<Texture2D>("Textures/flag_shu"), "缺失蜀军旗贴图");
            Assert.IsNotNull(Resources.Load<Font>("Fonts/TitleCalligraphy"), "缺失书法标题字体");
            Assert.IsNotNull(Resources.Load<Font>("Fonts/BodyOrientalSerif"), "缺失国风正文字体");

            string[] audioClips =
            {
                "Audio/bgm_jiange_war",
                "Audio/bgm_jiange_climax",
                "Audio/bgm_victory_triumph",
                "Audio/bgm_defeat_elegy",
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
            foreach (var a in audioClips)
            {
                Assert.IsNotNull(Resources.Load<AudioClip>(a), $"缺失音频资源: {a}");
            }
        }

        [Test]
        public void Test06_LootDrop_Upgrades_Recruitment_AndKeybindCustomization()
        {
            bool hadBackup = PlayerPrefs.HasKey(PlayerProgressionManager.SavePrefKey);
            string backupJson = hadBackup ? PlayerPrefs.GetString(PlayerProgressionManager.SavePrefKey) : null;

            var go = new GameObject("TempProgTest");
            var prog = go.AddComponent<PlayerProgressionManager>();
            prog.ResetToFreshDefault();

            // Verify clean defaults: Level 1, maxUnlockedLevel 1, Q/W/E hotkeys, and 3 EMPTY top general slots!
            Assert.AreEqual(1, prog.State.currentLevel, "默认关卡必须从 Level 1 开始");
            Assert.AreEqual(1, prog.State.maxUnlockedLevel, "默认仅解锁 Level 1");
            Assert.AreEqual(0, prog.GetDeployedGeneralCount(), "默认上方3个大将出战槽位应为空");
            Assert.AreEqual(KeyCode.Q, prog.State.keyBindings.skill1Key, "第一位大将默认按键必须为 Q");
            Assert.AreEqual(KeyCode.W, prog.State.keyBindings.skill2Key, "第二位大将默认按键必须为 W");
            Assert.AreEqual(KeyCode.E, prog.State.keyBindings.skill3Key, "第三位大将默认按键必须为 E");

            // Verify dragging/assigning & swapping slot 0 <-> slot 2!
            Assert.IsTrue(prog.AssignShuGeneralToSlot(0, "shu_guanyu"));
            Assert.IsTrue(prog.AssignShuGeneralToSlot(2, "shu_zhugeliang"));
            Assert.IsTrue(prog.SwapShuGeneralSlots(0, 2));
            Assert.AreEqual("shu_zhugeliang", prog.State.selectedShuGenerals[0]);
            Assert.AreEqual("shu_guanyu", prog.State.selectedShuGenerals[2]);

            // Verify 5 consecutive defeats tracking
            for (int d = 0; d < 5; d++) prog.RecordDefeat();
            Assert.AreEqual(5, prog.State.consecutiveDefeats);

            int startWood = prog.State.wood;
            int startIron = prog.State.iron;
            int startGold = prog.State.gold;

            var loot = prog.AwardVictoryLoot(DifficultyLevel.Medium, 1);
            Assert.Greater(loot.wood, 0);
            Assert.Greater(loot.iron, 0);
            Assert.Greater(loot.gold, 0);
            Assert.AreEqual(startWood + loot.wood, prog.State.wood);
            Assert.AreEqual(startIron + loot.iron, prog.State.iron);
            Assert.AreEqual(startGold + loot.gold, prog.State.gold);
            Assert.AreEqual(2, prog.State.maxUnlockedLevel, "通关第1关后应解锁第2关");

            prog.AwardVictoryLoot(DifficultyLevel.Medium, 2);
            Assert.AreEqual(3, prog.State.maxUnlockedLevel, "通关第2关后应解锁第3关");

            Assert.IsTrue(prog.TryUpgradeAttack(), "木材与铁应能升级军队攻击");
            Assert.IsTrue(prog.TryUpgradeDefense(), "木材与铁应能升级军队防御");
            Assert.IsTrue(prog.TryUpgradeHealth(), "木材与铁应能升级军队生命");
            Assert.IsTrue(prog.TryRecruitGeneral("shu_machao"), "金币应能招募新大将马超");
            Assert.IsTrue(prog.IsGeneralUnlocked("shu_machao"));
            Assert.IsTrue(prog.TryExpandArmyCount(), "金币应能扩充军队数量");

            prog.State.keyBindings.skill1Key = KeyCode.Alpha1;
            prog.Save();
            Assert.AreEqual(KeyCode.Alpha1, prog.State.keyBindings.skill1Key);

            Object.DestroyImmediate(go);

            // Restore real PlayerPrefs so EditMode tests NEVER overwrite default Q keybind or Level 1!
            if (hadBackup && !string.IsNullOrEmpty(backupJson))
                PlayerPrefs.SetString(PlayerProgressionManager.SavePrefKey, backupJson);
            else
                PlayerPrefs.DeleteKey(PlayerProgressionManager.SavePrefKey);
            PlayerPrefs.Save();
        }
    }
}
