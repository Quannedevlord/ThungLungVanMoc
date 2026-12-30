using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Scoped sprite asset library for Map 1B (Sword Glade) sacred trial &amp; refined indie pixel-art VFX overhaul.
    /// Populated automatically by Map1BSwordGladeSetupEditor (Assets/Resources/Map1BSwordGladeAssetLibrary.asset).
    /// </summary>
    public sealed class Map1BSwordGladeAssetLibrary : ScriptableObject
    {
        [Header("Phase 1 — Pedestal & Octagonal Dais (Ruined -> Purified)")]
        public Sprite swordPedestalRuined;
        public Sprite swordPedestalPurified;
        public Sprite pedestalGroundRuined;
        public Sprite pedestalGroundPurified;

        [Header("Phase 1 — Legacy & Shockwave VFX")]
        public Sprite vfxMistBarrier;
        public Sprite vfxPurifyMote;
        public Sprite vfxPurifyShockwave;

        [Header("Phase 2 — 3-Stage Sword Progression (Dormant -> Cracked -> Gleaming)")]
        public Sprite swordSealedDormant;
        public Sprite swordAwakeningCracked;
        public Sprite swordPurifiedGleam;

        [Header("Phase 2 — Textured Particle, Barrier & Purification Sprites")]
        public Sprite vfxMoteStar;
        public Sprite vfxSacredPetal;
        public Sprite vfxVoidMistWisp;
        public Sprite vfxVoidRootBarrier;
        public Sprite decalGladeBloom;
        public Sprite vfxVoidChainLink;
        public Sprite vfxSunbeamShaft;

        [Header("Phase 3 — Refined Rings, Stakes, Seal & North Guide")]
        public Sprite vfxBarrierRuneStake;
        public Sprite vfxRitualRingCrisp;
        public Sprite vfxRitualTargetRing;
        public Sprite vfxVoidShockwaveRing;
        public Sprite vfxNorthSealSigil;
        public Sprite vfxNorthGuideChevron;
        public Sprite vfxSanctuaryRadialGlow;

        [Header("Phase 4 — Refined Indie Pixel-Art & Soft-Glow VFX Overhaul")]
        public Sprite vfxGroundFissureCrack;
        public Sprite vfxTaperedSlashCrescent;
        public Sprite vfxVolumetricLightShaft;
        public Sprite vfxSwirlVortexFog;
        public Sprite vfxStonePebble;
        public Sprite vfxSoftSparkDiamond;
        public Sprite vfxWolfClawTelegraph;

        [Header("Read-Only References to Existing Sprites")]
        public Sprite bossRuneRingSprite;
        public Sprite standaloneSwordSprite;

        public static Map1BSwordGladeAssetLibrary LoadOptional()
        {
            return Resources.Load<Map1BSwordGladeAssetLibrary>("Map1BSwordGladeAssetLibrary");
        }
    }
}
