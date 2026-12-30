using System;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Pure 2D Pixel Art Cutscene Director (~7.5s) for drawing the Ancient Sword on Map 1B (Map1B_SwordGlade):
    /// - Act 1 (0.00-1.85s): Letterbox bars, vignette &amp; twilight canopy veil, 2D camera pan + subtle zoom, Aren walks to dais facing sword, Subtitle 1
    /// - Act 2 (1.85-3.95s): Aren steps in &amp; pulls with mana-less resolve, rune ring spins, 24 spirit motes converge, rising tremor &amp; PlayAltarSwordPull(), Subtitle 2, sword levitates free
    /// - Act 3 (3.95-5.85s): Hitstop + white-gold flash + 2D Pixel Holy Light Pillar + dual shockwaves (safely repelling nearby enemies!) + sword arcs into Aren's hand + heroic test slash + "KIẾM CỔ THỨC TỈNH" banner
    /// - Act 4 (5.85-7.50s): Gentle golden pollen rise, lighting/camera return to exact 64 PPU pixel-perfect follow, letterbox opens, HUDs &amp; gameplay resume cleanly
    /// - Hold [Space / ESC] for 0.55s to skip cleanly without missing sword unlock or quest progress.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SwordPullCutsceneController : MonoBehaviour
    {
        private static SwordPullCutsceneController _activeInstance;
        private static float _finishedGuardUntil;

        public static bool IsPlaying => _activeInstance != null;
        public static bool RecentlyFinished => Time.unscaledTime < _finishedGuardUntil;
        public static SwordPullCutsceneController ActiveInstance => _activeInstance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _activeInstance = null;
            _finishedGuardUntil = 0f;
        }

        public static SwordPullCutsceneController Play(
            Vector3 altarPos,
            SpriteRenderer altarRenderer,
            Sprite pedestalEmptySprite,
            Sprite levitateSwordSprite,
            GameObject swordGlowAuraObject,
            Light2D altarLight,
            Animator altarVfxAnimator,
            ArenPlayerController player,
            Action onSwordUnlocked,
            Action onCutsceneFinished,
            Action onSwordExtracted = null,
            float skipGraceSeconds = 0.35f,
            bool keepAltarLightWarm = false)
        {
            if (_activeInstance != null) return _activeInstance;

            GameObject go = new GameObject("Cutscene_SwordPull_Map1B");
            go.transform.position = altarPos;
            SwordPullCutsceneController ctrl = go.AddComponent<SwordPullCutsceneController>();
            ctrl.Begin(
                altarPos, altarRenderer, pedestalEmptySprite, levitateSwordSprite,
                swordGlowAuraObject, altarLight, altarVfxAnimator, player,
                onSwordUnlocked, onCutsceneFinished, onSwordExtracted, skipGraceSeconds, keepAltarLightWarm);
            return ctrl;
        }

        // Extended cinematic timeline (13.80 seconds total — comfortable ~3.2-3.3s reading window per subtitle!)
        private const float Act1End = 3.90f;
        private const float AudioStartTime = 5.55f;
        private const float SwordLiftStart = 6.52f;
        private const float ClimaxTime = 7.40f;
        private const float SwordFlyStart = 8.20f;
        private const float SwordCatchTime = 8.95f;
        private const float Act3End = 10.60f;
        private const float TotalDuration = 13.80f;
        private const float SkipHoldDuration = 0.55f;

        // Scene & callback references
        private Vector3 _altarPos;
        private SpriteRenderer _altarRenderer;
        private Sprite _pedestalEmptySprite;
        private Sprite _levitateSwordSprite;
        private GameObject _swordGlowAura;
        private Light2D _altarLight;
        private Animator _altarVfxAnim;
        private ArenPlayerController _player;
        private CameraFollow2D _camFollow;
        private Action _onSwordUnlocked;
        private Action _onCutsceneFinished;
        private Action _onSwordExtracted;
        private float _skipGraceSeconds = 0.35f;
        private bool _keepAltarLightWarm;
        private bool _skipRequireKeyReleaseFirst;
        private bool _swordExtractedNotified;

        // State flags
        private float _elapsed;
        private float _skipHold;
        private bool _audioFired;
        private bool _pedestalSwapped;
        private bool _climaxFired;
        private bool _swordCaughtAndUnlocked;
        private bool _cameraReturning;
        private bool _completed;
        private float _trailSpawnTimer;
        private Vector3 _arenApproachPos;
        private Vector3 _arenPullPos;
        private Vector3 _swordZenithPos;

        // World-space 2D pixel VFX objects
        private SpriteRenderer _twilightVeilSr;
        private SpriteRenderer _groundRingSr;
        private SpriteRenderer _swordSr;
        private SpriteRenderer _swordGlowSr;
        private SpriteRenderer _pillarSr;
        private SpriteRenderer _starFlareSr;
        private SpriteRenderer _waveOuterSr;
        private SpriteRenderer _waveInnerSr;
        private SpriteRenderer _heroAuraSr;
        private SpriteRenderer _heroRimGlowSr;
        private float _initialAltarLightIntensity = 0.08f;

        private Transform[] _sparks;
        private SpriteRenderer[] _sparkSrs;
        private Vector2[] _sparkDirs;
        private float[] _sparkSpeeds;
        private float[] _sparkPhases;

        // uGUI Cinema Canvas
        private Canvas _canvas;
        private RectTransform _topBarRt;
        private RectTransform _botBarRt;
        private Image _vignetteImg;
        private Image _flashImg;
        private Text _subtitleText;
        private CanvasGroup _subtitleGroup;
        private CanvasGroup _bannerGroup;
        private RectTransform _bannerBandRt;
        private Image _skipFillImg;
        private Text _skipHintText;

        private readonly List<Sprite> _ownedSprites = new List<Sprite>();
        private Sprite _solidWhiteSprite;
        private Sprite _vignetteSprite;
        private Sprite _bannerGradSprite;

        private void Begin(
            Vector3 altarPos,
            SpriteRenderer altarRenderer,
            Sprite pedestalEmptySprite,
            Sprite levitateSwordSprite,
            GameObject swordGlowAura,
            Light2D altarLight,
            Animator altarVfxAnimator,
            ArenPlayerController player,
            Action onSwordUnlocked,
            Action onCutsceneFinished,
            Action onSwordExtracted,
            float skipGraceSeconds,
            bool keepAltarLightWarm)
        {
            _activeInstance = this;
            _altarPos = altarPos;
            _altarRenderer = altarRenderer;
            _pedestalEmptySprite = pedestalEmptySprite;
            _levitateSwordSprite = levitateSwordSprite;
            _swordGlowAura = swordGlowAura;
            _altarLight = altarLight;
            _altarVfxAnim = altarVfxAnimator;
            _player = player;
            _onSwordUnlocked = onSwordUnlocked;
            _onCutsceneFinished = onCutsceneFinished;
            _onSwordExtracted = onSwordExtracted;
            _skipGraceSeconds = Mathf.Max(0.25f, skipGraceSeconds);
            _keepAltarLightWarm = keepAltarLightWarm;
            _swordExtractedNotified = false;

            // Require held pull/skip keys to release first before Hold-to-Skip can engage
            Keyboard kbInit = Keyboard.current;
            bool skipKeyHeldOnStart = kbInit != null && (kbInit.spaceKey.isPressed || kbInit.escapeKey.isPressed);
            if (!skipKeyHeldOnStart && Gamepad.current != null)
            {
                skipKeyHeldOnStart = Gamepad.current.buttonEast.isPressed || Gamepad.current.startButton.isPressed;
            }
            _skipRequireKeyReleaseFirst = skipKeyHeldOnStart;

            // Position Aren clearly on the front-left stone steps facing the sword (never tucked behind lower dark trim!)
            _arenApproachPos = _altarPos + new Vector3(-0.54f, -0.60f, 0f);
            _arenPullPos = _altarPos + new Vector3(-0.36f, -0.24f, 0f);
            _swordZenithPos = _altarPos + new Vector3(0f, 1.82f, 0f);
            _initialAltarLightIntensity = _altarLight != null ? Mathf.Clamp(_altarLight.intensity, 0.05f, 0.65f) : 0.08f;

            // Close any open overlays cleanly
            if (EscMenuHud.IsMenuOpen) EscMenuHud.CloseMenu(playCloseSfx: false);
            DialogueBoxHud.CloseIfOpen();
            SaveSlotMenuHud.CloseAll(playSfx: false);
            Time.timeScale = 1f;

            _player?.BeginCutsceneChoreography();

            _camFollow = Camera.main != null
                ? Camera.main.GetComponent<CameraFollow2D>()
                : FindFirstObjectByType<CameraFollow2D>();
            if (_camFollow != null)
            {
                _camFollow.BeginCinematicOverride(_altarPos + new Vector3(0f, 0.34f, 0f), zoomMultiplier: 0.79f, panSpeed: 2.8f);
            }

            BuildWorldVfx();
            BuildCinemaCanvas();
        }

        private void Update()
        {
            if (_completed) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _elapsed += dt;

            HandleHoldToSkip(dt);
            if (_completed) return;

            UpdateCinemaChrome(dt);
            UpdateSubtitles();
            UpdateAwakeningBanner();

            if (_elapsed < Act1End)
            {
                UpdateAct1_Approach(dt);
            }
            else if (_elapsed < ClimaxTime)
            {
                UpdateAct2_TensionAndUnseal(dt);
            }
            else if (_elapsed < Act3End)
            {
                if (!_climaxFired) FireClimaxAwakening();
                UpdateAct3_ClimaxAndSlash(dt);
            }
            else if (_elapsed < TotalDuration)
            {
                if (!_climaxFired) FireClimaxAwakening();
                if (!_swordCaughtAndUnlocked) UnlockSwordAndTriggerSlash();
                UpdateAct4_Resolution(dt);
            }
            else
            {
                CompleteCutscene(skipped: false);
            }
        }

        // =========================================================================
        // 4-Act Pure 2D Pixel Choreography
        // =========================================================================

        private void UpdateAct1_Approach(float dt)
        {
            float t = Mathf.Clamp01(_elapsed / Act1End);

            // Gently dim surrounding glade on Canopy layer (restrained so Aren stays crisp & full-contrast!)
            SetVeilAlpha(Mathf.Lerp(0f, 0.22f, SmoothStep(Mathf.Clamp01(t * 1.6f))));

            // Aren walks gracefully onto the front-left stone steps before the pedestal, clearly visible against warm rim glow
            _player?.DriveCutsceneMove(_arenApproachPos, speed: 2.25f, faceDir: new Vector2(0.35f, 0.94f), dt: dt);

            if (_heroRimGlowSr != null && _player != null)
            {
                _heroRimGlowSr.transform.position = _player.transform.position + new Vector3(0f, 0.44f, 0f);
                float rSc = 0.88f + Mathf.Sin(_elapsed * 3.0f) * 0.06f;
                _heroRimGlowSr.transform.localScale = new Vector3(rSc, rSc * 1.12f, 1f);
                _heroRimGlowSr.color = new Color(0.95f, 0.80f, 0.45f, Mathf.Lerp(0f, 0.30f, SmoothStep(t)));
            }

            // Soft mystical ground rune ring beginning to awaken & gently breathe
            if (_groundRingSr != null)
            {
                float pulse = 1f + Mathf.Sin(_elapsed * 2.6f) * 0.04f;
                float d = Mathf.Lerp(0.55f, 1.25f, SmoothStep(t)) * pulse;
                _groundRingSr.transform.localScale = new Vector3(d, d * 0.78f, 1f);
                _groundRingSr.transform.Rotate(0f, 0f, 34f * dt);
                _groundRingSr.color = new Color(0.42f, 0.96f, 0.96f, Mathf.Lerp(0f, 0.42f, SmoothStep(t)));
            }

            // Gentle ambient spirit motes hovering around the sacred glade during the quiet gaze beat
            for (int i = 0; i < _sparks.Length; i++)
            {
                float r = 2.4f + Mathf.Sin(_elapsed * 0.8f + _sparkPhases[i]) * 0.45f;
                float ang = _sparkPhases[i] + _elapsed * 0.35f;
                float y = 0.35f + Mathf.Sin(_elapsed * 1.4f + i * 0.7f) * 0.25f + (i % 4) * 0.28f;
                _sparks[i].localPosition = new Vector3(Mathf.Cos(ang) * r, y, 0f);
                Color c = _sparkSrs[i].color;
                c.a = SmoothStep(Mathf.Clamp01((t - 0.15f) * 1.6f)) * 0.42f;
                _sparkSrs[i].color = c;
            }

            if (_altarLight != null)
            {
                float breathe = Mathf.Sin(_elapsed * 3.0f) * 0.05f;
                _altarLight.intensity = Mathf.Lerp(_initialAltarLightIntensity, 0.82f, SmoothStep(t)) + breathe;
                _altarLight.pointLightOuterRadius = Mathf.Lerp(2.8f, 5.2f, SmoothStep(t));
            }
        }

        private void UpdateAct2_TensionAndUnseal(float dt)
        {
            float t = Mathf.Clamp01((_elapsed - Act1End) / (ClimaxTime - Act1End));
            float easeIn = t * t;

            // Tighten 2D camera gradually closer onto the pedestal & Aren as resonance swells
            if (_camFollow != null)
            {
                _camFollow.UpdateCinematicOverride(_altarPos + new Vector3(0f, 0.44f, 0f), Mathf.Lerp(0.79f, 0.71f, SmoothStep(t)), panSpeed: 2.2f);
            }

            // Keep twilight veil restrained so Aren stays crisp & full-contrast during extraction
            SetVeilAlpha(Mathf.Lerp(0.22f, 0.34f, SmoothStep(t)));

            // Fire layered Altar Sword Pull SFX at exact 5.55s so its 1.85s crescendo lands right on Climax (7.40s)!
            if (!_audioFired && _elapsed >= AudioStartTime)
            {
                _audioFired = true;
                GameAudioManager.Instance?.PlayAltarSwordPull();
                if (_altarVfxAnim != null && _altarVfxAnim.isActiveAndEnabled &&
                    _altarVfxAnim.HasState(0, Animator.StringToHash("pull_sparkle")))
                {
                    _altarVfxAnim.Play("pull_sparkle", 0, 0f);
                }
            }

            // Aren steps right up to front-left steps to grip the hilt, then vibrates subtly with mounting pulling effort!
            if (_player != null)
            {
                bool arrived = _player.DriveCutsceneMove(_arenPullPos, speed: 1.45f, faceDir: new Vector2(0.35f, 0.94f), dt: dt);
                if (arrived && t > 0.18f)
                {
                    float pullStrength = Mathf.Clamp01((t - 0.18f) * 1.25f);
                    float pullShake = Mathf.Sin(_elapsed * 52f) * 0.024f * pullStrength;
                    _player.transform.position = _arenPullPos + new Vector3(pullShake, 0f, 0f);
                }
            }

            if (_heroRimGlowSr != null && _player != null)
            {
                _heroRimGlowSr.transform.position = _player.transform.position + new Vector3(0f, 0.44f, 0f);
                float rSc = Mathf.Lerp(0.90f, 1.18f, SmoothStep(t)) + Mathf.Sin(_elapsed * 5.2f) * 0.05f;
                _heroRimGlowSr.transform.localScale = new Vector3(rSc, rSc * 1.14f, 1f);
                _heroRimGlowSr.color = Color.Lerp(
                    new Color(0.95f, 0.80f, 0.45f, 0.30f),
                    new Color(0.54f, 0.96f, 0.80f, 0.44f),
                    SmoothStep(t));
            }

            // Expanding, accelerating sacred rune circle shifting from cyan to radiant gold
            if (_groundRingSr != null)
            {
                float d = Mathf.Lerp(1.25f, 2.75f, SmoothStep(t));
                _groundRingSr.transform.localScale = new Vector3(d, d * 0.78f, 1f);
                _groundRingSr.transform.Rotate(0f, 0f, Mathf.Lerp(48f, 225f, t) * dt);
                _groundRingSr.color = Color.Lerp(new Color(0.42f, 0.96f, 0.96f, 0.48f), new Color(1.0f, 0.90f, 0.56f, 0.98f), t);
            }

            // 28 spirit motes spiraling inward from across the glade into the sword hilt!
            for (int i = 0; i < _sparks.Length; i++)
            {
                float r = Mathf.Lerp(2.85f, 0.14f, SmoothStep(t));
                float ang = _sparkPhases[i] + _elapsed * Mathf.Lerp(1.4f, 5.4f, t);
                float y = Mathf.Lerp(0.25f, 1.45f, t) + Mathf.Sin(ang * 2f) * 0.22f;
                _sparks[i].localPosition = new Vector3(Mathf.Cos(ang) * r, y, 0f);
                Color c = _sparkSrs[i].color;
                c.a = Mathf.Lerp(0.42f, 1.0f, Mathf.Clamp01(t * 2.0f));
                _sparkSrs[i].color = c;
            }

            // Keep Aren visibly framed with a crisp subtle warm-emerald aura strictly BELOW Aren's sorting layer!
            if (_heroAuraSr != null && _player != null)
            {
                _heroAuraSr.transform.position = _player.transform.position + new Vector3(0f, 0.14f, 0f);
                float hs = 1.15f + Mathf.Sin(_elapsed * 6.5f) * 0.10f + t * 0.28f;
                _heroAuraSr.transform.localScale = new Vector3(hs, hs * 0.68f, 1f);
                _heroAuraSr.transform.Rotate(0f, 0f, -65f * dt);
                _heroAuraSr.color = new Color(0.42f, 0.88f, 0.72f, Mathf.Lerp(0.18f, 0.48f, SmoothStep(t)));
            }

            // Rising stone-unseal rumble as blade begins breaking free
            if (t > 0.32f && CombatFeelManager.Instance != null)
            {
                CombatFeelManager.Instance.TriggerCameraShake(UnityEngine.Random.insideUnitCircle.normalized, 0.030f + 0.070f * easeIn, 0.08f);
            }

            // At 6.52s: Swap pedestal to empty and smoothly lift the radiant Ancient Sword free from the stone!
            if (_elapsed >= SwordLiftStart)
            {
                if (!_pedestalSwapped)
                {
                    _pedestalSwapped = true;
                    if (_altarRenderer != null && _pedestalEmptySprite != null) _altarRenderer.sprite = _pedestalEmptySprite;
                    if (_swordGlowAura != null) _swordGlowAura.SetActive(false);
                    if (_swordSr != null) _swordSr.gameObject.SetActive(true);
                    NotifySwordExtractedOnce();
                }

                float liftT = Mathf.Clamp01((_elapsed - SwordLiftStart) / (ClimaxTime - SwordLiftStart));
                float liftEase = 1f - (1f - liftT) * (1f - liftT);
                if (_swordSr != null)
                {
                    float jx = Mathf.Sin(_elapsed * 58f) * 0.022f * (1f - liftT * 0.75f);
                    float y = Mathf.Lerp(0.72f, 1.88f, liftEase);
                    _swordSr.transform.localPosition = new Vector3(jx, y, 0f);
                    float sc = Mathf.Lerp(1.0f, 1.28f, liftEase);
                    _swordSr.transform.localScale = new Vector3(sc, sc, 1f);
                    _swordZenithPos = _swordSr.transform.position;

                    if (_swordGlowSr != null)
                    {
                        float gs = Mathf.Lerp(0.32f, 0.56f, liftT);
                        _swordGlowSr.transform.localScale = new Vector3(gs, gs, 1f);
                        _swordGlowSr.color = new Color(0.68f, 0.96f, 0.90f, Mathf.Lerp(0.08f, 0.22f, liftT));
                    }
                }
            }

            if (_altarLight != null)
            {
                _altarLight.intensity = Mathf.Lerp(0.82f, 1.55f, easeIn);
                _altarLight.pointLightOuterRadius = Mathf.Lerp(5.2f, 7.2f, t);
                _altarLight.color = Color.Lerp(new Color(0.43f, 0.92f, 0.86f, 1f), new Color(1.0f, 0.93f, 0.70f, 1f), t * 0.72f);
            }
        }

        private void FireClimaxAwakening()
        {
            _climaxFired = true;
            if (!_pedestalSwapped)
            {
                _pedestalSwapped = true;
                if (_altarRenderer != null && _pedestalEmptySprite != null) _altarRenderer.sprite = _pedestalEmptySprite;
                if (_swordGlowAura != null) _swordGlowAura.SetActive(false);
                if (_swordSr != null) _swordSr.gameObject.SetActive(true);
                NotifySwordExtractedOnce();
            }
            if (_swordSr != null) _swordZenithPos = _swordSr.transform.position;

            // Snap Aren cleanly back onto pull position (stop pull jitter)
            if (_player != null) _player.transform.position = _arenPullPos;

            // Trigger altar burst animation clip + impact camera punch + brief crisp hitstop!
            if (_altarVfxAnim != null && _altarVfxAnim.isActiveAndEnabled &&
                _altarVfxAnim.HasState(0, Animator.StringToHash("resonance_burst")))
            {
                _altarVfxAnim.Play("resonance_burst", 0, 0f);
            }

            if (CombatFeelManager.Instance != null)
            {
                CombatFeelManager.Instance.TriggerHitstop(isHeavy: true);
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.22f, 0.30f);
            }

            // Safely push any nearby enemies outside the sacred dais perimeter!
            RepelNearbyEnemiesFromDais();

            // Peak white-gold screen flash!
            if (_flashImg != null)
            {
                _flashImg.color = new Color(1.0f, 0.98f, 0.88f, 0.74f);
            }
        }

        private void UpdateAct3_ClimaxAndSlash(float dt)
        {
            float t = Mathf.Clamp01((_elapsed - ClimaxTime) / (Act3End - ClimaxTime));
            float burstT = Mathf.Clamp01((_elapsed - ClimaxTime) / 1.55f);
            float easeOut = 1f - Mathf.Pow(1f - burstT, 3f);

            // Fade white-gold screen flash smoothly
            if (_flashImg != null)
            {
                float flashAlpha = Mathf.Clamp01(1f - (_elapsed - ClimaxTime) / 0.52f);
                _flashImg.color = new Color(1.0f, 0.98f, 0.88f, flashAlpha * flashAlpha * 0.76f);
            }

            // Gently widen camera slightly so the towering Holy Pillar, Aren & Banner frame heroically
            if (_camFollow != null)
            {
                _camFollow.UpdateCinematicOverride(_altarPos + new Vector3(0f, 0.34f, 0f), Mathf.Lerp(0.71f, 0.85f, SmoothStep(t)), panSpeed: 2.0f);
            }

            // Vertical Cutscene_HolyPillar intentionally omitted (no vertical translucent rectangle over rear monolith!)
            if (_pillarSr != null)
            {
                _pillarSr.color = Color.clear;
            }

            if (_heroRimGlowSr != null && _player != null)
            {
                _heroRimGlowSr.transform.position = _player.transform.position + new Vector3(0f, 0.44f, 0f);
                _heroRimGlowSr.color = new Color(0.98f, 0.88f, 0.56f, Mathf.Clamp01(1f - burstT * 0.72f) * 0.42f);
            }

            // 8-point starburst flash at zenith
            if (_starFlareSr != null)
            {
                float fs = Mathf.Lerp(0.85f, 3.8f, easeOut);
                _starFlareSr.transform.localScale = new Vector3(fs, fs, 1f);
                _starFlareSr.transform.Rotate(0f, 0f, 65f * dt);
                _starFlareSr.color = new Color(1.0f, 0.96f, 0.78f, Mathf.Clamp01(1f - burstT * burstT));
            }

            // Dual concentric shockwaves sweeping across the glade
            if (_waveOuterSr != null)
            {
                float d = Mathf.Lerp(1.0f, 6.8f, easeOut);
                _waveOuterSr.transform.localScale = new Vector3(d, d * 0.78f, 1f);
                _waveOuterSr.color = new Color(0.44f, 0.98f, 0.96f, Mathf.Clamp01(1f - burstT) * 0.92f);
            }
            if (_waveInnerSr != null)
            {
                float d2 = Mathf.Lerp(0.7f, 4.9f, easeOut);
                _waveInnerSr.transform.localScale = new Vector3(d2, d2 * 0.78f, 1f);
                _waveInnerSr.transform.Rotate(0f, 0f, -105f * dt);
                _waveInnerSr.color = new Color(1.0f, 0.86f, 0.44f, Mathf.Clamp01(1f - burstT * 1.06f) * 0.95f);
            }

            if (_groundRingSr != null)
            {
                Color c = _groundRingSr.color;
                c.a = Mathf.Clamp01(1f - burstT * 1.12f);
                _groundRingSr.color = c;
            }

            if (_heroAuraSr != null && _player != null)
            {
                _heroAuraSr.transform.position = _player.transform.position + new Vector3(0f, 0.14f, 0f);
                float hs = Mathf.Lerp(1.45f, 2.15f, easeOut);
                _heroAuraSr.transform.localScale = new Vector3(hs, hs * 0.68f, 1f);
                _heroAuraSr.transform.Rotate(0f, 0f, -90f * dt);
                _heroAuraSr.color = new Color(0.48f, 0.92f, 0.78f, Mathf.Clamp01(1f - burstT * 0.90f) * 0.56f);
            }

            // Exploding starlight shards radiating outward
            for (int i = 0; i < _sparks.Length; i++)
            {
                float dist = easeOut * _sparkSpeeds[i] * 1.15f;
                float lift = Mathf.Sin(burstT * Mathf.PI) * 0.62f + burstT * 0.50f;
                _sparks[i].localPosition = new Vector3(_sparkDirs[i].x * dist, 1.55f + _sparkDirs[i].y * dist * 0.76f + lift, 0f);
                Color c = _sparkSrs[i].color;
                c.a = Mathf.Clamp01(1f - burstT * 0.90f);
                _sparkSrs[i].color = c;
            }

            // Hover sword majestically at zenith (7.40-8.20), then arc smoothly into Aren's hand (8.20-8.95)!
            if (_elapsed < SwordFlyStart)
            {
                if (_swordSr != null)
                {
                    float ht = (_elapsed - ClimaxTime) / (SwordFlyStart - ClimaxTime);
                    _swordSr.transform.localPosition = new Vector3(0f, 1.88f + Mathf.Sin(ht * Mathf.PI) * 0.16f, 0f);
                    _swordZenithPos = _swordSr.transform.position;
                }
                _player?.DriveCutsceneMove(_arenPullPos, 0f, Vector2.up, dt);
            }
            else if (_elapsed < SwordCatchTime)
            {
                float ft = Mathf.Clamp01((_elapsed - SwordFlyStart) / (SwordCatchTime - SwordFlyStart));
                float sm = SmoothStep(ft);
                Vector3 handPos = _player != null
                    ? _player.transform.position + new Vector3(0f, 0.38f, 0f)
                    : _altarPos + new Vector3(0f, -0.30f, 0f);

                if (_swordSr != null)
                {
                    Vector3 pos = Vector3.Lerp(_swordZenithPos, handPos, sm);
                    pos.y += Mathf.Sin(sm * Mathf.PI) * 0.68f;
                    _swordSr.transform.position = pos;
                    _swordSr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -360f, sm));
                    float sc = Mathf.Lerp(1.28f, 0.50f, sm);
                    _swordSr.transform.localScale = new Vector3(sc, sc, 1f);

                    _trailSpawnTimer -= dt;
                    if (_trailSpawnTimer <= 0f)
                    {
                        _trailSpawnTimer = 0.045f;
                        SwordPullCeremonyVfx.SpawnCombatDrawGlint(pos, Vector2.up);
                    }
                }
                _player?.DriveCutsceneMove(_arenPullPos, 0f, Vector2.up, dt);
            }
            else
            {
                if (!_swordCaughtAndUnlocked)
                {
                    UnlockSwordAndTriggerSlash();
                }
                _player?.TickCutsceneShowcaseSlash(dt);
            }

            if (_altarLight != null)
            {
                _altarLight.intensity = Mathf.Lerp(2.85f, 0.90f, t);
            }
        }

        private void UnlockSwordAndTriggerSlash()
        {
            if (_swordCaughtAndUnlocked) return;
            _swordCaughtAndUnlocked = true;

            if (_swordSr != null) _swordSr.gameObject.SetActive(false);

            // Unlock Ancient Sword in PlayerProgressState & equip Aren's weapon visuals BEFORE heroic slash!
            _onSwordUnlocked?.Invoke();

            if (_player != null)
            {
                _player.TriggerCutsceneShowcaseSlash(new Vector2(0.86f, -0.34f));
            }
        }

        private void UpdateAct4_Resolution(float dt)
        {
            float t = Mathf.Clamp01((_elapsed - Act3End) / (TotalDuration - Act3End));

            // Clear climax VFX remnants cleanly
            if (_pillarSr != null) _pillarSr.color = Color.clear;
            if (_starFlareSr != null) _starFlareSr.color = Color.clear;
            if (_waveOuterSr != null) _waveOuterSr.color = Color.clear;
            if (_waveInnerSr != null) _waveInnerSr.color = Color.clear;
            if (_flashImg != null) _flashImg.color = Color.clear;

            // Smoothly lift twilight canopy veil back to natural sunlit Map 1B glade
            SetVeilAlpha(Mathf.Lerp(0.46f, 0f, SmoothStep(t)));

            // Begin smooth camera return to exact 64 PPU pixel-perfect lock on Aren
            if (!_cameraReturning && t >= 0.32f)
            {
                _cameraReturning = true;
                _camFollow?.EndCinematicOverride(returnSpeed: 3.4f);
            }

            // Gently drift golden sparkles upward as serenity returns
            for (int i = 0; i < _sparks.Length; i++)
            {
                float x = _sparkDirs[i].x * 2.35f + Mathf.Sin(_elapsed * 1.2f + _sparkPhases[i]) * 0.28f;
                float y = 0.35f + t * (1.85f + (_sparkSpeeds[i] * 0.38f));
                _sparks[i].localPosition = new Vector3(x, y, 0f);
                Color c = _sparkSrs[i].color;
                c.a = Mathf.Sin(t * Mathf.PI) * 0.62f;
                _sparkSrs[i].color = c;
            }

            if (_heroRimGlowSr != null) _heroRimGlowSr.color = Color.clear;

            if (_altarLight != null)
            {
                float nightAmt = Mathf.Clamp01(Shader.GetGlobalFloat("_GlobalNightAmount"));
                float targetIntensity = _keepAltarLightWarm ? Mathf.Lerp(0.10f, 0.38f, nightAmt) : 0.10f;
                float targetRadius = _keepAltarLightWarm ? Mathf.Lerp(2.8f, 5.0f, nightAmt) : 2.8f;
                _altarLight.intensity = Mathf.Lerp(0.65f, targetIntensity, SmoothStep(t));
                _altarLight.pointLightOuterRadius = Mathf.Lerp(5.4f, targetRadius, SmoothStep(t));
            }

            _player?.TickCutsceneShowcaseSlash(dt);
        }

        // =========================================================================
        // Cinema UI Animations, Subtitles, Banner & Hold-to-Skip
        // =========================================================================

        private void UpdateCinemaChrome(float dt)
        {
            // Letterbox bars slide in smoothly (0.00-0.60s) and slide out smoothly (12.90-13.75s)
            float inT = Mathf.Clamp01(_elapsed / 0.60f);
            float outT = _elapsed > 12.90f ? Mathf.Clamp01((_elapsed - 12.90f) / 0.85f) : 0f;
            float barProgress = SmoothStep(inT) * (1f - SmoothStep(outT));

            const float barHeight = 118f;
            if (_topBarRt != null)
                _topBarRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(barHeight + 4f, 0f, barProgress));
            if (_botBarRt != null)
                _botBarRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-(barHeight + 4f), 0f, barProgress));

            if (_vignetteImg != null)
            {
                float vigAlpha = barProgress * 0.64f;
                _vignetteImg.color = new Color(0.03f, 0.04f, 0.08f, vigAlpha);
            }
        }

        private void UpdateSubtitles()
        {
            if (_subtitleText == null || _subtitleGroup == null) return;

            string text = string.Empty;
            float alpha = 0f;

            // Spacious ~3.2-3.4s display windows so every Vietnamese line is effortless to read!
            if (_elapsed >= 0.45f && _elapsed < 3.80f)
            {
                text = "<color=#F2D27A>Aren:</color>  \"Thanh Kiếm Cổ gia truyền... chưa một pháp sư nào ở Mộc Khê từng lay chuyển nổi.\"";
                alpha = ComputeFadeWindow(_elapsed, 0.45f, 3.80f, 0.32f);
            }
            else if (_elapsed >= 4.05f && _elapsed < 7.30f)
            {
                text = "<color=#F2D27A>Aren:</color>  \"Không bị đẩy lùi... Nó đang cộng hưởng với cơ thể không có ma lực này?!\"";
                alpha = ComputeFadeWindow(_elapsed, 4.05f, 7.30f, 0.30f);
            }
            else if (_elapsed >= 9.65f && _elapsed < 13.00f)
            {
                text = "<color=#F2D27A>Aren:</color>  \"Ánh sáng cổ xưa đang hướng về phía Bắc... Đài Thờ Cổ và dấu vết của chị Mira!\"";
                alpha = ComputeFadeWindow(_elapsed, 9.65f, 13.00f, 0.34f);
            }

            if (_subtitleText.text != text) _subtitleText.text = text;
            _subtitleGroup.alpha = alpha;
        }

        private void UpdateAwakeningBanner()
        {
            if (_bannerGroup == null || _bannerBandRt == null) return;

            const float start = 8.55f;
            const float end = 11.45f;
            float alpha = ComputeFadeWindow(_elapsed, start, end, 0.38f);
            _bannerGroup.alpha = alpha;

            if (alpha > 0.001f)
            {
                float openT = SmoothStep(Mathf.Clamp01((_elapsed - start) / 0.48f));
                float scaleX = Mathf.Lerp(0.76f, 1.0f, openT);
                _bannerBandRt.localScale = new Vector3(scaleX, 1f, 1f);
            }
        }

        private void HandleHoldToSkip(float dt)
        {
            Keyboard kb = Keyboard.current;
            bool held = kb != null && (kb.spaceKey.isPressed || kb.escapeKey.isPressed);
            if (!held && Gamepad.current != null)
            {
                held = Gamepad.current.buttonEast.isPressed || Gamepad.current.startButton.isPressed;
            }

            if (_skipRequireKeyReleaseFirst)
            {
                if (!held) _skipRequireKeyReleaseFirst = false;
                return;
            }

            if (_elapsed < _skipGraceSeconds) return;

            if (held)
            {
                _skipHold += dt;
                if (_skipHold >= SkipHoldDuration)
                {
                    CompleteCutscene(skipped: true);
                    return;
                }
            }
            else
            {
                _skipHold = Mathf.MoveTowards(_skipHold, 0f, dt * 2.5f);
            }

            if (_skipFillImg != null)
            {
                _skipFillImg.fillAmount = Mathf.Clamp01(_skipHold / SkipHoldDuration);
            }
        }

        private void NotifySwordExtractedOnce()
        {
            if (_swordExtractedNotified) return;
            _swordExtractedNotified = true;
            _onSwordExtracted?.Invoke();
        }

        public void ForceSkipImmediate()
        {
            if (!_completed) CompleteCutscene(skipped: true);
        }

        private void CompleteCutscene(bool skipped)
        {
            if (_completed) return;
            _completed = true;

            // Guarantee EVERY gameplay state change happens identically even if skipped!
            NotifySwordExtractedOnce();
            if (_altarRenderer != null && _pedestalEmptySprite != null)
                _altarRenderer.sprite = _pedestalEmptySprite;
            if (_swordGlowAura != null)
                _swordGlowAura.SetActive(false);
            if (_altarVfxAnim != null)
                _altarVfxAnim.gameObject.SetActive(false);
            if (_altarLight != null)
            {
                float nightAmt = Mathf.Clamp01(Shader.GetGlobalFloat("_GlobalNightAmount"));
                _altarLight.intensity = _keepAltarLightWarm ? Mathf.Lerp(0.10f, 0.38f, nightAmt) : 0.10f;
                _altarLight.pointLightOuterRadius = _keepAltarLightWarm ? Mathf.Lerp(2.8f, 5.0f, nightAmt) : 2.8f;
            }

            RepelNearbyEnemiesFromDais();

            if (!_swordCaughtAndUnlocked)
            {
                _swordCaughtAndUnlocked = true;
                _onSwordUnlocked?.Invoke();
            }

            if (_player != null)
            {
                _player.EndCutsceneChoreography();
                ArenChibiVisuals vis = _player.GetComponent<ArenChibiVisuals>();
                if (vis != null)
                {
                    vis.SetVisualAlpha(1f);
                    vis.SetTint(Color.white);
                }
            }

            if (_camFollow != null)
            {
                if (skipped) _camFollow.SnapEndCinematicOverride();
                else _camFollow.EndCinematicOverride(returnSpeed: 6.5f);
            }

            _finishedGuardUntil = Time.unscaledTime + 0.35f;
            if (_activeInstance == this) _activeInstance = null;

            _onCutsceneFinished?.Invoke();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_activeInstance == this)
            {
                _activeInstance = null;
                if (_camFollow != null)
                {
                    _camFollow.SnapEndCinematicOverride();
                }
            }

            for (int i = 0; i < _ownedSprites.Count; i++)
            {
                Sprite sp = _ownedSprites[i];
                if (sp == null) continue;
                if (sp.texture != null) Destroy(sp.texture);
                Destroy(sp);
            }
            _ownedSprites.Clear();
        }

        private void RepelNearbyEnemiesFromDais()
        {
            RpgEnemyController[] enemies = FindObjectsByType<RpgEnemyController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null)
                {
                    enemies[i].PushAwayFromCutsceneShockwave(_altarPos, minSafeDistance: 5.8f);
                }
            }
        }

        private void SetVeilAlpha(float a)
        {
            if (_twilightVeilSr != null)
            {
                _twilightVeilSr.color = new Color(0.05f, 0.06f, 0.14f, Mathf.Clamp01(a));
            }
        }

        // =========================================================================
        // World VFX & uGUI Construction
        // =========================================================================

        private void BuildWorldVfx()
        {
            Material mat = SwordPullCeremonyVfx.UnlitMat;
            _solidWhiteSprite = CreateSolidSprite();

            // 1. World-space twilight veil below AtmosphereFX so glowing runes & Holy Pillar blaze over the dimmed forest!
            GameObject veilGo = new GameObject("Cutscene_TwilightVeil");
            veilGo.transform.SetParent(transform, false);
            veilGo.transform.localPosition = Vector3.zero;
            veilGo.transform.localScale = new Vector3(44f, 34f, 1f);
            _twilightVeilSr = veilGo.AddComponent<SpriteRenderer>();
            _twilightVeilSr.sprite = _solidWhiteSprite;
            _twilightVeilSr.sharedMaterial = mat;
            _twilightVeilSr.sortingLayerName = "Canopy";
            _twilightVeilSr.sortingOrder = 14;
            _twilightVeilSr.color = new Color(0.05f, 0.06f, 0.14f, 0f);

            // 2. Rotating sacred pixel rune ring on stone dais (strictly BELOW Y_Sorted Aren!)
            GameObject ringGo = new GameObject("Cutscene_SacredDaisRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            _groundRingSr = ringGo.AddComponent<SpriteRenderer>();
            _groundRingSr.sprite = SwordPullCeremonyVfx.SacredRingSprite;
            _groundRingSr.sharedMaterial = mat;
            _groundRingSr.sortingLayerName = "Props_Low";
            _groundRingSr.sortingOrder = 10;
            _groundRingSr.color = Color.clear;

            // 3. Levitating Ancient Sword (hidden until SwordLiftStart)
            if (_levitateSwordSprite != null)
            {
                GameObject swordGo = new GameObject("Cutscene_LevitatingSword");
                swordGo.transform.SetParent(transform, false);
                swordGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                _swordSr = swordGo.AddComponent<SpriteRenderer>();
                _swordSr.sprite = _levitateSwordSprite;
                _swordSr.sharedMaterial = mat;
                _swordSr.sortingLayerName = "AtmosphereFX";
                _swordSr.sortingOrder = 15;
                _swordSr.color = Color.white;

                // Soft radial halo behind rising sword (NO StarFlare vertical spike strip!)
                Map1BSwordGladeAssetLibrary map1bLibPre = Map1BSwordGladeAssetLibrary.LoadOptional();
                GameObject glowGo = new GameObject("BladeHaloFlare");
                glowGo.transform.SetParent(swordGo.transform, false);
                _swordGlowSr = glowGo.AddComponent<SpriteRenderer>();
                _swordGlowSr.sprite = (map1bLibPre != null && map1bLibPre.vfxSanctuaryRadialGlow != null)
                    ? map1bLibPre.vfxSanctuaryRadialGlow
                    : Map1BTelegraphVfx.GetSoftDiscSprite();
                _swordGlowSr.sharedMaterial = Map1BTelegraphVfx.SoftAdditiveMat;
                _swordGlowSr.sortingLayerName = "AtmosphereFX";
                _swordGlowSr.sortingOrder = 14;
                _swordGlowSr.color = new Color(0.68f, 0.96f, 0.90f, 0.14f);
                swordGo.SetActive(false);
            }

            // 4. Vertical pillar permanently disabled so no translucent vertical band ever crosses the rear monolith
            Map1BSwordGladeAssetLibrary map1bLib = Map1BSwordGladeAssetLibrary.LoadOptional();
            GameObject pillarGo = new GameObject("Cutscene_HolyPillar");
            pillarGo.transform.SetParent(transform, false);
            pillarGo.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            _pillarSr = pillarGo.AddComponent<SpriteRenderer>();
            _pillarSr.sprite = null;
            _pillarSr.color = Color.clear;
            _pillarSr.enabled = false;
            pillarGo.SetActive(false);

            // Subtle warm golden-jade rim glow behind Aren (Props_Low order 9 — strictly BELOW Y_Sorted Aren!)
            GameObject heroRimGo = new GameObject("Cutscene_HeroRimGlow");
            heroRimGo.transform.SetParent(transform, false);
            _heroRimGlowSr = heroRimGo.AddComponent<SpriteRenderer>();
            _heroRimGlowSr.sprite = (map1bLib != null && map1bLib.vfxSanctuaryRadialGlow != null)
                ? map1bLib.vfxSanctuaryRadialGlow
                : Map1BTelegraphVfx.GetSoftDiscSprite();
            _heroRimGlowSr.sharedMaterial = Map1BTelegraphVfx.SoftAdditiveMat;
            _heroRimGlowSr.sortingLayerName = "Props_Low";
            _heroRimGlowSr.sortingOrder = 9;
            _heroRimGlowSr.color = Color.clear;

            // 5. Blazing 8-point starburst flare
            GameObject flareGo = new GameObject("Cutscene_Starburst");
            flareGo.transform.SetParent(transform, false);
            flareGo.transform.localPosition = new Vector3(0f, 1.72f, 0f);
            _starFlareSr = flareGo.AddComponent<SpriteRenderer>();
            _starFlareSr.sprite = SwordPullCeremonyVfx.StarFlareSprite;
            _starFlareSr.sharedMaterial = mat;
            _starFlareSr.sortingLayerName = "AtmosphereFX";
            _starFlareSr.sortingOrder = 16;
            _starFlareSr.color = Color.clear;

            // 6. Dual concentric shockwaves & Hero Aura pulse — ALL on Props_Low strictly BELOW Y_Sorted Aren!
            _waveOuterSr = CreateWorldRing("Cutscene_WaveCyan", mat, 8);
            _waveInnerSr = CreateWorldRing("Cutscene_WaveGold", mat, 9);
            GameObject heroAuraGo = new GameObject("Cutscene_HeroAwakenAura");
            heroAuraGo.transform.SetParent(transform, false);
            _heroAuraSr = heroAuraGo.AddComponent<SpriteRenderer>();
            _heroAuraSr.sprite = SwordPullCeremonyVfx.SacredRingSprite;
            _heroAuraSr.sharedMaterial = Map1BTelegraphVfx.UnlitMat;
            _heroAuraSr.sortingLayerName = "Props_Low";
            _heroAuraSr.sortingOrder = 11;
            _heroAuraSr.color = Color.clear;

            // 7. 28 Starlight spirit motes
            const int count = 28;
            _sparks = new Transform[count];
            _sparkSrs = new SpriteRenderer[count];
            _sparkDirs = new Vector2[count];
            _sparkSpeeds = new float[count];
            _sparkPhases = new float[count];
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.10f, 0.10f);
                _sparkDirs[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                _sparkSpeeds[i] = UnityEngine.Random.Range(1.9f, 4.2f);
                _sparkPhases[i] = ang;

                GameObject spGo = new GameObject($"SpiritMote_{i}");
                spGo.transform.SetParent(transform, false);
                SpriteRenderer sr = spGo.AddComponent<SpriteRenderer>();
                sr.sprite = SwordPullCeremonyVfx.GlintSprite;
                sr.sharedMaterial = mat;
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = 16;
                sr.color = (i % 3 == 0)
                    ? new Color(1.0f, 0.97f, 0.86f, 0f)
                    : (i % 2 == 0 ? new Color(0.45f, 0.98f, 0.96f, 0f) : new Color(1.0f, 0.86f, 0.44f, 0f));
                float s = UnityEngine.Random.Range(0.45f, 0.88f);
                spGo.transform.localScale = new Vector3(s, s, 1f);

                _sparks[i] = spGo.transform;
                _sparkSrs[i] = sr;
            }
        }

        private SpriteRenderer CreateWorldRing(string name, Material mat, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SwordPullCeremonyVfx.SacredRingSprite;
            sr.sharedMaterial = mat;
            sr.sortingLayerName = "Props_Low";
            sr.sortingOrder = order;
            sr.color = Color.clear;
            return sr;
        }

        private void BuildCinemaCanvas()
        {
            GameObject canvasGo = new GameObject("SwordPullCutscene_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 108;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _vignetteSprite = CreateVignetteSprite(128);
            _bannerGradSprite = CreateBannerGradientSprite(128, 16);

            // 1. Soft radial cinematic vignette
            GameObject vigGo = new GameObject("CinemaVignette", typeof(RectTransform));
            vigGo.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)vigGo.transform);
            _vignetteImg = vigGo.AddComponent<Image>();
            _vignetteImg.sprite = _vignetteSprite;
            _vignetteImg.color = Color.clear;
            _vignetteImg.raycastTarget = false;

            // 2. White-Gold climax screen flash
            GameObject flashGo = new GameObject("ClimaxFlash", typeof(RectTransform));
            flashGo.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)flashGo.transform);
            _flashImg = flashGo.AddComponent<Image>();
            _flashImg.color = Color.clear;
            _flashImg.raycastTarget = false;

            // 3. Top & Bottom Letterbox Bars (118px with antique gold hairline edge)
            _topBarRt = CreateLetterboxBar(canvasGo.transform, isTop: true, height: 118f);
            _botBarRt = CreateLetterboxBar(canvasGo.transform, isTop: false, height: 118f);

            // 4. Cinematic Subtitle inside bottom letterbox (25px crisp Roboto with gold speaker prefix)
            Font boldFont = GameFontProvider.UiBoldFont;
            Font displayFont = GameFontProvider.DisplayFont;

            GameObject subGo = new GameObject("CinemaSubtitle", typeof(RectTransform));
            subGo.transform.SetParent(_botBarRt, false);
            RectTransform srt = (RectTransform)subGo.transform;
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(-28f, 2f);
            srt.sizeDelta = new Vector2(1320f, 74f);

            _subtitleGroup = subGo.AddComponent<CanvasGroup>();
            _subtitleGroup.alpha = 0f;

            CrispUiText st = subGo.AddComponent<CrispUiText>();
            st.font = boldFont;
            st.fontSize = 25;
            st.supportRichText = true;
            st.alignment = TextAnchor.MiddleCenter;
            st.color = new Color(0.98f, 0.96f, 0.89f, 1f);
            st.horizontalOverflow = HorizontalWrapMode.Wrap;
            st.raycastTarget = false;
            Shadow ssh = subGo.AddComponent<Shadow>();
            ssh.effectColor = new Color(0.02f, 0.02f, 0.03f, 0.96f);
            ssh.effectDistance = new Vector2(1.6f, -1.6f);
            _subtitleText = st;

            // 5. Medieval Awakening Title Banner (upper center, cleanly above the Altar & Aren!)
            GameObject banGo = new GameObject("AwakeningBanner", typeof(RectTransform));
            banGo.transform.SetParent(canvasGo.transform, false);
            _bannerBandRt = (RectTransform)banGo.transform;
            _bannerBandRt.anchorMin = new Vector2(0.5f, 1f);
            _bannerBandRt.anchorMax = new Vector2(0.5f, 1f);
            _bannerBandRt.pivot = new Vector2(0.5f, 1f);
            _bannerBandRt.anchoredPosition = new Vector2(0f, -142f);
            _bannerBandRt.sizeDelta = new Vector2(820f, 126f);

            _bannerGroup = banGo.AddComponent<CanvasGroup>();
            _bannerGroup.alpha = 0f;

            Image banBg = banGo.AddComponent<Image>();
            banBg.sprite = _bannerGradSprite;
            banBg.color = new Color(0.08f, 0.06f, 0.05f, 0.86f);
            banBg.raycastTarget = false;

            // Ornamental top & bottom gold hairlines
            CreateBannerLine(banGo.transform, y: -4f, width: 640f, color: new Color(0.96f, 0.82f, 0.44f, 0.88f));
            CreateBannerLine(banGo.transform, y: -120f, width: 640f, color: new Color(0.96f, 0.82f, 0.44f, 0.88f));

            GameObject titleGo = new GameObject("BannerTitle", typeof(RectTransform));
            titleGo.transform.SetParent(banGo.transform, false);
            RectTransform trt = (RectTransform)titleGo.transform;
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -16f);
            trt.sizeDelta = new Vector2(760f, 54f);
            CrispUiText tt = titleGo.AddComponent<CrispUiText>();
            tt.font = displayFont;
            tt.fontSize = 42;
            tt.alignment = TextAnchor.MiddleCenter;
            tt.color = new Color(1.00f, 0.90f, 0.54f, 1f);
            tt.text = "KIẾM CỔ THỨC TỈNH";
            tt.raycastTarget = false;
            Shadow tsh = titleGo.AddComponent<Shadow>();
            tsh.effectColor = new Color(0.04f, 0.02f, 0.01f, 0.96f);
            tsh.effectDistance = new Vector2(2f, -2f);

            GameObject subBanGo = new GameObject("BannerSub", typeof(RectTransform));
            subBanGo.transform.SetParent(banGo.transform, false);
            RectTransform sbrt = (RectTransform)subBanGo.transform;
            sbrt.anchorMin = new Vector2(0.5f, 1f);
            sbrt.anchorMax = new Vector2(0.5f, 1f);
            sbrt.pivot = new Vector2(0.5f, 1f);
            sbrt.anchoredPosition = new Vector2(0f, -74f);
            sbrt.sizeDelta = new Vector2(740f, 34f);
            CrispUiText sbt = subBanGo.AddComponent<CrispUiText>();
            sbt.font = boldFont;
            sbt.fontSize = 20;
            sbt.alignment = TextAnchor.MiddleCenter;
            sbt.color = new Color(0.76f, 0.97f, 0.98f, 0.96f);
            sbt.text = "◆  Thanh Kiếm Của Ba Thánh Ấn  ◆";
            sbt.raycastTarget = false;
            Shadow sbsh = subBanGo.AddComponent<Shadow>();
            sbsh.effectColor = new Color(0.02f, 0.03f, 0.04f, 0.95f);
            sbsh.effectDistance = new Vector2(1.4f, -1.4f);

            // 6. Hold-to-Skip Hint (top-right inside upper letterbox — never collides with bottom subtitles!)
            GameObject skipGo = new GameObject("HoldSkipHint", typeof(RectTransform));
            skipGo.transform.SetParent(_topBarRt, false);
            RectTransform skrt = (RectTransform)skipGo.transform;
            skrt.anchorMin = new Vector2(1f, 0.5f);
            skrt.anchorMax = new Vector2(1f, 0.5f);
            skrt.pivot = new Vector2(1f, 0.5f);
            skrt.anchoredPosition = new Vector2(-34f, 0f);
            skrt.sizeDelta = new Vector2(236f, 36f);

            GameObject skLblGo = new GameObject("Label", typeof(RectTransform));
            skLblGo.transform.SetParent(skipGo.transform, false);
            RectTransform sklrt = (RectTransform)skLblGo.transform;
            sklrt.anchorMin = new Vector2(0f, 1f);
            sklrt.anchorMax = new Vector2(1f, 1f);
            sklrt.pivot = new Vector2(0.5f, 1f);
            sklrt.anchoredPosition = Vector2.zero;
            sklrt.sizeDelta = new Vector2(0f, 24f);
            CrispUiText skt = skLblGo.AddComponent<CrispUiText>();
            skt.font = boldFont;
            skt.fontSize = 14;
            skt.alignment = TextAnchor.MiddleRight;
            skt.color = new Color(0.74f, 0.70f, 0.62f, 0.82f);
            skt.text = "[Giữ Space / ESC] Bỏ qua";
            skt.raycastTarget = false;
            _skipHintText = skt;

            GameObject barBgGo = new GameObject("SkipBarBg", typeof(RectTransform));
            barBgGo.transform.SetParent(skipGo.transform, false);
            RectTransform bbrt = (RectTransform)barBgGo.transform;
            bbrt.anchorMin = new Vector2(0f, 0f);
            bbrt.anchorMax = new Vector2(1f, 0f);
            bbrt.pivot = new Vector2(0.5f, 0f);
            bbrt.anchoredPosition = new Vector2(0f, 2f);
            bbrt.sizeDelta = new Vector2(0f, 4f);
            Image bbImg = barBgGo.AddComponent<Image>();
            bbImg.color = new Color(0.28f, 0.24f, 0.20f, 0.65f);
            bbImg.raycastTarget = false;

            GameObject barFillGo = new GameObject("SkipBarFill", typeof(RectTransform));
            barFillGo.transform.SetParent(barBgGo.transform, false);
            Stretch((RectTransform)barFillGo.transform);
            _skipFillImg = barFillGo.AddComponent<Image>();
            _skipFillImg.sprite = _solidWhiteSprite;
            _skipFillImg.type = Image.Type.Filled;
            _skipFillImg.fillMethod = Image.FillMethod.Horizontal;
            _skipFillImg.fillAmount = 0f;
            _skipFillImg.color = new Color(0.98f, 0.84f, 0.42f, 1f);
            _skipFillImg.raycastTarget = false;
        }

        private RectTransform CreateLetterboxBar(Transform parent, bool isTop, float height)
        {
            GameObject go = new GameObject(isTop ? "Letterbox_Top" : "Letterbox_Bottom", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = isTop ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
            rt.anchorMax = isTop ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
            rt.pivot = isTop ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, isTop ? height + 4f : -(height + 4f));
            rt.sizeDelta = new Vector2(0f, height);

            Image img = go.AddComponent<Image>();
            img.color = new Color(0.03f, 0.025f, 0.025f, 0.96f);
            img.raycastTarget = false;

            // Crisp gold hairline edge bordering the gameplay viewport
            GameObject trim = new GameObject("GoldTrim", typeof(RectTransform));
            trim.transform.SetParent(go.transform, false);
            RectTransform trt = (RectTransform)trim.transform;
            trt.anchorMin = isTop ? new Vector2(0f, 0f) : new Vector2(0f, 1f);
            trt.anchorMax = isTop ? new Vector2(1f, 0f) : new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = Vector2.zero;
            trt.sizeDelta = new Vector2(0f, 2f);
            Image tImg = trim.AddComponent<Image>();
            tImg.color = new Color(0.76f, 0.60f, 0.30f, 0.55f);
            tImg.raycastTarget = false;

            return rt;
        }

        private void CreateBannerLine(Transform parent, float y, float width, Color color)
        {
            GameObject go = new GameObject("OrnamentLine", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(width, 2f);
            Image img = go.AddComponent<Image>();
            img.sprite = _bannerGradSprite;
            img.color = color;
            img.raycastTarget = false;
        }

        // =========================================================================
        // Procedural Sprite & Math Helpers
        // =========================================================================

        private Sprite CreateSolidSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite CreateVignetteSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float r = Mathf.Sqrt(nx * nx * 0.85f + ny * ny * 1.15f);
                    float a = Mathf.Clamp01((r - 0.52f) / 0.78f);
                    cols[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite CreateBannerGradientSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] cols = new Color[w * h];
            float half = (w - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs(x - half) / half;
                    float a = 1f - SmoothStep(Mathf.Clamp01((nx - 0.45f) / 0.55f));
                    cols[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static float SmoothStep(float x)
        {
            float c = Mathf.Clamp01(x);
            return c * c * (3f - 2f * c);
        }

        private static float ComputeFadeWindow(float now, float start, float end, float fadeDur)
        {
            if (now < start || now > end) return 0f;
            float fadeIn = Mathf.Clamp01((now - start) / Mathf.Max(0.01f, fadeDur));
            float fadeOut = Mathf.Clamp01((end - now) / Mathf.Max(0.01f, fadeDur));
            return SmoothStep(Mathf.Min(fadeIn, fadeOut));
        }
    }
}
