using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Luu san cac tham chieu sprite/VFX/anh sang cho Be Kiem Co tren Map 1B (Map1B_SwordGlade)
    /// de logic rut kiem huyen thoai (HasLegendarySword) su dung truc tiep.
    /// </summary>
    public class SwordAltarInteractable : MonoBehaviour
    {
        [Header("Altar Visuals")]
        public SpriteRenderer altarRenderer;
        public Sprite pedestalWithSwordSprite;
        public Sprite pedestalEmptySprite;
        public Sprite ancientSwordSprite;

        [Header("Altar Aura & VFX")]
        public GameObject swordGlowAuraObject;
        public Animator swordPullVfxAnimator;
        public Light2D altarPointLight;

        [Header("State")]
        public bool isSwordPulled;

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
    }
}
