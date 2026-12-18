using System.Collections.Generic;
using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Player
{
    /// <summary>
    /// Controller chinh cho nhan vat Aren (RPG top-down 8 huong, dash, tuong tac, tan cong bang kiem).
    /// Luon khoa vu khi cho toi khi nguoi choi qua Map 1B va nhat thanh Kiem Co tai Be Kiem.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(ArenHybridEquipment))]
    public class ArenPlayerController : MonoBehaviour
    {
        public static ArenPlayerController Instance { get; private set; }

        private enum AnimState { Idle, Walk, Dash, Attack }

        [Header("RPG Movement & Combat")]
        [SerializeField] private float moveSpeed = 4.0f;
        [SerializeField] private float dashSpeed = 8.0f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 0.45f;
        [SerializeField] private float attackDuration = 0.34f;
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

        private InputAction _moveAction;
        private InputAction _attackAction;
        private InputAction _interactAction;
        private InputAction _dashAction;

        private Vector2 _moveInput;
        private Vector2 _facingVector = Vector2.down;
        private int _facingDir; // 0 = Down, 1 = Side, 2 = Up
        private bool _flipX;

        private AnimState _state = AnimState.Idle;
        private float _stateTimer;
        private float _frameTimer;
        private int _animSubIndex;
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

            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            BuildInputActions();
            SyncSwordVisual();
            _equipment.ApplyFrame(0, false);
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

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                SetBodyTint(_hitFlashTimer > 0f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white);
            }

            _moveInput = _moveAction.ReadValue<Vector2>();
            if (_moveInput.sqrMagnitude > 1f) _moveInput.Normalize();

            if (_state != AnimState.Attack && _state != AnimState.Dash && _moveInput.sqrMagnitude > 0.01f)
            {
                UpdateFacingFromVector(_moveInput);
            }

            if (_interactAction.WasPressedThisFrame())
            {
                TryInteractNearest();
            }

            if (_dashAction.WasPressedThisFrame() && _dashCooldownTimer <= 0f && _state != AnimState.Attack)
            {
                StartDash();
            }

            if (_attackAction.WasPressedThisFrame() && PlayerProgressState.Instance.HasSword && _state != AnimState.Attack && _state != AnimState.Dash)
            {
                StartAttack();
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
                    break;
                case AnimState.Attack:
                    desiredVelocity = Vector2.zero;
                    break;
                default:
                    desiredVelocity = _moveInput * moveSpeed;
                    break;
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

            _equipment.ApplyFrame(ResolveCurrentFrameIndex(), _flipX);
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
                }
                PlayerProgressState.Instance.PendingSpawnMarker = null;
            }
        }

        private void RefreshBodyShadow()
        {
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

        private void UpdateFacingFromVector(Vector2 dir)
        {
            _facingVector = dir.normalized;
            if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y) + 0.05f)
            {
                _facingDir = 1;
                _flipX = dir.x < 0f;
            }
            else
            {
                _facingDir = dir.y > 0f ? 2 : 0;
                _flipX = false;
            }
        }

        private void StartDash()
        {
            _state = AnimState.Dash;
            _stateTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;
            _frameTimer = 0f;
            _animSubIndex = 0;
            if (_moveInput.sqrMagnitude > 0.01f) UpdateFacingFromVector(_moveInput);
        }

        private void StartAttack()
        {
            _state = AnimState.Attack;
            _stateTimer = attackDuration;
            _frameTimer = 0f;
            _animSubIndex = 0;
            _attackHitTriggered = false;
            _hitThisSwing.Clear();
        }

        private void UpdateAnimationState(float dt)
        {
            if (_state == AnimState.Dash)
            {
                _stateTimer -= dt;
                AdvanceFrames(dt, 2, 0.08f, loop: false);
                if (_stateTimer <= 0f)
                {
                    _state = _moveInput.sqrMagnitude > 0.01f ? AnimState.Walk : AnimState.Idle;
                    _animSubIndex = 0;
                    _frameTimer = 0f;
                }
            }
            else if (_state == AnimState.Attack)
            {
                _stateTimer -= dt;
                float step = attackDuration / 4f;
                AdvanceFrames(dt, 4, step, loop: false);

                if (!_attackHitTriggered && _animSubIndex >= 1)
                {
                    _attackHitTriggered = true;
                    PerformSwordSweepHit();
                }

                if (_stateTimer <= 0f)
                {
                    _state = _moveInput.sqrMagnitude > 0.01f ? AnimState.Walk : AnimState.Idle;
                    _animSubIndex = 0;
                    _frameTimer = 0f;
                }
            }
            else
            {
                AnimState next = _moveInput.sqrMagnitude > 0.01f ? AnimState.Walk : AnimState.Idle;
                if (next != _state)
                {
                    _state = next;
                    _animSubIndex = 0;
                    _frameTimer = 0f;
                }
                AdvanceFrames(dt, 4, _state == AnimState.Walk ? 0.12f : 0.17f, loop: true);
            }

            _equipment.ApplyFrame(ResolveCurrentFrameIndex(), _flipX);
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

        private int ResolveCurrentFrameIndex()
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
            Vector2 dir = _facingVector.sqrMagnitude > 0.01f ? _facingVector.normalized : Vector2.down;
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(0f, 0.35f) + dir * 0.72f;
            Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackRange);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.gameObject == gameObject || !_hitThisSwing.Add(col)) continue;

                RpgEnemyController enemy = col.GetComponentInParent<RpgEnemyController>();
                if (enemy != null)
                {
                    Vector2 kbDir = ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;
                    if (kbDir.sqrMagnitude < 0.01f) kbDir = dir;
                    enemy.TakeDamage(attackDamage, kbDir * attackKnockback);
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
