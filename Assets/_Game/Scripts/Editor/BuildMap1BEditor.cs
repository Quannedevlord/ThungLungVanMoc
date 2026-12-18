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
    /// Unity 6.3 LTS Scene Builder cho Map 1B - Khu vuc Lay Kiem (Assets/_Game/Scenes/Map1B_SwordGlade.unity).
    /// Su dung 100% bo asset 64px dong nhat (chapter1_moc_khe_sword_glade_64px.png, PPU = 64 -> 1 o = 1 Unity unit)
    /// cung 3 Prefab animation 64x64 (Monster_ForestSlime, Monster_CorruptedWolf, VFX_SwordPull).
    /// Dong bo 100% anh sang tuoi sang ban ngay nhu Map 1A (GlobalLight2D = #FFFDF5, Intensity = 1.10) +
    /// PointLight2D xanh ngoc am (#8FF5E8, Intensity = 0.55) tai tam be kiem.
    /// Menu: ThungLungVanMoc/3. Build Map 1B (Sword Glade)
    /// </summary>
    public static class BuildMap1BEditor
    {
        private const string ScenePath = "Assets/_Game/Scenes/Map1B_SwordGlade.unity";
        private const string TilesFolder1B = "Assets/_Game/Art/Tiles/MocKheSwordGlade64";

        // Pham vi luoi 36 x 26 tiles (PPU = 64, 1 tile = 1x1 world unit, ti le ~4:3 khop map1B.png)
        private const int MinX = -18;
        private const int MaxX = 17;
        private const int MinY = -13;
        private const int MaxY = 12;

        private static readonly string[] FxSheetPaths =
        {
            "Assets/_Game/Art/EnvironmentFX/atmosphere_animated_fx_32px.png",
            "Assets/_Game/Art/EnvironmentFX/atmosphere_canopy_overlays_32px.png"
        };

        private static Dictionary<string, Sprite> _sprites;
        private static Dictionary<string, Tile> _tileCache;
        private static HashSet<string> _missingSprites;

        // Tham chieu cac thanh phan Be Kiem de noi thang vao node Interact_SwordAltar trong 07_Interactables_And_Spawns
        private static SpriteRenderer _altarRendererRef;
        private static GameObject _altarGlowAuraRef;
        private static Animator _altarVfxAnimatorRef;
        private static Light2D _altarPointLightRef;

        [MenuItem("ThungLungVanMoc/3. Build Map 1B (Sword Glade)", priority = 3)]
        public static void BuildMap1B()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Loading 64px Sword Glade sprites, prefabs & FX...", 0.1f);
                _sprites = LoadAllSprites();
                _tileCache = new Dictionary<string, Tile>(StringComparer.Ordinal);
                _missingSprites = new HashSet<string>(StringComparer.Ordinal);
                _altarRendererRef = null;
                _altarGlowAuraRef = null;
                _altarVfxAnimatorRef = null;
                _altarPointLightRef = null;

                bool prefabsMissing =
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.SlimePrefabPath) == null ||
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.WolfPrefabPath) == null ||
                    AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.SwordPullVfxPrefabPath) == null;

                // Tu dong chay Setup Tool neu sheet 64px Map 1B hoac 3 Prefab animation chua duoc tao
                if (!_sprites.ContainsKey("glade_grass_r0c0") ||
                    !_sprites.ContainsKey("shrine_floor_ruined_r1c1") ||
                    !_sprites.ContainsKey("altar_pedestal_sword_64") ||
                    prefabsMissing)
                {
                    Debug.Log("[BuildMap1BEditor] Phat hien sprite/prefab Map 1B chua khoi tao -> Tu dong chay PixelArtSetupTool...");
                    PixelArtSetupTool.RunSetupAll();
                    _sprites = LoadAllSprites();
                }

                PixelArtSetupTool.ConfigureSortingLayers();
                PixelArtSetupTool.ConfigureYSorting();

                EnsureFolderPath(TilesFolder1B);
                EnsureFolderPath("Assets/_Game/Scenes");

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Creating scene & bright sunlit lighting...", 0.22f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                SetupCameraAndLighting();

                // 7 nhom Hierarchy chuan dong bo voi Map 1A
                GameObject grp01 = new GameObject("01_Grid_And_Tilemaps");
                GameObject grp02 = new GameObject("02_Buildings_And_Structures");
                GameObject grp03 = new GameObject("03_Nature_And_Forest");
                GameObject grp04 = new GameObject("04_CombatYard_Props");
                GameObject grp05 = new GameObject("05_Canopy_And_Shadows");
                GameObject grp06 = new GameObject("06_Atmosphere_And_VoidFog");
                GameObject grp07 = new GameObject("07_Interactables_And_Spawns");

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Painting autumn glade grass, mud patches, winding trail, shrine floor & stepped cliffs...", 0.38f);
                BuildTilemaps(grp01.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Building Ancient Sword Shrine, cliff fences & altar glow...", 0.56f);
                BuildShrineAndCliffFences(grp02.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Planting emerald-to-autumn forest borders & natural debris...", 0.72f);
                BuildAutumnForestAndNature(grp03.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Placing tutorial Forest Slimes & Corrupted Wolves in open glade...", 0.82f);
                BuildCombatTutorialMonsters(grp04.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Adding overhead canopy frames, grounding shadows & subtle sunbeams...", 0.88f);
                BuildCanopyAndShadows(grp05.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Adding ambient sunlit motes & corner forest atmosphere...", 0.94f);
                BuildAtmosphereFX(grp06.transform);

                EditorUtility.DisplayProgressBar("Build Map 1B (Sword Glade)", "Wiring 07_Interactables_And_Spawns & sealed bounds...", 0.97f);
                BuildInteractablesAndSpawns(grp07.transform);

                MapShadowController shadowCtrl = grp05.GetComponentInChildren<MapShadowController>();
                int castShadowCount = MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, MapShadowPreset.Map1B);

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    Debug.Log($"[BuildMap1BEditor] Da dung thanh cong Map 1B (64px) tai: {ScenePath} | Cast shadows: {castShadowCount}");
                }
                else
                {
                    Debug.LogError($"[BuildMap1BEditor] Loi khi luu Scene: {ScenePath}");
                }

                if (_missingSprites.Count > 0)
                {
                    Debug.LogWarning("[BuildMap1BEditor] Cac sprite khong tim thay: " + string.Join(", ", _missingSprites));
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
            camObj.transform.position = new Vector3(0.0f, 0.0f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.backgroundColor = new Color(0.24f, 0.34f, 0.16f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            // Tat Post-Processing de giu mau sac tuoi sang nguyen ban nhu Map 1A
            camData.renderPostProcessing = false;
            CameraFollow2D camFollow = camObj.AddComponent<CameraFollow2D>();
            camFollow.ConfigureBounds(new Vector2(-18.0f, -13.0f), new Vector2(18.0f, 13.0f));

            // Dong bo 100% anh sang tuoi sang nhu Map 1A: #FFFDF5, Intensity = 1.10
            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D globalLight = lightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1.10f;
            globalLight.color = new Color(1.0f, 253f / 255f, 245f / 255f, 1f);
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
            Tilemap tmMudAndTrail = CreateTilemap(gridObj.transform, "Tilemap_GroundDetail", "GroundDetail", 1, false);
            Tilemap tmShrineFloor = CreateTilemap(gridObj.transform, "Tilemap_ShrineFloor", "GroundDetail", 2, false);
            Tilemap tmCliffs = CreateTilemap(gridObj.transform, "Tilemap_Cliffs", "Props_Low", 2, true);
            Tilemap tmCliffLedges = CreateTilemap(gridObj.transform, "Tilemap_CliffLedges", "Props_Low", 3, true);
            tmCliffLedges.transform.localPosition = new Vector3(0f, 3f / 64f, 0f);

            // =========================================================================
            // 1. NEN CO RUNG MUA THU TUOI (glade_grass_r0c0..r1c2 + glade_pebble_turf + glade_green_blend_N)
            // =========================================================================
            string[] autumnGrassVariants =
            {
                "glade_grass_r0c0",
                "glade_grass_r0c1",
                "glade_grass_r1c2"
            };

            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    int hash = Mathf.Abs((x * 73856093) ^ (y * 19349663));
                    string tileName;

                    // Dai chuyen sac xanh ngoc -> vang thu ngay sat chan vach da Bac (Y = 5..6)
                    if (y == 6 || (y == 5 && (x <= -14 || (x >= -9 && x <= -5) || (x >= 4 && x <= 8) || x >= 14)))
                    {
                        tileName = (hash % 2 == 0) ? "glade_grass_r1c0" : "glade_green_blend_N";
                    }
                    else if (hash % 11 == 0)
                    {
                        tileName = "glade_grass_r0c2"; // Co diem hoa trang nho
                    }
                    else if (hash % 9 == 0)
                    {
                        tileName = (hash % 2 == 0) ? "glade_grass_r1c1" : "glade_pebble_turf"; // Co soi nho
                    }
                    else
                    {
                        tileName = autumnGrassVariants[hash % autumnGrassVariants.Length];
                    }

                    SetTile(tmGround, x, y, tileName);
                }
            }

            // =========================================================================
            // 2. CUM CO SOI & HOA TU NHIEN (bo cac o dat bun chu nhat cung giua bai)
            // =========================================================================
            SetTile(tmMudAndTrail, -10, 3, "glade_pebble_turf");
            SetTile(tmMudAndTrail,  -9, 2, "glade_pebble_turf");
            SetTile(tmMudAndTrail,   1,-8, "glade_pebble_turf");
            SetTile(tmMudAndTrail,   2,-9, "glade_pebble_turf");
            PaintRoundedMud2x2(tmMudAndTrail, "glade_mud_patch", 2, 10);   // Cao nguyen Bac (khu kin phia sau vach)

            // =========================================================================
            // 3. DUONG DAT UON LUON (glade_road_winding_r0c0..r2c3)
            //    Tu cua Tay (noi cau da Map 1A) uon mem qua trung tam va an muot duoi da lat Den Kiem Co
            // =========================================================================
            // Doan Tay -> Trung tam (Y = -2) co 2 nhip uon S-curve tu nhien (r2c1 -> r2c2)
            for (int x = MinX; x <= -13; x++) SetTile(tmMudAndTrail, x, -2, "glade_road_winding_r0c0");
            SetTile(tmMudAndTrail, -12, -2, "glade_road_winding_r2c1");
            SetTile(tmMudAndTrail, -11, -2, "glade_road_winding_r2c2");
            for (int x = -10; x <= -7; x++) SetTile(tmMudAndTrail, x, -2, "glade_road_winding_r0c0");
            SetTile(tmMudAndTrail, -6, -2, "glade_road_winding_r2c1");
            SetTile(tmMudAndTrail, -5, -2, "glade_road_winding_r2c2");
            for (int x = -4; x <= 0; x++) SetTile(tmMudAndTrail, x, -2, "glade_road_winding_r0c0");

            // Khuc uon mem len san da Den Kiem Co (an muot ben duoi Tilemap_ShrineFloor Order 2, 0 dau cut tho)
            SetTile(tmMudAndTrail, 1, -2, "glade_road_winding_r1c1"); // W <-> N
            SetTile(tmMudAndTrail, 1, -1, "glade_road_winding_r0c1"); // S <-> E
            SetTile(tmMudAndTrail, 2, -1, "glade_road_winding_r0c0"); // W <-> E
            SetTile(tmMudAndTrail, 3, -1, "glade_road_winding_r2c1"); // uon nhe
            SetTile(tmMudAndTrail, 4, -1, "glade_road_winding_r1c1"); // W <-> N
            SetTile(tmMudAndTrail, 4,  0, "glade_road_winding_r0c1"); // S <-> E
            SetTile(tmMudAndTrail, 5,  0, "glade_road_winding_r1c1"); // W <-> N
            SetTile(tmMudAndTrail, 5,  1, "glade_road_winding_r0c1"); // S <-> E
            SetTile(tmMudAndTrail, 6,  1, "glade_road_winding_r0c0"); // W <-> E
            SetTile(tmMudAndTrail, 7,  1, "glade_road_winding_r1c1"); // An duoi san da (7, 1) -> (7, 2)

            // Duong mon trang tri tren cao nguyen Bac (bi chan kin boi vach da 3 tang, khop map1B.png)
            SetTile(tmMudAndTrail, -1, 10, "glade_road_winding_r0c3");
            SetTile(tmMudAndTrail, -1, 11, "glade_road_winding_r0c3");
            SetTile(tmMudAndTrail, -1, 12, "glade_road_winding_r0c3");

            // =========================================================================
            // 4. SAN DEN KIEM CO 9-SLICE (shrine_floor_ruined_r0c0..r2c2)
            //    Khung 5x5 tai X = 6..10, Y = 1..5 (tam san = (8.5, 3.5))
            // =========================================================================
            PaintNineSlice(tmShrineFloor, "shrine_floor_ruined", 6, 1, 10, 5);

            // =========================================================================
            // 5. VACH DA REU CAO 3 TANG + BAC CHUYEN TIEP (cliff_glade_tall_* & cliff_earth_low_*)
            //    Chay kin toan bo canh Bac (khong khe ho, tmCliffLedges nang +3px bit kin khe chan)
            // =========================================================================
            PaintTallCliffSegment(tmCliffs, MinX, MaxX, 7, capLeft: false, capRight: false);

            // 4 mui vach bac thap (cliff_earth_low_r0c0..r0c2) giat cap tien ra truoc tai Y = 6 (khop dang map1B.png)
            PaintLowCliffSegment(tmCliffLedges, MinX, -14, 6, capLeft: false, capRight: true);
            PaintLowCliffSegment(tmCliffLedges, -9, -5, 6, capLeft: true, capRight: true);
            PaintLowCliffSegment(tmCliffLedges, 4, 8, 6, capLeft: true, capRight: true);
            PaintLowCliffSegment(tmCliffLedges, 14, MaxX, 6, capLeft: true, capRight: false);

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

        private static void PaintRoundedMud2x2(Tilemap tm, string prefix, int minX, int minY)
        {
            SetTile(tm, minX,     minY + 1, $"{prefix}_r0c0");
            SetTile(tm, minX + 1, minY + 1, $"{prefix}_r0c2");
            SetTile(tm, minX,     minY,     $"{prefix}_r2c0");
            SetTile(tm, minX + 1, minY,     $"{prefix}_r2c2");
        }

        private static void PaintNineSlice(Tilemap tm, string prefix, int minX, int minY, int maxX, int maxY)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int row = (y == maxY) ? 0 : (y == minY ? 2 : 1);
                    int col = (x == minX) ? 0 : (x == maxX ? 2 : 1);
                    SetTile(tm, x, y, $"{prefix}_r{row}c{col}");
                }
            }
        }

        private static void PaintTallCliffSegment(Tilemap tm, int xStart, int xEnd, int baseY, bool capLeft, bool capRight)
        {
            for (int x = xStart; x <= xEnd; x++)
            {
                int col = 1;
                if (x == xStart && capLeft) col = 0;
                else if (x == xEnd && capRight) col = 2;

                SetTile(tm, x, baseY + 2, $"cliff_glade_tall_r0c{col}");
                SetTile(tm, x, baseY + 1, $"cliff_glade_tall_r1c{col}");
                SetTile(tm, x, baseY,     $"cliff_glade_tall_r2c{col}");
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

            string assetPath = $"{TilesFolder1B}/Tile_{spriteName}.asset";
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

        private static void BuildShrineAndCliffFences(Transform parent)
        {
            // =========================================================================
            // 1. CUM THANH DIA DEN KIEM CO (TAM X = 8.5, Y = 1..5 - DOI XUNG KHOP MAP 1B)
            // =========================================================================
            Transform shrine = CreateGroup(parent, "Ancient_Sword_Shrine");

            // Tru Obelisk trung tam phia sau be kiem (can gon trong san, khong choi len bui vach da)
            PlaceSprite(shrine, "Shrine_Obelisk_Center", "shrine_obelisk_center_tall",
                new Vector3(8.5f, 4.15f, 0f), "Y_Sorted", 0, true,
                new Vector2(1.45f, 0.75f), new Vector2(0f, 0.42f));

            // Be kiem co o chinh tam san den
            GameObject altarObj = PlaceSprite(shrine, "Altar_Pedestal_Sword", "altar_pedestal_sword_64",
                new Vector3(8.5f, 2.25f, 0f), "Y_Sorted", 0, true,
                new Vector2(1.45f, 0.85f), new Vector2(0f, 0.48f));
            if (altarObj != null)
            {
                _altarRendererRef = altarObj.GetComponent<SpriteRenderer>();
            }

            // Hao quang linh thieng (altar_sword_glow_aura) phu nhe len thanh kiem
            _altarGlowAuraRef = PlaceOverlay(shrine, "Altar_Sword_GlowAura", "altar_sword_glow_aura",
                new Vector3(8.5f, 2.25f, 0f), "AtmosphereFX", 12, new Color(1f, 1f, 1f, 0.82f), Vector3.one);

            // Prefab VFX_SwordPull (chay san state beacon_idle) ngay tren mui kiem
            GameObject vfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.SwordPullVfxPrefabPath);
            if (vfxPrefab != null)
            {
                GameObject vfxInst = PrefabUtility.InstantiatePrefab(vfxPrefab, shrine) as GameObject;
                if (vfxInst != null)
                {
                    vfxInst.name = "VFX_SwordPull";
                    vfxInst.transform.position = new Vector3(8.5f, 3.55f, 0f);
                    _altarVfxAnimatorRef = vfxInst.GetComponent<Animator>();
                }
            }

            // Den PointLight2D nhe mau xanh ngoc pha vang am (#8FF5E8, Intensity = 0.55) ngay tam be kiem
            GameObject altarLightObj = new GameObject("Altar_PointLight2D");
            altarLightObj.transform.SetParent(shrine, false);
            altarLightObj.transform.position = new Vector3(8.5f, 3.35f, 0f);
            Light2D altarLight = altarLightObj.AddComponent<Light2D>();
            altarLight.lightType = Light2D.LightType.Point;
            altarLight.color = new Color(143f / 255f, 245f / 255f, 232f / 255f, 1f); // #8FF5E8
            altarLight.intensity = 0.55f;
            altarLight.pointLightInnerRadius = 0.65f;
            altarLight.pointLightOuterRadius = 4.4f;
            altarLight.falloffIntensity = 0.65f;
            _altarPointLightRef = altarLight;

            // Canh trai den kiem: Bia khac co + Da Rune S + Manh vo
            PlaceSprite(shrine, "Shrine_Tablet_Inscribed_Left", "shrine_tablet_inscribed_left",
                new Vector3(6.35f, 3.95f, 0f), "Y_Sorted", 0, true,
                new Vector2(1.25f, 0.6f), new Vector2(0f, 0.35f));
            PlaceSprite(shrine, "Shrine_Runestone_S_Left", "shrine_runestone_S_left",
                new Vector3(5.35f, 3.05f, 0f), "Y_Sorted", 0, true,
                new Vector2(0.7f, 0.5f), new Vector2(0f, 0.3f));
            PlaceSprite(shrine, "Shrine_SlabBroken_Left", "shrine_slab_broken_pair",
                new Vector3(5.4f, 2.0f, 0f), "Props_Low", 4, false);
            PlaceSprite(shrine, "Shrine_PebbleDebris_Left", "shrine_pebble_debris",
                new Vector3(6.2f, 1.35f, 0f), "Props_Low", 4, false);

            // Canh phai den kiem: Da Rune Cao + Da Rune P + Manh vo
            PlaceSprite(shrine, "Shrine_Runestone_Tall_Right", "shrine_runestone_tall_right",
                new Vector3(10.55f, 4.0f, 0f), "Y_Sorted", 0, true,
                new Vector2(0.75f, 0.55f), new Vector2(0f, 0.32f));
            PlaceSprite(shrine, "Shrine_Runestone_P_Right", "shrine_runestone_P_right",
                new Vector3(11.45f, 3.0f, 0f), "Y_Sorted", 0, true,
                new Vector2(0.7f, 0.5f), new Vector2(0f, 0.3f));
            PlaceSprite(shrine, "Shrine_SlabBroken_Right", "shrine_slab_broken_pair",
                new Vector3(10.75f, 1.9f, 0f), "Props_Low", 4, false);
            PlaceSprite(shrine, "Shrine_PebbleDebris_Right", "shrine_pebble_debris",
                new Vector3(9.75f, 1.15f, 0f), "Props_Low", 4, false);

            // =========================================================================
            // 2. HANG RAO GO MEP VACH DA BAC (KHOP CHINH XAC 15px = 0.234375u, 0 KE HO!)
            // =========================================================================
            Transform cliffFences = CreateGroup(parent, "North_Cliff_Fences");
            const float fenceHighY = 9.65f;
            const float fenceLowY = fenceHighY - (15f / 64f); // Khop dung 15px do lech cua r0c3 & corner_L

            // Doan Tay (tu mep trai X = -17.5 den sat duong mon Bac X = -2.5)
            PlaceSprite(cliffFences, "CliffFence_W_0", "cliff_fence_kit_r0c1", new Vector3(-17.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_W_1", "cliff_fence_kit_r0c0", new Vector3(-16.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_W_2", "cliff_fence_kit_r0c0", new Vector3(-15.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_W_3", "cliff_fence_kit_r0c0", new Vector3(-14.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_W_Up", "cliff_fence_corner_L", new Vector3(-13.5f, fenceHighY, 0f), "Y_Sorted", 0, false);

            PlaceSprite(cliffFences, "CliffFence_NW_0", "cliff_fence_kit_r0c0", new Vector3(-12.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_NW_1", "cliff_fence_kit_r0c0", new Vector3(-11.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_NW_2", "cliff_fence_kit_r0c0", new Vector3(-10.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_NW_Down", "cliff_fence_kit_r0c3", new Vector3(-9.5f, fenceHighY, 0f), "Y_Sorted", 0, false);

            PlaceSprite(cliffFences, "CliffFence_MW_0", "cliff_fence_kit_r0c0", new Vector3(-8.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_MW_1", "cliff_fence_kit_r0c0", new Vector3(-7.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_MW_2", "cliff_fence_kit_r0c0", new Vector3(-6.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_MW_3", "cliff_fence_kit_r0c0", new Vector3(-5.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_MW_Up", "cliff_fence_corner_L", new Vector3(-4.5f, fenceHighY, 0f), "Y_Sorted", 0, false);

            PlaceSprite(cliffFences, "CliffFence_CL_0", "cliff_fence_kit_r0c0", new Vector3(-3.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_CL_End", "cliff_fence_kit_r0c2", new Vector3(-2.5f, fenceHighY, 0f), "Y_Sorted", 0, false);

            // Doan Dong (chay lien mach 100% tu sat duong mon Bac X = 0.5 den het mep phai X = 17.5, KHONG ke ho 4.7u)
            PlaceSprite(cliffFences, "CliffFence_CR_Start", "cliff_fence_kit_r0c1", new Vector3(0.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_CR_0", "cliff_fence_kit_r0c0", new Vector3(1.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_CR_1", "cliff_fence_kit_r0c0", new Vector3(2.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_CR_Down", "cliff_fence_kit_r0c3", new Vector3(3.5f, fenceHighY, 0f), "Y_Sorted", 0, false);

            PlaceSprite(cliffFences, "CliffFence_ME_0", "cliff_fence_kit_r0c0", new Vector3(4.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_ME_1", "cliff_fence_kit_r0c0", new Vector3(5.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_ME_2", "cliff_fence_kit_r0c0", new Vector3(6.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_ME_3", "cliff_fence_kit_r0c0", new Vector3(7.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_ME_Up", "cliff_fence_corner_L", new Vector3(8.5f, fenceHighY, 0f), "Y_Sorted", 0, false);

            PlaceSprite(cliffFences, "CliffFence_E_0", "cliff_fence_kit_r0c0", new Vector3(9.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_E_1", "cliff_fence_kit_r0c0", new Vector3(10.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_E_2", "cliff_fence_kit_r0c0", new Vector3(11.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_E_3", "cliff_fence_kit_r0c0", new Vector3(12.5f, fenceHighY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_E_Down", "cliff_fence_kit_r0c3", new Vector3(13.5f, fenceHighY, 0f), "Y_Sorted", 0, false);

            PlaceSprite(cliffFences, "CliffFence_FarE_0", "cliff_fence_kit_r0c0", new Vector3(14.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_FarE_1", "cliff_fence_kit_r0c0", new Vector3(15.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_FarE_2", "cliff_fence_kit_r0c0", new Vector3(16.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
            PlaceSprite(cliffFences, "CliffFence_FarE_End", "cliff_fence_kit_r0c2", new Vector3(17.5f, fenceLowY, 0f), "Y_Sorted", 0, false);
        }

        #endregion

        #region 03_Nature_And_Forest

        private static void BuildAutumnForestAndNature(Transform parent)
        {
            // =========================================================================
            // 1. RUNG CAO NGUYEN BAC (Y = 10..12, TREN DINH VACH DA)
            // =========================================================================
            Transform northForest = CreateGroup(parent, "North_Plateau_Forest");

            (float x, float y, string sp)[] northTrees =
            {
                (-16.5f, 10.2f, "tree_oak_emerald_3x3"),
                (-14.2f, 10.6f, "tree_oak_autumn_gold_3x3"),
                (-11.5f, 10.1f, "tree_oak_emerald_3x3"),
                (-9.2f,  10.8f, "tree_birch_autumn_2x2"),
                (-7.0f,  10.3f, "tree_oak_autumn_gold_3x3"),
                (-4.4f,  10.9f, "tree_sapling_small"),
                (-3.0f,  11.1f, "tree_sapling_small"),
                ( 1.2f,  11.0f, "tree_sapling_small"),
                ( 4.4f,  10.6f, "tree_sapling_small"),
                ( 6.4f,  10.3f, "tree_oak_emerald_3x3"),
                ( 8.8f,  10.9f, "tree_birch_autumn_2x2"),
                (10.8f,  10.2f, "tree_oak_autumn_gold_3x3"),
                (13.4f,  10.7f, "tree_oak_emerald_3x3"),
                (15.6f,  10.1f, "tree_oak_autumn_gold_3x3"),
                (17.0f,  11.0f, "tree_sapling_small")
            };
            for (int i = 0; i < northTrees.Length; i++)
            {
                PlaceTree(northForest, $"NorthTree_{i}", northTrees[i].sp, new Vector3(northTrees[i].x, northTrees[i].y, 0f));
            }

            // Bui & da tren dinh vach & chan vach thap (dat sach tren tham co, khong cat ngang vien da)
            PlaceSprite(northForest, "NorthCliff_Bush_L", "bush_olive_moss", new Vector3(-7.0f, 5.72f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "NorthCliff_Bush_R", "bush_olive_moss", new Vector3(6.5f, 5.72f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "NorthPlateau_Rock_L", "rock_moss_glade", new Vector3(-12.8f, 10.3f, 0f), "Y_Sorted", 0, false);
            PlaceSprite(northForest, "NorthPlateau_Rock_R", "rock_moss_glade", new Vector3(11.6f, 10.3f, 0f), "Y_Sorted", 0, false);

            // =========================================================================
            // 2. HAI CANH LOI VAO PHIA TAY (CHUA CUA MO RONG Y = -3..-1 CHO MAP 1A -> 1B)
            // =========================================================================
            Transform westFlanks = CreateGroup(parent, "West_Entrance_Forest");

            (float x, float y, string sp)[] westFlankTrees =
            {
                // Canh Tay-Bac (phia tren cua Tay: Y = 0..5)
                (-17.0f, 4.1f, "tree_dead_snag_2x2"),
                (-14.6f, 3.8f, "tree_oak_autumn_gold_3x3"),
                (-11.8f, 4.4f, "tree_oak_autumn_gold_3x3"),
                (-16.8f, 1.5f, "tree_oak_emerald_3x3"),
                (-14.5f, 1.4f, "tree_sapling_small"),
                (-12.6f, 2.2f, "tree_oak_emerald_3x3"),
                (-16.0f, 0.1f, "tree_sapling_small"),
                (-13.8f, 0.0f, "tree_oak_emerald_3x3"),
                (-11.4f, 0.2f, "tree_oak_emerald_3x3"),
                (-12.5f, -0.3f, "tree_sapling_tiny"),

                // Canh Tay-Nam (phia duoi cua Tay: Y = -12..-4)
                (-16.8f, -4.4f, "tree_oak_emerald_3x3"),
                (-14.2f, -4.6f, "tree_sapling_small"),
                (-12.0f, -4.2f, "tree_oak_emerald_3x3"),
                (-16.5f, -6.8f, "tree_oak_autumn_gold_3x3"),
                (-14.4f, -6.5f, "tree_birch_autumn_2x2"),
                (-12.6f, -6.4f, "tree_oak_emerald_3x3"),
                (-10.5f, -5.8f, "tree_oak_emerald_3x3"),
                (-16.4f, -9.2f, "tree_oak_emerald_3x3"),
                (-14.0f, -9.0f, "tree_oak_autumn_gold_3x3"),
                (-11.6f, -8.8f, "tree_sapling_small"),
                (-15.5f, -11.4f, "tree_oak_emerald_3x3"),
                (-13.2f, -11.2f, "tree_oak_autumn_gold_3x3"),
                (-10.8f, -10.8f, "tree_sapling_small")
            };
            for (int i = 0; i < westFlankTrees.Length; i++)
            {
                PlaceTree(westFlanks, $"WestFlankTree_{i}", westFlankTrees[i].sp, new Vector3(westFlankTrees[i].x, westFlankTrees[i].y, 0f));
            }

            // =========================================================================
            // 3. CUM CAY TRUNG TAM BAC & RUNG KHOA KIN CANH DONG - NAM
            // =========================================================================
            Transform eastAndSouthForest = CreateGroup(parent, "East_South_And_CenterGrove");

            (float x, float y, string sp)[] eastSouthTrees =
            {
                // Cum cay giua-Bac ngan nhe giua bai Tay-Bac & Den Kiem Co (giong map1B.png)
                (-1.2f,  4.8f, "tree_oak_emerald_3x3"),
                ( 1.2f,  4.9f, "tree_sapling_small"),
                ( 2.8f,  3.8f, "tree_oak_autumn_gold_3x3"),
                ( 0.8f,  2.9f, "tree_oak_emerald_3x3"),
                (-2.2f,  3.4f, "tree_sapling_small"),

                // Canh Dong (X = 12..17, khoa kin 100% mep Dong)
                (12.2f,  4.5f, "tree_oak_emerald_3x3"),
                (14.6f,  3.6f, "tree_birch_autumn_2x2"),
                (16.2f,  4.2f, "tree_oak_autumn_gold_3x3"),
                (16.8f,  1.6f, "tree_birch_autumn_2x2"),
                (14.8f,  1.2f, "tree_sapling_small"),
                (16.2f, -0.8f, "tree_oak_emerald_3x3"),
                (14.4f, -1.6f, "tree_oak_autumn_gold_3x3"),
                (12.8f, -2.4f, "tree_oak_emerald_3x3"),
                (11.4f, -3.6f, "tree_oak_autumn_gold_3x3"),
                (15.6f, -4.4f, "tree_oak_emerald_3x3"),
                (11.2f, -6.4f, "tree_dead_snag_2x2"),
                (14.2f, -6.8f, "tree_sapling_small"),
                (16.4f, -7.2f, "tree_oak_autumn_gold_3x3"),
                (13.2f, -9.2f, "tree_birch_autumn_2x2"),
                (15.8f, -9.8f, "tree_oak_emerald_3x3"),
                (11.2f, -10.8f, "tree_sapling_small"),
                (14.0f, -11.6f, "tree_oak_autumn_gold_3x3"),
                (16.4f, -11.8f, "tree_oak_emerald_3x3"),

                // Canh Nam (4 cay soi lon canh bien Nam + cay nho, khoa kin 100% mep Nam)
                (-6.0f, -11.6f, "tree_oak_emerald_3x3"),
                (-1.6f, -11.2f, "tree_oak_autumn_gold_3x3"),
                ( 2.8f, -11.6f, "tree_oak_emerald_3x3"),
                ( 6.6f, -10.9f, "tree_oak_autumn_gold_3x3"),
                ( 9.2f, -11.8f, "tree_oak_emerald_3x3"),
                (-8.4f, -11.5f, "tree_sapling_small"),
                ( 8.6f, -8.5f,  "tree_sapling_tiny"),
                ( 9.4f, -6.2f,  "tree_sapling_small")
            };
            for (int i = 0; i < eastSouthTrees.Length; i++)
            {
                PlaceTree(eastAndSouthForest, $"EastSouthTree_{i}", eastSouthTrees[i].sp, new Vector3(eastSouthTrees[i].x, eastSouthTrees[i].y, 0f));
            }

            // =========================================================================
            // 4. DAO CU THIEN NHIEN MUA THU (BUI, DA REU, GOC CAY, KHUC GO, LA RUNG, CANH KHO)
            //    Bo tri sat ria, giu long bai trung tam thoang rong de di chuyen 8 huong ne don
            // =========================================================================
            Transform natureProps = CreateGroup(parent, "Autumn_Glade_NatureProps");

            // Khuc go rong & goc cay (khop vi tri map1B.png)
            PlaceSprite(natureProps, "Log_Mossy_NW", "log_mossy_hollow", new Vector3(-10.4f, 4.15f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(natureProps, "Log_Mossy_SW1", "log_mossy_hollow", new Vector3(-12.6f, -6.1f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(natureProps, "Log_Mossy_SW2", "log_mossy_hollow", new Vector3(-8.4f, -8.1f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(natureProps, "Log_Mossy_SE", "log_mossy_hollow", new Vector3(9.6f, -8.4f, 0f), "Y_Sorted", 0, true, new Vector2(0.85f, 0.45f), new Vector2(0f, 0.22f));

            PlaceSprite(natureProps, "Stump_CenterNorth", "stump_glade_ring", new Vector3(-3.6f, 4.45f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(natureProps, "Stump_SW1", "stump_glade_ring", new Vector3(-10.3f, -6.8f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(natureProps, "Stump_SW2", "stump_glade_ring", new Vector3(-12.2f, -9.6f, 0f), "Y_Sorted", 0, true, new Vector2(0.65f, 0.45f), new Vector2(0f, 0.22f));

            // Cum da reu & da doi
            PlaceSprite(natureProps, "Rock_WestEntry_N", "rock_moss_glade", new Vector3(-15.0f, -0.3f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(natureProps, "Rock_CenterNorth", "rock_twin_grey", new Vector3(0.15f, 2.25f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.45f), new Vector2(0f, 0.22f));
            PlaceSprite(natureProps, "Rock_EastShrine", "rock_moss_glade", new Vector3(13.3f, 4.25f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(natureProps, "Rock_SouthWest", "rock_moss_glade", new Vector3(-8.2f, -11.0f, 0f), "Y_Sorted", 0, true, new Vector2(0.8f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(natureProps, "Rock_EastForest", "rock_moss_glade", new Vector3(14.5f, -3.9f, 0f), "Y_Sorted", 0, true, new Vector2(0.8f, 0.5f), new Vector2(0f, 0.25f));
            PlaceSprite(natureProps, "Rock_SouthEast", "rock_twin_grey", new Vector3(12.2f, -10.8f, 0f), "Y_Sorted", 0, true, new Vector2(0.75f, 0.45f), new Vector2(0f, 0.22f));

            // Bui o-liu khoa mem ria rung & bien Nam
            (float x, float y, string sp)[] bushes =
            {
                (-15.8f, -0.5f, "bush_olive_moss"),
                (-15.5f, -3.5f, "bush_olive_double"),
                (-10.4f, -3.8f, "bush_olive_moss"),
                (-4.0f, -11.8f, "bush_olive_double"),
                ( 0.5f, -11.8f, "bush_olive_double"),
                ( 4.6f, -11.8f, "bush_olive_moss"),
                (13.2f,  2.2f,  "bush_olive_moss"),
                (13.6f, -5.6f,  "bush_olive_double"),
                (10.8f, -11.6f, "bush_olive_double")
            };
            for (int i = 0; i < bushes.Length; i++)
            {
                PlaceSprite(natureProps, $"GladeBush_{i}", bushes[i].sp, new Vector3(bushes[i].x, bushes[i].y, 0f), "Y_Sorted", 0, false);
            }

            // La thu rung cam/vang & canh kho rai tu nhien (khong collider de chay muot)
            PlaceSprite(natureProps, "Leaves_Orange_WestEntry", "pile_autumn_leaves_orange", new Vector3(-13.2f, -1.1f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_Orange_NW", "pile_autumn_leaves_orange", new Vector3(-6.4f, 0.6f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_Orange_CenterN", "pile_autumn_leaves_orange", new Vector3(-0.6f, 3.1f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_Orange_SW", "pile_autumn_leaves_orange", new Vector3(-9.2f, -3.6f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_Orange_South", "pile_autumn_leaves_orange", new Vector3(-5.8f, -8.8f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_Orange_East", "pile_autumn_leaves_orange", new Vector3(6.8f, -3.3f, 0f), "Props_Low", 4, false);

            PlaceSprite(natureProps, "Leaves_Gold_1", "pile_leaves_gold_scatter", new Vector3(-8.4f, -0.6f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_Gold_2", "pile_leaves_gold_scatter", new Vector3(3.4f, 1.8f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Leaves_Gold_3", "pile_leaves_gold_scatter", new Vector3(1.6f, -5.6f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Twigs_1", "twigs_branch_debris", new Vector3(-9.5f, 2.5f, 0f), "Props_Low", 4, false);
            PlaceSprite(natureProps, "Twigs_2", "twigs_branch_debris", new Vector3(4.2f, -6.8f, 0f), "Props_Low", 4, false);
        }

        private static void PlaceTree(Transform parent, string name, string spriteName, Vector3 pos)
        {
            Vector2 colSize = spriteName.Contains("3x3") ? new Vector2(1.1f, 0.7f)
                : spriteName.Contains("2x2") ? new Vector2(0.85f, 0.55f)
                : new Vector2(0.55f, 0.4f);

            PlaceSprite(parent, name, spriteName, pos, "Y_Sorted", 0, true, colSize, new Vector2(0f, 0.35f));
        }

        #endregion

        #region 04_CombatYard_Props

        private static void BuildCombatTutorialMonsters(Transform parent)
        {
            Transform monsters = CreateGroup(parent, "Tutorial_Monsters");

            GameObject slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.SlimePrefabPath);
            GameObject wolfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtSetupTool.WolfPrefabPath);

            // 3 Forest Slime o bai co Tay-Nam / Trung tam
            Vector3[] slimePositions =
            {
                new Vector3(-6.8f,  1.2f, 0f),
                new Vector3(-5.2f, -5.8f, 0f),
                new Vector3(-0.8f, -7.8f, 0f)
            };

            for (int i = 0; i < slimePositions.Length; i++)
            {
                if (slimePrefab != null)
                {
                    GameObject inst = PrefabUtility.InstantiatePrefab(slimePrefab, monsters) as GameObject;
                    if (inst != null)
                    {
                        inst.name = $"Monster_ForestSlime_0{i + 1}";
                        inst.transform.position = slimePositions[i];
                        RpgEnemyController enemy = inst.AddComponent<RpgEnemyController>();
                        enemy.ConfigurePreset(50, 1.5f, 5.2f, 0.78f, 8, false);
                    }
                }
                else
                {
                    PlaceSprite(monsters, $"Monster_ForestSlime_0{i + 1}", "slime_idle", slimePositions[i], "Y_Sorted", 0, true, new Vector2(0.55f, 0.4f), new Vector2(0f, 0.2f));
                }
            }

            // 2 Corrupted Wolf canh khoang san giua / Dong-Nam gan truc tien len Den Kiem
            Vector3[] wolfPositions =
            {
                new Vector3(2.4f, -3.6f, 0f),
                new Vector3(5.2f, -1.2f, 0f)
            };

            for (int i = 0; i < wolfPositions.Length; i++)
            {
                if (wolfPrefab != null)
                {
                    GameObject inst = PrefabUtility.InstantiatePrefab(wolfPrefab, monsters) as GameObject;
                    if (inst != null)
                    {
                        inst.name = $"Monster_CorruptedWolf_0{i + 1}";
                        inst.transform.position = wolfPositions[i];
                        RpgEnemyController enemy = inst.AddComponent<RpgEnemyController>();
                        enemy.ConfigurePreset(75, 2.8f, 6.4f, 0.92f, 14, false);
                    }
                }
                else
                {
                    PlaceSprite(monsters, $"Monster_CorruptedWolf_0{i + 1}", "wolf_idle", wolfPositions[i], "Y_Sorted", 0, true, new Vector2(0.7f, 0.45f), new Vector2(0f, 0.24f));
                }
            }
        }

        #endregion

        #region 05_Canopy_And_Shadows

        private static void BuildCanopyAndShadows(Transform parent)
        {
            // 1. Khung tan cay tren cao lien mach om sat 4 canh & 4 goc vien ngoai (X=-18..18, Y=-13..13), 0 ke ho goc NE/SE
            Transform canopyFrame = CreateGroup(parent, "Overhead_Canopy_Frame");

            PlaceOverlay(canopyFrame, "Canopy_Corner_NW", "canopy_corner_NW",
                new Vector3(-16.65f, 11.75f, 0f), "Canopy", 12, Color.white, new Vector3(1.50f, 1.50f, 1f));
            PlaceOverlay(canopyFrame, "Canopy_Corner_NE", "canopy_corner_NE",
                new Vector3(16.65f, 11.75f, 0f), "Canopy", 12, Color.white, new Vector3(1.50f, 1.50f, 1f));
            PlaceOverlay(canopyFrame, "Canopy_Corner_SW", "canopy_corner_SW",
                new Vector3(-16.65f, -11.75f, 0f), "Canopy", 12, Color.white, new Vector3(1.50f, 1.50f, 1f));
            PlaceOverlay(canopyFrame, "Canopy_Corner_SE", "canopy_corner_SE",
                new Vector3(16.65f, -11.75f, 0f), "Canopy", 12, Color.white, new Vector3(1.50f, 1.50f, 1f));

            // Vien Bac & Nam rai deu khit tu -14.8 -> +14.8 (noi chong kin, 0 ho!)
            for (int i = 0; i <= 13; i++)
            {
                float x = Mathf.Lerp(-14.8f, 14.8f, i / 13f);
                PlaceOverlay(canopyFrame, $"Canopy_Edge_N_{i}", "canopy_edge_N",
                    new Vector3(x, 12.60f, 0f), "Canopy", 10, Color.white, new Vector3(1.50f, 1.40f, 1f));
                PlaceOverlay(canopyFrame, $"Canopy_Edge_S_{i}", "canopy_edge_S",
                    new Vector3(x, -12.60f, 0f), "Canopy", 10, Color.white, new Vector3(1.50f, 1.40f, 1f));
            }

            // Vien Tay & Dong om sat mep +-18.0 (tuck mep phang ra ngoai -18.0 de chi lo phan tan la mem vao rung)
            for (int i = 0; i <= 7; i++)
            {
                float y = Mathf.Lerp(-10.0f, 4.2f, i / 7f);
                if (y < -3.0f || y > 0.6f)
                {
                    GameObject westStrip = PlaceOverlay(canopyFrame, $"Canopy_Edge_W_{i}", "canopy_edge_N",
                        new Vector3(-18.18f, y, 0f), "Canopy", 10, Color.white, new Vector3(1.45f, 1.35f, 1f));
                    if (westStrip != null) westStrip.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }

                GameObject eastStrip = PlaceOverlay(canopyFrame, $"Canopy_Edge_E_{i}", "canopy_edge_N",
                    new Vector3(18.18f, y, 0f), "Canopy", 10, Color.white, new Vector3(1.45f, 1.35f, 1f));
                if (eastStrip != null) eastStrip.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            }

            // 2. Dai Contact Shadow Soft Multiply lien mach chan vach da giat cap & chan Den Kiem Co
            MapShadowController shadowCtrl = MapShadowBuilderHelper.CreateSceneShadowController(parent, MapShadowPreset.Map1B);
            _sprites.TryGetValue("shadow_cliff_edge_h", out Sprite cliffShadowSp);

            Transform cliffShadows = CreateGroup(parent, "Subtle_Cliff_Shadows");
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Ledge_FarW", cliffShadowSp, shadowCtrl.contactShadowMaterial, -18f, -14f, 6.0f, 0.58f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Tall_W", cliffShadowSp, shadowCtrl.contactShadowMaterial, -13f, -10f, 7.0f, 0.74f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Ledge_MidW", cliffShadowSp, shadowCtrl.contactShadowMaterial, -9f, -5f, 6.0f, 0.58f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Tall_C", cliffShadowSp, shadowCtrl.contactShadowMaterial, -4f, 3f, 7.0f, 0.74f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Ledge_MidE", cliffShadowSp, shadowCtrl.contactShadowMaterial, 4f, 8f, 6.0f, 0.58f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Tall_E", cliffShadowSp, shadowCtrl.contactShadowMaterial, 9f, 13f, 7.0f, 0.74f);
            MapShadowBuilderHelper.PlaceContactStrip(cliffShadows, "CliffContact_Ledge_FarE", cliffShadowSp, shadowCtrl.contactShadowMaterial, 14f, 17f, 6.0f, 0.58f);

            // Khong dat them bong bau duc duoi chan be kiem / bia da (chi dung bong do nghieng Soft Multiply)

            // 3. Tia nang ban ngay cuc nhe (alpha = 0.09-0.11, soi nhe xuong Den Kiem Co)
            Transform sunbeams = CreateGroup(parent, "Light_Sunbeams");
            PlaceOverlay(sunbeams, "Sunbeam_SwordShrine", "sunbeam_diagonal_large",
                new Vector3(8.2f, 4.1f, 0f), "AtmosphereFX", 2, new Color(1.0f, 0.99f, 0.90f, 0.11f), new Vector3(1.25f, 1.25f, 1f));
            PlaceOverlay(sunbeams, "Sunbeam_GladeCenter", "sunbeam_diagonal_narrow",
                new Vector3(-3.5f, -1.0f, 0f), "AtmosphereFX", 2, new Color(1.0f, 0.98f, 0.88f, 0.09f), new Vector3(1.1f, 1.1f, 1f));
            PlaceOverlay(sunbeams, "Sunbeam_WestPath", "sunbeam_diagonal_narrow",
                new Vector3(-11.5f, -1.8f, 0f), "AtmosphereFX", 2, new Color(1.0f, 0.98f, 0.88f, 0.09f), new Vector3(1.0f, 1.0f, 1f));
        }

        #endregion

        #region 06_Atmosphere_And_VoidFog

        private static void BuildAtmosphereFX(Transform parent)
        {
            // Bui nang & la rung nhe (khong phu suong den duc len bai rung tuoi sang)
            Transform ambient = CreateGroup(parent, "Ambient_Sunlit_FX");
            PlaceOverlay(ambient, "DustMotes_Shrine", "fx_dust_motes_sun_0",
                new Vector3(8.5f, 3.3f, 0f), "AtmosphereFX", 5, new Color(0.85f, 1.0f, 0.96f, 0.48f), new Vector3(1.2f, 1.2f, 1f));
            PlaceOverlay(ambient, "DustMotes_Glade", "fx_dust_motes_sun_1",
                new Vector3(-3.0f, -2.5f, 0f), "AtmosphereFX", 5, new Color(1f, 0.98f, 0.90f, 0.35f), Vector3.one);

            PlaceOverlay(ambient, "GrassSway_1", "fx_grass_sway_green_0", new Vector3(-7.5f, -2.8f, 0f), "Props_Low", 4, Color.white, Vector3.one);
            PlaceOverlay(ambient, "GrassSway_2", "fx_grass_sway_green_1", new Vector3(3.2f, -5.2f, 0f), "Props_Low", 4, Color.white, Vector3.one);

            // VoidFog_PreBoss cuc nhe (alpha = 0.14) om khit 4 goc ban do X=+-18, Y=+-13, khong loi ra ngoai khung
            GameObject preBossObj = new GameObject("VoidFog_PreBoss");
            preBossObj.transform.SetParent(parent, false);
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_NW", "void_fog_vignette_corner",
                new Vector3(-15.30f, 10.50f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.14f), new Vector3(1.35f, 1.25f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_NE", "void_fog_vignette_corner",
                new Vector3(15.30f, 10.50f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.14f), new Vector3(-1.35f, 1.25f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_SW", "void_fog_vignette_corner",
                new Vector3(-15.30f, -10.50f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.14f), new Vector3(1.35f, -1.25f, 1f));
            PlaceOverlay(preBossObj.transform, "PreBoss_Corner_SE", "void_fog_vignette_corner",
                new Vector3(15.30f, -10.50f, 0f), "AtmosphereFX", 10, new Color(0.82f, 0.74f, 0.95f, 0.14f), new Vector3(-1.35f, -1.25f, 1f));
        }

        #endregion

        #region 07_Interactables_And_Spawns

        private static void BuildInteractablesAndSpawns(Transform parent)
        {
            Transform spawns = CreateGroup(parent, "Player_Spawns");
            CreateMarker(spawns, "Spawn_FromMap1A", new Vector3(-15.5f, -1.5f, 0f));

            Transform interactables = CreateGroup(parent, "Interactables");
            GameObject swordAltarTrigger = CreateTriggerZone(interactables, "Interact_SwordAltar",
                new Vector3(8.5f, 2.65f, 0f), new Vector2(2.8f, 2.4f));

            // Gan san SwordAltarInteractable voi du tham chieu sprite rut kiem & VFX/Light
            SwordAltarInteractable altarData = swordAltarTrigger.AddComponent<SwordAltarInteractable>();
            altarData.altarRenderer = _altarRendererRef;
            altarData.swordGlowAuraObject = _altarGlowAuraRef;
            altarData.swordPullVfxAnimator = _altarVfxAnimatorRef;
            altarData.altarPointLight = _altarPointLightRef;
            _sprites.TryGetValue("altar_pedestal_sword_64", out altarData.pedestalWithSwordSprite);
            _sprites.TryGetValue("altar_pedestal_empty_64", out altarData.pedestalEmptySprite);
            _sprites.TryGetValue("sword_ancient_standalone", out altarData.ancientSwordSprite);
            ArenSetupEditor.EnsurePlayerPrefab();
            altarData.weaponHandSprite = ArenSetupEditor.LoadNamedSprite(ArenSetupEditor.ArenWeaponSheetPath, "wp_ancient_sword");
            altarData.weaponSlashFxSprite = ArenSetupEditor.LoadNamedSprite(ArenSetupEditor.ArenWeaponSheetPath, "fx_slash_holy");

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
            // Khoa kin 3 canh Bac, Dong, Nam (0 duong cut thua)
            CreateSolidBoundary(bounds, "Bound_North_Sealed", new Vector3(-0.5f, 12.8f, 0f), new Vector2(38.0f, 1.0f));
            CreateSolidBoundary(bounds, "Bound_East_Sealed",  new Vector3(17.8f, -0.5f, 0f), new Vector2(1.0f, 28.0f));
            CreateSolidBoundary(bounds, "Bound_South_Sealed", new Vector3(-0.5f, -13.3f, 0f), new Vector2(38.0f, 1.0f));

            // Canh Tay: chi chua dung 1 cua loi vao Y = -3.0..0.0 noi voi cau da Dong cua Map 1A
            CreateSolidBoundary(bounds, "Bound_West_Top",    new Vector3(-18.3f,  6.5f, 0f), new Vector2(1.0f, 13.0f));
            CreateSolidBoundary(bounds, "Bound_West_Bottom", new Vector3(-18.3f, -8.3f, 0f), new Vector2(1.0f, 10.6f));
        }

        #endregion

        #region Helpers

        private static Dictionary<string, Sprite> LoadAllSprites()
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(StringComparer.Ordinal);

            string swordGlade64Path = PixelArtSetupTool.FindSwordGlade64PngPath();
            if (!string.IsNullOrEmpty(swordGlade64Path))
            {
                LoadSpritesFromSheet(swordGlade64Path, map);
            }
            else
            {
                Debug.LogError("[BuildMap1BEditor] Khong tim thay file chapter1_moc_khe_sword_glade*.png (64px) trong Assets/_Game/Art/Chapter1/!");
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
