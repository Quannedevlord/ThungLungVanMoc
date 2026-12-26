using System;
using System.Collections.Generic;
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
    public enum SaveSlotMenuMode
    {
        None = 0,
        CampfireHub = 1,
        CampfireSave = 2,
        CampfireLoad = 3,
        MainMenuLoad = 4,
        EscLoad = 5
    }

    /// <summary>
    /// Unified Medieval Fantasy Campfire Hub &amp; 4-Slot Save/Load Overlay:
    /// - Campfire [E] opens CampfireHub (Save Slot / Load Slot / World Map &amp; Teleport / Close)
    /// - Main Menu "Tiếp tục" opens MainMenuLoad (pick any saved slot to continue)
    /// - ESC -> Hệ Thống opens EscLoad (load or delete any saved slot; saving stays campfire-only)
    /// - Supports Overwrite / Load / Delete confirmation modals, keyboard ESC stack navigation,
    ///   controller focus selection, and crisp Roboto typography matching EscMenuHud &amp; DialogueBoxHud.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SaveSlotMenuHud : MonoBehaviour
    {
        private static SaveSlotMenuHud _instance;
        private static float _closedUntilUnscaledTime;

        // Shared Medieval Palette Tokens
        private static readonly Color ColBackdrop    = new Color(0.05f, 0.03f, 0.02f, 0.78f);
        private static readonly Color ColPanelFill   = new Color(0.11f, 0.08f, 0.06f, 0.97f);
        private static readonly Color ColCardFill    = new Color(0.16f, 0.12f, 0.09f, 0.96f);
        private static readonly Color ColCardEmpty   = new Color(0.11f, 0.09f, 0.08f, 0.84f);
        private static readonly Color ColCardActive  = new Color(0.20f, 0.15f, 0.10f, 0.98f);
        private static readonly Color ColBorderMid   = new Color(0.45f, 0.31f, 0.17f, 1.00f);
        private static readonly Color ColGoldTrim    = new Color(0.86f, 0.69f, 0.35f, 1.00f);
        private static readonly Color ColGoldBright  = new Color(1.00f, 0.90f, 0.56f, 1.00f);
        private static readonly Color ColCream       = new Color(0.97f, 0.95f, 0.90f, 1.00f);
        private static readonly Color ColSubText     = new Color(0.80f, 0.75f, 0.66f, 1.00f);
        private static readonly Color ColMuted       = new Color(0.58f, 0.54f, 0.48f, 0.92f);
        private static readonly Color ColHealGreen   = new Color(0.56f, 0.90f, 0.62f, 1.00f);
        private static readonly Color ColBtnGold     = new Color(0.50f, 0.33f, 0.11f, 1.00f);
        private static readonly Color ColBtnGreen    = new Color(0.17f, 0.37f, 0.23f, 1.00f);
        private static readonly Color ColBtnAmber    = new Color(0.46f, 0.27f, 0.10f, 1.00f);
        private static readonly Color ColBtnDark     = new Color(0.19f, 0.15f, 0.13f, 0.96f);
        private static readonly Color ColBtnDanger   = new Color(0.48f, 0.17f, 0.15f, 1.00f);
        private static readonly Color ColBtnDisabled = new Color(0.16f, 0.14f, 0.13f, 0.68f);

        private Canvas _canvas;
        private GameObject _overlayRoot;

        // Campfire Hub Panel
        private GameObject _campfireRoot;
        private Image _campfireIconImg;
        private Text _campfireTitleText;
        private Text _campfireSubtitleText;
        private Button _cfSaveBtn;
        private Button _cfLoadBtn;
        private Text _cfLoadBtnText;
        private Button _cfMapBtn;
        private Button _cfCloseBtn;

        // 4-Slot Picker Panel
        private GameObject _slotsRoot;
        private Text _slotsTitleText;
        private Text _slotsSubtitleText;
        private Text _slotsFooterHintText;
        private Button _slotsBackBtn;
        private Text _slotsBackBtnText;

        private sealed class SlotCardUi
        {
            public int slotIndex;
            public Image cardBg;
            public Image badgeBg;
            public Text badgeNumText;
            public Text badgeTagText;
            public Text headlineText;
            public Text questText;
            public Text metaText;
            public Button primaryBtn;
            public Image primaryBtnImg;
            public Text primaryBtnText;
            public Button deleteBtn;
        }
        private readonly SlotCardUi[] _slotCards = new SlotCardUi[SaveSystem.SlotCount];

        // Confirmation Modal
        private GameObject _confirmRoot;
        private Text _confirmTitleText;
        private Text _confirmBodyText;
        private Button _confirmOkBtn;
        private Image _confirmOkBtnImg;
        private Text _confirmOkBtnText;
        private Button _confirmCancelBtn;
        private Action _pendingConfirmAction;

        // Runtime generated sprites owned by this HUD
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();
        private Sprite _sprPanelMain;
        private Sprite _sprPanelCompact;
        private Sprite _sprCardNormal;
        private Sprite _sprCardRecent;
        private Sprite _sprCardEmpty;
        private Sprite _sprBadgeRecent;
        private Sprite _sprBadgeNormal;
        private Sprite _sprBadgeEmpty;
        private Sprite _sprButton;
        private Sprite _sprConfirm;

        // Active runtime state
        private SaveSlotMenuMode _mode = SaveSlotMenuMode.None;
        private CheckpointInteractable _activeCampfire;
        private Action<int> _onMainMenuSlotSelected;
        private Action _onClosedCallback;
        private float _inputGuardUntil;
        private bool _pausedGameplayTime;

        public static bool IsMenuOpen => _instance != null && _instance._mode != SaveSlotMenuMode.None &&
                                         _instance._overlayRoot != null && _instance._overlayRoot.activeSelf;
        public static bool RecentlyClosed => Time.unscaledTime < _closedUntilUnscaledTime;
        public static SaveSlotMenuMode CurrentMode => _instance != null ? _instance._mode : SaveSlotMenuMode.None;

        public static SaveSlotMenuHud Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("[SaveSlotMenuHud]");
                    _instance = go.AddComponent<SaveSlotMenuHud>();
                    DontDestroyOnLoad(go);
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            _ = Instance;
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
            EnsureBuilt();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_instance == this) _instance = null;
            for (int i = 0; i < _ownedSprites.Count; i++)
            {
                Sprite sp = _ownedSprites[i];
                if (sp == null) continue;
                if (sp.texture != null) Destroy(sp.texture);
                Destroy(sp);
            }
            _ownedSprites.Clear();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            CloseAllInternal(playSfx: false, invokeClosedCallback: false);
        }

        // =========================================================================
        // Public Entry Points
        // =========================================================================

        public static void OpenCampfireMenu(CheckpointInteractable campfire)
        {
            SaveSlotMenuHud hud = Instance;
            hud.EnsureBuilt();
            hud._activeCampfire = campfire;
            hud._onMainMenuSlotSelected = null;
            hud._onClosedCallback = null;
            hud.ShowCampfireHubInternal(playOpenSfx: true);
        }

        public static void OpenSlotPicker(
            SaveSlotMenuMode mode,
            CheckpointInteractable campfire = null,
            Action<int> onMainMenuSlotSelected = null,
            Action onClosed = null)
        {
            if (mode == SaveSlotMenuMode.None || mode == SaveSlotMenuMode.CampfireHub)
            {
                OpenCampfireMenu(campfire);
                return;
            }
            SaveSlotMenuHud hud = Instance;
            hud.EnsureBuilt();
            hud._activeCampfire = campfire;
            hud._onMainMenuSlotSelected = onMainMenuSlotSelected;
            hud._onClosedCallback = onClosed;
            hud.ShowSlotsInternal(mode, playOpenSfx: true);
        }

        public static void CloseAll(bool playSfx = true)
        {
            if (_instance == null) return;
            _instance.CloseAllInternal(playSfx, invokeClosedCallback: true);
        }

        // =========================================================================
        // Input Stack Update (Unscaled Time)
        // =========================================================================

        private void Update()
        {
            if (!Application.isPlaying || !IsMenuOpen) return;
            if (Time.unscaledTime < _inputGuardUntil) return;

            bool backPressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                            || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (!backPressed) return;

            if (_confirmRoot != null && _confirmRoot.activeSelf)
            {
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                CloseConfirmModal();
                return;
            }

            if (_mode == SaveSlotMenuMode.CampfireSave || _mode == SaveSlotMenuMode.CampfireLoad)
            {
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                ShowCampfireHubInternal(playOpenSfx: false);
                return;
            }

            CloseAllInternal(playSfx: true, invokeClosedCallback: true);
        }

        // =========================================================================
        // Internal Screen Transitions & Slot Actions
        // =========================================================================

        private void ShowCampfireHubInternal(bool playOpenSfx)
        {
            EnsureEventSystem();
            _mode = SaveSlotMenuMode.CampfireHub;
            _inputGuardUntil = Time.unscaledTime + 0.16f;

            PauseGameplayIfNeeded();
            CloseConfirmModal();

            _overlayRoot.SetActive(true);
            _campfireRoot.SetActive(true);
            _slotsRoot.SetActive(false);

            string locName = _activeCampfire != null
                ? _activeCampfire.DisplayName
                : CheckpointManager.GetMapDisplayName(SceneManager.GetActiveScene().name);
            _campfireTitleText.text = $"LỬA TRẠI · {locName.ToUpperInvariant()}";

            int latest = SaveSystem.GetMostRecentSlotIndex();
            string saveHint = latest > 0
                ? $"Đã hồi đầy Sinh lực & Thể lực · Bản lưu gần nhất: Ô {latest}"
                : "Đã hồi đầy Sinh lực & Thể lực · Hãy chọn ô để lưu tiến trình";
            _campfireSubtitleText.text = saveHint;

            UiThemeConfig theme = UiThemeConfig.LoadOptional();
            if (_campfireIconImg != null)
            {
                Sprite fireSp = theme != null ? theme.pixel_campfire_lit : null;
                _campfireIconImg.sprite = fireSp;
                _campfireIconImg.enabled = fireSp != null;
            }

            bool anySave = SaveSystem.HasAnySave();
            _cfLoadBtn.interactable = anySave;
            Image loadImg = _cfLoadBtn.GetComponent<Image>();
            if (loadImg != null) loadImg.color = anySave ? ColBtnAmber : ColBtnDisabled;
            _cfLoadBtnText.text = anySave ? "Tải Tiến Trình (Chọn Ô)" : "Tải Tiến Trình (Chưa có ô lưu)";
            _cfLoadBtnText.color = anySave ? ColCream : ColMuted;

            if (playOpenSfx) GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Menu_Open);
            SetSelectedSafe(_cfSaveBtn != null ? _cfSaveBtn.gameObject : null);
        }

        private void ShowSlotsInternal(SaveSlotMenuMode targetMode, bool playOpenSfx)
        {
            EnsureEventSystem();
            _mode = targetMode;
            _inputGuardUntil = Time.unscaledTime + 0.16f;

            if (targetMode != SaveSlotMenuMode.MainMenuLoad)
            {
                PauseGameplayIfNeeded();
            }

            CloseConfirmModal();
            _overlayRoot.SetActive(true);
            _campfireRoot.SetActive(false);
            _slotsRoot.SetActive(true);

            bool isSaveMode = targetMode == SaveSlotMenuMode.CampfireSave;
            if (isSaveMode)
            {
                string cpName = _activeCampfire != null
                    ? _activeCampfire.DisplayName
                    : CheckpointManager.GetMapDisplayName(SceneManager.GetActiveScene().name);
                _slotsTitleText.text = "LƯU TIẾN TRÌNH · CHỌN Ô LƯU";
                _slotsSubtitleText.text = $"Vị trí hiện tại: {cpName} · Chọn ô trống để lưu mới hoặc ghi đè lên ô cũ";
                _slotsFooterHintText.text = "[ESC] Quay lại Menu Lửa Trại · Có thể quản lý độc lập tối đa 4 ô lưu";
                _slotsBackBtnText.text = "Quay Lại";
            }
            else if (targetMode == SaveSlotMenuMode.MainMenuLoad)
            {
                _slotsTitleText.text = "TIẾP TỤC HÀNH TRÌNH · CHỌN Ô LƯU";
                _slotsSubtitleText.text = "Chọn một ô đã lưu để vào game · Bạn có thể xóa các ô không còn dùng";
                _slotsFooterHintText.text = "[ESC] Quay lại Menu Chính · Dữ liệu mỗi ô được lưu riêng biệt";
                _slotsBackBtnText.text = "Quay Lại";
            }
            else
            {
                _slotsTitleText.text = "TẢI TIẾN TRÌNH · CHỌN Ô LƯU";
                _slotsSubtitleText.text = targetMode == SaveSlotMenuMode.EscLoad
                    ? "Chọn ô để tải lại tiến trình · (Lưu game mới vẫn thực hiện tại Lửa Trại)"
                    : "Chọn ô đã lưu để khôi phục toàn bộ nhân vật, nhiệm vụ và thời điểm lưu";
                _slotsFooterHintText.text = targetMode == SaveSlotMenuMode.CampfireLoad
                    ? "[ESC] Quay lại Menu Lửa Trại"
                    : "[ESC] Quay lại Menu Hệ Thống";
                _slotsBackBtnText.text = "Quay Lại";
            }

            RefreshAllSlotCards();

            if (playOpenSfx) GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Menu_Open);
            FocusBestSlotButton();
        }

        private void RefreshAllSlotCards()
        {
            SaveSlotSummary[] summaries = SaveSystem.GetAllSlotSummaries();
            bool isSaveMode = _mode == SaveSlotMenuMode.CampfireSave;

            for (int i = 0; i < SaveSystem.SlotCount && i < summaries.Length; i++)
            {
                SaveSlotSummary s = summaries[i];
                SlotCardUi ui = _slotCards[i];
                if (ui == null) continue;

                ui.badgeNumText.text = $"Ô {s.slotIndex}";

                if (s.hasData)
                {
                    ui.cardBg.sprite = s.isMostRecent ? _sprCardRecent : _sprCardNormal;
                    ui.cardBg.color = Color.white;
                    ui.badgeBg.sprite = s.isMostRecent ? _sprBadgeRecent : _sprBadgeNormal;
                    ui.badgeBg.color = Color.white;
                    ui.badgeTagText.text = s.isMostRecent ? "GẦN NHẤT" : (s.isActiveSlot ? "ĐANG CHƠI" : "ĐÃ LƯU");
                    ui.badgeTagText.color = s.isMostRecent ? ColGoldBright : ColSubText;

                    string swordLabel = s.hasSword ? "<color=#8EE0FF>Kiếm Cổ</color>" : "<color=#B8AFA2>Chưa có kiếm</color>";
                    ui.headlineText.text = $"{s.locationName}   <color=#F4D17A>·  Lv {s.level}</color>   ·   {swordLabel}";
                    ui.headlineText.color = ColCream;

                    ui.questText.text = $"Nhiệm vụ: {s.activeQuestTitle}";
                    ui.questText.color = ColSubText;

                    ui.metaText.text = $"Giờ game: {s.timeOfDayLabel}   ·   Lửa trại: {s.unlockedCheckpoints}/{CheckpointManager.Definitions.Length}   ·   Lưu lúc: {s.savedAtDisplay}";
                    ui.metaText.color = new Color(0.84f, 0.75f, 0.56f, 0.94f);

                    ui.primaryBtn.interactable = true;
                    if (isSaveMode)
                    {
                        ui.primaryBtnImg.color = ColBtnAmber;
                        ui.primaryBtnText.text = "Ghi Đè";
                        ui.primaryBtnText.color = ColCream;
                    }
                    else
                    {
                        ui.primaryBtnImg.color = ColBtnGreen;
                        ui.primaryBtnText.text = "Tải Ô";
                        ui.primaryBtnText.color = ColCream;
                    }

                    ui.deleteBtn.gameObject.SetActive(true);
                    ui.deleteBtn.interactable = true;
                }
                else
                {
                    ui.cardBg.sprite = _sprCardEmpty;
                    ui.cardBg.color = Color.white;
                    ui.badgeBg.sprite = _sprBadgeEmpty;
                    ui.badgeBg.color = Color.white;
                    ui.badgeTagText.text = "TRỐNG";
                    ui.badgeTagText.color = ColMuted;

                    ui.headlineText.text = "—  Ô Lưu Trống  —";
                    ui.headlineText.color = ColMuted;

                    ui.questText.text = isSaveMode
                        ? "Sẵn sàng lưu tiến trình hiện tại vào ô này."
                        : "Chưa có dữ liệu lưu trong ô này.";
                    ui.questText.color = new Color(0.62f, 0.58f, 0.52f, 0.85f);

                    ui.metaText.text = "Nghỉ tại Lửa Trại và chọn 'Lưu Tiến Trình' để tạo bản lưu";
                    ui.metaText.color = new Color(0.50f, 0.47f, 0.43f, 0.78f);

                    if (isSaveMode)
                    {
                        ui.primaryBtn.interactable = true;
                        ui.primaryBtnImg.color = ColBtnGold;
                        ui.primaryBtnText.text = "Lưu Mới";
                        ui.primaryBtnText.color = ColCream;
                    }
                    else
                    {
                        ui.primaryBtn.interactable = false;
                        ui.primaryBtnImg.color = ColBtnDisabled;
                        ui.primaryBtnText.text = "Trống";
                        ui.primaryBtnText.color = ColMuted;
                    }

                    ui.deleteBtn.gameObject.SetActive(false);
                }
            }
        }

        private void OnSlotPrimaryClicked(int slotIndex)
        {
            SaveSlotSummary summary = SaveSystem.GetSlotSummary(slotIndex);

            if (_mode == SaveSlotMenuMode.CampfireSave)
            {
                if (summary.hasData)
                {
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                    OpenConfirmModal(
                        $"GHI ĐÈ Ô LƯU {slotIndex}?",
                        $"Ô {slotIndex} đang lưu: {summary.locationName} (Lv {summary.level}, lúc {summary.savedAtDisplay}).\nBạn có chắc muốn ghi đè tiến trình hiện tại lên ô này?",
                        "Xác Nhận Ghi Đè",
                        ColBtnAmber,
                        () => ExecuteSaveToSlot(slotIndex));
                }
                else
                {
                    ExecuteSaveToSlot(slotIndex);
                }
                return;
            }

            // Load modes
            if (!summary.hasData)
            {
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                return;
            }

            if (_mode == SaveSlotMenuMode.MainMenuLoad)
            {
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                Action<int> callback = _onMainMenuSlotSelected;
                CloseAllInternal(playSfx: false, invokeClosedCallback: false);
                callback?.Invoke(slotIndex);
                return;
            }

            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
            OpenConfirmModal(
                $"TẢI DỮ LIỆU TỪ Ô {slotIndex}?",
                $"Khu vực: {summary.locationName} · Lv {summary.level}\n({summary.savedAtDisplay})\n\nTiến trình hiện tại chưa lưu tại lửa trại sẽ không được giữ lại.",
                "Tải Ô Này",
                ColBtnGreen,
                () => ExecuteLoadGameplaySlot(slotIndex));
        }

        private void OnSlotDeleteClicked(int slotIndex)
        {
            SaveSlotSummary summary = SaveSystem.GetSlotSummary(slotIndex);
            if (!summary.hasData) return;

            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
            OpenConfirmModal(
                $"XÓA VĨNH VIỄN Ô LƯU {slotIndex}?",
                $"Bạn có chắc muốn xóa bản lưu {summary.locationName} (Lv {summary.level}, lưu lúc {summary.savedAtDisplay})?\nThao tác này không thể hoàn tác.",
                "Xác Nhận Xóa",
                ColBtnDanger,
                () =>
                {
                    SaveSystem.DeleteSlot(slotIndex);
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Skill_Refund);
                    CloseConfirmModal();
                    RefreshAllSlotCards();
                    FocusBestSlotButton();
                    if (_mode != SaveSlotMenuMode.MainMenuLoad)
                    {
                        EscMenuHud.ShowToast($"Đã xóa dữ liệu Ô lưu {slotIndex}.", 2.0f);
                    }
                });
        }

        private void ExecuteSaveToSlot(int slotIndex)
        {
            CloseConfirmModal();
            PlayerProgressState stats = PlayerProgressState.Instance;
            if (_activeCampfire != null)
            {
                stats.UnlockCheckpoint(_activeCampfire.CheckpointId, setAsLast: true);
            }

            string sceneName = _activeCampfire != null ? _activeCampfire.SceneName : SceneManager.GetActiveScene().name;
            string locName = _activeCampfire != null ? _activeCampfire.DisplayName : CheckpointManager.GetMapDisplayName(sceneName);
            bool saved = SaveSystem.SaveToSlot(slotIndex, stats, sceneName, locName);

            if (saved)
            {
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Campfire_Save);
                RefreshAllSlotCards();
                EscMenuHud.ShowToast($"Đã lưu tiến trình vào Ô {slotIndex} ({locName})!", 2.5f);
            }
            else
            {
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                EscMenuHud.ShowToast($"Không thể lưu vào Ô {slotIndex}. Vui lòng thử lại!", 2.4f);
            }
        }

        private void ExecuteLoadGameplaySlot(int slotIndex)
        {
            CloseConfirmModal();
            CloseAllInternal(playSfx: false, invokeClosedCallback: false);
            GameSaveSystem.LoadSlotIntoGameplay(slotIndex, $"Đã tải tiến trình từ Ô {slotIndex}!");
        }

        private void OnSlotsBackClicked()
        {
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
            if (_mode == SaveSlotMenuMode.CampfireSave || _mode == SaveSlotMenuMode.CampfireLoad)
            {
                ShowCampfireHubInternal(playOpenSfx: false);
            }
            else
            {
                CloseAllInternal(playSfx: false, invokeClosedCallback: true);
            }
        }

        private void OpenConfirmModal(string title, string body, string okLabel, Color okTint, Action onConfirm)
        {
            _pendingConfirmAction = onConfirm;
            _confirmTitleText.text = title;
            _confirmBodyText.text = body;
            _confirmOkBtnText.text = okLabel;
            _confirmOkBtnImg.color = okTint;
            _confirmRoot.SetActive(true);
            SetSelectedSafe(_confirmCancelBtn != null ? _confirmCancelBtn.gameObject : _confirmOkBtn?.gameObject);
        }

        private void CloseConfirmModal()
        {
            _pendingConfirmAction = null;
            if (_confirmRoot != null) _confirmRoot.SetActive(false);
        }

        private void PauseGameplayIfNeeded()
        {
            if (GameSaveSystem.IsGameplayScene(SceneManager.GetActiveScene().name))
            {
                Time.timeScale = 0f;
                _pausedGameplayTime = true;
            }
        }

        private void CloseAllInternal(bool playSfx, bool invokeClosedCallback)
        {
            bool wasOpen = _mode != SaveSlotMenuMode.None;
            _mode = SaveSlotMenuMode.None;
            CloseConfirmModal();

            if (_campfireRoot != null) _campfireRoot.SetActive(false);
            if (_slotsRoot != null) _slotsRoot.SetActive(false);
            if (_overlayRoot != null) _overlayRoot.SetActive(false);

            if (_pausedGameplayTime)
            {
                _pausedGameplayTime = false;
                if (!EscMenuHud.IsMenuOpen)
                {
                    Time.timeScale = 1f;
                }
            }

            if (wasOpen)
            {
                _closedUntilUnscaledTime = Time.unscaledTime + 0.22f;
                if (playSfx) GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Menu_Close);
            }

            Action cb = _onClosedCallback;
            _onClosedCallback = null;
            _onMainMenuSlotSelected = null;
            if (invokeClosedCallback) cb?.Invoke();
        }

        private void FocusBestSlotButton()
        {
            for (int i = 0; i < _slotCards.Length; i++)
            {
                if (_slotCards[i]?.primaryBtn != null && _slotCards[i].primaryBtn.interactable)
                {
                    SetSelectedSafe(_slotCards[i].primaryBtn.gameObject);
                    return;
                }
            }
            SetSelectedSafe(_slotsBackBtn != null ? _slotsBackBtn.gameObject : null);
        }

        private static void SetSelectedSafe(GameObject go)
        {
            if (EventSystem.current == null || go == null || !go.activeInHierarchy) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(go);
        }

        private static void EnsureEventSystem()
        {
            EventSystem[] all = FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            EventSystem keep = null;
            if (all != null && all.Length > 0)
            {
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
                GameObject go = new GameObject("EventSystem");
                keep = go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
                DontDestroyOnLoad(go);
            }
            else if (keep.GetComponent<InputSystemUIInputModule>() == null)
            {
                BaseInputModule legacy = keep.GetComponent<BaseInputModule>();
                if (legacy != null) Destroy(legacy);
                keep.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        // =========================================================================
        // UI Construction (uGUI 1920x1080 reference, CrispUiText + Roboto)
        // =========================================================================

        private void EnsureBuilt()
        {
            if (_overlayRoot != null) return;

            GameObject canvasGo = new GameObject("SaveSlotMenu_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 115;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _sprPanelMain    = CreateOwnedPlaque(1020, 704, ColPanelFill, ColBorderMid, ColGoldTrim);
            _sprPanelCompact = CreateOwnedPlaque(580,  486, ColPanelFill, ColBorderMid, ColGoldTrim);
            _sprCardNormal   = CreateOwnedPlaque(956,  114, ColCardFill,  new Color(0.42f, 0.30f, 0.17f, 1f), new Color(0.76f, 0.60f, 0.32f, 0.95f));
            _sprCardRecent   = CreateOwnedPlaque(956,  114, ColCardActive,new Color(0.62f, 0.44f, 0.19f, 1f), new Color(1.00f, 0.86f, 0.44f, 1.00f));
            _sprCardEmpty    = CreateOwnedPlaque(956,  114, ColCardEmpty, new Color(0.26f, 0.22f, 0.19f, 0.90f), new Color(0.44f, 0.38f, 0.31f, 0.72f));
            _sprBadgeRecent  = CreateOwnedPlaque(104,   78, ColBtnGold,   new Color(0.76f, 0.56f, 0.22f, 1f), new Color(1.00f, 0.90f, 0.54f, 1.00f));
            _sprBadgeNormal  = CreateOwnedPlaque(104,   78, new Color(0.24f, 0.17f, 0.11f, 1f), new Color(0.48f, 0.34f, 0.19f, 1f), new Color(0.84f, 0.67f, 0.35f, 0.95f));
            _sprBadgeEmpty   = CreateOwnedPlaque(104,   78, new Color(0.14f, 0.12f, 0.11f, 0.95f), new Color(0.28f, 0.24f, 0.21f, 0.90f), new Color(0.46f, 0.40f, 0.34f, 0.72f));
            _sprButton       = CreateOwnedPlaque(280,   52, Color.white,  new Color(0.68f, 0.54f, 0.34f, 0.92f), new Color(1.00f, 0.90f, 0.62f, 0.95f));
            _sprConfirm      = CreateOwnedPlaque(580,  286, ColPanelFill, ColBorderMid, ColGoldBright);

            _overlayRoot = new GameObject("SaveSlotMenu_Backdrop", typeof(RectTransform));
            _overlayRoot.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)_overlayRoot.transform, 0f, 0f, 0f, 0f);
            Image bgImg = _overlayRoot.AddComponent<Image>();
            bgImg.color = ColBackdrop;
            bgImg.raycastTarget = true;

            BuildCampfireHubPanel(_overlayRoot.transform);
            BuildSlotsPickerPanel(_overlayRoot.transform);
            BuildConfirmModal(_overlayRoot.transform);

            _campfireRoot.SetActive(false);
            _slotsRoot.SetActive(false);
            _confirmRoot.SetActive(false);
            _overlayRoot.SetActive(false);
        }

        private void BuildCampfireHubPanel(Transform parent)
        {
            Font displayFont = GameFontProvider.DisplayFont;
            Font boldFont = GameFontProvider.UiBoldFont;
            Font bodyFont = GameFontProvider.UiBodyFont;

            _campfireRoot = new GameObject("CampfireHub_Panel", typeof(RectTransform));
            _campfireRoot.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)_campfireRoot.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(580f, 486f);

            Image panelBg = _campfireRoot.AddComponent<Image>();
            panelBg.sprite = _sprPanelCompact;
            panelBg.color = Color.white;

            // Campfire pixel icon (centered top, native 64x64 crisp scale)
            GameObject iconGo = new GameObject("CampfireIcon", typeof(RectTransform));
            iconGo.transform.SetParent(_campfireRoot.transform, false);
            RectTransform irt = (RectTransform)iconGo.transform;
            irt.anchorMin = new Vector2(0.5f, 1f);
            irt.anchorMax = new Vector2(0.5f, 1f);
            irt.pivot = new Vector2(0.5f, 1f);
            irt.anchoredPosition = new Vector2(0f, -16f);
            irt.sizeDelta = new Vector2(64f, 64f);
            _campfireIconImg = iconGo.AddComponent<Image>();
            _campfireIconImg.preserveAspect = true;
            _campfireIconImg.raycastTarget = false;

            _campfireTitleText = CreateLabel(_campfireRoot.transform, "Title", displayFont, 27,
                new Vector2(28f, -84f), new Vector2(524f, 36f), TextAnchor.MiddleCenter, ColGoldBright);
            _campfireSubtitleText = CreateLabel(_campfireRoot.transform, "Subtitle", bodyFont, 16,
                new Vector2(28f, -122f), new Vector2(524f, 28f), TextAnchor.MiddleCenter, ColHealGreen);

            // Subtle gold divider
            CreateDivider(_campfireRoot.transform, 40f, -160f, 500f);

            _cfSaveBtn = CreateStyledButton(_campfireRoot.transform, "Btn_Save", _sprButton, ColBtnGold,
                new Vector2(60f, -182f), new Vector2(460f, 58f), boldFont, 20, ColCream,
                "Lưu Tiến Trình (Chọn Ô)", out _, () =>
                {
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                    ShowSlotsInternal(SaveSlotMenuMode.CampfireSave, playOpenSfx: false);
                });

            _cfLoadBtn = CreateStyledButton(_campfireRoot.transform, "Btn_Load", _sprButton, ColBtnAmber,
                new Vector2(60f, -252f), new Vector2(460f, 58f), boldFont, 20, ColCream,
                "Tải Tiến Trình (Chọn Ô)", out _cfLoadBtnText, () =>
                {
                    if (!SaveSystem.HasAnySave())
                    {
                        GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                        return;
                    }
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                    ShowSlotsInternal(SaveSlotMenuMode.CampfireLoad, playOpenSfx: false);
                });

            _cfMapBtn = CreateStyledButton(_campfireRoot.transform, "Btn_MapTeleport", _sprButton, ColBtnGreen,
                new Vector2(60f, -322f), new Vector2(460f, 58f), boldFont, 20, ColCream,
                "Bản Đồ & Dịch Chuyển", out _, () =>
                {
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                    CloseAllInternal(playSfx: false, invokeClosedCallback: false);
                    EscMenuHud.OpenToTab(EscMenuTab.Map);
                });

            _cfCloseBtn = CreateStyledButton(_campfireRoot.transform, "Btn_Close", _sprButton, ColBtnDark,
                new Vector2(60f, -394f), new Vector2(460f, 52f), boldFont, 18, ColSubText,
                "Rời Khỏi Lửa Trại [ESC]", out _, () => CloseAllInternal(playSfx: true, invokeClosedCallback: true));
        }

        private void BuildSlotsPickerPanel(Transform parent)
        {
            Font displayFont = GameFontProvider.DisplayFont;
            Font boldFont = GameFontProvider.UiBoldFont;
            Font bodyFont = GameFontProvider.UiBodyFont;

            _slotsRoot = new GameObject("SlotsPicker_Panel", typeof(RectTransform));
            _slotsRoot.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)_slotsRoot.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1020f, 704f);

            Image panelBg = _slotsRoot.AddComponent<Image>();
            panelBg.sprite = _sprPanelMain;
            panelBg.color = Color.white;

            _slotsTitleText = CreateLabel(_slotsRoot.transform, "SlotsTitle", displayFont, 30,
                new Vector2(36f, -22f), new Vector2(948f, 38f), TextAnchor.MiddleLeft, ColGoldBright);
            _slotsSubtitleText = CreateLabel(_slotsRoot.transform, "SlotsSubtitle", bodyFont, 16,
                new Vector2(36f, -62f), new Vector2(948f, 26f), TextAnchor.MiddleLeft, ColSubText);
            CreateDivider(_slotsRoot.transform, 32f, -96f, 956f);

            // 4 stacked slot cards (y = -112, -238, -364, -490)
            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                int slotNum = i + 1;
                float cardY = -112f - i * 126f;

                GameObject cardGo = new GameObject($"SaveSlotCard_{slotNum}", typeof(RectTransform));
                cardGo.transform.SetParent(_slotsRoot.transform, false);
                PlaceTopLeft((RectTransform)cardGo.transform, 32f, cardY, 956f, 114f);

                Image cardImg = cardGo.AddComponent<Image>();
                cardImg.sprite = _sprCardNormal;
                cardImg.color = Color.white;

                // Left Slot Badge
                GameObject badgeGo = new GameObject("Badge", typeof(RectTransform));
                badgeGo.transform.SetParent(cardGo.transform, false);
                PlaceTopLeft((RectTransform)badgeGo.transform, 18f, -18f, 104f, 78f);
                Image badgeImg = badgeGo.AddComponent<Image>();
                badgeImg.sprite = _sprBadgeNormal;
                badgeImg.color = Color.white;
                badgeImg.raycastTarget = false;

                Text numTxt = CreateLabel(badgeGo.transform, "SlotNum", displayFont, 26,
                    new Vector2(4f, -8f), new Vector2(96f, 36f), TextAnchor.MiddleCenter, ColGoldBright);
                Text tagTxt = CreateLabel(badgeGo.transform, "SlotTag", boldFont, 12,
                    new Vector2(4f, -48f), new Vector2(96f, 22f), TextAnchor.MiddleCenter, ColCream);

                // Center Metadata (3 crisp rows)
                Text headTxt = CreateLabel(cardGo.transform, "Headline", boldFont, 21,
                    new Vector2(140f, -14f), new Vector2(560f, 30f), TextAnchor.MiddleLeft, ColCream);
                headTxt.supportRichText = true;

                Text questTxt = CreateLabel(cardGo.transform, "QuestLine", bodyFont, 16,
                    new Vector2(140f, -48f), new Vector2(560f, 26f), TextAnchor.MiddleLeft, ColSubText);

                Text metaTxt = CreateLabel(cardGo.transform, "MetaLine", bodyFont, 14,
                    new Vector2(140f, -78f), new Vector2(560f, 22f), TextAnchor.MiddleLeft, ColMuted);

                // Right Action Buttons
                Button pBtn = CreateStyledButton(cardGo.transform, "Btn_Primary", _sprButton, ColBtnGold,
                    new Vector2(710f, -33f), new Vector2(138f, 48f), boldFont, 18, ColCream,
                    "Lưu Mới", out Text pTxt, () => OnSlotPrimaryClicked(slotNum));

                Button dBtn = CreateStyledButton(cardGo.transform, "Btn_Delete", _sprButton, ColBtnDanger,
                    new Vector2(858f, -33f), new Vector2(78f, 48f), boldFont, 16, ColCream,
                    "Xóa", out _, () => OnSlotDeleteClicked(slotNum));

                _slotCards[i] = new SlotCardUi
                {
                    slotIndex = slotNum,
                    cardBg = cardImg,
                    badgeBg = badgeImg,
                    badgeNumText = numTxt,
                    badgeTagText = tagTxt,
                    headlineText = headTxt,
                    questText = questTxt,
                    metaText = metaTxt,
                    primaryBtn = pBtn,
                    primaryBtnImg = pBtn.GetComponent<Image>(),
                    primaryBtnText = pTxt,
                    deleteBtn = dBtn
                };
            }

            CreateDivider(_slotsRoot.transform, 32f, -622f, 956f);

            _slotsFooterHintText = CreateLabel(_slotsRoot.transform, "FooterHint", bodyFont, 15,
                new Vector2(36f, -640f), new Vector2(640f, 36f), TextAnchor.MiddleLeft, ColMuted);

            _slotsBackBtn = CreateStyledButton(_slotsRoot.transform, "Btn_Back", _sprButton, ColBtnDark,
                new Vector2(806f, -636f), new Vector2(182f, 46f), boldFont, 18, ColCream,
                "Quay Lại", out _slotsBackBtnText, OnSlotsBackClicked);
        }

        private void BuildConfirmModal(Transform parent)
        {
            Font displayFont = GameFontProvider.DisplayFont;
            Font boldFont = GameFontProvider.UiBoldFont;
            Font bodyFont = GameFontProvider.UiBodyFont;

            _confirmRoot = new GameObject("SaveSlotConfirm_Backdrop", typeof(RectTransform));
            _confirmRoot.transform.SetParent(parent, false);
            Stretch((RectTransform)_confirmRoot.transform, 0f, 0f, 0f, 0f);
            Image dim = _confirmRoot.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.01f, 0.01f, 0.64f);
            dim.raycastTarget = true;

            GameObject box = new GameObject("Confirm_Box", typeof(RectTransform));
            box.transform.SetParent(_confirmRoot.transform, false);
            RectTransform brt = (RectTransform)box.transform;
            brt.anchorMin = new Vector2(0.5f, 0.5f);
            brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(580f, 286f);
            Image bImg = box.AddComponent<Image>();
            bImg.sprite = _sprConfirm;
            bImg.color = Color.white;

            _confirmTitleText = CreateLabel(box.transform, "ConfirmTitle", displayFont, 24,
                new Vector2(28f, -24f), new Vector2(524f, 34f), TextAnchor.MiddleCenter, ColGoldBright);
            CreateDivider(box.transform, 42f, -66f, 496f);

            _confirmBodyText = CreateLabel(box.transform, "ConfirmBody", bodyFont, 18,
                new Vector2(36f, -82f), new Vector2(508f, 114f), TextAnchor.MiddleCenter, ColCream);
            _confirmBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _confirmBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _confirmBodyText.lineSpacing = 1.28f;

            _confirmCancelBtn = CreateStyledButton(box.transform, "Btn_Cancel", _sprButton, ColBtnDark,
                new Vector2(68f, -214f), new Vector2(204f, 48f), boldFont, 18, ColCream,
                "Hủy Bỏ", out _, () =>
                {
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                    CloseConfirmModal();
                    FocusBestSlotButton();
                });

            _confirmOkBtn = CreateStyledButton(box.transform, "Btn_Confirm", _sprButton, ColBtnAmber,
                new Vector2(308f, -214f), new Vector2(204f, 48f), boldFont, 18, ColCream,
                "Xác Nhận", out _confirmOkBtnText, () =>
                {
                    Action act = _pendingConfirmAction;
                    CloseConfirmModal();
                    act?.Invoke();
                });
            _confirmOkBtnImg = _confirmOkBtn.GetComponent<Image>();
        }

        // =========================================================================
        // UI Widget Builders
        // =========================================================================

        private static Button CreateStyledButton(
            Transform parent, string name, Sprite bgSprite, Color normalTint,
            Vector2 posTopLeft, Vector2 size, Font font, int fontSize, Color textColor,
            string label, out Text labelOut, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)go.transform, posTopLeft.x, posTopLeft.y, size.x, size.y);

            Image img = go.AddComponent<Image>();
            img.sprite = bgSprite;
            img.color = normalTint;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.16f, 1.12f, 1.04f, 1f);
            cb.selectedColor = new Color(1.18f, 1.13f, 1.02f, 1f);
            cb.pressedColor = new Color(0.84f, 0.80f, 0.74f, 1f);
            cb.disabledColor = new Color(0.70f, 0.68f, 0.65f, 0.75f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.onClick.AddListener(onClick);

            GameObject lblGo = new GameObject("Label", typeof(RectTransform));
            lblGo.transform.SetParent(go.transform, false);
            Stretch((RectTransform)lblGo.transform, 8f, 2f, -8f, -2f);

            CrispUiText txt = lblGo.AddComponent<CrispUiText>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Normal;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = textColor;
            txt.text = label;
            txt.raycastTarget = false;

            Shadow sh = lblGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0.04f, 0.03f, 0.02f, 0.92f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);

            labelOut = txt;
            return btn;
        }

        private static Text CreateLabel(Transform parent, string name, Font font, int fontSize, Vector2 posTopLeft, Vector2 size, TextAnchor align, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)go.transform, posTopLeft.x, posTopLeft.y, size.x, size.y);

            CrispUiText t = go.AddComponent<CrispUiText>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Normal;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.04f, 0.02f, 0.02f, 0.90f);
            sh.effectDistance = new Vector2(1.3f, -1.3f);
            return t;
        }

        private static void CreateDivider(Transform parent, float x, float y, float width)
        {
            GameObject div = new GameObject("Divider", typeof(RectTransform));
            div.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)div.transform, x, y, width, 2f);
            Image img = div.AddComponent<Image>();
            img.color = new Color(0.84f, 0.67f, 0.34f, 0.42f);
            img.raycastTarget = false;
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

        private Sprite CreateOwnedPlaque(int w, int h, Color fill, Color midBorder, Color goldTrim)
        {
            int tw = Mathf.Max(32, w / 4);
            int th = Mathf.Max(16, h / 4);
            Texture2D tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color outerDark = new Color(0.04f, 0.03f, 0.03f, 1f);
            Color[] cols = new Color[tw * th];
            for (int y = 0; y < th; y++)
            {
                for (int x = 0; x < tw; x++)
                {
                    bool corner = (x == 0 || x == tw - 1) && (y == 0 || y == th - 1);
                    if (corner) { cols[y * tw + x] = Color.clear; continue; }

                    int dx = Mathf.Min(x, tw - 1 - x);
                    int dy = Mathf.Min(y, th - 1 - y);
                    int d = Mathf.Min(dx, dy);

                    if (d == 0) cols[y * tw + x] = outerDark;
                    else if (d == 1) cols[y * tw + x] = goldTrim;
                    else if (d == 2) cols[y * tw + x] = midBorder;
                    else
                    {
                        float grad = (float)y / th;
                        cols[y * tw + x] = Color.Lerp(fill * 0.90f, fill * 1.10f, grad);
                    }
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 100f);
            _ownedSprites.Add(sp);
            return sp;
        }
    }
}
