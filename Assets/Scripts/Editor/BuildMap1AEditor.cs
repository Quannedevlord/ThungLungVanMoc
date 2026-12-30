using System;
using System.Collections.Generic;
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
    /// Unity 6.3 LTS Scene Builder cho Map 1A - Lang Moc Khe (Assets/Scenes/Map1A_MocKhe.unity).
    /// Su dung 100% bo asset dong nhat 64px (chapter1_moc_khe_village_64px.png, PPU = 64 -> 1 o = 1 Unity unit)
    /// cho toan bo dia hinh, vach dat, song/thac/ho, cau, bac thang, nha, hang rao, cay va dao cu.
    /// Anh sang ban ngay tuoi sang (GlobalLight2D = #FFFDF7, Intensity = 1.10), khong phu mang toi/duc.
    /// Menu: ThungLungVanMoc/2. Build Map 1A (Moc Khe)
    /// </summary>
    public static class BuildMap1AEditor
    {
        private const string ScenePath = "Assets/Scenes/Map1A_MocKhe.unity";
        private const string TilesFolder64 = "Assets/Tilemaps/MocKheVillage64";
        private const string BuildingsMocKheFolder = "Assets/Sprites/Environment/Buildings/MocKhe";
        private const string PineExtrasPath = "Assets/Sprites/Environment/Chapter1/map1a_pine_extras_64px.png";
        private const string HubExtrasPath = "Assets/Sprites/Environment/Chapter1/map1a_town_hub_extras_64px.png";
        private const string GrandFountainPath = "Assets/Sprites/Environment/Chapter1/map1a_grand_fountain_64px.png";
        private const string VillageNpcsPath = "Assets/Sprites/Characters/NPCs/map1a_village_npcs_64px.png";
        private const string SpiritLakePath = "Assets/Sprites/Environment/Chapter1/map1a_spirit_lake_64px.png";
        private const string SePondPath = "Assets/Sprites/Environment/Chapter1/map1a_spirit_pond_se_64px.png";
        private const string CrystalRiverPath = "Assets/Sprites/Environment/Chapter1/map1a_crystal_river_64px.png";
        private const string PixelLeafPath = "Assets/Sprites/Environment/EnvironmentFX/fx_pixel_leaf_64px.png";
        private const string WhiteOverlayPath = "Assets/Sprites/Environment/EnvironmentFX/fx_white_4x4.png";
        private const string SmokePuffPath = "Assets/Sprites/Environment/EnvironmentFX/fx_smoke_puff_32px.png";

        // Pham vi luoi 68 x 52 tiles (PPU = 64, 1 tile = 1x1 world unit - Thi tran Trung tam Lang Moc Khe!)
        private const int MinX = -34;
        private const int MaxX = 33;
        private const int MinY = -26;
        private const int MaxY = 25;

        private static readonly string[] FxSheetPaths =
        {
            "Assets/Sprites/Environment/EnvironmentFX/atmosphere_animated_fx_32px.png",
            "Assets/Sprites/Environment/EnvironmentFX/atmosphere_canopy_overlays_32px.png"
        };

        private static Dictionary<string, Sprite> _sprites;
        private static Dictionary<string, Tile> _tileCache;
        private static HashSet<string> _missingSprites;

        [MenuItem("ThungLungVanMoc/2. Build Map 1A (Moc Khe)", priority = 2)]
        public static void BuildMap1A()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 1A (Moc Khe)", "Loading 64px village sprites & subtle FX...", 0.1f);
                EnsurePineExtrasSliced();
                EnsureHubExtrasSliced();
                EnsureGrandFountainSliced();
                EnsureVillageNpcsSliced();
                EnsureSpiritLakeSliced();
                EnsureSePondSliced();
                EnsureCrystalRiverSliced();
                EnsureVillageBuildingsSliced();
                _sprites = LoadAllSprites();
                _tileCache = new Dictionary<string, Tile>(StringComparer.Ordinal);
                _missingSprites = new HashSet<string>(StringComparer.Ordinal);

                // Tu dong chay Setup Tool neu bo 64px chua slice
                if (!_sprites.ContainsKey("meadow_grass_r0c0") ||
                    !_sprites.ContainsKey("cliff_earth_tall_r0c1") ||
                    !_sprites.ContainsKey("plaza_cobble_r1c1") ||
                    !_sprites.ContainsKey("void_fog_cloud_large"))
                {
                    Debug.Log("[BuildMap1AEditor] Phat hien sprite 64px hoac FX chua slice -> Tu dong chay PixelArtSetupTool...");
                    PixelArtSetupTool.RunSetupAll();
                    EnsurePineExtrasSliced();
                EnsureHubExtrasSliced();
                EnsureGrandFountainSliced();
                EnsureVillageNpcsSliced();
                EnsureSpiritLakeSliced();
                EnsureSePondSliced();
                EnsureCrystalRiverSliced();
                EnsureVillageBuildingsSliced();
                _sprites = LoadAllSprites();
                }

                PixelArtSetupTool.ConfigureSortingLayers();
                PixelArtSetupTool.ConfigureYSorting();

                EnsureFolderPath(TilesFolder64);
                EnsureFolderPath("Assets/Scenes");

                EditorUtility.DisplayProgressBar("Build Map 1A (Moc Khe)", "Creating scene & bright daytime lighting...", 0.2f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                SetupCameraAndLighting();

                // 7 nhom Hierarchy chuan theo spec
                GameObject grp01 = new GameObject("01_Grid_And_Tilemaps");
                GameObject grp02 = new GameObject("02_Buildings_And_Structures");
                GameObject grp03 = new GameObject("03_Nature_And_Forest");
                GameObject grp04 = new GameObject("04_CombatYard_Props");
                GameObject grp05 = new GameObject("05_Canopy_And_Shadows");
                GameObject grp06 = new GameObject("06_Atmosphere_And_VoidFog");
                GameObject grp07 = new GameObject("07_Interactables_And_Spawns");

                EditorUtility.DisplayProgressBar("Build Map 1A (Moc Khe)", "Painting 64px grass, dirt roads, 9-slice plaza, 3-tier cliffs & modular river...", 0.38f);
                BuildTilemaps(grp01.transform);

                EditorUtility.DisplayProgressBar("Build Map 1A (Moc Khe)", "Placing waterfalls, bridges, stairs, gate arch, 5 houses & fenced farms...", 0.56f);
                BuildBuildingsPlazaAndStructures(grp02.transform);

                EditorUtility.DisplayProgressBar("Build Map 1A (Moc Khe)", "Planting dense West/North/East forests & forest wisps...", 0.72f);
                BuildNatureAndForest(grp03.transform);

                EditorUtility.DisplayProgressBar("Build Map 1A (Moc Khe)", "Building open South combat yard, camp props & South fence...", 0.82f);
                BuildCombatYardProps(grp04.transform);

                EditorUtility.DisplayProgressBar("Build Map 1A (Moc Khe)", "Adding subtle grounding shadows & light sunbeams (no dark canopy overlays)...", 0.88f);
                BuildSubtleShadowsAndSunbeams(grp05.transform);

                EditorUtility.DisplayProgressBar("Build Map 1A (Moc Khe)", "Adding water FX, compact VoidFog_PreSword & corner VoidFog_PreBoss...", 0.94f);
                BuildAtmosphereAndVoidFog(grp06.transform);

                EditorUtility.DisplayProgressBar("Build Map 1A (Moc Khe)", "Configuring 07_Interactables_And_Spawns & world bounds...", 0.97f);
                BuildInteractablesAndSpawns(grp07.transform);

                ApplyExactYSortAnchors(grp02.transform, grp03.transform, grp04.transform, grp07.transform);
                MapShadowController shadowCtrl = grp05.GetComponentInChildren<MapShadowController>();
                int castShadowCount = MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, MapShadowPreset.Map1A);
                ApplyFireAndWindowGlows(grp02.transform, grp04.transform, grp06.transform);
                ApplyWaterFlowMaterials(grp01.transform, grp02.transform);

                // Cutaway Interior Chambers (off-map east X=110..215, built after outdoor shadows so sun cast shadows never bleed indoors)
                GameObject grp08 = new GameObject("08_Interior_Chambers");
                BuildInteriorChambersAndDoors(grp08.transform, grp02.transform, grp07.transform);

                // Bake static shoreline water reflections & initialize ALL Crystal Spirit Lakes (West Lake + SE Pond!)
                int lakeReflCount = 0;
                foreach (LakeWaterReflector r in grp02.GetComponentsInChildren<LakeWaterReflector>(true))
                    lakeReflCount += r.RebuildStaticReflections();
                foreach (SpiritLakeController c in grp02.GetComponentsInChildren<SpiritLakeController>(true))
                    c.ApplyVisualState();
                Debug.Log($"[BuildMap1AEditor] Crystal lakes static reflections baked: {lakeReflCount}");

                // Global 4-period Day/Night Time-of-Day system (Sang / Trua / Chieu / Toi) + Medieval Clock HUD + Chapter 1 Audio System
                GameObject timeSysGo = new GameObject("Game_TimeOfDay_System");
                timeSysGo.AddComponent<GameTimeOfDayManager>();
                timeSysGo.AddComponent<TimeOfDayHud>();
                Chapter1AudioSetupEditor.AttachAudioSystemToActiveScene();

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    Debug.Log($"[BuildMap1AEditor] Da dung thanh cong Map 1A (64px) tai: {ScenePath} | Cast shadows: {castShadowCount}");
                }
                else
                {
                    Debug.LogError($"[BuildMap1AEditor] Loi khi luu Scene: {ScenePath}");
                }

                if (_missingSprites.Count > 0)
                {
                    Debug.LogWarning("[BuildMap1AEditor] Cac sprite khong tim thay: " + string.Join(", ", _missingSprites));
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void SetupCameraAndLighting()
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0.0f, -0.5f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.backgroundColor = new Color(0.28f, 0.44f, 0.22f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            // Tat Post-Processing tren Camera de tranh Vignette/Color Grading lam xin xanh la
            camData.renderPostProcessing = false;
            CameraFollow2D camFollow = camObj.AddComponent<CameraFollow2D>();
            camFollow.ConfigureBounds(new Vector2(-34.0f, -26.0f), new Vector2(34.0f, 26.0f));

            // Anh sang ban ngay am diu mat (kem nga vang nhe, tranh choi mat tren da lat & mai rom)
            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D globalLight = lightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.96f;
            globalLight.color = new Color(1.0f, 0.975f, 0.915f, 1f);
        }

        #region 01_Grid_And_Tilemaps

        private static void BuildTilemaps(Transform parent)
        {
            GameObject gridObj = new GameObject("Grid");
            gridObj.transform.SetParent(parent, false);
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 1f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            Tilemap tmGround = CreateTilemap(gridObj.transform, "Tilemap_Ground", "Ground", 0, false);
            Tilemap tmRoad = CreateTilemap(gridObj.transform, "Tilemap_GroundDetail", "GroundDetail", 1, false);
            Tilemap tmPlaza = CreateTilemap(gridObj.transform, "Tilemap_Plaza", "GroundDetail", 2, false);
            Tilemap tmWaterVisualH = CreateTilemap(gridObj.transform, "Tilemap_WaterVisual_H", "Water", 0, false);
            Tilemap tmWaterVisualV = CreateTilemap(gridObj.transform, "Tilemap_WaterVisual_V", "Water", 0, false);
            Tilemap tmWaterH = CreateTilemap(gridObj.transform, "Tilemap_Water_H", "Water", 0, true);
            Tilemap tmWaterV = CreateTilemap(gridObj.transform, "Tilemap_Water_V", "Water", 0, true);
            Tilemap tmWaterSurfH = CreateTilemap(gridObj.transform, "Tilemap_WaterSurface_H", "Water", 4, false);
            Tilemap tmWaterSurfV = CreateTilemap(gridObj.transform, "Tilemap_WaterSurface_V", "Water", 4, false);
            Tilemap tmCliffsFill = CreateTilemap(gridObj.transform, "Tilemap_Cliffs_SeamlessFill", "Props_Low", 1, false);
            Tilemap tmCliffs = CreateTilemap(gridObj.transform, "Tilemap_Cliffs", "Props_Low", 2, true);

            // =========================================================================
            // 1. NEN CO XANH TUOI (meadow_grass_r0c0..r1c2)
            // =========================================================================
            string[] grassVariants =
            {
                "meadow_grass_r0c0", "meadow_grass_r0c1", "meadow_grass_r0c2",
                "meadow_grass_r1c0", "meadow_grass_r1c2"
            };

            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    int hash = Mathf.Abs((x * 73856093) ^ (y * 19349663));
                    // Diem hoa trang nhe (meadow_grass_r1c1) rai tu nhien ~14%
                    string tileName = (hash % 7 == 0)
                        ? "meadow_grass_r1c1"
                        : grassVariants[hash % grassVariants.Length];
                    SetTile(tmGround, x, y, tileName);
                }
            }

            // =========================================================================
            // 2. DUONG DAT BO GOC MEM (dirt_road_r0c0..r2c3) - HINH CHU THAP (+) & BAI NAM
            // =========================================================================
            int width = MaxX - MinX + 1;
            int height = MaxY - MinY + 1;
            bool[,] dirtMask = new bool[width, height];

            Action<int, int, int, int> FillDirtRect = (x0, y0, x1, y1) =>
            {
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        if (x < MinX || x > MaxX || y < MinY || y > MaxY) continue;
                        dirtMask[x - MinX, y - MinY] = true;
                    }
                }
            };

            // Truc chinh Bac - Nam (X = -1..0, xuyen tu cong lang Nam -> Bai tap -> Cau thang go -> Quang truong -> Cau go -> Bac thang da -> Cong da co)
            FillDirtRect(-1, MinY, 0, MaxY);

            // Truc Dong (Y = -1..0, tu Quang truong qua khu cho, cau da sang Map 1B)
            FillDirtRect(6, -1, MaxX, 0);

            // Truc Tay (Y = -1..0, tu Quang truong sang khu Phap Su, Tiem Thuoc, Ho Linh Lon & qua cau sang Rung Tay!)
            FillDirtRect(-26, -1, -7, 0);
            FillDirtRect(-18, 0, -17, 4);
            FillDirtRect(-16, 0, -12, 3);
            FillDirtRect(-17, 4, -12, 5);
            FillDirtRect(-14, 6, -13, 8);

            // Hanh lang Bac quanh Hoi Quan Elen & Quan Tro Oak & Hearth (mo rong san truoc cua!)
            FillDirtRect(-10, 4, -5, 6);
            FillDirtRect(5, 3, 10, 6);

            // Nhanh noi Khu Cho & San Lo Ren phia Dong (X = 11..19, Y = 0..8)
            FillDirtRect(11, 0, 17, 7);
            FillDirtRect(11, 5, 19, 8);

            // Nhanh dan cu Tay-Nam & Coi xay gio (Y = -7, khop thang cua Coi xay gio, Nha go & loi re vao Nha mai do!)
            FillDirtRect(-19, -7, -1, -7);
            FillDirtRect(-19, -7, -18, -6);
            FillDirtRect(-12, -7, -11, -6);
            FillDirtRect(-15, -10, -15, -7);
            FillDirtRect(-15, -10, -14, -10);

            // Nhanh nong trai bac thang Dong-Nam & Nha kho (Y = -7, khop chinh giua cua Nha tranh & Nha kho do!)
            FillDirtRect(1, -7, 16, -7);
            FillDirtRect(10, -7, 10, -6);
            FillDirtRect(14, -7, 16, -6);

            // Bai tap vo & chien dau phia Nam rong thoang (bo goc mem)
            FillDirtRect(-8, -19, 7, -14);
            FillDirtRect(-9, -18, 8, -15);
            FillDirtRect(-6, -20, 5, -20);

            // Auto-tile dirt_road_r0c0..r2c3 theo mask
            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    if (!dirtMask[x - MinX, y - MinY]) continue;
                    string dirtTile = ResolveDirtAutoTile(dirtMask, x, y);
                    SetTile(tmRoad, x, y, dirtTile);
                }
            }

            // =========================================================================
            // 3. QUANG TRUONG DAI PHUN NUOC 9-SLICE (12x10 tai X = -6..5, Y = -5..4)
            //    + SAN CHO DONG LAT DA (9x5 tai X = 10..18, Y = 1..5)
            // =========================================================================
            PaintCobblePlaza(tmPlaza, -6, 5, -5, 4);
            PaintCobblePlaza(tmPlaza, 10, 18, 1, 5);

            // =========================================================================
            // 4. THUY HE PHA LE TRONG SUOT 100%: SONG BAC (Y=14) -> SUOI TAY (X=-22) & SUOI DONG (X=23) -> 2 HO PHA LE!
            //    Moi o song dung cung bang mau day cat/soi + cung shader CrystalLakeSurface voi Ho Linh & Ho La Sen -> 0 vet noi!
            //    Tach toan bo o nuoc duoi 3 cay cau sang Tilemap_WaterVisual_* (KHONG COLLIDER)
            // =========================================================================
            // 4a. Song Bac nam ngang (Y = 14) -> flows West -> East (+X), lien mach qua chan Thac Tay (-23..-21)!
            for (int x = MinX; x <= 22; x++)
            {
                if (x == -22) continue; // Nga ba T-junction duoi chan Thac Tay dat rieng ben duoi

                int v = Mathf.Abs(x) & 1;
                string hBed = $"criver_bed_h_{v}";
                string hMask = $"criver_mask_h_{v}";
                if (x == -1 || x == 0)
                {
                    SetTile(tmWaterVisualH, x, 14, hBed);
                }
                else
                {
                    SetTile(tmWaterH, x, 14, hBed);
                }
                SetTile(tmWaterSurfH, x, 14, hMask);
            }

            // 4b. Thuong nguon thac Tay (X=-22, Y=17) + 2 Nga ba T-junction tai (-22, 14) va (23, 14)
            SetTile(tmWaterV, -22, 17, "criver_bed_v_0");
            SetTile(tmWaterSurfV, -22, 17, "criver_mask_v_0");

            SetTile(tmWaterV, -22, 14, "criver_bed_t_south");
            SetTile(tmWaterSurfV, -22, 14, "criver_mask_t_south");

            SetTile(tmWaterV, 23, 14, "criver_bed_t_west_ns");
            SetTile(tmWaterSurfV, 23, 14, "criver_mask_t_west_ns");

            // 4b2. Suoi Linh phia Tay chay doc X = -22 tu chan Thac Tay -> Ho Linh Lon (-24.0, 5.5, Y=2..9) -> Cau Da Tay (Y=-1..0) -> Thac bac SW (Y=-12) -> Nam!
            for (int y = 9; y <= 13; y++)
            {
                int v = Mathf.Abs(y) & 1;
                SetTile(tmWaterV, -22, y, $"criver_bed_v_{v}");
                SetTile(tmWaterSurfV, -22, y, $"criver_mask_v_{v}");
            }
            for (int y = MinY; y <= 1; y++)
            {
                int v = Mathf.Abs(y) & 1;
                string vBed = $"criver_bed_v_{v}";
                if (y == -1 || y == 0)
                    SetTile(tmWaterVisualV, -22, y, vBed);
                else
                    SetTile(tmWaterV, -22, y, vBed);
                SetTile(tmWaterSurfV, -22, y, $"criver_mask_v_{v}");
            }

            // 4c. Thuong nguon suoi Dong tren cao nguyen Bac (X = 23, Y = 17..MaxY) -> chay thang vao dinh Thac Dong khong vet cat!
            //     + lop lot (23, 15) duoi bot chan Thac Dong de noi lien khit voi nga ba (23, 14)
            for (int y = 17; y <= MaxY; y++)
            {
                int v = Mathf.Abs(y) & 1;
                SetTile(tmWaterV, 23, y, $"criver_bed_v_{v}");
                SetTile(tmWaterSurfV, 23, y, $"criver_mask_v_{v}");
            }
            SetTile(tmWaterVisualV, 23, 15, "criver_bed_v_1");
            SetTile(tmWaterSurfV, 23, 15, "criver_mask_v_1");

            // 4d. Suoi Dong chay doc (X = 23, Y = -13..13) -> tach Y = -1..0 duoi cau da sang Visual khong collider
            for (int y = -13; y <= 13; y++)
            {
                int v = Mathf.Abs(y) & 1;
                string vBed = $"criver_bed_v_{v}";
                if (y == -1 || y == 0)
                {
                    SetTile(tmWaterVisualV, 23, y, vBed);
                }
                else
                {
                    SetTile(tmWaterV, 23, y, vBed);
                }
                SetTile(tmWaterSurfV, 23, y, $"criver_mask_v_{v}");
            }

            // 4e. Doan suoi thoat Nam tu Ho La Sen Trong Suot (X = 23, Y = MinY..-18 -> khop mep Y=-17.0 cua Ho 5x4!)
            for (int y = MinY; y <= -18; y++)
            {
                int v = Mathf.Abs(y) & 1;
                SetTile(tmWaterV, 23, y, $"criver_bed_v_{v}");
                SetTile(tmWaterSurfV, 23, y, $"criver_mask_v_{v}");
            }

            // =========================================================================
            // 5. VACH DAT PHU CO 2.5D (cao 3 o tai Y=15..17 & vach bac thang thap tai Y=-12)
            //    Bo trong hoan toan tai moi o cau thang (stair_stone_north_2x2 & stair_wood_2x1)
            // =========================================================================
            // 5a. Vach cao Bac (baseY = 15 -> Y = 15..17)
            PaintTallCliffSegment(tmCliffs, MinX, -24, 15, capLeft: false, capRight: false);
            // Thac Tay tai X = -23..-21 (waterfall_cliff_west_3x3)
            PaintTallCliffSegment(tmCliffs, -20, -5, 15, capLeft: false, capRight: true);

            // Lung trung tam lui nhe 1 o len Bac (baseY = 16 -> Y = 16..18) tao them co cho 2 ghe go hai ben duong
            PaintTallCliffSegment(tmCliffs, -4, -2, 16, capLeft: true, capRight: false);
            PaintTallCliffSegment(tmCliffs, 1, 3, 16, capLeft: false, capRight: true);
            PaintTallCliffSegment(tmCliffsFill, -1, 0, 16, capLeft: false, capRight: false);
            // Lap kin khe giat cap 14px giua x=-5/-4 va x=3/4
            SetTile(tmCliffsFill, -5, 17, "cliff_earth_tall_r0c1");
            SetTile(tmCliffsFill,  4, 17, "cliff_earth_tall_r0c1");
            SetTile(tmCliffsFill, -5, 16, "cliff_earth_tall_r1c1");
            SetTile(tmCliffsFill, -4, 17, "cliff_earth_tall_r1c1");
            SetTile(tmCliffsFill,  3, 17, "cliff_earth_tall_r1c1");
            SetTile(tmCliffsFill,  4, 16, "cliff_earth_tall_r1c1");

            PaintTallCliffSegment(tmCliffs, 4, 22, 15, capLeft: true, capRight: false);
            // Thac Dong tai X = 23 (waterfall_river_cascade_2x3)
            PaintTallCliffSegment(tmCliffs, 24, MaxX, 15, capLeft: false, capRight: false);

            // 5b. Vach dat thap ngan khu thi tran (Y >= -11) -> Bai tap & Cong Nam (Y <= -13) tai Y = -12
            //     Bo trong X = -22 (thac bac Suoi Linh Tay) & X = 23 (thac bac Suoi Dong)
            PaintLowCliffSegment(tmCliffs, -27, -23, -12, capLeft: true, capRight: false);
            PaintLowCliffSegment(tmCliffs, -21, -2, -12, capLeft: false, capRight: false);
            PaintLowCliffSegment(tmCliffs, 1, 22, -12, capLeft: false, capRight: false);
            PaintLowCliffSegment(tmCliffs, 24, 24, -12, capLeft: false, capRight: true);
            PaintLowCliffSegment(tmCliffsFill, -1, 0, -12, capLeft: false, capRight: false);

            SyncCompositeColliders(gridObj.transform);
        }

        private static void PaintCobblePlaza(Tilemap tmPlaza, int minX, int maxX, int minY, int maxY)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int row = (y == maxY) ? 0 : (y == minY ? 2 : 1);
                    int col = (x == minX) ? 0 : (x == maxX ? 2 : 1);
                    SetTile(tmPlaza, x, y, $"plaza_cobble_r{row}c{col}");
                }
            }
        }

        private static void SyncCompositeColliders(Transform gridTransform)
        {
            // Replace Unity CompositeCollider2D (which silently dropped 64 water/cliff tiles in Unity 6)
            // with deterministic merged solid BoxCollider2Ds computed directly from every filled Tilemap cell!
            foreach (Tilemap tm in gridTransform.GetComponentsInChildren<Tilemap>(true))
            {
                string nm = tm.gameObject.name;
                bool isWaterH = nm == "Tilemap_Water_H";
                bool isWaterV = nm == "Tilemap_Water_V";
                bool isCliffs = nm == "Tilemap_Cliffs";
                if (!isWaterH && !isWaterV && !isCliffs) continue;

                // Ensure clean solid static body with zero stale Composite/TilemapCollider2D
                tm.CompressBounds();
                CompositeCollider2D oldComp = tm.GetComponent<CompositeCollider2D>();
                if (oldComp != null) UnityEngine.Object.DestroyImmediate(oldComp);
                TilemapCollider2D oldTc = tm.GetComponent<TilemapCollider2D>();
                if (oldTc != null) UnityEngine.Object.DestroyImmediate(oldTc);
                foreach (BoxCollider2D oldBox in tm.GetComponents<BoxCollider2D>())
                    UnityEngine.Object.DestroyImmediate(oldBox);

                Rigidbody2D rb = tm.GetComponent<Rigidbody2D>();
                if (rb == null) rb = tm.gameObject.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;
                rb.simulated = true;

                // Inset perpendicular to river flow so Aren walks cleanly up to grassy banks without hitting grass walls
                float padL = 0f, padR = 0f, padB = 0f, padT = 0f;
                if (isWaterH) { padB = 0.14f; padT = 0.12f; }
                else if (isWaterV) { padL = 0.16f; padR = 0.16f; }

                BoundsInt cb = tm.cellBounds;
                bool[,] filled = new bool[cb.size.x, cb.size.y];
                for (int dy = 0; dy < cb.size.y; dy++)
                    for (int dx = 0; dx < cb.size.x; dx++)
                        filled[dx, dy] = tm.GetTile(new Vector3Int(cb.xMin + dx, cb.yMin + dy, 0)) != null;

                bool[,] used = new bool[cb.size.x, cb.size.y];
                int boxCount = 0;
                for (int dy = 0; dy < cb.size.y; dy++)
                {
                    for (int dx = 0; dx < cb.size.x; dx++)
                    {
                        if (!filled[dx, dy] || used[dx, dy]) continue;

                        // Expand greedily horizontally first, then vertically where full row matches
                        int w = 1;
                        while (dx + w < cb.size.x && filled[dx + w, dy] && !used[dx + w, dy]) w++;
                        int h = 1;
                        while (dy + h < cb.size.y)
                        {
                            bool rowOk = true;
                            for (int ix = dx; ix < dx + w; ix++)
                                if (!filled[ix, dy + h] || used[ix, dy + h]) { rowOk = false; break; }
                            if (!rowOk) break;
                            h++;
                        }
                        for (int iy = dy; iy < dy + h; iy++)
                            for (int ix = dx; ix < dx + w; ix++)
                                used[ix, iy] = true;

                        float x0 = cb.xMin + dx + padL;
                        float x1 = cb.xMin + dx + w - padR;
                        float y0 = cb.yMin + dy + padB;
                        float y1 = cb.yMin + dy + h - padT;

                        BoxCollider2D bc = tm.gameObject.AddComponent<BoxCollider2D>();
                        bc.isTrigger = false;
                        bc.size = new Vector2(x1 - x0, y1 - y0);
                        bc.offset = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
                        boxCount++;
                    }
                }
                // Extra full-width caps on T-junction cells (-22, 14) and (23, 14) so horizontal & vertical water meet with zero seam
                if (isWaterV && tm.GetTile(new Vector3Int(-22, 14, 0)) != null)
                {
                    BoxCollider2D tjW = tm.gameObject.AddComponent<BoxCollider2D>();
                    tjW.isTrigger = false;
                    tjW.size = new Vector2(1.0f, 0.78f);
                    tjW.offset = new Vector2(-21.5f, 14.51f);
                }
                if (isWaterV && tm.GetTile(new Vector3Int(23, 14, 0)) != null)
                {
                    BoxCollider2D tj = tm.gameObject.AddComponent<BoxCollider2D>();
                    tj.isTrigger = false;
                    tj.size = new Vector2(1.0f, 0.78f);
                    tj.offset = new Vector2(23.5f, 14.51f);
                }
                Debug.Log($"[BuildMap1AEditor] Exact BoxCollider2Ds for {nm}: {boxCount}");
            }
            Physics2D.SyncTransforms();
        }

        private static string ResolveDirtAutoTile(bool[,] mask, int x, int y)
        {
            bool n = IsMaskTrue(mask, x, y + 1);
            bool s = IsMaskTrue(mask, x, y - 1);
            bool w = IsMaskTrue(mask, x - 1, y);
            bool e = IsMaskTrue(mask, x + 1, y);

            // Duong hep 1 o
            if (!w && !e) return "dirt_road_r0c3";
            if (!n && !s) return "dirt_road_r1c3";

            // 4 goc ngoai
            if (!n && !w) return "dirt_road_r0c0";
            if (!n && !e) return "dirt_road_r0c2";
            if (!s && !w) return "dirt_road_r2c0";
            if (!s && !e) return "dirt_road_r2c2";

            // 4 canh thang
            if (!n) return "dirt_road_r0c1";
            if (!s) return "dirt_road_r2c1";
            if (!w) return "dirt_road_r1c0";
            if (!e) return "dirt_road_r1c2";

            // Nga tu hep 1 o (ca 4 goc cheo deu la co)
            bool nw = IsMaskTrue(mask, x - 1, y + 1);
            bool ne = IsMaskTrue(mask, x + 1, y + 1);
            bool sw = IsMaskTrue(mask, x - 1, y - 1);
            bool se = IsMaskTrue(mask, x + 1, y - 1);
            if (!nw && !ne && !sw && !se) return "dirt_road_r2c3";

            // Ruot dat thuan lien mach
            return "dirt_road_r1c1";
        }

        private static bool IsMaskTrue(bool[,] mask, int x, int y)
        {
            if (x < MinX || x > MaxX || y < MinY || y > MaxY) return true;
            return mask[x - MinX, y - MinY];
        }

        private static void PaintTallCliffSegment(Tilemap tm, int xStart, int xEnd, int baseY, bool capLeft, bool capRight)
        {
            for (int x = xStart; x <= xEnd; x++)
            {
                int col = 1;
                if (x == xStart && capLeft) col = 0;
                else if (x == xEnd && capRight) col = 2;

                SetTile(tm, x, baseY + 2, $"cliff_earth_tall_r0c{col}"); // Dinh co & mep dat
                SetTile(tm, x, baseY + 1, $"cliff_earth_tall_r1c{col}"); // Mat vach da dat nau
                SetTile(tm, x, baseY,     $"cliff_earth_tall_r2c{col}"); // Chan vach bo tron
            }
        }

        private static void PaintLowCliffSegment(Tilemap tm, int xStart, int xEnd, int y, bool capLeft, bool capRight)
        {
            for (int x = xStart; x <= xEnd; x++)
            {
                int col = 1;
                if (x == xStart && capLeft) col = 0;
                else if (x == xEnd && capRight) col = 2;

                SetTile(tm, x, y, $"cliff_earth_low_r0c{col}");
            }
        }

        private static Tilemap CreateTilemap(Transform gridParent, string name, string sortingLayer, int sortingOrder, bool withCompositeCollider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(gridParent, false);

            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.sortingLayerName = sortingLayer;
            tr.sortingOrder = sortingOrder;

            if (withCompositeCollider)
            {
                Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;
                rb.simulated = true;
            }

            return tm;
        }

        private static void SetTile(Tilemap tm, int x, int y, string spriteName)
        {
            Tile tile = GetOrCreateTileAsset(spriteName);
            if (tile == null) return;
            tm.SetTile(new Vector3Int(x, y, 0), tile);
        }

        private static Tile GetOrCreateTileAsset(string spriteName)
        {
            if (_tileCache.TryGetValue(spriteName, out Tile cached) && cached != null)
            {
                return cached;
            }

            string assetPath = $"{TilesFolder64}/Tile_{spriteName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);

            if (!_sprites.TryGetValue(spriteName, out Sprite sprite) || sprite == null)
            {
                _missingSprites.Add(spriteName);
                return null;
            }

            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = $"Tile_{spriteName}";
                tile.sprite = sprite;
                tile.color = Color.white;
                tile.colliderType = Tile.ColliderType.Grid;
                AssetDatabase.CreateAsset(tile, assetPath);
            }
            else if (tile.sprite != sprite)
            {
                tile.sprite = sprite;
                EditorUtility.SetDirty(tile);
            }

            _tileCache[spriteName] = tile;
            return tile;
        }

        #endregion

        #region 02_Buildings_And_Structures

        private static void BuildBuildingsPlazaAndStructures(Transform parent)
        {
            // =========================================================================
            // 1. THAC NUOC, 2 HO LA SEN, BEN GO, 2 CAY CAU, 2 CAU THANG & CONG BAC
            // =========================================================================
            Transform waterAndTransit = CreateGroup(parent, "WaterFeatures_Bridges_And_Stairs");

            // Thac Tay pha le (3x3, tam (-21.5, 15.5) -> bot chan thac hoa thang vao nga ba song pha le (-22, 14) KHONG con gach co chan!)
            PlaceSprite(waterAndTransit, "Waterfall_Cliff_West", "waterfall_cliff_west_crystal_3x3",
                new Vector3(-21.5f, 15.5f, 0f), "Props_Low", 4, true,
                new Vector2(2.60f, 2.25f), new Vector2(0f, -0.08f));

            // Thac Dong pha le (2x3, tam (23.5, 16.5) -> kenh dinh mo trong suot don suoi pha le (23,17) & chan thac hoa vao (23,14)!)
            PlaceSprite(waterAndTransit, "Waterfall_River_Cascade_East", "waterfall_river_cascade_crystal_2x3",
                new Vector3(23.5f, 16.5f, 0f), "Props_Low", 4, true,
                new Vector2(0.95f, 2.30f), new Vector2(0f, -0.05f));

            // Thac bac thap pha le Dong-Nam (X=23) & Tay-Nam (X=-22) tai Y = -12.0
            PlaceSprite(waterAndTransit, "Waterfall_Pond_Step_SE", "waterfall_pond_step_crystal_2x2",
                new Vector3(23.5f, -12.0f, 0f), "Props_Low", 4, true,
                new Vector2(1.00f, 0.72f), new Vector2(0f, 0.20f));
            PlaceSprite(waterAndTransit, "Waterfall_Pond_Step_SW", "waterfall_pond_step_crystal_2x2",
                new Vector3(-21.5f, -12.0f, 0f), "Props_Low", 4, true,
                new Vector2(1.00f, 0.72f), new Vector2(0f, 0.20f));

            // Ho La Sen Trong Suot Dong-Nam (5x4 tai (23.5, -15.0)): day cat/soi/da/rong + 3 ca boi + phan chieu + trang dem!
            BuildSeCrystalPond(waterAndTransit);

            // Ho Linh Lon Trong Suot (11x7 tai (-24.0, 5.5) -> khop 100% mep o tilemap Y=2..9!):
            BuildSpiritMirrorLake(waterAndTransit);

            // Ben go vuon ra mat nuoc o bo Dong Ho Linh: mo loi vao ben Phai (Dong), chan kin 3 canh (Bac / Nam / Mui Tay) de Aren KHONG di xuyen coc go hay buoc xuong mat ho!
            GameObject westPier = PlaceSprite(waterAndTransit, "Pier_SpiritLake_W", "wood_pier_dock_2x2",
                new Vector3(-19.95f, 3.85f, 0f), "Props_Low", 4, false);
            if (westPier != null)
            {
                // Thanh chan Bac (hang coc tren cua ben go: world Y = 5.18..5.42)
                BoxCollider2D pierTop = westPier.AddComponent<BoxCollider2D>();
                pierTop.isTrigger = false;
                pierTop.size = new Vector2(1.78f, 0.24f);
                pierTop.offset = new Vector2(0.00f, 1.45f);

                // Thanh chan Nam (thanh go & chan coc cam nuoc phia duoi: world Y = 4.08..4.40)
                BoxCollider2D pierBot = westPier.AddComponent<BoxCollider2D>();
                pierBot.isTrigger = false;
                pierBot.size = new Vector2(1.78f, 0.32f);
                pierBot.offset = new Vector2(-0.02f, 0.39f);

                // Thanh chan mui Tay (mep cuoi ben go tiep giap mat ho: world X = -20.92..-20.72)
                BoxCollider2D pierTipW = westPier.AddComponent<BoxCollider2D>();
                pierTipW.isTrigger = false;
                pierTipW.size = new Vector2(0.20f, 1.34f);
                pierTipW.offset = new Vector2(-0.87f, 0.90f);
            }

            // Cau da Tay bac qua Suoi Linh (X=-21.5, Y=0): 2 lan can da chong khop kin vao Tilemap_Water_V (0 ke ho goc!)
            GameObject westBridge = PlaceSprite(waterAndTransit, "Bridge_Stone_West", "bridge_stone_arch_2x2",
                new Vector3(-21.5f, 0.0f, 0f), "Props_Low", 5, false);
            if (westBridge != null)
            {
                BoxCollider2D railTop = westBridge.AddComponent<BoxCollider2D>();
                railTop.isTrigger = false;
                railTop.size = new Vector2(1.98f, 0.34f);
                railTop.offset = new Vector2(0f, 0.88f);

                BoxCollider2D railBot = westBridge.AddComponent<BoxCollider2D>();
                railBot.isTrigger = false;
                railBot.size = new Vector2(1.98f, 0.50f);
                railBot.offset = new Vector2(0f, -0.78f);
            }

            // Cau go Bac (2x2, mat cau di duoc + 2 lan can go chong khop kin vao Tilemap_Water_H)
            GameObject woodBridge = PlaceSprite(waterAndTransit, "Bridge_Wood_North", "bridge_wood_plank_2x2",
                new Vector3(0.0f, 14.5f, 0f), "Props_Low", 5, false);
            if (woodBridge != null)
            {
                BoxCollider2D railL = woodBridge.AddComponent<BoxCollider2D>();
                railL.isTrigger = false;
                railL.size = new Vector2(0.38f, 1.96f);
                railL.offset = new Vector2(-0.86f, 0f);

                BoxCollider2D railR = woodBridge.AddComponent<BoxCollider2D>();
                railR.isTrigger = false;
                railR.size = new Vector2(0.38f, 1.96f);
                railR.offset = new Vector2(0.86f, 0f);
            }

            // Cau da Dong (2x2, mat cau di duoc + 2 lan can da chong khop kin vao Tilemap_Water_V)
            GameObject stoneBridge = PlaceSprite(waterAndTransit, "Bridge_Stone_East", "bridge_stone_arch_2x2",
                new Vector3(23.5f, 0.0f, 0f), "Props_Low", 5, false);
            if (stoneBridge != null)
            {
                BoxCollider2D railTop = stoneBridge.AddComponent<BoxCollider2D>();
                railTop.isTrigger = false;
                railTop.size = new Vector2(1.98f, 0.34f);
                railTop.offset = new Vector2(0f, 0.88f);

                BoxCollider2D railBot = stoneBridge.AddComponent<BoxCollider2D>();
                railBot.isTrigger = false;
                railBot.size = new Vector2(1.98f, 0.50f);
                railBot.offset = new Vector2(0f, -0.78f);
            }

            // Cau thang da Bac & Cau thang go Nam
            PlaceSprite(waterAndTransit, "Stair_Stone_North", "stair_stone_north_2x2",
                new Vector3(0.0f, 17.0f, 0f), "Props_Low", 5, false);
            PlaceSprite(waterAndTransit, "Stair_Wood_South", "stair_wood_2x1",
                new Vector3(0.0f, -11.5f, 0f), "Props_Low", 5, false);

            // Cong vom da co tren cao nguyen Bac (chi chan sat 2 tru -> cua giua thong thoang!)
            PlaceSprite(waterAndTransit, "Gate_Arch_Ruined_North", "gate_arch_ruined_north",
                new Vector3(0.0f, 17.75f, 0f), "Y_Sorted", 0, false);
            CreateSolidBoundary(waterAndTransit, "Gate_Arch_Pillar_Left", new Vector3(-1.35f, 18.12f, 0f), new Vector2(0.82f, 0.65f));
            CreateSolidBoundary(waterAndTransit, "Gate_Arch_Pillar_Right", new Vector3(1.35f, 18.12f, 0f), new Vector2(0.82f, 0.65f));

            // 2 ghe go tren them Bac + den long dan len cau Bac
            PlaceSprite(waterAndTransit, "Bench_NorthTerrace_L", "bench_wood_plaza",
                new Vector3(-3.2f, 15.25f, 0f), "Y_Sorted", 0, true, new Vector2(1.42f, 0.34f), new Vector2(0f, 0.22f));
            PlaceSprite(waterAndTransit, "Bench_NorthTerrace_R", "bench_wood_plaza",
                new Vector3(3.2f, 15.25f, 0f), "Y_Sorted", 0, true, new Vector2(1.42f, 0.34f), new Vector2(0f, 0.22f));
            PlaceMedievalLantern(waterAndTransit, "RoyalRoad_Lamp_N1_L", new Vector3(-2.25f, 8.8f, 0f));
            PlaceMedievalLantern(waterAndTransit, "RoyalRoad_Lamp_N1_R", new Vector3(2.25f, 8.8f, 0f));
            PlaceMedievalLantern(waterAndTransit, "RoyalRoad_Lamp_N2_L", new Vector3(-2.25f, 12.6f, 0f));
            PlaceMedievalLantern(waterAndTransit, "RoyalRoad_Lamp_N2_R", new Vector3(2.25f, 12.6f, 0f));

            // =========================================================================
            // 2. QUANG TRUONG DAI PHUN NUOC, HOI QUAN MAO HIEM & QUAN TRO OAK & HEARTH
            // =========================================================================
            Transform plaza = CreateGroup(parent, "Central_Plaza_And_Promenade");

            // Dai phun nuoc da trung tam 4x4 (2x scale, 3 tang phun nuoc pha le + octagonal collider sat mep da!)
            GameObject grandFountain = PlaceSprite(plaza, "Fountain_Plaza_Center", "fountain_plaza_grand_4x4",
                new Vector3(0.0f, -1.65f, 0f), "Y_Sorted", 0, false);
            if (grandFountain != null)
            {
                PolygonCollider2D fPoly = grandFountain.AddComponent<PolygonCollider2D>();
                fPoly.isTrigger = false;
                fPoly.points = new Vector2[]
                {
                    new Vector2( 0.72f, 1.78f),
                    new Vector2( 1.67f, 1.32f),
                    new Vector2( 1.67f, 0.71f),
                    new Vector2( 0.72f, 0.25f),
                    new Vector2(-0.72f, 0.25f),
                    new Vector2(-1.67f, 0.71f),
                    new Vector2(-1.67f, 1.32f),
                    new Vector2(-0.72f, 1.78f),
                };
            }

            // Bang nhiem vu Hoi Quan noi bat goc Tay-Bac quang truong
            PlaceSprite(plaza, "Guild_Quest_Board", "guild_quest_board_2x2",
                new Vector3(-4.2f, 2.75f, 0f), "Y_Sorted", 0, true, new Vector2(1.38f, 0.42f), new Vector2(0f, 0.34f));

            // 4 bon hoa da & 4 ghe go quang truong doi xung
            PlaceSprite(plaza, "Plaza_Flowerbed_NW", "flowerbed_stone_2x1",
                new Vector3(-4.2f, 0.85f, 0f), "Y_Sorted", 0, true, new Vector2(1.70f, 0.38f), new Vector2(0f, 0.26f));
            PlaceSprite(plaza, "Plaza_Flowerbed_NE", "flowerbed_stone_2x1",
                new Vector3(4.2f, 0.85f, 0f), "Y_Sorted", 0, true, new Vector2(1.70f, 0.38f), new Vector2(0f, 0.26f));
            PlaceSprite(plaza, "Plaza_Flowerbed_SW", "flowerbed_stone_2x1",
                new Vector3(-4.2f, -3.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.70f, 0.38f), new Vector2(0f, 0.26f));
            PlaceSprite(plaza, "Plaza_Flowerbed_SE", "flowerbed_stone_2x1",
                new Vector3(4.2f, -3.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.70f, 0.38f), new Vector2(0f, 0.26f));

            PlaceSprite(plaza, "Bench_Plaza_NW", "bench_wood_plaza",
                new Vector3(-2.25f, 3.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.42f, 0.34f), new Vector2(0f, 0.22f));
            PlaceSprite(plaza, "Bench_Plaza_NE", "bench_wood_plaza",
                new Vector3(2.25f, 3.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.42f, 0.34f), new Vector2(0f, 0.22f));
            PlaceSprite(plaza, "Bench_Plaza_SW", "bench_wood_plaza",
                new Vector3(-3.65f, -2.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.42f, 0.34f), new Vector2(0f, 0.22f));
            PlaceSprite(plaza, "Bench_Plaza_SE", "bench_wood_plaza",
                new Vector3(3.65f, -2.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.42f, 0.34f), new Vector2(0f, 0.22f));

            // 4 den long goc quang truong & 2 co xanh chao cua Nam quang truong
            PlaceMedievalLantern(plaza, "LampBanner_Plaza_NW", new Vector3(-5.35f, 3.45f, 0f));
            PlaceMedievalLantern(plaza, "LampBanner_Plaza_NE", new Vector3(5.35f, 3.45f, 0f));
            PlaceMedievalLantern(plaza, "LampBanner_Plaza_SW", new Vector3(-5.35f, -4.45f, 0f));
            PlaceMedievalLantern(plaza, "LampBanner_Plaza_SE", new Vector3(5.35f, -4.45f, 0f));
            PlaceSprite(plaza, "BannerFlag_Plaza_SW", "banner_flag_green",
                new Vector3(-2.15f, -5.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.24f, 0.24f), new Vector2(0f, 0.24f));
            PlaceSprite(plaza, "BannerFlag_Plaza_SE", "banner_flag_green",
                new Vector3(2.15f, -5.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.24f, 0.24f), new Vector2(0f, 0.24f));

            // HOI QUAN MAO HIEM (Sanh Truong Lang Elen) & QUAN TRO (Oak & Hearth Tavern) om 2 ben dai lo Bac!
            PlaceSprite(plaza, "GuildHall_MocKhe_NW", "ext_elder_library",
                new Vector3(-7.25f, 5.95f, 0f), "Y_Sorted", 0, true, new Vector2(4.70f, 1.55f), new Vector2(0f, 0.86f));
            PlaceSprite(plaza, "Sign_GuildHall_Elder", "sign_elder",
                new Vector3(-4.65f, 5.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.36f, 0.24f), new Vector2(0f, 0.16f));
            PlaceSprite(plaza, "Guild_Barrels_L", "barrels_twin_wood",
                new Vector3(-10.55f, 6.20f, 0f), "Y_Sorted", 0, true, new Vector2(0.78f, 0.38f), new Vector2(0f, 0.28f));
            PlaceSprite(plaza, "Guild_Crates_L", "crates_stacked_2",
                new Vector3(-10.55f, 7.10f, 0f), "Y_Sorted", 0, true, new Vector2(0.84f, 0.42f), new Vector2(0f, 0.28f));

            PlaceSprite(plaza, "Tavern_OakAndHearth_NE", "ext_tavern_inn",
                new Vector3(7.25f, 5.95f, 0f), "Y_Sorted", 0, true, new Vector2(4.70f, 1.55f), new Vector2(0f, 0.86f));
            PlaceSprite(plaza, "Sign_Tavern_Inn", "sign_inn",
                new Vector3(5.80f, 5.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.36f, 0.24f), new Vector2(0f, 0.16f));
            PlaceSprite(plaza, "Tavern_Table_1", "tavern_table_set_2x1",
                new Vector3(9.65f, 5.10f, 0f), "Y_Sorted", 0, true, new Vector2(1.36f, 0.50f), new Vector2(0f, 0.34f));
            PlaceSprite(plaza, "Tavern_Table_2", "tavern_table_set_2x1",
                new Vector3(4.65f, 5.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.36f, 0.50f), new Vector2(0f, 0.34f));
            PlaceSprite(plaza, "Tavern_Barrels_R", "barrels_twin_wood",
                new Vector3(10.45f, 6.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.78f, 0.38f), new Vector2(0f, 0.28f));

            // =========================================================================
            // 3. KHU PHAP SU, TIEM THUOC & HO LINH PHIA TAY (X = -22..-10, Y = 1..12)
            // =========================================================================
            Transform westQuarter = CreateGroup(parent, "District_West_ArcaneAndApothecary");

            PlaceSprite(westQuarter, "Apothecary_Shop_W", "ext_apothecary_house",
                new Vector3(-13.80f, 2.40f, 0f), "Y_Sorted", 0, true, new Vector2(4.20f, 1.45f), new Vector2(0f, 0.82f));
            PlaceSprite(westQuarter, "Sign_Apothecary_Lyra", "sign_apothecary",
                new Vector3(-11.45f, 2.10f, 0f), "Y_Sorted", 0, true, new Vector2(0.36f, 0.24f), new Vector2(0f, 0.16f));
            PlaceSprite(westQuarter, "WizardTower_West", "ext_wizard_tower_w",
                new Vector3(-17.45f, 6.85f, 0f), "Y_Sorted", 0, true, new Vector2(2.10f, 1.35f), new Vector2(0f, 0.85f));
            PlaceSprite(westQuarter, "House_Tudor_Red_NW", "ext_house_tudor_nw",
                new Vector3(-13.00f, 8.40f, 0f), "Y_Sorted", 0, true, new Vector2(3.15f, 1.45f), new Vector2(0f, 0.82f));
            PlaceSprite(westQuarter, "Sign_House_Tudor_NW", "sign_house_locked",
                new Vector3(-11.40f, 8.05f, 0f), "Y_Sorted", 0, true, new Vector2(0.32f, 0.22f), new Vector2(0f, 0.14f));

            // Vuon thao moc & gian phoi ben trai Tiem Thuoc
            PlaceSprite(westQuarter, "HerbGarden_Crop_1", "crops_cabbage_row", new Vector3(-17.65f, 2.35f, 0f), "Props_Low", 3, false);
            PlaceSprite(westQuarter, "HerbGarden_Crop_2", "crops_cabbage_row", new Vector3(-17.65f, 3.30f, 0f), "Props_Low", 3, false);
            PlaceSprite(westQuarter, "Herb_DryingRack", "prop_herb_drying_rack",
                new Vector3(-17.25f, 1.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.18f, 0.36f), new Vector2(0f, 0.22f));
            PlaceSprite(westQuarter, "HerbGarden_Flowerbed", "flowerbed_stone_2x1",
                new Vector3(-10.85f, 2.15f, 0f), "Y_Sorted", 0, true, new Vector2(1.70f, 0.38f), new Vector2(0f, 0.26f));
            PlaceSprite(westQuarter, "West_Bench_Lake", "bench_wood_plaza",
                new Vector3(-19.05f, 1.80f, 0f), "Y_Sorted", 0, true, new Vector2(1.42f, 0.34f), new Vector2(0f, 0.22f));
            PlaceMedievalLantern(westQuarter, "West_Arcane_Lamp_1", new Vector3(-9.55f, 0.95f, 0f));
            PlaceMedievalLantern(westQuarter, "West_Arcane_Lamp_2", new Vector3(-15.55f, 6.20f, 0f));
            PlaceSprite(westQuarter, "West_Barrels_Tudor", "barrels_twin_wood",
                new Vector3(-10.50f, 8.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.78f, 0.38f), new Vector2(0f, 0.28f));

            // =========================================================================
            // 4. KHU CHO DONG, LO REN TRUNG CO & DUONG SANG MAP 1B (X = 10..27, Y = 1..12)
            // =========================================================================
            Transform eastMarket = CreateGroup(parent, "District_East_MarketAndForge");

            // 4 sap cho da dang (Blue=Ẩm Thực, Purple=Cổ Vật, Green=Dược Phẩm, Red=Thu Mua) tren san cho lat da X=10..18, Y=1..5
            GameObject stallBlue = PlaceSprite(eastMarket, "Stall_Armory_E", "stall_armory_2x2",
                new Vector3(11.4f, 3.75f, 0f), "Y_Sorted", 0, true, new Vector2(1.50f, 0.56f), new Vector2(0f, 0.40f));
            if (stallBlue != null) stallBlue.AddComponent<ThungLungVanMoc.Systems.Map1AMarketStallInteractable>().Configure(ThungLungVanMoc.Systems.MarketStallType.Food);

            GameObject stallPurple = PlaceSprite(eastMarket, "Stall_Apothecary_E", "stall_apothecary_2x2",
                new Vector3(16.6f, 3.75f, 0f), "Y_Sorted", 0, true, new Vector2(1.50f, 0.56f), new Vector2(0f, 0.40f));
            if (stallPurple != null) stallPurple.AddComponent<ThungLungVanMoc.Systems.Map1AMarketStallInteractable>().Configure(ThungLungVanMoc.Systems.MarketStallType.Relics);

            GameObject stallGreen = PlaceSprite(eastMarket, "Stall_Market_Green_E", "stall_canopy_green",
                new Vector3(11.4f, 1.35f, 0f), "Y_Sorted", 0, true, new Vector2(1.50f, 0.56f), new Vector2(0f, 0.40f));
            if (stallGreen != null) stallGreen.AddComponent<ThungLungVanMoc.Systems.Map1AMarketStallInteractable>().Configure(ThungLungVanMoc.Systems.MarketStallType.Potions);

            GameObject stallRed = PlaceSprite(eastMarket, "Stall_Market_Red_E", "stall_canopy_red",
                new Vector3(16.6f, 1.35f, 0f), "Y_Sorted", 0, true, new Vector2(1.50f, 0.56f), new Vector2(0f, 0.40f));
            if (stallRed != null) stallRed.AddComponent<ThungLungVanMoc.Systems.Map1AMarketStallInteractable>().Configure(ThungLungVanMoc.Systems.MarketStallType.Sell);

            // LO REN TRUNG CO (Blacksmith Hall + san luyen kim ben Dong voi lo nau kim loai + thung toi thep!)
            GameObject forgeGo = PlaceSprite(eastMarket, "Blacksmith_Forge_E", "ext_blacksmith_hall",
                new Vector3(13.85f, 8.20f, 0f), "Y_Sorted", 0, true, new Vector2(5.10f, 1.48f), new Vector2(0f, 0.84f));
            PlaceSprite(eastMarket, "Sign_Blacksmith_Forge", "sign_forge",
                new Vector3(11.15f, 7.80f, 0f), "Y_Sorted", 0, true, new Vector2(0.36f, 0.24f), new Vector2(0f, 0.16f));
            if (forgeGo != null)
            {
                GameObject forgeLightGo = new GameObject("Forge_PointLight2D");
                forgeLightGo.transform.SetParent(forgeGo.transform, false);
                forgeLightGo.transform.localPosition = new Vector3(1.984f, 0.78f, 0f);
                Light2D fl = forgeLightGo.AddComponent<Light2D>();
                fl.lightType = Light2D.LightType.Point;
                fl.color = new Color(1.0f, 0.56f, 0.18f, 1f);
                fl.intensity = 0.85f;
                fl.pointLightInnerRadius = 0.25f;
                fl.pointLightOuterRadius = 3.60f;
                fl.falloffIntensity = 0.66f;
            }
            PlaceSprite(eastMarket, "Forge_SmeltFurnace", "prop_smelt_furnace",
                new Vector3(18.15f, 8.25f, 0f), "Y_Sorted", 0, true, new Vector2(1.08f, 0.48f), new Vector2(0f, 0.30f));
            PlaceSprite(eastMarket, "Forge_QuenchBarrel", "prop_quench_barrel",
                new Vector3(17.30f, 7.10f, 0f), "Y_Sorted", 0, true, new Vector2(0.58f, 0.32f), new Vector2(0f, 0.22f));
            PlaceSprite(eastMarket, "Forge_WeaponRack", "weapon_rack_wood",
                new Vector3(19.65f, 7.95f, 0f), "Y_Sorted", 0, true, new Vector2(0.72f, 0.28f), new Vector2(0f, 0.26f));
            PlaceSprite(eastMarket, "Forge_Firewood", "firewood_pile_chopped",
                new Vector3(10.25f, 8.25f, 0f), "Y_Sorted", 0, true, new Vector2(0.78f, 0.34f), new Vector2(0f, 0.24f));
            PlaceSprite(eastMarket, "Forge_Cart", "cart_supply_empty",
                new Vector3(19.85f, 5.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.28f, 0.50f), new Vector2(0.08f, 0.34f));
            PlaceSprite(eastMarket, "Market_Crates_1", "crates_stacked_2",
                new Vector3(19.75f, 3.90f, 0f), "Y_Sorted", 0, true, new Vector2(0.84f, 0.42f), new Vector2(0f, 0.28f));
            PlaceSprite(eastMarket, "Market_Barrels_1", "barrels_twin_wood",
                new Vector3(19.75f, 2.95f, 0f), "Y_Sorted", 0, true, new Vector2(0.78f, 0.38f), new Vector2(0f, 0.28f));
            PlaceMedievalLantern(eastMarket, "Market_Lamp_W", new Vector3(9.45f, 1.05f, 0f));
            PlaceMedievalLantern(eastMarket, "Market_Lamp_E", new Vector3(19.55f, 1.05f, 0f));
            PlaceMedievalLantern(eastMarket, "Forge_Lamp_NE", new Vector3(18.25f, 7.35f, 0f));

            // Bien chi duong sang Map 1B & bia da bo Dong
            PlaceSprite(eastMarket, "Signpost_East_ToMap1B", "signpost_east",
                new Vector3(21.2f, 1.05f, 0f), "Y_Sorted", 0, true, new Vector2(0.24f, 0.22f), new Vector2(-0.02f, 0.22f));
            PlaceSprite(eastMarket, "Tombstone_Waymarker_EastBank", "tombstone_waymarker",
                new Vector3(25.4f, 1.05f, 0f), "Y_Sorted", 0, true, new Vector2(0.48f, 0.28f), new Vector2(0f, 0.24f));

            // =========================================================================
            // 5. KHU DAN CU TAY-NAM & COI XAY GIO (X = -22..-7, Y = -11..-4)
            // =========================================================================
            Transform sw = CreateGroup(parent, "District_SW_ResidentialAndWindmill");

            PlaceSprite(sw, "Windmill_SW", "ext_windmill_sw",
                new Vector3(-17.85f, -5.85f, 0f), "Y_Sorted", 0, true, new Vector2(2.10f, 1.35f), new Vector2(0f, 0.85f));
            PlaceSprite(sw, "Sign_Windmill_SW", "sign_barn_locked",
                new Vector3(-16.55f, -6.10f, 0f), "Y_Sorted", 0, true, new Vector2(0.32f, 0.22f), new Vector2(0f, 0.14f));
            PlaceSprite(sw, "House_Thatch_Woodshed_SW", "ext_house_thatch_sw",
                new Vector3(-11.15f, -5.65f, 0f), "Y_Sorted", 0, true, new Vector2(3.65f, 1.38f), new Vector2(0.12f, 0.78f));
            PlaceSprite(sw, "Sign_House_Thatch_SW", "sign_house_locked",
                new Vector3(-9.40f, -5.90f, 0f), "Y_Sorted", 0, true, new Vector2(0.32f, 0.22f), new Vector2(0f, 0.14f));
            PlaceSprite(sw, "House_Dormer_Red_SW", "ext_house_dormer_sw",
                new Vector3(-13.55f, -10.55f, 0f), "Y_Sorted", 0, true, new Vector2(3.35f, 1.38f), new Vector2(0f, 0.80f));
            PlaceSprite(sw, "Sign_House_Dormer_SW", "sign_house_locked",
                new Vector3(-12.05f, -10.75f, 0f), "Y_Sorted", 0, true, new Vector2(0.32f, 0.22f), new Vector2(0f, 0.14f));

            // Gieng da nho khu dan cu SW + xe hang + dong cui sat choi go + den long doc le Bac duong
            PlaceSprite(sw, "Well_SW_Courtyard", "well_plaza_stone",
                new Vector3(-8.4f, -5.20f, 0f), "Y_Sorted", 0, true, new Vector2(0.78f, 0.48f), new Vector2(0f, 0.34f));
            PlaceSprite(sw, "SW_Cart_Supply", "cart_supply_empty",
                new Vector3(-14.85f, -4.65f, 0f), "Y_Sorted", 0, true, new Vector2(1.28f, 0.50f), new Vector2(0.08f, 0.34f));
            PlaceSprite(sw, "SW_Firewood_1", "firewood_pile_chopped",
                new Vector3(-13.75f, -5.75f, 0f), "Y_Sorted", 0, true, new Vector2(0.78f, 0.34f), new Vector2(0f, 0.24f));
            PlaceMedievalLantern(sw, "SW_LampPost", new Vector3(-7.4f, -6.10f, 0f));
            PlaceMedievalLantern(sw, "SW_Windmill_Lamp", new Vector3(-15.75f, -6.10f, 0f));

            // Ruong rau khu SW (can deu thang hang va nam tron trong hang rao khong chong de!)
            for (int c = -20; c <= -17; c++)
            {
                PlaceSprite(sw, $"SW_MillCarrot_{c}_0", "crops_carrot_row", new Vector3(c + 0.5f, -9.95f, 0f), "Props_Low", 3, false);
                PlaceSprite(sw, $"SW_MillCarrot_{c}_1", "crops_carrot_row", new Vector3(c + 0.5f, -9.00f, 0f), "Props_Low", 3, false);
            }
            for (int c = -10; c <= -7; c++)
            {
                PlaceSprite(sw, $"SW_Cabbage_{c}_0", "crops_cabbage_row", new Vector3(c + 0.5f, -9.95f, 0f), "Props_Low", 3, false);
                PlaceSprite(sw, $"SW_Cabbage_{c}_1", "crops_cabbage_row", new Vector3(c + 0.5f, -9.00f, 0f), "Props_Low", 3, false);
            }
            PlaceFenceCorner(sw, "Fence_SW_BL", "fence_corner_BL", new Vector3(-10.55f, -11.15f, 0f));
            PlaceFenceVRun(sw, "Fence_SW_L", -10.55f, new float[] { -10.15f, -9.15f });
            PlaceFenceHRun(sw, "Fence_SW_Bot", -9.55f, -6.55f, -11.15f, capLeft: false, capRight: false);
            PlaceFenceCorner(sw, "Fence_SW_BR", "fence_corner_BR", new Vector3(-5.55f, -11.15f, 0f));
            PlaceFenceVRun(sw, "Fence_SW_R", -5.55f, new float[] { -10.15f, -9.15f });

            // =========================================================================
            // 6. KHU NONG TRAI BAC THANG DONG-NAM & NHA KHO (X = 8..21, Y = -11..-4)
            // =========================================================================
            Transform se = CreateGroup(parent, "District_SE_TerracedFarmAndBarn");

            PlaceSprite(se, "House_Cottage_Thatch_SE", "ext_house_cottage_se",
                new Vector3(10.20f, -5.65f, 0f), "Y_Sorted", 0, true, new Vector2(3.10f, 1.36f), new Vector2(0f, 0.78f));
            PlaceSprite(se, "Sign_House_Cottage_SE", "sign_house_locked",
                new Vector3(11.55f, -5.90f, 0f), "Y_Sorted", 0, true, new Vector2(0.32f, 0.22f), new Vector2(0f, 0.14f));
            PlaceSprite(se, "Barn_Gambrel_Red_SE", "ext_barn_red_se",
                new Vector3(16.25f, -5.65f, 0f), "Y_Sorted", 0, true, new Vector2(4.15f, 1.48f), new Vector2(0f, 0.84f));
            PlaceSprite(se, "Sign_Barn_Red_SE", "sign_barn_locked",
                new Vector3(13.95f, -6.00f, 0f), "Y_Sorted", 0, true, new Vector2(0.32f, 0.22f), new Vector2(0f, 0.14f));

            // Ruong rau bac thang lon X = 9..18, Y = -9.95..-9.00 (om gon trong khung rao doi xung, khong cat luong rau!)
            for (int c = 9; c <= 13; c++)
            {
                PlaceSprite(se, $"SE_Farm_Carrots_{c}_0", "crops_carrot_row", new Vector3(c + 0.5f, -9.95f, 0f), "Props_Low", 3, false);
                PlaceSprite(se, $"SE_Farm_Carrots_{c}_1", "crops_carrot_row", new Vector3(c + 0.5f, -9.00f, 0f), "Props_Low", 3, false);
            }
            for (int c = 14; c <= 18; c++)
            {
                PlaceSprite(se, $"SE_Farm_Cabbages_{c}_0", "crops_cabbage_row", new Vector3(c + 0.5f, -9.95f, 0f), "Props_Low", 3, false);
                PlaceSprite(se, $"SE_Farm_Cabbages_{c}_1", "crops_cabbage_row", new Vector3(c + 0.5f, -9.00f, 0f), "Props_Low", 3, false);
            }

            PlaceFenceCorner(se, "Fence_SE_BL", "fence_corner_BL", new Vector3(8.45f, -11.15f, 0f));
            PlaceFenceHRun(se, "Fence_SE_Bot", 9.45f, 18.45f, -11.15f, capLeft: false, capRight: false);
            PlaceFenceCorner(se, "Fence_SE_BR", "fence_corner_BR", new Vector3(19.45f, -11.15f, 0f));
            PlaceFenceVRun(se, "Fence_SE_Left", 8.45f, new float[] { -10.15f, -9.15f });
            PlaceFenceVRun(se, "Fence_SE_Right", 19.45f, new float[] { -10.15f, -9.15f });

            PlaceSprite(se, "SE_Barrels_1", "barrels_twin_wood",
                new Vector3(12.60f, -5.60f, 0f), "Y_Sorted", 0, true, new Vector2(0.78f, 0.38f), new Vector2(0f, 0.28f));
            PlaceSprite(se, "SE_Crates_1", "crates_stacked_2",
                new Vector3(13.15f, -5.05f, 0f), "Y_Sorted", 0, true, new Vector2(0.84f, 0.42f), new Vector2(0f, 0.28f));
            PlaceSprite(se, "SE_Barrels_2", "barrels_twin_wood",
                new Vector3(13.45f, -5.75f, 0f), "Y_Sorted", 0, true, new Vector2(0.78f, 0.38f), new Vector2(0f, 0.28f));
            PlaceMedievalLantern(se, "SE_LampPost", new Vector3(7.4f, -6.10f, 0f));

            // =========================================================================
            // 7. CONG LANG TRUNG CO PHIA NAM & 2 THAP CANH (Y = -22.8)
            // =========================================================================
            Transform southGate = CreateGroup(parent, "District_South_MedievalGate");

            // Cong lang go-da mo rong 2 o duong (chi chan 2 tru ben -> Aren di qua thoai mai!)
            PlaceSprite(southGate, "VillageGate_South_Arch", "village_gate_wood_3x3",
                new Vector3(0.0f, -22.85f, 0f), "Y_Sorted", 0, false);
            CreateSolidBoundary(southGate, "SouthGate_Pillar_Left", new Vector3(-1.26f, -22.35f, 0f), new Vector2(0.62f, 0.65f));
            CreateSolidBoundary(southGate, "SouthGate_Pillar_Right", new Vector3(1.26f, -22.35f, 0f), new Vector2(0.62f, 0.65f));

            // 2 Thap canh go hai ben cong lang
            PlaceSprite(southGate, "Watchtower_South_L", "watchtower_wood_2x3",
                new Vector3(-4.4f, -22.85f, 0f), "Y_Sorted", 0, true, new Vector2(1.36f, 0.68f), new Vector2(0f, 0.45f));
            PlaceSprite(southGate, "Watchtower_South_R", "watchtower_wood_2x3",
                new Vector3(4.4f, -22.85f, 0f), "Y_Sorted", 0, true, new Vector2(1.36f, 0.68f), new Vector2(0f, 0.45f));

            // Hang rao palisade noi lien mach 2 thap canh & cong lang + den long chao cong Nam
            PlaceFenceHRun(southGate, "SouthGate_Wall_LL", -11.5f, -6.5f, -22.4f, capLeft: true, capRight: true);
            PlaceFenceHRun(southGate, "SouthGate_Wall_ML", -3.05f, -2.05f, -22.4f, capLeft: false, capRight: false);
            PlaceFenceHRun(southGate, "SouthGate_Wall_MR",  2.05f,  3.05f, -22.4f, capLeft: false, capRight: false);
            PlaceFenceHRun(southGate, "SouthGate_Wall_RR",  6.5f,  11.5f, -22.4f, capLeft: true, capRight: true);
            PlaceMedievalLantern(southGate, "SouthGate_Lamp_L", new Vector3(-2.55f, -21.05f, 0f));
            PlaceMedievalLantern(southGate, "SouthGate_Lamp_R", new Vector3(2.55f, -21.05f, 0f));
        }

        private static void PlaceMedievalLantern(Transform parent, string name, Vector3 pos)
        {
            GameObject post = PlaceSprite(parent, name, "lamp_banner_green_post",
                pos, "Y_Sorted", 0, true, new Vector2(0.42f, 0.28f), new Vector2(-0.02f, 0.24f));
            if (post == null) return;

            GameObject lightGo = new GameObject("Lantern_PointLight2D");
            lightGo.transform.SetParent(post.transform, false);
            lightGo.transform.localPosition = new Vector3(0.24f, 1.33f, 0f);

            Light2D light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1.0f, 0.80f, 0.44f, 1f);
            light.intensity = 0.34f;
            light.pointLightInnerRadius = 0.25f;
            light.pointLightOuterRadius = 2.95f;
            light.falloffIntensity = 0.70f;
        }

        private static void PlaceFenceCorner(Transform parent, string name, string spriteName, Vector3 pos)
        {
            GameObject go = PlaceSprite(parent, name, spriteName, pos, "Y_Sorted", 0, false);
            if (go == null) return;

            bool isLeft = spriteName.EndsWith("TL") || spriteName.EndsWith("BL");
            bool isBot = spriteName.EndsWith("BL") || spriteName.EndsWith("BR");

            BoxCollider2D hBar = go.AddComponent<BoxCollider2D>();
            hBar.isTrigger = false;
            hBar.size = new Vector2(0.58f, 0.22f);
            hBar.offset = new Vector2(isLeft ? 0.21f : -0.21f, 0.20f);

            BoxCollider2D vBar = go.AddComponent<BoxCollider2D>();
            vBar.isTrigger = false;
            vBar.size = new Vector2(0.20f, isBot ? 0.80f : 0.22f);
            vBar.offset = new Vector2(0.01f, isBot ? 0.60f : 0.11f);
        }

        private static void PlaceFenceHRun(Transform parent, string prefix, float xStart, float xEnd, float y, bool capLeft, bool capRight)
        {
            if (capLeft)
            {
                PlaceSprite(parent, $"{prefix}_CapL", "fence_post_end",
                    new Vector3(xStart - 0.5f, y, 0f), "Y_Sorted", 0, true,
                    new Vector2(0.20f, 0.22f), new Vector2(0.01f, 0.20f));
            }

            int idx = 0;
            for (float x = xStart; x <= xEnd + 0.01f; x += 1.0f)
            {
                PlaceSprite(parent, $"{prefix}_{idx++}", "fence_H",
                    new Vector3(x, y, 0f), "Y_Sorted", 0, true,
                    new Vector2(1.00f, 0.22f), new Vector2(0f, 0.20f));
            }

            if (capRight)
            {
                PlaceSprite(parent, $"{prefix}_CapR", "fence_post_end",
                    new Vector3(xEnd + 0.5f, y, 0f), "Y_Sorted", 0, true,
                    new Vector2(0.20f, 0.22f), new Vector2(0.01f, 0.20f));
            }
        }

        private static void PlaceFenceVRun(Transform parent, string prefix, float x, float[] ys)
        {
            for (int i = 0; i < ys.Length; i++)
            {
                PlaceSprite(parent, $"{prefix}_{i}", "fence_V",
                    new Vector3(x, ys[i], 0f), "Y_Sorted", 0, true,
                    new Vector2(0.20f, 1.00f), new Vector2(0.01f, 0.50f));
            }
        }

        #endregion

        #region 03_Nature_And_Forest

        private static void BuildNatureAndForest(Transform parent)
        {
            string[] canopyTrees =
            {
                "tree_pine_wide_3x3",
                "tree_oak_wide_3x3",
                "tree_pine_narrow_2x3",
                "tree_forest_tall_2x3",
                "tree_medium_round_2x2",
                "tree_pine_narrow_2x3",
                "tree_oak_compact_2x2",
                "tree_birch_slim_2x2"
            };

            // =========================================================================
            // 1. RUNG TAY (X = -33..-23, Y = -24..12) - RUNG DA TANG MO THOANG KHAM PHA
            // =========================================================================
            Transform westForest = CreateGroup(parent, "West_Deep_Forest");

            for (float y = -23.5f; y <= 11.5f; y += 2.65f)
            {
                for (float x = -32.8f; x <= -25.2f; x += 2.55f)
                {
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 13 + y * 29));
                    float jx = ((idx % 5) - 2) * 0.22f;
                    float jy = (((idx / 5) % 5) - 2) * 0.20f;
                    float wx = x + jx;
                    float wy = y + jy;
                    // Chua khoang thoang quanh Ho Linh Lon (-24.0, 5.5, 11x7) & duong ra cau Tay
                    float ldx = (wx + 24.0f) / 6.8f;
                    float ldy = (wy - 5.5f) / 4.7f;
                    if (ldx * ldx + ldy * ldy < 1.0f) continue;
                    if (wx > -27.2f && wy >= -1.8f && wy <= 1.2f) continue;
                    string treeSp = canopyTrees[idx % canopyTrees.Length];
                    PlaceTree(westForest, $"WestTree_Deep_{idx}", treeSp, new Vector3(wx, wy, 0f));
                }
            }

            // Lop cay ven bo Ho Linh Lon (sat mep bo Bac & Tay de do bong phan chieu ro dep xuong mat nuoc!)
            (float x, float y, string sp)[] westEdgeTrees =
            {
                // Cay om sat bo Bac & Tay Ho Linh Lon -> tan la phan chieu lung linh ngay tren mat ho!
                (-28.0f,   7.75f, "tree_pine_wide_3x3"),
                (-25.8f,   8.05f, "tree_oak_wide_3x3"),
                (-23.2f,   8.15f, "tree_pine_narrow_2x3"),
                (-19.5f,   8.10f, "tree_birch_slim_2x2"),
                (-29.7f,   5.90f, "tree_forest_tall_2x3"),
                (-29.4f,   2.50f, "tree_medium_round_2x2"),
                (-24.6f,   1.65f, "tree_pine_sapling_1x2"),
                // Cac cay chuyen tiep Bac & Nam khu Tay
                (-24.4f,  11.6f, "tree_pine_wide_3x3"),
                (-19.8f,  11.4f, "tree_oak_compact_2x2"),
                (-24.2f,  -2.2f, "tree_oak_wide_3x3"),
                (-24.0f,  -5.2f, "tree_pine_narrow_2x3"),
                (-24.2f,  -8.4f, "tree_medium_round_2x2"),
                (-24.4f, -11.2f, "tree_pine_wide_3x3"),
                (-19.6f, -15.4f, "tree_oak_compact_2x2"),
                (-17.4f, -15.2f, "tree_pine_narrow_2x3"),
                (-14.6f, -15.6f, "tree_birch_slim_2x2"),
                (-11.8f, -16.8f, "tree_pine_wide_3x3"),
                (-19.2f, -18.8f, "tree_forest_tall_2x3"),
                (-15.5f, -19.5f, "tree_oak_wide_3x3"),
                (-12.2f, -20.2f, "tree_pine_narrow_2x3"),
                (-24.4f, -21.8f, "tree_pine_wide_3x3"),
                (-18.2f, -23.0f, "tree_oak_compact_2x2"),
                (-14.0f, -23.8f, "tree_forest_tall_2x3"),
                (-10.2f, -24.0f, "tree_pine_sapling_1x2"),
                (-16.2f,  11.0f, "tree_birch_slim_2x2"),
                ( -9.8f,  11.2f, "tree_pine_narrow_2x3"),
                ( -6.2f,  11.5f, "tree_oak_compact_2x2"),
                (-10.95f,  8.65f, "tree_pine_sapling_1x2"),
                (-16.5f,  -2.2f, "tree_sapling_small"),
                ( -7.8f,  -2.4f, "tree_pine_sapling_1x2"),
            };
            for (int i = 0; i < westEdgeTrees.Length; i++)
                PlaceTree(westForest, $"WestEdgeTree_{i}", westEdgeTrees[i].sp, new Vector3(westEdgeTrees[i].x, westEdgeTrees[i].y, 0f));

            // Chi tiet rung Tay & bo Ho Linh Lon (soi bong nhe xuong mat nuoc!)
            PlaceSprite(westForest, "West_Log_1", "fallen_log_green", new Vector3(-24.5f, -3.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.74f, 0.30f), new Vector2(-0.02f, 0.22f));
            PlaceSprite(westForest, "West_Log_2", "fallen_log_green", new Vector3(-16.2f, -17.4f, 0f), "Y_Sorted", 0, true, new Vector2(0.74f, 0.30f), new Vector2(-0.02f, 0.22f));
            PlaceSprite(westForest, "West_Stump_1", "stump_oak", new Vector3(-20.4f, -10.8f, 0f), "Y_Sorted", 0, true, new Vector2(0.60f, 0.32f), new Vector2(0f, 0.22f));
            PlaceSprite(westForest, "West_Bush_1", "bush_double_lush", new Vector3(-24.5f, 7.85f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "West_Bush_2", "bush_round_lush", new Vector3(-27.2f, 2.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "West_Bush_3", "bush_flower_herb", new Vector3(-19.2f, 6.45f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "West_Bush_4", "bush_double_lush", new Vector3(-12.6f, -15.2f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "West_Rock_1", "rock_moss_cluster", new Vector3(-29.4f, 5.20f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "West_Rock_2", "rock_grey_twin", new Vector3(-19.55f, 1.15f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "PondStepSW_BankBush_L", "bush_round_lush", new Vector3(-22.65f, -12.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "PondStepSW_BankRock_R", "rock_moss_cluster", new Vector3(-20.40f, -12.20f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "Wisp_Forest_West_1", "wisp_forest_spirit", new Vector3(-26.4f, 6.5f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "Wisp_Forest_West_2", "wisp_forest_spirit", new Vector3(-22.1f, 3.5f, 0f), "Y_Sorted", 0, false);

            // =========================================================================
            // 2. RUNG CAO NGUYEN BAC (Y = 18..24) - RUNG THONG OM CONG DA CO & 2 THAC!
            // =========================================================================
            Transform northForest = CreateGroup(parent, "North_Plateau_Forest");

            PlaceTree(northForest, "NorthGate_Pine_L1", "tree_pine_narrow_2x3", new Vector3(-3.35f, 18.65f, 0f), 1.06f);
            PlaceTree(northForest, "NorthGate_Pine_L2", "tree_pine_wide_3x3",   new Vector3(-5.30f, 19.45f, 0f), 1.24f);
            PlaceTree(northForest, "NorthGate_Pine_R1", "tree_pine_narrow_2x3", new Vector3(3.35f, 18.65f, 0f), 0.92f);
            PlaceTree(northForest, "NorthGate_Pine_R2", "tree_pine_wide_3x3",   new Vector3(5.30f, 19.45f, 0f), 1.16f);

            for (float y = 18.6f; y <= 23.6f; y += 2.35f)
            {
                for (float x = -32.2f; x <= -6.8f; x += 2.65f)
                {
                    if (Mathf.Abs(x + 22f) < 1.8f) continue;
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 17 + y * 31));
                    float jx = ((idx % 3) - 1) * 0.28f;
                    PlaceTree(northForest, $"NorthNW_Tree_{idx}", canopyTrees[idx % canopyTrees.Length], new Vector3(x + jx, y, 0f));
                }
                for (float x = 7.0f; x <= 21.0f; x += 2.55f)
                {
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 19 + y * 23));
                    PlaceTree(northForest, $"NorthNE_Tree_{idx}", canopyTrees[idx % canopyTrees.Length], new Vector3(x, y, 0f));
                }
                for (float x = 25.6f; x <= 32.0f; x += 2.35f)
                {
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 23 + y * 17));
                    string sp = (idx % 2 == 0) ? "tree_pine_narrow_2x3" : "tree_pine_wide_3x3";
                    PlaceTree(northForest, $"NorthFarE_Tree_{idx}", sp, new Vector3(x, y, 0f));
                }
            }

            // Cum da & bui bo dinh 2 thac + cay thong non quanh cong Bac
            PlaceSprite(northForest, "WestWaterfall_CapRock_Top", "rock_moss_cluster", new Vector3(-21.5f, 17.75f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "WestWaterfall_CapRock_L", "rock_moss_cluster", new Vector3(-22.45f, 17.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "WestWaterfall_CapRock_R", "rock_grey_twin", new Vector3(-20.55f, 17.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "EastWaterfall_CapRock_L", "rock_grey_twin", new Vector3(22.3f, 17.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "EastWaterfall_CapRock_R", "rock_moss_cluster", new Vector3(24.7f, 17.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "CliffTop_Bush_West", "bush_double_lush", new Vector3(-8.4f, 17.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "CliffTop_Bush_East", "bush_double_lush", new Vector3(8.4f, 17.35f, 0f), "Y_Sorted", 0, false);
            GameObject northSapL = PlaceSprite(northForest, "North_Sapling_L", "tree_pine_sapling_1x2", new Vector3(-2.65f, 20.1f, 0f), "Y_Sorted", 0, false);
            GameObject northSapR = PlaceSprite(northForest, "North_Sapling_R", "tree_pine_sapling_1x2", new Vector3(2.65f, 20.1f, 0f), "Y_Sorted", 0, false);
            ApplyRandomTreeScale(northSapL, "North_Sapling_L", "tree_pine_sapling_1x2", 0.78f, 1.18f);
            ApplyRandomTreeScale(northSapR, "North_Sapling_R", "tree_pine_sapling_1x2", 0.78f, 1.18f);

            // =========================================================================
            // 3. RUNG BO DONG (X = 25..33) & QUANH HO LA SEN DONG-NAM
            // =========================================================================
            Transform eastForest = CreateGroup(parent, "East_Orchard_And_LakeShore");

            // Cay diem phia Bac khu cho & lo ren (doc bo song Bac Y=10..12)
            (float x, float y, string sp)[] eastTrees =
            {
                ( 6.8f,  11.5f, "tree_oak_compact_2x2"),
                (10.2f,  11.2f, "tree_pine_narrow_2x3"),
                (17.8f,  11.4f, "tree_birch_slim_2x2"),
                (20.6f,  10.8f, "tree_pine_wide_3x3"),
                (20.8f,   4.6f, "tree_pine_sapling_1x2"),
                (20.8f,  -4.2f, "tree_birch_slim_2x2"),
                (21.2f,  -8.4f, "tree_pine_narrow_2x3"),
                // Bo Dong phia tren duong sang Map 1B (X = 26..32, Y = 3..12)
                (26.4f,  11.4f, "tree_pine_wide_3x3"),
                (29.2f,  11.6f, "tree_oak_wide_3x3"),
                (31.8f,  10.8f, "tree_forest_tall_2x3"),
                (27.0f,   8.2f, "tree_birch_slim_2x2"),
                (30.4f,   8.0f, "tree_pine_narrow_2x3"),
                (26.2f,   4.8f, "tree_pine_sapling_1x2"),
                (29.0f,   4.4f, "tree_oak_compact_2x2"),
                (31.6f,   3.8f, "tree_pine_wide_3x3"),
                // Bo Dong phia duoi duong sang Map 1B (X = 26..32, Y = -24..-3)
                (26.4f,  -3.6f, "tree_pine_sapling_1x2"),
                (29.2f,  -3.4f, "tree_oak_compact_2x2"),
                (31.6f,  -4.0f, "tree_forest_tall_2x3"),
                (26.8f,  -7.2f, "tree_pine_wide_3x3"),
                (30.2f,  -7.6f, "tree_birch_slim_2x2"),
                (27.4f, -11.0f, "tree_pine_narrow_2x3"),
                (31.2f, -11.4f, "tree_oak_wide_3x3"),
                (27.2f, -15.2f, "tree_birch_slim_2x2"),
                (30.6f, -15.6f, "tree_pine_wide_3x3"),
                (26.6f, -19.2f, "tree_oak_wide_3x3"),
                (30.4f, -19.8f, "tree_forest_tall_2x3"),
                (25.8f, -23.0f, "tree_pine_narrow_2x3"),
                (29.6f, -23.4f, "tree_pine_wide_3x3"),
                // Ven ho Dong-Nam & khu Nam-Dong
                (19.6f, -15.0f, "tree_pine_narrow_2x3"),
                (16.2f, -15.4f, "tree_oak_compact_2x2"),
                (12.6f, -16.2f, "tree_pine_sapling_1x2"),
                (19.2f, -19.4f, "tree_forest_tall_2x3"),
                (15.2f, -20.2f, "tree_oak_wide_3x3"),
                (12.4f, -20.8f, "tree_birch_slim_2x2"),
                (18.0f, -23.4f, "tree_pine_wide_3x3"),
                (14.2f, -23.8f, "tree_oak_compact_2x2"),
                (10.6f, -24.0f, "tree_pine_sapling_1x2"),
                ( 8.2f,  -2.2f, "tree_sapling_tiny"),
            };
            for (int i = 0; i < eastTrees.Length; i++)
                PlaceTree(eastForest, $"EastTree_{i}", eastTrees[i].sp, new Vector3(eastTrees[i].x, eastTrees[i].y, 0f));

            // Bui & da bo mem quanh thac bac & Ho La Sen Trong Suot Dong-Nam (23.5, -15.0, 5x4)
            PlaceSprite(eastForest, "PondStep_BankBush_L", "bush_round_lush", new Vector3(22.15f, -12.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(eastForest, "PondStep_BankRock_R", "rock_moss_cluster", new Vector3(24.75f, -12.30f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(eastForest, "LakeShore_Bush_1", "bush_flower_herb", new Vector3(21.15f, -13.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(eastForest, "LakeShore_Bush_2", "bush_round_lush", new Vector3(26.10f, -15.10f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(eastForest, "LakeShore_Rock_1", "rock_moss_cluster", new Vector3(21.20f, -16.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(eastForest, "Wisp_Lake_SE", "wisp_forest_spirit", new Vector3(22.25f, -14.80f, 0f), "Y_Sorted", 0, false);
        }

        private static void PlaceTree(Transform parent, string name, string spriteName, Vector3 pos, float? explicitScale = null)
        {
            Vector2 colSize;
            Vector2 colOffset;
            float minScale = 0.78f;
            float maxScale = 1.24f;
            switch (spriteName)
            {
                case "tree_oak_wide_3x3":    colSize = new Vector2(0.74f, 0.42f); colOffset = new Vector2(0f, 0.34f); minScale = 0.78f; maxScale = 1.26f; break;
                case "tree_pine_wide_3x3":   colSize = new Vector2(0.62f, 0.38f); colOffset = new Vector2(0f, 0.34f); minScale = 0.76f; maxScale = 1.28f; break;
                case "tree_forest_tall_2x3": colSize = new Vector2(0.56f, 0.38f); colOffset = new Vector2(0f, 0.34f); minScale = 0.76f; maxScale = 1.26f; break;
                case "tree_pine_narrow_2x3": colSize = new Vector2(0.46f, 0.36f); colOffset = new Vector2(0f, 0.32f); minScale = 0.74f; maxScale = 1.26f; break;
                case "tree_medium_round_2x2":colSize = new Vector2(0.52f, 0.36f); colOffset = new Vector2(0f, 0.28f); minScale = 0.78f; maxScale = 1.22f; break;
                case "tree_oak_compact_2x2": colSize = new Vector2(0.48f, 0.36f); colOffset = new Vector2(0f, 0.28f); minScale = 0.78f; maxScale = 1.22f; break;
                case "tree_birch_slim_2x2":  colSize = new Vector2(0.34f, 0.32f); colOffset = new Vector2(0f, 0.26f); minScale = 0.80f; maxScale = 1.20f; break;
                case "tree_pine_sapling_1x2":colSize = new Vector2(0.30f, 0.28f); colOffset = new Vector2(0f, 0.24f); minScale = 0.74f; maxScale = 1.22f; break;
                case "tree_sapling_small":   colSize = new Vector2(0.30f, 0.26f); colOffset = new Vector2(0f, 0.22f); minScale = 0.80f; maxScale = 1.25f; break;
                case "tree_sapling_tiny":    colSize = new Vector2(0.24f, 0.22f); colOffset = new Vector2(0f, 0.20f); minScale = 0.80f; maxScale = 1.25f; break;
                default:                     colSize = new Vector2(0.48f, 0.34f); colOffset = new Vector2(0f, 0.28f); break;
            }

            GameObject go = PlaceSprite(parent, name, spriteName, pos, "Y_Sorted", 0, true, colSize, colOffset);
            if (go == null) return;
            if (explicitScale.HasValue)
            {
                float s = explicitScale.Value;
                go.transform.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                ApplyRandomTreeScale(go, name, spriteName, minScale, maxScale);
            }
        }

        private static void ApplyRandomTreeScale(GameObject go, string name, string spriteName, float minScale, float maxScale)
        {
            if (go == null) return;
            // Deterministic FNV-1a hash per tree so rebuilds stay identical while giving varied large/small silhouettes.
            unchecked
            {
                uint h = 2166136261u;
                string key = name + "|" + spriteName;
                for (int i = 0; i < key.Length; i++)
                    h = (h ^ key[i]) * 16777619u;
                float t = (h & 0xFFFFu) / 65535f;
                // Keep uniform scale (sx == sy > 0) to preserve square pixels, top-left shading, and parallel cast shadows.
                float s = Mathf.Round(Mathf.Lerp(minScale, maxScale, t) * 100f) / 100f;
                go.transform.localScale = new Vector3(s, s, 1f);
            }
        }

        #endregion

        #region 04_CombatYard_Props

        private static void BuildCombatYardProps(Transform parent)
        {
            // =========================================================================
            // BAI TAP VO & DOANH TRAI PHIA NAM (Y = -20..-13)
            // Giu giua bai (X = -5..5, Y = -19..-14) TRONG THOANG 100% cho combat
            // =========================================================================
            Transform campLeft = CreateGroup(parent, "Camp_Training_Left");
            PlaceSprite(campLeft, "TrainingDummy_South", "training_dummy_straw",
                new Vector3(-6.0f, -14.8f, 0f), "Y_Sorted", 0, true, new Vector2(0.28f, 0.24f), new Vector2(0f, 0.24f));
            PlaceSprite(campLeft, "TrainingDummy_South_2", "training_dummy_straw",
                new Vector3(-7.1f, -15.1f, 0f), "Y_Sorted", 0, true, new Vector2(0.28f, 0.24f), new Vector2(0f, 0.24f));
            GameObject campfire = PlaceSprite(campLeft, "Campfire_South", "campfire_ring_stone",
                new Vector3(-6.8f, -17.4f, 0f), "Y_Sorted", 0, true, new Vector2(0.72f, 0.40f), new Vector2(0f, 0.28f));
            if (campfire != null)
            {
                GameObject fireLightGo = new GameObject("Campfire_PointLight2D");
                fireLightGo.transform.SetParent(campfire.transform, false);
                fireLightGo.transform.localPosition = new Vector3(0f, 0.36f, 0f);
                Light2D fireLight = fireLightGo.AddComponent<Light2D>();
                fireLight.lightType = Light2D.LightType.Point;
                fireLight.color = new Color(1.0f, 0.66f, 0.28f, 1f);
                fireLight.intensity = 0.48f;
                fireLight.pointLightInnerRadius = 0.25f;
                fireLight.pointLightOuterRadius = 2.90f;
                fireLight.falloffIntensity = 0.68f;
            }
            PlaceSprite(campLeft, "WeaponRack_South", "weapon_rack_wood",
                new Vector3(-7.95f, -17.6f, 0f), "Y_Sorted", 0, true, new Vector2(0.72f, 0.28f), new Vector2(0f, 0.26f));
            PlaceSprite(campLeft, "SouthCliff_Bush_L", "bush_round_lush",
                new Vector3(-2.6f, -12.6f, 0f), "Y_Sorted", 0, false);

            PlaceFenceVRun(campLeft, "SouthYard_WestFence", -10.15f, new float[] { -18.5f, -17.5f, -16.5f });
            PlaceFenceCorner(campLeft, "SouthYard_WestFence_TL", "fence_corner_TL", new Vector3(-10.15f, -15.5f, 0f));
            PlaceFenceHRun(campLeft, "SouthYard_WestFence_Top", -9.15f, -9.15f, -15.5f, capLeft: false, capRight: true);

            Transform campRight = CreateGroup(parent, "Camp_Barricades_Right");
            PlaceSprite(campRight, "SouthCliff_Rock_Moss", "rock_moss_cluster",
                new Vector3(2.4f, -12.6f, 0f), "Y_Sorted", 0, true, new Vector2(0.66f, 0.34f), new Vector2(0.02f, 0.24f));
            PlaceSprite(campRight, "SouthCliff_Rock_Twin", "rock_grey_twin",
                new Vector3(4.1f, -13.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.72f, 0.32f), new Vector2(0.02f, 0.22f));
            PlaceSprite(campRight, "Cart_SouthYard", "cart_supply_empty",
                new Vector3(6.6f, -15.0f, 0f), "Y_Sorted", 0, true, new Vector2(1.28f, 0.50f), new Vector2(0.08f, 0.34f));
            PlaceSprite(campRight, "Barricade_Spiked_1", "barricade_wooden_spiked",
                new Vector3(7.4f, -16.8f, 0f), "Y_Sorted", 0, true, new Vector2(1.62f, 0.44f), new Vector2(-0.04f, 0.38f));
            PlaceSprite(campRight, "Crates_SouthYard", "crates_stacked_2",
                new Vector3(7.6f, -18.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.84f, 0.42f), new Vector2(0f, 0.28f));
            PlaceSprite(campRight, "Barricade_Spiked_2", "barricade_spikes_alt",
                new Vector3(6.0f, -19.4f, 0f), "Y_Sorted", 0, true, new Vector2(1.62f, 0.44f), new Vector2(-0.02f, 0.38f));
            PlaceSprite(campRight, "Barrels_SouthYard", "barrels_twin_wood",
                new Vector3(7.05f, -19.1f, 0f), "Y_Sorted", 0, true, new Vector2(0.78f, 0.38f), new Vector2(0f, 0.28f));

            // Bui & bia da trang tri quanh loi vao cong Nam
            Transform southBorder = CreateGroup(parent, "South_Border_Details");
            PlaceSprite(southBorder, "SouthGate_Bush_L", "bush_round_lush", new Vector3(-2.6f, -23.6f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(southBorder, "SouthGate_Bush_R", "bush_round_lush", new Vector3(2.6f, -23.6f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(southBorder, "SouthGate_Bush_FarL", "bush_double_lush", new Vector3(-7.4f, -23.5f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(southBorder, "SouthGate_Bush_FarR", "bush_double_lush", new Vector3(7.4f, -23.5f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(southBorder, "SouthGate_Tombstone", "tombstone_waymarker", new Vector3(-4.2f, -19.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.48f, 0.28f), new Vector2(0f, 0.24f));
        }

        #endregion

        #region 05_Canopy_And_Shadows

        private static void BuildSubtleShadowsAndSunbeams(Transform parent)
        {
            // KHONG dat cac lop Shadow_Canopy_* toi/duc len lang!
            // Chi dat bong tiep dat tinh te (alpha 0.18-0.22) de tach do cao 2.5D & tia nang cuc nhe (alpha 0.09-0.11).

            MapShadowController shadowCtrl = MapShadowBuilderHelper.CreateSceneShadowController(parent, MapShadowPreset.Map1A);
            _sprites.TryGetValue("shadow_cliff_edge_h", out Sprite cliffShadowSp);

            Transform cliffShadows = CreateGroup(parent, "Subtle_Cliff_Base_Shadows");
            // Dai bong chan vach da lien mach Soft Multiply doc vach Bac (Y=15 & giat cap Y=16) va vach thap Nam (Y=-12, -13)
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_FarW", cliffShadowSp, shadowCtrl.contactShadowMaterial, -34f, -24f, 15.0f, 0.72f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_MidW", cliffShadowSp, shadowCtrl.contactShadowMaterial, -20f, -5f, 15.0f, 0.72f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_RecessL", cliffShadowSp, shadowCtrl.contactShadowMaterial, -4f, -2f, 16.0f, 0.68f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_RecessR", cliffShadowSp, shadowCtrl.contactShadowMaterial, 1f, 3f, 16.0f, 0.68f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_MidE", cliffShadowSp, shadowCtrl.contactShadowMaterial, 4f, 22f, 15.0f, 0.72f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_FarE", cliffShadowSp, shadowCtrl.contactShadowMaterial, 24f, 33f, 15.0f, 0.72f);

            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_S_WestLedge", cliffShadowSp, shadowCtrl.contactShadowMaterial, -27f, -23f, -12.0f, 0.56f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_S_Left", cliffShadowSp, shadowCtrl.contactShadowMaterial, -21f, -2f, -12.0f, 0.58f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_S_Right", cliffShadowSp, shadowCtrl.contactShadowMaterial, 1f, 22f, -12.0f, 0.58f);

            // Chi giu dai contact mem doc chan vach da; khong dat them bong bau duc duoi chan nha/prop
            // (Moi nha, cay va dao cu da tu do bong nghieng Soft Multiply bang ProjectedSpriteShadow).

            // Bong may troi mem (Soft Multiply) + anh nang vang am diu mat dong bo voi khe may phu kin 68x52!
            Transform skyAtmosphere = CreateGroup(parent, "Dynamic_Cloud_And_Sun_Atmosphere");
            Sprite whiteSp = EnsureWhiteOverlaySprite();
            Material cloudMat = GetOrCreateAtmosphereMaterial("Mat_CloudShadows_Map1A", "ThungLungVanMoc/2D/CloudShadows");
            Material sunMat = GetOrCreateAtmosphereMaterial("Mat_SunAtmosphere_Map1A", "ThungLungVanMoc/2D/SunAtmosphereOverlay");
            if (cloudMat != null && whiteSp != null)
            {
                cloudMat.SetColor("_ShadowColor", new Color(0.36f, 0.48f, 0.70f, 1f));
                cloudMat.SetFloat("_ShadowOpacity", 0.76f);
                cloudMat.SetFloat("_CloudScale", 0.085f);
                cloudMat.SetVector("_CloudSpeed", new Vector4(0.75f, -0.22f, 0f, 0f));
                cloudMat.SetFloat("_CloudCoverage", 0.43f);
                cloudMat.SetFloat("_CloudSoftness", 0.16f);
                cloudMat.SetFloat("_EdgeShade", 0.22f);
                cloudMat.SetVector("_MapHalfSize", new Vector4(34f, 26f, 0f, 0f));
                EditorUtility.SetDirty(cloudMat);
                CreateAtmosphereSpriteOverlay(skyAtmosphere, "Dynamic_Cloud_Shadows", whiteSp, cloudMat, "AtmosphereFX", 0);
            }
            if (sunMat != null && whiteSp != null)
            {
                sunMat.SetColor("_SunColor", new Color(1.0f, 0.90f, 0.64f, 1f));
                sunMat.SetFloat("_CornerGlowStrength", 0.075f);
                sunMat.SetFloat("_RayStrength", 0.065f);
                sunMat.SetFloat("_CloudScale", 0.085f);
                sunMat.SetVector("_CloudSpeed", new Vector4(0.75f, -0.22f, 0f, 0f));
                sunMat.SetFloat("_CloudCoverage", 0.43f);
                sunMat.SetFloat("_CloudSoftness", 0.16f);
                sunMat.SetVector("_MapHalfSize", new Vector4(34f, 26f, 0f, 0f));
                EditorUtility.SetDirty(sunMat);
                CreateAtmosphereSpriteOverlay(skyAtmosphere, "Dynamic_Sun_Atmosphere", whiteSp, sunMat, "AtmosphereFX", 1);
            }
        }

        private static Material GetOrCreateAtmosphereMaterial(string matName, string shaderName)
        {
            EnsureFolderPath("Assets/Materials/Atmosphere");
            string path = $"Assets/Materials/Atmosphere/{matName}.mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[BuildMap1AEditor] Khong tim thay shader {shaderName}!");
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

        private static Sprite EnsureWhiteOverlaySprite()
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(WhiteOverlayPath) == null)
            {
                AssetDatabase.ImportAsset(WhiteOverlayPath, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter imp = AssetImporter.GetAtPath(WhiteOverlayPath) as TextureImporter;
            if (imp != null)
            {
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (Mathf.Abs(imp.spritePixelsPerUnit - 4f) > 0.001f) { imp.spritePixelsPerUnit = 4f; dirty = true; }
                if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
                if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(WhiteOverlayPath);
        }

        private static void CreateAtmosphereSpriteOverlay(Transform parent, string name, Sprite whiteSp, Material mat, string sortingLayer, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-0.5f, -0.5f, 0f);
            go.transform.localScale = new Vector3(80f, 64f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = whiteSp;
            sr.sharedMaterial = mat;
            sr.color = Color.white;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
        }

        #endregion

        #region 06_Atmosphere_And_VoidFog

        private static void BuildAtmosphereAndVoidFog(Transform parent)
        {
            // 1. FX nuoc lanh lan doc song Bac, suoi Dong va 2 ho nuoc
            Transform waterFx = CreateGroup(parent, "Water_FX");
            PlaceOverlay(waterFx, "WaterSparkle_RiverL", "fx_water_sparkle_0", new Vector3(-12.5f, 14.5f, 0f), "Water", 5, Color.white, Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_RiverR", "fx_water_sparkle_1", new Vector3(10.5f, 14.5f, 0f), "Water", 5, Color.white, Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_StreamTop", "fx_water_sparkle_2", new Vector3(23.5f, 6.5f, 0f), "Water", 5, Color.white, Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_StreamBot", "fx_water_sparkle_1", new Vector3(23.5f, -5.5f, 0f), "Water", 5, Color.white, Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_LakeWest", "fx_water_sparkle_0", new Vector3(-24.2f, 5.2f, 0f), "Water", 5, new Color(1f, 1f, 1f, 0.85f), Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_LakeWest_2", "fx_water_sparkle_1", new Vector3(-26.4f, 4.6f, 0f), "Water", 5, new Color(1f, 1f, 1f, 0.80f), Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_LakeSE", "fx_water_sparkle_2", new Vector3(23.5f, -14.5f, 0f), "Water", 5, Color.white, Vector3.one);

            // 2. Bui nang nhe tai cac khu trung tam + La cay roi tu nhien khop chieu gio FoliageSway
            Transform ambientFx = CreateGroup(parent, "AmbientFX");
            PlaceOverlay(ambientFx, "DustMotes_Plaza", "fx_dust_motes_sun_0",
                new Vector3(0.0f, 0.2f, 0f), "AtmosphereFX", 2, new Color(1f, 1f, 1f, 0.35f), Vector3.one);
            PlaceOverlay(ambientFx, "DustMotes_Market", "fx_dust_motes_sun_0",
                new Vector3(14.0f, 3.0f, 0f), "AtmosphereFX", 2, new Color(1f, 1f, 1f, 0.30f), Vector3.one);
            PlaceOverlay(ambientFx, "DustMotes_Arcane", "fx_dust_motes_sun_0",
                new Vector3(-15.5f, 4.5f, 0f), "AtmosphereFX", 2, new Color(1f, 1f, 1f, 0.30f), Vector3.one);
            BuildFallingLeaves(parent);

            // 3. VoidFog_PreSword (dat chat ngay ben trong/sau khe cong gate_arch_ruined_north + BoxCollider2D)
            GameObject preSwordObj = new GameObject("VoidFog_PreSword");
            preSwordObj.transform.SetParent(parent, false);
            preSwordObj.transform.position = new Vector3(0.0f, 19.45f, 0f);
            preSwordObj.AddComponent<VoidFogPreSwordGate>();

            BoxCollider2D fogBlocker = preSwordObj.AddComponent<BoxCollider2D>();
            fogBlocker.isTrigger = false;
            fogBlocker.size = new Vector2(3.2f, 1.75f);
            fogBlocker.offset = new Vector2(0f, 0.1f);

            PlaceOverlay(preSwordObj.transform, "PreSword_CloudCenter", "void_fog_cloud_large",
                new Vector3(0.0f, 0.1f, 0f), "AtmosphereFX", 20, new Color(0.76f, 0.66f, 0.94f, 0.92f), new Vector3(0.95f, 0.85f, 1f));
            PlaceOverlay(preSwordObj.transform, "PreSword_Tendrils", "void_fog_tendril_overlay",
                new Vector3(0.0f, -0.15f, 0f), "AtmosphereFX", 21, new Color(0.84f, 0.72f, 1.0f, 0.88f), new Vector3(1.05f, 0.85f, 1f));
            PlaceOverlay(preSwordObj.transform, "PreSword_SwirlCenter", "fx_void_fog_swirl_64_0",
                new Vector3(0.0f, 0.1f, 0f), "AtmosphereFX", 22, new Color(1f, 1f, 1f, 0.90f), new Vector3(1.05f, 0.95f, 1f));
            PlaceOverlay(preSwordObj.transform, "PreSword_Motes", "fx_void_motes_0",
                new Vector3(0.0f, -0.25f, 0f), "AtmosphereFX", 23, new Color(1f, 1f, 1f, 0.85f), Vector3.one);

            // 4. VoidFog_PreBoss (om khit 4 goc ban do 68x52, KHONG tran khung hinh hay cham vao thi tran!)
            GameObject preBossObj = new GameObject("VoidFog_PreBoss");
            preBossObj.transform.SetParent(parent, false);

            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_NW", "void_fog_vignette_corner",
                new Vector3(-30.5f, 22.5f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.16f), new Vector3(1.85f, 1.75f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_NE", "void_fog_vignette_corner",
                new Vector3(30.5f, 22.5f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.16f), new Vector3(-1.85f, 1.75f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_SW", "void_fog_vignette_corner",
                new Vector3(-30.5f, -22.5f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.14f), new Vector3(1.85f, -1.75f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_SE", "void_fog_vignette_corner",
                new Vector3(30.5f, -22.5f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.14f), new Vector3(-1.85f, -1.75f, 1f));
        }

        #endregion

        #region 07_Interactables_And_Spawns

        private static void BuildInteractablesAndSpawns(Transform parent)
        {
            Transform spawns = CreateGroup(parent, "Player_Spawns");
            CreateMarker(spawns, "Spawn_FromSouth", new Vector3(0.0f, -24.2f, 0f));
            CreateMarker(spawns, "Spawn_FromMap1B", new Vector3(26.5f, 0.0f, 0f));
            CreateMarker(spawns, "Spawn_FromMap1C", new Vector3(0.0f, 18.2f, 0f));
            CreateMarker(spawns, "Spawn_Checkpoint_Map1A", new Vector3(-2.4f, -3.75f, 0f));

            GameObject cp1A = new GameObject("Checkpoint_cp_map1a_village");
            cp1A.transform.SetParent(parent, false);
            cp1A.transform.position = new Vector3(-2.4f, -3.2f, 0f);
            cp1A.AddComponent<CheckpointInteractable>().Configure(
                CheckpointManager.VillageCheckpointId, "Làng Mộc Khê", "Map1A_MocKhe", "Spawn_Checkpoint_Map1A", 1.65f, false);

            // Dat nhan vat Aren tai root scene (Quang Truong Dai Phun Nuoc, KHONG gan model cam kiem luc nay)
            GameObject arenPrefab = ArenSetupEditor.EnsurePlayerPrefab();
            if (arenPrefab != null)
            {
                GameObject arenInst = PrefabUtility.InstantiatePrefab(arenPrefab) as GameObject;
                if (arenInst != null)
                {
                    arenInst.name = "Player_Aren";
                    arenInst.transform.position = new Vector3(0.0f, -3.2f, 0f);
                }
            }

            // 6 NPC ngoai troi trung tam thi tran (4 NPC tho/chu quan/truong lang chuyen vao noi that nha!)
            Transform npcs = CreateGroup(parent, "NPCs_And_Interactables");
            PlaceHubNpc(npcs, "NPC_Merchant",      "npc_merchant",      new Vector3(14.00f,   2.55f, 0f));
            PlaceHubNpc(npcs, "NPC_GuardCaptain",  "npc_guard_captain", new Vector3(-1.65f, -20.20f, 0f));
            PlaceHubNpc(npcs, "NPC_GuardEast",     "npc_guard_east",    new Vector3(21.20f,  -1.35f, 0f));
            PlaceHubNpc(npcs, "NPC_RangerScout",   "npc_ranger_scout",  new Vector3(26.20f,   1.55f, 0f));
            PlaceHubNpc(npcs, "NPC_Farmer",        "npc_farmer",        new Vector3(13.00f,  -6.65f, 0f));
            PlaceHubNpc(npcs, "NPC_Villager",      "npc_villager",      new Vector3(-9.50f,  -6.55f, 0f));

            // Cac diem tuong tac co san duoc giu nguyen hop dong + Gieng Co cau nguyen
            GameObject noticeBoard = CreateTriggerZone(npcs, "Interact_NoticeBoard", new Vector3(-4.2f, 2.65f, 0f), new Vector2(1.8f, 1.5f));
            StoryClueInteractable noticeClue = noticeBoard.AddComponent<StoryClueInteractable>();
            noticeClue.Configure(StoryClueKind.VillageNoticeBoard, null);
            GameObject wellZone = CreateTriggerZone(npcs, "Interact_VillageWell", new Vector3(0.0f, -0.55f, 0f), new Vector2(4.1f, 2.5f));
            wellZone.AddComponent<VillageWellInteractable>();
            CreateTriggerZone(npcs, "Trigger_VoidFog_PreSword_Hint", new Vector3(0.0f, 18.45f, 0f), new Vector2(3.2f, 1.1f));

            // Curated Hidden Chest: chest_1a_windmill (west side of Windmill_SW, clear of enlarged windmill, river & lamp)
            Sprite chestClosed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Props/chest_closed.png");
            Sprite chestOpen   = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Props/chest_open.png");
            GameObject chest1A = new GameObject("TreasureChest_chest_1a_windmill");
            chest1A.transform.SetParent(npcs, false);
            chest1A.transform.position = new Vector3(-19.55f, -4.85f, 0f);
            chest1A.AddComponent<TreasureChestInteractable>().Configure(
                "chest_1a_windmill",
                "Rương Cối Xay Gió",
                65,
                new System.Collections.Generic.List<ChestItemReward>
                {
                    new ChestItemReward("con_village_bread", 1),
                    new ChestItemReward("lore_valley_chronicle", 1)
                },
                chestClosed,
                chestOpen);

            Transform enemySpawns = CreateGroup(parent, "EnemySpawns_SouthYard");
            CreateMarker(enemySpawns, "EnemySpawn_01", new Vector3(-3.5f, -15.2f, 0f));
            CreateMarker(enemySpawns, "EnemySpawn_02", new Vector3(3.5f, -15.4f, 0f));
            CreateMarker(enemySpawns, "EnemySpawn_03", new Vector3(-3.0f, -18.2f, 0f));
            CreateMarker(enemySpawns, "EnemySpawn_04", new Vector3(3.2f, -18.4f, 0f));

            Transform portals = CreateGroup(parent, "Scene_Portals");
            CreateTriggerZone(portals, "Entry_South_VillageGate", new Vector3(0.0f, -25.4f, 0f), new Vector2(2.6f, 0.9f));

            GameObject portalTo1B = CreateTriggerZone(portals, "Portal_To_Map1B", new Vector3(32.8f, 0.0f, 0f), new Vector2(1.2f, 2.4f));
            portalTo1B.AddComponent<ScenePortalTrigger>().Configure("Map1B_SwordGlade", "Spawn_FromMap1A");

            GameObject portalTo1C = CreateTriggerZone(portals, "Portal_To_Map1C", new Vector3(0.0f, 24.4f, 0f), new Vector2(2.6f, 1.1f));
            portalTo1C.AddComponent<ScenePortalTrigger>().Configure("Map1C_TempleGate", "Spawn_FromSouth", requireSword: true);

            Transform bounds = CreateGroup(parent, "WorldBounds_Colliders");
            // Mo rong bien Tay ra sat mep ngoai ban do 68x52 (X = -34.2) de Aren di tham hiem thoai mai!
            CreateSolidBoundary(bounds, "Bound_West_Edge", new Vector3(-34.2f, -0.5f, 0f), new Vector2(1.0f, 54.0f));

            // Bien Bac (chua cua Bac X = -1..1 len Map 1C)
            CreateSolidBoundary(bounds, "Bound_North_Left", new Vector3(-18.0f, 26.0f, 0f), new Vector2(33.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_North_Right", new Vector3(17.5f, 26.0f, 0f), new Vector2(32.0f, 1.0f));

            // Bien Dong (chua cua Dong Y = -1..1 sang Map 1B)
            CreateSolidBoundary(bounds, "Bound_East_Top", new Vector3(34.0f, 13.7f, 0f), new Vector2(1.0f, 25.2f));
            CreateSolidBoundary(bounds, "Bound_East_Bottom", new Vector3(34.0f, -13.8f, 0f), new Vector2(1.0f, 25.4f));

            // Bien Nam (chua dung 1 loi vao Nam X = -1..1)
            CreateSolidBoundary(bounds, "Bound_South_Left", new Vector3(-18.0f, -26.5f, 0f), new Vector2(33.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_South_Right", new Vector3(17.5f, -26.5f, 0f), new Vector2(32.0f, 1.0f));
        }

        private static GameObject PlaceHubNpc(Transform parent, string objName, string spriteName, Vector3 pos)
        {
            GameObject npc = PlaceSprite(parent, objName, spriteName, pos, "Y_Sorted", 0, true,
                new Vector2(0.42f, 0.24f), new Vector2(0f, 0.16f));
            if (npc == null) return null;

            GameObject talkZone = new GameObject("TalkTrigger");
            talkZone.transform.SetParent(npc.transform, false);
            talkZone.transform.localPosition = Vector3.zero;
            BoxCollider2D trig = talkZone.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(1.85f, 1.85f);
            trig.offset = new Vector2(0f, 0.45f);
            npc.AddComponent<VillageNpcInteractable>();
            return npc;
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Anchors every Y_Sorted sprite's SortingGroup at its real opaque ground baseline (skipping transparent bottom padding)
        /// so Aren ALWAYS renders in front of houses/trees/props when standing right against their front walls/bases!
        /// Keeps all visuals, colliders, lights, and cast shadows at exact original world coordinates.
        /// </summary>
        private static void ApplyExactYSortAnchors(params Transform[] groups)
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
                        if (sr.gameObject.name == "_Visual" || sr.gameObject.name.StartsWith("_CastShadow", StringComparison.Ordinal)) continue;

                        Sprite sp = sr.sprite;
                        if (sp.name.StartsWith("wisp_", StringComparison.OrdinalIgnoreCase)) continue;

                        float opaMinY = string.Equals(sp.name, "fountain_plaza_grand_4x4", StringComparison.Ordinal)
                            ? 1.00f // Anchor octagonal 4x4 basin at its geometric equator so front-left/right rim never clips player!
                            : GetSpriteOpaqueBottomOffsetY(sp, readableCopies, minYCache);
                        if (opaMinY <= 0.01f) continue;

                        GameObject root = sr.gameObject;
                        // Copy visual properties onto _Visual child offset down by -opaMinY so image stays pixel-identical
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

                        int oldOrder = sr.sortingOrder;
                        UnityEngine.Object.DestroyImmediate(sr);

                        // Shift existing children (PointLight2D, etc.) so they remain at exact same world pixels
                        for (int c = 0; c < root.transform.childCount; c++)
                        {
                            Transform ch = root.transform.GetChild(c);
                            ch.localPosition = new Vector3(ch.localPosition.x, ch.localPosition.y - opaMinY, ch.localPosition.z);
                        }

                        // Shift BoxCollider2D/CircleCollider2D/PolygonCollider2D offsets down so physics stays at exact same world bounds
                        foreach (BoxCollider2D bc in root.GetComponents<BoxCollider2D>())
                            bc.offset = new Vector2(bc.offset.x, bc.offset.y - opaMinY);
                        foreach (CircleCollider2D cc in root.GetComponents<CircleCollider2D>())
                            cc.offset = new Vector2(cc.offset.x, cc.offset.y - opaMinY);
                        foreach (PolygonCollider2D pc in root.GetComponents<PolygonCollider2D>())
                            pc.offset = new Vector2(pc.offset.x, pc.offset.y - opaMinY);

                        // Move root anchor UP to the exact visible wall/trunk ground contact line + add SortingGroup
                        // Multiply by lossyScale.y so scaled trees keep exact zero-drift world ground baselines.
                        float scaleY = Mathf.Abs(root.transform.lossyScale.y);
                        Vector3 p = root.transform.position;
                        root.transform.position = new Vector3(p.x, p.y + opaMinY * scaleY, p.z);

                        vis.transform.SetParent(root.transform, false);
                        vis.transform.localPosition = new Vector3(0f, -opaMinY, 0f);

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

            Debug.Log($"[BuildMap1AEditor] Anchored exact Y-sort ground baselines for {anchored} Y_Sorted objects!");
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
                readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                readable.LoadImage(System.IO.File.ReadAllBytes(path));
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

        private static void ApplyFireAndWindowGlows(Transform buildingsGroup, Transform combatGroup, Transform atmosphereGroup)
        {
            Sprite whiteSp = EnsureWhiteOverlaySprite();
            Shader emissiveSh = Shader.Find("ThungLungVanMoc/2D/Sprite-Lit-EmissiveFire");
            Shader glowSh = Shader.Find("ThungLungVanMoc/2D/WarmGlowHalo");
            if (emissiveSh == null || glowSh == null || whiteSp == null)
            {
                Debug.LogWarning($"[BuildMap1AEditor] Thieu shader/sprite glow! emissive={emissiveSh != null}, glow={glowSh != null}, white={whiteSp != null}");
                return;
            }

            Material fireMat = GetOrCreateFXMaterial("Mat_FireFlame_Map1A", emissiveSh);
            fireMat.SetFloat("_EmissiveMode", 0f);
            fireMat.SetFloat("_EmissionBoost", 1.10f);
            fireMat.SetFloat("_FlickerSpeed", 9.8f);
            EditorUtility.SetDirty(fireMat);

            Material winMat = GetOrCreateFXMaterial("Mat_LitWindow_Map1A", emissiveSh);
            winMat.SetFloat("_EmissiveMode", 1f);
            winMat.SetFloat("_EmissionBoost", 0.92f);
            winMat.SetFloat("_FlickerSpeed", 2.4f);
            EditorUtility.SetDirty(winMat);

            Material glowFireMat = GetOrCreateFXMaterial("Mat_GlowFire_Map1A", glowSh);
            glowFireMat.SetColor("_GlowColor", new Color(1.0f, 0.56f, 0.14f, 1f));
            glowFireMat.SetFloat("_Intensity", 0.62f);
            glowFireMat.SetFloat("_FlickerSpeed", 6.5f);
            glowFireMat.SetFloat("_FlickerAmount", 0.18f);
            glowFireMat.SetFloat("_FalloffPower", 2.2f);
            glowFireMat.SetFloat("_IgnoreTimeBoost", 1.0f);
            EditorUtility.SetDirty(glowFireMat);

            Material glowLanternMat = GetOrCreateFXMaterial("Mat_GlowLantern_Map1A", glowSh);
            glowLanternMat.SetColor("_GlowColor", new Color(1.0f, 0.72f, 0.28f, 1f));
            glowLanternMat.SetFloat("_Intensity", 0.44f);
            glowLanternMat.SetFloat("_FlickerSpeed", 2.8f);
            glowLanternMat.SetFloat("_FlickerAmount", 0.10f);
            glowLanternMat.SetFloat("_FalloffPower", 2.4f);
            glowLanternMat.SetFloat("_IgnoreTimeBoost", 0.0f);
            EditorUtility.SetDirty(glowLanternMat);

            Material glowWindowMat = GetOrCreateFXMaterial("Mat_GlowWindow_Map1A", glowSh);
            glowWindowMat.SetColor("_GlowColor", new Color(1.0f, 0.74f, 0.30f, 1f));
            glowWindowMat.SetFloat("_Intensity", 0.42f);
            glowWindowMat.SetFloat("_FlickerSpeed", 2.1f);
            glowWindowMat.SetFloat("_FlickerAmount", 0.08f);
            glowWindowMat.SetFloat("_FalloffPower", 2.3f);
            glowWindowMat.SetFloat("_IgnoreTimeBoost", 0.0f);
            EditorUtility.SetDirty(glowWindowMat);

            Material emberMat = GetOrCreateFXMaterial("Mat_CampfireEmbers", Shader.Find("Sprites/Default"));
            emberMat.SetTexture("_MainTex", whiteSp.texture);
            EditorUtility.SetDirty(emberMat);

            AssetDatabase.ImportAsset(SmokePuffPath, ImportAssetOptions.ForceUpdate);
            TextureImporter smokeImp = AssetImporter.GetAtPath(SmokePuffPath) as TextureImporter;
            if (smokeImp != null)
            {
                bool dirty = false;
                if (smokeImp.textureType != TextureImporterType.Default) { smokeImp.textureType = TextureImporterType.Default; dirty = true; }
                if (smokeImp.wrapMode != TextureWrapMode.Clamp) { smokeImp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (smokeImp.filterMode != FilterMode.Bilinear) { smokeImp.filterMode = FilterMode.Bilinear; dirty = true; }
                if (smokeImp.mipmapEnabled) { smokeImp.mipmapEnabled = false; dirty = true; }
                if (smokeImp.textureCompression != TextureImporterCompression.Uncompressed) { smokeImp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (dirty) smokeImp.SaveAndReimport();
            }
            Texture2D smokeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SmokePuffPath);
            Material smokeMat = GetOrCreateFXMaterial("Mat_CampfireSmoke", Shader.Find("Sprites/Default"));
            if (smokeTex != null) smokeMat.SetTexture("_MainTex", smokeTex);
            EditorUtility.SetDirty(smokeMat);

            Transform halosRoot = CreateGroup(atmosphereGroup, "Warm_Glow_Halos");

            // 1. Campfire_South: animated pixel flame + flickering Light2D + glowing halo + rising embers & smoke!
            Transform campfire = FindDeep(combatGroup, "Campfire_South");
            if (campfire != null)
            {
                SpriteRenderer sr = GetVisualSpriteRenderer(campfire);
                if (sr != null)
                {
                    AssignEmissiveMaterial(sr, fireMat);
                    Vector3 flameWorld = sr.transform.position + new Vector3(0.016f, 0.469f, 0f);
                    SpawnGlowHalo(halosRoot, "Halo_Campfire_South", whiteSp, glowFireMat, flameWorld, new Vector2(2.35f, 2.10f));

                    GameObject fxGo = new GameObject("Campfire_EmbersAndSmoke");
                    fxGo.transform.SetParent(halosRoot, false);
                    fxGo.transform.position = flameWorld;
                    fxGo.AddComponent<ParticleSystem>();
                    ParticleSystemRenderer psr = fxGo.GetComponent<ParticleSystemRenderer>();
                    psr.sharedMaterial = emberMat;
                    psr.sortingLayerName = "AtmosphereFX";
                    psr.sortingOrder = 7;

                    GameObject smokeGo = new GameObject("Campfire_Smoke");
                    smokeGo.transform.SetParent(fxGo.transform, false);
                    smokeGo.transform.localPosition = Vector3.zero;
                    ParticleSystem smokePs = smokeGo.AddComponent<ParticleSystem>();
                    ParticleSystemRenderer smokePsr = smokeGo.GetComponent<ParticleSystemRenderer>();
                    smokePsr.sharedMaterial = smokeTex != null ? smokeMat : emberMat;
                    smokePsr.sortingLayerName = "AtmosphereFX";
                    smokePsr.sortingOrder = 6;

                    CampfireEmbersFX fx = fxGo.AddComponent<CampfireEmbersFX>();
                    SerializedObject fxSo = new SerializedObject(fx);
                    fxSo.FindProperty("smokeSystem").objectReferenceValue = smokePs;
                    fxSo.ApplyModifiedPropertiesWithoutUndo();
                }

                Light2D fireLight = campfire.GetComponentInChildren<Light2D>(true);
                if (fireLight != null)
                {
                    fireLight.color = new Color(1.0f, 0.62f, 0.22f, 1f);
                    fireLight.intensity = 0.82f;
                    fireLight.pointLightOuterRadius = 3.45f;
                    Light2DFlicker fl = fireLight.GetComponent<Light2DFlicker>();
                    if (fl == null) fl = fireLight.gameObject.AddComponent<Light2DFlicker>();
                    fl.Configure(0.22f, 0.34f, 7.2f, alwaysLitFire: true);
                }
            }

            // 1b. Blacksmith_Forge_E: live animated hearth flame + rising embers & smoke + flickering forge light + outdoor smelter!
            Transform forge = FindDeep(buildingsGroup, "Blacksmith_Forge_E");
            if (forge != null)
            {
                SpriteRenderer forgeSr = GetVisualSpriteRenderer(forge);
                if (forgeSr != null)
                {
                    if (_sprites.TryGetValue("forge_hearth_flame_1x1", out Sprite flameSp) && flameSp != null)
                    {
                        GameObject flameGo = new GameObject("Forge_LiveFlame");
                        flameGo.transform.SetParent(forge, false);
                        flameGo.transform.localPosition = forgeSr.transform.localPosition + new Vector3(1.984f, 0.25f, 0f);
                        SpriteRenderer flSr = flameGo.AddComponent<SpriteRenderer>();
                        flSr.sprite = flameSp;
                        flSr.sortingLayerName = "Y_Sorted";
                        flSr.sortingOrder = 1;
                        flSr.spriteSortPoint = SpriteSortPoint.Pivot;
                        AssignEmissiveMaterial(flSr, fireMat);
                    }

                    Vector3 forgeFlameWorld = forgeSr.transform.position + new Vector3(1.984f, 0.75f, 0f);
                    SpawnGlowHalo(halosRoot, "Halo_Blacksmith_Forge", whiteSp, glowFireMat, forgeFlameWorld, new Vector2(2.65f, 2.35f));

                    GameObject forgeFxGo = new GameObject("Forge_EmbersAndSmoke");
                    forgeFxGo.transform.SetParent(halosRoot, false);
                    forgeFxGo.transform.position = forgeFlameWorld;
                    forgeFxGo.AddComponent<ParticleSystem>();
                    ParticleSystemRenderer fpsr = forgeFxGo.GetComponent<ParticleSystemRenderer>();
                    fpsr.sharedMaterial = emberMat;
                    fpsr.sortingLayerName = "AtmosphereFX";
                    fpsr.sortingOrder = 7;

                    GameObject forgeSmokeGo = new GameObject("Forge_Smoke");
                    forgeSmokeGo.transform.SetParent(forgeFxGo.transform, false);
                    forgeSmokeGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                    ParticleSystem forgeSmokePs = forgeSmokeGo.AddComponent<ParticleSystem>();
                    ParticleSystemRenderer fspsr = forgeSmokeGo.GetComponent<ParticleSystemRenderer>();
                    fspsr.sharedMaterial = smokeTex != null ? smokeMat : emberMat;
                    fspsr.sortingLayerName = "AtmosphereFX";
                    fspsr.sortingOrder = 6;

                    CampfireEmbersFX ffx = forgeFxGo.AddComponent<CampfireEmbersFX>();
                    SerializedObject ffxSo = new SerializedObject(ffx);
                    ffxSo.FindProperty("smokeSystem").objectReferenceValue = forgeSmokePs;
                    ffxSo.ApplyModifiedPropertiesWithoutUndo();
                }

                Light2D forgeLight = forge.GetComponentInChildren<Light2D>(true);
                if (forgeLight != null)
                {
                    forgeLight.color = new Color(1.0f, 0.56f, 0.18f, 1f);
                    forgeLight.intensity = 0.88f;
                    forgeLight.pointLightOuterRadius = 3.70f;
                    Light2DFlicker fl = forgeLight.GetComponent<Light2DFlicker>();
                    if (fl == null) fl = forgeLight.gameObject.AddComponent<Light2DFlicker>();
                    fl.Configure(0.24f, 0.36f, 7.8f, alwaysLitFire: true);
                }
            }

            Transform smelter = FindDeep(buildingsGroup, "Forge_SmeltFurnace");
            if (smelter != null)
            {
                SpriteRenderer smSr = GetVisualSpriteRenderer(smelter);
                if (smSr != null)
                {
                    Vector3 smWorld = smSr.transform.position + new Vector3(-0.06f, 0.55f, 0f);
                    SpawnGlowHalo(halosRoot, "Halo_Smelt_Furnace", whiteSp, glowFireMat, smWorld, new Vector2(1.90f, 1.70f));
                    GameObject smLightGo = new GameObject("Smelt_PointLight2D");
                    smLightGo.transform.SetParent(halosRoot, false);
                    smLightGo.transform.position = smWorld;
                    Light2D sl = smLightGo.AddComponent<Light2D>();
                    sl.lightType = Light2D.LightType.Point;
                    sl.color = new Color(1.0f, 0.54f, 0.16f, 1f);
                    sl.intensity = 0.65f;
                    sl.pointLightInnerRadius = 0.16f;
                    sl.pointLightOuterRadius = 2.65f;
                    sl.falloffIntensity = 0.70f;
                    sl.gameObject.AddComponent<Light2DFlicker>().Configure(0.22f, 0.32f, 7.5f, alwaysLitFire: true);
                }
            }

            // 2. All medieval hanging lanterns across all districts: glowing glass + subtle breathing light + warm halo
            if (buildingsGroup != null)
            {
                foreach (SpriteRenderer sr in buildingsGroup.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr == null || sr.sprite == null) continue;
                    if (!string.Equals(sr.sprite.name, "lamp_banner_green_post", StringComparison.Ordinal)) continue;
                    if (sr.gameObject.name.StartsWith("_CastShadow", StringComparison.Ordinal)) continue;

                    Transform owner = sr.gameObject.name == "_Visual" ? sr.transform.parent : sr.transform;
                    if (owner == null) continue;

                    AssignEmissiveMaterial(sr, winMat);
                    Vector3 lanternWorld = sr.transform.position + new Vector3(0.234f, 1.328f, 0f);
                    SpawnGlowHalo(halosRoot, $"Halo_{owner.name}", whiteSp, glowLanternMat, lanternWorld, new Vector2(1.55f, 1.55f));

                    Light2D ll = owner.GetComponentInChildren<Light2D>(true);
                    if (ll != null)
                    {
                        ll.intensity = 0.46f;
                        ll.color = new Color(1.0f, 0.78f, 0.40f, 1f);
                        Light2DFlicker fl = ll.GetComponent<Light2DFlicker>();
                        if (fl == null) fl = ll.gameObject.AddComponent<Light2DFlicker>();
                        fl.Configure(0.06f, 0.14f, 3.2f);
                    }
                }
            }

            // 3. All lit windows across all medieval landmarks & cottages (exact pixel coordinates from metrics JSON)
            var windows = new (string house, Vector2[] offsets, float[] scales, bool spawnLights)[]
            {
                ("GuildHall_MocKhe_NW",      new[] { new Vector2(0.0f, 3.72f), new Vector2(-1.56f, 2.50f), new Vector2(1.56f, 2.50f), new Vector2(-1.56f, 1.03f), new Vector2(1.56f, 1.03f) },
                                                                                                         new[] { 1.40f, 1.25f, 1.25f, 1.30f, 1.30f }, true),
                ("Tavern_OakAndHearth_NE",   new[] { new Vector2(-1.00f, 3.88f), new Vector2(1.00f, 3.88f), new Vector2(-1.31f, 2.63f), new Vector2(0.0f, 2.63f), new Vector2(1.31f, 2.63f), new Vector2(-1.47f, 1.03f), new Vector2(1.47f, 1.03f) },
                                                                                                         new[] { 1.10f, 1.10f, 1.22f, 1.28f, 1.22f, 1.42f, 1.42f }, true),
                ("WizardTower_West",         new[] { new Vector2(0.00f, 2.22f), new Vector2(-0.50f, 1.50f) },
                                                                                                         new[] { 1.40f, 1.12f }, true),
                ("Windmill_SW",              new[] { new Vector2(0.00f, 1.91f) },                        new[] { 1.32f }, true),
                ("Blacksmith_Forge_E",       new[] { new Vector2(-0.69f, 3.41f), new Vector2(-1.94f, 2.16f), new Vector2(0.47f, 2.16f), new Vector2(0.47f, 1.00f) },
                                                                                                         new[] { 1.12f, 1.25f, 1.25f, 1.35f }, true),
                ("Apothecary_Shop_W",        new[] { new Vector2(0.0f, 3.41f), new Vector2(-1.22f, 2.13f), new Vector2(1.22f, 2.13f), new Vector2(-1.22f, 1.00f), new Vector2(1.22f, 1.00f) },
                                                                                                         new[] { 1.25f, 1.15f, 1.15f, 1.40f, 1.40f }, true),
                ("House_Tudor_Red_NW",       new[] { new Vector2(-0.94f, 1.19f), new Vector2(0.94f, 1.19f), new Vector2(0.00f, 2.47f) },
                                                                                                         new[] { 1.36f, 1.36f, 1.05f }, true),
                ("House_Dormer_Red_SW",      new[] { new Vector2( 0.72f, 1.09f), new Vector2(0.44f, 2.25f) },
                                                                                                         new[] { 1.36f, 1.02f }, true),
                ("House_Thatch_Woodshed_SW", new[] { new Vector2( 1.16f, 1.19f) },                       new[] { 1.38f }, true),
                ("House_Cottage_Thatch_SE",  new[] { new Vector2( 0.69f, 1.13f) },                       new[] { 1.38f }, true),
                ("Watchtower_South_L",       new[] { new Vector2( 0.016f, 2.078f) },                     new[] { 1.15f }, false),
                ("Watchtower_South_R",       new[] { new Vector2( 0.016f, 2.078f) },                     new[] { 1.15f }, false),
                ("VillageGate_South_Arch",   new[] { new Vector2(-0.359f, 1.828f), new Vector2(0.391f, 1.828f) },
                                                                                                         new[] { 1.15f, 1.15f }, false),
                ("Guild_Quest_Board",        new[] { new Vector2( 0.766f, 1.078f) },                     new[] { 1.05f }, false),
                ("Stall_Apothecary_E",       new[] { new Vector2( 0.406f, 0.797f) },                     new[] { 1.00f }, false),
            };

            foreach (var entry in windows)
            {
                Transform house = FindDeep(buildingsGroup, entry.house);
                if (house == null) continue;
                SpriteRenderer sr = GetVisualSpriteRenderer(house);
                if (sr == null) continue;

                AssignEmissiveMaterial(sr, winMat);
                for (int i = 0; i < entry.offsets.Length; i++)
                {
                    Vector3 wp = sr.transform.position + new Vector3(entry.offsets[i].x, entry.offsets[i].y, 0f);
                    float sc = entry.scales[i];
                    SpawnGlowHalo(halosRoot, $"Halo_{entry.house}_Win{i}", whiteSp, glowWindowMat, wp, new Vector2(sc, sc * 0.95f));

                    if (!entry.spawnLights || sc < 1.18f) continue;

                    // Warm amber Light2D spill right onto window sill & plaster wall
                    GameObject lgo = new GameObject($"WindowLight_{entry.house}_{i}");
                    lgo.transform.SetParent(halosRoot, false);
                    lgo.transform.position = wp;
                    Light2D wl = lgo.AddComponent<Light2D>();
                    wl.lightType = Light2D.LightType.Point;
                    wl.color = new Color(1.0f, 0.76f, 0.34f, 1f);
                    wl.intensity = sc > 1.32f ? 0.38f : 0.32f;
                    wl.pointLightInnerRadius = 0.12f;
                    wl.pointLightOuterRadius = sc > 1.32f ? 2.25f : 1.95f;
                    wl.falloffIntensity = 0.72f;
                    Light2DFlicker fl = lgo.AddComponent<Light2DFlicker>();
                    fl.Configure(0.04f, 0.08f, 2.3f);
                }
            }
        }

        private static Material GetOrCreateFXMaterial(string matName, Shader shader)
        {
            EnsureFolderPath("Assets/Materials/FX");
            string path = $"Assets/Materials/FX/{matName}.mat";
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

        private static Transform FindDeep(Transform root, string targetName)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == targetName) return t;
            return null;
        }

        private static SpriteRenderer GetVisualSpriteRenderer(Transform owner)
        {
            Transform vis = owner.Find("_Visual");
            return vis != null ? vis.GetComponent<SpriteRenderer>() : owner.GetComponent<SpriteRenderer>();
        }

        private static void AssignEmissiveMaterial(SpriteRenderer sr, Material mat)
        {
            if (sr == null || sr.sprite == null || mat == null) return;
            sr.sharedMaterial = mat;

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            sr.GetPropertyBlock(mpb);
            mpb.SetVector("_SpriteUVRect", UnityEngine.Sprites.DataUtility.GetOuterUV(sr.sprite));
            sr.SetPropertyBlock(mpb);

            // Sync ProjectedSpriteShadow's cleanSourceMaterial so OnEnable/OnValidate never reverts the emissive shader!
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

        private static void SpawnGlowHalo(Transform parent, string name, Sprite whiteSp, Material mat, Vector3 worldPos, Vector2 scale)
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
            sr.sortingOrder = 6;
        }

        private static void ApplyWaterFlowMaterials(Transform gridGroup, Transform buildingsGroup)
        {
            // Crystal river surface materials sharing the EXACT CrystalLakeSurface palette & alphas as both crystal lakes -> 0.000 seam!
            Material matRiverSurfH = CreateCrystalRiverSurfaceMaterial("Mat_CrystalRiverSurface_H", new Vector2(1.15f, 0.0f));
            Material matRiverSurfV = CreateCrystalRiverSurfaceMaterial("Mat_CrystalRiverSurface_V", new Vector2(0.0f, -1.20f));
            Material matFall = GetOrCreateWaterFlowMaterial("Mat_WaterFlow_Waterfall", 2f, 0.85f, 0.58f, Vector2.zero, 0.28f);
            Material matFountain = GetOrCreateWaterFlowMaterial("Mat_WaterFlow_Fountain", 4f, 0.72f, 0.68f, new Vector2(0.0f, -0.166f), 0.0f);

            if (gridGroup != null)
            {
                foreach (TilemapRenderer tr in gridGroup.GetComponentsInChildren<TilemapRenderer>(true))
                {
                    if (tr.gameObject.name == "Tilemap_WaterSurface_H" && matRiverSurfH != null)
                        tr.sharedMaterial = matRiverSurfH;
                    else if (tr.gameObject.name == "Tilemap_WaterSurface_V" && matRiverSurfV != null)
                        tr.sharedMaterial = matRiverSurfV;
                }
            }

            if (buildingsGroup != null)
            {
                foreach (SpriteRenderer sr in buildingsGroup.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    string n = sr.gameObject.name;
                    if (n == "Waterfall_Cliff_West" || n == "Waterfall_River_Cascade_East" || n == "Waterfall_Pond_Step_SE" || n == "Waterfall_Pond_Step_SW")
                        sr.sharedMaterial = matFall;
                }

                // Fountain_Plaza_Center is on Y_Sorted (with _Visual + ProjectedSpriteShadow) -> sync cleanSourceMaterial!
                Transform fountain = FindDeep(buildingsGroup, "Fountain_Plaza_Center");
                if (fountain != null && matFountain != null)
                {
                    SpriteRenderer fsr = GetVisualSpriteRenderer(fountain);
                    if (fsr != null)
                    {
                        fsr.sharedMaterial = matFountain;
                        ProjectedSpriteShadow pss = fsr.GetComponent<ProjectedSpriteShadow>();
                        if (pss != null)
                        {
                            SerializedObject so = new SerializedObject(pss);
                            SerializedProperty cleanProp = so.FindProperty("cleanSourceMaterial");
                            if (cleanProp != null)
                            {
                                cleanProp.objectReferenceValue = matFountain;
                                so.ApplyModifiedPropertiesWithoutUndo();
                            }
                        }
                    }
                }
            }
        }

        private static Material CreateCrystalRiverSurfaceMaterial(string matName, Vector2 flowDir)
        {
            Material mat = GetOrCreateWaterCustomMaterial(matName, "ThungLungVanMoc/2D/CrystalLakeSurface");
            if (mat == null) return null;
            mat.SetColor("_ShallowColor", new Color(0.24f, 0.78f, 0.88f, 1f));
            mat.SetColor("_DeepColor", new Color(0.10f, 0.48f, 0.72f, 1f));
            mat.SetFloat("_ShallowAlpha", 0.31f);
            mat.SetFloat("_DeepAlpha", 0.47f);
            mat.SetFloat("_FlowSpeed", 0.62f);
            mat.SetVector("_FlowDir", new Vector4(flowDir.x, flowDir.y, 0f, 0f));
            mat.SetFloat("_PixelScale", 32.0f);
            mat.SetFloat("_CausticStrength", 0.36f);
            mat.SetFloat("_FoamStrength", 0.60f);
            mat.SetFloat("_ShimmerStrength", 0.54f);
            mat.SetFloat("_NightAmount", 0f);
            mat.SetFloat("_EnableMoonDisc", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateWaterFlowMaterial(string matName, float flowMode, float flowSpeed, float shimmer, Vector2 lakeCenter, float crystalBedStrength = 0.80f)
        {
            EnsureFolderPath("Assets/Materials/Water");
            string path = $"Assets/Materials/Water/{matName}.mat";
            Shader shader = Shader.Find("ThungLungVanMoc/2D/Sprite-Lit-WaterFlow");
            if (shader == null)
            {
                Debug.LogWarning("[BuildMap1AEditor] Khong tim thay shader ThungLungVanMoc/2D/Sprite-Lit-WaterFlow!");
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

            mat.SetFloat("_FlowMode", flowMode);
            mat.SetFloat("_FlowSpeed", flowSpeed);
            mat.SetFloat("_PixelScale", 32.0f);
            mat.SetFloat("_ShimmerStrength", shimmer);
            mat.SetFloat("_CrystalBedStrength", crystalBedStrength);
            mat.SetVector("_LakeCenter", new Vector4(lakeCenter.x, lakeCenter.y, 0f, 0f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildFallingLeaves(Transform parent)
        {
            EnsureLeafTextureImported();
            Material leafMat = GetOrCreateFallingLeavesMaterial();
            if (leafMat == null) return;

            GameObject go = new GameObject("Falling_Leaves_FromTrees");
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 72;

            var emission = ps.emission;
            emission.enabled = false;

            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.numTilesX = 4;
            tsa.numTilesY = 1;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
            tsa.cycleCount = 1;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = leafMat;
            psr.sortingLayerName = "AtmosphereFX";
            psr.sortingOrder = 5;
            psr.renderMode = ParticleSystemRenderMode.Billboard;

            TreeCanopyLeafDropper dropper = go.AddComponent<TreeCanopyLeafDropper>();
            SerializedObject dropperSo = new SerializedObject(dropper);
            SerializedProperty maxLeavesProp = dropperSo.FindProperty("maxLeaves");
            SerializedProperty prewarmProp = dropperSo.FindProperty("prewarmCount");
            if (maxLeavesProp != null) maxLeavesProp.intValue = 72;
            if (prewarmProp != null) prewarmProp.intValue = 34;
            dropperSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureLeafTextureImported()
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(PixelLeafPath) == null)
            {
                AssetDatabase.ImportAsset(PixelLeafPath, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter imp = AssetImporter.GetAtPath(PixelLeafPath) as TextureImporter;
            if (imp == null) return;
            bool dirty = false;
            if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
            if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }

        private static Material GetOrCreateFallingLeavesMaterial()
        {
            EnsureFolderPath("Assets/Materials/FX");
            string path = "Assets/Materials/FX/Mat_FallingLeaves.mat";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PixelLeafPath);
            Shader shader = Shader.Find("Sprites/Default");
            if (tex == null || shader == null) return null;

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

        private static Dictionary<string, Sprite> LoadAllSprites()
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(StringComparer.Ordinal);

            // 1. Nap bo Lang Moc Khe 64px (uu tien 100% cho toan bo dia hinh, nha, cay, dao cu)
            string village64Path = PixelArtSetupTool.FindVillage64PngPath();
            if (!string.IsNullOrEmpty(village64Path))
            {
                LoadSpritesFromSheet(village64Path, map);
            }
            else
            {
                Debug.LogError("[BuildMap1AEditor] Khong tim thay file chapter1_moc_khe_village*.png (64px) trong Assets/Sprites/Environment/Chapter1/!");
            }

            // 2. Nap bo cay thong nhon & bo cong trinh/NPC trung tam (64px)
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(PineExtrasPath) != null)
            {
                LoadSpritesFromSheet(PineExtrasPath, map);
            }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(HubExtrasPath) != null)
            {
                LoadSpritesFromSheet(HubExtrasPath, map);
            }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(GrandFountainPath) != null)
            {
                LoadSpritesFromSheet(GrandFountainPath, map);
            }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(VillageNpcsPath) != null)
            {
                LoadSpritesFromSheet(VillageNpcsPath, map);
            }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(SpiritLakePath) != null)
            {
                LoadSpritesFromSheet(SpiritLakePath, map);
            }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(SePondPath) != null)
            {
                LoadSpritesFromSheet(SePondPath, map);
            }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(CrystalRiverPath) != null)
            {
                LoadSpritesFromSheet(CrystalRiverPath, map);
            }

            // 3. Nap EnvironmentFX (chi dung cho bong tiep dat nhe, tia nang nhe, FX nuoc & VoidFog)
            foreach (string fxPath in FxSheetPaths)
            {
                LoadSpritesFromSheet(fxPath, map);
            }

            // 4. Nap bo ngoai that & noi that cat canh Lang Moc Khe
            LoadBuildingSprites(map);

            return map;
        }

        private static void EnsureVillageBuildingsSliced()
        {
            if (!AssetDatabase.IsValidFolder(BuildingsMocKheFolder)) return;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { BuildingsMocKheFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);

                if (string.Equals(fileName, "int_hearth_fire_anim", StringComparison.Ordinal))
                {
                    EnsureMultiSheetSliced(path, new List<SpriteRect>
                    {
                        new SpriteRect { name = "int_hearth_fire_0", rect = new Rect( 0f, 0f, 64f, 64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                        new SpriteRect { name = "int_hearth_fire_1", rect = new Rect(64f, 0f, 64f, 64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                    });
                    continue;
                }
                if (string.Equals(fileName, "int_v2_hearth_fire_anim", StringComparison.Ordinal))
                {
                    EnsureMultiSheetSliced(path, new List<SpriteRect>
                    {
                        new SpriteRect { name = "int_v2_hearth_fire_0", rect = new Rect(  0f, 0f, 64f, 64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                        new SpriteRect { name = "int_v2_hearth_fire_1", rect = new Rect( 64f, 0f, 64f, 64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                        new SpriteRect { name = "int_v2_hearth_fire_2", rect = new Rect(128f, 0f, 64f, 64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                        new SpriteRect { name = "int_v2_hearth_fire_3", rect = new Rect(192f, 0f, 64f, 64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                    });
                    continue;
                }
                if (string.Equals(fileName, "int_v2_cauldron_anim", StringComparison.Ordinal))
                {
                    EnsureMultiSheetSliced(path, new List<SpriteRect>
                    {
                        new SpriteRect { name = "int_v2_cauldron_0", rect = new Rect(  0f, 0f, 96f, 96f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                        new SpriteRect { name = "int_v2_cauldron_1", rect = new Rect( 96f, 0f, 96f, 96f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                        new SpriteRect { name = "int_v2_cauldron_2", rect = new Rect(192f, 0f, 96f, 96f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                        new SpriteRect { name = "int_v2_cauldron_3", rect = new Rect(288f, 0f, 96f, 96f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                    });
                    continue;
                }
                if (string.Equals(fileName, "int_v2_sconce_flame", StringComparison.Ordinal))
                {
                    EnsureMultiSheetSliced(path, new List<SpriteRect>
                    {
                        new SpriteRect { name = "int_v2_sconce_0", rect = new Rect( 0f, 0f, 32f, 32f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                        new SpriteRect { name = "int_v2_sconce_1", rect = new Rect(32f, 0f, 32f, 32f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                    });
                    continue;
                }

                bool isRoomShell = fileName.StartsWith("int_room_", StringComparison.Ordinal) ||
                                   fileName.StartsWith("int_v2_room_", StringComparison.Ordinal);
                bool isLightShaft = string.Equals(fileName, "int_v2_light_shaft", StringComparison.Ordinal);
                bool isSoftShadow = string.Equals(fileName, "int_v2_soft_shadow", StringComparison.Ordinal);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                TextureImporterSettings tis = new TextureImporterSettings();
                imp.ReadTextureSettings(tis);
                SpriteAlignment targetAlign = (isRoomShell || isSoftShadow)
                    ? SpriteAlignment.Center
                    : (isLightShaft ? SpriteAlignment.TopCenter : SpriteAlignment.BottomCenter);
                Vector2 targetPivot = (isRoomShell || isSoftShadow)
                    ? new Vector2(0.5f, 0.5f)
                    : (isLightShaft ? new Vector2(0.5f, 1.0f) : new Vector2(0.5f, 0f));
                FilterMode targetFilter = (isLightShaft || isSoftShadow) ? FilterMode.Bilinear : FilterMode.Point;

                bool dirty = imp.textureType != TextureImporterType.Sprite ||
                             imp.spriteImportMode != SpriteImportMode.Single ||
                             !Mathf.Approximately(imp.spritePixelsPerUnit, 64f) ||
                             imp.filterMode != targetFilter ||
                             imp.textureCompression != TextureImporterCompression.Uncompressed ||
                             imp.mipmapEnabled ||
                             !imp.alphaIsTransparency ||
                             imp.npotScale != TextureImporterNPOTScale.None ||
                             tis.spriteMeshType != SpriteMeshType.FullRect ||
                             tis.spriteAlignment != (int)targetAlign ||
                             (tis.spritePivot - targetPivot).sqrMagnitude > 0.0001f;

                if (!dirty) continue;

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 64f;
                imp.filterMode = targetFilter;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.maxTextureSize = 2048;

                imp.ReadTextureSettings(tis);
                tis.spriteMeshType = SpriteMeshType.FullRect;
                tis.spriteAlignment = (int)targetAlign;
                tis.spritePivot = targetPivot;
                imp.SetTextureSettings(tis);
                imp.SaveAndReimport();
            }
        }

        private static void LoadBuildingSprites(Dictionary<string, Sprite> target)
        {
            if (!AssetDatabase.IsValidFolder(BuildingsMocKheFolder)) return;
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { BuildingsMocKheFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path)) continue;
                LoadSpritesFromSheet(path, target);
            }
        }

        private static void BuildInteriorChambersAndDoors(Transform parent, Transform buildingsGroup, Transform outdoorInteractGroup)
        {
            if (parent == null) return;

            Sprite whiteSp = EnsureWhiteOverlaySprite();

            // Helper lambda to create room shell + void backdrop + 4 perimeter solid colliders + doorway exit + outdoor door
            InteriorRoomController BuildChamber(
                string roomKey, string displayTitle, string roomSpriteName, Vector3 roomCenter,
                float roomW, float roomH, float topWallCutoutUnits,
                Vector2 spawnOffsetFromCenter, Vector2 outdoorDoorWorldPos, Vector2 outdoorReturnSpawnPos,
                string enterPrompt, string exitPrompt, FootstepSurface floorSurface,
                out Transform chamberRoot, out BuildingDoorPortal outdoorPortal)
            {
                chamberRoot = CreateGroup(parent, $"Chamber_{roomKey}");
                chamberRoot.position = roomCenter;

                // Dark #0B090D void surround so camera never shows green grass or void edges at any aspect
                if (whiteSp != null)
                {
                    GameObject voidBg = new GameObject("VoidBackdrop");
                    voidBg.transform.SetParent(chamberRoot, false);
                    voidBg.transform.localPosition = Vector3.zero;
                    voidBg.transform.localScale = new Vector3(roomW + 18f, roomH + 14f, 1f);
                    SpriteRenderer vSr = voidBg.AddComponent<SpriteRenderer>();
                    vSr.sprite = whiteSp;
                    vSr.color = new Color(0.043f, 0.035f, 0.051f, 1f);
                    vSr.sortingLayerName = "Ground";
                    vSr.sortingOrder = -50;
                }

                // Cutaway floor + north wall shell
                PlaceSprite(chamberRoot, "RoomShell", roomSpriteName, roomCenter, "Ground", -5, false);

                // Solid interior wall boundaries keeping player inside room floor
                float halfW = roomW * 0.5f - 0.30f;
                float floorTop = roomH * 0.5f - topWallCutoutUnits;
                float floorBot = -roomH * 0.5f + 0.28f;
                CreateSolidBoundary(chamberRoot, "Wall_North", roomCenter + new Vector3(0f, floorTop + 0.55f, 0f), new Vector2(roomW, 1.10f));
                CreateSolidBoundary(chamberRoot, "Wall_South_L", roomCenter + new Vector3(-halfW * 0.5f - 0.55f, floorBot - 0.50f, 0f), new Vector2(halfW - 0.8f, 1.0f));
                CreateSolidBoundary(chamberRoot, "Wall_South_R", roomCenter + new Vector3(halfW * 0.5f + 0.55f, floorBot - 0.50f, 0f), new Vector2(halfW - 0.8f, 1.0f));
                CreateSolidBoundary(chamberRoot, "Wall_South_Seal", roomCenter + new Vector3(0f, floorBot - 0.92f, 0f), new Vector2(2.6f, 0.7f));
                CreateSolidBoundary(chamberRoot, "Wall_West", roomCenter + new Vector3(-halfW - 0.45f, 0f, 0f), new Vector2(0.9f, roomH));
                CreateSolidBoundary(chamberRoot, "Wall_East", roomCenter + new Vector3(halfW + 0.45f, 0f, 0f), new Vector2(0.9f, roomH));

                InteriorRoomController ctrl = chamberRoot.gameObject.AddComponent<InteriorRoomController>();
                Vector2 camMin = new Vector2(roomCenter.x - (roomW * 0.5f + 1.0f), roomCenter.y - (roomH * 0.5f + 1.0f));
                Vector2 camMax = new Vector2(roomCenter.x + (roomW * 0.5f + 1.0f), roomCenter.y + (roomH * 0.5f + 1.0f));
                ctrl.Configure(roomKey, displayTitle, floorSurface, roomCenter + (Vector3)spawnOffsetFromCenter, camMin, camMax);
                EditorUtility.SetDirty(ctrl);

                // South exit rug portal inside room (autoTriggerOnStep + [E] fallback)
                Vector3 exitRugPos = roomCenter + new Vector3(0f, floorBot + 0.25f, 0f);
                GameObject exitGo = CreateTriggerZone(chamberRoot, $"Door_Exit_{roomKey}", exitRugPos, new Vector2(1.70f, 0.90f));
                BuildingDoorPortal exitPortal = exitGo.AddComponent<BuildingDoorPortal>();
                exitPortal.ConfigureExit(ctrl, new Vector3(outdoorReturnSpawnPos.x, outdoorReturnSpawnPos.y, 0f), $"[E] {exitPrompt}");
                EditorUtility.SetDirty(exitPortal);

                // Outdoor doorway portal placed inside 07_Interactables_And_Spawns
                GameObject enterGo = CreateTriggerZone(outdoorInteractGroup != null ? outdoorInteractGroup : parent,
                    $"Door_To_{roomKey}", new Vector3(outdoorDoorWorldPos.x, outdoorDoorWorldPos.y, 0f), new Vector2(1.45f, 0.95f));
                outdoorPortal = enterGo.AddComponent<BuildingDoorPortal>();
                outdoorPortal.ConfigureEntrance(ctrl, $"[E] {enterPrompt}", null);
                EditorUtility.SetDirty(outdoorPortal);
                return ctrl;
            }

            void AttachHearthAnimAndLight(
                Transform chamberRoot, InteriorRoomController ctrl,
                string roomKey, string displayTitle, FootstepSurface floorSurface, Vector3 spawnPos,
                Vector2 camMin, Vector2 camMax, bool isGallery, Vector3[] gallerySlots,
                Vector3 hearthWorldPos, Color glowCol, float intensity = 0.88f, bool spawnForgeSparks = false)
            {
                SpriteRenderer fSr = null;
                _sprites.TryGetValue("int_v2_hearth_fire_0", out Sprite f0);
                _sprites.TryGetValue("int_v2_hearth_fire_1", out Sprite f1);
                _sprites.TryGetValue("int_v2_hearth_fire_2", out Sprite f2);
                _sprites.TryGetValue("int_v2_hearth_fire_3", out Sprite f3);
                if (f0 == null) _sprites.TryGetValue("int_hearth_fire_0", out f0);
                if (f1 == null) _sprites.TryGetValue("int_hearth_fire_1", out f1);

                if (f0 != null)
                {
                    GameObject fireGo = new GameObject("Hearth_FireAnim");
                    fireGo.transform.SetParent(chamberRoot, false);
                    fireGo.transform.position = hearthWorldPos;
                    fSr = fireGo.AddComponent<SpriteRenderer>();
                    fSr.sprite = f0;
                    fSr.sortingLayerName = "Props_High";
                    fSr.sortingOrder = 2;

                    if (f2 != null && f3 != null)
                    {
                        fireGo.AddComponent<InteriorSpriteLoopAnimator>().Configure(fSr, new[] { f0, f1, f2, f3 }, 8.5f);
                    }
                }
                ctrl.Configure(roomKey, displayTitle, floorSurface, spawnPos, camMin, camMax, isGallery, gallerySlots,
                    (f2 != null && f3 != null) ? null : fSr, f0, f1);
                EditorUtility.SetDirty(ctrl);

                GameObject lgGo = new GameObject("Hearth_PointLight2D");
                lgGo.transform.SetParent(chamberRoot, false);
                lgGo.transform.position = hearthWorldPos + new Vector3(0f, 0.35f, 0f);
                Light2D l2d = lgGo.AddComponent<Light2D>();
                l2d.lightType = Light2D.LightType.Point;
                l2d.color = glowCol;
                l2d.intensity = intensity;
                l2d.pointLightInnerRadius = 0.55f;
                l2d.pointLightOuterRadius = 5.80f;
                l2d.falloffIntensity = 0.60f;
                l2d.gameObject.AddComponent<Light2DFlicker>().Configure(0.14f, 0.24f, 6.4f, alwaysLitFire: true);

                // Cozy rising hearth embers / forge sparks (strictly StopEmittingAndClear + 9-axis TwoConstants!)
                SpawnIndoorParticleEffect(
                    chamberRoot,
                    spawnForgeSparks ? "Forge_EmberSparks_PS" : "Hearth_Embers_PS",
                    hearthWorldPos + new Vector3(0f, 0.26f, 0f),
                    new Vector3(0.55f, 0.14f, 0f),
                    spawnForgeSparks ? new Color(1.0f, 0.68f, 0.22f, 0.92f) : new Color(1.0f, 0.74f, 0.30f, 0.80f),
                    spawnForgeSparks ? new Color(1.0f, 0.34f, 0.12f, 0.0f) : new Color(0.95f, 0.42f, 0.16f, 0.0f),
                    rate: spawnForgeSparks ? 8f : 4.5f,
                    minLife: 0.75f, maxLife: 1.55f,
                    minSize: 0.05f, maxSize: 0.10f,
                    velXMin: -0.18f, velXMax: 0.18f,
                    velYMin: 0.32f, velYMax: 0.72f,
                    sortingOrder: 6);
            }

            void PlaceWindowLightShaft(Transform chamberRoot, string objName, Vector3 windowTopWorldPos, float alpha = 0.54f, bool emeraldTint = false)
            {
                if (!_sprites.TryGetValue("int_v2_light_shaft", out Sprite shaftSp) || shaftSp == null) return;
                GameObject go = new GameObject(objName);
                go.transform.SetParent(chamberRoot, false);
                go.transform.position = windowTopWorldPos;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = shaftSp;
                sr.color = emeraldTint ? new Color(0.84f, 1.0f, 0.86f, alpha) : new Color(1.0f, 0.93f, 0.72f, alpha);
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = 2;
                go.AddComponent<InteriorWindowLightBeam>().Configure(sr, alpha, emeraldTint);
            }

            void PlaceWallSconce(Transform chamberRoot, string objName, Vector3 worldPos, Color glowCol, float lightRadius = 3.1f)
            {
                _sprites.TryGetValue("int_v2_sconce_0", out Sprite s0);
                _sprites.TryGetValue("int_v2_sconce_1", out Sprite s1);
                GameObject go = new GameObject(objName);
                go.transform.SetParent(chamberRoot, false);
                go.transform.position = worldPos;
                if (s0 != null)
                {
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = s0;
                    sr.sortingLayerName = "Props_High";
                    sr.sortingOrder = 4;
                    if (s1 != null)
                        go.AddComponent<InteriorSpriteLoopAnimator>().Configure(sr, new[] { s0, s1 }, 5.5f);
                }
                Light2D l2d = go.AddComponent<Light2D>();
                l2d.lightType = Light2D.LightType.Point;
                l2d.color = glowCol;
                l2d.intensity = 0.42f;
                l2d.pointLightInnerRadius = 0.18f;
                l2d.pointLightOuterRadius = lightRadius;
                l2d.falloffIntensity = 0.68f;
                go.AddComponent<Light2DFlicker>().Configure(0.08f, 0.14f, 5.2f, alwaysLitFire: true);
            }

            void SpawnIndoorParticleEffect(
                Transform chamberRoot, string objName, Vector3 worldPos, Vector3 boxScale,
                Color colA, Color colB, float rate, float minLife, float maxLife,
                float minSize, float maxSize, float velXMin, float velXMax, float velYMin, float velYMax,
                int sortingOrder)
            {
                GameObject go = new GameObject(objName);
                go.transform.SetParent(chamberRoot, false);
                go.transform.position = worldPos;

                ParticleSystem ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.playOnAwake = true;
                main.loop = true;
                main.duration = 4.0f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.04f);
                main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
                main.startColor = new ParticleSystem.MinMaxGradient(colA);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 40;

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = rate;

                var sh = ps.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Box;
                sh.scale = boxScale;

                // STRICT GUARDRAIL: ALL 9 VelocityOverLifetime axes on TwoConstants!
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(velXMin, velXMax);
                vel.y = new ParticleSystem.MinMaxCurve(velYMin, velYMax);
                vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

                var colLife = ps.colorOverLifetime;
                colLife.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(colA, 0f), new GradientColorKey(colB, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(colA.a, 0.25f), new GradientAlphaKey(0f, 1f) });
                colLife.color = g;

                ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    psr.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
                    psr.sortingLayerName = "AtmosphereFX";
                    psr.sortingOrder = sortingOrder;
                }
            }

            // -------------------------------------------------------------------------
            // 1. BLACKSMITH INTERIOR — Lò Rèn Bram (Center X = 110, Y = 0 | 12x9u)
            //    NO stray anvil in firebox! Rich forge clutter + unobstructed window shafts!
            // -------------------------------------------------------------------------
            InteriorRoomController smithRoom = BuildChamber(
                "Blacksmith", "Lò Rèn Bram", "int_v2_room_blacksmith", new Vector3(110f, 0f, 0f),
                12f, 9f, 2.00f, new Vector2(0f, -2.75f),
                new Vector2(13.01f, 8.05f), new Vector2(13.01f, 7.10f),
                "Vào Lò Rèn Bram", "Ra ngoài Làng Mộc Khê", FootstepSurface.Stone,
                out Transform smithRoot, out BuildingDoorPortal smithOutdoorDoor);

            AttachHearthAnimAndLight(
                smithRoot, smithRoom, "Blacksmith", "Lò Rèn Bram", FootstepSurface.Stone,
                new Vector3(110f, -2.75f, 0f), new Vector2(103.0f, -5.5f), new Vector2(117.0f, 5.5f), false, null,
                new Vector3(110f, 2.48f, 0f), new Color(1.0f, 0.56f, 0.18f, 1f), 0.96f, spawnForgeSparks: true);

            // Unobstructed window light shafts (windows at X=106.75 & X=113.25)
            PlaceWindowLightShaft(smithRoot, "Forge_WinBeam_W", new Vector3(106.75f, 2.95f, 0f), 0.50f);
            PlaceWindowLightShaft(smithRoot, "Forge_WinBeam_E", new Vector3(113.25f, 2.95f, 0f), 0.50f);
            PlaceWallSconce(smithRoot, "Forge_Sconce_W", new Vector3(108.55f, 3.25f, 0f), new Color(1.0f, 0.68f, 0.28f, 1f));
            PlaceWallSconce(smithRoot, "Forge_Sconce_E", new Vector3(111.45f, 3.25f, 0f), new Color(1.0f, 0.68f, 0.28f, 1f));

            // Hero Anvil & Quench Trough Station cleanly front-right of hearth (NOT inside firepit!)
            PlaceSprite(smithRoot, "Forge_Bellows",        "int_v2_bellows_rack",    new Vector3(108.10f,  2.10f, 0f), "Y_Sorted", 0, true, new Vector2(1.05f, 0.45f), new Vector2(0f, 0.28f));
            PlaceSprite(smithRoot, "Forge_AnvilStation",   "int_v2_anvil_station",   new Vector3(112.95f,  1.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.25f, 0.55f), new Vector2(0f, 0.30f));
            PlaceSprite(smithRoot, "Forge_QuenchTrough",   "int_v2_quench_trough",   new Vector3(114.65f,  1.05f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.50f), new Vector2(0f, 0.28f));
            PlaceSprite(smithRoot, "Forge_WeaponRack_W",   "int_v2_weapon_rack",     new Vector3(105.25f,  2.20f, 0f), "Y_Sorted", 0, true, new Vector2(1.40f, 0.45f), new Vector2(0f, 0.26f));
            PlaceSprite(smithRoot, "Forge_WeaponRack_E",   "int_v2_weapon_rack",     new Vector3(114.75f,  2.20f, 0f), "Y_Sorted", 0, true, new Vector2(1.40f, 0.45f), new Vector2(0f, 0.26f));
            PlaceSprite(smithRoot, "Forge_Counter",        "int_v2_counter_forge",   new Vector3(110.00f,  0.22f, 0f), "Y_Sorted", 0, true, new Vector2(2.60f, 0.58f), new Vector2(0f, 0.30f));
            PlaceSprite(smithRoot, "Forge_Workbench_W",    "int_v2_forge_workbench", new Vector3(105.80f, -1.65f, 0f), "Y_Sorted", 0, true, new Vector2(1.90f, 0.62f), new Vector2(0f, 0.32f));
            PlaceSprite(smithRoot, "Forge_OreBins_E",      "int_v2_ore_bins",        new Vector3(114.20f, -1.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.45f, 0.52f), new Vector2(0f, 0.28f));
            PlaceSprite(smithRoot, "Forge_Crates_SW",      "int_v2_crates_barrels",  new Vector3(105.55f, -3.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.40f, 0.56f), new Vector2(0f, 0.28f));
            PlaceSprite(smithRoot, "Forge_Crates_SE",      "int_v2_crates_barrels",  new Vector3(114.45f, -3.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.40f, 0.56f), new Vector2(0f, 0.28f));
            SpawnIndoorParticleEffect(smithRoot, "Forge_DustMotes_PS", new Vector3(110f, -0.5f, 0f), new Vector3(9.5f, 5.5f, 0f),
                new Color(1.0f, 0.88f, 0.62f, 0.42f), new Color(1.0f, 0.82f, 0.50f, 0f), 4f, 2.2f, 4.2f, 0.04f, 0.07f, -0.06f, 0.08f, 0.02f, 0.09f, 5);

            GameObject bramObj = PlaceHubNpc(smithRoot, "NPC_Blacksmith", "npc_blacksmith", new Vector3(110.0f, 1.24f, 0f));
            if (bramObj != null)
            {
                Transform talkTr = bramObj.transform.Find("TalkTrigger");
                BoxCollider2D tCol = talkTr != null ? talkTr.GetComponent<BoxCollider2D>() : null;
                if (tCol != null) { tCol.size = new Vector2(2.45f, 2.45f); tCol.offset = new Vector2(0f, 0.25f); }
                smithOutdoorDoor.ConfigureEntrance(smithRoom, "[E] Vào Lò Rèn Bram", bramObj.GetComponent<VillageNpcInteractable>(), 2.15f);
                EditorUtility.SetDirty(smithOutdoorDoor);
            }

            // -------------------------------------------------------------------------
            // 2. APOTHECARY INTERIOR — Dược Phòng Lyra (Center X = 145, Y = 0 | 12x9u)
            //    4-frame bubbling emerald cauldron + shelves away from sunlit windows!
            // -------------------------------------------------------------------------
            InteriorRoomController apothRoom = BuildChamber(
                "Apothecary", "Dược Phòng Lyra", "int_v2_room_apothecary", new Vector3(145f, 0f, 0f),
                12f, 9f, 2.00f, new Vector2(0f, -2.75f),
                new Vector2(-13.80f, 2.25f), new Vector2(-13.80f, 1.35f),
                "Vào Dược Phòng Lyra", "Ra ngoài Làng Mộc Khê", FootstepSurface.Wood,
                out Transform apothRoot, out BuildingDoorPortal apothOutdoorDoor);

            // Unobstructed emerald-warm window shafts (windows at X=142.06 & X=147.94)
            PlaceWindowLightShaft(apothRoot, "Apoth_WinBeam_W", new Vector3(142.06f, 2.95f, 0f), 0.54f, emeraldTint: true);
            PlaceWindowLightShaft(apothRoot, "Apoth_WinBeam_E", new Vector3(147.94f, 2.95f, 0f), 0.54f, emeraldTint: true);

            // Shelves strictly positioned clear of both windows!
            PlaceSprite(apothRoot, "Apoth_Shelf_W",        "int_v2_apoth_shelf",     new Vector3(140.25f,  2.35f, 0f), "Y_Sorted", 0, true, new Vector2(1.48f, 0.48f), new Vector2(0f, 0.26f));
            PlaceSprite(apothRoot, "Apoth_Shelf_C",        "int_v2_apoth_shelf",     new Vector3(145.00f,  2.35f, 0f), "Y_Sorted", 0, true, new Vector2(1.48f, 0.48f), new Vector2(0f, 0.26f));
            PlaceSprite(apothRoot, "Apoth_Shelf_E",        "int_v2_apoth_shelf",     new Vector3(149.75f,  2.35f, 0f), "Y_Sorted", 0, true, new Vector2(1.48f, 0.48f), new Vector2(0f, 0.26f));
            PlaceSprite(apothRoot, "Apoth_HangingHerbs_L", "int_v2_hanging_herbs",   new Vector3(143.55f,  3.45f, 0f), "Props_High", 5, false);
            PlaceSprite(apothRoot, "Apoth_HangingHerbs_R", "int_v2_hanging_herbs",   new Vector3(146.45f,  3.45f, 0f), "Props_High", 5, false);
            PlaceSprite(apothRoot, "Apoth_Counter",        "int_v2_counter_apoth",   new Vector3(145.90f,  0.22f, 0f), "Y_Sorted", 0, true, new Vector2(2.60f, 0.58f), new Vector2(0f, 0.30f));

            // 4-frame animated bubbling emerald cauldron + mint steam motes + soft emerald PointLight2D!
            GameObject cauldronGo = PlaceSprite(apothRoot, "Apoth_Cauldron", "int_v2_cauldron_0",
                new Vector3(141.45f, 0.20f, 0f), "Y_Sorted", 0, true, new Vector2(1.18f, 0.56f), new Vector2(0f, 0.30f));
            if (cauldronGo != null)
            {
                SpriteRenderer cSr = cauldronGo.GetComponent<SpriteRenderer>();
                _sprites.TryGetValue("int_v2_cauldron_0", out Sprite c0);
                _sprites.TryGetValue("int_v2_cauldron_1", out Sprite c1);
                _sprites.TryGetValue("int_v2_cauldron_2", out Sprite c2);
                _sprites.TryGetValue("int_v2_cauldron_3", out Sprite c3);
                if (cSr != null && c0 != null && c1 != null && c2 != null && c3 != null)
                    cauldronGo.AddComponent<InteriorSpriteLoopAnimator>().Configure(cSr, new[] { c0, c1, c2, c3 }, 6.0f);

                GameObject cLightGo = new GameObject("Cauldron_PointLight2D");
                cLightGo.transform.SetParent(cauldronGo.transform, false);
                cLightGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                Light2D cl = cLightGo.AddComponent<Light2D>();
                cl.lightType = Light2D.LightType.Point;
                cl.color = new Color(0.42f, 0.96f, 0.72f, 1f);
                cl.intensity = 0.92f;
                cl.pointLightInnerRadius = 0.38f;
                cl.pointLightOuterRadius = 4.90f;
                cl.gameObject.AddComponent<Light2DFlicker>().Configure(0.10f, 0.20f, 4.4f, alwaysLitFire: true);

                SpawnIndoorParticleEffect(apothRoot, "Cauldron_Steam_PS", new Vector3(141.45f, 0.98f, 0f), new Vector3(0.46f, 0.12f, 0f),
                    new Color(0.56f, 1.0f, 0.78f, 0.68f), new Color(0.84f, 1.0f, 0.92f, 0f), 6.5f, 0.9f, 1.8f, 0.08f, 0.15f, -0.10f, 0.10f, 0.25f, 0.52f, 6);
            }

            PlaceSprite(apothRoot, "Apoth_HerbTable_SW",   "int_v2_herb_table",      new Vector3(141.35f, -2.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.90f, 0.62f), new Vector2(0f, 0.32f));
            PlaceSprite(apothRoot, "Apoth_Crates_SE",      "int_v2_crates_barrels",  new Vector3(149.45f, -3.15f, 0f), "Y_Sorted", 0, true, new Vector2(1.40f, 0.54f), new Vector2(0f, 0.28f));
            PlaceSprite(apothRoot, "Apoth_Fern_E",         "int_v2_potted_fern",     new Vector3(149.75f, -0.75f, 0f), "Y_Sorted", 0, true, new Vector2(0.56f, 0.34f), new Vector2(0f, 0.20f));
            PlaceSprite(apothRoot, "Apoth_Fern_DoorW",     "int_v2_potted_fern",     new Vector3(143.35f, -3.85f, 0f), "Y_Sorted", 0, true, new Vector2(0.56f, 0.34f), new Vector2(0f, 0.20f));
            PlaceSprite(apothRoot, "Apoth_Fern_DoorE",     "int_v2_potted_fern",     new Vector3(146.65f, -3.85f, 0f), "Y_Sorted", 0, true, new Vector2(0.56f, 0.34f), new Vector2(0f, 0.20f));
            SpawnIndoorParticleEffect(apothRoot, "Apoth_PollenMotes_PS", new Vector3(145f, -0.5f, 0f), new Vector3(9.5f, 5.5f, 0f),
                new Color(0.76f, 1.0f, 0.78f, 0.48f), new Color(1.0f, 0.94f, 0.68f, 0f), 4.5f, 2.5f, 4.5f, 0.04f, 0.07f, -0.07f, 0.07f, 0.02f, 0.09f, 5);

            GameObject lyraObj = PlaceHubNpc(apothRoot, "NPC_Alchemist", "npc_alchemist", new Vector3(145.9f, 1.24f, 0f));
            if (lyraObj != null)
            {
                Transform talkTr = lyraObj.transform.Find("TalkTrigger");
                BoxCollider2D tCol = talkTr != null ? talkTr.GetComponent<BoxCollider2D>() : null;
                if (tCol != null) { tCol.size = new Vector2(2.45f, 2.45f); tCol.offset = new Vector2(0f, 0.25f); }
                apothOutdoorDoor.ConfigureEntrance(apothRoom, "[E] Vào Dược Phòng Lyra", lyraObj.GetComponent<VillageNpcInteractable>(), 2.15f);
                EditorUtility.SetDirty(apothOutdoorDoor);
            }

            // -------------------------------------------------------------------------
            // 3. TAVERN / INN INTERIOR — Quán Trọ Oak & Hearth (Center X = 180, Y = 0 | 15x10u)
            //    FIXED: ZERO window light from bookshelf! Cozy SE partitioned Guest-Room Nook!
            // -------------------------------------------------------------------------
            InteriorRoomController innRoom = BuildChamber(
                "Inn", "Quán Trọ Oak & Hearth", "int_v2_room_inn", new Vector3(180f, 0f, 0f),
                15f, 10f, 2.00f, new Vector2(0f, -3.20f),
                new Vector2(7.25f, 5.80f), new Vector2(7.25f, 4.88f),
                "Vào Quán Trọ Oak & Hearth", "Ra ngoài Làng Mộc Khê", FootstepSurface.Wood,
                out Transform innRoot, out BuildingDoorPortal innOutdoorDoor);

            AttachHearthAnimAndLight(
                innRoot, innRoom, "Inn", "Quán Trọ Oak & Hearth", FootstepSurface.Wood,
                new Vector3(180f, -3.20f, 0f), new Vector2(171.5f, -6.0f), new Vector2(188.5f, 6.0f), false, null,
                new Vector3(175.25f, 2.98f, 0f), new Color(1.0f, 0.66f, 0.26f, 1f), 0.94f);

            // Strictly unobstructed windows at X=178.06 and X=184.94! (Drinks shelf sits cleanly between at X=181.65!)
            PlaceWindowLightShaft(innRoot, "Inn_WinBeam_W", new Vector3(178.06f, 3.45f, 0f), 0.56f);
            PlaceWindowLightShaft(innRoot, "Inn_WinBeam_E", new Vector3(184.94f, 3.45f, 0f), 0.56f);
            PlaceWallSconce(innRoot, "Inn_Sconce_W", new Vector3(173.45f, 3.70f, 0f), new Color(1.0f, 0.72f, 0.32f, 1f));
            PlaceWallSconce(innRoot, "Inn_Sconce_C", new Vector3(179.95f, 3.70f, 0f), new Color(1.0f, 0.72f, 0.32f, 1f));

            // Bar Counter (Maren at 182.2, 1.70) + Back-Bar Drinks Shelf (strictly between windows!) + 2F Staircase
            PlaceSprite(innRoot, "Inn_BarDrinksShelf",  "int_v2_bar_drinks_shelf", new Vector3(181.65f,  2.80f, 0f), "Y_Sorted", 0, true, new Vector2(1.90f, 0.48f), new Vector2(0f, 0.26f));
            PlaceSprite(innRoot, "Inn_BarCounter",      "int_v2_counter_bar",      new Vector3(182.20f,  0.65f, 0f), "Y_Sorted", 0, true, new Vector2(3.10f, 0.60f), new Vector2(0f, 0.30f));
            PlaceSprite(innRoot, "Inn_Staircase_2F",    "int_v2_staircase_2f",     new Vector3(186.30f,  2.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.30f, 1.55f), new Vector2(0f, 0.85f));

            // Lively Dining Hall: 3 rich tables w/ chairs, mugs, stew, candles + stacked ale kegs!
            PlaceSprite(innRoot, "Inn_AleKegs_W",       "int_v2_tavern_kegs",      new Vector3(173.85f,  0.15f, 0f), "Y_Sorted", 0, true, new Vector2(1.65f, 0.56f), new Vector2(0f, 0.28f));
            PlaceSprite(innRoot, "Inn_Dining_W",        "int_v2_tavern_table_full",new Vector3(175.35f, -1.95f, 0f), "Y_Sorted", 0, true, new Vector2(2.15f, 0.72f), new Vector2(0f, 0.38f));
            PlaceSprite(innRoot, "Inn_Dining_C",        "int_v2_tavern_table_full",new Vector3(179.85f, -1.55f, 0f), "Y_Sorted", 0, true, new Vector2(2.15f, 0.72f), new Vector2(0f, 0.38f));
            PlaceSprite(innRoot, "Inn_Dining_SW",       "int_v2_tavern_table_full",new Vector3(175.40f, -4.05f, 0f), "Y_Sorted", 0, true, new Vector2(2.15f, 0.72f), new Vector2(0f, 0.38f));
            PlaceSprite(innRoot, "Inn_Fern_DoorW",      "int_v2_potted_fern",      new Vector3(178.15f, -4.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.56f, 0.34f), new Vector2(0f, 0.20f));

            // Cozy SE Guest-Room Nook separated cleanly by timber privacy partition (bed NEVER wedged behind counter!)
            PlaceSprite(innRoot, "Inn_Partition_N",     "int_v2_timber_partition", new Vector3(183.15f, -2.00f, 0f), "Y_Sorted", 0, true, new Vector2(0.32f, 1.35f), new Vector2(0f, 0.65f));
            PlaceSprite(innRoot, "Inn_Partition_S",     "int_v2_timber_partition", new Vector3(183.15f, -4.05f, 0f), "Y_Sorted", 0, true, new Vector2(0.32f, 1.35f), new Vector2(0f, 0.65f));
            PlaceSprite(innRoot, "Inn_GuestBed_SE",     "int_v2_guest_bed",        new Vector3(185.75f, -3.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.55f, 1.35f), new Vector2(0f, 0.68f));
            PlaceSprite(innRoot, "Inn_GuestFern_SE",    "int_v2_potted_fern",      new Vector3(186.35f, -1.25f, 0f), "Y_Sorted", 0, true, new Vector2(0.56f, 0.34f), new Vector2(0f, 0.20f));
            PlaceWallSconce(innRoot, "Inn_GuestCandleGlow", new Vector3(186.35f, -2.65f, 0f), new Color(1.0f, 0.78f, 0.38f, 1f), lightRadius: 2.8f);
            SpawnIndoorParticleEffect(innRoot, "Inn_DustMotes_PS", new Vector3(180f, -0.5f, 0f), new Vector3(12f, 6.5f, 0f),
                new Color(1.0f, 0.92f, 0.68f, 0.44f), new Color(1.0f, 0.85f, 0.56f, 0f), 5f, 2.4f, 4.4f, 0.04f, 0.07f, -0.06f, 0.08f, 0.02f, 0.08f, 5);

            GameObject marenObj = PlaceHubNpc(innRoot, "NPC_Innkeeper", "npc_innkeeper", new Vector3(182.2f, 1.70f, 0f));
            if (marenObj != null)
            {
                Transform talkTr = marenObj.transform.Find("TalkTrigger");
                BoxCollider2D tCol = talkTr != null ? talkTr.GetComponent<BoxCollider2D>() : null;
                if (tCol != null) { tCol.size = new Vector2(2.45f, 2.45f); tCol.offset = new Vector2(0f, 0.25f); }
                innOutdoorDoor.ConfigureEntrance(innRoom, "[E] Vào Quán Trọ Oak & Hearth", marenObj.GetComponent<VillageNpcInteractable>(), 2.40f);
                EditorUtility.SetDirty(innOutdoorDoor);
            }

            // -------------------------------------------------------------------------
            // 4. ELDER HALL & ANCIENT LIBRARY (Center X = 215, Y = 0 | 16x11u)
            //    Grand 2-zone hall + velvet artifact exhibition tables + unobstructed windows!
            // -------------------------------------------------------------------------
            InteriorRoomController elderRoom = BuildChamber(
                "ElderHall", "Sảnh Trưởng Làng Elen", "int_v2_room_elder_hall", new Vector3(215f, 0f, 0f),
                16f, 11f, 2.00f, new Vector2(0f, -3.65f),
                new Vector2(-7.25f, 5.80f), new Vector2(-7.25f, 4.88f),
                "Vào Sảnh Trưởng Làng Elen", "Ra ngoài Làng Mộc Khê", FootstepSurface.Wood,
                out Transform elderRoot, out BuildingDoorPortal elderOutdoorDoor);

            // 6 artifact cushions centered directly on the 2 royal-velvet museum display tables!
            Vector3[] elderGallerySlots =
            {
                new Vector3(209.60f,  1.60f, 0f),
                new Vector3(210.20f,  1.60f, 0f),
                new Vector3(210.80f,  1.60f, 0f),
                new Vector3(209.60f, -0.95f, 0f),
                new Vector3(210.20f, -0.95f, 0f),
                new Vector3(210.80f, -0.95f, 0f),
            };

            AttachHearthAnimAndLight(
                elderRoot, elderRoom, "ElderHall", "Sảnh Trưởng Làng Elen", FootstepSurface.Wood,
                new Vector3(215f, -3.65f, 0f), new Vector2(206.0f, -6.5f), new Vector2(224.0f, 6.5f), true, elderGallerySlots,
                new Vector3(220.50f, 3.48f, 0f), new Color(1.0f, 0.72f, 0.32f, 1f), 0.92f);

            // Tall sunlit unobstructed windows at X=213.72 and X=217.50!
            PlaceWindowLightShaft(elderRoot, "Elder_WinBeam_W", new Vector3(213.72f, 3.95f, 0f), 0.56f);
            PlaceWindowLightShaft(elderRoot, "Elder_WinBeam_E", new Vector3(217.50f, 3.95f, 0f), 0.56f);
            PlaceWallSconce(elderRoot, "Elder_Sconce_W", new Vector3(215.65f, 4.10f, 0f), new Color(1.0f, 0.78f, 0.38f, 1f));
            PlaceWallSconce(elderRoot, "Elder_Sconce_E", new Vector3(219.05f, 4.10f, 0f), new Color(1.0f, 0.78f, 0.38f, 1f));

            // Floor-to-ceiling Mahogany Library Shelves strictly west of left window (X=208.5..212.1)
            PlaceSprite(elderRoot, "Elder_Bookshelf_1", "int_v2_library_shelf", new Vector3(208.55f, 3.30f, 0f), "Y_Sorted", 0, true, new Vector2(1.48f, 0.48f), new Vector2(0f, 0.26f));
            PlaceSprite(elderRoot, "Elder_Bookshelf_2", "int_v2_library_shelf", new Vector3(210.35f, 3.30f, 0f), "Y_Sorted", 0, true, new Vector2(1.48f, 0.48f), new Vector2(0f, 0.26f));
            PlaceSprite(elderRoot, "Elder_Bookshelf_3", "int_v2_library_shelf", new Vector3(212.15f, 3.30f, 0f), "Y_Sorted", 0, true, new Vector2(1.48f, 0.48f), new Vector2(0f, 0.26f));

            // Royal-velvet Museum Exhibition Tables showcasing discovered Lore Scrolls & Relics!
            PlaceSprite(elderRoot, "Elder_DisplayTable_North", "int_v2_display_table_velvet", new Vector3(210.20f,  0.90f, 0f), "Y_Sorted", 0, true, new Vector2(2.15f, 0.68f), new Vector2(0f, 0.34f));
            PlaceSprite(elderRoot, "Elder_DisplayTable_South", "int_v2_display_table_velvet", new Vector3(210.20f, -1.65f, 0f), "Y_Sorted", 0, true, new Vector2(2.15f, 0.68f), new Vector2(0f, 0.34f));
            PlaceSprite(elderRoot, "Elder_StudyTable_SW",      "int_v2_herb_table",           new Vector3(209.15f, -4.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.90f, 0.62f), new Vector2(0f, 0.32f));

            // East Council Lectern & Desk (Elder Elen at 219.20, 1.68) + Side Library + Potted Palms/Ferns
            PlaceSprite(elderRoot, "Elder_Counter",            "int_v2_counter_elder",        new Vector3(219.20f,  0.65f, 0f), "Y_Sorted", 0, true, new Vector2(2.60f, 0.58f), new Vector2(0f, 0.30f));
            PlaceSprite(elderRoot, "Elder_Bookshelf_SE",       "int_v2_library_shelf",        new Vector3(221.35f, -2.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.48f, 0.48f), new Vector2(0f, 0.26f));
            PlaceSprite(elderRoot, "Elder_Fern_DoorW",         "int_v2_potted_fern",          new Vector3(212.85f, -4.65f, 0f), "Y_Sorted", 0, true, new Vector2(0.56f, 0.34f), new Vector2(0f, 0.20f));
            PlaceSprite(elderRoot, "Elder_Fern_DoorE",         "int_v2_potted_fern",          new Vector3(217.15f, -4.65f, 0f), "Y_Sorted", 0, true, new Vector2(0.56f, 0.34f), new Vector2(0f, 0.20f));
            PlaceSprite(elderRoot, "Elder_Fern_NW",            "int_v2_potted_fern",          new Vector3(208.05f,  1.25f, 0f), "Y_Sorted", 0, true, new Vector2(0.56f, 0.34f), new Vector2(0f, 0.20f));
            PlaceSprite(elderRoot, "Elder_Fern_NE",            "int_v2_potted_fern",          new Vector3(221.85f,  1.25f, 0f), "Y_Sorted", 0, true, new Vector2(0.56f, 0.34f), new Vector2(0f, 0.20f));
            SpawnIndoorParticleEffect(elderRoot, "Elder_DustMotes_PS", new Vector3(215f, -0.5f, 0f), new Vector3(13f, 7.2f, 0f),
                new Color(1.0f, 0.94f, 0.72f, 0.46f), new Color(0.95f, 0.86f, 0.56f, 0f), 5.5f, 2.5f, 4.6f, 0.04f, 0.07f, -0.05f, 0.06f, 0.02f, 0.08f, 5);

            GameObject elenObj = PlaceHubNpc(elderRoot, "NPC_ElderElen", "npc_elder_elen", new Vector3(219.2f, 1.68f, 0f));
            if (elenObj != null)
            {
                Transform talkTr = elenObj.transform.Find("TalkTrigger");
                BoxCollider2D tCol = talkTr != null ? talkTr.GetComponent<BoxCollider2D>() : null;
                if (tCol != null) { tCol.size = new Vector2(2.45f, 2.45f); tCol.offset = new Vector2(0f, 0.25f); }
                elderOutdoorDoor.ConfigureEntrance(elderRoom, "[E] Vào Sảnh Trưởng Làng Elen", elenObj.GetComponent<VillageNpcInteractable>(), 2.40f);
                EditorUtility.SetDirty(elderOutdoorDoor);
            }

            // -------------------------------------------------------------------------
            // 5. LOCKED-DOOR INTERACTABLES ON ALL 7 NON-ENTERABLE VILLAGE BUILDINGS
            // -------------------------------------------------------------------------
            Transform lockedDoorParent = outdoorInteractGroup != null ? outdoorInteractGroup : parent;
            (string name, Vector2 pos, string msg)[] lockedDoors =
            {
                ("LockedDoor_House_Tudor_NW",  new Vector2(-13.00f,   8.20f), "Cửa đã khóa — chủ nhà đang đi vắng."),
                ("LockedDoor_WizardTower_W",   new Vector2(-17.45f,   6.65f), "Tháp Pháp Sư đang đóng kín — không có tiếng hồi đáp."),
                ("LockedDoor_Windmill_SW",     new Vector2(-17.85f,  -6.05f), "Cửa Cối Xay Gió đang khóa chốt bảo trì."),
                ("LockedDoor_House_Thatch_SW", new Vector2(-11.10f,  -5.85f), "Cửa đã khóa — chủ nhà đang ra đồng làm việc."),
                ("LockedDoor_House_Dormer_SW", new Vector2(-14.15f, -10.75f), "Cửa đã khóa — bên trong yên ắng không một tiếng động."),
                ("LockedDoor_House_Cottage_SE",new Vector2(  9.65f,  -5.85f), "Cửa đã khóa — chủ nhà đang đi vắng."),
                ("LockedDoor_Barn_Red_SE",     new Vector2( 16.25f,  -5.85f), "Kho nông cụ và thóc lúa đang khóa kín."),
            };
            for (int i = 0; i < lockedDoors.Length; i++)
            {
                GameObject ldGo = CreateTriggerZone(lockedDoorParent, lockedDoors[i].name,
                    new Vector3(lockedDoors[i].pos.x, lockedDoors[i].pos.y, 0f), new Vector2(1.45f, 1.00f));
                LockedDoorInteractable ld = ldGo.AddComponent<LockedDoorInteractable>();
                ld.Configure(lockedDoors[i].msg, "[E] Cửa bị khóa", 1.55f, 0.95f);
                EditorUtility.SetDirty(ld);
            }
        }

        private static void EnsurePineExtrasSliced()
        {
            EnsureMultiSheetSliced(PineExtrasPath, new List<SpriteRect>
            {
                new SpriteRect { name = "tree_pine_wide_3x3",    rect = new Rect(  0f, 0f, 192f, 192f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "tree_pine_narrow_2x3",  rect = new Rect(192f, 0f, 128f, 192f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "tree_pine_sapling_1x2", rect = new Rect(320f, 0f,  64f, 128f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) }
            });
        }

        private static void EnsureHubExtrasSliced()
        {
            EnsureMultiSheetSliced(HubExtrasPath, new List<SpriteRect>
            {
                new SpriteRect { name = "guild_hall_medieval_4x4",  rect = new Rect(  0f, 320f, 256f, 256f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "tavern_inn_4x4",           rect = new Rect(256f, 320f, 256f, 256f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "wizard_tower_3x4",         rect = new Rect(512f, 320f, 192f, 256f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "windmill_tower_3x4",       rect = new Rect(704f, 320f, 192f, 256f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "watchtower_wood_2x3",      rect = new Rect(896f, 384f, 128f, 192f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "blacksmith_forge_4x3",     rect = new Rect(  0f, 128f, 256f, 192f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "apothecary_shop_3x3",      rect = new Rect(256f, 128f, 192f, 192f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "village_gate_wood_3x3",    rect = new Rect(448f, 128f, 192f, 192f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "fountain_plaza_stone_2x2", rect = new Rect(640f, 192f, 128f, 128f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "guild_quest_board_2x2",    rect = new Rect(768f, 192f, 128f, 128f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "wood_pier_dock_2x2",       rect = new Rect(896f, 192f, 128f, 128f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "stall_apothecary_2x2",     rect = new Rect(  0f,   0f, 128f, 128f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "stall_armory_2x2",         rect = new Rect(128f,   0f, 128f, 128f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "tavern_table_set_2x1",     rect = new Rect(256f,  64f, 128f,  64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "flowerbed_stone_2x1",      rect = new Rect(384f,  64f, 128f,  64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "forge_hearth_flame_1x1",   rect = new Rect(512f,  64f,  64f,  64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
            });
        }

        private static void EnsureGrandFountainSliced()
        {
            EnsureMultiSheetSliced(GrandFountainPath, new List<SpriteRect>
            {
                new SpriteRect { name = "fountain_plaza_grand_4x4", rect = new Rect(0f, 0f, 256f, 256f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
            });
        }

        private static void EnsureVillageNpcsSliced()
        {
            string[] names =
            {
                "npc_elder_elen", "npc_blacksmith", "npc_innkeeper", "npc_merchant", "npc_alchemist",
                "npc_guard_captain", "npc_guard_east", "npc_ranger_scout", "npc_farmer", "npc_villager"
            };
            List<SpriteRect> rects = new List<SpriteRect>(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                rects.Add(new SpriteRect
                {
                    name = names[i],
                    rect = new Rect(i * 64f, 0f, 64f, 64f),
                    alignment = SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, 0f)
                });
            }
            EnsureMultiSheetSliced(VillageNpcsPath, rects);
        }

        private static void EnsureSpiritLakeSliced()
        {
            EnsureMultiSheetSliced(SpiritLakePath, new List<SpriteRect>
            {
                new SpriteRect { name = "spirit_lake_bed_11x7",  rect = new Rect(  0f, 128f, 704f, 448f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "spirit_lake_mask_11x7", rect = new Rect(704f, 128f, 704f, 448f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "lake_seaweed_tall",     rect = new Rect(  0f,  64f,  64f,  64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0.0f) },
                new SpriteRect { name = "lake_seaweed_short",    rect = new Rect( 64f,  64f,  64f,  64f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0.0f) },
                new SpriteRect { name = "lake_pebble_cluster",   rect = new Rect(128f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "lake_submerged_rock",   rect = new Rect(192f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "lake_lilypad_big",      rect = new Rect(256f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "lake_lilypad_lotus",    rect = new Rect(320f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "fish_koi_orange_0",     rect = new Rect(384f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "fish_koi_orange_1",     rect = new Rect(448f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "fish_koi_gold_0",       rect = new Rect(512f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "fish_koi_gold_1",       rect = new Rect(576f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "fish_minnow_silver_0",  rect = new Rect(640f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "fish_minnow_silver_1",  rect = new Rect(704f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "lake_fish_shadow",      rect = new Rect(768f,  64f,  64f,  64f), alignment = SpriteAlignment.Center,       pivot = new Vector2(0.5f, 0.5f) },
            });
        }

        private static void EnsureSePondSliced()
        {
            EnsureMultiSheetSliced(SePondPath, new List<SpriteRect>
            {
                new SpriteRect { name = "spirit_pond_se_bed_5x4",  rect = new Rect(  0f, 0f, 320f, 256f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "spirit_pond_se_mask_5x4", rect = new Rect(320f, 0f, 320f, 256f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
            });
        }

        private static void EnsureCrystalRiverSliced()
        {
            EnsureMultiSheetSliced(CrystalRiverPath, new List<SpriteRect>
            {
                // Row 0 (Unity y = 320): 6 Crystal River Bed tiles (64x64)
                new SpriteRect { name = "criver_bed_h_0",       rect = new Rect(  0f, 320f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "criver_bed_h_1",       rect = new Rect( 64f, 320f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "criver_bed_v_0",       rect = new Rect(128f, 320f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "criver_bed_v_1",       rect = new Rect(192f, 320f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "criver_bed_t_south",   rect = new Rect(256f, 320f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "criver_bed_t_west_ns", rect = new Rect(320f, 320f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                // Row 1 (Unity y = 256): 6 Matching Crystal River Depth/Foam Masks (64x64)
                new SpriteRect { name = "criver_mask_h_0",       rect = new Rect(  0f, 256f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "criver_mask_h_1",       rect = new Rect( 64f, 256f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "criver_mask_v_0",       rect = new Rect(128f, 256f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "criver_mask_v_1",       rect = new Rect(192f, 256f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "criver_mask_t_south",   rect = new Rect(256f, 256f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "criver_mask_t_west_ns", rect = new Rect(320f, 256f,  64f,  64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                // Row 3-5 (Unity y = 0): 3 Crystal Waterfalls
                new SpriteRect { name = "waterfall_cliff_west_crystal_3x3",    rect = new Rect(  0f, 0f, 192f, 192f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "waterfall_river_cascade_crystal_2x3", rect = new Rect(192f, 0f, 128f, 192f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "waterfall_pond_step_crystal_2x2",     rect = new Rect(320f, 0f, 128f, 128f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
            });
        }

        private static void BuildSeCrystalPond(Transform parent)
        {
            Vector3 pondCenter = new Vector3(23.5f, -15.0f, 0f);
            GameObject pondRoot = new GameObject("SpiritLake_SE_Crystal");
            pondRoot.transform.SetParent(parent, false);
            pondRoot.transform.position = pondCenter;

            // 1. Exact 32-pt PolygonCollider2D + seamless north/south stream collars
            PolygonCollider2D poly = pondRoot.AddComponent<PolygonCollider2D>();
            poly.isTrigger = false;
            poly.points = new Vector2[]
            {
                new Vector2( 1.837f,  0.000f), new Vector2( 1.833f,  0.365f), new Vector2( 1.755f,  0.727f),
                new Vector2( 1.528f,  1.021f), new Vector2( 1.189f,  1.189f), new Vector2( 0.847f,  1.268f),
                new Vector2( 0.560f,  1.351f), new Vector2( 0.346f,  1.741f), new Vector2( 0.000f,  2.000f),
                new Vector2(-0.346f,  1.741f), new Vector2(-0.572f,  1.380f), new Vector2(-0.830f,  1.242f),
                new Vector2(-1.145f,  1.145f), new Vector2(-1.502f,  1.003f), new Vector2(-1.871f,  0.775f),
                new Vector2(-2.078f,  0.413f), new Vector2(-2.087f,  0.000f), new Vector2(-1.925f, -0.383f),
                new Vector2(-1.611f, -0.667f), new Vector2(-1.294f, -0.865f), new Vector2(-1.056f, -1.056f),
                new Vector2(-0.813f, -1.216f), new Vector2(-0.572f, -1.380f), new Vector2(-0.340f, -1.710f),
                new Vector2( 0.000f, -1.969f), new Vector2( 0.340f, -1.710f), new Vector2( 0.584f, -1.409f),
                new Vector2( 0.899f, -1.346f), new Vector2( 1.211f, -1.211f), new Vector2( 1.476f, -0.986f),
                new Vector2( 1.640f, -0.679f), new Vector2( 1.772f, -0.352f),
            };
            BoxCollider2D neckN = pondRoot.AddComponent<BoxCollider2D>();
            neckN.isTrigger = false;
            neckN.size = new Vector2(0.76f, 0.85f);
            neckN.offset = new Vector2(0f, 1.95f);

            BoxCollider2D neckS = pondRoot.AddComponent<BoxCollider2D>();
            neckS.isTrigger = false;
            neckS.size = new Vector2(0.76f, 0.85f);
            neckS.offset = new Vector2(0f, -1.95f);

            // 2. Materials (shares exact Crystal Lake palette + dedicated SE moon center!)
            Material matSurface = GetOrCreateWaterCustomMaterial("Mat_CrystalLakeSurface_SE", "ThungLungVanMoc/2D/CrystalLakeSurface");
            if (matSurface != null)
            {
                matSurface.SetColor("_ShallowColor", new Color(0.24f, 0.78f, 0.88f, 1f));
                matSurface.SetColor("_DeepColor", new Color(0.10f, 0.48f, 0.72f, 1f));
                matSurface.SetFloat("_ShallowAlpha", 0.31f);
                matSurface.SetFloat("_DeepAlpha", 0.47f);
                matSurface.SetFloat("_FlowSpeed", 0.62f);
                matSurface.SetVector("_FlowDir", Vector4.zero);
                matSurface.SetFloat("_PixelScale", 32.0f);
                matSurface.SetFloat("_CausticStrength", 0.36f);
                matSurface.SetFloat("_FoamStrength", 0.60f);
                matSurface.SetFloat("_ShimmerStrength", 0.54f);
                matSurface.SetFloat("_NightAmount", 0f);
                matSurface.SetFloat("_EnableMoonDisc", 1f);
                matSurface.SetVector("_MoonCenter", new Vector4(pondCenter.x - 0.15f, pondCenter.y + 0.30f, 0f, 0f));
                matSurface.SetFloat("_MoonRadius", 0.54f);
                matSurface.SetFloat("_MoonlightStrength", 1.15f);
                EditorUtility.SetDirty(matSurface);
            }
            Material matRefl = GetOrCreateWaterCustomMaterial("Mat_WaterReflection_Map1A", "ThungLungVanMoc/2D/WaterReflection");
            Material matSeaweed = GetOrCreateWaterCustomMaterial("Mat_LakeSeaweed_Map1A", "ThungLungVanMoc/2D/LakeUnderwaterSway");

            // 3. Layer 0: Bed
            GameObject bedGo = PlaceSprite(pondRoot.transform, "SpiritPondSE_Bed", "spirit_pond_se_bed_5x4",
                pondCenter, "Water", 0, false);
            SpriteRenderer bedSr = bedGo != null ? bedGo.GetComponent<SpriteRenderer>() : null;

            // 4. SpriteMask strictly clipping SE pond reflections
            if (_sprites.TryGetValue("spirit_pond_se_mask_5x4", out Sprite maskSp) && maskSp != null)
            {
                GameObject maskGo = new GameObject("SpiritPondSE_Mask");
                maskGo.transform.SetParent(pondRoot.transform, false);
                maskGo.transform.localPosition = Vector3.zero;
                SpriteMask sm = maskGo.AddComponent<SpriteMask>();
                sm.sprite = maskSp;
                sm.alphaCutoff = 0.25f;
                sm.isCustomRangeActive = true;
                sm.backSortingLayerID = SortingLayer.NameToID("Water");
                sm.backSortingOrder = 0;
                sm.frontSortingLayerID = SortingLayer.NameToID("Water");
                sm.frontSortingOrder = 4;
            }

            // 5. Layer 1: Swaying Seaweeds & Submerged Pebbles
            Transform details = CreateGroup(pondRoot.transform, "Underwater_BedDetails");
            (float lx, float ly, string sp, float sc)[] weeds =
            {
                (-1.05f,  0.20f, "lake_seaweed_short", 0.88f),
                ( 0.85f,  0.45f, "lake_seaweed_tall",  0.84f),
                (-0.55f, -0.75f, "lake_seaweed_short", 0.90f),
                ( 0.95f, -0.45f, "lake_seaweed_short", 0.82f),
            };
            for (int i = 0; i < weeds.Length; i++)
            {
                GameObject sw = PlaceSprite(details, $"PondSE_Seaweed_{i}", weeds[i].sp,
                    pondCenter + new Vector3(weeds[i].lx, weeds[i].ly, 0f), "Water", 1, false);
                if (sw != null)
                {
                    sw.transform.localScale = new Vector3(weeds[i].sc, weeds[i].sc, 1f);
                    SpriteRenderer swSr = sw.GetComponent<SpriteRenderer>();
                    if (swSr != null && matSeaweed != null && swSr.sprite != null)
                    {
                        swSr.sharedMaterial = matSeaweed;
                        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                        swSr.GetPropertyBlock(mpb);
                        mpb.SetVector("_SpriteUVRect", UnityEngine.Sprites.DataUtility.GetOuterUV(swSr.sprite));
                        swSr.SetPropertyBlock(mpb);
                    }
                }
            }
            PlaceSprite(details, "PondSE_Pebbles_0", "lake_pebble_cluster", pondCenter + new Vector3(-0.95f, -0.35f, 0f), "Water", 1, false);
            PlaceSprite(details, "PondSE_Pebbles_1", "lake_pebble_cluster", pondCenter + new Vector3( 0.85f,  0.15f, 0f), "Water", 1, false);

            // 6. Layer 1/2: 3 Swimming Fish (1 Orange Koi, 1 Gold Carp, 1 Silver Minnow)
            Transform fishGroup = CreateGroup(pondRoot.transform, "Fish_School");
            LakeFishController fishCtrl = pondRoot.AddComponent<LakeFishController>();
            _sprites.TryGetValue("lake_fish_shadow", out Sprite fishShadowSp);
            var pondFish = new (string name, string f0, string f1, Vector2 center, Vector2 radii, float speed, float phase, float ratio, float waveRate, float scale, Color tint)[]
            {
                ("PondSE_Fish_Koi",    "fish_koi_orange_0",    "fish_koi_orange_1",    new Vector2(-0.15f,  0.10f), new Vector2(0.82f, 0.55f),  0.48f, 0.6f, 1.0f, 0.58f, 0.72f, new Color(1.0f, 0.95f, 0.92f, 0.94f)),
                ("PondSE_Fish_Gold",   "fish_koi_gold_0",      "fish_koi_gold_1",      new Vector2( 0.25f, -0.20f), new Vector2(0.75f, 0.48f), -0.44f, 2.5f, 2.0f, 0.52f, 0.70f, new Color(1.0f, 0.97f, 0.90f, 0.94f)),
                ("PondSE_Fish_Minnow", "fish_minnow_silver_0", "fish_minnow_silver_1", new Vector2(-0.20f,  0.22f), new Vector2(0.95f, 0.50f),  0.62f, 4.1f, 1.0f, 0.80f, 0.62f, new Color(0.92f, 0.98f, 1.0f, 0.90f)),
            };
            List<LakeFishController.FishAgent> agents = new List<LakeFishController.FishAgent>(pondFish.Length);
            for (int i = 0; i < pondFish.Length; i++)
            {
                var fs = pondFish[i];
                _sprites.TryGetValue(fs.f0, out Sprite sp0);
                _sprites.TryGetValue(fs.f1, out Sprite sp1);
                if (sp0 == null) continue;

                GameObject fGo = new GameObject(fs.name);
                fGo.transform.SetParent(fishGroup, false);
                fGo.transform.localScale = new Vector3(fs.scale, fs.scale, 1f);
                SpriteRenderer fSr = fGo.AddComponent<SpriteRenderer>();
                fSr.sprite = sp0;
                fSr.color = fs.tint;
                fSr.sortingLayerName = "Water";
                fSr.sortingOrder = 2;

                SpriteRenderer shSr = null;
                if (fishShadowSp != null)
                {
                    GameObject shGo = new GameObject($"{fs.name}_BedShadow");
                    shGo.transform.SetParent(fishGroup, false);
                    shGo.transform.localScale = new Vector3(fs.scale * 0.90f, fs.scale * 0.90f, 1f);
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
                    depthOffsetY = 0.04f + i * 0.02f,
                    baseTint = fs.tint
                });
            }
            fishCtrl.SetAgents(agents);

            // 7. Layer 3: Real-Time Masked Reflections
            LakeWaterReflector reflector = pondRoot.AddComponent<LakeWaterReflector>();
            reflector.Configure(matRefl, new Vector2(2.4f, 1.9f), "Water", 3, 0.84f);

            // 8. Layer 4: Translucent Crystal Surface
            GameObject surfGo = PlaceSprite(pondRoot.transform, "SpiritPondSE_Surface", "spirit_pond_se_mask_5x4",
                pondCenter, "Water", 4, false);
            SpriteRenderer surfSr = surfGo != null ? surfGo.GetComponent<SpriteRenderer>() : null;
            if (surfSr != null && matSurface != null) surfSr.sharedMaterial = matSurface;

            // 9. Layer 5: Floating Lilypads & Lotus
            Transform pads = CreateGroup(pondRoot.transform, "Surface_Lilypads");
            PlaceSprite(pads, "PondSE_Pad_0", "lake_lilypad_lotus", pondCenter + new Vector3(-0.95f,  0.35f, 0f), "Water", 5, false);
            PlaceSprite(pads, "PondSE_Pad_1", "lake_lilypad_big",   pondCenter + new Vector3( 0.85f, -0.55f, 0f), "Water", 5, false);
            PlaceSprite(pads, "PondSE_Pad_2", "lake_lilypad_lotus", pondCenter + new Vector3(-0.35f, -0.85f, 0f), "Water", 5, false);

            // 10. SpiritLakeController (auto-synced by GameTimeOfDayManager!)
            SpiritLakeController ctrl = pondRoot.AddComponent<SpiritLakeController>();
            SerializedObject ctrlSo = new SerializedObject(ctrl);
            ctrlSo.FindProperty("moonLocalOffset").vector2Value = new Vector2(-0.15f, 0.30f);
            ctrlSo.FindProperty("moonRadius").floatValue = 0.54f;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();
            ctrl.Configure(bedSr, surfSr, reflector, fishCtrl, initialNightAmount: 0f);
        }

        private static void BuildSpiritMirrorLake(Transform parent)
        {
            Vector3 lakeCenter = new Vector3(-24.0f, 5.5f, 0f);
            GameObject lakeRoot = new GameObject("SpiritLake_West_Crystal");
            lakeRoot.transform.SetParent(parent, false);
            lakeRoot.transform.position = lakeCenter;

            // 1. Gapless PolygonCollider2D hugging exact 11x7 East/West/North/South water shoreline, notched STRICTLY to Pier_SpiritLake_W walkable deck (world Y=4.40..5.18)!
            PolygonCollider2D poly = lakeRoot.AddComponent<PolygonCollider2D>();
            poly.isTrigger = false;
            poly.points = new Vector2[]
            {
                new Vector2( 4.484f,  0.000f), new Vector2( 4.516f,  0.600f), new Vector2( 4.380f,  1.272f),
                new Vector2( 4.022f,  1.837f), new Vector2( 3.483f,  2.239f), new Vector2( 3.011f,  2.609f),
                new Vector2( 2.814f,  3.247f), new Vector2( 1.546f,  2.405f), new Vector2( 1.110f,  2.430f),
                new Vector2( 0.726f,  2.474f), new Vector2( 0.362f,  2.521f), new Vector2( 0.000f,  2.484f),
                new Vector2(-0.345f,  2.397f), new Vector2(-0.682f,  2.324f), new Vector2(-1.045f,  2.288f),
                new Vector2(-1.478f,  2.300f), new Vector2(-2.016f,  2.326f), new Vector2(-2.610f,  2.261f),
                new Vector2(-3.220f,  2.070f), new Vector2(-3.823f,  1.746f), new Vector2(-4.363f,  1.281f),
                new Vector2(-4.717f,  0.678f), new Vector2(-4.766f,  0.000f), new Vector2(-4.470f, -0.643f),
                new Vector2(-3.943f, -1.158f), new Vector2(-3.368f, -1.538f), new Vector2(-2.879f, -1.850f),
                new Vector2(-2.444f, -2.118f), new Vector2(-2.057f, -2.374f), new Vector2(-1.630f, -2.537f),
                new Vector2(-1.175f, -2.573f), new Vector2(-0.744f, -2.534f), new Vector2(-0.358f, -2.490f),
                new Vector2( 0.000f, -2.516f), new Vector2( 0.380f, -2.645f), new Vector2( 0.806f, -2.744f),
                new Vector2( 1.292f, -2.828f), new Vector2( 1.816f, -2.826f), new Vector2( 2.814f, -3.247f),
                // Exact East shoreline south of Pier_SpiritLake_W (world Y=2.70..4.34 -> seals 100% of water below pier!)
                new Vector2( 3.016f, -2.800f), new Vector2( 3.328f, -2.400f), new Vector2( 3.797f, -2.000f),
                new Vector2( 4.050f, -1.700f), new Vector2( 4.203f, -1.400f), new Vector2( 4.260f, -1.160f),
                // Exact notch inside pierTipW/pierBot/pierTop so ONLY walkable plank deck (Y=4.40..5.18) is open!
                new Vector2( 3.160f, -1.160f), new Vector2( 3.160f, -0.240f), new Vector2( 4.453f, -0.240f),
            };
            // Seamless inlet/outlet collar colliders meeting Tilemap_Water_V at X = -21.5 (localX = +2.5)
            BoxCollider2D neckN = lakeRoot.AddComponent<BoxCollider2D>();
            neckN.isTrigger = false;
            neckN.size = new Vector2(0.76f, 1.05f);
            neckN.offset = new Vector2(2.50f, 3.35f);

            BoxCollider2D neckS = lakeRoot.AddComponent<BoxCollider2D>();
            neckS.isTrigger = false;
            neckS.size = new Vector2(0.76f, 1.05f);
            neckS.offset = new Vector2(2.50f, -3.35f);

            // 2. Materials for Crystal Water Surface, Rippled Reflections & Underwater Swaying Seaweed
            Material matSurface = GetOrCreateWaterCustomMaterial("Mat_CrystalLakeSurface_Map1A", "ThungLungVanMoc/2D/CrystalLakeSurface");
            if (matSurface != null)
            {
                matSurface.SetColor("_ShallowColor", new Color(0.24f, 0.78f, 0.88f, 1f));
                matSurface.SetColor("_DeepColor", new Color(0.10f, 0.48f, 0.72f, 1f));
                matSurface.SetFloat("_ShallowAlpha", 0.31f);
                matSurface.SetFloat("_DeepAlpha", 0.47f);
                matSurface.SetFloat("_FlowSpeed", 0.62f);
                matSurface.SetVector("_FlowDir", Vector4.zero);
                matSurface.SetFloat("_PixelScale", 32.0f);
                matSurface.SetFloat("_CausticStrength", 0.36f);
                matSurface.SetFloat("_FoamStrength", 0.62f);
                matSurface.SetFloat("_ShimmerStrength", 0.56f);
                matSurface.SetFloat("_NightAmount", 0f);
                matSurface.SetFloat("_EnableMoonDisc", 1f);
                matSurface.SetVector("_MoonCenter", new Vector4(lakeCenter.x - 0.75f, lakeCenter.y + 0.55f, 0f, 0f));
                matSurface.SetFloat("_MoonRadius", 0.88f);
                matSurface.SetFloat("_MoonlightStrength", 1.25f);
                EditorUtility.SetDirty(matSurface);
            }

            Material matRefl = GetOrCreateWaterCustomMaterial("Mat_WaterReflection_Map1A", "ThungLungVanMoc/2D/WaterReflection");
            if (matRefl != null)
            {
                matRefl.SetFloat("_RippleAmp", 1.55f);
                matRefl.SetFloat("_RippleFreq", 15.0f);
                matRefl.SetFloat("_RippleSpeed", 2.4f);
                matRefl.SetFloat("_PixelScale", 32.0f);
                matRefl.SetFloat("_ReflectionOpacity", 0.76f);
                matRefl.SetFloat("_FadeStart", 0.24f);
                matRefl.SetFloat("_FadeEnd", 1.06f);
                matRefl.SetColor("_DayTint", new Color(0.80f, 0.94f, 0.98f, 1f));
                matRefl.SetColor("_NightTint", new Color(0.58f, 0.76f, 0.99f, 1f));
                EditorUtility.SetDirty(matRefl);
            }

            Material matSeaweed = GetOrCreateWaterCustomMaterial("Mat_LakeSeaweed_Map1A", "ThungLungVanMoc/2D/LakeUnderwaterSway");
            if (matSeaweed != null)
            {
                matSeaweed.SetFloat("_SwayAmp", 0.052f);
                matSeaweed.SetFloat("_SwaySpeed", 1.35f);
                matSeaweed.SetFloat("_PixelScale", 32.0f);
                matSeaweed.SetColor("_UnderwaterTint", new Color(0.76f, 0.94f, 0.96f, 0.92f));
                EditorUtility.SetDirty(matSeaweed);
            }

            // 3. Layer 0: Submerged Lakebed (dirt, sand rim, gravel, sunken mossy stones)
            GameObject bedGo = PlaceSprite(lakeRoot.transform, "SpiritLake_Bed", "spirit_lake_bed_11x7",
                lakeCenter, "Water", 0, false);
            SpriteRenderer bedSr = bedGo != null ? bedGo.GetComponent<SpriteRenderer>() : null;

            // 4. SpriteMask strictly clipping reflections to interior water silhouette
            if (_sprites.TryGetValue("spirit_lake_mask_11x7", out Sprite maskSp) && maskSp != null)
            {
                GameObject maskGo = new GameObject("SpiritLake_Mask");
                maskGo.transform.SetParent(lakeRoot.transform, false);
                maskGo.transform.localPosition = Vector3.zero;
                SpriteMask sm = maskGo.AddComponent<SpriteMask>();
                sm.sprite = maskSp;
                sm.alphaCutoff = 0.25f;
                sm.isCustomRangeActive = true;
                sm.backSortingLayerID = SortingLayer.NameToID("Water");
                sm.backSortingOrder = 0;
                sm.frontSortingLayerID = SortingLayer.NameToID("Water");
                sm.frontSortingOrder = 4;
            }

            // 5. Layer 1: Underwater Swaying Seaweed + Pebble & Submerged Rock Accents
            Transform bedDetails = CreateGroup(lakeRoot.transform, "Underwater_BedDetails");
            (float lx, float ly, string sp, float sc)[] seaweeds =
            {
                (-3.20f,  0.30f, "lake_seaweed_tall",  0.95f),
                (-2.15f, -1.55f, "lake_seaweed_short", 1.00f),
                (-0.85f,  1.65f, "lake_seaweed_tall",  0.90f),
                ( 0.85f, -1.95f, "lake_seaweed_short", 1.05f),
                ( 2.35f,  1.55f, "lake_seaweed_tall",  0.92f),
                ( 3.45f,  0.40f, "lake_seaweed_short", 0.95f),
                (-1.40f, -0.75f, "lake_seaweed_short", 0.88f),
                ( 1.75f, -0.55f, "lake_seaweed_tall",  0.86f),
                ( 3.10f, -1.70f, "lake_seaweed_short", 0.94f),
            };
            for (int i = 0; i < seaweeds.Length; i++)
            {
                GameObject sw = PlaceSprite(bedDetails, $"SpiritLake_Seaweed_{i}", seaweeds[i].sp,
                    lakeCenter + new Vector3(seaweeds[i].lx, seaweeds[i].ly, 0f), "Water", 1, false);
                if (sw != null)
                {
                    sw.transform.localScale = new Vector3(seaweeds[i].sc, seaweeds[i].sc, 1f);
                    SpriteRenderer swSr = sw.GetComponent<SpriteRenderer>();
                    if (swSr != null && matSeaweed != null && swSr.sprite != null)
                    {
                        swSr.sharedMaterial = matSeaweed;
                        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                        swSr.GetPropertyBlock(mpb);
                        mpb.SetVector("_SpriteUVRect", UnityEngine.Sprites.DataUtility.GetOuterUV(swSr.sprite));
                        swSr.SetPropertyBlock(mpb);
                    }
                }
            }

            (float lx, float ly, string sp, float sc)[] bedStones =
            {
                (-3.55f, -0.35f, "lake_pebble_cluster", 0.95f),
                (-1.35f,  1.85f, "lake_pebble_cluster", 0.90f),
                ( 2.65f, -1.45f, "lake_pebble_cluster", 1.00f),
                ( 3.45f,  1.15f, "lake_pebble_cluster", 0.92f),
                (-2.55f,  1.05f, "lake_submerged_rock", 0.85f),
                ( 0.65f, -1.65f, "lake_submerged_rock", 0.90f),
                ( 2.90f,  0.25f, "lake_submerged_rock", 0.80f),
            };
            for (int i = 0; i < bedStones.Length; i++)
            {
                GameObject st = PlaceSprite(bedDetails, $"SpiritLake_BedStone_{i}", bedStones[i].sp,
                    lakeCenter + new Vector3(bedStones[i].lx, bedStones[i].ly, 0f), "Water", 1, false);
                if (st != null)
                {
                    st.transform.localScale = new Vector3(bedStones[i].sc, bedStones[i].sc, 1f);
                    SpriteRenderer stSr = st.GetComponent<SpriteRenderer>();
                    if (stSr != null) stSr.color = new Color(0.86f, 0.94f, 0.96f, 0.90f);
                }
            }

            // 6. Layer 1/2: Swimming School of 7 Animated Pixel Fish (3 Orange Koi, 2 Gold Carp, 2 Silver Minnows)
            Transform fishGroup = CreateGroup(lakeRoot.transform, "Fish_School");
            LakeFishController fishCtrl = lakeRoot.AddComponent<LakeFishController>();
            _sprites.TryGetValue("lake_fish_shadow", out Sprite fishShadowSp);

            var fishSpecs = new (string name, string f0, string f1, Vector2 center, Vector2 radii, float speed, float phase, float ratio, float waveRate, float scale, Color tint)[]
            {
                ("Fish_KoiOrange_1", "fish_koi_orange_0",    "fish_koi_orange_1",    new Vector2(-0.60f,  0.15f), new Vector2(2.35f, 1.15f),  0.42f, 0.4f, 1.0f, 0.55f, 0.82f, new Color(1.0f, 0.96f, 0.94f, 0.96f)),
                ("Fish_KoiOrange_2", "fish_koi_orange_0",    "fish_koi_orange_1",    new Vector2( 1.45f, -0.35f), new Vector2(1.55f, 1.10f), -0.38f, 2.2f, 2.0f, 0.48f, 0.78f, new Color(1.0f, 0.95f, 0.92f, 0.94f)),
                ("Fish_KoiOrange_3", "fish_koi_orange_0",    "fish_koi_orange_1",    new Vector2(-2.25f, -0.10f), new Vector2(1.30f, 0.88f),  0.46f, 4.1f, 1.0f, 0.62f, 0.72f, new Color(0.98f, 0.94f, 0.92f, 0.92f)),
                ("Fish_KoiGold_1",   "fish_koi_gold_0",      "fish_koi_gold_1",      new Vector2( 0.40f,  0.55f), new Vector2(2.05f, 0.95f), -0.44f, 1.3f, 1.0f, 0.52f, 0.80f, new Color(1.0f, 0.98f, 0.92f, 0.95f)),
                ("Fish_KoiGold_2",   "fish_koi_gold_0",      "fish_koi_gold_1",      new Vector2( 2.20f, -0.85f), new Vector2(1.10f, 0.78f),  0.50f, 3.5f, 1.0f, 0.68f, 0.74f, new Color(1.0f, 0.97f, 0.90f, 0.94f)),
                ("Fish_Minnow_1",    "fish_minnow_silver_0", "fish_minnow_silver_1", new Vector2(-1.35f,  0.60f), new Vector2(1.90f, 0.92f),  0.64f, 0.9f, 2.0f, 0.85f, 0.68f, new Color(0.92f, 0.98f, 1.0f, 0.90f)),
                ("Fish_Minnow_2",    "fish_minnow_silver_0", "fish_minnow_silver_1", new Vector2( 1.25f,  0.20f), new Vector2(1.85f, 1.15f), -0.60f, 5.0f, 1.0f, 0.78f, 0.64f, new Color(0.90f, 0.98f, 1.0f, 0.88f)),
            };

            List<LakeFishController.FishAgent> agents = new List<LakeFishController.FishAgent>(fishSpecs.Length);
            for (int i = 0; i < fishSpecs.Length; i++)
            {
                var fs = fishSpecs[i];
                _sprites.TryGetValue(fs.f0, out Sprite sp0);
                _sprites.TryGetValue(fs.f1, out Sprite sp1);
                if (sp0 == null) continue;

                GameObject fGo = new GameObject(fs.name);
                fGo.transform.SetParent(fishGroup, false);
                fGo.transform.localScale = new Vector3(fs.scale, fs.scale, 1f);
                SpriteRenderer fSr = fGo.AddComponent<SpriteRenderer>();
                fSr.sprite = sp0;
                fSr.color = fs.tint;
                fSr.sortingLayerName = "Water";
                fSr.sortingOrder = 2;

                SpriteRenderer shSr = null;
                if (fishShadowSp != null)
                {
                    GameObject shGo = new GameObject($"{fs.name}_BedShadow");
                    shGo.transform.SetParent(fishGroup, false);
                    shGo.transform.localScale = new Vector3(fs.scale * 0.92f, fs.scale * 0.92f, 1f);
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

            // 7. Layer 3: Real-Time SpriteMask-Clipped Water Reflector (shoreline assets + Player_Aren!)
            LakeWaterReflector reflector = lakeRoot.AddComponent<LakeWaterReflector>();
            reflector.Configure(matRefl, new Vector2(5.2f, 3.3f), "Water", 3, 0.84f);

            // 8. Layer 4: Translucent Crystal Water Surface (caustics, shore foam, night moonlight!)
            GameObject surfGo = PlaceSprite(lakeRoot.transform, "SpiritLake_Surface", "spirit_lake_mask_11x7",
                lakeCenter, "Water", 4, false);
            SpriteRenderer surfSr = surfGo != null ? surfGo.GetComponent<SpriteRenderer>() : null;
            if (surfSr != null && matSurface != null)
            {
                surfSr.sharedMaterial = matSurface;
            }

            // 9. Layer 5: Floating Lilypads & Pink Lotus Blossoms resting on top of the water surface
            Transform pads = CreateGroup(lakeRoot.transform, "Surface_Lilypads");
            (float lx, float ly, string sp, float sc, bool flipX)[] padSpecs =
            {
                (-3.10f, -0.55f, "lake_lilypad_lotus", 0.95f, false),
                (-1.25f,  1.35f, "lake_lilypad_big",   0.92f, true),
                ( 1.20f, -1.75f, "lake_lilypad_lotus", 0.88f, true),
                ( 2.45f,  1.25f, "lake_lilypad_big",   0.90f, false),
                (-3.35f,  0.85f, "lake_lilypad_big",   0.82f, false),
            };
            for (int i = 0; i < padSpecs.Length; i++)
            {
                GameObject p = PlaceSprite(pads, $"SpiritLake_Lilypad_{i}", padSpecs[i].sp,
                    lakeCenter + new Vector3(padSpecs[i].lx, padSpecs[i].ly, 0f), "Water", 5, false);
                if (p != null)
                {
                    p.transform.localScale = new Vector3(padSpecs[i].sc, padSpecs[i].sc, 1f);
                    SpriteRenderer psr = p.GetComponent<SpriteRenderer>();
                    if (psr != null) psr.flipX = padSpecs[i].flipX;
                }
            }

            // 10. Controller (Approach A: daytime nightAmount = 0, live Inspector slider & SetNightAmount API)
            SpiritLakeController controller = lakeRoot.AddComponent<SpiritLakeController>();
            controller.Configure(bedSr, surfSr, reflector, fishCtrl, initialNightAmount: 0f);
        }

        private static Material GetOrCreateWaterCustomMaterial(string matName, string shaderName)
        {
            EnsureFolderPath("Assets/Materials/Water");
            string path = $"Assets/Materials/Water/{matName}.mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[BuildMap1AEditor] Khong tim thay shader {shaderName}!");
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

        private static void EnsureMultiSheetSliced(string sheetPath, List<SpriteRect> targetRects)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath) == null)
            {
                AssetDatabase.ImportAsset(sheetPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
            if (importer == null) return;

            bool needsReimport = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; needsReimport = true; }
            if (importer.spriteImportMode != SpriteImportMode.Multiple) { importer.spriteImportMode = SpriteImportMode.Multiple; needsReimport = true; }
            if (Mathf.Abs(importer.spritePixelsPerUnit - 64f) > 0.001f) { importer.spritePixelsPerUnit = 64f; needsReimport = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; needsReimport = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; needsReimport = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; needsReimport = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; needsReimport = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; needsReimport = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; needsReimport = true; }
            if (importer.maxTextureSize < 2048) { importer.maxTextureSize = 2048; needsReimport = true; }

            TextureImporterSettings tis = new TextureImporterSettings();
            importer.ReadTextureSettings(tis);
            if (tis.spriteMeshType != SpriteMeshType.FullRect)
            {
                tis.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(tis);
                needsReimport = true;
            }
            if (needsReimport)
            {
                importer.SaveAndReimport();
                importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
                if (importer == null) return;
            }

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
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
            for (int i = 0; i < targetRects.Count; i++)
            {
                SpriteRect sr = targetRects[i];
                sr.spriteID = existingIds.TryGetValue(sr.name, out GUID id) && !id.Empty() ? id : GUID.Generate();
                targetRects[i] = sr;
            }

            dataProvider.SetSpriteRects(targetRects.ToArray());
            ISpriteNameFileIdDataProvider nameIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameIdProvider != null)
            {
                List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>(targetRects.Count);
                for (int i = 0; i < targetRects.Count; i++)
                {
                    pairs.Add(new SpriteNameFileIdPair(targetRects[i].name, targetRects[i].spriteID));
                }
                nameIdProvider.SetNameFileIdPairs(pairs);
            }
            dataProvider.Apply();
            importer.SaveAndReimport();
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
