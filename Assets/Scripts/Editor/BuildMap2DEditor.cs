using System;
using System.Collections.Generic;
using ThungLungVanMoc.Chapter2;
using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Unity 6.3 LTS Scene Builder for Map 2D ("Thánh Địa Cổ Thụ — Đấu Trường Boss", Chapter 2 Climax):
    /// - Spacious Circular Druid Sanctuary Boss Arena (playable radius 12.0u, centered at (0, 0.5))
    ///   beneath the monumental multi-layered Central World Tree Heart Trunk &amp; towering dual-layer swaying canopy.
    /// - Boss Hộ Vệ Cổ Thụ (AncientTreeGuardianBoss): 3-Phase Soulslike Boss with EXACT 64-PPU &amp; height parity
    ///   to Chapter 1 Boss Guardian v2 (256x208 @ 64 PPU, pivot 18/208, localScale 1.42x = ~3.25u tall!).
    /// - Dynamic Corrupted -&gt; Restored Sunlit Sanctuary transformation (AncientTreeArenaAtmosphere) driven by
    ///   AncientTreeVictoryCutscene (+400 EXP, First Elemental Wood Resonance "+8 ATK", golden sunbeams through canopy,
    ///   and opens Silver-Aqua Chapter 3 Mirror-Lake Portal "Hồ Gương — Map 3A").
    /// </summary>
    public static class BuildMap2DEditor
    {
        public const string ScenePath = "Assets/Scenes/Map2D_AncientTreeArena.unity";
        private const string SrcTiles1C = "Assets/Tilemaps/MocKheTempleGate64";
        private const string SrcTiles1B = "Assets/Tilemaps/MocKheSwordGlade64";
        private const string SrcTiles1A = "Assets/Tilemaps/MocKheVillage64";

        private const int MinX = -24;
        private const int MaxX =  24;
        private const int MinY = -20;
        private const int MaxY =  22;

        private static readonly Vector2 ArenaCenter       = new Vector2(0f, 0.5f);
        private const float ArenaPlayableRadius           = 12.0f;

        private static readonly Vector3 PlayerSpawnPos    = new Vector3( 0.0f, -7.8f, 0f);
        private static readonly Vector3 ReturnSpawn3APos  = new Vector3( 0.0f,  6.2f, 0f);
        private static readonly Vector3 PortalToMap2CPos  = new Vector3( 0.0f,-10.2f, 0f);
        private static readonly Vector3 BossSpawnPos      = new Vector3( 0.0f,  3.1f, 0f);
        private static readonly Vector3 CentralTreePos    = new Vector3( 0.0f, 11.4f, 0f);
        private static readonly Vector3 HeartAltarPos     = new Vector3( 0.0f, 10.1f, 0f);
        private static readonly Vector3 PortalToMap3APos  = new Vector3( 0.0f,  8.1f, 0f);
        private static readonly Vector3 PostCampfirePos   = new Vector3(-5.8f,  5.6f, 0f);

        private static Dictionary<string, Sprite> _sprites;
        private static Material _ch2FoliageSwayMat;
        private static Material _cleanPropLitMat;

        [MenuItem("ThungLungVanMoc/Chapter 2/4. Build Map 2D (Ancient Tree Boss Arena)", priority = 23)]
        public static void BuildMap2D()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Map 2D (Ancient Tree Arena)", "Slicing 64-PPU Boss, 32-PPU VFX & Arena sprites...", 0.14f);
                Chapter2SceneBuilderHelper.EnsureAllChapter2Folders();
                _sprites = Chapter2SceneBuilderHelper.LoadReadOnlySpriteLibrary();
                Chapter2SceneBuilderHelper.EnsureChapter2GameplayPrefabs(_sprites);

                PrepareMaterials();

                EditorUtility.DisplayProgressBar("Build Map 2D (Ancient Tree Arena)", "Creating circular sanctuary scaffold & lighting...", 0.28f);
                Chapter2SceneBuilderHelper.SceneScaffold sc = Chapter2SceneBuilderHelper.CreateChapter2SceneScaffold(
                    cameraMinBounds: new Vector2(-18.5f, -15.5f),
                    cameraMaxBounds: new Vector2( 18.5f,  20.5f),
                    backgroundColor: new Color(8f / 255f, 13f / 255f, 20f / 255f, 1f),
                    globalLightColor: new Color(0.62f, 0.72f, 0.84f, 1f),
                    globalLightIntensity: 0.80f,
                    defaultPlayerSpawn: PlayerSpawnPos);

                EditorUtility.DisplayProgressBar("Build Map 2D (Ancient Tree Arena)", "Painting circular sanctuary floor & 28-segment ring collider...", 0.44f);
                BuildCircularArenaTilemapsAndBoundary(sc.Grp01Grid.transform);

                EditorUtility.DisplayProgressBar("Build Map 2D (Ancient Tree Arena)", "Raising Central World Tree, Heart Altar, Braziers & Portals...", 0.60f);
                ArenaRefs refs = BuildSanctuaryStructuresAndAltar(sc.Grp02Structures.transform, sc.Grp07Interactables.transform);

                EditorUtility.DisplayProgressBar("Build Map 2D (Ancient Tree Arena)", "Planting encircling ancient forest perimeter...", 0.74f);
                int treeCount = BuildSurroundingAncientForest(sc.Grp03Nature.transform);

                EditorUtility.DisplayProgressBar("Build Map 2D (Ancient Tree Arena)", "Wiring shadows, wind sway, Void mist & restored sunbeams...", 0.86f);
                AtmoRefs atmoRefs = BuildAtmosphereShadowsAndSunbeams(
                    sc.Grp05Shadows.transform,
                    sc.Grp06Atmosphere.transform,
                    sc.Grp02Structures.transform,
                    sc.Grp03Nature.transform);

                // Attach & wire AncientTreeArenaAtmosphere
                GameObject atmoCtrlGo = new GameObject("Map2D_ArenaAtmosphereController");
                atmoCtrlGo.transform.SetParent(sc.Grp06Atmosphere.transform, false);
                AncientTreeArenaAtmosphere atmo = atmoCtrlGo.AddComponent<AncientTreeArenaAtmosphere>();
                _sprites.TryGetValue("ch2d_arena_seal_corrupted", out Sprite spFloorCorrupt);
                _sprites.TryGetValue("ch2d_arena_seal_restored", out Sprite spFloorRestored);
                _sprites.TryGetValue("ch2d_heart_altar_corrupted", out Sprite spAltarCorrupt);
                _sprites.TryGetValue("ch2d_heart_altar_restored", out Sprite spAltarRestored);
                atmo.Configure(
                    sc.GlobalLight,
                    atmoRefs.VoidMistRenderer,
                    atmoRefs.VoidAtmosphereFxRoot,
                    refs.FloorSealSr,
                    spFloorCorrupt,
                    spFloorRestored,
                    refs.HeartAltarSr,
                    spAltarCorrupt,
                    spAltarRestored,
                    refs.HeartAltarLight,
                    atmoRefs.SunbeamsRoot,
                    atmoRefs.SunbeamRenderers,
                    atmoRefs.RestoredPetalsPs,
                    refs.SouthCombatBarrier,
                    refs.NorthChapter3PortalRoot,
                    refs.PostBossCampfireRoot);

                EditorUtility.DisplayProgressBar("Build Map 2D (Ancient Tree Arena)", "Spawning 3-Phase Boss Hộ Vệ Cổ Thụ & saving scene...", 0.94f);
                BuildAncientTreeBoss(sc.Grp07Interactables.transform, atmo);

                // Save scene & register in EditorBuildSettings
                EditorSceneManager.SaveScene(sc.Scene, ScenePath);
                Chapter2SceneBuilderHelper.EnsureSceneInBuildSettings(ScenePath);
                AssetDatabase.SaveAssets();

                Debug.Log($"[BuildMap2DEditor] Built {ScenePath} cleanly! Surrounding ancient trees={treeCount}, 3-Phase Boss Hộ Vệ Cổ Thụ (256x208 @ 64 PPU, 1.42x) & Victory Cutscene wired.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void PrepareMaterials()
        {
            _cleanPropLitMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                "Mat_Ch2_PropLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
            _ch2FoliageSwayMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                "Mat_Ch2_WhisperingFoliageSway", "ThungLungVanMoc/2D/Chapter2_WhisperingFoliageSway");
            if (_ch2FoliageSwayMat != null)
            {
                _ch2FoliageSwayMat.SetFloat("_SwaySpeed", 1.35f);
                _ch2FoliageSwayMat.SetFloat("_SwayAmount", 0.042f);
                _ch2FoliageSwayMat.SetFloat("_SwayPhaseScale", 0.65f);
                _ch2FoliageSwayMat.SetFloat("_GustAmount", 0.024f);
                _ch2FoliageSwayMat.SetFloat("_StripBakedShadow", 0f);
                EditorUtility.SetDirty(_ch2FoliageSwayMat);
            }
        }

        #region 01_Grid_And_Tilemaps (Circular Druid Sanctuary Arena Floor & Airtight 28-Segment Ring Collider)

        private static void BuildCircularArenaTilemapsAndBoundary(Transform parent)
        {
            Color forestGrassTint  = new Color(0.42f, 0.64f, 0.56f, 1f);
            Color arenaEarthTint   = new Color(0.56f, 0.62f, 0.58f, 1f);
            Color ruinFloorTint    = new Color(0.76f, 0.90f, 0.84f, 1f);

            Tile[] grassTiles =
            {
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2D_Grass_0", $"{SrcTiles1B}/Tile_glade_grass_r0c0.asset", forestGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2D_Grass_1", $"{SrcTiles1B}/Tile_glade_grass_r0c1.asset", forestGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2D_Grass_2", $"{SrcTiles1B}/Tile_glade_grass_r0c2.asset", forestGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2D_Grass_3", $"{SrcTiles1B}/Tile_glade_grass_r1c0.asset", forestGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2D_Grass_4", $"{SrcTiles1B}/Tile_glade_grass_r1c1.asset", forestGrassTint),
                Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2D_Grass_5", $"{SrcTiles1B}/Tile_glade_grass_r1c2.asset", forestGrassTint)
            };
            Tile pebbleTurf  = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2D_Pebble", $"{SrcTiles1B}/Tile_glade_pebble_turf.asset", arenaEarthTint);
            Tile dirtCenter  = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2D_DirtCenter", $"{SrcTiles1A}/Tile_dirt_road_r1c1.asset", arenaEarthTint);
            Tile ruinMossy   = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2D_RuinMossy", $"{SrcTiles1C}/Tile_floor_mossy.asset", ruinFloorTint);
            Tile ruinCracked = Chapter2SceneBuilderHelper.GetOrCreateChapter2Tile("Tile_Ch2D_RuinCracked", $"{SrcTiles1C}/Tile_floor_void_cracked.asset", ruinFloorTint);

            GameObject gridObj = new GameObject("Grid");
            gridObj.transform.SetParent(parent, false);
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            Tilemap groundTm = CreateTilemapLayer(gridObj.transform, "Tilemap_Ground",       "Ground",       0, _cleanPropLitMat);
            Tilemap detailTm = CreateTilemapLayer(gridObj.transform, "Tilemap_GroundDetail", "GroundDetail", 1, _cleanPropLitMat);

            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), ArenaCenter);
                    int h = Mathf.Abs(HashInt(x, y));

                    groundTm.SetTile(cell, grassTiles[h % grassTiles.Length]);

                    // Smooth circular Ancient Sanctuary stonework plaza (dist <= 9.6u) transitioning cleanly into dark forest turf!
                    if (dist <= 9.6f)
                    {
                        detailTm.SetTile(cell, ((x + y) & 1) == 0 ? ruinMossy : ruinCracked);
                    }
                    else if (dist <= 11.2f && (h % 4 == 0))
                    {
                        detailTm.SetTile(cell, pebbleTurf);
                    }
                }
            }

            // Smooth airtight 32-segment circular EdgeCollider2D ring keeping Aren & Boss strictly inside circular arena!
            GameObject ringGo = new GameObject("Arena_CircularBoundary_Collider");
            ringGo.transform.SetParent(parent, false);
            EdgeCollider2D edge = ringGo.AddComponent<EdgeCollider2D>();
            const int segs = 32;
            Vector2[] pts = new Vector2[segs + 1];
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                pts[i] = ArenaCenter + new Vector2(Mathf.Cos(a) * ArenaPlayableRadius, Mathf.Sin(a) * (ArenaPlayableRadius - 0.65f));
            }
            edge.points = pts;
            edge.edgeRadius = 0.25f;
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

        #region 02_Buildings_And_Structures (Central World Tree, Heart Altar, Circular Ring, Braziers & Portals)

        private struct ArenaRefs
        {
            public SpriteRenderer FloorSealSr;
            public SpriteRenderer HeartAltarSr;
            public Light2D HeartAltarLight;
            public GameObject SouthCombatBarrier;
            public GameObject NorthChapter3PortalRoot;
            public GameObject PostBossCampfireRoot;
        }

        private static ArenaRefs BuildSanctuaryStructuresAndAltar(Transform parent, Transform interactablesParent)
        {
            ArenaRefs refs = default;

            // 1. Central Arena Corrupted -> Restored Floor Root Seal Mosaic (Native 1:1 512x384 @ 64 PPU, ZERO pixel upscale!)
            if (_sprites.TryGetValue("ch2d_arena_seal_corrupted", out Sprite floorCorruptSp))
            {
                GameObject sealGo = new GameObject("Arena_CentralRootSeal_Floor");
                sealGo.transform.SetParent(parent, false);
                sealGo.transform.position = new Vector3(ArenaCenter.x, ArenaCenter.y, 0f);
                sealGo.transform.localScale = Vector3.one;
                SpriteRenderer fsr = sealGo.AddComponent<SpriteRenderer>();
                fsr.sprite = floorCorruptSp;
                if (_cleanPropLitMat != null) fsr.sharedMaterial = _cleanPropLitMat;
                fsr.sortingLayerName = "GroundDetail";
                fsr.sortingOrder = 3;
                refs.FloorSealSr = fsr;
            }

            // 2. Monumental Multi-Layer Central World Tree towering behind the Northern Arena Rim!
            const float worldTreeScale = 1.32f;
            if (_sprites.TryGetValue("ch2c_worldtree_ground_roots", out Sprite gRootsSp))
            {
                GameObject grGo = new GameObject("WorldTree_GroundRootsAndThreshold");
                grGo.transform.SetParent(parent, false);
                grGo.transform.position = CentralTreePos;
                grGo.transform.localScale = new Vector3(worldTreeScale, worldTreeScale, 1f);
                SpriteRenderer sr = grGo.AddComponent<SpriteRenderer>();
                sr.sprite = gRootsSp;
                if (_cleanPropLitMat != null) sr.sharedMaterial = _cleanPropLitMat;
                sr.sortingLayerName = "GroundDetail";
                sr.sortingOrder = 3;
            }
            if (_sprites.TryGetValue("ch2c_worldtree_hollow_interior", out Sprite hollowSp))
            {
                GameObject hGo = new GameObject("WorldTree_HollowInterior");
                hGo.transform.SetParent(parent, false);
                hGo.transform.position = CentralTreePos;
                hGo.transform.localScale = new Vector3(worldTreeScale, worldTreeScale, 1f);
                SpriteRenderer sr = hGo.AddComponent<SpriteRenderer>();
                sr.sprite = hollowSp;
                if (_cleanPropLitMat != null) sr.sharedMaterial = _cleanPropLitMat;
                sr.sortingLayerName = "GroundDetail";
                sr.sortingOrder = 5;
            }
            if (_sprites.TryGetValue("ch2c_worldtree_trunk_front", out Sprite trunkSp))
            {
                GameObject tGo = new GameObject("CentralWorldTree_TrunkMonument");
                tGo.transform.SetParent(parent, false);
                tGo.transform.position = CentralTreePos;
                tGo.transform.localScale = new Vector3(worldTreeScale, worldTreeScale, 1f);
                SpriteRenderer sr = tGo.AddComponent<SpriteRenderer>();
                sr.sprite = trunkSp;
                if (_cleanPropLitMat != null) sr.sharedMaterial = _cleanPropLitMat;
                sr.sortingLayerName = "Y_Sorted";
                sr.sortingOrder = 0;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
            }
            if (_sprites.TryGetValue("ch2c_worldtree_canopy_crown", out Sprite canopySp))
            {
                GameObject crownRig = new GameObject("WorldTree_CanopyCrown_Rig");
                crownRig.transform.SetParent(parent, false);
                crownRig.transform.position = CentralTreePos;

                GameObject bCan = new GameObject("WorldTree_CanopyBack");
                bCan.transform.SetParent(crownRig.transform, false);
                bCan.transform.localPosition = new Vector3(0f, 5.20f, 0f);
                bCan.transform.localScale = new Vector3(worldTreeScale * 1.12f, worldTreeScale * 1.08f, 1f);
                SpriteRenderer bSr = bCan.AddComponent<SpriteRenderer>();
                bSr.sprite = canopySp;
                bSr.color = new Color(0.68f, 0.78f, 0.84f, 1f);
                bSr.sortingLayerName = "Props_High";
                bSr.sortingOrder = 2;

                GameObject fCan = new GameObject("WorldTree_CanopyFront");
                fCan.transform.SetParent(crownRig.transform, false);
                fCan.transform.localPosition = new Vector3(0f, 4.65f, 0f);
                fCan.transform.localScale = new Vector3(worldTreeScale * 1.04f, worldTreeScale * 1.02f, 1f);
                SpriteRenderer fSr = fCan.AddComponent<SpriteRenderer>();
                fSr.sprite = canopySp;
                fSr.color = Color.white;
                fSr.sortingLayerName = "Props_High";
                fSr.sortingOrder = 4;
            }

            // 3. Central Heart Root Seal Altar (SortingGroup Y_Sorted:0 so Boss & Aren ALWAYS sort cleanly IN FRONT when south of altar!)
            //    Equipped with multi-layered radiating spiritual aura FX ("khí tức phát sáng tỏa ra")!
            if (_sprites.TryGetValue("ch2d_heart_altar_corrupted", out Sprite altarSp))
            {
                GameObject altarGo = new GameObject("Heart_RootSeal_Altar");
                altarGo.transform.SetParent(parent, false);
                altarGo.transform.position = HeartAltarPos;
                altarGo.transform.localScale = new Vector3(1.18f, 1.18f, 1f);

                // SortingGroup at Y_Sorted order 0 locks ALL child aura layers to altar's base Y (10.10)
                // -> Draws cleanly IN FRONT OF World Tree (11.40) and cleanly BEHIND Boss & Aren (Y < 10.10)!
                SortingGroup altarSg = altarGo.AddComponent<SortingGroup>();
                altarSg.sortingLayerName = "Y_Sorted";
                altarSg.sortingOrder = 0;

                BoxCollider2D col = altarGo.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.85f, 0.85f);
                col.offset = new Vector2(0f, 0.35f);

                Shader additiveSh = Shader.Find("ThungLungVanMoc/2D/Map1C_AdditiveParticle") ?? Shader.Find("Sprites/Default");
                Material altarAuraMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material("Mat_Ch2D_AltarAuraAdd", additiveSh != null ? additiveSh.name : "Sprites/Default");
                if (altarAuraMat != null && altarAuraMat.HasProperty("_HdrGain")) altarAuraMat.SetFloat("_HdrGain", 1.35f);

                _sprites.TryGetValue("vfx_glow_disc", out Sprite glowDiscSp);
                _sprites.TryGetValue("vfx_magic_circle", out Sprite magicCircleSp);
                _sprites.TryGetValue("ch2d_vfx_root_seal_burst", out Sprite burstRingSp);
                if (burstRingSp == null) burstRingSp = magicCircleSp;

                // Layer -3: Breathing radial ground energy pool under plinth
                SpriteRenderer groundPoolSr = CreateAltarFxLayer(altarGo.transform, "AltarAura_GroundPool", glowDiscSp, altarAuraMat, new Vector3(0f, 0.14f, 0f), new Vector3(1.75f, 1.0f, 1f), -3, new Color(0.76f, 0.30f, 1.0f, 0.34f));

                // Layer -2: Soft wide atmospheric outer aura bloom radiating behind the Heart Crystal (no baked purple pentagram!)
                SpriteRenderer backCoronaSr = CreateAltarFxLayer(altarGo.transform, "AltarAura_BackCorona", glowDiscSp, altarAuraMat, new Vector3(0f, 1.24f, 0f), new Vector3(2.55f, 2.55f, 1f), -2, new Color(0.74f, 0.28f, 1.0f, 0.34f));

                // Layer -1: Intense breathing spiritual luminescence halo directly embracing the floating crystal
                SpriteRenderer spiritHaloSr = CreateAltarFxLayer(altarGo.transform, "AltarAura_SpiritHalo", glowDiscSp, altarAuraMat, new Vector3(0f, 1.24f, 0f), new Vector3(1.52f, 1.88f, 1f), -1, new Color(0.92f, 0.52f, 1.0f, 0.58f));

                // Layer 0: Main carved mossy stone & Heart Crystal visual
                GameObject altarVisGo = new GameObject("HeartAltarVisual");
                altarVisGo.transform.SetParent(altarGo.transform, false);
                SpriteRenderer asr = altarVisGo.AddComponent<SpriteRenderer>();
                asr.sprite = altarSp;
                if (_cleanPropLitMat != null) asr.sharedMaterial = _cleanPropLitMat;
                asr.sortingLayerName = "Y_Sorted";
                asr.sortingOrder = 0;
                asr.spriteSortPoint = SpriteSortPoint.Pivot;

                // Layer +1: Twin staggered concentric expanding aura rings ("khí tức tỏa ra"!)
                SpriteRenderer ringA = CreateAltarFxLayer(altarGo.transform, "AltarAura_PulseRingA", burstRingSp, altarAuraMat, new Vector3(0f, 1.24f, 0f), Vector3.one * 0.6f, 1, new Color(0.95f, 0.56f, 1.0f, 0.45f));
                SpriteRenderer ringB = CreateAltarFxLayer(altarGo.transform, "AltarAura_PulseRingB", burstRingSp, altarAuraMat, new Vector3(0f, 1.24f, 0f), Vector3.one * 1.0f, 1, new Color(0.76f, 0.30f, 1.0f, 0.25f));

                // Layer +2: Luminous diamond core gleam right over crystal heart
                SpriteRenderer coreGleamSr = CreateAltarFxLayer(altarGo.transform, "AltarAura_CoreGleam", glowDiscSp, altarAuraMat, new Vector3(0f, 1.24f, 0f), new Vector3(0.66f, 0.85f, 1f), 2, new Color(1.0f, 0.84f, 1.0f, 0.68f));

                // Layer +3 (inside SortingGroup!): Additive rising & radiating spirit motes
                Material addPartMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: true);
                ParticleSystem motesPs = Chapter2SceneBuilderHelper.CreateSafeParticleChild(altarGo.transform, "PS_AltarAuraMotes", addPartMat, "Y_Sorted", 3);
                motesPs.transform.localPosition = new Vector3(0f, 1.18f, 0f);
                var mm = motesPs.main;
                mm.loop = true;
                mm.playOnAwake = true;
                mm.simulationSpace = ParticleSystemSimulationSpace.Local;
                mm.maxParticles = 64;
                mm.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.7f);
                mm.startSpeed = new ParticleSystem.MinMaxCurve(0.32f, 0.82f);
                mm.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.22f);
                mm.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.78f, 0.34f, 1.0f, 0.90f),
                    new Color(1.0f, 0.84f, 1.0f, 0.96f));
                var em = motesPs.emission;
                em.enabled = true;
                em.rateOverTime = 26f;
                var sh = motesPs.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 0.42f;
                var vel = motesPs.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.Local;
                vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
                vel.y = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
                vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(0.55f, 1.20f);
                vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.radial = new ParticleSystem.MinMaxCurve(0.24f, 0.56f);
                var colLife = motesPs.colorOverLifetime;
                colLife.enabled = true;
                Gradient grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.22f), new GradientAlphaKey(0f, 1f) });
                colLife.color = new ParticleSystem.MinMaxGradient(grad);
                var szLife = motesPs.sizeOverLifetime;
                szLife.enabled = true;
                szLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.18f));

                GameObject lGo = new GameObject("HeartAltarLight2D");
                lGo.transform.SetParent(altarGo.transform, false);
                lGo.transform.localPosition = new Vector3(0f, 1.22f, 0f);
                Light2D al = lGo.AddComponent<Light2D>();
                al.lightType = Light2D.LightType.Point;
                al.color = new Color(0.76f, 0.30f, 1.0f, 1f);
                al.intensity = 1.28f;
                al.pointLightInnerRadius = 0.72f;
                al.pointLightOuterRadius = 6.2f;

                HeartRootSealAltarFx altarFx = altarGo.AddComponent<HeartRootSealAltarFx>();
                altarFx.Configure(groundPoolSr, backCoronaSr, spiritHaloSr, ringA, ringB, coreGleamSr, al, motesPs);

                refs.HeartAltarSr = asr;
                refs.HeartAltarLight = al;
            }

            // 4. Circular Perimeter Ancient Root Walls & 6 Static Jade Spirit-Fire Braziers framing the Arena!
            Transform ringGrp = Chapter2SceneBuilderHelper.CreateGroup(parent, "CircularArena_RootPerimeter");
            if (_sprites.TryGetValue("ch2d_perimeter_root_wall", out Sprite rootWallSp))
            {
                int wallCount = 16;
                for (int i = 0; i < wallCount; i++)
                {
                    float deg = (i / (float)wallCount) * 360f;
                    // Leave North (65..115 deg for Central World Tree) & South (255..285 deg for entry) cleanly framed!
                    if ((deg >= 62f && deg <= 118f) || (deg >= 252f && deg <= 288f)) continue;
                    float rad = deg * Mathf.Deg2Rad;
                    Vector3 p = new Vector3(
                        ArenaCenter.x + Mathf.Cos(rad) * 12.65f,
                        ArenaCenter.y + Mathf.Sin(rad) * 11.95f,
                        0f);
                    GameObject rw = new GameObject($"PerimeterRootWall_{i:00}");
                    rw.transform.SetParent(ringGrp, false);
                    rw.transform.position = p;
                    rw.transform.localScale = new Vector3(1.22f, 1.22f, 1f);
                    SpriteRenderer rsr = rw.AddComponent<SpriteRenderer>();
                    rsr.sprite = rootWallSp;
                    if (_cleanPropLitMat != null) rsr.sharedMaterial = _cleanPropLitMat;
                    rsr.sortingLayerName = "Y_Sorted";
                    rsr.sortingOrder = 0;
                    rsr.spriteSortPoint = SpriteSortPoint.Pivot;
                }
            }

            Transform braziers = Chapter2SceneBuilderHelper.CreateGroup(parent, "Arena_Jade_Braziers");
            float[] brazierAngles = { 32f, 148f, 198f, 232f, 308f, 342f };
            for (int i = 0; i < brazierAngles.Length; i++)
            {
                float rad = brazierAngles[i] * Mathf.Deg2Rad;
                Vector3 bp = new Vector3(
                    ArenaCenter.x + Mathf.Cos(rad) * 10.65f,
                    ArenaCenter.y + Mathf.Sin(rad) * 9.95f,
                    0f);
                Chapter2SceneBuilderHelper.PlaceJadeBrazier(
                    braziers, $"ArenaJadeBrazier_{i + 1:00}", bp, 0.94f, _sprites, _cleanPropLitMat, 0.78f, 5.2f);
            }

            // 5. South Combat Barrier (seals return portal cleanly while Boss is engaged, opens on Dormant / Victory!)
            GameObject southBarrier = new GameObject("South_Combat_RootBarrier");
            southBarrier.transform.SetParent(parent, false);
            southBarrier.transform.position = new Vector3(0f, -8.95f, 0f);
            BoxCollider2D sbCol = southBarrier.AddComponent<BoxCollider2D>();
            sbCol.size = new Vector2(4.6f, 0.85f);
            if (_sprites.TryGetValue("ch2_seal_roots_barrier", out Sprite barSp) || _sprites.TryGetValue("ch2d_perimeter_root_wall", out barSp))
            {
                SpriteRenderer bsr = southBarrier.AddComponent<SpriteRenderer>();
                bsr.sprite = barSp;
                bsr.color = new Color(0.86f, 0.42f, 1.0f, 0.92f);
                bsr.sortingLayerName = "Y_Sorted";
                bsr.sortingOrder = 0;
                bsr.spriteSortPoint = SpriteSortPoint.Pivot;
                southBarrier.transform.localScale = new Vector3(1.15f, 0.72f, 1f);
            }
            southBarrier.SetActive(false);
            refs.SouthCombatBarrier = southBarrier;

            // 6. Player Spawns, Return Portal to Map 2C, Post-Boss Campfire & Chapter 3 Mirror-Lake Portal!
            Transform spawns = Chapter2SceneBuilderHelper.CreateGroup(interactablesParent, "Player_Spawns");
            Chapter2SceneBuilderHelper.CreateMarker(spawns, Chapter2Constants.SpawnFromMap2C, PlayerSpawnPos);
            Chapter2SceneBuilderHelper.CreateMarker(spawns, Chapter2Constants.SpawnFromMap3A, ReturnSpawn3APos);

            Transform portals = Chapter2SceneBuilderHelper.CreateGroup(interactablesParent, "Scene_Portals");
            Chapter2SceneBuilderHelper.PlaceChapter2Portal(
                portals,
                "Portal_To_Map2C",
                PortalToMap2CPos,
                new Vector2(2.6f, 1.8f),
                targetScene: Chapter2Constants.SceneMap2C,
                targetSpawnMarker: Chapter2Constants.SpawnFromMap2D,
                requireInteract: true,
                promptLabel: "[E] Quay lại Đường Vào Lõi Cổ Thụ (Map 2C)",
                placeholderMessage: "Không tìm thấy scene Map2C_RootSanctuaryApproach!",
                sprites: _sprites,
                addWaystoneDais: true,
                glowColor: new Color(0.36f, 0.98f, 0.78f, 0.88f));

            // Chapter 3 Mirror-Lake Portal ("Hồ Gương — Map 3A") — hidden until Boss Hộ Vệ Cổ Thụ is defeated!
            GameObject ch3PortalRoot = new GameObject("Chapter3_MirrorLake_PortalRoot");
            ch3PortalRoot.transform.SetParent(portals, false);
            ch3PortalRoot.transform.position = PortalToMap3APos;

            if (_sprites.TryGetValue("ch2d_chapter3_portal_dais", out Sprite ch3DaisSp))
            {
                GameObject daisGo = new GameObject("MirrorLake_PortalDais");
                daisGo.transform.SetParent(ch3PortalRoot.transform, false);
                daisGo.transform.localScale = new Vector3(1.12f, 1.12f, 1f);
                SpriteRenderer dsr = daisGo.AddComponent<SpriteRenderer>();
                dsr.sprite = ch3DaisSp;
                if (_cleanPropLitMat != null) dsr.sharedMaterial = _cleanPropLitMat;
                dsr.sortingLayerName = "GroundDetail";
                dsr.sortingOrder = 5;
            }

            Chapter2SceneBuilderHelper.PlaceChapter2Portal(
                ch3PortalRoot.transform,
                "Portal_To_Map3A",
                PortalToMap3APos,
                new Vector2(2.6f, 2.2f),
                targetScene: Chapter2Constants.SceneMap3A,
                targetSpawnMarker: "Spawn_FromMap2D",
                requireInteract: true,
                promptLabel: "[E] Bước sang Chương 3 — Hồ Gương (Map 3A)",
                placeholderMessage: "Chúc mừng bạn đã hoàn thành Chương 2: Rừng Thì Thầm! Khu vực Chương 3 — Hồ Gương (Map 3A) đang được xây dựng cho chương tiếp theo.",
                sprites: _sprites,
                addWaystoneDais: false,
                glowColor: new Color(0.56f, 0.88f, 1.0f, 0.92f));

            GameObject ch3LightGo = new GameObject("MirrorPortalLight2D");
            ch3LightGo.transform.SetParent(ch3PortalRoot.transform, false);
            Light2D mLight = ch3LightGo.AddComponent<Light2D>();
            mLight.lightType = Light2D.LightType.Point;
            mLight.color = new Color(0.54f, 0.90f, 1.0f, 1f);
            mLight.intensity = 1.15f;
            mLight.pointLightInnerRadius = 0.65f;
            mLight.pointLightOuterRadius = 4.8f;

            ch3PortalRoot.SetActive(false);
            refs.NorthChapter3PortalRoot = ch3PortalRoot;

            // Post-Boss Campfire (appears in sunlit restored sanctuary after Victory so player can save!)
            GameObject postCampHost = new GameObject("PostBoss_Sanctuary_CampfireHost");
            postCampHost.transform.SetParent(interactablesParent, false);
            Chapter2SceneBuilderHelper.PlaceCampfireCheckpoint(
                postCampHost.transform,
                spawns,
                CheckpointManager.PreBossCh2CheckpointId,
                "Thánh Địa Cổ Thụ (Đã Thanh Tẩy)",
                Chapter2Constants.SceneMap2D,
                Chapter2Constants.SpawnCheckpointMap2D,
                PostCampfirePos,
                isPreBoss: false);
            postCampHost.SetActive(false);
            refs.PostBossCampfireRoot = postCampHost;

            return refs;
        }

        #endregion

        #region 03_Nature_And_Forest (Dense Encircling Ancient Forest Perimeter Outside r=13.4u)

        private static int BuildSurroundingAncientForest(Transform parent)
        {
            System.Random rng = new System.Random(20260401);
            Transform trees = Chapter2SceneBuilderHelper.CreateGroup(parent, "Encircling_Ancient_Forest");
            Transform shrooms = Chapter2SceneBuilderHelper.CreateGroup(parent, "Arena_Biolum_Shrooms");

            string[] treePool =
            {
                "ch2_tree_ancient_willow",
                "ch2_tree_tall_pine",
                "ch2_tree_tall_pine",
                "ch2_tree_twisted_birch",
                "ch2_tree_medium_oak",
                "ch2_tree_canopy_wall"
            };

            List<Vector2> placed = new List<Vector2>(160);
            int count = 0;

            for (int gy = MinY + 1; gy <= MaxY - 1; gy += 3)
            {
                for (int gx = MinX + 1; gx <= MaxX - 1; gx += 3)
                {
                    Vector2 p = new Vector2(
                        gx + 0.5f + (float)(rng.NextDouble() - 0.5) * 1.8f,
                        gy + 0.5f + (float)(rng.NextDouble() - 0.5) * 1.8f);

                    float dist = Vector2.Distance(p, ArenaCenter);
                    // Keep circular combat arena + Central World Tree crown footprint completely open!
                    if (dist < 13.4f) continue;
                    if (Vector2.Distance(p, (Vector2)CentralTreePos) < 8.4f) continue;
                    if (Mathf.Abs(p.x) < 3.4f && p.y < -8.0f) continue; // Keep South entrance open

                    bool tooClose = false;
                    for (int i = 0; i < placed.Count; i++)
                        if (Vector2.Distance(p, placed[i]) < 2.35f) { tooClose = true; break; }
                    if (tooClose) continue;

                    string spName = treePool[rng.Next(treePool.Length)];
                    if (!_sprites.TryGetValue(spName, out Sprite sp) || sp == null) continue;
                    float sc = 0.86f + (float)rng.NextDouble() * 0.48f;

                    GameObject go = new GameObject($"ArenaTree_{count++:000}_{spName}");
                    go.transform.SetParent(trees, false);
                    go.transform.position = new Vector3(p.x, p.y, 0f);
                    go.transform.localScale = new Vector3(sc, sc, 1f);
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sp;
                    if (_cleanPropLitMat != null) sr.sharedMaterial = _cleanPropLitMat;
                    sr.sortingLayerName = "Y_Sorted";
                    sr.sortingOrder = 0;
                    sr.spriteSortPoint = SpriteSortPoint.Pivot;
                    placed.Add(p);
                }
            }

            // 6 Glowing Mushroom clusters framing the circular arena rim
            float[] shroomAngles = { 12f, 52f, 128f, 168f, 214f, 326f };
            for (int i = 0; i < shroomAngles.Length; i++)
            {
                float rad = shroomAngles[i] * Mathf.Deg2Rad;
                Vector3 spPos = new Vector3(
                    ArenaCenter.x + Mathf.Cos(rad) * 11.1f,
                    ArenaCenter.y + Mathf.Sin(rad) * 10.3f,
                    0f);
                string key = (i % 2 == 0) ? "ch2_spore_shrooms_b" : "ch2_spore_shrooms_a";
                if (!_sprites.TryGetValue(key, out Sprite sp)) continue;
                GameObject sObj = new GameObject($"ArenaShroom_{i + 1:00}");
                sObj.transform.SetParent(shrooms, false);
                sObj.transform.position = spPos;
                sObj.transform.localScale = Vector3.one * 1.08f;
                SpriteRenderer sr = sObj.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                if (_cleanPropLitMat != null) sr.sharedMaterial = _cleanPropLitMat;
                sr.sortingLayerName = "Y_Sorted";
                sr.sortingOrder = 0;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
                Color glow = (i % 2 == 0) ? new Color(0.34f, 0.98f, 0.80f, 1f) : new Color(0.78f, 0.42f, 1.0f, 1f);
                Chapter2SceneBuilderHelper.AttachPropAmbientFx(sObj, Chapter2PropFxKind.SporeMushroom, glow, 0.34f, 2.5f, new Vector3(0f, 0.34f, 0f), true);
            }

            return count;
        }

        #endregion

        #region 05_Canopy_And_Shadows & 06_Atmosphere_And_VoidFog (Shadows, Wind Sway, Mist & Restored Sunbeams!)

        private struct AtmoRefs
        {
            public SpriteRenderer VoidMistRenderer;
            public GameObject VoidAtmosphereFxRoot;
            public GameObject SunbeamsRoot;
            public SpriteRenderer[] SunbeamRenderers;
            public ParticleSystem RestoredPetalsPs;
        }

        private static AtmoRefs BuildAtmosphereShadowsAndSunbeams(
            Transform shadowsGroup,
            Transform atmosphereGroup,
            params Transform[] propRoots)
        {
            AtmoRefs r = default;

            MapShadowController shadowCtrl = Chapter2SceneBuilderHelper.BuildChapter2ShadowController(
                shadowsGroup, "Chapter2_2D", out MapShadowPreset preset2D);
            MapShadowBuilderHelper.AttachCastShadowsToSceneProps(shadowCtrl, preset2D);

            // Strip unwanted shadows from floor seals, flames, canopy, ground roots, hollow interior & portal daises
            for (int k = 0; k < propRoots.Length; k++)
            {
                SpriteRenderer[] srs = propRoots[k].GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < srs.Length; i++)
                {
                    SpriteRenderer sr = srs[i];
                    if (sr == null) continue;
                    ProjectedSpriteShadow pss = sr.GetComponent<ProjectedSpriteShadow>();
                    if (pss == null) continue;

                    string gn = sr.gameObject.name;
                    bool strip = gn.Contains("BrazierFlameVisual")
                        || gn.Contains("Arena_CentralRootSeal")
                        || gn.Contains("WorldTree_GroundRoots")
                        || gn.Contains("WorldTree_HollowInterior")
                        || gn.Contains("WorldTree_Canopy")
                        || gn.Contains("MirrorLake_PortalDais")
                        || gn.Contains("WaystoneDais")
                        || gn.Contains("Sigil");

                    if (strip)
                    {
                        Transform sc = sr.transform.Find("_CastShadow");
                        if (sc != null) UnityEngine.Object.DestroyImmediate(sc.gameObject);
                        UnityEngine.Object.DestroyImmediate(pss);
                    }
                }
            }

            // Restore dedicated Chapter 2 Wind-Sway shader on trees & World Tree canopy crown!
            for (int k = 0; k < propRoots.Length; k++)
                Chapter2SceneBuilderHelper.ApplyChapter2FoliageSwayPostPass(propRoots[k], _ch2FoliageSwayMat);

            // Corrupted Twilight Void Mist Overlay (smoothly fades to 0 when Boss is defeated!)
            if (_sprites.TryGetValue("fx_white_4x4", out Sprite whiteSp))
            {
                Material atmoMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2Material(
                    "Mat_Ch2_WhisperingAtmosphere_Map2D", "ThungLungVanMoc/2D/Chapter2_WhisperingAtmosphere");
                if (atmoMat != null)
                {
                    atmoMat.SetColor("_CanopyShadowTint", new Color(0.36f, 0.44f, 0.62f, 1f));
                    atmoMat.SetColor("_MistTint", new Color(0.68f, 0.36f, 0.92f, 1f));
                    atmoMat.SetFloat("_CanopyOpacity", 0.30f);
                    atmoMat.SetFloat("_MistOpacity", 0.28f);
                    atmoMat.SetFloat("_NoiseScale", 0.068f);
                    atmoMat.SetVector("_DriftSpeed", new Vector4(0.24f, 0.06f, 0f, 0f));
                    atmoMat.SetFloat("_EdgeShade", 0.32f);
                    atmoMat.SetVector("_MapHalfSize", new Vector4(24.0f, 20.0f, 0f, 0f));
                    atmoMat.SetVector("_ClearAnchorA", new Vector4(ArenaCenter.x, ArenaCenter.y, 0f, 0f));
                    atmoMat.SetVector("_ClearAnchorB", new Vector4(HeartAltarPos.x, HeartAltarPos.y, 0f, 0f));
                    EditorUtility.SetDirty(atmoMat);

                    GameObject mistObj = new GameObject("Map2D_VoidMist_Overlay");
                    mistObj.transform.SetParent(atmosphereGroup, false);
                    mistObj.transform.position = Vector3.zero;
                    mistObj.transform.localScale = new Vector3(52f, 46f, 1f);
                    SpriteRenderer msr = mistObj.AddComponent<SpriteRenderer>();
                    msr.sprite = whiteSp;
                    msr.sharedMaterial = atmoMat;
                    msr.color = Color.white;
                    msr.sortingLayerName = "Canopy";
                    msr.sortingOrder = 6;
                    r.VoidMistRenderer = msr;
                }
            }

            // Corrupted Ambient Spores/Mist Particle FX (disabled when sunlight returns!)
            Material alphaMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: false);
            Material addMat = Chapter2SceneBuilderHelper.GetOrCreateChapter2ParticleMaterial(additive: true);

            GameObject fxHost = new GameObject("Chapter2_BossArena_VoidAtmosphereFX");
            fxHost.transform.SetParent(atmosphereGroup, false);
            ParticleSystem psMist = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_VoidMistDrifts", alphaMat, "AtmosphereFX", 6);
            ParticleSystem psSpores = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_CorruptedSpores", addMat, "AtmosphereFX", 8);
            ParticleSystem psLeaves = Chapter2SceneBuilderHelper.CreateSafeParticleChild(fxHost.transform, "PS_WitheredLeaves", alphaMat, "AtmosphereFX", 9);
            Chapter2ForestAtmosphereFX fx = fxHost.AddComponent<Chapter2ForestAtmosphereFX>();
            fx.Configure(psMist, psSpores, psLeaves, new Vector2(30f, 26f));
            r.VoidAtmosphereFxRoot = fxHost;

            // 7 Warm Golden Volumetric Sunbeams slanting through restored canopy (activated during Victory Cutscene!)
            GameObject sunRoot = new GameObject("Restored_Golden_Sunbeams");
            sunRoot.transform.SetParent(atmosphereGroup, false);
            Vector3[] beamPos =
            {
                new Vector3(-7.5f, 11.2f, 0f),
                new Vector3(-3.2f, 13.0f, 0f),
                new Vector3( 0.2f, 14.2f, 0f),
                new Vector3( 3.8f, 12.6f, 0f),
                new Vector3( 7.6f, 10.8f, 0f),
                new Vector3(-4.5f,  4.8f, 0f),
                new Vector3( 4.2f,  4.2f, 0f)
            };
            SpriteRenderer[] beamSrs = new SpriteRenderer[beamPos.Length];
            _sprites.TryGetValue("ch2d_vfx_sunbeam_shaft", out Sprite sunSp);
            for (int i = 0; i < beamPos.Length; i++)
            {
                GameObject bGo = new GameObject($"SunbeamShaft_{i + 1:00}");
                bGo.transform.SetParent(sunRoot.transform, false);
                bGo.transform.position = beamPos[i];
                bGo.transform.localScale = new Vector3(1.55f + (i % 3) * 0.25f, 2.35f + (i % 2) * 0.35f, 1f);
                SpriteRenderer bsr = bGo.AddComponent<SpriteRenderer>();
                bsr.sprite = sunSp;
                if (addMat != null) bsr.sharedMaterial = addMat;
                bsr.color = new Color(1f, 0.96f, 0.78f, 0.42f);
                bsr.sortingLayerName = "Props_High";
                bsr.sortingOrder = 6;
                beamSrs[i] = bsr;
            }
            sunRoot.SetActive(false);
            r.SunbeamsRoot = sunRoot;
            r.SunbeamRenderers = beamSrs;

            // Drifting Sunlit Emerald & Golden Blossom Petals (activated when Root Seal revives!)
            ParticleSystem petals = Chapter2SceneBuilderHelper.CreateSafeParticleChild(
                atmosphereGroup, "PS_RestoredSunlitPetals", addMat, "Props_High", 7);
            petals.transform.position = new Vector3(0f, 11.5f, 0f);
            var pm = petals.main;
            pm.loop = true;
            pm.playOnAwake = false;
            pm.simulationSpace = ParticleSystemSimulationSpace.World;
            pm.maxParticles = 90;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(4.2f, 7.2f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            pm.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.15f);
            pm.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.56f, 1.0f, 0.68f, 0.86f),
                new Color(1.0f, 0.92f, 0.56f, 0.82f));
            var pem = petals.emission;
            pem.enabled = true;
            pem.rateOverTime = 14f;
            var psh = petals.shape;
            psh.enabled = true;
            psh.shapeType = ParticleSystemShapeType.Box;
            psh.scale = new Vector3(24f, 6f, 0.1f);
            var pvel = petals.velocityOverLifetime;
            pvel.enabled = true;
            pvel.space = ParticleSystemSimulationSpace.World;
            pvel.x = new ParticleSystem.MinMaxCurve(0.20f, 0.68f);
            pvel.y = new ParticleSystem.MinMaxCurve(-0.85f, -0.35f);
            pvel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            pvel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            pvel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            pvel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            pvel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            pvel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            pvel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            pvel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
            r.RestoredPetalsPs = petals;

            // Fake 2.5D Corner Parallax Canopy Boughs framing the circular Boss Arena
            GameObject depthObj = new GameObject("Chapter2_Pseudo25D_Depth");
            depthObj.transform.SetParent(atmosphereGroup, false);
            Chapter2Pseudo25DDepth depth = depthObj.AddComponent<Chapter2Pseudo25DDepth>();
            _sprites.TryGetValue("ch2_fg_canopy_bough_l", out Sprite boughL);
            _sprites.TryGetValue("ch2_fg_canopy_bough_r", out Sprite boughR);
            _sprites.TryGetValue("ch2_vfx_light_shaft", out Sprite shaftSp);
            depth.Configure(boughL, boughR, shaftSp, new[]
            {
                new Vector3(-7.0f,  5.5f, 0f),
                new Vector3( 7.0f,  5.5f, 0f),
                new Vector3(-5.0f, -4.5f, 0f),
                new Vector3( 5.0f, -4.5f, 0f)
            });

            return r;
        }

        #endregion

        #region 07_Interactables_And_Spawns (3-Phase Boss Hộ Vệ Cổ Thụ — Exact Parity with Ch1 Boss!)

        private static void BuildAncientTreeBoss(Transform parent, AncientTreeArenaAtmosphere atmo)
        {
            GameObject bossGo = new GameObject("Boss_AncientTreeGuardian");
            bossGo.transform.SetParent(parent, false);
            bossGo.transform.position = BossSpawnPos;

            // Ground shadow matching 1:1 64-PPU Boss colossus
            GameObject shGo = new GameObject("BossGroundShadow");
            shGo.transform.SetParent(bossGo.transform, false);
            shGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            shGo.transform.localScale = new Vector3(1.36f, 1.02f, 1f);
            SpriteRenderer shSr = shGo.AddComponent<SpriteRenderer>();
            if (_sprites.TryGetValue("vfx_glow_disc", out Sprite discSp)) shSr.sprite = discSp;
            shSr.color = new Color(0.04f, 0.06f, 0.10f, 0.78f);
            shSr.sortingLayerName = "Y_Sorted";
            shSr.sortingOrder = -2;

            // Main Full-Body Boss Visual (256x208 @ 64 PPU, EXACT 1:1 scale -> 182px colossus = 2.84u tall, ZERO pixel mismatch!)
            GameObject bodyGo = new GameObject("BossBodyVisual");
            bodyGo.transform.SetParent(bossGo.transform, false);
            bodyGo.transform.localPosition = Vector3.zero;
            bodyGo.transform.localScale = Vector3.one;
            SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
            if (_sprites.TryGetValue("treeguardian_dormant", out Sprite dormSp)) bodySr.sprite = dormSp;
            if (_cleanPropLitMat != null) bodySr.sharedMaterial = _cleanPropLitMat;
            bodySr.sortingLayerName = "Y_Sorted";
            bodySr.sortingOrder = 2;
            bodySr.spriteSortPoint = SpriteSortPoint.Pivot;

            // Boss Core Aura Light2D
            GameObject lightGo = new GameObject("BossCoreAuraLight2D");
            lightGo.transform.SetParent(bossGo.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            Light2D auraLight = lightGo.AddComponent<Light2D>();
            auraLight.lightType = Light2D.LightType.Point;
            auraLight.color = new Color(0.68f, 0.28f, 0.98f, 1f);
            auraLight.intensity = 0.85f;
            auraLight.pointLightInnerRadius = 0.55f;
            auraLight.pointLightOuterRadius = 5.4f;

            AncientTreeGuardianBoss boss = bossGo.AddComponent<AncientTreeGuardianBoss>();
            boss.ConfigureSprites(
                GetSp("treeguardian_p1_idle_0"),
                GetSp("treeguardian_p1_idle_1"),
                GetSp("treeguardian_p1_walk_0"),
                GetSp("treeguardian_p1_walk_1"),
                GetSp("treeguardian_sweep_windup"),
                GetSp("treeguardian_sweep_cleave"),
                GetSp("treeguardian_root_slam"),
                GetSp("treeguardian_spore_raise"),
                GetSp("treeguardian_p2_idle_0"),
                GetSp("treeguardian_p2_walk_0"),
                GetSp("treeguardian_p2_walk_1"),
                GetSp("treeguardian_p2_sweep_cleave"),
                GetSp("treeguardian_dormant"),
                GetSp("treeguardian_stagger"),
                GetSp("treeguardian_purified"),
                GetSp("ch2d_vfx_warning_ring"),
                GetSp("ch2d_vfx_root_spike_emerge"),
                GetSp("ch2d_vfx_root_spike_peak"),
                GetSp("ch2d_vfx_branch_cleave_arc"),
                GetSp("ch2d_vfx_spore_meteor"),
                GetSp("ch2d_vfx_spore_puddle"),
                GetSp("ch2d_vfx_root_seal_burst"));
            boss.ConfigureLinks(bodySr, shSr, auraLight, atmo);
            boss.ConfigurePortrait(GetSp("treeguardian_portrait_card"));
        }

        private static SpriteRenderer CreateAltarFxLayer(Transform parent, string name, Sprite sprite, Material mat, Vector3 localPos, Vector3 localScale, int orderInGroup, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (mat != null) sr.sharedMaterial = mat;
            sr.color = color;
            sr.sortingLayerName = "Y_Sorted";
            sr.sortingOrder = orderInGroup;
            return sr;
        }

        private static Sprite GetSp(string key)
        {
            return _sprites != null && _sprites.TryGetValue(key, out Sprite sp) ? sp : null;
        }

        private static int HashInt(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return n ^ (n >> 16);
        }

        #endregion
    }
}
