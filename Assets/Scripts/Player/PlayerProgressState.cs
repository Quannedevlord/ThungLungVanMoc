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
    /// - Khong tu hoi HP thu dong (chi hoi qua HP Orb / Binh Mau / RestoreFull / ResetAfterDeath).
    /// - Hai ngan diem doc lap: unspentSkillPoints (+1/level) &amp; unspentTalentPoints (+1/level) -> Lv 50 cap (5 chuong).
    /// - Quan ly Vang, Tui Do, Trang Bi (Bo Giap + PK1 + PK2), Kiem Co (+0..+10), Buff Thuoc/Thuc An, va Quick-Slot Thuoc.
    /// </summary>
    public sealed class PlayerProgressState : MonoBehaviour
    {
        public const int MaxSkillRank = 5;
        public const int MaxAncientSwordLevel = 10;
        public const int MaxPotionPouchTier = 5;
        public const int MaxUnlockedPotionPouchTierCh1 = 2;
        public const int MaxUnlockedPotionPouchTierCh2 = 3;
        public const int FixedFoodCarryCap = 5;
        public const int DefaultMaxLevel = 50;

        private static readonly int[] AncientSwordAtkTable = { 0, 8, 18, 28, 39, 51, 64, 78, 93, 109, 126 };

        // [tier] => { con_hp_potion_1, con_stamina_potion_1, con_atk_tonic, con_ward_tonic }
        private static readonly int[,] PotionCapTable =
        {
            { 3, 3, 2, 2 }, // Tier 0 (Default)
            { 4, 4, 3, 3 }, // Tier 1 (Ch.1 Early)
            { 5, 5, 3, 3 }, // Tier 2 (Ch.1 Late)
            { 6, 6, 4, 4 }, // Tier 3 (Ch.2)
            { 7, 7, 5, 5 }, // Tier 4 (Ch.3-4)
            { 8, 8, 6, 6 }  // Tier 5 (Ch.5)
        };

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
        [SerializeField] private int maxLevel = DefaultMaxLevel;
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
        private readonly HashSet<string> _openedChestIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _defeatedMiniBossIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _discoveredLoreIds = new HashSet<string>(StringComparer.Ordinal);
        private bool _villageWellSecretClaimed;
        private readonly HashSet<string> _collectedCrystalIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _openedSealGateIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _triggeredStoryFlags = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _skillRanks = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly string[] _equippedActiveSkillIds = { "", "", "" };
        private readonly string[] _equippedPassiveTalentIds = { "", "", "" };

        // Economy, Inventory, Equipment, Ancient Sword & Buffs (Phase 1)
        private int _gold;
        private int _ancientSwordLevel;
        private int _potionPouchTier;
        private float _totalPlaySeconds;
        private bool _bossMap1DCoreGranted;
        private bool _bossMap1DShardGranted;
        private bool _starterItemsGranted;
        private readonly List<ItemStackSave> _inventory = new List<ItemStackSave>();
        private string _equippedArmorSetId = string.Empty;
        private string _equippedAccessory1Id = string.Empty;
        private string _equippedAccessory2Id = string.Empty;
        private string _quickSlotItemId = string.Empty;
        private ActiveBuffState _activePotionBuff;
        private ActiveBuffState _activeFoodBuff;
        private readonly Dictionary<string, float> _consumableCooldowns = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> _consumableMaxCooldowns = new Dictionary<string, float>(StringComparer.Ordinal);

        // Derived flat gear & buff contributions (reset every RecalculateTalentModifiers — zero drift!)
        private int _gearMaxHp;
        private float _gearMaxStamina;
        private float _gearStaminaRegen;
        private int _gearAtk;
        private bool _gearPoisonImmune;
        private bool _gearFireImmune;
        private float _buffStaminaRegenPct;
        private float _buffGoldGainPct;
        private float _baseStaminaRegenRuntime;
        private bool _initializedRuntime;

        public string PendingCatchupLootToast { get; set; }

        public bool HasSword { get; private set; }
        public bool Map1BCleared { get; private set; }
        public bool Map1CMiraDiaryFound { get; private set; }
        private readonly bool[] _map1cSealsBroken = new bool[4];
        public bool Map1CAllSealsBroken { get; private set; }
        public bool Map1CNorthGateCutscenePlayed { get; private set; }
        public bool Chapter1Cleared { get; private set; }
        public bool BossMap1DDefeated => IsBossDefeated("boss_guardian_map1d") || Chapter1Cleared;
        public int Map1CBrokenSealCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < 4; i++) if (_map1cSealsBroken[i]) c++;
                return c;
            }
        }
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
        public IReadOnlyCollection<string> OpenedChestIds => _openedChestIds;
        public IReadOnlyCollection<string> DefeatedMiniBossIds => _defeatedMiniBossIds;
        public IReadOnlyCollection<string> DiscoveredLoreIds => _discoveredLoreIds;
        public bool VillageWellSecretClaimed => _villageWellSecretClaimed;
        public int OpenedChestCount => _openedChestIds.Count;
        public int DefeatedMiniBossCount => _defeatedMiniBossIds.Count;
        public int DiscoveredLoreCount => _discoveredLoreIds.Count;
        public IReadOnlyCollection<string> CollectedCrystalIds => _collectedCrystalIds;
        public IReadOnlyCollection<string> OpenedSealGateIds => _openedSealGateIds;
        public IReadOnlyCollection<string> TriggeredStoryFlags => _triggeredStoryFlags;
        public string[] EquippedActiveSkillIds => _equippedActiveSkillIds;
        public string[] EquippedPassiveTalentIds => _equippedPassiveTalentIds;
        public int DefeatedMonsters { get; private set; }

        // Economy & Gear Readouts
        public int Gold => _gold;
        public int AncientSwordLevel => Mathf.Clamp(_ancientSwordLevel, 0, MaxAncientSwordLevel);
        public int AncientSwordBonusAtk => GetAncientSwordBonusAtk(_ancientSwordLevel);
        public int PotionPouchTier => Mathf.Clamp(_potionPouchTier, 0, MaxPotionPouchTier);
        public float TotalPlaySeconds => Mathf.Max(0f, _totalPlaySeconds);
        public IReadOnlyList<ItemStackSave> InventoryItems => _inventory;
        public string EquippedArmorSetId => _equippedArmorSetId;
        public string EquippedAccessory1Id => _equippedAccessory1Id;
        public string EquippedAccessory2Id => _equippedAccessory2Id;
        public string QuickSlotItemId => _quickSlotItemId;
        public ActiveBuffState ActivePotionBuff => _activePotionBuff;
        public ActiveBuffState ActiveFoodBuff => _activeFoodBuff;
        public float BonusGoldGainPercent => Mathf.Max(0f, _buffGoldGainPct);
        public bool HasPoisonImmunity => _gearPoisonImmune || (_activePotionBuff.IsActive && _activePotionBuff.immunePoison);
        public bool HasFireImmunity => _gearFireImmune || (_activePotionBuff.IsActive && _activePotionBuff.immuneFire);
        public bool BossMap1DCoreGranted => _bossMap1DCoreGranted;
        public bool BossMap1DShardGranted => _bossMap1DShardGranted;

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

        // Stamina (includes equipped Bình Tâm bonuses + gear + Trà Mộc Khê regen multiplier)
        public float MaxStamina => Mathf.Max(1f, maxStamina + Mathf.Max(0f, bonusMaxStamina) + Mathf.Max(0f, _gearMaxStamina));
        public float CurrentStamina => _currentStamina;
        public float RollStaminaCost => Mathf.Max(0f, rollStaminaCost);
        public float SprintStaminaPerSec => Mathf.Max(0f, sprintStaminaPerSec);
        public float StaminaRegenPerSec => Mathf.Max(0f, (staminaRegenPerSec + Mathf.Max(0f, bonusStaminaRegenPerSec) + Mathf.Max(0f, _gearStaminaRegen)) * (1f + Mathf.Max(0f, _buffStaminaRegenPct)));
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
        public event Action OnInventoryChanged;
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

            if (!SaveSystem.SuppressAutoLoadOnAwake && SaveSystem.HasAnySave())
            {
                SaveSystem.TryLoadInto(this);
            }
            else
            {
                GrantStarterPackIfNeeded();
            }
            RecalculateTalentModifiers();
            _currentHp = Mathf.Clamp(_currentHp > 0 ? _currentHp : MaxHP, 1, MaxHP);
            _currentStamina = Mathf.Clamp(_currentStamina > 0f ? _currentStamina : MaxStamina, 0f, MaxStamina);
            _initializedRuntime = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt > 0f && Time.timeScale > 0.001f && GameSaveSystem.IsGameplayScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
            {
                _totalPlaySeconds += dt;
            }

            // Tick consumable cooldowns (pauses cleanly when Time.timeScale == 0f)
            if (_consumableCooldowns.Count > 0 && dt > 0f)
            {
                List<string> expired = null;
                List<string> keys = new List<string>(_consumableCooldowns.Keys);
                for (int i = 0; i < keys.Count; i++)
                {
                    string k = keys[i];
                    float next = _consumableCooldowns[k] - dt;
                    if (next <= 0f)
                    {
                        if (expired == null) expired = new List<string>();
                        expired.Add(k);
                    }
                    else
                    {
                        _consumableCooldowns[k] = next;
                    }
                }
                if (expired != null)
                {
                    for (int i = 0; i < expired.Count; i++)
                        _consumableCooldowns.Remove(expired[i]);
                }
            }

            // Tick independent Potion Buff & Food Buff slots
            bool buffChanged = false;
            if (_activePotionBuff.IsActive && dt > 0f)
            {
                _activePotionBuff.remaining -= dt;
                if (_activePotionBuff.remaining <= 0f)
                {
                    _activePotionBuff.Clear();
                    buffChanged = true;
                }
            }
            if (_activeFoodBuff.IsActive && dt > 0f)
            {
                _activeFoodBuff.remaining -= dt;
                if (_activeFoodBuff.remaining <= 0f)
                {
                    _activeFoodBuff.Clear();
                    buffChanged = true;
                }
            }
            if (buffChanged)
            {
                RecalculateTalentModifiers();
                OnStatsChanged?.Invoke();
            }

            if (_staminaRegenDelayTimer > 0f)
            {
                _staminaRegenDelayTimer = Mathf.Max(0f, _staminaRegenDelayTimer - dt);
                return;
            }

            if (_currentStamina < MaxStamina)
            {
                _currentStamina = Mathf.Min(MaxStamina, _currentStamina + StaminaRegenPerSec * dt);
                if (_isExhausted && _currentStamina >= ExhaustRecoverThreshold)
                {
                    _isExhausted = false;
                    OnStatsChanged?.Invoke();
                }
            }
        }

        public static int GetAncientSwordBonusAtk(int swordLevel)
        {
            int idx = Mathf.Clamp(swordLevel, 0, MaxAncientSwordLevel);
            if (idx < AncientSwordAtkTable.Length) return AncientSwordAtkTable[idx];
            return AncientSwordAtkTable[AncientSwordAtkTable.Length - 1];
        }

        public float ComputeBaseAttack(int overrideBaseAtk)
        {
            int effectiveBase = overrideBaseAtk > 0 ? overrideBaseAtk : baseAtk;
            int resonanceBonus = _triggeredStoryFlags.Contains("ch2_2d_wood_resonance") ? 8 : 0;
            float scaled = effectiveBase + resonanceBonus + (Mathf.Clamp(_level, 1, MaxLevel) - 1) * baseAtkPerLevel
                           + GetAncientSwordBonusAtk(_ancientSwordLevel) + _gearAtk;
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

        public int GetSingleRankRefundCost()
        {
            if (_level <= 10) return 15;
            if (_level <= 20) return 20;
            if (_level <= 35) return 25;
            return 30;
        }

        public bool TryRefundSingleSkillRank(string skillId, out string errorMsg)
        {
            errorMsg = string.Empty;
            if (!CanRefundSkill(skillId))
            {
                errorMsg = "Kỹ năng đang ở cấp 0.";
                return false;
            }

            int cost = GetSingleRankRefundCost();
            if (_gold < cost)
            {
                errorMsg = $"Cần {cost} Vàng để hoàn tác 1 bậc";
                return false;
            }

            _gold -= cost;
            int nextRank = GetSkillRank(skillId) - 1;
            _skillRanks[skillId] = nextRank;
            if (IsActiveSkillId(skillId)) _unspentSkillPoints++;
            else _unspentTalentPoints++;

            // Auto-unequip ONLY when rank drops to 0
            if (nextRank <= 0)
            {
                string[] arr = IsActiveSkillId(skillId) ? _equippedActiveSkillIds : _equippedPassiveTalentIds;
                for (int i = 0; i < arr.Length; i++)
                    if (arr[i] == skillId) arr[i] = string.Empty;
            }

            RecalculateTalentModifiers();
            OnInventoryChanged?.Invoke();
            OnStatsChanged?.Invoke();
            if (SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
                SaveSystem.Save(this);
            return true;
        }

        public bool RefundSkill(string id)
        {
            return TryRefundSingleSkillRank(id, out _);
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
            // Pure deterministic recomputation from scratch (zero compounding drift!):
            // Final = Base(Level, Talents) + AncientSword(level) + ArmorSet + Acc1 + Acc2 + ActivePotionBuff + ActiveFoodBuff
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

            // Reset & accumulate flat/pct Equipment bonuses cleanly
            _gearMaxHp = 0;
            _gearMaxStamina = 0f;
            _gearStaminaRegen = 0f;
            _gearAtk = 0;
            _gearPoisonImmune = false;
            _gearFireImmune = false;
            _buffStaminaRegenPct = 0f;
            _buffGoldGainPct = 0f;

            ApplyEquippedItemModifiers(_equippedArmorSetId, ref atkPct, ref critAdd, ref critDmgAdd, ref aspdPct, ref dmgRed);
            ApplyEquippedItemModifiers(_equippedAccessory1Id, ref atkPct, ref critAdd, ref critDmgAdd, ref aspdPct, ref dmgRed);
            ApplyEquippedItemModifiers(_equippedAccessory2Id, ref atkPct, ref critAdd, ref critDmgAdd, ref aspdPct, ref dmgRed);

            // Apply active independent Potion Buff
            if (_activePotionBuff.IsActive)
            {
                atkPct += _activePotionBuff.atkPct;
                critAdd += _activePotionBuff.critRatePct;
                dmgRed += _activePotionBuff.drPct;
            }

            // Apply active independent Food Buff
            if (_activeFoodBuff.IsActive)
            {
                _buffStaminaRegenPct += _activeFoodBuff.staminaRegenPct;
                _buffGoldGainPct += _activeFoodBuff.goldGainPct;
            }

            bonusAtkPercent = atkPct;
            bonusCritChance = critAdd;
            bonusCritDamage = critDmgAdd;
            bonusAttackSpeedPercent = aspdPct;
            bonusMoveSpeedPercent = movePct;
            bonusMaxStamina = stamMaxAdd;
            bonusStaminaRegenPerSec = stamRegenAdd;
            bonusMaxHp = hpMaxAdd + _gearMaxHp;
            damageReductionPercent = Mathf.Clamp(dmgRed, 0f, MaxPassiveDamageReduction);
            bonusLifestealPercent = Mathf.Clamp01(lifesteal);
            bonusDropChance = Mathf.Max(0f, dropAdd);
            bonusHealMultiplier = 0f;
            _baseStaminaRegenRuntime = staminaRegenPerSec;
            _ = _baseStaminaRegenRuntime;

            // Clamp current HP & Stamina safely ONLY if Max actually dropped below current (never alter HP on non-HP buffs!)
            if (_currentHp > MaxHP)
                _currentHp = _initializedRuntime && _currentHp > 0 ? Mathf.Max(1, MaxHP) : MaxHP;

            if (_currentStamina > MaxStamina)
                _currentStamina = MaxStamina;
        }

        private void ApplyEquippedItemModifiers(
            string itemId,
            ref float atkPct, ref float critAdd, ref float critDmgAdd, ref float aspdPct, ref float dmgRed)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            ItemDefinitionSO def = ItemDatabaseSO.GetItemStatic(itemId);
            if (def == null || def.category != ItemCategory.Equipment) return;

            _gearMaxHp += Mathf.Max(0, def.maxHp);
            _gearMaxStamina += Mathf.Max(0f, def.maxStamina);
            _gearStaminaRegen += Mathf.Max(0f, def.staminaRegen);
            _gearAtk += Mathf.Max(0, def.atk);
            atkPct += Mathf.Max(0f, def.buffAtkPct * 0.01f);
            critAdd += Mathf.Max(0f, def.critRatePct * 0.01f);
            critDmgAdd += Mathf.Max(0f, def.critDmgPct * 0.01f);
            aspdPct += Mathf.Max(0f, def.attackSpeedBonus);
            dmgRed += Mathf.Max(0f, def.damageReductionPct * 0.01f);
            if (def.grantsPoisonImmunity) _gearPoisonImmune = true;
            if (def.grantsFireImmunity) _gearFireImmune = true;
        }

        #region Economy, Inventory, Equipment, Quick-Slot & Gold-Gated Reset (Phase 1)

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            _gold = Mathf.Max(0, _gold + amount);
            OnInventoryChanged?.Invoke();
            OnStatsChanged?.Invoke();
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0) return false;
            if (amount == 0) return true;
            if (_gold < amount) return false;
            _gold -= amount;
            OnInventoryChanged?.Invoke();
            OnStatsChanged?.Invoke();
            return true;
        }

        public void SetAncientSwordLevel(int newLevel)
        {
            int clamped = Mathf.Clamp(newLevel, 0, MaxAncientSwordLevel);
            if (_ancientSwordLevel == clamped) return;
            _ancientSwordLevel = clamped;
            RecalculateTalentModifiers();
            OnStatsChanged?.Invoke();
        }

        public static int GetPotionPouchCap(int tier, string itemId)
        {
            int t = Mathf.Clamp(tier, 0, MaxPotionPouchTier);
            switch (itemId)
            {
                case "con_hp_potion_1": return PotionCapTable[t, 0];
                case "con_stamina_potion_1": return PotionCapTable[t, 1];
                case "con_atk_tonic": return PotionCapTable[t, 2];
                case "con_ward_tonic": return PotionCapTable[t, 3];
                case "con_antidote_sap": return PotionCapTable[t, 1];
                case "con_elemental_ward_elixir": return PotionCapTable[t, 2];
                case "con_village_bread":
                case "con_moc_khe_tea": return FixedFoodCarryCap;
                default: return -1;
            }
        }

        public int GetMaxCarryLimit(ItemDefinitionSO def)
        {
            if (def == null) return 99;
            if (def.category != ItemCategory.Consumable) return Mathf.Max(1, def.maxStack);

            int explicitCap = GetPotionPouchCap(PotionPouchTier, def.itemId);
            if (explicitCap > 0) return explicitCap;

            if (def.consumableGroup == ConsumableGroup.Food) return FixedFoodCarryCap;
            if (def.consumableGroup == ConsumableGroup.Potion) return PotionCapTable[PotionPouchTier, 0];
            return Mathf.Max(1, def.maxStack);
        }

        public static string FormatPotionPouchCapsSummary(int tier)
        {
            int t = Mathf.Clamp(tier, 0, MaxPotionPouchTier);
            return $"Máu {PotionCapTable[t, 0]} · Thể lực {PotionCapTable[t, 1]} · Cường lực {PotionCapTable[t, 2]} · Hộ thể {PotionCapTable[t, 3]}";
        }

        public static string FormatPotionPouchUpgradeDiff(int fromTier, int toTier)
        {
            int a = Mathf.Clamp(fromTier, 0, MaxPotionPouchTier);
            int b = Mathf.Clamp(toTier, 0, MaxPotionPouchTier);
            return $"Máu {PotionCapTable[a, 0]}→{PotionCapTable[b, 0]} · Thể lực {PotionCapTable[a, 1]}→{PotionCapTable[b, 1]} · Cường lực {PotionCapTable[a, 2]}→{PotionCapTable[b, 2]} · Hộ thể {PotionCapTable[a, 3]}→{PotionCapTable[b, 3]}";
        }

        public bool GetNextPotionPouchCost(out int nextTier, out int goldCost, out List<RecipeIngredient> ingredients, out bool lockedFutureChapter)
        {
            int cur = PotionPouchTier;
            nextTier = cur + 1;
            goldCost = 0;
            ingredients = new List<RecipeIngredient>();
            lockedFutureChapter = false;

            if (cur >= MaxPotionPouchTier) return false;
            if (cur == 0)
            {
                goldCost = 80;
                ingredients.Add(new RecipeIngredient("mat_slime_gel", 4));
                ingredients.Add(new RecipeIngredient("mat_wolf_fang", 3));
                return true;
            }
            if (cur == 1)
            {
                goldCost = 160;
                ingredients.Add(new RecipeIngredient("mat_alpha_pelt", 1));
                ingredients.Add(new RecipeIngredient("mat_mist_gel", 2));
                ingredients.Add(new RecipeIngredient("mat_crystal_shard", 2));
                return true;
            }
            if (cur == 2)
            {
                goldCost = 240;
                ingredients.Add(new RecipeIngredient("mat_bramble_thorn", 4));
                ingredients.Add(new RecipeIngredient("mat_void_spore", 3));
                ingredients.Add(new RecipeIngredient("mat_living_amber", 1));
                return true;
            }

            // Tiers 4..5 unlock in Chapters 3..5
            lockedFutureChapter = true;
            return true;
        }

        public bool TryUpgradePotionPouch(out string failReason)
        {
            failReason = string.Empty;
            if (!GetNextPotionPouchCost(out int nextTier, out int goldCost, out List<RecipeIngredient> ings, out bool locked))
            {
                failReason = "Túi Dược Phẩm đã đạt cấp tối đa.";
                return false;
            }
            if (locked)
            {
                failReason = $"Cần nguyên liệu Chương 3+ để nâng cấp lên Cấp {nextTier}.";
                return false;
            }
            if (_gold < goldCost)
            {
                failReason = $"Không đủ Vàng (cần {goldCost} Vàng).";
                return false;
            }
            for (int i = 0; i < ings.Count; i++)
            {
                RecipeIngredient ri = ings[i];
                if (ri != null && GetItemCount(ri.itemId) < ri.quantity)
                {
                    ItemDefinitionSO d = ItemDatabaseSO.GetItemStatic(ri.itemId);
                    string nm = d != null ? d.displayName : ri.itemId;
                    failReason = $"Thiếu nguyên liệu: {nm}.";
                    return false;
                }
            }

            if (goldCost > 0) _gold -= goldCost;
            for (int i = 0; i < ings.Count; i++)
            {
                RecipeIngredient ri = ings[i];
                if (ri != null && ri.quantity > 0)
                    RemoveItem(ri.itemId, ri.quantity);
            }

            _potionPouchTier = Mathf.Clamp(nextTier, 0, MaxUnlockedPotionPouchTierCh2);
            OnInventoryChanged?.Invoke();
            OnStatsChanged?.Invoke();
            if (SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
                SaveSystem.Save(this);
            return true;
        }

        public int GetItemCount(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            int total = 0;
            for (int i = 0; i < _inventory.Count; i++)
            {
                if (_inventory[i] != null && _inventory[i].itemId == itemId)
                    total += Mathf.Max(0, _inventory[i].quantity);
            }
            return total;
        }

        public int AddItem(string itemId, int quantity = 1)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0) return 0;
            ItemDefinitionSO def = ItemDatabaseSO.GetItemStatic(itemId);
            bool stackable = def == null || def.stackable;
            int maxStack = def != null ? Mathf.Max(1, def.maxStack) : 99;
            int added = 0;

            if (stackable)
            {
                for (int i = 0; i < _inventory.Count; i++)
                {
                    ItemStackSave st = _inventory[i];
                    if (st != null && st.itemId == itemId)
                    {
                        int room = Mathf.Max(0, maxStack - st.quantity);
                        int take = Mathf.Min(room, quantity - added);
                        if (take > 0)
                        {
                            st.quantity += take;
                            added += take;
                        }
                        if (added >= quantity) break;
                    }
                }
                while (added < quantity)
                {
                    int take = Mathf.Min(maxStack, quantity - added);
                    _inventory.Add(new ItemStackSave(itemId, take));
                    added += take;
                }
            }
            else
            {
                for (int i = 0; i < quantity; i++)
                {
                    _inventory.Add(new ItemStackSave(itemId, 1));
                    added++;
                }
            }

            if (added > 0)
            {
                if (def != null && def.IsQuickSlotEligible && string.IsNullOrEmpty(_quickSlotItemId))
                    _quickSlotItemId = itemId;
                OnInventoryChanged?.Invoke();
            }
            return added;
        }

        public bool RemoveItem(string itemId, int quantity = 1)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0) return false;
            if (GetItemCount(itemId) < quantity) return false;

            int remaining = quantity;
            for (int i = _inventory.Count - 1; i >= 0 && remaining > 0; i--)
            {
                ItemStackSave st = _inventory[i];
                if (st == null || st.itemId != itemId) continue;
                int take = Mathf.Min(st.quantity, remaining);
                st.quantity -= take;
                remaining -= take;
                if (st.quantity <= 0)
                    _inventory.RemoveAt(i);
            }

            SanitizeEquippedItemsAndQuickSlot();
            RecalculateTalentModifiers();
            OnInventoryChanged?.Invoke();
            OnStatsChanged?.Invoke();
            return true;
        }

        public bool IsItemEquipped(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            return _equippedArmorSetId == itemId || _equippedAccessory1Id == itemId || _equippedAccessory2Id == itemId;
        }

        public bool IsItemEquippedInSlot(string itemId, EquipSlot slot, int accSlotIdx = -1)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            if (slot == EquipSlot.ArmorSet) return _equippedArmorSetId == itemId;
            if (slot == EquipSlot.Accessory)
            {
                if (accSlotIdx == 0) return _equippedAccessory1Id == itemId;
                if (accSlotIdx == 1) return _equippedAccessory2Id == itemId;
                return _equippedAccessory1Id == itemId || _equippedAccessory2Id == itemId;
            }
            return false;
        }

        public bool EquipItem(string itemId, int preferredAccessorySlot = -1)
        {
            if (string.IsNullOrEmpty(itemId) || GetItemCount(itemId) <= 0) return false;
            ItemDefinitionSO def = ItemDatabaseSO.GetItemStatic(itemId);
            if (def == null || def.category != ItemCategory.Equipment) return false;

            if (def.equipSlot == EquipSlot.ArmorSet)
            {
                _equippedArmorSetId = itemId;
            }
            else if (def.equipSlot == EquipSlot.Accessory)
            {
                int target = preferredAccessorySlot;
                if (target != 0 && target != 1)
                {
                    if (_equippedAccessory1Id == itemId) target = 0;
                    else if (_equippedAccessory2Id == itemId) target = 1;
                    else if (string.IsNullOrEmpty(_equippedAccessory1Id)) target = 0;
                    else if (string.IsNullOrEmpty(_equippedAccessory2Id)) target = 1;
                    else target = 0;
                }

                int other = target == 0 ? 1 : 0;
                string otherId = other == 0 ? _equippedAccessory1Id : _equippedAccessory2Id;
                // Single-instance swap safety: never occupy both PK 1 & PK 2 with 1 owned copy!
                if (otherId == itemId && GetItemCount(itemId) < 2)
                {
                    if (other == 0) _equippedAccessory1Id = string.Empty;
                    else _equippedAccessory2Id = string.Empty;
                }

                if (target == 0) _equippedAccessory1Id = itemId;
                else _equippedAccessory2Id = itemId;
            }
            else
            {
                return false;
            }

            RecalculateTalentModifiers();
            OnInventoryChanged?.Invoke();
            OnStatsChanged?.Invoke();
            return true;
        }

        public bool UnequipItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            bool changed = false;
            if (_equippedArmorSetId == itemId) { _equippedArmorSetId = string.Empty; changed = true; }
            if (_equippedAccessory1Id == itemId) { _equippedAccessory1Id = string.Empty; changed = true; }
            if (_equippedAccessory2Id == itemId) { _equippedAccessory2Id = string.Empty; changed = true; }

            if (changed)
            {
                RecalculateTalentModifiers();
                OnInventoryChanged?.Invoke();
                OnStatsChanged?.Invoke();
            }
            return changed;
        }

        public bool UnequipSlot(EquipSlot slot, int accSlotIdx = 0)
        {
            bool changed = false;
            if (slot == EquipSlot.ArmorSet && !string.IsNullOrEmpty(_equippedArmorSetId))
            {
                _equippedArmorSetId = string.Empty;
                changed = true;
            }
            else if (slot == EquipSlot.Accessory)
            {
                if (accSlotIdx == 0 && !string.IsNullOrEmpty(_equippedAccessory1Id))
                {
                    _equippedAccessory1Id = string.Empty;
                    changed = true;
                }
                else if (accSlotIdx == 1 && !string.IsNullOrEmpty(_equippedAccessory2Id))
                {
                    _equippedAccessory2Id = string.Empty;
                    changed = true;
                }
            }

            if (changed)
            {
                RecalculateTalentModifiers();
                OnInventoryChanged?.Invoke();
                OnStatsChanged?.Invoke();
            }
            return changed;
        }

        private void SanitizeEquippedItemsAndQuickSlot()
        {
            if (!string.IsNullOrEmpty(_equippedArmorSetId) && GetItemCount(_equippedArmorSetId) <= 0)
                _equippedArmorSetId = string.Empty;
            if (!string.IsNullOrEmpty(_equippedAccessory1Id) && GetItemCount(_equippedAccessory1Id) <= 0)
                _equippedAccessory1Id = string.Empty;
            if (!string.IsNullOrEmpty(_equippedAccessory2Id) && GetItemCount(_equippedAccessory2Id) <= 0)
                _equippedAccessory2Id = string.Empty;
            if (!string.IsNullOrEmpty(_equippedAccessory1Id) && _equippedAccessory1Id == _equippedAccessory2Id && GetItemCount(_equippedAccessory1Id) < 2)
                _equippedAccessory2Id = string.Empty;

            EnsureValidQuickSlotSelection();
        }

        public List<ItemDefinitionSO> GetOwnedQuickSlotPotions()
        {
            List<ItemDefinitionSO> result = new List<ItemDefinitionSO>();
            ItemDatabaseSO db = ItemDatabaseSO.Instance;
            if (db == null || db.items == null) return result;
            for (int i = 0; i < db.items.Count; i++)
            {
                ItemDefinitionSO def = db.items[i];
                if (def != null && def.IsQuickSlotEligible && GetItemCount(def.itemId) > 0)
                    result.Add(def);
            }
            return result;
        }

        public bool SetQuickSlotItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                _quickSlotItemId = string.Empty;
                OnInventoryChanged?.Invoke();
                return true;
            }
            ItemDefinitionSO def = ItemDatabaseSO.GetItemStatic(itemId);
            // STRICT FILTER: Only ConsumableGroup.Potion with allowQuickSlot == true may ever occupy quick-slot!
            if (def == null || !def.IsQuickSlotEligible || GetItemCount(itemId) <= 0)
                return false;

            _quickSlotItemId = itemId;
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void EnsureValidQuickSlotSelection()
        {
            if (!string.IsNullOrEmpty(_quickSlotItemId))
            {
                ItemDefinitionSO cur = ItemDatabaseSO.GetItemStatic(_quickSlotItemId);
                if (cur != null && cur.IsQuickSlotEligible && GetItemCount(_quickSlotItemId) > 0)
                    return;
            }

            List<ItemDefinitionSO> owned = GetOwnedQuickSlotPotions();
            _quickSlotItemId = owned.Count > 0 ? owned[0].itemId : string.Empty;
        }

        public string CycleNextQuickSlotPotion()
        {
            List<ItemDefinitionSO> owned = GetOwnedQuickSlotPotions();
            if (owned.Count == 0)
            {
                _quickSlotItemId = string.Empty;
                OnInventoryChanged?.Invoke();
                return string.Empty;
            }

            int idx = -1;
            for (int i = 0; i < owned.Count; i++)
            {
                if (owned[i].itemId == _quickSlotItemId) { idx = i; break; }
            }
            int nextIdx = (idx + 1) % owned.Count;
            _quickSlotItemId = owned[nextIdx].itemId;
            OnInventoryChanged?.Invoke();
            return _quickSlotItemId;
        }

        public string GetNextQuickSlotPotionPreviewId()
        {
            List<ItemDefinitionSO> owned = GetOwnedQuickSlotPotions();
            if (owned.Count < 2) return string.Empty;
            int idx = -1;
            for (int i = 0; i < owned.Count; i++)
            {
                if (owned[i].itemId == _quickSlotItemId) { idx = i; break; }
            }
            return owned[(idx + 1) % owned.Count].itemId;
        }

        public float GetConsumableCooldownRemaining(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0f;
            return _consumableCooldowns.TryGetValue(itemId, out float rem) ? Mathf.Max(0f, rem) : 0f;
        }

        public float GetConsumableCooldownDuration(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 1f;
            if (_consumableMaxCooldowns.TryGetValue(itemId, out float dur) && dur > 0.01f) return dur;
            ItemDefinitionSO def = ItemDatabaseSO.GetItemStatic(itemId);
            return def != null && def.cooldownSeconds > 0.01f ? def.cooldownSeconds : 1f;
        }

        public bool TryUseConsumable(string itemId, out string feedbackMessage, bool allowDuringPausedMenu = false)
        {
            feedbackMessage = string.Empty;
            if (IsDead)
            {
                feedbackMessage = "Không thể dùng lúc này.";
                return false;
            }
            if (!allowDuringPausedMenu && Time.timeScale <= 0.001f)
            {
                feedbackMessage = string.Empty;
                return false;
            }

            ItemDefinitionSO def = ItemDatabaseSO.GetItemStatic(itemId);
            if (def == null || def.category != ItemCategory.Consumable)
            {
                feedbackMessage = "Vật phẩm không thể sử dụng.";
                return false;
            }
            if (GetItemCount(itemId) <= 0)
            {
                feedbackMessage = $"Đã hết {def.displayName}!";
                EnsureValidQuickSlotSelection();
                OnInventoryChanged?.Invoke();
                return false;
            }

            float cdRem = GetConsumableCooldownRemaining(itemId);
            if (cdRem > 0.01f)
            {
                feedbackMessage = $"{def.displayName} đang hồi ({cdRem:0.0}s)";
                return false;
            }

            // Out-of-combat Food guard (Bánh Mì Nóng)
            if (def.outOfCombatOnly && CheckpointManager.IsPlayerInCombat())
            {
                feedbackMessage = $"Chỉ có thể ăn {def.displayName} ngoài giao tranh!";
                return false;
            }

            // Full-HP / Full-Stamina waste guards (0 consumed, 0s cooldown!)
            bool hasUtilityEffect = def.curesStatusEffects || def.buffPoisonImmunity || def.buffFireImmunity;
            bool healsOnly = !hasUtilityEffect && def.healHpPct > 0.01f && def.restoreStaminaPct <= 0.01f && def.buffDuration <= 0.01f;
            if (healsOnly && _currentHp >= MaxHP)
            {
                feedbackMessage = "Sinh lực đã đầy!";
                return false;
            }
            bool stamOnly = !hasUtilityEffect && def.restoreStaminaPct > 0.01f && def.healHpPct <= 0.01f && def.buffDuration <= 0.01f;
            if (stamOnly && _currentStamina >= MaxStamina - 0.1f)
            {
                feedbackMessage = "Thể lực đã đầy!";
                return false;
            }

            // Apply effects cleanly (use Heal() so HP clamping & UI events are guaranteed)
            if (def.curesStatusEffects)
            {
                ArenPlayerController.Instance?.ClearStatusEffects();
            }
            if (def.healHpPct > 0.01f)
            {
                int healAmt = Mathf.Max(1, Mathf.RoundToInt(MaxHP * (def.healHpPct * 0.01f)));
                Heal(healAmt);
            }
            if (def.restoreStaminaPct > 0.01f)
            {
                float stamAmt = MaxStamina * (def.restoreStaminaPct * 0.01f);
                _currentStamina = Mathf.Min(MaxStamina, _currentStamina + stamAmt);
                if (_isExhausted && _currentStamina >= ExhaustRecoverThreshold) _isExhausted = false;
            }
            if (def.buffDuration > 0.01f)
            {
                ActiveBuffState b = new ActiveBuffState
                {
                    itemId = def.itemId,
                    duration = def.buffDuration,
                    remaining = def.buffDuration,
                    atkPct = def.buffAtkPct * 0.01f,
                    critRatePct = def.buffCritRatePct * 0.01f,
                    drPct = def.buffDrPct * 0.01f,
                    staminaRegenPct = def.buffStaminaRegenPct * 0.01f,
                    goldGainPct = def.buffGoldGainPct * 0.01f,
                    immunePoison = def.buffPoisonImmunity,
                    immuneFire = def.buffFireImmunity
                };

                // 1 independent Potion buff slot & 1 independent Food buff slot (refreshes duration, never doubles %!)
                if (def.consumableGroup == ConsumableGroup.Food)
                    _activeFoodBuff = b;
                else
                    _activePotionBuff = b;
            }

            if (def.cooldownSeconds > 0.01f)
            {
                _consumableCooldowns[itemId] = def.cooldownSeconds;
                _consumableMaxCooldowns[itemId] = def.cooldownSeconds;
            }

            RemoveItem(itemId, 1);
            feedbackMessage = $"Đã dùng {def.displayName}";
            return true;
        }

        public int GetTotalSpentSkillAndTalentPoints()
        {
            int total = 0;
            foreach (var kv in _skillRanks)
                if (kv.Value > 0) total += kv.Value;
            return total;
        }

        public int GetSkillResetGoldCost()
        {
            int single = GetSingleRankRefundCost();
            int spent = GetTotalSpentSkillAndTalentPoints();
            if (spent <= 0) return single;
            return Mathf.Max(single, Mathf.RoundToInt(spent * single * 0.70f));
        }

        public bool TryResetAllSkillsAndTalents(out string failReason)
        {
            failReason = string.Empty;
            int spent = GetTotalSpentSkillAndTalentPoints();
            if (spent <= 0)
            {
                failReason = "Chưa có điểm nào để đặt lại.";
                return false;
            }

            int cost = GetSkillResetGoldCost();
            if (_gold < cost)
            {
                failReason = $"Không đủ Vàng (cần {cost} Vàng).";
                return false;
            }

            _gold -= cost;
            int refundActive = 0;
            int refundPassive = 0;
            foreach (var kv in _skillRanks)
            {
                if (kv.Value <= 0) continue;
                if (IsActiveSkillId(kv.Key)) refundActive += kv.Value;
                else if (IsPassiveTalentId(kv.Key)) refundPassive += kv.Value;
            }

            _unspentSkillPoints += refundActive;
            _unspentTalentPoints += refundPassive;
            _skillRanks.Clear();
            for (int i = 0; i < 3; i++)
            {
                _equippedActiveSkillIds[i] = string.Empty;
                _equippedPassiveTalentIds[i] = string.Empty;
            }

            RecalculateTalentModifiers();
            OnInventoryChanged?.Invoke();
            OnStatsChanged?.Invoke();
            if (SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
                SaveSystem.Save(this);
            return true;
        }

        public void GrantStarterPackIfNeeded()
        {
            if (_starterItemsGranted) return;
            _starterItemsGranted = true;
            AddItem("con_hp_potion_1", 2);
            AddItem("con_stamina_potion_1", 1);
            AddItem("con_village_bread", 1);
            _gold = Mathf.Max(0, _gold + 30);
            _quickSlotItemId = "con_hp_potion_1";
            EnsureValidQuickSlotSelection();
        }

        public bool TryClaimBossMap1DWorldLoot()
        {
            if (_bossMap1DCoreGranted && _bossMap1DShardGranted) return false;
            _bossMap1DCoreGranted = true;
            _bossMap1DShardGranted = true;
            OnStatsChanged?.Invoke();
            return true;
        }

        public bool TryClaimBossMap2DWorldLoot()
        {
            const string flag = "ch2_boss_2d_loot_claimed";
            if (HasStoryFlag(flag)) return false;
            MarkStoryFlag(flag);
            return true;
        }

        public void EnsureBossMap1DCoreCatchupIfMissing()
        {
            if (BossMap1DDefeated && (!_bossMap1DCoreGranted || !_bossMap1DShardGranted))
                GrantBossMap1DRewardsCatchupIfNeeded(isOldSaveCatchup: true);
        }

        private void GrantBossMap1DCoreIfNeeded(bool isOldSaveCatchup)
        {
            GrantBossMap1DRewardsCatchupIfNeeded(isOldSaveCatchup);
        }

        private void GrantBossMap1DRewardsCatchupIfNeeded(bool isOldSaveCatchup)
        {
            if (!BossMap1DDefeated) return;
            bool needCore = !_bossMap1DCoreGranted;
            bool needShard = !_bossMap1DShardGranted;
            if (!needCore && !needShard) return;

            if (needCore)
            {
                _bossMap1DCoreGranted = true;
                AddItem("mat_guardian_core", 1);
                _gold = Mathf.Max(0, _gold + 300);
            }
            if (needShard)
            {
                _bossMap1DShardGranted = true;
                AddItem("mat_guardian_shard", 1);
            }

            if (needCore && needShard)
            {
                PendingCatchupLootToast = isOldSaveCatchup
                    ? "Bổ sung thưởng Boss: +1 Lõi Cổ Điện · +1 Mảnh Lõi Cổ Điện · +300 Vàng"
                    : "+1 Lõi Cổ Điện · +1 Mảnh Lõi Cổ Điện · +300 Vàng";
            }
            else if (needShard)
            {
                PendingCatchupLootToast = "Bổ sung thưởng Boss: +1 Mảnh Lõi Cổ Điện (dùng rèn Kiếm Cổ +2)";
            }
            else
            {
                PendingCatchupLootToast = isOldSaveCatchup
                    ? "Bổ sung thưởng Boss: +1 Lõi Cổ Điện · +300 Vàng"
                    : "+1 Lõi Cổ Điện · +300 Vàng";
            }

            OnInventoryChanged?.Invoke();
            OnStatsChanged?.Invoke();
        }

        #endregion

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

        public void MarkMap1BCleared()
        {
            if (Map1BCleared) return;
            Map1BCleared = true;
            OnStatsChanged?.Invoke();
        }

        public void MarkMap1CMiraDiaryFound()
        {
            if (Map1CMiraDiaryFound) return;
            Map1CMiraDiaryFound = true;
            OnStatsChanged?.Invoke();
        }

        public bool IsMap1CSealBroken(int index)
        {
            if (index < 0 || index >= 4) return false;
            return _map1cSealsBroken[index];
        }

        public bool MarkMap1CSealBroken(int index)
        {
            if (index < 0 || index >= 4) return false;
            if (_map1cSealsBroken[index]) return false;
            _map1cSealsBroken[index] = true;
            if (Map1CBrokenSealCount >= 4) Map1CAllSealsBroken = true;
            OnStatsChanged?.Invoke();
            return true;
        }

        public void MarkMap1CAllSealsBroken()
        {
            for (int i = 0; i < 4; i++) _map1cSealsBroken[i] = true;
            Map1CAllSealsBroken = true;
            OnStatsChanged?.Invoke();
        }

        public void MarkMap1CNorthGateCutscenePlayed()
        {
            if (Map1CNorthGateCutscenePlayed) return;
            Map1CNorthGateCutscenePlayed = true;
            OnStatsChanged?.Invoke();
        }

        public void MarkChapter1Cleared()
        {
            if (Chapter1Cleared) return;
            Chapter1Cleared = true;
            OnStatsChanged?.Invoke();
        }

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
                if (bossId == "boss_guardian_map1d")
                {
                    Chapter1Cleared = true;
                    // Physical Boss drop shower runs in EnemyLootSystem.GrantLootForEnemyDefeat when killed in arena;
                    // safety catch-up covers any direct MarkBossDefeated call or scene exit without killing via RpgEnemyController.
                    if (!Application.isPlaying)
                        GrantBossMap1DCoreIfNeeded(isOldSaveCatchup: false);
                }
                if (enableDebugLogs) Debug.Log($"[PlayerProgressState] Da ha guc Boss: {bossId}");
                OnStatsChanged?.Invoke();
            }
        }

        public bool IsChestOpened(string chestId) =>
            !string.IsNullOrEmpty(chestId) && _openedChestIds.Contains(chestId);

        public bool MarkChestOpened(string chestId)
        {
            if (string.IsNullOrEmpty(chestId) || !_openedChestIds.Add(chestId)) return false;
            OnStatsChanged?.Invoke();
            return true;
        }

        public bool IsMiniBossDefeated(string miniBossId) =>
            !string.IsNullOrEmpty(miniBossId) && _defeatedMiniBossIds.Contains(miniBossId);

        public bool MarkMiniBossDefeated(string miniBossId)
        {
            if (string.IsNullOrEmpty(miniBossId) || !_defeatedMiniBossIds.Add(miniBossId)) return false;
            OnStatsChanged?.Invoke();
            return true;
        }

        public bool IsLoreDiscovered(string loreItemId) =>
            !string.IsNullOrEmpty(loreItemId) && _discoveredLoreIds.Contains(loreItemId);

        public bool MarkLoreDiscovered(string loreItemId)
        {
            if (string.IsNullOrEmpty(loreItemId) || !_discoveredLoreIds.Add(loreItemId)) return false;
            OnStatsChanged?.Invoke();
            return true;
        }

        public bool MarkVillageWellSecretClaimed()
        {
            if (_villageWellSecretClaimed) return false;
            _villageWellSecretClaimed = true;
            OnStatsChanged?.Invoke();
            return true;
        }

        public GameSaveData ExportSaveData()
        {
            List<SkillRankSaveEntry> ranks = new List<SkillRankSaveEntry>(_skillRanks.Count);
            foreach (var kv in _skillRanks)
            {
                if (kv.Value > 0) ranks.Add(new SkillRankSaveEntry(kv.Key, kv.Value));
            }

            List<ItemStackSave> invCopy = new List<ItemStackSave>(_inventory.Count);
            for (int i = 0; i < _inventory.Count; i++)
            {
                if (_inventory[i] != null && !string.IsNullOrEmpty(_inventory[i].itemId) && _inventory[i].quantity > 0)
                    invCopy.Add(new ItemStackSave(_inventory[i].itemId, _inventory[i].quantity));
            }

            return new GameSaveData
            {
                version = 4,
                slotIndex = SaveSystem.ActiveSlotIndex,
                hasSword = HasSword,
                map1bCleared = Map1BCleared,
                map1cMiraDiaryFound = Map1CMiraDiaryFound,
                map1cSealsBroken = new[] { _map1cSealsBroken[0], _map1cSealsBroken[1], _map1cSealsBroken[2], _map1cSealsBroken[3] },
                map1cAllSealsBroken = Map1CAllSealsBroken,
                map1cNorthGateCutscenePlayed = Map1CNorthGateCutscenePlayed,
                chapter1Cleared = Chapter1Cleared,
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
                equippedPassiveSkillIds = new List<string>(_equippedPassiveTalentIds),
                gold = Mathf.Max(0, _gold),
                ancientSwordLevel = Mathf.Clamp(_ancientSwordLevel, 0, MaxAncientSwordLevel),
                potionPouchTier = Mathf.Clamp(_potionPouchTier, 0, MaxPotionPouchTier),
                totalPlaySeconds = Mathf.Max(0f, _totalPlaySeconds),
                inventoryItems = invCopy,
                equippedArmorSetId = _equippedArmorSetId ?? string.Empty,
                equippedAccessory1Id = _equippedAccessory1Id ?? string.Empty,
                equippedAccessory2Id = _equippedAccessory2Id ?? string.Empty,
                quickSlotItemId = _quickSlotItemId ?? string.Empty,
                bossMap1DCoreGranted = _bossMap1DCoreGranted,
                bossMap1DShardGranted = _bossMap1DShardGranted,
                starterItemsGranted = _starterItemsGranted,
                openedChestIds = new List<string>(_openedChestIds),
                defeatedMiniBossIds = new List<string>(_defeatedMiniBossIds),
                discoveredLoreIds = new List<string>(_discoveredLoreIds),
                villageWellSecretClaimed = _villageWellSecretClaimed
            };
        }

        public void ApplyLoadedSaveData(GameSaveData data)
        {
            if (data == null) return;

            HasSword = data.hasSword;
            Map1BCleared = data.map1bCleared || data.hasSword;
            Map1CMiraDiaryFound = data.map1cMiraDiaryFound;
            int brokenCount = 0;
            for (int i = 0; i < 4; i++)
            {
                bool b = data.map1cSealsBroken != null && i < data.map1cSealsBroken.Length && data.map1cSealsBroken[i];
                _map1cSealsBroken[i] = b;
                if (b) brokenCount++;
            }
            Map1CAllSealsBroken = data.map1cAllSealsBroken || brokenCount >= 4;
            Map1CNorthGateCutscenePlayed = data.map1cNorthGateCutscenePlayed;
            Chapter1Cleared = data.chapter1Cleared || (data.defeatedBossIds != null && data.defeatedBossIds.Contains("boss_guardian_map1d"));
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

            // Load Economy, Inventory, Equipment, Quick-Slot & Ancient Sword
            _gold = Mathf.Max(0, data.gold);
            _ancientSwordLevel = Mathf.Clamp(data.ancientSwordLevel, 0, MaxAncientSwordLevel);
            _potionPouchTier = Mathf.Clamp(data.potionPouchTier, 0, MaxPotionPouchTier);
            _totalPlaySeconds = (data.totalPlaySeconds >= 0f && !float.IsNaN(data.totalPlaySeconds)) ? data.totalPlaySeconds : 0f;
            _inventory.Clear();
            if (data.inventoryItems != null)
            {
                for (int i = 0; i < data.inventoryItems.Count; i++)
                {
                    ItemStackSave st = data.inventoryItems[i];
                    if (st != null && !string.IsNullOrEmpty(st.itemId) && st.quantity > 0)
                        _inventory.Add(new ItemStackSave(st.itemId, st.quantity));
                }
            }
            _equippedArmorSetId = data.equippedArmorSetId ?? string.Empty;
            _equippedAccessory1Id = data.equippedAccessory1Id ?? string.Empty;
            _equippedAccessory2Id = data.equippedAccessory2Id ?? string.Empty;
            _quickSlotItemId = data.quickSlotItemId ?? string.Empty;
            _bossMap1DCoreGranted = data.bossMap1DCoreGranted;
            _bossMap1DShardGranted = data.bossMap1DShardGranted;
            // Only treat starter pack as granted if explicitly saved as true in the file
            _starterItemsGranted = data.starterItemsGranted;
            _activePotionBuff.Clear();
            _activeFoodBuff.Clear();
            _consumableCooldowns.Clear();
            _consumableMaxCooldowns.Clear();

            SanitizeEquippedItemsAndQuickSlot();
            RecalculateTalentModifiers();

            // Old-save catch-up #1: if Boss Map 1D was already defeated before Phase 1 / Shard update, grant missing relics ONCE!
            if (BossMap1DDefeated && (!_bossMap1DCoreGranted || !_bossMap1DShardGranted))
            {
                GrantBossMap1DRewardsCatchupIfNeeded(isOldSaveCatchup: true);
            }

            // Old-save catch-up #2: grant starter potions ONCE on old saves ONLY if !starterItemsGranted AND player owns 0 potions!
            if (!_starterItemsGranted && GetOwnedQuickSlotPotions().Count == 0)
            {
                _starterItemsGranted = true;
                AddItem("con_hp_potion_1", 2);
                AddItem("con_stamina_potion_1", 1);
                AddItem("con_village_bread", 1);
                if (data.version < 4 && _gold <= 0) _gold = 30;
                EnsureValidQuickSlotSelection();
                if (string.IsNullOrEmpty(PendingCatchupLootToast))
                    PendingCatchupLootToast = "Nhận gói khởi đầu: 2 Bình Máu I · 1 Bình Stamina · 1 Bánh Mì Nóng";
            }
            else if (!_starterItemsGranted)
            {
                _starterItemsGranted = true;
                EnsureValidQuickSlotSelection();
            }

            _currentHp = data.currentHP > 0 ? Mathf.Clamp(data.currentHP, 1, MaxHP) : MaxHP;
            _currentStamina = MaxStamina;
            _isExhausted = false;
            _staminaRegenDelayTimer = 0f;
            _initializedRuntime = true;

            _unlockedCheckpointIds.Clear();
            _unlockedCheckpointIds.Add(CheckpointManager.VillageCheckpointId);
            _openedChestIds.Clear();
            _defeatedMiniBossIds.Clear();
            _discoveredLoreIds.Clear();
            _villageWellSecretClaimed = false;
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

            _openedChestIds.Clear();
            if (data.openedChestIds != null)
            {
                for (int i = 0; i < data.openedChestIds.Count; i++)
                    if (!string.IsNullOrEmpty(data.openedChestIds[i]))
                        _openedChestIds.Add(data.openedChestIds[i]);
            }

            _defeatedMiniBossIds.Clear();
            if (data.defeatedMiniBossIds != null)
            {
                for (int i = 0; i < data.defeatedMiniBossIds.Count; i++)
                    if (!string.IsNullOrEmpty(data.defeatedMiniBossIds[i]))
                        _defeatedMiniBossIds.Add(data.defeatedMiniBossIds[i]);
            }

            _discoveredLoreIds.Clear();
            if (data.discoveredLoreIds != null)
            {
                for (int i = 0; i < data.discoveredLoreIds.Count; i++)
                    if (!string.IsNullOrEmpty(data.discoveredLoreIds[i]))
                        _discoveredLoreIds.Add(data.discoveredLoreIds[i]);
            }
            _villageWellSecretClaimed = data.villageWellSecretClaimed;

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
                QuestSystem.Instance.LoadQuests(data.acceptedQuests, data.trackedQuestId, data.trackedQuestManuallyPinned);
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
            Map1BCleared = false;
            Map1CMiraDiaryFound = false;
            for (int i = 0; i < 4; i++) _map1cSealsBroken[i] = false;
            Map1CAllSealsBroken = false;
            Map1CNorthGateCutscenePlayed = false;
            Chapter1Cleared = false;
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
            _inventory.Clear();
            _gold = 0;
            _ancientSwordLevel = 0;
            _potionPouchTier = 0;
            _totalPlaySeconds = 0f;
            _bossMap1DCoreGranted = false;
            _bossMap1DShardGranted = false;
            _starterItemsGranted = false;
            _equippedArmorSetId = string.Empty;
            _equippedAccessory1Id = string.Empty;
            _equippedAccessory2Id = string.Empty;
            _quickSlotItemId = string.Empty;
            _activePotionBuff.Clear();
            _activeFoodBuff.Clear();
            _consumableCooldowns.Clear();
            _consumableMaxCooldowns.Clear();
            PendingCatchupLootToast = null;

            GrantStarterPackIfNeeded();
            RecalculateTalentModifiers();
            _currentHp = MaxHP;
            _currentStamina = MaxStamina;
            _isExhausted = false;
            _staminaRegenDelayTimer = 0f;
            _initializedRuntime = true;
            DefeatedMonsters = 0;
            _unlockedCheckpointIds.Clear();
            _unlockedCheckpointIds.Add(CheckpointManager.VillageCheckpointId);
            _openedChestIds.Clear();
            _defeatedMiniBossIds.Clear();
            _discoveredLoreIds.Clear();
            _villageWellSecretClaimed = false;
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
