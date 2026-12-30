using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Scoped asset library for upgraded Map 1C (Temple Gate) &amp; Map 1D Chapter 2 portal VFX.
    /// Populated automatically by BuildMap1CEditor into Assets/Resources/Map1CAssetLibrary.asset.
    /// </summary>
    public sealed class Map1CAssetLibrary : ScriptableObject
    {
        [Header("Courtyard Guardian Statue (Processed from Docs/Ref/guardian_statue_ref.png)")]
        public Sprite templeGuardianStatue;

        [Header("Void Seal Crystals (Active -> Shattered Ruin)")]
        public Sprite sealCrystalActive;
        public Sprite sealCrystalShattered;
        public Sprite sealShieldRing;

        [Header("VFX & UI Accents")]
        public Sprite softSparkDiamond;
        public Sprite parchmentWaxSeal;
        public Sprite ch2PortalSwirl;

        [Header("Northern Temple Gate 3-Stage Overlays (Flush 110x144 @ 64 PPU)")]
        public Sprite gateGuardianCrestSeal;
        public Sprite gateCh2DoorwayOpen;

        [Header("Diegetic VFX & Hybrid Variants")]
        public Sprite vfxWardShard;
        public Sprite vfxMistPuddle;
        public GameObject crystalEyePrefab;

        [Header("Central Altar Physical Seal Cage (4 Shackles + Dome)")]
        public Sprite altarSealShacklePillar;
        public Sprite altarSealDome;

        [Header("Optional Expanded Canvases (46x34 World Units @ 64 PPU)")]
        public Sprite expandedGroundCanvas;
        public Sprite expandedCliffStrip;

        public static Map1CAssetLibrary LoadOptional()
        {
            return Resources.Load<Map1CAssetLibrary>("Map1CAssetLibrary");
        }
    }
}
