using System;
using System.Collections.Generic;
using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    public sealed class DialogueSession
    {
        public string speakerName;
        public string speakerTitle;
        public Sprite portraitSprite;
        public string[] lines;
        public string primaryActionLabel;
        public Action onPrimaryAction;
        public string secondaryActionLabel;
        public Action onClosed;
    }

    /// <summary>
    /// Medieval fantasy RPG Dialogue Box HUD (bottom-center, pixel-perfect Roboto typography):
    /// - Framed zoomed pixel portrait, speaker name &amp; title, smooth typewriter text
    /// - Supports [E] / [Space] / [Enter] / click advance, optional Quest Accept/Turn-In action button
    /// - Locks Aren movement/combat cleanly while open and prevents same-frame E re-trigger on close
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DialogueBoxHud : MonoBehaviour
    {
        private static DialogueBoxHud _instance;
        private static float _closedUntilUnscaledTime;

        private Canvas _canvas;
        private GameObject _rootPanel;
        private Image _portraitImg;
        private GameObject _portraitFrameGo;
        private Text _speakerNameText;
        private Text _speakerTitleText;
        private Text _bodyText;
        private Text _pageHintText;

        private Button _primaryBtn;
        private Text _primaryBtnText;
        private Button _secondaryBtn;
        private Text _secondaryBtnText;

        private Sprite _panelSprite;
        private Sprite _portraitBgSprite;
        private Sprite _btnGoldSprite;
        private Sprite _btnDarkSprite;

        private DialogueSession _session;
        private int _lineIndex;
        private float _charRevealFloat;
        private bool _lineFullyRevealed;
        private float _openGuardUntil;

        private const float CharsPerSecond = 48f;

        public static bool IsDialogueOpen => _instance != null && _instance._session != null && _instance._rootPanel != null && _instance._rootPanel.activeSelf;
        public static bool RecentlyClosed => Time.unscaledTime < _closedUntilUnscaledTime;

        public static DialogueBoxHud Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("[DialogueBoxHud]");
                    _instance = go.AddComponent<DialogueBoxHud>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _closedUntilUnscaledTime = 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            _ = Instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            if (transform.parent != null) transform.SetParent(null, worldPositionStays: true);
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            BuildCanvas();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_instance == this) _instance = null;
            DestroySprite(_panelSprite);
            DestroySprite(_portraitBgSprite);
            DestroySprite(_btnGoldSprite);
            DestroySprite(_btnDarkSprite);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Close(invokeClosedCallback: false);
        }

        public static void Show(DialogueSession session)
        {
            if (session == null || session.lines == null || session.lines.Length == 0) return;
            DialogueBoxHud hud = Instance;
            if (hud._rootPanel == null) hud.BuildCanvas();
            hud.OpenInternal(session);
        }

        public static void CloseIfOpen()
        {
            if (_instance != null && IsDialogueOpen)
            {
                _instance.Close(invokeClosedCallback: true);
            }
        }

        private void OpenInternal(DialogueSession session)
        {
            _session = session;
            _lineIndex = 0;
            _charRevealFloat = 0f;
            _lineFullyRevealed = false;
            _openGuardUntil = Time.unscaledTime + 0.16f;

            if (_speakerNameText != null) _speakerNameText.text = string.IsNullOrEmpty(session.speakerName) ? "Người lạ" : session.speakerName;
            if (_speakerTitleText != null) _speakerTitleText.text = session.speakerTitle ?? string.Empty;

            bool hasPortrait = session.portraitSprite != null;
            if (_portraitFrameGo != null) _portraitFrameGo.SetActive(hasPortrait);
            if (_portraitImg != null)
            {
                _portraitImg.sprite = session.portraitSprite;
                _portraitImg.enabled = hasPortrait;
            }

            _rootPanel.SetActive(true);
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Menu_Open);
            RefreshCurrentLineDisplay(immediateReveal: false);
        }

        private void Update()
        {
            if (!IsDialogueOpen || _session == null) return;

            string fullLine = GetCurrentLine();
            if (!_lineFullyRevealed)
            {
                _charRevealFloat += Time.unscaledDeltaTime * CharsPerSecond;
                int shown = Mathf.Clamp(Mathf.FloorToInt(_charRevealFloat), 0, fullLine.Length);
                if (_bodyText != null) _bodyText.text = fullLine.Substring(0, shown);
                if (shown >= fullLine.Length)
                {
                    _lineFullyRevealed = true;
                    RefreshButtonsAndHint();
                }
            }

            if (Time.unscaledTime < _openGuardUntil) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                Close(invokeClosedCallback: true);
                return;
            }

            bool advancePressed = kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame ||
                                  kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
            if (advancePressed)
            {
                OnAdvanceOrConfirm();
            }
        }

        private void OnAdvanceOrConfirm()
        {
            if (_session == null) return;

            if (!_lineFullyRevealed)
            {
                _lineFullyRevealed = true;
                if (_bodyText != null) _bodyText.text = GetCurrentLine();
                RefreshButtonsAndHint();
                return;
            }

            if (_lineIndex + 1 < _session.lines.Length)
            {
                _lineIndex++;
                _charRevealFloat = 0f;
                _lineFullyRevealed = false;
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                RefreshCurrentLineDisplay(immediateReveal: false);
                return;
            }

            // Final line already revealed: confirm primary quest action or close!
            Action primary = _session.onPrimaryAction;
            Close(invokeClosedCallback: primary == null);
            primary?.Invoke();
        }

        private void OnSecondaryClicked()
        {
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Menu_Close);
            Close(invokeClosedCallback: true);
        }

        private void Close(bool invokeClosedCallback)
        {
            if (_rootPanel != null && _rootPanel.activeSelf)
            {
                _rootPanel.SetActive(false);
            }
            Action onClosed = _session != null ? _session.onClosed : null;
            _session = null;
            _closedUntilUnscaledTime = Time.unscaledTime + 0.24f;
            if (invokeClosedCallback)
            {
                onClosed?.Invoke();
            }
        }

        private string GetCurrentLine()
        {
            if (_session == null || _session.lines == null || _session.lines.Length == 0) return string.Empty;
            int idx = Mathf.Clamp(_lineIndex, 0, _session.lines.Length - 1);
            return _session.lines[idx] ?? string.Empty;
        }

        private void RefreshCurrentLineDisplay(bool immediateReveal)
        {
            string line = GetCurrentLine();
            _lineFullyRevealed = immediateReveal || line.Length == 0;
            _charRevealFloat = _lineFullyRevealed ? line.Length : 0f;
            if (_bodyText != null) _bodyText.text = _lineFullyRevealed ? line : string.Empty;
            RefreshButtonsAndHint();
        }

        private void RefreshButtonsAndHint()
        {
            if (_session == null) return;
            bool isLast = _lineIndex >= _session.lines.Length - 1;

            if (_pageHintText != null)
            {
                _pageHintText.text = $"Trang {_lineIndex + 1}/{_session.lines.Length}";
            }

            bool hasPrimaryAction = isLast && !string.IsNullOrEmpty(_session.primaryActionLabel) && _session.onPrimaryAction != null;

            if (_primaryBtn != null)
            {
                _primaryBtn.gameObject.SetActive(true);
                if (_primaryBtnText != null)
                {
                    if (!_lineFullyRevealed) _primaryBtnText.text = "Hiện nhanh [E]";
                    else if (!isLast) _primaryBtnText.text = "Tiếp tục [E]";
                    else if (hasPrimaryAction) _primaryBtnText.text = $"{_session.primaryActionLabel} [E]";
                    else _primaryBtnText.text = "Đóng [E]";
                }
            }

            if (_secondaryBtn != null)
            {
                bool showSecondary = hasPrimaryAction && _lineFullyRevealed;
                _secondaryBtn.gameObject.SetActive(showSecondary);
                if (showSecondary && _secondaryBtnText != null)
                {
                    _secondaryBtnText.text = string.IsNullOrEmpty(_session.secondaryActionLabel) ? "Để sau [ESC]" : _session.secondaryActionLabel;
                }
            }
        }

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("DialogueBox_HUD_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 65;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _panelSprite = BuildFramedPlaque(1160, 240, new Color(0.11f, 0.08f, 0.07f, 0.96f), new Color(0.45f, 0.31f, 0.17f, 1f), new Color(0.84f, 0.67f, 0.34f, 1f));
            _portraitBgSprite = BuildFramedPlaque(156, 156, new Color(0.16f, 0.13f, 0.11f, 1f), new Color(0.38f, 0.27f, 0.15f, 1f), new Color(0.82f, 0.65f, 0.34f, 1f));
            _btnGoldSprite = BuildFramedPlaque(250, 46, new Color(0.48f, 0.31f, 0.11f, 1f), new Color(0.76f, 0.56f, 0.22f, 1f), new Color(0.98f, 0.85f, 0.48f, 1f));
            _btnDarkSprite = BuildFramedPlaque(176, 46, new Color(0.18f, 0.14f, 0.13f, 0.96f), new Color(0.40f, 0.31f, 0.22f, 1f), new Color(0.68f, 0.56f, 0.38f, 1f));

            _rootPanel = new GameObject("Dialogue_RootPanel");
            _rootPanel.transform.SetParent(canvasGo.transform, false);
            RectTransform prt = _rootPanel.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 34f);
            prt.sizeDelta = new Vector2(1160f, 240f);

            Image bg = _rootPanel.AddComponent<Image>();
            bg.sprite = _panelSprite;
            bg.color = Color.white;
            Button panelClick = _rootPanel.AddComponent<Button>();
            panelClick.transition = Selectable.Transition.None;
            panelClick.onClick.AddListener(OnAdvanceOrConfirm);

            // Framed Pixel Portrait on the left
            _portraitFrameGo = new GameObject("PortraitFrame");
            _portraitFrameGo.transform.SetParent(_rootPanel.transform, false);
            RectTransform pfrt = _portraitFrameGo.AddComponent<RectTransform>();
            pfrt.anchorMin = new Vector2(0f, 0.5f);
            pfrt.anchorMax = new Vector2(0f, 0.5f);
            pfrt.pivot = new Vector2(0f, 0.5f);
            pfrt.anchoredPosition = new Vector2(24f, 0f);
            pfrt.sizeDelta = new Vector2(156f, 156f);
            Image pfBg = _portraitFrameGo.AddComponent<Image>();
            pfBg.sprite = _portraitBgSprite;
            pfBg.raycastTarget = false;

            GameObject pImgGo = new GameObject("PortraitSprite");
            pImgGo.transform.SetParent(_portraitFrameGo.transform, false);
            RectTransform pirt = pImgGo.AddComponent<RectTransform>();
            pirt.anchorMin = Vector2.zero;
            pirt.anchorMax = Vector2.one;
            pirt.offsetMin = new Vector2(10f, 10f);
            pirt.offsetMax = new Vector2(-10f, -10f);
            _portraitImg = pImgGo.AddComponent<Image>();
            _portraitImg.preserveAspect = true;
            _portraitImg.raycastTarget = false;

            Font displayFont = GameFontProvider.DisplayFont;
            Font boldFont = GameFontProvider.UiBoldFont;
            Font bodyFont = GameFontProvider.UiBodyFont;

            _speakerNameText = CreateLabel(_rootPanel.transform, "SpeakerName", displayFont, 27,
                new Vector2(204f, -18f), new Vector2(560f, 36f), TextAnchor.MiddleLeft, new Color(1.0f, 0.90f, 0.56f, 1f));
            _speakerTitleText = CreateLabel(_rootPanel.transform, "SpeakerTitle", boldFont, 16,
                new Vector2(204f, -52f), new Vector2(560f, 24f), TextAnchor.MiddleLeft, new Color(0.78f, 0.74f, 0.66f, 1f));
            _pageHintText = CreateLabel(_rootPanel.transform, "PageHint", boldFont, 15,
                new Vector2(980f, -22f), new Vector2(152f, 26f), TextAnchor.MiddleRight, new Color(0.76f, 0.69f, 0.56f, 0.92f));

            _bodyText = CreateLabel(_rootPanel.transform, "DialogueBody", bodyFont, 22,
                new Vector2(204f, -84f), new Vector2(928f, 94f), TextAnchor.UpperLeft, new Color(0.97f, 0.95f, 0.90f, 1f));
            _bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _bodyText.lineSpacing = 1.24f;

            // Primary action / continue button (bottom-right)
            _primaryBtn = CreateActionButton(_rootPanel.transform, "PrimaryBtn", _btnGoldSprite,
                new Vector2(-24f, 18f), new Vector2(276f, 46f), boldFont, 18, new Color(1.0f, 0.98f, 0.90f, 1f),
                out _primaryBtnText, OnAdvanceOrConfirm);

            // Secondary dismiss button (left of primary button)
            _secondaryBtn = CreateActionButton(_rootPanel.transform, "SecondaryBtn", _btnDarkSprite,
                new Vector2(-312f, 18f), new Vector2(176f, 46f), boldFont, 17, new Color(0.88f, 0.84f, 0.76f, 1f),
                out _secondaryBtnText, OnSecondaryClicked);
            _secondaryBtn.gameObject.SetActive(false);

            _rootPanel.SetActive(false);
        }

        private static Button CreateActionButton(
            Transform parent, string name, Sprite bgSprite, Vector2 posFromBottomRight, Vector2 size,
            Font font, int fontSize, Color textColor, out Text labelOut, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = posFromBottomRight;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = bgSprite;
            img.color = Color.white;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            GameObject lblGo = new GameObject("Label");
            lblGo.transform.SetParent(go.transform, false);
            RectTransform lrt = lblGo.AddComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8f, 2f);
            lrt.offsetMax = new Vector2(-8f, -2f);

            CrispUiText txt = lblGo.AddComponent<CrispUiText>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Normal;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = textColor;
            txt.raycastTarget = false;

            Shadow sh = lblGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.92f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);

            labelOut = txt;
            return btn;
        }

        private static Text CreateLabel(Transform parent, string name, Font font, int fontSize, Vector2 pos, Vector2 size, TextAnchor align, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            CrispUiText t = go.AddComponent<CrispUiText>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Normal;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.04f, 0.03f, 0.02f, 0.92f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
            return t;
        }

        private static Sprite BuildFramedPlaque(int w, int h, Color fill, Color midBorder, Color goldTrim)
        {
            int tw = Mathf.Max(32, w / 4);
            int th = Mathf.Max(16, h / 4);
            Texture2D tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color outerDark = new Color(0.05f, 0.04f, 0.04f, 1f);
            Color[] cols = new Color[tw * th];
            for (int y = 0; y < th; y++)
            {
                for (int x = 0; x < tw; x++)
                {
                    bool corner = (x == 0 || x == tw - 1) && (y == 0 || y == th - 1);
                    if (corner) { cols[y * tw + x] = Color.clear; continue; }

                    int dx = Mathf.Min(x, tw - 1 - x);
                    int dy = Mathf.Min(y, th - 1 - y);
                    int d = Mathf.Min(dx, dy);

                    if (d == 0) cols[y * tw + x] = outerDark;
                    else if (d == 1) cols[y * tw + x] = goldTrim;
                    else if (d == 2) cols[y * tw + x] = midBorder;
                    else
                    {
                        float grad = (float)y / th;
                        cols[y * tw + x] = Color.Lerp(fill * 0.88f, fill * 1.12f, grad);
                    }
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void DestroySprite(Sprite sp)
        {
            if (sp == null) return;
            if (sp.texture != null) Destroy(sp.texture);
            Destroy(sp);
        }
    }
}
