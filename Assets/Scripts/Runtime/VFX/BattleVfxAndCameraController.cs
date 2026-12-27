using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JiangeTD
{
    public class BattleVfxAndCameraController : MonoBehaviour
    {
        public static BattleVfxAndCameraController Instance { get; private set; }

        public Camera BattleCamera { get; private set; }
        public bool IsShaking => _shakeRemaining > 0.001f;
        public float RemainingShakeTime => Mathf.Max(0f, _shakeRemaining);
        public int SpawnedVfxCount { get; private set; }

        private Vector3 _cameraAnchor = new Vector3(-4.0f, 24.5f, -25.0f);
        private readonly Vector3 _defaultAnchor = new Vector3(-4.0f, 24.5f, -25.0f);
        private float _shakeRemaining;
        private float _shakeDuration;
        private float _shakeMagnitude;

        private Material _particleAdditiveMat;
        private Material _particleAlphaMat;
        private Material _trailMat;
        private Mesh _crescentBladeMesh;
        private Mesh _shockwaveRingMesh;
        private Font _calligraphyFont;
        private Coroutine _hitstopCoroutine;

        private void Awake()
        {
            Instance = this;
            SetupCameraIfMissing();
            BuildParticleMaterial();
            BuildProceduralVfxMeshes();
            _calligraphyFont = Resources.Load<Font>("Fonts/TitleCalligraphy");
            if (_calligraphyFont == null)
                _calligraphyFont = Font.CreateDynamicFontFromOSFont(new[] { "KaiTi", "SimHei", "Microsoft YaHei", "Arial" }, 32);
        }

        public void SetupCameraIfMissing()
        {
            BattleCamera = Camera.main;
            if (BattleCamera == null)
            {
                var camObj = new GameObject("MainBattleCamera");
                camObj.tag = "MainCamera";
                BattleCamera = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }
            BattleCamera.clearFlags = CameraClearFlags.SolidColor;
            // Warm arid Three Kingdoms desert-canyon dusk haze matching sandy terrain & fog
            BattleCamera.backgroundColor = new Color(0.24f, 0.20f, 0.16f, 1f);
            BattleCamera.allowMSAA = true;
            BattleCamera.allowHDR = true;
            BattleCamera.fieldOfView = 44f;
            BattleCamera.nearClipPlane = 0.3f;
            BattleCamera.farClipPlane = 180f;
            ResetCameraView();
        }

        private void BuildParticleMaterial()
        {
            // Build a crisp smooth radial soft-cloud alpha texture so smoke & dust NEVER render as square blocks!
            Texture2D softCloudTex = CreateSoftRadialCloudTexture(128);

            Shader addSh = Shader.Find("Legacy Shaders/Particles/Additive");
            if (addSh == null) addSh = Shader.Find("Particles/Standard Unlit");
            if (addSh == null) addSh = Shader.Find("Sprites/Default");
            _particleAdditiveMat = new Material(addSh);
            _particleAdditiveMat.mainTexture = softCloudTex;

            Shader alphaSh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (alphaSh == null) alphaSh = Shader.Find("Sprites/Default");
            if (alphaSh == null) alphaSh = addSh;
            _particleAlphaMat = new Material(alphaSh);
            _particleAlphaMat.mainTexture = softCloudTex;

            Shader trailSh = Shader.Find("Sprites/Default") ?? addSh;
            _trailMat = new Material(trailSh);
        }

        private static Texture2D CreateSoftRadialCloudTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = ((y + 0.5f) / size - 0.5f) * 2.0f;
                for (int x = 0; x < size; x++)
                {
                    float dx = ((x + 0.5f) / size - 0.5f) * 2.0f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Smooth Gaussian-like circular puff that reaches exact 0 alpha before quad border
                    float a = Mathf.Clamp01(1.0f - r);
                    a = a * a * (3.0f - 2.0f * a);
                    a *= a;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private void BuildProceduralVfxMeshes()
        {
            _crescentBladeMesh = CreateCrescentArcMesh(16, 1.35f, 2.35f, 130f);
            _shockwaveRingMesh = CreateHollowRingMesh(32, 0.72f, 1.0f);
        }

        private static Mesh CreateCrescentArcMesh(int segments, float innerR, float outerR, float arcDeg)
        {
            var mesh = new Mesh { name = "ProceduralCrescentBlade" };
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float halfRad = arcDeg * 0.5f * Mathf.Deg2Rad;

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float ang = Mathf.Lerp(-halfRad, halfRad, t);
                float pinch = Mathf.Sin(t * Mathf.PI); // Taper tips to sharp points
                float rIn = Mathf.Lerp(outerR, innerR, pinch);
                float rOut = outerR + 0.28f * pinch;

                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                verts.Add(new Vector3(s * rIn, 0f, c * rIn));
                verts.Add(new Vector3(s * rOut, 0.18f * pinch, c * rOut));
            }

            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                // Top face
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 3);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
                // Bottom face (double-sided)
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh CreateHollowRingMesh(int segments, float innerR, float outerR)
        {
            var mesh = new Mesh { name = "ProceduralShockwaveRing" };
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i <= segments; i++)
            {
                float ang = ((float)i / segments) * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                verts.Add(new Vector3(c * innerR, 0.04f, s * innerR));
                verts.Add(new Vector3(c * outerR, 0.04f, s * outerR));
            }

            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 3);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        public void ResetCameraView()
        {
            _cameraAnchor = _defaultAnchor;
            ApplyCameraTransform(Vector3.zero);
        }

        public void FocusCameraOnX(float worldX)
        {
            _cameraAnchor.x = Mathf.Clamp(worldX, -38f, 28f);
        }

        public void TriggerScreenShake(float durationSeconds, float magnitude = 0.85f)
        {
            _shakeDuration = Mathf.Max(0.05f, durationSeconds);
            _shakeRemaining = _shakeDuration;
            _shakeMagnitude = magnitude;
        }

        /// <summary>
        /// Triggers punchy micro-shake for ram hits & general skills without overriding a stronger/longer shake (like 3s Gate Breach).
        /// </summary>
        public void TriggerMicroShake(float durationSeconds, float magnitude)
        {
            if (_shakeRemaining > durationSeconds && _shakeMagnitude >= magnitude)
                return;
            _shakeDuration = Mathf.Max(0.05f, durationSeconds);
            _shakeRemaining = Mathf.Max(_shakeRemaining, _shakeDuration);
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
        }

        /// <summary>
        /// Brief real-time hitstop on heroic skill impacts (skipped during high-speed test fast-forward).
        /// </summary>
        public void TriggerHitstop(float realSeconds = 0.045f)
        {
            if (!gameObject.activeInHierarchy) return;
            if (Time.timeScale <= 0.1f || Time.timeScale > 2.5f) return;
            if (_hitstopCoroutine != null) StopCoroutine(_hitstopCoroutine);
            _hitstopCoroutine = StartCoroutine(HitstopRoutine(Mathf.Clamp(realSeconds, 0.02f, 0.09f)));
        }

        private IEnumerator HitstopRoutine(float realSeconds)
        {
            float prevScale = Time.timeScale;
            Time.timeScale = 0.12f;
            yield return new WaitForSecondsRealtime(realSeconds);
            if (BattleManager.Instance != null && !BattleManager.Instance.IsPaused)
                Time.timeScale = BattleManager.Instance.BattleSpeedMultiplier;
            else if (Time.timeScale < 0.2f)
                Time.timeScale = prevScale;
            _hitstopCoroutine = null;
        }

        private void Update()
        {
            if (BattleCamera == null) return;

            // Pan left / right along the Three Kingdoms battlefield (Wei Camp -> Mountain Road -> City Gate -> Jiange)
            float panInput = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) panInput -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) panInput += 1f;
            if (Mathf.Abs(panInput) > 0.01f)
            {
                _cameraAnchor.x = Mathf.Clamp(_cameraAnchor.x + panInput * 22f * Time.unscaledDeltaTime, -40f, 30f);
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _cameraAnchor.y = Mathf.Clamp(_cameraAnchor.y - scroll * 1.8f, 13f, 36f);
                _cameraAnchor.z = -_cameraAnchor.y * 1.02f;
            }

            if (PlayerProgressionManager.Instance != null &&
                Input.GetKeyDown(PlayerProgressionManager.Instance.State.keyBindings.resetCameraKey))
            {
                ResetCameraView();
            }

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeRemaining > 0f)
            {
                // Use unscaledDeltaTime so 3.0s Gate Breach shake stays full duration even at 2x speed!
                _shakeRemaining -= Time.unscaledDeltaTime;
                float damper = Mathf.Clamp01(_shakeRemaining / Mathf.Max(0.01f, _shakeDuration));
                float mag = _shakeMagnitude * (0.35f + 0.65f * damper);
                float tNow = Time.unscaledTime;
                shakeOffset = new Vector3(
                    Mathf.Sin(tNow * 47f) * mag,
                    Mathf.Cos(tNow * 59f) * mag * 0.7f,
                    Mathf.Sin(tNow * 37f) * mag * 0.5f
                );
            }

            ApplyCameraTransform(shakeOffset);
        }

        private void ApplyCameraTransform(Vector3 offset)
        {
            if (BattleCamera == null) return;
            BattleCamera.transform.position = _cameraAnchor + offset;
            BattleCamera.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
        }

        public GameObject SpawnGeneralEntranceVfx(Vector3 worldPos, Color factionColor, string generalName)
        {
            SpawnedVfxCount++;
            var go = SpawnBurstParticles("VFX_GeneralEntrance_" + generalName, worldPos + Vector3.up * 0.3f, factionColor, 38, 5.5f, 1.35f, 0.55f);
            SpawnFloatingCallout(worldPos + Vector3.up * 3.1f, $"【{generalName} 登场】", factionColor, 1.8f, 0.14f);
            return go;
        }

        public GameObject SpawnGateRamImpactVfx(Vector3 gatePos)
        {
            SpawnedVfxCount++;
            // Timber splinters + soft sandy shock dust at gate doors
            var wood = SpawnBurstParticles("VFX_GateRamSplinters", gatePos + new Vector3(-0.9f, 1.8f, 0f), new Color(0.76f, 0.52f, 0.24f), 26, 6.2f, 0.85f, 0.35f);
            SpawnBurstParticles("VFX_GateRamDust", gatePos + new Vector3(-1.1f, 1.2f, 0f), new Color(0.84f, 0.72f, 0.52f, 0.55f), 20, 4.5f, 1.1f, 0.95f, null, useAlphaBlend: true);
            return wood;
        }

        public GameObject SpawnGateBreachVfx(Vector3 gatePos)
        {
            SpawnedVfxCount++;
            // Fiery explosion + soft sandy dust cloud + splinter shockwave
            var fireGo = SpawnBurstParticles("VFX_GateBreachFire", gatePos + Vector3.up * 1.8f, new Color(1f, 0.45f, 0.12f), 95, 9.8f, 2.6f, 0.88f);
            SpawnBurstParticles("VFX_GateBreachSmoke", gatePos + Vector3.up * 2.2f, new Color(0.86f, 0.73f, 0.52f, 0.58f), 65, 6.8f, 2.8f, 1.65f, null, useAlphaBlend: true);
            StartCoroutine(AnimateExpandingRing(gatePos + Vector3.up * 0.5f, new Color(1f, 0.62f, 0.22f), 9.0f, 0.75f));
            SpawnFloatingCallout(gatePos + Vector3.up * 5.8f, "城门告破！", new Color(1f, 0.25f, 0.15f), 3.0f, 0.22f);
            return fireGo;
        }

        public void SpawnMeleeImpactVfx(Vector3 worldPos, bool isHeavy, Color accentColor)
        {
            int count = isHeavy ? 14 : 7;
            float speed = isHeavy ? 5.2f : 3.4f;
            float size = isHeavy ? 0.34f : 0.22f;
            SpawnBurstParticles("VFX_MeleeSparks", worldPos, accentColor, count, speed, 0.32f, size);
            if (isHeavy)
            {
                SpawnBurstParticles("VFX_HeavyDust", worldPos - Vector3.up * 0.6f, new Color(0.82f, 0.69f, 0.48f, 0.50f), 8, 2.6f, 0.55f, 0.65f, null, useAlphaBlend: true);
            }
        }

        public void SpawnDeathDustVfx(Vector3 worldPos)
        {
            SpawnBurstParticles("VFX_DeathSandDust", worldPos + Vector3.up * 0.45f, new Color(0.82f, 0.68f, 0.48f, 0.55f), 14, 3.0f, 0.75f, 0.85f, null, useAlphaBlend: true);
        }

        /// <summary>
        /// Persistent soft billowing desert sand-dust & rising war-brazier smoke at the Cao Wei Camp entrance.
        /// Uses true Alpha-Blended circular cloud shader (zero opaque squares!).
        /// </summary>
        public GameObject AttachWeiCampAtmosphereVfx(Vector3 campGatePos)
        {
            var root = new GameObject("VFX_WeiCampDustAndSmoke");
            root.transform.position = campGatePos;

            // 1. Soft rolling desert sand-dust drifting through the Wei Camp entrance
            var dustGo = new GameObject("CampGateSandDust");
            dustGo.transform.SetParent(root.transform, false);
            dustGo.transform.localPosition = new Vector3(-1.2f, 0.65f, 0f);
            var dustPs = dustGo.AddComponent<ParticleSystem>();
            var dustPsr = dustGo.GetComponent<ParticleSystemRenderer>();
            if (_particleAlphaMat != null) dustPsr.sharedMaterial = _particleAlphaMat;

            var dMain = dustPs.main;
            dMain.loop = true;
            dMain.playOnAwake = true;
            dMain.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.0f);
            dMain.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            dMain.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            dMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.86f, 0.73f, 0.50f, 0.28f),
                new Color(0.74f, 0.60f, 0.40f, 0.18f));
            dMain.simulationSpace = ParticleSystemSimulationSpace.World;
            dMain.gravityModifier = -0.04f;

            var dEmit = dustPs.emission;
            dEmit.rateOverTime = 14f;
            var dShape = dustPs.shape;
            dShape.shapeType = ParticleSystemShapeType.Box;
            dShape.scale = new Vector3(3.8f, 1.0f, 4.6f);

            var dCol = dustPs.colorOverLifetime;
            dCol.enabled = true;
            var dGrad = new Gradient();
            dGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            dCol.color = dGrad;

            var dSize = dustPs.sizeOverLifetime;
            dSize.enabled = true;
            dSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.45f));

            var dVel = dustPs.velocityOverLifetime;
            dVel.enabled = true;
            dVel.x = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            dVel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            dVel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            dustPs.Play();

            // 2. Twin rising soft campfire smoke + warm embers flanking the Camp entrance
            foreach (float zSign in new[] { 1f, -1f })
            {
                var smokeGo = new GameObject(zSign > 0f ? "CampBrazierSmoke_N" : "CampBrazierSmoke_S");
                smokeGo.transform.SetParent(root.transform, false);
                smokeGo.transform.localPosition = new Vector3(1.35f, 0.95f, zSign * 3.05f);

                var sPs = smokeGo.AddComponent<ParticleSystem>();
                var sPsr = smokeGo.GetComponent<ParticleSystemRenderer>();
                if (_particleAlphaMat != null) sPsr.sharedMaterial = _particleAlphaMat;

                var sMain = sPs.main;
                sMain.loop = true;
                sMain.playOnAwake = true;
                sMain.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
                sMain.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.0f);
                sMain.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.55f);
                sMain.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.42f, 0.36f, 0.30f, 0.32f),
                    new Color(0.68f, 0.56f, 0.42f, 0.20f));
                sMain.simulationSpace = ParticleSystemSimulationSpace.World;
                sMain.gravityModifier = -0.18f;

                var sEmit = sPs.emission;
                sEmit.rateOverTime = 11f;
                var sShape = sPs.shape;
                sShape.shapeType = ParticleSystemShapeType.Cone;
                sShape.angle = 14f;
                sShape.radius = 0.25f;

                var sCol = sPs.colorOverLifetime;
                sCol.enabled = true;
                sCol.color = dGrad;

                var sSize = sPs.sizeOverLifetime;
                sSize.enabled = true;
                sSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.65f));
                sPs.Play();
            }

            return root;
        }

        public void SpawnCampMarchOutDustVfx(Vector3 worldPos)
        {
            SpawnBurstParticles("VFX_WeiMarchOutDust", worldPos + new Vector3(0.4f, 0.65f, 0f), new Color(0.86f, 0.72f, 0.48f, 0.45f), 12, 3.2f, 1.15f, 1.45f, null, useAlphaBlend: true);
        }

        public GameObject AttachPersistentBurnVfx(Transform targetRoot)
        {
            if (targetRoot == null) return null;
            SpawnedVfxCount++;

            var burnGo = new GameObject("VFX_SiegeRamBurning20Pct");
            burnGo.transform.SetParent(targetRoot, false);
            burnGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);

            var ps = burnGo.AddComponent<ParticleSystem>();
            var psr = burnGo.GetComponent<ParticleSystemRenderer>();
            if (_particleAdditiveMat != null) psr.sharedMaterial = _particleAdditiveMat;

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.35f, 0.06f, 0.95f), new Color(1.0f, 0.72f, 0.14f, 0.90f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.35f;

            var emission = ps.emission;
            emission.rateOverTime = 28f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.8f, 0.5f, 1.1f);

            ps.Play();
            return burnGo;
        }

        public GameObject SpawnSkillVfx(GeneralDefinition general, Vector3 casterPos, List<UnitController> affectedTargets)
        {
            SpawnedVfxCount++;
            Color col = general.vfxPrimaryColor;
            Vector3 center = casterPos + Vector3.up * 1.2f;
            if (affectedTargets != null && affectedTargets.Count > 0 && affectedTargets[0] != null)
            {
                center = affectedTargets[0].transform.position + Vector3.up * 1.0f;
            }

            GameObject rootVfx = new GameObject("VFX_Skill_" + general.id);
            rootVfx.transform.position = center;
            Destroy(rootVfx, 2.6f);

            switch (general.skillPattern)
            {
                case ActiveSkillPattern.DragonBladeSweep:
                    // Guan Yu / Xu Huang: Procedural sweeping crescent blade wave across enemies
                    SpawnBurstParticles("DragonWave", casterPos + Vector3.up * 1.3f, col, 65, 8.5f, 1.5f, 0.65f, rootVfx.transform);
                    StartCoroutine(AnimateCrescentSlashWave(casterPos + Vector3.up * 1.2f, center, col));
                    break;

                case ActiveSkillPattern.ThunderRoarStun:
                    // Zhang Fei: Hollow golden sonic shockwave ring + dust quake
                    SpawnBurstParticles("DangyangShockwave", center, col, 75, 10.0f, 1.4f, 0.75f, rootVfx.transform);
                    SpawnBurstParticles("DangyangSandDust", center, new Color(0.84f, 0.70f, 0.48f), 32, 7.2f, 1.15f, 0.85f, rootVfx.transform);
                    StartCoroutine(AnimateExpandingRing(center, col, 7.8f, 0.65f));
                    break;

                case ActiveSkillPattern.SevenPierces:
                    // Zhao Yun: 7 rapid silver dragon spear streaks
                    StartCoroutine(AnimateSevenSpearStreaks(casterPos, affectedTargets, col));
                    break;

                case ActiveSkillPattern.RedCliffsFirestorm:
                    // Zhuge Liang / Pang Tong: Fire meteors falling & burning multiple enemies ("火烧赤壁")
                    if (affectedTargets != null && affectedTargets.Count > 0)
                    {
                        foreach (var tgt in affectedTargets)
                        {
                            if (tgt == null) continue;
                            Vector3 tp = tgt.transform.position;
                            StartCoroutine(AnimateFireMeteorAndBurn(tp, col));
                        }
                    }
                    else
                    {
                        StartCoroutine(AnimateFireMeteorAndBurn(center, col));
                    }
                    break;

                default:
                    SpawnBurstParticles("HeroSkillBurst", center, col, 55, 7.2f, 1.4f, 0.65f, rootVfx.transform);
                    StartCoroutine(AnimateExpandingRing(center, col, 5.8f, 0.55f));
                    break;
            }

            return rootVfx;
        }

        public void SpawnArrowProjectile(Vector3 from, Vector3 to, Color trailColor)
        {
            StartCoroutine(AnimateArrowArc(from, to, trailColor));
        }

        public void SpawnFloatingCallout(Vector3 worldPos, string text, Color color, float lifetime = 1.6f, float charSize = 0.13f)
        {
            var go = new GameObject("Callout_" + text);
            go.transform.position = worldPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = _calligraphyFont;
            tm.fontSize = 144;
            tm.fontStyle = FontStyle.Bold;
            tm.characterSize = charSize * 0.33f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            if (_calligraphyFont != null && _calligraphyFont.material != null)
            {
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = _calligraphyFont.material;
            }
            StartCoroutine(FloatAndFadeText(go, tm, lifetime));
        }

        private GameObject SpawnBurstParticles(string name, Vector3 pos, Color color, int count, float speed, float lifetime, float startSize, Transform parent = null, bool useAlphaBlend = false)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            if (parent != null) go.transform.SetParent(parent, true);

            var ps = go.AddComponent<ParticleSystem>();
            var psr = go.GetComponent<ParticleSystemRenderer>();
            Material chosenMat = useAlphaBlend ? _particleAlphaMat : _particleAdditiveMat;
            if (chosenMat != null) psr.sharedMaterial = chosenMat;

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.5f, startSize * 1.25f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = useAlphaBlend ? -0.05f : 0.15f;

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.35f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.45f;

            ps.Emit(count);
            if (parent == null) Destroy(go, lifetime + 0.5f);
            return go;
        }

        private IEnumerator AnimateCrescentSlashWave(Vector3 start, Vector3 target, Color col)
        {
            var bladeWave = new GameObject("DragonCrescentWave");
            var mf = bladeWave.AddComponent<MeshFilter>();
            mf.sharedMesh = _crescentBladeMesh;
            var mr = bladeWave.AddComponent<MeshRenderer>();
            mr.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));
            mr.material.color = new Color(col.r, col.g, col.b, 0.92f);
            bladeWave.transform.localScale = new Vector3(1.55f, 1.15f, 1.35f);

            Vector3 dir = (target - start);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.1f) dir = Vector3.left;
            dir.Normalize();
            bladeWave.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            float dur = 0.52f;
            float t = 0f;
            float trailTick = 0f;
            while (t < dur && bladeWave != null)
            {
                float dt = Time.deltaTime;
                t += dt;
                trailTick += dt;
                float p = Mathf.Clamp01(t / dur);
                bladeWave.transform.position = start + dir * (p * 12.0f);
                bladeWave.transform.localScale = new Vector3(Mathf.Lerp(1.3f, 2.2f, p), 1.15f, Mathf.Lerp(1.1f, 1.75f, p));
                mr.material.color = new Color(col.r, col.g, col.b, (1f - p * p) * 0.95f);

                if (trailTick >= 0.08f)
                {
                    trailTick = 0f;
                    SpawnBurstParticles("BladeTrail", bladeWave.transform.position, col, 10, 3.2f, 0.35f, 0.38f);
                }
                yield return null;
            }
            if (bladeWave != null) Destroy(bladeWave);
        }

        private IEnumerator AnimateExpandingRing(Vector3 center, Color col, float maxRadius, float dur)
        {
            var ring = new GameObject("ShockwaveRing");
            var mf = ring.AddComponent<MeshFilter>();
            mf.sharedMesh = _shockwaveRingMesh;
            var mr = ring.AddComponent<MeshRenderer>();
            mr.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));

            float t = 0f;
            while (t < dur && ring != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float ease = 1f - (1f - p) * (1f - p);
                float r = Mathf.Lerp(0.8f, maxRadius, ease);
                ring.transform.position = new Vector3(center.x, Mathf.Max(0.12f, center.y - 0.65f), center.z);
                ring.transform.localScale = new Vector3(r, 1f, r);
                mr.material.color = new Color(col.r, col.g, col.b, (1f - p) * 0.85f);
                yield return null;
            }
            if (ring != null) Destroy(ring);
        }

        private IEnumerator AnimateSevenSpearStreaks(Vector3 origin, List<UnitController> targets, Color col)
        {
            for (int i = 0; i < 7; i++)
            {
                Vector3 dst = origin + new Vector3(Random.Range(-3.5f, 3.5f), 1.0f, Random.Range(-2.5f, 2.5f));
                if (targets != null && targets.Count > 0)
                {
                    var u = targets[i % targets.Count];
                    if (u != null) dst = u.transform.position + Vector3.up * 1.0f;
                }
                SpawnBurstParticles("ZhaoYunPierce_" + i, dst, col, 20, 6.5f, 0.45f, 0.42f);
                yield return new WaitForSeconds(0.085f);
            }
        }

        private IEnumerator AnimateFireMeteorAndBurn(Vector3 targetGround, Color col)
        {
            Vector3 skyStart = targetGround + new Vector3(-2.5f, 9.5f, -1.2f);
            var meteor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            meteor.name = "RedCliffsFireMeteor";
            Destroy(meteor.GetComponent<Collider>());
            meteor.transform.localScale = Vector3.one * 0.55f;
            var mr = meteor.GetComponent<MeshRenderer>();
            mr.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));
            mr.material.color = new Color(1f, 0.62f, 0.14f, 0.98f);

            var trail = meteor.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.startWidth = 0.55f;
            trail.endWidth = 0.06f;
            trail.sharedMaterial = _trailMat;
            trail.startColor = new Color(1f, 0.58f, 0.12f, 0.95f);
            trail.endColor = new Color(1f, 0.18f, 0.02f, 0f);

            float fallDur = 0.26f;
            float t = 0f;
            while (t < fallDur && meteor != null)
            {
                t += Time.deltaTime;
                meteor.transform.position = Vector3.Lerp(skyStart, targetGround + Vector3.up * 0.5f, t / fallDur);
                yield return null;
            }
            if (meteor != null) Destroy(meteor);

            // Sustained fire pillar + scorch shockwave ring on the enemy spot!
            SpawnBurstParticles("RedCliffsFlamePillar", targetGround + Vector3.up * 0.4f, col, 48, 4.5f, 1.45f, 0.68f);
            SpawnBurstParticles("RedCliffsEmbers", targetGround + Vector3.up * 0.8f, new Color(1f, 0.84f, 0.22f), 28, 5.2f, 1.2f, 0.36f);
            StartCoroutine(AnimateExpandingRing(targetGround + Vector3.up * 0.7f, new Color(1f, 0.38f, 0.08f), 2.8f, 0.38f));
        }

        private IEnumerator AnimateArrowArc(Vector3 from, Vector3 to, Color col)
        {
            var arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arrow.name = "ArrowProjectile";
            Destroy(arrow.GetComponent<Collider>());
            arrow.transform.position = from;
            arrow.transform.localScale = new Vector3(0.045f, 0.045f, 0.78f);
            var mr = arrow.GetComponent<MeshRenderer>();
            mr.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));
            mr.material.color = Color.Lerp(col, Color.white, 0.35f);

            // Sleek glowing arrow flight streak!
            var tr = arrow.AddComponent<TrailRenderer>();
            tr.time = 0.14f;
            tr.startWidth = 0.11f;
            tr.endWidth = 0.01f;
            tr.minVertexDistance = 0.12f;
            tr.sharedMaterial = _trailMat;
            tr.startColor = new Color(col.r, col.g, col.b, 0.88f);
            tr.endColor = new Color(col.r, col.g, col.b, 0f);

            float dist = Vector3.Distance(from, to);
            float dur = Mathf.Clamp(dist / 24f, 0.14f, 0.50f);
            float arcH = Mathf.Clamp(dist * 0.16f, 0.6f, 2.6f);
            float t = 0f;
            Vector3 prev = from;
            while (t < dur && arrow != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                Vector3 pos = Vector3.Lerp(from, to, p) + Vector3.up * (Mathf.Sin(p * Mathf.PI) * arcH);
                Vector3 vel = pos - prev;
                if (vel.sqrMagnitude > 0.0001f) arrow.transform.rotation = Quaternion.LookRotation(vel);
                arrow.transform.position = pos;
                prev = pos;
                yield return null;
            }

            if (arrow != null)
            {
                // Crisp impact sparks + arrow thud audio on arrival
                SpawnBurstParticles("VFX_ArrowImpact", to, col, 6, 3.2f, 0.25f, 0.22f);
                AudioManager.Instance?.PlayArrowImpact(to);
                Destroy(arrow);
            }
        }

        private IEnumerator FloatAndFadeText(GameObject go, TextMesh tm, float lifetime)
        {
            Vector3 start = go.transform.position;
            Color baseCol = tm.color;
            float t = 0f;
            while (t < lifetime && go != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / lifetime);
                go.transform.position = start + Vector3.up * (p * 1.45f);
                if (BattleCamera != null)
                    go.transform.rotation = BattleCamera.transform.rotation;
                tm.color = new Color(baseCol.r, baseCol.g, baseCol.b, 1f - p * p);
                yield return null;
            }
            if (go != null) Destroy(go);
        }
    }
}
