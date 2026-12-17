using System;
using System.Collections.Generic;
using UnityEngine;

namespace JiangeTD
{
    [Serializable]
    public class KeyBindingConfig
    {
        public KeyCode skill1Key = KeyCode.Q;
        public KeyCode skill2Key = KeyCode.W;
        public KeyCode skill3Key = KeyCode.E;
        public KeyCode pauseKey = KeyCode.Space;
        public KeyCode speedToggleKey = KeyCode.Tab;
        public KeyCode resetCameraKey = KeyCode.R;
    }

    [Serializable]
    public class PlayerSaveState
    {
        public int wood = 300;
        public int iron = 300;
        public int gold = 500;

        public int attackUpgradeLevel = 0;
        public int defenseUpgradeLevel = 0;
        public int healthUpgradeLevel = 0;
        public int extraArmyCountLevel = 0;

        public DifficultyLevel difficulty = DifficultyLevel.Low;
        public float bgmVolume = 0.80f;
        public float sfxVolume = 0.90f;
        public bool autoCastShuSkills = false;

        public List<string> unlockedShuGenerals = new List<string>();
        public List<string> selectedShuGenerals = new List<string>();
        public KeyBindingConfig keyBindings = new KeyBindingConfig();
    }

    public class LootReward
    {
        public int wood;
        public int iron;
        public int gold;
    }

    public class PlayerProgressionManager : MonoBehaviour
    {
        private const string SavePrefKey = "JiangeTD_SaveState_v1";
        public static PlayerProgressionManager Instance { get; private set; }

        public PlayerSaveState State { get; private set; } = new PlayerSaveState();
        public event Action OnProgressionChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            LoadOrInitialize();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void LoadOrInitialize()
        {
            if (PlayerPrefs.HasKey(SavePrefKey))
            {
                try
                {
                    string json = PlayerPrefs.GetString(SavePrefKey);
                    var loaded = JsonUtility.FromJson<PlayerSaveState>(json);
                    if (loaded != null) State = loaded;
                }
                catch
                {
                    State = new PlayerSaveState();
                }
            }
            EnsureDefaultGenerals();
        }

        public void ResetToFreshDefault()
        {
            State = new PlayerSaveState();
            EnsureDefaultGenerals();
            Save();
        }

        private void EnsureDefaultGenerals()
        {
            if (State.unlockedShuGenerals == null) State.unlockedShuGenerals = new List<string>();
            if (State.selectedShuGenerals == null) State.selectedShuGenerals = new List<string>();
            if (State.keyBindings == null) State.keyBindings = new KeyBindingConfig();

            // Default starter unlocked Shu generals: 关羽, 张飞, 赵云, 诸葛亮
            string[] starters = { "shu_guanyu", "shu_zhangfei", "shu_zhaoyun", "shu_zhugeliang" };
            foreach (var id in starters)
            {
                if (!State.unlockedShuGenerals.Contains(id))
                    State.unlockedShuGenerals.Add(id);
            }

            if (State.selectedShuGenerals.Count == 0)
            {
                State.selectedShuGenerals.Add("shu_guanyu");
                State.selectedShuGenerals.Add("shu_zhangfei");
                State.selectedShuGenerals.Add("shu_zhugeliang");
            }
            while (State.selectedShuGenerals.Count > 3)
            {
                State.selectedShuGenerals.RemoveAt(State.selectedShuGenerals.Count - 1);
            }
        }

        public void Save()
        {
            string json = JsonUtility.ToJson(State);
            PlayerPrefs.SetString(SavePrefKey, json);
            PlayerPrefs.Save();
            OnProgressionChanged?.Invoke();
        }

        // Upgrade Costs (Wood + Iron)
        public void GetAttackUpgradeCost(out int woodCost, out int ironCost)
        {
            int lv = State.attackUpgradeLevel + 1;
            woodCost = 80 * lv;
            ironCost = 100 * lv;
        }

        public void GetDefenseUpgradeCost(out int woodCost, out int ironCost)
        {
            int lv = State.defenseUpgradeLevel + 1;
            woodCost = 100 * lv;
            ironCost = 90 * lv;
        }

