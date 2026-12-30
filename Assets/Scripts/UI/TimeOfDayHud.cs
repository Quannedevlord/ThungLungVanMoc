using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Compact medieval-fantasy pixel-styled clock badge in the top-right corner showing
    /// the current period icon (Sáng / Trưa / Chiều / Tối), Vietnamese label, HH:MM clock,
    /// and subtle F5-F8 / F9 quick-test hint. Auto-hides on non-cycle maps (Map1C / Map1D).
    /// </summary>
    [DisallowMultipleComponent]
    public class TimeOfDayHud : MonoBehaviour
    {
        private Canvas _canvas;
        private GameObject _panelRoot;
        private Image _iconImage;
        private Text _periodText;
        private Text _clockText;
        private Text _hintText;

        private Sprite[] _periodIcons;
        private TimePeriod _lastPeriod = (TimePeriod)(-1);
        private string _lastClock;
        private bool _lastPaused;

        private static readonly Color[] PeriodColors =
        {
            new Color(1.00f, 0.85f, 0.62f, 1f), // Sáng (Dawn warm gold-peach)
            new Color(1.00f, 0.96f, 0.72f, 1f), // Trưa (Sunlit cream-gold)
            new Color(1.00f, 0.64f, 0.36f, 1f), // Chiều (Golden sunset amber)
            new Color(0.72f, 0.85f, 1.00f, 1f), // Tối (Moonlit silver-blue)
        };

        private void Start()
        {
            if (!Application.isPlaying) return;
            BuildIcons();
            BuildHudCanvas();
            RefreshDisplay(force: true);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _panelRoot == null) return;
            RefreshDisplay(force: false);
        }

        private void OnDestroy()
        {
            if (_periodIcons != null)
            {
                for (int i = 0; i < _periodIcons.Length; i++)
                {
                    if (_periodIcons[i] != null)
                    {
                        if (_periodIcons[i].texture != null) Destroy(_periodIcons[i].texture);
                        Destroy(_periodIcons[i]);
                    }
                }
            }
        }

        private void RefreshDisplay(bool force)
        {
            GameTimeOfDayManager mgr = GameTimeOfDayManager.Instance;
            bool visible = mgr != null && mgr.IsActiveOnCurrentScene && !EscMenuHud.IsMenuOpen && !SaveSlotMenuHud.IsMenuOpen && !SwordPullCutsceneController.IsPlaying && !IntroCutsceneController.IsPlaying && !Map1BSwordGladeController.IsPlayingEruptionCutscene && !ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying && !ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.IsPlayingCutscene && !ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.IsPlaying && !ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying && GameSettingsManager.ShowClockHud;
            if (_panelRoot.activeSelf != visible)
                _panelRoot.SetActive(visible);
            if (!visible) return;

            TimePeriod period = mgr.CurrentPeriod;
            string clock = mgr.FormattedClock;
            bool paused = mgr.IsPaused;

            if (force || period != _lastPeriod)
            {
                _lastPeriod = period;
                int idx = (int)period;
                if (_iconImage != null && _periodIcons != null && idx >= 0 && idx < _periodIcons.Length)
                    _iconImage.sprite = _periodIcons[idx];
                if (_periodText != null)
                {
                    _periodText.text = mgr.CurrentPeriodVietnamese;
                    _periodText.color = PeriodColors[idx];
                }
            }

            if (force || clock != _lastClock)
            {
                _lastClock = clock;
                if (_clockText != null) _clockText.text = clock;
            }

            if (force || paused != _lastPaused)
            {
                _lastPaused = paused;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (_hintText != null)
                    _hintText.text = paused ? "Tạm dừng · F9 tiếp tục" : "F5-F8 đổi giờ · F9 dừng";
#endif
            }
        }

        private void BuildHudCanvas()
        {
            GameObject canvasGo = new GameObject("TimeOfDay_HUD_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 50;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Outer medieval dark iron & oak plaque in top-right corner
            _panelRoot = new GameObject("TimeOfDay_Badge");
            _panelRoot.transform.SetParent(canvasGo.transform, false);
            RectTransform rt = _panelRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -20f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            rt.sizeDelta = new Vector2(252f, 74f);
#else
            rt.sizeDelta = new Vector2(252f, 56f);
#endif

            Image frameImg = _panelRoot.AddComponent<Image>();
            frameImg.sprite = BuildMedievalBadgeSprite();
            frameImg.type = Image.Type.Simple;
            frameImg.color = Color.white;

            // Crisp 16x16 pixel period icon on left
            GameObject iconGo = new GameObject("Period_Icon");
            iconGo.transform.SetParent(_panelRoot.transform, false);
            RectTransform irt = iconGo.AddComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 0.5f);
            irt.anchorMax = new Vector2(0f, 0.5f);
            irt.pivot = new Vector2(0f, 0.5f);
            irt.anchoredPosition = new Vector2(14f, 2f);
            irt.sizeDelta = new Vector2(44f, 44f);
            _iconImage = iconGo.AddComponent<Image>();
            _iconImage.preserveAspect = true;

            Font displayFont = GameFontProvider.DisplayFont;
            Font uiBoldFont = GameFontProvider.UiBoldFont;
            Font uiBodyFont = GameFontProvider.UiBodyFont;

            // Vietnamese Period Title ("Sáng", "Trưa", "Chiều", "Tối") in crisp Roboto Black
            _periodText = CreateLabel(_panelRoot.transform, "Period_Label", displayFont, 23, FontStyle.Normal,
                new Vector2(66f, -9f), new Vector2(108f, 32f), TextAnchor.MiddleLeft, Color.white, 0f, 0f, usePixelSpacing: false);

            // HH:MM Clock in razor-sharp Roboto Bold
            _clockText = CreateLabel(_panelRoot.transform, "Clock_Label", uiBoldFont, 20, FontStyle.Normal,
                new Vector2(162f, -9f), new Vector2(78f, 32f), TextAnchor.MiddleRight, new Color(0.97f, 0.94f, 0.86f, 1f), 0f, 0f, usePixelSpacing: false);

            // Crisp readable hotkey hint line strictly in Editor / Development builds
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _hintText = CreateLabel(_panelRoot.transform, "Hint_Label", uiBodyFont, 14, FontStyle.Normal,
                new Vector2(66f, -43f), new Vector2(178f, 20f), TextAnchor.MiddleLeft, new Color(0.88f, 0.86f, 0.82f, 0.96f), 0f, 0f, usePixelSpacing: false);
#else
            _hintText = null;
#endif
        }

        private static Text CreateLabel(
            Transform parent, string name, Font font, int fontSize, FontStyle style,
            Vector2 anchoredPos, Vector2 size, TextAnchor align, Color color,
            float charSpacing = 1.4f, float wordSpacing = 3.5f, bool usePixelSpacing = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            CrispUiText t = go.AddComponent<CrispUiText>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            if (usePixelSpacing && (charSpacing > 0.01f || wordSpacing > 0.01f))
            {
                PixelTextSpacing sp = go.AddComponent<PixelTextSpacing>();
                sp.Configure(charSpacing, wordSpacing);
            }

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.05f, 0.03f, 0.08f, 0.92f);
            sh.effectDistance = new Vector2(1.3f, -1.3f);
            return t;
        }

        private static Sprite BuildMedievalBadgeSprite()
        {
            int w = 64, h = 20;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outIron = new Color32(34, 26, 36, 245);
            Color32 trimHi = new Color32(148, 118, 86, 245);
            Color32 trimSh = new Color32(92, 68, 52, 245);
            Color32 rivet = new Color32(226, 188, 102, 255);
            Color32 bgTop = new Color32(34, 30, 44, 214);
            Color32 bgBot = new Color32(22, 20, 32, 224);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool cornerCut = (x == 0 || x == w - 1) && (y == 0 || y == h - 1);
                    if (cornerCut) { tex.SetPixel(x, y, clear); continue; }

                    bool isOuter = x == 0 || x == w - 1 || y == 0 || y == h - 1
                                || ((x == 1 || x == w - 2) && (y == 1 || y == h - 2));
                    if (isOuter) { tex.SetPixel(x, y, outIron); continue; }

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

        private void BuildIcons()
        {
            _periodIcons = new Sprite[4];
            _periodIcons[(int)TimePeriod.Sang] = MakeIconSprite(0);
            _periodIcons[(int)TimePeriod.Trua] = MakeIconSprite(1);
            _periodIcons[(int)TimePeriod.Chieu] = MakeIconSprite(2);
            _periodIcons[(int)TimePeriod.Toi] = MakeIconSprite(3);
        }

        private static Sprite MakeIconSprite(int mode)
        {
            const int s = 16;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            if (mode == 0)
            {
                // Sáng: rising warm peach-gold sun above green-blue dawn horizon
                Color sunHi = new Color(1.0f, 0.94f, 0.64f, 1f);
                Color sunMd = new Color(1.0f, 0.74f, 0.42f, 1f);
                Color horizon = new Color(0.46f, 0.66f, 0.56f, 1f);
                for (int y = 5; y < 14; y++)
                {
                    for (int x = 2; x < 14; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 5.5f));
                        if (d <= 3.6f) tex.SetPixel(x, y, d < 2.2f ? sunHi : sunMd);
                    }
                }
                // Rays
                tex.SetPixel(7, 12, sunHi); tex.SetPixel(8, 12, sunHi);
                tex.SetPixel(3, 10, sunMd); tex.SetPixel(12, 10, sunMd);
                tex.SetPixel(2, 7, sunMd); tex.SetPixel(13, 7, sunMd);
                for (int x = 2; x <= 13; x++) { tex.SetPixel(x, 4, horizon); tex.SetPixel(x, 3, new Color(0.28f, 0.44f, 0.46f, 1f)); }
            }
            else if (mode == 1)
            {
                // Trưa: bright full golden sun with 8 crisp pixel rays
                Color core = new Color(1.0f, 0.98f, 0.74f, 1f);
                Color mid = new Color(1.0f, 0.84f, 0.34f, 1f);
                Color rim = new Color(0.96f, 0.66f, 0.22f, 1f);
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f));
                        if (d <= 3.9f) tex.SetPixel(x, y, d < 2.2f ? core : (d < 3.2f ? mid : rim));
                    }
                }
                int[,] rays = { {7,13},{8,13},{7,14},{7,2},{8,2},{7,1},{2,7},{2,8},{1,7},{13,7},{13,8},{14,7},{3,12},{12,12},{3,3},{12,3} };
                for (int i = 0; i < rays.GetLength(0); i++) tex.SetPixel(rays[i, 0], rays[i, 1], mid);
            }
            else if (mode == 2)
            {
                // Chiều: rich amber-crimson sunset sun dipping over indigo-violet dusk waves
                Color hi = new Color(1.0f, 0.82f, 0.42f, 1f);
                Color md = new Color(0.96f, 0.48f, 0.26f, 1f);
                Color water = new Color(0.36f, 0.30f, 0.56f, 1f);
                Color refl = new Color(1.0f, 0.68f, 0.34f, 1f);
                for (int y = 5; y < 14; y++)
                {
                    for (int x = 2; x < 14; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 6.2f));
                        if (d <= 4.1f) tex.SetPixel(x, y, y > 8 ? hi : md);
                    }
                }
                for (int x = 2; x <= 13; x++) { tex.SetPixel(x, 4, water); tex.SetPixel(x, 3, water); tex.SetPixel(x, 2, water); }
                for (int x = 5; x <= 10; x++) tex.SetPixel(x, 4, refl);
                for (int x = 6; x <= 9; x++) tex.SetPixel(x, 2, refl);
            }
            else
            {
                // Tối: glowing silver-gold crescent moon + 3 tiny pixel stars
                Color moonHi = new Color(0.96f, 0.98f, 1.0f, 1f);
                Color moonMd = new Color(0.76f, 0.86f, 1.0f, 1f);
                Color star = new Color(1.0f, 0.96f, 0.72f, 1f);
                for (int y = 2; y < 14; y++)
                {
                    for (int x = 2; x < 14; x++)
                    {
                        float d1 = Vector2.Distance(new Vector2(x, y), new Vector2(7.2f, 7.6f));
                        float d2 = Vector2.Distance(new Vector2(x, y), new Vector2(9.6f, 9.0f));
                        if (d1 <= 4.6f && d2 > 3.8f)
                            tex.SetPixel(x, y, d1 < 3.4f ? moonHi : moonMd);
                    }
                }
                tex.SetPixel(12, 12, star);
                tex.SetPixel(13, 8, moonHi);
                tex.SetPixel(10, 13, moonMd);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
