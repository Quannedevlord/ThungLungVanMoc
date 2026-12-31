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
    /// Unity 6.3 LTS Scene Builder for Expanded Dense-Forest Map 2A ("Rừng Thì Thầm — Rìa Rừng"):
    /// - Expanded 72 x 56 explorable woodland (X = -36..35, Y = -28..27) with towering multi-species forest canopy (170+ trees, random scale 0.78..1.36).
    /// - Complete 4-Sided 3/4 Raised Forest Hills (North ridge, West/East rock embankments, 2-row South cliffs &amp; all 4 rounded corners).
    /// - Zero-gap ForestSealGate anchored tightly into twin North Gorge hills (with flanking mossy boulders &amp; roots).
    /// - Dedicated Chapter 2 Wind-Sway shader (Chapter2_WhisperingFoliageSway) applied post-shadow so EVERY tree &amp; bush sways cleanly!
    /// - Fake 2.5D Forest Depth (Chapter2Pseudo25DDepth overhanging parallax boughs + volumetric light shafts + Chapter2_WhisperingAtmosphere).
    /// - Full-width Roll-Over PoisonThornHazard briar barricades spanning narrow boulder-flanked trail throats to reward Dodge Roll [Space] &amp; Nhảy Chém!
    /// - Brand-new Chapter 2 forest monsters (Enemy_BrambleStalker &amp; Enemy_SporeWraith) with custom animations &amp; skill VFX!
    /// </summary>
    public static class BuildMap2AEditor
    {
        public const string ScenePath = "Assets/Scenes/Map2A_WhisperingOutskirts.unity";
        private const string Map1DScenePath = "Assets/Scenes/Map1D_BossArena.unity";
        private const string SrcTiles1C = "Assets/Tilemaps/MocKheTempleGate64";
        private const string SrcTiles1B = "Assets/Tilemaps/MocKheSwordGlade64";
        private const string SrcTiles1A = "Assets/Tilemaps/MocKheVillage64";

        // Expanded 72 x 56 sprawling forest world (1 tile = 1 world unit at 64 PPU)
        private const int MinX = -36;
        private const int MaxX = 35;
        private const int MinY = -28;
        private const int MaxY = 27;

        // Asymmetric landmarks across the sprawling 72x56 forest
        private static readonly Vector3 PortalToMap1DPos  = new Vector3(-1.5f, -22.8f, 0f);
        private static readonly Vector3 SpawnFromMap1DPos = new Vector3(-1.0f, -19.6f, 0f);
        private static readonly Vector3 CampfirePos       = new Vector3(-6.8f, -18.2f, 0f);
        private static readonly Vector3 Merchant2APos     = new Vector3(-4.5f, -16.8f, 0f);
        private static readonly Vector3 Merchant2AWagonPos= new Vector3(-4.5f, -15.3f, 0f);
        private static readonly Vector3 IntroTriggerPos   = new Vector3( 0.4f, -13.2f, 0f);
        private static readonly Vector3 SealGatePos       = new Vector3( 0.95f, 14.85f, 0f);
        private static readonly Vector3 PortalToMap2BPos  = new Vector3( 0.5f,  22.2f, 0f);

        private static readonly Vector3 CrystalWestPos    = new Vector3(-25.8f,  8.6f, 0f);
        private static readonly Vector3 CrystalEastPos    = new Vector3( 25.6f, 12.2f, 0f);

        // Full-width Roll-Over Poison Briar Barricades spanning narrow boulder-flanked trail throats!
        // (Narrow ~0.56u crossing depth so Aren's ~1.85u Dodge Roll [Space] or Nhảy Chém vaults cleanly across!)
        private struct ThornBarricadeSpec
        {
            public string Name;
            public Vector3 Center;
            public bool HorizontalStrip; // true = blocks North-South trail; false = blocks East-West trail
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
            // Branch 1 (West Bramble Hollow): 2 narrow boulder-framed Roll-Over briar crossings!
            new ThornBarricadeSpec("WestThroat_1", new Vector3(-13.6f, -1.2f, 0f), horiz: false, count: 2),
            new ThornBarricadeSpec("WestThroat_2", new Vector3(-20.4f,  4.2f, 0f), horiz: true,  count: 2),
            // Branch 2 (East Overgrown Ruin): 2 narrow boulder-framed Roll-Over briar crossings!
            new ThornBarricadeSpec("EastThroat_1", new Vector3( 14.0f,  3.6f, 0f), horiz: false, count: 2),
            new ThornBarricadeSpec("EastThroat_2", new Vector3( 20.6f,  8.4f, 0f), horiz: true,  count: 2),
            // Branch 3 (SE Spore Ravine): 1 Roll-Over briar crossing guarding ravine entrance!
            new ThornBarricadeSpec("SEThroat_1",   new Vector3( 11.4f,-12.6f, 0f), horiz: false, count: 2)
        };

        private static Dictionary<string, Sprite> _sprites;
        private static Material _ch2FoliageSwayMat;
        private static Material _cleanPropLitMat;
        private static bool[,] _roadMask;
        private static bool[,] _hillTopMask;
        private static bool[,] _walkableClearingMask;

        [MenuItem("ThungLungVanMoc/Chapter 2/1. Build Map 2A (Whispering Outskirts)", priority = 20)]
        public static void BuildMap2A()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 2A (Whispering Outskirts)", "Slicing 4-sided hill, trees, 2 new monsters & VFX sheets...", 0.12f);
                Chapter2SceneBuilderHelper.EnsureAllChapter2Folders();
                _sprites = Chapter2SceneBuilderHelper.LoadReadOnlySpriteLibrary();
                Chapter2SceneBuilderHelper.EnsureChapter2GameplayPrefabs(_sprites);

                PrepareChapter2Materials();
                ComputeExpandedOrganicMasks();

                EditorUtility.DisplayProgressBar("Build Map 2A (Whispering Outskirts)", "Creating expanded 72x56 forest scaffold & twilight lighting...", 0.22f);
                Chapter2SceneBuilderHelper.SceneScaffold sc = Chapter2SceneBuilderHelper.CreateChapter2SceneScaffold(
                    cameraMinBounds: new Vector2(-33.5f, -26.0f),
                    cameraMaxBounds: new Vector2( 32.5f,  25.5f),
                    backgroundColor: new Color(16f / 255f, 26f / 255f, 30f / 255f, 1f),
                    globalLightColor: new Color(192f / 255f, 222f / 255f, 214f / 255f, 1f),
                    globalLightIntensity: 0.94f,
                    defaultPlayerSpawn: SpawnFromMap1DPos);

                EditorUtility.DisplayProgressBar("Build Map 2A (Whispering Outskirts)", "Painting 72x56 forest floor, winding trails & 4-sided raised hills...", 0.38f);
                BuildTilemapsAnd4SidedHills(sc.Grp01Grid.transform);

                EditorUtility.DisplayProgressBar("Build Map 2A (Whispering Outskirts)", "Anchoring zero-gap Forest Seal Gate, Crystal Shrines & Lanterns...", 0.52f);
                BuildStructuresAndLandmarks(sc.Grp02Structures.transform);

                EditorUtility.DisplayProgressBar("Build Map 2A (Whispering Outskirts)", "Planting dense towering Whispering Forest (170+ random-sized trees)...", 0.68f);
                int treeCount = BuildDenseWhisperingForest(sc.Grp03Nature.transform);

                EditorUtility.DisplayProgressBar("Build Map 2A (Whispering Outskirts)", "Building Roll-Over Poison Briar Barricades & Living Sap Crystals...", 0.78f);
                BuildRollOverThornsAndCrystals(sc.Grp04Props.transform);

                EditorUtility.DisplayProgressBar("Build Map 2A (Whispering Outskirts)", "Attaching 148 deg shadows, restoring Chapter 2 tree sway & Fake 2.5D depth...", 0.88f);
                int swayingFoliage = BuildShadowsSwayAnd25DAtmosphere(sc.Grp05Shadows.transform, sc.Grp06Atmosphere.transform,
                    sc.Grp02Structures.transform, sc.Grp03Nature.transform, sc.Grp04Props.transform);

                EditorUtility.DisplayProgressBar("Build Map 2A (Whispering Outskirts)", "Wiring Campfire, Intro Trigger, Waystone Portals & Chapter 2 Monsters...", 0.95f);
                BuildInteractablesSpawnsAndEnemies(sc.Grp07Interactables.transform);

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(sc.Scene);
                bool saved = EditorSceneManager.SaveScene(sc.Scene, ScenePath);
                Chapter2SceneBuilderHelper.EnsureSceneInBuildSettings(ScenePath);
                AssetDatabase.Refresh();

                if (saved)
                {
                    Debug.Log(
                        $"[BuildMap2AEditor] Built expanded 72x56 dense-forest {ScenePath} successfully!\n" +
                        $"- 4-Sided 3/4 Raised Forest Hills | Zero-gap ForestSealGate at {SealGatePos}\n" +
                        $"- Dense Whispering Forest: {treeCount} varied-size trees | Chapter2_WhisperingFoliageSway bound on {swayingFoliage} foliage props!\n" +
                        $"- Fake 2.5D Depth (parallax foreground canopy boughs + volumetric light shafts + dappled canopy shadow shader) active.\n" +
                        $"- {ThornBarricades.Length} full-width Roll-Over Poison Briar Barricades | New Chapter 2 Monsters (BrambleStalker & SporeWraith) wired.");
                }
                else
                {
                    Debug.LogError($"[BuildMap2AEditor] Failed to save scene: {ScenePath}");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("ThungLungVanMoc/Chapter 2/2. Wire Map 1D Post-Boss Exit to Map 2A", priority = 21)]
        public static void WireMap1DExitPortalInPlace()
        {
            if (!System.IO.File.Exists(Map1DScenePath))
            {
                Debug.LogError($"[BuildMap2AEditor] Map 1D scene not found at {Map1DScenePath}");
                return;
            }

            string prevScenePath = SceneManager.GetActiveScene().path;
            Scene map1D = EditorSceneManager.OpenScene(Map1DScenePath, OpenSceneMode.Single);

            GameObject grp07 = GameObject.Find("07_Interactables_And_Spawns");
            if (grp07 == null)
            {
                Debug.LogError("[BuildMap2AEditor] Missing 07_Interactables_And_Spawns in Map1D_BossArena!");
                return;
            }

            Transform spawns = grp07.transform.Find("Player_Spawns") ?? Chapter2SceneBuilderHelper.CreateGroup(grp07.transform, "Player_Spawns");
            Transform portals = grp07.transform.Find("Scene_Portals") ?? Chapter2SceneBuilderHelper.CreateGroup(grp07.transform, "Scene_Portals");

            AttachChapter2ExitToMap1DHierarchy(spawns, portals);

            EditorSceneManager.MarkSceneDirty(map1D);
            bool saved = EditorSceneManager.SaveScene(map1D, Map1DScenePath);
            Chapter2SceneBuilderHelper.EnsureSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log(saved
                ? "[BuildMap2AEditor] Updated post-Boss Waystone Dais Portal_To_Map2A in Map1D_BossArena.unity."
                : "[BuildMap2AEditor] Failed saving Map1D_BossArena.unity!");

            if (!string.IsNullOrEmpty(prevScenePath) && prevScenePath != Map1DScenePath && System.IO.File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }
        }

        public static void AttachChapter2ExitToMap1DHierarchy(Transform spawnsParent, Transform portalsParent)
        {
            if (spawnsParent == null || portalsParent == null) return;

            Transform existingSpawn = spawnsParent.Find(Chapter2Constants.SpawnMap1DFromMap2A);
            if (existingSpawn == null)
                Chapter2SceneBuilderHelper.CreateMarker(spawnsParent, Chapter2Constants.SpawnMap1DFromMap2A, new Vector3(0.5f, 5.15f, 0f));
            else
                existingSpawn.position = new Vector3(0.5f, 5.15f, 0f);

            Transform oldPortal = portalsParent.Find("Portal_To_Map2A");
            if (oldPortal != null) UnityEngine.Object.DestroyImmediate(oldPortal.gameObject);

            Dictionary<string, Sprite> sprites = Chapter2SceneBuilderHelper.LoadReadOnlySpriteLibrary();
            Material addPartMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: true);
            Material litMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material("Mat_Ch2_PropLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");

            GameObject portalObj = new GameObject("Portal_To_Map2A");
            portalObj.transform.SetParent(portalsParent, false);
            portalObj.transform.position = new Vector3(0.5f, 7.15f, 0f);

            BoxCollider2D col = portalObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.6f, 1.65f);

            Chapter2PortalTrigger trigger = portalObj.AddComponent<Chapter2PortalTrigger>();
            trigger.Configure(
                sceneName: Chapter2Constants.SceneMap2A,
                spawnMarkerName: Chapter2Constants.SpawnFromMap1D,
                useInteractPrompt: true,
                promptLabel: "[E] Bước vào Rừng Thì Thầm (Chương 2)",
                placeholderMsg: "Không tìm thấy scene Map2A_WhisperingOutskirts trong Build Settings!",
                requiredBossId: Chapter2Constants.Map1DBossId);

            GameObject visualRoot = new GameObject("GatewayVisuals");
            visualRoot.transform.SetParent(portalObj.transform, false);

            if (sprites.TryGetValue("ch2_portal_waystone_dais", out Sprite daisSp))
            {
                GameObject daisGo = new GameObject("WaystoneDais");
                daisGo.transform.SetParent(visualRoot.transform, false);
                daisGo.transform.localScale = new Vector3(0.88f, 0.88f, 1f);
                SpriteRenderer daisSr = daisGo.AddComponent<SpriteRenderer>();
                daisSr.sprite = daisSp;
                if (litMat != null) daisSr.sharedMaterial = litMat;
                daisSr.sortingLayerName = "Props_Low";
                daisSr.sortingOrder = 5;
            }

            SpriteRenderer ringSr = null;
            if (sprites.TryGetValue("ch2_portal_inner_sigil", out Sprite sigilSp) ||
                sprites.TryGetValue("vfx_magic_circle", out sigilSp))
            {
                GameObject holderGo = new GameObject("SigilPerspectiveHolder");
                holderGo.transform.SetParent(visualRoot.transform, false);
                holderGo.transform.localPosition = new Vector3(0f, -0.04f, 0f);
                holderGo.transform.localScale = new Vector3(1.0f, 0.64f, 1f);

                GameObject ringGo = new GameObject("EmeraldRuneCircle");
                ringGo.transform.SetParent(holderGo.transform, false);
                ringGo.transform.localPosition = Vector3.zero;
                ringGo.transform.localScale = new Vector3(0.64f, 0.64f, 1f);
                ringSr = ringGo.AddComponent<SpriteRenderer>();
                ringSr.sprite = sigilSp;
                ringSr.color = new Color(0.32f, 0.98f, 0.72f, 0.88f);
                ringSr.sortingLayerName = "Props_Low";
                ringSr.sortingOrder = 6;
            }

            GameObject lightGo = new GameObject("GatewayLight2D");
            lightGo.transform.SetParent(portalObj.transform, false);
            Light2D gatewayLight = lightGo.AddComponent<Light2D>();
            gatewayLight.lightType = Light2D.LightType.Point;
            gatewayLight.color = new Color(0.34f, 0.98f, 0.72f, 1f);
            gatewayLight.intensity = 0.90f;
            gatewayLight.pointLightInnerRadius = 0.45f;
            gatewayLight.pointLightOuterRadius = 3.8f;

            ParticleSystem wisps = Chapter2SceneBuilderHelper.CreateSafeParticleChild(
                portalObj.transform, "PS_Chapter2GatewayWisps", addPartMat, "Props_Low", 7);

            Map1DChapter2ExitBridge bridge = portalObj.AddComponent<Map1DChapter2ExitBridge>();
            bridge.ConfigureReferences(trigger, col, visualRoot, gatewayLight, ringSr, wisps);
        }

        private static void PrepareChapter2Materials()
        {
            _ch2FoliageSwayMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                "Mat_Ch2_WhisperingFoliageSway", "ThungLungVanMoc/2D/Chapter2_WhisperingFoliageSway");
            if (_ch2FoliageSwayMat != null)
            {
                _ch2FoliageSwayMat.SetFloat("_WindSpeed", 1.30f);
                _ch2FoliageSwayMat.SetFloat("_WindStrengthPixels", 2.5f);
                _ch2FoliageSwayMat.SetFloat("_SwayStartV", 0.24f);
                _ch2FoliageSwayMat.SetFloat("_SwayEndV", 0.96f);
                _ch2FoliageSwayMat.SetFloat("_GustAmount", 0.32f);
                _ch2FoliageSwayMat.SetColor("_TwilightRimColor", new Color(0.42f, 0.88f, 0.76f, 1f));
                _ch2FoliageSwayMat.SetFloat("_TwilightRimStrength", 0.10f);
                _ch2FoliageSwayMat.SetFloat("_StripBakedShadow", 0f);
                EditorUtility.SetDirty(_ch2FoliageSwayMat);
            }

            _cleanPropLitMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                "Mat_Ch2_PropLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
        }

        #region Organic Masks (72x56 Sprawling Winding Trails & Complete 4-Sided Raised Forest Hills)

        private static void ComputeExpandedOrganicMasks()
        {
            int w = MaxX - MinX + 1;
            int h = MaxY - MinY + 1;
            _roadMask = new bool[w, h];
            _hillTopMask = new bool[w, h];
            _walkableClearingMask = new bool[w, h];

            // 1. Define COMPLETE 4-SIDED RAISED HILLS (rectangular/stepped elevated footprints where ALL 4 sides
            //    render proper North ridge, West embankment, East embankment, and 2-row South cliff face!)
            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    bool raised = false;

                    // North-West Raised Gorge Hill: East edge ends flush at X = -2 (abuts ForestSealGate pier with ZERO gap!)
                    if (x >= -34 && x <= -2 && y >= 17 && y <= 24)
                        raised = true;

                    // North-East Raised Gorge Hill: West edge starts flush at X = 3 (abuts ForestSealGate pier with ZERO gap!)
                    if (x >= 3 && x <= 33 && y >= 17 && y <= 25)
                        raised = true;

                    // South-West Complete 4-Sided Woodland Knoll (rounded NW/NE/SW/SE corners, proper West & East slopes!)
                    if (x >= -31 && x <= -14 && y >= -20 && y <= -10)
                        raised = true;

                    _hillTopMask[x - MinX, y - MinY] = raised;
                }
            }

            // 2. Define sprawling organic S-curve trails & narrow Roll-Over briar choke throats!
            (Vector2[] pts, float radius)[] trailSplines =
            {
                // Main S-curve trunk road: Portal 1D -> Entry Glade -> Intro Throat -> Crossroads -> North Seal Gorge -> Portal 2B
                (new[]
                {
                    new Vector2(-1.5f, -22.8f),
                    new Vector2(-0.8f, -18.8f),
                    new Vector2( 0.6f, -13.2f),
                    new Vector2( 1.8f,  -7.4f),
                    new Vector2( 0.4f,  -1.6f),
                    new Vector2(-1.0f,   4.8f),
                    new Vector2( 0.5f,  11.6f),
                    new Vector2( 0.5f,  16.2f),
                    new Vector2( 0.5f,  22.2f)
                }, 2.25f),

                // Cozy Campfire glade spur off South Entry
                (new[]
                {
                    new Vector2(-1.2f, -18.8f),
                    new Vector2(-6.8f, -18.2f)
                }, 2.10f),

                // Branch 1 (West — Bramble Hollow -> LivingSapCrystal_West)
                // Deliberately tight ~1.55u width around choke throats (-13.6,-1.2) and (-20.4,4.2) so briar strips span wall-to-wall!
                (new[]
                {
                    new Vector2(-1.2f,  -2.0f),
                    new Vector2(-7.8f,  -2.8f),
                    new Vector2(-13.6f, -1.2f),
                    new Vector2(-18.6f,  1.2f),
                    new Vector2(-20.4f,  4.2f),
                    new Vector2(-23.2f,  6.8f),
                    new Vector2(-25.8f,  8.6f)
                }, 1.65f),

                // Branch 2 (East — Overgrown Shrine Ruin -> LivingSapCrystal_East)
                (new[]
                {
                    new Vector2( 2.2f,   0.4f),
                    new Vector2( 8.6f,   2.0f),
                    new Vector2(14.0f,   3.6f),
                    new Vector2(18.6f,   5.6f),
                    new Vector2(20.6f,   8.4f),
                    new Vector2(23.4f,  10.8f),
                    new Vector2(25.6f,  12.2f)
                }, 1.65f),

                // Branch 3 (Southeast — Secluded Spore Ravine Pocket)
                (new[]
                {
                    new Vector2( 1.6f, -10.8f),
                    new Vector2( 6.8f, -11.6f),
                    new Vector2(11.4f, -12.6f),
                    new Vector2(16.2f, -14.2f),
                    new Vector2(19.6f, -15.4f)
                }, 1.60f)
            };

            (Vector2 center, float radius)[] openClearings =
            {
                (new Vector2(-1.5f, -22.6f), 3.4f), // Dedicated Waystone Dais clearing for Portal_To_Map1D!
                (new Vector2(-6.8f, -18.2f), 3.2f), // Cozy Campfire glade
                (new Vector2(-4.5f, -16.0f), 3.2f), // Lão Du Thương Mộc Hiên supply camp glade!
                (new Vector2( 0.6f,  -2.2f), 5.2f), // Wide Central Crossroads clearing
                (new Vector2(-17.0f, -0.4f), 3.2f), // Mid-West ambush pocket between Briar 1 & 2
                (new Vector2(-25.8f,  8.6f), 4.2f), // Deep West Crystal Shrine Hollow
                (new Vector2( 17.6f,  5.0f), 3.4f), // Mid-East ruin pocket between Briar 1 & 2
                (new Vector2( 25.6f, 12.2f), 4.4f), // High East Overgrown Ruin Sanctuary
                (new Vector2( 19.6f,-15.4f), 4.6f), // SE Bioluminescent Spore Ravine
                (new Vector2(  0.5f, 22.0f), 4.2f)  // Serene North Sanctuary Terrace for Portal_To_Map2B!
            };

            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    if (IsAnyHillOrCliffCell(x, y)) continue;
                    if (x <= -32 || x >= 31 || y <= -26 || y >= 26) continue;

                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float wobble = (Mathf.Sin(x * 0.48f + y * 0.33f) * 0.35f + Mathf.Cos(x * 0.29f - y * 0.54f) * 0.25f);

                    bool onTrail = false;
                    bool inWalkableZone = false;

                    for (int s = 0; s < trailSplines.Length; s++)
                    {
                        float d = DistanceToPolyline(p, trailSplines[s].pts);
                        if (d <= trailSplines[s].radius + wobble) onTrail = true;
                        if (d <= trailSplines[s].radius + 2.3f) inWalkableZone = true;
                    }
                    for (int c = 0; c < openClearings.Length; c++)
                    {
                        float d = Vector2.Distance(p, openClearings[c].center);
                        if (d <= openClearings[c].radius + wobble * 0.85f) onTrail = true;
                        if (d <= openClearings[c].radius + 2.2f) inWalkableZone = true;
                    }

                    // Keep Roll-Over Briar choke throats narrow so players roll OVER them instead of walking around!
                    for (int b = 0; b < ThornBarricades.Length; b++)
                    {
                        var tb = ThornBarricades[b];
                        float dist = Vector2.Distance(p, (Vector2)tb.Center);
                        if (dist < 4.5f)
                        {
                            float perpDist = tb.HorizontalStrip ? Mathf.Abs(p.x - tb.Center.x) : Mathf.Abs(p.y - tb.Center.y);
                            if (perpDist > 1.85f)
                            {
                                onTrail = false;
                                inWalkableZone = false;
                            }
                        }
                    }

                    _roadMask[x - MinX, y - MinY] = onTrail;
                    _walkableClearingMask[x - MinX, y - MinY] = inWalkableZone;
                }
            }
        }

        private static bool IsHillTopCell(int x, int y)
        {
            if (x < MinX || x > MaxX || y < MinY || y > MaxY) return false;
            return _hillTopMask[x - MinX, y - MinY];
        }

        // Exact 2-row South-Facing Cliff below every hill top cell: row 0 = mossy lip, row 1 = grounded rock base
        private static int GetHillSouthCliffRow(int x, int y)
        {
            if (IsHillTopCell(x, y)) return -1;
            if (IsHillTopCell(x, y + 1)) return 0;
            if (IsHillTopCell(x, y + 2)) return 1;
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

        private static bool IsWalkableForestClearing(int x, int y)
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

        #region 01_Grid_And_Tilemaps (72x56 Forest Floor, Winding Trails & Complete 4-Sided Raised Forest Hills)

        private static void BuildTilemapsAnd4SidedHills(Transform parent)
        {
            Color forestGrassTint = new Color(0.54f, 0.72f, 0.66f, 1f);
            Color pebbleTurfTint  = new Color(0.58f, 0.74f, 0.68f, 1f);
            Color trailTint       = new Color(0.64f, 0.68f, 0.64f, 1f);
            Color ruinFloorTint   = new Color(0.84f, 0.92f, 0.88f, 1f);

            Tile[] soilTiles =
            {
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2_Soil_0", $"{SrcTiles1B}/Tile_glade_grass_r0c0.asset", forestGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2_Soil_1", $"{SrcTiles1B}/Tile_glade_grass_r0c1.asset", forestGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2_Soil_2", $"{SrcTiles1B}/Tile_glade_grass_r0c2.asset", forestGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2_Soil_3", $"{SrcTiles1B}/Tile_glade_grass_r1c0.asset", forestGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2_Soil_4", $"{SrcTiles1B}/Tile_glade_grass_r1c1.asset", forestGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2_Soil_5", $"{SrcTiles1B}/Tile_glade_grass_r1c2.asset", forestGrassTint)
            };

            Tile pebbleTurf = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2_Blight_0", $"{SrcTiles1B}/Tile_glade_pebble_turf.asset", pebbleTurfTint);

            Tile[,] roadGrid = new Tile[3, 4];
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    roadGrid[r, c] = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile(
                        $"Tile_Ch2_Road_r{r}c{c}", $"{SrcTiles1A}/Tile_dirt_road_r{r}c{c}.asset", trailTint);

            Tile ruinMossy = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2_RuinMossy", $"{SrcTiles1C}/Tile_floor_mossy.asset", ruinFloorTint);
            Tile ruinCracked = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2_RuinCracked", $"{SrcTiles1C}/Tile_floor_void_cracked.asset", ruinFloorTint);

            // Bespoke 4-Sided Raised Forest Hill Tiles (from chapter2_forest_hill_tiles_64px.png!)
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

            Tilemap groundTm = CreateTilemapLayer(gridObj.transform, "Tilemap_Ground", "Ground", 0, _cleanPropLitMat, addSolidCollider: false);
            Tilemap detailTm = CreateTilemapLayer(gridObj.transform, "Tilemap_GroundDetail", "GroundDetail", 1, _cleanPropLitMat, addSolidCollider: false);
            Tilemap roadTm   = CreateTilemapLayer(gridObj.transform, "Tilemap_Road", "GroundDetail", 2, _cleanPropLitMat, addSolidCollider: false);
            Tilemap hillTm   = CreateTilemapLayer(gridObj.transform, "Tilemap_CliffWalls", "Props_Low", 2, _cleanPropLitMat, addSolidCollider: false);

            // 1. Base forest floor across sprawling 72x56 world
            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    int h = HashInt(x, y);
                    groundTm.SetTile(new Vector3Int(x, y, 0), soilTiles[Mathf.Abs(h) % soilTiles.Length]);

                    if ((Mathf.Abs(HashInt(x * 3, y * 5)) % 12) == 0 && !IsRoadCell(x, y) && !IsAnyHillOrCliffCell(x, y))
                    {
                        detailTm.SetTile(new Vector3Int(x, y, 0), pebbleTurf);
                    }
                }
            }

            // 2. Organic auto-tiled winding trails
            for (int y = MinY; y <= MaxY; y++)
                for (int x = MinX; x <= MaxX; x++)
                    if (IsRoadCell(x, y))
                        roadTm.SetTile(new Vector3Int(x, y, 0), ResolveOrganicRoadTile(roadGrid, x, y));

            // Ruin stone mosaics at East Sanctuary & North Portal Terrace
            for (int y = 9; y <= 15; y++)
                for (int x = 22; x <= 29; x++)
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(25.6f, 12.2f)) <= 3.1f && !IsAnyHillOrCliffCell(x, y))
                        detailTm.SetTile(new Vector3Int(x, y, 0), ((x + y) & 1) == 0 ? ruinMossy : ruinCracked);

            for (int y = 19; y <= 25; y++)
                for (int x = -3; x <= 4; x++)
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 22.0f)) <= 3.4f && !IsAnyHillOrCliffCell(x, y))
                        detailTm.SetTile(new Vector3Int(x, y, 0), ((x + y) & 1) == 0 ? ruinMossy : ruinCracked);

            // 3. Paint COMPLETE 4-SIDED 3/4 RAISED FOREST HILLS (North rim, West slope, East slope, 2-row South cliff!)
            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    if (IsHillTopCell(x, y))
                    {
                        bool n = IsHillTopCell(x, y + 1);
                        bool w = IsHillTopCell(x - 1, y);
                        bool e = IsHillTopCell(x + 1, y);

                        Tile chosen;
                        if (!n && !w) chosen = hNW;
                        else if (!n && !e) chosen = hNE;
                        else if (!n) chosen = hN;
                        else if (!w) chosen = hW;
                        else if (!e) chosen = hE;
                        else chosen = hTop[Mathf.Abs(HashInt(x, y)) % hTop.Length];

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

            // 3b. Attach & bake solid 2D hill collision AFTER all hill tiles exist (Unity 6 requires
            //     CompositeCollider2D to exist before setting TilemapCollider2D.compositeOperation = Merge
            //     followed by ProcessTilemapChanges + GenerateGeometry so polygon paths serialize non-empty!)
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

            // 4. Clean outer world bounds tucked strictly behind the impenetrable forest canopy perimeter
            Transform bounds = Chapter2SceneBuilderHelper.CreateGroup(parent, "Forest_Boundary_Colliders");
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "ForestBound_West",  new Vector3(-32.6f,  0.0f, 0f), new Vector2(1.6f, 58f));
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "ForestBound_East",  new Vector3( 31.8f,  0.0f, 0f), new Vector2(1.6f, 58f));
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "ForestBound_North", new Vector3(  0.0f, 26.2f, 0f), new Vector2(72f, 1.6f));
            Chapter2SceneBuilderHelper.CreateSolidBoundary(bounds, "ForestBound_South", new Vector3(  0.0f,-26.4f, 0f), new Vector2(72f, 1.6f));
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

        private static Tilemap CreateTilemapLayer(Transform parent, string name, string sortingLayer, int sortingOrder, Material mat, bool addSolidCollider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.sortingLayerName = sortingLayer;
            tr.sortingOrder = sortingOrder;
            if (mat != null) tr.sharedMaterial = mat;

            if (addSolidCollider)
            {
                Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;
                rb.simulated = true;

                TilemapCollider2D tmc = go.AddComponent<TilemapCollider2D>();
                tmc.compositeOperation = Collider2D.CompositeOperation.Merge;

                CompositeCollider2D comp = go.AddComponent<CompositeCollider2D>();
                comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
                comp.generationType = CompositeCollider2D.GenerationType.Synchronous;
            }
            return tm;
        }

        #endregion

        #region 02_Buildings_And_Structures (Zero-Gap Seal Gate, Shrines, Lanterns & Rune Stele)

        private static void BuildStructuresAndLandmarks(Transform parent)
        {
            // 1. ZERO-GAP ForestSealGate anchored tightly into West Hill (X=-2) & East Hill (X=3)!
            GameObject gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.ForestSealGatePrefabPath);
            if (gatePrefab != null)
            {
                GameObject gateInst = PrefabUtility.InstantiatePrefab(gatePrefab, parent) as GameObject;
                if (gateInst != null)
                {
                    gateInst.name = "ForestSealGate_ToMap2B";
                    gateInst.transform.position = SealGatePos;
                    ForestSealGate gate = gateInst.GetComponent<ForestSealGate>();
                    if (gate != null)
                    {
                        gate.Configure(
                            Chapter2Constants.SealGate2ATo2B,
                            Chapter2Constants.CrystalPrefix2A,
                            Chapter2Constants.RequiredCrystals2A,
                            autoOpen: true);
                    }
                    // Preserve prefab's pixel-matched 3-collider layout (permanent PierCollider_Left/Right + center seal BoxCollider2D)
                    BoxCollider2D solidCol = gateInst.GetComponent<BoxCollider2D>();
                    if (solidCol != null)
                    {
                        solidCol.size = new Vector2(1.94f, 1.54f);
                        solidCol.offset = new Vector2(-0.01f, 0.89f);
                    }
                }
            }

            // Seam-blending mossy boulders & roots anchoring ForestSealGate piers seamlessly into both hills (ZERO gap!)
            Transform gateAnchors = Chapter2SceneBuilderHelper.CreateGroup(parent, "SealGate_Hill_Joint_Anchors");
            PlaceStandingProp(gateAnchors, "GateJoint_Boulder_W", "boulder_1c_slate_lg_64", new Vector3(-2.45f, 14.32f, 0f), 1.18f, new Color(0.76f, 0.88f, 0.84f, 1f), true, new Vector2(0.8f, 0.5f), new Vector2(0f, 0.25f), false);
            PlaceStandingProp(gateAnchors, "GateJoint_Boulder_E", "boulder_1c_slate_lg_64", new Vector3( 3.45f, 14.32f, 0f), 1.18f, new Color(0.76f, 0.88f, 0.84f, 1f), true, new Vector2(0.8f, 0.5f), new Vector2(0f, 0.25f), false);
            PlaceGroundDetailSprite(gateAnchors, "GateJoint_Roots_W", "ch2_corrupted_roots_floor", new Vector3(-2.0f, 14.6f, 0f), 1.0f, "GroundDetail", 3);
            PlaceGroundDetailSprite(gateAnchors, "GateJoint_Roots_E", "ch2_corrupted_roots_floor", new Vector3( 3.0f, 14.6f, 0f), 1.0f, "GroundDetail", 3);

            // 2. Sculpted mossy root-and-stone shrine pads cradling both Living Sap Crystals
            Transform shrinePads = Chapter2SceneBuilderHelper.CreateGroup(parent, "Crystal_Shrine_Pads");
            PlaceGroundDetailSprite(shrinePads, "CrystalPad_West", "ch2_crystal_shrine_pad", CrystalWestPos + new Vector3(0f, -0.05f, 0f), 1.02f, "GroundDetail", 4);
            PlaceGroundDetailSprite(shrinePads, "CrystalPad_East", "ch2_crystal_shrine_pad", CrystalEastPos + new Vector3(0f, -0.05f, 0f), 1.06f, "GroundDetail", 4);

            // 3. Whispering Forest Spirit Lantern Posts guiding players along the expanded 72x56 forest trails!
            Transform lanterns = Chapter2SceneBuilderHelper.CreateGroup(parent, "Whispering_Lantern_Posts");
            Vector3[] lanternSpots =
            {
                new Vector3(-8.6f, -17.2f, 0f), // Campfire glade West guide (clear of Wandering Merchant!)
                new Vector3( 3.4f, -10.8f, 0f), // Intro throat
                new Vector3(-3.8f,  -1.4f, 0f), // Crossroads West turn hint
                new Vector3( 4.6f,   1.8f, 0f), // Crossroads East turn hint
                new Vector3(-2.8f,   8.8f, 0f), // North Gorge approach
                new Vector3(-17.0f,  0.6f, 0f), // Deep West Hollow guide
                new Vector3( 17.6f,  6.2f, 0f), // Deep East Ruin guide
                new Vector3(-3.6f,  21.4f, 0f)  // North Sanctuary Terrace (clear of Portal_To_Map2B!)
            };
            for (int i = 0; i < lanternSpots.Length; i++)
            {
                GameObject lObj = PlaceStandingProp(lanterns, $"WhisperingLantern_{i + 1:00}", "ch2_whispering_lantern",
                    lanternSpots[i], 1.12f, Color.white,
                    addCollider: true, colSize: new Vector2(0.40f, 0.26f), colOffset: new Vector2(0f, 0.14f), sway: false);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    lObj, Chapter2PropFxKind.WhisperingLantern,
                    new Color(0.34f, 0.98f, 0.76f, 1f), 0.70f, 4.6f, new Vector3(0.24f, 1.25f, 0f), additiveParticles: true);
            }

            // 4. Ancient Forest Rune Tablets & Weathered Obelisks (scaled proportionally vs 1u Aren!)
            Transform tablets = Chapter2SceneBuilderHelper.CreateGroup(parent, "Ancient_Forest_Tablets_And_Obelisks");
            (string name, string sp, Vector3 pos, float scale)[] runeLandmarks =
            {
                ("Tablet_EntryWaymarker",   "ch2_ancient_tablet", new Vector3(  3.2f, -19.0f, 0f), 1.12f),
                ("Tablet_WestHollowLore",   "ch2_ancient_tablet", new Vector3(-28.4f,  10.4f, 0f), 1.15f),
                ("Tablet_SERavineLore",     "ch2_ancient_tablet", new Vector3( 22.8f, -14.2f, 0f), 1.15f),
                ("Obelisk_GateFlank_W",     "obelisk_1c_rune_a",  new Vector3( -3.6f,  12.4f, 0f), 1.18f),
                ("Obelisk_GateFlank_E",     "obelisk_1c_rune_b",  new Vector3(  4.6f,  12.4f, 0f), 1.18f),
                ("Obelisk_EastRuin_N",      "obelisk_1c_rune_a",  new Vector3( 23.4f,  14.2f, 0f), 1.15f),
                ("Obelisk_EastRuin_E",      "obelisk_1c_rune_b",  new Vector3( 28.4f,  11.4f, 0f), 1.15f)
            };
            for (int i = 0; i < runeLandmarks.Length; i++)
            {
                var r = runeLandmarks[i];
                GameObject rObj = PlaceStandingProp(tablets, r.name, r.sp, r.pos, r.scale,
                    r.sp.StartsWith("ch2_", StringComparison.Ordinal) ? Color.white : new Color(0.76f, 0.90f, 0.86f, 1f),
                    addCollider: true, colSize: new Vector2(0.56f, 0.30f), colOffset: new Vector2(0f, 0.16f), sway: false);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    rObj, Chapter2PropFxKind.RuneTabletOrObelisk,
                    new Color(0.40f, 0.96f, 0.80f, 1f), 0.38f, 3.0f, new Vector3(0f, 0.82f, 0f), additiveParticles: true);
            }
        }

        #endregion

        #region 03_Nature_And_Forest (Dense 170+ Tree Whispering Forest, Heroic Proportions & Random Scale!)

        private static int BuildDenseWhisperingForest(Transform parent)
        {
            System.Random rng = new System.Random(20260229);
            Transform trees = Chapter2SceneBuilderHelper.CreateGroup(parent, "Corrupted_Whispering_Trees");
            Transform landmarks = Chapter2SceneBuilderHelper.CreateGroup(parent, "Forest_Stumps_Logs_And_Shrooms");
            Transform groundDetails = Chapter2SceneBuilderHelper.CreateGroup(parent, "Forest_Ground_Details");

            string[] heroicTreePool =
            {
                "ch2_tree_ancient_willow",
                "ch2_tree_tall_pine",
                "ch2_tree_tall_pine",
                "ch2_tree_medium_oak",
                "ch2_tree_twisted_birch",
                "ch2_tree_blighted_gnarled",
                "tree_1c_void_pine_3x3",
                "tree_1c_dead_gnarled_2x3"
            };

            List<Vector2> placedTrunks = new List<Vector2>(260);
            int treeCount = 0;

            // Keep key functional zones strictly clear of tree trunks
            Vector2[] protectedAnchors =
            {
                (Vector2)PortalToMap1DPos,
                (Vector2)SpawnFromMap1DPos,
                (Vector2)CampfirePos,
                (Vector2)Merchant2APos,
                (Vector2)Merchant2AWagonPos,
                (Vector2)SealGatePos,
                (Vector2)PortalToMap2BPos,
                (Vector2)CrystalWestPos,
                (Vector2)CrystalEastPos
            };

            bool IsClearForTree(Vector2 p, float minTrunkSpacing, bool allowOnHillTop)
            {
                int gx = Mathf.RoundToInt(p.x);
                int gy = Mathf.RoundToInt(p.y);
                if (gx <= MinX + 1 || gx >= MaxX - 1 || gy <= MinY + 1 || gy >= MaxY - 1) return false;

                // Never plant on 2-row South-Facing rock cliff faces!
                if (GetHillSouthCliffRow(gx, gy) >= 0) return false;
                if (IsHillTopCell(gx, gy))
                {
                    if (!allowOnHillTop) return false;
                    // Strictly keep hilltop trees 1+ full tile inside the grassy crown — NEVER perched on N/E/W/S rock rim tiles!
                    if (!IsHillTopCell(gx - 1, gy) || !IsHillTopCell(gx + 1, gy)
                        || !IsHillTopCell(gx, gy - 1) || !IsHillTopCell(gx, gy + 1))
                    {
                        return false;
                    }
                }

                // Never plant inside roads or close to roll-over briar barricades or portals/shrines
                if (IsRoadCell(gx, gy) || IsRoadCell(gx - 1, gy) || IsRoadCell(gx + 1, gy) || IsRoadCell(gx, gy - 1)) return false;

                for (int i = 0; i < protectedAnchors.Length; i++)
                    if (Vector2.Distance(p, protectedAnchors[i]) < 3.6f) return false;

                for (int i = 0; i < ThornBarricades.Length; i++)
                    if (Vector2.Distance(p, (Vector2)ThornBarricades[i].Center) < 2.8f) return false;

                for (int i = 0; i < placedTrunks.Count; i++)
                    if (Vector2.Distance(p, placedTrunks[i]) < minTrunkSpacing) return false;

                return true;
            }

            // PASS A: Impenetrable Multi-Tree Canopy Wall clusters framing the deep outer forest rim (West, East, South & North Terrace!)
            for (int y = -25; y <= 25; y += 3)
            {
                foreach (float bx in new[] { -33.6f, -31.8f, 31.2f, 33.2f })
                {
                    Vector2 p = new Vector2(bx + (float)(rng.NextDouble() - 0.5) * 1.4f, y + (float)(rng.NextDouble() - 0.5) * 1.2f);
                    if (!IsClearForTree(p, 2.1f, allowOnHillTop: true)) continue;
                    float sc = 0.96f + (float)rng.NextDouble() * 0.36f;
                    string sp = (rng.Next(3) == 0) ? "ch2_tree_tall_pine" : "ch2_tree_canopy_wall";
                    PlaceStandingProp(trees, $"PerimeterWallTree_{treeCount++:000}", sp, p, sc, Color.white,
                        addCollider: false, colSize: Vector2.zero, colOffset: Vector2.zero, sway: true);
                    placedTrunks.Add(p);
                }
            }
            for (int x = -30; x <= 30; x += 3)
            {
                foreach (float by in new[] { -26.2f, -24.6f, 25.4f })
                {
                    Vector2 p = new Vector2(x + (float)(rng.NextDouble() - 0.5) * 1.4f, by + (float)(rng.NextDouble() - 0.5) * 1.0f);
                    if (!IsClearForTree(p, 2.1f, allowOnHillTop: true)) continue;
                    float sc = 0.94f + (float)rng.NextDouble() * 0.36f;
                    string sp = (rng.Next(2) == 0) ? "ch2_tree_canopy_wall" : "ch2_tree_ancient_willow";
                    PlaceStandingProp(trees, $"PerimeterEdgeTree_{treeCount++:000}", sp, p, sc, Color.white,
                        addCollider: false, colSize: Vector2.zero, colOffset: Vector2.zero, sway: true);
                    placedTrunks.Add(p);
                }
            }

            // PASS B: Dense Organic Woodland Interior & Hilltop Forest (gives genuine towering deep-forest feel!)
            // Uses jittered Poisson-like grid sampling so EVERY non-road woodland pocket & hilltop is lushly forested!
            for (int gy = -24; gy <= 24; gy += 3)
            {
                for (int gx = -30; gx <= 29; gx += 3)
                {
                    Vector2 p = new Vector2(
                        gx + 0.5f + (float)(rng.NextDouble() - 0.5) * 2.1f,
                        gy + 0.5f + (float)(rng.NextDouble() - 0.5) * 2.1f);

                    bool inClearingMargin = IsWalkableForestClearing(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
                    // Keep walkable exploration margins breezy (~45% chance), make deep forest pockets super dense (~88% chance!)
                    if (inClearingMargin && rng.NextDouble() > 0.38) continue;
                    if (!inClearingMargin && rng.NextDouble() > 0.88) continue;

                    float spacing = inClearingMargin ? 2.75f : 2.15f;
                    if (!IsClearForTree(p, spacing, allowOnHillTop: true)) continue;

                    string sp = heroicTreePool[rng.Next(heroicTreePool.Length)];
                    // True wide random sizing (0.78x .. 1.36x) creating rich vertical canopy depth!
                    float sc = sp == "ch2_tree_ancient_willow"
                        ? 0.90f + (float)rng.NextDouble() * 0.36f
                        : (sp == "ch2_tree_tall_pine" ? 0.84f + (float)rng.NextDouble() * 0.44f : 0.78f + (float)rng.NextDouble() * 0.44f);

                    float tone = 0.88f + (float)rng.NextDouble() * 0.12f;
                    Color tint = sp.StartsWith("ch2_", StringComparison.Ordinal)
                        ? new Color(tone, Mathf.Min(1f, tone + 0.04f), tone, 1f)
                        : new Color(0.84f * tone, 0.94f * tone, 0.92f * tone, 1f);

                    bool onHill = IsHillTopCell(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
                    float colW = (sp == "ch2_tree_ancient_willow" ? 0.92f : 0.64f) * sc;
                    float colH = 0.38f * sc;

                    PlaceStandingProp(trees, $"ForestTree_{treeCount++:000}_{sp}", sp, p, sc, tint,
                        addCollider: !onHill, colSize: new Vector2(colW, colH), colOffset: new Vector2(0f, 0.20f), sway: true);
                    placedTrunks.Add(p);
                }
            }

            // PASS C: Young Forest Saplings, Soft Woodland Undergrowth Bushes & Dark Emerald Ferns
            // (Layered at ground level around tree trunks so the forest floor feels teeming & alive, distinct from Poison Thorns!)
            int undergrowthIdx = 0;
            for (int gy = -23; gy <= 23; gy += 3)
            {
                for (int gx = -30; gx <= 29; gx += 3)
                {
                    if (rng.NextDouble() > 0.42) continue;
                    Vector2 p = new Vector2(gx + (float)(rng.NextDouble() - 0.5) * 2.2f, gy + (float)(rng.NextDouble() - 0.5) * 2.2f);
                    int ix = Mathf.RoundToInt(p.x);
                    int iy = Mathf.RoundToInt(p.y);
                    if (IsAnyHillOrCliffCell(ix, iy) || IsRoadCell(ix, iy)) continue;
                    if (Vector2.Distance(p, (Vector2)CampfirePos) < 2.6f || Vector2.Distance(p, (Vector2)PortalToMap1DPos) < 3.2f || Vector2.Distance(p, (Vector2)PortalToMap2BPos) < 3.2f) continue;

                    bool nearBarricade = false;
                    for (int b = 0; b < ThornBarricades.Length; b++)
                        if (Vector2.Distance(p, (Vector2)ThornBarricades[b].Center) < 2.6f) { nearBarricade = true; break; }
                    if (nearBarricade) continue;

                    int roll = rng.Next(4);
                    string sp = roll == 0 ? "ch2_tree_sapling" : (roll == 1 ? "ch2_woodland_bush_a" : (roll == 2 ? "ch2_woodland_bush_b" : "ch2_fern_dark"));
                    float sc = roll == 0 ? (0.76f + (float)rng.NextDouble() * 0.36f) : (0.85f + (float)rng.NextDouble() * 0.34f);

                    PlaceStandingProp(trees, $"WoodlandFloor_{undergrowthIdx++:000}_{sp}", sp, p, sc, Color.white,
                        addCollider: false, colSize: Vector2.zero, colOffset: Vector2.zero, sway: true);
                }
            }

            // PASS D: Curated Forest Landmarks (Hollow Ancient Stumps, Fallen Mossy Logs, Bioluminescent Spore Shrooms!)
            Vector3[] hollowStumps =
            {
                new Vector3(  4.2f,  -2.6f, 0f), // Central Fallen Trunk Crossroads centerpiece
                new Vector3(-19.2f,   7.8f, 0f), // West Bramble Hollow landmark
                new Vector3( 19.6f,  11.0f, 0f), // East Overgrown Ruin landmark
                new Vector3( 19.8f, -13.2f, 0f)  // SE Spore Ravine centerpiece
            };
            for (int i = 0; i < hollowStumps.Length; i++)
            {
                GameObject stObj = PlaceStandingProp(landmarks, $"HollowAncientStump_{i + 1:00}", "ch2_hollow_stump",
                    hollowStumps[i], 1.15f, Color.white,
                    addCollider: true, colSize: new Vector2(1.15f, 0.54f), colOffset: new Vector2(0f, 0.26f), sway: false);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    stObj, Chapter2PropFxKind.HollowStump,
                    new Color(0.36f, 0.88f, 0.72f, 1f), 0.38f, 2.8f, new Vector3(0f, 0.78f, 0f), additiveParticles: false);
            }

            (Vector3 pos, float scale)[] fallenLogs =
            {
                (new Vector3( -5.2f,  -5.4f, 0f), 1.10f),
                (new Vector3(  5.8f,   6.2f, 0f), 1.05f),
                (new Vector3(-16.2f,  -4.2f, 0f), 1.12f),
                (new Vector3( 16.4f,  -0.6f, 0f), 1.08f),
                (new Vector3( 16.2f, -18.2f, 0f), 1.12f)
            };
            for (int i = 0; i < fallenLogs.Length; i++)
            {
                PlaceStandingProp(landmarks, $"FallenForestLog_{i + 1:00}", "ch2_fallen_log",
                    fallenLogs[i].pos, fallenLogs[i].scale, Color.white,
                    addCollider: true, colSize: new Vector2(1.56f * fallenLogs[i].scale, 0.42f), colOffset: new Vector2(0f, 0.22f), sway: false);
            }

            (Vector3 pos, bool variantB)[] shroomSpots =
            {
                (new Vector3( -8.6f, -19.2f, 0f), false),
                (new Vector3(  3.2f, -13.6f, 0f), true),
                (new Vector3( -4.4f,   1.8f, 0f), false),
                (new Vector3(  4.8f,  -5.2f, 0f), true),
                (new Vector3(-23.2f,  10.8f, 0f), true),
                (new Vector3(-16.8f,   1.8f, 0f), false),
                (new Vector3( 17.2f,   3.0f, 0f), true),
                (new Vector3( 27.6f,   9.8f, 0f), false),
                (new Vector3( 16.8f, -13.0f, 0f), true),
                (new Vector3( 22.4f, -16.8f, 0f), false),
                (new Vector3( 18.6f, -17.4f, 0f), true),
                (new Vector3( -1.6f,  20.4f, 0f), true),
                (new Vector3(  2.5f,  20.6f, 0f), false)
            };
            for (int i = 0; i < shroomSpots.Length; i++)
            {
                var sh = shroomSpots[i];
                GameObject shObj = PlaceStandingProp(landmarks, $"SporeShrooms_{i + 1:00}",
                    sh.variantB ? "ch2_spore_shrooms_b" : "ch2_spore_shrooms_a",
                    sh.pos, 1.0f + (i % 3) * 0.10f, Color.white,
                    addCollider: false, colSize: Vector2.zero, colOffset: Vector2.zero, sway: false);
                Color glow = sh.variantB ? new Color(0.32f, 0.96f, 0.78f, 1f) : new Color(0.76f, 0.42f, 1.0f, 1f);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(
                    shObj, Chapter2PropFxKind.SporeMushroom, glow, 0.30f, 2.2f, new Vector3(0f, 0.34f, 0f), additiveParticles: true);
            }

            // Stepping stones & creeping ground roots accentuating trails naturally
            Vector3[] steppingStones =
            {
                new Vector3( -0.4f, -16.2f, 0f), new Vector3( 1.2f,  -8.4f, 0f),
                new Vector3( -0.2f,   5.2f, 0f), new Vector3( 0.5f,  11.8f, 0f),
                new Vector3( -8.6f,  -2.6f, 0f), new Vector3(-23.0f,  6.8f, 0f),
                new Vector3(  9.2f,   2.2f, 0f), new Vector3( 23.2f, 10.6f, 0f),
                new Vector3(  6.8f, -11.6f, 0f)
            };
            for (int i = 0; i < steppingStones.Length; i++)
                PlaceGroundDetailSprite(groundDetails, $"SteppingStones_{i + 1:00}", "ch2_stepping_stones", steppingStones[i], 0.96f, "GroundDetail", 3);

            Vector3[] groundRoots =
            {
                new Vector3( -24.4f,  7.6f, 0f), new Vector3( 24.2f, 11.4f, 0f),
                new Vector3(   1.6f, -3.8f, 0f), new Vector3( 18.8f,-14.6f, 0f)
            };
            for (int i = 0; i < groundRoots.Length; i++)
                PlaceGroundDetailSprite(groundDetails, $"CreepingRoots_{i + 1:00}", "ch2_corrupted_roots_floor", groundRoots[i], 1.0f, "GroundDetail", 3);

            return treeCount;
        }

        #endregion

        #region 04_CombatYard_Props (Full-Width Roll-Over Briar Barricades & Living Sap Crystals)

        private static void BuildRollOverThornsAndCrystals(Transform parent)
        {
            // 1. Place FULL-WIDTH ROLL-OVER POISON BRIAR BARRICADES across narrow boulder-flanked trail throats!
            //    Each throat is framed by mossy boulders on BOTH edges so players can't trivially sidestep,
            //    making Dodge Roll ([Space]) and Nhảy Chém feel genuinely purposeful and rewarding!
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

                        // Adjust narrow Roll-over trigger box cleanly along the crossing axis (0.54u depth vs Aren's ~1.85u Roll!)
                        // Slightly overlapping length (1.46u) guarantees ZERO gap between adjacent briar patches!
                        BoxCollider2D box = inst.GetComponent<BoxCollider2D>();
                        if (box != null)
                        {
                            box.size = spec.HorizontalStrip
                                ? new Vector2(1.48f, 0.54f)
                                : new Vector2(0.54f, 1.48f);
                        }

                        if (((b + p) % 2 == 1) && variantBSp != null)
                        {
                            Transform vis = inst.transform.Find("ThornVisual");
                            SpriteRenderer sr = vis != null ? vis.GetComponent<SpriteRenderer>() : null;
                            if (sr != null) sr.sprite = variantBSp;
                        }
                    }

                    // Framing mossy choke boulders pinning BOTH ends flush against the briar strip — ZERO sidestep gap!
                    float edgeSpan = (spec.PatchCount * 0.5f * spacing) + 0.52f;
                    Vector3 flankA = spec.HorizontalStrip ? spec.Center + new Vector3(-edgeSpan, 0.08f, 0f) : spec.Center + new Vector3(0f, -edgeSpan, 0f);
                    Vector3 flankB = spec.HorizontalStrip ? spec.Center + new Vector3( edgeSpan, 0.08f, 0f) : spec.Center + new Vector3(0f,  edgeSpan, 0f);
                    PlaceStandingProp(stripGrp, $"{spec.Name}_ChokeRock_A", "boulder_1c_slate_lg_64", flankA, 1.18f, new Color(0.76f, 0.90f, 0.84f, 1f), true, new Vector2(1.08f, 0.72f), new Vector2(0f, 0.30f), false);
                    PlaceStandingProp(stripGrp, $"{spec.Name}_ChokeRock_B", "boulder_1c_slate_lg_64", flankB, 1.18f, new Color(0.76f, 0.90f, 0.84f, 1f), true, new Vector2(1.08f, 0.72f), new Vector2(0f, 0.30f), false);
                }
            }

            // 2. Bespoke LivingSapCrystals seated cleanly on their mossy shrine pads
            GameObject crystalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.LivingSapCrystalPrefabPath);
            Transform crystalsGrp = Chapter2SceneBuilderHelper.CreateGroup(parent, "Living_Sap_Crystals");
            if (crystalPrefab != null)
            {
                SpawnCrystalInstance(crystalPrefab, crystalsGrp, "LivingSapCrystal_West", Chapter2Constants.Crystal2AWest, CrystalWestPos);
                SpawnCrystalInstance(crystalPrefab, crystalsGrp, "LivingSapCrystal_East", Chapter2Constants.Crystal2AEast, CrystalEastPos);
            }
        }

        private static void SpawnCrystalInstance(GameObject prefab, Transform parent, string objName, string crystalId, Vector3 pos)
        {
            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) return;
            inst.name = objName;
            inst.transform.position = pos;
            LivingSapCrystal crystal = inst.GetComponent<LivingSapCrystal>();
            if (crystal != null) crystal.Configure(crystalId, "Tinh Thể Nhựa Sống", 1.85f);
        }

        #endregion

        #region 05_Canopy_And_Shadows & 06_Atmosphere_And_VoidFog (Dedicated Wind Sway + Fake 2.5D Depth!)

        private static int BuildShadowsSwayAnd25DAtmosphere(
            Transform shadowsGroup,
            Transform atmosphereGroup,
            params Transform[] propRoots)
        {
            // 1. 148 deg soft cast shadows + soft cliff-foot contact AO strips along South-Facing Hills
            MapShadowController shadowCtrl = Chapter2SceneBuilderHelper.BuildChapter2ShadowController(
                shadowsGroup, "Chapter2_2A", out MapShadowPreset preset2A);
            MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, preset2A);

            if (_sprites.TryGetValue("shadow_cliff_edge_h", out Sprite cliffShadowSp) && shadowCtrl.contactShadowMaterial != null)
            {
                Transform cliffAO = Chapter2SceneBuilderHelper.CreateGroup(shadowsGroup, "Hill_Foot_Contact_Shadows");
                MapShadowBuilderHelper.PlaceContactStrip(cliffAO, "HillAO_NW", cliffShadowSp, shadowCtrl.contactShadowMaterial, -34f, -2f,  15.1f, 0.78f);
                MapShadowBuilderHelper.PlaceContactStrip(cliffAO, "HillAO_NE", cliffShadowSp, shadowCtrl.contactShadowMaterial,   3f, 33f,  15.1f, 0.78f);
                MapShadowBuilderHelper.PlaceContactStrip(cliffAO, "HillAO_SW", cliffShadowSp, shadowCtrl.contactShadowMaterial, -31f,-14f, -21.9f, 0.78f);
            }

            // Strip unwanted shadows from VFX, flat pads, ground roots, warning rings, crystals, briars & seal overlays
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
                        || goName.Contains("Halo")
                        || goName.Contains("Overlay")
                        || goName.Contains("Curtain")
                        || goName.Contains("Crystal")
                        || goName.Contains("RootBarrier")
                        || goName.Contains("WaystoneDais")
                        || goName.Contains("Sigil")
                        || spName.Contains("shrine_pad")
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

            // 2. RESTORE DEDICATED CHAPTER 2 WIND-SWAY SHADER POST-SHADOW PASS!
            int swayCount = 0;
            for (int r = 0; r < propRoots.Length; r++)
            {
                swayCount += Chapter2SceneBuilderHelper.ApplyChapter2FoliageSwayPostPass(propRoots[r], _ch2FoliageSwayMat);
            }

            // 3. Dedicated Chapter 2 Dappled Canopy Shadows + Twilight Mist Shader Overlay (72x56 coverage!)
            if (_sprites.TryGetValue("fx_white_4x4", out Sprite whiteSp))
            {
                Material atmoMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                    "Mat_Ch2_WhisperingAtmosphere_Map2A", "ThungLungVanMoc/2D/Chapter2_WhisperingAtmosphere");
                if (atmoMat != null)
                {
                    atmoMat.SetColor("_CanopyShadowTint", new Color(0.46f, 0.60f, 0.66f, 1f));
                    atmoMat.SetColor("_MistTint", new Color(0.58f, 0.46f, 0.78f, 1f));
                    atmoMat.SetFloat("_CanopyOpacity", 0.28f);
                    atmoMat.SetFloat("_MistOpacity", 0.20f);
                    atmoMat.SetFloat("_NoiseScale", 0.072f);
                    atmoMat.SetVector("_DriftSpeed", new Vector4(0.18f, 0.05f, 0f, 0f));
                    atmoMat.SetFloat("_EdgeShade", 0.26f);
                    atmoMat.SetVector("_MapHalfSize", new Vector4(35.0f, 27.0f, 0f, 0f));
                    atmoMat.SetVector("_ClearAnchorA", new Vector4(CampfirePos.x, CampfirePos.y, 0f, 0f));
                    atmoMat.SetVector("_ClearAnchorB", new Vector4(0.6f, -2.2f, 0f, 0f));
                    EditorUtility.SetDirty(atmoMat);

                    GameObject mistObj = new GameObject("Map2A_CanopyAndMist_Overlay");
                    mistObj.transform.SetParent(atmosphereGroup, false);
                    mistObj.transform.position = Vector3.zero;
                    mistObj.transform.localScale = new Vector3(76f, 60f, 1f);
                    SpriteRenderer msr = mistObj.AddComponent<SpriteRenderer>();
                    msr.sprite = whiteSp;
                    msr.sharedMaterial = atmoMat;
                    msr.color = Color.white;
                    msr.sortingLayerName = "Canopy";
                    msr.sortingOrder = 6;
                }
            }

            // 4. FAKE 2.5D FOREST DEPTH & SCREEN-EDGE PARALLAX (Overhanging Foreground Canopy Boughs + Diagonal Volumetric Light Shafts!)
            GameObject depthObj = new GameObject("Chapter2_Pseudo25D_Depth");
            depthObj.transform.SetParent(atmosphereGroup, false);
            Chapter2Pseudo25DDepth depth = depthObj.AddComponent<Chapter2Pseudo25DDepth>();
            _sprites.TryGetValue("ch2_fg_canopy_bough_l", out Sprite boughL);
            _sprites.TryGetValue("ch2_fg_canopy_bough_r", out Sprite boughR);
            _sprites.TryGetValue("ch2_vfx_light_shaft", out Sprite shaftSp);
            Vector3[] shaftPositions =
            {
                new Vector3( -3.5f, -17.5f, 0f),
                new Vector3(  1.2f,  -8.5f, 0f),
                new Vector3( -1.8f,  -1.2f, 0f),
                new Vector3(  3.4f,   5.8f, 0f),
                new Vector3(-16.5f,   0.4f, 0f),
                new Vector3(-25.4f,   9.4f, 0f),
                new Vector3( 17.8f,   6.0f, 0f),
                new Vector3( 25.4f,  13.0f, 0f),
                new Vector3( 19.2f, -14.8f, 0f),
                new Vector3(  0.6f,  22.6f, 0f)
            };
            depth.Configure(boughL, boughR, shaftSp, shaftPositions);

            // 5. Ambient drifting mist wisps, glowing emerald-violet spores & falling withered leaves across 72x56!
            Material alphaMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: false);
            Material addMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: true);

            GameObject fxHost = new GameObject("Chapter2_Forest_AtmosphereFX");
            fxHost.transform.SetParent(atmosphereGroup, false);
            ParticleSystem psMist = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_VoidMistDrifts", alphaMat, "AtmosphereFX", 6);
            ParticleSystem psSpores = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_CorruptedSpores", addMat, "AtmosphereFX", 8);
            ParticleSystem psLeaves = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_WitheredLeaves", alphaMat, "AtmosphereFX", 9);

            Chapter2ForestAtmosphereFX fx = fxHost.AddComponent<Chapter2ForestAtmosphereFX>();
            fx.Configure(psMist, psSpores, psLeaves, new Vector2(64f, 48f));

            return swayCount;
        }

        #endregion

        #region 07_Interactables_And_Spawns (Campfire, Intro Trigger, Waystone Portals & Brand-New Chapter 2 Monsters!)

        private static void BuildInteractablesSpawnsAndEnemies(Transform parent)
        {
            Transform spawns = Chapter2SceneBuilderHelper.CreateGroup(parent, "Player_Spawns");
            Chapter2SceneBuilderHelper.CreateMarker(spawns, Chapter2Constants.SpawnFromMap1D, SpawnFromMap1DPos);
            Chapter2SceneBuilderHelper.CreateMarker(spawns, Chapter2Constants.SpawnFromMap2B, new Vector3(0.5f, 19.4f, 0f));

            // 1. Campfire Checkpoint (4-slot Save/Load/Teleport)
            Chapter2SceneBuilderHelper.PlaceCampfireCheckpoint(
                parent,
                spawns,
                CheckpointManager.OutskirtsCh2CheckpointId,
                "Rìa Rừng Thì Thầm",
                Chapter2Constants.SceneMap2A,
                Chapter2Constants.SpawnCheckpointMap2A,
                CampfirePos,
                isPreBoss: false);

            // 1b. Chapter 2 Wandering Merchant ("Lão Du Thương Mộc Hiên") camp beside the entry Campfire!
            Chapter2SceneBuilderHelper.PlaceWanderingMerchantOutpost(
                parent,
                Merchant2APos,
                Merchant2AWagonPos,
                _sprites,
                _cleanPropLitMat,
                isMap2CForwardOutpost: false);

            // 2. Opening Ancient Sword Resonance Trigger
            Transform triggers = Chapter2SceneBuilderHelper.CreateGroup(parent, "Story_Triggers");
            GameObject introObj = new GameObject("Trigger_SwordResonance_Intro");
            introObj.transform.SetParent(triggers, false);
            introObj.transform.position = IntroTriggerPos;
            BoxCollider2D introCol = introObj.AddComponent<BoxCollider2D>();
            introCol.isTrigger = true;
            introCol.size = new Vector2(10.0f, 2.4f);
            introObj.AddComponent<WhisperingOutskirtsIntroTrigger>();

            // 3. Zero-Overlap Carved Waystone Dais Portals (100% UGUI)
            Transform portals = Chapter2SceneBuilderHelper.CreateGroup(parent, "Scene_Portals");

            Chapter2SceneBuilderHelper.PlaceChapter2Portal(
                portals,
                "Portal_To_Map1D",
                PortalToMap1DPos,
                new Vector2(2.6f, 1.8f),
                targetScene: "Map1C_TempleGate",
                targetSpawnMarker: "Spawn_FromMap1D",
                requireInteract: true,
                promptLabel: "[E] Quay lại Cổng Đền (Chương 1)",
                placeholderMessage: "Không tìm thấy scene Map1C_TempleGate!",
                sprites: _sprites,
                addWaystoneDais: true,
                glowColor: new Color(0.72f, 0.56f, 0.98f, 0.85f));

            Chapter2SceneBuilderHelper.PlaceChapter2Portal(
                portals,
                "Portal_To_Map2B",
                PortalToMap2BPos,
                new Vector2(2.6f, 1.8f),
                targetScene: Chapter2Constants.SceneMap2B,
                targetSpawnMarker: Chapter2Constants.SpawnFromMap2A,
                requireInteract: true,
                promptLabel: "[E] Tiến vào Rừng Sâu Thì Thầm (Map 2B)",
                placeholderMessage: "Rừng Sâu Thì Thầm (Map 2B) chưa được xây dựng trong bản hiện tại — phong ấn đã mở sẵn cho chặng kế tiếp!",
                sprites: _sprites,
                addWaystoneDais: true,
                glowColor: new Color(0.32f, 0.98f, 0.74f, 0.88f));

            // 4. Brand-New Chapter 2 Forest Monster Spawner (Enemy_BrambleStalker & Enemy_SporeWraith — ZERO Chapter 1 enemies!)
            GameObject stalkerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.EnemyBrambleStalkerPrefabPath);
            GameObject wraithPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2SceneBuilderHelper.EnemySporeWraithPrefabPath);

            GameObject spawnerObj = new GameObject("Random_Enemy_Spawner_Map2A");
            spawnerObj.transform.SetParent(parent, false);
            RandomEnemySpawner spawner = spawnerObj.AddComponent<RandomEnemySpawner>();
            spawner.ConfigureForMap2A(stalkerPrefab, wraithPrefab);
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
                Debug.LogWarning($"[BuildMap2AEditor] Missing sprite '{spriteName}' for {name}");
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
            sr.sharedMaterial = _cleanPropLitMat;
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
