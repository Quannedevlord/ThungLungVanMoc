using System.Collections;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    public enum Map1BTrialStage
    {
        NotStarted = 0,
        DodgeTrial = 1,
        SwordPullMinigame = 2,
        Cutscene = 3,
        EruptionCutscene = 4,
        WelcomeBattle = 5,
        Cleared = 6
    }

    /// <summary>
    /// Unified sacred trial &amp; sword-awakening controller for Map 1B (Map1B_SwordGlade):
    ///   NotStarted -> DodgeTrial (Full-Clearing Chamfered Octagon, Bold Unlit Barriers, 34s)
    ///   -> SwordPullMinigame (Diegetic 3-Stage Ritual:
    ///      Nấc 1/3: Crisp Single Ring + 4 LineRenderer Chains,
    ///      Nấc 2/3: 3-Tap Horizontal Timing-Tap Sliding Bar (Space / E / Click),
    ///      Nấc 3/3: 3 Sharp Orbiting Glyph Seals + 0.12s Hitstop)
    ///   -> Cutscene (Existing Teammate Sword Pickup Cutscene + 100% HP Purification Full Heal)
    ///   -> EruptionCutscene (5.45s 5-Beat Void Mist Eruption from Empty Socket + 2.4s Lore Subtitle)
    ///   -> WelcomeBattle (Balanced 4-Enemy 10-15s Showcase, Campfire Locked)
    ///   -> Cleared (Daylight-Crisp Purified Sanctuary + Subtle West Firefly Whisper Trail back to Map 1A).
    /// - Strictly Unity 6.3 LTS safe: zero ??/??= on UnityEngine.Object, New Input System ONLY,
    ///   URP 2D Sprite-Unlit-Default on all gameplay-critical VFX, TwoConstants on all 9 ParticleSystem axes,
    ///   and Time.timeScale is always safely restored to 1f.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Map1BSwordGladeController : MonoBehaviour
    {
        private enum PullSubStage
        {
            Stage1_BreakChains = 0,
            Stage2_TimingTapBar = 1,
            Stage3_AlignThreeSeals = 2
        }

        private static bool _isActiveTrialLockingCampfire;
        private static bool _isPausingTimeOfDayClock;
        private static bool _isPlayingEruptionCutscene;

        /// <summary>
        /// True ONLY during DodgeTrial, SwordPullMinigame, Cutscene, EruptionCutscene, and WelcomeBattle.
        /// Checked by CheckpointInteractable &amp; CheckpointManager to prevent mid-event campfire rest/save/teleport exploits.
        /// </summary>
        public static bool IsActiveTrialLockingCampfire => _isActiveTrialLockingCampfire;

        /// <summary>
        /// True during DodgeTrial, SwordPullMinigame, Cutscene, and EruptionCutscene so the Day/Night clock pauses
        /// smoothly instead of turning daytime into pitch-black night mid-trial!
        /// </summary>
        public static bool IsPausingTimeOfDayClock => _isPausingTimeOfDayClock;

        /// <summary>
        /// True during Map 1B's EruptionCutscene so TimeOfDayHud hides cleanly while cinema letterbox bars are up.
        /// </summary>
        public static bool IsPlayingEruptionCutscene => _isPlayingEruptionCutscene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticLockFlag()
        {
            _isActiveTrialLockingCampfire = false;
            _isPausingTimeOfDayClock = false;
            _isPlayingEruptionCutscene = false;
        }

        [Header("Core Scene & Asset References (Auto-Resolved if Unassigned)")]
        [SerializeField] private Map1BSwordGladeAssetLibrary assetLibrary;
        [SerializeField] private SwordAltarInteractable swordAltar;
        [SerializeField] private SpriteRenderer pedestalBaseRenderer;
        [SerializeField] private SpriteRenderer daisBaseRenderer;
        [SerializeField] private Light2D altarPointLight;
        [SerializeField] private Light2D globalLight2D;
        [SerializeField] private RandomEnemySpawner randomEnemySpawner;
        [SerializeField] private ScenePortalTrigger westExitPortalToMap1A;
        [SerializeField] private GladeAmbientParticlesFX gladeAmbientParticles;
        [SerializeField] private GameObject altarGlowHalosRoot;
        [SerializeField] private GameObject shrineDustMotesObject;

        [Header("Full-Clearing Chamfered-Octagon Arena & West Corridor Lock")]
        [SerializeField] private Vector2 trialArenaCenter = new Vector2(2.85f, -0.96f);
        [SerializeField] private Vector2 trialArenaSize = new Vector2(19.60f, 8.60f);
        [SerializeField] private float trialArenaChamfer = 2.00f;
        [SerializeField] private float dodgeTrialCameraZoomOut = 1.24f;
        [SerializeField] private Vector2 westExitSealCenter = new Vector2(-16.55f, -1.50f);
        [SerializeField] private float westExitSealLength = 3.10f;
        [SerializeField] private Vector2 retryRespawnPosition = new Vector2(8.50f, 0.55f);

        [Header("Stage 2 — Full-Clearing Dodge Trial ('Ải Né Thức Tỉnh', 34s)")]
        [SerializeField, Range(24f, 40f)] private float sealDurationSeconds = 34.0f;
        [SerializeField] private float wave2StartElapsed = 10.0f;
        [SerializeField] private float wave3StartElapsed = 21.0f;
        [SerializeField] private float circleBlastTelegraph = 0.85f;
        [SerializeField] private float circleBlastRadius = 1.48f;
        [SerializeField] private float rootLanceTelegraph = 0.78f;
        [SerializeField] private float rootLanceWidth = 0.96f;
        [SerializeField] private float radialRingTelegraph = 0.72f;
        [SerializeField] private float radialRingExpandSpeed = 5.4f;
        [SerializeField] private float radialRingThickness = 0.78f;
        [SerializeField] private float voidSweepTelegraph = 0.72f;
        [SerializeField] private float voidSweepDuration = 0.78f;
        [SerializeField] private float voidSweepLaneWidth = 1.60f;
        [SerializeField] private int hazardDamage = 34;
        [SerializeField] private float hazardHitIFrames = 0.65f;

        [Header("Stage 2 — Anti-Camp & Purifying Star Motes")]
        [SerializeField] private float antiCampIntervalMin = 2.6f;
        [SerializeField] private float antiCampIntervalMax = 3.2f;
        [SerializeField] private float minHazardSpacing = 2.85f;
        [SerializeField] private float guaranteedSafeLaneWidth = 2.40f;
        [SerializeField] private float moteSpawnInterval = 4.4f;
        [SerializeField] private int moteClusterMin = 2;
        [SerializeField] private int moteClusterMax = 3;
        [SerializeField] private float moteTimeReductionSeconds = 2.0f;
        [SerializeField] private float maxTotalMoteTimeReduction = 10.0f;
        [SerializeField] private float moteLifetimeSeconds = 7.5f;
        [SerializeField] private float motePickupRadius = 0.92f;

        [Header("Stage 3 — Diegetic 3-Stage Sword Pull Ritual (~18–24s)")]
        [SerializeField] private float ritualCameraZoomIn = 0.82f;
        [SerializeField] private float[] chainPulseSpeeds = { 0.82f, 0.96f, 1.12f, 1.28f };
        [Header("Stage 3 — Nấc 2/3 Timing-Tap Sliding Bar")]
        [SerializeField, Range(2, 5)] private int stage2RequiredTaps = 3;
        [SerializeField] private float[] stage2CursorSpeeds = { 1.18f, 1.48f, 1.82f };
        [SerializeField] private float[] stage2SweetSpotWidths = { 0.24f, 0.18f, 0.14f };
        [SerializeField] private float stage2MissCooldown = 0.22f;
        [SerializeField] private float[] sealOrbitSpeedsDeg = { 162f, 202f, 244f };
        [SerializeField] private float sealHitWindowDeg = 23f;
        [SerializeField] private float climaxHitstopSeconds = 0.12f;
        [SerializeField] private float cutsceneEntryInputGrace = 0.35f;

        [Header("Stage 4 — Daylight-Aware & Night-Proof Glade Purification")]
        [SerializeField] private float purifyCrossfadeDuration = 1.15f;
        [SerializeField] private Color ruinedAltarLightColor = new Color(0.28f, 0.20f, 0.44f, 1f);
        [SerializeField] private float ruinedAltarLightIntensity = 0.05f;
        [SerializeField] private Color purifiedAltarLightColor = new Color(0.32f, 0.88f, 0.76f, 1f);
        [SerializeField] private float purifiedAltarLightIntensity = 0.10f;

        [Header("Stage 5 & 6 — Mini-Cutscene #2 & Balanced Welcome Battle (~12-16s)")]
        [SerializeField] private float postEruptionBreathingRoom = 1.00f;
        [SerializeField] private float minWelcomeSpawnDistFromPlayer = 4.0f;
        [SerializeField] private int welcomeAlphaWolfBaseHp = 260;
        [SerializeField] private int welcomeWolfBaseHp = 180;
        [SerializeField] private int welcomeSlimeBaseHp = 145;
        [SerializeField] private float welcomeWolfSpeed = 2.65f;
        [SerializeField] private int welcomeWolfDamage = 13;
        [SerializeField] private float welcomeSlimeSpeed = 1.70f;
        [SerializeField] private int welcomeSlimeDamage = 9;

        private const int WelcomeTotalEnemyCount = 5;
        private const float PedestalDaisOuterRadius = 3.00f;
        private const float WelcomePedestalExclusionRadius = 4.65f; // >= daisRadius (3.0u) + 1.65u clearance!
        private const float WelcomeMonolithExclusionRadius = 1.85f;
        private static readonly int CloudShadowOpacityId = Shader.PropertyToID("_ShadowOpacity");
        private static readonly int GlobalNightAmountId = Shader.PropertyToID("_GlobalNightAmount");

        private Map1BTrialStage _stage = Map1BTrialStage.NotStarted;
        private Map1BSwordGladeHud _hud;
        private Map1BMistBarrier _arenaBarrier;
        private Map1BMistBarrier _westExitBarrier;
        private GameObject _altarCyanWispsObject;
        private SpriteRenderer _cloudShadowsSr;
        private MaterialPropertyBlock _cloudMpb;
        private CameraFollow2D _camFollow;

        // Visual crossfade & daylight-aware sanctuary layers (ZERO rigid vertical box beams!)
        private SpriteRenderer _pedestalPurifiedOverlaySr;
        private SpriteRenderer _daisPurifiedOverlaySr;
        private SpriteRenderer _swordStandaloneSr;
        private Material _dormantSwordLitMat;
        private Material _pedestalSharedMat;
        private SpriteRenderer _sanctuaryRadialGlowSr;
        private ParticleSystem _ruinedVoidMistPs;
        private ParticleSystem _purifiedFirefliesPs;
        private ParticleSystem _purifiedPetalsPs;
        private readonly List<ParticleSystem> _westGuideWhisperPs = new List<ParticleSystem>();
        private readonly List<SpriteRenderer> _bloomDecalSrs = new List<SpriteRenderer>();
        private Light2D _sanctuaryGladeLight;
        private Light2D _sanctuaryShrineLight;
        private Vector3 _swordBaseLocalPos = new Vector3(0f, 1.88f, 0f);
        private Vector3 _pullArenBasePos;

        // Stage 2 Dodge Trial runtime state
        private float _sealRemaining;
        private float _trialElapsed;
        private float _trialStartGraceTimer;
        private float _totalMoteReductionApplied;
        private float _hazardSpawnTimer;
        private float _radialRingTimer;
        private float _antiCampTimer;
        private float _moteSpawnTimer;
        private float _lastDetonationScheduledTime;
        private readonly List<Vector2> _recentCircleCenters = new List<Vector2>();
        private readonly List<float> _recentCircleExpiries = new List<float>();

        // Stage 3 Diegetic Sword Pull Ritual runtime state
        private PullSubStage _pullSubStage;
        private GameObject _ritualWorldRoot;
        private readonly List<Map1BVoidChainTether> _activeChains = new List<Map1BVoidChainTether>();
        private int _chainsBroken;
        private SpriteRenderer _chainTargetRingSr;
        private SpriteRenderer _chainPulseRingSr;
        private SpriteRenderer _chainSweetGlowSr;
        private float _chainPulseNorm;
        private float _pullInputCooldown;
        private bool _pullWaitKeyRelease;

        // Nấc 2/3 Horizontal Timing-Tap Sliding Bar (Space / E / Left Click)
        private const float Stage2BarWidth = 3.44f;
        private const float Stage2BarHeight = 0.42f;
        private const float Stage2InnerSpan = 3.12f;
        private GameObject _timingBarRoot;
        private SpriteRenderer _timingBarFrameSr;
        private SpriteRenderer _timingBarSweetSr;
        private SpriteRenderer _timingBarCursorSr;
        private readonly List<SpriteRenderer> _timingPipSrs = new List<SpriteRenderer>();
        private Vector3 _timingBarBasePos;
        private int _stage2TapsDone;
        private float _stage2Cursor01;
        private float _stage2CursorDir = 1f;
        private float _stage2SweetCenter01 = 0.50f;
        private float _stage2BarShakeTimer;
        private float _stage2MissFlashTimer;

        // Nấc 3/3 Three Orbiting Etched Golden Rune Gates + Starlight Comet with Fading Ribbon Trail
        private SpriteRenderer _sealOrbitRingSr;
        private readonly SpriteRenderer[] _sealGateSrs = new SpriteRenderer[3];
        private readonly float[] _sealGateAnglesDeg = { 90f, 210f, 330f };
        private SpriteRenderer _sealSparkSr;
        private LineRenderer _sealCometTrailLr;
        private readonly Vector3[] _sealCometPts = new Vector3[14];
        private int _sealsLocked;
        private float _sealSparkAngleDeg;
        private float _sealGateRedFlashTimer;
        private bool _isPlayingClimaxHitstop;
        private Coroutine _climaxRoutine;

        // Stage 4 Purification crossfade state
        private bool _purifyStarted;
        private bool _purifyComplete;
        private float _purifyLerp;

        // Stage 5 Mini-Cutscene #2 & Stage 6 Welcome Battle state
        private Coroutine _eruptionRoutine;
        private Coroutine _welcomeRoutine;
        private Coroutine _retryRoutine;
        private bool _isHandlingLocalRetry;
        private readonly List<RpgEnemyController> _welcomeEnemies = new List<RpgEnemyController>();
        private int _welcomeSpawnedCount;
        private int _welcomeDefeatedCount;
        private bool _welcomeBattleActive;
        private bool _purificationHealGranted;

        // Procedural runtime AudioClips (disposed cleanly on destroy)
        private AudioClip _sfxMoteChime;
        private AudioClip _sfxResonanceChime;
        private AudioClip _sfxMissClank;
        private AudioClip _sfxBarrierLock;
        private AudioClip _sfxBarrierUnlock;
        private AudioClip _sfxHazardBlast;
        private AudioClip _sfxPurifyWave;
        private AudioClip _sfxSurgeWarn;
        private AudioClip _sfxSocketCrack;
        private AudioClip _sfxHealChime;

        private readonly Collider2D[] _overlapBuf = new Collider2D[16];

        public Map1BTrialStage CurrentStage => _stage;

        private void SetStage(Map1BTrialStage next)
        {
            _stage = next;
            bool lockCampfire =
                next == Map1BTrialStage.DodgeTrial ||
                next == Map1BTrialStage.SwordPullMinigame ||
                next == Map1BTrialStage.Cutscene ||
                next == Map1BTrialStage.EruptionCutscene ||
                next == Map1BTrialStage.WelcomeBattle;
            _isActiveTrialLockingCampfire = lockCampfire;
            _isPausingTimeOfDayClock =
                next == Map1BTrialStage.DodgeTrial ||
                next == Map1BTrialStage.SwordPullMinigame ||
                next == Map1BTrialStage.Cutscene ||
                next == Map1BTrialStage.EruptionCutscene;
            _isPlayingEruptionCutscene = (next == Map1BTrialStage.EruptionCutscene);

            SetCombatCloudClarity(lockCampfire);
        }

        private void SetCombatCloudClarity(bool combatActive)
        {
            if (_cloudShadowsSr == null) return;
            if (!_cloudShadowsSr.gameObject.activeInHierarchy) return;
            if (_cloudMpb == null) _cloudMpb = new MaterialPropertyBlock();
            _cloudShadowsSr.GetPropertyBlock(_cloudMpb);
            _cloudMpb.SetFloat(CloudShadowOpacityId, combatActive ? 0.22f : 0.72f);
            _cloudShadowsSr.SetPropertyBlock(_cloudMpb);
        }

        private void Awake()
        {
            NormalizeLegacySerializedDefaults();
            ResolveSceneReferences();
            BuildRuntimeAudioClips();
            SetupHudAndBarriers();
            SetupPedestalAndSanctuaryLayers();
            DisableLegacyWhiteBarObjects();
        }

        private void NormalizeLegacySerializedDefaults()
        {
            // Safety guard if Map1B_SwordGlade.unity is played before re-running "3. Build Map 1B (Sword Glade)"
            if (trialArenaSize.y > 8.80f)
            {
                trialArenaCenter = new Vector2(2.85f, -0.96f);
                trialArenaSize = new Vector2(19.60f, 8.60f);
                trialArenaChamfer = 2.00f;
            }
            if (dodgeTrialCameraZoomOut < 1.20f) dodgeTrialCameraZoomOut = 1.24f;
            if (ruinedAltarLightIntensity > 0.12f)
            {
                ruinedAltarLightColor = new Color(0.28f, 0.20f, 0.44f, 1f);
                ruinedAltarLightIntensity = 0.05f;
            }
            if (purifiedAltarLightIntensity > 0.18f)
            {
                purifiedAltarLightColor = new Color(0.32f, 0.88f, 0.76f, 1f);
                purifiedAltarLightIntensity = 0.10f;
            }
            if (stage2RequiredTaps < 2) stage2RequiredTaps = 3;
            if (stage2CursorSpeeds == null || stage2CursorSpeeds.Length == 0)
                stage2CursorSpeeds = new[] { 1.18f, 1.48f, 1.82f };
            if (stage2SweetSpotWidths == null || stage2SweetSpotWidths.Length == 0)
                stage2SweetSpotWidths = new[] { 0.24f, 0.18f, 0.14f };
            if (welcomeAlphaWolfBaseHp < 250) welcomeAlphaWolfBaseHp = 260;
            if (welcomeWolfBaseHp < 175) welcomeWolfBaseHp = 180;
            if (welcomeSlimeBaseHp < 140) welcomeSlimeBaseHp = 145;
        }

        private void Start()
        {
            if (!Application.isPlaying) return;

            DisablePreExistingRoamingEnemies();
            DisableLegacyWhiteBarObjects();

            PlayerProgressState stats = PlayerProgressState.HasInstance ? PlayerProgressState.Instance : null;
            bool alreadyCleared = stats != null && (stats.Map1BCleared || stats.HasSword);

            if (alreadyCleared)
            {
                EnterClearedImmediateOnLoad();
            }
            else
            {
                EnterNotStartedState();
            }
        }

        private void OnDisable()
        {
            _isActiveTrialLockingCampfire = false;
            _isPausingTimeOfDayClock = false;
            _isPlayingEruptionCutscene = false;
            SetCombatCloudClarity(false);
            CleanupRitualWorldObjects();
            CleanupPlayerHooksAndCamera();
        }

        private void OnDestroy()
        {
            _isActiveTrialLockingCampfire = false;
            _isPausingTimeOfDayClock = false;
            _isPlayingEruptionCutscene = false;
            SetCombatCloudClarity(false);
            Map1BTelegraphVfx.CancelAllActive();
            CleanupRitualWorldObjects();
            CleanupPlayerHooksAndCamera();
            if (_dormantSwordLitMat != null)
            {
                Destroy(_dormantSwordLitMat);
                _dormantSwordLitMat = null;
            }
            DestroyAudioClip(ref _sfxMoteChime);
            DestroyAudioClip(ref _sfxResonanceChime);
            DestroyAudioClip(ref _sfxMissClank);
            DestroyAudioClip(ref _sfxBarrierLock);
            DestroyAudioClip(ref _sfxBarrierUnlock);
            DestroyAudioClip(ref _sfxHazardBlast);
            DestroyAudioClip(ref _sfxPurifyWave);
            DestroyAudioClip(ref _sfxSurgeWarn);
            DestroyAudioClip(ref _sfxSocketCrack);
            DestroyAudioClip(ref _sfxHealChime);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            // Smooth Ruined -> Purified crossfade (works during Cutscene & Eruption too!)
            if (_purifyStarted && !_purifyComplete)
            {
                float dtU = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                _purifyLerp = Mathf.MoveTowards(_purifyLerp, 1f, dtU / Mathf.Max(0.15f, purifyCrossfadeDuration));
                ApplyPurificationVisualBlend(_purifyLerp);
                if (_purifyLerp >= 1f) _purifyComplete = true;
            }
            else if (_purifyComplete && !SwordPullCutsceneController.IsPlaying && _stage != Map1BTrialStage.EruptionCutscene)
            {
                // Continuously adapt purified sanctuary lights between crisp noon daylight & luminous night!
                RefreshDaylightAwareSanctuaryLighting(1f);
            }

            if (_isHandlingLocalRetry || _isPlayingClimaxHitstop) return;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen)
            {
                if (_hud != null) _hud.SetInteractPrompt(false);
                return;
            }

            switch (_stage)
            {
                case Map1BTrialStage.NotStarted:
                    UpdateNotStarted();
                    break;
                case Map1BTrialStage.DodgeTrial:
                    UpdateDodgeTrial(Time.deltaTime);
                    break;
                case Map1BTrialStage.SwordPullMinigame:
                    UpdateSwordPullRitual(Time.deltaTime);
                    break;
                case Map1BTrialStage.Cutscene:
                case Map1BTrialStage.EruptionCutscene:
                    if (_hud != null) _hud.SetInteractPrompt(false);
                    break;
                case Map1BTrialStage.WelcomeBattle:
                    UpdateWelcomeBattle();
                    break;
                case Map1BTrialStage.Cleared:
                    if (_hud != null) _hud.SetInteractPrompt(false);
                    break;
            }
        }

        // =========================================================================
        // Public Pedestal Interaction API (called by SwordAltarInteractable)
        // =========================================================================

        public bool CanInteractWithPedestal(ArenPlayerController player)
        {
            if (_stage != Map1BTrialStage.NotStarted) return false;
            if (_isHandlingLocalRetry || SwordPullCutsceneController.IsPlaying) return false;
            if (EscMenuHud.IsMenuOpen || SaveSlotMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen) return false;
            return true;
        }

        public string GetPedestalInteractPrompt()
        {
            return _stage == Map1BTrialStage.NotStarted ? "[E] Chạm vào Cổ Kiếm" : string.Empty;
        }

        public void OnPedestalInteracted(ArenPlayerController player)
        {
            if (!CanInteractWithPedestal(player)) return;
            BeginDodgeTrial(player);
        }

        // =========================================================================
        // Stage 1: NotStarted (Abandoned Quiet Clearing + Dormant Sealed Sword)
        // =========================================================================

        private void EnterNotStartedState()
        {
            SetStage(Map1BTrialStage.NotStarted);
            _purifyStarted = false;
            _purifyComplete = false;
            _purifyLerp = 0f;
            _purificationHealGranted = false;

            Map1BTelegraphVfx.CancelAllActive();
            CleanupRitualWorldObjects();
            DisablePreExistingRoamingEnemies();
            DisableLegacyWhiteBarObjects();

            if (swordAltar != null) swordAltar.isSwordPulled = false;

            ApplyPurificationVisualBlend(0f);
            SetStandaloneSwordStage(visible: true, stageIndex: 0, liftHeightUnits: 0f, trembleX: 0f);
            SetWestGuideWhisperActive(false);

            if (_arenaBarrier != null) _arenaBarrier.SetActiveImmediate(false);
            SetWestExitLocked(false);

            if (_hud != null) _hud.HideAllPanelsImmediate();

            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                player.ExternalAttackLocked = true;
                player.ExternalMovementAndRollLocked = false;
                player.OnCustomDeathHandler = null;
            }
            if (_camFollow != null) _camFollow.EndCinematicOverride(5.0f);
        }

        private void UpdateNotStarted()
        {
            ArenPlayerController player = ResolvePlayer();
            bool showPrompt = false;
            if (player != null && !player.IsDead && swordAltar != null)
            {
                float dist = Vector2.Distance(player.transform.position, swordAltar.transform.position);
                showPrompt = swordAltar.IsPlayerInRange || dist <= 2.05f;
            }
            if (_hud != null) _hud.SetInteractPrompt(showPrompt, "[E] Chạm vào Cổ Kiếm");
        }

        // =========================================================================
        // Stage 2: Full-Clearing Chamfered-Octagon Dodge Trial (34s, 3 Waves)
        // =========================================================================

        private void BeginDodgeTrial(ArenPlayerController player)
        {
            SetStage(Map1BTrialStage.DodgeTrial);
            _sealRemaining = Mathf.Clamp(sealDurationSeconds, 24f, 40f);
            _trialElapsed = 0f;
            _trialStartGraceTimer = 1.65f; // Timer bar shows immediately; 1.65s + 1.00s = 2.65s calm start before first two red circles!
            _totalMoteReductionApplied = 0f;
            _hazardSpawnTimer = 1.00f;
            _radialRingTimer = 2.6f;
            _antiCampTimer = UnityEngine.Random.Range(antiCampIntervalMin, antiCampIntervalMax);
            _moteSpawnTimer = 1.65f;
            _lastDetonationScheduledTime = 0f;
            _recentCircleCenters.Clear();
            _recentCircleExpiries.Clear();

            Map1BTelegraphVfx.CancelAllActive();
            DisablePreExistingRoamingEnemies();
            DisableLegacyWhiteBarObjects();
            SetStandaloneSwordStage(visible: true, stageIndex: 0, liftHeightUnits: 0f, trembleX: 0f);

            if (_hud != null)
            {
                _hud.HideAllPanelsImmediate();
                _hud.SetSealBarVisible(true);
                _hud.UpdateSealBar(1f, _sealRemaining, 1);
            }

            if (player != null)
            {
                Vector2 clamped = ClampPointInsideArena(player.transform.position, 0.90f);
                player.transform.position = new Vector3(clamped.x, clamped.y, 0f);
                player.ExternalAttackLocked = true;
                player.ExternalMovementAndRollLocked = false;
                player.OnCustomDeathHandler = HandleLocalPlayerDeath;
                player.GrantInvulnerability(0.95f);
                Physics2D.SyncTransforms();
            }

            if (_camFollow != null)
            {
                // Offset camera upward (+0.90u) & zoom out (1.24x) so top octagon edge sits cleanly below "Đợt 1/3–3/3" HUD!
                _camFollow.BeginCinematicOverride(
                    new Vector3(trialArenaCenter.x, trialArenaCenter.y + 0.90f, 0f),
                    zoomMultiplier: Mathf.Clamp(dodgeTrialCameraZoomOut, 1.16f, 1.30f),
                    panSpeed: 3.2f);
            }

            if (_arenaBarrier != null) _arenaBarrier.SetActiveImmediate(true);
            SetWestExitLocked(true);

            PlaySfx(_sfxBarrierLock, 0.88f, 0.96f, 1.04f);
            if (CombatFeelManager.Instance != null)
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.12f, 0.22f);
            EscMenuHud.ShowToast("Phong Ấn thức tỉnh! Né vùng đỏ · Lộn xuyên sóng · Chạm Sao Sáng!", 3.0f);
        }

        private void UpdateDodgeTrial(float dt)
        {
            if (_trialStartGraceTimer > 0f)
            {
                _trialStartGraceTimer -= dt;
                if (_hud != null)
                {
                    _hud.SetSealBarVisible(true);
                    _hud.UpdateSealBar(_sealRemaining / Mathf.Max(1f, sealDurationSeconds), _sealRemaining, 1);
                }
                return;
            }

            _trialElapsed += dt;
            _sealRemaining = Mathf.Max(0f, _sealRemaining - dt);
            PruneExpiredCircleRecords();

            int wave = ResolveCurrentWave();
            float frac = _sealRemaining / Mathf.Max(1f, sealDurationSeconds);
            if (_hud != null) _hud.UpdateSealBar(frac, _sealRemaining, wave);

            if (frac < 0.55f)
            {
                SetStandaloneSwordStage(visible: true, stageIndex: 1, liftHeightUnits: 0f, trembleX: 0f);
            }

            if (_sealRemaining <= 0f)
            {
                CompleteDodgeTrialAndBeginSwordPull();
                return;
            }

            ArenPlayerController player = ResolvePlayer();
            Vector2 playerPos = player != null ? (Vector2)player.transform.position : retryRespawnPosition;

            // Anti-Corner-Camping every 2.6–3.2s directly on Aren's live position
            _antiCampTimer -= dt;
            if (_antiCampTimer <= 0f)
            {
                _antiCampTimer = UnityEngine.Random.Range(antiCampIntervalMin, antiCampIntervalMax);
                Vector2 target = ClampPointInsideArena(playerPos, 1.05f);
                ScheduleCircleBlast(target, circleBlastRadius, circleBlastTelegraph);
            }

            // Wave 2 & 3 Pedestal Crisp Crimson-Violet Radial Shockwave Ring (Roll i-frames!)
            if (wave >= 2)
            {
                _radialRingTimer -= dt;
                if (_radialRingTimer <= 0f)
                {
                    _radialRingTimer = wave == 2 ? 4.8f : 5.4f;
                    Map1BTelegraphVfx.SpawnRadialRingWave(
                        GetAltarBaseWorldPosition() + new Vector3(0f, 0.25f, 0f),
                        maxRadius: 15.5f,
                        telegraphDuration: radialRingTelegraph,
                        expandSpeed: radialRingExpandSpeed,
                        ringThickness: radialRingThickness,
                        damage: hazardDamage,
                        hitIFrames: hazardHitIFrames,
                        lib: assetLibrary,
                        onLaunch: () => PlaySfx(_sfxHazardBlast, 0.72f, 0.76f, 0.88f));
                }
            }

            // Escalating Wave Hazard Cadence
            _hazardSpawnTimer -= dt;
            if (_hazardSpawnTimer <= 0f)
            {
                SpawnWavePattern(wave, playerPos);
                _hazardSpawnTimer = wave == 1 ? 1.50f : (wave == 2 ? 1.40f : 1.32f);
            }

            // Crisp Cyan-Gold Diamond Star Motes (strictly >= 1.2u clear of cliffs/trees/monoliths!)
            _moteSpawnTimer -= dt;
            if (_moteSpawnTimer <= 0f)
            {
                SpawnPurifyMoteCluster(playerPos);
                _moteSpawnTimer = moteSpawnInterval;
            }
        }

        private int ResolveCurrentWave()
        {
            float progress = 1f - (_sealRemaining / Mathf.Max(1f, sealDurationSeconds));
            if (_trialElapsed >= wave3StartElapsed || progress >= 0.64f) return 3;
            if (_trialElapsed >= wave2StartElapsed || progress >= 0.30f) return 2;
            return 1;
        }

        private void SpawnWavePattern(int wave, Vector2 playerPos)
        {
            Vector2 safeDir = (trialArenaCenter - playerPos).sqrMagnitude > 0.25f
                ? (trialArenaCenter - playerPos).normalized
                : Vector2.left;
            Vector2 safeLanePoint = ClampPointInsideArena(playerPos + safeDir * 2.3f, 1.1f);

            int circleCount = wave == 1 ? 2 : 1;
            for (int i = 0; i < circleCount; i++)
            {
                if (TryPickSafeSpacedHazardPoint(safeLanePoint, out Vector2 pt))
                {
                    ScheduleCircleBlast(pt, circleBlastRadius, circleBlastTelegraph + i * 0.26f);
                }
            }

            if (wave == 2)
            {
                SpawnArenaRootLance(safeLanePoint, allowDiagonal: true);
            }
            else if (wave >= 3)
            {
                if (UnityEngine.Random.value < 0.52f)
                    SpawnConvergingXRootFissures(playerPos, safeLanePoint);
                else
                    SpawnArenaVoidSweep(safeLanePoint);
            }
        }

        private void ScheduleCircleBlast(Vector2 worldPos, float radius, float telegraphDur)
        {
            float now = Time.time;
            float proposedDet = now + telegraphDur;
            if (proposedDet - _lastDetonationScheduledTime < 0.22f)
            {
                telegraphDur += 0.24f;
                proposedDet = now + telegraphDur;
            }
            _lastDetonationScheduledTime = proposedDet;

            _recentCircleCenters.Add(worldPos);
            _recentCircleExpiries.Add(proposedDet + 0.15f);

            Map1BTelegraphVfx.SpawnCircleBlast(
                new Vector3(worldPos.x, worldPos.y, 0f),
                radius, telegraphDur, hazardDamage, hazardHitIFrames, assetLibrary,
                onDetonate: () => PlaySfx(_sfxHazardBlast, 0.62f, 0.90f, 1.08f));
        }

        private void SpawnClippedRootLance(Vector2 rawStart, Vector2 rawEnd, float width, float telegraphDur, System.Action onDetonate = null)
        {
            Vector2 start = rawStart;
            Vector2 end = rawEnd;
            if (_arenaBarrier != null)
            {
                if (!_arenaBarrier.ClipSegmentToOctagon(rawStart, rawEnd, 0.72f, out start, out end))
                    return;
            }
            Vector2 diff = end - start;
            float len = diff.magnitude;
            if (len < 2.4f) return;

            Map1BTelegraphVfx.SpawnRootLance(
                new Vector3(start.x, start.y, 0f),
                diff / len, len, width, telegraphDur,
                hazardDamage, hazardHitIFrames, assetLibrary,
                onDetonate: onDetonate);
        }

        private void SpawnArenaRootLance(Vector2 safeLanePoint, bool allowDiagonal)
        {
            Rect r = GetArenaRect();
            float roll = UnityEngine.Random.value;
            Vector2 rawStart;
            Vector2 rawEnd;

            if (allowDiagonal && roll < 0.36f)
            {
                bool topLeftToBotRight = UnityEngine.Random.value < 0.5f;
                rawStart = topLeftToBotRight
                    ? new Vector2(r.xMin + 1.0f, r.yMax - 0.8f)
                    : new Vector2(r.xMin + 1.0f, r.yMin + 0.8f);
                rawEnd = topLeftToBotRight
                    ? new Vector2(r.xMax - 1.0f, r.yMin + 0.8f)
                    : new Vector2(r.xMax - 1.0f, r.yMax - 0.8f);

                Vector2 d = (rawEnd - rawStart).normalized;
                Vector2 perp = new Vector2(-d.y, d.x);
                float signedDist = Vector2.Dot(safeLanePoint - rawStart, perp);
                if (Mathf.Abs(signedDist) < guaranteedSafeLaneWidth * 0.65f)
                {
                    float push = signedDist >= 0f ? -2.2f : 2.2f;
                    rawStart += perp * push;
                    rawEnd += perp * push;
                }
            }
            else if (roll < 0.72f)
            {
                float y = PickRowAvoidingSafePoint(r.yMin + 1.0f, r.yMax - 1.0f, safeLanePoint.y, guaranteedSafeLaneWidth * 0.55f);
                bool leftToRight = UnityEngine.Random.value < 0.5f;
                rawStart = new Vector2(leftToRight ? r.xMin : r.xMax, y);
                rawEnd = new Vector2(leftToRight ? r.xMax : r.xMin, y);
            }
            else
            {
                float x = PickRowAvoidingSafePoint(r.xMin + 1.6f, r.xMax - 1.6f, safeLanePoint.x, guaranteedSafeLaneWidth * 0.55f);
                bool bottomToTop = UnityEngine.Random.value < 0.5f;
                rawStart = new Vector2(x, bottomToTop ? r.yMin : r.yMax);
                rawEnd = new Vector2(x, bottomToTop ? r.yMax : r.yMin);
            }

            SpawnClippedRootLance(rawStart, rawEnd, rootLanceWidth, rootLanceTelegraph,
                onDetonate: () => PlaySfx(_sfxHazardBlast, 0.64f, 0.84f, 0.96f));
        }

        private void SpawnConvergingXRootFissures(Vector2 playerPos, Vector2 safeLanePoint)
        {
            Vector2 center = ClampPointInsideArena(Vector2.Lerp(playerPos, trialArenaCenter, 0.35f), 2.8f);
            if (Vector2.Distance(center, safeLanePoint) < 1.8f)
                center = ClampPointInsideArena(center + new Vector2(2.1f, -1.2f), 2.8f);

            Vector2 d1 = new Vector2(1f, 0.56f).normalized;
            Vector2 d2 = new Vector2(1f, -0.56f).normalized;
            const float halfArm = 4.6f;

            SpawnClippedRootLance(center - d1 * halfArm, center + d1 * halfArm,
                rootLanceWidth * 0.92f, rootLanceTelegraph + 0.08f,
                onDetonate: () => PlaySfx(_sfxHazardBlast, 0.64f, 0.82f, 0.94f));

            SpawnClippedRootLance(center - d2 * halfArm, center + d2 * halfArm,
                rootLanceWidth * 0.92f, rootLanceTelegraph + 0.24f);
        }

        private void SpawnArenaVoidSweep(Vector2 safeLanePoint)
        {
            Rect r = GetArenaRect();
            float laneH = r.height / 3f;
            int safeLaneIdx = Mathf.Clamp(Mathf.FloorToInt((safeLanePoint.y - r.yMin) / laneH), 0, 2);
            int chosenLane = (safeLaneIdx + UnityEngine.Random.Range(1, 3)) % 3;
            float laneY = r.yMin + (chosenLane + 0.5f) * laneH;

            bool rightToLeft = UnityEngine.Random.value < 0.55f;
            Vector2 rawStart = new Vector2(rightToLeft ? r.xMax : r.xMin, laneY);
            Vector2 rawEnd = new Vector2(rightToLeft ? r.xMin : r.xMax, laneY);

            Vector2 clippedA = rawStart;
            Vector2 clippedB = rawEnd;
            if (_arenaBarrier != null)
            {
                if (!_arenaBarrier.ClipSegmentToOctagon(rawStart, rawEnd, 0.72f, out clippedA, out clippedB))
                    return;
            }
            Vector2 diff = clippedB - clippedA;
            float len = diff.magnitude;
            if (len < 3.5f) return;

            Map1BTelegraphVfx.SpawnVoidSweep(
                new Vector3(clippedA.x, clippedA.y, 0f), diff / len, len, voidSweepLaneWidth,
                voidSweepTelegraph, voidSweepDuration,
                hazardDamage, hazardHitIFrames, assetLibrary,
                onLaunch: () =>
                {
                    if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayDash();
                });
        }

        private void SpawnPurifyMoteCluster(Vector2 playerPos)
        {
            int count = UnityEngine.Random.Range(moteClusterMin, moteClusterMax + 1);
            List<Vector2> placed = new List<Vector2>(count);

            for (int i = 0; i < count; i++)
            {
                if (!TryPickSafeMotePoint(playerPos, minDistFromPlayer: 2.3f, placed, minDistFromOthers: 2.3f, out Vector2 pt))
                    continue;

                placed.Add(pt);
                Map1BTelegraphVfx.SpawnPurifyMote(
                    new Vector3(pt.x, pt.y, 0f),
                    moteLifetimeSeconds, motePickupRadius, assetLibrary,
                    onCollected: HandlePurifyMoteCollected);
            }
        }

        private void HandlePurifyMoteCollected(Vector3 moteWorldPos)
        {
            if (_stage != Map1BTrialStage.DodgeTrial) return;

            PlaySfx(_sfxMoteChime, 0.92f, 0.96f, 1.08f);

            Vector3 swordHiltWorld = GetSwordHiltWorldPosition();
            Map1BTelegraphVfx.SpawnHomingLightStream(moteWorldPos, swordHiltWorld, assetLibrary, () =>
            {
                if (_stage != Map1BTrialStage.DodgeTrial) return;

                float budgetLeft = Mathf.Max(0f, maxTotalMoteTimeReduction - _totalMoteReductionApplied);
                float applied = Mathf.Min(moteTimeReductionSeconds, budgetLeft);
                if (applied > 0.01f)
                {
                    _totalMoteReductionApplied += applied;
                    _sealRemaining = Mathf.Max(0f, _sealRemaining - applied);
                }

                if (_hud != null)
                {
                    _hud.FlashSealBarMoteGain();
                    _hud.UpdateSealBar(_sealRemaining / Mathf.Max(1f, sealDurationSeconds), _sealRemaining, ResolveCurrentWave());
                }
                PulsePedestalBriefly();
            });
        }

        private void PulsePedestalBriefly()
        {
            if (altarPointLight != null)
                altarPointLight.intensity = Mathf.Min(0.15f, altarPointLight.intensity + 0.05f);
        }

        // =========================================================================
        // Stage 3: Diegetic 3-Stage Sword Pull Ritual (~20–25s, Camera Zoom IN)
        //   Nấc 1/3: 4 Crisp LineRenderer Chains + ONE Razor-Sharp Shrinking Ring
        //   Nấc 2/3: Thick Dark-Backed Curved Tension Gauge + Void Surge + Aren Strain
        //   Nấc 3/3: 3 Sharp Orbiting Golden Glyph Seals + 0.12s Hitstop Climax
        // =========================================================================

        private void CompleteDodgeTrialAndBeginSwordPull()
        {
            SetStage(Map1BTrialStage.SwordPullMinigame);
            Map1BTelegraphVfx.CancelAllActive();
            CleanupRitualWorldObjects();

            // Immediately dissolve arena boundary smoothly (0.50s) — never stays up during Nấc 1/3!
            if (_arenaBarrier != null) _arenaBarrier.DissolveWithVfx(assetLibrary, 0.50f);
            PlaySfx(_sfxBarrierUnlock, 0.92f, 0.98f, 1.05f);

            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                player.ExternalAttackLocked = true;
                player.ExternalMovementAndRollLocked = true;
                player.GrantInvulnerability(45f);
                player.CancelBasicAttackForSkill();
                player.ResetMovementVelocity();

                _pullArenBasePos = GetAltarBaseWorldPosition() + new Vector3(0f, -0.58f, 0f);
                player.transform.position = _pullArenBasePos;
                player.SetFacingFromDirection(Vector2.up);
                Physics2D.SyncTransforms();
            }

            if (_camFollow != null)
            {
                _camFollow.BeginCinematicOverride(
                    GetAltarBaseWorldPosition() + new Vector3(0f, 0.72f, 0f),
                    zoomMultiplier: Mathf.Clamp(ritualCameraZoomIn, 0.78f, 0.90f),
                    panSpeed: 3.2f);
            }

            _pullInputCooldown = 0.25f;
            _pullWaitKeyRelease = IsPullKeyCurrentlyHeld();

            if (_hud != null)
            {
                _hud.HideAllPanelsImmediate();
                _hud.SetRitualHudVisible(true);
            }

            BeginPullStage1_BreakChains();
        }

        private void BeginPullStage1_BreakChains()
        {
            _pullSubStage = PullSubStage.Stage1_BreakChains;
            _chainsBroken = 0;
            _chainPulseNorm = 0f;
            CleanupRitualWorldObjects();

            _ritualWorldRoot = new GameObject("Map1B_DiegeticRitualWorldRoot");
            _ritualWorldRoot.transform.SetParent(transform, false);

            Vector3 swordHilt = GetSwordHiltWorldPosition();
            Vector3[] monolithAnchors = ResolveFourMonolithAnchors();
            _activeChains.Clear();
            for (int i = 0; i < monolithAnchors.Length; i++)
            {
                _activeChains.Add(Map1BTelegraphVfx.SpawnVoidChainTether(monolithAnchors[i], swordHilt, assetLibrary));
            }

            // Delicate etched golden-jade shrinking rune circle + antique-gold target ring + sweet-spot aura
            Vector3 ringCenter = GetAltarBaseWorldPosition() + new Vector3(0f, 1.38f, 0f);
            _chainTargetRingSr = CreateWorldRing("Ritual_ChainTargetRing", ringCenter,
                Map1BTelegraphVfx.GetRitualTargetRingSprite(assetLibrary),
                new Color(1f, 0.96f, 0.86f, 0.88f), radius: 1.35f, sortingOrder: 20, ovalSquashY: 0.88f, useAdditive: true);
            _chainPulseRingSr = CreateWorldRing("Ritual_ChainPulseRing", ringCenter,
                Map1BTelegraphVfx.GetRitualRingCrispSprite(assetLibrary),
                new Color(0.92f, 1f, 0.95f, 0.82f), radius: 2.55f, sortingOrder: 21, ovalSquashY: 0.88f, useAdditive: true);

            GameObject sweetGo = new GameObject("Ritual_ChainSweetGlow");
            sweetGo.transform.SetParent(_ritualWorldRoot.transform, false);
            sweetGo.transform.position = ringCenter;
            sweetGo.transform.localScale = new Vector3(1.15f, 0.98f, 1f);
            _chainSweetGlowSr = sweetGo.AddComponent<SpriteRenderer>();
            _chainSweetGlowSr.sprite = (assetLibrary != null && assetLibrary.vfxSanctuaryRadialGlow != null)
                ? assetLibrary.vfxSanctuaryRadialGlow
                : Map1BTelegraphVfx.GetSoftDiscSprite();
            _chainSweetGlowSr.sharedMaterial = Map1BTelegraphVfx.SoftAdditiveMat;
            _chainSweetGlowSr.sortingLayerName = "AtmosphereFX";
            _chainSweetGlowSr.sortingOrder = 19;
            _chainSweetGlowSr.color = Color.clear;

            SetStandaloneSwordStage(visible: true, stageIndex: 1, liftHeightUnits: 0.02f, trembleX: 0f);
            UpdateRitualHudForCurrentStage();
        }

        private void BeginPullStage2_TimingTapBar()
        {
            _pullSubStage = PullSubStage.Stage2_TimingTapBar;
            _stage2TapsDone = 0;
            _stage2Cursor01 = 0.08f;
            _stage2CursorDir = 1f;
            _stage2BarShakeTimer = 0f;
            _stage2MissFlashTimer = 0f;
            _pullWaitKeyRelease = IsPullKeyCurrentlyHeld();
            CleanupRitualWorldObjects();

            _ritualWorldRoot = new GameObject("Map1B_DiegeticRitualWorldRoot");
            _ritualWorldRoot.transform.SetParent(transform, false);

            // Clean grounded antique-gold/dark-brown horizontal timing-tap gauge cleanly below Aren & lifting sword
            _timingBarBasePos = GetAltarBaseWorldPosition() + new Vector3(0f, -1.06f, 0f);
            _timingBarRoot = new GameObject("Ritual_Stage2_TimingBar");
            _timingBarRoot.transform.SetParent(_ritualWorldRoot.transform, false);
            _timingBarRoot.transform.position = _timingBarBasePos;

            Material unlit = Map1BTelegraphVfx.UnlitMat;
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;

            // 1. Dark-bronze matte recessed track frame
            Sprite frameSp = Map1BTelegraphVfx.GetTimingBarFrameSprite();
            GameObject frameGo = new GameObject("TimingBarFrame");
            frameGo.transform.SetParent(_timingBarRoot.transform, false);
            float frameNatW = frameSp != null ? (frameSp.rect.width / Mathf.Max(1f, frameSp.pixelsPerUnit)) : 3.44f;
            float frameNatH = frameSp != null ? (frameSp.rect.height / Mathf.Max(1f, frameSp.pixelsPerUnit)) : 0.44f;
            frameGo.transform.localScale = new Vector3(Stage2BarWidth / Mathf.Max(0.1f, frameNatW), Stage2BarHeight / Mathf.Max(0.1f, frameNatH), 1f);
            _timingBarFrameSr = frameGo.AddComponent<SpriteRenderer>();
            _timingBarFrameSr.sprite = frameSp;
            _timingBarFrameSr.sharedMaterial = unlit;
            _timingBarFrameSr.sortingLayerName = "AtmosphereFX";
            _timingBarFrameSr.sortingOrder = 22;
            _timingBarFrameSr.color = Color.white;

            // 2. Glowing cyan-gold sweet-spot zone inside the recessed bar
            GameObject sweetGo = new GameObject("TimingBarSweetSpot");
            sweetGo.transform.SetParent(_timingBarRoot.transform, false);
            _timingBarSweetSr = sweetGo.AddComponent<SpriteRenderer>();
            _timingBarSweetSr.sprite = Map1BTelegraphVfx.GetTimingBarFillSprite();
            _timingBarSweetSr.sharedMaterial = additive;
            _timingBarSweetSr.sortingLayerName = "AtmosphereFX";
            _timingBarSweetSr.sortingOrder = 23;
            _timingBarSweetSr.color = new Color(Map1BTelegraphVfx.CeladonJade.r, Map1BTelegraphVfx.CeladonJade.g, Map1BTelegraphVfx.CeladonJade.b, 0.72f);

            // 3. Sharp moving diamond cursor marker gliding smoothly left <-> right
            Sprite cursorSp = Map1BTelegraphVfx.GetTimingDiamondCursorSprite();
            GameObject curGo = new GameObject("TimingBarDiamondCursor");
            curGo.transform.SetParent(_timingBarRoot.transform, false);
            curGo.transform.localScale = new Vector3(0.86f, 0.86f, 1f);
            _timingBarCursorSr = curGo.AddComponent<SpriteRenderer>();
            _timingBarCursorSr.sprite = cursorSp;
            _timingBarCursorSr.sharedMaterial = unlit;
            _timingBarCursorSr.sortingLayerName = "AtmosphereFX";
            _timingBarCursorSr.sortingOrder = 25;
            _timingBarCursorSr.color = Color.white;

            // 4. Compact 3-pip tap indicators below the gauge (1/3 -> 2/3 -> 3/3)
            _timingPipSrs.Clear();
            int totalTaps = Mathf.Max(2, stage2RequiredTaps);
            float pipSpacing = 0.42f;
            float pipStartX = -((totalTaps - 1) * pipSpacing) * 0.5f;
            for (int i = 0; i < totalTaps; i++)
            {
                GameObject pGo = new GameObject($"TimingBarPip_{i}");
                pGo.transform.SetParent(_timingBarRoot.transform, false);
                pGo.transform.localPosition = new Vector3(pipStartX + i * pipSpacing, -0.36f, 0f);
                pGo.transform.localScale = new Vector3(0.36f, 0.36f, 1f);
                SpriteRenderer pSr = pGo.AddComponent<SpriteRenderer>();
                pSr.sprite = cursorSp;
                pSr.sharedMaterial = unlit;
                pSr.sortingLayerName = "AtmosphereFX";
                pSr.sortingOrder = 24;
                pSr.color = new Color(0.36f, 0.32f, 0.28f, 0.85f);
                _timingPipSrs.Add(pSr);
            }

            ConfigureStage2SweetSpotForTap(0);
            if (_hud != null) _hud.SetVoidSurgeAlert(false);

            ApplyPurificationVisualBlend(0.14f);
            if (altarPointLight != null)
            {
                altarPointLight.color = new Color(0.46f, 0.82f, 0.74f, 1f);
                altarPointLight.intensity = 0.14f;
                altarPointLight.pointLightOuterRadius = 3.0f;
            }
            SetStandaloneSwordStage(visible: true, stageIndex: 1, liftHeightUnits: 0.20f, trembleX: 0f);
            UpdateRitualHudForCurrentStage();
        }

        private void ConfigureStage2SweetSpotForTap(int tapIdx)
        {
            float width = GetStage2SweetWidth(tapIdx);
            float minC = 0.22f + width * 0.5f;
            float maxC = 0.78f - width * 0.5f;
            if (tapIdx == 0) _stage2SweetCenter01 = 0.52f;
            else if (tapIdx == 1) _stage2SweetCenter01 = 0.64f;
            else if (tapIdx == 2) _stage2SweetCenter01 = 0.36f;
            else _stage2SweetCenter01 = UnityEngine.Random.Range(minC, maxC);
            _stage2SweetCenter01 = Mathf.Clamp(_stage2SweetCenter01, minC, maxC);

            if (_timingBarSweetSr != null && _timingBarSweetSr.sprite != null)
            {
                float nativeW = _timingBarSweetSr.sprite.rect.width / Mathf.Max(1f, _timingBarSweetSr.sprite.pixelsPerUnit);
                float nativeH = _timingBarSweetSr.sprite.rect.height / Mathf.Max(1f, _timingBarSweetSr.sprite.pixelsPerUnit);
                float worldW = Stage2InnerSpan * width;
                float worldH = Stage2BarHeight * 0.56f;
                _timingBarSweetSr.transform.localPosition = new Vector3((_stage2SweetCenter01 - 0.5f) * Stage2InnerSpan, 0f, 0f);
                _timingBarSweetSr.transform.localScale = new Vector3(worldW / Mathf.Max(0.05f, nativeW), worldH / Mathf.Max(0.05f, nativeH), 1f);
            }
        }

        private float GetStage2CursorSpeed(int tapIdx)
        {
            if (stage2CursorSpeeds == null || stage2CursorSpeeds.Length == 0) return 1.35f;
            return Mathf.Clamp(stage2CursorSpeeds[Mathf.Clamp(tapIdx, 0, stage2CursorSpeeds.Length - 1)], 0.5f, 3.2f);
        }

        private float GetStage2SweetWidth(int tapIdx)
        {
            if (stage2SweetSpotWidths == null || stage2SweetSpotWidths.Length == 0) return 0.20f;
            return Mathf.Clamp(stage2SweetSpotWidths[Mathf.Clamp(tapIdx, 0, stage2SweetSpotWidths.Length - 1)], 0.08f, 0.42f);
        }

        private void BeginPullStage3_AlignThreeSeals()
        {
            _pullSubStage = PullSubStage.Stage3_AlignThreeSeals;
            _sealsLocked = 0;
            _sealSparkAngleDeg = 0f;
            _sealGateRedFlashTimer = 0f;
            _pullWaitKeyRelease = IsPullKeyCurrentlyHeld();
            CleanupRitualWorldObjects();

            ArenPlayerController player = ResolvePlayer();
            if (player != null) player.transform.position = _pullArenBasePos;

            _ritualWorldRoot = new GameObject("Map1B_DiegeticRitualWorldRoot");
            _ritualWorldRoot.transform.SetParent(transform, false);

            Vector3 orbitCenter = GetAltarBaseWorldPosition() + new Vector3(0f, 1.32f, 0f);
            const float orbitR = 1.56f;
            _sealOrbitRingSr = CreateWorldRing("Ritual_SealOrbitTrack", orbitCenter,
                Map1BTelegraphVfx.GetRitualTargetRingSprite(assetLibrary),
                new Color(Map1BTelegraphVfx.AntiqueGold.r, Map1BTelegraphVfx.AntiqueGold.g, Map1BTelegraphVfx.AntiqueGold.b, 0.72f),
                radius: orbitR, sortingOrder: 20, ovalSquashY: 0.84f, useAdditive: true);

            Sprite gateSp = Map1BTelegraphVfx.GetGlyphGateSprite();
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;
            for (int i = 0; i < 3; i++)
            {
                _sealGateAnglesDeg[i] = 90f + i * 120f;
                GameObject gGo = new GameObject($"Ritual_GlyphGate_{i}");
                gGo.transform.SetParent(_ritualWorldRoot.transform, false);
                gGo.transform.localScale = new Vector3(0.68f, 0.68f, 1f);
                SpriteRenderer gSr = gGo.AddComponent<SpriteRenderer>();
                gSr.sprite = gateSp;
                gSr.sharedMaterial = additive;
                gSr.sortingLayerName = "AtmosphereFX";
                gSr.sortingOrder = 21;
                gSr.color = Color.white;
                _sealGateSrs[i] = gSr;
            }

            // Luminous orbiting starlight comet head + fading additive ribbon trail!
            GameObject sparkGo = new GameObject("Ritual_OrbitComet");
            sparkGo.transform.SetParent(_ritualWorldRoot.transform, false);
            sparkGo.transform.localScale = new Vector3(0.76f, 0.76f, 1f);
            _sealSparkSr = sparkGo.AddComponent<SpriteRenderer>();
            _sealSparkSr.sprite = (assetLibrary != null && assetLibrary.vfxSoftSparkDiamond != null)
                ? assetLibrary.vfxSoftSparkDiamond
                : ((assetLibrary != null && assetLibrary.vfxMoteStar != null) ? assetLibrary.vfxMoteStar : Map1BTelegraphVfx.GetSparkSprite());
            _sealSparkSr.sharedMaterial = additive;
            _sealSparkSr.sortingLayerName = "AtmosphereFX";
            _sealSparkSr.sortingOrder = 23;
            _sealSparkSr.color = Map1BTelegraphVfx.CreamStarlight;

            GameObject trailGo = new GameObject("Ritual_OrbitCometTrail");
            trailGo.transform.SetParent(_ritualWorldRoot.transform, false);
            _sealCometTrailLr = trailGo.AddComponent<LineRenderer>();
            _sealCometTrailLr.useWorldSpace = true;
            _sealCometTrailLr.positionCount = _sealCometPts.Length;
            _sealCometTrailLr.startWidth = 0.16f;
            _sealCometTrailLr.endWidth = 0.01f;
            _sealCometTrailLr.numCapVertices = 3;
            _sealCometTrailLr.sharedMaterial = additive;
            _sealCometTrailLr.sortingLayerName = "AtmosphereFX";
            _sealCometTrailLr.sortingOrder = 22;
            _sealCometTrailLr.startColor = new Color(Map1BTelegraphVfx.CreamStarlight.r, Map1BTelegraphVfx.CreamStarlight.g, Map1BTelegraphVfx.CreamStarlight.b, 0.78f);
            _sealCometTrailLr.endColor = new Color(Map1BTelegraphVfx.AntiqueGold.r, Map1BTelegraphVfx.AntiqueGold.g, Map1BTelegraphVfx.AntiqueGold.b, 0.0f);

            if (_hud != null) _hud.SetVoidSurgeAlert(false);
            ApplyPurificationVisualBlend(0.28f);
            if (altarPointLight != null)
            {
                altarPointLight.color = new Color(0.60f, 0.88f, 0.74f, 1f);
                altarPointLight.intensity = 0.20f;
                altarPointLight.pointLightOuterRadius = 3.4f;
            }
            UpdateRitualHudForCurrentStage();
        }

        private void UpdateSwordPullRitual(float dt)
        {
            if (_pullInputCooldown > 0f) _pullInputCooldown -= dt;
            if (_pullWaitKeyRelease && !IsPullKeyCurrentlyHeld()) _pullWaitKeyRelease = false;

            switch (_pullSubStage)
            {
                case PullSubStage.Stage1_BreakChains:
                    UpdatePullStage1_BreakChains(dt);
                    break;
                case PullSubStage.Stage2_TimingTapBar:
                    UpdatePullStage2_TimingTapBar(dt);
                    break;
                case PullSubStage.Stage3_AlignThreeSeals:
                    UpdatePullStage3_AlignThreeSeals(dt);
                    break;
            }
        }

        private void UpdatePullStage1_BreakChains(float dt)
        {
            int idx = Mathf.Clamp(_chainsBroken, 0, Mathf.Max(0, chainPulseSpeeds.Length - 1));
            float speed = (chainPulseSpeeds != null && chainPulseSpeeds.Length > 0) ? chainPulseSpeeds[idx] : 0.95f;

            _chainPulseNorm = (_chainPulseNorm + dt * speed) % 1f;
            float pulseRadius = Mathf.Lerp(2.55f, 0.65f, _chainPulseNorm);
            const float targetRadius = 1.35f;
            float hitBand = Mathf.Lerp(0.32f, 0.24f, _chainsBroken / 4f);
            bool inZone = Mathf.Abs(pulseRadius - targetRadius) <= hitBand;

            float proximity = Mathf.Clamp01(1f - Mathf.Abs(pulseRadius - targetRadius) / 0.70f);
            for (int c = _chainsBroken; c < _activeChains.Count; c++)
            {
                if (_activeChains[c] != null)
                    _activeChains[c].SetTensionLevel(c == _chainsBroken ? proximity : proximity * 0.35f);
            }

            if (_chainTargetRingSr != null)
            {
                _chainTargetRingSr.transform.Rotate(0f, 0f, 28f * dt);
                _chainTargetRingSr.color = inZone
                    ? new Color(Map1BTelegraphVfx.CreamStarlight.r, Map1BTelegraphVfx.CreamStarlight.g, Map1BTelegraphVfx.CreamStarlight.b, 0.96f)
                    : new Color(Map1BTelegraphVfx.AntiqueGold.r, Map1BTelegraphVfx.AntiqueGold.g, Map1BTelegraphVfx.AntiqueGold.b, 0.78f);
            }
            if (_chainPulseRingSr != null)
            {
                SetWorldRingRadius(_chainPulseRingSr, pulseRadius, 0.88f);
                _chainPulseRingSr.transform.Rotate(0f, 0f, -45f * dt);
                _chainPulseRingSr.color = inZone
                    ? new Color(Map1BTelegraphVfx.AntiqueGold.r, Map1BTelegraphVfx.AntiqueGold.g, Map1BTelegraphVfx.AntiqueGold.b, 0.96f)
                    : new Color(Map1BTelegraphVfx.CeladonJade.r, Map1BTelegraphVfx.CeladonJade.g, Map1BTelegraphVfx.CeladonJade.b, 0.78f);
            }
            if (_chainSweetGlowSr != null)
            {
                // Keep Nấc 1 center aura restrained (0.0–0.16) so all 4 dark-iron chains & sword read cleanly!
                float sweetA = inZone ? (0.14f + 0.02f * Mathf.Sin(Time.unscaledTime * 18f)) : proximity * 0.07f;
                _chainSweetGlowSr.color = new Color(Map1BTelegraphVfx.AntiqueGold.r, Map1BTelegraphVfx.AntiqueGold.g, Map1BTelegraphVfx.AntiqueGold.b, sweetA);
            }

            if (!_pullWaitKeyRelease && _pullInputCooldown <= 0f && WasPullKeyPressedThisFrame())
            {
                _pullInputCooldown = 0.22f;
                if (inZone)
                {
                    if (_chainsBroken < _activeChains.Count && _activeChains[_chainsBroken] != null)
                    {
                        _activeChains[_chainsBroken].ShatterAndDestroy();
                    }
                    _chainsBroken++;
                    _chainPulseNorm = 0f;

                    float pitch = 0.90f + _chainsBroken * 0.14f;
                    PlaySfx(_sfxResonanceChime, 0.94f, pitch, pitch + 0.02f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.11f, 0.15f);

                    // Subtle micro camera zoom punch per broken chain!
                    if (_camFollow != null)
                    {
                        _camFollow.UpdateCinematicOverride(
                            GetAltarBaseWorldPosition() + new Vector3(0f, 0.74f, 0f),
                            Mathf.Clamp(ritualCameraZoomIn - _chainsBroken * 0.018f, 0.74f, 0.90f),
                            panSpeed: 5.5f);
                    }

                    SetStandaloneSwordStage(visible: true, stageIndex: 1, liftHeightUnits: _chainsBroken * 0.05f, trembleX: 0f);
                    ApplyPurificationVisualBlend(_chainsBroken * 0.05f);

                    if (_hud != null)
                        _hud.ShowRitualFeedback($"Vỡ Xích {_chainsBroken}/4 — Phong ấn đang nứt toác!", positive: true);

                    if (_chainsBroken >= 4)
                    {
                        BeginPullStage2_TimingTapBar();
                        return;
                    }
                    UpdateRitualHudForCurrentStage();
                }
                else
                {
                    if (_chainsBroken < _activeChains.Count && _activeChains[_chainsBroken] != null)
                        _activeChains[_chainsBroken].TriggerMissFlash();
                    PlaySfx(_sfxMissClank, 0.80f, 0.88f, 1.02f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.right, 0.06f, 0.10f);
                    if (_hud != null)
                        _hud.ShowRitualFeedback("Lệch nhịp! Chờ vòng sáng khớp khít vào vòng vàng!", positive: false);
                }
            }
        }

        private void UpdatePullStage2_TimingTapBar(float dt)
        {
            int totalTaps = Mathf.Max(2, stage2RequiredTaps);
            float speed = GetStage2CursorSpeed(_stage2TapsDone);
            float sweetWidth = GetStage2SweetWidth(_stage2TapsDone);
            float halfSweet = sweetWidth * 0.5f;

            // Smooth left <-> right ping-pong sweep
            _stage2Cursor01 += _stage2CursorDir * speed * dt;
            if (_stage2Cursor01 >= 1f)
            {
                _stage2Cursor01 = 1f;
                _stage2CursorDir = -1f;
            }
            else if (_stage2Cursor01 <= 0f)
            {
                _stage2Cursor01 = 0f;
                _stage2CursorDir = 1f;
            }

            bool inSweetSpot = Mathf.Abs(_stage2Cursor01 - _stage2SweetCenter01) <= halfSweet;

            // Update horizontal gauge shake & miss flash
            if (_stage2BarShakeTimer > 0f) _stage2BarShakeTimer = Mathf.Max(0f, _stage2BarShakeTimer - dt);
            if (_stage2MissFlashTimer > 0f) _stage2MissFlashTimer = Mathf.Max(0f, _stage2MissFlashTimer - dt);

            if (_timingBarRoot != null)
            {
                float shakeX = _stage2BarShakeTimer > 0f
                    ? Mathf.Sin(Time.unscaledTime * 68f) * 0.11f * (_stage2BarShakeTimer / 0.28f)
                    : 0f;
                _timingBarRoot.transform.position = _timingBarBasePos + new Vector3(shakeX, 0f, 0f);
            }
            if (_timingBarFrameSr != null)
            {
                _timingBarFrameSr.color = _stage2MissFlashTimer > 0f
                    ? new Color(1.0f, 0.52f, 0.52f, 1f)
                    : Color.white;
            }
            if (_timingBarSweetSr != null)
            {
                if (_stage2MissFlashTimer > 0f)
                {
                    _timingBarSweetSr.color = new Color(Map1BTelegraphVfx.PaleRoseEdge.r, Map1BTelegraphVfx.PaleRoseEdge.g, Map1BTelegraphVfx.PaleRoseEdge.b, 0.65f);
                }
                else
                {
                    Color sc = inSweetSpot
                        ? Color.Lerp(Map1BTelegraphVfx.AntiqueGold, Map1BTelegraphVfx.CreamStarlight, 0.52f)
                        : Color.Lerp(Map1BTelegraphVfx.CeladonJade, Map1BTelegraphVfx.AntiqueGold, 0.35f);
                    sc.a = inSweetSpot ? 0.88f : 0.62f;
                    _timingBarSweetSr.color = sc;
                }
            }
            if (_timingBarCursorSr != null)
            {
                float localX = (_stage2Cursor01 - 0.5f) * Stage2InnerSpan;
                _timingBarCursorSr.transform.localPosition = new Vector3(localX, 0f, 0f);
                float cScale = inSweetSpot ? 0.98f : 0.84f;
                _timingBarCursorSr.transform.localScale = new Vector3(cScale, cScale, 1f);
                _timingBarCursorSr.color = _stage2MissFlashTimer > 0f
                    ? new Color(1.0f, 0.44f, 0.48f, 1f)
                    : (inSweetSpot ? new Color(1f, 0.98f, 0.82f, 1f) : Color.white);
            }

            // Refresh 3 pip indicators
            for (int i = 0; i < _timingPipSrs.Count; i++)
            {
                SpriteRenderer pSr = _timingPipSrs[i];
                if (pSr == null) continue;
                if (i < _stage2TapsDone)
                {
                    pSr.color = Map1BTelegraphVfx.CeladonJade;
                    pSr.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
                }
                else if (i == _stage2TapsDone)
                {
                    pSr.color = inSweetSpot ? Map1BTelegraphVfx.CreamStarlight : Map1BTelegraphVfx.AntiqueGold;
                    pSr.transform.localScale = new Vector3(0.38f, 0.38f, 1f);
                }
                else
                {
                    pSr.color = new Color(0.36f, 0.32f, 0.28f, 0.78f);
                    pSr.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
                }
            }

            if (!_pullWaitKeyRelease && _pullInputCooldown <= 0f && WasPullKeyPressedThisFrame())
            {
                _pullInputCooldown = Mathf.Max(0.14f, stage2MissCooldown);
                Vector3 swordWorldPos = GetSwordHiltWorldPosition();
                Vector3 cursorWorldPos = _timingBarCursorSr != null ? _timingBarCursorSr.transform.position : _timingBarBasePos;

                if (inSweetSpot)
                {
                    _stage2TapsDone++;
                    float lift = 0.20f + (_stage2TapsDone / (float)totalTaps) * 0.44f;
                    SetStandaloneSwordStage(visible: true, stageIndex: 1, liftHeightUnits: lift, trembleX: 0f);
                    ApplyPurificationVisualBlend(0.14f + (_stage2TapsDone / (float)totalTaps) * 0.14f);

                    float pitch = 0.96f + _stage2TapsDone * 0.14f;
                    PlaySfx(_sfxResonanceChime, 0.95f, pitch, pitch + 0.03f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.10f + _stage2TapsDone * 0.02f, 0.15f);

                    Map1BTelegraphVfx.SpawnStarBurstParticles(
                        swordWorldPos, Map1BTelegraphVfx.AntiqueGold, Map1BTelegraphVfx.CeladonJade,
                        12, 1.3f, 3.4f, 0.48f, 0.16f, 0.30f, assetLibrary);
                    Map1BTelegraphVfx.SpawnSoftSparkBurst(
                        cursorWorldPos, Map1BTelegraphVfx.CreamStarlight, Map1BTelegraphVfx.AntiqueGold,
                        8, 0.9f, 2.5f, 0.36f, 0.14f, 0.24f, assetLibrary);

                    if (_hud != null)
                        _hud.ShowRitualFeedback($"Chuẩn nhịp {_stage2TapsDone}/{totalTaps} — Cổ Kiếm nhích lên khỏi bệ!", positive: true);

                    if (_stage2TapsDone >= totalTaps)
                    {
                        BeginPullStage3_AlignThreeSeals();
                        return;
                    }

                    // Advance to next tap: slightly faster cursor & narrower sweet-spot on opposite side
                    ConfigureStage2SweetSpotForTap(_stage2TapsDone);
                    _stage2CursorDir = -_stage2CursorDir;
                    UpdateRitualHudForCurrentStage();
                }
                else
                {
                    // Brief dull clank + subtle red bar shake, slipping cursor slightly within current tap ONLY (NEVER resets progress!)
                    _stage2BarShakeTimer = 0.28f;
                    _stage2MissFlashTimer = 0.28f;
                    float slipDir = _stage2Cursor01 >= _stage2SweetCenter01 ? 1f : -1f;
                    _stage2Cursor01 = Mathf.Clamp01(_stage2Cursor01 + slipDir * 0.14f);
                    _stage2CursorDir = -slipDir;

                    PlaySfx(_sfxMissClank, 0.84f, 0.84f, 0.94f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.right, 0.06f, 0.10f);
                    if (_hud != null)
                        _hud.ShowRitualFeedback("Lệch nhịp! Chờ con trỏ vào vùng sáng rồi nhấn Space!", positive: false);
                }
            }
        }

        private void UpdatePullStage3_AlignThreeSeals(float dt)
        {
            int idx = Mathf.Clamp(_sealsLocked, 0, Mathf.Max(0, sealOrbitSpeedsDeg.Length - 1));
            float speedDeg = (sealOrbitSpeedsDeg != null && sealOrbitSpeedsDeg.Length > 0) ? sealOrbitSpeedsDeg[idx] : 185f;

            _sealSparkAngleDeg = (_sealSparkAngleDeg + dt * speedDeg) % 360f;
            if (_sealGateRedFlashTimer > 0f) _sealGateRedFlashTimer -= dt;

            Vector3 orbitCenter = GetAltarBaseWorldPosition() + new Vector3(0f, 1.32f, 0f);
            const float orbitR = 1.56f;

            for (int i = 0; i < 3; i++)
            {
                if (i >= _sealsLocked)
                    _sealGateAnglesDeg[i] = (_sealGateAnglesDeg[i] - dt * 16f + 360f) % 360f;

                if (_sealGateSrs[i] != null)
                {
                    float rad = _sealGateAnglesDeg[i] * Mathf.Deg2Rad;
                    _sealGateSrs[i].transform.position = orbitCenter + new Vector3(Mathf.Cos(rad) * orbitR, Mathf.Sin(rad) * orbitR * 0.84f, 0f);
                    if (i < _sealsLocked)
                    {
                        _sealGateSrs[i].color = new Color(0.48f, 1.0f, 0.84f, 1.0f);
                        _sealGateSrs[i].transform.localScale = new Vector3(0.76f, 0.76f, 1f);
                    }
                    else if (i == _sealsLocked)
                    {
                        bool alignedNow = Mathf.Abs(Mathf.DeltaAngle(_sealSparkAngleDeg, _sealGateAnglesDeg[i])) <= sealHitWindowDeg;
                        if (_sealGateRedFlashTimer > 0f)
                            _sealGateSrs[i].color = new Color(1.0f, 0.26f, 0.32f, 1.0f);
                        else
                            _sealGateSrs[i].color = alignedNow
                                ? new Color(1.0f, 1.0f, 0.90f, 1.0f)
                                : Color.white;
                        float sc = alignedNow ? 0.88f : 0.74f;
                        _sealGateSrs[i].transform.localScale = new Vector3(sc, sc, 1f);
                    }
                    else
                    {
                        _sealGateSrs[i].color = new Color(0.78f, 0.72f, 0.62f, 0.68f);
                        _sealGateSrs[i].transform.localScale = new Vector3(0.58f, 0.58f, 1f);
                    }
                }
            }

            if (_sealOrbitRingSr != null)
            {
                _sealOrbitRingSr.transform.Rotate(0f, 0f, 18f * dt);
            }
            if (_sealSparkSr != null)
            {
                float sRad = _sealSparkAngleDeg * Mathf.Deg2Rad;
                _sealSparkSr.transform.position = orbitCenter + new Vector3(Mathf.Cos(sRad) * orbitR, Mathf.Sin(sRad) * orbitR * 0.84f, 0f);
                _sealSparkSr.transform.Rotate(0f, 0f, 220f * dt);
            }
            if (_sealCometTrailLr != null)
            {
                for (int k = 0; k < _sealCometPts.Length; k++)
                {
                    float aRad = (_sealSparkAngleDeg - k * 4.8f) * Mathf.Deg2Rad;
                    _sealCometPts[k] = orbitCenter + new Vector3(Mathf.Cos(aRad) * orbitR, Mathf.Sin(aRad) * orbitR * 0.84f, 0f);
                }
                _sealCometTrailLr.SetPositions(_sealCometPts);
            }

            if (!_pullWaitKeyRelease && _pullInputCooldown <= 0f && WasPullKeyPressedThisFrame())
            {
                _pullInputCooldown = 0.22f;
                float targetAng = _sealGateAnglesDeg[Mathf.Clamp(_sealsLocked, 0, 2)];
                float effectiveWindow = Mathf.Max(19f, sealHitWindowDeg - _sealsLocked * 1.5f);
                bool hit = Mathf.Abs(Mathf.DeltaAngle(_sealSparkAngleDeg, targetAng)) <= effectiveWindow;

                if (hit)
                {
                    Vector3 gatePos = _sealGateSrs[_sealsLocked] != null ? _sealGateSrs[_sealsLocked].transform.position : orbitCenter;
                    Map1BTelegraphVfx.SpawnStarBurstParticles(
                        gatePos, Map1BTelegraphVfx.PurifyGold, Map1BTelegraphVfx.PurifyEmerald,
                        16, 1.8f, 4.4f, 0.55f, 0.20f, 0.36f, assetLibrary);

                    _sealsLocked++;
                    float pitch = 1.05f + _sealsLocked * 0.16f;
                    PlaySfx(_sfxResonanceChime, 0.96f, pitch, pitch + 0.02f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.12f + _sealsLocked * 0.03f, 0.18f);

                    SetStandaloneSwordStage(visible: true, stageIndex: _sealsLocked >= 3 ? 2 : 1,
                        liftHeightUnits: 0.64f + _sealsLocked * 0.09f, trembleX: 0f);

                    if (_hud != null)
                        _hud.ShowRitualFeedback($"Khóa Thánh Ấn {_sealsLocked}/3 — Cổ Kiếm cộng hưởng!", positive: true);

                    if (_sealsLocked >= 3)
                    {
                        if (_climaxRoutine != null) StopCoroutine(_climaxRoutine);
                        _climaxRoutine = StartCoroutine(ClimaxHitstopAndLaunchCutsceneRoutine());
                        return;
                    }
                    UpdateRitualHudForCurrentStage();
                }
                else
                {
                    _sealGateRedFlashTimer = 0.30f;
                    _sealSparkAngleDeg = (targetAng - 140f + 360f) % 360f;
                    PlaySfx(_sfxMissClank, 0.82f, 0.88f, 0.98f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.left, 0.06f, 0.10f);
                    if (_hud != null)
                        _hud.ShowRitualFeedback("Trượt Thánh Ấn — Căn chuẩn tia sáng lướt qua!", positive: false);
                }
            }
        }

        private IEnumerator ClimaxHitstopAndLaunchCutsceneRoutine()
        {
            _isPlayingClimaxHitstop = true;
            CleanupRitualWorldObjects();
            if (_hud != null) _hud.HideAllPanelsImmediate();

            // Keep sword seated cleanly inside pedestal slot (non-emissive) until Cutscene #1 lifts it free at SwordLiftStart!
            SetStandaloneSwordStage(visible: true, stageIndex: 1, liftHeightUnits: 0.08f, trembleX: 0f);
            PlaySfx(_sfxPurifyWave, 1.0f, 1.0f, 1.04f);
            Map1BTelegraphVfx.SpawnPurifyClimaxWave(GetAltarBaseWorldPosition() + new Vector3(0f, 0.45f, 0f), assetLibrary, 18.0f);
            if (CombatFeelManager.Instance != null)
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.22f, 0.30f);

            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(Mathf.Clamp(climaxHitstopSeconds, 0.08f, 0.18f));
            Time.timeScale = 1f;

            _isPlayingClimaxHitstop = false;
            _climaxRoutine = null;
            BeginExistingSwordCutscene();
        }

        private void UpdateRitualHudForCurrentStage()
        {
            if (_hud == null) return;
            switch (_pullSubStage)
            {
                case PullSubStage.Stage1_BreakChains:
                    _hud.UpdateRitualHud(0, "NẤC 1/3 · PHÁ 4 XÍCH SƯƠNG", $"Xích: {_chainsBroken}/4",
                        "Nhấn Space, E hoặc Chuột trái đúng lúc vòng sáng khớp khít vòng vàng!");
                    break;
                case PullSubStage.Stage2_TimingTapBar:
                    _hud.UpdateRitualHud(1, "NẤC 2/3 · CANH NHỊP RÚT KIẾM", $"Nhịp: {_stage2TapsDone}/{Mathf.Max(2, stage2RequiredTaps)}",
                        "Nhấn Space đúng lúc con trỏ đi vào vùng sáng!");
                    break;
                case PullSubStage.Stage3_AlignThreeSeals:
                    _hud.UpdateRitualHud(2, "NẤC 3/3 · HÀI HÒA BA THÁNH ẤN", $"Thánh Ấn: {_sealsLocked}/3",
                        "Nhấn Space, E hoặc Chuột trái khi tia sáng quét đúng qua Thánh Ấn vàng!");
                    break;
            }
        }

        private void CleanupRitualWorldObjects()
        {
            for (int i = 0; i < _activeChains.Count; i++)
            {
                if (_activeChains[i] != null) Destroy(_activeChains[i].gameObject);
            }
            _activeChains.Clear();
            _timingPipSrs.Clear();
            _timingBarRoot = null;
            _timingBarFrameSr = null;
            _timingBarSweetSr = null;
            _timingBarCursorSr = null;
            _chainTargetRingSr = null;
            _chainPulseRingSr = null;
            _chainSweetGlowSr = null;
            _sealOrbitRingSr = null;
            _sealSparkSr = null;
            _sealCometTrailLr = null;
            for (int i = 0; i < _sealGateSrs.Length; i++) _sealGateSrs[i] = null;
            if (_ritualWorldRoot != null)
            {
                Destroy(_ritualWorldRoot);
                _ritualWorldRoot = null;
            }
        }

        private Vector3[] ResolveFourMonolithAnchors()
        {
            return new[]
            {
                FindObjectPosOrFallback("Shrine_Tablet_Inscribed_Left", new Vector3(6.25f, 3.99f, 0f)) + new Vector3(0f, 1.15f, 0f),
                FindObjectPosOrFallback("Shrine_Runestone_S_Left", new Vector3(5.15f, 3.08f, 0f)) + new Vector3(0f, 1.10f, 0f),
                FindObjectPosOrFallback("Shrine_Runestone_Tall_Right", new Vector3(10.65f, 4.03f, 0f)) + new Vector3(0f, 1.25f, 0f),
                FindObjectPosOrFallback("Shrine_Runestone_P_Right", new Vector3(11.55f, 3.02f, 0f)) + new Vector3(0f, 1.10f, 0f)
            };
        }

        private static Vector3 FindObjectPosOrFallback(string objName, Vector3 fallback)
        {
            GameObject go = GameObject.Find(objName);
            return go != null ? go.transform.position : fallback;
        }

        private SpriteRenderer CreateWorldRing(string nm, Vector3 worldPos, Sprite sp, Color color, float radius, int sortingOrder, float ovalSquashY, bool useAdditive = false)
        {
            GameObject go = new GameObject(nm);
            go.transform.SetParent(_ritualWorldRoot.transform, false);
            go.transform.position = worldPos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = useAdditive ? Map1BTelegraphVfx.SoftAdditiveMat : Map1BTelegraphVfx.UnlitMat;
            sr.sortingLayerName = "AtmosphereFX";
            sr.sortingOrder = sortingOrder;
            sr.color = color;
            SetWorldRingRadius(sr, radius, ovalSquashY);
            return sr;
        }

        private static void SetWorldRingRadius(SpriteRenderer sr, float radius, float ovalSquashY = 0.86f)
        {
            if (sr == null || sr.sprite == null) return;
            float nativeDiam = sr.sprite.rect.width / Mathf.Max(1f, sr.sprite.pixelsPerUnit);
            float s = (radius * 2f) / Mathf.Max(0.1f, nativeDiam);
            sr.transform.localScale = new Vector3(s, s * ovalSquashY, 1f);
        }

        private static bool IsPullKeyCurrentlyHeld()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.isPressed || kb.eKey.isPressed || kb.fKey.isPressed || kb.jKey.isPressed))
                return true;
            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
                return true;
            if (Gamepad.current != null && (Gamepad.current.buttonSouth.isPressed || Gamepad.current.buttonWest.isPressed || Gamepad.current.buttonEast.isPressed))
                return true;
            return false;
        }

        private static bool WasPullKeyPressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame))
                return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                return true;
            if (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.buttonWest.wasPressedThisFrame || Gamepad.current.buttonEast.wasPressedThisFrame))
                return true;
            return false;
        }

        // =========================================================================
        // Stage 4: Existing Teammate Cutscene + Purification Full HP Heal Reward
        // =========================================================================

        private void BeginExistingSwordCutscene()
        {
            SetStage(Map1BTrialStage.Cutscene);
            Map1BTelegraphVfx.CancelAllActive();
            DisableLegacyWhiteBarObjects();
            if (_hud != null) _hud.HideAllPanelsImmediate();

            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                player.ExternalMovementAndRollLocked = false;
                player.ExternalAttackLocked = true;
                player.GrantInvulnerability(25f);
            }

            if (swordAltar != null)
            {
                Sprite emptyRuined = (assetLibrary != null && assetLibrary.swordPedestalRuined != null)
                    ? assetLibrary.swordPedestalRuined
                    : swordAltar.pedestalEmptySprite;
                Sprite cleanSword = (assetLibrary != null && assetLibrary.swordPurifiedGleam != null)
                    ? assetLibrary.swordPurifiedGleam
                    : null;

                if (_sanctuaryRadialGlowSr != null) _sanctuaryRadialGlowSr.color = Color.clear;

                swordAltar.InvokeLegacyCutsceneForTrial(
                    player,
                    pedestalAfterExtractSprite: emptyRuined,
                    onSwordExtracted: HandleCutsceneSwordExtractedClimax,
                    onSwordUnlockedExternal: HandleCutsceneSwordUnlocked,
                    onCutsceneFinishedExternal: HandleCutsceneCompleted,
                    skipGraceSeconds: Mathf.Clamp(cutsceneEntryInputGrace, 0.25f, 0.50f),
                    levitateSwordOverride: cleanSword);
            }
            else
            {
                HandleCutsceneSwordExtractedClimax();
                HandleCutsceneSwordUnlocked();
                HandleCutsceneCompleted();
            }
        }

        private void HandleCutsceneSwordExtractedClimax()
        {
            SetStandaloneSwordStage(visible: false, stageIndex: 2, liftHeightUnits: 0f, trembleX: 0f);
            DisableLegacyWhiteBarObjects();
            if (!_purifyStarted)
            {
                _purifyStarted = true;
                PlaySfx(_sfxPurifyWave, 0.96f, 0.98f, 1.02f);
                Map1BTelegraphVfx.SpawnPurifyClimaxWave(GetAltarBaseWorldPosition() + new Vector3(0f, 0.35f, 0f), assetLibrary, 18.0f);
            }
        }

        private void HandleCutsceneSwordUnlocked()
        {
            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                player.ExternalAttackLocked = false;
                player.ExternalMovementAndRollLocked = false;
                player.SyncSwordVisual();
            }
            GrantPurificationFullHeal();
        }

        private void GrantPurificationFullHeal()
        {
            if (_purificationHealGranted) return;
            _purificationHealGranted = true;

            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.RestoreFull();
            }
            PlaySfx(_sfxHealChime, 0.95f, 1.0f, 1.04f);

            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                Map1BTelegraphVfx.SpawnStarBurstParticles(
                    player.transform.position + new Vector3(0f, 0.45f, 0f),
                    Map1BTelegraphVfx.PurifyGold, Map1BTelegraphVfx.PurifyEmerald,
                    20, 1.4f, 3.6f, 0.65f, 0.20f, 0.36f, assetLibrary);
            }
            EscMenuHud.ShowToast("Ánh sáng Thánh Ấn thanh tẩy — Hồi đầy 100% Sinh Lực!", 2.6f);
        }

        private void HandleCutsceneCompleted()
        {
            HandleCutsceneSwordExtractedClimax();
            GrantPurificationFullHeal();

            _purifyLerp = 1f;
            _purifyComplete = true;
            ApplyPurificationVisualBlend(1f);

            // Guarantee stone socket is VISIBLY EMPTY before Mini-Cutscene #2 begins!
            SetStandaloneSwordStage(visible: false, stageIndex: 2, liftHeightUnits: 0f, trembleX: 0f);
            DisableLegacyWhiteBarObjects();

            BeginEruptionCutscene();
        }

        // =========================================================================
        // Stage 5: Post-Cutscene Mini-Cutscene #2 ("EruptionCutscene", 5.45s, 5 Beats)
        //   Beat 1 (0.0-0.8s): Pullback framing Aren + EMPTY purified socket, quiet hush
        //   Beat 2 (0.8-1.8s): Dark-violet spiderweb fissures + rumble + tremor
        //   Beat 3 (1.8-3.0s): Vertical Void Mist plume + electric lightning -> 4 bold tendrils
        //   Beat 4 (3.0-4.0s): Swirling Void Vortices open & 4 monsters physically erupt upward
        //   Beat 5 (3.05-5.45s = 2.40s full read!): Aren's lore subtitle cleanly displayed!
        // =========================================================================

        private void BeginEruptionCutscene()
        {
            SetStage(Map1BTrialStage.EruptionCutscene);
            ClearWelcomeEnemies();
            SetStandaloneSwordStage(visible: false, stageIndex: 2, liftHeightUnits: 0f, trembleX: 0f);
            DisableLegacyWhiteBarObjects();

            if (_arenaBarrier != null) _arenaBarrier.SetActiveImmediate(false);
            SetWestExitLocked(true);

            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                player.ExternalAttackLocked = true;
                player.ExternalMovementAndRollLocked = true;
                player.ResetMovementVelocity();
                player.GrantInvulnerability(10.0f);
                player.SyncSwordVisual();
                // Guarantee Aren's sprite opacity & clean sorting are 100% restored after Cutscene #1 flash!
                ArenChibiVisuals vis = player.GetComponent<ArenChibiVisuals>();
                if (vis != null)
                {
                    vis.SetVisualAlpha(1f);
                    vis.SetTint(Color.white);
                }
            }

            if (_eruptionRoutine != null) StopCoroutine(_eruptionRoutine);
            _eruptionRoutine = StartCoroutine(EruptionCutsceneRoutine());
        }

        private IEnumerator EruptionCutsceneRoutine()
        {
            ArenPlayerController player = ResolvePlayer();
            Vector2 playerPos = player != null ? (Vector2)player.transform.position : retryRespawnPosition;
            Vector3 socketPos = GetAltarBaseWorldPosition() + new Vector3(0f, 1.38f, 0f);

            List<Vector2> emergePoints = PickFourWelcomeEmergePositions(playerPos);
            EnemyArchetype[] lineup =
            {
                EnemyArchetype.CorruptedWolf, // #0 Alpha Corrupted Wolf
                EnemyArchetype.CorruptedWolf, // #1 Corrupted Wolf
                EnemyArchetype.CorruptedWolf, // #2 Corrupted Wolf
                EnemyArchetype.ForestSlime,   // #3 Forest Slime
                EnemyArchetype.CrystalEye     // #4 Ranged Mắt Tinh Thể (Lv 1-2 instance override, shared prefab untouched!)
            };

            bool cameraPulledBack = false;
            bool fissureFired = false;
            bool tendrilsFired = false;
            bool skipped = false;
            bool waitReleaseForSkip = WasSkipKeyPressedOrHeld();
            float elapsed = 0f;
            const float totalDur = 5.45f;

            while (elapsed < totalDur)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                elapsed += dt;

                if (waitReleaseForSkip && !WasSkipKeyPressedOrHeld()) waitReleaseForSkip = false;
                if (!waitReleaseForSkip && elapsed >= 0.40f && WasSkipPressedThisFrame())
                {
                    skipped = true;
                    break;
                }

                // Smooth cinema letterbox bars & full 2.45s readable lore subtitle (3.00s -> 5.45s)
                float barT = elapsed < 0.35f
                    ? elapsed / 0.35f
                    : (elapsed > totalDur - 0.35f ? (totalDur - elapsed) / 0.35f : 1f);
                string sub = elapsed >= 3.00f
                    ? "Aren: \"Cổ Kiếm vốn là chốt phong ấn cuối cùng... Sương Rỗng đang tràn ra từ đáy bệ!\""
                    : string.Empty;
                if (_hud != null) _hud.SetEruptionCinema(true, barT, sub, showSkipHint: elapsed >= 0.40f);

                // Beat 1 (0.0-0.8s): Pullback framing Aren & empty purified socket
                if (!cameraPulledBack)
                {
                    cameraPulledBack = true;
                    if (_camFollow != null)
                    {
                        _camFollow.BeginCinematicOverride(
                            new Vector3(Mathf.Lerp(playerPos.x, socketPos.x, 0.5f) - 1.1f, socketPos.y - 0.85f, 0f),
                            zoomMultiplier: 1.12f,
                            panSpeed: 2.4f);
                    }
                    if (player != null) player.SetFacingFromDirection((socketPos - player.transform.position).normalized);
                }

                // Beat 2 (0.8-1.8s): Empty socket dims cold -> immediate denser indigo smoke burst + punchy 0.26s tremor!
                if (elapsed >= 0.80f && !fissureFired)
                {
                    fissureFired = true;
                    if (altarPointLight != null)
                    {
                        altarPointLight.color = new Color(0.46f, 0.24f, 0.72f, 1f);
                        altarPointLight.intensity = 0.24f;
                    }
                    PlaySfx(_sfxSocketCrack, 0.96f, 0.90f, 0.98f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.16f, 0.26f);
                    Map1BTelegraphVfx.SpawnSocketFissureAndGeyser(socketPos, 2.55f, assetLibrary);
                }

                // Beat 3 & 4 (1.8-4.0s): Vertical electric-violet plume splits into 4 bold tendrils -> vortices -> enemies emerge!
                if (elapsed >= 1.80f && !tendrilsFired)
                {
                    tendrilsFired = true;
                    PlaySfx(_sfxBarrierLock, 0.94f, 0.80f, 0.90f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.22f, 0.36f);

                    for (int i = 0; i < emergePoints.Count; i++)
                    {
                        int idx = i;
                        Vector2 targetPt = emergePoints[idx];
                        Map1BTelegraphVfx.SpawnMistTendrilProjectile(
                            socketPos,
                            new Vector3(targetPt.x, targetPt.y, 0f),
                            travelDuration: 1.08f + idx * 0.10f,
                            lib: assetLibrary,
                            onArrive: () =>
                            {
                                if (_stage != Map1BTrialStage.EruptionCutscene && _stage != Map1BTrialStage.WelcomeBattle) return;
                                PlaySfx(_sfxHazardBlast, 0.72f, 0.78f, 0.94f);
                                InstantiateWelcomeEnemy(lineup[idx], targetPt, isAlpha: idx == 0, emergeDuration: 0.62f);
                            });
                    }
                }

                yield return null;
            }

            if (skipped)
            {
                Map1BTelegraphVfx.CancelAllActive();
                for (int i = _welcomeSpawnedCount; i < emergePoints.Count; i++)
                {
                    Vector2 pt = emergePoints[i];
                    Map1BTelegraphVfx.SpawnVoidVortexCrack(new Vector3(pt.x, pt.y, 0f), 0.95f, assetLibrary);
                    InstantiateWelcomeEnemy(lineup[i], pt, isAlpha: i == 0, emergeDuration: 0.45f);
                }
            }

            if (_hud != null) _hud.SetEruptionCinema(false, 0f, string.Empty, false);
            if (_camFollow != null) _camFollow.EndCinematicOverride(3.6f);
            RefreshDaylightAwareSanctuaryLighting(1f);

            if (player != null)
            {
                player.ExternalAttackLocked = false;
                player.ExternalMovementAndRollLocked = false;
                player.GrantInvulnerability(postEruptionBreathingRoom);
                player.SyncSwordVisual();
            }

            _eruptionRoutine = null;
            BeginWelcomeBattle(alreadySpawnedViaEruption: true);
        }

        private static bool WasSkipKeyPressedOrHeld()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.isPressed || kb.escapeKey.isPressed)) return true;
            if (Gamepad.current != null && (Gamepad.current.buttonEast.isPressed || Gamepad.current.startButton.isPressed)) return true;
            return false;
        }

        private static bool WasSkipPressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) return true;
            if (Gamepad.current != null && (Gamepad.current.buttonEast.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame)) return true;
            return false;
        }

        // =========================================================================
        // Stage 6: Balanced 4-Enemy Welcome Battle (~10–15s Showcase) -> Cleared
        // =========================================================================

        private void BeginWelcomeBattle(bool alreadySpawnedViaEruption)
        {
            SetStage(Map1BTrialStage.WelcomeBattle);
            _welcomeBattleActive = true;

            if (!alreadySpawnedViaEruption)
            {
                ClearWelcomeEnemies();
                _welcomeSpawnedCount = 0;
                _welcomeDefeatedCount = 0;
            }

            if (_arenaBarrier != null) _arenaBarrier.SetActiveImmediate(false);
            SetWestExitLocked(true);

            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                player.ExternalAttackLocked = false;
                player.ExternalMovementAndRollLocked = false;
                player.OnCustomDeathHandler = HandleLocalPlayerDeath;
            }

            if (_hud != null)
            {
                _hud.HideAllPanelsImmediate();
                _hud.SetWelcomeBattleBadge(true, _welcomeDefeatedCount, WelcomeTotalEnemyCount);
            }

            EscMenuHud.ShowToast("Kiếm Cổ đã thức tỉnh! Thanh tẩy lũ quái Sương Rỗng!", 2.8f);

            if (!alreadySpawnedViaEruption)
            {
                if (_welcomeRoutine != null) StopCoroutine(_welcomeRoutine);
                _welcomeRoutine = StartCoroutine(RetryWelcomeSpawnRoutine());
            }
        }

        private IEnumerator RetryWelcomeSpawnRoutine()
        {
            yield return new WaitForSeconds(Mathf.Clamp(postEruptionBreathingRoom, 0.75f, 1.25f));
            if (_stage != Map1BTrialStage.WelcomeBattle) yield break;

            ArenPlayerController player = ResolvePlayer();
            Vector2 playerPos = player != null ? (Vector2)player.transform.position : retryRespawnPosition;
            List<Vector2> pts = PickFourWelcomeEmergePositions(playerPos);
            EnemyArchetype[] lineup =
            {
                EnemyArchetype.CorruptedWolf,
                EnemyArchetype.CorruptedWolf,
                EnemyArchetype.CorruptedWolf,
                EnemyArchetype.ForestSlime,
                EnemyArchetype.CrystalEye
            };

            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 pt = pts[i];
                Map1BTelegraphVfx.SpawnVoidVortexCrack(new Vector3(pt.x, pt.y, 0f), 1.0f, assetLibrary);
                PlaySfx(_sfxHazardBlast, 0.65f, 0.84f, 0.96f);
                InstantiateWelcomeEnemy(lineup[i], pt, isAlpha: i == 0, emergeDuration: 0.55f);
                yield return new WaitForSeconds(0.24f);
            }

            _welcomeRoutine = null;
        }

        private void InstantiateWelcomeEnemy(EnemyArchetype archetype, Vector2 spawnPos, bool isAlpha, float emergeDuration)
        {
            GameObject prefab = GameEnemyConfig.LoadPrefab(archetype);
            if (prefab == null)
            {
                _welcomeSpawnedCount++;
                _welcomeDefeatedCount++;
                CheckWelcomeBattleVictory();
                return;
            }

            GameObject inst = Instantiate(prefab, new Vector3(spawnPos.x, spawnPos.y, 0f), Quaternion.identity, transform);
            _welcomeSpawnedCount++;
            inst.name = isAlpha
                ? $"Map1B_Welcome_AlphaWolf_{_welcomeSpawnedCount:00}"
                : $"Map1B_Welcome_{archetype}_{_welcomeSpawnedCount:00}";

            // Dynamic ATK scaling + Map 1B-only per-hit burst cap -> crisp ~10-15s showcase fight without global stat nerfs!
            float playerAtk = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.TotalBaseAttack : 15f;
            float atkScale = Mathf.Clamp(playerAtk / 15f, 1.0f, 6.0f);

            int baseHp = isAlpha
                ? welcomeAlphaWolfBaseHp
                : (archetype == EnemyArchetype.CrystalEye
                    ? 76 // Instance-only Lv 1-2 override (~0.66x of shared prefab's 115 HP — prefab untouched!)
                    : (archetype == EnemyArchetype.CorruptedWolf ? welcomeWolfBaseHp : welcomeSlimeBaseHp));
            int scaledHp = Mathf.Max(baseHp, Mathf.RoundToInt(baseHp * atkScale));

            RpgEnemyController ctrl = inst.GetComponent<RpgEnemyController>();
            if (ctrl == null) ctrl = inst.AddComponent<RpgEnemyController>();

            if (archetype == EnemyArchetype.CrystalEye)
            {
                // Forgiving Lv 1-2 ranged showcase tuning on THIS instance ONLY!
                ctrl.ConfigurePreset(scaledHp, 1.70f, 14.0f, 6.4f, 9, false);
                ctrl.SetExpDropRange(32, 38);
                CrystalEyeEnemyBehavior eye = inst.GetComponent<CrystalEyeEnemyBehavior>();
                if (eye != null) eye.ConfigureCombat(1.70f, 9, 2.65f);
            }
            else if (archetype == EnemyArchetype.CorruptedWolf)
            {
                ctrl.ConfigurePreset(scaledHp, isAlpha ? welcomeWolfSpeed * 1.08f : welcomeWolfSpeed, 14.0f, 1.72f,
                    isAlpha ? welcomeWolfDamage + 3 : welcomeWolfDamage, false);
                if (isAlpha)
                {
                    inst.transform.localScale *= 1.18f;
                    SpriteRenderer sr = inst.GetComponent<SpriteRenderer>();
                    if (sr != null) sr.color = new Color(0.92f, 0.78f, 1.0f, 1f);
                }
            }
            else
            {
                ctrl.ConfigurePreset(scaledHp, welcomeSlimeSpeed, 12.5f, 1.08f, welcomeSlimeDamage, false);
            }

            // Cap single-hit burst strictly on Map 1B Welcome Battle enemies so high-burst crits/skills never 1-2 shot them!
            float capFrac = isAlpha ? 0.18f : (archetype == EnemyArchetype.CrystalEye ? 0.34f : (archetype == EnemyArchetype.CorruptedWolf ? 0.22f : 0.25f));
            ctrl.MaxSingleHitDamage = Mathf.Max(22, Mathf.CeilToInt(scaledHp * capFrac));

            ctrl.ConfigureArchetype(archetype, playSpawnRift: true, destroyWhenDead: true);
            ctrl.EnsureMapShadowAttached();
            ctrl.OnEnemyDefeated += HandleWelcomeEnemyDefeated;

            Map1BWelcomeEnemyEmerge emerge = inst.AddComponent<Map1BWelcomeEnemyEmerge>();
            emerge.BeginEmerge(new Vector3(spawnPos.x, spawnPos.y, 0f), emergeDuration, assetLibrary);

            _welcomeEnemies.Add(ctrl);
        }

        private void HandleWelcomeEnemyDefeated(RpgEnemyController enemy)
        {
            if (enemy != null) enemy.OnEnemyDefeated -= HandleWelcomeEnemyDefeated;
            _welcomeEnemies.Remove(enemy);
            _welcomeDefeatedCount++;

            if (_hud != null)
            {
                _hud.SetWelcomeBattleBadge(_stage == Map1BTrialStage.WelcomeBattle, _welcomeDefeatedCount, WelcomeTotalEnemyCount);
            }
            CheckWelcomeBattleVictory();
        }

        private void UpdateWelcomeBattle()
        {
            if (!_welcomeBattleActive) return;

            for (int i = _welcomeEnemies.Count - 1; i >= 0; i--)
            {
                if (_welcomeEnemies[i] == null) _welcomeEnemies.RemoveAt(i);
            }
            CheckWelcomeBattleVictory();
        }

        private void CheckWelcomeBattleVictory()
        {
            if (_stage != Map1BTrialStage.WelcomeBattle) return;
            if (_welcomeSpawnedCount < WelcomeTotalEnemyCount) return;

            int alive = 0;
            for (int i = 0; i < _welcomeEnemies.Count; i++)
            {
                if (_welcomeEnemies[i] != null && !_welcomeEnemies[i].IsDead) alive++;
            }
            if (alive == 0 && _welcomeDefeatedCount >= WelcomeTotalEnemyCount)
            {
                TransitionToCleared();
            }
        }

        // =========================================================================
        // Stage 7: Cleared (Permanent Sanctuary + Subtle West Firefly Whisper Trail back to Map 1A)
        // =========================================================================

        private void TransitionToCleared()
        {
            SetStage(Map1BTrialStage.Cleared);
            _welcomeBattleActive = false;
            if (_welcomeRoutine != null) { StopCoroutine(_welcomeRoutine); _welcomeRoutine = null; }
            Map1BTelegraphVfx.CancelAllActive();

            if (_hud != null) _hud.HideAllPanelsImmediate();

            SetWestExitLocked(false);
            PlaySfx(_sfxBarrierUnlock, 0.96f, 0.95f, 1.05f);

            // Activate calm, subtle whisper trail of ~8-12 golden-jade fireflies drifting west back toward Map 1A
            SetWestGuideWhisperActive(true);

            PlayerProgressState stats = PlayerProgressState.Instance;
            stats.MarkMap1BCleared();

            QuestSystem qs = QuestSystem.Instance;
            if (qs.IsQuestActive(QuestSystem.QuestCh1Awakening))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1Awakening, 0);
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1Awakening, 1);
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1Awakening, 2);
            }

            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                player.ExternalAttackLocked = false;
                player.ExternalMovementAndRollLocked = false;
                player.OnCustomDeathHandler = null;
            }
            if (_camFollow != null) _camFollow.EndCinematicOverride(4.0f);

            EscMenuHud.ShowToast("Phong ấn Sương Rỗng đã tan — quay về phía Tây (Làng Mộc Khê), rồi đi lên Cổng Đền phía Bắc!", 4.2f);
        }

        private void EnterClearedImmediateOnLoad()
        {
            SetStage(Map1BTrialStage.Cleared);
            _purifyStarted = true;
            _purifyComplete = true;
            _purifyLerp = 1f;
            _purificationHealGranted = true;

            DisablePreExistingRoamingEnemies();
            DisableLegacyWhiteBarObjects();
            if (swordAltar != null) swordAltar.isSwordPulled = true;

            ApplyPurificationVisualBlend(1f);
            SetStandaloneSwordStage(visible: false, stageIndex: 2, liftHeightUnits: 0f, trembleX: 0f);
            SetWestGuideWhisperActive(true);

            if (_arenaBarrier != null) _arenaBarrier.SetActiveImmediate(false);
            SetWestExitLocked(false);

            if (_hud != null) _hud.HideAllPanelsImmediate();

            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                player.ExternalAttackLocked = false;
                player.ExternalMovementAndRollLocked = false;
                player.OnCustomDeathHandler = null;
            }
        }

        // =========================================================================
        // Instant Local Death & Retry Handlers (DodgeTrial & WelcomeBattle)
        // =========================================================================

        private bool HandleLocalPlayerDeath()
        {
            if (_isHandlingLocalRetry) return true;

            if (_stage == Map1BTrialStage.DodgeTrial)
            {
                _isHandlingLocalRetry = true;
                if (_retryRoutine != null) StopCoroutine(_retryRoutine);
                _retryRoutine = StartCoroutine(RetryDodgeTrialRoutine());
                return true;
            }

            if (_stage == Map1BTrialStage.WelcomeBattle)
            {
                _isHandlingLocalRetry = true;
                if (_retryRoutine != null) StopCoroutine(_retryRoutine);
                _retryRoutine = StartCoroutine(RetryWelcomeBattleRoutine());
                return true;
            }

            return false;
        }

        private IEnumerator RetryDodgeTrialRoutine()
        {
            Time.timeScale = 1f;
            Map1BTelegraphVfx.CancelAllActive();
            if (_hud != null) _hud.HideAllPanelsImmediate();

            // 1. Fade out cleanly while clearing all hazards
            yield return FadeScreenRoutine(0f, 1f, 0.28f);

            Map1BTelegraphVfx.CancelAllActive();
            _recentCircleCenters.Clear();
            _recentCircleExpiries.Clear();

            // 2. Restore 100% HP/Stamina, reset DodgeTrial state & show PHONG ẤN HUD cleanly BEFORE fading in!
            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                player.ReviveInPlace(new Vector3(retryRespawnPosition.x, retryRespawnPosition.y, 0f), briefInvulnSeconds: 1.4f);
                player.SetFacingFromDirection(Vector2.up);
                player.ExternalAttackLocked = true;
                player.ExternalMovementAndRollLocked = false;
                player.OnCustomDeathHandler = HandleLocalPlayerDeath;
                Physics2D.SyncTransforms();
            }

            SetStage(Map1BTrialStage.DodgeTrial);
            _sealRemaining = Mathf.Clamp(sealDurationSeconds, 24f, 40f);
            _trialElapsed = 0f;
            _trialStartGraceTimer = 1.15f; // Timer bar shows immediately; 1.15s + 0.65s grace before first hazard!
            _totalMoteReductionApplied = 0f;
            _hazardSpawnTimer = 0.65f;
            _radialRingTimer = 2.6f;
            _antiCampTimer = UnityEngine.Random.Range(antiCampIntervalMin, antiCampIntervalMax);
            _moteSpawnTimer = 1.65f;
            _lastDetonationScheduledTime = 0f;
            SetStandaloneSwordStage(visible: true, stageIndex: 0, liftHeightUnits: 0f, trembleX: 0f);

            if (_arenaBarrier != null) _arenaBarrier.SetActiveImmediate(true);
            SetWestExitLocked(true);

            if (_camFollow != null)
            {
                _camFollow.BeginCinematicOverride(
                    new Vector3(trialArenaCenter.x, trialArenaCenter.y + 0.90f, 0f),
                    zoomMultiplier: Mathf.Clamp(dodgeTrialCameraZoomOut, 1.16f, 1.30f),
                    panSpeed: 8.0f);
            }

            if (_hud != null)
            {
                _hud.HideAllPanelsImmediate();
                _hud.SetSealBarVisible(true);
                _hud.UpdateSealBar(1f, _sealRemaining, 1);
            }

            // 3. Fade back in cleanly with no competing toast colliding with Đợt 1/3 wave header
            yield return new WaitForSecondsRealtime(0.10f);
            yield return FadeScreenRoutine(1f, 0f, 0.28f);

            _isHandlingLocalRetry = false;
            _retryRoutine = null;
        }

        private IEnumerator RetryWelcomeBattleRoutine()
        {
            Time.timeScale = 1f;
            if (_welcomeRoutine != null) { StopCoroutine(_welcomeRoutine); _welcomeRoutine = null; }
            if (_eruptionRoutine != null) { StopCoroutine(_eruptionRoutine); _eruptionRoutine = null; }
            Map1BTelegraphVfx.CancelAllActive();
            ClearWelcomeEnemies();
            if (_hud != null) _hud.HideAllPanelsImmediate();

            yield return FadeScreenRoutine(0f, 1f, 0.34f);

            ArenPlayerController player = ResolvePlayer();
            if (player != null)
            {
                player.ReviveInPlace(new Vector3(retryRespawnPosition.x, retryRespawnPosition.y, 0f), briefInvulnSeconds: 1.2f);
                player.SetFacingFromDirection(Vector2.down);
                player.SyncSwordVisual();
            }
            if (_camFollow != null) _camFollow.SnapToTargetImmediate();

            yield return new WaitForSecondsRealtime(0.16f);
            yield return FadeScreenRoutine(1f, 0f, 0.34f);

            _isHandlingLocalRetry = false;
            _retryRoutine = null;
            BeginWelcomeBattle(alreadySpawnedViaEruption: false);
        }

        private IEnumerator FadeScreenRoutine(float from, float to, float dur)
        {
            float elapsed = 0f;
            float d = Mathf.Max(0.05f, dur);
            while (elapsed < d)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / d);
                if (_hud != null) _hud.SetFadeAlpha(Mathf.Lerp(from, to, t));
                yield return null;
            }
            if (_hud != null) _hud.SetFadeAlpha(to);
        }

        // =========================================================================
        // Visual Crossfade Rig (Ruined <-> Night-Proof Purified Sanctuary, ZERO Box Beams!)
        // =========================================================================

        private void DisableLegacyWhiteBarObjects()
        {
            // Strip Light2DFlicker on Altar_PointLight2D so it NEVER overrides Map1BSwordGladeController's
            // restrained dormant (0.05) or daylight-aware purified intensities back up to 0.62!
            if (altarPointLight != null)
            {
                Light2DFlicker flicker = altarPointLight.GetComponent<Light2DFlicker>();
                if (flicker != null)
                {
                    flicker.enabled = false;
                    Destroy(flicker);
                }
            }

            if (swordAltar != null)
            {
                if (swordAltar.swordPullVfxAnimator != null)
                {
                    DisableObjectAndChildRenderers(swordAltar.swordPullVfxAnimator.gameObject);
                }
                if (swordAltar.swordGlowAuraObject != null)
                {
                    DisableObjectAndChildRenderers(swordAltar.swordGlowAuraObject);
                }
            }
            if (altarGlowHalosRoot != null) DisableObjectAndChildRenderers(altarGlowHalosRoot);
            if (shrineDustMotesObject != null) DisableObjectAndChildRenderers(shrineDustMotesObject);
            if (_altarCyanWispsObject != null) DisableObjectAndChildRenderers(_altarCyanWispsObject);

            // Search BOTH active and inactive Transforms so legacy beams/halos/wisps NEVER survive!
            Transform[] allTfs = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = allTfs.Length - 1; i >= 0; i--)
            {
                Transform tf = allTfs[i];
                if (tf == null) continue;
                string nm = tf.name;
                if (string.Equals(nm, "VFX_SwordPull", System.StringComparison.Ordinal) ||
                    string.Equals(nm, "Altar_Sword_GlowAura", System.StringComparison.Ordinal) ||
                    string.Equals(nm, "Altar_Cyan_Glow_Halos", System.StringComparison.Ordinal) ||
                    string.Equals(nm, "Halo_Altar_Sword", System.StringComparison.Ordinal) ||
                    string.Equals(nm, "Halo_Altar_DaisRing", System.StringComparison.Ordinal) ||
                    string.Equals(nm, "DustMotes_Shrine", System.StringComparison.Ordinal) ||
                    string.Equals(nm, "Altar_Cyan_Wisps", System.StringComparison.Ordinal))
                {
                    DisableObjectAndChildRenderers(tf.gameObject);
                }
            }
        }

        private static void DisableObjectAndChildRenderers(GameObject go)
        {
            if (go == null) return;
            SpriteRenderer[] srs = go.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < srs.Length; i++)
            {
                if (srs[i] != null) srs[i].enabled = false;
            }
            ParticleSystem[] pss = go.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < pss.Length; i++)
            {
                if (pss[i] != null) pss[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (go.activeSelf) go.SetActive(false);
        }

        private void SetupPedestalAndSanctuaryLayers()
        {
            // 1. Pedestal base (Ruined) + pixel-aligned Purified overlay + separate 3-stage Sword child
            if (pedestalBaseRenderer != null)
            {
                if (assetLibrary != null && assetLibrary.swordPedestalRuined != null)
                    pedestalBaseRenderer.sprite = assetLibrary.swordPedestalRuined;

                Transform pedTf = pedestalBaseRenderer.transform;

                Transform existOv = pedTf.Find("Altar_Pedestal_PurifiedOverlay");
                GameObject ovGo = existOv != null ? existOv.gameObject : new GameObject("Altar_Pedestal_PurifiedOverlay");
                if (existOv == null) ovGo.transform.SetParent(pedTf, false);
                ovGo.transform.localPosition = Vector3.zero;
                ovGo.transform.localScale = Vector3.one;
                _pedestalPurifiedOverlaySr = ovGo.GetComponent<SpriteRenderer>();
                if (_pedestalPurifiedOverlaySr == null) _pedestalPurifiedOverlaySr = ovGo.AddComponent<SpriteRenderer>();
                if (assetLibrary != null && assetLibrary.swordPedestalPurified != null)
                    _pedestalPurifiedOverlaySr.sprite = assetLibrary.swordPedestalPurified;
                _pedestalPurifiedOverlaySr.sharedMaterial = pedestalBaseRenderer.sharedMaterial;
                _pedestalPurifiedOverlaySr.sortingLayerName = pedestalBaseRenderer.sortingLayerName;
                _pedestalPurifiedOverlaySr.sortingOrder = pedestalBaseRenderer.sortingOrder + 1;
                _pedestalPurifiedOverlaySr.color = new Color(1f, 1f, 1f, 0f);

                Transform existSw = pedTf.Find("Altar_Sword_Standalone");
                GameObject swGo = existSw != null ? existSw.gameObject : new GameObject("Altar_Sword_Standalone");
                if (existSw == null) swGo.transform.SetParent(pedTf, false);
                swGo.transform.localPosition = _swordBaseLocalPos;
                swGo.transform.localScale = Vector3.one;
                _swordStandaloneSr = swGo.GetComponent<SpriteRenderer>();
                if (_swordStandaloneSr == null) _swordStandaloneSr = swGo.AddComponent<SpriteRenderer>();
                _pedestalSharedMat = pedestalBaseRenderer.sharedMaterial;
                Shader litShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
                if (litShader != null)
                {
                    _dormantSwordLitMat = new Material(litShader);
                }
                _swordStandaloneSr.sharedMaterial = _dormantSwordLitMat != null ? _dormantSwordLitMat : _pedestalSharedMat;
                _swordStandaloneSr.sortingLayerName = pedestalBaseRenderer.sortingLayerName;
                _swordStandaloneSr.sortingOrder = pedestalBaseRenderer.sortingOrder - 1;
                _swordStandaloneSr.color = Color.white;
            }

            // 2. Octagonal Dais base (Ruined) + pixel-aligned Purified overlay
            if (daisBaseRenderer != null)
            {
                if (assetLibrary != null && assetLibrary.pedestalGroundRuined != null)
                    daisBaseRenderer.sprite = assetLibrary.pedestalGroundRuined;

                Transform daisTf = daisBaseRenderer.transform;
                Transform existDaisOv = daisTf.Find("Shrine_Dais_PurifiedOverlay");
                GameObject dOvGo = existDaisOv != null ? existDaisOv.gameObject : new GameObject("Shrine_Dais_PurifiedOverlay");
                if (existDaisOv == null) dOvGo.transform.SetParent(daisTf, false);
                dOvGo.transform.localPosition = Vector3.zero;
                dOvGo.transform.localScale = Vector3.one;
                _daisPurifiedOverlaySr = dOvGo.GetComponent<SpriteRenderer>();
                if (_daisPurifiedOverlaySr == null) _daisPurifiedOverlaySr = dOvGo.AddComponent<SpriteRenderer>();
                if (assetLibrary != null && assetLibrary.pedestalGroundPurified != null)
                    _daisPurifiedOverlaySr.sprite = assetLibrary.pedestalGroundPurified;
                _daisPurifiedOverlaySr.sharedMaterial = daisBaseRenderer.sharedMaterial;
                _daisPurifiedOverlaySr.sortingLayerName = daisBaseRenderer.sortingLayerName;
                _daisPurifiedOverlaySr.sortingOrder = daisBaseRenderer.sortingOrder + 1;
                _daisPurifiedOverlaySr.color = new Color(1f, 1f, 1f, 0f);
            }

            // 3. Night-Proof Purified Clearing Layer: 6 Bloom Decals + Pure Circular Radial Glow + 2 URP Point Light2Ds (ZERO box beams!)
            SetupPurifiedSanctuaryPropsAndLights();

            // 4. Properly TEXTURED Unlit Ambient Loop Particle Systems
            Vector3 shrineCenter = GetAltarBaseWorldPosition();
            _ruinedVoidMistPs = BuildAmbientLoopParticles(
                "Shrine_RuinedVoidMistFX", shrineCenter + new Vector3(0f, 0.25f, 0f),
                new Color(0.56f, 0.22f, 0.82f, 0.34f), new Color(0.32f, 0.12f, 0.54f, 0.22f),
                radius: 2.5f, rate: 4.0f, sizeMin: 0.45f, sizeMax: 0.82f, speedYMin: 0.10f, speedYMax: 0.26f,
                Map1BTelegraphVfx.GetMistWispParticleMaterial(assetLibrary));

            _purifiedFirefliesPs = BuildAmbientLoopParticles(
                "Shrine_PurifiedFirefliesFX", new Vector3(4.5f, 0.8f, 0f),
                new Color(1.0f, 0.92f, 0.54f, 1.0f), new Color(0.42f, 1.0f, 0.82f, 0.96f),
                radius: 7.5f, rate: 12.0f, sizeMin: 0.16f, sizeMax: 0.30f, speedYMin: 0.16f, speedYMax: 0.44f,
                Map1BTelegraphVfx.GetStarParticleMaterial(assetLibrary));

            _purifiedPetalsPs = BuildAmbientLoopParticles(
                "Shrine_PurifiedPetalsFX", new Vector3(3.8f, 1.2f, 0f),
                new Color(0.76f, 1.0f, 0.78f, 0.94f), new Color(1.0f, 0.94f, 0.64f, 0.92f),
                radius: 8.2f, rate: 7.5f, sizeMin: 0.20f, sizeMax: 0.34f, speedYMin: -0.22f, speedYMax: -0.06f,
                Map1BTelegraphVfx.GetPetalParticleMaterial(assetLibrary));

            // 5. Calm, subtle whisper trail of ~8-12 soft golden-jade fireflies drifting WEST back to Map 1A!
            SetupWestExitWhisperTrail();
        }

        private void SetupPurifiedSanctuaryPropsAndLights()
        {
            _bloomDecalSrs.Clear();

            Material unlit = Map1BTelegraphVfx.UnlitMat;
            if (assetLibrary != null && assetLibrary.decalGladeBloom != null)
            {
                Vector3[] bloomPositions =
                {
                    new Vector3(5.40f, 1.10f, 0f),
                    new Vector3(11.00f, 0.95f, 0f),
                    new Vector3(1.80f, -1.60f, 0f),
                    new Vector3(6.80f, -2.50f, 0f),
                    new Vector3(-1.40f, 1.20f, 0f),
                    new Vector3(-0.55f, 3.60f, 0f)
                };
                for (int i = 0; i < bloomPositions.Length; i++)
                {
                    GameObject bGo = new GameObject($"SanctuaryBloomDecal_{i}");
                    bGo.transform.SetParent(transform, false);
                    bGo.transform.position = bloomPositions[i];
                    float sc = (i % 2 == 0) ? 0.95f : 0.78f;
                    bGo.transform.localScale = new Vector3(sc, sc, 1f);
                    SpriteRenderer sr = bGo.AddComponent<SpriteRenderer>();
                    sr.sprite = assetLibrary.decalGladeBloom;
                    sr.sharedMaterial = unlit;
                    sr.sortingLayerName = "Props_Low";
                    sr.sortingOrder = 2;
                    sr.flipX = (i % 2 == 1);
                    sr.color = new Color(1f, 1f, 1f, 0f);
                    _bloomDecalSrs.Add(sr);
                }
            }

            // Tight, delicate radial sanctuary halo (ONLY subtle soft glow after purification — zero white bloom slab!)
            Sprite radSp = (assetLibrary != null && assetLibrary.vfxSanctuaryRadialGlow != null)
                ? assetLibrary.vfxSanctuaryRadialGlow
                : Map1BTelegraphVfx.GetSoftDiscSprite();
            GameObject radGo = new GameObject("SanctuaryPedestalRadialGlow");
            radGo.transform.SetParent(transform, false);
            radGo.transform.position = GetAltarBaseWorldPosition() + new Vector3(0f, 0.45f, 0f);
            radGo.transform.localScale = new Vector3(0.75f, 0.56f, 1f);
            _sanctuaryRadialGlowSr = radGo.AddComponent<SpriteRenderer>();
            _sanctuaryRadialGlowSr.sprite = radSp;
            _sanctuaryRadialGlowSr.sharedMaterial = Map1BTelegraphVfx.SoftAdditiveMat;
            _sanctuaryRadialGlowSr.sortingLayerName = "Props_Low";
            _sanctuaryRadialGlowSr.sortingOrder = 5;
            _sanctuaryRadialGlowSr.color = new Color(1f, 1f, 1f, 0f);

            // Two local URP 2D Point Sanctuary Light2Ds (stays luminous even during Tối 19:20 night cycle!)
            _sanctuaryGladeLight = CreateSanctuaryPointLight(
                "SanctuaryLight_GladeClearing", new Vector3(3.6f, 0.8f, 0f),
                innerRadius: 4.5f, outerRadius: 15.5f, color: new Color(0.88f, 1.0f, 0.86f, 1f));

            _sanctuaryShrineLight = CreateSanctuaryPointLight(
                "SanctuaryLight_SacredShrine", GetAltarBaseWorldPosition() + new Vector3(0f, 0.85f, 0f),
                innerRadius: 1.8f, outerRadius: 7.8f, color: new Color(0.54f, 1.0f, 0.88f, 1f));
        }

        private Light2D CreateSanctuaryPointLight(string objName, Vector3 worldPos, float innerRadius, float outerRadius, Color color)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            go.transform.position = worldPos;
            Light2D l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.pointLightInnerRadius = innerRadius;
            l.pointLightOuterRadius = outerRadius;
            l.falloffIntensity = 0.58f;
            l.color = color;
            l.intensity = 0f;
            return l;
        }

        private float GetCurrentNightAmount()
        {
            float globalNight = Shader.GetGlobalFloat(GlobalNightAmountId);
            if (globalNight > 0.001f) return Mathf.Clamp01(globalNight);
            if (GameTimeOfDayManager.Instance != null)
            {
                TimePeriod period = GameTimeOfDayManager.Instance.CurrentPeriod;
                if (period == TimePeriod.Toi) return 1.0f;
                if (period == TimePeriod.Chieu) return 0.35f;
            }
            return 0f;
        }

        private void RefreshDaylightAwareSanctuaryLighting(float smooth01)
        {
            float smooth = Mathf.Clamp01(smooth01);
            float nightAmt = GetCurrentNightAmount();

            // At high noon (nightAmt = 0): Global Light 2D is already ~0.95! Keep local sanctuary lights minimal
            // (total <= ~1.10x) so carved jade-gold octagonal stone runes stay crisp & textured (NEVER washed-out white!).
            // At dusk/night (nightAmt -> 1): smoothly lift sanctuary lights so the clearing glows softly!
            float targetAltarLight = Mathf.Lerp(purifiedAltarLightIntensity, 0.38f, nightAmt);
            float targetAltarRadius = Mathf.Lerp(2.8f, 5.0f, nightAmt);
            float targetGladeLight = Mathf.Lerp(0.0f, 0.42f, nightAmt);
            float targetShrineLight = Mathf.Lerp(0.05f, 0.46f, nightAmt);
            float targetRadialAlpha = Mathf.Lerp(0.04f, 0.16f, nightAmt);

            if (_sanctuaryRadialGlowSr != null)
            {
                float glowA = Mathf.Clamp01((smooth - 0.55f) / 0.45f) * targetRadialAlpha;
                _sanctuaryRadialGlowSr.color = new Color(1f, 1f, 1f, glowA);
            }
            if (_sanctuaryGladeLight != null)
                _sanctuaryGladeLight.intensity = Mathf.Lerp(0f, targetGladeLight, smooth);
            if (_sanctuaryShrineLight != null)
                _sanctuaryShrineLight.intensity = Mathf.Lerp(0f, targetShrineLight, smooth);

            if (altarPointLight != null && !SwordPullCutsceneController.IsPlaying)
            {
                altarPointLight.color = Color.Lerp(ruinedAltarLightColor, purifiedAltarLightColor, smooth);
                altarPointLight.intensity = Mathf.Lerp(ruinedAltarLightIntensity, targetAltarLight, smooth);
                altarPointLight.pointLightOuterRadius = Mathf.Lerp(2.4f, targetAltarRadius, smooth);
            }
        }

        private void ApplyPurificationVisualBlend(float t01)
        {
            float t = Mathf.Clamp01(t01);
            float smooth = t * t * (3f - 2f * t);

            // Once 100% purified, swap base pedestal/dais sprites directly and disable overlays -> ZERO double-stacked alpha overdraw!
            bool swapBaseToPurified = smooth >= 0.99f && assetLibrary != null;
            if (pedestalBaseRenderer != null && assetLibrary != null)
            {
                Sprite desiredBase = (swapBaseToPurified && assetLibrary.swordPedestalPurified != null)
                    ? assetLibrary.swordPedestalPurified
                    : assetLibrary.swordPedestalRuined;
                if (desiredBase != null) pedestalBaseRenderer.sprite = desiredBase;
            }
            if (_pedestalPurifiedOverlaySr != null)
            {
                _pedestalPurifiedOverlaySr.enabled = !swapBaseToPurified && smooth > 0.005f;
                _pedestalPurifiedOverlaySr.color = new Color(1f, 1f, 1f, swapBaseToPurified ? 0f : smooth);
            }

            if (daisBaseRenderer != null && assetLibrary != null)
            {
                Sprite desiredDais = (swapBaseToPurified && assetLibrary.pedestalGroundPurified != null)
                    ? assetLibrary.pedestalGroundPurified
                    : assetLibrary.pedestalGroundRuined;
                if (desiredDais != null) daisBaseRenderer.sprite = desiredDais;
            }
            if (_daisPurifiedOverlaySr != null)
            {
                _daisPurifiedOverlaySr.enabled = !swapBaseToPurified && smooth > 0.005f;
                _daisPurifiedOverlaySr.color = new Color(1f, 1f, 1f, swapBaseToPurified ? 0f : smooth);
            }

            for (int i = 0; i < _bloomDecalSrs.Count; i++)
            {
                if (_bloomDecalSrs[i] != null)
                    _bloomDecalSrs[i].color = new Color(1f, 1f, 1f, smooth * 0.92f);
            }

            RefreshDaylightAwareSanctuaryLighting(smooth);

            // Keep legacy rectangular halo/dust/wisp objects permanently OFF!
            if (altarGlowHalosRoot != null && altarGlowHalosRoot.activeSelf) altarGlowHalosRoot.SetActive(false);
            if (shrineDustMotesObject != null && shrineDustMotesObject.activeSelf) shrineDustMotesObject.SetActive(false);
            if (_altarCyanWispsObject != null && _altarCyanWispsObject.activeSelf) _altarCyanWispsObject.SetActive(false);

            if (_ruinedVoidMistPs != null)
            {
                var em = _ruinedVoidMistPs.emission;
                em.rateOverTime = Mathf.Lerp(4.0f, 0f, smooth);
                if (smooth <= 0.85f && !_ruinedVoidMistPs.isPlaying) _ruinedVoidMistPs.Play();
                else if (smooth >= 0.99f && _ruinedVoidMistPs.isPlaying)
                    _ruinedVoidMistPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            UpdateLoopPsRate(_purifiedFirefliesPs, Mathf.Lerp(0f, 12.0f, smooth), smooth > 0.10f);
            UpdateLoopPsRate(_purifiedPetalsPs, Mathf.Lerp(0f, 7.5f, smooth), smooth > 0.15f);
        }

        private static void UpdateLoopPsRate(ParticleSystem ps, float rate, bool shouldPlay)
        {
            if (ps == null) return;
            var em = ps.emission;
            em.rateOverTime = rate;
            if (shouldPlay && !ps.isPlaying) ps.Play();
            else if (!shouldPlay && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void SetupWestExitWhisperTrail()
        {
            _westGuideWhisperPs.Clear();

            // Subtle, low-key whisper trail of ~8-12 soft golden-jade fireflies drifting WEST along the
            // main dirt path back to Làng Mộc Khê (Map 1A) — NO blinding chevron, NO north tree trail!
            Vector3[] whisperNodes =
            {
                new Vector3( 4.20f, -1.05f, 0f),
                new Vector3(-3.20f, -1.42f, 0f),
                new Vector3(-11.40f, -1.52f, 0f)
            };
            for (int i = 0; i < whisperNodes.Length; i++)
            {
                _westGuideWhisperPs.Add(BuildWestWhisperSegment($"WestGuideWhisper_{i}", whisperNodes[i]));
            }
        }

        private ParticleSystem BuildWestWhisperSegment(string objName, Vector3 worldPos)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            go.transform.position = worldPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.0f, 4.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(Map1BTelegraphVfx.AntiqueGold.r, Map1BTelegraphVfx.AntiqueGold.g, Map1BTelegraphVfx.AntiqueGold.b, 0.56f),
                new Color(Map1BTelegraphVfx.CeladonJade.r, Map1BTelegraphVfx.CeladonJade.g, Map1BTelegraphVfx.CeladonJade.b, 0.50f));
            main.maxParticles = 4; // 3 segments x 4 = max 12 gentle fireflies total (~8-12 active)

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0.95f;

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(4.2f, 1.1f, 0.1f);

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.78f, -0.44f); // Gentle westward drift toward Map 1A
            vel.y = new ParticleSystem.MinMaxCurve(-0.08f,  0.14f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.25f), new GradientAlphaKey(0.65f, 0.72f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = "AtmosphereFX";
                pr.sortingOrder = 10;
                pr.sharedMaterial = Map1BTelegraphVfx.GetSoftSparkParticleMaterial(assetLibrary);
            }
            return ps;
        }

        private void SetWestGuideWhisperActive(bool active)
        {
            for (int i = 0; i < _westGuideWhisperPs.Count; i++)
            {
                ParticleSystem ps = _westGuideWhisperPs[i];
                if (ps == null) continue;
                if (active && !ps.isPlaying) ps.Play();
                else if (!active && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void SetStandaloneSwordStage(bool visible, int stageIndex, float liftHeightUnits, float trembleX)
        {
            if (_swordStandaloneSr == null) return;
            _swordStandaloneSr.gameObject.SetActive(visible);
            if (!visible) return;

            Sprite sp = null;
            if (assetLibrary != null)
            {
                if (stageIndex <= 0) sp = assetLibrary.swordSealedDormant;
                else if (stageIndex == 1) sp = assetLibrary.swordAwakeningCracked;
                else sp = assetLibrary.swordPurifiedGleam;
                if (sp == null) sp = assetLibrary.standaloneSwordSprite;
            }
            if (sp == null && swordAltar != null) sp = swordAltar.ancientSwordSprite;
            if (sp != null) _swordStandaloneSr.sprite = sp;

            // Keep dormant & awakening swords on non-emissive Sprite-Lit-Default so zero cyan bloom washes out the blade!
            if (_dormantSwordLitMat != null && _pedestalSharedMat != null)
            {
                _swordStandaloneSr.sharedMaterial = stageIndex <= 1 ? _dormantSwordLitMat : _pedestalSharedMat;
            }

            _swordStandaloneSr.transform.localPosition = _swordBaseLocalPos + new Vector3(trembleX, liftHeightUnits, 0f);
        }

        private ParticleSystem BuildAmbientLoopParticles(
            string objName, Vector3 worldPos, Color colA, Color colB,
            float radius, float rate, float sizeMin, float sizeMax, float speedYMin, float speedYMax,
            Material texturedParticleMat)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            go.transform.position = worldPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);
            main.maxParticles = 48;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = rate;

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius;

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            vel.y = new ParticleSystem.MinMaxCurve(speedYMin, speedYMax);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(-0.14f, 0.14f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.24f), new GradientAlphaKey(0.80f, 0.72f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = "AtmosphereFX";
                pr.sortingOrder = 15;
                pr.sharedMaterial = texturedParticleMat;
            }
            return ps;
        }

        // =========================================================================
        // Scene References, Bold Barriers, Safe Mote/Spawn Placement & Audio
        // =========================================================================

        private void ResolveSceneReferences()
        {
            if (assetLibrary == null) assetLibrary = Map1BSwordGladeAssetLibrary.LoadOptional();
            if (swordAltar == null) swordAltar = FindFirstObjectByType<SwordAltarInteractable>();
            if (swordAltar != null)
            {
                swordAltar.trialController = this;
                if (pedestalBaseRenderer == null) pedestalBaseRenderer = swordAltar.altarRenderer;
                if (altarPointLight == null) altarPointLight = swordAltar.altarPointLight;
            }

            if (daisBaseRenderer == null)
            {
                GameObject daisGo = GameObject.Find("Shrine_Dais_Octagonal");
                if (daisGo != null) daisBaseRenderer = daisGo.GetComponent<SpriteRenderer>();
            }
            if (pedestalBaseRenderer == null)
            {
                GameObject pedGo = GameObject.Find("Altar_Pedestal_Sword");
                if (pedGo != null) pedestalBaseRenderer = pedGo.GetComponentInChildren<SpriteRenderer>(true);
            }
            if (globalLight2D == null)
            {
                GameObject glGo = GameObject.Find("Global Light 2D");
                if (glGo != null) globalLight2D = glGo.GetComponent<Light2D>();
            }
            if (randomEnemySpawner == null)
                randomEnemySpawner = FindFirstObjectByType<RandomEnemySpawner>(FindObjectsInactive.Include);
            if (westExitPortalToMap1A == null)
            {
                GameObject p1a = GameObject.Find("Portal_To_Map1A");
                if (p1a != null) westExitPortalToMap1A = p1a.GetComponent<ScenePortalTrigger>();
            }
            if (gladeAmbientParticles == null)
                gladeAmbientParticles = FindFirstObjectByType<GladeAmbientParticlesFX>();
            if (altarGlowHalosRoot == null)
                altarGlowHalosRoot = GameObject.Find("Altar_Cyan_Glow_Halos");
            if (shrineDustMotesObject == null)
                shrineDustMotesObject = GameObject.Find("DustMotes_Shrine");
            if (_altarCyanWispsObject == null)
                _altarCyanWispsObject = GameObject.Find("Altar_Cyan_Wisps");
            if (_cloudShadowsSr == null)
            {
                GameObject cloudGo = GameObject.Find("Dynamic_Cloud_Shadows");
                if (cloudGo != null) _cloudShadowsSr = cloudGo.GetComponent<SpriteRenderer>();
            }

            Camera mainCam = Camera.main;
            _camFollow = mainCam != null ? mainCam.GetComponent<CameraFollow2D>() : FindFirstObjectByType<CameraFollow2D>();
        }

        private void SetupHudAndBarriers()
        {
            _hud = GetComponent<Map1BSwordGladeHud>();
            if (_hud == null) _hud = gameObject.AddComponent<Map1BSwordGladeHud>();

            GameObject arenaGo = new GameObject("Map1B_TrialArena_OctagonBarrier");
            arenaGo.transform.SetParent(transform, false);
            _arenaBarrier = arenaGo.AddComponent<Map1BMistBarrier>();
            _arenaBarrier.BuildChamferedOctagonArena(trialArenaCenter, trialArenaSize, trialArenaChamfer, assetLibrary);
            _arenaBarrier.SetActiveImmediate(false);

            GameObject westExitGo = new GameObject("MistBarrier_WestExitToMap1A");
            westExitGo.transform.SetParent(transform, false);
            _westExitBarrier = westExitGo.AddComponent<Map1BMistBarrier>();
            _westExitBarrier.BuildCorridorRootSeal(westExitSealCenter, westExitSealLength, vertical: true, lib: assetLibrary,
                thickness: 0.65f, sortingLayer: "Y_Sorted", sortingOrder: -2, showCenterSigil: false);
            _westExitBarrier.SetActiveImmediate(false);
        }

        private void DisablePreExistingRoamingEnemies()
        {
            if (randomEnemySpawner != null)
            {
                randomEnemySpawner.enabled = false;
                if (randomEnemySpawner.gameObject.activeSelf)
                    randomEnemySpawner.gameObject.SetActive(false);
            }

            RpgEnemyController[] existing = FindObjectsByType<RpgEnemyController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                RpgEnemyController e = existing[i];
                if (e != null && !_welcomeEnemies.Contains(e)) Destroy(e.gameObject);
            }
        }

        private void ClearWelcomeEnemies()
        {
            for (int i = 0; i < _welcomeEnemies.Count; i++)
            {
                RpgEnemyController e = _welcomeEnemies[i];
                if (e != null)
                {
                    e.OnEnemyDefeated -= HandleWelcomeEnemyDefeated;
                    Destroy(e.gameObject);
                }
            }
            _welcomeEnemies.Clear();
        }

        private void SetWestExitLocked(bool locked)
        {
            if (_westExitBarrier != null)
            {
                if (locked) _westExitBarrier.SetActiveImmediate(true);
                else if (_westExitBarrier.IsActive) _westExitBarrier.DissolveWithVfx(assetLibrary, 0.75f);
                else _westExitBarrier.SetActiveImmediate(false);
            }
            if (westExitPortalToMap1A == null) return;
            westExitPortalToMap1A.SetLocked(locked, "Kết giới Kiếm Tràng đang đóng — hãy hoàn thành thử thách trước!");
            Collider2D col = westExitPortalToMap1A.GetComponent<Collider2D>();
            if (col != null) col.enabled = !locked;
        }

        private void CleanupPlayerHooksAndCamera()
        {
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null)
            {
                player.ExternalAttackLocked = false;
                player.ExternalMovementAndRollLocked = false;
                if (player.OnCustomDeathHandler == HandleLocalPlayerDeath)
                    player.OnCustomDeathHandler = null;
            }
            if (_camFollow != null) _camFollow.EndCinematicOverride(6.0f);
            Time.timeScale = 1f;
        }

        private ArenPlayerController ResolvePlayer()
        {
            if (ArenPlayerController.Instance != null) return ArenPlayerController.Instance;
            return FindFirstObjectByType<ArenPlayerController>();
        }

        private Vector3 GetAltarBaseWorldPosition()
        {
            if (pedestalBaseRenderer != null) return pedestalBaseRenderer.transform.position;
            if (swordAltar != null) return swordAltar.transform.position;
            return new Vector3(8.50f, 2.39f, 0f);
        }

        private Vector3 GetSwordHiltWorldPosition()
        {
            if (_swordStandaloneSr != null) return _swordStandaloneSr.transform.position + new Vector3(0f, 0.25f, 0f);
            return GetAltarBaseWorldPosition() + new Vector3(0f, 2.0f, 0f);
        }

        private Rect GetArenaRect()
        {
            return new Rect(
                trialArenaCenter.x - trialArenaSize.x * 0.5f,
                trialArenaCenter.y - trialArenaSize.y * 0.5f,
                trialArenaSize.x,
                trialArenaSize.y);
        }

        private Vector2 ClampPointInsideArena(Vector2 pt, float margin)
        {
            if (_arenaBarrier != null) return _arenaBarrier.ClampInsideOctagon(pt, margin);
            Rect r = GetArenaRect();
            return new Vector2(
                Mathf.Clamp(pt.x, r.xMin + margin, r.xMax - margin),
                Mathf.Clamp(pt.y, r.yMin + margin, r.yMax - margin));
        }

        private void PruneExpiredCircleRecords()
        {
            float now = Time.time;
            for (int i = _recentCircleExpiries.Count - 1; i >= 0; i--)
            {
                if (now >= _recentCircleExpiries[i])
                {
                    _recentCircleExpiries.RemoveAt(i);
                    _recentCircleCenters.RemoveAt(i);
                }
            }
        }

        private bool TryPickSafeSpacedHazardPoint(Vector2 safeLanePoint, out Vector2 result)
        {
            Rect r = GetArenaRect();
            for (int attempt = 0; attempt < 32; attempt++)
            {
                Vector2 cand = new Vector2(
                    UnityEngine.Random.Range(r.xMin + 1.35f, r.xMax - 1.35f),
                    UnityEngine.Random.Range(r.yMin + 1.15f, r.yMax - 1.15f));

                if (_arenaBarrier != null && !_arenaBarrier.IsInsideOctagon(cand, 1.05f)) continue;
                if (Vector2.Distance(cand, safeLanePoint) < guaranteedSafeLaneWidth) continue;

                bool tooClose = false;
                for (int i = 0; i < _recentCircleCenters.Count; i++)
                {
                    if (Vector2.Distance(cand, _recentCircleCenters[i]) < minHazardSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                result = cand;
                return true;
            }
            result = Vector2.zero;
            return false;
        }

        private float PickRowAvoidingSafePoint(float minVal, float maxVal, float safeCoord, float halfSafeMargin)
        {
            for (int i = 0; i < 16; i++)
            {
                float v = UnityEngine.Random.Range(minVal, maxVal);
                if (Mathf.Abs(v - safeCoord) >= halfSafeMargin) return v;
            }
            return (safeCoord - minVal) > (maxVal - safeCoord) ? minVal + 0.4f : maxVal - 0.4f;
        }

        /// <summary>
        /// Strictly clamps mote spawns inside walkable open clearing bounds with >= 1.25u clearance
        /// from northern cliff walls, tree trunks, pedestal, and all stone monoliths!
        /// </summary>
        private bool TryPickSafeMotePoint(Vector2 playerPos, float minDistFromPlayer, List<Vector2> existing, float minDistFromOthers, out Vector2 result)
        {
            Rect r = GetArenaRect();
            float maxSafeY = Mathf.Min(r.yMax - 1.35f, 3.65f); // >= 1.3u below northern cliff/tree line!
            Vector2 pedPos = GetAltarBaseWorldPosition();
            Vector2[] monoliths =
            {
                new Vector2(8.50f, 4.60f),
                new Vector2(6.25f, 3.99f),
                new Vector2(5.15f, 3.08f),
                new Vector2(10.65f, 4.03f),
                new Vector2(11.55f, 3.02f),
                new Vector2(4.95f, 1.85f)
            };

            for (int attempt = 0; attempt < 52; attempt++)
            {
                Vector2 cand = new Vector2(
                    UnityEngine.Random.Range(r.xMin + 1.55f, r.xMax - 1.55f),
                    UnityEngine.Random.Range(r.yMin + 1.35f, maxSafeY));

                if (_arenaBarrier != null && !_arenaBarrier.IsInsideOctagon(cand, 1.35f)) continue;
                if (Vector2.Distance(cand, playerPos) < minDistFromPlayer) continue;
                if (Vector2.Distance(cand, pedPos) < 1.85f) continue;

                bool nearMonolith = false;
                for (int m = 0; m < monoliths.Length; m++)
                {
                    if (Vector2.Distance(cand, monoliths[m]) < 1.45f)
                    {
                        nearMonolith = true;
                        break;
                    }
                }
                if (nearMonolith) continue;
                if (OverlapsSolid(cand, 1.25f)) continue;

                bool conflict = false;
                if (existing != null)
                {
                    for (int i = 0; i < existing.Count; i++)
                    {
                        if (Vector2.Distance(cand, existing[i]) < minDistFromOthers)
                        {
                            conflict = true;
                            break;
                        }
                    }
                }
                if (conflict) continue;

                result = cand;
                return true;
            }
            result = Vector2.zero;
            return false;
        }

        private Vector2 GetDaisCenterWorldPosition()
        {
            if (daisBaseRenderer != null) return daisBaseRenderer.transform.position;
            return new Vector2(8.50f, 2.25f);
        }

        private bool IsValidWelcomeEnemySpawnPoint(
            Vector2 pt, Vector2 playerPos, List<Vector2> chosen, float minPlayerDist, float minSpacing)
        {
            // Strict walkable clearing envelope (well clear of outer forest border & northern cliff)
            if (pt.x < -5.2f || pt.x > 11.8f || pt.y < -4.35f || pt.y > 3.25f) return false;

            // HARD EXCLUSION ZONE: >= 4.65u from octagonal dais center (3.0u dais radius + 1.65u buffer!)
            Vector2 daisCenter = GetDaisCenterWorldPosition();
            if (Vector2.Distance(pt, daisCenter) < WelcomePedestalExclusionRadius) return false;
            if (Vector2.Distance(pt, (Vector2)GetAltarBaseWorldPosition()) < WelcomePedestalExclusionRadius) return false;

            // HARD EXCLUSION ZONE around all 5 shrine monoliths & West RootStone
            Vector2[] monoliths =
            {
                new Vector2(8.50f, 4.60f),
                new Vector2(6.25f, 3.99f),
                new Vector2(5.15f, 3.08f),
                new Vector2(10.65f, 4.03f),
                new Vector2(11.55f, 3.02f),
                new Vector2(4.95f, 1.85f)
            };
            for (int m = 0; m < monoliths.Length; m++)
            {
                if (Vector2.Distance(pt, monoliths[m]) < WelcomeMonolithExclusionRadius) return false;
            }

            if (Vector2.Distance(pt, playerPos) < minPlayerDist) return false;

            if (chosen != null)
            {
                for (int i = 0; i < chosen.Count; i++)
                {
                    if (Vector2.Distance(pt, chosen[i]) < minSpacing) return false;
                }
            }

            // Physics2D solid-collider check (trees, cliff walls, boulders, pedestal, monoliths)
            if (OverlapsSolid(pt, 0.85f)) return false;

            return true;
        }

        private List<Vector2> PickFourWelcomeEmergePositions(Vector2 playerPos)
        {
            List<Vector2> chosen = new List<Vector2>(WelcomeTotalEnemyCount);

            // Tier 1: Well-spaced open-meadow slots (all >= 5.3u from dais center (8.5, 2.25)!)
            // Slot #4 = western open-meadow perch for ranged Mắt Tinh Thể (clearly telegraphs bolts!)
            Vector2[] preferred =
            {
                new Vector2(2.15f,  1.35f),
                new Vector2(2.75f, -2.75f),
                new Vector2(-1.65f, -0.65f),
                new Vector2(6.20f, -3.45f),
                new Vector2(-3.15f,  1.45f)
            };

            // Tier 3 deterministic open-meadow fallback pool (all strictly outside dais exclusion zone!)
            Vector2[] meadowFallbacks =
            {
                new Vector2(0.45f,  1.65f),
                new Vector2(-2.90f,  1.15f),
                new Vector2(-2.80f, -2.75f),
                new Vector2(0.30f, -3.15f),
                new Vector2(3.60f, -0.45f),
                new Vector2(4.55f, -3.65f),
                new Vector2(-0.65f,  2.25f),
                new Vector2(1.45f, -1.15f)
            };

            for (int i = 0; i < WelcomeTotalEnemyCount; i++)
            {
                Vector2 pt = preferred[i];
                bool found = IsValidWelcomeEnemySpawnPoint(pt, playerPos, chosen, minWelcomeSpawnDistFromPlayer, 2.6f);

                // Tier 2: Random open-meadow sampling with full dais + monolith + solid exclusion
                if (!found)
                {
                    for (int attempt = 0; attempt < 64; attempt++)
                    {
                        Vector2 cand = new Vector2(
                            UnityEngine.Random.Range(-4.6f, 9.2f),
                            UnityEngine.Random.Range(-4.0f, 2.8f));
                        if (IsValidWelcomeEnemySpawnPoint(cand, playerPos, chosen, minWelcomeSpawnDistFromPlayer, 2.6f))
                        {
                            pt = cand;
                            found = true;
                            break;
                        }
                    }
                }

                // Tier 3: Deterministic open-meadow fallback (may relax player distance to 2.6u, NEVER relaxes pedestal exclusion or solid check!)
                if (!found)
                {
                    for (int f = 0; f < meadowFallbacks.Length; f++)
                    {
                        if (IsValidWelcomeEnemySpawnPoint(meadowFallbacks[f], playerPos, chosen, 2.6f, 2.0f))
                        {
                            pt = meadowFallbacks[f];
                            found = true;
                            break;
                        }
                    }
                }

                // Ultimate deterministic safe meadow point (strictly outside dais & solid colliders)
                if (!found)
                {
                    for (int f = 0; f < meadowFallbacks.Length; f++)
                    {
                        if (IsValidWelcomeEnemySpawnPoint(meadowFallbacks[f], playerPos, chosen, 0f, 1.4f))
                        {
                            pt = meadowFallbacks[f];
                            found = true;
                            break;
                        }
                    }
                }

                chosen.Add(pt);
            }
            return chosen;
        }

        private bool OverlapsSolid(Vector2 point, float radius)
        {
            ContactFilter2D filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            int hits = Physics2D.OverlapCircle(point + new Vector2(0f, 0.22f), radius, filter, _overlapBuf);
            for (int i = 0; i < hits; i++)
            {
                Collider2D col = _overlapBuf[i];
                if (col != null && !col.isTrigger)
                {
                    if (ArenPlayerController.Instance != null && col.gameObject == ArenPlayerController.Instance.gameObject)
                        continue;
                    return true;
                }
            }
            return false;
        }

        // =========================================================================
        // Procedural Audio Feedback (Routed through GameAudioManager)
        // =========================================================================

        private void BuildRuntimeAudioClips()
        {
            _sfxMoteChime = BuildChimeClip("Map1B_MoteChime", 0.30f, 783.99f, 1174.66f, 0.55f);
            _sfxResonanceChime = BuildChimeClip("Map1B_SwordResonance", 0.44f, 523.25f, 1046.50f, 0.68f);
            _sfxMissClank = BuildNoiseToneClip("Map1B_MissClank", 0.16f, 165f, 110f, 0.52f);
            _sfxBarrierLock = BuildNoiseToneClip("Map1B_BarrierLock", 0.38f, 190f, 88f, 0.60f);
            _sfxBarrierUnlock = BuildChimeClip("Map1B_BarrierUnlock", 0.56f, 440f, 880f, 0.64f);
            _sfxHazardBlast = BuildNoiseToneClip("Map1B_HazardBlast", 0.24f, 210f, 72f, 0.52f);
            _sfxPurifyWave = BuildChimeClip("Map1B_PurifyWave", 0.90f, 392f, 1174.66f, 0.75f);
            _sfxSurgeWarn = BuildChimeClip("Map1B_SurgeWarn", 0.26f, 622.25f, 932.33f, 0.64f);
            _sfxSocketCrack = BuildNoiseToneClip("Map1B_SocketCrack", 0.58f, 138f, 52f, 0.74f);
            _sfxHealChime = BuildChimeClip("Map1B_PurifyHeal", 0.64f, 587.33f, 1318.51f, 0.68f);
        }

        private void PlaySfx(AudioClip clip, float vol, float pitchMin, float pitchMax)
        {
            if (clip == null) return;
            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.PlayClipOneShot(clip, vol, pitchMin, pitchMax);
            }
        }

        private static AudioClip BuildChimeClip(string clipName, float dur, float hzA, float hzB, float amp)
        {
            const int sr = 22050;
            int n = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = (1f - Mathf.Exp(-t / 0.008f)) * Mathf.Exp(-t / (dur * 0.34f));
                float w = Mathf.Sin(6.283185f * hzA * t) * 0.58f
                        + Mathf.Sin(6.283185f * hzB * t) * 0.30f
                        + Mathf.Sin(6.283185f * hzB * 1.5f * t) * 0.12f;
                buf[i] = Mathf.Clamp(w * env * amp, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(clipName, n, 1, sr, false);
            clip.SetData(buf, 0);
            return clip;
        }

        private static AudioClip BuildNoiseToneClip(string clipName, float dur, float startHz, float endHz, float amp)
        {
            const int sr = 22050;
            int n = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
            float[] buf = new float[n];
            float phase = 0f;
            uint seed = 1337u;
            for (int i = 0; i < n; i++)
            {
                float frac = i / (float)n;
                float env = Mathf.Min(1f, frac * 24f) * Mathf.Pow(1f - frac, 2.1f);
                float freq = Mathf.Lerp(startHz, endHz, frac);
                phase += (6.283185f * freq) / sr;
                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed & 0xFFFF) / 32768f) - 1f;
                float s = Mathf.Sin(phase) * 0.68f + noise * 0.24f;
                buf[i] = Mathf.Clamp(s * env * amp, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(clipName, n, 1, sr, false);
            clip.SetData(buf, 0);
            return clip;
        }

        private static void DestroyAudioClip(ref AudioClip clip)
        {
            if (clip != null)
            {
                Destroy(clip);
                clip = null;
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.75f, 0.25f, 0.95f, 0.65f);
            Gizmos.DrawWireCube(new Vector3(trialArenaCenter.x, trialArenaCenter.y, 0f), new Vector3(trialArenaSize.x, trialArenaSize.y, 0.05f));
            Gizmos.color = new Color(0.35f, 0.98f, 0.85f, 0.85f);
            Gizmos.DrawWireSphere(new Vector3(retryRespawnPosition.x, retryRespawnPosition.y, 0f), 0.45f);
        }
#endif
    }
}
