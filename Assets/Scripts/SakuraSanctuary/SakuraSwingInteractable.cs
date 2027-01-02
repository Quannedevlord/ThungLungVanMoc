using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.SakuraSanctuary
{
    /// <summary>
    /// Interactive 2.5D Blossom Swing ("Xích Đu Anh Đào") for Thảo Nguyên Anh Đào:
    /// - Gently sways in the spring breeze even when empty, and smoothly damps back to rest after Aren hops off.
    /// - Press [E] near the swing to sit directly on the moving wooden plank seat and swing gently forward &amp; back
    ///   with true harmonic pendulum physics, 2.5D oblique depth + perspective scaling, sliding ground contact shadow,
    ///   foreground rope grip layering, and sakura petals shaking loose from the blossom garland at each apex!
    /// - Hold/tap [W]/[S] or [Up]/[Down] while seated to gently pump the swing slightly higher; press [E]/[Space]/[ESC]/[A]/[D] to hop off.
    /// - Pure UGUI + GameFontProvider (CrispUiText), ZERO TextMeshPro, ZERO OnGUI, New Input System ONLY.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SakuraSwingInteractable : MonoBehaviour
    {
        private static readonly List<SakuraSwingInteractable> ActiveSwings = new List<SakuraSwingInteractable>();
        private static SakuraSwingInteractable _activeSwing;
        private static float _exitGuardUntil;

        // Shared lightweight UGUI interact prompt pill (shown ONLY when walking near empty swing; ZERO box while swinging!)
        private static Canvas _sharedCanvas;
        private static GameObject _promptPillGo;
        private static Text _promptText;
        private static Sprite _whiteSprite;

        public static bool IsAnySwingActive => _activeSwing != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveSwings.Clear();
            _activeSwing = null;
            _exitGuardUntil = 0f;
            _sharedCanvas = null;
            _promptPillGo = null;
            _promptText = null;
            _whiteSprite = null;
        }

        [Header("Articulated Swing Rig")]
        [SerializeField] private Transform swingPivot;
        [SerializeField] private SpriteRenderer frontRopesRenderer;
        [SerializeField] private Transform seatShadowTransform;
        [SerializeField] private SpriteRenderer seatShadowRenderer;
        [SerializeField] private ParticleSystem garlandPetalBurst;

        [Header("Geometry & Camera Framing")]
        [SerializeField] private string swingTitle = "Xích Đu Anh Đào";
        [SerializeField] private float interactRadius = 2.35f;
        [SerializeField] private float anchorLocalY = 1.91125f;
        [SerializeField] private float restRopeDrop = 1.500f;
        [SerializeField] private Vector3 dismountLocalOffset = new Vector3(0f, -0.78f, 0f);
        [SerializeField] private Vector3 cameraFocusWorldOffset = new Vector3(-0.6f, 1.25f, 0f);
        [SerializeField] private float cameraZoomOut = 1.12f;

        [Header("Gentle Harmonic Pendulum Tuning")]
        [SerializeField] private float naturalFrequency = 2.25f;    // ~2.79s peaceful full swing cycle
        [SerializeField] private float cruiseAmplitude = 0.44f;     // ~25 deg graceful visible chill arc
        [SerializeField] private float maxPumpAmplitude = 0.60f;    // ~34 deg when player pumps W/S
        [SerializeField] private float idleBreezeAmplitude = 0.08f; // ~4.5 deg soft empty breeze sway

        private ArenPlayerController _seatedPlayer;
        private ArenChibiVisuals _seatedVisuals;
        private Collider2D[] _playerColliders;
        private bool[] _savedColliderStates;
        private CameraFollow2D _camFollow;
        private Vector3 _savedVisualScale = Vector3.one;
        private bool _savedContactShadowEnabled = true;

        // Live pendulum state (angle > 0 = swinging forward toward camera / South; angle < 0 = backward / North)
        private float _angle;
        private float _angVel;
        private float _targetAmp;
        private float _prevAngVel;
        private float _breezePhase;
        private float _sitElapsed;

        public bool IsOccupied => _seatedPlayer != null;
        public float CurrentAngleRadians => _angle;

        public void Configure(
            Transform pivot,
            SpriteRenderer frontRopesSr,
            Transform shadowTf,
            SpriteRenderer shadowSr,
            ParticleSystem petalBurstPs,
            string title = "Xích Đu Anh Đào")
        {
            swingPivot = pivot;
            frontRopesRenderer = frontRopesSr;
            seatShadowTransform = shadowTf;
            seatShadowRenderer = shadowSr;
            garlandPetalBurst = petalBurstPs;
            swingTitle = title;
        }

        private void Awake()
        {
            _breezePhase = transform.position.x * 0.43f + transform.position.y * 0.27f;
            if (frontRopesRenderer != null) frontRopesRenderer.enabled = false;
        }

        private void OnEnable()
        {
            if (!ActiveSwings.Contains(this)) ActiveSwings.Add(this);
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            ActiveSwings.Remove(this);
            if (_activeSwing == this) ExitSwing(immediate: true);
            if (ActiveSwings.Count == 0 && _promptPillGo != null) _promptPillGo.SetActive(false);
        }

        private void OnDestroy()
        {
            ActiveSwings.Remove(this);
            if (_activeSwing == this) ExitSwing(immediate: true);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_activeSwing == this) ExitSwing(immediate: true);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            EnsureSharedUi();

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            StepPendulumPhysics(dt);

            if (_activeSwing == this)
            {
                TickSeatedInput(dt);
            }
            else if (ActiveSwings.Count > 0 && ActiveSwings[0] == this && _activeSwing == null)
            {
                UpdateClosestPromptAndInput();
            }
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            ApplySwingVisuals();
        }

        private void StepPendulumPhysics(float dt)
        {
            if (dt <= 0f) return;
            float w = naturalFrequency;

            if (_seatedPlayer != null)
            {
                _sitElapsed += dt;
                // Smooth ramp-up from rest over ~1.2s like gently pushing off the grass with feet!
                float ramp = Mathf.Clamp01(_sitElapsed / 1.15f);
                float desiredAmp = Mathf.Lerp(cruiseAmplitude * 0.45f, _targetAmp, ramp * ramp * (3f - 2f * ramp));

                // Gentle optional decay from pumped amplitude back toward cozy cruise amplitude
                _targetAmp = Mathf.MoveTowards(_targetAmp, cruiseAmplitude, dt * 0.032f);

                // True harmonic restoring force + gentle Van-der-Pol energy regulator so amplitude glides smoothly to desiredAmp!
                float energyAmp = Mathf.Sqrt(_angle * _angle + (_angVel / w) * (_angVel / w));
                float ampErr = desiredAmp - energyAmp;
                float drive = Mathf.Clamp(ampErr * 2.2f, -0.95f, 1.35f) * _angVel;
                float accel = -(w * w) * _angle + drive;

                // Subtle kick if started almost dead-still
                if (energyAmp < 0.05f) accel += 1.45f;

                _prevAngVel = _angVel;
                _angVel += accel * dt;
                _angle += _angVel * dt;
                _angle = Mathf.Clamp(_angle, -maxPumpAmplitude * 1.12f, maxPumpAmplitude * 1.12f);

                // Shake 2-3 soft sakura petals loose from the top blossom garland whenever the swing reaches an apex!
                if (_prevAngVel * _angVel <= 0f && Mathf.Abs(_angle) > 0.18f && garlandPetalBurst != null)
                {
                    garlandPetalBurst.Emit(2);
                }
            }
            else
            {
                // Empty swing: smoothly damps down residual momentum from Aren hopping off into a peaceful breeze sway!
                float breezeTarget = Mathf.Sin(Time.time * 1.35f + _breezePhase) * idleBreezeAmplitude
                                   + Mathf.Sin(Time.time * 0.62f + _breezePhase * 1.7f) * (idleBreezeAmplitude * 0.45f);
                float accel = -(w * w) * (_angle - breezeTarget) - 1.35f * _angVel;
                _angVel += accel * dt;
                _angle += _angVel * dt;
            }
        }

        private void ApplySwingVisuals()
        {
            if (swingPivot == null) return;

            float sinA = Mathf.Sin(_angle);
            float cosA = Mathf.Cos(_angle);

            // 2.5D Oblique top-down projection:
            //   Forward swing (angle > 0): moves south (-Y) toward viewer, lifts slightly along arc, grows gently closer in perspective!
            //   Backward swing (angle < 0): moves north (+Y) away from viewer, lifts along arc, recedes gently smaller!
            float liftY = (1f - cosA) * 0.90f;
            float depthOffsetY = -sinA * 1.02f;
            float seatLocalY = anchorLocalY - restRopeDrop + depthOffsetY + liftY;
            float currentDrop = Mathf.Max(0.42f, anchorLocalY - seatLocalY);
            float ropeScaleY = currentDrop / restRopeDrop;
            float perspScale = 1.0f + sinA * 0.13f;
            float subtleRollDeg = Mathf.Sin(Time.time * 1.15f + _breezePhase) * 0.85f + sinA * 2.0f;

            swingPivot.localPosition = new Vector3(0f, anchorLocalY, 0f);
            swingPivot.localScale = new Vector3(perspScale, ropeScaleY, 1f);
            swingPivot.localRotation = Quaternion.Euler(0f, 0f, subtleRollDeg);

            if (frontRopesRenderer != null)
            {
                frontRopesRenderer.enabled = (_seatedPlayer != null);
            }

            // Dynamic sliding ground shadow on grass directly underneath the moving swing seat!
            if (seatShadowTransform != null)
            {
                seatShadowTransform.localPosition = new Vector3(0f, -0.06f - sinA * 0.84f, 0f);
                float heightLift = Mathf.Clamp01(liftY * 1.6f + (_seatedPlayer != null ? 0.08f : 0f));
                float baseW = _seatedPlayer != null ? 1.16f : 0.94f;
                seatShadowTransform.localScale = new Vector3(baseW * (1f - heightLift * 0.14f), 0.92f * (1f - heightLift * 0.14f), 1f);
                if (seatShadowRenderer != null)
                {
                    float a = (_seatedPlayer != null ? 0.95f : 0.68f) * (1f - heightLift * 0.28f);
                    seatShadowRenderer.color = new Color(1f, 1f, 1f, a);
                }
            }

            // Ride Aren smoothly on the moving wooden swing seat!
            if (_seatedPlayer != null)
            {
                Vector3 seatWorld = transform.TransformPoint(new Vector3(0f, seatLocalY, 0f));
                // Seat Aren's hips squarely on top of the honey-cedar board with boots dangling gently over the front edge
                float rootScaleY = Mathf.Abs(transform.lossyScale.y);
                _seatedPlayer.transform.position = seatWorld + new Vector3(0f, -0.19f * perspScale * rootScaleY, 0f);

                if (_seatedVisuals != null && _seatedVisuals.smoothVisualRoot != null)
                {
                    // Gentle seated knee-tuck + live 2.5D perspective breathing + subtle sway tilt!
                    _seatedVisuals.smoothVisualRoot.localScale = new Vector3(
                        _savedVisualScale.x * perspScale,
                        _savedVisualScale.y * perspScale * 0.92f,
                        _savedVisualScale.z);
                    _seatedVisuals.smoothVisualRoot.localRotation = Quaternion.Euler(0f, 0f, subtleRollDeg * 0.75f);
                }
                if (_seatedVisuals != null && _seatedVisuals.contactShadowSR != null)
                {
                    _seatedVisuals.contactShadowSR.enabled = false;
                }
            }
        }

        private static void UpdateClosestPromptAndInput()
        {
            ArenPlayerController player = ArenPlayerController.Instance;
            bool blocked = player == null || player.IsDead || EscMenuHud.IsMenuOpen || SaveSlotMenuHud.IsMenuOpen
                || DialogueBoxHud.IsDialogueOpen || ParchmentDiaryModalHud.IsOpen
                || ScenicViewpointInteractable.IsViewing || Time.timeScale <= 0.001f;

            if (blocked)
            {
                if (_promptPillGo != null && _promptPillGo.activeSelf) _promptPillGo.SetActive(false);
                return;
            }

            SakuraSwingInteractable best = null;
            float bestDist = float.MaxValue;
            Vector2 pPos = player.transform.position;

            for (int i = 0; i < ActiveSwings.Count; i++)
            {
                SakuraSwingInteractable s = ActiveSwings[i];
                if (s == null || !s.isActiveAndEnabled) continue;
                float d = Vector2.Distance(pPos, (Vector2)s.transform.position);
                if (d <= s.interactRadius && d < bestDist)
                {
                    bestDist = d;
                    best = s;
                }
            }

            if (best == null)
            {
                if (_promptPillGo != null && _promptPillGo.activeSelf) _promptPillGo.SetActive(false);
                return;
            }

            if (_promptPillGo != null)
            {
                if (!_promptPillGo.activeSelf) _promptPillGo.SetActive(true);
                if (_promptText != null) _promptText.text = $"[E] Ngồi xích đu — {best.swingTitle}";
            }

            if (Time.unscaledTime < _exitGuardUntil) return;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                best.EnterSwing(player);
            }
        }

        public void EnterSwing(ArenPlayerController player)
        {
            if (player == null || _activeSwing != null) return;
            _activeSwing = this;
            _seatedPlayer = player;
            _sitElapsed = 0f;
            _targetAmp = cruiseAmplitude;
            _exitGuardUntil = Time.unscaledTime + 0.30f;

            player.StopImmediateMovement();
            player.SetFacingFromDirection(Vector2.down);

            _playerColliders = player.GetComponents<Collider2D>();
            _savedColliderStates = new bool[_playerColliders.Length];
            for (int i = 0; i < _playerColliders.Length; i++)
            {
                if (_playerColliders[i] == null) continue;
                _savedColliderStates[i] = _playerColliders[i].enabled;
                if (!_playerColliders[i].isTrigger) _playerColliders[i].enabled = false;
            }

            _seatedVisuals = player.GetComponent<ArenChibiVisuals>();
            if (_seatedVisuals != null)
            {
                if (_seatedVisuals.smoothVisualRoot != null)
                    _savedVisualScale = _seatedVisuals.smoothVisualRoot.localScale;
                if (_seatedVisuals.contactShadowSR != null)
                {
                    _savedContactShadowEnabled = _seatedVisuals.contactShadowSR.enabled;
                    _seatedVisuals.contactShadowSR.enabled = false;
                }
            }

            // Give an inviting initial gentle push forward so the swing glides smoothly right away!
            if (Mathf.Abs(_angVel) < 0.50f) _angVel = 0.85f;

            if (_camFollow == null)
                _camFollow = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : FindFirstObjectByType<CameraFollow2D>();
            if (_camFollow != null)
            {
                _camFollow.BeginCinematicOverride(transform.position + cameraFocusWorldOffset, cameraZoomOut, panSpeed: 2.2f);
            }

            if (_promptPillGo != null) _promptPillGo.SetActive(false);
            ApplySwingVisuals();
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
        }

        private void TickSeatedInput(float dt)
        {
            if (_seatedPlayer == null || _seatedPlayer.IsDead || EscMenuHud.IsMenuOpen || SaveSlotMenuHud.IsMenuOpen)
            {
                ExitSwing(immediate: false);
                return;
            }

            _seatedPlayer.StopImmediateMovement();

            if (Time.unscaledTime < _exitGuardUntil) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            // Optional cozy pumping with W/S or Up/Down while swinging!
            bool pumpForward = kb.sKey.isPressed || kb.downArrowKey.isPressed;
            bool pumpBack = kb.wKey.isPressed || kb.upArrowKey.isPressed;
            if (pumpForward || pumpBack)
            {
                _targetAmp = Mathf.MoveTowards(_targetAmp, maxPumpAmplitude, dt * 0.24f);
            }

            // Clean dismount on E / Space / ESC / A / D / Left / Right
            bool exitPressed =
                kb.eKey.wasPressedThisFrame ||
                kb.spaceKey.wasPressedThisFrame ||
                kb.escapeKey.wasPressedThisFrame ||
                kb.aKey.wasPressedThisFrame ||
                kb.dKey.wasPressedThisFrame ||
                kb.leftArrowKey.wasPressedThisFrame ||
                kb.rightArrowKey.wasPressedThisFrame;

            if (exitPressed)
            {
                ExitSwing(immediate: false);
            }
        }

        public void ExitSwing(bool immediate)
        {
            if (_activeSwing == this) _activeSwing = null;
            _exitGuardUntil = Time.unscaledTime + 0.30f;

            if (_seatedPlayer != null)
            {
                // Restore Aren cleanly on the lush meadow grass right in front of the swing!
                _seatedPlayer.transform.position = transform.TransformPoint(dismountLocalOffset);
                _seatedPlayer.SetFacingFromDirection(Vector2.down);

                if (_seatedVisuals != null)
                {
                    if (_seatedVisuals.smoothVisualRoot != null)
                    {
                        _seatedVisuals.smoothVisualRoot.localScale = _savedVisualScale;
                        _seatedVisuals.smoothVisualRoot.localRotation = Quaternion.identity;
                    }
                    if (_seatedVisuals.contactShadowSR != null)
                    {
                        _seatedVisuals.contactShadowSR.enabled = _savedContactShadowEnabled;
                    }
                }
                if (_playerColliders != null && _savedColliderStates != null)
                {
                    for (int i = 0; i < _playerColliders.Length && i < _savedColliderStates.Length; i++)
                        if (_playerColliders[i] != null) _playerColliders[i].enabled = _savedColliderStates[i];
                }
            }

            _seatedPlayer = null;
            _seatedVisuals = null;
            _playerColliders = null;
            _savedColliderStates = null;

            if (frontRopesRenderer != null) frontRopesRenderer.enabled = false;

            if (_camFollow != null)
            {
                if (immediate) _camFollow.SnapEndCinematicOverride();
                else _camFollow.EndCinematicOverride(returnSpeed: 3.4f);
            }
        }

        private static void EnsureSharedUi()
        {
            if (_sharedCanvas != null) return;

            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.filterMode = FilterMode.Point;
            tex.Apply(false, true);
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);

            GameObject canvasGo = new GameObject("[SakuraSwing_PromptCanvas]");
            _sharedCanvas = canvasGo.AddComponent<Canvas>();
            _sharedCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _sharedCanvas.sortingOrder = 85;
            _sharedCanvas.pixelPerfect = true;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _promptPillGo = new GameObject("SwingPromptPill", typeof(RectTransform));
            _promptPillGo.transform.SetParent(canvasGo.transform, false);
            RectTransform prt = (RectTransform)_promptPillGo.transform;
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 76f);
            prt.sizeDelta = new Vector2(540f, 46f);

            Image pBg = _promptPillGo.AddComponent<Image>();
            pBg.sprite = _whiteSprite;
            pBg.color = new Color(0.16f, 0.11f, 0.16f, 0.86f);
            pBg.raycastTarget = false;
            Outline pOut = _promptPillGo.AddComponent<Outline>();
            pOut.effectColor = new Color(0.98f, 0.78f, 0.86f, 0.92f);
            pOut.effectDistance = new Vector2(2f, -2f);

            GameObject tGo = new GameObject("SwingPromptText", typeof(RectTransform));
            tGo.transform.SetParent(_promptPillGo.transform, false);
            CrispUiText t = tGo.AddComponent<CrispUiText>();
            t.font = GameFontProvider.UiBoldFont;
            t.fontSize = 21;
            t.color = new Color(1.00f, 0.95f, 0.97f, 1f);
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            Shadow sh = tGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.78f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            RectTransform trt = t.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14f, 4f);
            trt.offsetMax = new Vector2(-14f, -4f);
            _promptText = t;

            _promptPillGo.SetActive(false);
        }
    }
}
