using System;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems.Boss
{
    /// <summary>
    /// 2-Phase Soulslike Boss Controller for Map 1D ("Hộ Vệ Cổ Điện").
    /// State Machine: Intro -> Phase1 -> PhaseTransition -> Phase2 -> DeathSequence -> Defeated.
    ///
    /// Multi-Part Hierarchy (under VisualRoot, ~3x player height):
    ///   VisualRoot/Cloak
    ///   VisualRoot/Body (swaps Phase 1 armored sentinel -> Phase 2 void-cracked form)
    ///   VisualRoot/ShieldPivot/Shield (Phase 1 front Tower Shield DR + sparks, shatters on Phase Transition)
    ///   VisualRoot/WeaponPivot/Weapon (Phase 1 Halberd -> Phase 2 Giant Void Scythe)
    ///   VisualRoot/TendrilRoot (activates in Phase 2 with writhing void tendrils)
    ///
    /// Strictly Unity 6.3 LTS safe:
    /// - linearVelocity, FindFirstObjectByType, lazy MaterialPropertyBlock, guaranteed Time.timeScale = 1f restore.
    /// - Preserves boss_guardian_map1d defeat persistence, Chapter1QuestDriver notification, and BossArenaPortalGate unlock.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossGuardianController : MonoBehaviour
    {
        public enum BossState
        {
            Dormant = 0,
            Intro = 1,
            Phase1 = 2,
            PhaseTransition = 3,
            Phase2 = 4,
            DeathSequence = 5,
            Defeated = 6
        }

        private enum AttackType
        {
            None = 0,
            // Phase 1
            HalberdSweep = 1,
            RuneCircleSlam = 2,
            LaserThrust = 3,
            SpearFanVolley = 4,
            // Phase 2
            ScytheCombo = 10,
            TendrilFanSweep = 11,
            TargetLockedRuneBurst = 12
        }

        private enum AttackSubPhase
        {
            Windup = 0,
            Active = 1,
            ComboWindup2 = 2,
            ComboActive2 = 3,
            Recovery = 4
        }

        public static BossGuardianController ActiveInstance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveInstance = null;
        }

        [Header("Configuration")]
        [SerializeField] private BossGuardianConfig config;
        [SerializeField] private BossArenaPortalGate linkedPortalGate;

        // Public properties read by BossHealthBarHud & combat pipeline
        public BossState CurrentState => _state;
        public int CurrentHp => _currentHp;
        public int MaxHp => _config != null ? _config.maxHp : 2000;
        public float HpRatio => MaxHp > 0 ? Mathf.Clamp01((float)_currentHp / MaxHp) : 0f;
        public float Phase2Threshold => _config != null ? _config.phase2HpThreshold : 0.50f;
        public bool IsPhase2 => _state == BossState.Phase2
            || ((_state == BossState.PhaseTransition || _state == BossState.DeathSequence || _state == BossState.Defeated) && _transitionSwappedForm);
        public bool IsEngaged => _engaged && _state != BossState.Dormant && _state != BossState.Defeated;
        public bool IsDead => _state == BossState.DeathSequence || _state == BossState.Defeated;
        public bool IsInvulnerable => _state == BossState.Intro || _state == BossState.PhaseTransition || _state == BossState.DeathSequence || _state == BossState.Defeated;
        public string DisplayTitle => IsPhase2
            ? (_config != null ? _config.phase2Title : "Hộ Vệ Cổ Điện — Sương Rỗng Thức Tỉnh")
            : (_config != null ? _config.phase1Title : "Hộ Vệ Cổ Điện");

        public event Action OnPhaseTransitionStarted;
        public event Action OnPhase2Entered;
        public event Action OnBossDefeated;

        // Runtime config & core references
        private BossGuardianConfig _config;
        private Rigidbody2D _rb;
        private CircleCollider2D _solidFootCollider;
        private CapsuleCollider2D _hurtboxCollider;
        private SortingGroup _sortingGroup;
        private CameraFollow2D _camFollow;

        // Multi-part hierarchy (hand-calibrated to real 128x160 @ 64 PPU boss_body_p1/p2 gauntlets)
        private static readonly Vector3 WeaponRestLocalPos = new Vector3(0.43f, 0.68f, 0f);
        private static readonly Vector3 ShieldRestLocalPos = new Vector3(-0.42f, 0.70f, 0f);
        private static readonly Vector3 ShieldPunishLocalPos = new Vector3(-0.74f, 0.52f, 0f);

        private Transform _visualRoot;
        private BossProceduralAnimator _rigAnim;
        private SpriteRenderer _unifiedBossSr;
        private bool _isUnifiedMode;
        private bool _isBackWalking;
        private bool _facingLeft;
        private float _sheetAnimTimer;
        private int _lastWalkStepIndex = -1;
        private Vector3 _unifiedJuiceScale = Vector3.one;
        private float _unifiedJuiceLeanDeg;
        private float _unifiedJuiceOffsetY;
        private SpriteRenderer _dormantStatueSr;
        private SpriteRenderer _groundShadowSr;
        private SpriteRenderer _phase2AuraSr;
        private SpriteRenderer _cloakSr;
        private SpriteRenderer _bodySr;
        private Transform _shieldPivot;
        private SpriteRenderer _shieldSr;
        private Transform _weaponPivot;
        private SpriteRenderer _weaponSr;
        private Transform _tendrilRoot;
        private readonly List<Transform> _tendrilParts = new List<Transform>(4);
        private Light2D _auraLight;
        private SpriteRenderer[] _flashRenderers;

        // State machine
        private BossState _state = BossState.Dormant;
        private int _currentHp;
        private bool _engaged;
        private float _stateTimer;
        private float _animTime;
        private float _stepSfxTimer;
        private Vector2 _facingDir = Vector2.down;
        private Vector3 _prevWorldPos;
        private Vector2 _frameWorldVelocity;
        private bool _isMovingThisFrame;
        private BossProceduralAnimator.PoseState _desiredRigPose = BossProceduralAnimator.PoseState.Idle;

        // Attack execution state
        private AttackType _activeAttack = AttackType.None;
        private AttackSubPhase _attackSubPhase;
        private float _attackTimer;
        private Vector2 _attackDir = Vector2.down;
        private bool _attackHitDone;
        private bool _comboFollowupQueued;
        private float _thrustTraveled;
        private float _thrustDustTimer;
        private float _globalAttackCooldown;
        private readonly Dictionary<AttackType, float> _skillCooldowns = new Dictionary<AttackType, float>();
        private BossRuneCircleTelegraph _activeRuneTelegraph;
        private BossLaserArrowTelegraph _activeLaserTelegraph;
        private BossConeSectorTelegraph _activeConeTelegraph;
        private readonly List<BossLaserArrowTelegraph> _activeVolleyLines = new List<BossLaserArrowTelegraph>(4);

        // Phase transition / death / hit feedback state
        private bool _transitionSwappedForm;
        private bool _transitionShockwaveFired;
        private bool _deathClimaxFired;
        private bool _outroStarted;
        private bool _outroCompleted;
        private bool _deathRewardsGranted;
        private bool _cameraOverrideActive;
        private float _hitstopRemainingUnscaled;
        private bool _ownsTimeScaleSlow;
        private float _hitFlashTimer;
        private Color _hitFlashColor = Color.white;
        private float _shieldShakeTimer;
        private float _visualRecoilTimer;
        private Vector2 _visualRecoilDir;
        private MaterialPropertyBlock _mpb;

        private readonly RaycastHit2D[] _moveCastBuffer = new RaycastHit2D[12];
        private GameObject _victoryBannerObj;

        public void SetConfig(BossGuardianConfig cfg) => config = cfg;
        public void SetLinkedPortalGate(BossArenaPortalGate gate) => linkedPortalGate = gate;

        private void Awake()
        {
            ActiveInstance = this;
            _config = config != null ? config : BossGuardianConfig.LoadOrDefault();
            _prevWorldPos = transform.position;
            _currentHp = _config.maxHp;

            DisableLegacyComponents();
            SetupPhysicsAndColliders();
            BuildMultiPartHierarchy();

            if (linkedPortalGate == null)
            {
                linkedPortalGate = FindFirstObjectByType<BossArenaPortalGate>();
            }
        }

        private void Start()
        {
            _camFollow = Camera.main != null
                ? Camera.main.GetComponent<CameraFollow2D>()
                : FindFirstObjectByType<CameraFollow2D>();

            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsBossDefeated(_config.bossId))
            {
                EnterAlreadyDefeatedState();
                return;
            }

            // Ensure Boss starts framed visibly on/near the upper edge of the central octagonal dais
            if (transform.position.y > 2.45f)
            {
                Vector3 framedPos = new Vector3(transform.position.x, 2.15f, transform.position.z);
                transform.position = framedPos;
                if (_rb != null) _rb.position = framedPos;
            }

            EnterDormantState();
        }

        private void EnterDormantState()
        {
            _state = BossState.Dormant;
            _engaged = false;
            _stateTimer = 0f;
            ApplyPhaseVisuals(phase2: false);

            if (_dormantStatueSr != null) _dormantStatueSr.gameObject.SetActive(true);
            if (_visualRoot != null) _visualRoot.gameObject.SetActive(false);
            if (_groundShadowSr != null)
            {
                _groundShadowSr.gameObject.SetActive(true);
                _groundShadowSr.color = new Color(1f, 1f, 1f, 0.78f);
            }
            if (_auraLight != null) _auraLight.enabled = false;

            // Keep return portal unlocked while Boss is Dormant (seals cleanly when Boss wakes!)
            if (linkedPortalGate != null)
            {
                linkedPortalGate.SetDormantOpen();
            }
        }

        private void OnDisable()
        {
            RestoreTimeScaleAndCameraSafely();
            CancelAllActiveTelegraphs();
        }

        private void OnDestroy()
        {
            RestoreTimeScaleAndCameraSafely();
            CancelAllActiveTelegraphs();
            if (_victoryBannerObj != null) Destroy(_victoryBannerObj);
            if (ActiveInstance == this)
            {
                if (BossCutsceneHud.IsPlaying)
                {
                    BossCutsceneHud hud = FindFirstObjectByType<BossCutsceneHud>();
                    if (hud != null) hud.ForceAbortAndRestore();
                }
                ActiveInstance = null;
            }
        }

        // =========================================================================
        // Setup & Multi-Part Hierarchy Construction
        // =========================================================================

        private void DisableLegacyComponents()
        {
            // Ensure legacy single-sprite RpgEnemyController / Animator on reused Boss_Guardian prefab
            // never fights the new 2-phase Multi-Part controller.
            RpgEnemyController legacy = GetComponent<RpgEnemyController>();
            if (legacy != null) legacy.enabled = false;

            Animator legacyAnim = GetComponent<Animator>();
            if (legacyAnim != null) legacyAnim.enabled = false;

            SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
            if (rootSr != null) rootSr.enabled = false;

            EnemyOverheadHealthBar overhead = GetComponent<EnemyOverheadHealthBar>();
            if (overhead != null) overhead.enabled = false;
        }

        private void SetupPhysicsAndColliders()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.linearDamping = 8f;
            _rb.mass = 120f; // Immovable feel against player bumps

            // Clean solid footprint collider at feet for arena walls
            Collider2D[] existing = GetComponents<Collider2D>();
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] is CircleCollider2D cc && !cc.isTrigger && _solidFootCollider == null)
                    _solidFootCollider = cc;
                else if (existing[i] is CapsuleCollider2D cap && cap.isTrigger && _hurtboxCollider == null)
                    _hurtboxCollider = cap;
                else
                    existing[i].enabled = false;
            }

            if (_solidFootCollider == null) _solidFootCollider = gameObject.AddComponent<CircleCollider2D>();
            _solidFootCollider.isTrigger = false;
            _solidFootCollider.radius = 0.84f;
            _solidFootCollider.offset = new Vector2(0f, 0.34f);

            if (_hurtboxCollider == null) _hurtboxCollider = gameObject.AddComponent<CapsuleCollider2D>();
            _hurtboxCollider.isTrigger = true;
            _hurtboxCollider.direction = CapsuleDirection2D.Vertical;
            _hurtboxCollider.size = new Vector2(2.15f, 3.15f);
            _hurtboxCollider.offset = new Vector2(0f, 1.48f);

            _sortingGroup = GetComponent<SortingGroup>();
            if (_sortingGroup == null) _sortingGroup = gameObject.AddComponent<SortingGroup>();
            _sortingGroup.sortingLayerName = "Y_Sorted";
            _sortingGroup.sortingOrder = 0;
        }

        private static bool HasCompleteUnifiedSheets(BossGuardianConfig cfg)
        {
            if (cfg == null || !cfg.useUnifiedSpriteSheets) return false;
            return cfg.p1WalkFrames != null && cfg.p1WalkFrames.Length >= 4 && cfg.p1WalkFrames[0] != null
                && cfg.p2WalkFrames != null && cfg.p2WalkFrames.Length >= 4 && cfg.p2WalkFrames[0] != null
                && cfg.p1AttackWindup != null && cfg.p1AttackCleave != null && cfg.p1AttackThrust != null && cfg.p1AttackSlam != null
                && cfg.p2AttackWindup != null && cfg.p2AttackCleave != null && cfg.p2AttackThrust != null && cfg.p2AttackKneelSlam != null;
        }

        private void BuildMultiPartHierarchy()
        {
            float sc = Mathf.Clamp(_config != null ? _config.visualScaleMultiplier : 1.42f, 0.6f, 2.0f);
            _isUnifiedMode = HasCompleteUnifiedSheets(_config);

            // Smooth Bilinear elliptical grounding shadow scaled proportionally to Boss & Dormant Statue
            _groundShadowSr = FindOrCreatePartSprite(transform, "GroundShadow", "GroundDetail", 6, new Vector3(0f, 0.04f, 0f));
            _groundShadowSr.sprite = BossTelegraphVfx.GetSoftShadowSprite(_config);
            _groundShadowSr.transform.localScale = new Vector3(1.24f * sc, 0.98f * sc, 1f);
            _groundShadowSr.color = new Color(1f, 1f, 1f, 0.84f);

            // VisualRoot (~2.7-2.9x Aren height via 141px standing knight @ 64 PPU * 1.42x = ~3.13u)
            Transform vr = transform.Find("VisualRoot");
            if (vr == null)
            {
                GameObject vrGo = new GameObject("VisualRoot");
                vrGo.transform.SetParent(transform, false);
                vr = vrGo.transform;
            }
            _visualRoot = vr;
            _visualRoot.localPosition = Vector3.zero;
            _visualRoot.localScale = new Vector3(sc, sc, 1f);

            // Dormant kneeling statue sprite (exact same 141px scale as standing P1 -> zero scale pop on wake!)
            _dormantStatueSr = FindOrCreatePartSprite(transform, "DormantStatue", "Y_Sorted", 2, Vector3.zero);
            _dormantStatueSr.transform.localScale = new Vector3(sc, sc, 1f);
            if (_config != null && _config.dormantStatueSprite != null)
            {
                _dormantStatueSr.sprite = _config.dormantStatueSprite;
                _dormantStatueSr.color = Color.white;
            }
            else
            {
                _dormantStatueSr.sprite = BossGuardianVisualFactory.GetBodyPhase1(_config);
                _dormantStatueSr.color = new Color(0.56f, 0.58f, 0.64f, 1f);
            }
            _dormantStatueSr.gameObject.SetActive(false);

            // 0. Subtle behind-body Phase 2 dark-violet aura (strictly below Boss sprite so silhouette stays crisp!)
            _phase2AuraSr = FindOrCreatePartSprite(_visualRoot, "Phase2Aura", "Y_Sorted", -1, new Vector3(0f, 1.08f, 0f));
            _phase2AuraSr.sprite = BossTelegraphVfx.GetSoftAuraSprite();
            _phase2AuraSr.transform.localScale = new Vector3(2.85f, 3.10f, 1f);
            _phase2AuraSr.color = new Color(0.56f, 0.11f, 0.23f, 0.28f); // #8F1D3A rich wine-crimson
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _phase2AuraSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _phase2AuraSr.gameObject.SetActive(false);

            // Unified 24-Frame SpriteRenderer (primary renderer when useUnifiedSpriteSheets is enabled & wired)
            _unifiedBossSr = FindOrCreatePartSprite(_visualRoot, "UnifiedBossSprite", "Y_Sorted", 2, Vector3.zero);
            if (_isUnifiedMode)
            {
                _unifiedBossSr.sprite = _config.p1WalkFrames[0];
                _unifiedBossSr.gameObject.SetActive(true);
            }
            else
            {
                _unifiedBossSr.gameObject.SetActive(false);
            }

            // Legacy Multi-Part hierarchy (kept strictly hidden/disabled when _isUnifiedMode is true!)
            Sprite cloakSprite = BossGuardianVisualFactory.GetCloak(_config);
            _cloakSr = FindOrCreatePartSprite(_visualRoot, "Cloak", "Y_Sorted", 0, new Vector3(0f, 0.04f, 0f));
            _cloakSr.sprite = cloakSprite;

            Transform tr = _visualRoot.Find("TendrilRoot");
            if (tr == null)
            {
                GameObject trGo = new GameObject("TendrilRoot");
                trGo.transform.SetParent(_visualRoot, false);
                tr = trGo.transform;
            }
            _tendrilRoot = tr;
            _tendrilRoot.localPosition = new Vector3(0f, 1.15f, 0f);
            _tendrilParts.Clear();
            Sprite tendrilSp = BossGuardianVisualFactory.GetTendrilOverlay(_config);
            float[] tendrilAngles = { 54f, 26f, -26f, -54f };
            for (int i = 0; i < tendrilAngles.Length; i++)
            {
                SpriteRenderer tsr = FindOrCreatePartSprite(_tendrilRoot, $"Tendril_{i}", "Y_Sorted", 1,
                    new Vector3((i < 2 ? -0.38f : 0.38f), 0.05f, 0f));
                tsr.sprite = tendrilSp;
                tsr.transform.localRotation = Quaternion.Euler(0f, 0f, tendrilAngles[i]);
                tsr.transform.localScale = new Vector3(0.68f, 0.78f, 1f);
                _tendrilParts.Add(tsr.transform);
            }
            _tendrilRoot.gameObject.SetActive(false);

            Sprite bodyP1Sprite = BossGuardianVisualFactory.GetBodyPhase1(_config);
            _bodySr = FindOrCreatePartSprite(_visualRoot, "Body", "Y_Sorted", 2, Vector3.zero);
            _bodySr.sprite = bodyP1Sprite;

            Transform wp = _visualRoot.Find("WeaponPivot");
            if (wp == null)
            {
                GameObject wpGo = new GameObject("WeaponPivot");
                wpGo.transform.SetParent(_visualRoot, false);
                wp = wpGo.transform;
            }
            _weaponPivot = wp;
            _weaponPivot.localPosition = WeaponRestLocalPos;
            _weaponSr = FindOrCreatePartSprite(_weaponPivot, "Weapon", "Y_Sorted", 3, Vector3.zero);
            _weaponSr.sprite = BossGuardianVisualFactory.GetHalberd(_config);

            Transform sp = _visualRoot.Find("ShieldPivot");
            if (sp == null)
            {
                GameObject spGo = new GameObject("ShieldPivot");
                spGo.transform.SetParent(_visualRoot, false);
                sp = spGo.transform;
            }
            _shieldPivot = sp;
            _shieldPivot.localPosition = ShieldRestLocalPos;
            _shieldSr = FindOrCreatePartSprite(_shieldPivot, "Shield", "Y_Sorted", 4, Vector3.zero);
            _shieldSr.sprite = BossGuardianVisualFactory.GetTowerShield(_config);

            if (_isUnifiedMode)
            {
                // Disable ALL legacy detached paper-doll parts & deformable meshes so zero orphaned pieces ever render
                if (_bodySr != null) _bodySr.gameObject.SetActive(false);
                if (_cloakSr != null) _cloakSr.gameObject.SetActive(false);
                if (_weaponPivot != null) _weaponPivot.gameObject.SetActive(false);
                if (_shieldPivot != null) _shieldPivot.gameObject.SetActive(false);
                if (_tendrilRoot != null) _tendrilRoot.gameObject.SetActive(false);
                Transform oldBodyMesh = _visualRoot.Find("BodyMesh");
                if (oldBodyMesh != null) oldBodyMesh.gameObject.SetActive(false);
                Transform oldCloakMesh = _visualRoot.Find("CloakMesh");
                if (oldCloakMesh != null) oldCloakMesh.gameObject.SetActive(false);
                if (TryGetComponent<BossProceduralAnimator>(out var existingRig)) existingRig.enabled = false;
                _rigAnim = null;
            }
            else
            {
                if (!TryGetComponent<BossProceduralAnimator>(out _rigAnim))
                {
                    _rigAnim = gameObject.AddComponent<BossProceduralAnimator>();
                }
                _rigAnim.enabled = true;
                Material spriteMat = _bodySr != null ? _bodySr.sharedMaterial : null;
                _rigAnim.Initialize(_visualRoot, bodyP1Sprite, cloakSprite, spriteMat);
                _rigAnim.OnFootPlanted -= HandleFootPlanted;
                _rigAnim.OnFootPlanted += HandleFootPlanted;
                if (_bodySr != null) _bodySr.enabled = false;
                if (_cloakSr != null) _cloakSr.enabled = false;
            }

            // 6. Boss Aura Light2D (scaled proportionally to imposing presence)
            Transform lightTf = transform.Find("BossAuraLight");
            GameObject lightGo = lightTf != null ? lightTf.gameObject : new GameObject("BossAuraLight");
            if (lightTf == null) lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.10f * sc, 0f);
            if (!lightGo.TryGetComponent<Light2D>(out _auraLight))
            {
                _auraLight = lightGo.AddComponent<Light2D>();
            }
            _auraLight.lightType = Light2D.LightType.Point;
            _auraLight.color = new Color(0.58f, 0.32f, 0.96f, 1f);
            _auraLight.intensity = 0.85f;
            _auraLight.pointLightInnerRadius = 0.55f * sc;
            _auraLight.pointLightOuterRadius = 4.2f * sc;
            _auraLight.falloffIntensity = 0.60f;

            _flashRenderers = _isUnifiedMode
                ? new[] { _unifiedBossSr }
                : new[] { _weaponSr, _shieldSr };
        }

        private void HandleFootPlanted(float localFootX)
        {
            if (_state != BossState.Phase1 && _state != BossState.Phase2) return;
            if (_stepSfxTimer > 0f) return;

            _stepSfxTimer = IsPhase2 ? 0.24f : 0.30f;
            PlayBossSfx(_config.sfxStep, fallbackStep: true, vol: 0.48f);

            float flipSign = _isUnifiedMode
                ? (_facingLeft ? -1f : 1f)
                : ((_visualRoot != null && _visualRoot.localScale.x < 0f) ? -1f : 1f);
            float sc = Mathf.Clamp(_config != null ? _config.visualScaleMultiplier : 1.42f, 0.6f, 2.0f);
            Vector3 footWorldPos = transform.position + new Vector3(localFootX * flipSign * sc, 0.06f, 0f);
            BossTelegraphVfx.SpawnFootstepDustPuff(footWorldPos, _config);
        }

        private static SpriteRenderer FindOrCreatePartSprite(Transform parent, string childName, string sortingLayer, int order, Vector3 localPos)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            if (existing == null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (!go.TryGetComponent<SpriteRenderer>(out var sr))
            {
                sr = go.AddComponent<SpriteRenderer>();
            }
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            return sr;
        }

        private void ApplyPhaseVisuals(bool phase2)
        {
            if (_isUnifiedMode)
            {
                if (_unifiedBossSr != null)
                {
                    _unifiedBossSr.gameObject.SetActive(true);
                    _unifiedBossSr.sprite = phase2 ? _config.p2WalkFrames[0] : _config.p1WalkFrames[0];
                }
                if (_shieldPivot != null) _shieldPivot.gameObject.SetActive(false);
                if (_weaponPivot != null) _weaponPivot.gameObject.SetActive(false);
                if (_tendrilRoot != null) _tendrilRoot.gameObject.SetActive(false);
            }
            else
            {
                Sprite bodySp = phase2
                    ? BossGuardianVisualFactory.GetBodyPhase2(_config)
                    : BossGuardianVisualFactory.GetBodyPhase1(_config);

                if (_bodySr != null) _bodySr.sprite = bodySp;
                if (_rigAnim != null)
                {
                    _rigAnim.SetBodySprite(bodySp);
                    _rigAnim.SetCloakSprite(BossGuardianVisualFactory.GetCloak(_config));
                }
                if (_weaponSr != null)
                {
                    _weaponSr.sprite = phase2
                        ? BossGuardianVisualFactory.GetScythe(_config)
                        : BossGuardianVisualFactory.GetHalberd(_config);
                }
                if (_shieldPivot != null) _shieldPivot.gameObject.SetActive(!phase2);
                if (_tendrilRoot != null) _tendrilRoot.gameObject.SetActive(phase2);
            }

            if (_phase2AuraSr != null)
            {
                _phase2AuraSr.gameObject.SetActive(phase2);
            }
            if (_auraLight != null)
            {
                float sc = Mathf.Clamp(_config != null ? _config.visualScaleMultiplier : 1.42f, 0.6f, 2.0f);
                _auraLight.color = phase2
                    ? new Color(0.82f, 0.20f, 0.50f, 1f)
                    : new Color(0.56f, 0.34f, 0.96f, 1f);
                _auraLight.pointLightOuterRadius = (phase2 ? 4.5f : 4.1f) * sc;
            }
        }

        // =========================================================================
        // Damage Reception & Front Tower Shield Mechanics
        // =========================================================================

        public void TakeBossDamage(int rawDamage, Vector3 attackerWorldPos, Vector2 knockbackImpulse, bool isHeavyOrCrit)
        {
            if (rawDamage <= 0) return;

            // Ranged or melee strike against the Dormant statue wakes the Boss cleanly!
            if (_state == BossState.Dormant)
            {
                WakeFromDormant();
                return;
            }

            if (IsInvulnerable) return;

            Vector2 toAttacker = (Vector2)attackerWorldPos - (Vector2)transform.position;
            if (toAttacker.sqrMagnitude < 0.0001f) toAttacker = _facingDir;
            else toAttacker.Normalize();

            bool blockedByFrontShield = false;
            bool shieldExposedDuringRecovery = _activeAttack == AttackType.LaserThrust && _attackSubPhase == AttackSubPhase.Recovery;
            bool hasActiveShield = _isUnifiedMode || (_shieldPivot != null && _shieldPivot.gameObject.activeSelf);
            if (_state == BossState.Phase1 && !shieldExposedDuringRecovery && hasActiveShield)
            {
                float angleToAttacker = Vector2.Angle(_facingDir, toAttacker);
                if (angleToAttacker <= _config.frontShieldArcDegrees * 0.5f)
                {
                    blockedByFrontShield = true;
                }
            }

            int finalDamage = rawDamage;
            if (blockedByFrontShield)
            {
                finalDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage * (1f - _config.frontShieldDamageReduction)));
                _shieldShakeTimer = 0.22f;
                Vector3 sparkPos = (!_isUnifiedMode && _shieldPivot != null)
                    ? _shieldPivot.position
                    : (transform.position + (Vector3)(_facingDir * 0.72f) + new Vector3(0f, 1.15f, 0f));
                BossTelegraphVfx.SpawnShieldClangSparks(sparkPos, toAttacker);
                PlayBossSfx(_config.sfxShieldBlock, fallbackSkillGuard: true, vol: 0.96f);

                // Gentle metallic clang recoil on Aren when striking the Tower Shield head-on from close range
                ArenPlayerController player = ArenPlayerController.Instance;
                if (player != null && !player.IsDead && Vector2.Distance(player.transform.position, transform.position) <= 3.1f)
                {
                    player.ApplyExternalPushback(toAttacker * _config.frontShieldClangKnockback);
                }

                TriggerHitFlash(new Color(0.86f, 0.96f, 1.0f, 1f), 0.11f);
                if (_rigAnim != null) _rigAnim.TriggerShieldBrace(1.0f);
            }
            else
            {
                TriggerHitFlash(isHeavyOrCrit ? new Color(1f, 0.72f, 0.80f, 1f) : Color.white, 0.10f);
                _visualRecoilTimer = 0.12f;
                _visualRecoilDir = -toAttacker;
                if (_rigAnim != null)
                {
                    float flipSign = (_visualRoot != null && _visualRoot.localScale.x < 0f) ? -1f : 1f;
                    float localSign = (toAttacker.x * flipSign >= 0f) ? -1f : 1f;
                    _rigAnim.TriggerHitRecoil(localSign, isHeavyOrCrit ? 1.35f : 0.85f);
                }
                if (isHeavyOrCrit && CombatFeelManager.Instance != null)
                {
                    CombatFeelManager.Instance.TriggerCameraShake(-toAttacker, 0.08f, 0.09f);
                }
            }

            _currentHp = Mathf.Max(0, _currentHp - finalDamage);

            // Trigger Phase Transition at <= 50% HP
            if (_state == BossState.Phase1 && HpRatio <= _config.phase2HpThreshold && _currentHp > 0)
            {
                StartPhaseTransition();
                return;
            }

            // Trigger Death Sequence at 0 HP
            if (_currentHp <= 0 && _state != BossState.DeathSequence && _state != BossState.Defeated)
            {
                StartDeathSequence();
            }
        }

        // =========================================================================
        // Main Update Loop
        // =========================================================================

        private void Update()
        {
            if (_state == BossState.Defeated) return;

            // Safely pause hitstop/slow-mo if ESC menu is open
            if (EscMenuHud.IsMenuOpen)
            {
                if (_ownsTimeScaleSlow)
                {
                    _ownsTimeScaleSlow = false;
                    _hitstopRemainingUnscaled = 0f;
                    Time.timeScale = 1f;
                }
                return;
            }

            TickTimeScaleGuard();

            float dt = Time.deltaTime;
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _animTime += dt;
            if (_stepSfxTimer > 0f) _stepSfxTimer = Mathf.Max(0f, _stepSfxTimer - dt);

            _isMovingThisFrame = false;
            _desiredRigPose = BossProceduralAnimator.PoseState.Idle;

            TickVisualFeedback(dt);
            TickCooldownTimers(dt);

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && player.IsDead && _state != BossState.DeathSequence)
            {
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                UpdateIdlePartsAnimation(dt);
                StepProceduralRig(dt);
                return;
            }

            switch (_state)
            {
                case BossState.Dormant:
                    TickDormant(player);
                    break;
                case BossState.Intro:
                    TickIntro(player, dt);
                    break;
                case BossState.Phase1:
                    TickCombatPhase(player, phase2: false, dt);
                    break;
                case BossState.PhaseTransition:
                    TickPhaseTransition(udt);
                    break;
                case BossState.Phase2:
                    TickCombatPhase(player, phase2: true, dt);
                    break;
                case BossState.DeathSequence:
                    TickDeathSequence(udt);
                    break;
            }

            float rigDt = (_state == BossState.PhaseTransition || _state == BossState.DeathSequence) ? udt : dt;
            StepProceduralRig(rigDt);
            UpdateAuraAndSorting(dt);
        }

        private void StepProceduralRig(float dt)
        {
            if (dt > 0.0001f)
            {
                Vector3 delta = transform.position - _prevWorldPos;
                _frameWorldVelocity = new Vector2(delta.x / dt, delta.y / dt);
            }
            else
            {
                _frameWorldVelocity = Vector2.zero;
            }
            _prevWorldPos = transform.position;

            if (_visualRoot == null || !_visualRoot.gameObject.activeSelf) return;

            if (_isUnifiedMode)
            {
                UpdateUnifiedSpriteSheetFrame(dt);
                return;
            }

            if (_rigAnim == null) return;

            float flipSign = _visualRoot.localScale.x < 0f ? -1f : 1f;
            Vector2 localVel = new Vector2(_frameWorldVelocity.x * flipSign, _frameWorldVelocity.y);
            _rigAnim.SetPose(_desiredRigPose, IsPhase2);
            _rigAnim.StepAnimation(dt, localVel, _isMovingThisFrame, IsPhase2);
        }

        private void UpdateUnifiedSpriteSheetFrame(float dt)
        {
            if (_unifiedBossSr == null || _config == null) return;

            bool phase2 = IsPhase2;
            float baseScale = Mathf.Clamp(_config.visualScaleMultiplier, 0.6f, 2.0f);

            // 1. Directional Back-Walk hysteresis (prevents diagonal chase flicker!)
            bool canWalkAnim = _isMovingThisFrame && _activeAttack == AttackType.None
                && (_state == BossState.Phase1 || _state == BossState.Phase2);
            if (!canWalkAnim)
            {
                _isBackWalking = false;
            }
            else if (!_isBackWalking && _facingDir.y > 0.65f)
            {
                _isBackWalking = true;
                _sheetAnimTimer = 0f;
                _lastWalkStepIndex = -1;
            }
            else if (_isBackWalking && _facingDir.y < 0.45f)
            {
                _isBackWalking = false;
                _sheetAnimTimer = 0f;
                _lastWalkStepIndex = -1;
            }

            // 2. Horizontal flipX around torso-center pivot (0.50) — NEVER flip during Back-Walk!
            if (_isBackWalking)
            {
                _unifiedBossSr.flipX = false;
            }
            else
            {
                if (_facingDir.x < -0.16f) _facingLeft = true;
                else if (_facingDir.x > 0.16f) _facingLeft = false;
                _unifiedBossSr.flipX = _facingLeft;
            }

            // Keep VisualRoot scale positive in unified mode (flipX handles mirroring around torso center!)
            _visualRoot.localScale = new Vector3(baseScale, baseScale, 1f);

            // 3. Resolve exact 24-frame Sprite & lightweight squash/lean juice per state
            Sprite targetSprite = phase2 ? _config.p2WalkFrames[0] : _config.p1WalkFrames[0];
            Vector3 targetJuiceScale = Vector3.one;
            float targetLeanDeg = 0f;
            float targetBounceY = 0f;

            if (_state == BossState.DeathSequence)
            {
                targetSprite = _config.p2AttackKneelSlam != null ? _config.p2AttackKneelSlam : _config.p2WalkFrames[0];
                targetJuiceScale = new Vector3(1.02f, 0.96f, 1f);
            }
            else if (_state == BossState.PhaseTransition)
            {
                if (!_transitionSwappedForm)
                {
                    targetSprite = _config.p1AttackWindup;
                    float charge = Mathf.Clamp01(_stateTimer / 1.15f);
                    targetJuiceScale = new Vector3(1f - charge * 0.04f, 1f + charge * 0.05f, 1f);
                    targetBounceY = charge * 0.12f;
                }
                else if (_stateTimer < 2.30f)
                {
                    // Dramatic landing into P2 KneelSlam with 4 wide symmetric tendrils!
                    targetSprite = _config.p2AttackKneelSlam;
                    float slamT = Mathf.Clamp01((_stateTimer - 1.15f) / 0.35f);
                    targetJuiceScale = new Vector3(Mathf.Lerp(1.09f, 1.0f, slamT), Mathf.Lerp(0.88f, 1.0f, slamT), 1f);
                }
                else
                {
                    targetSprite = _config.p2WalkFrames[0];
                }
            }
            else if (_activeAttack != AttackType.None)
            {
                targetSprite = ResolveUnifiedAttackFrame(phase2, out targetJuiceScale, out targetLeanDeg, out targetBounceY);
            }
            else if (canWalkAnim)
            {
                float fps = _isBackWalking ? Mathf.Max(1f, _config.walkBackFps) : Mathf.Max(1f, _config.walkFps);
                _sheetAnimTimer += dt * fps;

                int rawStep;
                if (_isBackWalking)
                {
                    int[] order = (_config.walkBackFrameOrder != null && _config.walkBackFrameOrder.Length > 0)
                        ? _config.walkBackFrameOrder
                        : new[] { 0, 1, 2, 3 };
                    int seqIdx = Mathf.FloorToInt(_sheetAnimTimer) % order.Length;
                    int frameIdx = Mathf.Clamp(order[seqIdx], 0, 3);
                    Sprite[] backFrames = phase2 ? _config.p2WalkBackFrames : _config.p1WalkBackFrames;
                    targetSprite = (backFrames != null && frameIdx < backFrames.Length && backFrames[frameIdx] != null)
                        ? backFrames[frameIdx]
                        : (phase2 ? _config.p2WalkFrames[0] : _config.p1WalkFrames[0]);
                    rawStep = seqIdx;
                }
                else
                {
                    int frameIdx = Mathf.FloorToInt(_sheetAnimTimer) % 4;
                    Sprite[] walkFrames = phase2 ? _config.p2WalkFrames : _config.p1WalkFrames;
                    targetSprite = (walkFrames != null && frameIdx < walkFrames.Length && walkFrames[frameIdx] != null)
                        ? walkFrames[frameIdx]
                        : (phase2 ? _config.p2WalkFrames[0] : _config.p1WalkFrames[0]);
                    rawStep = frameIdx;
                    targetLeanDeg = _facingLeft ? 3.2f : -3.2f;
                }

                // Sync heavy footstep SFX & cool temple-stone dust puffs on alternating stride frames
                if (rawStep != _lastWalkStepIndex)
                {
                    _lastWalkStepIndex = rawStep;
                    if (rawStep == 1 || rawStep == 3 || (_isBackWalking && rawStep == 0))
                    {
                        HandleFootPlanted(rawStep == 1 ? -0.26f : 0.26f);
                    }
                }

                targetBounceY = Mathf.Abs(Mathf.Sin(_sheetAnimTimer * Mathf.PI * 0.5f)) * 0.042f;
                targetJuiceScale = new Vector3(1.01f, 0.99f, 1f);
            }
            else
            {
                // Idle: hold walk_0 with gentle ~2% vertical breathing squash-stretch
                _sheetAnimTimer = 0f;
                _lastWalkStepIndex = -1;
                float breath = Mathf.Sin(_animTime * (phase2 ? 3.4f : 2.35f));
                targetSprite = phase2 ? _config.p2WalkFrames[0] : _config.p1WalkFrames[0];
                targetJuiceScale = new Vector3(1f - breath * 0.010f, 1f + breath * 0.020f, 1f);
            }

            if (targetSprite != null) _unifiedBossSr.sprite = targetSprite;

            // Smoothly apply lightweight squash-stretch, lunge lean & bounce onto UnifiedBossSprite child
            float lerpK = 1f - Mathf.Exp(-18f * dt);
            _unifiedJuiceScale = Vector3.Lerp(_unifiedJuiceScale, targetJuiceScale, lerpK);
            _unifiedJuiceLeanDeg = Mathf.Lerp(_unifiedJuiceLeanDeg, targetLeanDeg, lerpK);
            _unifiedJuiceOffsetY = Mathf.Lerp(_unifiedJuiceOffsetY, targetBounceY, lerpK);

            Transform uTf = _unifiedBossSr.transform;
            uTf.localPosition = new Vector3(0f, _unifiedJuiceOffsetY, 0f);
            uTf.localScale = _unifiedJuiceScale;
            uTf.localRotation = Quaternion.Euler(0f, 0f, _unifiedJuiceLeanDeg);
        }

        private Sprite ResolveUnifiedAttackFrame(bool phase2, out Vector3 juiceScale, out float leanDeg, out float offsetY)
        {
            float dirSign = _facingLeft ? 1f : -1f; // positive Z rotation leans top LEFT, negative Z leans top RIGHT
            juiceScale = Vector3.one;
            leanDeg = 0f;
            offsetY = 0f;

            switch (_activeAttack)
            {
                case AttackType.HalberdSweep:
                    if (_attackSubPhase == AttackSubPhase.Windup)
                    {
                        juiceScale = new Vector3(1.03f, 0.95f, 1f);
                        leanDeg = -dirSign * 4.5f;
                        return _config.p1AttackWindup;
                    }
                    if (_attackSubPhase == AttackSubPhase.Active)
                    {
                        juiceScale = new Vector3(1.07f, 0.96f, 1f);
                        leanDeg = dirSign * 6.5f;
                        return _config.p1AttackCleave;
                    }
                    return _attackTimer > _config.halberdSweepRecovery * 0.65f ? _config.p1AttackCleave : _config.p1WalkFrames[0];

                case AttackType.LaserThrust:
                    if (_attackSubPhase == AttackSubPhase.Windup)
                    {
                        juiceScale = new Vector3(0.96f, 0.95f, 1f);
                        leanDeg = -dirSign * 3.0f;
                        return _config.p1AttackThrust;
                    }
                    if (_attackSubPhase == AttackSubPhase.Active)
                    {
                        juiceScale = new Vector3(1.10f, 0.93f, 1f);
                        leanDeg = dirSign * 5.0f;
                        return _config.p1AttackThrust;
                    }
                    return _attackTimer > _config.laserThrustRecovery * 0.55f ? _config.p1AttackThrust : _config.p1WalkFrames[0];

                case AttackType.RuneCircleSlam:
                    if (_attackSubPhase == AttackSubPhase.Windup)
                    {
                        juiceScale = new Vector3(0.96f, 1.06f, 1f);
                        offsetY = 0.08f;
                        return _config.p1AttackWindup;
                    }
                    if (_attackSubPhase == AttackSubPhase.Active)
                    {
                        juiceScale = new Vector3(1.08f, 0.90f, 1f);
                        return _config.p1AttackSlam;
                    }
                    return _attackTimer > _config.runeSlamRecovery * 0.55f ? _config.p1AttackSlam : _config.p1WalkFrames[0];

                case AttackType.SpearFanVolley:
                    if (_attackSubPhase == AttackSubPhase.Windup)
                    {
                        juiceScale = new Vector3(0.98f, 1.03f, 1f);
                        return _config.p1AttackWindup;
                    }
                    if (_attackSubPhase == AttackSubPhase.Active)
                    {
                        juiceScale = new Vector3(1.06f, 0.97f, 1f);
                        return _config.p1AttackThrust;
                    }
                    return _config.p1WalkFrames[0];

                case AttackType.ScytheCombo:
                    if (_attackSubPhase == AttackSubPhase.Windup)
                    {
                        juiceScale = new Vector3(0.97f, 1.05f, 1f);
                        leanDeg = -dirSign * 5.0f;
                        return _config.p2AttackWindup;
                    }
                    if (_attackSubPhase == AttackSubPhase.ComboWindup2)
                    {
                        juiceScale = new Vector3(1.07f, 0.96f, 1f);
                        leanDeg = dirSign * 6.5f;
                        return _config.p2AttackCleave;
                    }
                    if (_attackTimer > _config.scytheRecovery * 0.45f)
                    {
                        juiceScale = new Vector3(1.08f, 0.95f, 1f);
                        leanDeg = dirSign * 5.0f;
                        return _config.p2AttackThrust;
                    }
                    return _config.p2WalkFrames[0];

                case AttackType.TendrilFanSweep:
                    if (_attackSubPhase == AttackSubPhase.Windup)
                    {
                        juiceScale = new Vector3(0.97f, 1.05f, 1f);
                        return _config.p2AttackWindup;
                    }
                    if (_attackSubPhase == AttackSubPhase.Active)
                    {
                        juiceScale = new Vector3(1.08f, 0.95f, 1f);
                        leanDeg = dirSign * 6.0f;
                        return _config.p2AttackCleave;
                    }
                    return _attackTimer > _config.tendrilFanRecovery * 0.60f ? _config.p2AttackCleave : _config.p2WalkFrames[0];

                case AttackType.TargetLockedRuneBurst:
                    if (_attackSubPhase == AttackSubPhase.Windup)
                    {
                        juiceScale = new Vector3(0.96f, 1.06f, 1f);
                        offsetY = 0.06f;
                        return _config.p2AttackWindup;
                    }
                    if (_attackSubPhase == AttackSubPhase.Active)
                    {
                        juiceScale = new Vector3(1.08f, 0.91f, 1f);
                        return _config.p2AttackKneelSlam;
                    }
                    return _attackTimer > 0.25f ? _config.p2AttackKneelSlam : _config.p2WalkFrames[0];

                default:
                    return phase2 ? _config.p2WalkFrames[0] : _config.p1WalkFrames[0];
            }
        }

        private void TickTimeScaleGuard()
        {
            if (!_ownsTimeScaleSlow) return;

            _hitstopRemainingUnscaled -= Time.unscaledDeltaTime;
            if (_hitstopRemainingUnscaled <= 0f)
            {
                _ownsTimeScaleSlow = false;
                _hitstopRemainingUnscaled = 0f;
                Time.timeScale = 1f;
            }
        }

        private void BeginBriefSlowMo(float timeScale, float unscaledDuration)
        {
            if (EscMenuHud.IsMenuOpen) return;
            _ownsTimeScaleSlow = true;
            _hitstopRemainingUnscaled = Mathf.Max(0.03f, unscaledDuration);
            Time.timeScale = Mathf.Clamp(timeScale, 0.08f, 1f);
        }

        private void RestoreTimeScaleAndCameraSafely()
        {
            if (_ownsTimeScaleSlow)
            {
                _ownsTimeScaleSlow = false;
                _hitstopRemainingUnscaled = 0f;
                if (!EscMenuHud.IsMenuOpen) Time.timeScale = 1f;
            }
            if (_cameraOverrideActive)
            {
                _cameraOverrideActive = false;
                if (_camFollow != null) _camFollow.EndCinematicOverride(5.2f);
            }
            if (_camFollow != null)
            {
                _camFollow.SetLookAheadOffset(Vector2.zero, 5.0f);
            }
        }

        // =========================================================================
        // State 0: Dormant Statue & Awakening Intro Cutscene
        // =========================================================================

        private void TickDormant(ArenPlayerController player)
        {
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            if (player == null || player.IsDead) return;

            // Gentle non-locking arena-entry camera look-ahead so kneeling statue is framed before waking (zero jump on wake!)
            if (_camFollow != null)
            {
                float dy = transform.position.y - player.transform.position.y;
                float lookY = Mathf.Clamp(dy * 0.44f, 0f, 3.15f);
                _camFollow.SetLookAheadOffset(new Vector2(0f, lookY), 3.2f);
            }

            float wakeR = _config != null ? Mathf.Max(1.5f, _config.wakeRadius) : 3.5f;
            float dist = Vector2.Distance(player.transform.position, transform.position);
            if (dist <= wakeR)
            {
                WakeFromDormant();
            }
        }

        private void WakeFromDormant()
        {
            if (_state != BossState.Dormant) return;

            if (_camFollow != null) _camFollow.SetLookAheadOffset(Vector2.zero, 6.0f);
            _state = BossState.Intro;
            _engaged = true;
            _stateTimer = 0f;

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null)
            {
                Vector2 toP = (Vector2)player.transform.position - (Vector2)transform.position;
                if (toP.sqrMagnitude > 0.01f) _facingDir = toP.normalized;
            }

            bool isFirstRun = !BossCutsceneHud.HasSeenIntroThisRun;
            BossCutsceneHud hud = BossCutsceneHud.EnsureExists();
            hud.PlayIntroCutscene(
                boss: this,
                config: _config,
                isFirstRun: isFirstRun,
                onSwapToStanding: SwapDormantToStandingPhase1,
                onComplete: OnIntroCutsceneComplete);
        }

        private void SwapDormantToStandingPhase1()
        {
            if (_dormantStatueSr != null) _dormantStatueSr.gameObject.SetActive(false);
            if (_visualRoot != null) _visualRoot.gameObject.SetActive(true);
            ApplyPhaseVisuals(phase2: false);
            if (_auraLight != null) _auraLight.enabled = true;
            TriggerHitFlash(new Color(0.68f, 0.96f, 1.0f, 1f), 0.16f);
        }

        private void OnIntroCutsceneComplete()
        {
            if (_state == BossState.Defeated || _state == BossState.DeathSequence) return;

            // Guarantee standing form is active even if player skipped early
            if (_dormantStatueSr != null && _dormantStatueSr.gameObject.activeSelf)
            {
                SwapDormantToStandingPhase1();
            }

            if (linkedPortalGate == null) linkedPortalGate = FindFirstObjectByType<BossArenaPortalGate>();
            if (linkedPortalGate != null)
            {
                linkedPortalGate.SetLocked(true, immediate: true);
            }

            _state = BossState.Phase1;
            // Clean ~0.4s breather after "CHIẾN!" before Boss's first attack
            _globalAttackCooldown = 0.42f;
        }

        private void TickIntro(ArenPlayerController player, float dt)
        {
            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            if (player != null)
            {
                Vector2 toP = (Vector2)player.transform.position - (Vector2)transform.position;
                if (toP.sqrMagnitude > 0.01f) _facingDir = toP.normalized;
            }

            if (_visualRoot != null && _visualRoot.gameObject.activeSelf)
            {
                UpdateIdlePartsAnimation(dt);
            }

            // Safety fallback: if BossCutsceneHud was somehow aborted externally, proceed to Phase 1 cleanly
            if (!BossCutsceneHud.IsIntroPlaying)
            {
                OnIntroCutsceneComplete();
            }
        }

        // =========================================================================
        // States 1 & 3: Phase 1 & Phase 2 Combat AI
        // =========================================================================

        private void TickCombatPhase(ArenPlayerController player, bool phase2, float dt)
        {
            if (player == null || player.IsDead)
            {
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                UpdateIdlePartsAnimation(dt);
                return;
            }

            if (_activeAttack != AttackType.None)
            {
                TickActiveAttack(player, phase2, dt);
                return;
            }

            // Chase / position smoothly toward player
            Vector2 toPlayer = (Vector2)player.transform.position - (Vector2)transform.position;
            float dist = toPlayer.magnitude;
            if (dist > 0.01f) _facingDir = Vector2.Lerp(_facingDir, toPlayer / dist, Mathf.Clamp01(dt * (phase2 ? 9.5f : 6.0f))).normalized;

            float moveSpeed = _config.phase1MoveSpeed * (phase2 ? _config.phase2SpeedMultiplier : 1.0f);
            float preferredGap = phase2 ? 2.15f : 2.05f;
            if (dist > preferredGap)
            {
                float moved = MoveSafely(_facingDir, moveSpeed, dt);
                if (moved > 0.0005f)
                {
                    _isMovingThisFrame = true;
                    _desiredRigPose = BossProceduralAnimator.PoseState.Walk;
                }
            }
            else if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }

            UpdateIdlePartsAnimation(dt);

            if (_globalAttackCooldown > 0f) return;

            AttackType chosen = SelectNextAttack(dist, phase2);
            if (chosen != AttackType.None)
            {
                StartAttack(chosen, player, phase2);
            }
        }

        private AttackType SelectNextAttack(float distToPlayer, bool phase2)
        {
            if (!phase2)
            {
                // Phase 1 skill selection weighted by distance & cooldowns
                if (distToPlayer <= _config.halberdSweepRange + 0.35f && IsSkillReady(AttackType.HalberdSweep))
                    return AttackType.HalberdSweep;
                if (distToPlayer <= _config.runeSlamRadius + 0.9f && IsSkillReady(AttackType.RuneCircleSlam))
                    return AttackType.RuneCircleSlam;
                if (distToPlayer >= 3.2f && distToPlayer <= _config.laserThrustLength + 2.5f && IsSkillReady(AttackType.LaserThrust))
                    return AttackType.LaserThrust;
                if (distToPlayer >= 3.8f && IsSkillReady(AttackType.SpearFanVolley))
                    return AttackType.SpearFanVolley;
                if (IsSkillReady(AttackType.RuneCircleSlam)) return AttackType.RuneCircleSlam;
                if (IsSkillReady(AttackType.HalberdSweep) && distToPlayer <= _config.halberdSweepRange + 1.2f) return AttackType.HalberdSweep;
                return AttackType.None;
            }
            else
            {
                // Phase 2 aggressive skill selection
                if (distToPlayer <= _config.scytheRange + 0.55f && IsSkillReady(AttackType.ScytheCombo))
                    return AttackType.ScytheCombo;
                if (distToPlayer <= _config.tendrilFanRange + 1.2f && IsSkillReady(AttackType.TendrilFanSweep))
                    return AttackType.TendrilFanSweep;
                if (IsSkillReady(AttackType.TargetLockedRuneBurst))
                    return AttackType.TargetLockedRuneBurst;
                if (IsSkillReady(AttackType.ScytheCombo) && distToPlayer <= _config.scytheRange + 1.8f)
                    return AttackType.ScytheCombo;
                return AttackType.None;
            }
        }

        private void StartAttack(AttackType type, ArenPlayerController player, bool phase2)
        {
            CancelAllActiveTelegraphs();
            _activeAttack = type;
            _attackSubPhase = AttackSubPhase.Windup;
            _attackHitDone = false;
            _comboFollowupQueued = false;
            _thrustTraveled = 0f;

            Vector2 toPlayer = player != null ? ((Vector2)player.transform.position - (Vector2)transform.position) : _facingDir;
            _attackDir = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : _facingDir;
            _facingDir = _attackDir;

            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            bool enraged = phase2 && HpRatio <= _config.enrageHpThreshold;
            float speedFactor = enraged ? 0.86f : 1.0f;

            switch (type)
            {
                case AttackType.HalberdSweep:
                    _attackTimer = _config.halberdSweepWindup;
                    _activeConeTelegraph = BossTelegraphVfx.SpawnConeSectorTelegraph(
                        transform, transform.position, _attackDir, _config.halberdSweepRange, _config.halberdSweepArcDegrees,
                        _attackTimer, new Color(1.0f, 0.25f, 0.45f, 0.90f));
                    break;

                case AttackType.RuneCircleSlam:
                    _attackTimer = _config.runeSlamWindup;
                    _activeRuneTelegraph = BossTelegraphVfx.SpawnRuneCircleTelegraph(
                        transform, transform.position, _config.runeSlamRadius, _attackTimer,
                        new Color(0.56f, 0.11f, 0.23f, 1f), new Color(0.95f, 0.80f, 0.84f, 1f), _config);
                    break;

                case AttackType.LaserThrust:
                    _attackTimer = _config.laserThrustWindup;
                    // Match 3-Spear Fan Volley's exact crisp straight beam + uniform-scale arrowhead tip
                    _activeLaserTelegraph = BossTelegraphVfx.SpawnLaserArrowTelegraph(
                        transform, transform.position, _attackDir, _config.laserThrustLength, 0.56f,
                        _attackTimer, new Color(0.88f, 0.22f, 0.46f, 0.86f), _config);
                    break;

                case AttackType.SpearFanVolley:
                    _attackTimer = _config.spearVolleyWindup;
                    SpawnSpearVolleyAimLines(_attackDir, _attackTimer);
                    break;

                case AttackType.ScytheCombo:
                    _attackTimer = _config.scytheWindup1 * speedFactor;
                    _activeConeTelegraph = BossTelegraphVfx.SpawnConeSectorTelegraph(
                        transform, transform.position, _attackDir, _config.scytheRange, _config.scytheArcDegrees,
                        _attackTimer, new Color(0.66f, 0.20f, 0.36f, 0.90f));
                    break;

                case AttackType.TendrilFanSweep:
                    _attackTimer = _config.tendrilFanWindup * speedFactor;
                    _activeConeTelegraph = BossTelegraphVfx.SpawnConeSectorTelegraph(
                        transform, transform.position, _attackDir, _config.tendrilFanRange, _config.tendrilFanArcDegrees,
                        _attackTimer, new Color(0.56f, 0.11f, 0.23f, 0.90f));
                    break;

                case AttackType.TargetLockedRuneBurst:
                    _attackTimer = 0.45f * speedFactor;
                    break;
            }
        }

        private void TickActiveAttack(ArenPlayerController player, bool phase2, float dt)
        {
            bool enraged = phase2 && HpRatio <= _config.enrageHpThreshold;
            float recMult = enraged ? _config.enrageRecoveryMultiplier : 1.0f;

            switch (_activeAttack)
            {
                case AttackType.HalberdSweep:
                    TickHalberdSweep(player, dt);
                    break;
                case AttackType.RuneCircleSlam:
                    TickRuneCircleSlam(player, dt);
                    break;
                case AttackType.LaserThrust:
                    TickLaserThrust(player, dt);
                    break;
                case AttackType.SpearFanVolley:
                    TickSpearFanVolley(dt);
                    break;
                case AttackType.ScytheCombo:
                    TickScytheCombo(player, enraged, recMult, dt);
                    break;
                case AttackType.TendrilFanSweep:
                    TickTendrilFanSweep(player, enraged, recMult, dt);
                    break;
                case AttackType.TargetLockedRuneBurst:
                    TickTargetLockedRuneBurst(player, enraged, recMult, dt);
                    break;
            }
        }

        private void TickHalberdSweep(ArenPlayerController player, float dt)
        {
            _attackTimer -= dt;
            if (_attackSubPhase == AttackSubPhase.Windup)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Windup;
                AnimateWeaponPose(-82f, 1.05f, dt, shieldPushX: 0.16f);
                if (_attackTimer <= 0f)
                {
                    _attackSubPhase = AttackSubPhase.Active;
                    _attackTimer = 0.20f;
                    BossTelegraphVfx.SpawnCrescentArcVfx(transform.position, _attackDir, _config.halberdSweepRange, false,
                        new Color(1.0f, 0.24f, 0.46f, 1f), new Color(1f, 0.94f, 0.96f, 1f), _config, isPhase2Echo: false);
                    BossTelegraphVfx.SpawnCyanImpactSparks(transform.position + (Vector3)(_attackDir * 1.35f) + new Vector3(0f, 0.45f, 0f), _attackDir, count: 9);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(_attackDir, 0.12f, 0.12f);
                    PlayBossSfx(_config.sfxHeavySlash, fallbackHeavySlash: true, vol: 0.94f);
                    ApplyConeDamageToPlayer(player, _attackDir, _config.halberdSweepRange, _config.halberdSweepArcDegrees, _config.halberdSweepDamage, 7.8f);
                }
            }
            else if (_attackSubPhase == AttackSubPhase.Active)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.AttackSwing;
                AnimateWeaponPose(95f, 1.15f, dt);
                if (_attackTimer <= 0f)
                {
                    _attackSubPhase = AttackSubPhase.Recovery;
                    _attackTimer = _config.halberdSweepRecovery;
                }
            }
            else
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Idle;
                UpdateIdlePartsAnimation(dt);
                if (_attackTimer <= 0f) FinishAttack(AttackType.HalberdSweep, _config.halberdSweepCooldown, 0.55f);
            }
        }

        private void TickRuneCircleSlam(ArenPlayerController player, float dt)
        {
            _attackTimer -= dt;
            if (_attackSubPhase == AttackSubPhase.Windup)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.SlamWindup;
                AnimateWeaponPose(15f, 1.24f, dt, liftY: 0.36f, shieldPushX: 0.14f);
                if (_attackTimer <= 0f)
                {
                    _attackSubPhase = AttackSubPhase.Active;
                    _attackTimer = 0.24f;
                    BossTelegraphVfx.SpawnBossShockwaveVfx(transform.position + new Vector3(0f, 0.08f, 0f), _config.runeSlamRadius * 1.15f,
                        new Color(0.62f, 0.92f, 1.0f, 0.88f), new Color(0.92f, 0.50f, 0.86f, 0.80f), shakeIntensity: 0.26f, cfg: _config);
                    BossTelegraphVfx.SpawnCyanRuneCrackDecal(transform.position, visualDiameter: 2.8f, duration: 1.8f, cfg: _config);
                    BossTelegraphVfx.SpawnGroundSlamStoneDust(transform.position + new Vector3(0f, 0.14f, 0f), _config);
                    BeginBriefSlowMo(0.24f, 0.035f);
                    PlayBossSfx(_config.sfxRuneSlam, fallbackRuneSlam: true, vol: 1.0f);

                    if (player != null && !player.IsDead && Vector2.Distance(player.transform.position, transform.position) <= _config.runeSlamRadius)
                    {
                        Vector2 push = ((Vector2)player.transform.position - (Vector2)transform.position);
                        push = push.sqrMagnitude > 0.001f ? push.normalized : Vector2.down;
                        player.TakeDamage(_config.runeSlamDamage, push * 9.6f);
                    }
                }
            }
            else if (_attackSubPhase == AttackSubPhase.Active)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.SlamImpact;
                AnimateWeaponPose(-135f, 1.0f, dt, liftY: -0.22f);
                if (_attackTimer <= 0f)
                {
                    _attackSubPhase = AttackSubPhase.Recovery;
                    _attackTimer = _config.runeSlamRecovery;
                }
            }
            else
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Idle;
                UpdateIdlePartsAnimation(dt);
                if (_attackTimer <= 0f) FinishAttack(AttackType.RuneCircleSlam, _config.runeSlamCooldown, 0.65f);
            }
        }

        private void TickLaserThrust(ArenPlayerController player, float dt)
        {
            _attackTimer -= dt;
            if (_attackSubPhase == AttackSubPhase.Windup)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Windup;
                // Track player during first 68% of windup, then lock direction for fair dodge
                if (_attackTimer > _config.laserThrustWindup * 0.32f && player != null && !player.IsDead)
                {
                    Vector2 toP = (Vector2)player.transform.position - (Vector2)transform.position;
                    if (toP.sqrMagnitude > 0.01f)
                    {
                        _attackDir = Vector2.Lerp(_attackDir, toP.normalized, Mathf.Clamp01(dt * 7.5f)).normalized;
                        _facingDir = _attackDir;
                        _activeLaserTelegraph?.UpdateAim(_attackDir);
                    }
                }
                AnimateWeaponPose(Mathf.Atan2(_attackDir.y, _attackDir.x) * Mathf.Rad2Deg - 90f, 1.0f, dt, thrustOffset: -0.36f, shieldPushX: 0.18f);

                if (_attackTimer <= 0f)
                {
                    _attackSubPhase = AttackSubPhase.Active;
                    _attackTimer = (_config.laserThrustLength / Mathf.Max(4f, _config.laserThrustSpeed)) + 0.06f;
                    _thrustTraveled = 0f;
                    _thrustDustTimer = 0f;
                    _attackHitDone = false;
                    BossTelegraphVfx.SpawnCyanImpactSparks(transform.position + new Vector3(0f, 0.35f, 0f), -_attackDir, count: 8);
                    PlayBossSfx(_config.sfxHeavySlash, fallbackHeavySlash: true, vol: 0.96f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(_attackDir, 0.14f, 0.14f);
                }
            }
            else if (_attackSubPhase == AttackSubPhase.Active)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.LaserThrust;
                _isMovingThisFrame = true;
                float step = _config.laserThrustSpeed * dt;
                float moved = MoveSafely(_attackDir, _config.laserThrustSpeed, dt);
                _thrustTraveled += moved;
                _thrustDustTimer -= dt;
                if (_thrustDustTimer <= 0f)
                {
                    _thrustDustTimer = 0.065f;
                    BossTelegraphVfx.SpawnFootstepDustPuff(transform.position + new Vector3(0f, 0.08f, 0f), _config);
                }
                AnimateWeaponPose(Mathf.Atan2(_attackDir.y, _attackDir.x) * Mathf.Rad2Deg - 90f, 1.10f, dt, thrustOffset: 0.60f);

                if (!_attackHitDone && player != null && !player.IsDead)
                {
                    Vector2 bossTip = (Vector2)transform.position + _attackDir * 1.15f;
                    float hitDist = Vector2.Distance(player.transform.position, bossTip);
                    float bodyDist = Vector2.Distance(player.transform.position, transform.position);
                    if (hitDist <= _config.laserThrustWidth * 0.95f || bodyDist <= 1.25f)
                    {
                        _attackHitDone = true;
                        player.TakeDamage(_config.laserThrustDamage, _attackDir * 10.5f);
                    }
                }

                bool hitWall = moved < step * 0.25f;
                if (_attackTimer <= 0f || _thrustTraveled >= _config.laserThrustLength || hitWall)
                {
                    if (_rb != null) _rb.linearVelocity = Vector2.zero;
                    if (hitWall)
                    {
                        BossTelegraphVfx.SpawnBossShockwaveVfx(transform.position + (Vector3)(_attackDir * 0.7f), 1.8f,
                            new Color(0.66f, 0.20f, 0.36f, 0.85f), new Color(0.95f, 0.84f, 0.88f, 0.8f), 0.12f, _config);
                    }
                    _attackSubPhase = AttackSubPhase.Recovery;
                    _attackTimer = _config.laserThrustRecovery;
                }
            }
            else
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Idle;
                // Exposed punish window: shield lowered sideways so player can land full damage!
                if (_shieldPivot != null)
                {
                    _shieldPivot.localPosition = Vector3.Lerp(_shieldPivot.localPosition, ShieldPunishLocalPos, dt * 8f);
                    _shieldPivot.localRotation = Quaternion.Lerp(_shieldPivot.localRotation, Quaternion.Euler(0f, 0f, 24f), dt * 8f);
                }
                AnimateWeaponPose(Mathf.Atan2(_attackDir.y, _attackDir.x) * Mathf.Rad2Deg - 90f, 1.0f, dt, thrustOffset: 0.30f);
                if (_attackTimer <= 0f) FinishAttack(AttackType.LaserThrust, _config.laserThrustCooldown, 0.65f);
            }
        }

        private void TickSpearFanVolley(float dt)
        {
            _attackTimer -= dt;
            if (_attackSubPhase == AttackSubPhase.Windup)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Windup;
                AnimateWeaponPose(18f, 1.12f, dt, liftY: 0.24f, shieldPushX: 0.12f);
                if (_attackTimer <= 0f)
                {
                    _attackSubPhase = AttackSubPhase.Active;
                    _attackTimer = 0.18f;
                    FireSpearVolley(_attackDir);
                    PlayBossSfx(_config.sfxHeavySlash, fallbackHeavySlash: true, vol: 0.90f);
                }
            }
            else if (_attackSubPhase == AttackSubPhase.Active)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.AttackSwing;
                AnimateWeaponPose(-65f, 1.05f, dt);
                if (_attackTimer <= 0f)
                {
                    _attackSubPhase = AttackSubPhase.Recovery;
                    _attackTimer = _config.spearVolleyRecovery;
                }
            }
            else
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Idle;
                UpdateIdlePartsAnimation(dt);
                if (_attackTimer <= 0f) FinishAttack(AttackType.SpearFanVolley, _config.spearVolleyCooldown, 0.60f);
            }
        }

        private void TickScytheCombo(ArenPlayerController player, bool enraged, float recMult, float dt)
        {
            _attackTimer -= dt;
            if (_attackSubPhase == AttackSubPhase.Windup)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Windup;
                AnimateWeaponPose(-96f, 1.10f, dt);
                if (_attackTimer <= 0f)
                {
                    // Hit 1: forward step + huge ferocious crimson crescent sweep with magenta echo
                    MoveSafely(_attackDir, 10.5f, 0.08f);
                    BossTelegraphVfx.SpawnCrescentArcVfx(transform.position, _attackDir, _config.scytheRange * 1.12f, flipArc: false,
                        new Color(0.56f, 0.11f, 0.23f, 1f), new Color(0.95f, 0.84f, 0.88f, 1f), _config, isPhase2Echo: true);
                    PlayBossSfx(_config.sfxHeavySlash, fallbackHeavySlash: true, vol: 0.96f);
                    ApplyConeDamageToPlayer(player, _attackDir, _config.scytheRange, _config.scytheArcDegrees, _config.scytheComboDamage1, 7.6f);

                    _attackSubPhase = AttackSubPhase.ComboWindup2;
                    _attackTimer = _config.scytheWindup2 * (enraged ? 0.85f : 1.0f);

                    // Re-aim slightly for Hit 2
                    if (player != null && !player.IsDead)
                    {
                        Vector2 toP = (Vector2)player.transform.position - (Vector2)transform.position;
                        if (toP.sqrMagnitude > 0.01f) { _attackDir = toP.normalized; _facingDir = _attackDir; }
                    }
                    _activeConeTelegraph = BossTelegraphVfx.SpawnConeSectorTelegraph(
                        transform, transform.position, _attackDir, _config.scytheRange * 1.10f, _config.scytheArcDegrees + 12f,
                        _attackTimer, new Color(1.0f, 0.16f, 0.44f, 0.95f));
                }
            }
            else if (_attackSubPhase == AttackSubPhase.ComboWindup2)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.AttackSwing;
                AnimateWeaponPose(102f, 1.15f, dt);
                if (_attackTimer <= 0f)
                {
                    // Hit 2: colossal crimson-magenta cleave + dramatic 6-8 radial tendril burst + 0.04s hitstop!
                    MoveSafely(_attackDir, 12.0f, 0.09f);
                    BossTelegraphVfx.SpawnCrescentArcVfx(transform.position, _attackDir, _config.scytheRange * 1.20f, flipArc: true,
                        new Color(0.96f, 0.18f, 0.72f, 1f), new Color(1f, 0.96f, 1f, 1f), _config, isPhase2Echo: true);
                    BossTelegraphVfx.SpawnRadialTendrilBurstVfx(
                        transform.position + (Vector3)(_attackDir * 0.65f),
                        tendrilCount: enraged ? 8 : 6,
                        tendrilLength: 3.55f,
                        decalDiameter: 3.35f,
                        shockwaveRadius: _config.scytheRange * 1.12f,
                        tickDamage: _config.corruptedDecalTickDamage,
                        cfg: _config);
                    BeginBriefSlowMo(0.18f, 0.04f);
                    PlayBossSfx(_config.sfxHeavySlash, fallbackHeavySlash: true, vol: 1.0f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(_attackDir, 0.19f, 0.16f);
                    ApplyConeDamageToPlayer(player, _attackDir, _config.scytheRange * 1.10f, _config.scytheArcDegrees + 12f, _config.scytheComboDamage2, 9.8f);

                    _attackSubPhase = AttackSubPhase.Recovery;
                    _attackTimer = _config.scytheRecovery * recMult;
                }
            }
            else
            {
                _desiredRigPose = _attackTimer > (_config.scytheRecovery * recMult * 0.65f)
                    ? BossProceduralAnimator.PoseState.AttackSwing
                    : BossProceduralAnimator.PoseState.Idle;
                AnimateWeaponPose(-108f, 1.02f, dt);
                if (_attackTimer <= 0f)
                {
                    // Enraged (<25% HP): chain directly into a Target-Locked Rune Burst!
                    if (enraged && !_comboFollowupQueued && UnityEngine.Random.value <= _config.enrageChainChance && IsSkillReady(AttackType.TargetLockedRuneBurst))
                    {
                        _skillCooldowns[AttackType.ScytheCombo] = _config.scytheCooldown;
                        _comboFollowupQueued = true;
                        StartAttack(AttackType.TargetLockedRuneBurst, player, phase2: true);
                        return;
                    }
                    FinishAttack(AttackType.ScytheCombo, _config.scytheCooldown * recMult, 0.42f * recMult);
                }
            }
        }

        private void TickTendrilFanSweep(ArenPlayerController player, bool enraged, float recMult, float dt)
        {
            _attackTimer -= dt;
            if (_attackSubPhase == AttackSubPhase.Windup)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Windup;
                AnimateWeaponPose(32f, 1.22f, dt, liftY: 0.34f);
                if (_attackTimer <= 0f)
                {
                    _attackSubPhase = AttackSubPhase.Active;
                    _attackTimer = 0.28f;
                    BossTelegraphVfx.SpawnTendrilFanSweepVfx(
                        transform.position,
                        _attackDir,
                        _config.tendrilFanRange,
                        _config.tendrilFanArcDegrees,
                        tendrilCount: enraged ? 9 : 7,
                        decalDuration: _config.corruptedDecalDuration,
                        decalTickDamage: _config.corruptedDecalTickDamage,
                        cfg: _config);
                    BeginBriefSlowMo(0.18f, 0.04f);
                    PlayBossSfx(_config.sfxRuneSlam, fallbackRuneSlam: true, vol: 0.98f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(_attackDir, 0.21f, 0.20f);
                    ApplyConeDamageToPlayer(player, _attackDir, _config.tendrilFanRange, _config.tendrilFanArcDegrees, _config.tendrilFanDamage, 9.2f);
                }
            }
            else if (_attackSubPhase == AttackSubPhase.Active)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.AttackSwing;
                AnimateWeaponPose(-110f, 1.08f, dt);
                if (_attackTimer <= 0f)
                {
                    _attackSubPhase = AttackSubPhase.Recovery;
                    _attackTimer = _config.tendrilFanRecovery * recMult;
                }
            }
            else
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Idle;
                UpdateIdlePartsAnimation(dt);
                if (_attackTimer <= 0f) FinishAttack(AttackType.TendrilFanSweep, _config.tendrilFanCooldown * recMult, 0.48f * recMult);
            }
        }

        private void TickTargetLockedRuneBurst(ArenPlayerController player, bool enraged, float recMult, float dt)
        {
            _attackTimer -= dt;
            if (_attackSubPhase == AttackSubPhase.Windup)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.SlamWindup;
                AnimateWeaponPose(12f, 1.20f, dt, liftY: 0.36f);
                if (_attackTimer <= 0f)
                {
                    _attackSubPhase = AttackSubPhase.Active;
                    _attackTimer = enraged ? 0.52f : 0.30f;

                    SpawnSingleTargetRune(player);
                    SpawnSatelliteVoidRifts(player, enraged ? 4 : 3);
                    BossTelegraphVfx.SpawnGroundSlamStoneDust(transform.position + new Vector3(0f, 0.12f, 0f), _config);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.11f, 0.16f);
                    PlayBossSfx(_config.sfxRuneSlam, fallbackRuneSlam: true, vol: 0.84f);
                }
            }
            else if (_attackSubPhase == AttackSubPhase.Active)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.SlamImpact;
                AnimateWeaponPose(18f, 1.15f, dt, liftY: 0.26f);
                if (_attackTimer <= 0f)
                {
                    // Enraged (<25% HP): second chained target-locked rune burst!
                    if (enraged && !_attackHitDone)
                    {
                        _attackHitDone = true;
                        SpawnSingleTargetRune(player);
                        PlayBossSfx(_config.sfxRuneSlam, fallbackRuneSlam: true, vol: 0.72f);
                    }
                    _attackSubPhase = AttackSubPhase.Recovery;
                    _attackTimer = 0.56f * recMult;
                }
            }
            else
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.Idle;
                UpdateIdlePartsAnimation(dt);
                if (_attackTimer <= 0f) FinishAttack(AttackType.TargetLockedRuneBurst, _config.targetRuneCooldown * recMult, 0.46f * recMult);
            }
        }

        private void SpawnSingleTargetRune(ArenPlayerController player)
        {
            Transform targetTf = player != null ? player.transform : null;
            Vector3 fallback = transform.position + (Vector3)(_facingDir * 3.5f);
            BossTelegraphVfx.SpawnTargetLockedRuneBurst(
                transform,
                targetTf,
                fallback,
                _config.targetRuneTrackDuration,
                _config.targetRuneLockDuration,
                _config.targetRuneRadius,
                _config.targetRuneDamage,
                _config,
                onDetonateSfx: () => PlayBossSfx(_config.sfxRuneSlam, fallbackRuneSlam: true, vol: 0.96f));
        }

        private void SpawnSatelliteVoidRifts(ArenPlayerController player, int count)
        {
            Vector3 anchor = player != null ? player.transform.position : (transform.position + (Vector3)(_facingDir * 3.5f));
            float baseAng = UnityEngine.Random.Range(0f, 360f);
            int safeCount = Mathf.Clamp(count, 3, 5);
            for (int i = 0; i < safeCount; i++)
            {
                float ang = baseAng + (360f / safeCount) * i + UnityEngine.Random.Range(-18f, 18f);
                float rad = ang * Mathf.Deg2Rad;
                float dist = UnityEngine.Random.Range(2.9f, 4.6f);
                Vector3 pos = anchor + new Vector3(Mathf.Cos(rad) * dist, Mathf.Sin(rad) * dist * 0.85f, 0f);
                // Keep every satellite rift cleanly inside playable Map 1D flagstones
                pos.x = Mathf.Clamp(pos.x, -11.5f, 12.5f);
                pos.y = Mathf.Clamp(pos.y, -8.5f, 9.5f);
                pos.z = 0f;

                BossTelegraphVfx.SpawnSatelliteVoidRiftTelegraph(
                    transform,
                    pos,
                    radius: 1.45f,
                    telegraphDuration: 0.66f + i * 0.08f,
                    damage: Mathf.Max(14, Mathf.RoundToInt(_config.targetRuneDamage * 0.72f)),
                    cfg: _config,
                    onEruptSfx: i == 0 ? () => PlayBossSfx(_config.sfxRuneSlam, fallbackRuneSlam: true, vol: 0.78f) : null);
            }
        }

        private void SpawnSpearVolleyAimLines(Vector2 centerDir, float duration)
        {
            int count = Mathf.Clamp(_config.spearVolleyCount, 1, 7);
            float baseAng = Mathf.Atan2(centerDir.y, centerDir.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                float frac = count == 1 ? 0.5f : (float)i / (count - 1);
                float ang = baseAng + Mathf.Lerp(-_config.spearVolleySpreadDegrees * 0.5f, _config.spearVolleySpreadDegrees * 0.5f, frac);
                float rad = ang * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                BossLaserArrowTelegraph line = BossTelegraphVfx.SpawnLaserArrowTelegraph(
                    transform, transform.position, dir, 5.2f, 0.52f, duration, new Color(0.96f, 0.24f, 0.62f, 0.78f), _config);
                _activeVolleyLines.Add(line);
            }
        }

        private void FireSpearVolley(Vector2 centerDir)
        {
            int count = Mathf.Clamp(_config.spearVolleyCount, 1, 7);
            float baseAng = Mathf.Atan2(centerDir.y, centerDir.x) * Mathf.Rad2Deg;
            Vector3 spawnOrigin = transform.position + new Vector3(0f, 0.85f, 0f);

            for (int i = 0; i < count; i++)
            {
                float frac = count == 1 ? 0.5f : (float)i / (count - 1);
                float ang = baseAng + Mathf.Lerp(-_config.spearVolleySpreadDegrees * 0.5f, _config.spearVolleySpreadDegrees * 0.5f, frac);
                float rad = ang * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                BossTelegraphVfx.SpawnVoidSpearProjectile(
                    transform,
                    spawnOrigin + (Vector3)(dir * 0.85f),
                    dir,
                    _config.spearVolleySpeed,
                    _config.spearVolleyRange,
                    _config.spearVolleyDamage,
                    Color.white);
            }
        }

        private void ApplyConeDamageToPlayer(ArenPlayerController player, Vector2 dir, float range, float arcDeg, int damage, float knockback)
        {
            if (player == null || player.IsDead) return;
            Vector2 toPlayer = (Vector2)player.transform.position - (Vector2)transform.position;
            float dist = toPlayer.magnitude;
            if (dist > range + 0.35f) return;

            if (dist > 0.01f)
            {
                float ang = Vector2.Angle(dir, toPlayer / dist);
                if (ang > arcDeg * 0.5f && dist > 1.25f) return;
            }

            Vector2 push = dist > 0.01f ? (toPlayer / dist) : dir;
            player.TakeDamage(damage, push * knockback);
        }

        private void FinishAttack(AttackType finishedType, float skillCd, float globalCd)
        {
            CancelAllActiveTelegraphs();
            _skillCooldowns[finishedType] = Mathf.Max(0.5f, skillCd);
            _globalAttackCooldown = Mathf.Max(0.25f, globalCd);
            _activeAttack = AttackType.None;
            _attackHitDone = false;
        }

        // =========================================================================
        // State 2: Phase Transition (~2.85s Invulnerable Cinematic Beat)
        // =========================================================================

        private void StartPhaseTransition()
        {
            CancelAllActiveTelegraphs();
            _activeAttack = AttackType.None;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            _state = BossState.PhaseTransition;
            _stateTimer = 0f;
            _transitionSwappedForm = false;
            _transitionShockwaveFired = false;

            BeginBriefSlowMo(0.22f, 0.14f);

            if (_camFollow != null)
            {
                _cameraOverrideActive = true;
                _camFollow.BeginCinematicOverride(transform.position + new Vector3(0f, 0.90f, 0f), zoomMultiplier: 0.84f, panSpeed: 4.5f);
            }

            OnPhaseTransitionStarted?.Invoke();
            PlayBossSfx(_config.sfxPhaseTransform, fallbackPhaseTransform: true, vol: 1.0f);
            EscMenuHud.ShowToast("Hộ Vệ Cổ Điện phá vỡ khiên cổ — Sương Rỗng thức tỉnh!", 2.8f);
        }

        private void TickPhaseTransition(float udt)
        {
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            _stateTimer += udt;

            // Dramatic levitation, chest arch & cloak/tendril whip before shatter climax
            if (!_transitionSwappedForm)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.PhaseTransitionHover;
                float jitter = Mathf.Lerp(0.015f, 0.065f, Mathf.Clamp01(_stateTimer / 1.15f));
                if (_visualRoot != null)
                {
                    _visualRoot.localPosition = new Vector3(
                        UnityEngine.Random.Range(-jitter, jitter),
                        UnityEngine.Random.Range(-jitter * 0.4f, jitter * 0.4f),
                        0f);
                }

                // Shockwave pushback on Aren early in transition so player isn't trapped on top of boss
                if (!_transitionShockwaveFired && _stateTimer >= 0.32f)
                {
                    _transitionShockwaveFired = true;
                    BossTelegraphVfx.SpawnBossShockwaveVfx(transform.position + new Vector3(0f, 0.2f, 0f),
                        _config.transitionPushbackRadius * 0.72f,
                        new Color(0.95f, 0.28f, 0.68f, 0.88f),
                        new Color(1f, 0.85f, 0.98f, 0.84f),
                        shakeIntensity: 0.24f,
                        cfg: _config);

                    ArenPlayerController player = ArenPlayerController.Instance;
                    if (player != null && !player.IsDead)
                    {
                        Vector2 away = (Vector2)player.transform.position - (Vector2)transform.position;
                        float dist = away.magnitude;
                        if (dist <= _config.transitionPushbackRadius)
                        {
                            Vector2 dir = dist > 0.01f ? away / dist : Vector2.down;
                            player.ApplyExternalPushback(dir * _config.transitionPushbackForce);
                        }
                    }
                }

                // Mid-transition climax (~1.15s): Shield Shatter + Vertical Energy Pillar + Phase 2 Awakening
                if (_stateTimer >= 1.15f)
                {
                    _transitionSwappedForm = true;
                    if (_visualRoot != null) _visualRoot.localPosition = Vector3.zero;

                    Vector3 shieldPos = (!_isUnifiedMode && _shieldPivot != null)
                        ? _shieldPivot.position
                        : (transform.position + (Vector3)(_facingDir * 0.65f) + new Vector3(0f, 1.25f, 0f));
                    BossTelegraphVfx.SpawnShieldShatterVfx(shieldPos);
                    BossTelegraphVfx.SpawnGroundSlamStoneDust(transform.position + new Vector3(0f, 0.16f, 0f), _config);
                    BossTelegraphVfx.SpawnTransitionTendrilCrown(transform.position, _config);
                    BossTelegraphVfx.SpawnLightPillarVfx(transform.position,
                        width: 3.4f, height: 28.0f, duration: 1.50f,
                        primaryColor: new Color(0.82f, 0.38f, 0.76f, 0.68f),
                        coreColor: new Color(0.90f, 0.78f, 0.90f, 0.74f),
                        cfg: _config);
                    BossTelegraphVfx.SpawnBossShockwaveVfx(transform.position + new Vector3(0f, 0.1f, 0f),
                        radius: 7.2f,
                        primaryColor: new Color(0.94f, 0.30f, 0.66f, 0.88f),
                        accentColor: new Color(0.76f, 0.42f, 0.98f, 0.84f),
                        shakeIntensity: 0.32f,
                        cfg: _config);
                    BossTelegraphVfx.SpawnAmbientBurstParticles(transform.position + new Vector3(0f, 0.9f, 0f),
                        new Color(0.96f, 0.34f, 0.66f, 0.68f), new Color(0.58f, 0.24f, 0.88f, 0.60f), 26, 2.4f, 6.2f, 0.72f, 0.18f, 0.32f, _config);

                    ApplyPhaseVisuals(phase2: true);
                    TriggerHitFlash(new Color(1f, 0.80f, 0.92f, 1f), 0.24f);
                    PlayBossSfx(_config.sfxRuneSlam, fallbackRuneSlam: true, vol: 1.0f);

                    if (_config.bgmPhase2 != null)
                    {
                        GameAudioManager.Instance?.CrossfadeBgmTo(_config.bgmPhase2, 1.4f);
                    }

                    OnPhase2Entered?.Invoke();
                }
            }
            else
            {
                _desiredRigPose = _stateTimer < 1.65f
                    ? BossProceduralAnimator.PoseState.PhaseTransitionSlam
                    : BossProceduralAnimator.PoseState.Idle;
                // Release camera smoothly in final 0.55s of transition
                if (_cameraOverrideActive && _stateTimer >= _config.transitionDuration - 0.55f)
                {
                    _cameraOverrideActive = false;
                    if (_camFollow != null) _camFollow.EndCinematicOverride(5.2f);
                }
                UpdateIdlePartsAnimation(udt);
            }

            if (_stateTimer >= _config.transitionDuration)
            {
                if (_cameraOverrideActive)
                {
                    _cameraOverrideActive = false;
                    _camFollow?.EndCinematicOverride(5.5f);
                }
                _state = BossState.Phase2;
                _skillCooldowns.Clear();
                _globalAttackCooldown = 0.05f;

                // Immediately open Phase 2 with a wide Giant Void Tendril Fan Sweep!
                ArenPlayerController player = ArenPlayerController.Instance;
                StartAttack(AttackType.TendrilFanSweep, player, phase2: true);
            }
        }

        // =========================================================================
        // State 4 & 5: Death Sequence & Defeated
        // =========================================================================

        private void StartDeathSequence()
        {
            CancelAllActiveTelegraphs();
            _activeAttack = AttackType.None;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            if (_solidFootCollider != null) _solidFootCollider.enabled = false;
            if (_hurtboxCollider != null) _hurtboxCollider.enabled = false;

            _state = BossState.DeathSequence;
            _stateTimer = 0f;
            _deathClimaxFired = false;
            _outroStarted = false;
            _outroCompleted = false;
            _deathRewardsGranted = false;

            BeginBriefSlowMo(0.24f, 0.28f);

            if (_camFollow != null)
            {
                _cameraOverrideActive = true;
                _camFollow.BeginCinematicOverride(transform.position + new Vector3(0f, 0.85f, 0f), zoomMultiplier: 0.84f, panSpeed: 4.0f);
            }

            PlayBossSfx(_config.sfxPhaseTransform, fallbackPhaseTransform: true, vol: 0.90f);
        }

        private void TickDeathSequence(float udt)
        {
            _stateTimer += udt;

            // Phase A (0..1.35s): Boss shudders while bright crimson-gold light charges in chest
            if (!_deathClimaxFired)
            {
                _desiredRigPose = BossProceduralAnimator.PoseState.DeathShudder;
                float progress = Mathf.Clamp01(_stateTimer / 1.35f);
                float shake = Mathf.Lerp(0.03f, 0.11f, progress);
                if (_visualRoot != null)
                {
                    _visualRoot.localPosition = new Vector3(
                        UnityEngine.Random.Range(-shake, shake),
                        -0.14f * progress + UnityEngine.Random.Range(-shake * 0.4f, shake * 0.4f),
                        0f);
                }
                if (_auraLight != null)
                {
                    _auraLight.color = Color.Lerp(new Color(0.56f, 0.11f, 0.23f, 1f), new Color(1f, 0.92f, 0.78f, 1f), progress);
                    _auraLight.intensity = Mathf.Lerp(1.2f, 3.4f, progress);
                }
                SetAllVisualAlphaAndTint(Color.Lerp(Color.white, new Color(0.92f, 0.76f, 0.82f, 1f), progress), 1f);

                if (_stateTimer >= 1.35f)
                {
                    _deathClimaxFired = true;
                    BossTelegraphVfx.SpawnLightPillarVfx(transform.position,
                        width: 3.6f, height: 28.0f, duration: 1.80f,
                        primaryColor: new Color(0.84f, 0.64f, 0.88f, 0.76f),
                        coreColor: new Color(0.92f, 0.86f, 0.94f, 0.82f),
                        cfg: _config);
                    BossTelegraphVfx.SpawnBossShockwaveVfx(transform.position + new Vector3(0f, 0.2f, 0f),
                        radius: 8.5f,
                        primaryColor: new Color(0.96f, 0.84f, 0.96f, 0.88f),
                        accentColor: new Color(0.68f, 0.94f, 1.0f, 0.84f),
                        shakeIntensity: 0.34f,
                        cfg: _config);
                    BossTelegraphVfx.SpawnAmbientBurstParticles(transform.position + new Vector3(0f, 1.0f, 0f),
                        new Color(0.76f, 0.82f, 0.94f, 0.56f), new Color(0.66f, 0.92f, 1f, 0.54f), 28, 2.0f, 6.2f, 0.88f, 0.18f, 0.32f, _config);
                    PlayBossSfx(_config.sfxDeath, fallbackDeath: true, vol: 1.0f);
                }
                return;
            }

            // Phase B (1.35..1.50s): Rapidly dissolve & explicitly disable ALL boss visuals/tendrils BEFORE Outro opens!
            float fadeT = Mathf.Clamp01((_stateTimer - 1.35f) / 0.14f);
            float inv = 1f - fadeT;
            SetAllVisualAlphaAndTint(Color.white, inv);
            if (_phase2AuraSr != null) _phase2AuraSr.color = new Color(0.68f, 0.14f, 0.56f, 0.30f * inv);
            if (_groundShadowSr != null) _groundShadowSr.color = new Color(1f, 1f, 1f, 0.84f * inv);
            if (_auraLight != null) _auraLight.intensity = 3.2f * inv;

            if (!_outroStarted && _stateTimer >= 1.50f)
            {
                _outroStarted = true;
                HideAllBossVisualsForOutro();
                BossCutsceneHud.EnsureExists().PlayOutroCutscene(
                    boss: this,
                    config: _config,
                    onComplete: OnOutroCutsceneComplete);
            }

            if (_outroCompleted)
            {
                RestoreTimeScaleAndCameraSafely();
                EnterAlreadyDefeatedState(alreadyUnlockedPortal: true);
            }
        }

        private void HideAllBossVisualsForOutro()
        {
            CancelAllActiveTelegraphs();
            SetAllVisualAlphaAndTint(Color.white, 0f);
            if (_unifiedBossSr != null) _unifiedBossSr.gameObject.SetActive(false);
            if (_tendrilRoot != null)
            {
                SpriteRenderer[] tendrilRenderers = _tendrilRoot.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < tendrilRenderers.Length; i++)
                {
                    if (tendrilRenderers[i] != null) tendrilRenderers[i].enabled = false;
                }
                _tendrilRoot.gameObject.SetActive(false);
            }
            if (_phase2AuraSr != null) _phase2AuraSr.gameObject.SetActive(false);
            if (_weaponPivot != null) _weaponPivot.gameObject.SetActive(false);
            if (_shieldPivot != null) _shieldPivot.gameObject.SetActive(false);
            if (_cloakSr != null) _cloakSr.gameObject.SetActive(false);
            if (_bodySr != null) _bodySr.gameObject.SetActive(false);
            if (_dormantStatueSr != null) _dormantStatueSr.gameObject.SetActive(false);
            if (_visualRoot != null) _visualRoot.gameObject.SetActive(false);
            if (_groundShadowSr != null) _groundShadowSr.gameObject.SetActive(false);
            if (_auraLight != null) _auraLight.enabled = false;
        }

        private void OnOutroCutsceneComplete()
        {
            if (_outroCompleted) return;
            _outroCompleted = true;

            if (!_deathRewardsGranted)
            {
                _deathRewardsGranted = true;
                GrantVictoryRewardsAndUnlockPortal();
            }

            RestoreTimeScaleAndCameraSafely();
            EnterAlreadyDefeatedState(alreadyUnlockedPortal: true);
        }

        private void GrantVictoryRewardsAndUnlockPortal()
        {
            PlayerProgressState stats = PlayerProgressState.Instance;
            stats.MarkBossDefeated(_config.bossId);
            stats.RegisterMonsterDefeated();

            Chapter1QuestDriver.NotifyBossDefeated(_config.bossId);

            // Spawn generous EXP & HP orb celebration burst
            int expOrbs = 6;
            int perOrb = Mathf.Max(1, _config.expReward / expOrbs);
            int rem = Mathf.Max(0, _config.expReward - perOrb * expOrbs);
            for (int i = 0; i < expOrbs; i++)
            {
                PickupOrb.Spawn(PickupOrbType.Exp, transform.position + new Vector3(0f, 0.5f, 0f), perOrb + (i == 0 ? rem : 0));
            }
            for (int i = 0; i < _config.hpOrbDropCount; i++)
            {
                PickupOrb.Spawn(PickupOrbType.Hp, transform.position + new Vector3(0f, 0.4f, 0f));
            }

            if (linkedPortalGate == null) linkedPortalGate = FindFirstObjectByType<BossArenaPortalGate>();
            if (linkedPortalGate != null) linkedPortalGate.SetLocked(false, immediate: false);

            GameSaveSystem.SaveCurrentProgress(SceneManager.GetActiveScene().name,
                ArenPlayerController.Instance != null ? ArenPlayerController.Instance.transform.position : transform.position);

            // Show ONLY the bold center Victory Banner (suppress redundant top toast bar on defeat)
            EscMenuHud.HideToastImmediate();
            SpawnVictoryRewardBanner(_config.expReward);
            OnBossDefeated?.Invoke();
        }

        private void EnterAlreadyDefeatedState(bool alreadyUnlockedPortal = false)
        {
            _state = BossState.Defeated;
            _engaged = false;
            _currentHp = 0;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            if (_solidFootCollider != null) _solidFootCollider.enabled = false;
            if (_hurtboxCollider != null) _hurtboxCollider.enabled = false;
            HideAllBossVisualsForOutro();

            if (!alreadyUnlockedPortal)
            {
                if (linkedPortalGate == null) linkedPortalGate = FindFirstObjectByType<BossArenaPortalGate>();
                if (linkedPortalGate != null) linkedPortalGate.SetLocked(false, immediate: true);
            }
        }

        // =========================================================================
        // Visual Part Animation, Movement & Helpers
        // =========================================================================

        private float MoveSafely(Vector2 dir, float speed, float dt)
        {
            if (_rb == null || dir.sqrMagnitude < 0.0001f) return 0f;
            Vector2 norm = dir.normalized;
            float step = speed * dt;

            ContactFilter2D filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            int count = _rb.Cast(norm, filter, _moveCastBuffer, step + 0.08f);
            float allowed = step;
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _moveCastBuffer[i].collider;
                if (col == null || col.gameObject == gameObject) continue;
                if (col.GetComponentInParent<ArenPlayerController>() != null) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0f, _moveCastBuffer[i].distance - 0.05f));
            }

            if (allowed > 0.0005f)
            {
                _rb.MovePosition(_rb.position + norm * allowed);
            }
            _rb.linearVelocity = Vector2.zero;
            return allowed;
        }

        private void UpdateIdlePartsAnimation(float dt)
        {
            if (_isUnifiedMode)
            {
                if (_visualRoot != null)
                {
                    Vector3 recoil = _visualRecoilTimer > 0f ? (Vector3)(_visualRecoilDir * (_visualRecoilTimer * 0.75f)) : Vector3.zero;
                    _visualRoot.localPosition = new Vector3(recoil.x, recoil.y, 0f);
                }
                return;
            }

            bool phase2 = IsPhase2;
            float breathe = _rigAnim != null ? _rigAnim.BreathWave : Mathf.Sin(_animTime * (phase2 ? 3.8f : 2.35f));
            Vector2 torsoOff = _rigAnim != null ? _rigAnim.TorsoOffset : Vector2.zero;
            float strideSwing = _rigAnim != null ? _rigAnim.StrideSwing : 0f;

            if (_visualRoot != null)
            {
                Vector3 recoil = _visualRecoilTimer > 0f ? (Vector3)(_visualRecoilDir * (_visualRecoilTimer * 0.75f)) : Vector3.zero;
                _visualRoot.localPosition = new Vector3(recoil.x, recoil.y, 0f);
                float baseScale = Mathf.Clamp(_config != null ? _config.visualScaleMultiplier : 1.42f, 0.6f, 2.0f);
                bool flipX = _facingDir.x < -0.18f;
                _visualRoot.localScale = new Vector3(flipX ? -baseScale : baseScale, baseScale, 1f);
            }

            if (_weaponPivot != null)
            {
                float idleRot = (phase2 ? -20f + breathe * 5f : -10f + breathe * 3.5f) - strideSwing * 9.5f;
                Vector3 targetWPos = new Vector3(
                    WeaponRestLocalPos.x + torsoOff.x + strideSwing * 0.055f,
                    WeaponRestLocalPos.y + torsoOff.y,
                    0f);
                _weaponPivot.localPosition = Vector3.Lerp(_weaponPivot.localPosition, targetWPos, dt * 11f);
                _weaponPivot.localRotation = Quaternion.Lerp(_weaponPivot.localRotation, Quaternion.Euler(0f, 0f, idleRot), dt * 11f);
                _weaponPivot.localScale = Vector3.Lerp(_weaponPivot.localScale, Vector3.one, dt * 10f);
            }

            if (_shieldPivot != null && _shieldPivot.gameObject.activeSelf)
            {
                Vector3 shake = _shieldShakeTimer > 0f
                    ? new Vector3(UnityEngine.Random.Range(-0.07f, 0.07f), UnityEngine.Random.Range(-0.04f, 0.04f), 0f)
                    : Vector3.zero;
                Vector3 desiredShieldPos = new Vector3(
                    ShieldRestLocalPos.x + torsoOff.x - strideSwing * 0.045f,
                    ShieldRestLocalPos.y + torsoOff.y + breathe * 0.02f,
                    0f) + shake;
                _shieldPivot.localPosition = Vector3.Lerp(_shieldPivot.localPosition, desiredShieldPos, dt * 13f);
                _shieldPivot.localRotation = Quaternion.Lerp(_shieldPivot.localRotation, Quaternion.Euler(0f, 0f, breathe * 2.8f + strideSwing * 5.5f), dt * 11f);
            }

            if (_tendrilRoot != null && _tendrilRoot.gameObject.activeSelf)
            {
                _tendrilRoot.localPosition = new Vector3(torsoOff.x, 1.15f + torsoOff.y, 0f);
                bool whipping = _desiredRigPose == BossProceduralAnimator.PoseState.PhaseTransitionHover
                             || _desiredRigPose == BossProceduralAnimator.PoseState.PhaseTransitionSlam;
                float amp = whipping ? 28f : 14f;
                float freq = whipping ? 11.5f : 4.8f;
                for (int i = 0; i < _tendrilParts.Count; i++)
                {
                    if (_tendrilParts[i] == null) continue;
                    float baseAng = i == 0 ? 54f : (i == 1 ? 26f : (i == 2 ? -26f : -54f));
                    float writhe = Mathf.Sin(_animTime * freq + i * 1.4f) * amp;
                    _tendrilParts[i].localRotation = Quaternion.Euler(0f, 0f, baseAng + writhe);
                }
            }
        }

        private void AnimateWeaponPose(float targetAngleZ, float scaleMult, float dt, float liftY = 0f, float thrustOffset = 0f, float shieldPushX = 0f)
        {
            UpdateIdlePartsAnimation(dt);
            if (_isUnifiedMode) return;
            Vector2 torsoOff = _rigAnim != null ? _rigAnim.TorsoOffset : Vector2.zero;

            if (_weaponPivot != null)
            {
                Vector3 targetPos = new Vector3(
                    WeaponRestLocalPos.x + torsoOff.x + thrustOffset * 0.45f,
                    WeaponRestLocalPos.y + torsoOff.y + liftY,
                    0f);
                _weaponPivot.localPosition = Vector3.Lerp(_weaponPivot.localPosition, targetPos, Mathf.Clamp01(dt * 14f));
                _weaponPivot.localRotation = Quaternion.Lerp(_weaponPivot.localRotation, Quaternion.Euler(0f, 0f, targetAngleZ), Mathf.Clamp01(dt * 16f));
                _weaponPivot.localScale = Vector3.Lerp(_weaponPivot.localScale, Vector3.one * scaleMult, Mathf.Clamp01(dt * 12f));
            }

            if (shieldPushX > 0.001f && _shieldPivot != null && _shieldPivot.gameObject.activeSelf)
            {
                Vector3 bracePos = new Vector3(ShieldRestLocalPos.x + torsoOff.x - shieldPushX, ShieldRestLocalPos.y + torsoOff.y + 0.04f, 0f);
                _shieldPivot.localPosition = Vector3.Lerp(_shieldPivot.localPosition, bracePos, Mathf.Clamp01(dt * 12f));
            }
        }

        private void TickVisualFeedback(float dt)
        {
            if (_shieldShakeTimer > 0f) _shieldShakeTimer = Mathf.Max(0f, _shieldShakeTimer - dt);
            if (_visualRecoilTimer > 0f) _visualRecoilTimer = Mathf.Max(0f, _visualRecoilTimer - dt);

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                if (_hitFlashTimer <= 0f)
                {
                    SetAllVisualAlphaAndTint(Color.white, 1f);
                }
            }
        }

        private void TriggerHitFlash(Color tint, float duration)
        {
            _hitFlashColor = tint;
            _hitFlashTimer = Mathf.Max(0.04f, duration);
            SetAllVisualAlphaAndTint(_hitFlashColor, 1f);
        }

        private void SetAllVisualAlphaAndTint(Color tint, float alpha)
        {
            _mpb ??= new MaterialPropertyBlock();
            Color finalColor = new Color(tint.r, tint.g, tint.b, alpha);
            if (_rigAnim != null)
            {
                _rigAnim.SetTintAndAlpha(finalColor);
            }
            if (_flashRenderers == null) return;
            for (int i = 0; i < _flashRenderers.Length; i++)
            {
                SpriteRenderer sr = _flashRenderers[i];
                if (sr == null) continue;
                sr.color = finalColor;
            }
        }

        private void UpdateAuraAndSorting(float dt)
        {
            if (_auraLight != null && _state != BossState.DeathSequence)
            {
                bool p2 = IsPhase2;
                float pulse = Mathf.Sin(_animTime * (p2 ? 3.0f : 1.9f));
                // Keep Phase 2 aura light restrained so the scythe-knight silhouette never washes into a pink fog blob
                _auraLight.intensity = (p2 ? 0.68f : 0.72f) + pulse * (p2 ? 0.10f : 0.08f);
            }
            if (_phase2AuraSr != null && _phase2AuraSr.gameObject.activeSelf && _state != BossState.DeathSequence)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(_animTime * 3.4f);
                float a = Mathf.Lerp(0.22f, 0.36f, pulse);
                float s = Mathf.Lerp(2.70f, 3.00f, pulse);
                _phase2AuraSr.transform.localScale = new Vector3(s, s * 1.08f, 1f);
                _phase2AuraSr.color = new Color(0.68f, 0.14f, 0.56f, a);
            }
        }

        private void TickCooldownTimers(float dt)
        {
            if (_globalAttackCooldown > 0f) _globalAttackCooldown = Mathf.Max(0f, _globalAttackCooldown - dt);
            if (_skillCooldowns.Count == 0) return;

            List<AttackType> keys = new List<AttackType>(_skillCooldowns.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                AttackType k = keys[i];
                float rem = _skillCooldowns[k] - dt;
                if (rem <= 0f) _skillCooldowns.Remove(k);
                else _skillCooldowns[k] = rem;
            }
        }

        private bool IsSkillReady(AttackType type) => !_skillCooldowns.ContainsKey(type);

        private void CancelAllActiveTelegraphs()
        {
            if (_activeRuneTelegraph != null) { _activeRuneTelegraph.CancelAndDestroy(); _activeRuneTelegraph = null; }
            if (_activeLaserTelegraph != null) { _activeLaserTelegraph.CancelAndDestroy(); _activeLaserTelegraph = null; }
            if (_activeConeTelegraph != null) { _activeConeTelegraph.CancelAndDestroy(); _activeConeTelegraph = null; }
            for (int i = 0; i < _activeVolleyLines.Count; i++)
            {
                if (_activeVolleyLines[i] != null) _activeVolleyLines[i].CancelAndDestroy();
            }
            _activeVolleyLines.Clear();
        }

        private void PlayBossSfx(
            AudioClip overrideClip,
            bool fallbackStep = false,
            bool fallbackHeavySlash = false,
            bool fallbackSkillGuard = false,
            bool fallbackPhaseTransform = false,
            bool fallbackRuneSlam = false,
            bool fallbackDeath = false,
            float vol = 0.92f)
        {
            GameAudioManager mgr = GameAudioManager.Instance;
            if (mgr == null) return;

            if (overrideClip != null)
            {
                mgr.PlayClipOneShot(overrideClip, vol, 0.94f, 1.04f);
                return;
            }

            Chapter1AudioLibrary lib = mgr.Library;
            if (lib == null) return;

            if (fallbackStep)
            {
                AudioClip stepClip = lib.sfxStepStoneWalk != null && lib.sfxStepStoneWalk.Length > 0 ? lib.sfxStepStoneWalk[0] : null;
                mgr.PlayClipOneShot(stepClip, vol, 0.68f, 0.78f);
            }
            else if (fallbackSkillGuard)
            {
                mgr.PlayClipOneShot(lib.sfxSkillGuardBlock != null ? lib.sfxSkillGuardBlock : lib.sfxHitHeavy, vol, 0.85f, 0.98f);
            }
            else if (fallbackHeavySlash)
            {
                mgr.PlayClipOneShot(lib.sfxSlash3Heavy != null ? lib.sfxSlash3Heavy : lib.sfxHitHeavy, vol, 0.78f, 0.88f);
            }
            else if (fallbackPhaseTransform)
            {
                mgr.PlayClipOneShot(lib.sfxSkillLeapSlam != null ? lib.sfxSkillLeapSlam : lib.sfxHitHeavy, vol, 0.70f, 0.80f);
            }
            else if (fallbackRuneSlam)
            {
                mgr.PlayClipOneShot(lib.sfxSkillLeapSlam != null ? lib.sfxSkillLeapSlam : lib.sfxHitHeavy, vol, 0.82f, 0.94f);
            }
            else if (fallbackDeath)
            {
                mgr.PlayClipOneShot(lib.sfxEnemyDeathDissolve != null ? lib.sfxEnemyDeathDissolve : lib.sfxHitHeavy, vol, 0.74f, 0.84f);
            }
        }

        private void SpawnVictoryRewardBanner(int expReward)
        {
            if (_victoryBannerObj != null) Destroy(_victoryBannerObj);

            GameObject go = new GameObject("BossVictoryBannerCanvas");
            _victoryBannerObj = go;
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 160;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;

            GameObject band = new GameObject("Band", typeof(RectTransform));
            band.transform.SetParent(go.transform, false);
            RectTransform bandRt = band.GetComponent<RectTransform>();
            bandRt.anchorMin = new Vector2(0.5f, 0.56f);
            bandRt.anchorMax = new Vector2(0.5f, 0.56f);
            bandRt.sizeDelta = new Vector2(880f, 156f);
            Image bg = band.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.05f, 0.12f, 0.88f);

            // Top & bottom thin gold hairline borders
            CreateHairline(band.transform, true, new Color(0.92f, 0.74f, 0.42f, 0.92f));
            CreateHairline(band.transform, false, new Color(0.92f, 0.74f, 0.42f, 0.92f));

            Text title = CreateBannerText(band.transform, "Title", "HỘ VỆ CỔ ĐIỆN ĐÃ BỊ HẠ GỤC", 34, new Color(1.0f, 0.92f, 0.68f, 1f), new Vector2(0f, 26f));
            title.font = GameFontProvider.UiBoldFont;
            Text sub = CreateBannerText(band.transform, "Reward", $"+{expReward} EXP   •   Trận Đồ Truyền Tống đã được giải ấn", 20, new Color(0.76f, 0.95f, 1.0f, 1f), new Vector2(0f, -30f));
            sub.font = GameFontProvider.UiBodyFont;

            BossVictoryBannerFader fader = go.AddComponent<BossVictoryBannerFader>();
            fader.Init(cg, 4.4f);
        }

        private static void CreateHairline(Transform parent, bool top, Color color)
        {
            GameObject line = new GameObject(top ? "TopLine" : "BottomLine", typeof(RectTransform));
            line.transform.SetParent(parent, false);
            RectTransform rt = line.GetComponent<RectTransform>();
            rt.anchorMin = top ? new Vector2(0.04f, 1f) : new Vector2(0.04f, 0f);
            rt.anchorMax = top ? new Vector2(0.96f, 1f) : new Vector2(0.96f, 0f);
            rt.sizeDelta = new Vector2(0f, 3f);
            rt.anchoredPosition = top ? new Vector2(0f, -3f) : new Vector2(0f, 3f);
            Image img = line.AddComponent<Image>();
            img.color = color;
        }

        private static Text CreateBannerText(Transform parent, string name, string content, int fontSize, Color color, Vector2 pos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(840f, 60f);
            rt.anchoredPosition = pos;
            Text t = go.AddComponent<Text>();
            t.text = content;
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
            t.lineSpacing = 1.22f;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }
    }

    internal sealed class BossVictoryBannerFader : MonoBehaviour
    {
        private CanvasGroup _cg;
        private float _duration;
        private float _elapsed;

        public void Init(CanvasGroup cg, float duration)
        {
            _cg = cg;
            _duration = Mathf.Max(1.5f, duration);
            if (_cg != null) _cg.alpha = 0f;
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_cg != null)
            {
                if (EscMenuHud.IsMenuOpen)
                {
                    _cg.alpha = 0f;
                    return;
                }

                float a;
                if (_elapsed < 0.45f) a = _elapsed / 0.45f;
                else if (_elapsed > _duration - 0.85f) a = Mathf.Clamp01((_duration - _elapsed) / 0.85f);
                else a = 1f;
                _cg.alpha = a;
            }
            if (_elapsed >= _duration) Destroy(gameObject);
        }
    }
}
