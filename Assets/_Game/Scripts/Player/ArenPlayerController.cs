using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Systems;
using UnityEngine;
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

        private enum AnimState { Idle, Walk, Dash, Attack }

        [Header("RPG Movement & Combat")]
        [SerializeField] private float moveSpeed = 4.0f;
        [SerializeField] private float accelTime = 0.065f;
        [SerializeField] private float decelTime = 0.070f;
        [SerializeField] private float baseRunFps = 10.5f;
        [SerializeField] private float idleFps = 5.8f;
        [SerializeField] private float dashSpeed = 8.0f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 0.45f;
        [SerializeField] private float attackDuration = 0.28f;
        [SerializeField] private float attackRange = 1.15f;
        [SerializeField] private int attackDamage = 25;
        [SerializeField] private float attackKnockback = 5.5f;
        [SerializeField] private float interactRadius = 1.35f;

        [Header("Ancient Sword Unlock Visuals (Chi bat sau khi nhat kiem o Map 1B)")]
        [SerializeField] private Sprite ancientSwordSprite;
        [SerializeField] private Sprite ancientSlashFxSprite;

        private Rigidbody2D _rb;
        private ArenHybridEquipment _equipment;
        private ProjectedSpriteShadow _bodyShadow;
        private ArenChibiVisuals _visuals;
        private int _comboSwingIndex;
        private int _activeComboStep;
        private float _comboResetTimer;
        private bool _currentSwingHeavy;
        private bool _queuedNextAttack;
        private Vector2 _currentAttackDir = Vector2.down;

        private InputAction _moveAction;
        private InputAction _attackAction;
        private InputAction _interactAction;
        private InputAction _dashAction;

        private Vector2 _moveInput;
        private Vector2 _smoothedVelocity;
        private Vector2 _prevMoveDir;
        private Vector2 _facingVector = Vector2.down;
        private int _facingDir; // 0 = Down, 1 = Side (Right mirrored for Left), 2 = Up
        private bool _flipX;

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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance()
        {
            Instance = null;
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
            EnableInputActions(false);
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired -= HandleSwordAcquired;
            }
        }

        private void Start()
        {
            SyncSwordVisual();
            MoveToPendingSpawnIfNeeded();
            RefreshBodyShadow();
        }

        private void Update()
        {
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= Time.deltaTime;
            if (_invulnTimer > 0f) _invulnTimer -= Time.deltaTime;
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= Time.deltaTime;
                if (_comboResetTimer <= 0f) _comboSwingIndex = 0;
            }

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                SetBodyTint(_hitFlashTimer > 0f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white);
            }

            _moveInput = _moveAction.ReadValue<Vector2>();
            if (_moveInput.sqrMagnitude > 1f) _moveInput.Normalize();

            if (_state != AnimState.Attack && _state != AnimState.Dash && _moveInput.sqrMagnitude > 0.01f)
            {
                Vector2 dirNorm = _moveInput.normalized;
                // Subtle warm-earth dust puff when sharply reversing direction while running
                if (_prevMoveDir.sqrMagnitude > 0.5f && _smoothedVelocity.sqrMagnitude > 2.2f && Vector2.Dot(_prevMoveDir, dirNorm) < -0.35f)
                {
                    _visuals?.TriggerFootstepDust(-dirNorm, count: 2, sizeMult: 0.62f);
                }
                _prevMoveDir = dirNorm;
                UpdateFacingFromVector(_moveInput, forceSnap: false);
            }

            if (_interactAction.WasPressedThisFrame())
            {
                TryInteractNearest();
            }

            if (_dashAction.WasPressedThisFrame() && _dashCooldownTimer <= 0f && _state != AnimState.Attack)
            {
                StartDash();
            }

            if (_attackAction.WasPressedThisFrame() && PlayerProgressState.Instance.HasSword && _state != AnimState.Dash)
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
            Vector2 desiredVelocity;
            switch (_state)
            {
                case AnimState.Dash:
                    desiredVelocity = _facingVector.normalized * dashSpeed;
                    _smoothedVelocity = desiredVelocity;
                    break;
                case AnimState.Attack:
                    desiredVelocity = Vector2.zero;
                    _smoothedVelocity = Vector2.MoveTowards(_smoothedVelocity, Vector2.zero, (moveSpeed / Mathf.Max(0.03f, decelTime)) * 1.4f * Time.fixedDeltaTime);
                    desiredVelocity = _smoothedVelocity;
                    break;
                default:
                {
                    Vector2 target = _moveInput * moveSpeed;
                    bool accelerating = target.sqrMagnitude > _smoothedVelocity.sqrMagnitude && _moveInput.sqrMagnitude > 0.01f;
                    float rampTime = Mathf.Max(0.03f, accelerating ? accelTime : decelTime);
                    float maxDelta = (moveSpeed / rampTime) * Time.fixedDeltaTime;
                    _smoothedVelocity = Vector2.MoveTowards(_smoothedVelocity, target, maxDelta);
                    desiredVelocity = _smoothedVelocity;
                    break;
                }
            }

            _knockbackVelocity = Vector2.MoveTowards(_knockbackVelocity, Vector2.zero, 30f * Time.fixedDeltaTime);
            _rb.linearVelocity = desiredVelocity + _knockbackVelocity;
        }

        public void TakeDamage(int damage, Vector2 knockbackImpulse)
        {
            if (_invulnTimer > 0f) return;

            PlayerProgressState.Instance.ApplyDamage(damage);
            _invulnTimer = 0.55f;
            _hitFlashTimer = 0.14f;
            _knockbackVelocity = knockbackImpulse;
            SetBodyTint(new Color(1f, 0.45f, 0.45f, 1f));
            _visuals?.TriggerDamageFlash();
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
            MoveToPendingSpawnIfNeeded();
            SyncSwordVisual();
            RefreshBodyShadow();
        }

        private void MoveToPendingSpawnIfNeeded()
        {
            string spawnName = PlayerProgressState.Instance.PendingSpawnMarker;
            if (!string.IsNullOrEmpty(spawnName))
            {
                GameObject marker = GameObject.Find(spawnName);
                if (marker != null)
                {
                    transform.position = marker.transform.position;
                    if (_rb != null) _rb.linearVelocity = Vector2.zero;
                    _smoothedVelocity = Vector2.zero;
                }
                PlayerProgressState.Instance.PendingSpawnMarker = null;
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

        private void StartDash()
        {
            _state = AnimState.Dash;
            _stateTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;
            _frameTimer = 0f;
            _animSubIndex = 0;
            _lastDustSubIndex = -1;
            _queuedNextAttack = false;
            if (_moveInput.sqrMagnitude > 0.01f) UpdateFacingFromVector(_moveInput, forceSnap: true);
            _visuals?.TriggerDashStart(_facingVector);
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

            _currentAttackDir = ResolveCursorOrFacingDir();
            UpdateFacingFromVector(_currentAttackDir, forceSnap: true);

            // Alternating 4-Hit Combo:
            // 0 = Low horizontal sweep -> 1 = Overhead vertical chop -> 2 = Reverse diagonal slash -> 3 = Wider finishing sweep
            _activeComboStep = _comboSwingIndex;
            _currentSwingHeavy = (_activeComboStep == 3);
            _comboSwingIndex = (_comboSwingIndex + 1) % 4;
            _comboResetTimer = 0.85f;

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

            if (_state == AnimState.Dash)
            {
                _stateTimer -= dt;
                AdvanceFrames(dt, 2, 0.08f, loop: false);
                if (_stateTimer <= 0f)
                {
                    _visuals?.TriggerDashEnd(_facingVector);
                    _state = (_moveInput.sqrMagnitude > 0.01f || actualSpeed > 0.35f) ? AnimState.Walk : AnimState.Idle;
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
                        _state = (_moveInput.sqrMagnitude > 0.01f || actualSpeed > 0.35f) ? AnimState.Walk : AnimState.Idle;
                        _animSubIndex = 0;
                        _frameTimer = 0f;
                        _lastDustSubIndex = -1;
                    }
                }
            }
            else
            {
                bool moving = _moveInput.sqrMagnitude > 0.01f || actualSpeed > 0.30f;
                AnimState next = moving ? AnimState.Walk : AnimState.Idle;
                if (next != _state)
                {
                    _state = next;
                    _animSubIndex = 0;
                    _frameTimer = 0f;
                    _lastDustSubIndex = -1;
                }

                if (_state == AnimState.Walk)
                {
                    int runCount = smoothActive ? 6 : 4;
                    float speedRatio = Mathf.Clamp(actualSpeed / Mathf.Max(0.5f, moveSpeed), 0.35f, 1.35f);
                    float fps = (smoothActive ? baseRunFps : 8.7f) * speedRatio;
                    AdvanceFrames(dt, runCount, 1f / fps, loop: true);

                    // Spawn warm-earth pixel footstep dust puffs strictly on Contact A (0) and Contact B (3)!
                    int contactB = smoothActive ? 3 : 2;
                    if ((_animSubIndex == 0 || _animSubIndex == contactB) && _animSubIndex != _lastDustSubIndex && actualSpeed > 0.85f)
                    {
                        _lastDustSubIndex = _animSubIndex;
                        Vector2 dustDir = _rb != null && _rb.linearVelocity.sqrMagnitude > 0.1f ? _rb.linearVelocity.normalized : _facingVector;
                        _visuals?.TriggerFootstepDust(dustDir, count: 2, sizeMult: 0.54f);
                    }
                }
                else
                {
                    AdvanceFrames(dt, 4, 1f / Mathf.Max(1f, idleFps), loop: true);
                }
            }

            int stateCode = _state == AnimState.Walk ? 1 : (_state == AnimState.Dash ? 2 : (_state == AnimState.Attack ? 3 : 0));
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
                dt);

            if (_state == AnimState.Attack && !_attackHitTriggered)
            {
                bool readyForHit = _visuals != null ? _visuals.HasReachedSnapActive : (_animSubIndex >= 1);
                if (readyForHit)
                {
                    _attackHitTriggered = true;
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
                    return 12 + _facingDir * 4 + (_animSubIndex % 4);
                case AnimState.Attack:
                    return 24 + _facingDir * 4 + (_animSubIndex % 4);
                case AnimState.Dash:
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
            float reach = _currentSwingHeavy ? attackRange * 1.14f : attackRange;
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(0f, 0.35f) + dir * 0.72f;
            Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, reach);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.gameObject == gameObject || !_hitThisSwing.Add(col)) continue;

                RpgEnemyController enemy = col.GetComponentInParent<RpgEnemyController>();
                if (enemy != null)
                {
                    Vector2 kbDir = ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;
                    if (kbDir.sqrMagnitude < 0.01f) kbDir = dir;
                    bool isCritOrHeavy = _currentSwingHeavy || Random.value < 0.16f;
                    int dmg = isCritOrHeavy ? Mathf.RoundToInt(attackDamage * 1.38f) : attackDamage;
                    float kb = isCritOrHeavy ? attackKnockback * 1.28f : attackKnockback;
                    enemy.TakeDamage(dmg, kbDir * kb, isCritOrHeavy);
                }
            }
        }

        private void TryInteractNearest()
        {
            Vector2 checkPos = (Vector2)transform.position + new Vector2(0f, 0.25f);
            Collider2D[] hits = Physics2D.OverlapCircleAll(checkPos, interactRadius);
            IPlayerInteractable best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;
                IPlayerInteractable candidate = col.GetComponent<IPlayerInteractable>() ?? col.GetComponentInParent<IPlayerInteractable>();
                if (candidate == null || !candidate.CanInteract(this)) continue;

                float dSq = ((Vector2)col.transform.position - checkPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = candidate;
                }
            }

            best?.Interact(this);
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

            _attackAction = new InputAction("Attack", InputActionType.Button);
            _attackAction.AddBinding("<Mouse>/leftButton");
            _attackAction.AddBinding("<Keyboard>/j");
            _attackAction.AddBinding("<Gamepad>/buttonWest");

            _interactAction = new InputAction("Interact", InputActionType.Button);
            _interactAction.AddBinding("<Keyboard>/e");
            _interactAction.AddBinding("<Keyboard>/f");
            _interactAction.AddBinding("<Gamepad>/buttonSouth");

            _dashAction = new InputAction("Dash", InputActionType.Button);
            _dashAction.AddBinding("<Keyboard>/leftShift");
            _dashAction.AddBinding("<Keyboard>/space");
            _dashAction.AddBinding("<Gamepad>/buttonEast");
        }

        private void EnableInputActions(bool enable)
        {
            if (enable)
            {
                _moveAction?.Enable();
                _attackAction?.Enable();
                _interactAction?.Enable();
                _dashAction?.Enable();
            }
            else
            {
                _moveAction?.Disable();
                _attackAction?.Disable();
                _interactAction?.Disable();
                _dashAction?.Disable();
            }
        }
    }
}
