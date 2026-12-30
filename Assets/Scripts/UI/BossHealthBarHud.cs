using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Wide bottom-center Soulslike Boss HP Bar (UGUI + GameFontProvider, zero TextMeshPro).
    /// - Primary support for BossGuardianController (2-phase Map 1D Boss), with fallback for RpgEnemyController.IsBoss.
    /// - Features: delayed trailing ghost damage bar, 50% phase marker tick &amp; diamond, glowing flash on
    ///   Phase Transition, Phase 2 title &amp; void-crimson palette shift, and clean hiding during menus/cutscenes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossHealthBarHud : MonoBehaviour
    {
        private static BossHealthBarHud _instance;

        private Canvas _canvas;
        private CanvasGroup _rootGroup;
        private RectTransform _containerRt;
        private Image _outerBorderImg;
        private Image _flashOverlayImg;
        private Image _ghostFillImg;
        private Image _hpFillImg;
        private Image _phaseMarkerLineImg;
        private Image _phaseMarkerDiamondImg;
        private RectTransform _phaseMarkerRt;
        private Text _bossNameText;
        private Text _hpValueText;
        private Text _phaseTagText;

        private BossGuardianController _trackedGuardian;
        private ThungLungVanMoc.Chapter2.AncientTreeGuardianBoss _trackedTreeBoss;
        private RpgEnemyController _trackedLegacyBoss;
        private float _rescanTimer;
        private float _currentAlpha;
        private float _lastHpRatio = 1f;
        private float _ghostRatio = 1f;
        private float _ghostDelayTimer;
        private float _transitionFlashTimer;
        private bool _wasPhase2;

        private static readonly Color Phase1FillColor = new Color(0.74f, 0.14f, 0.24f, 1f);
        private static readonly Color Phase2FillColor = new Color(0.659f, 0.196f, 0.361f, 1f); // #A8325C rich wine-crimson
        private static readonly Color GhostBarColor = new Color(0.96f, 0.78f, 0.36f, 0.92f);
        private static readonly Color Phase1BorderColor = new Color(0.68f, 0.54f, 0.32f, 0.96f);
        private static readonly Color Phase2BorderColor = new Color(0.420f, 0.247f, 0.627f, 0.98f); // #6B3FA0 deep royal plum
        private static readonly Color Phase1TitleColor = new Color(0.98f, 0.92f, 0.78f, 1f);
        private static readonly Color Phase2TitleColor = new Color(0.95f, 0.80f, 0.84f, 1f);

        private const float BarWidth = 860f;
        private const float BarHeight = 22f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureExists()
        {
            if (_instance != null) return;
            GameObject host = new GameObject("[BossHealthBarHud]");
            _instance = host.AddComponent<BossHealthBarHud>();
            DontDestroyOnLoad(host);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUi();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnsubscribeGuardian();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UnsubscribeGuardian();
            _trackedGuardian = null;
            _trackedTreeBoss = null;
            _trackedLegacyBoss = null;
            _rescanTimer = 0f;
            ForceHideImmediate();
        }

        private void ForceHideImmediate()
        {
            _currentAlpha = 0f;
            _lastHpRatio = 1f;
            _ghostRatio = 1f;
            _ghostDelayTimer = 0f;
            _transitionFlashTimer = 0f;
            _wasPhase2 = false;
            if (_rootGroup != null) _rootGroup.alpha = 0f;
            if (_flashOverlayImg != null) _flashOverlayImg.color = new Color(0.56f, 0.11f, 0.23f, 0f);
            if (_containerRt != null) _containerRt.localScale = Vector3.one;
        }

        private void SubscribeGuardian(BossGuardianController boss)
        {
            if (_trackedGuardian == boss) return;
            UnsubscribeGuardian();
            _trackedGuardian = boss;
            if (_trackedGuardian != null)
            {
                _trackedGuardian.OnPhaseTransitionStarted += HandlePhaseTransitionFlash;
                _trackedGuardian.OnPhase2Entered += HandlePhaseTransitionFlash;
                _lastHpRatio = _trackedGuardian.HpRatio;
                _ghostRatio = _lastHpRatio;
                _wasPhase2 = _trackedGuardian.IsPhase2;
            }
        }

        private void UnsubscribeGuardian()
        {
            if (_trackedGuardian != null)
            {
                _trackedGuardian.OnPhaseTransitionStarted -= HandlePhaseTransitionFlash;
                _trackedGuardian.OnPhase2Entered -= HandlePhaseTransitionFlash;
            }
            if (_trackedTreeBoss != null)
            {
                _trackedTreeBoss.OnPhaseChanged -= HandleTreeBossPhaseChanged;
            }
        }

        private void HandleTreeBossPhaseChanged(int phase)
        {
            if (phase >= 2) _transitionFlashTimer = 1.15f;
        }

        private void HandlePhaseTransitionFlash()
        {
            _transitionFlashTimer = 1.15f;
        }

        private void Update()
        {
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            string activeScene = SceneManager.GetActiveScene().name;
            bool playerDead = ArenPlayerController.Instance != null && ArenPlayerController.Instance.IsDead;
            if (playerDead)
            {
                ForceHideImmediate();
                return;
            }

            bool blockedByOverlay =
                string.Equals(activeScene, "MainMenu", System.StringComparison.OrdinalIgnoreCase) ||
                EscMenuHud.IsMenuOpen ||
                SaveSlotMenuHud.IsMenuOpen ||
                DialogueBoxHud.IsDialogueOpen ||
                SwordPullCutsceneController.IsPlaying ||
                ThungLungVanMoc.Chapter2.AncientTreeIntroCutscene.HideBossHealthBar ||
                ThungLungVanMoc.Chapter2.AncientTreeVictoryCutscene.IsPlaying ||
                BossCutsceneHud.HideBossHealthBar;

            _rescanTimer -= udt;
            if (_rescanTimer <= 0f)
            {
                _rescanTimer = 0.45f;
                RefreshBossReference();
            }

            bool hasActiveBoss = false;
            float hpRatio = 0f;
            int currentHp = 0;
            int maxHp = 1;
            float phaseThreshold = 0.50f;
            bool isPhase2 = false;
            bool isTransitioning = false;
            string title = "Hộ Vệ Cổ Điện";

            bool isDying = false;
            int treeBossPhase = 0;
            if (_trackedGuardian != null && _trackedGuardian.isActiveAndEnabled && _trackedGuardian.IsEngaged &&
                _trackedGuardian.CurrentState != BossGuardianController.BossState.Dormant &&
                _trackedGuardian.CurrentState != BossGuardianController.BossState.Intro &&
                _trackedGuardian.CurrentState != BossGuardianController.BossState.Defeated)
            {
                hasActiveBoss = true;
                currentHp = _trackedGuardian.CurrentHp;
                maxHp = Mathf.Max(1, _trackedGuardian.MaxHp);
                hpRatio = _trackedGuardian.HpRatio;
                phaseThreshold = _trackedGuardian.Phase2Threshold;
                isPhase2 = _trackedGuardian.IsPhase2 || _wasPhase2;
                isTransitioning = _trackedGuardian.CurrentState == BossGuardianController.BossState.PhaseTransition;
                isDying = _trackedGuardian.CurrentState == BossGuardianController.BossState.DeathSequence;
                title = _trackedGuardian.DisplayTitle;
            }
            else if (_trackedTreeBoss != null && _trackedTreeBoss.isActiveAndEnabled && _trackedTreeBoss.IsEngaged && !_trackedTreeBoss.IsDead)
            {
                hasActiveBoss = true;
                currentHp = _trackedTreeBoss.CurrentHp;
                maxHp = Mathf.Max(1, _trackedTreeBoss.MaxHp);
                hpRatio = _trackedTreeBoss.HpRatio;
                treeBossPhase = _trackedTreeBoss.CurrentPhase;
                phaseThreshold = treeBossPhase == 1 ? _trackedTreeBoss.Phase2Threshold : _trackedTreeBoss.Phase3Threshold;
                isPhase2 = treeBossPhase >= 2;
                isTransitioning = _trackedTreeBoss.IsTransitioning;
                title = _trackedTreeBoss.DisplayTitle;
            }
            else if (_trackedLegacyBoss != null && _trackedLegacyBoss.isActiveAndEnabled && !_trackedLegacyBoss.IsDead)
            {
                hasActiveBoss = true;
                currentHp = _trackedLegacyBoss.CurrentHp;
                maxHp = Mathf.Max(1, _trackedLegacyBoss.MaxHp);
                hpRatio = Mathf.Clamp01((float)currentHp / maxHp);
                title = string.IsNullOrEmpty(_trackedLegacyBoss.BossDisplayName) ? "Hộ Vệ Cổ Điện" : _trackedLegacyBoss.BossDisplayName;
            }

            float targetAlpha = (hasActiveBoss && !blockedByOverlay) ? 1f : 0f;
            _currentAlpha = Mathf.MoveTowards(_currentAlpha, targetAlpha, udt * (targetAlpha > _currentAlpha ? 3.2f : 5.5f));
            if (_rootGroup != null) _rootGroup.alpha = _currentAlpha;

            if (!hasActiveBoss || _currentAlpha <= 0.005f) return;

            if (isPhase2 && !_wasPhase2)
            {
                _wasPhase2 = true;
                _transitionFlashTimer = Mathf.Max(_transitionFlashTimer, 1.0f);
            }

            // Update delayed trailing ghost damage bar
            if (hpRatio < _lastHpRatio - 0.0005f)
            {
                _ghostDelayTimer = 0.36f;
            }
            else if (hpRatio > _ghostRatio)
            {
                _ghostRatio = hpRatio;
            }
            _lastHpRatio = hpRatio;

            if (_ghostDelayTimer > 0f)
            {
                _ghostDelayTimer -= udt;
            }
            else if (_ghostRatio > hpRatio)
            {
                _ghostRatio = Mathf.MoveTowards(_ghostRatio, hpRatio, udt * 0.42f);
            }

            // Apply fill bars cleanly
            if (_hpFillImg != null)
            {
                _hpFillImg.fillAmount = hpRatio;
                Color baseFill = isPhase2 ? Phase2FillColor : Phase1FillColor;
                if (isTransitioning)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f);
                    baseFill = Color.Lerp(baseFill, new Color(0.88f, 0.52f, 0.62f, 1f), pulse * 0.45f);
                }
                _hpFillImg.color = baseFill;
            }
            if (_ghostFillImg != null)
            {
                _ghostFillImg.fillAmount = Mathf.Max(hpRatio, _ghostRatio);
                _ghostFillImg.color = (isPhase2 && isDying)
                    ? new Color(0.56f, 0.11f, 0.23f, 0.86f)
                    : GhostBarColor;
            }

            // Update 50% phase marker position & state
            if (_phaseMarkerRt != null)
            {
                float clampedThresh = Mathf.Clamp(phaseThreshold, 0.1f, 0.9f);
                _phaseMarkerRt.anchorMin = new Vector2(clampedThresh, 0.5f);
                _phaseMarkerRt.anchorMax = new Vector2(clampedThresh, 0.5f);
                _phaseMarkerRt.anchoredPosition = Vector2.zero;
            }
            if (_phaseMarkerLineImg != null && _phaseMarkerDiamondImg != null)
            {
                bool showMarker = _trackedGuardian != null || (_trackedTreeBoss != null && treeBossPhase < 3);
                _phaseMarkerLineImg.enabled = showMarker;
                _phaseMarkerDiamondImg.enabled = showMarker;
                if (showMarker)
                {
                    float markerAlpha = (isPhase2 && _trackedGuardian != null) ? 0.32f : 0.96f;
                    _phaseMarkerLineImg.color = new Color(1f, 0.88f, 0.56f, markerAlpha);
                    _phaseMarkerDiamondImg.color = (isPhase2 && _trackedGuardian != null)
                        ? new Color(1f, 0.36f, 0.68f, 0.45f)
                        : new Color(1f, 0.84f, 0.42f, 0.98f);
                }
            }

            // Frame, title & transition flash
            if (_bossNameText != null)
            {
                _bossNameText.text = title;
                _bossNameText.color = isPhase2 ? Phase2TitleColor : Phase1TitleColor;
            }
            if (_hpValueText != null)
            {
                _hpValueText.text = $"{currentHp} / {maxHp}";
            }
            if (_phaseTagText != null)
            {
                if (_trackedGuardian != null)
                {
                    _phaseTagText.text = isTransitioning
                        ? "GIAI ĐOẠN II — THỨC TỈNH"
                        : (isPhase2 ? "GIAI ĐOẠN II" : "GIAI ĐOẠN I");
                    _phaseTagText.color = isPhase2 || isTransitioning
                        ? new Color(1f, 0.46f, 0.78f, 0.96f)
                        : new Color(0.84f, 0.76f, 0.60f, 0.90f);
                }
                else if (_trackedTreeBoss != null)
                {
                    _phaseTagText.text = isTransitioning
                        ? (treeBossPhase == 3 ? "GIAI ĐOẠN III — ĐIÊN LOẠN" : "GIAI ĐOẠN II — MƯA BÀO TỬ")
                        : (treeBossPhase == 3 ? "GIAI ĐOẠN III" : (treeBossPhase == 2 ? "GIAI ĐOẠN II" : "GIAI ĐOẠN I"));
                    _phaseTagText.color = treeBossPhase == 3
                        ? new Color(1.0f, 0.42f, 0.68f, 0.98f)
                        : (treeBossPhase == 2 ? new Color(0.84f, 0.56f, 1.0f, 0.96f) : new Color(0.54f, 0.98f, 0.80f, 0.94f));
                }
                else
                {
                    _phaseTagText.text = string.Empty;
                }
            }

            if (_outerBorderImg != null)
            {
                _outerBorderImg.color = isPhase2 ? Phase2BorderColor : Phase1BorderColor;
            }

            if (_transitionFlashTimer > 0f)
            {
                _transitionFlashTimer = Mathf.Max(0f, _transitionFlashTimer - udt);
                float ft = _transitionFlashTimer / 1.15f;
                if (_flashOverlayImg != null)
                {
                    _flashOverlayImg.color = new Color(1f, 0.44f, 0.78f, ft * 0.72f);
                }
                if (_containerRt != null)
                {
                    float punch = 1f + Mathf.Sin(ft * Mathf.PI) * 0.032f;
                    _containerRt.localScale = new Vector3(punch, punch, 1f);
                }
            }
            else
            {
                if (_flashOverlayImg != null) _flashOverlayImg.color = new Color(0.56f, 0.11f, 0.23f, 0f);
                if (_containerRt != null) _containerRt.localScale = Vector3.one;
            }
        }

        private void RefreshBossReference()
        {
            BossGuardianController guardian = BossGuardianController.ActiveInstance;
            if (guardian == null) guardian = FindFirstObjectByType<BossGuardianController>();
            if (guardian != null)
            {
                SubscribeGuardian(guardian);
                _trackedTreeBoss = null;
                _trackedLegacyBoss = null;
                return;
            }

            ThungLungVanMoc.Chapter2.AncientTreeGuardianBoss treeBoss = ThungLungVanMoc.Chapter2.AncientTreeGuardianBoss.ActiveInstance;
            if (treeBoss == null) treeBoss = FindFirstObjectByType<ThungLungVanMoc.Chapter2.AncientTreeGuardianBoss>();
            if (treeBoss != null)
            {
                if (_trackedTreeBoss != treeBoss)
                {
                    UnsubscribeGuardian();
                    _trackedGuardian = null;
                    _trackedTreeBoss = treeBoss;
                    _trackedTreeBoss.OnPhaseChanged += HandleTreeBossPhaseChanged;
                    _lastHpRatio = _trackedTreeBoss.HpRatio;
                    _ghostRatio = _lastHpRatio;
                    _wasPhase2 = _trackedTreeBoss.CurrentPhase >= 2;
                }
                _trackedLegacyBoss = null;
                return;
            }

            UnsubscribeGuardian();
            _trackedGuardian = null;
            _trackedTreeBoss = null;

            RpgEnemyController[] enemies = FindObjectsByType<RpgEnemyController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            _trackedLegacyBoss = null;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && enemies[i].IsBoss && !enemies[i].IsDead)
                {
                    _trackedLegacyBoss = enemies[i];
                    break;
                }
            }
        }

        // =========================================================================
        // Procedural UGUI Construction (100% UGUI + GameFontProvider, No TMP)
        // =========================================================================

        private void BuildUi()
        {
            GameObject canvasGo = new GameObject("BossHealthBarCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 115;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _rootGroup = canvasGo.AddComponent<CanvasGroup>();
            _rootGroup.alpha = 0f;
            _rootGroup.interactable = false;
            _rootGroup.blocksRaycasts = false;

            // Bottom-center Soulslike container
            GameObject container = new GameObject("BossBarContainer", typeof(RectTransform));
            container.transform.SetParent(canvasGo.transform, false);
            _containerRt = container.GetComponent<RectTransform>();
            _containerRt.anchorMin = new Vector2(0.5f, 0f);
            _containerRt.anchorMax = new Vector2(0.5f, 0f);
            _containerRt.pivot = new Vector2(0.5f, 0f);
            _containerRt.sizeDelta = new Vector2(BarWidth + 28f, 88f);
            _containerRt.anchoredPosition = new Vector2(0f, 44f);

            // Title row (left: boss name, right: Phase tag + numeric HP)
            _bossNameText = CreateText(container.transform, "BossName", "Hộ Vệ Cổ Điện", 24, TextAnchor.LowerLeft, Phase1TitleColor, true);
            RectTransform nameRt = _bossNameText.rectTransform;
            nameRt.anchorMin = new Vector2(0f, 1f);
            nameRt.anchorMax = new Vector2(0.74f, 1f);
            nameRt.pivot = new Vector2(0f, 1f);
            nameRt.offsetMin = new Vector2(14f, -38f);
            nameRt.offsetMax = new Vector2(0f, -2f);

            _phaseTagText = CreateText(container.transform, "PhaseTag", "GIAI ĐOẠN I", 15, TextAnchor.LowerRight, new Color(0.84f, 0.76f, 0.60f, 0.90f), true);
            RectTransform phaseRt = _phaseTagText.rectTransform;
            phaseRt.anchorMin = new Vector2(0.68f, 1f);
            phaseRt.anchorMax = new Vector2(1f, 1f);
            phaseRt.pivot = new Vector2(1f, 1f);
            phaseRt.offsetMin = new Vector2(0f, -36f);
            phaseRt.offsetMax = new Vector2(-14f, -4f);

            // Outer ornate dark-bronze / void-magenta frame
            GameObject frameGo = new GameObject("BarFrame", typeof(RectTransform));
            frameGo.transform.SetParent(container.transform, false);
            RectTransform frameRt = frameGo.GetComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(0.5f, 0f);
            frameRt.anchorMax = new Vector2(0.5f, 0f);
            frameRt.pivot = new Vector2(0.5f, 0f);
            frameRt.sizeDelta = new Vector2(BarWidth + 12f, BarHeight + 10f);
            frameRt.anchoredPosition = new Vector2(0f, 18f);
            _outerBorderImg = frameGo.AddComponent<Image>();
            _outerBorderImg.color = Phase1BorderColor;

            // Inner dark recessed trough
            GameObject bgGo = new GameObject("BarTrackBg", typeof(RectTransform));
            bgGo.transform.SetParent(frameGo.transform, false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(3f, 3f);
            bgRt.offsetMax = new Vector2(-3f, -3f);
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.05f, 0.10f, 0.94f);

            Sprite whiteFillSprite = CreateSolidWhiteSprite();

            // Delayed trailing ghost damage bar
            GameObject ghostGo = new GameObject("GhostFill", typeof(RectTransform));
            ghostGo.transform.SetParent(bgGo.transform, false);
            RectTransform ghostRt = ghostGo.GetComponent<RectTransform>();
            ghostRt.anchorMin = Vector2.zero;
            ghostRt.anchorMax = Vector2.one;
            ghostRt.offsetMin = new Vector2(2f, 2f);
            ghostRt.offsetMax = new Vector2(-2f, -2f);
            _ghostFillImg = ghostGo.AddComponent<Image>();
            _ghostFillImg.sprite = whiteFillSprite;
            _ghostFillImg.type = Image.Type.Filled;
            _ghostFillImg.fillMethod = Image.FillMethod.Horizontal;
            _ghostFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            _ghostFillImg.fillAmount = 1f;
            _ghostFillImg.color = GhostBarColor;

            // Primary HP bar
            GameObject hpGo = new GameObject("HpFill", typeof(RectTransform));
            hpGo.transform.SetParent(bgGo.transform, false);
            RectTransform hpRt = hpGo.GetComponent<RectTransform>();
            hpRt.anchorMin = Vector2.zero;
            hpRt.anchorMax = Vector2.one;
            hpRt.offsetMin = new Vector2(2f, 2f);
            hpRt.offsetMax = new Vector2(-2f, -2f);
            _hpFillImg = hpGo.AddComponent<Image>();
            _hpFillImg.sprite = whiteFillSprite;
            _hpFillImg.type = Image.Type.Filled;
            _hpFillImg.fillMethod = Image.FillMethod.Horizontal;
            _hpFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            _hpFillImg.fillAmount = 1f;
            _hpFillImg.color = Phase1FillColor;

            // Subtle top specular bevel along bar
            GameObject glossGo = new GameObject("TopSpecular", typeof(RectTransform));
            glossGo.transform.SetParent(bgGo.transform, false);
            RectTransform glossRt = glossGo.GetComponent<RectTransform>();
            glossRt.anchorMin = new Vector2(0f, 0.62f);
            glossRt.anchorMax = new Vector2(1f, 1f);
            glossRt.offsetMin = new Vector2(2f, 0f);
            glossRt.offsetMax = new Vector2(-2f, -2f);
            Image glossImg = glossGo.AddComponent<Image>();
            glossImg.color = new Color(1f, 1f, 1f, 0.13f);

            // 50% Phase Marker tick + rotated diamond pip
            GameObject markerGo = new GameObject("Phase50Marker", typeof(RectTransform));
            markerGo.transform.SetParent(bgGo.transform, false);
            _phaseMarkerRt = markerGo.GetComponent<RectTransform>();
            _phaseMarkerRt.anchorMin = new Vector2(0.5f, 0.5f);
            _phaseMarkerRt.anchorMax = new Vector2(0.5f, 0.5f);
            _phaseMarkerRt.sizeDelta = new Vector2(4f, BarHeight + 10f);

            _phaseMarkerLineImg = markerGo.AddComponent<Image>();
            _phaseMarkerLineImg.color = new Color(1f, 0.88f, 0.56f, 0.96f);

            GameObject diamondGo = new GameObject("Phase50Diamond", typeof(RectTransform));
            diamondGo.transform.SetParent(markerGo.transform, false);
            RectTransform diamondRt = diamondGo.GetComponent<RectTransform>();
            diamondRt.anchorMin = new Vector2(0.5f, 0.5f);
            diamondRt.anchorMax = new Vector2(0.5f, 0.5f);
            diamondRt.sizeDelta = new Vector2(11f, 11f);
            diamondRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _phaseMarkerDiamondImg = diamondGo.AddComponent<Image>();
            _phaseMarkerDiamondImg.color = new Color(1f, 0.84f, 0.42f, 0.98f);

            // Glowing flash overlay across bar on Phase Transition
            GameObject flashGo = new GameObject("TransitionFlash", typeof(RectTransform));
            flashGo.transform.SetParent(frameGo.transform, false);
            RectTransform flashRt = flashGo.GetComponent<RectTransform>();
            flashRt.anchorMin = Vector2.zero;
            flashRt.anchorMax = Vector2.one;
            flashRt.offsetMin = new Vector2(-6f, -6f);
            flashRt.offsetMax = new Vector2(6f, 6f);
            _flashOverlayImg = flashGo.AddComponent<Image>();
            _flashOverlayImg.color = new Color(1f, 0.44f, 0.78f, 0f);

            // Crisp HP numeric readout centered below bar
            _hpValueText = CreateText(container.transform, "HpValue", "2000 / 2000", 14, TextAnchor.UpperCenter, new Color(0.90f, 0.86f, 0.80f, 0.88f), false);
            RectTransform hpValRt = _hpValueText.rectTransform;
            hpValRt.anchorMin = new Vector2(0.5f, 0f);
            hpValRt.anchorMax = new Vector2(0.5f, 0f);
            hpValRt.pivot = new Vector2(0.5f, 0f);
            hpValRt.sizeDelta = new Vector2(260f, 18f);
            hpValRt.anchoredPosition = new Vector2(0f, -1f);
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor align, Color color, bool bold)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = bold ? GameFontProvider.UiBoldFont : GameFontProvider.UiBodyFont;
            t.text = content;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.88f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        private static Sprite CreateSolidWhiteSprite()
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.filterMode = FilterMode.Point;
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }
    }
}
