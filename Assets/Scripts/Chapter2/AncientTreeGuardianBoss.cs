using System;
using System.Collections;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// 3-Phase Soulslike Boss Controller for Map 2D ("Hộ Vệ Cổ Thụ — Ancient Tree Guardian"):
    /// - EXACT pixel-density &amp; height parity with Chapter 1 Boss Guardian v2:
    ///   256x208 @ 64 PPU, boot-baseline pivot (0.50, 18/208), localScale 1.42x (~3.25u tall!).
    /// - 3 Distinct Combat Phases:
    ///     * Phase 1 (100% - 66% HP): Quét Nhánh Cổ Thụ (Ancient Branch Sweep) + Đòn Rễ Trồi Diện Rộng (4 roots)
    ///     * Phase 2 (66%  - 33% HP): Void-awakened cracked bark + Mưa Bào Tử (8 spore meteors) + 2-Hit Branch Cleave + 6-root cross
    ///     * Phase 3 (&lt; 33% HP):     Frenzy overdrive + 12-meteor Spore Rain + 9-root Radial Cataclysm + rapid Double Cleave!
    /// - On Defeat: launches AncientTreeVictoryCutscene (purified Guardian, Root Seal revival, sunlit canopy,
    ///   +400 EXP &amp; First Elemental Resonance "+8 ATK", and opens Chapter 3 Mirror-Lake Portal!).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AncientTreeGuardianBoss : MonoBehaviour
    {
        public enum BossState
        {
            Dormant = 0,
            Awakening = 1,
            Phase1 = 2,
            PhaseTransition = 3,
            Phase2 = 4,
            Phase3 = 5,
            DeathCutscene = 6,
            Defeated = 7
        }

        private enum AttackKind
        {
            None = 0,
            BranchSweep = 1,
            EruptingRoots = 2,
            SporeRain = 3
        }

        public static AncientTreeGuardianBoss ActiveInstance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveInstance = null;
        }

        [Header("Core Combat Stats")]
        [SerializeField] private int maxHp = 2600;
        [SerializeField] private float phase2Threshold = 0.66f;
        [SerializeField] private float phase3Threshold = 0.33f;
        [SerializeField] private float baseMoveSpeed = 2.45f;
        [SerializeField] private float wakeRadius = 6.2f;
        [SerializeField] private float visualScale = 1.00f; // 1:1 64-PPU pixel-locked! 182px colossus = 2.84u tall (~2.8x Aren, exact height match to Ch1 Boss!)
        [SerializeField] private Vector2 arenaCenter = new Vector2(0f, 0.5f);
        [SerializeField] private float arenaRadius = 11.4f;

        [Header("Wired 64-PPU Boss Animation Sprites (256x208, pivot 0.50, 18/208)")]
        [SerializeField] private Sprite spP1Idle0;
        [SerializeField] private Sprite spP1Idle1;
        [SerializeField] private Sprite spP1Walk0;
        [SerializeField] private Sprite spP1Walk1;
        [SerializeField] private Sprite spSweepWindup;
        [SerializeField] private Sprite spSweepCleave;
        [SerializeField] private Sprite spRootSlam;
        [SerializeField] private Sprite spSporeRaise;
        [SerializeField] private Sprite spP2Idle0;
        [SerializeField] private Sprite spP2Walk0;
        [SerializeField] private Sprite spP2Walk1;
        [SerializeField] private Sprite spP2SweepCleave;
        [SerializeField] private Sprite spDormant;
        [SerializeField] private Sprite spStagger;
        [SerializeField] private Sprite spPurified;

        [Header("Wired 32-PPU Boss Skill VFX Sprites")]
        [SerializeField] private Sprite vfxWarningRing;
        [SerializeField] private Sprite vfxRootEmerge;
        [SerializeField] private Sprite vfxRootPeak;
        [SerializeField] private Sprite vfxBranchCleave;
        [SerializeField] private Sprite vfxSporeMeteor;
        [SerializeField] private Sprite vfxSporePuddle;
        [SerializeField] private Sprite vfxShockwaveBurst;

        [Header("Boss Portrait Card (Cutscene Dialogue & Splash)")]
        [SerializeField] private Sprite bossPortraitSprite;

        [Header("Wired Scene Links")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer groundShadowRenderer;
        [SerializeField] private Light2D bossAuraLight;
        [SerializeField] private AncientTreeArenaAtmosphere arenaAtmosphere;

        // Public API read by BossHealthBarHud & combat system
        public BossState CurrentState => _state;
        public int CurrentHp => _currentHp;
        public int MaxHp => Mathf.Max(1, maxHp);
        public float HpRatio => Mathf.Clamp01((float)_currentHp / MaxHp);
        public int CurrentPhase => _currentPhase;
        public float Phase2Threshold => phase2Threshold;
        public float Phase3Threshold => phase3Threshold;
        public bool IsEngaged => _engaged && _state != BossState.Dormant && _state != BossState.Defeated;
        public bool IsDead => _state == BossState.DeathCutscene || _state == BossState.Defeated;
        public bool IsInvulnerable => _state == BossState.Awakening || _state == BossState.PhaseTransition || _state == BossState.DeathCutscene || _state == BossState.Defeated;
        public bool IsTransitioning => _state == BossState.PhaseTransition;

        public string DisplayTitle => _currentPhase switch
        {
            3 => "Hộ Vệ Cổ Thụ — Trái Tim Điên Loạn",
            2 => "Hộ Vệ Cổ Thụ — Cơn Thịnh Nộ Sương Rỗng",
            _ => "Hộ Vệ Cổ Thụ — Nỗi Đau Ấn Rễ"
        };

        public event Action<int> OnPhaseChanged;
        public event Action OnBossDefeated;

        private Rigidbody2D _rb;
        private CircleCollider2D _footCollider;
        private CapsuleCollider2D _hurtboxCollider;
        private MaterialPropertyBlock _mpb;

        private BossState _state = BossState.Dormant;
        private int _currentHp;
        private int _currentPhase = 1;
        private bool _engaged;
        private bool _facingLeft;
        private float _animTimer;
        private float _hitFlashTimer;
        private Color _hitFlashColor = Color.white;
        private float _recoilTimer;
        private Vector2 _recoilDir;

        private AttackKind _activeAttack = AttackKind.None;
        private Coroutine _attackRoutine;
        private GameObject _activeTelegraphObj;
        private float _globalAttackCd = 1.15f;
        private float _sweepCd;
        private float _rootsCd = 1.8f;
        private float _sporeCd = 2.4f;
        private Vector2 _moveVel;

        public void ConfigureSprites(
            Sprite p1Idle0, Sprite p1Idle1, Sprite p1Walk0, Sprite p1Walk1,
            Sprite sweepWindup, Sprite sweepCleave, Sprite rootSlam, Sprite sporeRaise,
            Sprite p2Idle0, Sprite p2Walk0, Sprite p2Walk1, Sprite p2SweepCleave,
            Sprite dormant, Sprite stagger, Sprite purified,
            Sprite warningRing, Sprite rootEmerge, Sprite rootPeak,
            Sprite branchCleave, Sprite sporeMeteor, Sprite sporePuddle, Sprite shockwaveBurst)
        {
            spP1Idle0 = p1Idle0;
            spP1Idle1 = p1Idle1;
            spP1Walk0 = p1Walk0;
            spP1Walk1 = p1Walk1;
            spSweepWindup = sweepWindup;
            spSweepCleave = sweepCleave;
            spRootSlam = rootSlam;
            spSporeRaise = sporeRaise;
            spP2Idle0 = p2Idle0;
            spP2Walk0 = p2Walk0;
            spP2Walk1 = p2Walk1;
            spP2SweepCleave = p2SweepCleave;
            spDormant = dormant;
            spStagger = stagger;
            spPurified = purified;

            vfxWarningRing = warningRing;
            vfxRootEmerge = rootEmerge;
            vfxRootPeak = rootPeak;
            vfxBranchCleave = branchCleave;
            vfxSporeMeteor = sporeMeteor;
            vfxSporePuddle = sporePuddle;
            vfxShockwaveBurst = shockwaveBurst;
        }

        public void ConfigureLinks(SpriteRenderer bodySr, SpriteRenderer shadowSr, Light2D auraLight, AncientTreeArenaAtmosphere atmo)
        {
            bodyRenderer = bodySr;
            groundShadowRenderer = shadowSr;
            bossAuraLight = auraLight;
            arenaAtmosphere = atmo;
        }

        public void ConfigurePortrait(Sprite portrait)
        {
            bossPortraitSprite = portrait;
        }

        private void Awake()
        {
            ActiveInstance = this;
            _currentHp = MaxHp;
            SetupPhysicsAndSorting();
            _mpb = new MaterialPropertyBlock();
        }

        private void Start()
        {
            if (arenaAtmosphere == null) arenaAtmosphere = AncientTreeArenaAtmosphere.ActiveInstance ?? FindFirstObjectByType<AncientTreeArenaAtmosphere>();

            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsBossDefeated(Chapter2Constants.Map2DBossId))
            {
                _state = BossState.Defeated;
                _engaged = false;
                gameObject.SetActive(false);
                return;
            }

            EnterDormantState();
        }

        private void OnDisable()
        {
            CancelActiveAttack();
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            CancelActiveAttack();
            Time.timeScale = 1f;
            if (ActiveInstance == this) ActiveInstance = null;
        }

        private void SetupPhysicsAndSorting()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.linearDamping = 9f;
            _rb.mass = 140f;

            // Tight 1:1 footprint & hurtbox matching 2.84u towering Boss silhouette!
            _footCollider = GetComponent<CircleCollider2D>();
            if (_footCollider == null) _footCollider = gameObject.AddComponent<CircleCollider2D>();
            _footCollider.isTrigger = false;
            _footCollider.radius = 0.72f;
            _footCollider.offset = new Vector2(0f, 0.30f);

            _hurtboxCollider = GetComponent<CapsuleCollider2D>();
            if (_hurtboxCollider == null) _hurtboxCollider = gameObject.AddComponent<CapsuleCollider2D>();
            _hurtboxCollider.isTrigger = true;
            _hurtboxCollider.direction = CapsuleDirection2D.Vertical;
            _hurtboxCollider.size = new Vector2(1.85f, 2.70f);
            _hurtboxCollider.offset = new Vector2(0f, 1.32f);

            SortingGroup sg = GetComponent<SortingGroup>();
            if (sg == null) sg = gameObject.AddComponent<SortingGroup>();
            sg.sortingLayerName = "Y_Sorted";
            sg.sortingOrder = 0;
        }

        private void EnterDormantState()
        {
            _state = BossState.Dormant;
            _engaged = false;
            _currentPhase = 1;
            _currentHp = MaxHp;
            SetBodySprite(spDormant != null ? spDormant : spP1Idle0);
            if (bossAuraLight != null)
            {
                bossAuraLight.color = new Color(0.68f, 0.28f, 0.98f, 1f);
                bossAuraLight.intensity = 0.85f;
            }
            if (arenaAtmosphere != null) arenaAtmosphere.SetBattleLock(false);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (_state == BossState.Defeated) return;

            UpdateHitFlashAndRecoil();

            if (EscMenuHud.IsMenuOpen || SaveSlotMenuHud.IsMenuOpen || AncientTreeIntroCutscene.IsPlaying || AncientTreeVictoryCutscene.IsPlaying)
            {
                _moveVel = Vector2.zero;
                return;
            }

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && player.IsDead)
            {
                _moveVel = Vector2.zero;
                return;
            }

            switch (_state)
            {
                case BossState.Dormant:
                    if (player != null && Vector2.Distance(player.transform.position, transform.position) <= wakeRadius)
                    {
                        WakeFromDormant();
                    }
                    break;

                case BossState.Phase1:
                case BossState.Phase2:
                case BossState.Phase3:
                    UpdateCombatState(player);
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;
            if (_state == BossState.Phase1 || _state == BossState.Phase2 || _state == BossState.Phase3)
            {
                _rb.linearVelocity = _moveVel;
            }
            else
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        public void WakeFromDormant(bool forceFullIntro = false)
        {
            if (_state != BossState.Dormant) return;

            _state = BossState.Awakening;
            _engaged = true;
            _moveVel = Vector2.zero;

            if (arenaAtmosphere != null)
            {
                arenaAtmosphere.SetBattleLock(true);
                arenaAtmosphere.SetPhaseLighting(1);
            }

            // Launch Secrets-of-Grindea-style Boss Intro Cutscene (Awakening -> Portrait Dialogue -> Splash Card -> "CHIẾN!")
            AncientTreeIntroCutscene intro = AncientTreeIntroCutscene.EnsureExists();
            intro.PlayIntro(
                this,
                bossPortraitSprite != null ? bossPortraitSprite : spP1Idle0,
                vfxShockwaveBurst,
                forceFullIntro,
                onSwapToStanding: () =>
                {
                    if (this == null) return;
                    SetBodySprite(spP1Idle0);
                    if (bossAuraLight != null)
                    {
                        bossAuraLight.color = new Color(0.36f, 0.96f, 0.78f, 1f);
                        bossAuraLight.intensity = 1.25f;
                    }
                },
                onComplete: () =>
                {
                    if (this == null) return;
                    SetBodySprite(spP1Idle0);
                    _state = BossState.Phase1;
                    _globalAttackCd = 0.85f;
                    OnPhaseChanged?.Invoke(1);
                });
        }

        // =====================================================================
        // Combat Loop & 3-Phase Skill Selection
        // =====================================================================
        private void UpdateCombatState(ArenPlayerController player)
        {
            float dt = Time.deltaTime;
            _globalAttackCd = Mathf.Max(0f, _globalAttackCd - dt);
            _sweepCd = Mathf.Max(0f, _sweepCd - dt);
            _rootsCd = Mathf.Max(0f, _rootsCd - dt);
            _sporeCd = Mathf.Max(0f, _sporeCd - dt);

            if (_activeAttack != AttackKind.None || player == null) return;

            Vector2 toPlayer = (Vector2)player.transform.position - (Vector2)transform.position;
            float dist = toPlayer.magnitude;
            if (Mathf.Abs(toPlayer.x) > 0.15f) SetFacing(toPlayer.x < 0f);

            // Choose next skill when global cooldown is ready
            if (_globalAttackCd <= 0f)
            {
                AttackKind pick = PickNextAttack(dist);
                if (pick != AttackKind.None)
                {
                    StartAttack(pick, toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : Vector2.down);
                    return;
                }
            }

            // Smooth relentless pursuit toward Aren between skills
            float speedMult = _currentPhase == 1 ? 1.0f : (_currentPhase == 2 ? 1.24f : 1.44f);
            if (dist > 2.35f)
            {
                _moveVel = toPlayer.normalized * (baseMoveSpeed * speedMult);
                _animTimer += dt * (5.2f * speedMult);
                bool stepB = ((int)_animTimer & 1) == 1;
                SetBodySprite(_currentPhase >= 2
                    ? (stepB ? spP2Walk1 : spP2Walk0)
                    : (stepB ? spP1Walk1 : spP1Walk0));
            }
            else
            {
                _moveVel = Vector2.zero;
                _animTimer += dt * 2.6f;
                bool b = ((int)_animTimer & 1) == 1;
                SetBodySprite(_currentPhase >= 2 ? spP2Idle0 : (b ? spP1Idle1 : spP1Idle0));
            }
        }

        private AttackKind PickNextAttack(float dist)
        {
            // Phase 2 & 3 unlock Mưa Bào Tử (Spore Rain Barrage)!
            if (_currentPhase >= 2 && _sporeCd <= 0f && UnityEngine.Random.value < (_currentPhase == 3 ? 0.44f : 0.36f))
                return AttackKind.SporeRain;

            // Close range prefers Quét Nhánh Cổ Thụ (Ancient Branch Sweep)
            if (dist <= 4.3f && _sweepCd <= 0f)
                return AttackKind.BranchSweep;

            // Mid/far range prefers Đòn Rễ Trồi Diện Rộng (Erupting Root Spikes)
            if (_rootsCd <= 0f)
                return AttackKind.EruptingRoots;

            if (_sweepCd <= 0f && dist <= 5.6f)
                return AttackKind.BranchSweep;

            if (_currentPhase >= 2 && _sporeCd <= 0f)
                return AttackKind.SporeRain;

            return AttackKind.None;
        }

        private void StartAttack(AttackKind kind, Vector2 dir)
        {
            CancelActiveAttack();
            _activeAttack = kind;
            _moveVel = Vector2.zero;
            if (Mathf.Abs(dir.x) > 0.1f) SetFacing(dir.x < 0f);

            switch (kind)
            {
                case AttackKind.BranchSweep:
                    _attackRoutine = StartCoroutine(BranchSweepRoutine(dir));
                    break;
                case AttackKind.EruptingRoots:
                    _attackRoutine = StartCoroutine(EruptingRootsRoutine());
                    break;
                case AttackKind.SporeRain:
                    _attackRoutine = StartCoroutine(SporeRainRoutine());
                    break;
            }
        }

        // ---------------------------------------------------------------------
        // SKILL 1: QUÉT NHÁNH CỔ THỤ (Ancient Branch Sweep — 2-Hit Combo in P2/P3!)
        // ---------------------------------------------------------------------
        private IEnumerator BranchSweepRoutine(Vector2 initialDir)
        {
            int hits = _currentPhase >= 2 ? 2 : 1;
            float range = _currentPhase == 1 ? 3.85f : (_currentPhase == 2 ? 4.35f : 4.70f);
            float arcDeg = _currentPhase == 1 ? 150f : 172f;

            for (int h = 0; h < hits; h++)
            {
                ArenPlayerController player = ArenPlayerController.Instance;
                Vector2 dir = initialDir;
                if (player != null)
                {
                    Vector2 toP = (Vector2)player.transform.position - (Vector2)transform.position;
                    if (toP.sqrMagnitude > 0.01f) dir = toP.normalized;
                }
                if (Mathf.Abs(dir.x) > 0.1f) SetFacing(dir.x < 0f);

                float windup = h == 0
                    ? (_currentPhase == 1 ? 0.62f : (_currentPhase == 2 ? 0.50f : 0.42f))
                    : (_currentPhase == 2 ? 0.38f : 0.32f);

                SetBodySprite(_currentPhase >= 2
                    ? (spP2Idle0 != null ? spP2Idle0 : spSweepWindup)
                    : (spSweepWindup != null ? spSweepWindup : spP1Idle0));
                Color telColor = _currentPhase >= 2 ? new Color(0.96f, 0.24f, 0.86f, 0.92f) : new Color(1.0f, 0.34f, 0.34f, 0.90f);
                _activeTelegraphObj = AncientTreeBossVfx.SpawnConeTelegraph(transform.position, dir, range, arcDeg, windup, telColor, vfxWarningRing);

                yield return new WaitForSeconds(windup);
                _activeTelegraphObj = null;

                // Explosive forward lunge & branch cleave!
                SetBodySprite(_currentPhase >= 2 && spP2SweepCleave != null ? spP2SweepCleave : spSweepCleave);
                _moveVel = dir * (_currentPhase >= 2 ? 7.2f : 5.4f);

                Color waveTint = _currentPhase >= 2 ? new Color(0.92f, 0.38f, 1.0f, 0.95f) : new Color(0.46f, 1.0f, 0.80f, 0.95f);
                AncientTreeBossVfx.SpawnBranchCleaveWave(transform.position, dir, range, vfxBranchCleave, waveTint);
                GameAudioManager.Instance?.PlaySlash(2);

                // Check melee cone damage against Aren
                if (player != null && !player.IsDead)
                {
                    Vector2 toP = (Vector2)player.transform.position - (Vector2)transform.position;
                    float dist = toP.magnitude;
                    float ang = dist > 0.01f ? Vector2.Angle(dir, toP.normalized) : 0f;
                    if (dist <= range && ang <= arcDeg * 0.52f)
                    {
                        int dmg = h == 0 ? (_currentPhase == 1 ? 26 : 29) : 34;
                        Vector2 kb = dist > 0.01f ? toP.normalized * 8.4f : dir * 8.4f;
                        player.TakeDamage(dmg, kb);
                    }
                }

                yield return new WaitForSeconds(0.16f);
                _moveVel = Vector2.zero;
                yield return new WaitForSeconds(h == 0 && hits > 1 ? 0.14f : (_currentPhase == 3 ? 0.48f : 0.68f));
            }

            _sweepCd = _currentPhase == 1 ? 2.8f : (_currentPhase == 2 ? 2.4f : 1.95f);
            _globalAttackCd = _currentPhase == 3 ? 0.55f : 0.85f;
            _activeAttack = AttackKind.None;
            _attackRoutine = null;
        }

        // ---------------------------------------------------------------------
        // SKILL 2: ĐÒN RỄ TRỒI DIỆN RỘNG (Erupting Root Spikes — 4 / 6 / 9 Roots!)
        // ---------------------------------------------------------------------
        private IEnumerator EruptingRootsRoutine()
        {
            SetBodySprite(_currentPhase >= 2
                ? (spSporeRaise != null ? spSporeRaise : spRootSlam)
                : (spRootSlam != null ? spRootSlam : spP1Idle0));
            yield return new WaitForSeconds(0.32f);

            GameAudioManager.Instance?.PlayCombatHit(true);
            AncientTreeBossVfx.SpawnShockwaveBurst(transform.position + new Vector3(0f, 0.3f, 0f), 2.4f, 0.55f, new Color(0.82f, 0.32f, 1.0f, 0.86f), vfxShockwaveBurst);

            ArenPlayerController player = ArenPlayerController.Instance;
            Vector2 pPos = player != null ? (Vector2)player.transform.position : arenaCenter;

            int count = _currentPhase == 1 ? 4 : (_currentPhase == 2 ? 6 : 9);
            float windup = _currentPhase == 1 ? 0.96f : (_currentPhase == 2 ? 0.88f : 0.80f);
            float spikeRadius = _currentPhase == 3 ? 1.55f : 1.42f;
            int dmg = _currentPhase == 1 ? 24 : (_currentPhase == 2 ? 28 : 32);

            // Always place 1 root right beneath Aren + surrounding strategic ring/cross!
            SpawnRootAtClamped(pPos, spikeRadius, windup, dmg);

            for (int i = 1; i < count; i++)
            {
                yield return new WaitForSeconds(0.11f);
                Vector2 spot;
                if (i == 2 && player != null)
                {
                    // Second tracking root slightly ahead of Aren's movement!
                    spot = (Vector2)player.transform.position + new Vector2(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(-1.1f, 1.1f));
                }
                else
                {
                    // Wide radial ring around Boss & arena space
                    float ang = ((i - 1) / (float)Mathf.Max(1, count - 1)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.22f, 0.22f);
                    float dist = (_currentPhase == 3 && i % 2 == 0) ? UnityEngine.Random.Range(5.2f, 8.8f) : UnityEngine.Random.Range(2.9f, 6.2f);
                    spot = (Vector2)transform.position + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist * 0.82f);
                }
                SpawnRootAtClamped(spot, spikeRadius, windup, dmg);
            }

            yield return new WaitForSeconds(_currentPhase == 3 ? 0.58f : 0.82f);
            _rootsCd = _currentPhase == 1 ? 4.4f : (_currentPhase == 2 ? 3.9f : 3.2f);
            _globalAttackCd = _currentPhase == 3 ? 0.60f : 0.90f;
            _activeAttack = AttackKind.None;
            _attackRoutine = null;
        }

        private void SpawnRootAtClamped(Vector2 rawPos, float radius, float windup, int dmg)
        {
            Vector2 offset = rawPos - arenaCenter;
            if (offset.magnitude > arenaRadius - 1.2f)
                rawPos = arenaCenter + offset.normalized * (arenaRadius - 1.2f);
            AncientTreeBossVfx.SpawnEruptingRootSpike(new Vector3(rawPos.x, rawPos.y, 0f), radius, windup, dmg, vfxWarningRing, vfxRootEmerge, vfxRootPeak);
        }

        // ---------------------------------------------------------------------
        // SKILL 3: MƯA BÀO TỬ (Spore Rain Barrage — Phase 2: 8 / Phase 3: 12!)
        // ---------------------------------------------------------------------
        private IEnumerator SporeRainRoutine()
        {
            SetBodySprite(spSporeRaise != null ? spSporeRaise : spP2Idle0);
            AncientTreeBossVfx.SpawnShockwaveBurst(transform.position + new Vector3(0f, 2.2f, 0f), 2.8f, 0.65f, new Color(0.86f, 0.34f, 1.0f, 0.90f), vfxShockwaveBurst);
            yield return new WaitForSeconds(0.42f);

            int meteorCount = _currentPhase >= 3 ? 12 : 8;
            float fallDur = _currentPhase >= 3 ? 0.78f : 0.88f;
            int impactDmg = _currentPhase >= 3 ? 26 : 22;
            int puddleDmg = 8;

            for (int i = 0; i < meteorCount; i++)
            {
                ArenPlayerController player = ArenPlayerController.Instance;
                Vector2 target;
                if (i % 3 == 0 && player != null)
                {
                    target = (Vector2)player.transform.position + new Vector2(UnityEngine.Random.Range(-1.6f, 1.6f), UnityEngine.Random.Range(-1.3f, 1.3f));
                }
                else
                {
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    float rad = Mathf.Sqrt(UnityEngine.Random.value) * (arenaRadius - 1.6f);
                    target = arenaCenter + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad * 0.86f);
                }

                Vector2 off = target - arenaCenter;
                if (off.magnitude > arenaRadius - 1.3f) target = arenaCenter + off.normalized * (arenaRadius - 1.3f);

                AncientTreeBossVfx.SpawnSporeMeteor(new Vector3(target.x, target.y, 0f), 1.55f, fallDur, impactDmg, puddleDmg, vfxWarningRing, vfxSporeMeteor, vfxSporePuddle);
                yield return new WaitForSeconds(_currentPhase >= 3 ? 0.13f : 0.18f);
            }

            yield return new WaitForSeconds(_currentPhase >= 3 ? 0.65f : 0.88f);
            _sporeCd = _currentPhase >= 3 ? 4.8f : 6.2f;
            _globalAttackCd = _currentPhase >= 3 ? 0.65f : 0.95f;
            _activeAttack = AttackKind.None;
            _attackRoutine = null;
        }

        // =====================================================================
        // Damage Intake, Phase 2/3 Transitions & Victory Sequence
        // =====================================================================
        public void TakeBossDamage(int rawDamage, Vector3 attackerWorldPos, Vector2 knockbackImpulse, bool isHeavyOrCrit)
        {
            if (rawDamage <= 0) return;

            if (_state == BossState.Dormant)
            {
                WakeFromDormant();
                return;
            }
            if (IsInvulnerable) return;

            _currentHp = Mathf.Max(0, _currentHp - rawDamage);

            Vector2 toAttacker = (Vector2)attackerWorldPos - (Vector2)transform.position;
            toAttacker = toAttacker.sqrMagnitude > 0.001f ? toAttacker.normalized : Vector2.down;
            TriggerHitFlash(isHeavyOrCrit ? new Color(1.0f, 0.84f, 0.64f, 1f) : Color.white, 0.10f);
            _recoilTimer = 0.11f;
            _recoilDir = -toAttacker;

            if (isHeavyOrCrit && CombatFeelManager.Instance != null)
            {
                CombatFeelManager.Instance.TriggerCameraShake(-toAttacker, 0.07f, 0.08f);
            }

            // Phase 2 Transition (<= 66% HP)
            if (_currentPhase == 1 && HpRatio <= phase2Threshold && _currentHp > 0)
            {
                StartCoroutine(PhaseTransitionRoutine(2));
                return;
            }

            // Phase 3 Transition (<= 33% HP)
            if (_currentPhase == 2 && HpRatio <= phase3Threshold && _currentHp > 0)
            {
                StartCoroutine(PhaseTransitionRoutine(3));
                return;
            }

            // Boss Defeated -> Launch Root Seal Revival Victory Cutscene!
            if (_currentHp <= 0 && _state != BossState.DeathCutscene && _state != BossState.Defeated)
            {
                StartDeathAndVictoryCutscene();
            }
        }

        private IEnumerator PhaseTransitionRoutine(int nextPhase)
        {
            CancelActiveAttack();
            _state = BossState.PhaseTransition;
            _currentPhase = nextPhase;
            _moveVel = Vector2.zero;
            OnPhaseChanged?.Invoke(nextPhase);

            SetBodySprite(spStagger != null ? spStagger : spP2Idle0);
            yield return new WaitForSeconds(0.45f);

            // Explosive Void-Sap Roar Shockwave pushing back Aren gently
            Vector3 center = transform.position + new Vector3(0f, 1.35f, 0f);
            Color burstCol = nextPhase == 2 ? new Color(0.82f, 0.30f, 1.0f, 0.95f) : new Color(1.0f, 0.28f, 0.72f, 0.98f);
            AncientTreeBossVfx.SpawnShockwaveBurst(center, 4.6f, 0.90f, burstCol, vfxShockwaveBurst);
            GameAudioManager.Instance?.PlayCombatHit(true);

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                Vector2 push = (Vector2)player.transform.position - (Vector2)transform.position;
                if (push.magnitude < 6.8f)
                {
                    player.ApplyExternalPushback((push.sqrMagnitude > 0.01f ? push.normalized : Vector2.down) * 9.5f);
                }
            }

            SetBodySprite(spSporeRaise != null ? spSporeRaise : spP2Idle0);
            if (bossAuraLight != null)
            {
                bossAuraLight.color = nextPhase == 2 ? new Color(0.80f, 0.28f, 1.0f, 1f) : new Color(1.0f, 0.32f, 0.74f, 1f);
                bossAuraLight.intensity = nextPhase == 2 ? 1.50f : 1.85f;
            }
            if (arenaAtmosphere != null) arenaAtmosphere.SetPhaseLighting(nextPhase);

            string toast = nextPhase == 2
                ? "GIAI ĐOẠN II — Hộ Vệ Cổ Thụ giải phóng Mưa Bào Tử Sương Rỗng!"
                : "GIAI ĐOẠN III — Trái Tim Cổ Thụ điên loạn cực độ!";
            EscMenuHud.ShowToast(toast, 3.0f);

            yield return new WaitForSeconds(0.95f);

            _state = nextPhase == 2 ? BossState.Phase2 : BossState.Phase3;
            _sporeCd = 0.6f; // Showcase Mưa Bào Tử soon after entering Phase 2 / Phase 3!
            _globalAttackCd = 0.55f;
        }

        private void StartDeathAndVictoryCutscene()
        {
            CancelActiveAttack();
            _state = BossState.DeathCutscene;
            _moveVel = Vector2.zero;
            if (_hurtboxCollider != null) _hurtboxCollider.enabled = false;
            SetBodySprite(spStagger != null ? spStagger : spP2Idle0);

            AncientTreeVictoryCutscene cutscene = AncientTreeVictoryCutscene.EnsureExists();
            cutscene.PlayVictorySequence(this, arenaAtmosphere, vfxShockwaveBurst, vfxSporeMeteor, HandleVictoryCutsceneCompleted);
        }

        public void SwitchToPurifiedVisual()
        {
            SetBodySprite(spPurified != null ? spPurified : spP1Idle0);
            if (bossAuraLight != null)
            {
                bossAuraLight.color = new Color(0.46f, 1.0f, 0.76f, 1f);
                bossAuraLight.intensity = 1.65f;
            }
        }

        public void BeginPeacefulDissolve()
        {
            StartCoroutine(DissolveRoutine());
        }

        private IEnumerator DissolveRoutine()
        {
            float t = 0f;
            while (t < 1.15f)
            {
                t += Time.unscaledDeltaTime;
                float f = Mathf.Clamp01(t / 1.15f);
                if (bodyRenderer != null) bodyRenderer.color = new Color(1f, 1f, 1f, 1f - f);
                if (groundShadowRenderer != null) groundShadowRenderer.color = new Color(1f, 1f, 1f, (1f - f) * 0.82f);
                if (bossAuraLight != null) bossAuraLight.intensity = Mathf.Lerp(1.65f, 0f, f);
                yield return null;
            }
            if (bodyRenderer != null) bodyRenderer.enabled = false;
            if (groundShadowRenderer != null) groundShadowRenderer.enabled = false;
            if (_footCollider != null) _footCollider.enabled = false;
        }

        public void ForceFinishPurified()
        {
            if (bodyRenderer != null) bodyRenderer.enabled = false;
            if (groundShadowRenderer != null) groundShadowRenderer.enabled = false;
            if (_footCollider != null) _footCollider.enabled = false;
            if (_hurtboxCollider != null) _hurtboxCollider.enabled = false;
            if (bossAuraLight != null) bossAuraLight.enabled = false;
        }

        private void HandleVictoryCutsceneCompleted()
        {
            _state = BossState.Defeated;
            _engaged = false;
            EnemyLootSystem.GrantLootForChapter2Boss(transform.position);
            ForceFinishPurified();
            OnBossDefeated?.Invoke();
            gameObject.SetActive(false);
        }

        // =====================================================================
        // Visual Helpers
        // =====================================================================
        private void SetBodySprite(Sprite sp)
        {
            if (bodyRenderer != null && sp != null) bodyRenderer.sprite = sp;
        }

        private void SetFacing(bool left)
        {
            _facingLeft = left;
            if (bodyRenderer != null)
            {
                bodyRenderer.transform.localScale = new Vector3(left ? -visualScale : visualScale, visualScale, 1f);
            }
        }

        private void TriggerHitFlash(Color col, float dur)
        {
            _hitFlashColor = col;
            _hitFlashTimer = dur;
        }

        private void UpdateHitFlashAndRecoil()
        {
            if (bodyRenderer == null) return;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - Time.deltaTime);
                bodyRenderer.color = Color.Lerp(Color.white, _hitFlashColor, _hitFlashTimer / 0.10f);
            }
            else if (_state != BossState.DeathCutscene)
            {
                bodyRenderer.color = Color.white;
            }

            if (_recoilTimer > 0f)
            {
                _recoilTimer = Mathf.Max(0f, _recoilTimer - Time.deltaTime);
                float r = (_recoilTimer / 0.11f) * 0.14f;
                bodyRenderer.transform.localPosition = new Vector3(_recoilDir.x * r, _recoilDir.y * r * 0.5f, 0f);
            }
            else
            {
                bodyRenderer.transform.localPosition = Vector3.zero;
            }
        }

        private void CancelActiveAttack()
        {
            if (_attackRoutine != null)
            {
                StopCoroutine(_attackRoutine);
                _attackRoutine = null;
            }
            if (_activeTelegraphObj != null)
            {
                Destroy(_activeTelegraphObj);
                _activeTelegraphObj = null;
            }
            _activeAttack = AttackKind.None;
        }
    }
}
