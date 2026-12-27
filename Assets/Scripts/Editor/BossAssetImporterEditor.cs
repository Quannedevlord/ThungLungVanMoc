using System.IO;
using ThungLungVanMoc.Systems.Boss;
using UnityEditor;
using UnityEngine;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Isolated importer and auto-wirer strictly for Map 1D Boss v2 assets under:
    ///   - Assets/Sprites/Boss/Map1D/
    ///   - Assets/Audio/Boss/Map1D/
    ///   - Assets/Resources/BossGuardianConfig.asset
    ///
    /// Strictly Unity 6.3 LTS safe:
    /// - Never touches PixelArtSetupTool or any assets outside Map 1D Boss folders.
    /// - Uses TextureImporterSettings + Single sprite mode (never TextureImporter.spritesheet).
    /// - Safe one-shot [InitializeOnLoadMethod] auto-wires any unassigned slots on domain reload
    ///   when outside Play Mode, and also exposes a manual menu item.
    /// </summary>
    public static class BossAssetImporterEditor
    {
        private const string ConfigAssetPath = "Assets/Resources/BossGuardianConfig.asset";
        private const string CharRoot = "Assets/Sprites/Boss/Map1D/Characters/";
        private const string SheetsRoot = "Assets/Sprites/Boss/Map1D/Sheets/";
        private const string PortraitRoot = "Assets/Sprites/Boss/Map1D/Portraits/";
        private const string VfxRoot = "Assets/Sprites/Boss/Map1D/VFX/";
        private const string AudioRoot = "Assets/Audio/Boss/Map1D/";

        // Exact shared torso-center X (128/256) & boot-baseline Y (18/208) for all 24 unified sheet frames
        private static readonly Vector2 UnifiedSheetPivot = new Vector2(0.50f, 18f / 208f);

        [InitializeOnLoadMethod]
        private static void ScheduleAutoWireCheck()
        {
            EditorApplication.delayCall += AutoWireIfNeeded;
        }

        private static void AutoWireIfNeeded()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Directory.Exists(CharRoot) && !Directory.Exists(VfxRoot) && !Directory.Exists(AudioRoot)) return;

            BossGuardianConfig cfg = AssetDatabase.LoadAssetAtPath<BossGuardianConfig>(ConfigAssetPath);
            if (cfg != null && IsFullyWired(cfg) && !NeedsVfxSingleModeRepair()) return;

            if (cfg != null && IsFullyWired(cfg) && NeedsVfxSingleModeRepair())
            {
                RepairBrokenVfxSingleModeOnly(cfg);
                return;
            }

            ImportAndWireInternal(verboseLog: true);
        }

        private static bool NeedsVfxSingleModeRepair()
        {
            return IsSpriteMultipleMode(VfxRoot + "vfx_boss_light_pillar.png")
                || IsSpriteMultipleMode(VfxRoot + "vfx_boss_void_tendril.png")
                || IsSpriteMultipleMode(VfxRoot + "vfx_boss_corrupted_decal.png");
        }

        private static bool IsSpriteMultipleMode(string assetPath)
        {
            if (!File.Exists(assetPath)) return false;
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            return ti != null && ti.spriteImportMode != SpriteImportMode.Single;
        }

        /// <summary>
        /// Repairs ONLY the 3 VFX textures (light pillar, void tendril, corrupted decal) that were
        /// stuck in Multiple/tight-crop/center-pivot mode without touching the 24 working sheet sprites,
        /// pulse ring, or any audio/config fields.
        /// </summary>
        private static void RepairBrokenVfxSingleModeOnly(BossGuardianConfig cfg)
        {
            ConfigureSprite(VfxRoot + "vfx_boss_light_pillar.png", 128f, FilterMode.Bilinear, new Vector2(0.50f, 0.02f), Vector4.zero);
            ConfigureSprite(VfxRoot + "vfx_boss_void_tendril.png", 160f, FilterMode.Point, new Vector2(0.50f, 0.03f), Vector4.zero);
            ConfigureSprite(VfxRoot + "vfx_boss_corrupted_decal.png", 128f, FilterMode.Point, new Vector2(0.50f, 0.50f), Vector4.zero);

            AssignSprite(ref cfg.vfxLightPillarSprite, VfxRoot + "vfx_boss_light_pillar.png");
            AssignSprite(ref cfg.vfxVoidTendrilSprite, VfxRoot + "vfx_boss_void_tendril.png");
            AssignSprite(ref cfg.vfxCorruptedDecalSprite, VfxRoot + "vfx_boss_corrupted_decal.png");

            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            Debug.Log("[BossAssetImporterEditor] Repaired Single/FullRect/Pivot import settings for vfx_boss_light_pillar, vfx_boss_void_tendril, and vfx_boss_corrupted_decal (24 sheets & pulse ring untouched).");
        }

        [MenuItem("ThungLungVanMoc/Import & Wire Map1D Boss Assets")]
        public static void ImportAndWireMenu()
        {
            ImportAndWireInternal(verboseLog: true);
        }

        private static bool IsFullyWired(BossGuardianConfig cfg)
        {
            if (cfg == null) return false;

            bool spritesReady =
                cfg.bodyPhase1Sprite != null &&
                cfg.bodyPhase2Sprite != null &&
                cfg.cloakSprite != null &&
                cfg.towerShieldSprite != null &&
                cfg.halberdSprite != null &&
                cfg.scytheSprite != null &&
                cfg.tendrilOverlaySprite != null &&
                cfg.dormantStatueSprite != null &&
                cfg.bossPortraitSprite != null &&
                cfg.vfxRuneRingSprite != null &&
                cfg.vfxLaserArrowSprite != null &&
                cfg.vfxCrescentArcSprite != null &&
                cfg.vfxVoidTendrilSprite != null &&
                cfg.vfxCorruptedDecalSprite != null &&
                cfg.vfxLightPillarSprite != null &&
                cfg.vfxPulseRingSprite != null &&
                cfg.vfxDustPuffSprite != null &&
                cfg.vfxSoftShadowSprite != null;

            bool unifiedSheetsReady =
                IsArrayComplete(cfg.p1WalkFrames, 4) &&
                IsArrayComplete(cfg.p1WalkBackFrames, 4) &&
                cfg.p1AttackWindup != null &&
                cfg.p1AttackCleave != null &&
                cfg.p1AttackThrust != null &&
                cfg.p1AttackSlam != null &&
                IsArrayComplete(cfg.p2WalkFrames, 4) &&
                IsArrayComplete(cfg.p2WalkBackFrames, 4) &&
                cfg.p2AttackWindup != null &&
                cfg.p2AttackCleave != null &&
                cfg.p2AttackThrust != null &&
                cfg.p2AttackKneelSlam != null;

            bool audioReady =
                cfg.sfxStep != null &&
                cfg.sfxHeavySlash != null &&
                cfg.sfxShieldBlock != null &&
                cfg.sfxPhaseTransform != null &&
                cfg.sfxRuneSlam != null &&
                cfg.sfxDeath != null;

            bool textReady =
                !string.IsNullOrEmpty(cfg.bossTitleText) &&
                !string.IsNullOrEmpty(cfg.bossSubtitleText) &&
                cfg.introDialogueLines != null && cfg.introDialogueLines.Length > 0 &&
                cfg.outroDialogueLines != null && cfg.outroDialogueLines.Length > 0 &&
                cfg.wakeRadius >= 1.5f;

            return spritesReady && unifiedSheetsReady && audioReady && textReady;
        }

        private static bool IsArrayComplete(Sprite[] arr, int expectedLen)
        {
            if (arr == null || arr.Length < expectedLen) return false;
            for (int i = 0; i < expectedLen; i++)
            {
                if (arr[i] == null) return false;
            }
            return true;
        }

        private static void ImportAndWireInternal(bool verboseLog)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            int configuredSprites = 0;
            int configuredAudio = 0;

            // 1. Character Multi-Part Sprites (PPU=64, Point, Uncompressed, FullRect, exact measured pivots)
            configuredSprites += ConfigureSprite(CharRoot + "boss_body_p1.png", 64f, FilterMode.Point, new Vector2(0.50f, 0.0875f), Vector4.zero);
            configuredSprites += ConfigureSprite(CharRoot + "boss_body_p2.png", 64f, FilterMode.Point, new Vector2(0.50f, 0.0875f), Vector4.zero);
            configuredSprites += ConfigureSprite(CharRoot + "boss_cloak.png", 64f, FilterMode.Point, new Vector2(0.50f, 0.0855f), Vector4.zero);
            configuredSprites += ConfigureSprite(CharRoot + "boss_tower_shield.png", 64f, FilterMode.Point, new Vector2(0.50f, 0.50f), Vector4.zero);
            configuredSprites += ConfigureSprite(CharRoot + "boss_halberd_p1.png", 64f, FilterMode.Point, new Vector2(0.50f, 0.24f), Vector4.zero);
            configuredSprites += ConfigureSprite(CharRoot + "boss_scythe_p2.png", 64f, FilterMode.Point, new Vector2(0.30f, 0.24f), Vector4.zero);
            configuredSprites += ConfigureSprite(CharRoot + "boss_back_tendril_p2.png", 64f, FilterMode.Point, new Vector2(0.50f, 0.086f), Vector4.zero);
            configuredSprites += ConfigureSprite(CharRoot + "boss_dormant_statue.png", 64f, FilterMode.Point, new Vector2(0.50f, 0.0875f), Vector4.zero);

            // 1B. Unified 24-Frame Full-Body Sprite Sheets (256x208 @ 64 PPU, Point, Uncompressed, FullRect, shared torso/boot pivot)
            int configuredSheets = 0;
            string[] sheetPrefixes = { "p1_walk", "p1_walk_back", "p1_attack", "p2_walk", "p2_walk_back", "p2_attack" };
            for (int s = 0; s < sheetPrefixes.Length; s++)
            {
                for (int i = 0; i < 4; i++)
                {
                    configuredSheets += ConfigureSprite($"{SheetsRoot}{sheetPrefixes[s]}_{i}.png", 64f, FilterMode.Point, UnifiedSheetPivot, Vector4.zero);
                }
            }

            // 2. Portrait Card (512x512 @ 100 PPU, Point, Uncompressed, waist flush bottom pivot 0.5, 0.0)
            configuredSprites += ConfigureSprite(PortraitRoot + "boss_portrait_card.png", 100f, FilterMode.Point, new Vector2(0.50f, 0.00f), Vector4.zero);

            // 3. VFX Sprites (exact manifest PPU, Point for pixel VFX, Bilinear for soft gradients & 512px pulse ring)
            configuredSprites += ConfigureSprite(VfxRoot + "vfx_boss_rune_ring.png", 256f, FilterMode.Point, new Vector2(0.50f, 0.50f), Vector4.zero);
            configuredSprites += ConfigureSprite(VfxRoot + "vfx_boss_crescent_arc.png", 64f, FilterMode.Point, new Vector2(0.50f, 0.50f), Vector4.zero);
            configuredSprites += ConfigureSprite(VfxRoot + "vfx_boss_void_tendril.png", 160f, FilterMode.Point, new Vector2(0.50f, 0.03f), Vector4.zero);
            configuredSprites += ConfigureSprite(VfxRoot + "vfx_boss_corrupted_decal.png", 128f, FilterMode.Point, new Vector2(0.50f, 0.50f), Vector4.zero);
            configuredSprites += ConfigureSprite(VfxRoot + "vfx_boss_light_pillar.png", 128f, FilterMode.Bilinear, new Vector2(0.50f, 0.02f), Vector4.zero);
            configuredSprites += ConfigureSprite(VfxRoot + "vfx_boss_laser_arrow.png", 256f, FilterMode.Bilinear, new Vector2(0.00f, 0.50f), new Vector4(12f, 0f, 46f, 0f));
            configuredSprites += ConfigureSprite(VfxRoot + "vfx_boss_pulse_ring.png", 512f, FilterMode.Bilinear, new Vector2(0.50f, 0.50f), Vector4.zero);
            configuredSprites += ConfigureSprite(VfxRoot + "vfx_boss_dust_puff.png", 64f, FilterMode.Bilinear, new Vector2(0.50f, 0.50f), Vector4.zero);
            configuredSprites += ConfigureSprite(VfxRoot + "vfx_boss_soft_shadow.png", 64f, FilterMode.Bilinear, new Vector2(0.50f, 0.50f), Vector4.zero);

            // 4. Boss SFX WAVs (DecompressOnLoad, Mono, PCM)
            string[] sfxFiles =
            {
                "sfx_boss_step.wav",
                "sfx_boss_heavy_slash.wav",
                "sfx_boss_shield_block.wav",
                "sfx_boss_phase_transform.wav",
                "sfx_boss_rune_slam.wav",
                "sfx_boss_death.wav"
            };
            for (int i = 0; i < sfxFiles.Length; i++)
            {
                configuredAudio += ConfigureAudioClip(AudioRoot + sfxFiles[i]);
            }

            // 5. Wire all sprites & SFX into Assets/Resources/BossGuardianConfig.asset
            BossGuardianConfig cfg = LoadOrCreateConfig();
            if (cfg == null)
            {
                Debug.LogError("[BossAssetImporterEditor] Failed to load or create " + ConfigAssetPath);
                return;
            }

            int wiredSprites = 0;
            int wiredAudio = 0;

            wiredSprites += AssignSprite(ref cfg.bodyPhase1Sprite, CharRoot + "boss_body_p1.png");
            wiredSprites += AssignSprite(ref cfg.bodyPhase2Sprite, CharRoot + "boss_body_p2.png");
            wiredSprites += AssignSprite(ref cfg.cloakSprite, CharRoot + "boss_cloak.png");
            wiredSprites += AssignSprite(ref cfg.towerShieldSprite, CharRoot + "boss_tower_shield.png");
            wiredSprites += AssignSprite(ref cfg.halberdSprite, CharRoot + "boss_halberd_p1.png");
            wiredSprites += AssignSprite(ref cfg.scytheSprite, CharRoot + "boss_scythe_p2.png");
            wiredSprites += AssignSprite(ref cfg.tendrilOverlaySprite, CharRoot + "boss_back_tendril_p2.png");
            wiredSprites += AssignSprite(ref cfg.dormantStatueSprite, CharRoot + "boss_dormant_statue.png");
            wiredSprites += AssignSprite(ref cfg.bossPortraitSprite, PortraitRoot + "boss_portrait_card.png");

            wiredSprites += AssignSprite(ref cfg.vfxRuneRingSprite, VfxRoot + "vfx_boss_rune_ring.png");
            wiredSprites += AssignSprite(ref cfg.vfxLaserArrowSprite, VfxRoot + "vfx_boss_laser_arrow.png");
            wiredSprites += AssignSprite(ref cfg.vfxCrescentArcSprite, VfxRoot + "vfx_boss_crescent_arc.png");
            wiredSprites += AssignSprite(ref cfg.vfxVoidTendrilSprite, VfxRoot + "vfx_boss_void_tendril.png");
            wiredSprites += AssignSprite(ref cfg.vfxCorruptedDecalSprite, VfxRoot + "vfx_boss_corrupted_decal.png");
            wiredSprites += AssignSprite(ref cfg.vfxLightPillarSprite, VfxRoot + "vfx_boss_light_pillar.png");
            wiredSprites += AssignSprite(ref cfg.vfxPulseRingSprite, VfxRoot + "vfx_boss_pulse_ring.png");
            wiredSprites += AssignSprite(ref cfg.vfxDustPuffSprite, VfxRoot + "vfx_boss_dust_puff.png");
            wiredSprites += AssignSprite(ref cfg.vfxSoftShadowSprite, VfxRoot + "vfx_boss_soft_shadow.png");

            // Wire all 24 Unified Full-Body Sprite Sheet frames
            int wiredSheets = 0;
            cfg.useUnifiedSpriteSheets = true;
            if (cfg.walkBackFrameOrder == null || cfg.walkBackFrameOrder.Length == 0)
            {
                cfg.walkBackFrameOrder = new[] { 0, 1, 2, 3 };
            }
            if (cfg.walkFps < 1f) cfg.walkFps = 7.0f;
            if (cfg.walkBackFps < 1f) cfg.walkBackFps = 6.5f;

            wiredSheets += AssignSpriteArray(ref cfg.p1WalkFrames, SheetsRoot + "p1_walk_", 4);
            wiredSheets += AssignSpriteArray(ref cfg.p1WalkBackFrames, SheetsRoot + "p1_walk_back_", 4);
            wiredSheets += AssignSprite(ref cfg.p1AttackWindup, SheetsRoot + "p1_attack_0.png");
            wiredSheets += AssignSprite(ref cfg.p1AttackCleave, SheetsRoot + "p1_attack_1.png");
            wiredSheets += AssignSprite(ref cfg.p1AttackThrust, SheetsRoot + "p1_attack_2.png");
            wiredSheets += AssignSprite(ref cfg.p1AttackSlam, SheetsRoot + "p1_attack_3.png");

            wiredSheets += AssignSpriteArray(ref cfg.p2WalkFrames, SheetsRoot + "p2_walk_", 4);
            wiredSheets += AssignSpriteArray(ref cfg.p2WalkBackFrames, SheetsRoot + "p2_walk_back_", 4);
            wiredSheets += AssignSprite(ref cfg.p2AttackWindup, SheetsRoot + "p2_attack_0.png");
            wiredSheets += AssignSprite(ref cfg.p2AttackCleave, SheetsRoot + "p2_attack_1.png");
            wiredSheets += AssignSprite(ref cfg.p2AttackThrust, SheetsRoot + "p2_attack_2.png");
            wiredSheets += AssignSprite(ref cfg.p2AttackKneelSlam, SheetsRoot + "p2_attack_3.png");

            // Keep existing 6 SFX wired (only assign if AudioClip exists under Assets/Audio/Boss/Map1D/)
            wiredAudio += AssignAudio(ref cfg.sfxStep, AudioRoot + "sfx_boss_step.wav");
            wiredAudio += AssignAudio(ref cfg.sfxHeavySlash, AudioRoot + "sfx_boss_heavy_slash.wav");
            wiredAudio += AssignAudio(ref cfg.sfxShieldBlock, AudioRoot + "sfx_boss_shield_block.wav");
            wiredAudio += AssignAudio(ref cfg.sfxPhaseTransform, AudioRoot + "sfx_boss_phase_transform.wav");
            wiredAudio += AssignAudio(ref cfg.sfxRuneSlam, AudioRoot + "sfx_boss_rune_slam.wav");
            wiredAudio += AssignAudio(ref cfg.sfxDeath, AudioRoot + "sfx_boss_death.wav");

            // Populate polished scale, wake radius & cutscene defaults cleanly
            if (cfg.visualScaleMultiplier < 1.15f) cfg.visualScaleMultiplier = 1.42f;
            if (cfg.wakeRadius < 1.5f || cfg.wakeRadius > 4.5f) cfg.wakeRadius = 3.5f;
            if (string.IsNullOrEmpty(cfg.bossTitleText)) cfg.bossTitleText = "HỘ VỆ CỔ ĐIỆN";
            if (string.IsNullOrEmpty(cfg.bossSubtitleText)) cfg.bossSubtitleText = "Lời Thề Bị Lãng Quên";
            if (cfg.introDialogueLines == null || cfg.introDialogueLines.Length == 0)
            {
                cfg.introDialogueLines = new[]
                {
                    "Kẻ mang kiếm cổ... ngươi dám đánh thức lời thề ngàn năm ư?",
                    "Bước qua xác ta nếu ngươi muốn chạm vào cánh cổng phía sau."
                };
            }
            else if (cfg.introDialogueLines[0] != null && cfg.introDialogueLines[0].Contains("kiếm kiếm"))
            {
                cfg.introDialogueLines[0] = "Kẻ mang kiếm cổ... ngươi dám đánh thức lời thề ngàn năm ư?";
            }
            if (cfg.outroDialogueLines == null || cfg.outroDialogueLines.Length == 0)
            {
                cfg.outroDialogueLines = new[]
                {
                    "Ánh kiếm ấy... cuối cùng cũng cắt đứt xiềng xích Sương Rỗng.",
                    "Hãy đi tiếp, người thừa kế... phong ấn này giờ thuộc về ngươi."
                };
            }

            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();

            if (verboseLog)
            {
                Debug.Log($"[BossAssetImporterEditor] Configured {configuredSheets}/24 unified sheet frames, {configuredSprites}/18 legacy/VFX sprites & {configuredAudio}/6 audio clips. Wired {wiredSheets}/24 sheet frames + {wiredSprites}/18 sprites + {wiredAudio}/6 SFX into {ConfigAssetPath}.");
            }
        }

        private static int ConfigureSprite(string assetPath, float ppu, FilterMode filterMode, Vector2 pivot, Vector4 border)
        {
            if (!File.Exists(assetPath)) return 0;

            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (ti == null) return 0;
            }

            TextureImporterSettings settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);

            bool changed = false;

            // IMPORTANT: Write all properties onto TextureImporterSettings BEFORE SetTextureSettings(settings),
            // otherwise SetTextureSettings overwrites spriteMode / PPU / filterMode back to old cached values!
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; settings.textureType = TextureImporterType.Sprite; changed = true; }
            if (settings.spriteMode != (int)SpriteImportMode.Single) { settings.spriteMode = (int)SpriteImportMode.Single; changed = true; }
            if (!Mathf.Approximately(settings.spritePixelsPerUnit, ppu)) { settings.spritePixelsPerUnit = ppu; changed = true; }
            if (settings.filterMode != filterMode) { settings.filterMode = filterMode; changed = true; }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (settings.mipmapEnabled) { settings.mipmapEnabled = false; changed = true; }
            if (settings.wrapMode != TextureWrapMode.Clamp) { settings.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (settings.npotScale != TextureImporterNPOTScale.None) { settings.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (!settings.alphaIsTransparency) { settings.alphaIsTransparency = true; changed = true; }
            if (ti.maxTextureSize < 1024) { ti.maxTextureSize = 2048; changed = true; }

            if (settings.spriteMeshType != SpriteMeshType.FullRect) { settings.spriteMeshType = SpriteMeshType.FullRect; changed = true; }
            if (settings.spriteAlignment != (int)SpriteAlignment.Custom) { settings.spriteAlignment = (int)SpriteAlignment.Custom; changed = true; }
            if ((settings.spritePivot - pivot).sqrMagnitude > 0.00001f) { settings.spritePivot = pivot; changed = true; }
            if ((settings.spriteBorder - border).sqrMagnitude > 0.01f) { settings.spriteBorder = border; changed = true; }

            if (changed)
            {
                ti.SetTextureSettings(settings);
                ti.SaveAndReimport();
            }

            return 1;
        }

        private static int ConfigureAudioClip(string assetPath)
        {
            if (!File.Exists(assetPath)) return 0;

            AudioImporter ai = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (ai == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                ai = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                if (ai == null) return 0;
            }

            bool changed = false;
            if (!ai.forceToMono) { ai.forceToMono = true; changed = true; }

            AudioImporterSampleSettings sample = ai.defaultSampleSettings;
            if (sample.loadType != AudioClipLoadType.DecompressOnLoad) { sample.loadType = AudioClipLoadType.DecompressOnLoad; changed = true; }
            if (sample.compressionFormat != AudioCompressionFormat.PCM) { sample.compressionFormat = AudioCompressionFormat.PCM; changed = true; }

            if (changed)
            {
                ai.defaultSampleSettings = sample;
                ai.SaveAndReimport();
            }

            return 1;
        }

        private static BossGuardianConfig LoadOrCreateConfig()
        {
            BossGuardianConfig cfg = AssetDatabase.LoadAssetAtPath<BossGuardianConfig>(ConfigAssetPath);
            if (cfg != null) return cfg;

            if (!Directory.Exists("Assets/Resources"))
            {
                Directory.CreateDirectory("Assets/Resources");
            }
            cfg = ScriptableObject.CreateInstance<BossGuardianConfig>();
            AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
            AssetDatabase.SaveAssets();
            return cfg;
        }

        private static int AssignSprite(ref Sprite slot, string assetPath)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sp == null) return 0;
            slot = sp;
            return 1;
        }

        private static int AssignSpriteArray(ref Sprite[] array, string prefixPath, int count)
        {
            if (array == null || array.Length != count) array = new Sprite[count];
            int loaded = 0;
            for (int i = 0; i < count; i++)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{prefixPath}{i}.png");
                if (sp != null)
                {
                    array[i] = sp;
                    loaded++;
                }
            }
            return loaded;
        }

        private static int AssignAudio(ref AudioClip slot, string assetPath)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null) return 0;
            slot = clip;
            return 1;
        }
    }
}
