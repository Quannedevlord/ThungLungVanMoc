using System;
using System.Collections.Generic;
using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Unity 6.3 LTS Scene Builder for upgraded Map 1C - Temple Gate (Corrupted / Blighted Zone)
    /// (Assets/Scenes/Map1C_TempleGate.unity).
    /// - Uses dedicated seamless 64px pixel-art assets in Assets/Sprites/Environment/Chapter1/Map1C_Upgraded/
    ///   locked to the image_ae8804.jpg / map1C.png dusty plum-charcoal, burgundy-plum cliff,
    ///   warm-taupe plaza, vivid magenta-violet rune, abyssal-teal pool & pink spirit blossom palette.
    /// - Uses custom Map 1C shaders (CorruptedMiasma, RunePulse, PoolRipple, FoliageSway),
    ///   148 deg down-right cast shadows matching upgraded Map 1A & 1B (without modifying shared helpers),
    ///   and CorruptedAmbientParticlesFX (matching TwoConstants velocity curves on all axes).
    /// - Wires the central walk-on Teleport Pedestal (TeleportPedestalInteractable, [E] prompt, no auto-teleport)
    ///   to load Map1D_BossArena at Spawn_FromMap1C, and removes the conflicting ScenePortalTrigger on Portal_To_Map1D.
    /// Menu: ThungLungVanMoc/4. Build Map 1C (Temple Gate)
    /// </summary>
    public static class BuildMap1CEditor
    {
        private const string ScenePath = "Assets/Scenes/Map1C_TempleGate.unity";
        private const string UpgradedArtFolder = "Assets/Sprites/Environment/Chapter1/Map1C_Upgraded";
        private const string UpgradedMatFolder = "Assets/Materials/Map1C_Upgraded";

        // Dedicated Map 1C upgraded PNGs (PPU = 64, Point, Uncompressed)
        private const string UpgradedVfxFolder  = UpgradedArtFolder + "/VFX";
        private const string VolumeProfilePath  = UpgradedMatFolder + "/Profile_Map1C_Corrupted.asset";
        private const string GroundCanvasPath   = UpgradedArtFolder + "/map1c_ground_canvas_64px.png";
        private const string CliffStripPath     = UpgradedArtFolder + "/map1c_cliff_strip_64px.png";
        private const string CourtyardPlazaPath = UpgradedArtFolder + "/map1c_courtyard_plaza_64px.png";
        private const string LandmarksSheetPath = UpgradedArtFolder + "/map1c_landmarks_64px.png";
        private const string NatureSheetPath    = UpgradedArtFolder + "/map1c_nature_props_64px.png";
        private const string FxSporesPath       = UpgradedArtFolder + "/map1c_fx_spores_32px.png";
        private const string FxMistPath         = UpgradedArtFolder + "/map1c_fx_mist_32px.png";

        // Dedicated Map 1C VFX textures (PPU = 64, Point, Uncompressed)
        private const string VfxMagicCirclePath   = UpgradedVfxFolder + "/vfx_1c_magic_circle_256.png";
        private const string VfxShockwavePath     = UpgradedVfxFolder + "/vfx_1c_shockwave_ring_256.png";
        private const string VfxPillarBeamPath    = UpgradedVfxFolder + "/vfx_1c_pillar_beam_128x256.png";
        private const string VfxHollowFissurePath = UpgradedVfxFolder + "/vfx_1c_hollow_fissures_256x192.png";
        private const string VfxGateSealPath      = UpgradedVfxFolder + "/vfx_1c_gate_seal_128x160.png";
        private const string VfxPoolRipplePath    = UpgradedVfxFolder + "/vfx_1c_pool_ripple_256x224.png";
        private const string VfxBrazierPedPath    = UpgradedVfxFolder + "/vfx_1c_brazier_pedestal_64.png";
        private const string VfxBrazierFlamePath  = UpgradedVfxFolder + "/vfx_1c_brazier_flames_64.png";
        private const string VfxParticlesPath     = UpgradedVfxFolder + "/vfx_1c_particles_32px.png";
        private const string VfxGlowDiscPath      = UpgradedVfxFolder + "/vfx_1c_glow_disc_64.png";

        // Landmark anchor arrays shared across layers
        private static readonly Vector3[] CrystalPositions =
        {
            new Vector3(-2.35f,  4.05f, 0f),
            new Vector3(-6.05f,  3.35f, 0f),
            new Vector3( 7.05f,  3.35f, 0f),
            new Vector3(-6.10f, -4.95f, 0f),
            new Vector3( 7.10f, -4.95f, 0f)
        };
        private static readonly Vector3[] HollowPositions =
        {
            new Vector3(-9.6f,  3.5f, 0f),
            new Vector3(10.0f,  3.7f, 0f),
            new Vector3(-9.5f, -7.0f, 0f),
            new Vector3(10.2f, -6.5f, 0f)
        };
        private static readonly Vector3[] BrazierPositions =
        {
            new Vector3(-3.8f,  2.15f, 0f),
            new Vector3( 4.8f,  2.15f, 0f),
            new Vector3(-3.8f, -4.15f, 0f),
            new Vector3( 4.8f, -4.15f, 0f)
        };

        // Read-only shared assets (NEVER re-imported or modified)
        private const string WhiteOverlayPath = "Assets/Sprites/Environment/EnvironmentFX/fx_white_4x4.png";
        private static readonly string[] FxSheetPaths =
        {
            "Assets/Sprites/Environment/EnvironmentFX/atmosphere_animated_fx_32px.png",
            "Assets/Sprites/Environment/EnvironmentFX/atmosphere_canopy_overlays_32px.png"
        };

        // Exact Map 1C landmarks & anchors (36 x 26 grid -> world X=-18..18, Y=-13..13)
        private static readonly Vector3 GuardianStatueFootPos = new Vector3(3.9f, -1.25f, 0f);
        private static readonly Vector3 TeleportDaisCenterPos = new Vector3(0.5f, -0.5f, 0f);
        private static readonly Vector3 NorthGatePos          = new Vector3(0.5f,  7.0f, 0f);
        private static readonly Vector3 SouthGatePos          = new Vector3(0.5f, -9.2f, 0f);
        private static readonly Vector3 WestPoolPos           = new Vector3(-13.2f, -1.8f, 0f);
        private static readonly Vector3 EastPoolPos           = new Vector3( 13.8f, -1.8f, 0f);
        private static readonly Vector3 BlossomGrovePos       = new Vector3( 14.6f,  3.5f, 0f);

        private struct SliceSpec
        {
            public string Name;
            public int TopX, TopY, W, H;
            public SpriteAlignment Alignment;
            public Vector2 Pivot;

            public SliceSpec(string name, int topX, int topY, int w, int h, SpriteAlignment alignment, Vector2 pivot)
            {
                Name = name;
                TopX = topX;
                TopY = topY;
                W = w;
                H = h;
                Alignment = alignment;
                Pivot = pivot;
            }
        }

        private static Dictionary<string, Sprite> _sprites;
        private static HashSet<string> _missingSprites;

        // Scene wiring references
        private static GameObject _bossGuardianInstanceRef;
        private static GameObject _dormantStatueRef;
        private static GameObject _awakeningStatueRef;
        private static GameObject _emptyPedestalRef;
        private static SpriteRenderer _teleportDaisRendererRef;
        private static SpriteRenderer _magicCircleRendererRef;
        private static SpriteRenderer _shockwaveRendererRef;
        private static SpriteRenderer _pillarBeamRendererRef;
        private static Animator _teleportVfxAnimatorRef;
        private static Light2D _teleportPointLightRef;
        private static CorruptedAmbientParticlesFX _ambientFxRef;
        private static SpriteRenderer _miraBackpackRendererRef;
        private static SpriteRenderer _journalPageRendererRef;

        [MenuItem("ThungLungVanMoc/4. Build Map 1C (Temple Gate)", priority = 4)]
        public static void BuildMap1C()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Importing & slicing upgraded Map 1C 64px assets...", 0.10f);
                EnsureFolderPath(UpgradedMatFolder);
                EnsureFolderPath("Assets/Scenes");
                EnsureMap1CUpgradedAssetsImportedAndSliced();

                _sprites = LoadAllSprites();
                _missingSprites = new HashSet<string>(StringComparer.Ordinal);
                _bossGuardianInstanceRef = null;
                _dormantStatueRef = null;
                _awakeningStatueRef = null;
                _emptyPedestalRef = null;
                _teleportDaisRendererRef = null;
                _magicCircleRendererRef = null;
                _shockwaveRendererRef = null;
                _pillarBeamRendererRef = null;
                _teleportVfxAnimatorRef = null;
                _teleportPointLightRef = null;
                _ambientFxRef = null;
                _miraBackpackRendererRef = null;
                _journalPageRendererRef = null;

                bool prefabsMissing =
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.TeleportPortalVfxPrefabPath) == null ||
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.TempleBrazierPrefabPath) == null ||
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.BossGuardianPrefabPath) == null;

                if (prefabsMissing)
                {
                    Debug.Log("[BuildMap1CEditor] Missing Chapter 1 prefabs -> Running PixelArtSetupTool...");
                    PixelArtSetupTool.RunSetupAll();
                    _sprites = LoadAllSprites();
                }

                PixelArtSetupTool.ConfigureSortingLayers();
                PixelArtSetupTool.ConfigureYSorting();

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Creating scene & dusky plum-mauve lighting...", 0.22f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                SetupCameraAndLighting();

                // Exact 7-group Hierarchy convention matching Maps 1A, 1B & 1D
                GameObject grp01 = new GameObject("01_Grid_And_Tilemaps");
                GameObject grp02 = new GameObject("02_Buildings_And_Structures");
                GameObject grp03 = new GameObject("03_Nature_And_Forest");
                GameObject grp04 = new GameObject("04_CombatYard_Props");
                GameObject grp05 = new GameObject("05_Canopy_And_Shadows");
                GameObject grp06 = new GameObject("06_Atmosphere_And_VoidFog");
                GameObject grp07 = new GameObject("07_Interactables_And_Spawns");

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Placing seamless blighted ground, sculpted cliffs & plaza...", 0.36f);
                BuildTerrainCliffAndPlaza(grp01.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Building Temple Gates, braziers, obelisks, statue & dais...", 0.50f);
                BuildGatesCourtyardAndShrine(grp02.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Planting corrupted void forest, spirit blossoms & pools...", 0.64f);
                BuildCorruptedForestAndPonds(grp03.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Placing Mira storytelling clues & courtyard rubble...", 0.72f);
                BuildStorytellingProps(grp04.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Configuring 148 deg cast shadows, contact AO & miasma veil...", 0.82f);
                MapShadowController shadowCtrl = BuildShadowsAndMiasma(grp05.transform);
                MapShadowPreset preset1C = CreateUpgradedMap1CShadowPreset();
                int castShadowCount = MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, preset1C);
                ApplyMap1CMaterialsPostPass(grp02.transform, grp03.transform, grp04.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Building corrupted spores, wisps, blossom petals & pool mist...", 0.90f);
                BuildMistAndParticles(grp06.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Wiring walk-on Teleport Pedestal, spawns, portals & bounds...", 0.95f);
                BuildInteractablesAndSpawns(grp07.transform);
                Chapter1AudioSetupEditor.AttachAudioSystemToActiveScene();

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    Debug.Log($"[BuildMap1CEditor] Upgraded Map 1C built & saved at: {ScenePath} | Cast shadows: {castShadowCount}");
                }
                else
                {
                    Debug.LogError($"[BuildMap1CEditor] Failed to save scene: {ScenePath}");
                }

                if (_missingSprites.Count > 0)
                {
                    Debug.LogWarning("[BuildMap1CEditor] Missing sprites: " + string.Join(", ", _missingSprites));
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        #region Asset Import & Slicing (Unity 6 ISpriteEditorDataProvider)

        private static void EnsureMap1CUpgradedAssetsImportedAndSliced()
        {
            ConfigureSingleCanvasTexture(GroundCanvasPath, 4096);
            ConfigureSingleCanvasTexture(CliffStripPath, 4096);
            ConfigureSingleCanvasTexture(CourtyardPlazaPath, 1024);

            SliceSheet(LandmarksSheetPath, 1024, 768, 2048, new[]
            {
                new SliceSpec("gate_1c_temple_north_sealed",   0,   0, 320, 256, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("gate_1c_temple_north_open",   320,   0, 320, 256, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("gate_1c_south_arch",          640,   0, 256, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("dais_1c_teleport_void",         0, 256, 256, 256, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("dais_1c_teleport_purified",   256, 256, 256, 256, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("statue_1c_guardian_dormant",  512, 256, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("statue_1c_guardian_awakening",640, 256, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("statue_1c_pedestal_empty",    768, 256, 128, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("obelisk_1c_rune_a",             0, 512,  64, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("obelisk_1c_rune_b",            64, 512,  64, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("crystal_1c_large",            128, 512, 128, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("crystal_1c_med",              256, 512,  64,  96, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("pool_1c_west_3x3",            320, 512, 256, 224, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("pool_1c_east_3x3",            576, 512, 256, 224, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
            });

            SliceSheet(NatureSheetPath, 1024, 512, 2048, new[]
            {
                new SliceSpec("tree_1c_void_pine_3x3",          0,   0, 192, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("tree_1c_void_pine_narrow_2x3", 192,   0, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("tree_1c_dead_gnarled_2x3",     320,   0, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("tree_1c_spirit_blossom_2x3",   448,   0, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("tree_1c_spirit_sapling_1x2",   576,   0,  64, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("bush_1c_thorn_64",             640,   0,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("bush_1c_thorn_wide_128",       704,   0, 128,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("boulder_1c_slate_lg_64",       832,   0,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("boulder_1c_slate_sm_64",       896,   0,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("stump_1c_blighted_64",         960,   0,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("reeds_1c_dead_64",             640,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shroom_1c_violet_64",          704,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("rubble_1c_blocks_64",          768,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("prop_1c_mira_backpack_64",     832,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("prop_1c_journal_page_64",      896,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("roots_1c_void_128",            640, 128, 128, 128, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
            });

            ConfigureParticleStripTexture(FxSporesPath);
            ConfigureParticleStripTexture(FxMistPath);

            // Custom pixel-art VFX textures (PPU = 64, Point, Uncompressed)
            ConfigureSingleCanvasTexture(VfxMagicCirclePath, 512);
            ConfigureSingleCanvasTexture(VfxShockwavePath, 512);
            ConfigureSingleCanvasTexturePivot(VfxPillarBeamPath, 512, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f));
            ConfigureSingleCanvasTexture(VfxHollowFissurePath, 512);
            ConfigureSingleCanvasTexturePivot(VfxGateSealPath, 512, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f));
            ConfigureSingleCanvasTexture(VfxPoolRipplePath, 512);
            ConfigureSingleCanvasTexturePivot(VfxBrazierPedPath, 512, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f));
            ConfigureSingleCanvasTexture(VfxGlowDiscPath, 512);
            SliceSheet(VfxBrazierFlamePath, 256, 64, 512, new[]
            {
                new SliceSpec("brazier_1c_flame_0",   0, 0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("brazier_1c_flame_1",  64, 0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("brazier_1c_flame_2", 128, 0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("brazier_1c_flame_3", 192, 0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
            });
            ConfigureParticleStripTexture(VfxParticlesPath);
        }

        private static void ConfigureSingleCanvasTexturePivot(string assetPath, int maxSize, SpriteAlignment alignment, Vector2 pivot)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            bool dirty = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
            if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (Mathf.Abs(imp.spritePixelsPerUnit - 64f) > 0.001f) { imp.spritePixelsPerUnit = 64f; dirty = true; }
            if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (imp.maxTextureSize < maxSize) { imp.maxTextureSize = maxSize; dirty = true; }

            TextureImporterSettings tis = new TextureImporterSettings();
            imp.ReadTextureSettings(tis);
            if (tis.spriteMeshType != SpriteMeshType.FullRect || tis.spriteAlignment != (int)alignment || (tis.spritePivot - pivot).sqrMagnitude > 0.0001f)
            {
                tis.spriteMeshType = SpriteMeshType.FullRect;
                tis.spriteAlignment = (int)alignment;
                tis.spritePivot = pivot;
                imp.SetTextureSettings(tis);
                dirty = true;
            }
            if (dirty) imp.SaveAndReimport();
        }

        private static void ConfigureSingleCanvasTexture(string assetPath, int maxSize)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                Debug.LogError($"[BuildMap1CEditor] TextureImporter missing for {assetPath}");
                return;
            }

            bool dirty = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
            if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (Mathf.Abs(imp.spritePixelsPerUnit - 64f) > 0.001f) { imp.spritePixelsPerUnit = 64f; dirty = true; }
            if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (imp.maxTextureSize < maxSize) { imp.maxTextureSize = maxSize; dirty = true; }

            TextureImporterSettings tis = new TextureImporterSettings();
            imp.ReadTextureSettings(tis);
            if (tis.spriteMeshType != SpriteMeshType.FullRect || tis.spriteAlignment != (int)SpriteAlignment.Center || (tis.spritePivot - new Vector2(0.5f, 0.5f)).sqrMagnitude > 0.0001f)
            {
                tis.spriteMeshType = SpriteMeshType.FullRect;
                tis.spriteAlignment = (int)SpriteAlignment.Center;
                tis.spritePivot = new Vector2(0.5f, 0.5f);
                imp.SetTextureSettings(tis);
                dirty = true;
            }

            if (dirty) imp.SaveAndReimport();
        }

        private static void ConfigureParticleStripTexture(string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            bool dirty = false;
            if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
            if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (imp.maxTextureSize < 512) { imp.maxTextureSize = 512; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }

        private static void SliceSheet(string assetPath, int texW, int texH, int maxSize, SliceSpec[] specs)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                Debug.LogError($"[BuildMap1CEditor] TextureImporter missing for {assetPath}");
                return;
            }

            bool dirty = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
            if (imp.spriteImportMode != SpriteImportMode.Multiple) { imp.spriteImportMode = SpriteImportMode.Multiple; dirty = true; }
            if (Mathf.Abs(imp.spritePixelsPerUnit - 64f) > 0.001f) { imp.spritePixelsPerUnit = 64f; dirty = true; }
            if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (imp.maxTextureSize < maxSize) { imp.maxTextureSize = maxSize; dirty = true; }

            TextureImporterSettings tis = new TextureImporterSettings();
            imp.ReadTextureSettings(tis);
            if (tis.spriteMeshType != SpriteMeshType.FullRect)
            {
                tis.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(tis);
                dirty = true;
            }

            if (dirty)
            {
                imp.SaveAndReimport();
                imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) return;
            }

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(imp);
            if (dataProvider == null) return;
            dataProvider.InitSpriteEditorDataProvider();

            SpriteRect[] existing = dataProvider.GetSpriteRects();
            Dictionary<string, GUID> existingIds = new Dictionary<string, GUID>(StringComparer.Ordinal);
            if (existing != null)
            {
                for (int i = 0; i < existing.Length; i++)
                {
                    if (!string.IsNullOrEmpty(existing[i].name))
                        existingIds[existing[i].name] = existing[i].spriteID;
                }
            }

            List<SpriteRect> rects = new List<SpriteRect>(specs.Length);
            for (int i = 0; i < specs.Length; i++)
            {
                SliceSpec sp = specs[i];
                float unityY = texH - (sp.TopY + sp.H);
                GUID id = existingIds.TryGetValue(sp.Name, out GUID prev) && !prev.Empty() ? prev : GUID.Generate();
                rects.Add(new SpriteRect
                {
                    name = sp.Name,
                    rect = new Rect(sp.TopX, unityY, sp.W, sp.H),
                    alignment = sp.Alignment,
                    pivot = sp.Pivot,
                    spriteID = id
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            ISpriteNameFileIdDataProvider nameIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameIdProvider != null)
            {
                List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>(rects.Count);
                for (int i = 0; i < rects.Count; i++)
                {
                    pairs.Add(new SpriteNameFileIdPair(rects[i].name, rects[i].spriteID));
                }
                nameIdProvider.SetNameFileIdPairs(pairs);
            }
            dataProvider.Apply();
            imp.SaveAndReimport();
        }

        #endregion

        #region Camera & Lighting

        private static void SetupCameraAndLighting()
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0.5f, -0.5f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.backgroundColor = new Color(0.10f, 0.07f, 0.14f, 1f); // Deep obsidian-plum abyss
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = new Vector3(0f, 1f, 0f);
            camObj.AddComponent<AudioListener>();

            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.renderType = CameraRenderType.Base;
            camData.volumeLayerMask = LayerMask.GetMask("Default");
            CameraFollow2D camFollow = camObj.AddComponent<CameraFollow2D>();
            camFollow.ConfigureBounds(new Vector2(-18.0f, -13.0f), new Vector2(18.0f, 13.0f));

            // Moodier dusty-plum twilight Global Light 2D so colored Point Light 2Ds & emissives pop vividly
            GameObject globalLightObj = new GameObject("Global Light 2D");
            Light2D globalLight = globalLightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.76f, 0.68f, 0.83f, 1f);
            globalLight.intensity = 0.76f;

            // Scene-local URP Global Volume (UniversalRP.asset has m_SupportsHDR = 1 -> selective Bloom on HDR emissives!)
            SetupSceneLocalPostProcessVolume();
        }

        private static void SetupSceneLocalPostProcessVolume()
        {
            EnsureFolderPath(UpgradedMatFolder);
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath) != null)
            {
                AssetDatabase.DeleteAsset(VolumeProfilePath);
            }

            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Profile_Map1C_Corrupted";
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            // Selective HDR Bloom: tamed so flame cores & crystal halos keep crisp pixel shading without white clipping
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.08f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.38f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.50f;
            bloom.clamp.overrideState = true; bloom.clamp.value = 5.0f;
            bloom.highQualityFiltering.overrideState = true; bloom.highQualityFiltering.value = true;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            // Subtle deep plum-obsidian Vignette framing corrupted perimeter
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.color.overrideState = true; vignette.color.value = new Color(0.10f, 0.05f, 0.14f, 1f);
            vignette.intensity.overrideState = true; vignette.intensity.value = 0.30f;
            vignette.smoothness.overrideState = true; vignette.smoothness.value = 0.45f;
            AssetDatabase.AddObjectToAsset(vignette, profile);

            // Crisp slight contrast lift keeping warm-taupe plaza sharp and legible
            ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true; colorAdj.postExposure.value = 0.06f;
            colorAdj.contrast.overrideState = true; colorAdj.contrast.value = 10f;
            colorAdj.saturation.overrideState = true; colorAdj.saturation.value = 5f;
            AssetDatabase.AddObjectToAsset(colorAdj, profile);

            // Cool-plum shadows vs gently neutral-warm highlights so flagstones & Aren pop
            SplitToning split = profile.Add<SplitToning>(true);
            split.active = true;
            split.shadows.overrideState = true; split.shadows.value = new Color(0.46f, 0.40f, 0.56f, 1f);
            split.highlights.overrideState = true; split.highlights.value = new Color(0.55f, 0.53f, 0.49f, 1f);
            split.balance.overrideState = true; split.balance.value = -8f;
            AssetDatabase.AddObjectToAsset(split, profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            GameObject volObj = new GameObject("Map1C_PostProcess_Volume");
            volObj.layer = 0; // Default layer matched by camera volumeLayerMask
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        #endregion

        #region 01_Grid_And_Tilemaps

        private static void BuildTerrainCliffAndPlaza(Transform parent)
        {
            // Seamless blighted plum-charcoal soil canvas (36x26 exact world bounds -18..18, -13..13)
            Sprite groundSp = AssetDatabase.LoadAssetAtPath<Sprite>(GroundCanvasPath);
            if (groundSp != null)
            {
                GameObject groundObj = new GameObject("Map1C_Ground_Canvas");
                groundObj.transform.SetParent(parent, false);
                groundObj.transform.position = Vector3.zero;
                SpriteRenderer sr = groundObj.AddComponent<SpriteRenderer>();
                sr.sprite = groundSp;
                sr.sortingLayerName = "Ground";
                sr.sortingOrder = 0;
            }
            else
            {
                Debug.LogError($"[BuildMap1CEditor] Ground canvas missing: {GroundCanvasPath}");
            }

            // Sculpted burgundy-plum northern cliff strip (36x5 exact world Y=5.0..10.0)
            Sprite cliffSp = AssetDatabase.LoadAssetAtPath<Sprite>(CliffStripPath);
            if (cliffSp != null)
            {
                GameObject cliffObj = new GameObject("Map1C_NorthCliff_Strip");
                cliffObj.transform.SetParent(parent, false);
                cliffObj.transform.position = new Vector3(0f, 7.5f, 0f);
                SpriteRenderer sr = cliffObj.AddComponent<SpriteRenderer>();
                sr.sprite = cliffSp;
                sr.sortingLayerName = "GroundDetail";
                sr.sortingOrder = 1;
            }
            else
            {
                Debug.LogError($"[BuildMap1CEditor] Cliff strip missing: {CliffStripPath}");
            }

            // Deterministic solid cliff-face colliders matching the sculpted promontories (gate bay X=-1.8..2.8 open)
            Transform cliffCols = CreateGroup(parent, "NorthCliff_Colliders");
            CreateSolidBoundary(cliffCols, "Cliff_FarWest",  new Vector3(-15.8f, 7.1f, 0f), new Vector2(4.6f, 2.2f));
            CreateSolidBoundary(cliffCols, "Cliff_MidWest",  new Vector3( -6.8f, 7.1f, 0f), new Vector2(7.4f, 2.2f));
            CreateSolidBoundary(cliffCols, "Cliff_MidEast",  new Vector3(  7.8f, 7.1f, 0f), new Vector2(7.4f, 2.2f));
            CreateSolidBoundary(cliffCols, "Cliff_FarEast",  new Vector3( 15.8f, 7.1f, 0f), new Vector2(4.6f, 2.2f));
            CreateSolidBoundary(cliffCols, "Cliff_GapWest",  new Vector3(-11.8f, 8.0f, 0f), new Vector2(3.8f, 1.8f));
            CreateSolidBoundary(cliffCols, "Cliff_GapEast",  new Vector3( 12.2f, 8.0f, 0f), new Vector2(3.8f, 1.8f));
            CreateSolidBoundary(cliffCols, "Cliff_GateBackL",new Vector3( -2.4f, 8.6f, 0f), new Vector2(2.0f, 1.8f));
            CreateSolidBoundary(cliffCols, "Cliff_GateBackR",new Vector3(  3.4f, 8.6f, 0f), new Vector2(2.0f, 1.8f));

            // Calmed warm-taupe chamfered courtyard plaza with beveled slate curbs & N/S threshold steps
            Sprite plazaSp = AssetDatabase.LoadAssetAtPath<Sprite>(CourtyardPlazaPath);
            if (plazaSp != null)
            {
                GameObject plazaObj = new GameObject("Map1C_Courtyard_Plaza");
                plazaObj.transform.SetParent(parent, false);
                plazaObj.transform.position = TeleportDaisCenterPos; // center (0.5, -0.5)
                SpriteRenderer sr = plazaObj.AddComponent<SpriteRenderer>();
                sr.sprite = plazaSp;
                sr.sortingLayerName = "GroundDetail";
                sr.sortingOrder = 2;
            }
            else
            {
                Debug.LogError($"[BuildMap1CEditor] Courtyard plaza missing: {CourtyardPlazaPath}");
            }
        }

        #endregion

        #region 02_Buildings_And_Structures

        private static void BuildGatesCourtyardAndShrine(Transform parent)
        {
            // 1. North monumental Temple Gate (sealed + inactive purified-open sibling) & South ruined arch
            Transform gates = CreateGroup(parent, "Temple_Gates");

            PlaceSprite(gates, "Gate_Chapter2_Sealed", "gate_1c_temple_north_sealed",
                NorthGatePos, "Y_Sorted", 0, true, new Vector2(3.8f, 1.5f), new Vector2(0f, 0.85f));

            GameObject purifiedGate = PlaceSprite(gates, "Gate_Chapter2_PurifiedOpen", "gate_1c_temple_north_open",
                NorthGatePos, "Y_Sorted", 0, false);
            if (purifiedGate != null)
            {
                CreateSolidBoundary(purifiedGate.transform, "PurifiedGate_Pillar_L", new Vector3(-1.35f, 0.85f, 0f), new Vector2(1.1f, 1.5f));
                CreateSolidBoundary(purifiedGate.transform, "PurifiedGate_Pillar_R", new Vector3( 1.35f, 0.85f, 0f), new Vector2(1.1f, 1.5f));
                purifiedGate.SetActive(false);
            }

            // Ominous Northern Temple Gate seal, rune leak & spilling corrupted fog ribbon
            Sprite gateSealSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxGateSealPath);
            Material gateSealMat = GetOrCreateMap1CMaterial("Mat_GateSeal_Map1C", "ThungLungVanMoc/2D/Map1C_FissurePulse");
            if (gateSealMat != null)
            {
                gateSealMat.SetColor("_TintColor", new Color(0.86f, 0.34f, 1.0f, 1f));
                gateSealMat.SetFloat("_BaseIntensity", 0.95f);
                gateSealMat.SetFloat("_PulseAmp", 0.36f);
                gateSealMat.SetFloat("_PulsePeriod", 4.4f);
                EditorUtility.SetDirty(gateSealMat);
            }
            if (gateSealSp != null && gateSealMat != null)
            {
                GameObject sealObj = new GameObject("NorthGate_FissureSeal_FX");
                sealObj.transform.SetParent(gates, false);
                sealObj.transform.position = NorthGatePos + new Vector3(0f, 0.12f, 0f);
                SpriteRenderer sr = sealObj.AddComponent<SpriteRenderer>();
                sr.sprite = gateSealSp;
                sr.sharedMaterial = gateSealMat;
                sr.sortingLayerName = "Y_Sorted";
                sr.sortingOrder = 2;
            }
            Sprite pillarSpForGate = AssetDatabase.LoadAssetAtPath<Sprite>(VfxPillarBeamPath);
            Material gateFogMat = GetOrCreateMap1CMaterial("Mat_GateFogRibbon_Map1C", "ThungLungVanMoc/2D/Map1C_EnergyPillar");
            if (gateFogMat != null && pillarSpForGate != null)
            {
                gateFogMat.SetColor("_TintColor", new Color(0.68f, 0.24f, 0.92f, 1f));
                gateFogMat.SetFloat("_Intensity", 0.34f);
                gateFogMat.SetFloat("_ScrollSpeed", 0.18f);
                gateFogMat.SetFloat("_PulsePeriod", 4.8f);
                EditorUtility.SetDirty(gateFogMat);
                GameObject fogRibbon = new GameObject("NorthGate_SpillingFog_FX");
                fogRibbon.transform.SetParent(gates, false);
                fogRibbon.transform.position = NorthGatePos + new Vector3(0f, 0.28f, 0f);
                fogRibbon.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                fogRibbon.transform.localScale = new Vector3(2.25f, 0.72f, 1f);
                SpriteRenderer fsr = fogRibbon.AddComponent<SpriteRenderer>();
                fsr.sprite = pillarSpForGate;
                fsr.sharedMaterial = gateFogMat;
                fsr.sortingLayerName = "GroundDetail";
                fsr.sortingOrder = 4;
            }

            // Ominous pulsing magenta-violet seal glow on the North Temple Gate
            CreatePointLight(gates, "NorthGate_SealLight2D", NorthGatePos + new Vector3(0f, 1.35f, 0f),
                new Color(0.82f, 0.32f, 1.0f, 1f), 0.72f, 0.35f, 3.8f, 0.68f, true, 0.08f, 0.12f, 0.52f);

            // South ruined arch (open central walkway)
            PlaceSprite(gates, "Gate_South_RuinedEntry", "gate_1c_south_arch",
                SouthGatePos, "Y_Sorted", 0, false);
            CreateSolidBoundary(gates, "SouthGate_Wall_L", new Vector3(-0.95f, -8.7f, 0f), new Vector2(1.35f, 0.9f));
            CreateSolidBoundary(gates, "SouthGate_Wall_R", new Vector3( 1.95f, -8.7f, 0f), new Vector2(1.35f, 0.9f));

            // 2. Courtyard parapet colliders (exact N/S doorway openings X = -0.30..+1.30)
            Transform wallCols = CreateGroup(parent, "Courtyard_Parapet_Colliders");
            CreateSolidBoundary(wallCols, "Wall_North_L", new Vector3(-3.0f,  3.85f, 0f), new Vector2(5.4f, 0.35f));
            CreateSolidBoundary(wallCols, "Wall_North_R", new Vector3( 4.0f,  3.85f, 0f), new Vector2(5.4f, 0.35f));
            CreateSolidBoundary(wallCols, "Wall_South_L", new Vector3(-3.0f, -4.85f, 0f), new Vector2(5.4f, 0.35f));
            CreateSolidBoundary(wallCols, "Wall_South_R", new Vector3( 4.0f, -4.85f, 0f), new Vector2(5.4f, 0.35f));
            CreateSolidBoundary(wallCols, "Wall_West",    new Vector3(-5.85f, -0.5f, 0f), new Vector2(0.35f, 7.6f));
            CreateSolidBoundary(wallCols, "Wall_East",    new Vector3( 6.85f, -0.5f, 0f), new Vector2(0.35f, 7.6f));

            // 3. Central Walk-On Teleport Pedestal (NO solid collider! Aren renders cleanly above it!)
            Transform daisGroup = CreateGroup(parent, "Central_Teleport_Dais");
            GameObject daisVoid = PlaceSprite(daisGroup, "Teleport_Dais_Void", "dais_1c_teleport_void",
                TeleportDaisCenterPos, "Props_Low", 4, false);
            if (daisVoid != null) _teleportDaisRendererRef = daisVoid.GetComponent<SpriteRenderer>();

            GameObject daisPurified = PlaceSprite(daisGroup, "Teleport_Dais_Purified", "dais_1c_teleport_purified",
                TeleportDaisCenterPos, "Props_Low", 4, false);
            if (daisPurified != null) daisPurified.SetActive(false);

            // Existing concentric animated rune overlay + VFX_TeleportPortal prefab (read-only reuse!)
            PlaceOverlay(daisGroup, "Portal_Rune_GlowOverlay", "portal_rune_glow_overlay",
                TeleportDaisCenterPos, "Props_Low", 5, new Color(1f, 1f, 1f, 0.72f), Vector3.one);

            GameObject portalVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.TeleportPortalVfxPrefabPath);
            if (portalVfxPrefab != null)
            {
                GameObject vfxInst = PrefabUtility.InstantiatePrefab(portalVfxPrefab, daisGroup) as GameObject;
                if (vfxInst != null)
                {
                    vfxInst.name = "VFX_TeleportPortal";
                    vfxInst.transform.position = TeleportDaisCenterPos;
                    _teleportVfxAnimatorRef = vfxInst.GetComponent<Animator>();
                    SpriteRenderer vfxSr = vfxInst.GetComponent<SpriteRenderer>();
                    if (vfxSr != null)
                    {
                        // Keep portal vortex subtle & strictly behind Aren's Y_Sorted silhouette
                        vfxSr.sortingLayerName = "Props_Low";
                        vfxSr.sortingOrder = 5;
                        vfxSr.color = new Color(1f, 1f, 1f, 0.52f);
                    }
                }
            }

            // Controlled solely by TeleportPedestalInteractable (NO Light2DFlicker fighting hover boost!)
            _teleportPointLightRef = CreatePointLight(daisGroup, "TeleportDais_PointLight2D", TeleportDaisCenterPos,
                new Color(0.82f, 0.36f, 1.0f, 1f), 0.68f, 0.60f, 4.2f, 0.68f, false, 0f, 0f, 0f);

            // Soft additive violet glow halo strictly BELOW Aren (Props_Low Order 5)
            Sprite glowDiscSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxGlowDiscPath);
            Material daisHaloMat = GetOrCreateMap1CMaterial("Mat_DaisGlowHalo_Map1C", "ThungLungVanMoc/2D/WarmGlowHalo");
            if (daisHaloMat != null && glowDiscSp != null)
            {
                daisHaloMat.SetColor("_GlowColor", new Color(0.76f, 0.28f, 1.0f, 1f));
                daisHaloMat.SetFloat("_Intensity", 0.34f);
                daisHaloMat.SetFloat("_FlickerSpeed", 0.85f);
                daisHaloMat.SetFloat("_FlickerAmount", 0.06f);
                daisHaloMat.SetFloat("_FalloffPower", 2.35f);
                EditorUtility.SetDirty(daisHaloMat);
                GameObject haloObj = new GameObject("TeleportDais_GlowHalo");
                haloObj.transform.SetParent(daisGroup, false);
                haloObj.transform.position = TeleportDaisCenterPos;
                haloObj.transform.localScale = new Vector3(4.5f, 3.7f, 1f);
                SpriteRenderer hSr = haloObj.AddComponent<SpriteRenderer>();
                hSr.sprite = glowDiscSp;
                hSr.sharedMaterial = daisHaloMat;
                hSr.color = Color.white;
                hSr.sortingLayerName = "Props_Low";
                hSr.sortingOrder = 5;
            }

            // Layer 1 HERO VFX: Rotating Pixel Magic Circle + Expanding Shockwave Ring + Translucent Energy Pillar
            // ALL stay strictly on Props_Low (below Y_Sorted Player_Aren) so Aren's silhouette stays razor-crisp!
            Sprite magicSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxMagicCirclePath);
            Material magicMat = GetOrCreateMap1CMaterial("Mat_MagicCircle_Map1C", "ThungLungVanMoc/2D/Map1C_RotatingMagicCircle");
            if (magicMat != null && magicSp != null)
            {
                magicMat.SetColor("_TintColor", new Color(0.84f, 0.40f, 1.0f, 1f));
                magicMat.SetFloat("_GlowIntensity", 1.05f);
                magicMat.SetFloat("_RotSpeed", 0.24f);
                magicMat.SetFloat("_PulsePeriod", 4.2f);
                magicMat.SetFloat("_PulseAmp", 0.12f);
                magicMat.SetFloat("_OccupiedBoost", 0f);
                EditorUtility.SetDirty(magicMat);
                GameObject mcObj = new GameObject("TeleportDais_MagicCircle");
                mcObj.transform.SetParent(daisGroup, false);
                mcObj.transform.position = TeleportDaisCenterPos + new Vector3(0f, 0.08f, 0f);
                mcObj.transform.localScale = new Vector3(0.68f, 0.56f, 1f);
                _magicCircleRendererRef = mcObj.AddComponent<SpriteRenderer>();
                _magicCircleRendererRef.sprite = magicSp;
                _magicCircleRendererRef.sharedMaterial = magicMat;
                _magicCircleRendererRef.sortingLayerName = "Props_Low";
                _magicCircleRendererRef.sortingOrder = 6;
            }

            Sprite ringSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxShockwavePath);
            Material ringMat = GetOrCreateMap1CMaterial("Mat_ShockwaveRing_Map1C", "ThungLungVanMoc/2D/Map1C_ShockwaveRing");
            if (ringMat != null && ringSp != null)
            {
                ringMat.SetColor("_TintColor", new Color(0.82f, 0.36f, 1.0f, 1f));
                ringMat.SetFloat("_GlowIntensity", 0.96f);
                ringMat.SetFloat("_Period", 3.2f);
                ringMat.SetFloat("_MinScale", 0.40f);
                ringMat.SetFloat("_MaxScale", 1.0f);
                ringMat.SetFloat("_OccupiedBoost", 0f);
                EditorUtility.SetDirty(ringMat);
                GameObject swObj = new GameObject("TeleportDais_ShockwaveRing");
                swObj.transform.SetParent(daisGroup, false);
                swObj.transform.position = TeleportDaisCenterPos + new Vector3(0f, 0.02f, 0f);
                swObj.transform.localScale = new Vector3(1.16f, 0.94f, 1f);
                _shockwaveRendererRef = swObj.AddComponent<SpriteRenderer>();
                _shockwaveRendererRef.sprite = ringSp;
                _shockwaveRendererRef.sharedMaterial = ringMat;
                _shockwaveRendererRef.sortingLayerName = "Props_Low";
                _shockwaveRendererRef.sortingOrder = 5;
            }

            Sprite beamSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxPillarBeamPath);
            Material beamMat = GetOrCreateMap1CMaterial("Mat_EnergyPillar_Map1C", "ThungLungVanMoc/2D/Map1C_EnergyPillar");
            if (beamMat != null && beamSp != null)
            {
                beamMat.SetColor("_TintColor", new Color(0.76f, 0.30f, 1.0f, 1f));
                beamMat.SetFloat("_Intensity", 0.24f);
                beamMat.SetFloat("_ScrollSpeed", 0.26f);
                beamMat.SetFloat("_PulsePeriod", 4.4f);
                beamMat.SetFloat("_OccupiedBoost", 0f);
                EditorUtility.SetDirty(beamMat);
                GameObject bmObj = new GameObject("TeleportDais_EnergyPillar");
                bmObj.transform.SetParent(daisGroup, false);
                bmObj.transform.position = TeleportDaisCenterPos + new Vector3(0f, -0.18f, 0f);
                bmObj.transform.localScale = new Vector3(1.38f, 1.15f, 1f);
                _pillarBeamRendererRef = bmObj.AddComponent<SpriteRenderer>();
                _pillarBeamRendererRef.sprite = beamSp;
                _pillarBeamRendererRef.sharedMaterial = beamMat;
                _pillarBeamRendererRef.sortingLayerName = "Props_Low";
                _pillarBeamRendererRef.sortingOrder = 7;
            }

            // 4. Four custom carved 64px courtyard void-brazier pedestals with animated cool-amber/violet soul flames
            Transform braziers = CreateGroup(parent, "Courtyard_Braziers");
            Sprite brazierPedSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxBrazierPedPath);
            Sprite[] flameFrames = new Sprite[4];
            for (int f = 0; f < 4; f++)
            {
                _sprites.TryGetValue($"brazier_1c_flame_{f}", out flameFrames[f]);
            }
            Material brazierHaloMat = GetOrCreateMap1CMaterial("Mat_BrazierGlowHalo_Map1C", "ThungLungVanMoc/2D/WarmGlowHalo");
            if (brazierHaloMat != null)
            {
                brazierHaloMat.SetColor("_GlowColor", new Color(0.84f, 0.64f, 0.90f, 1f));
                brazierHaloMat.SetFloat("_Intensity", 0.22f);
                brazierHaloMat.SetFloat("_FlickerSpeed", 1.1f);
                brazierHaloMat.SetFloat("_FlickerAmount", 0.06f);
                brazierHaloMat.SetFloat("_FalloffPower", 2.4f);
                EditorUtility.SetDirty(brazierHaloMat);
            }
            string[] brazierNames = { "TempleBrazier_NW", "TempleBrazier_NE", "TempleBrazier_SW", "TempleBrazier_SE" };
            Color brazierSoulLight = new Color(0.92f, 0.76f, 0.96f, 1f); // cool-amber / pale violet-silver contrast
            for (int i = 0; i < BrazierPositions.Length; i++)
            {
                GameObject bObj = new GameObject(brazierNames[i]);
                bObj.transform.SetParent(braziers, false);
                bObj.transform.position = BrazierPositions[i];

                SpriteRenderer bSr = bObj.AddComponent<SpriteRenderer>();
                bSr.sprite = brazierPedSp;
                bSr.sortingLayerName = "Y_Sorted";
                bSr.sortingOrder = 0;
                bSr.spriteSortPoint = SpriteSortPoint.Pivot;

                BoxCollider2D bCol = bObj.AddComponent<BoxCollider2D>();
                bCol.size = new Vector2(0.55f, 0.32f);
                bCol.offset = new Vector2(0f, 0.16f);

                GameObject flObj = new GameObject("SoulFlame");
                flObj.transform.SetParent(bObj.transform, false);
                flObj.transform.localPosition = new Vector3(0f, 0.50f, 0f);
                SpriteRenderer flSr = flObj.AddComponent<SpriteRenderer>();
                flSr.sortingLayerName = "Y_Sorted";
                flSr.sortingOrder = 1;
                flSr.spriteSortPoint = SpriteSortPoint.Pivot;
                flObj.AddComponent<Map1CFlameAnimator>().Configure(flSr, flameFrames, 6.2f, i * 1.13f);

                if (glowDiscSp != null && brazierHaloMat != null)
                {
                    SpawnGlowHalo(bObj.transform, "Brazier_GlowHalo", glowDiscSp, brazierHaloMat, BrazierPositions[i] + new Vector3(0f, 0.62f, 0f), new Vector2(2.2f, 2.2f), 4);
                }

                CreatePointLight(bObj.transform, "Brazier_PointLight2D", new Vector3(0f, 0.62f, 0f),
                    brazierSoulLight, 0.48f, 0.24f, 3.2f, 0.72f, true, 0.04f, 0.06f, 0.62f);
            }

            // 5. Four carved rune obelisks framing the courtyard interior
            Transform pillars = CreateGroup(parent, "Courtyard_Rune_Pillars");
            PlaceSprite(pillars, "Pillar_Temple_NW", "obelisk_1c_rune_a", new Vector3(-4.95f,  1.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.72f, 0.50f), new Vector2(0f, 0.28f));
            PlaceSprite(pillars, "Pillar_Temple_NE", "obelisk_1c_rune_b", new Vector3( 5.95f,  1.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.72f, 0.50f), new Vector2(0f, 0.28f));
            PlaceSprite(pillars, "Pillar_Temple_SW", "obelisk_1c_rune_b", new Vector3(-4.95f, -3.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.72f, 0.50f), new Vector2(0f, 0.28f));
            PlaceSprite(pillars, "Pillar_Temple_SE", "obelisk_1c_rune_a", new Vector3( 5.95f, -3.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.72f, 0.50f), new Vector2(0f, 0.28f));

            // 6. Guardian Statue (3 states + inactive Boss_Guardian prefab)
            Transform guardianGroup = CreateGroup(parent, "Guardian_Statue_And_Boss");
            _dormantStatueRef = PlaceSprite(guardianGroup, "Statue_Guardian_Dormant", "statue_1c_guardian_dormant",
                GuardianStatueFootPos, "Y_Sorted", 0, true, new Vector2(1.45f, 0.90f), new Vector2(0f, 0.48f));

            _awakeningStatueRef = PlaceSprite(guardianGroup, "Statue_Guardian_Awakening", "statue_1c_guardian_awakening",
                GuardianStatueFootPos, "Y_Sorted", 0, true, new Vector2(1.45f, 0.90f), new Vector2(0f, 0.48f));
            if (_awakeningStatueRef != null) _awakeningStatueRef.SetActive(false);

            _emptyPedestalRef = PlaceSprite(guardianGroup, "Statue_Pedestal_Empty", "statue_1c_pedestal_empty",
                GuardianStatueFootPos, "Y_Sorted", 0, true, new Vector2(1.45f, 0.75f), new Vector2(0f, 0.40f));
            if (_emptyPedestalRef != null) _emptyPedestalRef.SetActive(false);

            GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.BossGuardianPrefabPath);
            if (bossPrefab != null)
            {
                GameObject bossInst = PrefabUtility.InstantiatePrefab(bossPrefab, guardianGroup) as GameObject;
                if (bossInst != null)
                {
                    bossInst.name = "Boss_Guardian";
                    bossInst.transform.position = GuardianStatueFootPos;
                    bossInst.SetActive(false);
                    _bossGuardianInstanceRef = bossInst;
                }
            }
        }

        #endregion

        #region 03_Nature_And_Forest

        private static void BuildCorruptedForestAndPonds(Transform parent)
        {
            // 1. Twin Abyssal-Teal Sunken Pools (organic silhouettes + cyan-teal concentric ripple VFX & cool contrast light!)
            Transform ponds = CreateGroup(parent, "Dark_Blight_Ponds");
            PlaceSprite(ponds, "DarkPond_West", "pool_1c_west_3x3", WestPoolPos, "Water", 2, true, new Vector2(2.75f, 2.25f), Vector2.zero);
            PlaceSprite(ponds, "DarkPond_East", "pool_1c_east_3x3", EastPoolPos, "Water", 2, true, new Vector2(2.75f, 2.25f), Vector2.zero);

            Sprite poolRippleSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxPoolRipplePath);
            Material poolRippleMat = GetOrCreateMap1CMaterial("Mat_PoolRippleVfx_Map1C", "ThungLungVanMoc/2D/Map1C_FissurePulse");
            if (poolRippleMat != null)
            {
                poolRippleMat.SetColor("_TintColor", new Color(0.32f, 0.92f, 0.95f, 1f));
                poolRippleMat.SetFloat("_BaseIntensity", 0.52f);
                poolRippleMat.SetFloat("_PulseAmp", 0.24f);
                poolRippleMat.SetFloat("_PulsePeriod", 4.6f);
                EditorUtility.SetDirty(poolRippleMat);
            }
            if (poolRippleSp != null && poolRippleMat != null)
            {
                GameObject wRip = new GameObject("DarkPond_West_Ripples");
                wRip.transform.SetParent(ponds, false);
                wRip.transform.position = WestPoolPos;
                wRip.transform.localScale = new Vector3(0.76f, 0.86f, 1f);
                SpriteRenderer wr = wRip.AddComponent<SpriteRenderer>();
                wr.sprite = poolRippleSp; wr.sharedMaterial = poolRippleMat; wr.sortingLayerName = "Water"; wr.sortingOrder = 3;

                GameObject eRip = new GameObject("DarkPond_East_Ripples");
                eRip.transform.SetParent(ponds, false);
                eRip.transform.position = EastPoolPos;
                eRip.transform.localScale = new Vector3(0.92f, 0.72f, 1f);
                SpriteRenderer er = eRip.AddComponent<SpriteRenderer>();
                er.sprite = poolRippleSp; er.sharedMaterial = poolRippleMat; er.sortingLayerName = "Water"; er.sortingOrder = 3;
            }
            Color poolCyan = new Color(0.30f, 0.90f, 0.92f, 1f);
            CreatePointLight(ponds, "PoolLight_West", WestPoolPos, poolCyan, 0.48f, 0.4f, 3.8f, 0.70f, true, 0.04f, 0.06f, 0.48f);
            CreatePointLight(ponds, "PoolLight_East", EastPoolPos, poolCyan, 0.48f, 0.4f, 3.8f, 0.70f, true, 0.04f, 0.06f, 0.44f);

            // 2. Hero Magenta-Violet Crystals + existing read-only Thorn Bramble fences hugging courtyard corners
            Transform crystalsAndThorns = CreateGroup(parent, "Courtyard_Crystals_And_Thorns");
            Color crystalGlow = new Color(0.84f, 0.30f, 1.0f, 1f);

            // 5 Hero crystals matching map1C.png
            PlaceSprite(crystalsAndThorns, "Crystal_NW_Top",        "crystal_1c_large", new Vector3(-2.35f,  4.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.1f, 0.55f), new Vector2(0f, 0.30f));
            PlaceSprite(crystalsAndThorns, "Crystal_NW_CornerLarge","crystal_1c_large", new Vector3(-6.05f,  3.35f, 0f), "Y_Sorted", 0, true, new Vector2(1.0f, 0.55f), new Vector2(0f, 0.30f));
            PlaceSprite(crystalsAndThorns, "Crystal_NW_CornerMed",  "crystal_1c_med",   new Vector3(-6.45f,  2.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.7f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Crystal_NE_CornerLarge","crystal_1c_large", new Vector3( 7.05f,  3.35f, 0f), "Y_Sorted", 0, true, new Vector2(1.0f, 0.55f), new Vector2(0f, 0.30f));
            PlaceSprite(crystalsAndThorns, "Crystal_NE_CornerMed",  "crystal_1c_med",   new Vector3( 7.45f,  2.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.7f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Crystal_SW_CornerLarge","crystal_1c_large", new Vector3(-6.10f, -4.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.0f, 0.55f), new Vector2(0f, 0.30f));
            PlaceSprite(crystalsAndThorns, "Crystal_SW_CornerMed",  "crystal_1c_med",   new Vector3(-6.55f, -4.10f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Crystal_SE_CornerLarge","crystal_1c_large", new Vector3( 7.10f, -4.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.0f, 0.55f), new Vector2(0f, 0.30f));
            PlaceSprite(crystalsAndThorns, "Crystal_SE_CornerMed",  "crystal_1c_med",   new Vector3( 7.55f, -4.10f, 0f), "Y_Sorted", 0, false);

            // Soft additive crystal glow halos + slow-breathing magenta Point Light 2Ds on all 5 clusters
            Sprite cryHaloSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxGlowDiscPath);
            Material cryHaloMat = GetOrCreateMap1CMaterial("Mat_CrystalHalo_Map1C", "ThungLungVanMoc/2D/WarmGlowHalo");
            if (cryHaloMat != null)
            {
                cryHaloMat.SetColor("_GlowColor", new Color(0.76f, 0.28f, 0.96f, 1f));
                cryHaloMat.SetFloat("_Intensity", 0.24f);
                cryHaloMat.SetFloat("_FlickerSpeed", 0.78f);
                cryHaloMat.SetFloat("_FlickerAmount", 0.06f);
                cryHaloMat.SetFloat("_FalloffPower", 2.4f);
                EditorUtility.SetDirty(cryHaloMat);
            }
            for (int c = 0; c < CrystalPositions.Length; c++)
            {
                Vector3 lp = CrystalPositions[c] + new Vector3(0f, 0.55f, 0f);
                CreatePointLight(crystalsAndThorns, $"CrystalLight_{c}", lp, crystalGlow, 0.34f, 0.20f, 2.5f, 0.74f, true, 0.04f, 0.06f, 0.48f + c * 0.03f);
                if (cryHaloSp != null && cryHaloMat != null)
                {
                    SpawnGlowHalo(crystalsAndThorns, $"CrystalHalo_{c}", cryHaloSp, cryHaloMat, lp, new Vector2(2.6f, 2.4f), 4);
                }
            }

            // Existing thorn brambles framing the courtyard perimeter cleanly (N & S doors open)
            PlaceSprite(crystalsAndThorns, "Thorn_NW_CornerArch", "thorn_bramble_arch", new Vector3(-5.45f,  3.75f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Thorn_NE_CornerArch", "thorn_bramble_arch", new Vector3( 6.45f,  3.75f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Thorn_SW_CornerH",    "thorn_bramble_H",    new Vector3(-5.35f, -5.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Thorn_SE_CornerH",    "thorn_bramble_H",    new Vector3( 6.35f, -5.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Thorn_North_L",       "thorn_bramble_arch", new Vector3(-3.85f,  3.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.85f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_North_L2",      "thorn_bramble_H",    new Vector3(-1.95f,  3.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.85f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_North_R2",      "thorn_bramble_H",    new Vector3( 2.95f,  3.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.85f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_North_R",       "thorn_bramble_arch", new Vector3( 4.85f,  3.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.85f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_West_Top",      "thorn_bramble_V",    new Vector3(-6.70f,  0.50f, 0f), "Y_Sorted", 0, true, new Vector2(0.50f, 1.95f), new Vector2(0f, 0.95f));
            PlaceSprite(crystalsAndThorns, "Thorn_West_Mid",      "thorn_bramble_V",    new Vector3(-6.70f, -1.50f, 0f), "Y_Sorted", 0, true, new Vector2(0.50f, 1.95f), new Vector2(0f, 0.95f));
            PlaceSprite(crystalsAndThorns, "Thorn_West_Bot",      "thorn_bramble_V",    new Vector3(-6.70f, -3.50f, 0f), "Y_Sorted", 0, true, new Vector2(0.50f, 1.95f), new Vector2(0f, 0.95f));
            PlaceSprite(crystalsAndThorns, "Thorn_East_Top",      "thorn_bramble_V",    new Vector3( 7.70f,  0.50f, 0f), "Y_Sorted", 0, true, new Vector2(0.50f, 1.95f), new Vector2(0f, 0.95f));
            PlaceSprite(crystalsAndThorns, "Thorn_East_Mid",      "thorn_bramble_V",    new Vector3( 7.70f, -1.50f, 0f), "Y_Sorted", 0, true, new Vector2(0.50f, 1.95f), new Vector2(0f, 0.95f));
            PlaceSprite(crystalsAndThorns, "Thorn_East_Bot",      "thorn_bramble_V",    new Vector3( 7.70f, -3.50f, 0f), "Y_Sorted", 0, true, new Vector2(0.50f, 1.95f), new Vector2(0f, 0.95f));
            PlaceSprite(crystalsAndThorns, "Thorn_South_L1",      "thorn_bramble_H",    new Vector3(-4.15f, -5.50f, 0f), "Y_Sorted", 0, true, new Vector2(1.85f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_South_L2",      "thorn_bramble_H",    new Vector3(-2.15f, -5.50f, 0f), "Y_Sorted", 0, true, new Vector2(1.85f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_South_R1",      "thorn_bramble_H",    new Vector3( 3.15f, -5.50f, 0f), "Y_Sorted", 0, true, new Vector2(1.85f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_South_R2",      "thorn_bramble_H",    new Vector3( 5.15f, -5.50f, 0f), "Y_Sorted", 0, true, new Vector2(1.85f, 0.45f), new Vector2(0f, 0.25f));

            // 3. Void Roots nestled in the organic scorched earth hollows + pulsing glowing corruption fissure veins!
            Transform voidRoots = CreateGroup(parent, "Void_Roots");
            Sprite fissureSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxHollowFissurePath);
            Material fissureMat = GetOrCreateMap1CMaterial("Mat_HollowFissure_Map1C", "ThungLungVanMoc/2D/Map1C_FissurePulse");
            if (fissureMat != null)
            {
                fissureMat.SetColor("_TintColor", new Color(0.72f, 0.28f, 0.92f, 1f));
                fissureMat.SetFloat("_BaseIntensity", 0.36f);
                fissureMat.SetFloat("_PulseAmp", 0.20f);
                fissureMat.SetFloat("_PulsePeriod", 4.8f);
                EditorUtility.SetDirty(fissureMat);
            }
            string[] hNames = { "NW", "NE", "SW", "SE" };
            Color hollowGlow = new Color(0.76f, 0.28f, 1.0f, 1f);
            Sprite craterShadeSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxGlowDiscPath);
            for (int h = 0; h < HollowPositions.Length; h++)
            {
                if (craterShadeSp != null)
                {
                    // Dark alpha-blended recessed crater lip genuinely darkens dirt underneath additive fissures
                    GameObject crObj = new GameObject($"HollowCraterShadow_{hNames[h]}");
                    crObj.transform.SetParent(voidRoots, false);
                    crObj.transform.position = HollowPositions[h];
                    crObj.transform.localScale = new Vector3(4.6f, 3.3f, 1f);
                    SpriteRenderer csr = crObj.AddComponent<SpriteRenderer>();
                    csr.sprite = craterShadeSp;
                    csr.color = new Color(0.08f, 0.04f, 0.12f, 0.56f);
                    csr.sortingLayerName = "GroundDetail";
                    csr.sortingOrder = 2;
                }
                PlaceSprite(voidRoots, $"VoidRoots_{hNames[h]}", "roots_1c_void_128", HollowPositions[h], "GroundDetail", 3, false);
                if (fissureSp != null && fissureMat != null)
                {
                    GameObject fObj = new GameObject($"HollowFissures_{hNames[h]}");
                    fObj.transform.SetParent(voidRoots, false);
                    fObj.transform.position = HollowPositions[h];
                    fObj.transform.localScale = new Vector3(1.18f, 1.08f, 1f);
                    SpriteRenderer fsr = fObj.AddComponent<SpriteRenderer>();
                    fsr.sprite = fissureSp; fsr.sharedMaterial = fissureMat; fsr.sortingLayerName = "GroundDetail"; fsr.sortingOrder = 4;
                }
                CreatePointLight(voidRoots, $"HollowLight_{hNames[h]}", HollowPositions[h], hollowGlow, 0.36f, 0.2f, 2.75f, 0.74f, true, 0.04f, 0.06f, 0.42f + h * 0.04f);
            }
            PlaceSprite(voidRoots, "VoidRoots_SL",  "roots_1c_void_128", new Vector3(-4.6f, -7.9f, 0f), "GroundDetail", 3, false);
            PlaceSprite(voidRoots, "VoidRoots_SR",  "roots_1c_void_128", new Vector3( 6.6f, -7.7f, 0f), "GroundDetail", 3, false);

            // 4. Dense Multi-Row Staggered Obsidian-Plum Void Pine & Dead Forest Framing ALL 4 Borders
            //    (Matches Map 1A & 1B forest density — hides rectangular edges while leaving N gate & S road clear!)
            Transform trees = CreateGroup(parent, "Corrupted_Dead_Forest");
            (float x, float y, string sp, float scale)[] treeSpots =
            {
                // North plateau back row (Y = 11.4..12.3, framing top crest behind cliff)
                (-17.4f, 11.6f, "tree_1c_void_pine_3x3",        1.22f),
                (-15.5f, 12.1f, "tree_1c_void_pine_narrow_2x3", 1.18f),
                (-13.5f, 11.5f, "tree_1c_void_pine_3x3",        1.24f),
                (-11.4f, 12.0f, "tree_1c_dead_gnarled_2x3",     1.12f),
                ( -9.4f, 11.6f, "tree_1c_void_pine_3x3",        1.20f),
                ( -7.3f, 12.1f, "tree_1c_void_pine_narrow_2x3", 1.16f),
                ( -5.2f, 11.5f, "tree_1c_void_pine_3x3",        1.22f),
                (  6.2f, 11.6f, "tree_1c_void_pine_3x3",        1.22f),
                (  8.3f, 12.1f, "tree_1c_void_pine_narrow_2x3", 1.16f),
                ( 10.4f, 11.5f, "tree_1c_void_pine_3x3",        1.24f),
                ( 12.5f, 12.0f, "tree_1c_dead_gnarled_2x3",     1.12f),
                ( 14.6f, 11.5f, "tree_1c_void_pine_3x3",        1.20f),
                ( 16.9f, 11.9f, "tree_1c_void_pine_narrow_2x3", 1.22f),

                // North plateau front row (Y = 9.9..10.9, staggered between back trunks, gate X=-3.2..4.2 open!)
                (-16.5f, 10.0f, "tree_1c_void_pine_narrow_2x3", 1.14f),
                (-14.5f, 10.5f, "tree_1c_void_pine_3x3",        1.16f),
                (-12.3f,  9.9f, "tree_1c_void_pine_narrow_2x3", 1.10f),
                (-10.2f, 10.4f, "tree_1c_dead_gnarled_2x3",     1.06f),
                ( -8.1f, 10.0f, "tree_1c_void_pine_narrow_2x3", 1.12f),
                ( -6.0f, 10.4f, "tree_1c_void_pine_3x3",        1.15f),
                ( -4.0f, 10.9f, "tree_1c_void_pine_narrow_2x3", 1.08f),
                (  4.9f, 10.9f, "tree_1c_void_pine_narrow_2x3", 1.08f),
                (  7.0f, 10.2f, "tree_1c_void_pine_3x3",        1.15f),
                (  9.2f, 10.6f, "tree_1c_dead_gnarled_2x3",     1.08f),
                ( 11.4f, 10.0f, "tree_1c_void_pine_3x3",        1.18f),
                ( 13.7f, 10.5f, "tree_1c_void_pine_narrow_2x3", 1.12f),
                ( 15.8f,  9.9f, "tree_1c_void_pine_3x3",        1.16f),
                ( 17.5f, 10.3f, "tree_1c_void_pine_narrow_2x3", 1.12f),

                // Dense West border (double-layered conifer & dead tree wall hiding left edge!)
                (-17.4f,  6.2f, "tree_1c_void_pine_3x3",        1.20f),
                (-16.1f,  5.2f, "tree_1c_void_pine_narrow_2x3", 1.12f),
                (-14.2f,  4.7f, "tree_1c_dead_gnarled_2x3",     1.08f),
                (-11.4f,  4.9f, "tree_1c_void_pine_narrow_2x3", 1.08f),
                (-17.5f,  3.4f, "tree_1c_void_pine_3x3",        1.18f),
                (-16.4f,  1.8f, "tree_1c_void_pine_narrow_2x3", 1.14f),
                (-17.4f,  0.1f, "tree_1c_void_pine_3x3",        1.22f),
                (-16.0f, -1.6f, "tree_1c_dead_gnarled_2x3",     1.06f),
                (-17.4f, -3.2f, "tree_1c_void_pine_3x3",        1.20f),
                (-16.3f, -4.9f, "tree_1c_void_pine_narrow_2x3", 1.16f),
                (-17.5f, -6.7f, "tree_1c_void_pine_3x3",        1.22f),
                (-14.4f, -6.3f, "tree_1c_void_pine_narrow_2x3", 1.10f),
                (-16.4f, -8.5f, "tree_1c_void_pine_3x3",        1.24f),
                (-17.5f,-10.4f, "tree_1c_void_pine_narrow_2x3", 1.18f),
                (-14.0f, -9.8f, "tree_1c_dead_gnarled_2x3",     1.08f),
                (-11.5f,-10.1f, "tree_1c_void_pine_3x3",        1.16f),

                // South border double-staggered wall (leaves South entrance road X = -2.2..3.2 clear!)
                (-15.8f,-11.7f, "tree_1c_void_pine_3x3",        1.20f),
                (-13.2f,-12.0f, "tree_1c_void_pine_narrow_2x3", 1.16f),
                (-10.4f,-11.7f, "tree_1c_void_pine_3x3",        1.18f),
                ( -8.5f,-11.0f, "tree_1c_void_pine_3x3",        1.14f),
                ( -6.8f,-11.9f, "tree_1c_void_pine_narrow_2x3", 1.16f),
                ( -4.9f,-11.2f, "tree_1c_void_pine_3x3",        1.14f),
                ( -3.1f,-11.8f, "tree_1c_dead_gnarled_2x3",     1.05f),
                (  3.9f,-11.8f, "tree_1c_dead_gnarled_2x3",     1.05f),
                (  5.7f,-11.3f, "tree_1c_void_pine_3x3",        1.14f),
                (  7.6f,-12.0f, "tree_1c_void_pine_narrow_2x3", 1.16f),
                (  9.4f,-11.0f, "tree_1c_void_pine_3x3",        1.16f),
                ( 11.4f,-11.8f, "tree_1c_void_pine_3x3",        1.20f),
                ( 13.8f,-12.1f, "tree_1c_void_pine_narrow_2x3", 1.18f),
                ( 16.0f,-11.6f, "tree_1c_void_pine_3x3",        1.22f),

                // Dense East border + Fuller Pale-Barked Pink-Magenta Spirit Blossom Grove!
                ( 11.4f,  4.7f, "tree_1c_dead_gnarled_2x3",     1.08f),
                ( 13.5f,  2.6f, "tree_1c_spirit_blossom_2x3",   1.16f),
                ( 15.5f,  4.1f, "tree_1c_spirit_blossom_2x3",   1.22f),
                ( 12.1f,  2.9f, "tree_1c_spirit_sapling_1x2",   1.10f),
                ( 17.5f,  5.9f, "tree_1c_void_pine_3x3",        1.20f),
                ( 17.4f,  3.1f, "tree_1c_void_pine_narrow_2x3", 1.18f),
                ( 16.9f,  1.2f, "tree_1c_void_pine_3x3",        1.16f),
                ( 17.5f, -0.9f, "tree_1c_void_pine_narrow_2x3", 1.18f),
                ( 16.6f, -3.1f, "tree_1c_dead_gnarled_2x3",     1.08f),
                ( 17.4f, -4.8f, "tree_1c_void_pine_3x3",        1.22f),
                ( 16.3f, -6.9f, "tree_1c_void_pine_narrow_2x3", 1.16f),
                ( 17.5f, -8.5f, "tree_1c_void_pine_3x3",        1.24f),
                ( 14.1f, -8.7f, "tree_1c_void_pine_narrow_2x3", 1.10f),
                ( 17.4f,-10.6f, "tree_1c_void_pine_narrow_2x3", 1.18f),
                ( 11.7f,-10.0f, "tree_1c_void_pine_3x3",        1.16f),
                ( 14.4f,-10.2f, "tree_1c_dead_gnarled_2x3",     1.06f)
            };

            for (int i = 0; i < treeSpots.Length; i++)
            {
                Vector2 colSize = treeSpots[i].sp.Contains("3x3") ? new Vector2(0.95f, 0.55f) :
                                  treeSpots[i].sp.Contains("1x2") ? new Vector2(0.55f, 0.40f) : new Vector2(0.80f, 0.50f);
                string treeName = $"CorruptedTree_{i}";
                GameObject treeGo = PlaceSprite(trees, treeName, treeSpots[i].sp,
                    new Vector3(treeSpots[i].x, treeSpots[i].y, 0f), "Y_Sorted", 0, true, colSize, new Vector2(0f, 0.30f));
                if (treeGo != null)
                {
                    float minScale = treeSpots[i].sp.Contains("3x3") ? 0.76f :
                                     treeSpots[i].sp.Contains("blossom") ? 0.80f :
                                     treeSpots[i].sp.Contains("1x2") ? 0.76f : 0.75f;
                    float maxScale = treeSpots[i].sp.Contains("3x3") ? 1.28f :
                                     treeSpots[i].sp.Contains("blossom") ? 1.24f :
                                     treeSpots[i].sp.Contains("1x2") ? 1.20f : 1.26f;
                    unchecked
                    {
                        uint h = 2166136261u;
                        string key = treeName + "|" + treeSpots[i].sp;
                        for (int k = 0; k < key.Length; k++)
                            h = (h ^ key[k]) * 16777619u;
                        float t = (h & 0xFFFFu) / 65535f;
                        // Uniform scale (sx == sy > 0) keeps square pixels, top-left shading, and parallel cast shadows.
                        float s = Mathf.Round(Mathf.Lerp(minScale, maxScale, t) * 100f) / 100f;
                        treeGo.transform.localScale = new Vector3(s, s, 1f);
                    }
                }
            }

            // Clearer luminous pale-pink spirit glow + soft ground mist halo highlighting the Spirit Blossom grove
            CreatePointLight(trees, "SpiritBlossom_Light2D", BlossomGrovePos,
                new Color(1.0f, 0.72f, 0.90f, 1f), 0.62f, 0.6f, 5.0f, 0.66f, true, 0.04f, 0.06f, 0.40f);
            Sprite blossomHaloSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxGlowDiscPath);
            Material blossomHaloMat = GetOrCreateMap1CMaterial("Mat_BlossomMistHalo_Map1C", "ThungLungVanMoc/2D/WarmGlowHalo");
            if (blossomHaloSp != null && blossomHaloMat != null)
            {
                blossomHaloMat.SetColor("_GlowColor", new Color(1.0f, 0.68f, 0.90f, 1f));
                blossomHaloMat.SetFloat("_Intensity", 0.28f);
                blossomHaloMat.SetFloat("_FlickerSpeed", 0.6f);
                blossomHaloMat.SetFloat("_FlickerAmount", 0.05f);
                blossomHaloMat.SetFloat("_FalloffPower", 2.1f);
                EditorUtility.SetDirty(blossomHaloMat);
                GameObject bhObj = new GameObject("SpiritBlossom_GroundMistHalo");
                bhObj.transform.SetParent(trees, false);
                bhObj.transform.position = BlossomGrovePos + new Vector3(-0.3f, -0.3f, 0f);
                bhObj.transform.localScale = new Vector3(6.2f, 3.6f, 1f);
                SpriteRenderer bsr = bhObj.AddComponent<SpriteRenderer>();
                bsr.sprite = blossomHaloSp; bsr.sharedMaterial = blossomHaloMat; bsr.sortingLayerName = "GroundDetail"; bsr.sortingOrder = 4;
            }

            // 5. Asymmetric Shoreline Details, Boulders, Stumps, Dense Border Bushes & Glowing Shrooms
            Transform details = CreateGroup(parent, "Blight_Natural_Details");

            // West pool (tilted kidney): denser reeds on W/S/NE + paired rocks
            PlaceSprite(details, "Reeds_WestPond_W1", "reeds_1c_dead_64", new Vector3(-14.70f, -1.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Reeds_WestPond_W2", "reeds_1c_dead_64", new Vector3(-14.40f, -2.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Reeds_WestPond_S",  "reeds_1c_dead_64", new Vector3(-13.55f, -3.50f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Reeds_WestPond_NE", "reeds_1c_dead_64", new Vector3(-11.75f, -0.95f, 0f), "Y_Sorted", 0, false);

            // East pool (wider crescent): opposite asymmetry clustered E/SE/NW
            PlaceSprite(details, "Reeds_EastPond_E1", "reeds_1c_dead_64", new Vector3( 15.45f, -1.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Reeds_EastPond_SE", "reeds_1c_dead_64", new Vector3( 14.85f, -3.15f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Reeds_EastPond_W",  "reeds_1c_dead_64", new Vector3( 12.10f, -1.45f, 0f), "Y_Sorted", 0, false);

            // Offset blighted stumps & varied slate boulders breaking up symmetry
            PlaceSprite(details, "Stump_WestPond",   "stump_1c_blighted_64", new Vector3(-11.5f, -3.75f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(details, "Stump_EastPond_N", "stump_1c_blighted_64", new Vector3( 12.8f,  0.95f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.22f));

            PlaceSprite(details, "Rock_WestPond_NE", "boulder_1c_slate_lg_64", new Vector3(-11.95f, -0.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.50f), new Vector2(0f, 0.25f));
            PlaceSprite(details, "Rock_WestPond_SW", "boulder_1c_slate_sm_64", new Vector3(-14.65f, -3.10f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.40f), new Vector2(0f, 0.22f));
            PlaceSprite(details, "Rock_WestPond_W",  "boulder_1c_slate_sm_64", new Vector3(-14.95f, -0.85f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Rock_EastPond_SE", "boulder_1c_slate_lg_64", new Vector3( 15.20f, -2.85f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.50f), new Vector2(0f, 0.25f));
            PlaceSprite(details, "Rock_EastPond_NW", "boulder_1c_slate_sm_64", new Vector3( 12.25f, -0.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.40f), new Vector2(0f, 0.22f));
            PlaceSprite(details, "Rock_EastPond_S",  "boulder_1c_slate_sm_64", new Vector3( 13.65f, -3.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Rock_SouthWest",   "boulder_1c_slate_lg_64", new Vector3( -7.40f,-10.00f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.50f), new Vector2(0f, 0.25f));
            PlaceSprite(details, "Rock_SouthEast",   "boulder_1c_slate_lg_64", new Vector3(  9.60f, -9.90f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.50f), new Vector2(0f, 0.25f));
            PlaceSprite(details, "Rock_BorderW",     "boulder_1c_slate_lg_64", new Vector3(-15.70f,  2.90f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Rock_BorderE",     "boulder_1c_slate_lg_64", new Vector3( 16.00f, -5.60f, 0f), "Y_Sorted", 0, false);

            // Rubble flanking gates & courtyard corners
            PlaceSprite(details, "Rubble_NorthGate_L", "rubble_1c_blocks_64", new Vector3(-2.4f,  6.8f, 0f), "Props_Low", 4, false);
            PlaceSprite(details, "Rubble_NorthGate_R", "rubble_1c_blocks_64", new Vector3( 3.2f,  6.7f, 0f), "Props_Low", 4, false);
            PlaceSprite(details, "Rubble_SouthGate_L", "rubble_1c_blocks_64", new Vector3(-2.6f, -8.8f, 0f), "Props_Low", 4, false);
            PlaceSprite(details, "Rubble_SouthGate_R", "rubble_1c_blocks_64", new Vector3( 3.5f, -8.7f, 0f), "Props_Low", 4, false);
            PlaceSprite(details, "Rubble_NW_Corner",   "rubble_1c_blocks_64", new Vector3(-6.25f, 2.95f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Rubble_NE_Corner",   "rubble_1c_blocks_64", new Vector3( 7.25f, 2.95f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Rubble_SW_Corner",   "rubble_1c_blocks_64", new Vector3(-6.35f,-4.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Rubble_SE_Corner",   "rubble_1c_blocks_64", new Vector3( 7.35f,-4.55f, 0f), "Y_Sorted", 0, false);

            // Rich staggered border bushes & glowing violet mushrooms sealing tree trunks naturally
            (float x, float y, string sp)[] flora =
            {
                (-16.2f,  6.10f, "bush_1c_thorn_wide_128"),
                (-13.8f,  6.10f, "bush_1c_thorn_64"),
                ( -8.6f,  6.15f, "bush_1c_thorn_wide_128"),
                ( -5.8f,  6.15f, "bush_1c_thorn_64"),
                (  6.2f,  6.15f, "bush_1c_thorn_wide_128"),
                (  9.2f,  6.15f, "bush_1c_thorn_64"),
                ( 14.4f,  6.10f, "bush_1c_thorn_wide_128"),
                (-16.4f,  3.80f, "bush_1c_thorn_wide_128"),
                (-16.2f, -0.20f, "bush_1c_thorn_wide_128"),
                (-16.0f, -4.10f, "bush_1c_thorn_wide_128"),
                (-15.6f, -7.80f, "bush_1c_thorn_wide_128"),
                ( 16.4f,  2.10f, "bush_1c_thorn_wide_128"),
                ( 16.2f, -2.00f, "bush_1c_thorn_wide_128"),
                ( 16.0f, -5.80f, "bush_1c_thorn_wide_128"),
                ( 15.8f, -8.20f, "bush_1c_thorn_wide_128"),
                (-12.6f, -3.55f, "bush_1c_thorn_64"),
                ( 15.3f, -0.80f, "bush_1c_thorn_64"),
                ( 12.8f, -3.45f, "bush_1c_thorn_64"),
                ( -9.8f,-10.60f, "bush_1c_thorn_wide_128"),
                ( -4.2f,-10.40f, "bush_1c_thorn_wide_128"),
                (  5.2f,-10.40f, "bush_1c_thorn_wide_128"),
                ( 10.6f,-10.60f, "bush_1c_thorn_wide_128"),
                (-11.4f, -2.55f, "shroom_1c_violet_64"),
                (-14.3f, -3.20f, "shroom_1c_violet_64"),
                ( 12.0f, -2.45f, "shroom_1c_violet_64"),
                ( 15.2f, -2.15f, "shroom_1c_violet_64"),
                ( -8.5f,  5.10f, "shroom_1c_violet_64"),
                (  9.2f,  4.90f, "shroom_1c_violet_64"),
                (-10.8f, -4.60f, "shroom_1c_violet_64"),
                ( 11.4f, -4.70f, "shroom_1c_violet_64")
            };
            for (int i = 0; i < flora.Length; i++)
            {
                PlaceSprite(details, $"BlightFlora_{i}", flora[i].sp, new Vector3(flora[i].x, flora[i].y, 0f), "Y_Sorted", 0, false);
            }
        }

        #endregion

        #region 04_CombatYard_Props

        private static void BuildStorytellingProps(Transform parent)
        {
            Transform miraClues = CreateGroup(parent, "Mira_Storytelling_Clues");
            GameObject bpGo = PlaceSprite(miraClues, "Prop_Mira_Backpack", "prop_1c_mira_backpack_64",
                new Vector3(-2.35f, -2.55f, 0f), "Y_Sorted", 0, false);
            _miraBackpackRendererRef = bpGo != null ? bpGo.GetComponent<SpriteRenderer>() : null;
            GameObject jpGo = PlaceSprite(miraClues, "Prop_Journal_Page", "prop_1c_journal_page_64",
                new Vector3(-1.55f, -2.95f, 0f), "Props_Low", 5, false);
            _journalPageRendererRef = jpGo != null ? jpGo.GetComponent<SpriteRenderer>() : null;

            PlaceSprite(miraClues, "Courtyard_Rubble_NW", "rubble_1c_blocks_64", new Vector3(-2.5f,  1.6f, 0f), "Props_Low", 4, false);
            PlaceSprite(miraClues, "Courtyard_Rubble_SE", "rubble_1c_blocks_64", new Vector3( 3.2f, -3.1f, 0f), "Props_Low", 4, false);

            GameObject spawnerGo = new GameObject("RandomEnemySpawner_Map1C");
            spawnerGo.transform.SetParent(parent, false);
            RandomEnemySpawner spawner = spawnerGo.AddComponent<RandomEnemySpawner>();
            spawner.ConfigureForMap1C();
        }

        #endregion

        #region 05_Canopy_And_Shadows

        private static MapShadowPreset CreateUpgradedMap1CShadowPreset()
        {
            // Dedicated 148 deg down-right shadow preset matching upgraded Map 1A & Map 1B
            // without modifying shared MapShadowBuilderHelper.cs!
            return new MapShadowPreset
            {
                Id = "Map1C_Upgraded",
                SunAzimuthDegrees = 148f,
                ShadowLength = 0.72f,
                VerticalProjectionScale = 0.78f,
                ShadowColor = new Color(0.14f, 0.10f, 0.22f, 1f),
                ShadowIntensity = 0.76f,
                BaseSoftness = 0.022f,
                TipSoftness = 0.098f,
                TipFade = 0.20f,
                SourceAlphaCutoff = 0.68f,
                ContactShadowColor = new Color(0.12f, 0.08f, 0.18f, 1f),
                ContactShadowIntensity = 0.68f,
                HasNorthCliffPlateau = true
            };
        }

        private static MapShadowController BuildShadowsAndMiasma(Transform parent)
        {
            MapShadowPreset preset = CreateUpgradedMap1CShadowPreset();

            // Dedicated Map 1C shadow materials stored cleanly inside Assets/Materials/Map1C_Upgraded/
            Material castMat = GetOrCreateMap1CMaterial("Mat_CastShadow_Map1C", "ThungLungVanMoc/2D/PixelProjectedShadow");
            Material contactStripMat = GetOrCreateMap1CMaterial("Mat_ContactStrip_Map1C", "ThungLungVanMoc/2D/SoftMultiplyContactShadow");
            Material contactRadialMat = GetOrCreateMap1CMaterial("Mat_ContactRadial_Map1C", "ThungLungVanMoc/2D/SoftMultiplyContactShadow");

            if (contactStripMat != null)
            {
                contactStripMat.SetFloat("_UseTextureAlpha", 0.0f);
                contactStripMat.SetFloat("_EdgeFadeX", 0.05f);
                contactStripMat.SetFloat("_EdgeFadeTop", 0.10f);
                contactStripMat.SetFloat("_EdgeFadeBot", 0.85f);
                EditorUtility.SetDirty(contactStripMat);
            }
            if (contactRadialMat != null)
            {
                contactRadialMat.SetFloat("_UseTextureAlpha", 1.0f);
                contactRadialMat.SetFloat("_TexAlphaMax", 0.31f);
                EditorUtility.SetDirty(contactRadialMat);
            }

            GameObject ctrlObj = new GameObject("Map_Shadow_Settings");
            ctrlObj.transform.SetParent(parent, false);
            MapShadowController ctrl = ctrlObj.AddComponent<MapShadowController>();
            ctrl.castShadowMaterial = castMat;
            ctrl.contactShadowMaterial = contactStripMat;
            ctrl.contactRadialMaterial = contactRadialMat;
            ctrl.sunAzimuthDegrees = preset.SunAzimuthDegrees;
            ctrl.shadowLength = preset.ShadowLength;
            ctrl.verticalProjectionScale = preset.VerticalProjectionScale;
            ctrl.shadowColor = preset.ShadowColor;
            ctrl.shadowIntensity = preset.ShadowIntensity;
            ctrl.baseSoftness = preset.BaseSoftness;
            ctrl.tipSoftness = preset.TipSoftness;
            ctrl.tipFade = preset.TipFade;
            ctrl.sourceAlphaCutoff = preset.SourceAlphaCutoff;
            ctrl.contactShadowColor = preset.ContactShadowColor;
            ctrl.contactShadowIntensity = preset.ContactShadowIntensity;
            ctrl.ApplySettings();

            // Soft multiply contact strips under northern cliffs & radial AO under Teleport Dais and Guardian Statue
            _sprites.TryGetValue("shadow_cliff_edge_h", out Sprite cliffShadowSp);
            _sprites.TryGetValue("shadow_prop_soft_32", out Sprite propShadowSp);
            Transform shadows = CreateGroup(parent, "Subtle_Grounding_Shadows");

            if (cliffShadowSp != null && contactStripMat != null)
            {
                MapShadowBuilderHelper.PlaceContactStrip(shadows, "CliffContact_FarW",  cliffShadowSp, contactStripMat, -18f, -13.5f, 6.0f, 0.72f);
                MapShadowBuilderHelper.PlaceContactStrip(shadows, "CliffContact_MidW",  cliffShadowSp, contactStripMat, -9.8f, -3.5f, 6.0f, 0.72f);
                MapShadowBuilderHelper.PlaceContactStrip(shadows, "CliffContact_MidE",  cliffShadowSp, contactStripMat,  4.0f, 10.5f, 6.0f, 0.72f);
                MapShadowBuilderHelper.PlaceContactStrip(shadows, "CliffContact_FarE",  cliffShadowSp, contactStripMat, 13.5f, 17.5f, 6.0f, 0.72f);
                MapShadowBuilderHelper.PlaceContactStrip(shadows, "CliffContact_GateL", cliffShadowSp, contactStripMat, -3.2f, -1.6f, 7.0f, 0.65f);
                MapShadowBuilderHelper.PlaceContactStrip(shadows, "CliffContact_GateR", cliffShadowSp, contactStripMat,  2.6f,  4.2f, 7.0f, 0.65f);
            }
            if (propShadowSp != null && contactRadialMat != null)
            {
                MapShadowBuilderHelper.PlaceContactRadial(shadows, "Dais_ContactAO", propShadowSp, contactRadialMat,
                    TeleportDaisCenterPos + new Vector3(0f, -0.35f, 0f), new Vector2(4.4f, 3.2f), 0.72f, "GroundDetail", 3);
                MapShadowBuilderHelper.PlaceContactRadial(shadows, "Guardian_ContactAO", propShadowSp, contactRadialMat,
                    GuardianStatueFootPos + new Vector3(0.10f, 0.08f, 0f), new Vector2(1.9f, 0.95f), 0.76f, "GroundDetail", 3);
                MapShadowBuilderHelper.PlaceContactRadial(shadows, "SpiritBlossom_ContactAO_1", propShadowSp, contactRadialMat,
                    new Vector3(13.55f, 2.65f, 0f), new Vector2(2.4f, 1.15f), 0.56f, "GroundDetail", 3);
                MapShadowBuilderHelper.PlaceContactRadial(shadows, "SpiritBlossom_ContactAO_2", propShadowSp, contactRadialMat,
                    new Vector3(15.55f, 4.15f, 0f), new Vector2(2.6f, 1.25f), 0.58f, "GroundDetail", 3);
            }

            // Custom slow-drifting Obsidian-Plum Corrupted Miasma Veil clipped strictly to 36x26 bounds
            Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteOverlayPath);
            Material miasmaMat = GetOrCreateMap1CMaterial("Mat_CorruptedMiasma_Map1C", "ThungLungVanMoc/2D/Map1C_CorruptedMiasma");
            if (miasmaMat != null && whiteSp != null)
            {
                miasmaMat.SetColor("_VeilColor", new Color(0.28f, 0.20f, 0.36f, 1f));
                miasmaMat.SetColor("_MiasmaTint", new Color(0.48f, 0.28f, 0.62f, 1f));
                miasmaMat.SetFloat("_VeilOpacity", 0.64f);
                miasmaMat.SetFloat("_NoiseScale", 0.088f);
                miasmaMat.SetVector("_DriftSpeed", new Vector4(0.22f, 0.05f, 0f, 0f));
                miasmaMat.SetFloat("_Threshold", 0.42f);
                miasmaMat.SetFloat("_Softness", 0.22f);
                miasmaMat.SetFloat("_EdgeShade", 0.16f);
                miasmaMat.SetVector("_MapHalfSize", new Vector4(18f, 13f, 0f, 0f));
                miasmaMat.SetFloat("_EdgeClipFeather", 0.95f);
                miasmaMat.SetVector("_PlazaCenter", new Vector4(TeleportDaisCenterPos.x, TeleportDaisCenterPos.y, 0f, 0f));
                miasmaMat.SetVector("_BlossomCenter", new Vector4(BlossomGrovePos.x, BlossomGrovePos.y, 0f, 0f));
                EditorUtility.SetDirty(miasmaMat);

                GameObject veilObj = new GameObject("Map1C_Corrupted_Miasma_Veil");
                veilObj.transform.SetParent(parent, false);
                veilObj.transform.position = Vector3.zero;
                veilObj.transform.localScale = new Vector3(36f, 26f, 1f);
                SpriteRenderer sr = veilObj.AddComponent<SpriteRenderer>();
                sr.sprite = whiteSp;
                sr.sharedMaterial = miasmaMat;
                sr.color = Color.white;
                sr.sortingLayerName = "Canopy";
                sr.sortingOrder = 10;
            }

            // Soft curling dusky-plum & indigo ground miasma ribbons hugging forest borders & cliff foot
            Material ribbonMat = GetOrCreateMap1CMaterial("Mat_GroundMiasmaRibbons_Map1C", "ThungLungVanMoc/2D/Map1C_GroundMiasmaRibbons");
            if (ribbonMat != null && whiteSp != null)
            {
                ribbonMat.SetColor("_RibbonColor", new Color(0.36f, 0.22f, 0.50f, 1f));
                ribbonMat.SetColor("_EdgeAccent", new Color(0.18f, 0.34f, 0.52f, 1f));
                ribbonMat.SetFloat("_MaxAlpha", 0.30f);
                ribbonMat.SetFloat("_NoiseScale", 0.13f);
                ribbonMat.SetVector("_DriftSpeed", new Vector4(0.30f, -0.04f, 0f, 0f));
                ribbonMat.SetVector("_MapHalfSize", new Vector4(18f, 13f, 0f, 0f));
                ribbonMat.SetVector("_PlazaCenter", new Vector4(TeleportDaisCenterPos.x, TeleportDaisCenterPos.y, 0f, 0f));
                EditorUtility.SetDirty(ribbonMat);

                GameObject ribObj = new GameObject("Map1C_Ground_Miasma_Ribbons");
                ribObj.transform.SetParent(parent, false);
                ribObj.transform.position = Vector3.zero;
                ribObj.transform.localScale = new Vector3(36f, 26f, 1f);
                SpriteRenderer rsr = ribObj.AddComponent<SpriteRenderer>();
                rsr.sprite = whiteSp;
                rsr.sharedMaterial = ribbonMat;
                rsr.color = Color.white;
                rsr.sortingLayerName = "Canopy";
                rsr.sortingOrder = 9;
            }

            return ctrl;
        }

        private static void ApplyMap1CMaterialsPostPass(Transform grp02, Transform grp03, Transform grp04)
        {
            Material foliageMat = GetOrCreateMap1CMaterial("Mat_FoliageSway_Map1C", "ThungLungVanMoc/2D/Map1C_FoliageSway");
            Material runeMat    = GetOrCreateMap1CMaterial("Mat_RunePulse_Map1C",   "ThungLungVanMoc/2D/Map1C_RunePulse");
            Material poolMat    = GetOrCreateMap1CMaterial("Mat_PoolRipple_Map1C",  "ThungLungVanMoc/2D/Map1C_PoolRipple");

            if (foliageMat != null)
            {
                foliageMat.SetFloat("_StripBakedShadow", 0f);
                foliageMat.SetFloat("_WindSpeed", 0.95f);
                foliageMat.SetFloat("_WindStrengthPixels", 1.5f);
                foliageMat.SetFloat("_SwayStartV", 0.32f);
                foliageMat.SetFloat("_SwayEndV", 0.95f);
                foliageMat.SetFloat("_GustAmount", 0.18f);
                EditorUtility.SetDirty(foliageMat);
            }
            if (runeMat != null)
            {
                runeMat.SetFloat("_StripBakedShadow", 0f);
                runeMat.SetFloat("_PulseSpeed", 1.05f);
                runeMat.SetFloat("_PulseStrength", 0.28f);
                runeMat.SetFloat("_OccupiedBoost", 0f);
                EditorUtility.SetDirty(runeMat);
            }
            if (poolMat != null)
            {
                poolMat.SetFloat("_RippleSpeed", 0.85f);
                poolMat.SetFloat("_ShimmerStrength", 0.14f);
                poolMat.SetFloat("_RippleScale", 2.6f);
                EditorUtility.SetDirty(poolMat);
            }

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            int uvRectId = Shader.PropertyToID("_SpriteUVRect");

            Transform[] roots = { grp02, grp03, grp04 };
            for (int r = 0; r < roots.Length; r++)
            {
                SpriteRenderer[] srs = roots[r].GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < srs.Length; i++)
                {
                    SpriteRenderer sr = srs[i];
                    if (sr == null || sr.sprite == null) continue;
                    string sn = sr.sprite.name.ToLowerInvariant();

                    // Remove cast shadow from flat dais & flat paper journal page, and softly fade outer far-east rim trees
                    ProjectedSpriteShadow pss = sr.GetComponent<ProjectedSpriteShadow>();
                    if ((sn.StartsWith("dais_1c_", StringComparison.Ordinal) || sn.StartsWith("prop_1c_journal_", StringComparison.Ordinal)) && pss != null)
                    {
                        Transform shadowChild = sr.transform.Find("_CastShadow");
                        if (shadowChild != null) UnityEngine.Object.DestroyImmediate(shadowChild.gameObject);
                        UnityEngine.Object.DestroyImmediate(pss);
                    }
                    else if (pss != null && sr.transform.position.x > 16.5f)
                    {
                        SerializedObject so = new SerializedObject(pss);
                        SerializedProperty opProp = so.FindProperty("shadowOpacity");
                        if (opProp != null)
                        {
                            opProp.floatValue = 0.25f;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            pss.RefreshProperties(force: true);
                        }
                    }

                    // Apply custom Map 1C shaders cleanly via MaterialPropertyBlock UV rects
                    Rect rect = sr.sprite.rect;
                    Texture2D tex = sr.sprite.texture;
                    Vector4 uvRect = (tex != null && tex.width > 0 && tex.height > 0)
                        ? new Vector4(rect.xMin / tex.width, rect.yMin / tex.height, rect.xMax / tex.width, rect.yMax / tex.height)
                        : new Vector4(0f, 0f, 1f, 1f);

                    if ((sn.StartsWith("tree_1c_", StringComparison.Ordinal) ||
                         sn.StartsWith("bush_1c_", StringComparison.Ordinal) ||
                         sn.StartsWith("reeds_1c_", StringComparison.Ordinal)) && foliageMat != null)
                    {
                        sr.sharedMaterial = foliageMat;
                        sr.GetPropertyBlock(mpb);
                        mpb.SetVector(uvRectId, uvRect);
                        sr.SetPropertyBlock(mpb);
                    }
                    else if ((sn.StartsWith("dais_1c_", StringComparison.Ordinal) ||
                              sn.StartsWith("crystal_1c_", StringComparison.Ordinal) ||
                              sn.StartsWith("obelisk_1c_", StringComparison.Ordinal) ||
                              sn.StartsWith("gate_1c_temple_north_", StringComparison.Ordinal) ||
                              sn.StartsWith("statue_1c_guardian_", StringComparison.Ordinal) ||
                              sn.StartsWith("shroom_1c_", StringComparison.Ordinal)) && runeMat != null)
                    {
                        sr.sharedMaterial = runeMat;
                        sr.GetPropertyBlock(mpb);
                        mpb.SetVector(uvRectId, uvRect);
                        sr.SetPropertyBlock(mpb);
                    }
                    else if (sn.StartsWith("pool_1c_", StringComparison.Ordinal) && poolMat != null)
                    {
                        sr.sharedMaterial = poolMat;
                    }
                }
            }
        }

        #endregion

        #region 06_Atmosphere_And_VoidFog

        private static void BuildMistAndParticles(Transform parent)
        {
            Texture2D fxTex = AssetDatabase.LoadAssetAtPath<Texture2D>(VfxParticlesPath);
            Material alphaMat = GetOrCreateSpriteParticleMaterial("Mat_ParticlesAlpha_Map1C", fxTex);
            Material addMat   = GetOrCreateAdditiveParticleMaterial("Mat_ParticlesAdd_Map1C", fxTex);

            GameObject fxHost = new GameObject("Corrupted_Ambient_FX");
            fxHost.transform.SetParent(parent, false);
            _ambientFxRef = fxHost.AddComponent<CorruptedAmbientParticlesFX>();

            // Layer 1: Pedestal spiraling sparks & glyphs (additive HDR glow!)
            ParticleSystem daisSparks = CreateParticleChild(fxHost.transform, "PS_DaisSpiralingSparks", addMat, "AtmosphereFX", 10);
            ParticleSystem daisGlyphs = CreateParticleChild(fxHost.transform, "PS_DaisRuneGlyphs", addMat, "AtmosphereFX", 11);

            // Layer 2: Crystals, 4 Void-Root Hollows, 4 Courtyard Braziers
            ParticleSystem[] crystals = new ParticleSystem[CrystalPositions.Length];
            for (int i = 0; i < CrystalPositions.Length; i++)
                crystals[i] = CreateParticleChild(fxHost.transform, $"PS_CrystalSparks_{i}", addMat, "AtmosphereFX", 9);

            string[] hNames = { "NW", "NE", "SW", "SE" };
            ParticleSystem[] hMiasma = new ParticleSystem[HollowPositions.Length];
            ParticleSystem[] hSpores = new ParticleSystem[HollowPositions.Length];
            for (int i = 0; i < HollowPositions.Length; i++)
            {
                hMiasma[i] = CreateParticleChild(fxHost.transform, $"PS_HollowMiasma_{hNames[i]}", alphaMat, "AtmosphereFX", 5);
                hSpores[i] = CreateParticleChild(fxHost.transform, $"PS_HollowSpores_{hNames[i]}", addMat, "AtmosphereFX", 8);
            }

            string[] bNames = { "NW", "NE", "SW", "SE" };
            ParticleSystem[] bEmbers = new ParticleSystem[BrazierPositions.Length];
            for (int i = 0; i < BrazierPositions.Length; i++)
                bEmbers[i] = CreateParticleChild(fxHost.transform, $"PS_BrazierEmbers_{bNames[i]}", addMat, "AtmosphereFX", 9);

            // Layer 3: Twin pools spectral mist + cyan-teal soul wisps + North Gate embers
            ParticleSystem westMist = CreateParticleChild(fxHost.transform, "PS_WestPoolMist", alphaMat, "AtmosphereFX", 6);
            ParticleSystem eastMist = CreateParticleChild(fxHost.transform, "PS_EastPoolMist", alphaMat, "AtmosphereFX", 6);
            ParticleSystem westWisp = CreateParticleChild(fxHost.transform, "PS_WestPoolWisps", addMat, "AtmosphereFX", 9);
            ParticleSystem eastWisp = CreateParticleChild(fxHost.transform, "PS_EastPoolWisps", addMat, "AtmosphereFX", 9);
            ParticleSystem gateEmbr = CreateParticleChild(fxHost.transform, "PS_NorthGateEmbers", addMat, "AtmosphereFX", 9);

            // Layer 4: Full-map midground glowing spores, void ash, sparse foreground motes, sweeping blossom petals
            ParticleSystem midSpores = CreateParticleChild(fxHost.transform, "PS_MidVoidSpores", addMat, "AtmosphereFX", 8);
            ParticleSystem voidAsh   = CreateParticleChild(fxHost.transform, "PS_VoidAshFlecks", alphaMat, "AtmosphereFX", 7);
            ParticleSystem fgMotes   = CreateParticleChild(fxHost.transform, "PS_ForegroundMotes", alphaMat, "AtmosphereFX", 14);
            ParticleSystem petals    = CreateParticleChild(fxHost.transform, "PS_SpiritBlossomPetals", alphaMat, "AtmosphereFX", 10);

            _ambientFxRef.ConfigureAll(
                daisSparks, daisGlyphs, TeleportDaisCenterPos,
                crystals, CrystalPositions,
                hMiasma, hSpores, HollowPositions,
                bEmbers, BrazierPositions,
                westMist, eastMist, westWisp, eastWisp, WestPoolPos, EastPoolPos,
                gateEmbr, NorthGatePos + new Vector3(0f, 0.8f, 0f),
                midSpores, voidAsh, fgMotes, petals, BlossomGrovePos);
        }

        private static Material GetOrCreateAdditiveParticleMaterial(string matName, Texture2D tex)
        {
            EnsureFolderPath(UpgradedMatFolder);
            string path = $"{UpgradedMatFolder}/{matName}.mat";
            Shader shader = Shader.Find("ThungLungVanMoc/2D/Map1C_AdditiveParticle");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null || tex == null) return null;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.mainTexture = tex;
            if (mat.HasProperty("_HdrGain")) mat.SetFloat("_HdrGain", 1.22f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static ParticleSystem CreateParticleChild(Transform parent, string name, Material mat, string sortingLayer, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.sortingLayerName = sortingLayer;
                r.sortingOrder = order;
                r.renderMode = ParticleSystemRenderMode.Billboard;
            }
            // Match curve modes upfront even in Edit Mode to guarantee zero console errors
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            return ps;
        }

        #endregion

        #region 07_Interactables_And_Spawns

        private static void BuildInteractablesAndSpawns(Transform parent)
        {
            Transform spawns = CreateGroup(parent, "Player_Spawns");
            CreateMarker(spawns, "Spawn_FromSouth", new Vector3(0.5f, -9.8f, 0f));
            // Return spawn offset clearly outside TeleportPedestalInteractable's 1.65 radius
            GameObject spawnFrom1D = CreateMarker(spawns, "Spawn_FromMap1D", new Vector3(0.5f, -3.15f, 0f));
            spawnFrom1D.AddComponent<Map1CReturnSpawnAnchor>();
            CreateMarker(spawns, "Spawn_Checkpoint_Map1C", new Vector3(2.15f, -4.20f, 0f));

            GameObject cp1C = new GameObject("Checkpoint_cp_map1c_preboss");
            cp1C.transform.SetParent(parent, false);
            cp1C.transform.position = new Vector3(2.15f, -3.65f, 0f);
            cp1C.AddComponent<CheckpointInteractable>().Configure(
                CheckpointManager.PreBossCheckpointId, "Cổng Đền (Trước Boss)", "Map1C_TempleGate", "Spawn_Checkpoint_Map1C", 1.65f, true);

            Transform bossSpawns = CreateGroup(parent, "Boss_Spawns");
            GameObject bossMarkerObj = CreateMarker(bossSpawns, "Boss_Guardian_Spawn", GuardianStatueFootPos);
            BossGuardianSpawnMarker bossMarker = bossMarkerObj.AddComponent<BossGuardianSpawnMarker>();
            bossMarker.bossGuardianInstance = _bossGuardianInstanceRef;
            bossMarker.dormantStatueObject = _dormantStatueRef;
            bossMarker.awakeningStatueObject = _awakeningStatueRef;
            bossMarker.emptyPedestalObject = _emptyPedestalRef;

            Transform interactables = CreateGroup(parent, "Interactables");
            GameObject bpInteract = CreateTriggerZone(interactables, "Interact_MiraBackpack", new Vector3(-2.35f, -2.55f, 0f), new Vector2(1.5f, 1.5f));
            bpInteract.AddComponent<StoryClueInteractable>().Configure(StoryClueKind.MiraBackpack, _miraBackpackRendererRef);
            GameObject jpInteract = CreateTriggerZone(interactables, "Interact_JournalPage",  new Vector3(-1.55f, -2.95f, 0f), new Vector2(1.4f, 1.4f));
            jpInteract.AddComponent<StoryClueInteractable>().Configure(StoryClueKind.MiraJournalPage, _journalPageRendererRef);

            // Walk-on Central Teleport Pedestal: CircleCollider2D trigger (NO auto-teleport, press [E]!)
            GameObject daisInteract = new GameObject("Interact_TeleportDais");
            daisInteract.transform.SetParent(interactables, false);
            daisInteract.transform.position = TeleportDaisCenterPos;
            CircleCollider2D daisTrigger = daisInteract.AddComponent<CircleCollider2D>();
            daisTrigger.isTrigger = true;
            daisTrigger.radius = 1.65f;
            TeleportPedestalInteractable pedestal = daisInteract.AddComponent<TeleportPedestalInteractable>();
            pedestal.ConfigureReferences(
                "Map1D_BossArena",
                "Spawn_FromMap1C",
                _teleportDaisRendererRef,
                _magicCircleRendererRef,
                _shockwaveRendererRef,
                _pillarBeamRendererRef,
                _teleportVfxAnimatorRef,
                _teleportPointLightRef,
                _ambientFxRef);

            Transform portals = CreateGroup(parent, "Scene_Portals");
            GameObject portalSouth = CreateTriggerZone(portals, "Portal_To_South", new Vector3(0.5f, -12.4f, 0f), new Vector2(2.8f, 1.2f));
            portalSouth.AddComponent<ScenePortalTrigger>().Configure("Map1A_MocKhe", "Spawn_FromMap1C");

            // North Temple Gate reserved exclusively for Chapter 2 (Map1D portal moved to central Teleport Pedestal!)
            CreateTriggerZone(portals, "Portal_To_Chapter2", new Vector3(0.5f, 8.8f, 0f), new Vector2(2.8f, 1.4f));

            Transform bounds = CreateGroup(parent, "WorldBounds_Colliders");
            CreateSolidBoundary(bounds, "Bound_West_Sealed",  new Vector3(-17.8f, -0.5f, 0f), new Vector2(1.0f, 28.0f));
            CreateSolidBoundary(bounds, "Bound_East_Sealed",  new Vector3( 17.8f, -0.5f, 0f), new Vector2(1.0f, 28.0f));
            CreateSolidBoundary(bounds, "Bound_North_Left",   new Vector3( -9.5f, 12.8f, 0f), new Vector2(17.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_North_Right",  new Vector3( 10.5f, 12.8f, 0f), new Vector2(16.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_South_Left",   new Vector3( -9.5f,-13.3f, 0f), new Vector2(17.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_South_Right",  new Vector3( 10.5f,-13.3f, 0f), new Vector2(16.0f, 1.0f));
        }

        #endregion

        #region Helpers

        private static Dictionary<string, Sprite> LoadAllSprites()
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(StringComparer.Ordinal);

            // Dedicated upgraded Map 1C sheets
            LoadSpritesFromSheet(LandmarksSheetPath, map);
            LoadSpritesFromSheet(NatureSheetPath, map);
            LoadSpritesFromSheet(VfxBrazierFlamePath, map);

            // Read-only reuse of original thorn brambles & portal rune glow overlay
            string templeGate64Path = PixelArtSetupTool.FindTempleGate64PngPath();
            if (!string.IsNullOrEmpty(templeGate64Path))
            {
                LoadSpritesFromSheet(templeGate64Path, map);
            }

            foreach (string fxPath in FxSheetPaths)
            {
                LoadSpritesFromSheet(fxPath, map);
            }
            return map;
        }

        private static void LoadSpritesFromSheet(string assetPath, Dictionary<string, Sprite> target)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null) return;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite s && !target.ContainsKey(s.name))
                {
                    target[s.name] = s;
                }
            }
        }

        private static Material GetOrCreateMap1CMaterial(string matName, string shaderName)
        {
            EnsureFolderPath(UpgradedMatFolder);
            string path = $"{UpgradedMatFolder}/{matName}.mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[BuildMap1CEditor] Shader not found: {shaderName}");
                return null;
            }
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
        }

        private static Material GetOrCreateSpriteParticleMaterial(string matName, Texture2D tex)
        {
            EnsureFolderPath(UpgradedMatFolder);
            string path = $"{UpgradedMatFolder}/{matName}.mat";
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null || tex == null) return null;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.mainTexture = tex;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Light2D CreatePointLight(
            Transform parent, string name, Vector3 localPos, Color color,
            float intensity, float innerRadius, float outerRadius, float falloff,
            bool addFlicker, float intAmp, float radAmp, float flickerSpeed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightInnerRadius = innerRadius;
            light.pointLightOuterRadius = outerRadius;
            light.falloffIntensity = falloff;

            if (addFlicker)
            {
                Light2DFlicker fl = go.AddComponent<Light2DFlicker>();
                fl.Configure(intAmp, radAmp, flickerSpeed);
            }
            return light;
        }

        private static void SpawnGlowHalo(Transform parent, string name, Sprite whiteSp, Material mat, Vector3 worldPos, Vector2 scale, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = whiteSp;
            sr.sharedMaterial = mat;
            sr.color = Color.white;
            sr.sortingLayerName = "AtmosphereFX";
            sr.sortingOrder = sortingOrder;
        }

        private static Transform CreateGroup(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static GameObject PlaceSprite(
            Transform parent, string objName, string spriteName, Vector3 position,
            string sortingLayer, int sortingOrder, bool addCollider,
            Vector2? colliderSize = null, Vector2? colliderOffset = null)
        {
            if (!_sprites.TryGetValue(spriteName, out Sprite sprite) || sprite == null)
            {
                _missingSprites.Add(spriteName);
                return null;
            }

            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
            if (string.Equals(sortingLayer, "Y_Sorted", StringComparison.Ordinal))
            {
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
            }

            if (addCollider)
            {
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = false;
                if (colliderSize.HasValue) col.size = colliderSize.Value;
                if (colliderOffset.HasValue) col.offset = colliderOffset.Value;
            }

            return go;
        }

        private static GameObject PlaceOverlay(
            Transform parent, string objName, string spriteName, Vector3 position,
            string sortingLayer, int sortingOrder, Color tint, Vector3 localScale)
        {
            if (!_sprites.TryGetValue(spriteName, out Sprite sprite) || sprite == null)
            {
                _missingSprites.Add(spriteName);
                return null;
            }

            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = localScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static GameObject CreateMarker(Transform parent, string name, Vector3 position)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go;
        }

        private static GameObject CreateTriggerZone(Transform parent, string name, Vector3 position, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            return go;
        }

        private static void CreateSolidBoundary(Transform parent, string name, Vector3 position, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = size;
        }

        private static void EnsureFolderPath(string assetFolderPath)
        {
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        #endregion
    }
}
