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
        public Vector3 WeiCampGateWorldPos { get; private set; }
        public Vector3 CityGateWorldPos { get; private set; }
        public Vector3 JiangeExitWorldPos { get; private set; }

        public IReadOnlyList<Vector3> RoadWaypoints => _roadWaypoints;
        public IReadOnlyList<Vector3> MountainAmbushSlots => _mountainAmbushSlots;
        public IReadOnlyList<Vector3> GateTopHeroSlots => _gateTopHeroSlots;
        public IReadOnlyList<Vector3> CityWallSlots => _cityWallSlots;
        public IReadOnlyList<Vector3> JiangeAmbushSlots => _jiangeAmbushSlots;
        public IReadOnlyList<Vector3> GroundGarrisonSlots => _groundGarrisonSlots;

        public IReadOnlyList<UnitController> WeiUnits => _weiUnits;
        public IReadOnlyList<UnitController> ShuUnits => _shuUnits;
        public IReadOnlyList<UnitController> ActiveShuGeneralUnits => _activeShuGeneralUnits;
        public IReadOnlyList<UnitController> ActiveWeiGeneralUnits => _activeWeiGeneralUnits;
        public IReadOnlyList<GeneralDefinition> ActiveWeiGenerals => _activeWeiGenerals;
        public IReadOnlyList<GeneralDefinition> ActiveShuGenerals => _activeShuGenerals;

        public int CurrentLevel { get; private set; } = 1;
        public int CurrentWave { get; private set; }
        public int TotalWaves { get; private set; } = 3;
        public LevelConfig ActiveLevelConfig { get; private set; }
        public bool AllWavesFinishedSpawning => _allWavesFinishedSpawning;
        public bool IsPaused { get; private set; }
        public float BattleSpeedMultiplier { get; private set; } = 1.0f;
        public LootReward LastVictoryLoot { get; private set; }

        // Tactical Counter Gameplay: Command Grain (粮草) & Random Wave Archetype Intel
        public float BattleGrain { get; private set; } = 120f;
        public const float MaxBattleGrain = 300f;
        public const float DeploySquadGrainCost = 40f;
        public UnitType CurrentWaveMainTroop { get; private set; } = UnitType.Cavalry;
        public UnitType RecommendedCounterTroop => CombatRules.GetCounterUnitType(CurrentWaveMainTroop);
        public bool IsBattleActive =>
            CurrentState == BattleState.CombatPreGate ||
            CurrentState == BattleState.GateBreachedTransition ||
            CurrentState == BattleState.CombatJiange;

        public event Action<GeneralDefinition, Faction> OnSkillCutInTriggered;
        public event Action OnGateBreachBannerTriggered;
        public event Action<BattleState, LootReward> OnBattleEnded;
        public event Action<int, int, UnitType, UnitType> OnWaveIntelAnnounced;

        private readonly List<Vector3> _roadWaypoints = new List<Vector3>();
        private readonly List<Vector3> _mountainAmbushSlots = new List<Vector3>();
        private readonly List<Vector3> _gateTopHeroSlots = new List<Vector3>();
        private readonly List<Vector3> _cityWallSlots = new List<Vector3>();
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
        private int _tacticalDeployCounter;
        private float _lastCounterCalloutTime;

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
                PlayerProgressionManager.Instance.State.sfxVolume,
                PlayerProgressionManager.Instance.State.voiceVolume);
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

            // Warm sandy desert-canyon lighting & golden-ochre atmospheric haze
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.46f, 0.40f, 0.33f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.24f, 0.20f, 0.16f, 1f);
            RenderSettings.fogDensity = 0.0028f;

            if (FindFirstObjectByType<Light>() == null)
            {
                var sunGo = new GameObject("DirectionalWarSunLight");
                var light = sunGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1.0f, 0.89f, 0.72f, 1f);
                light.intensity = 1.42f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.74f;
                sunGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);

                var rimGo = new GameObject("CoolRimFillLight");
                var rim = rimGo.AddComponent<Light>();
                rim.type = LightType.Directional;
                rim.color = new Color(0.76f, 0.68f, 0.56f, 1f);
                rim.intensity = 0.42f;
                rim.shadows = LightShadows.None;
                rimGo.transform.rotation = Quaternion.Euler(32f, 145f, 0f);
            }
        }

        public void SetupTerrainAndExtractLayout()
        {
            if (TerrainObject != null) Destroy(TerrainObject);
            _roadWaypoints.Clear();
            _mountainAmbushSlots.Clear();
            _gateTopHeroSlots.Clear();
            _cityWallSlots.Clear();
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
                Transform weiGateMarker = FindChildContaining(TerrainObject.transform, "Marker_WeiCampGate");
                Transform gateMarker = FindChildContaining(TerrainObject.transform, "Marker_CityGate");
                Transform exitMarker = FindChildContaining(TerrainObject.transform, "Marker_JiangeExit");

                if (weiMarker != null && gateMarker != null && exitMarker != null)
                {
                    WeiCampWorldPos = weiMarker.position;
                    WeiCampGateWorldPos = weiGateMarker != null ? weiGateMarker.position : (WeiCampWorldPos + new Vector3(5.3f, 0f, 0f));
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
                    for (int i = 0; i < 2; i++)
                    {
                        var gh = FindChildContaining(TerrainObject.transform, $"Marker_GateTopHero_{i}");
                        if (gh != null) _gateTopHeroSlots.Add(gh.position);
                    }
                    for (int i = 0; i < 14; i++)
                    {
                        var cw = FindChildContaining(TerrainObject.transform, $"Marker_CityWallSlot_{i:D2}");
                        if (cw != null) _cityWallSlots.Add(cw.position);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        var jp = FindChildContaining(TerrainObject.transform, $"Marker_JiangeAmbush_{i}");
                        if (jp != null) _jiangeAmbushSlots.Add(jp.position);
                    }
                    for (int i = 0; i < 10; i++)
                    {
                        var gp = FindChildContaining(TerrainObject.transform, $"Marker_GroundGarrison_{i:D2}")
                                 ?? FindChildContaining(TerrainObject.transform, $"Marker_GroundGarrison_{i}");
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
                    WeiCampGateWorldPos = WeiCampWorldPos + new Vector3(5.3f, 0f, 0f);
                    CityGateWorldPos = cfg.cityGate.ToVector3();
                    JiangeExitWorldPos = cfg.jiangeExit.ToVector3();
                    foreach (var v in cfg.roadWaypoints) _roadWaypoints.Add(v.ToVector3());
                    foreach (var v in cfg.mountainAmbushSlots) _mountainAmbushSlots.Add(v.ToVector3());
                    if (cfg.gateTopHeroSlots != null)
                        foreach (var v in cfg.gateTopHeroSlots) _gateTopHeroSlots.Add(v.ToVector3());
                    if (cfg.cityWallSlots != null)
                        foreach (var v in cfg.cityWallSlots) _cityWallSlots.Add(v.ToVector3());
                    foreach (var v in cfg.jiangeAmbushSlots) _jiangeAmbushSlots.Add(v.ToVector3());
                    foreach (var v in cfg.groundGarrisonSlots) _groundGarrisonSlots.Add(v.ToVector3());
                }
            }

            // Ensure Gate Top Hero Slots & City Wall Slots always exist even if old FBX was cached
            if (_gateTopHeroSlots.Count < 2)
            {
                _gateTopHeroSlots.Clear();
                _gateTopHeroSlots.Add(new Vector3(-0.20f, 5.26f, 3.55f));
                _gateTopHeroSlots.Add(new Vector3(-0.20f, 5.26f, -3.55f));
            }
            if (_cityWallSlots.Count == 0)
            {
                foreach (float sign in new[] { 1f, -1f })
                {
                    for (int c = 0; c < 7; c++)
                        _cityWallSlots.Add(new Vector3(-0.25f, 5.22f, sign * (5.1f + c * 1.75f)));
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
                    if (mn.Contains("Road") || mn.Contains("Sand"))
                    {
                        m.mainTexture = texRoad;
                        m.color = new Color(1.0f, 0.94f, 0.82f, 1f);
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
                    }
                    else if (mn.Contains("Cliff") || mn.Contains("Rock") || mn.Contains("Boulder"))
                    {
                        m.mainTexture = texRock;
                        m.color = new Color(0.98f, 0.91f, 0.79f, 1f);
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.14f);
                    }
                    else if (mn.Contains("Needles") || mn.Contains("Foliage") || mn.Contains("Canopy"))
                    {
                        // Keep lush ancient pine / dry cypress greens rich on high-poly tree canopies!
                        m.mainTexture = texGrass;
                        if (mn.Contains("Light") || mn.Contains("Gold"))
                            m.color = new Color(0.58f, 0.68f, 0.42f, 1f);
                        else
                            m.color = new Color(0.36f, 0.50f, 0.30f, 1f);
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.10f);
                    }
                    else if (mn.Contains("Grass") || mn.Contains("Steppe") || mn.Contains("Scrub"))
                    {
                        // Sandy ochre desert steppe terrain
                        m.mainTexture = texGrass;
                        m.color = new Color(1.0f, 0.95f, 0.84f, 1f);
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
                    }
                    else if (mn.Contains("Stone") || mn.Contains("Platform"))
                    {
                        m.mainTexture = texBrick;
                        m.mainTextureScale = new Vector2(3f, 2f);
                        m.color = new Color(0.98f, 0.92f, 0.84f, 1f);
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.18f);
                    }
                    else if (mn.Contains("Roof") || mn.Contains("Tile"))
                    {
                        m.mainTexture = texRoof;
                        m.mainTextureScale = new Vector2(3f, 3f);
                        m.color = Color.white;
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.32f);
                    }
                    else if (mn.Contains("Timber") || mn.Contains("Wood") || mn.Contains("Trunk") || mn.Contains("Bark") || mn.Contains("Juma"))
                    {
                        m.mainTexture = texWood;
                        m.mainTextureScale = new Vector2(2f, 2f);
                        m.color = new Color(0.96f, 0.88f, 0.78f, 1f);
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.16f);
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
                Vector3 campGateRef = WeiCampGateWorldPos != Vector3.zero ? WeiCampGateWorldPos : (WeiCampWorldPos + new Vector3(4.5f, 0f, 0f));
                Vector3[] weiFlagSpots =
                {
                    campGateRef + new Vector3(1.8f, 0f,  3.5f),
                    campGateRef + new Vector3(1.8f, 0f, -3.5f),
                    WeiCampWorldPos + new Vector3(-1.4f, 0f,  4.4f),
                    WeiCampWorldPos + new Vector3(-1.4f, 0f, -4.4f)
                };
                foreach (var spot in weiFlagSpots)
                {
                    var f = Instantiate(weiFlagPrefab, spot, Quaternion.identity);
                    f.name = "Landmark_WeiCampFlag";
                    UnitController.ApplyBannerTexture(f.transform, "Textures/flag_wei");
                    CityGateController.SnapHierarchyBottomToGround(f.transform, spot.y);
                    _battlefieldProps.Add(f);
                }

                // Attach persistent billowing dust & smoke curtain at the Wei Camp Gatehouse!
                var campSmoke = BattleVfxAndCameraController.Instance?.AttachWeiCampAtmosphereVfx(campGateRef);
                if (campSmoke != null) _battlefieldProps.Add(campSmoke);
            }

            if (shuFlagPrefab != null)
            {
                var shuSpots = new List<Vector3>();
                if (_mountainAmbushSlots.Count > 0) shuSpots.Add(_mountainAmbushSlots[0] + new Vector3(-0.8f, 0f, 0.8f));
                if (_mountainAmbushSlots.Count > 2) shuSpots.Add(_mountainAmbushSlots[2] + new Vector3(-0.8f, 0f, 0.8f));
                if (_cityWallSlots.Count >= 12)
                {
                    shuSpots.Add(_cityWallSlots[1] + new Vector3(0.45f, 0f, 0f));
                    shuSpots.Add(_cityWallSlots[5] + new Vector3(0.45f, 0f, 0f));
                    shuSpots.Add(_cityWallSlots[8] + new Vector3(0.45f, 0f, 0f));
                    shuSpots.Add(_cityWallSlots[12] + new Vector3(0.45f, 0f, 0f));
                }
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

            SpawnBattlefieldDecorAndWallBarricades();
        }

        /// <summary>
        /// Spawns battlefield ground decor (fallen flags & discarded armor/shields) and flanking wall-base
        /// cheval-de-frise barricades (拒马阵) at exact surface-sampled FBX terrain markers.
        /// </summary>
        private void SpawnBattlefieldDecorAndWallBarricades()
        {
            // 1. Flanking wall-base Cheval-de-Frise (拒马阵) lining the north & south fortress walls facing Wei
            var jumaPrefab = Resources.Load<GameObject>("Models/Prop_Barricade_Juma");
            if (jumaPrefab != null)
            {
                var wallPositions = CollectTerrainMarkerPositions("Marker_WallJuma_", 12);
                if (wallPositions.Count == 0)
                {
                    float[] fallbackZ = { 5.6f, 8.1f, 10.6f, 13.1f, -7.8f, -10.3f, -12.8f };
                    foreach (float z in fallbackZ)
                        wallPositions.Add(new Vector3(CityGateWorldPos.x - 2.45f, 0f, z));
                }

                for (int i = 0; i < wallPositions.Count; i++)
                {
                    Vector3 pos = wallPositions[i];
                    float yaw = (pos.z > 0f ? 8f : -8f) + ((i % 2 == 0) ? 5f : -5f);
                    var bar = Instantiate(jumaPrefab, pos, Quaternion.Euler(0f, yaw, 0f));
                    bar.name = $"WallFlank_BarricadeJuma_{i}";
                    bar.transform.localScale = Vector3.one * 1.04f;
                    ApplyHdTexturesToHierarchy(bar);
                    CityGateController.SnapHierarchyBottomToGround(bar.transform, pos.y);
                    _battlefieldProps.Add(bar);
                }
            }

            // 2. Discarded Three Kingdoms Armor, Helmets, Cracked Shields & Weapons on the Sandy Battlefield
            var armorPrefab = Resources.Load<GameObject>("Models/Prop_Decor_BattleArmor");
            if (armorPrefab != null)
            {
                var armorPositions = CollectTerrainMarkerPositions("Marker_DecorArmor_", 20);
                if (armorPositions.Count == 0)
                {
                    armorPositions.Add(new Vector3(-32.2f, 0f, 4.4f));
                    armorPositions.Add(new Vector3(-31.5f, 0f, -4.6f));
                    armorPositions.Add(new Vector3(5.4f, 0f, -2.4f));
                }

                float[] armorYaws = { 32f, 148f, 65f, 215f, 110f, 285f, 48f, 175f, 24f, 240f, 132f, 310f };
                for (int i = 0; i < armorPositions.Count; i++)
                {
                    Vector3 pos = armorPositions[i];
                    float yaw = armorYaws[i % armorYaws.Length];
                    float scale = 0.94f + (i % 3) * 0.06f;
                    var prop = Instantiate(armorPrefab, pos, Quaternion.Euler(0f, yaw, 0f));
                    prop.name = $"Decor_BattleArmor_{i}";
                    prop.transform.localScale = Vector3.one * scale;
                    ApplyHdTexturesToHierarchy(prop);
                    CityGateController.SnapHierarchyBottomToGround(prop.transform, pos.y);
                    _battlefieldProps.Add(prop);
                }
            }

            // 3. Fallen / Slanted War Flags stuck in the Sandy Battlefield (Wei & Shu banners)
            var fallenFlagPrefab = Resources.Load<GameObject>("Models/Prop_Decor_FallenFlag");
            if (fallenFlagPrefab != null)
            {
                var flagPositions = CollectTerrainMarkerPositions("Marker_DecorFlag_", 20);
                if (flagPositions.Count == 0)
                {
                    flagPositions.Add(new Vector3(-33.0f, 0f, -5.4f));
                    flagPositions.Add(new Vector3(4.6f, 0f, -3.2f));
                }

                float[] flagYaws = { 28f, 140f, 210f, 72f, 255f, 115f, 305f, 185f, 45f, 160f };
                for (int i = 0; i < flagPositions.Count; i++)
                {
                    Vector3 pos = flagPositions[i];
                    // Left-side closer to Wei camp mostly Wei banners, right-side / gate mostly Shu banners
                    bool isShu = pos.x > -10f ? (i % 3 != 0) : (i % 2 == 1);
                    float yaw = flagYaws[i % flagYaws.Length];
                    float scale = 0.94f + (i % 3) * 0.05f;
                    var prop = Instantiate(fallenFlagPrefab, pos, Quaternion.Euler(0f, yaw, 0f));
                    prop.name = $"Decor_FallenFlag_{i}";
                    prop.transform.localScale = Vector3.one * scale;
                    ApplyHdTexturesToHierarchy(prop);
                    UnitController.ApplyBannerTexture(prop.transform, isShu ? "Textures/flag_shu" : "Textures/flag_wei");
                    CityGateController.SnapHierarchyBottomToGround(prop.transform, pos.y);
                    _battlefieldProps.Add(prop);
                }
            }
        }

        private List<Vector3> CollectTerrainMarkerPositions(string prefix, int maxCount)
        {
            var result = new List<Vector3>();
            if (TerrainObject == null) return result;
            for (int i = 0; i < maxCount; i++)
            {
                var m = FindChildContaining(TerrainObject.transform, $"{prefix}{i:D2}");
                if (m != null) result.Add(m.position);
            }
            return result;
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
            BattleGrain = 120f;
            _tacticalDeployCounter = 0;
            if (PlayerProgressionManager.Instance != null)
            {
                var st = PlayerProgressionManager.Instance.State;
                st.currentLevel = Mathf.Clamp(st.currentLevel, 1, Mathf.Clamp(st.maxUnlockedLevel, 1, 3));
                CurrentLevel = st.currentLevel;
            }
            else
            {
                CurrentLevel = 1;
            }
            ActiveLevelConfig = CombatRules.GetLevelConfig(CurrentLevel);
            TotalWaves = ActiveLevelConfig.waveCount; // Level 1: 3 waves, Level 2: 4 waves, Level 3: 5 waves!
            CurrentWave = 0;
            _allWavesFinishedSpawning = false;

            // 1. Pick 3 Random Cao Wei Generals (from 10 Wei Generals)
            _activeWeiGenerals = PlayerProgressionManager.PickRandomThreeWeiGenerals(randomSeed);

            // 2. Gather Player's Selected Shu Han Generals (from 10 Shu Generals)
            _activeShuGenerals = new List<GeneralDefinition>();
            foreach (var id in PlayerProgressionManager.Instance.State.selectedShuGenerals)
            {
                var def = GeneralDatabase.GetById(id);
                if (def != null) _activeShuGenerals.Add(def);
            }
            if (_activeShuGenerals.Count == 0)
            {
                // Fallback when invoked directly in headless/automated tests with empty slots
                _activeShuGenerals.Add(GeneralDatabase.GetById("shu_guanyu") ?? GeneralDatabase.ShuGenerals[0]);
                _activeShuGenerals.Add(GeneralDatabase.GetById("shu_zhangfei") ?? GeneralDatabase.ShuGenerals[1]);
                _activeShuGenerals.Add(GeneralDatabase.GetById("shu_zhugeliang") ?? GeneralDatabase.ShuGenerals[3]);
            }

            AudioManager.Instance?.StartWarBgm();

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

            // 1) 蜀军三大将精准布防（1个在山上伏击高崖，2个在中路城门城楼上！）
            Vector3[] heroSpots =
            {
                _mountainAmbushSlots.Count > 2 ? _mountainAmbushSlots[2] : new Vector3(-15.5f, 4.05f, 5.8f),
                _gateTopHeroSlots.Count > 0 ? _gateTopHeroSlots[0] : new Vector3(-0.20f, 5.26f, 3.55f),
                _gateTopHeroSlots.Count > 1 ? _gateTopHeroSlots[1] : new Vector3(-0.20f, 5.26f, -3.55f)
            };

            for (int i = 0; i < _activeShuGenerals.Count && i < 3; i++)
            {
                Vector3 pos = heroSpots[i];
                var heroUnit = SpawnSingleUnit(Faction.Shu, UnitType.General, pos, isOnHighCliff: true, isStationaryDefender: true, 0f, shuDiffMult, _activeShuGenerals[i]);
                _activeShuGeneralUnits.Add(heroUnit);
            }

            // 2) 南北城墙女墙守军阵列（整段城墙站满 14 名蜀军弓兵与投矛枪兵居高临下迎敌！）
            for (int i = 0; i < _cityWallSlots.Count; i++)
            {
                Vector3 wallPos = _cityWallSlots[i];
                UnitType wallTroop = (i % 3 == 2) ? UnitType.Spearman : UnitType.Archer;
                SpawnSingleUnit(Faction.Shu, wallTroop, wallPos, isOnHighCliff: true, isStationaryDefender: true, 0f, shuDiffMult);
            }

            // 3) 蜀道两侧高山悬崖伏兵（每座高台 2~3 名弓/枪伏兵，共 14~18 名山上伏军）
            for (int i = 0; i < _mountainAmbushSlots.Count; i++)
            {
                Vector3 plat = _mountainAmbushSlots[i];
                SpawnSingleUnit(Faction.Shu, UnitType.Archer, plat + new Vector3(-0.85f, 0f, -0.35f), true, true, 0f, shuDiffMult);
                SpawnSingleUnit(Faction.Shu, (i % 2 == 0) ? UnitType.Archer : UnitType.Spearman, plat + new Vector3(0.85f, 0f, -0.35f), true, true, 0f, shuDiffMult);
                if (i != 2 && i < 4 + prog.State.extraArmyCountLevel) // Plat 2 already holds Mountain General
                {
                    SpawnSingleUnit(Faction.Shu, UnitType.Archer, plat + new Vector3(0f, 0f, 0.78f), true, true, 0f, shuDiffMult);
                }
            }

            // 4) 剑阁高崖栈道伏兵（8~12 名伏兵在剑阁峡谷设伏）
            for (int i = 0; i < _jiangeAmbushSlots.Count; i++)
            {
                Vector3 plat = _jiangeAmbushSlots[i];
                SpawnSingleUnit(Faction.Shu, UnitType.Archer, plat + new Vector3(-0.75f, 0f, -0.25f), true, true, 0f, shuDiffMult);
                SpawnSingleUnit(Faction.Shu, UnitType.Spearman, plat + new Vector3(0.75f, 0f, -0.25f), true, true, 0f, shuDiffMult);
                if (i < prog.State.extraArmyCountLevel)
                {
                    SpawnSingleUnit(Faction.Shu, UnitType.Archer, plat + new Vector3(0f, 0f, 0.70f), true, true, 0f, shuDiffMult);
                }
            }

            // 5) 城门后方内城与剑阁关口地面精锐拦路军（破门后接战，未破门时严禁隔墙互打！）
            UnitType[] garrisonCycle = { UnitType.Shield, UnitType.Shield, UnitType.Spearman, UnitType.Cavalry, UnitType.Spearman, UnitType.Cavalry };
            int totalGroundSlots = Mathf.Min(_groundGarrisonSlots.Count, 8 + prog.State.extraArmyCountLevel);
            for (int i = 0; i < totalGroundSlots; i++)
            {
                Vector3 gpos = _groundGarrisonSlots[i];
                SpawnSingleUnit(Faction.Shu, garrisonCycle[i % garrisonCycle.Length], gpos, false, true, 0f, shuDiffMult);
            }
        }

        private IEnumerator SpawnWeiAssaultWavesRoutine()
        {
            float[] lanes = { -1.15f, 1.15f, -0.45f, 0.45f, 0.0f, -0.85f, 0.85f };
            UnitType[] wavePool = { UnitType.Cavalry, UnitType.Shield, UnitType.Archer, UnitType.Spearman };
            UnitType prevWaveType = UnitType.SiegeRam;

            for (int wave = 1; wave <= TotalWaves; wave++)
            {
                CurrentWave = wave;

                // Roll a random featured enemy troop archetype for this wave (avoiding back-to-back repeats!)
                UnitType waveMainTroop = wavePool[UnityEngine.Random.Range(0, wavePool.Length)];
                if (waveMainTroop == prevWaveType)
                {
                    int idx = Array.IndexOf(wavePool, waveMainTroop);
                    waveMainTroop = wavePool[(idx + 1 + UnityEngine.Random.Range(0, 3)) % wavePool.Length];
                }
                prevWaveType = waveMainTroop;
                CurrentWaveMainTroop = waveMainTroop;
                OnWaveIntelAnnounced?.Invoke(wave, TotalWaves, waveMainTroop, CombatRules.GetCounterUnitType(waveMainTroop));

                // Brief tactical warning pause (1.6s) so player reads the Wave Intel & deploys counter squads!
                yield return new WaitForSeconds(1.6f);

                // 前3波各由1名随机曹魏大将统率出征（从魏军大营营门踏烟尘杀出！）
                if (wave - 1 < _activeWeiGenerals.Count)
                {
                    var weiGenDef = _activeWeiGenerals[wave - 1];
                    var weiGenUnit = SpawnSingleUnit(Faction.Wei, UnitType.General, WeiCampWorldPos, false, false, 0f, 1.0f, weiGenDef);
                    weiGenUnit.PlayCampMarchOutEmerge();
                    BattleVfxAndCameraController.Instance?.SpawnCampMarchOutDustVfx(WeiCampGateWorldPos);
                    _activeWeiGeneralUnits.Add(weiGenUnit);
                    yield return new WaitForSeconds(0.80f);
                }

                // 每波首辆重型覆铁攻城冲车 (4500 HP)，从大营推出沿中线直逼城门！
                if (!CityGate.IsBreached)
                {
                    var ram = SpawnSingleUnit(Faction.Wei, UnitType.SiegeRam, WeiCampWorldPos, false, false, 0f, 1.0f);
                    ram.PlayCampMarchOutEmerge();
                    BattleVfxAndCameraController.Instance?.SpawnCampMarchOutDustVfx(WeiCampGateWorldPos);
                    yield return new WaitForSeconds(0.95f);
                }

                // 70% 随机主打兵种 + 30% 混编护卫，鼓励玩家按「枪克骑、骑克盾、盾克弓、弓克枪」实时派兵克制！
                UnitType supportA = wavePool[(Array.IndexOf(wavePool, waveMainTroop) + 1) % 4];
                UnitType supportB = wavePool[(Array.IndexOf(wavePool, waveMainTroop) + 3) % 4];
                UnitType[] waveSquad = new UnitType[16];
                for (int k = 0; k < 16; k++)
                {
                    if (k % 5 == 3) waveSquad[k] = supportA;
                    else if (k % 5 == 4) waveSquad[k] = supportB;
                    else waveSquad[k] = waveMainTroop;
                }

                for (int i = 0; i < waveSquad.Length; i++)
                {
                    if (i == 8 && !CityGate.IsBreached)
                    {
                        var ram2 = SpawnSingleUnit(Faction.Wei, UnitType.SiegeRam, WeiCampWorldPos, false, false, 0f, 1.0f);
                        ram2.PlayCampMarchOutEmerge();
                        BattleVfxAndCameraController.Instance?.SpawnCampMarchOutDustVfx(WeiCampGateWorldPos);
                        yield return new WaitForSeconds(0.85f);
                    }

                    // Level 3 spawns Elite Cao Wei Vanguard troops (every 4th soldier is an Elite!)
                    bool spawnElite = ActiveLevelConfig.hasEliteTroops && (i % 4 == 0);
                    float lane = lanes[i % lanes.Length];
                    var soldier = SpawnSingleUnit(Faction.Wei, waveSquad[i], WeiCampWorldPos + new Vector3(0f, 0f, lane), false, false, lane, 1.0f, null, spawnElite);
                    soldier.PlayCampMarchOutEmerge();
                    if (i % 3 == 0)
                        BattleVfxAndCameraController.Instance?.SpawnCampMarchOutDustVfx(WeiCampGateWorldPos + new Vector3(0f, 0f, lane * 0.6f));
                    yield return new WaitForSeconds(0.48f);
                }

                if (wave < TotalWaves)
                {
                    yield return new WaitForSeconds(4.5f);
                }
            }

            _allWavesFinishedSpawning = true;
        }

        /// <summary>
        /// Player deploys a 3-soldier Shu Han tactical counter squad in real time using Command Grain (粮草)!
        /// </summary>
        public bool TryDeployShuTacticalSquad(UnitType troopType)
        {
            if (!IsBattleActive || IsPaused) return false;
            if (troopType != UnitType.Cavalry && troopType != UnitType.Shield &&
                troopType != UnitType.Archer && troopType != UnitType.Spearman)
                return false;
            if (BattleGrain < DeploySquadGrainCost) return false;

            BattleGrain = Mathf.Max(0f, BattleGrain - DeploySquadGrainCost);
            _tacticalDeployCounter++;
            bool gateBreached = CityGate != null && CityGate.IsBreached;
            bool en = PlayerProgressionManager.Instance == null || PlayerProgressionManager.Instance.State.useEnglish;

            Vector3 calloutPos;
            if (troopType == UnitType.Archer)
            {
                // Deploy 3 Archers onto tactical high-ground ambush platforms (or inner Jiange cliffs after breach)
                var slots = gateBreached && _jiangeAmbushSlots.Count > 0 ? _jiangeAmbushSlots : _mountainAmbushSlots;
                Vector3 anchor = slots.Count > 0
                    ? slots[_tacticalDeployCounter % slots.Count]
                    : new Vector3(gateBreached ? 16.0f : -11.0f, 3.85f, 0f);
                calloutPos = anchor;
                Vector3[] offsets = { new Vector3(-0.75f, 0f, 0.35f), new Vector3(0.75f, 0f, 0.35f), new Vector3(0f, 0f, -0.65f) };
                for (int i = 0; i < 3; i++)
                {
                    SpawnSingleUnit(Faction.Shu, UnitType.Archer, anchor + offsets[i], true, true, 0f, 1.0f);
                }
            }
            else
            {
                // Deploy 3 mobile ground counter troops right onto the active frontline to intercept the incoming Wei wave!
                float targetX = gateBreached ? 8.5f : -4.8f;
                float roadZ = SampleRoadZAtX(targetX);
                calloutPos = new Vector3(targetX, 0f, roadZ);
                float[] zOffsets = { -1.1f, 0f, 1.1f };
                for (int i = 0; i < 3; i++)
                {
                    float xOff = (i == 1) ? -0.55f : 0.25f;
                    Vector3 pos = new Vector3(targetX + xOff, 0f, roadZ + zOffsets[i]);
                    var u = SpawnSingleUnit(Faction.Shu, troopType, pos, false, false, zOffsets[i], 1.0f);
                    u.PlayCampMarchOutEmerge();
                }
            }

            AudioManager.Instance?.PlayUiClick();
            BattleVfxAndCameraController.Instance?.SpawnCampMarchOutDustVfx(calloutPos);
            string troopLabel = CombatRules.GetUnitTypeName(troopType, en);
            bool isCountering = troopType == RecommendedCounterTroop;
            string msg = isCountering
                ? (en ? $"★ Counter Squad: {troopLabel}!" : $"★ 克制援军：{troopLabel}出击！")
                : (en ? $"Deployed: {troopLabel} x3" : $"增援：{troopLabel} x3");
            BattleVfxAndCameraController.Instance?.SpawnFloatingCallout(
                calloutPos + Vector3.up * 2.6f, msg, isCountering ? new Color(1f, 0.88f, 0.22f) : new Color(0.55f, 0.95f, 0.65f), 1.6f, 0.14f);
            return true;
        }

        private float SampleRoadZAtX(float worldX)
        {
            if (_roadWaypoints.Count == 0) return 0f;
            float bestDx = float.MaxValue;
            float bestZ = 0f;
            for (int i = 0; i < _roadWaypoints.Count; i++)
            {
                float dx = Mathf.Abs(_roadWaypoints[i].x - worldX);
                if (dx < bestDx)
                {
                    bestDx = dx;
                    bestZ = _roadWaypoints[i].z;
                }
            }
            return bestZ;
        }

        public UnitController SpawnSingleUnit(
            Faction faction,
            UnitType type,
            Vector3 worldPos,
            bool isOnHighCliff,
            bool isStationaryDefender,
            float laneOffsetZ,
            float difficultyMult,
            GeneralDefinition generalDef = null,
            bool isElite = false)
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

            if (faction == Faction.Wei)
            {
                DifficultyLevel diff = PlayerProgressionManager.Instance != null
                    ? PlayerProgressionManager.Instance.State.difficulty
                    : DifficultyLevel.Low;
                CombatRules.GetDifficultyEnemyScaling(diff, out float diffHp, out float diffAtk, out float diffSpd, out _);

                atkMult *= Mathf.Max(1.0f, ActiveLevelConfig.enemyAtkMult) * diffAtk;
                hpMult *= Mathf.Max(1.0f, ActiveLevelConfig.enemyHpMult) * diffHp;
                speedMult *= Mathf.Max(1.0f, ActiveLevelConfig.enemySpeedMult) * diffSpd;
            }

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
                generalDef,
                isElite);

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

            // 城墙女墙与高崖掩体保护：地面仰射城墙/高台守军时伤害降低 35%
            if (!attacker.IsOnHighCliff && defender.IsOnHighCliff)
            {
                dmg *= 0.65f;
            }

            // 攻城冲车覆铁蒙皮抗火抗技：受到主动技能爆发伤害减免 55%（防止被诸葛亮一把火秒杀）
            if (defender.Type == UnitType.SiegeRam && skillMultiplier > 1.01f)
            {
                dmg *= 0.45f;
            }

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

            BattleGrain = Mathf.Min(MaxBattleGrain, BattleGrain + 14.0f * dt);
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

            // Tactical Counter Troop Deployment Hotkeys [1] Cavalry [2] Shield [3] Archer [4] Spearman
            if (IsBattleActive && !IsPaused)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) && keys.skill1Key != KeyCode.Alpha1 && keys.skill2Key != KeyCode.Alpha1 && keys.skill3Key != KeyCode.Alpha1)
                    TryDeployShuTacticalSquad(UnitType.Cavalry);
                else if (Input.GetKeyDown(KeyCode.Alpha2) && keys.skill1Key != KeyCode.Alpha2 && keys.skill2Key != KeyCode.Alpha2 && keys.skill3Key != KeyCode.Alpha2)
                    TryDeployShuTacticalSquad(UnitType.Shield);
                else if (Input.GetKeyDown(KeyCode.Alpha3) && keys.skill1Key != KeyCode.Alpha3 && keys.skill2Key != KeyCode.Alpha3 && keys.skill3Key != KeyCode.Alpha3)
                    TryDeployShuTacticalSquad(UnitType.Archer);
                else if (Input.GetKeyDown(KeyCode.Alpha4) && keys.skill1Key != KeyCode.Alpha4 && keys.skill2Key != KeyCode.Alpha4 && keys.skill3Key != KeyCode.Alpha4)
                    TryDeployShuTacticalSquad(UnitType.Spearman);
            }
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

                // Special behavior for Siege Battering Ram: marches unhindered from Wei Camp straight to City Gate doors and slams Gate for 2,000 HP!
                // Once the City Gate is breached, any remaining Siege Rams keep advancing along the road toward Shu lines (so they never freeze on the far left!) while collision with Wei Generals stays disabled.
                if (isAttackingWei && unit.Type == UnitType.SiegeRam)
                {
                    if (CityGate != null && !CityGate.IsBreached)
                    {
                        float distToGate = Mathf.Abs(gateX - unit.transform.position.x);
                        if (distToGate <= 2.95f)
                        {
                            unit.FaceTowardWorldPoint(CityGate.transform.position);
                            if (unit.CanAttackNow())
                            {
                                unit.MarkAttackExecuted();
                                CityGate.ApplyBatteringRamHit();
                            }
                            continue;
                        }
                        unit.AdvanceAlongWaypoints(_roadWaypoints, dt, false, gateX);
                    }
                    else
                    {
                        unit.AdvanceAlongWaypoints(_roadWaypoints, dt, true, gateX);
                    }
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
                    // Regular Wei combat units also attack the closed City Gate (less damage than Siege Ram's 2000!)
                    if (CityGate != null && !gateBreached)
                    {
                        float distToGate = gateX - unit.transform.position.x;
                        float gateReach = (unit.Type == UnitType.Archer) ? 7.6f : 3.95f;
                        if (distToGate <= gateReach && distToGate >= 0.8f)
                        {
                            unit.FaceTowardWorldPoint(CityGate.transform.position);
                            if (unit.CanAttackNow())
                            {
                                unit.MarkAttackExecuted();
                                DifficultyLevel diff = PlayerProgressionManager.Instance != null
                                    ? PlayerProgressionManager.Instance.State.difficulty
                                    : DifficultyLevel.Low;
                                CombatRules.GetDifficultyEnemyScaling(diff, out _, out float dAtk, out _, out _);
                                float gateChip = CombatRules.GetTroopGateDamage(unit.Type) * dAtk;
                                CityGate.ApplyTroopGateDamage(gateChip, unit.transform.position, unit.Type == UnitType.Archer);
                            }
                            continue;
                        }
                    }

                    // March forward along winding mountain road -> inner city -> Jiange!
                    unit.AdvanceAlongWaypoints(_roadWaypoints, dt, gateBreached, gateX);
                }
                else if (!unit.IsStationaryDefender)
                {
                    // Mobile Shu Counter Reinforcements actively charge toward the nearest reachable Wei enemy!
                    AdvanceMobileShuDefender(unit, enemies, dt, gateBreached, gateX);
                }
            }
        }

        private void AdvanceMobileShuDefender(UnitController shuUnit, List<UnitController> weiEnemies, float dt, bool gateBreached, float gateX)
        {
            UnitController nearest = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < weiEnemies.Count; i++)
            {
                var w = weiEnemies[i];
                if (w == null || w.IsDead || !HasLineOfSightAcrossClosedGate(shuUnit, w)) continue;
                float d = Vector3.Distance(shuUnit.transform.position, w.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    nearest = w;
                }
            }

            Vector3 targetPos;
            if (nearest != null)
            {
                targetPos = nearest.transform.position;
            }
            else
            {
                float holdX = gateBreached ? 8.0f : -10.0f;
                targetPos = new Vector3(holdX, shuUnit.GroundElevationY, SampleRoadZAtX(holdX) + shuUnit.LaneOffsetZ);
            }

            Vector3 delta = targetPos - shuUnit.transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.35f)
            {
                Vector3 dir = delta.normalized;
                Vector3 next = shuUnit.transform.position + dir * (shuUnit.MoveSpeed * dt);
                if (!gateBreached)
                {
                    if (shuUnit.transform.position.x < gateX)
                        next.x = Mathf.Clamp(next.x, -30.0f, gateX - 2.6f);
                    else
                        next.x = Mathf.Max(next.x, gateX + 2.4f);
                }
                next = ClampToRoadCorridor(next, shuUnit.GroundElevationY, false, gateX, shuUnit.Type);
                shuUnit.transform.position = next;
                shuUnit.FaceTowardWorldPoint(targetPos);
            }
        }

        /// <summary>
        /// 城门未破时的物理视线与城墙阻隔规则：严禁城外曹军隔着未破的城门/城墙攻击城内蜀军，反之亦然！
        /// </summary>
        private bool HasLineOfSightAcrossClosedGate(UnitController actor, UnitController target)
        {
            if (CityGate == null || CityGate.IsBreached) return true;
            float gateX = CityGate.transform.position.x;

            bool actorOutsideGate = actor.transform.position.x < gateX - 0.85f;
            bool targetOutsideGate = target.transform.position.x < gateX - 0.85f;

            // 城内地面驻军与剑阁后排伏军 (X > gateX + 0.85f)：在城门未攻破前与城外完全隔绝！
            bool actorInsideCity = actor.transform.position.x > gateX + 0.85f;
            bool targetInsideCity = target.transform.position.x > gateX + 0.85f;

            if (actorOutsideGate && targetInsideCity) return false;
            if (actorInsideCity && targetOutsideGate) return false;

            return true;
        }

        private static bool CanGroundUnitShootUpAtHighCliff(UnitController seeker)
        {
            if (seeker.IsOnHighCliff) return true;
            if (seeker.Type == UnitType.Archer) return true;
            // 仅弓兵系/谋士系远程大将可仰射城墙与高崖，近战武将与近战兵种绝不可隔空砍到5米高的城楼大将！
            if (seeker.IsGeneral && seeker.GeneralDef != null && seeker.GeneralDef.preferredTroop == UnitType.Archer)
                return true;
            return false;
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

                // 1. 城门未破前，严禁隔门/隔墙索敌！
                if (!HasLineOfSightAcrossClosedGate(seeker, e))
                    continue;

                // 2. 地面近战兵与近战大将无法攻击 4~5 米高崖/城门城墙上的蜀军！
                if (!seeker.IsOnHighCliff && e.IsOnHighCliff && !CanGroundUnitShootUpAtHighCliff(seeker))
                    continue;

                float planarDist = Vector2.Distance(
                    new Vector2(seeker.transform.position.x, seeker.transform.position.z),
                    new Vector2(e.transform.position.x, e.transform.position.z));

                if (planarDist <= range)
                {
                    // 蜀军优先集火逼近城门的攻城冲车，其余优先打最近敌人
                    float priorityBias = (seeker.UnitFaction == Faction.Shu && e.Type == UnitType.SiegeRam) ? -2.2f : 0f;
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
            bool isHeavy = !isRanged && (attacker.Type == UnitType.General || attacker.Type == UnitType.Cavalry || attacker.Type == UnitType.Spearman);
            Vector3 hitDir = (defender.transform.position - attacker.transform.position);
            hitDir.y = 0f;
            if (hitDir.sqrMagnitude > 0.001f) hitDir.Normalize();

            if (isRanged)
            {
                Color arrowCol = attacker.IsGeneral
                    ? (attacker.GeneralDef != null ? attacker.GeneralDef.vfxPrimaryColor : new Color(1.0f, 0.85f, 0.25f))
                    : (attacker.UnitFaction == Faction.Shu ? new Color(1.0f, 0.52f, 0.14f) : new Color(0.75f, 0.85f, 1.0f));
                Vector3 spawnOrigin = attacker.transform.position + Vector3.up * (attacker.IsGeneral ? 2.1f : 1.25f);
                BattleVfxAndCameraController.Instance?.SpawnArrowProjectile(
                    spawnOrigin,
                    defender.transform.position + Vector3.up * 0.95f,
                    arrowCol);
                AudioManager.Instance?.PlayArrowShot(spawnOrigin);
            }
            else
            {
                Vector3 impactPos = defender.transform.position + Vector3.up * 1.0f;
                Color sparkCol = isHeavy ? new Color(1.0f, 0.78f, 0.32f) : new Color(1.0f, 0.92f, 0.72f);
                BattleVfxAndCameraController.Instance?.SpawnMeleeImpactVfx(impactPos, isHeavy, sparkCol);
                if (isHeavy)
                    AudioManager.Instance?.PlayHeavySwordClash(impactPos);
                else
                    AudioManager.Instance?.PlayMeleeClash(impactPos);
            }

            bool wasDead = defender.IsDead;
            defender.ReceiveDirectDamage(dmg, hitDir, isHeavy);

            // Show crisp golden Counter ("克制!") feedback when counter troop hits its countered target
            float counterRatio = CombatRules.GetCounterMultiplier(attacker.Type, defender.Type);
            if (counterRatio >= 1.35f && attacker.UnitFaction == Faction.Shu && (Time.unscaledTime - _lastCounterCalloutTime) > 0.55f)
            {
                _lastCounterCalloutTime = Time.unscaledTime;
                bool en = PlayerProgressionManager.Instance == null || PlayerProgressionManager.Instance.State.useEnglish;
                BattleVfxAndCameraController.Instance?.SpawnFloatingCallout(
                    defender.transform.position + Vector3.up * 2.2f,
                    en ? "Counter!" : "克制！",
                    new Color(1.0f, 0.88f, 0.24f),
                    0.85f,
                    0.11f);
            }

            // Reward Battle Command Grain when Wei invaders are defeated so player can keep deploying counter squads!
            if (!wasDead && defender.IsDead && defender.UnitFaction == Faction.Wei)
            {
                float reward = (defender.Type == UnitType.General || defender.Type == UnitType.SiegeRam) ? 45f : 12f;
                BattleGrain = Mathf.Min(MaxBattleGrain, BattleGrain + reward);
            }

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

                            // 攻城冲车路权与大将超越：未破门前步骑让路给攻城车；若大将/骑兵在行军中遇到攻城车，直接向两侧错位绕过并向前推进，绝不被器械挡住！
                            bool aIsRam = a.Type == UnitType.SiegeRam;
                            bool bIsRam = b.Type == UnitType.SiegeRam;

                            // 城门攻破后，攻城器械已靠边停放，不再与冲锋的魏国大将及步骑发生体积阻挡！
                            if (!gateClosed && (aIsRam || bIsRam))
                            {
                                continue;
                            }

                            if (aIsRam && !bIsRam)
                            {
                                if (!b.IsStationaryDefender)
                                {
                                    float side = (b.transform.position.z >= a.transform.position.z) ? 1f : -1f;
                                    float xBypass = (b.Type == UnitType.General || b.Type == UnitType.Cavalry) ? 0.35f : -0.10f;
                                    Vector3 stepAside = new Vector3(xBypass, 0f, side * 1.0f).normalized * (overlap * 0.95f);
                                    b.transform.position = ClampToRoadCorridor(b.transform.position + stepAside, b.GroundElevationY, gateClosed && b.UnitFaction == Faction.Wei, gateX, b.Type);
                                }
                                continue;
                            }
                            if (bIsRam && !aIsRam)
                            {
                                if (!a.IsStationaryDefender)
                                {
                                    float side = (a.transform.position.z >= b.transform.position.z) ? 1f : -1f;
                                    float xBypass = (a.Type == UnitType.General || a.Type == UnitType.Cavalry) ? 0.35f : -0.10f;
                                    Vector3 stepAside = new Vector3(xBypass, 0f, side * 1.0f).normalized * (overlap * 0.95f);
                                    a.transform.position = ClampToRoadCorridor(a.transform.position + stepAside, a.GroundElevationY, gateClosed && a.UnitFaction == Faction.Wei, gateX, a.Type);
                                }
                                continue;
                            }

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
                // 攻城车直抵城门下 (gateX - 1.75f)，曹军步骑停在后方助威掩护线 (gateX - 3.35f) 绝不挡住攻城车撞门！
                float maxPreGateX = unitType == UnitType.SiegeRam ? (gateX - 1.75f) : (gateX - 3.35f);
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
                pos.z = Mathf.Clamp(pos.z, centerZ - 2.35f, centerZ + 2.35f);
            }
            return pos;
        }

        // ======================================================================
        // 20 GENERALS ACTIVE SKILLS (10s COOLDOWN + 2D CUT-IN + SHOUT + VFX)
        // ======================================================================
        private void AutoCastGeneralSkillsIfReady()
        {
            // Enemy Cao Wei 3 generals cast automatically when 10s CD reaches 0 and valid reachable enemies exist
            foreach (var weiGen in _activeWeiGeneralUnits)
            {
                if (weiGen == null || weiGen.IsDead || weiGen.IsStunned) continue;
                if (weiGen.ActiveSkillCooldownRemaining <= 0.001f && HasAnyReachableEnemy(weiGen, _shuUnits))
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
                    if (shuGen != null && !shuGen.IsDead && shuGen.ActiveSkillCooldownRemaining <= 0.001f && HasAnyReachableEnemy(shuGen, _weiUnits))
                    {
                        TryCastShuGeneralSkill(i);
                    }
                }
            }
        }

        private bool HasAnyReachableEnemy(UnitController caster, List<UnitController> enemies)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e != null && !e.IsDead && HasLineOfSightAcrossClosedGate(caster, e))
                    return true;
            }
            return false;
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

            // 2. Play Dedicated Skill Audio SFX + General Voice-Over (with BGM ducking) + 3D General Skill Pose!
            AudioManager.Instance?.PlayGeneralSkillAudio(def, caster.transform.position);
            caster.PlayGeneralSkillPose(def);
            BattleVfxAndCameraController.Instance?.TriggerMicroShake(0.24f, 0.36f);
            BattleVfxAndCameraController.Instance?.TriggerHitstop(0.045f);

            // 3. Spawn World Floating Battle Cry & 3D Particle Skill VFX!
            bool en = PlayerProgressionManager.Instance == null || PlayerProgressionManager.Instance.State.useEnglish;
            BattleVfxAndCameraController.Instance?.SpawnFloatingCallout(
                caster.transform.position + Vector3.up * 3.8f,
                def.GetBattleCry(en),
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
                if (e != null && !e.IsDead && HasLineOfSightAcrossClosedGate(caster, e))
                {
                    livingEnemies.Add(e);
                }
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
            // Parked Siege Rams step aside from the center doorway so Generals & Cavalry surge through unhindered!
            int ramSideToggle = 1;
            foreach (var wei in _weiUnits)
            {
                if (wei != null && !wei.IsDead)
                {
                    if (wei.Type == UnitType.SiegeRam)
                    {
                        Vector3 p = wei.transform.position;
                        wei.transform.position = new Vector3(Mathf.Min(p.x, -1.6f), p.y, ramSideToggle * 2.25f);
                        ramSideToggle = -ramSideToggle;
                    }
                    else
                    {
                        wei.TriggerWeiGateBreachChargeShout();
                    }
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
                    PlayerProgressionManager.Instance?.RecordDefeat();
                    AudioManager.Instance?.PlayDefeat();
                    OnBattleEnded?.Invoke(BattleState.Defeat, null);
                    return;
                }
            }

            // 2. Victory Condition ("如果守方赢了，则会掉落木材，铁和金币"):
            if (_allWavesFinishedSpawning)
            {
                bool anyWeiCombatUnitAlive = false;
                bool anyWeiUnitAlive = false;
                for (int i = 0; i < _weiUnits.Count; i++)
                {
                    var w = _weiUnits[i];
                    if (w == null || w.IsDead) continue;
                    anyWeiUnitAlive = true;
                    if (w.Type != UnitType.SiegeRam)
                    {
                        anyWeiCombatUnitAlive = true;
                        break;
                    }
                }

                // 若城门已破且曹军战斗部队与大将已全灭，仅剩无护卫的残余攻城器械则自动溃散，立即结算守方胜利！
                if (!anyWeiCombatUnitAlive && anyWeiUnitAlive && CityGate != null && CityGate.IsBreached)
                {
                    for (int i = 0; i < _weiUnits.Count; i++)
                    {
                        var w = _weiUnits[i];
                        if (w != null && !w.IsDead && w.Type == UnitType.SiegeRam)
                            w.ReceiveDirectDamage(99999f);
                    }
                    anyWeiUnitAlive = false;
                }

                if (!anyWeiUnitAlive)
                {
                    CurrentState = BattleState.Victory;
                    AudioManager.Instance?.PlayVictory();
                    LastVictoryLoot = PlayerProgressionManager.Instance.AwardVictoryLoot(
                        PlayerProgressionManager.Instance.State.difficulty,
                        CurrentLevel);
                    OnBattleEnded?.Invoke(BattleState.Victory, LastVictoryLoot);
                }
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
