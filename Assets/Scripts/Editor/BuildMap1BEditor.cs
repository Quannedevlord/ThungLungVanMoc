using System;
using System.Collections.Generic;
using System.IO;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.MiniBoss;
using ThungLungVanMoc.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Unity 6.3 LTS Scene Builder for upgraded Map 1B - Enchanted Sword Glade
    /// (Assets/Scenes/Map1B_SwordGlade.unity).
    /// - Uses dedicated seamless 64px pixel-art assets in Assets/Sprites/Environment/Chapter1/Map1B_Upgraded/
    /// - Reuses Map 1A pines, FX overlays, cloud/sun shaders, shadow controller, and leaf dropper READ-ONLY.
    /// - Preserves 100% of gameplay layout, 7-group Hierarchy, colliders, portals, SwordAltarInteractable,
    ///   and all 5 tutorial monster prefabs (3 Forest Slimes + 2 Corrupted Wolves).
    /// Menu: ThungLungVanMoc/3. Build Map 1B (Sword Glade)
    /// </summary>
    public static class BuildMap1BEditor
    {
        private const string ScenePath = "Assets/Scenes/Map1B_SwordGlade.unity";
        private const string UpgradedArtFolder = "Assets/Sprites/Environment/Chapter1/Map1B_Upgraded";
        private const string UpgradedMatFolder = "Assets/Materials/Map1B_Upgraded";
        private const string TilesFolder1B = "Assets/Tilemaps/MocKheSwordGlade64";

        // Dedicated Map 1B upgraded PNGs (generated pixel-exact at PPU = 64, Point, Uncompressed)
        private const string GroundCanvasPath = UpgradedArtFolder + "/map1b_ground_canvas_64px.png";
        private const string CliffStripPath   = UpgradedArtFolder + "/map1b_cliff_strip_64px.png";
        private const string FenceSheetPath   = UpgradedArtFolder + "/map1b_fence_64px.png";
        private const string ShrineSheetPath  = UpgradedArtFolder + "/map1b_shrine_64px.png";
        private const string NatureSheetPath  = UpgradedArtFolder + "/map1b_nature_props_64px.png";
        private const string FxLeavesPath     = UpgradedArtFolder + "/map1b_fx_leaves_32px.png";
        private const string FxWispsPath      = UpgradedArtFolder + "/map1b_fx_wisps_32px.png";

        // Read-only shared assets (NEVER re-imported or modified!)
        private const string Map1APineExtrasPath = "Assets/Sprites/Environment/Chapter1/map1a_pine_extras_64px.png";
        private const string WhiteOverlayPath    = "Assets/Sprites/Environment/EnvironmentFX/fx_white_4x4.png";
        private static readonly string[] FxSheetPaths =
        {
            "Assets/Sprites/Environment/EnvironmentFX/atmosphere_animated_fx_32px.png",
            "Assets/Sprites/Environment/EnvironmentFX/atmosphere_canopy_overlays_32px.png"
        };

        // Map world bounds: 36 x 26 tiles (X = -18..17 -> world -18..+18, Y = -13..12 -> world -13..+13)
        private const int MinX = -18;
        private const int MaxX = 17;
        private const int MinY = -13;
        private const int MaxY = 12;

        private static readonly Vector3 AltarWorldPos = new Vector3(8.5f, 2.25f, 0f);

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

        private static SpriteRenderer _altarRendererRef;
        private static GameObject _altarGlowAuraRef;
        private static Animator _altarVfxAnimatorRef;
        private static Light2D _altarPointLightRef;
        private static SwordAltarInteractable _altarInteractableRef;

        [MenuItem("ThungLungVanMoc/3. Build Map 1B (Sword Glade)", priority = 3)]
        public static void BuildMap1B()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Importing & slicing upgraded Map 1B 64px assets...", 0.10f);
                EnsureFolderPath(UpgradedMatFolder);
                EnsureFolderPath("Assets/Scenes");
                EnsureMap1BUpgradedAssetsImportedAndSliced();

                _sprites = LoadAllSprites();
                _missingSprites = new HashSet<string>(StringComparer.Ordinal);
                _altarRendererRef = null;
                _altarGlowAuraRef = null;
                _altarVfxAnimatorRef = null;
                _altarPointLightRef = null;
                _altarInteractableRef = null;

                bool prefabsMissing =
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.SlimePrefabPath) == null ||
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.WolfPrefabPath) == null ||
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.SwordPullVfxPrefabPath) == null;

                if (prefabsMissing)
                {
                    Debug.LogWarning("[BuildMap1BEditor] Missing one or more Chapter 1 monster/VFX prefabs; skipping PixelArtSetupTool auto-run per project guardrails.");
                }

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Creating scene & enchanted glade lighting...", 0.22f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                SetupCameraAndLighting();

                // Exact 7-group Hierarchy convention
                GameObject grp01 = new GameObject("01_Grid_And_Tilemaps");
                GameObject grp02 = new GameObject("02_Buildings_And_Structures");
                GameObject grp03 = new GameObject("03_Nature_And_Forest");
                GameObject grp04 = new GameObject("04_CombatYard_Props");
                GameObject grp05 = new GameObject("05_Canopy_And_Shadows");
                GameObject grp06 = new GameObject("06_Atmosphere_And_VoidFog");
                GameObject grp07 = new GameObject("07_Interactables_And_Spawns");

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Placing seamless meadow ground, sculpted cliffs & collision...", 0.36f);
                BuildTerrainAndCliffColliders(grp01.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Building Ancient Sword Altar dais, monoliths & mossy fences...", 0.50f);
                BuildShrineAndCliffFences(grp02.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Planting dense pine/oak/birch forest borders & understory...", 0.64f);
                BuildLushGladeForestAndNature(grp03.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Placing tutorial Forest Slimes & Corrupted Wolves...", 0.74f);
                BuildCombatTutorialMonsters(grp04.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Anchoring Y-Sort baselines & configuring 148° cast shadows...", 0.84f);
                ApplyExactYSortAnchors(grp02.transform, grp03.transform);
                MapShadowController shadowCtrl = BuildShadowsAndSkyAtmosphere(grp05.transform);
                MapShadowPreset preset1BUpgraded = CreateUpgradedMap1BShadowPreset();
                int castShadowCount = MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, preset1BUpgraded);
                ApplyMap1BMaterialsPostPass(grp02.transform, grp03.transform, grp04.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Wiring Sword Altar interactable, spawns & portals...", 0.91f);
                BuildInteractablesAndSpawns(grp07.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Adding mystic cyan aura, cloud rays, falling leaves & pollen wisps...", 0.96f);
                BuildAtmosphereFX(grp06.transform);

                // Global 4-period Day/Night Time-of-Day system + Chapter 1 Audio System
                GameObject timeSysGo = new GameObject("Game_TimeOfDay_System");
                timeSysGo.AddComponent<GameTimeOfDayManager>();
                timeSysGo.AddComponent<TimeOfDayHud>();
                Chapter1AudioSetupEditor.AttachAudioSystemToActiveScene();

                // Chain upgraded 5-stage Map 1B Sword Glade trial, ruined/purified shrine, collider tightening & controller wiring
                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Applying upgraded 5-stage Sword Glade trial & ruined/purified shrine...", 0.98f);
                Map1BSwordGladeSetupEditor.SyncAssetLibrary(logResult: true);
                Map1BSwordGladeSetupEditor.ApplySurgicalUpgradeToActiveScene(scene);

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    Debug.Log($"[BuildMap1BEditor] Upgraded Map 1B built & saved at: {ScenePath} | Cast shadows: {castShadowCount}");
                }
                else
                {
                    Debug.LogError($"[BuildMap1BEditor] Failed to save scene: {ScenePath}");
                }

                if (_missingSprites.Count > 0)
                {
                    Debug.LogWarning("[BuildMap1BEditor] Missing sprites: " + string.Join(", ", _missingSprites));
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        #region Asset Import & Slicing (Unity 6 ISpriteEditorDataProvider)

        private static void EnsureMap1BUpgradedAssetsImportedAndSliced()
        {
            ConfigureSingleCanvasTexture(GroundCanvasPath, 4096);
            ConfigureSingleCanvasTexture(CliffStripPath, 4096);

            SliceSheet(FenceSheetPath, 320, 64, 1024, new[]
            {
                new SliceSpec("fence_glade_mid",         0,   0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("fence_glade_left_end",   64,   0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("fence_glade_right_end", 128,   0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("fence_glade_step_down_R", 192, 0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("fence_glade_step_up_R",   256, 0, 64, 64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
            });

            SliceSheet(ShrineSheetPath, 1024, 512, 2048, new[]
            {
                new SliceSpec("shrine_dais_octagonal_64",    0,   0, 384, 320, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("shrine_altar_sword_64",     384,   0, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shrine_altar_empty_64",     512,   0, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shrine_sword_standalone_64", 640,  0,  64, 128, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("shrine_sword_aura_64",      704,   0, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shrine_obelisk_64",         832,   0, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shrine_tablet_left_64",     384, 192, 128, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shrine_runestone_s_64",     512, 192,  64, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shrine_runestone_tall_64",  576, 192,  64, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shrine_runestone_p_64",     640, 192,  64, 128, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shrine_rubble_a_64",        704, 192,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shrine_rubble_b_64",        768, 192,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("shrine_root_stone_128",     832, 192, 128,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
            });

            SliceSheet(NatureSheetPath, 1024, 512, 2048, new[]
            {
                new SliceSpec("tree_glade_oak_ancient_3x3",  0,   0, 192, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("tree_glade_oak_golden_3x3", 192,   0, 192, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("tree_glade_gnarled_2x3",    384,   0, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("tree_glade_birch_gold_2x3", 512,   0, 128, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("bush_glade_berry_64",       640,   0,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("bush_glade_flower_64",      704,   0,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("bush_glade_moss_wide_128",  768,   0, 128,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("fern_glade_a_64",           896,   0,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("fern_glade_b_64",           960,   0,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("tallgrass_glade_a_64",      640,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("tallgrass_glade_b_64",      704,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("boulder_glade_moss_lg_64",  768,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("boulder_glade_moss_sm_64",  832,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("mushrooms_glade_glow_64",   896,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("pile_glade_leaves_64",      960,  64,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("stump_glade_shroom_64",     640, 128,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("log_glade_moss_128",        704, 128, 128,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
                new SliceSpec("twigs_glade_64",            832, 128,  64,  64, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f)),
            });

            ConfigureParticleStripTexture(FxLeavesPath);
            ConfigureParticleStripTexture(FxWispsPath);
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
                Debug.LogError($"[BuildMap1BEditor] TextureImporter missing for {assetPath}");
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
                Debug.LogError($"[BuildMap1BEditor] TextureImporter missing for {assetPath}");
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
                // Convert PNG top-left Y to Unity bottom-left Y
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
            camObj.transform.position = new Vector3(0.0f, 0.0f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.backgroundColor = new Color(0.14f, 0.25f, 0.17f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            CameraFollow2D camFollow = camObj.AddComponent<CameraFollow2D>();
            camFollow.ConfigureBounds(new Vector2(-18.0f, -13.0f), new Vector2(18.0f, 13.0f));

            // Harmonized sunlit enchanted glade lighting (slightly cooler/mystical than Map 1A's warm village noon)
            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D globalLight = lightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.94f;
            globalLight.color = new Color(0.945f, 0.985f, 0.955f, 1f);
        }

        #endregion

        #region 01_Grid_And_Tilemaps

        private static void BuildTerrainAndCliffColliders(Transform parent)
        {
            GameObject gridObj = new GameObject("Grid");
            gridObj.transform.SetParent(parent, false);
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 1f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            // 1. Seamless hand-crafted enchanted glade ground canvas (exact X=-18..18, Y=-13..13)
            Sprite groundSp = AssetDatabase.LoadAssetAtPath<Sprite>(GroundCanvasPath);
            if (groundSp != null)
            {
                GameObject groundGo = new GameObject("Map1B_GroundCanvas");
                groundGo.transform.SetParent(gridObj.transform, false);
                groundGo.transform.position = Vector3.zero;
                SpriteRenderer sr = groundGo.AddComponent<SpriteRenderer>();
                sr.sprite = groundSp;
                sr.sortingLayerName = "Ground";
                sr.sortingOrder = 0;
            }
            else
            {
                _missingSprites.Add("map1b_ground_canvas_64px");
            }

            // 2. Unified sculpted northern cliff strip (exact X=-18..18, Y=5.0..10.0)
            Sprite cliffSp = AssetDatabase.LoadAssetAtPath<Sprite>(CliffStripPath);
            if (cliffSp != null)
            {
                GameObject cliffGo = new GameObject("Map1B_CliffStrip");
                cliffGo.transform.SetParent(gridObj.transform, false);
                cliffGo.transform.position = new Vector3(0f, 7.5f, 0f);
                SpriteRenderer sr = cliffGo.AddComponent<SpriteRenderer>();
                sr.sprite = cliffSp;
                sr.sortingLayerName = "Props_Low";
                sr.sortingOrder = 2;
            }
            else
            {
                _missingSprites.Add("map1b_cliff_strip_64px");
            }

            // 3. Deterministic solid BoxCollider2D cliff boundaries matching the sculpted promontories (Unity 6 safe!)
            //    Replaces Tilemap CompositeCollider2D which can silently drop cells on save/reload in Unity 6.
            GameObject cliffColRoot = new GameObject("Tilemap_Cliffs");
            cliffColRoot.transform.SetParent(gridObj.transform, false);
            Rigidbody2D rb = cliffColRoot.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            rb.simulated = true;

            // Main recessed cliff wall spanning full width (X = -18..18, Y = 7.0..10.0)
            AddStaticBox(cliffColRoot, -18f, 18f, 7.0f, 10.0f);
            // 4 protruding stepped promontories (X = -18..-13.5, -9.5..-4.5, 3.5..8.5, 13.5..18.0, Y = 6.0..7.0)
            AddStaticBox(cliffColRoot, -18.0f, -13.5f, 6.0f, 7.0f);
            AddStaticBox(cliffColRoot,  -9.5f,  -4.5f, 6.0f, 7.0f);
            AddStaticBox(cliffColRoot,   3.5f,   8.5f, 6.0f, 7.0f);
            AddStaticBox(cliffColRoot,  13.5f,  18.0f, 6.0f, 7.0f);

            // Keep an empty Tilemap_Ground marker under Grid so anything checking for Tilemap finds a valid Grid structure
            Tilemap tmUnusedCheck = new GameObject("Tilemap_Collider_Ref").AddComponent<Tilemap>();
            tmUnusedCheck.transform.SetParent(gridObj.transform, false);
            TilemapRenderer tmRen = tmUnusedCheck.gameObject.AddComponent<TilemapRenderer>();
            tmRen.enabled = false;
            Physics2D.SyncTransforms();
        }

        private static void AddStaticBox(GameObject owner, float x0, float x1, float y0, float y1)
        {
            BoxCollider2D bc = owner.AddComponent<BoxCollider2D>();
            bc.isTrigger = false;
            bc.size = new Vector2(x1 - x0, y1 - y0);
            bc.offset = new Vector2(0.5f * (x0 + x1), 0.5f * (y0 + y1));
        }

        #endregion

        #region 02_Buildings_And_Structures

        private static void BuildShrineAndCliffFences(Transform parent)
        {
            // 1. Hero Landmark: Ancient Sword Altar Shrine centered at (8.5, 2.25)
            Transform shrine = CreateGroup(parent, "Ancient_Sword_Shrine");

            // Weathered concentric octagonal flagstone dais with etched cyan runes
            PlaceSprite(shrine, "Shrine_Dais_Octagonal", "shrine_dais_octagonal_64",
                AltarWorldPos, "GroundDetail", 2, false);

            // Rear Ancient Monolith Obelisk
            PlaceSprite(shrine, "Shrine_Obelisk_Center", "shrine_obelisk_64",
                new Vector3(8.5f, 4.15f, 0f), "Y_Sorted", 0, true,
                new Vector2(1.25f, 0.65f), new Vector2(0f, 0.34f));

            // Pedestal with glowing sacred sword
            GameObject altarObj = PlaceSprite(shrine, "Altar_Pedestal_Sword", "shrine_altar_sword_64",
                AltarWorldPos, "Y_Sorted", 0, true,
                new Vector2(1.28f, 0.72f), new Vector2(0f, 0.38f));
            if (altarObj != null)
            {
                _altarRendererRef = altarObj.GetComponent<SpriteRenderer>();
            }

            // Legacy vertical beam (Altar_Sword_GlowAura) & animated VFX_SwordPull prefab intentionally omitted
            // so zero vertical translucent blue-white rectangle ever spawns over the pedestal/obelisk.
            _altarGlowAuraRef = null;
            _altarVfxAnimatorRef = null;

            // Restrained dormant Altar PointLight2D (NO Light2DFlicker fighting Map1BSwordGladeController!)
            GameObject altarLightObj = new GameObject("Altar_PointLight2D");
            altarLightObj.transform.SetParent(shrine, false);
            altarLightObj.transform.position = new Vector3(8.5f, 3.25f, 0f);
            Light2D altarLight = altarLightObj.AddComponent<Light2D>();
            altarLight.lightType = Light2D.LightType.Point;
            altarLight.color = new Color(0.28f, 0.20f, 0.44f, 1f);
            altarLight.intensity = 0.05f;
            altarLight.pointLightInnerRadius = 0.40f;
            altarLight.pointLightOuterRadius = 2.40f;
            altarLight.falloffIntensity = 0.65f;
            _altarPointLightRef = altarLight;

            // Flanking inscribed tablet & standing menhir runestones
            PlaceSprite(shrine, "Shrine_Tablet_Inscribed_Left", "shrine_tablet_left_64",
                new Vector3(6.25f, 3.85f, 0f), "Y_Sorted", 0, true,
                new Vector2(1.05f, 0.52f), new Vector2(0f, 0.28f));
            PlaceSprite(shrine, "Shrine_Runestone_S_Left", "shrine_runestone_s_64",
                new Vector3(5.15f, 2.95f, 0f), "Y_Sorted", 0, true,
                new Vector2(0.62f, 0.45f), new Vector2(0f, 0.24f));
            PlaceSprite(shrine, "Shrine_Runestone_Tall_Right", "shrine_runestone_tall_64",
                new Vector3(10.65f, 3.90f, 0f), "Y_Sorted", 0, true,
                new Vector2(0.64f, 0.46f), new Vector2(0f, 0.24f));
            PlaceSprite(shrine, "Shrine_Runestone_P_Right", "shrine_runestone_p_64",
                new Vector3(11.55f, 2.90f, 0f), "Y_Sorted", 0, true,
                new Vector2(0.62f, 0.45f), new Vector2(0f, 0.24f));

            // Grounded shrine rubble & root-wrapped ancient boulder (keeps SW stair apron completely unobstructed!)
            PlaceSprite(shrine, "Shrine_RootStone_W", "shrine_root_stone_128",
                new Vector3(4.95f, 1.85f, 0f), "Y_Sorted", 0, true,
                new Vector2(1.2f, 0.48f), new Vector2(0f, 0.24f));
            PlaceSprite(shrine, "Shrine_Rubble_NE", "shrine_rubble_a_64",
                new Vector3(11.15f, 1.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(shrine, "Shrine_Rubble_S", "shrine_rubble_b_64",
                new Vector3(10.15f, 0.45f, 0f), "Props_Low", 4, false);
            PlaceSprite(shrine, "Shrine_Rubble_NW", "shrine_rubble_b_64",
                new Vector3(5.65f, 4.35f, 0f), "Props_Low", 4, false);

            // 2. Upgraded mossy timber cliff fences matching the sculpted promontory steps (gap at X=-2..0 clear!)
            Transform cliffFences = CreateGroup(parent, "North_Cliff_Fences");
            const float fenceHighY = 9.65f;
            const float fenceLowY  = fenceHighY - (15f / 64f);

            for (int fx = -17; fx <= 17; fx++)
            {
                if (fx >= -2 && fx <= 0) continue; // North plateau trail opening stays clear!

                bool isLow = (fx <= -14) || (fx >= -9 && fx <= -5) || (fx >= 4 && fx <= 8) || (fx >= 14);
                string spName = "fence_glade_mid";
                float yPos = isLow ? fenceLowY : fenceHighY;

                if (fx == -17 || fx == 1) spName = "fence_glade_left_end";
                else if (fx == -3 || fx == 17) spName = "fence_glade_right_end";
                else if (fx == -10 || fx == 3 || fx == 13) { spName = "fence_glade_step_down_R"; yPos = fenceHighY; }
                else if (fx == -13 || fx == -4 || fx == 9) { spName = "fence_glade_step_up_R";   yPos = fenceHighY; }

                PlaceSprite(cliffFences, $"CliffFence_{fx}", spName, new Vector3(fx + 0.5f, yPos, 0f), "Y_Sorted", 0, false);
            }
        }

        #endregion

        #region 03_Nature_And_Forest

        private static void BuildLushGladeForestAndNature(Transform parent)
        {
            // 1. North Plateau Forest (Y = 10.1..12.1, leaves center-north trail X = -2.2..1.0 open!)
            Transform northForest = CreateGroup(parent, "North_Plateau_Forest");
            (float x, float y, string sp)[] northTrees =
            {
                (-17.2f, 11.6f, "tree_pine_wide_3x3"),
                (-15.0f, 11.2f, "tree_glade_oak_ancient_3x3"),
                (-12.8f, 11.8f, "tree_pine_narrow_2x3"),
                (-10.6f, 11.0f, "tree_glade_oak_ancient_3x3"),
                ( -8.2f, 11.5f, "tree_pine_wide_3x3"),
                ( -5.6f, 11.2f, "tree_glade_oak_ancient_3x3"),
                ( -3.2f, 11.6f, "tree_pine_narrow_2x3"),
                (  1.8f, 11.6f, "tree_pine_narrow_2x3"),
                (  4.6f, 11.2f, "tree_pine_wide_3x3"),
                (  7.2f, 11.5f, "tree_glade_oak_ancient_3x3"),
                (  9.8f, 11.2f, "tree_glade_oak_ancient_3x3"),
                ( 12.4f, 11.6f, "tree_pine_narrow_2x3"),
                ( 14.8f, 11.0f, "tree_pine_wide_3x3"),
                ( 17.2f, 11.4f, "tree_glade_oak_ancient_3x3"),

                // Foreground ridge row overlapping behind mossy cliff fences (1 intentional golden accent framing shrine!)
                (-16.6f, 10.2f, "tree_glade_oak_ancient_3x3"),
                (-13.8f, 10.4f, "tree_pine_wide_3x3"),
                (-11.2f, 10.1f, "tree_pine_narrow_2x3"),
                ( -7.2f, 10.2f, "tree_glade_oak_ancient_3x3"),
                ( -4.6f, 10.4f, "tree_pine_sapling_1x2"),
                (  6.2f, 10.2f, "tree_glade_oak_golden_3x3"),
                (  9.2f, 10.4f, "tree_glade_gnarled_2x3"),
                ( 13.4f, 10.2f, "tree_glade_oak_ancient_3x3"),
                ( 16.0f, 10.2f, "tree_pine_wide_3x3")
            };
            for (int i = 0; i < northTrees.Length; i++)
            {
                PlaceTree(northForest, $"NorthTree_{i}", northTrees[i].sp, new Vector3(northTrees[i].x, northTrees[i].y, 0f));
            }
            PlaceSprite(northForest, "NorthPlateau_Boulder_L", "boulder_glade_moss_lg_64", new Vector3(-12.2f, 10.2f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "NorthPlateau_Boulder_R", "boulder_glade_moss_sm_64", new Vector3(11.4f, 10.3f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "NorthPlateau_Bush_L", "bush_glade_berry_64", new Vector3(-6.0f, 10.1f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "NorthPlateau_Bush_R", "bush_glade_flower_64", new Vector3(5.0f, 10.1f, 0f), "Y_Sorted", 0, false);
            // Blends the feathered upper-right plateau clearing organically into the ridge forest
            PlaceSprite(northForest, "NorthPlateau_Clearing_Boulder", "boulder_glade_moss_sm_64", new Vector3(2.9f, 11.15f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "NorthPlateau_Clearing_Fern", "fern_glade_b_64", new Vector3(3.45f, 10.95f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "NorthPlateau_Clearing_Bush", "bush_glade_moss_wide_128", new Vector3(2.85f, 11.55f, 0f), "Y_Sorted", 0, false);

            // 2. Dense West Entrance Forest Flanks (fixes broken open West gap! Road Y=-3.0..0.0 stays wide open!)
            Transform westFlanks = CreateGroup(parent, "West_Entrance_Forest");
            (float x, float y, string sp)[] westFlankTrees =
            {
                // NW flank (above entrance Y >= 0.4)
                (-17.4f, 4.9f, "tree_pine_wide_3x3"),
                (-15.2f, 4.6f, "tree_glade_oak_ancient_3x3"),
                (-12.6f, 4.5f, "tree_glade_oak_golden_3x3"),
                (-17.2f, 2.7f, "tree_pine_narrow_2x3"),
                (-14.8f, 2.4f, "tree_glade_birch_gold_2x3"),
                (-16.6f, 0.8f, "tree_pine_wide_3x3"),
                (-13.8f, 0.7f, "tree_glade_oak_ancient_3x3"),
                (-11.4f, 1.3f, "tree_pine_sapling_1x2"),

                // SW flank (below entrance Y <= -3.5) — emerald/pine dominant with 1 golden birch accent
                (-17.2f, -3.7f, "tree_pine_wide_3x3"),
                (-14.8f, -4.1f, "tree_glade_oak_ancient_3x3"),
                (-12.4f, -4.3f, "tree_pine_narrow_2x3"),
                (-17.0f, -6.2f, "tree_glade_oak_ancient_3x3"),
                (-14.4f, -6.4f, "tree_pine_wide_3x3"),
                (-11.8f, -6.2f, "tree_glade_birch_gold_2x3"),
                (-17.2f, -8.8f, "tree_pine_wide_3x3"),
                (-14.2f, -9.0f, "tree_glade_oak_ancient_3x3"),
                (-11.6f, -8.8f, "tree_glade_oak_ancient_3x3"),
                (-16.6f,-11.6f, "tree_pine_wide_3x3"),
                (-13.6f,-11.5f, "tree_pine_narrow_2x3"),
                (-10.4f,-11.2f, "tree_glade_oak_ancient_3x3"),
                (-15.0f,-12.1f, "tree_glade_oak_ancient_3x3"),
                (-12.2f,-12.0f, "tree_pine_wide_3x3")
            };
            for (int i = 0; i < westFlankTrees.Length; i++)
            {
                PlaceTree(westFlanks, $"WestFlankTree_{i}", westFlankTrees[i].sp, new Vector3(westFlankTrees[i].x, westFlankTrees[i].y, 0f));
            }

            // 3. East, South & Center-North Grove (subtle transition toward ancient gnarled trees & cool pines on East)
            Transform eastAndSouthForest = CreateGroup(parent, "East_South_And_CenterGrove");
            (float x, float y, string sp)[] eastSouthTrees =
            {
                // Center-North grove framing NW glade vs Sword Altar approach
                (-1.8f,  4.7f, "tree_pine_wide_3x3"),
                ( 0.8f,  4.9f, "tree_glade_oak_ancient_3x3"),
                ( 2.6f,  3.9f, "tree_glade_oak_golden_3x3"),
                ( 1.2f,  2.8f, "tree_pine_sapling_1x2"),

                // Solid East forest border framing the wide open glade cleanly
                (12.6f,  4.9f, "tree_pine_wide_3x3"),
                (14.9f,  4.6f, "tree_glade_gnarled_2x3"),
                (17.1f,  4.4f, "tree_pine_wide_3x3"),
                (16.6f,  2.55f, "tree_pine_narrow_2x3"),
                (14.6f,  2.45f, "tree_glade_oak_ancient_3x3"),
                (17.2f,  2.85f, "tree_pine_wide_3x3"),
                (16.8f,  0.75f, "tree_glade_gnarled_2x3"),
                (15.6f, -0.55f, "tree_pine_wide_3x3"),
                (17.1f, -1.55f, "tree_pine_narrow_2x3"),
                (15.2f, -2.55f, "tree_glade_oak_ancient_3x3"),
                (13.2f, -2.75f, "tree_pine_sapling_1x2"),
                (15.8f, -3.4f, "tree_pine_wide_3x3"),
                (13.0f, -4.0f, "tree_glade_gnarled_2x3"),
                (16.8f, -5.8f, "tree_pine_narrow_2x3"),
                (14.2f, -6.4f, "tree_glade_oak_ancient_3x3"),
                (11.6f, -6.8f, "tree_glade_gnarled_2x3"),
                (16.2f, -8.6f, "tree_pine_wide_3x3"),
                (13.4f, -9.2f, "tree_glade_oak_ancient_3x3"),
                (16.8f,-10.8f, "tree_pine_narrow_2x3"),

                // South dense overlapping forest border (cohesive deep emerald & pines matching Map 1A!)
                (-7.6f,-11.5f, "tree_glade_oak_ancient_3x3"),
                (-4.8f,-11.2f, "tree_pine_narrow_2x3"),
                (-2.0f,-11.6f, "tree_pine_wide_3x3"),
                ( 1.2f,-11.2f, "tree_glade_oak_ancient_3x3"),
                ( 4.2f,-11.5f, "tree_pine_wide_3x3"),
                ( 7.0f,-11.0f, "tree_glade_oak_ancient_3x3"),
                ( 9.8f,-11.4f, "tree_glade_gnarled_2x3"),
                (12.6f,-11.0f, "tree_pine_narrow_2x3"),
                (15.8f,-11.4f, "tree_pine_wide_3x3"),
                (-9.0f,-12.2f, "tree_pine_narrow_2x3"),
                (-0.4f,-12.2f, "tree_pine_sapling_1x2"),
                ( 5.6f,-12.2f, "tree_pine_narrow_2x3"),
                (11.2f,-12.2f, "tree_pine_wide_3x3")
            };
            for (int i = 0; i < eastSouthTrees.Length; i++)
            {
                PlaceTree(eastAndSouthForest, $"EastSouthTree_{i}", eastSouthTrees[i].sp, new Vector3(eastSouthTrees[i].x, eastSouthTrees[i].y, 0f));
            }

            // 4. Rich Understory & Environmental Storytelling Props (leaves clean combat lanes around Slimes & Wolves!)
            Transform natureProps = CreateGroup(parent, "Glade_Understory_Props");

            // Logs & hollow mushroom stumps
            PlaceSprite(natureProps, "Log_Mossy_NW", "log_glade_moss_128", new Vector3(-9.8f, 3.65f, 0f), "Y_Sorted", 0, true, new Vector2(1.15f, 0.44f), new Vector2(0f, 0.22f));
            PlaceSprite(natureProps, "Log_Mossy_SW", "log_glade_moss_128", new Vector3(-9.4f, -7.85f, 0f), "Y_Sorted", 0, true, new Vector2(1.15f, 0.44f), new Vector2(0f, 0.22f));
            PlaceSprite(natureProps, "Log_Mossy_SE", "log_glade_moss_128", new Vector3(9.6f, -8.35f, 0f), "Y_Sorted", 0, true, new Vector2(1.15f, 0.44f), new Vector2(0f, 0.22f));

            PlaceSprite(natureProps, "Stump_CenterN", "stump_glade_shroom_64", new Vector3(-3.6f, 4.25f, 0f), "Y_Sorted", 0, true, new Vector2(0.68f, 0.42f), new Vector2(0f, 0.21f));
            PlaceSprite(natureProps, "Stump_SW", "stump_glade_shroom_64", new Vector3(-10.6f, -5.8f, 0f), "Y_Sorted", 0, true, new Vector2(0.68f, 0.42f), new Vector2(0f, 0.21f));
            PlaceSprite(natureProps, "Stump_East", "stump_glade_shroom_64", new Vector3(11.6f, -2.5f, 0f), "Y_Sorted", 0, true, new Vector2(0.68f, 0.42f), new Vector2(0f, 0.21f));

            // Faceted mossy boulders
            PlaceSprite(natureProps, "Boulder_WestEntry", "boulder_glade_moss_sm_64", new Vector3(-14.6f, -0.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.36f), new Vector2(0f, 0.18f));
            PlaceSprite(natureProps, "Boulder_CenterN", "boulder_glade_moss_lg_64", new Vector3(0.15f, 2.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.46f), new Vector2(0f, 0.23f));
            PlaceSprite(natureProps, "Boulder_CliffFoot_W", "boulder_glade_moss_lg_64", new Vector3(-7.2f, 5.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.46f), new Vector2(0f, 0.23f));
            PlaceSprite(natureProps, "Boulder_CliffFoot_E", "boulder_glade_moss_sm_64", new Vector3(4.2f, 5.52f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(natureProps, "Boulder_EastTrail", "boulder_glade_moss_lg_64", new Vector3(12.8f, -5.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.46f), new Vector2(0f, 0.23f));
            PlaceSprite(natureProps, "Boulder_SE", "boulder_glade_moss_sm_64", new Vector3(7.4f, -7.8f, 0f), "Y_Sorted", 0, false);

            // Wide mossy shrubs & berry/flower bushes framing entrance, cliffs & outer meadow border
            (float x, float y, string sp)[] bushes =
            {
                (-16.2f,  0.1f, "bush_glade_berry_64"),
                (-15.5f, -3.4f, "bush_glade_moss_wide_128"),
                (-12.6f, -0.3f, "bush_glade_flower_64"),
                (-11.2f, -3.7f, "bush_glade_berry_64"),
                ( -8.8f,  5.5f, "bush_glade_moss_wide_128"),
                ( -5.4f,  5.4f, "bush_glade_flower_64"),
                ( -2.8f,  6.1f, "bush_glade_berry_64"),
                (  6.8f,  5.5f, "bush_glade_moss_wide_128"),
                ( 11.4f,  5.6f, "bush_glade_berry_64"),
                ( -8.6f, -9.8f, "bush_glade_moss_wide_128"),
                ( -3.6f,-10.2f, "bush_glade_flower_64"),
                (  2.6f,-10.2f, "bush_glade_moss_wide_128"),
                (  8.2f,-10.0f, "bush_glade_berry_64"),
                ( 13.6f,  2.4f, "bush_glade_flower_64"),
                ( 14.2f, -5.0f, "bush_glade_moss_wide_128"),
                // Subtle mid-meadow accent shrubs far from Slime/Wolf centers
                ( -6.8f, -3.6f, "bush_glade_flower_64"),
                (  1.2f, -5.6f, "bush_glade_berry_64"),
                (  7.8f, -5.2f, "bush_glade_flower_64")
            };
            for (int i = 0; i < bushes.Length; i++)
            {
                PlaceSprite(natureProps, $"GladeBush_{i}", bushes[i].sp, new Vector3(bushes[i].x, bushes[i].y, 0f), "Y_Sorted", 0, false);
            }

            // Lush swaying ferns & tall grass clusters (zero colliders -> smooth 8-way combat movement!)
            (float x, float y, string sp)[] understory =
            {
                (-14.2f, -2.9f, "fern_glade_a_64"),
                (-12.2f,  2.2f, "fern_glade_b_64"),
                (-10.4f,  2.6f, "tallgrass_glade_a_64"),
                ( -8.4f,  4.8f, "fern_glade_a_64"),
                ( -6.0f,  4.2f, "tallgrass_glade_b_64"),
                ( -2.8f,  2.6f, "tallgrass_glade_a_64"),
                ( -1.6f,  1.8f, "fern_glade_b_64"),
                (  2.4f,  2.1f, "fern_glade_a_64"),
                (  3.8f,  2.6f, "tallgrass_glade_b_64"),
                (  3.2f,  4.6f, "fern_glade_b_64"),
                ( 12.2f,  3.6f, "fern_glade_a_64"),
                ( 13.4f, -0.4f, "fern_glade_b_64"),
                ( 12.2f, -4.4f, "tallgrass_glade_a_64"),
                ( 10.6f, -6.2f, "fern_glade_a_64"),
                (  6.8f, -6.4f, "tallgrass_glade_b_64"),
                (  3.8f, -8.4f, "fern_glade_b_64"),
                ( -2.6f, -9.2f, "tallgrass_glade_a_64"),
                ( -6.8f, -8.6f, "fern_glade_a_64"),
                ( -9.4f, -4.6f, "tallgrass_glade_b_64"),
                ( -4.2f, -3.4f, "tallgrass_glade_b_64"),
                ( -1.4f, -4.2f, "fern_glade_b_64"),
                (  4.6f, -4.8f, "fern_glade_a_64"),
                (  8.8f, -2.6f, "tallgrass_glade_a_64"),
                ( 10.8f, -1.0f, "fern_glade_b_64"),
                (-11.8f, -7.2f, "fern_glade_a_64"),
                ( -5.2f, -9.8f, "tallgrass_glade_a_64"),
                (  0.6f, -9.6f, "fern_glade_a_64"),
                (  9.2f, -9.4f, "tallgrass_glade_b_64")
            };
            for (int i = 0; i < understory.Length; i++)
            {
                PlaceSprite(natureProps, $"GladeUnderstory_{i}", understory[i].sp, new Vector3(understory[i].x, understory[i].y, 0f), "Y_Sorted", 0, false);
            }

            // Soften sculpted cliff indent shoulders with organic moss bushes & ferns
            PlaceSprite(natureProps, "CliffIndent_Bush_W1", "bush_glade_moss_wide_128", new Vector3(-13.6f, 5.75f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(natureProps, "CliffIndent_Fern_W2", "fern_glade_a_64", new Vector3(-9.35f, 5.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(natureProps, "CliffIndent_Bush_W3", "bush_glade_flower_64", new Vector3(-4.65f, 5.72f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(natureProps, "CliffIndent_Boulder_E1", "boulder_glade_moss_sm_64", new Vector3(3.75f, 5.68f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(natureProps, "CliffIndent_Fern_E2", "fern_glade_b_64", new Vector3(13.55f, 5.65f, 0f), "Y_Sorted", 0, false);

            // Glowing shrine mushrooms, amber leaf piles & twigs
            PlaceSprite(natureProps, "Mushrooms_Shrine_SW", "mushrooms_glade_glow_64", new Vector3(5.3f, 0.9f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(natureProps, "Mushrooms_Shrine_SE", "mushrooms_glade_glow_64", new Vector3(11.6f, 0.6f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(natureProps, "Mushrooms_NW", "mushrooms_glade_glow_64", new Vector3(-4.2f, 3.8f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(natureProps, "Mushrooms_East", "mushrooms_glade_glow_64", new Vector3(12.6f, -1.6f, 0f), "Y_Sorted", 0, false);

            PlaceSprite(natureProps, "Leaves_WestEntry", "pile_glade_leaves_64", new Vector3(-13.6f, -0.9f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_NW", "pile_glade_leaves_64", new Vector3(-6.2f, 2.2f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_CenterN", "pile_glade_leaves_64", new Vector3(0.4f, 3.6f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_SW", "pile_glade_leaves_64", new Vector3(-9.8f, -3.5f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_South", "pile_glade_leaves_64", new Vector3(-5.8f, -8.8f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_East", "pile_glade_leaves_64", new Vector3(6.6f, -3.4f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Twigs_NW", "twigs_glade_64", new Vector3(-8.8f, 1.9f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Twigs_SE", "twigs_glade_64", new Vector3(4.2f, -6.9f, 0f), "Props_Low", 4, false);
        }

        private static void PlaceTree(Transform parent, string name, string spriteName, Vector3 pos)
        {
            Vector2 colSize = spriteName.Contains("3x3") ? new Vector2(1.05f, 0.65f)
                : spriteName.Contains("2x3") || spriteName.Contains("2x2") ? new Vector2(0.75f, 0.50f)
                : new Vector2(0.50f, 0.36f);

            GameObject go = PlaceSprite(parent, name, spriteName, pos, "Y_Sorted", 0, true, colSize, new Vector2(0f, 0.32f));
            if (go == null) return;
            float minScale = spriteName.Contains("3x3") ? 0.76f : spriteName.Contains("2x3") ? 0.75f : spriteName.Contains("2x2") ? 0.78f : 0.76f;
            float maxScale = spriteName.Contains("3x3") ? 1.28f : spriteName.Contains("2x3") ? 1.26f : 1.22f;
            ApplyRandomTreeScale(go, name, spriteName, minScale, maxScale);
        }

        private static void ApplyRandomTreeScale(GameObject go, string name, string spriteName, float minScale, float maxScale)
        {
            if (go == null) return;
            unchecked
            {
                uint h = 2166136261u;
                string key = name + "|" + spriteName;
                for (int i = 0; i < key.Length; i++)
                    h = (h ^ key[i]) * 16777619u;
                float t = (h & 0xFFFFu) / 65535f;
                // Uniform scale (sx == sy > 0) keeps square pixels, top-left shading, and parallel cast shadows.
                float s = Mathf.Round(Mathf.Lerp(minScale, maxScale, t) * 100f) / 100f;
                go.transform.localScale = new Vector3(s, s, 1f);
            }
        }

        #endregion

        #region 04_CombatYard_Props

        private static void BuildCombatTutorialMonsters(Transform parent)
        {
            GameObject spawnerGo = new GameObject("RandomEnemySpawner_Map1B");
            spawnerGo.transform.SetParent(parent, false);
            RandomEnemySpawner spawner = spawnerGo.AddComponent<RandomEnemySpawner>();
            spawner.ConfigureForMap1B();
        }

        #endregion

        #region 05_Canopy_And_Shadows

        private static MapShadowPreset CreateUpgradedMap1BShadowPreset()
        {
            // Matches upgraded Map 1A's exact 148° down-right shadow projection angle & softness,
            // tinted cool deep teal-moss to harmonize with the enchanted emerald glade!
            return new MapShadowPreset
            {
                Id = "Map1B_Upgraded",
                SunAzimuthDegrees = 148f,
                ShadowLength = 0.72f,
                VerticalProjectionScale = 0.78f,
                ShadowColor = new Color(0.11f, 0.24f, 0.26f, 1f),
                ShadowIntensity = 0.76f,
                BaseSoftness = 0.020f,
                TipSoftness = 0.095f,
                TipFade = 0.16f,
                SourceAlphaCutoff = 0.68f,
                ContactShadowColor = new Color(0.10f, 0.20f, 0.24f, 1f),
                ContactShadowIntensity = 0.68f,
                HasNorthCliffPlateau = true
            };
        }

        private static MapShadowController BuildShadowsAndSkyAtmosphere(Transform parent)
        {
            MapShadowPreset preset = CreateUpgradedMap1BShadowPreset();

            // Dedicated Map 1B shadow materials (never touches Map 1A shared materials!)
            Material castMat = GetOrCreateMap1BMaterial("Mat_CastShadow_Map1B_Up", "ThungLungVanMoc/2D/PixelProjectedShadow");
            Material contactStripMat = GetOrCreateMap1BMaterial("Mat_ContactStrip_Map1B_Up", "ThungLungVanMoc/2D/SoftMultiplyContactShadow");
            Material contactRadialMat = GetOrCreateMap1BMaterial("Mat_ContactRadial_Map1B_Up", "ThungLungVanMoc/2D/SoftMultiplyContactShadow");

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
                contactRadialMat.SetFloat("_TexAlphaMax", 0.28f);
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

            if (castMat != null) EditorUtility.SetDirty(castMat);

            // Continuous soft multiply cliff-foot contact shadows matching sculpted promontories
            _sprites.TryGetValue("shadow_cliff_edge_h", out Sprite cliffShadowSp);
            Transform cliffShadows = CreateGroup(parent, "Subtle_Cliff_Shadows");
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Ledge_FarW", cliffShadowSp, contactStripMat, -17.85f, -14f, 6.0f, 0.52f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Tall_W",    cliffShadowSp, contactStripMat, -13f, -10f, 7.0f, 0.68f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Ledge_MidW", cliffShadowSp, contactStripMat,  -9f,  -5f, 6.0f, 0.52f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Tall_C",    cliffShadowSp, contactStripMat,  -4f,   3f, 7.0f, 0.68f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Ledge_MidE", cliffShadowSp, contactStripMat,   4f,   8f, 6.0f, 0.52f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Tall_E",    cliffShadowSp, contactStripMat,   9f,  13f, 7.0f, 0.68f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Ledge_FarE", cliffShadowSp, contactStripMat,  14f, 16.85f, 6.0f, 0.52f);

            // Soft radial contact AO grounding the Sword Altar octagonal dais
            _sprites.TryGetValue("shadow_prop_soft_32", out Sprite radialSp);
            if (radialSp != null && contactRadialMat != null)
            {
                MapShadowBuilderHelper.PlaceContactRadial(cliffShadows, "Dais_Contact_AO", radialSp, contactRadialMat,
                    new Vector3(8.55f, 2.02f, 0f), new Vector2(6.1f, 4.4f), 0.72f, "GroundDetail", 1);
            }

            // Calm, seamless periodic cloud shadows & b4acd64 warm diagonal sunbeams synced to cloud gaps
            // (clipped strictly to 36x26 map bounds -> zero flicker, zero void spill!)
            Transform skyAtmosphere = CreateGroup(parent, "Dynamic_Cloud_And_Sun_Atmosphere");
            Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteOverlayPath);
            Material cloudMat = GetOrCreateMap1BMaterial("Mat_CloudShadows_Map1B", "ThungLungVanMoc/2D/Map1B_CalmCloudShadows");
            Material sunMat   = GetOrCreateMap1BMaterial("Mat_SunAtmosphere_Map1B", "ThungLungVanMoc/2D/Map1B_CalmSunWash");

            if (cloudMat != null && whiteSp != null)
            {
                // Match Map 1A's bold cool slate-blue dappled clouds (without Map 1A's fast drift or void spill)
                cloudMat.SetColor("_ShadowColor", new Color(0.36f, 0.48f, 0.70f, 1f));
                cloudMat.SetFloat("_ShadowOpacity", 0.72f);
                cloudMat.SetFloat("_CloudScale", 0.084f);
                cloudMat.SetVector("_CloudSpeed", new Vector4(0.28f, -0.08f, 0f, 0f));
                cloudMat.SetFloat("_CloudCoverage", 0.42f);
                cloudMat.SetFloat("_CloudSoftness", 0.18f);
                cloudMat.SetFloat("_EdgeShade", 0.22f);
                cloudMat.SetVector("_MapHalfSize", new Vector4(18f, 13f, 0f, 0f));
                cloudMat.SetFloat("_EdgeClipFeather", 0.9f);
                cloudMat.SetVector("_AltarClearPos", new Vector4(AltarWorldPos.x, AltarWorldPos.y, 0f, 0f));
                EditorUtility.SetDirty(cloudMat);
                CreateAtmosphereSpriteOverlay(skyAtmosphere, "Dynamic_Cloud_Shadows", whiteSp, cloudMat, "AtmosphereFX", 0);
            }
            if (sunMat != null && whiteSp != null)
            {
                // Exact b4acd64 warm golden god-ray look synced to Map1B_CalmCloudShadows drift/coverage
                sunMat.SetColor("_SunColor", new Color(1.0f, 0.94f, 0.72f, 1f));
                sunMat.SetFloat("_CornerGlowStrength", 0.085f);
                sunMat.SetFloat("_RayStrength", 0.075f);
                sunMat.SetFloat("_CloudScale", 0.084f);
                sunMat.SetVector("_CloudSpeed", new Vector4(0.28f, -0.08f, 0f, 0f));
                sunMat.SetFloat("_CloudCoverage", 0.42f);
                sunMat.SetFloat("_CloudSoftness", 0.18f);
                sunMat.SetVector("_MapHalfSize", new Vector4(18f, 13f, 0f, 0f));
                sunMat.SetFloat("_EdgeClipFeather", 1.0f);
                EditorUtility.SetDirty(sunMat);
                CreateAtmosphereSpriteOverlay(skyAtmosphere, "Dynamic_Sun_Atmosphere", whiteSp, sunMat, "AtmosphereFX", 1);
            }

            return ctrl;
        }

        private static void ApplyMap1BMaterialsPostPass(Transform grp02, Transform grp03, Transform grp04)
        {
            Material cleanLitMat = GetOrCreateMap1BMaterial("Mat_CleanLitProp_Map1B", "ThungLungVanMoc/2D/Sprite-Lit-CleanProp");
            Material swayTreesMat = GetOrCreateMap1BMaterial("Mat_GladeFoliageSway_Trees", "ThungLungVanMoc/2D/Map1B_GladeFoliageSway");
            Material swayUnderMat = GetOrCreateMap1BMaterial("Mat_GladeFoliageSway_Understory", "ThungLungVanMoc/2D/Map1B_GladeFoliageSway");
            Material runeShimmerMat = GetOrCreateMap1BMaterial("Mat_ShrineRuneShimmer_Map1B", "ThungLungVanMoc/2D/Map1B_ShrineRuneShimmer");

            if (swayTreesMat != null)
            {
                swayTreesMat.SetFloat("_WindSpeed", 1.25f);
                swayTreesMat.SetFloat("_WindStrengthPixels", 2.0f);
                swayTreesMat.SetFloat("_SwayStartV", 0.34f);
                swayTreesMat.SetFloat("_SwayEndV", 0.94f);
                swayTreesMat.SetFloat("_GustAmount", 0.22f);
                EditorUtility.SetDirty(swayTreesMat);
            }
            if (swayUnderMat != null)
            {
                swayUnderMat.SetFloat("_WindSpeed", 1.65f);
                swayUnderMat.SetFloat("_WindStrengthPixels", 1.0f);
                swayUnderMat.SetFloat("_SwayStartV", 0.14f);
                swayUnderMat.SetFloat("_SwayEndV", 0.88f);
                swayUnderMat.SetFloat("_GustAmount", 0.30f);
                EditorUtility.SetDirty(swayUnderMat);
            }
            if (runeShimmerMat != null)
            {
                runeShimmerMat.SetFloat("_StripBakedShadow", 0f);
                runeShimmerMat.SetColor("_RuneBoostColor", new Color(0.42f, 0.88f, 0.80f, 1f));
                runeShimmerMat.SetFloat("_RuneBoostStrength", 0.07f);
                runeShimmerMat.SetFloat("_PulseSpeed", 0.75f);
                EditorUtility.SetDirty(runeShimmerMat);
            }

            Transform[] groups = { grp02, grp03, grp04 };
            List<GameObject> shadowsToRemove = new List<GameObject>();
            for (int g = 0; g < groups.Length; g++)
            {
                if (groups[g] == null) continue;
                SpriteRenderer[] srs = groups[g].GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < srs.Length; i++)
                {
                    SpriteRenderer sr = srs[i];
                    if (sr == null || sr.sprite == null) continue;
                    if (sr.gameObject.name.StartsWith("_CastShadow", StringComparison.Ordinal))
                    {
                        Vector3 wp = sr.transform.position;
                        if ((wp.x >= 15.2f && wp.y >= 9.0f) || wp.x >= 16.0f)
                        {
                            shadowsToRemove.Add(sr.gameObject);
                        }
                        continue;
                    }
                    if (sr.GetComponent<ContactShadowElement>() != null) continue;
                    if (sr.gameObject.name.Contains("GlowAura") || sr.gameObject.name.StartsWith("VFX_", StringComparison.Ordinal)) continue;

                    Vector3 srcPos = sr.transform.position;
                    bool clipRightEdgeShadow = (srcPos.x >= 15.2f && srcPos.y >= 9.0f) || srcPos.x >= 16.0f;
                    if (clipRightEdgeShadow)
                    {
                        ProjectedSpriteShadow oldPss = sr.GetComponent<ProjectedSpriteShadow>();
                        if (oldPss != null) UnityEngine.Object.DestroyImmediate(oldPss);
                    }

                    string spLower = sr.sprite.name.ToLowerInvariant();
                    Material target = cleanLitMat;

                    if (spLower.StartsWith("tree_", StringComparison.Ordinal) || spLower.StartsWith("bush_", StringComparison.Ordinal))
                        target = swayTreesMat != null ? swayTreesMat : cleanLitMat;
                    else if (spLower.StartsWith("fern_", StringComparison.Ordinal) || spLower.StartsWith("tallgrass_", StringComparison.Ordinal))
                        target = swayUnderMat != null ? swayUnderMat : cleanLitMat;
                    else if (spLower.StartsWith("shrine_dais", StringComparison.Ordinal) ||
                             spLower.StartsWith("shrine_altar", StringComparison.Ordinal) ||
                             spLower.StartsWith("shrine_obelisk", StringComparison.Ordinal) ||
                             spLower.StartsWith("shrine_tablet", StringComparison.Ordinal) ||
                             spLower.StartsWith("shrine_runestone", StringComparison.Ordinal))
                        target = runeShimmerMat != null ? runeShimmerMat : cleanLitMat;

                    if (target != null)
                    {
                        AssignMaterialAndSyncShadow(sr, target);
                    }
                }
            }

            // Permanently remove detached _CastShadow objects along the far-east rim so Play Mode OnEnable never re-enables them
            for (int i = 0; i < shadowsToRemove.Count; i++)
            {
                if (shadowsToRemove[i] != null) UnityEngine.Object.DestroyImmediate(shadowsToRemove[i]);
            }
        }

        private static void AssignMaterialAndSyncShadow(SpriteRenderer sr, Material mat)
        {
            sr.sharedMaterial = mat;

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            sr.GetPropertyBlock(mpb);
            mpb.SetVector("_SpriteUVRect", UnityEngine.Sprites.DataUtility.GetOuterUV(sr.sprite));
            sr.SetPropertyBlock(mpb);

            ProjectedSpriteShadow pss = sr.GetComponent<ProjectedSpriteShadow>();
            if (pss != null)
            {
                SerializedObject so = new SerializedObject(pss);
                SerializedProperty cleanProp = so.FindProperty("cleanSourceMaterial");
                if (cleanProp != null)
                {
                    cleanProp.objectReferenceValue = mat;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        #endregion

        #region 06_Atmosphere_And_VoidFog

        private static void BuildAtmosphereFX(Transform parent)
        {
            Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteOverlayPath);

            // 1. Legacy additive Altar_Cyan_Glow_Halos & DustMotes_Shrine intentionally omitted so the dormant
            //    sword silhouette & daytime purified jade-gold stone runes never wash out white!
            Transform ambient = CreateGroup(parent, "Ambient_Sunlit_FX");
            PlaceOverlay(ambient, "DustMotes_Glade", "fx_dust_motes_sun_1",
                new Vector3(-3.0f, -2.5f, 0f), "AtmosphereFX", 5, new Color(1f, 0.98f, 0.90f, 0.16f), Vector3.one);

            // 3. Falling pixel leaves from every real tree canopy (reuses TreeCanopyLeafDropper read-only!)
            Texture2D leafTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FxLeavesPath);
            if (leafTex != null)
            {
                Material leafMat = GetOrCreateSpriteParticleMaterial("Mat_FallingLeaves_Map1B", leafTex);
                if (leafMat != null)
                {
                    GameObject leafGo = new GameObject("Falling_Leaves_FromTrees");
                    leafGo.transform.SetParent(parent, false);
                    ParticleSystem ps = leafGo.AddComponent<ParticleSystem>();
                    var main = ps.main;
                    main.loop = false;
                    main.playOnAwake = false;
                    main.prewarm = false;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.maxParticles = 48;
                    var em = ps.emission;
                    em.enabled = false;
                    var tsa = ps.textureSheetAnimation;
                    tsa.enabled = true;
                    tsa.numTilesX = 4;
                    tsa.numTilesY = 1;
                    tsa.animation = ParticleSystemAnimationType.WholeSheet;
                    tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                    tsa.cycleCount = 1;

                    ParticleSystemRenderer psr = leafGo.GetComponent<ParticleSystemRenderer>();
                    psr.sharedMaterial = leafMat;
                    psr.sortingLayerName = "AtmosphereFX";
                    psr.sortingOrder = 5;
                    psr.renderMode = ParticleSystemRenderMode.Billboard;

                    leafGo.AddComponent<TreeCanopyLeafDropper>();
                }
            }

            // 4. Drifting golden pollen motes & mystic cyan altar wisps (GladeAmbientParticlesFX)
            Texture2D wispTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FxWispsPath);
            if (leafTex != null && wispTex != null)
            {
                Material pollenMat = GetOrCreateSpriteParticleMaterial("Mat_PollenMotes_Map1B", leafTex);
                Material wispMat   = GetOrCreateSpriteParticleMaterial("Mat_AltarWisps_Map1B", wispTex);

                GameObject fxRoot = new GameObject("Glade_Ambient_Particles");
                fxRoot.transform.SetParent(parent, false);

                GameObject pollenGo = new GameObject("Pollen_Motes");
                pollenGo.transform.SetParent(fxRoot.transform, false);
                ParticleSystem pollenPs = pollenGo.AddComponent<ParticleSystem>();
                ParticleSystemRenderer pollenPsr = pollenGo.GetComponent<ParticleSystemRenderer>();
                pollenPsr.sharedMaterial = pollenMat;
                pollenPsr.sortingLayerName = "AtmosphereFX";
                pollenPsr.sortingOrder = 6;
                pollenPsr.renderMode = ParticleSystemRenderMode.Billboard;

                GameObject wispGo = new GameObject("Altar_Cyan_Wisps");
                wispGo.transform.SetParent(fxRoot.transform, false);
                wispGo.transform.position = new Vector3(8.5f, 2.55f, 0f);
                ParticleSystem wispPs = wispGo.AddComponent<ParticleSystem>();
                ParticleSystemRenderer wispPsr = wispGo.GetComponent<ParticleSystemRenderer>();
                wispPsr.sharedMaterial = wispMat;
                wispPsr.sortingLayerName = "AtmosphereFX";
                wispPsr.sortingOrder = 7;
                wispPsr.renderMode = ParticleSystemRenderMode.Billboard;
                wispGo.SetActive(false); // Disabled by default so zero cyan/yellow orbs obscure the dormant sword!

                GladeAmbientParticlesFX gladeFx = fxRoot.AddComponent<GladeAmbientParticlesFX>();
                gladeFx.ConfigureReferences(pollenPs, null, _altarInteractableRef, new Vector3(8.5f, 2.55f, 0f));
            }
        }

        #endregion

        #region 07_Interactables_And_Spawns

        private static void BuildInteractablesAndSpawns(Transform parent)
        {
            Transform spawns = CreateGroup(parent, "Player_Spawns");
            CreateMarker(spawns, "Spawn_FromMap1A", new Vector3(-14.6f, -1.5f, 0f));
            CreateMarker(spawns, "Spawn_Checkpoint_Map1B", new Vector3(-10.8f, -2.77f, 0f));

            GameObject cp1B = new GameObject("Checkpoint_cp_map1b_glade");
            cp1B.transform.SetParent(parent, false);
            cp1B.transform.position = new Vector3(-10.8f, -1.95f, 0f);
            cp1B.AddComponent<CheckpointInteractable>().Configure(
                CheckpointManager.GladeCheckpointId, "Kiếm Tràng", "Map1B_SwordGlade", "Spawn_Checkpoint_Map1B", 1.65f, false);

            Transform interactables = CreateGroup(parent, "Interactables");
            GameObject swordAltarTrigger = CreateTriggerZone(interactables, "Interact_SwordAltar",
                new Vector3(8.5f, 2.65f, 0f), new Vector2(2.8f, 2.4f));

            SwordAltarInteractable altarData = swordAltarTrigger.AddComponent<SwordAltarInteractable>();
            altarData.altarRenderer = _altarRendererRef;
            altarData.swordGlowAuraObject = _altarGlowAuraRef;
            altarData.swordPullVfxAnimator = _altarVfxAnimatorRef;
            altarData.altarPointLight = _altarPointLightRef;
            _sprites.TryGetValue("shrine_altar_sword_64", out altarData.pedestalWithSwordSprite);
            _sprites.TryGetValue("shrine_altar_empty_64", out altarData.pedestalEmptySprite);
            _sprites.TryGetValue("shrine_sword_standalone_64", out altarData.ancientSwordSprite);
            ArenSetupEditor.EnsurePlayerPrefab();
            altarData.weaponHandSprite = ArenSetupEditor.LoadNamedSprite(ArenSetupEditor.ArenWeaponSheetPath, "wp_ancient_sword");
            altarData.weaponSlashFxSprite = ArenSetupEditor.LoadNamedSprite(ArenSetupEditor.ArenWeaponSheetPath, "fx_slash_holy");
            _altarInteractableRef = altarData;

            Transform enemySpawns = CreateGroup(parent, "EnemySpawns_Tutorial");
            CreateMarker(enemySpawns, "EnemySpawn_Slime_01", new Vector3(-6.8f,  1.2f, 0f));
            CreateMarker(enemySpawns, "EnemySpawn_Slime_02", new Vector3(-5.2f, -5.8f, 0f));
            CreateMarker(enemySpawns, "EnemySpawn_Slime_03", new Vector3(-0.8f, -7.8f, 0f));
            CreateMarker(enemySpawns, "EnemySpawn_Wolf_01",  new Vector3( 2.4f, -3.6f, 0f));
            CreateMarker(enemySpawns, "EnemySpawn_Wolf_02",  new Vector3( 5.2f, -1.2f, 0f));

            Transform portals = CreateGroup(parent, "Scene_Portals");
            GameObject portalTo1A = CreateTriggerZone(portals, "Portal_To_Map1A", new Vector3(-17.4f, -1.5f, 0f), new Vector2(1.2f, 3.0f));
            portalTo1A.AddComponent<ScenePortalTrigger>().Configure("Map1A_MocKhe", "Spawn_FromMap1B");

            Transform bounds = CreateGroup(parent, "WorldBounds_Colliders");
            CreateSolidBoundary(bounds, "Bound_North_Sealed", new Vector3(-0.5f, 12.8f, 0f), new Vector2(38.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_East_Sealed",  new Vector3(17.8f,  0.0f, 0f), new Vector2(1.0f, 27.0f));
            CreateSolidBoundary(bounds, "Bound_South_Sealed", new Vector3(-0.5f, -13.3f, 0f), new Vector2(38.0f, 1.0f));

            // West entrance gap Y = -3.0..0.0 stays open connecting back to Map 1A's east stone bridge
            CreateSolidBoundary(bounds, "Bound_West_Top",    new Vector3(-18.3f,  6.5f, 0f), new Vector2(1.0f, 13.0f));
            CreateSolidBoundary(bounds, "Bound_West_Bottom", new Vector3(-18.3f, -8.3f, 0f), new Vector2(1.0f, 10.6f));

            // === Exploration Secrets: 2 Curated Hidden Chests, 10 Breakable Crates & Wide-Field Shadow Fang Mini-Boss ===
            BuildMap1BExplorationSecretsAndMiniBoss(parent);
        }

        private static void BuildMap1BExplorationSecretsAndMiniBoss(Transform parent)
        {
            Sprite chestClosed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Props/chest_closed.png");
            Sprite chestOpen   = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Props/chest_open.png");
            Sprite crateSp     = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Props/prop_crate.png");

            Transform secretsGrp = CreateGroup(parent, "Exploration_Secrets");

            // 1. chest_1b_grove_west (NW clearing, well clear of Spawn_Checkpoint_Map1B (-10.8, -2.77) and trial arena)
            GameObject cWest = new GameObject("TreasureChest_chest_1b_grove_west");
            cWest.transform.SetParent(secretsGrp, false);
            cWest.transform.position = new Vector3(-8.8f, 4.55f, 0f);
            cWest.AddComponent<TreasureChestInteractable>().Configure(
                "chest_1b_grove_west", "Rương Rừng Tây", 80,
                new List<ChestItemReward>
                {
                    new ChestItemReward("mat_slime_gel", 2),
                    new ChestItemReward("con_moc_khe_tea", 1)
                },
                chestClosed, chestOpen);

            // 2. chest_1b_altar_back (behind Sword Altar, clear of obelisk & East alcove entrance)
            GameObject cAltar = new GameObject("TreasureChest_chest_1b_altar_back");
            cAltar.transform.SetParent(secretsGrp, false);
            cAltar.transform.position = new Vector3(9.85f, 5.45f, 0f);
            cAltar.AddComponent<TreasureChestInteractable>().Configure(
                "chest_1b_altar_back", "Rương Cổ Bệ Kiếm", 110,
                new List<ChestItemReward>
                {
                    new ChestItemReward("con_hp_potion_1", 1),
                    new ChestItemReward("lore_sword_oath", 1)
                },
                chestClosed, chestOpen);

            // 3. 10 Breakable Wooden Crates tucked along forest edges & clearings
            Vector3[] crateSpots =
            {
                new Vector3(-13.4f,  2.9f, 0f),
                new Vector3(-12.6f, -5.0f, 0f),
                new Vector3( -7.8f, -8.4f, 0f),
                new Vector3( -3.8f, -9.2f, 0f),
                new Vector3(  1.8f, -8.8f, 0f),
                new Vector3(  6.2f, -8.4f, 0f),
                new Vector3( 11.4f, -5.6f, 0f),
                new Vector3(  3.8f,  4.5f, 0f),
                new Vector3( -6.2f,  4.9f, 0f),
                new Vector3( 12.2f,  3.6f, 0f)
            };
            Transform cratesGrp = CreateGroup(secretsGrp, "Breakable_Crates");
            for (int i = 0; i < crateSpots.Length; i++)
            {
                GameObject cr = new GameObject($"BreakableCrate_{i:00}");
                cr.transform.SetParent(cratesGrp, false);
                cr.transform.position = crateSpots[i];
                cr.AddComponent<BreakableProp>().Configure(BreakablePropKind.WoodenCrate, crateSp, 1);
            }

            // 4. Seamless Wide-Field Shadow Fang Mini-Boss (triggered at Đài Kiếm by Trinh sát Sylvi's quest!)
            ShadowFangAssetLibrary sfLib = AssetDatabase.LoadAssetAtPath<ShadowFangAssetLibrary>("Assets/Resources/ShadowFangAssetLibrary.asset");
            Map1BSwordGladeAssetLibrary lib1B = AssetDatabase.LoadAssetAtPath<Map1BSwordGladeAssetLibrary>("Assets/Resources/Map1BSwordGladeAssetLibrary.asset");
            Transform sfGroup = CreateGroup(secretsGrp, "ShadowFang_WideField_Encounter");

            Vector2 landingPos = new Vector2(6.60f, -0.35f);

            // Cursed floor rune decal (dormant/hidden until surprise cutscene ignites it!)
            SpriteRenderer runeSr = null;
            if (sfLib != null && sfLib.vfxCursedRuneAltar != null)
            {
                GameObject runeGo = new GameObject("ShadowFang_CursedRuneDecal");
                runeGo.transform.SetParent(sfGroup, false);
                runeGo.transform.position = new Vector3(landingPos.x, landingPos.y, 0f);
                runeGo.transform.localScale = new Vector3(1.65f, 1.28f, 1f);
                runeSr = runeGo.AddComponent<SpriteRenderer>();
                runeSr.sprite = sfLib.vfxCursedRuneAltar;
                runeSr.color = new Color(0.92f, 0.72f, 1.0f, 0.80f);
                runeSr.sortingLayerName = "GroundDetail";
                runeSr.sortingOrder = 5;
                runeSr.enabled = false;
            }

            // Violet encounter PointLight2D (disabled until cutscene triggers!)
            GameObject lightGo = new GameObject("ShadowFang_Encounter_PointLight2D");
            lightGo.transform.SetParent(sfGroup, false);
            lightGo.transform.position = new Vector3(landingPos.x, landingPos.y + 0.45f, 0f);
            Light2D sanctumLight = lightGo.AddComponent<Light2D>();
            sanctumLight.lightType = Light2D.LightType.Point;
            sanctumLight.color = new Color(0.68f, 0.34f, 0.96f, 1f);
            sanctumLight.intensity = 0f;
            sanctumLight.pointLightInnerRadius = 0.8f;
            sanctumLight.pointLightOuterRadius = 8.2f;
            sanctumLight.falloffIntensity = 0.65f;
            sanctumLight.enabled = false;

            // Mini-Boss Chiến Lang Hắc Sương (dormant/hidden until surprise cutscene at Đài Kiếm!)
            GameObject mbGo = new GameObject("MiniBoss_ShadowFang");
            mbGo.transform.SetParent(sfGroup, false);
            mbGo.transform.position = new Vector3(landingPos.x, landingPos.y, 0f);
            SpriteRenderer bodySr = mbGo.AddComponent<SpriteRenderer>();
            if (sfLib != null && sfLib.idleFront4 != null && sfLib.idleFront4.Length > 0)
                bodySr.sprite = sfLib.idleFront4[0];
            bodySr.sortingLayerName = "Y_Sorted";
            bodySr.sortingOrder = 0;
            bodySr.enabled = false;

            GameObject shGo = new GameObject("Shadow");
            shGo.transform.SetParent(mbGo.transform, false);
            shGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            SpriteRenderer shSr = shGo.AddComponent<SpriteRenderer>();
            _sprites.TryGetValue("shadow_prop_soft_32", out Sprite softSh);
            shSr.sprite = softSh;
            shSr.color = new Color(0.08f, 0.04f, 0.14f, 0.55f);
            shSr.sortingLayerName = "GroundDetail";
            shSr.sortingOrder = 4;
            shSr.enabled = false;

            GameObject auraGo = new GameObject("Phase2_Aura");
            auraGo.transform.SetParent(mbGo.transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            auraGo.transform.localScale = new Vector3(2.4f, 2.0f, 1f);
            SpriteRenderer auraSr = auraGo.AddComponent<SpriteRenderer>();
            auraSr.sprite = softSh;
            auraSr.color = new Color(0.68f, 0.30f, 0.98f, 0.32f);
            auraSr.sortingLayerName = "Y_Sorted";
            auraSr.sortingOrder = -1;
            auraSr.enabled = false;

            CapsuleCollider2D hb = mbGo.AddComponent<CapsuleCollider2D>();
            hb.isTrigger = true;
            hb.size = new Vector2(1.45f, 1.35f);
            hb.offset = new Vector2(0f, 0.72f);
            hb.enabled = false;

            GameObject slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.SlimePrefabPath);
            ShadowFangMiniBossController mbCtrl = mbGo.AddComponent<ShadowFangMiniBossController>();
            mbCtrl.ConfigureWideFieldArena(
                sfLib, lib1B, bodySr, shSr, auraSr, runeSr, sanctumLight, slimePrefab,
                triggerPos: new Vector2(8.50f, 2.55f),
                landingPos: landingPos,
                center: new Vector2(2.60f, -0.85f),
                size: new Vector2(21.20f, 10.60f),
                chamfer: 2.20f,
                westSealCenter: new Vector2(-16.55f, -1.50f),
                westSealLen: 3.10f);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Anchors Y_Sorted props at their real opaque bottom pixel line so Aren sorts cleanly in front/behind them.
        /// Keeps visuals, colliders, and lights at identical world positions.
        /// </summary>
        private static void ApplyExactYSortAnchors(params Transform[] groups)
        {
            Dictionary<Texture2D, Texture2D> readableCopies = new Dictionary<Texture2D, Texture2D>();
            Dictionary<Sprite, float> minYCache = new Dictionary<Sprite, float>();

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
                        if (sr.gameObject.name == "_Visual" || sr.gameObject.name.StartsWith("_CastShadow", StringComparison.Ordinal)) continue;

                        Sprite sp = sr.sprite;
                        float opaMinY = GetSpriteOpaqueBottomOffsetY(sp, readableCopies, minYCache);
                        if (opaMinY <= 0.01f) continue;

                        GameObject root = sr.gameObject;
                        bool wasAltarRef = (sr == _altarRendererRef);

                        GameObject vis = new GameObject("_Visual");
                        SpriteRenderer visSr = vis.AddComponent<SpriteRenderer>();
                        visSr.sprite = sp;
                        visSr.color = sr.color;
                        visSr.flipX = sr.flipX;
                        visSr.flipY = sr.flipY;
                        visSr.sharedMaterial = sr.sharedMaterial;
                        visSr.sortingLayerName = sr.sortingLayerName;
                        visSr.sortingOrder = sr.sortingOrder;
                        visSr.spriteSortPoint = SpriteSortPoint.Pivot;

                        if (wasAltarRef) _altarRendererRef = visSr;

                        int oldOrder = sr.sortingOrder;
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

                        float scaleY = Mathf.Abs(root.transform.lossyScale.y);
                        Vector3 p = root.transform.position;
                        root.transform.position = new Vector3(p.x, p.y + opaMinY * scaleY, p.z);

                        vis.transform.SetParent(root.transform, false);
                        vis.transform.localPosition = new Vector3(0f, -opaMinY, 0f);

                        SortingGroup sg = root.GetComponent<SortingGroup>();
                        if (sg == null) sg = root.AddComponent<SortingGroup>();
                        sg.sortingLayerName = "Y_Sorted";
                        sg.sortingOrder = oldOrder;
                    }
                }
            }
            finally
            {
                foreach (Texture2D tmp in readableCopies.Values)
                    if (tmp != null) UnityEngine.Object.DestroyImmediate(tmp);
            }
        }

        private static float GetSpriteOpaqueBottomOffsetY(Sprite sp, Dictionary<Texture2D, Texture2D> readableCopies, Dictionary<Sprite, float> cache)
        {
            if (cache.TryGetValue(sp, out float cached)) return cached;

            Texture2D src = sp.texture;
            if (src == null) return 0f;
            if (!readableCopies.TryGetValue(src, out Texture2D readable))
            {
                string path = AssetDatabase.GetAssetPath(src);
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return 0f;
                readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                readable.LoadImage(File.ReadAllBytes(path));
                readableCopies[src] = readable;
            }

            Rect r = sp.textureRect;
            int x0 = Mathf.Clamp(Mathf.RoundToInt(r.x), 0, readable.width - 1);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(r.y), 0, readable.height - 1);
            int w = Mathf.Clamp(Mathf.RoundToInt(r.width), 1, readable.width - x0);
            int h = Mathf.Clamp(Mathf.RoundToInt(r.height), 1, readable.height - y0);

            Color32[] pixels = readable.GetPixels32();
            int stride = readable.width;
            int firstOpaqueRow = -1;
            for (int row = 0; row < h; row++)
            {
                int baseIdx = (y0 + row) * stride + x0;
                for (int col = 0; col < w; col++)
                {
                    if (pixels[baseIdx + col].a > 128)
                    {
                        firstOpaqueRow = row;
                        break;
                    }
                }
                if (firstOpaqueRow >= 0) break;
            }

            float pivotY = sp.pivot.y;
            float offset = (firstOpaqueRow > 0) ? (firstOpaqueRow - pivotY) / sp.pixelsPerUnit : 0f;
            cache[sp] = Mathf.Max(0f, offset);
            return cache[sp];
        }

        private static Dictionary<string, Sprite> LoadAllSprites()
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(StringComparer.Ordinal);

            // Dedicated upgraded Map 1B sheets
            LoadSpritesFromSheet(FenceSheetPath, map);
            LoadSpritesFromSheet(ShrineSheetPath, map);
            LoadSpritesFromSheet(NatureSheetPath, map);

            // Read-only Map 1A pines & EnvironmentFX overlays
            LoadSpritesFromSheet(Map1APineExtrasPath, map);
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

        private static Material GetOrCreateMap1BMaterial(string matName, string shaderName)
        {
            EnsureFolderPath(UpgradedMatFolder);
            string path = $"{UpgradedMatFolder}/{matName}.mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[BuildMap1BEditor] Shader not found: {shaderName}");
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

        private static void CreateAtmosphereSpriteOverlay(Transform parent, string name, Sprite whiteSp, Material mat, string sortingLayer, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.localScale = new Vector3(36f, 26f, 1f); // Exact playable map bounds (zero void spill!)

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = whiteSp;
            sr.sharedMaterial = mat;
            sr.color = Color.white;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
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
            Transform parent,
            string objName,
            string spriteName,
            Vector3 position,
            string sortingLayer,
            int sortingOrder,
            bool addCollider,
            Vector2? colliderSize = null,
            Vector2? colliderOffset = null)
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
            Transform parent,
            string objName,
            string spriteName,
            Vector3 position,
            string sortingLayer,
            int sortingOrder,
            Color tint,
            Vector3 localScale)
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

        private static void CreateMarker(Transform parent, string name, Vector3 position)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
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
