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
        private Font _calligraphyFont;

        private void Awake()
        {
            Instance = this;
            SetupCameraIfMissing();
            BuildParticleMaterial();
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
            BattleCamera.backgroundColor = new Color(0.11f, 0.12f, 0.14f, 1f);
            BattleCamera.allowMSAA = true;
            BattleCamera.allowHDR = true;
            BattleCamera.fieldOfView = 44f;
            BattleCamera.nearClipPlane = 0.3f;
            BattleCamera.farClipPlane = 180f;
            ResetCameraView();
        }

        private void BuildParticleMaterial()
        {
            Shader sh = Shader.Find("Particles/Standard Unlit");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Particles/Additive");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _particleAdditiveMat = new Material(sh);
            var tex = Resources.Load<Texture2D>("Textures/vfx_soft_glow");
            if (tex != null) _particleAdditiveMat.mainTexture = tex;
        }

        public void ResetCameraView()
        {
            _cameraAnchor = _defaultAnchor;
            ApplyCameraTransform(Vector3.zero);
        }

        public void FocusCameraOnX(float worldX)
        {
            _cameraAnchor.x = Mathf.Clamp(worldX, -30f, 28f);
        }

        public void TriggerScreenShake(float durationSeconds, float magnitude = 0.85f)
        {
            _shakeDuration = Mathf.Max(0.05f, durationSeconds);
            _shakeRemaining = _shakeDuration;
            _shakeMagnitude = magnitude;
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
                _cameraAnchor.x = Mathf.Clamp(_cameraAnchor.x + panInput * 22f * Time.unscaledDeltaTime, -32f, 30f);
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
                // Unscaled or delta progression so tests running in real time measure exact 3.0s shake!
                _shakeRemaining -= Time.deltaTime;
                float damper = Mathf.Clamp01(_shakeRemaining / Mathf.Max(0.01f, _shakeDuration));
                float mag = _shakeMagnitude * (0.35f + 0.65f * damper);
                shakeOffset = new Vector3(
                    Mathf.Sin(Time.time * 47f) * mag,
                    Mathf.Cos(Time.time * 59f) * mag * 0.7f,
                    Mathf.Sin(Time.time * 37f) * mag * 0.5f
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

        public GameObject SpawnGateBreachVfx(Vector3 gatePos)
        {
            SpawnedVfxCount++;
            // Fiery explosion + smoke + splinter shockwave
            var fireGo = SpawnBurstParticles("VFX_GateBreachFire", gatePos + Vector3.up * 1.8f, new Color(1f, 0.45f, 0.12f), 90, 9.5f, 2.6f, 0.85f);
            SpawnBurstParticles("VFX_GateBreachSmoke", gatePos + Vector3.up * 2.2f, new Color(0.85f, 0.75f, 0.58f), 55, 6.5f, 2.8f, 1.15f);
            SpawnFloatingCallout(gatePos + Vector3.up * 5.8f, "城门告破！", new Color(1f, 0.25f, 0.15f), 3.0f, 0.22f);
            return fireGo;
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
                    // Guan Yu: Sweeping jade crescent blade wave across enemies
                    SpawnBurstParticles("DragonWave", casterPos + Vector3.up * 1.3f, col, 65, 8.5f, 1.5f, 0.65f, rootVfx.transform);
                    StartCoroutine(AnimateCrescentSlashWave(casterPos + Vector3.up * 1.2f, center, col));
                    break;

                case ActiveSkillPattern.ThunderRoarStun:
                    // Zhang Fei: Concentric golden sonic shockwave + black-gold thunder
                    SpawnBurstParticles("DangyangShockwave", center, col, 75, 10.0f, 1.4f, 0.75f, rootVfx.transform);
                    StartCoroutine(AnimateExpandingRing(center, col, 7.5f, 0.65f));
                    break;

                case ActiveSkillPattern.SevenPierces:
                    // Zhao Yun: 7 rapid silver dragon spear streaks
                    StartCoroutine(AnimateSevenSpearStreaks(casterPos, affectedTargets, col));
                    break;

                case ActiveSkillPattern.RedCliffsFirestorm:
                    // Zhuge Liang: Fire falling & burning multiple enemies ("火烧赤壁")
                    if (affectedTargets != null)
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
                    StartCoroutine(AnimateExpandingRing(center, col, 5.5f, 0.55f));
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

        private GameObject SpawnBurstParticles(string name, Vector3 pos, Color color, int count, float speed, float lifetime, float startSize, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            if (parent != null) go.transform.SetParent(parent, true);

            var ps = go.AddComponent<ParticleSystem>();
            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (_particleAdditiveMat != null) psr.sharedMaterial = _particleAdditiveMat;

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.5f, startSize * 1.25f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.15f;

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
            var bladeWave = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bladeWave.name = "DragonCrescentWave";
            Destroy(bladeWave.GetComponent<Collider>());
            bladeWave.transform.localScale = new Vector3(0.45f, 1.4f, 3.8f);
            var mr = bladeWave.GetComponent<MeshRenderer>();
            mr.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));
            mr.material.color = col;

            Vector3 dir = (target - start);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.1f) dir = Vector3.left;
            dir.Normalize();
            bladeWave.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            float dur = 0.55f;
            float t = 0f;
            while (t < dur && bladeWave != null)
            {
                t += Time.deltaTime;
                bladeWave.transform.position = start + dir * (t / dur * 11.5f);
                yield return null;
            }
            if (bladeWave != null) Destroy(bladeWave);
        }

        private IEnumerator AnimateExpandingRing(Vector3 center, Color col, float maxRadius, float dur)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "ShockwaveRing";
            Destroy(ring.GetComponent<Collider>());
            var mr = ring.GetComponent<MeshRenderer>();
            mr.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));

            float t = 0f;
            while (t < dur && ring != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float r = Mathf.Lerp(0.6f, maxRadius, p);
                ring.transform.position = new Vector3(center.x, center.y - 0.7f, center.z);
                ring.transform.localScale = new Vector3(r * 2f, 0.05f, r * 2f);
                mr.material.color = new Color(col.r, col.g, col.b, (1f - p) * 0.72f);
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
                SpawnBurstParticles("ZhaoYunPierce_" + i, dst, col, 18, 6.0f, 0.45f, 0.4f);
                yield return new WaitForSeconds(0.09f);
            }
        }

        private IEnumerator AnimateFireMeteorAndBurn(Vector3 targetGround, Color col)
        {
            Vector3 skyStart = targetGround + new Vector3(-2.5f, 9.5f, -1.2f);
            var meteor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            meteor.name = "RedCliffsFireMeteor";
            Destroy(meteor.GetComponent<Collider>());
            meteor.transform.localScale = Vector3.one * 0.65f;
            var mr = meteor.GetComponent<MeshRenderer>();
            mr.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));
            mr.material.color = new Color(1f, 0.55f, 0.1f, 0.95f);

            float fallDur = 0.26f;
            float t = 0f;
            while (t < fallDur && meteor != null)
            {
                t += Time.deltaTime;
                meteor.transform.position = Vector3.Lerp(skyStart, targetGround + Vector3.up * 0.5f, t / fallDur);
                yield return null;
            }
            if (meteor != null) Destroy(meteor);

            // Sustained fire pillar burning on the enemy spot!
            SpawnBurstParticles("RedCliffsFlamePillar", targetGround + Vector3.up * 0.4f, col, 45, 4.2f, 1.45f, 0.65f);
            SpawnBurstParticles("RedCliffsEmbers", targetGround + Vector3.up * 0.8f, new Color(1f, 0.82f, 0.2f), 25, 5.0f, 1.2f, 0.35f);
        }

        private IEnumerator AnimateArrowArc(Vector3 from, Vector3 to, Color col)
        {
            var arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arrow.name = "ArrowProjectile";
            Destroy(arrow.GetComponent<Collider>());
            arrow.transform.localScale = new Vector3(0.06f, 0.06f, 0.65f);
            var mr = arrow.GetComponent<MeshRenderer>();
            mr.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));
            mr.material.color = col;

            float dist = Vector3.Distance(from, to);
            float dur = Mathf.Clamp(dist / 22f, 0.15f, 0.55f);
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
            if (arrow != null) Destroy(arrow);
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
