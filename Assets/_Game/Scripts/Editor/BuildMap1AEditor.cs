using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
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

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    Debug.Log($"[BuildMap1AEditor] Da dung thanh cong Map 1A (64px) tai: {ScenePath}");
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
            cam.orthographicSize = 8.5f;
            cam.backgroundColor = new Color(0.28f, 0.44f, 0.22f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            // Tat Post-Processing tren Camera de tranh Vignette/Color Grading lam xin xanh la
            camData.renderPostProcessing = false;

            // Khoa mau sac tuoi sang ban ngay: #FFFDF7, Intensity = 1.10
            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D globalLight = lightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1.10f;
            globalLight.color = new Color(1.0f, 253f / 255f, 247f / 255f, 1f);
        }

        #region 01_Grid_And_Tilemaps

        private static void BuildTilemaps(Transform parent)
        {
            GameObject gridObj = new GameObject("Grid");
            gridObj.transform.SetParent(parent, false);
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            Tilemap tmGround = CreateTilemap(gridObj.transform, "Tilemap_Ground", "Ground", 0, false);
            Tilemap tmRoad = CreateTilemap(gridObj.transform, "Tilemap_GroundDetail", "GroundDetail", 1, false);
            Tilemap tmPlaza = CreateTilemap(gridObj.transform, "Tilemap_Plaza", "GroundDetail", 2, false);
            Tilemap tmWaterVisual = CreateTilemap(gridObj.transform, "Tilemap_WaterVisual_UnderBridges", "Water", 0, false);
            Tilemap tmWater = CreateTilemap(gridObj.transform, "Tilemap_Water", "Water", 1, true);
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
            // - Nha SW (cua o X = -7..-6, Y = -5) -> noi sang truc chinh Nam-Bac
            FillDirtRect(-7, -5, -1, -4);
            // - Nha SE & Nha kho SE (cua o X = 4..9, Y = -5) -> noi sang truc chinh Nam-Bac
            FillDirtRect(1, -5, 9, -4);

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
            // 4a. Song Bac nam ngang (Y = 6)
            for (int x = MinX; x <= 11; x++)
            {
                // Bo qua X = -13..-11 vi day la ho chan thac cua waterfall_cliff_west_3x3
                if (x >= -13 && x <= -11) continue;

                string hTile = ((Mathf.Abs(x) % 2) == 0) ? "river_modular_r0c1" : "river_modular_r2c1";
                if (x == -1 || x == 0)
                {
                    // Duoi cau go Bac (bridge_wood_plank_2x2) -> KHONG COLLIDER
                    SetTile(tmWaterVisual, x, 6, hTile);
                }
                else
                {
                    SetTile(tmWater, x, 6, hTile);
                }
            }

            // 4b. Nga ba T-junction tai (12, 6): noi song ngang Bac (Tay) + thac Dong (Bac) + suoi Dong (Nam)
            SetTile(tmWater, 12, 6, "river_modular_r1c3");

            // 4c. Thuong nguon suoi Dong tren cao nguyen Bac (X = 12, Y = 10..14) -> do vao waterfall_river_cascade_2x3
            string[] vRiverTiles = { "river_modular_r0c3", "river_modular_r1c0", "river_modular_r1c2" };
            for (int y = 10; y <= MaxY; y++)
            {
                SetTile(tmWater, 12, y, vRiverTiles[Mathf.Abs(y) % vRiverTiles.Length]);
            }

            // 4d. Suoi Dong chay doc (X = 12, Y = -7..5) -> tach Y = -1..0 duoi cau da sang Visual khong collider
            for (int y = -7; y <= 5; y++)
            {
                string vTile = vRiverTiles[Mathf.Abs(y) % vRiverTiles.Length];
                if (y == -1 || y == 0)
                {
                    // Duoi cau da Dong (bridge_stone_arch_2x2) -> KHONG COLLIDER
                    SetTile(tmWaterVisual, 12, y, vTile);
                }
                else
                {
                    SetTile(tmWater, 12, y, vTile);
                }
            }

            // 4e. Doan suoi thoat Nam tu ho la sen (X = 12, Y = -15..-13)
            // (Y = -9..-8 la waterfall_pond_step_2x2, Y = -12..-10 la lake_lilypad_3x3)
            for (int y = MinY; y <= -13; y++)
            {
                SetTile(tmWater, 12, y, vRiverTiles[Mathf.Abs(y) % vRiverTiles.Length]);
            }

            // =========================================================================
            // 5. VACH DAT PHU CO 2.5D (cliff_earth_tall_r0c0..r2c2 & cliff_earth_low_r0c0..r0c2)
            //    BAT BUOC bo trong tai moi o cau thang (stair_stone_north_2x2 & stair_wood_2x1)
            // =========================================================================
            // 5a. Vach cao Bac (cao 3 o): giat cap nhe giong map1A.png
            //     - Canh Tay (X = -19..-14, Y = 7..9)
            PaintTallCliffSegment(tmCliffs, MinX, -14, 7, capLeft: false, capRight: true);

            //     - Thac Tay nam tai X = -13..-11 (waterfall_cliff_west_3x3) -> khong ve Tilemap_Cliffs

            //     - Them bac giua-Tay (X = -10..-5, Y = 7..9)
            PaintTallCliffSegment(tmCliffs, -10, -5, 7, capLeft: true, capRight: true);

            //     - Lung trung tam lui nhe 1 o len Bac (Y = 8..10) tao them co cho 2 ghe go hai ben duong
            //       Bo trong hoan toan X = -1..0 cho stair_stone_north_2x2 (0 collider chan!)
            PaintTallCliffSegment(tmCliffs, -4, -2, 8, capLeft: true, capRight: true);
            PaintTallCliffSegment(tmCliffs, 1, 3, 8, capLeft: true, capRight: true);

            //     - Them bac giua-Dong (X = 4..11, Y = 7..9)
            PaintTallCliffSegment(tmCliffs, 4, 11, 7, capLeft: true, capRight: true);

            //     - Thac Dong nam tai X = 12 (waterfall_river_cascade_2x3) -> khong ve Tilemap_Cliffs

            //     - Canh Dong (X = 13..18, Y = 7..9)
            PaintTallCliffSegment(tmCliffs, 13, MaxX, 7, capLeft: true, capRight: false);

            // 5b. Vach dat thap ngan Tang 2 (Lang) -> Tang 1 (Bai chien dau Nam) tai Y = -8
            //     Bo trong hoan toan X = -1..0 cho stair_wood_2x1 (0 collider chan!)
            PaintLowCliffSegment(tmCliffs, -11, -2, -8, capLeft: true, capRight: true);
            PaintLowCliffSegment(tmCliffs, 1, 10, -8, capLeft: true, capRight: true);

            //     Doan vach thap trang tri sat ria rung Tay-Nam (giong map1A.png, ngoai loi di)
            PaintLowCliffSegment(tmCliffs, -15, -12, -9, capLeft: true, capRight: true);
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
            // 2. QUANG TRUONG TRUNG TAM (X = -3..2, Y = -3..2)
            // =========================================================================
            Transform plaza = CreateGroup(parent, "Central_Plaza");

            // Gieng da o tam quang truong
            PlaceSprite(plaza, "Well_Plaza_Center", "well_plaza_stone",
                new Vector3(0.0f, -0.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.65f), new Vector2(0f, 0.35f));

            // Sap xanh-trang goc tren-trai (ten that trong JSON: stall_canopy_green)
            PlaceSprite(plaza, "Stall_Plaza_Green", "stall_canopy_green",
                new Vector3(-1.65f, 0.45f, 0f), "Y_Sorted", 0, true, new Vector2(1.55f, 0.75f), new Vector2(0f, 0.45f));

            // Sap do-cam goc duoi-phai (ten that trong JSON: stall_canopy_red)
            PlaceSprite(plaza, "Stall_Plaza_Red", "stall_canopy_red",
                new Vector3(1.65f, -1.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.55f, 0.75f), new Vector2(0f, 0.45f));

            // Bang thong bao goc duoi-trai & ghe go goc tren-phai (khop 1-1 map1A.png)
            PlaceSprite(plaza, "NoticeBoard_Plaza", "notice_board_plaza",
                new Vector3(-1.75f, -2.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.8f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(plaza, "Bench_Plaza_NE", "bench_wood_plaza",
                new Vector3(1.55f, 0.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.55f, 0.45f), new Vector2(0f, 0.25f));

            // Cap den + co xanh danh dau cua Bac & cua Nam quang truong
            PlaceSprite(plaza, "LampBanner_Plaza_NW", "lamp_banner_green_post",
                new Vector3(-2.15f, 2.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.4f), new Vector2(0f, 0.2f));
            PlaceSprite(plaza, "LampBanner_Plaza_NE", "lamp_banner_green_post",
                new Vector3(2.15f, 2.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.4f), new Vector2(0f, 0.2f));
            PlaceSprite(plaza, "BannerFlag_Plaza_SW", "banner_flag_green",
                new Vector3(-2.2f, -3.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.4f), new Vector2(0f, 0.2f));
            PlaceSprite(plaza, "BannerFlag_Plaza_SE", "banner_flag_green",
                new Vector3(2.2f, -3.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.4f), new Vector2(0f, 0.2f));

            // Bien chi duong sang Map 1B canh dau cau da Dong + bia da ben bo Dong
            PlaceSprite(plaza, "Signpost_East_ToMap1B", "signpost_east",
                new Vector3(10.8f, 0.95f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.35f), new Vector2(0f, 0.2f));
            PlaceSprite(plaza, "Tombstone_Waymarker_EastBank", "tombstone_waymarker",
                new Vector3(13.8f, 1.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.4f), new Vector2(0f, 0.25f));

            // =========================================================================
            // 3. CUM NHA TAY-BAC (house_tudor_red_nw + vuon rau ben hong)
            // =========================================================================
            Transform nw = CreateGroup(parent, "Compound_NW_Tudor");

            PlaceSprite(nw, "House_Tudor_Red_NW", "house_tudor_red_nw",
                new Vector3(-5.2f, 1.5f, 0f), "Y_Sorted", 0, true,
                new Vector2(2.6f, 1.6f), new Vector2(0f, 0.85f));

            // Vuon rau hong trai nha NW (X = -9..-8, Y = 1..4)
            PlaceCropGrid(nw, "NW_Cabbage", "crops_cabbage_row", -9, -8, 3, 4);
            PlaceCropGrid(nw, "NW_Carrot", "crops_carrot_row", -9, -8, 1, 2);

            // Hang rao bao gon vuon & hong nha NW (chua rong cua truoc nha X = -6..-4)
            PlaceFenceRect(nw, "Fence_NW", -10, 0, -3, 4,
                skipBottom: x => x >= -6 && x <= -3,
                skipTop: x => x >= -6 && x <= -4);

            // Dao cu gon sat hong nha NW
            PlaceSprite(nw, "NW_Barrels_Left", "barrels_twin_wood",
                new Vector3(-7.05f, 2.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(nw, "NW_Barrels_Right", "barrels_twin_wood",
                new Vector3(-3.35f, 1.75f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(nw, "NW_Crates_Right", "crates_stacked_2",
                new Vector3(-3.35f, 2.75f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(nw, "NW_Bench_Yard", "bench_wood_plaza",
                new Vector3(-6.8f, 0.45f, 0f), "Y_Sorted", 0, true, new Vector2(1.45f, 0.45f), new Vector2(0f, 0.22f));

            // =========================================================================
            // 4. CUM NHA DONG-BAC (house_dormer_red_ne)
            // =========================================================================
            Transform ne = CreateGroup(parent, "Compound_NE_Dormer");

            PlaceSprite(ne, "House_Dormer_Red_NE", "house_dormer_red_ne",
                new Vector3(5.2f, 1.5f, 0f), "Y_Sorted", 0, true,
                new Vector2(2.6f, 1.55f), new Vector2(0f, 0.85f));

            // Hang rao om san ben phai nha NE (chua rong cua nha phia Tay-Nam, khop map1A.png)
            PlaceFenceRect(ne, "Fence_NE", 6, 0, 8, 4,
                skipLeft: _ => true,
                skipTop: x => x == 6);

            PlaceSprite(ne, "NE_Firewood", "firewood_pile_chopped",
                new Vector3(6.85f, 1.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.8f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(ne, "NE_Crates_Upper", "crates_stacked_2",
                new Vector3(7.55f, 2.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(ne, "NE_Crates_Lower", "crates_stacked_2",
                new Vector3(7.65f, 1.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(ne, "NE_LampPost", "lamp_banner_green_post",
                new Vector3(3.35f, 1.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.4f), new Vector2(0f, 0.2f));
            PlaceSprite(ne, "NE_HerbBush_1", "bush_flower_herb",
                new Vector3(3.25f, 4.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(ne, "NE_HerbBush_2", "bush_flower_herb",
                new Vector3(8.75f, 3.85f, 0f), "Y_Sorted", 0, false);

            // =========================================================================
            // 5. CUM NHA TAY-NAM (house_thatch_woodshed_sw + san cui & luong rau nho)
            // =========================================================================
            Transform sw = CreateGroup(parent, "Compound_SW_Woodshed");

            PlaceSprite(sw, "House_Thatch_Woodshed_SW", "house_thatch_woodshed_sw",
                new Vector3(-6.4f, -3.85f, 0f), "Y_Sorted", 0, true,
                new Vector2(2.65f, 1.5f), new Vector2(0f, 0.8f));

            // Luong rau nho truoc rao Nam cua cum SW (nam gon tren Y = -7..-6, cach loi di Y = -5..-4)
            PlaceCropGrid(sw, "SW_Cabbage", "crops_cabbage_row", -6, -4, -7, -6);

            // Hang rao bao san SW (mo cua rong ve phia Dong ra truc duong chinh)
            PlaceFenceRect(sw, "Fence_SW", -10, -7, -3, -2,
                skipRight: y => y >= -5 && y <= -3,
                skipTop: x => x >= -7 && x <= -5);

            PlaceSprite(sw, "SW_Firewood_1", "firewood_pile_chopped",
                new Vector3(-9.05f, -5.85f, 0f), "Y_Sorted", 0, true, new Vector2(0.8f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(sw, "SW_Stump_Oak", "stump_oak",
                new Vector3(-8.85f, -4.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(sw, "SW_Cart_Supply", "cart_supply_empty",
                new Vector3(-3.8f, -3.5f, 0f), "Y_Sorted", 0, true, new Vector2(1.45f, 0.7f), new Vector2(0f, 0.35f));
            PlaceSprite(sw, "SW_LampPost", "lamp_banner_green_post",
                new Vector3(-2.65f, -6.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.4f), new Vector2(0f, 0.2f));

            // =========================================================================
            // 6. CUM NHA & KHO DONG-NAM (house_cottage_thatch_se + barn_gambrel_red_se + KHU RUONG CHINH)
            // =========================================================================
            Transform se = CreateGroup(parent, "Compound_SE_FarmAndBarn");

            PlaceSprite(se, "House_Cottage_Thatch_SE", "house_cottage_thatch_se",
                new Vector3(4.8f, -3.85f, 0f), "Y_Sorted", 0, true,
                new Vector2(2.45f, 1.45f), new Vector2(0f, 0.8f));

            PlaceSprite(se, "Barn_Gambrel_Red_SE", "barn_gambrel_red_se",
                new Vector3(8.8f, -3.85f, 0f), "Y_Sorted", 0, true,
                new Vector2(2.6f, 1.55f), new Vector2(0f, 0.85f));

            // Khu ruong chinh vuong van (2 hang x 6 cot = 12 luong rau tai Y = -7..-6, cach san cua Y = -5..-4)
            PlaceCropGrid(se, "SE_Farm_Carrots", "crops_carrot_row", 4, 6, -7, -6);
            PlaceCropGrid(se, "SE_Farm_Cabbages", "crops_cabbage_row", 7, 9, -7, -6);

            // Hang rao dong khung gon khu ruong SE (sat mep tren vach thap Y = -7, cua rong phia Tay ra duong chinh)
            PlaceFenceRect(se, "Fence_SE_Farm", 3, -7, 10, -2,
                skipLeft: y => y >= -5 && y <= -2,
                skipTop: x => x >= 3 && x <= 10);

            // Dao cu nong trai giua nha & nha kho
            PlaceSprite(se, "SE_Barrels_1", "barrels_twin_wood",
                new Vector3(6.45f, -3.75f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(se, "SE_Crates_1", "crates_stacked_2",
                new Vector3(7.15f, -3.25f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(se, "SE_Barrels_2", "barrels_twin_wood",
                new Vector3(5.35f, -4.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(se, "SE_LampPost", "lamp_banner_green_post",
                new Vector3(3.1f, -4.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.45f, 0.4f), new Vector2(0f, 0.2f));
        }

        private static void PlaceCropGrid(Transform parent, string prefix, string spriteName, int x0, int x1, int y0, int y1)
        {
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    PlaceSprite(parent, $"{prefix}_{x}_{y}", spriteName,
                        new Vector3(x + 0.5f, y + 0.5f, 0f), "Props_Low", 3, false);
                }
            }
        }

        private static void PlaceFenceRect(
            Transform parent,
            string prefix,
            int minX,
            int minY,
            int maxX,
            int maxY,
            Func<int, bool> skipTop = null,
            Func<int, bool> skipBottom = null,
            Func<int, bool> skipLeft = null,
            Func<int, bool> skipRight = null)
        {
            // Canh tren & duoi
            for (int x = minX; x <= maxX; x++)
            {
                bool isLeftCorner = (x == minX);
                bool isRightCorner = (x == maxX);

                if (skipTop == null || !skipTop(x))
                {
                    string sp = isLeftCorner ? "fence_corner_TL" : (isRightCorner ? "fence_corner_TR" : "fence_H");
                    PlaceSprite(parent, $"{prefix}_T_{x}", sp,
                        new Vector3(x + 0.5f, maxY + 0.1f, 0f), "Y_Sorted", 0, true,
                        new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
                }

                if (skipBottom == null || !skipBottom(x))
                {
                    bool isEndPost = !isLeftCorner && !isRightCorner && skipBottom != null && (skipBottom(x - 1) || skipBottom(x + 1));
                    string sp = isLeftCorner ? "fence_corner_BL" : (isRightCorner ? "fence_corner_BR" : (isEndPost ? "fence_post_end" : "fence_H"));
                    PlaceSprite(parent, $"{prefix}_B_{x}", sp,
                        new Vector3(x + 0.5f, minY + 0.05f, 0f), "Y_Sorted", 0, true,
                        new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
                }
            }

            // Canh trai & phai (bo 2 goc da dat)
            for (int y = minY + 1; y <= maxY - 1; y++)
            {
                if (skipLeft == null || !skipLeft(y))
                {
                    PlaceSprite(parent, $"{prefix}_L_{y}", "fence_V",
                        new Vector3(minX + 0.5f, y + 0.05f, 0f), "Y_Sorted", 0, true,
                        new Vector2(0.35f, 0.95f), new Vector2(0f, 0.45f));
                }

                if (skipRight == null || !skipRight(y))
                {
                    PlaceSprite(parent, $"{prefix}_R_{y}", "fence_V",
                        new Vector3(maxX + 0.5f, y + 0.05f, 0f), "Y_Sorted", 0, true,
                        new Vector2(0.35f, 0.95f), new Vector2(0f, 0.45f));
                }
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
                "tree_oak_wide_3x3",
                "tree_forest_tall_2x3",
                "tree_medium_round_2x2",
                "tree_oak_compact_2x2",
                "tree_birch_slim_2x2"
            };

            // Lop ngoai day dac (X = -18.5 .. -13.5)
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

            // Lop chuyen tiep gan lang (X = -12.8 .. -10.8) - chong tan tu nhien, xen birch & cay nho
            (float x, float y, string sp)[] westEdgeTrees =
            {
                (-11.8f,  3.8f, "tree_oak_wide_3x3"),
                (-12.4f,  1.6f, "tree_medium_round_2x2"),
                (-11.2f,  1.0f, "tree_birch_slim_2x2"),
                (-12.6f, -1.2f, "tree_forest_tall_2x3"),
                (-11.3f, -2.5f, "tree_oak_compact_2x2"),
                (-12.5f, -4.4f, "tree_oak_wide_3x3"),
                (-11.1f, -5.6f, "tree_birch_slim_2x2"),
                (-12.2f, -7.8f, "tree_medium_round_2x2"),
                (-11.0f, -10.2f, "tree_forest_tall_2x3"),
                (-12.5f, -12.0f, "tree_oak_wide_3x3"),
                (-10.5f, -13.2f, "tree_medium_round_2x2"),
                (-8.6f,  -13.8f, "tree_oak_compact_2x2"),
                (-10.8f, -11.4f, "tree_sapling_small"),
                (-10.6f,  2.4f,  "tree_sapling_tiny"),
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
            // 2. RUNG CAO NGUYEN BAC (Y = 10..14) - KHOA KIN RIA TREN & OM 2 THAC NUOC
            // =========================================================================
            Transform northForest = CreateGroup(parent, "North_Plateau_Forest");

            // Rung Tay-Bac (X = -18.5..-3.5, Y = 10.4..13.8)
            for (float y = 10.6f; y <= 13.6f; y += 1.95f)
            {
                for (float x = -18.0f; x <= -4.2f; x += 2.25f)
                {
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 17 + y * 31));
                    float jx = ((idx % 3) - 1) * 0.25f;
                    string sp = canopyTrees[idx % canopyTrees.Length];
                    PlaceTree(northForest, $"NorthNW_Tree_{idx}", sp, new Vector3(x + jx, y, 0f));
                }
            }

            // Rung Dong-Bac (X = 3.8..10.5, Y = 10.4..13.8) & Dong-Bac xa (X = 14.2..17.8)
            for (float y = 10.6f; y <= 13.6f; y += 2.0f)
            {
                for (float x = 4.2f; x <= 10.4f; x += 2.2f)
                {
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 19 + y * 23));
                    string sp = canopyTrees[idx % canopyTrees.Length];
                    PlaceTree(northForest, $"NorthNE_Tree_{idx}", sp, new Vector3(x, y, 0f));
                }
                for (float x = 14.4f; x <= 17.6f; x += 2.0f)
                {
                    int idx = Mathf.Abs(Mathf.RoundToInt(x * 23 + y * 17));
                    string sp = canopyTrees[idx % canopyTrees.Length];
                    PlaceTree(northForest, $"NorthFarE_Tree_{idx}", sp, new Vector3(x, y, 0f));
                }
            }

            // Cum da & bui bo dinh 2 thac + bui xanh tren dinh bac vach da (khop map1A.png)
            PlaceSprite(northForest, "WestWaterfall_CapRock_L", "rock_moss_cluster", new Vector3(-12.7f, 9.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "WestWaterfall_CapRock_R", "rock_grey_twin", new Vector3(-10.3f, 9.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "EastWaterfall_CapRock_L", "rock_grey_twin", new Vector3(11.1f, 9.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "EastWaterfall_CapRock_R", "rock_moss_cluster", new Vector3(13.9f, 9.55f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "CliffTop_Bush_West", "bush_double_lush", new Vector3(-7.6f, 9.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "CliffTop_Bush_East", "bush_double_lush", new Vector3(7.4f, 9.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "North_Sapling_L", "tree_sapling_small", new Vector3(-2.8f, 12.2f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "North_Sapling_R", "tree_sapling_small", new Vector3(2.8f, 12.2f, 0f), "Y_Sorted", 0, false);

            // =========================================================================
            // 3. RUNG BO DONG (X = 14..18, chua rong duong Dong Y = -1..0 sang Map 1B) & QUANH HO LA SEN
            // =========================================================================
            Transform eastForest = CreateGroup(parent, "East_Orchard_And_LakeShore");

            (float x, float y, string sp)[] eastTrees =
            {
                // Bo Dong phia tren duong sang 1B (Y = 2..5)
                (15.2f,  4.4f, "tree_medium_round_2x2"),
                (17.2f,  4.2f, "tree_oak_wide_3x3"),
                (14.6f,  2.2f, "tree_sapling_small"),
                (16.6f,  2.1f, "tree_oak_compact_2x2"),
                (17.8f,  1.8f, "tree_birch_slim_2x2"),
                // Bo Dong phia duoi duong sang 1B (Y = -14..-3)
                (15.0f, -3.4f, "tree_sapling_small"),
                (16.9f, -3.2f, "tree_oak_compact_2x2"),
                (15.4f, -5.8f, "tree_medium_round_2x2"),
                (17.4f, -6.0f, "tree_forest_tall_2x3"),
                (15.6f, -8.8f, "tree_birch_slim_2x2"),
                (17.3f, -9.2f, "tree_oak_wide_3x3"),
                (15.2f, -12.2f, "tree_sapling_small"),
                (17.1f, -12.8f, "tree_medium_round_2x2"),
                (14.4f, -14.0f, "tree_oak_compact_2x2"),
                // Cay nho diem giua suoi Dong va khu nha/ruong
                (10.4f,  4.1f, "tree_birch_slim_2x2"),
                (10.5f,  2.2f, "tree_sapling_tiny"),
                (9.2f,  -10.4f, "tree_sapling_small"),
                (9.6f,  -13.2f, "tree_oak_compact_2x2"),
                (7.8f,  -13.6f, "tree_sapling_small")
            };
            for (int i = 0; i < eastTrees.Length; i++)
            {
                PlaceTree(eastForest, $"EastTree_{i}", eastTrees[i].sp, new Vector3(eastTrees[i].x, eastTrees[i].y, 0f));
            }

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
            PlaceSprite(campLeft, "Campfire_South", "campfire_ring_stone",
                new Vector3(-4.85f, -11.25f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(campLeft, "WeaponRack_South", "weapon_rack_wood",
                new Vector3(-5.25f, -12.65f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(campLeft, "SouthCliff_Bush_L", "bush_round_lush",
                new Vector3(-2.15f, -8.55f, 0f), "Y_Sorted", 0, false);

            // Hang rao doc khoa mep trai bai Nam (khop map1A.png)
            for (int y = -14; y <= -9; y++)
            {
                string sp = (y == -14) ? "fence_corner_BL" : "fence_V";
                PlaceSprite(campLeft, $"SouthYard_WestFence_{y}", sp,
                    new Vector3(-6.5f, y + 0.1f, 0f), "Y_Sorted", 0, true, new Vector2(0.35f, 0.95f), new Vector2(0f, 0.45f));
            }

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

            // Rao trai (X = -6..-3) + coc ket o X = -2
            for (int x = -6; x <= -3; x++)
            {
                PlaceSprite(southBorder, $"SouthFence_L_{x}", "fence_H",
                    new Vector3(x + 0.5f, -14.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            }
            PlaceSprite(southBorder, "SouthFence_L_EndPost", "fence_post_end",
                new Vector3(-2.15f, -14.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.4f, 0.35f), new Vector2(0f, 0.2f));

            // Rao phai (X = 2..5) + coc ket o X = 1
            PlaceSprite(southBorder, "SouthFence_R_EndPost", "fence_post_end",
                new Vector3(2.15f, -14.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.4f, 0.35f), new Vector2(0f, 0.2f));
            for (int x = 2; x <= 5; x++)
            {
                PlaceSprite(southBorder, $"SouthFence_R_{x}", "fence_H",
                    new Vector3(x + 0.5f, -14.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.95f, 0.35f), new Vector2(0f, 0.2f));
            }

            // Bui & cay khoa mem hai ben cua Nam
            PlaceSprite(southBorder, "SouthGate_Bush_L", "bush_round_lush", new Vector3(-2.45f, -14.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(southBorder, "SouthGate_Bush_R", "bush_round_lush", new Vector3(2.45f, -14.65f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(southBorder, "SouthGate_Bush_FarR", "bush_double_lush", new Vector3(6.8f, -14.45f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(southBorder, "SouthGate_Tombstone", "tombstone_waymarker", new Vector3(-2.95f, -13.6f, 0f), "Y_Sorted", 0, true, new Vector2(0.55f, 0.4f), new Vector2(0f, 0.22f));
        }

        #endregion

        #region 05_Canopy_And_Shadows

        private static void BuildSubtleShadowsAndSunbeams(Transform parent)
        {
            // KHONG dat cac lop Shadow_Canopy_* toi/duc len lang!
            // Chi dat bong tiep dat tinh te (alpha 0.18-0.22) de tach do cao 2.5D & tia nang cuc nhe (alpha 0.09-0.11).

            Transform cliffShadows = CreateGroup(parent, "Subtle_Cliff_Base_Shadows");
            Color cliffShadowTint = new Color(0.18f, 0.22f, 0.14f, 0.20f);

            // Bong chan vach Bac (doc Y = 7.0 & 8.0)
            float[] northShadowXs = { -16.5f, -14.5f, -8.5f, -6.0f, 6.0f, 9.0f, 15.5f };
            for (int i = 0; i < northShadowXs.Length; i++)
            {
                PlaceOverlay(cliffShadows, $"CliffShadow_North_{i}", "shadow_cliff_edge_h",
                    new Vector3(northShadowXs[i], 7.05f, 0f), "GroundDetail", 3, cliffShadowTint, new Vector3(1.1f, 0.55f, 1f));
            }
            PlaceOverlay(cliffShadows, "CliffShadow_Recess_L", "shadow_cliff_edge_h",
                new Vector3(-3.0f, 8.05f, 0f), "GroundDetail", 3, cliffShadowTint, new Vector3(1.1f, 0.55f, 1f));
            PlaceOverlay(cliffShadows, "CliffShadow_Recess_R", "shadow_cliff_edge_h",
                new Vector3(2.2f, 8.05f, 0f), "GroundDetail", 3, cliffShadowTint, new Vector3(1.1f, 0.55f, 1f));

            // Bong chan vach thap Tang 2 -> Tang 1 (doc Y = -8.05, tru cau thang giua X = -1..0)
            float[] lowCliffShadowXs = { -9.0f, -5.5f, -2.5f, 2.5f, 5.8f, 8.8f };
            for (int i = 0; i < lowCliffShadowXs.Length; i++)
            {
                PlaceOverlay(cliffShadows, $"CliffShadow_Terrace_{i}", "shadow_cliff_edge_h",
                    new Vector3(lowCliffShadowXs[i], -8.08f, 0f), "GroundDetail", 3, cliffShadowTint, new Vector3(1.15f, 0.5f, 1f));
            }

            // Bong tiep dat cuc nhe (alpha = 0.19) duoi cac dao cu doc lap chinh
            Transform propShadows = CreateGroup(parent, "Subtle_Prop_Grounding_Shadows");
            Color propShadowTint = new Color(0.15f, 0.20f, 0.12f, 0.19f);

            (Vector3 pos, Vector3 scale)[] softShadows =
            {
                (new Vector3( 0.0f,  -0.35f, 0f), new Vector3(1.05f, 0.65f, 1f)), // Well
                (new Vector3(-1.65f,  0.45f, 0f), new Vector3(1.55f, 0.75f, 1f)), // Stall Green
                (new Vector3( 1.65f, -1.95f, 0f), new Vector3(1.55f, 0.75f, 1f)), // Stall Red
                (new Vector3(-3.8f,  -3.5f,  0f), new Vector3(1.45f, 0.7f,  1f)), // Cart SW
                (new Vector3( 4.55f, -9.65f, 0f), new Vector3(1.45f, 0.7f,  1f)), // Cart South
                (new Vector3(-4.15f, -9.85f, 0f), new Vector3(0.75f, 0.45f, 1f)), // Dummy
                (new Vector3(-5.2f,   1.55f, 0f), new Vector3(2.8f,  0.95f, 1f)), // House NW
                (new Vector3( 5.2f,   1.55f, 0f), new Vector3(2.8f,  0.95f, 1f)), // House NE
                (new Vector3(-6.4f,  -3.8f,  0f), new Vector3(2.8f,  0.95f, 1f)), // House SW
                (new Vector3( 4.8f,  -3.8f,  0f), new Vector3(2.6f,  0.9f,  1f)), // Cottage SE
                (new Vector3( 8.8f,  -3.8f,  0f), new Vector3(2.8f,  0.95f, 1f))  // Barn SE
            };
            for (int i = 0; i < softShadows.Length; i++)
            {
                PlaceOverlay(propShadows, $"PropShadow_{i}", "shadow_prop_soft_32",
                    softShadows[i].pos, "GroundDetail", 3, propShadowTint, softShadows[i].scale);
            }

            // Tia nang ban ngay cuc nhe (alpha = 0.09-0.11, am ap, khong lam chay hay duc mau)
            Transform sunbeams = CreateGroup(parent, "Light_Daytime_Sunbeams");
            PlaceOverlay(sunbeams, "Sunbeam_Plaza", "sunbeam_diagonal_large",
                new Vector3(0.4f, 0.8f, 0f), "AtmosphereFX", 1, new Color(1.0f, 0.98f, 0.90f, 0.10f), new Vector3(1.1f, 1.1f, 1f));
            PlaceOverlay(sunbeams, "Sunbeam_WestVillage", "sunbeam_diagonal_narrow",
                new Vector3(-6.2f, 2.2f, 0f), "AtmosphereFX", 1, new Color(1.0f, 0.98f, 0.90f, 0.09f), new Vector3(1.0f, 1.0f, 1f));
            PlaceOverlay(sunbeams, "Sunbeam_EastBridge", "sunbeam_diagonal_narrow",
                new Vector3(9.5f, -0.5f, 0f), "AtmosphereFX", 1, new Color(1.0f, 0.98f, 0.90f, 0.10f), new Vector3(1.0f, 1.0f, 1f));
        }

        #endregion

        #region 06_Atmosphere_And_VoidFog

        private static void BuildAtmosphereAndVoidFog(Transform parent)
        {
            // 1. FX nuoc lanh lan (bot thac, anh sang mat nuoc)
            Transform waterFx = CreateGroup(parent, "Water_FX");
            PlaceOverlay(waterFx, "WaterfallFoam_West", "fx_waterfall_foam_0", new Vector3(-11.5f, 6.75f, 0f), "Water", 4, new Color(1f, 1f, 1f, 0.85f), Vector3.one);
            PlaceOverlay(waterFx, "WaterfallFoam_East", "fx_waterfall_foam_1", new Vector3(12.5f, 7.15f, 0f), "Water", 4, new Color(1f, 1f, 1f, 0.85f), Vector3.one);
            PlaceOverlay(waterFx, "WaterfallFoam_Pond", "fx_waterfall_foam_2", new Vector3(12.5f, -8.85f, 0f), "Water", 4, new Color(1f, 1f, 1f, 0.85f), new Vector3(0.85f, 0.85f, 1f));

            PlaceOverlay(waterFx, "WaterSparkle_RiverL", "fx_water_sparkle_0", new Vector3(-6.5f, 6.5f, 0f), "Water", 5, Color.white, Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_RiverR", "fx_water_sparkle_1", new Vector3(6.5f, 6.5f, 0f), "Water", 5, Color.white, Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_Stream", "fx_water_sparkle_2", new Vector3(12.5f, -3.5f, 0f), "Water", 5, Color.white, Vector3.one);
            PlaceOverlay(waterFx, "WaterSparkle_Lake", "fx_water_sparkle_0", new Vector3(12.5f, -10.5f, 0f), "Water", 5, Color.white, Vector3.one);

            // 2. Bui nang nhe
            Transform ambientFx = CreateGroup(parent, "AmbientFX");
            PlaceOverlay(ambientFx, "DustMotes_Plaza", "fx_dust_motes_sun_0",
                new Vector3(0.0f, 0.2f, 0f), "AtmosphereFX", 2, new Color(1f, 1f, 1f, 0.35f), Vector3.one);

            // 3. VoidFog_PreSword (THU GON, dat chat ngay ben trong/sau khe cong gate_arch_ruined_north + BoxCollider2D)
            GameObject preSwordObj = new GameObject("VoidFog_PreSword");
            preSwordObj.transform.SetParent(parent, false);
            preSwordObj.transform.position = new Vector3(0.0f, 11.45f, 0f);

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

            // 4. VoidFog_PreBoss (DAY HOAN TOAN RA 4 GOC NGOAI CUNG, alpha rat thap 0.14-0.16, KHONG cham vao lang!)
            GameObject preBossObj = new GameObject("VoidFog_PreBoss");
            preBossObj.transform.SetParent(parent, false);

            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_NW", "void_fog_vignette_corner",
                new Vector3(-17.8f, 13.6f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.16f), new Vector3(1.45f, 1.35f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_NE", "void_fog_vignette_corner",
                new Vector3(16.8f, 13.6f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.16f), new Vector3(-1.45f, 1.35f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_SW", "void_fog_vignette_corner",
                new Vector3(-17.8f, -14.0f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.14f), new Vector3(1.45f, -1.35f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_SE", "void_fog_vignette_corner",
                new Vector3(16.8f, -14.0f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.14f), new Vector3(-1.45f, -1.35f, 1f));
        }

        #endregion

        #region 07_Interactables_And_Spawns

        private static void BuildInteractablesAndSpawns(Transform parent)
        {
            Transform spawns = CreateGroup(parent, "Player_Spawns");
            CreateMarker(spawns, "Spawn_FromSouth", new Vector3(0.0f, -13.6f, 0f));
            CreateMarker(spawns, "Spawn_FromMap1B", new Vector3(10.2f, 0.0f, 0f));
            CreateMarker(spawns, "Spawn_FromMap1C", new Vector3(0.0f, 10.1f, 0f));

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
            CreateTriggerZone(portals, "Portal_To_Map1B", new Vector3(18.2f, 0.0f, 0f), new Vector2(1.2f, 2.4f));
            CreateTriggerZone(portals, "Portal_To_Map1C", new Vector3(0.0f, 14.3f, 0f), new Vector2(2.6f, 1.1f));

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

            // 2. Nap EnvironmentFX (chi dung cho bong tiep dat nhe, tia nang nhe, FX nuoc & VoidFog)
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

        private static void CreateTriggerZone(Transform parent, string name, Vector3 position, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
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
