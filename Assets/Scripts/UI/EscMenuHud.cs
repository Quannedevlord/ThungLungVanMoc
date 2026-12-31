using System;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.MiniBoss;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    public enum EscMenuTab
    {
        Character = 0,
        Skills = 1,
        Inventory = 2,
        Quests = 3,
        Map = 4,
        System = 5
    }

    /// <summary>
    /// Cozy handcrafted 6-tab ESC Menu (warm matte walnut wood + aged cream parchment #EFE0BC + crisp #3B2618 ink).
    /// - Explicit EscMenuTab enum + [A]/[D] &amp; [Left]/[Right] tab switching (zero conflict with Q/R/C active skills!).
    /// - Campfire-only auto-save architecture + gated temporary "Xóa File Lưu (Test)" 2-step reset button.
    /// - Full cozy UI SFX hooks routed through GameAudioManager.PlayUiSfx(UiSfxId) (works at Time.timeScale == 0).
    /// - Zero corner minimap, zero RenderTexture, New Input System only, Time.timeScale = 0 pause safety.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EscMenuHud : MonoBehaviour
    {
        public const int TabCharacter = (int)EscMenuTab.Character;
        public const int TabSkills = (int)EscMenuTab.Skills;
        public const int TabInventory = (int)EscMenuTab.Inventory;
        public const int TabQuests = (int)EscMenuTab.Quests;
        public const int TabWorldMap = (int)EscMenuTab.Map;
        public const int TabSystem = (int)EscMenuTab.System;

        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private const string PrefFullscreen = "Display_Fullscreen";
        private const string PrefUiZoomStep = "Display_ZoomStep";
        private const int TabCount = 6;

        private static readonly string[] TabLabels = { "NHÂN VẬT", "KỸ NĂNG", "TÚI ĐỒ", "NHIỆM VỤ", "BẢN ĐỒ", "HỆ THỐNG" };
        private static readonly string[] InvFilterNames = { "Tất cả", "Trang bị", "Tiêu hao", "Nguyên liệu", "Nhiệm vụ" };
        private static readonly string[] ActiveSkillKeys = { "Q", "R", "C" };

        private sealed class SlotHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public Action OnEnter;
            public Action OnExit;
            public void OnPointerEnter(PointerEventData eventData) => OnEnter?.Invoke();
            public void OnPointerExit(PointerEventData eventData) => OnExit?.Invoke();
        }

        private sealed class SkillMeta
        {
            public string id;
            public string name;
            public bool isActive;
            public string desc;
            public Func<int, string> rankValueText;
        }

        private static readonly SkillMeta[] ActiveSkillsMeta =
        {
            new SkillMeta { id = "skill_piercing_dash", name = "Đâm Xuyên", isActive = true,
                desc = SkillCatalog.GetActiveSpec("skill_piercing_dash", 1).description,
                rankValueText = r => SkillCatalog.FormatActiveSummary("skill_piercing_dash", r) },
            new SkillMeta { id = "skill_whirlwind", name = "Chém Xoáy", isActive = true,
                desc = SkillCatalog.GetActiveSpec("skill_whirlwind", 1).description,
                rankValueText = r => SkillCatalog.FormatActiveSummary("skill_whirlwind", r) },
            new SkillMeta { id = "skill_leap_slash", name = "Nhảy Chém", isActive = true,
                desc = SkillCatalog.GetActiveSpec("skill_leap_slash", 1).description,
                rankValueText = r => SkillCatalog.FormatActiveSummary("skill_leap_slash", r) },
            new SkillMeta { id = "skill_guard", name = "Hộ Thể", isActive = true,
                desc = SkillCatalog.GetActiveSpec("skill_guard", 1).description,
                rankValueText = r => SkillCatalog.FormatActiveSummary("skill_guard", r) },
            new SkillMeta { id = "skill_sword_wave", name = "Sóng Kiếm", isActive = true,
                desc = SkillCatalog.GetActiveSpec("skill_sword_wave", 1).description,
                rankValueText = r => SkillCatalog.FormatActiveSummary("skill_sword_wave", r) }
        };

        private static readonly SkillMeta[] PassiveTalentsMeta =
        {
            new SkillMeta { id = "talent_strength", name = "Sức Mạnh", isActive = false,
                desc = SkillCatalog.GetPassiveSpec("talent_strength", 1).description,
                rankValueText = r => SkillCatalog.FormatPassiveSummary("talent_strength", r, PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsTalentEquipped("talent_strength")) },
            new SkillMeta { id = "talent_precision", name = "Sắc Bén", isActive = false,
                desc = SkillCatalog.GetPassiveSpec("talent_precision", 1).description,
                rankValueText = r => SkillCatalog.FormatPassiveSummary("talent_precision", r, PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsTalentEquipped("talent_precision")) },
            new SkillMeta { id = "talent_agility", name = "Nhanh Nhẹn", isActive = false,
                desc = SkillCatalog.GetPassiveSpec("talent_agility", 1).description,
                rankValueText = r => SkillCatalog.FormatPassiveSummary("talent_agility", r, PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsTalentEquipped("talent_agility")) },
            new SkillMeta { id = "talent_serenity", name = "Bình Tâm", isActive = false,
                desc = SkillCatalog.GetPassiveSpec("talent_serenity", 1).description,
                rankValueText = r => SkillCatalog.FormatPassiveSummary("talent_serenity", r, PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsTalentEquipped("talent_serenity")) },
            new SkillMeta { id = "talent_fortitude", name = "Kiên Cường", isActive = false,
                desc = SkillCatalog.GetPassiveSpec("talent_fortitude", 1).description,
                rankValueText = r => SkillCatalog.FormatPassiveSummary("talent_fortitude", r, PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsTalentEquipped("talent_fortitude")) },
            new SkillMeta { id = "talent_bloodblade", name = "Huyết Kiếm", isActive = false,
                desc = SkillCatalog.GetPassiveSpec("talent_bloodblade", 1).description,
                rankValueText = r => SkillCatalog.FormatPassiveSummary("talent_bloodblade", r, PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsTalentEquipped("talent_bloodblade")) }
        };

        [Serializable]
        public sealed class MapPinData
        {
            public string sceneName;
            public string checkpointId;
            public string title;
            public string description;
            public Vector2 normPos;
            public bool isBossNode;
        }

        [Serializable]
        public sealed class ChapterMapData
        {
            public string chapterTitle;
            public MapPinData[] pins;
        }

        private static readonly ChapterMapData Chapter1Map = new ChapterMapData
        {
            chapterTitle = "Chương 1: Thung Lũng Mộc Khê",
            pins = new[]
            {
                new MapPinData
                {
                    sceneName = "Map1A_MocKhe",
                    checkpointId = CheckpointManager.VillageCheckpointId,
                    title = "Làng Mộc Khê",
                    description = "Ngôi làng yên bình giữa thung lũng. Chạy nhanh (Shift) không tốn Stamina tại đây.",
                    normPos = new Vector2(0.198f, 0.50f),
                    isBossNode = false
                },
                new MapPinData
                {
                    sceneName = "Map1B_SwordGlade",
                    checkpointId = CheckpointManager.GladeCheckpointId,
                    title = "Kiếm Tràng",
                    description = "Khu rừng cổ xưa đặt Bệ Kiếm Cổ, nơi Slime và Sói Tha Hóa canh giữ.",
                    normPos = new Vector2(0.500f, 0.61f),
                    isBossNode = false
                },
                new MapPinData
                {
                    sceneName = "Map1C_TempleGate",
                    checkpointId = CheckpointManager.PreBossCheckpointId,
                    title = "Cổng Đền (Trước Boss)",
                    description = "Tiền sảnh cổ trước đấu trường. Điểm nghỉ và hồi sinh an toàn khi ngã xuống trước Hộ Vệ.",
                    normPos = new Vector2(0.812f, 0.44f),
                    isBossNode = false
                },
                new MapPinData
                {
                    sceneName = "Map1D_BossArena",
                    checkpointId = null,
                    title = "Đấu Trường Hộ Vệ",
                    description = "Đảo đền lơ lửng trên vực thẳm tha hóa — nơi trú ngụ của Boss Hộ Vệ Cổ Đền.",
                    normPos = new Vector2(0.855f, 0.72f),
                    isBossNode = true
                }
            }
        };

        private static readonly ChapterMapData Chapter2Map = new ChapterMapData
        {
            chapterTitle = "Rừng Thì Thầm",
            pins = new[]
            {
                new MapPinData
                {
                    sceneName = "Map2A_WhisperingOutskirts",
                    checkpointId = CheckpointManager.OutskirtsCh2CheckpointId,
                    title = "Rìa Rừng Thì Thầm (Map 2A)",
                    description = "Cửa rừng u ám nơi Lão Du Thương Mộc Hiên dựng xe hàng cạnh Lửa Trại. Thu thập 2 Tinh Thể Nhựa Sống để mở phong ấn.",
                    normPos = new Vector2(0.165f, 0.245f),
                    isBossNode = false
                },
                new MapPinData
                {
                    sceneName = "Map2B_DeepWhisperingWoods",
                    checkpointId = CheckpointManager.DeepWoodsCh2CheckpointId,
                    title = "Rừng Sâu Thì Thầm (Map 2B)",
                    description = "Khu rừng phát quang sâu thẳm. Chặt đứt 3 Rễ Neo Sương Rỗng quanh thánh đàn để giải cứu Người Gác Rừng.",
                    normPos = new Vector2(0.375f, 0.515f),
                    isBossNode = false
                },
                new MapPinData
                {
                    sceneName = "Map2C_RootSanctuaryApproach",
                    checkpointId = CheckpointManager.PreBossCh2CheckpointId,
                    title = "Đường Vào Lõi Cổ Thụ (Map 2C)",
                    description = "Hẻm vực cầu rễ và Mạch Sương Phun Trào. Lửa Trại trước Boss cùng trạm tiếp tế của Lão Du Thương Mộc Hiên.",
                    normPos = new Vector2(0.652f, 0.575f),
                    isBossNode = false
                },
                new MapPinData
                {
                    sceneName = "Map2D_AncientTreeArena",
                    checkpointId = null,
                    title = "Thánh Địa Cổ Thụ — Boss (Map 2D)",
                    description = "Đấu trường dưới tán Đại Cổ Thụ — nơi Hộ Vệ Cổ Thụ canh giữ Ấn Rễ bị tha hóa.",
                    normPos = new Vector2(0.822f, 0.640f),
                    isBossNode = true
                }
            }
        };

        private static readonly Color ColWoodDark = new Color(0.22f, 0.14f, 0.09f, 0.98f);
        private static readonly Color ColCocoa = new Color(0.17f, 0.11f, 0.07f, 0.95f);
        private static readonly Color ColInk = new Color(0.23f, 0.15f, 0.09f, 1.00f);       // #3B2618
        private static readonly Color ColInkValue = new Color(0.36f, 0.16f, 0.06f, 1.00f);  // Rich warm mahogany
        private static readonly Color ColInkMuted = new Color(0.38f, 0.27f, 0.18f, 0.92f);
        private static readonly Color ColCream = new Color(0.97f, 0.93f, 0.83f, 1.00f);
        private static readonly Color ColGold = new Color(0.98f, 0.81f, 0.38f, 1.00f);
        private static readonly Color ColCyanAccent = new Color(0.42f, 0.88f, 0.96f, 1.00f);
        private static readonly Color ColMuted = new Color(0.76f, 0.69f, 0.58f, 0.94f);

        private static EscMenuHud _instance;
        private static string _pendingPostReloadToast;
        public static bool IsMenuOpen { get; private set; }
        public static event Action<bool> OnMenuVisibilityChanged;

        private UiThemeConfig _theme;
        private Canvas _canvas;
        private CanvasScaler _scaler;
        private GameObject _menuOverlay;
        private GameObject _toastRoot;
        private Text _toastText;
        private CanvasGroup _toastGroup;
        private Image _fadeOverlay;
        private float _toastTimer;
        private float _fadeTimer;
        private float _fadeDuration;
        private int _openedOnFrame = -1;

        // Top 6 Tabs
        private readonly Button[] _tabButtons = new Button[TabCount];
        private readonly Image[] _tabBgImgs = new Image[TabCount];
        private readonly Image[] _tabIconImgs = new Image[TabCount];
        private EscMenuTab _activeTab = EscMenuTab.Character;
        private readonly GameObject[] _tabPanels = new GameObject[TabCount];

        // Tab 0 — NHÂN VẬT (2-col stat values + 3-slot Equipment + 3+3 Skill shelf)
        private Text _charProfileText;
        private readonly Text[] _charStatValsLeft = new Text[4];
        private readonly Text[] _charStatValsRight = new Text[4];
        private Text _charHoverHintText;
        private readonly Image[] _charEqSlotFrames = new Image[3];
        private readonly Image[] _charEqSlotIcons = new Image[3];
        private readonly Image[] _charEqActiveIcons = new Image[3];
        private readonly Image[] _charEqPassiveIcons = new Image[3];
        private int _pendingAccessorySlotIndex = -1;

        // Tab 1 — KỸ NĂNG
        private Text _skSidebarHeader;
        private RectTransform _skHpFill;
        private RectTransform _skStamFill;
        private Text _skCoreStatsText;
        private Text _skPoolSkillText;
        private Text _skPoolTalentText;
        private Button _skResetBtn;
        private Image _skResetBtnBg;
        private Text _skResetBtnTxt;
        private Text _skResetHintTxt;
        private readonly Image[] _activeIcons = new Image[5];
        private readonly Image[] _activeRings = new Image[5];
        private readonly GameObject[] _activeEqBadges = new GameObject[5];
        private readonly Text[] _activeEqBadgeTexts = new Text[5];
        private readonly Image[] _passiveIcons = new Image[6];
        private readonly Image[] _passiveFrames = new Image[6];
        private readonly GameObject[] _passiveEqBadges = new GameObject[6];
        private readonly Text[] _passiveEqBadgeTexts = new Text[6];
        private readonly RectTransform[] _activeAnchors = new RectTransform[5];
        private readonly RectTransform[] _passiveAnchors = new RectTransform[6];
        private readonly Image[][] _activePips = new Image[5][];
        private readonly Image[][] _passivePips = new Image[6][];
        private readonly Image[] _skEqActiveIcons = new Image[3];
        private readonly Image[] _skEqPassiveIcons = new Image[3];
        private Image _skDescIcon;
        private Text _skDescTitle;
        private Text _skDescBody;
        private string _selectedSkillId = "skill_piercing_dash";

        // Conditional Action Popup
        private GameObject _actionPopupBackdrop;
        private RectTransform _actionPopupRt;
        private Button _popupBtnUpgrade;
        private Image _popupBtnUpgradeBg;
        private Button _popupBtnRefund;
        private Image _popupBtnRefundBg;
        private Text _popupRefundTxt;
        private Button _popupBtnEquip;
        private Text _popupUpgradeTxt;
        private Text _popupEquipTxt;
        private GameObject _slotPickerRow;
        private readonly Text[] _slotPickerLabels = new Text[3];
        private bool _popupOpen;
        private bool _slotPickerOpen;

        // Tab 2 — TÚI ĐỒ (5 categories + hidden EquipSlot sub-filter + real item grid + Gold header)
        private int _invFilterIdx;
        private int _invSortIdx;
        private EquipSlot _invSubEquipSlot = EquipSlot.None;
        private string _selectedInvItemId = string.Empty;
        private readonly Image[] _invFilterFrames = new Image[5];
        private readonly Image[] _invSortImgs = new Image[3];
        private Image _invGoldCoinImg;
        private Text _invGoldText;
        private GameObject _invSubChipRoot;
        private Text _invSubChipText;
        private RectTransform _invScrollRt;
        private RectTransform _invGridContent;
        private Image _invDescIcon;
        private Text _invDescTitle;
        private Text _invDescMeta;
        private Text _invDescBody;
        private GameObject _invEmptyNotice;
        private Button _invPrimaryActionBtn;
        private Image _invPrimaryActionBg;
        private Text _invPrimaryActionTxt;
        private Button _invSecondaryActionBtn;
        private Image _invSecondaryActionBg;
        private Text _invSecondaryActionTxt;

        // Tab 3 — NHIỆM VỤ
        private GameObject _questListRoot;
        private GameObject _questDetailRoot;
        private Text _questEmptyNotice;
        private Transform _questScrollContent;
        private Text _questSummaryTitle;
        private Text _questSummaryBody;
        private GameObject _questSummaryIconFrame;
        private Image _questSummaryIcon;
        private RectTransform _questSummaryTitleRt;
        private RectTransform _questSummaryBodyRt;
        private Text _questDetailTitle;
        private Text _questDetailType;
        private Text _questDetailReward;
        private Button _questSummaryPinBtn;
        private Image _questSummaryPinBg;
        private Text _questSummaryPinTxt;
        private Button _questSummaryDetailBtn;
        private Button _questDetailPinBtn;
        private Image _questDetailPinBg;
        private Text _questDetailPinTxt;
        private Transform _questObjectivesContent;
        private string _selectedQuestId;
        private string _lastQuestClickId;
        private float _lastQuestClickTime = -10f;

        // Tab 4 — BẢN ĐỒ (Chia riêng Chương 1 & Chương 2)
        private int _selectedMapChapterIdx;
        private int _selectedPinIdx;
        private Text _mapChapterSubTxt;
        private Text _mapChapterTitleTxt;
        private Image _mapBtnCh1Bg;
        private Text _mapBtnCh1Txt;
        private Image _mapBtnCh2Bg;
        private Text _mapBtnCh2Txt;
        private Text _mapValCampfires;
        private Text _mapValBosses;
        private Text _mapValLocation;
        private Text _mapDetailTitle;
        private Text _mapDetailBody;
        private Text _mapTeleportRuleTxt;
        private Image _mapDescIcon;
        private Button _mapTeleportBtn;
        private Text _mapTeleportBtnTxt;
        private Image _mapTeleportBtnBg;
        private readonly List<Image> _mapPinImgs = new List<Image>();
        private Image _mapPlayerPin;
        private RectTransform _mapImageRt;
        private Image _mapArtImg;
        private GameObject _map1ALandmarkStrip;
        private GameObject _mapCh2LandmarkStrip;
        private readonly List<GameObject> _mapSecretDots = new List<GameObject>();

        // Lore Reading Scroll Modal (opened from [Đọc] inside TÚI ĐỒ)
        private GameObject _loreModalRoot;
        private Text _loreModalTitle;
        private Text _loreModalBody;
        private ScrollRect _loreModalScroll;
        private bool _loreModalOpen;

        // Tab 5 — HỆ THỐNG (Thoát Game + 2-step Confirm Modal + Debug Delete Save)
        private int _sysSubIdx;
        private readonly Image[] _sysNavFrames = new Image[4];
        private readonly GameObject[] _sysSubPanels = new GameObject[4];
        private Text _fullscreenValTxt;
        private Text _zoomValTxt;
        private int _zoomStepIdx = 1;
        private Slider _volMasterSlider;
        private Slider _volSfxSlider;
        private Slider _volBgmSlider;
        private Text _volMasterPct;
        private Text _volSfxPct;
        private Text _volBgmPct;
        private Text _sysSaveStatusTxt;
        private Button _sysDeleteSaveBtn;
        private Image _sysDeleteSaveBtnBg;
        private Text _sysDeleteSaveBtnTxt;
        private Button _sysMainMenuBtn;

        // Inline 2-step Confirm Overlay (shared by Delete Save & Quit Game)
        private GameObject _confirmModalRoot;
        private Text _confirmModalTitle;
        private Text _confirmModalBody;
        private Text _confirmModalOkTxt;
        private Image _confirmModalOkBg;
        private Action _pendingConfirmAction;
        private bool _confirmModalOpen;

        private Font _font;
        private Font _bodyFont;
        private Sprite _whiteFallback;
        private Sprite _sprCreamParchment;
        private Sprite _sprCreamInset;
        private Sprite _sprWalnutPanel;
        private Sprite _sprPopupFrame;
        private Sprite _sprSlotSquare;
        private Sprite _sprSlotSquareActive;
        private Sprite _sprSlotCircle;
        private Sprite _sprSlotCircleActive;
        private Sprite _sprButtonBase;
        private Sprite _sprSliderTrackCapsule;
        private Sprite _sprSliderFillCapsule;
        private Sprite _sprSliderKnob;
        private Sprite _sprPipEmpty;
        private Sprite _sprPipFullActive;
        private Sprite _sprPipFullTalent;
        private Sprite _sprTabMatteNormal;
        private Sprite _sprTabMatteActive;
        private Sprite _sprMapPinLit;
        private Sprite _sprMapPinLocked;
        private Sprite _sprDiamondIcon;
        private Sprite _sprInnerVignette;
        private readonly List<Sprite> _ownedRuntimeSprites = new List<Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
            _pendingPostReloadToast = null;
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

        public static void OpenToTab(EscMenuTab tab, bool playOpenSfx = false)
        {
            if (_instance == null) AutoBootstrap();
            if (_instance == null) return;
            _instance.OpenMenuInternal(tab, playOpenSfx);
        }

        public static void OpenToTab(int tabIndex)
        {
            OpenToTab((EscMenuTab)Mathf.Clamp(tabIndex, 0, TabCount - 1), playOpenSfx: false);
        }

        public static void CloseMenu(bool playCloseSfx = false)
        {
            if (_instance != null) _instance.CloseMenuInternal(playCloseSfx);
        }

        public static void ShowToast(string message, float duration = 2.4f)
        {
            if (_instance == null) AutoBootstrap();
            if (_instance == null) return;
            _instance.ShowToastInternal(message, duration);
        }

        public static void ShowLootToast(string message, float duration = 2.8f)
        {
            PlayerStatusHud.ShowLootToast(message, duration);
        }

        public static void OpenInventoryFiltered(EquipSlot slot, int accessorySlotIndex = -1)
        {
            if (_instance == null) AutoBootstrap();
            if (_instance == null) return;
            _instance._invFilterIdx = 1; // Trang bị
            _instance._invSubEquipSlot = slot;
            _instance._pendingAccessorySlotIndex = slot == EquipSlot.Accessory ? accessorySlotIndex : -1;
            _instance.OpenMenuInternal(EscMenuTab.Inventory, playOpenSfx: true);
        }

        public static void HideToastImmediate()
        {
            if (_instance == null) return;
            _instance._toastTimer = 0f;
            if (_instance._toastGroup != null) _instance._toastGroup.alpha = 0f;
            if (_instance._toastRoot != null) _instance._toastRoot.SetActive(false);
        }

        public static void TriggerTransitionFade(float duration = 0.42f)
        {
            if (_instance == null) AutoBootstrap();
            if (_instance == null) return;
            HideToastImmediate();
            _instance._fadeDuration = Mathf.Max(0.15f, duration);
            _instance._fadeTimer = _instance._fadeDuration;
            if (_instance._fadeOverlay != null)
            {
                _instance._fadeOverlay.gameObject.SetActive(true);
                _instance._fadeOverlay.color = new Color(0.08f, 0.05f, 0.03f, 0.94f);
            }
        }

        private static void PlayUi(UiSfxId id) => GameAudioManager.Instance?.PlayUiSfx(id);

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            if (transform.parent != null) transform.SetParent(null, worldPositionStays: true);
            DontDestroyOnLoad(gameObject);
            IsMenuOpen = false;
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            _theme = UiThemeConfig.LoadOptional();
            _font = GameFontProvider.UiBoldFont;
            _bodyFont = GameFontProvider.UiBodyFont;
            BuildProceduralSprites();
            LoadDisplayPrefs();
            EnsureEventSystem();
            BuildCanvas();
            SceneManager.sceneLoaded += HandleSceneLoaded;
            QuestSystem.Instance.OnQuestsChanged += HandleQuestsChanged;
            PlayerProgressState.Instance.OnStatsChanged += HandleStatsChanged;
            PlayerProgressState.Instance.OnInventoryChanged += HandleInventoryChanged;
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
            if (QuestSystem.HasInstance) QuestSystem.Instance.OnQuestsChanged -= HandleQuestsChanged;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnStatsChanged -= HandleStatsChanged;
                PlayerProgressState.Instance.OnInventoryChanged -= HandleInventoryChanged;
            }
            if (IsMenuOpen) { IsMenuOpen = false; Time.timeScale = 1f; OnMenuVisibilityChanged?.Invoke(false); }
            if (_instance == this) _instance = null;

            for (int i = 0; i < _ownedRuntimeSprites.Count; i++)
            {
                Sprite sp = _ownedRuntimeSprites[i];
                if (sp == null) continue;
                if (sp.texture != null) Destroy(sp.texture);
                Destroy(sp);
            }
            _ownedRuntimeSprites.Clear();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureEventSystem();
            CloseActionPopup();
            CloseConfirmModal();
            if (IsMenuOpen) CloseMenuInternal(playCloseSfx: false);

            if (!string.IsNullOrEmpty(_pendingPostReloadToast))
            {
                string msg = _pendingPostReloadToast;
                _pendingPostReloadToast = null;
                ShowToastInternal(msg, 2.8f);
            }
        }

        private void HandleQuestsChanged()
        {
            if (IsMenuOpen && _activeTab == EscMenuTab.Quests) RefreshQuestsTab();
        }

        private void HandleStatsChanged()
        {
            if (!IsMenuOpen) return;
            if (_activeTab == EscMenuTab.Character) RefreshCharacterTab();
            else if (_activeTab == EscMenuTab.Skills) RefreshSkillsTab();
            else if (_activeTab == EscMenuTab.Inventory) RefreshInventoryTab();
            else if (_activeTab == EscMenuTab.Map) RefreshWorldMapTab();
            else if (_activeTab == EscMenuTab.System) RefreshSystemTab();
        }

        private void HandleInventoryChanged()
        {
            if (!IsMenuOpen) return;
            if (_activeTab == EscMenuTab.Inventory) RefreshInventoryTab();
            else if (_activeTab == EscMenuTab.Character) RefreshCharacterTab();
            else if (_activeTab == EscMenuTab.Skills) RefreshSkillsTab();
        }

        private void LoadDisplayPrefs()
        {
            _zoomStepIdx = Mathf.Clamp(PlayerPrefs.GetInt(PrefUiZoomStep, 1), 0, 2);
            if (PlayerPrefs.HasKey(PrefFullscreen))
                Screen.fullScreen = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        }

        private void ApplyUiZoom()
        {
            if (_scaler == null) return;
            float[] scales = { 0.90f, 1.00f, 1.12f };
            float z = scales[Mathf.Clamp(_zoomStepIdx, 0, scales.Length - 1)];
            _scaler.referenceResolution = new Vector2(1920f / z, 1080f / z);
        }

        private static bool IsOnMainMenuScene()
        {
            return string.Equals(SceneManager.GetActiveScene().name, "MainMenu", StringComparison.OrdinalIgnoreCase);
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

            if (IsOnMainMenuScene())
            {
                if (IsMenuOpen) CloseMenuInternal(playCloseSfx: false);
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (DialogueBoxHud.IsDialogueOpen || DialogueBoxHud.RecentlyClosed || SaveSlotMenuHud.IsMenuOpen || SaveSlotMenuHud.RecentlyClosed || Map1AEconomyHud.IsOpen || Map1AEconomyHud.RecentlyClosed || SwordPullCutsceneController.IsPlaying || SwordPullCutsceneController.RecentlyFinished || IntroCutsceneController.IsPlaying || IntroCutsceneController.RecentlyFinished || ThungLungVanMoc.Systems.Map1CTempleGateController.IsAnyModalOpen || ThungLungVanMoc.Systems.Map1CTempleGateController.RecentlyClosedModal || ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying || ThungLungVanMoc.Systems.Boss.BossCutsceneHud.RecentlyFinished || ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.IsPlaying || ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.RecentlyFinished || ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying) return;
                    if (_loreModalOpen) { PlayUi(UiSfxId.Click); CloseLoreModal(); }
                    else if (_confirmModalOpen) { PlayUi(UiSfxId.Click); CloseConfirmModal(); }
                    else if (_popupOpen) { PlayUi(UiSfxId.Click); CloseActionPopup(); }
                    else if (IsMenuOpen) CloseMenuInternal(playCloseSfx: true);
                    else OpenMenuInternal(_activeTab, playOpenSfx: true);
                }
                else if (IsMenuOpen && !_confirmModalOpen && Time.frameCount != _openedOnFrame)
                {
                    // [A]/[D] & [Left]/[Right] switch tabs (zero conflict with Q/R/C active skills!)
                    if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                    {
                        CloseActionPopup();
                        SelectTab((EscMenuTab)(((int)_activeTab + TabCount - 1) % TabCount), playTabSfx: true);
                    }
                    else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                    {
                        CloseActionPopup();
                        SelectTab((EscMenuTab)(((int)_activeTab + 1) % TabCount), playTabSfx: true);
                    }
                    else if (_activeTab == EscMenuTab.Quests && kb.fKey.wasPressedThisFrame && !string.IsNullOrEmpty(_selectedQuestId))
                    {
                        TryPinQuest(_selectedQuestId);
                    }
                }
            }

            if (IsMenuOpen && _activeTab == EscMenuTab.Map)
            {
                RefreshWorldMapTab();
            }
        }

        private void OpenMenuInternal(EscMenuTab tab, bool playOpenSfx)
        {
            if (IsOnMainMenuScene()) { IsMenuOpen = false; Time.timeScale = 1f; return; }
            if (_menuOverlay == null) { IsMenuOpen = false; Time.timeScale = 1f; return; }
            EnsureEventSystem();
            if (CheckpointManager.HasInstance) CheckpointManager.Instance.RefreshStandingCheckpoint();

            _openedOnFrame = Time.frameCount;
            IsMenuOpen = true;
            Time.timeScale = 0f;
            CloseActionPopup();
            CloseConfirmModal();
            _menuOverlay.SetActive(true);
            if (playOpenSfx) PlayUi(UiSfxId.Menu_Open);
            OnMenuVisibilityChanged?.Invoke(true);
            SyncSelectedPinToCurrentScene();
            SelectTab(tab, playTabSfx: false);
        }

        private void CloseMenuInternal(bool playCloseSfx)
        {
            CloseLoreModal();
            CloseActionPopup();
            CloseConfirmModal();
            bool wasOpen = IsMenuOpen;
            IsMenuOpen = false;
            Time.timeScale = 1f;
            if (_menuOverlay != null) _menuOverlay.SetActive(false);
            if (wasOpen && ArenPlayerController.Instance != null && !ArenPlayerController.Instance.IsDead)
                ArenPlayerController.Instance.GrantInvulnerability(0.45f);
            if (wasOpen && playCloseSfx) PlayUi(UiSfxId.Menu_Close);
            OnMenuVisibilityChanged?.Invoke(false);
        }

        private void ShowToastInternal(string message, float duration = 2.4f)
        {
            if (_toastRoot == null || _toastText == null || _toastGroup == null) return;
            _toastText.text = message;
            _toastTimer = Mathf.Max(0.8f, duration);
            _toastGroup.alpha = 1f;
            _toastRoot.SetActive(true);
        }

        private void SelectTab(EscMenuTab tab, bool playTabSfx)
        {
            bool changed = tab != _activeTab;
            _activeTab = tab;
            int idx = (int)tab;
            CloseActionPopup();
            CloseConfirmModal();
            if (playTabSfx && changed) PlayUi(UiSfxId.Tab_Switch);

            for (int i = 0; i < TabCount; i++)
            {
                bool active = i == idx;
                if (_tabPanels[i] != null) _tabPanels[i].SetActive(active);
                if (_tabBgImgs[i] != null)
                {
                    _tabBgImgs[i].sprite = active ? _sprTabMatteActive : _sprTabMatteNormal;
                    _tabBgImgs[i].type = Image.Type.Sliced;
                    _tabBgImgs[i].color = Color.white;
                }
                if (_tabButtons[i] != null)
                    _tabButtons[i].transform.localScale = active ? Vector3.one * 1.04f : Vector3.one;
                if (_tabIconImgs[i] != null)
                    _tabIconImgs[i].color = active ? Color.white : new Color(0.86f, 0.80f, 0.72f, 0.88f);
            }

            switch (_activeTab)
            {
                case EscMenuTab.Character: RefreshCharacterTab(); break;
                case EscMenuTab.Skills: RefreshSkillsTab(); break;
                case EscMenuTab.Inventory: RefreshInventoryTab(); break;
                case EscMenuTab.Quests:
                    if (_questDetailRoot != null) _questDetailRoot.SetActive(false);
                    if (_questListRoot != null) _questListRoot.SetActive(true);
                    _selectedQuestId = QuestSystem.Instance.TrackedQuestId;
                    RefreshQuestsTab();
                    break;
                case EscMenuTab.Map: RefreshWorldMapTab(); break;
                case EscMenuTab.System: RefreshSystemTab(); break;
            }
        }

        private void JumpToInventorySubFilter(EquipSlot slot, int accessorySlotIndex = -1)
        {
            PlayUi(UiSfxId.Click);
            _invFilterIdx = 1; // Trang bị
            _invSubEquipSlot = slot;
            _pendingAccessorySlotIndex = slot == EquipSlot.Accessory ? accessorySlotIndex : -1;
            _selectedInvItemId = string.Empty;
            SelectTab(EscMenuTab.Inventory, playTabSfx: false);
        }

        private void JumpToSkillsFromSlot(bool isActiveSlot, int slotIndex)
        {
            PlayUi(UiSfxId.Click);
            PlayerProgressState s = PlayerProgressState.Instance;
            string equippedId = isActiveSlot
                ? (slotIndex >= 0 && slotIndex < s.EquippedActiveSkillIds.Length ? s.EquippedActiveSkillIds[slotIndex] : string.Empty)
                : (slotIndex >= 0 && slotIndex < s.EquippedPassiveTalentIds.Length ? s.EquippedPassiveTalentIds[slotIndex] : string.Empty);

            if (!string.IsNullOrEmpty(equippedId))
                _selectedSkillId = equippedId;
            else
                _selectedSkillId = isActiveSlot ? ActiveSkillsMeta[0].id : PassiveTalentsMeta[0].id;

            SelectTab(EscMenuTab.Skills, playTabSfx: false);
        }

        #region Tab Refresh Logic

        private void RefreshCharacterTab()
        {
            PlayerProgressState s = PlayerProgressState.Instance;
            string lvlText = s.IsMaxLevel ? $"Cấp {s.Level} (MAX)" : $"Cấp {s.Level} / {s.MaxLevel}";
            string titleStr = s.HasSword ? "Kẻ Mang Kiếm Cổ" : "Lữ Khách Mộc Khê";
            string swordLine;
            if (!s.HasSword)
                swordLine = "Vũ khí: Chưa nhận Kiếm Cổ";
            else if (s.AncientSwordLevel > 0)
                swordLine = $"Vũ khí: Kiếm Cổ +{s.AncientSwordLevel} / +{PlayerProgressState.MaxAncientSwordLevel} (+{s.AncientSwordBonusAtk} ATK)";
            else
                swordLine = $"Vũ khí: Kiếm Cổ (+0 / +{PlayerProgressState.MaxAncientSwordLevel})";

            if (_charProfileText != null)
            {
                _charProfileText.text =
                    $"Tên: Aren\n" +
                    $"Cấp / Hạng: {lvlText}\n" +
                    $"Danh hiệu: {titleStr}\n" +
                    $"{swordLine}\n" +
                    $"Kinh nghiệm: {(s.IsMaxLevel ? "MAX" : $"{s.CurrentExp} / {s.ExpToNextLevel}")}";
            }

            // Clean 2-column × 4-row real stats (includes gear, Ancient Sword & active buffs!)
            if (_charStatValsLeft[0] != null) _charStatValsLeft[0].text = $"{s.MaxHP}";
            if (_charStatValsLeft[1] != null) _charStatValsLeft[1].text = $"{Mathf.RoundToInt(s.MaxStamina)}";
            if (_charStatValsLeft[2] != null) _charStatValsLeft[2].text = $"{Mathf.RoundToInt(s.StaminaRegenPerSec)}/s";
            if (_charStatValsLeft[3] != null) _charStatValsLeft[3].text = $"{Mathf.RoundToInt(s.DamageReductionPercent * 100f)}%";

            if (_charStatValsRight[0] != null) _charStatValsRight[0].text = $"{Mathf.RoundToInt(s.TotalBaseAttack)}";
            if (_charStatValsRight[1] != null) _charStatValsRight[1].text = $"{Mathf.RoundToInt(s.TotalCritChance * 100f)}%";
            if (_charStatValsRight[2] != null) _charStatValsRight[2].text = $"{Mathf.RoundToInt(s.TotalCritDamageMultiplier * 100f)}%";
            if (_charStatValsRight[3] != null) _charStatValsRight[3].text = $"{s.AttackSpeedMultiplier:0.00}x";

            if (_charHoverHintText != null)
                _charHoverHintText.text = "Nhấn vào ô Trang Bị để lọc nhanh Túi Đồ · Nhấn vào ô Kỹ Năng để mở bảng Kỹ Năng";

            // Refresh 3 balanced Equipment slots (Bộ Giáp / PK 1 / PK 2)
            string[] eqIds = { s.EquippedArmorSetId, s.EquippedAccessory1Id, s.EquippedAccessory2Id };
            Sprite fallbackArmor = _theme != null ? _theme.ui_slot_icon_armor : null;
            Sprite fallbackAcc = _theme != null ? _theme.ui_slot_icon_accessory : null;
            Sprite[] fallbacks = { fallbackArmor, fallbackAcc, fallbackAcc };
            for (int i = 0; i < 3; i++)
            {
                ItemDefinitionSO def = !string.IsNullOrEmpty(eqIds[i]) ? ItemDatabaseSO.GetItemStatic(eqIds[i]) : null;
                bool hasItem = def != null && def.icon != null;
                if (_charEqSlotFrames[i] != null)
                    _charEqSlotFrames[i].sprite = hasItem ? _sprSlotSquareActive : _sprSlotSquare;
                if (_charEqSlotIcons[i] != null)
                {
                    _charEqSlotIcons[i].sprite = hasItem ? def.icon : fallbacks[i];
                    _charEqSlotIcons[i].enabled = _charEqSlotIcons[i].sprite != null;
                    _charEqSlotIcons[i].color = hasItem ? Color.white : new Color(0.95f, 0.89f, 0.76f, 0.72f);
                }
            }

            for (int i = 0; i < 3; i++)
            {
                UpdateEquippedIcon(_charEqActiveIcons[i], s.EquippedActiveSkillIds[i]);
                UpdateEquippedIcon(_charEqPassiveIcons[i], s.EquippedPassiveTalentIds[i]);
            }
        }

        private void RefreshSkillsTab()
        {
            PlayerProgressState s = PlayerProgressState.Instance;
            if (_skSidebarHeader != null)
                _skSidebarHeader.text = s.IsMaxLevel ? $"AREN — Lv {s.Level} MAX" : $"AREN — Lv {s.Level}";

            float hpR = s.MaxHP > 0 ? Mathf.Clamp01((float)s.CurrentHp / s.MaxHP) : 0f;
            float stR = s.MaxStamina > 0f ? Mathf.Clamp01(s.CurrentStamina / s.MaxStamina) : 0f;
            if (_skHpFill != null) _skHpFill.anchorMax = new Vector2(hpR, 1f);
            if (_skStamFill != null) _skStamFill.anchorMax = new Vector2(stR, 1f);

            if (_skCoreStatsText != null)
            {
                _skCoreStatsText.text =
                    $"HP: {s.CurrentHp} / {s.MaxHP}\n" +
                    $"Stamina: {Mathf.RoundToInt(s.CurrentStamina)} / {Mathf.RoundToInt(s.MaxStamina)}\n" +
                    $"ATK: {Mathf.RoundToInt(s.TotalBaseAttack)}  ·  Crit: {Mathf.RoundToInt(s.TotalCritChance * 100f)}%\n" +
                    $"ASPD: {s.AttackSpeedMultiplier:0.00}x  ·  Giảm ST: {Mathf.RoundToInt(s.DamageReductionPercent * 100f)}%";
            }

            if (_skPoolSkillText != null) _skPoolSkillText.text = $"Điểm Kỹ Năng: {s.UnspentSkillPoints}";
            if (_skPoolTalentText != null) _skPoolTalentText.text = $"Điểm Thiên Phú: {s.UnspentTalentPoints}";

            // Per-click refund fee status + optional compact muted bulk-respec button
            if (_skResetHintTxt != null)
            {
                int singleCost = s.GetSingleRankRefundCost();
                _skResetHintTxt.text = $"Hoàn tác từng bậc: {singleCost} Vàng / lần\nHiện có: {s.Gold} Vàng";
                _skResetHintTxt.color = new Color(0.92f, 0.85f, 0.70f, 1f);
            }
            if (_skResetBtn != null)
            {
                int spent = s.GetTotalSpentSkillAndTalentPoints();
                int bulkCost = s.GetSkillResetGoldCost();
                bool canBulk = spent > 0 && s.Gold >= bulkCost;

                _skResetBtn.interactable = spent > 0;
                if (_skResetBtnBg != null)
                {
                    _skResetBtnBg.color = canBulk
                        ? new Color(0.36f, 0.25f, 0.20f, 0.96f)
                        : new Color(0.24f, 0.20f, 0.17f, 0.86f);
                }
                if (_skResetBtnTxt != null)
                {
                    _skResetBtnTxt.text = spent <= 0 ? "Đặt lại hết" : $"Đặt lại hết ({bulkCost}g)";
                    _skResetBtnTxt.color = canBulk
                        ? new Color(0.92f, 0.85f, 0.74f, 1f)
                        : (spent > 0 ? new Color(0.96f, 0.66f, 0.62f, 0.92f) : new Color(0.68f, 0.62f, 0.54f, 0.86f));
                }
            }

            for (int i = 0; i < ActiveSkillsMeta.Length; i++)
            {
                string id = ActiveSkillsMeta[i].id;
                int rank = s.GetSkillRank(id);
                int eqSlot = s.GetEquippedSlotIndex(id);
                bool sel = id == _selectedSkillId;
                if (_activeIcons[i] != null)
                    _activeIcons[i].color = rank > 0 ? Color.white : new Color(0.84f, 0.81f, 0.77f, 0.96f);
                if (_activeRings[i] != null)
                    _activeRings[i].sprite = sel ? _sprSlotCircleActive : _sprSlotCircle;
                if (_activeEqBadges[i] != null)
                {
                    _activeEqBadges[i].SetActive(eqSlot >= 0);
                    if (eqSlot >= 0 && _activeEqBadgeTexts[i] != null)
                        _activeEqBadgeTexts[i].text = $"[{ActiveSkillKeys[eqSlot]}]";
                }
                PaintPips(_activePips[i], rank, _sprPipFullActive);
            }

            for (int i = 0; i < PassiveTalentsMeta.Length; i++)
            {
                string id = PassiveTalentsMeta[i].id;
                int rank = s.GetSkillRank(id);
                int eqSlot = s.GetEquippedSlotIndex(id);
                bool sel = id == _selectedSkillId;
                bool isCrimsonTalent = (id == "talent_strength" || id == "talent_precision" || id == "talent_fortitude");
                if (_passiveIcons[i] != null)
                {
                    // Soften crimson/warm saturation on Sức Mạnh, Sắc Bén & Kiên Cường so all 6 talents harmonize!
                    if (isCrimsonTalent)
                        _passiveIcons[i].color = rank > 0 ? new Color(0.81f, 0.78f, 0.75f, 1f) : new Color(0.71f, 0.69f, 0.67f, 1f);
                    else
                        _passiveIcons[i].color = rank > 0 ? new Color(0.94f, 0.91f, 0.87f, 1f) : new Color(0.82f, 0.79f, 0.75f, 1f);
                }
                if (_passiveFrames[i] != null)
                    _passiveFrames[i].sprite = sel ? _sprSlotSquareActive : _sprSlotSquare;
                if (_passiveEqBadges[i] != null)
                {
                    _passiveEqBadges[i].SetActive(eqSlot >= 0);
                    if (eqSlot >= 0 && _passiveEqBadgeTexts[i] != null)
                        _passiveEqBadgeTexts[i].text = $"Ô{eqSlot + 1}";
                }
                PaintPips(_passivePips[i], rank, _sprPipFullTalent);
            }

            for (int i = 0; i < 3; i++)
            {
                UpdateEquippedIcon(_skEqActiveIcons[i], s.EquippedActiveSkillIds[i]);
                UpdateEquippedIcon(_skEqPassiveIcons[i], s.EquippedPassiveTalentIds[i]);
            }

            SkillMeta selMeta = FindSkillMeta(_selectedSkillId) ?? ActiveSkillsMeta[0];
            int selRank = s.GetSkillRank(selMeta.id);
            Sprite descSp = _theme != null ? _theme.GetSkillIcon(selMeta.id) : null;
            if (_skDescIcon != null)
            {
                _skDescIcon.sprite = descSp;
                _skDescIcon.color = Color.white;
                _skDescIcon.enabled = descSp != null;
                _skDescIcon.rectTransform.localScale = selMeta.isActive ? Vector3.one : new Vector3(1.18f, 1.18f, 1f);
            }
            if (_skDescTitle != null) _skDescTitle.text = $"{selMeta.name} — Cấp {selRank}/5";
            if (_skDescBody != null) _skDescBody.text = $"{selMeta.desc}\n{selMeta.rankValueText(selRank)}";

            if (_popupOpen) RefreshActionPopupButtons();
        }

        private void OnSkillClicked(string skillId, RectTransform anchorRt)
        {
            PlayUi(UiSfxId.Click);
            _selectedSkillId = skillId;
            _slotPickerOpen = false;
            RefreshSkillsTab();

            _popupOpen = true;
            if (_actionPopupBackdrop != null) _actionPopupBackdrop.SetActive(true);
            if (_actionPopupRt != null && anchorRt != null)
            {
                _actionPopupRt.position = anchorRt.position + new Vector3(0f, -54f, 0f);
                Vector2 ap = _actionPopupRt.anchoredPosition;
                ap.x = Mathf.Clamp(ap.x, -435f, 420f);
                ap.y = Mathf.Clamp(ap.y, -200f, 200f);
                _actionPopupRt.anchoredPosition = ap;
            }
            RefreshActionPopupButtons();
        }

        private void RefreshActionPopupButtons()
        {
            PlayerProgressState s = PlayerProgressState.Instance;
            int rank = s.GetSkillRank(_selectedSkillId);
            bool canUp = s.CanUpgradeSkill(_selectedSkillId);
            int eqSlot = s.GetEquippedSlotIndex(_selectedSkillId);
            bool isAct = PlayerProgressState.IsActiveSkillId(_selectedSkillId);

            if (_popupBtnUpgrade != null)
            {
                _popupBtnUpgrade.gameObject.SetActive(true);
                _popupBtnUpgrade.interactable = true; // Keep clickable so disabled press plays soft Error SFX
                if (_popupBtnUpgradeBg != null)
                {
                    _popupBtnUpgradeBg.color = canUp
                        ? new Color(0.24f, 0.46f, 0.28f, 1f)
                        : new Color(0.32f, 0.26f, 0.21f, 0.96f);
                }
                if (_popupUpgradeTxt != null)
                {
                    _popupUpgradeTxt.text = rank >= 5 ? "Đã Tối Đa" : (canUp ? "Nâng Cấp" : "Thiếu Điểm");
                    _popupUpgradeTxt.color = canUp ? ColCream : new Color(0.78f, 0.72f, 0.63f, 1f);
                }
            }

            bool showExtended = rank >= 1;
            if (_popupBtnRefund != null)
            {
                int singleCost = s.GetSingleRankRefundCost();
                bool canAfford = s.Gold >= singleCost;
                _popupBtnRefund.gameObject.SetActive(showExtended);
                _popupBtnRefund.interactable = showExtended; // Keep clickable so short-gold press plays Error SFX + toast
                if (_popupBtnRefundBg != null)
                {
                    _popupBtnRefundBg.color = canAfford
                        ? new Color(0.54f, 0.24f, 0.17f, 1f)
                        : new Color(0.32f, 0.20f, 0.19f, 0.94f);
                }
                if (_popupRefundTxt != null)
                {
                    _popupRefundTxt.text = $"Hoàn Tác (-1) · {singleCost}g";
                    _popupRefundTxt.color = canAfford ? ColCream : new Color(1.00f, 0.690f, 0.651f, 1f);
                }
            }
            if (_popupBtnEquip != null)
            {
                _popupBtnEquip.gameObject.SetActive(showExtended);
                _popupBtnEquip.interactable = showExtended;
                if (_popupEquipTxt != null)
                {
                    string slotName = eqSlot >= 0 ? (isAct ? $"Ô {ActiveSkillKeys[eqSlot]}" : $"Ô {eqSlot + 1}") : "";
                    _popupEquipTxt.text = eqSlot >= 0 ? $"Đổi Ô ({slotName})" : "Trang Bị";
                }
            }
            if (_slotPickerRow != null)
            {
                _slotPickerRow.SetActive(showExtended && _slotPickerOpen);
                if (showExtended && _slotPickerOpen)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        string prefix = isAct ? $"Ô {ActiveSkillKeys[i]}" : $"Ô {i + 1}";
                        string curId = isAct ? s.EquippedActiveSkillIds[i] : s.EquippedPassiveTalentIds[i];
                        _slotPickerLabels[i].text = curId == _selectedSkillId ? $"Gỡ {ActiveSkillKeys[i]}" : prefix;
                        if (!isAct && curId == _selectedSkillId) _slotPickerLabels[i].text = $"Gỡ {i + 1}";
                    }
                }
            }
        }

        private void CloseActionPopup()
        {
            _popupOpen = false;
            _slotPickerOpen = false;
            if (_actionPopupBackdrop != null) _actionPopupBackdrop.SetActive(false);
        }

        private void OnPopupUpgrade()
        {
            if (PlayerProgressState.Instance.UpgradeSkill(_selectedSkillId))
            {
                PlayUi(UiSfxId.Skill_Upgrade);
                RefreshSkillsTab();
            }
            else
            {
                PlayUi(UiSfxId.Error);
            }
        }

        private void OnPopupRefund()
        {
            PlayerProgressState s = PlayerProgressState.Instance;
            int cost = s.GetSingleRankRefundCost();
            if (s.TryRefundSingleSkillRank(_selectedSkillId, out string errMsg))
            {
                PlayUi(UiSfxId.Skill_Refund);
                if (s.GetSkillRank(_selectedSkillId) <= 0)
                    _slotPickerOpen = false;
                RefreshSkillsTab();
                RefreshCharacterTab();
                ShowToastInternal($"Đã hoàn tác 1 bậc (-{cost} Vàng)", 2.2f);
            }
            else
            {
                PlayUi(UiSfxId.Error);
                if (!string.IsNullOrEmpty(errMsg))
                    ShowToastInternal(errMsg, 2.4f);
            }
        }

        private void OnPopupEquipToggle()
        {
            PlayUi(UiSfxId.Click);
            _slotPickerOpen = !_slotPickerOpen;
            RefreshActionPopupButtons();
        }

        private void OnPickEquipSlot(int slotIndex)
        {
            PlayerProgressState s = PlayerProgressState.Instance;
            bool isAct = PlayerProgressState.IsActiveSkillId(_selectedSkillId);
            string curId = isAct ? s.EquippedActiveSkillIds[slotIndex] : s.EquippedPassiveTalentIds[slotIndex];
            if (curId == _selectedSkillId) s.UnequipSkillSlot(isAct, slotIndex);
            else s.EquipSkillToSlot(_selectedSkillId, slotIndex);
            PlayUi(UiSfxId.Skill_Equip);
            _slotPickerOpen = false;
            RefreshSkillsTab();
        }

        private void RefreshInventoryTab()
        {
            PlayerProgressState s = PlayerProgressState.Instance;
            string[] sNames = { "Mới", "Tốt nhất", "ABC" };

            for (int i = 0; i < _invFilterFrames.Length; i++)
            {
                if (_invFilterFrames[i] == null) continue;
                _invFilterFrames[i].sprite = i == _invFilterIdx ? _sprSlotSquareActive : _sprSlotSquare;
            }
            for (int i = 0; i < _invSortImgs.Length; i++)
            {
                if (_invSortImgs[i] == null) continue;
                _invSortImgs[i].sprite = i == _invSortIdx ? _sprTabMatteActive : _sprTabMatteNormal;
            }

            // Gold header display
            ItemDatabaseSO db = ItemDatabaseSO.Instance;
            if (_invGoldCoinImg != null)
            {
                Sprite coinSp = db != null ? db.goldCoinIcon : null;
                _invGoldCoinImg.sprite = coinSp;
                _invGoldCoinImg.enabled = coinSp != null;
            }
            if (_invGoldText != null)
                _invGoldText.text = $"{s.Gold} Vàng";

            // Hidden EquipSlot sub-filter chip
            bool showSubChip = _invFilterIdx == 1 && _invSubEquipSlot != EquipSlot.None;
            if (_invSubChipRoot != null && _invSubChipRoot.activeSelf != showSubChip)
                _invSubChipRoot.SetActive(showSubChip);
            if (showSubChip && _invSubChipText != null)
            {
                string subName = _invSubEquipSlot == EquipSlot.ArmorSet
                    ? "Bộ Giáp"
                    : (_pendingAccessorySlotIndex >= 0 ? $"Phụ kiện (PK {_pendingAccessorySlotIndex + 1})" : "Phụ kiện");
                _invSubChipText.text = $"Đang lọc: {subName}";
            }
            if (_invScrollRt != null)
            {
                PlaceTopLeft(_invScrollRt, 210f, showSubChip ? -98f : -58f, 932f, showSubChip ? 356f : 396f);
            }

            // Filter owned items cleanly
            List<ItemStackSave> filtered = new List<ItemStackSave>();
            IReadOnlyList<ItemStackSave> inv = s.InventoryItems;
            for (int i = 0; i < inv.Count; i++)
            {
                ItemStackSave st = inv[i];
                if (st == null || string.IsNullOrEmpty(st.itemId) || st.quantity <= 0) continue;
                ItemDefinitionSO def = db != null ? db.GetItem(st.itemId) : null;
                if (def == null) continue;

                bool match = _invFilterIdx switch
                {
                    0 => true,
                    1 => def.category == ItemCategory.Equipment && (_invSubEquipSlot == EquipSlot.None || def.equipSlot == _invSubEquipSlot),
                    2 => def.category == ItemCategory.Consumable,
                    3 => def.category == ItemCategory.Material,
                    4 => def.category == ItemCategory.Quest,
                    _ => true
                };
                if (match) filtered.Add(st);
            }

            // Apply sort mode: 0=Mới (keep insertion order), 1=Tốt nhất (rarity/value desc), 2=ABC
            if (_invSortIdx == 1)
            {
                filtered.Sort((a, b) =>
                {
                    ItemDefinitionSO da = db != null ? db.GetItem(a.itemId) : null;
                    ItemDefinitionSO dbDef = db != null ? db.GetItem(b.itemId) : null;
                    int ra = da != null ? (int)da.rarity : 0;
                    int rb = dbDef != null ? (int)dbDef.rarity : 0;
                    if (rb != ra) return rb.CompareTo(ra);
                    int va = da != null ? Mathf.Max(da.buyPrice, da.sellPrice * 2) : 0;
                    int vb = dbDef != null ? Mathf.Max(dbDef.buyPrice, dbDef.sellPrice * 2) : 0;
                    if (vb != va) return vb.CompareTo(va);
                    return string.Compare(da != null ? da.displayName : a.itemId, dbDef != null ? dbDef.displayName : b.itemId, StringComparison.OrdinalIgnoreCase);
                });
            }
            else if (_invSortIdx == 2)
            {
                filtered.Sort((a, b) =>
                {
                    ItemDefinitionSO da = db != null ? db.GetItem(a.itemId) : null;
                    ItemDefinitionSO dbDef = db != null ? db.GetItem(b.itemId) : null;
                    return string.Compare(da != null ? da.displayName : a.itemId, dbDef != null ? dbDef.displayName : b.itemId, StringComparison.OrdinalIgnoreCase);
                });
            }

            // Rebuild grid cells cleanly
            if (_invGridContent != null)
            {
                for (int i = _invGridContent.childCount - 1; i >= 0; i--)
                    Destroy(_invGridContent.GetChild(i).gameObject);

                bool stillContainsSelected = false;
                for (int i = 0; i < filtered.Count; i++)
                {
                    if (filtered[i].itemId == _selectedInvItemId) { stillContainsSelected = true; break; }
                }
                if (!stillContainsSelected)
                    _selectedInvItemId = filtered.Count > 0 ? filtered[0].itemId : string.Empty;

                int totalCells = Mathf.Max(27, ((filtered.Count + 8) / 9) * 9);
                int rows = Mathf.CeilToInt(totalCells / 9f);
                _invGridContent.sizeDelta = new Vector2(0f, rows * 102f + 28f);

                for (int i = 0; i < totalCells; i++)
                {
                    if (i < filtered.Count)
                    {
                        ItemStackSave st = filtered[i];
                        ItemDefinitionSO def = db != null ? db.GetItem(st.itemId) : null;
                        bool isSel = st.itemId == _selectedInvItemId;
                        bool isEq = def != null && def.category == ItemCategory.Equipment && s.IsItemEquipped(st.itemId);
                        string capturedId = st.itemId;

                        GameObject cell = new GameObject($"ItemCell_{i}_{capturedId}", typeof(RectTransform));
                        cell.transform.SetParent(_invGridContent, false);
                        Image cBg = cell.AddComponent<Image>();
                        cBg.sprite = isSel ? _sprSlotSquareActive : _sprSlotSquare;
                        cBg.type = Image.Type.Sliced;
                        cBg.color = isSel ? Color.white : ItemUiHelpers.GetRarityFrameTint(def != null ? def.rarity : ItemRarity.Common);
                        cBg.raycastTarget = true;

                        Button btn = cell.AddComponent<Button>();
                        btn.transition = Selectable.Transition.None;
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() =>
                        {
                            PlayUi(UiSfxId.Click);
                            _selectedInvItemId = capturedId;
                            RefreshInventoryTab();
                        });

                        if (def != null && def.icon != null)
                        {
                            Image ic = CreateChildImage(cell.transform, "Icon", new Vector2(14f, -12f), new Vector2(60f, 60f), def.icon, true);
                            ic.raycastTarget = false;
                        }

                        // Subtle consumable type micro-tag (Thuốc vs Ăn)
                        if (def != null && def.category == ItemCategory.Consumable)
                        {
                            bool isPot = def.IsQuickSlotEligible;
                            string tagTxt = isPot ? "THUỐC" : "ĂN";
                            Color tagCol = isPot ? new Color(0.46f, 0.90f, 0.94f, 1f) : new Color(0.98f, 0.78f, 0.42f, 1f);
                            GameObject tg = new GameObject("ConTag", typeof(RectTransform));
                            tg.transform.SetParent(cell.transform, false);
                            PlaceTopLeft((RectTransform)tg.transform, 4f, -4f, 44f, 16f);
                            Image tbg = tg.AddComponent<Image>();
                            tbg.color = new Color(0.11f, 0.07f, 0.05f, 0.85f);
                            tbg.raycastTarget = false;
                            Text tt = CreateText(tg.transform, "T", 9, FontStyle.Bold, TextAnchor.MiddleCenter, tagCol, tagTxt);
                            Stretch(tt.rectTransform, 0f, 0f, 0f, 0f);
                        }

                        // Gold ĐANG MẶC badge on equipped gear
                        if (isEq)
                        {
                            GameObject eb = new GameObject("EqTag", typeof(RectTransform));
                            eb.transform.SetParent(cell.transform, false);
                            PlaceTopLeft((RectTransform)eb.transform, 4f, -4f, 80f, 17f);
                            Image ebg = eb.AddComponent<Image>();
                            ebg.color = new Color(0.56f, 0.39f, 0.10f, 0.94f);
                            ebg.raycastTarget = false;
                            Text et = CreateText(eb.transform, "T", 9, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, "ĐANG MẶC");
                            Stretch(et.rectTransform, 0f, 0f, 0f, 0f);
                        }

                        // Bottom-right crisp stack count (×5)
                        if (def != null && (def.stackable || st.quantity > 1))
                        {
                            Text qty = CreateText(cell.transform, "Qty", 14, FontStyle.Bold, TextAnchor.LowerRight, ColCream, $"×{st.quantity}");
                            PlaceTopLeft(qty.rectTransform, 42f, -62f, 40f, 22f);
                        }
                    }
                    else
                    {
                        Image emptySlot = CreateChildImage(_invGridContent, $"Empty_{i}", Vector2.zero, new Vector2(88f, 88f), _sprSlotSquare, false);
                        emptySlot.type = Image.Type.Sliced;
                        emptySlot.color = new Color(1f, 1f, 1f, 0.45f);
                        emptySlot.raycastTarget = false;
                    }
                }
            }

            bool empty = filtered.Count == 0;
            if (_invEmptyNotice != null) _invEmptyNotice.SetActive(empty);

            // Bottom Detail Card + Contextual Action Buttons
            ItemDefinitionSO selDef = (!empty && !string.IsNullOrEmpty(_selectedInvItemId) && db != null)
                ? db.GetItem(_selectedInvItemId)
                : null;
            if (_invPrimaryActionBtn != null) _invPrimaryActionBtn.gameObject.SetActive(false);
            if (_invSecondaryActionBtn != null) _invSecondaryActionBtn.gameObject.SetActive(false);

            if (selDef == null)
            {
                Sprite filterSp = _theme != null ? GetFiveTabFilterIcon(_invFilterIdx) : null;
                if (_invDescIcon != null)
                {
                    _invDescIcon.sprite = filterSp;
                    _invDescIcon.color = Color.white;
                    _invDescIcon.enabled = filterSp != null;
                }
                if (_invDescTitle != null)
                {
                    _invDescTitle.color = ColInk;
                    _invDescTitle.text = $"Túi Đồ · {InvFilterNames[Mathf.Clamp(_invFilterIdx, 0, InvFilterNames.Length - 1)]} · Sắp xếp: {sNames[_invSortIdx]}";
                }
                if (_invDescMeta != null) _invDescMeta.text = string.Empty;
                if (_invDescBody != null)
                    _invDescBody.text = "Chưa có vật phẩm nào trong mục này. Tiêu diệt quái vật để thu thập nguyên liệu và Vàng.";
                return;
            }

            int selQty = s.GetItemCount(selDef.itemId);
            if (_invDescIcon != null)
            {
                _invDescIcon.sprite = selDef.icon;
                _invDescIcon.color = Color.white;
                _invDescIcon.enabled = selDef.icon != null;
            }
            if (_invDescTitle != null)
            {
                _invDescTitle.color = ItemUiHelpers.GetRarityColor(selDef.rarity, onLightParchment: true);
                _invDescTitle.text = $"{selDef.displayName}  [{ItemUiHelpers.GetRarityLabel(selDef.rarity)}]";
            }
            if (_invDescMeta != null)
            {
                string typeBadge = ItemUiHelpers.GetTypeBadgeText(selDef);
                string sellTxt = selDef.IsUnsellableEffective ? "Không thể bán" : $"Bán: {selDef.sellPrice} Vàng";
                if (selDef.category == ItemCategory.Consumable)
                {
                    int maxCap = s.GetMaxCarryLimit(selDef);
                    string fullNote = selQty >= maxCap ? " (ĐÃ ĐẦY)" : string.Empty;
                    _invDescMeta.text = $"{typeBadge}  ·  SL: {selQty}/{maxCap}{fullNote}  ·  {sellTxt}";
                }
                else
                {
                    _invDescMeta.text = $"{typeBadge}  ·  SL: {selQty}  ·  {sellTxt}";
                }
            }
            if (_invDescBody != null)
            {
                string fx = selDef.BuildCompactEffectText();
                _invDescBody.text = !string.IsNullOrEmpty(fx) ? $"{fx}\n{selDef.description}" : selDef.description;
            }

            // Contextual Buttons (NO [Gắn ô nhanh] on Food!)
            if (selDef.category == ItemCategory.Equipment)
            {
                bool isEq = _pendingAccessorySlotIndex >= 0 && selDef.equipSlot == EquipSlot.Accessory
                    ? s.IsItemEquippedInSlot(selDef.itemId, EquipSlot.Accessory, _pendingAccessorySlotIndex)
                    : s.IsItemEquipped(selDef.itemId);

                ConfigureInvActionButton(_invPrimaryActionBtn, _invPrimaryActionBg, _invPrimaryActionTxt,
                    isEq ? "Tháo" : "Trang bị",
                    isEq ? new Color(0.52f, 0.24f, 0.16f, 1f) : new Color(0.20f, 0.44f, 0.24f, 1f),
                    interactable: true,
                    onClick: () =>
                    {
                        if (isEq)
                        {
                            if (_pendingAccessorySlotIndex >= 0 && selDef.equipSlot == EquipSlot.Accessory)
                                s.UnequipSlot(EquipSlot.Accessory, _pendingAccessorySlotIndex);
                            else
                                s.UnequipItem(selDef.itemId);
                            PlayUi(UiSfxId.Skill_Refund);
                        }
                        else
                        {
                            s.EquipItem(selDef.itemId, selDef.equipSlot == EquipSlot.Accessory ? _pendingAccessorySlotIndex : -1);
                            PlayUi(UiSfxId.Skill_Equip);
                        }
                        RefreshInventoryTab();
                        RefreshCharacterTab();
                    });
            }
            else if (selDef.category == ItemCategory.Quest && !string.IsNullOrEmpty(selDef.loreBodyText))
            {
                ConfigureInvActionButton(_invPrimaryActionBtn, _invPrimaryActionBg, _invPrimaryActionTxt,
                    "Đọc",
                    new Color(0.42f, 0.28f, 0.14f, 1f),
                    interactable: true,
                    onClick: () =>
                    {
                        PlayUi(UiSfxId.Tab_Switch);
                        s.MarkLoreDiscovered(selDef.itemId);
                        OpenLoreModal(selDef.displayName, selDef.loreBodyText);
                    });
            }
            else if (selDef.category == ItemCategory.Consumable)
            {
                bool isPotion = selDef.IsQuickSlotEligible;
                ConfigureInvActionButton(_invPrimaryActionBtn, _invPrimaryActionBg, _invPrimaryActionTxt,
                    isPotion ? "Sử dụng" : "Ăn",
                    isPotion ? new Color(0.20f, 0.44f, 0.24f, 1f) : new Color(0.58f, 0.36f, 0.12f, 1f),
                    interactable: true,
                    onClick: () =>
                    {
                        if (s.TryUseConsumable(selDef.itemId, out string msg, allowDuringPausedMenu: true))
                        {
                            if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayConsumableSfx(selDef);
                            if (!string.IsNullOrEmpty(msg)) ShowToastInternal(msg, 2.0f);
                        }
                        else
                        {
                            PlayUi(UiSfxId.Error);
                            if (!string.IsNullOrEmpty(msg)) ShowToastInternal(msg, 2.2f);
                        }
                        RefreshInventoryTab();
                    });

                // STRICT RULE: [Gắn ô nhanh] appears ONLY on Potions (allowQuickSlot == true)!
                if (isPotion)
                {
                    bool bound = s.QuickSlotItemId == selDef.itemId;
                    ConfigureInvActionButton(_invSecondaryActionBtn, _invSecondaryActionBg, _invSecondaryActionTxt,
                        bound ? "Đang gắn" : "Gắn ô nhanh",
                        bound ? new Color(0.32f, 0.29f, 0.24f, 0.90f) : new Color(0.24f, 0.38f, 0.56f, 1f),
                        interactable: !bound,
                        onClick: () =>
                        {
                            if (s.SetQuickSlotItem(selDef.itemId))
                            {
                                PlayUi(UiSfxId.Skill_Equip);
                                ShowToastInternal($"Đã gắn {selDef.displayName} vào ô nhanh [1]", 2.0f);
                            }
                            RefreshInventoryTab();
                        });
                }
            }
        }

        private static void ConfigureInvActionButton(
            Button btn, Image bg, Text txt, string label, Color tint, bool interactable, Action onClick)
        {
            if (btn == null) return;
            btn.gameObject.SetActive(true);
            btn.interactable = interactable;
            if (bg != null) bg.color = tint;
            if (txt != null)
            {
                txt.text = label;
                txt.color = interactable ? ColCream : new Color(0.76f, 0.72f, 0.64f, 0.90f);
            }
            btn.onClick.RemoveAllListeners();
            if (interactable && onClick != null)
                btn.onClick.AddListener(() => onClick());
        }

        private Sprite GetFiveTabFilterIcon(int idx)
        {
            if (_theme == null) return null;
            return idx switch
            {
                0 => _theme.ui_filter_all,
                1 => _theme.ui_filter_armor,
                2 => _theme.ui_filter_consumable,
                3 => _theme.ui_filter_material,
                4 => _theme.ui_filter_key,
                _ => _theme.ui_filter_all
            };
        }

        private void TryPinQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return;
            QuestSystem qs = QuestSystem.Instance;
            QuestEntryData q = qs.GetQuest(questId);
            if (q == null || q.isCompleted)
            {
                PlayUi(UiSfxId.Error);
                return;
            }
            if (qs.SetTrackedQuest(questId, playSfx: true))
            {
                _selectedQuestId = questId;
                RefreshQuestsTab();
                if (_questDetailRoot != null && _questDetailRoot.activeSelf)
                    UpdatePinButtonVisual(_questDetailPinBtn, _questDetailPinBg, _questDetailPinTxt, q);
            }
        }

        private static void UpdatePinButtonVisual(Button btn, Image bg, Text txt, QuestEntryData q)
        {
            if (btn == null) return;
            if (q == null || q.isCompleted)
            {
                btn.gameObject.SetActive(true);
                btn.interactable = false;
                if (bg != null) bg.color = new Color(0.32f, 0.29f, 0.25f, 0.85f);
                if (txt != null) { txt.text = "Đã hoàn thành"; txt.color = new Color(0.76f, 0.72f, 0.64f, 0.90f); }
                return;
            }

            bool isPinned = QuestSystem.Instance.TrackedQuestId == q.questId;
            btn.gameObject.SetActive(true);
            btn.interactable = !isPinned;
            if (bg != null)
                bg.color = isPinned ? new Color(0.46f, 0.36f, 0.14f, 0.92f) : new Color(0.20f, 0.42f, 0.24f, 1f);
            if (txt != null)
            {
                txt.text = isPinned ? "★ Đang theo dõi" : "Theo dõi";
                txt.color = isPinned ? ColGold : ColCream;
            }
        }

        private void RefreshQuestsTab()
        {
            if (_questScrollContent == null) return;
            for (int i = _questScrollContent.childCount - 1; i >= 0; i--)
                Destroy(_questScrollContent.GetChild(i).gameObject);

            QuestSystem qs = QuestSystem.Instance;
            List<QuestEntryData> quests = qs.GetSortedQuests(out int completedDividerIdx);
            bool empty = quests.Count == 0;
            if (_questEmptyNotice != null) _questEmptyNotice.gameObject.SetActive(empty);
            if (_questSummaryPinBtn != null) _questSummaryPinBtn.gameObject.SetActive(!empty);
            if (_questSummaryDetailBtn != null) _questSummaryDetailBtn.gameObject.SetActive(!empty);

            if (empty)
            {
                if (_questSummaryIconFrame != null) _questSummaryIconFrame.SetActive(false);
                if (_questSummaryTitleRt != null) PlaceTopLeft(_questSummaryTitleRt, 24f, -18f, 1050f, 30f);
                if (_questSummaryBodyRt != null) PlaceTopLeft(_questSummaryBodyRt, 24f, -52f, 1050f, 44f);
                if (_questSummaryTitle != null) _questSummaryTitle.text = "Nhật Ký Nhiệm Vụ";
                if (_questSummaryBody != null) _questSummaryBody.text = "Chưa có nhiệm vụ nào được nhận.";
                return;
            }

            // Default select tracked quest (or first active quest) — never default to an old completed quest!
            QuestEntryData selectedCheck = !string.IsNullOrEmpty(_selectedQuestId) ? qs.GetQuest(_selectedQuestId) : null;
            if (selectedCheck == null)
            {
                string tracked = qs.TrackedQuestId;
                _selectedQuestId = !string.IsNullOrEmpty(tracked) ? tracked : quests[0].questId;
            }

            string trackedId = qs.TrackedQuestId;
            for (int i = 0; i < quests.Count; i++)
            {
                if (i == completedDividerIdx)
                {
                    GameObject sep = new GameObject("CompletedDivider", typeof(RectTransform));
                    sep.transform.SetParent(_questScrollContent, false);
                    LayoutElement sle = sep.AddComponent<LayoutElement>();
                    sle.minHeight = 28f;
                    sle.preferredHeight = 28f;
                    sle.flexibleWidth = 1f;
                    Text sepTxt = CreateText(sep.transform, "Lbl", 13, FontStyle.Bold, TextAnchor.MiddleCenter,
                        new Color(0.82f, 0.72f, 0.50f, 0.65f), "— ĐÃ HOÀN THÀNH —");
                    Stretch(sepTxt.rectTransform, 10f, 2f, -10f, -2f);
                }

                QuestEntryData q = quests[i];
                string qId = q.questId;
                bool isSel = qId == _selectedQuestId;
                bool isDone = q.isCompleted;
                bool isPinned = !isDone && qId == trackedId;

                GameObject row = new GameObject($"QuestRow_{qId}", typeof(RectTransform));
                row.transform.SetParent(_questScrollContent, false);
                RectTransform rrt = (RectTransform)row.transform;
                rrt.anchorMin = new Vector2(0f, 1f);
                rrt.anchorMax = new Vector2(1f, 1f);
                rrt.pivot = new Vector2(0.5f, 1f);
                rrt.sizeDelta = new Vector2(0f, 84f);
                LayoutElement rle = row.AddComponent<LayoutElement>();
                rle.minHeight = 84f;
                rle.preferredHeight = 84f;
                rle.flexibleWidth = 1f;

                if (isDone)
                {
                    CanvasGroup cg = row.AddComponent<CanvasGroup>();
                    cg.alpha = isSel ? 0.72f : 0.50f;
                }

                Image rBg = row.AddComponent<Image>();
                rBg.raycastTarget = true;
                ApplySliced(rBg, isSel ? _sprSlotSquareActive : _sprSlotSquare, Color.white);
                if (isDone) rBg.color = new Color(0.82f, 0.80f, 0.76f, 1f);

                Button rBtn = row.AddComponent<Button>();
                rBtn.transition = Selectable.Transition.None;
                rBtn.onClick.RemoveAllListeners();
                rBtn.onClick.AddListener(() =>
                {
                    float now = Time.unscaledTime;
                    bool isDouble = (_lastQuestClickId == qId && (now - _lastQuestClickTime) <= 0.35f);
                    _lastQuestClickId = qId;
                    _lastQuestClickTime = now;
                    _selectedQuestId = qId;

                    if (isDouble && !q.isCompleted)
                    {
                        TryPinQuest(qId);
                    }
                    else
                    {
                        PlayUi(UiSfxId.Click);
                        RefreshQuestsTab();
                    }
                });

                // Left antique-gold accent strip for pinned active quest
                if (isPinned)
                {
                    GameObject strip = new GameObject("PinnedStrip", typeof(RectTransform));
                    strip.transform.SetParent(row.transform, false);
                    PlaceTopLeft((RectTransform)strip.transform, 3f, -6f, 6f, 72f);
                    Image sImg = strip.AddComponent<Image>();
                    sImg.color = new Color(0.95f, 0.79f, 0.42f, 1f); // #F2CA6B
                    sImg.raycastTarget = false;
                }

                Sprite catSp = _theme != null
                    ? (q.category == QuestCategory.MainCombat ? _theme.ui_quest_icon_main : _theme.ui_quest_icon_side)
                    : null;
                Image icon = CreateChildImage(row.transform, "CatIcon", new Vector2(16f, -12f), new Vector2(60f, 60f), catSp, preserveAspect: true);
                icon.type = Image.Type.Simple;
                icon.fillAmount = 1f;
                icon.preserveAspect = true;
                icon.color = isDone ? new Color(0.56f, 0.53f, 0.48f, 1f) : Color.white; // #8F887A
                icon.raycastTarget = false;

                Color titleCol = isDone ? new Color(0.66f, 0.62f, 0.57f, 1f) : ColCream; // #A89F92
                Color subCol = isDone ? new Color(0.58f, 0.66f, 0.51f, 1f) : ColMuted;   // #94A882
                string subTxt = isDone ? "✓ Đã hoàn thành" : (q.category == QuestCategory.MainCombat ? "Chính / Chiến đấu" : "Phụ / Thu hoạch");

                PlaceTopLeft(CreateText(row.transform, "Title", 18, FontStyle.Bold, TextAnchor.MiddleLeft, titleCol, q.title).rectTransform, 90f, -14f, 490f, 28f);
                PlaceTopLeft(CreateText(row.transform, "Type", 13, FontStyle.Normal, TextAnchor.MiddleLeft, subCol, subTxt).rectTransform, 90f, -45f, 300f, 22f);

                // Stars moved slightly left to keep clean room for the pinned badge on the right
                for (int st = 0; st < 5; st++)
                {
                    Sprite stSp = st < q.difficultyStars
                        ? (_theme != null ? _theme.ui_quest_star_filled : null)
                        : (_theme != null ? _theme.ui_quest_star_empty : null);
                    Image star = CreateChildImage(row.transform, $"Star_{st}", new Vector2(608f + st * 28f, -29f), new Vector2(24f, 24f), stSp, preserveAspect: true);
                    star.color = isDone ? new Color(0.68f, 0.66f, 0.62f, 0.72f) : Color.white;
                    star.raycastTarget = false;
                }

                if (isPinned)
                {
                    GameObject pill = new GameObject("PinnedPill", typeof(RectTransform));
                    pill.transform.SetParent(row.transform, false);
                    PlaceTopLeft((RectTransform)pill.transform, 782f, -27f, 198f, 30f);
                    Image pBg = pill.AddComponent<Image>();
                    pBg.color = new Color(0.18f, 0.13f, 0.06f, 0.92f);
                    pBg.raycastTarget = false;
                    Outline ol = pill.AddComponent<Outline>();
                    ol.effectColor = new Color(0.95f, 0.79f, 0.42f, 0.92f);
                    ol.effectDistance = new Vector2(1.5f, -1.5f);
                    Text pTxt = CreateText(pill.transform, "Lbl", 12, FontStyle.Bold, TextAnchor.MiddleCenter,
                        new Color(0.95f, 0.79f, 0.42f, 1f), "★ ĐANG THEO DÕI");
                    Stretch(pTxt.rectTransform, 4f, 0f, -4f, 0f);
                }
            }

            QuestEntryData sel = qs.GetQuest(_selectedQuestId) ?? quests[0];
            if (_questSummaryIconFrame != null) _questSummaryIconFrame.SetActive(true);
            if (_questSummaryTitleRt != null) PlaceTopLeft(_questSummaryTitleRt, 108f, -14f, 700f, 30f);
            if (_questSummaryBodyRt != null) PlaceTopLeft(_questSummaryBodyRt, 108f, -46f, 700f, 52f);
            if (_questSummaryTitle != null) _questSummaryTitle.text = sel.title;
            if (_questSummaryBody != null) _questSummaryBody.text = sel.summary;
            if (_questSummaryIcon != null)
            {
                Sprite qSp = _theme != null
                    ? (sel.category == QuestCategory.MainCombat ? _theme.ui_quest_icon_main : _theme.ui_quest_icon_side)
                    : null;
                _questSummaryIcon.sprite = qSp;
                _questSummaryIcon.color = sel.isCompleted ? new Color(0.62f, 0.59f, 0.54f, 1f) : Color.white;
                _questSummaryIcon.enabled = qSp != null;
            }

            UpdatePinButtonVisual(_questSummaryPinBtn, _questSummaryPinBg, _questSummaryPinTxt, sel);
            if (_questSummaryPinBtn != null)
            {
                _questSummaryPinBtn.onClick.RemoveAllListeners();
                _questSummaryPinBtn.onClick.AddListener(() => TryPinQuest(sel.questId));
            }
            if (_questSummaryDetailBtn != null)
            {
                _questSummaryDetailBtn.onClick.RemoveAllListeners();
                _questSummaryDetailBtn.onClick.AddListener(() => { PlayUi(UiSfxId.Click); OpenQuestDetail(sel); });
            }
        }

        private void OpenQuestDetail(QuestEntryData q)
        {
            if (q == null) return;
            if (_questListRoot != null) _questListRoot.SetActive(false);
            if (_questDetailRoot != null) _questDetailRoot.SetActive(true);

            if (_questDetailTitle != null) _questDetailTitle.text = q.title;
            if (_questDetailType != null)
            {
                bool isMain = q.category == QuestCategory.MainCombat;
                string typeLabel = isMain ? "Nhiệm vụ chính" : "Nhiệm vụ phụ";
                _questDetailType.text = q.isCompleted ? $"{typeLabel}  ·  ✓ Đã hoàn thành" : typeLabel;
                _questDetailType.color = isMain
                    ? new Color(0.949f, 0.792f, 0.420f, 1f)  // #F2CA6B antique gold
                    : new Color(0.549f, 0.788f, 0.753f, 1f); // #8CC9C0 celadon teal
            }
            if (_questDetailReward != null) _questDetailReward.text = string.IsNullOrEmpty(q.rewardText) ? "Chưa rõ" : q.rewardText;

            UpdatePinButtonVisual(_questDetailPinBtn, _questDetailPinBg, _questDetailPinTxt, q);
            if (_questDetailPinBtn != null)
            {
                _questDetailPinBtn.onClick.RemoveAllListeners();
                _questDetailPinBtn.onClick.AddListener(() => TryPinQuest(q.questId));
            }

            if (_questObjectivesContent == null) return;
            for (int i = _questObjectivesContent.childCount - 1; i >= 0; i--)
                Destroy(_questObjectivesContent.GetChild(i).gameObject);

            for (int i = 0; i < q.objectives.Count; i++)
            {
                QuestObjectiveData obj = q.objectives[i];
                GameObject row = new GameObject($"Obj_{i}", typeof(RectTransform));
                row.transform.SetParent(_questObjectivesContent, false);
                row.AddComponent<LayoutElement>().preferredHeight = 42f;

                Sprite chkSp = _theme != null ? (obj.completed ? _theme.ui_quest_check_done : _theme.ui_quest_check_empty) : null;
                Image chk = CreateChildImage(row.transform, "Chk", new Vector2(8f, -6f), new Vector2(30f, 30f), chkSp, preserveAspect: true);
                chk.raycastTarget = false;
                Text t = CreateText(row.transform, "Txt", 16, FontStyle.Bold, TextAnchor.MiddleLeft,
                    obj.completed ? ColInk : new Color(0.32f, 0.21f, 0.12f, 1f),
                    $"{obj.description}  ({obj.current}/{obj.required})", useOutline: false);
                PlaceTopLeft(t.rectTransform, 48f, -6f, 760f, 30f);
            }
        }

        private ChapterMapData GetActiveChapterMap() => _selectedMapChapterIdx == 1 ? Chapter2Map : Chapter1Map;

        private void SyncSelectedPinToCurrentScene()
        {
            string cur = SceneManager.GetActiveScene().name;
            for (int i = 0; i < Chapter1Map.pins.Length; i++)
            {
                if (string.Equals(Chapter1Map.pins[i].sceneName, cur, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedMapChapterIdx = 0;
                    _selectedPinIdx = i;
                    return;
                }
            }
            for (int i = 0; i < Chapter2Map.pins.Length; i++)
            {
                if (string.Equals(Chapter2Map.pins[i].sceneName, cur, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedMapChapterIdx = 1;
                    _selectedPinIdx = i;
                    return;
                }
            }
        }

        private Vector2 GetFittedMapDrawnSize()
        {
            Vector2 box = (_mapImageRt != null && _mapImageRt.rect.width > 10f && _mapImageRt.rect.height > 10f)
                ? _mapImageRt.rect.size
                : new Vector2(870f, 422f);

            Sprite sp = _mapArtImg != null ? _mapArtImg.sprite : null;
            if (sp == null || sp.rect.height <= 0.1f) return box;

            float spriteAspect = sp.rect.width / sp.rect.height;
            float boxAspect = box.x / Mathf.Max(0.1f, box.y);
            if (boxAspect > spriteAspect)
                return new Vector2(box.y * spriteAspect, box.y);
            return new Vector2(box.x, box.x / spriteAspect);
        }

        private void RefreshWorldMapTab()
        {
            CheckpointManager.Instance.RefreshStandingCheckpoint();
            PlayerProgressState s = PlayerProgressState.Instance;
            string curScene = SceneManager.GetActiveScene().name;
            bool nearActiveCp = CheckpointManager.Instance.IsPlayerNearActiveCheckpoint;

            ChapterMapData activeMap = GetActiveChapterMap();
            bool isCh2 = _selectedMapChapterIdx == 1;

            // Update Chapter 1 / Chapter 2 toggle buttons & header text
            if (_mapBtnCh1Bg != null) _mapBtnCh1Bg.color = !isCh2 ? new Color(0.32f, 0.21f, 0.12f, 1f) : new Color(0.24f, 0.17f, 0.11f, 0.45f);
            if (_mapBtnCh1Txt != null) _mapBtnCh1Txt.color = !isCh2 ? ColGold : ColInkMuted;
            if (_mapBtnCh2Bg != null) _mapBtnCh2Bg.color = isCh2 ? new Color(0.16f, 0.34f, 0.26f, 1f) : new Color(0.24f, 0.17f, 0.11f, 0.45f);
            if (_mapBtnCh2Txt != null) _mapBtnCh2Txt.color = isCh2 ? new Color(0.62f, 0.98f, 0.80f, 1f) : ColInkMuted;

            if (_mapChapterSubTxt != null) _mapChapterSubTxt.text = isCh2 ? "CHƯƠNG 2" : "CHƯƠNG 1";
            if (_mapChapterTitleTxt != null) _mapChapterTitleTxt.text = isCh2 ? "Rừng Thì Thầm" : "Thung Lũng Mộc Khê";

            if (_mapArtImg != null)
            {
                Sprite targetArt = isCh2
                    ? (SpriteOrNull(_theme?.world_map_ch2) ?? _theme?.world_map_ch1)
                    : _theme?.world_map_ch1;
                if (_mapArtImg.sprite != targetArt) _mapArtImg.sprite = targetArt;
            }

            // Per-chapter Campfire & Boss counters
            int totalChCps = 0;
            int unlockedChCps = 0;
            for (int i = 0; i < activeMap.pins.Length; i++)
            {
                if (!string.IsNullOrEmpty(activeMap.pins[i].checkpointId))
                {
                    totalChCps++;
                    if (s.IsCheckpointUnlocked(activeMap.pins[i].checkpointId)) unlockedChCps++;
                }
            }

            string chapterBossId = isCh2 ? "boss_ancient_tree_map2d" : "boss_guardian_map1d";
            int bossesDead = s.IsBossDefeated(chapterBossId) ? 1 : 0;
            if (_mapValCampfires != null) _mapValCampfires.text = $"{unlockedChCps} / {totalChCps}";
            if (_mapValBosses != null) _mapValBosses.text = $"{bossesDead} / 1";
            if (_mapValLocation != null) _mapValLocation.text = CheckpointManager.GetMapDisplayName(curScene);

            Vector2 drawnSz = GetFittedMapDrawnSize();
            float arrowBob = Mathf.Sin(Time.unscaledTime * 3.8f) * 4.5f;
            bool playerOnThisChapter = false;

            for (int i = 0; i < _mapPinImgs.Count; i++)
            {
                if (i >= activeMap.pins.Length)
                {
                    _mapPinImgs[i].gameObject.SetActive(false);
                    continue;
                }

                _mapPinImgs[i].gameObject.SetActive(true);
                MapPinData pin = activeMap.pins[i];
                bool hasCp = !string.IsNullOrEmpty(pin.checkpointId);
                bool unlocked = hasCp && s.IsCheckpointUnlocked(pin.checkpointId);
                bool sel = i == _selectedPinIdx;

                Vector2 pinPos = new Vector2((pin.normPos.x - 0.5f) * drawnSz.x, (pin.normPos.y - 0.5f) * drawnSz.y);
                _mapPinImgs[i].rectTransform.anchoredPosition = pinPos;
                if (pin.isBossNode)
                {
                    _mapPinImgs[i].sprite = SpriteOrNull(_theme?.ui_minimap_pin_boss) ?? _whiteFallback;
                    _mapPinImgs[i].color = bossesDead > 0 ? new Color(0.62f, 0.58f, 0.64f, 0.82f) : Color.white;
                }
                else
                {
                    _mapPinImgs[i].sprite = unlocked ? _sprMapPinLit : _sprMapPinLocked;
                    _mapPinImgs[i].color = Color.white;
                }
                _mapPinImgs[i].transform.localScale = sel ? Vector3.one * 1.24f : Vector3.one;

                if (_mapPlayerPin != null && string.Equals(curScene, pin.sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    _mapPlayerPin.rectTransform.anchoredPosition = pinPos + new Vector2(-28f, 22f + arrowBob);
                    _mapPlayerPin.gameObject.SetActive(true);
                    playerOnThisChapter = true;
                }
            }

            if (_mapPlayerPin != null && !playerOnThisChapter)
            {
                _mapPlayerPin.gameObject.SetActive(false);
            }

            MapPinData selPin = activeMap.pins[Mathf.Clamp(_selectedPinIdx, 0, activeMap.pins.Length - 1)];
            bool targetIsCp = !string.IsNullOrEmpty(selPin.checkpointId);
            bool targetUnlocked = targetIsCp && s.IsCheckpointUnlocked(selPin.checkpointId);

            if (_mapDescIcon != null)
            {
                Sprite pinSp = selPin.isBossNode
                    ? (SpriteOrNull(_theme?.ui_minimap_pin_boss) ?? _whiteFallback)
                    : (targetUnlocked ? _sprMapPinLit : _sprMapPinLocked);
                _mapDescIcon.sprite = pinSp;
                _mapDescIcon.color = Color.white;
                _mapDescIcon.enabled = pinSp != null;
            }
            if (_mapDetailTitle != null) _mapDetailTitle.text = selPin.title;
            if (_mapDetailBody != null) _mapDetailBody.text = selPin.description;
            if (_map1ALandmarkStrip != null)
            {
                bool showVillagePins = !isCh2 && string.Equals(selPin.sceneName, "Map1A_MocKhe", StringComparison.OrdinalIgnoreCase);
                if (_map1ALandmarkStrip.activeSelf != showVillagePins)
                    _map1ALandmarkStrip.SetActive(showVillagePins);
            }
            if (_mapCh2LandmarkStrip != null)
            {
                bool showCh2Pins = isCh2 && (string.Equals(selPin.sceneName, "Map2A_WhisperingOutskirts", StringComparison.OrdinalIgnoreCase)
                                             || string.Equals(selPin.sceneName, "Map2C_RootSanctuaryApproach", StringComparison.OrdinalIgnoreCase));
                if (_mapCh2LandmarkStrip.activeSelf != showCh2Pins)
                    _mapCh2LandmarkStrip.SetActive(showCh2Pins);
            }

            RefreshMapSecretMarkers(s, drawnSz);

            bool alreadyHere = CheckpointManager.Instance.ActiveStandingCheckpoint != null &&
                               CheckpointManager.Instance.ActiveStandingCheckpoint.CheckpointId == selPin.checkpointId;
            bool canTp = nearActiveCp && targetUnlocked && !alreadyHere;

            if (_mapTeleportBtn != null) _mapTeleportBtn.interactable = true; // Keep clickable to give gentle Error SFX feedback
            if (_mapTeleportBtnBg != null)
            {
                _mapTeleportBtnBg.color = canTp
                    ? new Color(0.18f, 0.36f, 0.22f, 1f)
                    : new Color(0.32f, 0.30f, 0.29f, 0.92f);
            }
            if (_mapTeleportBtnTxt != null)
            {
                _mapTeleportBtnTxt.text = alreadyHere ? "Đang Ở Đây" : (canTp ? "Dịch Chuyển" : (!nearActiveCp ? "Cần Lửa Trại" : "Chưa Mở"));
                _mapTeleportBtnTxt.color = canTp ? ColCream : new Color(0.74f, 0.70f, 0.64f, 1f);
            }
            if (_mapTeleportRuleTxt != null)
            {
                _mapTeleportRuleTxt.text = !nearActiveCp
                    ? "Chỉ có thể dịch chuyển khi đang đứng cạnh lửa trại (Checkpoint)."
                    : (!targetIsCp ? "Đấu trường không có lửa trại trực tiếp." : (!targetUnlocked ? "Lửa trại này chưa được thắp sáng." : "Sẵn sàng dịch chuyển!"));
                _mapTeleportRuleTxt.color = canTp ? new Color(0.16f, 0.42f, 0.22f, 1f) : new Color(0.56f, 0.22f, 0.14f, 1f);
            }
        }

        private void RefreshSystemTab()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_sysSubPanels[i] != null) _sysSubPanels[i].SetActive(i == _sysSubIdx);
                if (_sysNavFrames[i] != null)
                    _sysNavFrames[i].sprite = i == _sysSubIdx ? _sprSlotSquareActive : _sprSlotSquare;
            }

            if (_fullscreenValTxt != null) _fullscreenValTxt.text = Screen.fullScreen ? "Có" : "Không";
            string[] zoomLabels = { "Nhỏ (90%)", "Chuẩn (100%)", "Lớn (112%)" };
            if (_zoomValTxt != null) _zoomValTxt.text = zoomLabels[Mathf.Clamp(_zoomStepIdx, 0, 2)];

            GameAudioManager am = GameAudioManager.Instance;
            float m = Mathf.Clamp01(am != null ? am.MasterVolume : PlayerPrefs.GetFloat("Audio_MasterVol", 1f));
            float sx = Mathf.Clamp01(am != null ? am.SfxVolume : PlayerPrefs.GetFloat("Audio_SfxVol", 0.9f));
            float bg = Mathf.Clamp01(am != null ? am.BgmVolume : PlayerPrefs.GetFloat("Audio_BgmVol", 0.72f));

            if (_volMasterSlider != null) _volMasterSlider.SetValueWithoutNotify(m);
            if (_volSfxSlider != null) _volSfxSlider.SetValueWithoutNotify(sx);
            if (_volBgmSlider != null) _volBgmSlider.SetValueWithoutNotify(bg);
            if (_volMasterPct != null) _volMasterPct.text = $"{Mathf.RoundToInt(m * 100f)}%";
            if (_volSfxPct != null) _volSfxPct.text = $"{Mathf.RoundToInt(sx * 100f)}%";
            if (_volBgmPct != null) _volBgmPct.text = $"{Mathf.RoundToInt(bg * 100f)}%";

            SaveSlotSummary[] allSlots = SaveSystem.GetAllSlotSummaries();
            int usedSlots = 0;
            SaveSlotSummary latestSlot = null;
            for (int i = 0; i < allSlots.Length; i++)
            {
                if (allSlots[i] != null && allSlots[i].hasData)
                {
                    usedSlots++;
                    if (allSlots[i].isMostRecent || latestSlot == null) latestSlot = allSlots[i];
                }
            }
            bool hasSave = usedSlots > 0;
            if (_sysSaveStatusTxt != null)
            {
                CheckpointDefinition cp = CheckpointManager.GetDefinition(PlayerProgressState.Instance.LastCheckpointId);
                string latestStr = latestSlot != null
                    ? $"Ô {latestSlot.slotIndex} · {latestSlot.locationName} ({latestSlot.savedAtDisplay})"
                    : "Chưa lưu";
                _sysSaveStatusTxt.text =
                    $"Cơ chế lưu:  <color=#F2CF78>Chọn 1 trong {SaveSystem.SlotCount} ô tại Lửa Trại ({usedSlots}/{SaveSystem.SlotCount} ô đã dùng)</color>\n" +
                    $"Bản lưu gần nhất:  <color=#F2CF78>{latestStr}</color>\n" +
                    $"Lửa trại hồi sinh:  <color=#F2CF78>{(cp != null ? cp.displayName : "Làng Mộc Khê")}</color>";
            }

            if (_sysDeleteSaveBtn != null)
            {
                _sysDeleteSaveBtn.gameObject.SetActive(true);
                if (_sysDeleteSaveBtnBg != null)
                {
                    _sysDeleteSaveBtnBg.color = hasSave
                        ? new Color(0.18f, 0.36f, 0.22f, 1f)
                        : new Color(0.32f, 0.28f, 0.26f, 0.88f);
                }
                if (_sysDeleteSaveBtnTxt != null)
                {
                    _sysDeleteSaveBtnTxt.text = hasSave
                        ? $"Tải / Quản Lý Ô Lưu ({usedSlots}/{SaveSystem.SlotCount} Ô)"
                        : "Tải / Quản Lý Ô Lưu (Chưa có bản lưu)";
                    _sysDeleteSaveBtnTxt.color = hasSave ? ColCream : ColMuted;
                }
            }

            if (_sysMainMenuBtn != null)
            {
                _sysMainMenuBtn.interactable = !string.IsNullOrEmpty(mainMenuSceneName);
            }
        }

        private void OpenConfirmModal(string title, string body, string confirmLabel, Color confirmTint, Action onConfirm)
        {
            if (_confirmModalRoot == null) return;
            _confirmModalOpen = true;
            _pendingConfirmAction = onConfirm;
            if (_confirmModalTitle != null) _confirmModalTitle.text = title;
            if (_confirmModalBody != null) _confirmModalBody.text = body;
            if (_confirmModalOkTxt != null) _confirmModalOkTxt.text = confirmLabel;
            if (_confirmModalOkBg != null) _confirmModalOkBg.color = confirmTint;
            _confirmModalRoot.SetActive(true);
        }

        private void CloseConfirmModal()
        {
            _confirmModalOpen = false;
            _pendingConfirmAction = null;
            if (_confirmModalRoot != null) _confirmModalRoot.SetActive(false);
        }

        private void ExecuteDeleteCurrentSaveAndRestart()
        {
            PlayUi(UiSfxId.Skill_Refund);
            CloseConfirmModal();

            // 1. Delete save_slot0.json + any .tmp / .bak on disk AND PlayerPrefs quick-save
            SaveSystem.DeleteCurrentSave();
            GameSaveSystem.DeleteSave();

            // 2. Reset ALL in-memory progression systems (suppresses any auto-save cleanly)
            ArenPlayerController.Instance?.Skills?.ClearAllSkillState(resetCooldowns: true);
            PlayerProgressState.Instance.ResetForFreshSave();
            if (CheckpointManager.HasInstance) CheckpointManager.Instance.ResetForFreshSave();
            if (QuestSystem.HasInstance) QuestSystem.Instance.ClearAllQuests();

            _invFilterIdx = 0;
            _invSortIdx = 0;
            _invSubEquipSlot = EquipSlot.None;
            _selectedInvItemId = string.Empty;
            _pendingAccessorySlotIndex = -1;
            _selectedQuestId = null;
            _selectedSkillId = ActiveSkillsMeta[0].id;

            // 3. Reset persistent Aren position back to Map1A_MocKhe default start position (0, -3.2)
            ArenPlayerController.Instance?.TeleportToFreshStartPosition(new Vector3(0.0f, -3.2f, 0f));

            // 4. Restore timeScale, close menu, queue post-reload toast, and reload Map1A_MocKhe cleanly
            CloseMenuInternal(playCloseSfx: false);
            Time.timeScale = 1f;
            _pendingPostReloadToast = "Đã xóa file lưu. Bắt đầu lại từ đầu!";
            TriggerTransitionFade(0.45f);
            SceneManager.LoadScene("Map1A_MocKhe");
        }

        #endregion

        #region UI Construction

        private static void EnsureEventSystem()
        {
            EventSystem[] all = FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            EventSystem keep = null;
            if (all != null && all.Length > 0)
            {
                // Prefer a scene-owned EventSystem (e.g. MainMenu) over a previously created persistent fallback
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].gameObject.scene.name != "DontDestroyOnLoad")
                    {
                        keep = all[i];
                        break;
                    }
                }
                if (keep == null) keep = all[0];

                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i] != keep)
                    {
                        Destroy(all[i].gameObject);
                    }
                }
            }

            if (keep == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                keep = esGo.AddComponent<EventSystem>();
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

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("ESC_Menu_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 100;

            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1920f, 1080f);
            _scaler.matchWidthOrHeight = 0.5f;
            ApplyUiZoom();
            canvasGo.AddComponent<GraphicRaycaster>();

            _menuOverlay = new GameObject("ESC_Menu_Overlay", typeof(RectTransform));
            _menuOverlay.transform.SetParent(canvasGo.transform, false);
            _menuOverlay.SetActive(false);
            Stretch((RectTransform)_menuOverlay.transform, 0f, 0f, 0f, 0f);
            _menuOverlay.AddComponent<Image>().color = new Color(0.06f, 0.04f, 0.02f, 0.72f);

            GameObject root = new GameObject("ESC_Root", typeof(RectTransform));
            root.transform.SetParent(_menuOverlay.transform, false);
            RectTransform rrt = (RectTransform)root.transform;
            rrt.anchorMin = new Vector2(0.5f, 0.5f);
            rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = new Vector2(1260f, 796f);

            BuildTopTabBar(root.transform);

            GameObject mainPanel = new GameObject("Main_WoodPanel", typeof(RectTransform));
            mainPanel.transform.SetParent(root.transform, false);
            PlaceTopLeft((RectTransform)mainPanel.transform, 10f, -88f, 1240f, 678f);
            ApplySliced(mainPanel.AddComponent<Image>(), _theme?.ui_panel_main_wood, ColWoodDark);

            GameObject host = new GameObject("Tabs_ContentHost", typeof(RectTransform));
            host.transform.SetParent(mainPanel.transform, false);
            Stretch((RectTransform)host.transform, 42f, 44f, -42f, -38f);

            for (int i = 0; i < TabCount; i++)
            {
                GameObject p = new GameObject($"TabPanel_{i}", typeof(RectTransform));
                p.transform.SetParent(host.transform, false);
                Stretch((RectTransform)p.transform, 0f, 0f, 0f, 0f);
                _tabPanels[i] = p;
            }

            BuildCharacterTab(_tabPanels[TabCharacter].transform);
            BuildSkillsTab(_tabPanels[TabSkills].transform);
            BuildInventoryTab(_tabPanels[TabInventory].transform);
            BuildQuestsTab(_tabPanels[TabQuests].transform);
            BuildWorldMapTab(_tabPanels[TabWorldMap].transform);
            BuildSystemTab(_tabPanels[TabSystem].transform);

            // Footer hints updated to [A]/[D] Đổi Tab (no conflict with Q/R/C skills!)
            GameObject footer = new GameObject("Footer_Bar", typeof(RectTransform));
            footer.transform.SetParent(mainPanel.transform, false);
            RectTransform frt = (RectTransform)footer.transform;
            frt.anchorMin = new Vector2(0.5f, 0f);
            frt.anchorMax = new Vector2(0.5f, 0f);
            frt.pivot = new Vector2(0.5f, 0.5f);
            frt.anchoredPosition = new Vector2(0f, 19f);
            frt.sizeDelta = new Vector2(720f, 30f);
            ApplySliced(footer.AddComponent<Image>(), _sprWalnutPanel, ColWoodDark);
            Text ft = CreateText(footer.transform, "Txt", 14, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream,
                "[ESC] Đóng Menu   ·   [A] / [D] Đổi Tab   ·   [Click] Chọn");
            Stretch(ft.rectTransform, 10f, 0f, -10f, 0f);

            // Inline 2-step Confirmation Modal (Delete Save & Quit Game)
            BuildConfirmModal(_menuOverlay.transform);

            // Dedicated top-most Canvas (sortingOrder = 150) so campfire auto-save toast ALWAYS renders above EscMenuHud!
            GameObject toastCanvasGo = new GameObject("Toast_HUD_Canvas");
            toastCanvasGo.transform.SetParent(transform, false);
            Canvas toastCanvas = toastCanvasGo.AddComponent<Canvas>();
            toastCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            toastCanvas.pixelPerfect = false;
            toastCanvas.sortingOrder = 150;
            CanvasScaler toastScaler = toastCanvasGo.AddComponent<CanvasScaler>();
            toastScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            toastScaler.referenceResolution = new Vector2(1920f, 1080f);
            toastScaler.matchWidthOrHeight = 0.5f;

            _toastRoot = new GameObject("Toast_Banner", typeof(RectTransform));
            _toastRoot.transform.SetParent(toastCanvasGo.transform, false);
            RectTransform trt = (RectTransform)_toastRoot.transform;
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -22f);
            trt.sizeDelta = new Vector2(880f, 74f);
            ApplySliced(_toastRoot.AddComponent<Image>(), _sprPopupFrame, ColWoodDark);
            Shadow toastSh = _toastRoot.AddComponent<Shadow>();
            toastSh.effectColor = new Color(0.02f, 0.01f, 0.01f, 0.70f);
            toastSh.effectDistance = new Vector2(4f, -5f);
            _toastGroup = _toastRoot.AddComponent<CanvasGroup>();
            _toastGroup.blocksRaycasts = false;

            // Standard UGUI Text with native UiBoldFont & FontStyle.Normal (avoids faux-bold / pixel-snap Vietnamese cramping)
            GameObject toastTextGo = new GameObject("Toast_Text", typeof(RectTransform));
            toastTextGo.transform.SetParent(_toastRoot.transform, false);
            _toastText = toastTextGo.AddComponent<Text>();
            _toastText.font = GameFontProvider.UiBoldFont;
            _toastText.fontStyle = FontStyle.Normal;
            _toastText.fontSize = 20;
            _toastText.alignment = TextAnchor.MiddleCenter;
            _toastText.color = ColGold;
            _toastText.text = string.Empty;
            _toastText.raycastTarget = false;
            _toastText.resizeTextForBestFit = false;
            _toastText.lineSpacing = 1.24f;
            _toastText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _toastText.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow toastTxtSh = toastTextGo.AddComponent<Shadow>();
            toastTxtSh.effectColor = new Color(0.05f, 0.03f, 0.01f, 0.90f);
            toastTxtSh.effectDistance = new Vector2(1.5f, -1.5f);
            Stretch(_toastText.rectTransform, 32f, 10f, -32f, -10f);
            _toastRoot.SetActive(false);

            // Transition Fade
            GameObject fadeGo = new GameObject("Transition_Fade", typeof(RectTransform));
            fadeGo.transform.SetParent(canvasGo.transform, false);
            _fadeOverlay = fadeGo.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.08f, 0.05f, 0.03f, 0f);
            _fadeOverlay.raycastTarget = false;
            Stretch(_fadeOverlay.rectTransform, 0f, 0f, 0f, 0f);
            fadeGo.SetActive(false);
        }

        private void BuildConfirmModal(Transform overlayRoot)
        {
            _confirmModalRoot = new GameObject("Confirm_Modal_Backdrop", typeof(RectTransform));
            _confirmModalRoot.transform.SetParent(overlayRoot, false);
            Stretch((RectTransform)_confirmModalRoot.transform, 0f, 0f, 0f, 0f);
            _confirmModalRoot.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.01f, 0.62f);

            GameObject card = new GameObject("Confirm_Card", typeof(RectTransform));
            card.transform.SetParent(_confirmModalRoot.transform, false);
            RectTransform crt = (RectTransform)card.transform;
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(560f, 246f);
            ApplySliced(card.AddComponent<Image>(), _sprPopupFrame, ColWoodDark);
            Shadow sh = card.AddComponent<Shadow>();
            sh.effectColor = new Color(0.02f, 0.01f, 0.01f, 0.72f);
            sh.effectDistance = new Vector2(8f, -10f);

            _confirmModalTitle = CreateText(card.transform, "Title", 22, FontStyle.Bold, TextAnchor.MiddleCenter, ColGold, "XÁC NHẬN");
            PlaceTopLeft(_confirmModalTitle.rectTransform, 24f, -22f, 512f, 34f);

            _confirmModalBody = CreateText(card.transform, "Body", 17, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, "");
            _confirmModalBody.lineSpacing = 1.38f;
            PlaceTopLeft(_confirmModalBody.rectTransform, 34f, -68f, 492f, 82f);

            GameObject okGo = new GameObject("Btn_Confirm", typeof(RectTransform));
            okGo.transform.SetParent(card.transform, false);
            PlaceTopLeft((RectTransform)okGo.transform, 52f, -168f, 214f, 50f);
            _confirmModalOkBg = okGo.AddComponent<Image>();
            ApplySliced(_confirmModalOkBg, _sprButtonBase, new Color(0.52f, 0.21f, 0.18f, 1f));
            _confirmModalOkBg.color = new Color(0.52f, 0.21f, 0.18f, 1f);
            okGo.AddComponent<Button>().onClick.AddListener(() =>
            {
                Action act = _pendingConfirmAction;
                CloseConfirmModal();
                act?.Invoke();
            });
            _confirmModalOkTxt = CreateText(okGo.transform, "Txt", 18, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, "Xác Nhận");
            Stretch(_confirmModalOkTxt.rectTransform, 8f, 2f, -8f, -2f);

            GameObject cancelGo = new GameObject("Btn_Cancel", typeof(RectTransform));
            cancelGo.transform.SetParent(card.transform, false);
            PlaceTopLeft((RectTransform)cancelGo.transform, 294f, -168f, 214f, 50f);
            Image cBg = cancelGo.AddComponent<Image>();
            ApplySliced(cBg, _sprButtonBase, new Color(0.34f, 0.28f, 0.23f, 1f));
            cBg.color = new Color(0.34f, 0.28f, 0.23f, 1f);
            cancelGo.AddComponent<Button>().onClick.AddListener(() => { PlayUi(UiSfxId.Click); CloseConfirmModal(); });
            Stretch(CreateText(cancelGo.transform, "Txt", 18, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, "Hủy").rectTransform, 8f, 2f, -8f, -2f);

            _confirmModalRoot.SetActive(false);
        }

        private void BuildTopTabBar(Transform parent)
        {
            const float w = 188f, h = 84f, gap = 10f;
            float totalW = TabCount * w + (TabCount - 1) * gap;
            float startX = (1260f - totalW) * 0.5f;

            for (int i = 0; i < TabCount; i++)
            {
                EscMenuTab tabEnum = (EscMenuTab)i;
                GameObject go = new GameObject($"Tab_{TabLabels[i]}", typeof(RectTransform));
                go.transform.SetParent(parent, false);
                PlaceTopLeft((RectTransform)go.transform, startX + i * (w + gap), -14f, w, h);

                Image bg = go.AddComponent<Image>();
                ApplySliced(bg, _sprTabMatteNormal, ColWoodDark);
                Button btn = go.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => SelectTab(tabEnum, playTabSfx: true));

                Image icon = CreateChildImage(go.transform, "Icon", new Vector2((w - 46f) * 0.5f, 10f), new Vector2(46f, 46f),
                    _theme != null ? _theme.GetTabIcon(i) : null, preserveAspect: true);
                icon.raycastTarget = false;

                Text lbl = CreateText(go.transform, "Lbl", 15, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, TabLabels[i]);
                PlaceTopLeft(lbl.rectTransform, 8f, -44f, w - 16f, 32f);

                _tabButtons[i] = btn;
                _tabBgImgs[i] = bg;
                _tabIconImgs[i] = icon;
            }
        }

        private void BuildCharacterTab(Transform parent)
        {
            GameObject parch = new GameObject("Char_Parchment", typeof(RectTransform));
            parch.transform.SetParent(parent, false);
            Stretch((RectTransform)parch.transform, 8f, 8f, -8f, -8f);
            ApplySliced(parch.AddComponent<Image>(), _sprCreamParchment, Color.white);

            // Smooth matte walnut "THẺ NHÂN VẬT" header
            GameObject hdr = new GameObject("HeaderPlate", typeof(RectTransform));
            hdr.transform.SetParent(parch.transform, false);
            PlaceTopLeft((RectTransform)hdr.transform, 330f, -16f, 480f, 54f);
            ApplySliced(hdr.AddComponent<Image>(), _sprWalnutPanel, ColWoodDark);
            Stretch(CreateText(hdr.transform, "Txt", 23, FontStyle.Bold, TextAnchor.MiddleCenter, ColGold, "THẺ NHÂN VẬT").rectTransform, 18f, 4f, -18f, -4f);

            // Left Profile column: Portrait + Info + Balanced Lower-Left Badge Strip ("Huy hiệu Làng Mộc Khê")
            Image pFrame = CreateChildImage(parch.transform, "PortraitFrame", new Vector2(36f, -86f), new Vector2(164f, 192f), _sprWalnutPanel, false);
            pFrame.type = Image.Type.Sliced;
            Image port = CreateChildImage(pFrame.transform, "Portrait", new Vector2(10f, -10f), new Vector2(144f, 172f), _theme?.portrait_aren, true);
            port.raycastTarget = false;

            _charProfileText = CreateText(parch.transform, "ProfileInfo", 18, FontStyle.Bold, TextAnchor.UpperLeft, ColInk, "", useOutline: false);
            _charProfileText.lineSpacing = 1.46f;
            PlaceTopLeft(_charProfileText.rectTransform, 218f, -96f, 314f, 168f);

            // Recessed cream/parchment badge strip balancing the lower-left profile area cleanly!
            GameObject badgeStrip = new GameObject("VillageBadge_Plate", typeof(RectTransform));
            badgeStrip.transform.SetParent(parch.transform, false);
            PlaceTopLeft((RectTransform)badgeStrip.transform, 36f, -292f, 496f, 82f);
            ApplySliced(badgeStrip.AddComponent<Image>(), _sprCreamInset, Color.white);

            Image emb = CreateChildImage(badgeStrip.transform, "ValleyEmblem", new Vector2(18f, -11f), new Vector2(56f, 60f), _theme?.ui_char_emblem, true);
            emb.raycastTarget = false;
            Image sticker = CreateChildImage(badgeStrip.transform, "ValleySticker", new Vector2(86f, -12f), new Vector2(60f, 58f), _theme?.ui_char_sticker_valley, true);
            sticker.raycastTarget = false;

            Text badgeTitle = CreateText(badgeStrip.transform, "BadgeTitle", 16, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "Huy hiệu Làng Mộc Khê", useOutline: false);
            PlaceTopLeft(badgeTitle.rectTransform, 162f, -16f, 316f, 24f);
            Text badgeSub = CreateText(badgeStrip.transform, "BadgeSub", 13, FontStyle.Normal, TextAnchor.MiddleLeft, ColInkMuted, "Dấu ấn hộ vệ của thung lũng thanh bình", useOutline: false);
            PlaceTopLeft(badgeSub.rectTransform, 162f, -42f, 316f, 22f);

            // Right: Structured 2-Column × 4-Row Stat Grid ("CHỈ SỐ CƠ BẢN")
            GameObject statBox = new GameObject("StatBox", typeof(RectTransform));
            statBox.transform.SetParent(parch.transform, false);
            PlaceTopLeft((RectTransform)statBox.transform, 550f, -86f, 554f, 288f);
            ApplySliced(statBox.AddComponent<Image>(), _sprCreamInset, Color.white);

            // Header strip strictly inside top padding (never intersects border)
            GameObject statHdr = new GameObject("StatHeader", typeof(RectTransform));
            statHdr.transform.SetParent(statBox.transform, false);
            PlaceTopLeft((RectTransform)statHdr.transform, 14f, -12f, 526f, 32f);
            statHdr.AddComponent<Image>().color = new Color(0.24f, 0.15f, 0.09f, 0.14f);
            Stretch(CreateText(statHdr.transform, "Txt", 17, FontStyle.Bold, TextAnchor.MiddleCenter, ColInk, "CHỈ SỐ CƠ BẢN", useOutline: false).rectTransform, 8f, 0f, -8f, 0f);

            // Column Subheaders
            PlaceTopLeft(CreateText(statBox.transform, "SubL", 13, FontStyle.Bold, TextAnchor.MiddleLeft, ColInkMuted, "SINH LỰC & PHÒNG THỦ", useOutline: false).rectTransform, 22f, -52f, 242f, 22f);
            PlaceTopLeft(CreateText(statBox.transform, "SubR", 13, FontStyle.Bold, TextAnchor.MiddleLeft, ColInkMuted, "TẤN CÔNG", useOutline: false).rectTransform, 290f, -52f, 242f, 22f);

            // Delicate vertical divider between the two stat columns
            GameObject statDiv = new GameObject("ColDivider", typeof(RectTransform));
            statDiv.transform.SetParent(statBox.transform, false);
            PlaceTopLeft((RectTransform)statDiv.transform, 276f, -54f, 2f, 214f);
            statDiv.AddComponent<Image>().color = new Color(0.42f, 0.29f, 0.18f, 0.32f);

            string[] leftLabels = { "HP Tối Đa", "Stamina Tối Đa", "Hồi Stamina", "Giảm Sát Thương" };
            string[] rightLabels = { "ATK", "Tỉ Lệ Chí Mạng", "ST Chí Mạng", "Tốc Độ Đánh" };
            for (int r = 0; r < 4; r++)
            {
                float ry = -80f - r * 48f;
                BuildStatGridCell(statBox.transform, 18f, ry, 250f, 42f, leftLabels[r], r % 2 == 0, out _charStatValsLeft[r]);
                BuildStatGridCell(statBox.transform, 286f, ry, 250f, 42f, rightLabels[r], r % 2 == 0, out _charStatValsRight[r]);
            }

            // Bottom Shelf: ONE shared horizontal centerline container — ALL 12 slots locked to 56x56px, exact Y & label baseline!
            GameObject shelf = new GameObject("Bottom_Shelf", typeof(RectTransform));
            shelf.transform.SetParent(parch.transform, false);
            PlaceTopLeft((RectTransform)shelf.transform, 36f, -396f, 1068f, 134f);

            PlaceTopLeft(CreateText(shelf.transform, "EqHdr", 15, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "TRANG BỊ (3)", useOutline: false).rectTransform, 0f, -2f, 384f, 22f);
            PlaceTopLeft(CreateText(shelf.transform, "SkHdr", 15, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "KỸ NĂNG & THIÊN PHÚ", useOutline: false).rectTransform, 444f, -2f, 420f, 22f);

            const float slotSz = 56f;
            const float slotGap = 10f;
            const float slotY = -32f;
            const float lblY = -94f;

            string[] eqNames = { "Bộ Giáp", "Phụ kiện 1", "Phụ kiện 2" };
            string[] eqShort = { "Bộ Giáp", "PK 1", "PK 2" };
            EquipSlot[] eqSlots = { EquipSlot.ArmorSet, EquipSlot.Accessory, EquipSlot.Accessory };
            int[] accIndices = { -1, 0, 1 };
            Sprite[] eqIcons =
            {
                _theme != null ? _theme.ui_slot_icon_armor : null,
                _theme != null ? _theme.ui_slot_icon_accessory : null,
                _theme != null ? _theme.ui_slot_icon_accessory : null
            };
            float[] eqXs = { 74f, 172f, 270f };

            for (int i = 0; i < 3; i++)
            {
                EquipSlot targetSlot = eqSlots[i];
                int accIdx = accIndices[i];
                string hintLabel = eqNames[i];
                float sx = eqXs[i];

                Image sq = CreateChildImage(shelf.transform, $"EqSlot_{i}", new Vector2(sx, slotY), new Vector2(slotSz, slotSz), _sprSlotSquare, false);
                sq.type = Image.Type.Sliced;
                sq.raycastTarget = true;
                _charEqSlotFrames[i] = sq;

                Button eqBtn = sq.gameObject.AddComponent<Button>();
                eqBtn.transition = Selectable.Transition.None;
                eqBtn.onClick.RemoveAllListeners();
                eqBtn.onClick.AddListener(() => JumpToInventorySubFilter(targetSlot, accIdx));

                SlotHoverHandler hover = sq.gameObject.AddComponent<SlotHoverHandler>();
                hover.OnEnter = () =>
                {
                    sq.sprite = _sprSlotSquareActive;
                    if (_charHoverHintText != null) _charHoverHintText.text = $"Nhấn để xem {hintLabel} trong Túi Đồ";
                };
                hover.OnExit = () =>
                {
                    RefreshCharacterTab();
                };

                Image sil = CreateChildImage(sq.transform, "Icon", new Vector2(9f, -9f), new Vector2(38f, 38f), eqIcons[i], true);
                sil.color = new Color(0.95f, 0.89f, 0.76f, 0.72f);
                sil.raycastTarget = false;
                _charEqSlotIcons[i] = sil;

                PlaceTopLeft(CreateText(shelf.transform, $"EqNm_{i}", 12, FontStyle.Bold, TextAnchor.MiddleCenter, ColInk, eqShort[i], useOutline: false).rectTransform, sx - 8f, lblY, slotSz + 16f, 18f);
            }

            // Subtle vertical antique-bronze divider separating TRANG BỊ (3) and KỸ NĂNG & THIÊN PHÚ
            GameObject shelfDiv = new GameObject("Shelf_BronzeDivider", typeof(RectTransform));
            shelfDiv.transform.SetParent(shelf.transform, false);
            PlaceTopLeft((RectTransform)shelfDiv.transform, 414f, -24f, 2f, 92f);
            shelfDiv.AddComponent<Image>().color = new Color(0.58f, 0.43f, 0.24f, 0.65f);

            // 3 Active Skill circles ([Q], [R], [C]) + 3 Passive Talent squares (TP 1..3) — EXACT SAME 56x56, Y & label baseline!
            const float actStartX = 444f;
            const float pasStartX = 668f;
            for (int i = 0; i < 3; i++)
            {
                int slotIdx = i;
                string keyLabel = ActiveSkillKeys[i];
                float ax = actStartX + i * (slotSz + slotGap);

                Image cSlot = CreateChildImage(shelf.transform, $"CharAct_{i}", new Vector2(ax, slotY), new Vector2(slotSz, slotSz), _sprSlotCircle, true);
                Button cBtn = cSlot.gameObject.AddComponent<Button>();
                cBtn.transition = Selectable.Transition.None;
                cBtn.onClick.AddListener(() => JumpToSkillsFromSlot(isActiveSlot: true, slotIdx));
                SlotHoverHandler cHover = cSlot.gameObject.AddComponent<SlotHoverHandler>();
                cHover.OnEnter = () =>
                {
                    cSlot.sprite = _sprSlotCircleActive;
                    if (_charHoverHintText != null) _charHoverHintText.text = $"Nhấn để chỉnh Kỹ Năng ô [{keyLabel}]";
                };
                cHover.OnExit = () =>
                {
                    cSlot.sprite = _sprSlotCircle;
                    if (_charHoverHintText != null) _charHoverHintText.text = "Nhấn vào ô Trang Bị để lọc nhanh Túi Đồ · Nhấn ô Kỹ Năng để mở bảng Kỹ Năng";
                };

                _charEqActiveIcons[i] = CreateChildImage(cSlot.transform, "Icon", new Vector2(7f, -7f), new Vector2(42f, 42f), null, true);
                _charEqActiveIcons[i].raycastTarget = false;
                PlaceTopLeft(CreateText(shelf.transform, $"CharActK_{i}", 12, FontStyle.Bold, TextAnchor.MiddleCenter, ColInk, $"[{keyLabel}]", useOutline: false).rectTransform, ax - 4f, lblY, slotSz + 8f, 18f);

                float px = pasStartX + i * (slotSz + slotGap);
                Image pSlot = CreateChildImage(shelf.transform, $"CharPas_{i}", new Vector2(px, slotY), new Vector2(slotSz, slotSz), _sprSlotSquare, false);
                pSlot.type = Image.Type.Sliced;
                Button pBtn = pSlot.gameObject.AddComponent<Button>();
                pBtn.transition = Selectable.Transition.None;
                pBtn.onClick.AddListener(() => JumpToSkillsFromSlot(isActiveSlot: false, slotIdx));
                SlotHoverHandler pHover = pSlot.gameObject.AddComponent<SlotHoverHandler>();
                pHover.OnEnter = () =>
                {
                    pSlot.sprite = _sprSlotSquareActive;
                    if (_charHoverHintText != null) _charHoverHintText.text = $"Nhấn để chỉnh Thiên Phú ô TP {slotIdx + 1}";
                };
                pHover.OnExit = () =>
                {
                    pSlot.sprite = _sprSlotSquare;
                    if (_charHoverHintText != null) _charHoverHintText.text = "Nhấn vào ô Trang Bị để lọc nhanh Túi Đồ · Nhấn ô Kỹ Năng để mở bảng Kỹ Năng";
                };

                GameObject pMask = new GameObject("IconClip", typeof(RectTransform));
                pMask.transform.SetParent(pSlot.transform, false);
                Stretch((RectTransform)pMask.transform, 6f, 6f, -6f, -6f);
                pMask.AddComponent<RectMask2D>();
                GameObject pIconGo = new GameObject("Icon", typeof(RectTransform));
                pIconGo.transform.SetParent(pMask.transform, false);
                Stretch((RectTransform)pIconGo.transform, -5f, -5f, 5f, 5f);
                Image pIconImg = pIconGo.AddComponent<Image>();
                pIconImg.preserveAspect = true;
                pIconImg.color = Color.white;
                pIconImg.enabled = false;
                pIconImg.raycastTarget = false;
                _charEqPassiveIcons[i] = pIconImg;
                PlaceTopLeft(CreateText(shelf.transform, $"CharPasK_{i}", 12, FontStyle.Bold, TextAnchor.MiddleCenter, ColInk, $"TP {i + 1}", useOutline: false).rectTransform, px - 4f, lblY, slotSz + 8f, 18f);
            }

            _charHoverHintText = CreateText(parch.transform, "HoverHint", 13, FontStyle.Italic, TextAnchor.MiddleCenter, ColInk,
                "Nhấn vào ô Trang Bị để lọc nhanh Túi Đồ · Nhấn vào ô Kỹ Năng để mở bảng Kỹ Năng", useOutline: false);
            PlaceTopLeft(_charHoverHintText.rectTransform, 36f, -536f, 1068f, 22f);
        }

        private void BuildStatGridCell(Transform parent, float x, float y, float w, float h, string label, bool shadedRow, out Text valueText)
        {
            GameObject row = new GameObject($"StatRow_{label}", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)row.transform, x, y, w, h);
            Image bg = row.AddComponent<Image>();
            bg.color = shadedRow ? new Color(0.22f, 0.14f, 0.08f, 0.08f) : new Color(0.22f, 0.14f, 0.08f, 0.025f);
            bg.raycastTarget = false;

            Text lbl = CreateText(row.transform, "Lbl", 15, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, label, useOutline: false);
            PlaceTopLeft(lbl.rectTransform, 10f, 0f, w * 0.62f, h);

            valueText = CreateText(row.transform, "Val", 16, FontStyle.Bold, TextAnchor.MiddleRight, ColInkValue, "0", useOutline: false);
            PlaceTopLeft(valueText.rectTransform, w * 0.58f, 0f, w * 0.42f - 10f, h);
        }

        private void BuildSkillsTab(Transform parent)
        {
            GameObject leftCol = new GameObject("Skills_LeftCol", typeof(RectTransform));
            leftCol.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)leftCol.transform, 8f, -8f, 286f, 572f);
            ApplySliced(leftCol.AddComponent<Image>(), _sprWalnutPanel, ColWoodDark);

            _skSidebarHeader = CreateText(leftCol.transform, "Header", 20, FontStyle.Bold, TextAnchor.MiddleCenter, ColGold, "AREN — Lv 1");
            PlaceTopLeft(_skSidebarHeader.rectTransform, 12f, -12f, 262f, 28f);

            Image pf = CreateChildImage(leftCol.transform, "PortraitFrame", new Vector2(77f, -46f), new Vector2(132f, 144f), _sprSlotSquare, false);
            pf.type = Image.Type.Sliced;
            pf.raycastTarget = false;
            CreateChildImage(pf.transform, "Aren", new Vector2(8f, -8f), new Vector2(116f, 128f), _theme != null ? _theme.portrait_aren : null, true).raycastTarget = false;

            _skHpFill = CreateMiniBar(leftCol.transform, "HP", new Vector2(22f, -198f), new Vector2(242f, 16f), new Color(0.82f, 0.23f, 0.23f, 1f));
            _skStamFill = CreateMiniBar(leftCol.transform, "Stam", new Vector2(22f, -220f), new Vector2(242f, 13f), new Color(0.30f, 0.74f, 0.42f, 1f));

            _skCoreStatsText = CreateText(leftCol.transform, "Stats", 15, FontStyle.Bold, TextAnchor.UpperLeft, ColCream, "");
            _skCoreStatsText.lineSpacing = 1.38f;
            PlaceTopLeft(_skCoreStatsText.rectTransform, 22f, -242f, 244f, 106f);

            _skPoolSkillText = CreatePointPoolPill(leftCol.transform, "PoolSkill", new Vector2(18f, -356f), ColCyanAccent, "Điểm Kỹ Năng: 0");
            _skPoolTalentText = CreatePointPoolPill(leftCol.transform, "PoolTalent", new Vector2(18f, -402f), ColGold, "Điểm Thiên Phú: 0");

            // Per-click refund fee status line + optional compact muted bulk-respec button
            _skResetHintTxt = CreateText(leftCol.transform, "ResetHint", 14, FontStyle.Bold, TextAnchor.UpperCenter, new Color(0.92f, 0.85f, 0.70f, 1f), "Hoàn tác từng bậc: 15 Vàng / lần");
            _skResetHintTxt.lineSpacing = 1.28f;
            PlaceTopLeft(_skResetHintTxt.rectTransform, 14f, -454f, 258f, 44f);

            GameObject rstGo = new GameObject("Btn_ResetSkills", typeof(RectTransform));
            rstGo.transform.SetParent(leftCol.transform, false);
            PlaceTopLeft((RectTransform)rstGo.transform, 38f, -504f, 210f, 34f);
            _skResetBtnBg = rstGo.AddComponent<Image>();
            ApplySliced(_skResetBtnBg, _sprButtonBase, new Color(0.30f, 0.24f, 0.20f, 0.90f));
            _skResetBtnBg.color = new Color(0.30f, 0.24f, 0.20f, 0.90f);
            _skResetBtnBg.raycastTarget = true;
            _skResetBtn = rstGo.AddComponent<Button>();
            _skResetBtn.targetGraphic = _skResetBtnBg;
            _skResetBtn.onClick.RemoveAllListeners();
            _skResetBtn.onClick.AddListener(() =>
            {
                PlayerProgressState st = PlayerProgressState.Instance;
                int spent = st.GetTotalSpentSkillAndTalentPoints();
                int cost = st.GetSkillResetGoldCost();
                if (spent <= 0)
                {
                    PlayUi(UiSfxId.Error);
                    ShowToastInternal("Chưa có điểm nào để đặt lại.", 2.0f);
                    return;
                }
                if (st.Gold < cost)
                {
                    PlayUi(UiSfxId.Error);
                    ShowToastInternal($"Cần {cost} Vàng để đặt lại toàn bộ (hoặc hoàn tác từng bậc {st.GetSingleRankRefundCost()}g).", 2.8f);
                    return;
                }
                PlayUi(UiSfxId.Click);
                OpenConfirmModal(
                    "ĐẶT LẠI TOÀN BỘ ĐIỂM",
                    $"Dùng {cost} Vàng (giảm 30% so với hoàn từng bậc) để hoàn toàn bộ {spent} điểm Kỹ Năng & Thiên Phú?",
                    "Xác nhận",
                    new Color(0.56f, 0.20f, 0.16f, 1f),
                    () =>
                    {
                        if (st.TryResetAllSkillsAndTalents(out string failReason))
                        {
                            PlayUi(UiSfxId.Skill_Refund);
                            RefreshSkillsTab();
                            RefreshCharacterTab();
                            ShowToastInternal($"Đã đặt lại toàn bộ điểm (-{cost} Vàng)", 2.6f);
                        }
                        else
                        {
                            PlayUi(UiSfxId.Error);
                            if (!string.IsNullOrEmpty(failReason)) ShowToastInternal(failReason, 2.4f);
                        }
                    });
            });
            _skResetBtnTxt = CreateText(rstGo.transform, "Lbl", 13, FontStyle.Bold, TextAnchor.MiddleCenter, ColMuted, "Đặt lại hết");
            Stretch(_skResetBtnTxt.rectTransform, 6f, 2f, -6f, -2f);

            // KỸ NĂNG (5 circles + 3 equipped [Q][R][C])
            PlaceTopLeft(CreateText(parent, "ActHdr", 21, FontStyle.Bold, TextAnchor.MiddleLeft, ColGold, "KỸ NĂNG").rectTransform, 324f, -10f, 240f, 30f);
            for (int i = 0; i < 5; i++)
            {
                string id = ActiveSkillsMeta[i].id;
                GameObject btnGo = new GameObject($"ActSkill_{id}", typeof(RectTransform));
                btnGo.transform.SetParent(parent, false);
                RectTransform rt = (RectTransform)btnGo.transform;
                PlaceTopLeft(rt, 324f + i * 102f, -48f, 90f, 90f);
                _activeAnchors[i] = rt;

                Image ring = btnGo.AddComponent<Image>();
                ring.sprite = _sprSlotCircle;
                ring.preserveAspect = true;
                _activeRings[i] = ring;
                Button btn = btnGo.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => OnSkillClicked(id, rt));

                _activeIcons[i] = CreateChildImage(btnGo.transform, "Icon", new Vector2(9f, -9f), new Vector2(72f, 72f), _theme?.GetSkillIcon(id), true);
                _activeIcons[i].raycastTarget = false;

                _activeEqBadges[i] = CreateCornerTag(btnGo.transform, out _activeEqBadgeTexts[i], ColCyanAccent);
                _activePips[i] = CreateRankPips(parent, new Vector2(331f + i * 102f, -144f));
                PlaceTopLeft(CreateText(parent, $"ActNm_{i}", 12, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, ActiveSkillsMeta[i].name).rectTransform, 313f + i * 102f, -163f, 112f, 20f);
            }

            PlaceTopLeft(CreateText(parent, "EqActHdr", 13, FontStyle.Bold, TextAnchor.MiddleCenter, ColMuted, "ĐANG TRANG BỊ").rectTransform, 876f, -18f, 248f, 22f);
            for (int i = 0; i < 3; i++)
            {
                Image slot = CreateChildImage(parent, $"EqAct_{i}", new Vector2(876f + i * 86f, -52f), new Vector2(76f, 76f), _sprSlotCircle, true);
                _skEqActiveIcons[i] = CreateChildImage(slot.transform, "Icon", new Vector2(9f, -9f), new Vector2(58f, 58f), null, true);
                _skEqActiveIcons[i].raycastTarget = false;
                PlaceTopLeft(CreateText(parent, $"EqActKey_{i}", 14, FontStyle.Bold, TextAnchor.MiddleCenter, ColGold, $"[{ActiveSkillKeys[i]}]").rectTransform, 876f + i * 86f, -134f, 76f, 22f);
            }

            // THIÊN PHÚ (3x2 unified warm-bronze frames + subtle inner vignette harmonizing Sức Mạnh & Sắc Bén!)
            PlaceTopLeft(CreateText(parent, "PasHdr", 21, FontStyle.Bold, TextAnchor.MiddleLeft, ColGold, "THIÊN PHÚ").rectTransform, 324f, -196f, 240f, 30f);
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                string id = PassiveTalentsMeta[i].id;
                float x = 324f + col * 144f;
                float y = -236f - row * 114f;

                GameObject btnGo = new GameObject($"Talent_{id}", typeof(RectTransform));
                btnGo.transform.SetParent(parent, false);
                RectTransform rt = (RectTransform)btnGo.transform;
                PlaceTopLeft(rt, x, y, 80f, 80f);
                _passiveAnchors[i] = rt;

                Image frame = btnGo.AddComponent<Image>();
                ApplySliced(frame, _sprSlotSquare, ColWoodDark);
                _passiveFrames[i] = frame;

                Button btn = btnGo.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => OnSkillClicked(id, rt));

                GameObject maskGo = new GameObject("IconClip", typeof(RectTransform));
                maskGo.transform.SetParent(btnGo.transform, false);
                Stretch((RectTransform)maskGo.transform, 7f, 7f, -7f, -7f);
                maskGo.AddComponent<RectMask2D>();

                GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(maskGo.transform, false);
                Stretch((RectTransform)iconGo.transform, -7f, -7f, 7f, 7f);
                Image iconImg = iconGo.AddComponent<Image>();
                Sprite tsp = _theme != null ? _theme.GetSkillIcon(id) : null;
                iconImg.sprite = tsp;
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
                iconImg.enabled = tsp != null;
                iconImg.raycastTarget = false;
                _passiveIcons[i] = iconImg;

                // Subtle warm dark-bronze inner vignette softens red edges so all 6 talents feel unified!
                GameObject vigGo = new GameObject("InnerVignette", typeof(RectTransform));
                vigGo.transform.SetParent(maskGo.transform, false);
                Stretch((RectTransform)vigGo.transform, 0f, 0f, 0f, 0f);
                Image vigImg = vigGo.AddComponent<Image>();
                vigImg.sprite = _sprInnerVignette;
                bool isCrimson = (id == "talent_strength" || id == "talent_precision" || id == "talent_fortitude");
                vigImg.color = isCrimson ? new Color(0.18f, 0.12f, 0.08f, 0.62f) : new Color(0.16f, 0.11f, 0.07f, 0.34f);
                vigImg.raycastTarget = false;

                _passiveEqBadges[i] = CreateCornerTag(btnGo.transform, out _passiveEqBadgeTexts[i], ColGold);
                _passivePips[i] = CreateRankPips(parent, new Vector2(x + 2f, y - 84f));
                PlaceTopLeft(CreateText(parent, $"PasNm_{i}", 12, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, PassiveTalentsMeta[i].name).rectTransform, x - 18f, y - 100f, 116f, 18f);
            }

            PlaceTopLeft(CreateText(parent, "EqPasHdr", 13, FontStyle.Bold, TextAnchor.MiddleCenter, ColMuted, "Ô THIÊN PHÚ").rectTransform, 876f, -220f, 248f, 22f);
            for (int i = 0; i < 3; i++)
            {
                Image slot = CreateChildImage(parent, $"EqPas_{i}", new Vector2(876f + i * 86f, -252f), new Vector2(76f, 76f), _sprSlotSquare, false);
                slot.type = Image.Type.Sliced;

                GameObject maskGo = new GameObject("IconClip", typeof(RectTransform));
                maskGo.transform.SetParent(slot.transform, false);
                Stretch((RectTransform)maskGo.transform, 7f, 7f, -7f, -7f);
                maskGo.AddComponent<RectMask2D>();

                GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(maskGo.transform, false);
                Stretch((RectTransform)iconGo.transform, -6f, -6f, 6f, 6f);
                Image iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
                iconImg.enabled = false;
                iconImg.raycastTarget = false;
                _skEqPassiveIcons[i] = iconImg;

                PlaceTopLeft(CreateText(parent, $"EqPasLbl_{i}", 13, FontStyle.Bold, TextAnchor.MiddleCenter, ColGold, $"Ô {i + 1}").rectTransform, 876f + i * 86f, -334f, 76f, 22f);
            }

            // Bottom Description Bar
            GameObject desc = new GameObject("Skill_DescParchment", typeof(RectTransform));
            desc.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)desc.transform, 314f, -468f, 832f, 112f);
            ApplySliced(desc.AddComponent<Image>(), _sprCreamParchment, Color.white);
            Image iconFrame = CreateChildImage(desc.transform, "IconFrame", new Vector2(18f, -20f), new Vector2(72f, 72f), _sprSlotSquare, false);
            iconFrame.type = Image.Type.Sliced;
            GameObject descMask = new GameObject("IconClip", typeof(RectTransform));
            descMask.transform.SetParent(iconFrame.transform, false);
            Stretch((RectTransform)descMask.transform, 6f, 6f, -6f, -6f);
            descMask.AddComponent<RectMask2D>();
            GameObject descIconGo = new GameObject("Icon", typeof(RectTransform));
            descIconGo.transform.SetParent(descMask.transform, false);
            Stretch((RectTransform)descIconGo.transform, 0f, 0f, 0f, 0f);
            _skDescIcon = descIconGo.AddComponent<Image>();
            _skDescIcon.preserveAspect = true;
            _skDescIcon.color = Color.white;
            _skDescIcon.enabled = false;
            _skDescIcon.raycastTarget = false;

            _skDescTitle = CreateText(desc.transform, "Title", 19, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "", useOutline: false);
            PlaceTopLeft(_skDescTitle.rectTransform, 106f, -10f, 706f, 26f);
            _skDescBody = CreateText(desc.transform, "Body", 14, FontStyle.Bold, TextAnchor.UpperLeft, ColInk, "", useOutline: false);
            _skDescBody.lineSpacing = 1.18f;
            PlaceTopLeft(_skDescBody.rectTransform, 106f, -38f, 706f, 66f);

            // Conditional Action Popup (256px wide so "Ô Q / Ô R / Ô C" & "Gỡ Q" fit cleanly!)
            _actionPopupBackdrop = new GameObject("SkillPopup_Backdrop", typeof(RectTransform));
            _actionPopupBackdrop.transform.SetParent(parent, false);
            Stretch((RectTransform)_actionPopupBackdrop.transform, 0f, 0f, 0f, 0f);
            _actionPopupBackdrop.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.14f);
            _actionPopupBackdrop.AddComponent<Button>().onClick.AddListener(() => { PlayUi(UiSfxId.Click); CloseActionPopup(); });

            GameObject pop = new GameObject("SkillAction_Popup", typeof(RectTransform));
            pop.transform.SetParent(_actionPopupBackdrop.transform, false);
            _actionPopupRt = (RectTransform)pop.transform;
            _actionPopupRt.anchorMin = new Vector2(0.5f, 0.5f);
            _actionPopupRt.anchorMax = new Vector2(0.5f, 0.5f);
            _actionPopupRt.sizeDelta = new Vector2(276f, 168f);
            ApplySliced(pop.AddComponent<Image>(), _sprPopupFrame, ColWoodDark);
            Shadow popShadow = pop.AddComponent<Shadow>();
            popShadow.effectColor = new Color(0.03f, 0.02f, 0.01f, 0.65f);
            popShadow.effectDistance = new Vector2(6f, -7f);

            VerticalLayoutGroup vlg = pop.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 7f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            pop.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _popupBtnUpgrade = CreatePopupButton(pop.transform, "Nâng Cấp", new Color(0.24f, 0.46f, 0.28f, 1f), OnPopupUpgrade, out _popupUpgradeTxt, out _popupBtnUpgradeBg);
            _popupBtnRefund = CreatePopupButton(pop.transform, "Hoàn Tác (-1) · 15g", new Color(0.54f, 0.24f, 0.17f, 1f), OnPopupRefund, out _popupRefundTxt, out _popupBtnRefundBg);
            _popupBtnEquip = CreatePopupButton(pop.transform, "Trang Bị", new Color(0.48f, 0.35f, 0.16f, 1f), OnPopupEquipToggle, out _popupEquipTxt, out _);

            _slotPickerRow = new GameObject("SlotPickerRow", typeof(RectTransform));
            _slotPickerRow.transform.SetParent(pop.transform, false);
            _slotPickerRow.AddComponent<LayoutElement>().preferredHeight = 36f;
            HorizontalLayoutGroup hlg = _slotPickerRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childForceExpandWidth = true;
            for (int i = 0; i < 3; i++)
            {
                int slotIdx = i;
                CreatePopupButton(_slotPickerRow.transform, $"Ô {ActiveSkillKeys[i]}", new Color(0.32f, 0.25f, 0.18f, 1f), () => OnPickEquipSlot(slotIdx), out _slotPickerLabels[i], out _, 34f);
            }
            _actionPopupBackdrop.SetActive(false);
        }

        private void BuildInventoryTab(Transform parent)
        {
            // 5 crisp well-spaced categories inset cleanly away from wooden scroll ornaments
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                float y = -28f - i * 82f;
                GameObject fg = new GameObject($"Filter_{i}", typeof(RectTransform));
                fg.transform.SetParent(parent, false);
                PlaceTopLeft((RectTransform)fg.transform, 16f, y, 54f, 54f);
                Image fi = fg.AddComponent<Image>();
                fi.raycastTarget = true;
                ApplySliced(fi, _sprSlotSquare, Color.white);
                Button fBtn = fg.AddComponent<Button>();
                fBtn.onClick.RemoveAllListeners();
                fBtn.onClick.AddListener(() =>
                {
                    PlayUi(UiSfxId.Click);
                    _invFilterIdx = idx;
                    _invSubEquipSlot = EquipSlot.None;
                    _pendingAccessorySlotIndex = -1;
                    _selectedInvItemId = string.Empty;
                    RefreshInventoryTab();
                });
                CreateChildImage(fg.transform, "Icon", new Vector2(8f, -8f), new Vector2(38f, 38f), GetFiveTabFilterIcon(i), true).raycastTarget = false;
                _invFilterFrames[i] = fi;
                PlaceTopLeft(CreateText(parent, $"FL_{i}", 15, FontStyle.Bold, TextAnchor.MiddleLeft, ColCream, InvFilterNames[i]).rectTransform, 80f, y - 10f, 120f, 34f);
            }

            // Sort tabs pulled flush against top rim of dark grid recess + right-aligned Gold coin header pill
            string[] sorts = { "Mới", "Tốt nhất", "ABC" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                GameObject sg = new GameObject($"Sort_{i}", typeof(RectTransform));
                sg.transform.SetParent(parent, false);
                PlaceTopLeft((RectTransform)sg.transform, 210f + i * 150f, -16f, 142f, 44f);
                Image si = sg.AddComponent<Image>();
                si.raycastTarget = true;
                ApplySliced(si, _sprTabMatteNormal, ColWoodDark);
                Button sBtn = sg.AddComponent<Button>();
                sBtn.onClick.RemoveAllListeners();
                sBtn.onClick.AddListener(() => { PlayUi(UiSfxId.Click); _invSortIdx = idx; RefreshInventoryTab(); });
                Stretch(CreateText(sg.transform, "Txt", 16, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, sorts[i]).rectTransform, 4f, 2f, -4f, -2f);
                _invSortImgs[i] = si;
            }

            GameObject goldPill = new GameObject("Inv_GoldPill", typeof(RectTransform));
            goldPill.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)goldPill.transform, 916f, -14f, 226f, 40f);
            Image gpBg = goldPill.AddComponent<Image>();
            ApplySliced(gpBg, _sprWalnutPanel, ColCocoa);
            gpBg.raycastTarget = false;
            _invGoldCoinImg = CreateChildImage(goldPill.transform, "Coin", new Vector2(14f, -8f), new Vector2(24f, 24f), null, true);
            _invGoldCoinImg.raycastTarget = false;
            _invGoldText = CreateText(goldPill.transform, "GoldTxt", 17, FontStyle.Bold, TextAnchor.MiddleRight, ColGold, "0 Vàng");
            PlaceTopLeft(_invGoldText.rectTransform, 44f, -4f, 168f, 32f);

            // Hidden EquipSlot sub-filter chip (shown ONLY when jumping from Bộ Giáp / PK 1 / PK 2!)
            _invSubChipRoot = new GameObject("Inv_SubFilterChip", typeof(RectTransform));
            _invSubChipRoot.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)_invSubChipRoot.transform, 210f, -62f, 320f, 32f);
            Image scBg = _invSubChipRoot.AddComponent<Image>();
            ApplySliced(scBg, _sprSlotSquareActive, ColWoodDark);
            scBg.raycastTarget = false;
            _invSubChipText = CreateText(_invSubChipRoot.transform, "Lbl", 14, FontStyle.Bold, TextAnchor.MiddleLeft, ColGold, "Đang lọc: Bộ Giáp");
            PlaceTopLeft(_invSubChipText.rectTransform, 14f, -2f, 260f, 28f);

            GameObject clearChip = new GameObject("Btn_ClearSubFilter", typeof(RectTransform));
            clearChip.transform.SetParent(_invSubChipRoot.transform, false);
            PlaceTopLeft((RectTransform)clearChip.transform, 282f, -3f, 28f, 26f);
            Image ccBg = clearChip.AddComponent<Image>();
            ccBg.color = new Color(0.54f, 0.22f, 0.16f, 0.94f);
            ccBg.raycastTarget = true;
            Button ccBtn = clearChip.AddComponent<Button>();
            ccBtn.onClick.RemoveAllListeners();
            ccBtn.onClick.AddListener(() =>
            {
                PlayUi(UiSfxId.Click);
                _invSubEquipSlot = EquipSlot.None;
                _pendingAccessorySlotIndex = -1;
                RefreshInventoryTab();
            });
            Stretch(CreateText(clearChip.transform, "X", 15, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, "×").rectTransform, 0f, 0f, 0f, 0f);
            _invSubChipRoot.SetActive(false);

            GameObject scrollGo = new GameObject("Inv_ScrollView", typeof(RectTransform));
            scrollGo.transform.SetParent(parent, false);
            _invScrollRt = (RectTransform)scrollGo.transform;
            PlaceTopLeft(_invScrollRt, 210f, -58f, 932f, 396f);
            Image scrBg = scrollGo.AddComponent<Image>();
            ApplySliced(scrBg, _sprWalnutPanel, ColCocoa);
            scrBg.raycastTarget = true;
            ScrollRect sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;

            GameObject viewport = new GameObject("Viewport", typeof(RectTransform));
            viewport.transform.SetParent(scrollGo.transform, false);
            Stretch((RectTransform)viewport.transform, 10f, 10f, -10f, -10f);
            viewport.AddComponent<RectMask2D>();
            sr.viewport = (RectTransform)viewport.transform;

            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            _invGridContent = (RectTransform)content.transform;
            _invGridContent.anchorMin = new Vector2(0f, 1f);
            _invGridContent.anchorMax = new Vector2(1f, 1f);
            _invGridContent.pivot = new Vector2(0.5f, 1f);
            _invGridContent.anchoredPosition = Vector2.zero;
            _invGridContent.sizeDelta = new Vector2(0f, 340f);
            GridLayoutGroup glg = content.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(88f, 88f);
            glg.spacing = new Vector2(12f, 12f);
            glg.padding = new RectOffset(10, 10, 12, 12);
            sr.content = _invGridContent;

            // Calm centered empty-state pill inside grid recess when filtered item count == 0
            _invEmptyNotice = new GameObject("Inv_EmptyNotice", typeof(RectTransform));
            _invEmptyNotice.transform.SetParent(scrollGo.transform, false);
            RectTransform enRt = (RectTransform)_invEmptyNotice.transform;
            enRt.anchorMin = new Vector2(0.5f, 0.5f);
            enRt.anchorMax = new Vector2(0.5f, 0.5f);
            enRt.sizeDelta = new Vector2(460f, 52f);
            Image enBg = _invEmptyNotice.AddComponent<Image>();
            ApplySliced(enBg, _sprWalnutPanel, ColCocoa);
            enBg.color = new Color(0.95f, 0.92f, 0.88f, 0.94f);
            enBg.raycastTarget = false;
            Text enTxt = CreateText(_invEmptyNotice.transform, "Txt", 16, FontStyle.Bold, TextAnchor.MiddleCenter, ColMuted, "Chưa có vật phẩm nào trong mục này.");
            Stretch(enTxt.rectTransform, 14f, 4f, -14f, -4f);

            GameObject desc = new GameObject("Inv_Desc", typeof(RectTransform));
            desc.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)desc.transform, 210f, -468f, 932f, 112f);
            Image dBg = desc.AddComponent<Image>();
            ApplySliced(dBg, _sprCreamParchment, Color.white);
            dBg.raycastTarget = false;

            Image invFrame = CreateChildImage(desc.transform, "Frame", new Vector2(18f, -20f), new Vector2(72f, 72f), _sprSlotSquare, false);
            invFrame.type = Image.Type.Sliced;
            invFrame.raycastTarget = false;
            _invDescIcon = CreateChildImage(invFrame.transform, "Icon", new Vector2(10f, -10f), new Vector2(52f, 52f), null, true);
            _invDescIcon.raycastTarget = false;

            _invDescTitle = CreateText(desc.transform, "Title", 18, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "", useOutline: false);
            PlaceTopLeft(_invDescTitle.rectTransform, 104f, -10f, 560f, 26f);
            _invDescMeta = CreateText(desc.transform, "Meta", 13, FontStyle.Bold, TextAnchor.MiddleLeft, ColInkValue, "", useOutline: false);
            PlaceTopLeft(_invDescMeta.rectTransform, 104f, -34f, 560f, 20f);
            _invDescBody = CreateText(desc.transform, "Body", 14, FontStyle.Normal, TextAnchor.UpperLeft, ColInk, "", useOutline: false);
            _invDescBody.lineSpacing = 1.18f;
            PlaceTopLeft(_invDescBody.rectTransform, 104f, -56f, 560f, 48f);

            // Contextual right-side action buttons on detail card
            _invPrimaryActionBtn = CreateInvActionButton(desc.transform, "Btn_Primary", new Vector2(680f, -16f), new Vector2(232f, 36f), out _invPrimaryActionBg, out _invPrimaryActionTxt);
            _invSecondaryActionBtn = CreateInvActionButton(desc.transform, "Btn_Secondary", new Vector2(680f, -60f), new Vector2(232f, 36f), out _invSecondaryActionBg, out _invSecondaryActionTxt);
        }

        private Button CreateInvActionButton(Transform parent, string name, Vector2 pos, Vector2 size, out Image bgImg, out Text lblTxt)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)go.transform, pos.x, pos.y, size.x, size.y);
            bgImg = go.AddComponent<Image>();
            ApplySliced(bgImg, _sprButtonBase, new Color(0.20f, 0.44f, 0.24f, 1f));
            bgImg.color = new Color(0.20f, 0.44f, 0.24f, 1f);
            bgImg.raycastTarget = true;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            lblTxt = CreateText(go.transform, "Lbl", 15, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, "");
            Stretch(lblTxt.rectTransform, 6f, 2f, -6f, -2f);
            go.SetActive(false);
            return btn;
        }

        private void BuildQuestsTab(Transform parent)
        {
            _questListRoot = new GameObject("Quests_ListView", typeof(RectTransform));
            _questListRoot.transform.SetParent(parent, false);
            Stretch((RectTransform)_questListRoot.transform, 0f, 0f, 0f, 0f);

            PlaceTopLeft(CreateText(_questListRoot.transform, "Hdr", 24, FontStyle.Bold, TextAnchor.MiddleCenter, ColGold, "NHẬT KÝ NHIỆM VỤ").rectTransform, 20f, -8f, 1116f, 38f);

            GameObject scroll = new GameObject("Quest_Scroll", typeof(RectTransform));
            scroll.transform.SetParent(_questListRoot.transform, false);
            PlaceTopLeft((RectTransform)scroll.transform, 24f, -56f, 1108f, 386f);
            ApplySliced(scroll.AddComponent<Image>(), _sprWalnutPanel, ColCocoa);
            ScrollRect sr = scroll.AddComponent<ScrollRect>();
            sr.horizontal = false;

            GameObject vp = new GameObject("Viewport", typeof(RectTransform));
            vp.transform.SetParent(scroll.transform, false);
            Stretch((RectTransform)vp.transform, 14f, 14f, -14f, -14f);
            vp.AddComponent<RectMask2D>();
            sr.viewport = (RectTransform)vp.transform;

            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(vp.transform, false);
            RectTransform crt = (RectTransform)content.transform;
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = Vector2.zero;
            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = crt;
            _questScrollContent = crt;

            _questEmptyNotice = CreateText(_questListRoot.transform, "EmptyNotice", 19, FontStyle.Bold, TextAnchor.MiddleCenter, ColMuted,
                "Chưa có nhiệm vụ nào. Hãy trò chuyện với dân làng hoặc khám phá để nhận nhiệm vụ.");
            PlaceTopLeft(_questEmptyNotice.rectTransform, 80f, -180f, 996f, 120f);

            GameObject sum = new GameObject("Quest_SummaryBar", typeof(RectTransform));
            sum.transform.SetParent(_questListRoot.transform, false);
            PlaceTopLeft((RectTransform)sum.transform, 24f, -456f, 1108f, 108f);
            Image sumBg = sum.AddComponent<Image>();
            ApplySliced(sumBg, _sprCreamParchment, Color.white);
            sumBg.raycastTarget = false;
            Image sf = CreateChildImage(sum.transform, "Frame", new Vector2(18f, -18f), new Vector2(72f, 72f), _sprSlotSquare, false);
            sf.type = Image.Type.Sliced;
            sf.raycastTarget = false;
            _questSummaryIconFrame = sf.gameObject;
            _questSummaryIcon = CreateChildImage(sf.transform, "Icon", new Vector2(7f, -7f), new Vector2(58f, 58f), null, true);
            _questSummaryIcon.raycastTarget = false;
            _questSummaryTitle = CreateText(sum.transform, "Title", 19, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "Nhật Ký Nhiệm Vụ", useOutline: false);
            _questSummaryTitleRt = _questSummaryTitle.rectTransform;
            PlaceTopLeft(_questSummaryTitleRt, 108f, -14f, 700f, 30f);
            _questSummaryBody = CreateText(sum.transform, "Body", 14, FontStyle.Bold, TextAnchor.UpperLeft, ColInk, "", useOutline: false);
            _questSummaryBody.lineSpacing = 1.18f;
            _questSummaryBodyRt = _questSummaryBody.rectTransform;
            PlaceTopLeft(_questSummaryBodyRt, 108f, -46f, 700f, 52f);

            _questSummaryPinBtn = CreateInvActionButton(sum.transform, "Btn_QuestPin", new Vector2(842f, -16f), new Vector2(246f, 36f), out _questSummaryPinBg, out _questSummaryPinTxt);
            _questSummaryDetailBtn = CreateInvActionButton(sum.transform, "Btn_QuestDetail", new Vector2(842f, -58f), new Vector2(246f, 34f), out Image qdBg, out Text qdTxt);
            qdBg.color = new Color(0.32f, 0.24f, 0.16f, 1f);
            qdTxt.text = "Xem chi tiết";

            Text footerHint = CreateText(_questListRoot.transform, "QuestFooterHint", 13, FontStyle.Normal, TextAnchor.MiddleCenter, ColMuted,
                "[ESC] Đóng Menu · [A] / [D] Đổi Tab · [Click] Chọn · [F / Double-Click] Theo dõi");
            PlaceTopLeft(footerHint.rectTransform, 24f, -568f, 1108f, 20f);

            _questDetailRoot = new GameObject("Quests_DetailView", typeof(RectTransform));
            _questDetailRoot.transform.SetParent(parent, false);
            Stretch((RectTransform)_questDetailRoot.transform, 16f, 16f, -16f, -16f);
            Image qdrBg = _questDetailRoot.AddComponent<Image>();
            ApplySliced(qdrBg, _sprCreamParchment, Color.white);
            qdrBg.raycastTarget = false;

            GameObject backGo = new GameObject("Btn_Back", typeof(RectTransform));
            backGo.transform.SetParent(_questDetailRoot.transform, false);
            PlaceTopLeft((RectTransform)backGo.transform, 24f, -20f, 50f, 50f);
            Image bImg = backGo.AddComponent<Image>();
            bImg.sprite = SpriteOrNull(_theme != null ? _theme.ui_sys_arrow_left : null) ?? _whiteFallback;
            bImg.raycastTarget = true;
            Button bBtn = backGo.AddComponent<Button>();
            bBtn.onClick.RemoveAllListeners();
            bBtn.onClick.AddListener(() => { PlayUi(UiSfxId.Click); _questDetailRoot.SetActive(false); _questListRoot.SetActive(true); RefreshQuestsTab(); });

            _questDetailTitle = CreateText(_questDetailRoot.transform, "Title", 25, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "", useOutline: false);
            PlaceTopLeft(_questDetailTitle.rectTransform, 92f, -24f, 710f, 42f);

            _questDetailPinBtn = CreateInvActionButton(_questDetailRoot.transform, "Btn_DetailPin", new Vector2(828f, -24f), new Vector2(256f, 42f), out _questDetailPinBg, out _questDetailPinTxt);

            PlaceTopLeft(CreateText(_questDetailRoot.transform, "TypeLbl", 18, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "Loại:", useOutline: false).rectTransform, 32f, -94f, 60f, 34f);

            GameObject typePill = new GameObject("TypeBadgePill", typeof(RectTransform));
            typePill.transform.SetParent(_questDetailRoot.transform, false);
            PlaceTopLeft((RectTransform)typePill.transform, 94f, -94f, 412f, 34f);
            Image tpBg = typePill.AddComponent<Image>();
            tpBg.sprite = _whiteFallback;
            tpBg.color = new Color(0.184f, 0.129f, 0.086f, 0.94f); // warm walnut pill so #8CC9C0 / #F2CA6B pop crisply!
            tpBg.raycastTarget = false;
            Outline tpOl = typePill.AddComponent<Outline>();
            tpOl.effectColor = new Color(0.62f, 0.46f, 0.24f, 0.62f);
            tpOl.effectDistance = new Vector2(1.2f, -1.2f);

            _questDetailType = CreateText(typePill.transform, "TypeVal", 17, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.549f, 0.788f, 0.753f, 1f), "", useOutline: false);
            Stretch(_questDetailType.rectTransform, 12f, 0f, -12f, 0f);

            Image rewIcon = CreateChildImage(_questDetailRoot.transform, "RewIcon", new Vector2(540f, -88f), new Vector2(44f, 44f), _theme?.ui_quest_icon_reward, true);
            rewIcon.raycastTarget = false;
            _questDetailReward = CreateText(_questDetailRoot.transform, "RewVal", 17, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "", useOutline: false);
            PlaceTopLeft(_questDetailReward.rectTransform, 594f, -94f, 490f, 34f);

            PlaceTopLeft(CreateText(_questDetailRoot.transform, "ObjHdr", 20, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "MỤC TIÊU", useOutline: false).rectTransform, 32f, -158f, 300f, 32f);
            GameObject objList = new GameObject("Objectives", typeof(RectTransform));
            objList.transform.SetParent(_questDetailRoot.transform, false);
            PlaceTopLeft((RectTransform)objList.transform, 32f, -198f, 1020f, 320f);
            VerticalLayoutGroup ovlg = objList.AddComponent<VerticalLayoutGroup>();
            ovlg.spacing = 8f;
            ovlg.childControlWidth = true;
            ovlg.childControlHeight = false;
            ovlg.childForceExpandWidth = true;
            ovlg.childForceExpandHeight = false;
            _questObjectivesContent = objList.transform;
            _questDetailRoot.SetActive(false);
        }

        private void BuildWorldMapTab(Transform parent)
        {
            // Widened left progress card (266px) so chapter title, single-line counts & legend never wrap awkwardly!
            GameObject tracker = new GameObject("Map_Tracker", typeof(RectTransform));
            tracker.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)tracker.transform, 10f, -10f, 266f, 442f);
            ApplySliced(tracker.AddComponent<Image>(), _sprCreamParchment, Color.white);

            // Chapter 1 / Chapter 2 Switcher Pill Bar at top of Map_Tracker
            GameObject ch1BtnGo = new GameObject("Btn_MapChapter1", typeof(RectTransform));
            ch1BtnGo.transform.SetParent(tracker.transform, false);
            PlaceTopLeft((RectTransform)ch1BtnGo.transform, 16f, -12f, 113f, 30f);
            _mapBtnCh1Bg = ch1BtnGo.AddComponent<Image>();
            ApplySliced(_mapBtnCh1Bg, _sprButtonBase, new Color(0.32f, 0.21f, 0.12f, 1f));
            Button ch1Btn = ch1BtnGo.AddComponent<Button>();
            ch1Btn.onClick.AddListener(() => { PlayUi(UiSfxId.Tab_Switch); _selectedMapChapterIdx = 0; _selectedPinIdx = 0; RefreshWorldMapTab(); });
            _mapBtnCh1Txt = CreateText(ch1BtnGo.transform, "Txt", 13, FontStyle.Bold, TextAnchor.MiddleCenter, ColGold, "CHƯƠNG 1");
            Stretch(_mapBtnCh1Txt.rectTransform, 4f, 2f, -4f, -2f);

            GameObject ch2BtnGo = new GameObject("Btn_MapChapter2", typeof(RectTransform));
            ch2BtnGo.transform.SetParent(tracker.transform, false);
            PlaceTopLeft((RectTransform)ch2BtnGo.transform, 137f, -12f, 113f, 30f);
            _mapBtnCh2Bg = ch2BtnGo.AddComponent<Image>();
            ApplySliced(_mapBtnCh2Bg, _sprButtonBase, new Color(0.24f, 0.17f, 0.11f, 0.45f));
            Button ch2Btn = ch2BtnGo.AddComponent<Button>();
            ch2Btn.onClick.AddListener(() => { PlayUi(UiSfxId.Tab_Switch); _selectedMapChapterIdx = 1; _selectedPinIdx = 0; RefreshWorldMapTab(); });
            _mapBtnCh2Txt = CreateText(ch2BtnGo.transform, "Txt", 13, FontStyle.Bold, TextAnchor.MiddleCenter, ColInkMuted, "CHƯƠNG 2");
            Stretch(_mapBtnCh2Txt.rectTransform, 4f, 2f, -4f, -2f);

            _mapChapterSubTxt = CreateText(tracker.transform, "ChapterSub", 12, FontStyle.Bold, TextAnchor.MiddleLeft, ColInkMuted, "CHƯƠNG 1", useOutline: false);
            PlaceTopLeft(_mapChapterSubTxt.rectTransform, 20f, -48f, 226f, 16f);

            _mapChapterTitleTxt = CreateText(tracker.transform, "ChapterTitle", 18, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "Thung Lũng Mộc Khê", useOutline: false);
            _mapChapterTitleTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            PlaceTopLeft(_mapChapterTitleTxt.rectTransform, 20f, -66f, 226f, 26f);

            GameObject div1 = new GameObject("Divider_Top", typeof(RectTransform));
            div1.transform.SetParent(tracker.transform, false);
            PlaceTopLeft((RectTransform)div1.transform, 20f, -96f, 226f, 2f);
            div1.AddComponent<Image>().color = new Color(0.45f, 0.32f, 0.20f, 0.45f);

            // Crisp single-line label/value rows matching NHÂN VẬT stat rhythm
            BuildStatGridCell(tracker.transform, 18f, -106f, 230f, 36f, "Lửa Trại", true, out _mapValCampfires);
            BuildStatGridCell(tracker.transform, 18f, -148f, 230f, 36f, "Boss Đã Hạ", false, out _mapValBosses);

            GameObject locBox = new GameObject("CurrentLoc_Row", typeof(RectTransform));
            locBox.transform.SetParent(tracker.transform, false);
            PlaceTopLeft((RectTransform)locBox.transform, 18f, -192f, 230f, 52f);
            locBox.AddComponent<Image>().color = new Color(0.22f, 0.14f, 0.08f, 0.06f);
            PlaceTopLeft(CreateText(locBox.transform, "Lbl", 12, FontStyle.Bold, TextAnchor.MiddleLeft, ColInkMuted, "VỊ TRÍ HIỆN TẠI", useOutline: false).rectTransform, 10f, -4f, 210f, 18f);
            _mapValLocation = CreateText(locBox.transform, "Val", 15, FontStyle.Bold, TextAnchor.MiddleLeft, ColInkValue, "Làng Mộc Khê", useOutline: false);
            _mapValLocation.horizontalOverflow = HorizontalWrapMode.Overflow;
            PlaceTopLeft(_mapValLocation.rectTransform, 10f, -23f, 210f, 24f);

            GameObject div2 = new GameObject("Divider_Legend", typeof(RectTransform));
            div2.transform.SetParent(tracker.transform, false);
            PlaceTopLeft((RectTransform)div2.transform, 20f, -254f, 226f, 2f);
            div2.AddComponent<Image>().color = new Color(0.45f, 0.32f, 0.20f, 0.45f);

            PlaceTopLeft(CreateText(tracker.transform, "LegendHdr", 12, FontStyle.Bold, TextAnchor.MiddleLeft, ColInkMuted, "CHÚ THÍCH BẢN ĐỒ", useOutline: false).rectTransform, 20f, -264f, 226f, 20f);
            BuildMapLegendRow(tracker.transform, _sprMapPinLit, "Lửa sáng (Đã mở)", -296f);
            BuildMapLegendRow(tracker.transform, _sprMapPinLocked, "Lửa tắt (Chưa mở)", -332f);
            BuildMapLegendRow(tracker.transform, SpriteOrNull(_theme?.ui_minimap_pin_boss) ?? _whiteFallback, "Boss Hộ Vệ", -368f);

            GameObject mapFrame = new GameObject("WorldMap_Frame", typeof(RectTransform));
            mapFrame.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)mapFrame.transform, 290f, -10f, 856f, 442f);
            ApplySliced(mapFrame.AddComponent<Image>(), _sprWalnutPanel, ColCocoa);

            GameObject mapImgGo = new GameObject("WorldMap_Art", typeof(RectTransform));
            mapImgGo.transform.SetParent(mapFrame.transform, false);
            Stretch((RectTransform)mapImgGo.transform, 10f, 10f, -10f, -10f);
            _mapArtImg = mapImgGo.AddComponent<Image>();
            _mapArtImg.sprite = _theme?.world_map_ch1;
            _mapArtImg.preserveAspect = true;
            _mapArtImg.color = Color.white;
            _mapImageRt = (RectTransform)mapImgGo.transform;

            _mapPinImgs.Clear();
            for (int i = 0; i < Chapter1Map.pins.Length; i++)
            {
                int idx = i;
                GameObject pGo = new GameObject($"Pin_{Chapter1Map.pins[i].sceneName}", typeof(RectTransform));
                pGo.transform.SetParent(mapImgGo.transform, false);
                RectTransform prt = (RectTransform)pGo.transform;
                prt.anchorMin = new Vector2(0.5f, 0.5f);
                prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.sizeDelta = new Vector2(44f, 44f);
                Image pi = pGo.AddComponent<Image>();
                pi.preserveAspect = true;
                Button pb = pGo.AddComponent<Button>();
                pb.transition = Selectable.Transition.None;
                pb.onClick.AddListener(() => { PlayUi(UiSfxId.Click); _selectedPinIdx = idx; RefreshWorldMapTab(); });
                _mapPinImgs.Add(pi);
            }

            GameObject playerArrow = new GameObject("Player_Arrow", typeof(RectTransform));
            playerArrow.transform.SetParent(mapImgGo.transform, false);
            RectTransform paRt = (RectTransform)playerArrow.transform;
            paRt.anchorMin = new Vector2(0.5f, 0.5f);
            paRt.anchorMax = new Vector2(0.5f, 0.5f);
            paRt.sizeDelta = new Vector2(36f, 36f);
            _mapPlayerPin = playerArrow.AddComponent<Image>();
            _mapPlayerPin.sprite = _theme?.ui_minimap_pin_player;
            _mapPlayerPin.preserveAspect = true;
            _mapPlayerPin.raycastTarget = false;

            // Compact 2x3 Map 1A Village Landmarks Strip pinned inside bottom margin (zero overlap on world map art!)
            _map1ALandmarkStrip = new GameObject("Map1A_LandmarkStrip", typeof(RectTransform));
            _map1ALandmarkStrip.transform.SetParent(mapFrame.transform, false);
            RectTransform lrt = (RectTransform)_map1ALandmarkStrip.transform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(1f, 0f);
            lrt.pivot = new Vector2(0.5f, 0f);
            lrt.offsetMin = new Vector2(14f, 12f);
            lrt.offsetMax = new Vector2(-14f, 80f);
            Image lBg = _map1ALandmarkStrip.AddComponent<Image>();
            lBg.color = new Color(0.14f, 0.09f, 0.06f, 0.90f);
            lBg.raycastTarget = false;
            Outline lOl = _map1ALandmarkStrip.AddComponent<Outline>();
            lOl.effectColor = new Color(0.82f, 0.65f, 0.34f, 0.72f);
            lOl.effectDistance = new Vector2(1.2f, -1.2f);

            Text lHdr = CreateText(_map1ALandmarkStrip.transform, "Hdr", 11, FontStyle.Bold, TextAnchor.MiddleLeft, ColGold, "ĐỊA ĐIỂM LÀNG MỘC KHÊ");
            PlaceTopLeft(lHdr.rectTransform, 14f, -4f, 360f, 18f);

            (string label, Color col)[] villageMarks =
            {
                ("Nhà Elen (Tây-Bắc) & Quán Trọ (ĐB)", new Color(0.95f, 0.79f, 0.42f, 1f)),
                ("Lò Rèn Bram (Đông-Bắc)",       new Color(0.96f, 0.56f, 0.24f, 1f)),
                ("Dược Sư Lyra (Tây)",           new Color(0.48f, 0.88f, 0.62f, 1f)),
                ("Khu Chợ Mộc Khê (Đông)",       new Color(0.92f, 0.74f, 0.38f, 1f)),
                ("Lối sang Rừng Kiếm (Đông)",    new Color(0.54f, 0.92f, 0.88f, 1f)),
                ("Cổng Đền phía Bắc (Bắc)",      new Color(0.76f, 0.56f, 0.96f, 1f))
            };
            for (int m = 0; m < villageMarks.Length; m++)
            {
                int colIdx = m % 3;
                int rowIdx = m / 3;
                float mx = 14f + colIdx * 268f;
                float my = -24f - rowIdx * 21f;

                GameObject dot = new GameObject($"Dot_{m}", typeof(RectTransform));
                dot.transform.SetParent(_map1ALandmarkStrip.transform, false);
                RectTransform drt = (RectTransform)dot.transform;
                PlaceTopLeft(drt, mx, my + 5f, 8f, 8f);
                drt.pivot = new Vector2(0.5f, 0.5f);
                drt.anchoredPosition = new Vector2(mx + 4f, my - 9f);
                drt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Image dImg = dot.AddComponent<Image>();
                dImg.color = villageMarks[m].col;
                dImg.raycastTarget = false;

                Text mt = CreateText(_map1ALandmarkStrip.transform, $"Mark_{m}", 12, FontStyle.Bold, TextAnchor.MiddleLeft, ColCream, villageMarks[m].label);
                mt.horizontalOverflow = HorizontalWrapMode.Overflow;
                PlaceTopLeft(mt.rectTransform, mx + 15f, my, 250f, 18f);
            }
            _map1ALandmarkStrip.SetActive(false);

            // Compact Chapter 2 Landmarks Strip (highlights Wandering Merchant & Chapter 2 key zones cleanly!)
            _mapCh2LandmarkStrip = new GameObject("MapCh2_LandmarkStrip", typeof(RectTransform));
            _mapCh2LandmarkStrip.transform.SetParent(mapFrame.transform, false);
            RectTransform l2rt = (RectTransform)_mapCh2LandmarkStrip.transform;
            l2rt.anchorMin = new Vector2(0f, 0f);
            l2rt.anchorMax = new Vector2(1f, 0f);
            l2rt.pivot = new Vector2(0.5f, 0f);
            l2rt.offsetMin = new Vector2(14f, 10f);
            l2rt.offsetMax = new Vector2(-14f, 72f);
            Image l2Bg = _mapCh2LandmarkStrip.AddComponent<Image>();
            l2Bg.color = new Color(0.08f, 0.14f, 0.12f, 0.90f);
            l2Bg.raycastTarget = false;
            Outline l2Ol = _mapCh2LandmarkStrip.AddComponent<Outline>();
            l2Ol.effectColor = new Color(0.36f, 0.86f, 0.66f, 0.78f);
            l2Ol.effectDistance = new Vector2(1.2f, -1.2f);

            Text l2Hdr = CreateText(_mapCh2LandmarkStrip.transform, "Hdr", 11, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.62f, 0.98f, 0.80f, 1f), "ĐỊA ĐIỂM RỪNG THÌ THẦM (CHƯƠNG 2)");
            PlaceTopLeft(l2Hdr.rectTransform, 14f, -4f, 400f, 16f);

            (string label, Color col)[] ch2Marks =
            {
                ("Du Thương Mộc Hiên (Cạnh Lửa 2A & 2C)", new Color(0.98f, 0.82f, 0.36f, 1f)),
                ("2 Tinh Thể Nhựa Sống (Nhánh 2A)",       new Color(0.42f, 0.98f, 0.72f, 1f)),
                ("Người Gác Rừng & 3 Rễ Neo (2B)",       new Color(0.76f, 0.56f, 0.98f, 1f)),
                ("Cầu Rễ & Mạch Sương Phun (2C)",        new Color(0.46f, 0.90f, 0.96f, 1f)),
                ("Lò Rèn +3/+4 & Thuốc Giải Độc",        new Color(0.96f, 0.62f, 0.28f, 1f)),
                ("Boss Hộ Vệ Cổ Thụ (Map 2D)",           new Color(0.98f, 0.44f, 0.52f, 1f))
            };
            for (int m = 0; m < ch2Marks.Length; m++)
            {
                int colIdx = m % 3;
                int rowIdx = m / 3;
                float mx = 14f + colIdx * 268f;
                float my = -22f - rowIdx * 19f;

                GameObject dot = new GameObject($"Dot2_{m}", typeof(RectTransform));
                dot.transform.SetParent(_mapCh2LandmarkStrip.transform, false);
                RectTransform drt = (RectTransform)dot.transform;
                PlaceTopLeft(drt, mx, my + 5f, 8f, 8f);
                drt.pivot = new Vector2(0.5f, 0.5f);
                drt.anchoredPosition = new Vector2(mx + 4f, my - 9f);
                drt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Image dImg = dot.AddComponent<Image>();
                dImg.color = ch2Marks[m].col;
                dImg.raycastTarget = false;

                Text mt = CreateText(_mapCh2LandmarkStrip.transform, $"Mark2_{m}", 12, FontStyle.Bold, TextAnchor.MiddleLeft, ColCream, ch2Marks[m].label);
                mt.horizontalOverflow = HorizontalWrapMode.Overflow;
                PlaceTopLeft(mt.rectTransform, mx + 15f, my, 250f, 18f);
            }
            _mapCh2LandmarkStrip.SetActive(false);

            GameObject desc = new GameObject("Map_DescBar", typeof(RectTransform));
            desc.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)desc.transform, 10f, -468f, 1136f, 112f);
            ApplySliced(desc.AddComponent<Image>(), _sprCreamParchment, Color.white);

            Image iconFrame = CreateChildImage(desc.transform, "IconFrame", new Vector2(18f, -20f), new Vector2(72f, 72f), _sprSlotSquare, false);
            iconFrame.type = Image.Type.Sliced;
            _mapDescIcon = CreateChildImage(iconFrame.transform, "Icon", new Vector2(10f, -10f), new Vector2(52f, 52f), null, true);
            _mapDescIcon.raycastTarget = false;

            _mapDetailTitle = CreateText(desc.transform, "Title", 20, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, "", useOutline: false);
            PlaceTopLeft(_mapDetailTitle.rectTransform, 106f, -12f, 742f, 28f);
            _mapDetailBody = CreateText(desc.transform, "Body", 15, FontStyle.Bold, TextAnchor.UpperLeft, ColInk, "", useOutline: false);
            PlaceTopLeft(_mapDetailBody.rectTransform, 106f, -43f, 742f, 34f);
            _mapTeleportRuleTxt = CreateText(desc.transform, "Rule", 14, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.56f, 0.22f, 0.14f, 1f), "", useOutline: false);
            PlaceTopLeft(_mapTeleportRuleTxt.rectTransform, 106f, -79f, 742f, 24f);

            GameObject tpGo = new GameObject("Btn_Teleport", typeof(RectTransform));
            tpGo.transform.SetParent(desc.transform, false);
            PlaceTopLeft((RectTransform)tpGo.transform, 872f, -27f, 240f, 58f);
            _mapTeleportBtnBg = tpGo.AddComponent<Image>();
            ApplySliced(_mapTeleportBtnBg, _sprButtonBase, new Color(0.18f, 0.36f, 0.22f, 1f));
            _mapTeleportBtnBg.color = new Color(0.18f, 0.36f, 0.22f, 1f);
            _mapTeleportBtn = tpGo.AddComponent<Button>();
            _mapTeleportBtn.onClick.AddListener(() =>
            {
                ChapterMapData activeMap = GetActiveChapterMap();
                MapPinData pin = activeMap.pins[Mathf.Clamp(_selectedPinIdx, 0, activeMap.pins.Length - 1)];
                if (string.IsNullOrEmpty(pin.checkpointId) || !CheckpointManager.Instance.TryTeleportToCheckpoint(pin.checkpointId))
                {
                    PlayUi(UiSfxId.Error);
                }
            });
            _mapTeleportBtnTxt = CreateText(tpGo.transform, "Txt", 19, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, "Dịch Chuyển");
            Stretch(_mapTeleportBtnTxt.rectTransform, 8f, 4f, -8f, -4f);
        }

        private void BuildMapLegendRow(Transform parent, Sprite iconSp, string label, float y)
        {
            Image ic = CreateChildImage(parent, $"LegIcon_{label}", new Vector2(20f, y), new Vector2(24f, 24f), iconSp, true);
            ic.raycastTarget = false;
            Text tx = CreateText(parent, $"LegTxt_{label}", 14, FontStyle.Bold, TextAnchor.MiddleLeft, ColInk, label, useOutline: false);
            tx.horizontalOverflow = HorizontalWrapMode.Overflow;
            PlaceTopLeft(tx.rectTransform, 52f, y, 196f, 24f);
        }

        private void BuildSystemTab(Transform parent)
        {
            Sprite[] icons = { _theme?.ui_sys_icon_display, _theme?.ui_sys_icon_audio, _theme?.ui_sys_icon_controls, _theme?.ui_sys_icon_exit };
            string[] names = { "Màn Hình", "Âm Thanh", "Điều Khiển", "Thoát Game" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float y = -52f - i * 124f;
                GameObject nav = new GameObject($"SysNav_{i}", typeof(RectTransform));
                nav.transform.SetParent(parent, false);
                PlaceTopLeft((RectTransform)nav.transform, 18f, y, 82f, 82f);
                Image ni = nav.AddComponent<Image>();
                ApplySliced(ni, _sprSlotSquare, Color.white);
                nav.AddComponent<Button>().onClick.AddListener(() => { PlayUi(UiSfxId.Click); _sysSubIdx = idx; RefreshSystemTab(); });
                CreateChildImage(nav.transform, "Icon", new Vector2(11f, -11f), new Vector2(60f, 60f), icons[i], true).raycastTarget = false;
                _sysNavFrames[i] = ni;

                Text navLbl = CreateText(parent, $"SysNL_{i}", 16, FontStyle.Bold, TextAnchor.MiddleLeft, ColCream, names[i]);
                navLbl.horizontalOverflow = HorizontalWrapMode.Overflow;
                PlaceTopLeft(navLbl.rectTransform, 114f, y - 25f, 192f, 32f);
            }

            GameObject host = new GameObject("Sys_RightHost", typeof(RectTransform));
            host.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)host.transform, 318f, -18f, 820f, 548f);
            ApplySliced(host.AddComponent<Image>(), _sprWalnutPanel, ColCocoa);

            for (int i = 0; i < 4; i++)
            {
                GameObject p = new GameObject($"SysSub_{i}", typeof(RectTransform));
                p.transform.SetParent(host.transform, false);
                Stretch((RectTransform)p.transform, 0f, 0f, 0f, 0f);
                _sysSubPanels[i] = p;
            }

            // Sub 0 — Màn Hình
            BuildSysRibbon(_sysSubPanels[0].transform, "MÀN HÌNH");
            BuildSysCycleRow(_sysSubPanels[0].transform, "Toàn Màn Hình", -166f, out _fullscreenValTxt, () =>
            {
                PlayUi(UiSfxId.Slider_Tick);
                Screen.fullScreen = !Screen.fullScreen;
                PlayerPrefs.SetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0);
                PlayerPrefs.Save();
                RefreshSystemTab();
            }, () =>
            {
                PlayUi(UiSfxId.Slider_Tick);
                Screen.fullScreen = !Screen.fullScreen;
                PlayerPrefs.SetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0);
                PlayerPrefs.Save();
                RefreshSystemTab();
            });
            BuildSysCycleRow(_sysSubPanels[0].transform, "Thu Phóng", -268f, out _zoomValTxt, () =>
            {
                PlayUi(UiSfxId.Slider_Tick);
                _zoomStepIdx = (_zoomStepIdx + 2) % 3;
                PlayerPrefs.SetInt(PrefUiZoomStep, _zoomStepIdx); PlayerPrefs.Save();
                ApplyUiZoom(); RefreshSystemTab();
            }, () =>
            {
                PlayUi(UiSfxId.Slider_Tick);
                _zoomStepIdx = (_zoomStepIdx + 1) % 3;
                PlayerPrefs.SetInt(PrefUiZoomStep, _zoomStepIdx); PlayerPrefs.Save();
                ApplyUiZoom(); RefreshSystemTab();
            });

            // Sub 1 — Âm Thanh (full interactive Unity Slider + crisp procedural rounded-capsule sprites!)
            BuildSysRibbon(_sysSubPanels[1].transform, "ÂM THANH");
            BuildAudioSliderRow(_sysSubPanels[1].transform, "Âm Tổng", -156f, out _volMasterSlider, out _volMasterPct, val =>
            {
                float v = Mathf.Clamp01(val);
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.SetMasterVolume(v);
                else { PlayerPrefs.SetFloat("Audio_MasterVol", v); PlayerPrefs.Save(); }
                if (_volMasterPct != null) _volMasterPct.text = $"{Mathf.RoundToInt(v * 100f)}%";
                PlayUi(UiSfxId.Slider_Tick);
            });
            BuildAudioSliderRow(_sysSubPanels[1].transform, "Âm Lượng SFX", -258f, out _volSfxSlider, out _volSfxPct, val =>
            {
                float v = Mathf.Clamp01(val);
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.SetSfxVolume(v);
                else { PlayerPrefs.SetFloat("Audio_SfxVol", v); PlayerPrefs.Save(); }
                if (_volSfxPct != null) _volSfxPct.text = $"{Mathf.RoundToInt(v * 100f)}%";
                PlayUi(UiSfxId.Slider_Tick);
            });
            BuildAudioSliderRow(_sysSubPanels[1].transform, "Nhạc Nền", -360f, out _volBgmSlider, out _volBgmPct, val =>
            {
                float v = Mathf.Clamp01(val);
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.SetBgmVolume(v);
                else { PlayerPrefs.SetFloat("Audio_BgmVol", v); PlayerPrefs.Save(); }
                if (_volBgmPct != null) _volBgmPct.text = $"{Mathf.RoundToInt(v * 100f)}%";
                PlayUi(UiSfxId.Slider_Tick);
            });

            // Sub 2 — Điều Khiển (alternating dark-tinted row plates + Q/R/C skills + A/D menu tabs!)
            BuildSysRibbon(_sysSubPanels[2].transform, "ĐIỀU KHIỂN");
            (string key, string action)[] controlRows =
            {
                ("WASD / Mũi tên",   "Di chuyển"),
                ("Chuột trái / J",   "Chém combo 3 đòn"),
                ("Space",            "Lăn né (25 Stamina)"),
                ("Shift",            "Chạy nhanh (miễn phí tại Làng Mộc Khê)"),
                ("Q / R / C",        "Ô Kỹ Năng Chủ Động"),
                ("E / F",            "Tương tác / Lửa trại / Đọc bia"),
                ("ESC · A / D",      "Mở Menu · Đổi Tab trái / phải")
            };
            for (int r = 0; r < controlRows.Length; r++)
            {
                float ry = -126f - r * 52f;
                GameObject rowGo = new GameObject($"CtrlRow_{r}", typeof(RectTransform));
                rowGo.transform.SetParent(_sysSubPanels[2].transform, false);
                PlaceTopLeft((RectTransform)rowGo.transform, 48f, ry, 724f, 44f);
                Image rbg = rowGo.AddComponent<Image>();
                rbg.color = (r % 2 == 0) ? new Color(0.11f, 0.07f, 0.04f, 0.56f) : new Color(0.16f, 0.10f, 0.06f, 0.28f);
                rbg.raycastTarget = false;

                PlaceTopLeft(CreateText(rowGo.transform, "Key", 17, FontStyle.Bold, TextAnchor.MiddleLeft, ColGold, controlRows[r].key).rectTransform, 18f, 0f, 224f, 44f);
                PlaceTopLeft(CreateText(rowGo.transform, "Act", 17, FontStyle.Bold, TextAnchor.MiddleLeft, ColCream, controlRows[r].action).rectTransform, 250f, 0f, 462f, 44f);
            }

            // Sub 3 — Thoát Game (NO manual Save button! Read-only campfire auto-save status + gated Delete Save Test + 2-step Quit)
            BuildSysRibbon(_sysSubPanels[3].transform, "THOÁT GAME");

            GameObject statusCard = new GameObject("AutoSave_InfoCard", typeof(RectTransform));
            statusCard.transform.SetParent(_sysSubPanels[3].transform, false);
            PlaceTopLeft((RectTransform)statusCard.transform, 72f, -124f, 676f, 114f);
            ApplySliced(statusCard.AddComponent<Image>(), _sprSlotSquare, ColCocoa);
            _sysSaveStatusTxt = CreateText(statusCard.transform, "SaveStatus", 16, FontStyle.Bold, TextAnchor.MiddleLeft, ColCream, "");
            _sysSaveStatusTxt.supportRichText = true;
            _sysSaveStatusTxt.lineSpacing = 1.48f;
            Stretch(_sysSaveStatusTxt.rectTransform, 22f, 10f, -22f, -10f);

            // Load / Manage 4 Save Slots button (Load & Delete from ESC; Saving stays campfire-only!)
            _sysDeleteSaveBtn = CreateSysActionButton(_sysSubPanels[3].transform, "Tải / Quản Lý Ô Lưu", -260f, new Color(0.18f, 0.36f, 0.22f, 1f), () =>
            {
                if (!SaveSystem.HasAnySave())
                {
                    PlayUi(UiSfxId.Error);
                    ShowToastInternal("Chưa có ô lưu nào. Hãy nhấn [E] tại Lửa Trại để lưu tiến trình!", 2.4f);
                    return;
                }
                PlayUi(UiSfxId.Click);
                SaveSlotMenuHud.OpenSlotPicker(SaveSlotMenuMode.EscLoad, onClosed: RefreshSystemTab);
            }, out _sysDeleteSaveBtnBg, out _sysDeleteSaveBtnTxt, height: 60f);
            _sysDeleteSaveBtnTxt.supportRichText = true;

            _sysMainMenuBtn = CreateSysActionButton(_sysSubPanels[3].transform, "Về Menu Chính", -338f, new Color(0.36f, 0.31f, 0.26f, 0.85f), () =>
            {
                if (!string.IsNullOrEmpty(mainMenuSceneName))
                {
                    PlayUi(UiSfxId.Click);
                    CloseMenuInternal(playCloseSfx: false);
                    SceneManager.LoadScene(mainMenuSceneName);
                }
                else
                {
                    PlayUi(UiSfxId.Error);
                }
            }, out _, out _);

            CreateSysActionButton(_sysSubPanels[3].transform, "Thoát Trò Chơi", -414f, new Color(0.52f, 0.21f, 0.17f, 1f), () =>
            {
                PlayUi(UiSfxId.Click);
                OpenConfirmModal(
                    "THOÁT TRÒ CHƠI",
                    "Tiến trình chưa nghỉ tại lửa trại sẽ không được lưu. Bạn có chắc muốn thoát?",
                    "Xác Nhận Thoát",
                    new Color(0.54f, 0.20f, 0.17f, 1f),
                    () =>
                    {
                        PlayUi(UiSfxId.Menu_Close);
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
#else
                        Application.Quit();
#endif
                    });
            }, out _, out _);
        }

        private void BuildSysRibbon(Transform parent, string title)
        {
            GameObject rib = new GameObject("HeaderRibbon", typeof(RectTransform));
            rib.transform.SetParent(parent, false);
            RectTransform rrt = (RectTransform)rib.transform;
            // Center-anchored & center-pivoted matching native ribbon aspect (958x254 ≈ 3.77:1) so preserveAspect never shifts left!
            rrt.anchorMin = new Vector2(0.5f, 1f);
            rrt.anchorMax = new Vector2(0.5f, 1f);
            rrt.pivot = new Vector2(0.5f, 0.5f);
            rrt.anchoredPosition = new Vector2(0f, -66f);
            rrt.sizeDelta = new Vector2(410f, 108f);

            Image ri = rib.AddComponent<Image>();
            bool hasRibbonArt = _theme?.ui_sys_header_ribbon != null;
            ri.sprite = SpriteOrNull(_theme?.ui_sys_header_ribbon) ?? _sprWalnutPanel;
            ri.preserveAspect = hasRibbonArt;
            ri.raycastTarget = false;

            Text lbl = CreateText(rib.transform, "Txt", 22, FontStyle.Bold, TextAnchor.MiddleCenter, ColGold, title);
            RectTransform trt = lbl.rectTransform;
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            // Red banner cloth spans y=4..141 of 254px (center at 28.5% from top => -31px on 108px height)
            trt.anchoredPosition = new Vector2(0f, hasRibbonArt ? -31f : -54f);
            trt.sizeDelta = new Vector2(280f, 38f);
        }

        private void BuildSysCycleRow(Transform parent, string label, float y, out Text valueTxt, UnityEngine.Events.UnityAction onPrev, UnityEngine.Events.UnityAction onNext)
        {
            PlaceTopLeft(CreateText(parent, $"Lbl_{label}", 20, FontStyle.Bold, TextAnchor.MiddleLeft, ColCream, label).rectTransform, 64f, y, 260f, 48f);

            GameObject leftBtn = new GameObject("Prev", typeof(RectTransform));
            leftBtn.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)leftBtn.transform, 380f, y, 48f, 48f);
            leftBtn.AddComponent<Image>().sprite = SpriteOrNull(_theme?.ui_sys_arrow_left) ?? _whiteFallback;
            leftBtn.AddComponent<Button>().onClick.AddListener(onPrev);

            valueTxt = CreateText(parent, "Val", 20, FontStyle.Bold, TextAnchor.MiddleCenter, ColGold, "");
            PlaceTopLeft(valueTxt.rectTransform, 440f, y, 210f, 48f);

            GameObject rightBtn = new GameObject("Next", typeof(RectTransform));
            rightBtn.transform.SetParent(parent, false);
            RectTransform rightBtnRt = (RectTransform)rightBtn.transform;
            PlaceTopLeft(rightBtnRt, 662f + 24f, y - 24f, 48f, 48f);
            rightBtnRt.pivot = new Vector2(0.5f, 0.5f);
            rightBtn.transform.localScale = new Vector3(-1f, 1f, 1f);
            rightBtn.AddComponent<Image>().sprite = SpriteOrNull(_theme?.ui_sys_arrow_left) ?? _whiteFallback;
            rightBtn.AddComponent<Button>().onClick.AddListener(onNext);
        }

        private void BuildAudioSliderRow(Transform parent, string label, float y, out Slider sliderOut, out Text pctTxt, Action<float> onSetValue)
        {
            PlaceTopLeft(CreateText(parent, $"Lbl_{label}", 19, FontStyle.Bold, TextAnchor.MiddleLeft, ColCream, label).rectTransform, 54f, y, 200f, 44f);

            // Full interactive Unity Slider with crisp procedural rounded-capsule track, honey-gold fill & round brass knob
            GameObject sliderGo = new GameObject($"Slider_{label}", typeof(RectTransform));
            sliderGo.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)sliderGo.transform, 322f, y - 8f, 340f, 28f);

            // Track background (raycastTarget = true so clicking/dragging ANYWHERE on the bar works smoothly!)
            Image trackImg = sliderGo.AddComponent<Image>();
            ApplySliced(trackImg, _sprSliderTrackCapsule, ColWoodDark);
            trackImg.raycastTarget = true;

            // Fill Area padded 3px evenly inside the bronze border + RectMask2D
            GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            Stretch((RectTransform)fillArea.transform, 3f, 3f, -3f, -3f);
            fillArea.AddComponent<RectMask2D>();

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = (RectTransform)fillGo.transform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = fillGo.AddComponent<Image>();
            ApplySliced(fillImg, _sprSliderFillCapsule, ColGold);
            fillImg.raycastTarget = false;

            // Handle Slide Area with subtle round brass knob
            GameObject handleArea = new GameObject("HandleSlideArea", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            Stretch((RectTransform)handleArea.transform, 12f, 0f, -12f, 0f);

            GameObject knobGo = new GameObject("Handle", typeof(RectTransform));
            knobGo.transform.SetParent(handleArea.transform, false);
            RectTransform knobRt = (RectTransform)knobGo.transform;
            knobRt.anchorMin = new Vector2(0f, 0.5f);
            knobRt.anchorMax = new Vector2(0f, 0.5f);
            knobRt.pivot = new Vector2(0.5f, 0.5f);
            knobRt.sizeDelta = new Vector2(26f, 26f);
            Image knobImg = knobGo.AddComponent<Image>();
            knobImg.sprite = _sprSliderKnob;
            knobImg.preserveAspect = true;
            knobImg.raycastTarget = true;

            Slider slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.transition = Selectable.Transition.None;
            slider.targetGraphic = knobImg;
            slider.fillRect = fillRt;
            slider.handleRect = knobRt;
            slider.onValueChanged.AddListener(v => onSetValue(v));
            sliderOut = slider;

            // Left / Right step buttons (-10% / +10%) stay wired cleanly alongside direct drag!
            GameObject lBtn = new GameObject("Dec", typeof(RectTransform));
            lBtn.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)lBtn.transform, 270f, y - 2f, 40f, 40f);
            lBtn.AddComponent<Image>().sprite = SpriteOrNull(_theme?.ui_sys_arrow_left) ?? _whiteFallback;
            lBtn.AddComponent<Button>().onClick.AddListener(() => { slider.value = Mathf.Clamp01(Mathf.Round((slider.value - 0.10f) * 20f) / 20f); });

            GameObject rBtn = new GameObject("Inc", typeof(RectTransform));
            rBtn.transform.SetParent(parent, false);
            RectTransform rBtnRt = (RectTransform)rBtn.transform;
            PlaceTopLeft(rBtnRt, 674f + 20f, y - 2f - 20f, 40f, 40f);
            rBtnRt.pivot = new Vector2(0.5f, 0.5f);
            rBtn.transform.localScale = new Vector3(-1f, 1f, 1f);
            rBtn.AddComponent<Image>().sprite = SpriteOrNull(_theme?.ui_sys_arrow_left) ?? _whiteFallback;
            rBtn.AddComponent<Button>().onClick.AddListener(() => { slider.value = Mathf.Clamp01(Mathf.Round((slider.value + 0.10f) * 20f) / 20f); });

            pctTxt = CreateText(parent, "Pct", 18, FontStyle.Bold, TextAnchor.MiddleRight, ColGold, "100%");
            PlaceTopLeft(pctTxt.rectTransform, 720f, y, 68f, 44f);
        }

        private Button CreateSysActionButton(
            Transform parent, string label, float y, Color tint, UnityEngine.Events.UnityAction onClick,
            out Image bgOut, out Text txtOut, float height = 54f)
        {
            GameObject go = new GameObject($"SysBtn_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)go.transform, 200f, y, 420f, height);
            bgOut = go.AddComponent<Image>();
            ApplySliced(bgOut, _sprButtonBase, tint);
            bgOut.color = tint;
            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            txtOut = CreateText(go.transform, "Txt", 19, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, label);
            Stretch(txtOut.rectTransform, 12f, 4f, -12f, -4f);
            return btn;
        }

        #endregion

        #region Procedural Matte Sprites & Pixel-Art Map Flame Pins

        private Sprite Register(Sprite sp)
        {
            if (sp != null) _ownedRuntimeSprites.Add(sp);
            return sp;
        }

        private void BuildProceduralSprites()
        {
            Texture2D wt = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            wt.SetPixels32(new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) });
            wt.Apply();
            _whiteFallback = Register(Sprite.Create(wt, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f));

            _sprCreamParchment = Register(MakeMatteSlicedBox(32,
                ink: new Color32(59, 38, 24, 255),
                rimHi: new Color32(248, 238, 214, 255),
                rimSh: new Color32(204, 182, 144, 255),
                bgTop: new Color32(242, 229, 196, 255),
                bgBot: new Color32(233, 216, 178, 255),
                borderPx: 8, cornerCut: 3, doubleInk: true));

            _sprCreamInset = Register(MakeMatteSlicedBox(32,
                ink: new Color32(102, 72, 46, 235),
                rimHi: new Color32(208, 188, 152, 255),
                rimSh: new Color32(238, 224, 194, 255),
                bgTop: new Color32(226, 208, 172, 255),
                bgBot: new Color32(218, 198, 160, 255),
                borderPx: 7, cornerCut: 2, doubleInk: false));

            _sprWalnutPanel = Register(MakeMatteSlicedBox(32,
                ink: new Color32(34, 21, 12, 255),
                rimHi: new Color32(168, 130, 68, 255),
                rimSh: new Color32(96, 70, 38, 255),
                bgTop: new Color32(72, 48, 29, 252),
                bgBot: new Color32(50, 32, 19, 254),
                borderPx: 8, cornerCut: 3, doubleInk: true));

            _sprPopupFrame = Register(MakeMatteSlicedBox(32,
                ink: new Color32(28, 16, 8, 255),
                rimHi: new Color32(224, 174, 78, 255),
                rimSh: new Color32(156, 114, 48, 255),
                bgTop: new Color32(66, 43, 25, 254),
                bgBot: new Color32(46, 29, 16, 255),
                borderPx: 8, cornerCut: 3, doubleInk: true));

            _sprSlotSquare = Register(MakeMatteSlicedBox(28,
                ink: new Color32(30, 18, 11, 255),
                rimHi: new Color32(152, 118, 66, 255),
                rimSh: new Color32(88, 65, 36, 255),
                bgTop: new Color32(40, 26, 16, 248),
                bgBot: new Color32(48, 32, 19, 250),
                borderPx: 7, cornerCut: 3, doubleInk: true));

            _sprSlotSquareActive = Register(MakeMatteSlicedBox(28,
                ink: new Color32(38, 24, 10, 255),
                rimHi: new Color32(242, 190, 76, 255),
                rimSh: new Color32(182, 134, 44, 255),
                bgTop: new Color32(56, 38, 22, 252),
                bgBot: new Color32(66, 44, 26, 252),
                borderPx: 7, cornerCut: 3, doubleInk: true));

            _sprButtonBase = Register(MakeMatteSlicedBox(28,
                ink: new Color32(36, 22, 12, 255),
                rimHi: new Color32(236, 212, 166, 255),
                rimSh: new Color32(142, 118, 84, 255),
                bgTop: new Color32(240, 236, 228, 255),
                bgBot: new Color32(204, 198, 186, 255),
                borderPx: 7, cornerCut: 3, doubleInk: true));

            // Clean procedural rounded-capsule slider track, honey-gold fill & round antique-brass knob (zero seams/pinches!)
            _sprSliderTrackCapsule = Register(MakeRoundedCapsuleSprite(
                w: 36, h: 28,
                ink: new Color32(31, 19, 11, 255),
                rimTop: new Color32(143, 106, 59, 255),
                rimBot: new Color32(102, 74, 40, 255),
                fillTop: new Color32(35, 22, 13, 255),
                fillMid: new Color32(43, 28, 17, 255),
                fillBot: new Color32(50, 33, 20, 255),
                borderX: 13, borderY: 8));

            _sprSliderFillCapsule = Register(MakeRoundedCapsuleSprite(
                w: 28, h: 22,
                ink: new Color32(138, 86, 20, 255),
                rimTop: new Color32(250, 230, 166, 255),
                rimBot: new Color32(178, 118, 28, 255),
                fillTop: new Color32(246, 208, 96, 255),
                fillMid: new Color32(232, 178, 58, 255),
                fillBot: new Color32(196, 134, 34, 255),
                borderX: 10, borderY: 6));

            _sprSliderKnob = Register(MakeBrassKnobSprite(32));

            _sprTabMatteNormal = Register(MakeTabSlicedSprite(
                ink: new Color32(34, 21, 12, 255),
                rimHi: new Color32(144, 110, 58, 255),
                bgTop: new Color32(82, 54, 32, 255),
                bgBot: new Color32(58, 38, 22, 255)));

            _sprTabMatteActive = Register(MakeTabSlicedSprite(
                ink: new Color32(38, 23, 12, 255),
                rimHi: new Color32(228, 178, 72, 255),
                bgTop: new Color32(126, 84, 42, 255),
                bgBot: new Color32(86, 56, 28, 255)));

            _sprSlotCircle = Register(MakeMatteCircleSlot(96,
                ink: new Color32(30, 18, 11, 255),
                rim: new Color32(152, 118, 66, 255),
                rimInner: new Color32(86, 63, 36, 255),
                fill: new Color32(43, 28, 17, 248)));

            _sprSlotCircleActive = Register(MakeMatteCircleSlot(96,
                ink: new Color32(38, 24, 10, 255),
                rim: new Color32(242, 190, 76, 255),
                rimInner: new Color32(174, 128, 44, 255),
                fill: new Color32(58, 38, 22, 252)));

            _sprPipEmpty = Register(MakePipSprite(
                top: new Color32(46, 31, 20, 255),
                bot: new Color32(34, 22, 14, 255),
                outline: new Color32(122, 91, 62, 255)));
            _sprPipFullActive = Register(MakePipSprite(
                top: new Color32(118, 238, 255, 255),
                bot: new Color32(56, 186, 218, 255),
                outline: new Color32(28, 102, 124, 255)));
            _sprPipFullTalent = Register(MakePipSprite(
                top: new Color32(252, 212, 86, 255),
                bot: new Color32(226, 158, 28, 255),
                outline: new Color32(112, 68, 16, 255)));

            _sprMapPinLit = Register(MakePixelFlamePinSprite(lit: true));
            _sprMapPinLocked = Register(MakePixelFlamePinSprite(lit: false));
            _sprDiamondIcon = Register(MakeDiamondSprite());
            _sprInnerVignette = Register(MakeInnerVignetteSprite());
        }

        private static Sprite MakeRoundedCapsuleSprite(
            int w, int h, Color32 ink, Color32 rimTop, Color32 rimBot,
            Color32 fillTop, Color32 fillMid, Color32 fillBot, int borderX, int borderY)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float cy = (h - 1) * 0.5f;
            float r = cy - 0.5f;
            float xLeft = r + 0.5f;
            float xRight = (w - 1) - r - 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float clampedX = Mathf.Clamp(x, xLeft, xRight);
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(clampedX, cy));
                    if (d > r + 0.8f) { tex.SetPixel(x, y, new Color32(0, 0, 0, 0)); continue; }

                    float aa = Mathf.Clamp01(r + 0.8f - d);
                    Color32 col;
                    if (d >= r - 1.3f) col = ink;
                    else if (d >= r - 2.8f) col = y >= cy ? rimTop : rimBot;
                    else
                    {
                        float vy = (float)y / Mathf.Max(1, h - 1);
                        col = vy > 0.62f ? Color32.Lerp(fillMid, fillTop, (vy - 0.62f) / 0.38f)
                                         : Color32.Lerp(fillBot, fillMid, vy / 0.62f);
                    }
                    col.a = (byte)Mathf.RoundToInt(col.a * aa);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            Vector4 b = new Vector4(borderX, borderY, borderX, borderY);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b);
        }

        private static Sprite MakeBrassKnobSprite(int s)
        {
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float half = (s - 1) * 0.5f;
            float r = half - 1.2f;
            Color32 ink = new Color32(40, 24, 12, 255);
            Color32 rimHi = new Color32(246, 214, 126, 255);
            Color32 rimLo = new Color32(150, 102, 34, 255);
            Color32 bodyTop = new Color32(236, 188, 78, 255);
            Color32 bodyBot = new Color32(174, 118, 36, 255);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    if (d > r + 0.8f) { tex.SetPixel(x, y, new Color32(0, 0, 0, 0)); continue; }

                    float aa = Mathf.Clamp01(r + 0.8f - d);
                    Color32 col;
                    if (d >= r - 1.8f) col = ink;
                    else if (d >= r - 3.6f) col = y >= half ? rimHi : rimLo;
                    else
                    {
                        float vy = Mathf.Clamp01((y - (half - r)) / Mathf.Max(1f, 2f * r));
                        col = Color32.Lerp(bodyBot, bodyTop, vy);
                    }
                    col.a = (byte)Mathf.RoundToInt(col.a * aa);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Sprite MakeInnerVignetteSprite()
        {
            const int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = Mathf.Abs(x - half) / half;
                    float ny = Mathf.Abs(y - half) / half;
                    float edge = Mathf.Max(nx, ny);
                    float a = Mathf.Clamp01((edge - 0.45f) / 0.55f);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite MakePixelFlamePinSprite(bool lit)
        {
            const int s = 24;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 shadow = new Color32(16, 10, 6, 110);
            Color32 ink = lit ? new Color32(38, 22, 12, 255) : new Color32(34, 31, 34, 255);
            Color32 ringHi = lit ? new Color32(218, 170, 74, 255) : new Color32(124, 120, 124, 255);
            Color32 ringLo = lit ? new Color32(138, 96, 38, 255) : new Color32(78, 75, 78, 255);
            Color32 bgInner = lit ? new Color32(46, 27, 16, 255) : new Color32(36, 33, 36, 255);

            Color32 flOut = lit ? new Color32(232, 92, 24, 255) : new Color32(94, 90, 92, 255);
            Color32 flMid = lit ? new Color32(255, 186, 48, 255) : new Color32(134, 130, 132, 255);
            Color32 flCore = lit ? new Color32(255, 244, 184, 255) : new Color32(164, 160, 162, 255);
            Color32 logCol = lit ? new Color32(114, 68, 36, 255) : new Color32(68, 62, 60, 255);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float sx = (x - 11.5f) / 8.5f;
                    float sy = (y - 2.2f) / 2.2f;
                    tex.SetPixel(x, y, (sx * sx + sy * sy <= 1f) ? shadow : clear);
                }
            }

            float cx = 11.5f, cy = 12.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (d <= 9.6f)
                    {
                        if (d >= 8.3f) tex.SetPixel(x, y, ink);
                        else if (d >= 7.0f) tex.SetPixel(x, y, y >= cy ? ringHi : ringLo);
                        else if (d >= 6.1f) tex.SetPixel(x, y, ink);
                        else tex.SetPixel(x, y, bgInner);
                    }
                }
            }

            for (int x = 8; x <= 15; x++) tex.SetPixel(x, 7, logCol);
            for (int x = 9; x <= 14; x++) tex.SetPixel(x, 8, logCol);

            string[] flameRows =
            {
                "....OO....",
                "...OOMO...",
                "...OMMO...",
                "..OOMMOO..",
                "..OMCCMO..",
                ".OOMCCMMO.",
                ".OMCCCCMO.",
                ".OMCCCCMO.",
                "..OMCCMO..",
                "...OMMO..."
            };
            for (int r = 0; r < flameRows.Length; r++)
            {
                int py = 18 - r;
                string row = flameRows[r];
                for (int c = 0; c < row.Length; c++)
                {
                    char ch = row[c];
                    if (ch == '.') continue;
                    tex.SetPixel(7 + c, py, ch == 'C' ? flCore : (ch == 'M' ? flMid : flOut));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Sprite MakeDiamondSprite()
        {
            const int s = 12;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 white = new Color32(255, 255, 255, 255);
            Color32 edge = new Color32(190, 190, 190, 255);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int md = Mathf.Abs(x - 5) + Mathf.Abs(y - 5);
                    if (md > 5) tex.SetPixel(x, y, clear);
                    else tex.SetPixel(x, y, md == 5 ? edge : white);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite MakeMatteSlicedBox(
            int s, Color32 ink, Color32 rimHi, Color32 rimSh, Color32 bgTop, Color32 bgBot,
            int borderPx, int cornerCut, bool doubleInk)
        {
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32 clear = new Color32(0, 0, 0, 0);

            int inkMax = doubleInk ? 1 : 0;
            int rimStart = inkMax + 1;
            int rimEnd = rimStart + 1;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    if (cornerCut > 0 && dx + dy < cornerCut) { tex.SetPixel(x, y, clear); continue; }
                    if (cornerCut > 0 && dx + dy <= cornerCut + inkMax) { tex.SetPixel(x, y, ink); continue; }

                    int d = Mathf.Min(dx, dy);
                    if (d <= inkMax) { tex.SetPixel(x, y, ink); continue; }
                    if (d >= rimStart && d <= rimEnd)
                    {
                        bool topOrLeft = (y >= s - 1 - rimEnd) || (x <= rimEnd);
                        tex.SetPixel(x, y, d == rimStart ? (topOrLeft ? rimHi : rimSh) : (topOrLeft ? bgTop : bgBot));
                        continue;
                    }

                    float t = (float)y / Mathf.Max(1, s - 1);
                    tex.SetPixel(x, y, Color32.Lerp(bgBot, bgTop, t));
                }
            }
            tex.Apply();
            Vector4 b = new Vector4(borderPx, borderPx, borderPx, borderPx);
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b);
        }

        private static Sprite MakeTabSlicedSprite(Color32 ink, Color32 rimHi, Color32 bgTop, Color32 bgBot)
        {
            const int s = 28;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32 clear = new Color32(0, 0, 0, 0);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dyTop = s - 1 - y;
                    if (dx + dyTop < 4) { tex.SetPixel(x, y, clear); continue; }
                    if (dx + dyTop <= 5) { tex.SetPixel(x, y, ink); continue; }
                    if (dx <= 1 || dyTop <= 1) { tex.SetPixel(x, y, ink); continue; }
                    if (dx == 2 || dyTop == 2 || dx == 3 || dyTop == 3) { tex.SetPixel(x, y, rimHi); continue; }

                    float t = (float)y / Mathf.Max(1, s - 1);
                    tex.SetPixel(x, y, Color32.Lerp(bgBot, bgTop, t));
                }
            }
            tex.Apply();
            Vector4 b = new Vector4(8f, 0f, 8f, 8f);
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b);
        }

        private static Sprite MakeMatteCircleSlot(int s, Color32 ink, Color32 rim, Color32 rimInner, Color32 fill)
        {
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float half = (s - 1) * 0.5f;
            float rOuter = half - 1.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    if (d > rOuter + 1f) { tex.SetPixel(x, y, new Color32(0, 0, 0, 0)); continue; }

                    float aa = Mathf.Clamp01(rOuter + 1f - d);
                    Color32 col;
                    if (d >= rOuter - 2.6f) col = ink;
                    else if (d >= rOuter - 6.0f) col = y >= half ? rim : rimInner;
                    else if (d >= rOuter - 8.2f) col = ink;
                    else col = fill;

                    col.a = (byte)Mathf.RoundToInt(col.a * aa);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Sprite MakePipSprite(Color32 top, Color32 bot, Color32 outline)
        {
            const int s = 14;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    if (dx + dy == 0) { tex.SetPixel(x, y, clear); continue; }
                    if (dx <= 1 || dy <= 1 || dx + dy == 2) { tex.SetPixel(x, y, outline); continue; }
                    tex.SetPixel(x, y, y >= s / 2 ? top : bot);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        #endregion

        #region Helpers

        private Text CreatePointPoolPill(Transform parent, string name, Vector2 pos, Color accentCol, string initialText)
        {
            GameObject pill = new GameObject(name, typeof(RectTransform));
            pill.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)pill.transform, pos.x, pos.y, 250f, 38f);
            ApplySliced(pill.AddComponent<Image>(), _sprSlotSquare, ColCocoa);

            Image gem = CreateChildImage(pill.transform, "Gem", new Vector2(14f, -12f), new Vector2(14f, 14f), _sprDiamondIcon, true);
            gem.color = accentCol;
            gem.raycastTarget = false;

            Text txt = CreateText(pill.transform, "Label", 16, FontStyle.Bold, TextAnchor.MiddleLeft, accentCol, initialText);
            PlaceTopLeft(txt.rectTransform, 36f, -4f, 206f, 30f);
            return txt;
        }

        private GameObject CreateCornerTag(Transform parent, out Text tagText, Color textColor)
        {
            GameObject badge = new GameObject("EquippedBadge", typeof(RectTransform));
            badge.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)badge.transform;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(4f, 4f);
            rt.sizeDelta = new Vector2(28f, 20f);
            Image bg = badge.AddComponent<Image>();
            ApplySliced(bg, _sprSlotSquare, ColCocoa);
            bg.raycastTarget = false;

            tagText = CreateText(badge.transform, "Txt", 11, FontStyle.Bold, TextAnchor.MiddleCenter, textColor, "");
            Stretch(tagText.rectTransform, 1f, 0f, -1f, 0f);
            badge.SetActive(false);
            return badge;
        }

        private Image[] CreateRankPips(Transform parent, Vector2 topLeft)
        {
            Image[] pips = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                GameObject pg = new GameObject($"Pip_{i}", typeof(RectTransform));
                pg.transform.SetParent(parent, false);
                PlaceTopLeft((RectTransform)pg.transform, topLeft.x + i * 16f, topLeft.y, 14f, 14f);
                Image pi = pg.AddComponent<Image>();
                pi.sprite = _sprPipEmpty;
                pi.color = Color.white;
                pi.raycastTarget = false;
                pips[i] = pi;
            }
            return pips;
        }

        private void PaintPips(Image[] pips, int rank, Sprite fullSprite)
        {
            if (pips == null) return;
            for (int i = 0; i < pips.Length; i++)
            {
                if (pips[i] == null) continue;
                pips[i].sprite = i < rank ? fullSprite : _sprPipEmpty;
                pips[i].color = Color.white;
            }
        }

        private void UpdateEquippedIcon(Image img, string skillId)
        {
            if (img == null) return;
            Sprite sp = !string.IsNullOrEmpty(skillId) && _theme != null ? _theme.GetSkillIcon(skillId) : null;
            img.sprite = sp;
            img.color = Color.white;
            img.enabled = sp != null;
            img.gameObject.SetActive(sp != null);
        }

        private Button CreatePopupButton(
            Transform parent, string label, Color color, UnityEngine.Events.UnityAction onClick,
            out Text labelTxt, out Image bgImg, float height = 38f)
        {
            GameObject go = new GameObject($"PopBtn_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<LayoutElement>().preferredHeight = height;
            bgImg = go.AddComponent<Image>();
            ApplySliced(bgImg, _sprButtonBase, color);
            bgImg.color = color;
            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            labelTxt = CreateText(go.transform, "Txt", 15, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, label);
            Stretch(labelTxt.rectTransform, 4f, 2f, -4f, -2f);
            return btn;
        }

        private RectTransform CreateMiniBar(Transform parent, string name, Vector2 pos, Vector2 size, Color fillCol)
        {
            GameObject track = new GameObject($"Bar_{name}", typeof(RectTransform));
            track.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)track.transform, pos.x, pos.y, size.x, size.y);
            track.AddComponent<Image>().color = new Color(0.10f, 0.06f, 0.04f, 1f);
            GameObject fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(track.transform, false);
            RectTransform rt = (RectTransform)fill.transform;
            Stretch(rt, 2f, 2f, -2f, -2f);
            fill.AddComponent<Image>().color = fillCol;
            return rt;
        }

        private Image CreateChildImage(Transform parent, string name, Vector2 topLeft, Vector2 size, Sprite sprite, bool preserveAspect)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)go.transform, topLeft.x, topLeft.y, size.x, size.y);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = preserveAspect;
            img.color = Color.white;
            img.enabled = sprite != null;
            return img;
        }

        private Text CreateText(Transform parent, string name, int size, FontStyle style, TextAnchor align, Color color, string content, bool useOutline = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            CrispUiText t = go.AddComponent<CrispUiText>();
            bool wantsBold = (style & FontStyle.Bold) != 0;
            Font chosen = wantsBold ? (_font != null ? _font : GameFontProvider.UiBoldFont) : (_bodyFont != null ? _bodyFont : GameFontProvider.UiBodyFont);
            t.font = chosen;
            t.fontSize = size <= 14 ? (size + 1) : size;
            // Use native Roboto Bold / Medium weights without synthetic faux-bold bloating
            bool hasDedicatedWeight = chosen != null && chosen.name.IndexOf("Roboto", StringComparison.OrdinalIgnoreCase) >= 0;
            t.fontStyle = hasDedicatedWeight ? ((style & FontStyle.Italic) != 0 ? FontStyle.Italic : FontStyle.Normal) : style;
            t.alignment = align;
            t.color = color;
            t.text = content;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (useOutline)
            {
                Shadow sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0.05f, 0.03f, 0.01f, 0.90f);
                sh.effectDistance = new Vector2(1.25f, -1.25f);
            }
            return t;
        }

        private void ApplySliced(Image img, Sprite sprite, Color fallbackColor)
        {
            if (img == null) return;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                img.enabled = true;
            }
            else
            {
                img.sprite = _whiteFallback;
                img.type = Image.Type.Simple;
                img.color = fallbackColor;
                img.enabled = true;
            }
        }

        private void OpenLoreModal(string title, string body)
        {
            BuildLoreModalIfNeeded();
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.PageTurn, 0.86f, 0.96f, 1.04f);
            if (_loreModalTitle != null) _loreModalTitle.text = title ?? string.Empty;
            if (_loreModalBody != null) _loreModalBody.text = body ?? string.Empty;
            _loreModalOpen = true;
            if (_loreModalRoot != null)
            {
                _loreModalRoot.SetActive(true);
                _loreModalRoot.transform.SetAsLastSibling();
            }
            if (_loreModalScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                _loreModalScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void CloseLoreModal()
        {
            _loreModalOpen = false;
            if (_loreModalRoot != null) _loreModalRoot.SetActive(false);
        }

        private void BuildLoreModalIfNeeded()
        {
            if (_loreModalRoot != null || _canvas == null) return;

            _loreModalRoot = new GameObject("Lore_ReadingModal", typeof(RectTransform));
            _loreModalRoot.transform.SetParent(_canvas.transform, false);
            Stretch((RectTransform)_loreModalRoot.transform, 0f, 0f, 0f, 0f);
            Image dim = _loreModalRoot.AddComponent<Image>();
            dim.sprite = _whiteFallback;
            dim.color = new Color(0.05f, 0.03f, 0.02f, 0.72f);
            dim.raycastTarget = true;

            // Dark-walnut framed scroll window (#3D2A1A / #F0E1BE parchment)
            GameObject frame = new GameObject("ScrollFrame", typeof(RectTransform));
            frame.transform.SetParent(_loreModalRoot.transform, false);
            RectTransform frt = (RectTransform)frame.transform;
            frt.anchorMin = new Vector2(0.5f, 0.5f);
            frt.anchorMax = new Vector2(0.5f, 0.5f);
            frt.sizeDelta = new Vector2(720f, 540f);
            ApplySliced(frame.AddComponent<Image>(), _sprWalnutPanel, ColWoodDark);
            Shadow fSh = frame.AddComponent<Shadow>();
            fSh.effectColor = new Color(0.02f, 0.01f, 0.01f, 0.85f);
            fSh.effectDistance = new Vector2(8f, -10f);

            GameObject parch = new GameObject("ParchmentBody", typeof(RectTransform));
            parch.transform.SetParent(frame.transform, false);
            Stretch((RectTransform)parch.transform, 22f, 22f, -22f, -22f);
            Image pBg = parch.AddComponent<Image>();
            pBg.sprite = _whiteFallback;
            pBg.color = new Color(0.941f, 0.882f, 0.745f, 0.99f); // #F0E1BE
            pBg.raycastTarget = false;
            Outline pOl = parch.AddComponent<Outline>();
            pOl.effectColor = new Color(0.54f, 0.39f, 0.22f, 0.88f);
            pOl.effectDistance = new Vector2(2f, -2f);

            Color inkDark = new Color(0.239f, 0.165f, 0.102f, 1f); // #3D2A1A
            _loreModalTitle = CreateText(parch.transform, "Title", 24, FontStyle.Bold, TextAnchor.MiddleCenter, inkDark, "", useOutline: false);
            PlaceTopLeft(_loreModalTitle.rectTransform, 24f, -18f, 628f, 40f);

            GameObject div = new GameObject("Divider", typeof(RectTransform));
            div.transform.SetParent(parch.transform, false);
            PlaceTopLeft((RectTransform)div.transform, 52f, -64f, 572f, 2f);
            Image dImg = div.AddComponent<Image>();
            dImg.color = new Color(0.45f, 0.31f, 0.18f, 0.55f);
            dImg.raycastTarget = false;

            GameObject scrollGo = new GameObject("LoreScroll", typeof(RectTransform));
            scrollGo.transform.SetParent(parch.transform, false);
            PlaceTopLeft((RectTransform)scrollGo.transform, 28f, -76f, 620f, 344f);
            _loreModalScroll = scrollGo.AddComponent<ScrollRect>();
            _loreModalScroll.horizontal = false;

            GameObject vp = new GameObject("Viewport", typeof(RectTransform));
            vp.transform.SetParent(scrollGo.transform, false);
            Stretch((RectTransform)vp.transform, 4f, 4f, -4f, -4f);
            vp.AddComponent<RectMask2D>();
            _loreModalScroll.viewport = (RectTransform)vp.transform;

            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(vp.transform, false);
            RectTransform crt = (RectTransform)content.transform;
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0f, 240f);
            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 8, 12);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _loreModalBody = CreateText(content.transform, "Body", 17, FontStyle.Normal, TextAnchor.UpperLeft, inkDark, "", useOutline: false);
            _loreModalBody.font = GameFontProvider.UiBoldFont;
            _loreModalBody.lineSpacing = 1.42f;
            _loreModalBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _loreModalBody.verticalOverflow = VerticalWrapMode.Overflow;
            _loreModalScroll.content = crt;

            GameObject closeGo = new GameObject("Btn_CloseLore", typeof(RectTransform));
            closeGo.transform.SetParent(parch.transform, false);
            PlaceTopLeft((RectTransform)closeGo.transform, 238f, -432f, 200f, 46f);
            Image cBg = closeGo.AddComponent<Image>();
            ApplySliced(cBg, _sprButtonBase, new Color(0.42f, 0.26f, 0.16f, 1f));
            cBg.color = new Color(0.42f, 0.26f, 0.16f, 1f);
            cBg.raycastTarget = true;
            Button cBtn = closeGo.AddComponent<Button>();
            cBtn.targetGraphic = cBg;
            cBtn.onClick.RemoveAllListeners();
            cBtn.onClick.AddListener(() => { PlayUi(UiSfxId.Click); CloseLoreModal(); });
            Stretch(CreateText(closeGo.transform, "Txt", 17, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, "Đóng").rectTransform, 6f, 2f, -6f, -2f);

            _loreModalRoot.SetActive(false);
        }

        private void RefreshMapSecretMarkers(PlayerProgressState s, Vector2 drawnSz)
        {
            if (_mapArtImg == null || s == null) return;
            for (int i = 0; i < _mapSecretDots.Count; i++)
            {
                if (_mapSecretDots[i] != null) Destroy(_mapSecretDots[i]);
            }
            _mapSecretDots.Clear();

            if (_selectedMapChapterIdx == 1)
            {
                // Chapter 2 Wandering Merchant ("Lão Du Thương Mộc Hiên") gold-emerald caravan beacons in 2A & 2C!
                Color merchantGold = new Color(0.98f, 0.84f, 0.34f, 0.96f);
                SpawnMapSecretDot("Ch2_Merchant_2A", new Vector2(0.112f, 0.215f), drawnSz, 11f, merchantGold, rotDeg: 45f);
                SpawnMapSecretDot("Ch2_Merchant_2C", new Vector2(0.618f, 0.592f), drawnSz, 11f, merchantGold, rotDeg: 45f);
                return;
            }

            // Subtle antique-gold dots ONLY for ALREADY OPENED chests (never spoil unopened!)
            (string id, Vector2 norm)[] chestPins =
            {
                ("chest_1a_windmill",       new Vector2(0.165f, 0.435f)),
                ("chest_1b_grove_west",     new Vector2(0.460f, 0.660f)),
                ("chest_1b_altar_back",     new Vector2(0.545f, 0.665f)),
                ("chest_1c_blossom_secret", new Vector2(0.855f, 0.505f)),
                ("chest_1c_mist_hollow",    new Vector2(0.768f, 0.495f))
            };
            Color antiqueGold = new Color(0.95f, 0.78f, 0.36f, 0.94f);
            for (int i = 0; i < chestPins.Length; i++)
            {
                if (!s.IsChestOpened(chestPins[i].id)) continue;
                SpawnMapSecretDot($"OpenedChest_{chestPins[i].id}", chestPins[i].norm, drawnSz, 9f, antiqueGold, rotDeg: 45f);
            }

            // Show Chiến Lang Hắc Sương marker ONLY once encountered or defeated!
            if (ShadowFangMiniBossController.HasEncounteredOrDefeated)
            {
                bool dead = s.IsMiniBossDefeated(ShadowFangMiniBossController.MiniBossId);
                Color wolfCol = dead ? new Color(0.56f, 0.50f, 0.64f, 0.85f) : new Color(0.76f, 0.36f, 0.98f, 0.98f);
                SpawnMapSecretDot("MiniBoss_ShadowFang", new Vector2(0.595f, 0.595f), drawnSz, 13f, wolfCol, rotDeg: 45f);
            }
        }

        private void SpawnMapSecretDot(string name, Vector2 normPos, Vector2 drawnSz, float size, Color color, float rotDeg)
        {
            GameObject dot = new GameObject(name, typeof(RectTransform));
            dot.transform.SetParent(_mapArtImg.transform, false);
            RectTransform rt = (RectTransform)dot.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2((normPos.x - 0.5f) * drawnSz.x, (normPos.y - 0.5f) * drawnSz.y);
            rt.localRotation = Quaternion.Euler(0f, 0f, rotDeg);
            Image img = dot.AddComponent<Image>();
            img.sprite = _whiteFallback;
            img.color = color;
            img.raycastTarget = false;
            Outline ol = dot.AddComponent<Outline>();
            ol.effectColor = new Color(0.10f, 0.06f, 0.04f, 0.92f);
            ol.effectDistance = new Vector2(1.2f, -1.2f);
            _mapSecretDots.Add(dot);
        }

        private static Sprite SpriteOrNull(Sprite sp) => sp != null ? sp : null;

        private static SkillMeta FindSkillMeta(string id)
        {
            for (int i = 0; i < ActiveSkillsMeta.Length; i++) if (ActiveSkillsMeta[i].id == id) return ActiveSkillsMeta[i];
            for (int i = 0; i < PassiveTalentsMeta.Length; i++) if (PassiveTalentsMeta[i].id == id) return PassiveTalentsMeta[i];
            return null;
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

        #endregion
    }
}
