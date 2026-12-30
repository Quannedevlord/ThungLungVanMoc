using System;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    public enum EnemyArchetype
    {
        Auto = 0,
        ForestSlime = 1,
        CorruptedWolf = 2,
        BossGuardian = 3,
        CrystalEye = 4,
        BrambleStalker = 5,
        SporeWispWraith = 6
    }

    /// <summary>
    /// Upgraded RPG Enemy Controller (Forest Slime, Corrupted Wolf, Boss Guardian):
    /// - True dodgeable attack cadence: Windup/Telegraph -> Active Strike + Pixel VFX -> Recovery punish window
    /// - Spawn entrance summoning rift animation (invulnerable while emerging)
    /// - Crisp world-space overhead health bar for regular enemies (Boss uses bottom BossHealthBarHud)
    /// - Automatic real ProjectedSpriteShadow wiring synced to the active map's MapShadowController
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class RpgEnemyController : MonoBehaviour
    {
        private enum CombatState
        {
            Spawning,
            IdleOrChase,
            Windup,
            ActiveStrike,
            Recovery
        }

        [Header("Archetype & Identity")]
        [SerializeField] private EnemyArchetype archetype = EnemyArchetype.Auto;
        [SerializeField] private bool isBoss;
        [SerializeField] private string bossId = "boss_guardian_map1d";
        [SerializeField] private string bossDisplayName = "Hộ Vệ Cổ Đền";

        [Header("Core Combat Stats")]
        [SerializeField] private int maxHp = 60;
        [SerializeField] private float moveSpeed = 1.9f;
        [SerializeField] private float aggroRange = 5.5f;
        [SerializeField] private float attackRange = 1.05f;
        [SerializeField] private float attackCooldown = 1.40f;
        [SerializeField] private int attackDamage = 12;

        [Header("Dodgeable Rhythm (Telegraph -> Active -> Recovery)")]
        [SerializeField] private float windupDuration = 0.52f;
        [SerializeField] private float activeDuration = 0.18f;
        [SerializeField] private float recoveryDuration = 0.68f;
        [SerializeField] private float hitAreaRadius = 1.18f;
        [SerializeField] private float lungeDistance = 1.75f;
        [SerializeField] private float lungeWidth = 0.88f;
        [SerializeField] private bool playEntranceOnStart = false;

        [Header("Overhead Health Bar")]
        [SerializeField] private float overheadBarHeight = 0.82f;

        [Header("Drops (HP & EXP Orbs)")]
        [SerializeField] private int minExpDrop = 15;
        [SerializeField] private int maxExpDrop = 30;
        [SerializeField, Range(0f, 1f)] private float baseHpOrbDropChance = 0.20f;
        [SerializeField, Range(0f, 1f)] private float lowHpPityDropBonus = 0.12f;
        [SerializeField, Range(0f, 1f)] private float lowHpPityThreshold = 0.40f;

        public event Action<RpgEnemyController> OnEnemyDefeated;
        public event Action<EnemyArchetype, Vector3, Vector2, float, float, int> OnCustomArchetypeSkillCast;

        private SpriteRenderer _sr;
        private Animator _anim;
        private Rigidbody2D _rb;
        private ProjectedSpriteShadow _shadow;
        private EnemyOverheadHealthBar _overheadBar;
        private CrystalEyeEnemyBehavior _crystalEye;
        private Collider2D[] _colliders;

        private EnemyArchetype _resolvedArchetype;
        private CombatState _combatState = CombatState.IdleOrChase;
        private float _stateTimer;
        private float _stateDuration;
        private float _spawnTotalDuration;

        private int _hp;
        private Vector3 _spawnPos;
        private Vector3 _baseScale = Vector3.one;
        private Color _baseColor = Color.white;
        private Vector2 _knockbackVel;
        private Vector2 _desiredVelocity;
        private Vector2 _lockedAttackDir = Vector2.right;
        private Vector3 _lockedAttackOrigin;
        private Vector2 _wanderTarget;
        private float _wanderPauseTimer;
        private float _attackCooldownTimer;
        private float _hitStunTimer;
        private float _inCombatTimer;
        private int _bossAttackIndex;
        private bool _strikeResolved;
        private bool _isBossCleaveTurn;
        private string _currentAnim;
        private bool _dead;
        private bool _destroyOnDeath;
        private bool _shadowBound;
        private int _maxSingleHitDamage;
        private EnemyAttackTelegraph _activeTelegraph;

        public bool IsBoss => isBoss;
        public bool IsDead => _dead;
        public bool IsSpawning => _combatState == CombatState.Spawning;
        public bool IsWindup => _combatState == CombatState.Windup;
        public bool IsInCombat => _inCombatTimer > 0f || _combatState == CombatState.Windup || _combatState == CombatState.ActiveStrike;
        public int VisualStateCode
        {
            get
            {
                if (_dead) return 5;
                if (_hitStunTimer > 0.01f) return 4;
                if (_combatState == CombatState.Windup) return 2;
                if (_combatState == CombatState.ActiveStrike) return 3;
                if (_desiredVelocity.sqrMagnitude > 0.04f) return 1;
                return 0;
            }
        }
        public float StateProgress01 => _stateDuration > 0.01f ? (1f - Mathf.Clamp01(_stateTimer / _stateDuration)) : 0f;
        public int CurrentHp => _hp;
        public int MaxHp => maxHp;
        public EnemyArchetype ResolvedArchetype => _resolvedArchetype;
        public string BossId => string.IsNullOrEmpty(bossId) ? "boss_guardian_map1d" : bossId;
        public string BossDisplayName => string.IsNullOrEmpty(bossDisplayName) ? gameObject.name : bossDisplayName;
        public bool DestroyOnDeath
        {
            get => _destroyOnDeath;
            set => _destroyOnDeath = value;
        }
        /// <summary>Optional cap on damage taken from a single hit (0 = uncapped, default for all normal enemies).</summary>
        public int MaxSingleHitDamage
        {
            get => _maxSingleHitDamage;
            set => _maxSingleHitDamage = Mathf.Max(0, value);
        }

        private readonly Dictionary<string, bool> _animStateCache = new Dictionary<string, bool>();

        public void ConfigurePreset(int hp, float speed, float aggro, float range, int damage, bool boss)
        {
            maxHp = hp;
            moveSpeed = speed;
            aggroRange = aggro;
            attackRange = range;
            attackDamage = damage;
            isBoss = boss;
            ApplyArchetypeTuning(forceOverrideTimings: true);
        }

        public void SetExpDropRange(int minExp, int maxExp)
        {
            minExpDrop = Mathf.Max(1, minExp);
            maxExpDrop = Mathf.Max(minExpDrop, maxExp);
        }

        public void ConfigureArchetype(EnemyArchetype type, bool playSpawnRift = false, bool destroyWhenDead = false)
        {
            archetype = type;
            isBoss = (type == EnemyArchetype.BossGuardian);
            _destroyOnDeath = destroyWhenDead;
            ApplyArchetypeTuning(forceOverrideTimings: true);

            _hp = maxHp;
            if (_overheadBar != null) _overheadBar.ResetFull();

            if (playSpawnRift && Application.isPlaying)
            {
                PlaySpawnEntrance(isBoss ? 1.05f : 0.68f);
            }
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<Animator>();
            _shadow = GetComponent<ProjectedSpriteShadow>();
            _crystalEye = GetComponent<CrystalEyeEnemyBehavior>();
            _colliders = GetComponentsInChildren<Collider2D>(true);
            if (!TryGetComponent(out _rb))
            {
                _rb = gameObject.AddComponent<Rigidbody2D>();
            }
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;

            ApplyArchetypeTuning(forceOverrideTimings: false);
            _rb.mass = isBoss ? 50f : 10f;
            _rb.linearDamping = 6f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            _hp = maxHp;
            _spawnPos = transform.position;
            _wanderTarget = _spawnPos;
            _baseScale = transform.localScale;
            _baseColor = _sr != null ? _sr.color : Color.white;

            if (!isBoss)
            {
                _overheadBar = GetComponent<EnemyOverheadHealthBar>();
                if (_overheadBar == null) _overheadBar = gameObject.AddComponent<EnemyOverheadHealthBar>();
                _overheadBar.Initialize(this, overheadBarHeight);
            }

            CheckpointManager.RegisterEnemy(this);
        }

        private void Start()
        {
            if (isBoss && PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsBossDefeated(BossId))
            {
                _dead = true;
                gameObject.SetActive(false);
                return;
            }

            EnsureMapShadowAttached();

            if (playEntranceOnStart && _combatState != CombatState.Spawning)
            {
                PlaySpawnEntrance(isBoss ? 1.05f : 0.68f);
            }
        }

        private void OnDisable()
        {
            ClearTelegraph();
        }

        private void OnDestroy()
        {
            ClearTelegraph();
            CheckpointManager.UnregisterEnemy(this);
        }

        private void ApplyArchetypeTuning(bool forceOverrideTimings)
        {
            if (archetype != EnemyArchetype.Auto)
            {
                _resolvedArchetype = archetype;
            }
            else if (isBoss || gameObject.name.IndexOf("Boss", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _resolvedArchetype = EnemyArchetype.BossGuardian;
            }
            else if (gameObject.name.IndexOf("CrystalEye", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _resolvedArchetype = EnemyArchetype.CrystalEye;
            }
            else if (gameObject.name.IndexOf("Bramble", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _resolvedArchetype = EnemyArchetype.BrambleStalker;
            }
            else if (gameObject.name.IndexOf("Spore", StringComparison.OrdinalIgnoreCase) >= 0 || gameObject.name.IndexOf("Wraith", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _resolvedArchetype = EnemyArchetype.SporeWispWraith;
            }
            else if (gameObject.name.IndexOf("Wolf", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _resolvedArchetype = EnemyArchetype.CorruptedWolf;
            }
            else
            {
                _resolvedArchetype = EnemyArchetype.ForestSlime;
            }

            if (_resolvedArchetype == EnemyArchetype.BossGuardian) isBoss = true;

            switch (_resolvedArchetype)
            {
                case EnemyArchetype.ForestSlime:
                    if (forceOverrideTimings || windupDuration <= 0.01f)
                    {
                        windupDuration = 0.55f;
                        activeDuration = 0.20f;
                        recoveryDuration = 0.72f;
                        attackCooldown = 1.45f;
                        hitAreaRadius = 1.22f;
                        attackRange = Mathf.Max(attackRange, 1.02f);
                    }
                    overheadBarHeight = 0.78f;
                    break;

                case EnemyArchetype.CorruptedWolf:
                    if (forceOverrideTimings || windupDuration <= 0.01f)
                    {
                        windupDuration = 0.48f;
                        activeDuration = 0.22f;
                        recoveryDuration = 0.74f;
                        attackCooldown = 1.38f;
                        lungeDistance = 2.05f;
                        lungeWidth = 0.90f;
                        attackRange = Mathf.Max(attackRange, 1.72f);
                    }
                    overheadBarHeight = 0.90f;
                    break;

                case EnemyArchetype.CrystalEye:
                    if (forceOverrideTimings || windupDuration <= 0.01f)
                    {
                        windupDuration = 0.68f;
                        activeDuration = 0.14f;
                        recoveryDuration = 0.56f;
                        attackCooldown = 2.05f;
                        attackRange = Mathf.Max(attackRange, 6.4f);
                        aggroRange = Mathf.Max(aggroRange, 8.2f);
                    }
                    overheadBarHeight = 1.05f;
                    break;

                case EnemyArchetype.BossGuardian:
                    if (forceOverrideTimings || windupDuration <= 0.01f)
                    {
                        windupDuration = 0.74f;
                        activeDuration = 0.26f;
                        recoveryDuration = 1.05f;
                        attackCooldown = 1.80f;
                        hitAreaRadius = 2.35f;
                        lungeDistance = 2.65f;
                        lungeWidth = 1.65f;
                        attackRange = Mathf.Max(attackRange, 2.15f);
                    }
                    playEntranceOnStart = true;
                    break;

                case EnemyArchetype.BrambleStalker:
                    if (forceOverrideTimings || windupDuration <= 0.01f)
                    {
                        windupDuration = 0.62f;
                        activeDuration = 0.32f;
                        recoveryDuration = 0.72f;
                        attackCooldown = 1.65f;
                        lungeDistance = 3.25f;
                        lungeWidth = 1.15f;
                        attackRange = Mathf.Max(attackRange, 2.65f);
                    }
                    overheadBarHeight = 1.40f;
                    minExpDrop = 28;
                    maxExpDrop = 44;
                    break;

                case EnemyArchetype.SporeWispWraith:
                    if (forceOverrideTimings || windupDuration <= 0.01f)
                    {
                        windupDuration = 0.68f;
                        activeDuration = 0.26f;
                        recoveryDuration = 0.80f;
                        attackCooldown = 1.95f;
                        hitAreaRadius = 1.45f;
                        lungeDistance = 4.35f;
                        lungeWidth = 1.05f;
                        attackRange = Mathf.Max(attackRange, 4.10f);
                    }
                    overheadBarHeight = 1.48f;
                    minExpDrop = 32;
                    maxExpDrop = 50;
                    break;
            }
        }

        /// <summary>
        /// Dynamically binds ProjectedSpriteShadow to the active scene's MapShadowController material
        /// so randomly spawned monsters always cast crisp, map-matched shadows (zero baked ovals!).
        /// </summary>
        public void EnsureMapShadowAttached()
        {
            if (_crystalEye != null)
            {
                // Crystal Eye manages its own floating soft oval shadow beneath the hovering body
                return;
            }
            if (_shadowBound && _shadow != null) return;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) return;

            MapShadowController ctrl = FindFirstObjectByType<MapShadowController>();
            if (ctrl == null || ctrl.castShadowMaterial == null) return;

            if (_shadow == null) _shadow = GetComponent<ProjectedSpriteShadow>();
            if (_shadow == null) _shadow = gameObject.AddComponent<ProjectedSpriteShadow>();

            float groundOff = _resolvedArchetype == EnemyArchetype.BossGuardian ? 0.04f : 0.03f;
            _shadow.Configure(
                material: ctrl.castShadowMaterial,
                computedGroundOffsetY: groundOff,
                sortingLayer: "GroundDetail",
                sortingOrder: 4,
                opacity: isBoss ? 0.92f : 0.88f,
                parallelWall: false,
                wallOffset: default,
                cleanPropMaterial: null,
                stripBakedOval: false,
                foliageDapple: false,
                groundHugger: false);
            _shadowBound = true;
        }

        /// <summary>
        /// Materializes the enemy out of a summoning rift VFX (non-colliding &amp; invulnerable until complete).
        /// </summary>
        public void PlaySpawnEntrance(float duration = 0.68f)
        {
            ClearTelegraph();
            _combatState = CombatState.Spawning;
            _spawnTotalDuration = Mathf.Max(0.35f, duration);
            _stateTimer = _spawnTotalDuration;
            _stateDuration = _spawnTotalDuration;
            _desiredVelocity = Vector2.zero;
            _knockbackVel = Vector2.zero;
            _spawnPos = transform.position;
            _wanderTarget = _spawnPos;

            SetCollidersEnabled(false);
            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            Color primary;
            Color accent;
            float vfxScale;
            switch (_resolvedArchetype)
            {
                case EnemyArchetype.ForestSlime:
                    primary = new Color(0.45f, 0.86f, 0.42f, 1f);
                    accent = new Color(0.76f, 0.44f, 1.0f, 1f);
                    vfxScale = 0.92f;
                    break;
                case EnemyArchetype.CorruptedWolf:
                    primary = new Color(0.62f, 0.24f, 0.92f, 1f);
                    accent = new Color(1.0f, 0.45f, 0.72f, 1f);
                    vfxScale = 1.12f;
                    break;
                case EnemyArchetype.CrystalEye:
                    primary = new Color(0.45f, 0.30f, 0.78f, 1f);
                    accent = new Color(0.45f, 0.88f, 0.94f, 1f);
                    vfxScale = 1.02f;
                    break;
                case EnemyArchetype.BrambleStalker:
                    primary = new Color(0.46f, 0.94f, 0.30f, 1f);
                    accent = new Color(0.64f, 0.28f, 0.88f, 1f);
                    vfxScale = 1.18f;
                    break;
                case EnemyArchetype.SporeWispWraith:
                    primary = new Color(0.32f, 0.94f, 0.82f, 1f);
                    accent = new Color(0.76f, 0.38f, 1.0f, 1f);
                    vfxScale = 1.18f;
                    break;
                default:
                    primary = new Color(0.66f, 0.28f, 1.0f, 1f);
                    accent = new Color(0.42f, 0.96f, 1.0f, 1f);
                    vfxScale = 1.75f;
                    break;
            }

            EnemyVfxFactory.SpawnSummonRiftVfx(_spawnPos + new Vector3(0f, 0.06f, 0f), _spawnTotalDuration + 0.14f, primary, accent, vfxScale);

            if (_sr != null)
            {
                Color c = _baseColor;
                c.a = 0f;
                _sr.color = c;
            }
            if (_shadow != null) _shadow.enabled = false;
            transform.localScale = _baseScale * 0.55f;
            PlayFirstValidAnim("idle");
        }

        private void Update()
        {
            if (_dead)
            {
                _desiredVelocity = Vector2.zero;
                return;
            }

            if (SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying)
            {
                if (_combatState == CombatState.Windup || _combatState == CombatState.ActiveStrike)
                {
                    CancelAttackToIdle();
                }
                _desiredVelocity = Vector2.zero;
                _knockbackVel = Vector2.zero;
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                PlayFirstValidAnim("idle");
                return;
            }

            float dt = Time.deltaTime;
            if (_attackCooldownTimer > 0f) _attackCooldownTimer -= dt;
            if (_inCombatTimer > 0f) _inCombatTimer -= dt;

            if (_combatState == CombatState.Spawning)
            {
                UpdateSpawningState(dt);
                return;
            }

            if (_hitStunTimer > 0f)
            {
                _hitStunTimer -= dt;
                if (_sr != null && _combatState != CombatState.Windup)
                {
                    _sr.color = _hitStunTimer > 0f ? new Color(1f, 0.48f, 0.48f, 1f) : _baseColor;
                }
            }

            if (_knockbackVel.sqrMagnitude > 0.01f)
            {
                _knockbackVel = Vector2.MoveTowards(_knockbackVel, Vector2.zero, 20f * dt);
                // Knockback pushes normal enemies during Idle/Chase/Recovery, never cancels Boss hyper-armor windup!
                if (_combatState == CombatState.IdleOrChase || _combatState == CombatState.Recovery)
                {
                    _desiredVelocity = Vector2.zero;
                    return;
                }
            }

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead)
            {
                if (_combatState == CombatState.Windup || _combatState == CombatState.ActiveStrike)
                {
                    CancelAttackToIdle();
                }
                _desiredVelocity = Vector2.zero;
                PlayFirstValidAnim("idle");
                return;
            }

            if (_crystalEye != null)
            {
                _desiredVelocity = _crystalEye.TickCrystalEye(player, dt, _combatState == CombatState.Spawning, _hitStunTimer > 0f, _knockbackVel);
                if (_combatState == CombatState.Spawning)
                {
                    UpdateSpawningState(dt);
                }
                return;
            }

            switch (_combatState)
            {
                case CombatState.IdleOrChase:
                    UpdateIdleOrChase(player, dt);
                    break;
                case CombatState.Windup:
                    UpdateWindup(player, dt);
                    break;
                case CombatState.ActiveStrike:
                    UpdateActiveStrike(player, dt);
                    break;
                case CombatState.Recovery:
                    UpdateRecovery(dt);
                    break;
            }
        }

        private void UpdateSpawningState(float dt)
        {
            _stateTimer -= dt;
            float t = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.05f, _spawnTotalDuration));
            float ease = 1f - (1f - t) * (1f - t);

            // Rise & materialize out of the summoning portal
            float scaleF = Mathf.Lerp(0.55f, 1.0f, ease);
            transform.localScale = _baseScale * scaleF;
            transform.position = _spawnPos + new Vector3(0f, Mathf.Lerp(-0.20f, 0f, ease), 0f);

            if (_sr != null)
            {
                Color c = Color.Lerp(new Color(0.75f, 0.55f, 1.0f, 1f), _baseColor, t);
                c.a = Mathf.Clamp01((t - 0.12f) / 0.72f);
                _sr.color = c;
            }

            if (_stateTimer <= 0f)
            {
                _combatState = CombatState.IdleOrChase;
                transform.position = _spawnPos;
                transform.localScale = _baseScale;
                if (_sr != null) _sr.color = _baseColor;
                SetCollidersEnabled(true);
                EnsureMapShadowAttached();
                if (_shadow != null)
                {
                    _shadow.enabled = true;
                    _shadow.RefreshProperties(force: true);
                }
                _attackCooldownTimer = 0.45f; // Brief grace beat before first aggro attack
            }
        }

        private void UpdateIdleOrChase(ArenPlayerController player, float dt)
        {
            Vector2 toPlayer = player.transform.position - transform.position;
            float dist = toPlayer.magnitude;

            if (dist <= aggroRange)
            {
                _inCombatTimer = 4.0f;
                if (!isBoss && Mathf.Abs(toPlayer.x) > 0.08f)
                {
                    _sr.flipX = toPlayer.x < 0f;
                }

                if (dist <= attackRange && _attackCooldownTimer <= 0f)
                {
                    BeginWindup(player);
                    return;
                }

                if (dist <= attackRange * 0.86f)
                {
                    // Circle / hold stance briefly while cooldown ticks instead of vibrating on top of Aren
                    _desiredVelocity = Vector2.zero;
                    PlayFirstValidAnim("idle");
                }
                else
                {
                    _desiredVelocity = toPlayer.normalized * moveSpeed;
                    PlayFirstValidAnim("move", "run", "idle");
                }
            }
            else
            {
                // Gentle patrol wander around spawn home (regular monsters feel alive in the world!)
                if (!isBoss)
                {
                    UpdateAmbientWander(dt);
                }
                else
                {
                    Vector2 toHome = _spawnPos - transform.position;
                    if (toHome.magnitude > 0.35f)
                    {
                        _desiredVelocity = toHome.normalized * (moveSpeed * 0.65f);
                        PlayFirstValidAnim("idle");
                    }
                    else
                    {
                        _desiredVelocity = Vector2.zero;
                        PlayFirstValidAnim("idle");
                    }
                }
            }
        }

        private void UpdateAmbientWander(float dt)
        {
            Vector2 toTarget = _wanderTarget - (Vector2)transform.position;
            if (toTarget.magnitude <= 0.25f)
            {
                _desiredVelocity = Vector2.zero;
                PlayFirstValidAnim("idle");
                _wanderPauseTimer -= dt;
                if (_wanderPauseTimer <= 0f)
                {
                    _wanderPauseTimer = UnityEngine.Random.Range(1.4f, 3.2f);
                    Vector2 offset = UnityEngine.Random.insideUnitCircle * 1.85f;
                    _wanderTarget = (Vector2)_spawnPos + offset;
                }
            }
            else
            {
                if (Mathf.Abs(toTarget.x) > 0.06f) _sr.flipX = toTarget.x < 0f;
                _desiredVelocity = toTarget.normalized * (moveSpeed * 0.45f);
                PlayFirstValidAnim("move", "run", "idle");
            }
        }

        private void BeginWindup(ArenPlayerController player)
        {
            _combatState = CombatState.Windup;
            _strikeResolved = false;
            _desiredVelocity = Vector2.zero;
            _inCombatTimer = 5.0f;

            Vector2 toPlayer = player.transform.position - transform.position;
            _lockedAttackDir = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : (_sr.flipX ? Vector2.left : Vector2.right);
            _lockedAttackOrigin = transform.position + new Vector3(0f, 0.06f, 0f);

            if (!isBoss && Mathf.Abs(_lockedAttackDir.x) > 0.05f)
            {
                _sr.flipX = _lockedAttackDir.x < 0f;
            }

            // Boss alternates between Colossal Ground Slam AoE and Wide Runic Cleave Sweep!
            _isBossCleaveTurn = (_resolvedArchetype == EnemyArchetype.BossGuardian) && ((_bossAttackIndex % 2) == 1);
            if (_resolvedArchetype == EnemyArchetype.BossGuardian) _bossAttackIndex++;

            float dur = _isBossCleaveTurn ? Mathf.Max(0.54f, windupDuration * 0.84f) : windupDuration;
            _stateDuration = dur;
            _stateTimer = dur;

            ClearTelegraph();

            if (_resolvedArchetype == EnemyArchetype.ForestSlime)
            {
                _activeTelegraph = EnemyVfxFactory.SpawnTelegraph(
                    transform, EnemyTelegraphShape.Circle, _lockedAttackOrigin, _lockedAttackDir,
                    hitAreaRadius, hitAreaRadius * 2f, dur, new Color(0.95f, 0.30f, 0.46f, 1f));
                PlayFirstValidAnim("attack", "idle");
            }
            else if (_resolvedArchetype == EnemyArchetype.CorruptedWolf)
            {
                _activeTelegraph = EnemyVfxFactory.SpawnTelegraph(
                    transform, EnemyTelegraphShape.LungeLane, _lockedAttackOrigin, _lockedAttackDir,
                    lungeDistance, lungeWidth, dur, new Color(1.0f, 0.28f, 0.44f, 1f));
                PlayFirstValidAnim("idle");
            }
            else if (_resolvedArchetype == EnemyArchetype.BrambleStalker)
            {
                _activeTelegraph = EnemyVfxFactory.SpawnTelegraph(
                    transform, EnemyTelegraphShape.LungeLane, _lockedAttackOrigin, _lockedAttackDir,
                    lungeDistance, lungeWidth, dur, new Color(0.56f, 0.98f, 0.28f, 1f));
            }
            else if (_resolvedArchetype == EnemyArchetype.SporeWispWraith)
            {
                _activeTelegraph = EnemyVfxFactory.SpawnTelegraph(
                    transform, EnemyTelegraphShape.LungeLane, _lockedAttackOrigin, _lockedAttackDir,
                    lungeDistance, lungeWidth, dur, new Color(0.46f, 0.96f, 0.86f, 1f));
            }
            else
            {
                // Boss Guardian telegraph (AoE Runic Slam OR Directional Arcane Cleave)
                if (_isBossCleaveTurn)
                {
                    _activeTelegraph = EnemyVfxFactory.SpawnTelegraph(
                        transform, EnemyTelegraphShape.LungeLane, _lockedAttackOrigin, _lockedAttackDir,
                        lungeDistance, lungeWidth, dur, new Color(0.86f, 0.28f, 1.0f, 1f));
                }
                else
                {
                    _activeTelegraph = EnemyVfxFactory.SpawnTelegraph(
                        transform, EnemyTelegraphShape.Circle, _lockedAttackOrigin, _lockedAttackDir,
                        hitAreaRadius, hitAreaRadius * 2f, dur, new Color(0.92f, 0.24f, 0.56f, 1f));
                }
                PlayFirstValidAnim("slam_attack", "attack");
            }
        }

        private void UpdateWindup(ArenPlayerController player, float dt)
        {
            _stateTimer -= dt;
            float progress = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.05f, _stateDuration));

            // Allow gentle tracking only in the FIRST 42% of windup — then LOCK aim completely so Aren can genuinely dodge!
            if (progress < 0.42f && (_resolvedArchetype == EnemyArchetype.CorruptedWolf || _resolvedArchetype == EnemyArchetype.BrambleStalker || _resolvedArchetype == EnemyArchetype.SporeWispWraith || _isBossCleaveTurn))
            {
                Vector2 toPlayer = player.transform.position - transform.position;
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    _lockedAttackDir = toPlayer.normalized;
                    if (!isBoss && Mathf.Abs(_lockedAttackDir.x) > 0.05f) _sr.flipX = _lockedAttackDir.x < 0f;
                    if (_activeTelegraph != null) _activeTelegraph.UpdateAim(transform.position + new Vector3(0f, 0.06f, 0f), _lockedAttackDir);
                }
            }

            // Crisp anticipation squash & glowing warning tint (keeps area constant, never exceeds 3Hz flash!)
            if (_sr != null)
            {
                Color warnTint = _resolvedArchetype == EnemyArchetype.BossGuardian
                    ? new Color(1.0f, 0.84f, 1.0f, 1f)
                    : new Color(1.0f, 0.72f, 0.72f, 1f);
                _sr.color = Color.Lerp(_baseColor, warnTint, progress * 0.75f);
            }

            float squash = Mathf.Sin(progress * Mathf.PI * 0.5f) * (_resolvedArchetype == EnemyArchetype.BossGuardian ? 0.07f : 0.12f);
            transform.localScale = new Vector3(_baseScale.x * (1f + squash), _baseScale.y * (1f - squash), _baseScale.z);

            if (_stateTimer <= 0f)
            {
                BeginActiveStrike();
            }
        }

        private void BeginActiveStrike()
        {
            _combatState = CombatState.ActiveStrike;
            _stateDuration = Mathf.Max(0.14f, activeDuration);
            _stateTimer = _stateDuration;
            _strikeResolved = false;
            _lockedAttackOrigin = transform.position + new Vector3(0f, 0.06f, 0f);
            ClearTelegraph();

            if (_sr != null) _sr.color = _baseColor;
            // Snappy stretch pop on attack release
            transform.localScale = new Vector3(_baseScale.x * 0.92f, _baseScale.y * 1.10f, _baseScale.z);

            if (_resolvedArchetype == EnemyArchetype.ForestSlime)
            {
                PlayFirstValidAnim("attack", "idle");
                EnemyVfxFactory.SpawnSlimeBurstVfx(transform.position, hitAreaRadius);
                GameAudioManager.Instance?.PlaySlash(0);
                EvaluateAoEStrike(transform.position, hitAreaRadius, attackDamage, 5.2f);
                _strikeResolved = true;
            }
            else if (_resolvedArchetype == EnemyArchetype.CorruptedWolf)
            {
                PlayFirstValidAnim("attack", "run");
                // Explosive predatory lunge forward along locked vector!
                _desiredVelocity = _lockedAttackDir * (lungeDistance / Mathf.Max(0.12f, _stateDuration));
                EnemyVfxFactory.SpawnWolfClawVfx(transform.position, _lockedAttackDir, lungeDistance);
                GameAudioManager.Instance?.PlaySlash(1);
            }
            else if (_resolvedArchetype == EnemyArchetype.BrambleStalker || _resolvedArchetype == EnemyArchetype.SporeWispWraith)
            {
                // Dispatch bespoke Chapter 2 forest monster skill VFX & hitboxes (Thorn Spike Eruption / Spore Nova Orb!)
                OnCustomArchetypeSkillCast?.Invoke(_resolvedArchetype, _lockedAttackOrigin, _lockedAttackDir, lungeDistance, lungeWidth, attackDamage);
                _strikeResolved = true;
            }
            else
            {
                PlayFirstValidAnim("slam_attack", "attack");
                if (_isBossCleaveTurn)
                {
                    EnemyVfxFactory.SpawnBossCleaveVfx(transform.position, _lockedAttackDir, lungeDistance, lungeWidth);
                    GameAudioManager.Instance?.PlaySlash(2);
                    EvaluateLaneStrike(_lockedAttackOrigin, _lockedAttackDir, lungeDistance, lungeWidth, Mathf.RoundToInt(attackDamage * 0.9f), 6.2f);
                }
                else
                {
                    EnemyVfxFactory.SpawnBossShockwaveVfx(transform.position, hitAreaRadius);
                    GameAudioManager.Instance?.PlayCombatHit(isHeavyOrCrit: true);
                    EvaluateAoEStrike(transform.position, hitAreaRadius, attackDamage, 7.4f);
                }
                _strikeResolved = true;
            }
        }

        private void UpdateActiveStrike(ArenPlayerController player, float dt)
        {
            _stateTimer -= dt;
            float t = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.05f, _stateDuration));

            // Ease scale back smoothly toward base scale
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Mathf.Clamp01(dt * 14f));

            // Corrupted Wolf checks live lunge collision smoothly while lunging through the lane
            if (_resolvedArchetype == EnemyArchetype.CorruptedWolf && !_strikeResolved)
            {
                if (EvaluateWolfLungeHit(player))
                {
                    _strikeResolved = true;
                }
            }

            if (t > 0.72f)
            {
                _desiredVelocity = Vector2.Lerp(_desiredVelocity, Vector2.zero, Mathf.Clamp01(dt * 18f));
            }

            if (_stateTimer <= 0f)
            {
                _combatState = CombatState.Recovery;
                _stateDuration = recoveryDuration;
                _stateTimer = recoveryDuration;
                _attackCooldownTimer = attackCooldown;
                _desiredVelocity = Vector2.zero;
                transform.localScale = _baseScale;
                PlayFirstValidAnim("idle");
            }
        }

        private void UpdateRecovery(float dt)
        {
            _stateTimer -= dt;
            _desiredVelocity = Vector2.zero;
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Mathf.Clamp01(dt * 14f));

            if (_stateTimer <= 0f)
            {
                transform.localScale = _baseScale;
                _combatState = CombatState.IdleOrChase;
            }
        }

        private void EvaluateAoEStrike(Vector3 center, float radius, int dmg, float knockback)
        {
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead) return;

            Vector2 delta = (Vector2)(player.transform.position - center);
            // Generous top-down ellipse check matching the visible ground telegraph!
            Vector2 scaledDelta = new Vector2(delta.x, delta.y / 0.85f);
            if (scaledDelta.magnitude <= radius + 0.12f)
            {
                Vector2 pushDir = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector2.down;
                player.TakeDamage(dmg, pushDir * knockback);
            }
        }

        private void EvaluateLaneStrike(Vector3 origin, Vector2 dir, float length, float width, int dmg, float knockback)
        {
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead) return;

            Vector2 d = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            Vector2 perp = new Vector2(-d.y, d.x);
            Vector2 rel = (Vector2)(player.transform.position - origin);
            float forward = Vector2.Dot(rel, d);
            float lateral = Mathf.Abs(Vector2.Dot(rel, perp));

            if (forward >= -0.25f && forward <= length + 0.20f && lateral <= width * 0.55f)
            {
                player.TakeDamage(dmg, d * knockback);
            }
        }

        private bool EvaluateWolfLungeHit(ArenPlayerController player)
        {
            if (player == null || player.IsDead) return false;
            Vector2 rel = (Vector2)(player.transform.position - transform.position);
            if (rel.magnitude <= 0.78f)
            {
                Vector2 push = _lockedAttackDir.sqrMagnitude > 0.001f ? _lockedAttackDir : rel.normalized;
                player.TakeDamage(attackDamage, push * 5.6f);
                return true;
            }
            return false;
        }

        private void CancelAttackToIdle()
        {
            ClearTelegraph();
            _combatState = CombatState.IdleOrChase;
            _desiredVelocity = Vector2.zero;
            transform.localScale = _baseScale;
            if (_sr != null) _sr.color = _baseColor;
        }

        private void ClearTelegraph()
        {
            if (_activeTelegraph != null)
            {
                _activeTelegraph.CancelAndDestroy();
                _activeTelegraph = null;
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;
            _rb.linearVelocity = (_dead || _combatState == CombatState.Spawning || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying)
                ? Vector2.zero
                : (_desiredVelocity + _knockbackVel);
        }

        /// <summary>
        /// Safely pushes non-boss enemies standing near the Sword Altar outside the sacred dais perimeter
        /// during the Act 3 resonance shockwave so Aren never gets cheap-shotted when cutscene ends.
        /// </summary>
        public void PushAwayFromCutsceneShockwave(Vector3 origin, float minSafeDistance)
        {
            if (_dead || isBoss) return;
            Vector2 delta = (Vector2)(transform.position - origin);
            float dist = delta.magnitude;
            if (dist >= minSafeDistance) return;

            CancelAttackToIdle();
            Vector2 dir = dist > 0.05f ? (delta / dist) : Vector2.left;
            Vector2 target = (Vector2)origin + dir * minSafeDistance;
            target.x = Mathf.Clamp(target.x, -15.5f, 15.5f);
            target.y = Mathf.Clamp(target.y, -10.5f, 9.5f);

            transform.position = new Vector3(target.x, target.y, transform.position.z);
            _spawnPos = transform.position;
            _wanderTarget = _spawnPos;
            _desiredVelocity = Vector2.zero;
            _knockbackVel = Vector2.zero;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            _attackCooldownTimer = Mathf.Max(_attackCooldownTimer, 1.35f);
            _hitStunTimer = 0.25f;
        }

        public void TakeDamage(int amount, Vector2 knockbackImpulse, bool isHeavyOrCrit = false)
        {
            if (_dead || _combatState == CombatState.Spawning) return;

            int appliedDamage = Mathf.Max(1, amount);
            if (_maxSingleHitDamage > 0) appliedDamage = Mathf.Min(appliedDamage, _maxSingleHitDamage);
            _hp = Mathf.Max(0, _hp - appliedDamage);
            _hitStunTimer = 0.16f;
            _inCombatTimer = 6.0f;

            if (_overheadBar != null)
            {
                _overheadBar.NotifyDamaged(maxHp > 0 ? (float)_hp / maxHp : 0f);
            }

            // Heavy/crit strikes interrupt regular enemy windup cleanly; normal hits keep attack momentum fair
            if (!isBoss && isHeavyOrCrit && _combatState == CombatState.Windup)
            {
                CancelAttackToIdle();
                _attackCooldownTimer = 0.55f;
            }

            if (_sr != null) _sr.color = new Color(1f, 0.4f, 0.4f, 1f);
            // Snap scale to authoritative _baseScale before TriggerHit so EnemyCombatJuice never caches windup squash!
            transform.localScale = _baseScale;
            _knockbackVel = isBoss ? knockbackImpulse * 0.25f : knockbackImpulse;
            EnemyCombatJuice.TriggerHit(this, _sr, appliedDamage, knockbackImpulse, isBoss, isHeavyOrCrit);
            if (_crystalEye != null)
            {
                _crystalEye.NotifyDamaged(isHeavyOrCrit);
            }
            else if (_combatState != CombatState.Windup && _combatState != CombatState.ActiveStrike)
            {
                PlayFirstValidAnim("hit", "idle");
            }

            if (_hp <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            _dead = true;
            ClearTelegraph();

            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.RegisterMonsterDefeated();
                if (isBoss)
                {
                    PlayerProgressState.Instance.MarkBossDefeated(BossId);
                }
            }

            SpawnDeathDrops();
            SetCollidersEnabled(false);

            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.simulated = false;
            }
            if (_anim != null) _anim.enabled = false;
            if (_shadow != null)
            {
                _shadow.enabled = false;
                _shadow.RefreshProperties(false);
            }

            GameAudioManager.Instance?.PlayEnemyDeath(gameObject.name, isBoss);
            Chapter1QuestDriver.NotifyEnemyDefeated(this);
            OnEnemyDefeated?.Invoke(this);

            if (_crystalEye != null)
            {
                _crystalEye.PlayDeathShatter(() =>
                {
                    if (_destroyOnDeath || isBoss) Destroy(gameObject);
                    else gameObject.SetActive(false);
                });
                enabled = false;
                return;
            }

            bool shouldDestroy = isBoss || _destroyOnDeath;
            EnemyCombatJuice.TriggerDeathBeat(this, _sr, isBoss, 0.30f, destroyOnComplete: shouldDestroy);
            enabled = false;
        }

        public void RespawnAtHome()
        {
            if (_destroyOnDeath)
            {
                // Spawner-owned enemies are refreshed by RandomEnemySpawner on checkpoint rest
                return;
            }

            if (isBoss && PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsBossDefeated(BossId))
            {
                gameObject.SetActive(false);
                return;
            }

            ClearTelegraph();
            _dead = false;
            _hp = maxHp;
            _hitStunTimer = 0f;
            _attackCooldownTimer = 0.4f;
            _inCombatTimer = 0f;
            _knockbackVel = Vector2.zero;
            _desiredVelocity = Vector2.zero;
            _currentAnim = null;
            _combatState = CombatState.IdleOrChase;

            transform.position = _spawnPos;
            transform.localScale = _baseScale;
            if (_sr != null)
            {
                _sr.color = _baseColor;
                _sr.flipX = false;
            }
            SetCollidersEnabled(true);
            if (_rb != null)
            {
                _rb.simulated = true;
                _rb.linearVelocity = Vector2.zero;
            }
            if (_anim != null) _anim.enabled = true;
            if (_overheadBar != null) _overheadBar.ResetFull();

            enabled = true;
            gameObject.SetActive(true);
            if (_crystalEye != null) _crystalEye.ResetOnRespawn();
            EnsureMapShadowAttached();
            PlaySpawnEntrance(isBoss ? 1.05f : 0.65f);
        }

        private void SetCollidersEnabled(bool state)
        {
            if (_colliders == null) return;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null) _colliders[i].enabled = state;
            }
        }

        private void SpawnDeathDrops()
        {
            PlayerProgressState stats = PlayerProgressState.Instance;
            int lo = Mathf.Max(1, Mathf.Min(minExpDrop, maxExpDrop));
            int hi = Mathf.Max(lo, maxExpDrop);
            int mid = (lo + hi) / 2;

            if (isBoss)
            {
                for (int i = 0; i < 3; i++)
                {
                    int bossOrbExp = UnityEngine.Random.Range(mid, hi + 1);
                    PickupOrb.Spawn(PickupOrbType.Exp, transform.position, bossOrbExp);
                }
            }
            else
            {
                int expAmt = maxHp >= 70
                    ? UnityEngine.Random.Range(mid, hi + 1)
                    : UnityEngine.Random.Range(lo, Mathf.Max(lo, mid) + 1);
                PickupOrb.Spawn(PickupOrbType.Exp, transform.position, expAmt);
            }

            float hpRatio = stats.MaxHP > 0 ? (float)stats.CurrentHp / stats.MaxHP : 1f;
            float hpDropChance = baseHpOrbDropChance + stats.BonusDropChance + (hpRatio < lowHpPityThreshold ? lowHpPityDropBonus : 0f);
            if (UnityEngine.Random.value < Mathf.Clamp01(hpDropChance))
            {
                PickupOrb.Spawn(PickupOrbType.Hp, transform.position, 0);
            }

            EnemyLootSystem.GrantLootForEnemyDefeat(this);
        }

        private void PlayFirstValidAnim(params string[] candidateNames)
        {
            if (_anim == null || !_anim.isActiveAndEnabled) return;

            for (int i = 0; i < candidateNames.Length; i++)
            {
                string stateName = candidateNames[i];
                if (!HasAnimState(stateName)) continue;

                if (_currentAnim != stateName || stateName == "hit" || stateName == "attack" || stateName == "slam_attack")
                {
                    _currentAnim = stateName;
                    _anim.Play(stateName, 0, 0f);
                }
                return;
            }
        }

        private bool HasAnimState(string stateName)
        {
            if (_animStateCache.TryGetValue(stateName, out bool exists)) return exists;
            exists = _anim.HasState(0, Animator.StringToHash(stateName));
            _animStateCache[stateName] = exists;
            return exists;
        }
    }
}
