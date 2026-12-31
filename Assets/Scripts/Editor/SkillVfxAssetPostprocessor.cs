#if UNITY_EDITOR
using System;
using System.IO;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.UI;
using UnityEditor;
using UnityEngine;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Automatically enforces crisp pixel-art TextureImporter settings (Sprite, Point, Uncompressed, PPU=32, No MipMaps)
    /// on Assets/Sprites/VFX/Skills/*.png, wires Assets/Resources/SkillVfxLibrary.asset &amp; Chapter1AudioLibrary.asset,
    /// and provides a strictly Editor-only test helper menu item for rapid Phase 2 skill/talent rank testing.
    /// </summary>
    [InitializeOnLoad]
    public sealed class SkillVfxAssetPostprocessor : AssetPostprocessor
    {
        private const string SkillVfxFolder = "Assets/Sprites/VFX/Skills";
        private const string EmeraldVfxFolder = "Assets/Sprites/VFX/SwordTiers/Emerald_Lv2";
        private const string SkillVfxLibraryPath = "Assets/Resources/SkillVfxLibrary.asset";
        private const string ArenChibiResourcesPath = "Assets/_Game/Resources/ArenChibiResources.asset";
        private const string ArenChibiResourcesAltPath = "Assets/Resources/ArenChibiResources.asset";
        private const string SkillSfxPrefix = "Assets/Audio/SFX/Combat/SFX_Skill_";
        private const float TargetPpu = 32f;

        private static bool _syncQueued;

        static SkillVfxAssetPostprocessor()
        {
            QueueLibrarySync();
        }

        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            bool isSkillVfx = p.StartsWith(SkillVfxFolder + "/", StringComparison.OrdinalIgnoreCase);
            bool isEmeraldVfx = p.StartsWith(EmeraldVfxFolder + "/", StringComparison.OrdinalIgnoreCase);
            if (!isSkillVfx && !isEmeraldVfx) return;

            TextureImporter imp = assetImporter as TextureImporter;
            if (imp == null) return;

            string fileName = Path.GetFileName(p);
            bool isMeleeTierSprite = isEmeraldVfx && fileName.StartsWith("aren_", StringComparison.OrdinalIgnoreCase);
            bool isThrustStreak = isEmeraldVfx && fileName.Equals("aren_thrust_streak_emerald.png", StringComparison.OrdinalIgnoreCase);

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = isMeleeTierSprite ? 64f : TargetPpu;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            if (isThrustStreak)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.09375f, 0.5f);
            }
            else
            {
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(0.5f, 0.5f);
            }
            imp.SetTextureSettings(settings);
        }

        private void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(SkillSfxPrefix, StringComparison.OrdinalIgnoreCase)) return;

            AudioImporter imp = assetImporter as AudioImporter;
            if (imp == null) return;

            imp.forceToMono = true;
            imp.loadInBackground = false;
            AudioImporterSampleSettings s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.PCM;
            imp.defaultSampleSettings = s;
        }

        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            bool relevant = false;
            for (int i = 0; i < importedAssets.Length; i++)
            {
                string p = importedAssets[i].Replace('\\', '/');
                if (p.StartsWith(SkillVfxFolder, StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith(EmeraldVfxFolder, StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith(SkillSfxPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    relevant = true;
                    break;
                }
            }
            if (relevant) QueueLibrarySync();
        }

        private static void QueueLibrarySync()
        {
            if (_syncQueued) return;
            _syncQueued = true;
            EditorApplication.delayCall += () =>
            {
                _syncQueued = false;
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                SyncSkillVfxAndAudioLibraries(logResult: false);
            };
        }

        [MenuItem("Tools/ThungLungVanMoc/Sync Skill VFX & Audio Libraries", priority = 50)]
        public static void MenuSyncSkillLibraries()
        {
            SyncSkillVfxAndAudioLibraries(logResult: true);
        }

        /// <summary>
        /// DEV-ONLY TEST HELPER (strictly #if UNITY_EDITOR): grants +5 Levels (+5 Skill Points, +5 Talent Points)
        /// and unlocks the Ancient Sword if needed so Rank 1..5 active skills &amp; passives can be tested immediately.
        /// </summary>
        [MenuItem("Tools/ThungLungVanMoc/Test Grant +5 Levels (Dev Only)", priority = 90)]
        public static void DevTestGrantFiveLevels()
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Test Grant +5 Levels (Dev Only)",
                    "Vui lòng nhấn Play Mode trước khi dùng lệnh Test Grant +5 Levels!",
                    "OK");
                return;
            }

            PlayerProgressState stats = PlayerProgressState.Instance;
            if (!stats.HasSword)
            {
                stats.AcquireAncientSword(null, null);
                ArenPlayerController.Instance?.SyncSwordVisual();
            }

            for (int i = 0; i < 5; i++)
            {
                if (stats.IsMaxLevel) break;
                stats.AddExp(Mathf.Max(1, stats.ExpToNextLevel));
            }

            stats.RestoreFull();
            EscMenuHud.ShowToast($"[DEV] +5 Cấp → Lv {stats.Level} ({stats.UnspentSkillPoints} ĐKN, {stats.UnspentTalentPoints} ĐTP)", 2.8f);
        }

        public static void SyncSkillVfxAndAudioLibraries(bool logResult)
        {
            if (!Directory.Exists(SkillVfxFolder)) return;

            EnsureResourcesFolder();
            ReimportSkillsFolderIfNeeded();

            SkillVfxLibrary vfxLib = AssetDatabase.LoadAssetAtPath<SkillVfxLibrary>(SkillVfxLibraryPath);
            if (vfxLib == null)
            {
                vfxLib = ScriptableObject.CreateInstance<SkillVfxLibrary>();
                AssetDatabase.CreateAsset(vfxLib, SkillVfxLibraryPath);
            }

            vfxLib.piercingLanceFrames = new[]
            {
                LoadSprite("vfx_piercing_lance_0.png"),
                LoadSprite("vfx_piercing_lance_1.png")
            };
            vfxLib.whirlwindRingFrames = new[]
            {
                LoadSprite("vfx_whirlwind_ring_0.png"),
                LoadSprite("vfx_whirlwind_ring_1.png"),
                LoadSprite("vfx_whirlwind_ring_2.png")
            };
            vfxLib.leapSlashArc = LoadSprite("vfx_leap_slash_arc.png");
            vfxLib.leapImpactFrames = new[]
            {
                LoadSprite("vfx_leap_impact_0.png"),
                LoadSprite("vfx_leap_impact_1.png"),
                LoadSprite("vfx_leap_impact_2.png")
            };
            vfxLib.guardAuraFrames = new[]
            {
                LoadSprite("vfx_guard_aura_0.png"),
                LoadSprite("vfx_guard_aura_1.png")
            };
            vfxLib.guardDomeFrames = new[]
            {
                LoadSprite("vfx_guard_dome_0.png"),
                LoadSprite("vfx_guard_dome_1.png")
            };
            vfxLib.guardCrestOrb = LoadSprite("vfx_guard_crest_orb.png");
            vfxLib.guardAbsorb = LoadSprite("vfx_guard_absorb.png");
            vfxLib.swordWaveFrames = new[]
            {
                LoadSprite("vfx_sword_wave_0.png"),
                LoadSprite("vfx_sword_wave_1.png"),
                LoadSprite("vfx_sword_wave_2.png")
            };
            vfxLib.swordWaveImpact = LoadSprite("vfx_sword_wave_impact.png");
            vfxLib.critSpark = LoadSprite("vfx_crit_spark.png");
            vfxLib.lifestealSpark = LoadSprite("vfx_lifesteal_spark.png");

            // Wire dedicated Emerald Lv2 Sword Tier skill VFX sprites
            if (Directory.Exists(EmeraldVfxFolder))
            {
                ReimportEmeraldFolderIfNeeded();
                vfxLib.piercingLanceFramesEmerald = new[]
                {
                    LoadEmeraldSprite("vfx_piercing_lance_0_emerald.png"),
                    LoadEmeraldSprite("vfx_piercing_lance_1_emerald.png")
                };
                vfxLib.whirlwindRingFramesEmerald = new[]
                {
                    LoadEmeraldSprite("vfx_whirlwind_ring_0_emerald.png"),
                    LoadEmeraldSprite("vfx_whirlwind_ring_1_emerald.png"),
                    LoadEmeraldSprite("vfx_whirlwind_ring_2_emerald.png")
                };
                vfxLib.leapSlashArcEmerald = LoadEmeraldSprite("vfx_leap_slash_arc_emerald.png");
                vfxLib.swordWaveFramesEmerald = new[]
                {
                    LoadEmeraldSprite("vfx_sword_wave_0_emerald.png"),
                    LoadEmeraldSprite("vfx_sword_wave_1_emerald.png"),
                    LoadEmeraldSprite("vfx_sword_wave_2_emerald.png")
                };
                vfxLib.swordWaveImpactEmerald = LoadEmeraldSprite("vfx_sword_wave_impact_emerald.png");
                vfxLib.critSparkEmerald = LoadEmeraldSprite("vfx_crit_spark_emerald.png");

                SyncEmeraldMeleeVfxOntoChibiResources();
            }

            EditorUtility.SetDirty(vfxLib);

            // Also wire the 5 new Combat Skill SFX into Chapter1AudioLibrary.asset cleanly
            Chapter1AudioLibrary audioLib = AssetDatabase.LoadAssetAtPath<Chapter1AudioLibrary>(Chapter1AudioSetupEditor.LibraryAssetPath);
            if (audioLib != null)
            {
                bool audioDirty = false;
                audioDirty |= AssignIfDifferent(ref audioLib.sfxSkillWhirlwind, $"{SkillSfxPrefix}Whirlwind.wav");
                audioDirty |= AssignIfDifferent(ref audioLib.sfxSkillLeapSlam, $"{SkillSfxPrefix}Leap_Slam.wav");
                audioDirty |= AssignIfDifferent(ref audioLib.sfxSkillGuardCast, $"{SkillSfxPrefix}Guard_Cast.wav");
                audioDirty |= AssignIfDifferent(ref audioLib.sfxSkillGuardBlock, $"{SkillSfxPrefix}Guard_Block.wav");
                audioDirty |= AssignIfDifferent(ref audioLib.sfxSkillSwordWave, $"{SkillSfxPrefix}Sword_Wave.wav");
                if (audioDirty) EditorUtility.SetDirty(audioLib);
            }

            AssetDatabase.SaveAssets();
            if (logResult)
                Debug.Log($"[SkillVfxAssetPostprocessor] Synced SkillVfxLibrary ({SkillVfxLibraryPath}) & Skill Combat SFX.");
        }

        private static void ReimportSkillsFolderIfNeeded()
        {
            string[] pngs = Directory.GetFiles(SkillVfxFolder, "*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < pngs.Length; i++)
            {
                string path = pngs[i].Replace('\\', '/');
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool dirty =
                    imp.textureType != TextureImporterType.Sprite ||
                    imp.spriteImportMode != SpriteImportMode.Single ||
                    Mathf.Abs(imp.spritePixelsPerUnit - TargetPpu) > 0.01f ||
                    imp.filterMode != FilterMode.Point ||
                    imp.textureCompression != TextureImporterCompression.Uncompressed ||
                    imp.mipmapEnabled ||
                    !imp.alphaIsTransparency;
                if (dirty) imp.SaveAndReimport();
            }
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SkillVfxFolder}/{fileName}");
        }

        private static Sprite LoadEmeraldSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{EmeraldVfxFolder}/{fileName}");
        }

        public static void SyncEmeraldMeleeVfxOntoChibiResources()
        {
            if (!Directory.Exists(EmeraldVfxFolder)) return;
            ReimportEmeraldFolderIfNeeded();

            ArenChibiResources res = AssetDatabase.LoadAssetAtPath<ArenChibiResources>(ArenChibiResourcesPath);
            if (res == null) res = AssetDatabase.LoadAssetAtPath<ArenChibiResources>(ArenChibiResourcesAltPath);
            if (res == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:ArenChibiResources");
                if (guids != null && guids.Length > 0)
                    res = AssetDatabase.LoadAssetAtPath<ArenChibiResources>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            if (res == null) return;

            Sprite wide = LoadEmeraldSprite("aren_slash_smear_wide_emerald.png");
            Sprite heavy = LoadEmeraldSprite("aren_slash_smear_heavy_emerald.png");
            Sprite thrust = LoadEmeraldSprite("aren_thrust_streak_emerald.png");
            bool dirty = false;
            if (wide != null && res.slashSmearWideEmerald != wide) { res.slashSmearWideEmerald = wide; dirty = true; }
            if (heavy != null && res.slashSmearHeavyEmerald != heavy) { res.slashSmearHeavyEmerald = heavy; dirty = true; }
            if (thrust != null && res.thrustStreakEmerald != thrust) { res.thrustStreakEmerald = thrust; dirty = true; }
            if (dirty) EditorUtility.SetDirty(res);
        }

        private static void ReimportEmeraldFolderIfNeeded()
        {
            if (!Directory.Exists(EmeraldVfxFolder)) return;
            string[] pngs = Directory.GetFiles(EmeraldVfxFolder, "*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < pngs.Length; i++)
            {
                string path = pngs[i].Replace('\\', '/');
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                string fileName = Path.GetFileName(path);
                float expectedPpu = fileName.StartsWith("aren_", StringComparison.OrdinalIgnoreCase) ? 64f : TargetPpu;
                bool isThrust = fileName.Equals("aren_thrust_streak_emerald.png", StringComparison.OrdinalIgnoreCase);

                TextureImporterSettings tis = new TextureImporterSettings();
                imp.ReadTextureSettings(tis);
                bool pivotDirty = isThrust
                    ? (tis.spriteAlignment != (int)SpriteAlignment.Custom || Mathf.Abs(tis.spritePivot.x - 0.09375f) > 0.002f)
                    : (tis.spriteAlignment != (int)SpriteAlignment.Center);

                bool dirty =
                    imp.textureType != TextureImporterType.Sprite ||
                    imp.spriteImportMode != SpriteImportMode.Single ||
                    Mathf.Abs(imp.spritePixelsPerUnit - expectedPpu) > 0.01f ||
                    imp.filterMode != FilterMode.Point ||
                    imp.textureCompression != TextureImporterCompression.Uncompressed ||
                    imp.mipmapEnabled ||
                    !imp.alphaIsTransparency ||
                    pivotDirty;
                if (dirty) imp.SaveAndReimport();
            }
        }

        private static bool AssignIfDifferent(ref AudioClip field, string path)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null && field != clip)
            {
                field = clip;
                return true;
            }
            return false;
        }

        private static void EnsureResourcesFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
        }
    }
}
#endif
