using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JiangeTD
{
    public class UnitController : MonoBehaviour
    {
        public Faction UnitFaction { get; private set; }
        public UnitType Type { get; private set; }
        public GeneralDefinition GeneralDef { get; private set; }
        public bool IsGeneral => Type == UnitType.General && GeneralDef != null;
        public bool IsOnHighCliff { get; private set; }
        public bool IsStationaryDefender { get; private set; }
        public bool IsElite { get; private set; }

        public float BaseHp { get; private set; }
        public float MaxHp { get; private set; }
        public float CurrentHp { get; private set; }
        public float AttackStat { get; private set; }
        public float DefenseStat { get; private set; }
        public float MoveSpeed { get; private set; }
        public float AttackRange { get; private set; }
        public float AttackInterval { get; private set; } = 1.25f;
        public float SeparationRadius { get; private set; } = 0.62f;
        public float GroundElevationY { get; private set; }

        public float ActiveSkillCooldownRemaining { get; private set; }
        public bool IsDead => CurrentHp <= 0.001f;
        public bool IsStunned => _stunTimer > 0f;
        public bool IsBurning => _burnTimer > 0f;
        public int CurrentWaypointIndex { get; private set; }
        public float LaneOffsetZ { get; private set; }

        private float _attackTimer;
        private float _stunTimer;
        private float _burnTimer;
        private float _burnDps;
        private float _burnTickAccum;
        private float _chargeSpeedBonusTimer;
        private bool _siegeRamBurnVfxActive;
        public bool IsSiegeRamBurningVfxActive => _siegeRamBurnVfxActive;

        private Transform _visualRoot;
        private Transform _weaponArm;
        private Transform _ramLog;
        private readonly List<Transform> _wheels = new List<Transform>();
        private Transform _attachedFlag;
        private float _baseVisualLocalY;
        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();
        private readonly List<Color> _bodyBaseColors = new List<Color>();
        private Coroutine _hitFeedbackCoroutine;
        private Coroutine _skillPoseCoroutine;
        private bool _isDying;

        private Transform _hpBarRoot;
        private Transform _hpFillPivot;
        private Material _hpFillMat;
        private TextMesh _nameAndHpLabel;
        private float _animPhase;

        public void Initialize(
            Faction faction,
            UnitType unitType,
            Vector3 spawnPos,
            bool isOnHighCliff,
            bool isStationaryDefender,
            float laneOffsetZ,
            float statScaleMult,
            float atkBonusMult,
            float defBonusMult,
            float hpBonusMult,
            float speedBonusMult,
            float atkSpeedBonusMult,
            float rangeBonusMult,
            GeneralDefinition generalDef = null,
            bool isElite = false)
        {
            UnitFaction = faction;
            Type = unitType;
            GeneralDef = generalDef;
            IsOnHighCliff = isOnHighCliff;
            IsStationaryDefender = isStationaryDefender;
            IsElite = isElite;
            LaneOffsetZ = laneOffsetZ;
            GroundElevationY = spawnPos.y;
            transform.position = spawnPos;

            float eliteHp = isElite ? 1.60f : 1.0f;
            float eliteAtk = isElite ? 1.35f : 1.0f;

            BaseHp = CombatRules.GetBaseHp(unitType);
            MaxHp = Mathf.Round(BaseHp * statScaleMult * hpBonusMult * eliteHp);
            CurrentHp = MaxHp;

            AttackStat = CombatRules.GetBaseAttack(unitType) * statScaleMult * atkBonusMult * eliteAtk;
            DefenseStat = CombatRules.GetBaseDefense(unitType) * statScaleMult * defBonusMult;
            MoveSpeed = CombatRules.GetBaseMoveSpeed(unitType) * speedBonusMult;
            AttackRange = CombatRules.GetBaseAttackRange(unitType, isOnHighCliff) * rangeBonusMult;
            AttackInterval = (unitType == UnitType.SiegeRam ? 2.0f : 1.20f) / Mathf.Max(0.5f, atkSpeedBonusMult);

            SeparationRadius = unitType == UnitType.SiegeRam ? 0.86f
                : (unitType == UnitType.Cavalry || unitType == UnitType.General ? 0.72f : 0.54f);

            ActiveSkillCooldownRemaining = IsGeneral ? 2.5f : 0f; // Ready shortly after entrance, then 10s CD!
            _animPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            Build3DModelAndFactionFlag();
            BuildOverheadHealthBar();
            RefreshOverheadBar();

            if (IsGeneral)
            {
                Color entranceCol = faction == Faction.Shu
                    ? new Color(0.95f, 0.72f, 0.25f)
                    : new Color(0.38f, 0.62f, 1.0f);
                BattleVfxAndCameraController.Instance?.SpawnGeneralEntranceVfx(transform.position, entranceCol, GeneralDef.displayName);
                StartCoroutine(PlayEntranceScalePop());
            }
        }

        private void Build3DModelAndFactionFlag()
        {
            if (_visualRoot != null) Destroy(_visualRoot.gameObject);
            _wheels.Clear();
            _bodyRenderers.Clear();
            _bodyBaseColors.Clear();
            _weaponArm = null;
            _ramLog = null;

            string modelRes = GetModelResourcePath(Type);
            var prefab = Resources.Load<GameObject>(modelRes);
            if (prefab != null)
            {
                var inst = Instantiate(prefab, transform);
                inst.name = "Visual3DModel";
                _visualRoot = inst.transform;
                _visualRoot.localPosition = Vector3.zero;
                // Face +X for Wei marching right, -X for Shu defending toward left
                _visualRoot.localRotation = Quaternion.identity;
                transform.rotation = Quaternion.Euler(0f, UnitFaction == Faction.Wei ? 0f : 180f, 0f);

                // Tint faction cloth / accents subtly so Wei (Dark Navy/Blue-Steel) & Shu (Crimson/Emerald-Gold) read crystal-clear
                ApplyFactionAccentTint(_visualRoot, UnitFaction);

                // Strictly snap bottom of mesh to GroundElevationY once and cache local Y -> ZERO per-frame bounds cost!
                CityGateController.SnapHierarchyBottomToGround(_visualRoot, transform.position.y);
                _baseVisualLocalY = _visualRoot.localPosition.y;

                foreach (var t in _visualRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.Contains("WeaponArm")) _weaponArm = t;
                    else if (t.name.Contains("RamLog")) _ramLog = t;
                    else if (t.name.StartsWith("Wheel_")) _wheels.Add(t);
                }

                // Cache body renderers & base colors for fast hit-flash feedback (strictly excluding HP bar!)
                foreach (var r in _visualRoot.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.sharedMaterial == null) continue;
                    _bodyRenderers.Add(r);
                    _bodyBaseColors.Add(r.material.HasProperty("_Color") ? r.material.color : Color.white);
                }
            }
            else
            {
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(fallback.GetComponent<Collider>());
                fallback.transform.SetParent(transform, false);
                fallback.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                _visualRoot = fallback.transform;
                _baseVisualLocalY = _visualRoot.localPosition.y;
            }

            // Attach Faction Battle Flag ("双方军队都需要有旗帜")!
            string flagModelPath = UnitFaction == Faction.Wei ? "Models/Prop_Flag_Wei" : "Models/Prop_Flag_Shu";
            string flagTexPath = UnitFaction == Faction.Wei ? "Textures/flag_wei" : "Textures/flag_shu";
            var flagPrefab = Resources.Load<GameObject>(flagModelPath);
            if (flagPrefab != null)
            {
                var flagObj = Instantiate(flagPrefab, transform);
                flagObj.name = "ArmyFactionBanner";
                float flagScale = Type == UnitType.General ? 0.58f : (Type == UnitType.SiegeRam ? 0.65f : 0.42f);
                flagObj.transform.localScale = Vector3.one * flagScale;
                float backX = Type == UnitType.SiegeRam ? -0.85f : -0.28f;
                float mountY = Type == UnitType.SiegeRam ? 1.65f : (Type == UnitType.Cavalry || Type == UnitType.General ? 0.95f : 0.55f);
                flagObj.transform.localPosition = new Vector3(backX, mountY, 0.15f);
                ApplyBannerTexture(flagObj.transform, flagTexPath);
                _attachedFlag = flagObj.transform;
            }
        }

        public static void ApplyBannerTexture(Transform flagHierarchy, string texResourcePath)
        {
            var tex = Resources.Load<Texture2D>(texResourcePath);
            if (tex == null) return;
            foreach (var r in flagHierarchy.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("BannerCloth"))
                {
                    var mat = new Material(Shader.Find("Unlit/Texture") ?? Shader.Find("Standard"));
                    mat.mainTexture = tex;
                    r.material = mat;
                }
            }
        }

        private static void ApplyFactionAccentTint(Transform root, Faction faction)
        {
            Color factionTint = faction == Faction.Wei
                ? new Color(0.16f, 0.26f, 0.48f, 1f)
                : new Color(0.62f, 0.16f, 0.14f, 1f);

            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r.name.Contains("Skirt") || r.name.Contains("Cape") || r.name.Contains("Saddle") || r.name.Contains("Pauldron"))
                {
                    r.material.color = Color.Lerp(r.material.color, factionTint, 0.65f);
                }
            }
        }

        private static string GetModelResourcePath(UnitType type)
        {
            switch (type)
            {
                case UnitType.Cavalry:  return "Models/Unit_Cavalry";
                case UnitType.Shield:   return "Models/Unit_Shield";
                case UnitType.Archer:   return "Models/Unit_Archer";
                case UnitType.Spearman: return "Models/Unit_Spearman";
                case UnitType.SiegeRam: return "Models/Unit_SiegeRam";
                case UnitType.General:  return "Models/Unit_General";
                default:                return "Models/Unit_Shield";
            }
        }

        private void BuildOverheadHealthBar()
        {
            var barGo = new GameObject("UnitOverheadHp");
            barGo.transform.SetParent(transform, false);
            float barHeight = Type == UnitType.General ? 3.55f
                : (Type == UnitType.SiegeRam ? 2.85f : (Type == UnitType.Cavalry ? 2.55f : 2.05f));
            barGo.transform.localPosition = new Vector3(0f, barHeight, 0f);
            _hpBarRoot = barGo.transform;

            float width = IsGeneral ? 1.85f : (Type == UnitType.SiegeRam ? 1.65f : 1.15f);
            float height = IsGeneral ? 0.20f : 0.14f;

            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(_hpBarRoot, false);
            bg.transform.localScale = new Vector3(width, height, 1f);
            var bgMat = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default"));
            bgMat.color = new Color(0.08f, 0.08f, 0.10f, 1.0f);
            bg.GetComponent<MeshRenderer>().material = bgMat;

            var pivotGo = new GameObject("FillPivot");
            pivotGo.transform.SetParent(_hpBarRoot, false);
            pivotGo.transform.localPosition = new Vector3(-width * 0.48f, 0f, -0.025f);
            _hpFillPivot = pivotGo.transform;

            var fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fill.name = "HpFill";
            Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(_hpFillPivot, false);
            fill.transform.localPosition = new Vector3(width * 0.48f, 0f, 0f);
            fill.transform.localScale = new Vector3(width * 0.96f, height * 0.76f, 1f);
            _hpFillMat = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default"));
            _hpFillMat.color = new Color(0.18f, 0.86f, 0.36f, 1.0f);
            fill.GetComponent<MeshRenderer>().material = _hpFillMat;

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(_hpBarRoot, false);
            txtGo.transform.localPosition = new Vector3(0f, height + 0.16f, -0.045f);
            _nameAndHpLabel = txtGo.AddComponent<TextMesh>();
            var font = Resources.Load<Font>("Fonts/BodyOrientalSerif");
            if (font != null)
            {
                _nameAndHpLabel.font = font;
                var mr = txtGo.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = font.material;
            }
            _nameAndHpLabel.fontSize = 128;
            _nameAndHpLabel.fontStyle = FontStyle.Bold;
            _nameAndHpLabel.characterSize = IsGeneral ? 0.019f : 0.015f;
            _nameAndHpLabel.anchor = TextAnchor.MiddleCenter;
            _nameAndHpLabel.color = IsGeneral
                ? new Color(1.0f, 0.88f, 0.48f, 1f)
                : new Color(0.97f, 0.97f, 0.95f, 1.0f);
        }

        private void RefreshOverheadBar()
        {
            float ratio = Mathf.Clamp01(CurrentHp / Mathf.Max(1f, MaxHp));
            if (_hpFillPivot != null)
            {
                _hpFillPivot.localScale = new Vector3(ratio, 1f, 1f);
            }
            if (_hpFillMat != null)
            {
                // 70%以上绿色，20%-69%黄色，19%及以下红色
                if (ratio >= 0.70f)
                    _hpFillMat.color = new Color(0.18f, 0.86f, 0.36f, 1.0f);
                else if (ratio >= 0.20f)
                    _hpFillMat.color = new Color(0.98f, 0.82f, 0.14f, 1.0f);
                else
                    _hpFillMat.color = new Color(0.92f, 0.18f, 0.16f, 1.0f);
            }
            if (_nameAndHpLabel != null)
            {
                bool en = PlayerProgressionManager.Instance == null || PlayerProgressionManager.Instance.State.useEnglish;
                string facTag = UnitFaction == Faction.Wei ? (en ? "Wei" : "魏") : (en ? "Shu" : "蜀");
                string eliteTag = IsElite ? (en ? "Elite " : "精英·") : "";
                string title = IsGeneral ? GeneralDef.GetName(en) : CombatRules.GetUnitTypeName(Type, en);
                _nameAndHpLabel.text = $"[{facTag}·{eliteTag}{title}] {Mathf.CeilToInt(CurrentHp)}";
            }

            // 器械(攻城车)血量降至 20% 及以下时触发持续燃烧特效！
            if (Type == UnitType.SiegeRam && !IsDead && !_siegeRamBurnVfxActive && ratio <= 0.2001f)
            {
                _siegeRamBurnVfxActive = true;
                BattleVfxAndCameraController.Instance?.AttachPersistentBurnVfx(transform);
                BattleVfxAndCameraController.Instance?.SpawnFloatingCallout(
                    transform.position + Vector3.up * 3.1f, "器械起火！", new Color(1.0f, 0.40f, 0.10f), 1.6f, 0.13f);
            }
        }

        private void LateUpdate()
        {
            if (_hpBarRoot != null && Camera.main != null)
            {
                _hpBarRoot.rotation = Camera.main.transform.rotation;
            }
        }

        public void TickTimers(float dt)
        {
            if (IsDead) return;

            if (_attackTimer > 0f) _attackTimer -= dt;
            if (_stunTimer > 0f) _stunTimer -= dt;
            if (_chargeSpeedBonusTimer > 0f) _chargeSpeedBonusTimer -= dt;

            if (IsGeneral && ActiveSkillCooldownRemaining > 0f)
            {
                ActiveSkillCooldownRemaining = Mathf.Max(0f, ActiveSkillCooldownRemaining - dt);
            }

            if (_burnTimer > 0f)
            {
                _burnTimer -= dt;
                _burnTickAccum += dt;
                if (_burnTickAccum >= 0.5f)
                {
                    _burnTickAccum -= 0.5f;
                    ReceiveDirectDamage(_burnDps * 0.5f);
                }
            }

            // Gentle banner flutter animation
            if (_attachedFlag != null)
            {
                float flutter = Mathf.Sin(Time.time * 6.5f + _animPhase) * 6f;
                _attachedFlag.localRotation = Quaternion.Euler(0f, flutter, 0f);
            }
        }

        public void ResetSkillCooldownToTenSeconds()
        {
            ActiveSkillCooldownRemaining = CombatRules.UniversalSkillCooldown; // Strictly 10.0s!
        }

        public bool CanAttackNow() => !IsDead && !IsStunned && _attackTimer <= 0f;

        public void MarkAttackExecuted()
        {
            _attackTimer = AttackInterval;
            if (Type == UnitType.SiegeRam)
            {
                StartCoroutine(AnimateBatteringRamSlam());
            }
            else if (_weaponArm != null)
            {
                StartCoroutine(AnimateWeaponSwing());
            }
        }

        public void AdvanceAlongWaypoints(IReadOnlyList<Vector3> roadWaypoints, float dt, bool isGateBreached, float gateBlockX)
        {
            if (IsDead || IsStunned || IsStationaryDefender || roadWaypoints == null || roadWaypoints.Count == 0)
                return;

            CurrentWaypointIndex = Mathf.Clamp(CurrentWaypointIndex, 0, roadWaypoints.Count - 1);
            Vector3 targetWp = roadWaypoints[CurrentWaypointIndex];
            targetWp.z += LaneOffsetZ;
            targetWp.y = GroundElevationY;

            // Prevent ANY unit from passing or clipping through the closed Central City Gate!
            // SiegeRam advances right up to the wooden gate doors (gateBlockX - 1.75f), while Wei troops hold behind at (gateBlockX - 3.35f) so they never block the ram!
            float stopLimitX = (Type == UnitType.SiegeRam) ? (gateBlockX - 1.75f) : (gateBlockX - 3.35f);
            if (!isGateBreached && targetWp.x > stopLimitX && transform.position.x >= stopLimitX - 0.05f)
            {
                Vector3 clamped = transform.position;
                clamped.x = Mathf.Min(clamped.x, stopLimitX);
                transform.position = clamped;
                return;
            }

            Vector3 toTarget = targetWp - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < 0.45f)
            {
                if (CurrentWaypointIndex < roadWaypoints.Count - 1)
                {
                    CurrentWaypointIndex++;
                    targetWp = roadWaypoints[CurrentWaypointIndex];
                    targetWp.z += LaneOffsetZ;
                    toTarget = targetWp - transform.position;
                    toTarget.y = 0f;
                }
            }

            if (toTarget.sqrMagnitude > 0.001f)
            {
                Vector3 dir = toTarget.normalized;
                float speedMult = _chargeSpeedBonusTimer > 0f ? 1.32f : 1.0f;
                Vector3 nextPos = transform.position + dir * (MoveSpeed * speedMult * dt);
                if (!isGateBreached) nextPos.x = Mathf.Min(nextPos.x, stopLimitX);
                nextPos.y = GroundElevationY;
                transform.position = nextPos;

                // Rotate smoothly toward movement direction ( Blender models face +X in local space )
                float yaw = Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), dt * 10f);

                AnimateLocomotion(dt);
            }
        }

        private void AnimateLocomotion(float dt)
        {
            if (Type == UnitType.SiegeRam)
            {
                foreach (var w in _wheels)
                {
                    if (w != null) w.Rotate(0f, 0f, -180f * dt, Space.Self);
                }
            }
            else if (_visualRoot != null)
            {
                float freq = (Type == UnitType.Cavalry || Type == UnitType.General) ? 13f : 9.5f;
                float bob = Mathf.Abs(Mathf.Sin(Time.time * freq + _animPhase)) * 0.05f;
                Vector3 lp = _visualRoot.localPosition;
                // Use cached base ground snap Y + positive stride bounce (zero ground clip, zero per-frame Renderer scan!)
                lp.y = _baseVisualLocalY + bob;
                _visualRoot.localPosition = lp;
            }
        }

        public void TriggerWeiGateBreachChargeShout()
        {
            if (IsDead || UnitFaction != Faction.Wei) return;
            _chargeSpeedBonusTimer = 5.0f;
            bool en = PlayerProgressionManager.Instance == null || PlayerProgressionManager.Instance.State.useEnglish;
            BattleVfxAndCameraController.Instance?.SpawnFloatingCallout(
                transform.position + Vector3.up * 2.7f,
                en ? "Charge! Attack!" : "冲啊！杀啊！",
                new Color(1.0f, 0.82f, 0.24f),
                2.5f,
                IsGeneral ? 0.17f : 0.13f
            );
        }

        public void ApplyStun(float seconds)
        {
            if (IsDead) return;
            _stunTimer = Mathf.Max(_stunTimer, seconds);
            BattleVfxAndCameraController.Instance?.SpawnFloatingCallout(
                transform.position + Vector3.up * 2.4f, "震慑", new Color(1f, 0.85f, 0.3f), 1.0f, 0.10f);
        }

        public void ApplyBurn(float dps, float durationSeconds)
        {
            if (IsDead) return;
            // Heavy armored wet-hide roof on Siege Battering Rams resists 60% of fire burn DoT!
            float effectiveDps = (Type == UnitType.SiegeRam) ? (dps * 0.40f) : dps;
            _burnDps = Mathf.Max(_burnDps, effectiveDps);
            _burnTimer = Mathf.Max(_burnTimer, durationSeconds);
            BattleVfxAndCameraController.Instance?.SpawnFloatingCallout(
                transform.position + Vector3.up * 2.4f, "灼烧", new Color(1f, 0.36f, 0.1f), 1.1f, 0.10f);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
            RefreshOverheadBar();
        }

        public void ReceiveDirectDamage(float finalDamage)
        {
            ReceiveDirectDamage(finalDamage, Vector3.zero, false);
        }

        public void ReceiveDirectDamage(float finalDamage, Vector3 hitDirection, bool isHeavyHit)
        {
            if (IsDead) return;
            float dmg = Mathf.Max(1f, finalDamage);
            CurrentHp = Mathf.Max(0f, CurrentHp - dmg);
            RefreshOverheadBar();

            if (CurrentHp <= 0.001f)
            {
                CurrentHp = 0f;
                TriggerDeathSequence();
                return;
            }

            if (gameObject.activeInHierarchy)
            {
                if (_hitFeedbackCoroutine != null) StopCoroutine(_hitFeedbackCoroutine);
                _hitFeedbackCoroutine = StartCoroutine(PlayHitFlashAndRecoil(hitDirection, isHeavyHit));
            }
        }

        private void TriggerDeathSequence()
        {
            if (_isDying) return;
            _isDying = true;
            if (_hpBarRoot != null) _hpBarRoot.gameObject.SetActive(false);

            BattleVfxAndCameraController.Instance?.SpawnDeathDustVfx(transform.position);

            if (gameObject.activeInHierarchy && Time.timeScale <= 3.0f)
            {
                if (_hitFeedbackCoroutine != null) StopCoroutine(_hitFeedbackCoroutine);
                RestoreBodyColors();
                StartCoroutine(PlayDeathCollapse());
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void RestoreBodyColors()
        {
            for (int i = 0; i < _bodyRenderers.Count && i < _bodyBaseColors.Count; i++)
            {
                var r = _bodyRenderers[i];
                if (r != null && r.material != null && r.material.HasProperty("_Color"))
                    r.material.color = _bodyBaseColors[i];
            }
        }

        private IEnumerator PlayHitFlashAndRecoil(Vector3 hitDir, bool isHeavyHit)
        {
            Color flashCol = isHeavyHit ? new Color(1.0f, 0.72f, 0.42f, 1f) : new Color(1.0f, 0.92f, 0.84f, 1f);
            float flashWeight = isHeavyHit ? 0.72f : 0.52f;
            for (int i = 0; i < _bodyRenderers.Count && i < _bodyBaseColors.Count; i++)
            {
                var r = _bodyRenderers[i];
                if (r != null && r.material != null && r.material.HasProperty("_Color"))
                    r.material.color = Color.Lerp(_bodyBaseColors[i], flashCol, flashWeight);
            }

            // Subtle recoil tilt on visual root (never lowers Y below ground snap!)
            float dur = isHeavyHit ? 0.11f : 0.08f;
            float tiltMag = isHeavyHit ? 11.5f : 6.5f;
            float t = 0f;
            while (t < dur && _visualRoot != null && !_isDying)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float wave = Mathf.Sin(p * Mathf.PI);
                _visualRoot.localRotation = Quaternion.Euler(0f, 0f, -tiltMag * wave);
                yield return null;
            }

            if (_visualRoot != null && !_isDying)
                _visualRoot.localRotation = Quaternion.identity;
            RestoreBodyColors();
            _hitFeedbackCoroutine = null;
        }

        private IEnumerator PlayDeathCollapse()
        {
            float dur = 0.32f;
            float t = 0f;
            Vector3 startScale = _visualRoot != null ? _visualRoot.localScale : Vector3.one;
            while (t < dur && _visualRoot != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float ease = p * p;
                _visualRoot.localRotation = Quaternion.Euler(0f, 0f, -82f * ease);
                _visualRoot.localScale = Vector3.Lerp(startScale, startScale * 0.25f, p);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        public void FaceTowardWorldPoint(Vector3 targetPos)
        {
            Vector3 diff = targetPos - transform.position;
            diff.y = 0f;
            if (diff.sqrMagnitude > 0.001f)
            {
                float yaw = Mathf.Atan2(-diff.z, diff.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        public void PlayCampMarchOutEmerge()
        {
            if (IsDead || !gameObject.activeInHierarchy || Time.timeScale > 3.0f) return;
            StartCoroutine(AnimateCampMarchOutEmerge());
        }

        private IEnumerator AnimateCampMarchOutEmerge()
        {
            if (_visualRoot == null) yield break;
            float dur = 0.42f;
            float t = 0f;
            while (t < dur && _visualRoot != null && !_isDying)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float ease = 1f - (1f - p) * (1f - p);
                float s = Mathf.Lerp(0.55f, 1.0f, ease);
                _visualRoot.localScale = Vector3.one * s;
                yield return null;
            }
            if (_visualRoot != null && !_isDying)
            {
                _visualRoot.localScale = Vector3.one;
                CityGateController.SnapHierarchyBottomToGround(_visualRoot, GroundElevationY);
                _baseVisualLocalY = _visualRoot.localPosition.y;
            }
        }

        private IEnumerator PlayEntranceScalePop()
        {
            Vector3 targetScale = Vector3.one;
            transform.localScale = Vector3.one * 0.25f;
            float t = 0f;
            while (t < 0.38f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 0.38f);
                float overshoot = 1f + Mathf.Sin(p * Mathf.PI) * 0.18f;
                transform.localScale = targetScale * (Mathf.Lerp(0.25f, 1f, p) * overshoot);
                yield return null;
            }
            transform.localScale = targetScale;
            if (_visualRoot != null)
            {
                CityGateController.SnapHierarchyBottomToGround(_visualRoot, GroundElevationY);
                _baseVisualLocalY = _visualRoot.localPosition.y;
            }
        }

        public void PlayGeneralSkillPose(GeneralDefinition def)
        {
            if (def == null || IsDead || !gameObject.activeInHierarchy) return;
            if (_skillPoseCoroutine != null) StopCoroutine(_skillPoseCoroutine);
            _skillPoseCoroutine = StartCoroutine(AnimateGeneralSkillPose(def));
        }

        private IEnumerator AnimateGeneralSkillPose(GeneralDefinition def)
        {
            // Extended ~1.35s heroic 3D casting choreography matching the 2D skill slot animation!
            bool isBow = def.skillPattern == ActiveSkillPattern.SnipeHeavyTarget;
            bool isSpear = def.skillPattern == ActiveSkillPattern.SevenPierces || def.skillPattern == ActiveSkillPattern.CavalryStampede;
            bool isRoarOrFan = def.skillPattern == ActiveSkillPattern.ThunderRoarStun
                            || def.skillPattern == ActiveSkillPattern.RedCliffsFirestorm
                            || def.skillPattern == ActiveSkillPattern.TacticalDrain
                            || def.skillPattern == ActiveSkillPattern.RallyAndHeal;

            Vector3 baseScale = Vector3.one;
            if (isBow)
            {
                // Draw Bow & Shoot: pull back & aim upward for 0.50s, then snap release!
                float t = 0f;
                while (t < 0.50f && !_isDying)
                {
                    t += Time.deltaTime;
                    float p = Mathf.Clamp01(t / 0.50f);
                    if (_weaponArm != null) _weaponArm.localRotation = Quaternion.Euler(0f, -22f * p, 42f * p);
                    if (_visualRoot != null) _visualRoot.localRotation = Quaternion.Euler(0f, 0f, 10f * p);
                    transform.localScale = baseScale * (1f + 0.12f * p);
                    yield return null;
                }
                // Release snap + recoil
                t = 0f;
                while (t < 0.35f && !_isDying)
                {
                    t += Time.deltaTime;
                    float p = Mathf.Clamp01(t / 0.35f);
                    if (_weaponArm != null) _weaponArm.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-22f, 18f, p), Mathf.Lerp(42f, -15f, p));
                    if (_visualRoot != null) _visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(10f, -6f, p));
                    transform.localScale = baseScale * Mathf.Lerp(1.12f, 1.0f, p);
                    yield return null;
                }
            }
            else if (isSpear)
            {
                // Rapid 5-thrust silver spear flurry!
                for (int thrust = 0; thrust < 5 && !_isDying; thrust++)
                {
                    float t = 0f;
                    while (t < 0.18f && !_isDying)
                    {
                        t += Time.deltaTime;
                        float wave = Mathf.Sin((t / 0.18f) * Mathf.PI);
                        float yawAlt = (thrust % 2 == 0 ? 18f : -18f) * wave;
                        if (_weaponArm != null) _weaponArm.localRotation = Quaternion.Euler(0f, yawAlt, -38f * wave);
                        if (_visualRoot != null) _visualRoot.localRotation = Quaternion.Euler(0f, 0f, -8f * wave);
                        transform.localScale = baseScale * (1f + 0.10f * wave);
                        yield return null;
                    }
                }
            }
            else if (isRoarOrFan)
            {
                // Heroic warhorse rear-up / fan sweep / thunder roar
                float t = 0f;
                while (t < 0.95f && !_isDying)
                {
                    t += Time.deltaTime;
                    float p = Mathf.Clamp01(t / 0.95f);
                    float wave = Mathf.Sin(p * Mathf.PI);
                    if (_visualRoot != null) _visualRoot.localRotation = Quaternion.Euler(0f, 0f, 14f * wave);
                    if (_weaponArm != null) _weaponArm.localRotation = Quaternion.Euler(0f, Mathf.Sin(p * Mathf.PI * 2f) * 52f, 55f * wave);
                    transform.localScale = baseScale * (1f + 0.16f * wave);
                    yield return null;
                }
            }
            else
            {
                // Raise Sword / Crescent Blade overhead -> Hold glint -> Heavy Diagonal Cleave!
                float t = 0f;
                while (t < 0.45f && !_isDying)
                {
                    t += Time.deltaTime;
                    float p = Mathf.Clamp01(t / 0.45f);
                    float ease = 1f - (1f - p) * (1f - p);
                    if (_weaponArm != null) _weaponArm.localRotation = Quaternion.Euler(0f, -25f * ease, 76f * ease);
                    if (_visualRoot != null) _visualRoot.localRotation = Quaternion.Euler(0f, 0f, 12f * ease);
                    transform.localScale = baseScale * (1f + 0.16f * ease);
                    yield return null;
                }
                // Violent downward slash!
                t = 0f;
                while (t < 0.28f && !_isDying)
                {
                    t += Time.deltaTime;
                    float p = Mathf.Clamp01(t / 0.28f);
                    if (_weaponArm != null) _weaponArm.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-25f, 62f, p), Mathf.Lerp(76f, -65f, p));
                    if (_visualRoot != null) _visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(12f, -10f, p));
                    yield return null;
                }
                // Return smoothly
                t = 0f;
                while (t < 0.35f && !_isDying)
                {
                    t += Time.deltaTime;
                    float p = Mathf.Clamp01(t / 0.35f);
                    if (_weaponArm != null) _weaponArm.localRotation = Quaternion.Euler(0f, Mathf.Lerp(62f, 0f, p), Mathf.Lerp(-65f, 0f, p));
                    if (_visualRoot != null) _visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-10f, 0f, p));
                    transform.localScale = baseScale * Mathf.Lerp(1.16f, 1.0f, p);
                    yield return null;
                }
            }

            if (!_isDying)
            {
                if (_weaponArm != null) _weaponArm.localRotation = Quaternion.identity;
                if (_visualRoot != null) _visualRoot.localRotation = Quaternion.identity;
                transform.localScale = baseScale;
            }
            _skillPoseCoroutine = null;
        }

        private IEnumerator AnimateWeaponSwing()
        {
            if (_weaponArm == null) yield break;
            Quaternion baseRot = Quaternion.identity;
            float t = 0f;
            while (t < 0.24f && _weaponArm != null)
            {
                t += Time.deltaTime;
                float ang = Mathf.Sin((t / 0.24f) * Mathf.PI) * 42f;
                _weaponArm.localRotation = Quaternion.Euler(0f, ang, -ang * 0.5f);
                yield return null;
            }
            if (_weaponArm != null) _weaponArm.localRotation = baseRot;
        }

        private IEnumerator AnimateBatteringRamSlam()
        {
            if (_ramLog == null) yield break;
            Vector3 origin = _ramLog.localPosition;
            // Pull back
            float t = 0f;
            while (t < 0.28f && _ramLog != null)
            {
                t += Time.deltaTime;
                _ramLog.localPosition = origin + new Vector3(-0.55f * (t / 0.28f), 0f, 0f);
                yield return null;
            }
            // Slam forward!
            t = 0f;
            while (t < 0.12f && _ramLog != null)
            {
                t += Time.deltaTime;
                _ramLog.localPosition = origin + new Vector3(Mathf.Lerp(-0.55f, 0.52f, t / 0.12f), 0f, 0f);
                yield return null;
            }
            // Return
            t = 0f;
            while (t < 0.22f && _ramLog != null)
            {
                t += Time.deltaTime;
                _ramLog.localPosition = origin + new Vector3(Mathf.Lerp(0.52f, 0f, t / 0.22f), 0f, 0f);
                yield return null;
            }
            if (_ramLog != null) _ramLog.localPosition = origin;
        }
    }
}
