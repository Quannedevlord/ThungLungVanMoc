using System.Collections;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems.MiniBoss
{
    /// <summary>
    /// Chapter 1 Seamless Wide-Field Mini-Boss: Chiến Lang Hắc Sương (Map1B_SwordGlade).
    /// - Triggered by Trinh sát Sylvi's side quest ('Dấu Hiệu Lạ Ở Đài Kiếm') once HasSword &amp;&amp; Map1BCleared,
    ///   when Aren approaches Đài Kiếm (8.5, 2.55).
    /// - Plays a dramatic ~4.45s cinematic surprise reveal (letterbox bars, violet edge vignette, camera glide/zoom,
    ///   wide-field Map1BMistBarrier lock, purple crystal emergence, full 6-frame signature howl with skyward hold &amp;
    ///   canyon-reverb direwolf WAV, nameplate card, snarl + dramatic telegraph lunge stopping 2.4u before Aren!)
    ///   and a crisp ~1.50s fast retry reveal after death.
    /// - Real multi-layered pre-rendered direwolf WAVs (zero cartoon sine chirps!), 5 animated attacks, Phase 2 surge,
    ///   strict no-retreat mist lock, and 1-time exclusive Bộ Hộ Vệ Mộc Khê + unsellable Nhẫn Nanh Hắc Sương drops.
    /// Strictly Unity 6.3 LTS safe: zero ??/??= on UnityEngine.Object, 9-axis TwoConstants + StopEmittingAndClear,
    /// lazy MPB, raycastTarget = false on cutscene UI, Time.timeScale = 1f guaranteed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShadowFangMiniBossController : MonoBehaviour
    {
        public const string MiniBossId = "miniboss_1b_shadow_fang";
        public const string DisplayTitle = "Chiến Lang Hắc Sương";

        private enum EncounterState { Waiting, Cutscene, Fighting, Dying, Defeated }
        private enum CombatState { Chase, Telegraph, Executing, Recover }
        private enum SkillKind { BiteClaw, ShadowPounce, MistDash, FangWave, Howl }

        public static bool IsEngagedInCombat { get; private set; }
        public static bool IsPlayingCutscene { get; private set; }
        public static bool HasEncounteredOrDefeated { get; private set; }

        [Header("References")]
        [SerializeField] private ShadowFangAssetLibrary library;
        [SerializeField] private Map1BSwordGladeAssetLibrary map1bAssetLibrary;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer shadowRenderer;
        [SerializeField] private SpriteRenderer phase2AuraRenderer;
        [SerializeField] private SpriteRenderer cursedRuneRenderer;
        [SerializeField] private Light2D sanctumLight;
        [SerializeField] private GameObject mistSlimePrefab;

        [Header("Wide-Field Arena & Altar Trigger (Map1B Open Glade)")]
        [SerializeField] private Vector2 altarTriggerPos = new Vector2(8.50f, 2.55f);
        [SerializeField] private float altarTriggerRadius = 4.10f;
        [SerializeField] private Vector2 spawnLandingPos = new Vector2(6.60f, -0.35f);
        [SerializeField] private Vector2 arenaCenter = new Vector2(2.60f, -0.85f);
        [SerializeField] private Vector2 arenaSize = new Vector2(21.20f, 10.60f);
        [SerializeField] private float arenaChamfer = 2.20f;
        [SerializeField] private Vector2 westExitSealCenter = new Vector2(-16.55f, -1.50f);
        [SerializeField] private float westExitSealLength = 3.10f;

        [Header("Tuning (Balanced for Chapter 1 Mid-Late Lv 5-8)")]
        [SerializeField] private int maxHp = 820;
        [SerializeField] private float moveSpeed = 3.35f;

        private ShadowFangVisuals _visuals;
        private ShadowFangMiniBossHud _hud;
        private Collider2D _hurtboxCollider;
        private Map1BMistBarrier _arenaBarrier;
        private Map1BMistBarrier _westExitBarrier;
        private bool _barriersBuilt;

        private EncounterState _encounterState = EncounterState.Waiting;
        private CombatState _combatState = CombatState.Chase;
        private int _currentHp;
        private bool _phase2;
        private bool _hasAttemptedOnce;
        private float _stateTimer;
        private float _globalCd;
        private float _pounceCd;
        private float _dashCd;
        private float _waveCd;
        private float _howlCd = 5f;
        private SkillKind _activeSkill;
        private Vector2 _lockedAimDir = Vector2.left;
        private Vector2 _pounceStartPos;
        private Vector2 _pounceTargetPos;
        private Vector2 _dashStartPos;
        private Vector2 _dashEndPos;
        private bool _didSkillImpact;
        private bool _phase2HowlTriggered;
        private bool _lootDropped;
        private float _runePulsePhase;
        private Coroutine _cutsceneRoutine;
        private Coroutine _deathRoutine;

        // Cinematic letterbox / violet vignette / nameplate overlay (raycastTarget = false on ALL!)
        private Canvas _cinematicCanvas;
        private RectTransform _topBarRt;
        private RectTransform _botBarRt;
        private Image _vignetteImg;
        private CanvasGroup _nameplateGroup;
        private readonly List<RpgEnemyController> _pausedRoamingEnemies = new List<RpgEnemyController>();

        private readonly List<RpgEnemyController> _summonedMinions = new List<RpgEnemyController>();
        private readonly List<GameObject> _activeTelegraphs = new List<GameObject>();

        private static AudioSource _sfxSource;
        private static float _lastSfxUnscaled = -10f;
        private static int _recentVoiceCount;
        private static float _voiceWindowStart;
        private static Sprite _telegraphDiscSprite;
        private static Sprite _telegraphLineSprite;
        private static Sprite _whiteSprite;
        private static Sprite _vignetteSprite;
        private static Sprite _eyeGlintSprite;
        private static Material _sharedBurstParticleMat;

        public bool IsDead => _encounterState == EncounterState.Dying || _encounterState == EncounterState.Defeated;
        public bool CanReceiveDamage => _encounterState == EncounterState.Fighting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsEngagedInCombat = false;
            IsPlayingCutscene = false;
            HasEncounteredOrDefeated = false;
            _sfxSource = null;
            _lastSfxUnscaled = -10f;
            _recentVoiceCount = 0;
            _voiceWindowStart = 0f;
            _telegraphDiscSprite = null;
            _telegraphLineSprite = null;
            _whiteSprite = null;
            _vignetteSprite = null;
            _eyeGlintSprite = null;
            _sharedBurstParticleMat = null;
        }

        public void ConfigureWideFieldArena(
            ShadowFangAssetLibrary lib,
            Map1BSwordGladeAssetLibrary map1bLib,
            SpriteRenderer bodySr,
            SpriteRenderer shadowSr,
            SpriteRenderer p2AuraSr,
            SpriteRenderer runeSr,
            Light2D light2d,
            GameObject slimePrefab,
            Vector2 triggerPos,
            Vector2 landingPos,
            Vector2 center,
            Vector2 size,
            float chamfer,
            Vector2 westSealCenter,
            float westSealLen)
        {
            library = lib;
            map1bAssetLibrary = map1bLib;
            bodyRenderer = bodySr;
            shadowRenderer = shadowSr;
            phase2AuraRenderer = p2AuraSr;
            cursedRuneRenderer = runeSr;
            sanctumLight = light2d;
            mistSlimePrefab = slimePrefab;
            altarTriggerPos = triggerPos;
            spawnLandingPos = landingPos;
            arenaCenter = center;
            arenaSize = size;
            arenaChamfer = chamfer;
            westExitSealCenter = westSealCenter;
            westExitSealLength = westSealLen;
        }

        private void Awake()
        {
            if (library == null || library.sfxIntroHowl == null)
            {
                ShadowFangAssetLibrary loaded = Resources.Load<ShadowFangAssetLibrary>("ShadowFangAssetLibrary");
                if (loaded != null) library = loaded;
            }
            if (map1bAssetLibrary == null) map1bAssetLibrary = Resources.Load<Map1BSwordGladeAssetLibrary>("Map1BSwordGladeAssetLibrary");
            if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
            if (bodyRenderer != null)
            {
                bodyRenderer.sortingLayerName = "Y_Sorted";
                bodyRenderer.sortingOrder = 2;
            }
            _hurtboxCollider = GetComponent<Collider2D>();

            if (!TryGetComponent<ShadowFangVisuals>(out _visuals))
                _visuals = gameObject.AddComponent<ShadowFangVisuals>();
            _visuals.Initialize(library, bodyRenderer, shadowRenderer, phase2AuraRenderer);

            EnsureHud();
            _currentHp = maxHp;
            EnsureAudioSource();
        }

        private void EnsureHud()
        {
            if (_hud != null) return;
            _hud = GetComponent<ShadowFangMiniBossHud>();
            if (_hud == null) _hud = gameObject.AddComponent<ShadowFangMiniBossHud>();
        }

        private void Start()
        {
            if (!Application.isPlaying) return;

            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsMiniBossDefeated(MiniBossId))
            {
                _encounterState = EncounterState.Defeated;
                HasEncounteredOrDefeated = true;
                SetMiniBossVisible(false);
                SetRuneAndLightVisible(false, 0f);
                return;
            }

            _encounterState = EncounterState.Waiting;
            transform.position = new Vector3(spawnLandingPos.x, spawnLandingPos.y, 0f);
            SetMiniBossVisible(false);
            SetRuneAndLightVisible(false, 0f);
            EnsureRuntimeBarriers();
            if (_arenaBarrier != null) _arenaBarrier.SetActiveImmediate(false);
            if (_westExitBarrier != null) _westExitBarrier.SetActiveImmediate(false);
        }

        private void OnDisable() => CleanupOnUnloadOrDisable();
        private void OnDestroy() => CleanupOnUnloadOrDisable();

        private void CleanupOnUnloadOrDisable()
        {
            if (IsEngagedInCombat || IsPlayingCutscene)
            {
                IsEngagedInCombat = false;
                IsPlayingCutscene = false;
                if (_hud != null) _hud.Hide();
            }
            HideCinematicOverlayImmediate();
            ResumePausedRoamingEnemies();
            if (GameAudioManager.Instance != null) GameAudioManager.Instance.ClearBgmDuckImmediate();

            if (Mathf.Abs(Time.timeScale - 1f) > 0.01f && !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen && !Map1AEconomyHud.IsOpen)
                Time.timeScale = 1f;

            ArenPlayerController p = ArenPlayerController.Instance;
            if (p != null)
            {
                p.ExternalMovementAndRollLocked = false;
                p.ExternalAttackLocked = false;
            }
            CameraFollow2D cam = FindFirstObjectByType<CameraFollow2D>();
            if (cam != null) cam.SnapEndCinematicOverride();
            ClearTelegraphs();
        }

        private void EnsureRuntimeBarriers()
        {
            if (_barriersBuilt) return;
            _barriersBuilt = true;
            if (map1bAssetLibrary == null)
                map1bAssetLibrary = Resources.Load<Map1BSwordGladeAssetLibrary>("Map1BSwordGladeAssetLibrary");

            GameObject arenaGo = new GameObject("ShadowFang_WideField_MistBarrier");
            _arenaBarrier = arenaGo.AddComponent<Map1BMistBarrier>();
            _arenaBarrier.BuildChamferedOctagonArena(arenaCenter, arenaSize, arenaChamfer, map1bAssetLibrary, 0.58f);
            _arenaBarrier.SetActiveImmediate(false);

            GameObject westGo = new GameObject("ShadowFang_WestExit_MistBarrier");
            _westExitBarrier = westGo.AddComponent<Map1BMistBarrier>();
            _westExitBarrier.BuildCorridorRootSeal(westExitSealCenter, westExitSealLength, vertical: true, map1bAssetLibrary, 0.72f, "Y_Sorted", -2, true);
            _westExitBarrier.SetActiveImmediate(false);
        }

        private void SetMiniBossVisible(bool visible)
        {
            if (bodyRenderer != null) bodyRenderer.enabled = visible;
            if (shadowRenderer != null) shadowRenderer.enabled = visible;
            if (phase2AuraRenderer != null) phase2AuraRenderer.enabled = visible && _phase2;
            if (_hurtboxCollider != null) _hurtboxCollider.enabled = visible;
        }

        private void SetRuneAndLightVisible(bool visible, float intensity)
        {
            if (cursedRuneRenderer != null)
            {
                cursedRuneRenderer.enabled = visible;
                if (visible)
                {
                    cursedRuneRenderer.transform.position = new Vector3(spawnLandingPos.x, spawnLandingPos.y, 0f);
                    Color c = cursedRuneRenderer.color;
                    c.a = Mathf.Clamp01(intensity);
                    cursedRuneRenderer.color = c;
                }
            }
            if (sanctumLight != null)
            {
                sanctumLight.transform.position = new Vector3(spawnLandingPos.x, spawnLandingPos.y + 0.45f, 0f);
                sanctumLight.enabled = visible && intensity > 0.01f;
                sanctumLight.intensity = intensity * 0.60f;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || _encounterState == EncounterState.Defeated) return;

            if (_encounterState == EncounterState.Waiting)
            {
                CheckAltarSurpriseTrigger();
                return;
            }

            if (_encounterState == EncounterState.Cutscene || _encounterState == EncounterState.Dying)
            {
                float dtStep = _encounterState == EncounterState.Cutscene ? Time.unscaledDeltaTime : Time.deltaTime;
                if (_visuals != null && bodyRenderer != null && bodyRenderer.enabled)
                    _visuals.Tick(dtStep, _phase2 ? 1.18f : 1f);
                PulseCursedRune(dtStep);
                return;
            }

            // === FIGHTING ===
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead)
            {
                ResetEncounterAfterPlayerDeath();
                return;
            }

            float dt = Time.deltaTime;
            float tempo = _phase2 ? 1.18f : 1.0f;
            if (_visuals != null) _visuals.Tick(dt, tempo);
            PulseCursedRune(dt);

            if (_globalCd > 0f) _globalCd -= dt;
            if (_pounceCd > 0f) _pounceCd -= dt;
            if (_dashCd > 0f) _dashCd -= dt;
            if (_waveCd > 0f) _waveCd -= dt;
            if (_howlCd > 0f) _howlCd -= dt;

            for (int i = _summonedMinions.Count - 1; i >= 0; i--)
            {
                if (_summonedMinions[i] == null || _summonedMinions[i].IsDead)
                    _summonedMinions.RemoveAt(i);
            }

            TickCombatState(player, dt);
            ClampTransformInsideArena();
        }

        private void PulseCursedRune(float dt)
        {
            if (cursedRuneRenderer == null || !cursedRuneRenderer.enabled) return;
            _runePulsePhase += dt * (_phase2 ? 4.4f : 2.6f);
            float a = 0.64f + 0.24f * Mathf.Sin(_runePulsePhase);
            cursedRuneRenderer.color = _phase2
                ? new Color(0.98f, 0.54f, 1.0f, a)
                : new Color(0.88f, 0.66f, 1.0f, a);
        }

        private void CheckAltarSurpriseTrigger()
        {
            if (!PlayerProgressState.HasInstance) return;
            PlayerProgressState stats = PlayerProgressState.Instance;
            if (!stats.HasSword || !stats.Map1BCleared || stats.IsMiniBossDefeated(MiniBossId)) return;
            if (!QuestSystem.HasInstance || !QuestSystem.Instance.IsQuestActive(QuestSystem.QuestSideAltarAnomaly)) return;
            if (Map1BSwordGladeController.IsActiveTrialLockingCampfire) return;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen ||
                Map1AEconomyHud.IsOpen || IntroCutsceneController.IsPlaying || SwordPullCutsceneController.IsPlaying)
                return;

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead) return;

            if (Vector2.Distance(player.transform.position, altarTriggerPos) <= altarTriggerRadius)
            {
                if (_cutsceneRoutine != null) StopCoroutine(_cutsceneRoutine);
                _cutsceneRoutine = StartCoroutine(PlaySurpriseCutsceneRoutine(player, _hasAttemptedOnce));
            }
        }

        // =========================================================================
        // CINEMATIC SURPRISE INTRO CUTSCENE (~4.45s First Time | ~1.50s Fast Retry)
        // =========================================================================
        private IEnumerator PlaySurpriseCutsceneRoutine(ArenPlayerController player, bool isRetry)
        {
            _encounterState = EncounterState.Cutscene;
            IsEngagedInCombat = true;
            IsPlayingCutscene = true;
            HasEncounteredOrDefeated = true;
            EnsureRuntimeBarriers();
            EnsureCinematicOverlayUi();
            PauseNonMiniBossRoamingEnemies();

            Chapter1QuestDriver.NotifyShadowFangEncounterStarted();

            if (player != null)
            {
                player.ExternalMovementAndRollLocked = true;
                player.ExternalAttackLocked = true;
                player.StopImmediateMovement();
                Rigidbody2D prb = player.GetComponent<Rigidbody2D>();
                if (prb != null) prb.linearVelocity = Vector2.zero;
            }

            CameraFollow2D cam = FindFirstObjectByType<CameraFollow2D>();
            CombatFeelManager cfm = CombatFeelManager.Instance;
            Vector2 runePos = ClampPointInsideArena(spawnLandingPos, 1.4f);
            Vector2 playerSafePos = ClampPointInsideArena(new Vector2(runePos.x - 4.85f, runePos.y - 0.15f), 1.2f);

            try
            {
                if (!isRetry)
                {
                    // --- 0.00–0.45s: AMBUSH SNAP (Letterbox + Violet Vignette + Step Aren to Safe Standoff) ---
                    Vector3 pStart = player != null ? player.transform.position : (Vector3)playerSafePos;
                    Vector3 pEnd = new Vector3(playerSafePos.x, playerSafePos.y, pStart.z);
                    SetCinematicBarsAndVignette(0f, 0f, 0f);
                    if (_cinematicCanvas != null) _cinematicCanvas.enabled = true;

                    float t0 = 0f;
                    const float dur0 = 0.45f;
                    while (t0 < dur0)
                    {
                        t0 += Time.unscaledDeltaTime;
                        float u = Mathf.Clamp01(t0 / dur0);
                        float ease = u * u * (3f - 2f * u);
                        SetCinematicBarsAndVignette(ease, ease * 0.65f, 0f);
                        if (player != null) player.transform.position = Vector3.Lerp(pStart, pEnd, ease);
                        yield return null;
                    }
                    if (player != null) player.transform.position = pEnd;

                    // --- 0.45–1.30s: MIST LOCK & CAMERA GLIDE (Zoom in ~18%, Seal All Exits, Pulse Rune, Low Growl Prelude) ---
                    if (cam != null)
                        cam.BeginCinematicOverride(new Vector3(runePos.x + 0.35f, runePos.y + 0.45f, 0f), 0.82f, 3.8f);

                    if (_arenaBarrier != null) _arenaBarrier.SetActiveImmediate(true);
                    if (_westExitBarrier != null) _westExitBarrier.SetActiveImmediate(true);
                    if (cfm != null) cfm.TriggerCameraShake(Vector2.down, 0.085f, 0.30f);
                    PlayDirewolfClip(GetClipGrowl(), 0.52f, pitch: 0.90f, bypassCooldown: true);

                    float t1 = 0f;
                    const float dur1 = 0.85f;
                    while (t1 < dur1)
                    {
                        t1 += Time.unscaledDeltaTime;
                        float u = Mathf.Clamp01(t1 / dur1);
                        SetRuneAndLightVisible(true, Mathf.Lerp(0.15f, 1.0f, u));
                        SetCinematicBarsAndVignette(1f, Mathf.Lerp(0.65f, 0.88f, u), 0f);
                        yield return null;
                    }

                    // --- 1.30–1.95s: SHADOW EMERGENCE (Purple Mist & Crystal Eruption + MistDash Materialize + Heavy Slam) ---
                    Vector3 spawnWorld = new Vector3(runePos.x, runePos.y, 0f);
                    transform.position = spawnWorld;
                    SpawnShadowCrystalEruption(spawnWorld);
                    if (library != null && library.vfxSlamBurst != null)
                        SpawnVfxOverlay(library.vfxSlamBurst, spawnWorld + new Vector3(0f, 0.30f, 0f), 0f, 2.45f, 0.52f, new Color(0.86f, 0.44f, 1.0f, 0.96f));
                    if (library != null && library.vfxMistWispOrb != null)
                    {
                        for (int w = 0; w < 4; w++)
                        {
                            float ang = w * 90f * Mathf.Deg2Rad;
                            Vector3 wp = spawnWorld + new Vector3(Mathf.Cos(ang) * 0.95f, 0.35f + (w % 2) * 0.35f, 0f);
                            SpawnVfxOverlay(library.vfxMistWispOrb, wp, 0f, 1.25f, 0.55f, new Color(0.76f, 0.38f, 1.0f, 0.86f));
                        }
                    }

                    PlayDirewolfClip(GetClipMistDash(), 0.78f, bypassCooldown: true);
                    if (cfm != null) cfm.TriggerCameraShake(Vector2.down, 0.17f, 0.28f);

                    SetMiniBossVisible(true);
                    if (_visuals != null)
                    {
                        _visuals.SetFacing(Vector2.left);
                        _visuals.SetAlpha(0.15f);
                    }

                    float t2 = 0f;
                    const float dur2 = 0.65f;
                    Sprite[] matFrames = library != null ? library.mistDash6 : null;
                    bool slamPlayed = false;
                    while (t2 < dur2)
                    {
                        t2 += Time.unscaledDeltaTime;
                        float u = Mathf.Clamp01(t2 / dur2);
                        if (_visuals != null)
                        {
                            _visuals.SetAlpha(Mathf.Clamp01(u * 1.45f));
                            if (matFrames != null && matFrames.Length > 0)
                            {
                                int fi = Mathf.Clamp(Mathf.FloorToInt(u * matFrames.Length), 0, matFrames.Length - 1);
                                _visuals.SetForcedFrame(matFrames[fi], flipX: true);
                            }
                        }
                        if (!slamPlayed && u >= 0.72f)
                        {
                            slamPlayed = true;
                            PlayDirewolfClip(GetClipPounceSlam(), 0.82f, bypassCooldown: true);
                            if (cfm != null) cfm.TriggerCameraShake(Vector2.down, 0.15f, 0.20f);
                        }
                        yield return null;
                    }
                    if (_visuals != null) _visuals.SetAlpha(1f);

                    // --- 1.95–3.35s: SIGNATURE HOWL (All 6 frames of howl6 facing LEFT, ~0.85s skyward hold, Shockwave + Nameplate!) ---
                    if (bodyRenderer != null) { bodyRenderer.enabled = true; bodyRenderer.sortingLayerName = "Y_Sorted"; bodyRenderer.sortingOrder = 2; }
                    if (GameAudioManager.Instance != null) GameAudioManager.Instance.DuckBgmTemporary(0.34f, 2.35f);
                    PlayDirewolfClip(GetClipIntroHowl(), 0.98f, pitch: 1.0f, bypassCooldown: true);
                    SpawnHowlShockwave(spawnWorld + new Vector3(0f, 0.45f, 0f));
                    SpawnDorsalAmethystFlames(spawnWorld + new Vector3(0f, 0.75f, 0f));
                    if (cfm != null) cfm.TriggerCameraShake(Vector2.up, 0.11f, 0.95f);

                    Sprite[] howlFrames = library != null ? library.howl6 : null;
                    float t3 = 0f;
                    const float dur3 = 1.40f;
                    bool secondRingFired = false;
                    while (t3 < dur3)
                    {
                        t3 += Time.unscaledDeltaTime;
                        float u = Mathf.Clamp01(t3 / dur3);

                        // Explicit frame schedule hitting ALL 6 howl frames with ~0.85s skyward sustain on peak frames 2..4!
                        if (_visuals != null && howlFrames != null && howlFrames.Length >= 6)
                        {
                            int fi;
                            if (t3 < 0.16f) fi = 0;
                            else if (t3 < 0.30f) fi = 1;
                            else if (t3 < 0.58f) fi = 2;
                            else if (t3 < 0.90f) fi = 3;
                            else if (t3 < 1.18f) fi = 4;
                            else fi = 5;
                            _visuals.SetForcedFrame(howlFrames[fi], flipX: true);
                        }

                        if (!secondRingFired && t3 >= 0.48f)
                        {
                            secondRingFired = true;
                            SpawnHowlShockwave(spawnWorld + new Vector3(0f, 0.55f, 0f));
                        }

                        float cardAlpha = t3 < 0.25f ? Mathf.Clamp01(t3 / 0.25f) : (t3 > dur3 - 0.22f ? Mathf.Clamp01((dur3 - t3) / 0.22f) : 1f);
                        SetCinematicBarsAndVignette(1f, 0.92f, cardAlpha);
                        yield return null;
                    }

                    // --- 3.35–4.15s: SNARL & TELEGRAPH LUNGE TOWARD AREN (Stopping ~2.4u in front safely!) ---
                    PlayDirewolfClip(GetClipGrowl(), 0.85f, pitch: 1.05f, bypassCooldown: true);
                    SpawnLavenderEyeGlint(transform.position + new Vector3(-0.32f, 0.82f, 0f));

                    Vector2 lungeStart = transform.position;
                    Vector2 playerCurr = player != null ? (Vector2)player.transform.position : playerSafePos;
                    Vector2 toAren = (playerCurr - lungeStart);
                    float distToAren = toAren.magnitude;
                    Vector2 lungeDir = distToAren > 0.01f ? toAren / distToAren : Vector2.left;
                    float desiredLeap = Mathf.Clamp(distToAren - 2.40f, 1.25f, 2.35f);
                    Vector2 lungeLand = ClampPointInsideArena(lungeStart + lungeDir * desiredLeap, 1.0f);

                    // Brief crimson-violet lunge telegraph flash
                    SpawnTelegraphLine(lungeStart, lungeLand, 1.05f, 0.42f, new Color(0.95f, 0.26f, 0.52f, 0.55f));
                    if (cam != null)
                        cam.UpdateCinematicOverride(Vector3.Lerp((Vector3)playerCurr, (Vector3)lungeLand, 0.5f), 0.92f, 4.8f);

                    Sprite[] pounceFrames = library != null ? library.pounce6 : null;
                    // Coil beat (0.28s)
                    float tc = 0f;
                    while (tc < 0.28f)
                    {
                        tc += Time.unscaledDeltaTime;
                        if (_visuals != null && pounceFrames != null && pounceFrames.Length >= 2)
                            _visuals.SetForcedFrame(tc < 0.14f ? pounceFrames[0] : pounceFrames[1], flipX: lungeDir.x < 0f);
                        SetCinematicBarsAndVignette(1f, 0.80f, 0f);
                        yield return null;
                    }

                    // Dramatic leap stopping ~2.4u short of Aren (0.34s)
                    PlayDirewolfClip(GetClipMistDash(), 0.72f, pitch: 1.06f, bypassCooldown: true);
                    float tl = 0f;
                    const float leapDur = 0.34f;
                    while (tl < leapDur)
                    {
                        tl += Time.unscaledDeltaTime;
                        float u = Mathf.Clamp01(tl / leapDur);
                        float arc = Mathf.Sin(u * Mathf.PI) * 1.15f;
                        Vector2 g = Vector2.Lerp(lungeStart, lungeLand, u);
                        transform.position = new Vector3(g.x, g.y + arc, 0f);
                        if (_visuals != null && pounceFrames != null && pounceFrames.Length >= 6)
                        {
                            int fi = Mathf.Clamp(2 + Mathf.FloorToInt(u * 4f), 2, 5);
                            _visuals.SetForcedFrame(pounceFrames[fi], flipX: lungeDir.x < 0f);
                        }
                        yield return null;
                    }
                    transform.position = new Vector3(lungeLand.x, lungeLand.y, 0f);
                    PlayDirewolfClip(GetClipPounceSlam(), 0.90f, bypassCooldown: true);
                    if (cfm != null)
                    {
                        cfm.TriggerCameraShake(Vector2.down, 0.18f, 0.22f);
                        cfm.SpawnDustBurst(transform.position + new Vector3(0f, 0.08f, 0f), -lungeDir, count: 8, sizeMult: 1.15f);
                    }
                    if (library != null && library.vfxSlamBurst != null)
                        SpawnVfxOverlay(library.vfxSlamBurst, transform.position + new Vector3(0f, 0.22f, 0f), 0f, 2.0f, 0.38f, new Color(0.86f, 0.48f, 1.0f, 0.92f));
                    ClearTelegraphs();
                    yield return WaitRealtimeSafe(0.18f);

                    // --- 4.15–4.50s: HAND-OFF (Retract Bars + Return Camera + Restore HUD + 0.65s Grace i-frames!) ---
                    if (cam != null) cam.EndCinematicOverride(5.8f);
                    float t4 = 0f;
                    const float dur4 = 0.35f;
                    while (t4 < dur4)
                    {
                        t4 += Time.unscaledDeltaTime;
                        float u = 1f - Mathf.Clamp01(t4 / dur4);
                        SetCinematicBarsAndVignette(u, u * 0.70f, 0f);
                        yield return null;
                    }
                    HideCinematicOverlayImmediate();
                }
                else
                {
                    // === FAST DEATH-RETRY RE-ENTRY (~1.50s) ===
                    if (player != null)
                    {
                        Vector2 safeRetryPos = ClampPointInsideArena(player.transform.position, 1.25f);
                        if (Vector2.Distance(safeRetryPos, runePos) < 3.4f)
                            safeRetryPos = ClampPointInsideArena(new Vector2(runePos.x - 4.2f, runePos.y), 1.2f);
                        player.transform.position = new Vector3(safeRetryPos.x, safeRetryPos.y, player.transform.position.z);
                    }

                    if (_arenaBarrier != null) _arenaBarrier.SetActiveImmediate(true);
                    if (_westExitBarrier != null) _westExitBarrier.SetActiveImmediate(true);
                    SetRuneAndLightVisible(true, 0.92f);

                    Vector3 spawnWorld = new Vector3(runePos.x, runePos.y, 0f);
                    transform.position = spawnWorld;
                    SetMiniBossVisible(true);
                    SpawnShadowCrystalEruption(spawnWorld);
                    SpawnHowlShockwave(spawnWorld + new Vector3(0f, 0.45f, 0f));
                    PlayDirewolfClip(GetClipGrowl(), 0.86f, pitch: 0.96f, bypassCooldown: true);
                    if (cfm != null) cfm.TriggerCameraShake(Vector2.down, 0.14f, 0.24f);

                    Sprite[] howlFrames = library != null ? library.howl6 : null;
                    Sprite[] pounceFrames = library != null ? library.pounce6 : null;
                    float tr = 0f;
                    const float retryDur = 1.45f;
                    while (tr < retryDur)
                    {
                        tr += Time.unscaledDeltaTime;
                        if (_visuals != null)
                        {
                            _visuals.SetAlpha(1f);
                            if (tr < 0.95f && howlFrames != null && howlFrames.Length >= 6)
                            {
                                int fi = Mathf.Clamp(Mathf.FloorToInt((tr / 0.95f) * 6f), 0, 5);
                                _visuals.SetForcedFrame(howlFrames[fi], flipX: true);
                            }
                            else if (pounceFrames != null && pounceFrames.Length > 0)
                            {
                                _visuals.SetForcedFrame(pounceFrames[0], flipX: true);
                            }
                        }
                        yield return null;
                    }
                }
            }
            finally
            {
                if (cam != null) cam.EndCinematicOverride(6.0f);
                HideCinematicOverlayImmediate();
                ResumePausedRoamingEnemies();
                IsPlayingCutscene = false;
                ClearTelegraphs();
                if (_visuals != null)
                {
                    _visuals.SetAlpha(1f);
                    _visuals.SetState(ShadowFangAnimState.Idle, true);
                }
                if (player != null)
                {
                    player.ExternalMovementAndRollLocked = false;
                    player.ExternalAttackLocked = false;
                    if (!player.IsDead) player.GrantInvulnerability(0.65f);
                }
            }

            // Enter live combat!
            _currentHp = maxHp;
            _phase2 = false;
            _phase2HowlTriggered = false;
            _combatState = CombatState.Chase;
            _globalCd = 0.65f;
            _pounceCd = 2.2f;
            _dashCd = 3.4f;
            _waveCd = 2.8f;
            _howlCd = 6.5f;
            _encounterState = EncounterState.Fighting;
            if (_visuals != null) _visuals.SetPhase2Glow(false);

            EnsureHud();
            if (_hud != null)
            {
                _hud.Show(library != null ? library.portrait : null, DisplayTitle, "Tinh Anh Hắc Ảnh · Rừng Kiếm", 1f, _currentHp, maxHp, false);
            }
            _cutsceneRoutine = null;
        }

        private void PauseNonMiniBossRoamingEnemies()
        {
            _pausedRoamingEnemies.Clear();
            RpgEnemyController[] enemies = FindObjectsByType<RpgEnemyController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                RpgEnemyController e = enemies[i];
                if (e == null || e.IsDead || !e.enabled) continue;
                e.enabled = false;
                Rigidbody2D rb = e.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
                _pausedRoamingEnemies.Add(e);
            }
        }

        private void ResumePausedRoamingEnemies()
        {
            for (int i = 0; i < _pausedRoamingEnemies.Count; i++)
            {
                if (_pausedRoamingEnemies[i] != null && !_pausedRoamingEnemies[i].IsDead)
                    _pausedRoamingEnemies[i].enabled = true;
            }
            _pausedRoamingEnemies.Clear();
        }

        private void EnsureCinematicOverlayUi()
        {
            if (_cinematicCanvas != null) return;
            EnsureOverlaySprites();

            GameObject go = new GameObject("ShadowFang_CutsceneOverlay");
            go.transform.SetParent(transform, false);
            _cinematicCanvas = go.AddComponent<Canvas>();
            _cinematicCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _cinematicCanvas.sortingOrder = 112;
            _cinematicCanvas.pixelPerfect = true;

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            // Violet edge vignette (raycastTarget = false)
            GameObject vigGo = new GameObject("VioletVignette", typeof(RectTransform));
            vigGo.transform.SetParent(go.transform, false);
            RectTransform vrt = (RectTransform)vigGo.transform;
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;
            _vignetteImg = vigGo.AddComponent<Image>();
            _vignetteImg.sprite = _vignetteSprite;
            _vignetteImg.color = new Color(0.28f, 0.10f, 0.44f, 0f);
            _vignetteImg.raycastTarget = false;

            // Top letterbox bar (96px @ 1080p)
            GameObject topGo = new GameObject("Letterbox_Top", typeof(RectTransform));
            topGo.transform.SetParent(go.transform, false);
            _topBarRt = (RectTransform)topGo.transform;
            _topBarRt.anchorMin = new Vector2(0f, 1f);
            _topBarRt.anchorMax = new Vector2(1f, 1f);
            _topBarRt.pivot = new Vector2(0.5f, 1f);
            _topBarRt.sizeDelta = new Vector2(0f, 96f);
            _topBarRt.anchoredPosition = new Vector2(0f, 96f);
            Image topImg = topGo.AddComponent<Image>();
            topImg.sprite = _whiteSprite;
            topImg.color = new Color(0.04f, 0.025f, 0.055f, 0.96f);
            topImg.raycastTarget = false;

            // Bottom letterbox bar (96px @ 1080p)
            GameObject botGo = new GameObject("Letterbox_Bottom", typeof(RectTransform));
            botGo.transform.SetParent(go.transform, false);
            _botBarRt = (RectTransform)botGo.transform;
            _botBarRt.anchorMin = new Vector2(0f, 0f);
            _botBarRt.anchorMax = new Vector2(1f, 0f);
            _botBarRt.pivot = new Vector2(0.5f, 0f);
            _botBarRt.sizeDelta = new Vector2(0f, 96f);
            _botBarRt.anchoredPosition = new Vector2(0f, -96f);
            Image botImg = botGo.AddComponent<Image>();
            botImg.sprite = _whiteSprite;
            botImg.color = new Color(0.04f, 0.025f, 0.055f, 0.96f);
            botImg.raycastTarget = false;

            // Sleek floating boss nameplate card over the lower letterbox
            GameObject cardGo = new GameObject("BossNameplate", typeof(RectTransform));
            cardGo.transform.SetParent(go.transform, false);
            RectTransform crt = (RectTransform)cardGo.transform;
            crt.anchorMin = new Vector2(0.5f, 0f);
            crt.anchorMax = new Vector2(0.5f, 0f);
            crt.pivot = new Vector2(0.5f, 0f);
            crt.sizeDelta = new Vector2(680f, 94f);
            crt.anchoredPosition = new Vector2(0f, 8f);
            _nameplateGroup = cardGo.AddComponent<CanvasGroup>();
            _nameplateGroup.alpha = 0f;
            _nameplateGroup.blocksRaycasts = false;
            _nameplateGroup.interactable = false;

            GameObject ruleGo = new GameObject("GoldRule", typeof(RectTransform));
            ruleGo.transform.SetParent(cardGo.transform, false);
            RectTransform rrt = (RectTransform)ruleGo.transform;
            rrt.anchorMin = new Vector2(0.5f, 0.5f);
            rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = new Vector2(420f, 2f);
            rrt.anchoredPosition = new Vector2(0f, -4f);
            Image rImg = ruleGo.AddComponent<Image>();
            rImg.sprite = _whiteSprite;
            rImg.color = new Color(0.84f, 0.66f, 0.34f, 0.85f);
            rImg.raycastTarget = false;

            GameObject titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.transform.SetParent(cardGo.transform, false);
            RectTransform trt = (RectTransform)titleGo.transform;
            trt.anchorMin = new Vector2(0f, 0.5f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = new Vector2(0f, -4f);
            CrispUiText titleTxt = titleGo.AddComponent<CrispUiText>();
            titleTxt.font = GameFontProvider.DisplayFont != null ? GameFontProvider.DisplayFont : GameFontProvider.UiBoldFont;
            titleTxt.fontSize = 30;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = new Color(0.969f, 0.851f, 0.494f, 1f);
            titleTxt.text = "CHIẾN LANG HẮC SƯƠNG";
            titleTxt.raycastTarget = false;
            Outline tol = titleGo.AddComponent<Outline>();
            tol.effectColor = new Color(0.08f, 0.03f, 0.14f, 0.95f);
            tol.effectDistance = new Vector2(2f, -2f);

            GameObject subGo = new GameObject("Subtitle", typeof(RectTransform));
            subGo.transform.SetParent(cardGo.transform, false);
            RectTransform srt = (RectTransform)subGo.transform;
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0.46f);
            srt.offsetMin = new Vector2(0f, 4f);
            srt.offsetMax = Vector2.zero;
            CrispUiText subTxt = subGo.AddComponent<CrispUiText>();
            subTxt.font = GameFontProvider.UiBoldFont;
            subTxt.fontSize = 17;
            subTxt.alignment = TextAnchor.MiddleCenter;
            subTxt.color = new Color(0.847f, 0.706f, 1.00f, 0.95f);
            subTxt.text = "Tinh Anh Hắc Ảnh · Rừng Kiếm";
            subTxt.raycastTarget = false;

            _cinematicCanvas.enabled = false;
        }

        private void SetCinematicBarsAndVignette(float barProgress, float vigAlpha, float nameplateAlpha)
        {
            float p = Mathf.Clamp01(barProgress);
            if (_topBarRt != null) _topBarRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(96f, 0f, p));
            if (_botBarRt != null) _botBarRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-96f, 0f, p));
            if (_vignetteImg != null) _vignetteImg.color = new Color(0.28f, 0.10f, 0.44f, Mathf.Clamp01(vigAlpha) * 0.56f);
            if (_nameplateGroup != null) _nameplateGroup.alpha = Mathf.Clamp01(nameplateAlpha);
        }

        private void HideCinematicOverlayImmediate()
        {
            SetCinematicBarsAndVignette(0f, 0f, 0f);
            if (_cinematicCanvas != null) _cinematicCanvas.enabled = false;
        }

        private static IEnumerator WaitRealtimeSafe(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private void ResetEncounterAfterPlayerDeath()
        {
            if (_cutsceneRoutine != null) { StopCoroutine(_cutsceneRoutine); _cutsceneRoutine = null; }
            ClearTelegraphs();
            DespawnMinions();
            if (_hud != null) _hud.Hide();
            HideCinematicOverlayImmediate();
            ResumePausedRoamingEnemies();
            if (GameAudioManager.Instance != null) GameAudioManager.Instance.ClearBgmDuckImmediate();

            if (_arenaBarrier != null) _arenaBarrier.SetActiveImmediate(false);
            if (_westExitBarrier != null) _westExitBarrier.SetActiveImmediate(false);

            _currentHp = maxHp;
            _phase2 = false;
            _phase2HowlTriggered = false;
            _hasAttemptedOnce = true;
            _combatState = CombatState.Chase;
            _encounterState = EncounterState.Waiting;
            IsEngagedInCombat = false;
            IsPlayingCutscene = false;

            transform.position = new Vector3(spawnLandingPos.x, spawnLandingPos.y, 0f);
            if (_visuals != null)
            {
                _visuals.SetPhase2Glow(false);
                _visuals.SetAlpha(1f);
                _visuals.SetState(ShadowFangAnimState.Idle, true);
            }
            SetMiniBossVisible(false);
            SetRuneAndLightVisible(false, 0f);
        }

        private void TickCombatState(ArenPlayerController player, float dt)
        {
            Vector2 toPlayer = (Vector2)player.transform.position - (Vector2)transform.position;
            float dist = toPlayer.magnitude;
            Vector2 dir = dist > 0.01f ? toPlayer / dist : Vector2.left;

            switch (_combatState)
            {
                case CombatState.Chase:
                {
                    if (_visuals != null)
                    {
                        _visuals.SetFacing(dir);
                        _visuals.SetState(dist > 1.35f ? ShadowFangAnimState.Run : ShadowFangAnimState.Idle, false);
                    }

                    float spd = moveSpeed * (_phase2 ? 1.18f : 1.0f);
                    if (dist > 1.45f)
                        transform.position += (Vector3)(dir * (spd * dt));

                    if (_globalCd <= 0f)
                        PickNextSkill(player, dist, dir);
                    break;
                }

                case CombatState.Telegraph:
                {
                    _stateTimer -= dt;
                    if (_activeSkill == SkillKind.ShadowPounce || _activeSkill == SkillKind.BiteClaw)
                    {
                        _lockedAimDir = dir;
                        if (_visuals != null) _visuals.SetFacing(_lockedAimDir);
                    }
                    if (_stateTimer <= 0f)
                        BeginSkillExecution(player);
                    break;
                }

                case CombatState.Executing:
                {
                    TickSkillExecution(player, dt);
                    break;
                }

                case CombatState.Recover:
                {
                    _stateTimer -= dt;
                    if (_visuals != null) _visuals.SetState(ShadowFangAnimState.Idle, false);
                    if (_stateTimer <= 0f)
                        _combatState = CombatState.Chase;
                    break;
                }
            }
        }

        private void PickNextSkill(ArenPlayerController player, float dist, Vector2 dir)
        {
            if (_phase2 && !_phase2HowlTriggered)
            {
                _phase2HowlTriggered = true;
                StartTelegraph(SkillKind.Howl, 0.45f, dir, player.transform.position);
                return;
            }

            if (_phase2 && _howlCd <= 0f && _summonedMinions.Count < 2)
            {
                StartTelegraph(SkillKind.Howl, 0.45f, dir, player.transform.position);
                return;
            }

            if (dist <= 2.35f)
            {
                StartTelegraph(SkillKind.BiteClaw, _phase2 ? 0.36f : 0.44f, dir, player.transform.position);
                return;
            }

            if (_pounceCd <= 0f && dist >= 2.8f && dist <= 7.8f)
            {
                StartTelegraph(SkillKind.ShadowPounce, _phase2 ? 0.50f : 0.62f, dir, player.transform.position);
                return;
            }

            if (_dashCd <= 0f && dist >= 2.4f && dist <= 8.5f)
            {
                StartTelegraph(SkillKind.MistDash, _phase2 ? 0.42f : 0.52f, dir, player.transform.position);
                return;
            }

            if (_waveCd <= 0f && dist >= 2.6f)
            {
                StartTelegraph(SkillKind.FangWave, _phase2 ? 0.40f : 0.50f, dir, player.transform.position);
                return;
            }

            if (dist <= 3.0f)
                StartTelegraph(SkillKind.BiteClaw, 0.40f, dir, player.transform.position);
        }

        private void StartTelegraph(SkillKind kind, float telegraphSec, Vector2 dir, Vector3 playerPos)
        {
            ClearTelegraphs();
            _activeSkill = kind;
            _combatState = CombatState.Telegraph;
            _stateTimer = telegraphSec;
            _lockedAimDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.left;
            _didSkillImpact = false;

            if (_visuals != null)
            {
                _visuals.SetFacing(_lockedAimDir);
                _visuals.SetState(ShadowFangAnimState.Idle, true);
            }

            if (kind == SkillKind.ShadowPounce)
            {
                _pounceStartPos = transform.position;
                Vector2 target = ClampPointInsideArena(playerPos, margin: 0.9f);
                _pounceTargetPos = target;
                SpawnTelegraphCircle(target, 1.95f, telegraphSec + 0.35f, new Color(0.84f, 0.24f, 0.96f, 0.52f));
            }
            else if (kind == SkillKind.MistDash)
            {
                _dashStartPos = transform.position;
                Vector2 end = ClampPointInsideArena((Vector2)transform.position + _lockedAimDir * 6.8f, margin: 0.9f);
                _dashEndPos = end;
                SpawnTelegraphLine(_dashStartPos, _dashEndPos, 1.15f, telegraphSec + 0.25f, new Color(0.72f, 0.34f, 0.98f, 0.56f));
            }
            else if (kind == SkillKind.FangWave)
            {
                Vector2 end = (Vector2)transform.position + _lockedAimDir * 5.2f;
                SpawnTelegraphLine(transform.position, end, 0.90f, telegraphSec + 0.15f, new Color(0.86f, 0.38f, 1.0f, 0.44f));
            }
            else if (kind == SkillKind.BiteClaw)
            {
                SpawnTelegraphCircle((Vector2)transform.position + _lockedAimDir * 1.15f, 1.35f, telegraphSec + 0.15f, new Color(0.95f, 0.28f, 0.48f, 0.45f));
            }
            else if (kind == SkillKind.Howl)
            {
                SpawnTelegraphCircle(transform.position, 2.70f, telegraphSec + 0.25f, new Color(0.72f, 0.32f, 0.98f, 0.45f));
            }
        }

        private void BeginSkillExecution(ArenPlayerController player)
        {
            _combatState = CombatState.Executing;
            _didSkillImpact = false;

            switch (_activeSkill)
            {
                case SkillKind.BiteClaw:
                    _stateTimer = 0.48f;
                    if (_visuals != null) _visuals.SetState(ShadowFangAnimState.BiteClaw, true);
                    PlayDirewolfClip(GetClipBiteSnarl(), 0.78f);
                    break;

                case SkillKind.ShadowPounce:
                    _stateTimer = 0.44f;
                    _pounceStartPos = transform.position;
                    if (_visuals != null) _visuals.SetState(ShadowFangAnimState.Pounce, true);
                    PlayDirewolfClip(GetClipMistDash(), 0.68f);
                    break;

                case SkillKind.MistDash:
                    _stateTimer = 0.34f;
                    _dashStartPos = transform.position;
                    if (_visuals != null) _visuals.SetState(ShadowFangAnimState.MistDash, true);
                    PlayDirewolfClip(GetClipMistDash(), 0.80f);
                    break;

                case SkillKind.FangWave:
                    _stateTimer = 0.46f;
                    if (_visuals != null) _visuals.SetState(ShadowFangAnimState.FangWave, true);
                    PlayDirewolfClip(GetClipClawSlash(), 0.76f);
                    break;

                case SkillKind.Howl:
                    _stateTimer = 0.78f;
                    if (_visuals != null) _visuals.SetState(ShadowFangAnimState.Howl, true);
                    PlayDirewolfClip(_phase2 ? GetClipHowlPhase2() : GetClipIntroHowl(), 0.92f, bypassCooldown: true);
                    break;
            }
        }

        private void TickSkillExecution(ArenPlayerController player, float dt)
        {
            _stateTimer -= dt;

            switch (_activeSkill)
            {
                case SkillKind.BiteClaw:
                {
                    if (!_didSkillImpact && _stateTimer <= 0.24f)
                    {
                        _didSkillImpact = true;
                        PlayDirewolfClip(GetClipClawSlash(), 0.72f);
                        Vector2 hitCenter = (Vector2)transform.position + _lockedAimDir * 1.15f;
                        if (library != null && library.vfxTripleClaw != null)
                        {
                            float ang = Mathf.Atan2(_lockedAimDir.y, _lockedAimDir.x) * Mathf.Rad2Deg;
                            SpawnVfxOverlay(library.vfxTripleClaw, hitCenter, ang, 1.35f, 0.28f, new Color(0.95f, 0.72f, 1f, 0.95f));
                        }
                        TryHitPlayerCircle(player, hitCenter, 1.55f, _phase2 ? 21 : 17, _lockedAimDir * 5.2f);
                    }
                    if (_stateTimer <= 0f) EndSkill(0.55f, 0.75f);
                    break;
                }

                case SkillKind.ShadowPounce:
                {
                    float u = 1f - Mathf.Clamp01(_stateTimer / 0.44f);
                    float arc = Mathf.Sin(u * Mathf.PI) * 1.65f;
                    Vector2 groundPos = Vector2.Lerp(_pounceStartPos, _pounceTargetPos, u);
                    transform.position = new Vector3(groundPos.x, groundPos.y + arc, 0f);

                    if (!_didSkillImpact && _stateTimer <= 0.04f)
                    {
                        _didSkillImpact = true;
                        transform.position = new Vector3(_pounceTargetPos.x, _pounceTargetPos.y, 0f);
                        PlayDirewolfClip(GetClipPounceSlam(), 0.88f, bypassCooldown: true);
                        CombatFeelManager cfm = CombatFeelManager.Instance;
                        if (cfm != null) cfm.TriggerCameraShake(Vector2.down, 0.14f, 0.20f);
                        if (library != null && library.vfxSlamBurst != null)
                            SpawnVfxOverlay(library.vfxSlamBurst, _pounceTargetPos + new Vector2(0f, 0.2f), 0f, 2.0f, 0.36f, new Color(0.86f, 0.50f, 1f, 0.92f));
                        TryHitPlayerCircle(player, _pounceTargetPos, 2.05f, _phase2 ? 27 : 23, ((Vector2)player.transform.position - _pounceTargetPos).normalized * 6.8f);
                    }
                    if (_stateTimer <= 0f)
                    {
                        _pounceCd = _phase2 ? 4.4f : 5.6f;
                        EndSkill(0.65f, 0.90f);
                    }
                    break;
                }

                case SkillKind.MistDash:
                {
                    float u = 1f - Mathf.Clamp01(_stateTimer / 0.34f);
                    Vector2 pos = Vector2.Lerp(_dashStartPos, _dashEndPos, u);
                    transform.position = new Vector3(pos.x, pos.y, 0f);
                    if (!_didSkillImpact && Vector2.Distance(pos, player.transform.position) <= 1.25f)
                    {
                        _didSkillImpact = true;
                        PlayDirewolfClip(GetClipClawSlash(), 0.72f);
                        TryHitPlayerCircle(player, pos, 1.35f, _phase2 ? 23 : 19, _lockedAimDir * 6.2f);
                    }
                    if (_stateTimer <= 0f)
                    {
                        _dashCd = _phase2 ? 4.6f : 6.0f;
                        EndSkill(0.55f, 0.78f);
                    }
                    break;
                }

                case SkillKind.FangWave:
                {
                    if (!_didSkillImpact && _stateTimer <= 0.22f)
                    {
                        _didSkillImpact = true;
                        Vector3 origin = transform.position + new Vector3(0f, 0.45f, 0f);
                        SpawnWaveProjectile(origin, _lockedAimDir, _phase2 ? 18 : 15);
                        if (_phase2)
                        {
                            SpawnWaveProjectile(origin, RotateDir(_lockedAimDir, 18f), 16);
                            SpawnWaveProjectile(origin, RotateDir(_lockedAimDir, -18f), 16);
                        }
                    }
                    if (_stateTimer <= 0f)
                    {
                        _waveCd = _phase2 ? 3.8f : 4.8f;
                        EndSkill(0.55f, 0.80f);
                    }
                    break;
                }

                case SkillKind.Howl:
                {
                    if (!_didSkillImpact && _stateTimer <= 0.40f)
                    {
                        _didSkillImpact = true;
                        CombatFeelManager cfm = CombatFeelManager.Instance;
                        if (cfm != null) cfm.TriggerCameraShake(Vector2.up, 0.14f, 0.24f);
                        SpawnHowlShockwave(transform.position + new Vector3(0f, 0.35f, 0f));
                        TryHitPlayerCircle(player, transform.position, 2.75f, 15, ((Vector2)player.transform.position - (Vector2)transform.position).normalized * 7.8f);
                        SummonMistSlimes();
                    }
                    if (_stateTimer <= 0f)
                    {
                        _howlCd = 13.5f;
                        EndSkill(0.75f, 1.00f);
                    }
                    break;
                }
            }
        }

        private void EndSkill(float recoverSec, float globalCd)
        {
            ClearTelegraphs();
            _combatState = CombatState.Recover;
            _stateTimer = recoverSec * (_phase2 ? 0.84f : 1f);
            _globalCd = globalCd * (_phase2 ? 0.84f : 1f);
        }

        public void TakeMiniBossDamage(int amount, Vector3 attackerWorldPos, Vector2 knockbackImpulse, bool isHeavyOrCrit)
        {
            Vector2 dir = knockbackImpulse.sqrMagnitude > 0.001f
                ? knockbackImpulse.normalized
                : ((Vector2)(transform.position - attackerWorldPos)).normalized;
            ReceivePlayerHit(amount, dir, isHeavyOrCrit, isSkillHit: false);
        }

        public void ReceivePlayerHit(int rawDamage, Vector2 knockbackDir, bool isCrit, bool isSkillHit = false)
        {
            if (!CanReceiveDamage) return;

            int dmg = Mathf.Max(1, rawDamage);
            _currentHp = Mathf.Max(0, _currentHp - dmg);
            if (_visuals != null) _visuals.TriggerHitFlash(0.09f);

            CombatFeelManager cfm = CombatFeelManager.Instance;
            if (cfm != null)
            {
                cfm.SpawnHitSparks(transform.position + new Vector3(0f, 0.55f, 0f), knockbackDir, isCrit);
                cfm.RegisterCombatHit(transform, transform.position + new Vector3(0f, 1.25f, 0f), dmg, isBoss: true, isCrit: isCrit);
                if (isCrit || isSkillHit) cfm.TriggerHitstop(isHeavy: true, customDuration: 0.032f);
            }

            // Phase 2 transition at <= 50% HP — authentic deep enraged direwolf howl WAV + BGM duck!
            if (!_phase2 && _currentHp > 0 && _currentHp <= maxHp / 2)
            {
                _phase2 = true;
                if (_visuals != null) _visuals.SetPhase2Glow(true);
                EscMenuHud.ShowToast("Chiến Lang Hắc Sương gầm vang — Cuồng Nộ Sương Rỗng!", 2.6f);
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.DuckBgmTemporary(0.35f, 2.05f);
                PlayDirewolfClip(GetClipHowlPhase2(), 0.98f, pitch: 1.0f, bypassCooldown: true);
                SpawnHowlShockwave(transform.position + new Vector3(0f, 0.45f, 0f));
            }

            if (_hud != null)
                _hud.UpdateHp((float)_currentHp / Mathf.Max(1, maxHp), _currentHp, maxHp, _phase2);

            if (_currentHp <= 0)
            {
                if (_deathRoutine != null) StopCoroutine(_deathRoutine);
                _deathRoutine = StartCoroutine(DeathSequence());
            }
        }

        private IEnumerator DeathSequence()
        {
            _encounterState = EncounterState.Dying;
            ClearTelegraphs();
            DespawnMinions();
            if (_hurtboxCollider != null) _hurtboxCollider.enabled = false;
            if (_hud != null) _hud.Hide();

            if (bodyRenderer != null)
            {
                bodyRenderer.enabled = true;
                bodyRenderer.sortingLayerName = "Y_Sorted";
                bodyRenderer.sortingOrder = 2;
            }
            if (_visuals != null)
            {
                _visuals.SetAlpha(1f);
                _visuals.SetPhase2Glow(false);
                _visuals.SetState(ShadowFangAnimState.Death, true);
            }
            if (GameAudioManager.Instance != null) GameAudioManager.Instance.ClearBgmDuckImmediate();
            PlayDirewolfClip(GetClipGrowl(), 0.90f, pitch: 0.78f, bypassCooldown: true);
            CombatFeelManager cfm = CombatFeelManager.Instance;
            if (cfm != null) cfm.TriggerCameraShake(Vector2.down, 0.18f, 0.30f);

            try
            {
                Time.timeScale = 0.25f;
                yield return WaitRealtimeSafe(0.18f);
            }
            finally
            {
                Time.timeScale = 1f;
            }

            float el = 0f;
            const float dur = 1.38f;
            while (el < dur)
            {
                el += Time.deltaTime;
                if (_visuals != null && el > 0.78f)
                    _visuals.SetAlpha(1f - Mathf.Clamp01((el - 0.78f) / 0.58f));
                yield return null;
            }

            if (_arenaBarrier != null) _arenaBarrier.DissolveWithVfx(map1bAssetLibrary, 1.15f);
            if (_westExitBarrier != null) _westExitBarrier.DissolveWithVfx(map1bAssetLibrary, 1.15f);
            SetRuneAndLightVisible(false, 0f);
            SetMiniBossVisible(false);

            IsEngagedInCombat = false;
            IsPlayingCutscene = false;
            _encounterState = EncounterState.Defeated;

            if (!_lootDropped)
            {
                _lootDropped = true;
                GrantVictoryRewardsAndAdvanceQuest();
            }

            _deathRoutine = null;
        }

        private void GrantVictoryRewardsAndAdvanceQuest()
        {
            PlayerProgressState stats = PlayerProgressState.HasInstance ? PlayerProgressState.Instance : null;
            Vector3 dropPos = transform.position + new Vector3(0f, 0.25f, 0f);

            if (stats != null)
            {
                stats.MarkMiniBossDefeated(MiniBossId);
                stats.AddExp(200);

                if (stats.GetItemCount("set_moc_khe_guardian") > 0)
                {
                    stats.AddGold(150);
                    EscMenuHud.ShowLootToast("Đã sở hữu Bộ Hộ Vệ — quy đổi +150 Vàng", 3.4f);
                }
                else
                {
                    WorldLootPickup.SpawnItem(dropPos + new Vector3(-0.75f, 0.12f, 0f), "set_moc_khe_guardian", 1, autoCollectOnExit: true);
                }
            }
            else
            {
                WorldLootPickup.SpawnItem(dropPos + new Vector3(-0.75f, 0.12f, 0f), "set_moc_khe_guardian", 1, autoCollectOnExit: true);
            }

            WorldLootPickup.SpawnItem(dropPos + new Vector3(0.75f, 0.12f, 0f), "acc_shadow_fang_ring", 1, autoCollectOnExit: true);
            WorldLootPickup.SpawnItem(dropPos + new Vector3(0f, 0.65f, 0f), "mat_alpha_pelt", 1, autoCollectOnExit: true);
            WorldLootPickup.SpawnGoldShower(dropPos, 180, 6, applyGoldBonus: false, autoCollectOnExit: true);

            Chapter1QuestDriver.NotifyShadowFangDefeated();

            if (stats != null && SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
                SaveSystem.SaveToSlot(SaveSystem.ActiveSlotIndex, stats, "Map1B_SwordGlade", "Kiếm Tràng");
        }

        private void SpawnWaveProjectile(Vector3 origin, Vector2 dir, int dmg)
        {
            GameObject go = new GameObject("ShadowFang_WaveProjectile");
            go.transform.position = origin;
            ShadowFangProjectile proj = go.AddComponent<ShadowFangProjectile>();
            Sprite sp = library != null ? library.vfxCrescentWave : null;
            Rect arenaRect = new Rect(arenaCenter.x - arenaSize.x * 0.5f, arenaCenter.y - arenaSize.y * 0.5f, arenaSize.x, arenaSize.y);
            proj.Initialize(sp, dir, speed: _phase2 ? 9.8f : 8.4f, damage: dmg, lifetime: 1.65f, hitRadius: 0.72f, arenaBounds: arenaRect);
        }

        private void SummonMistSlimes()
        {
            if (mistSlimePrefab == null) return;
            int toSpawn = Mathf.Clamp(2 - _summonedMinions.Count, 0, 2);
            for (int i = 0; i < toSpawn; i++)
            {
                Vector2 offset = i == 0 ? new Vector2(-2.2f, 1.3f) : new Vector2(2.2f, -1.3f);
                Vector2 spawn = ClampPointInsideArena((Vector2)transform.position + offset, margin: 1.1f);
                GameObject go = Instantiate(mistSlimePrefab, new Vector3(spawn.x, spawn.y, 0f), Quaternion.identity);
                go.name = $"ShadowFang_MistSlime_{i}";
                RpgEnemyController ctrl = go.GetComponent<RpgEnemyController>();
                if (ctrl != null)
                {
                    ctrl.ConfigurePreset(hp: 95, speed: 1.9f, aggro: 16f, range: 1.0f, damage: 11, boss: false);
                    ctrl.SetExpDropRange(0, 0);
                    ctrl.ConfigureArchetype(EnemyArchetype.ForestSlime, playSpawnRift: true, destroyWhenDead: true);
                    _summonedMinions.Add(ctrl);
                }
                if (go.GetComponent<MistSlimeVariant>() == null)
                    go.AddComponent<MistSlimeVariant>();
            }
        }

        private void DespawnMinions()
        {
            for (int i = 0; i < _summonedMinions.Count; i++)
            {
                if (_summonedMinions[i] != null) Destroy(_summonedMinions[i].gameObject);
            }
            _summonedMinions.Clear();
        }

        private static void TryHitPlayerCircle(ArenPlayerController player, Vector2 center, float radius, int dmg, Vector2 knockback)
        {
            if (player == null || player.IsDead) return;
            if (Vector2.Distance(player.transform.position, center) <= radius)
                player.TakeDamageWithIFrames(dmg, knockback, 0.55f);
        }

        private Vector2 ClampPointInsideArena(Vector2 pt, float margin)
        {
            float hw = Mathf.Max(1.0f, arenaSize.x * 0.5f - margin);
            float hh = Mathf.Max(1.0f, arenaSize.y * 0.5f - margin);
            Vector2 rel = pt - arenaCenter;
            rel.x = Mathf.Clamp(rel.x, -hw, hw);
            rel.y = Mathf.Clamp(rel.y, -hh, hh);

            float cornerSumLimit = hw + hh - Mathf.Max(0.4f, arenaChamfer - margin * 0.35f);
            float absSum = Mathf.Abs(rel.x) + Mathf.Abs(rel.y);
            if (absSum > cornerSumLimit && absSum > 0.001f)
            {
                float excess = (absSum - cornerSumLimit) * 0.5f;
                rel.x -= Mathf.Sign(rel.x) * excess;
                rel.y -= Mathf.Sign(rel.y) * excess;
            }
            return arenaCenter + rel;
        }

        private void ClampTransformInsideArena()
        {
            Vector2 clamped = ClampPointInsideArena(transform.position, margin: 0.78f);
            transform.position = new Vector3(clamped.x, clamped.y, transform.position.z);
        }

        private static Vector2 RotateDir(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad;
            float cs = Mathf.Cos(r);
            float sn = Mathf.Sin(r);
            return new Vector2(v.x * cs - v.y * sn, v.x * sn + v.y * cs).normalized;
        }

        // =========================================================================
        // CUTSCENE & COMBAT VFX HELPERS (9-axis TwoConstants + StopEmittingAndClear)
        // =========================================================================
        private static void SpawnShadowCrystalEruption(Vector3 pos)
        {
            SpawnNineAxisBurst("ShadowFang_CrystalEruptionFX", pos + new Vector3(0f, 0.28f, 0f),
                new Color(0.74f, 0.32f, 1.0f, 0.96f), new Color(0.32f, 0.12f, 0.56f, 0.82f),
                count: 26, radius: 0.65f, speedMin: 1.6f, speedMax: 4.4f, riseMin: 1.1f, riseMax: 2.6f, dur: 0.95f);
        }

        private static void SpawnDorsalAmethystFlames(Vector3 pos)
        {
            SpawnNineAxisBurst("ShadowFang_HowlFlamesFX", pos,
                new Color(0.92f, 0.54f, 1.0f, 0.94f), new Color(0.56f, 0.22f, 0.92f, 0.76f),
                count: 22, radius: 0.55f, speedMin: 0.5f, speedMax: 1.8f, riseMin: 1.2f, riseMax: 2.8f, dur: 1.25f);
        }

        private static void SpawnNineAxisBurst(
            string objName, Vector3 pos, Color colA, Color colB,
            short count, float radius, float speedMin, float speedMax, float riseMin, float riseMax, float dur)
        {
            GameObject go = new GameObject(objName);
            go.transform.position = pos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = dur;
            main.startLifetime = new ParticleSystem.MinMaxCurve(dur * 0.45f, dur);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.maxParticles = count + 6;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius;

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants!
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.55f, 0.55f);
            vel.y = new ParticleSystem.MinMaxCurve(riseMin, riseMax);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.sortingLayerName = "Props_High";
                psr.sortingOrder = 14;
                if (_sharedBurstParticleMat == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (shader == null) shader = Shader.Find("Sprites/Default");
                    if (shader != null) _sharedBurstParticleMat = new Material(shader);
                }
                if (_sharedBurstParticleMat != null) psr.sharedMaterial = _sharedBurstParticleMat;
            }

            ps.Play(true);
            Destroy(go, dur + 0.5f);
        }

        private static void SpawnLavenderEyeGlint(Vector3 worldPos)
        {
            EnsureOverlaySprites();
            if (_eyeGlintSprite == null) return;
            GameObject go = new GameObject("ShadowFang_EyeGlint");
            go.transform.position = worldPos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _eyeGlintSprite;
            sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            sr.color = new Color(0.92f, 0.64f, 1.0f, 1.0f);
            sr.sortingLayerName = "Props_High";
            sr.sortingOrder = 18;
            go.AddComponent<ShadowFangEyeGlintPop>();
        }

        private void SpawnTelegraphCircle(Vector2 pos, float radius, float life, Color col)
        {
            GameObject go = new GameObject("SF_TelegraphCircle");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetTelegraphDiscSprite();
            sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            sr.color = col;
            sr.sortingLayerName = "GroundDetail";
            sr.sortingOrder = 14;
            _activeTelegraphs.Add(go);
            Destroy(go, life);
        }

        private void SpawnTelegraphLine(Vector2 a, Vector2 b, float width, float life, Color col)
        {
            Vector2 diff = b - a;
            float len = Mathf.Max(0.4f, diff.magnitude);
            GameObject go = new GameObject("SF_TelegraphLine");
            go.transform.position = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(len, width, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetTelegraphLineSprite();
            sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            sr.color = col;
            sr.sortingLayerName = "GroundDetail";
            sr.sortingOrder = 14;
            _activeTelegraphs.Add(go);
            Destroy(go, life);
        }

        private void ClearTelegraphs()
        {
            for (int i = 0; i < _activeTelegraphs.Count; i++)
            {
                if (_activeTelegraphs[i] != null) Destroy(_activeTelegraphs[i]);
            }
            _activeTelegraphs.Clear();
        }

        private static void SpawnVfxOverlay(Sprite sp, Vector3 pos, float angleDeg, float scale, float life, Color col)
        {
            if (sp == null) return;
            GameObject go = new GameObject("ShadowFang_Vfx");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            sr.color = col;
            sr.sortingLayerName = "Props_High";
            sr.sortingOrder = 12;
            Destroy(go, life);
        }

        private void SpawnHowlShockwave(Vector3 pos)
        {
            if (library == null || library.vfxShockwaveRing == null) return;
            GameObject go = new GameObject("ShadowFang_HowlShockwave");
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = library.vfxShockwaveRing;
            sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            sr.sortingLayerName = "Props_High";
            sr.sortingOrder = 11;
            go.AddComponent<ShadowFangRingExpand>();
        }

        private static void EnsureOverlaySprites()
        {
            if (_whiteSprite == null)
            {
                Texture2D wt = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                wt.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                wt.Apply(false, true);
                _whiteSprite = Sprite.Create(wt, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            }
            if (_vignetteSprite == null)
            {
                const int w = 64, h = 64;
                Texture2D vt = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < h; y++)
                {
                    float ny = (y / (float)(h - 1)) * 2f - 1f;
                    for (int x = 0; x < w; x++)
                    {
                        float nx = (x / (float)(w - 1)) * 2f - 1f;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        float a = Mathf.Clamp01((r - 0.52f) / 0.85f);
                        vt.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                }
                vt.Apply(false, true);
                _vignetteSprite = Sprite.Create(vt, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
            }
            if (_eyeGlintSprite == null)
            {
                const int n = 17;
                Texture2D et = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                Color clear = Color.clear;
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) et.SetPixel(x, y, clear);
                int c = 8;
                for (int i = -7; i <= 7; i++)
                {
                    float a = 1f - Mathf.Abs(i) / 8f;
                    et.SetPixel(c + i, c, new Color(1f, 1f, 1f, a));
                    if (Mathf.Abs(i) <= 4) et.SetPixel(c, c + i, new Color(1f, 1f, 1f, a));
                }
                et.SetPixel(c, c, Color.white);
                et.Apply(false, true);
                _eyeGlintSprite = Sprite.Create(et, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 20f);
            }
        }

        private static Sprite GetTelegraphDiscSprite()
        {
            if (_telegraphDiscSprite != null) return _telegraphDiscSprite;
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float half = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    float a = d > 1f ? 0f : (d > 0.84f ? 0.90f : 0.28f * (1f - d * 0.4f));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            t.Apply(false, true);
            _telegraphDiscSprite = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return _telegraphDiscSprite;
        }

        private static Sprite GetTelegraphLineSprite()
        {
            if (_telegraphLineSprite != null) return _telegraphLineSprite;
            const int w = 32, h = 16;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                float ny = Mathf.Abs((y / (float)(h - 1)) * 2f - 1f);
                float edge = ny > 0.78f ? 0.90f : 0.35f;
                for (int x = 0; x < w; x++)
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, edge));
            }
            t.Apply(false, true);
            _telegraphLineSprite = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return _telegraphLineSprite;
        }

        // =========================================================================
        // PRE-RENDERED REALISTIC DIREWOLF AUDIO (ZERO CARTOON SINE FALLBACKS!)
        // =========================================================================
        private AudioClip GetClipIntroHowl() => library != null ? (library.sfxIntroHowl != null ? library.sfxIntroHowl : library.sfxHowl) : null;
        private AudioClip GetClipHowlPhase2() => library != null ? (library.sfxHowlPhase2 != null ? library.sfxHowlPhase2 : GetClipIntroHowl()) : null;
        private AudioClip GetClipGrowl() => library != null ? (library.sfxGrowl != null ? library.sfxGrowl : library.sfxDeath) : null;
        private AudioClip GetClipBiteSnarl() => library != null ? (library.sfxBiteSnarl != null ? library.sfxBiteSnarl : library.sfxBite) : null;
        private AudioClip GetClipClawSlash() => library != null ? (library.sfxClawSlash != null ? library.sfxClawSlash : library.sfxWave) : null;
        private AudioClip GetClipPounceSlam() => library != null ? (library.sfxPounceSlam != null ? library.sfxPounceSlam : library.sfxPounce) : null;
        private AudioClip GetClipMistDash() => library != null ? (library.sfxMistDash != null ? library.sfxMistDash : library.sfxDash) : null;

        private static void EnsureAudioSource()
        {
            if (_sfxSource == null)
            {
                GameObject go = new GameObject("[ShadowFangAudio]");
                DontDestroyOnLoad(go);
                _sfxSource = go.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.spatialBlend = 0f; // Guaranteed 2D non-attenuated playback!
                _sfxSource.ignoreListenerPause = true;
                _sfxSource.priority = 32;
                _sfxSource.volume = 1f;
            }
        }

        private static void PlayDirewolfClip(AudioClip clip, float vol, float pitch = -1f, bool bypassCooldown = false)
        {
            if (clip == null)
            {
                Debug.LogWarning("[ShadowFangMiniBoss] Missing direwolf AudioClip on ShadowFangAssetLibrary! Run 'ThungLungVanMoc/Setup Phase 1 Item Database'.");
                return;
            }
            EnsureAudioSource();
            if (_sfxSource == null) return;
            if (GameAudioManager.Instance != null && GameAudioManager.Instance.IsMuted) return;

            float now = Time.unscaledTime;
            if (!bypassCooldown && (now - _lastSfxUnscaled) < 0.08f) return;
            if (now - _voiceWindowStart > 0.35f)
            {
                _voiceWindowStart = now;
                _recentVoiceCount = 0;
            }
            if (!bypassCooldown && _recentVoiceCount >= 4) return;

            _lastSfxUnscaled = now;
            _recentVoiceCount++;

            float scaled = GameAudioManager.Instance != null
                ? GameAudioManager.Instance.MasterVolume * GameAudioManager.Instance.SfxVolume * vol
                : vol * 0.90f;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 1f;
            _sfxSource.pitch = pitch > 0f ? pitch : Random.Range(0.95f, 1.05f);
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(scaled));
        }
    }

    internal sealed class ShadowFangRingExpand : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _t;
        private void Awake() { _sr = GetComponent<SpriteRenderer>(); }
        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(_t / 0.52f);
            float sc = Mathf.Lerp(0.75f, 4.35f, u);
            transform.localScale = new Vector3(sc, sc, 1f);
            if (_sr != null) _sr.color = new Color(0.84f, 0.48f, 1f, (1f - u) * 0.88f);
            if (u >= 1f) Destroy(gameObject);
        }
    }

    internal sealed class ShadowFangEyeGlintPop : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _t;
        private void Awake() { _sr = GetComponent<SpriteRenderer>(); }
        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(_t / 0.32f);
            float sc = u < 0.35f ? Mathf.Lerp(0.35f, 1.55f, u / 0.35f) : Mathf.Lerp(1.55f, 0.25f, (u - 0.35f) / 0.65f);
            transform.localScale = new Vector3(sc * 1.4f, sc, 1f);
            if (_sr != null) _sr.color = new Color(0.94f, 0.68f, 1.0f, 1f - u);
            if (u >= 1f) Destroy(gameObject);
        }
    }
}
