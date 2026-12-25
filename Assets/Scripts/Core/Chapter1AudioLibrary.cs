using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    public enum FootstepSurface
    {
        Grass = 0,
        Stone = 1,
        Wood = 2
    }

    /// <summary>
    /// Centralized Chapter 1 BGM &amp; SFX clip registry loaded by GameAudioManager.
    /// Stored at Assets/Resources/Chapter1AudioLibrary.asset so any scene (Map 1A..1D) plays
    /// its matching music and combat/movement SFX immediately on Play.
    /// </summary>
    [CreateAssetMenu(menuName = "ThungLungVanMoc/Audio/Chapter 1 Audio Library", fileName = "Chapter1AudioLibrary")]
    public class Chapter1AudioLibrary : ScriptableObject
    {
        [Header("Chapter 1 BGM (Per-Map + Map 1A Day/Night)")]
        public AudioClip bgmMap1ADay;
        public AudioClip bgmMap1ANight;
        public AudioClip bgmMap1BSwordGlade;
        public AudioClip bgmMap1CTempleGate;
        public AudioClip bgmMap1DBossArena;

        [Header("Combat SFX")]
        public AudioClip sfxSlash1;
        public AudioClip sfxSlash2;
        public AudioClip sfxSlash3Heavy;
        public AudioClip sfxSwordDraw;
        public AudioClip sfxSwordSheathe;
        public AudioClip sfxHitEnemy1;
        public AudioClip sfxHitEnemy2;
        public AudioClip sfxHitHeavy;
        public AudioClip sfxArenHurt;

        [Header("Enemy Death SFX")]
        public AudioClip sfxEnemyDeathDissolve;
        public AudioClip sfxEnemyDeathWolf;
        public AudioClip sfxEnemyDeathWisp;

        [Header("Movement & Surface-Aware Footstep SFX")]
        public AudioClip sfxDash;
        public AudioClip[] sfxStepGrassWalk;
        public AudioClip[] sfxStepGrassSprint;
        public AudioClip[] sfxStepStoneWalk;
        public AudioClip[] sfxStepStoneSprint;
        public AudioClip[] sfxStepWoodWalk;
        public AudioClip[] sfxStepWoodSprint;

        [Header("Legacy Fallback Footsteps")]
        public AudioClip[] sfxFootstepWalk;
        public AudioClip[] sfxFootstepSprint;
    }
}
