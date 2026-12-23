using UnityEngine;

namespace ThungLungVanMoc.CombatFeel
{
    /// <summary>
    /// Lightweight Resources asset holding references to combat VFX smears, particles, contact shadow &amp; flash materials
    /// so CombatFeelManager &amp; ArenChibiVisuals work cleanly across all Chapter 1 scenes without touching any map scene.
    /// </summary>
    public class ArenChibiResources : ScriptableObject
    {
        public Sprite slashArcSprite;
        public Sprite slashSmearWideSprite;
        public Sprite slashSmearHeavySprite;
        public Sprite scabbardSprite;
        public Sprite contactShadowSprite;
        public Texture2D vfxParticlesTexture;
        public Material chibiLitFlashMaterial;
        public Material whiteFlashMaterial;
        public Material slashMaterial;
        public Material particlesMaterial;
    }
}
