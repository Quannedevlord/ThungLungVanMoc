using System;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems.Boss
{
    /// <summary>
    /// Secrets-of-Grindea-style UGUI Boss Cutscene controller for Map 1D ("Hộ Vệ Cổ Điện").
    /// - Zero TextMeshPro (100% UGUI + GameFontProvider).
    /// - New Input System ONLY (Keyboard.current / Mouse.current).
    /// - Guarantees safe restore of Time.timeScale = 1f, camera override, and player unlock
    ///   on completion, ESC-hold skip, sceneLoaded, OnDisable, or OnDestroy.
    /// - Retry UX: remembers HasSeenIntroThisRun so death-retries skip dialogue & splash card
    ///   and play only a fast ~0.9s awakening + "CHIẾN!" stamp.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossCutsceneHud : MonoBehaviour
    {
        private enum Mode
        {
            None = 0,
            IntroWake = 1,
            IntroDialogue = 2,
            IntroSplash = 3,
            IntroFightStamp = 4,
            OutroDialogue = 5
        }

        private static BossCutsceneHud _instance;
        private static float _recentlyFinishedUntil = -10f;

        public static bool IsPlaying { get; private set; }
        public static bool IsIntroPlaying { get; private set; }
        public static bool IsOutroPlaying { get; private set; }
        public static bool HideBossHealthBar => IsIntroPlaying || IsOutroPlaying;
        public static bool RecentlyFinished => Time.unscaledTime < _recentlyFinishedUntil;
        public static bool HasSeenIntroThisRun { get; private set; }

        public static void ResetRunIntroFlag()
        {
            HasSeenIntroThisRun = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _recentlyFinishedUntil = -10f;
            IsPlaying = false;
            IsIntroPlaying = false;
            IsOutroPlaying = false;
            HasSeenIntroThisRun = false;
        }

        public static BossCutsceneHud EnsureExists()
        {
            if (_instance != null) return _instance;
            GameObject host = new GameObject("[BossCutsceneHud]");
            _instance = host.AddComponent<BossCutsceneHud>();
            DontDestroyOnLoad(host);
            return _instance;
        }

        // Runtime state
        private Mode _mode = Mode.None;
        private BossGuardianController _boss;
        private BossGuardianConfig _config;
        private CameraFollow2D _camFollow;
        private bool _isFirstRun;
        private bool _swappedToStanding;
        private bool _wakeFlashFired;
        private bool _wakeSecondRingFired;
        private bool _splashImpactFired;
        private bool _stampImpactFired;
        private float _stepTimer;
        private float _escHoldTimer;
        private Action _onSwapToStanding;
        private Action _onComplete;

        // Dialogue typewriter state
        private string[] _dialogueLines;
        private int _dialogueIndex;
        private float _charTimer;
        private int _visibleChars;
        private float _lineCompleteIdleTimer;
        private int _lastBlipCharCount;

        // UI references
        private Canvas _canvas;
        private CanvasGroup _rootGroup;

        // Backdrop veil (Splash card)
        private Image _backdropVeilImg;

        // Top-right Skip Pill
        private GameObject _skipPillGo;
        private Image _skipFillImg;
        private Text _skipLabelText;

        // Dialogue Panel
        private GameObject _dialogueRootGo;
        private RectTransform _dialoguePanelRt;
        private Image _dialoguePortraitImg;
        private Text _dialogueSpeakerText;
        private Text _dialogueBodyText;
        private Text _dialogueHintText;

        // Secrets-of-Grindea Splash Card
        private GameObject _splashRootGo;
        private RectTransform _splashBandRt;
        private RectTransform _splashPortraitRt;
        private Image _splashPortraitImg;
        private RectTransform _splashTextColRt;
        private Text _splashSubtitleText;
        private Text _splashTitleText;
        private CanvasGroup _splashGroup;

        // Center "CHIẾN!" Fight Stamp
        private GameObject _stampRootGo;
        private RectTransform _stampContainerRt;
        private CanvasGroup _stampGroup;
        private Text _stampText;

        private Sprite _whiteSprite;

        private const float EscHoldSkipDuration = 0.60f;
        private const float WakeStepDuration = 0.92f;
        private const float SplashStepDuration = 1.75f;
        private const float FightStampDuration = 0.56f;
        private const float TypewriterCharsPerSec = 40f;
        private const float DialogueAutoAdvanceIdle = 4.4f;

        private static readonly string[] DefaultIntroLines =
        {
            "Kẻ mang kiếm cổ... ngươi dám đánh thức lời thề ngàn năm ư?",
            "Bước qua xác ta nếu ngươi muốn chạm vào cánh cổng phía sau."
        };

        private static readonly string[] DefaultOutroLines =
        {
            "Ánh kiếm ấy... cuối cùng cũng cắt đứt xiềng xích Sương Rỗng.",
            "Hãy đi tiếp, người thừa kế... phong ấn này giờ thuộc về ngươi."
        };

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUi();
            HideAllPanels();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            ForceAbortAndRestore();
        }

        private void OnDestroy()
        {
            ForceAbortAndRestore();
            if (_instance == this) _instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (string.Equals(scene.name, "MainMenu", StringComparison.OrdinalIgnoreCase))
            {
                ResetRunIntroFlag();
            }

            if (IsPlaying)
            {
                ForceAbortAndRestore();
            }
        }

        // =========================================================================
        // Public Entry Points
        // =========================================================================

        public void PlayIntroCutscene(
            BossGuardianController boss,
            BossGuardianConfig config,
            bool isFirstRun,
            Action onSwapToStanding,
            Action onComplete)
        {
            ForceAbortAndRestore();

            _boss = boss;
            _config = config != null ? config : BossGuardianConfig.LoadOrDefault();
            _isFirstRun = isFirstRun;
            _onSwapToStanding = onSwapToStanding;
            _onComplete = onComplete;
            _swappedToStanding = false;
            _wakeFlashFired = false;
            _wakeSecondRingFired = false;
            _splashImpactFired = false;
            _stampImpactFired = false;
            _escHoldTimer = 0f;

            ResolveCamera();
            LockPlayerImmediately();

            IsPlaying = true;
            IsIntroPlaying = true;
            IsOutroPlaying = false;

            if (_rootGroup != null) _rootGroup.alpha = 1f;
            HideAllPanels();
            SetSkipPillVisible(true);

            // Pan gently toward Boss + 0.92x zoom during awakening
            if (_camFollow != null && _boss != null)
            {
                _camFollow.BeginCinematicOverride(_boss.transform.position + new Vector3(0f, 0.72f, 0f), zoomMultiplier: 0.92f, panSpeed: 4.5f);
            }

            _mode = Mode.IntroWake;
            _stepTimer = 0f;
        }

        public void PlayOutroCutscene(
            BossGuardianController boss,
            BossGuardianConfig config,
            Action onComplete)
        {
            ForceAbortAndRestore();

            _boss = boss;
            _config = config != null ? config : BossGuardianConfig.LoadOrDefault();
            _onSwapToStanding = null;
            _onComplete = onComplete;
            _escHoldTimer = 0f;

            ResolveCamera();
            LockPlayerImmediately();

            IsPlaying = true;
            IsIntroPlaying = false;
            IsOutroPlaying = true;

            if (_rootGroup != null) _rootGroup.alpha = 1f;
            HideAllPanels();
            SetSkipPillVisible(true);

            string[] lines = (_config.outroDialogueLines != null && _config.outroDialogueLines.Length > 0)
                ? _config.outroDialogueLines
                : DefaultOutroLines;

            BeginDialogue(lines, isOutro: true);
            _mode = Mode.OutroDialogue;
            _stepTimer = 0f;
        }

        public void ForceAbortAndRestore()
        {
            bool wasPlaying = IsPlaying;
            _mode = Mode.None;
            IsPlaying = false;
            IsIntroPlaying = false;
            IsOutroPlaying = false;
            _escHoldTimer = 0f;
            _onSwapToStanding = null;
            _onComplete = null;
            _boss = null;

            HideAllPanels();
            if (_rootGroup != null) _rootGroup.alpha = 0f;

            if (wasPlaying)
            {
                if (!EscMenuHud.IsMenuOpen) Time.timeScale = 1f;
                if (_camFollow != null) _camFollow.EndCinematicOverride(6.0f);
                _recentlyFinishedUntil = Time.unscaledTime + 0.35f;
            }
        }

        // =========================================================================
        // Update Loop
        // =========================================================================

        private void Update()
        {
            if (_mode == Mode.None) return;

            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // Check ESC hold-to-skip first (intercepted cleanly before EscMenuHud!)
            if (TickEscHoldSkip(udt))
            {
                return;
            }

            switch (_mode)
            {
                case Mode.IntroWake:
                    TickIntroWake(udt);
                    break;
                case Mode.IntroDialogue:
                    TickDialogue(udt, isOutro: false);
                    break;
                case Mode.IntroSplash:
                    TickIntroSplash(udt);
                    break;
                case Mode.IntroFightStamp:
                    TickFightStamp(udt);
                    break;
                case Mode.OutroDialogue:
                    TickDialogue(udt, isOutro: true);
                    break;
            }
        }

        private bool TickEscHoldSkip(float udt)
        {
            Keyboard kb = Keyboard.current;
            bool holdingEsc = kb != null && kb.escapeKey.isPressed;

            if (holdingEsc)
            {
                _escHoldTimer += udt;
            }
            else if (_escHoldTimer > 0f)
            {
                _escHoldTimer = Mathf.Max(0f, _escHoldTimer - udt * 3.5f);
            }

            float ratio = Mathf.Clamp01(_escHoldTimer / EscHoldSkipDuration);
            if (_skipFillImg != null)
            {
                _skipFillImg.fillAmount = ratio;
                _skipFillImg.color = Color.Lerp(new Color(0.85f, 0.72f, 0.36f, 0.95f), new Color(1.0f, 0.94f, 0.68f, 1f), ratio);
            }

            if (_escHoldTimer >= EscHoldSkipDuration)
            {
                SkipCurrentCutscene();
                return true;
            }
            return false;
        }

        private void SkipCurrentCutscene()
        {
            bool wasIntro = IsIntroPlaying;
            Action swapCb = _onSwapToStanding;
            Action doneCb = _onComplete;

            if (wasIntro)
            {
                HasSeenIntroThisRun = true;
                if (!_swappedToStanding)
                {
                    _swappedToStanding = true;
                    swapCb?.Invoke();
                }
            }

            FinishCutsceneCleanly(doneCb, extraEscGrace: 0.48f);
        }

        private void FinishCutsceneCleanly(Action completionCallback, float extraEscGrace = 0.35f)
        {
            _mode = Mode.None;
            IsPlaying = false;
            IsIntroPlaying = false;
            IsOutroPlaying = false;
            _escHoldTimer = 0f;
            _onSwapToStanding = null;
            _onComplete = null;
            _recentlyFinishedUntil = Time.unscaledTime + extraEscGrace;

            HideAllPanels();
            if (_rootGroup != null) _rootGroup.alpha = 0f;

            if (!EscMenuHud.IsMenuOpen) Time.timeScale = 1f;
            if (_camFollow != null) _camFollow.EndCinematicOverride(6.2f);

            completionCallback?.Invoke();
        }

        // =========================================================================
        // Step A: Awakening (~0.92s)
        // =========================================================================

        private void TickIntroWake(float udt)
        {
            _stepTimer += udt;

            Vector3 bossPos = _boss != null ? _boss.transform.position : Vector3.zero;

            // Beat 1 (~0.08s): Cyan core flash + smooth shockwave + soft muted stone-dust puff + micro-shake
            if (!_wakeFlashFired && _stepTimer >= 0.08f)
            {
                _wakeFlashFired = true;
                BossTelegraphVfx.SpawnBossShockwaveVfx(
                    bossPos + new Vector3(0f, 0.35f, 0f),
                    radius: 2.8f,
                    primaryColor: new Color(0.48f, 0.90f, 0.98f, 0.86f),
                    accentColor: new Color(0.84f, 0.96f, 1.0f, 0.82f),
                    shakeIntensity: 0.12f,
                    cfg: _config);

                BossTelegraphVfx.SpawnAmbientBurstParticles(
                    bossPos + new Vector3(0f, 0.36f, 0f),
                    new Color(0.54f, 0.60f, 0.70f, 0.40f),
                    new Color(0.64f, 0.86f, 0.94f, 0.36f),
                    burstCount: 16,
                    speedMin: 1.0f,
                    speedMax: 3.1f,
                    lifetime: 0.48f,
                    sizeMin: 0.14f,
                    sizeMax: 0.25f,
                    cfg: _config);

                if (CombatFeelManager.Instance != null)
                {
                    CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.12f, 0.12f);
                }
                PlayAwakeningSfx(heavy: false);
            }

            // Beat 2 (~0.30s): Swap dormant kneeling statue -> standing P1 multi-part rig + wider cyan-gold ring
            if (!_wakeSecondRingFired && _stepTimer >= 0.30f)
            {
                _wakeSecondRingFired = true;
                if (!_swappedToStanding)
                {
                    _swappedToStanding = true;
                    _onSwapToStanding?.Invoke();
                }

                BossTelegraphVfx.SpawnBossShockwaveVfx(
                    bossPos + new Vector3(0f, 0.14f, 0f),
                    radius: 4.4f,
                    primaryColor: new Color(0.54f, 0.90f, 0.98f, 0.82f),
                    accentColor: new Color(0.95f, 0.82f, 0.56f, 0.78f),
                    shakeIntensity: 0.12f,
                    cfg: _config);

                PlayAwakeningSfx(heavy: true);
            }

            if (_stepTimer >= WakeStepDuration)
            {
                if (_isFirstRun)
                {
                    string[] lines = (_config.introDialogueLines != null && _config.introDialogueLines.Length > 0)
                        ? _config.introDialogueLines
                        : DefaultIntroLines;
                    BeginDialogue(lines, isOutro: false);
                    _mode = Mode.IntroDialogue;
                    _stepTimer = 0f;
                }
                else
                {
                    // Retry UX: skip dialogue & splash card -> jump straight to "CHIẾN!" stamp
                    BeginFightStamp();
                }
            }
        }

        // =========================================================================
        // Step B & Outro: Bottom-Center Dialogue with Portrait & Typewriter
        // =========================================================================

        private void BeginDialogue(string[] lines, bool isOutro)
        {
            _dialogueLines = lines;
            _dialogueIndex = 0;

            if (_dialogueRootGo != null) _dialogueRootGo.SetActive(true);
            if (_dialoguePanelRt != null)
            {
                // BossHealthBarHud fades out on Outro, keeping generous bottom breathing room!
                _dialoguePanelRt.anchoredPosition = new Vector2(0f, isOutro ? 62f : 42f);
            }

            Sprite portrait = ResolvePortraitSprite();
            if (_dialoguePortraitImg != null)
            {
                _dialoguePortraitImg.sprite = portrait;
                _dialoguePortraitImg.enabled = portrait != null;
                // Distinct spectral darkened violet-ghost tint for "Tàn Hồn" during Outro
                _dialoguePortraitImg.color = isOutro
                    ? new Color(0.58f, 0.42f, 0.84f, 0.90f)
                    : Color.white;
            }

            if (_dialogueSpeakerText != null)
            {
                string title = !string.IsNullOrEmpty(_config.bossTitleText) ? _config.bossTitleText : "HỘ VỆ CỔ ĐIỆN";
                _dialogueSpeakerText.text = isOutro ? $"{title} — Tàn Hồn" : title;
                _dialogueSpeakerText.color = isOutro
                    ? new Color(0.92f, 0.72f, 1.0f, 1f)
                    : new Color(0.98f, 0.86f, 0.54f, 1f);
            }

            LoadDialogueLine(0);
        }

        private void LoadDialogueLine(int idx)
        {
            _dialogueIndex = idx;
            _charTimer = 0f;
            _visibleChars = 0;
            _lineCompleteIdleTimer = 0f;
            _lastBlipCharCount = 0;

            if (_dialogueBodyText != null) _dialogueBodyText.text = string.Empty;
            if (_dialogueHintText != null) _dialogueHintText.color = new Color(0.86f, 0.80f, 0.66f, 0.45f);
        }

        private void TickDialogue(float udt, bool isOutro)
        {
            if (_dialogueLines == null || _dialogueIndex >= _dialogueLines.Length)
            {
                AdvanceAfterDialogue(isOutro);
                return;
            }

            string fullLine = _dialogueLines[_dialogueIndex] ?? string.Empty;
            bool lineDone = _visibleChars >= fullLine.Length;

            if (!lineDone)
            {
                _charTimer += udt * TypewriterCharsPerSec;
                int targetChars = Mathf.Min(fullLine.Length, Mathf.FloorToInt(_charTimer));
                if (targetChars > _visibleChars)
                {
                    _visibleChars = targetChars;
                    if (_dialogueBodyText != null)
                    {
                        _dialogueBodyText.text = fullLine.Substring(0, _visibleChars);
                    }

                    // Subtle low stone/chime voice blip every ~3 visible non-space characters
                    if (_visibleChars - _lastBlipCharCount >= 3)
                    {
                        char ch = fullLine[_visibleChars - 1];
                        if (!char.IsWhiteSpace(ch) && ch != '.')
                        {
                            _lastBlipCharCount = _visibleChars;
                            PlayDialogueBlipSfx(isOutro);
                        }
                    }
                }
                lineDone = _visibleChars >= fullLine.Length;
            }
            else
            {
                _lineCompleteIdleTimer += udt;
                if (_dialogueHintText != null)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4.5f);
                    _dialogueHintText.color = new Color(0.96f, 0.88f, 0.64f, pulse);
                }
            }

            bool advancePressed = WasAdvancePressedThisFrame();
            if (advancePressed)
            {
                if (!lineDone)
                {
                    _visibleChars = fullLine.Length;
                    if (_dialogueBodyText != null) _dialogueBodyText.text = fullLine;
                    _lineCompleteIdleTimer = 0f;
                }
                else
                {
                    PlayUiConfirmSfx();
                    if (_dialogueIndex + 1 < _dialogueLines.Length)
                    {
                        LoadDialogueLine(_dialogueIndex + 1);
                    }
                    else
                    {
                        AdvanceAfterDialogue(isOutro);
                    }
                }
            }
            else if (lineDone && _lineCompleteIdleTimer >= DialogueAutoAdvanceIdle)
            {
                if (_dialogueIndex + 1 < _dialogueLines.Length)
                {
                    LoadDialogueLine(_dialogueIndex + 1);
                }
                else
                {
                    AdvanceAfterDialogue(isOutro);
                }
            }
        }

        private void AdvanceAfterDialogue(bool isOutro)
        {
            if (_dialogueRootGo != null) _dialogueRootGo.SetActive(false);

            if (isOutro)
            {
                FinishCutsceneCleanly(_onComplete);
            }
            else
            {
                BeginIntroSplash();
            }
        }

        // =========================================================================
        // Step C: Secrets-of-Grindea Boss Splash Card (~1.75s, First Run Only)
        // =========================================================================

        private void BeginIntroSplash()
        {
            _mode = Mode.IntroSplash;
            _stepTimer = 0f;
            _splashImpactFired = false;

            if (_backdropVeilImg != null)
            {
                _backdropVeilImg.gameObject.SetActive(true);
                _backdropVeilImg.color = new Color(0.05f, 0.04f, 0.09f, 0f);
            }

            if (_splashRootGo != null) _splashRootGo.SetActive(true);
            if (_splashGroup != null) _splashGroup.alpha = 0f;

            Sprite portrait = ResolvePortraitSprite();
            if (_splashPortraitImg != null)
            {
                _splashPortraitImg.sprite = portrait;
                _splashPortraitImg.enabled = portrait != null;
                _splashPortraitImg.color = Color.white;
            }
            if (_splashSubtitleText != null)
            {
                _splashSubtitleText.text = !string.IsNullOrEmpty(_config.bossSubtitleText)
                    ? _config.bossSubtitleText
                    : "Lời Thề Bị Lãng Quên";
            }
            if (_splashTitleText != null)
            {
                _splashTitleText.text = !string.IsNullOrEmpty(_config.bossTitleText)
                    ? _config.bossTitleText
                    : "HỘ VỆ CỔ ĐIỆN";
            }
        }

        private void TickIntroSplash(float udt)
        {
            _stepTimer += udt;

            float inT = Mathf.Clamp01(_stepTimer / 0.24f);
            float easeOut = 1f - (1f - inT) * (1f - inT) * (1f - inT);
            float outT = _stepTimer > SplashStepDuration - 0.24f
                ? Mathf.Clamp01((SplashStepDuration - _stepTimer) / 0.24f)
                : 1f;

            if (!_splashImpactFired && _stepTimer >= 0.08f)
            {
                _splashImpactFired = true;
                PlayAwakeningSfx(heavy: true);
                if (CombatFeelManager.Instance != null)
                {
                    CombatFeelManager.Instance.TriggerCameraShake(Vector2.right, 0.09f, 0.10f);
                }
            }

            if (_backdropVeilImg != null)
            {
                _backdropVeilImg.color = new Color(0.05f, 0.04f, 0.09f, 0.56f * easeOut * outT);
            }
            if (_splashGroup != null)
            {
                _splashGroup.alpha = easeOut * outT;
            }
            if (_splashBandRt != null)
            {
                _splashBandRt.localScale = new Vector3(1f, Mathf.Lerp(0.15f, 1f, easeOut), 1f);
            }
            if (_splashPortraitRt != null)
            {
                float px = Mathf.Lerp(-550f, -352f, easeOut);
                float ps = Mathf.Lerp(0.86f, 1.0f, easeOut);
                _splashPortraitRt.anchoredPosition = new Vector2(px, 2f);
                _splashPortraitRt.localScale = new Vector3(ps, ps, 1f);
            }
            if (_splashTextColRt != null)
            {
                float tx = Mathf.Lerp(360f, 196f, easeOut);
                _splashTextColRt.anchoredPosition = new Vector2(tx, 0f);
            }

            // Allow impatient first-run player to tap Space/E/Click after 0.60s to move to "CHIẾN!"
            bool fastForward = _stepTimer >= 0.60f && WasAdvancePressedThisFrame();
            if (_stepTimer >= SplashStepDuration || fastForward)
            {
                if (_backdropVeilImg != null) _backdropVeilImg.gameObject.SetActive(false);
                if (_splashRootGo != null) _splashRootGo.SetActive(false);
                BeginFightStamp();
            }
        }

        // =========================================================================
        // Step D: Bold Center "CHIẾN!" Stamp (~0.56s)
        // =========================================================================

        private void BeginFightStamp()
        {
            _mode = Mode.IntroFightStamp;
            _stepTimer = 0f;
            _stampImpactFired = false;

            if (_backdropVeilImg != null) _backdropVeilImg.gameObject.SetActive(false);
            if (_splashRootGo != null) _splashRootGo.SetActive(false);
            if (_dialogueRootGo != null) _dialogueRootGo.SetActive(false);

            // Restore camera cleanly to 1.0x follow right as fight begins
            if (_camFollow != null)
            {
                _camFollow.EndCinematicOverride(6.2f);
            }

            if (_stampRootGo != null) _stampRootGo.SetActive(true);
            if (_stampGroup != null) _stampGroup.alpha = 1f;
            if (_stampContainerRt != null) _stampContainerRt.localScale = Vector3.one * 1.48f;
        }

        private void TickFightStamp(float udt)
        {
            _stepTimer += udt;

            if (!_stampImpactFired)
            {
                _stampImpactFired = true;
                if (CombatFeelManager.Instance != null)
                {
                    CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.12f, 0.12f);
                }
                PlayFightStampSfx();
            }

            float punchT = Mathf.Clamp01(_stepTimer / 0.15f);
            float easeOut = 1f - (1f - punchT) * (1f - punchT);
            float scale = Mathf.Lerp(1.48f, 1.00f, easeOut);
            if (_stepTimer > 0.15f && _stepTimer < 0.26f)
            {
                float bounce = Mathf.Sin(((_stepTimer - 0.15f) / 0.11f) * Mathf.PI);
                scale = 1.0f + bounce * 0.06f;
            }

            float fadeOut = _stepTimer > FightStampDuration - 0.18f
                ? Mathf.Clamp01((FightStampDuration - _stepTimer) / 0.18f)
                : 1f;

            if (_stampContainerRt != null) _stampContainerRt.localScale = new Vector3(scale, scale, 1f);
            if (_stampGroup != null) _stampGroup.alpha = fadeOut;

            if (_stepTimer >= FightStampDuration)
            {
                HasSeenIntroThisRun = true;
                FinishCutsceneCleanly(_onComplete);
            }
        }

        // =========================================================================
        // Helpers: Input, Audio, Portrait & Player Lock
        // =========================================================================

        private static bool WasAdvancePressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                return true;
            }
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                return true;
            }
            return false;
        }

        private void ResolveCamera()
        {
            if (_camFollow != null) return;
            _camFollow = Camera.main != null
                ? Camera.main.GetComponent<CameraFollow2D>()
                : FindFirstObjectByType<CameraFollow2D>();
        }

        private static void LockPlayerImmediately()
        {
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null)
            {
                player.ResetMovementVelocity();
            }
        }

        private Sprite ResolvePortraitSprite()
        {
            if (_config != null && _config.bossPortraitSprite != null) return _config.bossPortraitSprite;
            return BossGuardianVisualFactory.GetBodyPhase1(_config);
        }

        private void PlayAwakeningSfx(bool heavy)
        {
            GameAudioManager mgr = GameAudioManager.Instance;
            if (mgr == null) return;
            if (heavy && _config != null && _config.sfxRuneSlam != null)
            {
                mgr.PlayClipOneShot(_config.sfxRuneSlam, 0.82f, 0.88f, 0.96f);
                return;
            }
            if (!heavy && _config != null && _config.sfxShieldBlock != null)
            {
                mgr.PlayClipOneShot(_config.sfxShieldBlock, 0.72f, 0.72f, 0.80f);
                return;
            }
            Chapter1AudioLibrary lib = mgr.Library;
            if (lib != null)
            {
                AudioClip clip = heavy ? lib.sfxSkillLeapSlam : lib.sfxSkillGuardBlock;
                if (clip != null) mgr.PlayClipOneShot(clip, heavy ? 0.78f : 0.62f, 0.75f, 0.88f);
            }
        }

        private void PlayDialogueBlipSfx(bool isOutro)
        {
            GameAudioManager mgr = GameAudioManager.Instance;
            if (mgr == null) return;
            AudioClip clip = _config != null ? _config.sfxStep : null;
            if (clip == null && mgr.Library != null && mgr.Library.sfxStepStoneWalk != null && mgr.Library.sfxStepStoneWalk.Length > 0)
            {
                clip = mgr.Library.sfxStepStoneWalk[0];
            }
            if (clip != null)
            {
                float lo = isOutro ? 0.56f : 0.64f;
                float hi = isOutro ? 0.64f : 0.72f;
                mgr.PlayClipOneShot(clip, 0.20f, lo, hi);
            }
        }

        private void PlayUiConfirmSfx()
        {
            GameAudioManager mgr = GameAudioManager.Instance;
            if (mgr != null) mgr.PlayUiSfx(UiSfxId.Click);
        }

        private void PlayFightStampSfx()
        {
            GameAudioManager mgr = GameAudioManager.Instance;
            if (mgr == null) return;
            if (_config != null && _config.sfxHeavySlash != null)
            {
                mgr.PlayClipOneShot(_config.sfxHeavySlash, 0.92f, 0.86f, 0.94f);
                return;
            }
            if (mgr.Library != null && mgr.Library.sfxSlash3Heavy != null)
            {
                mgr.PlayClipOneShot(mgr.Library.sfxSlash3Heavy, 0.88f, 0.82f, 0.90f);
            }
        }

        private void HideAllPanels()
        {
            if (_backdropVeilImg != null) _backdropVeilImg.gameObject.SetActive(false);
            if (_skipPillGo != null) _skipPillGo.SetActive(false);
            if (_dialogueRootGo != null) _dialogueRootGo.SetActive(false);
            if (_splashRootGo != null) _splashRootGo.SetActive(false);
            if (_stampRootGo != null) _stampRootGo.SetActive(false);
        }

        private void SetSkipPillVisible(bool visible)
        {
            if (_skipPillGo != null) _skipPillGo.SetActive(visible);
            if (_skipFillImg != null) _skipFillImg.fillAmount = 0f;
        }

        // =========================================================================
        // UGUI Construction (100% UGUI + GameFontProvider, ZERO TextMeshPro)
        // =========================================================================

        private void BuildUi()
        {
            _whiteSprite = CreateWhiteSprite();

            GameObject canvasGo = new GameObject("BossCutsceneCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 210;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _rootGroup = canvasGo.AddComponent<CanvasGroup>();
            _rootGroup.alpha = 0f;
            _rootGroup.interactable = false;
            _rootGroup.blocksRaycasts = false;

            // 1. Soft dark/desaturated backdrop veil (keeps arena visible behind Secrets-of-Grindea splash!)
            GameObject veilGo = new GameObject("BackdropVeil", typeof(RectTransform));
            veilGo.transform.SetParent(canvasGo.transform, false);
            StretchFull(veilGo.GetComponent<RectTransform>());
            _backdropVeilImg = veilGo.AddComponent<Image>();
            _backdropVeilImg.color = new Color(0.05f, 0.04f, 0.09f, 0f);
            veilGo.SetActive(false);

            // 2. Secrets-of-Grindea Horizontal Boss Splash Card (Mid-Screen)
            BuildSplashCard(canvasGo.transform);

            // 3. Bottom-Center Warm-Gold Bordered Dialogue Panel
            BuildDialoguePanel(canvasGo.transform);

            // 4. Center "CHIẾN!" Fight Stamp
            BuildFightStamp(canvasGo.transform);

            // 5. Top-Right "Giữ ESC để bỏ qua" Hold Pill
            BuildSkipPill(canvasGo.transform);
        }

        private void BuildSplashCard(Transform parent)
        {
            _splashRootGo = new GameObject("BossSplashCard", typeof(RectTransform));
            _splashRootGo.transform.SetParent(parent, false);
            StretchFull(_splashRootGo.GetComponent<RectTransform>());
            _splashGroup = _splashRootGo.AddComponent<CanvasGroup>();

            // Full-width horizontal dark-obsidian banner band mid-screen
            GameObject bandGo = new GameObject("SplashBand", typeof(RectTransform));
            bandGo.transform.SetParent(_splashRootGo.transform, false);
            _splashBandRt = bandGo.GetComponent<RectTransform>();
            _splashBandRt.anchorMin = new Vector2(0f, 0.5f);
            _splashBandRt.anchorMax = new Vector2(1f, 0.5f);
            _splashBandRt.pivot = new Vector2(0.5f, 0.5f);
            _splashBandRt.sizeDelta = new Vector2(0f, 218f);
            _splashBandRt.anchoredPosition = new Vector2(0f, -8f);

            Image bandBg = bandGo.AddComponent<Image>();
            bandBg.color = new Color(0.07f, 0.05f, 0.11f, 0.94f);

            // Subtle inner dark-plum accent stripe across center
            GameObject innerAccent = new GameObject("InnerAccent", typeof(RectTransform));
            innerAccent.transform.SetParent(bandGo.transform, false);
            RectTransform accentRt = innerAccent.GetComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 0.12f);
            accentRt.anchorMax = new Vector2(1f, 0.88f);
            accentRt.offsetMin = Vector2.zero;
            accentRt.offsetMax = Vector2.zero;
            Image accentImg = innerAccent.AddComponent<Image>();
            accentImg.color = new Color(0.16f, 0.10f, 0.22f, 0.52f);

            // Crisp warm-gold double borders top & bottom
            CreateBandTrim(bandGo.transform, isTop: true, offset: 0f, height: 4f, new Color(0.92f, 0.74f, 0.36f, 0.98f));
            CreateBandTrim(bandGo.transform, isTop: true, offset: 8f, height: 1.5f, new Color(0.96f, 0.86f, 0.58f, 0.52f));
            CreateBandTrim(bandGo.transform, isTop: false, offset: 0f, height: 4f, new Color(0.92f, 0.74f, 0.36f, 0.98f));
            CreateBandTrim(bandGo.transform, isTop: false, offset: 8f, height: 1.5f, new Color(0.96f, 0.86f, 0.58f, 0.52f));

            // Boss portrait card popping proudly across band with waist flush cleanly on bottom gold border!
            GameObject portGo = new GameObject("SplashPortrait", typeof(RectTransform));
            portGo.transform.SetParent(bandGo.transform, false);
            _splashPortraitRt = portGo.GetComponent<RectTransform>();
            _splashPortraitRt.anchorMin = new Vector2(0.5f, 0f);
            _splashPortraitRt.anchorMax = new Vector2(0.5f, 0f);
            _splashPortraitRt.pivot = new Vector2(0.5f, 0f);
            _splashPortraitRt.sizeDelta = new Vector2(360f, 360f);
            _splashPortraitRt.anchoredPosition = new Vector2(-352f, 2f);

            _splashPortraitImg = portGo.AddComponent<Image>();
            _splashPortraitImg.preserveAspect = true;
            Shadow portSh = portGo.AddComponent<Shadow>();
            portSh.effectColor = new Color(0f, 0f, 0f, 0.72f);
            portSh.effectDistance = new Vector2(6f, -4f);

            // Right text column: shifted right (+36px) & padded below gold top trim for crisp readability clear of halberd blade
            GameObject colGo = new GameObject("SplashTextColumn", typeof(RectTransform));
            colGo.transform.SetParent(bandGo.transform, false);
            _splashTextColRt = colGo.GetComponent<RectTransform>();
            _splashTextColRt.anchorMin = new Vector2(0.5f, 0.5f);
            _splashTextColRt.anchorMax = new Vector2(0.5f, 0.5f);
            _splashTextColRt.pivot = new Vector2(0.5f, 0.5f);
            _splashTextColRt.sizeDelta = new Vector2(780f, 184f);
            _splashTextColRt.anchoredPosition = new Vector2(196f, 0f);

            _splashSubtitleText = CreateText(
                colGo.transform, "SplashSubtitle", "Lời Thề Bị Lãng Quên",
                25, TextAnchor.LowerLeft, new Color(0.76f, 0.94f, 1.0f, 1.0f), bold: false);
            RectTransform subRt = _splashSubtitleText.rectTransform;
            subRt.anchorMin = new Vector2(0f, 0.57f);
            subRt.anchorMax = new Vector2(1f, 0.84f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            _splashSubtitleText.lineSpacing = 1.24f;
            Outline subOutline = _splashSubtitleText.gameObject.AddComponent<Outline>();
            subOutline.effectColor = new Color(0.03f, 0.02f, 0.07f, 0.96f);
            subOutline.effectDistance = new Vector2(2f, -2f);

            // Thin gold divider between subtitle & title
            GameObject divGo = new GameObject("TitleDivider", typeof(RectTransform));
            divGo.transform.SetParent(colGo.transform, false);
            RectTransform divRt = divGo.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 0.52f);
            divRt.anchorMax = new Vector2(0.68f, 0.52f);
            divRt.sizeDelta = new Vector2(0f, 2.5f);
            divRt.anchoredPosition = Vector2.zero;
            Image divImg = divGo.AddComponent<Image>();
            divImg.color = new Color(0.92f, 0.76f, 0.40f, 0.88f);

            _splashTitleText = CreateText(
                colGo.transform, "SplashTitle", "HỘ VỆ CỔ ĐIỆN",
                58, TextAnchor.UpperLeft, new Color(1.0f, 0.90f, 0.60f, 1f), bold: true);
            RectTransform titleRt = _splashTitleText.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.05f);
            titleRt.anchorMax = new Vector2(1f, 0.47f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;
            _splashTitleText.lineSpacing = 1.16f;

            _splashRootGo.SetActive(false);
        }

        private void BuildDialoguePanel(Transform parent)
        {
            _dialogueRootGo = new GameObject("BossDialogueRoot", typeof(RectTransform));
            _dialogueRootGo.transform.SetParent(parent, false);
            StretchFull(_dialogueRootGo.GetComponent<RectTransform>());

            // Outer warm-gold bordered frame
            GameObject panelGo = new GameObject("DialoguePanel", typeof(RectTransform));
            panelGo.transform.SetParent(_dialogueRootGo.transform, false);
            _dialoguePanelRt = panelGo.GetComponent<RectTransform>();
            _dialoguePanelRt.anchorMin = new Vector2(0.5f, 0f);
            _dialoguePanelRt.anchorMax = new Vector2(0.5f, 0f);
            _dialoguePanelRt.pivot = new Vector2(0.5f, 0f);
            _dialoguePanelRt.sizeDelta = new Vector2(980f, 178f);
            _dialoguePanelRt.anchoredPosition = new Vector2(0f, 42f);

            Image outerBorder = panelGo.AddComponent<Image>();
            outerBorder.color = new Color(0.84f, 0.67f, 0.35f, 0.96f);

            Shadow panelShadow = panelGo.AddComponent<Shadow>();
            panelShadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
            panelShadow.effectDistance = new Vector2(0f, -6f);

            // Inner dark obsidian panel
            GameObject innerGo = new GameObject("DialogueInner", typeof(RectTransform));
            innerGo.transform.SetParent(panelGo.transform, false);
            RectTransform innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(3f, 3f);
            innerRt.offsetMax = new Vector2(-3f, -3f);
            Image innerBg = innerGo.AddComponent<Image>();
            innerBg.color = new Color(0.08f, 0.06f, 0.12f, 0.95f);

            // Subtle inner gold hairline
            GameObject innerTrim = new GameObject("InnerHairline", typeof(RectTransform));
            innerTrim.transform.SetParent(innerGo.transform, false);
            RectTransform trimRt = innerTrim.GetComponent<RectTransform>();
            trimRt.anchorMin = new Vector2(0f, 1f);
            trimRt.anchorMax = new Vector2(1f, 1f);
            trimRt.pivot = new Vector2(0.5f, 1f);
            trimRt.sizeDelta = new Vector2(-16f, 1.5f);
            trimRt.anchoredPosition = new Vector2(0f, -6f);
            Image trimImg = innerTrim.AddComponent<Image>();
            trimImg.color = new Color(0.92f, 0.76f, 0.42f, 0.40f);

            // Left Portrait (waist flush against panel bottom!)
            GameObject portGo = new GameObject("DialoguePortrait", typeof(RectTransform));
            portGo.transform.SetParent(innerGo.transform, false);
            RectTransform portRt = portGo.GetComponent<RectTransform>();
            portRt.anchorMin = new Vector2(0f, 0f);
            portRt.anchorMax = new Vector2(0f, 0f);
            portRt.pivot = new Vector2(0.5f, 0f);
            portRt.sizeDelta = new Vector2(214f, 214f);
            portRt.anchoredPosition = new Vector2(118f, 0f);
            _dialoguePortraitImg = portGo.AddComponent<Image>();
            _dialoguePortraitImg.preserveAspect = true;

            // Speaker name header
            _dialogueSpeakerText = CreateText(
                innerGo.transform, "SpeakerName", "HỘ VỆ CỔ ĐIỆN",
                22, TextAnchor.MiddleLeft, new Color(0.98f, 0.86f, 0.54f, 1f), bold: true);
            RectTransform spkRt = _dialogueSpeakerText.rectTransform;
            spkRt.anchorMin = new Vector2(0f, 1f);
            spkRt.anchorMax = new Vector2(1f, 1f);
            spkRt.pivot = new Vector2(0f, 1f);
            spkRt.offsetMin = new Vector2(242f, -48f);
            spkRt.offsetMax = new Vector2(-28f, -12f);

            // Vietnamese dialogue body with generous lineSpacing so diacritics never clip
            _dialogueBodyText = CreateText(
                innerGo.transform, "DialogueBody", string.Empty,
                22, TextAnchor.UpperLeft, new Color(0.96f, 0.93f, 0.88f, 1f), bold: false);
            RectTransform bodyRt = _dialogueBodyText.rectTransform;
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(242f, 34f);
            bodyRt.offsetMax = new Vector2(-28f, -54f);
            _dialogueBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _dialogueBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _dialogueBodyText.lineSpacing = 1.26f;

            // Bottom-right advance hint
            _dialogueHintText = CreateText(
                innerGo.transform, "AdvanceHint", "[Space / E / Click] Tiếp tục ▶",
                15, TextAnchor.LowerRight, new Color(0.92f, 0.84f, 0.62f, 0.82f), bold: false);
            RectTransform hintRt = _dialogueHintText.rectTransform;
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(1f, 0f);
            hintRt.offsetMin = new Vector2(0f, 10f);
            hintRt.offsetMax = new Vector2(-24f, 34f);

            _dialogueRootGo.SetActive(false);
        }

        private void BuildFightStamp(Transform parent)
        {
            _stampRootGo = new GameObject("BossFightStamp", typeof(RectTransform));
            _stampRootGo.transform.SetParent(parent, false);
            StretchFull(_stampRootGo.GetComponent<RectTransform>());
            _stampGroup = _stampRootGo.AddComponent<CanvasGroup>();

            GameObject container = new GameObject("StampContainer", typeof(RectTransform));
            container.transform.SetParent(_stampRootGo.transform, false);
            _stampContainerRt = container.GetComponent<RectTransform>();
            _stampContainerRt.anchorMin = new Vector2(0.5f, 0.54f);
            _stampContainerRt.anchorMax = new Vector2(0.5f, 0.54f);
            _stampContainerRt.pivot = new Vector2(0.5f, 0.5f);
            _stampContainerRt.sizeDelta = new Vector2(540f, 130f);

            // Subtle dark-gold flare bar behind stamp
            GameObject bar = new GameObject("StampBar", typeof(RectTransform));
            bar.transform.SetParent(container.transform, false);
            RectTransform barRt = bar.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0.5f);
            barRt.anchorMax = new Vector2(0.5f, 0.5f);
            barRt.sizeDelta = new Vector2(480f, 88f);
            Image barImg = bar.AddComponent<Image>();
            barImg.color = new Color(0.10f, 0.04f, 0.12f, 0.78f);

            CreateBandTrim(bar.transform, isTop: true, offset: 0f, height: 3f, new Color(1.0f, 0.80f, 0.36f, 0.96f));
            CreateBandTrim(bar.transform, isTop: false, offset: 0f, height: 3f, new Color(1.0f, 0.80f, 0.36f, 0.96f));

            _stampText = CreateText(
                container.transform, "StampText", "CHIẾN!",
                84, TextAnchor.MiddleCenter, new Color(1.0f, 0.90f, 0.56f, 1f), bold: true);
            StretchFull(_stampText.rectTransform);
            Outline outline = _stampText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.24f, 0.05f, 0.14f, 0.96f);
            outline.effectDistance = new Vector2(3f, -3f);

            _stampRootGo.SetActive(false);
        }

        private void BuildSkipPill(Transform parent)
        {
            _skipPillGo = new GameObject("SkipEscPill", typeof(RectTransform));
            _skipPillGo.transform.SetParent(parent, false);
            RectTransform rt = _skipPillGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(236f, 44f);
            rt.anchoredPosition = new Vector2(-28f, -24f);

            Image bg = _skipPillGo.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.06f, 0.12f, 0.84f);

            Outline border = _skipPillGo.AddComponent<Outline>();
            border.effectColor = new Color(0.84f, 0.68f, 0.38f, 0.72f);
            border.effectDistance = new Vector2(1.5f, -1.5f);

            _skipLabelText = CreateText(
                _skipPillGo.transform, "SkipLabel", "Giữ ESC để bỏ qua",
                16, TextAnchor.MiddleCenter, new Color(0.95f, 0.90f, 0.78f, 0.94f), bold: true);
            RectTransform lblRt = _skipLabelText.rectTransform;
            lblRt.anchorMin = new Vector2(0f, 0.24f);
            lblRt.anchorMax = new Vector2(1f, 1f);
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;

            // Progress fill track along bottom of pill
            GameObject trackGo = new GameObject("SkipTrack", typeof(RectTransform));
            trackGo.transform.SetParent(_skipPillGo.transform, false);
            RectTransform trackRt = trackGo.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0.06f, 0.10f);
            trackRt.anchorMax = new Vector2(0.94f, 0.22f);
            trackRt.offsetMin = Vector2.zero;
            trackRt.offsetMax = Vector2.zero;
            Image trackImg = trackGo.AddComponent<Image>();
            trackImg.color = new Color(0.22f, 0.18f, 0.28f, 0.90f);

            GameObject fillGo = new GameObject("SkipFill", typeof(RectTransform));
            fillGo.transform.SetParent(trackGo.transform, false);
            StretchFull(fillGo.GetComponent<RectTransform>());
            _skipFillImg = fillGo.AddComponent<Image>();
            _skipFillImg.sprite = _whiteSprite;
            _skipFillImg.type = Image.Type.Filled;
            _skipFillImg.fillMethod = Image.FillMethod.Horizontal;
            _skipFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            _skipFillImg.fillAmount = 0f;
            _skipFillImg.color = new Color(0.92f, 0.78f, 0.42f, 0.96f);

            _skipPillGo.SetActive(false);
        }

        private static void CreateBandTrim(Transform parent, bool isTop, float offset, float height, Color color)
        {
            GameObject line = new GameObject(isTop ? "TopTrim" : "BottomTrim", typeof(RectTransform));
            line.transform.SetParent(parent, false);
            RectTransform rt = line.GetComponent<RectTransform>();
            rt.anchorMin = isTop ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
            rt.anchorMax = isTop ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, isTop ? 1f : 0f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = new Vector2(0f, isTop ? -offset : offset);
            Image img = line.AddComponent<Image>();
            img.color = color;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor align, Color color, bool bold)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = bold ? GameFontProvider.UiBoldFont : GameFontProvider.UiBodyFont;
            t.text = content;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.88f);
            sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        private static Sprite CreateWhiteSprite()
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.filterMode = FilterMode.Point;
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }
    }
}
