using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEngine;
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

        private Sprite _plaqueSprite;
        private Sprite _trackSprite;
        private Sprite _slotFrameSprite;
        private Sprite _keycapSprite;
        private Sprite _solidWhiteSprite;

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
            RefreshDisplay(force: true);
            RefreshEquippedSkills();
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
            DestroyRuntimeSprite(_slotFrameSprite);
            DestroyRuntimeSprite(_keycapSprite);
            DestroyRuntimeSprite(_solidWhiteSprite);
        }

        private static bool IsOnMainMenuScene()
        {
            return string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _canvas == null) return;

            bool showHud = !IsOnMainMenuScene() && !EscMenuHud.IsMenuOpen && !SwordPullCutsceneController.IsPlaying && !IntroCutsceneController.IsPlaying && !ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying && !ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.IsPlaying && !ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying;
            if (_canvas.enabled != showHud) _canvas.enabled = showHud;
            if (!showHud) return;

            if (_staminaFlashTimer > 0f)
                _staminaFlashTimer = Mathf.Max(0f, _staminaFlashTimer - Time.unscaledDeltaTime);

            RefreshDisplay(force: false);
            TickSkillSlotFeedback(Time.deltaTime);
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
            Font font = GameFontProvider.UiBoldFont;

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

            // Compact [1][2][3] Equipped Active Skill Bar tucked cleanly below HP/Stamina/EXP plaque
            BuildEquippedSkillBar(canvasGo.transform, font);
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

        private static void DestroyRuntimeSprite(Sprite sp)
        {
            if (sp == null) return;
            if (sp.texture != null) Destroy(sp.texture);
            Destroy(sp);
        }
    }
}
