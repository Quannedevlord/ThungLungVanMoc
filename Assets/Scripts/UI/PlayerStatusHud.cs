using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Cozy matte walnut &amp; antique-bronze top-left player status HUD:
    /// - Level ("Lv X" / "Lv 30 MAX"), HP bar (red), Stamina bar (green/yellow + denied flash), EXP bar (blue -> gold MAX)
    /// - Compact [1][2][3] Equipped Active Skill Bar bound live to PlayerProgressState.EquippedActiveSkillIds[0..2]
    /// - Radial360 cooldown sweep, centered fixed-width countdown text, ready pop (1.0->1.1->1.0), unavailable shake/dim
    /// - Raycast-safe: clicking skill slots blocks ArenPlayerController sword swings via EventSystem.IsPointerOverGameObject().
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerStatusHud : MonoBehaviour
    {
        private sealed class SkillSlotUi
        {
            public RectTransform root;
            public Image bgFrame;
            public Image icon;
            public Image cooldownSweep;
            public Text cooldownText;
            public Image keycapBg;
            public Text keycapText;
            public Button button;
            public string boundSkillId;
            public Vector2 basePos;
            public float remaining;
            public float duration;
            public bool wasCoolingDown;
            public float popTimer;
            public float unavailableTimer;
        }

        private static readonly string[] SkillHotkeyLabels = { "Q", "R", "C" };

        private static PlayerStatusHud _instance;
        public static PlayerStatusHud Instance => _instance;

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

        private readonly SkillSlotUi[] _skillSlots = new SkillSlotUi[3];
        private UiThemeConfig _theme;

        // Elden Ring-style single rotating Quick-Use Potion slot (ConsumableGroup.Potion ONLY!)
        private RectTransform _potionSlotRoot;
        private Image _potionSlotBg;
        private Image _potionSlotIcon;
        private Image _potionCooldownSweep;
        private Text _potionCooldownText;
        private Text _potionCountText;
        private GameObject _potionFullDot;
        private GameObject _potionNextPipRoot;
        private Image _potionNextPipIcon;
        private Vector2 _potionBasePos;
        private float _potionPopTimer;
        private float _potionUnavailableTimer;
        private bool _potionWasCoolingDown;
        private string _lastPotionSlotItemId = string.Empty;

        // Mini Buff Timers (independent Potion buff & Food buff)
        private GameObject _potionBuffChip;
        private Image _potionBuffIcon;
        private Text _potionBuffTimerTxt;
        private GameObject _foodBuffChip;
        private Image _foodBuffIcon;
        private Text _foodBuffTimerTxt;

        // Non-blocking side feedback toast for loot / Gold / potion guards
        private GameObject _lootToastRoot;
        private CanvasGroup _lootToastGroup;
        private Text _lootToastText;
        private Image _lootToastIcon;
        private float _lootToastTimer;

        private Sprite _plaqueSprite;
        private Sprite _trackSprite;
        private Sprite _slotFrameSprite;
        private Sprite _keycapSprite;
        private Sprite _solidWhiteSprite;
        private Sprite _lowHpVignetteSprite;
        private Image _lowHpVignetteImg;
        private float _lowHpVignetteAlpha;

        private float _staminaFlashTimer;
        private int _lastLevel = -1;
        private bool _lastMaxLevel;
        private int _lastHp = -1;
        private int _lastMaxHp = -1;
        private int _lastExp = -1;
        private int _lastExpNeeded = -1;

        private static readonly Color HpColor = new Color(0.82f, 0.23f, 0.23f, 1f);
        private static readonly Color StaminaHealthyColor = new Color(0.30f, 0.74f, 0.42f, 1f);
        private static readonly Color StaminaLowColor = new Color(0.90f, 0.72f, 0.28f, 1f);
        private static readonly Color StaminaExhaustColor = new Color(0.85f, 0.34f, 0.19f, 1f);
        private static readonly Color StaminaDeniedFlashColor = new Color(1.00f, 0.24f, 0.19f, 1f);
        private static readonly Color ExpColor = new Color(0.28f, 0.64f, 0.92f, 1f);
        private static readonly Color ExpMaxGoldColor = new Color(0.95f, 0.76f, 0.24f, 1f);
        private static readonly Color LevelNormalColor = new Color(0.96f, 0.91f, 0.79f, 1f);
        private static readonly Color LevelMaxColor = new Color(0.99f, 0.84f, 0.36f, 1f);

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
            _theme = UiThemeConfig.LoadOptional();
            BuildHudCanvas();
            if (_canvas != null) _canvas.enabled = !IsOnMainMenuScene() && !EscMenuHud.IsMenuOpen;
            PlayerProgressState.Instance.OnStaminaDenied += HandleStaminaDenied;
            PlayerProgressState.Instance.OnStatsChanged += HandleStatsChanged;
            PlayerProgressState.Instance.OnInventoryChanged += HandleInventoryChanged;
            RefreshDisplay(force: true);
            RefreshEquippedSkills();
            RefreshQuickPotionSlot();
            RefreshBuffChips();
        }

        private void OnDestroy()
        {
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnStaminaDenied -= HandleStaminaDenied;
                PlayerProgressState.Instance.OnStatsChanged -= HandleStatsChanged;
                PlayerProgressState.Instance.OnInventoryChanged -= HandleInventoryChanged;
            }

            if (_instance == this) _instance = null;
            DestroyRuntimeSprite(_plaqueSprite);
            DestroyRuntimeSprite(_trackSprite);
            DestroyRuntimeSprite(_slotFrameSprite);
            DestroyRuntimeSprite(_keycapSprite);
            DestroyRuntimeSprite(_solidWhiteSprite);
            DestroyRuntimeSprite(_lowHpVignetteSprite);
        }

        private static bool IsOnMainMenuScene()
        {
            return string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (IsOnMainMenuScene()) return;

            // Flush any catch-up Boss Core toast queued during save loading
            if (PlayerProgressState.HasInstance && !string.IsNullOrEmpty(PlayerProgressState.Instance.PendingCatchupLootToast))
            {
                string queued = PlayerProgressState.Instance.PendingCatchupLootToast;
                PlayerProgressState.Instance.PendingCatchupLootToast = null;
                ShowLootToastInternal(queued, 4.2f);
            }

            if (_lootToastTimer > 0f && _lootToastRoot != null)
            {
                _lootToastTimer -= Time.unscaledDeltaTime;
                if (_lootToastGroup != null)
                    _lootToastGroup.alpha = _lootToastTimer < 0.45f ? Mathf.Clamp01(_lootToastTimer / 0.45f) : 1f;
                if (_lootToastTimer <= 0f)
                    _lootToastRoot.SetActive(false);
            }

            if (Time.timeScale <= 0.001f || EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen ||
                SaveSlotMenuHud.IsMenuOpen || Map1AEconomyHud.IsOpen || SwordPullCutsceneController.IsPlaying ||
                IntroCutsceneController.IsPlaying || Map1CTempleGateController.IsAnyModalOpen ||
                ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.IsPlayingCutscene ||
                ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying)
            {
                return;
            }

            // Elden Ring-style Quick-Use Potion Slot Hotkeys: [1] Drink/Use, [Z] or Mouse Wheel Cycle
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame)
                {
                    TryUseQuickSlotPotion();
                }
                else if (kb.zKey.wasPressedThisFrame)
                {
                    CycleQuickSlotPotion();
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 10f)
                {
                    CycleQuickSlotPotion();
                }
            }
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _canvas == null) return;

            bool showHud = !IsOnMainMenuScene() && !EscMenuHud.IsMenuOpen && !Map1AEconomyHud.IsOpen && !SwordPullCutsceneController.IsPlaying && !IntroCutsceneController.IsPlaying && !ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying && !ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.IsPlayingCutscene && !ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.IsPlaying && !ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying;
            if (_canvas.enabled != showHud) _canvas.enabled = showHud;
            if (!showHud) return;

            if (_staminaFlashTimer > 0f)
                _staminaFlashTimer = Mathf.Max(0f, _staminaFlashTimer - Time.unscaledDeltaTime);

            RefreshDisplay(force: false);
            TickSkillSlotFeedback(Time.deltaTime);
            RefreshQuickPotionSlot();
            RefreshBuffChips();
            UpdateLowHpVignette(Time.unscaledDeltaTime);
        }

        private void UpdateLowHpVignette(float udt)
        {
            if (_lowHpVignetteImg == null || !PlayerProgressState.HasInstance) return;
            PlayerProgressState stats = PlayerProgressState.Instance;
            bool blocked = stats.IsDead || IsOnMainMenuScene() || EscMenuHud.IsMenuOpen ||
                           DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen ||
                           Map1AEconomyHud.IsOpen || SwordPullCutsceneController.IsPlaying ||
                           IntroCutsceneController.IsPlaying || Map1CTempleGateController.IsAnyModalOpen ||
                ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.IsPlayingCutscene ||
                           ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying;

            float hpRatio = stats.MaxHP > 0 ? (float)stats.CurrentHp / stats.MaxHP : 1f;
            float target = 0f;
            if (!blocked && hpRatio < 0.25f)
            {
                float urgency = Mathf.Clamp01((0.25f - hpRatio) / 0.20f);
                float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * (3.2f + urgency * 2.2f));
                target = (0.28f + urgency * 0.22f) * pulse;
            }

            _lowHpVignetteAlpha = Mathf.MoveTowards(_lowHpVignetteAlpha, target, udt * 1.8f);
            bool active = _lowHpVignetteAlpha > 0.005f;
            if (_lowHpVignetteImg.enabled != active) _lowHpVignetteImg.enabled = active;
            if (active)
            {
                Color c = new Color(0.42f, 0.06f, 0.09f, _lowHpVignetteAlpha);
                _lowHpVignetteImg.color = c;
            }
        }

        #region Public Skill Bar API

        public void SetSkillCooldown(int slotIndex, float remaining, float duration)
        {
            if (slotIndex < 0 || slotIndex >= _skillSlots.Length) return;
            SkillSlotUi slot = _skillSlots[slotIndex];
            if (slot == null) return;

            float safeDur = Mathf.Max(0.01f, duration);
            float safeRem = Mathf.Max(0f, remaining);
            slot.duration = safeDur;
            slot.remaining = safeRem;
            if (safeRem > 0f)
            {
                slot.wasCoolingDown = true;
            }
            else if (slot.wasCoolingDown)
            {
                slot.wasCoolingDown = false;
                slot.popTimer = 0.18f;
            }
            ApplySlotCooldownVisual(slot);
        }

        public void RefreshEquippedSkills()
        {
            if (_theme == null) _theme = UiThemeConfig.LoadOptional();
            PlayerProgressState stats = PlayerProgressState.HasInstance ? PlayerProgressState.Instance : null;
            for (int i = 0; i < _skillSlots.Length; i++)
            {
                SkillSlotUi slot = _skillSlots[i];
                if (slot == null) continue;
                string skillId = (stats != null && stats.EquippedActiveSkillIds != null && i < stats.EquippedActiveSkillIds.Length)
                    ? stats.EquippedActiveSkillIds[i]
                    : string.Empty;
                slot.boundSkillId = skillId;

                Sprite iconSp = (!string.IsNullOrEmpty(skillId) && _theme != null) ? _theme.GetSkillIcon(skillId) : null;
                if (slot.icon != null)
                {
                    slot.icon.sprite = iconSp;
                    slot.icon.enabled = iconSp != null;
                    slot.icon.color = Color.white;
                }
                if (slot.bgFrame != null)
                {
                    slot.bgFrame.color = iconSp != null ? Color.white : new Color(0.86f, 0.80f, 0.74f, 0.90f);
                }
                ApplySlotCooldownVisual(slot);
            }
        }

        public bool IsSkillCoolingDown(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _skillSlots.Length) return false;
            return _skillSlots[slotIndex] != null && _skillSlots[slotIndex].remaining > 0.01f;
        }

        public void FlashSkillUnavailable(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _skillSlots.Length) return;
            SkillSlotUi slot = _skillSlots[slotIndex];
            if (slot == null) return;
            slot.unavailableTimer = 0.24f;
        }

        public static void ShowLootToast(string message, float duration = 2.8f)
        {
            if (_instance != null)
                _instance.ShowLootToastInternal(message, duration);
            else
                EscMenuHud.ShowToast(message, duration);
        }

        private void ShowLootToastInternal(string message, float duration)
        {
            if (_lootToastRoot == null || _lootToastText == null || string.IsNullOrEmpty(message)) return;
            _lootToastText.text = message;
            _lootToastTimer = Mathf.Max(1.0f, duration);
            if (_lootToastGroup != null) _lootToastGroup.alpha = 1f;
            if (_lootToastIcon != null)
            {
                ItemDatabaseSO db = ItemDatabaseSO.Instance;
                Sprite coinSp = db != null ? db.goldCoinIcon : null;
                _lootToastIcon.sprite = coinSp;
                _lootToastIcon.enabled = coinSp != null;
            }
            _lootToastRoot.SetActive(true);
        }

        public void TryUseQuickSlotPotion()
        {
            if (!PlayerProgressState.HasInstance) return;
            PlayerProgressState stats = PlayerProgressState.Instance;
            stats.EnsureValidQuickSlotSelection();
            string itemId = stats.QuickSlotItemId;
            if (string.IsNullOrEmpty(itemId))
            {
                _potionUnavailableTimer = 0.24f;
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                ShowLootToastInternal("Không còn Thuốc trong ô nhanh!", 2.0f);
                return;
            }

            if (stats.TryUseConsumable(itemId, out string msg, allowDuringPausedMenu: false))
            {
                _potionPopTimer = 0.18f;
                ItemDefinitionSO usedDef = ItemDatabaseSO.GetItemStatic(itemId);
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayConsumableSfx(usedDef);
                if (!string.IsNullOrEmpty(msg)) ShowLootToastInternal(msg, 1.8f);
            }
            else
            {
                _potionUnavailableTimer = 0.24f;
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                if (!string.IsNullOrEmpty(msg)) ShowLootToastInternal(msg, 2.0f);
            }
            RefreshQuickPotionSlot();
            RefreshBuffChips();
        }

        public void CycleQuickSlotPotion()
        {
            if (!PlayerProgressState.HasInstance) return;
            PlayerProgressState stats = PlayerProgressState.Instance;
            var owned = stats.GetOwnedQuickSlotPotions();
            if (owned.Count < 2)
            {
                if (owned.Count == 1) stats.EnsureValidQuickSlotSelection();
                return;
            }

            stats.CycleNextQuickSlotPotion();
            _potionPopTimer = 0.14f;
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
            RefreshQuickPotionSlot();
        }

        private void HandleInventoryChanged()
        {
            RefreshQuickPotionSlot();
            RefreshBuffChips();
        }

        private void RefreshQuickPotionSlot()
        {
            if (_potionSlotRoot == null || !PlayerProgressState.HasInstance) return;
            PlayerProgressState stats = PlayerProgressState.Instance;
            stats.EnsureValidQuickSlotSelection();
            string curId = stats.QuickSlotItemId;
            if (curId != _lastPotionSlotItemId)
            {
                _lastPotionSlotItemId = curId;
                _potionWasCoolingDown = false;
            }

            ItemDefinitionSO curDef = !string.IsNullOrEmpty(curId) ? ItemDatabaseSO.GetItemStatic(curId) : null;
            int qty = curDef != null ? stats.GetItemCount(curId) : 0;
            bool hasPotion = curDef != null && curDef.IsQuickSlotEligible && qty > 0;

            if (_potionSlotIcon != null)
            {
                _potionSlotIcon.sprite = hasPotion ? curDef.icon : null;
                _potionSlotIcon.enabled = hasPotion && curDef.icon != null;
            }
            if (_potionSlotBg != null)
            {
                _potionSlotBg.color = hasPotion ? Color.white : new Color(0.84f, 0.78f, 0.72f, 0.85f);
            }
            bool atCap = hasPotion && qty >= stats.GetMaxCarryLimit(curDef);
            if (_potionCountText != null)
            {
                _potionCountText.enabled = hasPotion;
                if (hasPotion)
                {
                    _potionCountText.text = $"×{qty}";
                    _potionCountText.color = atCap
                        ? new Color(0.969f, 0.851f, 0.494f, 1f)
                        : new Color(1.0f, 0.96f, 0.84f, 1f);
                }
            }
            if (_potionFullDot != null && _potionFullDot.activeSelf != atCap)
                _potionFullDot.SetActive(atCap);

            // Secondary faded preview pip for next owned Potion (hidden if < 2 owned types!)
            string nextId = stats.GetNextQuickSlotPotionPreviewId();
            ItemDefinitionSO nextDef = !string.IsNullOrEmpty(nextId) ? ItemDatabaseSO.GetItemStatic(nextId) : null;
            bool showNext = nextDef != null && nextDef.icon != null;
            if (_potionNextPipRoot != null && _potionNextPipRoot.activeSelf != showNext)
                _potionNextPipRoot.SetActive(showNext);
            if (showNext && _potionNextPipIcon != null)
            {
                _potionNextPipIcon.sprite = nextDef.icon;
                _potionNextPipIcon.enabled = true;
            }

            // Cooldown sweep & text
            float rem = hasPotion ? stats.GetConsumableCooldownRemaining(curId) : 0f;
            float dur = hasPotion ? stats.GetConsumableCooldownDuration(curId) : 1f;
            bool cooling = hasPotion && rem > 0.01f;
            if (cooling) _potionWasCoolingDown = true;
            else if (_potionWasCoolingDown)
            {
                _potionWasCoolingDown = false;
                _potionPopTimer = 0.18f;
            }

            if (_potionCooldownSweep != null)
            {
                _potionCooldownSweep.enabled = cooling;
                _potionCooldownSweep.fillAmount = cooling ? Mathf.Clamp01(rem / Mathf.Max(0.01f, dur)) : 0f;
            }
            if (_potionCooldownText != null)
            {
                _potionCooldownText.enabled = cooling;
                if (cooling) _potionCooldownText.text = rem >= 10f ? Mathf.CeilToInt(rem).ToString() : rem.ToString("0.0");
            }

            // Pop / unavailable shake feedback
            if (_potionPopTimer > 0f)
            {
                _potionPopTimer = Mathf.Max(0f, _potionPopTimer - Time.unscaledDeltaTime);
                float t = 1f - (_potionPopTimer / 0.18f);
                float s = t < 0.5f ? Mathf.Lerp(1.0f, 1.12f, t * 2f) : Mathf.Lerp(1.12f, 1.0f, (t - 0.5f) * 2f);
                _potionSlotRoot.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                _potionSlotRoot.localScale = Vector3.one;
            }

            if (_potionUnavailableTimer > 0f)
            {
                _potionUnavailableTimer = Mathf.Max(0f, _potionUnavailableTimer - Time.unscaledDeltaTime);
                float p = _potionUnavailableTimer / 0.24f;
                float ox = Mathf.Sin(p * Mathf.PI * 5f) * 4.5f * p;
                _potionSlotRoot.anchoredPosition = _potionBasePos + new Vector2(ox, 0f);
                if (_potionSlotIcon != null && _potionSlotIcon.enabled)
                    _potionSlotIcon.color = Color.Lerp(Color.white, new Color(0.80f, 0.42f, 0.36f, 0.85f), p);
            }
            else
            {
                _potionSlotRoot.anchoredPosition = _potionBasePos;
                if (_potionSlotIcon != null && _potionSlotIcon.enabled)
                    _potionSlotIcon.color = cooling ? new Color(0.76f, 0.74f, 0.70f, 1f) : Color.white;
            }
        }

        private void RefreshBuffChips()
        {
            if (!PlayerProgressState.HasInstance) return;
            PlayerProgressState stats = PlayerProgressState.Instance;
            UpdateBuffChip(_potionBuffChip, _potionBuffIcon, _potionBuffTimerTxt, stats.ActivePotionBuff);
            UpdateBuffChip(_foodBuffChip, _foodBuffIcon, _foodBuffTimerTxt, stats.ActiveFoodBuff);
        }

        private static void UpdateBuffChip(GameObject chip, Image iconImg, Text timerTxt, ActiveBuffState buff)
        {
            if (chip == null) return;
            bool active = buff.IsActive;
            if (chip.activeSelf != active) chip.SetActive(active);
            if (!active) return;

            ItemDefinitionSO def = ItemDatabaseSO.GetItemStatic(buff.itemId);
            if (iconImg != null)
            {
                Sprite sp = def != null ? def.icon : null;
                iconImg.sprite = sp;
                iconImg.enabled = sp != null;
            }
            if (timerTxt != null)
            {
                int secs = Mathf.CeilToInt(buff.remaining);
                timerTxt.text = secs >= 60 ? $"{secs / 60}m{secs % 60:00}" : $"{secs}s";
            }
        }

        #endregion

        private void HandleStaminaDenied()
        {
            _staminaFlashTimer = 0.36f;
        }

        private void HandleStatsChanged()
        {
            RefreshDisplay(force: false);
            RefreshEquippedSkills();
        }

        private void TickSkillSlotFeedback(float dt)
        {
            for (int i = 0; i < _skillSlots.Length; i++)
            {
                SkillSlotUi slot = _skillSlots[i];
                if (slot == null || slot.root == null) continue;

                if (slot.remaining > 0f)
                {
                    slot.remaining = Mathf.Max(0f, slot.remaining - dt);
                    if (slot.remaining <= 0f && slot.wasCoolingDown)
                    {
                        slot.wasCoolingDown = false;
                        slot.popTimer = 0.18f;
                    }
                    ApplySlotCooldownVisual(slot);
                }

                // Ready pop (1.0 -> 1.1 -> 1.0 over 0.18s)
                if (slot.popTimer > 0f)
                {
                    slot.popTimer = Mathf.Max(0f, slot.popTimer - Time.unscaledDeltaTime);
                    float t = 1f - (slot.popTimer / 0.18f);
                    float s = t < 0.5f ? Mathf.Lerp(1.0f, 1.12f, t * 2f) : Mathf.Lerp(1.12f, 1.0f, (t - 0.5f) * 2f);
                    slot.root.localScale = new Vector3(s, s, 1f);
                }
                else
                {
                    slot.root.localScale = Vector3.one;
                }

                // Unavailable shake + brief dim
                if (slot.unavailableTimer > 0f)
                {
                    slot.unavailableTimer = Mathf.Max(0f, slot.unavailableTimer - Time.unscaledDeltaTime);
                    float p = slot.unavailableTimer / 0.24f;
                    float ox = Mathf.Sin(p * Mathf.PI * 5f) * 4.5f * p;
                    slot.root.anchoredPosition = slot.basePos + new Vector2(ox, 0f);
                    if (slot.icon != null && slot.icon.enabled)
                        slot.icon.color = Color.Lerp(Color.white, new Color(0.75f, 0.42f, 0.36f, 0.85f), p);
                }
                else
                {
                    slot.root.anchoredPosition = slot.basePos;
                    if (slot.icon != null && slot.icon.enabled)
                        slot.icon.color = slot.remaining > 0f ? new Color(0.78f, 0.76f, 0.72f, 1f) : Color.white;
                }
            }
        }

        private static void ApplySlotCooldownVisual(SkillSlotUi slot)
        {
            if (slot == null) return;
            bool cooling = slot.remaining > 0.001f && !string.IsNullOrEmpty(slot.boundSkillId);
            if (slot.cooldownSweep != null)
            {
                slot.cooldownSweep.enabled = cooling;
                slot.cooldownSweep.fillAmount = cooling ? Mathf.Clamp01(slot.remaining / Mathf.Max(0.01f, slot.duration)) : 0f;
            }
            if (slot.cooldownText != null)
            {
                slot.cooldownText.enabled = cooling;
                if (cooling)
                {
                    slot.cooldownText.text = slot.remaining >= 10f
                        ? Mathf.CeilToInt(slot.remaining).ToString()
                        : slot.remaining.ToString("0.0");
                }
            }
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
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 52;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Required ONLY so clicking the [1][2][3] skill bar slots registers in EventSystem and blocks sword swings!
            canvasGo.AddComponent<GraphicRaycaster>();

            _plaqueSprite = BuildMatteWalnutPlaqueSprite();
            _trackSprite = BuildBarTrackSprite();
            _slotFrameSprite = BuildRecessedSkillSlotSprite();
            _keycapSprite = BuildKeycapPillSprite();
            _solidWhiteSprite = BuildSolidWhiteSprite();
            _lowHpVignetteSprite = BuildLowHpVignetteSprite();
            Font font = GameFontProvider.UiBoldFont;

            // Subtle pulsing low-HP edge vignette (sits behind plaque/slots, raycastTarget = false)
            GameObject vigGo = new GameObject("LowHP_Vignette", typeof(RectTransform));
            vigGo.transform.SetParent(canvasGo.transform, false);
            RectTransform vrt = (RectTransform)vigGo.transform;
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;
            _lowHpVignetteImg = vigGo.AddComponent<Image>();
            _lowHpVignetteImg.sprite = _lowHpVignetteSprite;
            _lowHpVignetteImg.color = Color.clear;
            _lowHpVignetteImg.raycastTarget = false;
            _lowHpVignetteImg.enabled = false;

            // Top-left matte walnut plaque
            GameObject panel = new GameObject("PlayerStatus_Badge", typeof(RectTransform));
            panel.transform.SetParent(canvasGo.transform, false);
            RectTransform prt = (RectTransform)panel.transform;
            prt.anchorMin = new Vector2(0f, 1f);
            prt.anchorMax = new Vector2(0f, 1f);
            prt.pivot = new Vector2(0f, 1f);
            prt.anchoredPosition = new Vector2(24f, -20f);
            prt.sizeDelta = new Vector2(298f, 90f);

            Image frameImg = panel.AddComponent<Image>();
            frameImg.sprite = _plaqueSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = Color.white;
            frameImg.raycastTarget = false;

            _levelText = CreateLabel(panel.transform, "Level_Label", font, 20, FontStyle.Bold,
                new Vector2(16f, -10f), new Vector2(150f, 24f), TextAnchor.MiddleLeft, LevelNormalColor);
            _hpText = CreateLabel(panel.transform, "HP_Text", font, 16, FontStyle.Bold,
                new Vector2(152f, -11f), new Vector2(130f, 22f), TextAnchor.MiddleRight, new Color(0.96f, 0.89f, 0.82f, 1f));

            _hpFillRt = CreateBar(panel.transform, "HP_Bar", new Vector2(16f, -38f), new Vector2(266f, 18f), HpColor, out _hpFillImg);
            _staminaFillRt = CreateBar(panel.transform, "Stamina_Bar", new Vector2(16f, -60f), new Vector2(266f, 11f), StaminaHealthyColor, out _staminaFillImg);
            _expFillRt = CreateBar(panel.transform, "EXP_Bar", new Vector2(16f, -75f), new Vector2(266f, 7f), ExpColor, out _expFillImg);

            _expMaxText = CreateLabel(panel.transform, "EXP_Max_Label", font, 11, FontStyle.Bold,
                new Vector2(236f, -73f), new Vector2(46f, 11f), TextAnchor.MiddleRight, new Color(0.20f, 0.13f, 0.05f, 0.96f));
            _expMaxText.text = "MAX";
            Outline maxOl = _expMaxText.GetComponent<Outline>();
            if (maxOl != null)
            {
                maxOl.effectColor = new Color(1.0f, 0.94f, 0.72f, 0.85f);
                maxOl.effectDistance = new Vector2(0.8f, -0.8f);
            }
            _expMaxText.gameObject.SetActive(false);

            // Compact [Q][R][C] Equipped Active Skill Bar tucked cleanly below HP/Stamina/EXP plaque
            BuildEquippedSkillBar(canvasGo.transform, font);
            // Elden Ring-style single rotating Quick-Use Potion slot beside [Q][R][C]
            BuildQuickPotionSlot(canvasGo.transform, font);
            // Mini Buff Timers cleanly below the HP/Stamina/EXP badge
            BuildBuffChipsAndLootToast(canvasGo.transform, font);
        }

        private void BuildQuickPotionSlot(Transform canvasRoot, Font font)
        {
            const float slotSize = 62f;
            const float startX = 278f;
            const float startY = -124f;

            // Subtle antique-bronze vertical divider separating [Q][R][C] skills and Potion slot
            GameObject div = new GameObject("SkillPotionDivider", typeof(RectTransform));
            div.transform.SetParent(canvasRoot, false);
            RectTransform drt = (RectTransform)div.transform;
            drt.anchorMin = new Vector2(0f, 1f);
            drt.anchorMax = new Vector2(0f, 1f);
            drt.pivot = new Vector2(0f, 1f);
            drt.anchoredPosition = new Vector2(261f, -132f);
            drt.sizeDelta = new Vector2(2f, 46f);
            Image dImg = div.AddComponent<Image>();
            dImg.sprite = _solidWhiteSprite;
            dImg.color = new Color(0.68f, 0.52f, 0.28f, 0.65f);
            dImg.raycastTarget = false;

            GameObject slotGo = new GameObject("QuickPotion_Slot", typeof(RectTransform));
            slotGo.transform.SetParent(canvasRoot, false);
            _potionSlotRoot = (RectTransform)slotGo.transform;
            _potionSlotRoot.anchorMin = new Vector2(0f, 1f);
            _potionSlotRoot.anchorMax = new Vector2(0f, 1f);
            _potionSlotRoot.pivot = new Vector2(0.5f, 0.5f);
            _potionSlotRoot.sizeDelta = new Vector2(slotSize, slotSize);
            _potionBasePos = new Vector2(startX + slotSize * 0.5f, startY - slotSize * 0.5f);
            _potionSlotRoot.anchoredPosition = _potionBasePos;

            _potionSlotBg = slotGo.AddComponent<Image>();
            _potionSlotBg.sprite = _slotFrameSprite;
            _potionSlotBg.type = Image.Type.Sliced;
            _potionSlotBg.raycastTarget = true;

            Button useBtn = slotGo.AddComponent<Button>();
            useBtn.transition = Selectable.Transition.None;
            useBtn.onClick.RemoveAllListeners();
            useBtn.onClick.AddListener(TryUseQuickSlotPotion);

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(slotGo.transform, false);
            RectTransform irt = (RectTransform)iconGo.transform;
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(7f, 7f);
            irt.offsetMax = new Vector2(-7f, -7f);
            _potionSlotIcon = iconGo.AddComponent<Image>();
            _potionSlotIcon.preserveAspect = true;
            _potionSlotIcon.raycastTarget = false;
            _potionSlotIcon.enabled = false;

            // Stack count bottom-right inside main slot
            GameObject cntGo = new GameObject("Count", typeof(RectTransform));
            cntGo.transform.SetParent(slotGo.transform, false);
            RectTransform cntRt = (RectTransform)cntGo.transform;
            cntRt.anchorMin = new Vector2(1f, 0f);
            cntRt.anchorMax = new Vector2(1f, 0f);
            cntRt.pivot = new Vector2(1f, 0f);
            cntRt.anchoredPosition = new Vector2(-4f, 4f);
            cntRt.sizeDelta = new Vector2(36f, 20f);
            CrispUiText cntTxt = cntGo.AddComponent<CrispUiText>();
            cntTxt.font = font;
            cntTxt.fontSize = 14;
            cntTxt.alignment = TextAnchor.LowerRight;
            cntTxt.color = new Color(1.0f, 0.96f, 0.84f, 1f);
            cntTxt.raycastTarget = false;
            Shadow cntSh = cntGo.AddComponent<Shadow>();
            cntSh.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.96f);
            cntSh.effectDistance = new Vector2(1.2f, -1.2f);
            _potionCountText = cntTxt;

            // Compact amber corner dot indicating carry limit reached (or over-cap old save)
            _potionFullDot = new GameObject("FullCapDot", typeof(RectTransform));
            _potionFullDot.transform.SetParent(slotGo.transform, false);
            RectTransform fdrt = (RectTransform)_potionFullDot.transform;
            fdrt.anchorMin = new Vector2(1f, 1f);
            fdrt.anchorMax = new Vector2(1f, 1f);
            fdrt.pivot = new Vector2(1f, 1f);
            fdrt.anchoredPosition = new Vector2(-5f, -5f);
            fdrt.sizeDelta = new Vector2(9f, 9f);
            Image fdImg = _potionFullDot.AddComponent<Image>();
            fdImg.sprite = _solidWhiteSprite;
            fdImg.color = new Color(0.969f, 0.851f, 0.494f, 1f);
            fdImg.raycastTarget = false;
            Outline fdOl = _potionFullDot.AddComponent<Outline>();
            fdOl.effectColor = new Color(0.14f, 0.08f, 0.03f, 0.96f);
            fdOl.effectDistance = new Vector2(1f, -1f);
            _potionFullDot.SetActive(false);

            // Radial360 cooldown sweep
            GameObject sweepGo = new GameObject("CooldownSweep", typeof(RectTransform));
            sweepGo.transform.SetParent(slotGo.transform, false);
            RectTransform swrt = (RectTransform)sweepGo.transform;
            swrt.anchorMin = Vector2.zero;
            swrt.anchorMax = Vector2.one;
            swrt.offsetMin = new Vector2(5f, 5f);
            swrt.offsetMax = new Vector2(-5f, -5f);
            _potionCooldownSweep = sweepGo.AddComponent<Image>();
            _potionCooldownSweep.sprite = _solidWhiteSprite;
            _potionCooldownSweep.type = Image.Type.Filled;
            _potionCooldownSweep.fillMethod = Image.FillMethod.Radial360;
            _potionCooldownSweep.fillOrigin = (int)Image.Origin360.Top;
            _potionCooldownSweep.fillClockwise = true;
            _potionCooldownSweep.color = new Color(0.06f, 0.04f, 0.03f, 0.68f);
            _potionCooldownSweep.raycastTarget = false;
            _potionCooldownSweep.enabled = false;

            GameObject cdGo = new GameObject("CooldownText", typeof(RectTransform));
            cdGo.transform.SetParent(slotGo.transform, false);
            RectTransform cdrt = (RectTransform)cdGo.transform;
            cdrt.anchorMin = Vector2.zero;
            cdrt.anchorMax = Vector2.one;
            cdrt.offsetMin = Vector2.zero;
            cdrt.offsetMax = Vector2.zero;
            CrispUiText cdTxt = cdGo.AddComponent<CrispUiText>();
            cdTxt.font = font;
            cdTxt.fontSize = 19;
            cdTxt.alignment = TextAnchor.MiddleCenter;
            cdTxt.color = new Color(0.99f, 0.94f, 0.80f, 1f);
            cdTxt.raycastTarget = false;
            cdTxt.enabled = false;
            Shadow cdSh = cdGo.AddComponent<Shadow>();
            cdSh.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.95f);
            cdSh.effectDistance = new Vector2(1.4f, -1.4f);
            _potionCooldownText = cdTxt;

            // Keycap pill [1] tucked under slot
            CreateSmallKeycap(slotGo.transform, font, new Vector2(0f, -4f), new Vector2(24f, 19f), "1");

            // Secondary faded preview pip showing next owned Potion (click or press [Z] / scroll to cycle!)
            _potionNextPipRoot = new GameObject("QuickPotion_NextPip", typeof(RectTransform));
            _potionNextPipRoot.transform.SetParent(canvasRoot, false);
            RectTransform nrt = (RectTransform)_potionNextPipRoot.transform;
            nrt.anchorMin = new Vector2(0f, 1f);
            nrt.anchorMax = new Vector2(0f, 1f);
            nrt.pivot = new Vector2(0f, 1f);
            nrt.anchoredPosition = new Vector2(startX + slotSize + 8f, startY - 12f);
            nrt.sizeDelta = new Vector2(36f, 36f);
            Image nBg = _potionNextPipRoot.AddComponent<Image>();
            nBg.sprite = _slotFrameSprite;
            nBg.type = Image.Type.Sliced;
            nBg.color = new Color(0.86f, 0.80f, 0.72f, 0.72f);
            nBg.raycastTarget = true;
            Button nBtn = _potionNextPipRoot.AddComponent<Button>();
            nBtn.transition = Selectable.Transition.None;
            nBtn.onClick.RemoveAllListeners();
            nBtn.onClick.AddListener(CycleQuickSlotPotion);

            GameObject niGo = new GameObject("Icon", typeof(RectTransform));
            niGo.transform.SetParent(_potionNextPipRoot.transform, false);
            RectTransform nirt = (RectTransform)niGo.transform;
            nirt.anchorMin = Vector2.zero;
            nirt.anchorMax = Vector2.one;
            nirt.offsetMin = new Vector2(5f, 5f);
            nirt.offsetMax = new Vector2(-5f, -5f);
            _potionNextPipIcon = niGo.AddComponent<Image>();
            _potionNextPipIcon.preserveAspect = true;
            _potionNextPipIcon.color = new Color(1f, 1f, 1f, 0.62f);
            _potionNextPipIcon.raycastTarget = false;
            CreateSmallKeycap(_potionNextPipRoot.transform, font, new Vector2(0f, -4f), new Vector2(22f, 16f), "Z");
            _potionNextPipRoot.SetActive(false);
        }

        private void CreateSmallKeycap(Transform parent, Font font, Vector2 offset, Vector2 size, string label)
        {
            GameObject kcGo = new GameObject($"Keycap_{label}", typeof(RectTransform));
            kcGo.transform.SetParent(parent, false);
            RectTransform kcrt = (RectTransform)kcGo.transform;
            kcrt.anchorMin = new Vector2(0.5f, 0f);
            kcrt.anchorMax = new Vector2(0.5f, 0f);
            kcrt.pivot = new Vector2(0.5f, 0.5f);
            kcrt.anchoredPosition = offset;
            kcrt.sizeDelta = size;
            Image kcImg = kcGo.AddComponent<Image>();
            kcImg.sprite = _keycapSprite;
            kcImg.type = Image.Type.Sliced;
            kcImg.raycastTarget = false;

            GameObject ktGo = new GameObject("Key", typeof(RectTransform));
            ktGo.transform.SetParent(kcGo.transform, false);
            RectTransform ktrt = (RectTransform)ktGo.transform;
            ktrt.anchorMin = Vector2.zero;
            ktrt.anchorMax = Vector2.one;
            ktrt.offsetMin = Vector2.zero;
            ktrt.offsetMax = Vector2.zero;
            CrispUiText kt = ktGo.AddComponent<CrispUiText>();
            kt.font = font;
            kt.fontSize = size.y < 18f ? 11 : 14;
            kt.alignment = TextAnchor.MiddleCenter;
            kt.color = new Color(0.98f, 0.92f, 0.76f, 1f);
            kt.text = label;
            kt.raycastTarget = false;
        }

        private void BuildBuffChipsAndLootToast(Transform canvasRoot, Font font)
        {
            _potionBuffChip = CreateBuffChip(canvasRoot, font, new Vector2(334f, -26f), out _potionBuffIcon, out _potionBuffTimerTxt);
            _foodBuffChip = CreateBuffChip(canvasRoot, font, new Vector2(334f, -66f), out _foodBuffIcon, out _foodBuffTimerTxt);

            // Compact non-blocking loot/Gold toast bottom-right (clear of Quest Tracker, HP bar & damage numbers)
            _lootToastRoot = new GameObject("Loot_Toast", typeof(RectTransform));
            _lootToastRoot.transform.SetParent(canvasRoot, false);
            RectTransform lrt = (RectTransform)_lootToastRoot.transform;
            lrt.anchorMin = new Vector2(1f, 0f);
            lrt.anchorMax = new Vector2(1f, 0f);
            lrt.pivot = new Vector2(1f, 0f);
            lrt.anchoredPosition = new Vector2(-26f, 28f);
            lrt.sizeDelta = new Vector2(460f, 44f);
            Image lBg = _lootToastRoot.AddComponent<Image>();
            lBg.sprite = _plaqueSprite;
            lBg.type = Image.Type.Sliced;
            lBg.color = new Color(1f, 1f, 1f, 0.94f);
            lBg.raycastTarget = false;
            _lootToastGroup = _lootToastRoot.AddComponent<CanvasGroup>();
            _lootToastGroup.blocksRaycasts = false;
            _lootToastGroup.interactable = false;

            GameObject liGo = new GameObject("CoinIcon", typeof(RectTransform));
            liGo.transform.SetParent(_lootToastRoot.transform, false);
            RectTransform lirt = (RectTransform)liGo.transform;
            lirt.anchorMin = new Vector2(0f, 0.5f);
            lirt.anchorMax = new Vector2(0f, 0.5f);
            lirt.pivot = new Vector2(0f, 0.5f);
            lirt.anchoredPosition = new Vector2(14f, 0f);
            lirt.sizeDelta = new Vector2(24f, 24f);
            _lootToastIcon = liGo.AddComponent<Image>();
            _lootToastIcon.preserveAspect = true;
            _lootToastIcon.raycastTarget = false;

            _lootToastText = CreateLabel(_lootToastRoot.transform, "ToastText", font, 16, FontStyle.Bold,
                new Vector2(46f, -8f), new Vector2(400f, 28f), TextAnchor.MiddleLeft, new Color(0.98f, 0.93f, 0.78f, 1f));
            _lootToastRoot.SetActive(false);
        }

        private GameObject CreateBuffChip(Transform parent, Font font, Vector2 topLeftPos, out Image iconImg, out Text timerTxt)
        {
            GameObject chip = new GameObject("BuffChip", typeof(RectTransform));
            chip.transform.SetParent(parent, false);
            RectTransform crt = (RectTransform)chip.transform;
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(0f, 1f);
            crt.pivot = new Vector2(0f, 1f);
            crt.anchoredPosition = topLeftPos;
            crt.sizeDelta = new Vector2(92f, 32f);
            Image bg = chip.AddComponent<Image>();
            bg.sprite = _slotFrameSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(1f, 1f, 1f, 0.92f);
            bg.raycastTarget = false;

            GameObject iGo = new GameObject("Icon", typeof(RectTransform));
            iGo.transform.SetParent(chip.transform, false);
            RectTransform irt = (RectTransform)iGo.transform;
            irt.anchorMin = new Vector2(0f, 0.5f);
            irt.anchorMax = new Vector2(0f, 0.5f);
            irt.pivot = new Vector2(0f, 0.5f);
            irt.anchoredPosition = new Vector2(6f, 0f);
            irt.sizeDelta = new Vector2(22f, 22f);
            iconImg = iGo.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            timerTxt = CreateLabel(chip.transform, "Timer", font, 14, FontStyle.Bold,
                new Vector2(32f, -4f), new Vector2(54f, 24f), TextAnchor.MiddleCenter, new Color(0.98f, 0.89f, 0.54f, 1f));
            chip.SetActive(false);
            return chip;
        }

        private void BuildEquippedSkillBar(Transform canvasRoot, Font font)
        {
            const float slotSize = 62f;
            const float gap = 14f;
            const float startX = 28f;
            const float startY = -124f;

            for (int i = 0; i < 3; i++)
            {
                int slotIndex = i;
                Vector2 pos = new Vector2(startX + i * (slotSize + gap), startY);

                GameObject slotGo = new GameObject($"SkillSlot_{i + 1}", typeof(RectTransform));
                slotGo.transform.SetParent(canvasRoot, false);
                RectTransform srt = (RectTransform)slotGo.transform;
                srt.anchorMin = new Vector2(0f, 1f);
                srt.anchorMax = new Vector2(0f, 1f);
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.sizeDelta = new Vector2(slotSize, slotSize);
                Vector2 centeredBase = new Vector2(pos.x + slotSize * 0.5f, pos.y - slotSize * 0.5f);
                srt.anchoredPosition = centeredBase;

                Image bg = slotGo.AddComponent<Image>();
                bg.sprite = _slotFrameSprite;
                bg.type = Image.Type.Sliced;
                bg.raycastTarget = true;

                Button btn = slotGo.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    if (ArenPlayerController.Instance != null)
                        ArenPlayerController.Instance.TryTriggerActiveSkillSlot(slotIndex);
                    else
                    {
                        FlashSkillUnavailable(slotIndex);
                        GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                    }
                });

                // Skill Icon inside recessed matte cocoa border
                GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(slotGo.transform, false);
                RectTransform irt = (RectTransform)iconGo.transform;
                irt.anchorMin = Vector2.zero;
                irt.anchorMax = Vector2.one;
                irt.offsetMin = new Vector2(6f, 6f);
                irt.offsetMax = new Vector2(-6f, -6f);
                Image iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                iconImg.enabled = false;

                // Crisp Radial360 cooldown sweep (Top, Clockwise, alpha ~0.68)
                GameObject sweepGo = new GameObject("CooldownSweep", typeof(RectTransform));
                sweepGo.transform.SetParent(slotGo.transform, false);
                RectTransform swrt = (RectTransform)sweepGo.transform;
                swrt.anchorMin = Vector2.zero;
                swrt.anchorMax = Vector2.one;
                swrt.offsetMin = new Vector2(5f, 5f);
                swrt.offsetMax = new Vector2(-5f, -5f);
                Image sweepImg = sweepGo.AddComponent<Image>();
                sweepImg.sprite = _solidWhiteSprite;
                sweepImg.type = Image.Type.Filled;
                sweepImg.fillMethod = Image.FillMethod.Radial360;
                sweepImg.fillOrigin = (int)Image.Origin360.Top;
                sweepImg.fillClockwise = true;
                sweepImg.fillAmount = 0f;
                sweepImg.color = new Color(0.06f, 0.04f, 0.03f, 0.68f);
                sweepImg.raycastTarget = false;
                sweepImg.enabled = false;

                // Centered fixed-width countdown text ("2.4", "0.6")
                GameObject cdTxtGo = new GameObject("CooldownText", typeof(RectTransform));
                cdTxtGo.transform.SetParent(slotGo.transform, false);
                RectTransform cdrt = (RectTransform)cdTxtGo.transform;
                cdrt.anchorMin = Vector2.zero;
                cdrt.anchorMax = Vector2.one;
                cdrt.offsetMin = Vector2.zero;
                cdrt.offsetMax = Vector2.zero;
                CrispUiText cdTxt = cdTxtGo.AddComponent<CrispUiText>();
                cdTxt.font = font;
                cdTxt.fontSize = 20;
                cdTxt.fontStyle = FontStyle.Normal;
                cdTxt.alignment = TextAnchor.MiddleCenter;
                cdTxt.color = new Color(0.99f, 0.94f, 0.80f, 1f);
                cdTxt.raycastTarget = false;
                cdTxt.enabled = false;
                Shadow cdSh = cdTxtGo.AddComponent<Shadow>();
                cdSh.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.94f);
                cdSh.effectDistance = new Vector2(1.4f, -1.4f);

                // Keycap pill ("1", "2", "3") tucked on bottom edge
                GameObject kcGo = new GameObject("Keycap", typeof(RectTransform));
                kcGo.transform.SetParent(slotGo.transform, false);
                RectTransform kcrt = (RectTransform)kcGo.transform;
                kcrt.anchorMin = new Vector2(0.5f, 0f);
                kcrt.anchorMax = new Vector2(0.5f, 0f);
                kcrt.pivot = new Vector2(0.5f, 0.5f);
                kcrt.anchoredPosition = new Vector2(0f, -4f);
                kcrt.sizeDelta = new Vector2(24f, 19f);
                Image kcImg = kcGo.AddComponent<Image>();
                kcImg.sprite = _keycapSprite;
                kcImg.type = Image.Type.Sliced;
                kcImg.raycastTarget = false;

                GameObject kcTxtGo = new GameObject("Key", typeof(RectTransform));
                kcTxtGo.transform.SetParent(kcGo.transform, false);
                RectTransform kctrt = (RectTransform)kcTxtGo.transform;
                kctrt.anchorMin = Vector2.zero;
                kctrt.anchorMax = Vector2.one;
                kctrt.offsetMin = Vector2.zero;
                kctrt.offsetMax = Vector2.zero;
                CrispUiText kcTxt = kcTxtGo.AddComponent<CrispUiText>();
                kcTxt.font = font;
                kcTxt.fontSize = 14;
                kcTxt.fontStyle = FontStyle.Normal;
                kcTxt.alignment = TextAnchor.MiddleCenter;
                kcTxt.color = new Color(0.98f, 0.92f, 0.76f, 1f);
                kcTxt.text = SkillHotkeyLabels[i];
                kcTxt.raycastTarget = false;

                _skillSlots[i] = new SkillSlotUi
                {
                    root = srt,
                    bgFrame = bg,
                    icon = iconImg,
                    cooldownSweep = sweepImg,
                    cooldownText = cdTxt,
                    keycapBg = kcImg,
                    keycapText = kcTxt,
                    button = btn,
                    basePos = centeredBase
                };
            }
        }

        private RectTransform CreateBar(
            Transform parent, string name, Vector2 topLeftPos, Vector2 size, Color fillColor, out Image fillImg)
        {
            GameObject trackGo = new GameObject(name + "_Track", typeof(RectTransform));
            trackGo.transform.SetParent(parent, false);
            RectTransform trt = (RectTransform)trackGo.transform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(0f, 1f);
            trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = topLeftPos;
            trt.sizeDelta = size;

            Image trackImg = trackGo.AddComponent<Image>();
            trackImg.sprite = _trackSprite;
            trackImg.type = Image.Type.Sliced;
            trackImg.color = Color.white;
            trackImg.raycastTarget = false;

            GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(trackGo.transform, false);
            RectTransform areaRt = (RectTransform)fillArea.transform;
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = new Vector2(2f, 2f);
            areaRt.offsetMax = new Vector2(-2f, -2f);

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = (RectTransform)fillGo.transform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            fillImg = fillGo.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;
            return fillRt;
        }

        private static Text CreateLabel(
            Transform parent, string name, Font font, int fontSize, FontStyle style,
            Vector2 anchoredPos, Vector2 size, TextAnchor align, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            CrispUiText t = go.AddComponent<CrispUiText>();
            t.font = font;
            t.fontSize = fontSize;
            bool isRoboto = font != null && font.name.IndexOf("Roboto", System.StringComparison.OrdinalIgnoreCase) >= 0;
            t.fontStyle = isRoboto ? FontStyle.Normal : style;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.92f);
            sh.effectDistance = new Vector2(1.25f, -1.25f);
            return t;
        }

        private static Sprite BuildMatteWalnutPlaqueSprite()
        {
            const int s = 28;
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 ink = new Color32(36, 22, 13, 250);       // #24160D
            Color32 rimHi = new Color32(174, 135, 72, 252);   // matte antique bronze
            Color32 rimSh = new Color32(104, 76, 42, 252);
            Color32 bgTop = new Color32(74, 49, 30, 242);     // matte walnut
            Color32 bgBot = new Color32(54, 35, 21, 246);

            return MakeSlicedBox(s, clear, ink, rimHi, rimSh, bgTop, bgBot, 7, cornerCut: 3);
        }

        private static Sprite BuildRecessedSkillSlotSprite()
        {
            const int s = 24;
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 ink = new Color32(30, 18, 11, 252);
            Color32 rimHi = new Color32(166, 128, 66, 250);   // calm antique bronze rim
            Color32 rimSh = new Color32(94, 68, 36, 250);
            Color32 bgTop = new Color32(36, 23, 14, 238);     // calm recessed dark cocoa
            Color32 bgBot = new Color32(46, 30, 18, 240);

            return MakeSlicedBox(s, clear, ink, rimHi, rimSh, bgTop, bgBot, 6, cornerCut: 3);
        }

        private static Sprite BuildKeycapPillSprite()
        {
            const int s = 16;
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 ink = new Color32(28, 17, 10, 255);
            Color32 rimHi = new Color32(176, 138, 72, 255);
            Color32 rimSh = new Color32(110, 82, 44, 255);
            Color32 bgTop = new Color32(46, 30, 18, 252);
            Color32 bgBot = new Color32(34, 21, 12, 252);

            return MakeSlicedBox(s, clear, ink, rimHi, rimSh, bgTop, bgBot, 5, cornerCut: 2);
        }

        private static Sprite BuildBarTrackSprite()
        {
            const int s = 12;
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 ink = new Color32(26, 16, 9, 250);
            Color32 rim = new Color32(62, 42, 26, 245);
            Color32 bgTop = new Color32(30, 19, 11, 242);
            Color32 bgBot = new Color32(42, 27, 16, 242);

            return MakeSlicedBox(s, clear, ink, rim, rim, bgTop, bgBot, 3, cornerCut: 0);
        }

        private static Sprite MakeSlicedBox(
            int s, Color32 clear, Color32 ink, Color32 rimHi, Color32 rimSh, Color32 bgTop, Color32 bgBot,
            int borderPx, int cornerCut)
        {
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    if (cornerCut > 0 && dx + dy < cornerCut) { tex.SetPixel(x, y, clear); continue; }
                    if (cornerCut > 0 && dx + dy == cornerCut) { tex.SetPixel(x, y, ink); continue; }

                    int d = Mathf.Min(dx, dy);
                    if (d <= 1) { tex.SetPixel(x, y, ink); continue; }
                    if (d == 2 || d == 3)
                    {
                        bool topOrLeft = (y >= s - 4) || (x <= 3);
                        tex.SetPixel(x, y, d == 2 ? (topOrLeft ? rimHi : rimSh) : (topOrLeft ? bgBot : bgTop));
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

        private static Sprite BuildSolidWhiteSprite()
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels32(new[]
            {
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255)
            });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite BuildLowHpVignetteSprite()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.Clamp01((dist - 0.54f) / 0.62f);
                    float alpha = edge * edge;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        private static void DestroyRuntimeSprite(Sprite sp)
        {
            if (sp == null) return;
            if (sp.texture != null) Destroy(sp.texture);
            Destroy(sp);
        }
    }
}
