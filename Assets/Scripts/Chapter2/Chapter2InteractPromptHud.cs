using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Shared 100% UGUI + GameFontProvider bottom-center interaction prompt pill for all Chapter 2
    /// interactables (LivingSapCrystal, ForestSealGate, Chapter2PortalTrigger).
    /// Zero OnGUI and zero TextMeshPro.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Chapter2InteractPromptHud : MonoBehaviour
    {
        private static Chapter2InteractPromptHud _instance;

        private Canvas _canvas;
        private GameObject _pillRoot;
        private RectTransform _pillRt;
        private Image _pillImage;
        private Image _accentBar;
        private Text _promptText;
        private Sprite _pillSprite;

        private Object _currentOwner;
        private string _currentText;
        private Color _currentAccent = new Color(0.32f, 0.92f, 0.66f, 1f);
        private float _lastPingTime;

        private static Chapter2InteractPromptHud Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("[Chapter2InteractPromptHud]");
                    _instance = go.AddComponent<Chapter2InteractPromptHud>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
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
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_pillSprite != null)
            {
                Texture2D tex = _pillSprite.texture;
                Destroy(_pillSprite);
                if (tex != null) Destroy(tex);
                _pillSprite = null;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ClearInternal();
        }

        public static void ShowPrompt(Object owner, string message, Color? accentColor = null)
        {
            if (!Application.isPlaying || owner == null || string.IsNullOrEmpty(message)) return;
            Chapter2InteractPromptHud hud = Instance;
            if (hud._pillRoot == null) hud.BuildUi();

            hud._currentOwner = owner;
            hud._currentText = message;
            hud._currentAccent = accentColor ?? new Color(0.35f, 0.95f, 0.68f, 1f);
            hud._lastPingTime = Time.unscaledTime;
            hud.ApplyVisual();
        }

        public static void HidePrompt(Object owner)
        {
            if (_instance == null || owner == null) return;
            if (_instance._currentOwner == owner)
            {
                _instance.ClearInternal();
            }
        }

        public static void ClearAll()
        {
            if (_instance != null) _instance.ClearInternal();
        }

        private void ClearInternal()
        {
            _currentOwner = null;
            _currentText = null;
            if (_pillRoot != null && _pillRoot.activeSelf)
            {
                _pillRoot.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (_pillRoot == null) return;

            bool blocked = EscMenuHud.IsMenuOpen
                || DialogueBoxHud.IsDialogueOpen
                || SaveSlotMenuHud.IsMenuOpen
                || Map1AEconomyHud.IsOpen
                || ParchmentDiaryModalHud.IsOpen
                || SwordPullCutsceneController.IsPlaying
                || IntroCutsceneController.IsPlaying
                || BossCutsceneHud.IsPlaying;

            bool ownerDeadOrStale = _currentOwner == null || (Time.unscaledTime - _lastPingTime) > 0.25f;

            if (blocked || ownerDeadOrStale || string.IsNullOrEmpty(_currentText))
            {
                if (ownerDeadOrStale) _currentOwner = null;
                if (_pillRoot.activeSelf) _pillRoot.SetActive(false);
                return;
            }

            if (!_pillRoot.activeSelf) _pillRoot.SetActive(true);
        }

        private void ApplyVisual()
        {
            if (_pillRoot == null || _promptText == null) return;

            bool blocked = EscMenuHud.IsMenuOpen
                || DialogueBoxHud.IsDialogueOpen
                || SaveSlotMenuHud.IsMenuOpen
                || Map1AEconomyHud.IsOpen
                || ParchmentDiaryModalHud.IsOpen
                || SwordPullCutsceneController.IsPlaying
                || IntroCutsceneController.IsPlaying
                || BossCutsceneHud.IsPlaying;

            _promptText.text = _currentText;
            if (_accentBar != null) _accentBar.color = _currentAccent;

            // Dynamically size pill width cleanly around crisp Roboto Vietnamese label
            float desiredW = Mathf.Clamp(_promptText.preferredWidth + 56f, 260f, 660f);
            if (_pillRt != null) _pillRt.sizeDelta = new Vector2(desiredW, 48f);

            if (_pillRoot.activeSelf != !blocked)
            {
                _pillRoot.SetActive(!blocked);
            }
        }

        private void BuildUi()
        {
            if (_canvas != null) return;

            GameObject canvasGo = new GameObject("Chapter2PromptCanvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 56;
            _canvas.pixelPerfect = true;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _pillSprite = BuildCrispPillSprite();

            _pillRoot = new GameObject("PromptPill");
            _pillRoot.transform.SetParent(canvasGo.transform, false);
            _pillRt = _pillRoot.AddComponent<RectTransform>();
            _pillRt.anchorMin = new Vector2(0.5f, 0f);
            _pillRt.anchorMax = new Vector2(0.5f, 0f);
            _pillRt.pivot = new Vector2(0.5f, 0f);
            _pillRt.anchoredPosition = new Vector2(0f, 88f);
            _pillRt.sizeDelta = new Vector2(380f, 48f);

            _pillImage = _pillRoot.AddComponent<Image>();
            _pillImage.sprite = _pillSprite;
            _pillImage.type = Image.Type.Sliced;
            _pillImage.color = Color.white;
            _pillImage.raycastTarget = false;

            GameObject barGo = new GameObject("LeftAccentBar");
            barGo.transform.SetParent(_pillRoot.transform, false);
            RectTransform barRt = barGo.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0.18f);
            barRt.anchorMax = new Vector2(0f, 0.82f);
            barRt.pivot = new Vector2(0f, 0.5f);
            barRt.anchoredPosition = new Vector2(10f, 0f);
            barRt.sizeDelta = new Vector2(5f, 0f);
            _accentBar = barGo.AddComponent<Image>();
            _accentBar.color = _currentAccent;
            _accentBar.raycastTarget = false;

            GameObject txtGo = new GameObject("PromptLabel");
            txtGo.transform.SetParent(_pillRoot.transform, false);
            RectTransform txtRt = txtGo.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(24f, 4f);
            txtRt.offsetMax = new Vector2(-18f, -4f);

            _promptText = txtGo.AddComponent<Text>();
            _promptText.font = GameFontProvider.UiBoldFont;
            _promptText.fontSize = 21;
            _promptText.fontStyle = FontStyle.Normal;
            _promptText.alignment = TextAnchor.MiddleCenter;
            _promptText.color = new Color(0.96f, 0.97f, 0.94f, 1f);
            _promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _promptText.verticalOverflow = VerticalWrapMode.Overflow;
            _promptText.raycastTarget = false;

            Shadow drop = txtGo.AddComponent<Shadow>();
            drop.effectColor = new Color(0.03f, 0.05f, 0.04f, 0.92f);
            drop.effectDistance = new Vector2(1.5f, -1.5f);

            _pillRoot.SetActive(false);
        }

        private static Sprite BuildCrispPillSprite()
        {
            const int w = 24;
            const int h = 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Ch2PromptPillTex"
            };

            Color outer = new Color(0.04f, 0.06f, 0.06f, 0.94f);
            Color trim = new Color(0.42f, 0.58f, 0.50f, 0.92f);
            Color fillTop = new Color(0.08f, 0.12f, 0.11f, 0.93f);
            Color fillBot = new Color(0.05f, 0.08f, 0.08f, 0.95f);

            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float t = (float)y / (h - 1);
                Color fill = Color.Lerp(fillBot, fillTop, t);
                for (int x = 0; x < w; x++)
                {
                    bool cornerCut = (x == 0 || x == w - 1) && (y == 0 || y == h - 1);
                    if (cornerCut)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    bool isOuter = x == 0 || x == w - 1 || y == 0 || y == h - 1;
                    bool isTrim = x == 1 || x == w - 2 || y == 1 || y == h - 2;
                    px[y * w + x] = isOuter ? outer : (isTrim ? trim : fill);
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect, new Vector4(6f, 6f, 6f, 6f));
        }
    }
}
