using System;
using System.Collections.Generic;
using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Unity 6.3 LTS Scene Builder cho Map 1C - Tien Sanh Dai Tho Co (Assets/_Game/Scenes/Map1C_TempleGate.unity).
    /// Su dung bo asset 64px dong nhat:
    ///   - chapter1_moc_khe_temple_gate_64px (91 slices, PPU = 64)
    ///   - VFX_TeleportPortal.prefab (128x128, Sprite-Unlit-Default, default: dormant_pulse)
    ///   - Prop_TempleBrazier.prefab (64x64, default: void_flame)
    ///   - Boss_Guardian.prefab (64x64, inactive tai chan tuong cho cutscene thuc tinh)
    ///   - EnvironmentFX (bong tiep dat nhe & bui suong mo)
    /// KHONG sua doi hoac ghi de Map 1A / Map 1B.
    /// Menu: ThungLungVanMoc/4. Build Map 1C (Temple Gate)
    /// </summary>
    public static class BuildMap1CEditor
    {
        private const string ScenePath = "Assets/_Game/Scenes/Map1C_TempleGate.unity";
        private const string TilesFolder1C = "Assets/_Game/Art/Tiles/MocKheTempleGate64";

        // Pham vi luoi 36 x 26 tiles (PPU = 64, 1 tile = 1x1 world unit, tam cot X=0 -> world X=0.5, hang Y=-1 -> world Y=-0.5)
        private const int MinX = -18;
        private const int MaxX = 17;
        private const int MinY = -13;
        private const int MaxY = 12;

        // Toa do chuan cho cum tuong Thu Ve Tha Hoa (dung chung cho 3 trang thai tuong, Boss_Guardian & Boss_Guardian_Spawn)
        private static readonly Vector3 GuardianStatueFootPos = new Vector3(3.9f, -1.25f, 0f);
        private static readonly Vector3 TeleportDaisCenterPos = new Vector3(0.5f, -0.5f, 0f);

        private static readonly string[] FxSheetPaths =
        {
            "Assets/_Game/Art/EnvironmentFX/atmosphere_animated_fx_32px.png",
            "Assets/_Game/Art/EnvironmentFX/atmosphere_canopy_overlays_32px.png"
        };

        private static Dictionary<string, Sprite> _sprites;
        private static Dictionary<string, Tile> _tileCache;
        private static HashSet<string> _missingSprites;

        // Tham chieu cho Boss_Guardian_Spawn trong 07_Interactables_And_Spawns
        private static GameObject _bossGuardianInstanceRef;
        private static GameObject _dormantStatueRef;
        private static GameObject _awakeningStatueRef;
        private static GameObject _emptyPedestalRef;

        [MenuItem("ThungLungVanMoc/4. Build Map 1C (Temple Gate)", priority = 4)]
        public static void BuildMap1C()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Loading 64px Temple Gate sprites, prefabs & FX...", 0.1f);
                _sprites = LoadAllSprites();
                _tileCache = new Dictionary<string, Tile>(StringComparer.Ordinal);
                _missingSprites = new HashSet<string>(StringComparer.Ordinal);
                _bossGuardianInstanceRef = null;
                _dormantStatueRef = null;
                _awakeningStatueRef = null;
                _emptyPedestalRef = null;

                bool prefabsMissing =
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.TeleportPortalVfxPrefabPath) == null ||
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.TempleBrazierPrefabPath) == null ||
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.BossGuardianPrefabPath) == null;

                if (!_sprites.ContainsKey("blight_soil_r0c0") ||
                    !_sprites.ContainsKey("courtyard_wall_r0c0") ||
                    !_sprites.ContainsKey("gate_chapter2_sealed_64") ||
                    !_sprites.ContainsKey("teleport_dais_void_64") ||
                    prefabsMissing)
                {
                    Debug.Log("[BuildMap1CEditor] Phat hien sprite/prefab Map 1C chua khoi tao -> Tu dong chay PixelArtSetupTool...");
                    PixelArtSetupTool.RunSetupAll();
                    _sprites = LoadAllSprites();
                }

                PixelArtSetupTool.ConfigureSortingLayers();
                PixelArtSetupTool.ConfigureYSorting();

                EnsureFolderPath(TilesFolder1C);
                EnsureFolderPath("Assets/_Game/Scenes");

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Creating scene & cool violet-slate lighting...", 0.2f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                SetupCameraAndLighting();

                // 7 nhom Hierarchy chuan dong bo voi Map 1A & Map 1B
                GameObject grp01 = new GameObject("01_Grid_And_Tilemaps");
                GameObject grp02 = new GameObject("02_Buildings_And_Structures");
                GameObject grp03 = new GameObject("03_Nature_And_Forest");
                GameObject grp04 = new GameObject("04_CombatYard_Props");
                GameObject grp05 = new GameObject("05_Canopy_And_Shadows");
                GameObject grp06 = new GameObject("06_Atmosphere_And_VoidFog");
                GameObject grp07 = new GameObject("07_Interactables_And_Spawns");

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Painting blight soil, organic mud, cobble path, cliffs & octagonal courtyard...", 0.38f);
                BuildTilemaps(grp01.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Building gates, teleport dais, animated braziers, pillars & guardian statue...", 0.56f);
                BuildGatesCourtyardAndShrine(grp02.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Populating corrupted forest, ponds, crystals, thorns & void roots...", 0.72f);
                BuildCorruptedForestAndPonds(grp03.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Placing Mira's backpack, journal page & courtyard storytelling props...", 0.82f);
                BuildStorytellingProps(grp04.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Framing continuous perimeter dark canopy & subtle grounding shadows...", 0.88f);
                BuildCanopyAndShadows(grp05.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Adding soft pond/corner mist & ambient void motes...", 0.94f);
                BuildMistAndAtmosphere(grp06.transform);

                EditorUtility.DisplayProgressBar("Build Map 1C (Temple Gate)", "Wiring 07_Interactables_And_Spawns & sealed bounds...", 0.97f);
                BuildInteractablesAndSpawns(grp07.transform);

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    int tileAssetCount = AssetDatabase.FindAssets("t:Tile", new[] { TilesFolder1C }).Length;
                    Debug.Log(
                        $"[BuildMap1CEditor] Da dung thanh cong Map 1C tai: {ScenePath}\n" +
                        $"- Tong sprite da nap (TempleGate64 + FX): {_sprites.Count} sprites | Tile .asset trong {TilesFolder1C}: {tileAssetCount}.\n" +
                        $"- Prefabs su dung: VFX_TeleportPortal (dormant_pulse, Sprite-Unlit-Default), 4x Prop_TempleBrazier (void_flame), Boss_Guardian (inactive tai chan tuong).\n" +
                        $"- Global Light 2D: #D6CEE6, Intensity = 0.90 | Missing sprites: {_missingSprites.Count}.");
                }
                else
                {
                    Debug.LogError($"[BuildMap1CEditor] Loi khi luu Scene: {ScenePath}");
                }

                if (_missingSprites.Count > 0)
                {
                    Debug.LogWarning("[BuildMap1CEditor] Cac sprite khong tim thay: " + string.Join(", ", _missingSprites));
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
            camObj.transform.position = new Vector3(0.5f, -0.5f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.5f;
            cam.backgroundColor = new Color(0.14f, 0.12f, 0.18f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;

            // Global Light 2D: tong tim-xam lanh de nhin, ro net (#D6CEE6, Intensity = 0.90)
            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D globalLight = lightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.90f;
            globalLight.color = new Color(214f / 255f, 206f / 255f, 230f / 255f, 1f); // #D6CEE6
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
            Tilemap tmMudAndPath = CreateTilemap(gridObj.transform, "Tilemap_GroundDetail", "GroundDetail", 1, false);
            Tilemap tmCourtyardFloor = CreateTilemap(gridObj.transform, "Tilemap_CourtyardFloor", "GroundDetail", 2, false);
            Tilemap tmCourtyardWalls = CreateTilemap(gridObj.transform, "Tilemap_CourtyardWalls", "Props_Low", 1, false);
            Tilemap tmCliffs = CreateTilemap(gridObj.transform, "Tilemap_Cliffs", "Props_Low", 2, true);

            // =========================================================================
            // 1. NEN DAT THA HOA (blight_soil_r0c0..r1c2 - ngau nhien tranh lap luoi)
            // =========================================================================
            string[] plainSoil = { "blight_soil_r0c0", "blight_soil_r0c1", "blight_soil_r1c2" };

            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    int hash = Mathf.Abs((x * 73856093) ^ (y * 19349663) ^ ((x + y) * 83492791));
                    int mod = hash % 100;
                    string tileName;

                    if (mod < 9) tileName = "blight_soil_r0c2";      // Vet nut tim phat sang nhe
                    else if (mod < 21) tileName = "blight_soil_r1c1"; // Soi nho rai rac
                    else if (mod < 36) tileName = "blight_soil_r1c0"; // Reu kho
                    else tileName = plainSoil[(hash / 7) % plainSoil.Length];

                    SetTile(tmGround, x, y, tileName);
                }
            }

            // =========================================================================
            // 2. CAC CUM DAT BUN NHO TU NHIEN (blight_mud_patch_* - tranh hinh chu nhat lon cung)
            //    Bo them lop chuyen tiep bun am quanh va duoi 2 ao nuoc de pha bo khung vuong
            // =========================================================================
            PaintOrganicMudCluster(tmMudAndPath, -6, -9, -4, -8); // Canh trai duong Nam
            PaintOrganicMudCluster(tmMudAndPath,  7, -9,  9, -8); // Canh phai duong Nam
            PaintOrganicMudCluster(tmMudAndPath, -11, 2, -10, 3); // Tay-Bac gan ao trai
            PaintOrganicMudCluster(tmMudAndPath,  10, -4, 11, -3); // Dong-Nam gan ao phai

            // Lop dat bun chuyen tiep bo mem bo ao Tay (-13.2, -1.8) & ao Dong (13.8, -1.8)
            PaintOrganicMudCluster(tmMudAndPath, -15, -4, -12, -1);
            PaintOrganicMudCluster(tmMudAndPath, -13, -3, -11, -2);
            PaintOrganicMudCluster(tmMudAndPath,  12, -4,  15, -1);
            PaintOrganicMudCluster(tmMudAndPath,  11, -3,  13, -2);

            // =========================================================================
            // 3. DUONG LAT DA CUOI (cobble_path_*) TRUC NAM -> SAN BAT GIAC -> CONG BAC
            // =========================================================================
            // Doan Nam: tu cua Nam (Y = -13) qua cong do nat len cua Nam san bat giac (Y = -6)
            for (int y = MinY; y <= -6; y++)
            {
                string centerTile = (Mathf.Abs(y) % 2 == 0) ? "cobble_path_r0c0" : "cobble_path_r0c2";
                SetTile(tmMudAndPath, 0, y, centerTile);
                if (y == -10 || y == -7)
                {
                    SetTile(tmMudAndPath, -1, y, "cobble_path_r1c2");
                    SetTile(tmMudAndPath,  1, y, "cobble_path_r1c2");
                }
            }

            // Doan Bac: tu cua Bac san bat giac (Y = 4) thang toi cong Chapter 2 (Y = 7)
            for (int y = 4; y <= 7; y++)
            {
                string centerTile = (y == 7) ? "cobble_path_r1c0" : ((y % 2 == 0) ? "cobble_path_r0c2" : "cobble_path_r0c0");
                SetTile(tmMudAndPath, 0, y, centerTile);
                if (y == 5 || y == 6)
                {
                    SetTile(tmMudAndPath, -1, y, "cobble_path_r1c2");
                    SetTile(tmMudAndPath,  1, y, "cobble_path_r1c2");
                }
            }

            // =========================================================================
            // 4. SAN DAI BAT GIAC (X = -6..6, Y = -5..3, tam (0.5, -0.5))
            //    courtyard_wall_* + courtyard_gate_T (0, 3) & courtyard_gate_B (0, -5)
            //    Lat trong tu nhien bang floor_clean / floor_mossy / floor_void_cracked / floor_heavily_broken
            // =========================================================================
            const int cyMinX = -6;
            const int cyMaxX = 6;
            const int cyMinY = -5;
            const int cyMaxY = 3;

            // 4a. San da noi that (X = -5..5, Y = -4..2)
            for (int y = cyMinY + 1; y <= cyMaxY - 1; y++)
            {
                for (int x = cyMinX + 1; x <= cyMaxX - 1; x++)
                {
                    int hash = Mathf.Abs((x * 48611) ^ (y * 97213) ^ ((x - y) * 15485863));
                    int roll = hash % 100;
                    // Giua san gan be dich chuyen uu tien da sach/nut nhe cho gon mat
                    bool nearCenter = (Mathf.Abs(x) <= 2 && Mathf.Abs(y + 1) <= 1);
                    string floorTile;

                    if (nearCenter)
                    {
                        floorTile = (roll < 72) ? "floor_clean" : (roll < 88 ? "floor_void_cracked" : "floor_mossy");
                    }
                    else
                    {
                        if (roll < 48) floorTile = "floor_clean";
                        else if (roll < 70) floorTile = "floor_mossy";
                        else if (roll < 86) floorTile = "floor_void_cracked";
                        else floorTile = "floor_heavily_broken";
                    }

                    SetTile(tmCourtyardFloor, x, y, floorTile);
                }
            }

            // 4b. Hai cua ra vao cua san bat giac (dat tren Tilemap_CourtyardFloor, KHONG collider -> di thong 100%)
            SetTile(tmCourtyardFloor, 0, cyMaxY, "courtyard_gate_T");
            SetTile(tmCourtyardFloor, 0, cyMinY, "courtyard_gate_B");

            // 4c. 8 canh tuong da bat giac (courtyard_wall_r0c0..r2c2)
            for (int x = cyMinX; x <= cyMaxX; x++)
            {
                if (x != 0)
                {
                    string topTile = (x == cyMinX) ? "courtyard_wall_r0c0" : (x == cyMaxX ? "courtyard_wall_r0c2" : "courtyard_wall_r0c1");
                    string botTile = (x == cyMinX) ? "courtyard_wall_r2c0" : (x == cyMaxX ? "courtyard_wall_r2c2" : "courtyard_wall_r2c1");
                    SetTile(tmCourtyardWalls, x, cyMaxY, topTile);
                    SetTile(tmCourtyardWalls, x, cyMinY, botTile);
                }
            }
            for (int y = cyMinY + 1; y <= cyMaxY - 1; y++)
            {
                SetTile(tmCourtyardWalls, cyMinX, y, "courtyard_wall_r1c0");
                SetTile(tmCourtyardWalls, cyMaxX, y, "courtyard_wall_r1c2");
            }

            // =========================================================================
            // 5. VACH DA THA HOA BAC GIAT CAP (cliff_corrupted_tall_* & cliff_corrupted_low_*)
            //    Chua khoang X = -1..2 (4 o) de dat khit gate_chapter2_sealed_64 (256x192)
            // =========================================================================
            // Vach cao 3 tang Bac (Y = 7..9)
            PaintTallCorruptedCliff(tmCliffs, MinX, -2, 7, capLeft: false, capRight: true);
            PaintTallCorruptedCliff(tmCliffs, 3, MaxX, 7, capLeft: true, capRight: false);

            // 4 mui bac vach thap (Y = 6) giong bo cuc giat cap trong map1C.png
            PaintLowCorruptedCliff(tmCliffs, MinX, -14, 6, capLeft: false, capRight: true);
            PaintLowCorruptedCliff(tmCliffs, -9, -4, 6, capLeft: true, capRight: true);
            PaintLowCorruptedCliff(tmCliffs, 5, 10, 6, capLeft: true, capRight: true);
            PaintLowCorruptedCliff(tmCliffs, 14, MaxX, 6, capLeft: true, capRight: false);
        }

        private static void PaintOrganicMudCluster(Tilemap tm, int minX, int minY, int maxX, int maxY)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int row = (y == maxY) ? 0 : (y == minY ? 2 : 1);
                    int col = (x == minX) ? 0 : (x == maxX ? 2 : 1);
                    SetTile(tm, x, y, $"blight_mud_patch_r{row}c{col}");
                }
            }
        }

        private static void PaintTallCorruptedCliff(Tilemap tm, int xStart, int xEnd, int baseY, bool capLeft, bool capRight)
        {
            for (int x = xStart; x <= xEnd; x++)
            {
                int col = 1;
                if (x == xStart && capLeft) col = 0;
                else if (x == xEnd && capRight) col = 2;

                SetTile(tm, x, baseY + 2, $"cliff_corrupted_tall_r0c{col}");
                SetTile(tm, x, baseY + 1, $"cliff_corrupted_tall_r1c{col}");
                SetTile(tm, x, baseY,     $"cliff_corrupted_tall_r2c{col}");
            }
        }

        private static void PaintLowCorruptedCliff(Tilemap tm, int xStart, int xEnd, int y, bool capLeft, bool capRight)
        {
            for (int x = xStart; x <= xEnd; x++)
            {
                int col = 1;
                if (x == xStart && capLeft) col = 0;
                else if (x == xEnd && capRight) col = 2;

                SetTile(tm, x, y, $"cliff_corrupted_low_r0c{col}");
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

            string assetPath = $"{TilesFolder1C}/Tile_{spriteName}.asset";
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

        private static void BuildGatesCourtyardAndShrine(Transform parent)
        {
            // =========================================================================
            // 1. CONG BAC (CHAPTER 2) & CONG NAM DO NAT
            // =========================================================================
            Transform gates = CreateGroup(parent, "Temple_Gates");

            // Cong Bac phong an (active) + ban Purified Open (inactive cung toa do de doi trang thai sau khi ha Boss)
            Vector3 northGatePos = new Vector3(0.5f, 7.0f, 0f);
            PlaceSprite(gates, "Gate_Chapter2_Sealed", "gate_chapter2_sealed_64",
                northGatePos, "Y_Sorted", 0, true, new Vector2(3.8f, 1.5f), new Vector2(0f, 0.85f));

            GameObject purifiedGate = PlaceSprite(gates, "Gate_Chapter2_PurifiedOpen", "gate_chapter2_purified_open_64",
                northGatePos, "Y_Sorted", 0, false);
            if (purifiedGate != null)
            {
                CreateSolidBoundary(purifiedGate.transform, "PurifiedGate_Pillar_L", new Vector3(-1.35f, 0.85f, 0f), new Vector2(1.1f, 1.5f));
                CreateSolidBoundary(purifiedGate.transform, "PurifiedGate_Pillar_R", new Vector3( 1.35f, 0.85f, 0f), new Vector2(1.1f, 1.5f));
                purifiedGate.SetActive(false);
            }

            // Cong Nam do nat (chi chan 2 canh tuong hai ben -> cua giua thong thoang 100%)
            Vector3 southGatePos = new Vector3(0.5f, -9.2f, 0f);
            PlaceSprite(gates, "Gate_South_RuinedEntry", "gate_south_ruined_entry_64",
                southGatePos, "Y_Sorted", 0, false);
            CreateSolidBoundary(gates, "SouthGate_Wall_L", new Vector3(-0.95f, -8.7f, 0f), new Vector2(1.35f, 0.9f));
            CreateSolidBoundary(gates, "SouthGate_Wall_R", new Vector3( 1.95f, -8.7f, 0f), new Vector2(1.35f, 0.9f));

            // =========================================================================
            // 2. COLLIDER VIEN TUONG SAN BAT GIAC (OM SAT MEP NGOAI, CHUA RONG 2 CUA BAC & NAM)
            // =========================================================================
            Transform wallCols = CreateGroup(parent, "Courtyard_Parapet_Colliders");
            // Tuong Bac trai & phai (chua cua mo X = -0.15..1.15)
            CreateSolidBoundary(wallCols, "Wall_North_L", new Vector3(-3.0f, 3.85f, 0f), new Vector2(5.4f, 0.35f));
            CreateSolidBoundary(wallCols, "Wall_North_R", new Vector3( 4.0f, 3.85f, 0f), new Vector2(5.4f, 0.35f));
            // Tuong Nam trai & phai (chua cua mo X = -0.15..1.15)
            CreateSolidBoundary(wallCols, "Wall_South_L", new Vector3(-3.0f, -4.85f, 0f), new Vector2(5.4f, 0.35f));
            CreateSolidBoundary(wallCols, "Wall_South_R", new Vector3( 4.0f, -4.85f, 0f), new Vector2(5.4f, 0.35f));
            // Tuong Tay & Dong
            CreateSolidBoundary(wallCols, "Wall_West", new Vector3(-5.85f, -0.5f, 0f), new Vector2(0.35f, 7.6f));
            CreateSolidBoundary(wallCols, "Wall_East", new Vector3( 6.85f, -0.5f, 0f), new Vector2(0.35f, 7.6f));

            // =========================================================================
            // 3. BE DICH CHUYEN TRUNG TAM (TELEPORT DAIS + RUNE OVERLAY + VFX PREFAB + SOFT LIGHT)
            //    KHONG xep chong slice tinh fx_teleport_* len tren VFX_TeleportPortal.prefab!
            // =========================================================================
            Transform daisGroup = CreateGroup(parent, "Central_Teleport_Dais");

            PlaceSprite(daisGroup, "Teleport_Dais_Void", "teleport_dais_void_64",
                TeleportDaisCenterPos, "Props_Low", 4, false);

            GameObject daisPurified = PlaceSprite(daisGroup, "Teleport_Dais_Purified", "teleport_dais_purified_64",
                TeleportDaisCenterPos, "Props_Low", 4, false);
            if (daisPurified != null) daisPurified.SetActive(false);

            // Lop rune glow dong tam tren mat be
            PlaceOverlay(daisGroup, "Portal_Rune_GlowOverlay", "portal_rune_glow_overlay",
                TeleportDaisCenterPos, "Props_Low", 5, new Color(1f, 1f, 1f, 0.85f), Vector3.one);

            // Prefab VFX_TeleportPortal (dormant_pulse, Sprite-Unlit-Default, AtmosphereFX)
            GameObject portalVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.TeleportPortalVfxPrefabPath);
            if (portalVfxPrefab != null)
            {
                GameObject vfxInst = PrefabUtility.InstantiatePrefab(portalVfxPrefab, daisGroup) as GameObject;
                if (vfxInst != null)
                {
                    vfxInst.name = "VFX_TeleportPortal";
                    vfxInst.transform.position = TeleportDaisCenterPos;
                }
            }

            // PointLight2D tim diu (#B46CFF, Intensity = 0.50, ban kinh vua phai, khong chay sang)
            CreatePointLight(daisGroup, "TeleportDais_PointLight2D", TeleportDaisCenterPos,
                new Color(180f / 255f, 108f / 255f, 255f / 255f, 1f), 0.50f, 0.5f, 3.2f, 0.72f);

            // =========================================================================
            // 4. 4 LO LUA HOAT HOA (Prop_TempleBrazier.prefab) TAI 4 GOC TRONG SAN
            //    KHONG dat slice tinh brazier_stone_void_flame ben duoi vi Prefab da co san lo da + bong!
            // =========================================================================
            Transform braziers = CreateGroup(parent, "Courtyard_Braziers");
            GameObject brazierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.TempleBrazierPrefabPath);
            Color brazierViolet = new Color(180f / 255f, 108f / 255f, 255f / 255f, 1f);

            (string name, Vector3 pos)[] brazierSpots =
            {
                ("TempleBrazier_NW", new Vector3(-3.8f,  2.15f, 0f)),
                ("TempleBrazier_NE", new Vector3( 4.8f,  2.15f, 0f)),
                ("TempleBrazier_SW", new Vector3(-3.8f, -4.15f, 0f)),
                ("TempleBrazier_SE", new Vector3( 4.8f, -4.15f, 0f))
            };

            for (int i = 0; i < brazierSpots.Length; i++)
            {
                if (brazierPrefab != null)
                {
                    GameObject bInst = PrefabUtility.InstantiatePrefab(brazierPrefab, braziers) as GameObject;
                    if (bInst != null)
                    {
                        bInst.name = brazierSpots[i].name;
                        bInst.transform.position = brazierSpots[i].pos;
                        CreatePointLight(bInst.transform, "Brazier_PointLight2D", new Vector3(0f, 0.55f, 0f),
                            brazierViolet, 0.35f, 0.3f, 2.5f, 0.75f);
                    }
                }
            }

            // =========================================================================
            // 5. 4 TRU RUNE DO NAT QUANH VIEN SAN BAT GIAC (pillar_temple_ruined_A/B)
            // =========================================================================
            Transform pillars = CreateGroup(parent, "Courtyard_Rune_Pillars");
            PlaceSprite(pillars, "Pillar_Temple_NW", "pillar_temple_ruined_A", new Vector3(-4.95f,  1.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.32f));
            PlaceSprite(pillars, "Pillar_Temple_NE", "pillar_temple_ruined_B", new Vector3( 5.95f,  1.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.32f));
            PlaceSprite(pillars, "Pillar_Temple_SW", "pillar_temple_ruined_B", new Vector3(-4.95f, -3.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.32f));
            PlaceSprite(pillars, "Pillar_Temple_SE", "pillar_temple_ruined_A", new Vector3( 5.95f, -3.35f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.32f));

            // =========================================================================
            // 6. TUONG THU VE THA HOA BEN PHAI BE DICH CHUYEN (3 TRANG THAI + BOSS INACTIVE CUNG CHAN)
            // =========================================================================
            Transform guardianGroup = CreateGroup(parent, "Guardian_Statue_And_Boss");

            _dormantStatueRef = PlaceSprite(guardianGroup, "Statue_Guardian_Dormant", "statue_guardian_dormant_64",
                GuardianStatueFootPos, "Y_Sorted", 0, true, new Vector2(1.45f, 0.9f), new Vector2(0f, 0.48f));

            _awakeningStatueRef = PlaceSprite(guardianGroup, "Statue_Guardian_Awakening", "statue_guardian_awakening_64",
                GuardianStatueFootPos, "Y_Sorted", 0, true, new Vector2(1.45f, 0.9f), new Vector2(0f, 0.48f));
            if (_awakeningStatueRef != null) _awakeningStatueRef.SetActive(false);

            _emptyPedestalRef = PlaceSprite(guardianGroup, "Statue_Pedestal_Empty", "statue_pedestal_empty_64",
                GuardianStatueFootPos, "Y_Sorted", 0, true, new Vector2(1.45f, 0.75f), new Vector2(0f, 0.4f));
            if (_emptyPedestalRef != null) _emptyPedestalRef.SetActive(false);

            // Boss_Guardian.prefab dat inactive mac dinh ngay tai chan tuong cho cutscene thuc tinh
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

        private static void CreatePointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float innerRadius, float outerRadius, float falloff)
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
        }

        #endregion

        #region 03_Nature_And_Forest

        private static void BuildCorruptedForestAndPonds(Transform parent)
        {
            // =========================================================================
            // 1. HAI AO NUOC O NHIEM HAI BEN SAN (dark_pond_blight_3x3)
            // =========================================================================
            Transform ponds = CreateGroup(parent, "Dark_Blight_Ponds");
            PlaceSprite(ponds, "DarkPond_West", "dark_pond_blight_3x3",
                new Vector3(-13.2f, -1.8f, 0f), "Water", 2, true, new Vector2(2.65f, 2.35f), Vector2.zero);
            PlaceSprite(ponds, "DarkPond_East", "dark_pond_blight_3x3",
                new Vector3(13.8f, -1.8f, 0f), "Water", 2, true, new Vector2(2.65f, 2.35f), Vector2.zero);

            // =========================================================================
            // 2. TINH THE TIM, HANG GAI & GACH VO OM KHIT 4 GOC VAT SAN BAT GIAC
            //    Che muot cac khop noi vuong cua courtyard_wall_* ma KHONG chan trong san hay 2 cua Bac/Nam
            // =========================================================================
            Transform crystalsAndThorns = CreateGroup(parent, "Courtyard_Crystals_And_Thorns");

            // -- Goc Tay-Bac (khop noi (-6,3) -> (-5,3) & (-6,2)) --
            PlaceSprite(crystalsAndThorns, "Crystal_NW_Top",        "crystal_cluster_large", new Vector3(-2.35f,  4.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.1f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(crystalsAndThorns, "Crystal_NW_CornerLarge","crystal_cluster_large", new Vector3(-6.05f,  3.35f, 0f), "Y_Sorted", 0, true, new Vector2(1.0f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(crystalsAndThorns, "Crystal_NW_CornerMed",  "crystal_cluster_med",   new Vector3(-6.45f,  2.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.7f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_NW_CornerArch",   "thorn_bramble_arch",    new Vector3(-5.45f,  3.75f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Rubble_NW_Corner",      "rubble_temple_blocks",  new Vector3(-6.25f,  2.95f, 0f), "Y_Sorted", 0, false);

            // -- Goc Dong-Bac (khop noi (6,3) -> (5,3) & (6,2)) --
            PlaceSprite(crystalsAndThorns, "Crystal_NE_CornerLarge","crystal_cluster_large", new Vector3( 7.05f,  3.35f, 0f), "Y_Sorted", 0, true, new Vector2(1.0f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(crystalsAndThorns, "Crystal_NE_CornerMed",  "crystal_cluster_med",   new Vector3( 7.45f,  2.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.7f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_NE_CornerArch",   "thorn_bramble_arch",    new Vector3( 6.45f,  3.75f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Rubble_NE_Corner",      "rubble_temple_blocks",  new Vector3( 7.25f,  2.95f, 0f), "Y_Sorted", 0, false);

            // -- Goc Tay-Nam (khop noi (-6,-5) -> (-5,-5) & (-6,-4)) --
            PlaceSprite(crystalsAndThorns, "Crystal_SW_CornerLarge","crystal_cluster_large", new Vector3(-6.10f, -4.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.0f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(crystalsAndThorns, "Crystal_SW_CornerMed",  "crystal_cluster_med",   new Vector3(-6.55f, -4.10f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Thorn_SW_CornerH",      "thorn_bramble_H",       new Vector3(-5.35f, -5.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Rubble_SW_Corner",      "rubble_temple_blocks",  new Vector3(-6.35f, -4.55f, 0f), "Y_Sorted", 0, false);

            // -- Goc Dong-Nam (khop noi (6,-5) -> (5,-5) & (6,-4)) --
            PlaceSprite(crystalsAndThorns, "Crystal_SE_CornerLarge","crystal_cluster_large", new Vector3( 7.10f, -4.95f, 0f), "Y_Sorted", 0, true, new Vector2(1.0f, 0.55f), new Vector2(0f, 0.3f));
            PlaceSprite(crystalsAndThorns, "Crystal_SE_CornerMed",  "crystal_cluster_med",   new Vector3( 7.55f, -4.10f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Thorn_SE_CornerH",      "thorn_bramble_H",       new Vector3( 6.35f, -5.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(crystalsAndThorns, "Rubble_SE_Corner",      "rubble_temple_blocks",  new Vector3( 7.35f, -4.55f, 0f), "Y_Sorted", 0, false);

            // Hang gai den bao ngoai cac canh thang cua san (giu thong hoan toan 2 loi di Bac & Nam!)
            PlaceSprite(crystalsAndThorns, "Thorn_North_L",  "thorn_bramble_arch", new Vector3(-3.85f,  4.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.75f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_North_R",  "thorn_bramble_arch", new Vector3( 4.85f,  4.05f, 0f), "Y_Sorted", 0, true, new Vector2(1.75f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_West_Top", "thorn_bramble_V",    new Vector3(-6.75f,  0.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.5f, 1.75f), new Vector2(0f, 0.85f));
            PlaceSprite(crystalsAndThorns, "Thorn_West_Bot", "thorn_bramble_V",    new Vector3(-6.75f, -2.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.5f, 1.75f), new Vector2(0f, 0.85f));
            PlaceSprite(crystalsAndThorns, "Thorn_East_Top", "thorn_bramble_V",    new Vector3( 7.75f,  0.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.5f, 1.75f), new Vector2(0f, 0.85f));
            PlaceSprite(crystalsAndThorns, "Thorn_East_Bot", "thorn_bramble_V",    new Vector3( 7.75f, -2.55f, 0f), "Y_Sorted", 0, true, new Vector2(0.5f, 1.75f), new Vector2(0f, 0.85f));
            PlaceSprite(crystalsAndThorns, "Thorn_South_L",  "thorn_bramble_H",    new Vector3(-3.55f, -5.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.75f, 0.45f), new Vector2(0f, 0.25f));
            PlaceSprite(crystalsAndThorns, "Thorn_South_R",  "thorn_bramble_H",    new Vector3( 4.55f, -5.55f, 0f), "Y_Sorted", 0, true, new Vector2(1.75f, 0.45f), new Vector2(0f, 0.25f));

            // =========================================================================
            // 3. RE CAY THA HOA (void_roots_large_2x2 / void_roots_med_2x2)
            //    Bo them void_roots_med_2x2 om sat 4 goc ngoai cua 2 ao nuoc de pha bo khung vuong
            // =========================================================================
            Transform voidRoots = CreateGroup(parent, "Void_Roots");
            PlaceSprite(voidRoots, "VoidRoots_NW", "void_roots_large_2x2", new Vector3(-9.6f,  3.5f, 0f), "GroundDetail", 3, false);
            PlaceSprite(voidRoots, "VoidRoots_NE", "void_roots_large_2x2", new Vector3(10.0f,  3.7f, 0f), "GroundDetail", 3, false);
            PlaceSprite(voidRoots, "VoidRoots_SW", "void_roots_large_2x2", new Vector3(-9.5f, -7.0f, 0f), "GroundDetail", 3, false);
            PlaceSprite(voidRoots, "VoidRoots_SE1", "void_roots_med_2x2",  new Vector3( 8.6f, -7.2f, 0f), "GroundDetail", 3, false);
            PlaceSprite(voidRoots, "VoidRoots_SE2", "void_roots_med_2x2",  new Vector3(12.2f, -5.5f, 0f), "GroundDetail", 3, false);

            // Re cay bo len mep goc ngoai 2 ao nuoc (Props_Low Order 3 -> nam de nhe len vien vuong cua ao)
            PlaceSprite(voidRoots, "VoidRoots_WestPond_NW", "void_roots_med_2x2", new Vector3(-14.65f, -0.45f, 0f), "Props_Low", 3, false);
            PlaceSprite(voidRoots, "VoidRoots_WestPond_SE", "void_roots_med_2x2", new Vector3(-11.75f, -3.20f, 0f), "Props_Low", 3, false);
            PlaceSprite(voidRoots, "VoidRoots_EastPond_NE", "void_roots_med_2x2", new Vector3( 15.25f, -0.45f, 0f), "Props_Low", 3, false);
            PlaceSprite(voidRoots, "VoidRoots_EastPond_SW", "void_roots_med_2x2", new Vector3( 12.35f, -3.20f, 0f), "Props_Low", 3, false);

            // =========================================================================
            // 4. RUNG KHO THA HOA & BACH DUONG HONG PHIA DONG (KHOP MAP 1C)
            // =========================================================================
            Transform trees = CreateGroup(parent, "Corrupted_Dead_Forest");

            (float x, float y, string sp)[] treeSpots =
            {
                // Cao nguyen Bac (tren vach da Y = 10..11)
                (-16.2f, 10.2f, "dead_tree_tall_2x3"),
                (-13.8f, 10.6f, "dead_tree_void_buds_2x2"),
                (-11.0f, 10.1f, "dead_tree_tall_2x3"),
                (-8.4f,  10.8f, "dead_tree_void_buds_2x2"),
                (-5.6f,  10.2f, "dead_tree_tall_2x3"),
                ( 6.4f,  10.3f, "dead_tree_tall_2x3"),
                ( 9.2f,  10.8f, "dead_tree_void_buds_2x2"),
                (11.8f,  10.2f, "dead_tree_tall_2x3"),
                (14.5f,  10.6f, "dead_tree_void_buds_2x2"),
                (16.6f,  10.1f, "dead_tree_tall_2x3"),

                // Canh Tay (om quanh ao Tay)
                (-16.5f,  4.0f, "dead_tree_tall_2x3"),
                (-11.0f,  4.8f, "dead_tree_void_buds_2x2"),
                (-16.2f,  0.4f, "dead_tree_void_buds_2x2"),
                (-14.0f,  1.2f, "dead_tree_void_buds_2x2"),
                (-15.8f, -4.6f, "dead_tree_tall_2x3"),
                (-16.6f, -7.8f, "dead_tree_tall_2x3"),
                (-14.2f, -8.5f, "dead_tree_void_buds_2x2"),
                (-11.5f, -9.8f, "dead_tree_tall_2x3"),
                (-15.2f, -11.0f,"dead_tree_void_buds_2x2"),
                (-8.8f,  -11.2f,"dead_tree_tall_2x3"),

                // Canh Dong (gom 2 cay bach duong la hong tha hoa dac trung cua map1C.png!)
                (11.2f,  4.6f, "dead_tree_void_buds_2x2"),
                (13.6f,  2.5f, "tree_birch_corrupted_pink_2x2"),
                (15.6f,  4.0f, "tree_birch_corrupted_pink_2x2"),
                (16.5f,  1.8f, "dead_tree_tall_2x3"),
                (12.0f,  0.8f, "dead_tree_tall_2x3"),
                (16.2f, -3.8f, "dead_tree_void_buds_2x2"),
                (16.4f, -7.8f, "dead_tree_tall_2x3"),
                (13.8f, -9.2f, "dead_tree_void_buds_2x2"),
                (11.2f, -10.5f,"dead_tree_tall_2x3"),
                (15.2f, -11.2f,"dead_tree_void_buds_2x2"),
                ( 8.6f, -11.4f,"dead_tree_tall_2x3")
            };

            for (int i = 0; i < treeSpots.Length; i++)
            {
                Vector2 colSize = treeSpots[i].sp.Contains("2x3") ? new Vector2(0.95f, 0.6f) : new Vector2(0.85f, 0.55f);
                PlaceSprite(trees, $"CorruptedTree_{i}", treeSpots[i].sp,
                    new Vector3(treeSpots[i].x, treeSpots[i].y, 0f), "Y_Sorted", 0, true, colSize, new Vector2(0f, 0.35f));
            }

            // =========================================================================
            // 5. CHI TIET THIEN NHIEN THA HOA QUANH AO & VIEN RUNG
            // =========================================================================
            Transform details = CreateGroup(parent, "Blight_Natural_Details");

            // Lau say kho, da gan tim, bui kho & nam om khit bo 2 ao nuoc (pha bo dang khung vuong)
            PlaceSprite(details, "Reeds_WestPond_E",  "reeds_dead", new Vector3(-11.65f, -1.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Reeds_WestPond_W",  "reeds_dead", new Vector3(-14.65f, -2.05f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Reeds_WestPond_S",  "reeds_dead", new Vector3(-13.80f, -3.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Reeds_EastPond_W",  "reeds_dead", new Vector3( 12.25f, -1.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Reeds_EastPond_E",  "reeds_dead", new Vector3( 15.25f, -2.05f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Reeds_EastPond_S",  "reeds_dead", new Vector3( 14.35f, -3.35f, 0f), "Y_Sorted", 0, false);

            // Goc cay muc
            PlaceSprite(details, "Stump_WestPond", "stump_blighted", new Vector3(-11.6f, -3.7f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(details, "Stump_EastPond_N", "stump_blighted", new Vector3(13.2f,  1.2f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(details, "Stump_EastPond_S", "stump_blighted", new Vector3(11.6f, -3.6f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.22f));

            // Da gan tim om sat bo & goc ao + vien rung
            PlaceSprite(details, "Rock_WestPond_NE", "rock_void_veined", new Vector3(-11.85f, -0.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(details, "Rock_WestPond_SW", "rock_void_veined", new Vector3(-14.40f, -3.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(details, "Rock_WestPond_N",  "rock_void_veined", new Vector3(-13.30f, -0.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Rock_EastPond_NW", "rock_void_veined", new Vector3( 12.40f, -0.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(details, "Rock_EastPond_SE", "rock_void_veined", new Vector3( 15.00f, -3.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(details, "Rock_EastPond_N",  "rock_void_veined", new Vector3( 13.90f, -0.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(details, "Rock_EastNorth",   "rock_void_veined", new Vector3( 12.60f,  3.80f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(details, "Rock_SouthWest",   "rock_void_veined", new Vector3( -7.40f,-10.50f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(details, "Rock_SouthEast",   "rock_void_veined", new Vector3(  9.50f,-10.40f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));

            PlaceSprite(details, "Rubble_NorthGate_L", "rubble_temple_blocks", new Vector3(-2.4f, 6.8f, 0f), "Props_Low", 4, false);
            PlaceSprite(details, "Rubble_NorthGate_R", "rubble_temple_blocks", new Vector3( 3.2f, 6.7f, 0f), "Props_Low", 4, false);
            PlaceSprite(details, "Rubble_SouthGate_L", "rubble_temple_blocks", new Vector3(-2.6f, -8.8f, 0f), "Props_Low", 4, false);
            PlaceSprite(details, "Rubble_SouthGate_R", "rubble_temple_blocks", new Vector3( 3.5f, -8.7f, 0f), "Props_Low", 4, false);

            // Bui kho & nam phat sang tim om sat 2 bo ao + vien rung
            (float x, float y, string sp)[] flora =
            {
                (-14.80f, -0.95f, "bush_withered"),
                (-12.60f, -3.45f, "bush_withered"),
                ( 15.35f, -0.95f, "bush_withered"),
                ( 13.20f, -3.45f, "bush_withered"),
                (-15.0f,  2.2f, "bush_withered"),
                (-13.4f, -4.8f, "bush_withered"),
                (-6.5f,   6.6f, "bush_withered"),
                ( 7.5f,   6.6f, "bush_withered"),
                (16.0f,  -0.6f, "bush_withered"),
                (13.5f,  -7.5f, "bush_withered"),
                (-5.2f,  -10.6f,"bush_withered"),
                ( 5.8f,  -10.6f,"bush_withered"),
                (-11.55f, -2.55f, "mushroom_void_glow"),
                (-14.55f, -2.85f, "mushroom_void_glow"),
                ( 12.15f, -2.55f, "mushroom_void_glow"),
                ( 15.15f, -2.85f, "mushroom_void_glow"),
                (-10.8f,  0.2f, "mushroom_void_glow"),
                (-11.2f, -4.5f, "mushroom_void_glow"),
                ( 11.4f, -0.4f, "mushroom_void_glow"),
                ( 14.5f, -4.6f, "mushroom_void_glow"),
                ( -8.5f,  5.2f, "mushroom_void_glow"),
                (  9.2f,  5.0f, "mushroom_void_glow")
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
            // Goc Tay-Nam ben trong san bat giac: Ba lo Mira & Trang nhat ky nam sat nhau (khop 1-1 map1C.png)
            Transform miraClues = CreateGroup(parent, "Mira_Storytelling_Clues");

            PlaceSprite(miraClues, "Prop_Mira_Backpack", "prop_mira_backpack_64",
                new Vector3(-2.35f, -2.55f, 0f), "Y_Sorted", 0, false);

            PlaceSprite(miraClues, "Prop_Journal_Page", "prop_journal_page_64",
                new Vector3(-1.55f, -2.95f, 0f), "Props_Low", 5, false);

            // Manh gach vo nho rai trong san tao chieu sau tich co
            PlaceSprite(miraClues, "Courtyard_Rubble_NW", "rubble_temple_blocks", new Vector3(-2.5f,  1.6f, 0f), "Props_Low", 4, false);
            PlaceSprite(miraClues, "Courtyard_Rubble_SE", "rubble_temple_blocks", new Vector3( 3.2f, -3.1f, 0f), "Props_Low", 4, false);
        }

        #endregion

        #region 05_Canopy_And_Shadows

        private static void BuildCanopyAndShadows(Transform parent)
        {
            // =========================================================================
            // 1. KHUNG TAN CAY RUNG DEN LIEN MACH 4 CANH (KHONG CO DAI ROI RAC)
            // =========================================================================
            Transform canopy = CreateGroup(parent, "Continuous_Void_Canopy_Frame");

            // 4 goc lon khoa chat 4 goc ban do (ha goc Bac xuong ~0.6 don vi de bit kin dai dat tren vach)
            PlaceOverlay(canopy, "Canopy_Void_NW", "canopy_void_NW", new Vector3(-17.0f,  10.95f, 0f), "Canopy", 12, Color.white, new Vector3(1.70f, 1.70f, 1f));
            PlaceOverlay(canopy, "Canopy_Void_NE", "canopy_void_NE", new Vector3( 16.0f,  10.95f, 0f), "Canopy", 12, Color.white, new Vector3(1.70f, 1.70f, 1f));
            PlaceOverlay(canopy, "Canopy_Void_SW", "canopy_void_SW", new Vector3(-17.0f, -12.0f, 0f), "Canopy", 12, Color.white, new Vector3(1.65f, 1.65f, 1f));
            PlaceOverlay(canopy, "Canopy_Void_SE", "canopy_void_SE", new Vector3( 16.0f, -12.0f, 0f), "Canopy", 12, Color.white, new Vector3(1.65f, 1.65f, 1f));

            // Canh Bac ngoai (ha xuong Y = 11.55) + lop tan trong phu kin mep dinh vach trai/phai (Y = 10.45)
            // Giu cong trung tam gate_chapter2_sealed_64 (X = -1.5..2.5, Y = 7.0..10.0) thong thoang 100%
            for (float x = -14.6f; x <= 14.0f; x += 2.4f)
            {
                PlaceOverlay(canopy, $"Canopy_North_{Mathf.RoundToInt(x * 10)}", "canopy_void_edge_N",
                    new Vector3(x, 11.55f, 0f), "Canopy", 10, Color.white, new Vector3(1.50f, 1.45f, 1f));
            }
            for (float x = -15.0f; x <= -3.4f; x += 2.3f)
            {
                PlaceOverlay(canopy, $"Canopy_NorthInnerL_{Mathf.RoundToInt(x * 10)}", "canopy_void_edge_N",
                    new Vector3(x, 10.45f, 0f), "Canopy", 9, Color.white, new Vector3(1.50f, 1.50f, 1f));
            }
            for (float x = 4.4f; x <= 14.8f; x += 2.3f)
            {
                PlaceOverlay(canopy, $"Canopy_NorthInnerR_{Mathf.RoundToInt(x * 10)}", "canopy_void_edge_N",
                    new Vector3(x, 10.45f, 0f), "Canopy", 9, Color.white, new Vector3(1.50f, 1.50f, 1f));
            }

            // Canh Nam lien mach (chua cua mo o giua X = -2.0..3.0 cho cong Nam & duong vao)
            for (float x = -14.6f; x <= -3.4f; x += 2.4f)
            {
                PlaceOverlay(canopy, $"Canopy_SouthL_{Mathf.RoundToInt(x * 10)}", "canopy_void_edge_S",
                    new Vector3(x, -12.65f, 0f), "Canopy", 10, Color.white, new Vector3(1.45f, 1.35f, 1f));
            }
            for (float x = 4.2f; x <= 14.2f; x += 2.4f)
            {
                PlaceOverlay(canopy, $"Canopy_SouthR_{Mathf.RoundToInt(x * 10)}", "canopy_void_edge_S",
                    new Vector3(x, -12.65f, 0f), "Canopy", 10, Color.white, new Vector3(1.45f, 1.35f, 1f));
            }

            // Canh Tay & Dong lien mach (xoay canopy_void_edge_N +-90 do, xep chong khit moi 2.3 don vi)
            for (float y = -9.6f; y <= 9.6f; y += 2.3f)
            {
                GameObject westStrip = PlaceOverlay(canopy, $"Canopy_West_{Mathf.RoundToInt(y * 10)}", "canopy_void_edge_N",
                    new Vector3(-17.75f, y, 0f), "Canopy", 10, Color.white, new Vector3(1.45f, 1.35f, 1f));
                if (westStrip != null) westStrip.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                GameObject eastStrip = PlaceOverlay(canopy, $"Canopy_East_{Mathf.RoundToInt(y * 10)}", "canopy_void_edge_N",
                    new Vector3(16.75f, y, 0f), "Canopy", 10, Color.white, new Vector3(1.45f, 1.35f, 1f));
                if (eastStrip != null) eastStrip.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            }

            // =========================================================================
            // 2. BONG TIEP DAT TINH TE (EnvironmentFX, alpha 0.20-0.24)
            // =========================================================================
            Transform shadows = CreateGroup(parent, "Subtle_Grounding_Shadows");
            Color shadowTint = new Color(0.10f, 0.08f, 0.16f, 0.22f);

            // Bong chan vach Bac
            float[] cliffXs = { -16.0f, -11.5f, -6.5f, 7.5f, 12.0f, 15.8f };
            float[] cliffYs = {   6.05f,   7.05f,  6.05f, 6.05f,  7.05f,  6.05f };
            for (int i = 0; i < cliffXs.Length; i++)
            {
                PlaceOverlay(shadows, $"CliffShadow_{i}", "shadow_cliff_edge_h",
                    new Vector3(cliffXs[i], cliffYs[i], 0f), "GroundDetail", 3, shadowTint, new Vector3(1.3f, 0.55f, 1f));
            }

            // Bong mem duoi chan tuong Thu Ve, 4 tru da & ba lo Mira
            PlaceOverlay(shadows, "Shadow_GuardianStatue", "shadow_prop_soft_32",
                new Vector3(GuardianStatueFootPos.x, GuardianStatueFootPos.y + 0.05f, 0f), "GroundDetail", 3, shadowTint, new Vector3(1.85f, 0.85f, 1f));
            PlaceOverlay(shadows, "Shadow_Pillar_NW", "shadow_prop_soft_32", new Vector3(-4.95f,  1.15f, 0f), "GroundDetail", 3, shadowTint, new Vector3(0.95f, 0.5f, 1f));
            PlaceOverlay(shadows, "Shadow_Pillar_NE", "shadow_prop_soft_32", new Vector3( 5.95f,  1.15f, 0f), "GroundDetail", 3, shadowTint, new Vector3(0.95f, 0.5f, 1f));
            PlaceOverlay(shadows, "Shadow_Pillar_SW", "shadow_prop_soft_32", new Vector3(-4.95f, -3.35f, 0f), "GroundDetail", 3, shadowTint, new Vector3(0.95f, 0.5f, 1f));
            PlaceOverlay(shadows, "Shadow_Pillar_SE", "shadow_prop_soft_32", new Vector3( 5.95f, -3.35f, 0f), "GroundDetail", 3, shadowTint, new Vector3(0.95f, 0.5f, 1f));
            PlaceOverlay(shadows, "Shadow_MiraBackpack", "shadow_prop_soft_32", new Vector3(-2.35f, -2.55f, 0f), "GroundDetail", 3, shadowTint, new Vector3(0.75f, 0.45f, 1f));
        }

        #endregion

        #region 06_Atmosphere_And_VoidFog

        private static void BuildMistAndAtmosphere(Transform parent)
        {
            // Suong mu nhe (mist_cloud_wisp_L/S, alpha 0.25-0.34) gan 2 ao nuoc & 4 goc rung ngoai
            Transform mist = CreateGroup(parent, "Soft_Perimeter_Mist");

            (string name, string sp, Vector3 pos, float alpha, Vector3 scale)[] mistSpots =
            {
                ("Mist_WestPond_N",   "mist_cloud_wisp_L", new Vector3(-13.8f,  0.4f, 0f), 0.30f, new Vector3(1.35f, 1.1f, 1f)),
                ("Mist_WestPond_S",   "mist_cloud_wisp_S", new Vector3(-12.2f, -4.4f, 0f), 0.28f, new Vector3(1.25f, 1.1f, 1f)),
                ("Mist_EastPond_N",   "mist_cloud_wisp_L", new Vector3( 14.2f,  0.5f, 0f), 0.30f, new Vector3(1.35f, 1.1f, 1f)),
                ("Mist_EastPond_S",   "mist_cloud_wisp_S", new Vector3( 12.6f, -4.3f, 0f), 0.28f, new Vector3(1.25f, 1.1f, 1f)),
                ("Mist_Corner_NW",    "mist_cloud_wisp_L", new Vector3(-14.2f,  5.2f, 0f), 0.32f, new Vector3(1.4f,  1.15f, 1f)),
                ("Mist_Corner_NE",    "mist_cloud_wisp_L", new Vector3( 14.2f,  5.2f, 0f), 0.32f, new Vector3(1.4f,  1.15f, 1f)),
                ("Mist_Corner_SW",    "mist_cloud_wisp_L", new Vector3(-13.2f, -9.2f, 0f), 0.30f, new Vector3(1.4f,  1.15f, 1f)),
                ("Mist_Corner_SE",    "mist_cloud_wisp_L", new Vector3( 13.5f, -9.2f, 0f), 0.30f, new Vector3(1.4f,  1.15f, 1f))
            };

            for (int i = 0; i < mistSpots.Length; i++)
            {
                Color tint = new Color(0.84f, 0.80f, 0.94f, mistSpots[i].alpha);
                PlaceOverlay(mist, mistSpots[i].name, mistSpots[i].sp, mistSpots[i].pos, "AtmosphereFX", 6, tint, mistSpots[i].scale);
            }

            // Bui tim nhe tu EnvironmentFX quanh be dich chuyen & 2 ao
            Transform motes = CreateGroup(parent, "Ambient_Void_Motes");
            PlaceOverlay(motes, "VoidMotes_Dais", "fx_void_motes_0", new Vector3(0.5f, -0.3f, 0f), "AtmosphereFX", 8, new Color(1f, 1f, 1f, 0.42f), Vector3.one);
            PlaceOverlay(motes, "VoidMotes_WestPond", "fx_void_motes_1", new Vector3(-13.2f, -1.6f, 0f), "AtmosphereFX", 8, new Color(1f, 1f, 1f, 0.36f), Vector3.one);
            PlaceOverlay(motes, "VoidMotes_EastPond", "fx_void_motes_2", new Vector3(13.8f, -1.6f, 0f), "AtmosphereFX", 8, new Color(1f, 1f, 1f, 0.36f), Vector3.one);
        }

        #endregion

        #region 07_Interactables_And_Spawns

        private static void BuildInteractablesAndSpawns(Transform parent)
        {
            Transform spawns = CreateGroup(parent, "Player_Spawns");
            CreateMarker(spawns, "Spawn_FromSouth", new Vector3(0.5f, -10.8f, 0f));

            Transform bossSpawns = CreateGroup(parent, "Boss_Spawns");
            GameObject bossMarkerObj = CreateMarker(bossSpawns, "Boss_Guardian_Spawn", GuardianStatueFootPos);
            BossGuardianSpawnMarker bossMarker = bossMarkerObj.AddComponent<BossGuardianSpawnMarker>();
            bossMarker.bossGuardianInstance = _bossGuardianInstanceRef;
            bossMarker.dormantStatueObject = _dormantStatueRef;
            bossMarker.awakeningStatueObject = _awakeningStatueRef;
            bossMarker.emptyPedestalObject = _emptyPedestalRef;

            Transform interactables = CreateGroup(parent, "Interactables");
            CreateTriggerZone(interactables, "Interact_MiraBackpack", new Vector3(-2.35f, -2.55f, 0f), new Vector2(1.5f, 1.5f));
            CreateTriggerZone(interactables, "Interact_JournalPage",  new Vector3(-1.55f, -2.95f, 0f), new Vector2(1.4f, 1.4f));
            CreateTriggerZone(interactables, "Interact_TeleportDais", TeleportDaisCenterPos, new Vector2(2.8f, 2.8f));

            Transform portals = CreateGroup(parent, "Scene_Portals");
            CreateTriggerZone(portals, "Portal_To_South",    new Vector3(0.5f, -12.4f, 0f), new Vector2(2.8f, 1.2f));
            CreateTriggerZone(portals, "Portal_To_Chapter2", new Vector3(0.5f,   8.8f, 0f), new Vector2(2.8f, 1.4f));
            CreateTriggerZone(portals, "Portal_To_Map1D",    new Vector3(0.5f,   8.2f, 0f), new Vector2(2.8f, 1.2f));

            Transform bounds = CreateGroup(parent, "WorldBounds_Colliders");
            // Khoa kin Tay, Dong & Bac (chua cong Bac cho Chapter 2 sau khi mo khoa)
            CreateSolidBoundary(bounds, "Bound_West_Sealed",  new Vector3(-17.8f, -0.5f, 0f), new Vector2(1.0f, 28.0f));
            CreateSolidBoundary(bounds, "Bound_East_Sealed",  new Vector3( 16.8f, -0.5f, 0f), new Vector2(1.0f, 28.0f));
            CreateSolidBoundary(bounds, "Bound_North_Left",   new Vector3( -9.5f, 12.8f, 0f), new Vector2(17.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_North_Right",  new Vector3( 10.5f, 12.8f, 0f), new Vector2(16.0f, 1.0f));

            // Bien Nam (chua dung cua Nam X = -1.0..2.0 noi ve Map 1A)
            CreateSolidBoundary(bounds, "Bound_South_Left",   new Vector3( -9.5f, -13.3f, 0f), new Vector2(17.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_South_Right",  new Vector3( 10.5f, -13.3f, 0f), new Vector2(16.0f, 1.0f));
        }

        #endregion

        #region Helpers

        private static Dictionary<string, Sprite> LoadAllSprites()
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(StringComparer.Ordinal);

            string templeGate64Path = PixelArtSetupTool.FindTempleGate64PngPath();
            if (!string.IsNullOrEmpty(templeGate64Path))
            {
                LoadSpritesFromSheet(templeGate64Path, map);
            }
            else
            {
                Debug.LogError("[BuildMap1CEditor] Khong tim thay file chapter1_moc_khe_temple_gate*.png (64px) trong Assets/_Game/Art/Chapter1/!");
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
