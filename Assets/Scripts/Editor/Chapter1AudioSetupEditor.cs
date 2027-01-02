using System.IO;
using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEngine;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Configures optimal Unity 6.3 LTS AudioImporter settings for Chapter 1 BGM (Streaming Vorbis)
    /// &amp; SFX (DecompressOnLoad PCM Mono) and builds/updates Assets/Resources/Chapter1AudioLibrary.asset.
    /// Menu: ThungLungVanMoc/6. Setup Chapter 1 Audio (BGM &amp; SFX)
    /// </summary>
    public static class Chapter1AudioSetupEditor
    {
        public const string MusicFolder = "Assets/Audio/Music";
        public const string AmbienceFolder = "Assets/Audio/Ambience";
        public const string SfxFolder = "Assets/Audio/SFX";
        public const string LibraryAssetPath = "Assets/Resources/Chapter1AudioLibrary.asset";

        [MenuItem("ThungLungVanMoc/6. Setup Chapter 1 Audio (BGM & SFX)", priority = 6)]
        public static void RunSetupAudio()
        {
            Chapter1AudioLibrary lib = EnsureAudioAssetsConfiguredAndLibrary();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Chapter1AudioSetupEditor] Chapter 1 Audio Library ready at {LibraryAssetPath} (valid={lib != null})");
        }

        public static Chapter1AudioLibrary EnsureAudioAssetsConfiguredAndLibrary()
        {
            ConfigureMusicImporters();
            ConfigureAmbienceImporters();
            ConfigureSfxImporters();

            EnsureFolderPath("Assets/Resources");
            Chapter1AudioLibrary lib = AssetDatabase.LoadAssetAtPath<Chapter1AudioLibrary>(LibraryAssetPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<Chapter1AudioLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryAssetPath);
            }

            // BGM Clips
            lib.bgmMainMenu        = LoadClip($"{MusicFolder}/BGM_MainMenu.ogg");
            lib.bgmMap1ADay        = LoadClip($"{MusicFolder}/BGM_Map1A_MocKhe_Day.ogg");
            lib.bgmMap1ANight      = LoadClip($"{MusicFolder}/BGM_Map1A_MocKhe_Night.ogg");
            lib.bgmMap1BSwordGlade = LoadClip($"{MusicFolder}/BGM_Map1B_SwordGlade.ogg");
            lib.bgmMap1CTempleGate = LoadClip($"{MusicFolder}/BGM_Map1C_TempleGate.ogg");
            lib.bgmMap1DBossArena  = LoadClip($"{MusicFolder}/BGM_Map1D_BossArena.ogg");
            lib.bgmSakuraSanctuaryDay   = LoadClip($"{MusicFolder}/SakuraSanctuary/BGM_SakuraSanctuary_Day.wav");
            lib.bgmSakuraSanctuaryNight = LoadClip($"{MusicFolder}/SakuraSanctuary/BGM_SakuraSanctuary_Night.wav");

            // Combat SFX
            lib.sfxSlash1       = LoadClip($"{SfxFolder}/Combat/SFX_Aren_Slash_1.wav");
            lib.sfxSlash2       = LoadClip($"{SfxFolder}/Combat/SFX_Aren_Slash_2.wav");
            lib.sfxSlash3Heavy  = LoadClip($"{SfxFolder}/Combat/SFX_Aren_Slash_3_Heavy.wav");
            lib.sfxSwordDraw      = LoadClip($"{SfxFolder}/Combat/SFX_Aren_Sword_Draw.wav");
            lib.sfxAltarSwordPull = LoadClip($"{SfxFolder}/Combat/SFX_Altar_Sword_Pull.wav");
            lib.sfxSwordSheathe   = LoadClip($"{SfxFolder}/Combat/SFX_Aren_Sword_Sheathe.wav");
            lib.sfxHitEnemy1    = LoadClip($"{SfxFolder}/Combat/SFX_Combat_Hit_Enemy_1.wav");
            lib.sfxHitEnemy2    = LoadClip($"{SfxFolder}/Combat/SFX_Combat_Hit_Enemy_2.wav");
            lib.sfxHitHeavy     = LoadClip($"{SfxFolder}/Combat/SFX_Combat_Hit_Heavy.wav");
            lib.sfxArenHurt     = LoadClip($"{SfxFolder}/Combat/SFX_Aren_Hurt.wav");
            lib.sfxSkillWhirlwind  = LoadClip($"{SfxFolder}/Combat/SFX_Skill_Whirlwind.wav");
            lib.sfxSkillLeapSlam   = LoadClip($"{SfxFolder}/Combat/SFX_Skill_Leap_Slam.wav");
            lib.sfxSkillGuardCast  = LoadClip($"{SfxFolder}/Combat/SFX_Skill_Guard_Cast.wav");
            lib.sfxSkillGuardBlock = LoadClip($"{SfxFolder}/Combat/SFX_Skill_Guard_Block.wav");
            lib.sfxSkillSwordWave  = LoadClip($"{SfxFolder}/Combat/SFX_Skill_Sword_Wave.wav");

            // Enemy Death SFX
            lib.sfxEnemyDeathDissolve = LoadClip($"{SfxFolder}/Enemy/SFX_Enemy_Death_Dissolve.wav");
            lib.sfxEnemyDeathWolf     = LoadClip($"{SfxFolder}/Enemy/SFX_Enemy_Death_Wolf.wav");
            lib.sfxEnemyDeathWisp     = LoadClip($"{SfxFolder}/Enemy/SFX_Enemy_Death_Wisp.wav");

            // Movement & Surface-Aware Footstep SFX (Grass, Stone, Wood x Walk/Sprint x 4 takes)
            lib.sfxDash = LoadClip($"{SfxFolder}/Movement/SFX_Aren_Dash.wav");
            lib.sfxStepGrassWalk   = LoadFootstepSet("Grass", "Walk", 4);
            lib.sfxStepGrassSprint = LoadFootstepSet("Grass", "Sprint", 4);
            lib.sfxStepStoneWalk   = LoadFootstepSet("Stone", "Walk", 4);
            lib.sfxStepStoneSprint = LoadFootstepSet("Stone", "Sprint", 4);
            lib.sfxStepWoodWalk    = LoadFootstepSet("Wood", "Walk", 4);
            lib.sfxStepWoodSprint  = LoadFootstepSet("Wood", "Sprint", 4);

            lib.sfxFootstepWalk = new[]
            {
                LoadClip($"{SfxFolder}/Movement/SFX_Aren_Footstep_Walk_1.wav"),
                LoadClip($"{SfxFolder}/Movement/SFX_Aren_Footstep_Walk_2.wav"),
                LoadClip($"{SfxFolder}/Movement/SFX_Aren_Footstep_Walk_3.wav"),
            };
            lib.sfxFootstepSprint = new[]
            {
                LoadClip($"{SfxFolder}/Movement/SFX_Aren_Footstep_Sprint_1.wav"),
                LoadClip($"{SfxFolder}/Movement/SFX_Aren_Footstep_Sprint_2.wav"),
                LoadClip($"{SfxFolder}/Movement/SFX_Aren_Footstep_Sprint_3.wav"),
            };

            // Cozy Menu & UI SFX
            lib.sfxUiMenuOpen     = LoadClip($"{SfxFolder}/UI/SFX_UI_Menu_Open.wav");
            lib.sfxUiMenuClose    = LoadClip($"{SfxFolder}/UI/SFX_UI_Menu_Close.wav");
            lib.sfxUiTabSwitch    = LoadClip($"{SfxFolder}/UI/SFX_UI_Tab_Switch.wav");
            lib.sfxUiClick        = LoadClip($"{SfxFolder}/UI/SFX_UI_Click.wav");
            lib.sfxUiSkillUpgrade = LoadClip($"{SfxFolder}/UI/SFX_UI_Skill_Upgrade.wav");
            lib.sfxUiSkillRefund  = LoadClip($"{SfxFolder}/UI/SFX_UI_Skill_Refund.wav");
            lib.sfxUiSkillEquip   = LoadClip($"{SfxFolder}/UI/SFX_UI_Skill_Equip.wav");
            lib.sfxUiSliderTick   = LoadClip($"{SfxFolder}/UI/SFX_UI_Slider_Tick.wav");
            lib.sfxUiError        = LoadClip($"{SfxFolder}/UI/SFX_UI_Error.wav");
            lib.sfxUiCampfireSave = LoadClip($"{SfxFolder}/UI/SFX_UI_Campfire_Save.wav");
            lib.sfxUiTeleport     = LoadClip($"{SfxFolder}/UI/SFX_UI_Teleport.wav");

            // Seamless Ambience Loops (4)
            lib.ambFireplaceHearth = LoadClip($"{AmbienceFolder}/amb_fireplace_hearth.wav");
            lib.ambCauldronSimmer  = LoadClip($"{AmbienceFolder}/amb_cauldron_simmer.wav");
            lib.ambVillageDay      = LoadClip($"{AmbienceFolder}/amb_village_day.wav");
            lib.ambVillageNight    = LoadClip($"{AmbienceFolder}/amb_village_night.wav");

            // World & Economy Foley SFX (12)
            lib.sfxAnvilForge      = LoadClip($"{SfxFolder}/World/sfx_anvil_forge.wav");
            lib.sfxAnvilMasterwork = LoadClip($"{SfxFolder}/World/sfx_anvil_masterwork.wav");
            lib.sfxPotionSip       = LoadClip($"{SfxFolder}/World/sfx_potion_sip.wav");
            lib.sfxFoodCrunch      = LoadClip($"{SfxFolder}/World/sfx_food_crunch.wav");
            lib.sfxTeaChime        = LoadClip($"{SfxFolder}/World/sfx_tea_chime.wav");
            lib.sfxCoinClink       = LoadClip($"{SfxFolder}/World/sfx_coin_clink.wav");
            lib.sfxChestOpen       = LoadClip($"{SfxFolder}/World/sfx_chest_open.wav");
            lib.sfxLockRattle      = LoadClip($"{SfxFolder}/World/sfx_lock_rattle.wav");
            lib.sfxPropBreakWood   = LoadClip($"{SfxFolder}/World/sfx_prop_break_wood.wav");
            lib.sfxWellWish        = LoadClip($"{SfxFolder}/World/sfx_well_wish.wav");
            lib.sfxInnMorning      = LoadClip($"{SfxFolder}/World/sfx_inn_morning.wav");
            lib.sfxPageTurn        = LoadClip($"{SfxFolder}/World/sfx_page_turn.wav");

            EditorUtility.SetDirty(lib);
            return lib;
        }

        private static AudioClip[] LoadFootstepSet(string surface, string gait, int count)
        {
            AudioClip[] arr = new AudioClip[count];
            for (int i = 0; i < count; i++)
            {
                arr[i] = LoadClip($"{SfxFolder}/Movement/Footsteps/{surface}/SFX_Aren_Step_{surface}_{gait}_{i + 1}.wav");
            }
            return arr;
        }

        public static GameObject AttachAudioSystemToActiveScene()
        {
            Chapter1AudioLibrary lib = EnsureAudioAssetsConfiguredAndLibrary();
            GameObject existing = GameObject.Find("Game_Audio_System");
            if (existing != null)
            {
                if (!existing.TryGetComponent<GameAudioManager>(out GameAudioManager existingMgr))
                    existingMgr = existing.AddComponent<GameAudioManager>();
                existingMgr.SetLibrary(lib);
                EditorUtility.SetDirty(existingMgr);
                return existing;
            }

            GameObject go = new GameObject("Game_Audio_System");
            GameAudioManager mgr = go.AddComponent<GameAudioManager>();
            mgr.SetLibrary(lib);
            return go;
        }

        private static void ConfigureMusicImporters()
        {
            if (!Directory.Exists(MusicFolder)) return;
            var musicFiles = new System.Collections.Generic.List<string>(Directory.GetFiles(MusicFolder, "*.ogg", SearchOption.AllDirectories));
            musicFiles.AddRange(Directory.GetFiles(MusicFolder, "*.wav", SearchOption.AllDirectories));
            for (int i = 0; i < musicFiles.Count; i++)
            {
                string path = musicFiles[i].Replace('\\', '/');
                AudioImporter imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;

                AudioImporterSampleSettings s = imp.defaultSampleSettings;
                bool dirty = false;
                if (imp.forceToMono) { imp.forceToMono = false; dirty = true; }
                if (s.loadType != AudioClipLoadType.Streaming) { s.loadType = AudioClipLoadType.Streaming; dirty = true; }
                if (s.compressionFormat != AudioCompressionFormat.Vorbis) { s.compressionFormat = AudioCompressionFormat.Vorbis; dirty = true; }
                if (Mathf.Abs(s.quality - 0.72f) > 0.03f) { s.quality = 0.72f; dirty = true; }

                if (dirty)
                {
                    imp.defaultSampleSettings = s;
                    imp.SaveAndReimport();
                }
            }
        }

        private static void ConfigureAmbienceImporters()
        {
            if (!Directory.Exists(AmbienceFolder)) return;
            string[] files = Directory.GetFiles(AmbienceFolder, "*.wav", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                AudioImporter imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;

                AudioImporterSampleSettings s = imp.defaultSampleSettings;
                bool dirty = false;
                if (!imp.forceToMono) { imp.forceToMono = true; dirty = true; }
                if (s.loadType != AudioClipLoadType.CompressedInMemory) { s.loadType = AudioClipLoadType.CompressedInMemory; dirty = true; }
                if (s.compressionFormat != AudioCompressionFormat.Vorbis) { s.compressionFormat = AudioCompressionFormat.Vorbis; dirty = true; }
                if (Mathf.Abs(s.quality - 1.0f) > 0.01f) { s.quality = 1.0f; dirty = true; }

                if (dirty)
                {
                    imp.defaultSampleSettings = s;
                    imp.SaveAndReimport();
                }
            }
        }

        private static void ConfigureSfxImporters()
        {
            if (!Directory.Exists(SfxFolder)) return;
            string[] files = Directory.GetFiles(SfxFolder, "*.wav", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                AudioImporter imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;

                AudioImporterSampleSettings s = imp.defaultSampleSettings;
                bool dirty = false;
                if (!imp.forceToMono) { imp.forceToMono = true; dirty = true; }
                if (imp.loadInBackground) { imp.loadInBackground = false; dirty = true; }
                if (s.loadType != AudioClipLoadType.DecompressOnLoad) { s.loadType = AudioClipLoadType.DecompressOnLoad; dirty = true; }
                if (s.compressionFormat != AudioCompressionFormat.PCM) { s.compressionFormat = AudioCompressionFormat.PCM; dirty = true; }
                if (Mathf.Abs(s.quality - 1.0f) > 0.01f) { s.quality = 1.0f; dirty = true; }

                if (dirty)
                {
                    imp.defaultSampleSettings = s;
                    imp.SaveAndReimport();
                }
            }
        }

        private static AudioClip LoadClip(string assetPath)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null) Debug.LogWarning($"[Chapter1AudioSetupEditor] Missing AudioClip: {assetPath}");
            return clip;
        }

        private static void EnsureFolderPath(string path)
        {
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
