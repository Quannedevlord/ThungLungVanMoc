using System;
using System.Collections.Generic;
using ThungLungVanMoc.Chapter2;
using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Unity 6.3 LTS Scene Builder for Map 2B ("Rừng Sâu Thì Thầm — Đầm Kén Sương Rỗng"):
    /// - Sprawling 76 x 58 deep twilight forest (X = -38..37, Y = -29..28) with rich emerald-indigo atmosphere.
    /// - Central Druid Sanctuary holding the imprisoned Forest Keeper ("Người Gác Rừng") inside a Void Mist Cocoon,
    ///   bound by 3 pulsing Void Anchor Roots across 3 distinct exploration wings:
    ///     1) West Spore Marsh (glowing bioluminescent Sap Pools + Roll-Over Briars + Anchor_West)
    ///     2) East Overgrown Druid Ruins (sculpted mossy arches + stone mosaics + Roll-Over Briars + Anchor_East)
    ///     3) NW Twisted Root Hollow (gnarled arch roots + Roll-Over Briar choke + Anchor_North)
    /// - SE Whispering Camp side-pocket containing Mira's torn blue ribbon &amp; diary page (story bridge to Mirror Lake).
    /// - Complete 4-sided raised hills with baked Unity 6 CompositeCollider2D geometry + 1-tile interior hill tree margins.
    /// - Airtight 3-collider ForestSealGate_ToMap2C (permanent Left/Right stone piers + center seal unlocked upon Keeper rescue).
    /// - Dedicated Chapter 2 Foliage Wind-Sway shader + Fake 2.5D overhanging parallax canopy boughs &amp; silky diagonal god-rays.
    /// - Campfire Checkpoint cp_map2b_deepwoods (4-slot Save/Load/Teleport) + Map 2A &lt;-&gt; Map 2B -&gt; Map 2C Portals.
    /// </summary>
    public static class BuildMap2BEditor
    {
        public const string ScenePath = "Assets/Scenes/Map2B_DeepWhisperingWoods.unity";
        private const string SrcTiles1C = "Assets/Tilemaps/MocKheTempleGate64";
        private const string SrcTiles1B = "Assets/Tilemaps/MocKheSwordGlade64";
        private const string SrcTiles1A = "Assets/Tilemaps/MocKheVillage64";

        // Sprawling 76 x 58 Deep Whispering Woods (1 tile = 1 world unit at 64 PPU)
        private const int MinX = -38;
        private const int MaxX = 37;
        private const int MinY = -29;
        private const int MaxY = 28;

        // Key Story & Exploration Landmarks
        private static readonly Vector3 PortalToMap2APos  = new Vector3(-1.5f, -24.2f, 0f);
        private static readonly Vector3 SpawnFromMap2APos = new Vector3(-1.0f, -21.0f, 0f);
        private static readonly Vector3 CampfirePos       = new Vector3(-6.2f, -20.0f, 0f);
        private static readonly Vector3 IntroTriggerPos   = new Vector3( 0.4f, -14.8f, 0f);

        private static readonly Vector3 SanctuaryPos      = new Vector3( 0.5f,   6.2f, 0f);
        private static readonly Vector3 AnchorWestPos     = new Vector3(-25.5f, -2.0f, 0f);
        private static readonly Vector3 AnchorEastPos     = new Vector3( 25.5f,  2.0f, 0f);
        private static readonly Vector3 AnchorNorthPos    = new Vector3(-17.5f, 14.2f, 0f);
        private static readonly Vector3 MiraCluePos       = new Vector3( 20.5f, -15.2f, 0f);

        private static readonly Vector3 SealGatePos       = new Vector3( 0.95f, 16.85f, 0f);
        private static readonly Vector3 SpawnFromMap2CPos = new Vector3( 0.95f, 20.8f, 0f);
        private static readonly Vector3 PortalToMap2CPos  = new Vector3( 0.95f, 23.6f, 0f);

        // Full-width Boulder-Flanked Roll-Over Poison Briar Barricades across all 4 side trails!
        private struct ThornBarricadeSpec
        {
            public string Name;
            public Vector3 Center;
            public bool HorizontalStrip;
            public int PatchCount;

            public ThornBarricadeSpec(string name, Vector3 center, bool horiz, int count)
            {
                Name = name;
                Center = center;
                HorizontalStrip = horiz;
                PatchCount = count;
            }
        }

        private static readonly ThornBarricadeSpec[] ThornBarricades =
        {
            new ThornBarricadeSpec("WestMarsh_1",  new Vector3(-11.8f,  -3.6f, 0f), horiz: false, count: 2),
            new ThornBarricadeSpec("WestMarsh_2",  new Vector3(-19.8f,  -3.4f, 0f), horiz: false, count: 2),
            new ThornBarricadeSpec("EastRuins_1",  new Vector3( 11.8f,   1.4f, 0f), horiz: false, count: 2),
            new ThornBarricadeSpec("EastRuins_2",  new Vector3( 19.8f,   2.0f, 0f), horiz: false, count: 2),
            new ThornBarricadeSpec("NWHollow_1",   new Vector3(-10.8f,  11.6f, 0f), horiz: false, count: 2),
            new ThornBarricadeSpec("SECamp_1",     new Vector3( 11.6f, -13.4f, 0f), horiz: false, count: 2)
        };

        // Luminous Bioluminescent Deep-Forest Sap Pools (distinct environmental signature of Map 2B!)
        private static readonly Vector3[] SapPoolSpots =
        {
            new Vector3(-16.2f,  -8.2f, 0f), // West Marsh South Pool
            new Vector3(-25.8f,   3.6f, 0f), // West Marsh North Pool (behind Anchor West!)
            new Vector3(-16.2f,   1.8f, 0f), // West Marsh Mid Pool
            new Vector3( 16.4f, -19.2f, 0f), // SE Mira Camp Pool
            new Vector3( 16.0f,   8.2f, 0f)  // NE Deep Grove Pool
        };

        private static Dictionary<string, Sprite> _sprites;
        private static Material _ch2FoliageSwayMat;
        private static Material _cleanPropLitMat;
        private static bool[,] _roadMask;
        private static bool[,] _hillTopMask;
        private static bool[,] _walkableClearingMask;

        [MenuItem("ThungLungVanMoc/Chapter 2/2. Build Map 2B (Deep Whispering Woods)", priority = 21)]
        public static void BuildMap2B()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 2B (Deep Whispering Woods)", "Slicing Map 2B pixel art & building prefabs...", 0.12f);
                Chapter2SceneBuilderHelper.EnsureAllChapter2Folders();
                _sprites = Chapter2SceneBuilderHelper.LoadReadOnlySpriteLibrary();
                Chapter2SceneBuilderHelper.EnsureChapter2GameplayPrefabs(_sprites);

                PrepareChapter2BMaterials();
                ComputeDeepWoodsMasks();

                EditorUtility.DisplayProgressBar("Build Map 2B (Deep Whispering Woods)", "Creating 76x58 Deep Woods scaffold & twilight lighting...", 0.24f);
                Chapter2SceneBuilderHelper.SceneScaffold sc = Chapter2SceneBuilderHelper.CreateChapter2SceneScaffold(
                    cameraMinBounds: new Vector2(-35.5f, -27.2f),
                    cameraMaxBounds: new Vector2( 34.5f,  26.8f),
                    backgroundColor: new Color(11f / 255f, 18f / 255f, 26f / 255f, 1f),
                    globalLightColor: new Color(168f / 255f, 208f / 255f, 214f / 255f, 1f),
                    globalLightIntensity: 0.88f,
                    defaultPlayerSpawn: SpawnFromMap2APos);

                EditorUtility.DisplayProgressBar("Build Map 2B (Deep Whispering Woods)", "Painting 76x58 Deep Woods terrain, trails & 4-sided hills...", 0.40f);
                BuildTilemapsAnd4SidedHills(sc.Grp01Grid.transform);

                EditorUtility.DisplayProgressBar("Build Map 2B (Deep Whispering Woods)", "Placing Central Sanctuary, Druid Ruins, Sap Pools & Gate 2C...", 0.54f);
                BuildStructuresAndSanctuary(sc.Grp02Structures.transform);

                EditorUtility.DisplayProgressBar("Build Map 2B (Deep Whispering Woods)", "Planting 220+ varied-size Deep Whispering Forest trees...", 0.68f);
                int treeCount = BuildDenseDeepWoods(sc.Grp03Nature.transform);

                EditorUtility.DisplayProgressBar("Build Map 2B (Deep Whispering Woods)", "Placing 3 Void Anchor Roots, Mira Clue & Roll-Over Briars...", 0.80f);
                BuildAnchorsBriarsAndClue(sc.Grp04Props.transform);

                EditorUtility.DisplayProgressBar("Build Map 2B (Deep Whispering Woods)", "Binding shadows, wind-sway post-pass & Fake 2.5D depth...", 0.90f);
                int swayCount = BuildShadowsSwayAnd25DAtmosphere(sc.Grp05Shadows.transform, sc.Grp06Atmosphere.transform,
                    sc.Grp02Structures.transform, sc.Grp03Nature.transform, sc.Grp04Props.transform);

                EditorUtility.DisplayProgressBar("Build Map 2B (Deep Whispering Woods)", "Wiring Checkpoint, Intro Trigger, Portals & Monsters...", 0.96f);
                BuildInteractablesSpawnsAndEnemies(sc.Grp07Interactables.transform);

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(sc.Scene);
                bool saved = EditorSceneManager.SaveScene(sc.Scene, ScenePath);
                Chapter2SceneBuilderHelper.EnsureSceneInBuildSettings(ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    Debug.Log(
                        $"[BuildMap2BEditor] Built 76x58 Deep Whispering Woods {ScenePath} successfully!\n" +
                        $"- Central Forest Keeper Sanctuary + 3 Void Anchor Roots + Mira Camp Clue + 5 Bioluminescent Sap Pools.\n" +
                        $"- Dense Deep Forest: {treeCount} varied-size trees | Chapter2_WhisperingFoliageSway on {swayCount} foliage props.\n" +
                        $"- Airtight 3-collider ForestSealGate_ToMap2C (unlocks on Keeper rescue) -> Portal_To_Map2C | Checkpoint cp_map2b_deepwoods.");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void PrepareChapter2BMaterials()
        {
            _ch2FoliageSwayMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                "Mat_Ch2_WhisperingFoliageSway", "ThungLungVanMoc/2D/Chapter2_WhisperingFoliageSway");
            _cleanPropLitMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                "Mat_Ch2_PropLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
        }

        #region Organic Masks (76x58 Deep Forest Trails, Clearings & 4 Complete 4-Sided Raised Hills)

        private static void ComputeDeepWoodsMasks()
        {
            int w = MaxX - MinX + 1;
            int h = MaxY - MinY + 1;
            _roadMask = new bool[w, h];
            _hillTopMask = new bool[w, h];
            _walkableClearingMask = new bool[w, h];

            // 1. Four complete 4-sided raised hills with proper N/W/E/S borders & baked Unity 6 CompositeCollider2D!
            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    bool raised = false;

                    // NW Gorge Hill: East edge ends flush at X = -2 -> abuts ForestSealGate_ToMap2C left pier!
                    if (x >= -36 && x <= -2 && y >= 19 && y <= 26)
                        raised = true;

                    // NE Gorge Hill: West edge starts flush at X = 3 -> abuts ForestSealGate_ToMap2C right pier!
                    if (x >= 3 && x <= 35 && y >= 19 && y <= 26)
                        raised = true;

                    // SW Deep Woodland Knoll
                    if (x >= -34 && x <= -18 && y >= -24 && y <= -14)
                        raised = true;

                    // SE Overgrown Ridge (separates Mira's Whispering Camp from East Druid Ruins!)
                    if (x >= 27 && x <= 35 && y >= -14 && y <= -6)
                        raised = true;

                    _hillTopMask[x - MinX, y - MinY] = raised;
                }
            }

            // 2. Winding organic trails radiating cleanly from Central Sanctuary & Crossroads to all 4 wings!
            (Vector2[] pts, float radius)[] trailSplines =
            {
                // Main North-South Trunk: Portal 2A -> Entry -> Crossroads -> Central Sanctuary -> Seal Gate 2C -> Portal 2C
                (new[]
                {
                    new Vector2(-1.5f, -24.2f),
                    new Vector2(-0.8f, -20.2f),
                    new Vector2( 0.4f, -14.8f),
                    new Vector2( 1.4f,  -7.5f),
                    new Vector2( 0.5f,  -1.2f),
                    new Vector2( 0.5f,   6.2f),
                    new Vector2( 0.95f, 13.5f),
                    new Vector2( 0.95f, 18.0f),
                    new Vector2( 0.95f, 23.6f)
                }, 2.15f),

                // Cozy Campfire glade spur off South Entry
                (new[]
                {
                    new Vector2(-1.0f, -20.2f),
                    new Vector2(-6.2f, -20.0f)
                }, 2.05f),

                // Wing 1 (West Spore Marsh -> Anchor_West): tight ~1.65u choke widths at WestMarsh_1 & WestMarsh_2!
                (new[]
                {
                    new Vector2(-0.5f,  -2.2f),
                    new Vector2(-6.8f,  -3.4f),
                    new Vector2(-11.8f, -3.6f),
                    new Vector2(-16.2f, -3.5f),
                    new Vector2(-19.8f, -3.4f),
                    new Vector2(-25.5f, -2.0f)
                }, 1.65f),

                // Wing 2 (East Overgrown Druid Ruins -> Anchor_East)
                (new[]
                {
                    new Vector2( 1.5f,   0.4f),
                    new Vector2( 7.2f,   1.2f),
                    new Vector2(11.8f,   1.4f),
                    new Vector2(16.2f,   1.8f),
                    new Vector2(19.8f,   2.0f),
                    new Vector2(25.5f,   2.0f)
                }, 1.65f),

                // Wing 3 (NW Twisted Root Hollow -> Anchor_North)
                (new[]
                {
                    new Vector2(-1.5f,   7.5f),
                    new Vector2(-6.8f,  10.8f),
                    new Vector2(-10.8f, 11.6f),
                    new Vector2(-14.6f, 13.4f),
                    new Vector2(-17.5f, 14.2f)
                }, 1.65f),

                // Bonus SE Pocket (SE Whispering Camp -> Mira's Diary & Ribbon)
                (new[]
                {
                    new Vector2( 1.4f, -11.5f),
                    new Vector2( 7.0f, -13.0f),
                    new Vector2(11.6f, -13.4f),
                    new Vector2(16.5f, -14.5f),
                    new Vector2(20.5f, -15.2f)
                }, 1.65f)
            };

            (Vector2 c, float rx, float ry)[] roadGlades =
            {
                (new Vector2(-1.5f, -23.0f), 4.2f, 3.2f), // South Portal 2A glade
                (new Vector2(-6.2f, -20.0f), 3.4f, 3.0f), // Campfire glade
                (new Vector2( 0.5f,  -2.2f), 5.2f, 4.0f), // Central Crossroads
                (new Vector2( 0.5f,   6.2f), 6.2f, 5.2f), // Grand Central Forest Keeper Sanctuary!
                (new Vector2(-25.5f, -2.0f), 4.4f, 4.0f), // Anchor West Marsh glade
                (new Vector2( 25.5f,  2.0f), 4.8f, 4.4f), // Anchor East Priest Ruin plaza
                (new Vector2(-17.5f, 14.2f), 4.2f, 3.4f), // Anchor North Root Hollow
                (new Vector2( 20.5f, -15.2f), 4.2f, 3.6f), // SE Mira's Whispering Camp
                (new Vector2( 0.95f, 23.0f), 4.4f, 3.4f)  // North Portal 2C Terrace
            };

            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    if (IsAnyHillOrCliffCell(x, y)) continue;
                    Vector2 p = new Vector2(x, y);
                    bool isRoad = false;
                    bool isClearing = false;

                    for (int s = 0; s < trailSplines.Length; s++)
                    {
                        float d = DistanceToPolyline(p, trailSplines[s].pts);
                        if (d <= trailSplines[s].radius) { isRoad = true; isClearing = true; break; }
                        if (d <= trailSplines[s].radius + 2.6f) isClearing = true;
                    }

                    if (!isRoad)
                    {
                        for (int g = 0; g < roadGlades.Length; g++)
                        {
                            Vector2 d = p - roadGlades[g].c;
                            float nd = (d.x * d.x) / (roadGlades[g].rx * roadGlades[g].rx)
                                     + (d.y * d.y) / (roadGlades[g].ry * roadGlades[g].ry);
                            if (nd <= 1.0f) { isRoad = true; isClearing = true; break; }
                            if (nd <= 1.75f) isClearing = true;
                        }
                    }

                    // Keep the North Seal Gate Gorge narrow (X = -1..2) so ForestSealGate seals wall-to-wall!
                    if (y >= 16 && y <= 20 && (x < -1 || x > 2)) isRoad = false;

                    _roadMask[x - MinX, y - MinY] = isRoad;
                    _walkableClearingMask[x - MinX, y - MinY] = isClearing;
                }
            }
        }

        private static bool IsHillTopCell(int x, int y)
        {
            if (x < MinX || x > MaxX || y < MinY || y > MaxY) return false;
            return _hillTopMask[x - MinX, y - MinY];
        }

        private static int GetHillSouthCliffRow(int x, int y)
        {
            if (IsHillTopCell(x, y)) return -1;
            if (IsHillTopCell(x, y + 1)) return 0; // South lip row
            if (IsHillTopCell(x, y + 2)) return 1; // South base row
            return -1;
        }

        private static bool IsAnyHillOrCliffCell(int x, int y)
        {
            return IsHillTopCell(x, y) || GetHillSouthCliffRow(x, y) >= 0;
        }

        private static bool IsRoadCell(int x, int y)
        {
            if (x < MinX || x > MaxX || y < MinY || y > MaxY) return false;
            return _roadMask[x - MinX, y - MinY];
        }

        private static bool IsWalkableClearing(int x, int y)
        {
            if (x < MinX || x > MaxX || y < MinY || y > MaxY) return false;
            return _walkableClearingMask[x - MinX, y - MinY];
        }

        private static float DistanceToPolyline(Vector2 p, Vector2[] pts)
        {
            float best = float.MaxValue;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[i + 1];
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                float t = lenSq > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) best = d;
            }
            return best;
        }

        #endregion

        #region 01_Grid_And_Tilemaps (76x58 Deep-Forest Floor, Ancient Ruins & Baked 4-Sided Raised Hills)

        private static void BuildTilemapsAnd4SidedHills(Transform parent)
        {
            // Deeper emerald-teal tint distinguishing Deep Whispering Woods from brighter Map 2A Outskirts!
            Color deepGrassTint  = new Color(0.42f, 0.62f, 0.62f, 1f);
            Color deepPebbleTint = new Color(0.46f, 0.64f, 0.64f, 1f);
            Color deepTrailTint  = new Color(0.56f, 0.62f, 0.64f, 1f);
            Color ruinFloorTint  = new Color(0.76f, 0.88f, 0.86f, 1f);

            Tile[] soilTiles =
            {
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2B_Soil_0", $"{SrcTiles1B}/Tile_glade_grass_r0c0.asset", deepGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2B_Soil_1", $"{SrcTiles1B}/Tile_glade_grass_r0c1.asset", deepGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2B_Soil_2", $"{SrcTiles1B}/Tile_glade_grass_r0c2.asset", deepGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2B_Soil_3", $"{SrcTiles1B}/Tile_glade_grass_r1c0.asset", deepGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2B_Soil_4", $"{SrcTiles1B}/Tile_glade_grass_r1c1.asset", deepGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2B_Soil_5", $"{SrcTiles1B}/Tile_glade_grass_r1c2.asset", deepGrassTint)
            };

            Tile pebbleTurf = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2B_Pebble", $"{SrcTiles1B}/Tile_glade_pebble_turf.asset", deepPebbleTint);

            Tile[,] roadGrid = new Tile[3, 4];
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    roadGrid[r, c] = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile(
                        $"Tile_Ch2B_Road_r{r}c{c}", $"{SrcTiles1A}/Tile_dirt_road_r{r}c{c}.asset", deepTrailTint);

            Tile ruinMossy = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2B_RuinMossy", $"{SrcTiles1C}/Tile_floor_mossy.asset", ruinFloorTint);
            Tile ruinCracked = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2B_RuinCracked", $"{SrcTiles1C}/Tile_floor_void_cracked.asset", ruinFloorTint);

            // Reuse complete 4-sided raised forest hill tiles
            Tile hNW = MakeHillTile("Tile_Ch2_Hill_NW", "hill_nw_corner");
            Tile hN  = MakeHillTile("Tile_Ch2_Hill_N",  "hill_north_edge");
            Tile hNE = MakeHillTile("Tile_Ch2_Hill_NE", "hill_ne_corner");
            Tile hW  = MakeHillTile("Tile_Ch2_Hill_W",  "hill_west_edge");
            Tile hE  = MakeHillTile("Tile_Ch2_Hill_E",  "hill_east_edge");
            Tile[] hTop =
            {
                MakeHillTile("Tile_Ch2_Hill_TopA", "hill_top_a"),
                MakeHillTile("Tile_Ch2_Hill_TopB", "hill_top_b"),
                MakeHillTile("Tile_Ch2_Hill_TopC", "hill_top_c"),
                MakeHillTile("Tile_Ch2_Hill_TopM", "hill_top_moss")
            };
            Tile hSWLip  = MakeHillTile("Tile_Ch2_Hill_SWLip",  "hill_sw_lip");
            Tile hSLip   = MakeHillTile("Tile_Ch2_Hill_SLip",   "hill_south_lip");
            Tile hSELip  = MakeHillTile("Tile_Ch2_Hill_SELip",  "hill_se_lip");
            Tile hSWBase = MakeHillTile("Tile_Ch2_Hill_SWBase", "hill_sw_base");
            Tile hSBase  = MakeHillTile("Tile_Ch2_Hill_SBase",  "hill_south_base");
            Tile hSEBase = MakeHillTile("Tile_Ch2_Hill_SEBase", "hill_se_base");

            GameObject gridObj = new GameObject("Grid");
            gridObj.transform.SetParent(parent, false);
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            Tilemap groundTm = CreateTilemapLayer(gridObj.transform, "Tilemap_Ground", "Ground", 0, _cleanPropLitMat);
            Tilemap detailTm = CreateTilemapLayer(gridObj.transform, "Tilemap_GroundDetail", "GroundDetail", 1, _cleanPropLitMat);
            Tilemap roadTm   = CreateTilemapLayer(gridObj.transform, "Tilemap_Road", "GroundDetail", 2, _cleanPropLitMat);
            Tilemap hillTm   = CreateTilemapLayer(gridObj.transform, "Tilemap_CliffWalls", "Props_Low", 2, _cleanPropLitMat);

            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    int h = HashInt(x, y);
                    groundTm.SetTile(new Vector3Int(x, y, 0), soilTiles[Mathf.Abs(h) % soilTiles.Length]);
                    if ((Mathf.Abs(HashInt(x * 3, y * 7)) % 11) == 0 && !IsRoadCell(x, y) && !IsAnyHillOrCliffCell(x, y))
                        detailTm.SetTile(new Vector3Int(x, y, 0), pebbleTurf);
                }
            }

            for (int y = MinY; y <= MaxY; y++)
                for (int x = MinX; x <= MaxX; x++)
                    if (IsRoadCell(x, y))
                        roadTm.SetTile(new Vector3Int(x, y, 0), ResolveOrganicRoadTile(roadGrid, x, y));

            // Ancient mossy stone mosaics at Central Druid Sanctuary, East Priest Ruins & North Terrace
            PaintStoneMosaicCircle(detailTm, new Vector2(0.5f, 6.2f), 4.6f, ruinMossy, ruinCracked);
            PaintStoneMosaicCircle(detailTm, new Vector2(25.5f, 2.0f), 4.2f, ruinMossy, ruinCracked);
            PaintStoneMosaicCircle(detailTm, new Vector2(0.95f, 23.2f), 3.6f, ruinMossy, ruinCracked);

            // Paint complete 4-sided raised hills
            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    if (IsHillTopCell(x, y))
                    {
                        bool n = IsHillTopCell(x, y + 1);
                        bool w = IsHillTopCell(x - 1, y);
                        bool e = IsHillTopCell(x + 1, y);

                        Tile chosen = (!n && !w) ? hNW : ((!n && !e) ? hNE : (!n ? hN : (!w ? hW : (!e ? hE : hTop[Mathf.Abs(HashInt(x, y)) % hTop.Length]))));
                        hillTm.SetTile(new Vector3Int(x, y, 0), chosen);
                        continue;
                    }

                    int sRow = GetHillSouthCliffRow(x, y);
                    if (sRow == 0)
                    {
                        bool hasL = GetHillSouthCliffRow(x - 1, y) == 0 || IsHillTopCell(x - 1, y);
                        bool hasR = GetHillSouthCliffRow(x + 1, y) == 0 || IsHillTopCell(x + 1, y);
                        hillTm.SetTile(new Vector3Int(x, y, 0), !hasL ? hSWLip : (!hasR ? hSELip : hSLip));
                    }
                    else if (sRow == 1)
                    {
                        bool hasL = GetHillSouthCliffRow(x - 1, y) == 1 || IsHillTopCell(x - 1, y);
                        bool hasR = GetHillSouthCliffRow(x + 1, y) == 1 || IsHillTopCell(x + 1, y);
                        hillTm.SetTile(new Vector3Int(x, y, 0), !hasL ? hSWBase : (!hasR ? hSEBase : hSBase));
                    }
                }
            }

            // Unity 6 safe solid CompositeCollider2D bake AFTER all hill tiles are painted!
            hillTm.CompressBounds();
            hillTm.RefreshAllTiles();
            Rigidbody2D hillRb = hillTm.gameObject.AddComponent<Rigidbody2D>();
            hillRb.bodyType = RigidbodyType2D.Static;
            hillRb.simulated = true;
            CompositeCollider2D hillComp = hillTm.gameObject.AddComponent<CompositeCollider2D>();
            hillComp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            hillComp.generationType = CompositeCollider2D.GenerationType.Synchronous;
            TilemapCollider2D hillTmc = hillTm.gameObject.AddComponent<TilemapCollider2D>();
            hillTmc.compositeOperation = Collider2D.CompositeOperation.None;
            hillTmc.ProcessTilemapChanges();
            hillTmc.compositeOperation = Collider2D.CompositeOperation.Merge;
            hillTmc.ProcessTilemapChanges();
            hillComp.GenerateGeometry();

            Transform bounds = Chapter2SceneBuilderHelper.CreateGroup(parent, "Forest_Boundary_Colliders");
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "ForestBound_West",  new Vector3(-34.6f,  0.0f, 0f), new Vector2(1.6f, 60f));
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "ForestBound_East",  new Vector3( 33.8f,  0.0f, 0f), new Vector2(1.6f, 60f));
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "ForestBound_North", new Vector3(  0.0f, 27.2f, 0f), new Vector2(76f, 1.6f));
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "ForestBound_South", new Vector3(  0.0f,-27.4f, 0f), new Vector2(76f, 1.6f));
        }

        private static void PaintStoneMosaicCircle(Tilemap tm, Vector2 center, float radius, Tile mossy, Tile cracked)
        {
            int minX = Mathf.FloorToInt(center.x - radius);
            int maxX = Mathf.CeilToInt(center.x + radius);
            int minY = Mathf.FloorToInt(center.y - radius);
            int maxY = Mathf.CeilToInt(center.y + radius);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    if (Vector2.Distance(new Vector2(x, y), center) <= radius && !IsAnyHillOrCliffCell(x, y))
                        tm.SetTile(new Vector3Int(x, y, 0), ((x + y) & 1) == 0 ? mossy : cracked);
        }

        private static Tile MakeHillTile(string assetName, string spriteKey)
        {
            _sprites.TryGetValue(spriteKey, out Sprite sp);
            return Chapter2SceneBuilderHelper.GetOrCreateChapter2TileFromSprite(assetName, sp, Color.white, Tile.ColliderType.Grid);
        }

        private static Tile ResolveOrganicRoadTile(Tile[,] grid, int x, int y)
        {
            bool n = IsRoadCell(x, y + 1);
            bool s = IsRoadCell(x, y - 1);
            bool w = IsRoadCell(x - 1, y);
            bool e = IsRoadCell(x + 1, y);
            if (!w && !e) return grid[0, 3];
            if (!n && !s) return grid[1, 3];
            if (!n && !w) return grid[0, 0];
            if (!n && !e) return grid[0, 2];
            if (!s && !w) return grid[2, 0];
            if (!s && !e) return grid[2, 2];
            if (!n) return grid[0, 1];
            if (!s) return grid[2, 1];
            if (!w) return grid[1, 0];
            if (!e) return grid[1, 2];
            return grid[1, 1];
        }

        private static Tilemap CreateTilemapLayer(Transform parent, string name, string sortingLayer, int sortingOrder, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.sortingLayerName = sortingLayer;
            tr.sortingOrder = sortingOrder;
            if (mat != null) tr.sharedMaterial = mat;
            return tm;
        }

        #endregion

        #region 02_Buildings_And_Structures (Sanctuary Dais, Gate 2C, Sap Pools, Druid Ruins & Spirit Braziers)

        private static void BuildStructuresAndSanctuary(Transform parent)
        {
            // 1. CENTRAL DRUID SANCTUARY: Forest Keeper imprisoned inside the Void Mist Cocoon!
            GameObject sanctuaryPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.ForestKeeperSanctuaryPrefabPath);
            if (sanctuaryPrefab != null)
            {
                GameObject sInst = PrefabUtility.InstantiatePrefab(sanctuaryPrefab, parent) as GameObject;
                if (sInst != null)
                {
                    sInst.name = "ForestKeeper_Sanctuary_Cocoon";
                    sInst.transform.position = SanctuaryPos;
                }
            }

            // 4 Jade Spirit-Fire Braziers framing the Central Sanctuary Altar
            Transform braziers = Chapter2SceneBuilderHelper.CreateGroup(parent, "Sanctuary_Spirit_Braziers");
            Vector3[] brazierPos =
            {
                SanctuaryPos + new Vector3(-4.2f,  2.6f, 0f),
                SanctuaryPos + new Vector3( 4.2f,  2.6f, 0f),
                SanctuaryPos + new Vector3(-4.4f, -2.5f, 0f),
                SanctuaryPos + new Vector3( 4.4f, -2.5f, 0f)
            };
            for (int i = 0; i < brazierPos.Length; i++)
            {
                Chapter2SceneBuilderHelper.PlaceJadeBrazier(
                    braziers, $"JadeRootBrazier_{i + 1:00}", brazierPos[i], 0.92f, _sprites, _cleanPropLitMat, 0.72f, 4.4f);
            }

            // 2. AIRTIGHT 3-COLLIDER ForestSealGate_ToMap2C (unlocks automatically once Forest Keeper is rescued!)
            GameObject gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.ForestSealGatePrefabPath);
            if (gatePrefab != null)
            {
                GameObject gateInst = PrefabUtility.InstantiatePrefab(gatePrefab, parent) as GameObject;
                if (gateInst != null)
                {
                    gateInst.name = "ForestSealGate_ToMap2C";
                    gateInst.transform.position = SealGatePos;
                    ForestSealGate gate = gateInst.GetComponent<ForestSealGate>();
                    if (gate != null)
                    {
                        gate.ConfigureStoryFlagUnlock(
                            Chapter2Constants.SealGate2BTo2C,
                            Chapter2Constants.StoryFlagRangerRescued2B,
                            "[Phong Ấn Rễ Cổ] Hãy giải cứu Người Gác Rừng ở Thánh Đàn trước",
                            "Cổng này được Người Gác Rừng phong ấn để ngăn Sương Rỗng tràn vào Lõi Cổ Thụ. Hãy giải cứu ông ấy trước!",
                            autoOpen: true);
                    }
                }
            }

            // Seam boulders & creeping roots fusing ForestSealGate_ToMap2C cleanly into NW & NE Gorge Hills
            Transform gateAnchors = Chapter2SceneBuilderHelper.CreateGroup(parent, "SealGate2C_Hill_Anchors");
            PlaceStandingProp(gateAnchors, "Gate2C_Boulder_W", "boulder_1c_slate_lg_64", new Vector3(-2.45f, 16.32f, 0f), 1.18f, new Color(0.74f, 0.86f, 0.86f, 1f), true, new Vector2(0.8f, 0.5f), new Vector2(0f, 0.25f), false);
            PlaceStandingProp(gateAnchors, "Gate2C_Boulder_E", "boulder_1c_slate_lg_64", new Vector3( 3.45f, 16.32f, 0f), 1.18f, new Color(0.74f, 0.86f, 0.86f, 1f), true, new Vector2(0.8f, 0.5f), new Vector2(0f, 0.25f), false);
            PlaceGroundDetailSprite(gateAnchors, "Gate2C_Roots_W", "ch2_corrupted_roots_floor", new Vector3(-2.0f, 16.0f, 0f), 1.0f, "GroundDetail", 3);
            PlaceGroundDetailSprite(gateAnchors, "Gate2C_Roots_E", "ch2_corrupted_roots_floor", new Vector3( 3.0f, 16.0f, 0f), 1.0f, "GroundDetail", 3);

            // 3. Walk-through Sculpted Druid Ruin Arches & Giant Gnarled Arch Roots (hollow center wide open for Aren!)
            Transform ruins = Chapter2SceneBuilderHelper.CreateGroup(parent, "DeepWoods_Druid_Ruins_And_Roots");
            (string name, string sp, Vector3 pos, float scale)[] archProps =
            {
                ("DruidRuinArch_EastEntry",  "ch2b_druid_arch_ruin",        new Vector3( 22.8f,   5.6f, 0f), 1.24f),
                ("DruidRuinArch_EastBack",   "ch2b_druid_arch_ruin",        new Vector3( 27.6f,   5.4f, 0f), 1.22f),
                ("GiantArchRoot_WestMarsh",  "ch2b_giant_fallen_arch_root", new Vector3(-22.8f,   2.2f, 0f), 1.16f),
                ("GiantArchRoot_NWHollow",   "ch2b_giant_fallen_arch_root", new Vector3(-14.6f,  14.2f, 0f), 1.14f),
                ("GiantArchRoot_CrossWest",  "ch2b_giant_fallen_arch_root", new Vector3( -7.8f,   2.8f, 0f), 1.12f),
                ("GiantArchRoot_SECamp",     "ch2b_giant_fallen_arch_root", new Vector3( 19.2f, -11.2f, 0f), 1.14f)
            };
            for (int i = 0; i < archProps.Length; i++)
            {
                var a = archProps[i];
                Chapter2SceneBuilderHelper.PlaceWalkthroughArchProp(ruins, a.name, a.sp, a.pos, a.scale, _sprites, _cleanPropLitMat);
            }

            // 4. Five Luminous Bioluminescent Deep-Forest Sap Pools (signature Map 2B feature with smooth oval colliders!)
            Transform pools = Chapter2SceneBuilderHelper.CreateGroup(parent, "Bioluminescent_Sap_Pools");
            for (int i = 0; i < SapPoolSpots.Length; i++)
            {
                GameObject pool = PlaceGroundDetailSprite(pools, $"BiolumSapPool_{i + 1:00}", "ch2b_biolum_sap_pool",
                    SapPoolSpots[i], 1.18f + (i % 2) * 0.12f, "GroundDetail", 3);
                if (pool != null)
                {
                    CapsuleCollider2D col = pool.AddComponent<CapsuleCollider2D>();
                    col.direction = CapsuleDirection2D.Horizontal;
                    col.isTrigger = false;
                    col.size = new Vector2(2.45f, 1.38f);
                    col.offset = new Vector2(0f, 0.02f);

                    GameObject lGo = new GameObject("PoolGlowLight2D");
                    lGo.transform.SetParent(pool.transform, false);
                    Light2D pl = lGo.AddComponent<Light2D>();
                    pl.lightType = Light2D.LightType.Point;
                    pl.color = new Color(0.28f, 0.96f, 0.80f, 1f);
                    pl.intensity = 0.62f;
                    pl.pointLightInnerRadius = 0.7f;
                    pl.pointLightOuterRadius = 3.8f;
                }
            }

            // 5. Whispering Lantern Posts & Ancient Forest Rune Tablets guiding trails
            Transform lanterns = Chapter2SceneBuilderHelper.CreateGroup(parent, "Whispering_Lantern_Posts");
            Vector3[] lanternSpots =
            {
                new Vector3(-3.8f, -21.2f, 0f),
                new Vector3( 3.2f, -15.6f, 0f),
                new Vector3(-4.2f,  -4.6f, 0f),
                new Vector3( 4.6f,  -0.6f, 0f),
                new Vector3(-16.2f, -1.0f, 0f),
                new Vector3( 16.4f,  4.2f, 0f),
                new Vector3(-13.8f, 10.2f, 0f),
                new Vector3( 15.8f,-12.0f, 0f),
                new Vector3( -3.6f, 22.8f, 0f)
            };
            for (int i = 0; i < lanternSpots.Length; i++)
            {
                GameObject lObj = PlaceStandingProp(lanterns, $"WhisperingLantern2B_{i + 1:00}", "ch2_whispering_lantern",
                    lanternSpots[i], 1.12f, Color.white, true, new Vector2(0.40f, 0.26f), new Vector2(0f, 0.14f), false);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    lObj, Chapter2PropFxKind.WhisperingLantern,
                    new Color(0.34f, 0.98f, 0.78f, 1f), 0.72f, 4.6f, new Vector3(0.24f, 1.25f, 0f), additiveParticles: true);
            }

            Transform tablets = Chapter2SceneBuilderHelper.CreateGroup(parent, "DeepWoods_Tablets_And_Obelisks");
            (string name, string sp, Vector3 pos, float scale)[] runeLandmarks =
            {
                ("Tablet_2B_Entry",       "ch2_ancient_tablet", new Vector3( 3.2f, -20.8f, 0f), 1.12f),
                ("Tablet_2B_Sanctuary",   "ch2_ancient_tablet", new Vector3(-5.2f,   5.8f, 0f), 1.15f),
                ("Obelisk_2B_GateW",      "obelisk_1c_rune_a",  new Vector3(-3.4f,  13.8f, 0f), 1.18f),
                ("Obelisk_2B_GateE",      "obelisk_1c_rune_b",  new Vector3( 5.2f,  13.8f, 0f), 1.18f),
                ("Obelisk_2B_EastRuinW",  "obelisk_1c_rune_a",  new Vector3(22.2f,  -0.6f, 0f), 1.15f),
                ("Obelisk_2B_EastRuinE",  "obelisk_1c_rune_b",  new Vector3(28.8f,   0.2f, 0f), 1.15f)
            };
            for (int i = 0; i < runeLandmarks.Length; i++)
            {
                var r = runeLandmarks[i];
                GameObject rObj = PlaceStandingProp(tablets, r.name, r.sp, r.pos, r.scale,
                    r.sp.StartsWith("ch2_", StringComparison.Ordinal) ? Color.white : new Color(0.74f, 0.88f, 0.86f, 1f),
                    true, new Vector2(0.56f, 0.30f), new Vector2(0f, 0.16f), false);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    rObj, Chapter2PropFxKind.RuneTabletOrObelisk,
                    new Color(0.38f, 0.96f, 0.80f, 1f), 0.38f, 3.0f, new Vector3(0f, 0.82f, 0f), additiveParticles: true);
            }
        }

        #endregion

        #region 03_Nature_And_Forest (220+ Towering Random-Size Deep Forest Trees + Strict Hill-Rim Margin!)

        private static int BuildDenseDeepWoods(Transform parent)
        {
            System.Random rng = new System.Random(20260228);
            Transform trees = Chapter2SceneBuilderHelper.CreateGroup(parent, "Deep_Whispering_Trees");
            Transform landmarks = Chapter2SceneBuilderHelper.CreateGroup(parent, "Deep_Stumps_Logs_And_Shrooms");
            Transform groundDetails = Chapter2SceneBuilderHelper.CreateGroup(parent, "Deep_Ground_Details");

            string[] deepTreePool =
            {
                "ch2_tree_ancient_willow",
                "ch2_tree_ancient_willow",
                "ch2_tree_tall_pine",
                "ch2_tree_tall_pine",
                "ch2_tree_twisted_birch",
                "ch2_tree_blighted_gnarled",
                "ch2_tree_medium_oak",
                "tree_1c_void_pine_3x3",
                "tree_1c_dead_gnarled_2x3"
            };

            List<Vector2> placedTrunks = new List<Vector2>(300);
            int treeCount = 0;

            Vector2[] protectedAnchors =
            {
                (Vector2)PortalToMap2APos,
                (Vector2)SpawnFromMap2APos,
                (Vector2)CampfirePos,
                (Vector2)SanctuaryPos,
                (Vector2)AnchorWestPos,
                (Vector2)AnchorEastPos,
                (Vector2)AnchorNorthPos,
                (Vector2)MiraCluePos,
                (Vector2)SealGatePos,
                (Vector2)PortalToMap2CPos,
                // Keep all 6 walk-through hollow arches clear of blocking trees/bushes
                new Vector2( 22.8f,   5.6f),
                new Vector2( 27.6f,   5.4f),
                new Vector2(-22.8f,   2.2f),
                new Vector2(-14.6f,  14.2f),
                new Vector2( -7.8f,   2.8f),
                new Vector2( 19.2f, -11.2f)
            };

            bool IsClearForTree(Vector2 p, float minSpacing)
            {
                int gx = Mathf.RoundToInt(p.x);
                int gy = Mathf.RoundToInt(p.y);
                if (gx <= MinX + 1 || gx >= MaxX - 1 || gy <= MinY + 1 || gy >= MaxY - 1) return false;
                if (GetHillSouthCliffRow(gx, gy) >= 0) return false;

                // Enforce strict 1+ tile interior hill margin so NO tree perches on rock cliff rims!
                if (IsHillTopCell(gx, gy))
                {
                    if (!IsHillTopCell(gx - 1, gy) || !IsHillTopCell(gx + 1, gy)
                        || !IsHillTopCell(gx, gy - 1) || !IsHillTopCell(gx, gy + 1))
                        return false;
                }

                if (IsRoadCell(gx, gy) || IsRoadCell(gx - 1, gy) || IsRoadCell(gx + 1, gy) || IsRoadCell(gx, gy - 1)) return false;

                for (int i = 0; i < protectedAnchors.Length; i++)
                    if (Vector2.Distance(p, protectedAnchors[i]) < (i == 3 ? 6.6f : 3.9f)) return false;

                for (int i = 0; i < SapPoolSpots.Length; i++)
                    if (Vector2.Distance(p, (Vector2)SapPoolSpots[i]) < 3.4f) return false;

                for (int i = 0; i < ThornBarricades.Length; i++)
                    if (Vector2.Distance(p, (Vector2)ThornBarricades[i].Center) < 2.9f) return false;

                for (int i = 0; i < placedTrunks.Count; i++)
                    if (Vector2.Distance(p, placedTrunks[i]) < minSpacing) return false;

                return true;
            }

            // PASS A: Impenetrable Multi-Tree Canopy Wall Perimeter
            for (int y = -26; y <= 26; y += 3)
            {
                foreach (float bx in new[] { -35.6f, -33.6f, 33.0f, 35.0f })
                {
                    Vector2 p = new Vector2(bx + (float)(rng.NextDouble() - 0.5) * 1.4f, y + (float)(rng.NextDouble() - 0.5) * 1.2f);
                    if (!IsClearForTree(p, 2.1f)) continue;
                    float sc = 0.96f + (float)rng.NextDouble() * 0.38f;
                    string sp = (rng.Next(3) == 0) ? "ch2_tree_tall_pine" : "ch2_tree_canopy_wall";
                    PlaceStandingProp(trees, $"PerimeterWall2B_{treeCount++:000}", sp, p, sc, Color.white, false, Vector2.zero, Vector2.zero, sway: true);
                    placedTrunks.Add(p);
                }
            }
            for (int x = -32; x <= 32; x += 3)
            {
                foreach (float by in new[] { -27.2f, -25.4f, 26.4f })
                {
                    Vector2 p = new Vector2(x + (float)(rng.NextDouble() - 0.5) * 1.4f, by + (float)(rng.NextDouble() - 0.5) * 1.0f);
                    if (!IsClearForTree(p, 2.1f)) continue;
                    float sc = 0.94f + (float)rng.NextDouble() * 0.38f;
                    string sp = (rng.Next(2) == 0) ? "ch2_tree_canopy_wall" : "ch2_tree_ancient_willow";
                    PlaceStandingProp(trees, $"PerimeterEdge2B_{treeCount++:000}", sp, p, sc, Color.white, false, Vector2.zero, Vector2.zero, sway: true);
                    placedTrunks.Add(p);
                }
            }

            // PASS B: Lush Interior Deep-Woods Canopy (wide random scale 0.78..1.38x!)
            for (int gy = -25; gy <= 25; gy += 3)
            {
                for (int gx = -32; gx <= 31; gx += 3)
                {
                    Vector2 p = new Vector2(
                        gx + 0.5f + (float)(rng.NextDouble() - 0.5) * 2.1f,
                        gy + 0.5f + (float)(rng.NextDouble() - 0.5) * 2.1f);

                    bool inMargin = IsWalkableClearing(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
                    if (inMargin && rng.NextDouble() > 0.38) continue;
                    if (!inMargin && rng.NextDouble() > 0.90) continue;

                    float spacing = inMargin ? 2.75f : 2.15f;
                    if (!IsClearForTree(p, spacing)) continue;

                    string sp = deepTreePool[rng.Next(deepTreePool.Length)];
                    float sc = sp == "ch2_tree_ancient_willow"
                        ? 0.92f + (float)rng.NextDouble() * 0.38f
                        : (sp == "ch2_tree_tall_pine" ? 0.84f + (float)rng.NextDouble() * 0.44f : 0.78f + (float)rng.NextDouble() * 0.44f);

                    float tone = 0.84f + (float)rng.NextDouble() * 0.14f;
                    Color tint = sp.StartsWith("ch2_", StringComparison.Ordinal)
                        ? new Color(tone * 0.95f, Mathf.Min(1f, tone + 0.04f), Mathf.Min(1f, tone + 0.06f), 1f)
                        : new Color(0.80f * tone, 0.92f * tone, 0.94f * tone, 1f);

                    bool onHill = IsHillTopCell(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
                    float colW = (sp == "ch2_tree_ancient_willow" ? 0.92f : 0.64f) * sc;
                    float colH = 0.38f * sc;

                    PlaceStandingProp(trees, $"DeepTree_{treeCount++:000}_{sp}", sp, p, sc, tint,
                        !onHill, new Vector2(colW, colH), new Vector2(0f, 0.20f), sway: true);
                    placedTrunks.Add(p);
                }
            }

            // PASS C: Saplings, Woodland Bushes & Dark Ferns
            int underIdx = 0;
            for (int gy = -24; gy <= 24; gy += 3)
            {
                for (int gx = -32; gx <= 31; gx += 3)
                {
                    if (rng.NextDouble() > 0.42) continue;
                    Vector2 p = new Vector2(gx + (float)(rng.NextDouble() - 0.5) * 2.2f, gy + (float)(rng.NextDouble() - 0.5) * 2.2f);
                    int ix = Mathf.RoundToInt(p.x);
                    int iy = Mathf.RoundToInt(p.y);
                    if (IsAnyHillOrCliffCell(ix, iy) || IsRoadCell(ix, iy)) continue;

                    bool blocked = false;
                    for (int i = 0; i < protectedAnchors.Length; i++)
                        if (Vector2.Distance(p, protectedAnchors[i]) < 3.4f) { blocked = true; break; }
                    if (blocked) continue;
                    for (int i = 0; i < SapPoolSpots.Length; i++)
                        if (Vector2.Distance(p, (Vector2)SapPoolSpots[i]) < 3.0f) { blocked = true; break; }
                    if (blocked) continue;
                    for (int b = 0; b < ThornBarricades.Length; b++)
                        if (Vector2.Distance(p, (Vector2)ThornBarricades[b].Center) < 2.6f) { blocked = true; break; }
                    if (blocked) continue;

                    int roll = rng.Next(4);
                    string sp = roll == 0 ? "ch2_tree_sapling" : (roll == 1 ? "ch2_woodland_bush_a" : (roll == 2 ? "ch2_woodland_bush_b" : "ch2_fern_dark"));
                    float sc = roll == 0 ? (0.76f + (float)rng.NextDouble() * 0.36f) : (0.85f + (float)rng.NextDouble() * 0.34f);

                    PlaceStandingProp(trees, $"DeepFloor_{underIdx++:000}_{sp}", sp, p, sc, Color.white, false, Vector2.zero, Vector2.zero, sway: true);
                }
            }

            // PASS D: Curated Hollow Stumps, Fallen Logs & Glowing Bioluminescent Spore Mushrooms
            Vector3[] hollowStumps =
            {
                new Vector3( 4.6f,  -4.2f, 0f),
                new Vector3(-20.4f, -7.2f, 0f),
                new Vector3( 19.6f, -18.2f, 0f),
                new Vector3(-18.6f, 12.4f, 0f)
            };
            for (int i = 0; i < hollowStumps.Length; i++)
            {
                GameObject st = PlaceStandingProp(landmarks, $"DeepHollowStump_{i + 1:00}", "ch2_hollow_stump",
                    hollowStumps[i], 1.15f, Color.white, true, new Vector2(1.15f, 0.54f), new Vector2(0f, 0.26f), false);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    st, Chapter2PropFxKind.HollowStump,
                    new Color(0.34f, 0.90f, 0.78f, 1f), 0.38f, 2.8f, new Vector3(0f, 0.78f, 0f), additiveParticles: false);
            }

            (Vector3 pos, float sc)[] fallenLogs =
            {
                (new Vector3( -5.2f,  -9.6f, 0f), 1.10f),
                (new Vector3(  6.2f,  10.8f, 0f), 1.06f),
                (new Vector3(-22.2f,  -6.4f, 0f), 1.10f),
                (new Vector3( 16.4f,  -3.2f, 0f), 1.08f)
            };
            for (int i = 0; i < fallenLogs.Length; i++)
                PlaceStandingProp(landmarks, $"DeepFallenLog_{i + 1:00}", "ch2_fallen_log",
                    fallenLogs[i].pos, fallenLogs[i].sc, Color.white, true, new Vector2(1.56f * fallenLogs[i].sc, 0.42f), new Vector2(0f, 0.22f), false);

            (Vector3 pos, bool variantB)[] shroomSpots =
            {
                (new Vector3( -8.4f, -20.8f, 0f), false),
                (new Vector3(  3.4f, -11.4f, 0f), true),
                (new Vector3( -4.2f,   3.0f, 0f), true),
                (new Vector3(  5.4f,   7.4f, 0f), false),
                (new Vector3(-16.0f,  -5.6f, 0f), true),
                (new Vector3(-23.2f,  -4.6f, 0f), false),
                (new Vector3(-27.6f,   0.4f, 0f), true),
                (new Vector3( 23.0f,  -0.4f, 0f), true),
                (new Vector3( 28.0f,   3.6f, 0f), false),
                (new Vector3(-15.0f,  12.4f, 0f), true),
                (new Vector3(-20.0f,  15.6f, 0f), false),
                (new Vector3( 18.2f, -16.8f, 0f), true),
                (new Vector3( 22.8f, -14.0f, 0f), false),
                (new Vector3( -1.2f,  21.8f, 0f), true),
                (new Vector3(  2.8f,  22.0f, 0f), false)
            };
            for (int i = 0; i < shroomSpots.Length; i++)
            {
                var sh = shroomSpots[i];
                GameObject shObj = PlaceStandingProp(landmarks, $"DeepSporeShrooms_{i + 1:00}",
                    sh.variantB ? "ch2_spore_shrooms_b" : "ch2_spore_shrooms_a",
                    sh.pos, 1.02f + (i % 3) * 0.10f, Color.white, false, Vector2.zero, Vector2.zero, false);
                Color glow = sh.variantB ? new Color(0.32f, 0.98f, 0.80f, 1f) : new Color(0.78f, 0.42f, 1.0f, 1f);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    shObj, Chapter2PropFxKind.SporeMushroom, glow, 0.32f, 2.3f, new Vector3(0f, 0.34f, 0f), additiveParticles: true);
            }

            Vector3[] steppingStones =
            {
                new Vector3( -0.2f, -17.6f, 0f), new Vector3( 1.2f, -8.8f, 0f),
                new Vector3(  0.5f,   0.8f, 0f), new Vector3( 0.95f, 12.6f, 0f),
                new Vector3( -8.2f,  -3.4f, 0f), new Vector3( 8.2f,  1.2f, 0f),
                new Vector3( -7.8f,  10.8f, 0f), new Vector3( 8.0f, -13.0f, 0f)
            };
            for (int i = 0; i < steppingStones.Length; i++)
                PlaceGroundDetailSprite(groundDetails, $"DeepSteppingStones_{i + 1:00}", "ch2_stepping_stones", steppingStones[i], 0.96f, "GroundDetail", 3);

            Vector3[] groundRoots =
            {
                new Vector3( -2.8f,  6.2f, 0f), new Vector3( 3.8f,  6.2f, 0f),
                new Vector3(-24.2f, -2.6f, 0f), new Vector3(24.2f,  1.4f, 0f),
                new Vector3(-16.2f, 13.6f, 0f)
            };
            for (int i = 0; i < groundRoots.Length; i++)
                PlaceGroundDetailSprite(groundDetails, $"DeepCreepingRoots_{i + 1:00}", "ch2_corrupted_roots_floor", groundRoots[i], 1.0f, "GroundDetail", 3);

            return treeCount;
        }

        #endregion

        #region 04_CombatYard_Props (3 Void Anchor Roots, Mira's Diary Camp & 6 Sealed Roll-Over Briar Barricades)

        private static void BuildAnchorsBriarsAndClue(Transform parent)
        {
            // 1. Six Full-Width Boulder-Flanked Roll-Over Poison Briar Barricades!
            GameObject thornPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.PoisonThornPrefabPath);
            Transform hazardsGrp = Chapter2SceneBuilderHelper.CreateGroup(parent, "Poison_Thorn_Barricades");
            _sprites.TryGetValue("ch2_poison_thorn_b", out Sprite variantBSp);

            if (thornPrefab != null)
            {
                for (int b = 0; b < ThornBarricades.Length; b++)
                {
                    var spec = ThornBarricades[b];
                    Transform stripGrp = Chapter2SceneBuilderHelper.CreateGroup(hazardsGrp, $"BriarBarricade_{spec.Name}");
                    float spacing = 1.24f;
                    float startOff = -0.5f * (spec.PatchCount - 1) * spacing;

                    for (int p = 0; p < spec.PatchCount; p++)
                    {
                        float off = startOff + p * spacing;
                        Vector3 pos = spec.HorizontalStrip
                            ? spec.Center + new Vector3(off, 0f, 0f)
                            : spec.Center + new Vector3(0f, off, 0f);

                        GameObject inst = PrefabUtility.InstantiatePrefab(thornPrefab, stripGrp) as GameObject;
                        if (inst == null) continue;
                        inst.name = $"{spec.Name}_Thorn_{p + 1}";
                        inst.transform.position = pos;

                        BoxCollider2D box = inst.GetComponent<BoxCollider2D>();
                        if (box != null)
                        {
                            box.size = spec.HorizontalStrip ? new Vector2(1.48f, 0.54f) : new Vector2(0.54f, 1.48f);
                        }

                        if (((b + p) % 2 == 1) && variantBSp != null)
                        {
                            Transform vis = inst.transform.Find("ThornVisual");
                            SpriteRenderer sr = vis != null ? vis.GetComponent<SpriteRenderer>() : null;
                            if (sr != null) sr.sprite = variantBSp;
                        }
                    }

                    float edgeSpan = (spec.PatchCount * 0.5f * spacing) + 0.52f;
                    Vector3 flankA = spec.HorizontalStrip ? spec.Center + new Vector3(-edgeSpan, 0.08f, 0f) : spec.Center + new Vector3(0f, -edgeSpan, 0f);
                    Vector3 flankB = spec.HorizontalStrip ? spec.Center + new Vector3( edgeSpan, 0.08f, 0f) : spec.Center + new Vector3(0f,  edgeSpan, 0f);
                    PlaceStandingProp(stripGrp, $"{spec.Name}_ChokeRock_A", "boulder_1c_slate_lg_64", flankA, 1.18f, new Color(0.74f, 0.88f, 0.84f, 1f), true, new Vector2(1.08f, 0.72f), new Vector2(0f, 0.30f), false);
                    PlaceStandingProp(stripGrp, $"{spec.Name}_ChokeRock_B", "boulder_1c_slate_lg_64", flankB, 1.18f, new Color(0.74f, 0.88f, 0.84f, 1f), true, new Vector2(1.08f, 0.72f), new Vector2(0f, 0.30f), false);
                }
            }

            // 2. Three Void Anchor Roots feeding the Central Cocoon!
            GameObject anchorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.VoidAnchorRootPrefabPath);
            Transform anchorsGrp = Chapter2SceneBuilderHelper.CreateGroup(parent, "Void_Anchor_Roots");
            if (anchorPrefab != null)
            {
                Vector3 cocoonAim = SanctuaryPos + new Vector3(0f, 1.1f, 0f);
                SpawnAnchorRoot(anchorPrefab, anchorsGrp, "VoidAnchorRoot_West",  Chapter2Constants.Anchor2BWest,  "Rễ Neo Đầm Bào Tử (Tây)",  AnchorWestPos,  cocoonAim);
                SpawnAnchorRoot(anchorPrefab, anchorsGrp, "VoidAnchorRoot_East",  Chapter2Constants.Anchor2BEast,  "Rễ Neo Phế Tích (Đông)",   AnchorEastPos,  cocoonAim);
                SpawnAnchorRoot(anchorPrefab, anchorsGrp, "VoidAnchorRoot_North", Chapter2Constants.Anchor2BNorth, "Rễ Neo Rễ Xoắn (Tây-Bắc)", AnchorNorthPos, cocoonAim);
            }

            // 3. Mira's Whispering Camp Clue (SE side pocket)
            GameObject clueObj = PlaceStandingProp(parent, "Mira_Camp_Clue_2B", "ch2b_mira_camp_clue",
                MiraCluePos, 1.18f, Color.white, true, new Vector2(1.25f, 0.56f), new Vector2(0f, 0.28f), false);
            if (clueObj != null)
            {
                clueObj.AddComponent<MiraClueInteractable>();
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    clueObj, Chapter2PropFxKind.RuneTabletOrObelisk,
                    new Color(0.42f, 0.82f, 1.0f, 1f), 0.55f, 3.4f, new Vector3(0.35f, 0.45f, 0f), additiveParticles: true);
            }
        }

        private static void SpawnAnchorRoot(GameObject prefab, Transform parent, string objName, string flagId, string label, Vector3 pos, Vector3 cocoonAim)
        {
            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) return;
            inst.name = objName;
            inst.transform.position = pos;
            VoidAnchorRoot anchor = inst.GetComponent<VoidAnchorRoot>();
            if (anchor != null) anchor.Configure(flagId, label, cocoonAim, 2.05f);
        }

        #endregion

        #region 05_Canopy_And_Shadows & 06_Atmosphere_And_VoidFog (Dedicated Wind Sway + Fake 2.5D Depth!)

        private static int BuildShadowsSwayAnd25DAtmosphere(
            Transform shadowsGroup,
            Transform atmosphereGroup,
            params Transform[] propRoots)
        {
            MapShadowController shadowCtrl = Chapter2SceneBuilderHelper.BuildChapter2ShadowController(
                shadowsGroup, "Chapter2_2B", out MapShadowPreset preset2B);
            MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, preset2B);

            if (_sprites.TryGetValue("shadow_cliff_edge_h", out Sprite cliffShadowSp) && shadowCtrl.contactShadowMaterial != null)
            {
                Transform cliffAO = Chapter2SceneBuilderHelper.CreateGroup(shadowsGroup, "Hill_Foot_Contact_Shadows");
                MapShadowBuilderHelper.PlaceContactStrip(cliffAO, "HillAO_NW", cliffShadowSp, shadowCtrl.contactShadowMaterial, -36f, -2f,  17.1f, 0.80f);
                MapShadowBuilderHelper.PlaceContactStrip(cliffAO, "HillAO_NE", cliffShadowSp, shadowCtrl.contactShadowMaterial,   3f, 35f,  17.1f, 0.80f);
                MapShadowBuilderHelper.PlaceContactStrip(cliffAO, "HillAO_SW", cliffShadowSp, shadowCtrl.contactShadowMaterial, -34f,-18f, -25.9f, 0.78f);
                MapShadowBuilderHelper.PlaceContactStrip(cliffAO, "HillAO_SE", cliffShadowSp, shadowCtrl.contactShadowMaterial,  27f, 35f, -15.9f, 0.78f);
            }

            // Strip shadows from ground pools, sanctuary floor, warning rings, portals, briars & seal overlays
            for (int r = 0; r < propRoots.Length; r++)
            {
                SpriteRenderer[] srs = propRoots[r].GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < srs.Length; i++)
                {
                    SpriteRenderer sr = srs[i];
                    if (sr == null) continue;
                    ProjectedSpriteShadow pss = sr.GetComponent<ProjectedSpriteShadow>();
                    if (pss == null) continue;

                    string goName = sr.gameObject.name;
                    string spName = sr.sprite != null ? sr.sprite.name.ToLowerInvariant() : string.Empty;
                    bool strip = goName.Contains("WarningRing")
                        || goName.Contains("BrazierFlameVisual")
                        || goName.Contains("Halo")
                        || goName.Contains("Overlay")
                        || goName.Contains("Curtain")
                        || goName.Contains("RootBarrier")
                        || goName.Contains("WaystoneDais")
                        || goName.Contains("Sigil")
                        || goName.Contains("SanctuaryDaisFloor")
                        || goName.Contains("BiolumSapPool")
                        || spName.Contains("sanctuary_dais")
                        || spName.Contains("biolum_sap_pool")
                        || spName.Contains("roots_floor")
                        || spName.Contains("stepping_stones")
                        || spName.Contains("poison_thorn")
                        || spName.StartsWith("vfx_", StringComparison.Ordinal);

                    if (strip)
                    {
                        Transform sc = sr.transform.Find("_CastShadow");
                        if (sc != null) UnityEngine.Object.DestroyImmediate(sc.gameObject);
                        UnityEngine.Object.DestroyImmediate(pss);
                    }
                }
            }

            // Restore dedicated Chapter 2 Wind-Sway shader post-shadow pass!
            int swayCount = 0;
            for (int r = 0; r < propRoots.Length; r++)
                swayCount += Chapter2SceneBuilderHelper.ApplyChapter2FoliageSwayPostPass(propRoots[r], _ch2FoliageSwayMat);

            // Deeper twilight-violet canopy shadows + Void Mist overlay tailored to Map 2B!
            if (_sprites.TryGetValue("fx_white_4x4", out Sprite whiteSp))
            {
                Material atmoMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                    "Mat_Ch2_WhisperingAtmosphere_Map2B", "ThungLungVanMoc/2D/Chapter2_WhisperingAtmosphere");
                if (atmoMat != null)
                {
                    atmoMat.SetColor("_CanopyShadowTint", new Color(0.40f, 0.54f, 0.64f, 1f));
                    atmoMat.SetColor("_MistTint", new Color(0.62f, 0.42f, 0.84f, 1f));
                    atmoMat.SetFloat("_CanopyOpacity", 0.30f);
                    atmoMat.SetFloat("_MistOpacity", 0.24f);
                    atmoMat.SetFloat("_NoiseScale", 0.068f);
                    atmoMat.SetVector("_DriftSpeed", new Vector4(0.20f, 0.06f, 0f, 0f));
                    atmoMat.SetFloat("_EdgeShade", 0.28f);
                    atmoMat.SetVector("_MapHalfSize", new Vector4(37.0f, 28.0f, 0f, 0f));
                    atmoMat.SetVector("_ClearAnchorA", new Vector4(CampfirePos.x, CampfirePos.y, 0f, 0f));
                    atmoMat.SetVector("_ClearAnchorB", new Vector4(SanctuaryPos.x, SanctuaryPos.y, 0f, 0f));
                    EditorUtility.SetDirty(atmoMat);

                    GameObject mistObj = new GameObject("Map2B_CanopyAndMist_Overlay");
                    mistObj.transform.SetParent(atmosphereGroup, false);
                    mistObj.transform.position = Vector3.zero;
                    mistObj.transform.localScale = new Vector3(80f, 62f, 1f);
                    SpriteRenderer msr = mistObj.AddComponent<SpriteRenderer>();
                    msr.sprite = whiteSp;
                    msr.sharedMaterial = atmoMat;
                    msr.color = Color.white;
                    msr.sortingLayerName = "Canopy";
                    msr.sortingOrder = 6;
                }
            }

            // Fake 2.5D Forest Depth: 4 corner parallax overhanging canopy boughs + 11 smooth silky volumetric god-rays!
            GameObject depthObj = new GameObject("Chapter2_Pseudo25D_Depth");
            depthObj.transform.SetParent(atmosphereGroup, false);
            Chapter2Pseudo25DDepth depth = depthObj.AddComponent<Chapter2Pseudo25DDepth>();
            _sprites.TryGetValue("ch2_fg_canopy_bough_l", out Sprite boughL);
            _sprites.TryGetValue("ch2_fg_canopy_bough_r", out Sprite boughR);
            _sprites.TryGetValue("ch2_vfx_light_shaft", out Sprite shaftSp);
            Vector3[] shaftPositions =
            {
                new Vector3( -3.5f, -19.0f, 0f),
                new Vector3(  1.2f,  -8.0f, 0f),
                new Vector3(  0.5f,   7.0f, 0f), // Dramatic shaft bathing the Central Forest Keeper Sanctuary!
                new Vector3(-16.2f,  -4.2f, 0f),
                new Vector3(-25.5f,  -1.0f, 0f),
                new Vector3( 16.0f,   2.2f, 0f),
                new Vector3( 25.5f,   3.0f, 0f),
                new Vector3(-17.5f,  15.0f, 0f),
                new Vector3( 20.5f, -14.0f, 0f),
                new Vector3(  0.95f, 14.5f, 0f),
                new Vector3(  0.95f, 24.0f, 0f)
            };
            depth.Configure(boughL, boughR, shaftSp, shaftPositions);

            // Drifting mist wisps, glowing emerald-violet spores & falling withered leaves across 76x58!
            Material alphaMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: false);
            Material addMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: true);

            GameObject fxHost = new GameObject("Chapter2_Forest_AtmosphereFX");
            fxHost.transform.SetParent(atmosphereGroup, false);
            ParticleSystem psMist = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_VoidMistDrifts", alphaMat, "AtmosphereFX", 6);
            ParticleSystem psSpores = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_CorruptedSpores", addMat, "AtmosphereFX", 8);
            ParticleSystem psLeaves = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_WitheredLeaves", alphaMat, "AtmosphereFX", 9);

            Chapter2ForestAtmosphereFX fx = fxHost.AddComponent<Chapter2ForestAtmosphereFX>();
            fx.Configure(psMist, psSpores, psLeaves, new Vector2(68f, 50f));

            return swayCount;
        }

        #endregion

        #region 07_Interactables_And_Spawns (Campfire 2B, Intro Trigger, Portals 2A <-> 2B -> 2C & Monsters)

        private static void BuildInteractablesSpawnsAndEnemies(Transform parent)
        {
            Transform spawns = Chapter2SceneBuilderHelper.CreateGroup(parent, "Player_Spawns");
            Chapter2SceneBuilderHelper.CreateMarker(spawns, Chapter2Constants.SpawnFromMap2A, SpawnFromMap2APos);
            Chapter2SceneBuilderHelper.CreateMarker(spawns, Chapter2Constants.SpawnFromMap2C, SpawnFromMap2CPos);

            // 1. Campfire Checkpoint (4-slot Save/Load/Teleport)
            Chapter2SceneBuilderHelper.PlaceCampfireCheckpoint(
                parent,
                spawns,
                CheckpointManager.DeepWoodsCh2CheckpointId,
                "Rừng Sâu Thì Thầm",
                Chapter2Constants.SceneMap2B,
                Chapter2Constants.SpawnCheckpointMap2B,
                CampfirePos,
                isPreBoss: false);

            // 2. Deep Woods Entrance Story Trigger
            Transform triggers = Chapter2SceneBuilderHelper.CreateGroup(parent, "Story_Triggers");
            GameObject introObj = new GameObject("Trigger_DeepWoods_Intro");
            introObj.transform.SetParent(triggers, false);
            introObj.transform.position = IntroTriggerPos;
            BoxCollider2D introCol = introObj.AddComponent<BoxCollider2D>();
            introCol.isTrigger = true;
            introCol.size = new Vector2(10.0f, 2.4f);
            introObj.AddComponent<DeepWoodsIntroTrigger>();

            // 3. Carved Waystone Dais Portals (Map 2A <-> Map 2B -> Map 2C)
            Transform portals = Chapter2SceneBuilderHelper.CreateGroup(parent, "Scene_Portals");

            Chapter2SceneBuilderHelper.PlaceChapter2Portal(
                portals,
                "Portal_To_Map2A",
                PortalToMap2APos,
                new Vector2(2.6f, 1.8f),
                targetScene: Chapter2Constants.SceneMap2A,
                targetSpawnMarker: Chapter2Constants.SpawnFromMap2B,
                requireInteract: true,
                promptLabel: "[E] Quay lại Rìa Rừng Thì Thầm (Map 2A)",
                placeholderMessage: "Không tìm thấy scene Map2A_WhisperingOutskirts!",
                sprites: _sprites,
                addWaystoneDais: true,
                glowColor: new Color(0.70f, 0.54f, 0.98f, 0.86f));

            Chapter2SceneBuilderHelper.PlaceChapter2Portal(
                portals,
                "Portal_To_Map2C",
                PortalToMap2CPos,
                new Vector2(2.6f, 1.8f),
                targetScene: Chapter2Constants.SceneMap2C,
                targetSpawnMarker: Chapter2Constants.SpawnFromMap2B,
                requireInteract: true,
                promptLabel: "[E] Tiến vào Đường Vào Lõi Cổ Thụ (Map 2C)",
                placeholderMessage: "Đường Vào Lõi Cổ Thụ (Map 2C) chưa được dựng trong bản hiện tại — Người Gác Rừng đã mở sẵn lối sang chặng kế tiếp!",
                sprites: _sprites,
                addWaystoneDais: true,
                glowColor: new Color(0.32f, 0.98f, 0.76f, 0.90f));

            // 4. Deep Woods Chapter 2 Monster Spawner (BrambleStalker & SporeWraith — tougher Map 2B tier!)
            GameObject stalkerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.EnemyBrambleStalkerPrefabPath);
            GameObject wraithPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.EnemySporeWraithPrefabPath);

            GameObject spawnerObj = new GameObject("Random_Enemy_Spawner_Map2B");
            spawnerObj.transform.SetParent(parent, false);
            RandomEnemySpawner spawner = spawnerObj.AddComponent<RandomEnemySpawner>();
            spawner.ConfigureForMap2B(stalkerPrefab, wraithPrefab);
        }

        #endregion

        #region Helpers

        private static GameObject PlaceStandingProp(
            Transform parent,
            string name,
            string spriteName,
            Vector3 pos,
            float scale,
            Color tint,
            bool addCollider,
            Vector2 colSize,
            Vector2 colOffset,
            bool sway)
        {
            if (!_sprites.TryGetValue(spriteName, out Sprite sp) || sp == null)
            {
                Debug.LogWarning($"[BuildMap2BEditor] Missing sprite '{spriteName}' for {name}");
                return null;
            }

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = tint;
            sr.sortingLayerName = "Y_Sorted";
            sr.sortingOrder = 0;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            sr.sharedMaterial = sway && _ch2FoliageSwayMat != null ? _ch2FoliageSwayMat : _cleanPropLitMat;

            if (addCollider)
            {
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = false;
                col.size = colSize / Mathf.Max(0.1f, scale);
                col.offset = colOffset / Mathf.Max(0.1f, scale);
            }

            return go;
        }

        private static GameObject PlaceGroundDetailSprite(
            Transform parent,
            string name,
            string spriteName,
            Vector3 pos,
            float scale,
            string sortingLayer,
            int sortingOrder)
        {
            if (!_sprites.TryGetValue(spriteName, out Sprite sp) || sp == null) return null;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = Color.white;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
            if (_cleanPropLitMat != null) sr.sharedMaterial = _cleanPropLitMat;
            return go;
        }

        private static int HashInt(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return h ^ (h >> 16);
            }
        }

        #endregion
    }
}
