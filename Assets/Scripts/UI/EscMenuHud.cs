using System;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Menu tam dung / tong hop ARPG phong cach go hat de - dong vang - giay da co (Step 2.5).
    /// - 6 tab tron o giua phia tren: Nhân vật, Kỹ năng, Kho đồ, Nhiệm vụ, Bản đồ, Hệ thống.
    /// - Left Sidebar co dinh tren moi tab: ribbon tieu de + the nhan vat AREN + hop giay da co mo ta.
    /// - Ho tro UiThemeConfig (ScriptableObject) de gan sprite ve tay trong Assets/Sprites/UI/ sau nay.
    /// - Giu nguyen toan bo logic Step 2: Checkpoints, luat dich chuyen nghiem ngat, JSON save/load, ESC pause (New Input System).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EscMenuHud : MonoBehaviour
    {
        public const int TabCharacter = 0;
        public const int TabSkills = 1;
        public const int TabInventory = 2;
        public const int TabQuests = 3;
        public const int TabWorldMap = 4;
        public const int TabSystem = 5;

        private static readonly string[] TabLabels = { "Nhân vật", "Kỹ năng", "Kho đồ", "Nhiệm vụ", "Bản đồ", "Hệ thống" };
        private static readonly string[] TabDescriptions =
        {
            "Tổng quan chỉ số sinh tồn, sức mạnh chiến đấu và tiến trình phiêu lưu của Aren.",
            "Xem trước nhánh Kỹ Năng Chủ Động (5) và Thiên Phú Bị Động (10). Mở khóa nâng cấp ở Bước 3.",
            "Túi hành trang chia theo 3 nhóm vật phẩm. Hệ thống rơi đồ & sử dụng sẽ mở ở Bước 5.",
            "Nhật ký hành trình và các manh mối Chương 1. Sẽ nối trực tiếp với NPC ở Bước 4.",
            "Bản đồ Chương 1 và các Điểm Dịch Chuyển (Checkpoint). Chỉ dịch chuyển khi đang đứng trên Checkpoint.",
            "Quản lý file lưu save_slot0.json, tiếp tục hành trình hoặc đặt lại tiến trình kiểm thử."
        };

        private static readonly string[] ActiveSkillNames = { "Đâm Xuyên", "Chém Xoáy", "Nhảy Chém", "Hộ Thể", "Sóng Kiếm" };
        private static readonly string[] ActiveSkillDescs =
        {
            "Lướt nhanh về phía trước tung cú đâm xuyên kẻ địch trên đường đi. (Mở ở Bước 3)",
            "Xoay kiếm tạo vòng chém 360° đẩy lùi bầy quái quanh Aren. (Mở ở Bước 3)",
            "Bật nhảy ngắn rồi giáng kiếm xuống gây sát thương vùng. (Mở ở Bước 3)",
            "Tụ lực thanh kiếm giảm mạnh sát thương nhận vào trong thoáng chốc. (Mở ở Bước 3)",
            "Phóng luồng kiếm khí sắc bén về phía con trỏ chuột. (Mở ở Bước 3)"
        };

        private static readonly string[] PassiveTalentNames =
        {
            "Sức Mạnh", "Sắc Bén", "Nhanh Nhẹn", "Sức Bền", "Bền Bỉ",
            "Trúng Đích", "Bình Tâm", "May Mắn", "Hồi Phục", "Kiên Cường"
        };
        private static readonly int[] PassiveTalentMaxRanks = { 5, 5, 5, 3, 3, 5, 5, 3, 3, 3 };
        private static readonly string[] PassiveTalentDescs =
        {
            "Tăng ATK cơ bản theo % mỗi cấp. (Bước 3: bonusAtkPercent)",
            "Tăng sát thương đòn đánh & đòn kết liễu. (Bước 3)",
            "Tăng tốc độ đánh (rút ngắn Windup & Recovery). (Bước 3: bonusAttackSpeedPercent)",
            "Tăng Max HP tối đa giúp trụ lâu hơn trước Boss. (Bước 3)",
            "Tăng Max Stamina và giảm hao hụt khi lăn né. (Bước 3)",
            "Tăng tỉ lệ chí mạng cho mỗi nhát chém. (Bước 3: bonusCritChance)",
            "Giảm thời gian trễ trước khi hồi Stamina. (Bước 3)",
            "Tăng tỉ lệ rơi HP Orb khi hạ gục quái. (Bước 3: bonusDropChance)",
            "Tăng lượng máu hồi khi nhặt HP Orb. (Bước 3: bonusHealMultiplier)",
            "Giảm % sát thương nhận vào (tối đa 65%). (Bước 3: damageReductionPercent)"
        };

        private struct MapRegionNode
        {
            public string sceneName;
            public string checkpointId;
            public string title;
            public string description;
            public Vector2 normPos; // (0..1, 0..1) inside illustrated map frame
        }

        private static readonly MapRegionNode[] MapNodes =
        {
            new MapRegionNode
            {
                sceneName = "Map1A_MocKhe",
                checkpointId = CheckpointManager.VillageCheckpointId,
                title = "Làng Mộc Khê",
                description = "Ngôi làng yên bình giữa thung lũng. Chạy nhanh (Shift) không tốn Stamina tại đây.",
                normPos = new Vector2(0.18f, 0.34f)
            },
            new MapRegionNode
            {
                sceneName = "Map1B_SwordGlade",
                checkpointId = CheckpointManager.GladeCheckpointId,
                title = "Kiếm Tràng",
                description = "Khu rừng cổ xưa nơi đặt Bệ Kiếm Cổ, có Slime và Sói Tha Hóa tuần tra.",
                normPos = new Vector2(0.45f, 0.56f)
            },
            new MapRegionNode
            {
                sceneName = "Map1C_TempleGate",
                checkpointId = CheckpointManager.PreBossCheckpointId,
                title = "Cổng Đền (Trước Boss)",
                description = "Tiền sảnh tha hóa dẫn vào đấu trường. Điểm hồi sinh an toàn trước khi gặp Hộ Vệ.",
                normPos = new Vector2(0.71f, 0.42f)
            },
            new MapRegionNode
            {
                sceneName = "Map1D_BossArena",
                checkpointId = null,
                title = "Đấu Trường Hộ Vệ",
                description = "Đảo đền cổ lơ lửng trên vực thẳm — nơi trú ngụ của Boss Hộ Vệ Cổ Đền.",
                normPos = new Vector2(0.86f, 0.72f)
            }
        };

        // Warm Wood / Bronze / Aged Parchment Palette
        private static readonly Color ColChestnutDark  = new Color(0.227f, 0.149f, 0.086f, 0.98f); // #3A2616
        private static readonly Color ColChestnutMid   = new Color(0.306f, 0.200f, 0.118f, 0.98f); // #4E331E
        private static readonly Color ColCocoa         = new Color(0.169f, 0.110f, 0.067f, 0.96f); // #2B1C11
        private static readonly Color ColGoldTrim      = new Color(0.780f, 0.604f, 0.294f, 1.00f); // #C79A4B
        private static readonly Color ColBronzeBorder  = new Color(0.490f, 0.357f, 0.204f, 1.00f); // #7D5B34
        private static readonly Color ColParchment     = new Color(0.937f, 0.878f, 0.725f, 1.00f); // #EFE0B9
        private static readonly Color ColInkDark       = new Color(0.204f, 0.137f, 0.078f, 1.00f); // #342314
        private static readonly Color ColAmberGold     = new Color(1.000f, 0.827f, 0.412f, 1.00f); // #FFD369
        private static readonly Color ColWarmCream     = new Color(0.976f, 0.933f, 0.824f, 1.00f);
        private static readonly Color ColMutedWarm     = new Color(0.780f, 0.690f, 0.560f, 0.92f);

        private static EscMenuHud _instance;

        public static bool IsMenuOpen { get; private set; }
        public static event Action<bool> OnMenuVisibilityChanged;

        private UiThemeConfig _theme;
        private Canvas _canvas;
        private GameObject _menuOverlay;
        private GameObject _toastRoot;
        private Text _toastText;
        private CanvasGroup _toastGroup;
        private Image _fadeOverlay;
        private float _toastTimer;
        private float _fadeTimer;
        private float _fadeDuration;

        // Top 6 Icon Tabs
        private readonly Button[] _tabButtons = new Button[6];
        private readonly Image[] _tabFrameImgs = new Image[6];
        private readonly Image[] _tabIconImgs = new Image[6];
        private readonly GameObject[] _tabPanels = new GameObject[6];
        private int _activeTab = TabCharacter;

        // Persistent Left Sidebar
        private Text _sidebarRibbonTitle;
        private Text _sidebarLevelBadge;
        private Text _sidebarSpBadge;
        private Image _sidebarPortraitImg;
        private Text _sidebarParchmentTitle;
        private Text _sidebarParchmentBody;

        // Tab 0 — Nhân vật
        private Text _charStatsMainText;
        private Text _charProgressText;
        private RectTransform _charHpFill;
        private RectTransform _charStamFill;
        private RectTransform _charExpFill;
        private Image _charExpFillImg;

        // Tab 1 — Kỹ năng (2 vertical sub-tabs)
        private int _activeSkillSubTab; // 0 = Kỹ Năng (Active), 1 = Thiên Phú (Passive)
        private int _selectedActiveIdx;
        private int _selectedPassiveIdx;
        private Button _subBtnActive;
        private Button _subBtnPassive;
        private Image _subBtnActiveImg;
        private Image _subBtnPassiveImg;
        private GameObject _subPanelActive;
        private GameObject _subPanelPassive;
        private Text _skillDetailTitle;
        private Text _skillDetailBody;
        private readonly Image[] _activeMedallionFrames = new Image[5];
        private readonly Image[] _passiveSlotFrames = new Image[10];

        // Tab 4 — Bản đồ
        private int _selectedMapNodeIdx;
        private GameObject _standingPillObj;
        private Text _standingPillText;
        private Text _teleportRuleNotice;
        private Text _mapDetailTitle;
        private Text _mapDetailBody;
        private readonly List<Button> _cpButtons = new List<Button>();
        private readonly List<Image> _cpButtonImgs = new List<Image>();
        private readonly List<Text> _cpStatusTexts = new List<Text>();
        private readonly List<Image> _mapPinImgs = new List<Image>();
        private Image _mapPlayerPin;

        // Tab 5 — Hệ thống
        private Text _saveStatusText;
        private Button _manualSaveBtn;
        private Text _manualSaveLabel;
        private Text _deleteSaveLabel;
        private bool _confirmingDelete;

        // Procedural fallback sprites (disposed cleanly in OnDestroy)
        private readonly List<Sprite> _runtimeSprites = new List<Sprite>();
        private Sprite _woodFrameSp;
        private Sprite _cocoaCardSp;
        private Sprite _parchmentSp;
        private Sprite _ribbonSp;
        private Sprite _circleNormalSp;
        private Sprite _circleActiveSp;
        private Sprite _slotSp;
        private Sprite _worldMapDiagramSp;
        private Sprite _pinLockedSp;
        private Sprite _pinUnlockedSp;
        private Sprite _playerPinSp;
        private Sprite[] _tabFallbackIcons;
        private Sprite _iconActiveSubSp;
        private Sprite _iconPassiveSubSp;
        private Font _font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
            IsMenuOpen = false;
            OnMenuVisibilityChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_instance != null) return;
            EscMenuHud existing = FindFirstObjectByType<EscMenuHud>();
            if (existing != null)
            {
                _instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                return;
            }
            GameObject go = new GameObject("[EscMenuHud]");
            _instance = go.AddComponent<EscMenuHud>();
            DontDestroyOnLoad(go);
        }

        public static void OpenToTab(int tabIndex)
        {
            if (_instance == null) AutoBootstrap();
            if (_instance == null) return;
            _instance.OpenMenuInternal(Mathf.Clamp(tabIndex, 0, TabLabels.Length - 1));
        }

        public static void CloseMenu()
        {
            if (_instance != null) _instance.CloseMenuInternal();
        }

        public static void ShowToast(string message, float duration = 2.4f)
        {
            if (_instance == null) AutoBootstrap();
            if (_instance == null) return;
            _instance.ShowToastInternal(message, duration);
        }

        public static void TriggerTransitionFade(float duration = 0.42f)
        {
            if (_instance == null) AutoBootstrap();
            if (_instance == null) return;
            _instance._fadeDuration = Mathf.Max(0.15f, duration);
            _instance._fadeTimer = _instance._fadeDuration;
            if (_instance._fadeOverlay != null)
            {
                _instance._fadeOverlay.gameObject.SetActive(true);
                _instance._fadeOverlay.color = new Color(0.08f, 0.05f, 0.03f, 0.94f);
            }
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
            IsMenuOpen = false;
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            _theme = UiThemeConfig.LoadOptional();
            BuildFallbackSprites();
            EnsureEventSystem();
            BuildCanvas();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            if (IsMenuOpen)
            {
                IsMenuOpen = false;
                Time.timeScale = 1f;
                OnMenuVisibilityChanged?.Invoke(false);
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (IsMenuOpen)
            {
                IsMenuOpen = false;
                Time.timeScale = 1f;
                OnMenuVisibilityChanged?.Invoke(false);
            }
            if (_instance == this) _instance = null;

            for (int i = 0; i < _runtimeSprites.Count; i++)
            {
                Sprite sp = _runtimeSprites[i];
                if (sp == null) continue;
                if (sp.texture != null) Destroy(sp.texture);
                Destroy(sp);
            }
            _runtimeSprites.Clear();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureEventSystem();
            _confirmingDelete = false;
            if (IsMenuOpen) CloseMenuInternal();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            float udt = Time.unscaledDeltaTime;

            if (_toastTimer > 0f && _toastRoot != null && _toastGroup != null)
            {
                _toastTimer -= udt;
                _toastGroup.alpha = _toastTimer < 0.45f ? Mathf.Clamp01(_toastTimer / 0.45f) : 1f;
                if (_toastTimer <= 0f) _toastRoot.SetActive(false);
            }

            if (_fadeTimer > 0f && _fadeOverlay != null)
            {
                _fadeTimer -= udt;
                float t = Mathf.Clamp01(_fadeTimer / Mathf.Max(0.05f, _fadeDuration));
                _fadeOverlay.color = new Color(0.08f, 0.05f, 0.03f, t * 0.94f);
                if (_fadeTimer <= 0f) _fadeOverlay.gameObject.SetActive(false);
            }

            // New Input System ONLY
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (IsMenuOpen) CloseMenuInternal();
                    else OpenMenuInternal(_activeTab);
                }
                else if (IsMenuOpen)
                {
                    if (kb.qKey.wasPressedThisFrame) SelectTab((_activeTab + TabLabels.Length - 1) % TabLabels.Length);
                    else if (kb.eKey.wasPressedThisFrame) SelectTab((_activeTab + 1) % TabLabels.Length);
                }
            }

            if (IsMenuOpen && _activeTab == TabWorldMap)
            {
                RefreshWorldMapTab();
            }
        }

        private void OpenMenuInternal(int tabIndex)
        {
            if (_menuOverlay == null)
            {
                IsMenuOpen = false;
                Time.timeScale = 1f;
                OnMenuVisibilityChanged?.Invoke(false);
                return;
            }
            EnsureEventSystem();
            if (CheckpointManager.HasInstance) CheckpointManager.Instance.RefreshStandingCheckpoint();

            IsMenuOpen = true;
            Time.timeScale = 0f;
            _confirmingDelete = false;
            _menuOverlay.SetActive(true);
            OnMenuVisibilityChanged?.Invoke(true);
            SyncSelectedMapNodeToCurrentScene();
            SelectTab(tabIndex);
        }

        private void CloseMenuInternal()
        {
            IsMenuOpen = false;
            _confirmingDelete = false;
            Time.timeScale = 1f;
            if (_menuOverlay != null) _menuOverlay.SetActive(false);
            OnMenuVisibilityChanged?.Invoke(false);
        }

        private void ShowToastInternal(string message, float duration = 2.5f)
        {
            if (_toastRoot == null || _toastText == null || _toastGroup == null) return;
            _toastText.text = message;
            _toastTimer = Mathf.Max(0.8f, duration);
            _toastGroup.alpha = 1f;
            _toastRoot.SetActive(true);
        }

        private void SelectTab(int index)
        {
            _activeTab = Mathf.Clamp(index, 0, TabLabels.Length - 1);
            _confirmingDelete = false;

            for (int i = 0; i < TabLabels.Length; i++)
            {
                bool active = i == _activeTab;
                if (_tabPanels[i] != null) _tabPanels[i].SetActive(active);
                if (_tabFrameImgs[i] != null)
                {
                    _tabFrameImgs[i].sprite = active ? (_theme != null && _theme.tabCircleActive != null ? _theme.tabCircleActive : _circleActiveSp)
                                                     : (_theme != null && _theme.tabCircleNormal != null ? _theme.tabCircleNormal : _circleNormalSp);
                    _tabFrameImgs[i].color = active ? Color.white : new Color(0.88f, 0.82f, 0.74f, 0.94f);
                }
                if (_tabButtons[i] != null)
                {
                    _tabButtons[i].transform.localScale = active ? Vector3.one * 1.12f : Vector3.one;
                }
                if (_tabIconImgs[i] != null)
                {
                    _tabIconImgs[i].color = active ? Color.white : new Color(0.86f, 0.78f, 0.66f, 0.90f);
                }
            }

            RefreshSidebar();

            switch (_activeTab)
            {
                case TabCharacter: RefreshCharacterTab(); break;
                case TabSkills: RefreshSkillsTab(); break;
                case TabWorldMap: RefreshWorldMapTab(); break;
                case TabSystem: RefreshSystemTab(); break;
            }
        }

        private void RefreshSidebar()
        {
            PlayerProgressState stats = PlayerProgressState.Instance;
            if (_sidebarRibbonTitle != null) _sidebarRibbonTitle.text = TabLabels[_activeTab];
            if (_sidebarLevelBadge != null)
            {
                _sidebarLevelBadge.text = stats.IsMaxLevel ? $"Lv {stats.Level} MAX" : $"Lv {stats.Level}";
                _sidebarLevelBadge.color = stats.IsMaxLevel ? ColAmberGold : ColWarmCream;
            }
            if (_sidebarSpBadge != null)
            {
                bool showSp = _activeTab == TabSkills || stats.UnspentSkillPoints > 0;
                _sidebarSpBadge.gameObject.SetActive(showSp);
                _sidebarSpBadge.text = $"Điểm KN: {stats.UnspentSkillPoints}";
            }
            if (_sidebarPortraitImg != null)
            {
                Sprite portrait = ResolveArenPreviewSprite();
                if (portrait != null)
                {
                    _sidebarPortraitImg.sprite = portrait;
                    _sidebarPortraitImg.color = Color.white;
                    _sidebarPortraitImg.gameObject.SetActive(true);
                }
                else
                {
                    _sidebarPortraitImg.gameObject.SetActive(false);
                }
            }

            if (_sidebarParchmentTitle != null) _sidebarParchmentTitle.text = TabLabels[_activeTab];
            if (_sidebarParchmentBody != null)
            {
                string extra = _activeTab == TabSkills
                    ? $"\n\nATK: {Mathf.RoundToInt(stats.TotalBaseAttack)} → --\nCrit: {Mathf.RoundToInt(stats.TotalCritChance * 100f)}% → --\nASPD: {stats.AttackSpeedMultiplier:0.00}x → --"
                    : string.Empty;
                _sidebarParchmentBody.text = TabDescriptions[_activeTab] + extra;
            }
        }

        private static Sprite ResolveArenPreviewSprite()
        {
            ArenPlayerController p = ArenPlayerController.Instance;
            if (p == null) return null;
            ArenChibiVisuals vis = p.GetComponent<ArenChibiVisuals>();
            if (vis != null)
            {
                if (vis.downIdle4 != null && vis.downIdle4.Length > 0 && vis.downIdle4[0] != null) return vis.downIdle4[0];
                if (vis.smoothBodySR != null && vis.smoothBodySR.sprite != null) return vis.smoothBodySR.sprite;
            }
            ArenHybridEquipment eq = p.GetComponent<ArenHybridEquipment>();
            if (eq != null && eq.bodySR != null && eq.bodySR.sprite != null) return eq.bodySR.sprite;
            return null;
        }

        private void RefreshCharacterTab()
        {
            PlayerProgressState s = PlayerProgressState.Instance;
            float hpRatio = s.MaxHP > 0 ? Mathf.Clamp01((float)s.CurrentHp / s.MaxHP) : 0f;
            float stRatio = s.MaxStamina > 0f ? Mathf.Clamp01(s.CurrentStamina / s.MaxStamina) : 0f;
            float expRatio = s.IsMaxLevel ? 1f : (s.ExpToNextLevel > 0 ? Mathf.Clamp01((float)s.CurrentExp / s.ExpToNextLevel) : 0f);

            if (_charHpFill != null) _charHpFill.anchorMax = new Vector2(hpRatio, 1f);
            if (_charStamFill != null) _charStamFill.anchorMax = new Vector2(stRatio, 1f);
            if (_charExpFill != null) _charExpFill.anchorMax = new Vector2(expRatio, 1f);
            if (_charExpFillImg != null)
                _charExpFillImg.color = s.IsMaxLevel ? new Color(0.97f, 0.79f, 0.28f, 1f) : new Color(0.28f, 0.68f, 0.96f, 1f);

            if (_charProgressText != null)
            {
                string expStr = s.IsMaxLevel ? "MAX (Lv 30)" : $"{s.CurrentExp} / {s.ExpToNextLevel}";
                _charProgressText.text =
                    $"Máu (HP): {s.CurrentHp} / {s.MaxHP}\n" +
                    $"Thể lực (Stamina): {Mathf.RoundToInt(s.CurrentStamina)} / {Mathf.RoundToInt(s.MaxStamina)}\n" +
                    $"Kinh nghiệm (EXP): {expStr}";
            }

            if (_charStatsMainText != null)
            {
                string swordTxt = s.HasSword ? "Đã rút Kiếm Cổ" : "Chưa có vũ khí";
                _charStatsMainText.text =
                    $"Tấn công (ATK):  {Mathf.RoundToInt(s.TotalBaseAttack)}\n" +
                    $"Tỉ lệ Chí mạng:  {Mathf.RoundToInt(s.TotalCritChance * 100f)}%\n" +
                    $"Tốc độ đánh:     {s.AttackSpeedMultiplier:0.00}x\n" +
                    $"Giảm sát thương: {Mathf.RoundToInt(s.DamageReductionPercent * 100f)}%\n" +
                    $"Quái đã hạ:      {s.DefeatedMonsters}\n" +
                    $"Boss đã hạ:      {s.DefeatedBossIds.Count}\n" +
                    $"Điểm kỹ năng:    {s.UnspentSkillPoints}\n" +
                    $"Trang bị:        {swordTxt}";
            }
        }

        private void RefreshSkillsTab()
        {
            bool isActiveBranch = _activeSkillSubTab == 0;
            if (_subPanelActive != null) _subPanelActive.SetActive(isActiveBranch);
            if (_subPanelPassive != null) _subPanelPassive.SetActive(!isActiveBranch);
            if (_subBtnActiveImg != null) _subBtnActiveImg.color = isActiveBranch ? ColAmberGold : new Color(0.76f, 0.68f, 0.56f, 0.90f);
            if (_subBtnPassiveImg != null) _subBtnPassiveImg.color = !isActiveBranch ? ColAmberGold : new Color(0.76f, 0.68f, 0.56f, 0.90f);

            for (int i = 0; i < _activeMedallionFrames.Length; i++)
            {
                if (_activeMedallionFrames[i] == null) continue;
                bool sel = isActiveBranch && i == _selectedActiveIdx;
                _activeMedallionFrames[i].sprite = sel
                    ? (_theme != null && _theme.tabCircleActive != null ? _theme.tabCircleActive : _circleActiveSp)
                    : (_theme != null && _theme.tabCircleNormal != null ? _theme.tabCircleNormal : _circleNormalSp);
                _activeMedallionFrames[i].transform.localScale = sel ? Vector3.one * 1.10f : Vector3.one;
            }

            for (int i = 0; i < _passiveSlotFrames.Length; i++)
            {
                if (_passiveSlotFrames[i] == null) continue;
                bool sel = !isActiveBranch && i == _selectedPassiveIdx;
                _passiveSlotFrames[i].color = sel ? ColAmberGold : new Color(0.92f, 0.85f, 0.74f, 0.95f);
                _passiveSlotFrames[i].transform.localScale = sel ? Vector3.one * 1.07f : Vector3.one;
            }

            PlayerProgressState stats = PlayerProgressState.Instance;
            if (isActiveBranch)
            {
                string title = $"{ActiveSkillNames[_selectedActiveIdx]}  —  Cấp 0";
                string desc = ActiveSkillDescs[_selectedActiveIdx];
                if (_skillDetailTitle != null) _skillDetailTitle.text = title;
                if (_skillDetailBody != null) _skillDetailBody.text = desc;
                if (_sidebarParchmentTitle != null) _sidebarParchmentTitle.text = ActiveSkillNames[_selectedActiveIdx];
                if (_sidebarParchmentBody != null)
                    _sidebarParchmentBody.text = $"{desc}\n\nStamina tiêu hao: (Bước 3)\nĐiểm KN hiện có: {stats.UnspentSkillPoints}";
            }
            else
            {
                string title = $"{PassiveTalentNames[_selectedPassiveIdx]}  —  Cấp 0/{PassiveTalentMaxRanks[_selectedPassiveIdx]}";
                string desc = PassiveTalentDescs[_selectedPassiveIdx];
                if (_skillDetailTitle != null) _skillDetailTitle.text = title;
                if (_skillDetailBody != null) _skillDetailBody.text = desc;
                if (_sidebarParchmentTitle != null) _sidebarParchmentTitle.text = PassiveTalentNames[_selectedPassiveIdx];
                if (_sidebarParchmentBody != null)
                    _sidebarParchmentBody.text = $"{desc}\n\nATK: {Mathf.RoundToInt(stats.TotalBaseAttack)} → (Bước 3)\nCrit: {Mathf.RoundToInt(stats.TotalCritChance * 100f)}% → (Bước 3)";
            }
        }

        private void SyncSelectedMapNodeToCurrentScene()
        {
            string cur = SceneManager.GetActiveScene().name;
            for (int i = 0; i < MapNodes.Length; i++)
            {
                if (string.Equals(MapNodes[i].sceneName, cur, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedMapNodeIdx = i;
                    return;
                }
            }
        }

        private void RefreshWorldMapTab()
        {
            CheckpointInteractable standing = CheckpointManager.Instance.ActiveStandingCheckpoint;
            bool canTeleport = standing != null;
            PlayerProgressState stats = PlayerProgressState.Instance;
            string currentScene = SceneManager.GetActiveScene().name;

            if (_standingPillObj != null) _standingPillObj.SetActive(canTeleport);
            if (_standingPillText != null && canTeleport)
                _standingPillText.text = $"● Đang đứng tại: {standing.DisplayName} — Có thể dịch chuyển";

            if (_teleportRuleNotice != null)
            {
                _teleportRuleNotice.gameObject.SetActive(!canTeleport);
                _teleportRuleNotice.text = "Chỉ có thể dịch chuyển khi đang đứng tại Điểm Dịch Chuyển (Checkpoint).";
            }

            // Update pins on illustrated map
            for (int i = 0; i < MapNodes.Length && i < _mapPinImgs.Count; i++)
            {
                MapRegionNode node = MapNodes[i];
                bool hasCp = !string.IsNullOrEmpty(node.checkpointId);
                bool unlocked = hasCp && stats.IsCheckpointUnlocked(node.checkpointId);
                bool isSel = i == _selectedMapNodeIdx;

                Sprite customPin = unlocked
                    ? (_theme != null ? _theme.checkpointUnlockedIcon : null)
                    : (_theme != null ? _theme.checkpointLockedIcon : null);

                _mapPinImgs[i].sprite = customPin != null ? customPin : (unlocked ? _pinUnlockedSp : _pinLockedSp);
                if (!hasCp)
                    _mapPinImgs[i].color = isSel ? new Color(1f, 0.72f, 0.88f, 1f) : new Color(0.86f, 0.42f, 0.56f, 0.96f);
                else if (unlocked)
                    _mapPinImgs[i].color = node.checkpointId == CheckpointManager.PreBossCheckpointId
                        ? new Color(0.88f, 0.72f, 1.00f, 1f)
                        : Color.white;
                else
                    _mapPinImgs[i].color = new Color(0.72f, 0.68f, 0.64f, 0.90f);

                _mapPinImgs[i].transform.localScale = isSel ? Vector3.one * 1.24f : Vector3.one;

                if (_mapPlayerPin != null && string.Equals(currentScene, node.sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    RectTransform mapRt = (RectTransform)_mapPlayerPin.transform.parent;
                    Vector2 sz = mapRt.rect.size;
                    if (sz.x < 10f || sz.y < 10f) sz = new Vector2(848f, 324f);
                    _mapPlayerPin.rectTransform.anchoredPosition = new Vector2((node.normPos.x - 0.5f) * sz.x, (node.normPos.y - 0.5f) * sz.y + 20f);
                    _mapPlayerPin.gameObject.SetActive(true);
                }
            }

            // Bottom region description + left parchment mirror
            MapRegionNode selNode = MapNodes[Mathf.Clamp(_selectedMapNodeIdx, 0, MapNodes.Length - 1)];
            if (_mapDetailTitle != null) _mapDetailTitle.text = selNode.title;
            if (_mapDetailBody != null) _mapDetailBody.text = selNode.description;
            if (_sidebarParchmentTitle != null) _sidebarParchmentTitle.text = selNode.title;
            if (_sidebarParchmentBody != null)
            {
                string cpState = string.IsNullOrEmpty(selNode.checkpointId)
                    ? (stats.IsBossDefeated("boss_guardian_map1d") ? "Trạng thái: Đã hạ Boss" : "Trạng thái: Boss còn sống")
                    : (stats.IsCheckpointUnlocked(selNode.checkpointId) ? "Checkpoint: Đã mở khóa" : "Checkpoint: Chưa mở khóa");
                _sidebarParchmentBody.text = $"{selNode.description}\n\n{cpState}";
            }

            // Compact Checkpoint fast-travel buttons (strict Checkpoint-only rule)
            CheckpointDefinition[] defs = CheckpointManager.Definitions;
            for (int i = 0; i < defs.Length && i < _cpButtons.Count; i++)
            {
                CheckpointDefinition def = defs[i];
                bool unlocked = stats.IsCheckpointUnlocked(def.checkpointId);
                bool isHere = standing != null && standing.CheckpointId == def.checkpointId;
                bool interactable = canTeleport && unlocked && !isHere;

                _cpButtons[i].interactable = interactable;
                _cpButtonImgs[i].color = isHere
                    ? new Color(0.24f, 0.42f, 0.34f, 0.96f)
                    : (interactable ? new Color(0.46f, 0.30f, 0.16f, 0.98f) : new Color(0.22f, 0.15f, 0.10f, 0.85f));

                _cpStatusTexts[i].text = isHere ? "Đang ở đây" : (!unlocked ? "Chưa mở" : (!canTeleport ? "Bị khóa" : "Dịch chuyển →"));
                _cpStatusTexts[i].color = isHere
                    ? new Color(0.68f, 1.0f, 0.82f, 1f)
                    : (interactable ? ColAmberGold : ColMutedWarm);
            }
        }

        private void RefreshSystemTab()
        {
            PlayerProgressState s = PlayerProgressState.Instance;
            CheckpointDefinition lastDef = CheckpointManager.GetDefinition(s.LastCheckpointId);
            string cpName = lastDef != null ? lastDef.displayName : "Làng Mộc Khê";

            if (_saveStatusText != null)
            {
                _saveStatusText.text =
                    $"File lưu: {(SaveSystem.HasSaveFile() ? "save_slot0.json (Có sẵn)" : "Chưa có file lưu")}\n" +
                    $"Lần lưu gần nhất: {SaveSystem.LastSavedDisplay}\n" +
                    $"Checkpoint hồi sinh: {cpName}";
            }

            bool safeToSave = CheckpointManager.IsSafeToManualSave();
            if (_manualSaveBtn != null) _manualSaveBtn.interactable = safeToSave;
            if (_manualSaveLabel != null)
                _manualSaveLabel.text = safeToSave ? "Lưu thủ công" : "Không thể lưu khi đấu Boss";

            if (_deleteSaveLabel != null)
                _deleteSaveLabel.text = _confirmingDelete ? "Bấm lại để XÁC NHẬN xóa!" : "Xóa file lưu (Test lại từ đầu)";
        }

        private void OnManualSaveClicked()
        {
            if (!CheckpointManager.IsSafeToManualSave()) return;
            bool ok = SaveSystem.Save(PlayerProgressState.Instance);
            ShowToastInternal(ok ? "Đã lưu tiến trình vào save_slot0.json" : "Lưu thất bại!");
            RefreshSystemTab();
        }

        private void OnDeleteSaveClicked()
        {
            if (!_confirmingDelete)
            {
                _confirmingDelete = true;
                RefreshSystemTab();
                return;
            }

            SaveSystem.DeleteSave();
            PlayerProgressState.Instance.ResetForFreshSave();
            CloseMenuInternal();
            Map1CReturnSpawnAnchor.ClearReturnRedirect();
            TriggerTransitionFade(0.42f);
            ShowToastInternal("Đã xóa file lưu — bắt đầu lại từ Làng Mộc Khê!");
            SceneManager.LoadScene("Map1A_MocKhe");
        }

        private static void EnsureEventSystem()
        {
            EventSystem es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
                DontDestroyOnLoad(esGo);
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                BaseInputModule legacy = es.GetComponent<BaseInputModule>();
                if (legacy != null) Destroy(legacy);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("ESC_Menu_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Full-screen dim overlay (starts inactive immediately)
            _menuOverlay = new GameObject("ESC_Menu_Overlay", typeof(RectTransform));
            _menuOverlay.transform.SetParent(canvasGo.transform, false);
            _menuOverlay.SetActive(false);
            Stretch((RectTransform)_menuOverlay.transform, 0f, 0f, 0f, 0f);
            Image dim = _menuOverlay.AddComponent<Image>();
            dim.color = new Color(0.08f, 0.05f, 0.03f, 0.72f);

            // Root container holding Top Tabs + Main Wood Panel + Footer Hints
            GameObject root = new GameObject("ESC_Root", typeof(RectTransform));
            root.transform.SetParent(_menuOverlay.transform, false);
            RectTransform rrt = (RectTransform)root.transform;
            rrt.anchorMin = new Vector2(0.5f, 0.5f);
            rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = new Vector2(1200f, 760f);

            // 1. Top Centered 6 Circular Wooden Icon Tabs
            BuildTopIconTabBar(root.transform);

            // 2. Main Warm Chestnut Wood Frame (1180 x 612)
            GameObject window = new GameObject("ESC_WoodWindow", typeof(RectTransform));
            window.transform.SetParent(root.transform, false);
            PlaceTopLeft((RectTransform)window.transform, 10f, -88f, 1180f, 612f);
            Image winImg = window.AddComponent<Image>();
            winImg.sprite = _theme != null && _theme.woodPanelFrame != null ? _theme.woodPanelFrame : _woodFrameSp;

            // 3. Persistent Left Sidebar (260 x 568)
            BuildLeftSidebar(window.transform);

            // 4. Right Content Area (868 x 568)
            GameObject rightHost = new GameObject("Right_ContentHost", typeof(RectTransform));
            rightHost.transform.SetParent(window.transform, false);
            PlaceTopLeft((RectTransform)rightHost.transform, 288f, -22f, 868f, 568f);

            for (int i = 0; i < 6; i++)
            {
                GameObject p = new GameObject($"Panel_Tab_{i}", typeof(RectTransform));
                p.transform.SetParent(rightHost.transform, false);
                Stretch((RectTransform)p.transform, 0f, 0f, 0f, 0f);
                _tabPanels[i] = p;
            }

            BuildCharacterTab(_tabPanels[TabCharacter].transform);
            BuildSkillsTab(_tabPanels[TabSkills].transform);
            BuildInventoryTab(_tabPanels[TabInventory].transform);
            BuildQuestsTab(_tabPanels[TabQuests].transform);
            BuildWorldMapTab(_tabPanels[TabWorldMap].transform);
            BuildSystemTab(_tabPanels[TabSystem].transform);

            // 5. Bottom Pill Footer Bar
            BuildFooterHints(root.transform);

            // Toast Notification (top-center, warm wood & gold trim)
            _toastRoot = new GameObject("Toast_Banner", typeof(RectTransform));
            _toastRoot.transform.SetParent(canvasGo.transform, false);
            RectTransform trt = (RectTransform)_toastRoot.transform;
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -24f);
            trt.sizeDelta = new Vector2(500f, 48f);
            Image toastImg = _toastRoot.AddComponent<Image>();
            toastImg.sprite = _cocoaCardSp;
            toastImg.color = new Color(1f, 0.96f, 0.88f, 0.98f);
            _toastGroup = _toastRoot.AddComponent<CanvasGroup>();
            _toastGroup.blocksRaycasts = false;
            _toastText = CreateText(_toastRoot.transform, "Toast_Text", 18, FontStyle.Bold, TextAnchor.MiddleCenter, ColAmberGold, "");
            Stretch(_toastText.rectTransform, 16f, 4f, -16f, -4f);
            _toastRoot.SetActive(false);

            // Full-screen transition fade
            GameObject fadeGo = new GameObject("Transition_Fade", typeof(RectTransform));
            fadeGo.transform.SetParent(canvasGo.transform, false);
            _fadeOverlay = fadeGo.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.08f, 0.05f, 0.03f, 0f);
            _fadeOverlay.raycastTarget = false;
            Stretch(_fadeOverlay.rectTransform, 0f, 0f, 0f, 0f);
            fadeGo.SetActive(false);
        }

        private void BuildTopIconTabBar(Transform parent)
        {
            const float tabSize = 66f;
            const float spacing = 94f;
            float totalW = (TabLabels.Length - 1) * spacing + tabSize;
            float startX = (1200f - totalW) * 0.5f;

            Sprite[] themeIcons =
            {
                _theme != null ? _theme.iconCharacter : null,
                _theme != null ? _theme.iconSkills : null,
                _theme != null ? _theme.iconInventory : null,
                _theme != null ? _theme.iconQuests : null,
                _theme != null ? _theme.iconWorldMap : null,
                _theme != null ? _theme.iconSystem : null
            };

            for (int i = 0; i < TabLabels.Length; i++)
            {
                int captured = i;
                GameObject btnGo = new GameObject($"Tab_{TabLabels[i]}", typeof(RectTransform));
                btnGo.transform.SetParent(parent, false);
                RectTransform brt = (RectTransform)btnGo.transform;
                PlaceTopLeft(brt, startX + i * spacing, -10f, tabSize, tabSize);

                Image frameImg = btnGo.AddComponent<Image>();
                frameImg.sprite = _theme != null && _theme.tabCircleNormal != null ? _theme.tabCircleNormal : _circleNormalSp;
                Button btn = btnGo.AddComponent<Button>();
                btn.onClick.AddListener(() => SelectTab(captured));

                GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(btnGo.transform, false);
                RectTransform irt = (RectTransform)iconGo.transform;
                irt.anchorMin = new Vector2(0.5f, 0.5f);
                irt.anchorMax = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(36f, 36f);
                Image iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = themeIcons[i] != null ? themeIcons[i] : _tabFallbackIcons[i];
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                _tabButtons[i] = btn;
                _tabFrameImgs[i] = frameImg;
                _tabIconImgs[i] = iconImg;
            }
        }

        private void BuildLeftSidebar(Transform parent)
        {
            GameObject side = CreateCocoaCard(parent, "Left_Sidebar", new Vector2(22f, -22f), new Vector2(252f, 568f));

            // 1. Top Ribbon Banner showing active tab title
            GameObject ribbon = new GameObject("Ribbon_Header", typeof(RectTransform));
            ribbon.transform.SetParent(side.transform, false);
            PlaceTopLeft((RectTransform)ribbon.transform, 10f, -12f, 232f, 44f);
            Image ribImg = ribbon.AddComponent<Image>();
            ribImg.sprite = _theme != null && _theme.ribbonHeaderFrame != null ? _theme.ribbonHeaderFrame : _ribbonSp;
            _sidebarRibbonTitle = CreateText(ribbon.transform, "RibbonTitle", 20, FontStyle.Bold, TextAnchor.MiddleCenter, ColInkDark, "Nhân vật", useOutline: false);
            Stretch(_sidebarRibbonTitle.rectTransform, 10f, 4f, -10f, -4f);

            // 2. Character Card: AREN, Lv X, Portrait, SP badge
            GameObject charCard = CreateCocoaCard(side.transform, "Aren_Card", new Vector2(14f, -68f), new Vector2(224f, 212f));
            Text nameTxt = CreateText(charCard.transform, "ArenName", 22, FontStyle.Bold, TextAnchor.MiddleCenter, ColAmberGold, "AREN");
            PlaceTopLeft(nameTxt.rectTransform, 12f, -8f, 200f, 28f);

            GameObject portBox = new GameObject("PortraitFrame", typeof(RectTransform));
            portBox.transform.SetParent(charCard.transform, false);
            PlaceTopLeft((RectTransform)portBox.transform, 52f, -42f, 120f, 120f);
            Image pbImg = portBox.AddComponent<Image>();
            pbImg.sprite = _theme != null && _theme.slotFrame != null ? _theme.slotFrame : _slotSp;

            GameObject pImgGo = new GameObject("ArenPortrait", typeof(RectTransform));
            pImgGo.transform.SetParent(portBox.transform, false);
            Stretch((RectTransform)pImgGo.transform, 8f, 8f, -8f, -8f);
            _sidebarPortraitImg = pImgGo.AddComponent<Image>();
            _sidebarPortraitImg.preserveAspect = true;
            _sidebarPortraitImg.raycastTarget = false;

            _sidebarLevelBadge = CreateText(charCard.transform, "LvBadge", 16, FontStyle.Bold, TextAnchor.MiddleLeft, ColWarmCream, "Lv 1");
            PlaceTopLeft(_sidebarLevelBadge.rectTransform, 14f, -172f, 102f, 28f);

            _sidebarSpBadge = CreateText(charCard.transform, "SpBadge", 14, FontStyle.Bold, TextAnchor.MiddleRight, ColAmberGold, "Điểm KN: 0");
            PlaceTopLeft(_sidebarSpBadge.rectTransform, 106f, -172f, 104f, 28f);

            // 3. Bottom Aged Parchment Info Box
            GameObject parch = new GameObject("Parchment_Box", typeof(RectTransform));
            parch.transform.SetParent(side.transform, false);
            PlaceTopLeft((RectTransform)parch.transform, 14f, -294f, 224f, 258f);
            Image pImg = parch.AddComponent<Image>();
            pImg.sprite = _theme != null && _theme.parchmentBoxFrame != null ? _theme.parchmentBoxFrame : _parchmentSp;

            _sidebarParchmentTitle = CreateText(parch.transform, "Title", 18, FontStyle.Bold, TextAnchor.MiddleLeft, ColInkDark, "Thông tin", useOutline: false);
            PlaceTopLeft(_sidebarParchmentTitle.rectTransform, 16f, -14f, 192f, 26f);

            _sidebarParchmentBody = CreateText(parch.transform, "Body", 14, FontStyle.Normal, TextAnchor.UpperLeft, ColInkDark, "", useOutline: false);
            PlaceTopLeft(_sidebarParchmentBody.rectTransform, 16f, -46f, 192f, 198f);
        }

        private void BuildCharacterTab(Transform parent)
        {
            GameObject barCard = CreateCocoaCard(parent, "Vitals_Card", new Vector2(0f, 0f), new Vector2(868f, 210f));
            PlaceTopLeft(CreateText(barCard.transform, "H", 22, FontStyle.Bold, TextAnchor.MiddleLeft, ColAmberGold, "Hồ sơ Nhân vật — AREN").rectTransform, 24f, -16f, 520f, 32f);

            _charHpFill = CreateStatBar(barCard.transform, "HP", new Vector2(24f, -64f), new Vector2(460f, 26f), new Color(0.84f, 0.22f, 0.24f, 1f));
            _charStamFill = CreateStatBar(barCard.transform, "Stamina", new Vector2(24f, -104f), new Vector2(460f, 20f), new Color(0.28f, 0.78f, 0.42f, 1f));
            _charExpFill = CreateStatBar(barCard.transform, "EXP", new Vector2(24f, -140f), new Vector2(460f, 14f), new Color(0.28f, 0.68f, 0.96f, 1f));
            _charExpFillImg = _charExpFill.GetComponent<Image>();

            _charProgressText = CreateText(barCard.transform, "ProgressTxt", 16, FontStyle.Bold, TextAnchor.UpperLeft, ColWarmCream, "");
            PlaceTopLeft(_charProgressText.rectTransform, 514f, -62f, 330f, 118f);

            GameObject statsCard = CreateCocoaCard(parent, "Stats_Sheet", new Vector2(0f, -226f), new Vector2(868f, 342f));
            PlaceTopLeft(CreateText(statsCard.transform, "H", 20, FontStyle.Bold, TextAnchor.MiddleLeft, ColAmberGold, "Chỉ số Chiến đấu & Thành tích").rectTransform, 24f, -16f, 520f, 30f);

            _charStatsMainText = CreateText(statsCard.transform, "StatsTxt", 19, FontStyle.Normal, TextAnchor.UpperLeft, ColWarmCream, "");
            _charStatsMainText.lineSpacing = 1.45f;
            PlaceTopLeft(_charStatsMainText.rectTransform, 28f, -64f, 800f, 252f);
        }

        private void BuildSkillsTab(Transform parent)
        {
            // Left vertical sub-tabs column (between sidebar and main skill grid)
            GameObject subCol = CreateCocoaCard(parent, "Skill_SubTabs", new Vector2(0f, 0f), new Vector2(126f, 412f));

            GameObject actBtnGo = new GameObject("SubTab_Active", typeof(RectTransform));
            actBtnGo.transform.SetParent(subCol.transform, false);
            PlaceTopLeft((RectTransform)actBtnGo.transform, 10f, -24f, 106f, 102f);
            _subBtnActiveImg = actBtnGo.AddComponent<Image>();
            _subBtnActiveImg.sprite = _theme != null && _theme.slotFrame != null ? _theme.slotFrame : _slotSp;
            _subBtnActive = actBtnGo.AddComponent<Button>();
            _subBtnActive.onClick.AddListener(() => { _activeSkillSubTab = 0; RefreshSkillsTab(); });
            Image actIcon = CreateSubIcon(actBtnGo.transform, _theme != null && _theme.iconActiveSkillTab != null ? _theme.iconActiveSkillTab : _iconActiveSubSp);
            actIcon.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            actIcon.raycastTarget = false;
            PlaceTopLeft(CreateText(actBtnGo.transform, "Lbl", 14, FontStyle.Bold, TextAnchor.MiddleCenter, ColWarmCream, "Kỹ Năng").rectTransform, 4f, -72f, 98f, 24f);

            GameObject pasBtnGo = new GameObject("SubTab_Passive", typeof(RectTransform));
            pasBtnGo.transform.SetParent(subCol.transform, false);
            PlaceTopLeft((RectTransform)pasBtnGo.transform, 10f, -150f, 106f, 102f);
            _subBtnPassiveImg = pasBtnGo.AddComponent<Image>();
            _subBtnPassiveImg.sprite = _theme != null && _theme.slotFrame != null ? _theme.slotFrame : _slotSp;
            _subBtnPassive = pasBtnGo.AddComponent<Button>();
            _subBtnPassive.onClick.AddListener(() => { _activeSkillSubTab = 1; RefreshSkillsTab(); });
            Image pasIcon = CreateSubIcon(pasBtnGo.transform, _theme != null && _theme.iconPassiveTalentTab != null ? _theme.iconPassiveTalentTab : _iconPassiveSubSp);
            pasIcon.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            pasIcon.raycastTarget = false;
            PlaceTopLeft(CreateText(pasBtnGo.transform, "Lbl", 14, FontStyle.Bold, TextAnchor.MiddleCenter, ColWarmCream, "Thiên Phú").rectTransform, 4f, -72f, 98f, 24f);

            PlaceTopLeft(CreateText(subCol.transform, "EqHint", 12, FontStyle.Bold, TextAnchor.MiddleCenter, ColMutedWarm, "Trang bị:\n3 Chủ động\n3 Bị động\n(Bước 3)").rectTransform, 8f, -296f, 110f, 96f);

            // Right main skills card
            GameObject mainCard = CreateCocoaCard(parent, "Skills_MainCard", new Vector2(142f, 0f), new Vector2(726f, 412f));

            // Sub-panel 0: Active — 5 circular medallions connected by bronze line
            _subPanelActive = new GameObject("SubPanel_Active", typeof(RectTransform));
            _subPanelActive.transform.SetParent(mainCard.transform, false);
            Stretch((RectTransform)_subPanelActive.transform, 0f, 0f, 0f, 0f);
            PlaceTopLeft(CreateText(_subPanelActive.transform, "Header", 22, FontStyle.Bold, TextAnchor.MiddleCenter, ColAmberGold, "Kỹ Năng Chủ Động (5) — Mở nâng cấp ở Bước 3").rectTransform, 20f, -20f, 686f, 34f);

            GameObject conn = new GameObject("ConnectorLine", typeof(RectTransform));
            conn.transform.SetParent(_subPanelActive.transform, false);
            PlaceTopLeft((RectTransform)conn.transform, 96f, -152f, 534f, 8f);
            Image connImg = conn.AddComponent<Image>();
            connImg.color = ColBronzeBorder;

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                GameObject med = new GameObject($"ActiveSkill_{i}", typeof(RectTransform));
                med.transform.SetParent(_subPanelActive.transform, false);
                PlaceTopLeft((RectTransform)med.transform, 48f + i * 130f, -106f, 96f, 96f);
                Image mImg = med.AddComponent<Image>();
                mImg.sprite = _theme != null && _theme.tabCircleNormal != null ? _theme.tabCircleNormal : _circleNormalSp;
                Button btn = med.AddComponent<Button>();
                btn.onClick.AddListener(() => { _selectedActiveIdx = idx; RefreshSkillsTab(); });
                _activeMedallionFrames[i] = mImg;

                CreateSubIcon(med.transform, _iconActiveSubSp).rectTransform.anchoredPosition = new Vector2(0f, 2f);
                PlaceTopLeft(CreateText(_subPanelActive.transform, $"Name_{i}", 14, FontStyle.Bold, TextAnchor.MiddleCenter, ColWarmCream, ActiveSkillNames[i]).rectTransform, 32f + i * 130f, -214f, 128f, 26f);
                PlaceTopLeft(CreateText(_subPanelActive.transform, $"Rank_{i}", 13, FontStyle.Normal, TextAnchor.MiddleCenter, ColMutedWarm, "Cấp 0").rectTransform, 32f + i * 130f, -242f, 128f, 22f);
            }

            PlaceTopLeft(CreateText(_subPanelActive.transform, "LoadoutHint", 15, FontStyle.Bold, TextAnchor.MiddleCenter, ColMutedWarm,
                "3 ô Kỹ năng Chủ động trang bị: [Ô 1]   [Ô 2]   [Ô 3]   (Mở khóa ở Bước 3)").rectTransform, 24f, -330f, 678f, 34f);

            // Sub-panel 1: Passive — 5x2 square talent grid with 0/5 & 0/3 counters
            _subPanelPassive = new GameObject("SubPanel_Passive", typeof(RectTransform));
            _subPanelPassive.transform.SetParent(mainCard.transform, false);
            Stretch((RectTransform)_subPanelPassive.transform, 0f, 0f, 0f, 0f);
            PlaceTopLeft(CreateText(_subPanelPassive.transform, "Header", 22, FontStyle.Bold, TextAnchor.MiddleCenter, ColAmberGold, "Thiên Phú Bị Động (5×2) — Mở nâng cấp ở Bước 3").rectTransform, 20f, -18f, 686f, 34f);

            for (int row = 0; row < 2; row++)
            {
                GameObject rowLine = new GameObject($"RowLine_{row}", typeof(RectTransform));
                rowLine.transform.SetParent(_subPanelPassive.transform, false);
                PlaceTopLeft((RectTransform)rowLine.transform, 86f, -124f - row * 144f, 554f, 6f);
                rowLine.AddComponent<Image>().color = ColBronzeBorder;

                for (int col = 0; col < 5; col++)
                {
                    int idx = row * 5 + col;
                    GameObject sq = new GameObject($"PassiveTalent_{idx}", typeof(RectTransform));
                    sq.transform.SetParent(_subPanelPassive.transform, false);
                    PlaceTopLeft((RectTransform)sq.transform, 52f + col * 130f, -84f - row * 144f, 84f, 84f);
                    Image sImg = sq.AddComponent<Image>();
                    sImg.sprite = _theme != null && _theme.slotFrame != null ? _theme.slotFrame : _slotSp;
                    Button btn = sq.AddComponent<Button>();
                    btn.onClick.AddListener(() => { _selectedPassiveIdx = idx; RefreshSkillsTab(); });
                    _passiveSlotFrames[idx] = sImg;

                    CreateSubIcon(sq.transform, _iconPassiveSubSp).rectTransform.anchoredPosition = new Vector2(0f, 2f);
                    PlaceTopLeft(CreateText(_subPanelPassive.transform, $"Cnt_{idx}", 13, FontStyle.Bold, TextAnchor.MiddleCenter, ColAmberGold, $"0/{PassiveTalentMaxRanks[idx]}").rectTransform, 40f + col * 130f, -172f - row * 144f, 108f, 20f);
                    PlaceTopLeft(CreateText(_subPanelPassive.transform, $"Nm_{idx}", 12, FontStyle.Normal, TextAnchor.MiddleCenter, ColWarmCream, PassiveTalentNames[idx]).rectTransform, 36f + col * 130f, -192f - row * 144f, 116f, 20f);
                }
            }

            // Bottom Selected Skill / Talent Detail Bar
            GameObject detail = CreateCocoaCard(parent, "Skill_DetailBar", new Vector2(0f, -430f), new Vector2(868f, 138f));
            _skillDetailTitle = CreateText(detail.transform, "Title", 20, FontStyle.Bold, TextAnchor.MiddleLeft, ColAmberGold, "");
            PlaceTopLeft(_skillDetailTitle.rectTransform, 24f, -16f, 820f, 30f);
            _skillDetailBody = CreateText(detail.transform, "Body", 16, FontStyle.Normal, TextAnchor.UpperLeft, ColWarmCream, "");
            PlaceTopLeft(_skillDetailBody.rectTransform, 24f, -54f, 820f, 68f);
        }

        private void BuildInventoryTab(Transform parent)
        {
            string[] cats = { "Tiêu hao", "Nguyên liệu", "Trang bị" };
            for (int c = 0; c < cats.Length; c++)
            {
                GameObject card = CreateCocoaCard(parent, $"InvCat_{c}", new Vector2(c * 294f, 0f), new Vector2(280f, 446f));
                PlaceTopLeft(CreateText(card.transform, "H", 20, FontStyle.Bold, TextAnchor.MiddleCenter, ColAmberGold, cats[c]).rectTransform, 14f, -16f, 252f, 30f);

                for (int r = 0; r < 4; r++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        GameObject slot = new GameObject($"Slot_{r}_{col}", typeof(RectTransform));
                        slot.transform.SetParent(card.transform, false);
                        PlaceTopLeft((RectTransform)slot.transform, 22f + col * 82f, -66f - r * 86f, 72f, 72f);
                        Image sImg = slot.AddComponent<Image>();
                        sImg.sprite = _theme != null && _theme.slotFrame != null ? _theme.slotFrame : _slotSp;
                        sImg.color = new Color(0.86f, 0.78f, 0.68f, 0.88f);
                    }
                }
            }

            GameObject noteBar = CreateCocoaCard(parent, "Inv_Note", new Vector2(0f, -464f), new Vector2(868f, 104f));
            Text note = CreateText(noteBar.transform, "NoteText", 17, FontStyle.Bold, TextAnchor.MiddleCenter, ColWarmCream,
                "Hệ thống kho đồ, vật phẩm tiêu hao & chế tạo sẽ mở ở Bước 5.");
            Stretch(note.rectTransform, 20f, 10f, -20f, -10f);
        }

        private void BuildQuestsTab(Transform parent)
        {
            GameObject listCard = CreateCocoaCard(parent, "Quest_JournalList", new Vector2(0f, 0f), new Vector2(868f, 412f));
            PlaceTopLeft(CreateText(listCard.transform, "Header", 22, FontStyle.Bold, TextAnchor.MiddleCenter, ColAmberGold, "Nhật Ký Hành Trình — Chương 1").rectTransform, 20f, -14f, 828f, 34f);

            string[] titles = { "Hành trình khởi đầu tại Làng Mộc Khê", "Bí ẩn thanh Kiếm Cổ ở Kiếm Tràng", "Cổng Đền & Hộ Vệ Cổ Đền" };
            string[] states = { "Sẵn sàng (Bước 4)", "Chờ nối NPC", "Chờ nối NPC" };
            for (int i = 0; i < titles.Length; i++)
            {
                GameObject row = CreateCocoaCard(listCard.transform, $"QuestRow_{i}", new Vector2(24f, -68f - i * 96f), new Vector2(820f, 80f));
                PlaceTopLeft(CreateText(row.transform, "Title", 18, FontStyle.Bold, TextAnchor.MiddleLeft, ColWarmCream, titles[i]).rectTransform, 24f, -14f, 560f, 28f);
                PlaceTopLeft(CreateText(row.transform, "State", 14, FontStyle.Bold, TextAnchor.MiddleRight, ColAmberGold, states[i]).rectTransform, 580f, -24f, 214f, 28f);
                PlaceTopLeft(CreateText(row.transform, "Sub", 14, FontStyle.Normal, TextAnchor.MiddleLeft, ColMutedWarm, "Đang chờ hệ thống hội thoại NPC (Bước 4).").rectTransform, 24f, -44f, 540f, 22f);
            }

            GameObject descBox = new GameObject("Quest_DescParchment", typeof(RectTransform));
            descBox.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)descBox.transform, 0f, -430f, 868f, 138f);
            descBox.AddComponent<Image>().sprite = _theme != null && _theme.parchmentBoxFrame != null ? _theme.parchmentBoxFrame : _parchmentSp;
            Text body = CreateText(descBox.transform, "Body", 16, FontStyle.Bold, TextAnchor.MiddleCenter, ColInkDark,
                "Chưa có nhiệm vụ đang theo dõi (sẽ nối với 10 NPC tại Làng Mộc Khê ở Bước 4).", useOutline: false);
            Stretch(body.rectTransform, 28f, 16f, -28f, -16f);
        }

        private void BuildWorldMapTab(Transform parent)
        {
            // Top: Illustrated World Map frame (replaces raw RenderTexture camera snapshot!)
            GameObject mapCard = CreateCocoaCard(parent, "WorldMap_Frame", new Vector2(0f, 0f), new Vector2(868f, 344f));
            GameObject mapArea = new GameObject("WorldMap_Canvas", typeof(RectTransform));
            mapArea.transform.SetParent(mapCard.transform, false);
            Stretch((RectTransform)mapArea.transform, 10f, 10f, -10f, -10f);
            Image mapImg = mapArea.AddComponent<Image>();
            mapImg.sprite = _theme != null && _theme.worldMapSprite != null ? _theme.worldMapSprite : _worldMapDiagramSp;

            _mapPinImgs.Clear();
            Rect mapBounds = new Rect(0f, 0f, 848f, 324f);
            for (int i = 0; i < MapNodes.Length; i++)
            {
                int idx = i;
                MapRegionNode node = MapNodes[i];
                GameObject pinGo = new GameObject($"Pin_{node.sceneName}", typeof(RectTransform));
                pinGo.transform.SetParent(mapArea.transform, false);
                RectTransform prt = (RectTransform)pinGo.transform;
                prt.anchorMin = new Vector2(0.5f, 0.5f);
                prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.sizeDelta = new Vector2(30f, 30f);
                prt.anchoredPosition = new Vector2((node.normPos.x - 0.5f) * mapBounds.width, (node.normPos.y - 0.5f) * mapBounds.height);

                Image pImg = pinGo.AddComponent<Image>();
                pImg.sprite = _pinLockedSp;
                Button pBtn = pinGo.AddComponent<Button>();
                pBtn.onClick.AddListener(() => { _selectedMapNodeIdx = idx; RefreshWorldMapTab(); });
                _mapPinImgs.Add(pImg);

                GameObject lblGo = new GameObject($"PinLbl_{i}", typeof(RectTransform));
                lblGo.transform.SetParent(mapArea.transform, false);
                RectTransform lrt = (RectTransform)lblGo.transform;
                lrt.anchorMin = new Vector2(0.5f, 0.5f);
                lrt.anchorMax = new Vector2(0.5f, 0.5f);
                lrt.sizeDelta = new Vector2(180f, 24f);
                lrt.anchoredPosition = prt.anchoredPosition + new Vector2(0f, -26f);
                Text lt = lblGo.AddComponent<Text>();
                lt.font = _font;
                lt.fontSize = 14;
                lt.fontStyle = FontStyle.Bold;
                lt.alignment = TextAnchor.MiddleCenter;
                lt.color = ColInkDark;
                lt.text = node.title;
                lt.raycastTarget = false;
                Outline ol = lblGo.AddComponent<Outline>();
                ol.effectColor = new Color(0.95f, 0.90f, 0.78f, 0.85f);
                ol.effectDistance = new Vector2(1f, -1f);
            }

            // Player indicator pin
            GameObject pMarkerGo = new GameObject("Aren_MapPin", typeof(RectTransform));
            pMarkerGo.transform.SetParent(mapArea.transform, false);
            RectTransform pmrt = (RectTransform)pMarkerGo.transform;
            pmrt.anchorMin = new Vector2(0.5f, 0.5f);
            pmrt.anchorMax = new Vector2(0.5f, 0.5f);
            pmrt.sizeDelta = new Vector2(22f, 22f);
            _mapPlayerPin = pMarkerGo.AddComponent<Image>();
            _mapPlayerPin.sprite = _theme != null && _theme.playerMarkerIcon != null ? _theme.playerMarkerIcon : _playerPinSp;
            _mapPlayerPin.raycastTarget = false;

            // Middle: Compact Checkpoint Fast-Travel Strip + Standing Pill / Lock Notice
            GameObject travelBar = CreateCocoaCard(parent, "FastTravel_Strip", new Vector2(0f, -356f), new Vector2(868f, 112f));

            _standingPillObj = new GameObject("Standing_Pill", typeof(RectTransform));
            _standingPillObj.transform.SetParent(travelBar.transform, false);
            PlaceTopLeft((RectTransform)_standingPillObj.transform, 16f, -10f, 836f, 28f);
            _standingPillObj.AddComponent<Image>().color = new Color(0.18f, 0.36f, 0.26f, 0.94f);
            _standingPillText = CreateText(_standingPillObj.transform, "PillTxt", 14, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.76f, 1.0f, 0.86f, 1f), "");
            Stretch(_standingPillText.rectTransform, 14f, 0f, -14f, 0f);

            _teleportRuleNotice = CreateText(travelBar.transform, "RuleNotice", 14, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(1.0f, 0.78f, 0.46f, 1f),
                "Chỉ có thể dịch chuyển khi đang đứng tại Điểm Dịch Chuyển (Checkpoint).");
            PlaceTopLeft(_teleportRuleNotice.rectTransform, 18f, -10f, 832f, 28f);

            _cpButtons.Clear();
            _cpButtonImgs.Clear();
            _cpStatusTexts.Clear();
            CheckpointDefinition[] defs = CheckpointManager.Definitions;
            for (int i = 0; i < defs.Length; i++)
            {
                string cpId = defs[i].checkpointId;
                GameObject bGo = new GameObject($"CP_Btn_{cpId}", typeof(RectTransform));
                bGo.transform.SetParent(travelBar.transform, false);
                PlaceTopLeft((RectTransform)bGo.transform, 16f + i * 282f, -44f, 272f, 54f);
                Image bImg = bGo.AddComponent<Image>();
                bImg.sprite = _cocoaCardSp;
                Button btn = bGo.AddComponent<Button>();
                btn.onClick.AddListener(() => CheckpointManager.Instance.TryTeleportToCheckpoint(cpId));

                PlaceTopLeft(CreateText(bGo.transform, "Name", 15, FontStyle.Bold, TextAnchor.MiddleLeft, ColWarmCream, defs[i].displayName).rectTransform, 12f, -6f, 248f, 22f);
                Text st = CreateText(bGo.transform, "Status", 13, FontStyle.Bold, TextAnchor.MiddleLeft, ColAmberGold, "");
                PlaceTopLeft(st.rectTransform, 12f, -28f, 248f, 20f);

                _cpButtons.Add(btn);
                _cpButtonImgs.Add(bImg);
                _cpStatusTexts.Add(st);
            }

            // Bottom: Region Description Bar
            GameObject descCard = CreateCocoaCard(parent, "Map_RegionDesc", new Vector2(0f, -480f), new Vector2(868f, 88f));
            _mapDetailTitle = CreateText(descCard.transform, "Title", 18, FontStyle.Bold, TextAnchor.MiddleLeft, ColAmberGold, "Làng Mộc Khê");
            PlaceTopLeft(_mapDetailTitle.rectTransform, 20f, -10f, 828f, 26f);
            _mapDetailBody = CreateText(descCard.transform, "Body", 15, FontStyle.Normal, TextAnchor.MiddleLeft, ColWarmCream, "");
            PlaceTopLeft(_mapDetailBody.rectTransform, 20f, -38f, 828f, 38f);
        }

        private void BuildSystemTab(Transform parent)
        {
            GameObject card = CreateCocoaCard(parent, "System_Card", new Vector2(124f, -38f), new Vector2(620f, 492f));
            PlaceTopLeft(CreateText(card.transform, "H", 24, FontStyle.Bold, TextAnchor.MiddleCenter, ColAmberGold, "Hệ Thống & Lưu Trữ").rectTransform, 20f, -24f, 580f, 36f);

            _saveStatusText = CreateText(card.transform, "SaveStatus", 17, FontStyle.Normal, TextAnchor.UpperCenter, ColWarmCream, "");
            _saveStatusText.lineSpacing = 1.4f;
            PlaceTopLeft(_saveStatusText.rectTransform, 34f, -84f, 552f, 108f);

            CreateActionButton(card.transform, "Btn_Resume", new Vector2(110f, -220f), new Vector2(400f, 56f),
                new Color(0.24f, 0.42f, 0.30f, 0.98f), "Tiếp tục (ESC)", CloseMenuInternal, out _);

            _manualSaveBtn = CreateActionButton(card.transform, "Btn_Save", new Vector2(110f, -296f), new Vector2(400f, 56f),
                new Color(0.46f, 0.32f, 0.16f, 0.98f), "Lưu thủ công", OnManualSaveClicked, out _manualSaveLabel);

            CreateActionButton(card.transform, "Btn_Delete", new Vector2(110f, -372f), new Vector2(400f, 56f),
                new Color(0.50f, 0.18f, 0.16f, 0.98f), "Xóa file lưu (Test lại từ đầu)", OnDeleteSaveClicked, out _deleteSaveLabel);
        }

        private void BuildFooterHints(Transform parent)
        {
            GameObject bar = new GameObject("Footer_Hints", typeof(RectTransform));
            bar.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)bar.transform, 240f, -712f, 720f, 36f);
            bar.AddComponent<Image>().sprite = _cocoaCardSp;
            Text hint = CreateText(bar.transform, "HintTxt", 15, FontStyle.Bold, TextAnchor.MiddleCenter, ColWarmCream,
                "[ESC] Thoát Menu   ·   [Q] / [E] Đổi Tab   ·   [Click] Chọn");
            Stretch(hint.rectTransform, 12f, 0f, -12f, 0f);
        }

        private RectTransform CreateStatBar(Transform parent, string name, Vector2 pos, Vector2 size, Color fillCol)
        {
            GameObject track = new GameObject($"Bar_{name}", typeof(RectTransform));
            track.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)track.transform, pos.x, pos.y, size.x, size.y);
            Image bg = track.AddComponent<Image>();
            bg.sprite = _slotSp;
            bg.color = new Color(0.24f, 0.16f, 0.10f, 1f);

            GameObject area = new GameObject("Area", typeof(RectTransform));
            area.transform.SetParent(track.transform, false);
            Stretch((RectTransform)area.transform, 3f, 3f, -3f, -3f);

            GameObject fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(area.transform, false);
            RectTransform rt = (RectTransform)fill.transform;
            Stretch(rt, 0f, 0f, 0f, 0f);
            Image fi = fill.AddComponent<Image>();
            fi.color = fillCol;
            return rt;
        }

        private Image CreateSubIcon(Transform parent, Sprite sprite)
        {
            GameObject go = new GameObject("SubIcon", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(40f, 40f);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private GameObject CreateCocoaCard(Transform parent, string name, Vector2 topLeft, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)go.transform, topLeft.x, topLeft.y, size.x, size.y);
            go.AddComponent<Image>().sprite = _cocoaCardSp;
            return go;
        }

        private Button CreateActionButton(Transform parent, string name, Vector2 topLeft, Vector2 size, Color bgColor, string label, UnityEngine.Events.UnityAction onClick, out Text labelText)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)go.transform, topLeft.x, topLeft.y, size.x, size.y);
            Image img = go.AddComponent<Image>();
            img.sprite = _cocoaCardSp;
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            labelText = CreateText(go.transform, "Label", 18, FontStyle.Bold, TextAnchor.MiddleCenter, ColWarmCream, label);
            Stretch(labelText.rectTransform, 10f, 0f, -10f, 0f);
            return btn;
        }

        private Text CreateText(Transform parent, string name, int size, FontStyle style, TextAnchor align, Color color, string content, bool useOutline = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = _font;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = color;
            t.text = content;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            if (useOutline)
            {
                Outline ol = go.AddComponent<Outline>();
                ol.effectColor = new Color(0.11f, 0.06f, 0.03f, 0.90f);
                ol.effectDistance = new Vector2(1.2f, -1.2f);
            }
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

        private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
        }

        #region Procedural Warm Wood / Parchment Fallback Sprites

        private Sprite Register(Sprite sp)
        {
            if (sp != null) _runtimeSprites.Add(sp);
            return sp;
        }

        private void BuildFallbackSprites()
        {
            _woodFrameSp = Register(MakeWoodPanel(128, 72, ColChestnutDark, ColChestnutMid, ColGoldTrim, ColBronzeBorder));
            _cocoaCardSp = Register(MakeBeveledRect(48, 32, ColCocoa, new Color(0.21f, 0.14f, 0.085f, 0.96f), ColBronzeBorder, new Color32(28, 17, 10, 250)));
            _parchmentSp = Register(MakeParchment(64, 72));
            _ribbonSp = Register(MakeRibbon(72, 18));
            _slotSp = Register(MakeBeveledRect(24, 24, ColCocoa, new Color(0.23f, 0.15f, 0.09f, 0.98f), ColBronzeBorder, new Color32(24, 15, 9, 250)));
            _circleNormalSp = Register(MakeCircleMedallion(false));
            _circleActiveSp = Register(MakeCircleMedallion(true));
            _worldMapDiagramSp = Register(MakeChapter1WorldMapDiagram());
            _pinLockedSp = Register(MakePin(false));
            _pinUnlockedSp = Register(MakePin(true));
            _playerPinSp = Register(MakePlayerPin());

            _tabFallbackIcons = new Sprite[6];
            for (int i = 0; i < 6; i++) _tabFallbackIcons[i] = Register(MakeTabIcon(i));
            _iconActiveSubSp = Register(MakeTabIcon(1));
            _iconPassiveSubSp = Register(MakePassiveStarIcon());
        }

        private static Sprite MakeWoodPanel(int w, int h, Color dark, Color mid, Color gold, Color bronze)
        {
            Texture2D tex = NewPixelTex(w, h);
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outInk = new Color32(28, 17, 10, 255);
            Color32 cGold = gold;
            Color32 cBronze = bronze;
            Color32 cMid = mid;
            Color32 cDark = dark;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if ((x == 0 || x == w - 1) && (y == 0 || y == h - 1)) { tex.SetPixel(x, y, clear); continue; }
                    if (x == 0 || x == w - 1 || y == 0 || y == h - 1) { tex.SetPixel(x, y, outInk); continue; }
                    if (x == 1 || x == w - 2 || y == 1 || y == h - 2) { tex.SetPixel(x, y, cGold); continue; }
                    if (x == 2 || x == w - 3 || y == 2 || y == h - 3) { tex.SetPixel(x, y, cBronze); continue; }
                    bool corner = (x <= 5 || x >= w - 6) && (y <= 5 || y >= h - 6);
                    if (corner) { tex.SetPixel(x, y, (x == 5 || x == w - 6 || y == 5 || y == h - 6) ? cGold : cDark); continue; }
                    bool subtleDiamond = ((x + y) % 8 == 0) || ((x - y + 256) % 8 == 0);
                    tex.SetPixel(x, y, subtleDiamond ? cDark : cMid);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite MakeBeveledRect(int w, int h, Color bot, Color top, Color trim, Color32 outline)
        {
            Texture2D tex = NewPixelTex(w, h);
            Color32 cTrim = trim;
            Color32 cBot = bot;
            Color32 cTop = top;
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if ((x == 0 || x == w - 1) && (y == 0 || y == h - 1)) { tex.SetPixel(x, y, clear); continue; }
                    if (x == 0 || x == w - 1 || y == 0 || y == h - 1) { tex.SetPixel(x, y, outline); continue; }
                    if (x == 1 || x == w - 2 || y == 1 || y == h - 2) { tex.SetPixel(x, y, cTrim); continue; }
                    tex.SetPixel(x, y, y > h / 2 ? cTop : cBot);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite MakeParchment(int w, int h)
        {
            Texture2D tex = NewPixelTex(w, h);
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outInk = new Color32(68, 42, 22, 255);
            Color32 edge = new Color32(214, 188, 136, 255);
            Color32 main = ColParchment;
            Color32 speck = new Color32(226, 206, 160, 255);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool notch = (x == 0 && (y % 9 == 0)) || (x == w - 1 && (y % 11 == 0));
                    if (notch) { tex.SetPixel(x, y, clear); continue; }
                    if (x == 0 || x == w - 1 || y == 0 || y == h - 1) { tex.SetPixel(x, y, outInk); continue; }
                    if (x <= 2 || x >= w - 3 || y <= 2 || y >= h - 3) { tex.SetPixel(x, y, edge); continue; }
                    tex.SetPixel(x, y, ((x * 13 + y * 7) % 29 == 0) ? speck : main);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite MakeRibbon(int w, int h)
        {
            Texture2D tex = NewPixelTex(w, h);
            Color32 outInk = new Color32(46, 28, 12, 255);
            Color32 hi = new Color32(245, 204, 110, 255);
            Color32 mid = ColGoldTrim;
            Color32 sh = new Color32(158, 112, 46, 255);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x == 0 || x == w - 1 || y == 0 || y == h - 1) { tex.SetPixel(x, y, outInk); continue; }
                    if (y >= h - 3) tex.SetPixel(x, y, hi);
                    else if (y <= 3) tex.SetPixel(x, y, sh);
                    else tex.SetPixel(x, y, mid);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite MakeCircleMedallion(bool active)
        {
            const int s = 28;
            Texture2D tex = NewPixelTex(s, s);
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outline = new Color32(32, 18, 10, 255);
            Color32 rim = active ? (Color32)ColAmberGold : (Color32)ColBronzeBorder;
            Color32 innerRim = active ? new Color32(220, 158, 62, 255) : new Color32(88, 60, 34, 255);
            Color32 fillTop = active ? new Color32(114, 76, 36, 255) : new Color32(72, 48, 28, 245);
            Color32 fillBot = active ? new Color32(82, 52, 24, 255) : new Color32(48, 32, 18, 245);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(13.5f, 13.5f));
                    if (d > 13.2f) tex.SetPixel(x, y, clear);
                    else if (d > 11.9f) tex.SetPixel(x, y, outline);
                    else if (d > 9.6f) tex.SetPixel(x, y, rim);
                    else if (d > 8.4f) tex.SetPixel(x, y, innerRim);
                    else tex.SetPixel(x, y, y > 13 ? fillTop : fillBot);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite MakeChapter1WorldMapDiagram()
        {
            const int w = 212, h = 81;
            Texture2D tex = NewPixelTex(w, h);
            Color32 parchA = new Color32(236, 220, 178, 255);
            Color32 parchB = new Color32(226, 206, 160, 255);
            Color32 meadow = new Color32(168, 194, 132, 255);
            Color32 forest = new Color32(118, 154, 102, 255);
            Color32 blight = new Color32(166, 134, 156, 255);
            Color32 abyss  = new Color32(86, 68, 102, 255);
            Color32 river  = new Color32(132, 182, 204, 255);
            Color32 road   = new Color32(194, 152, 98, 255);
            Color32 roadEdge = new Color32(118, 82, 46, 255);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float ny = y / (float)(h - 1);
                    Color32 c = ((x / 4 + y / 4) % 2 == 0) ? parchA : parchB;

                    // Soft painted biome patches around Chapter 1 landmarks
                    float dA = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.18f, 0.34f));
                    float dB = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.45f, 0.56f));
                    float dC = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.71f, 0.42f));
                    float dD = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.86f, 0.72f));

                    if (dA < 0.19f) c = meadow;
                    if (dB < 0.21f) c = dB < 0.13f ? meadow : forest;
                    if (dC < 0.19f) c = blight;
                    if (dD < 0.14f) c = dD < 0.08f ? blight : abyss;

                    // Winding river west of glade
                    float riverX = 0.31f + Mathf.Sin(ny * 7f) * 0.03f;
                    if (Mathf.Abs(nx - riverX) < 0.018f && ny > 0.08f && ny < 0.90f) c = river;

                    tex.SetPixel(x, y, c);
                }
            }

            // Winding connecting trail: Làng Mộc Khê -> Kiếm Tràng -> Cổng Đền -> Đấu Trường Boss
            Vector2[] pts =
            {
                new Vector2(0.18f * w, 0.34f * h),
                new Vector2(0.32f * w, 0.44f * h),
                new Vector2(0.45f * w, 0.56f * h),
                new Vector2(0.58f * w, 0.48f * h),
                new Vector2(0.71f * w, 0.42f * h),
                new Vector2(0.86f * w, 0.72f * h)
            };
            for (int i = 0; i < pts.Length - 1; i++)
            {
                for (int s = 0; s <= 40; s++)
                {
                    Vector2 p = Vector2.Lerp(pts[i], pts[i + 1], s / 40f);
                    int px = Mathf.RoundToInt(p.x), py = Mathf.RoundToInt(p.y);
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            int xx = Mathf.Clamp(px + dx, 0, w - 1);
                            int yy = Mathf.Clamp(py + dy, 0, h - 1);
                            tex.SetPixel(xx, yy, (Mathf.Abs(dx) == 2 || Mathf.Abs(dy) == 2) ? roadEdge : road);
                        }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite MakePin(bool unlocked)
        {
            const int s = 16;
            Texture2D tex = NewPixelTex(s, s);
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outInk = new Color32(34, 20, 12, 255);
            Color32 fill = unlocked ? new Color32(92, 232, 255, 255) : new Color32(150, 146, 140, 255);
            Color32 core = unlocked ? new Color32(255, 248, 210, 255) : new Color32(188, 182, 174, 255);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f);
                    tex.SetPixel(x, y, d > 6.8f ? clear : (d > 4.9f ? outInk : (d < 2.2f ? core : fill)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite MakePlayerPin()
        {
            const int s = 14;
            Texture2D tex = NewPixelTex(s, s);
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outInk = new Color32(42, 22, 10, 255);
            Color32 gold = ColAmberGold;
            Color32 white = new Color32(255, 252, 240, 255);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - 6.5f);
                    float maxDx = (12 - y) * 0.45f;
                    if (y < 2 || y > 12 || dx > maxDx + 1.1f) tex.SetPixel(x, y, clear);
                    else if (y == 2 || dx > maxDx) tex.SetPixel(x, y, outInk);
                    else tex.SetPixel(x, y, y > 7 ? white : gold);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite MakeTabIcon(int index)
        {
            const int s = 16;
            Texture2D tex = NewPixelTex(s, s);
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) tex.SetPixel(x, y, clear);
            Color32 gold = ColAmberGold;
            Color32 hi = new Color32(255, 246, 210, 255);
            Color32 wood = new Color32(198, 154, 96, 255);

            switch (index)
            {
                case 0: // Character head & shoulders
                    DrawDisc(tex, 7.5f, 10.5f, 3.0f, hi);
                    DrawRect(tex, 4, 2, 11, 6, wood);
                    break;
                case 1: // Sword blade
                    for (int i = 3; i <= 12; i++) { tex.SetPixel(i, i, hi); if (i < 12) tex.SetPixel(i, i + 1, gold); }
                    DrawRect(tex, 3, 5, 7, 5, gold);
                    break;
                case 2: // Satchel pouch
                    DrawRect(tex, 3, 3, 12, 10, wood);
                    DrawRect(tex, 4, 8, 11, 11, gold);
                    tex.SetPixel(7, 7, hi); tex.SetPixel(8, 7, hi);
                    break;
                case 3: // Scroll
                    DrawRect(tex, 4, 2, 11, 13, ColParchment);
                    DrawRect(tex, 3, 12, 12, 13, gold);
                    DrawRect(tex, 3, 2, 12, 3, gold);
                    DrawRect(tex, 6, 6, 9, 6, ColInkDark);
                    DrawRect(tex, 6, 9, 9, 9, ColInkDark);
                    break;
                case 4: // Compass rose
                    DrawDisc(tex, 7.5f, 7.5f, 5.2f, gold);
                    DrawDisc(tex, 7.5f, 7.5f, 3.8f, ColCocoa);
                    tex.SetPixel(7, 11, hi); tex.SetPixel(8, 10, hi);
                    tex.SetPixel(7, 7, hi); tex.SetPixel(8, 4, new Color32(226, 92, 74, 255));
                    break;
                default: // Gear
                    DrawDisc(tex, 7.5f, 7.5f, 4.6f, wood);
                    DrawDisc(tex, 7.5f, 7.5f, 2.1f, ColCocoa);
                    DrawRect(tex, 7, 1, 8, 14, gold);
                    DrawRect(tex, 1, 7, 14, 8, gold);
                    DrawDisc(tex, 7.5f, 7.5f, 1.9f, ColCocoa);
                    break;
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite MakePassiveStarIcon()
        {
            const int s = 16;
            Texture2D tex = NewPixelTex(s, s);
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) tex.SetPixel(x, y, clear);
            for (int y = 2; y < 14; y++)
                for (int x = 2; x < 14; x++)
                {
                    float d = Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f);
                    if (d <= 5.2f) tex.SetPixel(x, y, d <= 2.4f ? new Color32(255, 248, 214, 255) : (Color32)ColAmberGold);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Texture2D NewPixelTex(int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        private static void DrawDisc(Texture2D tex, float cx, float cy, float r, Color32 col)
        {
            for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) <= r)
                        tex.SetPixel(x, y, col);
        }

        private static void DrawRect(Texture2D tex, int x0, int y0, int x1, int y1, Color32 col)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                        tex.SetPixel(x, y, col);
        }

        #endregion
    }
}
