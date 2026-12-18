using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JiangeTD
{
    public class CityGateController : MonoBehaviour
    {
        public float MaxHp { get; private set; } = CombatRules.CityGateMaxHp;
        public float CurrentHp { get; private set; } = CombatRules.CityGateMaxHp;
        public int RamHitCount { get; private set; }
        public bool IsBreached { get; private set; }

        public event Action OnGateBreached;

        private Transform _visualRoot;
        private Transform _doorL;
        private Transform _doorR;
        private readonly List<Transform> _debrisChunks = new List<Transform>();

        private Transform _hpBarRoot;
        private Transform _hpFillBar;
        private TextMesh _hpLabel;

        public void Initialize(Vector3 worldPos)
        {
            transform.position = worldPos;
            MaxHp = CombatRules.CityGateMaxHp;
            CurrentHp = MaxHp;
            RamHitCount = 0;
            IsBreached = false;

            BuildVisualModel();
            BuildWorldHealthBar();
            UpdateHealthBarVisual();
        }

        private void BuildVisualModel()
        {
            if (_visualRoot != null) Destroy(_visualRoot.gameObject);
            _debrisChunks.Clear();
            _doorL = null;
            _doorR = null;

            var prefab = Resources.Load<GameObject>("Models/Prop_CityGate");
            if (prefab != null)
            {
                var inst = Instantiate(prefab, transform);
                inst.name = "CityGateModel";
                _visualRoot = inst.transform;
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localRotation = Quaternion.identity;
                SnapHierarchyBottomToGround(_visualRoot, transform.position.y);
                BattleManager.ApplyHdTexturesToHierarchy(inst);

                foreach (var t in _visualRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.Contains("GateDoor_L")) _doorL = t;
                    else if (t.name.Contains("GateDoor_R")) _doorR = t;
                    else if (t.name.StartsWith("GateDebris_"))
                    {
                        _debrisChunks.Add(t);
                        t.gameObject.SetActive(false);
                    }
                }
            }
            else
            {
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.transform.SetParent(transform, false);
                fallback.transform.localScale = new Vector3(2.8f, 5.5f, 5.6f);
                fallback.transform.localPosition = new Vector3(0f, 2.75f, 0f);
                _visualRoot = fallback.transform;
            }
        }

        public static void SnapHierarchyBottomToGround(Transform visual, float targetGroundY)
        {
            var renderers = visual.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0) return;

            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combined.Encapsulate(renderers[i].bounds);
            }
            float deltaY = targetGroundY - combined.min.y;
            visual.position += new Vector3(0f, deltaY, 0f);
        }

        private void BuildWorldHealthBar()
        {
            if (_hpBarRoot != null) Destroy(_hpBarRoot.gameObject);

            var rootGo = new GameObject("GateBossHpBar");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = new Vector3(0f, 8.9f, 0f);
            _hpBarRoot = rootGo.transform;

            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bg.name = "HpBg";
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(_hpBarRoot, false);
            bg.transform.localScale = new Vector3(6.2f, 0.78f, 1f);
            var bgMat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color"));
            bgMat.color = new Color(0.10f, 0.04f, 0.04f, 0.94f);
            bg.GetComponent<MeshRenderer>().material = bgMat;

            var fillPivot = new GameObject("HpFillPivot");
            fillPivot.transform.SetParent(_hpBarRoot, false);
            fillPivot.transform.localPosition = new Vector3(-3.02f, 0f, -0.02f);
            _hpFillBar = fillPivot.transform;

            var fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fill.name = "HpFill";
            Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(_hpFillBar, false);
            fill.transform.localPosition = new Vector3(3.02f, 0f, 0f);
            fill.transform.localScale = new Vector3(6.04f, 0.62f, 1f);
            var fillMat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color"));
            fillMat.color = new Color(0.84f, 0.11f, 0.11f, 0.98f); // 鲜明红色血条
            fill.GetComponent<MeshRenderer>().material = fillMat;

            var lblGo = new GameObject("GateHpText");
            lblGo.transform.SetParent(_hpBarRoot, false);
            lblGo.transform.localPosition = new Vector3(0f, 0f, -0.04f); // 血条内部居中显示剩余血量
            _hpLabel = lblGo.AddComponent<TextMesh>();
            var font = Resources.Load<Font>("Fonts/BodyOrientalSerif") ?? Resources.Load<Font>("Fonts/TitleCalligraphy");
            if (font != null)
            {
                _hpLabel.font = font;
                var mr = lblGo.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = font.material;
            }
            _hpLabel.fontSize = 140;
            _hpLabel.fontStyle = FontStyle.Bold;
            _hpLabel.characterSize = 0.030f;
            _hpLabel.anchor = TextAnchor.MiddleCenter;
            _hpLabel.alignment = TextAlignment.Center;
            _hpLabel.color = new Color(1.0f, 0.92f, 0.16f, 1.0f); // 血条内亮黄色文字
        }

        private void LateUpdate()
        {
            if (_hpBarRoot != null && Camera.main != null)
            {
                _hpBarRoot.rotation = Camera.main.transform.rotation;
            }
        }

        /// <summary>
        /// Siege Battering Ram hits the City Gate: deducts exact 2,000 HP per hit (10 hits = 20,000 -> Breach!).
        /// </summary>
        public void ApplyBatteringRamHit()
        {
            if (IsBreached) return;

            RamHitCount++;
            CurrentHp = Mathf.Max(0f, CurrentHp - CombatRules.SiegeRamGateHitDamage);
            UpdateHealthBarVisual();

            AudioManager.Instance?.PlayRamHit();
            BattleVfxAndCameraController.Instance?.SpawnFloatingCallout(
                transform.position + new Vector3(-1.2f, 4.5f, 0f),
                $"-{(int)CombatRules.SiegeRamGateHitDamage}",
                new Color(1f, 0.42f, 0.18f),
                1.0f,
                0.15f
            );

            if (CurrentHp <= 0.01f)
            {
                TriggerGateBreach();
            }
            else
            {
                StartCoroutine(AnimateDoorImpactShudder());
            }
        }

        private void TriggerGateBreach()
        {
            if (IsBreached) return;
            IsBreached = true;
            CurrentHp = 0f;
            UpdateHealthBarVisual();

            AudioManager.Instance?.PlayGateShatter();
            AudioManager.Instance?.PlayWeiChargeShout();

            // Exact 3.0-second heavy screen shake!
            BattleVfxAndCameraController.Instance?.TriggerScreenShake(CombatRules.GateBreakScreenShakeDuration, 0.92f);
            BattleVfxAndCameraController.Instance?.SpawnGateBreachVfx(transform.position);

            StartCoroutine(AnimateGateCollapseAndDebris());
            OnGateBreached?.Invoke();
        }

        private void UpdateHealthBarVisual()
        {
            if (_hpFillBar != null)
            {
                float ratio = Mathf.Clamp01(CurrentHp / Mathf.Max(1f, MaxHp));
                _hpFillBar.localScale = new Vector3(ratio, 1f, 1f);
            }
            if (_hpLabel != null)
            {
                bool en = PlayerProgressionManager.Instance == null || PlayerProgressionManager.Instance.State.useEnglish;
                _hpLabel.text = IsBreached
                    ? (en ? "Gate Breached (0 / 20000)" : "城门已破 (0 / 20000)")
                    : (en ? $"City Gate {(int)CurrentHp} / {(int)MaxHp}" : $"城门 {(int)CurrentHp} / {(int)MaxHp}");
            }
        }

        private IEnumerator AnimateDoorImpactShudder()
        {
            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.deltaTime;
                float shake = Mathf.Sin(t * 75f) * 0.08f;
                if (_doorL != null) _doorL.localRotation = Quaternion.Euler(0f, shake * 35f, 0f);
                if (_doorR != null) _doorR.localRotation = Quaternion.Euler(0f, -shake * 35f, 0f);
                yield return null;
            }
            if (_doorL != null) _doorL.localRotation = Quaternion.identity;
            if (_doorR != null) _doorR.localRotation = Quaternion.identity;
        }

        private IEnumerator AnimateGateCollapseAndDebris()
        {
            // Smash double doors inward onto ground & scatter 8 debris blocks
            var velocities = new List<Vector3>();
            foreach (var chunk in _debrisChunks)
            {
                if (chunk == null) continue;
                chunk.gameObject.SetActive(true);
                velocities.Add(new Vector3(
                    UnityEngine.Random.Range(3.2f, 8.5f),
                    UnityEngine.Random.Range(3.5f, 7.5f),
                    UnityEngine.Random.Range(-3.5f, 3.5f)
                ));
            }

            float dur = 1.35f;
            float t = 0f;
            while (t < dur)
            {
                float dt = Time.deltaTime;
                t += dt;
                float p = Mathf.Clamp01(t / 0.45f);
                if (_doorL != null)
                {
                    _doorL.localRotation = Quaternion.Euler(0f, -85f * p, 78f * p);
                    if (p >= 1f) _doorL.gameObject.SetActive(false);
                }
                if (_doorR != null)
                {
                    _doorR.localRotation = Quaternion.Euler(0f, 85f * p, 78f * p);
                    if (p >= 1f) _doorR.gameObject.SetActive(false);
                }

                for (int i = 0; i < _debrisChunks.Count && i < velocities.Count; i++)
                {
                    var c = _debrisChunks[i];
                    if (c == null) continue;
                    Vector3 v = velocities[i];
                    v.y -= 15.5f * dt;
                    velocities[i] = v;
                    c.position += v * dt;
                    if (c.position.y < 0.18f)
                    {
                        c.position = new Vector3(c.position.x, 0.18f, c.position.z);
                        velocities[i] = new Vector3(v.x * 0.4f, 0f, v.z * 0.4f);
                    }
                    c.Rotate(160f * dt, 210f * dt, 120f * dt);
                }
                yield return null;
            }
        }
    }
}
