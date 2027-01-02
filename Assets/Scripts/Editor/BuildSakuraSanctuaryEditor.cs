using System;
using System.Collections.Generic;
using ThungLungVanMoc.Chapter2;
using ThungLungVanMoc.SakuraSanctuary;
using ThungLungVanMoc.Systems;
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
    /// Builds the large, serene 16-bit fantasy relaxation map "Thảo Nguyên Anh Đào" (Map_SakuraSanctuary.unity, 84x62):
    /// - True 16-state organic rounded garden path autotiling + concave inner-corner grass tufts (ZERO square staircase blocks!)
    /// - Illustrated 16-bit JRPG pixel-art sakura trees, Torii arches, arched cedar Koi bridge, jade tea pavilion, stone lanterns, swing, bench, wind chimes &amp; picnic set
    /// - Masterwork Ghibli/Sea-of-Stars floating-island &amp; cloud-sea sky panorama behind a warm sandstone cliff overlook terrace
    /// - Full Day/Night cycle, soft sunlight shafts, wind-blown petals/leaves settling on the ground, subtle lantern glows &amp; night fireflies
    /// </summary>
    public static class BuildSakuraSanctuaryEditor
    {
        private const string SpritesRoot = "Assets/Sprites/Environment/SakuraSanctuary";
        private const string TilesSheetPath = SpritesRoot + "/sakura_tiles_64px.png";
        private const string TreesSheetPath = SpritesRoot + "/sakura_trees_64px.png";
        private const string PropsSheetPath = SpritesRoot + "/sakura_props_64px.png";
        private const string VfxSheetPath = SpritesRoot + "/sakura_vfx_32px.png";
        private const string SpringheadGrottoPath = SpritesRoot + "/sakura_springhead_grotto.png";
        private const string SakuraLakeBedPath = SpritesRoot + "/sakura_koi_lake_stream_bed.png";
        private const string SakuraLakeMaskPath = SpritesRoot + "/sakura_koi_lake_stream_mask.png";
        private const string FlatWoodBridgePath = SpritesRoot + "/sakura_wood_bridge_flat_64px.png";
        private const string VistaSkyCleanPath = SpritesRoot + "/sakura_vista_sky_clean_64px.png";
        private const string VistaActorsPath = SpritesRoot + "/sakura_vista_actors_64px.png";
        private const string WindChimePartsPath = SpritesRoot + "/sakura_windchime_parts_64px.png";
        private const string SwingPartsPath = SpritesRoot + "/sakura_swing_parts_64px.png";

        private const string SpiritLakeSheetPath = "Assets/Sprites/Environment/Chapter1/map1a_spirit_lake_64px.png";
        private const string White4x4FallbackPath = "Assets/Sprites/Environment/Chapter1/fx_white_4x4.png";
        private const string PlayerArenPrefabPath = "Assets/Prefabs/Player/Player_Aren.prefab";

        private const string MaterialsDir = "Assets/Materials/SakuraSanctuary";
        private const string TilemapsDir = "Assets/Tilemaps/SakuraSanctuary";
        private const string VolumeProfilePath = MaterialsDir + "/Profile_SakuraSanctuary.asset";

        private const int MinX = -42;
        private const int MaxX = 41;
        private const int MinY = -31;
        private const int LandMaxY = 19;

        // Curated, cleanly separated landmark coordinates (zero prop-on-road or trunk overlap!)
        private static readonly Vector3 ReturnPortalPos = new Vector3(-5.5f, -26.8f, 0f);
        private static readonly Vector3 EntryToriiPos = new Vector3(-5.5f, -24.2f, 0f);
        private static readonly Vector3 SpawnFrom1APos = new Vector3(-5.5f, -19.8f, 0f);
        private static readonly Vector3 SpawnFrom2DPos = new Vector3(-2.6f, -19.8f, 0f);
        private static readonly Vector3 CampfirePos = new Vector3(1.5f, -3.5f, 0f);
        private static readonly Vector3 SwingClearingPos = new Vector3(-23.0f, 2.4f, 0f);
        private static readonly Vector3 WishShrinePos = new Vector3(-26.5f, 11.4f, 0f);
        private static readonly Vector3 TeaPavilionPos = new Vector3(24.0f, 6.6f, 0f);
        private static readonly Vector3 KoiLakeCenter = new Vector3(19.0f, -14.5f, 0f);
        private static readonly Vector3 OverlookToriiPos = new Vector3(0.0f, 11.6f, 0f);
        private static readonly Vector3 OverlookBenchPos = new Vector3(0.0f, 17.8f, 0f);

        private static Dictionary<string, Sprite> _sprites;
        private static Material _litPropMat;
        private static Material _foliageSwayMat;

        private readonly struct SliceSpec
        {
            public readonly string Name;
            public readonly int X, Y, W, H;
            public readonly Vector2 Pivot;

            public SliceSpec(string name, int x, int y, int w, int h, float px = 0.5f, float py = 0.5f)
            {
                Name = name; X = x; Y = y; W = w; H = h; Pivot = new Vector2(px, py);
            }
        }

        [MenuItem("ThungLungVanMoc/Sakura Sanctuary/Build Map Sakura Sanctuary")]
        public static void BuildSakuraSanctuary()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Thảo Nguyên Anh Đào", "Importing & slicing upgraded 16-bit Sakura assets...", 0.10f);
                EnsureFolderPath(MaterialsDir);
                EnsureFolderPath(TilemapsDir);
                EnsureAllSakuraSheetsSliced();
                LoadAllSprites();
                PrepareMaterials();

                PixelArtSetupTool.ConfigureSortingLayers();
                PixelArtSetupTool.ConfigureYSorting();

                EditorUtility.DisplayProgressBar("Build Thảo Nguyên Anh Đào", "Creating scene & masterwork sky horizon...", 0.24f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                camObj.transform.position = new Vector3(SpawnFrom1APos.x, SpawnFrom1APos.y, -10f);
                Camera cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5.4f;
                cam.backgroundColor = new Color(118f / 255f, 178f / 255f, 236f / 255f, 1f);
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
                camFollow.ConfigureBounds(new Vector2(-39.5f, -29.0f), new Vector2(39.5f, 29.6f));

                GameObject lightObj = new GameObject("Global Light 2D");
                Light2D globalLight = lightObj.AddComponent<Light2D>();
                globalLight.lightType = Light2D.LightType.Global;
                globalLight.color = new Color(1.00f, 0.96f, 0.88f, 1f);
                globalLight.intensity = 0.96f;

                GameObject volObj = new GameObject("SakuraSanctuary_PostProcess_Volume");
                Volume vol = volObj.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 10f;
                vol.sharedProfile = EnsureBrightSereneVolumeProfile();

                GameObject grp00Vista = new GameObject("00_Northern_Fantasy_Vista");
                GameObject grp01Grid = new GameObject("01_Grid_And_Tilemaps");
                GameObject grp02Structures = new GameObject("02_Architecture_And_Lake");
                GameObject grp03Nature = new GameObject("03_SakuraGrove_And_Meadow");
                GameObject grp04Props = new GameObject("04_ChillSpots_And_Lanterns");
                GameObject grp05Shadows = new GameObject("05_Shadows_And_SunOverlay");
                GameObject grp06Atmosphere = new GameObject("06_Petals_Sunbeams_Fireflies");
                GameObject grp07Interactables = new GameObject("07_Campfire_Portals_Spawns");

                // 1. Masterwork Illustrated Fantasy Sky Horizon Panorama + Subtle Drifting Cloud Sea
                BuildNorthernFantasyVista(grp00Vista.transform);

                // 2. Silky Meadow + 16-State Organic Curved Auto-Tiled Garden Paths + Warm Sandstone Overlook Terrace
                EditorUtility.DisplayProgressBar("Build Thảo Nguyên Anh Đào", "Painting organic curved garden trails & sandstone overlook...", 0.40f);
                BuildTilemapsAndWorldBounds(grp01Grid.transform);

                // 3. Architecture & Transparent Reflective Koi Mirror Lake + Arched Vermilion-Cedar Bridge
                EditorUtility.DisplayProgressBar("Build Thảo Nguyên Anh Đào", "Building Koi Mirror Lake, Cedar Bridge & Torii Arches...", 0.56f);
                List<Light2D> lanternLights = new List<Light2D>();
                List<SpriteRenderer> lanternHalos = new List<SpriteRenderer>();
                BuildArchitectureAndKoiLake(grp02Structures.transform, lanternLights, lanternHalos);

                // 4. Multi-Scale Illustrated Sakura Forest & Wildflower Meadow
                EditorUtility.DisplayProgressBar("Build Thảo Nguyên Anh Đào", "Planting multi-scale 16-bit Sakura Grove & wildflower hills...", 0.70f);
                int treeCount = BuildSakuraForestAndMeadow(grp03Nature.transform);

                // 5. Curated Chill Props, Interactive Viewpoints ([E] Ngồi ngắm cảnh) & Subtle Warm Lanterns
                BuildChillPropsViewpointsAndLanterns(grp04Props.transform, lanternLights, lanternHalos);

                // 6. Soft Spring Cast Shadows, Foliage Wind Sway & Gentle Sun Wash
                EditorUtility.DisplayProgressBar("Build Thảo Nguyên Anh Đào", "Applying spring shadows, foliage breeze & falling petals...", 0.84f);
                int swayCount = BuildShadowsSwayAndSunOverlays(
                    grp05Shadows.transform,
                    grp02Structures.transform,
                    grp03Nature.transform,
                    grp04Props.transform);

                // 7. Wind-Driven Falling & Ground-Settling Petals/Leaves, Soft Sunbeams & Night Fireflies
                BuildPetalsSunbeamsAndFireflies(grp06Atmosphere.transform, lanternLights, lanternHalos);

                // 8. Campfire Checkpoint, Spawns, Return Portal, Player_Aren & Audio/TimeOfDay
                BuildSpawnsCampfireAndPortals(grp07Interactables.transform);

                GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerArenPrefabPath);
                if (playerPrefab != null)
                {
                    GameObject playerInst = PrefabUtility.InstantiatePrefab(playerPrefab) as GameObject;
                    if (playerInst != null)
                    {
                        playerInst.name = "Player_Aren";
                        playerInst.transform.position = SpawnFrom1APos;
                    }
                }

                Chapter1AudioSetupEditor.AttachAudioSystemToActiveScene();
                EnsureGameTimeOfDayInScene();

                foreach (LakeWaterReflector r in grp02Structures.GetComponentsInChildren<LakeWaterReflector>(true))
                    if (r != null) r.RebuildStaticReflections();
                foreach (SpiritLakeController lake in grp02Structures.GetComponentsInChildren<SpiritLakeController>(true))
                    if (lake != null) lake.ApplyVisualState();

                EditorUtility.DisplayProgressBar("Build Thảo Nguyên Anh Đào", "Saving Map_SakuraSanctuary.unity...", 0.95f);
                EditorSceneManager.SaveScene(scene, SakuraSanctuaryConstants.ScenePath);
                EnsureSceneInBuildSettings(SakuraSanctuaryConstants.ScenePath);
                AssetDatabase.SaveAssets();

                Debug.Log($"[BuildSakuraSanctuaryEditor] Built upgraded {SakuraSanctuaryConstants.ScenePath}! Trees={treeCount}, Sway={swayCount}, Lanterns={lanternLights.Count}");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("ThungLungVanMoc/Sakura Sanctuary/Wire Map1A & Map2D Portals")]
        public static void WireWorldPortals()
        {
            EnsureAllSakuraSheetsSliced();
            LoadAllSprites();
            PrepareMaterials();
            EnsureSceneInBuildSettings(SakuraSanctuaryConstants.ScenePath);

            string prevScenePath = SceneManager.GetActiveScene().path;
            try
            {
                WireMap1ASakuraGate();
                WireMap2DSakuraWaystone();
                AssetDatabase.SaveAssets();
                Debug.Log("[BuildSakuraSanctuaryEditor] Wired upgraded Sakura Sanctuary portals into Map1A_MocKhe & Map2D_AncientTreeArena!");
            }
            finally
            {
                if (!string.IsNullOrEmpty(prevScenePath) && System.IO.File.Exists(prevScenePath))
                    EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }
        }

        private static void WireMap1ASakuraGate()
        {
            const string map1APath = "Assets/Scenes/Map1A_MocKhe.unity";
            if (!System.IO.File.Exists(map1APath)) return;

            Scene sc = EditorSceneManager.OpenScene(map1APath, OpenSceneMode.Single);
            if (!sc.IsValid()) return;

            GameObject existing = GameObject.Find("SakuraSanctuary_EntranceGate_Map1A");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
            GameObject existingSpawn = GameObject.Find(SakuraSanctuaryConstants.Map1AReturnSpawnMarker);
            if (existingSpawn != null) UnityEngine.Object.DestroyImmediate(existingSpawn);

            // Wide-open sunlit flat green clearing on Map1A SW meadow (zero overlap with pines, terrace cliffs, or river!)
            Vector3 chosenPos = new Vector3(-24.8f, -16.8f, 0f);

            GameObject root = new GameObject("SakuraSanctuary_EntranceGate_Map1A");
            root.transform.position = chosenPos;

            GameObject spawnMarker = new GameObject(SakuraSanctuaryConstants.Map1AReturnSpawnMarker);
            spawnMarker.transform.position = chosenPos + new Vector3(0f, -2.0f, 0f);

            if (_sprites.TryGetValue("sakura_torii_arch", out Sprite toriiSp))
            {
                GameObject arch = new GameObject("SakuraGate_ToriiVisual");
                arch.transform.SetParent(root.transform, false);
                arch.transform.localScale = new Vector3(1.18f, 1.18f, 1f);
                SpriteRenderer sr = arch.AddComponent<SpriteRenderer>();
                sr.sprite = toriiSp;
                if (_litPropMat != null) sr.sharedMaterial = _litPropMat;
                sr.sortingLayerName = "Y_Sorted";
                sr.sortingOrder = 0;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;

                AddChildBox(arch.transform, "PillarCol_L", new Vector2(-1.05f, 0.02f), new Vector2(0.46f, 0.34f));
                AddChildBox(arch.transform, "PillarCol_R", new Vector2( 1.05f, 0.02f), new Vector2(0.46f, 0.34f));
            }

            // One dainty cherry blossom sapling right beside the open eastern flank + stone lantern + soft pink petal carpet
            if (_sprites.TryGetValue("sakura_tree_young", out Sprite sapSp))
            {
                GameObject sap = PlaceSimpleDecor(root.transform, "SakuraGate_SaplingR", sapSp, new Vector3(3.10f, 0.15f, 0f), 1.05f, "Y_Sorted", 0, _foliageSwayMat);
                sap.AddComponent<SakuraFoliageSwayBinder>().ApplyUvRect();
            }
            if (_sprites.TryGetValue("sakura_stone_lantern", out Sprite toroSp))
                PlaceSimpleDecor(root.transform, "SakuraGate_StoneLanternL", toroSp, new Vector3(-2.65f, -0.15f, 0f), 0.84f, "Y_Sorted", 0, _litPropMat);
            if (_sprites.TryGetValue("petal_carpet_2", out Sprite carpetSp))
                PlaceSimpleDecor(root.transform, "SakuraGate_PetalCarpet", carpetSp, new Vector3(0f, -0.35f, 0f), 1.85f, "GroundDetail", 4, null);

            GameObject lGo = new GameObject("SakuraGate_WarmLight");
            lGo.transform.SetParent(root.transform, false);
            lGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            Light2D gl = lGo.AddComponent<Light2D>();
            gl.lightType = Light2D.LightType.Point;
            gl.color = new Color(1.00f, 0.82f, 0.88f, 1f);
            gl.intensity = 0.58f;
            gl.pointLightInnerRadius = 0.4f;
            gl.pointLightOuterRadius = 3.4f;

            GameObject portalGo = new GameObject("Portal_To_SakuraSanctuary");
            portalGo.transform.SetParent(root.transform, false);
            portalGo.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            BoxCollider2D trig = portalGo.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(2.4f, 1.8f);
            Chapter2PortalTrigger portal = portalGo.AddComponent<Chapter2PortalTrigger>();
            portal.Configure(
                SakuraSanctuaryConstants.SceneName,
                SakuraSanctuaryConstants.SpawnFromMap1A,
                useInteractPrompt: true,
                promptLabel: "[E] Ghé thăm Thảo Nguyên Anh Đào",
                placeholderMsg: "Không tìm thấy scene Thảo Nguyên Anh Đào!");

            EditorSceneManager.SaveScene(sc, map1APath);
        }

        private static void WireMap2DSakuraWaystone()
        {
            const string map2DPath = "Assets/Scenes/Map2D_AncientTreeArena.unity";
            if (!System.IO.File.Exists(map2DPath)) return;

            Scene sc = EditorSceneManager.OpenScene(map2DPath, OpenSceneMode.Single);
            if (!sc.IsValid()) return;

            GameObject existing = GameObject.Find("SakuraSanctuary_PostBossWaystone_Map2D");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            GameObject parentAnchor = GameObject.Find("PostBoss_Sanctuary_Campfire");
            if (parentAnchor == null) parentAnchor = GameObject.Find("North_Chapter3_MirrorLake_Portal");

            GameObject ws = new GameObject("SakuraSanctuary_PostBossWaystone_Map2D");
            if (parentAnchor != null && parentAnchor.transform.parent != null)
            {
                ws.transform.SetParent(parentAnchor.transform.parent, false);
                ws.transform.position = parentAnchor.transform.position + new Vector3(3.4f, -0.4f, 0f);
                if (parentAnchor.name == "North_Chapter3_MirrorLake_Portal")
                {
                    ws.transform.SetParent(parentAnchor.transform, false);
                    ws.transform.localPosition = new Vector3(4.2f, -1.6f, 0f);
                }
            }
            else
            {
                ws.transform.position = new Vector3(4.4f, 6.2f, 0f);
            }

            if (_sprites.TryGetValue("sakura_waystone_portal", out Sprite wsSp))
            {
                GameObject vis = new GameObject("WaystoneVisual");
                vis.transform.SetParent(ws.transform, false);
                vis.transform.localScale = new Vector3(0.68f, 0.68f, 1f);
                SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
                sr.sprite = wsSp;
                if (_litPropMat != null) sr.sharedMaterial = _litPropMat;
                sr.sortingLayerName = "GroundDetail";
                sr.sortingOrder = 5;
            }

            BoxCollider2D trig = ws.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(2.2f, 1.8f);
            Chapter2PortalTrigger portal = ws.AddComponent<Chapter2PortalTrigger>();
            portal.Configure(
                SakuraSanctuaryConstants.SceneName,
                SakuraSanctuaryConstants.SpawnFromMap2D,
                useInteractPrompt: true,
                promptLabel: "[E] Dạo bước đến Thảo Nguyên Anh Đào",
                placeholderMsg: "Không tìm thấy scene Thảo Nguyên Anh Đào!");

            EditorSceneManager.SaveScene(sc, map2DPath);
        }

        // =====================================================================
        // 1. LIVING MULTI-LAYER FANTASY SKY WORLD (MOVING CLOUDS + REAL FLOATING ISLANDS!)
        // =====================================================================
        private static void BuildNorthernFantasyVista(Transform parent)
        {
            Material unlitMat = GetOrCreateMaterial("Mat_Sakura_VistaUnlit", "Sprites/Default");
            // Standalone soft orb texture (NEVER raw multi-sprite sheet!) so waterfall & mist particles look silky clean!
            Material wfAddMat = GetOrCreateAdditiveParticleMat("Mat_Sakura_SkyWaterfallAdd", "vfx_sun_mote");
            Material petalMat = GetOrCreateMaterial("Mat_Sakura_SkyIslandPetals", "Sprites/Default");

            // A. Clean Full-Width Pixel-Art Alpine Sky & Snow-Capped Mountains Backdrop (NO static islands!)
            Transform skyGrp = CreateGroup(parent, "Vista_SkyAndMountains");
            skyGrp.position = new Vector3(0f, 24.4f, 0f); // Spans Y = 17.4 .. 31.4 at scale 2.0 (mountains framed cleanly at Y = 22..26, blue sky above!)
            List<SpriteRenderer> skySrs = new List<SpriteRenderer>();
            if (_sprites.TryGetValue("vista_sky_clean", out Sprite skySp))
            {
                const float skyScale = 2.0f;
                const float skyW = 14.0f * skyScale;
                for (int i = -1; i <= 1; i++)
                {
                    GameObject go = new GameObject($"AlpineSkyBackdrop_{i + 1}");
                    go.transform.SetParent(skyGrp, false);
                    go.transform.localPosition = new Vector3(i * (skyW - 0.08f), 0f, 0f);
                    go.transform.localScale = new Vector3(skyScale, skyScale, 1f);
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = skySp;
                    sr.flipX = (i != 0);
                    if (unlitMat != null) sr.sharedMaterial = unlitMat;
                    sr.sortingLayerName = "Background";
                    sr.sortingOrder = -60;
                    skySrs.Add(sr);
                }
            }

            // B. Night Celestial Layer: Glowing Pixel Crescent Moon + Softly Twinkling Stars
            Transform celestialGrp = CreateGroup(parent, "Vista_CelestialNight");
            celestialGrp.position = Vector3.zero;
            SpriteRenderer moonSr = null;
            if (_sprites.TryGetValue("vista_crescent_moon", out Sprite moonSp))
            {
                GameObject mGo = new GameObject("Night_CrescentMoon");
                mGo.transform.SetParent(celestialGrp, false);
                mGo.transform.localPosition = new Vector3(4.6f, 27.6f, 0f);
                mGo.transform.localScale = Vector3.one * 1.15f;
                moonSr = mGo.AddComponent<SpriteRenderer>();
                moonSr.sprite = moonSp;
                moonSr.color = new Color(1f, 0.97f, 0.86f, 0f);
                if (unlitMat != null) moonSr.sharedMaterial = unlitMat;
                moonSr.sortingLayerName = "Background";
                moonSr.sortingOrder = -54;
            }
            List<SpriteRenderer> starSrs = new List<SpriteRenderer>();
            if (_sprites.TryGetValue("vista_star_twinkle", out Sprite starSp))
            {
                (float x, float y, float sc)[] stars =
                {
                    (-11.4f, 28.4f, 0.65f), (-8.8f, 27.2f, 0.50f), (-6.2f, 28.8f, 0.72f), (-3.6f, 27.5f, 0.48f),
                    ( -1.2f, 28.5f, 0.62f), ( 1.4f, 27.9f, 0.55f), ( 2.8f, 28.9f, 0.70f), ( 6.8f, 28.4f, 0.60f),
                    (  9.2f, 27.4f, 0.52f), (11.6f, 28.6f, 0.68f), (-14.2f, 27.8f, 0.58f), (14.4f, 27.9f, 0.58f),
                };
                for (int i = 0; i < stars.Length; i++)
                {
                    GameObject stGo = new GameObject($"NightStar_{i:00}");
                    stGo.transform.SetParent(celestialGrp, false);
                    stGo.transform.localPosition = new Vector3(stars[i].x, stars[i].y, 0f);
                    stGo.transform.localScale = Vector3.one * stars[i].sc;
                    SpriteRenderer sr = stGo.AddComponent<SpriteRenderer>();
                    sr.sprite = starSp;
                    sr.color = new Color(0.96f, 0.98f, 1f, 0f);
                    if (unlitMat != null) sr.sharedMaterial = unlitMat;
                    sr.sortingLayerName = "Background";
                    sr.sortingOrder = -55;
                    starSrs.Add(sr);
                }
            }

            // C. Layer 1 Drifting High Sky Clouds (Seamless 3-copy wrap across 42u -> continuous motion!)
            const float highWrap = 42f;
            Transform highCloudsGrp = CreateGroup(parent, "Vista_HighDriftingClouds");
            highCloudsGrp.position = Vector3.zero;
            List<SpriteRenderer> highCloudSrs = new List<SpriteRenderer>();
            (string sp, float x, float y, float sc, bool flip)[] highPattern =
            {
                ("vista_cloud_puff_a",  2.5f, 27.6f, 1.05f, false),
                ("vista_cloud_puff_c", 11.8f, 26.8f, 0.98f, false),
                ("vista_cloud_puff_b", 21.2f, 28.1f, 1.12f, true),
                ("vista_cloud_puff_a", 30.6f, 27.0f, 0.94f, true),
                ("vista_cloud_puff_c", 38.4f, 27.8f, 1.06f, false),
            };
            for (int copy = -1; copy <= 1; copy++)
            {
                float baseX = copy * highWrap - highWrap * 0.5f;
                for (int i = 0; i < highPattern.Length; i++)
                {
                    if (!_sprites.TryGetValue(highPattern[i].sp, out Sprite sp)) continue;
                    GameObject cGo = new GameObject($"HighCloud_C{copy + 1}_{i}");
                    cGo.transform.SetParent(highCloudsGrp, false);
                    cGo.transform.localPosition = new Vector3(baseX + highPattern[i].x, highPattern[i].y, 0f);
                    cGo.transform.localScale = Vector3.one * highPattern[i].sc;
                    SpriteRenderer sr = cGo.AddComponent<SpriteRenderer>();
                    sr.sprite = sp;
                    sr.flipX = highPattern[i].flip;
                    sr.color = new Color(1f, 0.99f, 0.98f, 0.92f);
                    if (unlitMat != null) sr.sharedMaterial = unlitMat;
                    sr.sortingLayerName = "Background";
                    sr.sortingOrder = -48;
                    highCloudSrs.Add(sr);
                }
            }

            // D. Layer 2 Mid Drifting Cumulus Cloud-Sea (drifts continuously BEHIND hero floating islands!)
            const float midWrap = 40f;
            Transform midCloudsGrp = CreateGroup(parent, "Vista_MidDriftingCloudSea");
            midCloudsGrp.position = Vector3.zero;
            List<SpriteRenderer> midCloudSrs = new List<SpriteRenderer>();
            (string sp, float x, float y, float sc, bool flip)[] midPattern =
            {
                ("vista_cloud_bank_a",  4.0f, 22.0f, 1.24f, false),
                ("vista_cloud_bank_b", 14.5f, 22.3f, 1.32f, false),
                ("vista_cloud_bank_c", 25.0f, 21.8f, 1.28f, false),
                ("vista_cloud_bank_a", 35.0f, 22.2f, 1.22f, true),
            };
            for (int copy = -1; copy <= 1; copy++)
            {
                float baseX = copy * midWrap - midWrap * 0.5f;
                for (int i = 0; i < midPattern.Length; i++)
                {
                    if (!_sprites.TryGetValue(midPattern[i].sp, out Sprite sp)) continue;
                    GameObject cGo = new GameObject($"MidCloudSea_C{copy + 1}_{i}");
                    cGo.transform.SetParent(midCloudsGrp, false);
                    cGo.transform.localPosition = new Vector3(baseX + midPattern[i].x, midPattern[i].y, 0f);
                    cGo.transform.localScale = Vector3.one * midPattern[i].sc;
                    SpriteRenderer sr = cGo.AddComponent<SpriteRenderer>();
                    sr.sprite = sp;
                    sr.flipX = midPattern[i].flip;
                    sr.color = new Color(1f, 0.98f, 0.97f, 0.95f);
                    if (unlitMat != null) sr.sharedMaterial = unlitMat;
                    sr.sortingLayerName = "Background";
                    sr.sortingOrder = -34;
                    midCloudSrs.Add(sr);
                }
            }

            // E. Real Independent Levitating Floating Sakura Islands (Far Islets + 2 Hero Islands + Outer Flanks!)
            Transform islandsGrp = CreateGroup(parent, "Vista_FloatingSakuraIslands");
            islandsGrp.position = Vector3.zero;
            List<SakuraFantasyVistaParallax.FloatingIslandActor> islandActors = new List<SakuraFantasyVistaParallax.FloatingIslandActor>();

            // Helper to spawn an independent bobbing floating island actor
            GameObject SpawnIsland(string name, string spName, Vector3 pos, float scale, bool flipX, int order,
                float parallax, float bobAmp, float bobSpd, float bobPhase, float driftAmp, float driftSpd)
            {
                if (!_sprites.TryGetValue(spName, out Sprite sp)) return null;
                GameObject go = new GameObject(name);
                go.transform.SetParent(islandsGrp, false);
                go.transform.position = pos;
                go.transform.localScale = new Vector3(scale, scale, 1f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.flipX = flipX;
                if (unlitMat != null) sr.sharedMaterial = unlitMat;
                sr.sortingLayerName = "Background";
                sr.sortingOrder = order;
                islandActors.Add(new SakuraFantasyVistaParallax.FloatingIslandActor
                {
                    islandTransform = go.transform,
                    spriteRenderer = sr,
                    parallaxFactor = parallax,
                    bobAmplitude = bobAmp,
                    bobSpeed = bobSpd,
                    bobPhase = bobPhase,
                    driftAmplitude = driftAmp,
                    driftSpeed = driftSpd
                });
                return go;
            }

            // 3 Distant Mini Floating Sakura Islets behind mid cloud-sea (order -42)
            SpawnIsland("FarFloatingIslet_West",   "vista_island_far_small", new Vector3(-12.2f, 24.4f, 0f), 0.66f, false, -42, 0.54f, 0.20f, 0.62f, 0.8f, 0.10f, 0.26f);
            SpawnIsland("FarFloatingIslet_Center", "vista_island_far_small", new Vector3( -0.2f, 24.8f, 0f), 0.58f, true,  -42, 0.58f, 0.18f, 0.78f, 2.2f, 0.08f, 0.30f);
            SpawnIsland("FarFloatingIslet_East",   "vista_island_far_small", new Vector3( 12.4f, 24.4f, 0f), 0.68f, true,  -42, 0.54f, 0.22f, 0.56f, 4.1f, 0.10f, 0.24f);

            // 2 Hero Floating Sakura Sky Islands framed 100% clear below HUD icons & proudly above the billowing cloud sea (order -28)!
            GameObject westHero = SpawnIsland(
                "HeroFloatingIsland_WestTorii", "vista_island_west_torii",
                new Vector3(-6.8f, 22.8f, 0f), 1.24f, false, -28,
                parallax: 0.34f, bobAmp: 0.26f, bobSpd: 0.74f, bobPhase: 0.4f, driftAmp: 0.14f, driftSpd: 0.32f);
            if (westHero != null && petalMat != null && _sprites.TryGetValue("vfx_sakura_petal_a", out Sprite wPetSp))
            {
                ParticleSystem wPetals = CreateSafeParticleSystem(
                    westHero.transform, "PS_WestIslandPetals", petalMat, "Background", -27,
                    area: new Vector2(3.4f, 1.0f), rate: 5f, lifeMin: 2.2f, lifeMax: 3.8f,
                    sizeMin: 0.12f, sizeMax: 0.20f,
                    colA: new Color(1.00f, 0.84f, 0.90f, 0.92f),
                    colB: new Color(1.00f, 0.72f, 0.84f, 0.80f),
                    vx: new Vector2(0.42f, 0.88f), vy: new Vector2(-0.52f, -0.20f));
                wPetals.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                var tsa = wPetals.textureSheetAnimation;
                tsa.enabled = true;
                tsa.mode = ParticleSystemAnimationMode.Sprites;
                tsa.AddSprite(wPetSp);
                if (_sprites.TryGetValue("vfx_sakura_petal_b", out Sprite wPetSp2)) tsa.AddSprite(wPetSp2);
            }

            GameObject eastHero = SpawnIsland(
                "HeroFloatingIsland_EastWaterfall", "vista_island_east_falls",
                new Vector3(6.8f, 22.9f, 0f), 1.24f, false, -28,
                parallax: 0.32f, bobAmp: 0.28f, bobSpd: 0.68f, bobPhase: 2.7f, driftAmp: 0.14f, driftSpd: 0.28f);
            if (eastHero != null && wfAddMat != null)
            {
                // Sparkling live cascading waterfall stream plunging off East Island's painted waterfall tip into the moving clouds!
                ParticleSystem eFalls = CreateSafeParticleSystem(
                    eastHero.transform, "PS_EastIslandWaterfall", wfAddMat, "Background", -27,
                    area: new Vector2(0.24f, 0.10f), rate: 28f, lifeMin: 0.75f, lifeMax: 1.25f,
                    sizeMin: 0.18f, sizeMax: 0.34f,
                    colA: new Color(0.84f, 0.98f, 1.00f, 0.78f),
                    colB: new Color(0.56f, 0.90f, 1.00f, 0.45f),
                    vx: new Vector2(-0.06f, 0.10f), vy: new Vector2(-1.65f, -1.10f));
                eFalls.transform.localPosition = new Vector3(0.46f, -1.25f, 0f);

                // Soft glowing waterfall mist plume where the cascade dissolves into the cloud sea below!
                ParticleSystem eMist = CreateSafeParticleSystem(
                    eastHero.transform, "PS_EastIslandWaterfallMist", wfAddMat, "Background", -26,
                    area: new Vector2(0.75f, 0.22f), rate: 12f, lifeMin: 0.9f, lifeMax: 1.6f,
                    sizeMin: 0.40f, sizeMax: 0.72f,
                    colA: new Color(0.96f, 0.99f, 1.00f, 0.42f),
                    colB: new Color(0.86f, 0.95f, 1.00f, 0.16f),
                    vx: new Vector2(0.18f, 0.55f), vy: new Vector2(0.06f, 0.26f));
                eMist.transform.localPosition = new Vector3(0.48f, -2.05f, 0f);
            }

            // 2 Outer Flanking Floating Islands for players walking to the West/East ends of the cliff terrace
            SpawnIsland("FlankFloatingIsland_FarWest", "vista_island_east_falls", new Vector3(-18.2f, 23.3f, 0f), 1.08f, true,  -29, 0.36f, 0.25f, 0.64f, 1.5f, 0.12f, 0.28f);
            SpawnIsland("FlankFloatingIsland_FarEast", "vista_island_west_torii", new Vector3( 18.4f, 23.2f, 0f), 1.08f, true,  -29, 0.36f, 0.24f, 0.70f, 3.6f, 0.12f, 0.30f);

            // F. Layer 3 Foreground Fast-Drifting Billowing Cloud-Sea (glides right IN FRONT of island bases & behind balustrade!)
            const float frontWrap = 40f;
            Transform frontCloudsGrp = CreateGroup(parent, "Vista_FrontDriftingCloudSea");
            frontCloudsGrp.position = Vector3.zero;
            List<SpriteRenderer> frontCloudSrs = new List<SpriteRenderer>();
            (string sp, float x, float y, float sc, bool flip)[] frontPattern =
            {
                ("vista_cloud_bank_b",  2.0f, 20.0f, 1.18f, true),
                ("vista_cloud_bank_c", 12.2f, 19.7f, 1.14f, false),
                ("vista_cloud_bank_a", 22.8f, 20.1f, 1.22f, false),
                ("vista_cloud_bank_b", 33.2f, 19.8f, 1.16f, false),
            };
            for (int copy = -1; copy <= 1; copy++)
            {
                float baseX = copy * frontWrap - frontWrap * 0.5f;
                for (int i = 0; i < frontPattern.Length; i++)
                {
                    if (!_sprites.TryGetValue(frontPattern[i].sp, out Sprite sp)) continue;
                    GameObject cGo = new GameObject($"FrontCloudSea_C{copy + 1}_{i}");
                    cGo.transform.SetParent(frontCloudsGrp, false);
                    cGo.transform.localPosition = new Vector3(baseX + frontPattern[i].x, frontPattern[i].y, 0f);
                    cGo.transform.localScale = Vector3.one * frontPattern[i].sc;
                    SpriteRenderer sr = cGo.AddComponent<SpriteRenderer>();
                    sr.sprite = sp;
                    sr.flipX = frontPattern[i].flip;
                    sr.color = new Color(1f, 0.99f, 0.98f, 0.96f);
                    if (unlitMat != null) sr.sharedMaterial = unlitMat;
                    sr.sortingLayerName = "Background";
                    sr.sortingOrder = -22;
                    frontCloudSrs.Add(sr);
                }
            }

            SakuraFantasyVistaParallax vistaCtrl = parent.gameObject.AddComponent<SakuraFantasyVistaParallax>();
            vistaCtrl.ConfigureLivingVista(
                skyGrp, skySrs.ToArray(),
                highCloudsGrp, highCloudSrs.ToArray(), highSpd: 0.28f, highWrap: highWrap,
                midCloudsGrp, midCloudSrs.ToArray(), midSpd: 0.52f, midWrap: midWrap,
                frontCloudsGrp, frontCloudSrs.ToArray(), frontSpd: 0.86f, frontWrap: frontWrap,
                islandActors.ToArray(),
                celestialGrp, moonSr, starSrs.ToArray());
        }

        // =====================================================================
        // 2. SILKY MEADOW, TRUE 16-STATE ORGANIC CURVED ROADS & SANDSTONE OVERLOOK
        // =====================================================================
        private static void BuildTilemapsAndWorldBounds(Transform parent)
        {
            GameObject gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(parent, false);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            Tilemap tmGround = CreateTilemap(gridGo.transform, "Tilemap_Ground", "Ground", 0, _litPropMat);
            Tilemap tmPaths = CreateTilemap(gridGo.transform, "Tilemap_Road", "GroundDetail", 1, _litPropMat);
            Tilemap tmPathInnerN = CreateTilemap(gridGo.transform, "Tilemap_RoadInnerCurvesN", "GroundDetail", 2, _litPropMat);
            Tilemap tmPathInnerS = CreateTilemap(gridGo.transform, "Tilemap_RoadInnerCurvesS", "GroundDetail", 2, _litPropMat);
            Tilemap tmBalcony = CreateTilemap(gridGo.transform, "Tilemap_OverlookBalcony", "GroundDetail", 3, _litPropMat);
            Tilemap tmBalustrade = CreateTilemap(gridGo.transform, "Tilemap_OverlookBalustrade", "Props_Low", 4, _litPropMat);

            Tile[] grassPlain = { GetTile("grass_0"), GetTile("grass_1"), GetTile("grass_2"), GetTile("grass_3") };
            Tile[] grassPetals = { GetTile("grass_petals_0"), GetTile("grass_petals_1") };
            Tile[] grassFlowers = { GetTile("grass_flowers_0"), GetTile("grass_flowers_1") };

            Tile[] roadMasks = new Tile[16];
            for (int m = 0; m < 16; m++) roadMasks[m] = GetTile($"road_mask_{m}");
            Tile[] roadCenterVars = { roadMasks[15], GetTile("road_center_1"), GetTile("road_center_2"), GetTile("road_center_3") };
            Tile innerNE = GetTile("road_inner_ne");
            Tile innerSE = GetTile("road_inner_se");
            Tile innerSW = GetTile("road_inner_sw");
            Tile innerNW = GetTile("road_inner_nw");

            Tile rimGrass = GetTile("rim_grass");
            Tile[] terraceSlabs = { GetTile("terrace_0"), GetTile("terrace_1"), GetTile("terrace_2") };
            Tile terraceSouthGrass = GetTile("terrace_3");
            Tile terraceMedallion = GetTile("terrace_medallion");
            Tile balL = GetTile("balustrade_l");
            Tile balM = GetTile("balustrade_m");
            Tile balR = GetTile("balustrade_r");

            // Step A: Paint base meadow ground + compute smooth organic road grid!
            int wCount = MaxX - MinX + 1;
            int hCount = LandMaxY - MinY + 1;
            bool[,] roadGrid = new bool[wCount, hCount];

            for (int y = MinY; y <= LandMaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    int h = Math.Abs(x * 73856093 ^ y * 19349663);

                    if (y == LandMaxY)
                    {
                        // North cliff rim: scalloped grass cliff outside overlook; transparent chasm behind the overlook balustrade!
                        if (x < -12 || x > 11)
                            tmGround.SetTile(new Vector3Int(x, y, 0), rimGrass);
                        continue;
                    }

                    Tile gTile;
                    if (x < -8 && (h % 5 < 3))
                        gTile = grassPetals[h % grassPetals.Length];
                    else if (x >= -6 && x <= 32 && y >= -12 && y <= 14 && (h % 4 == 0))
                        gTile = grassFlowers[h % grassFlowers.Length];
                    else if (y > 10 && (h % 4 == 0))
                        gTile = grassPetals[h % grassPetals.Length];
                    else
                        gTile = grassPlain[h % grassPlain.Length];

                    tmGround.SetTile(new Vector3Int(x, y, 0), gTile);

                    roadGrid[x - MinX, y - MinY] = IsGardenPathCell(x, y);
                }
            }

            // Step B: Auto-tile EVERY road cell with its exact 4-bit cardinal mask (16 curved tiles) + concave inner-corner grass tufts!
            bool IsRoadAt(int wx, int wy)
            {
                if (wx < MinX || wx > MaxX || wy < MinY || wy > LandMaxY) return false;
                return roadGrid[wx - MinX, wy - MinY];
            }

            for (int y = MinY; y <= LandMaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    if (!IsRoadAt(x, y)) continue;
                    bool n = IsRoadAt(x, y + 1);
                    bool e = IsRoadAt(x + 1, y);
                    bool s = IsRoadAt(x, y - 1);
                    bool w = IsRoadAt(x - 1, y);
                    int mask = (n ? 1 : 0) | (e ? 2 : 0) | (s ? 4 : 0) | (w ? 8 : 0);

                    Tile rt = (mask == 15)
                        ? roadCenterVars[Math.Abs(x * 31 + y * 17) % roadCenterVars.Length]
                        : roadMasks[mask];
                    tmPaths.SetTile(new Vector3Int(x, y, 0), rt);

                    // Round out ALL concave L-bend & T-junction inside corners independently (N and S corners never conflict)!
                    if (n && e && !IsRoadAt(x + 1, y + 1)) tmPathInnerN.SetTile(new Vector3Int(x, y, 0), innerNE);
                    else if (n && w && !IsRoadAt(x - 1, y + 1)) tmPathInnerN.SetTile(new Vector3Int(x, y, 0), innerNW);

                    if (s && e && !IsRoadAt(x + 1, y - 1)) tmPathInnerS.SetTile(new Vector3Int(x, y, 0), innerSE);
                    else if (s && w && !IsRoadAt(x - 1, y - 1)) tmPathInnerS.SetTile(new Vector3Int(x, y, 0), innerSW);
                }
            }

            // Step C: Warm Weathered Fantasy Sandstone Overlook Courtyard (X: -12..11, Y: 14..18 — stops FLUSH beneath the balustrade plinth at Y=19!)
            for (int y = 14; y <= 18; y++)
            {
                for (int x = -12; x <= 11; x++)
                {
                    Tile mt;
                    if (y == 14)
                        mt = terraceSouthGrass; // Soft organic grassy skirt blending seamlessly into meadow!
                    else if ((x == 0 || x == -1) && y == 16)
                        mt = (x == 0) ? terraceMedallion : terraceSlabs[1];
                    else
                        mt = terraceSlabs[Math.Abs(x * 13 + y * 29) % terraceSlabs.Length];
                    tmBalcony.SetTile(new Vector3Int(x, y, 0), mt);
                }
            }
            tmBalcony.SetTile(new Vector3Int(0, 16, 0), terraceMedallion);

            // Step D: Carved Sandstone Cliff Balustrade seated FLUSH on cliff edge (Y = 19) with sheer cloud-sea panorama visible THROUGH the balusters!
            for (int x = -12; x <= 11; x++)
            {
                Tile b = (x == -12) ? balL : ((x == 11) ? balR : balM);
                tmBalustrade.SetTile(new Vector3Int(x, 19, 0), b);
            }

            // Clean invisible outer perimeter colliders
            Transform bounds = CreateGroup(parent, "Sanctuary_Boundary_Colliders");
            CreateSolidBoundary(bounds, "Bound_NorthCliffRim", new Vector3(0f, 19.15f, 0f), new Vector2(86f, 0.85f));
            CreateSolidBoundary(bounds, "Bound_South",         new Vector3(0f, -29.6f, 0f), new Vector2(86f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_West",          new Vector3(-40.2f, -5f, 0f), new Vector2(1.0f, 52f));
            CreateSolidBoundary(bounds, "Bound_East",          new Vector3( 40.2f, -5f, 0f), new Vector2(1.0f, 52f));
        }

        private static bool IsWaterCorridorCell(float wx, float wy, float pad = 0f)
        {
            // Main Koi Mirror Lake basin (center 19.0, -14.5)
            float rx = 6.75f + pad, ry = 4.75f + pad;
            if (Mathf.Pow((wx - KoiLakeCenter.x) / rx, 2f) + Mathf.Pow((wy - KoiLakeCenter.y) / ry, 2f) < 1.0f)
                return true;

            // Upper Springhead Grotto + Winding Crystal Inlet Brook (Y = -10.5 .. -3.2)
            if (wy >= -10.8f - pad && wy <= -3.4f + pad)
            {
                float tUp = Mathf.Clamp01((-6.0f - wy) / 7.0f);
                float cxUp = 20.2f - 0.85f * tUp - 0.55f * Mathf.Sin(tUp * Mathf.PI);
                float halfW = (wy > -7.2f ? 3.2f : 1.95f) + pad;
                if (Mathf.Abs(wx - cxUp) <= halfW) return true;
            }

            // Lower Winding Crystal Outflow Creek (Y = -18.0 .. -31.5 off southern edge!)
            if (wy <= -18.0f + pad)
            {
                float sDn = Mathf.Max(0f, (-16.0f - wy) / 15.0f);
                float cxDn = 19.6f - 1.15f * sDn + 0.90f * Mathf.Sin(sDn * Mathf.PI * 1.15f);
                if (Mathf.Abs(wx - cxDn) <= 1.95f + pad) return true;
            }

            return false;
        }

        private static bool IsGardenPathCell(int x, int y)
        {
            // Keep Northern Overlook Terrace (Y >= 14) clean of dirt road
            if (y >= 14) return false;
            // Keep Koi Lake, Spring Inlet Brook & Outflow Creek clear of dirt road (except the bridge abutments at Y=-16..-13)
            bool isBridgeApproachBand = (y >= -16 && y <= -13) && (x <= 12 || x >= 25);
            if (!isBridgeApproachBand && IsWaterCorridorCell(x, y, pad: 0.35f)) return false;

            // 1. Wide graceful Entry Avenue straight through South Torii (-5.5, Y=-27..-19), sweeping gently into Campfire Plaza -> Overlook Torii
            if (y >= -27 && y <= 13)
            {
                float spineX;
                if (y <= -19) spineX = -5.5f;
                else if (y < -4) spineX = Mathf.Lerp(-5.5f, 0.5f, Smooth(Mathf.InverseLerp(-19f, -4f, y)));
                else spineX = Mathf.Lerp(0.5f, 0.0f, Smooth(Mathf.InverseLerp(-4f, 12f, y)));
                if (Mathf.Abs(x - spineX) <= 1.85f) return true;
            }

            // 2. Central Campfire Circular Garden Plaza (radius 3.4 around (1.5, -3.5))
            if (Vector2.Distance(new Vector2(x, y), new Vector2(CampfirePos.x, CampfirePos.y)) <= 3.45f) return true;

            // 3. West Sakura Grove Promenade: stops cleanly at the eastern edge of Swing Clearing (X = -17.5) so Swing & Picnic sit 100% on grass!
            if (x >= -17 && x <= 1)
            {
                float wy = Mathf.Lerp(1.0f, -3.5f, Smooth(Mathf.InverseLerp(-17f, 1f, x)));
                if (Mathf.Abs(y - wy) <= 1.55f) return true;
            }
            // Branch gently up toward Wish Shrine from (-16.5, 1) -> (-25.5, 8.5) with smooth width (no thin zigzag steps!)
            if (y >= 1 && y <= 8)
            {
                float sx = Mathf.Lerp(-16.5f, -25.5f, Smooth(Mathf.InverseLerp(1f, 8.5f, y)));
                if (Mathf.Abs(x - sx) <= 1.65f) return true;
            }

            // 4. East Meadow Avenue leading to Tea Pavilion steps (stops cleanly at Y = 4.5 in front of pavilion steps!)
            if (x >= 2 && x <= 24)
            {
                float ey = Mathf.Lerp(-3.5f, 3.2f, Smooth(Mathf.InverseLerp(2f, 23f, x)));
                if (Mathf.Abs(y - ey) <= 1.55f) return true;
            }

            // 5. Lakeside Bridge Approaches West (X: -4..12) & East (X: 25..30) meeting BOTH bridge stone landings FLUSH (zero grass gap!)
            if (x >= -4 && x <= 12)
            {
                if (Mathf.Abs(y - (-14.5f)) <= 1.45f) return true;
            }
            if (x >= 25 && x <= 30)
            {
                if (Mathf.Abs(y - (-14.5f)) <= 1.45f) return true;
            }
            // Gentle curved loop connecting East Bridge Landing (28.5, -14.5) up to East Meadow Avenue (24, 3)
            if (y >= -15 && y <= 3)
            {
                float ex = Mathf.Lerp(28.5f, 24.0f, Smooth(Mathf.InverseLerp(-14.5f, 3.0f, y)));
                if (Mathf.Abs(x - ex) <= 1.45f) return true;
            }

            return false;
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        // =====================================================================
        // 3. ARCHITECTURE & TRANSPARENT REFLECTIVE KOI LAKE + ARCHED BRIDGE
        // =====================================================================
        private static void BuildArchitectureAndKoiLake(Transform parent, List<Light2D> lanternLights, List<SpriteRenderer> lanternHalos)
        {
            // A. Grand Walk-Through Illustrated Vermilion Blossom Torii Arches (towering 4.5x-5x above Aren!)
            PlaceWalkThroughTorii(parent, "Torii_SouthEntry", EntryToriiPos, 1.38f);
            PlaceWalkThroughTorii(parent, "Torii_NorthOverlook", OverlookToriiPos, 1.44f);
            PlaceWalkThroughTorii(parent, "Torii_WestShrine", WishShrinePos + new Vector3(0f, -3.4f, 0f), 1.18f);

            // B. Spacious Illustrated Open-Front Jade-Roof Tea Pavilion Gazebo (full base collider so Aren never clips under the porch/roof!)
            if (_sprites.TryGetValue("sakura_gazebo_pavilion", out Sprite gazSp))
            {
                GameObject gaz = PlaceStandingProp(parent, "TeaPavilion_EastKnoll", gazSp, TeaPavilionPos, 1.48f, Color.white,
                    addCollider: false, Vector2.zero, Vector2.zero);
                AddChildBox(gaz.transform, "PavilionPorchBaseCol", new Vector2(0f, 0.78f), new Vector2(3.20f, 1.56f));

                AddWarmLanternLight(gaz.transform, "PavilionWarmGlow_L", new Vector3(-1.35f, 1.72f, 0f), 0.72f, 4.2f, 0.17f, lanternLights, lanternHalos);
                AddWarmLanternLight(gaz.transform, "PavilionWarmGlow_R", new Vector3( 1.35f, 1.72f, 0f), 0.72f, 4.2f, 0.17f, lanternLights, lanternHalos);
            }

            // C. North-West Blossom Sanctuary Shrine Dais (uses our ornate illustrated mossy stone Blossom Waystone!)
            if (_sprites.TryGetValue("sakura_waystone_portal", out Sprite shrineSp))
            {
                PlaceSimpleDecor(parent, "WishShrine_BlossomDais", shrineSp, WishShrinePos, 1.05f, "GroundDetail", 5, _litPropMat);
            }

            // D. Transparent Reflective Sakura Koi Mirror Lake + Arched Cedar Bridge
            BuildSakuraMirrorKoiLake(parent, KoiLakeCenter, lanternLights, lanternHalos);
        }

        private static void BuildSakuraMirrorKoiLake(
            Transform parent,
            Vector3 lakeCenter,
            List<Light2D> lanternLights,
            List<SpriteRenderer> lanternHalos)
        {
            GameObject lakeRoot = new GameObject("SakuraMirrorLake_Crystal");
            lakeRoot.transform.SetParent(parent, false);
            lakeRoot.transform.position = lakeCenter;

            Dictionary<string, Sprite> lakeSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(SpiritLakeSheetPath))
                if (o is Sprite sp) lakeSprites[sp.name] = sp;

            const float lakeScale = 1.45f;
            Vector3 waterSpriteLocalOffset = new Vector3(0f, -3.45f, 0f); // Covers World Y: -31.0 (off south border) to -4.9 (inside springhead waterfall!)

            // Exact Two-Half Water Colliders aligned FLUSH with the Flat Wooden Bridge rails (bridge localY = +0.46f -> rails at +1.41f and -0.46f)!
            // Zero walk-on-water, zero invisible gaps at lake banks, 100% smooth walkable wooden bridge deck!
            GameObject colNorth = new GameObject("LakeCollider_NorthWater");
            colNorth.transform.SetParent(lakeRoot.transform, false);
            PolygonCollider2D polyN = colNorth.AddComponent<PolygonCollider2D>();
            polyN.SetPath(0, new[]
            {
                new Vector2(-6.35f,  1.41f),
                new Vector2(-5.90f,  2.85f),
                new Vector2(-3.55f,  4.35f),
                new Vector2(-1.25f,  4.85f),
                new Vector2(-0.85f,  6.70f),
                new Vector2(-0.15f,  8.75f),
                new Vector2( 2.45f,  8.75f),
                new Vector2( 2.25f,  6.40f),
                new Vector2( 2.10f,  4.75f),
                new Vector2( 4.55f,  4.05f),
                new Vector2( 6.30f,  2.65f),
                new Vector2( 6.35f,  1.41f),
            });

            GameObject colSouth = new GameObject("LakeCollider_SouthWater");
            colSouth.transform.SetParent(lakeRoot.transform, false);
            PolygonCollider2D polyS = colSouth.AddComponent<PolygonCollider2D>();
            polyS.SetPath(0, new[]
            {
                new Vector2(-6.45f, -0.46f),
                new Vector2( 6.45f, -0.46f),
                new Vector2( 6.25f, -2.55f),
                new Vector2( 4.20f, -4.15f),
                new Vector2( 2.15f, -4.85f),
                new Vector2( 2.55f, -8.50f),
                new Vector2( 2.20f, -12.60f),
                new Vector2( 0.85f, -16.50f),
                new Vector2(-2.25f, -16.50f),
                new Vector2(-0.85f, -12.40f),
                new Vector2(-0.55f, -8.20f),
                new Vector2(-1.10f, -4.85f),
                new Vector2(-4.00f, -4.05f),
                new Vector2(-6.10f, -2.45f),
            });

            Material matSurface = GetOrCreateMaterial("Mat_SakuraLakeSurface", "ThungLungVanMoc/2D/CrystalLakeSurface");
            if (matSurface != null)
            {
                matSurface.SetColor("_ShallowColor", new Color(0.32f, 0.80f, 0.88f, 1.0f));
                matSurface.SetColor("_DeepColor", new Color(0.11f, 0.44f, 0.64f, 1.0f));
                matSurface.SetFloat("_ShallowAlpha", 0.24f);
                matSurface.SetFloat("_DeepAlpha", 0.46f);
                matSurface.SetFloat("_FlowSpeed", 0.72f);
                matSurface.SetVector("_FlowDir", Vector4.zero); // Drives directional current strictly via Blue streamMask in inlet brook & outflow creek!
                matSurface.SetFloat("_CausticStrength", 0.36f);
                matSurface.SetFloat("_FoamStrength", 0.68f);
                matSurface.SetFloat("_ShimmerStrength", 0.52f);
                matSurface.SetColor("_NightShallowColor", new Color(0.10f, 0.24f, 0.46f, 1.0f));
                matSurface.SetColor("_NightDeepColor", new Color(0.04f, 0.10f, 0.24f, 1.0f));
                matSurface.SetColor("_MoonColor", new Color(0.96f, 0.98f, 1.00f, 1.0f));
                matSurface.SetVector("_MoonCenter", new Vector4(lakeCenter.x - 1.2f, lakeCenter.y + 1.9f, 0f, 0f));
                matSurface.SetFloat("_MoonlightStrength", 1.32f);
                EditorUtility.SetDirty(matSurface);
            }

            Material matRefl = GetOrCreateMaterial("Mat_SakuraLakeReflection", "ThungLungVanMoc/2D/WaterReflection");
            if (matRefl != null)
            {
                matRefl.SetFloat("_RippleAmp", 1.35f);
                matRefl.SetFloat("_RippleFreq", 14.0f);
                matRefl.SetFloat("_RippleSpeed", 2.0f);
                matRefl.SetFloat("_PixelScale", 32.0f);
                matRefl.SetFloat("_ReflectionOpacity", 0.78f);
                matRefl.SetFloat("_FadeStart", 0.22f);
                matRefl.SetFloat("_FadeEnd", 1.08f);
                matRefl.SetColor("_DayTint", new Color(0.88f, 0.94f, 1.00f, 1f));
                matRefl.SetColor("_NightTint", new Color(0.62f, 0.78f, 1.00f, 1f));
                EditorUtility.SetDirty(matRefl);
            }

            Material matSeaweed = GetOrCreateMaterial("Mat_SakuraLakeSeaweed", "ThungLungVanMoc/2D/LakeUnderwaterSway");
            if (matSeaweed != null)
            {
                matSeaweed.SetFloat("_SwayAmp", 0.048f);
                matSeaweed.SetFloat("_SwaySpeed", 1.25f);
                matSeaweed.SetFloat("_PixelScale", 32.0f);
                matSeaweed.SetColor("_UnderwaterTint", new Color(0.76f, 0.96f, 0.94f, 0.90f));
                EditorUtility.SetDirty(matSeaweed);
            }

            SpriteRenderer bedSr = null;
            if (_sprites.TryGetValue("sakura_koi_lake_stream_bed", out Sprite bedSp))
            {
                GameObject bedGo = new GameObject("SakuraLake_Bed");
                bedGo.transform.SetParent(lakeRoot.transform, false);
                bedGo.transform.localPosition = waterSpriteLocalOffset;
                bedGo.transform.localScale = Vector3.one * lakeScale;
                bedSr = bedGo.AddComponent<SpriteRenderer>();
                bedSr.sprite = bedSp;
                bedSr.sortingLayerName = "Water";
                bedSr.sortingOrder = 0;
            }

            if (_sprites.TryGetValue("sakura_koi_lake_stream_mask", out Sprite maskSp))
            {
                GameObject maskGo = new GameObject("SakuraLake_Mask");
                maskGo.transform.SetParent(lakeRoot.transform, false);
                maskGo.transform.localPosition = waterSpriteLocalOffset;
                maskGo.transform.localScale = Vector3.one * lakeScale;
                SpriteMask sm = maskGo.AddComponent<SpriteMask>();
                sm.sprite = maskSp;
                sm.alphaCutoff = 0.25f;
                sm.isCustomRangeActive = true;
                sm.backSortingLayerID = SortingLayer.NameToID("Water");
                sm.backSortingOrder = 0;
                sm.frontSortingLayerID = SortingLayer.NameToID("Water");
                sm.frontSortingOrder = 4;
            }

            // Lush Mossy Springhead Waterfall Grotto sitting seamlessly at the north source of the inlet brook (20.2, -6.15)!
            if (_sprites.TryGetValue("sakura_springhead_grotto", out Sprite grottoSp))
            {
                GameObject grotto = PlaceStandingProp(parent, "SpringheadWaterfall_Grotto", grottoSp,
                    new Vector3(20.2f, -6.15f, 0f), 1.32f, Color.white,
                    addCollider: true, new Vector2(5.30f, 2.25f), new Vector2(0f, 1.10f));

                // Soft luminous aqua glow & animated sparkling splash spray at the cascading waterfall plunge basin!
                GameObject wfLightGo = new GameObject("SpringheadWaterfall_Light");
                wfLightGo.transform.SetParent(grotto.transform, false);
                wfLightGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                Light2D wfL = wfLightGo.AddComponent<Light2D>();
                wfL.lightType = Light2D.LightType.Point;
                wfL.color = new Color(0.68f, 0.96f, 1.00f, 1f);
                wfL.intensity = 0.34f;
                wfL.pointLightInnerRadius = 0.4f;
                wfL.pointLightOuterRadius = 3.2f;

                Material mistMat = GetOrCreateAdditiveParticleMat("Mat_Sakura_WaterfallSpray", "vfx_sun_mote");
                if (mistMat != null)
                {
                    ParticleSystem wfPs = CreateSafeParticleSystem(
                        grotto.transform, "PS_SpringheadWaterfallSpray", mistMat, "Props_High", 2,
                        area: new Vector2(1.10f, 0.35f), rate: 16f, lifeMin: 0.45f, lifeMax: 0.95f,
                        sizeMin: 0.14f, sizeMax: 0.30f,
                        colA: new Color(0.88f, 0.98f, 1.00f, 0.58f),
                        colB: new Color(0.72f, 0.94f, 1.00f, 0.42f),
                        vx: new Vector2(-0.35f, 0.35f), vy: new Vector2(0.18f, 0.65f));
                    wfPs.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                }
            }

            Transform bedDetails = CreateGroup(lakeRoot.transform, "Underwater_BedDetails");
            (float lx, float ly, string sp, float sc)[] seaweeds =
            {
                (-4.8f,  1.8f, "lake_seaweed_tall",  1.02f), (-2.6f,  2.8f, "lake_seaweed_short", 0.95f),
                ( 1.8f,  2.9f, "lake_seaweed_tall",  0.98f), ( 4.4f,  1.9f, "lake_seaweed_short", 1.00f),
                (-4.4f, -2.1f, "lake_seaweed_short", 0.96f), (-1.4f, -3.1f, "lake_seaweed_tall",  1.05f),
                ( 2.4f, -2.8f, "lake_seaweed_tall",  0.92f), ( 4.8f, -1.8f, "lake_seaweed_short", 0.95f),
                ( 0.6f,  6.2f, "lake_seaweed_short", 0.85f), ( 1.1f, -6.8f, "lake_seaweed_short", 0.88f),
                ( 0.4f, -10.4f, "lake_seaweed_tall", 0.86f), (-0.2f, -13.6f, "lake_seaweed_short", 0.84f),
            };
            for (int i = 0; i < seaweeds.Length; i++)
            {
                if (!lakeSprites.TryGetValue(seaweeds[i].sp, out Sprite swSp)) continue;
                GameObject sw = new GameObject($"LakeSeaweed_{i}");
                sw.transform.SetParent(bedDetails, false);
                sw.transform.localPosition = new Vector3(seaweeds[i].lx, seaweeds[i].ly, 0f);
                sw.transform.localScale = Vector3.one * seaweeds[i].sc;
                SpriteRenderer sr = sw.AddComponent<SpriteRenderer>();
                sr.sprite = swSp;
                sr.sortingLayerName = "Water";
                sr.sortingOrder = 1;
                if (matSeaweed != null)
                {
                    sr.sharedMaterial = matSeaweed;
                    MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                    sr.GetPropertyBlock(mpb);
                    mpb.SetVector("_SpriteUVRect", UnityEngine.Sprites.DataUtility.GetOuterUV(swSp));
                    sr.SetPropertyBlock(mpb);
                }
            }

            (float lx, float ly, string sp, float sc)[] stones =
            {
                (-5.2f,  0.9f, "lake_pebble_cluster", 1.05f), (-0.8f,  3.3f, "lake_pebble_cluster", 0.95f),
                ( 3.9f, -2.4f, "lake_pebble_cluster", 1.02f), (-3.2f, -2.6f, "lake_submerged_rock", 0.90f),
                ( 2.9f,  2.1f, "lake_submerged_rock", 0.92f), ( 0.6f, -3.2f, "lake_submerged_rock", 0.85f),
            };
            for (int i = 0; i < stones.Length; i++)
            {
                if (!lakeSprites.TryGetValue(stones[i].sp, out Sprite stSp)) continue;
                GameObject st = new GameObject($"LakeBedStone_{i}");
                st.transform.SetParent(bedDetails, false);
                st.transform.localPosition = new Vector3(stones[i].lx, stones[i].ly, 0f);
                st.transform.localScale = Vector3.one * stones[i].sc;
                SpriteRenderer sr = st.AddComponent<SpriteRenderer>();
                sr.sprite = stSp;
                sr.color = new Color(0.88f, 0.95f, 0.98f, 0.90f);
                sr.sortingLayerName = "Water";
                sr.sortingOrder = 1;
            }

            // 8 Animated Swimming Koi, Goldfish & Silver Minnows
            Transform fishGrp = CreateGroup(lakeRoot.transform, "Koi_Fish_School");
            LakeFishController fishCtrl = lakeRoot.AddComponent<LakeFishController>();
            lakeSprites.TryGetValue("lake_fish_shadow", out Sprite fishShadowSp);

            var fishSpecs = new (string name, string f0, string f1, Vector2 center, Vector2 radii, float speed, float phase, float ratio, float waveRate, float scale, Color tint)[]
            {
                ("Koi_Orange_N1", "fish_koi_orange_0",    "fish_koi_orange_1",    new Vector2(-1.4f,  2.2f), new Vector2(3.2f, 1.05f),  0.38f, 0.4f, 1.0f, 0.50f, 0.86f, new Color(1.0f, 0.96f, 0.94f, 0.96f)),
                ("Koi_Gold_N1",   "fish_koi_gold_0",      "fish_koi_gold_1",      new Vector2( 2.2f,  2.1f), new Vector2(2.6f, 1.00f), -0.35f, 2.0f, 2.0f, 0.46f, 0.84f, new Color(1.0f, 0.98f, 0.92f, 0.95f)),
                ("Minnow_N1",     "fish_minnow_silver_0", "fish_minnow_silver_1", new Vector2(-0.4f,  2.8f), new Vector2(3.4f, 0.82f),  0.56f, 3.6f, 1.0f, 0.72f, 0.70f, new Color(0.92f, 0.98f, 1.0f, 0.90f)),
                ("Koi_Orange_S1", "fish_koi_orange_0",    "fish_koi_orange_1",    new Vector2(-1.8f, -2.2f), new Vector2(3.0f, 1.05f), -0.40f, 1.2f, 1.0f, 0.54f, 0.88f, new Color(1.0f, 0.95f, 0.92f, 0.96f)),
                ("Koi_Orange_S2", "fish_koi_orange_0",    "fish_koi_orange_1",    new Vector2( 2.4f, -2.3f), new Vector2(2.5f, 1.02f),  0.42f, 4.4f, 2.0f, 0.58f, 0.80f, new Color(1.0f, 0.96f, 0.94f, 0.94f)),
                ("Koi_Gold_S1",   "fish_koi_gold_0",      "fish_koi_gold_1",      new Vector2( 0.3f, -2.6f), new Vector2(3.2f, 0.92f),  0.36f, 2.8f, 1.0f, 0.48f, 0.84f, new Color(1.0f, 0.98f, 0.92f, 0.95f)),
                ("Minnow_S1",     "fish_minnow_silver_0", "fish_minnow_silver_1", new Vector2(-2.6f, -1.9f), new Vector2(2.2f, 0.85f), -0.58f, 0.7f, 1.0f, 0.78f, 0.68f, new Color(0.90f, 0.98f, 1.0f, 0.90f)),
                ("Koi_Gold_Mid",  "fish_koi_gold_0",      "fish_koi_gold_1",      new Vector2( 0.2f,  1.6f), new Vector2(4.2f, 0.75f),  0.32f, 5.1f, 1.0f, 0.44f, 0.78f, new Color(1.0f, 0.97f, 0.90f, 0.94f)),
            };

            List<LakeFishController.FishAgent> agents = new List<LakeFishController.FishAgent>(fishSpecs.Length);
            for (int i = 0; i < fishSpecs.Length; i++)
            {
                var fs = fishSpecs[i];
                if (!lakeSprites.TryGetValue(fs.f0, out Sprite sp0)) continue;
                lakeSprites.TryGetValue(fs.f1, out Sprite sp1);

                GameObject fGo = new GameObject(fs.name);
                fGo.transform.SetParent(fishGrp, false);
                fGo.transform.localScale = Vector3.one * fs.scale;
                SpriteRenderer fSr = fGo.AddComponent<SpriteRenderer>();
                fSr.sprite = sp0;
                fSr.color = fs.tint;
                fSr.sortingLayerName = "Water";
                fSr.sortingOrder = 2;

                SpriteRenderer shSr = null;
                if (fishShadowSp != null)
                {
                    GameObject shGo = new GameObject($"{fs.name}_Shadow");
                    shGo.transform.SetParent(fishGrp, false);
                    shGo.transform.localScale = Vector3.one * (fs.scale * 0.92f);
                    shSr = shGo.AddComponent<SpriteRenderer>();
                    shSr.sprite = fishShadowSp;
                    shSr.sortingLayerName = "Water";
                    shSr.sortingOrder = 1;
                }

                agents.Add(new LakeFishController.FishAgent
                {
                    fishTransform = fGo.transform,
                    bodySR = fSr,
                    shadowSR = shSr,
                    frame0 = sp0,
                    frame1 = sp1 != null ? sp1 : sp0,
                    localCenter = fs.center,
                    localRadii = fs.radii,
                    angularSpeed = fs.speed,
                    phase = fs.phase,
                    figureEightRatio = fs.ratio,
                    speedWaveRate = fs.waveRate,
                    depthOffsetY = 0.04f + (i % 3) * 0.025f,
                    baseTint = fs.tint
                });
            }
            fishCtrl.SetAgents(agents);

            LakeWaterReflector reflector = lakeRoot.AddComponent<LakeWaterReflector>();
            reflector.Configure(matRefl, new Vector2(8.2f, 9.8f), "Water", 3, 0.86f);

            SpriteRenderer surfSr = null;
            if (_sprites.TryGetValue("sakura_koi_lake_stream_mask", out Sprite surfSp))
            {
                GameObject surfGo = new GameObject("SakuraLake_Surface");
                surfGo.transform.SetParent(lakeRoot.transform, false);
                surfGo.transform.localPosition = waterSpriteLocalOffset;
                surfGo.transform.localScale = Vector3.one * lakeScale;
                surfSr = surfGo.AddComponent<SpriteRenderer>();
                surfSr.sprite = surfSp;
                if (matSurface != null) surfSr.sharedMaterial = matSurface;
                surfSr.sortingLayerName = "Water";
                surfSr.sortingOrder = 4;
            }

            Transform surfaceDecors = CreateGroup(lakeRoot.transform, "Surface_LotusAndPetals");
            (float lx, float ly, string sp, float sc)[] pads =
            {
                (-4.6f,  2.3f, "lake_lilypad_lotus", 1.00f), (-2.1f, -3.1f, "lake_lilypad_lotus", 0.96f),
                ( 3.6f,  2.5f, "lake_lilypad_lotus", 0.94f), ( 4.4f, -2.2f, "lake_lilypad_big",   1.00f),
                (-4.8f, -1.9f, "lake_lilypad_big",   0.92f), ( 1.2f,  3.2f, "lake_lilypad_big",   0.90f),
            };
            for (int i = 0; i < pads.Length; i++)
            {
                if (!lakeSprites.TryGetValue(pads[i].sp, out Sprite padSp)) continue;
                GameObject pGo = new GameObject($"LakeLotus_{i}");
                pGo.transform.SetParent(surfaceDecors, false);
                pGo.transform.localPosition = new Vector3(pads[i].lx, pads[i].ly, 0f);
                pGo.transform.localScale = Vector3.one * pads[i].sc;
                SpriteRenderer sr = pGo.AddComponent<SpriteRenderer>();
                sr.sprite = padSp;
                sr.sortingLayerName = "Water";
                sr.sortingOrder = 5;
            }

            if (_sprites.TryGetValue("vfx_water_petals", out Sprite wpSp))
            {
                Vector3[] wpSpots = { new Vector3(-3.2f, 2.0f, 0f), new Vector3(2.2f, -2.0f, 0f), new Vector3(-0.8f, -2.8f, 0f), new Vector3(4.0f, 1.5f, 0f) };
                for (int i = 0; i < wpSpots.Length; i++)
                    PlaceSimpleDecor(surfaceDecors, $"FloatingPetals_{i}", wpSp, wpSpots[i], 0.56f, "Water", 5, null);
            }

            if (_sprites.TryGetValue("sakura_lotus_lantern_float", out Sprite flSp))
            {
                Vector3[] flSpots = { new Vector3(-2.8f, 2.5f, 0f), new Vector3(3.4f, -2.5f, 0f) };
                for (int i = 0; i < flSpots.Length; i++)
                {
                    GameObject fl = PlaceSimpleDecor(surfaceDecors, $"FloatingLantern_{i}", flSp, flSpots[i], 0.78f, "Water", 6, _litPropMat);
                    AddWarmLanternLight(fl.transform, $"FloatGlow_{i}", new Vector3(0f, 0.08f, 0f), 0.62f, 3.0f, 0.16f, lanternLights, lanternHalos);
                }
            }

            // Simple, Crisp Straight Horizontal Rustic Wooden Plank Footbridge (EXACT 1.0x scale -> 14.0u x 3.0u)!
            // Centered at localY = +0.46f (worldY = -14.04) so its flat plank walkway & stone bank abutments meet
            // BOTH West (X=12..13) & East (X=25..26) pebble roads (Y=-15..-13, center -14.0) 100% FLUSH with zero gaps!
            if (_sprites.TryGetValue("sakura_wood_bridge_flat", out Sprite bridgeSp))
            {
                GameObject bridgeGo = new GameObject("SakuraLake_RusticWoodenBridge");
                bridgeGo.transform.SetParent(lakeRoot.transform, false);
                bridgeGo.transform.localPosition = new Vector3(0.0f, 0.46f, 0f);
                bridgeGo.transform.localScale = Vector3.one;
                SpriteRenderer bSr = bridgeGo.AddComponent<SpriteRenderer>();
                bSr.sprite = bridgeSp;
                if (_litPropMat != null) bSr.sharedMaterial = _litPropMat;
                bSr.sortingLayerName = "Props_Low";
                bSr.sortingOrder = 2; // Strictly ABOVE Water & BELOW Aren (Y_Sorted)!

                AddChildBox(lakeRoot.transform, "BridgeRail_North", new Vector2(0f,  1.41f), new Vector2(13.2f, 0.28f));
                AddChildBox(lakeRoot.transform, "BridgeRail_South", new Vector2(0f, -0.46f), new Vector2(13.2f, 0.28f));
            }

            SpiritLakeController lakeCtrl = lakeRoot.AddComponent<SpiritLakeController>();
            lakeCtrl.Configure(bedSr, surfSr, reflector, fishCtrl, initialNightAmount: 0f);
        }

        // =====================================================================
        // 4. MULTI-SCALE ILLUSTRATED SAKURA GROVE & WILDFLOWER MEADOW FLORA
        // =====================================================================
        private static int BuildSakuraForestAndMeadow(Transform parent)
        {
            System.Random rng = new System.Random(20270515);
            Transform treesGrp = CreateGroup(parent, "Trees_SakuraAndMeadow");
            Transform floraGrp = CreateGroup(parent, "Shrubs_Wildflowers_Boulders");
            Transform groundAccents = CreateGroup(parent, "PetalCarpets_And_WildflowerBeds");

            List<Vector2> placedTrunks = new List<Vector2>(240);
            int treeCount = 0;

            // Monumental hero signature trees with strong botanical size hierarchy (towering Ancient Weeping Sakuras 1.75x-2.05x vs mature trees 1.25x-1.60x vs delicate young trees!)
            (string name, string sp, Vector3 pos, float sc)[] heroTrees =
            {
                ("Hero_WeepingSakura_Swing",      "sakura_tree_ancient_weeping", new Vector3(-27.8f,  5.2f, 0f), 1.98f),
                ("Hero_YoshinoSakura_SwingNE",    "sakura_tree_yoshino_lg",      new Vector3(-14.8f,  6.4f, 0f), 1.48f),
                ("Hero_BlushSakura_SwingS",       "sakura_tree_blush_lg",        new Vector3(-27.2f, -2.4f, 0f), 1.32f),
                ("Hero_WeepingSakura_OverlookW",  "sakura_tree_ancient_weeping", new Vector3(-15.8f, 14.8f, 0f), 1.88f),
                ("Hero_WeepingSakura_OverlookE",  "sakura_tree_ancient_weeping", new Vector3( 15.8f, 14.6f, 0f), 1.82f),
                ("Hero_YoshinoSakura_OverlookW2", "sakura_tree_yoshino_lg",      new Vector3( -9.2f, 11.4f, 0f), 1.34f),
                ("Hero_BlushSakura_OverlookE2",   "sakura_tree_blush_lg",        new Vector3(  9.4f, 11.4f, 0f), 1.28f),
                ("Hero_BlushSakura_CampNW",       "sakura_tree_blush_lg",        CampfirePos + new Vector3(-5.8f,  4.0f, 0f), 1.54f),
                ("Hero_EmeraldTree_CampNE",       "sakura_tree_emerald_meadow",  CampfirePos + new Vector3( 6.2f,  4.0f, 0f), 1.46f),
                ("Hero_Willow_LakeNW",            "sakura_tree_willow_green",    KoiLakeCenter + new Vector3(-9.4f,  5.2f, 0f), 1.56f),
                ("Hero_WeepingSakura_SpringW",    "sakura_tree_ancient_weeping", new Vector3(15.2f, -6.2f, 0f), 1.76f),
                ("Hero_YoshinoSakura_SpringE",    "sakura_tree_yoshino_lg",      new Vector3(24.6f, -6.8f, 0f), 1.42f),
                ("Hero_Willow_LakeSE",            "sakura_tree_willow_green",    KoiLakeCenter + new Vector3( 8.4f, -4.8f, 0f), 1.52f),
                ("Hero_RoseSakura_LakeSW",        "sakura_tree_deep_rose",       KoiLakeCenter + new Vector3(-8.4f, -4.4f, 0f), 1.40f),
                ("Hero_YoungSakura_CreekW",       "sakura_tree_young",           new Vector3(14.8f, -23.4f, 0f), 0.92f),
                ("Hero_Willow_CreekE",            "sakura_tree_willow_green",    new Vector3(23.8f, -23.8f, 0f), 1.44f),
                ("Hero_WeepingSakura_PavilionNW", "sakura_tree_ancient_weeping", TeaPavilionPos + new Vector3(-5.8f, 3.6f, 0f), 1.80f),
                ("Hero_EmeraldTree_PavilionE",    "sakura_tree_emerald_meadow",  TeaPavilionPos + new Vector3( 6.2f, 2.6f, 0f), 1.50f),
                ("Hero_YoshinoSakura_ShrineW",    "sakura_tree_yoshino_lg",      WishShrinePos + new Vector3(-5.2f,  1.8f, 0f), 1.56f),
                ("Hero_RoseSakura_ShrineE",       "sakura_tree_deep_rose",       WishShrinePos + new Vector3( 5.2f,  1.8f, 0f), 1.42f),
                ("Hero_BlushSakura_EntryW",       "sakura_tree_blush_lg",        EntryToriiPos + new Vector3(-6.2f,  1.4f, 0f), 1.54f),
                ("Hero_YoshinoSakura_EntryE",     "sakura_tree_yoshino_lg",      EntryToriiPos + new Vector3( 6.2f,  1.4f, 0f), 1.46f),
            };

            for (int i = 0; i < heroTrees.Length; i++)
            {
                var ht = heroTrees[i];
                if (!_sprites.TryGetValue(ht.sp, out Sprite sp)) continue;
                GetTreeColliderSpec(ht.sp, ht.sc, out Vector2 colSize, out Vector2 colOffset);
                PlaceStandingProp(treesGrp, ht.name, sp, ht.pos, ht.sc, Color.white, true, colSize, colOffset);
                placedTrunks.Add(ht.pos);
                treeCount++;

                if (ht.sp.Contains("sakura") && _sprites.TryGetValue($"petal_carpet_{i % 3}", out Sprite cpSp))
                    PlaceSimpleDecor(groundAccents, $"HeroPetalCarpet_{i:00}", cpSp, ht.pos + new Vector3(0f, -0.25f, 0f), 1.55f * ht.sc, "GroundDetail", 4, null);
            }

            // Lush blooming shrubs & dainty wildflowers hugging the Springhead Grotto & Crystal Creek banks
            (string sp, Vector3 pos, float sc)[] bankFlora =
            {
                ("sakura_bush_bloom_a",      new Vector3(17.1f, -5.9f, 0f), 0.72f),
                ("sakura_bush_bloom_b",      new Vector3(23.2f, -6.1f, 0f), 0.68f),
                ("meadow_wildflower_tall_a", new Vector3(17.5f, -9.2f, 0f), 0.54f),
                ("meadow_wildflower_tall_b", new Vector3(22.2f, -21.2f, 0f), 0.56f),
                ("sakura_bush_bloom_a",      new Vector3(16.4f, -24.8f, 0f), 0.66f),
            };
            for (int b = 0; b < bankFlora.Length; b++)
            {
                if (!_sprites.TryGetValue(bankFlora[b].sp, out Sprite bSp)) continue;
                bool isWildflower = bankFlora[b].sp.Contains("wildflower");
                if (isWildflower)
                {
                    GameObject wf = PlaceSimpleDecor(floraGrp, $"StreamBankFlora_{b:00}_{bankFlora[b].sp}", bSp, bankFlora[b].pos, bankFlora[b].sc, "Props_Low", 1, _foliageSwayMat);
                    wf.AddComponent<SakuraFoliageSwayBinder>().ApplyUvRect();
                }
                else
                {
                    float bSc = bankFlora[b].sc;
                    PlaceStandingProp(floraGrp, $"StreamBankFlora_{b:00}_{bankFlora[b].sp}", bSp, bankFlora[b].pos, bSc, Color.white,
                        true, new Vector2(1.36f * bSc, 0.44f * bSc), new Vector2(0f, 0.12f * bSc));
                }
            }

            Vector2[] keepClear =
            {
                ReturnPortalPos, EntryToriiPos, SpawnFrom1APos, SpawnFrom2DPos, CampfirePos,
                SwingClearingPos, SwingClearingPos + new Vector3(3.2f, -1.6f, 0f), SwingClearingPos + new Vector3(-2.6f, -1.3f, 0f),
                WishShrinePos, TeaPavilionPos, OverlookToriiPos, OverlookBenchPos,
                new Vector2(20.2f, -6.15f), // Springhead Waterfall Grotto
                new Vector2(12.2f, -9.2f),  // Lakeside bench viewpoint
            };

            string[] westSakuraPool = { "sakura_tree_blush_lg", "sakura_tree_yoshino_lg", "sakura_tree_deep_rose", "sakura_tree_ancient_weeping", "sakura_tree_young" };
            string[] eastMeadowPool = { "sakura_tree_emerald_meadow", "sakura_tree_blush_lg", "sakura_tree_yoshino_lg", "sakura_tree_willow_green", "sakura_tree_young" };

            for (int gy = -27; gy <= 16; gy += 3)
            {
                for (int gx = -38; gx <= 38; gx += 3)
                {
                    Vector2 p = new Vector2(gx + (float)(rng.NextDouble() - 0.5) * 2.2f, gy + (float)(rng.NextDouble() - 0.5) * 2.2f);

                    if (p.y > 11.5f && Mathf.Abs(p.x) < 14.5f) continue;
                    if (IsWaterCorridorCell(p.x, p.y, pad: 2.1f)) continue;
                    int ix = Mathf.RoundToInt(p.x), iy = Mathf.RoundToInt(p.y);
                    if (IsGardenPathCell(ix, iy) || IsGardenPathCell(ix - 1, iy) || IsGardenPathCell(ix + 1, iy)
                        || IsGardenPathCell(ix, iy - 1) || IsGardenPathCell(ix, iy + 1)) continue;

                    bool nearLandmark = false;
                    for (int k = 0; k < keepClear.Length; k++)
                        if (Vector2.Distance(p, keepClear[k]) < 5.2f) { nearLandmark = true; break; }
                    if (nearLandmark) continue;

                    bool inWestGrove = p.x < -9f || p.x > 31f || p.y < -23f;
                    if (rng.NextDouble() > (inWestGrove ? 0.56f : 0.24f)) continue;

                    float minDist = inWestGrove ? 4.2f : 5.6f;
                    bool tooClose = false;
                    for (int t = 0; t < placedTrunks.Count; t++)
                        if (Vector2.Distance(p, placedTrunks[t]) < minDist) { tooClose = true; break; }
                    if (tooClose) continue;

                    string[] pool = p.x < 0f ? westSakuraPool : eastMeadowPool;
                    string spName = pool[rng.Next(pool.Length)];
                    if (!_sprites.TryGetValue(spName, out Sprite sp)) continue;

                    // Distinct natural botanical scale ranges (NO uniform sizes!):
                    // Ancient weeping: monumental 1.42-1.88x | Mature trees: varied 1.05-1.58x | Saplings: petite 0.68-0.96x!
                    float sc = spName == "sakura_tree_ancient_weeping"
                        ? (1.42f + (float)rng.NextDouble() * 0.46f)
                        : (spName == "sakura_tree_young" ? (0.68f + (float)rng.NextDouble() * 0.28f) : (1.05f + (float)rng.NextDouble() * 0.53f));

                    GetTreeColliderSpec(spName, sc, out Vector2 tColSize, out Vector2 tColOffset);
                    PlaceStandingProp(treesGrp, $"SanctuaryTree_{treeCount++:000}_{spName}", sp, p, sc, Color.white, true, tColSize, tColOffset);
                    placedTrunks.Add(p);

                    if (spName.Contains("sakura") && rng.NextDouble() < 0.65 && _sprites.TryGetValue($"petal_carpet_{rng.Next(3)}", out Sprite cpSp))
                        PlaceSimpleDecor(groundAccents, $"PetalCarpet_{treeCount:000}", cpSp, new Vector3(p.x, p.y - 0.20f, 0f), 1.35f * sc, "GroundDetail", 4, null);
                }
            }

            // Ground wildflower beds, knee-high wildflowers & varied blooming shrubs (clear of water & trails!)
            int floraIdx = 0;
            for (int gy = -26; gy <= 15; gy += 3)
            {
                for (int gx = -36; gx <= 36; gx += 3)
                {
                    if (rng.NextDouble() > 0.34) continue;
                    Vector2 p = new Vector2(gx + (float)(rng.NextDouble() - 0.5) * 2.0f, gy + (float)(rng.NextDouble() - 0.5) * 2.0f);
                    if (p.y > 12.5f && Mathf.Abs(p.x) < 13.0f) continue;
                    if (IsWaterCorridorCell(p.x, p.y, pad: 1.2f)) continue;
                    if (IsGardenPathCell(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y))) continue;

                    bool nearLandmark = false;
                    for (int k = 0; k < keepClear.Length; k++)
                        if (Vector2.Distance(p, keepClear[k]) < 4.2f) { nearLandmark = true; break; }
                    if (nearLandmark) continue;

                    int roll = rng.Next(10);
                    if (roll < 5)
                    {
                        string patchSp = $"wildflower_patch_{rng.Next(3)}";
                        if (_sprites.TryGetValue(patchSp, out Sprite sp))
                            PlaceSimpleDecor(groundAccents, $"WildflowerGround_{floraIdx++:000}", sp, p, 0.90f + (float)rng.NextDouble() * 0.40f, "GroundDetail", 3, null);
                    }
                    else if (roll < 8)
                    {
                        string wfSp = (roll % 2 == 0) ? "meadow_wildflower_tall_a" : "meadow_wildflower_tall_b";
                        if (_sprites.TryGetValue(wfSp, out Sprite sp))
                        {
                            GameObject wf = PlaceSimpleDecor(floraGrp, $"WildflowerTuft_{floraIdx++:000}", sp, p, 0.46f + (float)rng.NextDouble() * 0.22f, "Props_Low", 1, _foliageSwayMat);
                            wf.AddComponent<SakuraFoliageSwayBinder>().ApplyUvRect();
                        }
                    }
                    else
                    {
                        string bSp = (roll == 8) ? "sakura_bush_bloom_a" : "sakura_bush_bloom_b";
                        if (_sprites.TryGetValue(bSp, out Sprite sp))
                        {
                            float bSc = 0.54f + (float)rng.NextDouble() * 0.34f;
                            PlaceStandingProp(floraGrp, $"BlossomBush_{floraIdx++:000}", sp, p, bSc, Color.white, true,
                                new Vector2(1.36f * bSc, 0.44f * bSc), new Vector2(0f, 0.12f * bSc));
                        }
                    }
                }
            }

            return treeCount;
        }

        private static void GetTreeColliderSpec(string spName, float sc, out Vector2 size, out Vector2 offset)
        {
            // Calibrated to exact measured root/trunk ground-contact spans in sakura_trees_64px.png
            // so Aren NEVER walks into sprawling side roots and gets buried behind tree sprites!
            switch (spName)
            {
                case "sakura_tree_ancient_weeping":
                    size = new Vector2(1.78f * sc, 0.54f * sc);
                    offset = new Vector2(0f, 0.08f * sc);
                    return;
                case "sakura_tree_willow_green":
                    size = new Vector2(1.26f * sc, 0.46f * sc);
                    offset = new Vector2(0f, 0.08f * sc);
                    return;
                case "sakura_tree_emerald_meadow":
                    size = new Vector2(1.12f * sc, 0.46f * sc);
                    offset = new Vector2(0f, 0.08f * sc);
                    return;
                case "sakura_tree_deep_rose":
                    size = new Vector2(1.18f * sc, 0.46f * sc);
                    offset = new Vector2(0f, 0.08f * sc);
                    return;
                case "sakura_tree_young":
                    size = new Vector2(0.56f * sc, 0.38f * sc);
                    offset = new Vector2(0f, 0.06f * sc);
                    return;
                default: // blush_lg, yoshino_lg
                    size = new Vector2(0.84f * sc, 0.44f * sc);
                    offset = new Vector2(0f, 0.08f * sc);
                    return;
            }
        }

        // =====================================================================
        // 5. CURATED CHILL PROPS, INTERACTIVE SCENIC VIEWPOINTS & SUBTLE LANTERNS
        // =====================================================================
        private static void BuildChillPropsViewpointsAndLanterns(
            Transform parent,
            List<Light2D> lanternLights,
            List<SpriteRenderer> lanternHalos)
        {
            // A. Articulated Interactive Sakura Blossom Swing (static A-frame + real swinging seat/ropes + sliding shadow + petal shake!)
            if (_sprites.TryGetValue("sakura_swing_frame", out Sprite swFrameSp))
            {
                const float swScale = 1.08f;
                GameObject sw = PlaceStandingProp(parent, "BlossomSwing_WestGrove", swFrameSp, SwingClearingPos, swScale, Color.white,
                    addCollider: false, Vector2.zero, Vector2.zero);

                // Clean left/right wooden A-frame post colliders (keeps center seat opening approachable while solid on frame posts!)
                AddChildBox(sw.transform, "SwingPostCol_L", new Vector2(-0.78f, 0.08f), new Vector2(0.32f, 0.42f));
                AddChildBox(sw.transform, "SwingPostCol_R", new Vector2( 0.78f, 0.08f), new Vector2(0.32f, 0.42f));
                AddChildBox(sw.transform, "SwingBackBarCol", new Vector2(0f, 0.24f), new Vector2(1.42f, 0.20f));

                // Moving Swing Pivot anchored pixel-perfectly to the top crossbar rope eye-hooks (localY = 1.91125)!
                GameObject pivotGo = new GameObject("SwingPivot_Crossbar");
                pivotGo.transform.SetParent(sw.transform, false);
                pivotGo.transform.localPosition = new Vector3(0f, 1.91125f, 0f);

                if (_sprites.TryGetValue("sakura_swing_seat_ropes", out Sprite swSeatSp))
                {
                    GameObject seatGo = new GameObject("SwingSeat_And_Ropes");
                    seatGo.transform.SetParent(pivotGo.transform, false);
                    SpriteRenderer sSr = seatGo.AddComponent<SpriteRenderer>();
                    sSr.sprite = swSeatSp;
                    if (_litPropMat != null) sSr.sharedMaterial = _litPropMat;
                    sSr.sortingLayerName = "Y_Sorted";
                    sSr.sortingOrder = 0;
                    sSr.spriteSortPoint = SpriteSortPoint.Pivot;
                }

                SpriteRenderer frontRopesSr = null;
                if (_sprites.TryGetValue("sakura_swing_ropes_front", out Sprite swFrontSp))
                {
                    GameObject frGo = new GameObject("SwingRopes_FrontGrip");
                    frGo.transform.SetParent(pivotGo.transform, false);
                    frontRopesSr = frGo.AddComponent<SpriteRenderer>();
                    frontRopesSr.sprite = swFrontSp;
                    if (_litPropMat != null) frontRopesSr.sharedMaterial = _litPropMat;
                    frontRopesSr.sortingLayerName = "Y_Sorted";
                    frontRopesSr.sortingOrder = 1; // Strictly over Aren's hands ONLY while seated!
                    frontRopesSr.spriteSortPoint = SpriteSortPoint.Pivot;
                    frontRopesSr.enabled = false;
                }

                Transform shadowTf = null;
                SpriteRenderer shadowSr = null;
                if (_sprites.TryGetValue("sakura_swing_shadow", out Sprite swShSp))
                {
                    GameObject shGo = new GameObject("SwingSeat_DynamicGroundShadow");
                    shGo.transform.SetParent(sw.transform, false);
                    shGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);
                    shadowTf = shGo.transform;
                    shadowSr = shGo.AddComponent<SpriteRenderer>();
                    shadowSr.sprite = swShSp;
                    shadowSr.sortingLayerName = "Props_Low";
                    shadowSr.sortingOrder = 1;
                }

                // Gentle pink cherry-blossom petals shaking loose from the top garland at each swing apex!
                ParticleSystem garlandPs = null;
                if (_sprites.TryGetValue("vfx_sakura_petal_a", out Sprite petSp))
                {
                    Material petMat = GetOrCreateMaterial("Mat_Sakura_SwingGarlandPetals", "Sprites/Default");
                    garlandPs = CreateSafeParticleSystem(
                        sw.transform, "PS_SwingGarlandPetals", petMat, "Props_High", 4,
                        area: new Vector2(1.35f, 0.22f), rate: 0f, lifeMin: 1.5f, lifeMax: 2.6f,
                        sizeMin: 0.14f, sizeMax: 0.22f,
                        colA: new Color(1.00f, 0.84f, 0.90f, 0.95f),
                        colB: new Color(1.00f, 0.72f, 0.84f, 0.85f),
                        vx: new Vector2(-0.35f, 0.55f), vy: new Vector2(-0.85f, -0.45f));
                    garlandPs.transform.localPosition = new Vector3(0f, 2.02f, 0f);
                    var main = garlandPs.main;
                    main.prewarm = false;
                    var tsa = garlandPs.textureSheetAnimation;
                    tsa.enabled = true;
                    tsa.mode = ParticleSystemAnimationMode.Sprites;
                    tsa.AddSprite(petSp);
                    if (_sprites.TryGetValue("vfx_sakura_petal_b", out Sprite petSp2)) tsa.AddSprite(petSp2);
                }

                SakuraSwingInteractable swingCtrl = sw.AddComponent<SakuraSwingInteractable>();
                swingCtrl.Configure(pivotGo.transform, frontRopesSr, shadowTf, shadowSr, garlandPs, "Gốc Anh Đào Cổ Thụ");
            }
            if (_sprites.TryGetValue("sakura_picnic_blanket", out Sprite picSp))
                PlaceSimpleDecor(parent, "PicnicBlanket_WestGrove", picSp, SwingClearingPos + new Vector3(3.2f, -1.6f, 0f), 0.90f, "GroundDetail", 6, _litPropMat);

            // B. Human-Scale Wooden Garden Benches (hip/chest height ~1.1u tall, 0.74x-0.78x — naturally proportioned beside Aren!)
            Vector3 lakeBenchPos = new Vector3(12.2f, -9.2f, 0f);
            if (_sprites.TryGetValue("sakura_bench_wood", out Sprite benchSp))
            {
                GameObject lb = PlaceStandingProp(parent, "ScenicBench_KoiLake", benchSp, lakeBenchPos, 0.76f, Color.white,
                    true, new Vector2(1.52f * 0.76f, 0.44f * 0.76f), new Vector2(0f, 0.08f * 0.76f));
                ScenicViewpointInteractable vp2 = lb.AddComponent<ScenicViewpointInteractable>();
                vp2.Configure(
                    "Hồ Gương Anh Đào",
                    "Suối nguồn róc rách đổ xuống hồ cá Koi trong vắt phản chiếu cầu gỗ và tán hoa hồng.",
                    radius: 2.30f,
                    seatOffset: new Vector3(0f, -0.35f, 0f),
                    camFocusOffset: new Vector3(5.6f, -3.6f, 0f),
                    zoomOut: 1.24f,
                    facingDirection: Vector2.down);

                // Cozy meadow bench beside the Campfire plaza
                PlaceStandingProp(parent, "MeadowBench_Campfire", benchSp, CampfirePos + new Vector3(3.6f, 0.4f, 0f), 0.74f, Color.white,
                    true, new Vector2(1.52f * 0.74f, 0.44f * 0.74f), new Vector2(0f, 0.08f * 0.74f));

                // Cozy bench beside Eastern Tea Pavilion (strictly on lush grass north of the pebble road!)
                PlaceStandingProp(parent, "MeadowBench_Pavilion", benchSp, TeaPavilionPos + new Vector3(-4.0f, -0.7f, 0f), 0.74f, Color.white,
                    true, new Vector2(1.52f * 0.74f, 0.44f * 0.74f), new Vector2(0f, 0.08f * 0.74f));
            }

            // C. Northern Fantasy Cliff Overlook Bench — True NORTH-FACING Back-View Bench so Aren sits facing the floating islands!
            if (_sprites.TryGetValue("sakura_overlook_bench_n", out Sprite ovBenchSp))
            {
                GameObject ob = PlaceStandingProp(parent, "ScenicBench_CloudSeaOverlook", ovBenchSp, OverlookBenchPos, 0.78f, Color.white,
                    true, new Vector2(1.52f * 0.78f, 0.44f * 0.78f), new Vector2(0f, 0.08f * 0.78f));
                ScenicViewpointInteractable vp3 = ob.AddComponent<ScenicViewpointInteractable>();
                vp3.Configure(
                    "Đài Vọng Cảnh Biển Mây",
                    "Đảo hoa anh đào lơ lửng giữa biển mây trôi, thác bạc đổ xuống chân trời kỳ ảo.",
                    radius: 2.45f,
                    seatOffset: new Vector3(0f, 0.28f, 0f),
                    camFocusOffset: new Vector3(0f, 4.9f, 0f),
                    zoomOut: 1.25f,
                    facingDirection: Vector2.up);
            }

            // D. Animated Glass Wind-Chime Trellises (static cedar frame + 2 gently swaying glass chime pendulums!)
            if (_sprites.TryGetValue("sakura_windchime_frame", out Sprite wcFrameSp))
            {
                _sprites.TryGetValue("sakura_windchime_chime_left", out Sprite wcLeftSp);
                _sprites.TryGetValue("sakura_windchime_chime_right", out Sprite wcRightSp);

                Vector3[] chimes =
                {
                    CampfirePos + new Vector3(-3.8f, 1.4f, 0f),
                    SwingClearingPos + new Vector3(-2.6f, -1.3f, 0f),
                    new Vector3(-5.6f, 17.4f, 0f),
                    new Vector3( 5.6f, 17.4f, 0f),
                };
                for (int i = 0; i < chimes.Length; i++)
                {
                    GameObject perg = PlaceStandingProp(parent, $"WindChimePergola_{i:00}", wcFrameSp, chimes[i], 1.16f, Color.white,
                        false, Vector2.zero, Vector2.zero);
                    AddChildBox(perg.transform, "PergolaPostCol_L", new Vector2(-0.68f, 0.04f), new Vector2(0.24f, 0.24f));
                    AddChildBox(perg.transform, "PergolaPostCol_R", new Vector2( 0.68f, 0.04f), new Vector2(0.24f, 0.24f));

                    List<Transform> pendulums = new List<Transform>(2);
                    if (wcLeftSp != null)
                    {
                        GameObject cl = new GameObject("WindChimePendulum_Blue");
                        cl.transform.SetParent(perg.transform, false);
                        cl.transform.localPosition = new Vector3(-0.266f, 1.340f, 0f);
                        SpriteRenderer sr = cl.AddComponent<SpriteRenderer>();
                        sr.sprite = wcLeftSp;
                        if (_litPropMat != null) sr.sharedMaterial = _litPropMat;
                        sr.sortingLayerName = "Y_Sorted";
                        sr.sortingOrder = 1;
                        sr.spriteSortPoint = SpriteSortPoint.Pivot;
                        pendulums.Add(cl.transform);
                    }
                    if (wcRightSp != null)
                    {
                        GameObject cr = new GameObject("WindChimePendulum_Pink");
                        cr.transform.SetParent(perg.transform, false);
                        cr.transform.localPosition = new Vector3(0.234f, 1.340f, 0f);
                        SpriteRenderer sr = cr.AddComponent<SpriteRenderer>();
                        sr.sprite = wcRightSp;
                        if (_litPropMat != null) sr.sharedMaterial = _litPropMat;
                        sr.sortingLayerName = "Y_Sorted";
                        sr.sortingOrder = 1;
                        sr.spriteSortPoint = SpriteSortPoint.Pivot;
                        pendulums.Add(cr.transform);
                    }
                    if (pendulums.Count > 0)
                    {
                        SakuraWindChimeSway sway = perg.AddComponent<SakuraWindChimeSway>();
                        sway.Configure(pendulums.ToArray(), speed: 1.85f, maxAngle: 9.5f);
                    }
                }
            }

            // E. Mossy Stone Lanterns (Toro) — grand shrine gate lanterns (1.06x) vs intimate courtyard/shrine lanterns (0.84x)
            (Vector3 pos, float sc)[] stoneLanternSpots =
            {
                (EntryToriiPos + new Vector3(-3.8f, -0.2f, 0f), 1.06f),
                (EntryToriiPos + new Vector3( 3.8f, -0.2f, 0f), 1.06f),
                (OverlookToriiPos + new Vector3(-4.0f, -0.3f, 0f), 1.06f),
                (OverlookToriiPos + new Vector3( 4.0f, -0.3f, 0f), 1.06f),
                (new Vector3(-8.8f, 17.8f, 0f), 0.84f),
                (new Vector3( 8.8f, 17.8f, 0f), 0.84f),
                (WishShrinePos + new Vector3(-2.6f, -0.4f, 0f), 0.86f),
                (WishShrinePos + new Vector3( 2.6f, -0.4f, 0f), 0.86f),
            };
            if (_sprites.TryGetValue("sakura_stone_lantern", out Sprite toroSp))
            {
                for (int i = 0; i < stoneLanternSpots.Length; i++)
                {
                    float sc = stoneLanternSpots[i].sc;
                    GameObject l = PlaceStandingProp(parent, $"StoneLantern_{i:00}", toroSp, stoneLanternSpots[i].pos, sc, Color.white,
                        true, new Vector2(0.68f * sc, 0.36f * sc), new Vector2(0f, 0.08f * sc));
                    AddWarmLanternLight(l.transform, $"ToroLight_{i:00}", new Vector3(0f, 0.97f, 0f), 0.70f, 3.8f, 0.18f, lanternLights, lanternHalos);
                }
            }

            // F. Curved Cedar Paper Lantern Lamp Posts — consistent scale 1.2 as requested!
            Vector3[] paperLanternSpots =
            {
                new Vector3(-8.0f, -14.2f, 0f),
                new Vector3(-9.6f,  -4.4f, 0f),
                new Vector3(-16.2f, -1.2f, 0f),
                new Vector3( 9.5f,  -1.8f, 0f),
                new Vector3(18.2f,   0.4f, 0f),
                new Vector3( 9.6f, -12.4f, 0f),
                new Vector3(28.4f, -12.4f, 0f),
                new Vector3(-3.0f,   5.2f, 0f),
            };
            if (_sprites.TryGetValue("sakura_paper_lantern_post", out Sprite plSp))
            {
                const float lampScale = 1.20f;
                for (int i = 0; i < paperLanternSpots.Length; i++)
                {
                    GameObject l = PlaceStandingProp(parent, $"PaperLanternPost_{i:00}", plSp, paperLanternSpots[i], lampScale, Color.white,
                        true, new Vector2(0.44f * lampScale, 0.34f * lampScale), new Vector2(-0.16f * lampScale, 0.08f * lampScale));
                    AddWarmLanternLight(l.transform, $"PaperLight_{i:00}", new Vector3(0.156f, 1.08f, 0f), 0.68f, 4.0f, 0.18f, lanternLights, lanternHalos);
                }
            }
        }

        // =====================================================================
        // 6. SPRING SHADOWS, WIND SWAY, SOFT CLOUD DAPPLES & SUN WASH
        // =====================================================================
        private static int BuildShadowsSwayAndSunOverlays(Transform shadowsGroup, params Transform[] propRoots)
        {
            MapShadowPreset preset = new MapShadowPreset
            {
                Id = "SakuraSanctuary",
                SunAzimuthDegrees = 148f,
                ShadowLength = 0.72f,
                VerticalProjectionScale = 0.72f,
                ShadowColor = new Color(0.14f, 0.22f, 0.28f, 1f),
                ShadowIntensity = 0.58f,
                BaseSoftness = 0.024f,
                TipSoftness = 0.095f,
                TipFade = 0.24f,
                SourceAlphaCutoff = 0.68f,
                ContactShadowColor = new Color(0.12f, 0.20f, 0.26f, 1f),
                ContactShadowIntensity = 0.48f,
                HasNorthCliffPlateau = false
            };

            Material castMat = GetOrCreateMaterial("Mat_CastShadow_Sakura", "ThungLungVanMoc/2D/PixelProjectedShadow");
            Material contactStripMat = GetOrCreateMaterial("Mat_ContactStrip_Sakura", "ThungLungVanMoc/2D/SoftMultiplyContactShadow");
            Material contactRadialMat = GetOrCreateMaterial("Mat_ContactRadial_Sakura", "ThungLungVanMoc/2D/SoftMultiplyContactShadow");
            if (contactRadialMat != null)
            {
                contactRadialMat.SetFloat("_UseTextureAlpha", 1.0f);
                contactRadialMat.SetFloat("_TexAlphaMax", 0.30f);
                EditorUtility.SetDirty(contactRadialMat);
            }

            GameObject ctrlObj = new GameObject("Map_Shadow_Settings");
            ctrlObj.transform.SetParent(shadowsGroup, false);
            MapShadowController shadowCtrl = ctrlObj.AddComponent<MapShadowController>();
            shadowCtrl.castShadowMaterial = castMat;
            shadowCtrl.contactShadowMaterial = contactStripMat;
            shadowCtrl.contactRadialMaterial = contactRadialMat;
            shadowCtrl.sunAzimuthDegrees = preset.SunAzimuthDegrees;
            shadowCtrl.shadowLength = preset.ShadowLength;
            shadowCtrl.verticalProjectionScale = preset.VerticalProjectionScale;
            shadowCtrl.shadowColor = preset.ShadowColor;
            shadowCtrl.shadowIntensity = preset.ShadowIntensity;
            shadowCtrl.baseSoftness = preset.BaseSoftness;
            shadowCtrl.tipSoftness = preset.TipSoftness;
            shadowCtrl.tipFade = preset.TipFade;
            shadowCtrl.sourceAlphaCutoff = preset.SourceAlphaCutoff;
            shadowCtrl.contactShadowColor = preset.ContactShadowColor;
            shadowCtrl.contactShadowIntensity = preset.ContactShadowIntensity;
            shadowCtrl.ApplySettings();

            MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, preset);

            for (int r = 0; r < propRoots.Length; r++)
            {
                foreach (SpriteRenderer sr in propRoots[r].GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr == null) continue;
                    ProjectedSpriteShadow pss = sr.GetComponent<ProjectedSpriteShadow>();
                    if (pss == null) continue;
                    string n = sr.gameObject.name;
                    bool strip = n.Contains("Lake") || n.Contains("Fish") || n.Contains("Koi") || n.Contains("Minnow")
                        || n.Contains("Petal") || n.Contains("Carpet") || n.Contains("Wildflower")
                        || n.Contains("Bridge") || n.Contains("Halo") || n.Contains("Picnic") || n.Contains("Waystone")
                        || n.Contains("Dais") || n.Contains("Floating") || n.Contains("WindChimePendulum")
                        || n.Contains("SwingSeat") || n.Contains("SwingRopes");
                    if (strip)
                    {
                        Transform sc = sr.transform.Find("_CastShadow");
                        if (sc != null) UnityEngine.Object.DestroyImmediate(sc.gameObject);
                        UnityEngine.Object.DestroyImmediate(pss);
                    }
                }
            }

            int swayCount = 0;
            for (int r = 0; r < propRoots.Length; r++)
            {
                foreach (SpriteRenderer sr in propRoots[r].GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr == null || sr.sprite == null) continue;
                    string n = sr.gameObject.name;
                    if (n == "_CastShadow") continue;
                    bool isFoliage = n.Contains("Tree") || n.Contains("Sakura") || n.Contains("Willow")
                        || n.Contains("Bush") || n.Contains("WildflowerTuft");
                    if (!isFoliage || n.Contains("Torii") || n.Contains("Bridge") || n.Contains("Lake")
                        || n.Contains("Carpet") || n.Contains("Petal") || n.Contains("Dais")
                        || n.Contains("Grotto") || n.Contains("Springhead") || n.Contains("Boulder"))
                        continue;

                    sr.sharedMaterial = _foliageSwayMat;
                    SakuraFoliageSwayBinder binder = sr.GetComponent<SakuraFoliageSwayBinder>();
                    if (binder == null) binder = sr.gameObject.AddComponent<SakuraFoliageSwayBinder>();
                    binder.ApplyUvRect();

                    ProjectedSpriteShadow pss = sr.GetComponent<ProjectedSpriteShadow>();
                    if (pss != null)
                    {
                        SerializedObject so = new SerializedObject(pss);
                        SerializedProperty cleanMatProp = so.FindProperty("cleanSourceMaterial");
                        SerializedProperty foliageProp = so.FindProperty("isFoliageShadow");
                        SerializedProperty stripProp = so.FindProperty("stripBakedBaseOval");
                        if (cleanMatProp != null) cleanMatProp.objectReferenceValue = _foliageSwayMat;
                        if (foliageProp != null) foliageProp.boolValue = true;
                        if (stripProp != null) stripProp.boolValue = false;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        pss.RefreshProperties(force: true);
                    }
                    swayCount++;
                }
            }

            Sprite whiteSp = LoadWhite4x4Sprite();
            if (whiteSp != null)
            {
                Material cloudMat = GetOrCreateMaterial("Mat_Sakura_CloudShadows", "ThungLungVanMoc/2D/CloudShadows");
                if (cloudMat != null)
                {
                    cloudMat.SetColor("_ShadowColor", new Color(0.58f, 0.68f, 0.86f, 1f));
                    cloudMat.SetFloat("_ShadowOpacity", 0.28f);
                    cloudMat.SetFloat("_CloudScale", 0.068f);
                    cloudMat.SetVector("_CloudSpeed", new Vector4(0.52f, -0.14f, 0f, 0f));
                    cloudMat.SetFloat("_EdgeShade", 0.0f);
                    cloudMat.SetVector("_MapHalfSize", new Vector4(42f, 31f, 0f, 0f));
                    EditorUtility.SetDirty(cloudMat);

                    GameObject cloudGo = new GameObject("Dynamic_Cloud_Shadows");
                    cloudGo.transform.SetParent(shadowsGroup, false);
                    cloudGo.transform.position = new Vector3(0f, -5f, 0f);
                    cloudGo.transform.localScale = new Vector3(86f, 52f, 1f);
                    SpriteRenderer sr = cloudGo.AddComponent<SpriteRenderer>();
                    sr.sprite = whiteSp;
                    sr.sharedMaterial = cloudMat;
                    sr.sortingLayerName = "Canopy";
                    sr.sortingOrder = 5;
                }

                Material sunMat = GetOrCreateMaterial("Mat_Sakura_SunAtmosphere", "ThungLungVanMoc/2D/SunAtmosphereOverlay");
                if (sunMat != null)
                {
                    sunMat.SetColor("_SunColor", new Color(1.00f, 0.92f, 0.72f, 1f));
                    sunMat.SetFloat("_CornerGlowStrength", 0.080f);
                    sunMat.SetFloat("_RayStrength", 0.072f);
                    sunMat.SetFloat("_CloudScale", 0.068f);
                    sunMat.SetVector("_CloudSpeed", new Vector4(0.52f, -0.14f, 0f, 0f));
                    sunMat.SetVector("_MapHalfSize", new Vector4(42f, 31f, 0f, 0f));
                    EditorUtility.SetDirty(sunMat);

                    GameObject sunGo = new GameObject("Dynamic_Sun_Atmosphere");
                    sunGo.transform.SetParent(shadowsGroup, false);
                    sunGo.transform.position = new Vector3(0f, -5f, 0f);
                    sunGo.transform.localScale = new Vector3(86f, 52f, 1f);
                    SpriteRenderer sr = sunGo.AddComponent<SpriteRenderer>();
                    sr.sprite = whiteSp;
                    sr.sharedMaterial = sunMat;
                    sr.sortingLayerName = "Canopy";
                    sr.sortingOrder = 6;
                }
            }

            return swayCount;
        }

        // =====================================================================
        // 7. FALLING & GROUND-SETTLING PETALS/LEAVES, SUNBEAMS & NIGHT FIREFLIES
        // =====================================================================
        private static void BuildPetalsSunbeamsAndFireflies(
            Transform parent,
            List<Light2D> lanternLights,
            List<SpriteRenderer> lanternHalos)
        {
            GameObject petalHost = new GameObject("Sakura_FallingAndSettlingPetals");
            petalHost.transform.SetParent(parent, false);
            SakuraPetalWindController petalCtrl = petalHost.AddComponent<SakuraPetalWindController>();

            List<Sprite> petals = new List<Sprite>();
            if (_sprites.TryGetValue("vfx_sakura_petal_a", out Sprite pa)) petals.Add(pa);
            if (_sprites.TryGetValue("vfx_sakura_petal_b", out Sprite pb)) petals.Add(pb);
            if (_sprites.TryGetValue("vfx_sakura_petal_c", out Sprite pc)) petals.Add(pc);

            List<Sprite> leaves = new List<Sprite>();
            if (_sprites.TryGetValue("vfx_meadow_leaf_a", out Sprite la)) leaves.Add(la);
            if (_sprites.TryGetValue("vfx_meadow_leaf_b", out Sprite lb)) leaves.Add(lb);

            petalCtrl.Configure(petals.ToArray(), leaves.ToArray(), new Vector2(-39f, -28f), new Vector2(39f, 18.8f));

            Material addPartMat = GetOrCreateAdditiveParticleMat("Mat_Sakura_FireflyAdd", "vfx_firefly_orb");
            Material pollenMat = GetOrCreateAdditiveParticleMat("Mat_Sakura_PollenAdd", "vfx_sun_mote");

            ParticleSystem fireflies = CreateSafeParticleSystem(parent, "PS_NightFireflies", addPartMat, "AtmosphereFX", 9,
                area: new Vector2(76f, 44f), rate: 0f, lifeMin: 4.0f, lifeMax: 7.5f, sizeMin: 0.24f, sizeMax: 0.44f,
                colA: new Color(0.84f, 1.00f, 0.56f, 0.92f), colB: new Color(1.00f, 0.95f, 0.62f, 0.88f),
                vx: new Vector2(-0.35f, 0.35f), vy: new Vector2(-0.18f, 0.32f));
            fireflies.transform.position = new Vector3(0f, -4f, 0f);

            ParticleSystem pollen = CreateSafeParticleSystem(parent, "PS_SunlitMeadowPollen", pollenMat, "AtmosphereFX", 8,
                area: new Vector2(76f, 44f), rate: 16f, lifeMin: 3.5f, lifeMax: 6.5f, sizeMin: 0.14f, sizeMax: 0.28f,
                colA: new Color(1.00f, 0.95f, 0.72f, 0.56f), colB: new Color(1.00f, 0.88f, 0.92f, 0.50f),
                vx: new Vector2(0.18f, 0.55f), vy: new Vector2(-0.12f, 0.22f));
            pollen.transform.position = new Vector3(0f, -4f, 0f);

            Vector3[] sunbeamSpots =
            {
                new Vector3(-24.0f,  4.0f, 0f),
                new Vector3(-16.5f, -5.5f, 0f),
                new Vector3(-26.0f, 12.0f, 0f),
                new Vector3( -5.5f,-19.5f, 0f),
                new Vector3(  1.5f, -2.0f, 0f),
                new Vector3( -2.5f,  9.5f, 0f),
                new Vector3(  0.5f, 17.0f, 0f),
                new Vector3( 11.5f,  2.5f, 0f),
                new Vector3( 22.5f,  6.5f, 0f),
                new Vector3( 17.0f,-12.0f, 0f),
                new Vector3( 23.0f,-16.5f, 0f),
                new Vector3(  9.0f,-22.0f, 0f),
            };

            GameObject atmoHost = new GameObject("SakuraSanctuary_AtmosphereController");
            atmoHost.transform.SetParent(parent, false);
            SakuraSanctuaryAtmosphere atmo = atmoHost.AddComponent<SakuraSanctuaryAtmosphere>();
            atmo.Configure(sunbeamSpots, fireflies, pollen, lanternLights.ToArray(), lanternHalos.ToArray());
        }

        // =====================================================================
        // 8. CAMPFIRE CHECKPOINT, SPAWN MARKERS & RETURN PORTAL TO MAP 1A
        // =====================================================================
        private static void BuildSpawnsCampfireAndPortals(Transform parent)
        {
            Transform spawns = CreateGroup(parent, "Player_Spawns");
            CreateMarker(spawns, SakuraSanctuaryConstants.SpawnFromMap1A, SpawnFrom1APos);
            CreateMarker(spawns, SakuraSanctuaryConstants.SpawnFromMap2D, SpawnFrom2DPos);
            CreateMarker(spawns, SakuraSanctuaryConstants.SpawnCheckpoint, CampfirePos + new Vector3(0f, -0.82f, 0f));

            GameObject cpObj = new GameObject("Checkpoint_cp_sakura_sanctuary");
            cpObj.transform.SetParent(parent, false);
            cpObj.transform.position = CampfirePos;
            CheckpointInteractable cp = cpObj.AddComponent<CheckpointInteractable>();
            cp.Configure(
                SakuraSanctuaryConstants.CheckpointId,
                "Thảo Nguyên Anh Đào",
                SakuraSanctuaryConstants.SceneName,
                SakuraSanctuaryConstants.SpawnCheckpoint,
                1.70f,
                preBoss: false);

            GameObject retPortal = new GameObject("Portal_ReturnTo_Map1A");
            retPortal.transform.SetParent(parent, false);
            retPortal.transform.position = ReturnPortalPos;

            if (_sprites.TryGetValue("sakura_waystone_portal", out Sprite wsSp))
            {
                GameObject vis = new GameObject("WaystoneDais");
                vis.transform.SetParent(retPortal.transform, false);
                vis.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
                SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
                sr.sprite = wsSp;
                if (_litPropMat != null) sr.sharedMaterial = _litPropMat;
                sr.sortingLayerName = "GroundDetail";
                sr.sortingOrder = 5;
            }

            BoxCollider2D trig = retPortal.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(2.6f, 2.0f);
            Chapter2PortalTrigger pt = retPortal.AddComponent<Chapter2PortalTrigger>();
            pt.Configure(
                "Map1A_MocKhe",
                SakuraSanctuaryConstants.Map1AReturnSpawnMarker,
                useInteractPrompt: true,
                promptLabel: "[E] Trở về Làng Mộc Khê",
                placeholderMsg: "Không tìm thấy scene Map1A_MocKhe!");
        }

        // =====================================================================
        // SPRITE SLICING, ASSET LOADING & SMALL HELPERS
        // =====================================================================
        private static void EnsureAllSakuraSheetsSliced()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. sakura_tiles_64px.png (512x512 @ 64 PPU — 16-state organic curved paths + warm sandstone terrace!)
            List<SliceSpec> tileSpecs = new List<SliceSpec>();
            string[] r0 = { "grass_0", "grass_1", "grass_2", "grass_3", "grass_petals_0", "grass_petals_1", "grass_flowers_0", "grass_flowers_1" };
            string[] r3 = { "road_center_1", "road_center_2", "road_center_3", "road_inner_ne", "road_inner_se", "road_inner_sw", "road_inner_nw", "rim_grass" };
            string[] r4 = { "terrace_0", "terrace_1", "terrace_2", "terrace_3", "terrace_medallion", "balustrade_l", "balustrade_m", "balustrade_r" };
            string[] r5 = { "stepping_stones_0", "stepping_stones_1", "petal_carpet_0", "petal_carpet_1", "petal_carpet_2", "wildflower_patch_0", "wildflower_patch_1", "wildflower_patch_2" };
            for (int c = 0; c < 8; c++)
            {
                tileSpecs.Add(new SliceSpec(r0[c], c * 64, 448, 64, 64));
                tileSpecs.Add(new SliceSpec($"road_mask_{c}", c * 64, 384, 64, 64));
                tileSpecs.Add(new SliceSpec($"road_mask_{c + 8}", c * 64, 320, 64, 64));
                tileSpecs.Add(new SliceSpec(r3[c], c * 64, 256, 64, 64));
                tileSpecs.Add(new SliceSpec(r4[c], c * 64, 192, 64, 64));
                tileSpecs.Add(new SliceSpec(r5[c], c * 64, 128, 64, 64));
            }
            SliceSheet(TilesSheetPath, 64f, 1024, tileSpecs.ToArray());

            // 2. sakura_trees_64px.png (1024x512 @ 64 PPU — calibrated Y-sort ground-contact pivots so Aren NEVER gets buried by roots!)
            SliceSheet(TreesSheetPath, 64f, 1024, new[]
            {
                new SliceSpec("sakura_tree_ancient_weeping",   0, 256, 256, 256, 0.5f, 0.105f),
                new SliceSpec("sakura_tree_blush_lg",        256, 256, 192, 256, 0.5f, 0.095f),
                new SliceSpec("sakura_tree_yoshino_lg",      448, 256, 192, 256, 0.5f, 0.095f),
                new SliceSpec("sakura_tree_emerald_meadow",  640, 256, 192, 256, 0.5f, 0.095f),
                new SliceSpec("sakura_tree_deep_rose",       832, 256, 192, 256, 0.5f, 0.095f),
                new SliceSpec("sakura_tree_young",             0,  64, 128, 192, 0.5f, 0.095f),
                new SliceSpec("sakura_tree_willow_green",    128,  64, 192, 192, 0.5f, 0.105f),
                new SliceSpec("sakura_bush_bloom_a",         320, 128, 128, 128, 0.5f, 0.200f),
                new SliceSpec("sakura_bush_bloom_b",         448, 128, 128, 128, 0.5f, 0.200f),
                new SliceSpec("meadow_wildflower_tall_a",    576, 160,  64,  96, 0.5f, 0.120f),
                new SliceSpec("meadow_wildflower_tall_b",    640, 160,  64,  96, 0.5f, 0.120f),
                new SliceSpec("sakura_mossy_boulder_lg",     704, 128, 128, 128, 0.5f, 0.180f),
                new SliceSpec("sakura_mossy_boulder_sm",     832, 160,  96,  96, 0.5f, 0.200f),
            });

            // 3. sakura_props_64px.png (1024x512 @ 64 PPU — calibrated ground-contact pivots so Aren NEVER clips under standing props!)
            SliceSheet(PropsSheetPath, 64f, 1024, new[]
            {
                new SliceSpec("sakura_torii_arch",            0, 256, 256, 256, 0.5f, 0.10f),
                new SliceSpec("sakura_bridge_arched_h",     256, 320, 320, 192, 0.5f, 0.50f),
                new SliceSpec("sakura_gazebo_pavilion",     576, 256, 256, 256, 0.5f, 0.10f),
                new SliceSpec("sakura_waystone_portal",     832, 320, 192, 192, 0.5f, 0.48f),
                new SliceSpec("sakura_stone_lantern",         0, 128,  64, 128, 0.5f, 0.095f),
                new SliceSpec("sakura_paper_lantern_post",   64, 128,  64, 128, 0.5f, 0.095f),
                new SliceSpec("sakura_wind_chime_post",     576,   0, 128, 128, 0.5f, 0.09f),
                new SliceSpec("sakura_bench_wood",          192, 160, 128,  96, 0.5f, 0.155f),
                new SliceSpec("sakura_tree_swing",          320,  64, 128, 192, 0.5f, 0.165f),
                new SliceSpec("sakura_picnic_blanket",      448, 128, 128, 128, 0.5f, 0.50f),
                new SliceSpec("sakura_overlook_bench_n",    640, 160, 128,  96, 0.5f, 0.155f),
                new SliceSpec("sakura_lotus_lantern_float", 768, 192,  64,  64, 0.5f, 0.50f),
            });

            // 4. Living Multi-Layer Pixel-Art Sky World (Clean Alpine Sky Backdrop + Modular Floating Islands & Billowing Clouds!)
            SliceSheet(VistaSkyCleanPath, 64f, 1024, new[]
            {
                new SliceSpec("vista_sky_clean", 0, 0, 896, 448, 0.5f, 0.5f),
            }, filterMode: FilterMode.Point);

            SliceSheet(VistaActorsPath, 64f, 1024, new[]
            {
                new SliceSpec("vista_island_west_torii",   0, 512, 320, 256, 0.5f, 0.5f),
                new SliceSpec("vista_island_east_falls", 320, 512, 320, 256, 0.5f, 0.5f),
                new SliceSpec("vista_island_far_small",  640, 576, 192, 192, 0.5f, 0.5f),
                new SliceSpec("vista_crescent_moon",     832, 672,  96,  96, 0.5f, 0.5f),
                new SliceSpec("vista_star_twinkle",      928, 736,  32,  32, 0.5f, 0.5f),
                new SliceSpec("vista_cloud_bank_a",        0, 320, 512, 192, 0.5f, 0.5f),
                new SliceSpec("vista_cloud_bank_b",      512, 320, 512, 192, 0.5f, 0.5f),
                new SliceSpec("vista_cloud_bank_c",        0, 128, 512, 192, 0.5f, 0.5f),
                new SliceSpec("vista_cloud_puff_a",      512, 192, 256, 128, 0.5f, 0.5f),
                new SliceSpec("vista_cloud_puff_b",      768, 192, 256, 128, 0.5f, 0.5f),
                new SliceSpec("vista_cloud_puff_c",        0,   0, 320, 128, 0.5f, 0.5f),
            }, filterMode: FilterMode.Point);

            // 5. sakura_vfx_32px.png (256x128 @ 32 PPU)
            SliceSheet(VfxSheetPath, 32f, 512, new[]
            {
                new SliceSpec("vfx_sakura_petal_a",   0, 96, 32, 32, 0.5f, 0.5f),
                new SliceSpec("vfx_sakura_petal_b",  32, 96, 32, 32, 0.5f, 0.5f),
                new SliceSpec("vfx_sakura_petal_c",  64, 96, 32, 32, 0.5f, 0.5f),
                new SliceSpec("vfx_meadow_leaf_a",   96, 96, 32, 32, 0.5f, 0.5f),
                new SliceSpec("vfx_meadow_leaf_b",  128, 96, 32, 32, 0.5f, 0.5f),
                new SliceSpec("vfx_water_petals",   160, 64, 64, 64, 0.5f, 0.5f),
                new SliceSpec("vfx_firefly_orb",      0,  0, 64, 64, 0.5f, 0.5f),
                new SliceSpec("vfx_sun_mote",        64,  0, 64, 64, 0.5f, 0.5f),
            });

            // 6. Seamless Springhead Waterfall Grotto + Unified Crystal Koi Lake & Streams (64 PPU!)
            SliceSheet(SpringheadGrottoPath, 64f, 512, new[]
            {
                new SliceSpec("sakura_springhead_grotto", 0, 0, 320, 256, 0.5f, 0.14f),
            });
            SliceSheet(SakuraLakeBedPath, 64f, 2048, new[]
            {
                new SliceSpec("sakura_koi_lake_stream_bed", 0, 0, 768, 1152, 0.5f, 0.5f),
            });
            SliceSheet(SakuraLakeMaskPath, 64f, 2048, new[]
            {
                new SliceSpec("sakura_koi_lake_stream_mask", 0, 0, 768, 1152, 0.5f, 0.5f),
            });
            // 7. Flat Rustic Wooden Bridge (896x192 @ 64 PPU) + Articulated Swaying Wind-Chime Pergola Parts (256x128)
            SliceSheet(FlatWoodBridgePath, 64f, 1024, new[]
            {
                new SliceSpec("sakura_wood_bridge_flat", 0, 0, 896, 192, 0.5f, 0.5f),
            });
            SliceSheet(WindChimePartsPath, 64f, 512, new[]
            {
                new SliceSpec("sakura_windchime_frame",       0, 0, 128, 128, 0.5f, 0.08f),
                new SliceSpec("sakura_windchime_chime_left",  128, 0, 64, 128, 0.5f, 0.955f),
                new SliceSpec("sakura_windchime_chime_right", 192, 0, 64, 128, 0.5f, 0.955f),
            });
            // 8. Articulated Blossom Swing Parts (512x192 @ 64 PPU — 100% 2x2 pixel art!)
            SliceSheet(SwingPartsPath, 64f, 512, new[]
            {
                new SliceSpec("sakura_swing_frame",       0,   0, 128, 192, 0.5f, 0.165f),
                new SliceSpec("sakura_swing_seat_ropes",  128, 0, 128, 192, 0.5f, 0.8021f),
                new SliceSpec("sakura_swing_ropes_front", 256, 0, 128, 192, 0.5f, 0.8021f),
                new SliceSpec("sakura_swing_shadow",      384, 0, 128, 192, 0.5f, 0.50f),
            });
        }

        private static void SliceSheet(string assetPath, float ppu, int maxSize, SliceSpec[] specs, FilterMode filterMode = FilterMode.Point)
        {
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = ppu;
            imp.filterMode = filterMode;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = maxSize;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings tis = new TextureImporterSettings();
            imp.ReadTextureSettings(tis);
            tis.spriteMeshType = SpriteMeshType.FullRect;
            tis.spriteExtrude = 0;
            imp.SetTextureSettings(tis);

            SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dp = factories.GetSpriteEditorDataProviderFromObject(imp);
            if (dp != null)
            {
                dp.InitSpriteEditorDataProvider();
                SpriteRect[] rects = new SpriteRect[specs.Length];
                for (int i = 0; i < specs.Length; i++)
                {
                    rects[i] = new SpriteRect
                    {
                        name = specs[i].Name,
                        rect = new Rect(specs[i].X, specs[i].Y, specs[i].W, specs[i].H),
                        alignment = SpriteAlignment.Custom,
                        pivot = specs[i].Pivot,
                        spriteID = GUID.Generate()
                    };
                }
                dp.SetSpriteRects(rects);
                dp.Apply();
            }
            imp.SaveAndReimport();
        }

        private static void LoadAllSprites()
        {
            _sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (string path in new[] { TilesSheetPath, TreesSheetPath, PropsSheetPath, VistaSkyCleanPath, VistaActorsPath, VfxSheetPath, SpringheadGrottoPath, SakuraLakeBedPath, SakuraLakeMaskPath, FlatWoodBridgePath, WindChimePartsPath, SwingPartsPath })
            {
                foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (obj is Sprite sp) _sprites[sp.name] = sp;
            }
        }

        private static void PrepareMaterials()
        {
            _litPropMat = GetOrCreateMaterial("Mat_Sakura_PropLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
            _foliageSwayMat = GetOrCreateMaterial("Mat_Sakura_FoliageSway", "ThungLungVanMoc/2D/SakuraLeafBreeze");
            if (_foliageSwayMat != null)
            {
                _foliageSwayMat.SetFloat("_WindSpeed", 1.45f);
                _foliageSwayMat.SetFloat("_CrownSwayPixels", 4.8f);
                _foliageSwayMat.SetFloat("_LeafFlutterPixels", 1.75f);
                _foliageSwayMat.SetFloat("_RootLockHeight", 0.24f);
                EditorUtility.SetDirty(_foliageSwayMat);
            }
        }

        private static Material GetOrCreateMaterial(string matName, string shaderName)
        {
            EnsureFolderPath(MaterialsDir);
            string path = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find(shaderName);
            if (mat == null)
            {
                if (sh == null) return null;
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (sh != null && mat.shader != sh)
            {
                mat.shader = sh;
            }
            return mat;
        }

        private static Material GetOrCreateAdditiveParticleMat(string matName, string spriteName)
        {
            Material mat = GetOrCreateMaterial(matName, "ThungLungVanMoc/2D/Map1C_AdditiveParticle");
            if (mat == null) mat = GetOrCreateMaterial(matName, "Sprites/Default");
            if (mat != null)
            {
                Texture2D orbTex = EnsureStandaloneGlowOrbTexture(matName.Contains("Firefly"));
                if (orbTex != null && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", orbTex);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static Texture2D EnsureStandaloneGlowOrbTexture(bool isFirefly)
        {
            string texPath = MaterialsDir + (isFirefly ? "/Tex_SakuraFireflyOrb.png" : "/Tex_SakuraPollenOrb.png");
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (existing != null) return existing;

            const int sz = 32;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float r = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)) / 14.5f;
                    float a = r >= 1f ? 0f : Mathf.Clamp01(Mathf.Exp(-r * r * 3.8f));
                    Color c = isFirefly ? Color.Lerp(new Color(0.75f, 1.0f, 0.45f, a), new Color(1f, 1f, 0.88f, a), Mathf.Exp(-r * r * 18f))
                                        : new Color(1f, 0.96f, 0.82f, a);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        private static VolumeProfile EnsureBrightSereneVolumeProfile()
        {
            EnsureFolderPath(MaterialsDir);
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile != null) AssetDatabase.DeleteAsset(VolumeProfilePath);

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Profile_SakuraSanctuary";
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(0.96f);
            bloom.intensity.Override(0.30f);
            bloom.scatter.Override(0.54f);
            bloom.tint.Override(new Color(1.00f, 0.95f, 0.90f, 1f));
            AssetDatabase.AddObjectToAsset(bloom, profile);

            ColorAdjustments ca = profile.Add<ColorAdjustments>(true);
            ca.active = true;
            ca.postExposure.Override(0.08f);
            ca.contrast.Override(5f);
            ca.saturation.Override(8f);
            ca.colorFilter.Override(new Color(1.00f, 0.99f, 0.97f, 1f));
            AssetDatabase.AddObjectToAsset(ca, profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static Tile GetTile(string spriteName)
        {
            string path = $"{TilemapsDir}/Tile_{spriteName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            if (_sprites.TryGetValue(spriteName, out Sprite sp)) tile.sprite = sp;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static Tilemap CreateTilemap(Transform parent, string name, string sortingLayer, int sortingOrder, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer r = go.AddComponent<TilemapRenderer>();
            r.sortingLayerName = sortingLayer;
            r.sortingOrder = sortingOrder;
            if (mat != null) r.sharedMaterial = mat;
            return tm;
        }

        private static void PlaceWalkThroughTorii(Transform parent, string name, Vector3 pos, float scale)
        {
            if (!_sprites.TryGetValue("sakura_torii_arch", out Sprite sp)) return;
            GameObject go = PlaceStandingProp(parent, name, sp, pos, scale, Color.white, false, Vector2.zero, Vector2.zero);
            AddChildBox(go.transform, "ToriiPillar_L", new Vector2(-1.05f, 0.08f), new Vector2(0.52f, 0.40f));
            AddChildBox(go.transform, "ToriiPillar_R", new Vector2( 1.05f, 0.08f), new Vector2(0.52f, 0.40f));
        }

        private static GameObject PlaceStandingProp(
            Transform parent, string name, Sprite sp, Vector3 pos, float scale, Color tint,
            bool addCollider, Vector2 colSize, Vector2 colOffset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = tint;
            if (_litPropMat != null) sr.sharedMaterial = _litPropMat;
            sr.sortingLayerName = "Y_Sorted";
            sr.sortingOrder = 0;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;

            if (addCollider && colSize.sqrMagnitude > 0.001f)
            {
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = false;
                col.size = colSize / Mathf.Max(0.1f, scale);
                col.offset = colOffset / Mathf.Max(0.1f, scale);
            }
            return go;
        }

        private static GameObject PlaceSimpleDecor(Transform parent, string name, Sprite sp, Vector3 localOrWorldPos, float scale, string layer, int order, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localOrWorldPos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingLayerName = layer;
            sr.sortingOrder = order;
            if (layer == "Y_Sorted") sr.spriteSortPoint = SpriteSortPoint.Pivot;
            return go;
        }

        private static void AddWarmLanternLight(
            Transform parent, string name, Vector3 localOffset, float intensity, float outerRadius, float haloScale,
            List<Light2D> lights, List<SpriteRenderer> halos,
            string haloSortingLayer = "Props_High", int haloSortingOrder = 5)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localOffset;
            Light2D l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = new Color(1.00f, 0.82f, 0.52f, 1f);
            l.intensity = intensity;
            l.pointLightInnerRadius = 0.25f;
            l.pointLightOuterRadius = outerRadius;
            lights.Add(l);

            if (_sprites.TryGetValue("vfx_sun_mote", out Sprite haloSp))
            {
                GameObject hGo = new GameObject($"{name}_Halo");
                hGo.transform.SetParent(go.transform, false);
                hGo.transform.localScale = Vector3.one * haloScale;
                SpriteRenderer hSr = hGo.AddComponent<SpriteRenderer>();
                hSr.sprite = haloSp;
                Material addMat = GetOrCreateMaterial("Mat_Sakura_LanternHaloAdd", "ThungLungVanMoc/2D/Map1C_AdditiveParticle");
                if (addMat != null) hSr.sharedMaterial = addMat;
                hSr.color = new Color(1.00f, 0.80f, 0.44f, 0.16f);
                hSr.sortingLayerName = haloSortingLayer;
                hSr.sortingOrder = haloSortingOrder;
                halos.Add(hSr);
            }
        }

        private static ParticleSystem CreateSafeParticleSystem(
            Transform parent, string name, Material mat, string layer, int order,
            Vector2 area, float rate, float lifeMin, float lifeMax, float sizeMin, float sizeMax,
            Color colA, Color colB, Vector2 vx, Vector2 vy)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                if (mat != null) r.sharedMaterial = mat;
                r.sortingLayerName = layer;
                r.sortingOrder = order;
                r.renderMode = ParticleSystemRenderMode.Billboard;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(area.x, area.y, 0.1f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(vx.x, vx.y);
            vel.y = new ParticleSystem.MinMaxCurve(vy.x, vy.y);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            return ps;
        }

        private static void EnsureGameTimeOfDayInScene()
        {
            if (UnityEngine.Object.FindFirstObjectByType<GameTimeOfDayManager>() != null) return;
            GameObject todObj = new GameObject("Game_TimeOfDay_System");
            todObj.AddComponent<GameTimeOfDayManager>();
            todObj.AddComponent<TimeOfDayHud>();
        }

        private static Sprite LoadWhite4x4Sprite()
        {
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(White4x4FallbackPath))
                if (o is Sprite sp) return sp;
            return AssetDatabase.LoadAssetAtPath<Sprite>(White4x4FallbackPath);
        }

        private static void AddChildBox(Transform parent, string name, Vector2 offset, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            BoxCollider2D c = go.AddComponent<BoxCollider2D>();
            c.isTrigger = false;
            c.offset = offset;
            c.size = size;
        }

        private static void CreateSolidBoundary(Transform parent, string name, Vector3 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider2D c = go.AddComponent<BoxCollider2D>();
            c.isTrigger = false;
            c.size = size;
        }

        private static Transform CreateGroup(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void CreateMarker(Transform parent, string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
        }

        private static void EnsureFolderPath(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].path, scenePath, StringComparison.OrdinalIgnoreCase))
                {
                    list[i].enabled = true;
                    EditorBuildSettings.scenes = list.ToArray();
                    return;
                }
            }
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
