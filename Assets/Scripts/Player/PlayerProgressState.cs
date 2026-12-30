using System;
using System.Collections.Generic;
using ThungLungVanMoc.Systems;
using UnityEngine;

namespace ThungLungVanMoc.Player
{
    public interface IPlayerInteractable
    {
        bool CanInteract(ArenPlayerController player);
        string GetInteractPrompt();
        void Interact(ArenPlayerController player);
    }

    /// <summary>
    /// Luu trang thai tien trinh choi &amp; chi so sinh ton/chien dau xuyen suot cac Scene (Map 1A <-> 1B <-> 1C <-> 1D).
    /// - Khong tu hoi HP thu dong (chi hoi qua HP Orb / RestoreFull / ResetAfterDeath).
    /// - Hai ngan diem doc lap: unspentSkillPoints (+1/level) &amp; unspentTalentPoints (+1/level) -> Lv 30 = 29 + 29.
    /// - 5 Active Skills &amp; 6 Passive Talents (maxRank = 5), Upgrade / Refund / Equip vao 3+3 o (san sang cho Phase 2).
    /// </summary>
    public sealed class PlayerProgressState : MonoBehaviour
    {
        public const int MaxSkillRank = 5;

        public static readonly string[] ActiveSkillIds =
        {
            "skill_piercing_dash",
            "skill_whirlwind",
            "skill_leap_slash",
            "skill_guard",
            "skill_sword_wave"
        };

        public static readonly string[] PassiveTalentIds =
        {
            "talent_strength",
            "talent_precision",
            "talent_agility",
            "talent_serenity",
            "talent_fortitude",
            "talent_bloodblade"
        };

        private static PlayerProgressState _instance;

        public static PlayerProgressState Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject host = new GameObject("[PlayerProgressState]");
                    _instance = host.AddComponent<PlayerProgressState>();
                    DontDestroyOnLoad(host);
                }
                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;

        [Header("Base Survival Stats (NO Passive HP Regen)")]
        [SerializeField] private int baseMaxHP = 100;
        [SerializeField] private int baseAtk = 15;
        [SerializeField, Range(0f, 1f)] private float baseCritChance = 0.06f;

