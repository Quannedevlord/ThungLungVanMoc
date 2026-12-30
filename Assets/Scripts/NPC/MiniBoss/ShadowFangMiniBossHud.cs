using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems.MiniBoss
{
    /// <summary>
    /// Top-center Mini-Boss HP bar (sortingOrder = 56) featuring portrait, "Chiến Lang Hắc Sương"
    /// / "Tinh Anh Ẩn", smooth HP fill + trailing white-gold damage bar, and Phase 2 violet glow accent.
    /// UGUI + GameFontProvider only (zero TextMeshPro).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShadowFangMiniBossHud : MonoBehaviour
    {
        private Canvas _canvas;
        private CanvasGroup _group;
        private Image _portraitImg;
        private Image _frameBorderImg;
        private Image _hpFill;
        private Image _trailFill;
        private Text _nameTxt;
        private Text _subTxt;
        private Text _hpNumTxt;

        private float _targetRatio = 1f;
        private float _displayRatio = 1f;
        private float _trailRatio = 1f;
        private float _alpha;
        private bool _visible;
        private bool _phase2;

        private static Sprite _whiteSp;

        public void Show(Sprite portrait, string bossName, string subtitle, float hpRatio, int curHp, int maxHp, bool isPhase2)
        {
            BuildUiIfNeeded();
            if (_portraitImg != null && portrait != null) _portraitImg.sprite = portrait;
            if (_nameTxt != null) _nameTxt.text = bossName;
            if (_subTxt != null) _subTxt.text = subtitle;
            UpdateHp(hpRatio, curHp, maxHp, isPhase2);
            _visible = true;
        }

        public void UpdateHp(float hpRatio, int curHp, int maxHp, bool isPhase2)
        {
            _targetRatio = Mathf.Clamp01(hpRatio);
            _phase2 = isPhase2;
            if (_hpNumTxt != null) _hpNumTxt.text = $"{Mathf.Max(0, curHp)} / {Mathf.Max(1, maxHp)}";
            if (_hpFill != null)
            {
                _hpFill.color = _phase2
                    ? new Color(0.68f, 0.30f, 0.94f, 1f)
                    : new Color(0.76f, 0.24f, 0.38f, 1f);
            }
            if (_frameBorderImg != null)
            {
                _frameBorderImg.color = _phase2
                    ? new Color(0.78f, 0.44f, 1.0f, 0.96f)
                    : new Color(0.84f, 0.68f, 0.38f, 0.94f);
            }
        }

        public void Hide()
        {
            _visible = false;
        }

        private void Update()
        {
            if (_group == null) return;
            float dt = Time.unscaledDeltaTime;
            float targetA = _visible ? 1f : 0f;
            _alpha = Mathf.MoveTowards(_alpha, targetA, dt * (_visible ? 5f : 2.8f));
            _group.alpha = _alpha;
            if (_canvas != null) _canvas.enabled = _alpha > 0.01f;

            _displayRatio = Mathf.Lerp(_displayRatio, _targetRatio, 1f - Mathf.Exp(-14f * dt));
            if (_trailRatio > _displayRatio)
                _trailRatio = Mathf.MoveTowards(_trailRatio, _displayRatio, dt * 0.42f);
            else
                _trailRatio = _displayRatio;

            if (_hpFill != null) _hpFill.fillAmount = _displayRatio;
            if (_trailFill != null) _trailFill.fillAmount = _trailRatio;
        }

        private void BuildUiIfNeeded()
        {
            if (_canvas != null) return;
            if (_whiteSp == null)
            {
                Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                t.filterMode = FilterMode.Point;
                t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                t.Apply();
                _whiteSp = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            }

            GameObject go = new GameObject("ShadowFang_MiniBoss_HUD");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 56;
            _canvas.pixelPerfect = true;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _group = go.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;

            // Root container top-center
            GameObject root = MakePanel(go.transform, "Root", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(720f, 90f), new Color(0.11f, 0.08f, 0.14f, 0.92f));
            _frameBorderImg = MakePanel(root.transform, "Border", new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(4f, 4f), new Color(0.84f, 0.68f, 0.38f, 0.94f)).GetComponent<Image>();
            _frameBorderImg.transform.SetAsFirstSibling();

            // Portrait slot left
            GameObject pBg = MakePanel(root.transform, "PortraitBg", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(74f, 74f), new Color(0.11f, 0.08f, 0.14f, 1f));
            GameObject pGo = new GameObject("Portrait");
            pGo.transform.SetParent(pBg.transform, false);
            RectTransform prt = pGo.AddComponent<RectTransform>();
            prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
            prt.offsetMin = new Vector2(2f, 2f); prt.offsetMax = new Vector2(-2f, -2f);
            _portraitImg = pGo.AddComponent<Image>();
            _portraitImg.preserveAspect = true;
            _portraitImg.raycastTarget = false;

            // Title & subtitle
            _nameTxt = MakeText(root.transform, "Name", new Vector2(96f, 22f), new Vector2(440f, 30f), 22, FontStyle.Bold, new Color(0.97f, 0.92f, 0.80f, 1f), TextAnchor.MiddleLeft);
            _subTxt = MakeText(root.transform, "Sub", new Vector2(96f, 1f), new Vector2(360f, 20f), 14, FontStyle.Normal, new Color(0.80f, 0.62f, 0.96f, 1f), TextAnchor.MiddleLeft);
            _hpNumTxt = MakeText(root.transform, "HpNum", new Vector2(540f, 22f), new Vector2(160f, 24f), 15, FontStyle.Bold, new Color(0.94f, 0.88f, 0.78f, 1f), TextAnchor.MiddleRight);

            // HP track
            GameObject track = MakePanel(root.transform, "HpTrack", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(46f, 20f), new Vector2(-112f, 18f), new Color(0.06f, 0.04f, 0.08f, 0.96f));
            RectTransform trt = track.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0f); trt.anchorMax = new Vector2(1f, 0f);
            trt.offsetMin = new Vector2(96f, 14f); trt.offsetMax = new Vector2(-20f, 32f);

            _trailFill = MakeFillBar(track.transform, "Trail", new Color(0.98f, 0.90f, 0.62f, 0.85f));
            _hpFill = MakeFillBar(track.transform, "Fill", new Color(0.76f, 0.24f, 0.38f, 1f));
        }

        private static GameObject MakePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = _whiteSp;
            img.color = col;
            img.raycastTarget = false;
            return go;
        }

        private static Image MakeFillBar(Transform parent, string name, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2f, 2f); rt.offsetMax = new Vector2(-2f, -2f);
            Image img = go.AddComponent<Image>();
            img.sprite = _whiteSp;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            img.fillAmount = 1f;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private static Text MakeText(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color col, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f); rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            Text t = go.AddComponent<Text>();
            t.font = GameFontProvider.UiBoldFont;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }
    }
}
