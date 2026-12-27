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
        public int wood = 1500;
        public int iron = 1500;
        public int gold = 2500;

        public int attackUpgradeLevel = 0;
        public int defenseUpgradeLevel = 0;
        public int healthUpgradeLevel = 0;
        public int extraArmyCountLevel = 0;

        public DifficultyLevel difficulty = DifficultyLevel.Low;
        public int currentLevel = 1;
        public int maxUnlockedLevel = 1;
        public int consecutiveDefeats = 0;
        public float bgmVolume = 0.80f;
        public float sfxVolume = 0.90f;
        public float voiceVolume = 1.00f;
        public bool autoCastShuSkills = false;
        public bool useEnglish = true; // Default language: English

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
        public const string SavePrefKey = "JiangeTD_SaveState_v6";
        public const int MaxStatUpgradeLevel = 10;
        public const int MaxExtraArmyLevel = 6;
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

            // Top 3 deployment slots default to EMPTY ("", "", "") so players drag/click generals into slots!
            while (State.selectedShuGenerals.Count < 3)
            {
                State.selectedShuGenerals.Add("");
            }
            while (State.selectedShuGenerals.Count > 3)
            {
                State.selectedShuGenerals.RemoveAt(State.selectedShuGenerals.Count - 1);
            }
            State.maxUnlockedLevel = Mathf.Clamp(State.maxUnlockedLevel, 1, 3);
            State.currentLevel = Mathf.Clamp(State.currentLevel, 1, State.maxUnlockedLevel);
            State.consecutiveDefeats = Mathf.Max(0, State.consecutiveDefeats);
            if (State.keyBindings.skill1Key == KeyCode.None) State.keyBindings.skill1Key = KeyCode.Q;
            if (State.keyBindings.skill2Key == KeyCode.None) State.keyBindings.skill2Key = KeyCode.W;
            if (State.keyBindings.skill3Key == KeyCode.None) State.keyBindings.skill3Key = KeyCode.E;
        }

        public bool AssignShuGeneralToSlot(int slotIndex, string generalId)
        {
            if (slotIndex < 0 || slotIndex >= 3) return false;
            if (!IsGeneralUnlocked(generalId)) return false;
            EnsureDefaultGenerals();

            // If already deployed in another slot, swap cleanly!
            int prevIdx = State.selectedShuGenerals.IndexOf(generalId);
            if (prevIdx >= 0 && prevIdx != slotIndex)
            {
                State.selectedShuGenerals[prevIdx] = State.selectedShuGenerals[slotIndex];
            }
            State.selectedShuGenerals[slotIndex] = generalId;
            Save();
            return true;
        }

        public bool SwapShuGeneralSlots(int slotA, int slotB)
        {
            if (slotA < 0 || slotA >= 3 || slotB < 0 || slotB >= 3 || slotA == slotB) return false;
            EnsureDefaultGenerals();
            string tmp = State.selectedShuGenerals[slotA];
            State.selectedShuGenerals[slotA] = State.selectedShuGenerals[slotB];
            State.selectedShuGenerals[slotB] = tmp;
            Save();
            return true;
        }

        public bool ClearShuGeneralSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 3) return false;
            EnsureDefaultGenerals();
            if (string.IsNullOrEmpty(State.selectedShuGenerals[slotIndex])) return false;

            State.selectedShuGenerals[slotIndex] = "";
            Save();
            return true;
        }

        public int GetDeployedGeneralCount()
        {
            EnsureDefaultGenerals();
            int count = 0;
            foreach (var g in State.selectedShuGenerals)
                if (!string.IsNullOrEmpty(g)) count++;
            return count;
        }

        public int RecordDefeat()
        {
            State.consecutiveDefeats++;
            Save();
            return State.consecutiveDefeats;
        }

        public void ResetConsecutiveDefeats()
        {
            State.consecutiveDefeats = 0;
            Save();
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

        public bool IsAttackMaxed => State.attackUpgradeLevel >= MaxStatUpgradeLevel;
        public bool IsDefenseMaxed => State.defenseUpgradeLevel >= MaxStatUpgradeLevel;
        public bool IsHealthMaxed => State.healthUpgradeLevel >= MaxStatUpgradeLevel;
        public bool IsExtraArmyMaxed => State.extraArmyCountLevel >= MaxExtraArmyLevel;

        public bool TryUpgradeAttack()
        {
            if (IsAttackMaxed) return false;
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
            if (IsDefenseMaxed) return false;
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
            if (IsHealthMaxed) return false;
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
            if (IsExtraArmyMaxed) return false;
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
            EnsureDefaultGenerals();
            int existingIdx = State.selectedShuGenerals.IndexOf(generalId);
            if (existingIdx >= 0)
            {
                State.selectedShuGenerals[existingIdx] = "";
                Save();
                return true;
            }
            int emptyIdx = State.selectedShuGenerals.IndexOf("");
            if (emptyIdx >= 0)
            {
                State.selectedShuGenerals[emptyIdx] = generalId;
            }
            else
            {
                State.selectedShuGenerals[0] = generalId;
            }
            Save();
            return true;
        }

        public LootReward AwardVictoryLoot(DifficultyLevel difficulty, int level = 1)
        {
            CombatRules.GetDifficultyMultipliers(difficulty, out _, out _, out float diffLootMult);
            var lvlCfg = CombatRules.GetLevelConfig(level);
            float totalMult = diffLootMult * lvlCfg.resourceLootMult;
            var reward = new LootReward
            {
                wood = Mathf.RoundToInt(280f * totalMult),
                iron = Mathf.RoundToInt(260f * totalMult),
                gold = Mathf.RoundToInt(320f * totalMult)
            };
            State.wood += reward.wood;
            State.iron += reward.iron;
            State.gold += reward.gold;
            State.consecutiveDefeats = 0;
            if (level >= State.maxUnlockedLevel && level < 3)
            {
                State.maxUnlockedLevel = level + 1;
            }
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
