using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Minimal medieval-fantasy pixel-styled player status HUD in the top-left corner,
    /// matching TimeOfDayHud's iron &amp; oak plaque palette, pixel borders, and font.
    /// Self-bootstraps via RuntimeInitializeOnLoadMethod (no manual Canvas setup needed)
    /// and persists across scene loads without duplicates.
    /// Displays: Level ("Lv X" / "Lv 30 MAX"), HP bar (red), Stamina bar (green/yellow + denied/exhaust flash),
    /// and thin EXP bar (blue -> full gold "MAX" at level cap).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerStatusHud : MonoBehaviour
    {
        private static PlayerStatusHud _instance;

        private Canvas _canvas;
        private Text _levelText;
        private Text _hpText;
        private Text _expMaxText;
        private RectTransform _hpFillRt;
        private RectTransform _staminaFillRt;
        private RectTransform _expFillRt;
        private Image _hpFillImg;
        private Image _staminaFillImg;
        private Image _expFillImg;

        private Sprite _plaqueSprite;
        private Sprite _trackSprite;

        private float _staminaFlashTimer;
        private int _lastLevel = -1;
        private bool _lastMaxLevel;
        private int _lastHp = -1;
        private int _lastMaxHp = -1;
        private int _lastExp = -1;
        private int _lastExpNeeded = -1;

        private static readonly Color HpColor = new Color(0.84f, 0.22f, 0.25f, 1f);
        private static readonly Color StaminaHealthyColor = new Color(0.28f, 0.78f, 0.42f, 1f);
        private static readonly Color StaminaLowColor = new Color(0.91f, 0.73f, 0.27f, 1f);
        private static readonly Color StaminaExhaustColor = new Color(0.86f, 0.34f, 0.18f, 1f);
        private static readonly Color StaminaDeniedFlashColor = new Color(1.00f, 0.22f, 0.18f, 1f);
        private static readonly Color ExpColor = new Color(0.26f, 0.66f, 0.96f, 1f);
        private static readonly Color ExpMaxGoldColor = new Color(0.97f, 0.79f, 0.28f, 1f);
        private static readonly Color LevelNormalColor = new Color(0.98f, 0.94f, 0.82f, 1f);
        private static readonly Color LevelMaxColor = new Color(1.00f, 0.85f, 0.38f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_instance != null) return;

            PlayerStatusHud existing = FindFirstObjectByType<PlayerStatusHud>();
            if (existing != null)
            {
                _instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                return;
            }

            GameObject go = new GameObject("[PlayerStatusHud]");
            _instance = go.AddComponent<PlayerStatusHud>();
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
            if (transform.parent != null)
                transform.SetParent(null, worldPositionStays: true);
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            BuildHudCanvas();
            PlayerProgressState.Instance.OnStaminaDenied += HandleStaminaDenied;
            PlayerProgressState.Instance.OnStatsChanged += HandleStatsChanged;
            RefreshDisplay(force: true);
        }

        private void OnDestroy()
        {
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnStaminaDenied -= HandleStaminaDenied;
                PlayerProgressState.Instance.OnStatsChanged -= HandleStatsChanged;
            }

            if (_instance == this) _instance = null;
            DestroyRuntimeSprite(_plaqueSprite);
            DestroyRuntimeSprite(_trackSprite);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _canvas == null) return;
            if (_staminaFlashTimer > 0f)
                _staminaFlashTimer = Mathf.Max(0f, _staminaFlashTimer - Time.unscaledDeltaTime);
            RefreshDisplay(force: false);
        }

        private void HandleStaminaDenied()
        {
            _staminaFlashTimer = 0.36f;
        }

        private void HandleStatsChanged()
        {
            RefreshDisplay(force: false);
        }

        private void RefreshDisplay(bool force)
        {
            PlayerProgressState stats = PlayerProgressState.Instance;
            if (stats == null || _hpFillRt == null || _staminaFillRt == null || _expFillRt == null) return;

            bool isMax = stats.IsMaxLevel;
            int lvl = stats.Level;
            int hp = stats.CurrentHp;
            int maxHp = stats.MaxHP;
            int exp = stats.CurrentExp;
            int expNeeded = stats.ExpToNextLevel;

            bool maxLevelChanged = isMax != _lastMaxLevel;
            if (force || lvl != _lastLevel || maxLevelChanged)
            {
                _lastLevel = lvl;
                _lastMaxLevel = isMax;
                if (_levelText != null)
                {
                    _levelText.text = isMax ? $"Lv {lvl} MAX" : $"Lv {lvl}";
                    _levelText.color = isMax ? LevelMaxColor : LevelNormalColor;
                }
            }

            if (force || hp != _lastHp || maxHp != _lastMaxHp)
            {
                _lastHp = hp;
                _lastMaxHp = maxHp;
                float hpRatio = maxHp > 0 ? Mathf.Clamp01((float)hp / maxHp) : 0f;
                SetBarFill(_hpFillRt, hpRatio);
                if (_hpText != null)
                    _hpText.text = $"{hp}/{maxHp}";
            }

            float stRatio = stats.MaxStamina > 0f ? Mathf.Clamp01(stats.CurrentStamina / stats.MaxStamina) : 0f;
            SetBarFill(_staminaFillRt, stRatio);
            if (_staminaFillImg != null)
            {
                Color baseCol = stats.IsExhausted
                    ? Color.Lerp(StaminaExhaustColor, StaminaLowColor, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 10f))
                    : (stRatio < 0.35f ? StaminaLowColor : StaminaHealthyColor);

                if (_staminaFlashTimer > 0f)
                {
                    float flashT = Mathf.Clamp01(_staminaFlashTimer / 0.36f);
                    baseCol = Color.Lerp(baseCol, StaminaDeniedFlashColor, flashT);
                }
                _staminaFillImg.color = baseCol;
            }

            if (force || exp != _lastExp || expNeeded != _lastExpNeeded || maxLevelChanged)
            {
                _lastExp = exp;
                _lastExpNeeded = expNeeded;
                if (isMax)
                {
                    SetBarFill(_expFillRt, 1f);
                    if (_expFillImg != null) _expFillImg.color = ExpMaxGoldColor;
                    if (_expMaxText != null) _expMaxText.gameObject.SetActive(true);
                }
                else
                {
                    float expRatio = expNeeded > 0 ? Mathf.Clamp01((float)exp / expNeeded) : 0f;
                    SetBarFill(_expFillRt, expRatio);
                    if (_expFillImg != null) _expFillImg.color = ExpColor;
                    if (_expMaxText != null) _expMaxText.gameObject.SetActive(false);
                }
            }
        }

        private static void SetBarFill(RectTransform fillRt, float normalized)
        {
            fillRt.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
        }

        private void BuildHudCanvas()
        {
            GameObject canvasGo = new GameObject("PlayerStatus_HUD_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 52;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _plaqueSprite = BuildMedievalPlaqueSprite();
            _trackSprite = BuildBarTrackSprite();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Top-left medieval iron & oak badge (matching TimeOfDayHud style; strictly clear of top-right clock)
            GameObject panel = new GameObject("PlayerStatus_Badge");
            panel.transform.SetParent(canvasGo.transform, false);
            RectTransform prt = panel.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0f, 1f);
            prt.anchorMax = new Vector2(0f, 1f);
            prt.pivot = new Vector2(0f, 1f);
            prt.anchoredPosition = new Vector2(24f, -20f);
            prt.sizeDelta = new Vector2(296f, 88f);

            Image frameImg = panel.AddComponent<Image>();
            frameImg.sprite = _plaqueSprite;
            frameImg.type = Image.Type.Simple;
            frameImg.color = Color.white;

            // Level Label ("Lv X" / "Lv 30 MAX")
            _levelText = CreateLabel(panel.transform, "Level_Label", font, 20, FontStyle.Bold,
                new Vector2(16f, -9f), new Vector2(150f, 24f), TextAnchor.MiddleLeft, LevelNormalColor);

            // HP Readout Label on top-right of plaque header
            _hpText = CreateLabel(panel.transform, "HP_Text", font, 16, FontStyle.Bold,
                new Vector2(152f, -10f), new Vector2(128f, 22f), TextAnchor.MiddleRight, new Color(0.97f, 0.90f, 0.88f, 1f));

            // 1. HP Bar (red)
            _hpFillRt = CreateBar(panel.transform, "HP_Bar", new Vector2(16f, -36f), new Vector2(264f, 18f), HpColor, out _hpFillImg);

            // 2. Stamina Bar (thinner, green/yellow)
            _staminaFillRt = CreateBar(panel.transform, "Stamina_Bar", new Vector2(16f, -58f), new Vector2(264f, 11f), StaminaHealthyColor, out _staminaFillImg);

            // 3. EXP Bar (thin blue bar underneath; gold + MAX at cap)
            _expFillRt = CreateBar(panel.transform, "EXP_Bar", new Vector2(16f, -73f), new Vector2(264f, 7f), ExpColor, out _expFillImg);

            _expMaxText = CreateLabel(panel.transform, "EXP_Max_Label", font, 11, FontStyle.Bold,
                new Vector2(236f, -71f), new Vector2(44f, 11f), TextAnchor.MiddleRight, new Color(0.18f, 0.12f, 0.04f, 0.95f));
            _expMaxText.text = "MAX";
            Outline maxOl = _expMaxText.GetComponent<Outline>();
            if (maxOl != null)
            {
                maxOl.effectColor = new Color(1.0f, 0.94f, 0.72f, 0.85f);
                maxOl.effectDistance = new Vector2(0.8f, -0.8f);
            }
            _expMaxText.gameObject.SetActive(false);
        }

        private RectTransform CreateBar(
            Transform parent, string name, Vector2 topLeftPos, Vector2 size, Color fillColor, out Image fillImg)
        {
            GameObject trackGo = new GameObject(name + "_Track");
            trackGo.transform.SetParent(parent, false);
            RectTransform trt = trackGo.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(0f, 1f);
            trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = topLeftPos;
            trt.sizeDelta = size;

            Image trackImg = trackGo.AddComponent<Image>();
            trackImg.sprite = _trackSprite;
            trackImg.color = Color.white;

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(trackGo.transform, false);
            RectTransform areaRt = fillArea.AddComponent<RectTransform>();
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = new Vector2(2f, 2f);
            areaRt.offsetMax = new Vector2(-2f, -2f);

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            fillImg = fillGo.AddComponent<Image>();
            fillImg.color = fillColor;
            return fillRt;
        }

        private static Text CreateLabel(
            Transform parent, string name, Font font, int fontSize, FontStyle style,
            Vector2 anchoredPos, Vector2 size, TextAnchor align, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(0.08f, 0.06f, 0.10f, 0.90f);
            ol.effectDistance = new Vector2(1.4f, -1.4f);
            return t;
        }

        private static Sprite BuildMedievalPlaqueSprite()
        {
            const int w = 74, h = 22;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outWood = new Color32(34, 21, 12, 248);     // deep espresso wood outline
            Color32 trimHi = new Color32(199, 154, 75, 250);    // warm antique gold/bronze (#C79A4B)
            Color32 trimSh = new Color32(125, 91, 52, 248);     // warm tan bronze (#7D5B34)
            Color32 rivet = new Color32(255, 211, 105, 255);    // amber gold corner rivet (#FFD369)
            Color32 bgTop = new Color32(78, 51, 30, 232);       // warm chestnut wood (#4E331E)
            Color32 bgBot = new Color32(58, 38, 22, 238);       // dark chestnut wood (#3A2616)

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool cornerCut = (x == 0 || x == w - 1) && (y == 0 || y == h - 1);
                    if (cornerCut) { tex.SetPixel(x, y, clear); continue; }

                    bool isOuter = x == 0 || x == w - 1 || y == 0 || y == h - 1
                                || ((x == 1 || x == w - 2) && (y == 1 || y == h - 2));
                    if (isOuter) { tex.SetPixel(x, y, outWood); continue; }

                    bool isTrim = x == 1 || x == w - 2 || y == 1 || y == h - 2;
                    if (isTrim)
                    {
                        bool isCornerRivet = (x <= 2 || x >= w - 3) && (y <= 2 || y >= h - 3);
                        tex.SetPixel(x, y, isCornerRivet ? rivet : (y >= h - 2 || x == 1 ? trimHi : trimSh));
                        continue;
                    }

                    tex.SetPixel(x, y, y > h / 2 ? bgTop : bgBot);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite BuildBarTrackSprite()
        {
            const int w = 16, h = 8;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 border = new Color32(28, 17, 10, 248);
            Color32 bgTop = new Color32(34, 22, 13, 240);
            Color32 bgBot = new Color32(43, 28, 17, 240);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool isBorder = x == 0 || x == w - 1 || y == 0 || y == h - 1;
                    tex.SetPixel(x, y, isBorder ? border : (y >= h / 2 ? bgTop : bgBot));
                }
            }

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
