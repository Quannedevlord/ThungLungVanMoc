using System.Collections.Generic;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Pure UGUI + GameFontProvider + CrispUiText (2x FreeType supersampled) HUD for Map 1B Sword Glade:
    /// 1. Bottom-center interact prompt pill ("[E] Chạm vào Cổ Kiếm") — shown ONLY in NotStarted when in range.
    /// 2. Top-center Dodge Trial Seal Bar ("PHONG ẤN CỔ KIẾM", Wave 1/2/3 hints + mote flash).
    /// 3. Clean, high-contrast Diegetic Sword Pull Ritual Cue (top-center stage header + wide non-overlapping
    ///    bottom action strip + pulsing crimson Void Surge warning — zero squished/overlapping Vietnamese text!).
    /// 4. Post-Cutscene Mini-Cutscene #2 ("EruptionCutscene") cinema bars, 2.4s readable lore subtitle &amp;
    ///    clean top-right "[Space] Bỏ qua" hint (zero overlap with bottom subtitles!).
    /// 5. Compact Welcome Battle counter badge ("Thử Kiếm Cổ · Thanh tẩy Sương Rỗng (X/4)").
    /// 6. Local respawn fade veil.
    /// Zero TextMeshPro; zero ??/??= on UnityEngine.Object.
    /// </summary>
    public sealed class Map1BSwordGladeHud : MonoBehaviour
    {
        private Canvas _canvas;
        private Sprite _whiteSprite;
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();

        // 1. Interact Prompt Pill
        private GameObject _promptRoot;
        private Text _promptText;

        // 2. Dodge Trial Seal Progress Bar
        private GameObject _sealRoot;
        private Text _sealTitleText;
        private Text _sealWaveText;
        private Text _sealTimeText;
        private Image _sealFillImg;
        private Image _sealFlashImg;
        private float _sealFlashAlpha;

        // 3. Diegetic Sword Pull Ritual Cue (Top Badge + Wide Clean Bottom Prompt + Surge Alert)
        private GameObject _ritualTopRoot;
        private Text _ritualStageTitle;
        private Text _ritualProgressCounter;
        private Image[] _ritualStageDiamonds;

        private GameObject _ritualBottomRoot;
        private Text _ritualCueText;
        private Text _ritualFeedbackText;
        private float _ritualFeedbackTimer;

        private GameObject _surgeAlertRoot;
        private Image _surgeAlertBg;
        private Text _surgeAlertText;
        private bool _surgeAlertActive;

        // 4. Mini-Cutscene #2 ("EruptionCutscene") Cinema Bars & Lore Subtitle
        private GameObject _cinemaRoot;
        private RectTransform _cinemaTopBar;
        private RectTransform _cinemaBotBar;
        private GameObject _cinemaSubRoot;
        private Text _cinemaSubText;
        private GameObject _cinemaSkipRoot;

        // 5. Welcome Battle Counter Badge
        private GameObject _welcomeRoot;
        private Text _welcomeText;

        // 6. Local Retry Fade Veil
        private Image _fadeOverlayImg;

        private bool _built;

        private void Awake()
        {
            BuildUiIfNeeded();
            HideAllPanelsImmediate();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _ownedSprites.Count; i++)
            {
                if (_ownedSprites[i] != null) Destroy(_ownedSprites[i]);
            }
            for (int i = 0; i < _ownedTextures.Count; i++)
            {
                if (_ownedTextures[i] != null) Destroy(_ownedTextures[i]);
            }
            _ownedSprites.Clear();
            _ownedTextures.Clear();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_sealFlashAlpha > 0.001f && _sealFlashImg != null)
            {
                _sealFlashAlpha = Mathf.MoveTowards(_sealFlashAlpha, 0f, dt * 2.8f);
                _sealFlashImg.color = new Color(0.55f, 0.98f, 1.0f, _sealFlashAlpha);
            }

            if (_ritualFeedbackTimer > 0f)
            {
                _ritualFeedbackTimer -= dt;
                if (_ritualFeedbackTimer <= 0f && _ritualFeedbackText != null)
                {
                    _ritualFeedbackText.text = string.Empty;
                }
            }

            if (_surgeAlertActive && _surgeAlertBg != null)
            {
                float pulse = 0.68f + 0.32f * Mathf.Sin(Time.unscaledTime * 24f);
                _surgeAlertBg.color = new Color(0.64f * pulse, 0.05f, 0.14f, 0.96f);
            }
        }

        public void HideAllPanelsImmediate()
        {
            BuildUiIfNeeded();
            if (_promptRoot != null) _promptRoot.SetActive(false);
            if (_sealRoot != null) _sealRoot.SetActive(false);
            if (_ritualTopRoot != null) _ritualTopRoot.SetActive(false);
            if (_ritualBottomRoot != null) _ritualBottomRoot.SetActive(false);
            if (_surgeAlertRoot != null) _surgeAlertRoot.SetActive(false);
            if (_cinemaRoot != null) _cinemaRoot.SetActive(false);
            if (_welcomeRoot != null) _welcomeRoot.SetActive(false);
            _surgeAlertActive = false;
        }

        public void SetInteractPrompt(bool visible, string text = "[E] Chạm vào Cổ Kiếm")
        {
            BuildUiIfNeeded();
            if (_promptRoot != null && _promptRoot.activeSelf != visible)
                _promptRoot.SetActive(visible);
            if (visible && _promptText != null && _promptText.text != text)
                _promptText.text = text;
        }

        // --- Dodge Trial Seal Bar ---

        public void SetSealBarVisible(bool visible)
        {
            BuildUiIfNeeded();
            if (_sealRoot != null && _sealRoot.activeSelf != visible)
                _sealRoot.SetActive(visible);
        }

        public void UpdateSealBar(float remainingFraction01, float remainingSeconds, int waveIndex)
        {
            BuildUiIfNeeded();
            if (_sealRoot != null && !_sealRoot.activeSelf) _sealRoot.SetActive(true);
            float f = Mathf.Clamp01(remainingFraction01);

            if (_sealFillImg != null)
            {
                _sealFillImg.fillAmount = f;
                _sealFillImg.color = Color.Lerp(
                    Map1BTelegraphVfx.CeladonJade,
                    Map1BTelegraphVfx.VoidAmethyst,
                    f);
            }

            if (_sealTimeText != null)
            {
                _sealTimeText.text = $"{Mathf.CeilToInt(Mathf.Max(0f, remainingSeconds))}s";
            }

            if (_sealWaveText != null)
            {
                string waveLabel = waveIndex <= 1
                    ? "Đợt 1/3 · Nứt Nẻ Hư Không — Né vùng đỏ, chạm Sao Sáng để phá ấn!"
                    : (waveIndex == 2
                        ? "Đợt 2/3 · Sóng Sương & Gai Rễ — Lộn Space xuyên qua vòng sóng!"
                        : "Đợt 3/3 · Bão Gió Hư Không — Trụ vững đến khi Phong Ấn vỡ!");
                if (_sealWaveText.text != waveLabel) _sealWaveText.text = waveLabel;
            }
        }

        public void FlashSealBarMoteGain()
        {
            _sealFlashAlpha = 0.90f;
        }

        // --- Diegetic 3-Stage Sword Pull Ritual Cue ---

        public void SetRitualHudVisible(bool visible)
        {
            BuildUiIfNeeded();
            if (_ritualTopRoot != null && _ritualTopRoot.activeSelf != visible)
                _ritualTopRoot.SetActive(visible);
            if (_ritualBottomRoot != null && _ritualBottomRoot.activeSelf != visible)
                _ritualBottomRoot.SetActive(visible);
            if (!visible)
            {
                SetVoidSurgeAlert(false);
                if (_ritualFeedbackText != null) _ritualFeedbackText.text = string.Empty;
            }
        }

        public void UpdateRitualHud(int stageIndex0To2, string stageTitle, string progressCounter, string actionCue)
        {
            BuildUiIfNeeded();
            if (_ritualTopRoot != null && !_ritualTopRoot.activeSelf) _ritualTopRoot.SetActive(true);
            if (_ritualBottomRoot != null && !_ritualBottomRoot.activeSelf) _ritualBottomRoot.SetActive(true);

            if (_ritualStageTitle != null && _ritualStageTitle.text != stageTitle)
                _ritualStageTitle.text = stageTitle;
            if (_ritualProgressCounter != null && _ritualProgressCounter.text != progressCounter)
                _ritualProgressCounter.text = progressCounter;
            if (_ritualCueText != null && _ritualCueText.text != actionCue)
                _ritualCueText.text = actionCue;

            if (_ritualStageDiamonds != null)
            {
                for (int i = 0; i < _ritualStageDiamonds.Length; i++)
                {
                    if (_ritualStageDiamonds[i] == null) continue;
                    if (i < stageIndex0To2)
                        _ritualStageDiamonds[i].color = new Color(1.0f, 0.88f, 0.44f, 1f);
                    else if (i == stageIndex0To2)
                        _ritualStageDiamonds[i].color = new Color(0.36f, 0.98f, 0.92f, 1f);
                    else
                        _ritualStageDiamonds[i].color = new Color(0.28f, 0.25f, 0.34f, 0.90f);
                }
            }
        }

        public void ShowRitualFeedback(string msg, bool positive)
        {
            BuildUiIfNeeded();
            if (_ritualFeedbackText == null) return;
            _ritualFeedbackText.text = msg;
            _ritualFeedbackText.color = positive
                ? new Color(0.56f, 1.0f, 0.84f, 1f)
                : new Color(1.0f, 0.48f, 0.48f, 1f);
            _ritualFeedbackTimer = 1.15f;
        }

        public void SetVoidSurgeAlert(bool active, string warningText = "CẢNH BÁO: THẢ NGAY — Sương Rỗng đang phản xung!")
        {
            BuildUiIfNeeded();
            _surgeAlertActive = active;
            if (_surgeAlertRoot != null && _surgeAlertRoot.activeSelf != active)
                _surgeAlertRoot.SetActive(active);
            if (active && _surgeAlertText != null && _surgeAlertText.text != warningText)
                _surgeAlertText.text = warningText;
        }

        // --- Mini-Cutscene #2 ("EruptionCutscene") Cinema Chrome ---

        public void SetEruptionCinema(bool visible, float letterboxProgress01, string subtitleText, bool showSkipHint)
        {
            BuildUiIfNeeded();
            if (_cinemaRoot != null && _cinemaRoot.activeSelf != visible)
                _cinemaRoot.SetActive(visible);
            if (!visible) return;

            float barH = Mathf.Lerp(0f, 82f, Mathf.Clamp01(letterboxProgress01));
            if (_cinemaTopBar != null) _cinemaTopBar.sizeDelta = new Vector2(0f, barH);
            if (_cinemaBotBar != null) _cinemaBotBar.sizeDelta = new Vector2(0f, barH);

            bool hasSub = !string.IsNullOrEmpty(subtitleText);
            if (_cinemaSubRoot != null && _cinemaSubRoot.activeSelf != hasSub)
                _cinemaSubRoot.SetActive(hasSub);
            if (hasSub && _cinemaSubText != null && _cinemaSubText.text != subtitleText)
                _cinemaSubText.text = subtitleText;

            if (_cinemaSkipRoot != null && _cinemaSkipRoot.activeSelf != showSkipHint)
                _cinemaSkipRoot.SetActive(showSkipHint);
        }

        // --- Welcome Battle Counter ---

        public void SetWelcomeBattleBadge(bool visible, int defeated, int total)
        {
            BuildUiIfNeeded();
            if (_welcomeRoot != null && _welcomeRoot.activeSelf != visible)
                _welcomeRoot.SetActive(visible);
            if (visible && _welcomeText != null)
            {
                _welcomeText.text = $"Thử Kiếm Cổ  ·  Thanh tẩy Sương Rỗng ({defeated}/{total})";
            }
        }

        // --- Local Retry Fade ---

        public void SetFadeAlpha(float alpha)
        {
            BuildUiIfNeeded();
            if (_fadeOverlayImg != null)
            {
                float a = Mathf.Clamp01(alpha);
                _fadeOverlayImg.color = new Color(0.05f, 0.03f, 0.09f, a);
                _fadeOverlayImg.raycastTarget = a > 0.05f;
            }
        }

        // =========================================================================
        // UGUI Construction (100% GameFontProvider + CrispUiText, ZERO TextMeshPro)
        // =========================================================================

        private void BuildUiIfNeeded()
        {
            if (_built) return;
            _built = true;

            _whiteSprite = CreateWhiteSprite();
            Font boldFont = GameFontProvider.UiBoldFont;
            Font bodyFont = GameFontProvider.UiBodyFont;

            GameObject canvasGo = new GameObject("Map1B_SwordGlade_HUD_Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 85;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // --- 1. Bottom-Center Interact Prompt Pill ---
            _promptRoot = CreatePanel(canvasGo.transform, "InteractPromptPill",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 52f), new Vector2(340f, 48f),
                new Color(0.08f, 0.06f, 0.05f, 0.92f), new Color(0.88f, 0.74f, 0.42f, 0.94f));
            _promptText = CreateCrispText(_promptRoot.transform, "PromptText", boldFont, 22,
                new Color(1.0f, 0.95f, 0.78f, 1f), TextAnchor.MiddleCenter, "[E] Chạm vào Cổ Kiếm", allowWrap: false);
            Stretch(_promptText.rectTransform, 12f);

            // --- 2. Top-Center Dodge Trial Seal Bar ---
            _sealRoot = CreatePanel(canvasGo.transform, "SealProgressPanel",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -20f), new Vector2(760f, 92f),
                new Color(0.07f, 0.05f, 0.11f, 0.92f), new Color(0.78f, 0.54f, 0.96f, 0.90f));

            _sealTitleText = CreateCrispText(_sealRoot.transform, "SealTitle", boldFont, 23,
                new Color(0.99f, 0.91f, 0.72f, 1f), TextAnchor.MiddleLeft, "PHONG ẤN CỔ KIẾM", allowWrap: false);
            SetRect(_sealTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(0.74f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -8f), new Vector2(0f, 30f));

            _sealTimeText = CreateCrispText(_sealRoot.transform, "SealTimer", boldFont, 23,
                new Color(0.58f, 0.98f, 1.0f, 1f), TextAnchor.MiddleRight, "34s", allowWrap: false);
            SetRect(_sealTimeText.rectTransform, new Vector2(0.74f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -8f), new Vector2(0f, 30f));

            GameObject barBg = new GameObject("SealBarBg", typeof(RectTransform));
            barBg.transform.SetParent(_sealRoot.transform, false);
            RectTransform bbrt = (RectTransform)barBg.transform;
            bbrt.anchorMin = new Vector2(0f, 1f);
            bbrt.anchorMax = new Vector2(1f, 1f);
            bbrt.pivot = new Vector2(0.5f, 1f);
            bbrt.anchoredPosition = new Vector2(0f, -40f);
            bbrt.sizeDelta = new Vector2(-40f, 18f);
            Image bgImg = barBg.AddComponent<Image>();
            bgImg.sprite = _whiteSprite;
            bgImg.color = new Color(0.14f, 0.10f, 0.20f, 0.98f);
            bgImg.raycastTarget = false;

            GameObject barFill = new GameObject("SealBarFill", typeof(RectTransform));
            barFill.transform.SetParent(barBg.transform, false);
            Stretch((RectTransform)barFill.transform, 2f);
            _sealFillImg = barFill.AddComponent<Image>();
            _sealFillImg.sprite = _whiteSprite;
            _sealFillImg.type = Image.Type.Filled;
            _sealFillImg.fillMethod = Image.FillMethod.Horizontal;
            _sealFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            _sealFillImg.fillAmount = 1f;
            _sealFillImg.color = new Color(0.78f, 0.22f, 0.92f, 1f);
            _sealFillImg.raycastTarget = false;

            GameObject barFlash = new GameObject("SealBarFlash", typeof(RectTransform));
            barFlash.transform.SetParent(barBg.transform, false);
            Stretch((RectTransform)barFlash.transform);
            _sealFlashImg = barFlash.AddComponent<Image>();
            _sealFlashImg.sprite = _whiteSprite;
            _sealFlashImg.color = Color.clear;
            _sealFlashImg.raycastTarget = false;

            _sealWaveText = CreateCrispText(_sealRoot.transform, "SealWaveHint", bodyFont, 17,
                new Color(0.92f, 0.94f, 0.98f, 0.98f), TextAnchor.MiddleCenter, "Đợt 1/3", allowWrap: false);
            SetRect(_sealWaveText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(-24f, 24f));

            // --- 3A. Diegetic Sword Pull Ritual: Clean Top-Center Stage Header ---
            _ritualTopRoot = CreatePanel(canvasGo.transform, "RitualStageHeader",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -22f), new Vector2(640f, 70f),
                new Color(0.07f, 0.05f, 0.10f, 0.92f), new Color(0.94f, 0.80f, 0.44f, 0.94f));

            _ritualStageTitle = CreateCrispText(_ritualTopRoot.transform, "StageTitle", boldFont, 23,
                new Color(1.0f, 0.92f, 0.56f, 1f), TextAnchor.MiddleLeft, "NẤC 1/3 · PHÁ 4 XÍCH SƯƠNG", allowWrap: false);
            SetRect(_ritualStageTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0.72f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -8f), new Vector2(0f, 30f));

            _ritualProgressCounter = CreateCrispText(_ritualTopRoot.transform, "ProgressCounter", boldFont, 21,
                new Color(0.50f, 0.98f, 0.94f, 1f), TextAnchor.MiddleRight, "Xích: 0/4", allowWrap: false);
            SetRect(_ritualProgressCounter.rectTransform, new Vector2(0.70f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -8f), new Vector2(0f, 30f));

            _ritualStageDiamonds = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject dGo = new GameObject($"RitualDiamond_{i}", typeof(RectTransform));
                dGo.transform.SetParent(_ritualTopRoot.transform, false);
                RectTransform drt = (RectTransform)dGo.transform;
                drt.anchorMin = new Vector2(0.5f, 0f);
                drt.anchorMax = new Vector2(0.5f, 0f);
                drt.pivot = new Vector2(0.5f, 0.5f);
                drt.anchoredPosition = new Vector2(-36f + i * 36f, 16f);
                drt.sizeDelta = new Vector2(15f, 15f);
                drt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Image dImg = dGo.AddComponent<Image>();
                dImg.sprite = _whiteSprite;
                dImg.color = new Color(0.30f, 0.28f, 0.36f, 0.92f);
                dImg.raycastTarget = false;
                _ritualStageDiamonds[i] = dImg;
            }

            // --- 3B. Diegetic Sword Pull Ritual: Wide Non-Overlapping Bottom Action Strip ---
            _ritualBottomRoot = CreatePanel(canvasGo.transform, "RitualBottomCue",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 30f), new Vector2(920f, 86f),
                new Color(0.06f, 0.05f, 0.09f, 0.94f), new Color(0.92f, 0.78f, 0.44f, 0.92f));

            _ritualCueText = CreateCrispText(_ritualBottomRoot.transform, "CueText", boldFont, 21,
                new Color(0.99f, 0.96f, 0.88f, 1f), TextAnchor.MiddleCenter,
                "Nhấn Space, E hoặc Chuột trái đúng lúc vòng khớp khít vòng sáng!", allowWrap: false);
            SetRect(_ritualCueText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f), new Vector2(-32f, 34f));

            _ritualFeedbackText = CreateCrispText(_ritualBottomRoot.transform, "FeedbackText", boldFont, 18,
                new Color(0.56f, 1.0f, 0.84f, 1f), TextAnchor.MiddleCenter, string.Empty, allowWrap: false);
            SetRect(_ritualFeedbackText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 10f), new Vector2(-32f, 28f));

            // --- 3C. High-Contrast Pulsing Crimson Void Surge Warning Pill (Nấc 2/3) ---
            _surgeAlertRoot = CreatePanel(canvasGo.transform, "VoidSurgeAlert",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 128f), new Vector2(660f, 50f),
                new Color(0.62f, 0.05f, 0.14f, 0.96f), new Color(1.0f, 0.42f, 0.46f, 1.0f));
            _surgeAlertBg = _surgeAlertRoot.GetComponent<Image>();
            _surgeAlertText = CreateCrispText(_surgeAlertRoot.transform, "SurgeAlertText", boldFont, 22,
                new Color(1.0f, 0.94f, 0.82f, 1f), TextAnchor.MiddleCenter,
                "CẢNH BÁO: THẢ NGAY — Sương Rỗng đang phản xung!", allowWrap: false);
            Stretch(_surgeAlertText.rectTransform, 14f);

            // --- 4. Mini-Cutscene #2 ("EruptionCutscene") Letterbox, Lore Subtitle & Top-Right Skip ---
            _cinemaRoot = new GameObject("EruptionCinemaRoot", typeof(RectTransform));
            _cinemaRoot.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)_cinemaRoot.transform);

            GameObject topBarGo = new GameObject("CinemaTopBar", typeof(RectTransform));
            topBarGo.transform.SetParent(_cinemaRoot.transform, false);
            _cinemaTopBar = (RectTransform)topBarGo.transform;
            _cinemaTopBar.anchorMin = new Vector2(0f, 1f);
            _cinemaTopBar.anchorMax = new Vector2(1f, 1f);
            _cinemaTopBar.pivot = new Vector2(0.5f, 1f);
            _cinemaTopBar.anchoredPosition = Vector2.zero;
            _cinemaTopBar.sizeDelta = new Vector2(0f, 82f);
            Image topBarImg = topBarGo.AddComponent<Image>();
            topBarImg.sprite = _whiteSprite;
            topBarImg.color = new Color(0.03f, 0.02f, 0.05f, 0.96f);
            topBarImg.raycastTarget = false;

            GameObject botBarGo = new GameObject("CinemaBotBar", typeof(RectTransform));
            botBarGo.transform.SetParent(_cinemaRoot.transform, false);
            _cinemaBotBar = (RectTransform)botBarGo.transform;
            _cinemaBotBar.anchorMin = new Vector2(0f, 0f);
            _cinemaBotBar.anchorMax = new Vector2(1f, 0f);
            _cinemaBotBar.pivot = new Vector2(0.5f, 0f);
            _cinemaBotBar.anchoredPosition = Vector2.zero;
            _cinemaBotBar.sizeDelta = new Vector2(0f, 82f);
            Image botBarImg = botBarGo.AddComponent<Image>();
            botBarImg.sprite = _whiteSprite;
            botBarImg.color = new Color(0.03f, 0.02f, 0.05f, 0.96f);
            botBarImg.raycastTarget = false;

            // Lore subtitle cleanly centered inside/above bottom letterbox — zero collision with top-right skip!
            _cinemaSubRoot = CreatePanel(_cinemaRoot.transform, "CinemaLoreSubtitle",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 96f), new Vector2(1140f, 70f),
                new Color(0.07f, 0.05f, 0.11f, 0.94f), new Color(0.86f, 0.70f, 0.98f, 0.88f));
            _cinemaSubText = CreateCrispText(_cinemaSubRoot.transform, "SubText", boldFont, 23,
                new Color(0.99f, 0.96f, 0.90f, 1f), TextAnchor.MiddleCenter, string.Empty, allowWrap: true);
            Stretch(_cinemaSubText.rectTransform, 16f);

            // Bottom-right Skip pill cleanly anchored inside the bottom letterbox bar (ZERO overlap with top-right clock OR center subtitle!)
            _cinemaSkipRoot = CreatePanel(_cinemaRoot.transform, "CinemaSkipHint",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-28f, 22f), new Vector2(196f, 38f),
                new Color(0.10f, 0.08f, 0.14f, 0.90f), new Color(0.84f, 0.74f, 0.52f, 0.84f));
            Text skipTxt = CreateCrispText(_cinemaSkipRoot.transform, "SkipText", bodyFont, 17,
                new Color(0.96f, 0.94f, 0.86f, 0.96f), TextAnchor.MiddleCenter, "Space · Bỏ qua", allowWrap: false);
            Stretch(skipTxt.rectTransform, 8f);

            // --- 5. Welcome Battle Compact Counter Badge (Top-Center) ---
            _welcomeRoot = CreatePanel(canvasGo.transform, "WelcomeBattleBadge",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -22f), new Vector2(520f, 48f),
                new Color(0.07f, 0.07f, 0.11f, 0.92f), new Color(0.42f, 0.94f, 0.84f, 0.92f));
            _welcomeText = CreateCrispText(_welcomeRoot.transform, "WelcomeText", boldFont, 20,
                new Color(0.94f, 0.99f, 0.96f, 1f), TextAnchor.MiddleCenter,
                "Thử Kiếm Cổ  ·  Thanh tẩy Sương Rỗng (0/4)", allowWrap: false);
            Stretch(_welcomeText.rectTransform, 12f);

            // --- 6. Local Retry Fade Overlay ---
            GameObject fadeGo = new GameObject("LocalRetryFadeVeil", typeof(RectTransform));
            fadeGo.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)fadeGo.transform);
            _fadeOverlayImg = fadeGo.AddComponent<Image>();
            _fadeOverlayImg.sprite = _whiteSprite;
            _fadeOverlayImg.color = Color.clear;
            _fadeOverlayImg.raycastTarget = false;
        }

        private GameObject CreatePanel(
            Transform parent, string objName,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size,
            Color fillColor, Color borderColor)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = fillColor;
            img.raycastTarget = false;

            Outline border = go.AddComponent<Outline>();
            border.effectColor = borderColor;
            border.effectDistance = new Vector2(2f, -2f);
            return go;
        }

        private Text CreateCrispText(
            Transform parent, string objName, Font font, int fontSize,
            Color color, TextAnchor align, string initial, bool allowWrap)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            CrispUiText txt = go.AddComponent<CrispUiText>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Normal;
            txt.lineSpacing = 1.15f;
            txt.color = color;
            txt.alignment = align;
            txt.text = initial;
            txt.horizontalOverflow = allowWrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.02f, 0.01f, 0.03f, 0.94f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return txt;
        }

        private static void SetRect(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        private Sprite CreateWhiteSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.filterMode = FilterMode.Point;
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            _ownedTextures.Add(tex);
            _ownedSprites.Add(sp);
            return sp;
        }
    }
}
