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
    /// Unity 6.3 LTS Scene Builder for Map 2C ("Đường Vào Lõi Cổ Thụ — Root Sanctuary Approach"):
    /// RADICALLY DISTINCT HORIZONTAL CANYON &amp; CHASM-BRIDGE GAUNTLET (92 x 48, West -&gt; East Ascent!):
    /// - Breaks completely from Map 2A/2B's vertical South-North fetch-quest loop!
    /// - Sweeps West -&gt; East across a glowing bioluminescent Subterranean Void Chasm spanned by 6 living braided Giant Root Bridges!
    /// - Branching player choice with ZERO forced backtracking:
    ///     * UPPER ROUTE (Northern Suspended Root Bridge): rhythmic cascading VoidSporeGeysers + Roll-Over Briars (fast skill gauntlet!)
    ///     * LOWER ROUTE (Southern Sunken Ruin Gorge): elite monster ambush + RootSealMonolith lore blessing (+90 EXP &amp; full heal!)
    /// - Both paths converge onto the monumental Great Root Causeway marching straight into the Pre-Boss Root Sanctuary Amphitheater:
    ///     * Pre-Boss Campfire Checkpoint cp_map2c_preboss ("Cửa Lõi Cổ Thụ", isPreBossCheckpoint = true)
    ///     * Colossal Ancient World Tree Gateway (with permanent left/right buttress pier colliders) framing Portal_To_Map2D!
    /// - Full Chapter 2 Foliage Wind-Sway post-pass + Fake 2.5D overhanging parallax canopy boughs + silky diagonal god-rays.
    /// </summary>
    public static class BuildMap2CEditor
    {
        public const string ScenePath = "Assets/Scenes/Map2C_RootSanctuaryApproach.unity";
        private const string SrcTiles1C = "Assets/Tilemaps/MocKheTempleGate64";
        private const string SrcTiles1B = "Assets/Tilemaps/MocKheSwordGlade64";
        private const string SrcTiles1A = "Assets/Tilemaps/MocKheVillage64";

        // Wide Sweeping Horizontal Canyon World: 92 x 48 (X = -46..45, Y = -24..23)
        private const int MinX = -46;
        private const int MaxX = 45;
        private const int MinY = -24;
        private const int MaxY = 23;

        // Landmarks along the West -> East Canyon Ascent
        private static readonly Vector3 PortalToMap2BPos   = new Vector3(-40.5f, -10.0f, 0f);
        private static readonly Vector3 SpawnFromMap2BPos  = new Vector3(-37.0f, -10.0f, 0f);
        private static readonly Vector3 IntroTriggerPos    = new Vector3(-31.2f,  -8.5f, 0f);

        private static readonly Vector3 RootMonolithPos    = new Vector3( -1.0f, -14.0f, 0f); // Lower Gorge Lore & Blessing Shrine!
        private static readonly Vector3 PreBossCampfirePos = new Vector3( 31.2f,   5.8f, 0f); // Pre-Boss Checkpoint cp_map2c_preboss!
        private static readonly Vector3 Merchant2CPos      = new Vector3( 38.2f,   5.3f, 0f); // Lão Du Thương Mộc Hiên forward supply outpost!
        private static readonly Vector3 Merchant2CWagonPos = new Vector3( 40.0f,   6.0f, 0f);
        private static readonly Vector3 AncientTreeGatePos = new Vector3( 36.5f,  11.6f, 0f); // Colossal Multi-Layer Ancient World Tree Monument!
        private static readonly Vector3 SpawnFromMap2DPos  = new Vector3( 36.5f,   9.2f, 0f);
        private static readonly Vector3 PortalToMap2DPos   = new Vector3( 36.5f,  12.45f, 0f);

        private struct BriarSpec
        {
            public string Name;
            public Vector3 Center;
            public bool HorizontalStrip;
            public int PatchCount;
            public bool AddFlankRocks;

            public BriarSpec(string name, Vector3 center, bool horiz, int count, bool rocks)
            {
                Name = name; Center = center; HorizontalStrip = horiz; PatchCount = count; AddFlankRocks = rocks;
            }
        }

        private static readonly BriarSpec[] BriarStrips =
        {
            // Bridge #1 West-to-Center crossing (spanned cleanly by Bridge rails — no boulders needed on bridge!)
            new BriarSpec("Bridge1_RollBriar",    new Vector3(-19.5f, -2.5f, 0f), horiz: false, count: 2, rocks: false),
            // Upper High-Road Suspended Root Bridge Roll-Over Briar
            new BriarSpec("UpperBridge_RollBriar",new Vector3(  0.0f, 10.5f, 0f), horiz: false, count: 2, rocks: false),
            // Lower Gorge Entrance Briar Barricade (flanked by mossy boulders!)
            new BriarSpec("LowerGorge_RollBriar", new Vector3( -5.5f,-13.5f, 0f), horiz: false, count: 2, rocks: true),
            // Great Root Causeway Final Gauntlet Roll-Over Briar!
            new BriarSpec("Causeway_RollBriar",   new Vector3( 18.0f,  1.0f, 0f), horiz: false, count: 3, rocks: false)
        };

        private static Dictionary<string, Sprite> _sprites;
        private static Material _ch2FoliageSwayMat;
        private static Material _cleanPropLitMat;

        private static bool[,] _landMask;
        private static bool[,] _bridgeHMask;
        private static bool[,] _bridgeVMask;
        private static bool[,] _roadMask;
        private static bool[,] _hillTopMask;

        [MenuItem("ThungLungVanMoc/Chapter 2/3. Build Map 2C (Root Sanctuary Approach)", priority = 22)]
        public static void BuildMap2C()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 2C (Root Sanctuary Approach)", "Slicing chasm, root bridges & Ancient Tree Gateway...", 0.12f);
                Chapter2SceneBuilderHelper.EnsureAllChapter2Folders();
                _sprites = Chapter2SceneBuilderHelper.LoadReadOnlySpriteLibrary();
                Chapter2SceneBuilderHelper.EnsureChapter2GameplayPrefabs(_sprites);

                PrepareChapter2CMaterials();
                ComputeCanyonGauntletMasks();

                EditorUtility.DisplayProgressBar("Build Map 2C (Root Sanctuary Approach)", "Creating 92x48 horizontal chasm scaffold & lighting...", 0.24f);
                Chapter2SceneBuilderHelper.SceneScaffold sc = Chapter2SceneBuilderHelper.CreateChapter2SceneScaffold(
                    cameraMinBounds: new Vector2(-43.5f, -22.0f),
                    cameraMaxBounds: new Vector2( 43.2f,  22.8f),
                    backgroundColor: new Color(8f / 255f, 12f / 255f, 22f / 255f, 1f),
                    globalLightColor: new Color(162f / 255f, 206f / 255f, 214f / 255f, 1f),
                    globalLightIntensity: 0.88f,
                    defaultPlayerSpawn: SpawnFromMap2BPos);

                EditorUtility.DisplayProgressBar("Build Map 2C (Root Sanctuary Approach)", "Painting Void Chasm, 6 Giant Root Bridges & Islands...", 0.40f);
                BuildChasmIslandsAndRootBridges(sc.Grp01Grid.transform);

                EditorUtility.DisplayProgressBar("Build Map 2C (Root Sanctuary Approach)", "Placing Colossal Ancient Tree Gateway, Braziers & Ruins...", 0.56f);
                BuildSanctuaryGatewayAndStructures(sc.Grp02Structures.transform);

                EditorUtility.DisplayProgressBar("Build Map 2C (Root Sanctuary Approach)", "Planting canyon rim ancient trees & glowing spores...", 0.70f);
                int treeCount = BuildCanyonForestAndLandmarks(sc.Grp03Nature.transform);

                EditorUtility.DisplayProgressBar("Build Map 2C (Root Sanctuary Approach)", "Placing rhythmic VoidSporeGeysers, Briars & Root Monolith...", 0.82f);
                BuildGeysersBriarsAndMonolith(sc.Grp04Props.transform);

                EditorUtility.DisplayProgressBar("Build Map 2C (Root Sanctuary Approach)", "Binding shadows, wind sway & Fake 2.5D canyon depth...", 0.90f);
                int swayCount = BuildShadowsSwayAnd25DAtmosphere(sc.Grp05Shadows.transform, sc.Grp06Atmosphere.transform,
                    sc.Grp02Structures.transform, sc.Grp03Nature.transform, sc.Grp04Props.transform);

                EditorUtility.DisplayProgressBar("Build Map 2C (Root Sanctuary Approach)", "Wiring Pre-Boss Checkpoint, Portals 2B <-> 2C -> 2D & Elites...", 0.96f);
                BuildInteractablesSpawnsAndElites(sc.Grp07Interactables.transform);

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(sc.Scene);
                bool saved = EditorSceneManager.SaveScene(sc.Scene, ScenePath);
                Chapter2SceneBuilderHelper.EnsureSceneInBuildSettings(ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    Debug.Log(
                        $"[BuildMap2CEditor] Built 92x48 horizontal Root-Chasm Gauntlet {ScenePath} successfully!\n" +
                        $"- 6 Giant Living Root Bridges spanning glowing Subterranean Void Chasm | High-Road vs Low-Road split!\n" +
                        $"- Colossal Ancient World Tree Gateway + Pre-Boss Checkpoint cp_map2c_preboss -> Portal_To_Map2D.\n" +
                        $"- {treeCount} canyon rim trees | Chapter2_WhisperingFoliageSway on {swayCount} foliage props | 7 VoidSporeGeysers + RootSealMonolith.");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void PrepareChapter2CMaterials()
        {
            _ch2FoliageSwayMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                "Mat_Ch2_WhisperingFoliageSway", "ThungLungVanMoc/2D/Chapter2_WhisperingFoliageSway");
            _cleanPropLitMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                "Mat_Ch2_PropLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
        }

        #region Canyon Masks (Islands + 6 Giant Living Root Bridges + Glowing Void Chasm)

        private static void ComputeCanyonGauntletMasks()
        {
            int w = MaxX - MinX + 1;
            int h = MaxY - MinY + 1;
            _landMask = new bool[w, h];
            _bridgeHMask = new bool[w, h];
            _bridgeVMask = new bool[w, h];
            _roadMask = new bool[w, h];
            _hillTopMask = new bool[w, h];

            // 1. Define distinct floating/canyon landmass islands separated by deep glowing subterranean Void Chasm!
            void FillRect(bool[,] mask, int x0, int x1, int y0, int y1)
            {
                for (int y = Mathf.Max(MinY, y0); y <= Mathf.Min(MaxY, y1); y++)
                    for (int x = Mathf.Max(MinX, x0); x <= Mathf.Min(MaxX, x1); x++)
                        mask[x - MinX, y - MinY] = true;
            }

            // Island A: Western Root Threshold (Entry from Map 2B)
            FillRect(_landMask, -44, -24, -18, 1);

            // Island B: Central Sunken Root Island (West side of the split chasm!)
            FillRect(_landMask, -15, -2, -5, 5);

            // Upper Route Ledges flanking the long Suspended Northern Root Bridge!
            FillRect(_landMask, -13, -7, 8, 13);
            FillRect(_landMask,   7, 13, 8, 13);

            // Lower Route Sunken Ruin Gorge (Combat & Root Seal Lore Monolith!)
            FillRect(_landMask, -13, 11, -18, -10);

            // East Convergence Island (where Upper & Lower routes merge before the Great Root Causeway!)
            FillRect(_landMask, 4, 12, -5, 5);

            // Eastern Pre-Boss Root Sanctuary Amphitheater Terrace (generous expanse beneath the Colossal Ancient World Tree!)
            FillRect(_landMask, 24, 44, -5, 21);

            // Decorative raised 4-sided forested cliff backdrops on far NW & far SE outer margins (inland on outer edges!)
            FillRect(_landMask, -44, -25, 10, 21);
            FillRect(_hillTopMask, -43, -27, 13, 20);

            FillRect(_landMask, 27, 43, -21, -11);
            FillRect(_hillTopMask, 29, 42, -19, -12);

            // 2. Define 6 LIVING GIANT ROOT BRIDGES spanning cleanly across the glowing chasm abyss!
            // Bridge #1 (Horizontal): Island A -> Central Sunken Root Island
            FillRect(_bridgeHMask, -23, -16, -4, -1);

            // Bridge #2 (Vertical NW): Central Island -> Upper Route West Ledge
            FillRect(_bridgeVMask, -11, -8, 6, 7);

            // Bridge #3 (Horizontal UPPER SUSPENDED GAUNTLET): 13u dramatic suspended bridge over open chasm!
            FillRect(_bridgeHMask, -6, 6, 9, 12);

            // Bridge #4 (Vertical NE): Upper Route East Ledge -> East Convergence Island
            FillRect(_bridgeVMask, 8, 11, 6, 7);

            // Bridge #5A & #5B (Vertical SW & SE): Central Island <-> Lower Ruin Gorge <-> East Convergence
            FillRect(_bridgeVMask, -11, -8, -9, -6);
            FillRect(_bridgeVMask,   6,  9, -9, -6);

            // Bridge #6 (GREAT ROOT CAUSEWAY): Monumental 5-tile-tall braided root highway into Pre-Boss Sanctuary!
            FillRect(_bridgeHMask, 13, 23, -1, 3);

            // 3. Organic dirt/worn paths across solid islands guiding the player naturally West -> East!
            (Vector2[] pts, float r)[] roadSplines =
            {
                // Island A path -> Bridge #1
                (new[] { new Vector2(-40.5f, -10.0f), new Vector2(-33.0f, -9.5f), new Vector2(-28.0f, -4.0f), new Vector2(-24.0f, -2.5f) }, 2.1f),
                // Central Island split (Bridge #1 -> NW Bridge #2 & SW Bridge #5A)
                (new[] { new Vector2(-15.0f, -2.5f), new Vector2(-9.5f, -1.0f), new Vector2(-9.5f, 5.0f) }, 1.95f),
                (new[] { new Vector2(-9.5f, -1.0f), new Vector2(-9.5f, -5.0f) }, 1.85f),
                // Lower Gorge road -> Monolith -> Bridge #5B
                (new[] { new Vector2(-9.5f, -10.0f), new Vector2(-9.0f, -14.0f), new Vector2(-1.0f, -14.0f), new Vector2(7.5f, -14.0f), new Vector2(7.5f, -10.0f) }, 2.0f),
                // East Convergence Island (NE Bridge #4 + SE Bridge #5B -> Great Causeway!)
                (new[] { new Vector2(9.5f, 5.0f), new Vector2(8.5f, 1.0f), new Vector2(12.0f, 1.0f) }, 2.0f),
                (new[] { new Vector2(7.5f, -5.0f), new Vector2(8.5f, 1.0f) }, 1.95f),
                // Pre-Boss Sanctuary Terrace -> Campfire -> Colossal Ancient Tree Gateway!
                (new[] { new Vector2(24.0f, 1.0f), new Vector2(29.5f, 2.5f), new Vector2(31.2f, 6.2f), new Vector2(36.5f, 9.5f), new Vector2(36.5f, 13.0f) }, 2.35f)
            };

            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    if (!IsLandCell(x, y) || IsAnyHillOrCliffCell(x, y)) continue;
                    // Keep 1-tile mossy grass rim along island drop-offs for rich visual framing
                    if (!IsLandCell(x - 1, y) && !IsBridgeCell(x - 1, y)) continue;
                    if (!IsLandCell(x + 1, y) && !IsBridgeCell(x + 1, y)) continue;
                    if (!IsLandCell(x, y - 1) && !IsBridgeCell(x, y - 1)) continue;
                    if (!IsLandCell(x, y + 1) && !IsBridgeCell(x, y + 1)) continue;

                    Vector2 p = new Vector2(x, y);
                    for (int s = 0; s < roadSplines.Length; s++)
                    {
                        if (DistanceToPolyline(p, roadSplines[s].pts) <= roadSplines[s].r)
                        {
                            _roadMask[x - MinX, y - MinY] = true;
                            break;
                        }
                    }
                    // Wide sanctuary terrace forecourt around Campfire & Tree Gateway
                    if (Vector2.Distance(p, new Vector2(34.5f, 7.5f)) <= 5.2f)
                        _roadMask[x - MinX, y - MinY] = true;
                }
            }
        }

        private static bool InBounds(int x, int y) => x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;
        private static bool IsLandCell(int x, int y) => InBounds(x, y) && _landMask[x - MinX, y - MinY];
        private static bool IsBridgeHCell(int x, int y) => InBounds(x, y) && _bridgeHMask[x - MinX, y - MinY];
        private static bool IsBridgeVCell(int x, int y) => InBounds(x, y) && _bridgeVMask[x - MinX, y - MinY];
        private static bool IsBridgeCell(int x, int y) => IsBridgeHCell(x, y) || IsBridgeVCell(x, y);
        private static bool IsWalkableFloor(int x, int y) => IsLandCell(x, y) || IsBridgeCell(x, y);
        private static bool IsRoadCell(int x, int y) => InBounds(x, y) && _roadMask[x - MinX, y - MinY];
        private static bool IsHillTopCell(int x, int y) => InBounds(x, y) && _hillTopMask[x - MinX, y - MinY];

        private static int GetHillSouthCliffRow(int x, int y)
        {
            if (IsHillTopCell(x, y)) return -1;
            if (IsHillTopCell(x, y + 1)) return 0;
            if (IsHillTopCell(x, y + 2)) return 1;
            return -1;
        }

        private static bool IsAnyHillOrCliffCell(int x, int y) => IsHillTopCell(x, y) || GetHillSouthCliffRow(x, y) >= 0;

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

        #region 01_Grid_And_Tilemaps (Void Chasm Collider + Canyon Drop Walls + 6 Root Bridges + Islands)

        private static void BuildChasmIslandsAndRootBridges(Transform parent)
        {
            Color canyonGrassTint  = new Color(0.38f, 0.58f, 0.60f, 1f);
            Color canyonPebbleTint = new Color(0.44f, 0.62f, 0.64f, 1f);
            Color canyonTrailTint  = new Color(0.54f, 0.58f, 0.62f, 1f);
            Color ruinFloorTint    = new Color(0.74f, 0.88f, 0.86f, 1f);

            Tile[] soilTiles =
            {
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2C_Soil_0", $"{SrcTiles1B}/Tile_glade_grass_r0c0.asset", canyonGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2C_Soil_1", $"{SrcTiles1B}/Tile_glade_grass_r0c1.asset", canyonGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2C_Soil_2", $"{SrcTiles1B}/Tile_glade_grass_r0c2.asset", canyonGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2C_Soil_3", $"{SrcTiles1B}/Tile_glade_grass_r1c0.asset", canyonGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2C_Soil_4", $"{SrcTiles1B}/Tile_glade_grass_r1c1.asset", canyonGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2C_Soil_5", $"{SrcTiles1B}/Tile_glade_grass_r1c2.asset", canyonGrassTint)
            };

            Tile pebbleTurf = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2C_Pebble", $"{SrcTiles1B}/Tile_glade_pebble_turf.asset", canyonPebbleTint);

            Tile[,] roadGrid = new Tile[3, 4];
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    roadGrid[r, c] = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile(
                        $"Tile_Ch2C_Road_r{r}c{c}", $"{SrcTiles1A}/Tile_dirt_road_r{r}c{c}.asset", canyonTrailTint);

            Tile ruinMossy = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2C_RuinMossy", $"{SrcTiles1C}/Tile_floor_mossy.asset", ruinFloorTint);
            Tile ruinCracked = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2C_RuinCracked", $"{SrcTiles1C}/Tile_floor_void_cracked.asset", ruinFloorTint);

            // Chasm Abyss & Canyon Drop-Off Tiles (Grid collider on abyss cells so Aren can NEVER walk off into chasm!)
            Tile[] chasmDeep =
            {
                MakeSpriteTile("Tile_Ch2C_ChasmDeep0", "ch2c_chasm_deep_0", Tile.ColliderType.Grid),
                MakeSpriteTile("Tile_Ch2C_ChasmDeep1", "ch2c_chasm_deep_1", Tile.ColliderType.Grid),
                MakeSpriteTile("Tile_Ch2C_ChasmDeep2", "ch2c_chasm_deep_2", Tile.ColliderType.Grid)
            };
            Tile[] chasmDrop =
            {
                MakeSpriteTile("Tile_Ch2C_ChasmDrop0", "ch2c_chasm_drop_0", Tile.ColliderType.Grid),
                MakeSpriteTile("Tile_Ch2C_ChasmDrop1", "ch2c_chasm_drop_1", Tile.ColliderType.Grid),
                MakeSpriteTile("Tile_Ch2C_ChasmDrop2", "ch2c_chasm_drop_2", Tile.ColliderType.Grid)
            };

            // Giant Living Root Bridge Tiles (walkable — ColliderType.None!)
            Tile brHTop   = MakeSpriteTile("Tile_Ch2C_BridgeH_Top",   "ch2c_root_bridge_h_top",   Tile.ColliderType.None);
            Tile brHMid   = MakeSpriteTile("Tile_Ch2C_BridgeH_Mid",   "ch2c_root_bridge_h_mid",   Tile.ColliderType.None);
            Tile brHBot   = MakeSpriteTile("Tile_Ch2C_BridgeH_Bot",   "ch2c_root_bridge_h_bot",   Tile.ColliderType.None);
            Tile brVLeft  = MakeSpriteTile("Tile_Ch2C_BridgeV_Left",  "ch2c_root_bridge_v_left",  Tile.ColliderType.None);
            Tile brVMid   = MakeSpriteTile("Tile_Ch2C_BridgeV_Mid",   "ch2c_root_bridge_v_mid",   Tile.ColliderType.None);
            Tile brVRight = MakeSpriteTile("Tile_Ch2C_BridgeV_Right", "ch2c_root_bridge_v_right", Tile.ColliderType.None);

            // 4-sided raised hills for distant NW & SE canyon rim backdrops
            Tile hNW = MakeSpriteTile("Tile_Ch2_Hill_NW", "hill_nw_corner", Tile.ColliderType.Grid);
            Tile hN  = MakeSpriteTile("Tile_Ch2_Hill_N",  "hill_north_edge", Tile.ColliderType.Grid);
            Tile hNE = MakeSpriteTile("Tile_Ch2_Hill_NE", "hill_ne_corner", Tile.ColliderType.Grid);
            Tile hW  = MakeSpriteTile("Tile_Ch2_Hill_W",  "hill_west_edge", Tile.ColliderType.Grid);
            Tile hE  = MakeSpriteTile("Tile_Ch2_Hill_E",  "hill_east_edge", Tile.ColliderType.Grid);
            Tile[] hTop =
            {
                MakeSpriteTile("Tile_Ch2_Hill_TopA", "hill_top_a", Tile.ColliderType.Grid),
                MakeSpriteTile("Tile_Ch2_Hill_TopB", "hill_top_b", Tile.ColliderType.Grid),
                MakeSpriteTile("Tile_Ch2_Hill_TopC", "hill_top_c", Tile.ColliderType.Grid),
                MakeSpriteTile("Tile_Ch2_Hill_TopM", "hill_top_moss", Tile.ColliderType.Grid)
            };
            Tile hSWLip  = MakeSpriteTile("Tile_Ch2_Hill_SWLip",  "hill_sw_lip", Tile.ColliderType.Grid);
            Tile hSLip   = MakeSpriteTile("Tile_Ch2_Hill_SLip",   "hill_south_lip", Tile.ColliderType.Grid);
            Tile hSELip  = MakeSpriteTile("Tile_Ch2_Hill_SELip",  "hill_se_lip", Tile.ColliderType.Grid);
            Tile hSWBase = MakeSpriteTile("Tile_Ch2_Hill_SWBase", "hill_sw_base", Tile.ColliderType.Grid);
            Tile hSBase  = MakeSpriteTile("Tile_Ch2_Hill_SBase",  "hill_south_base", Tile.ColliderType.Grid);
            Tile hSEBase = MakeSpriteTile("Tile_Ch2_Hill_SEBase", "hill_se_base", Tile.ColliderType.Grid);

            GameObject gridObj = new GameObject("Grid");
            gridObj.transform.SetParent(parent, false);
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            Tilemap chasmTm  = CreateTilemapLayer(gridObj.transform, "Tilemap_ChasmVoid",    "Ground",       0, _cleanPropLitMat);
            Tilemap groundTm = CreateTilemapLayer(gridObj.transform, "Tilemap_Ground",       "Ground",       1, _cleanPropLitMat);
            Tilemap detailTm = CreateTilemapLayer(gridObj.transform, "Tilemap_GroundDetail", "GroundDetail", 1, _cleanPropLitMat);
            Tilemap roadTm   = CreateTilemapLayer(gridObj.transform, "Tilemap_Road",         "GroundDetail", 2, _cleanPropLitMat);
            Tilemap bridgeTm = CreateTilemapLayer(gridObj.transform, "Tilemap_RootBridges",  "GroundDetail", 3, _cleanPropLitMat);
            Tilemap hillTm   = CreateTilemapLayer(gridObj.transform, "Tilemap_CliffWalls",   "Props_Low",    2, _cleanPropLitMat);

            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    int h = Mathf.Abs(HashInt(x, y));

                    if (IsLandCell(x, y))
                    {
                        groundTm.SetTile(new Vector3Int(x, y, 0), soilTiles[h % soilTiles.Length]);
                        if ((Mathf.Abs(HashInt(x * 5, y * 3)) % 10) == 0 && !IsRoadCell(x, y) && !IsAnyHillOrCliffCell(x, y))
                            detailTm.SetTile(new Vector3Int(x, y, 0), pebbleTurf);
                    }
                    else if (IsBridgeHCell(x, y))
                    {
                        bool hasUp = IsBridgeHCell(x, y + 1);
                        bool hasDn = IsBridgeHCell(x, y - 1);
                        Tile bt = !hasUp ? brHTop : (!hasDn ? brHBot : brHMid);
                        bridgeTm.SetTile(new Vector3Int(x, y, 0), bt);
                    }
                    else if (IsBridgeVCell(x, y))
                    {
                        bool hasL = IsBridgeVCell(x - 1, y);
                        bool hasR = IsBridgeVCell(x + 1, y);
                        Tile bt = !hasL ? brVLeft : (!hasR ? brVRight : brVMid);
                        bridgeTm.SetTile(new Vector3Int(x, y, 0), bt);
                    }
                    else
                    {
                        // Non-walkable Void Chasm Abyss! Render jagged hanging-root drop cliff directly south of landmasses!
                        if (IsLandCell(x, y + 1))
                            chasmTm.SetTile(new Vector3Int(x, y, 0), chasmDrop[h % chasmDrop.Length]);
                        else
                            chasmTm.SetTile(new Vector3Int(x, y, 0), (h % 5 == 0) ? chasmDeep[1 + (h % 2)] : chasmDeep[0]);
                    }
                }
            }

            // Auto-tiled roads on landmasses
            for (int y = MinY; y <= MaxY; y++)
                for (int x = MinX; x <= MaxX; x++)
                    if (IsRoadCell(x, y))
                        roadTm.SetTile(new Vector3Int(x, y, 0), ResolveOrganicRoadTile(roadGrid, x, y));

            // Carved ancient mossy stone mosaics on Lower Gorge Lore Plaza & Pre-Boss Root Sanctuary Amphitheater!
            PaintStoneMosaicCircle(detailTm, new Vector2(-1.0f, -14.0f), 3.6f, ruinMossy, ruinCracked);
            PaintStoneMosaicCircle(detailTm, new Vector2(34.5f,   7.5f), 5.8f, ruinMossy, ruinCracked);
            PaintStoneMosaicCircle(detailTm, new Vector2(36.5f,  11.8f), 3.8f, ruinMossy, ruinCracked);

            // Paint distant raised 4-sided backdrop hills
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

            // UNITY 6 SAFE SOLID COLLIDER BAKE on BOTH Tilemap_ChasmVoid (invisible bridge rails!) AND Tilemap_CliffWalls!
            BakeSolidTilemapCompositeCollider(chasmTm);
            BakeSolidTilemapCompositeCollider(hillTm);

            Transform bounds = Chapter2SceneBuilderHelper.CreateGroup(parent, "Canyon_Boundary_Colliders");
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "CanyonBound_West",  new Vector3(-44.6f,  0.0f, 0f), new Vector2(1.6f, 52f));
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "CanyonBound_East",  new Vector3( 43.8f,  0.0f, 0f), new Vector2(1.6f, 52f));
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "CanyonBound_North", new Vector3(  0.0f, 22.8f, 0f), new Vector2(96f, 1.6f));
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "CanyonBound_South", new Vector3(  0.0f,-23.4f, 0f), new Vector2(96f, 1.6f));
        }

        private static void BakeSolidTilemapCompositeCollider(Tilemap tm)
        {
            tm.CompressBounds();
            tm.RefreshAllTiles();
            Rigidbody2D rb = tm.gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            rb.simulated = true;
            CompositeCollider2D comp = tm.gameObject.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            comp.generationType = CompositeCollider2D.GenerationType.Synchronous;
            TilemapCollider2D tmc = tm.gameObject.AddComponent<TilemapCollider2D>();
            tmc.compositeOperation = Collider2D.CompositeOperation.None;
            tmc.ProcessTilemapChanges();
            tmc.compositeOperation = Collider2D.CompositeOperation.Merge;
            tmc.ProcessTilemapChanges();
            comp.GenerateGeometry();
        }

        private static void PaintStoneMosaicCircle(Tilemap tm, Vector2 center, float radius, Tile mossy, Tile cracked)
        {
            int minX = Mathf.FloorToInt(center.x - radius);
            int maxX = Mathf.CeilToInt(center.x + radius);
            int minY = Mathf.FloorToInt(center.y - radius);
            int maxY = Mathf.CeilToInt(center.y + radius);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    if (IsLandCell(x, y) && !IsAnyHillOrCliffCell(x, y) && Vector2.Distance(new Vector2(x, y), center) <= radius)
                        tm.SetTile(new Vector3Int(x, y, 0), ((x + y) & 1) == 0 ? mossy : cracked);
        }

        private static Tile MakeSpriteTile(string assetName, string spriteKey, Tile.ColliderType colliderType)
        {
            _sprites.TryGetValue(spriteKey, out Sprite sp);
            return Chapter2SceneBuilderHelper.GetOrCreateChapter2TileFromSprite(assetName, sp, Color.white, colliderType);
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

        #region 02_Buildings_And_Structures (Colossal Ancient Tree Gateway, Braziers, Ruins & Glowing Chasm Lights)

        private static void BuildSanctuaryGatewayAndStructures(Transform parent)
        {
            // 1. COLOSSAL MULTI-LAYER ANCIENT WORLD TREE MONUMENT framing Portal_To_Map2D on the NE Pre-Boss Amphitheater!
            //    5 True 3/4 Depth Layers (NOT a flat single-plane cutout!):
            //      (1) WorldTree_GroundRootsAndThreshold (GroundDetail:2) — 13.8u sprawling radial roots + AO shadow + stone steps
            //      (2) WorldTree_HollowInterior (GroundDetail:3) — deep shadowed receding inner cavern behind Aren & under floor sigil
            //      (3) BossPortalSigil_Floor (GroundDetail:4..7) — twin counter-rotating magic circle strictly under Aren's boots
            //      (4) AncientWorldTree_BossGateway / TreeGatewayVisual (Y_Sorted:0, STATIC) — colossal 9.2u trunk + thick 3D stone arch
            //      (5) WorldTree_CanopyCrown_Rig (Props_High:2 & 4, SWAYING) — towering 13.8u multi-tiered emerald canopy + pollen FX!
            const float monumentScale = 1.15f;

            // Layer 1: Sprawling 13.8u radial surface roots, soft ground AO shadow & carved curved Druid entrance steps
            if (_sprites.TryGetValue("ch2c_worldtree_ground_roots", out Sprite gRootsSp))
            {
                GameObject grGo = new GameObject("WorldTree_GroundRootsAndThreshold");
                grGo.transform.SetParent(parent, false);
                grGo.transform.position = AncientTreeGatePos;
                grGo.transform.localScale = new Vector3(monumentScale, monumentScale, 1f);
                SpriteRenderer grSr = grGo.AddComponent<SpriteRenderer>();
                grSr.sprite = gRootsSp;
                if (_cleanPropLitMat != null) grSr.sharedMaterial = _cleanPropLitMat;
                grSr.sortingLayerName = "GroundDetail";
                grSr.sortingOrder = 3;
            }

            // Layer 2: Deep 3D receding interior cavern wall & shadowed hollow floor (strictly BEHIND Aren & UNDER floor sigil!)
            if (_sprites.TryGetValue("ch2c_worldtree_hollow_interior", out Sprite hollowSp))
            {
                GameObject hGo = new GameObject("WorldTree_HollowInterior");
                hGo.transform.SetParent(parent, false);
                hGo.transform.position = AncientTreeGatePos;
                hGo.transform.localScale = new Vector3(monumentScale, monumentScale, 1f);
                SpriteRenderer hSr = hGo.AddComponent<SpriteRenderer>();
                hSr.sprite = hollowSp;
                if (_cleanPropLitMat != null) hSr.sharedMaterial = _cleanPropLitMat;
                hSr.sortingLayerName = "GroundDetail";
                hSr.sortingOrder = 5;
            }

            // Layer 4: Monumental 3/4 Cylindrical World Tree Trunk + Thick Carved Druid Stone Archway (Y_Sorted, 100% STATIC!)
            GameObject gateRoot = new GameObject("AncientWorldTree_BossGateway");
            gateRoot.transform.SetParent(parent, false);
            gateRoot.transform.position = AncientTreeGatePos;
            SortingGroup sg = gateRoot.AddComponent<SortingGroup>();
            sg.sortingLayerName = "Y_Sorted";
            sg.sortingOrder = 0;

            GameObject vis = new GameObject("TreeGatewayVisual");
            vis.transform.SetParent(gateRoot.transform, false);
            vis.transform.localScale = new Vector3(monumentScale, monumentScale, 1f);
            SpriteRenderer gsr = vis.AddComponent<SpriteRenderer>();
            if (_sprites.TryGetValue("ch2c_worldtree_trunk_front", out Sprite gwSp) ||
                _sprites.TryGetValue("ch2c_colossal_tree_gateway", out gwSp))
                gsr.sprite = gwSp;
            if (_cleanPropLitMat != null) gsr.sharedMaterial = _cleanPropLitMat;
            gsr.sortingLayerName = "Y_Sorted";
            gsr.sortingOrder = 0;
            gsr.spriteSortPoint = SpriteSortPoint.Pivot;

            // Permanent solid Left & Right massive tree buttress pier colliders (exact 2.40u grand open archway!)
            GameObject leftColGo = new GameObject("TreePierCollider_Left");
            leftColGo.transform.SetParent(gateRoot.transform, false);
            BoxCollider2D lCol = leftColGo.AddComponent<BoxCollider2D>();
            lCol.size = new Vector2(3.40f, 2.55f);
            lCol.offset = new Vector2(-2.90f, 1.25f);

            GameObject rightColGo = new GameObject("TreePierCollider_Right");
            rightColGo.transform.SetParent(gateRoot.transform, false);
            BoxCollider2D rCol = rightColGo.AddComponent<BoxCollider2D>();
            rCol.size = new Vector2(3.40f, 2.55f);
            rCol.offset = new Vector2(2.90f, 1.25f);

            // Back stop collider behind the portal inside the deep tree hollow cavern
            GameObject backColGo = new GameObject("TreeHollowCollider_Back");
            backColGo.transform.SetParent(gateRoot.transform, false);
            BoxCollider2D bCol = backColGo.AddComponent<BoxCollider2D>();
            bCol.size = new Vector2(8.80f, 1.20f);
            bCol.offset = new Vector2(0f, 2.75f);

            // Radiant emerald Boss Sanctuary crest light positioned dead-center on the carved World Tree Keystone!
            GameObject gLightGo = new GameObject("TreeCrestLight2D");
            gLightGo.transform.SetParent(gateRoot.transform, false);
            gLightGo.transform.localPosition = new Vector3(0f, 4.13f, 0f);
            Light2D crestLight = gLightGo.AddComponent<Light2D>();
            crestLight.lightType = Light2D.LightType.Point;
            crestLight.color = new Color(0.36f, 0.98f, 0.80f, 1f);
            crestLight.intensity = 1.22f;
            crestLight.pointLightInnerRadius = 0.85f;
            crestLight.pointLightOuterRadius = 7.4f;

            // Soft mystical emerald heart-glow lighting the deep receding hollow cavern from inside!
            GameObject hollowLightGo = new GameObject("TreeHollowHeartLight2D");
            hollowLightGo.transform.SetParent(gateRoot.transform, false);
            hollowLightGo.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            Light2D hollowLight = hollowLightGo.AddComponent<Light2D>();
            hollowLight.lightType = Light2D.LightType.Point;
            hollowLight.color = new Color(0.24f, 0.96f, 0.78f, 1f);
            hollowLight.intensity = 0.82f;
            hollowLight.pointLightInnerRadius = 0.60f;
            hollowLight.pointLightOuterRadius = 4.6f;

            // Layer 5: Towering Dual-Layer Swaying Ancient World Tree Canopy Crown (Props_High, gentle wind sway!)
            if (_sprites.TryGetValue("ch2c_worldtree_canopy_crown", out Sprite canopySp))
            {
                GameObject crownRig = new GameObject("WorldTree_CanopyCrown_Rig");
                crownRig.transform.SetParent(parent, false);
                crownRig.transform.position = AncientTreeGatePos;

                // Deep twilight shadow back canopy tier (slightly taller & wider for dramatic 3D foliage volume!)
                GameObject backCanopy = new GameObject("WorldTree_CanopyBack");
                backCanopy.transform.SetParent(crownRig.transform, false);
                backCanopy.transform.localPosition = new Vector3(0f, 4.60f, 0f);
                backCanopy.transform.localScale = new Vector3(monumentScale * 1.05f, monumentScale * 1.03f, 1f);
                SpriteRenderer bSr = backCanopy.AddComponent<SpriteRenderer>();
                bSr.sprite = canopySp;
                bSr.color = new Color(0.68f, 0.76f, 0.84f, 1f);
                bSr.sortingLayerName = "Props_High";
                bSr.sortingOrder = 2;

                // Sunlit front cathedral canopy crown + draping emerald willow vines!
                GameObject frontCanopy = new GameObject("WorldTree_CanopyFront");
                frontCanopy.transform.SetParent(crownRig.transform, false);
                frontCanopy.transform.localPosition = new Vector3(0f, 4.10f, 0f);
                frontCanopy.transform.localScale = new Vector3(monumentScale, monumentScale, 1f);
                SpriteRenderer fSr = frontCanopy.AddComponent<SpriteRenderer>();
                fSr.sprite = canopySp;
                fSr.color = Color.white;
                fSr.sortingLayerName = "Props_High";
                fSr.sortingOrder = 4;

                // Drifting luminous ancient forest pollen & emerald motes floating down from the towering canopy
                Material addMatPollen = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: true);
                ParticleSystem pollenPs = Chapter2SceneBuilderHelper.CreateSafeParticleChild(
                    crownRig.transform, "PS_WorldTreeCanopyPollen", addMatPollen, "Props_High", 5);
                pollenPs.transform.localPosition = new Vector3(0f, 6.4f, 0f);
                var pm = pollenPs.main;
                pm.loop = true;
                pm.simulationSpace = ParticleSystemSimulationSpace.World;
                pm.maxParticles = 45;
                pm.startLifetime = new ParticleSystem.MinMaxCurve(3.4f, 5.8f);
                pm.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
                pm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
                pm.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.46f, 1.0f, 0.82f, 0.78f),
                    new Color(0.88f, 1.0f, 0.82f, 0.64f));
                var pem = pollenPs.emission;
                pem.enabled = true;
                pem.rateOverTime = 7.5f;
                var psh = pollenPs.shape;
                psh.enabled = true;
                psh.shapeType = ParticleSystemShapeType.Box;
                psh.scale = new Vector3(11.5f, 2.2f, 0.1f);
                var pvel = pollenPs.velocityOverLifetime;
                pvel.enabled = true;
                pvel.space = ParticleSystemSimulationSpace.World;
                pvel.x = new ParticleSystem.MinMaxCurve(-0.22f, 0.28f);
                pvel.y = new ParticleSystem.MinMaxCurve(-0.55f, -0.22f);
                pvel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                pvel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                pvel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
                pvel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                pvel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
                pvel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
                pvel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                pvel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
            }

            // Perspective-squashed, multi-layered swirling Boss Sanctuary Magic Circle!
            // CRITICAL: Parented directly under 'parent' (OUTSIDE gateRoot's Y_Sorted SortingGroup!) so GroundDetail
            // ALWAYS renders cleanly underneath Aren's feet and on top of WorldTree_HollowInterior (order 3)!
            if (_sprites.TryGetValue("vfx_magic_circle", out Sprite bossRingSp))
            {
                Material addMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: true);
                Color sigilColor = new Color(0.34f, 1.0f, 0.80f, 0.92f);

                GameObject sigilRoot = new GameObject("BossPortalSigil_Floor");
                sigilRoot.transform.SetParent(parent, false);
                sigilRoot.transform.position = AncientTreeGatePos + new Vector3(0f, 0.90f, 0f);

                GameObject holder = new GameObject("BossPortalSigilHolder");
                holder.transform.SetParent(sigilRoot.transform, false);
                holder.transform.localPosition = Vector3.zero;
                holder.transform.localScale = new Vector3(0.60f, 0.38f, 1f);

                // Layer 1: Soft radial jade floor glow disc beneath the rune circles
                SpriteRenderer auraSr = null;
                if (_sprites.TryGetValue("ch2_vfx_spore_orb", out Sprite auraSp))
                {
                    GameObject auraGo = new GameObject("BossPortalSigil_Aura");
                    auraGo.transform.SetParent(holder.transform, false);
                    auraGo.transform.localScale = new Vector3(2.15f, 2.15f, 1f);
                    auraSr = auraGo.AddComponent<SpriteRenderer>();
                    auraSr.sprite = auraSp;
                    if (addMat != null) auraSr.sharedMaterial = addMat;
                    auraSr.color = new Color(0.32f, 1.0f, 0.80f, 0.30f);
                    auraSr.sortingLayerName = "GroundDetail";
                    auraSr.sortingOrder = 6;
                }

                // Layer 2: Outer arcane rune circle (smooth counter-clockwise rotation)
                GameObject outerGo = new GameObject("BossPortalSigil_Outer");
                outerGo.transform.SetParent(holder.transform, false);
                outerGo.transform.localScale = Vector3.one;
                SpriteRenderer outerSr = outerGo.AddComponent<SpriteRenderer>();
                outerSr.sprite = bossRingSp;
                outerSr.color = sigilColor;
                outerSr.sortingLayerName = "GroundDetail";
                outerSr.sortingOrder = 7;

                // Layer 3: Inner counter-rotating druid sigil (clockwise luminous glow!)
                SpriteRenderer innerSr = null;
                if (_sprites.TryGetValue("ch2_portal_inner_sigil", out Sprite innerSp))
                {
                    GameObject innerGo = new GameObject("BossPortalSigil_Inner");
                    innerGo.transform.SetParent(holder.transform, false);
                    innerGo.transform.localScale = new Vector3(1.36f, 1.36f, 1f);
                    innerSr = innerGo.AddComponent<SpriteRenderer>();
                    innerSr.sprite = innerSp;
                    if (addMat != null) innerSr.sharedMaterial = addMat;
                    innerSr.color = new Color(0.56f, 1.0f, 0.86f, 0.72f);
                    innerSr.sortingLayerName = "GroundDetail";
                    innerSr.sortingOrder = 8;
                }

                // Layer 4: Concentric expanding energy wave ripple pulsing out from center
                SpriteRenderer rippleSr = null;
                if (_sprites.TryGetValue("ch2_vfx_spore_ring", out Sprite rippleSp))
                {
                    GameObject ripGo = new GameObject("BossPortalSigil_Ripple");
                    ripGo.transform.SetParent(holder.transform, false);
                    ripGo.transform.localScale = new Vector3(0.96f, 0.96f, 1f);
                    rippleSr = ripGo.AddComponent<SpriteRenderer>();
                    rippleSr.sprite = rippleSp;
                    if (addMat != null) rippleSr.sharedMaterial = addMat;
                    rippleSr.color = new Color(0.48f, 1.0f, 0.86f, 0.55f);
                    rippleSr.sortingLayerName = "GroundDetail";
                    rippleSr.sortingOrder = 9;
                }

                // Pulsing emerald-aqua floor Light2D reacting when Aren steps inside
                GameObject floorLightGo = new GameObject("BossPortalFloorLight2D");
                floorLightGo.transform.SetParent(sigilRoot.transform, false);
                Light2D floorLight = floorLightGo.AddComponent<Light2D>();
                floorLight.lightType = Light2D.LightType.Point;
                floorLight.color = new Color(0.34f, 1.0f, 0.80f, 1f);
                floorLight.intensity = 0.95f;
                floorLight.pointLightInnerRadius = 0.55f;
                floorLight.pointLightOuterRadius = 4.4f;

                // Swirling upward spirit-spark vortex on Props_Low (below Y_Sorted so sparks never obscure Aren's face!)
                ParticleSystem vortexPs = Chapter2SceneBuilderHelper.CreateSafeParticleChild(
                    sigilRoot.transform, "PS_BossPortalVortex", addMat, "Props_Low", 7);

                Chapter2PropAmbientFX sigilFx = sigilRoot.AddComponent<Chapter2PropAmbientFX>();
                sigilFx.Configure(Chapter2PropFxKind.BossSanctuarySigil, outerSr, innerSr, floorLight, vortexPs, sigilColor, 0.95f);
                sigilFx.ConfigureBossSigilExtras(auraSr, rippleSr);
            }

            // 2. Flaming Jade Spirit-Fire Braziers lining the Great Root Causeway & Pre-Boss Sanctuary Terrace!
            Transform braziers = Chapter2SceneBuilderHelper.CreateGroup(parent, "Sanctuary_Spirit_Braziers");
            Vector3[] brazierPos =
            {
                new Vector3(-24.8f,  -4.2f, 0f), // Bridge #1 West entry
                new Vector3(-24.8f,   0.4f, 0f),
                new Vector3( 11.4f,  -1.8f, 0f), // Great Root Causeway West bridgehead
                new Vector3( 11.4f,   3.6f, 0f),
                new Vector3( 24.8f,  -1.8f, 0f), // Great Root Causeway East bridgehead
                new Vector3( 24.8f,   3.6f, 0f),
                new Vector3( 30.4f,   8.6f, 0f), // Flanking Colossal Ancient World Tree Monument grand root approach!
                new Vector3( 42.6f,   8.6f, 0f)
            };
            for (int i = 0; i < brazierPos.Length; i++)
            {
                Chapter2SceneBuilderHelper.PlaceJadeBrazier(
                    braziers, $"CausewayJadeBrazier_{i + 1:00}", brazierPos[i], 0.92f, _sprites, _cleanPropLitMat, 0.76f, 4.8f);
            }

            // 3. Walk-through Ancient Druid Arch Ruins & Giant Arching Surface Roots (hollow center wide open for Aren!)
            Transform ruins = Chapter2SceneBuilderHelper.CreateGroup(parent, "Canyon_Ruins_And_ArchRoots");
            (string name, string sp, Vector3 pos, float scale)[] archProps =
            {
                ("DruidArch_LowerGorgeW", "ch2b_druid_arch_ruin",        new Vector3( -7.8f, -11.4f, 0f), 1.24f),
                ("DruidArch_LowerGorgeE", "ch2b_druid_arch_ruin",        new Vector3(  5.6f, -11.4f, 0f), 1.24f),
                ("GiantArchRoot_EntryN",  "ch2b_giant_fallen_arch_root", new Vector3(-34.2f,  -3.2f, 0f), 1.16f),
                ("GiantArchRoot_CenterN", "ch2b_giant_fallen_arch_root", new Vector3( -5.2f,   3.6f, 0f), 1.14f),
                ("GiantArchRoot_TerraceW","ch2b_giant_fallen_arch_root", new Vector3( 26.8f,  14.8f, 0f), 1.16f)
            };
            for (int i = 0; i < archProps.Length; i++)
            {
                var a = archProps[i];
                Chapter2SceneBuilderHelper.PlaceWalkthroughArchProp(ruins, a.name, a.sp, a.pos, a.scale, _sprites, _cleanPropLitMat);
            }

            // 4. Bioluminescent Sap Pools on Entry Ridge & Sanctuary Terrace + Ambient Chasm Depth Glow Lights
            Transform pools = Chapter2SceneBuilderHelper.CreateGroup(parent, "Canyon_Sap_Pools_And_ChasmGlow");
            Vector3[] poolPos =
            {
                new Vector3(-38.2f, -3.5f, 0f),
                new Vector3( 28.0f, -2.5f, 0f),
                new Vector3( 39.2f,  2.2f, 0f)
            };
            for (int i = 0; i < poolPos.Length; i++)
            {
                GameObject pool = PlaceGroundDetailSprite(pools, $"CanyonSapPool_{i + 1:00}", "ch2b_biolum_sap_pool",
                    poolPos[i], 1.12f, "GroundDetail", 3);
                if (pool != null)
                {
                    CapsuleCollider2D col = pool.AddComponent<CapsuleCollider2D>();
                    col.direction = CapsuleDirection2D.Horizontal;
                    col.size = new Vector2(2.35f, 1.32f);
                    GameObject lGo = new GameObject("PoolLight2D");
                    lGo.transform.SetParent(pool.transform, false);
                    Light2D pl = lGo.AddComponent<Light2D>();
                    pl.lightType = Light2D.LightType.Point;
                    pl.color = new Color(0.28f, 0.96f, 0.80f, 1f);
                    pl.intensity = 0.58f;
                    pl.pointLightInnerRadius = 0.6f;
                    pl.pointLightOuterRadius = 3.6f;
                }
            }

            // Subtle subterranean abyss glow beacons deep inside the Void Chasm below bridges for dramatic vertical depth!
            Vector3[] chasmGlowPos =
            {
                new Vector3(-19.5f,  -8.5f, 0f),
                new Vector3(  0.0f,   4.2f, 0f),
                new Vector3(  0.0f,  15.2f, 0f),
                new Vector3( 18.0f,  -6.0f, 0f),
                new Vector3( 18.0f,   8.0f, 0f)
            };
            for (int i = 0; i < chasmGlowPos.Length; i++)
            {
                GameObject cg = new GameObject($"ChasmAbyssGlow_{i + 1:00}");
                cg.transform.SetParent(pools, false);
                cg.transform.position = chasmGlowPos[i];
                Light2D cl = cg.AddComponent<Light2D>();
                cl.lightType = Light2D.LightType.Point;
                cl.color = (i % 2 == 0) ? new Color(0.56f, 0.28f, 0.96f, 1f) : new Color(0.22f, 0.88f, 0.76f, 1f);
                cl.intensity = 0.62f;
                cl.pointLightInnerRadius = 1.2f;
                cl.pointLightOuterRadius = 6.2f;
            }

            // 5. Whispering Lantern Posts & Rune Obelisks along key junctions
            Transform lanterns = Chapter2SceneBuilderHelper.CreateGroup(parent, "Canyon_Lanterns_And_Obelisks");
            Vector3[] lanternPos =
            {
                new Vector3(-35.2f, -12.4f, 0f),
                new Vector3(-12.8f,   2.2f, 0f),
                new Vector3( -3.6f,  -2.8f, 0f),
                new Vector3(  6.2f,   3.6f, 0f),
                new Vector3( -5.2f, -16.2f, 0f),
                new Vector3(  3.4f, -16.2f, 0f),
                new Vector3( 33.6f,   3.6f, 0f)
            };
            for (int i = 0; i < lanternPos.Length; i++)
            {
                GameObject lObj = PlaceStandingProp(lanterns, $"CanyonLantern_{i + 1:00}", "ch2_whispering_lantern",
                    lanternPos[i], 1.12f, Color.white, true, new Vector2(0.40f, 0.26f), new Vector2(0f, 0.14f), false);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    lObj, Chapter2PropFxKind.WhisperingLantern,
                    new Color(0.34f, 0.98f, 0.80f, 1f), 0.70f, 4.5f, new Vector3(0.24f, 1.25f, 0f), additiveParticles: true);
            }

            (string name, string sp, Vector3 pos)[] obelisks =
            {
                ("Obelisk_2C_TerraceW", "obelisk_1c_rune_a", new Vector3(27.6f, 11.4f, 0f)),
                ("Obelisk_2C_TerraceE", "obelisk_1c_rune_b", new Vector3(43.8f, 11.4f, 0f)),
                ("Obelisk_2C_GorgeW",   "obelisk_1c_rune_a", new Vector3(-4.2f,-12.2f, 0f)),
                ("Obelisk_2C_GorgeE",   "obelisk_1c_rune_b", new Vector3( 2.2f,-12.2f, 0f))
            };
            for (int i = 0; i < obelisks.Length; i++)
            {
                var o = obelisks[i];
                GameObject oObj = PlaceStandingProp(lanterns, o.name, o.sp, o.pos, 1.18f, new Color(0.74f, 0.88f, 0.88f, 1f),
                    true, new Vector2(0.56f, 0.30f), new Vector2(0f, 0.16f), false);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    oObj, Chapter2PropFxKind.RuneTabletOrObelisk,
                    new Color(0.38f, 0.98f, 0.80f, 1f), 0.40f, 3.2f, new Vector3(0f, 0.84f, 0f), additiveParticles: true);
            }
        }

        #endregion

        #region 03_Nature_And_Forest (Canyon Rim Towering Forest + Strictly Inside Landmasses!)

        private static int BuildCanyonForestAndLandmarks(Transform parent)
        {
            System.Random rng = new System.Random(20260301);
            Transform trees = Chapter2SceneBuilderHelper.CreateGroup(parent, "Canyon_Ancient_Trees");
            Transform landmarks = Chapter2SceneBuilderHelper.CreateGroup(parent, "Canyon_Stumps_Logs_Shrooms");
            Transform groundDetails = Chapter2SceneBuilderHelper.CreateGroup(parent, "Canyon_Ground_Details");

            string[] canyonTreePool =
            {
                "ch2_tree_ancient_willow",
                "ch2_tree_tall_pine",
                "ch2_tree_tall_pine",
                "ch2_tree_twisted_birch",
                "ch2_tree_blighted_gnarled",
                "ch2_tree_medium_oak",
                "tree_1c_void_pine_3x3",
                "tree_1c_dead_gnarled_2x3"
            };

            List<Vector2> placedTrunks = new List<Vector2>(200);
            int treeCount = 0;

            Vector2[] keepClear =
            {
                (Vector2)PortalToMap2BPos,
                (Vector2)SpawnFromMap2BPos,
                (Vector2)RootMonolithPos,
                (Vector2)PreBossCampfirePos,
                (Vector2)Merchant2CPos,
                (Vector2)Merchant2CWagonPos,
                (Vector2)AncientTreeGatePos,
                (Vector2)PortalToMap2DPos,
                new Vector2(-38.2f, -3.5f),
                new Vector2( 28.0f, -2.5f),
                new Vector2( 39.2f,  2.2f),
                // Keep all 5 walk-through hollow arches clear of blocking trees/bushes
                new Vector2( -7.8f, -11.4f),
                new Vector2(  5.6f, -11.4f),
                new Vector2(-34.2f,  -3.2f),
                new Vector2( -5.2f,   3.6f),
                new Vector2( 26.8f,  14.8f)
            };

            bool IsClearForCanyonTree(Vector2 p, float minSpacing)
            {
                int gx = Mathf.RoundToInt(p.x);
                int gy = Mathf.RoundToInt(p.y);
                if (!IsLandCell(gx, gy)) return false;
                if (GetHillSouthCliffRow(gx, gy) >= 0) return false;

                // Keep trees strictly 1+ tile inward from chasm drop-offs AND hill cliff rims!
                if (!IsLandCell(gx - 1, gy) || !IsLandCell(gx + 1, gy) || !IsLandCell(gx, gy - 1) || !IsLandCell(gx, gy + 1))
                    return false;
                if (IsHillTopCell(gx, gy))
                {
                    if (!IsHillTopCell(gx - 1, gy) || !IsHillTopCell(gx + 1, gy)
                        || !IsHillTopCell(gx, gy - 1) || !IsHillTopCell(gx, gy + 1))
                        return false;
                }

                if (IsRoadCell(gx, gy) || IsRoadCell(gx - 1, gy) || IsRoadCell(gx + 1, gy) || IsRoadCell(gx, gy - 1))
                    return false;

                for (int i = 0; i < keepClear.Length; i++)
                    if (Vector2.Distance(p, keepClear[i]) < (i == 4 ? 8.2f : 3.6f)) return false;

                for (int b = 0; b < BriarStrips.Length; b++)
                    if (Vector2.Distance(p, (Vector2)BriarStrips[b].Center) < 2.8f) return false;

                for (int i = 0; i < placedTrunks.Count; i++)
                    if (Vector2.Distance(p, placedTrunks[i]) < minSpacing) return false;

                return true;
            }

            // Plant dense varied-size ancient forest framing all canyon islands & outer backdrop hills
            for (int gy = MinY + 2; gy <= MaxY - 2; gy += 3)
            {
                for (int gx = MinX + 2; gx <= MaxX - 2; gx += 3)
                {
                    Vector2 p = new Vector2(
                        gx + 0.5f + (float)(rng.NextDouble() - 0.5) * 2.0f,
                        gy + 0.5f + (float)(rng.NextDouble() - 0.5) * 2.0f);

                    if (!IsClearForCanyonTree(p, 2.35f)) continue;
                    if (rng.NextDouble() > 0.78) continue;

                    string sp = canyonTreePool[rng.Next(canyonTreePool.Length)];
                    float sc = sp == "ch2_tree_ancient_willow"
                        ? 0.90f + (float)rng.NextDouble() * 0.36f
                        : (sp == "ch2_tree_tall_pine" ? 0.86f + (float)rng.NextDouble() * 0.42f : 0.80f + (float)rng.NextDouble() * 0.42f);

                    float tone = 0.84f + (float)rng.NextDouble() * 0.14f;
                    Color tint = sp.StartsWith("ch2_", StringComparison.Ordinal)
                        ? new Color(tone * 0.94f, Mathf.Min(1f, tone + 0.04f), Mathf.Min(1f, tone + 0.06f), 1f)
                        : new Color(0.80f * tone, 0.92f * tone, 0.94f * tone, 1f);

                    bool onHill = IsHillTopCell(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
                    float colW = (sp == "ch2_tree_ancient_willow" ? 0.90f : 0.64f) * sc;
                    float colH = 0.38f * sc;

                    PlaceStandingProp(trees, $"CanyonTree_{treeCount++:000}_{sp}", sp, p, sc, tint,
                        !onHill, new Vector2(colW, colH), new Vector2(0f, 0.20f), sway: true);
                    placedTrunks.Add(p);
                }
            }

            // Undergrowth saplings, woodland bushes & dark ferns
            int underIdx = 0;
            for (int gy = MinY + 2; gy <= MaxY - 2; gy += 3)
            {
                for (int gx = MinX + 2; gx <= MaxX - 2; gx += 3)
                {
                    if (rng.NextDouble() > 0.44) continue;
                    Vector2 p = new Vector2(gx + (float)(rng.NextDouble() - 0.5) * 1.8f, gy + (float)(rng.NextDouble() - 0.5) * 1.8f);
                    int ix = Mathf.RoundToInt(p.x);
                    int iy = Mathf.RoundToInt(p.y);
                    if (!IsLandCell(ix, iy) || IsAnyHillOrCliffCell(ix, iy) || IsRoadCell(ix, iy)) continue;
                    if (!IsLandCell(ix - 1, iy) || !IsLandCell(ix + 1, iy) || !IsLandCell(ix, iy - 1) || !IsLandCell(ix, iy + 1)) continue;

                    bool near = false;
                    for (int i = 0; i < keepClear.Length; i++)
                        if (Vector2.Distance(p, keepClear[i]) < 3.4f) { near = true; break; }
                    if (near) continue;

                    int roll = rng.Next(4);
                    string sp = roll == 0 ? "ch2_tree_sapling" : (roll == 1 ? "ch2_woodland_bush_a" : (roll == 2 ? "ch2_woodland_bush_b" : "ch2_fern_dark"));
                    float sc = roll == 0 ? (0.76f + (float)rng.NextDouble() * 0.34f) : (0.84f + (float)rng.NextDouble() * 0.32f);
                    PlaceStandingProp(trees, $"CanyonFloor_{underIdx++:000}_{sp}", sp, p, sc, Color.white, false, Vector2.zero, Vector2.zero, sway: true);
                }
            }

            // Curated Hollow Stumps & Glowing Bioluminescent Spore Mushrooms
            Vector3[] stumps = { new Vector3(-28.4f, -13.2f, 0f), new Vector3(-1.4f, 1.8f, 0f), new Vector3(27.2f, 9.2f, 0f) };
            for (int i = 0; i < stumps.Length; i++)
            {
                GameObject st = PlaceStandingProp(landmarks, $"CanyonHollowStump_{i + 1:00}", "ch2_hollow_stump",
                    stumps[i], 1.12f, Color.white, true, new Vector2(1.12f, 0.52f), new Vector2(0f, 0.25f), false);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    st, Chapter2PropFxKind.HollowStump, new Color(0.32f, 0.94f, 0.80f, 1f), 0.38f, 2.8f, new Vector3(0f, 0.76f, 0f), false);
            }

            (Vector3 pos, bool varB)[] shrooms =
            {
                (new Vector3(-39.0f, -13.4f, 0f), true),
                (new Vector3(-26.8f,  -6.4f, 0f), false),
                (new Vector3(-12.2f,  -3.2f, 0f), true),
                (new Vector3( -5.2f,  -3.6f, 0f), false),
                (new Vector3(-11.2f,  11.6f, 0f), true),
                (new Vector3( 10.8f,  11.6f, 0f), false),
                (new Vector3( -3.4f, -15.6f, 0f), true),
                (new Vector3(  1.6f, -15.8f, 0f), false),
                (new Vector3( 28.4f,   6.2f, 0f), true),
                (new Vector3( 39.6f,   7.4f, 0f), false),
                (new Vector3( 31.2f,   6.8f, 0f), true)
            };
            for (int i = 0; i < shrooms.Length; i++)
            {
                var sh = shrooms[i];
                GameObject shObj = PlaceStandingProp(landmarks, $"CanyonShrooms_{i + 1:00}",
                    sh.varB ? "ch2_spore_shrooms_b" : "ch2_spore_shrooms_a", sh.pos, 1.04f, Color.white, false, Vector2.zero, Vector2.zero, false);
                Color glow = sh.varB ? new Color(0.32f, 0.98f, 0.80f, 1f) : new Color(0.78f, 0.42f, 1.0f, 1f);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    shObj, Chapter2PropFxKind.SporeMushroom, glow, 0.32f, 2.3f, new Vector3(0f, 0.34f, 0f), true);
            }

            Vector3[] creepingRoots =
            {
                new Vector3(-25.2f, -2.5f, 0f), new Vector3(-14.2f, -2.5f, 0f),
                new Vector3( 11.4f,  1.0f, 0f), new Vector3( 25.2f,  1.0f, 0f),
                new Vector3( 32.0f,  4.8f, 0f), new Vector3( 40.6f,  5.6f, 0f)
            };
            for (int i = 0; i < creepingRoots.Length; i++)
                PlaceGroundDetailSprite(groundDetails, $"CanyonRoots_{i + 1:00}", "ch2_corrupted_roots_floor", creepingRoots[i], 1.0f, "GroundDetail", 3);

            return treeCount;
        }

        #endregion

        #region 04_CombatYard_Props (7 Cascading VoidSporeGeysers, 4 Roll-Over Briars & RootSealMonolith)

        private static void BuildGeysersBriarsAndMonolith(Transform parent)
        {
            // 1. Seven Cascading Rhythmic VoidSporeGeysers across the bridges & gauntlet!
            GameObject geyserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.VoidSporeGeyserPrefabPath);
            Transform geysersGrp = Chapter2SceneBuilderHelper.CreateGroup(parent, "Void_Spore_Geysers");
            if (geyserPrefab != null)
            {
                (string name, Vector3 pos, float phase)[] geysers =
                {
                    // Bridge #1 single rhythmic geyser teaching the mechanic cleanly right away!
                    ("Geyser_Bridge1_Mid",    new Vector3(-17.2f,  -2.5f, 0f), 0.4f),
                    // Upper Suspended Root Bridge — 3 cascading wave geysers (skill/roll gauntlet!)
                    ("Geyser_UpperBridge_1",  new Vector3( -4.2f,  10.5f, 0f), 0.0f),
                    ("Geyser_UpperBridge_2",  new Vector3(  2.6f,  10.5f, 0f), 0.9f),
                    ("Geyser_UpperBridge_3",  new Vector3(  5.4f,  10.5f, 0f), 1.8f),
                    // Lower Gorge flanking geyser
                    ("Geyser_LowerGorge_E",   new Vector3(  3.8f, -13.6f, 0f), 0.6f),
                    // Great Root Causeway — 2 synchronized alternating geysers before Sanctuary Terrace!
                    ("Geyser_Causeway_West",  new Vector3( 15.2f,   1.0f, 0f), 0.0f),
                    ("Geyser_Causeway_East",  new Vector3( 21.0f,   1.0f, 0f), 1.2f)
                };
                for (int i = 0; i < geysers.Length; i++)
                {
                    GameObject gInst = PrefabUtility.InstantiatePrefab(geyserPrefab, geysersGrp) as GameObject;
                    if (gInst == null) continue;
                    gInst.name = geysers[i].name;
                    gInst.transform.position = geysers[i].pos;
                    VoidSporeGeyser comp = gInst.GetComponent<VoidSporeGeyser>();
                    if (comp != null) comp.ConfigureTiming(geysers[i].phase, idle: 2.25f, telegraph: 1.05f, erupt: 0.48f, dmg: 14);
                }
            }

            // 2. Four Full-Width Roll-Over Poison Briar Strips across bridges & gorge choke!
            GameObject thornPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.PoisonThornPrefabPath);
            Transform briarsGrp = Chapter2SceneBuilderHelper.CreateGroup(parent, "Poison_Thorn_Barricades");
            _sprites.TryGetValue("ch2_poison_thorn_b", out Sprite variantBSp);

            if (thornPrefab != null)
            {
                for (int b = 0; b < BriarStrips.Length; b++)
                {
                    var spec = BriarStrips[b];
                    Transform stripGrp = Chapter2SceneBuilderHelper.CreateGroup(briarsGrp, $"Briar_{spec.Name}");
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
                        inst.name = $"{spec.Name}_{p + 1}";
                        inst.transform.position = pos;

                        BoxCollider2D box = inst.GetComponent<BoxCollider2D>();
                        if (box != null)
                            box.size = spec.HorizontalStrip ? new Vector2(1.48f, 0.54f) : new Vector2(0.54f, 1.48f);

                        if (((b + p) % 2 == 1) && variantBSp != null)
                        {
                            Transform vis = inst.transform.Find("ThornVisual");
                            SpriteRenderer sr = vis != null ? vis.GetComponent<SpriteRenderer>() : null;
                            if (sr != null) sr.sprite = variantBSp;
                        }
                    }

                    if (spec.AddFlankRocks)
                    {
                        float edgeSpan = (spec.PatchCount * 0.5f * spacing) + 0.52f;
                        Vector3 flankA = spec.HorizontalStrip ? spec.Center + new Vector3(-edgeSpan, 0.08f, 0f) : spec.Center + new Vector3(0f, -edgeSpan, 0f);
                        Vector3 flankB = spec.HorizontalStrip ? spec.Center + new Vector3( edgeSpan, 0.08f, 0f) : spec.Center + new Vector3(0f,  edgeSpan, 0f);
                        PlaceStandingProp(stripGrp, $"{spec.Name}_RockA", "boulder_1c_slate_lg_64", flankA, 1.18f, new Color(0.74f, 0.88f, 0.86f, 1f), true, new Vector2(1.08f, 0.72f), new Vector2(0f, 0.30f), false);
                        PlaceStandingProp(stripGrp, $"{spec.Name}_RockB", "boulder_1c_slate_lg_64", flankB, 1.18f, new Color(0.74f, 0.88f, 0.86f, 1f), true, new Vector2(1.08f, 0.72f), new Vector2(0f, 0.30f), false);
                    }
                }
            }

            // 3. Lower Gorge Lore & Blessing Shrine ("Bia Cổ Truyền Thuyết Ấn Rễ")
            GameObject monoObj = PlaceStandingProp(parent, "RootSeal_Lore_Monolith_2C", "ch2c_root_seal_monolith",
                RootMonolithPos, 1.15f, Color.white, true, new Vector2(1.20f, 0.58f), new Vector2(0f, 0.28f), false);
            if (monoObj != null)
            {
                monoObj.AddComponent<RootSealMonolith>();
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    monoObj, Chapter2PropFxKind.RuneTabletOrObelisk,
                    new Color(0.36f, 0.98f, 0.80f, 1f), 0.76f, 4.8f, new Vector3(0f, 1.25f, 0f), additiveParticles: true);
            }
        }

        #endregion

        #region 05_Canopy_And_Shadows & 06_Atmosphere_And_VoidFog (Wind Sway + Fake 2.5D Canyon Depth!)

        private static int BuildShadowsSwayAnd25DAtmosphere(
            Transform shadowsGroup,
            Transform atmosphereGroup,
            params Transform[] propRoots)
        {
            MapShadowController shadowCtrl = Chapter2SceneBuilderHelper.BuildChapter2ShadowController(
                shadowsGroup, "Chapter2_2C", out MapShadowPreset preset2C);
            MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, preset2C);

            // Strip unwanted shadows from geyser vents/plumes, sap pools, warning rings, portals & ground roots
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
                        || goName.Contains("WorldTree_GroundRoots")
                        || goName.Contains("WorldTree_HollowInterior")
                        || goName.Contains("WorldTree_Canopy")
                        || goName.Contains("Halo")
                        || goName.Contains("GeyserVent")
                        || goName.Contains("EruptionPlume")
                        || goName.Contains("WaystoneDais")
                        || goName.Contains("Sigil")
                        || goName.Contains("CanyonSapPool")
                        || spName.Contains("biolum_sap_pool")
                        || spName.Contains("void_geyser")
                        || spName.Contains("roots_floor")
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

            // Atmospheric subterranean canyon canopy shadows + rich twilight mist shader (92x48!)
            if (_sprites.TryGetValue("fx_white_4x4", out Sprite whiteSp))
            {
                Material atmoMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                    "Mat_Ch2_WhisperingAtmosphere_Map2C", "ThungLungVanMoc/2D/Chapter2_WhisperingAtmosphere");
                if (atmoMat != null)
                {
                    atmoMat.SetColor("_CanopyShadowTint", new Color(0.38f, 0.52f, 0.64f, 1f));
                    atmoMat.SetColor("_MistTint", new Color(0.64f, 0.40f, 0.88f, 1f));
                    atmoMat.SetFloat("_CanopyOpacity", 0.28f);
                    atmoMat.SetFloat("_MistOpacity", 0.24f);
                    atmoMat.SetFloat("_NoiseScale", 0.064f);
                    atmoMat.SetVector("_DriftSpeed", new Vector4(0.22f, 0.05f, 0f, 0f));
                    atmoMat.SetFloat("_EdgeShade", 0.28f);
                    atmoMat.SetVector("_MapHalfSize", new Vector4(45.0f, 23.0f, 0f, 0f));
                    atmoMat.SetVector("_ClearAnchorA", new Vector4(PreBossCampfirePos.x, PreBossCampfirePos.y, 0f, 0f));
                    atmoMat.SetVector("_ClearAnchorB", new Vector4(AncientTreeGatePos.x, AncientTreeGatePos.y, 0f, 0f));
                    EditorUtility.SetDirty(atmoMat);

                    GameObject mistObj = new GameObject("Map2C_CanopyAndMist_Overlay");
                    mistObj.transform.SetParent(atmosphereGroup, false);
                    mistObj.transform.position = Vector3.zero;
                    mistObj.transform.localScale = new Vector3(96f, 52f, 1f);
                    SpriteRenderer msr = mistObj.AddComponent<SpriteRenderer>();
                    msr.sprite = whiteSp;
                    msr.sharedMaterial = atmoMat;
                    msr.color = Color.white;
                    msr.sortingLayerName = "Canopy";
                    msr.sortingOrder = 6;
                }
            }

            // Fake 2.5D Forest Depth: 4 corner parallax overhanging canopy boughs + 10 silky diagonal god-rays!
            GameObject depthObj = new GameObject("Chapter2_Pseudo25D_Depth");
            depthObj.transform.SetParent(atmosphereGroup, false);
            Chapter2Pseudo25DDepth depth = depthObj.AddComponent<Chapter2Pseudo25DDepth>();
            _sprites.TryGetValue("ch2_fg_canopy_bough_l", out Sprite boughL);
            _sprites.TryGetValue("ch2_fg_canopy_bough_r", out Sprite boughR);
            _sprites.TryGetValue("ch2_vfx_light_shaft", out Sprite shaftSp);
            Vector3[] shaftPositions =
            {
                new Vector3(-37.0f, -9.0f, 0f),
                new Vector3(-19.5f, -2.0f, 0f),
                new Vector3( -8.5f,  0.5f, 0f),
                new Vector3(  0.0f, 11.2f, 0f),
                new Vector3( -1.0f,-13.0f, 0f),
                new Vector3(  8.5f,  1.5f, 0f),
                new Vector3( 18.0f,  2.0f, 0f),
                new Vector3( 31.2f,  7.2f, 0f),
                new Vector3( 36.5f, 13.0f, 0f),
                new Vector3( 38.5f,  3.5f, 0f)
            };
            depth.Configure(boughL, boughR, shaftSp, shaftPositions);

            Material alphaMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: false);
            Material addMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: true);

            GameObject fxHost = new GameObject("Chapter2_Forest_AtmosphereFX");
            fxHost.transform.SetParent(atmosphereGroup, false);
            ParticleSystem psMist = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_VoidMistDrifts", alphaMat, "AtmosphereFX", 6);
            ParticleSystem psSpores = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_CorruptedSpores", addMat, "AtmosphereFX", 8);
            ParticleSystem psLeaves = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_WitheredLeaves", alphaMat, "AtmosphereFX", 9);

            Chapter2ForestAtmosphereFX fx = fxHost.AddComponent<Chapter2ForestAtmosphereFX>();
            fx.Configure(psMist, psSpores, psLeaves, new Vector2(84f, 42f));

            return swayCount;
        }

        #endregion

        #region 07_Interactables_And_Spawns (Pre-Boss Campfire 2C, Portals 2B <-> 2C -> 2D & Elite Spawner)

        private static void BuildInteractablesSpawnsAndElites(Transform parent)
        {
            Transform spawns = Chapter2SceneBuilderHelper.CreateGroup(parent, "Player_Spawns");
            Chapter2SceneBuilderHelper.CreateMarker(spawns, Chapter2Constants.SpawnFromMap2B, SpawnFromMap2BPos);
            Chapter2SceneBuilderHelper.CreateMarker(spawns, Chapter2Constants.SpawnFromMap2D, SpawnFromMap2DPos);

            // 1. Pre-Boss Campfire Checkpoint (cp_map2c_preboss — respawns Aren here if defeated in Map 2D Boss Arena!)
            Chapter2SceneBuilderHelper.PlaceCampfireCheckpoint(
                parent,
                spawns,
                CheckpointManager.PreBossCh2CheckpointId,
                "Cửa Lõi Cổ Thụ",
                Chapter2Constants.SceneMap2C,
                Chapter2Constants.SpawnCheckpointMap2C,
                PreBossCampfirePos,
                isPreBoss: true);

            // 1b. Chapter 2 Wandering Merchant ("Lão Du Thương Mộc Hiên") pre-boss supply outpost!
            Chapter2SceneBuilderHelper.PlaceWanderingMerchantOutpost(
                parent,
                Merchant2CPos,
                Merchant2CWagonPos,
                _sprites,
                _cleanPropLitMat,
                isMap2CForwardOutpost: true);

            // 2. Western Threshold Intro Trigger (completes Quest Objective 4/5!)
            Transform triggers = Chapter2SceneBuilderHelper.CreateGroup(parent, "Story_Triggers");
            GameObject introObj = new GameObject("Trigger_RootSanctuary_Intro");
            introObj.transform.SetParent(triggers, false);
            introObj.transform.position = IntroTriggerPos;
            BoxCollider2D introCol = introObj.AddComponent<BoxCollider2D>();
            introCol.isTrigger = true;
            introCol.size = new Vector2(2.4f, 12.0f);
            introObj.AddComponent<RootSanctuaryIntroTrigger>();

            // 3. Portals: Map 2B <-> Map 2C -> Map 2D (Boss Arena inside Colossal Ancient World Tree Gateway!)
            Transform portals = Chapter2SceneBuilderHelper.CreateGroup(parent, "Scene_Portals");

            Chapter2SceneBuilderHelper.PlaceChapter2Portal(
                portals,
                "Portal_To_Map2B",
                PortalToMap2BPos,
                new Vector2(2.4f, 2.4f),
                targetScene: Chapter2Constants.SceneMap2B,
                targetSpawnMarker: Chapter2Constants.SpawnFromMap2C,
                requireInteract: true,
                promptLabel: "[E] Quay lại Rừng Sâu Thì Thầm (Map 2B)",
                placeholderMessage: "Không tìm thấy scene Map2B_DeepWhisperingWoods!",
                sprites: _sprites,
                addWaystoneDais: true,
                glowColor: new Color(0.68f, 0.52f, 0.98f, 0.86f));

            // Portal_To_Map2D sits cleanly inside the glowing archway of the Colossal Ancient Tree Gateway (no extra stone dais needed!)
            Chapter2SceneBuilderHelper.PlaceChapter2Portal(
                portals,
                "Portal_To_Map2D",
                PortalToMap2DPos,
                new Vector2(2.2f, 1.8f),
                targetScene: Chapter2Constants.SceneMap2D,
                targetSpawnMarker: Chapter2Constants.SpawnFromMap2C,
                requireInteract: true,
                promptLabel: "[E] Tiến vào Thánh Địa Cổ Thụ — Đối đầu Hộ Vệ Cổ Thụ (Map 2D)",
                placeholderMessage: "Thánh Địa Cổ Thụ (Map 2D — Boss Hộ Vệ Cổ Thụ) chưa được dựng trong bản hiện tại — hãy lưu ở Lửa Trại Cửa Lõi Cổ Thụ trước khi bước vào!",
                sprites: _sprites,
                addWaystoneDais: false,
                glowColor: new Color(0.34f, 1.0f, 0.78f, 0.94f));

            // 4. Elite Chapter 2 Forest Monster Spawner (BrambleStalker & SporeWraith — elite Map 2C tier!)
            GameObject stalkerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.EnemyBrambleStalkerPrefabPath);
            GameObject wraithPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.EnemySporeWraithPrefabPath);

            GameObject spawnerObj = new GameObject("Random_Enemy_Spawner_Map2C");
            spawnerObj.transform.SetParent(parent, false);
            RandomEnemySpawner spawner = spawnerObj.AddComponent<RandomEnemySpawner>();
            spawner.ConfigureForMap2C(stalkerPrefab, wraithPrefab);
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
                Debug.LogWarning($"[BuildMap2CEditor] Missing sprite '{spriteName}' for {name}");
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
