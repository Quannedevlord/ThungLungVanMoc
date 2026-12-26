using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Luu san cac tham chieu sprite/VFX/anh sang cho Be Kiem Co tren Map 1B (Map1B_SwordGlade)
    /// va xu ly tuong tac nhat/rut Kiem Co voi chuoi VFX thanh quang + SFX rut kiem da tang.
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
        private bool _isCeremonyPlaying;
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

            if (swordPullVfxAnimator != null)
            {
                swordPullVfxAnimator.gameObject.SetActive(!pulled);
            }

            if (altarPointLight != null)
            {
                altarPointLight.intensity = pulled ? 0.18f : 0.62f;
            }
        }

        public bool CanInteract(ArenPlayerController player) =>
            !isSwordPulled && !_isCeremonyPlaying && !SwordPullCutsceneController.IsPlaying &&
            !EscMenuHud.IsMenuOpen && !SaveSlotMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen;

        public string GetInteractPrompt() => "[E] Rút Kiếm Cổ";

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;

            _isCeremonyPlaying = true;
            isSwordPulled = true;
            _playerInRange = false;

            Vector3 pedestalOrigin = altarRenderer != null
                ? altarRenderer.transform.position
                : transform.position + new Vector3(0f, -0.40f, 0f);

            Sprite unlockWeapon = weaponHandSprite != null ? weaponHandSprite : ancientSwordSprite;
            Sprite levitateVisual = ancientSwordSprite != null ? ancientSwordSprite : unlockWeapon;

            SwordPullCutsceneController.Play(
                pedestalOrigin,
                altarRenderer,
                pedestalEmptySprite,
                levitateVisual,
                swordGlowAuraObject,
                altarPointLight,
                swordPullVfxAnimator,
                player,
                onSwordUnlocked: () => UnlockSwordProgress(player, unlockWeapon),
                onCutsceneFinished: FinishSwordCutscene);
        }

        private void UnlockSwordProgress(ArenPlayerController player, Sprite unlockWeapon)
        {
            PlayerProgressState.Instance.AcquireAncientSword(unlockWeapon, weaponSlashFxSprite);
            if (player != null)
            {
                player.ConfigureUnlockRewardSprites(unlockWeapon, weaponSlashFxSprite);
            }
        }

        private void FinishSwordCutscene()
        {
            _isCeremonyPlaying = false;
            if (swordPullVfxAnimator != null)
            {
                swordPullVfxAnimator.gameObject.SetActive(false);
            }
            EscMenuHud.ShowToast("Đã rút Kiếm Cổ — Sẵn sàng chiến đấu!", 2.8f);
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
            if (!Application.isPlaying || !_playerInRange || isSwordPulled || SwordPullCutsceneController.IsPlaying || EscMenuHud.IsMenuOpen || SaveSlotMenuHud.IsMenuOpen) return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = ThungLungVanMoc.Systems.GameFontProvider.UiBoldFont,
                    fontSize = 17,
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
