using System;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Pure UGUI + GameFontProvider + CrispUiText HUD for Map 1C (Temple Gate):
    /// 1. Aged-parchment Mira's Diary Modal (Trang Nhật Ký #1) with wax seal accent corner.
    /// 2. Cinema letterbox bars, speaker subtitle, and top-right "[Space] Bỏ qua" hint during cutscenes.
    /// 3. Gate Unlock banner when 4/4 Seal Crystals break.
    /// 4. Subtle seal progress badge &amp; floating ward feedback pill.
    /// ZERO TextMeshPro; ZERO ??/??= on UnityEngine.Object.
    /// </summary>
    public sealed class Map1CTempleGateHud : MonoBehaviour
    {
        private Canvas _canvas;
        private Sprite _whiteSprite;
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();

        // 1. Aged-Parchment Diary Modal
        private GameObject _diaryRoot;
        private Image _waxSealImg;
        private bool _diaryOpen;

        // 2. Cutscene Letterbox + Subtitle + Skip Hint
        private GameObject _cinemaRoot;
        private RectTransform _topBar;
        private RectTransform _botBar;
        private GameObject _subRoot;
        private Text _subText;
        private GameObject _skipRoot;

        // 3. Gate Unlock Banner
        private GameObject _bannerRoot;
        private Text _bannerText;
        private float _bannerTimer;

        // 4. Compact Seal Progress Counter Badge (top-center during quest)
        private GameObject _sealBadgeRoot;
        private CanvasGroup _sealBadgeGroup;
        private Text _sealBadgeText;

        // 5. Pre-Boss Low-HP Confirmation Modal (HP < 85%)
        private Canvas _lowHpCanvas;
        private GameObject _lowHpModalRoot;
        private GameObject _lowHpEnterBtnGo;
        private GameObject _lowHpPrepareBtnGo;
        private Text _lowHpBodyText;
        private Action _lowHpConfirmCallback;
        private Action _lowHpCancelCallback;
        private bool _lowHpOpen;
        private float _lowHpOpenedAtUnscaled;
        private float _lowHpClosedAtUnscaled = -10f;
        private EventSystem _lowHpModifiedEventSystem;
        private bool _prevSendNavigationEvents = true;

        private bool _built;

        public bool IsDiaryOpen => _diaryOpen;
        public bool IsLowHpModalOpen => _lowHpOpen;
        public bool RecentlyClosedLowHpModal => (Time.unscaledTime - _lowHpClosedAtUnscaled) < 0.25f;

        private void Awake()
        {
            BuildIfNeeded();
            HideAll();
        }

        private void OnDisable()
        {
            if (_lowHpOpen)
            {
                Time.timeScale = 1f;
                ArenPlayerController p = ArenPlayerController.Instance;
                if (p != null) p.ExternalMovementAndRollLocked = false;
                HideLowHpConfirm(markRecentlyClosed: false);
            }
        }

        private void OnDestroy()
        {
            if (_lowHpModifiedEventSystem != null)
            {
                _lowHpModifiedEventSystem.sendNavigationEvents = _prevSendNavigationEvents;
                _lowHpModifiedEventSystem = null;
            }
            if (_lowHpOpen)
            {
                Time.timeScale = 1f;
                ArenPlayerController p = ArenPlayerController.Instance;
                if (p != null) p.ExternalMovementAndRollLocked = false;
                _lowHpOpen = false;
            }
            for (int i = 0; i < _ownedSprites.Count; i++)
                if (_ownedSprites[i] != null) Destroy(_ownedSprites[i]);
            for (int i = 0; i < _ownedTextures.Count; i++)
                if (_ownedTextures[i] != null) Destroy(_ownedTextures[i]);
            _ownedSprites.Clear();
            _ownedTextures.Clear();
        }

        private void Update()
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= Time.unscaledDeltaTime;
                if (_sealBadgeGroup != null)
                    _sealBadgeGroup.alpha = _bannerTimer > 0f ? 0.22f : 1.0f;
                if (_bannerTimer <= 0f && _bannerRoot != null)
                    _bannerRoot.SetActive(false);
            }
            else if (_sealBadgeGroup != null && _sealBadgeGroup.alpha < 0.99f)
            {
                _sealBadgeGroup.alpha = Mathf.MoveTowards(_sealBadgeGroup.alpha, 1.0f, Time.unscaledDeltaTime * 3.0f);
            }

            if (_lowHpOpen && (Time.unscaledTime - _lowHpOpenedAtUnscaled) >= 0.25f)
            {
                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.escapeKey.wasPressedThisFrame)
                    {
                        InvokeLowHpCancel();
                    }
                    else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                    {
                        InvokeLowHpConfirm();
                    }
                }
            }
        }

        public void HideAll()
        {
            BuildIfNeeded();
            _diaryOpen = false;
            _lowHpOpen = false;
            if (_diaryRoot != null) _diaryRoot.SetActive(false);
            if (_cinemaRoot != null) _cinemaRoot.SetActive(false);
            if (_bannerRoot != null) _bannerRoot.SetActive(false);
            if (_sealBadgeRoot != null) _sealBadgeRoot.SetActive(false);
            if (_lowHpModalRoot != null) _lowHpModalRoot.SetActive(false);
            if (_lowHpCanvas != null) _lowHpCanvas.gameObject.SetActive(false);
        }

        public void SetWaxSealSprite(Sprite waxSeal)
        {
            BuildIfNeeded();
            if (_waxSealImg != null && waxSeal != null)
            {
                _waxSealImg.sprite = waxSeal;
                _waxSealImg.color = Color.white;
                _waxSealImg.gameObject.SetActive(true);
            }
        }

        public void SetDiaryVisible(bool visible)
        {
            BuildIfNeeded();
            _diaryOpen = visible;
            if (_diaryRoot != null && _diaryRoot.activeSelf != visible)
                _diaryRoot.SetActive(visible);
        }

        public void SetCinema(bool visible, float barProgress01, string subtitle, bool showSkipHint)
        {
            BuildIfNeeded();
            if (_cinemaRoot != null && _cinemaRoot.activeSelf != visible)
                _cinemaRoot.SetActive(visible);
            if (!visible) return;

            float barH = Mathf.Lerp(0f, 92f, Mathf.Clamp01(barProgress01));
            if (_topBar != null) _topBar.sizeDelta = new Vector2(0f, barH);
            if (_botBar != null) _botBar.sizeDelta = new Vector2(0f, barH);

            bool hasSub = !string.IsNullOrEmpty(subtitle);
            if (_subRoot != null && _subRoot.activeSelf != hasSub)
                _subRoot.SetActive(hasSub);
            if (hasSub && _subText != null && _subText.text != subtitle)
                _subText.text = subtitle;

            if (_skipRoot != null && _skipRoot.activeSelf != showSkipHint)
                _skipRoot.SetActive(showSkipHint);
        }

        public void ShowGateUnlockBanner(string message, float durationSeconds = 5.2f)
        {
            BuildIfNeeded();
            if (_bannerRoot == null || _bannerText == null) return;
            _bannerText.text = message;
            _bannerRoot.SetActive(true);
            _bannerTimer = Mathf.Max(2.0f, durationSeconds);
        }

        public void ShowLowHpConfirm(int curHp, int maxHp, Action onEnterNow, Action onPrepareMore)
        {
            BuildIfNeeded();
            EnsureEventSystem();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _lowHpConfirmCallback = onEnterNow;
            _lowHpCancelCallback = onPrepareMore;
            _lowHpOpen = true;
            _lowHpOpenedAtUnscaled = Time.unscaledTime;

            if (_lowHpBodyText != null)
                _lowHpBodyText.text = $"Sinh lực của bạn hiện còn {curHp}/{maxHp} HP. Hãy cân nhắc nghỉ tại Lửa Trại phía Nam trước khi khiêu chiến Hộ Vệ Cổ Điện.";
            if (_lowHpCanvas != null) _lowHpCanvas.gameObject.SetActive(true);
            if (_lowHpModalRoot != null) _lowHpModalRoot.SetActive(true);

            if (EventSystem.current != null && _lowHpPrepareBtnGo != null)
            {
                _lowHpModifiedEventSystem = EventSystem.current;
                _prevSendNavigationEvents = _lowHpModifiedEventSystem.sendNavigationEvents;
                _lowHpModifiedEventSystem.sendNavigationEvents = false;
                _lowHpModifiedEventSystem.SetSelectedGameObject(null);
                _lowHpModifiedEventSystem.SetSelectedGameObject(_lowHpPrepareBtnGo);
            }
        }

        public void HideLowHpConfirm(bool markRecentlyClosed = true)
        {
            if (markRecentlyClosed && _lowHpOpen)
                _lowHpClosedAtUnscaled = Time.unscaledTime;

            _lowHpOpen = false;
            _lowHpConfirmCallback = null;
            _lowHpCancelCallback = null;
            Time.timeScale = 1f;

            if (_lowHpModifiedEventSystem != null)
            {
                _lowHpModifiedEventSystem.sendNavigationEvents = _prevSendNavigationEvents;
                _lowHpModifiedEventSystem = null;
            }

            if (EventSystem.current != null)
            {
                GameObject selected = EventSystem.current.currentSelectedGameObject;
                if (selected != null && (selected == _lowHpPrepareBtnGo || selected == _lowHpEnterBtnGo))
                    EventSystem.current.SetSelectedGameObject(null);
            }

            if (_lowHpModalRoot != null) _lowHpModalRoot.SetActive(false);
            if (_lowHpCanvas != null) _lowHpCanvas.gameObject.SetActive(false);
        }

        private void InvokeLowHpConfirm()
        {
            Action cb = _lowHpConfirmCallback;
            HideLowHpConfirm(markRecentlyClosed: true);
            cb?.Invoke();
        }

        private void InvokeLowHpCancel()
        {
            Action cb = _lowHpCancelCallback;
            HideLowHpConfirm(markRecentlyClosed: true);
            cb?.Invoke();
        }

        private static void EnsureEventSystem()
        {
            EventSystem[] all = FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            EventSystem keep = null;
            if (all != null && all.Length > 0)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].gameObject.scene.name != "DontDestroyOnLoad")
                    {
                        keep = all[i];
                        break;
                    }
                }
                if (keep == null) keep = all[0];

                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i] != keep)
                        Destroy(all[i].gameObject);
                }
            }

            if (keep == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                keep = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
                DontDestroyOnLoad(esGo);
            }
            else if (keep.GetComponent<InputSystemUIInputModule>() == null)
            {
                BaseInputModule legacy = keep.GetComponent<BaseInputModule>();
                if (legacy != null) Destroy(legacy);
                keep.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        public void UpdateSealBadge(bool visible, int brokenCount, bool altarUnlocked, bool bossDefeated)
        {
            BuildIfNeeded();
            if (_sealBadgeRoot == null || _sealBadgeText == null) return;
            if (_sealBadgeRoot.activeSelf != visible) _sealBadgeRoot.SetActive(visible);
            if (!visible) return;
            if (bossDefeated)
                _sealBadgeText.text = "Hộ Vệ đã gục — Cổng vào Rừng Thì Thầm đã mở!";
            else if (altarUnlocked)
                _sealBadgeText.text = "Trận Đồ đã mở — Khiêu chiến Hộ Vệ Cổ Điện tại trung tâm";
            else
                _sealBadgeText.text = $"Ấn Tinh Thể: {brokenCount}/4  ·  Tìm quanh hai hồ xanh & rừng Bắc";
        }

        private void BuildIfNeeded()
        {
            if (_built) return;
            _built = true;

            _whiteSprite = CreateWhiteSprite();
            Font boldFont = GameFontProvider.UiBoldFont;
            Font bodyFont = GameFontProvider.UiBodyFont;
            Font displayFont = GameFontProvider.DisplayFont;

            GameObject canvasGo = new GameObject("Map1C_TempleGate_HUD_Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 95;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // --- 1. Cutscene Cinema Chrome ---
            _cinemaRoot = new GameObject("Map1C_CinemaRoot", typeof(RectTransform));
            _cinemaRoot.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)_cinemaRoot.transform);

            GameObject topGo = new GameObject("CinemaTopBar", typeof(RectTransform));
            topGo.transform.SetParent(_cinemaRoot.transform, false);
            _topBar = (RectTransform)topGo.transform;
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.anchoredPosition = Vector2.zero;
            _topBar.sizeDelta = new Vector2(0f, 92f);
            Image topImg = topGo.AddComponent<Image>();
            topImg.sprite = _whiteSprite;
            topImg.color = new Color(0.05f, 0.03f, 0.08f, 0.96f);
            topImg.raycastTarget = false;

            GameObject botGo = new GameObject("CinemaBotBar", typeof(RectTransform));
            botGo.transform.SetParent(_cinemaRoot.transform, false);
            _botBar = (RectTransform)botGo.transform;
            _botBar.anchorMin = new Vector2(0f, 0f);
            _botBar.anchorMax = new Vector2(1f, 0f);
            _botBar.pivot = new Vector2(0.5f, 0f);
            _botBar.anchoredPosition = Vector2.zero;
            _botBar.sizeDelta = new Vector2(0f, 92f);
            Image botImg = botGo.AddComponent<Image>();
            botImg.sprite = _whiteSprite;
            botImg.color = new Color(0.05f, 0.03f, 0.08f, 0.96f);
            botImg.raycastTarget = false;

            _subRoot = CreatePanel(_cinemaRoot.transform, "CinemaSubtitlePanel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 108f), new Vector2(1160f, 74f),
                new Color(0.09f, 0.05f, 0.14f, 0.94f), new Color(0.95f, 0.79f, 0.42f, 0.88f));
            _subText = CreateText(_subRoot.transform, "SubText", boldFont, 23,
                new Color(0.98f, 0.95f, 0.88f, 1f), TextAnchor.MiddleCenter, string.Empty, wrap: true);
            Stretch(_subText.rectTransform, 16f);

            _skipRoot = CreatePanel(_cinemaRoot.transform, "CinemaSkipHint",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -24f), new Vector2(204f, 40f),
                new Color(0.11f, 0.07f, 0.16f, 0.92f), new Color(0.90f, 0.76f, 0.46f, 0.85f));
            Text skipTxt = CreateText(_skipRoot.transform, "SkipText", bodyFont, 17,
                new Color(0.96f, 0.93f, 0.84f, 0.96f), TextAnchor.MiddleCenter, "[Space] Bỏ qua", wrap: false);
            Stretch(skipTxt.rectTransform, 8f);

            // --- 2. Aged-Parchment Diary Modal ("NHẬT KÝ CỦA MIRA — TRANG I") ---
            _diaryRoot = new GameObject("MiraDiaryModalRoot", typeof(RectTransform));
            _diaryRoot.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)_diaryRoot.transform);
            Image dimBg = _diaryRoot.AddComponent<Image>();
            dimBg.sprite = _whiteSprite;
            dimBg.color = new Color(0.06f, 0.03f, 0.10f, 0.62f);
            dimBg.raycastTarget = true;

            GameObject paper = CreatePanel(_diaryRoot.transform, "ParchmentPage",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(920f, 520f),
                new Color(0.93f, 0.87f, 0.73f, 0.98f), new Color(0.32f, 0.20f, 0.12f, 1f));
            Outline outerTrim = paper.AddComponent<Outline>();
            outerTrim.effectColor = new Color(0.74f, 0.56f, 0.28f, 0.92f);
            outerTrim.effectDistance = new Vector2(5f, -5f);

            // Subtle inner dark-ink rule frame
            GameObject innerBorder = CreatePanel(paper.transform, "InnerInkBorder",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-42f, -42f),
                new Color(0.95f, 0.90f, 0.77f, 0.35f), new Color(0.42f, 0.28f, 0.16f, 0.68f));
            innerBorder.GetComponent<Outline>().effectDistance = new Vector2(2f, -2f);

            Text titleTxt = CreateText(paper.transform, "DiaryTitle", displayFont, 32,
                new Color(0.24f, 0.12f, 0.08f, 1f), TextAnchor.MiddleCenter, "NHẬT KÝ CỦA MIRA — TRANG I", wrap: false);
            SetRect(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -46f), new Vector2(-80f, 48f));
            Shadow tSh = titleTxt.gameObject.GetComponent<Shadow>();
            if (tSh != null) tSh.enabled = false;

            GameObject divider = new GameObject("TitleDivider", typeof(RectTransform));
            divider.transform.SetParent(paper.transform, false);
            SetRect((RectTransform)divider.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(640f, 2f));
            Image divImg = divider.AddComponent<Image>();
            divImg.sprite = _whiteSprite;
            divImg.color = new Color(0.46f, 0.30f, 0.18f, 0.62f);
            divImg.raycastTarget = false;

            string diaryBody =
                "\"Nguồn sống của Thung Lũng Vân Mộc không hề bị đầu độc từ bên ngoài...\n" +
                "nó đang bị rút cạn trực tiếp từ những gốc rễ cổ sâu bên trong Rừng Thì Thầm,\n" +
                "ngay phía bên kia Cổng Đền của Hộ Vệ Cổ Điện.\n\n" +
                "Ta buộc phải tiến vào trước một mình để tìm tận gốc. Chiếc túi đã rách\n" +
                "giữa vòng vây Sương Rỗng — nếu em đến đây, Aren, hãy phá vỡ Bốn Ấn\n" +
                "Tinh Thể đang khóa chặt Cổng Đền... rồi thận trọng trước vị Hộ Vệ.\"";

            Text bodyTxt = CreateText(paper.transform, "DiaryBody", bodyFont, 22,
                new Color(0.20f, 0.13f, 0.09f, 1f), TextAnchor.MiddleLeft, diaryBody, wrap: true);
            bodyTxt.lineSpacing = 1.32f;
            SetRect(bodyTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -6f), new Vector2(780f, 260f));
            Shadow bSh = bodyTxt.gameObject.GetComponent<Shadow>();
            if (bSh != null) bSh.enabled = false;

            Text sigTxt = CreateText(paper.transform, "DiarySig", boldFont, 20,
                new Color(0.36f, 0.16f, 0.12f, 0.96f), TextAnchor.MiddleRight, "— Mira", wrap: false);
            SetRect(sigTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(180f, 84f), new Vector2(280f, 36f));
            Shadow sSh = sigTxt.gameObject.GetComponent<Shadow>();
            if (sSh != null) sSh.enabled = false;

            Text hintTxt = CreateText(paper.transform, "DiaryContinueHint", boldFont, 18,
                new Color(0.36f, 0.24f, 0.14f, 0.90f), TextAnchor.MiddleCenter, "[Space / E / Chuột trái]  Tiếp tục", wrap: false);
            SetRect(hintTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 36f), new Vector2(560f, 32f));
            Shadow hSh = hintTxt.gameObject.GetComponent<Shadow>();
            if (hSh != null) hSh.enabled = false;

            // Red wax seal corner badge
            GameObject sealGo = new GameObject("WaxSealCorner", typeof(RectTransform));
            sealGo.transform.SetParent(paper.transform, false);
            SetRect((RectTransform)sealGo.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-42f, 38f), new Vector2(86f, 86f));
            _waxSealImg = sealGo.AddComponent<Image>();
            _waxSealImg.color = Color.clear;
            _waxSealImg.raycastTarget = false;
            sealGo.SetActive(false);

            // --- 3. Gate Unlock Banner (generous gap below SealProgressBadge, dims badge while shown) ---
            _bannerRoot = CreatePanel(canvasGo.transform, "GateUnlockBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -110f), new Vector2(1060f, 76f),
                new Color(0.11f, 0.05f, 0.16f, 0.95f), new Color(0.95f, 0.79f, 0.42f, 0.95f));
            _bannerText = CreateText(_bannerRoot.transform, "BannerText", boldFont, 21,
                new Color(0.98f, 0.95f, 0.86f, 1f), TextAnchor.MiddleCenter, string.Empty, wrap: true);
            Stretch(_bannerText.rectTransform, 16f);

            // --- 4. Compact Seal Progress Counter Badge (top-center) ---
            _sealBadgeRoot = CreatePanel(canvasGo.transform, "SealProgressBadge",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -20f), new Vector2(560f, 44f),
                new Color(0.10f, 0.05f, 0.15f, 0.88f), new Color(0.42f, 0.25f, 0.63f, 0.92f));
            _sealBadgeGroup = _sealBadgeRoot.AddComponent<CanvasGroup>();
            _sealBadgeGroup.blocksRaycasts = false;
            _sealBadgeGroup.interactable = false;
            _sealBadgeText = CreateText(_sealBadgeRoot.transform, "BadgeText", boldFont, 18,
                new Color(0.95f, 0.90f, 0.78f, 1f), TextAnchor.MiddleCenter, string.Empty, wrap: false);
            Stretch(_sealBadgeText.rectTransform, 10f);

            // --- 5. Pre-Boss Low-HP Confirmation Modal (Dedicated top-priority Canvas with GraphicRaycaster) ---
            GameObject modalCanvasGo = new GameObject("PreBossLowHpModal_Canvas");
            modalCanvasGo.transform.SetParent(transform, false);
            _lowHpCanvas = modalCanvasGo.AddComponent<Canvas>();
            _lowHpCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _lowHpCanvas.pixelPerfect = true;
            _lowHpCanvas.sortingOrder = 120;

            CanvasScaler modalScaler = modalCanvasGo.AddComponent<CanvasScaler>();
            modalScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            modalScaler.referenceResolution = new Vector2(1920f, 1080f);
            modalScaler.matchWidthOrHeight = 0.5f;
            modalCanvasGo.AddComponent<GraphicRaycaster>();

            _lowHpModalRoot = new GameObject("PreBossLowHpModal", typeof(RectTransform));
            _lowHpModalRoot.transform.SetParent(modalCanvasGo.transform, false);
            Stretch((RectTransform)_lowHpModalRoot.transform);
            Image modalDim = _lowHpModalRoot.AddComponent<Image>();
            modalDim.sprite = _whiteSprite;
            modalDim.color = new Color(0.05f, 0.03f, 0.09f, 0.64f);
            modalDim.raycastTarget = true;

            GameObject card = CreatePanel(_lowHpModalRoot.transform, "LowHpCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 260f),
                new Color(0.11f, 0.07f, 0.16f, 0.97f), new Color(0.95f, 0.79f, 0.42f, 0.92f));
            Text mTitle = CreateText(card.transform, "Title", boldFont, 24,
                new Color(0.95f, 0.80f, 0.44f, 1f), TextAnchor.MiddleCenter, "CẢNH BÁO TRƯỚC TRẬN ĐẤU", wrap: false);
            SetRect(mTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(-40f, 38f));

            _lowHpBodyText = CreateText(card.transform, "Body", bodyFont, 20,
                new Color(0.96f, 0.93f, 0.88f, 1f), TextAnchor.MiddleCenter, string.Empty, wrap: true);
            SetRect(_lowHpBodyText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 4f), new Vector2(600f, 88f));

            _lowHpEnterBtnGo = CreateModalButton(card.transform, "BtnEnterNow", boldFont, "Vào trận ngay",
                new Vector2(-148f, -72f), new Color(0.56f, 0.16f, 0.28f, 0.96f), InvokeLowHpConfirm);
            _lowHpPrepareBtnGo = CreateModalButton(card.transform, "BtnPrepare", boldFont, "Quay lại chuẩn bị",
                new Vector2(148f, -72f), new Color(0.24f, 0.20f, 0.34f, 0.96f), InvokeLowHpCancel);
            _lowHpModalRoot.SetActive(false);
            _lowHpCanvas.gameObject.SetActive(false);
        }

        private GameObject CreateModalButton(Transform parent, string name, Font font, string label, Vector2 pos, Color fill, Action onClick)
        {
            GameObject btnGo = CreatePanel(parent, name,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos, new Vector2(252f, 48f), Color.white, new Color(0.92f, 0.78f, 0.44f, 0.92f));
            Image bg = btnGo.GetComponent<Image>();
            bg.raycastTarget = true;
            Button btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = fill;
            cb.highlightedColor = Color.Lerp(fill, Color.white, 0.25f);
            cb.pressedColor = new Color(fill.r * 0.74f, fill.g * 0.74f, fill.b * 0.74f, fill.a);
            cb.selectedColor = Color.Lerp(fill, new Color(1.0f, 0.90f, 0.62f, 1.0f), 0.24f);
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => onClick?.Invoke());
            Text t = CreateText(btnGo.transform, "Label", font, 19,
                new Color(0.98f, 0.95f, 0.88f, 1f), TextAnchor.MiddleCenter, label, wrap: false);
            t.raycastTarget = false;
            Stretch(t.rectTransform, 6f);
            return btnGo;
        }

        private GameObject CreatePanel(
            Transform parent, string name,
            Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size,
            Color fill, Color borderColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SetRect((RectTransform)go.transform, min, max, pivot, pos, size);
            Image img = go.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = fill;
            img.raycastTarget = false;
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = borderColor;
            ol.effectDistance = new Vector2(2f, -2f);
            return go;
        }

        private Text CreateText(
            Transform parent, string name, Font font, int size,
            Color color, TextAnchor align, string text, bool wrap)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            CrispUiText txt = go.AddComponent<CrispUiText>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = FontStyle.Normal;
            txt.color = color;
            txt.alignment = align;
            txt.text = text;
            txt.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.03f, 0.02f, 0.05f, 0.92f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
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
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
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
