using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Luu san cac tham chieu sprite/VFX/anh sang cho Be Kiem Co tren Map 1B (Map1B_SwordGlade)
    /// va xu ly tuong tac nhat/rut Kiem Co de trang bi model kiem cho Aren.
    /// </summary>
    public class SwordAltarInteractable : MonoBehaviour, IPlayerInteractable
    {
        [Header("Altar Visuals")]
        public SpriteRenderer altarRenderer;
        public Sprite pedestalWithSwordSprite;
        public Sprite pedestalEmptySprite;
        public Sprite ancientSwordSprite;

        [Header("Aren Weapon Reward (Hybrid Socket)")]
        public Sprite weaponHandSprite;
        public Sprite weaponSlashFxSprite;

        [Header("Altar Aura & VFX")]
        public GameObject swordGlowAuraObject;
        public Animator swordPullVfxAnimator;
        public Light2D altarPointLight;

        [Header("State")]
        public bool isSwordPulled;

        private bool _playerInRange;
        private GUIStyle _promptStyle;

        private void OnEnable()
        {
            if (Application.isPlaying && PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasSword)
            {
                SetSwordPulledVisual(true);
            }
        }

        public void SetSwordPulledVisual(bool pulled)
        {
            isSwordPulled = pulled;

            if (altarRenderer != null)
            {
                Sprite target = pulled ? pedestalEmptySprite : pedestalWithSwordSprite;
                if (target != null) altarRenderer.sprite = target;
            }

            if (swordGlowAuraObject != null)
            {
                swordGlowAuraObject.SetActive(!pulled);
            }

            if (altarPointLight != null)
            {
                altarPointLight.intensity = pulled ? 0.15f : 0.55f;
            }
        }

        public bool CanInteract(ArenPlayerController player) => !isSwordPulled;

        public string GetInteractPrompt() => "[E] Rut Kiem Co";

        public void Interact(ArenPlayerController player)
        {
            if (isSwordPulled) return;

            SetSwordPulledVisual(true);
            _playerInRange = false;

            if (swordPullVfxAnimator != null && swordPullVfxAnimator.isActiveAndEnabled)
            {
                if (swordPullVfxAnimator.HasState(0, Animator.StringToHash("resonance_burst")))
                {
                    swordPullVfxAnimator.Play("resonance_burst", 0, 0f);
                }
            }

            Sprite unlockWeapon = weaponHandSprite != null ? weaponHandSprite : ancientSwordSprite;
            PlayerProgressState.Instance.AcquireAncientSword(unlockWeapon, weaponSlashFxSprite);
            GameAudioManager.Instance?.PlaySwordDraw(1.0f);
            if (player != null)
            {
                player.ConfigureUnlockRewardSprites(unlockWeapon, weaponSlashFxSprite);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isSwordPulled) return;
            if (other.GetComponentInParent<ArenPlayerController>() != null)
            {
                _playerInRange = true;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<ArenPlayerController>() != null)
            {
                _playerInRange = false;
            }
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !_playerInRange || isSwordPulled) return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = ThungLungVanMoc.Systems.GameFontProvider.PrimaryFont,
                    fontSize = 18,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(1f, 0.96f, 0.72f, 1f);
            }

            float w = 220f;
            float h = 34f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, h), GetInteractPrompt(), _promptStyle);
        }
    }
}
