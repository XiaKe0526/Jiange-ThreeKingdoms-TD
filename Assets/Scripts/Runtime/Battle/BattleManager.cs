using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JiangeTD
{
    public class BattleManager : MonoBehaviour
    {
        public static BattleManager Instance { get; private set; }

        public BattleState CurrentState { get; private set; } = BattleState.Preparation;
        public CityGateController CityGate { get; private set; }
        public GameObject TerrainObject { get; private set; }

        public Vector3 WeiCampWorldPos { get; private set; }
        public Vector3 CityGateWorldPos { get; private set; }
        public Vector3 JiangeExitWorldPos { get; private set; }

        public IReadOnlyList<Vector3> RoadWaypoints => _roadWaypoints;
        public IReadOnlyList<Vector3> MountainAmbushSlots => _mountainAmbushSlots;
        public IReadOnlyList<Vector3> JiangeAmbushSlots => _jiangeAmbushSlots;
        public IReadOnlyList<Vector3> GroundGarrisonSlots => _groundGarrisonSlots;

        public IReadOnlyList<UnitController> WeiUnits => _weiUnits;
        public IReadOnlyList<UnitController> ShuUnits => _shuUnits;
        public IReadOnlyList<UnitController> ActiveShuGeneralUnits => _activeShuGeneralUnits;
        public IReadOnlyList<GeneralDefinition> ActiveWeiGenerals => _activeWeiGenerals;
        public IReadOnlyList<GeneralDefinition> ActiveShuGenerals => _activeShuGenerals;

        public int CurrentWave { get; private set; }
        public int TotalWaves { get; private set; } = 3;
        public bool AllWavesFinishedSpawning => _allWavesFinishedSpawning;
        public bool IsPaused { get; private set; }
        public float BattleSpeedMultiplier { get; private set; } = 1.0f;
        public LootReward LastVictoryLoot { get; private set; }

        public event Action<GeneralDefinition, Faction> OnSkillCutInTriggered;
        public event Action OnGateBreachBannerTriggered;
        public event Action<BattleState, LootReward> OnBattleEnded;

        private readonly List<Vector3> _roadWaypoints = new List<Vector3>();
        private readonly List<Vector3> _mountainAmbushSlots = new List<Vector3>();
        private readonly List<Vector3> _jiangeAmbushSlots = new List<Vector3>();
        private readonly List<Vector3> _groundGarrisonSlots = new List<Vector3>();
        private readonly List<GameObject> _battlefieldProps = new List<GameObject>();

        private readonly List<UnitController> _weiUnits = new List<UnitController>();
        private readonly List<UnitController> _shuUnits = new List<UnitController>();
        private readonly List<UnitController> _activeShuGeneralUnits = new List<UnitController>();
        private readonly List<UnitController> _activeWeiGeneralUnits = new List<UnitController>();

        private List<GeneralDefinition> _activeWeiGenerals = new List<GeneralDefinition>();
        private List<GeneralDefinition> _activeShuGenerals = new List<GeneralDefinition>();

        private Transform _unitsContainer;
        private Coroutine _waveSpawnCoroutine;
        private bool _allWavesFinishedSpawning;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            foreach (var p in _battlefieldProps)
            {
                if (p != null) Destroy(p);
            }
            _battlefieldProps.Clear();
            if (_unitsContainer != null) Destroy(_unitsContainer.gameObject);
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            EnsureSceneEnvironmentInitialized();
        }

        public void EnsureSceneEnvironmentInitialized()
        {
            SetupLighting();
            if (PlayerProgressionManager.Instance == null)
            {
                gameObject.AddComponent<PlayerProgressionManager>();
            }
            if (AudioManager.Instance == null)
            {
                gameObject.AddComponent<AudioManager>();
            }
            if (BattleVfxAndCameraController.Instance == null)
            {
                gameObject.AddComponent<BattleVfxAndCameraController>();
            }

            AudioManager.Instance.ApplySettings(
                PlayerProgressionManager.Instance.State.bgmVolume,
                PlayerProgressionManager.Instance.State.sfxVolume);
            AudioManager.Instance.StartWarBgm();

            if (TerrainObject == null)
            {
                SetupTerrainAndExtractLayout();
            }
            if (CityGate == null)
            {
                SpawnOrResetCityGate();
            }
            if (_unitsContainer == null)
            {
                var containerGo = new GameObject("BattleUnitsContainer");
                _unitsContainer = containerGo.transform;
            }
        }

        private void SetupLighting()
        {
            GameBootstrapper.ApplyUltraHdRenderQuality();

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.36f, 0.38f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.11f, 0.12f, 0.14f, 1f);
            RenderSettings.fogDensity = 0.0032f;

            if (FindFirstObjectByType<Light>() == null)
            {
                var sunGo = new GameObject("DirectionalWarSunLight");
                var light = sunGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1.0f, 0.93f, 0.82f, 1f);
                light.intensity = 1.32f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.72f;
                sunGo.transform.rotation = Quaternion.Euler(48f, -34f, 0f);

                var rimGo = new GameObject("CoolRimFillLight");
                var rim = rimGo.AddComponent<Light>();
                rim.type = LightType.Directional;
                rim.color = new Color(0.58f, 0.68f, 0.85f, 1f);
                rim.intensity = 0.38f;
                rim.shadows = LightShadows.None;
                rimGo.transform.rotation = Quaternion.Euler(32f, 145f, 0f);
            }
        }

        public void SetupTerrainAndExtractLayout()
        {
            if (TerrainObject != null) Destroy(TerrainObject);
            _roadWaypoints.Clear();
            _mountainAmbushSlots.Clear();
            _jiangeAmbushSlots.Clear();
            _groundGarrisonSlots.Clear();

            var terrainPrefab = Resources.Load<GameObject>("Models/Terrain_JiangePass");
            if (terrainPrefab != null)
            {
                TerrainObject = Instantiate(terrainPrefab, Vector3.zero, Quaternion.identity);
                TerrainObject.name = "Terrain_JiangePass";

                // Verify Far Left = Wei Camp (X < 0) and Far Right = Jiange Exit (X > 0)!
                Transform weiMarker = FindChildContaining(TerrainObject.transform, "Marker_WeiCamp");
                if (weiMarker != null && weiMarker.position.x > 0f)
                {
                    TerrainObject.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                }

                // Extract exact world-space positions from FBX markers
                weiMarker = FindChildContaining(TerrainObject.transform, "Marker_WeiCamp");
                Transform gateMarker = FindChildContaining(TerrainObject.transform, "Marker_CityGate");
                Transform exitMarker = FindChildContaining(TerrainObject.transform, "Marker_JiangeExit");

                if (weiMarker != null && gateMarker != null && exitMarker != null)
                {
                    WeiCampWorldPos = weiMarker.position;
                    CityGateWorldPos = gateMarker.position;
                    JiangeExitWorldPos = exitMarker.position;

                    for (int i = 0; i <= 40; i++)
                    {
                        var wp = FindChildContaining(TerrainObject.transform, $"Marker_RoadWP_{i:D2}");
                        if (wp != null) _roadWaypoints.Add(wp.position);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        var mp = FindChildContaining(TerrainObject.transform, $"Marker_MountainAmbush_{i}");
                        if (mp != null) _mountainAmbushSlots.Add(mp.position);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        var jp = FindChildContaining(TerrainObject.transform, $"Marker_JiangeAmbush_{i}");
                        if (jp != null) _jiangeAmbushSlots.Add(jp.position);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        var gp = FindChildContaining(TerrainObject.transform, $"Marker_GroundGarrison_{i}");
                        if (gp != null) _groundGarrisonSlots.Add(gp.position);
                    }
                }
            }

            // Fallback to terrain_layout.json if markers weren't found
            if (_roadWaypoints.Count == 0)
            {
                var jsonAsset = Resources.Load<TextAsset>("Config/terrain_layout");
                if (jsonAsset != null)
                {
                    var cfg = JsonUtility.FromJson<TerrainLayoutConfig>(jsonAsset.text);
                    WeiCampWorldPos = cfg.weiCamp.ToVector3();
                    CityGateWorldPos = cfg.cityGate.ToVector3();
                    JiangeExitWorldPos = cfg.jiangeExit.ToVector3();
                    foreach (var v in cfg.roadWaypoints) _roadWaypoints.Add(v.ToVector3());
                    foreach (var v in cfg.mountainAmbushSlots) _mountainAmbushSlots.Add(v.ToVector3());
                    foreach (var v in cfg.jiangeAmbushSlots) _jiangeAmbushSlots.Add(v.ToVector3());
                    foreach (var v in cfg.groundGarrisonSlots) _groundGarrisonSlots.Add(v.ToVector3());
                }
            }

            SpawnLandmarkFactionFlags();
            ApplyHdTexturesToHierarchy(TerrainObject);
        }

        public static void ApplyHdTexturesToHierarchy(GameObject rootObj)
        {
            if (rootObj == null) return;
            var texRoad = PrepareTiledTexture("Textures/tex_road_earth");
            var texRock = PrepareTiledTexture("Textures/tex_cliff_rock");
            var texGrass = PrepareTiledTexture("Textures/tex_pine_grass");
            var texBrick = PrepareTiledTexture("Textures/tex_fortress_brick");
            var texRoof = PrepareTiledTexture("Textures/tex_roof_tiles");
            var texWood = PrepareTiledTexture("Textures/tex_ancient_wood");

            foreach (var r in rootObj.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    string mn = m.name;
                    if (mn.Contains("Road"))
                    {
                        m.mainTexture = texRoad;
                        m.color = new Color(0.95f, 0.92f, 0.86f, 1f);
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.12f);
                    }
                    else if (mn.Contains("Cliff") || mn.Contains("Rock"))
                    {
                        m.mainTexture = texRock;
                        m.color = new Color(0.92f, 0.92f, 0.90f, 1f);
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.18f);
                    }
                    else if (mn.Contains("Grass") || mn.Contains("Pine"))
                    {
                        m.mainTexture = texGrass;
                        m.color = mn.Contains("Needles") ? new Color(0.72f, 0.88f, 0.72f, 1f) : Color.white;
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.10f);
                    }
                    else if (mn.Contains("Stone") || mn.Contains("Platform"))
                    {
                        m.mainTexture = texBrick;
                        m.mainTextureScale = new Vector2(3f, 2f);
                        m.color = new Color(0.92f, 0.92f, 0.94f, 1f);
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.22f);
                    }
                    else if (mn.Contains("Roof") || mn.Contains("Tile"))
                    {
                        m.mainTexture = texRoof;
                        m.mainTextureScale = new Vector2(3f, 3f);
                        m.color = Color.white;
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.35f);
                    }
                    else if (mn.Contains("Timber") || mn.Contains("Wood") || mn.Contains("Trunk"))
                    {
                        m.mainTexture = texWood;
                        m.mainTextureScale = new Vector2(2f, 2f);
                        m.color = new Color(0.95f, 0.90f, 0.85f, 1f);
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.18f);
                    }
                }
                r.materials = mats;
            }
        }

        private static Texture2D PrepareTiledTexture(string resPath)
        {
            var tex = Resources.Load<Texture2D>(resPath);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.filterMode = FilterMode.Trilinear;
                tex.anisoLevel = 8;
            }
            return tex;
        }

        private void SpawnLandmarkFactionFlags()
        {
            foreach (var p in _battlefieldProps)
            {
                if (p != null) Destroy(p);
            }
            _battlefieldProps.Clear();

            var weiFlagPrefab = Resources.Load<GameObject>("Models/Prop_Flag_Wei");
            var shuFlagPrefab = Resources.Load<GameObject>("Models/Prop_Flag_Shu");

            if (weiFlagPrefab != null)
            {
                Vector3[] weiFlagSpots =
                {
                    WeiCampWorldPos + new Vector3(1.5f, 0f, 3.2f),
                    WeiCampWorldPos + new Vector3(1.5f, 0f, -3.2f)
                };
                foreach (var spot in weiFlagSpots)
                {
                    var f = Instantiate(weiFlagPrefab, spot, Quaternion.identity);
                    f.name = "Landmark_WeiCampFlag";
                    UnitController.ApplyBannerTexture(f.transform, "Textures/flag_wei");
                    CityGateController.SnapHierarchyBottomToGround(f.transform, spot.y);
                    _battlefieldProps.Add(f);
                }
            }

            if (shuFlagPrefab != null)
            {
                var shuSpots = new List<Vector3>();
                if (_mountainAmbushSlots.Count > 0) shuSpots.Add(_mountainAmbushSlots[0] + new Vector3(-0.8f, 0f, 0.8f));
                if (_mountainAmbushSlots.Count > 2) shuSpots.Add(_mountainAmbushSlots[2] + new Vector3(-0.8f, 0f, 0.8f));
                if (_jiangeAmbushSlots.Count > 0) shuSpots.Add(_jiangeAmbushSlots[0] + new Vector3(-0.8f, 0f, 0.8f));
                shuSpots.Add(JiangeExitWorldPos + new Vector3(-0.8f, 0f, 2.2f));

                foreach (var spot in shuSpots)
                {
                    var f = Instantiate(shuFlagPrefab, spot, Quaternion.Euler(0f, 180f, 0f));
                    f.name = "Landmark_ShuDefenseFlag";
                    UnitController.ApplyBannerTexture(f.transform, "Textures/flag_shu");
                    CityGateController.SnapHierarchyBottomToGround(f.transform, spot.y);
                    _battlefieldProps.Add(f);
                }
            }
        }

        private void SpawnOrResetCityGate()
        {
            if (CityGate == null)
            {
                var gateGo = new GameObject("CentralCityGate");
                CityGate = gateGo.AddComponent<CityGateController>();
                CityGate.OnGateBreached += HandleCityGateBreached;
            }
            CityGate.Initialize(CityGateWorldPos);
        }

        private static Transform FindChildContaining(Transform root, string exactOrSubName)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == exactOrSubName || t.name.StartsWith(exactOrSubName))
                    return t;
            }
            return null;
        }

        // ======================================================================
        // BATTLE START, ARMY SPAWNING, AND WAVE MANAGEMENT
        // ======================================================================
        public void StartNewBattle(int? randomSeed = null)
        {
            EnsureSceneEnvironmentInitialized();
            ClearAllUnits();
            SpawnOrResetCityGate();

            IsPaused = false;
            Time.timeScale = BattleSpeedMultiplier;
            LastVictoryLoot = null;
            CurrentWave = 0;
            _allWavesFinishedSpawning = false;

            // 1. Pick 3 Random Cao Wei Generals (from 10 Wei Generals)
            _activeWeiGenerals = PlayerProgressionManager.PickRandomThreeWeiGenerals(randomSeed);

            // 2. Gather Player's Selected 3 Shu Han Generals (from 10 Shu Generals)
            _activeShuGenerals = new List<GeneralDefinition>();
            foreach (var id in PlayerProgressionManager.Instance.State.selectedShuGenerals)
            {
                var def = GeneralDatabase.GetById(id);
                if (def != null) _activeShuGenerals.Add(def);
            }
            if (_activeShuGenerals.Count == 0)
            {
                _activeShuGenerals.Add(GeneralDatabase.ShuGenerals[0]);
            }

            // 3. Deploy Shu High-Cliff Ambushers (Mountain Road + Jiange) & Inner Garrisons + 3 Shu Generals!
            SpawnShuDefenseForces();

            CurrentState = BattleState.CombatPreGate;
            _waveSpawnCoroutine = StartCoroutine(SpawnWeiAssaultWavesRoutine());
        }

        public void ClearAllUnits()
        {
            if (_waveSpawnCoroutine != null)
            {
                StopCoroutine(_waveSpawnCoroutine);
                _waveSpawnCoroutine = null;
            }
            foreach (var u in _weiUnits) if (u != null) Destroy(u.gameObject);
            foreach (var u in _shuUnits) if (u != null) Destroy(u.gameObject);
            _weiUnits.Clear();
            _shuUnits.Clear();
            _activeShuGeneralUnits.Clear();
            _activeWeiGeneralUnits.Clear();
        }

        private void SpawnShuDefenseForces()
        {
            var prog = PlayerProgressionManager.Instance;
            CombatRules.GetDifficultyMultipliers(prog.State.difficulty, out _, out float shuDiffMult, out _);

            // 1) 3 Selected Shu Generals stationed at tactical command posts:
            //    General 0: Overlooking Mountain Ambush High Cliff
            //    General 1: Guarding Inner Gate Courtyard entrance
            //    General 2: Commanding Jiange Canyon Pass
            Vector3[] heroSpots =
            {
                _mountainAmbushSlots.Count > 2 ? _mountainAmbushSlots[2] : new Vector3(-14f, 3.8f, 5.5f),
                _groundGarrisonSlots.Count > 0 ? _groundGarrisonSlots[0] : new Vector3(5.5f, 0f, 1.0f),
                _jiangeAmbushSlots.Count > 0 ? _jiangeAmbushSlots[0] : new Vector3(18f, 3.6f, 5.0f)
            };

            for (int i = 0; i < _activeShuGenerals.Count && i < 3; i++)
            {
                Vector3 pos = heroSpots[i];
                bool highCliff = pos.y >= 2.0f;
                var heroUnit = SpawnSingleUnit(Faction.Shu, UnitType.General, pos, highCliff, true, 0f, shuDiffMult, _activeShuGenerals[i]);
                _activeShuGeneralUnits.Add(heroUnit);
            }

            // 2) Mountain High-Cliff Ambush Troops (蜀军在高处伏击曹军: Archers & Spearmen on high cliffs)
            for (int i = 0; i < _mountainAmbushSlots.Count; i++)
            {
                Vector3 plat = _mountainAmbushSlots[i];
                SpawnSingleUnit(Faction.Shu, UnitType.Archer, plat + new Vector3(-0.75f, 0f, 0f), true, true, 0f, shuDiffMult);
                if (i < 4 + prog.State.extraArmyCountLevel)
                {
                    UnitType secondType = (i % 2 == 0) ? UnitType.Archer : UnitType.Spearman;
                    SpawnSingleUnit(Faction.Shu, secondType, plat + new Vector3(0.75f, 0f, 0f), true, true, 0f, shuDiffMult);
                }
            }

            // 3) Jiange High-Cliff Ambush Troops (曹军会在剑阁遭遇伏击)
            for (int i = 0; i < _jiangeAmbushSlots.Count; i++)
            {
                Vector3 plat = _jiangeAmbushSlots[i];
                SpawnSingleUnit(Faction.Shu, UnitType.Archer, plat + new Vector3(-0.65f, 0f, 0f), true, true, 0f, shuDiffMult);
                SpawnSingleUnit(Faction.Shu, UnitType.Spearman, plat + new Vector3(0.65f, 0f, 0f), true, true, 0f, shuDiffMult);
            }

            // 4) Ground Garrison Squads inside Inner City & Jiange Chokepoints (Shields, Spearmen, Cavalry)
            UnitType[] garrisonCycle = { UnitType.Shield, UnitType.Spearman, UnitType.Cavalry, UnitType.Shield, UnitType.Spearman, UnitType.Cavalry };
            int totalGroundSlots = Mathf.Min(_groundGarrisonSlots.Count, 4 + prog.State.extraArmyCountLevel);
            for (int i = 0; i < totalGroundSlots; i++)
            {
                Vector3 gpos = _groundGarrisonSlots[i];
                SpawnSingleUnit(Faction.Shu, garrisonCycle[i % garrisonCycle.Length], gpos, false, true, 0f, shuDiffMult);
            }
        }

        private IEnumerator SpawnWeiAssaultWavesRoutine()
        {
            var prog = PlayerProgressionManager.Instance;
            CombatRules.GetDifficultyMultipliers(prog.State.difficulty, out float weiDiffMult, out _, out _);

            float[] lanes = { -0.85f, 0.85f, 0.0f, -1.1f, 1.1f };

            for (int wave = 1; wave <= TotalWaves; wave++)
            {
                CurrentWave = wave;

                // Each wave is led by 1 of the 3 randomly chosen Cao Wei Generals + Siege Battering Ram + 4 Combat Troop types!
                if (wave - 1 < _activeWeiGenerals.Count)
                {
                    var weiGenDef = _activeWeiGenerals[wave - 1];
                    var weiGenUnit = SpawnSingleUnit(Faction.Wei, UnitType.General, WeiCampWorldPos, false, false, 0f, weiDiffMult, weiGenDef);
                    _activeWeiGeneralUnits.Add(weiGenUnit);
                    yield return new WaitForSeconds(0.95f);
                }

                // Siege Battering Ram pushing from Cao Wei Camp all the way to the Central City Gate!
                if (!CityGate.IsBreached)
                {
                    SpawnSingleUnit(Faction.Wei, UnitType.SiegeRam, WeiCampWorldPos, false, false, 0f, weiDiffMult);
                    yield return new WaitForSeconds(1.15f);
                }

                // Marching column of Shield, Spearman, Cavalry, and Archer troops
                UnitType[] waveSquad =
                {
                    UnitType.Shield, UnitType.Shield,
                    UnitType.Spearman, UnitType.Spearman,
                    UnitType.Cavalry, UnitType.Cavalry,
                    UnitType.Archer, UnitType.Archer
                };

                for (int i = 0; i < waveSquad.Length; i++)
                {
                    float lane = lanes[i % lanes.Length];
                    SpawnSingleUnit(Faction.Wei, waveSquad[i], WeiCampWorldPos + new Vector3(0f, 0f, lane), false, false, lane, weiDiffMult);
                    yield return new WaitForSeconds(0.75f);
                }

                if (wave < TotalWaves)
                {
                    yield return new WaitForSeconds(5.5f);
                }
            }

            _allWavesFinishedSpawning = true;
        }

        public UnitController SpawnSingleUnit(
            Faction faction,
            UnitType type,
            Vector3 worldPos,
            bool isOnHighCliff,
            bool isStationaryDefender,
            float laneOffsetZ,
            float difficultyMult,
            GeneralDefinition generalDef = null)
        {
            if (_unitsContainer == null)
            {
                _unitsContainer = new GameObject("BattleUnitsContainer").transform;
            }

            GetFactionStatMultipliers(
                faction,
                type,
                isOnHighCliff,
                out float atkMult,
                out float defMult,
                out float hpMult,
                out float speedMult,
                out float atkSpeedMult,
                out float rangeMult);

            string goName = generalDef != null
                ? $"{faction}_General_{generalDef.displayName}"
                : $"{faction}_{type}_{(_weiUnits.Count + _shuUnits.Count)}";

            var go = new GameObject(goName);
            go.transform.SetParent(_unitsContainer, false);
            var ctrl = go.AddComponent<UnitController>();
            ctrl.Initialize(
                faction,
                type,
                worldPos,
                isOnHighCliff,
                isStationaryDefender,
                laneOffsetZ,
                difficultyMult,
                atkMult,
                defMult,
                hpMult,
                speedMult,
                atkSpeedMult,
                rangeMult,
                generalDef);

            if (faction == Faction.Wei) _weiUnits.Add(ctrl);
            else _shuUnits.Add(ctrl);

            return ctrl;
        }

        // ======================================================================
        // PASSIVE AURA & COUNTER DAMAGE CALCULATION
        // ======================================================================
        public void GetFactionStatMultipliers(
            Faction faction,
            UnitType unitType,
            bool isOnHighCliff,
            out float atkMult,
            out float defMult,
            out float hpMult,
            out float speedMult,
            out float atkSpeedMult,
            out float rangeMult)
        {
            atkMult = 1f;
            defMult = 1f;
            hpMult = 1f;
            speedMult = 1f;
            atkSpeedMult = 1f;
            rangeMult = 1f;

            // Apply Player's Wood/Iron Upgrades to Defender (Shu)
            if (faction == Faction.Shu && PlayerProgressionManager.Instance != null)
            {
                atkMult *= PlayerProgressionManager.Instance.GetAttackUpgradeMultiplier();
                defMult *= PlayerProgressionManager.Instance.GetDefenseUpgradeMultiplier();
                hpMult *= PlayerProgressionManager.Instance.GetHealthUpgradeMultiplier();
            }

            var ownGenerals = faction == Faction.Shu ? _activeShuGenerals : _activeWeiGenerals;
            var enemyGenerals = faction == Faction.Shu ? _activeWeiGenerals : _activeShuGenerals;

            if (ownGenerals != null)
            {
                foreach (var g in ownGenerals)
                {
                    if (g == null) continue;
                    switch (g.passiveType)
                    {
                        case PassiveEffectType.AllArmyAttackUp:
                            atkMult += g.passiveValue; // e.g. Guan Yu +10% all army ATK
                            break;
                        case PassiveEffectType.CavalrySpeedUp:
                            if (unitType == UnitType.Cavalry) speedMult += g.passiveValue; // e.g. Zhang Liao +10% Cavalry speed
                            break;
                        case PassiveEffectType.SpearCavAttackSpeedUp:
                            if (unitType == UnitType.Spearman || unitType == UnitType.Cavalry || unitType == UnitType.Archer)
                                atkSpeedMult += g.passiveValue;
                            break;
                        case PassiveEffectType.CavalryCleaveUp:
                            if (unitType == UnitType.Cavalry) atkMult += g.passiveValue;
                            break;
                        case PassiveEffectType.ArcherRangeAndAtkUp:
                            if (unitType == UnitType.Archer)
                            {
                                atkMult += g.passiveValue;
                                rangeMult += g.passiveValue;
                            }
                            break;
                        case PassiveEffectType.BalancedAtkDefUp:
                            atkMult += g.passiveValue;
                            defMult += g.passiveValue;
                            break;
                        case PassiveEffectType.HighGroundAmbushDamageUp:
                            if (isOnHighCliff) atkMult += g.passiveValue;
                            break;
                        case PassiveEffectType.AllArmyMaxHpUp:
                            hpMult += g.passiveValue;
                            break;
                    }
                }
            }

            // Enemy debuff passives (e.g. Zhang Fei reduces enemy defense by 5%!)
            if (enemyGenerals != null)
            {
                foreach (var eg in enemyGenerals)
                {
                    if (eg == null) continue;
                    if (eg.passiveType == PassiveEffectType.EnemyDefenseDown)
                    {
                        defMult = Mathf.Max(0.5f, defMult - eg.passiveValue);
                    }
                }
            }
        }

        public float ComputeAttackDamage(UnitController attacker, UnitController defender, float skillMultiplier = 1.0f, float ignoreDefRatio = 0f)
        {
            float counterMult = CombatRules.GetCounterMultiplier(attacker.Type, defender.Type);
            float highGroundBonus = (attacker.IsOnHighCliff && !defender.IsOnHighCliff) ? 1.15f : 1.0f;

            float effectiveDef = defender.DefenseStat * (1f - Mathf.Clamp01(ignoreDefRatio));
            float rawMitigated = Mathf.Max(4f, attacker.AttackStat * skillMultiplier - effectiveDef * 0.42f);
            float dmg = rawMitigated * counterMult * highGroundBonus;

            // Check Defender damage-reduction passives (e.g., Zhuge Liang / Guo Jia / Dian Wei)
            var defGenerals = defender.UnitFaction == Faction.Shu ? _activeShuGenerals : _activeWeiGenerals;
            if (defGenerals != null)
            {
                foreach (var g in defGenerals)
                {
                    if (g == null) continue;
                    if (g.passiveType == PassiveEffectType.DamageReductionAll)
                        dmg *= (1f - g.passiveValue);
                    else if (g.passiveType == PassiveEffectType.SiegeAndShieldGuard &&
                             (defender.Type == UnitType.Shield || defender.Type == UnitType.SiegeRam))
                        dmg *= (1f - g.passiveValue);
                }
            }

            // Check Attacker focus/skill passives (e.g., Xu Chu / Pang Tong / Sima Yi)
            var atkGenerals = attacker.UnitFaction == Faction.Shu ? _activeShuGenerals : _activeWeiGenerals;
            if (atkGenerals != null)
            {
                foreach (var g in atkGenerals)
                {
                    if (g == null) continue;
                    if (g.passiveType == PassiveEffectType.SingleTargetFocusUp && skillMultiplier <= 1.01f)
                        dmg *= (1f + g.passiveValue);
                    else if (g.passiveType == PassiveEffectType.ChainSkillDamageUp && skillMultiplier > 1.01f)
                        dmg *= (1f + g.passiveValue);
                }
            }

            return Mathf.Max(2f, dmg);
        }

        // ======================================================================
        // MAIN FRAME UPDATE: COMBAT, SIEGE GATE SLAM, SKILLS, ANTI-CLIPPING, WIN/LOSE
        // ======================================================================
        private void Update()
        {
            HandleBattleHotkeys();

            if (IsPaused) return;

            float dt = Time.deltaTime;
            ResolveGroundUnitSeparation(dt);

            if (CurrentState != BattleState.CombatPreGate &&
                CurrentState != BattleState.GateBreachedTransition &&
                CurrentState != BattleState.CombatJiange)
            {
                return;
            }

            TickFactionUnits(_weiUnits, _shuUnits, dt, isAttackingWei: true);
            TickFactionUnits(_shuUnits, _weiUnits, dt, isAttackingWei: false);
            ResolveGroundUnitSeparation(dt);
            AutoCastGeneralSkillsIfReady();
            CheckVictoryOrDefeatConditions();
        }

        private void HandleBattleHotkeys()
        {
            if (PlayerProgressionManager.Instance == null) return;
            var keys = PlayerProgressionManager.Instance.State.keyBindings;

            if (Input.GetKeyDown(keys.skill1Key)) TryCastShuGeneralSkill(0);
            if (Input.GetKeyDown(keys.skill2Key)) TryCastShuGeneralSkill(1);
            if (Input.GetKeyDown(keys.skill3Key)) TryCastShuGeneralSkill(2);

            if (Input.GetKeyDown(keys.pauseKey)) TogglePause();
            if (Input.GetKeyDown(keys.speedToggleKey)) CycleBattleSpeed();
        }

        public void TogglePause()
        {
            IsPaused = !IsPaused;
            Time.timeScale = IsPaused ? 0f : BattleSpeedMultiplier;
        }

        public void CycleBattleSpeed()
        {
            BattleSpeedMultiplier = BattleSpeedMultiplier < 1.5f ? 2.0f : 1.0f;
            if (!IsPaused) Time.timeScale = BattleSpeedMultiplier;
        }

        private void TickFactionUnits(List<UnitController> allies, List<UnitController> enemies, float dt, bool isAttackingWei)
        {
            bool gateBreached = CityGate != null && CityGate.IsBreached;
            float gateX = CityGate != null ? CityGate.transform.position.x : 0f;

            for (int i = 0; i < allies.Count; i++)
            {
                var unit = allies[i];
                if (unit == null || unit.IsDead) continue;

                unit.TickTimers(dt);

                // Special behavior for Siege Battering Ram: marches from Wei Camp straight to City Gate and hits Gate for 2,000 HP!
                if (isAttackingWei && unit.Type == UnitType.SiegeRam && CityGate != null && !CityGate.IsBreached)
                {
                    float distToGate = Mathf.Abs(gateX - unit.transform.position.x);
                    if (distToGate <= 2.35f)
                    {
                        if (unit.CanAttackNow())
                        {
                            unit.MarkAttackExecuted();
                            CityGate.ApplyBatteringRamHit();
                        }
                        continue;
                    }
                    unit.AdvanceAlongWaypoints(_roadWaypoints, dt, false, gateX);
                    continue;
                }

                // Find nearest living enemy within attack range
                UnitController target = FindBestEnemyTarget(unit, enemies);
                if (target != null)
                {
                    unit.FaceTowardWorldPoint(target.transform.position);
                    if (unit.CanAttackNow())
                    {
                        unit.MarkAttackExecuted();
                        PerformUnitAttack(unit, target);
                    }
                }
                else if (isAttackingWei)
                {
                    // March forward along winding mountain road -> inner city -> Jiange!
                    unit.AdvanceAlongWaypoints(_roadWaypoints, dt, gateBreached, gateX);
                }
            }
        }

        private UnitController FindBestEnemyTarget(UnitController seeker, List<UnitController> enemies)
        {
            UnitController best = null;
            float bestScore = float.MaxValue;
            float range = seeker.AttackRange;

            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;

                // Ground melee units cannot hit Shu archers high up on 3.8m mountain cliffs!
                if (!seeker.IsOnHighCliff && e.IsOnHighCliff && seeker.Type != UnitType.Archer && seeker.Type != UnitType.General)
                    continue;

                float planarDist = Vector2.Distance(
                    new Vector2(seeker.transform.position.x, seeker.transform.position.z),
                    new Vector2(e.transform.position.x, e.transform.position.z));

                if (planarDist <= range)
                {
                    // Prioritize Siege Battering Rams slightly for Shu ambushers near the gate, otherwise closest enemy
                    float priorityBias = (seeker.UnitFaction == Faction.Shu && e.Type == UnitType.SiegeRam) ? -1.5f : 0f;
                    if (planarDist + priorityBias < bestScore)
                    {
                        bestScore = planarDist + priorityBias;
                        best = e;
                    }
                }
            }
            return best;
        }

        private void PerformUnitAttack(UnitController attacker, UnitController defender)
        {
            float dmg = ComputeAttackDamage(attacker, defender);
            bool isRanged = attacker.Type == UnitType.Archer || attacker.IsOnHighCliff;

            if (isRanged)
            {
                Color arrowCol = attacker.UnitFaction == Faction.Shu
                    ? new Color(1.0f, 0.52f, 0.14f)
                    : new Color(0.75f, 0.85f, 1.0f);
                BattleVfxAndCameraController.Instance?.SpawnArrowProjectile(
                    attacker.transform.position + Vector3.up * 1.25f,
                    defender.transform.position + Vector3.up * 0.95f,
                    arrowCol);
                AudioManager.Instance?.PlayArrowShot();
            }
            else
            {
                AudioManager.Instance?.PlayMeleeClash();
            }

            defender.ReceiveDirectDamage(dmg);

            // Check Xiahou Dun thorns reflect passive
            if (!isRanged && !defender.IsDead)
            {
                var defGens = defender.UnitFaction == Faction.Shu ? _activeShuGenerals : _activeWeiGenerals;
                if (defGens != null)
                {
                    foreach (var g in defGens)
                    {
                        if (g != null && g.passiveType == PassiveEffectType.ThornsReflect)
                        {
                            attacker.ReceiveDirectDamage(dmg * g.passiveValue);
                        }
                    }
                }
            }
        }

        // ======================================================================
        // ANTI-CLIPPING SEPARATION SOLVER ("确保没有穿模")
        // ======================================================================
        private void ResolveGroundUnitSeparation(float dt)
        {
            var groundUnits = new List<UnitController>();
            foreach (var u in _weiUnits) if (u != null && !u.IsDead && !u.IsOnHighCliff) groundUnits.Add(u);
            foreach (var u in _shuUnits) if (u != null && !u.IsDead && !u.IsOnHighCliff) groundUnits.Add(u);

            bool gateClosed = CityGate != null && !CityGate.IsBreached;
            float gateX = CityGate != null ? CityGate.transform.position.x : 0f;

            for (int pass = 0; pass < 3; pass++)
            {
                for (int i = 0; i < groundUnits.Count; i++)
                {
                    var a = groundUnits[i];
                    for (int j = i + 1; j < groundUnits.Count; j++)
                    {
                        var b = groundUnits[j];
                        float minDist = (a.SeparationRadius + b.SeparationRadius) * 0.88f;
                        Vector3 delta = a.transform.position - b.transform.position;
                        delta.y = 0f;
                        float dist = delta.magnitude;
                        if (dist < minDist)
                        {
                            Vector3 pushDir;
                            if (dist > 0.001f)
                            {
                                pushDir = delta / dist;
                                // Fan out laterally when crowding colinearly along road / closed City Gate
                                if (Mathf.Abs(delta.z) < 0.12f)
                                {
                                    float lateralSign = ((i + j) % 2 == 0) ? 1f : -1f;
                                    pushDir = new Vector3(pushDir.x, 0f, lateralSign * 0.55f).normalized;
                                }
                            }
                            else
                            {
                                pushDir = new Vector3((i % 2 == 0) ? -0.6f : 0.6f, 0f, (j % 2 == 0) ? 0.8f : -0.8f).normalized;
                            }

                            float overlap = minDist - dist;
                            Vector3 shift = pushDir * (overlap * 0.55f);

                            if (!a.IsStationaryDefender)
                            {
                                Vector3 pa = ClampToRoadCorridor(a.transform.position + shift, a.GroundElevationY, gateClosed && a.UnitFaction == Faction.Wei, gateX, a.Type);
                                a.transform.position = pa;
                            }
                            if (!b.IsStationaryDefender)
                            {
                                Vector3 pb = ClampToRoadCorridor(b.transform.position - shift, b.GroundElevationY, gateClosed && b.UnitFaction == Faction.Wei, gateX, b.Type);
                                b.transform.position = pb;
                            }
                        }
                    }
                }
            }
        }

        private Vector3 ClampToRoadCorridor(Vector3 pos, float groundY, bool blockBeforeGate, float gateX, UnitType unitType)
        {
            pos.y = groundY;
            if (blockBeforeGate)
            {
                float maxPreGateX = unitType == UnitType.SiegeRam ? (gateX - 2.0f) : (gateX - 2.55f);
                pos.x = Mathf.Min(pos.x, maxPreGateX);
            }

            // Keep unit strictly inside flat road ribbon around nearest road waypoint so it never clips into cliff slopes!
            if (_roadWaypoints.Count > 0)
            {
                float bestDx = float.MaxValue;
                float centerZ = pos.z;
                for (int i = 0; i < _roadWaypoints.Count; i++)
                {
                    float dx = Mathf.Abs(_roadWaypoints[i].x - pos.x);
                    if (dx < bestDx)
                    {
                        bestDx = dx;
                        centerZ = _roadWaypoints[i].z;
                    }
                }
                pos.z = Mathf.Clamp(pos.z, centerZ - 1.85f, centerZ + 1.85f);
            }
            return pos;
        }

        // ======================================================================
        // 20 GENERALS ACTIVE SKILLS (10s COOLDOWN + 2D CUT-IN + SHOUT + VFX)
        // ======================================================================
        private void AutoCastGeneralSkillsIfReady()
        {
            // Enemy Cao Wei 3 generals cast automatically when 10s CD reaches 0 and enemies exist
            foreach (var weiGen in _activeWeiGeneralUnits)
            {
                if (weiGen == null || weiGen.IsDead || weiGen.IsStunned) continue;
                if (weiGen.ActiveSkillCooldownRemaining <= 0.001f && HasAnyLivingUnit(_shuUnits))
                {
                    ExecuteGeneralActiveSkill(weiGen);
                }
            }

            // Player's Shu generals can be cast manually via Q/W/E or UI click, OR auto-cast if toggled on
            if (PlayerProgressionManager.Instance != null && PlayerProgressionManager.Instance.State.autoCastShuSkills)
            {
                for (int i = 0; i < _activeShuGeneralUnits.Count; i++)
                {
                    var shuGen = _activeShuGeneralUnits[i];
                    if (shuGen != null && !shuGen.IsDead && shuGen.ActiveSkillCooldownRemaining <= 0.001f && HasAnyLivingUnit(_weiUnits))
                    {
                        TryCastShuGeneralSkill(i);
                    }
                }
            }
        }

        public bool TryCastShuGeneralSkill(int generalSlotIndex)
        {
            if (generalSlotIndex < 0 || generalSlotIndex >= _activeShuGeneralUnits.Count)
                return false;

            var genUnit = _activeShuGeneralUnits[generalSlotIndex];
            if (genUnit == null || genUnit.IsDead || genUnit.IsStunned)
                return false;
            if (genUnit.ActiveSkillCooldownRemaining > 0.001f)
                return false;

            return ExecuteGeneralActiveSkill(genUnit);
        }

        public bool ExecuteGeneralActiveSkill(UnitController caster)
        {
            if (caster == null || caster.IsDead || !caster.IsGeneral) return false;
            var def = caster.GeneralDef;

            var enemies = caster.UnitFaction == Faction.Shu ? _weiUnits : _shuUnits;
            var allies = caster.UnitFaction == Faction.Shu ? _shuUnits : _weiUnits;

            var affectedTargets = SelectSkillTargets(caster, enemies, allies, def.skillPattern);

            // Reset cooldown strictly to 10.0 seconds ("cd全部10秒")!
            caster.ResetSkillCooldownToTenSeconds();

            // 1. Trigger 2D General Portrait Cut-In Flash + Calligraphy Battle Cry Shout!
            OnSkillCutInTriggered?.Invoke(def, caster.UnitFaction);

            // 2. Play Dedicated Skill Audio SFX!
            AudioManager.Instance?.PlaySfx(def.skillSfxResource, 1.0f);

            // 3. Spawn World Floating Battle Cry & 3D Particle Skill VFX!
            BattleVfxAndCameraController.Instance?.SpawnFloatingCallout(
                caster.transform.position + Vector3.up * 3.8f,
                def.battleCry,
                def.vfxPrimaryColor,
                1.85f,
                0.16f);
            BattleVfxAndCameraController.Instance?.SpawnSkillVfx(def, caster.transform.position, affectedTargets);

            // 4. Apply Gameplay Damage / Burn / Stun / Heal per General's Skill Pattern!
            switch (def.skillPattern)
            {
                case ActiveSkillPattern.DragonBladeSweep: // 关羽 过关斩将 / 徐晃 长驱直入
                    foreach (var t in affectedTargets)
                    {
                        float dmg = ComputeAttackDamage(caster, t, 2.35f, 0.25f);
                        t.ReceiveDirectDamage(dmg);
                    }
                    break;

                case ActiveSkillPattern.ThunderRoarStun: // 张飞 当阳喝断
                    foreach (var t in affectedTargets)
                    {
                        float dmg = ComputeAttackDamage(caster, t, 1.85f, 0.20f);
                        t.ReceiveDirectDamage(dmg);
                        t.ApplyStun(1.8f);
                    }
                    break;

                case ActiveSkillPattern.SevenPierces: // 赵云 七进七出
                    foreach (var t in affectedTargets)
                    {
                        float dmg = ComputeAttackDamage(caster, t, 2.55f, 0.35f);
                        t.ReceiveDirectDamage(dmg);
                    }
                    break;

                case ActiveSkillPattern.RedCliffsFirestorm: // 诸葛亮 火烧赤壁 (放火烧几个敌军) / 庞统 连环火计
                    foreach (var t in affectedTargets)
                    {
                        float burstDmg = ComputeAttackDamage(caster, t, 1.95f, 0.20f);
                        t.ReceiveDirectDamage(burstDmg);
                        t.ApplyBurn(24f, 4.0f);
                    }
                    break;

                case ActiveSkillPattern.SnipeHeavyTarget: // 黄忠 百步穿杨 / 夏侯渊 虎步关右
                    foreach (var t in affectedTargets)
                    {
                        float dmg = ComputeAttackDamage(caster, t, 3.10f, 0.40f);
                        t.ReceiveDirectDamage(dmg);
                    }
                    break;

                case ActiveSkillPattern.RallyAndHeal: // 曹操 / 法正 / 郭嘉 / 张郃
                    foreach (var ally in allies)
                    {
                        if (ally != null && !ally.IsDead)
                            ally.Heal(ally.MaxHp * 0.22f);
                    }
                    break;

                default: // CavalryStampede, TacticalDrain, BerserkShockwave
                    foreach (var t in affectedTargets)
                    {
                        float dmg = ComputeAttackDamage(caster, t, 2.15f, 0.15f);
                        t.ReceiveDirectDamage(dmg);
                    }
                    caster.Heal(caster.MaxHp * 0.08f);
                    break;
            }

            return true;
        }

        private List<UnitController> SelectSkillTargets(
            UnitController caster,
            List<UnitController> enemies,
            List<UnitController> allies,
            ActiveSkillPattern pattern)
        {
            var livingEnemies = new List<UnitController>();
            foreach (var e in enemies)
            {
                if (e != null && !e.IsDead) livingEnemies.Add(e);
            }

            if (pattern == ActiveSkillPattern.RallyAndHeal || livingEnemies.Count == 0)
                return livingEnemies;

            if (pattern == ActiveSkillPattern.SnipeHeavyTarget)
            {
                livingEnemies.Sort((a, b) => b.CurrentHp.CompareTo(a.CurrentHp));
                return livingEnemies.GetRange(0, Mathf.Min(2, livingEnemies.Count));
            }

            // Sort by proximity to caster (or vanguard progress for global strategist skills like Zhuge Liang's Red Cliffs Fire!)
            if (pattern == ActiveSkillPattern.RedCliffsFirestorm && caster.UnitFaction == Faction.Shu)
            {
                livingEnemies.Sort((a, b) => b.transform.position.x.CompareTo(a.transform.position.x));
                return livingEnemies.GetRange(0, Mathf.Min(5, livingEnemies.Count));
            }

            livingEnemies.Sort((a, b) =>
                Vector3.Distance(caster.transform.position, a.transform.position)
                    .CompareTo(Vector3.Distance(caster.transform.position, b.transform.position)));

            int maxTargets = pattern == ActiveSkillPattern.ThunderRoarStun ? 6 : 4;
            return livingEnemies.GetRange(0, Mathf.Min(maxTargets, livingEnemies.Count));
        }

        // ======================================================================
        // GATE BREACH EVENT -> WEI SHOUTS "冲啊！" & CHARGES INTO JIANGE
        // ======================================================================
        private void HandleCityGateBreached()
        {
            CurrentState = BattleState.CombatJiange;

            // Pan camera slightly toward Gate & Jiange pass while shaking for 3.0s
            BattleVfxAndCameraController.Instance?.FocusCameraOnX(4.0f);

            // Every living Cao Wei unit shouts "冲啊！" and charges into the inner city toward Jiange!
            foreach (var wei in _weiUnits)
            {
                if (wei != null && !wei.IsDead)
                {
                    wei.TriggerWeiGateBreachChargeShout();
                }
            }

            OnGateBreachBannerTriggered?.Invoke();
        }

        private void CheckVictoryOrDefeatConditions()
        {
            // 1. Defeat Condition ("曹军如果通过剑阁则game over"):
            float failThresholdX = JiangeExitWorldPos.x - 0.8f;
            for (int i = 0; i < _weiUnits.Count; i++)
            {
                var w = _weiUnits[i];
                if (w != null && !w.IsDead && w.transform.position.x >= failThresholdX)
                {
                    CurrentState = BattleState.Defeat;
                    AudioManager.Instance?.PlayDefeat();
                    OnBattleEnded?.Invoke(BattleState.Defeat, null);
                    return;
                }
            }

            // 2. Victory Condition ("如果守方赢了，则会掉落木材，铁和金币"):
            if (_allWavesFinishedSpawning && !HasAnyLivingUnit(_weiUnits))
            {
                CurrentState = BattleState.Victory;
                AudioManager.Instance?.PlayVictory();
                LastVictoryLoot = PlayerProgressionManager.Instance.AwardVictoryLoot(
                    PlayerProgressionManager.Instance.State.difficulty);
                OnBattleEnded?.Invoke(BattleState.Victory, LastVictoryLoot);
            }
        }

        private static bool HasAnyLivingUnit(List<UnitController> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && !list[i].IsDead) return true;
            }
            return false;
        }
    }
}
