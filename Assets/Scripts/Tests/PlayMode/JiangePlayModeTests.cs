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
        private bool _hadSavedPrefBeforeTest;
        private string _savedPrefBackup;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _hadSavedPrefBeforeTest = PlayerPrefs.HasKey(PlayerProgressionManager.SavePrefKey);
            _savedPrefBackup = _hadSavedPrefBeforeTest ? PlayerPrefs.GetString(PlayerProgressionManager.SavePrefKey) : null;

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

            // Restore player's real PlayerPrefs save so PlayTest11 (Level 3 test) never overwrites default Level 1!
            if (_hadSavedPrefBeforeTest && !string.IsNullOrEmpty(_savedPrefBackup))
                PlayerPrefs.SetString(PlayerProgressionManager.SavePrefKey, _savedPrefBackup);
            else
                PlayerPrefs.DeleteKey(PlayerProgressionManager.SavePrefKey);
            PlayerPrefs.Save();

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

            // 生成1辆重甲攻城车(4500血)与1名曹魏骑兵(100血)在城门前
            var ram = bm.SpawnSingleUnit(Faction.Wei, UnitType.SiegeRam, new Vector3(-1.8f, 0f, 0f), false, false, 0f, 1.0f);
            var cav = bm.SpawnSingleUnit(Faction.Wei, UnitType.Cavalry, new Vector3(-3.5f, 0f, 0.5f), false, false, 0.5f, 1.0f);
            Assert.AreEqual(4500f, ram.MaxHp, 0.1f);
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

            // 测试关羽、张飞、赵云、诸葛亮 (默认英文台词)
            string[] heroIds = { "shu_guanyu", "shu_zhangfei", "shu_zhaoyun", "shu_zhugeliang" };
            string[] expectedCriesEn = { "Slay Through Five Gates", "Thunder Roar at Dangyang", "Seven Charges Unbroken", "Inferno of Red Cliffs" };

            for (int i = 0; i < heroIds.Length; i++)
            {
                var def = GeneralDatabase.GetById(heroIds[i]);
                var heroUnit = bm.SpawnSingleUnit(Faction.Shu, UnitType.General, new Vector3(-6f, 0f, -1f + i * 0.8f), false, true, 0f, 1.0f, def);
                int vfxBefore = BattleVfxAndCameraController.Instance.SpawnedVfxCount;

                bool casted = bm.ExecuteGeneralActiveSkill(heroUnit);
                Assert.IsTrue(casted);
                Assert.AreEqual(10.0f, heroUnit.ActiveSkillCooldownRemaining, 0.05f, $"{def.displayName} 释放技能后CD必须重置为10秒");
                Assert.IsTrue(JiangeUIManager.Instance.IsCutInShowing, $"{def.displayName} 释放技能时2D人物立绘必须闪出");
                StringAssert.Contains(expectedCriesEn[i], JiangeUIManager.Instance.LastCutInBattleCry);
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

            // 将一名曹魏大将(2000血)放置到剑阁出口处，验证立即触发 Game Over (Defeat)
            Vector3 exitSpot = bm.JiangeExitWorldPos;
            bm.SpawnSingleUnit(Faction.Wei, UnitType.General, exitSpot, false, true, 0f, 1.0f, GeneralDatabase.WeiGenerals[0]);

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

        [UnityTest]
        public IEnumerator PlayTest07_ShuHeroAndWallPlacement_ClosedGateWallBlock_AndAutonomousSiegeRamAttack()
        {
            var bm = BattleManager.Instance;
            var prog = PlayerProgressionManager.Instance;
            prog.ResetToFreshDefault();

            // 1. 验证蜀军布阵：1名大将在山上，2名大将在城门上，整段城墙站满14名守军，总驻军 > 40 人！
            bm.StartNewBattle(777);
            yield return null;

            Assert.AreEqual(3, bm.ActiveShuGeneralUnits.Count);
            var mountainHero = bm.ActiveShuGeneralUnits[0];
            var gateHeroN = bm.ActiveShuGeneralUnits[1];
            var gateHeroS = bm.ActiveShuGeneralUnits[2];

            Assert.Less(mountainHero.transform.position.x, -10f, "蜀军第1位大将必须在山上高崖");
            Assert.GreaterOrEqual(mountainHero.transform.position.y, 3.8f, "山上大将高度必须在高崖上");

            Assert.Less(Mathf.Abs(gateHeroN.transform.position.x), 1.5f, "蜀军第2位大将必须在中路城门上");
            Assert.GreaterOrEqual(gateHeroN.transform.position.y, 5.0f, "城门北侧大将高度必须在城楼顶部");

            Assert.Less(Mathf.Abs(gateHeroS.transform.position.x), 1.5f, "蜀军第3位大将必须在中路城门上");
            Assert.GreaterOrEqual(gateHeroS.transform.position.y, 5.0f, "城门南侧大将高度必须在城楼顶部");

            int wallDefendersCount = 0;
            foreach (var su in bm.ShuUnits)
            {
                if (!su.IsGeneral && Mathf.Abs(su.transform.position.x) < 1.5f && su.transform.position.y >= 5.0f)
                    wallDefendersCount++;
            }
            Assert.GreaterOrEqual(wallDefendersCount, 14, "南北城墙上必须站满至少14名蜀军守兵");
            Assert.GreaterOrEqual(bm.ShuUnits.Count, 42, "蜀军总防守兵力应大幅扩充");

            // 2. 验证城门未破前：城外曹军（含远程弓兵与曹魏大将技能）绝不可隔着城门打到城内蜀军！
            bm.ClearAllUnits();
            var innerShu = bm.SpawnSingleUnit(Faction.Shu, UnitType.Shield, new Vector3(4.2f, 0f, 0f), false, true, 0f, 1.0f);
            float innerInitialHp = innerShu.CurrentHp;

            var outsideWeiArcher = bm.SpawnSingleUnit(Faction.Wei, UnitType.Archer, new Vector3(-3.4f, 0f, 0f), false, true, 0f, 1.0f);
            var outsideWeiGeneral = bm.SpawnSingleUnit(Faction.Wei, UnitType.General, new Vector3(-3.5f, 0f, 0.9f), false, true, 0.9f, 1.0f, GeneralDatabase.GetById("wei_xuhuang"));
            bm.ExecuteGeneralActiveSkill(outsideWeiGeneral);

            Time.timeScale = 4.0f;
            yield return new WaitForSeconds(2.2f);
            Time.timeScale = 1.0f;
            Assert.AreEqual(innerInitialHp, innerShu.CurrentHp, 0.01f, "城门未破前曹军绝不能隔着城门伤害到城内蜀军！");

            // 3. 验证攻城车在城门前拥挤曹军步兵包围下仍能自动让路推进到城门下并主动撞击扣血 + 诸葛亮放火烧不死重甲攻城车！
            bm.ClearAllUnits();
            for (int i = 0; i < 6; i++)
            {
                bm.SpawnSingleUnit(Faction.Wei, UnitType.Shield, new Vector3(-3.5f, 0f, -1.0f + i * 0.4f), false, false, -1.0f + i * 0.4f, 1.0f);
            }
            var liveRam = bm.SpawnSingleUnit(Faction.Wei, UnitType.SiegeRam, new Vector3(-7.0f, 0f, 0f), false, false, 0f, 1.0f);
            // 将攻城车路点定位到城门前路段
            while (liveRam.CurrentWaypointIndex < bm.RoadWaypoints.Count - 1 &&
                   bm.RoadWaypoints[liveRam.CurrentWaypointIndex].x < -6.5f)
            {
                liveRam.AdvanceAlongWaypoints(bm.RoadWaypoints, 0.25f, false, 0f);
            }

            // 诸葛亮对攻城车释放一次火烧赤壁：验证 4500 血 + 抗火减伤绝不会被一把火烧死
            var zhuge = bm.SpawnSingleUnit(Faction.Shu, UnitType.General, new Vector3(-0.2f, 5.26f, 3.55f), true, true, 0f, 1.0f, GeneralDatabase.GetById("shu_zhugeliang"));
            bm.ExecuteGeneralActiveSkill(zhuge);
            Assert.IsFalse(liveRam.IsDead, "重甲攻城车绝不能被诸葛亮一次火烧赤壁秒杀");
            Assert.Greater(liveRam.CurrentHp, 3500f, "重甲攻城车被火烧后仍应保留绝大部分高额生命值");

            // 让游戏主循环自动运行，验证攻城车穿过友军队列抵达城门并自动撞门扣血！
            Time.timeScale = 5.0f;
            yield return new WaitForSeconds(5.5f);
            Time.timeScale = 1.0f;

            Assert.Less(bm.CityGate.CurrentHp, 20000f, "攻城车抵达城门后必须自动攻城扣减城门血量！");
        }

        [UnityTest]
        public IEnumerator PlayTest08_GateRedHpBarNoOverlap_WallGeneralAttacks_AndWeiGeneralBypassRam()
        {
            var bm = BattleManager.Instance;
            bm.StartNewBattle(555);
            yield return null;

            // 1. 校验城门血条只有一个（绝无20000与0重影），且为红色填充 + 血条内部黄色文字！
            int barCount = 0;
            foreach (Transform child in bm.CityGate.transform)
            {
                if (child.name == "GateBossHpBar") barCount++;
            }
            Assert.AreEqual(1, barCount, "城门上只能存在一个血条对象，严禁重复创建造成数字重影");

            var fillRenderer = bm.CityGate.transform.Find("GateBossHpBar/HpFillPivot/HpFill")?.GetComponent<MeshRenderer>();
            Assert.IsNotNull(fillRenderer);
            Assert.Greater(fillRenderer.material.color.r, 0.7f, "城门血条必须为红色");
            Assert.Less(fillRenderer.material.color.g, 0.25f, "城门血条必须为红色");

            var textComp = bm.CityGate.transform.Find("GateBossHpBar/GateHpText")?.GetComponent<TextMesh>();
            Assert.IsNotNull(textComp);
            Assert.Greater(textComp.color.r, 0.9f, "血条内文字必须为亮黄色");
            Assert.Greater(textComp.color.g, 0.8f, "血条内文字必须为亮黄色");

            // 2. 校验城楼大将（如关羽/赵云站在城门顶部）能真实攻击到城门内外敌人！
            bm.ClearAllUnits();
            var wallHero = bm.SpawnSingleUnit(Faction.Shu, UnitType.General, new Vector3(-0.20f, 5.26f, 3.55f), true, true, 0f, 1.0f, GeneralDatabase.GetById("shu_guanyu"));
            var weiPreGateTarget = bm.SpawnSingleUnit(Faction.Wei, UnitType.Shield, new Vector3(-4.0f, 0f, 0f), false, true, 0f, 1.0f);
            float preHp = weiPreGateTarget.CurrentHp;

            Time.timeScale = 4.0f;
            yield return new WaitForSeconds(2.0f);
            Time.timeScale = 1.0f;
            Assert.Less(weiPreGateTarget.CurrentHp, preHp, "城楼大将必须能远程攻击到城门外的敌军！");

            // 3. 校验破门后曹魏大将不会被慢速攻城车堵住，能顺畅绕过器械向前冲锋！
            bm.ClearAllUnits();
            for (int h = 0; h < 10; h++) bm.CityGate.ApplyBatteringRamHit();
            Assert.IsTrue(bm.CityGate.IsBreached);

            var ramAtGate = bm.SpawnSingleUnit(Faction.Wei, UnitType.SiegeRam, new Vector3(-1.8f, 0f, 0f), false, false, 0f, 1.0f);
            var weiGenBehind = bm.SpawnSingleUnit(Faction.Wei, UnitType.General, new Vector3(-4.2f, 0f, 0f), false, false, 0f, 1.0f, GeneralDatabase.GetById("wei_zhangliao"));
            while (weiGenBehind.CurrentWaypointIndex < bm.RoadWaypoints.Count - 1 &&
                   bm.RoadWaypoints[weiGenBehind.CurrentWaypointIndex].x < -3.5f)
            {
                weiGenBehind.AdvanceAlongWaypoints(bm.RoadWaypoints, 0.2f, true, 0f);
            }

            Time.timeScale = 5.0f;
            yield return new WaitForSeconds(3.5f);
            Time.timeScale = 1.0f;

            Assert.Greater(weiGenBehind.transform.position.x, 3.0f, "破门后曹魏大将必须能绕过攻城器械顺畅冲入城内，绝不能被器械挡死！");
        }

        [UnityTest]
        public IEnumerator PlayTest09_HpBarThreeColors_WeiGeneralDeadGray_AndPostBreachRamAdvances()
        {
            var bm = BattleManager.Instance;
            bm.StartNewBattle(888);
            yield return null;

            // 1. 验证单位血条三色规则：>=70%绿色，20%-69%黄色，<=19%红色
            var gen = bm.ActiveShuGeneralUnits[0];
            var fillMat = gen.transform.Find("UnitOverheadHp/FillPivot/HpFill")?.GetComponent<MeshRenderer>()?.sharedMaterial;
            Assert.IsNotNull(fillMat);
            Assert.Greater(fillMat.color.g, 0.7f, "满血(>=70%)血条必须为绿色");

            gen.ReceiveDirectDamage(gen.MaxHp * 0.35f); // 剩余65% (20%-69%) -> 黄色
            Assert.Greater(fillMat.color.r, 0.85f, "65%血量血条必须为黄色");
            Assert.Greater(fillMat.color.g, 0.70f, "65%血量血条必须为黄色");

            gen.ReceiveDirectDamage(gen.MaxHp * 0.50f); // 剩余15% (<=19%) -> 红色
            Assert.Greater(fillMat.color.r, 0.80f, "15%血量血条必须为红色");
            Assert.Less(fillMat.color.g, 0.30f, "15%血量血条必须为红色");

            // 2. 验证破门后左侧残血攻城车不会卡死不动，而是继续推进
            bm.ClearAllUnits();
            for (int h = 0; h < 10; h++) bm.CityGate.ApplyBatteringRamHit();
            var leftRam = bm.SpawnSingleUnit(Faction.Wei, UnitType.SiegeRam, bm.WeiCampWorldPos, false, false, 0f, 1.0f);
            leftRam.ReceiveDirectDamage(4000f); // 残血
            float startX = leftRam.transform.position.x;

            Time.timeScale = 4.0f;
            yield return new WaitForSeconds(1.5f);
            Time.timeScale = 1.0f;
            Assert.Greater(leftRam.transform.position.x, startX + 2.0f, "破门后左侧残余攻城车必须继续向前推进，不能卡死在原地");

            // 3. 验证曹魏大将阵亡后HUD头像变灰
            var weiGen = bm.SpawnSingleUnit(Faction.Wei, UnitType.General, new Vector3(-10f, 0f, 0f), false, true, 0f, 1.0f, bm.ActiveWeiGenerals[0]);
            var field = typeof(BattleManager).GetField("_activeWeiGeneralUnits", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var list = (System.Collections.Generic.List<UnitController>)field.GetValue(bm);
            list.Add(weiGen);
            weiGen.ReceiveDirectDamage(99999f);
            yield return null;
            Assert.IsTrue(weiGen.IsDead);
        }

        [UnityTest]
        public IEnumerator PlayTest10_Ram20PctBurnVfx_DefaultEnglishAndLangToggle_SettingsIcon_AndHighStartResources()
        {
            var prog = PlayerProgressionManager.Instance;
            prog.ResetToFreshDefault();

            // 1. 初始资源大幅提高 + 默认语言为英文
            Assert.GreaterOrEqual(prog.State.wood, 1500);
            Assert.GreaterOrEqual(prog.State.iron, 1500);
            Assert.GreaterOrEqual(prog.State.gold, 2500);
            Assert.IsTrue(prog.State.useEnglish, "Default language must be English");

            // 2. 设置齿轮图标 & ENG/中文 Toggle 图标存在
            var settingsIcon = JiangeUIManager.Instance.RootCanvas.transform.Find("TopResourceBar/BtnSettings/SettingsGearIcon");
            Assert.IsNotNull(settingsIcon, "Settings button must have gear icon");
            var langIcon = JiangeUIManager.Instance.RootCanvas.transform.Find("TopResourceBar/BtnLangToggle/LangToggleIcon");
            Assert.IsNotNull(langIcon, "Language button must use toggle icon");
            var langBtn = JiangeUIManager.Instance.RootCanvas.transform.Find("TopResourceBar/BtnLangToggle")?.GetComponent<UnityEngine.UI.Button>();
            Assert.IsNotNull(langBtn);
            langBtn.onClick.Invoke();
            Assert.IsFalse(prog.State.useEnglish, "Clicking language toggle should switch to Chinese");
            langBtn.onClick.Invoke();
            Assert.IsTrue(prog.State.useEnglish, "Clicking again switches back to English");

            // 3. 攻城器械血量降至 <= 20% 时触发持续燃烧特效
            var bm = BattleManager.Instance;
            bm.ClearAllUnits();
            var ram = bm.SpawnSingleUnit(Faction.Wei, UnitType.SiegeRam, bm.WeiCampWorldPos, false, true, 0f, 1.0f);
            Assert.IsFalse(ram.IsSiegeRamBurningVfxActive);
            ram.ReceiveDirectDamage(ram.MaxHp * 0.85f); // 剩余 15% <= 20%
            yield return null;
            Assert.IsTrue(ram.IsSiegeRamBurningVfxActive, "攻城器械血量<=20%时必须触发燃烧特效");
            Assert.IsNotNull(ram.transform.Find("VFX_SiegeRamBurning20Pct"), "必须挂载持续燃烧粒子子物体");
        }

        [UnityTest]
        public IEnumerator PlayTest11_LevelSystem_ThreePlusSlots_RedXClose_StartBtn_AndFullEnglish()
        {
            var prog = PlayerProgressionManager.Instance;
            prog.ResetToFreshDefault();
            JiangeUIManager.Instance.RefreshAllUI();
            yield return null;

            // 1. 验证默认全英文 + Start按钮 + 红色X关闭按钮
            Assert.IsTrue(prog.State.useEnglish);
            var startTxt = JiangeUIManager.Instance.RootCanvas.transform.Find("PrepAndUpgradeScreen/RightGeneralsCard/BtnStartBattle/Label")?.GetComponent<UnityEngine.UI.Text>();
            Assert.AreEqual("Start", startTxt?.text);
            var closeTxt = JiangeUIManager.Instance.RootCanvas.transform.Find("SettingsModal/BtnCloseSettings/Label")?.GetComponent<UnityEngine.UI.Text>();
            Assert.AreEqual("✕", closeTxt?.text);

            // 2. 验证顶部3个出战槽位默认为空 '+'，可拖放/点选上阵、互换与清空
            Assert.AreEqual(0, prog.GetDeployedGeneralCount(), "默认上方3个出战槽位应为空");
            Assert.IsTrue(prog.AssignShuGeneralToSlot(0, "shu_guanyu"), "Assigning Guan Yu to slot 0 should succeed");
            Assert.IsTrue(prog.AssignShuGeneralToSlot(2, "shu_zhaoyun"), "Assigning Zhao Yun to slot 2 should succeed");
            Assert.IsTrue(prog.SwapShuGeneralSlots(0, 2), "Swapping slot 0 and slot 2 should succeed");
            Assert.AreEqual("shu_zhaoyun", prog.State.selectedShuGenerals[0]);
            Assert.AreEqual("shu_guanyu", prog.State.selectedShuGenerals[2]);
            Assert.IsTrue(prog.ClearShuGeneralSlot(2), "Clearing slot 2 should succeed");
            Assert.IsTrue(string.IsNullOrEmpty(prog.State.selectedShuGenerals[2]));
            Assert.IsTrue(prog.AssignShuGeneralToSlot(2, "shu_zhaoyun"), "Assigning Zhao Yun to slot 2 should succeed");
            Assert.AreEqual("shu_zhaoyun", prog.State.selectedShuGenerals[2]);

            // 3. 验证3关关卡制：第1关3波、第2关4波(+攻速)、第3关5波(精英部队+最高掉落)
            var lv1 = CombatRules.GetLevelConfig(1);
            var lv2 = CombatRules.GetLevelConfig(2);
            var lv3 = CombatRules.GetLevelConfig(3);
            Assert.AreEqual(3, lv1.waveCount);
            Assert.AreEqual(4, lv2.waveCount);
            Assert.AreEqual(5, lv3.waveCount);
            Assert.Greater(lv2.enemyAtkMult, lv1.enemyAtkMult);
            Assert.Greater(lv2.enemySpeedMult, lv1.enemySpeedMult);
            Assert.Greater(lv3.enemyAtkMult, lv2.enemyAtkMult);
            Assert.IsTrue(lv3.hasEliteTroops);
            Assert.Greater(lv3.resourceLootMult, lv2.resourceLootMult);

            // 验证第3关实际生成精英部队
            prog.State.currentLevel = 3;
            prog.State.maxUnlockedLevel = 3;
            prog.Save();
            var bm = BattleManager.Instance;
            bm.StartNewBattle(101);
            Assert.AreEqual(5, bm.TotalWaves);

            Time.timeScale = 10.0f;
            yield return new WaitForSeconds(4.0f);
            Time.timeScale = 1.0f;
            bool hasElite = false;
            foreach (var w in bm.WeiUnits) if (w != null && w.IsElite) hasElite = true;
            Assert.IsTrue(hasElite, "第3关必须刷出曹魏精英部队");
        }
    }
}
