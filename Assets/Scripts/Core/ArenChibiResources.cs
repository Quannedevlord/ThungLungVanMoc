using UnityEngine;

namespace ThungLungVanMoc.CombatFeel
{
    /// <summary>
    /// Lightweight Resources asset holding references to combat VFX smears, dedicated sword/scabbard poses,
    /// thrust streak, particles, contact shadow &amp; flash materials across all Chapter 1 scenes.
    /// </summary>
    public class ArenChibiResources : ScriptableObject
    {
        public Sprite slashArcSprite;
        public Sprite slashSmearWideSprite;
        public Sprite slashSmearHeavySprite;
        public Sprite thrustStreakSprite;
        [Header("Ancient Sword +2 Emerald Tier VFX")]
        public Sprite slashSmearWideEmerald;
        public Sprite slashSmearHeavyEmerald;
        public Sprite thrustStreakEmerald;
        public Sprite swordSheathedSprite;
        public Sprite swordScabbardEmptySprite;
        public Sprite swordRestBackSprite;
        public Sprite swordSlashSweepSprite;
        public Sprite swordThrustFlatSprite;
        public Sprite swordBackFollowSprite;
        public Sprite scabbardSprite;
        public Sprite contactShadowSprite;
        public Texture2D vfxParticlesTexture;
        public Material chibiLitFlashMaterial;
        public Material whiteFlashMaterial;
        public Material slashMaterial;
        public Material particlesMaterial;
    }
}