        public void GetHealthUpgradeCost(out int woodCost, out int ironCost)
        {
            int lv = State.healthUpgradeLevel + 1;
            woodCost = 110 * lv;
            ironCost = 70 * lv;
        }

        public int GetExpandArmyGoldCost()
        {
            return 150 * (State.extraArmyCountLevel + 1);
        }

        public float GetAttackUpgradeMultiplier() => 1.0f + 0.08f * State.attackUpgradeLevel;
        public float GetDefenseUpgradeMultiplier() => 1.0f + 0.08f * State.defenseUpgradeLevel;
        public float GetHealthUpgradeMultiplier() => 1.0f + 0.10f * State.healthUpgradeLevel;

        public bool TryUpgradeAttack()
        {
            GetAttackUpgradeCost(out int w, out int i);
            if (State.wood < w || State.iron < i) return false;
            State.wood -= w;
            State.iron -= i;
            State.attackUpgradeLevel++;
            Save();
            return true;
        }

        public bool TryUpgradeDefense()
        {
            GetDefenseUpgradeCost(out int w, out int i);
            if (State.wood < w || State.iron < i) return false;
            State.wood -= w;
            State.iron -= i;
            State.defenseUpgradeLevel++;
            Save();
            return true;
        }

        public bool TryUpgradeHealth()
        {
            GetHealthUpgradeCost(out int w, out int i);
            if (State.wood < w || State.iron < i) return false;
            State.wood -= w;
            State.iron -= i;
            State.healthUpgradeLevel++;
            Save();
            return true;
        }

        public bool TryExpandArmyCount()
        {
            if (State.extraArmyCountLevel >= 6) return false;
            int cost = GetExpandArmyGoldCost();
            if (State.gold < cost) return false;
            State.gold -= cost;
            State.extraArmyCountLevel++;
            Save();
            return true;
        }

        public bool IsGeneralUnlocked(string generalId)
        {
            return State.unlockedShuGenerals.Contains(generalId);
        }

        public bool TryRecruitGeneral(string generalId)
        {
            if (IsGeneralUnlocked(generalId)) return false;
            var def = GeneralDatabase.GetById(generalId);
            if (def == null || def.faction != Faction.Shu) return false;
            int cost = Mathf.Max(150, def.recruitGoldCost);
            if (State.gold < cost) return false;
            State.gold -= cost;
            State.unlockedShuGenerals.Add(generalId);
            Save();
            return true;
        }

        public bool ToggleSelectShuGeneral(string generalId)
        {
            if (!IsGeneralUnlocked(generalId)) return false;
            if (State.selectedShuGenerals.Contains(generalId))
            {
                if (State.selectedShuGenerals.Count <= 1) return false; // Keep at least 1
                State.selectedShuGenerals.Remove(generalId);
                Save();
                return true;
            }
            if (State.selectedShuGenerals.Count >= 3)
            {
                State.selectedShuGenerals.RemoveAt(0);
            }
            State.selectedShuGenerals.Add(generalId);
            Save();
            return true;
        }

        public LootReward AwardVictoryLoot(DifficultyLevel difficulty)
        {
            CombatRules.GetDifficultyMultipliers(difficulty, out _, out _, out float lootMult);
            var reward = new LootReward
            {
                wood = Mathf.RoundToInt(260f * lootMult),
                iron = Mathf.RoundToInt(240f * lootMult),
                gold = Mathf.RoundToInt(320f * lootMult)
            };
            State.wood += reward.wood;
            State.iron += reward.iron;
            State.gold += reward.gold;
            Save();
            return reward;
        }

        public static List<GeneralDefinition> PickRandomThreeWeiGenerals(int? seed = null)
        {
            var pool = new List<GeneralDefinition>(GeneralDatabase.WeiGenerals);
            System.Random rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random(Guid.NewGuid().GetHashCode());
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }
            return pool.GetRange(0, Mathf.Min(3, pool.Count));
        }
    }
}
