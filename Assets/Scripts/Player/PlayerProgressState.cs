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
    /// Khoa kiem mac dinh (HasSword = false) khi bat dau o Lang Moc Khe, chi mo khoa khi rut kiem o Den Kiem Co (Map 1B).
    /// - Khong tu hoi HP thu dong (chi hoi qua HP Orb / RestoreFull / ResetAfterDeath).
    /// - Stamina dung chung cho Space Dodge Roll/Dash, Shift Sprint (ngoai Map1A_MocKhe) va ky nang Chu dong (Step 3).
    /// - Gioi han cap do cung (maxLevel = 30) + cac hook chi so cho Passive (Step 3) va Checkpoint (Step 2).
    /// </summary>
    public sealed class PlayerProgressState : MonoBehaviour
    {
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

        [Header("Step 3 Passive Modifier Hooks (Default Zero / Neutral)")]
        [SerializeField] private float bonusAtkPercent;
        [SerializeField] private float bonusAttackSpeedPercent;
        [SerializeField] private float bonusCritChance;
        [SerializeField] private float bonusDropChance;
        [SerializeField] private float bonusHealMultiplier;
        [SerializeField, Range(0f, 0.65f)] private float damageReductionPercent;

        private const float MaxDamageReduction = 0.65f;

        private int _level = 1;
        private int _currentExp;
        private int _unspentSkillPoints;
        private int _currentHp;
        private float _currentStamina;
        private bool _isExhausted;
        private float _staminaRegenDelayTimer;
        private bool _suppressAutoSave;
        private string _lastCheckpointId = CheckpointManager.VillageCheckpointId;
        private readonly HashSet<string> _unlockedCheckpointIds = new HashSet<string>();
        private readonly HashSet<string> _defeatedBossIds = new HashSet<string>();

        public bool HasSword { get; private set; }
        public Sprite UnlockedWeaponSprite { get; private set; }
        public Sprite UnlockedSlashFxSprite { get; private set; }
        public string PendingSpawnMarker { get; set; }
        public string CheckpointSceneName { get; set; }
        public string CheckpointSpawnMarker { get; set; }
        public string LastCheckpointId => _lastCheckpointId;
        public IReadOnlyCollection<string> UnlockedCheckpointIds => _unlockedCheckpointIds;
        public IReadOnlyCollection<string> DefeatedBossIds => _defeatedBossIds;
        public int DefeatedMonsters { get; private set; }

        // Level & Progression
        public int Level => _level;
        public int MaxLevel => Mathf.Max(1, maxLevel);
        public bool IsMaxLevel => _level >= MaxLevel;
        public int CurrentExp => IsMaxLevel ? 0 : _currentExp;
        public int ExpToNextLevel => IsMaxLevel ? 0 : GetExpToNextLevel(_level);
        public int UnspentSkillPoints => _unspentSkillPoints;

        // HP (NO passive regen)
        public int MaxHP => Mathf.Max(1, baseMaxHP + (Mathf.Clamp(_level, 1, MaxLevel) - 1) * baseMaxHpPerLevel);
        public int MaxHp => MaxHP;
        public int CurrentHp => _currentHp;
        public bool IsDead => _currentHp <= 0;

        // Stamina
        public float MaxStamina => Mathf.Max(1f, maxStamina);
        public float CurrentStamina => _currentStamina;
        public float RollStaminaCost => Mathf.Max(0f, rollStaminaCost);
        public float SprintStaminaPerSec => Mathf.Max(0f, sprintStaminaPerSec);
        public float ExhaustRecoverThreshold => Mathf.Clamp(exhaustRecoverThreshold, 1f, MaxStamina);
        public bool IsExhausted => _isExhausted;

        // Combat Stat Hooks (Step 2 & Step 3 ready)
        public float TotalBaseAttack => ComputeBaseAttack(baseAtk);
        public float TotalCritChance => GetEffectiveCritChance(baseCritChance);
        public float AttackSpeedMultiplier => Mathf.Max(0.5f, 1f + bonusAttackSpeedPercent);
        public float BonusAtkPercent => bonusAtkPercent;
        public float BonusAttackSpeedPercent => bonusAttackSpeedPercent;
        public float BonusCritChance => bonusCritChance;
        public float BonusDropChance => Mathf.Max(0f, bonusDropChance);
        public float BonusHealMultiplier => Mathf.Max(-0.9f, bonusHealMultiplier);
        public float DamageReductionPercent => Mathf.Clamp(damageReductionPercent, 0f, MaxDamageReduction);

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

            // Default starting checkpoint is always unlocked on a fresh game
            _unlockedCheckpointIds.Add(CheckpointManager.VillageCheckpointId);
            _lastCheckpointId = CheckpointManager.VillageCheckpointId;

            // Auto-load saved progress cleanly if save_slot0.json exists
            SaveSystem.TryLoadInto(this);
        }

        private void Update()
        {
            // Strictly stamina regeneration only — NEVER passively regenerate HP!
            if (_staminaRegenDelayTimer > 0f)
            {
                _staminaRegenDelayTimer = Mathf.Max(0f, _staminaRegenDelayTimer - Time.deltaTime);
                return;
            }

            if (_currentStamina < MaxStamina)
            {
                _currentStamina = Mathf.Min(MaxStamina, _currentStamina + staminaRegenPerSec * Time.deltaTime);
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
            float scaled = effectiveBase + (Mathf.Clamp(_level, 1, MaxLevel) - 1) * baseAtkPerLevel;
            return Mathf.Max(1f, scaled * Mathf.Max(0.1f, 1f + bonusAtkPercent));
        }

        public float GetEffectiveCritChance(float weaponBaseCritChance)
        {
            return Mathf.Clamp01(weaponBaseCritChance + bonusCritChance);
        }

        public int GetExpToNextLevel(int forLevel)
        {
            int clampedLvl = Mathf.Max(1, forLevel);
            return Mathf.Max(1, Mathf.RoundToInt(expBaseRequired * Mathf.Pow(expGrowthFactor, clampedLvl - 1)));
        }

        public void SetPassiveModifiers(
            float atkPercent,
            float attackSpeedPercent,
            float critChance,
            float dropChance,
            float healMultiplier,
            float dmgReductionPercent)
        {
            bonusAtkPercent = atkPercent;
            bonusAttackSpeedPercent = attackSpeedPercent;
            bonusCritChance = critChance;
            bonusDropChance = Mathf.Max(0f, dropChance);
            bonusHealMultiplier = Mathf.Max(-0.9f, healMultiplier);
            damageReductionPercent = Mathf.Clamp(dmgReductionPercent, 0f, MaxDamageReduction);
            OnStatsChanged?.Invoke();
        }

        public void AcquireAncientSword(Sprite weaponSprite, Sprite slashFxSprite = null)
        {
            bool changed = !HasSword;
            HasSword = true;
            if (weaponSprite != null) UnlockedWeaponSprite = weaponSprite;
            if (slashFxSprite != null) UnlockedSlashFxSprite = slashFxSprite;

            if (changed)
            {
                Debug.Log("[PlayerProgressState] Aren da nhan duoc Kiem Co! Mo khoa chien dau & model cam kiem.");
                if (!_suppressAutoSave) SaveSystem.Save(this);
            }
            OnSwordAcquired?.Invoke();
        }

        public bool IsCheckpointUnlocked(string checkpointId)
        {
            if (string.IsNullOrEmpty(checkpointId)) return false;
            return _unlockedCheckpointIds.Contains(checkpointId);
        }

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

        public bool IsBossDefeated(string bossId)
        {
            if (string.IsNullOrEmpty(bossId)) return false;
            return _defeatedBossIds.Contains(bossId);
        }

        public void MarkBossDefeated(string bossId)
        {
            if (string.IsNullOrEmpty(bossId)) return;
            if (_defeatedBossIds.Add(bossId))
            {
                Debug.Log($"[PlayerProgressState] Da ha guc Boss: {bossId}");
                if (!_suppressAutoSave) SaveSystem.Save(this);
                OnStatsChanged?.Invoke();
            }
        }

        public GameSaveData ExportSaveData()
        {
            return new GameSaveData
            {
                version = 1,
                hasSword = HasSword,
                level = _level,
                currentExp = IsMaxLevel ? 0 : _currentExp,
                unspentSkillPoints = _unspentSkillPoints,
                currentHP = _currentHp,
                lastCheckpointId = string.IsNullOrEmpty(_lastCheckpointId) ? CheckpointManager.VillageCheckpointId : _lastCheckpointId,
                unlockedCheckpointIds = new List<string>(_unlockedCheckpointIds),
                defeatedBossIds = new List<string>(_defeatedBossIds)
            };
        }

        public void ApplyLoadedSaveData(GameSaveData data)
        {
            if (data == null) return;
            _suppressAutoSave = true;

            HasSword = data.hasSword;
            _level = Mathf.Clamp(data.level, 1, MaxLevel);
            _currentExp = IsMaxLevel ? 0 : Mathf.Max(0, data.currentExp);
            _unspentSkillPoints = Mathf.Max(0, data.unspentSkillPoints);
            _currentHp = data.currentHP > 0 ? Mathf.Clamp(data.currentHP, 1, MaxHP) : MaxHP;
            _currentStamina = MaxStamina;
            _isExhausted = false;
            _staminaRegenDelayTimer = 0f;

            _unlockedCheckpointIds.Clear();
            _unlockedCheckpointIds.Add(CheckpointManager.VillageCheckpointId);
            if (data.unlockedCheckpointIds != null)
            {
                for (int i = 0; i < data.unlockedCheckpointIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(data.unlockedCheckpointIds[i]))
                        _unlockedCheckpointIds.Add(data.unlockedCheckpointIds[i]);
                }
            }

            _defeatedBossIds.Clear();
            if (data.defeatedBossIds != null)
            {
                for (int i = 0; i < data.defeatedBossIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(data.defeatedBossIds[i]))
                        _defeatedBossIds.Add(data.defeatedBossIds[i]);
                }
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

            _suppressAutoSave = false;
            OnStatsChanged?.Invoke();
            if (HasSword) OnSwordAcquired?.Invoke();
        }

        public void ResetForFreshSave()
        {
            _suppressAutoSave = true;
            HasSword = false;
            UnlockedWeaponSprite = null;
            UnlockedSlashFxSprite = null;
            _level = 1;
            _currentExp = 0;
            _unspentSkillPoints = 0;
            _currentHp = MaxHP;
            _currentStamina = MaxStamina;
            _isExhausted = false;
            _staminaRegenDelayTimer = 0f;
            DefeatedMonsters = 0;
            _unlockedCheckpointIds.Clear();
            _unlockedCheckpointIds.Add(CheckpointManager.VillageCheckpointId);
            _defeatedBossIds.Clear();
            _lastCheckpointId = CheckpointManager.VillageCheckpointId;
            CheckpointSceneName = "Map1A_MocKhe";
            CheckpointSpawnMarker = "Spawn_Checkpoint_Map1A";
            PendingSpawnMarker = "Spawn_Checkpoint_Map1A";
            _suppressAutoSave = false;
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

        public void NotifyStaminaDenied()
        {
            OnStaminaDenied?.Invoke();
        }

        public void AddExp(int amount)
        {
            if (amount <= 0) return;

            if (IsMaxLevel)
            {
                _currentExp = 0;
                return;
            }

            int prevLevel = _level;
            _currentExp += amount;
            while (!IsMaxLevel)
            {
                int needed = GetExpToNextLevel(_level);
                if (_currentExp < needed) break;

                _currentExp -= needed;
                _level++;
                _unspentSkillPoints++;
                _currentHp = Mathf.Min(MaxHP, _currentHp + baseMaxHpPerLevel);
                Debug.Log($"[PlayerProgressState] Len cap Lv {_level}! (+{baseMaxHpPerLevel} MaxHP, +{baseAtkPerLevel} ATK, +1 SkillPoint)");
                OnLevelUp?.Invoke(_level);
            }

            if (IsMaxLevel)
            {
                _currentExp = 0;
            }

            if (_level > prevLevel && !_suppressAutoSave)
            {
                SaveSystem.Save(this);
            }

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
            if (_currentHp != prev)
            {
                OnStatsChanged?.Invoke();
            }
        }

        public void RestoreFull()
        {
            _currentHp = MaxHP;
            _currentStamina = MaxStamina;
            _isExhausted = false;
            _staminaRegenDelayTimer = 0f;
            OnStatsChanged?.Invoke();
        }

        public void HealFull()
        {
            RestoreFull();
        }

        public void ResetAfterDeath()
        {
            if (loseExpPercentOnDeath > 0f && !IsMaxLevel)
            {
                _currentExp = Mathf.Max(0, Mathf.RoundToInt(_currentExp * (1f - Mathf.Clamp01(loseExpPercentOnDeath))));
            }
            RestoreFull();
        }

        public void RegisterMonsterDefeated()
        {
            DefeatedMonsters++;
            OnStatsChanged?.Invoke();
        }
    }
}
