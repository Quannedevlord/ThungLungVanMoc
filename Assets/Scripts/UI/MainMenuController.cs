using System.Collections;
using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.UI
{
    public enum MainMenuScreenState
    {
        Main = 0,
        Settings = 1,
        ConfirmNewGame = 2
    }

    /// <summary>
    /// Controller for the Main Menu scene (Assets/Scenes/MainMenu.unity).
    /// Manages screen stack (Main -> Settings [Audio/Display/Gameplay tabs] / Confirm New Game),
    /// keyboard &amp; gamepad focus trapping, live GameSettingsManager bindings, smooth scene fade transitions,
    /// and gentle ambient drifting pollen motes over BG game.png.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Root Canvas Groups & Panels")]
        [SerializeField] private CanvasGroup mainColumnGroup;
        [SerializeField] private GameObject modalBackdrop;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject confirmNewGamePanel;
        [SerializeField] private CanvasGroup fadeCurtainGroup;

        [Header("Main Menu Buttons")]
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Text continueSubLabel;
        [SerializeField] private UnityEngine.UI.Button newGameButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;

        [Header("Confirm New Game Dialog")]
        [SerializeField] private UnityEngine.UI.Button confirmStartButton;
        [SerializeField] private UnityEngine.UI.Button confirmCancelButton;

        [Header("Settings Tabs")]
        [SerializeField] private UnityEngine.UI.Button tabAudioButton;
        [SerializeField] private UnityEngine.UI.Button tabDisplayButton;
        [SerializeField] private UnityEngine.UI.Button tabGameplayButton;
        [SerializeField] private GameObject tabAudioPage;
        [SerializeField] private GameObject tabDisplayPage;
        [SerializeField] private GameObject tabGameplayPage;
        [SerializeField] private Sprite tabActiveSprite;
        [SerializeField] private Sprite tabInactiveSprite;

        [Header("Settings — Audio Controls")]
        [SerializeField] private UnityEngine.UI.Slider masterVolumeSlider;
        [SerializeField] private UnityEngine.UI.Text masterVolumeValueText;
        [SerializeField] private UnityEngine.UI.Slider bgmVolumeSlider;
        [SerializeField] private UnityEngine.UI.Text bgmVolumeValueText;
        [SerializeField] private UnityEngine.UI.Slider sfxVolumeSlider;
        [SerializeField] private UnityEngine.UI.Text sfxVolumeValueText;
        [SerializeField] private UnityEngine.UI.Toggle masterMuteToggle;
        [SerializeField] private UnityEngine.UI.Toggle muteUnfocusedToggle;

        [Header("Settings — Display Controls")]
        [SerializeField] private UnityEngine.UI.Button displayModePrevButton;
        [SerializeField] private UnityEngine.UI.Button displayModeNextButton;
        [SerializeField] private UnityEngine.UI.Text displayModeValueText;
        [SerializeField] private UnityEngine.UI.Button resolutionPrevButton;
        [SerializeField] private UnityEngine.UI.Button resolutionNextButton;
        [SerializeField] private UnityEngine.UI.Text resolutionValueText;
        [SerializeField] private UnityEngine.UI.Toggle vsyncToggle;
        [SerializeField] private UnityEngine.UI.Button fpsPrevButton;
        [SerializeField] private UnityEngine.UI.Button fpsNextButton;
        [SerializeField] private UnityEngine.UI.Text fpsValueText;
        [SerializeField] private UnityEngine.UI.Button qualityPrevButton;
        [SerializeField] private UnityEngine.UI.Button qualityNextButton;
        [SerializeField] private UnityEngine.UI.Text qualityValueText;

        [Header("Settings — Gameplay Controls")]
        [SerializeField] private UnityEngine.UI.Button shakePrevButton;
        [SerializeField] private UnityEngine.UI.Button shakeNextButton;
        [SerializeField] private UnityEngine.UI.Text shakeValueText;
        [SerializeField] private UnityEngine.UI.Toggle damageNumbersToggle;
        [SerializeField] private UnityEngine.UI.Toggle clockHudToggle;

        [Header("Settings — Footer")]
        [SerializeField] private UnityEngine.UI.Button resetDefaultsButton;
        [SerializeField] private UnityEngine.UI.Button closeSettingsButton;

        [Header("Ambient Background Polish")]
        [SerializeField] private RectTransform backgroundArtRect;
        [SerializeField] private RectTransform motesContainer;

        public MainMenuScreenState CurrentState { get; private set; } = MainMenuScreenState.Main;
        public int ActiveSettingsTab { get; private set; } = 0;

        private bool _suppressUiEvents;
        private bool _isTransitioning;
        private float _lastSfxPreviewTime = -10f;
        private MainMenuVideoBackground _videoBg;

        private struct FloatingMote
        {
            public RectTransform rt;
            public UnityEngine.UI.Image img;
            public Vector2 pos;
            public Vector2 vel;
            public float phase;
            public float baseAlpha;
        }
        private FloatingMote[] _motes;

        private void Awake()
        {
            GameSettingsManager.EnsureInitialized();
            WireAllListeners();
        }

        private void Start()
        {
            Time.timeScale = 1f;
            _videoBg = GetComponentInChildren<MainMenuVideoBackground>(true);
            RefreshContinueButton();
            SyncSettingsUiFromManager();
            ShowMain(playSound: false);
            BuildAmbientMotes();

            if (fadeCurtainGroup != null)
            {
                StartCoroutine(FadeRoutine(1f, 0f, 0.45f));
            }
        }

        private void Update()
        {
            UpdateAmbientMotion();
            HandleBackAndFocusRecovery();
        }

        private void WireAllListeners()
        {
            if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
            if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGameClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);

            if (confirmStartButton != null) confirmStartButton.onClick.AddListener(StartFreshAdventure);
            if (confirmCancelButton != null) confirmCancelButton.onClick.AddListener(CloseOverlays);

            if (tabAudioButton != null) tabAudioButton.onClick.AddListener(() => ShowSettingsTab(0));
            if (tabDisplayButton != null) tabDisplayButton.onClick.AddListener(() => ShowSettingsTab(1));
            if (tabGameplayButton != null) tabGameplayButton.onClick.AddListener(() => ShowSettingsTab(2));

            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(OnAudioSliderChanged);
            if (bgmVolumeSlider != null) bgmVolumeSlider.onValueChanged.AddListener(OnAudioSliderChanged);
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(OnSfxSliderChanged);
            if (masterMuteToggle != null) masterMuteToggle.onValueChanged.AddListener(OnAudioToggleChanged);
            if (muteUnfocusedToggle != null) muteUnfocusedToggle.onValueChanged.AddListener(OnAudioToggleChanged);

            if (displayModePrevButton != null) displayModePrevButton.onClick.AddListener(() => StepDisplayMode(-1));
            if (displayModeNextButton != null) displayModeNextButton.onClick.AddListener(() => StepDisplayMode(1));
            if (resolutionPrevButton != null) resolutionPrevButton.onClick.AddListener(() => StepResolution(-1));
            if (resolutionNextButton != null) resolutionNextButton.onClick.AddListener(() => StepResolution(1));
            if (vsyncToggle != null) vsyncToggle.onValueChanged.AddListener(OnVSyncToggleChanged);
            if (fpsPrevButton != null) fpsPrevButton.onClick.AddListener(() => StepFpsLimit(-1));
            if (fpsNextButton != null) fpsNextButton.onClick.AddListener(() => StepFpsLimit(1));
            if (qualityPrevButton != null) qualityPrevButton.onClick.AddListener(() => StepQuality(-1));
            if (qualityNextButton != null) qualityNextButton.onClick.AddListener(() => StepQuality(1));

            if (shakePrevButton != null) shakePrevButton.onClick.AddListener(() => StepScreenShake(-1));
            if (shakeNextButton != null) shakeNextButton.onClick.AddListener(() => StepScreenShake(1));
            if (damageNumbersToggle != null) damageNumbersToggle.onValueChanged.AddListener(OnGameplayToggleChanged);
            if (clockHudToggle != null) clockHudToggle.onValueChanged.AddListener(OnGameplayToggleChanged);

            if (resetDefaultsButton != null) resetDefaultsButton.onClick.AddListener(OnResetDefaultsClicked);
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(CloseOverlays);
        }

        // =========================================================================
        // Public Screen Stack API (also callable by tests & script eval)
        // =========================================================================

        public void RefreshContinueButton()
        {
            SaveSlotSummary[] slots = SaveSystem.GetAllSlotSummaries();
            int usedCount = 0;
            SaveSlotSummary latest = null;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].hasData)
                {
                    usedCount++;
                    if (slots[i].isMostRecent || latest == null) latest = slots[i];
                }
            }
            bool hasSave = usedCount > 0 && latest != null;

            if (continueButton != null)
            {
                continueButton.interactable = hasSave;
                MenuButtonStyleFX fx = continueButton.GetComponent<MenuButtonStyleFX>();
                if (fx != null) fx.RefreshVisuals();
            }

            if (continueSubLabel != null)
            {
                if (hasSave)
                {
                    string swordTag = latest.hasSword ? "Kiếm Cổ" : "Chưa có kiếm";
                    continueSubLabel.text = $"Ô {latest.slotIndex}: {latest.locationName} · Lv {latest.level} · {swordTag} ({usedCount}/{SaveSystem.SlotCount} ô)";
                }
                else
                {
                    continueSubLabel.text = "Chưa có dữ liệu lưu";
                }
            }
        }

        public void ShowMain(bool playSound = false)
        {
            CurrentState = MainMenuScreenState.Main;
            if (modalBackdrop != null) modalBackdrop.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);

            if (mainColumnGroup != null)
            {
                mainColumnGroup.alpha = 1f;
                mainColumnGroup.interactable = true;
                mainColumnGroup.blocksRaycasts = true;
            }

            if (playSound) GameAudioManager.Instance?.PlayUiBack();

            GameObject defaultFocus = (continueButton != null && continueButton.interactable)
                ? continueButton.gameObject
                : (newGameButton != null ? newGameButton.gameObject : null);
            SetSelectedSafe(defaultFocus);
        }

        public void ShowSettings(int tabIndex = 0)
        {
            if (_isTransitioning) return;
            CurrentState = MainMenuScreenState.Settings;
            SyncSettingsUiFromManager();

            if (mainColumnGroup != null)
            {
                mainColumnGroup.alpha = 0.14f;
                mainColumnGroup.interactable = false;
                mainColumnGroup.blocksRaycasts = false;
            }
            if (modalBackdrop != null) modalBackdrop.SetActive(true);
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);

            ShowSettingsTab(tabIndex);
        }

        public void ShowSettingsTab(int tabIndex)
        {
            ActiveSettingsTab = Mathf.Clamp(tabIndex, 0, 2);
            if (tabAudioPage != null) tabAudioPage.SetActive(ActiveSettingsTab == 0);
            if (tabDisplayPage != null) tabDisplayPage.SetActive(ActiveSettingsTab == 1);
            if (tabGameplayPage != null) tabGameplayPage.SetActive(ActiveSettingsTab == 2);

            UpdateTabVisual(tabAudioButton, ActiveSettingsTab == 0);
            UpdateTabVisual(tabDisplayButton, ActiveSettingsTab == 1);
            UpdateTabVisual(tabGameplayButton, ActiveSettingsTab == 2);

            GameObject focusTarget = ActiveSettingsTab switch
            {
                0 => masterVolumeSlider != null ? masterVolumeSlider.gameObject : closeSettingsButton?.gameObject,
                1 => displayModeNextButton != null ? displayModeNextButton.gameObject : closeSettingsButton?.gameObject,
                _ => shakeNextButton != null ? shakeNextButton.gameObject : closeSettingsButton?.gameObject
            };
            SetSelectedSafe(focusTarget);
        }

        public void ShowConfirmNewGame()
        {
            if (_isTransitioning) return;
            CurrentState = MainMenuScreenState.ConfirmNewGame;
            if (mainColumnGroup != null)
            {
                mainColumnGroup.alpha = 0.35f;
                mainColumnGroup.interactable = false;
                mainColumnGroup.blocksRaycasts = false;
            }
            if (modalBackdrop != null) modalBackdrop.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(true);

            SetSelectedSafe(confirmStartButton != null ? confirmStartButton.gameObject : confirmCancelButton?.gameObject);
        }

        public void CloseOverlays()
        {
            MainMenuScreenState previous = CurrentState;
            GameSettingsManager.Save();
            ShowMain(playSound: false);

            if (previous == MainMenuScreenState.Settings && settingsButton != null)
                SetSelectedSafe(settingsButton.gameObject);
            else if (previous == MainMenuScreenState.ConfirmNewGame && newGameButton != null)
                SetSelectedSafe(newGameButton.gameObject);
        }

        // =========================================================================
        // Primary Menu Actions
        // =========================================================================

        public void OnContinueClicked()
        {
            if (_isTransitioning) return;
            if (!SaveSystem.HasAnySave())
            {
                RefreshContinueButton();
                return;
            }

            if (mainColumnGroup != null)
            {
                mainColumnGroup.alpha = 0f;
                mainColumnGroup.interactable = false;
                mainColumnGroup.blocksRaycasts = false;
            }

            SaveSlotMenuHud.OpenSlotPicker(
                SaveSlotMenuMode.MainMenuLoad,
                onMainMenuSlotSelected: OnMainMenuSlotChosen,
                onClosed: OnSaveSlotOverlayClosed);
        }

        private void OnMainMenuSlotChosen(int slotIndex)
        {
            if (_isTransitioning) return;
            if (!GameSaveSystem.PrepareLoadSlotState(slotIndex, out string targetScene))
            {
                OnSaveSlotOverlayClosed();
                return;
            }
            StartCoroutine(TransitionToSceneRoutine(targetScene));
        }

        private void OnSaveSlotOverlayClosed()
        {
            RefreshContinueButton();
            ShowMain(playSound: false);
        }

        public void OnNewGameClicked()
        {
            if (_isTransitioning) return;
            // With 4 independent save slots, New Game starts cleanly without deleting any existing slot!
            StartFreshAdventure();
        }

        public void StartFreshAdventure()
        {
            if (_isTransitioning) return;
            GameSaveSystem.PrepareNewGameState();
            StartCoroutine(TransitionToSceneRoutine(GameSaveSystem.FirstGameplayScene));
        }

        public void OnSettingsClicked()
        {
            ShowSettings(0);
        }

        public void OnQuitClicked()
        {
            if (_isTransitioning) return;
            GameSettingsManager.Save();
            StartCoroutine(QuitRoutine());
        }

        // =========================================================================
        // Settings Bindings (Real-Time)
        // =========================================================================

        public void SyncSettingsUiFromManager()
        {
            _suppressUiEvents = true;

            if (masterVolumeSlider != null) masterVolumeSlider.value = GameSettingsManager.MasterVolume;
            if (bgmVolumeSlider != null) bgmVolumeSlider.value = GameSettingsManager.BgmVolume;
            if (sfxVolumeSlider != null) sfxVolumeSlider.value = GameSettingsManager.SfxVolume;
            if (masterMuteToggle != null) masterMuteToggle.isOn = GameSettingsManager.MasterMuted;
            if (muteUnfocusedToggle != null) muteUnfocusedToggle.isOn = GameSettingsManager.MuteWhenUnfocused;

            if (vsyncToggle != null) vsyncToggle.isOn = GameSettingsManager.VSyncEnabled;
            if (damageNumbersToggle != null) damageNumbersToggle.isOn = GameSettingsManager.ShowDamageNumbers;
            if (clockHudToggle != null) clockHudToggle.isOn = GameSettingsManager.ShowClockHud;

            UpdateSettingsReadouts();
            _suppressUiEvents = false;
        }

        private void UpdateSettingsReadouts()
        {
            if (masterVolumeValueText != null)
                masterVolumeValueText.text = GameSettingsManager.MasterMuted
                    ? "Tắt"
                    : $"{Mathf.RoundToInt(GameSettingsManager.MasterVolume * 100f)}%";
            if (bgmVolumeValueText != null)
                bgmVolumeValueText.text = $"{Mathf.RoundToInt(GameSettingsManager.BgmVolume * 100f)}%";
            if (sfxVolumeValueText != null)
                sfxVolumeValueText.text = $"{Mathf.RoundToInt(GameSettingsManager.SfxVolume * 100f)}%";

            if (displayModeValueText != null)
                displayModeValueText.text = GameSettingsManager.DisplayModeLabels[(int)GameSettingsManager.DisplayMode];
            if (resolutionValueText != null)
                resolutionValueText.text = GameSettingsManager.GetResolutionLabel(GameSettingsManager.ResolutionIndex);

            bool vsync = GameSettingsManager.VSyncEnabled;
            if (fpsValueText != null)
                fpsValueText.text = vsync ? "Theo V-Sync" : GameSettingsManager.FpsLabels[GameSettingsManager.FpsLimitIndex];
            if (fpsPrevButton != null) fpsPrevButton.interactable = !vsync;
            if (fpsNextButton != null) fpsNextButton.interactable = !vsync;

            if (qualityValueText != null)
                qualityValueText.text = GameSettingsManager.QualityLabels[GameSettingsManager.QualityIndex];

            if (shakeValueText != null)
                shakeValueText.text = GameSettingsManager.ShakeLabels[GameSettingsManager.ScreenShakeLevel];
        }

        private void OnAudioSliderChanged(float _)
        {
            if (_suppressUiEvents) return;
            PushAudioSettings();
        }

        private void OnSfxSliderChanged(float _)
        {
            if (_suppressUiEvents) return;
            PushAudioSettings();
            if (Time.unscaledTime - _lastSfxPreviewTime > 0.18f)
            {
                _lastSfxPreviewTime = Time.unscaledTime;
                GameAudioManager.Instance?.PlayUiHover();
            }
        }

        private void OnAudioToggleChanged(bool _)
        {
            if (_suppressUiEvents) return;
            GameAudioManager.Instance?.PlayUiClick();
            PushAudioSettings();
        }

        private void PushAudioSettings()
        {
            float m = masterVolumeSlider != null ? masterVolumeSlider.value : GameSettingsManager.MasterVolume;
            float b = bgmVolumeSlider != null ? bgmVolumeSlider.value : GameSettingsManager.BgmVolume;
            float s = sfxVolumeSlider != null ? sfxVolumeSlider.value : GameSettingsManager.SfxVolume;
            bool muted = masterMuteToggle != null && masterMuteToggle.isOn;
            bool unfocus = muteUnfocusedToggle != null && muteUnfocusedToggle.isOn;
            GameSettingsManager.SetAudio(m, b, s, muted, unfocus);
            UpdateSettingsReadouts();
        }

        private void StepDisplayMode(int delta)
        {
            int count = GameSettingsManager.DisplayModeLabels.Length;
            int next = ((int)GameSettingsManager.DisplayMode + delta + count) % count;
            GameSettingsManager.SetDisplay((GameDisplayMode)next, GameSettingsManager.ResolutionIndex,
                GameSettingsManager.VSyncEnabled, GameSettingsManager.FpsLimitIndex, GameSettingsManager.QualityIndex);
            UpdateSettingsReadouts();
        }

        private void StepResolution(int delta)
        {
            int count = GameSettingsManager.ResolutionPresets.Length;
            int next = (GameSettingsManager.ResolutionIndex + delta + count) % count;
            GameSettingsManager.SetDisplay(GameSettingsManager.DisplayMode, next,
                GameSettingsManager.VSyncEnabled, GameSettingsManager.FpsLimitIndex, GameSettingsManager.QualityIndex);
            UpdateSettingsReadouts();
        }

        private void OnVSyncToggleChanged(bool isOn)
        {
            if (_suppressUiEvents) return;
            GameAudioManager.Instance?.PlayUiClick();
            GameSettingsManager.SetDisplay(GameSettingsManager.DisplayMode, GameSettingsManager.ResolutionIndex,
                isOn, GameSettingsManager.FpsLimitIndex, GameSettingsManager.QualityIndex, applyScreenResolution: false);
            UpdateSettingsReadouts();
        }

        private void StepFpsLimit(int delta)
        {
            int count = GameSettingsManager.FpsLimits.Length;
            int next = (GameSettingsManager.FpsLimitIndex + delta + count) % count;
            GameSettingsManager.SetDisplay(GameSettingsManager.DisplayMode, GameSettingsManager.ResolutionIndex,
                GameSettingsManager.VSyncEnabled, next, GameSettingsManager.QualityIndex, applyScreenResolution: false);
            UpdateSettingsReadouts();
        }

        private void StepQuality(int delta)
        {
            int count = GameSettingsManager.QualityLabels.Length;
            int next = (GameSettingsManager.QualityIndex + delta + count) % count;
            GameSettingsManager.SetDisplay(GameSettingsManager.DisplayMode, GameSettingsManager.ResolutionIndex,
                GameSettingsManager.VSyncEnabled, GameSettingsManager.FpsLimitIndex, next, applyScreenResolution: false);
            UpdateSettingsReadouts();
        }

        private void StepScreenShake(int delta)
        {
            int count = GameSettingsManager.ShakeLabels.Length;
            int next = (GameSettingsManager.ScreenShakeLevel + delta + count) % count;
            GameSettingsManager.SetGameplay(next, GameSettingsManager.ShowDamageNumbers, GameSettingsManager.ShowClockHud);
            UpdateSettingsReadouts();
        }

        private void OnGameplayToggleChanged(bool _)
        {
            if (_suppressUiEvents) return;
            GameAudioManager.Instance?.PlayUiClick();
            bool dmg = damageNumbersToggle == null || damageNumbersToggle.isOn;
            bool clk = clockHudToggle == null || clockHudToggle.isOn;
            GameSettingsManager.SetGameplay(GameSettingsManager.ScreenShakeLevel, dmg, clk);
            UpdateSettingsReadouts();
        }

        private void OnResetDefaultsClicked()
        {
            GameSettingsManager.ResetToDefaults(applyScreenResolution: true);
            SyncSettingsUiFromManager();
        }

        // =========================================================================
        // Visual Helpers, Transitions & Focus Trap
        // =========================================================================

        private void UpdateTabVisual(UnityEngine.UI.Button tabBtn, bool isActive)
        {
            if (tabBtn == null) return;
            UnityEngine.UI.Image img = tabBtn.GetComponent<UnityEngine.UI.Image>();
            if (img != null && tabActiveSprite != null && tabInactiveSprite != null)
            {
                img.sprite = isActive ? tabActiveSprite : tabInactiveSprite;
            }
            UnityEngine.UI.Text lbl = tabBtn.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (lbl != null)
            {
                lbl.color = isActive
                    ? new Color(1.00f, 0.96f, 0.78f, 1f)
                    : new Color(0.74f, 0.70f, 0.64f, 0.88f);
            }
        }

        private void HandleBackAndFocusRecovery()
        {
            if (_isTransitioning) return;
            if (SaveSlotMenuHud.IsMenuOpen || SaveSlotMenuHud.RecentlyClosed) return;

            bool backPressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                            || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (backPressed && CurrentState != MainMenuScreenState.Main)
            {
                GameAudioManager.Instance?.PlayUiBack();
                CloseOverlays();
                return;
            }

            // Never leave keyboard/gamepad users stranded with a null selection
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                bool navInput = (Keyboard.current != null && (Keyboard.current.upArrowKey.wasPressedThisFrame
                                || Keyboard.current.downArrowKey.wasPressedThisFrame
                                || Keyboard.current.wKey.wasPressedThisFrame
                                || Keyboard.current.sKey.wasPressedThisFrame
                                || Keyboard.current.tabKey.wasPressedThisFrame))
                             || (Gamepad.current != null && (Gamepad.current.dpad.ReadValue().sqrMagnitude > 0.1f
                                || Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.25f));
                if (navInput)
                {
                    if (CurrentState == MainMenuScreenState.Main)
                        SetSelectedSafe(continueButton != null && continueButton.interactable ? continueButton.gameObject : newGameButton?.gameObject);
                    else if (CurrentState == MainMenuScreenState.Settings)
                        SetSelectedSafe(closeSettingsButton?.gameObject);
                    else if (CurrentState == MainMenuScreenState.ConfirmNewGame)
                        SetSelectedSafe(confirmStartButton?.gameObject);
                }
            }
        }

        private static void SetSelectedSafe(GameObject target)
        {
            if (EventSystem.current == null || target == null || !target.activeInHierarchy) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target);
        }

        private IEnumerator TransitionToSceneRoutine(string sceneName)
        {
            _isTransitioning = true;
            if (mainColumnGroup != null) mainColumnGroup.interactable = false;
            if (fadeCurtainGroup != null)
            {
                yield return FadeRoutine(fadeCurtainGroup.alpha, 1f, 0.35f);
            }
            SceneManager.LoadScene(sceneName);
        }

        private IEnumerator QuitRoutine()
        {
            _isTransitioning = true;
            if (fadeCurtainGroup != null)
            {
                yield return FadeRoutine(fadeCurtainGroup.alpha, 1f, 0.28f);
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator FadeRoutine(float fromAlpha, float toAlpha, float duration)
        {
            if (fadeCurtainGroup == null) yield break;
            fadeCurtainGroup.blocksRaycasts = toAlpha > 0.05f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                fadeCurtainGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, t * t * (3f - 2f * t));
                yield return null;
            }
            fadeCurtainGroup.alpha = toAlpha;
            fadeCurtainGroup.blocksRaycasts = toAlpha > 0.05f;
        }

        private void BuildAmbientMotes()
        {
            if (motesContainer == null) return;
            const int count = 18;
            _motes = new FloatingMote[count];
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject($"AmbientMote_{i}");
                go.transform.SetParent(motesContainer, false);
                RectTransform rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                float sz = (i % 3 == 0) ? 7f : ((i % 2 == 0) ? 5f : 4f);
                rt.sizeDelta = new Vector2(sz, sz);

                UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
                img.raycastTarget = false;
                bool isLeafTint = (i % 4 == 0);
                float alpha = isLeafTint ? 0.52f : 0.42f;
                img.color = isLeafTint
                    ? new Color(0.76f, 0.96f, 0.56f, alpha)
                    : new Color(1.00f, 0.95f, 0.70f, alpha);

                Vector2 pos = new Vector2(Random.Range(-920f, 920f), Random.Range(-500f, 500f));
                rt.anchoredPosition = pos;
                _motes[i] = new FloatingMote
                {
                    rt = rt,
                    img = img,
                    pos = pos,
                    vel = new Vector2(Random.Range(-22f, -9f), Random.Range(-10f, -3f)),
                    phase = Random.Range(0f, 6.28f),
                    baseAlpha = alpha
                };
            }
        }

        private void UpdateAmbientMotion()
        {
            float t = Time.unscaledTime;
            float udt = Time.unscaledDeltaTime;

            // Subtle sunlit breathing zoom on static BG game.png (skipped when looping video BG is active)
            if (backgroundArtRect != null && (_videoBg == null || !_videoBg.isActiveAndEnabled))
            {
                float s = 1.022f + Mathf.Sin(t * 0.24f) * 0.008f;
                backgroundArtRect.localScale = new Vector3(s, s, 1f);
            }

            if (_motes == null) return;
            for (int i = 0; i < _motes.Length; i++)
            {
                FloatingMote m = _motes[i];
                if (m.rt == null) continue;
                m.pos.x += m.vel.x * udt;
                m.pos.y += (m.vel.y + Mathf.Sin(t * 1.4f + m.phase) * 9f) * udt;
                if (m.pos.x < -980f) m.pos.x = 980f;
                if (m.pos.y < -560f) m.pos.y = 560f;
                m.rt.anchoredPosition = m.pos;
                if (m.img != null)
                {
                    Color c = m.img.color;
                    c.a = m.baseAlpha * (0.62f + 0.38f * Mathf.Sin(t * 1.9f + m.phase));
                    m.img.color = c;
                }
                _motes[i] = m;
            }
        }
    }
}
