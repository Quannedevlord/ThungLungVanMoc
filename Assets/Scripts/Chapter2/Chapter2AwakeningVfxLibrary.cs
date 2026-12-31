using UnityEngine;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Resources-backed VFX library for Chapter 2 Root Seal Awakening &amp; Post-Victory Altar Glow
    /// (loaded at Assets/Resources/Chapter2AwakeningVfxLibrary.asset).
    /// Replaces simple expanding circles with a sky-piercing cathedral light pillar, sacred botanical
    /// leaf-rune mandala, 8-pointed crystalline starlight flare, comet energy wisps, lotus crown, and spirit leaves.
    /// </summary>
    [CreateAssetMenu(menuName = "ThungLungVanMoc/Chapter2/Awakening VFX Library", fileName = "Chapter2AwakeningVfxLibrary")]
    public sealed class Chapter2AwakeningVfxLibrary : ScriptableObject
    {
        public const string ResourcesName = "Chapter2AwakeningVfxLibrary";

        public Sprite sacredPillar;
        public Sprite botanicalMandala;
        public Sprite starlightFlare;
        public Sprite spiritLeafEmerald;
        public Sprite spiritLeafGold;
        public Sprite energyWisp;
        public Sprite petalCrown;

        private static Chapter2AwakeningVfxLibrary _cached;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _cached = null;
        }

        public static Chapter2AwakeningVfxLibrary LoadOptional()
        {
            if (_cached == null)
                _cached = Resources.Load<Chapter2AwakeningVfxLibrary>(ResourcesName);
            return _cached;
        }
    }
}
