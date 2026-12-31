using System;
using System.Collections;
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
    /// Short, peaceful, readable UGUI Victory Cutscene for Map 2D ("Ấn Rễ Hồi Sinh &amp; Cộng Hưởng Nguyên Tố Mộc Linh"):
    /// - 100% UGUI + GameFontProvider (ZERO TextMeshPro, ZERO OnGUI).
    /// - New Input System ONLY (Space/E/Click advances lines, Hold ESC skips safely).
    /// - Calm smooth camera glides (NO jarring camera shake) &amp; NO numeric counters like "1/3" in the dialogue box.
    /// - Sequence:
    ///     1. Boss purified from Void madness -> serene parting dialogue.
    ///     2. Root Seal (Ấn Rễ) revives in emerald-gold burst; sunlight breaks through lush green canopy.
    ///     3. First Elemental Resonance flows from Heart Altar into Aren's Ancient Sword (+400 EXP &amp; +8 permanent ATK).
    ///     4. Silver-aqua Chapter 3 Portal ("Hồ Gương — Map 3A") &amp; Post-Boss Campfire awaken cleanly.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AncientTreeVictoryCutscene : MonoBehaviour
    {
        private static AncientTreeVictoryCutscene _instance;
        public static bool IsPlaying { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            IsPlaying = false;
        }

        public static AncientTreeVictoryCutscene EnsureExists()
        {
            if (_instance != null) return _instance;
            GameObject host = new GameObject("[AncientTreeVictoryCutscene]");
            _instance = host.AddComponent<AncientTreeVictoryCutscene>();
            DontDestroyOnLoad(host);
            return _instance;
        }

        private Canvas _canvas;
        private CanvasGroup _rootGroup;
        private RectTransform _topBarRt;
        private RectTransform _botBarRt;
        private GameObject _dialogueBoxGo;
        private Text _speakerText;
        private Text _bodyText;
        private Text _continueHintText;
        private GameObject _bannerGo;
        private CanvasGroup _bannerGroup;
        private Text _bannerTitleText;
        private Text _bannerSubText;
        private GameObject _skipHintGo;
        private Image _skipFillImg;

        private Coroutine _activeRoutine;
        private CameraFollow2D _camFollow;
        private AncientTreeGuardianBoss _boss;
        private AncientTreeArenaAtmosphere _atmosphere;
        private Action _onCompleted;
        private bool _rewardsCommitted;
        private float _escHoldTimer;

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
            SetUiVisible(false);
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
            ForceAbortAndRestore();
        }

        public void PlayVictorySequence(
            AncientTreeGuardianBoss boss,
            AncientTreeArenaAtmosphere atmosphere,
            Sprite burstSprite,
            Sprite orbSprite,
            Action onCompleted)
        {
            if (IsPlaying) return;
            _boss = boss;
            _atmosphere = atmosphere;
            _onCompleted = onCompleted;
            _rewardsCommitted = false;
            _escHoldTimer = 0f;
            _camFollow = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : FindFirstObjectByType<CameraFollow2D>();

            IsPlaying = true;
            Time.timeScale = 1f;
            SetUiVisible(true);
            _activeRoutine = StartCoroutine(RunSequenceRoutine(burstSprite, orbSprite));
        }

        private void Update()
        {
            if (!IsPlaying) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.isPressed)
            {
                _escHoldTimer += Time.unscaledDeltaTime;
                if (_skipFillImg != null) _skipFillImg.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_escHoldTimer / 0.65f), 1f);
                if (_escHoldTimer >= 0.65f)
                {
                    SkipAndCompleteImmediately();
                }
            }
            else
            {
                _escHoldTimer = Mathf.Max(0f, _escHoldTimer - Time.unscaledDeltaTime * 2.5f);
                if (_skipFillImg != null) _skipFillImg.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_escHoldTimer / 0.65f), 1f);
            }
        }

        private IEnumerator RunSequenceRoutine(Sprite burstSprite, Sprite orbSprite)
        {
            ArenPlayerController player = ArenPlayerController.Instance;
            Vector3 bossPos = _boss != null ? _boss.transform.position + new Vector3(0f, 1.35f, 0f) : Vector3.zero;
            Vector3 altarPos = _atmosphere != null ? _atmosphere.HeartAltarPosition + new Vector3(0f, 0.9f, 0f) : new Vector3(0f, 9.5f, 0f);
            Vector3 portalPos = _atmosphere != null ? _atmosphere.Chapter3PortalPosition : new Vector3(0f, 8.8f, 0f);

            // Fade in letterbox smoothly
            yield return AnimateLetterbox(show: true, 0.45f);

            // BEAT 1: Guardian purified from Void madness
            if (_camFollow != null) _camFollow.BeginCinematicOverride(bossPos, 0.84f, 3.2f);
            yield return WaitUnscaled(0.55f);

            if (_boss != null) _boss.SwitchToPurifiedVisual();
            AncientTreeBossVfx.SpawnPurifyBloom(bossPos, new Color(0.44f, 1.0f, 0.78f, 1f), new Color(1.0f, 0.96f, 0.74f, 1f), 1.30f);
            GameAudioManager.Instance?.PlayEnemyDeath("Boss_AncientTreeGuardian", isBoss: true);
            yield return WaitUnscaled(0.65f);

            yield return ShowDialogueLine(
                "Hộ Vệ Cổ Thụ",
                "Cơn đau điên cuồng từ Sương Rỗng... cuối cùng cũng tan biến. Cảm ơn ngươi, người kế thừa Thanh Kiếm Cổ.");

            yield return ShowDialogueLine(
                "Hộ Vệ Cổ Thụ",
                "Ấn Rễ đã được giải phóng. Hãy đón nhận nhịp đập đầu tiên của Rừng Thì Thầm — và bước tiếp về phía Hồ Gương...");

            // Boss peacefully dissolves into living light back into the World Tree
            if (_boss != null) _boss.BeginPeacefulDissolve();
            AncientTreeBossVfx.SpawnPurifyBloom(bossPos, new Color(0.72f, 1.0f, 0.68f, 1f), new Color(1.0f, 0.94f, 0.62f, 1f), 1.25f);
            yield return WaitUnscaled(0.55f);

            // BEAT 2 & 3: Root Seal (Ấn Rễ) revives in a sky-piercing Emerald-Gold Cathedral Beam + Botanical Mandala + Spirit Leaves!
            HideDialogueBox();
            if (_camFollow != null) _camFollow.UpdateCinematicOverride(altarPos, 0.82f, 2.8f);
            yield return WaitUnscaled(0.70f);

            Vector3 altarBase = _atmosphere != null ? _atmosphere.HeartAltarPosition : (altarPos - new Vector3(0f, 0.9f, 0f));
            AncientTreeBossVfx.SpawnRootSealAwakeningSpectacle(altarBase, 3.4f);
            if (_atmosphere != null) _atmosphere.TransitionToRestoredSunlight(2.5f);
            yield return WaitUnscaled(1.75f);

            yield return ShowDialogueLine(
                "Aren",
                "Ánh nắng... xuyên qua tán lá xanh tươi trở lại rồi! Ấn Rễ đang cộng hưởng với Thanh Kiếm Cổ!");

            // BEAT 4: First Elemental Resonance flows into Aren's Ancient Sword (+400 EXP & +8 ATK!)
            HideDialogueBox();
            Vector3 playerFocus = player != null ? player.transform.position + new Vector3(0f, 0.7f, 0f) : Vector3.zero;
            if (_camFollow != null) _camFollow.UpdateCinematicOverride(Vector3.Lerp(altarPos, playerFocus, 0.65f), 0.86f, 3.0f);

            AncientTreeBossVfx.SpawnResonanceStream(altarPos, player != null ? player.transform : null, 1.65f, orbSprite, burstSprite);
            yield return WaitUnscaled(1.55f);

            CommitRewardsOnce();
            yield return ShowResonanceBanner(
                "CỘNG HƯỞNG NGUYÊN TỐ MỘC LINH",
                "Thanh Kiếm Cổ thức tỉnh sức mạnh nguyên tố đầu tiên  ·  +8 Công vĩnh viễn  ·  +400 EXP",
                3.2f);

            // BEAT 5: Open Silver-Aqua Chapter 3 Portal (Hồ Gương) & Post-Boss Campfire
            if (_atmosphere != null) _atmosphere.RevealChapter3PortalAndCampfire();
            if (_camFollow != null) _camFollow.UpdateCinematicOverride(portalPos, 0.88f, 3.0f);
            AncientTreeBossVfx.SpawnPurifyBloom(portalPos, new Color(0.48f, 0.92f, 1.0f, 1f), new Color(0.92f, 0.98f, 1.0f, 1f), 1.40f);
            yield return WaitUnscaled(0.95f);

            yield return ShowDialogueLine(
                "Aren",
                "Cánh cổng về phía Hồ Gương đã mở. Chị Mira... em đang đến đây.");

            HideDialogueBox();
            if (_camFollow != null) _camFollow.EndCinematicOverride(3.8f);
            yield return AnimateLetterbox(show: false, 0.45f);

            FinishCleanly();
        }

        private void CommitRewardsOnce()
        {
            if (_rewardsCommitted) return;
            _rewardsCommitted = true;
            Chapter2QuestDriver.NotifyAncientTreeRestored();
            Chapter2WorldPurificationController.RefreshActiveScene();
            EscMenuHud.ShowToast("Ấn Rễ đã hồi sinh! Toàn bộ Rừng Thì Thầm (Chương 2) đã được thanh tẩy!", 4.5f);
        }

        private void SkipAndCompleteImmediately()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
            if (_boss != null) _boss.ForceFinishPurified();
            if (_atmosphere != null) _atmosphere.ApplyRestoredImmediate();
            CommitRewardsOnce();
            if (_camFollow != null) _camFollow.SnapEndCinematicOverride();
            FinishCleanly();
        }

        private void FinishCleanly()
        {
            _activeRoutine = null;
            IsPlaying = false;
            Time.timeScale = 1f;
            SetUiVisible(false);
            Action cb = _onCompleted;
            _onCompleted = null;
            cb?.Invoke();
        }

        public void ForceAbortAndRestore()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
            if (IsPlaying)
            {
                IsPlaying = false;
                Time.timeScale = 1f;
                if (_camFollow != null) _camFollow.SnapEndCinematicOverride();
            }
            SetUiVisible(false);
            _onCompleted = null;
        }

        private IEnumerator WaitUnscaled(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private bool ConsumeAdvancePressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                return true;
            Mouse m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame)
                return true;
            return false;
        }

        private IEnumerator ShowDialogueLine(string speaker, string fullText)
        {
            if (_dialogueBoxGo != null) _dialogueBoxGo.SetActive(true);
            if (_speakerText != null) _speakerText.text = speaker;
            if (_bodyText != null) _bodyText.text = string.Empty;
            if (_continueHintText != null) _continueHintText.gameObject.SetActive(false);

            int total = fullText.Length;
            float chars = 0f;
            yield return null; // Skip stale frame press

            while ((int)chars < total)
            {
                if (ConsumeAdvancePressed())
                {
                    chars = total;
                    break;
                }
                chars += Time.unscaledDeltaTime * 36f;
                if (_bodyText != null) _bodyText.text = fullText.Substring(0, Mathf.Min(total, (int)chars));
                yield return null;
            }

            if (_bodyText != null) _bodyText.text = fullText;
            if (_continueHintText != null) _continueHintText.gameObject.SetActive(true);

            // Wait comfortably so player can read at their own pace (or auto-advance after 5.8s)
            float wait = 0f;
            while (wait < 5.8f)
            {
                if (wait > 0.22f && ConsumeAdvancePressed()) break;
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private void HideDialogueBox()
        {
            if (_dialogueBoxGo != null) _dialogueBoxGo.SetActive(false);
        }

        private IEnumerator ShowResonanceBanner(string title, string subtitle, float holdSeconds)
        {
            if (_bannerGo == null || _bannerGroup == null) yield break;
            _bannerGo.SetActive(true);
            if (_bannerTitleText != null) _bannerTitleText.text = title;
            if (_bannerSubText != null) _bannerSubText.text = subtitle;

            float t = 0f;
            while (t < 0.40f)
            {
                t += Time.unscaledDeltaTime;
                _bannerGroup.alpha = Mathf.Clamp01(t / 0.40f);
                yield return null;
            }
            _bannerGroup.alpha = 1f;

            float hold = 0f;
            while (hold < holdSeconds)
            {
                if (hold > 0.8f && ConsumeAdvancePressed()) break;
                hold += Time.unscaledDeltaTime;
                yield return null;
            }

            t = 0f;
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                _bannerGroup.alpha = 1f - Mathf.Clamp01(t / 0.45f);
                yield return null;
            }
            _bannerGroup.alpha = 0f;
            _bannerGo.SetActive(false);
        }

        private IEnumerator AnimateLetterbox(bool show, float dur)
        {
            float targetH = show ? 76f : 0f;
            float startH = _topBarRt != null ? _topBarRt.sizeDelta.y : 0f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float f = Mathf.Clamp01(t / Mathf.Max(0.05f, dur));
                float h = Mathf.Lerp(startH, targetH, f * f * (3f - 2f * f));
                if (_topBarRt != null) _topBarRt.sizeDelta = new Vector2(0f, h);
                if (_botBarRt != null) _botBarRt.sizeDelta = new Vector2(0f, h);
                yield return null;
            }
            if (_topBarRt != null) _topBarRt.sizeDelta = new Vector2(0f, targetH);
            if (_botBarRt != null) _botBarRt.sizeDelta = new Vector2(0f, targetH);
        }

        private void SetUiVisible(bool visible)
        {
            if (_rootGroup != null)
            {
                _rootGroup.alpha = visible ? 1f : 0f;
                _rootGroup.blocksRaycasts = visible;
            }
            if (!visible)
            {
                if (_dialogueBoxGo != null) _dialogueBoxGo.SetActive(false);
                if (_bannerGo != null) _bannerGo.SetActive(false);
            }
            if (_skipHintGo != null) _skipHintGo.SetActive(visible);
        }

        private void BuildUi()
        {
            GameObject canvasGo = new GameObject("AncientTreeVictoryCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 145;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _rootGroup = canvasGo.AddComponent<CanvasGroup>();
            _rootGroup.alpha = 0f;
            _rootGroup.blocksRaycasts = false;

            Font font = GameFontProvider.UiBodyFont;
            Font boldFont = GameFontProvider.UiBoldFont;

            // Top & Bottom Cinematic Letterbox Bars
            _topBarRt = CreateBar(canvasGo.transform, "LetterboxTop", top: true);
            _botBarRt = CreateBar(canvasGo.transform, "LetterboxBot", top: false);

            // Bottom-right Hold-ESC Skip Pill (sits cleanly inside bottom letterbox, never overlaps Quest Tracker!)
            _skipHintGo = new GameObject("SkipPill");
            _skipHintGo.transform.SetParent(canvasGo.transform, false);
            RectTransform srt = _skipHintGo.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(1f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(1f, 0f);
            srt.anchoredPosition = new Vector2(-34f, 22f);
            srt.sizeDelta = new Vector2(215f, 34f);
            Image sbg = _skipHintGo.AddComponent<Image>();
            sbg.color = new Color(0.06f, 0.09f, 0.12f, 0.82f);

            GameObject fillGo = new GameObject("SkipFill");
            fillGo.transform.SetParent(_skipHintGo.transform, false);
            RectTransform frt = fillGo.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0f, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            _skipFillImg = fillGo.AddComponent<Image>();
            _skipFillImg.color = new Color(0.32f, 0.88f, 0.68f, 0.58f);

            Text skipTxt = CreateText(_skipHintGo.transform, "SkipLabel", "Giữ [ESC] để bỏ qua", font, 17, TextAnchor.MiddleCenter, new Color(0.92f, 0.96f, 0.92f, 0.92f));
            StretchFull(skipTxt.rectTransform, 6f, 2f);

            // Bottom Readable Dialogue Panel (zero 1/3 counters!)
            _dialogueBoxGo = new GameObject("CutsceneDialoguePanel");
            _dialogueBoxGo.transform.SetParent(canvasGo.transform, false);
            RectTransform drt = _dialogueBoxGo.AddComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.5f, 0f);
            drt.anchorMax = new Vector2(0.5f, 0f);
            drt.pivot = new Vector2(0.5f, 0f);
            drt.anchoredPosition = new Vector2(0f, 92f);
            drt.sizeDelta = new Vector2(1140f, 168f);

            Image border = _dialogueBoxGo.AddComponent<Image>();
            border.color = new Color(0.36f, 0.86f, 0.66f, 0.92f);

            GameObject inner = new GameObject("InnerBg");
            inner.transform.SetParent(_dialogueBoxGo.transform, false);
            Image innerImg = inner.AddComponent<Image>();
            innerImg.color = new Color(0.06f, 0.10f, 0.12f, 0.94f);
            StretchFull(inner.GetComponent<RectTransform>(), 3f, 3f);

            _speakerText = CreateText(inner.transform, "Speaker", "Hộ Vệ Cổ Thụ", boldFont, 26, TextAnchor.UpperLeft, new Color(0.54f, 0.98f, 0.80f, 1f));
            _speakerText.fontStyle = FontStyle.Bold;
            RectTransform spRt = _speakerText.rectTransform;
            spRt.anchorMin = new Vector2(0f, 1f);
            spRt.anchorMax = new Vector2(1f, 1f);
            spRt.pivot = new Vector2(0f, 1f);
            spRt.anchoredPosition = new Vector2(28f, -16f);
            spRt.sizeDelta = new Vector2(-56f, 36f);

            _bodyText = CreateText(inner.transform, "Body", string.Empty, font, 24, TextAnchor.UpperLeft, new Color(0.95f, 0.97f, 0.95f, 1f));
            _bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _bodyText.lineSpacing = 1.18f;
            RectTransform bRt = _bodyText.rectTransform;
            bRt.anchorMin = new Vector2(0f, 0f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.offsetMin = new Vector2(28f, 34f);
            bRt.offsetMax = new Vector2(-28f, -54f);

            _continueHintText = CreateText(inner.transform, "ContinueHint", "[Space / E / Click] Tiếp tục", font, 17, TextAnchor.LowerRight, new Color(0.82f, 0.90f, 0.80f, 0.82f));
            RectTransform cRt = _continueHintText.rectTransform;
            cRt.anchorMin = new Vector2(0f, 0f);
            cRt.anchorMax = new Vector2(1f, 0f);
            cRt.pivot = new Vector2(1f, 0f);
            cRt.anchoredPosition = new Vector2(-24f, 12f);
            cRt.sizeDelta = new Vector2(-48f, 26f);

            // Radiant Center Elemental Resonance Banner
            _bannerGo = new GameObject("ResonanceBanner");
            _bannerGo.transform.SetParent(canvasGo.transform, false);
            _bannerGroup = _bannerGo.AddComponent<CanvasGroup>();
            _bannerGroup.alpha = 0f;
            RectTransform brt = _bannerGo.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0.54f);
            brt.anchorMax = new Vector2(0.5f, 0.54f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(1180f, 152f);

            Image bBorder = _bannerGo.AddComponent<Image>();
            bBorder.color = new Color(0.92f, 0.80f, 0.42f, 0.95f);

            GameObject bInner = new GameObject("BannerInner");
            bInner.transform.SetParent(_bannerGo.transform, false);
            Image bInImg = bInner.AddComponent<Image>();
            bInImg.color = new Color(0.05f, 0.14f, 0.13f, 0.94f);
            StretchFull(bInner.GetComponent<RectTransform>(), 3f, 3f);

            _bannerTitleText = CreateText(bInner.transform, "BannerTitle", string.Empty, boldFont, 36, TextAnchor.MiddleCenter, new Color(0.98f, 0.92f, 0.64f, 1f));
            _bannerTitleText.fontStyle = FontStyle.Bold;
            RectTransform btRt = _bannerTitleText.rectTransform;
            btRt.anchorMin = new Vector2(0f, 0.46f);
            btRt.anchorMax = new Vector2(1f, 1f);
            btRt.offsetMin = new Vector2(20f, 0f);
            btRt.offsetMax = new Vector2(-20f, -10f);

            _bannerSubText = CreateText(bInner.transform, "BannerSub", string.Empty, font, 23, TextAnchor.MiddleCenter, new Color(0.68f, 0.98f, 0.86f, 1f));
            RectTransform bsRt = _bannerSubText.rectTransform;
            bsRt.anchorMin = new Vector2(0f, 0f);
            bsRt.anchorMax = new Vector2(1f, 0.50f);
            bsRt.offsetMin = new Vector2(20f, 10f);
            bsRt.offsetMax = new Vector2(-20f, 0f);

            _dialogueBoxGo.SetActive(false);
            _bannerGo.SetActive(false);
        }

        private static RectTransform CreateBar(Transform parent, string name, bool top)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = top ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
            rt.anchorMax = top ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
            rt.pivot = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = new Color(0.02f, 0.03f, 0.04f, 0.96f);
            return rt;
        }

        private static Text CreateText(Transform parent, string name, string txt, Font font, int size, TextAnchor align, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.text = txt;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        private static void StretchFull(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
