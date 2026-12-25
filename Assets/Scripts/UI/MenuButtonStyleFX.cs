using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Crisp medieval-fantasy interactive button feedback (120ms unscaled transitions,
    /// distinct hover / keyboard-gamepad selected / pressed / disabled visuals, and UI audio hooks).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class MenuButtonStyleFX : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        [Header("Sprites")]
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite highlightSprite;
        [SerializeField] private Sprite pressedSprite;
        [SerializeField] private Sprite disabledSprite;

        [Header("Visual Elements")]
        [SerializeField] private UnityEngine.UI.Image backgroundImage;
        [SerializeField] private UnityEngine.UI.Text primaryLabel;
        [SerializeField] private UnityEngine.UI.Text secondaryLabel;
        [SerializeField] private UnityEngine.UI.Image iconImage;
        [SerializeField] private GameObject selectionIndicator;

        [Header("Palette Tokens")]
        [SerializeField] private Color normalTextColor = new Color(0.96f, 0.92f, 0.84f, 1f);
        [SerializeField] private Color highlightTextColor = new Color(1.00f, 0.96f, 0.78f, 1f);
        [SerializeField] private Color disabledTextColor = new Color(0.74f, 0.75f, 0.80f, 0.88f);
        [SerializeField] private Color normalIconColor = new Color(0.94f, 0.85f, 0.64f, 1f);
        [SerializeField] private Color highlightIconColor = new Color(1.00f, 0.94f, 0.72f, 1f);
        [SerializeField] private Color disabledIconColor = new Color(0.64f, 0.66f, 0.72f, 0.72f);

        [Header("Motion")]
        [SerializeField] private float hoverScale = 1.035f;
        [SerializeField] private float pressScale = 0.975f;
        [SerializeField] private float animSpeed = 16f;
        [SerializeField] private bool isBackAction;

        private UnityEngine.UI.Button _button;
        private bool _hovered;
        private bool _selected;
        private bool _pressed;
        private bool _lastInteractable = true;
        private float _currentScale = 1f;

        public void Configure(
            Sprite normal, Sprite highlight, Sprite pressed, Sprite disabled,
            UnityEngine.UI.Image bg, UnityEngine.UI.Text mainText, UnityEngine.UI.Text subText,
            UnityEngine.UI.Image icon, GameObject indicator, bool backAction = false)
        {
            normalSprite = normal;
            highlightSprite = highlight;
            pressedSprite = pressed;
            disabledSprite = disabled;
            backgroundImage = bg;
            primaryLabel = mainText;
            secondaryLabel = subText;
            iconImage = icon;
            selectionIndicator = indicator;
            isBackAction = backAction;
            ApplyVisualStateImmediate();
        }

        private void Awake()
        {
            _button = GetComponent<UnityEngine.UI.Button>();
            if (backgroundImage == null) backgroundImage = GetComponent<UnityEngine.UI.Image>();
            if (_button != null)
            {
                _button.onClick.AddListener(HandleClickSound);
            }
        }

        private void OnEnable()
        {
            _hovered = false;
            _selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            _pressed = false;
            _currentScale = 1f;
            transform.localScale = Vector3.one;
            ApplyVisualStateImmediate();
        }

        private void OnDisable()
        {
            _hovered = false;
            _selected = false;
            _pressed = false;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            bool interactable = _button == null || _button.interactable;
            if (interactable != _lastInteractable)
            {
                _lastInteractable = interactable;
                if (!interactable)
                {
                    _hovered = false;
                    _selected = false;
                    _pressed = false;
                }
                ApplyVisualStateImmediate();
            }

            float targetScale = 1f;
            if (interactable)
            {
                if (_pressed) targetScale = pressScale;
                else if (_hovered || _selected) targetScale = hoverScale;
            }

            if (Mathf.Abs(_currentScale - targetScale) > 0.0005f)
            {
                _currentScale = Mathf.Lerp(_currentScale, targetScale, 1f - Mathf.Exp(-animSpeed * Time.unscaledDeltaTime));
                transform.localScale = new Vector3(_currentScale, _currentScale, 1f);
            }
        }

        public void RefreshVisuals()
        {
            ApplyVisualStateImmediate();
        }

        private void HandleClickSound()
        {
            if (GameAudioManager.Instance == null) return;
            if (isBackAction) GameAudioManager.Instance.PlayUiBack();
            else GameAudioManager.Instance.PlayUiClick();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _hovered = true;
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
            GameAudioManager.Instance?.PlayUiHover();
            ApplyVisualStateImmediate();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            ApplyVisualStateImmediate();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            if (!_selected && !_hovered)
            {
                GameAudioManager.Instance?.PlayUiHover();
            }
            _selected = true;
            ApplyVisualStateImmediate();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
            _pressed = false;
            ApplyVisualStateImmediate();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _pressed = true;
            ApplyVisualStateImmediate();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            ApplyVisualStateImmediate();
        }

        private void ApplyVisualStateImmediate()
        {
            if (_button == null) _button = GetComponent<UnityEngine.UI.Button>();
            bool interactable = _button == null || _button.interactable;
            _lastInteractable = interactable;
            bool active = interactable && (_hovered || _selected);

            if (backgroundImage != null)
            {
                if (!interactable && disabledSprite != null) backgroundImage.sprite = disabledSprite;
                else if (_pressed && pressedSprite != null) backgroundImage.sprite = pressedSprite;
                else if (active && highlightSprite != null) backgroundImage.sprite = highlightSprite;
                else if (normalSprite != null) backgroundImage.sprite = normalSprite;
            }

            Color textCol = !interactable ? disabledTextColor : (active ? highlightTextColor : normalTextColor);
            if (primaryLabel != null) primaryLabel.color = textCol;
            if (secondaryLabel != null)
            {
                secondaryLabel.color = !interactable
                    ? new Color(0.72f, 0.74f, 0.80f, 0.84f)
                    : (active ? new Color(0.96f, 0.88f, 0.66f, 0.96f) : new Color(0.78f, 0.74f, 0.66f, 0.90f));
            }
            if (iconImage != null)
            {
                iconImage.color = !interactable ? disabledIconColor : (active ? highlightIconColor : normalIconColor);
            }
            if (selectionIndicator != null)
            {
                selectionIndicator.SetActive(active);
            }
        }
    }
}
