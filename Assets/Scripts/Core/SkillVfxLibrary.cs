using UnityEngine;

namespace ThungLungVanMoc.CombatFeel
{
    /// <summary>
    /// Centralized Resources asset holding custom 2D pixel-art VFX sprites for Aren's 5 Active Skills
    /// and passive combat feedback (crit burst, lifesteal spark).
    /// Auto-populated at Assets/Resources/SkillVfxLibrary.asset by SkillVfxAssetPostprocessor.
    /// </summary>
    [CreateAssetMenu(menuName = "ThungLungVanMoc/Combat/Skill VFX Library", fileName = "SkillVfxLibrary")]
    public sealed class SkillVfxLibrary : ScriptableObject
    {
        public const string ResourcesName = "SkillVfxLibrary";

        [Header("Đâm Xuyên (Piercing Dash)")]
        public Sprite[] piercingLanceFrames;

        [Header("Chém Xoáy (Whirlwind)")]
        public Sprite[] whirlwindRingFrames;

        [Header("Nhảy Chém (Leap Slash)")]
        public Sprite leapSlashArc;
        public Sprite[] leapImpactFrames;

        [Header("Hộ Thể (Guard Aura — Multi-Layer Aegis)")]
        public Sprite[] guardAuraFrames;
        public Sprite[] guardDomeFrames;
        public Sprite guardCrestOrb;
        public Sprite guardAbsorb;

        [Header("Sóng Kiếm (Sword Wave)")]
        public Sprite[] swordWaveFrames;
        public Sprite swordWaveImpact;

        [Header("Passive Sparks (Sắc Bén & Huyết Kiếm)")]
        public Sprite critSpark;
        public Sprite lifestealSpark;

        [Header("Ancient Sword +2 Emerald Tier Skill VFX")]
        public Sprite[] piercingLanceFramesEmerald;
        public Sprite[] whirlwindRingFramesEmerald;
        public Sprite leapSlashArcEmerald;
        public Sprite[] swordWaveFramesEmerald;
        public Sprite swordWaveImpactEmerald;
        public Sprite critSparkEmerald;

        private static SkillVfxLibrary _cached;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _cached = null;
        }

        public static SkillVfxLibrary LoadOptional()
        {
            if (_cached == null)
                _cached = Resources.Load<SkillVfxLibrary>(ResourcesName);
            return _cached;
        }
    }
}
