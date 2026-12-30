using System;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Secrets-of-Grindea-style Boss Intro Cutscene for Map 2D ("Hộ Vệ Cổ Thụ"):
    /// - Beat A: Smooth letterbox &amp; calm camera glide onto the kneeling Dormant Guardian statue ->
    ///   Void corruption pulse -> Guardian rises into towering Phase 1 combat stance &amp; battle barrier locks.
    /// - Beat B (First Run): Bottom-center emerald-gold dialogue panel with 512x512 Boss Portrait Card
    ///   and typewriter Vietnamese lines (zero 1/3 counters!).
    /// - Beat C (First Run): Full-width Secrets-of-Grindea horizontal Boss Splash Card featuring the
    ///   high-detail Ancient Tree Guardian portrait sliding in beside "HỘ VỆ CỔ THỤ".
    /// - Beat D: Bold emerald-gold "CHIẾN!" fight stamp -> smooth return to 1.0x camera &amp; Phase 1 start!
    /// - 100% UGUI + GameFontProvider (zero TextMeshPro, zero OnGUI), New Input System only,
    ///   Hold [ESC] pill tucked cleanly in bottom-right letterbox (never overlaps Quest Tracker).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AncientTreeIntroCutscene : MonoBehaviour
    {
        private enum Mode
        {
            None = 0,
            Awakening = 1,
            Dialogue = 2,
            SplashCard = 3,
            FightStamp = 4
        }

        private static AncientTreeIntroCutscene _instance;
        private static float _recentlyFinishedUntil = -10f;

        public static bool IsPlaying { get; private set; }
        public static bool HideBossHealthBar => IsPlaying;
        public static bool RecentlyFinished => Time.unscaledTime < _recentlyFinishedUntil;
        public static bool HasSeenIntroThisRun { get; private set; }

        public static void ResetRunIntroFlag() => HasSeenIntroThisRun = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _recentlyFinishedUntil = -10f;
            IsPlaying = false;
            HasSeenIntroThisRun = false;
        }

        public static AncientTreeIntroCutscene EnsureExists()
        {
            if (_instance != null) return _instance;
            GameObject host = new GameObject("[AncientTreeIntroCutscene]");
            _instance = host.AddComponent<AncientTreeIntroCutscene>();
            DontDestroyOnLoad(host);
            return _instance;
        }

        // Runtime sequence state
        private Mode _mode = Mode.None;
        private AncientTreeGuardianBoss _boss;
        private Sprite _portraitSprite;
        private Sprite _burstSprite;
        private CameraFollow2D _camFollow;
        private bool _isFirstRun;
        private bool _voidPulseFired;
        private bool _swappedToStanding;
        private bool _splashSfxFired;
        private bool _stampSfxFired;
        private float _stepTimer;
        private float _escHoldTimer;
        private Action _onSwapToStanding;
        private Action _onComplete;

        // Dialogue typewriter state
        private string[] _dialogueLines;
        private int _dialogueIndex;
        private float _charTimer;
        private int _visibleChars;
        private float _lineIdleTimer;
        private int _lastBlipCharCount;

        // UGUI elements
        private CanvasGroup _rootGroup;
        private RectTransform _topBarRt;
        private RectTransform _botBarRt;
        private Image _backdropVeilImg;

        private GameObject _skipPillGo;
        private RectTransform _skipFillRt;
        private Image _skipFillImg;

        private GameObject _dialogueRootGo;
        private Image _dialoguePortraitImg;
        private Text _dialogueSpeakerText;
        private Text _dialogueBodyText;
        private Text _dialogueHintText;

        private GameObject _splashRootGo;
        private CanvasGroup _splashGroup;
        private RectTransform _splashBandRt;
        private RectTransform _splashPortraitRt;
        private Image _splashPortraitImg;
        private RectTransform _splashTextColRt;

        private GameObject _stampRootGo;
        private CanvasGroup _stampGroup;
        private RectTransform _stampContainerRt;

        private const float EscHoldSkipDuration = 0.60f;
        private const float LetterboxHeight = 68f;
        private const float WakeDuration = 1.15f;
        private const float SplashDuration = 1.85f;
        private const float StampDuration = 0.58f;
        private const float TypewriterCharsPerSec = 38f;
        private const float DialogueAutoAdvanceIdle = 4.6f;

        private static readonly string[] IntroLines =
        {
            "Kẻ mang Thanh Kiếm Cổ... cơn đau từ Ấn Rễ đang xé nát từng thớ gỗ trong ta...",
            "Đừng tiến gần Trái Tim Cổ Thụ — nếu đủ mạnh, hãy hạ gục ta và giải thoát khu rừng này!"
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

        public void PlayIntro(
            AncientTreeGuardianBoss boss,
            Sprite portraitSprite,
            Sprite burstSprite,
            bool forceFullIntro,
            Action onSwapToStanding,
            Action onComplete)
        {
            ForceAbortAndRestore();

            _boss = boss;
            _portraitSprite = portraitSprite;
            _burstSprite = burstSprite;
            _isFirstRun = forceFullIntro || !HasSeenIntroThisRun;
            _onSwapToStanding = onSwapToStanding;
            _onComplete = onComplete;

            _voidPulseFired = false;
            _swappedToStanding = false;
            _splashSfxFired = false;
            _stampSfxFired = false;
            _escHoldTimer = 0f;

            _camFollow = Camera.main != null
                ? Camera.main.GetComponent<CameraFollow2D>()
                : FindFirstObjectByType<CameraFollow2D>();

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null) player.ResetMovementVelocity();

            IsPlaying = true;
            if (_rootGroup != null) _rootGroup.alpha = 1f;
            HideAllPanels();
            SetLetterboxFraction(0f);
            SetSkipPillVisible(true);

            if (_camFollow != null && _boss != null)
            {
                _camFollow.BeginCinematicOverride(_boss.transform.position + new Vector3(0f, 1.15f, 0f), zoomMultiplier: 0.88f, panSpeed: 3.6f);
            }

            _mode = Mode.Awakening;
            _stepTimer = 0f;
        }

        public void ForceAbortAndRestore()
        {
            bool wasPlaying = IsPlaying;
            _mode = Mode.None;
            IsPlaying = false;
            _escHoldTimer = 0f;
            _onSwapToStanding = null;
            _onComplete = null;
            _boss = null;

            HideAllPanels();
            SetLetterboxFraction(0f);
            if (_rootGroup != null) _rootGroup.alpha = 0f;

            if (wasPlaying)
            {
                if (!EscMenuHud.IsMenuOpen) Time.timeScale = 1f;
                if (_camFollow != null) _camFollow.EndCinematicOverride(5.2f);
                _recentlyFinishedUntil = Time.unscaledTime + 0.35f;
            }
        }

        private void Update()
        {
            if (_mode == Mode.None) return;

            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (TickEscHoldSkip(udt)) return;

            switch (_mode)
            {
                case Mode.Awakening:
                    TickAwakening(udt);
                    break;
                case Mode.Dialogue:
                    TickDialogue(udt);
                    break;
                case Mode.SplashCard:
                    TickSplashCard(udt);
                    break;
                case Mode.FightStamp:
                    TickFightStamp(udt);
                    break;
            }
        }

        private bool TickEscHoldSkip(float udt)
        {
            Keyboard kb = Keyboard.current;
            bool holdingEsc = kb != null && kb.escapeKey.isPressed;
            if (holdingEsc) _escHoldTimer += udt;
            else if (_escHoldTimer > 0f) _escHoldTimer = Mathf.Max(0f, _escHoldTimer - udt * 3.5f);

            float ratio = Mathf.Clamp01(_escHoldTimer / EscHoldSkipDuration);
            if (_skipFillRt != null)
            {
                _skipFillRt.anchorMax = new Vector2(ratio, 1f);
            }
            if (_skipFillImg != null)
            {
                _skipFillImg.color = Color.Lerp(new Color(0.32f, 0.86f, 0.66f, 0.92f), new Color(0.98f, 0.92f, 0.58f, 1f), ratio);
            }

            if (_escHoldTimer >= EscHoldSkipDuration)
            {
                SkipImmediately();
                return true;
            }
            return false;
        }

        public void SkipImmediately()
        {
            Action swapCb = _onSwapToStanding;
            Action doneCb = _onComplete;
            HasSeenIntroThisRun = true;
            if (!_swappedToStanding)
            {
                _swappedToStanding = true;
                swapCb?.Invoke();
            }
            FinishCleanly(doneCb, extraEscGrace: 0.45f);
        }

        private void FinishCleanly(Action completionCallback, float extraEscGrace = 0.35f)
        {
            _mode = Mode.None;
            IsPlaying = false;
            _escHoldTimer = 0f;
            _onSwapToStanding = null;
            _onComplete = null;
            _recentlyFinishedUntil = Time.unscaledTime + extraEscGrace;

            HideAllPanels();
            SetLetterboxFraction(0f);
            if (_rootGroup != null) _rootGroup.alpha = 0f;

            if (!EscMenuHud.IsMenuOpen) Time.timeScale = 1f;
            if (_camFollow != null) _camFollow.EndCinematicOverride(5.2f);

            completionCallback?.Invoke();
        }

        // =====================================================================
        // Beat A: Kneeling Statue Awakens (~1.15s)
        // =====================================================================
        private void TickAwakening(float udt)
        {
            _stepTimer += udt;
            float barT = Mathf.Clamp01(_stepTimer / 0.38f);
            SetLetterboxFraction(1f - (1f - barT) * (1f - barT));

            Vector3 bossPos = _boss != null ? _boss.transform.position : Vector3.zero;

            if (!_voidPulseFired && _stepTimer >= 0.18f)
            {
                _voidPulseFired = true;
                AncientTreeBossVfx.SpawnShockwaveBurst(
                    bossPos + new Vector3(0f, 1.0f, 0f),
                    2.4f, 0.72f,
                    new Color(0.76f, 0.32f, 1.0f, 0.90f),
                    _burstSprite);
                GameAudioManager.Instance?.PlayCombatHit(true);
            }

            if (!_swappedToStanding && _stepTimer >= 0.56f)
            {
                _swappedToStanding = true;
                _onSwapToStanding?.Invoke();

                AncientTreeBossVfx.SpawnShockwaveBurst(
                    bossPos + new Vector3(0f, 1.25f, 0f),
                    3.1f, 0.86f,
                    new Color(0.36f, 0.98f, 0.78f, 0.92f),
                    _burstSprite);
                GameAudioManager.Instance?.PlayAltarSwordPull();
            }

            if (_stepTimer >= WakeDuration)
            {
                if (_isFirstRun)
                {
                    BeginDialogue();
                }
                else
                {
                    BeginFightStamp();
                }
            }
        }

        // =====================================================================
        // Beat B: Bottom-Center Portrait Dialogue (Zero 1/3 Counters)
        // =====================================================================
        private void BeginDialogue()
        {
            _mode = Mode.Dialogue;
            _stepTimer = 0f;
            _dialogueLines = IntroLines;
            _dialogueIndex = 0;

            if (_dialogueRootGo != null) _dialogueRootGo.SetActive(true);
            if (_dialoguePortraitImg != null)
            {
                _dialoguePortraitImg.sprite = _portraitSprite;
                _dialoguePortraitImg.enabled = _portraitSprite != null;
            }
            if (_dialogueSpeakerText != null)
            {
                _dialogueSpeakerText.text = "HỘ VỆ CỔ THỤ";
            }

            LoadDialogueLine(0);
        }

        private void LoadDialogueLine(int idx)
        {
            _dialogueIndex = idx;
            _charTimer = 0f;
            _visibleChars = 0;
            _lineIdleTimer = 0f;
            _lastBlipCharCount = 0;
            if (_dialogueBodyText != null) _dialogueBodyText.text = string.Empty;
        }

        private void TickDialogue(float udt)
        {
            if (_dialogueLines == null || _dialogueIndex >= _dialogueLines.Length)
            {
                BeginSplashCard();
                return;
            }

            string fullLine = _dialogueLines[_dialogueIndex] ?? string.Empty;
            bool lineDone = _visibleChars >= fullLine.Length;

            if (!lineDone)
            {
                _charTimer += udt * TypewriterCharsPerSec;
                int target = Mathf.Min(fullLine.Length, Mathf.FloorToInt(_charTimer));
                if (target > _visibleChars)
                {
                    _visibleChars = target;
                    if (_dialogueBodyText != null) _dialogueBodyText.text = fullLine.Substring(0, _visibleChars);

                    if (_visibleChars - _lastBlipCharCount >= 4)
                    {
                        char ch = fullLine[_visibleChars - 1];
                        if (!char.IsWhiteSpace(ch) && ch != '.')
                        {
                            _lastBlipCharCount = _visibleChars;
                            PlayVoiceBlip();
                        }
                    }
                }
                lineDone = _visibleChars >= fullLine.Length;
            }
            else
            {
                _lineIdleTimer += udt;
                if (_dialogueHintText != null)
                {
                    float pulse = 0.56f + 0.44f * Mathf.Sin(Time.unscaledTime * 4.2f);
                    _dialogueHintText.color = new Color(0.84f, 0.96f, 0.86f, pulse);
                }
            }

            if (WasAdvancePressed())
            {
                if (!lineDone)
                {
                    _visibleChars = fullLine.Length;
                    if (_dialogueBodyText != null) _dialogueBodyText.text = fullLine;
                    _lineIdleTimer = 0f;
                }
                else
                {
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                    if (_dialogueIndex + 1 < _dialogueLines.Length)
                    {
                        LoadDialogueLine(_dialogueIndex + 1);
                    }
                    else
                    {
                        BeginSplashCard();
                    }
                }
            }
            else if (lineDone && _lineIdleTimer >= DialogueAutoAdvanceIdle)
            {
                if (_dialogueIndex + 1 < _dialogueLines.Length)
                {
                    LoadDialogueLine(_dialogueIndex + 1);
                }
                else
                {
                    BeginSplashCard();
                }
            }
        }

        // =====================================================================
        // Beat C: Secrets-of-Grindea Horizontal Boss Splash Card (~1.85s)
        // =====================================================================
        private void BeginSplashCard()
        {
            if (_dialogueRootGo != null) _dialogueRootGo.SetActive(false);

            _mode = Mode.SplashCard;
            _stepTimer = 0f;
            _splashSfxFired = false;

            if (_backdropVeilImg != null)
            {
                _backdropVeilImg.gameObject.SetActive(true);
                _backdropVeilImg.color = new Color(0.03f, 0.06f, 0.07f, 0f);
            }
            if (_splashRootGo != null) _splashRootGo.SetActive(true);
            if (_splashGroup != null) _splashGroup.alpha = 0f;
            if (_splashPortraitImg != null)
            {
                _splashPortraitImg.sprite = _portraitSprite;
                _splashPortraitImg.enabled = _portraitSprite != null;
            }
        }

        private void TickSplashCard(float udt)
        {
            _stepTimer += udt;
            float inT = Mathf.Clamp01(_stepTimer / 0.25f);
            float easeOut = 1f - (1f - inT) * (1f - inT) * (1f - inT);
            float outT = _stepTimer > SplashDuration - 0.25f
                ? Mathf.Clamp01((SplashDuration - _stepTimer) / 0.25f)
                : 1f;

            if (!_splashSfxFired && _stepTimer >= 0.08f)
            {
                _splashSfxFired = true;
                GameAudioManager.Instance?.PlaySlash(2);
            }

            if (_backdropVeilImg != null)
                _backdropVeilImg.color = new Color(0.03f, 0.06f, 0.07f, 0.56f * easeOut * outT);

            if (_splashGroup != null)
                _splashGroup.alpha = easeOut * outT;

            if (_splashBandRt != null)
                _splashBandRt.localScale = new Vector3(1f, Mathf.Lerp(0.14f, 1f, easeOut), 1f);

            if (_splashPortraitRt != null)
            {
                float px = Mathf.Lerp(-580f, -372f, easeOut);
                float ps = Mathf.Lerp(0.86f, 1.0f, easeOut);
                _splashPortraitRt.anchoredPosition = new Vector2(px, 2f);
                _splashPortraitRt.localScale = new Vector3(ps, ps, 1f);
            }

            if (_splashTextColRt != null)
            {
                float tx = Mathf.Lerp(410f, 246f, easeOut);
                _splashTextColRt.anchoredPosition = new Vector2(tx, 0f);
            }

            if (_stepTimer >= SplashDuration || (_stepTimer >= 0.65f && WasAdvancePressed()))
            {
                if (_backdropVeilImg != null) _backdropVeilImg.gameObject.SetActive(false);
                if (_splashRootGo != null) _splashRootGo.SetActive(false);
                BeginFightStamp();
            }
        }

        // =====================================================================
        // Beat D: Bold Center "CHIẾN!" Fight Stamp (~0.58s)
        // =====================================================================
        private void BeginFightStamp()
        {
            _mode = Mode.FightStamp;
            _stepTimer = 0f;
            _stampSfxFired = false;

            if (_backdropVeilImg != null) _backdropVeilImg.gameObject.SetActive(false);
            if (_splashRootGo != null) _splashRootGo.SetActive(false);
            if (_dialogueRootGo != null) _dialogueRootGo.SetActive(false);

            if (_camFollow != null) _camFollow.EndCinematicOverride(5.4f);

            if (_stampRootGo != null) _stampRootGo.SetActive(true);
            if (_stampGroup != null) _stampGroup.alpha = 1f;
            if (_stampContainerRt != null) _stampContainerRt.localScale = Vector3.one * 1.46f;
        }

        private void TickFightStamp(float udt)
        {
            _stepTimer += udt;

            if (!_stampSfxFired)
            {
                _stampSfxFired = true;
                GameAudioManager.Instance?.PlaySlash(2);
                GameAudioManager.Instance?.PlayCombatHit(true);
            }

            float barOut = 1f - Mathf.Clamp01(_stepTimer / 0.34f);
            SetLetterboxFraction(barOut);

            float punchT = Mathf.Clamp01(_stepTimer / 0.15f);
            float easeOut = 1f - (1f - punchT) * (1f - punchT);
            float scale = Mathf.Lerp(1.46f, 1.00f, easeOut);
            if (_stepTimer > 0.15f && _stepTimer < 0.26f)
            {
                scale = 1.0f + Mathf.Sin(((_stepTimer - 0.15f) / 0.11f) * Mathf.PI) * 0.06f;
            }

            float fadeOut = _stepTimer > StampDuration - 0.18f
                ? Mathf.Clamp01((StampDuration - _stepTimer) / 0.18f)
                : 1f;

            if (_stampContainerRt != null) _stampContainerRt.localScale = new Vector3(scale, scale, 1f);
            if (_stampGroup != null) _stampGroup.alpha = fadeOut;

            if (_stepTimer >= StampDuration)
            {
                HasSeenIntroThisRun = true;
                FinishCleanly(_onComplete);
            }
        }

        // =====================================================================
        // Helpers & UGUI Construction (100% UGUI + GameFontProvider)
        // =====================================================================
        private static bool WasAdvancePressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                return true;
            Mouse m = Mouse.current;
            return m != null && m.leftButton.wasPressedThisFrame;
        }

        private static void PlayVoiceBlip()
        {
            GameAudioManager mgr = GameAudioManager.Instance;
            if (mgr == null || mgr.Library == null) return;
            AudioClip[] steps = mgr.Library.sfxStepWoodWalk;
            if (steps != null && steps.Length > 0 && steps[0] != null)
            {
                mgr.PlayClipOneShot(steps[0], 0.22f, 0.56f, 0.66f);
            }
        }

        private void SetLetterboxFraction(float frac)
        {
            float h = LetterboxHeight * Mathf.Clamp01(frac);
            if (_topBarRt != null) _topBarRt.sizeDelta = new Vector2(0f, h);
            if (_botBarRt != null) _botBarRt.sizeDelta = new Vector2(0f, h);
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
            if (_skipFillRt != null) _skipFillRt.anchorMax = new Vector2(0f, 1f);
        }

        private void BuildUi()
        {
            GameObject canvasGo = new GameObject("AncientTreeIntroCanvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 215;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _rootGroup = canvasGo.AddComponent<CanvasGroup>();
            _rootGroup.alpha = 0f;
            _rootGroup.interactable = false;
            _rootGroup.blocksRaycasts = false;

            // Backdrop veil for splash card
            GameObject veilGo = new GameObject("BackdropVeil", typeof(RectTransform));
            veilGo.transform.SetParent(canvasGo.transform, false);
            StretchFull(veilGo.GetComponent<RectTransform>());
            _backdropVeilImg = veilGo.AddComponent<Image>();
            _backdropVeilImg.color = new Color(0.03f, 0.06f, 0.07f, 0f);
            veilGo.SetActive(false);

            // Top & Bottom Cinematic Letterbox Bars
            _topBarRt = CreateBar(canvasGo.transform, "LetterboxTop", top: true);
            _botBarRt = CreateBar(canvasGo.transform, "LetterboxBot", top: false);

            BuildSplashCard(canvasGo.transform);
            BuildDialoguePanel(canvasGo.transform);
            BuildFightStamp(canvasGo.transform);
            BuildSkipPill(canvasGo.transform);
        }

        private void BuildSplashCard(Transform parent)
        {
            _splashRootGo = new GameObject("BossSplashCard", typeof(RectTransform));
            _splashRootGo.transform.SetParent(parent, false);
            StretchFull(_splashRootGo.GetComponent<RectTransform>());
            _splashGroup = _splashRootGo.AddComponent<CanvasGroup>();

            // Full-width dark-emerald & obsidian banner band
            GameObject bandGo = new GameObject("SplashBand", typeof(RectTransform));
            bandGo.transform.SetParent(_splashRootGo.transform, false);
            _splashBandRt = bandGo.GetComponent<RectTransform>();
            _splashBandRt.anchorMin = new Vector2(0f, 0.5f);
            _splashBandRt.anchorMax = new Vector2(1f, 0.5f);
            _splashBandRt.pivot = new Vector2(0.5f, 0.5f);
            _splashBandRt.sizeDelta = new Vector2(0f, 224f);
            _splashBandRt.anchoredPosition = new Vector2(0f, -6f);

            Image bandBg = bandGo.AddComponent<Image>();
            bandBg.color = new Color(0.04f, 0.09f, 0.09f, 0.95f);

            GameObject innerAccent = new GameObject("InnerAccent", typeof(RectTransform));
            innerAccent.transform.SetParent(bandGo.transform, false);
            RectTransform accentRt = innerAccent.GetComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 0.12f);
            accentRt.anchorMax = new Vector2(1f, 0.88f);
            accentRt.offsetMin = Vector2.zero;
            accentRt.offsetMax = Vector2.zero;
            Image accentImg = innerAccent.AddComponent<Image>();
            accentImg.color = new Color(0.08f, 0.22f, 0.18f, 0.52f);

            // Warm gold & emerald double trims
            CreateBandTrim(bandGo.transform, isTop: true, offset: 0f, height: 4f, new Color(0.92f, 0.78f, 0.40f, 0.98f));
            CreateBandTrim(bandGo.transform, isTop: true, offset: 8f, height: 1.5f, new Color(0.42f, 0.96f, 0.78f, 0.65f));
            CreateBandTrim(bandGo.transform, isTop: false, offset: 0f, height: 4f, new Color(0.92f, 0.78f, 0.40f, 0.98f));
            CreateBandTrim(bandGo.transform, isTop: false, offset: 8f, height: 1.5f, new Color(0.42f, 0.96f, 0.78f, 0.65f));

            // Towering Boss Portrait Card popping cleanly above the top gold trim!
            GameObject portGo = new GameObject("SplashPortrait", typeof(RectTransform));
            portGo.transform.SetParent(bandGo.transform, false);
            _splashPortraitRt = portGo.GetComponent<RectTransform>();
            _splashPortraitRt.anchorMin = new Vector2(0.5f, 0f);
            _splashPortraitRt.anchorMax = new Vector2(0.5f, 0f);
            _splashPortraitRt.pivot = new Vector2(0.5f, 0f);
            _splashPortraitRt.sizeDelta = new Vector2(380f, 380f);
            _splashPortraitRt.anchoredPosition = new Vector2(-372f, 2f);

            _splashPortraitImg = portGo.AddComponent<Image>();
            _splashPortraitImg.preserveAspect = true;
            Shadow portSh = portGo.AddComponent<Shadow>();
            portSh.effectColor = new Color(0f, 0f, 0f, 0.78f);
            portSh.effectDistance = new Vector2(6f, -4f);

            // Right title & subtitle column
            GameObject colGo = new GameObject("SplashTextColumn", typeof(RectTransform));
            colGo.transform.SetParent(bandGo.transform, false);
            _splashTextColRt = colGo.GetComponent<RectTransform>();
            _splashTextColRt.anchorMin = new Vector2(0.5f, 0.5f);
            _splashTextColRt.anchorMax = new Vector2(0.5f, 0.5f);
            _splashTextColRt.pivot = new Vector2(0.5f, 0.5f);
            _splashTextColRt.sizeDelta = new Vector2(820f, 186f);
            _splashTextColRt.anchoredPosition = new Vector2(246f, 0f);

            Text subText = CreateText(
                colGo.transform, "SplashSubtitle", "Linh Hồn Rừng Thì Thầm Bị Tha Hóa",
                25, TextAnchor.LowerLeft, new Color(0.58f, 0.98f, 0.84f, 1f), bold: false);
            RectTransform subRt = subText.rectTransform;
            subRt.anchorMin = new Vector2(0f, 0.58f);
            subRt.anchorMax = new Vector2(1f, 0.85f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            Outline subOut = subText.gameObject.AddComponent<Outline>();
            subOut.effectColor = new Color(0.02f, 0.05f, 0.06f, 0.95f);
            subOut.effectDistance = new Vector2(2f, -2f);

            GameObject divGo = new GameObject("TitleDivider", typeof(RectTransform));
            divGo.transform.SetParent(colGo.transform, false);
            RectTransform divRt = divGo.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 0.52f);
            divRt.anchorMax = new Vector2(0.72f, 0.52f);
            divRt.sizeDelta = new Vector2(0f, 2.5f);
            divRt.anchoredPosition = Vector2.zero;
            Image divImg = divGo.AddComponent<Image>();
            divImg.color = new Color(0.92f, 0.78f, 0.42f, 0.90f);

            Text titleText = CreateText(
                colGo.transform, "SplashTitle", "HỘ VỆ CỔ THỤ",
                60, TextAnchor.UpperLeft, new Color(1.0f, 0.92f, 0.62f, 1f), bold: true);
            RectTransform titleRt = titleText.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.04f);
            titleRt.anchorMax = new Vector2(1f, 0.48f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;
            Outline titleOut = titleText.gameObject.AddComponent<Outline>();
            titleOut.effectColor = new Color(0.04f, 0.12f, 0.10f, 0.96f);
            titleOut.effectDistance = new Vector2(2.5f, -2.5f);

            _splashRootGo.SetActive(false);
        }

        private void BuildDialoguePanel(Transform parent)
        {
            _dialogueRootGo = new GameObject("BossIntroDialogueRoot", typeof(RectTransform));
            _dialogueRootGo.transform.SetParent(parent, false);
            StretchFull(_dialogueRootGo.GetComponent<RectTransform>());

            GameObject panelGo = new GameObject("DialoguePanel", typeof(RectTransform));
            panelGo.transform.SetParent(_dialogueRootGo.transform, false);
            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0f);
            panelRt.anchorMax = new Vector2(0.5f, 0f);
            panelRt.pivot = new Vector2(0.5f, 0f);
            panelRt.sizeDelta = new Vector2(1020f, 182f);
            panelRt.anchoredPosition = new Vector2(0f, 84f);

            Image outerBorder = panelGo.AddComponent<Image>();
            outerBorder.color = new Color(0.42f, 0.88f, 0.68f, 0.95f);

            Shadow panelShadow = panelGo.AddComponent<Shadow>();
            panelShadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
            panelShadow.effectDistance = new Vector2(0f, -6f);

            GameObject innerGo = new GameObject("DialogueInner", typeof(RectTransform));
            innerGo.transform.SetParent(panelGo.transform, false);
            RectTransform innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(3f, 3f);
            innerRt.offsetMax = new Vector2(-3f, -3f);
            Image innerBg = innerGo.AddComponent<Image>();
            innerBg.color = new Color(0.05f, 0.10f, 0.11f, 0.96f);

            // Portrait flush to panel bottom (pops dramatically above top edge!)
            GameObject portGo = new GameObject("DialoguePortrait", typeof(RectTransform));
            portGo.transform.SetParent(innerGo.transform, false);
            RectTransform portRt = portGo.GetComponent<RectTransform>();
            portRt.anchorMin = new Vector2(0f, 0f);
            portRt.anchorMax = new Vector2(0f, 0f);
            portRt.pivot = new Vector2(0.5f, 0f);
            portRt.sizeDelta = new Vector2(226f, 226f);
            portRt.anchoredPosition = new Vector2(124f, 0f);
            _dialoguePortraitImg = portGo.AddComponent<Image>();
            _dialoguePortraitImg.preserveAspect = true;

            _dialogueSpeakerText = CreateText(
                innerGo.transform, "SpeakerName", "HỘ VỆ CỔ THỤ",
                24, TextAnchor.MiddleLeft, new Color(0.58f, 0.98f, 0.82f, 1f), bold: true);
            RectTransform spkRt = _dialogueSpeakerText.rectTransform;
            spkRt.anchorMin = new Vector2(0f, 1f);
            spkRt.anchorMax = new Vector2(1f, 1f);
            spkRt.pivot = new Vector2(0f, 1f);
            spkRt.offsetMin = new Vector2(252f, -48f);
            spkRt.offsetMax = new Vector2(-28f, -12f);

            _dialogueBodyText = CreateText(
                innerGo.transform, "DialogueBody", string.Empty,
                22, TextAnchor.UpperLeft, new Color(0.95f, 0.97f, 0.95f, 1f), bold: false);
            RectTransform bodyRt = _dialogueBodyText.rectTransform;
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(252f, 34f);
            bodyRt.offsetMax = new Vector2(-28f, -54f);
            _dialogueBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _dialogueBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _dialogueBodyText.lineSpacing = 1.24f;

            _dialogueHintText = CreateText(
                innerGo.transform, "AdvanceHint", "[Space / E / Click] Tiếp tục ▶",
                16, TextAnchor.LowerRight, new Color(0.84f, 0.96f, 0.86f, 0.82f), bold: false);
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

            GameObject bar = new GameObject("StampBar", typeof(RectTransform));
            bar.transform.SetParent(container.transform, false);
            RectTransform barRt = bar.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0.5f);
            barRt.anchorMax = new Vector2(0.5f, 0.5f);
            barRt.sizeDelta = new Vector2(480f, 90f);
            Image barImg = bar.AddComponent<Image>();
            barImg.color = new Color(0.05f, 0.12f, 0.11f, 0.84f);

            CreateBandTrim(bar.transform, isTop: true, offset: 0f, height: 3f, new Color(0.46f, 0.96f, 0.78f, 0.96f));
            CreateBandTrim(bar.transform, isTop: false, offset: 0f, height: 3f, new Color(0.95f, 0.82f, 0.42f, 0.96f));

            Text stampText = CreateText(
                container.transform, "StampText", "CHIẾN!",
                84, TextAnchor.MiddleCenter, new Color(1.0f, 0.92f, 0.58f, 1f), bold: true);
            StretchFull(stampText.rectTransform);
            Outline outline = stampText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.18f, 0.14f, 0.96f);
            outline.effectDistance = new Vector2(3f, -3f);

            _stampRootGo.SetActive(false);
        }

        private void BuildSkipPill(Transform parent)
        {
            // Bottom-right inside bottom letterbox bar (never touches Quest Tracker!)
            _skipPillGo = new GameObject("SkipEscPill", typeof(RectTransform));
            _skipPillGo.transform.SetParent(parent, false);
            RectTransform rt = _skipPillGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(226f, 36f);
            rt.anchoredPosition = new Vector2(-32f, 16f);

            Image bg = _skipPillGo.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.09f, 0.11f, 0.86f);

            Outline border = _skipPillGo.AddComponent<Outline>();
            border.effectColor = new Color(0.42f, 0.88f, 0.68f, 0.75f);
            border.effectDistance = new Vector2(1.2f, -1.2f);

            GameObject fillGo = new GameObject("SkipFill", typeof(RectTransform));
            fillGo.transform.SetParent(_skipPillGo.transform, false);
            _skipFillRt = fillGo.GetComponent<RectTransform>();
            _skipFillRt.anchorMin = Vector2.zero;
            _skipFillRt.anchorMax = new Vector2(0f, 1f);
            _skipFillRt.offsetMin = Vector2.zero;
            _skipFillRt.offsetMax = Vector2.zero;
            _skipFillImg = fillGo.AddComponent<Image>();
            _skipFillImg.color = new Color(0.32f, 0.86f, 0.66f, 0.58f);

            Text lbl = CreateText(
                _skipPillGo.transform, "SkipLabel", "Giữ [ESC] để bỏ qua",
                16, TextAnchor.MiddleCenter, new Color(0.94f, 0.96f, 0.94f, 0.95f), bold: true);
            StretchFull(lbl.rectTransform);

            _skipPillGo.SetActive(false);
        }

        private static RectTransform CreateBar(Transform parent, string name, bool top)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = top ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
            rt.anchorMax = top ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
            rt.pivot = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = new Color(0.02f, 0.03f, 0.04f, 0.96f);
            return rt;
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
    }
}