        [Header("Stamina Settings (Shared: Roll/Dash, Sprint, Future Active Skills)")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float rollStaminaCost = 25f;
        [SerializeField] private float sprintStaminaPerSec = 10f;
        [SerializeField] private float staminaRegenDelay = 0.65f;
        [SerializeField] private float staminaRegenPerSec = 42f;
        [SerializeField] private float exhaustRecoverThreshold = 20f;

        [Header("Hard Level Cap & Per-Level Scaling")]
        [SerializeField] private int maxLevel = 30;
        [SerializeField] private int baseAtkPerLevel = 1;
        [SerializeField] private int baseMaxHpPerLevel = 5;
        [SerializeField] private float expBaseRequired = 100f;
        [SerializeField] private float expGrowthFactor = 1.15f;

        [Header("Death & Progression Persistence")]
        [SerializeField, Range(0f, 1f)] private float loseExpPercentOnDeath = 0f;

        [Header("Debug")]
        [SerializeField] private bool enableDebugLogs = false;

        [Header("Passive Modifier Hooks (Computed ONLY from Equipped Talents + Future Gear)")]
        [SerializeField] private float bonusAtkPercent;
        [SerializeField] private float bonusAttackSpeedPercent;
        [SerializeField] private float bonusMoveSpeedPercent;
        [SerializeField] private float bonusCritChance;
        [SerializeField] private float bonusCritDamage;
        [SerializeField] private float bonusMaxStamina;
        [SerializeField] private float bonusStaminaRegenPerSec;
        [SerializeField] private int bonusMaxHp;
        [SerializeField] private float bonusLifestealPercent;
        [SerializeField] private float bonusDropChance;
        [SerializeField] private float bonusHealMultiplier;
        [SerializeField, Range(0f, 0.65f)] private float damageReductionPercent;

        private const float MaxPassiveDamageReduction = 0.65f;

        private int _level = 1;
        private int _currentExp;
        private int _unspentSkillPoints;
        private int _unspentTalentPoints;
        private int _currentHp;
        private float _currentStamina;
        private bool _isExhausted;
        private float _staminaRegenDelayTimer;
        private string _lastCheckpointId = CheckpointManager.VillageCheckpointId;
        private readonly HashSet<string> _unlockedCheckpointIds = new HashSet<string>();
        private readonly HashSet<string> _defeatedBossIds = new HashSet<string>();
        private readonly HashSet<string> _collectedCrystalIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _openedSealGateIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _triggeredStoryFlags = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _skillRanks = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly string[] _equippedActiveSkillIds = { "", "", "" };
        private readonly string[] _equippedPassiveTalentIds = { "", "", "" };

        public bool HasSword { get; private set; }
        public Sprite UnlockedWeaponSprite { get; private set; }
        public Sprite UnlockedSlashFxSprite { get; private set; }
        public string PendingSpawnMarker { get; set; }
        public string PendingCheckpointId { get; set; }
        public string CheckpointSceneName { get; set; }
        public string CheckpointSpawnMarker { get; set; }
        public bool HasPendingSpawnPosition { get; set; }
        public Vector2 PendingSpawnPosition { get; set; }
        public string LastCheckpointId => _lastCheckpointId;
        public IReadOnlyCollection<string> UnlockedCheckpointIds => _unlockedCheckpointIds;
        public IReadOnlyCollection<string> DefeatedBossIds => _defeatedBossIds;
        public IReadOnlyCollection<string> CollectedCrystalIds => _collectedCrystalIds;
        public IReadOnlyCollection<string> OpenedSealGateIds => _openedSealGateIds;
        public IReadOnlyCollection<string> TriggeredStoryFlags => _triggeredStoryFlags;
        public string[] EquippedActiveSkillIds => _equippedActiveSkillIds;
        public string[] EquippedPassiveTalentIds => _equippedPassiveTalentIds;
        public int DefeatedMonsters { get; private set; }

        // Level & Dual Point Pools
        public int Level => _level;
        public int MaxLevel => Mathf.Max(1, maxLevel);
        public bool IsMaxLevel => _level >= MaxLevel;
        public int CurrentExp => IsMaxLevel ? 0 : _currentExp;
        public int ExpToNextLevel => IsMaxLevel ? 0 : GetExpToNextLevel(_level);
        public int UnspentSkillPoints => _unspentSkillPoints;
        public int UnspentTalentPoints => _unspentTalentPoints;

        // HP (NO passive regen; includes equipped Kiên Cường bonus)
        public int MaxHP => Mathf.Max(1, baseMaxHP + (Mathf.Clamp(_level, 1, MaxLevel) - 1) * baseMaxHpPerLevel + Mathf.Max(0, bonusMaxHp));
        public int MaxHp => MaxHP;
        public int CurrentHp => _currentHp;
        public bool IsDead => _currentHp <= 0;

        // Stamina (includes equipped Bình Tâm bonuses)
        public float MaxStamina => Mathf.Max(1f, maxStamina + Mathf.Max(0f, bonusMaxStamina));
        public float CurrentStamina => _currentStamina;
        public float RollStaminaCost => Mathf.Max(0f, rollStaminaCost);
        public float SprintStaminaPerSec => Mathf.Max(0f, sprintStaminaPerSec);
        public float StaminaRegenPerSec => Mathf.Max(0f, staminaRegenPerSec + Mathf.Max(0f, bonusStaminaRegenPerSec));
        public float ExhaustRecoverThreshold => Mathf.Clamp(exhaustRecoverThreshold, 1f, MaxStamina);
        public bool IsExhausted => _isExhausted;

        // Real Combat Stats (Driven by Equipped Passives in SkillCatalog)
        public float TotalBaseAttack => ComputeBaseAttack(baseAtk);
        public float TotalCritChance => GetEffectiveCritChance(baseCritChance);
        public float TotalCritDamageMultiplier => SkillCatalog.BaseCritDamageMultiplier + Mathf.Max(0f, bonusCritDamage);
        public float AttackSpeedMultiplier => Mathf.Max(0.5f, 1f + bonusAttackSpeedPercent);
        public float MoveSpeedMultiplier => Mathf.Max(0.5f, 1f + bonusMoveSpeedPercent);
        public float BonusAtkPercent => bonusAtkPercent;
        public float BonusAttackSpeedPercent => bonusAttackSpeedPercent;
        public float BonusMoveSpeedPercent => bonusMoveSpeedPercent;
        public float BonusCritChance => bonusCritChance;
        public float BonusCritDamage => bonusCritDamage;
        public float BonusLifestealPercent => Mathf.Clamp01(bonusLifestealPercent);
        public float BonusDropChance => Mathf.Max(0f, bonusDropChance);
        public float BonusHealMultiplier => Mathf.Max(-0.9f, bonusHealMultiplier);
        public float DamageReductionPercent => Mathf.Clamp(damageReductionPercent, 0f, MaxPassiveDamageReduction);

        public float GetEffectiveDamageReduction(float temporaryGuardDr)
        {
            float combined = DamageReductionPercent + Mathf.Max(0f, temporaryGuardDr);
            return Mathf.Clamp(combined, 0f, SkillCatalog.MaxCombinedDamageReduction);
        }

        public event Action OnSwordAcquired;
        public event Action OnStatsChanged;
        public event Action OnStaminaDenied;
        public event Action<int> OnLevelUp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticStateOnDomainReload()
        {
            _instance = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _level = Mathf.Clamp(_level, 1, MaxLevel);
            _currentHp = MaxHP;
            _currentStamina = MaxStamina;
            _isExhausted = false;
            _staminaRegenDelayTimer = 0f;

            _unlockedCheckpointIds.Add(CheckpointManager.VillageCheckpointId);
            _lastCheckpointId = CheckpointManager.VillageCheckpointId;

            if (!SaveSystem.SuppressAutoLoadOnAwake)
            {
                SaveSystem.TryLoadInto(this);
            }
            RecalculateTalentModifiers();
        }

        private void Update()
        {
            if (_staminaRegenDelayTimer > 0f)
            {
                _staminaRegenDelayTimer = Mathf.Max(0f, _staminaRegenDelayTimer - Time.deltaTime);
                return;
            }

            if (_currentStamina < MaxStamina)
            {
                _currentStamina = Mathf.Min(MaxStamina, _currentStamina + StaminaRegenPerSec * Time.deltaTime);
                if (_isExhausted && _currentStamina >= ExhaustRecoverThreshold)
                {
                    _isExhausted = false;
                    OnStatsChanged?.Invoke();
                }
            }
        }

        public float ComputeBaseAttack(int overrideBaseAtk)
        {
            int effectiveBase = overrideBaseAtk > 0 ? overrideBaseAtk : baseAtk;
            int resonanceBonus = _triggeredStoryFlags.Contains("ch2_2d_wood_resonance") ? 8 : 0;
            float scaled = effectiveBase + resonanceBonus + (Mathf.Clamp(_level, 1, MaxLevel) - 1) * baseAtkPerLevel;
            return Mathf.Max(1f, scaled * Mathf.Max(0.1f, 1f + bonusAtkPercent));
        }

        public float GetEffectiveCritChance(float weaponBaseCritChance) => Mathf.Clamp01(weaponBaseCritChance + bonusCritChance);

        public int GetExpToNextLevel(int forLevel)
        {
            int clampedLvl = Mathf.Max(1, forLevel);
            return Mathf.Max(1, Mathf.RoundToInt(expBaseRequired * Mathf.Pow(expGrowthFactor, clampedLvl - 1)));
        }

        public void SetPassiveModifiers(float atkPercent, float attackSpeedPercent, float critChance, float dropChance, float healMultiplier, float dmgReductionPercent)
        {
            bonusAtkPercent = atkPercent;
            bonusAttackSpeedPercent = attackSpeedPercent;
            bonusCritChance = critChance;
            bonusDropChance = Mathf.Max(0f, dropChance);
            bonusHealMultiplier = Mathf.Max(-0.9f, healMultiplier);
            damageReductionPercent = Mathf.Clamp(dmgReductionPercent, 0f, MaxPassiveDamageReduction);
            OnStatsChanged?.Invoke();
        }

        #region Dual Skill / Talent Pools & 5-Rank Upgrade / Refund / Equip

        public static bool IsActiveSkillId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < ActiveSkillIds.Length; i++)
                if (ActiveSkillIds[i] == id) return true;
            return false;
        }

        public static bool IsPassiveTalentId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < PassiveTalentIds.Length; i++)
                if (PassiveTalentIds[i] == id) return true;
            return false;
        }

        public int GetSkillRank(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            return _skillRanks.TryGetValue(id, out int r) ? Mathf.Clamp(r, 0, MaxSkillRank) : 0;
        }

        public int GetMatchingPointPool(string id) => IsActiveSkillId(id) ? _unspentSkillPoints : (IsPassiveTalentId(id) ? _unspentTalentPoints : 0);

        public bool CanUpgradeSkill(string id) => (IsActiveSkillId(id) || IsPassiveTalentId(id)) && GetSkillRank(id) < MaxSkillRank && GetMatchingPointPool(id) >= 1;

        public bool CanRefundSkill(string id) => (IsActiveSkillId(id) || IsPassiveTalentId(id)) && GetSkillRank(id) >= 1;

        public bool UpgradeSkill(string id)
        {
            if (!CanUpgradeSkill(id)) return false;
            int nextRank = GetSkillRank(id) + 1;
            _skillRanks[id] = nextRank;
            if (IsActiveSkillId(id)) _unspentSkillPoints--;
            else _unspentTalentPoints--;

            RecalculateTalentModifiers();
            OnStatsChanged?.Invoke();
            return true;
        }

        public bool RefundSkill(string id)
        {
            if (!CanRefundSkill(id)) return false;
            int nextRank = GetSkillRank(id) - 1;
            _skillRanks[id] = nextRank;
            if (IsActiveSkillId(id)) _unspentSkillPoints++;
            else _unspentTalentPoints++;

            // Automatically unequip if rank drops to 0
            if (nextRank <= 0)
            {
                string[] arr = IsActiveSkillId(id) ? _equippedActiveSkillIds : _equippedPassiveTalentIds;
                for (int i = 0; i < arr.Length; i++)
                    if (arr[i] == id) arr[i] = string.Empty;
            }

            RecalculateTalentModifiers();
            OnStatsChanged?.Invoke();
            return true;
        }

        public int GetEquippedSlotIndex(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            string[] arr = IsActiveSkillId(id) ? _equippedActiveSkillIds : _equippedPassiveTalentIds;
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] == id) return i;
            return -1;
        }

        public bool EquipSkillToSlot(string id, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 3) return false;
            if (GetSkillRank(id) < 1) return false;
            bool isActive = IsActiveSkillId(id);
            if (!isActive && !IsPassiveTalentId(id)) return false;

            string[] arr = isActive ? _equippedActiveSkillIds : _equippedPassiveTalentIds;
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] == id) arr[i] = string.Empty;
            arr[slotIndex] = id;

            RecalculateTalentModifiers();
            OnStatsChanged?.Invoke();
            return true;
        }

        public void UnequipSkillSlot(bool isActive, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 3) return;
            string[] arr = isActive ? _equippedActiveSkillIds : _equippedPassiveTalentIds;
            if (string.IsNullOrEmpty(arr[slotIndex])) return;
            arr[slotIndex] = string.Empty;

            RecalculateTalentModifiers();
            OnStatsChanged?.Invoke();
        }

        public int GetEquippedPassiveRank(string talentId)
        {
            if (!IsPassiveTalentId(talentId)) return 0;
            for (int i = 0; i < _equippedPassiveTalentIds.Length; i++)
            {
                if (_equippedPassiveTalentIds[i] == talentId)
                    return GetSkillRank(talentId);
            }
            return 0;
        }

        public bool IsTalentEquipped(string talentId) => GetEquippedPassiveRank(talentId) > 0;

        public void RecalculateTalentModifiers()
        {
            // STRICT RULE: ONLY currently equipped passive talents (equippedPassiveTalentIds[0..2]) apply bonuses!
            float atkPct = 0f;
            float critAdd = 0f;
            float critDmgAdd = 0f;
            float aspdPct = 0f;
            float movePct = 0f;
            float stamMaxAdd = 0f;
            float stamRegenAdd = 0f;
            int hpMaxAdd = 0;
            float dmgRed = 0f;
            float lifesteal = 0f;
            float dropAdd = 0f;

            for (int i = 0; i < _equippedPassiveTalentIds.Length; i++)
            {
                string id = _equippedPassiveTalentIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                int r = GetSkillRank(id);
                if (r <= 0) continue;

                SkillCatalog.PassiveTalentSpec spec = SkillCatalog.GetPassiveSpec(id, r);
                atkPct += spec.atkPercent;
                critAdd += spec.critChanceAdd;
                critDmgAdd += spec.critDamageAdd;
                aspdPct += spec.attackSpeedPercent;
                movePct += spec.moveSpeedPercent;
                stamMaxAdd += spec.maxStaminaAdd;
                stamRegenAdd += spec.staminaRegenAdd;
                hpMaxAdd += spec.maxHpAdd;
                dmgRed += spec.damageReductionAdd;
                lifesteal += spec.lifestealPercent;
                dropAdd += spec.hpOrbDropAdd;
            }

            bonusAtkPercent = atkPct;
            bonusCritChance = critAdd;
            bonusCritDamage = critDmgAdd;
            bonusAttackSpeedPercent = aspdPct;
            bonusMoveSpeedPercent = movePct;
            bonusMaxStamina = stamMaxAdd;
            bonusStaminaRegenPerSec = stamRegenAdd;
            bonusMaxHp = hpMaxAdd;
            damageReductionPercent = Mathf.Clamp(dmgRed, 0f, MaxPassiveDamageReduction);
            bonusLifestealPercent = Mathf.Clamp01(lifesteal);
            bonusDropChance = Mathf.Max(0f, dropAdd);
            bonusHealMultiplier = 0f;

            // Clamp current HP & Stamina safely when Max shrinks (NO free heal / stamina exploit on toggle!)
            if (_currentHp > MaxHP) _currentHp = MaxHP;
            if (_currentStamina > MaxStamina) _currentStamina = MaxStamina;
        }

        /// <summary>
        /// Applies Huyết Kiếm lifesteal ONLY on real enemy damage (never training dummies, dead player, or full HP).
        /// Returns actual HP restored (> 0 triggers crimson lifesteal spark VFX).
        /// </summary>
        public int ApplyBloodbladeLifesteal(int damageDealtToRealEnemy)
        {
            if (IsDead || damageDealtToRealEnemy <= 0 || bonusLifestealPercent <= 0.0001f) return 0;
            if (_currentHp >= MaxHP) return 0;

            int healAmt = Mathf.Max(1, Mathf.RoundToInt(damageDealtToRealEnemy * bonusLifestealPercent));
            int before = _currentHp;
            _currentHp = Mathf.Min(MaxHP, _currentHp + healAmt);
            int actual = _currentHp - before;
            if (actual > 0) OnStatsChanged?.Invoke();
            return actual;
        }

        #endregion

        public void AcquireAncientSword(Sprite weaponSprite, Sprite slashFxSprite = null)
        {
            bool changed = !HasSword;
            HasSword = true;
            if (weaponSprite != null) UnlockedWeaponSprite = weaponSprite;
            if (slashFxSprite != null) UnlockedSlashFxSprite = slashFxSprite;

            if (changed && enableDebugLogs)
            {
                Debug.Log("[PlayerProgressState] Aren da nhan duoc Kiem Co! Mo khoa chien dau & model cam kiem.");
            }
            OnSwordAcquired?.Invoke();
            GameSaveSystem.SaveCurrentProgress();
        }

        public void ResetForNewGame()
        {
            baseMaxHP = 100;
            HasPendingSpawnPosition = false;
            PendingSpawnPosition = Vector2.zero;
            ResetForFreshSave();
        }

        public void RestoreFromSave(bool hasSword, int currentHp, int maxHp, int defeatedMonsters, Vector2 pos, bool hasPos)
        {
            HasSword = hasSword;
            RecalculateTalentModifiers();
            _currentHp = Mathf.Clamp(currentHp, 1, MaxHP);
            DefeatedMonsters = Mathf.Max(0, defeatedMonsters);
            PendingSpawnMarker = null;
            PendingCheckpointId = null;
            HasPendingSpawnPosition = hasPos;
            PendingSpawnPosition = pos;
            OnStatsChanged?.Invoke();
            if (HasSword) OnSwordAcquired?.Invoke();
        }

        public bool IsCheckpointUnlocked(string checkpointId) => !string.IsNullOrEmpty(checkpointId) && _unlockedCheckpointIds.Contains(checkpointId);

        public bool UnlockCheckpoint(string checkpointId, bool setAsLast = true)
        {
            if (string.IsNullOrEmpty(checkpointId)) return false;
            bool added = _unlockedCheckpointIds.Add(checkpointId);
            if (setAsLast) _lastCheckpointId = checkpointId;
            CheckpointDefinition def = CheckpointManager.GetDefinition(checkpointId);
            if (setAsLast && def != null)
            {
                CheckpointSceneName = def.sceneName;
                CheckpointSpawnMarker = def.spawnMarkerName;
            }
            OnStatsChanged?.Invoke();
            return added;
        }

        public void SetLastCheckpoint(string checkpointId)
        {
            if (string.IsNullOrEmpty(checkpointId)) return;
            _unlockedCheckpointIds.Add(checkpointId);
            _lastCheckpointId = checkpointId;
            CheckpointDefinition def = CheckpointManager.GetDefinition(checkpointId);
            if (def != null)
            {
                CheckpointSceneName = def.sceneName;
                CheckpointSpawnMarker = def.spawnMarkerName;
            }
            OnStatsChanged?.Invoke();
        }

        public bool IsBossDefeated(string bossId) => !string.IsNullOrEmpty(bossId) && _defeatedBossIds.Contains(bossId);

        public bool HasCollectedCrystal(string crystalId) => !string.IsNullOrEmpty(crystalId) && _collectedCrystalIds.Contains(crystalId);

        public bool MarkCrystalCollected(string crystalId)
        {
            if (string.IsNullOrEmpty(crystalId)) return false;
            if (_collectedCrystalIds.Add(crystalId))
            {
                OnStatsChanged?.Invoke();
                return true;
            }
            return false;
        }

        public int CountCollectedCrystals(string idPrefix = null)
        {
            if (string.IsNullOrEmpty(idPrefix)) return _collectedCrystalIds.Count;
            int count = 0;
            foreach (string id in _collectedCrystalIds)
            {
                if (!string.IsNullOrEmpty(id) && id.StartsWith(idPrefix, StringComparison.OrdinalIgnoreCase))
                    count++;
            }
            return count;
        }

        public bool IsSealGateOpened(string gateId) => !string.IsNullOrEmpty(gateId) && _openedSealGateIds.Contains(gateId);

        public bool MarkSealGateOpened(string gateId)
        {
            if (string.IsNullOrEmpty(gateId)) return false;
            if (_openedSealGateIds.Add(gateId))
            {
                OnStatsChanged?.Invoke();
                return true;
            }
            return false;
        }

        public bool HasStoryFlag(string flagId) => !string.IsNullOrEmpty(flagId) && _triggeredStoryFlags.Contains(flagId);

        public bool MarkStoryFlag(string flagId)
        {
            if (string.IsNullOrEmpty(flagId)) return false;
            if (_triggeredStoryFlags.Add(flagId))
            {
                OnStatsChanged?.Invoke();
                return true;
            }
            return false;
        }

        public void MarkBossDefeated(string bossId)
        {
            if (string.IsNullOrEmpty(bossId)) return;
            if (_defeatedBossIds.Add(bossId))
            {
                if (enableDebugLogs) Debug.Log($"[PlayerProgressState] Da ha guc Boss: {bossId}");
                OnStatsChanged?.Invoke();
            }
        }

        public GameSaveData ExportSaveData()
        {
            List<SkillRankSaveEntry> ranks = new List<SkillRankSaveEntry>(_skillRanks.Count);
            foreach (var kv in _skillRanks)
            {
                if (kv.Value > 0) ranks.Add(new SkillRankSaveEntry(kv.Key, kv.Value));
            }

            return new GameSaveData
            {
                version = 3,
                slotIndex = SaveSystem.ActiveSlotIndex,
                hasSword = HasSword,
                level = _level,
                currentExp = IsMaxLevel ? 0 : _currentExp,
                unspentSkillPoints = _unspentSkillPoints,
                unspentTalentPoints = _unspentTalentPoints,
                currentHP = _currentHp,
                defeatedMonsters = DefeatedMonsters,
                lastCheckpointId = string.IsNullOrEmpty(_lastCheckpointId) ? CheckpointManager.VillageCheckpointId : _lastCheckpointId,
                unlockedCheckpointIds = new List<string>(_unlockedCheckpointIds),
                defeatedBossIds = new List<string>(_defeatedBossIds),
                collectedCrystalIds = new List<string>(_collectedCrystalIds),
                openedSealGateIds = new List<string>(_openedSealGateIds),
                triggeredStoryFlags = new List<string>(_triggeredStoryFlags),
                skillRanks = ranks,
                equippedActiveSkillIds = new List<string>(_equippedActiveSkillIds),
                equippedPassiveTalentIds = new List<string>(_equippedPassiveTalentIds),
                equippedPassiveSkillIds = new List<string>(_equippedPassiveTalentIds)
            };
        }

        public void ApplyLoadedSaveData(GameSaveData data)
        {
            if (data == null) return;

            HasSword = data.hasSword;
            _level = Mathf.Clamp(data.level, 1, MaxLevel);
            _currentExp = IsMaxLevel ? 0 : Mathf.Max(0, data.currentExp);
            _unspentSkillPoints = Mathf.Max(0, data.unspentSkillPoints);
            DefeatedMonsters = Mathf.Max(0, data.defeatedMonsters);

            _skillRanks.Clear();
            int spentTalent = 0;
            if (data.skillRanks != null)
            {
                for (int i = 0; i < data.skillRanks.Count; i++)
                {
                    var e = data.skillRanks[i];
                    if (e == null || string.IsNullOrEmpty(e.skillId)) continue;
                    int r = Mathf.Clamp(e.rank, 0, MaxSkillRank);
                    if (r <= 0) continue;
                    _skillRanks[e.skillId] = r;
                    if (IsPassiveTalentId(e.skillId)) spentTalent += r;
                }
            }

            // Backward compatibility with v1 saves that only had unspentSkillPoints
            _unspentTalentPoints = data.version < 2
                ? Mathf.Max(0, (_level - 1) - spentTalent)
                : Mathf.Max(0, data.unspentTalentPoints);

            for (int i = 0; i < 3; i++)
            {
                string actId = (data.equippedActiveSkillIds != null && i < data.equippedActiveSkillIds.Count) ? data.equippedActiveSkillIds[i] : string.Empty;
                _equippedActiveSkillIds[i] = (!string.IsNullOrEmpty(actId) && GetSkillRank(actId) >= 1) ? actId : string.Empty;

                var pasSrc = (data.equippedPassiveTalentIds != null && data.equippedPassiveTalentIds.Count > 0)
                    ? data.equippedPassiveTalentIds
                    : data.equippedPassiveSkillIds;
                string pasId = (pasSrc != null && i < pasSrc.Count) ? pasSrc[i] : string.Empty;
                _equippedPassiveTalentIds[i] = (!string.IsNullOrEmpty(pasId) && GetSkillRank(pasId) >= 1) ? pasId : string.Empty;
            }

            RecalculateTalentModifiers();

            _currentHp = data.currentHP > 0 ? Mathf.Clamp(data.currentHP, 1, MaxHP) : MaxHP;
            _currentStamina = MaxStamina;
            _isExhausted = false;
            _staminaRegenDelayTimer = 0f;

            _unlockedCheckpointIds.Clear();
            _unlockedCheckpointIds.Add(CheckpointManager.VillageCheckpointId);
            if (data.unlockedCheckpointIds != null)
            {
                for (int i = 0; i < data.unlockedCheckpointIds.Count; i++)
                    if (!string.IsNullOrEmpty(data.unlockedCheckpointIds[i]))
                        _unlockedCheckpointIds.Add(data.unlockedCheckpointIds[i]);
            }

            _defeatedBossIds.Clear();
            if (data.defeatedBossIds != null)
            {
                for (int i = 0; i < data.defeatedBossIds.Count; i++)
                    if (!string.IsNullOrEmpty(data.defeatedBossIds[i]))
                        _defeatedBossIds.Add(data.defeatedBossIds[i]);
            }

            _collectedCrystalIds.Clear();
            if (data.collectedCrystalIds != null)
            {
                for (int i = 0; i < data.collectedCrystalIds.Count; i++)
                    if (!string.IsNullOrEmpty(data.collectedCrystalIds[i]))
                        _collectedCrystalIds.Add(data.collectedCrystalIds[i]);
            }

            _openedSealGateIds.Clear();
            if (data.openedSealGateIds != null)
            {
                for (int i = 0; i < data.openedSealGateIds.Count; i++)
                    if (!string.IsNullOrEmpty(data.openedSealGateIds[i]))
                        _openedSealGateIds.Add(data.openedSealGateIds[i]);
            }

            _triggeredStoryFlags.Clear();
            if (data.triggeredStoryFlags != null)
            {
                for (int i = 0; i < data.triggeredStoryFlags.Count; i++)
                    if (!string.IsNullOrEmpty(data.triggeredStoryFlags[i]))
                        _triggeredStoryFlags.Add(data.triggeredStoryFlags[i]);
            }

            _lastCheckpointId = !string.IsNullOrEmpty(data.lastCheckpointId) && _unlockedCheckpointIds.Contains(data.lastCheckpointId)
                ? data.lastCheckpointId
                : CheckpointManager.VillageCheckpointId;

            CheckpointDefinition def = CheckpointManager.GetDefinition(_lastCheckpointId);
            if (def != null)
            {
                CheckpointSceneName = def.sceneName;
                CheckpointSpawnMarker = def.spawnMarkerName;
            }

            if (data.acceptedQuests != null && data.acceptedQuests.Count > 0)
            {
                QuestSystem.Instance.LoadQuests(data.acceptedQuests);
            }
            else if (QuestSystem.HasInstance)
            {
                QuestSystem.Instance.ClearAllQuests();
            }

            OnStatsChanged?.Invoke();
            if (HasSword) OnSwordAcquired?.Invoke();
        }

        public void ResetForFreshSave()
        {
            HasSword = false;
            UnlockedWeaponSprite = null;
            UnlockedSlashFxSprite = null;
            _level = 1;
            _currentExp = 0;
            _unspentSkillPoints = 0;
            _unspentTalentPoints = 0;
            _skillRanks.Clear();
            for (int i = 0; i < 3; i++)
            {
                _equippedActiveSkillIds[i] = string.Empty;
                _equippedPassiveTalentIds[i] = string.Empty;
            }
            RecalculateTalentModifiers();
            _currentHp = MaxHP;
            _currentStamina = MaxStamina;
            _isExhausted = false;
            _staminaRegenDelayTimer = 0f;
            DefeatedMonsters = 0;
            _unlockedCheckpointIds.Clear();
            _unlockedCheckpointIds.Add(CheckpointManager.VillageCheckpointId);
            _defeatedBossIds.Clear();
            _collectedCrystalIds.Clear();
            _openedSealGateIds.Clear();
            _triggeredStoryFlags.Clear();
            _lastCheckpointId = CheckpointManager.VillageCheckpointId;
            CheckpointSceneName = "Map1A_MocKhe";
            CheckpointSpawnMarker = "Spawn_Checkpoint_Map1A";
            PendingSpawnMarker = null;
            PendingCheckpointId = null;
            if (QuestSystem.HasInstance) QuestSystem.Instance.ClearAllQuests();
            OnStatsChanged?.Invoke();
            OnSwordAcquired?.Invoke();
        }

        public bool TryConsumeStamina(float amount)
        {
            if (amount <= 0f) return true;
            if (_isExhausted || _currentStamina < amount)
            {
                OnStaminaDenied?.Invoke();
                return false;
            }

            _currentStamina = Mathf.Max(0f, _currentStamina - amount);
            _staminaRegenDelayTimer = staminaRegenDelay;

            if (_currentStamina <= 0.001f)
            {
                _currentStamina = 0f;
                _isExhausted = true;
                OnStatsChanged?.Invoke();
            }
            return true;
        }

        public bool ConsumeStaminaContinuous(float amount)
        {
            if (amount <= 0f) return !_isExhausted;
            if (_isExhausted || _currentStamina <= 0.001f)
            {
                if (!_isExhausted)
                {
                    _currentStamina = 0f;
                    _isExhausted = true;
                    OnStatsChanged?.Invoke();
                }
                OnStaminaDenied?.Invoke();
                return false;
            }

            _currentStamina = Mathf.Max(0f, _currentStamina - amount);
            _staminaRegenDelayTimer = staminaRegenDelay;
            if (_currentStamina <= 0.001f)
            {
                _currentStamina = 0f;
                _isExhausted = true;
                OnStaminaDenied?.Invoke();
                OnStatsChanged?.Invoke();
                return false;
            }
            return true;
        }

        public void NotifyStaminaDenied() => OnStaminaDenied?.Invoke();

        public void AddExp(int amount)
        {
            if (amount <= 0) return;
            if (IsMaxLevel)
            {
                _currentExp = 0;
                return;
            }

            _currentExp += amount;
            while (!IsMaxLevel)
            {
                int needed = GetExpToNextLevel(_level);
                if (_currentExp < needed) break;

                _currentExp -= needed;
                _level++;
                _unspentSkillPoints++;
                _unspentTalentPoints++;
                _currentHp = Mathf.Min(MaxHP, _currentHp + baseMaxHpPerLevel);
                if (enableDebugLogs)
                    Debug.Log($"[PlayerProgressState] Len cap Lv {_level}! (+{baseMaxHpPerLevel} MaxHP, +{baseAtkPerLevel} ATK, +1 SkillPt, +1 TalentPt)");
                OnLevelUp?.Invoke(_level);
            }

            if (IsMaxLevel) _currentExp = 0;
            OnStatsChanged?.Invoke();
        }

        public void ApplyDamage(int amount)
        {
            if (amount <= 0) return;
            _currentHp = Mathf.Max(0, _currentHp - amount);
            OnStatsChanged?.Invoke();
        }

        public void Heal(int amount)
        {
            if (amount <= 0) return;
            int prev = _currentHp;
            _currentHp = Mathf.Min(MaxHP, _currentHp + amount);
            if (_currentHp != prev) OnStatsChanged?.Invoke();
        }

        public void RestoreFull()
        {
            _currentHp = MaxHP;
            _currentStamina = MaxStamina;
            _isExhausted = false;
            _staminaRegenDelayTimer = 0f;
            OnStatsChanged?.Invoke();
        }

        public void HealFull() => RestoreFull();

        public void ResetAfterDeath()
        {
            if (loseExpPercentOnDeath > 0f && !IsMaxLevel)
                _currentExp = Mathf.Max(0, Mathf.RoundToInt(_currentExp * (1f - Mathf.Clamp01(loseExpPercentOnDeath))));
            RestoreFull();
        }

        public void RegisterMonsterDefeated()
        {
            DefeatedMonsters++;
            OnStatsChanged?.Invoke();
        }
    }
}
