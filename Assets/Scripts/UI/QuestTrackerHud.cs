using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Compact on-screen medieval RPG Quest Tracker docked below TimeOfDayHud (top-right):
    /// - Shows ONLY the current active step of the tracked quest ("Bước X/Y") rather than a long list
    ///   (the full multi-step objective list remains visible inside ESC -> Nhiệm Vụ)
    /// - Includes a tactile minimize/expand button so players can collapse the tracker into a tiny pill
    /// - Auto-hides on MainMenu, while ESC Menu, DialogueBoxHud, or SaveSlotMenuHud is open
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class QuestTrackerHud : MonoBehaviour
    {
        private static QuestTrackerHud _instance;

        private Canvas _canvas;
        private GameObject _rootHolder;
        private RectTransform _rootRt;

        // Expanded card UI
        private GameObject _expandedPanel;
        private RectTransform _expandedRt;
        private Text _headerTagText;
        private Text _titleText;
        private Text _stepText;
        private RectTransform _stepTextRt;
        private Button _minimizeBtn;

        // Collapsed compact pill UI
        private GameObject _collapsedPill;
        private RectTransform _collapsedRt;
        private Text _collapsedLabelText;
        private Button _expandBtn;

        // Runtime sprites owned by this HUD
        private Sprite _panelSprite;
        private Sprite _pillSprite;
        private Sprite _toggleBtnSprite;

        private bool _isCollapsed;
        private bool _dirty = true;
        private string _lastSceneName;
        private bool _lastClockVisible;

        public static QuestTrackerHud Instance => _instance;
        public static bool IsCollapsed => _instance != null && _instance._isCollapsed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_instance != null) return;
            QuestTrackerHud existing = FindFirstObjectByType<QuestTrackerHud>();
            if (existing != null)
            {
                _instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                return;
            }
            GameObject go = new GameObject("[QuestTrackerHud]");
            _instance = go.AddComponent<QuestTrackerHud>();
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
            EnsureEventSystem();
            BuildCanvas();
            QuestSystem.Instance.OnQuestsChanged += MarkDirty;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            MarkDirty();
        }

        private void OnDestroy()
        {
            if (QuestSystem.HasInstance) QuestSystem.Instance.OnQuestsChanged -= MarkDirty;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_instance == this) _instance = null;
            DestroyOwnedSprite(_panelSprite);
            DestroyOwnedSprite(_pillSprite);
            DestroyOwnedSprite(_toggleBtnSprite);
        }

        public static void SetCollapsed(bool collapsed, bool playSfx = false)
        {
            if (_instance == null) return;
            if (_instance._isCollapsed == collapsed) return;
            _instance._isCollapsed = collapsed;
            _instance.ApplyCollapsedVisual();
            if (playSfx) GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
        }

        public static void ToggleCollapsed(bool playSfx = true)
        {
            if (_instance == null) return;
            SetCollapsed(!_instance._isCollapsed, playSfx);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _lastSceneName = scene.name;
            MarkDirty();
        }

        private void MarkDirty()
        {
            _dirty = true;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _rootHolder == null) return;

            string scene = SceneManager.GetActiveScene().name;
            bool onGameplay = GameSaveSystem.IsGameplayScene(scene);
            bool hideForOverlay = EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying;

            QuestEntryData tracked = QuestSystem.HasInstance ? QuestSystem.Instance.GetPrimaryTrackedQuest() : null;
            bool showStarterHint = tracked == null &&
                                   string.Equals(scene, "Map1A_MocKhe", System.StringComparison.OrdinalIgnoreCase) &&
                                   (!QuestSystem.HasInstance || !QuestSystem.Instance.IsQuestCompleted(QuestSystem.QuestCh1TempleBoss));

            bool visible = onGameplay && !hideForOverlay && (tracked != null || showStarterHint);
            if (_rootHolder.activeSelf != visible) _rootHolder.SetActive(visible);
            if (!visible) return;

            GameTimeOfDayManager tod = GameTimeOfDayManager.Instance;
            bool clockShowing = tod != null && tod.IsActiveOnCurrentScene && GameSettingsManager.ShowClockHud;
            if (clockShowing != _lastClockVisible || scene != _lastSceneName)
            {
                _lastClockVisible = clockShowing;
                _lastSceneName = scene;
                _rootRt.anchoredPosition = new Vector2(-24f, clockShowing ? -108f : -22f);
            }

            if (_dirty)
            {
                _dirty = false;
                RebuildContent(tracked, showStarterHint);
            }
        }

        private void RebuildContent(QuestEntryData quest, bool starterHint)
        {
            if (quest == null && starterHint)
            {
                _headerTagText.text = "NHIỆM VỤ CHÍNH · CHƯƠNG 1";
                _titleText.text = "Ngôi Làng Bị Lãng Quên";
                SetStepText("◆ Nói chuyện với Trưởng làng Elen ở Quảng Trường [E]", isTurnInStep: false);
                _collapsedLabelText.text = "◆ Nhiệm vụ (Mới)   +";
                ApplyCollapsedVisual();
                return;
            }

            if (quest == null) return;

            int totalSteps = quest.objectives != null ? quest.objectives.Count : 0;
            int activeIdx = -1;
            for (int i = 0; i < totalSteps; i++)
            {
                QuestObjectiveData obj = quest.objectives[i];
                if (obj != null && !obj.completed)
                {
                    activeIdx = i;
                    break;
                }
            }

            string catPrefix = quest.category == QuestCategory.MainCombat
                ? "NHIỆM VỤ CHÍNH"
                : "NHIỆM VỤ PHỤ";

            _titleText.text = quest.title;

            if (totalSteps == 0 || activeIdx < 0)
            {
                _headerTagText.text = $"{catPrefix} · HOÀN TẤT";
                SetStepText("✓ Nhiệm vụ đã hoàn thành", isTurnInStep: true);
                _collapsedLabelText.text = "✓ Nhiệm vụ   +";
                ApplyCollapsedVisual();
                return;
            }

            QuestObjectiveData currentObj = quest.objectives[activeIdx];
            bool isTurnIn = totalSteps > 1 && activeIdx == totalSteps - 1;
            int stepNumber = activeIdx + 1;

            _headerTagText.text = isTurnIn
                ? $"{catPrefix} · BƯỚC {stepNumber}/{totalSteps} (TRẢ NV)"
                : $"{catPrefix} · BƯỚC {stepNumber}/{totalSteps}";

            string prefix = isTurnIn ? "★" : "◆";
            string counter = currentObj.required > 1 ? $" ({currentObj.current}/{currentObj.required})" : string.Empty;
            SetStepText($"{prefix} {currentObj.description}{counter}", isTurnInStep: isTurnIn);

            _collapsedLabelText.text = isTurnIn
                ? $"★ Nhiệm vụ ({stepNumber}/{totalSteps})   +"
                : $"◆ Nhiệm vụ ({stepNumber}/{totalSteps})   +";

            ApplyCollapsedVisual();
        }

        private void SetStepText(string text, bool isTurnInStep)
        {
            _stepText.text = text;
            _stepText.color = isTurnInStep
                ? new Color(1.00f, 0.88f, 0.48f, 1f)
                : new Color(0.96f, 0.94f, 0.88f, 1f);

            // Dynamically fit 1-line vs 2-line wrapped active step so the tracker stays ultra-compact
            int approxLines = text.Length > 40 ? 2 : 1;
            float stepHeight = approxLines == 1 ? 26f : 48f;
            _stepTextRt.sizeDelta = new Vector2(336f, stepHeight);
            _expandedRt.sizeDelta = new Vector2(368f, 76f + stepHeight);
        }

        private void ApplyCollapsedVisual()
        {
            if (_expandedPanel != null) _expandedPanel.SetActive(!_isCollapsed);
            if (_collapsedPill != null) _collapsedPill.SetActive(_isCollapsed);
        }

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("QuestTracker_HUD_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 49;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _panelSprite = BuildFramedSprite(96, 48, new Color(0.11f, 0.08f, 0.07f, 0.86f), new Color(0.76f, 0.58f, 0.29f, 0.96f));
            _pillSprite = BuildFramedSprite(64, 24, new Color(0.12f, 0.09f, 0.07f, 0.90f), new Color(0.84f, 0.66f, 0.34f, 0.98f));
            _toggleBtnSprite = BuildFramedSprite(24, 24, new Color(0.22f, 0.16f, 0.11f, 0.96f), new Color(0.84f, 0.66f, 0.34f, 0.98f));

            _rootHolder = new GameObject("QuestTracker_Root", typeof(RectTransform));
            _rootHolder.transform.SetParent(canvasGo.transform, false);
            _rootRt = (RectTransform)_rootHolder.transform;
            _rootRt.anchorMin = new Vector2(1f, 1f);
            _rootRt.anchorMax = new Vector2(1f, 1f);
            _rootRt.pivot = new Vector2(1f, 1f);
            _rootRt.anchoredPosition = new Vector2(-24f, -108f);
            _rootRt.sizeDelta = new Vector2(368f, 124f);

            BuildExpandedPanel(_rootHolder.transform);
            BuildCollapsedPill(_rootHolder.transform);

            _rootHolder.SetActive(false);
        }

        private void BuildExpandedPanel(Transform parent)
        {
            Font boldFont = GameFontProvider.UiBoldFont;
            Font displayFont = GameFontProvider.DisplayFont;
            Font bodyFont = GameFontProvider.UiBodyFont;

            _expandedPanel = new GameObject("QuestTracker_Expanded", typeof(RectTransform));
            _expandedPanel.transform.SetParent(parent, false);
            _expandedRt = (RectTransform)_expandedPanel.transform;
            _expandedRt.anchorMin = new Vector2(1f, 1f);
            _expandedRt.anchorMax = new Vector2(1f, 1f);
            _expandedRt.pivot = new Vector2(1f, 1f);
            _expandedRt.anchoredPosition = Vector2.zero;
            _expandedRt.sizeDelta = new Vector2(368f, 120f);

            Image bg = _expandedPanel.AddComponent<Image>();
            bg.sprite = _panelSprite;
            bg.color = Color.white;
            bg.raycastTarget = false;

            _headerTagText = CreateTopLabel(_expandedPanel.transform, "HeaderTag", boldFont, 12,
                new Vector2(16f, -10f), new Vector2(302f, 18f), new Color(0.94f, 0.78f, 0.40f, 0.96f));
            _titleText = CreateTopLabel(_expandedPanel.transform, "QuestTitle", displayFont, 19,
                new Vector2(16f, -29f), new Vector2(302f, 26f), new Color(1.0f, 0.96f, 0.84f, 1f));

            // Tactile Minimize Button ('−') at top-right of tracker
            GameObject minGo = new GameObject("Btn_MinimizeQuest", typeof(RectTransform));
            minGo.transform.SetParent(_expandedPanel.transform, false);
            RectTransform mrt = (RectTransform)minGo.transform;
            mrt.anchorMin = new Vector2(1f, 1f);
            mrt.anchorMax = new Vector2(1f, 1f);
            mrt.pivot = new Vector2(1f, 1f);
            mrt.anchoredPosition = new Vector2(-10f, -10f);
            mrt.sizeDelta = new Vector2(28f, 28f);

            Image minImg = minGo.AddComponent<Image>();
            minImg.sprite = _toggleBtnSprite;
            minImg.color = Color.white;

            _minimizeBtn = minGo.AddComponent<Button>();
            _minimizeBtn.targetGraphic = minImg;
            ColorBlock cb = _minimizeBtn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.22f, 1.16f, 1.02f, 1f);
            cb.pressedColor = new Color(0.84f, 0.78f, 0.68f, 1f);
            cb.fadeDuration = 0.08f;
            _minimizeBtn.colors = cb;
            _minimizeBtn.onClick.AddListener(() => ToggleCollapsed(playSfx: true));

            GameObject minLblGo = new GameObject("Glyph", typeof(RectTransform));
            minLblGo.transform.SetParent(minGo.transform, false);
            RectTransform mlrt = (RectTransform)minLblGo.transform;
            mlrt.anchorMin = Vector2.zero;
            mlrt.anchorMax = Vector2.one;
            mlrt.offsetMin = Vector2.zero;
            mlrt.offsetMax = new Vector2(0f, 1f);
            CrispUiText minTxt = minLblGo.AddComponent<CrispUiText>();
            minTxt.font = boldFont;
            minTxt.fontSize = 20;
            minTxt.alignment = TextAnchor.MiddleCenter;
            minTxt.color = new Color(1.0f, 0.92f, 0.64f, 1f);
            minTxt.text = "−";
            minTxt.raycastTarget = false;

            // Hairline gold divider
            GameObject div = new GameObject("Divider", typeof(RectTransform));
            div.transform.SetParent(_expandedPanel.transform, false);
            RectTransform drt = (RectTransform)div.transform;
            drt.anchorMin = new Vector2(0f, 1f);
            drt.anchorMax = new Vector2(1f, 1f);
            drt.pivot = new Vector2(0.5f, 1f);
            drt.anchoredPosition = new Vector2(0f, -59f);
            drt.sizeDelta = new Vector2(-32f, 1.5f);
            Image dImg = div.AddComponent<Image>();
            dImg.color = new Color(0.84f, 0.67f, 0.34f, 0.38f);
            dImg.raycastTarget = false;

            // Single active objective step text
            GameObject stepGo = new GameObject("ActiveObjectiveStep", typeof(RectTransform));
            stepGo.transform.SetParent(_expandedPanel.transform, false);
            _stepTextRt = (RectTransform)stepGo.transform;
            _stepTextRt.anchorMin = new Vector2(0f, 1f);
            _stepTextRt.anchorMax = new Vector2(0f, 1f);
            _stepTextRt.pivot = new Vector2(0f, 1f);
            _stepTextRt.anchoredPosition = new Vector2(16f, -66f);
            _stepTextRt.sizeDelta = new Vector2(336f, 28f);

            CrispUiText st = stepGo.AddComponent<CrispUiText>();
            st.font = bodyFont;
            st.fontSize = 15;
            st.fontStyle = FontStyle.Normal;
            st.alignment = TextAnchor.UpperLeft;
            st.horizontalOverflow = HorizontalWrapMode.Wrap;
            st.verticalOverflow = VerticalWrapMode.Overflow;
            st.lineSpacing = 1.18f;
            st.color = new Color(0.96f, 0.94f, 0.88f, 1f);
            st.raycastTarget = false;

            Shadow ssh = stepGo.AddComponent<Shadow>();
            ssh.effectColor = new Color(0.04f, 0.03f, 0.02f, 0.90f);
            ssh.effectDistance = new Vector2(1.1f, -1.1f);
            _stepText = st;
        }

        private void BuildCollapsedPill(Transform parent)
        {
            Font boldFont = GameFontProvider.UiBoldFont;

            _collapsedPill = new GameObject("QuestTracker_CollapsedPill", typeof(RectTransform));
            _collapsedPill.transform.SetParent(parent, false);
            _collapsedRt = (RectTransform)_collapsedPill.transform;
            _collapsedRt.anchorMin = new Vector2(1f, 1f);
            _collapsedRt.anchorMax = new Vector2(1f, 1f);
            _collapsedRt.pivot = new Vector2(1f, 1f);
            _collapsedRt.anchoredPosition = Vector2.zero;
            _collapsedRt.sizeDelta = new Vector2(204f, 38f);

            Image pillImg = _collapsedPill.AddComponent<Image>();
            pillImg.sprite = _pillSprite;
            pillImg.color = Color.white;

            _expandBtn = _collapsedPill.AddComponent<Button>();
            _expandBtn.targetGraphic = pillImg;
            ColorBlock cb = _expandBtn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.20f, 1.15f, 1.02f, 1f);
            cb.pressedColor = new Color(0.84f, 0.78f, 0.68f, 1f);
            cb.fadeDuration = 0.08f;
            _expandBtn.colors = cb;
            _expandBtn.onClick.AddListener(() => ToggleCollapsed(playSfx: true));

            GameObject lblGo = new GameObject("CollapsedLabel", typeof(RectTransform));
            lblGo.transform.SetParent(_collapsedPill.transform, false);
            RectTransform lrt = (RectTransform)lblGo.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(12f, 2f);
            lrt.offsetMax = new Vector2(-12f, -2f);

            CrispUiText txt = lblGo.AddComponent<CrispUiText>();
            txt.font = boldFont;
            txt.fontSize = 15;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(1.0f, 0.93f, 0.70f, 1f);
            txt.text = "◆ Nhiệm vụ   +";
            txt.raycastTarget = false;

            Shadow sh = lblGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0.04f, 0.03f, 0.02f, 0.92f);
            sh.effectDistance = new Vector2(1.1f, -1.1f);
            _collapsedLabelText = txt;

            _collapsedPill.SetActive(false);
        }

        private static Text CreateTopLabel(Transform parent, string name, Font font, int fontSize, Vector2 pos, Vector2 size, Color color)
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
            t.alignment = TextAnchor.MiddleLeft;
            t.color = color;
            t.raycastTarget = false;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.04f, 0.03f, 0.02f, 0.92f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);
            return t;
        }

        private static void EnsureEventSystem()
        {
            EventSystem[] all = FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (all != null && all.Length > 0) return;

            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
            DontDestroyOnLoad(go);
        }

        private static Sprite BuildFramedSprite(int tw, int th, Color fill, Color gold)
        {
            Texture2D tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color outer = new Color(0.06f, 0.04f, 0.04f, 0.95f);
            Color[] cols = new Color[tw * th];
            for (int y = 0; y < th; y++)
            {
                for (int x = 0; x < tw; x++)
                {
                    bool corner = (x == 0 || x == tw - 1) && (y == 0 || y == th - 1);
                    if (corner) { cols[y * tw + x] = Color.clear; continue; }

                    int d = Mathf.Min(Mathf.Min(x, tw - 1 - x), Mathf.Min(y, th - 1 - y));
                    if (d == 0) cols[y * tw + x] = outer;
                    else if (d == 1) cols[y * tw + x] = gold;
                    else cols[y * tw + x] = fill;
                }
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void DestroyOwnedSprite(Sprite sp)
        {
            if (sp == null) return;
            if (sp.texture != null) Destroy(sp.texture);
            Destroy(sp);
        }
    }
}
