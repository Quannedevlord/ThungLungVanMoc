using System;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Reusable Aged-Parchment Diary / Letter Modal matching Map 1C ("NHẬT KÝ CỦA MIRA — TRANG I") pixel-for-pixel:
    /// - Warm ivory-tan parchment (920x520) with walnut &amp; antique-gold double border + inner dark-ink rule frame
    /// - DisplayFont title + hairline divider + readable body text + signature + Map 1C crimson wax seal corner badge
    /// - Pure UGUI + GameFontProvider + CrispUiText (ZERO TextMeshPro, ZERO OnGUI)
    /// - Clean New Input System advance/close ([Space] / [E] / [ESC] / Left-Click) with anti-reopen debounce
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ParchmentDiaryModalHud : MonoBehaviour
    {
        private static ParchmentDiaryModalHud _instance;
        private static float _closedUntilUnscaledTime;

        private Canvas _canvas;
        private GameObject _root;
        private Text _titleText;
        private Text _bodyText;
        private Text _signatureText;
        private Text _hintText;
        private Image _waxSealImg;
        private Sprite _whiteSprite;
        private Sprite _fallbackSealSprite;
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();

        private bool _isOpen;
        private float _openGuardUntil;
        private Action _onClosed;

        public static bool IsOpen => _instance != null && _instance._isOpen && _instance._root != null && _instance._root.activeSelf;
        public static bool RecentlyClosed => Time.unscaledTime < _closedUntilUnscaledTime;

        public static ParchmentDiaryModalHud Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject host = new GameObject("[ParchmentDiaryModalHud]");
                    _instance = host.AddComponent<ParchmentDiaryModalHud>();
                    DontDestroyOnLoad(host);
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
            BuildUi();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            CloseInternal(invokeCallback: false);
        }

        private void OnDestroy()
        {
            CloseInternal(invokeCallback: false);
            for (int i = 0; i < _ownedSprites.Count; i++)
                if (_ownedSprites[i] != null) Destroy(_ownedSprites[i]);
            for (int i = 0; i < _ownedTextures.Count; i++)
                if (_ownedTextures[i] != null) Destroy(_ownedTextures[i]);
            _ownedSprites.Clear();
            _ownedTextures.Clear();
            if (_instance == this) _instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            CloseInternal(invokeCallback: false);
        }

        public static void Show(string title, string body, string signature = "— Mira", Action onClosed = null)
        {
            if (!Application.isPlaying) return;
            ParchmentDiaryModalHud hud = Instance;
            hud.OpenInternal(title, body, signature, onClosed);
        }

        public static void CloseIfOpen()
        {
            if (_instance != null && _instance._isOpen)
                _instance.CloseInternal(invokeCallback: true);
        }

        private void OpenInternal(string title, string body, string signature, Action onClosed)
        {
            if (_root == null) BuildUi();
            _onClosed = onClosed;
            _isOpen = true;
            _openGuardUntil = Time.unscaledTime + 0.22f;

            if (_titleText != null) _titleText.text = string.IsNullOrEmpty(title) ? "NHẬT KÝ CỦA MIRA" : title;
            if (_bodyText != null) _bodyText.text = body ?? string.Empty;
            if (_signatureText != null)
            {
                bool hasSig = !string.IsNullOrEmpty(signature);
                _signatureText.gameObject.SetActive(hasSig);
                if (hasSig) _signatureText.text = signature;
            }

            // Load Map 1C's exact red wax seal sprite cleanly via Map1CAssetLibrary (with crisp pixel fallback)
            if (_waxSealImg != null)
            {
                Map1CAssetLibrary lib = Map1CAssetLibrary.LoadOptional();
                Sprite sealSp = (lib != null && lib.parchmentWaxSeal != null) ? lib.parchmentWaxSeal : GetOrCreateFallbackWaxSeal();
                _waxSealImg.sprite = sealSp;
                _waxSealImg.color = Color.white;
                _waxSealImg.gameObject.SetActive(sealSp != null);
            }

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null)
            {
                player.StopImmediateMovement();
            }

            _root.SetActive(true);
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Menu_Open);
        }

        private void Update()
        {
            if (!_isOpen || _root == null || !_root.activeSelf) return;
            if (Time.unscaledTime < _openGuardUntil) return;

            bool dismiss = false;
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                dismiss = true;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                dismiss = true;

            if (dismiss)
            {
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                CloseInternal(invokeCallback: true);
            }
        }

        private void CloseInternal(bool invokeCallback)
        {
            bool wasOpen = _isOpen;
            _isOpen = false;
            if (wasOpen) _closedUntilUnscaledTime = Time.unscaledTime + 0.28f;
            if (_root != null && _root.activeSelf) _root.SetActive(false);

            Action cb = _onClosed;
            _onClosed = null;
            if (invokeCallback && wasOpen) cb?.Invoke();
        }

        private void BuildUi()
        {
            if (_canvas != null) return;
            _whiteSprite = CreateWhiteSprite();

            Font displayFont = GameFontProvider.DisplayFont;
            Font boldFont = GameFontProvider.UiBoldFont;
            Font bodyFont = GameFontProvider.UiBodyFont;

            GameObject canvasGo = new GameObject("ParchmentDiaryModal_Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 105;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _root = new GameObject("ParchmentDiaryRoot", typeof(RectTransform));
            _root.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)_root.transform);
            Image dimBg = _root.AddComponent<Image>();
            dimBg.sprite = _whiteSprite;
            dimBg.color = new Color(0.06f, 0.03f, 0.10f, 0.62f);
            dimBg.raycastTarget = true;

            // Warm Aged Parchment Paper (exact Map 1C palette & double border with generous breathing room!)
            GameObject paper = CreatePanel(_root.transform, "ParchmentPage",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(940f, 540f),
                new Color(0.93f, 0.87f, 0.73f, 0.98f), new Color(0.32f, 0.20f, 0.12f, 1f));
            Outline outerTrim = paper.AddComponent<Outline>();
            outerTrim.effectColor = new Color(0.74f, 0.56f, 0.28f, 0.92f);
            outerTrim.effectDistance = new Vector2(5f, -5f);

            GameObject innerBorder = CreatePanel(paper.transform, "InnerInkBorder",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-42f, -42f),
                new Color(0.95f, 0.90f, 0.77f, 0.35f), new Color(0.42f, 0.28f, 0.16f, 0.68f));
            innerBorder.GetComponent<Outline>().effectDistance = new Vector2(2f, -2f);

            _titleText = CreateText(paper.transform, "DiaryTitle", displayFont, 32,
                new Color(0.24f, 0.12f, 0.08f, 1f), TextAnchor.MiddleCenter, "NHẬT KÝ CỦA MIRA — TRANG II", wrap: false);
            SetRect(_titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -42f), new Vector2(-80f, 46f));

            GameObject divider = new GameObject("TitleDivider", typeof(RectTransform));
            divider.transform.SetParent(paper.transform, false);
            SetRect((RectTransform)divider.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(660f, 2f));
            Image divImg = divider.AddComponent<Image>();
            divImg.sprite = _whiteSprite;
            divImg.color = new Color(0.46f, 0.30f, 0.18f, 0.62f);
            divImg.raycastTarget = false;

            _bodyText = CreateText(paper.transform, "DiaryBody", bodyFont, 21,
                new Color(0.20f, 0.13f, 0.09f, 1f), TextAnchor.UpperLeft, string.Empty, wrap: true);
            _bodyText.lineSpacing = 1.28f;
            SetRect(_bodyText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -124f), new Vector2(790f, 276f));

            _signatureText = CreateText(paper.transform, "DiarySig", boldFont, 20,
                new Color(0.36f, 0.16f, 0.12f, 0.96f), TextAnchor.MiddleRight, "— Mira", wrap: false);
            SetRect(_signatureText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-146f, 76f), new Vector2(240f, 34f));

            _hintText = CreateText(paper.transform, "DiaryContinueHint", boldFont, 18,
                new Color(0.36f, 0.24f, 0.14f, 0.90f), TextAnchor.MiddleCenter, "[Space / E / Chuột trái]  Tiếp tục", wrap: false);
            SetRect(_hintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(560f, 30f));

            GameObject sealGo = new GameObject("WaxSealCorner", typeof(RectTransform));
            sealGo.transform.SetParent(paper.transform, false);
            SetRect((RectTransform)sealGo.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-42f, 38f), new Vector2(86f, 86f));
            _waxSealImg = sealGo.AddComponent<Image>();
            _waxSealImg.preserveAspect = true;
            _waxSealImg.raycastTarget = false;

            _root.SetActive(false);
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

        private static Text CreateText(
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

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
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

        private Sprite GetOrCreateFallbackWaxSeal()
        {
            if (_fallbackSealSprite != null) return _fallbackSealSprite;
            const int sz = 48;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] px = new Color[sz * sz];
            float c = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = x - c, dy = y - c;
                    float ang = Mathf.Atan2(dy, dx);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = 19.5f + Mathf.Sin(ang * 9f) * 1.4f;
                    if (r > edge) { px[y * sz + x] = Color.clear; continue; }
                    if (r > edge - 2.0f) { px[y * sz + x] = new Color(0.38f, 0.08f, 0.11f, 1f); continue; }
                    bool innerRim = r > 12.2f && r < 14.5f;
                    bool diamond = (Mathf.Abs(dx) + Mathf.Abs(dy)) < 7.8f && (Mathf.Abs(dx) + Mathf.Abs(dy)) > 5.0f;
                    bool spine = Mathf.Abs(dx) < 1.3f && Mathf.Abs(dy) < 9.5f;
                    if (innerRim || diamond || spine)
                        px[y * sz + x] = new Color(0.86f, 0.44f, 0.36f, 1f);
                    else
                        px[y * sz + x] = new Color(0.68f, 0.15f, 0.20f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _fallbackSealSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 48f);
            _ownedTextures.Add(tex);
            _ownedSprites.Add(_fallbackSealSprite);
            return _fallbackSealSprite;
        }
    }
}
