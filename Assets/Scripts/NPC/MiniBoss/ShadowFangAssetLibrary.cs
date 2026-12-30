using UnityEngine;

namespace ThungLungVanMoc.Systems.MiniBoss
{
    /// <summary>
    /// Runtime sprite/asset library for the optional Chapter 1 Mini-Boss "Chiến Lang Hắc Sương"
    /// (loaded from Resources/ShadowFangAssetLibrary).
    /// Zero hard-coded asset paths at runtime.
    /// </summary>
    [CreateAssetMenu(fileName = "ShadowFangAssetLibrary", menuName = "ThungLungVanMoc/MiniBoss/Shadow Fang Asset Library")]
    public sealed class ShadowFangAssetLibrary : ScriptableObject
    {
        public const string ResourcesPath = "ShadowFangAssetLibrary";

        [Header("UI Portrait")]
        public Sprite portrait;

        [Header("Idle 4x3 (128x128 @ PPU=64, Bottom-Center)")]
        public Sprite[] idleFront4;
        public Sprite[] idleRight4;
        public Sprite[] idleBack4;

        [Header("Run 6x3 (128x128 @ PPU=64, Bottom-Center)")]
        public Sprite[] runFront6;
        public Sprite[] runRight6;
        public Sprite[] runBack6;

        [Header("Skill & Attack Sheets 3x2 (160x160 @ PPU=64, Bottom-Center, Right/flipX)")]
        public Sprite[] biteClaw6;
        public Sprite[] pounce6;
        public Sprite[] mistDash6;
        public Sprite[] fangWave6;
        public Sprite[] howl6;

        [Header("Hurt & Death 4x2 (160x160 @ PPU=64, Bottom-Center)")]
        public Sprite[] hurtFall4;
        public Sprite[] dissolve4;

        [Header("VFX Sheet 3x2 (96x96 @ PPU=32, Center)")]
        public Sprite vfxCrescentWave;
        public Sprite vfxTripleClaw;
        public Sprite vfxShockwaveRing;
        public Sprite vfxSlamBurst;
        public Sprite vfxCursedRuneAltar;
        public Sprite vfxMistWispOrb;

        [Header("Synthesized Direwolf Audio (Assets/Audio/Enemies/MiniBoss_ShadowFang/)")]
        public AudioClip sfxIntroHowl;
        public AudioClip sfxHowlPhase2;
        public AudioClip sfxGrowl;
        public AudioClip sfxBiteSnarl;
        public AudioClip sfxClawSlash;
        public AudioClip sfxPounceSlam;
        public AudioClip sfxMistDash;

        [Header("Legacy Audio Slots")]
        public AudioClip sfxHowl;
        public AudioClip sfxBite;
        public AudioClip sfxPounce;
        public AudioClip sfxDash;
        public AudioClip sfxWave;
        public AudioClip sfxDeath;

        private static ShadowFangAssetLibrary _cached;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            _cached = null;
        }

        public static ShadowFangAssetLibrary LoadOrNull()
        {
            if (_cached == null)
            {
                _cached = Resources.Load<ShadowFangAssetLibrary>(ResourcesPath);
            }
            return _cached;
        }
    }
}
