using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JiangeTD.Tests.PlayMode
{
    public class JiangePlayModeTests
    {
        private GameObject _rootObj;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1.0f;
            _rootObj = new GameObject("PlayTestGameRoot");
            _rootObj.AddComponent<GameBootstrapper>();
            yield return null;
            PlayerProgressionManager.Instance.ResetToFreshDefault();
            BattleManager.Instance.EnsureSceneEnvironmentInitialized();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1.0f;
            if (BattleManager.Instance != null)
            {
                BattleManager.Instance.ClearAllUnits();
                if (BattleManager.Instance.TerrainObject != null)
                    Object.DestroyImmediate(BattleManager.Instance.TerrainObject);
                if (BattleManager.Instance.CityGate != null)
                    Object.DestroyImmediate(BattleManager.Instance.CityGate.gameObject);
            }
            if (PlayerProgressionManager.Instance != null)
                Object.DestroyImmediate(PlayerProgressionManager.Instance.gameObject);
            if (_rootObj != null) Object.DestroyImmediate(_rootObj);
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(cam.gameObject);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayTest01_BattlefieldSpatialLayout_BgmAudio_AndSettingsUI()
        {
            var bm = BattleManager.Instance;
            Assert.IsNotNull(bm.TerrainObject, "Blender地形未实例化");
            Assert.IsNotNull(bm.CityGate, "中路城门未实例化");

            // 最左边曹魏营地 -> 中间城门 -> 右边剑阁
            Assert.Less(bm.WeiCampWorldPos.x, -30f, "曹魏军团营地必须在最左边");
            Assert.AreEqual(0f, bm.CityGateWorldPos.x, 0.5f, "城门必须立在游戏画面正中间(X≈0)");
            Assert.Greater(bm.JiangeExitWorldPos.x, 34f, "剑阁终点必须在右侧");

            // 验证山路弯弯绕绕 (Z坐标呈现明显S形蜿蜒起伏)
            float minRoadZ = float.MaxValue, maxRoadZ = float.MinValue;
            foreach (var wp in bm.RoadWaypoints)
            {
                if (wp.x < 0f)
                {
                    minRoadZ = Mathf.Min(minRoadZ, wp.z);
                    maxRoadZ = Mathf.Max(maxRoadZ, wp.z);
                }
            }
            Assert.Greater(maxRoadZ - minRoadZ, 8.0f, "山路必须呈现弯弯绕绕的S形曲线");

            // 验证蜀军高处伏击台高度
            Assert.GreaterOrEqual(bm.MountainAmbushSlots.Count, 4);
            foreach (var slot in bm.MountainAmbushSlots)
            {
                Assert.GreaterOrEqual(slot.y, 3.5f, "蜀军山路伏击台必须位于高处悬崖");
            }

            // 验证背景音乐BGM与音量调节、键位设置
            Assert.IsNotNull(AudioManager.Instance.BgmAudioSource.clip, "BGM音频未挂载");
            AudioManager.Instance.ApplySettings(0.45f, 0.65f);
            Assert.AreEqual(0.45f, AudioManager.Instance.BgmAudioSource.volume, 0.01f);

            JiangeUIManager.Instance.ApplyNewKeybind("skill2", KeyCode.Alpha2);
            Assert.AreEqual(KeyCode.Alpha2, PlayerProgressionManager.Instance.State.keyBindings.skill2Key);

            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayTest02_ZeroClipping_GroundContact_Flags_AndClosedGateBarrier()
        {
            var bm = BattleManager.Instance;
            bm.ClearAllUnits();

            // 逐个生成全部兵种+双方旗帜，严格校验模型底部与地面0穿模
            UnitType[] allTypes =
            {
                UnitType.Cavalry, UnitType.Shield, UnitType.Archer,
                UnitType.Spearman, UnitType.SiegeRam, UnitType.General
            };

            var spawned = new List<UnitController>();
            for (int i = 0; i < allTypes.Length; i++)
            {
                Vector3 pos = new Vector3(-24f + i * 2.4f, 0f, bm.RoadWaypoints[10].z);
                var gDef = allTypes[i] == UnitType.General ? GeneralDatabase.WeiGenerals[0] : null;
                var u = bm.SpawnSingleUnit(Faction.Wei, allTypes[i], pos, false, false, 0f, 1.0f, gDef);
                spawned.Add(u);
            }

            // 高台蜀军伏兵校验
            Vector3 highPos = bm.MountainAmbushSlots[0];
            var highShu = bm.SpawnSingleUnit(Faction.Shu, UnitType.Archer, highPos, true, true, 0f, 1.0f);
            spawned.Add(highShu);

            yield return new WaitForSeconds(0.45f);

            foreach (var u in spawned)
            {
                // 校验双方军队都挂有旗帜
                Transform flag = u.transform.Find("ArmyFactionBanner");
                Assert.IsNotNull(flag, $"{u.name} 缺少阵营战旗");

                // 校验3D模型底部严丝合缝贴合地面，无陷入地下穿模！
                Transform vis = u.transform.Find("Visual3DModel");
                Assert.IsNotNull(vis);
                var renderers = vis.GetComponentsInChildren<Renderer>();
                Bounds b = renderers[0].bounds;
                for (int r = 1; r < renderers.Length; r++) b.Encapsulate(renderers[r].bounds);
                Assert.GreaterOrEqual(b.min.y, u.GroundElevationY - 0.05f, $"{u.name} 发生了地面下陷穿模 (minY={b.min.y}, ground={u.GroundElevationY})");
                Assert.LessOrEqual(b.min.y, u.GroundElevationY + 0.15f, $"{u.name} 悬空过高");
            }

            // 校验拥挤行军与未破城门拦截：无单位重叠穿模、无穿门而过
            bm.ClearAllUnits();
            Vector3 nearGate = new Vector3(-3.2f, 0f, 0f);
            var crowded = new List<UnitController>();
            for (int k = 0; k < 5; k++)
            {
                var cu = bm.SpawnSingleUnit(Faction.Wei, UnitType.Shield, nearGate + new Vector3(-k * 0.15f, 0f, 0f), false, false, 0f, 1.0f);
                cu.AdvanceAlongWaypoints(bm.RoadWaypoints, 0.02f, false, 0f);
                crowded.Add(cu);
            }

            for (int step = 0; step < 25; step++)
            {
                yield return null;
            }

            for (int i = 0; i < crowded.Count; i++)
            {
                Assert.LessOrEqual(crowded[i].transform.position.x, -2.45f, "城门未破前曹军绝不能穿模越过城门！");
                for (int j = i + 1; j < crowded.Count; j++)
                {
                    float dist = Vector3.Distance(crowded[i].transform.position, crowded[j].transform.position);
                    float minAllowed = (crowded[i].SeparationRadius + crowded[j].SeparationRadius) * 0.72f;
                    Assert.GreaterOrEqual(dist, minAllowed, $"单位 {i} 与 {j} 发生重叠穿模 (dist={dist})");
                }
            }
        }

        [UnityTest]
        public IEnumerator PlayTest03_SiegeRamBreaksGateInTenHits_Shakes3Seconds_AndWeiShoutsCharge()
        {
            var bm = BattleManager.Instance;
            bm.ClearAllUnits();

            // 确认城门初始血量20000
            Assert.AreEqual(20000f, bm.CityGate.CurrentHp, 0.1f);
            Assert.IsFalse(bm.CityGate.IsBreached);

            // 生成1辆攻城车(1000血)与1名曹魏骑兵(100血)在城门前
            var ram = bm.SpawnSingleUnit(Faction.Wei, UnitType.SiegeRam, new Vector3(-2.1f, 0f, 0f), false, false, 0f, 1.0f);
            var cav = bm.SpawnSingleUnit(Faction.Wei, UnitType.Cavalry, new Vector3(-2.8f, 0f, 0.5f), false, false, 0.5f, 1.0f);
            Assert.AreEqual(1000f, ram.MaxHp, 0.1f);
            Assert.AreEqual(100f, cav.MaxHp, 0.1f);

            // 前9下撞击：每下扣2000血，第9下后剩余2000血且未破门
            for (int hit = 1; hit <= 9; hit++)
            {
                bm.CityGate.ApplyBatteringRamHit();
                Assert.AreEqual(20000f - hit * 2000f, bm.CityGate.CurrentHp, 0.1f);
                Assert.IsFalse(bm.CityGate.IsBreached);
            }

            int vfxBefore = BattleVfxAndCameraController.Instance.SpawnedVfxCount;
            int sfxBefore = AudioManager.Instance.TotalSfxPlayedCount;

            // 第10下撞击：城门告破！触发爆炸特效 + 3秒震屏 + 曹军高呼“冲啊！”杀入城池与剑阁
            bm.CityGate.ApplyBatteringRamHit();

            Assert.AreEqual(0f, bm.CityGate.CurrentHp, 0.1f);
            Assert.IsTrue(bm.CityGate.IsBreached, "第10次攻城车撞击后城门必须被攻破");
            Assert.AreEqual(BattleState.CombatJiange, bm.CurrentState, "城门攻破后应进入剑阁防线阶段");
            Assert.Greater(BattleVfxAndCameraController.Instance.SpawnedVfxCount, vfxBefore, "破门必须触发爆炸粒子特效");
            Assert.Greater(AudioManager.Instance.TotalSfxPlayedCount, sfxBefore, "破门必须播放崩塌与冲锋呐喊音效");

            Assert.IsTrue(BattleVfxAndCameraController.Instance.IsShaking, "城门倒下那一刻荧幕必须开始摇晃");
            Assert.Greater(BattleVfxAndCameraController.Instance.RemainingShakeTime, 2.75f, "震屏时长必须为3秒");

            // 验证震屏持续约3秒并在3.15秒后结束
            yield return new WaitForSeconds(3.15f);
            Assert.IsFalse(BattleVfxAndCameraController.Instance.IsShaking, "3秒震屏结束后镜头应恢复稳定");
        }

        [UnityTest]
        public IEnumerator PlayTest04_Generals2DCutIn_BattleCries_FireBurn_Stun_AndTenSecondCooldown()
        {
            var bm = BattleManager.Instance;
            bm.ClearAllUnits();

            // 生成敌方曹军目标供技能测试
            var weiTarget1 = bm.SpawnSingleUnit(Faction.Wei, UnitType.Shield, new Vector3(-8f, 0f, 0f), false, true, 0f, 1.0f);
            var weiTarget2 = bm.SpawnSingleUnit(Faction.Wei, UnitType.Spearman, new Vector3(-9f, 0f, 0.8f), false, true, 0f, 1.0f);

            // 测试关羽(过关斩将)、张飞(当阳喝断+眩晕)、赵云(七进七出)、诸葛亮(火烧赤壁+灼烧多个敌军)
            string[] heroIds = { "shu_guanyu", "shu_zhangfei", "shu_zhaoyun", "shu_zhugeliang" };
            string[] expectedCries = { "过关斩将", "当阳喝断", "七进七出", "火烧赤壁" };

            for (int i = 0; i < heroIds.Length; i++)
            {
                var def = GeneralDatabase.GetById(heroIds[i]);
                var heroUnit = bm.SpawnSingleUnit(Faction.Shu, UnitType.General, new Vector3(-6f, 0f, -1f + i * 0.8f), false, true, 0f, 1.0f, def);
                int vfxBefore = BattleVfxAndCameraController.Instance.SpawnedVfxCount;

                bool casted = bm.ExecuteGeneralActiveSkill(heroUnit);
                Assert.IsTrue(casted);
                Assert.AreEqual(10.0f, heroUnit.ActiveSkillCooldownRemaining, 0.05f, $"{def.displayName} 释放技能后CD必须重置为10秒");
                Assert.IsTrue(JiangeUIManager.Instance.IsCutInShowing, $"{def.displayName} 释放技能时2D人物立绘必须闪出");
                StringAssert.Contains(expectedCries[i], JiangeUIManager.Instance.LastCutInBattleCry);
                Assert.Greater(BattleVfxAndCameraController.Instance.SpawnedVfxCount, vfxBefore, $"{def.displayName} 必须生成技能特效");
                yield return null;
            }

            Assert.IsTrue(weiTarget1.IsStunned || weiTarget1.IsDead, "张飞当阳喝断应造成震慑控制或击杀");
            Assert.IsTrue(weiTarget2.IsBurning || weiTarget2.IsDead, "诸葛亮火烧赤壁应引燃多个敌军");
        }

        [UnityTest]
        public IEnumerator PlayTest05_JiangePassBreakthroughTriggersGameOver()
        {
            var bm = BattleManager.Instance;
            bm.StartNewBattle(999);
            yield return null;

            // 将一名曹军放置到剑阁出口处，验证立即触发 Game Over (Defeat)
            Vector3 exitSpot = bm.JiangeExitWorldPos;
            bm.SpawnSingleUnit(Faction.Wei, UnitType.Cavalry, exitSpot, false, true, 0f, 1.0f);

            yield return null;
            yield return null;

            Assert.AreEqual(BattleState.Defeat, bm.CurrentState, "曹军通过剑阁必须立即判定 Game Over (Defeat)");
            Assert.IsTrue(JiangeUIManager.Instance.ResultModalPanel.activeSelf, "战败结算界面应弹出");
        }

        [UnityTest]
        public IEnumerator PlayTest06_PassiveAurasExactMath_AndDefenderVictoryDropsWoodIronGold()
        {
            var bm = BattleManager.Instance;
            var prog = PlayerProgressionManager.Instance;
            prog.ResetToFreshDefault();

            // 选定关羽(+10%全军攻击)、张飞(-5%敌军防御)、诸葛亮(-10%受击伤害)
            prog.State.selectedShuGenerals.Clear();
            prog.State.selectedShuGenerals.AddRange(new[] { "shu_guanyu", "shu_zhangfei", "shu_zhugeliang" });
            prog.Save();

            int woodBefore = prog.State.wood;
            int ironBefore = prog.State.iron;
            int goldBefore = prog.State.gold;

            bm.StartNewBattle(42);
            yield return null;

            // 校验关羽+10%全军攻击与张飞-5%敌军防御被动实际生效
            var shuArcher = bm.SpawnSingleUnit(Faction.Shu, UnitType.Archer, bm.MountainAmbushSlots[0], true, true, 0f, 1.0f);
            Assert.AreEqual(CombatRules.GetBaseAttack(UnitType.Archer) * 1.10f, shuArcher.AttackStat, 0.05f, "关羽被动必须增加全军10%攻击力");

            var weiShield = bm.SpawnSingleUnit(Faction.Wei, UnitType.Shield, bm.WeiCampWorldPos, false, true, 0f, 1.0f);
            // 张飞减少对面5%防御 (若随机3魏将不含徐晃+5%，则为0.95；若含徐晃+5%，则为1.00)
            bool weiHasBalancedPassive = false;
            foreach (var wg in bm.ActiveWeiGenerals)
                if (wg.passiveType == PassiveEffectType.BalancedAtkDefUp) weiHasBalancedPassive = true;

            float expectedDefMult = weiHasBalancedPassive ? 1.00f : 0.95f;
            Assert.AreEqual(CombatRules.GetBaseDefense(UnitType.Shield) * expectedDefMult, weiShield.DefenseStat, 0.05f, "张飞被动必须减少敌军5%防御");

            // 校验曹魏随机三将若含张辽，则骑兵移速+10%
            bool weiHasZhangLiao = false;
            foreach (var wg in bm.ActiveWeiGenerals)
                if (wg.id == "wei_zhangliao") weiHasZhangLiao = true;

            var weiCav = bm.SpawnSingleUnit(Faction.Wei, UnitType.Cavalry, bm.WeiCampWorldPos, false, true, 0f, 1.0f);
            float expectedCavSpeed = CombatRules.GetBaseMoveSpeed(UnitType.Cavalry) * (weiHasZhangLiao ? 1.10f : 1.00f);
            Assert.AreEqual(expectedCavSpeed, weiCav.MoveSpeed, 0.05f, "张辽被动骑兵速度计算必须准确");

            // 加速完成3波生成并全歼曹军，验证守方胜利掉落木材、铁和金币！
            Time.timeScale = 12.0f;
            float safetyRealStart = Time.realtimeSinceStartup;
            while (!bm.AllWavesFinishedSpawning && (Time.realtimeSinceStartup - safetyRealStart) < 10f)
            {
                foreach (var w in bm.WeiUnits)
                {
                    if (w != null && !w.IsDead) w.ReceiveDirectDamage(99999f);
                }
                yield return null;
            }
            foreach (var w in bm.WeiUnits)
            {
                if (w != null && !w.IsDead) w.ReceiveDirectDamage(99999f);
            }
            yield return null;
            yield return null;
            Time.timeScale = 1.0f;

            Assert.AreEqual(BattleState.Victory, bm.CurrentState, "全歼全部波次曹军后必须判定守方胜利");
            Assert.Greater(prog.State.wood, woodBefore, "守方胜利必须掉落木材");
            Assert.Greater(prog.State.iron, ironBefore, "守方胜利必须掉落铁矿");
            Assert.Greater(prog.State.gold, goldBefore, "守方胜利必须掉落金币");
        }
    }
}
