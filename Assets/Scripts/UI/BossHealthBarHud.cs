using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Thanh mau Boss (Boss_Guardian) o giua phia duoi man hinh.
    /// Tu dong khoi tao, chi hien khi co Boss con song trong scene hien tai (Map1D_BossArena),
    /// tu an khi Boss chet, roi khoi dau truong, hoac dang mo ESC menu.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossHealthBarHud : MonoBehaviour
    {
        private static BossHealthBarHud _instance;

        private Canvas _canvas;
        private GameObject _panelRoot;
        private Text _nameText;
        private Text _hpText;
        private RectTransform _fillRt;
        private Image _fillImg;
        private Sprite _plaqueSprite;
        private Sprite _trackSprite;

        private RpgEnemyController _activeBoss;
        private float _rescanTimer;
        private int _lastHp = -1;
        private int _lastMaxHp = -1;
        private string _lastName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_instance != null) return;
            BossHealthBarHud existing = FindFirstObjectByType<BossHealthBarHud>();
            if (existing != null)
            {
                _instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                return;
            }
            GameObject go = new GameObject("[BossHealthBarHud]");
            _instance = go.AddComponent<BossHealthBarHud>();
            DontDestroyOnLoad(go);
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
            FindActiveBoss();
            RefreshHud(force: true);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_instance == this) _instance = null;
            DestroyRuntimeSprite(_plaqueSprite);
            DestroyRuntimeSprite(_trackSprite);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _activeBoss = null;
            _rescanTimer = 0f;
            FindActiveBoss();
            RefreshHud(force: true);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _panelRoot == null) return;

            if (_activeBoss == null || !_activeBoss.gameObject.activeInHierarchy || _activeBoss.IsDead)
            {
                _activeBoss = null;
                _rescanTimer -= Time.unscaledDeltaTime;
                if (_rescanTimer <= 0f)
                {
                    _rescanTimer = 0.5f;
                    FindActiveBoss();
                }
            }

            RefreshHud(force: false);
        }

        private void FindActiveBoss()
        {
            RpgEnemyController[] enemies = FindObjectsByType<RpgEnemyController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && enemies[i].IsBoss && !enemies[i].IsDead && enemies[i].gameObject.activeInHierarchy)
                {
                    _activeBoss = enemies[i];
                    return;
                }
            }
        }

        private void RefreshHud(bool force)
        {
            bool onMainMenu = string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase);
            bool visible = !onMainMenu && _activeBoss != null && !_activeBoss.IsDead && _activeBoss.gameObject.activeInHierarchy && !EscMenuHud.IsMenuOpen;
            if (_panelRoot.activeSelf != visible) _panelRoot.SetActive(visible);
            if (!visible) return;

            string bName = _activeBoss.BossDisplayName;
            int hp = Mathf.Max(0, _activeBoss.CurrentHp);
            int maxHp = Mathf.Max(1, _activeBoss.MaxHp);

            if (force || bName != _lastName)
            {
                _lastName = bName;
                if (_nameText != null) _nameText.text = bName;
            }

            if (force || hp != _lastHp || maxHp != _lastMaxHp)
            {
                _lastHp = hp;
                _lastMaxHp = maxHp;
                float ratio = Mathf.Clamp01((float)hp / maxHp);
                if (_fillRt != null) _fillRt.anchorMax = new Vector2(ratio, 1f);
                if (_fillImg != null) _fillImg.color = Color.Lerp(new Color(0.76f, 0.14f, 0.34f, 1f), new Color(0.56f, 0.18f, 0.72f, 1f), 1f - ratio * 0.65f);
                if (_hpText != null) _hpText.text = $"{hp} / {maxHp}";
            }
        }

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("BossHP_HUD_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 53;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _plaqueSprite = BuildPlaqueSprite();
            _trackSprite = BuildTrackSprite();
            Font font = GameFontProvider.UiBoldFont;

            _panelRoot = new GameObject("BossHP_Panel");
            _panelRoot.transform.SetParent(canvasGo.transform, false);
            RectTransform prt = _panelRoot.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 28f);
            prt.sizeDelta = new Vector2(680f, 58f);

            Image frame = _panelRoot.AddComponent<Image>();
            frame.sprite = _plaqueSprite;
            frame.color = Color.white;

            _nameText = CreateLabel(_panelRoot.transform, "Boss_Name", font, 20, FontStyle.Bold,
                new Vector2(20f, -6f), new Vector2(440f, 24f), TextAnchor.MiddleLeft, new Color(0.96f, 0.84f, 1.00f, 1f));
            _hpText = CreateLabel(_panelRoot.transform, "Boss_HP_Text", font, 16, FontStyle.Bold,
                new Vector2(460f, -7f), new Vector2(200f, 22f), TextAnchor.MiddleRight, new Color(0.98f, 0.90f, 0.88f, 1f));

            GameObject track = new GameObject("BossHP_Track");
            track.transform.SetParent(_panelRoot.transform, false);
            RectTransform trt = track.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(0f, 1f);
            trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = new Vector2(20f, -33f);
            trt.sizeDelta = new Vector2(640f, 16f);

            Image trackImg = track.AddComponent<Image>();
            trackImg.sprite = _trackSprite;
            trackImg.color = Color.white;

            GameObject area = new GameObject("FillArea");
            area.transform.SetParent(track.transform, false);
            RectTransform art = area.AddComponent<RectTransform>();
            art.anchorMin = Vector2.zero;
            art.anchorMax = Vector2.one;
            art.offsetMin = new Vector2(2f, 2f);
            art.offsetMax = new Vector2(-2f, -2f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(area.transform, false);
            _fillRt = fill.AddComponent<RectTransform>();
            _fillRt.anchorMin = Vector2.zero;
            _fillRt.anchorMax = Vector2.one;
            _fillRt.offsetMin = Vector2.zero;
            _fillRt.offsetMax = Vector2.zero;
            _fillImg = fill.AddComponent<Image>();
            _fillImg.color = new Color(0.68f, 0.16f, 0.46f, 1f);

            _panelRoot.SetActive(false);
        }

        private static Text CreateLabel(Transform parent, string name, Font font, int fontSize, FontStyle style, Vector2 pos, Vector2 size, TextAnchor align, Color color)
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
            bool isRoboto = font != null && font.name.IndexOf("Roboto", System.StringComparison.OrdinalIgnoreCase) >= 0;
            t.fontStyle = isRoboto ? FontStyle.Normal : style;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.06f, 0.04f, 0.09f, 0.92f);
            sh.effectDistance = new Vector2(1.3f, -1.3f);
            return t;
        }

        private static Sprite BuildPlaqueSprite()
        {
            const int w = 68, h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outer = new Color32(34, 21, 12, 248);
            Color32 trimHi = new Color32(199, 154, 75, 250);
            Color32 trimSh = new Color32(125, 91, 52, 248);
            Color32 rivet = new Color32(255, 211, 105, 255);
            Color32 bgTop = new Color32(72, 46, 28, 236);
            Color32 bgBot = new Color32(52, 34, 20, 242);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if ((x == 0 || x == w - 1) && (y == 0 || y == h - 1)) { tex.SetPixel(x, y, clear); continue; }
                    if (x == 0 || x == w - 1 || y == 0 || y == h - 1) { tex.SetPixel(x, y, outer); continue; }
                    if (x == 1 || x == w - 2 || y == 1 || y == h - 2)
                    {
                        bool corner = (x <= 2 || x >= w - 3) && (y <= 2 || y >= h - 3);
                        tex.SetPixel(x, y, corner ? rivet : (y >= h - 2 || x == 1 ? trimHi : trimSh));
                        continue;
                    }
                    tex.SetPixel(x, y, y > h / 2 ? bgTop : bgBot);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite BuildTrackSprite()
        {
            const int w = 16, h = 8;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color32 border = new Color32(28, 17, 10, 250);
            Color32 bgTop = new Color32(32, 20, 12, 240);
            Color32 bgBot = new Color32(43, 28, 17, 240);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, (x == 0 || x == w - 1 || y == 0 || y == h - 1) ? border : (y >= h / 2 ? bgTop : bgBot));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        private static void DestroyRuntimeSprite(Sprite sp)
        {
            if (sp == null) return;
            if (sp.texture != null) Destroy(sp.texture);
            Destroy(sp);
        }
    }
}
