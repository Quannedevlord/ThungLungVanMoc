using System.Collections.Generic;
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
    /// Interactive chill scenic resting spot ("[E] Ngồi ngắm cảnh") for Thảo Nguyên Anh Đào:
    /// - Smoothly pans &amp; zooms the camera outward via CameraFollow2D.BeginCinematicOverride() so the player can
    ///   admire the sakura canopy, Koi reflection lake, or Northern fantasy cloud-sea overlook.
    /// - Pure UGUI + GameFontProvider (CrispUiText), ZERO TextMeshPro, ZERO OnGUI, New Input System ONLY.
    /// - Exits gracefully on [E] / [Space] / [ESC] / any WASD/Arrow movement key, OnDisable, OnDestroy, or sceneLoaded.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScenicViewpointInteractable : MonoBehaviour
    {
        private static readonly List<ScenicViewpointInteractable> ActiveSpots = new List<ScenicViewpointInteractable>();
        private static ScenicViewpointInteractable _currentViewing;
        private static float _exitGuardUntil;

        // Shared lightweight UGUI overlay (bottom interact prompt pill only — ZERO dialogue/caption box while sitting!)
        private static Canvas _sharedCanvas;
        private static GameObject _promptPillGo;
        private static Text _promptText;
        private static Sprite _whiteSprite;

        public static bool IsViewing => _currentViewing != null || SakuraSwingInteractable.IsAnySwingActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveSpots.Clear();
            _currentViewing = null;
            _exitGuardUntil = 0f;
            _sharedCanvas = null;
            _promptPillGo = null;
            _promptText = null;
            _whiteSprite = null;
        }

        [Header("Scenic Viewpoint Config")]
        [SerializeField] private string viewpointTitle = "Đài Vọng Cảnh Biển Mây";
        [SerializeField] private string viewpointPoem = "Gió thoảng qua tán anh đào, biển mây trôi lững lờ phía chân trời.";
        [SerializeField] private float interactRadius = 2.05f;
        [SerializeField] private Vector3 seatLocalOffset = Vector3.zero;
        [SerializeField] private Vector2 seatFacingDir = Vector2.down;
        [SerializeField] private Vector3 cameraFocusWorldOffset = new Vector3(0f, 3.8f, 0f);
        [SerializeField] private float cameraZoomOut = 1.24f;

        private CameraFollow2D _camFollow;

        public void Configure(
            string title,
            string poem,
            float radius,
            Vector3 seatOffset,
            Vector3 camFocusOffset,
            float zoomOut = 1.24f,
            Vector2? facingDirection = null)
        {
            viewpointTitle = title;
            viewpointPoem = poem;
            interactRadius = radius;
            seatLocalOffset = seatOffset;
            seatFacingDir = facingDirection.HasValue && facingDirection.Value.sqrMagnitude > 0.01f
                ? facingDirection.Value.normalized
                : Vector2.down;
            cameraFocusWorldOffset = camFocusOffset;
            cameraZoomOut = Mathf.Clamp(zoomOut, 0.95f, 1.25f);
        }

        private void OnEnable()
        {
            if (!ActiveSpots.Contains(this)) ActiveSpots.Add(this);
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            ActiveSpots.Remove(this);
            if (_currentViewing == this) ExitViewing(immediate: true);
            if (ActiveSpots.Count == 0 && _promptPillGo != null) _promptPillGo.SetActive(false);
        }

        private void OnDestroy()
        {
            ActiveSpots.Remove(this);
            if (_currentViewing == this) ExitViewing(immediate: true);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_currentViewing == this) ExitViewing(immediate: true);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            EnsureSharedUi();

            if (_currentViewing == this)
            {
                TickViewingMode();
                return;
            }

            // Only the first spot in the list drives shared prompt proximity to prevent UI flicker
            if (ActiveSpots.Count > 0 && ActiveSpots[0] == this && _currentViewing == null)
            {
                UpdateClosestPromptAndInput();
            }
        }

        private static void UpdateClosestPromptAndInput()
        {
            ArenPlayerController player = ArenPlayerController.Instance;
            bool blocked = player == null || player.IsDead || EscMenuHud.IsMenuOpen || SaveSlotMenuHud.IsMenuOpen
                || DialogueBoxHud.IsDialogueOpen || ParchmentDiaryModalHud.IsOpen || SakuraSwingInteractable.IsAnySwingActive || Time.timeScale <= 0.001f;

            if (blocked)
            {
                if (_promptPillGo != null && _promptPillGo.activeSelf) _promptPillGo.SetActive(false);
                return;
            }

            ScenicViewpointInteractable best = null;
            float bestDist = float.MaxValue;
            Vector2 pPos = player.transform.position;

            for (int i = 0; i < ActiveSpots.Count; i++)
            {
                ScenicViewpointInteractable s = ActiveSpots[i];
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
                if (_promptText != null) _promptText.text = $"[E] Ngồi ngắm cảnh — {best.viewpointTitle}";
            }

            if (Time.unscaledTime < _exitGuardUntil) return;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                best.EnterViewing(player);
            }
        }

        public void EnterViewing(ArenPlayerController player)
        {
            if (player == null || _currentViewing != null) return;
            _currentViewing = this;
            _exitGuardUntil = Time.unscaledTime + 0.30f;

            player.StopImmediateMovement();
            player.transform.position = transform.position + seatLocalOffset;
            player.SetFacingFromDirection(seatFacingDir);

            if (_camFollow == null)
                _camFollow = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : FindFirstObjectByType<CameraFollow2D>();

            if (_camFollow != null)
            {
                _camFollow.BeginCinematicOverride(transform.position + cameraFocusWorldOffset, cameraZoomOut, panSpeed: 2.15f);
            }

            if (_promptPillGo != null) _promptPillGo.SetActive(false);

            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
        }

        private void TickViewingMode()
        {
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead || EscMenuHud.IsMenuOpen || SaveSlotMenuHud.IsMenuOpen)
            {
                ExitViewing(immediate: false);
                return;
            }

            player.StopImmediateMovement();

            if (Time.unscaledTime < _exitGuardUntil) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                bool exitPressed =
                    kb.eKey.wasPressedThisFrame ||
                    kb.spaceKey.wasPressedThisFrame ||
                    kb.escapeKey.wasPressedThisFrame ||
                    kb.wKey.wasPressedThisFrame ||
                    kb.aKey.wasPressedThisFrame ||
                    kb.sKey.wasPressedThisFrame ||
                    kb.dKey.wasPressedThisFrame ||
                    kb.upArrowKey.wasPressedThisFrame ||
                    kb.downArrowKey.wasPressedThisFrame ||
                    kb.leftArrowKey.wasPressedThisFrame ||
                    kb.rightArrowKey.wasPressedThisFrame;

                if (exitPressed)
                {
                    ExitViewing(immediate: false);
                }
            }
        }

        public void ExitViewing(bool immediate)
        {
            if (_currentViewing == this) _currentViewing = null;
            _exitGuardUntil = Time.unscaledTime + 0.30f;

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

            GameObject canvasGo = new GameObject("[SakuraScenicViewpoint_Canvas]");
            _sharedCanvas = canvasGo.AddComponent<Canvas>();
            _sharedCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _sharedCanvas.sortingOrder = 85;
            _sharedCanvas.pixelPerfect = true;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Font boldFont = GameFontProvider.UiBoldFont;

            // Soft cream-blush bottom interact prompt pill (shown ONLY when walking near a bench; hidden while seated!)
            _promptPillGo = new GameObject("ScenicPromptPill", typeof(RectTransform));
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

            _promptText = CreateCrispText(_promptPillGo.transform, "PromptText", boldFont, 21,
                new Color(1.00f, 0.95f, 0.97f, 1f), TextAnchor.MiddleCenter);
            Stretch(_promptText.rectTransform, 14f, 4f);
            _promptPillGo.SetActive(false);
        }

        private static Text CreateCrispText(Transform parent, string name, Font font, int size, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            CrispUiText t = go.AddComponent<CrispUiText>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.78f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        private static void Stretch(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
