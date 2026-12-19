using System;
using System.Collections.Generic;
using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Unity 6.3 LTS Scene Builder cho Map 1A - Lang Moc Khe (Assets/_Game/Scenes/Map1A_MocKhe.unity).
    /// Su dung 100% bo asset dong nhat 64px (chapter1_moc_khe_village_64px.png, PPU = 64 -> 1 o = 1 Unity unit)
    /// cho toan bo dia hinh, vach dat, song/thac/ho, cau, bac thang, nha, hang rao, cay va dao cu.
    /// Anh sang ban ngay tuoi sang (GlobalLight2D = #FFFDF7, Intensity = 1.10), khong phu mang toi/duc.
    /// Menu: ThungLungVanMoc/2. Build Map 1A (Moc Khe)
    /// </summary>
    public static class BuildMap1AEditor
    {
        private const string ScenePath = "Assets/_Game/Scenes/Map1A_MocKhe.unity";
        private const string TilesFolder64 = "Assets/_Game/Art/Tiles/MocKheVillage64";
        private const string PineExtrasPath = "Assets/_Game/Art/Chapter1/map1a_pine_extras_64px.png";
        private const string PixelLeafPath = "Assets/_Game/Art/EnvironmentFX/fx_pixel_leaf_64px.png";
        private const string WhiteOverlayPath = "Assets/_Game/Art/EnvironmentFX/fx_white_4x4.png";

        // Pham vi luoi 38 x 30 tiles (PPU = 64, 1 tile = 1x1 world unit, ti le ~4:3 khop map1A.png)
        private const int MinX = -19;
        private const int MaxX = 18;
        private const int MinY = -15;
        private const int MaxY = 14;

        private static readonly string[] FxSheetPaths =
        {
            "Assets/_Game/Art/EnvironmentFX/atmosphere_animated_fx_32px.png",
            "Assets/_Game/Art/EnvironmentFX/atmosphere_canopy_overlays_32px.png"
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
                _sprites = LoadAllSprites();
                }

                PixelArtSetupTool.ConfigureSortingLayers();
                PixelArtSetupTool.ConfigureYSorting();

                EnsureFolderPath(TilesFolder64);
                EnsureFolderPath("Assets/_Game/Scenes");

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

                MapShadowController shadowCtrl = grp05.GetComponentInChildren<MapShadowController>();
                int castShadowCount = MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, MapShadowPreset.Map1A);
                ApplyWaterFlowMaterials(grp01.transform, grp02.transform);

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
            camFollow.ConfigureBounds(new Vector2(-19.0f, -15.0f), new Vector2(19.0f, 15.0f));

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
            Tilemap tmWaterH = CreateTilemap(gridObj.transform, "Tilemap_Water_H", "Water", 1, true);
            Tilemap tmWaterV = CreateTilemap(gridObj.transform, "Tilemap_Water_V", "Water", 1, true);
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

            // Truc chinh Bac - Nam (X = -1..0, xuyen tu cua Nam -> Bai Nam -> Cau thang go -> Quang truong -> Cau go -> Bac thang da -> Cong vom)
            FillDirtRect(-1, MinY, 0, MaxY);

            // Truc Dong (Y = -1..0, tu Quang truong qua cau da sang Map 1B)
            FillDirtRect(2, -1, MaxX, 0);

            // Nhanh noi cua 5 cong trinh (moi nha deu co san dat thong thoang ra duong chinh)
            // - Nha NW (cua o X = -5, Y = 1) -> noi xuong duong ngang West vao quang truong
            FillDirtRect(-6, 0, -5, 1);
            FillDirtRect(-5, -1, -3, 0);
            // - Nha NE (cua o X = 4..5, Y = 1) -> noi xuong duong Dong
            FillDirtRect(4, 0, 5, 1);
            // - Nha SW (cua o X = -7..-6, Y = -4) -> noi sang truc chinh Nam-Bac, nhuong 3 o rong cho vuon rau duoi duong
            FillDirtRect(-7, -4, -1, -4);
            // - Nha SE & Nha kho SE (cua o X = 4..9, Y = -4) -> noi sang truc chinh Nam-Bac, nhuong 3 o rong cho ruong rau SE
            FillDirtRect(1, -4, 9, -4);

            // Bai dat chien dau phia Nam rong thoang (bo goc mem nhu map1A.png)
            FillDirtRect(-4, -12, 3, -9);
            FillDirtRect(-5, -11, 4, -10);
            FillDirtRect(-3, -13, 2, -13);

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
            // 3. QUANG TRUONG LAT DA 9-SLICE VAT 4 GOC (plaza_cobble_r0c0..r2c2)
            //    Khung 6x6 tai X = -3..2, Y = -3..2 (tam chinh xac (0.0, 0.0))
            // =========================================================================
            const int plazaMinX = -3;
            const int plazaMaxX = 2;
            const int plazaMinY = -3;
            const int plazaMaxY = 2;

            for (int y = plazaMinY; y <= plazaMaxY; y++)
            {
                for (int x = plazaMinX; x <= plazaMaxX; x++)
                {
                    int row = (y == plazaMaxY) ? 0 : (y == plazaMinY ? 2 : 1);
                    int col = (x == plazaMinX) ? 0 : (x == plazaMaxX ? 2 : 1);
                    SetTile(tmPlaza, x, y, $"plaza_cobble_r{row}c{col}");
                }
            }

            // =========================================================================
            // 4. THUY HE LIEN MACH 100%: SONG BAC -> SUOI DONG -> THAC BUOC -> HO LA SEN
            //    Tach toan bo o nuoc duoi 2 cay cau sang Tilemap_WaterVisual_UnderBridges (KHONG COLLIDER)
            // =========================================================================
            // 4a. Song Bac nam ngang (Y = 6) -> flows West -> East (+X)
            for (int x = MinX; x <= 11; x++)
            {
                if (x >= -13 && x <= -11) continue;

                string hTile = ((Mathf.Abs(x) % 2) == 0) ? "river_modular_r0c1" : "river_modular_r2c1";
                if (x == -1 || x == 0)
                {
                    SetTile(tmWaterVisualH, x, 6, hTile);
                }
                else
                {
                    SetTile(tmWaterH, x, 6, hTile);
                }
            }

            // 4b. Thuong nguon thac Tay (1 o suoi nho tren cao nguyen bac X=-12, Y=9) + Nga ba T-junction tai (12, 6)
            SetTile(tmWaterV, -12, 9, "river_modular_r0c3");
            SetTile(tmWaterV, 12, 6, "river_modular_r1c3");

            // 4c. Thuong nguon suoi Dong tren cao nguyen Bac (X = 12, Y = 10..14) -> do vao waterfall_river_cascade_2x3
            string[] vRiverTiles = { "river_modular_r0c3", "river_modular_r1c0", "river_modular_r1c2" };
            for (int y = 10; y <= MaxY; y++)
            {
                SetTile(tmWaterV, 12, y, vRiverTiles[Mathf.Abs(y) % vRiverTiles.Length]);
            }

            // 4d. Suoi Dong chay doc (X = 12, Y = -7..5) -> tach Y = -1..0 duoi cau da sang Visual khong collider
            for (int y = -7; y <= 5; y++)
            {
                string vTile = vRiverTiles[Mathf.Abs(y) % vRiverTiles.Length];
                if (y == -1 || y == 0)
                {
                    SetTile(tmWaterVisualV, 12, y, vTile);
                }
                else
                {
                    SetTile(tmWaterV, 12, y, vTile);
                }
            }

            // 4e. Doan suoi thoat Nam tu ho la sen (X = 12, Y = -15..-13)
            for (int y = MinY; y <= -13; y++)
            {
                SetTile(tmWaterV, 12, y, vRiverTiles[Mathf.Abs(y) % vRiverTiles.Length]);
            }

            // =========================================================================
            // 5. VACH DAT PHU CO 2.5D (cliff_earth_tall_r0c0..r2c2 & cliff_earth_low_r0c0..r0c2)
            //    BAT BUOC bo trong tai moi o cau thang (stair_stone_north_2x2 & stair_wood_2x1)
            // =========================================================================
            // 5a. Vach cao Bac (cao 3 o): noi khit voi 2 thac & cau thang, khong co khe ho 7px
            //     - Canh Tay (X = -19..-14, Y = 7..9) -> noi sat mep trai Waterfall_Cliff_West (-13..-10)
            PaintTallCliffSegment(tmCliffs, MinX, -14, 7, capLeft: false, capRight: false);

            //     - Thac Tay nam tai X = -13..-11 (waterfall_cliff_west_3x3) -> khong ve Tilemap_Cliffs

            //     - Them bac giua-Tay (X = -10..-5, Y = 7..9) -> mep trai noi sat thac Tay, mep phai bo goc o Y=7
            PaintTallCliffSegment(tmCliffs, -10, -5, 7, capLeft: false, capRight: true);

            //     - Lung trung tam lui nhe 1 o len Bac (Y = 8..10) tao them co cho 2 ghe go hai ben duong
            //       Bo trong hoan toan X = -1..0 tren Tilemap_Cliffs (0 collider chan!) & lap kin gach da sau lung tren tmCliffsFill
            PaintTallCliffSegment(tmCliffs, -4, -2, 8, capLeft: true, capRight: false);
            PaintTallCliffSegment(tmCliffs, 1, 3, 8, capLeft: false, capRight: true);
            PaintTallCliffSegment(tmCliffsFill, -1, 0, 8, capLeft: false, capRight: false);
            //     - Lap kin khe giat cap 14px giua x=-5/-4 va x=3/4 o tang da & mep co (khong de loi r1c1 duoi goc r2c0/c2)
            SetTile(tmCliffsFill, -5, 9, "cliff_earth_tall_r0c1");
            SetTile(tmCliffsFill,  4, 9, "cliff_earth_tall_r0c1");
            SetTile(tmCliffsFill, -5, 8, "cliff_earth_tall_r1c1");
            SetTile(tmCliffsFill, -4, 9, "cliff_earth_tall_r1c1");
            SetTile(tmCliffsFill,  3, 9, "cliff_earth_tall_r1c1");
            SetTile(tmCliffsFill,  4, 8, "cliff_earth_tall_r1c1");

            //     - Them bac giua-Dong (X = 4..11, Y = 7..9)
            PaintTallCliffSegment(tmCliffs, 4, 11, 7, capLeft: true, capRight: false);

            //     - Thac Dong nam tai X = 12 (waterfall_river_cascade_2x3) -> khong ve Tilemap_Cliffs

            //     - Canh Dong (X = 13..18, Y = 7..9)
            PaintTallCliffSegment(tmCliffs, 13, MaxX, 7, capLeft: false, capRight: false);

            // 5b. Vach dat thap ngan Tang 2 (Lang) -> Tang 1 (Bai chien dau Nam) tai Y = -8
            //     Bo trong hoan toan X = -1..0 tren Tilemap_Cliffs (0 collider chan!) & lap kin sau stair_wood_2x1 tren tmCliffsFill
            PaintLowCliffSegment(tmCliffs, -11, -2, -8, capLeft: true, capRight: false);
            PaintLowCliffSegment(tmCliffs, 1, 10, -8, capLeft: false, capRight: true);
            PaintLowCliffSegment(tmCliffsFill, -1, 0, -8, capLeft: false, capRight: false);

            //     Doan vach thap trang tri sat ria rung Tay-Nam (giong map1A.png, ngoai loi di)
            PaintLowCliffSegment(tmCliffs, -15, -12, -9, capLeft: true, capRight: true);

            SyncCompositeColliders(gridObj.transform);
        }

        private static void SyncCompositeColliders(Transform gridTransform)
        {
            foreach (TilemapCollider2D tc in gridTransform.GetComponentsInChildren<TilemapCollider2D>(true))
            {
                tc.enabled = false;
                tc.enabled = true;
                tc.ProcessTilemapChanges();
                CompositeCollider2D comp = tc.GetComponent<CompositeCollider2D>();
                if (comp != null) comp.GenerateGeometry();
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

                TilemapCollider2D tmCol = go.AddComponent<TilemapCollider2D>();
                tmCol.compositeOperation = Collider2D.CompositeOperation.Merge;

                CompositeCollider2D comp = go.AddComponent<CompositeCollider2D>();
                comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
                comp.generationType = CompositeCollider2D.GenerationType.Synchronous;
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
            // 1. THAC NUOC, HO LA SEN, 2 CAY CAU, 2 CAU THANG & CONG VOM BAC
            // =========================================================================
            Transform waterAndTransit = CreateGroup(parent, "WaterFeatures_Bridges_And_Stairs");

            // Thac Tay (3x3, tam (-11.5, 7.5) -> phu X=[-13..-10], Y=[6..9], khop song Bac Y=6 ca 2 ben)
            PlaceSprite(waterAndTransit, "Waterfall_Cliff_West", "waterfall_cliff_west_3x3",
                new Vector3(-11.5f, 7.5f, 0f), "Props_Low", 4, true,
                new Vector2(2.8f, 2.8f), Vector2.zero);

            // Thac Dong (2x3, tam (12.5, 8.5) -> phu X=[11.5..13.5], Y=[7..10], khop thuong nguon Y=10 va nga ba T (12,6))
            PlaceSprite(waterAndTransit, "Waterfall_River_Cascade_East", "waterfall_river_cascade_2x3",
                new Vector3(12.5f, 8.5f, 0f), "Props_Low", 4, true,
                new Vector2(1.1f, 3.0f), Vector2.zero);
            // Noi dong chay doc tu (12, 10) muot vao mieng thac Dong (che net vien ngang 3px tren dinh cascade)
            PlaceSprite(waterAndTransit, "Waterfall_East_InletBlend", "river_modular_r1c0",
                new Vector3(12.5f, 10.06f, 0f), "Water", 3, false);

            // Thac bac thap do xuong ho la sen (2x2, tam (12.5, -8.0) -> phu Y=[-9..-7])
            PlaceSprite(waterAndTransit, "Waterfall_Pond_Step_SE", "waterfall_pond_step_2x2",
                new Vector3(12.5f, -8.0f, 0f), "Props_Low", 4, true,
                new Vector2(1.1f, 2.0f), Vector2.zero);

            // Ho la sen Dong-Nam (3x3, tam (12.5, -10.5) -> phu X=[11..14], Y=[-12..-9])
            PlaceSprite(waterAndTransit, "Lake_Lilypad_SE", "lake_lilypad_3x3",
                new Vector3(12.5f, -10.5f, 0f), "Water", 2, true,
                new Vector2(2.6f, 2.7f), Vector2.zero);

            // Cau go Bac (2x2, KHONG collider, bac ngang song Bac tai X=-1..0, Y=6)
            PlaceSprite(waterAndTransit, "Bridge_Wood_North", "bridge_wood_plank_2x2",
                new Vector3(0.0f, 6.5f, 0f), "Props_Low", 5, false);

            // Cau da Dong (2x2, KHONG collider, bac ngang suoi Dong tai X=12, Y=-1..0 sang Map 1B)
            PlaceSprite(waterAndTransit, "Bridge_Stone_East", "bridge_stone_arch_2x2",
                new Vector3(12.5f, 0.0f, 0f), "Props_Low", 5, false);

            // Cau thang da Bac (2x2, KHONG collider, am vao vach da Bac tai X=-1..0, Y=8..10)
            PlaceSprite(waterAndTransit, "Stair_Stone_North", "stair_stone_north_2x2",
                new Vector3(0.0f, 9.0f, 0f), "Props_Low", 5, false);

            // Cau thang go noi Tang 2 -> Tang 1 (2x1, KHONG collider, tai X=-1..0, Y=-8)
            PlaceSprite(waterAndTransit, "Stair_Wood_South", "stair_wood_2x1",
                new Vector3(0.0f, -7.5f, 0f), "Props_Low", 5, false);

            // Cong vom da co tren dinh cao nguyen Bac (4x3, BottomCenter, chi chan 2 tru hai ben -> cua giua thong thoang!)
            PlaceSprite(waterAndTransit, "Gate_Arch_Ruined_North", "gate_arch_ruined_north",
                new Vector3(0.0f, 9.75f, 0f), "Y_Sorted", 0, false);
            CreateSolidBoundary(waterAndTransit, "Gate_Arch_Pillar_Left", new Vector3(-1.45f, 10.35f, 0f), new Vector2(1.05f, 0.9f));
            CreateSolidBoundary(waterAndTransit, "Gate_Arch_Pillar_Right", new Vector3(1.45f, 10.35f, 0f), new Vector2(1.05f, 0.9f));

            // 2 ghe go tren them co phia Bac 2 ben duong cau go -> cau thang da (nhu map1A.png)
            PlaceSprite(waterAndTransit, "Bench_NorthTerrace_L", "bench_wood_plaza",
                new Vector3(-3.0f, 7.25f, 0f), "Y_Sorted", 0, true, new Vector2(1.6f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(waterAndTransit, "Bench_NorthTerrace_R", "bench_wood_plaza",
                new Vector3(3.0f, 7.25f, 0f), "Y_Sorted", 0, true, new Vector2(1.6f, 0.45f), new Vector2(0f, 0.25f));

            // =========================================================================
            // 2. QUANG TRUONG TRUNG TAM (X = -3..2, Y = -3..2) - Bo cuc can doi, thoang mat
            // =========================================================================
            Transform plaza = CreateGroup(parent, "Central_Plaza");

            // Gieng da o tam quang truong (giu truc nhin thang tu Aren -> Gieng -> Cau go -> Cong Bac!)
            PlaceSprite(plaza, "Well_Plaza_Center", "well_plaza_stone",
                new Vector3(0.0f, 0.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.65f), new Vector2(0f, 0.35f));

            // Sap xanh-trang goc tren-trai & sap do-cam goc duoi-phai
            PlaceSprite(plaza, "Stall_Plaza_Green", "stall_canopy_green",
                new Vector3(-1.75f, 0.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.55f, 0.75f), new Vector2(0f, 0.45f));
            PlaceSprite(plaza, "Stall_Plaza_Red", "stall_canopy_red",
                new Vector3(1.70f, -1.65f, 0f), "Y_Sorted", 0, true, new Vector2(1.55f, 0.75f), new Vector2(0f, 0.45f));

            // Bang thong bao goc duoi-trai & ghe go goc tren-phai
            PlaceSprite(plaza, "NoticeBoard_Plaza", "notice_board_plaza",
                new Vector3(-1.85f, -1.80f, 0f), "Y_Sorted", 0, true, new Vector2(0.8f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(plaza, "Bench_Plaza_NE", "bench_wood_plaza",
                new Vector3(1.60f, 0.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.55f, 0.45f), new Vector2(0f, 0.25f));

            // Cap tru den long trung co + co xanh nam gon tren 4 goc quang truong da
            PlaceMedievalLantern(plaza, "LampBanner_Plaza_NW", new Vector3(-2.15f, 2.05f, 0f));
            PlaceMedievalLantern(plaza, "LampBanner_Plaza_NE", new Vector3(2.15f, 2.05f, 0f));
            PlaceSprite(plaza, "BannerFlag_Plaza_SW", "banner_flag_green",
                new Vector3(-2.15f, -2.90f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.4f), new Vector2(0f, 0.2f));
            PlaceSprite(plaza, "BannerFlag_Plaza_SE", "banner_flag_green",
                new Vector3(2.15f, -2.90f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.4f), new Vector2(0f, 0.2f));

            // Bien chi duong sang Map 1B canh dau cau da Dong + bia da ben bo Dong
            PlaceSprite(plaza, "Signpost_East_ToMap1B", "signpost_east",
                new Vector3(10.8f, 0.95f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.35f), new Vector2(0f, 0.2f));
            PlaceSprite(plaza, "Tombstone_Waymarker_EastBank", "tombstone_waymarker",
                new Vector3(13.8f, 1.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.4f), new Vector2(0f, 0.25f));

            // =========================================================================
            // 3. CUM NHA TAY-BAC (bo rao de len quang truong & tach ghe go khoi luong ca rot!)
            // =========================================================================
            Transform nw = CreateGroup(parent, "Compound_NW_Tudor");

            PlaceSprite(nw, "House_Tudor_Red_NW", "house_tudor_red_nw",
                new Vector3(-5.25f, 1.55f, 0f), "Y_Sorted", 0, true,
                new Vector2(2.6f, 1.6f), new Vector2(0f, 0.85f));

            // Vuon rau hong trai nha NW (3 hang x 2 cot = 6 luong rau gon ben trong hang rao, chua san ngoi cho ghe go!)
            float[] nwColXs = { -8.70f, -7.70f };
            float[] nwCabbageYs = { 2.95f, 3.88f };
            for (int r = 0; r < nwCabbageYs.Length; r++)
                for (int c = 0; c < nwColXs.Length; c++)
                    PlaceSprite(nw, $"NW_Cabbage_{c}_{r}", "crops_cabbage_row", new Vector3(nwColXs[c], nwCabbageYs[r], 0f), "Props_Low", 3, false);
            for (int c = 0; c < nwColXs.Length; c++)
                PlaceSprite(nw, $"NW_Carrot_{c}_0", "crops_carrot_row", new Vector3(nwColXs[c], 2.02f, 0f), "Props_Low", 3, false);

            // Hang rao bao vuon Tay-Bac gon gang tren co (KHONG de len quang truong da!)
            PlaceFenceVRun(nw, "Fence_NW_Left", -9.5f, new float[] { 1.0f, 2.0f, 3.0f, 3.5f });
            PlaceSprite(nw, "Fence_NW_TL", "fence_corner_TL", new Vector3(-9.5f, 4.5f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceFenceHRun(nw, "Fence_NW_Top", -8.5f, -7.5f, 4.5f, capLeft: false, capRight: true);
            PlaceSprite(nw, "Fence_NW_BL", "fence_corner_BL", new Vector3(-9.5f, 0.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceFenceHRun(nw, "Fence_NW_Bot", -8.5f, -7.5f, 0.0f, capLeft: false, capRight: true);

            // Dao cu gon sat tuong nha NW (0 de len vuon rau hay quang truong da!)
            PlaceSprite(nw, "NW_Bench_Yard", "bench_wood_plaza",
                new Vector3(-8.20f, 0.65f, 0f), "Y_Sorted", 0, true, new Vector2(1.45f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(nw, "NW_Barrels_Left", "barrels_twin_wood",
                new Vector3(-6.75f, 2.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(nw, "NW_Barrels_Right", "barrels_twin_wood",
                new Vector3(-3.65f, 1.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(nw, "NW_Crates_Right", "crates_stacked_2",
                new Vector3(-3.65f, 2.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(nw, "NW_PineSapling", "tree_pine_sapling_1x2",
                new Vector3(-3.55f, 3.65f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.4f), new Vector2(0f, 0.25f));
            PlaceSprite(nw, "NW_HerbBush", "bush_flower_herb",
                new Vector3(-6.90f, 0.65f, 0f), "Y_Sorted", 0, false);

            // =========================================================================
            // 4. CUM NHA DONG-BAC (house_dormer_red_ne + san rao kin khit ben phai)
            // =========================================================================
            Transform ne = CreateGroup(parent, "Compound_NE_Dormer");

            PlaceSprite(ne, "House_Dormer_Red_NE", "house_dormer_red_ne",
                new Vector3(5.25f, 1.55f, 0f), "Y_Sorted", 0, true,
                new Vector2(2.6f, 1.55f), new Vector2(0f, 0.85f));

            // Hang rao om gon san ben phai nha NE (x=6.8..8.8, y=0..2 -> khop khit, 0 ke ho)
            PlaceFenceHRun(ne, "Fence_NE_Top", 6.8f, 7.8f, 2.0f, capLeft: false, capRight: false);
            PlaceSprite(ne, "Fence_NE_TR", "fence_corner_TR", new Vector3(8.8f, 2.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceSprite(ne, "Fence_NE_R", "fence_V", new Vector3(8.8f, 1.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.35f, 0.95f), new Vector2(0f, 0.45f));
            PlaceSprite(ne, "Fence_NE_BR", "fence_corner_BR", new Vector3(8.8f, 0.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceFenceHRun(ne, "Fence_NE_Bot", 6.8f, 7.8f, 0.0f, capLeft: true, capRight: false);

            PlaceSprite(ne, "NE_Firewood", "firewood_pile_chopped",
                new Vector3(7.25f, 1.05f, 0f), "Y_Sorted", 0, true, new Vector2(0.8f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(ne, "NE_Crates_Upper", "crates_stacked_2",
                new Vector3(8.05f, 1.75f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(ne, "NE_Crates_Lower", "crates_stacked_2",
                new Vector3(8.05f, 0.85f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
            PlaceMedievalLantern(ne, "NE_LampPost", new Vector3(3.45f, 1.35f, 0f));
            PlaceSprite(ne, "NE_PineSapling", "tree_pine_sapling_1x2",
                new Vector3(3.60f, 3.85f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.4f), new Vector2(0f, 0.25f));
            PlaceSprite(ne, "NE_HerbBush_1", "bush_flower_herb",
                new Vector3(6.85f, 3.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(ne, "NE_HerbBush_2", "bush_flower_herb",
                new Vector3(9.35f, 2.75f, 0f), "Y_Sorted", 0, false);

            // =========================================================================
            // 5. CUM NHA TAY-NAM (house_thatch_woodshed_sw + san cui & luong rau gon trong rao y=-7..-4)
            // =========================================================================
            Transform sw = CreateGroup(parent, "Compound_SW_Woodshed");

            PlaceSprite(sw, "House_Thatch_Woodshed_SW", "house_thatch_woodshed_sw",
                new Vector3(-6.55f, -3.20f, 0f), "Y_Sorted", 0, true,
                new Vector2(2.65f, 1.5f), new Vector2(0f, 0.8f));

            // Luong rau SW dat gon giua hang rao duoi (y=-7.0) va duong dat (y=-4.0), 0 de len hang rao!
            float[] swCropXs = { -7.5f, -6.5f, -5.5f, -4.5f };
            for (int c = 0; c < swCropXs.Length; c++)
            {
                PlaceSprite(sw, $"SW_Cabbage_{c}_0", "crops_cabbage_row", new Vector3(swCropXs[c], -5.70f, 0f), "Props_Low", 3, false);
                PlaceSprite(sw, $"SW_Cabbage_{c}_1", "crops_cabbage_row", new Vector3(swCropXs[c], -4.80f, 0f), "Props_Low", 3, false);
            }

            PlaceSprite(sw, "Fence_SW_BL", "fence_corner_BL", new Vector3(-9.5f, -7.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceFenceHRun(sw, "Fence_SW_Bot", -8.5f, -4.5f, -7.0f, capLeft: false, capRight: false);
            PlaceSprite(sw, "Fence_SW_BR", "fence_corner_BR", new Vector3(-3.5f, -7.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceSprite(sw, "Fence_SW_R_Low", "fence_V", new Vector3(-3.5f, -6.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.35f, 0.95f), new Vector2(0f, 0.45f));
            PlaceSprite(sw, "Fence_SW_R_End", "fence_post_end", new Vector3(-3.5f, -5.17f, 0f), "Y_Sorted", 0, true, new Vector2(0.4f, 0.35f), new Vector2(0f, 0.2f));

            PlaceFenceVRun(sw, "Fence_SW_Left", -9.5f, new float[] { -6.0f, -5.0f, -4.0f, -3.0f });
            PlaceSprite(sw, "Fence_SW_TL", "fence_corner_TL", new Vector3(-9.5f, -2.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceFenceHRun(sw, "Fence_SW_TopL", -8.5f, -8.5f, -2.0f, capLeft: false, capRight: true);

            PlaceFenceHRun(sw, "Fence_SW_TopR", -4.7f, -4.7f, -2.0f, capLeft: true, capRight: false);
            PlaceSprite(sw, "Fence_SW_TR", "fence_corner_TR", new Vector3(-3.7f, -2.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceSprite(sw, "Fence_SW_R_Top", "fence_V", new Vector3(-3.7f, -2.85f, 0f), "Y_Sorted", 0, true, new Vector2(0.35f, 0.95f), new Vector2(0f, 0.45f));

            PlaceSprite(sw, "SW_Firewood_1", "firewood_pile_chopped",
                new Vector3(-8.55f, -5.95f, 0f), "Y_Sorted", 0, true, new Vector2(0.8f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(sw, "SW_Stump_Oak", "stump_oak",
                new Vector3(-8.55f, -4.75f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(sw, "SW_Cart_Supply", "cart_supply_empty",
                new Vector3(-4.50f, -2.80f, 0f), "Y_Sorted", 0, true, new Vector2(1.45f, 0.7f), new Vector2(0f, 0.35f));
            PlaceMedievalLantern(sw, "SW_LampPost", new Vector3(-2.65f, -5.55f, 0f));

            // =========================================================================
            // 6. CUM NHA & KHO DONG-NAM (don thung go ra khoi duong dat!)
            // =========================================================================
            Transform se = CreateGroup(parent, "Compound_SE_FarmAndBarn");

            PlaceSprite(se, "House_Cottage_Thatch_SE", "house_cottage_thatch_se",
                new Vector3(4.8f, -3.25f, 0f), "Y_Sorted", 0, true,
                new Vector2(2.45f, 1.45f), new Vector2(0f, 0.8f));

            PlaceSprite(se, "Barn_Gambrel_Red_SE", "barn_gambrel_red_se",
                new Vector3(8.8f, -3.25f, 0f), "Y_Sorted", 0, true,
                new Vector2(2.6f, 1.55f), new Vector2(0f, 0.85f));

            for (int c = 4; c <= 6; c++)
            {
                PlaceSprite(se, $"SE_Farm_Carrots_{c}_0", "crops_carrot_row", new Vector3(c + 0.5f, -5.70f, 0f), "Props_Low", 3, false);
                PlaceSprite(se, $"SE_Farm_Carrots_{c}_1", "crops_carrot_row", new Vector3(c + 0.5f, -4.80f, 0f), "Props_Low", 3, false);
            }
            for (int c = 7; c <= 9; c++)
            {
                PlaceSprite(se, $"SE_Farm_Cabbages_{c}_0", "crops_cabbage_row", new Vector3(c + 0.5f, -5.70f, 0f), "Props_Low", 3, false);
                PlaceSprite(se, $"SE_Farm_Cabbages_{c}_1", "crops_cabbage_row", new Vector3(c + 0.5f, -4.80f, 0f), "Props_Low", 3, false);
            }

            PlaceSprite(se, "Fence_SE_BL", "fence_corner_BL", new Vector3(3.5f, -7.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceFenceHRun(se, "Fence_SE_Bot", 4.5f, 9.5f, -7.0f, capLeft: false, capRight: false);
            PlaceSprite(se, "Fence_SE_BR", "fence_corner_BR", new Vector3(10.5f, -7.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceSprite(se, "Fence_SE_L_Low", "fence_V", new Vector3(3.5f, -6.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.35f, 0.95f), new Vector2(0f, 0.45f));
            PlaceSprite(se, "Fence_SE_L_End", "fence_post_end", new Vector3(3.5f, -5.17f, 0f), "Y_Sorted", 0, true, new Vector2(0.4f, 0.35f), new Vector2(0f, 0.2f));
            PlaceFenceVRun(se, "Fence_SE_Right", 10.5f, new float[] { -6.0f, -5.0f, -4.0f, -3.0f });
            PlaceSprite(se, "Fence_SE_TR", "fence_corner_TR", new Vector3(10.5f, -2.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceFenceHRun(se, "Fence_SE_TopR", 9.5f, 9.5f, -2.0f, capLeft: true, capRight: false);

            // Dao cu nong trai xep gon giua nha & nha kho (DUONG DAT y=-4 HOAN TOAN SACH!)
            PlaceSprite(se, "SE_Barrels_1", "barrels_twin_wood",
                new Vector3(6.35f, -3.20f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(se, "SE_Crates_1", "crates_stacked_2",
                new Vector3(7.15f, -2.70f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(se, "SE_Barrels_2", "barrels_twin_wood",
                new Vector3(7.25f, -3.25f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(se, "SE_PineSapling", "tree_pine_sapling_1x2",
                new Vector3(10.85f, -1.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.4f), new Vector2(0f, 0.25f));
            PlaceMedievalLantern(se, "SE_LampPost", new Vector3(3.15f, -3.35f, 0f));
        }

        private static void PlaceMedievalLantern(Transform parent, string name, Vector3 pos)
        {
            GameObject post = PlaceSprite(parent, name, "lamp_banner_green_post",
                pos, "Y_Sorted", 0, true, new Vector2(0.45f, 0.4f), new Vector2(0f, 0.2f));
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

        private static void PlaceFenceHRun(Transform parent, string prefix, float xStart, float xEnd, float y, bool capLeft, bool capRight)
        {
            if (capLeft)
            {
                PlaceSprite(parent, $"{prefix}_CapL", "fence_post_end",
                    new Vector3(xStart - 0.5f, y, 0f), "Y_Sorted", 0, true,
                    new Vector2(0.35f, 0.35f), new Vector2(0f, 0.2f));
            }

            int idx = 0;
            for (float x = xStart; x <= xEnd + 0.01f; x += 1.0f)
            {
                PlaceSprite(parent, $"{prefix}_{idx++}", "fence_H",
                    new Vector3(x, y, 0f), "Y_Sorted", 0, true,
                    new Vector2(0.98f, 0.35f), new Vector2(0f, 0.2f));
            }

            if (capRight)
            {
                PlaceSprite(parent, $"{prefix}_CapR", "fence_post_end",
                    new Vector3(xEnd + 0.5f, y, 0f), "Y_Sorted", 0, true,
                    new Vector2(0.35f, 0.35f), new Vector2(0f, 0.2f));
            }
        }

        private static void PlaceFenceVRun(Transform parent, string prefix, float x, float[] ys)
        {
            for (int i = 0; i < ys.Length; i++)
            {
                PlaceSprite(parent, $"{prefix}_{i}", "fence_V",
                    new Vector3(x, ys[i], 0f), "Y_Sorted", 0, true,
                    new Vector2(0.35f, 0.98f), new Vector2(0f, 0.45f));
            }
        }

        #endregion

        #region 03_Nature_And_Forest

        private static void BuildNatureAndForest(Transform parent)
        {
            // =========================================================================
            // 1. KHOA KIN 100% CANH TAY (X = -19..-11, Y = -15..5) - RUNG DA TANG CHONG TAN DAY
            // =========================================================================
            Transform westForest = CreateGroup(parent, "West_Sealed_Forest");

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

            // Lop ngoai day dac (X = -18.5 .. -13.5) - uu tien cay thong cao sau lung tao chieu sau!
            for (float y = -14.2f; y <= 4.4f; y += 2.15f)
            {
                for (float x = -18.2f; x <= -13.6f; x += 2.1f)
                {
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 13 + y * 29));
                    float jx = ((idx % 5) - 2) * 0.18f;
                    float jy = (((idx / 5) % 5) - 2) * 0.16f;
                    string treeSp = canopyTrees[idx % canopyTrees.Length];
                    PlaceTree(westForest, $"WestTree_Deep_{idx}", treeSp, new Vector3(x + jx, y + jy, 0f));
                }
            }

            // Lop chuyen tiep gan lang (X = -12.8 .. -10.6) - xen thong nhon, soi, bach duong & cay thong con
            (float x, float y, string sp)[] westEdgeTrees =
            {
                (-11.8f,  3.8f, "tree_pine_wide_3x3"),
                (-12.5f,  1.6f, "tree_medium_round_2x2"),
                (-11.2f,  1.0f, "tree_birch_slim_2x2"),
                (-12.6f, -1.2f, "tree_pine_narrow_2x3"),
                (-11.3f, -2.5f, "tree_oak_compact_2x2"),
                (-12.5f, -4.4f, "tree_forest_tall_2x3"),
                (-11.1f, -5.6f, "tree_birch_slim_2x2"),
                (-12.2f, -7.8f, "tree_pine_wide_3x3"),
                (-11.0f, -10.2f, "tree_pine_narrow_2x3"),
                (-12.5f, -12.0f, "tree_oak_wide_3x3"),
                (-10.5f, -13.2f, "tree_forest_tall_2x3"),
                (-8.4f,  -10.7f, "tree_pine_narrow_2x3"),
                (-8.2f,  -13.5f, "tree_oak_compact_2x2"),
                (-10.7f, -11.4f, "tree_pine_sapling_1x2"),
                (-10.6f,  2.4f,  "tree_pine_sapling_1x2"),
                (-10.5f, -7.3f,  "tree_sapling_small")
            };
            for (int i = 0; i < westEdgeTrees.Length; i++)
            {
                PlaceTree(westForest, $"WestEdgeTree_{i}", westEdgeTrees[i].sp, new Vector3(westEdgeTrees[i].x, westEdgeTrees[i].y, 0f));
            }

            // Bui ram, goc cay, khuc go & tinh linh rung (wisp_forest_spirit) doc bia rung Tay
            PlaceSprite(westForest, "West_Log_1", "fallen_log_green", new Vector3(-11.4f, 0.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.45f), new Vector2(0f, 0.2f));
            PlaceSprite(westForest, "West_Log_2", "fallen_log_green", new Vector3(-11.8f, -13.4f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.45f), new Vector2(0f, 0.2f));
            PlaceSprite(westForest, "West_Stump_1", "stump_oak", new Vector3(-11.0f, -6.4f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.2f));
            PlaceSprite(westForest, "West_Bush_1", "bush_double_lush", new Vector3(-10.7f, 4.5f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "West_Bush_2", "bush_round_lush", new Vector3(-10.8f, -0.8f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "West_Bush_3", "bush_flower_herb", new Vector3(-10.7f, -4.1f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "West_Bush_4", "bush_double_lush", new Vector3(-9.4f, -11.5f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "West_Rock_1", "rock_moss_cluster", new Vector3(-11.2f, 4.9f, 0f), "Y_Sorted", 0, false);

            // Tinh linh rung (wisp_forest_spirit) phat sang nhe gan bia rung Tay & ho la sen Dong-Nam
            PlaceSprite(westForest, "Wisp_Forest_West_1", "wisp_forest_spirit", new Vector3(-10.35f, 3.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(westForest, "Wisp_Forest_West_2", "wisp_forest_spirit", new Vector3(-10.75f, -5.15f, 0f), "Y_Sorted", 0, false);

            // =========================================================================
            // 2. RUNG CAO NGUYEN BAC (Y = 10..14) - RUNG THONG OM TRON CONG DA CO & 2 THAC!
            // =========================================================================
            Transform northForest = CreateGroup(parent, "North_Plateau_Forest");

            // Cap thong nhon bieu trung om 2 ben cong da co (dan mat huong len Map 1C!)
            PlaceTree(northForest, "NorthGate_Pine_L1", "tree_pine_narrow_2x3", new Vector3(-3.35f, 10.65f, 0f));
            PlaceTree(northForest, "NorthGate_Pine_L2", "tree_pine_wide_3x3",   new Vector3(-5.10f, 11.45f, 0f));
            PlaceTree(northForest, "NorthGate_Pine_R1", "tree_pine_narrow_2x3", new Vector3(3.35f, 10.65f, 0f));
            PlaceTree(northForest, "NorthGate_Pine_R2", "tree_pine_wide_3x3",   new Vector3(5.10f, 11.45f, 0f));

            // Rung Tay-Bac (X = -18.0..-6.0, Y = 10.6..13.8)
            for (float y = 10.6f; y <= 13.6f; y += 2.0f)
            {
                for (float x = -18.0f; x <= -6.2f; x += 2.25f)
                {
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 17 + y * 31));
                    float jx = ((idx % 3) - 1) * 0.25f;
                    string sp = canopyTrees[idx % canopyTrees.Length];
                    PlaceTree(northForest, $"NorthNW_Tree_{idx}", sp, new Vector3(x + jx, y, 0f));
                }
            }

            // Rung Dong-Bac (X = 6.2..10.6, Y = 10.6..13.6) & Dong-Bac xa (X = 14.4..17.6)
            for (float y = 10.6f; y <= 13.6f; y += 2.0f)
            {
                for (float x = 6.4f; x <= 10.4f; x += 2.1f)
                {
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 19 + y * 23));
                    string sp = canopyTrees[idx % canopyTrees.Length];
                    PlaceTree(northForest, $"NorthNE_Tree_{idx}", sp, new Vector3(x, y, 0f));
                }
                for (float x = 14.4f; x <= 17.6f; x += 2.0f)
                {
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 23 + y * 17));
                    string sp = (idx % 2 == 0) ? "tree_pine_narrow_2x3" : "tree_pine_wide_3x3";
                    PlaceTree(northForest, $"NorthFarE_Tree_{idx}", sp, new Vector3(x, y, 0f));
                }
            }

            // Cum da & bui bo dinh 2 thac + bui hoa & cay thong con tren them bac
            PlaceSprite(northForest, "WestWaterfall_CapRock_Top", "rock_moss_cluster", new Vector3(-11.5f, 9.75f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "WestWaterfall_CapRock_L", "rock_moss_cluster", new Vector3(-12.45f, 9.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "WestWaterfall_CapRock_R", "rock_grey_twin", new Vector3(-10.55f, 9.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "EastWaterfall_CapRock_L", "rock_grey_twin", new Vector3(11.3f, 9.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "EastWaterfall_CapRock_R", "rock_moss_cluster", new Vector3(13.7f, 9.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "CliffTop_Bush_West", "bush_double_lush", new Vector3(-7.6f, 9.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "CliffTop_Bush_East", "bush_double_lush", new Vector3(7.4f, 9.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "North_Sapling_L", "tree_pine_sapling_1x2", new Vector3(-2.65f, 12.1f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "North_Sapling_R", "tree_pine_sapling_1x2", new Vector3(2.65f, 12.1f, 0f), "Y_Sorted", 0, false);

            // =========================================================================
            // 3. RUNG BO DONG (X = 14..18) & QUANH HO LA SEN - THEM RUNG THONG XANH MAT
            // =========================================================================
            Transform eastForest = CreateGroup(parent, "East_Orchard_And_LakeShore");

            (float x, float y, string sp)[] eastTrees =
            {
                // Bo Dong phia tren duong sang 1B (Y = 2..5)
                (15.2f,  4.4f, "tree_pine_narrow_2x3"),
                (17.2f,  4.2f, "tree_pine_wide_3x3"),
                (14.6f,  2.2f, "tree_pine_sapling_1x2"),
                (16.6f,  2.1f, "tree_oak_compact_2x2"),
                (17.8f,  1.8f, "tree_forest_tall_2x3"),
                // Bo Dong phia duoi duong sang 1B (Y = -14..-3)
                (15.0f, -3.4f, "tree_pine_sapling_1x2"),
                (16.9f, -3.2f, "tree_oak_compact_2x2"),
                (15.4f, -5.8f, "tree_pine_wide_3x3"),
                (17.4f, -6.0f, "tree_forest_tall_2x3"),
                (15.6f, -8.8f, "tree_birch_slim_2x2"),
                (17.3f, -9.2f, "tree_pine_narrow_2x3"),
                (15.2f, -12.2f, "tree_pine_sapling_1x2"),
                (17.1f, -12.8f, "tree_oak_wide_3x3"),
                (14.4f, -14.0f, "tree_forest_tall_2x3"),
                // Cay diem bo Dong & ven bai chien dau Nam (khung canh sau lung lang!)
                (10.4f,  4.2f, "tree_birch_slim_2x2"),
                (10.6f,  2.3f, "tree_sapling_tiny"),
                (9.2f,  -10.4f, "tree_pine_narrow_2x3"),
                (9.6f,  -13.2f, "tree_oak_compact_2x2"),
                (7.6f,  -10.4f, "tree_pine_sapling_1x2"),
                (7.8f,  -13.4f, "tree_forest_tall_2x3")
            };
            for (int i = 0; i < eastTrees.Length; i++)
            {
                PlaceTree(eastForest, $"EastTree_{i}", eastTrees[i].sp, new Vector3(eastTrees[i].x, eastTrees[i].y, 0f));
            }

            // Bui & da bo mem hai ben thac bac Dong-Nam (Waterfall_Pond_Step_SE) & ho la sen
            PlaceSprite(eastForest, "PondStep_BankBush_L", "bush_round_lush", new Vector3(11.35f, -8.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(eastForest, "PondStep_BankRock_R", "rock_moss_cluster", new Vector3(13.60f, -8.20f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(eastForest, "LakeShore_Bush_1", "bush_flower_herb", new Vector3(10.5f, -9.2f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(eastForest, "LakeShore_Bush_2", "bush_round_lush", new Vector3(14.4f, -10.8f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(eastForest, "LakeShore_Rock_1", "rock_moss_cluster", new Vector3(10.6f, -11.9f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(eastForest, "Wisp_Lake_SE", "wisp_forest_spirit", new Vector3(10.45f, -10.55f, 0f), "Y_Sorted", 0, false);
        }

        private static void PlaceTree(Transform parent, string name, string spriteName, Vector3 pos)
        {
            Vector2 colSize = spriteName.Contains("3x3") ? new Vector2(1.1f, 0.7f)
                : spriteName.Contains("2x3") ? new Vector2(0.95f, 0.65f)
                : spriteName.Contains("2x2") ? new Vector2(0.85f, 0.55f)
                : new Vector2(0.55f, 0.4f);

            PlaceSprite(parent, name, spriteName, pos, "Y_Sorted", 0, true, colSize, new Vector2(0f, 0.35f));
        }

        #endregion

        #region 04_CombatYard_Props

        private static void BuildCombatYardProps(Transform parent)
        {
            // =========================================================================
            // BAI CHIEN DAU PHIA NAM (TANG 1: Y = -14..-9)
            // Giu giua bai (X = -3.5..3.5, Y = -13..-9) TRONG THOANG 100% cho combat
            // =========================================================================
            Transform campLeft = CreateGroup(parent, "Camp_Training_Left");
            PlaceSprite(campLeft, "TrainingDummy_South", "training_dummy_straw",
                new Vector3(-4.15f, -9.85f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.4f), new Vector2(0f, 0.25f));
            GameObject campfire = PlaceSprite(campLeft, "Campfire_South", "campfire_ring_stone",
                new Vector3(-4.25f, -11.95f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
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
                new Vector3(-5.25f, -12.65f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(campLeft, "SouthCliff_Bush_L", "bush_round_lush",
                new Vector3(-2.15f, -8.55f, 0f), "Y_Sorted", 0, false);

            // Hang rao goc khoa gon ben trai gia vu khi & dong lua trai (-6.5, -14..-11) noi khit rao Nam
            for (int y = -14; y <= -12; y++)
            {
                string sp = (y == -14) ? "fence_corner_BL" : "fence_V";
                PlaceSprite(campLeft, $"SouthYard_WestFence_{y}", sp,
                    new Vector3(-6.5f, y, 0f), "Y_Sorted", 0, true, new Vector2(0.35f, 0.98f), new Vector2(0f, 0.45f));
            }
            PlaceSprite(campLeft, "SouthYard_WestFence_TL", "fence_corner_TL",
                new Vector3(-6.5f, -11.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            PlaceFenceHRun(campLeft, "SouthYard_WestFence_Top", -5.5f, -5.5f, -11.0f, capLeft: false, capRight: true);

            Transform campRight = CreateGroup(parent, "Camp_Barricades_Right");
            PlaceSprite(campRight, "SouthCliff_Rock_Moss", "rock_moss_cluster",
                new Vector3(1.85f, -8.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.55f), new Vector2(0f, 0.25f));
            PlaceSprite(campRight, "SouthCliff_Rock_Twin", "rock_grey_twin",
                new Vector3(3.15f, -8.95f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(campRight, "Cart_SouthYard", "cart_supply_empty",
                new Vector3(4.55f, -9.65f, 0f), "Y_Sorted", 0, true, new Vector2(1.45f, 0.7f), new Vector2(0f, 0.35f));
            PlaceSprite(campRight, "Barricade_Spiked_1", "barricade_wooden_spiked",
                new Vector3(5.15f, -11.15f, 0f), "Y_Sorted", 0, true, new Vector2(1.1f, 0.6f), new Vector2(0f, 0.3f));
            PlaceSprite(campRight, "Crates_SouthYard", "crates_stacked_2",
                new Vector3(5.25f, -12.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(campRight, "Barricade_Spiked_2", "barricade_spikes_alt",
                new Vector3(4.15f, -13.45f, 0f), "Y_Sorted", 0, true, new Vector2(1.1f, 0.6f), new Vector2(0f, 0.3f));
            PlaceSprite(campRight, "Barrels_SouthYard", "barrels_twin_wood",
                new Vector3(5.55f, -13.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));

            // =========================================================================
            // KHOA MEP NAM (KHONG CO VACH DA - CHI RAO GO + BUI + CAY, CHUA 1 LOI VAO GIUA X=-1..0)
            // =========================================================================
            Transform southBorder = CreateGroup(parent, "South_Border_Fence");

            // Rao trai noi khit goc (-6.5, -14.0) -> -2.0 (chot dau bang fence_post_end, 0 ke ho)
            PlaceFenceHRun(southBorder, "SouthFence_L", -5.5f, -2.5f, -14.0f, capLeft: false, capRight: true);

            // Rao phai tu 2.0 -> 5.5 (hai dau chot gon bang fence_post_end)
            PlaceFenceHRun(southBorder, "SouthFence_R", 2.5f, 5.5f, -14.0f, capLeft: true, capRight: true);

            // Bui & cay khoa mem hai ben cua Nam
            PlaceSprite(southBorder, "SouthGate_Bush_L", "bush_round_lush", new Vector3(-2.45f, -14.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(southBorder, "SouthGate_Bush_R", "bush_round_lush", new Vector3(2.45f, -14.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(southBorder, "SouthGate_Bush_FarR", "bush_double_lush", new Vector3(6.8f, -14.45f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(southBorder, "SouthGate_Tombstone", "tombstone_waymarker", new Vector3(-3.10f, -13.20f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.4f), new Vector2(0f, 0.22f));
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
            // Dai bong chan vach da lien mach Soft Multiply doc vach Bac (Y=7 & giat cap Y=8) va vach thap Nam (Y=-8, -9)
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_FarW", cliffShadowSp, shadowCtrl.contactShadowMaterial, -19f, -14f, 7.0f, 0.72f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_MidW", cliffShadowSp, shadowCtrl.contactShadowMaterial, -10f, -5f, 7.0f, 0.72f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_RecessL", cliffShadowSp, shadowCtrl.contactShadowMaterial, -4f, -2f, 8.0f, 0.68f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_RecessR", cliffShadowSp, shadowCtrl.contactShadowMaterial, 1f, 3f, 8.0f, 0.68f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_MidE", cliffShadowSp, shadowCtrl.contactShadowMaterial, 4f, 11f, 7.0f, 0.72f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_N_FarE", cliffShadowSp, shadowCtrl.contactShadowMaterial, 13f, 18f, 7.0f, 0.72f);

            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_S_WestLedge", cliffShadowSp, shadowCtrl.contactShadowMaterial, -15f, -12f, -9.0f, 0.52f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_S_Left", cliffShadowSp, shadowCtrl.contactShadowMaterial, -11f, -2f, -8.0f, 0.58f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_S_Right", cliffShadowSp, shadowCtrl.contactShadowMaterial, 1f, 10f, -8.0f, 0.58f);

            // Chi giu dai contact mem doc chan vach da; khong dat them bong bau duc duoi chan nha/prop
            // (Moi nha, cay va dao cu da tu do bong nghieng Soft Multiply bang ProjectedSpriteShadow).

            // Bong may troi mem (Soft Multiply) + anh nang vang am diu mat dong bo voi khe may!
            Transform skyAtmosphere = CreateGroup(parent, "Dynamic_Cloud_And_Sun_Atmosphere");
            Sprite whiteSp = EnsureWhiteOverlaySprite();
            Material cloudMat = GetOrCreateAtmosphereMaterial("Mat_CloudShadows_Map1A", "ThungLungVanMoc/2D/CloudShadows");
            Material sunMat = GetOrCreateAtmosphereMaterial("Mat_SunAtmosphere_Map1A", "ThungLungVanMoc/2D/SunAtmosphereOverlay");
            if (cloudMat != null && whiteSp != null)
            {
                cloudMat.SetColor("_ShadowColor", new Color(0.36f, 0.48f, 0.70f, 1f));
                cloudMat.SetFloat("_ShadowOpacity", 0.76f);
                cloudMat.SetFloat("_CloudScale", 0.095f);
                cloudMat.SetVector("_CloudSpeed", new Vector4(0.75f, -0.22f, 0f, 0f));
                cloudMat.SetFloat("_CloudCoverage", 0.43f);
                cloudMat.SetFloat("_CloudSoftness", 0.16f);
                cloudMat.SetFloat("_EdgeShade", 0.22f);
                cloudMat.SetVector("_MapHalfSize", new Vector4(19f, 15f, 0f, 0f));
                EditorUtility.SetDirty(cloudMat);
                CreateAtmosphereSpriteOverlay(skyAtmosphere, "Dynamic_Cloud_Shadows", whiteSp, cloudMat, "AtmosphereFX", 0);
            }
            if (sunMat != null && whiteSp != null)
            {
                sunMat.SetColor("_SunColor", new Color(1.0f, 0.90f, 0.64f, 1f));
                sunMat.SetFloat("_CornerGlowStrength", 0.075f);
                sunMat.SetFloat("_RayStrength", 0.065f);
                sunMat.SetFloat("_CloudScale", 0.095f);
                sunMat.SetVector("_CloudSpeed", new Vector4(0.75f, -0.22f, 0f, 0f));
                sunMat.SetFloat("_CloudCoverage", 0.43f);
                sunMat.SetFloat("_CloudSoftness", 0.16f);
                sunMat.SetVector("_MapHalfSize", new Vector4(19f, 15f, 0f, 0f));
                EditorUtility.SetDirty(sunMat);
                CreateAtmosphereSpriteOverlay(skyAtmosphere, "Dynamic_Sun_Atmosphere", whiteSp, sunMat, "AtmosphereFX", 1);
            }
        }

        private static Material GetOrCreateAtmosphereMaterial(string matName, string shaderName)
        {
            EnsureFolderPath("Assets/_Game/Materials/Atmosphere");
            string path = $"Assets/_Game/Materials/Atmosphere/{matName}.mat";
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
            go.transform.localScale = new Vector3(44f, 36f, 1f);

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
            // 1. FX nuoc lanh lan (khong de bot 32px qua kho len bot thac 64px sac net san co)
            Transform waterFx = CreateGroup(parent, "Water_FX");
            PlaceOverlay(waterFx, "WaterSparkle_RiverL", "fx_water_sparkle_0", new Vector3(-6.5f, 6.5f, 0f), "Water", 5, Color.white, Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_RiverR", "fx_water_sparkle_1", new Vector3(6.5f, 6.5f, 0f), "Water", 5, Color.white, Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_Stream", "fx_water_sparkle_2", new Vector3(12.5f, -3.5f, 0f), "Water", 5, Color.white, Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_Lake", "fx_water_sparkle_0", new Vector3(12.5f, -10.5f, 0f), "Water", 5, Color.white, Vector3.one);

            // 2. Bui nang nhe + La cay roi tu nhien khop chieu gio FoliageSway
            Transform ambientFx = CreateGroup(parent, "AmbientFX");
            PlaceOverlay(ambientFx, "DustMotes_Plaza", "fx_dust_motes_sun_0",
                new Vector3(0.0f, 0.2f, 0f), "AtmosphereFX", 2, new Color(1f, 1f, 1f, 0.35f), Vector3.one);
            BuildFallingLeaves(parent);

            // 3. VoidFog_PreSword (THU GON, dat chat ngay ben trong/sau khe cong gate_arch_ruined_north + BoxCollider2D)
            GameObject preSwordObj = new GameObject("VoidFog_PreSword");
            preSwordObj.transform.SetParent(parent, false);
            preSwordObj.transform.position = new Vector3(0.0f, 11.45f, 0f);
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

            // 4. VoidFog_PreBoss (om khit mep goc ban do X=+-19, Y=+-15, KHONG tran khung hinh hay cham vao lang!)
            GameObject preBossObj = new GameObject("VoidFog_PreBoss");
            preBossObj.transform.SetParent(parent, false);

            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_NW", "void_fog_vignette_corner",
                new Vector3(-16.10f, 12.30f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.16f), new Vector3(1.45f, 1.35f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_NE", "void_fog_vignette_corner",
                new Vector3(16.10f, 12.30f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.16f), new Vector3(-1.45f, 1.35f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_SW", "void_fog_vignette_corner",
                new Vector3(-16.10f, -12.30f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.14f), new Vector3(1.45f, -1.35f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_SE", "void_fog_vignette_corner",
                new Vector3(16.10f, -12.30f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.14f), new Vector3(-1.45f, -1.35f, 1f));
        }

        #endregion

        #region 07_Interactables_And_Spawns

        private static void BuildInteractablesAndSpawns(Transform parent)
        {
            Transform spawns = CreateGroup(parent, "Player_Spawns");
            CreateMarker(spawns, "Spawn_FromSouth", new Vector3(0.0f, -13.6f, 0f));
            CreateMarker(spawns, "Spawn_FromMap1B", new Vector3(10.2f, 0.0f, 0f));
            CreateMarker(spawns, "Spawn_FromMap1C", new Vector3(0.0f, 10.1f, 0f));

            // Dat nhan vat Aren tai root scene (Quang Truong Lang Moc Khe, KHONG gan model cam kiem luc nay)
            GameObject arenPrefab = ArenSetupEditor.EnsurePlayerPrefab();
            if (arenPrefab != null)
            {
                GameObject arenInst = PrefabUtility.InstantiatePrefab(arenPrefab) as GameObject;
                if (arenInst != null)
                {
                    arenInst.name = "Player_Aren";
                    arenInst.transform.position = new Vector3(0.0f, -2.6f, 0f);
                }
            }

            Transform npcs = CreateGroup(parent, "NPCs_And_Interactables");
            // Truong lang Elen dung gan san nha NW & quang truong
            CreateTriggerZone(npcs, "NPC_ElderElen", new Vector3(-4.2f, 0.6f, 0f), new Vector2(1.8f, 1.8f));
            CreateTriggerZone(npcs, "Interact_NoticeBoard", new Vector3(-1.75f, -2.15f, 0f), new Vector2(1.4f, 1.4f));
            CreateTriggerZone(npcs, "Interact_VillageWell", new Vector3(0.0f, -0.35f, 0f), new Vector2(1.8f, 1.6f));
            CreateTriggerZone(npcs, "Trigger_VoidFog_PreSword_Hint", new Vector3(0.0f, 10.35f, 0f), new Vector2(3.2f, 1.1f));

            Transform enemySpawns = CreateGroup(parent, "EnemySpawns_SouthYard");
            CreateMarker(enemySpawns, "EnemySpawn_01", new Vector3(-2.3f, -10.1f, 0f));
            CreateMarker(enemySpawns, "EnemySpawn_02", new Vector3(2.3f, -10.3f, 0f));
            CreateMarker(enemySpawns, "EnemySpawn_03", new Vector3(-2.0f, -12.3f, 0f));
            CreateMarker(enemySpawns, "EnemySpawn_04", new Vector3(2.1f, -12.5f, 0f));

            Transform portals = CreateGroup(parent, "Scene_Portals");
            CreateTriggerZone(portals, "Entry_South_VillageGate", new Vector3(0.0f, -14.7f, 0f), new Vector2(2.6f, 0.9f));

            GameObject portalTo1B = CreateTriggerZone(portals, "Portal_To_Map1B", new Vector3(18.2f, 0.0f, 0f), new Vector2(1.2f, 2.4f));
            portalTo1B.AddComponent<ScenePortalTrigger>().Configure("Map1B_SwordGlade", "Spawn_FromMap1A");

            GameObject portalTo1C = CreateTriggerZone(portals, "Portal_To_Map1C", new Vector3(0.0f, 14.3f, 0f), new Vector2(2.6f, 1.1f));
            portalTo1C.AddComponent<ScenePortalTrigger>().Configure("Map1C_TempleGate", "Spawn_FromSouth", requireSword: true);

            Transform bounds = CreateGroup(parent, "WorldBounds_Colliders");
            // Bit kin 100% mep Tay (0 duong cut)
            CreateSolidBoundary(bounds, "Bound_West_Sealed", new Vector3(-11.4f, -0.5f, 0f), new Vector2(1.0f, 31.0f));

            // Bien Bac (chua cua Bac X = -1..1 len Map 1C)
            CreateSolidBoundary(bounds, "Bound_North_Left", new Vector3(-10.5f, 14.8f, 0f), new Vector2(18.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_North_Right", new Vector3(10.0f, 14.8f, 0f), new Vector2(17.5f, 1.0f));

            // Bien Dong (chua cua Dong Y = -1..1 sang Map 1B)
            CreateSolidBoundary(bounds, "Bound_East_Top", new Vector3(18.8f, 8.2f, 0f), new Vector2(1.0f, 14.2f));
            CreateSolidBoundary(bounds, "Bound_East_Bottom", new Vector3(18.8f, -8.3f, 0f), new Vector2(1.0f, 14.4f));

            // Bien Nam (chua dung 1 loi vao Nam X = -1..1)
            CreateSolidBoundary(bounds, "Bound_South_Left", new Vector3(-10.5f, -15.3f, 0f), new Vector2(18.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_South_Right", new Vector3(10.0f, -15.3f, 0f), new Vector2(17.5f, 1.0f));
        }

        #endregion

        #region Helpers

        private static void ApplyWaterFlowMaterials(Transform gridGroup, Transform buildingsGroup)
        {
            // Calm, peaceful village water flow speeds
            Material matH = GetOrCreateWaterFlowMaterial("Mat_WaterFlow_H", 0f, 0.36f, 0.44f, Vector2.zero);
            Material matV = GetOrCreateWaterFlowMaterial("Mat_WaterFlow_V", 1f, 0.40f, 0.44f, Vector2.zero);
            Material matFall = GetOrCreateWaterFlowMaterial("Mat_WaterFlow_Waterfall", 2f, 0.85f, 0.56f, Vector2.zero);
            Material matLake = GetOrCreateWaterFlowMaterial("Mat_WaterFlow_Lake", 3f, 0.28f, 0.46f, new Vector2(12.5f, -10.5f));

            if (gridGroup != null)
            {
                foreach (TilemapRenderer tr in gridGroup.GetComponentsInChildren<TilemapRenderer>(true))
                {
                    if (tr.gameObject.name.Contains("_WaterVisual_H") || tr.gameObject.name.Contains("_Water_H"))
                        tr.sharedMaterial = matH;
                    else if (tr.gameObject.name.Contains("_WaterVisual_V") || tr.gameObject.name.Contains("_Water_V"))
                        tr.sharedMaterial = matV;
                }
            }

            if (buildingsGroup != null)
            {
                foreach (SpriteRenderer sr in buildingsGroup.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    string n = sr.gameObject.name;
                    if (n == "Waterfall_Cliff_West" || n == "Waterfall_River_Cascade_East" || n == "Waterfall_Pond_Step_SE")
                        sr.sharedMaterial = matFall;
                    else if (n == "Waterfall_East_InletBlend")
                        sr.sharedMaterial = matV;
                    else if (n == "Lake_Lilypad_SE")
                        sr.sharedMaterial = matLake;
                }
            }
        }

        private static Material GetOrCreateWaterFlowMaterial(string matName, float flowMode, float flowSpeed, float shimmer, Vector2 lakeCenter)
        {
            EnsureFolderPath("Assets/_Game/Materials/Water");
            string path = $"Assets/_Game/Materials/Water/{matName}.mat";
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
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;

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

            go.AddComponent<TreeCanopyLeafDropper>();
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
            EnsureFolderPath("Assets/_Game/Materials/FX");
            string path = "Assets/_Game/Materials/FX/Mat_FallingLeaves.mat";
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
                Debug.LogError("[BuildMap1AEditor] Khong tim thay file chapter1_moc_khe_village*.png (64px) trong Assets/_Game/Art/Chapter1/!");
            }

            // 2. Nap bo cay thong nhon bo sung (map1a_pine_extras_64px.png)
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(PineExtrasPath) != null)
            {
                LoadSpritesFromSheet(PineExtrasPath, map);
            }

            // 3. Nap EnvironmentFX (chi dung cho bong tiep dat nhe, tia nang nhe, FX nuoc & VoidFog)
            foreach (string fxPath in FxSheetPaths)
            {
                LoadSpritesFromSheet(fxPath, map);
            }

            return map;
        }

        private static void EnsurePineExtrasSliced()
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(PineExtrasPath) == null)
            {
                AssetDatabase.ImportAsset(PineExtrasPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(PineExtrasPath) as TextureImporter;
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
                importer = AssetImporter.GetAtPath(PineExtrasPath) as TextureImporter;
                if (importer == null) return;
            }

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null) return;
            dataProvider.InitSpriteEditorDataProvider();

            List<SpriteRect> targetRects = new List<SpriteRect>
            {
                new SpriteRect { name = "tree_pine_wide_3x3",    rect = new Rect(  0f, 0f, 192f, 192f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "tree_pine_narrow_2x3",  rect = new Rect(192f, 0f, 128f, 192f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) },
                new SpriteRect { name = "tree_pine_sapling_1x2", rect = new Rect(320f, 0f,  64f, 128f), alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0f) }
            };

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
