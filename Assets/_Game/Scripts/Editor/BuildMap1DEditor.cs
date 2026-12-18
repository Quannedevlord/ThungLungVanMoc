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
    /// Unity 6.3 LTS Scene Builder cho Map 1D - Dau Truong Boss Thu Ve Tha Hoa (Assets/_Game/Scenes/Map1D_BossArena.unity).
    /// Tai su dung 100% bo asset 64px da slice cua chapter1_moc_khe_temple_gate_64px, Tile trong MocKheTempleGate64/,
    /// 3 Prefab Chapter 1 (VFX_TeleportPortal, Prop_TempleBrazier, Boss_Guardian) va bong tiep dat nhe tu EnvironmentFX.
    /// KHONG sua doi PixelArtSetupTool.cs, Map 1A, Map 1B, Map 1C hay bat ky asset/prefab nao da co.
    /// Menu: ThungLungVanMoc/5. Build Map 1D (Boss Arena)
    /// </summary>
    public static class BuildMap1DEditor
    {
        private const string ScenePath = "Assets/_Game/Scenes/Map1D_BossArena.unity";
        private const string TempleGateTilesFolder = "Assets/_Game/Art/Tiles/MocKheTempleGate64";

        // Pham vi dao noi hinh bat giac vat goc (PPU = 64, 1 tile = 1x1 unit, truc giua X=0 -> world X=0.5)
        private const int ArenaMinX = -10;
        private const int ArenaMaxX = 10;
        private const int ArenaMinY = -7;
        private const int ArenaMaxY = 7;

        private static readonly Vector3 SouthDaisPos = new Vector3(0.5f, -4.15f, 0f);
        private static readonly Vector3 BossSpawnPos = new Vector3(0.5f, 3.60f, 0f);
        private static readonly Vector3 PlayerSpawnPos = new Vector3(0.5f, -2.00f, 0f);

        private static readonly string[] FxSheetPaths =
        {
            "Assets/_Game/Art/EnvironmentFX/atmosphere_animated_fx_32px.png",
            "Assets/_Game/Art/EnvironmentFX/atmosphere_canopy_overlays_32px.png"
        };

        private static Dictionary<string, Sprite> _sprites;
        private static Dictionary<string, Tile> _tileCache;
        private static HashSet<string> _missingSprites;
        private static int _placedPillars;
        private static int _placedBraziers;

        [MenuItem("ThungLungVanMoc/5. Build Map 1D (Boss Arena)", priority = 5)]
        public static void BuildMap1D()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Loading sliced 64px Temple Gate assets & prefabs...", 0.1f);
                _sprites = LoadAllSprites();
                _tileCache = new Dictionary<string, Tile>(StringComparer.Ordinal);
                _missingSprites = new HashSet<string>(StringComparer.Ordinal);
                _placedPillars = 0;
                _placedBraziers = 0;

                if (!_sprites.ContainsKey("floor_clean") ||
                    !_sprites.ContainsKey("courtyard_wall_r0c0") ||
                    !_sprites.ContainsKey("cliff_corrupted_tall_r0c1") ||
                    !_sprites.ContainsKey("teleport_dais_void_64"))
                {
                    Debug.LogError("[BuildMap1DEditor] Thieu sprite 64px cua chapter1_moc_khe_temple_gate_64px! Hay chay 'ThungLungVanMoc/1. Setup 64px & Slice JSON' truoc.");
                    return;
                }

                PixelArtSetupTool.ConfigureSortingLayers();
                PixelArtSetupTool.ConfigureYSorting();
                EnsureFolderPath("Assets/_Game/Scenes");

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Creating floating arena scene & moody void lighting...", 0.22f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                SetupCameraAndLighting();

                // 7 nhom Hierarchy chuan dong bo voi Map 1A - 1C
                GameObject grp01 = new GameObject("01_Grid_And_Tilemaps");
                GameObject grp02 = new GameObject("02_Buildings_And_Structures");
                GameObject grp03 = new GameObject("03_Nature_And_Forest");
                GameObject grp04 = new GameObject("04_CombatYard_Props");
                GameObject grp05 = new GameObject("05_Canopy_And_Shadows");
                GameObject grp06 = new GameObject("06_Atmosphere_And_VoidFog");
                GameObject grp07 = new GameObject("07_Interactables_And_Spawns");

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Building chamfered octagonal floating island, stone floor & cliff rim...", 0.40f);
                BuildTilemaps(grp01.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Placing 8 pillars, 8 animated braziers & South Teleport Dais...", 0.58f);
                BuildArenaStructures(grp02.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Blending outer corners & cliff rim with crystals, thorns & void roots...", 0.74f);
                BuildOuterRimCorruption(grp03.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Adding subtle perimeter rubble (keeping combat floor 100% open)...", 0.82f);
                BuildPerimeterCombatDetails(grp04.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Adding subtle grounding shadows under pillars & Boss...", 0.88f);
                BuildGroundingShadows(grp05.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Layering abyssal mist & ambient void motes around floating island...", 0.94f);
                BuildAbyssalVoidMist(grp06.transform);

                EditorUtility.DisplayProgressBar("Build Map 1D (Boss Arena)", "Placing active Boss Guardian (1.5x), spawns & encounter triggers...", 0.97f);
                BuildBossSpawnsAndTriggers(grp07.transform);

                MapShadowController shadowCtrl = grp05.GetComponentInChildren<MapShadowController>();
                MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, MapShadowPreset.Map1D);

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    Debug.Log(
                        $"[BuildMap1DEditor] Da dung thanh cong Map 1D (Boss Arena) tai: {ScenePath}\n" +
                        $"- Dao noi bat giac vat goc: san da {ArenaMaxX - ArenaMinX - 1}x{ArenaMaxY - ArenaMinY - 1} (X={ArenaMinX + 1}..{ArenaMaxX - 1}, Y={ArenaMinY + 1}..{ArenaMaxY - 1}), camera void #13101A.\n" +
                        $"- Kien truc: {_placedPillars} tru da, {_placedBraziers} lo lua Prop_TempleBrazier (void_flame, PointLight 0.28), South Teleport Dais + VFX_TeleportPortal (dormant_pulse).\n" +
                        $"- Boss: Boss_Guardian (active, scale 1.5x, aura light 0.40) tai {BossSpawnPos} | Spawn_FromMap1C tai {PlayerSpawnPos} | Portal_To_Map1C & Boss_Arena_Trigger.\n" +
                        $"- Global Light 2D: #CCC3DE, Intensity = 0.85 | Missing sprites: {_missingSprites.Count}.");
                }
                else
                {
                    Debug.LogError($"[BuildMap1DEditor] Loi khi luu Scene: {ScenePath}");
                }

                if (_missingSprites.Count > 0)
                {
                    Debug.LogWarning("[BuildMap1DEditor] Cac sprite khong tim thay: " + string.Join(", ", _missingSprites));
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
            cam.orthographicSize = 6.0f;
            // Nen vuc tham den tim (#13101A) de dao noi tach biet ro net giua hu khong
            cam.backgroundColor = new Color(19f / 255f, 16f / 255f, 26f / 255f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            CameraFollow2D camFollow = camObj.AddComponent<CameraFollow2D>();
            camFollow.ConfigureBounds(new Vector2(-16.0f, -14.0f), new Vector2(17.0f, 14.0f));

            // Global Light 2D: tong xam-tim tram (#CCC3DE, Intensity = 0.85) van dam bao doc ro don danh Boss
            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D globalLight = lightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.85f;
            globalLight.color = new Color(204f / 255f, 195f / 255f, 222f / 255f, 1f); // #CCC3DE
        }

        #region 01_Grid_And_Tilemaps

        private static void BuildTilemaps(Transform parent)
        {
            GameObject gridObj = new GameObject("Grid");
            gridObj.transform.SetParent(parent, false);
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 1f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            Tilemap tmOuterEarth = CreateTilemap(gridObj.transform, "Tilemap_OuterEarthRim", "Ground", 0, false);
            Tilemap tmArenaFloor = CreateTilemap(gridObj.transform, "Tilemap_ArenaFloor", "GroundDetail", 1, false);
            Tilemap tmArenaWalls = CreateTilemap(gridObj.transform, "Tilemap_ArenaWalls", "Props_Low", 1, true);
            Tilemap tmCliffsBacking = CreateTilemap(gridObj.transform, "Tilemap_Cliffs_Backing", "Props_Low", 1, false);
            Tilemap tmCliffs = CreateTilemap(gridObj.transform, "Tilemap_Cliffs", "Props_Low", 2, true);
            Tilemap tmCliffsFront = CreateTilemap(gridObj.transform, "Tilemap_Cliffs_Front", "Props_Low", 3, true);

            // =========================================================================
            // 1. VIEN DAT NGOAI HINH BAT GIAC VAT GOC DOI XUNG (blight_soil_*)
            //    Cat bo cac mang bun vuong hai ben & vat deu 4 goc de dao noi thanh thoat nhu map1D.png
            // =========================================================================
            string[] plainSoil = { "blight_soil_r0c0", "blight_soil_r0c1", "blight_soil_r1c2" };

            for (int y = ArenaMinY - 1; y <= ArenaMaxY + 1; y++)
            {
                int rowHalfSpan;
                int absY = Mathf.Abs(y);
                if (absY >= 8) rowHalfSpan = 9;       // Y = +-8 -> X = -9..9
                else if (absY == 7) rowHalfSpan = 10; // Y = +-7 -> X = -10..10
                else if (absY == 6) rowHalfSpan = 11; // Y = +-6 -> X = -11..11
                else rowHalfSpan = 12;                // Y = -5..5 -> X = -12..12

                for (int x = -rowHalfSpan; x <= rowHalfSpan; x++)
                {
                    // Bo qua ruot trong san da (da co Tilemap_ArenaFloor)
                    bool insideStoneFloor = (x > ArenaMinX && x < ArenaMaxX && y > ArenaMinY && y < ArenaMaxY);
                    if (insideStoneFloor) continue;

                    int hash = Mathf.Abs((x * 73856093) ^ (y * 19349663) ^ ((x - y) * 83492791));
                    int mod = hash % 100;
                    string soilTile = (mod < 12) ? "blight_soil_r0c2"
                        : (mod < 26 ? "blight_soil_r1c1"
                        : (mod < 40 ? "blight_soil_r1c0" : plainSoil[(hash / 5) % plainSoil.Length]));

                    SetTile(tmOuterEarth, x, y, soilTile);
                }
            }

            // =========================================================================
            // 2. SAN DA DAU TRUONG (X = -9..9, Y = -6..6 -> 19x13 o thoang rong 16:9)
            //    Uu tien floor_clean sac net (~80%) & gom cac o nut/vo thanh cum tu nhien duoi Boss va 3 cum re cay
            // =========================================================================
            for (int y = ArenaMinY + 1; y <= ArenaMaxY - 1; y++)
            {
                for (int x = ArenaMinX + 1; x <= ArenaMaxX - 1; x++)
                {
                    int hash = Mathf.Abs((x * 48611) ^ (y * 97213) ^ ((x + y * 3) * 15485863));
                    int roll = hash % 100;

                    bool nearWall = (x <= ArenaMinX + 1 || x >= ArenaMaxX - 1 || y <= ArenaMinY + 1 || y >= ArenaMaxY - 1);
                    bool underBoss = (Mathf.Abs(x) <= 2 && y >= 3 && y <= 5);
                    bool rootCluster =
                        (x >= -7 && x <= -5 && y >= 3 && y <= 4) ||
                        (x >= -7 && x <= -5 && y >= -5 && y <= -4) ||
                        (x >= 5 && x <= 7 && y >= -5 && y <= -4);
                    string floorTile;

                    if (rootCluster)
                    {
                        if (roll < 35) floorTile = "floor_clean";
                        else if (roll < 70) floorTile = "floor_heavily_broken";
                        else floorTile = "floor_void_cracked";
                    }
                    else if (underBoss)
                    {
                        if (roll < 48) floorTile = "floor_clean";
                        else if (roll < 80) floorTile = "floor_void_cracked";
                        else floorTile = "floor_heavily_broken";
                    }
                    else if (nearWall)
                    {
                        if (roll < 62) floorTile = "floor_clean";
                        else if (roll < 84) floorTile = "floor_mossy";
                        else floorTile = "floor_void_cracked";
                    }
                    else
                    {
                        // Long dau truong trung tam sach, sac net de nhin ro hitbox & telegraph
                        if (roll < 82) floorTile = "floor_clean";
                        else if (roll < 95) floorTile = "floor_void_cracked";
                        else floorTile = "floor_mossy";
                    }

                    SetTile(tmArenaFloor, x, y, floorTile);
                }
            }

            // =========================================================================
            // 3. TUONG DA KHEP KIN SAN (courtyard_wall_r0c0..r2c2)
            //    Co TilemapCollider2D (CompositeOperation.Merge) + CompositeCollider2D khoa kin bien san!
            // =========================================================================
            for (int x = ArenaMinX; x <= ArenaMaxX; x++)
            {
                string topTile = (x == ArenaMinX) ? "courtyard_wall_r0c0" : (x == ArenaMaxX ? "courtyard_wall_r0c2" : "courtyard_wall_r0c1");
                string botTile = (x == ArenaMinX) ? "courtyard_wall_r2c0" : (x == ArenaMaxX ? "courtyard_wall_r2c2" : "courtyard_wall_r2c1");
                SetTile(tmArenaWalls, x, ArenaMaxY, topTile);
                SetTile(tmArenaWalls, x, ArenaMinY, botTile);
            }
            for (int y = ArenaMinY + 1; y <= ArenaMaxY - 1; y++)
            {
                SetTile(tmArenaWalls, ArenaMinX, y, "courtyard_wall_r1c0");
                SetTile(tmArenaWalls, ArenaMaxX, y, "courtyard_wall_r1c2");
            }

            // =========================================================================
            // 4. VACH DA DAO NOI VAT CAP BAT GIAC DO XUONG VUC THAM (0 KHE NUT DEN!)
            //    4 bac giat cap deu dan khop 100% voi vien dat bat giac, co tmCliffsBacking lap kin sau cap
            // =========================================================================
            // Vach Nam chinh cao 3 tang (Y = -11..-9) chay suot X = -9..9
            PaintTallCorruptedCliff(tmCliffsFront, -9, 9, -11, capLeft: true, capRight: true);

            // 3 bac giat cap doi xung hai ben Tay (-10, -11, -12) & Dong (10, 11, 12)
            PaintTallCorruptedCliff(tmCliffs, -10, -10, -10, capLeft: true, capRight: false);
            PaintTallCorruptedCliff(tmCliffs,  10,  10, -10, capLeft: false, capRight: true);

            PaintTallCorruptedCliff(tmCliffs, -11, -11, -9, capLeft: true, capRight: false);
            PaintTallCorruptedCliff(tmCliffs,  11,  11, -9, capLeft: false, capRight: true);

            PaintTallCorruptedCliff(tmCliffs, -12, -12, -8, capLeft: true, capRight: false);
            PaintTallCorruptedCliff(tmCliffs,  12,  12, -8, capLeft: false, capRight: true);

            // Lap kin 100% cac khe 7px phia sau cap c0/c2 bang da vach nguyen khoi (r1c1) -> 0 vet nut den!
            for (int fy = -10; fy <= -9; fy++)
            {
                SetTile(tmCliffsBacking, -9, fy, "cliff_corrupted_tall_r1c1");
                SetTile(tmCliffsBacking,  9, fy, "cliff_corrupted_tall_r1c1");
            }
            for (int fy = -9; fy <= -8; fy++)
            {
                SetTile(tmCliffsBacking, -10, fy, "cliff_corrupted_tall_r1c1");
                SetTile(tmCliffsBacking,  10, fy, "cliff_corrupted_tall_r1c1");
            }
            for (int fy = -8; fy <= -7; fy++)
            {
                SetTile(tmCliffsBacking, -11, fy, "cliff_corrupted_tall_r1c1");
                SetTile(tmCliffsBacking,  11, fy, "cliff_corrupted_tall_r1c1");
            }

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
            Tile tile = LoadExistingTileAsset(spriteName);
            if (tile == null) return;
            tm.SetTile(new Vector3Int(x, y, 0), tile);
        }

        private static Tile LoadExistingTileAsset(string spriteName)
        {
            if (_tileCache.TryGetValue(spriteName, out Tile cached) && cached != null)
            {
                return cached;
            }

            string assetPath = $"{TempleGateTilesFolder}/Tile_{spriteName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
            if (tile == null)
            {
                _missingSprites.Add($"Tile_{spriteName}.asset");
                return null;
            }

            _tileCache[spriteName] = tile;
            return tile;
        }

        #endregion

        #region 02_Buildings_And_Structures

        private static void BuildArenaStructures(Transform parent)
        {
            // =========================================================================
            // 1. 8 TRU DA DO NAT DOI XUNG OM VIEN TRONG DAU TRUONG (GIU GIUA SAN 100% THOANG)
            // =========================================================================
            Transform pillars = CreateGroup(parent, "Arena_8_Pillars");
            (string name, string sp, Vector3 pos)[] pillarSpots =
            {
                // Canh Bac trai/phai
                ("Pillar_N_West",    "pillar_temple_ruined_A", new Vector3(-4.8f,  5.75f, 0f)),
                ("Pillar_N_East",    "pillar_temple_ruined_B", new Vector3( 5.8f,  5.75f, 0f)),
                // Canh Tay tren/duoi
                ("Pillar_W_Upper",   "pillar_temple_ruined_B", new Vector3(-7.9f,  3.45f, 0f)),
                ("Pillar_W_Lower",   "pillar_temple_ruined_A", new Vector3(-7.9f, -3.15f, 0f)),
                // Canh Dong tren/duoi
                ("Pillar_E_Upper",   "pillar_temple_ruined_A", new Vector3( 8.9f,  3.45f, 0f)),
                ("Pillar_E_Lower",   "pillar_temple_ruined_B", new Vector3( 8.9f, -3.15f, 0f)),
                // Canh Nam trai/phai (om 2 ben be dich chuyen Nam)
                ("Pillar_S_West",    "pillar_temple_ruined_B", new Vector3(-4.8f, -5.55f, 0f)),
                ("Pillar_S_East",    "pillar_temple_ruined_A", new Vector3( 5.8f, -5.55f, 0f))
            };

            for (int i = 0; i < pillarSpots.Length; i++)
            {
                if (PlaceSprite(pillars, pillarSpots[i].name, pillarSpots[i].sp, pillarSpots[i].pos,
                    "Y_Sorted", 0, true, new Vector2(0.75f, 0.55f), new Vector2(0f, 0.32f)) != null)
                {
                    _placedPillars++;
                }
            }

            // =========================================================================
            // 2. 8 LO LUA HOAT HOA (Prop_TempleBrazier.prefab, default: void_flame)
            //    KHONG xep chong slice tinh brazier_stone_void_flame ben duoi!
            //    PointLight2D nhe (Intensity = 0.28, ban kinh nho) de khong chay sang giua san
            // =========================================================================
            Transform braziers = CreateGroup(parent, "Arena_8_Braziers");
            GameObject brazierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.TempleBrazierPrefabPath);
            Color violetTint = new Color(180f / 255f, 108f / 255f, 255f / 255f, 1f); // #B46CFF

            (string name, Vector3 pos)[] brazierSpots =
            {
                ("Brazier_N_West",   new Vector3(-3.1f,  5.85f, 0f)),
                ("Brazier_N_East",   new Vector3( 4.1f,  5.85f, 0f)),
                ("Brazier_W_Upper",  new Vector3(-8.3f,  1.45f, 0f)),
                ("Brazier_W_Lower",  new Vector3(-8.3f, -1.25f, 0f)),
                ("Brazier_E_Upper",  new Vector3( 9.3f,  1.45f, 0f)),
                ("Brazier_E_Lower",  new Vector3( 9.3f, -1.25f, 0f)),
                ("Brazier_S_West",   new Vector3(-3.1f, -5.45f, 0f)),
                ("Brazier_S_East",   new Vector3( 4.1f, -5.45f, 0f))
            };

            if (brazierPrefab != null)
            {
                for (int i = 0; i < brazierSpots.Length; i++)
                {
                    GameObject bInst = PrefabUtility.InstantiatePrefab(brazierPrefab, braziers) as GameObject;
                    if (bInst != null)
                    {
                        bInst.name = brazierSpots[i].name;
                        bInst.transform.position = brazierSpots[i].pos;
                        CreatePointLight(bInst.transform, "Brazier_PointLight2D", new Vector3(0f, 0.55f, 0f),
                            violetTint, 0.28f, 0.25f, 2.15f, 0.78f);
                        _placedBraziers++;
                    }
                }
            }
            else
            {
                Debug.LogWarning($"[BuildMap1DEditor] Khong tim thay Prefab: {PixelArtSetupTool.TempleBrazierPrefabPath}");
            }

            // =========================================================================
            // 3. BE DICH CHUYEN PHIA NAM (SOUTH TELEPORT DAIS + PURIFIED SIBLING + VFX PREFAB)
            //    KHONG xep chong slice tinh fx_teleport_* len tren VFX_TeleportPortal.prefab!
            // =========================================================================
            Transform daisGroup = CreateGroup(parent, "South_Teleport_Dais");

            PlaceSprite(daisGroup, "Teleport_Dais_Void", "teleport_dais_void_64",
                SouthDaisPos, "Props_Low", 4, false);

            GameObject daisPurified = PlaceSprite(daisGroup, "Teleport_Dais_Purified", "teleport_dais_purified_64",
                SouthDaisPos, "Props_Low", 4, false);
            if (daisPurified != null) daisPurified.SetActive(false);

            PlaceOverlay(daisGroup, "Portal_Rune_GlowOverlay", "portal_rune_glow_overlay",
                SouthDaisPos, "Props_Low", 5, new Color(1f, 1f, 1f, 0.85f), Vector3.one);

            GameObject portalVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.TeleportPortalVfxPrefabPath);
            if (portalVfxPrefab != null)
            {
                GameObject vfxInst = PrefabUtility.InstantiatePrefab(portalVfxPrefab, daisGroup) as GameObject;
                if (vfxInst != null)
                {
                    vfxInst.name = "VFX_TeleportPortal";
                    vfxInst.transform.position = SouthDaisPos;
                }
            }
            else
            {
                Debug.LogWarning($"[BuildMap1DEditor] Khong tim thay Prefab: {PixelArtSetupTool.TeleportPortalVfxPrefabPath}");
            }

            // PointLight2D tim diu (#B46CFF, Intensity = 0.45, ban kinh vua phai, khong chay trang)
            CreatePointLight(daisGroup, "SouthDais_PointLight2D", SouthDaisPos,
                violetTint, 0.45f, 0.45f, 3.0f, 0.72f);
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

        private static void BuildOuterRimCorruption(Transform parent)
        {
            // =========================================================================
            // 1. CHE MUOT 4 GOC VAT NGOAI CUA TUONG SAN & VIEN VACH DAO NOI BAT GIAC
            //    Moi vat the deu nam chac tren nen dat/vach da bat giac (0 vat troi lo lung ngoai vuc!)
            // =========================================================================
            Transform corners = CreateGroup(parent, "Corner_Seam_Masking_Clusters");

            // -- Goc Tay-Bac (quanh bac vat (-11,6)..(-9,8)) --
            PlaceSprite(corners, "Crystal_NW_Large", "crystal_cluster_large", new Vector3(-9.55f,  7.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Crystal_NW_Med",   "crystal_cluster_med",   new Vector3(-10.45f,  6.15f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Thorn_NW_Arch",    "thorn_bramble_arch",    new Vector3( -8.50f,  7.75f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rock_NW_Corner",   "rock_void_veined",      new Vector3(-11.20f,  5.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rubble_NW_Outer",  "rubble_temple_blocks",  new Vector3( -9.90f,  6.80f, 0f), "Props_Low", 4, false);

            // -- Goc Dong-Bac (doi xung quanh (10,8)..(12,6)) --
            PlaceSprite(corners, "Crystal_NE_Large", "crystal_cluster_large", new Vector3( 10.55f,  7.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Crystal_NE_Med",   "crystal_cluster_med",   new Vector3( 11.45f,  6.15f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Thorn_NE_Arch",    "thorn_bramble_arch",    new Vector3(  9.50f,  7.75f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rock_NE_Corner",   "rock_void_veined",      new Vector3( 12.20f,  5.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rubble_NE_Outer",  "rubble_temple_blocks",  new Vector3( 10.90f,  6.80f, 0f), "Props_Low", 4, false);

            // -- Goc Tay-Nam (quanh bac vat (-11,-5)..(-9,-7)) --
            PlaceSprite(corners, "Crystal_SW_Large", "crystal_cluster_large", new Vector3( -9.65f, -6.90f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Crystal_SW_Med",   "crystal_cluster_med",   new Vector3(-10.55f, -5.90f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Thorn_SW_Arch",    "thorn_bramble_arch",    new Vector3( -8.50f, -7.50f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rock_SW_Corner",   "rock_void_veined",      new Vector3(-11.35f, -4.95f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rubble_SW_Outer",  "rubble_temple_blocks",  new Vector3(-10.05f, -6.45f, 0f), "Props_Low", 4, false);

            // -- Goc Dong-Nam (doi xung quanh (10,-7)..(12,-5)) --
            PlaceSprite(corners, "Crystal_SE_Large", "crystal_cluster_large", new Vector3( 10.65f, -6.90f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Crystal_SE_Med",   "crystal_cluster_med",   new Vector3( 11.55f, -5.90f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Thorn_SE_Arch",    "thorn_bramble_arch",    new Vector3(  9.50f, -7.50f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rock_SE_Corner",   "rock_void_veined",      new Vector3( 12.35f, -4.95f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(corners, "Rubble_SE_Outer",  "rubble_temple_blocks",  new Vector3( 11.05f, -6.45f, 0f), "Props_Low", 4, false);

            // =========================================================================
            // 2. CHI TIET THA HOA & PHA VO DUONG THANG VIEN NGOAI BAC, TAY, DONG & NAM
            // =========================================================================
            Transform rimDetails = CreateGroup(parent, "Outer_Rim_Corruption");

            // Vien Bac ngoai tuong (Y = 8.0..8.8 -> nam gon tren hang dat Y=8)
            PlaceSprite(rimDetails, "NorthRim_Bush_L",      "bush_withered",         new Vector3(-7.0f,  8.25f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Roots_L",     "void_roots_large_2x2",  new Vector3(-5.8f,  8.45f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "NorthRim_Rock_L",      "rock_void_veined",      new Vector3(-4.6f,  8.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Rubble_L",    "rubble_temple_blocks",  new Vector3(-3.2f,  8.45f, 0f), "Props_Low", 4, false);
            PlaceSprite(rimDetails, "NorthRim_Thorn_C",     "thorn_bramble_H",       new Vector3(-1.5f,  8.20f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Roots_C",     "void_roots_med_2x2",    new Vector3( 0.5f,  8.50f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "NorthRim_Rock_C",      "rock_void_veined",      new Vector3( 2.0f,  8.40f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Reeds_C",     "reeds_dead",            new Vector3( 3.1f,  8.30f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Rock_R",      "rock_void_veined",      new Vector3( 4.4f,  8.35f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Crystal_R",   "crystal_cluster_large", new Vector3( 5.8f,  8.15f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "NorthRim_Roots_R",     "void_roots_large_2x2",  new Vector3( 7.3f,  8.45f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "NorthRim_Rubble_R",    "rubble_temple_blocks",  new Vector3( 8.2f,  8.35f, 0f), "Props_Low", 4, false);
            PlaceSprite(rimDetails, "NorthRim_Crystal_FarL","crystal_cluster_med",   new Vector3(-7.9f,  8.25f, 0f), "Y_Sorted", 0, false);

            // Vien Tay ngoai tuong (mep dat X = -12..-10 -> nam gon trong [-11.8..-10.6])
            PlaceSprite(rimDetails, "WestRim_Roots_Top",    "void_roots_large_2x2",  new Vector3(-11.45f,  3.8f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "WestRim_Rock_Top",     "rock_void_veined",      new Vector3(-11.55f,  2.8f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "WestRim_Crystal_Mid",  "crystal_cluster_med",   new Vector3(-11.35f,  1.5f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "WestRim_Bush_Mid",     "bush_withered",         new Vector3(-11.65f,  0.3f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "WestRim_Thorn_Mid",    "thorn_bramble_V",       new Vector3(-10.85f, -1.0f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "WestRim_Roots",        "void_roots_med_2x2",    new Vector3(-11.55f, -1.6f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "WestRim_Rubble_Mid",   "rubble_temple_blocks",  new Vector3(-11.65f, -2.5f, 0f), "Props_Low", 4, false);
            PlaceSprite(rimDetails, "WestRim_Reeds",        "reeds_dead",            new Vector3(-11.45f, -3.3f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "WestRim_Mushroom",     "mushroom_void_glow",    new Vector3(-11.45f, -4.2f, 0f), "Y_Sorted", 0, false);

            // Vien Dong ngoai tuong (doi xung trong [11.6..12.8])
            PlaceSprite(rimDetails, "EastRim_Roots_Top",    "void_roots_large_2x2",  new Vector3( 12.45f,  3.8f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "EastRim_Bush_Top",     "bush_withered",         new Vector3( 12.55f,  2.7f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "EastRim_Rock_Mid",     "rock_void_veined",      new Vector3( 12.55f,  1.4f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "EastRim_Crystal_Mid",  "crystal_cluster_med",   new Vector3( 12.35f,  0.1f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "EastRim_Thorn_Mid",    "thorn_bramble_V",       new Vector3( 11.85f, -1.0f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "EastRim_Roots",        "void_roots_med_2x2",    new Vector3( 12.55f, -1.6f, 0f), "Props_Low", 3, false);
            PlaceSprite(rimDetails, "EastRim_Rubble_Mid",   "rubble_temple_blocks",  new Vector3( 12.65f, -2.5f, 0f), "Props_Low", 4, false);
            PlaceSprite(rimDetails, "EastRim_Reeds",        "reeds_dead",            new Vector3( 12.45f, -3.3f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "EastRim_Mushroom",     "mushroom_void_glow",    new Vector3( 12.45f, -4.2f, 0f), "Y_Sorted", 0, false);

            // Vien Nam tren mep dat phia tren vach da Nam (Y = -7.85)
            PlaceSprite(rimDetails, "SouthRim_Rock_L",      "rock_void_veined",      new Vector3(-4.6f, -7.85f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "SouthRim_Crystal_L",   "crystal_cluster_med",   new Vector3(-3.3f, -7.90f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "SouthRim_Rock_R",      "rock_void_veined",      new Vector3( 5.4f, -7.85f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "SouthRim_Bush_R",      "bush_withered",         new Vector3( 7.2f, -7.80f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(rimDetails, "SouthRim_Thorn_C",     "thorn_bramble_H",       new Vector3( 0.5f, -7.95f, 0f), "Y_Sorted", 0, false);
        }

        #endregion

        #region 04_CombatYard_Props

        private static void BuildPerimeterCombatDetails(Transform parent)
        {
            // Giu long dau truong trung tam 100% TRONG THOANG (khong prop chan duong ne don).
            // Chi dat re cay & gach vo sat mep tuong ngoai ria (khong collider) giong map1D.png.
            Transform perimeterDecor = CreateGroup(parent, "Inner_Perimeter_Decor");

            PlaceSprite(perimeterDecor, "InnerRoots_NW",  "void_roots_med_2x2",   new Vector3(-5.8f,  3.8f, 0f), "GroundDetail", 2, false);
            PlaceSprite(perimeterDecor, "InnerRoots_SW",  "void_roots_med_2x2",   new Vector3(-6.2f, -4.6f, 0f), "GroundDetail", 2, false);
            PlaceSprite(perimeterDecor, "InnerRoots_SE",  "void_roots_med_2x2",   new Vector3( 6.8f, -4.6f, 0f), "GroundDetail", 2, false);
            PlaceSprite(perimeterDecor, "InnerRubble_NW", "rubble_temple_blocks", new Vector3(-6.4f,  4.5f, 0f), "Props_Low", 4, false);
            PlaceSprite(perimeterDecor, "InnerRubble_NE", "rubble_temple_blocks", new Vector3( 7.3f,  4.4f, 0f), "Props_Low", 4, false);
        }

        #endregion

        #region 05_Canopy_And_Shadows

        private static void BuildGroundingShadows(Transform parent)
        {
            // KHONG dat canopy_void_* (Map 1D la dao noi giua vuc tham mo).
            // Dung Contact Shadow Soft Multiply doc tuong Bac san dau + chan 8 tru da & Boss Guardian.
            MapShadowController shadowCtrl = MapShadowBuilderHelper.CreateSceneShadowController(parent, MapShadowPreset.Map1D);
            _sprites.TryGetValue("shadow_cliff_edge_h", out Sprite wallShadowSp);

            Transform shadows = CreateGroup(parent, "Subtle_Grounding_Shadows");

            // Dai Contact AO doc mep trong tuong Bac cua dau truong (X = -9..9, Y = 7)
            MapShadowBuilderHelper.PlaceContactStrip(shadows, "ArenaWallContact_North", wallShadowSp, shadowCtrl.contactShadowMaterial, -9f, 9f, 7.0f, 0.56f);

            // Khong dat bong bau duc duoi tru da va Boss Guardian (ProjectedSpriteShadow da do bong nghieng Soft Multiply)
        }

        #endregion

        #region 06_Atmosphere_And_VoidFog

        private static void BuildAbyssalVoidMist(Transform parent)
        {
            // Suong mu vuc tham toi tim (#382A4E / #4A3866, alpha 0.22-0.34) om mem 4 canh ngoai
            // va noi lien mach duoi chan vach da Nam de dao noi troi giua bien suong hu khong
            Transform abyssMist = CreateGroup(parent, "Abyssal_Void_Mist");

            Color abyssDark = new Color(78f / 255f, 58f / 255f, 114f / 255f, 1f);  // #4E3A72
            Color abyssMid  = new Color(98f / 255f, 74f / 255f, 142f / 255f, 1f); // #624A8E

            (string name, string sp, Vector3 pos, float alpha, bool useMidTint, Vector3 scale)[] mistSpots =
            {
                // -- Vien Bac om sat mep dat Y = 9.0 --
                ("AbyssMist_NW",         "mist_cloud_wisp_L", new Vector3(-11.2f,  8.65f, 0f), 0.36f, false, new Vector3(2.2f, 1.45f, 1f)),
                ("AbyssMist_N_Left",     "mist_cloud_wisp_L", new Vector3( -5.5f,  9.35f, 0f), 0.34f, true,  new Vector3(2.2f, 1.30f, 1f)),
                ("AbyssMist_N_Mid",      "mist_cloud_wisp_S", new Vector3(  0.5f,  9.45f, 0f), 0.32f, false, new Vector3(2.4f, 1.35f, 1f)),
                ("AbyssMist_N_Right",    "mist_cloud_wisp_L", new Vector3(  6.5f,  9.35f, 0f), 0.34f, true,  new Vector3(2.2f, 1.30f, 1f)),
                ("AbyssMist_NE",         "mist_cloud_wisp_L", new Vector3( 12.2f,  8.65f, 0f), 0.36f, false, new Vector3(2.2f, 1.45f, 1f)),

                // -- Vien Tay om sat mep dat X = -12.0 --
                ("AbyssMist_W_Upper",    "mist_cloud_wisp_L", new Vector3(-12.75f,  4.2f, 0f), 0.35f, true,  new Vector3(1.65f, 1.55f, 1f)),
                ("AbyssMist_W_Mid",      "mist_cloud_wisp_S", new Vector3(-13.10f, -0.3f, 0f), 0.33f, false, new Vector3(1.85f, 1.65f, 1f)),
                ("AbyssMist_W_Lower",    "mist_cloud_wisp_L", new Vector3(-12.75f, -4.6f, 0f), 0.36f, true,  new Vector3(1.75f, 1.55f, 1f)),

                // -- Vien Dong om sat mep dat X = 13.0 --
                ("AbyssMist_E_Upper",    "mist_cloud_wisp_L", new Vector3( 13.75f,  4.2f, 0f), 0.35f, true,  new Vector3(1.65f, 1.55f, 1f)),
                ("AbyssMist_E_Mid",      "mist_cloud_wisp_S", new Vector3( 14.10f, -0.3f, 0f), 0.33f, false, new Vector3(1.85f, 1.65f, 1f)),
                ("AbyssMist_E_Lower",    "mist_cloud_wisp_L", new Vector3( 13.75f, -4.6f, 0f), 0.36f, true,  new Vector3(1.75f, 1.55f, 1f)),

                // -- Dai suong vuc tham lien mach om chan vach da Nam (Y = -10.8..-11.5), noi SW <-> SE --
                ("AbyssMist_SW",         "mist_cloud_wisp_L", new Vector3(-11.8f, -9.65f, 0f), 0.38f, false, new Vector3(2.2f, 1.50f, 1f)),
                ("AbyssMist_S_Bridge1",  "mist_cloud_wisp_L", new Vector3( -7.5f,-10.95f, 0f), 0.35f, true,  new Vector3(2.3f, 1.40f, 1f)),
                ("AbyssMist_S_Bridge2",  "mist_cloud_wisp_S", new Vector3( -2.5f,-11.35f, 0f), 0.33f, false, new Vector3(2.5f, 1.45f, 1f)),
                ("AbyssMist_S_Bridge3",  "mist_cloud_wisp_L", new Vector3(  3.2f,-11.10f, 0f), 0.34f, true,  new Vector3(2.4f, 1.40f, 1f)),
                ("AbyssMist_S_Bridge4",  "mist_cloud_wisp_S", new Vector3(  8.5f,-10.95f, 0f), 0.35f, false, new Vector3(2.3f, 1.45f, 1f)),
                ("AbyssMist_SE",         "mist_cloud_wisp_L", new Vector3( 12.8f, -9.65f, 0f), 0.38f, false, new Vector3(2.2f, 1.50f, 1f))
            };

            for (int i = 0; i < mistSpots.Length; i++)
            {
                Color baseTint = mistSpots[i].useMidTint ? abyssMid : abyssDark;
                baseTint.a = mistSpots[i].alpha;
                PlaceOverlay(abyssMist, mistSpots[i].name, mistSpots[i].sp,
                    mistSpots[i].pos, "AtmosphereFX", 6, baseTint, mistSpots[i].scale);
            }

            // Bui tim nhe quanh Boss va Be Dich Chuyen Nam
            Transform motes = CreateGroup(parent, "Ambient_Void_Motes");
            PlaceOverlay(motes, "VoidMotes_Boss", "fx_void_motes_0",
                new Vector3(BossSpawnPos.x, BossSpawnPos.y + 0.7f, 0f), "AtmosphereFX", 8, new Color(1f, 1f, 1f, 0.42f), new Vector3(1.2f, 1.2f, 1f));
            PlaceOverlay(motes, "VoidMotes_SouthDais", "fx_void_motes_1",
                new Vector3(SouthDaisPos.x, SouthDaisPos.y + 0.2f, 0f), "AtmosphereFX", 8, new Color(1f, 1f, 1f, 0.38f), Vector3.one);
        }

        #endregion

        #region 07_Interactables_And_Spawns

        private static void BuildBossSpawnsAndTriggers(Transform parent)
        {
            // 1. Diem spawn nguoi choi tu Map 1C (ngay phia Bac Be Dich Chuyen Nam, nhin thang len Boss)
            Transform spawns = CreateGroup(parent, "Player_Spawns");
            CreateMarker(spawns, "Spawn_FromMap1C", PlayerSpawnPos);

            // 2. Boss Guardian (ACTIVE, scale 1.5x, PointLight2D tim 0.40) + Boss_Guardian_Spawn cung vi tri chan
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
                        new Color(180f / 255f, 108f / 255f, 255f / 255f, 1f), 0.40f, 0.35f, 2.8f, 0.70f);
                    RpgEnemyController bossCtrl = bossInstance.AddComponent<RpgEnemyController>();
                    bossCtrl.ConfigurePreset(250, 2.2f, 8.5f, 1.45f, 24, true);
                }
            }
            else
            {
                Debug.LogWarning($"[BuildMap1DEditor] Khong tim thay Prefab: {PixelArtSetupTool.BossGuardianPrefabPath}");
            }

            GameObject bossSpawnObj = CreateMarker(bossEncounter, "Boss_Guardian_Spawn", BossSpawnPos);
            BossGuardianSpawnMarker spawnMarker = bossSpawnObj.AddComponent<BossGuardianSpawnMarker>();
            spawnMarker.bossGuardianInstance = bossInstance;

            // 3. Boss_Arena_Trigger (vung kich hoat tran dau & khoa cua quay ve khi buoc vao dau truong)
            Transform triggers = CreateGroup(parent, "Combat_Triggers");
            CreateTriggerZone(triggers, "Boss_Arena_Trigger", new Vector3(0.5f, -1.1f, 0f), new Vector2(10.0f, 2.4f));

            // 4. Portal_To_Map1C (dat khop tam South Teleport Dais, khoa trong luc Boss con song & mo khi thang)
            Transform portals = CreateGroup(parent, "Scene_Portals");
            GameObject portalTo1C = CreateTriggerZone(portals, "Portal_To_Map1C", SouthDaisPos, new Vector2(2.8f, 2.8f));
            portalTo1C.AddComponent<ScenePortalTrigger>().Configure("Map1C_TempleGate", "Spawn_FromSouth");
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
                Debug.LogError("[BuildMap1DEditor] Khong tim thay file chapter1_moc_khe_temple_gate*.png (64px) trong Assets/_Game/Art/Chapter1/!");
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
