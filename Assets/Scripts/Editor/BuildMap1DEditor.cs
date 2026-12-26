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
    /// Unity 6.3 LTS Scene Builder for upgraded Map 1D - Boss Arena (Chapter 1 Finale)
    /// (Assets/Scenes/Map1D_BossArena.unity).
    /// - Uses dedicated 64px pixel-art & VFX assets in Assets/Sprites/Environment/Chapter1/Map1D_Upgraded/,
    ///   dedicated shaders in Assets/_Game/Shaders/Map1D_*.shader, and materials/profile in
    ///   Assets/Materials/Map1D_Upgraded/.
    /// - Does NOT modify Map 1A, 1B, 1C, Assets/Settings/UniversalRP.asset, MapShadowBuilderHelper.cs,
    ///   or any shared asset GUIDs.
    /// - Preserves 100% of gameplay coordinates, Boss_Guardian (1.5x active + AI), Boss_Arena_Trigger,
    ///   Spawn_FromMap1C, solid arena wall colliders (X=-9..10, Y=-6..7), and Portal_To_Map1C return wiring.
    /// Menu: ThungLungVanMoc/5. Build Map 1D (Boss Arena)
    /// </summary>
    public static class BuildMap1DEditor
    {
        private const string ScenePath = "Assets/Scenes/Map1D_BossArena.unity";
        private const string UpgradedArtFolder = "Assets/Sprites/Environment/Chapter1/Map1D_Upgraded";
        private const string UpgradedVfxFolder = UpgradedArtFolder + "/VFX";
        private const string UpgradedMatFolder = "Assets/Materials/Map1D_Upgraded";
        private const string VolumeProfilePath = UpgradedMatFolder + "/Profile_Map1D_BossArena.asset";

        // Dedicated Map 1D upgraded PNGs (PPU = 64, Point, Uncompressed, FullRect)
        private const string AbyssBackdropPath   = UpgradedArtFolder + "/map1d_abyss_backdrop_64px.png";
        private const string ArenaIslandPath     = UpgradedArtFolder + "/map1d_arena_island_64px.png";
        private const string LandmarksSheetPath  = UpgradedArtFolder + "/map1d_landmarks_64px.png";

        private const string VfxMedallionPath    = UpgradedVfxFolder + "/vfx_1d_medallion_glow_512.png";
        private const string VfxMagicCirclePath  = UpgradedVfxFolder + "/vfx_1d_magic_circle_256.png";
        private const string VfxShockwavePath    = UpgradedVfxFolder + "/vfx_1d_shockwave_ring_256.png";
        private const string VfxPillarBeamPath   = UpgradedVfxFolder + "/vfx_1d_pillar_beam_128x256.png";
        private const string VfxBrazierFlamePath = UpgradedVfxFolder + "/vfx_1d_brazier_flames_64.png";
        private const string VfxParticlesPath    = UpgradedVfxFolder + "/vfx_1d_particles_32px.png";
        private const string VfxGlowDiscPath     = UpgradedVfxFolder + "/vfx_1d_glow_disc_64.png";

        // Read-only shared assets (NEVER re-imported or modified)
        private const string WhiteOverlayPath = "Assets/Sprites/Environment/EnvironmentFX/fx_white_4x4.png";
        private static readonly string[] FxSheetPaths =
        {
            "Assets/Sprites/Environment/EnvironmentFX/atmosphere_animated_fx_32px.png",
            "Assets/Sprites/Environment/EnvironmentFX/atmosphere_canopy_overlays_32px.png"
        };

        // Preserved exact gameplay coordinates (playable stone floor X=-9..10, Y=-6..7)
        private static readonly Vector3 ArenaCenterPos   = new Vector3(0.5f,  0.5f, 0f);
        private static readonly Vector3 MedallionSealPos = new Vector3(0.5f,  0.55f, 0f);
        private static readonly Vector3 IslandPos        = new Vector3(0.5f, -0.5f, 0f);
        private static readonly Vector3 AbyssPos         = new Vector3(0.5f,  0.0f, 0f);
        private static readonly Vector3 SouthDaisPos     = new Vector3(0.5f, -4.15f, 0f);
        private static readonly Vector3 BossSpawnPos     = new Vector3(0.5f,  3.60f, 0f);
        private static readonly Vector3 NorthShrinePos   = new Vector3(0.5f,  5.55f, 0f);
        private static readonly Vector3 PlayerSpawnPos   = new Vector3(0.5f, -2.00f, 0f);

        private static readonly Vector3[] BrazierPositions =
        {
            new Vector3(-3.1f,  5.85f, 0f),
            new Vector3( 4.1f,  5.85f, 0f),
            new Vector3(-8.3f,  1.45f, 0f),
            new Vector3(-8.3f, -1.25f, 0f),
            new Vector3( 9.3f,  1.45f, 0f),
            new Vector3( 9.3f, -1.25f, 0f),
            new Vector3(-3.1f, -5.45f, 0f),
            new Vector3( 4.1f, -5.45f, 0f)
        };

        private static readonly Vector3[] CrystalSparkPositions =
        {
            new Vector3( -9.55f,  7.25f, 0f),
            new Vector3( 10.55f,  7.25f, 0f),
            new Vector3( -9.65f, -6.55f, 0f),
            new Vector3( 10.65f, -6.55f, 0f),
            new Vector3( -5.40f,  8.25f, 0f),
            new Vector3(  6.40f,  8.25f, 0f),
            new Vector3(-11.20f,  1.65f, 0f),
            new Vector3( 12.22f,  0.45f, 0f)
        };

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
        private static int _placedPillars;
        private static int _placedBraziers;

        private static GameObject _northShrineObjRef;
        private static Transform _daisGroupRef;
        private static readonly List<Transform> _brazierTransformsRef = new List<Transform>();
        private static readonly List<Transform> _heroCrystalTransformsRef = new List<Transform>();
        private static readonly List<Transform> _sparkCrystalTransformsRef = new List<Transform>();

        [MenuItem("ThungLungVanMoc/5. Build Map 1D (Boss Arena)", priority = 5)]
        public static void BuildMap1D()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Importing & slicing upgraded Map 1D 64px assets...", 0.10f);
                EnsureFolderPath(UpgradedMatFolder);
                EnsureFolderPath("Assets/Scenes");
                EnsureMap1DUpgradedAssetsImportedAndSliced();

                _sprites = LoadAllSprites();
                _missingSprites = new HashSet<string>(StringComparer.Ordinal);
                _placedPillars = 0;
                _placedBraziers = 0;
                _northShrineObjRef = null;
                _daisGroupRef = null;
                _brazierTransformsRef.Clear();
                _heroCrystalTransformsRef.Clear();
                _sparkCrystalTransformsRef.Clear();

                if (!_sprites.ContainsKey("shrine_1d_north_boss_64") ||
                    !_sprites.ContainsKey("dais_1d_teleport_void") ||
                    !_sprites.ContainsKey("obelisk_1d_rune_a") ||
                    !_sprites.ContainsKey("brazier_1d_pedestal_64"))
                {
                    Debug.LogError("[BuildMap1DEditor] Missing sliced sprites from map1d_landmarks_64px.png!");
                    return;
                }

                PixelArtSetupTool.ConfigureSortingLayers();
                PixelArtSetupTool.ConfigureYSorting();

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Creating Boss Arena scene, camera & URP Volume...", 0.22f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                SetupCameraAndLighting();

                // Exact 7-group Hierarchy convention synced with Maps 1A - 1C
                GameObject grp01 = new GameObject("01_Grid_And_Tilemaps");
                GameObject grp02 = new GameObject("02_Buildings_And_Structures");
                GameObject grp03 = new GameObject("03_Nature_And_Forest");
                GameObject grp04 = new GameObject("04_CombatYard_Props");
                GameObject grp05 = new GameObject("05_Canopy_And_Shadows");
                GameObject grp06 = new GameObject("06_Atmosphere_And_VoidFog");
                GameObject grp07 = new GameObject("07_Interactables_And_Spawns");

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Placing abyss backdrop, floating island, medallion & walls...", 0.36f);
                BuildArenaTerrainAndWalls(grp01.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Building North Boss Shrine, 8 pillars, 8 braziers & South Dais...", 0.52f);
                BuildArenaStructures(grp02.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Framing perimeter crystals, roots, thorn arches & floating shards...", 0.66f);
                BuildOuterRimCorruption(grp03.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Adding sparse outer-corner rubble (combat floor 100% open)...", 0.74f);
                BuildPerimeterCombatDetails(grp04.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Wiring active Boss Guardian (1.5x), spawns & return portal...", 0.80f);
                BuildBossSpawnsAndTriggers(grp07.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Anchoring exact ground-footprint SortingGroups on all standing props...", 0.83f);
                int anchoredProps = ApplyExactYSortAnchors(grp02.transform, grp03.transform, grp04.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Configuring 148 deg down-right shadows & rim cloud veil...", 0.87f);
                MapShadowPreset preset1D = CreateUpgradedMap1DShadowPreset();
                MapShadowController shadowCtrl = BuildShadowsAndRimVeil(grp05.transform, preset1D);
                int castShadowCount = MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, preset1D);
                CleanupCastShadowsAndContactAO(grp02.transform, grp03.transform, grp04.transform, grp07.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Attaching additive dais/shrine/brazier/crystal VFX safely post-shadow...", 0.91f);
                AttachPostShadowAdditiveVFX();

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Layering chasm fog ribbons & 19 ambient/landmark particle systems...", 0.95f);
                BuildAbyssalFogAndParticles(grp06.transform);
                Chapter1AudioSetupEditor.AttachAudioSystemToActiveScene();

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    Debug.Log(
                        $"[BuildMap1DEditor] Upgraded Map 1D (Boss Arena) saved at: {ScenePath}\n" +
                        $"- Abyss backdrop (36x28) + floating island (25x20, stone interior X=-9..10, Y=-6..7) + aligned medallion glow.\n" +
                        $"- Structures: North Boss Shrine (base collider 3.50x0.85), {_placedPillars} pillars (slim base colliders), " +
                        $"{_placedBraziers} soul braziers (base collider 0.52x0.24, unified SortingGroup base+flame+halo+embers), South Teleport Dais (VFX strictly on Props_Low below Aren).\n" +
                        $"- Y-sort SortingGroup anchors: {anchoredProps} | Cast shadows (148 deg down-right, Map 1D dedicated materials): {castShadowCount} | Global Light 2D: #BBA3DE @ 0.72 | HDR Bloom Volume active.\n" +
                        $"- Boss_Guardian (1.5x active) at {BossSpawnPos} | Spawn_FromMap1C at {PlayerSpawnPos} | Portal_To_Map1C at {SouthDaisPos} | Missing sprites: {_missingSprites.Count}.");
                }
                else
                {
                    Debug.LogError($"[BuildMap1DEditor] Failed to save scene: {ScenePath}");
                }

                if (_missingSprites.Count > 0)
                {
                    Debug.LogWarning("[BuildMap1DEditor] Missing sprites: " + string.Join(", ", _missingSprites));
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        #region Asset Import & Slicing (Unity 6 ISpriteEditorDataProvider)

        private static void EnsureMap1DUpgradedAssetsImportedAndSliced()
        {
            ConfigureSingleCanvasTexturePivot(AbyssBackdropPath, 4096, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
            ConfigureSingleCanvasTexturePivot(ArenaIslandPath, 2048, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
            ConfigureSingleCanvasTexturePivot(VfxMedallionPath, 512, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
            ConfigureSingleCanvasTexturePivot(VfxMagicCirclePath, 512, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
            ConfigureSingleCanvasTexturePivot(VfxShockwavePath, 512, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
            ConfigureSingleCanvasTexturePivot(VfxPillarBeamPath, 512, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f));
            ConfigureSingleCanvasTexturePivot(VfxGlowDiscPath, 512, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
            ConfigureParticleStripTexture(VfxParticlesPath);

            SliceSheet(LandmarksSheetPath, 1024, 768, 2048, new[]
            {
                new SliceSpec("shrine_1d_north_boss_64",     0,   0, 320, 224, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("dais_1d_teleport_void",     320,   0, 256, 256, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("dais_1d_teleport_purified", 576,   0, 256, 256, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),

                new SliceSpec("obelisk_1d_rune_a",           0, 256,  64, 144, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("obelisk_1d_rune_b",          64, 256,  64, 144, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("pillar_1d_ruined_a",        128, 256,  64, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("pillar_1d_ruined_b",        192, 256,  64, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("crystal_1d_large",          256, 256, 128, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("crystal_1d_med",            384, 256,  64,  96, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("brazier_1d_pedestal_64",    448, 256,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("boulder_1d_slate_lg_64",    512, 256,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("boulder_1d_slate_sm_64",    576, 256,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("rubble_1d_blocks_64",       640, 256,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("bush_1d_thorn_64",          704, 256,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("reeds_1d_dead_64",          768, 256,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shroom_1d_violet_64",       832, 256,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),

                new SliceSpec("roots_1d_void_128",           0, 448, 128, 128, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("thorn_1d_arch_128",         128, 448, 128,  96, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shard_1d_float_lg",         256, 448,  96, 128, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("shard_1d_float_sm",         352, 448,  64,  96, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f))
            });

            SliceSheet(VfxBrazierFlamePath, 256, 64, 512, new[]
            {
                new SliceSpec("brazier_1d_flame_0",   0, 0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("brazier_1d_flame_1",  64, 0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("brazier_1d_flame_2", 128, 0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("brazier_1d_flame_3", 192, 0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f))
            });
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

            TextureImporterSettings settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect) { settings.spriteMeshType = SpriteMeshType.FullRect; dirty = true; }
            if (settings.spriteAlignment != (int)alignment) { settings.spriteAlignment = (int)alignment; dirty = true; }
            if ((settings.spritePivot - pivot).sqrMagnitude > 0.0001f) { settings.spritePivot = pivot; dirty = true; }

            if (dirty)
            {
                imp.SetTextureSettings(settings);
                imp.SaveAndReimport();
            }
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
            if (imp == null) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 64f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = Mathf.Max(imp.maxTextureSize, maxSize);

            TextureImporterSettings settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(imp);
            dataProvider.InitSpriteEditorDataProvider();

            // Preserve existing sprite GUIDs across rebuilds
            Dictionary<string, GUID> existingIds = new Dictionary<string, GUID>(StringComparer.Ordinal);
            SpriteRect[] existing = dataProvider.GetSpriteRects();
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
                GUID id = existingIds.TryGetValue(sp.Name, out GUID saved) ? saved : GUID.Generate();
                rects.Add(new SpriteRect
                {
                    name = sp.Name,
                    spriteID = id,
                    rect = new Rect(sp.TopX, unityY, sp.W, sp.H),
                    alignment = sp.Alignment,
                    pivot = sp.Pivot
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

        #region Camera, Lighting & Scene-Local URP Volume

        private static void SetupCameraAndLighting()
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0.5f, -0.5f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.0f;
            cam.backgroundColor = new Color(19f / 255f, 16f / 255f, 26f / 255f, 1f); // #13101A deep void
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = new Vector3(0f, 1f, 0f);

            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.renderType = CameraRenderType.Base;
            camData.volumeLayerMask = LayerMask.GetMask("Default");

            CameraFollow2D camFollow = camObj.AddComponent<CameraFollow2D>();
            camFollow.ConfigureBounds(new Vector2(-16.0f, -14.0f), new Vector2(17.0f, 14.0f));

            // Moody twilight ambient keeping warm-taupe stone bright & combat telegraphs crystal clear
            GameObject globalLightObj = new GameObject("Global Light 2D");
            Light2D globalLight = globalLightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(187f / 255f, 163f / 255f, 222f / 255f, 1f); // #BBA3DE
            globalLight.intensity = 0.72f;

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
            profile.name = "Profile_Map1D_BossArena";
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            // Selective HDR Bloom (UniversalRP.asset has m_SupportsHDR = 1)
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.04f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.44f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.54f;
            bloom.clamp.overrideState = true; bloom.clamp.value = 5.0f;
            bloom.highQualityFiltering.overrideState = true; bloom.highQualityFiltering.value = true;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            // Subtle deep abyssal Vignette framing the floating sanctum
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.color.overrideState = true; vignette.color.value = new Color(20f / 255f, 10f / 255f, 28f / 255f, 1f); // #140A1C
            vignette.intensity.overrideState = true; vignette.intensity.value = 0.32f;
            vignette.smoothness.overrideState = true; vignette.smoothness.value = 0.48f;
            AssetDatabase.AddObjectToAsset(vignette, profile);

            // Slight contrast & saturation lift keeping silhouettes & AoEs crisp
            ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true; colorAdj.postExposure.value = 0.05f;
            colorAdj.contrast.overrideState = true; colorAdj.contrast.value = 10f;
            colorAdj.saturation.overrideState = true; colorAdj.saturation.value = 4f;
            AssetDatabase.AddObjectToAsset(colorAdj, profile);

            // Cool-plum abyss shadows vs neutral-warm stone highlights
            SplitToning split = profile.Add<SplitToning>(true);
            split.active = true;
            split.shadows.overrideState = true; split.shadows.value = new Color(0.44f, 0.37f, 0.55f, 1f);
            split.highlights.overrideState = true; split.highlights.value = new Color(0.56f, 0.53f, 0.49f, 1f);
            split.balance.overrideState = true; split.balance.value = -10f;
            AssetDatabase.AddObjectToAsset(split, profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            GameObject volObj = new GameObject("Map1D_PostProcess_Volume");
            volObj.layer = 0; // Default layer matched by camera volumeLayerMask
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        #endregion

        #region 01_Grid_And_Tilemaps

        private static void BuildArenaTerrainAndWalls(Transform parent)
        {
            // 1. Multi-layered corrupted abyss backdrop (2304x1792 = 36x28 world units)
            Sprite abyssSp = AssetDatabase.LoadAssetAtPath<Sprite>(AbyssBackdropPath);
            if (abyssSp != null)
            {
                GameObject abyssObj = new GameObject("Map1D_Abyss_Backdrop");
                abyssObj.transform.SetParent(parent, false);
                abyssObj.transform.position = AbyssPos;
                SpriteRenderer sr = abyssObj.AddComponent<SpriteRenderer>();
                sr.sprite = abyssSp;
                sr.sortingLayerName = "Ground";
                sr.sortingOrder = -10;
            }
            else
            {
                Debug.LogError($"[BuildMap1DEditor] Missing backdrop: {AbyssBackdropPath}");
            }

            // 2. Sculpted floating arena island (1600x1280 = 25x20 world units centered at 0.5, -0.5)
            Sprite islandSp = AssetDatabase.LoadAssetAtPath<Sprite>(ArenaIslandPath);
            if (islandSp != null)
            {
                GameObject islandObj = new GameObject("Map1D_Arena_Island");
                islandObj.transform.SetParent(parent, false);
                islandObj.transform.position = IslandPos;
                SpriteRenderer sr = islandObj.AddComponent<SpriteRenderer>();
                sr.sprite = islandSp;
                sr.sortingLayerName = "GroundDetail";
                sr.sortingOrder = 1;
            }
            else
            {
                Debug.LogError($"[BuildMap1DEditor] Missing arena island: {ArenaIslandPath}");
            }

            // 3. Compact crisp 64px pixel-art etched stone ritual seal inlay at exact (0.5, +0.55), scale (1,1,1)
            //    Bit-for-bit aligned to stone grooves with >= 1.65 tiles clearance from South Dais & Boss/North Shrine!
            Sprite medSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxMedallionPath);
            Material medMat = GetOrCreateMap1DMaterial("Mat_MedallionPulse_Map1D", "ThungLungVanMoc/2D/Map1D_FissurePulse");
            if (medMat != null)
            {
                medMat.SetColor("_TintColor", new Color(0.58f, 0.42f, 0.78f, 1f));
                medMat.SetFloat("_BaseIntensity", 0.08f);
                medMat.SetFloat("_PulseAmp", 0.08f);
                medMat.SetFloat("_PulsePeriod", 5.6f);
                EditorUtility.SetDirty(medMat);
            }
            if (medSp != null && medMat != null)
            {
                GameObject medObj = new GameObject("Arena_Medallion_Glow");
                medObj.transform.SetParent(parent, false);
                medObj.transform.position = MedallionSealPos;
                medObj.transform.localScale = Vector3.one;
                SpriteRenderer msr = medObj.AddComponent<SpriteRenderer>();
                msr.sprite = medSp;
                msr.sharedMaterial = medMat;
                msr.color = Color.white;
                msr.sortingLayerName = "GroundDetail";
                msr.sortingOrder = 2;
            }

            // 4. Deterministic solid arena parapet wall colliders (exact interior X=-9..10, Y=-6..7)
            Transform walls = CreateGroup(parent, "Arena_Wall_Colliders");
            CreateSolidBoundary(walls, "Wall_North", new Vector3( 0.5f,  7.5f, 0f), new Vector2(21.0f,  1.0f));
            CreateSolidBoundary(walls, "Wall_South", new Vector3( 0.5f, -6.5f, 0f), new Vector2(21.0f,  1.0f));
            CreateSolidBoundary(walls, "Wall_West",  new Vector3(-9.5f,  0.5f, 0f), new Vector2( 1.0f, 15.0f));
            CreateSolidBoundary(walls, "Wall_East",  new Vector3(10.5f,  0.5f, 0f), new Vector2( 1.0f, 15.0f));
        }

        #endregion

        #region 02_Buildings_And_Structures

        private static void BuildArenaStructures(Transform parent)
        {
            Color violetTint = new Color(180f / 255f, 108f / 255f, 255f / 255f, 1f);   // #B46CFF
            Color brazierAmberLav = new Color(224f / 255f, 174f / 255f, 212f / 255f, 1f); // muted warm-amber/lavender-silver

            // 1. North Ancient Boss Shrine backdrop (tight base-only collider on lower stone plinth;
            //    solidBottomOffset = 0.109u, shifted cleanly with SortingGroup by ApplyExactYSortAnchors)
            Transform shrineGroup = CreateGroup(parent, "North_Boss_Shrine");
            GameObject shrineObj = PlaceSprite(shrineGroup, "Shrine_North_Boss", "shrine_1d_north_boss_64",
                NorthShrinePos, "Y_Sorted", 0, true, new Vector2(3.50f, 0.85f), new Vector2(0f, 0.109f + 0.425f));
            _northShrineObjRef = shrineObj;
            if (shrineObj != null)
            {
                CreatePointLight(shrineObj.transform, "NorthShrine_PointLight2D", new Vector3(0f, 1.35f, 0f),
                    violetTint, 0.55f, 0.45f, 4.2f, 0.72f, true, 0.04f, 0.08f, 0.46f);
            }

            // 2. 8 Symmetrical Pillars: 4 corner rune obelisks + 4 inner fluted ruined pillars
            //    Exact preserved coordinates with tight base-only foot colliders (solidBottomOffset = 0.109u)
            Transform pillars = CreateGroup(parent, "Arena_8_Pillars");
            (string name, string sp, Vector3 pos, Vector2 colSize, Vector2 colOff)[] pillarSpots =
            {
                ("Pillar_N_West",  "obelisk_1d_rune_a",  new Vector3(-4.8f,  5.75f, 0f), new Vector2(0.58f, 0.28f), new Vector2(0f, 0.109f + 0.14f)),
                ("Pillar_N_East",  "obelisk_1d_rune_b",  new Vector3( 5.8f,  5.75f, 0f), new Vector2(0.58f, 0.28f), new Vector2(0f, 0.109f + 0.14f)),
                ("Pillar_W_Upper", "pillar_1d_ruined_b", new Vector3(-7.9f,  3.45f, 0f), new Vector2(0.54f, 0.26f), new Vector2(0f, 0.109f + 0.13f)),
                ("Pillar_W_Lower", "pillar_1d_ruined_a", new Vector3(-7.9f, -3.15f, 0f), new Vector2(0.54f, 0.26f), new Vector2(0f, 0.109f + 0.13f)),
                ("Pillar_E_Upper", "pillar_1d_ruined_a", new Vector3( 8.9f,  3.45f, 0f), new Vector2(0.54f, 0.26f), new Vector2(0f, 0.109f + 0.13f)),
                ("Pillar_E_Lower", "pillar_1d_ruined_b", new Vector3( 8.9f, -3.15f, 0f), new Vector2(0.54f, 0.26f), new Vector2(0f, 0.109f + 0.13f)),
                ("Pillar_S_West",  "obelisk_1d_rune_b",  new Vector3(-4.8f, -5.55f, 0f), new Vector2(0.58f, 0.28f), new Vector2(0f, 0.109f + 0.14f)),
                ("Pillar_S_East",  "obelisk_1d_rune_a",  new Vector3( 5.8f, -5.55f, 0f), new Vector2(0.58f, 0.28f), new Vector2(0f, 0.109f + 0.14f))
            };

            for (int i = 0; i < pillarSpots.Length; i++)
            {
                if (PlaceSprite(pillars, pillarSpots[i].name, pillarSpots[i].sp, pillarSpots[i].pos,
                    "Y_Sorted", 0, true, pillarSpots[i].colSize, pillarSpots[i].colOff) != null)
                {
                    _placedPillars++;
                }
            }

            // 3. 8 Grounded Soul Braziers: very slim base-only solid collider (0.52x0.24, dodge-friendly)
            //    hugging ONLY the narrow stone pedestal (solidBottomOffset = 0.078u).
            //    Base + SoulFlame + GlowHalo + PS_BrazierEmbers share one Y_Sorted SortingGroup anchored at stone bottom!
            Transform braziers = CreateGroup(parent, "Arena_8_Braziers");
            Sprite[] flameFrames =
            {
                GetSprite("brazier_1d_flame_0"),
                GetSprite("brazier_1d_flame_1"),
                GetSprite("brazier_1d_flame_2"),
                GetSprite("brazier_1d_flame_3")
            };

            string[] brazierNames =
            {
                "Brazier_N_West", "Brazier_N_East", "Brazier_W_Upper", "Brazier_W_Lower",
                "Brazier_E_Upper", "Brazier_E_Lower", "Brazier_S_West", "Brazier_S_East"
            };

            for (int i = 0; i < BrazierPositions.Length; i++)
            {
                GameObject bObj = PlaceSprite(braziers, brazierNames[i], "brazier_1d_pedestal_64",
                    BrazierPositions[i], "Y_Sorted", 0, true, new Vector2(0.52f, 0.24f), new Vector2(0f, 0.078f + 0.12f));
                if (bObj == null) continue;

                GameObject flObj = new GameObject("SoulFlame");
                flObj.transform.SetParent(bObj.transform, false);
                // Exact alignment: bowl rim 0.625u minus flame base 0.219u = 0.40u
                flObj.transform.localPosition = new Vector3(0f, 0.40f, 0f);
                SpriteRenderer flSr = flObj.AddComponent<SpriteRenderer>();
                flSr.sortingLayerName = "Y_Sorted";
                flSr.sortingOrder = 1;
                flSr.spriteSortPoint = SpriteSortPoint.Pivot;
                flObj.AddComponent<Map1DFlameAnimator>().Configure(flSr, flameFrames, 6.2f, i * 0.91f);

                CreatePointLight(bObj.transform, "Brazier_PointLight2D", new Vector3(0f, 0.66f, 0f),
                    brazierAmberLav, 0.42f, 0.22f, 2.85f, 0.74f, true, 0.035f, 0.05f, 0.62f);

                _brazierTransformsRef.Add(bObj.transform);
                _placedBraziers++;
            }

            // 4. South Teleport Dais base sprites (additive VFX overlays added AFTER AttachCastShadowsToSceneProps
            //    so Mat_CleanLitProp NEVER overwrites VFX shaders and ZERO _CastShadow streaks can spawn!)
            Transform daisGroup = CreateGroup(parent, "South_Teleport_Dais");
            _daisGroupRef = daisGroup;

            GameObject daisVoid = PlaceSprite(daisGroup, "Teleport_Dais_Void", "dais_1d_teleport_void",
                SouthDaisPos, "Props_Low", 4, false);
            if (daisVoid != null) daisVoid.transform.localScale = new Vector3(0.82f, 0.82f, 1f);

            GameObject daisPurified = PlaceSprite(daisGroup, "Teleport_Dais_Purified", "dais_1d_teleport_purified",
                SouthDaisPos, "Props_Low", 4, false);
            if (daisPurified != null)
            {
                daisPurified.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
                daisPurified.SetActive(false);
            }

            CreatePointLight(daisGroup, "SouthDais_PointLight2D", SouthDaisPos,
                violetTint, 0.62f, 0.45f, 3.3f, 0.70f, true, 0.04f, 0.07f, 0.50f);
        }

        /// <summary>
        /// Spawns ALL additive VFX sprites strictly AFTER AttachCastShadowsToSceneProps()
        /// so their custom additive shaders are never overwritten by Mat_CleanLitProp
        /// and no ProjectedSpriteShadow / diagonal cast shadow streak can ever attach to them.
        /// </summary>
        private static void AttachPostShadowAdditiveVFX()
        {
            Sprite glowDiscSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxGlowDiscPath);
            Material shrineHaloMat  = CreateGlowHaloMaterial("Mat_ShrineHalo_Map1D",  new Color(0.78f, 0.34f, 1.0f, 1f), 0.26f);
            Material brazierHaloMat = CreateGlowHaloMaterial("Mat_BrazierHalo_Map1D", new Color(0.86f, 0.62f, 0.56f, 1f), 0.22f);
            Material crystalHaloMat = CreateGlowHaloMaterial("Mat_CrystalHalo_Map1D", new Color(0.84f, 0.32f, 1.0f, 1f), 0.22f);
            Material daisHaloMat    = CreateGlowHaloMaterial("Mat_DaisHalo_Map1D",    new Color(0.82f, 0.36f, 1.0f, 1f), 0.30f);

            // Attach halos INSIDE each prop's Y_Sorted SortingGroup (Order 2, right above base=0 & flame=1)
            // so halos NEVER stay stuck above Player_Aren when Aren stands south of the prop!
            if (_northShrineObjRef != null && glowDiscSp != null && shrineHaloMat != null)
            {
                SpawnGlowHalo(_northShrineObjRef.transform, "NorthShrine_GlowHalo", glowDiscSp, shrineHaloMat,
                    NorthShrinePos + new Vector3(0f, 1.35f, 0f), new Vector2(4.2f, 3.4f), "Y_Sorted", 2);
            }

            if (glowDiscSp != null && brazierHaloMat != null)
            {
                for (int i = 0; i < _brazierTransformsRef.Count && i < BrazierPositions.Length; i++)
                {
                    Transform bt = _brazierTransformsRef[i];
                    if (bt == null) continue;
                    SpawnGlowHalo(bt, "Brazier_GlowHalo", glowDiscSp, brazierHaloMat,
                        BrazierPositions[i] + new Vector3(0f, 0.68f, 0f), new Vector2(2.0f, 2.0f), "Y_Sorted", 2);
                }
            }

            if (glowDiscSp != null && crystalHaloMat != null)
            {
                for (int i = 0; i < _heroCrystalTransformsRef.Count; i++)
                {
                    Transform ct = _heroCrystalTransformsRef[i];
                    if (ct == null) continue;
                    SpawnGlowHalo(ct, ct.name + "_Halo", glowDiscSp, crystalHaloMat,
                        ct.position + new Vector3(0f, 0.65f, 0f), new Vector2(2.2f, 2.2f), "Y_Sorted", 2);
                }
            }

            if (_daisGroupRef == null) return;

            // Existing read-only animated portal vortex prefab lowered strictly onto Props_Low @ 0.50 alpha
            GameObject portalVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.TeleportPortalVfxPrefabPath);
            if (portalVfxPrefab != null)
            {
                GameObject vfxInst = PrefabUtility.InstantiatePrefab(portalVfxPrefab, _daisGroupRef) as GameObject;
                if (vfxInst != null)
                {
                    vfxInst.name = "VFX_TeleportPortal";
                    vfxInst.transform.position = SouthDaisPos;
                    vfxInst.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                    SpriteRenderer[] vfxSrs = vfxInst.GetComponentsInChildren<SpriteRenderer>(true);
                    for (int i = 0; i < vfxSrs.Length; i++)
                    {
                        vfxSrs[i].sortingLayerName = "Props_Low";
                        vfxSrs[i].sortingOrder = 5;
                        Color c = vfxSrs[i].color;
                        c.a = 0.50f;
                        vfxSrs[i].color = c;
                    }
                }
            }

            if (glowDiscSp != null && daisHaloMat != null)
            {
                SpawnGlowHalo(_daisGroupRef, "SouthDais_GlowHalo", glowDiscSp, daisHaloMat,
                    SouthDaisPos, new Vector2(3.3f, 3.3f), "Props_Low", 5);
            }

            Sprite shockSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxShockwavePath);
            Material shockMat = GetOrCreateMap1DMaterial("Mat_ShockwaveRing_Map1D", "ThungLungVanMoc/2D/Map1D_ShockwaveRing");
            if (shockMat != null)
            {
                shockMat.SetColor("_TintColor", new Color(0.82f, 0.36f, 1.0f, 1f));
                shockMat.SetFloat("_GlowIntensity", 0.68f);
                shockMat.SetFloat("_Period", 3.5f);
                shockMat.SetFloat("_MinScale", 0.40f);
                shockMat.SetFloat("_MaxScale", 1.0f);
                EditorUtility.SetDirty(shockMat);
            }
            if (shockSp != null && shockMat != null)
            {
                GameObject shockObj = new GameObject("SouthDais_ShockwaveRing");
                shockObj.transform.SetParent(_daisGroupRef, false);
                shockObj.transform.position = SouthDaisPos;
                shockObj.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
                SpriteRenderer ssr = shockObj.AddComponent<SpriteRenderer>();
                ssr.sprite = shockSp;
                ssr.sharedMaterial = shockMat;
                ssr.color = Color.white;
                ssr.sortingLayerName = "Props_Low";
                ssr.sortingOrder = 5;
            }

            Sprite magicSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxMagicCirclePath);
            Material magicMat = GetOrCreateMap1DMaterial("Mat_MagicCircle_Map1D", "ThungLungVanMoc/2D/Map1D_MagicCircle");
            if (magicMat != null)
            {
                magicMat.SetColor("_TintColor", new Color(0.84f, 0.40f, 1.0f, 1f));
                magicMat.SetFloat("_GlowIntensity", 0.78f);
                magicMat.SetFloat("_RotSpeed", 0.22f);
                magicMat.SetFloat("_PulsePeriod", 4.4f);
                magicMat.SetFloat("_PulseAmp", 0.12f);
                EditorUtility.SetDirty(magicMat);
            }
            if (magicSp != null && magicMat != null)
            {
                GameObject magicObj = new GameObject("SouthDais_MagicCircle");
                magicObj.transform.SetParent(_daisGroupRef, false);
                magicObj.transform.position = SouthDaisPos;
                magicObj.transform.localScale = new Vector3(0.60f, 0.60f, 1f);
                SpriteRenderer msr = magicObj.AddComponent<SpriteRenderer>();
                msr.sprite = magicSp;
                msr.sharedMaterial = magicMat;
                msr.color = Color.white;
                msr.sortingLayerName = "Props_Low";
                msr.sortingOrder = 6;
            }

            Sprite pillarSp = AssetDatabase.LoadAssetAtPath<Sprite>(VfxPillarBeamPath);
            Material pillarMat = GetOrCreateMap1DMaterial("Mat_EnergyPillar_Map1D", "ThungLungVanMoc/2D/Map1D_EnergyPillar");
            if (pillarMat != null)
            {
                pillarMat.SetColor("_TintColor", new Color(0.76f, 0.30f, 1.0f, 1f));
                pillarMat.SetFloat("_Intensity", 0.22f);
                pillarMat.SetFloat("_ScrollSpeed", 0.24f);
                pillarMat.SetFloat("_PulsePeriod", 4.5f);
                EditorUtility.SetDirty(pillarMat);
            }
            if (pillarSp != null && pillarMat != null)
            {
                GameObject beamObj = new GameObject("SouthDais_EnergyPillar");
                beamObj.transform.SetParent(_daisGroupRef, false);
                beamObj.transform.position = SouthDaisPos + new Vector3(0f, -0.35f, 0f);
                beamObj.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
                SpriteRenderer bsr = beamObj.AddComponent<SpriteRenderer>();
                bsr.sprite = pillarSp;
                bsr.sharedMaterial = pillarMat;
                bsr.color = Color.white;
                bsr.sortingLayerName = "Props_Low";
                bsr.sortingOrder = 7;
            }
        }

        #endregion

        #region 03_Nature_And_Forest

        private static void BuildOuterRimCorruption(Transform parent)
        {
            Color crystalLightCol = new Color(0.82f, 0.34f, 1.0f, 1f);

            // 1. Corner seam masking & hero crystals framing the chamfered octagon
            Transform corners = CreateGroup(parent, "Corner_Seam_Masking_Clusters");

            PlaceCrystalCluster(corners, "Crystal_NW_Large", "crystal_1d_large", new Vector3( -9.55f,  7.25f, 0f), crystalLightCol, true,   6f, 1.00f, true);
            PlaceCrystalCluster(corners, "Crystal_NW_Med",   "crystal_1d_med",   new Vector3(-10.35f,  6.10f, 0f), crystalLightCol, false, 14f, 0.92f);
            PlaceSprite(corners, "Thorn_NW_Arch",  "thorn_1d_arch_128", new Vector3( -8.50f,  7.60f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rock_NW_Corner", "boulder_1d_slate_lg_64", new Vector3(-10.85f,  5.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rubble_NW_Outer","rubble_1d_blocks_64", new Vector3( -9.80f,  6.70f, 0f), "Props_Low", 4, false);

            PlaceCrystalCluster(corners, "Crystal_NE_Large", "crystal_1d_large", new Vector3( 10.55f,  7.25f, 0f), crystalLightCol, true,  -7f, 1.02f, true);
            PlaceCrystalCluster(corners, "Crystal_NE_Med",   "crystal_1d_med",   new Vector3( 11.35f,  6.10f, 0f), crystalLightCol, false,-15f, 0.90f);
            PlaceSprite(corners, "Thorn_NE_Arch",  "thorn_1d_arch_128", new Vector3(  9.50f,  7.60f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rock_NE_Corner", "boulder_1d_slate_lg_64", new Vector3( 11.85f,  5.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rubble_NE_Outer","rubble_1d_blocks_64", new Vector3( 10.80f,  6.70f, 0f), "Props_Low", 4, false);

            PlaceCrystalCluster(corners, "Crystal_SW_Large", "crystal_1d_large", new Vector3( -9.65f, -6.55f, 0f), crystalLightCol, true,  10f, 0.96f, true);
            PlaceCrystalCluster(corners, "Crystal_SW_Med",   "crystal_1d_med",   new Vector3(-10.40f, -5.65f, 0f), crystalLightCol, false, 16f, 0.86f);
            PlaceSprite(corners, "Thorn_SW_Arch",  "thorn_1d_arch_128", new Vector3( -8.50f, -7.05f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rock_SW_Corner", "boulder_1d_slate_lg_64", new Vector3(-10.95f, -4.85f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rubble_SW_Outer","rubble_1d_blocks_64", new Vector3(-10.00f, -6.10f, 0f), "Props_Low", 4, false);

            PlaceCrystalCluster(corners, "Crystal_SE_Large", "crystal_1d_large", new Vector3( 10.65f, -6.55f, 0f), crystalLightCol, true,  -9f, 0.98f, true);
            PlaceCrystalCluster(corners, "Crystal_SE_Med",   "crystal_1d_med",   new Vector3( 11.40f, -5.65f, 0f), crystalLightCol, false,-16f, 0.88f);
            PlaceSprite(corners, "Thorn_SE_Arch",  "thorn_1d_arch_128", new Vector3(  9.50f, -7.05f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rock_SE_Corner", "boulder_1d_slate_lg_64", new Vector3( 11.95f, -4.85f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rubble_SE_Outer","rubble_1d_blocks_64", new Vector3( 11.00f, -6.10f, 0f), "Props_Low", 4, false);

            // 2. Staggered outer cliff-lip overhangs, jagged slate boulders, leaning crystal shards & gnarled thorn bushes
            //    thoroughly breaking up N/W/E straight silhouettes (strictly outside parapet, ZERO blocking colliders!)
            Transform rimDetails = CreateGroup(parent, "Outer_Rim_Corruption");

            // North rim (staggered Y = 8.05..8.85 overhanging the jagged northern rock lip)
            PlaceSprite(rimDetails, "NorthRim_Boulder_FarL", "boulder_1d_slate_lg_64", new Vector3(-8.0f,  8.40f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Bush_L",       "bush_1d_thorn_64",       new Vector3(-7.0f,  8.15f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Roots_L",      "roots_1d_void_128",      new Vector3(-6.0f,  8.10f, 0f), "Props_Low", 3, false);
            PlaceCrystalCluster(rimDetails, "NorthRim_Crystal_L", "crystal_1d_med",    new Vector3(-5.4f,  8.25f, 0f), crystalLightCol, false, 11f, 0.94f, true);
            PlaceSprite(rimDetails, "NorthRim_Rock_L",       "boulder_1d_slate_sm_64", new Vector3(-4.2f,  8.50f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Rubble_L",     "rubble_1d_blocks_64",    new Vector3(-2.9f,  8.25f, 0f), "Props_Low", 4, false);
            PlaceSprite(rimDetails, "NorthRim_Bush_MidL",    "bush_1d_thorn_64",       new Vector3(-2.2f,  8.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Rock_MidR",    "boulder_1d_slate_lg_64", new Vector3( 3.2f,  8.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Rubble_R",     "rubble_1d_blocks_64",    new Vector3( 3.9f,  8.25f, 0f), "Props_Low", 4, false);
            PlaceSprite(rimDetails, "NorthRim_Rock_R",       "boulder_1d_slate_lg_64", new Vector3( 4.9f,  8.35f, 0f), "Y_Sorted", 0, false);
            PlaceCrystalCluster(rimDetails, "NorthRim_Crystal_R", "crystal_1d_large",  new Vector3( 6.4f,  8.25f, 0f), crystalLightCol, false,-10f, 0.96f, true);
            PlaceSprite(rimDetails, "NorthRim_Roots_R",      "roots_1d_void_128",      new Vector3( 7.6f,  8.15f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "NorthRim_Shroom_R",     "shroom_1d_violet_64",    new Vector3( 8.5f,  8.10f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Boulder_FarR", "boulder_1d_slate_sm_64", new Vector3( 9.2f,  8.35f, 0f), "Y_Sorted", 0, false);

            // West rim (staggered X = -11.45..-10.65 overhanging the jagged western rock ledge)
            PlaceSprite(rimDetails, "WestRim_Boulder_N",     "boulder_1d_slate_sm_64", new Vector3(-11.35f,  4.45f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "WestRim_Roots_Top",     "roots_1d_void_128",      new Vector3(-10.85f,  3.75f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "WestRim_Rock_Top",      "boulder_1d_slate_lg_64", new Vector3(-11.15f,  2.75f, 0f), "Y_Sorted", 0, false);
            PlaceCrystalCluster(rimDetails, "WestRim_Crystal_Mid", "crystal_1d_med",   new Vector3(-11.20f,  1.65f, 0f), crystalLightCol, false, 15f, 0.95f, true);
            PlaceSprite(rimDetails, "WestRim_Bush_Mid",      "bush_1d_thorn_64",       new Vector3(-11.05f,  0.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "WestRim_Boulder_Mid",   "boulder_1d_slate_lg_64", new Vector3(-11.38f, -0.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "WestRim_Roots_Low",     "roots_1d_void_128",      new Vector3(-10.95f, -1.55f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "WestRim_Rubble_Low",    "rubble_1d_blocks_64",    new Vector3(-11.05f, -2.55f, 0f), "Props_Low", 4, false);
            PlaceSprite(rimDetails, "WestRim_Reeds",         "reeds_1d_dead_64",       new Vector3(-10.95f, -3.35f, 0f), "Y_Sorted", 0, false);
            PlaceCrystalCluster(rimDetails, "WestRim_Crystal_Low", "crystal_1d_med",   new Vector3(-11.28f, -3.95f, 0f), crystalLightCol, false, 13f, 0.80f);
            PlaceSprite(rimDetails, "WestRim_Shroom",        "shroom_1d_violet_64",    new Vector3(-10.85f, -4.35f, 0f), "Y_Sorted", 0, false);

            // East rim (staggered X = 11.65..12.45 overhanging the jagged eastern rock ledge)
            PlaceSprite(rimDetails, "EastRim_Boulder_N",     "boulder_1d_slate_sm_64", new Vector3( 12.35f,  4.50f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "EastRim_Roots_Top",     "roots_1d_void_128",      new Vector3( 11.85f,  3.75f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "EastRim_Bush_Top",      "bush_1d_thorn_64",       new Vector3( 12.05f,  2.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "EastRim_Rock_Mid",      "boulder_1d_slate_lg_64", new Vector3( 12.15f,  1.45f, 0f), "Y_Sorted", 0, false);
            PlaceCrystalCluster(rimDetails, "EastRim_Crystal_Mid", "crystal_1d_med",   new Vector3( 12.22f,  0.45f, 0f), crystalLightCol, false,-15f, 0.96f, true);
            PlaceSprite(rimDetails, "EastRim_Boulder_Mid",   "boulder_1d_slate_lg_64", new Vector3( 12.38f, -0.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "EastRim_Roots_Low",     "roots_1d_void_128",      new Vector3( 11.95f, -1.55f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "EastRim_Rubble_Low",    "rubble_1d_blocks_64",    new Vector3( 12.05f, -2.55f, 0f), "Props_Low", 4, false);
            PlaceSprite(rimDetails, "EastRim_Reeds",         "reeds_1d_dead_64",       new Vector3( 11.95f, -3.35f, 0f), "Y_Sorted", 0, false);
            PlaceCrystalCluster(rimDetails, "EastRim_Crystal_Low", "crystal_1d_med",   new Vector3( 12.28f, -3.95f, 0f), crystalLightCol, false,-13f, 0.80f);
            PlaceSprite(rimDetails, "EastRim_Shroom",        "shroom_1d_violet_64",    new Vector3( 11.85f, -4.35f, 0f), "Y_Sorted", 0, false);

            // 3. Distant floating craggy rock monolith shards slowly bobbing in the abyss (zero cast shadow!)
            Transform shards = CreateGroup(parent, "Floating_Abyss_Shards");
            (string name, string sp, Vector3 pos, float scale, float amp, float spd, float phase)[] shardSpots =
            {
                ("Shard_NW_Lg", "shard_1d_float_lg", new Vector3(-14.6f,  6.2f, 0f), 1.00f, 0.24f, 0.48f, 0.0f),
                ("Shard_NE_Lg", "shard_1d_float_lg", new Vector3( 15.4f,  5.8f, 0f), 0.92f, 0.22f, 0.52f, 1.7f),
                ("Shard_W_Sm",  "shard_1d_float_sm", new Vector3(-15.0f, -1.4f, 0f), 0.88f, 0.18f, 0.60f, 2.9f),
                ("Shard_E_Sm",  "shard_1d_float_sm", new Vector3( 15.8f, -2.2f, 0f), 0.95f, 0.20f, 0.56f, 4.1f),
                ("Shard_SW_Lg", "shard_1d_float_lg", new Vector3(-13.8f, -8.8f, 0f), 0.86f, 0.25f, 0.44f, 5.2f),
                ("Shard_SE_Sm", "shard_1d_float_sm", new Vector3( 14.5f, -8.6f, 0f), 1.05f, 0.21f, 0.58f, 0.9f)
            };
            for (int i = 0; i < shardSpots.Length; i++)
            {
                var sh = shardSpots[i];
                GameObject go = PlaceSprite(shards, sh.name, sh.sp, sh.pos, "GroundDetail", 0, false);
                if (go == null) continue;
                go.transform.localScale = new Vector3(sh.scale, sh.scale, 1f);
                go.AddComponent<Map1DFloatingShard>().Configure(sh.amp, sh.spd, sh.phase);
            }
        }

        private static void PlaceCrystalCluster(
            Transform parent, string name, string spriteName, Vector3 pos,
            Color lightColor, bool addPointLight, float zTiltDeg = 0f, float scale = 1.0f, bool emitSparks = false)
        {
            GameObject go = PlaceSprite(parent, name, spriteName, pos, "Y_Sorted", 0, false);
            if (go == null) return;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, zTiltDeg);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            if (emitSparks)
            {
                _sparkCrystalTransformsRef.Add(go.transform);
            }
            if (addPointLight)
            {
                _heroCrystalTransformsRef.Add(go.transform);
                CreatePointLight(go.transform, name + "_Light2D", new Vector3(0f, 0.65f, 0f),
                    lightColor, 0.32f, 0.25f, 2.75f, 0.74f, true, 0.03f, 0.05f, 0.42f);
            }
        }

        #endregion

        #region 04_CombatYard_Props

        private static void BuildPerimeterCombatDetails(Transform parent)
        {
            // Keep central combat floor 100% open & readable; sparse corner roots/rubble only
            Transform decor = CreateGroup(parent, "Inner_Perimeter_Decor");
            PlaceSprite(decor, "InnerRoots_NW",  "roots_1d_void_128",   new Vector3(-6.4f,  4.4f, 0f), "GroundDetail", 2, false);
            PlaceSprite(decor, "InnerRoots_SW",  "roots_1d_void_128",   new Vector3(-6.8f, -4.6f, 0f), "GroundDetail", 2, false);
            PlaceSprite(decor, "InnerRoots_SE",  "roots_1d_void_128",   new Vector3( 7.4f, -4.6f, 0f), "GroundDetail", 2, false);
            PlaceSprite(decor, "InnerRubble_NW", "rubble_1d_blocks_64", new Vector3(-7.0f,  5.2f, 0f), "Props_Low", 4, false);
            PlaceSprite(decor, "InnerRubble_NE", "rubble_1d_blocks_64", new Vector3( 8.0f,  5.1f, 0f), "Props_Low", 4, false);
            PlaceSprite(decor, "InnerShroom_SW", "shroom_1d_violet_64", new Vector3(-8.2f, -5.2f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(decor, "InnerShroom_SE", "shroom_1d_violet_64", new Vector3( 9.2f, -5.2f, 0f), "Y_Sorted", 0, false);
        }

        #endregion

        #region 05_Canopy_And_Shadows

        private static MapShadowPreset CreateUpgradedMap1DShadowPreset()
        {
            // Dedicated 148 deg down-right shadow preset matching upgraded Map 1A - 1C
            // WITHOUT modifying shared MapShadowBuilderHelper.cs!
            return new MapShadowPreset
            {
                Id = "Map1D_Upgraded",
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
                HasNorthCliffPlateau = false
            };
        }

        private static MapShadowController BuildShadowsAndRimVeil(Transform parent, MapShadowPreset preset)
        {
            Material castMat = GetOrCreateMap1DMaterial("Mat_CastShadow_Map1D", "ThungLungVanMoc/2D/PixelProjectedShadow");
            Material contactStripMat = GetOrCreateMap1DMaterial("Mat_ContactStrip_Map1D", "ThungLungVanMoc/2D/SoftMultiplyContactShadow");
            Material contactRadialMat = GetOrCreateMap1DMaterial("Mat_ContactRadial_Map1D", "ThungLungVanMoc/2D/SoftMultiplyContactShadow");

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

            _sprites.TryGetValue("shadow_cliff_edge_h", out Sprite wallShadowSp);
            _sprites.TryGetValue("shadow_prop_soft_32", out Sprite propShadowSp);
            Transform shadows = CreateGroup(parent, "Subtle_Grounding_Shadows");

            if (wallShadowSp != null && contactStripMat != null)
            {
                MapShadowBuilderHelper.PlaceContactStrip(shadows, "ArenaWallContact_North", wallShadowSp, contactStripMat, -9f, 9f, 7.0f, 0.58f);
            }
            if (propShadowSp != null && contactRadialMat != null)
            {
                MapShadowBuilderHelper.PlaceContactRadial(shadows, "NorthShrine_ContactAO", propShadowSp, contactRadialMat,
                    NorthShrinePos + new Vector3(0.0f, 0.12f, 0f), new Vector2(5.2f, 1.45f), 0.78f, "GroundDetail", 3);
                MapShadowBuilderHelper.PlaceContactRadial(shadows, "SouthDais_ContactAO", propShadowSp, contactRadialMat,
                    SouthDaisPos + new Vector3(0.0f, -0.22f, 0f), new Vector2(3.8f, 2.75f), 0.68f, "GroundDetail", 3);
                MapShadowBuilderHelper.PlaceContactRadial(shadows, "Boss_ContactAO", propShadowSp, contactRadialMat,
                    BossSpawnPos + new Vector3(0.05f, 0.05f, 0f), new Vector2(2.35f, 1.10f), 0.72f, "GroundDetail", 3);
            }

            // Slow moving outer-rim cloud shadows keeping combat center crystal clear
            Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteOverlayPath);
            Material rimCloudMat = GetOrCreateMap1DMaterial("Mat_RimCloudShadow_Map1D", "ThungLungVanMoc/2D/Map1D_RimCloudShadow");
            if (rimCloudMat != null && whiteSp != null)
            {
                rimCloudMat.SetColor("_VeilColor", new Color(0.30f, 0.22f, 0.42f, 1f));
                rimCloudMat.SetFloat("_VeilOpacity", 0.42f);
                rimCloudMat.SetFloat("_NoiseScale", 0.092f);
                rimCloudMat.SetVector("_DriftSpeed", new Vector4(0.20f, 0.06f, 0f, 0f));
                rimCloudMat.SetVector("_ArenaCenter", new Vector4(ArenaCenterPos.x, ArenaCenterPos.y, 0f, 0f));
                EditorUtility.SetDirty(rimCloudMat);

                GameObject veilObj = new GameObject("Map1D_Rim_Cloud_Shadows");
                veilObj.transform.SetParent(parent, false);
                veilObj.transform.position = AbyssPos;
                veilObj.transform.localScale = new Vector3(36f, 28f, 1f);
                SpriteRenderer sr = veilObj.AddComponent<SpriteRenderer>();
                sr.sprite = whiteSp;
                sr.sharedMaterial = rimCloudMat;
                sr.color = Color.white;
                sr.sortingLayerName = "Canopy";
                sr.sortingOrder = 10;
            }

            return ctrl;
        }

        /// <summary>
        /// Anchors every standing Y_Sorted prop's SortingGroup at its exact opaque bottom ground contact line
        /// (matching Player_Aren's SortingGroup on Y_Sorted Order 0), skipping transparent bottom padding.
        /// Moves the base SpriteRenderer to a _Visual child offset down by -opaMinY while shifting existing
        /// children (SoulFlame, PointLight2D) and Collider2D offsets down so visuals &amp; physics stay pixel-identical.
        /// ProjectedSpriteShadow then attaches _CastShadow_&lt;owner&gt; OUTSIDE the SortingGroup on GroundDetail Order 4.
        /// </summary>
        private static int ApplyExactYSortAnchors(params Transform[] groups)
        {
            Dictionary<Texture2D, Texture2D> readableCopies = new Dictionary<Texture2D, Texture2D>();
            Dictionary<Sprite, float> minYCache = new Dictionary<Sprite, float>();
            int anchored = 0;

            try
            {
                for (int g = 0; g < groups.Length; g++)
                {
                    if (groups[g] == null) continue;
                    SpriteRenderer[] srs = groups[g].GetComponentsInChildren<SpriteRenderer>(true);
                    for (int i = 0; i < srs.Length; i++)
                    {
                        SpriteRenderer sr = srs[i];
                        if (sr == null || sr.sprite == null) continue;
                        if (!string.Equals(sr.sortingLayerName, "Y_Sorted", StringComparison.Ordinal)) continue;
                        string goName = sr.gameObject.name;
                        if (goName == "_Visual" || goName == "SoulFlame" || goName.StartsWith("_CastShadow", StringComparison.Ordinal)) continue;
                        if (sr.GetComponentInParent<SortingGroup>() != null) continue;

                        Sprite sp = sr.sprite;
                        string sn = sp.name.ToLowerInvariant();
                        if (sn.StartsWith("dais_1d_", StringComparison.Ordinal) ||
                            sn.StartsWith("roots_1d_", StringComparison.Ordinal) ||
                            sn.StartsWith("rubble_1d_", StringComparison.Ordinal) ||
                            sn.StartsWith("shard_1d_", StringComparison.Ordinal) ||
                            sn.StartsWith("vfx_1d_", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        float opaMinY = GetSpriteOpaqueBottomOffsetY(sp, readableCopies, minYCache);
                        GameObject root = sr.gameObject;
                        int oldOrder = sr.sortingOrder;

                        GameObject vis = new GameObject("_Visual");
                        SpriteRenderer visSr = vis.AddComponent<SpriteRenderer>();
                        visSr.sprite = sp;
                        visSr.color = sr.color;
                        visSr.flipX = sr.flipX;
                        visSr.flipY = sr.flipY;
                        visSr.sharedMaterial = sr.sharedMaterial;
                        visSr.sortingLayerName = "Y_Sorted";
                        visSr.sortingOrder = oldOrder;
                        visSr.spriteSortPoint = SpriteSortPoint.Pivot;

                        UnityEngine.Object.DestroyImmediate(sr);

                        for (int c = 0; c < root.transform.childCount; c++)
                        {
                            Transform ch = root.transform.GetChild(c);
                            ch.localPosition = new Vector3(ch.localPosition.x, ch.localPosition.y - opaMinY, ch.localPosition.z);
                        }

                        foreach (BoxCollider2D bc in root.GetComponents<BoxCollider2D>())
                            bc.offset = new Vector2(bc.offset.x, bc.offset.y - opaMinY);
                        foreach (CircleCollider2D cc in root.GetComponents<CircleCollider2D>())
                            cc.offset = new Vector2(cc.offset.x, cc.offset.y - opaMinY);

                        // Move root anchor UP along its local up vector (handles tilted crystals cleanly!)
                        if (opaMinY > 0.001f)
                        {
                            root.transform.position += root.transform.up * opaMinY;
                        }

                        vis.transform.SetParent(root.transform, false);
                        vis.transform.localPosition = new Vector3(0f, -opaMinY, 0f);
                        vis.transform.localRotation = Quaternion.identity;
                        vis.transform.localScale = Vector3.one;

                        SortingGroup sg = root.GetComponent<SortingGroup>();
                        if (sg == null) sg = root.AddComponent<SortingGroup>();
                        sg.sortingLayerName = "Y_Sorted";
                        sg.sortingOrder = oldOrder;
                        anchored++;
                    }
                }
            }
            finally
            {
                foreach (Texture2D tmp in readableCopies.Values)
                    if (tmp != null) UnityEngine.Object.DestroyImmediate(tmp);
            }

            return anchored;
        }

        private static float GetSpriteOpaqueBottomOffsetY(Sprite sp, Dictionary<Texture2D, Texture2D> readableCopies, Dictionary<Sprite, float> cache)
        {
            if (cache.TryGetValue(sp, out float cached)) return cached;

            Texture2D src = sp.texture;
            if (src == null) return 0f;
            if (!readableCopies.TryGetValue(src, out Texture2D readable))
            {
                string path = AssetDatabase.GetAssetPath(src);
                if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) return 0f;
                byte[] bytes = System.IO.File.ReadAllBytes(path);
                readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!readable.LoadImage(bytes))
                {
                    UnityEngine.Object.DestroyImmediate(readable);
                    return 0f;
                }
                readable.hideFlags = HideFlags.HideAndDontSave;
                readableCopies[src] = readable;
            }

            Rect r = sp.textureRect;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(r.x), 0, readable.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(r.x + r.width), 0, readable.width);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(r.y), 0, readable.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(r.y + r.height), 0, readable.height);
            Color32[] pixels = readable.GetPixels32();
            int texW = readable.width;
            int solidRow = -1;
            for (int y = y0; y < y1; y++)
            {
                int rowBase = y * texW;
                for (int x = x0; x < x1; x++)
                {
                    if (pixels[rowBase + x].a >= 165)
                    {
                        solidRow = y - y0;
                        break;
                    }
                }
                if (solidRow >= 0) break;
            }

            float offset = solidRow > 0 ? solidRow / sp.pixelsPerUnit : 0f;
            cache[sp] = offset;
            return offset;
        }

        private static void CleanupCastShadowsAndContactAO(Transform grp02, Transform grp03, Transform grp04, Transform grp07)
        {
            Transform[] roots = { grp02, grp03, grp04, grp07 };
            for (int r = 0; r < roots.Length; r++)
            {
                SpriteRenderer[] srs = roots[r].GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < srs.Length; i++)
                {
                    SpriteRenderer sr = srs[i];
                    if (sr == null || sr.sprite == null) continue;
                    string sn = sr.sprite.name.ToLowerInvariant();
                    ProjectedSpriteShadow pss = sr.GetComponent<ProjectedSpriteShadow>();
                    if (pss == null) continue;

                    // Strip cast shadows from flat teleport dais, floating shards, void roots, flat rubble, AND any VFX overlays!
                    string goName = sr.gameObject.name;
                    if (sn.StartsWith("dais_1d_", StringComparison.Ordinal) ||
                        sn.StartsWith("shard_1d_", StringComparison.Ordinal) ||
                        sn.StartsWith("roots_1d_", StringComparison.Ordinal) ||
                        sn.StartsWith("rubble_1d_", StringComparison.Ordinal) ||
                        sn.StartsWith("vfx_1d_", StringComparison.Ordinal) ||
                        goName.StartsWith("SouthDais_", StringComparison.Ordinal) ||
                        goName.StartsWith("VFX_", StringComparison.Ordinal) ||
                        goName.Contains("Halo") ||
                        goName.Contains("Flame"))
                    {
                        Transform sc = sr.transform.Find("_CastShadow");
                        if (sc != null) UnityEngine.Object.DestroyImmediate(sc.gameObject);
                        if (sr.transform.parent != null)
                        {
                            Transform sib = sr.transform.parent.Find($"_CastShadow_{sr.transform.parent.name}");
                            if (sib != null) UnityEngine.Object.DestroyImmediate(sib.gameObject);
                            if (sr.transform.parent.parent != null)
                            {
                                Transform pSib = sr.transform.parent.parent.Find($"_CastShadow_{sr.transform.parent.name}");
                                if (pSib != null) UnityEngine.Object.DestroyImmediate(pSib.gameObject);
                            }
                        }
                        UnityEngine.Object.DestroyImmediate(pss);
                    }
                    else if (sn.StartsWith("shrine_1d_", StringComparison.Ordinal))
                    {
                        SerializedObject so = new SerializedObject(pss);
                        SerializedProperty op = so.FindProperty("shadowOpacity");
                        if (op != null)
                        {
                            op.floatValue = 0.55f;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            pss.RefreshProperties(force: true);
                        }
                    }
                    else if (sr.transform.position.x > 11.4f)
                    {
                        SerializedObject so = new SerializedObject(pss);
                        SerializedProperty op = so.FindProperty("shadowOpacity");
                        if (op != null)
                        {
                            op.floatValue = 0.30f;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            pss.RefreshProperties(force: true);
                        }
                    }
                }
            }
        }

        #endregion

        #region 06_Atmosphere_And_VoidFog

        private static void BuildAbyssalFogAndParticles(Transform parent)
        {
            // 1. Primary billowing chasm mist around all 4 floating cliff rims (center stays crystal clear!)
            Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteOverlayPath);
            Material fogMat = GetOrCreateMap1DMaterial("Mat_ChasmFogOverlay_Map1D", "ThungLungVanMoc/2D/Map1D_ChasmFogOverlay");
            if (fogMat != null && whiteSp != null)
            {
                fogMat.SetColor("_FogColor", new Color(0.28f, 0.16f, 0.42f, 1f));
                fogMat.SetColor("_HorizonAccent", new Color(0.16f, 0.30f, 0.48f, 1f));
                fogMat.SetFloat("_MaxAlpha", 0.56f);
                fogMat.SetFloat("_NoiseScale", 0.115f);
                fogMat.SetVector("_DriftSpeed", new Vector4(0.22f, 0.16f, 0f, 0f));
                fogMat.SetVector("_ArenaHalfSize", new Vector4(10.3f, 6.95f, 0f, 0f));
                fogMat.SetVector("_ArenaCenter", new Vector4(ArenaCenterPos.x, ArenaCenterPos.y, 0f, 0f));
                fogMat.SetFloat("_SouthBoost", 0.96f);
                fogMat.SetFloat("_SideBoost", 0.65f);
                EditorUtility.SetDirty(fogMat);

                GameObject fogObj = new GameObject("Map1D_Chasm_Fog_Overlay");
                fogObj.transform.SetParent(parent, false);
                fogObj.transform.position = AbyssPos;
                fogObj.transform.localScale = new Vector3(36f, 28f, 1f);
                SpriteRenderer fsr = fogObj.AddComponent<SpriteRenderer>();
                fsr.sprite = whiteSp;
                fsr.sharedMaterial = fogMat;
                fsr.color = Color.white;
                fsr.sortingLayerName = "Canopy";
                fsr.sortingOrder = 8;
            }

            // 1b. Secondary layered rising cool-indigo/plum chasm mist ribbons hugging South cliff & side ledges
            Material ribbonMat = GetOrCreateMap1DMaterial("Mat_ChasmMistRibbons_Map1D", "ThungLungVanMoc/2D/Map1D_ChasmFogOverlay");
            if (ribbonMat != null && whiteSp != null)
            {
                ribbonMat.SetColor("_FogColor", new Color(0.20f, 0.13f, 0.36f, 1f));
                ribbonMat.SetColor("_HorizonAccent", new Color(0.22f, 0.38f, 0.56f, 1f));
                ribbonMat.SetFloat("_MaxAlpha", 0.38f);
                ribbonMat.SetFloat("_NoiseScale", 0.175f);
                ribbonMat.SetVector("_DriftSpeed", new Vector4(-0.18f, 0.28f, 0f, 0f));
                ribbonMat.SetVector("_ArenaHalfSize", new Vector4(10.6f, 7.15f, 0f, 0f));
                ribbonMat.SetVector("_ArenaCenter", new Vector4(ArenaCenterPos.x, ArenaCenterPos.y, 0f, 0f));
                ribbonMat.SetFloat("_SouthBoost", 1.10f);
                ribbonMat.SetFloat("_SideBoost", 0.72f);
                EditorUtility.SetDirty(ribbonMat);

                GameObject ribObj = new GameObject("Map1D_Chasm_Mist_Ribbons");
                ribObj.transform.SetParent(parent, false);
                ribObj.transform.position = AbyssPos;
                ribObj.transform.localScale = new Vector3(36f, 28f, 1f);
                SpriteRenderer rsr = ribObj.AddComponent<SpriteRenderer>();
                rsr.sprite = whiteSp;
                rsr.sharedMaterial = ribbonMat;
                rsr.color = Color.white;
                rsr.sortingLayerName = "Canopy";
                rsr.sortingOrder = 9;
            }

            // 2. ArenaAmbientParticlesFX wiring all 19 particle systems (strictly TwoConstants on all 9 velocity axes!)
            Texture2D fxTex = AssetDatabase.LoadAssetAtPath<Texture2D>(VfxParticlesPath);
            Material alphaMat = GetOrCreateSpriteParticleMaterial("Mat_ParticlesAlpha_Map1D", fxTex);
            Material addMat = GetOrCreateAdditiveParticleMaterial("Mat_ParticlesAdd_Map1D", fxTex);

            GameObject fxHost = new GameObject("Arena_Ambient_FX");
            fxHost.transform.SetParent(parent, false);
            ArenaAmbientParticlesFX fx = fxHost.AddComponent<ArenaAmbientParticlesFX>();

            ParticleSystem chasmEmbers = CreateParticleChild(fxHost.transform, "PS_ChasmEmbers", addMat, "AtmosphereFX", 6);
            ParticleSystem chasmWispsW = CreateParticleChild(fxHost.transform, "PS_ChasmWisps_West", addMat, "AtmosphereFX", 7);
            ParticleSystem chasmWispsE = CreateParticleChild(fxHost.transform, "PS_ChasmWisps_East", addMat, "AtmosphereFX", 7);
            ParticleSystem ambientSpores = CreateParticleChild(fxHost.transform, "PS_AmbientSpores", addMat, "AtmosphereFX", 9);
            ParticleSystem ambientAsh = CreateParticleChild(fxHost.transform, "PS_AmbientAsh", alphaMat, "AtmosphereFX", 8);
            // Keep South Dais sparks strictly BELOW Player_Aren on Props_Low Order 7!
            ParticleSystem daisSparks = CreateParticleChild(fxHost.transform, "PS_SouthDaisSparks", addMat, "Props_Low", 7);

            // Parent prop-owned wisps/embers/sparks INSIDE each prop's Y_Sorted SortingGroup (Order 2)
            // so child VFX flip dynamically behind/in front of Player_Aren together with the stone base & flame!
            Transform shrineParent = _northShrineObjRef != null ? _northShrineObjRef.transform : fxHost.transform;
            string shrineLayer = _northShrineObjRef != null ? "Y_Sorted" : "AtmosphereFX";
            int shrineOrder = _northShrineObjRef != null ? 2 : 10;
            ParticleSystem shrineWisps = CreateParticleChild(shrineParent, "PS_NorthShrineWisps", addMat, shrineLayer, shrineOrder);

            ParticleSystem[] bEmbers = new ParticleSystem[BrazierPositions.Length];
            for (int i = 0; i < BrazierPositions.Length; i++)
            {
                bool hasB = i < _brazierTransformsRef.Count && _brazierTransformsRef[i] != null;
                bEmbers[i] = CreateParticleChild(
                    hasB ? _brazierTransformsRef[i] : fxHost.transform,
                    $"PS_BrazierEmbers_{i}", addMat, hasB ? "Y_Sorted" : "AtmosphereFX", hasB ? 2 : 9);
            }

            ParticleSystem[] cSparks = new ParticleSystem[CrystalSparkPositions.Length];
            for (int i = 0; i < CrystalSparkPositions.Length; i++)
            {
                bool hasC = i < _sparkCrystalTransformsRef.Count && _sparkCrystalTransformsRef[i] != null;
                cSparks[i] = CreateParticleChild(
                    hasC ? _sparkCrystalTransformsRef[i] : fxHost.transform,
                    $"PS_CrystalSparks_{i}", addMat, hasC ? "Y_Sorted" : "AtmosphereFX", hasC ? 2 : 9);
            }

            fx.ConfigureAll(
                chasmEmbers, chasmWispsW, chasmWispsE,
                ambientSpores, ambientAsh,
                daisSparks, SouthDaisPos,
                shrineWisps, NorthShrinePos + new Vector3(0f, 0.30f, 0f),
                bEmbers, BrazierPositions,
                cSparks, CrystalSparkPositions);
        }

        private static ParticleSystem CreateParticleChild(Transform parent, string name, Material mat, string sortingLayer, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.sortingLayerName = sortingLayer;
                r.sortingOrder = sortingOrder;
                r.renderMode = ParticleSystemRenderMode.Billboard;
            }
            return ps;
        }

        #endregion

        #region 07_Interactables_And_Spawns

        private static void BuildBossSpawnsAndTriggers(Transform parent)
        {
            // 1. Exact return/entry player spawn facing North toward Boss
            Transform spawns = CreateGroup(parent, "Player_Spawns");
            CreateMarker(spawns, "Spawn_FromMap1C", PlayerSpawnPos);

            // 2. Boss Guardian (ACTIVE, scale 1.5x, aura light 0.42) + Boss_Guardian_Spawn marker
            Transform bossEncounter = CreateGroup(parent, "Boss_Encounter");
            GameObject bossInstance = null;

            GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.BossGuardianPrefabPath);
            if (bossPrefab != null)
            {
                bossInstance = PrefabUtility.InstantiatePrefab(bossPrefab, bossEncounter) as GameObject;
                if (bossInstance != null)
                {
                    bossInstance.name = "Boss_Guardian";
                    bossInstance.transform.position = BossSpawnPos;
                    bossInstance.transform.localScale = new Vector3(1.5f, 1.5f, 1.0f);
                    bossInstance.SetActive(true);

                    CreatePointLight(bossInstance.transform, "Boss_Aura_PointLight2D", new Vector3(0f, 0.5f, 0f),
                        new Color(180f / 255f, 108f / 255f, 255f / 255f, 1f), 0.42f, 0.35f, 3.0f, 0.70f, true, 0.04f, 0.08f, 0.52f);

                    RpgEnemyController bossCtrl = bossInstance.GetComponent<RpgEnemyController>();
                    if (bossCtrl == null) bossCtrl = bossInstance.AddComponent<RpgEnemyController>();
                    bossCtrl.ConfigurePreset(250, 2.2f, 8.5f, 2.15f, 24, true);
                    bossCtrl.ConfigureArchetype(EnemyArchetype.BossGuardian, playSpawnRift: false, destroyWhenDead: false);
                }
            }
            else
            {
                Debug.LogWarning($"[BuildMap1DEditor] Missing Boss prefab: {PixelArtSetupTool.BossGuardianPrefabPath}");
            }

            GameObject bossSpawnObj = CreateMarker(bossEncounter, "Boss_Guardian_Spawn", BossSpawnPos);
            BossGuardianSpawnMarker spawnMarker = bossSpawnObj.AddComponent<BossGuardianSpawnMarker>();
            spawnMarker.bossGuardianInstance = bossInstance;

            // 3. Boss_Arena_Trigger
            Transform triggers = CreateGroup(parent, "Combat_Triggers");
            CreateTriggerZone(triggers, "Boss_Arena_Trigger", new Vector3(0.5f, -1.1f, 0f), new Vector2(10.0f, 2.4f));

            // 4. Portal_To_Map1C (tightened trigger, explicit [E] exit, offset Spawn_FromMap1D -> zero ping-pong loop!)
            Transform portals = CreateGroup(parent, "Scene_Portals");
            GameObject portalTo1C = CreateTriggerZone(portals, "Portal_To_Map1C", SouthDaisPos, new Vector2(1.8f, 1.4f));
            portalTo1C.AddComponent<ScenePortalTrigger>().Configure("Map1C_TempleGate", "Spawn_FromMap1D", requireSword: false, useInteractPrompt: true, promptLabel: "[E] Về Cổng Đền");
        }

        #endregion

        #region Helpers

        private static Dictionary<string, Sprite> LoadAllSprites()
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            LoadSpritesFromSheet(LandmarksSheetPath, map);
            LoadSpritesFromSheet(VfxBrazierFlamePath, map);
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

        private static Sprite GetSprite(string spriteName)
        {
            if (_sprites.TryGetValue(spriteName, out Sprite sp) && sp != null) return sp;
            _missingSprites.Add(spriteName);
            return null;
        }

        private static Material GetOrCreateMap1DMaterial(string matName, string shaderName)
        {
            EnsureFolderPath(UpgradedMatFolder);
            string path = $"{UpgradedMatFolder}/{matName}.mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[BuildMap1DEditor] Shader not found: {shaderName}");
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

        private static Material CreateGlowHaloMaterial(string matName, Color tint, float intensity)
        {
            Material mat = GetOrCreateMap1DMaterial(matName, "ThungLungVanMoc/2D/Map1D_FissurePulse");
            if (mat != null)
            {
                mat.SetColor("_TintColor", tint);
                mat.SetFloat("_BaseIntensity", intensity);
                mat.SetFloat("_PulseAmp", intensity * 0.25f);
                mat.SetFloat("_PulsePeriod", 4.6f);
                EditorUtility.SetDirty(mat);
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

        private static Material GetOrCreateAdditiveParticleMaterial(string matName, Texture2D tex)
        {
            Material mat = GetOrCreateMap1DMaterial(matName, "ThungLungVanMoc/2D/Map1D_AdditiveParticle");
            if (mat != null && tex != null)
            {
                mat.SetTexture("_MainTex", tex);
                mat.SetFloat("_HdrGain", 1.24f);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static void SpawnGlowHalo(Transform parent, string name, Sprite glowSp, Material mat, Vector3 worldPos, Vector2 scale, string sortingLayer, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = glowSp;
            sr.sharedMaterial = mat;
            sr.color = Color.white;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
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
