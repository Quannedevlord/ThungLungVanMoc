using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    public enum UiSfxId
    {
        Menu_Open = 0,
        Menu_Close = 1,
        Tab_Switch = 2,
        Click = 3,
        Skill_Upgrade = 4,
        Skill_Refund = 5,
        Skill_Equip = 6,
        Slider_Tick = 7,
        Error = 8,
        Campfire_Save = 9,
        Teleport = 10
    }

    public enum FootstepSurface
    {
        Grass = 0,
        Stone = 1,
        Wood = 2
    }

    public enum AmbienceId
    {
        None = 0,
        FireplaceHearth = 1,
        CauldronSimmer = 2,
        VillageDay = 3,
        VillageNight = 4
    }

    public enum WorldSfxId
    {
        AnvilForge = 0,
        AnvilMasterwork = 1,
        PotionSip = 2,
        FoodCrunch = 3,
        TeaChime = 4,
        CoinClink = 5,
        ChestOpen = 6,
        LockRattle = 7,
        PropBreakWood = 8,
        WellWish = 9,
        InnMorning = 10,
        PageTurn = 11
    }

    /// <summary>
    /// Centralized Chapter 1 BGM &amp; SFX clip registry loaded by GameAudioManager.
    /// Stored at Assets/Resources/Chapter1AudioLibrary.asset so any scene (Map 1A..1D) plays
    /// its matching music, combat/movement SFX, and cozy handcrafted UI SFX immediately on Play.
    /// </summary>
    [CreateAssetMenu(menuName = "ThungLungVanMoc/Audio/Chapter 1 Audio Library", fileName = "Chapter1AudioLibrary")]
    public class Chapter1AudioLibrary : ScriptableObject
    {
        [Header("Chapter 1 BGM (MainMenu + Per-Map + Map 1A Day/Night)")]
        public AudioClip bgmMainMenu;
        public AudioClip bgmMap1ADay;
        public AudioClip bgmMap1ANight;
        public AudioClip bgmMap1BSwordGlade;
        public AudioClip bgmMap1CTempleGate;
        public AudioClip bgmMap1DBossArena;

        [Header("Chapter 2 BGM (Optional — falls back to Chapter 1 if unassigned)")]
        public AudioClip bgmMap2AWhisperingOutskirts;
        public AudioClip bgmMap2BDeepWoods;
        public AudioClip bgmMap2CRootSanctuary;
        public AudioClip bgmMap2DAncientTreeBoss;

        [Header("Sakura Sanctuary BGM (Peaceful Day/Night)")]
        public AudioClip bgmSakuraSanctuaryDay;
        public AudioClip bgmSakuraSanctuaryNight;

        [Header("Combat SFX")]
        public AudioClip sfxSlash1;
        public AudioClip sfxSlash2;
        public AudioClip sfxSlash3Heavy;
        public AudioClip sfxSwordDraw;
        public AudioClip sfxAltarSwordPull;
        public AudioClip sfxSwordSheathe;
        public AudioClip sfxHitEnemy1;
        public AudioClip sfxHitEnemy2;
        public AudioClip sfxHitHeavy;
        public AudioClip sfxArenHurt;
        public AudioClip sfxSkillWhirlwind;
        public AudioClip sfxSkillLeapSlam;
        public AudioClip sfxSkillGuardCast;
        public AudioClip sfxSkillGuardBlock;
        public AudioClip sfxSkillSwordWave;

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

        [Header("UI & Menu SFX")]
        public AudioClip sfxUiMenuOpen;
        public AudioClip sfxUiMenuClose;
        public AudioClip sfxUiTabSwitch;
        public AudioClip sfxUiClick;
        public AudioClip sfxUiSkillUpgrade;
        public AudioClip sfxUiSkillRefund;
        public AudioClip sfxUiSkillEquip;
        public AudioClip sfxUiSliderTick;
        public AudioClip sfxUiError;
        public AudioClip sfxUiCampfireSave;
        public AudioClip sfxUiTeleport;

        [Header("Seamless Looping Ambience (44.1kHz Mono)")]
        public AudioClip ambFireplaceHearth;
        public AudioClip ambCauldronSimmer;
        public AudioClip ambVillageDay;
        public AudioClip ambVillageNight;

        [Header("World & Economy Foley SFX (44.1kHz Mono)")]
        public AudioClip sfxAnvilForge;
        public AudioClip sfxAnvilMasterwork;
        public AudioClip sfxPotionSip;
        public AudioClip sfxFoodCrunch;
        public AudioClip sfxTeaChime;
        public AudioClip sfxCoinClink;
        public AudioClip sfxChestOpen;
        public AudioClip sfxLockRattle;
        public AudioClip sfxPropBreakWood;
        public AudioClip sfxWellWish;
        public AudioClip sfxInnMorning;
        public AudioClip sfxPageTurn;

        public AudioClip GetAmbienceClip(AmbienceId id) => id switch
        {
            AmbienceId.FireplaceHearth => ambFireplaceHearth,
            AmbienceId.CauldronSimmer => ambCauldronSimmer,
            AmbienceId.VillageDay => ambVillageDay,
            AmbienceId.VillageNight => ambVillageNight,
            _ => null
        };

        public AudioClip GetWorldSfx(WorldSfxId id) => id switch
        {
            WorldSfxId.AnvilForge => sfxAnvilForge,
            WorldSfxId.AnvilMasterwork => sfxAnvilMasterwork,
            WorldSfxId.PotionSip => sfxPotionSip,
            WorldSfxId.FoodCrunch => sfxFoodCrunch,
            WorldSfxId.TeaChime => sfxTeaChime,
            WorldSfxId.CoinClink => sfxCoinClink,
            WorldSfxId.ChestOpen => sfxChestOpen,
            WorldSfxId.LockRattle => sfxLockRattle,
            WorldSfxId.PropBreakWood => sfxPropBreakWood,
            WorldSfxId.WellWish => sfxWellWish,
            WorldSfxId.InnMorning => sfxInnMorning,
            WorldSfxId.PageTurn => sfxPageTurn,
            _ => null
        };

        public AudioClip GetUiClip(UiSfxId id) => id switch
        {
            UiSfxId.Menu_Open => sfxUiMenuOpen,
            UiSfxId.Menu_Close => sfxUiMenuClose,
            UiSfxId.Tab_Switch => sfxUiTabSwitch,
            UiSfxId.Click => sfxUiClick,
            UiSfxId.Skill_Upgrade => sfxUiSkillUpgrade,
            UiSfxId.Skill_Refund => sfxUiSkillRefund,
            UiSfxId.Skill_Equip => sfxUiSkillEquip,
            UiSfxId.Slider_Tick => sfxUiSliderTick,
            UiSfxId.Error => sfxUiError,
            UiSfxId.Campfire_Save => sfxUiCampfireSave,
            UiSfxId.Teleport => sfxUiTeleport,
            _ => null
        };
    }
}
