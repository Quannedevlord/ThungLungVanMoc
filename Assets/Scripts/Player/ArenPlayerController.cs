using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using ThungLungVanMoc.Systems.MiniBoss;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Player
{
    /// <summary>
    /// Controller chinh cho nhan vat Aren (RPG top-down 8 huong, dash, tuong tac, tan cong bang kiem).
    /// - Luon khoa vu khi cho toi khi nguoi choi qua Map 1B va nhat thanh Kiem Co tai Be Kiem ([E] Rut Kiem Co).
    /// - Dong bo toc do animation 6-frame Run (Contact A -> Down -> Passing -> Contact B -> Down -> Passing) voi van toc thuc,
    ///   them accel/decel 0.065s-0.070s co trong luong, chong nhay huong cheo/ngang, va ban bui chan dung frame Contact.
    /// - Giu nguyen 4-hit alternating combo &amp; 3-phase attack timing (Windup -> Snap Active -> Follow-through Hold).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(ArenHybridEquipment))]
    public class ArenPlayerController : MonoBehaviour
    {
        public static ArenPlayerController Instance { get; private set; }
        public static event System.Action<int, string> OnActiveSkillRequested;

        private enum AnimState { Idle, Walk, Sprint, Roll, Attack }

        [Header("RPG Movement & Sprint")]
        [SerializeField] private float moveSpeed = 4.0f;
        [SerializeField] private float sprintSpeedMultiplier = 1.4f;
        [SerializeField] private float sprintAnimSpeedMultiplier = 1.15f;
        [SerializeField] private float accelTime = 0.065f;
        [SerializeField] private float decelTime = 0.070f;
        [SerializeField] private float baseRunFps = 10.5f;
        [SerializeField] private float baseSprintFps = 13.5f;
        [SerializeField] private float idleFps = 5.8f;

        [Header("Dodge Roll (Space)")]
        [SerializeField] private Key dashKey = Key.Space;
        [SerializeField] private float dashSpeed = 7.2f;
        [SerializeField] private float dashDuration = 0.30f;
        [SerializeField] private float dashCooldown = 0.55f;
        [SerializeField] private float dashIFrames = 0.24f;
        [SerializeField, Range(0.80f, 1.0f)] private float dashBodyAlpha = 1.0f;
        [SerializeField] private bool spawnRollAfterimages = false;

        [Header("3-Hit Melee Combo & Micro-Lunge")]
        [SerializeField] private float attackDuration = 0.28f;
        [SerializeField] private float hit1LungeDistance = 0.21f;
        [SerializeField] private float hit2LungeDistance = 0.21f;
        [SerializeField] private float hit3LungeDistance = 0.48f;
        [SerializeField] private float comboStepWindow = 1.50f;
        [SerializeField] private float hurtIFrames = 0.60f;
        [SerializeField] private float attackRange = 1.15f;
        [SerializeField] private int attackDamage = 15;
        [SerializeField, Range(0f, 1f)] private float baseCritChance = 0.06f;
        [SerializeField] private float attackKnockback = 5.5f;
        [SerializeField] private float interactRadius = 1.35f;

        [Header("Death & Respawn")]
        [SerializeField] private float deathLockDuration = 0.80f;
        [SerializeField] private string fallbackRespawnScene = "Map1A_MocKhe";

        [Header("Ancient Sword Unlock Visuals (Chi bat sau khi nhat kiem o Map 1B)")]
        [SerializeField] private Sprite ancientSwordSprite;
        [SerializeField] private Sprite ancientSlashFxSprite;

        private Rigidbody2D _rb;
        private ArenHybridEquipment _equipment;
        private ProjectedSpriteShadow _bodyShadow;
        private ArenChibiVisuals _visuals;
        private ArenSkillController _skills;
        private int _comboSwingIndex;
        private int _activeComboStep;
        private float _comboResetTimer;
        private bool _currentSwingHeavy;
        private bool _queuedNextAttack;
        private Vector2 _currentAttackDir = Vector2.down;

        private InputAction _moveAction;
        private InputAction _sprintAction;
        private InputAction _attackAction;
        private InputAction _interactAction;
        private InputAction _dashAction;
        private InputAction _skillQAction;
        private InputAction _skillRAction;
        private InputAction _skillCAction;

        private Vector2 _moveInput;
        private bool _isSprinting;
        private bool _isRolling;
        private bool _isInvulnerable;
        private float _rollElapsed;
        private Vector2 _rollDir = Vector2.down;
        private float _rollAfterimageTimer;
        private float _currentSpeedMult = 1.0f;
        private float _externalSlowMult = 1.0f;
        private float _externalSlowTimer;
        private Vector2 _smoothedVelocity;
        private Vector2 _prevMoveDir;
        private Vector2 _facingVector = Vector2.down;
        private int _facingDir; // 0 = Down, 1 = Side (Right mirrored for Left), 2 = Up
        private bool _flipX;

        // Collision-safe attack micro-lunge state
        private float _lungeRemainingDist;
        private float _lungeTotalDist;
        private float _lungeTimer;
        private float _lungeDuration = 0.09f;
        private Vector2 _lungeDir;
        private readonly RaycastHit2D[] _lungeHits = new RaycastHit2D[4];

        private AnimState _state = AnimState.Idle;
        private float _stateTimer;
        private float _frameTimer;
        private int _animSubIndex;
        private int _lastDustSubIndex = -1;
        private float _dashCooldownTimer;
        private bool _attackHitTriggered;
        private float _hitFlashTimer;
        private float _invulnTimer;
        private Vector2 _knockbackVelocity;
        private readonly HashSet<Collider2D> _hitThisSwing = new HashSet<Collider2D>();
        private readonly HashSet<int> _hitTargetIdsThisSwing = new HashSet<int>();

        // Death / Respawn state
        private bool _isDead;
        private bool _isRespawning;
        private float _deathTimer;
        private string _lastSpawnMarkerName;
        private Vector3 _sceneStartPos;
        private bool _useRespawnWorldPos;
        private Vector3 _respawnWorldPos;

        public bool IsDead => _isDead;
        public bool IsRolling => _isRolling;
        public bool IsHurtStunned => _hitFlashTimer > 0.01f && _knockbackVelocity.sqrMagnitude > 2.0f;
        public bool IsHazardTraversing => _isRolling || (_skills != null && (_skills.HasSkillIFrames || _skills.IsLeaping));
        public bool IsExternallySlowed => _externalSlowTimer > 0f && _externalSlowMult < 0.99f;
        public float ExternalSlowMultiplier => _externalSlowTimer > 0f ? _externalSlowMult : 1.0f;
        public int BaseAttackDamage => attackDamage;
        public float BaseCritChance => baseCritChance;
        public ArenSkillController Skills => _skills;

        /// <summary>
        /// Disables ONLY basic sword attacks and active skills while keeping movement and Roll fully responsive
        /// (e.g., unarmed Map 1B Dodge Trial).
        /// </summary>
        public bool ExternalAttackLocked { get; set; }

        /// <summary>
        /// Temporarily suppresses movement, sprint, Roll, attack, active skills, and world interact
        /// (e.g., Map 1B Sword Pull rhythm mini-game).
        /// </summary>
        public bool ExternalMovementAndRollLocked { get; set; }

        /// <summary>
        /// Zeroes active movement &amp; knockback velocity immediately without touching attack/roll state.
        /// </summary>
        public void StopImmediateMovement()
        {
            _smoothedVelocity = Vector2.zero;
            _knockbackVelocity = Vector2.zero;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }

        /// <summary>
        /// Optional local death interceptor (returns true if the active scene handles respawn locally instead of
        /// kicking Aren back to a checkpoint scene).
        /// </summary>
        public System.Func<bool> OnCustomDeathHandler { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance()
        {
            Instance = null;
            OnActiveSkillRequested = null;
        }

        public static void ClearInstanceReference(ArenPlayerController target)
        {
            if (Instance == target) Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent != null)
            {
                transform.SetParent(null, worldPositionStays: true);
            }
            DontDestroyOnLoad(gameObject);

            _rb = GetComponent<Rigidbody2D>();
            _equipment = GetComponent<ArenHybridEquipment>();
            _bodyShadow = GetComponentInChildren<ProjectedSpriteShadow>(true);
            _visuals = GetComponent<ArenChibiVisuals>();
            if (_visuals == null)
            {
                _visuals = gameObject.AddComponent<ArenChibiVisuals>();
            }
            _skills = GetComponent<ArenSkillController>();
            if (_skills == null)
            {
                _skills = gameObject.AddComponent<ArenSkillController>();
            }

            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            BuildInputActions();
            SyncSwordVisual();
            if (!_visuals.IsSmoothActive)
            {
                _equipment.ApplyFrame(0, false);
            }
        }

        private void OnEnable()
        {
            EnableInputActions(true);
            SceneManager.sceneLoaded += HandleSceneLoaded;
            PlayerProgressState.Instance.OnSwordAcquired += HandleSwordAcquired;
            SyncSwordVisual();
        }

        private void OnDisable()
        {
            ResetTransientStates();
            EnableInputActions(false);
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired -= HandleSwordAcquired;
            }
        }

        private void OnDestroy()
        {
            ResetTransientStates();
            if (Instance == this) Instance = null;
        }

        private void ResetTransientStates()
        {
            _isSprinting = false;
            _isRolling = false;
            _isInvulnerable = false;
            _invulnTimer = 0f;
            _hitFlashTimer = 0f;
            _rollElapsed = 0f;
            _currentSpeedMult = 1.0f;
            _lungeRemainingDist = 0f;
            _lungeTimer = 0f;
            _queuedNextAttack = false;
            _externalSlowMult = 1.0f;
            _externalSlowTimer = 0f;
            SetBodyTint(Color.white);
            _visuals?.SetVisualAlpha(1f);
        }

        private void Start()
        {
            SyncSwordVisual();
            MoveToPendingSpawnIfNeeded();
            _sceneStartPos = transform.position;
            RefreshBodyShadow();
            if (GameSaveSystem.IsGameplayScene(SceneManager.GetActiveScene().name))
            {
                GameSaveSystem.SaveCurrentProgress();
            }
        }

        private void Update()
        {
            if (_isDead)
            {
                if (_isRespawning) return;
                _deathTimer -= Time.deltaTime;
                if (_deathTimer <= 0f)
                {
                    CompleteRespawn();
                }
                return;
            }

            // Suppress all combat, rolling, movement & interact inputs while unified ESC menu, NPC dialogue, Save Slot menu or Cutscene is open
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen || ParchmentDiaryModalHud.IsOpen || ThungLungVanMoc.SakuraSanctuary.ScenicViewpointInteractable.IsViewing || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying)
            {
                _moveInput = Vector2.zero;
                _isSprinting = false;
                _queuedNextAttack = false;
                return;
            }

            if (ExternalMovementAndRollLocked)
            {
                _moveInput = Vector2.zero;
                _isSprinting = false;
                _queuedNextAttack = false;
                if (_dashCooldownTimer > 0f) _dashCooldownTimer -= Time.deltaTime;
                if (_invulnTimer > 0f)
                {
                    _invulnTimer -= Time.deltaTime;
                    if (_invulnTimer <= 0f && !_isRolling) _isInvulnerable = false;
                }
                if (_hitFlashTimer > 0f)
                {
                    _hitFlashTimer -= Time.deltaTime;
                    SetBodyTint(_hitFlashTimer > 0f ? new Color(1f, 0.72f, 0.72f, 1f) : Color.white);
                }
                if (_visuals != null) _visuals.SetVisualAlpha(1f);
                UpdateAnimationState(Time.deltaTime);
                return;
            }

            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= Time.deltaTime;
            if (_invulnTimer > 0f)
            {
                _invulnTimer -= Time.deltaTime;
                if (_invulnTimer <= 0f && !_isRolling) _isInvulnerable = false;
            }
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= Time.deltaTime;
                if (_comboResetTimer <= 0f) _comboSwingIndex = 0;
            }
            if (_externalSlowTimer > 0f)
            {
                _externalSlowTimer -= Time.deltaTime;
                if (_externalSlowTimer <= 0f)
                {
                    _externalSlowTimer = 0f;
                    _externalSlowMult = 1.0f;
                    if (_hitFlashTimer <= 0f) SetBodyTint(Color.white);
                }
            }

            // Distinct player hurt feedback: brief white-warm pop (0.06s) + crisp i-frame blink (separate from enemy solid red!)
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                SetBodyTint(_hitFlashTimer > 0f
                    ? new Color(1f, 0.72f, 0.72f, 1f)
                    : (_externalSlowTimer > 0f ? new Color(0.74f, 0.96f, 0.78f, 1f) : Color.white));
            }
            else if (_externalSlowTimer > 0f)
            {
                SetBodyTint(new Color(0.74f, 0.96f, 0.78f, 1f));
            }
            if (_isRolling)
            {
                _visuals?.SetVisualAlpha(dashBodyAlpha);
            }
            else if (_invulnTimer > 0f)
            {
                float blinkAlpha = (Mathf.FloorToInt(Time.time * 14f) % 2 == 0) ? 0.45f : 1.0f;
                _visuals?.SetVisualAlpha(blinkAlpha);
            }
            else
            {
                _visuals?.SetVisualAlpha(1f);
            }

            _moveInput = _moveAction.ReadValue<Vector2>();
            if (_moveInput.sqrMagnitude > 1f) _moveInput.Normalize();

            // Hold Left Shift or Right Shift to Sprint (FREE inside Map1A_MocKhe; drains stamina in combat scenes!)
            bool shiftHeld = _sprintAction != null && _sprintAction.IsPressed();
            bool wantsSprint = shiftHeld && _moveInput.sqrMagnitude > 0.01f && _state != AnimState.Attack && _state != AnimState.Roll;
            if (wantsSprint)
            {
                string activeSceneName = SceneManager.GetActiveScene().name;
                bool isVillageFreeSprint = string.Equals(activeSceneName, "Map1A_MocKhe", System.StringComparison.OrdinalIgnoreCase);
                if (isVillageFreeSprint)
                {
                    _isSprinting = true;
                }
                else
                {
                    PlayerProgressState stats = PlayerProgressState.Instance;
                    _isSprinting = !stats.IsExhausted && stats.ConsumeStaminaContinuous(stats.SprintStaminaPerSec * Time.deltaTime);
                }
            }
            else
            {
                _isSprinting = false;
            }
            float targetMult = _isSprinting ? Mathf.Max(1f, sprintSpeedMultiplier) : 1.0f;
            _currentSpeedMult = (_state == AnimState.Attack || _state == AnimState.Roll)
                ? 1.0f
                : Mathf.MoveTowards(_currentSpeedMult, targetMult, Time.deltaTime * 6.5f);

            if (_state != AnimState.Attack && _state != AnimState.Roll && _moveInput.sqrMagnitude > 0.01f)
            {
                Vector2 dirNorm = _moveInput.normalized;
                if (_prevMoveDir.sqrMagnitude > 0.5f && _smoothedVelocity.sqrMagnitude > 2.2f && Vector2.Dot(_prevMoveDir, dirNorm) < -0.35f)
                {
                    _visuals?.TriggerFootstepDust(-dirNorm, count: 2, sizeMult: 0.62f);
                }
                _prevMoveDir = dirNorm;
                UpdateFacingFromVector(_moveInput, forceSnap: false);
            }

            if (_interactAction.WasPressedThisFrame() && !_isRolling && !DialogueBoxHud.RecentlyClosed && !ParchmentDiaryModalHud.RecentlyClosed && !SaveSlotMenuHud.RecentlyClosed && !SwordPullCutsceneController.RecentlyFinished && !IntroCutsceneController.RecentlyFinished && !ThungLungVanMoc.Systems.Boss.BossCutsceneHud.RecentlyFinished && !ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.RecentlyFinished)
            {
                TryInteractNearest();
            }

            // Active Skill Hotkeys: Q (Slot 0), R (Slot 1), C (Slot 2) — ignored while ESC menu is open or attack-locked
            if (!_isRolling && !ExternalAttackLocked)
            {
                if (_skillQAction != null && _skillQAction.WasPressedThisFrame()) TryTriggerActiveSkillSlot(0);
                else if (_skillRAction != null && _skillRAction.WasPressedThisFrame()) TryTriggerActiveSkillSlot(1);
                else if (_skillCAction != null && _skillCAction.WasPressedThisFrame()) TryTriggerActiveSkillSlot(2);
            }

            bool skillBlocksActions = _skills != null && _skills.IsBlockingBasicAttackOrRoll;

            // Dodge Roll (configurable dashKey = Space by default) gated by Stamina & with clean cancel out of attack Follow-Through!
            bool canCancelAttack = _state == AnimState.Attack && _visuals != null && _visuals.CurrentSwingPhase == ArenChibiVisuals.SwingPhase.FollowThrough;
            if (_dashAction.WasPressedThisFrame() && !_isRolling && !skillBlocksActions && _dashCooldownTimer <= 0f && (_state != AnimState.Attack || canCancelAttack))
            {
                PlayerProgressState stats = PlayerProgressState.Instance;
                if (!stats.IsExhausted && stats.TryConsumeStamina(stats.RollStaminaCost))
                {
                    StartRoll();
                }
                else if (stats.IsExhausted)
                {
                    stats.NotifyStaminaDenied();
                }
            }

            bool clickOverUi = Mouse.current != null
                && Mouse.current.leftButton.wasPressedThisFrame
                && (Keyboard.current == null || !Keyboard.current.jKey.wasPressedThisFrame)
                && ((EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    || Map1AEconomyHud.IsPointerOverNearbyWorldShop());

            if (_attackAction.WasPressedThisFrame() && !clickOverUi && !skillBlocksActions && !ExternalAttackLocked && PlayerProgressState.Instance.HasSword && !_isRolling)
            {
                if (_state != AnimState.Attack)
                {
                    StartAttack();
                }
                else if (_stateTimer <= 0.12f)
                {
                    _queuedNextAttack = true;
                }
            }

            UpdateAnimationState(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (_isDead || ExternalMovementAndRollLocked || EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen || ParchmentDiaryModalHud.IsOpen || ThungLungVanMoc.SakuraSanctuary.ScenicViewpointInteractable.IsViewing || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying)
            {
                _smoothedVelocity = Vector2.zero;
                _knockbackVelocity = Vector2.zero;
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                return;
            }

            float fdt = Time.fixedDeltaTime;

            // Collision-safe forward micro-lunge for Hit 1/2/3 (Unity 6 ContactFilter2D.noFilter — 0 warnings!)
            if (_lungeTimer > 0f && _lungeRemainingDist > 0.0005f && _rb != null)
            {
                _lungeTimer -= fdt;
                float norm = Mathf.Clamp01(_lungeTimer / Mathf.Max(0.02f, _lungeDuration));
                float step = Mathf.Min(_lungeRemainingDist, (_lungeTotalDist / Mathf.Max(0.02f, _lungeDuration)) * (0.45f + 1.1f * norm) * fdt);
                if (step > 0.0005f)
                {
                    ContactFilter2D filter = ContactFilter2D.noFilter;
                    filter.useTriggers = false;
                    int hitCount = _rb.Cast(_lungeDir, filter, _lungeHits, step + 0.04f);
                    float allowed = step;
                    for (int i = 0; i < hitCount; i++)
                    {
                        Collider2D c = _lungeHits[i].collider;
                        if (c == null || c.gameObject == gameObject) continue;
                        allowed = Mathf.Min(allowed, Mathf.Max(0f, _lungeHits[i].distance - 0.03f));
                    }
                    if (allowed > 0.0005f)
                    {
                        _rb.MovePosition(_rb.position + _lungeDir * allowed);
                        _lungeRemainingDist -= allowed;
                    }
                    else
                    {
                        _lungeRemainingDist = 0f;
                        _lungeTimer = 0f;
                    }
                }
            }

            if (_skills != null && _skills.IsBlockingMovement)
            {
                _smoothedVelocity = Vector2.zero;
                _knockbackVelocity = Vector2.zero;
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 desiredVelocity;
            switch (_state)
            {
                case AnimState.Roll:
                {
                    // 4-frame Dodge Roll (ease-out tail in final 25% matches frame 3 recovery) + ContactFilter2D.noFilter!
                    float norm = Mathf.Clamp01(_rollElapsed / Mathf.Max(0.05f, dashDuration));
                    float ease = norm > 0.75f ? Mathf.Lerp(1f, 0.35f, (norm - 0.75f) / 0.25f) : 1f;
                    float currentDashSpeed = dashSpeed * ease;
                    desiredVelocity = Vector2.zero;
                    _smoothedVelocity = Vector2.zero;

                    if (_rb != null)
                    {
                        float step = currentDashSpeed * fdt;
                        ContactFilter2D filter = ContactFilter2D.noFilter;
                        filter.useTriggers = false;
                        int hitCount = _rb.Cast(_rollDir, filter, _lungeHits, step + 0.04f);
                        float allowed = step;
                        for (int i = 0; i < hitCount; i++)
                        {
                            Collider2D c = _lungeHits[i].collider;
                            if (c == null || c.gameObject == gameObject) continue;
                            allowed = Mathf.Min(allowed, Mathf.Max(0f, _lungeHits[i].distance - 0.03f));
                        }
                        if (allowed > 0.0005f) _rb.MovePosition(_rb.position + _rollDir * allowed);
                    }
                    break;
                }
                case AnimState.Attack:
                    _smoothedVelocity = Vector2.MoveTowards(_smoothedVelocity, Vector2.zero, (moveSpeed / Mathf.Max(0.03f, decelTime)) * 1.6f * fdt);
                    desiredVelocity = _smoothedVelocity;
                    break;
                default:
                {
                    float talentMoveMult = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.MoveSpeedMultiplier : 1f;
                    float skillMoveMult = _skills != null ? _skills.MoveSpeedMultiplierDuringSkill : 1f;
                    float activeSlow = _externalSlowTimer > 0f ? _externalSlowMult : 1f;
                    float activeMaxSpeed = moveSpeed * _currentSpeedMult * talentMoveMult * skillMoveMult * activeSlow;
                    Vector2 target = _moveInput * activeMaxSpeed;
                    bool accelerating = target.sqrMagnitude > _smoothedVelocity.sqrMagnitude && _moveInput.sqrMagnitude > 0.01f;
                    float rampTime = Mathf.Max(0.03f, accelerating ? accelTime : decelTime);
                    float maxDelta = (activeMaxSpeed / rampTime) * fdt;
                    _smoothedVelocity = Vector2.MoveTowards(_smoothedVelocity, target, maxDelta);
                    desiredVelocity = _smoothedVelocity;
                    break;
                }
            }

            _knockbackVelocity = Vector2.MoveTowards(_knockbackVelocity, Vector2.zero, 30f * fdt);
            _rb.linearVelocity = desiredVelocity + _knockbackVelocity;
        }

        public void ApplyMovementSlow(float speedMultiplier, float duration)
        {
            if (_isDead || _isRolling) return;
            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasPoisonImmunity) return;
            float clamped = Mathf.Clamp(speedMultiplier, 0.45f, 1f);
            if (_externalSlowTimer <= 0f || clamped <= _externalSlowMult)
                _externalSlowMult = clamped;
            _externalSlowTimer = Mathf.Max(_externalSlowTimer, Mathf.Max(0.05f, duration));
        }

        /// <summary>
        /// Immediately cleanses active poison/slow debuffs (called by Thuốc Giải Độc / Linh Dược Kháng).
        /// </summary>
        public void ClearStatusEffects()
        {
            _externalSlowTimer = 0f;
            _externalSlowMult = 1.0f;
            if (_hitFlashTimer <= 0f) SetBodyTint(Color.white);
        }

        public void GrantInvulnerability(float seconds)
        {
            if (seconds <= 0f) return;
            _isInvulnerable = true;
            _invulnTimer = Mathf.Max(_invulnTimer, seconds);
        }

        public void ReviveInPlace(Vector3 worldPos, float briefInvulnSeconds = 1.0f)
        {
            Time.timeScale = 1f;
            _isDead = false;
            _isRespawning = false;
            _deathTimer = 0f;
            _comboSwingIndex = 0;
            _comboResetTimer = 0f;
            ResetTransientStates();
            _state = AnimState.Idle;
            transform.position = worldPos;
            ResetMovementVelocity();
            PlayerProgressState.Instance.RestoreFull();
            if (briefInvulnSeconds > 0f) GrantInvulnerability(briefInvulnSeconds);
            Physics2D.SyncTransforms();
        }

        public void TakeDamage(int damage, Vector2 knockbackImpulse)
        {
            TakeDamageWithIFrames(damage, knockbackImpulse, hurtIFrames);
        }

        public void TakeDamageWithIFrames(int damage, Vector2 knockbackImpulse, float customIFrames)
        {
            if (_isDead || _isInvulnerable || _isRolling || _invulnTimer > 0f || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying) return;
            if (_skills != null && _skills.HasSkillIFrames) return;

            PlayerProgressState stats = PlayerProgressState.Instance;
            float guardDr = _skills != null ? _skills.ActiveGuardDamageReduction : 0f;
            float totalDr = stats.GetEffectiveDamageReduction(guardDr);
            int reducedDamage = damage > 0
                ? Mathf.Max(1, Mathf.RoundToInt(damage * (1f - totalDr)))
                : 0;
            stats.ApplyDamage(reducedDamage);

            bool guardBlocked = _skills != null && _skills.IsGuardActive;
            if (guardBlocked)
            {
                _skills.OnGuardAbsorbedHit();
            }

            if (stats.CurrentHp <= 0)
            {
                TriggerDeath();
                return;
            }

            _isInvulnerable = true;
            _invulnTimer = customIFrames > 0f ? customIFrames : hurtIFrames;
            _hitFlashTimer = 0.065f;
            _knockbackVelocity = (_skills != null && _skills.HasKnockbackImmunity) ? Vector2.zero : knockbackImpulse;
            SetBodyTint(guardBlocked ? new Color(1f, 0.92f, 0.65f, 1f) : new Color(1f, 0.72f, 0.72f, 1f));
            if (!guardBlocked)
            {
                if (_visuals != null) _visuals.TriggerDamageFlash();
                CombatFeelManager.Instance?.TriggerCameraShake(knockbackImpulse.sqrMagnitude > 0.01f ? knockbackImpulse.normalized : Vector2.down, 0.11f, 0.13f);
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayArenHurt();
            }
        }

        /// <summary>
        /// Non-damaging external shockwave / shield-clang recoil impulse that respects walls via Rigidbody2D velocity.
        /// </summary>
        public void ApplyExternalPushback(Vector2 impulse)
        {
            if (_isDead || SwordPullCutsceneController.IsPlaying || ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying) return;
            if (_skills != null && _skills.HasKnockbackImmunity) return;
            _knockbackVelocity = impulse;
        }

        /// <summary>
        /// Applies a temporary movement slow from environmental hazards (e.g., Chapter 2 poison thorns).
        /// Ignored while dodging/leaping through hazards with traversal i-frames.
        /// </summary>
        public void ApplyExternalSlow(float multiplier, float durationSeconds)
        {
            if (_isDead || IsHazardTraversing) return;
            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasPoisonImmunity) return;
            float clampedMult = Mathf.Clamp(multiplier, 0.25f, 1.0f);
            float clampedDur = Mathf.Max(0.05f, durationSeconds);
            if (_externalSlowTimer <= 0f || clampedMult < _externalSlowMult)
            {
                _externalSlowMult = clampedMult;
            }
            _externalSlowTimer = Mathf.Max(_externalSlowTimer, clampedDur);
            if (_hitFlashTimer <= 0f)
            {
                SetBodyTint(new Color(0.74f, 0.96f, 0.78f, 1f));
            }
        }

        private void TriggerDeath()
        {
            if (_isDead) return;
            _isDead = true;
            _isRespawning = false;
            _deathTimer = Mathf.Max(0.2f, deathLockDuration);
            Time.timeScale = 1f;

            _visuals?.CancelActiveAttackForRoll();
            _skills?.ClearAllSkillState(resetCooldowns: true);
            ResetTransientStates();
            _state = AnimState.Idle;
            _comboSwingIndex = 0;
            _comboResetTimer = 0f;
            _attackHitTriggered = false;
            _queuedNextAttack = false;
            _smoothedVelocity = Vector2.zero;
            _knockbackVelocity = Vector2.zero;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            SetBodyTint(new Color(0.82f, 0.36f, 0.36f, 1f));
            if (_visuals != null)
            {
                _visuals.SetVisualAlpha(0.75f);
                _visuals.TriggerDamageFlash();
            }

            if (OnCustomDeathHandler != null && OnCustomDeathHandler.Invoke())
            {
                _isRespawning = true;
            }
        }

        private void CompleteRespawn()
        {
            if (_isRespawning) return;
            _isRespawning = true;
            Time.timeScale = 1f;

            PlayerProgressState stats = PlayerProgressState.Instance;
            stats.ResetAfterDeath();

            string activeScene = SceneManager.GetActiveScene().name;
            CheckpointDefinition targetCp = CheckpointManager.ResolveDeathRespawnTarget(activeScene, stats);
            string targetScene;
            if (targetCp != null)
            {
                targetScene = targetCp.sceneName;
                stats.PendingCheckpointId = targetCp.checkpointId;
                stats.PendingSpawnMarker = targetCp.spawnMarkerName;
                _useRespawnWorldPos = false;
            }
            else
            {
                targetScene = fallbackRespawnScene;
                stats.PendingCheckpointId = CheckpointManager.VillageCheckpointId;
                stats.PendingSpawnMarker = "Spawn_Checkpoint_Map1A";
                _useRespawnWorldPos = false;
            }

            // Never let Map1CReturnSpawnAnchor override a Checkpoint death respawn
            Map1CReturnSpawnAnchor.ClearReturnRedirect();
            EscMenuHud.TriggerTransitionFade(0.45f);
            SceneManager.LoadScene(targetScene);
        }

        public void ConfigureUnlockRewardSprites(Sprite swordSprite, Sprite slashFxSprite)
        {
            if (swordSprite != null) ancientSwordSprite = swordSprite;
            if (slashFxSprite != null) ancientSlashFxSprite = slashFxSprite;
            SyncSwordVisual();
        }

        public void SyncSwordVisual()
        {
            if (_equipment == null) return;

            bool unlocked = Application.isPlaying && PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasSword;
            if (unlocked)
            {
                Sprite w = PlayerProgressState.Instance.UnlockedWeaponSprite != null
                    ? PlayerProgressState.Instance.UnlockedWeaponSprite
                    : ancientSwordSprite;
                Sprite fx = PlayerProgressState.Instance.UnlockedSlashFxSprite != null
                    ? PlayerProgressState.Instance.UnlockedSlashFxSprite
                    : ancientSlashFxSprite;

                _equipment.equippedWeaponSprite = w;
                _equipment.equippedSlashFxSprite = fx;
            }
            else
            {
                _equipment.equippedWeaponSprite = null;
                _equipment.equippedSlashFxSprite = null;
            }

            if (_visuals != null)
            {
                _visuals.SyncSwordVisibility();
            }

            if (_visuals == null || !_visuals.IsSmoothActive)
            {
                _equipment.ApplyFrame(ResolveLegacyFrameIndex(), _flipX);
            }
            if (_equipment.slashFxSR != null) _equipment.slashFxSR.enabled = false;
            _visuals?.SnapClassicWeaponImmediate(_facingDir, _flipX);
        }

        private void HandleSwordAcquired()
        {
            SyncSwordVisual();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (string.Equals(scene.name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            {
                Instance = null;
                Destroy(gameObject);
                return;
            }

            _isDead = false;
            _isRespawning = false;
            _deathTimer = 0f;
            ExternalAttackLocked = false;
            ExternalMovementAndRollLocked = false;
            OnCustomDeathHandler = null;
            _comboSwingIndex = 0;
            _comboResetTimer = 0f;
            ResetTransientStates();
            if (_state == AnimState.Roll || _state == AnimState.Attack) _state = AnimState.Idle;
            MoveToPendingSpawnIfNeeded();
            _sceneStartPos = transform.position;
            SyncSwordVisual();
            RefreshBodyShadow();
            if (GameSaveSystem.IsGameplayScene(scene.name))
            {
                GameSaveSystem.SaveCurrentProgress(scene.name, transform.position);
            }
        }

        public void TeleportToFreshStartPosition(Vector3 worldPos)
        {
            _skills?.ClearAllSkillState(resetCooldowns: true);
            _useRespawnWorldPos = true;
            _respawnWorldPos = worldPos;
            transform.position = worldPos;
            ResetMovementVelocity();
        }

        public void CancelBasicAttackForSkill()
        {
            if (_state == AnimState.Attack)
            {
                _visuals?.CancelActiveAttackForRoll();
                _state = AnimState.Idle;
                _stateTimer = 0f;
                _queuedNextAttack = false;
                _attackHitTriggered = false;
                _lungeRemainingDist = 0f;
                _lungeTimer = 0f;
            }
        }

        public void SetFacingFromDirection(Vector2 dir)
        {
            if (dir.sqrMagnitude <= 0.01f) return;
            UpdateFacingFromVector(dir, forceSnap: true);
            if (_visuals == null || !_visuals.IsSmoothActive)
            {
                _equipment?.ApplyFrame(ResolveLegacyFrameIndex(), _flipX);
            }
            _visuals?.UpdateClassicCombatVisuals(0, 0, Vector2.zero, Vector2.zero, _facingDir, _flipX, false, 0.016f);
            _visuals?.SnapClassicWeaponImmediate(_facingDir, _flipX);
        }

        // =========================================================================
        // 2D Cutscene Choreography Helpers (used by SwordPullCutsceneController)
        // =========================================================================

        public void BeginCutsceneChoreography()
        {
            CancelBasicAttackForSkill();
            _skills?.ClearAllSkillState(resetCooldowns: false);
            ResetTransientStates();
            _state = AnimState.Idle;
            _moveInput = Vector2.zero;
            _smoothedVelocity = Vector2.zero;
            _knockbackVelocity = Vector2.zero;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }

        public bool DriveCutsceneMove(Vector3 targetWorldPos, float speed, Vector2 faceDir, float dt)
        {
            Vector3 cur = transform.position;
            Vector2 toTarget = (Vector2)(targetWorldPos - cur);
            float dist = toTarget.magnitude;
            bool smoothActive = _visuals != null && _visuals.IsSmoothActive;

            if (dist > 0.035f && speed > 0.01f)
            {
                Vector2 dir = toTarget / dist;
                UpdateFacingFromVector(dir, forceSnap: false);
                float step = Mathf.Min(dist, speed * dt);
                transform.position = cur + (Vector3)(dir * step);
                if (_rb != null) _rb.linearVelocity = Vector2.zero;

                _state = AnimState.Walk;
                int runCount = smoothActive ? 6 : 4;
                float fps = smoothActive ? baseRunFps * 0.86f : 7.5f;
                AdvanceFrames(dt, runCount, 1f / fps, loop: true);

                int contactB = smoothActive ? 3 : 2;
                if ((_animSubIndex == 0 || _animSubIndex == contactB) && _animSubIndex != _lastDustSubIndex)
                {
                    _lastDustSubIndex = _animSubIndex;
                    _visuals?.TriggerFootstepDust(dir, count: 2, sizeMult: 0.45f);
                    GameAudioManager.Instance?.PlayFootstep(false, transform.position);
                }

                ApplyCutsceneVisualFrame(1, dir * speed, dt);
                return false;
            }

            if (faceDir.sqrMagnitude > 0.001f) UpdateFacingFromVector(faceDir.normalized, forceSnap: true);
            _state = AnimState.Idle;
            AdvanceFrames(dt, 4, 1f / Mathf.Max(1f, idleFps), loop: true);
            ApplyCutsceneVisualFrame(0, Vector2.zero, dt);
            return true;
        }

        public void TriggerCutsceneShowcaseSlash(Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 0.001f ? dir.normalized : new Vector2(0.85f, -0.35f).normalized;
            UpdateFacingFromVector(d, forceSnap: true);
            SyncSwordVisual();
            _state = AnimState.Attack;
            _frameTimer = 0f;
            _animSubIndex = 0;
            _activeComboStep = 0;
            _currentAttackDir = d;
            _currentSwingHeavy = true;
            _stateTimer = _visuals != null ? _visuals.GetTotalAttackDuration(0) : attackDuration;
            _visuals?.TriggerAttackSwing(d, 0, true);
            SwordPullCeremonyVfx.SpawnCombatDrawGlint(transform.position + new Vector3(d.x * 0.34f, 0.42f, 0f), d);
            GameAudioManager.Instance?.PlaySwordDraw(0.95f);
            GameAudioManager.Instance?.PlaySlash(2);
        }

        public void TickCutsceneShowcaseSlash(float dt)
        {
            if (_state == AnimState.Attack)
            {
                _stateTimer -= dt;
                if (_visuals != null)
                {
                    _animSubIndex = _visuals.ResolveClassicAttackSubFrame();
                }
                else
                {
                    AdvanceFrames(dt, 4, attackDuration / 4f, loop: false);
                }
                ApplyCutsceneVisualFrame(3, Vector2.zero, dt);

                if (_stateTimer <= 0f)
                {
                    _state = AnimState.Idle;
                    _animSubIndex = 0;
                    _frameTimer = 0f;
                }
            }
            else
            {
                AdvanceFrames(dt, 4, 1f / Mathf.Max(1f, idleFps), loop: true);
                ApplyCutsceneVisualFrame(0, Vector2.zero, dt);
            }
        }

        public void EndCutsceneChoreography()
        {
            _state = AnimState.Idle;
            _animSubIndex = 0;
            _frameTimer = 0f;
            _moveInput = Vector2.zero;
            _smoothedVelocity = Vector2.zero;
            _knockbackVelocity = Vector2.zero;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            SyncSwordVisual();
            ApplyCutsceneVisualFrame(0, Vector2.zero, 0.016f);
        }

        private void ApplyCutsceneVisualFrame(int stateCode, Vector2 vel, float dt)
        {
            bool smoothActive = _visuals != null && _visuals.IsSmoothActive;
            if (!smoothActive)
            {
                _equipment.ApplyFrame(ResolveLegacyFrameIndex(), _flipX);
            }
            _visuals?.UpdateClassicCombatVisuals(stateCode, _animSubIndex, vel.normalized, vel, _facingDir, _flipX, false, dt);
        }

        public Vector2 ResolveAimDirection()
        {
            if (Mouse.current != null && Camera.main != null)
            {
                Vector2 mouseScreen = Mouse.current.position.ReadValue();
                if (mouseScreen.x >= 0f && mouseScreen.x <= Screen.width &&
                    mouseScreen.y >= 0f && mouseScreen.y <= Screen.height)
                {
                    Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -Camera.main.transform.position.z));
                    Vector2 delta = (Vector2)mouseWorld - ((Vector2)transform.position + new Vector2(0f, 0.30f));
                    if (delta.sqrMagnitude > 0.04f) return delta.normalized;
                }
            }
            if (_moveInput.sqrMagnitude > 0.05f) return _moveInput.normalized;
            return _facingVector.sqrMagnitude > 0.01f ? _facingVector.normalized : Vector2.down;
        }

        public void TryTriggerActiveSkillSlot(int slotIndex)
        {
            if (_isDead || ExternalAttackLocked || ExternalMovementAndRollLocked || EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen || ThungLungVanMoc.SakuraSanctuary.ScenicViewpointInteractable.IsViewing || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying || slotIndex < 0 || slotIndex >= 3) return;
            if (_skills != null)
            {
                if (_skills.TryCastSlot(slotIndex))
                {
                    PlayerProgressState stats = PlayerProgressState.Instance;
                    string id = (stats != null && stats.EquippedActiveSkillIds != null && slotIndex < stats.EquippedActiveSkillIds.Length)
                        ? stats.EquippedActiveSkillIds[slotIndex]
                        : string.Empty;
                    OnActiveSkillRequested?.Invoke(slotIndex, id);
                }
            }
        }

        public void ResetMovementVelocity()
        {
            _smoothedVelocity = Vector2.zero;
            _knockbackVelocity = Vector2.zero;
            _prevMoveDir = Vector2.zero;
            _lungeRemainingDist = 0f;
            _lungeTimer = 0f;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }

        private void MoveToPendingSpawnIfNeeded()
        {
            if (PlayerProgressState.HasInstance && !string.IsNullOrEmpty(PlayerProgressState.Instance.PendingCheckpointId))
            {
                // CheckpointManager owns exact campfire teleport/respawn placement (survives sceneLoaded race).
                _useRespawnWorldPos = false;
                return;
            }

            if (PlayerProgressState.Instance.HasPendingSpawnPosition)
            {
                Vector2 savedPos = PlayerProgressState.Instance.PendingSpawnPosition;
                transform.position = new Vector3(savedPos.x, savedPos.y, transform.position.z);
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                _smoothedVelocity = Vector2.zero;
                PlayerProgressState.Instance.HasPendingSpawnPosition = false;
                return;
            }

            string spawnName = PlayerProgressState.Instance.PendingSpawnMarker;
            if (!string.IsNullOrEmpty(spawnName))
            {
                _lastSpawnMarkerName = spawnName;
                GameObject marker = GameObject.Find(spawnName);
                if (marker != null)
                {
                    transform.position = marker.transform.position;
                    ResetMovementVelocity();
                    PlayerProgressState.Instance.PendingSpawnMarker = null;
                }
                else if (CheckpointManager.FindDefinitionBySpawnMarker(spawnName) == null)
                {
                    PlayerProgressState.Instance.PendingSpawnMarker = null;
                }
                _useRespawnWorldPos = false;
            }
            else if (_useRespawnWorldPos)
            {
                transform.position = _respawnWorldPos;
                ResetMovementVelocity();
                _useRespawnWorldPos = false;
            }
        }

        private void RefreshBodyShadow()
        {
            if (_visuals != null && _visuals.IsSmoothActive)
            {
                _visuals.ApplyVisualMode(force: true);
                return;
            }

            if (_bodyShadow == null) _bodyShadow = GetComponentInChildren<ProjectedSpriteShadow>(true);
            if (_bodyShadow != null)
            {
                MapShadowController sceneCtrl = FindFirstObjectByType<MapShadowController>();
                if (sceneCtrl != null && sceneCtrl.castShadowMaterial != null)
                {
                    _bodyShadow.Configure(sceneCtrl.castShadowMaterial, 0f, "GroundDetail", 4, 1.0f, false, default, null, false);
                }
                else
                {
                    _bodyShadow.RefreshProperties(force: true);
                }
            }
        }

        /// <summary>
        /// Smooth anti-flicker facing selection for classic 3/4 ARPG diagonals:
        /// - Pure diagonals favor Side view (clearer run silhouette, never moonwalking sideways!).
        /// - Hysteresis keeps the current axis until the perpendicular component clearly dominates (+0.15).
        /// </summary>
        private void UpdateFacingFromVector(Vector2 dir, bool forceSnap)
        {
            _facingVector = dir.normalized;
            float ax = Mathf.Abs(_facingVector.x);
            float ay = Mathf.Abs(_facingVector.y);

            if (forceSnap)
            {
                if (ax >= ay * 0.85f)
                {
                    _facingDir = 1;
                    _flipX = _facingVector.x < 0f;
                }
                else
                {
                    _facingDir = _facingVector.y > 0f ? 2 : 0;
                    _flipX = false;
                }
                return;
            }

            if (_facingDir == 1)
            {
                // Stay Side on diagonals; switch to Up/Down only when vertical clearly dominates
                if (ay > ax + 0.16f)
                {
                    _facingDir = _facingVector.y > 0f ? 2 : 0;
                    _flipX = false;
                }
                else if (ax > 0.08f)
                {
                    _flipX = _facingVector.x < 0f;
                }
            }
            else
            {
                // Currently Up/Down; switch to Side cleanly when horizontal reaches diagonal threshold
                if (ax >= ay * 0.90f && ax > 0.18f)
                {
                    _facingDir = 1;
                    _flipX = _facingVector.x < 0f;
                }
                else if (ay > 0.18f)
                {
                    _facingDir = _facingVector.y > 0f ? 2 : 0;
                    _flipX = false;
                }
            }
        }

        private int _dashAfterimagesSpawned;

        private void StartRoll()
        {
            if (_state == AnimState.Attack) _visuals?.CancelActiveAttackForRoll();

            _rollDir = _moveInput.sqrMagnitude > 0.05f ? _moveInput.normalized : (_facingVector.sqrMagnitude > 0.01f ? _facingVector.normalized : Vector2.down);
            UpdateFacingFromVector(_rollDir, forceSnap: true);

            _state = AnimState.Roll;
            _isRolling = true;
            _isSprinting = false;
            _currentSpeedMult = 1.0f;
            _isInvulnerable = true;
            _invulnTimer = Mathf.Max(_invulnTimer, dashIFrames);
            _rollElapsed = 0f;
            _rollAfterimageTimer = 0f;
            _dashAfterimagesSpawned = 0;
            _stateTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;
            _frameTimer = 0f;
            _animSubIndex = 0;
            _lastDustSubIndex = -1;
            _queuedNextAttack = false;
            _lungeRemainingDist = 0f;
            _lungeTimer = 0f;
            _visuals?.TriggerDashStart(_rollDir);
            GameAudioManager.Instance?.PlayDash();
        }

        private void StartAttack()
        {
            _state = AnimState.Attack;
            _frameTimer = 0f;
            _animSubIndex = 0;
            _lastDustSubIndex = -1;
            _attackHitTriggered = false;
            _queuedNextAttack = false;
            _hitThisSwing.Clear();
            _hitTargetIdsThisSwing.Clear();

            _currentAttackDir = ResolveCursorOrFacingDir();
            UpdateFacingFromVector(_currentAttackDir, forceSnap: true);
            _isSprinting = false;
            _currentSpeedMult = 1.0f;

            // Snappy 3-Hit Normal Combo:
            // 0 = Horizontal Crescent Sweep (+0.21u micro-lunge)
            // 1 = Reverse Return Slash (+0.21u micro-lunge)
            // 2 = Forward Thrust Lunge Finisher (+0.40u collision-safe lunge + cyan-white streak + heavier hitstop!)
            _activeComboStep = _comboSwingIndex;
            _currentSwingHeavy = (_activeComboStep == 2);
            _comboSwingIndex = (_comboSwingIndex + 1) % 3;
            _comboResetTimer = comboStepWindow;

            if (_visuals != null)
            {
                _stateTimer = _visuals.GetTotalAttackDuration(_activeComboStep);
                _visuals.TriggerAttackSwing(_currentAttackDir, _activeComboStep, _currentSwingHeavy);
            }
            else
            {
                _stateTimer = attackDuration;
            }
        }

        private void TriggerAttackMicroLunge()
        {
            float dist = _activeComboStep == 0 ? hit1LungeDistance : (_activeComboStep == 1 ? hit2LungeDistance : hit3LungeDistance);
            if (dist <= 0.005f) return;
            _lungeDir = _currentAttackDir.sqrMagnitude > 0.01f ? _currentAttackDir.normalized : _facingVector.normalized;
            _lungeTotalDist = dist;
            _lungeRemainingDist = dist;
            _lungeDuration = _activeComboStep == 2 ? 0.115f : 0.080f;
            _lungeTimer = _lungeDuration;
        }

        private Vector2 ResolveCursorOrFacingDir()
        {
            if (Mouse.current != null && Camera.main != null)
            {
                Vector2 mouseScreen = Mouse.current.position.ReadValue();
                Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -Camera.main.transform.position.z));
                Vector2 delta = (Vector2)mouseWorld - ((Vector2)transform.position + new Vector2(0f, 0.30f));
                if (delta.sqrMagnitude > 0.04f) return delta.normalized;
            }
            return _facingVector.sqrMagnitude > 0.01f ? _facingVector.normalized : Vector2.down;
        }

        private void UpdateAnimationState(float dt)
        {
            bool smoothActive = _visuals != null && _visuals.IsSmoothActive;
            float actualSpeed = _rb != null ? _rb.linearVelocity.magnitude : _smoothedVelocity.magnitude;

            if (_state == AnimState.Roll)
            {
                _stateTimer -= dt;
                _rollElapsed += dt;
                // Map normalized roll duration across 4 dedicated Dodge Roll frames (roll_0..roll_3)
                float norm = Mathf.Clamp01(_rollElapsed / Mathf.Max(0.05f, dashDuration));
                _animSubIndex = Mathf.Clamp(Mathf.FloorToInt(norm * 4f), 0, 3);

                // Optional afterimages (disabled by default so the tucked roll silhouette stays crisp)
                if (spawnRollAfterimages)
                {
                    _rollAfterimageTimer -= dt;
                    if (_dashAfterimagesSpawned < 3 && _rollAfterimageTimer <= 0f)
                    {
                        float[] alphas = { 0.48f, 0.28f, 0.12f };
                        Color tint = Color.Lerp(new Color(0.45f, 0.72f, 0.80f, 1f), new Color(0.86f, 0.98f, 1f, 1f), _dashAfterimagesSpawned * 0.35f);
                        tint.a = alphas[_dashAfterimagesSpawned];
                        _visuals?.SpawnDashAfterimage(tint, 0.22f);
                        _dashAfterimagesSpawned++;
                        _rollAfterimageTimer = 0.055f;
                    }
                }

                if (_stateTimer <= 0f)
                {
                    _isRolling = false;
                    if (_invulnTimer <= 0f) _isInvulnerable = false;
                    _visuals?.SetVisualAlpha(1f);
                    _visuals?.TriggerDashEnd(_rollDir);
                    bool moveHeld = _moveInput.sqrMagnitude > 0.01f;
                    _state = moveHeld ? (_sprintAction != null && _sprintAction.IsPressed() ? AnimState.Sprint : AnimState.Walk) : AnimState.Idle;
                    _animSubIndex = 0;
                    _frameTimer = 0f;
                    _lastDustSubIndex = -1;
                }
            }
            else if (_state == AnimState.Attack)
            {
                _stateTimer -= dt;
                if (_visuals != null)
                {
                    _animSubIndex = _visuals.ResolveClassicAttackSubFrame();
                }
                else
                {
                    AdvanceFrames(dt, 4, attackDuration / 4f, loop: false);
                }

                if (_stateTimer <= 0f)
                {
                    if (_queuedNextAttack && PlayerProgressState.Instance.HasSword)
                    {
                        StartAttack();
                    }
                    else
                    {
                        bool moveHeld = _moveInput.sqrMagnitude > 0.01f || actualSpeed > 0.35f;
                        _state = moveHeld ? (_isSprinting ? AnimState.Sprint : AnimState.Walk) : AnimState.Idle;
                        _animSubIndex = 0;
                        _frameTimer = 0f;
                        _lastDustSubIndex = -1;
                    }
                }
            }
            else
            {
                bool moving = _moveInput.sqrMagnitude > 0.01f || actualSpeed > 0.30f;
                AnimState next = moving ? (_isSprinting ? AnimState.Sprint : AnimState.Walk) : AnimState.Idle;
                if (next != _state)
                {
                    _state = next;
                    _animSubIndex = 0;
                    _frameTimer = 0f;
                    _lastDustSubIndex = -1;
                }

                if (_state == AnimState.Walk || _state == AnimState.Sprint)
                {
                    int runCount = smoothActive ? 6 : 4;
                    float refSpeed = _state == AnimState.Sprint ? moveSpeed * sprintSpeedMultiplier : moveSpeed;
                    float speedRatio = Mathf.Clamp(actualSpeed / Mathf.Max(0.5f, refSpeed), 0.40f, 1.25f);
                    float fps = (_state == AnimState.Sprint ? baseSprintFps * sprintAnimSpeedMultiplier : (smoothActive ? baseRunFps : 8.7f)) * speedRatio;
                    AdvanceFrames(dt, runCount, 1f / fps, loop: true);

                    int contactB = smoothActive ? 3 : 2;
                    if ((_animSubIndex == 0 || _animSubIndex == contactB) && _animSubIndex != _lastDustSubIndex && actualSpeed > 0.85f)
                    {
                        _lastDustSubIndex = _animSubIndex;
                        Vector2 dustDir = _rb != null && _rb.linearVelocity.sqrMagnitude > 0.1f ? _rb.linearVelocity.normalized : _facingVector;
                        _visuals?.TriggerFootstepDust(dustDir, count: _state == AnimState.Sprint ? 3 : 2, sizeMult: _state == AnimState.Sprint ? 0.62f : 0.50f);
                        GameAudioManager.Instance?.PlayFootstep(_state == AnimState.Sprint, transform.position);
                    }
                }
                else
                {
                    AdvanceFrames(dt, 4, 1f / Mathf.Max(1f, idleFps), loop: true);
                }
            }

            // State 4 = Sprint (6f), State 5 = Dodge Roll (4f: roll_0..roll_3)
            int stateCode = _state == AnimState.Walk ? 1
                          : _state == AnimState.Attack ? 3
                          : _state == AnimState.Sprint ? 4
                          : _state == AnimState.Roll ? 5
                          : 0;
            if (!smoothActive)
            {
                _equipment.ApplyFrame(ResolveLegacyFrameIndex(), _flipX);
            }
            _visuals?.UpdateClassicCombatVisuals(
                stateCode,
                _animSubIndex,
                _moveInput,
                _rb != null ? _rb.linearVelocity : _smoothedVelocity,
                _facingDir,
                _flipX,
                _isSprinting,
                dt);

            if (_state == AnimState.Attack && !_attackHitTriggered)
            {
                bool readyForHit = _visuals != null ? _visuals.HasReachedSnapActive : (_animSubIndex >= 1);
                if (readyForHit)
                {
                    _attackHitTriggered = true;
                    TriggerAttackMicroLunge();
                    GameAudioManager.Instance?.PlaySlash(_activeComboStep);
                    PerformSwordSweepHit();
                }
            }
        }

        private void AdvanceFrames(float dt, int count, float frameDuration, bool loop)
        {
            _frameTimer += dt;
            if (_frameTimer < frameDuration) return;
            _frameTimer -= frameDuration;

            if (loop)
            {
                _animSubIndex = (_animSubIndex + 1) % count;
            }
            else if (_animSubIndex < count - 1)
            {
                _animSubIndex++;
            }
        }

        private int ResolveLegacyFrameIndex()
        {
            switch (_state)
            {
                case AnimState.Idle:
                    return _facingDir * 4 + (_animSubIndex % 4);
                case AnimState.Walk:
                case AnimState.Sprint:
                    return 12 + _facingDir * 4 + (_animSubIndex % 4);
                case AnimState.Attack:
                    return 24 + _facingDir * 4 + (_animSubIndex % 4);
                case AnimState.Roll:
                    return 36 + _facingDir * 2 + (_animSubIndex % 2);
                default:
                    return 0;
            }
        }

        private void PerformSwordSweepHit()
        {
            Vector2 dir = _currentAttackDir.sqrMagnitude > 0.01f
                ? _currentAttackDir.normalized
                : (_facingVector.sqrMagnitude > 0.01f ? _facingVector.normalized : Vector2.down);
            bool isThrustFinisher = (_activeComboStep == 2);
            float reach = isThrustFinisher ? attackRange * 1.24f : attackRange;
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(0f, 0.35f) + dir * (isThrustFinisher ? 0.96f : 0.72f);
            Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, reach);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.gameObject == gameObject || !_hitThisSwing.Add(col)) continue;

                float mult = isThrustFinisher ? 1.45f : 1.0f;
                float kb = isThrustFinisher ? attackKnockback * 1.45f : attackKnockback;
                if (_skills != null)
                {
                    _skills.TryDamageColliderOnce(col, _hitTargetIdsThisSwing, mult, dir, kb, forceHeavyFeedback: isThrustFinisher);
                }
                else
                {
                    BossGuardianController boss = col.GetComponentInParent<BossGuardianController>();
                    if (boss != null && !boss.IsDead && !boss.IsInvulnerable)
                    {
                        Vector2 kbDir = ((Vector2)boss.transform.position - (Vector2)transform.position).normalized;
                        if (kbDir.sqrMagnitude < 0.01f) kbDir = dir;
                        int dmg = SkillCatalog.RollDamage(PlayerProgressState.Instance, attackDamage, mult, out bool isCrit);
                        boss.TakeBossDamage(dmg, transform.position, kbDir * kb, isThrustFinisher || isCrit);
                        GameAudioManager.Instance?.PlayCombatHit(isThrustFinisher || isCrit);
                        continue;
                    }

                    ThungLungVanMoc.Chapter2.AncientTreeGuardianBoss treeBoss = col.GetComponentInParent<ThungLungVanMoc.Chapter2.AncientTreeGuardianBoss>();
                    if (treeBoss != null && !treeBoss.IsDead && !treeBoss.IsInvulnerable)
                    {
                        Vector2 kbDir = ((Vector2)treeBoss.transform.position - (Vector2)transform.position).normalized;
                        if (kbDir.sqrMagnitude < 0.01f) kbDir = dir;
                        int dmg = SkillCatalog.RollDamage(PlayerProgressState.Instance, attackDamage, mult, out bool isCrit);
                        treeBoss.TakeBossDamage(dmg, transform.position, kbDir * kb, isThrustFinisher || isCrit);
                        GameAudioManager.Instance?.PlayCombatHit(isThrustFinisher || isCrit);
                        continue;
                    }

                    RpgEnemyController enemy = col.GetComponentInParent<RpgEnemyController>();
                    if (enemy != null)
                    {
                        Vector2 kbDir = ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;
                        if (kbDir.sqrMagnitude < 0.01f) kbDir = dir;
                        int dmg = SkillCatalog.RollDamage(PlayerProgressState.Instance, attackDamage, mult, out bool isCrit);
                        enemy.TakeDamage(dmg, kbDir * kb, isThrustFinisher || isCrit);
                        GameAudioManager.Instance?.PlayCombatHit(isThrustFinisher || isCrit);
                        continue;
                    }

                    Map1CSealCluster seal = col.GetComponentInParent<Map1CSealCluster>();
                    if (seal != null && !seal.IsBroken)
                    {
                        int dmg = SkillCatalog.RollDamage(PlayerProgressState.Instance, attackDamage, mult, out bool isCrit);
                        seal.TakeHit(dmg, isThrustFinisher || isCrit);
                        GameAudioManager.Instance?.PlayCombatHit(isThrustFinisher || isCrit);
                        continue;
                    }

                    ShadowFangMiniBossController miniBoss = col.GetComponentInParent<ShadowFangMiniBossController>();
                    if (miniBoss != null && !miniBoss.IsDead)
                    {
                        Vector2 kbDir = ((Vector2)miniBoss.transform.position - (Vector2)transform.position).normalized;
                        if (kbDir.sqrMagnitude < 0.01f) kbDir = dir;
                        int dmg = SkillCatalog.RollDamage(PlayerProgressState.Instance, attackDamage, mult, out bool isCrit);
                        miniBoss.TakeMiniBossDamage(dmg, transform.position, kbDir * kb, isThrustFinisher || isCrit);
                        GameAudioManager.Instance?.PlayCombatHit(isThrustFinisher || isCrit);
                        continue;
                    }

                    BreakableProp breakable = col.GetComponentInParent<BreakableProp>();
                    if (breakable != null && !breakable.IsBroken)
                    {
                        breakable.TakePropHit(dir);
                    }
                }
            }
        }

        private GUIStyle _interactPromptStyle;

        private IPlayerInteractable FindNearestInteractable()
        {
            Vector2 checkPos = (Vector2)transform.position + new Vector2(0f, 0.25f);
            Collider2D[] hits = Physics2D.OverlapCircleAll(checkPos, interactRadius);
            IPlayerInteractable best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;
                IPlayerInteractable candidate = col.GetComponent<IPlayerInteractable>();
                if (candidate == null) candidate = col.GetComponentInParent<IPlayerInteractable>();
                if (candidate == null || !candidate.CanInteract(this)) continue;

                float dSq = ((Vector2)col.transform.position - checkPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = candidate;
                }
            }
            return best;
        }

        private void TryInteractNearest()
        {
            IPlayerInteractable best = FindNearestInteractable();
            if (best != null) best.Interact(this);
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || _isDead || ExternalMovementAndRollLocked) return;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen ||
                Map1AEconomyHud.IsOpen || IntroCutsceneController.IsPlaying || SwordPullCutsceneController.IsPlaying ||
                InteriorRoomController.IsAnyTransitioning)
                return;

            IPlayerInteractable best = FindNearestInteractable();
            if (!(best is BuildingDoorPortal) && !(best is VillageWellInteractable) && !(best is GalleryArtifactInteractable))
                return;

            string label = best.GetInteractPrompt();
            if (string.IsNullOrEmpty(label)) return;

            if (_interactPromptStyle == null)
            {
                _interactPromptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = GameFontProvider.UiBoldFont,
                    fontSize = 15,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter
                };
                _interactPromptStyle.normal.textColor = new Color(1f, 0.96f, 0.78f, 1f);
            }

            float w = Mathf.Clamp(label.Length * 9.0f + 36f, 200f, 380f);
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, 34f), label, _interactPromptStyle);
        }

        private void SetBodyTint(Color c)
        {
            if (_visuals != null && _visuals.IsSmoothActive)
            {
                _visuals.SetTint(c);
                return;
            }
            if (_equipment == null) return;
            if (_equipment.bodySR != null) _equipment.bodySR.color = c;
            if (_equipment.armorSR != null) _equipment.armorSR.color = c;
            if (_equipment.bootsSR != null) _equipment.bootsSR.color = c;
            if (_equipment.hairSR != null) _equipment.hairSR.color = c;
            if (_equipment.hatSR != null) _equipment.hatSR.color = c;
        }

        private void BuildInputActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _sprintAction = new InputAction("Sprint", InputActionType.Button);
            _sprintAction.AddBinding("<Keyboard>/leftShift");
            _sprintAction.AddBinding("<Keyboard>/rightShift");

            _attackAction = new InputAction("Attack", InputActionType.Button);
            _attackAction.AddBinding("<Mouse>/leftButton");
            _attackAction.AddBinding("<Keyboard>/j");
            _attackAction.AddBinding("<Gamepad>/buttonWest");

            _interactAction = new InputAction("Interact", InputActionType.Button);
            _interactAction.AddBinding("<Keyboard>/e");
            _interactAction.AddBinding("<Keyboard>/f");
            _interactAction.AddBinding("<Gamepad>/buttonSouth");

            // Snappy Dash uses configurable dashKey (default Space — conflict-free with Shift Sprint, E Interact & LeftClick/J Attack!)
            _dashAction = new InputAction("Dash", InputActionType.Button);
            string keyName = dashKey.ToString();
            _dashAction.AddBinding($"<Keyboard>/{keyName.ToLowerInvariant()}");
            _dashAction.AddBinding("<Gamepad>/buttonEast");

            // Active Skill Hotkeys (Q / R / C — zero gameplay conflicts!)
            _skillQAction = new InputAction("SkillSlot0_Q", InputActionType.Button);
            _skillQAction.AddBinding("<Keyboard>/q");
            _skillRAction = new InputAction("SkillSlot1_R", InputActionType.Button);
            _skillRAction.AddBinding("<Keyboard>/r");
            _skillCAction = new InputAction("SkillSlot2_C", InputActionType.Button);
            _skillCAction.AddBinding("<Keyboard>/c");
        }

        private void EnableInputActions(bool enable)
        {
            if (enable)
            {
                _moveAction?.Enable();
                _sprintAction?.Enable();
                _attackAction?.Enable();
                _interactAction?.Enable();
                _dashAction?.Enable();
                _skillQAction?.Enable();
                _skillRAction?.Enable();
                _skillCAction?.Enable();
            }
            else
            {
                _moveAction?.Disable();
                _sprintAction?.Disable();
                _attackAction?.Disable();
                _interactAction?.Disable();
                _dashAction?.Disable();
                _skillQAction?.Disable();
                _skillRAction?.Disable();
                _skillCAction?.Disable();
            }
        }
    }
}
