using System;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Opening World &amp; Backstory Intro Cutscene played strictly once on "Chơi mới" (New Game -> Map1A_MocKhe):
    /// - Part 1 (Full-Bleed Deluxe 16-bit/32-bit Pixel Art Storybook, Player-Paced):
    ///   3 full-screen handcrafted pixel art illustrations introducing Thung Lũng Vân Mộc (Cội Tâm Mạch &amp; Ba Thánh Ấn),
    ///   Thảm Họa Sương Rỗng &amp; Đại Phong Ấn của Edran, and Aren &amp; Mira's backstory — presented edge-to-edge with
    ///   gentle Ken Burns camera motion, slide-matched atmospheric lighting &amp; floating spirit motes, ornate medieval
    ///   filigree chronicle plaque, emerald-gold gem progress pips, and player-paced typewriter narration.
    /// - Part 2 (In-Engine 2D Pixel Arrival, ~9.4s):
    ///   Seamless fade onto live Map1A_MocKhe with warm morning sunbeams, drifting sunlit pollen, panoramic 2D camera
    ///   glide from Central Plaza down to the South Village Gate as unarmed Aren walks through the gate arch under the
    ///   ornate "CHƯƠNG 1 — NGÔI LÀNG BỊ LÃNG QUÊN" medieval crest + spacious arrival inner monologue.
    /// - Hold [ESC] (0.55s) at any moment to skip cleanly straight to gameplay past the South Village Gate.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntroCutsceneController : MonoBehaviour
    {
        private enum Phase
        {
            Storybook = 0,
            FadeToVillage = 1,
            VillageArrival = 2,
            Finished = 3
        }

        private sealed class LoreSlide
        {
            public string resourcePath;
            public string chapterLabel;
            public string heading;
            public string body;
            public Vector2 panStart;
            public Vector2 panEnd;
            public Color accentGlow;
            public Color motePrimary;
            public Color moteSecondary;
            public bool splitLeftRightMotes;
        }

        private static readonly LoreSlide[] Slides =
        {
            new LoreSlide
            {
                resourcePath = "IntroCutscene/intro_slide1_world_tree",
                chapterLabel = "TRUYỀN THUYẾT VÂN MỘC",
                heading = "KỶ NGUYÊN TÔN SÙNG MA THUẬT",
                body = "Tại Thung Lũng Vân Mộc, dòng sinh khí từ Cội Tâm Mạch luân chuyển qua Ba Thánh Ấn — Ấn Rễ, Ấn Nước và Ấn Gió — ban phép thuật cho hầu hết cư dân. Trong thế giới này, ma lực là niềm tự hào và là thước đo giá trị của mỗi con người.",
                panStart = new Vector2(-12f, 32f),
                panEnd   = new Vector2( 12f, 38f),
                accentGlow    = new Color(1.00f, 0.88f, 0.52f, 0.14f),
                motePrimary   = new Color(1.00f, 0.92f, 0.58f, 0.68f),
                moteSecondary = new Color(0.46f, 0.98f, 0.86f, 0.66f),
                splitLeftRightMotes = false
            },
            new LoreSlide
            {
                resourcePath = "IntroCutscene/intro_slide2_great_seal",
                chapterLabel = "TRUYỀN THUYẾT VÂN MỘC",
                heading = "THẢM HỌA SƯƠNG RỖNG & ĐẠI PHONG ẤN",
                body = "Hàng trăm năm trước, khi thảm họa Sương Rỗng trỗi dậy, đại pháp sư Edran đã thi triển Đại Phong Ấn khóa chặt Cội Tâm Mạch để cô lập bóng tối rồi biến mất vào truyền thuyết. Nhưng dòng ma lực tự nhiên bị ngắt đứt khiến thung lũng dần héo úa... và phong ấn nay đang rạn nứt.",
                panStart = new Vector2( 12f, 22f),
                panEnd   = new Vector2(-12f, 30f),
                accentGlow    = new Color(0.68f, 0.34f, 0.96f, 0.15f),
                motePrimary   = new Color(1.00f, 0.84f, 0.42f, 0.76f),
                moteSecondary = new Color(0.82f, 0.42f, 1.00f, 0.70f),
                splitLeftRightMotes = false
            },
            new LoreSlide
            {
                resourcePath = "IntroCutscene/intro_slide3_aren_mira",
                chapterLabel = "TRUYỀN THUYẾT VÂN MỘC",
                heading = "KIẾM SĨ VÔ MA LỰC & NGƯỜI CHỊ MẤT TÍCH",
                body = "Sinh ra tại Làng Mộc Khê mà không có lấy một giọt ma lực, Aren rời quê nhiều năm khổ luyện kiếm thuật thuần túy trên núi biên thùy. Trong khi đó, chị gái Mira — thiên tài phép thuật luôn bảo vệ cậu — đã tiến vào thung lũng điều tra Đại Phong Ấn từ một tháng trước và bặt vô âm tín...",
                panStart = new Vector2(-12f, 30f),
                panEnd   = new Vector2( 12f, 36f),
                accentGlow    = new Color(0.46f, 0.82f, 0.98f, 0.12f),
                motePrimary   = new Color(1.00f, 0.86f, 0.52f, 0.72f),
                moteSecondary = new Color(0.48f, 0.94f, 1.00f, 0.74f),
                splitLeftRightMotes = true
            }
        };

        private static IntroCutsceneController _activeInstance;
        private static bool _hookRegistered;
        private static float _finishedGuardUntil;

        public static bool PendingForNewGame { get; set; }
        public static bool IsPlaying => _activeInstance != null;
        public static bool RecentlyFinished => Time.unscaledTime < _finishedGuardUntil;
        public static IntroCutsceneController ActiveInstance => _activeInstance;

        private static readonly Vector3 PlazaStartFocus  = new Vector3(0.0f, -2.5f, 0f);
        private static readonly Vector3 GateArriveFocus  = new Vector3(0.0f, -19.5f, 0f);
        private static readonly Vector3 ArenGateStartPos = new Vector3(0.0f, -25.4f, 0f);
        private static readonly Vector3 ArenGateStopPos  = new Vector3(0.0f, -19.2f, 0f);

        private const float FadeToVillageDur = 0.65f;
        private const float Part2TotalDuration = 9.40f;
        private const float SkipHoldDuration = 0.55f;
        private const float TypewriterCharsPerSec = 58f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _activeInstance = null;
            PendingForNewGame = false;
            _finishedGuardUntil = 0f;
            if (_hookRegistered)
            {
                SceneManager.sceneLoaded -= HandleGlobalSceneLoaded;
                _hookRegistered = false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            if (_hookRegistered) return;
            _hookRegistered = true;
            SceneManager.sceneLoaded += HandleGlobalSceneLoaded;
        }

        private static void HandleGlobalSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Application.isPlaying) return;
            if (!PendingForNewGame) return;
            if (!string.Equals(scene.name, GameSaveSystem.FirstGameplayScene, StringComparison.OrdinalIgnoreCase)) return;

            PendingForNewGame = false;
            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasSword) return;
            StartIntroNow();
        }

        public static IntroCutsceneController StartIntroNow()
        {
            if (_activeInstance != null) return _activeInstance;
            GameObject go = new GameObject("Cutscene_IntroPrologue");
            IntroCutsceneController ctrl = go.AddComponent<IntroCutsceneController>();
            ctrl.Begin();
            return ctrl;
        }

        // Runtime state
        private Phase _phase = Phase.Storybook;
        private int _slideIndex;
        private float _slideAge;
        private float _crossfadeTimer;
        private float _crossfadeDuration = 0.65f;
        private float _charReveal;
        private bool _lineRevealed;
        private float _inputGuardUntil;
        private float _fadeToVillageTimer;
        private float _part2Elapsed;
        private float _skipHold;
        private bool _cameraReturning;
        private bool _completed;

        private ArenPlayerController _player;
        private CameraFollow2D _camFollow;

        // Loaded slide textures
        private readonly Texture2D[] _slideTextures = new Texture2D[3];

        // Part 1 Storybook UI
        private Canvas _canvas;
        private GameObject _storybookRoot;
        private RawImage _artCurrentImg;
        private RectTransform _artCurrentRt;
        private RawImage _artPrevImg;
        private RectTransform _artPrevRt;
        private Image _moodGlowImg;
        private Text _slideBadgeText;
        private readonly Image[] _progressGems = new Image[3];
        private Text _slideHeadingText;
        private Text _slideBodyText;
        private Text _continuePromptText;

        // Part 2 In-Engine Cinema UI
        private GameObject _cinemaRoot;
        private Image _vignetteImg;
        private Image _morningSunWashImg;
        private RectTransform _topBarRt;
        private RectTransform _botBarRt;
        private CanvasGroup _part2SubGroup;
        private CanvasGroup _chapterBannerGroup;
        private RectTransform _chapterBannerRt;

        // Shared Black Curtain + Hold-to-Skip Pill
        private Image _blackCurtainImg;
        private Image _skipFillImg;

        private struct Mote
        {
            public RectTransform rt;
            public Image img;
            public Vector2 pos;
            public Vector2 vel;
            public float phase;
            public float baseAlpha;
            public bool useSecondary;
        }
        private Mote[] _storybookMotes;
        private Mote[] _villageMotes;

        private readonly List<Sprite> _ownedSprites = new List<Sprite>();
        private Sprite _solidWhiteSprite;
        private Sprite _vignetteSprite;
        private Sprite _bannerGradSprite;
        private Sprite _topScrimSprite;
        private Sprite _botScrimSprite;
        private Sprite _radialGlowSprite;
        private Sprite _sunbeamWashSprite;
        private Sprite _cornerFiligreeSprite;
        private Sprite _diamondCrestSprite;
        private Sprite _gemPipSprite;
        private Sprite _moteDiamondSprite;

        private void Begin()
        {
            _activeInstance = this;
            _phase = Phase.Storybook;
            _slideIndex = 0;
            _slideAge = 0f;
            _inputGuardUntil = Time.unscaledTime + 0.35f;

            if (EscMenuHud.IsMenuOpen) EscMenuHud.CloseMenu(playCloseSfx: false);
            DialogueBoxHud.CloseIfOpen();
            SaveSlotMenuHud.CloseAll(playSfx: false);
            Time.timeScale = 1f;

            if (GameTimeOfDayManager.Instance != null)
            {
                GameTimeOfDayManager.Instance.SetPaused(false);
                GameTimeOfDayManager.Instance.SetTimeHours(9.5f);
            }

            _player = ArenPlayerController.Instance != null
                ? ArenPlayerController.Instance
                : FindFirstObjectByType<ArenPlayerController>();
            if (_player != null)
            {
                _player.BeginCutsceneChoreography();
                _player.transform.position = ArenGateStartPos;
                _player.SetFacingFromDirection(Vector2.up);
                Physics2D.SyncTransforms();
            }

            _camFollow = Camera.main != null
                ? Camera.main.GetComponent<CameraFollow2D>()
                : FindFirstObjectByType<CameraFollow2D>();

            for (int i = 0; i < Slides.Length; i++)
            {
                _slideTextures[i] = Resources.Load<Texture2D>(Slides[i].resourcePath);
            }

            BuildCanvas();
            ShowSlide(0, withCrossfade: false);
        }

        private void Update()
        {
            if (_completed) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            HandleHoldToSkip(dt);
            if (_completed) return;

            switch (_phase)
            {
                case Phase.Storybook:
                    UpdateStorybook(dt);
                    break;
                case Phase.FadeToVillage:
                    UpdateFadeToVillage(dt);
                    break;
                case Phase.VillageArrival:
                    UpdateVillageArrival(dt);
                    break;
            }
        }

        // =========================================================================
        // Part 1 — Full-Bleed 16:9 Pixel Art Storybook (Player-Paced)
        // =========================================================================

        private void ShowSlide(int index, bool withCrossfade)
        {
            _slideIndex = Mathf.Clamp(index, 0, Slides.Length - 1);
            _slideAge = 0f;
            _charReveal = 0f;
            _lineRevealed = false;
            _inputGuardUntil = Time.unscaledTime + 0.22f;

            LoreSlide s = Slides[_slideIndex];
            if (withCrossfade && _artCurrentImg.texture != null)
            {
                _artPrevImg.texture = _artCurrentImg.texture;
                _artPrevImg.color = Color.white;
                _artPrevRt.anchoredPosition = _artCurrentRt.anchoredPosition;
                _artPrevRt.localScale = _artCurrentRt.localScale;
                _crossfadeTimer = _crossfadeDuration;
            }
            else
            {
                _artPrevImg.color = Color.clear;
                _crossfadeTimer = 0f;
            }

            Texture2D tex = _slideTextures[_slideIndex];
            _artCurrentImg.texture = tex;
            _artCurrentImg.color = tex != null
                ? new Color(1f, 1f, 1f, withCrossfade ? 0f : 1f)
                : new Color(0.10f, 0.12f, 0.16f, 1f);
            _artCurrentRt.anchoredPosition = s.panStart;
            _artCurrentRt.localScale = Vector3.one * 1.07f;

            _slideBadgeText.text = s.chapterLabel;
            _slideHeadingText.text = s.heading;
            _slideBodyText.text = string.Empty;
            _continuePromptText.text = _slideIndex < Slides.Length - 1
                ? "[Space / Click]  Tiếp tục  ▸"
                : "[Space / Click]  Bước vào Làng Mộc Khê  ▸";

            // Update illuminated diamond slide progress pips
            for (int i = 0; i < _progressGems.Length; i++)
            {
                if (_progressGems[i] == null) continue;
                if (i == _slideIndex)
                {
                    _progressGems[i].color = new Color(0.54f, 0.98f, 0.78f, 1f);
                    _progressGems[i].rectTransform.localScale = Vector3.one * 1.25f;
                }
                else if (i < _slideIndex)
                {
                    _progressGems[i].color = new Color(0.92f, 0.76f, 0.42f, 0.92f);
                    _progressGems[i].rectTransform.localScale = Vector3.one;
                }
                else
                {
                    _progressGems[i].color = new Color(0.45f, 0.40f, 0.34f, 0.65f);
                    _progressGems[i].rectTransform.localScale = Vector3.one * 0.90f;
                }
            }

            // Recolor ambient mood glow & particles to match current slide atmosphere
            if (_moodGlowImg != null)
            {
                _moodGlowImg.color = s.accentGlow;
            }
            RecolorStorybookMotes(s);
        }

        private void UpdateStorybook(float dt)
        {
            _slideAge += dt;

            if (_slideIndex == 0 && _slideAge < 0.75f)
            {
                float a = 1f - SmoothStep(_slideAge / 0.75f);
                _blackCurtainImg.color = new Color(0.02f, 0.02f, 0.03f, a);
            }
            else
            {
                _blackCurtainImg.color = Color.clear;
            }

            if (_crossfadeTimer > 0f)
            {
                _crossfadeTimer = Mathf.Max(0f, _crossfadeTimer - dt);
                float t = 1f - (_crossfadeTimer / _crossfadeDuration);
                float sm = SmoothStep(t);
                _artCurrentImg.color = new Color(1f, 1f, 1f, sm);
                _artPrevImg.color = new Color(1f, 1f, 1f, 1f - sm);
            }
            else if (_artCurrentImg.texture != null)
            {
                _artCurrentImg.color = Color.white;
                _artPrevImg.color = Color.clear;
            }

            // Silky slow Ken Burns zoom + pan (1.07x -> 1.11x, sub-pixel smooth with pixelPerfect=false)
            LoreSlide s = Slides[_slideIndex];
            float kbT = Mathf.Clamp01(_slideAge / 22f);
            float scale = Mathf.Lerp(1.07f, 1.11f, kbT);
            _artCurrentRt.localScale = new Vector3(scale, scale, 1f);
            _artCurrentRt.anchoredPosition = Vector2.Lerp(s.panStart, s.panEnd, kbT);

            // Subtle breathing atmospheric glow pulse (adds living energy to World Tree, Great Seal, & Lantern)
            if (_moodGlowImg != null)
            {
                float breath = 0.84f + 0.16f * Mathf.Sin(Time.unscaledTime * (_slideIndex == 1 ? 3.2f : 1.7f));
                Color g = s.accentGlow;
                g.a *= breath;
                _moodGlowImg.color = g;
            }

            UpdateMoteArray(_storybookMotes, dt, globalAlpha: 1f, s.splitLeftRightMotes, s.motePrimary, s.moteSecondary);

            if (!_lineRevealed)
            {
                _charReveal += dt * TypewriterCharsPerSec;
                int shown = Mathf.Clamp(Mathf.FloorToInt(_charReveal), 0, s.body.Length);
                _slideBodyText.text = s.body.Substring(0, shown);
                if (shown >= s.body.Length)
                {
                    _lineRevealed = true;
                }
            }

            float pulse = _lineRevealed
                ? (0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 3.8f))
                : 0.42f;
            _continuePromptText.color = new Color(0.99f, 0.89f, 0.54f, pulse);

            if (Time.unscaledTime < _inputGuardUntil) return;

            bool advance = false;
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                advance = true;
            if (!advance && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                advance = true;
            if (!advance && Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
                advance = true;

            if (advance)
            {
                AdvanceStorybookStep();
            }
        }

        public void AdvanceStorybookStep()
        {
            if (_phase != Phase.Storybook) return;
            LoreSlide s = Slides[_slideIndex];

            if (!_lineRevealed)
            {
                _lineRevealed = true;
                _slideBodyText.text = s.body;
                _inputGuardUntil = Time.unscaledTime + 0.16f;
                return;
            }

            if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayUiSfx(UiSfxId.Click);
            if (_slideIndex + 1 < Slides.Length)
            {
                ShowSlide(_slideIndex + 1, withCrossfade: true);
            }
            else
            {
                BeginFadeToVillage();
            }
        }

        // =========================================================================
        // Part 2 — Seamless In-Engine 2D Map 1A Village Arrival
        // =========================================================================

        private void BeginFadeToVillage()
        {
            _phase = Phase.FadeToVillage;
            _fadeToVillageTimer = 0f;
        }

        private void UpdateFadeToVillage(float dt)
        {
            _fadeToVillageTimer += dt;
            float t = Mathf.Clamp01(_fadeToVillageTimer / FadeToVillageDur);
            _blackCurtainImg.color = new Color(0.02f, 0.02f, 0.03f, SmoothStep(t));

            if (t >= 1f)
            {
                EnterVillageArrivalPhase();
            }
        }

        private void EnterVillageArrivalPhase()
        {
            _phase = Phase.VillageArrival;
            _part2Elapsed = 0f;
            _cameraReturning = false;

            _storybookRoot.SetActive(false);
            _cinemaRoot.SetActive(true);

            if (_player == null)
            {
                _player = ArenPlayerController.Instance != null
                    ? ArenPlayerController.Instance
                    : FindFirstObjectByType<ArenPlayerController>();
            }
            if (_player != null)
            {
                _player.BeginCutsceneChoreography();
                _player.transform.position = ArenGateStartPos;
                _player.SetFacingFromDirection(Vector2.up);
                Physics2D.SyncTransforms();
            }

            if (_camFollow == null)
            {
                _camFollow = Camera.main != null
                    ? Camera.main.GetComponent<CameraFollow2D>()
                    : FindFirstObjectByType<CameraFollow2D>();
            }
            if (_camFollow != null)
            {
                _camFollow.SnapCinematicOverride(PlazaStartFocus, zoomMultiplier: 0.88f);
            }
        }

        private void UpdateVillageArrival(float dt)
        {
            _part2Elapsed += dt;

            // 1. Fade black curtain smoothly away (0.00 - 0.85s)
            float curtainAlpha = _part2Elapsed < 0.85f ? (1f - SmoothStep(_part2Elapsed / 0.85f)) : 0f;
            _blackCurtainImg.color = new Color(0.02f, 0.02f, 0.03f, curtainAlpha);

            // 2. Cinema letterbox bars + warm golden morning sunbeams & sunlit dust motes
            float outT = _part2Elapsed > 8.45f ? Mathf.Clamp01((_part2Elapsed - 8.45f) / 0.90f) : 0f;
            float barProg = 1f - SmoothStep(outT);
            const float barH = 120f;
            _topBarRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(barH + 4f, 0f, barProg));
            _botBarRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-(barH + 4f), 0f, barProg));
            _vignetteImg.color = new Color(0.03f, 0.04f, 0.08f, barProg * 0.42f);

            if (_morningSunWashImg != null)
            {
                float sunPulse = 0.88f + 0.12f * Mathf.Sin(_part2Elapsed * 1.4f);
                _morningSunWashImg.color = new Color(1.00f, 0.90f, 0.64f, barProg * 0.22f * sunPulse);
            }
            UpdateMoteArray(
                _villageMotes, dt, globalAlpha: barProg, splitLeftRight: false,
                new Color(1.00f, 0.94f, 0.66f, 0.62f),
                new Color(0.92f, 0.98f, 0.78f, 0.54f));

            // 3. Smooth 2D panoramic camera glide from Central Plaza down main road -> South Village Gate
            if (_part2Elapsed < 8.10f)
            {
                float panT = SmoothStep(Mathf.Clamp01((_part2Elapsed - 0.35f) / 3.45f));
                Vector3 camFocus = Vector3.Lerp(PlazaStartFocus, GateArriveFocus, panT);
                float camZoom = Mathf.Lerp(0.88f, 0.82f, panT);
                if (_camFollow != null) _camFollow.UpdateCinematicOverride(camFocus, camZoom, panSpeed: 4.5f);
            }
            else if (!_cameraReturning)
            {
                _cameraReturning = true;
                if (_camFollow != null) _camFollow.EndCinematicOverride(returnSpeed: 4.2f);
            }

            // 4. Aren walks completely through the Wooden South Village Gate onto the sunlit avenue (2.10 - 4.75s)
            if (_player != null)
            {
                if (_part2Elapsed >= 2.10f)
                {
                    _player.DriveCutsceneMove(ArenGateStopPos, speed: 2.38f, faceDir: Vector2.up, dt: dt);
                }
                else
                {
                    _player.DriveCutsceneMove(ArenGateStartPos, speed: 0f, faceDir: Vector2.up, dt: dt);
                }
            }

            // 5. Ornate Chapter 1 Medieval Title Card (2.20 - 6.35s)
            float bannerAlpha = ComputeFadeWindow(_part2Elapsed, 2.20f, 6.35f, 0.42f);
            _chapterBannerGroup.alpha = bannerAlpha;
            if (bannerAlpha > 0.001f)
            {
                float openT = SmoothStep(Mathf.Clamp01((_part2Elapsed - 2.20f) / 0.48f));
                _chapterBannerRt.localScale = new Vector3(Mathf.Lerp(0.80f, 1.0f, openT), 1f, 1f);
            }

            // 6. Aren's arrival inner monologue (4.65 - 8.55s -> 3.90s calm reading time)
            float subAlpha = ComputeFadeWindow(_part2Elapsed, 4.65f, 8.55f, 0.35f);
            _part2SubGroup.alpha = subAlpha;

            if (_part2Elapsed >= Part2TotalDuration)
            {
                FinishIntro(skipped: false);
            }
        }

        // =========================================================================
        // Hold-to-Skip ([ESC] 0.55s) & Clean Completion
        // =========================================================================

        private void HandleHoldToSkip(float dt)
        {
            Keyboard kb = Keyboard.current;
            bool held = kb != null && kb.escapeKey.isPressed;
            if (!held && Gamepad.current != null)
            {
                held = Gamepad.current.buttonEast.isPressed || Gamepad.current.startButton.isPressed;
            }

            if (held)
            {
                _skipHold += dt;
                if (_skipHold >= SkipHoldDuration)
                {
                    FinishIntro(skipped: true);
                    return;
                }
            }
            else
            {
                _skipHold = Mathf.MoveTowards(_skipHold, 0f, dt * 2.6f);
            }

            if (_skipFillImg != null)
            {
                _skipFillImg.fillAmount = Mathf.Clamp01(_skipHold / SkipHoldDuration);
            }
        }

        public void ForceSkipImmediate()
        {
            if (!_completed) FinishIntro(skipped: true);
        }

        private void FinishIntro(bool skipped)
        {
            if (_completed) return;
            _completed = true;
            _phase = Phase.Finished;

            if (_player == null)
            {
                _player = ArenPlayerController.Instance != null
                    ? ArenPlayerController.Instance
                    : FindFirstObjectByType<ArenPlayerController>();
            }
            if (_player != null)
            {
                if (skipped)
                {
                    _player.transform.position = ArenGateStopPos;
                    _player.SetFacingFromDirection(Vector2.up);
                }
                _player.EndCutsceneChoreography();
            }

            if (_camFollow == null)
            {
                _camFollow = Camera.main != null
                    ? Camera.main.GetComponent<CameraFollow2D>()
                    : FindFirstObjectByType<CameraFollow2D>();
            }
            if (_camFollow != null)
            {
                if (skipped) _camFollow.SnapEndCinematicOverride();
                else _camFollow.EndCinematicOverride(returnSpeed: 6.0f);
            }

            _finishedGuardUntil = Time.unscaledTime + 0.35f;
            if (_activeInstance == this) _activeInstance = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_activeInstance == this)
            {
                _activeInstance = null;
                // Must use Unity's overloaded != null (NEVER C# ?.) so stopping Play Mode never touches a destroyed camera!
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

        // =========================================================================
        // Deluxe Full-Bleed Medieval RPG uGUI Construction (1920x1080 reference)
        // =========================================================================

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("IntroCutscene_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // IMPORTANT: Keep pixelPerfect=false so slow Ken Burns pan/zoom interpolates smoothly on GPU with ZERO screen shake/jitter!
            _canvas.pixelPerfect = false;
            _canvas.sortingOrder = 109;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _solidWhiteSprite = CreateSolidSprite();
            _vignetteSprite = CreateVignetteSprite(128);
            _bannerGradSprite = CreateBannerGradientSprite(128, 16);
            _topScrimSprite = CreateVerticalScrimSprite(64, topOpaque: true);
            _botScrimSprite = CreateVerticalScrimSprite(64, topOpaque: false);
            _radialGlowSprite = CreateRadialGlowSprite(96);
            _sunbeamWashSprite = CreateSunbeamWashSprite(128);
            _cornerFiligreeSprite = CreatePixelCornerFiligreeSprite();
            _diamondCrestSprite = CreatePixelDiamondCrestSprite();
            _gemPipSprite = CreatePixelGemPipSprite();
            _moteDiamondSprite = CreatePixelMoteSprite();

            Font displayFont = GameFontProvider.DisplayFont;
            Font boldFont = GameFontProvider.UiBoldFont;
            Font bodyFont = GameFontProvider.UiBodyFont;

            // --- PART 1: FULL-BLEED STORYBOOK ROOT ---
            _storybookRoot = new GameObject("Storybook_Root", typeof(RectTransform));
            _storybookRoot.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)_storybookRoot.transform);
            Image sbBg = _storybookRoot.AddComponent<Image>();
            sbBg.color = new Color(0.02f, 0.02f, 0.03f, 1f);
            sbBg.raycastTarget = false;

            // Full-Screen 16:9 Artwork Viewport (edge-to-edge so 100% of the rich illustrations shine!)
            GameObject artMaskGo = new GameObject("IllustrationViewport", typeof(RectTransform));
            artMaskGo.transform.SetParent(_storybookRoot.transform, false);
            Stretch((RectTransform)artMaskGo.transform);
            artMaskGo.AddComponent<RectMask2D>();

            _artPrevImg = CreateIllustrationLayer(artMaskGo.transform, "ArtPrev", out _artPrevRt);
            _artCurrentImg = CreateIllustrationLayer(artMaskGo.transform, "ArtCurrent", out _artCurrentRt);

            // Subtle breathing mood radiance overlay
            GameObject glowGo = new GameObject("MoodGlow", typeof(RectTransform));
            glowGo.transform.SetParent(artMaskGo.transform, false);
            Stretch((RectTransform)glowGo.transform);
            _moodGlowImg = glowGo.AddComponent<Image>();
            _moodGlowImg.sprite = _radialGlowSprite;
            _moodGlowImg.color = Color.clear;
            _moodGlowImg.raycastTarget = false;

            // Soft cinematic edge vignette (keeps center crisp and vivid)
            GameObject sbVig = new GameObject("StorybookVignette", typeof(RectTransform));
            sbVig.transform.SetParent(artMaskGo.transform, false);
            Stretch((RectTransform)sbVig.transform);
            Image sbVigImg = sbVig.AddComponent<Image>();
            sbVigImg.sprite = _vignetteSprite;
            sbVigImg.color = new Color(0.02f, 0.02f, 0.05f, 0.58f);
            sbVigImg.raycastTarget = false;

            // Rich drifting ambient spirit fireflies / embers / petals
            _storybookMotes = BuildMoteArray(artMaskGo.transform, "StoryMote", 30, 5f, 10f);

            // Translucent top gradient scrim (protects header legibility without chopping the sky!)
            GameObject topScrim = new GameObject("Storybook_TopScrim", typeof(RectTransform));
            topScrim.transform.SetParent(_storybookRoot.transform, false);
            RectTransform tsRt = (RectTransform)topScrim.transform;
            tsRt.anchorMin = new Vector2(0f, 1f);
            tsRt.anchorMax = new Vector2(1f, 1f);
            tsRt.pivot = new Vector2(0.5f, 1f);
            tsRt.anchoredPosition = Vector2.zero;
            tsRt.sizeDelta = new Vector2(0f, 92f);
            Image tsImg = topScrim.AddComponent<Image>();
            tsImg.sprite = _topScrimSprite;
            tsImg.color = new Color(0.03f, 0.025f, 0.04f, 0.86f);
            tsImg.raycastTarget = false;

            // Top-left Chronicle Label + 3 Illuminated Diamond Slide Progress Pips
            _slideBadgeText = CreateTextLabel(topScrim.transform, "SlideBadge", boldFont, 16,
                new Vector2(44f, -18f), new Vector2(280f, 30f), TextAnchor.MiddleLeft, new Color(0.95f, 0.84f, 0.52f, 0.96f),
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f));

            for (int i = 0; i < 3; i++)
            {
                GameObject pipGo = new GameObject($"SlideGem_{i}", typeof(RectTransform));
                pipGo.transform.SetParent(topScrim.transform, false);
                RectTransform prt = (RectTransform)pipGo.transform;
                prt.anchorMin = new Vector2(0f, 1f);
                prt.anchorMax = new Vector2(0f, 1f);
                prt.pivot = new Vector2(0.5f, 0.5f);
                prt.anchoredPosition = new Vector2(286f + i * 24f, -33f);
                prt.sizeDelta = new Vector2(14f, 14f);
                Image pImg = pipGo.AddComponent<Image>();
                pImg.sprite = _gemPipSprite;
                pImg.raycastTarget = false;
                _progressGems[i] = pImg;
            }

            // Soft bottom gradient scrim grounding the floating medieval narration plaque
            GameObject botScrim = new GameObject("Storybook_BotScrim", typeof(RectTransform));
            botScrim.transform.SetParent(_storybookRoot.transform, false);
            RectTransform bsRt = (RectTransform)botScrim.transform;
            bsRt.anchorMin = new Vector2(0f, 0f);
            bsRt.anchorMax = new Vector2(1f, 0f);
            bsRt.pivot = new Vector2(0.5f, 0f);
            bsRt.anchoredPosition = Vector2.zero;
            bsRt.sizeDelta = new Vector2(0f, 290f);
            Image bsImg = botScrim.AddComponent<Image>();
            bsImg.sprite = _botScrimSprite;
            bsImg.color = new Color(0.02f, 0.018f, 0.028f, 0.92f);
            bsImg.raycastTarget = false;

            // Floating Ornate Medieval Chronicle Narration Plaque (1580x198, y=24 above bottom)
            GameObject plaque = new GameObject("Storybook_ChroniclePlaque", typeof(RectTransform));
            plaque.transform.SetParent(_storybookRoot.transform, false);
            RectTransform plRt = (RectTransform)plaque.transform;
            plRt.anchorMin = new Vector2(0.5f, 0f);
            plRt.anchorMax = new Vector2(0.5f, 0f);
            plRt.pivot = new Vector2(0.5f, 0f);
            plRt.anchoredPosition = new Vector2(0f, 22f);
            plRt.sizeDelta = new Vector2(1580f, 198f);

            // Outer dark bronze-obsidian border + translucent obsidian-mahogany velvet interior
            Image plOuter = plaque.AddComponent<Image>();
            plOuter.color = new Color(0.14f, 0.10f, 0.07f, 0.96f);
            plOuter.raycastTarget = false;

            GameObject plGoldFrame = new GameObject("GoldFrame", typeof(RectTransform));
            plGoldFrame.transform.SetParent(plaque.transform, false);
            RectTransform gfRt = (RectTransform)plGoldFrame.transform;
            gfRt.anchorMin = Vector2.zero;
            gfRt.anchorMax = Vector2.one;
            gfRt.offsetMin = new Vector2(3f, 3f);
            gfRt.offsetMax = new Vector2(-3f, -3f);
            plGoldFrame.AddComponent<Image>().color = new Color(0.76f, 0.60f, 0.30f, 0.92f);

            GameObject plInner = new GameObject("VelvetInner", typeof(RectTransform));
            plInner.transform.SetParent(plGoldFrame.transform, false);
            RectTransform inRt = (RectTransform)plInner.transform;
            inRt.anchorMin = Vector2.zero;
            inRt.anchorMax = Vector2.one;
            inRt.offsetMin = new Vector2(2f, 2f);
            inRt.offsetMax = new Vector2(-2f, -2f);
            plInner.AddComponent<Image>().color = new Color(0.055f, 0.044f, 0.040f, 0.90f);

            // Subtle inner dark-gold secondary inset line
            GameObject plInset = new GameObject("InnerHairline", typeof(RectTransform));
            plInset.transform.SetParent(plInner.transform, false);
            RectTransform ihRt = (RectTransform)plInset.transform;
            ihRt.anchorMin = Vector2.zero;
            ihRt.anchorMax = Vector2.one;
            ihRt.offsetMin = new Vector2(8f, 8f);
            ihRt.offsetMax = new Vector2(-8f, -8f);
            CreateOutlineBorder(plInset.transform, new Color(0.56f, 0.44f, 0.24f, 0.45f), thickness: 1.5f);

            // 4 Ornate Pixel-Art Medieval Filigree Corner Brackets!
            CreateCornerOrnament(plaque.transform, flipX: false, flipY: false);
            CreateCornerOrnament(plaque.transform, flipX: true,  flipY: false);
            CreateCornerOrnament(plaque.transform, flipX: false, flipY: true);
            CreateCornerOrnament(plaque.transform, flipX: true,  flipY: true);

            // Golden Chapter Heading + Ornate Emerald-Gold Diamond Divider Crest
            _slideHeadingText = CreateTextLabel(plInner.transform, "Heading", displayFont, 23,
                new Vector2(46f, -15f), new Vector2(1460f, 32f), TextAnchor.MiddleLeft, new Color(1.00f, 0.90f, 0.56f, 1f),
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f));

            GameObject crestDiv = new GameObject("PlaqueDividerCrest", typeof(RectTransform));
            crestDiv.transform.SetParent(plInner.transform, false);
            RectTransform cdRt = (RectTransform)crestDiv.transform;
            cdRt.anchorMin = new Vector2(0f, 1f);
            cdRt.anchorMax = new Vector2(0f, 1f);
            cdRt.pivot = new Vector2(0f, 0.5f);
            cdRt.anchoredPosition = new Vector2(44f, -52f);
            cdRt.sizeDelta = new Vector2(420f, 12f);
            Image cdImg = crestDiv.AddComponent<Image>();
            cdImg.sprite = _diamondCrestSprite;
            cdImg.color = Color.white;
            cdImg.raycastTarget = false;

            _slideBodyText = CreateTextLabel(plInner.transform, "Body", bodyFont, 23,
                new Vector2(46f, -64f), new Vector2(1476f, 96f), TextAnchor.UpperLeft, new Color(0.97f, 0.95f, 0.89f, 1f),
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f));
            _slideBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _slideBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _slideBodyText.lineSpacing = 1.28f;

            _continuePromptText = CreateTextLabel(plInner.transform, "ContinuePrompt", boldFont, 17,
                new Vector2(-34f, 13f), new Vector2(420f, 26f), TextAnchor.MiddleRight, new Color(0.99f, 0.89f, 0.54f, 1f),
                anchorMin: new Vector2(1f, 0f), anchorMax: new Vector2(1f, 0f), pivot: new Vector2(1f, 0f));

            // --- PART 2: IN-ENGINE MAP 1A CINEMA ROOT ---
            _cinemaRoot = new GameObject("VillageArrival_CinemaRoot", typeof(RectTransform));
            _cinemaRoot.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)_cinemaRoot.transform);

            // Warm diagonal morning sunbeam wash across Làng Mộc Khê
            GameObject sunGo = new GameObject("MorningSunWash", typeof(RectTransform));
            sunGo.transform.SetParent(_cinemaRoot.transform, false);
            Stretch((RectTransform)sunGo.transform);
            _morningSunWashImg = sunGo.AddComponent<Image>();
            _morningSunWashImg.sprite = _sunbeamWashSprite;
            _morningSunWashImg.color = Color.clear;
            _morningSunWashImg.raycastTarget = false;

            // Subtle drifting sunlit village pollen motes
            _villageMotes = BuildMoteArray(_cinemaRoot.transform, "VillageMote", 18, 4f, 8f);

            GameObject vigGo = new GameObject("Vignette", typeof(RectTransform));
            vigGo.transform.SetParent(_cinemaRoot.transform, false);
            Stretch((RectTransform)vigGo.transform);
            _vignetteImg = vigGo.AddComponent<Image>();
            _vignetteImg.sprite = _vignetteSprite;
            _vignetteImg.color = Color.clear;
            _vignetteImg.raycastTarget = false;

            _topBarRt = CreateLetterboxBar(_cinemaRoot.transform, isTop: true, height: 120f);
            _botBarRt = CreateLetterboxBar(_cinemaRoot.transform, isTop: false, height: 120f);

            // Part 2 Aren Subtitle on Bottom Letterbox
            GameObject p2SubGo = new GameObject("ArrivalSubtitle", typeof(RectTransform));
            p2SubGo.transform.SetParent(_botBarRt, false);
            RectTransform p2Srt = (RectTransform)p2SubGo.transform;
            p2Srt.anchorMin = new Vector2(0.5f, 0.5f);
            p2Srt.anchorMax = new Vector2(0.5f, 0.5f);
            p2Srt.pivot = new Vector2(0.5f, 0.5f);
            p2Srt.anchoredPosition = Vector2.zero;
            p2Srt.sizeDelta = new Vector2(1420f, 80f);
            _part2SubGroup = p2SubGo.AddComponent<CanvasGroup>();
            _part2SubGroup.alpha = 0f;

            CrispUiText p2t = p2SubGo.AddComponent<CrispUiText>();
            p2t.font = boldFont;
            p2t.fontSize = 24;
            p2t.supportRichText = true;
            p2t.alignment = TextAnchor.MiddleCenter;
            p2t.color = new Color(0.98f, 0.96f, 0.89f, 1f);
            p2t.horizontalOverflow = HorizontalWrapMode.Wrap;
            p2t.lineSpacing = 1.24f;
            p2t.text = "<color=#F5D57C>Aren:</color>  \"Cuối cùng cũng về tới Mộc Khê... Làng yên ắng lạ thường, lại có màn sương đen phía Bắc. Phải lên Quảng Trường gặp Trưởng làng Elen hỏi tin chị Mira ngay!\"";
            p2t.raycastTarget = false;
            Shadow p2sh = p2SubGo.AddComponent<Shadow>();
            p2sh.effectColor = new Color(0.02f, 0.02f, 0.03f, 0.96f);
            p2sh.effectDistance = new Vector2(1.5f, -1.5f);

            // Ornate Chapter 1 Medieval Title Banner (upper center)
            GameObject banGo = new GameObject("Chapter1Banner", typeof(RectTransform));
            banGo.transform.SetParent(_cinemaRoot.transform, false);
            _chapterBannerRt = (RectTransform)banGo.transform;
            _chapterBannerRt.anchorMin = new Vector2(0.5f, 1f);
            _chapterBannerRt.anchorMax = new Vector2(0.5f, 1f);
            _chapterBannerRt.pivot = new Vector2(0.5f, 1f);
            _chapterBannerRt.anchoredPosition = new Vector2(0f, -148f);
            _chapterBannerRt.sizeDelta = new Vector2(920f, 162f);
            _chapterBannerGroup = banGo.AddComponent<CanvasGroup>();
            _chapterBannerGroup.alpha = 0f;

            Image banBg = banGo.AddComponent<Image>();
            banBg.sprite = _bannerGradSprite;
            banBg.color = new Color(0.05f, 0.038f, 0.032f, 0.92f);
            banBg.raycastTarget = false;

            CreateBannerLine(banGo.transform, y: -4f,   width: 720f, color: new Color(0.96f, 0.82f, 0.44f, 0.90f));
            CreateBannerLine(banGo.transform, y: -156f, width: 720f, color: new Color(0.96f, 0.82f, 0.44f, 0.90f));

            CreateTextLabel(banGo.transform, "ChapterNum", boldFont, 18,
                new Vector2(0f, -14f), new Vector2(760f, 26f), TextAnchor.MiddleCenter, new Color(0.88f, 0.78f, 0.50f, 0.96f),
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f), pivot: new Vector2(0.5f, 1f)).text = "CHƯƠNG 1";

            CreateTextLabel(banGo.transform, "ChapterTitle", displayFont, 40,
                new Vector2(0f, -40f), new Vector2(840f, 52f), TextAnchor.MiddleCenter, new Color(1.00f, 0.91f, 0.56f, 1f),
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f), pivot: new Vector2(0.5f, 1f)).text = "NGÔI LÀNG BỊ LÃNG QUÊN";

            // Ornate pixel-art emerald-gold crest right between main title and village subtitle
            GameObject banCrest = new GameObject("ChapterCrest", typeof(RectTransform));
            banCrest.transform.SetParent(banGo.transform, false);
            RectTransform bcRt = (RectTransform)banCrest.transform;
            bcRt.anchorMin = new Vector2(0.5f, 1f);
            bcRt.anchorMax = new Vector2(0.5f, 1f);
            bcRt.pivot = new Vector2(0.5f, 0.5f);
            bcRt.anchoredPosition = new Vector2(0f, -101f);
            bcRt.sizeDelta = new Vector2(340f, 12f);
            Image bcImg = banCrest.AddComponent<Image>();
            bcImg.sprite = _diamondCrestSprite;
            bcImg.color = Color.white;
            bcImg.raycastTarget = false;

            CreateTextLabel(banGo.transform, "ChapterSub", boldFont, 19,
                new Vector2(0f, -114f), new Vector2(760f, 30f), TextAnchor.MiddleCenter, new Color(0.76f, 0.96f, 0.86f, 0.98f),
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f), pivot: new Vector2(0.5f, 1f)).text = "Làng Mộc Khê";

            _cinemaRoot.SetActive(false);

            // --- SHARED BLACK CURTAIN (starts OPAQUE on frame 0 so zero 1-frame flash!) ---
            GameObject curGo = new GameObject("BlackTransitionCurtain", typeof(RectTransform));
            curGo.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)curGo.transform);
            _blackCurtainImg = curGo.AddComponent<Image>();
            _blackCurtainImg.color = new Color(0.02f, 0.02f, 0.03f, 1f);
            _blackCurtainImg.raycastTarget = false;

            // --- SHARED TOP-RIGHT HOLD-TO-SKIP INDICATOR (always above curtain) ---
            GameObject skipGo = new GameObject("HoldSkipHint", typeof(RectTransform));
            skipGo.transform.SetParent(canvasGo.transform, false);
            RectTransform skrt = (RectTransform)skipGo.transform;
            skrt.anchorMin = new Vector2(1f, 1f);
            skrt.anchorMax = new Vector2(1f, 1f);
            skrt.pivot = new Vector2(1f, 1f);
            skrt.anchoredPosition = new Vector2(-36f, -18f);
            skrt.sizeDelta = new Vector2(210f, 36f);

            Text skt = CreateTextLabel(skipGo.transform, "SkipLabel", boldFont, 15,
                Vector2.zero, new Vector2(0f, 24f), TextAnchor.MiddleRight, new Color(0.86f, 0.80f, 0.68f, 0.94f),
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(1f, 1f), pivot: new Vector2(0.5f, 1f));
            skt.text = "[Giữ ESC] Bỏ qua";

            GameObject barBg = new GameObject("SkipBarBg", typeof(RectTransform));
            barBg.transform.SetParent(skipGo.transform, false);
            RectTransform bbrt = (RectTransform)barBg.transform;
            bbrt.anchorMin = new Vector2(0f, 0f);
            bbrt.anchorMax = new Vector2(1f, 0f);
            bbrt.pivot = new Vector2(0.5f, 0f);
            bbrt.anchoredPosition = new Vector2(0f, 2f);
            bbrt.sizeDelta = new Vector2(0f, 4f);
            barBg.AddComponent<Image>().color = new Color(0.28f, 0.24f, 0.20f, 0.72f);

            GameObject barFill = new GameObject("SkipBarFill", typeof(RectTransform));
            barFill.transform.SetParent(barBg.transform, false);
            Stretch((RectTransform)barFill.transform);
            _skipFillImg = barFill.AddComponent<Image>();
            _skipFillImg.sprite = _solidWhiteSprite;
            _skipFillImg.type = Image.Type.Filled;
            _skipFillImg.fillMethod = Image.FillMethod.Horizontal;
            _skipFillImg.fillAmount = 0f;
            _skipFillImg.color = new Color(0.98f, 0.84f, 0.42f, 1f);
            _skipFillImg.raycastTarget = false;
        }

        private static RawImage CreateIllustrationLayer(Transform parent, string name, out RectTransform rt)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1920f, 1080f);
            RawImage img = go.AddComponent<RawImage>();
            img.color = Color.clear;
            img.raycastTarget = false;
            return img;
        }

        private Mote[] BuildMoteArray(Transform parent, string prefix, int count, float minSize, float maxSize)
        {
            Mote[] arr = new Mote[count];
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject($"{prefix}_{i}", typeof(RectTransform));
                go.transform.SetParent(parent, false);
                RectTransform rt = (RectTransform)go.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                float sz = Mathf.Lerp(minSize, maxSize, (i % 5) / 4f);
                rt.sizeDelta = new Vector2(sz, sz);

                Image img = go.AddComponent<Image>();
                img.sprite = _moteDiamondSprite;
                img.raycastTarget = false;
                img.color = Color.clear;

                Vector2 pos = new Vector2(UnityEngine.Random.Range(-940f, 940f), UnityEngine.Random.Range(-480f, 480f));
                rt.anchoredPosition = pos;
                arr[i] = new Mote
                {
                    rt = rt,
                    img = img,
                    pos = pos,
                    vel = new Vector2(UnityEngine.Random.Range(-22f, 18f), UnityEngine.Random.Range(10f, 28f)),
                    phase = UnityEngine.Random.Range(0f, 6.28f),
                    baseAlpha = UnityEngine.Random.Range(0.42f, 0.78f),
                    useSecondary = (i % 2 == 1)
                };
            }
            return arr;
        }

        private void RecolorStorybookMotes(LoreSlide slide)
        {
            if (_storybookMotes == null) return;
            for (int i = 0; i < _storybookMotes.Length; i++)
            {
                Mote m = _storybookMotes[i];
                Color col = slide.splitLeftRightMotes
                    ? (m.pos.x < 0f ? slide.motePrimary : slide.moteSecondary)
                    : (m.useSecondary ? slide.moteSecondary : slide.motePrimary);
                col.a *= m.baseAlpha;
                m.img.color = col;
            }
        }

        private static void UpdateMoteArray(Mote[] motes, float dt, float globalAlpha, bool splitLeftRight, Color primary, Color secondary)
        {
            if (motes == null) return;
            for (int i = 0; i < motes.Length; i++)
            {
                Mote m = motes[i];
                m.pos += m.vel * dt;
                m.pos.x += Mathf.Sin(Time.unscaledTime * 1.3f + m.phase) * 14f * dt;
                if (m.pos.y > 530f) m.pos.y = -520f;
                if (m.pos.x < -980f) m.pos.x = 980f;
                if (m.pos.x > 980f) m.pos.x = -980f;
                m.rt.anchoredPosition = m.pos;

                float twinkle = 0.50f + 0.50f * Mathf.Sin(Time.unscaledTime * 2.5f + m.phase);
                Color c = splitLeftRight
                    ? (m.pos.x < 0f ? primary : secondary)
                    : (m.useSecondary ? secondary : primary);
                c.a *= m.baseAlpha * twinkle * globalAlpha;
                m.img.color = c;
                motes[i] = m;
            }
        }

        private void CreateCornerOrnament(Transform parent, bool flipX, bool flipY)
        {
            GameObject go = new GameObject($"CornerFiligree_{(flipX ? "R" : "L")}{(flipY ? "B" : "T")}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(flipX ? 1f : 0f, flipY ? 0f : 1f);
            rt.anchorMax = rt.anchorMin;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(flipX ? -24f : 24f, flipY ? 24f : -24f);
            rt.sizeDelta = new Vector2(44f, 44f);
            rt.localScale = new Vector3(flipX ? -1f : 1f, flipY ? -1f : 1f, 1f);
            Image img = go.AddComponent<Image>();
            img.sprite = _cornerFiligreeSprite;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        private static void CreateOutlineBorder(Transform parent, Color color, float thickness)
        {
            CreateEdgeStrip(parent, "Top",    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, thickness), color);
            CreateEdgeStrip(parent, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, thickness), color);
            CreateEdgeStrip(parent, "Left",   new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(thickness, 0f), color);
            CreateEdgeStrip(parent, "Right",  new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(thickness, 0f), color);
        }

        private static void CreateEdgeStrip(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private RectTransform CreateLetterboxBar(Transform parent, bool isTop, float height)
        {
            GameObject go = new GameObject(isTop ? "TopLetterbox" : "BottomLetterbox", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, isTop ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, isTop ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, isTop ? 1f : 0f);
            rt.anchoredPosition = new Vector2(0f, isTop ? height + 4f : -(height + 4f));
            rt.sizeDelta = new Vector2(0f, height);

            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.032f, 0.028f, 0.96f);
            bg.raycastTarget = false;

            CreateGoldEdgeLine(go.transform, isBottom: isTop);
            return rt;
        }

        private static void CreateGoldEdgeLine(Transform parent, bool isBottom)
        {
            GameObject line = new GameObject("GoldEdge", typeof(RectTransform));
            line.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)line.transform;
            rt.anchorMin = new Vector2(0f, isBottom ? 0f : 1f);
            rt.anchorMax = new Vector2(1f, isBottom ? 0f : 1f);
            rt.pivot = new Vector2(0.5f, isBottom ? 0f : 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 2f);
            Image img = line.AddComponent<Image>();
            img.color = new Color(0.84f, 0.68f, 0.34f, 0.72f);
            img.raycastTarget = false;
        }

        private void CreateBannerLine(Transform parent, float y, float width, Color color)
        {
            GameObject go = new GameObject("BannerLine", typeof(RectTransform));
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

        private static Text CreateTextLabel(
            Transform parent, string name, Font font, int fontSize, Vector2 pos, Vector2 size,
            TextAnchor align, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            CrispUiText t = go.AddComponent<CrispUiText>();
            t.font = font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.02f, 0.02f, 0.03f, 0.96f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        // =========================================================================
        // Crisp Procedural Medieval Pixel-Art & Atmosphere Sprites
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

        private Sprite CreateVerticalScrimSprite(int h, bool topOpaque)
        {
            Texture2D tex = new Texture2D(2, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] cols = new Color[2 * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1); // 0 = bottom, 1 = top
                float t = topOpaque ? ny : (1f - ny);
                float a = Mathf.Pow(SmoothStep(t), 1.35f);
                cols[y * 2] = new Color(1f, 1f, 1f, a);
                cols[y * 2 + 1] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite CreateRadialGlowSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half * 1.15f) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / (half * 1.25f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                    cols[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite CreateSunbeamWashSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1); // 1 = top
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1); // 0 = left
                    // Soft diagonal golden morning rays streaming from top-left toward bottom-right
                    float diag = nx * 0.65f + (1f - ny) * 0.75f;
                    float falloff = Mathf.Pow(Mathf.Clamp01(1f - diag * 0.92f), 1.6f);
                    float rayCoord = nx * 14f + ny * 9f;
                    float rays = 0.55f + 0.45f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(rayCoord)), 2f);
                    cols[y * size + x] = new Color(1f, 1f, 1f, falloff * rays);
                }
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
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
                    float a = Mathf.Clamp01((r - 0.54f) / 0.78f);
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
                    float a = 1f - SmoothStep(Mathf.Clamp01((nx - 0.62f) / 0.38f));
                    cols[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite CreatePixelCornerFiligreeSprite()
        {
            // 22x22 crisp top-left medieval gold corner bracket with corner rivet & leaf scroll
            const int s = 22;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] cols = new Color[s * s];
            Color clear = new Color(0, 0, 0, 0);
            Color dark = new Color(0.16f, 0.11f, 0.06f, 0.96f);
            Color bronze = new Color(0.58f, 0.43f, 0.20f, 1f);
            Color gold = new Color(0.95f, 0.80f, 0.42f, 1f);
            Color shine = new Color(1.00f, 0.95f, 0.72f, 1f);
            Color emerald = new Color(0.38f, 0.92f, 0.64f, 1f);

            for (int i = 0; i < cols.Length; i++) cols[i] = clear;

            void Put(int x, int yTop, Color c)
            {
                int y = s - 1 - yTop;
                if (x >= 0 && x < s && y >= 0 && y < s) cols[y * s + x] = c;
            }

            // L-shaped medieval beveled brass bracket arms
            for (int i = 0; i < 18; i++)
            {
                Put(i, 0, dark);   Put(0, i, dark);
                Put(i, 1, gold);   Put(1, i, gold);
                Put(i, 2, bronze); Put(2, i, bronze);
                if (i < 15) { Put(i, 3, dark); Put(3, i, dark); }
            }
            // Tapered golden arrow tips
            Put(18, 1, bronze); Put(19, 1, gold);
            Put(1, 18, bronze); Put(1, 19, gold);
            // Ornate diagonal corner flourish & emerald-gold corner stud
            for (int y = 2; y <= 8; y++)
            {
                for (int x = 2; x <= 8; x++)
                {
                    if (x + y <= 11) Put(x, y, bronze);
                    if (x + y == 11) Put(x, y, dark);
                }
            }
            Put(3, 3, shine); Put(4, 3, gold); Put(3, 4, gold);
            Put(4, 4, emerald); Put(5, 4, gold); Put(4, 5, gold);
            Put(5, 5, bronze);
            // Delicate inner curl scroll
            Put(9, 4, gold); Put(10, 5, gold); Put(9, 6, bronze);
            Put(4, 9, gold); Put(5, 10, gold); Put(6, 9, bronze);

            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 22f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite CreatePixelDiamondCrestSprite()
        {
            // 180x8 crisp pixel-art golden horizontal divider with emerald-gold center diamond (matches ui_medieval_menu_atlas!)
            const int w = 180;
            const int h = 8;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] cols = new Color[w * h];
            Color clear = new Color(0, 0, 0, 0);
            Color dark = new Color(0.14f, 0.10f, 0.06f, 0.92f);
            Color gold = new Color(0.95f, 0.80f, 0.42f, 0.96f);
            Color shine = new Color(1.00f, 0.96f, 0.74f, 1f);
            Color emDark = new Color(0.18f, 0.58f, 0.42f, 1f);
            Color emLit = new Color(0.48f, 0.98f, 0.76f, 1f);

            for (int i = 0; i < cols.Length; i++) cols[i] = clear;
            void Put(int x, int y, Color c)
            {
                if (x >= 0 && x < w && y >= 0 && y < h) cols[y * w + x] = c;
            }

            int cx = w / 2;
            int cy = h / 2;
            for (int x = 4; x < w - 4; x++)
            {
                int dx = Mathf.Abs(x - cx);
                if (dx <= 6) continue;
                float edgeFade = 1f - Mathf.Clamp01((dx - 54f) / 32f);
                Color g = gold; g.a *= edgeFade;
                Color d = dark; d.a *= edgeFade;
                Put(x, cy, g);
                if (dx < 58) Put(x, cy - 1, d);
                if (dx == 14 || dx == 36)
                {
                    Put(x, cy + 1, g);
                    Put(x, cy - 1, g);
                }
            }
            // Faceted emerald-gold center diamond jewel
            for (int dy = -3; dy <= 3; dy++)
            {
                int span = 3 - Mathf.Abs(dy);
                for (int dx = -span; dx <= span; dx++)
                {
                    Color c = (Mathf.Abs(dx) == span) ? gold : ((dy > 0 || dx < 0) ? emLit : emDark);
                    if (dx == 0 && dy == 1) c = shine;
                    Put(cx + dx, cy + dy, c);
                }
            }
            Put(cx - 4, cy, gold); Put(cx + 4, cy, gold);

            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite CreatePixelGemPipSprite()
        {
            const int s = 10;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] cols = new Color[s * s];
            int half = s / 2;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int dist = Mathf.Abs(x - half) + Mathf.Abs(y - half);
                    if (dist <= 4)
                    {
                        float shade = dist == 4 ? 0.65f : (x <= half && y >= half ? 1f : 0.85f);
                        cols[y * s + x] = new Color(shade, shade, shade, 1f);
                    }
                    else
                    {
                        cols[y * s + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 10f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite CreatePixelMoteSprite()
        {
            const int s = 8;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] cols = new Color[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.8f);
                    cols[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 8f);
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
