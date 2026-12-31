using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Future-proof, non-destructive Chapter 2 exit portal hook for Map 1D (Boss Arena).
    /// - Auto-attaches cleanly at the North Boss Shrine (Shrine_North_Boss) in Map1D_BossArena
    ///   WITHOUT altering Boss AI, sprites, audio, lighting, or protected scene/config assets!
    /// - Unlocks &amp; activates a subtle emerald-violet swirling portal once Boss (requiredBossFlag) is defeated.
    /// - If targetSceneName is not yet added/enabled in EditorBuildSettings, opens a polished anti-freeze-safe
    ///   wood-and-gold parchment Chapter 1 Clear Card ("HOÀN THÀNH CHƯƠNG 1") with live run stats!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Chapter2PortalGate : MonoBehaviour, IPlayerInteractable
    {
        [Header("Chapter 2 Destination (Fill Exact Scene Name When Map 2 Is Ready)")]
        [SerializeField] private string targetSceneName = "Map2A_WhisperingOutskirts";
        [SerializeField] private string targetSpawnMarker = "Spawn_FromMap1D";
        [SerializeField] private string requiredBossFlag = "boss_guardian_map1d";
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private float interactRadius = 2.05f;

        private static bool _clearCardOpen;
        public static bool IsClearCardOpen => _clearCardOpen;

        private SpriteRenderer _swirlSr;
        private SpriteRenderer _coreSr;
        private Light2D _portalLight;
        private bool _unlocked;
        private bool _playerInRange;
        private bool _transitioning;
        private float _animTime;
        private float _clearCardOpenedUnscaled;
        private GUIStyle _promptStyle;

        // Chapter 1 Clear Card UI
        private Canvas _cardCanvas;
        private GameObject _cardOverlay;
        private Text _statsLeftTxt;
        private Text _statsRightTxt;
        private Sprite _whiteSprite;
        private Sprite _walnutSprite;
        private Sprite _parchmentSprite;
        private Sprite _btnSprite;

        public string TargetSceneName => targetSceneName;
        public string RequiredBossFlag => requiredBossFlag;
        public bool IsUnlocked => _unlocked;

        public static Chapter2PortalGate EnsureInMap1D()
        {
            string active = SceneManager.GetActiveScene().name;
            if (!string.Equals(active, "Map1D_BossArena", System.StringComparison.OrdinalIgnoreCase))
                return null;

            // Avoid spawning a duplicate overlapping prompt when Map1DChapter2ExitBridge already owns the Chapter 2 exit!
            ThungLungVanMoc.Chapter2.Map1DChapter2ExitBridge existingBridge =
                FindFirstObjectByType<ThungLungVanMoc.Chapter2.Map1DChapter2ExitBridge>(FindObjectsInactive.Include);
            if (existingBridge != null)
            {
                return null;
            }

            Chapter2PortalGate existing = FindFirstObjectByType<Chapter2PortalGate>(FindObjectsInactive.Include);
            if (existing != null)
            {
                existing.RefreshUnlockState();
                return existing;
            }

            Vector3 anchorPos = new Vector3(0.5f, 8.20f, 0f);
            GameObject northShrine = GameObject.Find("Shrine_North_Boss");
            if (northShrine != null)
            {
                anchorPos = northShrine.transform.position + new Vector3(0f, -1.25f, 0f);
            }

            GameObject portalGo = new GameObject("Portal_To_Chapter2_WhisperingForest");
            portalGo.transform.position = anchorPos;
            CircleCollider2D trigger = portalGo.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.85f;

            Chapter2PortalGate gate = portalGo.AddComponent<Chapter2PortalGate>();
            gate.RefreshUnlockState();
            return gate;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _clearCardOpen = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void HookSceneLoaded()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (string.Equals(scene.name, "Map1D_BossArena", System.StringComparison.OrdinalIgnoreCase))
            {
                EnsureInMap1D();
            }
        }

        private void Awake()
        {
            BuildPortalVisuals();
        }

        private void OnEnable()
        {
            if (PlayerProgressState.HasInstance)
                PlayerProgressState.Instance.OnStatsChanged += RefreshUnlockState;
            RefreshUnlockState();
        }

        private void OnDisable()
        {
            if (PlayerProgressState.HasInstance)
                PlayerProgressState.Instance.OnStatsChanged -= RefreshUnlockState;
            if (_clearCardOpen) CloseClearCard(restoreTime: true);
        }

        private void OnDestroy()
        {
            if (_clearCardOpen) CloseClearCard(restoreTime: true);
            DestroySpriteSafe(_whiteSprite);
            DestroySpriteSafe(_walnutSprite);
            DestroySpriteSafe(_parchmentSprite);
            DestroySpriteSafe(_btnSprite);
        }

        private void Start()
        {
            RefreshUnlockState();
        }

        private void BuildPortalVisuals()
        {
            Map1CAssetLibrary lib = Map1CAssetLibrary.LoadOptional();
            Sprite swirlSp = (lib != null && lib.ch2PortalSwirl != null) ? lib.ch2PortalSwirl : null;
            Sprite coreSp = (lib != null && lib.softSparkDiamond != null) ? lib.softSparkDiamond : EnemyVfxFactory.PixelDotSprite;
            Material mat = EnemyVfxFactory.UnlitSpriteMaterial;

            if (swirlSp != null)
            {
                GameObject sGo = new GameObject("Ch2Portal_Swirl");
                sGo.transform.SetParent(transform, false);
                sGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                sGo.transform.localScale = new Vector3(1.15f, 0.85f, 1f);
                _swirlSr = sGo.AddComponent<SpriteRenderer>();
                _swirlSr.sprite = swirlSp;
                _swirlSr.sharedMaterial = mat;
                _swirlSr.sortingLayerName = "Props_Low";
                _swirlSr.sortingOrder = 10;
                _swirlSr.color = Color.clear;
            }

            GameObject cGo = new GameObject("Ch2Portal_Core");
            cGo.transform.SetParent(transform, false);
            cGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            cGo.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
            _coreSr = cGo.AddComponent<SpriteRenderer>();
            _coreSr.sprite = coreSp;
            _coreSr.sharedMaterial = mat;
            _coreSr.sortingLayerName = "Props_Low";
            _coreSr.sortingOrder = 11;
            _coreSr.color = Color.clear;

            GameObject lGo = new GameObject("Ch2Portal_Light2D");
            lGo.transform.SetParent(transform, false);
            lGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            _portalLight = lGo.AddComponent<Light2D>();
            _portalLight.lightType = Light2D.LightType.Point;
            _portalLight.color = new Color(0.35f, 0.83f, 0.83f, 1f);
            _portalLight.intensity = 0f;
            _portalLight.pointLightInnerRadius = 0.25f;
            _portalLight.pointLightOuterRadius = 3.20f;
            _portalLight.falloffIntensity = 0.65f;
        }

        public void RefreshUnlockState()
        {
            bool bossDone = PlayerProgressState.HasInstance &&
                            (PlayerProgressState.Instance.IsBossDefeated(requiredBossFlag) ||
                             PlayerProgressState.Instance.Chapter1Cleared);
            _unlocked = bossDone;
            if (_unlocked && PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.MarkChapter1Cleared();
            }

            if (!_unlocked)
            {
                if (_swirlSr != null) _swirlSr.color = Color.clear;
                if (_coreSr != null) _coreSr.color = Color.clear;
                if (_portalLight != null) _portalLight.intensity = 0f;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (_clearCardOpen)
            {
                if ((Time.unscaledTime - _clearCardOpenedUnscaled) >= 0.25f &&
                    Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Menu_Close);
                    CloseClearCard(restoreTime: true);
                }
                return;
            }

            ArenPlayerController p = ArenPlayerController.Instance;
            _playerInRange = _unlocked && p != null && !p.IsDead &&
                             Vector2.Distance(p.transform.position, transform.position) <= interactRadius;

            if (!_unlocked) return;

            _animTime += Time.deltaTime;
            float breathe = 0.82f + 0.18f * Mathf.Sin(_animTime * 2.2f);
            if (_swirlSr != null)
            {
                _swirlSr.transform.Rotate(0f, 0f, 42f * Time.deltaTime);
                _swirlSr.color = new Color(0.92f, 0.98f, 1.0f, 0.84f * breathe);
            }
            if (_coreSr != null)
            {
                _coreSr.transform.Rotate(0f, 0f, -26f * Time.deltaTime);
                float sc = 0.65f + 0.12f * Mathf.Sin(_animTime * 3.1f);
                _coreSr.transform.localScale = new Vector3(sc, sc, 1f);
                _coreSr.color = new Color(0.95f, 0.86f, 0.56f, 0.68f * breathe);
            }
            if (_portalLight != null)
            {
                _portalLight.intensity = 0.58f * breathe;
            }
        }

        public bool CanInteract(ArenPlayerController player) =>
            _unlocked && !_transitioning && !_clearCardOpen && !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen;

        public string GetInteractPrompt() => "[E] Bước vào Rừng Thì Thầm (Chương 2)";

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;

            if (PlayerProgressState.HasInstance)
                PlayerProgressState.Instance.MarkChapter1Cleared();

            if (QuestSystem.HasInstance && QuestSystem.Instance.IsQuestActive(QuestSystem.QuestCh1TempleSeals))
                QuestSystem.Instance.CompleteQuest(QuestSystem.QuestCh1TempleSeals);

            if (SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
                SaveSystem.SaveToSlot(SaveSystem.ActiveSlotIndex, PlayerProgressState.Instance, "Map1D_BossArena", "Đấu Trường Hộ Vệ");

            if (!string.IsNullOrEmpty(targetSceneName) && Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                _transitioning = true;
                PlayerProgressState.Instance.PendingSpawnMarker = targetSpawnMarker;
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Teleport);
                EscMenuHud.TriggerTransitionFade(0.45f);
                SceneManager.LoadScene(targetSceneName);
            }
            else
            {
                OpenClearCard();
            }
        }

        private void OpenClearCard()
        {
            BuildClearCardUiIfNeeded();
            EnsureEventSystem();

            PlayerProgressState s = PlayerProgressState.Instance;
            int doneQ = 0;
            int totalQ = 0;
            if (QuestSystem.HasInstance)
            {
                var allQ = QuestSystem.Instance.GetSortedQuests(out _);
                totalQ = allQ != null ? allQ.Count : 0;
                for (int i = 0; i < totalQ; i++)
                    if (allQ[i] != null && allQ[i].isCompleted) doneQ++;
            }

            string gearSummary = BuildEquippedGearSummary(s);
            string playTimeStr = FormatPlayDuration(s.TotalPlaySeconds);

            if (_statsLeftTxt != null)
            {
                _statsLeftTxt.text =
                    $"<b>Cấp độ:</b>  Lv {s.Level}\n" +
                    $"<b>Kiếm Cổ:</b>  +{s.AncientSwordLevel}\n" +
                    $"<b>Vàng:</b>  {s.Gold} Vàng\n" +
                    $"<b>Rương ẩn:</b>  {s.OpenedChestCount} / 5\n" +
                    $"<b>Mini-Boss ẩn:</b>  {s.DefeatedMiniBossCount} / 1";
            }
            if (_statsRightTxt != null)
            {
                _statsRightTxt.text =
                    $"<b>Trang bị:</b>  {gearSummary}\n" +
                    $"<b>Nhiệm vụ xong:</b>  {doneQ}/{Mathf.Max(1, totalQ)}\n" +
                    $"<b>Thời gian chơi:</b>  {playTimeStr}\n" +
                    $"<b>Cổ văn đã tìm:</b>  {s.DiscoveredLoreCount} / 4";
            }

            _clearCardOpen = true;
            _clearCardOpenedUnscaled = Time.unscaledTime;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (ArenPlayerController.Instance != null)
                ArenPlayerController.Instance.ExternalMovementAndRollLocked = true;

            if (_cardOverlay != null) _cardOverlay.SetActive(true);
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Skill_Upgrade);
        }

        private void CloseClearCard(bool restoreTime)
        {
            _clearCardOpen = false;
            if (_cardOverlay != null) _cardOverlay.SetActive(false);
            if (restoreTime) Time.timeScale = 1f;
            if (ArenPlayerController.Instance != null)
            {
                ArenPlayerController.Instance.ExternalMovementAndRollLocked = false;
                if (!ArenPlayerController.Instance.IsDead)
                    ArenPlayerController.Instance.GrantInvulnerability(0.35f);
            }
        }

        private void ReturnToMainMenuFromCard()
        {
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
            if (PlayerProgressState.HasInstance)
                PlayerProgressState.Instance.MarkChapter1Cleared();
            if (SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
                SaveSystem.SaveToSlot(SaveSystem.ActiveSlotIndex, PlayerProgressState.Instance, "Map1D_BossArena", "Đấu Trường Hộ Vệ");

            _transitioning = true;
            CloseClearCard(restoreTime: true);
            EscMenuHud.TriggerTransitionFade(0.45f);
            if (!string.IsNullOrEmpty(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
                SceneManager.LoadScene(mainMenuSceneName);
            else
                SceneManager.LoadScene(0);
        }

        private static string BuildEquippedGearSummary(PlayerProgressState s)
        {
            ItemDatabaseSO db = ItemDatabaseSO.Instance;
            int equipped = 0;
            string firstName = string.Empty;
            string[] ids = { s.EquippedArmorSetId, s.EquippedAccessory1Id, s.EquippedAccessory2Id };
            for (int i = 0; i < ids.Length; i++)
            {
                if (string.IsNullOrEmpty(ids[i])) continue;
                equipped++;
                if (string.IsNullOrEmpty(firstName))
                {
                    ItemDefinitionSO d = db != null ? db.GetItem(ids[i]) : null;
                    firstName = d != null ? d.displayName : ids[i];
                }
            }
            if (equipped == 0) return "Mặc định";
            if (equipped == 1) return firstName;
            return $"{firstName} (+{equipped - 1})";
        }

        private static string FormatPlayDuration(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int h = total / 3600;
            int m = (total % 3600) / 60;
            int sec = total % 60;
            return h > 0 ? $"{h:00}:{m:00}:{sec:00}" : $"{m:00}:{sec:00}";
        }

        private void BuildClearCardUiIfNeeded()
        {
            if (_cardCanvas != null) return;
            _whiteSprite = MakeWhiteSprite();
            _walnutSprite = MakeFramedSprite(64, 64, new Color(0.20f, 0.13f, 0.08f, 0.99f), new Color(0.86f, 0.68f, 0.34f, 0.98f), new Color(0.08f, 0.05f, 0.03f, 0.98f));
            _parchmentSprite = MakeFramedSprite(64, 64, new Color(0.95f, 0.89f, 0.76f, 0.99f), new Color(0.72f, 0.54f, 0.24f, 0.96f), new Color(0.28f, 0.18f, 0.10f, 0.96f));
            _btnSprite = MakeFramedSprite(48, 32, Color.white, new Color(0.94f, 0.78f, 0.42f, 0.96f), new Color(0.14f, 0.09f, 0.05f, 0.95f));

            GameObject canvasGo = new GameObject("Chapter1_ClearCard_Canvas");
            canvasGo.transform.SetParent(transform, false);
            _cardCanvas = canvasGo.AddComponent<Canvas>();
            _cardCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _cardCanvas.pixelPerfect = true;
            _cardCanvas.sortingOrder = 135;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _cardOverlay = new GameObject("ClearCard_Overlay", typeof(RectTransform));
            _cardOverlay.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)_cardOverlay.transform, 0f);
            Image dim = _cardOverlay.AddComponent<Image>();
            dim.sprite = _whiteSprite;
            dim.color = new Color(0.05f, 0.03f, 0.02f, 0.78f);
            dim.raycastTarget = true;

            GameObject outer = new GameObject("ClearCard_WoodFrame", typeof(RectTransform));
            outer.transform.SetParent(_cardOverlay.transform, false);
            RectTransform ort = (RectTransform)outer.transform;
            ort.anchorMin = new Vector2(0.5f, 0.5f);
            ort.anchorMax = new Vector2(0.5f, 0.5f);
            ort.sizeDelta = new Vector2(760f, 520f);
            Image oImg = outer.AddComponent<Image>();
            oImg.sprite = _walnutSprite;
            oImg.type = Image.Type.Sliced;
            oImg.raycastTarget = true;
            Shadow oSh = outer.AddComponent<Shadow>();
            oSh.effectColor = new Color(0.02f, 0.01f, 0.01f, 0.80f);
            oSh.effectDistance = new Vector2(10f, -12f);

            // Inner parchment sheet
            GameObject parch = new GameObject("ParchmentBody", typeof(RectTransform));
            parch.transform.SetParent(outer.transform, false);
            Stretch((RectTransform)parch.transform, 22f, 22f, -22f, -22f);
            Image pImg = parch.AddComponent<Image>();
            pImg.sprite = _parchmentSprite;
            pImg.type = Image.Type.Sliced;
            pImg.raycastTarget = false;

            Color ink = new Color(0.24f, 0.16f, 0.10f, 1f);
            Color goldBanner = new Color(0.97f, 0.84f, 0.44f, 1f);

            // Dark-walnut title banner ribbon
            GameObject ribbon = new GameObject("TitleRibbon", typeof(RectTransform));
            ribbon.transform.SetParent(parch.transform, false);
            PlaceTopLeft((RectTransform)ribbon.transform, 38f, -24f, 640f, 84f);
            Image rImg = ribbon.AddComponent<Image>();
            rImg.sprite = _whiteSprite;
            rImg.color = new Color(0.18f, 0.11f, 0.07f, 0.96f);
            rImg.raycastTarget = false;
            Outline rOl = ribbon.AddComponent<Outline>();
            rOl.effectColor = new Color(0.86f, 0.68f, 0.34f, 0.96f);
            rOl.effectDistance = new Vector2(2f, -2f);

            Text title = CreateText(ribbon.transform, "Title", 30, true, TextAnchor.MiddleCenter, goldBanner, "HOÀN THÀNH CHƯƠNG 1");
            PlaceTopLeft(title.rectTransform, 14f, -8f, 612f, 38f);
            Text sub = CreateText(ribbon.transform, "Sub", 16, false, TextAnchor.MiddleCenter, new Color(0.91f, 0.84f, 0.72f, 1f), "Thung Lũng Mộc Khê — Khởi Đầu Của Kiếm Cổ");
            PlaceTopLeft(sub.rectTransform, 14f, -48f, 612f, 26f);

            // Stats box (2 balanced columns on parchment — expanded cleanly for Exploration metrics)
            GameObject statsBox = new GameObject("StatsBox", typeof(RectTransform));
            statsBox.transform.SetParent(parch.transform, false);
            PlaceTopLeft((RectTransform)statsBox.transform, 48f, -124f, 620f, 186f);
            Image sbImg = statsBox.AddComponent<Image>();
            sbImg.color = new Color(0.24f, 0.16f, 0.10f, 0.08f);
            sbImg.raycastTarget = false;
            Outline sbOl = statsBox.AddComponent<Outline>();
            sbOl.effectColor = new Color(0.56f, 0.40f, 0.22f, 0.50f);
            sbOl.effectDistance = new Vector2(1.2f, -1.2f);

            _statsLeftTxt = CreateText(statsBox.transform, "StatsLeft", 16, false, TextAnchor.UpperLeft, ink, "");
            _statsLeftTxt.supportRichText = true;
            _statsLeftTxt.lineSpacing = 1.46f;
            PlaceTopLeft(_statsLeftTxt.rectTransform, 26f, -14f, 270f, 160f);

            _statsRightTxt = CreateText(statsBox.transform, "StatsRight", 16, false, TextAnchor.UpperLeft, ink, "");
            _statsRightTxt.supportRichText = true;
            _statsRightTxt.lineSpacing = 1.46f;
            PlaceTopLeft(_statsRightTxt.rectTransform, 310f, -14f, 290f, 160f);

            Text teaser = CreateText(parch.transform, "Teaser", 16, false, TextAnchor.MiddleCenter, new Color(0.32f, 0.21f, 0.12f, 1f),
                "\"Cánh cổng Rừng Thì Thầm đã mở — hành trình Chương 2 sắp bắt đầu...\"");
            teaser.fontStyle = FontStyle.Italic;
            PlaceTopLeft(teaser.rectTransform, 40f, -326f, 636f, 44f);

            CreateCardButton(parch.transform, "BtnContinue", new Vector2(96f, -392f), new Vector2(246f, 52f),
                "Tiếp tục khám phá", new Color(0.20f, 0.44f, 0.24f, 1f), () =>
                {
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                    CloseClearCard(restoreTime: true);
                });

            CreateCardButton(parch.transform, "BtnMenu", new Vector2(374f, -392f), new Vector2(246f, 52f),
                "Về Menu Chính", new Color(0.42f, 0.26f, 0.16f, 1f), ReturnToMainMenuFromCard);

            _cardOverlay.SetActive(false);
        }

        private Button CreateCardButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, Color fill, System.Action onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)go.transform, pos.x, pos.y, size.x, size.y);
            Image img = go.AddComponent<Image>();
            img.sprite = _btnSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = fill;
            cb.highlightedColor = Color.Lerp(fill, new Color(1f, 0.90f, 0.62f, 1f), 0.26f);
            cb.pressedColor = fill * new Color(0.75f, 0.75f, 0.75f, 1f);
            cb.colorMultiplier = 1f;
            btn.colors = cb;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => onClick?.Invoke());

            Text t = CreateText(go.transform, "Lbl", 17, true, TextAnchor.MiddleCenter, new Color(0.97f, 0.93f, 0.83f, 1f), label);
            Stretch(t.rectTransform, 6f);
            return btn;
        }

        private static Text CreateText(Transform parent, string name, int size, bool bold, TextAnchor align, Color color, string text)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            CrispUiText t = go.AddComponent<CrispUiText>();
            t.font = bold ? GameFontProvider.UiBoldFont : GameFontProvider.UiBodyFont;
            t.fontSize = size;
            t.fontStyle = FontStyle.Normal;
            t.alignment = align;
            t.color = color;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static void PlaceTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
        }

        private static Sprite MakeWhiteSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        private static Sprite MakeFramedSprite(int w, int h, Color fill, Color trim, Color outer)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    if (dx + dy == 0) tex.SetPixel(x, y, Color.clear);
                    else if (dx == 0 || dy == 0 || dx + dy == 1) tex.SetPixel(x, y, outer);
                    else if (dx <= 2 || dy <= 2) tex.SetPixel(x, y, trim);
                    else tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
        }

        private static void DestroySpriteSafe(Sprite sp)
        {
            if (sp == null) return;
            if (sp.texture != null) Destroy(sp.texture);
            Destroy(sp);
        }

        private static void EnsureEventSystem()
        {
            EventSystem[] all = FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            EventSystem keep = null;
            if (all != null && all.Length > 0)
            {
                for (int i = 0; i < all.Length; i++)
                    if (all[i] != null && all[i].gameObject.scene.name != "DontDestroyOnLoad") { keep = all[i]; break; }
                if (keep == null) keep = all[0];
                for (int i = 0; i < all.Length; i++)
                    if (all[i] != null && all[i] != keep) Destroy(all[i].gameObject);
            }
            if (keep == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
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

        private void OnGUI()
        {
            if (!Application.isPlaying || !_unlocked || !_playerInRange || _transitioning || _clearCardOpen || EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen)
                return;
            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = GameFontProvider.UiBoldFont,
                    fontSize = 16,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(0.95f, 0.90f, 0.78f, 1f);
            }
            string txt = GetInteractPrompt();
            float w = Mathf.Clamp(txt.Length * 9.5f + 36f, 290f, 440f);
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, 34f), txt, _promptStyle);
        }
    }
}
