using System;
using System.Collections.Generic;
using System.IO;
using ThungLungVanMoc.Chapter2;
using ThungLungVanMoc.Systems;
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
    /// Shared reusable Editor foundation for all Chapter 2 ("Rừng Thì Thầm") scene builders
    /// (BuildMap2AEditor, BuildMap2BEditor, BuildMap2CEditor, BuildMap2DEditor).
    /// - Slices ONLY dedicated Chapter 2 PNGs (64 PPU for environment/characters, 32 PPU for VFX) — NEVER re-imports Chapter 1 PNGs!
    /// - Builds dedicated Chapter 2 materials, URP Volume, 4-sided hill tile assets, 3 gameplay prefabs &amp; 2 bespoke monster prefabs.
    /// </summary>
    public static class Chapter2SceneBuilderHelper
    {
        public const string ScriptsFolder = "Assets/Scripts/Chapter2";
        public const string PrefabsFolder = "Assets/Prefabs/Chapter2";
        public const string MaterialsFolder = "Assets/Materials/Chapter2";
        public const string TilemapsFolder = "Assets/Tilemaps/Chapter2";
        public const string MusicFolder = "Assets/Audio/Music/Chapter2";
        public const string SpritesFolder = "Assets/Sprites/Environment/Chapter2";
        public const string CharSpritesFolder = "Assets/Sprites/Characters/Chapter2";
        public const string ScenesFolder = "Assets/Scenes";

        public const string Chapter2SheetPath = SpritesFolder + "/chapter2_whispering_assets_64px.png";
        public const string Chapter2BDeepWoodsSheetPath = SpritesFolder + "/chapter2b_deepwoods_assets_64px.png";
        public const string Chapter2CApproachSheetPath = SpritesFolder + "/chapter2c_sanctuary_approach_64px.png";
        public const string Chapter2CWorldTreeMonumentPath = SpritesFolder + "/chapter2c_world_tree_monument_64px.png";
        public const string Chapter2DArenaSheetPath = SpritesFolder + "/chapter2d_ancient_arena_64px.png";
        public const string BossMap2DSheetPath = "Assets/Sprites/Boss/Map2D/boss_ancient_tree_guardian_64px.png";
        public const string BossMap2DVfxSheetPath = "Assets/Sprites/Boss/Map2D/boss_ancient_tree_vfx_32px.png";
        public const string BossMap2DAwakeningVfxPath = "Assets/Sprites/Boss/Map2D/vfx_root_seal_awakening_32px.png";
        public const string AwakeningVfxLibPath = "Assets/Resources/Chapter2AwakeningVfxLibrary.asset";
        public const string BossMap2DPortraitPath = "Assets/Sprites/Boss/Map2D/boss_ancient_tree_portrait_card.png";
        public const string Chapter2HillSheetPath = SpritesFolder + "/chapter2_forest_hill_tiles_64px.png";
        public const string Chapter2TreesSheetPath = SpritesFolder + "/chapter2_whispering_trees_64px.png";
        public const string Chapter2VfxSheetPath = SpritesFolder + "/chapter2_enemy_vfx_32px.png";
        public const string EnemyBrambleSheetPath = CharSpritesFolder + "/ch2_enemy_bramble_stalker_64px.png";
        public const string EnemySporeSheetPath = CharSpritesFolder + "/ch2_enemy_spore_wraith_64px.png";
        public const string WanderingMerchantSheetPath = CharSpritesFolder + "/ch2_wandering_merchant_64px.png";

        public const string VolumeProfilePath = MaterialsFolder + "/Profile_Chapter2_WhisperingWoods.asset";
        public const string PoisonThornPrefabPath = PrefabsFolder + "/PoisonThornHazard.prefab";
        public const string LivingSapCrystalPrefabPath = PrefabsFolder + "/LivingSapCrystal.prefab";
        public const string ForestSealGatePrefabPath = PrefabsFolder + "/ForestSealGate.prefab";
        public const string EnemyBrambleStalkerPrefabPath = PrefabsFolder + "/Enemy_BrambleStalker.prefab";
        public const string EnemySporeWraithPrefabPath = PrefabsFolder + "/Enemy_SporeWraith.prefab";
        public const string VoidAnchorRootPrefabPath = PrefabsFolder + "/VoidAnchorRoot.prefab";
        public const string ForestKeeperSanctuaryPrefabPath = PrefabsFolder + "/ForestKeeperSanctuary.prefab";
        public const string VoidSporeGeyserPrefabPath = PrefabsFolder + "/VoidSporeGeyser.prefab";

        public const string PlayerArenPrefabPath = "Assets/Prefabs/Player/Player_Aren.prefab";

        // Read-only Chapter 1 64 PPU & VFX source assets (NEVER re-imported or modified!)
        private const string Map1CNatureSheetPath = "Assets/Sprites/Environment/Chapter1/Map1C_Upgraded/map1c_nature_props_64px.png";
        private const string Map1CLandmarksSheetPath = "Assets/Sprites/Environment/Chapter1/Map1C_Upgraded/map1c_landmarks_64px.png";
        private const string VfxMagicCirclePath = "Assets/Sprites/Environment/Chapter1/Map1C_Upgraded/VFX/vfx_1c_magic_circle_256.png";
        private const string VfxGateSealPath = "Assets/Sprites/Environment/Chapter1/Map1C_Upgraded/VFX/vfx_1c_gate_seal_128x160.png";
        private const string VfxGlowDiscPath = "Assets/Sprites/Environment/Chapter1/Map1C_Upgraded/VFX/vfx_1c_glow_disc_64.png";
        private const string VfxParticlesPath = "Assets/Sprites/Environment/Chapter1/Map1C_Upgraded/VFX/vfx_1c_particles_32px.png";
        private const string WhiteOverlayPath = "Assets/Sprites/Environment/EnvironmentFX/fx_white_4x4.png";
        private static readonly string[] FxSheetPaths =
        {
            "Assets/Sprites/Environment/EnvironmentFX/atmosphere_animated_fx_32px.png",
            "Assets/Sprites/Environment/EnvironmentFX/atmosphere_canopy_overlays_32px.png"
        };

        private struct SliceSpec
        {
            public string Name;
            public int TopX, TopY, W, H;
            public SpriteAlignment Alignment;
            public Vector2 Pivot;

            public SliceSpec(string name, int topX, int topY, int w, int h, SpriteAlignment alignment, Vector2 pivot)
            {
                Name = name;
                TopX = topX;
                TopY = topY;
                W = w;
                H = h;
                Alignment = alignment;
                Pivot = pivot;
            }
        }

        public sealed class SceneScaffold
        {
            public Scene Scene;
            public Camera MainCamera;
            public CameraFollow2D CameraFollow;
            public Light2D GlobalLight;
            public GameObject Grp01Grid;
            public GameObject Grp02Structures;
            public GameObject Grp03Nature;
            public GameObject Grp04Props;
            public GameObject Grp05Shadows;
            public GameObject Grp06Atmosphere;
            public GameObject Grp07Interactables;
            public GameObject PlayerInstance;
        }

        public static void EnsureAllChapter2Folders()
        {
            EnsureFolderPath(ScriptsFolder);
            EnsureFolderPath(PrefabsFolder);
            EnsureFolderPath(MaterialsFolder);
            EnsureFolderPath(TilemapsFolder);
            EnsureFolderPath(MusicFolder);
            EnsureFolderPath(SpritesFolder);
            EnsureFolderPath(CharSpritesFolder);
            EnsureFolderPath(ScenesFolder);
        }

        public static void EnsureFolderPath(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath) || AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        /// <summary>
        /// Slices ALL dedicated Chapter 2 sprite sheets (64 PPU for props/tiles/trees/monsters, 32 PPU for VFX)
        /// while preserving existing Sprite GUIDs and NEVER touching Chapter 1 assets.
        /// </summary>
        public static void EnsureAllChapter2SpriteSheetsSliced()
        {
            // 1. Core props, seal arch, waystone dais, poison thorns, crystal (1024x512 @ 64 PPU)
            SliceSheet(Chapter2SheetPath, 512, 64f, 2048, new[]
            {
                new SliceSpec("ch2_seal_arch_ancient",     0,   0, 256, 192, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0.0f)),
                new SliceSpec("ch2_seal_root_barrier",   256,   0, 192, 160, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0.0f)),
                new SliceSpec("ch2_portal_waystone_dais",448,   0, 192, 160, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2_portal_inner_sigil",  640,   0, 128, 128, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2_poison_warning_sigil",768,   0, 128, 128, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),

                new SliceSpec("ch2_poison_thorn_a",        0, 192, 128,  96, SpriteAlignment.Custom,       new Vector2(0.5f, 0.14f)),
                new SliceSpec("ch2_poison_thorn_b",      128, 192, 128,  96, SpriteAlignment.Custom,       new Vector2(0.5f, 0.14f)),
                new SliceSpec("ch2_living_sap_crystal",  256, 192,  96, 128, SpriteAlignment.Custom,       new Vector2(0.5f, 0.08f)),
                new SliceSpec("ch2_whispering_lantern",  352, 192,  64, 128, SpriteAlignment.Custom,       new Vector2(0.5f, 0.06f)),
                new SliceSpec("ch2_hollow_stump",        416, 192, 128,  96, SpriteAlignment.Custom,       new Vector2(0.5f, 0.12f)),
                new SliceSpec("ch2_fallen_log",          544, 192, 128,  64, SpriteAlignment.Custom,       new Vector2(0.5f, 0.20f)),
                new SliceSpec("ch2_spore_shrooms_a",     672, 192,  64,  64, SpriteAlignment.Custom,       new Vector2(0.5f, 0.12f)),
                new SliceSpec("ch2_spore_shrooms_b",     736, 192,  64,  64, SpriteAlignment.Custom,       new Vector2(0.5f, 0.12f)),
                new SliceSpec("ch2_ancient_tablet",      800, 192,  64,  96, SpriteAlignment.Custom,       new Vector2(0.5f, 0.08f)),
                new SliceSpec("ch2_corrupted_roots_floor",864,192, 128,  96, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),

                new SliceSpec("ch2_stepping_stones",       0, 320, 128,  64, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2_fern_dark",           128, 320,  64,  64, SpriteAlignment.Custom,       new Vector2(0.5f, 0.14f)),
                new SliceSpec("ch2_crystal_shrine_pad",  192, 320, 192, 160, SpriteAlignment.Center,       new Vector2(0.5f, 0.5f)),
            });

            // 2. Complete 4-Sided 3/4 Raised Forest Hill Tileset (384x256 @ 64 PPU)
            SliceSheet(Chapter2HillSheetPath, 256, 64f, 1024, new[]
            {
                new SliceSpec("hill_nw_corner",    0,   0, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_north_edge",  64,   0, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_ne_corner",  128,   0, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_top_a",      192,   0, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_top_b",      256,   0, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_top_c",      320,   0, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),

                new SliceSpec("hill_west_edge",    0,  64, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_top_moss",    64,  64, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_east_edge",  128,  64, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_top_m2",     192,  64, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_top_m3",     256,  64, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_top_m4",     320,  64, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),

                new SliceSpec("hill_sw_lip",       0, 128, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_south_lip",   64, 128, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_se_lip",     128, 128, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),

                new SliceSpec("hill_sw_base",      0, 192, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_south_base",  64, 192, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("hill_se_base",    128, 192, 64, 64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
            });

            // 3. Towering Chapter 2 Whispering Forest Trees & 2.5D Foreground Canopy Boughs (1024x512 @ 64 PPU)
            SliceSheet(Chapter2TreesSheetPath, 512, 64f, 2048, new[]
            {
                new SliceSpec("ch2_tree_ancient_willow",   0,   0, 256, 256, SpriteAlignment.Custom, new Vector2(0.5f, 0.05f)),
                new SliceSpec("ch2_tree_tall_pine",      256,   0, 192, 256, SpriteAlignment.Custom, new Vector2(0.5f, 0.05f)),
                new SliceSpec("ch2_tree_twisted_birch",  448,   0, 128, 256, SpriteAlignment.Custom, new Vector2(0.5f, 0.05f)),
                new SliceSpec("ch2_tree_blighted_gnarled",576,  0, 192, 256, SpriteAlignment.Custom, new Vector2(0.5f, 0.05f)),
                new SliceSpec("ch2_tree_canopy_wall",    768,   0, 256, 256, SpriteAlignment.Custom, new Vector2(0.5f, 0.06f)),

                new SliceSpec("ch2_tree_medium_oak",       0, 256, 192, 192, SpriteAlignment.Custom, new Vector2(0.5f, 0.06f)),
                new SliceSpec("ch2_tree_sapling",        192, 256, 128, 128, SpriteAlignment.Custom, new Vector2(0.5f, 0.08f)),
                new SliceSpec("ch2_woodland_bush_a",     320, 256, 128,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.16f)),
                new SliceSpec("ch2_woodland_bush_b",     448, 256,  96,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.16f)),
                new SliceSpec("ch2_fg_canopy_bough_l",   576, 256, 224, 192, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2_fg_canopy_bough_r",   800, 256, 224, 192, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
            });

            // 4. Monster #1: BrambleStalker (512x384 -> 4x3 @ 128x128, 64 PPU)
            SliceMonsterGrid(EnemyBrambleSheetPath, "bramble", 512, 384, 128);

            // 5. Monster #2: SporeWispWraith (512x384 -> 4x3 @ 128x128, 64 PPU)
            SliceMonsterGrid(EnemySporeSheetPath, "sporewraith", 512, 384, 128);

            // 6. Enemy Skill VFX & 2.5D Volumetric Light Shaft (256x128 @ PPU = 32 per VFX constraint!)
            SliceSheet(Chapter2VfxSheetPath, 128, 32f, 512, new[]
            {
                new SliceSpec("ch2_vfx_thorn_spike",  0,  0,  64,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.10f)),
                new SliceSpec("ch2_vfx_spore_orb",   64,  0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2_vfx_spore_ring", 128,  0, 128, 128, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2_vfx_light_shaft",  0, 64, 128,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
            });

            // 7. Map 2B Deep Whispering Woods Bespoke Sheet (1024x512 @ 64 PPU)
            SliceSheet(Chapter2BDeepWoodsSheetPath, 512, 64f, 2048, new[]
            {
                new SliceSpec("ch2b_sanctuary_dais",           0,   0, 256, 192, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2b_void_cocoon_sealed",     256,   0, 128, 160, SpriteAlignment.Custom, new Vector2(0.5f, 0.10f)),
                new SliceSpec("ch2b_void_cocoon_cracked",    384,   0, 128, 160, SpriteAlignment.Custom, new Vector2(0.5f, 0.10f)),
                new SliceSpec("ch2b_void_cocoon_shattered",  512,   0, 128,  96, SpriteAlignment.Custom, new Vector2(0.5f, 0.18f)),
                new SliceSpec("ch2b_void_anchor_root_intact",640,   0,  96, 128, SpriteAlignment.Custom, new Vector2(0.5f, 0.10f)),
                new SliceSpec("ch2b_void_anchor_root_severed",736,  0,  96, 128, SpriteAlignment.Custom, new Vector2(0.5f, 0.10f)),
                new SliceSpec("ch2b_biolum_sap_pool",        832,   0, 192, 128, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),

                new SliceSpec("ch2b_forest_keeper_idle_0",     0, 192,  64,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.10f)),
                new SliceSpec("ch2b_forest_keeper_idle_1",    64, 192,  64,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.10f)),
                new SliceSpec("ch2b_forest_keeper_idle_2",   128, 192,  64,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.10f)),
                new SliceSpec("ch2b_forest_keeper_idle_3",   192, 192,  64,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.10f)),
                new SliceSpec("ch2b_mira_camp_clue",         256, 192,  96,  96, SpriteAlignment.Custom, new Vector2(0.5f, 0.18f)),
                new SliceSpec("ch2b_druid_arch_ruin",        352, 192, 160, 160, SpriteAlignment.Custom, new Vector2(0.5f, 0.08f)),
                new SliceSpec("ch2b_ancient_root_brazier",   512, 192, 128, 128, SpriteAlignment.Custom, new Vector2(0.5f, 0.12f)),
                new SliceSpec("ch2b_giant_fallen_arch_root", 640, 192, 192, 128, SpriteAlignment.Custom, new Vector2(0.5f, 0.12f)),
                new SliceSpec("ch2b_brazier_pedestal",         0, 352, 128, 128, SpriteAlignment.Custom, new Vector2(0.5f, 0.12f)),
                new SliceSpec("ch2b_brazier_jade_flame",     128, 352,  64,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.14f)),
            });

            // 8. Map 2C Root Sanctuary Approach Bespoke Sheet (1024x512 @ 64 PPU)
            SliceSheet(Chapter2CApproachSheetPath, 512, 64f, 2048, new[]
            {
                new SliceSpec("ch2c_chasm_deep_0",          0,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_chasm_deep_1",         64,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_chasm_deep_2",        128,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_chasm_drop_0",        192,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_chasm_drop_1",        256,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_chasm_drop_2",        320,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),

                new SliceSpec("ch2c_root_bridge_h_top",   384,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_root_bridge_h_mid",   448,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_root_bridge_h_bot",   512,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_root_bridge_v_left",  576,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_root_bridge_v_mid",   640,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_root_bridge_v_right", 704,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),

                new SliceSpec("ch2c_colossal_tree_gateway", 0,  64, 384, 352, SpriteAlignment.Custom, new Vector2(0.5f, 0.04f)),
                new SliceSpec("ch2c_void_geyser_vent",    384,  64,  96,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2c_void_geyser_plume",   480,  64,  96, 128, SpriteAlignment.Custom, new Vector2(0.5f, 0.12f)),
                new SliceSpec("ch2c_root_seal_monolith",  576,  64, 128, 160, SpriteAlignment.Custom, new Vector2(0.5f, 0.08f)),
            });

            // 9. Colossal Multi-Layer Ancient World Tree Monument Sheet (1024x1024 @ 64 PPU)
            SliceSheet(Chapter2CWorldTreeMonumentPath, 1024, 64f, 2048, new[]
            {
                new SliceSpec("ch2c_worldtree_canopy_crown",     0,   0, 768, 320, SpriteAlignment.Custom, new Vector2(0.5f, 0.0f)),
                new SliceSpec("ch2c_worldtree_trunk_front",      0, 320, 512, 448, SpriteAlignment.Custom, new Vector2(0.5f, 50f / 448f)),
                new SliceSpec("ch2c_worldtree_hollow_interior",512, 320, 384, 384, SpriteAlignment.Custom, new Vector2(0.5f, 54f / 384f)),
                new SliceSpec("ch2c_worldtree_ground_roots",     0, 768, 768, 256, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
            });

            // 10. Map 2D Boss Arena Seals (Native 1:1 512x384!), Heart Root Seal Altar & Chapter 3 Mirror-Lake Portal Dais (1024x768 @ 64 PPU)
            SliceSheet(Chapter2DArenaSheetPath, 768, 64f, 2048, new[]
            {
                new SliceSpec("ch2d_arena_seal_corrupted",   0,   0, 512, 384, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_arena_seal_restored",  512,   0, 512, 384, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_heart_altar_corrupted",  0, 384, 192, 192, SpriteAlignment.Custom, new Vector2(0.5f, 0.14f)),
                new SliceSpec("ch2d_heart_altar_restored", 192, 384, 192, 192, SpriteAlignment.Custom, new Vector2(0.5f, 0.14f)),
                new SliceSpec("ch2d_perimeter_root_wall",  384, 384, 128, 128, SpriteAlignment.Custom, new Vector2(0.5f, 0.18f)),
                new SliceSpec("ch2d_chapter3_portal_dais", 512, 384, 192, 128, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
            });

            // 11. Map 2D Boss Hộ Vệ Cổ Thụ Full-Body 16-Frame Sheet (1024x832 -> 4x4 @ 256x208, 64 PPU, EXACT Ch1 Boss pivot 18/208!)
            Vector2 bossPivot = new Vector2(0.50f, 18f / 208f);
            string[] bossNames =
            {
                "treeguardian_p1_idle_0", "treeguardian_p1_idle_1", "treeguardian_p1_walk_0", "treeguardian_p1_walk_1",
                "treeguardian_sweep_windup", "treeguardian_sweep_cleave", "treeguardian_root_slam", "treeguardian_spore_raise",
                "treeguardian_p2_idle_0", "treeguardian_p2_walk_0", "treeguardian_p2_walk_1", "treeguardian_p2_sweep_cleave",
                "treeguardian_dormant", "treeguardian_stagger", "treeguardian_purified", "treeguardian_portrait"
            };
            SliceSpec[] bossSpecs = new SliceSpec[16];
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    bossSpecs[r * 4 + c] = new SliceSpec(bossNames[r * 4 + c], c * 256, r * 208, 256, 208, SpriteAlignment.Custom, bossPivot);
            SliceSheet(BossMap2DSheetPath, 832, 64f, 2048, bossSpecs);

            // 12. Map 2D Boss Skill & Cutscene VFX Sheet (512x256 @ 32 PPU!)
            SliceSheet(BossMap2DVfxSheetPath, 256, 32f, 1024, new[]
            {
                new SliceSpec("ch2d_vfx_root_spike_emerge",   0,   0,  64,  96, SpriteAlignment.Custom, new Vector2(0.5f, 0.08f)),
                new SliceSpec("ch2d_vfx_root_spike_peak",    64,   0,  64,  96, SpriteAlignment.Custom, new Vector2(0.5f, 0.08f)),
                new SliceSpec("ch2d_vfx_branch_cleave_arc", 128,   0, 192,  96, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_vfx_spore_meteor",      320,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_vfx_spore_puddle",      384,   0,  96,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_vfx_warning_ring",        0, 128, 128, 128, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_vfx_sunbeam_shaft",     128, 128, 128, 128, SpriteAlignment.Custom, new Vector2(0.5f, 0.92f)),
                new SliceSpec("ch2d_vfx_root_seal_burst",   256, 128, 128, 128, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
            });

            // 13. Chapter 2 Wandering Merchant ("Lão Du Thương Mộc Hiên") & Supply Wagon (320x128 @ 64 PPU!)
            SliceSheet(WanderingMerchantSheetPath, 128, 64f, 1024, new[]
            {
                new SliceSpec("ch2_npc_wandering_merchant_0",   0, 0,  64,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.08f)),
                new SliceSpec("ch2_npc_wandering_merchant_1",  64, 0,  64,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.08f)),
                new SliceSpec("ch2_prop_merchant_camp",       128, 0, 192, 128, SpriteAlignment.Custom, new Vector2(0.5f, 0.14f)),
            });

            // 14. Root Seal Awakening & End Glow Bespoke VFX Sheet (512x256 @ 32 PPU — ZERO plain circles!)
            SliceSheet(BossMap2DAwakeningVfxPath, 256, 32f, 1024, new[]
            {
                new SliceSpec("ch2d_vfx_sacred_pillar",      0,   0, 128, 256, SpriteAlignment.Custom, new Vector2(0.5f, 0.04f)),
                new SliceSpec("ch2d_vfx_botanical_mandala",128,   0, 192, 192, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_vfx_starlight_flare",  320,   0, 128, 128, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_vfx_spirit_leaf_a",    448,   0,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_vfx_spirit_leaf_b",    448,  64,  64,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_vfx_energy_wisp",      320, 128, 128,  64, SpriteAlignment.Center, new Vector2(0.5f, 0.5f)),
                new SliceSpec("ch2d_vfx_petal_crown",      128, 192, 192,  64, SpriteAlignment.Custom, new Vector2(0.5f, 0.08f)),
            });
            SyncAwakeningVfxLibraryAsset();
        }

        private static void SliceMonsterGrid(string path, string prefix, int w, int h, int cell)
        {
            string[] names =
            {
                $"{prefix}_idle_0", $"{prefix}_idle_1", $"{prefix}_idle_2", $"{prefix}_idle_3",
                $"{prefix}_walk_0", $"{prefix}_walk_1", $"{prefix}_walk_2", $"{prefix}_walk_3",
                $"{prefix}_windup_0", $"{prefix}_windup_1", $"{prefix}_cast_0", $"{prefix}_hurt_0"
            };
            SliceSpec[] specs = new SliceSpec[12];
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    specs[r * 4 + c] = new SliceSpec(names[r * 4 + c], c * cell, r * cell, cell, cell, SpriteAlignment.Custom, new Vector2(0.5f, 0.14f));
            SliceSheet(path, h, 64f, 1024, specs);
        }

        private static void SliceSheet(string assetPath, int texH, float ppu, int maxSize, SliceSpec[] specs)
        {
            if (!File.Exists(assetPath))
            {
                Debug.LogWarning($"[Chapter2SceneBuilderHelper] Missing sheet: {assetPath}");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            bool dirty = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
            if (imp.spriteImportMode != SpriteImportMode.Multiple) { imp.spriteImportMode = SpriteImportMode.Multiple; dirty = true; }
            if (Mathf.Abs(imp.spritePixelsPerUnit - ppu) > 0.001f) { imp.spritePixelsPerUnit = ppu; dirty = true; }
            if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (imp.maxTextureSize < maxSize) { imp.maxTextureSize = maxSize; dirty = true; }

            TextureImporterSettings tis = new TextureImporterSettings();
            imp.ReadTextureSettings(tis);
            if (tis.spriteMeshType != SpriteMeshType.FullRect)
            {
                tis.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(tis);
                dirty = true;
            }

            if (dirty)
            {
                imp.SaveAndReimport();
                imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) return;
            }

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(imp);
            if (dataProvider == null) return;
            dataProvider.InitSpriteEditorDataProvider();

            Dictionary<string, GUID> existingIds = new Dictionary<string, GUID>(StringComparer.Ordinal);
            SpriteRect[] existing = dataProvider.GetSpriteRects();
            if (existing != null)
            {
                for (int i = 0; i < existing.Length; i++)
                    if (!string.IsNullOrEmpty(existing[i].name))
                        existingIds[existing[i].name] = existing[i].spriteID;
            }

            List<SpriteRect> rects = new List<SpriteRect>(specs.Length);
            for (int i = 0; i < specs.Length; i++)
            {
                SliceSpec sp = specs[i];
                float unityY = texH - (sp.TopY + sp.H);
                GUID id = existingIds.TryGetValue(sp.Name, out GUID prev) && !prev.Empty() ? prev : GUID.Generate();
                rects.Add(new SpriteRect
                {
                    name = sp.Name,
                    rect = new Rect(sp.TopX, unityY, sp.W, sp.H),
                    alignment = sp.Alignment,
                    pivot = sp.Pivot,
                    spriteID = id
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            ISpriteNameFileIdDataProvider nameIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameIdProvider != null)
            {
                List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>(rects.Count);
                for (int i = 0; i < rects.Count; i++)
                    pairs.Add(new SpriteNameFileIdPair(rects[i].name, rects[i].spriteID));
                nameIdProvider.SetNameFileIdPairs(pairs);
            }
            dataProvider.Apply();
            imp.SaveAndReimport();
        }

        public static Dictionary<string, Sprite> LoadReadOnlySpriteLibrary()
        {
            EnsureAllChapter2SpriteSheetsSliced();

            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            LoadSpritesFromAsset(Chapter2SheetPath, map);
            LoadSpritesFromAsset(Chapter2BDeepWoodsSheetPath, map);
            LoadSpritesFromAsset(Chapter2CApproachSheetPath, map);
            LoadSpritesFromAsset(Chapter2CWorldTreeMonumentPath, map);
            LoadSpritesFromAsset(Chapter2DArenaSheetPath, map);
            LoadSpritesFromAsset(BossMap2DSheetPath, map);
            LoadSpritesFromAsset(BossMap2DVfxSheetPath, map);
            LoadSpritesFromAsset(BossMap2DAwakeningVfxPath, map);
            EnsureSingleUiSpriteImported(BossMap2DPortraitPath);
            LoadSingleSprite(BossMap2DPortraitPath, "treeguardian_portrait_card", map);
            LoadSpritesFromAsset(Chapter2HillSheetPath, map);
            LoadSpritesFromAsset(Chapter2TreesSheetPath, map);
            LoadSpritesFromAsset(Chapter2VfxSheetPath, map);
            LoadSpritesFromAsset(EnemyBrambleSheetPath, map);
            LoadSpritesFromAsset(EnemySporeSheetPath, map);
            LoadSpritesFromAsset(WanderingMerchantSheetPath, map);

            LoadSpritesFromAsset(Map1CNatureSheetPath, map);
            LoadSpritesFromAsset(Map1CLandmarksSheetPath, map);
            LoadSingleSprite(VfxMagicCirclePath, "vfx_magic_circle", map);
            LoadSingleSprite(VfxGateSealPath, "vfx_gate_seal", map);
            LoadSingleSprite(VfxGlowDiscPath, "vfx_glow_disc", map);
            LoadSingleSprite(WhiteOverlayPath, "fx_white_4x4", map);
            for (int i = 0; i < FxSheetPaths.Length; i++)
                LoadSpritesFromAsset(FxSheetPaths[i], map);

            return map;
        }

        private static void LoadSpritesFromAsset(string assetPath, Dictionary<string, Sprite> target)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null) return;
            for (int i = 0; i < assets.Length; i++)
                if (assets[i] is Sprite sp && !target.ContainsKey(sp.name))
                    target[sp.name] = sp;
        }

        private static void LoadSingleSprite(string assetPath, string key, Dictionary<string, Sprite> target)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sp != null && !target.ContainsKey(key)) target[key] = sp;
        }

        private static void EnsureSingleUiSpriteImported(string assetPath)
        {
            if (!File.Exists(assetPath)) return;
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            bool dirty = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
            if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (imp.maxTextureSize < 512) { imp.maxTextureSize = 512; dirty = true; }

            TextureImporterSettings tis = new TextureImporterSettings();
            imp.ReadTextureSettings(tis);
            if (tis.spriteMeshType != SpriteMeshType.FullRect)
            {
                tis.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(tis);
                dirty = true;
            }
            if (dirty) imp.SaveAndReimport();
        }

        public static Tile GetOrCreateChapter2Tile(string tileAssetName, string sourceTileAssetPath, Color tintColor, Tile.ColliderType colliderType = Tile.ColliderType.None)
        {
            Tile src = AssetDatabase.LoadAssetAtPath<Tile>(sourceTileAssetPath);
            return GetOrCreateChapter2TileFromSprite(tileAssetName, src != null ? src.sprite : null, tintColor, colliderType);
        }

        public static Tile GetOrCreateChapter2TileFromSprite(string tileAssetName, Sprite sprite, Color tintColor, Tile.ColliderType colliderType = Tile.ColliderType.None)
        {
            EnsureFolderPath(TilemapsFolder);
            string path = $"{TilemapsFolder}/{tileAssetName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = tileAssetName;
                tile.sprite = sprite;
                tile.color = tintColor;
                tile.colliderType = colliderType;
                AssetDatabase.CreateAsset(tile, path);
            }
            else
            {
                bool dirty = false;
                if (sprite != null && tile.sprite != sprite) { tile.sprite = sprite; dirty = true; }
                if (tile.color != tintColor) { tile.color = tintColor; dirty = true; }
                if (tile.colliderType != colliderType) { tile.colliderType = colliderType; dirty = true; }
                if (dirty) EditorUtility.SetDirty(tile);
            }
            return tile;
        }

        public static Material GetOrCreateChapter2Material(string matFileName, string shaderName)
        {
            EnsureFolderPath(MaterialsFolder);
            string path = $"{MaterialsFolder}/{matFileName}.mat";
            Shader sh = Shader.Find(shaderName);
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default") ?? Shader.Find("Sprites/Default");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (sh != null && mat.shader != sh)
            {
                mat.shader = sh;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        public static Material GetOrCreateChapter2ParticleMaterial(bool additive)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(VfxParticlesPath);
            string matName = additive ? "Mat_Ch2_ParticlesAdd" : "Mat_Ch2_ParticlesAlpha";
            string shaderName = additive ? "ThungLungVanMoc/2D/Map1C_AdditiveParticle" : "Sprites/Default";
            Material mat = GetOrCreateChapter2Material(matName, shaderName);
            if (mat != null)
            {
                if (tex != null) mat.mainTexture = tex;
                if (additive && mat.HasProperty("_HdrGain")) mat.SetFloat("_HdrGain", 1.24f);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        public static VolumeProfile EnsureChapter2VolumeProfile()
        {
            EnsureFolderPath(MaterialsFolder);
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile != null) AssetDatabase.DeleteAsset(VolumeProfilePath);

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Profile_Chapter2_WhisperingWoods";
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true; bloom.threshold.value = 0.96f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.46f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.54f;
            bloom.clamp.overrideState = true; bloom.clamp.value = 4.0f;
            bloom.highQualityFiltering.overrideState = true; bloom.highQualityFiltering.value = true;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.color.overrideState = true; vignette.color.value = new Color(0.04f, 0.10f, 0.12f, 1f);
            vignette.intensity.overrideState = true; vignette.intensity.value = 0.34f;
            vignette.smoothness.overrideState = true; vignette.smoothness.value = 0.54f;
            AssetDatabase.AddObjectToAsset(vignette, profile);

            ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true; colorAdj.postExposure.value = 0.05f;
            colorAdj.contrast.overrideState = true; colorAdj.contrast.value = 11f;
            colorAdj.saturation.overrideState = true; colorAdj.saturation.value = 6f;
            AssetDatabase.AddObjectToAsset(colorAdj, profile);

            SplitToning split = profile.Add<SplitToning>(true);
            split.active = true;
            split.shadows.overrideState = true; split.shadows.value = new Color(0.24f, 0.36f, 0.46f, 1f);
            split.highlights.overrideState = true; split.highlights.value = new Color(0.60f, 0.72f, 0.64f, 1f);
            split.balance.overrideState = true; split.balance.value = -10f;
            AssetDatabase.AddObjectToAsset(split, profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        /// <summary>
        /// Builds &amp; saves ALL 5 reusable Chapter 2 prefabs into Assets/Prefabs/Chapter2/:
        /// PoisonThornHazard, LivingSapCrystal, ForestSealGate, Enemy_BrambleStalker, Enemy_SporeWraith.
        /// </summary>
        public static void EnsureChapter2GameplayPrefabs(Dictionary<string, Sprite> sprites)
        {
            EnsureAllChapter2Folders();
            Material alphaPartMat = GetOrCreateChapter2ParticleMaterial(additive: false);
            Material addPartMat = GetOrCreateChapter2ParticleMaterial(additive: true);
            Shader litShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            Material ch2LitMat = GetOrCreateChapter2Material("Mat_Ch2_PropLit", litShader != null ? litShader.name : "Sprites/Default");

            BuildPoisonThornPrefab(sprites, ch2LitMat, alphaPartMat, addPartMat);
            BuildLivingSapCrystalPrefab(sprites, ch2LitMat, addPartMat);
            BuildForestSealGatePrefab(sprites, ch2LitMat, addPartMat);
            BuildChapter2MonsterPrefabs(sprites, ch2LitMat);
            BuildVoidAnchorRootPrefab(sprites, ch2LitMat, addPartMat);
            BuildForestKeeperSanctuaryPrefab(sprites, ch2LitMat, addPartMat);
            BuildVoidSporeGeyserPrefab(sprites, ch2LitMat, addPartMat);
            AssetDatabase.SaveAssets();
        }

        private static void BuildPoisonThornPrefab(Dictionary<string, Sprite> sprites, Material litMat, Material alphaPartMat, Material addPartMat)
        {
            GameObject root = new GameObject("PoisonThornHazard");
            try
            {
                SortingGroup sg = root.AddComponent<SortingGroup>();
                sg.sortingLayerName = "Y_Sorted";
                sg.sortingOrder = 0;

                // Narrow crossing depth (0.56u) so Aren's Space Roll (~1.85u) vaults CLEANLY across full-width briar bands!
                BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(1.56f, 0.56f);
                trigger.offset = new Vector2(0f, 0.16f);

                GameObject ringHolder = new GameObject("WarningRingPerspective");
                ringHolder.transform.SetParent(root.transform, false);
                ringHolder.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                ringHolder.transform.localScale = new Vector3(1.05f, 0.58f, 1f);

                GameObject ringGo = new GameObject("WarningRing");
                ringGo.transform.SetParent(ringHolder.transform, false);
                ringGo.transform.localPosition = Vector3.zero;
                ringGo.transform.localScale = Vector3.one;
                SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("ch2_poison_warning_sigil", out Sprite sigilSp) ||
                    sprites.TryGetValue("vfx_glow_disc", out sigilSp))
                    ringSr.sprite = sigilSp;
                ringSr.color = new Color(0.56f, 0.96f, 0.28f, 0.44f);
                ringSr.sortingLayerName = "GroundDetail";
                ringSr.sortingOrder = 6;

                GameObject visGo = new GameObject("ThornVisual");
                visGo.transform.SetParent(root.transform, false);
                visGo.transform.localPosition = Vector3.zero;
                SpriteRenderer thornSr = visGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("ch2_poison_thorn_a", out Sprite thornSp))
                    thornSr.sprite = thornSp;
                if (litMat != null) thornSr.sharedMaterial = litMat;
                thornSr.color = Color.white;
                thornSr.sortingLayerName = "Y_Sorted";
                thornSr.sortingOrder = 0;

                GameObject lightGo = new GameObject("PoisonLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.34f, 0f);
                Light2D light2D = lightGo.AddComponent<Light2D>();
                light2D.lightType = Light2D.LightType.Point;
                light2D.color = new Color(0.50f, 0.96f, 0.28f, 1f);
                light2D.intensity = 0.44f;
                light2D.pointLightInnerRadius = 0.24f;
                light2D.pointLightOuterRadius = 2.3f;

                ParticleSystem spores = CreateSafeParticleChild(root.transform, "PS_PoisonSpores", alphaPartMat, "AtmosphereFX", 9);
                ParticleSystem bubbles = CreateSafeParticleChild(root.transform, "PS_AcidBubbles", addPartMat, "AtmosphereFX", 10);

                PoisonThornHazard hazard = root.AddComponent<PoisonThornHazard>();
                hazard.ConfigureVisuals(thornSr, ringSr, light2D, spores, bubbles);

                PrefabUtility.SaveAsPrefabAsset(root, PoisonThornPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildLivingSapCrystalPrefab(Dictionary<string, Sprite> sprites, Material litMat, Material addPartMat)
        {
            GameObject root = new GameObject("LivingSapCrystal");
            try
            {
                SortingGroup sg = root.AddComponent<SortingGroup>();
                sg.sortingLayerName = "Y_Sorted";
                sg.sortingOrder = 0;

                CircleCollider2D trigger = root.AddComponent<CircleCollider2D>();
                trigger.isTrigger = true;
                trigger.radius = 1.75f;
                trigger.offset = new Vector2(0f, 0.38f);

                GameObject haloGo = new GameObject("GlowHalo");
                haloGo.transform.SetParent(root.transform, false);
                haloGo.transform.localPosition = new Vector3(0f, 0.22f, 0f);
                haloGo.transform.localScale = new Vector3(2.1f, 1.5f, 1f);
                SpriteRenderer haloSr = haloGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("vfx_glow_disc", out Sprite glowSp)) haloSr.sprite = glowSp;
                haloSr.color = new Color(0.32f, 0.98f, 0.72f, 0.48f);
                haloSr.sortingLayerName = "GroundDetail";
                haloSr.sortingOrder = 7;

                GameObject bobRoot = new GameObject("CrystalBobRoot");
                bobRoot.transform.SetParent(root.transform, false);
                bobRoot.transform.localPosition = new Vector3(0f, 0.06f, 0f);

                GameObject crystalGo = new GameObject("CrystalVisual");
                crystalGo.transform.SetParent(bobRoot.transform, false);
                crystalGo.transform.localScale = new Vector3(1.12f, 1.12f, 1f);
                SpriteRenderer crystalSr = crystalGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("ch2_living_sap_crystal", out Sprite crySp)) crystalSr.sprite = crySp;
                if (litMat != null) crystalSr.sharedMaterial = litMat;
                crystalSr.color = Color.white;
                crystalSr.sortingLayerName = "Y_Sorted";
                crystalSr.sortingOrder = 1;

                GameObject lightGo = new GameObject("SapLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                Light2D light2D = lightGo.AddComponent<Light2D>();
                light2D.lightType = Light2D.LightType.Point;
                light2D.color = new Color(0.34f, 0.98f, 0.74f, 1f);
                light2D.intensity = 1.0f;
                light2D.pointLightInnerRadius = 0.42f;
                light2D.pointLightOuterRadius = 4.4f;

                ParticleSystem sapPs = CreateSafeParticleChild(root.transform, "PS_SapMotes", addPartMat, "AtmosphereFX", 10);
                ParticleSystem fireflies = CreateSafeParticleChild(root.transform, "PS_OrbitingFireflies", addPartMat, "AtmosphereFX", 11);

                LivingSapCrystal crystal = root.AddComponent<LivingSapCrystal>();
                crystal.ConfigureVisuals(bobRoot.transform, crystalSr, haloSr, light2D, sapPs, fireflies);

                PrefabUtility.SaveAsPrefabAsset(root, LivingSapCrystalPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildForestSealGatePrefab(Dictionary<string, Sprite> sprites, Material litMat, Material addPartMat)
        {
            GameObject root = new GameObject("ForestSealGate");
            try
            {
                SortingGroup sg = root.AddComponent<SortingGroup>();
                sg.sortingLayerName = "Y_Sorted";
                sg.sortingOrder = 0;

                // Center seal barrier collider — spans ONLY the inner archway opening between the two stone piers!
                // Disabled when the seal opens while PierCollider_Left and PierCollider_Right stay permanently solid.
                BoxCollider2D solidCol = root.AddComponent<BoxCollider2D>();
                solidCol.isTrigger = false;
                solidCol.size = new Vector2(1.94f, 1.54f);
                solidCol.offset = new Vector2(-0.01f, 0.89f);

                // Permanent solid Left & Right stone pier colliders matching exact pixel footprint of ch2_seal_arch_ancient
                // (scale 1.36x1.32, BottomCenter pivot: Left pier local X -2.38..-0.91, Right pier local X +0.89..+2.36, base Y >= 0.08)
                GameObject leftPierGo = new GameObject("PierCollider_Left");
                leftPierGo.transform.SetParent(root.transform, false);
                BoxCollider2D leftPierCol = leftPierGo.AddComponent<BoxCollider2D>();
                leftPierCol.isTrigger = false;
                leftPierCol.size = new Vector2(1.56f, 2.08f);
                leftPierCol.offset = new Vector2(-1.68f, 1.12f);

                GameObject rightPierGo = new GameObject("PierCollider_Right");
                rightPierGo.transform.SetParent(root.transform, false);
                BoxCollider2D rightPierCol = rightPierGo.AddComponent<BoxCollider2D>();
                rightPierCol.isTrigger = false;
                rightPierCol.size = new Vector2(1.56f, 2.08f);
                rightPierCol.offset = new Vector2(1.66f, 1.12f);

                CircleCollider2D triggerCol = root.AddComponent<CircleCollider2D>();
                triggerCol.isTrigger = true;
                triggerCol.radius = 2.95f;
                triggerCol.offset = new Vector2(0f, 0.90f);

                // Monumental mossy monolith archway sized cleanly (1.35x -> ~5.4u wide, 4.0u tall -> heroic vs 1u Aren!)
                GameObject archGo = new GameObject("GateArchFrame");
                archGo.transform.SetParent(root.transform, false);
                archGo.transform.localScale = new Vector3(1.36f, 1.32f, 1f);
                SpriteRenderer archSr = archGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("ch2_seal_arch_ancient", out Sprite archSp)) archSr.sprite = archSp;
                if (litMat != null) archSr.sharedMaterial = litMat;
                archSr.color = Color.white;
                archSr.sortingLayerName = "Y_Sorted";
                archSr.sortingOrder = 0;

                GameObject rootsGo = new GameObject("RootBarrier");
                rootsGo.transform.SetParent(root.transform, false);
                rootsGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                rootsGo.transform.localScale = new Vector3(1.26f, 1.18f, 1f);
                SpriteRenderer rootsSr = rootsGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("ch2_seal_root_barrier", out Sprite rootSp)) rootsSr.sprite = rootSp;
                if (litMat != null) rootsSr.sharedMaterial = litMat;
                rootsSr.color = Color.white;
                rootsSr.sortingLayerName = "Y_Sorted";
                rootsSr.sortingOrder = 1;

                GameObject runeGo = new GameObject("SealRuneOverlay");
                runeGo.transform.SetParent(root.transform, false);
                runeGo.transform.localPosition = new Vector3(0f, 1.48f, 0f);
                runeGo.transform.localScale = new Vector3(0.58f, 0.58f, 1f);
                SpriteRenderer runeSr = runeGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("vfx_magic_circle", out Sprite runeSp)) runeSr.sprite = runeSp;
                runeSr.color = new Color(0.76f, 0.36f, 0.96f, 0.86f);
                runeSr.sortingLayerName = "Y_Sorted";
                runeSr.sortingOrder = 2;

                GameObject innerRuneGo = new GameObject("SealInnerRuneOverlay");
                innerRuneGo.transform.SetParent(root.transform, false);
                innerRuneGo.transform.localPosition = new Vector3(0f, 1.48f, 0f);
                innerRuneGo.transform.localScale = new Vector3(0.80f, 0.80f, 1f);
                SpriteRenderer innerRuneSr = innerRuneGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("ch2_portal_inner_sigil", out Sprite innerSp)) innerRuneSr.sprite = innerSp;
                innerRuneSr.color = new Color(0.45f, 0.96f, 0.80f, 0.72f);
                innerRuneSr.sortingLayerName = "Y_Sorted";
                innerRuneSr.sortingOrder = 3;

                GameObject mistGo = new GameObject("VoidMistCurtain");
                mistGo.transform.SetParent(root.transform, false);
                mistGo.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                mistGo.transform.localScale = new Vector3(1.30f, 1.18f, 1f);
                SpriteRenderer mistSr = mistGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("vfx_gate_seal", out Sprite sealSp)) mistSr.sprite = sealSp;
                mistSr.color = new Color(0.46f, 0.24f, 0.62f, 0.56f);
                mistSr.sortingLayerName = "Y_Sorted";
                mistSr.sortingOrder = 4;

                GameObject lightGo = new GameObject("SealLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.48f, 0f);
                Light2D sealLight = lightGo.AddComponent<Light2D>();
                sealLight.lightType = Light2D.LightType.Point;
                sealLight.color = new Color(0.72f, 0.32f, 0.96f, 1f);
                sealLight.intensity = 0.92f;
                sealLight.pointLightInnerRadius = 0.50f;
                sealLight.pointLightOuterRadius = 5.2f;

                ParticleSystem sealPs = CreateSafeParticleChild(root.transform, "PS_SealSpores", addPartMat, "AtmosphereFX", 10);

                ForestSealGate gate = root.AddComponent<ForestSealGate>();
                gate.ConfigureReferences(solidCol, triggerCol, archSr, rootsSr, runeSr, mistSr, sealLight, sealPs, innerRuneSr);

                PrefabUtility.SaveAsPrefabAsset(root, ForestSealGatePrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildChapter2MonsterPrefabs(Dictionary<string, Sprite> sprites, Material litMat)
        {
            sprites.TryGetValue("ch2_vfx_thorn_spike", out Sprite thornVfx);
            sprites.TryGetValue("ch2_vfx_spore_orb", out Sprite orbVfx);
            sprites.TryGetValue("ch2_vfx_spore_ring", out Sprite ringVfx);

            // 1. Enemy_BrambleStalker ("Quái Rễ Gai")
            BuildSingleMonsterPrefab(
                EnemyBrambleStalkerPrefabPath,
                "Enemy_BrambleStalker",
                EnemyArchetype.BrambleStalker,
                "bramble",
                sprites,
                litMat,
                scale: 0.94f,
                colRadius: 0.38f,
                lightColor: new Color(0.54f, 0.96f, 0.30f, 1f),
                lightIntensity: 0.38f,
                thornVfx: thornVfx,
                orbVfx: orbVfx,
                ringVfx: ringVfx);

            // 2. Enemy_SporeWraith ("U Linh Bào Tử")
            BuildSingleMonsterPrefab(
                EnemySporeWraithPrefabPath,
                "Enemy_SporeWraith",
                EnemyArchetype.SporeWispWraith,
                "sporewraith",
                sprites,
                litMat,
                scale: 0.92f,
                colRadius: 0.36f,
                lightColor: new Color(0.42f, 0.96f, 0.86f, 1f),
                lightIntensity: 0.52f,
                thornVfx: thornVfx,
                orbVfx: orbVfx,
                ringVfx: ringVfx);
        }

        private static void BuildVoidAnchorRootPrefab(Dictionary<string, Sprite> sprites, Material litMat, Material addPartMat)
        {
            GameObject root = new GameObject("VoidAnchorRoot");
            try
            {
                SortingGroup sg = root.AddComponent<SortingGroup>();
                sg.sortingLayerName = "Y_Sorted";
                sg.sortingOrder = 0;

                // Tight solid base collider around the root spire
                BoxCollider2D solidCol = root.AddComponent<BoxCollider2D>();
                solidCol.isTrigger = false;
                solidCol.size = new Vector2(0.95f, 0.52f);
                solidCol.offset = new Vector2(0f, 0.24f);

                CircleCollider2D trigCol = root.AddComponent<CircleCollider2D>();
                trigCol.isTrigger = true;
                trigCol.radius = 2.05f;
                trigCol.offset = new Vector2(0f, 0.35f);

                GameObject visGo = new GameObject("AnchorRootVisual");
                visGo.transform.SetParent(root.transform, false);
                visGo.transform.localScale = new Vector3(1.18f, 1.18f, 1f);
                SpriteRenderer sr = visGo.AddComponent<SpriteRenderer>();
                sprites.TryGetValue("ch2b_void_anchor_root_intact", out Sprite intactSp);
                sprites.TryGetValue("ch2b_void_anchor_root_severed", out Sprite severedSp);
                sr.sprite = intactSp;
                if (litMat != null) sr.sharedMaterial = litMat;
                sr.color = Color.white;
                sr.sortingLayerName = "Y_Sorted";
                sr.sortingOrder = 0;

                GameObject lightGo = new GameObject("AnchorLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                Light2D anchorLight = lightGo.AddComponent<Light2D>();
                anchorLight.lightType = Light2D.LightType.Point;
                anchorLight.color = new Color(0.74f, 0.34f, 0.98f, 1f);
                anchorLight.intensity = 0.85f;
                anchorLight.pointLightInnerRadius = 0.35f;
                anchorLight.pointLightOuterRadius = 3.9f;

                ParticleSystem ps = CreateSafeParticleChild(root.transform, "PS_VoidAnchorSpores", addPartMat, "AtmosphereFX", 10);

                // Pulsing directional Void Tether LineRenderer pointing toward central Cocoon
                GameObject tetherGo = new GameObject("VoidTetherBeam");
                tetherGo.transform.SetParent(root.transform, false);
                LineRenderer lr = tetherGo.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.startWidth = 0.16f;
                lr.endWidth = 0.04f;
                lr.positionCount = 2;
                lr.sortingLayerName = "AtmosphereFX";
                lr.sortingOrder = 9;
                if (addPartMat != null) lr.sharedMaterial = addPartMat;
                lr.startColor = new Color(0.76f, 0.36f, 1.0f, 0.72f);
                lr.endColor = new Color(0.54f, 0.20f, 0.88f, 0.0f);

                VoidAnchorRoot comp = root.AddComponent<VoidAnchorRoot>();
                comp.ConfigureVisuals(sr, intactSp, severedSp, anchorLight, ps, lr);

                PrefabUtility.SaveAsPrefabAsset(root, VoidAnchorRootPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildForestKeeperSanctuaryPrefab(Dictionary<string, Sprite> sprites, Material litMat, Material addPartMat)
        {
            GameObject root = new GameObject("ForestKeeperSanctuary");
            try
            {
                // Tight solid collider around the Void Cocoon center (Aren walks around the Sanctuary Dais cleanly!)
                BoxCollider2D solidCol = root.AddComponent<BoxCollider2D>();
                solidCol.isTrigger = false;
                solidCol.size = new Vector2(1.45f, 0.78f);
                solidCol.offset = new Vector2(0f, 0.36f);

                CircleCollider2D trigCol = root.AddComponent<CircleCollider2D>();
                trigCol.isTrigger = true;
                trigCol.radius = 2.65f;
                trigCol.offset = new Vector2(0f, 0.35f);

                // Ground-level Ancient Druid Sanctuary Stone Dais (GroundDetail layer so Aren walks freely over the stone slabs!)
                GameObject daisGo = new GameObject("SanctuaryDaisFloor");
                daisGo.transform.SetParent(root.transform, false);
                daisGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                daisGo.transform.localScale = new Vector3(1.22f, 1.22f, 1f);
                SpriteRenderer daisSr = daisGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("ch2b_sanctuary_dais", out Sprite daisSp)) daisSr.sprite = daisSp;
                if (litMat != null) daisSr.sharedMaterial = litMat;
                daisSr.color = Color.white;
                daisSr.sortingLayerName = "GroundDetail";
                daisSr.sortingOrder = 4;

                // Void Mist Cocoon centerpiece (Y_Sorted)
                GameObject cocoonGo = new GameObject("VoidCocoonVisual");
                cocoonGo.transform.SetParent(root.transform, false);
                cocoonGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                cocoonGo.transform.localScale = new Vector3(1.18f, 1.18f, 1f);
                SpriteRenderer cocoonSr = cocoonGo.AddComponent<SpriteRenderer>();
                sprites.TryGetValue("ch2b_void_cocoon_sealed", out Sprite sealedSp);
                sprites.TryGetValue("ch2b_void_cocoon_cracked", out Sprite crackedSp);
                sprites.TryGetValue("ch2b_void_cocoon_shattered", out Sprite shatteredSp);
                cocoonSr.sprite = sealedSp;
                if (litMat != null) cocoonSr.sharedMaterial = litMat;
                cocoonSr.color = Color.white;
                cocoonSr.sortingLayerName = "Y_Sorted";
                cocoonSr.sortingOrder = 0;

                // Forest Keeper NPC standing slightly right/front of the shattered cocoon once liberated (hidden while trapped)
                GameObject keeperGo = new GameObject("ForestKeeperNPC");
                keeperGo.transform.SetParent(root.transform, false);
                keeperGo.transform.localPosition = new Vector3(0.0f, -0.05f, 0f);
                keeperGo.transform.localScale = new Vector3(1.12f, 1.12f, 1f);
                SpriteRenderer keeperSr = keeperGo.AddComponent<SpriteRenderer>();
                Sprite[] keeperFrames = new Sprite[4];
                for (int i = 0; i < 4; i++)
                    sprites.TryGetValue($"ch2b_forest_keeper_idle_{i}", out keeperFrames[i]);
                keeperSr.sprite = keeperFrames[0];
                if (litMat != null) keeperSr.sharedMaterial = litMat;
                keeperSr.color = Color.white;
                keeperSr.sortingLayerName = "Y_Sorted";
                keeperSr.sortingOrder = 1;
                keeperSr.enabled = false;

                GameObject lightGo = new GameObject("SanctuaryLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
                Light2D sLight = lightGo.AddComponent<Light2D>();
                sLight.lightType = Light2D.LightType.Point;
                sLight.color = new Color(0.72f, 0.34f, 0.98f, 1f);
                sLight.intensity = 0.88f;
                sLight.pointLightInnerRadius = 0.55f;
                sLight.pointLightOuterRadius = 5.4f;

                ParticleSystem ps = CreateSafeParticleChild(root.transform, "PS_CocoonVoidMist", addPartMat, "AtmosphereFX", 10);

                ForestKeeperRescueEncounter enc = root.AddComponent<ForestKeeperRescueEncounter>();
                enc.ConfigureVisuals(cocoonSr, sealedSp, crackedSp, shatteredSp, keeperSr, keeperFrames, sLight, ps);

                PrefabUtility.SaveAsPrefabAsset(root, ForestKeeperSanctuaryPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildVoidSporeGeyserPrefab(Dictionary<string, Sprite> sprites, Material litMat, Material addPartMat)
        {
            GameObject root = new GameObject("VoidSporeGeyser");
            try
            {
                // Vent floor decal (GroundDetail layer so Aren walks smoothly over it!)
                GameObject ventGo = new GameObject("GeyserVentFloor");
                ventGo.transform.SetParent(root.transform, false);
                ventGo.transform.localScale = new Vector3(1.12f, 1.12f, 1f);
                SpriteRenderer ventSr = ventGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("ch2c_void_geyser_vent", out Sprite ventSp)) ventSr.sprite = ventSp;
                if (litMat != null) ventSr.sharedMaterial = litMat;
                ventSr.color = Color.white;
                ventSr.sortingLayerName = "GroundDetail";
                ventSr.sortingOrder = 5;

                // 3/4 perspective pulsing telegraph warning ring
                GameObject ringHolder = new GameObject("WarningRingPerspective");
                ringHolder.transform.SetParent(root.transform, false);
                ringHolder.transform.localScale = new Vector3(1.15f, 0.65f, 1f);

                GameObject ringGo = new GameObject("WarningRing");
                ringGo.transform.SetParent(ringHolder.transform, false);
                SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("ch2_poison_warning_sigil", out Sprite sigSp) || sprites.TryGetValue("vfx_glow_disc", out sigSp))
                    ringSr.sprite = sigSp;
                ringSr.color = new Color(0.76f, 0.36f, 1.0f, 0.20f);
                ringSr.sortingLayerName = "GroundDetail";
                ringSr.sortingOrder = 6;

                // Erupting toxic violet-emerald spore column (hidden until active eruption!)
                GameObject plumeGo = new GameObject("EruptionPlume");
                plumeGo.transform.SetParent(root.transform, false);
                plumeGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                SpriteRenderer plumeSr = plumeGo.AddComponent<SpriteRenderer>();
                if (sprites.TryGetValue("ch2c_void_geyser_plume", out Sprite plumeSp)) plumeSr.sprite = plumeSp;
                plumeSr.color = Color.white;
                plumeSr.sortingLayerName = "Y_Sorted";
                plumeSr.sortingOrder = 2;
                plumeSr.enabled = false;

                GameObject lightGo = new GameObject("GeyserLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                Light2D gLight = lightGo.AddComponent<Light2D>();
                gLight.lightType = Light2D.LightType.Point;
                gLight.color = new Color(0.68f, 0.32f, 0.94f, 1f);
                gLight.intensity = 0.30f;
                gLight.pointLightInnerRadius = 0.25f;
                gLight.pointLightOuterRadius = 2.8f;

                ParticleSystem ps = CreateSafeParticleChild(root.transform, "PS_GeyserEruption", addPartMat, "AtmosphereFX", 12);

                VoidSporeGeyser geyser = root.AddComponent<VoidSporeGeyser>();
                geyser.ConfigureVisuals(ventSr, ringSr, plumeSr, gLight, ps);

                PrefabUtility.SaveAsPrefabAsset(root, VoidSporeGeyserPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildSingleMonsterPrefab(
            string prefabPath,
            string objName,
            EnemyArchetype archetype,
            string prefix,
            Dictionary<string, Sprite> sprites,
            Material litMat,
            float scale,
            float colRadius,
            Color lightColor,
            float lightIntensity,
            Sprite thornVfx,
            Sprite orbVfx,
            Sprite ringVfx)
        {
            GameObject root = new GameObject(objName);
            try
            {
                root.transform.localScale = new Vector3(scale, scale, 1f);

                Sprite[] idle =
                {
                    GetOptional(sprites, $"{prefix}_idle_0"),
                    GetOptional(sprites, $"{prefix}_idle_1"),
                    GetOptional(sprites, $"{prefix}_idle_2"),
                    GetOptional(sprites, $"{prefix}_idle_3")
                };
                Sprite[] walk =
                {
                    GetOptional(sprites, $"{prefix}_walk_0"),
                    GetOptional(sprites, $"{prefix}_walk_1"),
                    GetOptional(sprites, $"{prefix}_walk_2"),
                    GetOptional(sprites, $"{prefix}_walk_3")
                };
                Sprite[] windup =
                {
                    GetOptional(sprites, $"{prefix}_windup_0"),
                    GetOptional(sprites, $"{prefix}_windup_1")
                };
                Sprite cast = GetOptional(sprites, $"{prefix}_cast_0");
                Sprite hurt = GetOptional(sprites, $"{prefix}_hurt_0");

                SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = idle[0];
                if (litMat != null) sr.sharedMaterial = litMat;
                sr.sortingLayerName = "Y_Sorted";
                sr.sortingOrder = 0;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;

                CircleCollider2D col = root.AddComponent<CircleCollider2D>();
                col.isTrigger = false;
                col.radius = colRadius;
                col.offset = new Vector2(0f, 0.28f);

                Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
                rb.mass = 10f;
                rb.linearDamping = 6f;

                RpgEnemyController ctrl = root.AddComponent<RpgEnemyController>();
                ctrl.ConfigureArchetype(archetype, playSpawnRift: false, destroyWhenDead: true);

                GameObject lightGo = new GameObject("MonsterAuraLight2D");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.58f, 0f);
                Light2D auraLight = lightGo.AddComponent<Light2D>();
                auraLight.lightType = Light2D.LightType.Point;
                auraLight.color = lightColor;
                auraLight.intensity = lightIntensity;
                auraLight.pointLightInnerRadius = 0.20f;
                auraLight.pointLightOuterRadius = 2.2f;

                Chapter2EnemyVisualAnimator anim = root.AddComponent<Chapter2EnemyVisualAnimator>();
                anim.Configure(idle, walk, windup, cast, hurt, thornVfx, orbVfx, ringVfx, auraLight, lightIntensity);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Sprite GetOptional(Dictionary<string, Sprite> map, string key)
        {
            return map != null && map.TryGetValue(key, out Sprite sp) ? sp : null;
        }

        /// <summary>
        /// Restores Chapter 2 dedicated wind-sway shader (ThungLungVanMoc/2D/Chapter2_WhisperingFoliageSway)
        /// AFTER MapShadowBuilderHelper.AttachCastShadowsToSceneProps so EVERY tree, bush, sapling &amp; fern
        /// sways organically in sync with its cast shadow (zero static override, zero diagonal tearing!).
        /// </summary>
        public static int ApplyChapter2FoliageSwayPostPass(Transform root, Material ch2FoliageSwayMat)
        {
            if (root == null || ch2FoliageSwayMat == null) return 0;
            int updated = 0;

            SpriteRenderer[] srs = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < srs.Length; i++)
            {
                SpriteRenderer sr = srs[i];
                if (sr == null || sr.sprite == null) continue;
                if (sr.gameObject.name.StartsWith("_CastShadow", StringComparison.Ordinal)) continue;

                string spLower = sr.sprite.name.ToLowerInvariant();
                bool isFoliage = (spLower.Contains("tree_")
                    || spLower.Contains("canopy_wall")
                    || spLower.Contains("worldtree_canopy")
                    || spLower.Contains("woodland_bush")
                    || spLower.Contains("fern_"))
                    && !spLower.Contains("gateway")
                    && !spLower.Contains("worldtree_trunk")
                    && !spLower.Contains("worldtree_ground")
                    && !spLower.Contains("worldtree_hollow");
                if (!isFoliage) continue;

                sr.sharedMaterial = ch2FoliageSwayMat;
                ProjectedSpriteShadow pss = sr.GetComponent<ProjectedSpriteShadow>();
                if (pss != null)
                {
                    SerializedObject so = new SerializedObject(pss);
                    SerializedProperty cleanMatProp = so.FindProperty("cleanSourceMaterial");
                    SerializedProperty foliageProp = so.FindProperty("isFoliageShadow");
                    SerializedProperty stripProp = so.FindProperty("stripBakedBaseOval");
                    if (cleanMatProp != null) cleanMatProp.objectReferenceValue = ch2FoliageSwayMat;
                    if (foliageProp != null) foliageProp.boolValue = true;
                    if (stripProp != null) stripProp.boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    pss.RefreshProperties(force: true);
                }
                else
                {
                    // Set exact _SpriteUVRect via MaterialPropertyBlock for foliage without cast shadow
                    MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                    sr.GetPropertyBlock(mpb);
                    Rect tr = sr.sprite.textureRect;
                    Texture2D tex = sr.sprite.texture;
                    if (tex != null && tex.width > 0 && tex.height > 0)
                    {
                        mpb.SetVector("_SpriteUVRect", new Vector4(
                            tr.xMin / tex.width, tr.yMin / tex.height,
                            tr.xMax / tex.width, tr.yMax / tex.height));
                        mpb.SetFloat("_StripBakedShadow", 0f);
                        sr.SetPropertyBlock(mpb);
                    }
                }
                updated++;
            }
            return updated;
        }

        public static SceneScaffold CreateChapter2SceneScaffold(
            Vector2 cameraMinBounds,
            Vector2 cameraMaxBounds,
            Color backgroundColor,
            Color globalLightColor,
            float globalLightIntensity,
            Vector3 defaultPlayerSpawn)
        {
            EnsureAllChapter2Folders();
            PixelArtSetupTool.ConfigureSortingLayers();
            PixelArtSetupTool.ConfigureYSorting();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(defaultPlayerSpawn.x, defaultPlayerSpawn.y, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.backgroundColor = backgroundColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = new Vector3(0f, 1f, 0f);

            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.renderType = CameraRenderType.Base;
            camData.volumeLayerMask = LayerMask.GetMask("Default");

            CameraFollow2D camFollow = camObj.AddComponent<CameraFollow2D>();
            camFollow.ConfigureBounds(cameraMinBounds, cameraMaxBounds);

            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D globalLight = lightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = globalLightColor;
            globalLight.intensity = globalLightIntensity;

            VolumeProfile volProfile = EnsureChapter2VolumeProfile();
            GameObject volObj = new GameObject("Chapter2_PostProcess_Volume");
            volObj.layer = 0;
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = volProfile;

            SceneScaffold sc = new SceneScaffold
            {
                Scene = scene,
                MainCamera = cam,
                CameraFollow = camFollow,
                GlobalLight = globalLight,
                Grp01Grid = new GameObject("01_Grid_And_Tilemaps"),
                Grp02Structures = new GameObject("02_Buildings_And_Structures"),
                Grp03Nature = new GameObject("03_Nature_And_Forest"),
                Grp04Props = new GameObject("04_CombatYard_Props"),
                Grp05Shadows = new GameObject("05_Canopy_And_Shadows"),
                Grp06Atmosphere = new GameObject("06_Atmosphere_And_VoidFog"),
                Grp07Interactables = new GameObject("07_Interactables_And_Spawns")
            };

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerArenPrefabPath);
            if (playerPrefab != null)
            {
                GameObject playerInst = PrefabUtility.InstantiatePrefab(playerPrefab) as GameObject;
                if (playerInst != null)
                {
                    playerInst.name = "Player_Aren";
                    playerInst.transform.position = defaultPlayerSpawn;
                    sc.PlayerInstance = playerInst;
                }
            }

            Chapter1AudioSetupEditor.AttachAudioSystemToActiveScene();
            return sc;
        }

        public static Transform CreateGroup(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        public static GameObject CreateMarker(Transform parent, string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go;
        }

        public static GameObject CreateSolidBoundary(Transform parent, string name, Vector3 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = size;
            return go;
        }

        public static CheckpointInteractable PlaceCampfireCheckpoint(
            Transform interactablesParent,
            Transform spawnsParent,
            string checkpointId,
            string displayName,
            string sceneName,
            string spawnMarkerName,
            Vector3 campfirePos,
            bool isPreBoss = false)
        {
            CreateMarker(spawnsParent, spawnMarkerName, campfirePos + new Vector3(0f, -0.82f, 0f));

            GameObject cpObj = new GameObject($"Checkpoint_{checkpointId}");
            cpObj.transform.SetParent(interactablesParent, false);
            cpObj.transform.position = campfirePos;
            CheckpointInteractable cp = cpObj.AddComponent<CheckpointInteractable>();
            cp.Configure(checkpointId, displayName, sceneName, spawnMarkerName, 1.65f, isPreBoss);
            return cp;
        }

        public static Chapter2PortalTrigger PlaceChapter2Portal(
            Transform parent,
            string name,
            Vector3 pos,
            Vector2 triggerSize,
            string targetScene,
            string targetSpawnMarker,
            bool requireInteract,
            string promptLabel,
            string placeholderMessage,
            Dictionary<string, Sprite> sprites = null,
            bool addWaystoneDais = true,
            Color? glowColor = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = triggerSize;

            Chapter2PortalTrigger portal = go.AddComponent<Chapter2PortalTrigger>();
            portal.Configure(targetScene, targetSpawnMarker, requireInteract, promptLabel, placeholderMessage);

            if (addWaystoneDais && sprites != null)
            {
                Color gc = glowColor ?? new Color(0.32f, 0.96f, 0.72f, 0.85f);
                Material litMat = GetOrCreateChapter2Material("Mat_Ch2_PropLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
                Material addPartMat = GetOrCreateChapter2ParticleMaterial(additive: true);

                SpriteRenderer daisSr = null;
                if (sprites.TryGetValue("ch2_portal_waystone_dais", out Sprite daisSp))
                {
                    GameObject daisGo = new GameObject("WaystoneDaisBase");
                    daisGo.transform.SetParent(go.transform, false);
                    daisGo.transform.localScale = new Vector3(1.0f, 1.0f, 1f);
                    daisSr = daisGo.AddComponent<SpriteRenderer>();
                    daisSr.sprite = daisSp;
                    if (litMat != null) daisSr.sharedMaterial = litMat;
                    daisSr.color = Color.white;
                    daisSr.sortingLayerName = "GroundDetail";
                    daisSr.sortingOrder = 4;
                }

                SpriteRenderer sigilSr = null;
                if (sprites.TryGetValue("ch2_portal_inner_sigil", out Sprite sigilSp) ||
                    sprites.TryGetValue("vfx_magic_circle", out sigilSp))
                {
                    GameObject holderGo = new GameObject("SigilPerspectiveHolder");
                    holderGo.transform.SetParent(go.transform, false);
                    holderGo.transform.localPosition = new Vector3(0f, -0.04f, 0f);
                    holderGo.transform.localScale = new Vector3(1.0f, 0.64f, 1f);

                    GameObject sigilGo = new GameObject("NestedPortalSigil");
                    sigilGo.transform.SetParent(holderGo.transform, false);
                    sigilGo.transform.localPosition = Vector3.zero;
                    sigilGo.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
                    sigilSr = sigilGo.AddComponent<SpriteRenderer>();
                    sigilSr.sprite = sigilSp;
                    sigilSr.color = gc;
                    sigilSr.sortingLayerName = "GroundDetail";
                    sigilSr.sortingOrder = 5;
                }

                GameObject lightGo = new GameObject("PortalLight2D");
                lightGo.transform.SetParent(go.transform, false);
                Light2D pl = lightGo.AddComponent<Light2D>();
                pl.lightType = Light2D.LightType.Point;
                pl.color = new Color(gc.r, gc.g, gc.b, 1f);
                pl.intensity = 0.70f;
                pl.pointLightInnerRadius = 0.42f;
                pl.pointLightOuterRadius = 3.4f;

                ParticleSystem motes = CreateSafeParticleChild(go.transform, "PS_PortalMotes", addPartMat, "Props_Low", 7);

                Chapter2PropAmbientFX fx = go.AddComponent<Chapter2PropAmbientFX>();
                fx.Configure(Chapter2PropFxKind.PortalWaystoneDais, daisSr, sigilSr, pl, motes, gc, 0.70f);
            }

            return portal;
        }

        public static Chapter2PropAmbientFX AttachPropAmbientFx(
            GameObject target,
            Chapter2PropFxKind kind,
            Color glowColor,
            float lightIntensity,
            float lightOuterRadius,
            Vector3 fxLocalOffset,
            bool additiveParticles = true,
            SpriteRenderer overlaySr = null)
        {
            if (target == null) return null;
            SpriteRenderer sr = target.GetComponent<SpriteRenderer>();
            Material partMat = GetOrCreateChapter2ParticleMaterial(additive: additiveParticles);

            GameObject fxRoot = new GameObject("PropAmbientFX");
            fxRoot.transform.SetParent(target.transform, false);
            fxRoot.transform.localPosition = fxLocalOffset;

            Light2D light2D = fxRoot.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(glowColor.r, glowColor.g, glowColor.b, 1f);
            light2D.intensity = lightIntensity;
            light2D.pointLightInnerRadius = 0.20f;
            light2D.pointLightOuterRadius = lightOuterRadius;

            ParticleSystem ps = CreateSafeParticleChild(fxRoot.transform, $"PS_{kind}", partMat, "AtmosphereFX", 9);

            Chapter2PropAmbientFX fx = target.AddComponent<Chapter2PropAmbientFX>();
            fx.Configure(kind, sr, overlaySr, light2D, ps, glowColor, lightIntensity);
            return fx;
        }

        /// <summary>
        /// Places a carved stone Jade Spirit-Fire Brazier whose stone pedestal stays 100% ROCK-SOLID STATIC
        /// while ONLY its separate child emerald flame sprite dances, flickers &amp; sways cleanly!
        /// </summary>
        public static GameObject PlaceJadeBrazier(
            Transform parent,
            string name,
            Vector3 pos,
            float scale,
            Dictionary<string, Sprite> sprites,
            Material litMat,
            float lightIntensity = 0.74f,
            float lightOuterRadius = 4.6f)
        {
            if (sprites == null) return null;
            sprites.TryGetValue("ch2b_brazier_pedestal", out Sprite baseSp);
            if (baseSp == null) sprites.TryGetValue("ch2b_ancient_root_brazier", out baseSp);
            sprites.TryGetValue("ch2b_brazier_jade_flame", out Sprite flameSp);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SortingGroup sg = go.AddComponent<SortingGroup>();
            sg.sortingLayerName = "Y_Sorted";
            sg.sortingOrder = 0;

            SpriteRenderer baseSr = go.AddComponent<SpriteRenderer>();
            baseSr.sprite = baseSp;
            baseSr.color = Color.white;
            baseSr.sortingLayerName = "Y_Sorted";
            baseSr.sortingOrder = 0;
            baseSr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (litMat != null) baseSr.sharedMaterial = litMat;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(0.75f, 0.42f) / Mathf.Max(0.1f, scale);
            col.offset = new Vector2(0f, 0.22f) / Mathf.Max(0.1f, scale);

            SpriteRenderer flameSr = null;
            if (flameSp != null)
            {
                GameObject flameGo = new GameObject("BrazierFlameVisual");
                flameGo.transform.SetParent(go.transform, false);
                flameGo.transform.localPosition = new Vector3(0f, 0.88f, 0f);
                flameGo.transform.localScale = Vector3.one;
                flameSr = flameGo.AddComponent<SpriteRenderer>();
                flameSr.sprite = flameSp;
                flameSr.color = Color.white;
                flameSr.sortingLayerName = "Y_Sorted";
                flameSr.sortingOrder = 2;
                Shader unlit = Shader.Find("Sprites/Default");
                if (unlit != null) flameSr.sharedMaterial = new Material(unlit);
            }

            AttachPropAmbientFx(
                go,
                Chapter2PropFxKind.JadeBrazierFlame,
                new Color(0.32f, 0.98f, 0.78f, 1f),
                lightIntensity,
                lightOuterRadius,
                new Vector3(0f, 1.18f, 0f),
                additiveParticles: true,
                overlaySr: flameSr);

            return go;
        }

        /// <summary>
        /// Places a hollow archway prop (Druid Ruin Arch or Giant Fallen Arch Root) with SEPARATE solid Left &amp; Right
        /// foot/pillar colliders so Aren walks smoothly right UNDERNEATH the open hollow arch center!
        /// </summary>
        public static GameObject PlaceWalkthroughArchProp(
            Transform parent,
            string name,
            string spriteName,
            Vector3 pos,
            float scale,
            Dictionary<string, Sprite> sprites,
            Material litMat)
        {
            if (sprites == null || !sprites.TryGetValue(spriteName, out Sprite sp) || sp == null) return null;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = Color.white;
            sr.sortingLayerName = "Y_Sorted";
            sr.sortingOrder = 0;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (litMat != null) sr.sharedMaterial = litMat;

            bool isGiantRoot = string.Equals(spriteName, "ch2b_giant_fallen_arch_root", StringComparison.Ordinal);
            Vector2 colSize = isGiantRoot ? new Vector2(0.54f, 0.38f) : new Vector2(0.54f, 0.42f);
            float colOffsetX = isGiantRoot ? 1.16f : 0.75f;
            float colOffsetY = isGiantRoot ? 0.16f : 0.22f;

            GameObject leftFoot = new GameObject("ArchCollider_Left");
            leftFoot.transform.SetParent(go.transform, false);
            BoxCollider2D lCol = leftFoot.AddComponent<BoxCollider2D>();
            lCol.isTrigger = false;
            lCol.size = colSize;
            lCol.offset = new Vector2(-colOffsetX, colOffsetY);

            GameObject rightFoot = new GameObject("ArchCollider_Right");
            rightFoot.transform.SetParent(go.transform, false);
            BoxCollider2D rCol = rightFoot.AddComponent<BoxCollider2D>();
            rCol.isTrigger = false;
            rCol.size = colSize;
            rCol.offset = new Vector2(colOffsetX, colOffsetY);

            return go;
        }

        public static MapShadowController BuildChapter2ShadowController(Transform canopyGroup, string presetId, out MapShadowPreset preset)
        {
            preset = new MapShadowPreset
            {
                Id = presetId,
                SunAzimuthDegrees = 148f,
                ShadowLength = 0.76f,
                VerticalProjectionScale = 0.76f,
                ShadowColor = new Color(0.08f, 0.14f, 0.18f, 1f),
                ShadowIntensity = 0.70f,
                BaseSoftness = 0.024f,
                TipSoftness = 0.098f,
                TipFade = 0.22f,
                SourceAlphaCutoff = 0.68f,
                ContactShadowColor = new Color(0.07f, 0.12f, 0.16f, 1f),
                ContactShadowIntensity = 0.62f,
                HasNorthCliffPlateau = false
            };

            Material castMat = GetOrCreateChapter2Material($"Mat_CastShadow_{presetId}", "ThungLungVanMoc/2D/PixelProjectedShadow");
            Material contactStripMat = GetOrCreateChapter2Material($"Mat_ContactStrip_{presetId}", "ThungLungVanMoc/2D/SoftMultiplyContactShadow");
            Material contactRadialMat = GetOrCreateChapter2Material($"Mat_ContactRadial_{presetId}", "ThungLungVanMoc/2D/SoftMultiplyContactShadow");

            if (contactStripMat != null)
            {
                contactStripMat.SetFloat("_UseTextureAlpha", 0.0f);
                contactStripMat.SetFloat("_EdgeFadeX", 0.05f);
                contactStripMat.SetFloat("_EdgeFadeTop", 0.10f);
                contactStripMat.SetFloat("_EdgeFadeBot", 0.85f);
                EditorUtility.SetDirty(contactStripMat);
            }
            if (contactRadialMat != null)
            {
                contactRadialMat.SetFloat("_UseTextureAlpha", 1.0f);
                contactRadialMat.SetFloat("_TexAlphaMax", 0.31f);
                EditorUtility.SetDirty(contactRadialMat);
            }

            GameObject ctrlObj = new GameObject("Map_Shadow_Settings");
            ctrlObj.transform.SetParent(canopyGroup, false);
            MapShadowController ctrl = ctrlObj.AddComponent<MapShadowController>();
            ctrl.castShadowMaterial = castMat;
            ctrl.contactShadowMaterial = contactStripMat;
            ctrl.contactRadialMaterial = contactRadialMat;
            ctrl.sunAzimuthDegrees = preset.SunAzimuthDegrees;
            ctrl.shadowLength = preset.ShadowLength;
            ctrl.verticalProjectionScale = preset.VerticalProjectionScale;
            ctrl.shadowColor = preset.ShadowColor;
            ctrl.shadowIntensity = preset.ShadowIntensity;
            ctrl.baseSoftness = preset.BaseSoftness;
            ctrl.tipSoftness = preset.TipSoftness;
            ctrl.tipFade = preset.TipFade;
            ctrl.sourceAlphaCutoff = preset.SourceAlphaCutoff;
            ctrl.contactShadowColor = preset.ContactShadowColor;
            ctrl.contactShadowIntensity = preset.ContactShadowIntensity;
            ctrl.ApplySettings();

            return ctrl;
        }

        public static ParticleSystem CreateSafeParticleChild(Transform parent, string name, Material mat, string sortingLayer, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                if (mat != null) r.sharedMaterial = mat;
                r.sortingLayerName = sortingLayer;
                r.sortingOrder = sortingOrder;
                r.renderMode = ParticleSystemRenderMode.Billboard;
            }

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            return ps;
        }

        /// <summary>
        /// Places Lão Du Thương Mộc Hiên (Chapter 2 Wandering Merchant) and his glowing covered supply wagon
        /// cleanly beside a safe Campfire glade in Map 2A or Map 2C.
        /// </summary>
        public static GameObject PlaceWanderingMerchantOutpost(
            Transform parent,
            Vector3 merchantPos,
            Vector3 wagonPos,
            Dictionary<string, Sprite> sprites,
            Material litMat,
            bool isMap2CForwardOutpost)
        {
            GameObject root = new GameObject(isMap2CForwardOutpost ? "WanderingMerchant_Outpost_2C" : "WanderingMerchant_Camp_2A");
            root.transform.SetParent(parent, false);
            root.transform.position = Vector3.zero;

            // 1. Cozy Covered Supply Wagon behind/beside Merchant
            if (sprites != null && sprites.TryGetValue("ch2_prop_merchant_camp", out Sprite wagonSp) && wagonSp != null)
            {
                GameObject wagon = new GameObject("Merchant_SupplyWagon");
                wagon.transform.SetParent(root.transform, false);
                wagon.transform.position = wagonPos;
                wagon.transform.localScale = new Vector3(1.05f, 1.05f, 1f);

                SpriteRenderer wsr = wagon.AddComponent<SpriteRenderer>();
                wsr.sprite = wagonSp;
                wsr.color = Color.white;
                wsr.sortingLayerName = "Y_Sorted";
                wsr.sortingOrder = 0;
                wsr.spriteSortPoint = SpriteSortPoint.Pivot;
                if (litMat != null) wsr.sharedMaterial = litMat;

                BoxCollider2D wcol = wagon.AddComponent<BoxCollider2D>();
                wcol.isTrigger = false;
                wcol.size = new Vector2(2.35f, 0.82f);
                wcol.offset = new Vector2(0f, 0.42f);

                // Warm amber-emerald lantern glow hanging off the wagon!
                GameObject wLightGo = new GameObject("WagonLanternLight2D");
                wLightGo.transform.SetParent(wagon.transform, false);
                wLightGo.transform.localPosition = new Vector3(1.05f, 0.82f, 0f);
                Light2D wLight = wLightGo.AddComponent<Light2D>();
                wLight.lightType = Light2D.LightType.Point;
                wLight.color = new Color(1.0f, 0.84f, 0.48f, 1f);
                wLight.intensity = 0.88f;
                wLight.pointLightInnerRadius = 0.45f;
                wLight.pointLightOuterRadius = 4.6f;
            }

            // 2. Lão Du Thương Mộc Hiên NPC standing beside his wagon
            GameObject npc = new GameObject("NPC_WanderingMerchant_MocHien");
            npc.transform.SetParent(root.transform, false);
            npc.transform.position = merchantPos;

            GameObject vis = new GameObject("_Visual");
            vis.transform.SetParent(npc.transform, false);
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localScale = new Vector3(1.12f, 1.12f, 1f);

            Sprite f0 = null;
            Sprite f1 = null;
            if (sprites != null)
            {
                sprites.TryGetValue("ch2_npc_wandering_merchant_0", out f0);
                sprites.TryGetValue("ch2_npc_wandering_merchant_1", out f1);
            }

            SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = f0;
            sr.color = Color.white;
            sr.sortingLayerName = "Y_Sorted";
            sr.sortingOrder = 0;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (litMat != null) sr.sharedMaterial = litMat;

            BoxCollider2D footCol = npc.AddComponent<BoxCollider2D>();
            footCol.isTrigger = false;
            footCol.size = new Vector2(0.56f, 0.34f);
            footCol.offset = new Vector2(0f, 0.16f);

            GameObject mLightGo = new GameObject("MerchantStaffLight2D");
            mLightGo.transform.SetParent(npc.transform, false);
            mLightGo.transform.localPosition = new Vector3(0.32f, 0.72f, 0f);
            Light2D mLight = mLightGo.AddComponent<Light2D>();
            mLight.lightType = Light2D.LightType.Point;
            mLight.color = new Color(0.76f, 1.0f, 0.74f, 1f);
            mLight.intensity = 0.85f;
            mLight.pointLightInnerRadius = 0.35f;
            mLight.pointLightOuterRadius = 3.4f;

            Chapter2WanderingMerchant comp = npc.AddComponent<Chapter2WanderingMerchant>();
            comp.Configure(sr, f0, f1, mLight, isMap2CForwardOutpost);

            return root;
        }

        public static void SyncAwakeningVfxLibraryAsset()
        {
            if (!File.Exists(BossMap2DAwakeningVfxPath)) return;
            EnsureFolderPath("Assets/Resources");

            Dictionary<string, Sprite> sub = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            LoadSpritesFromAsset(BossMap2DAwakeningVfxPath, sub);

            Chapter2AwakeningVfxLibrary lib = AssetDatabase.LoadAssetAtPath<Chapter2AwakeningVfxLibrary>(AwakeningVfxLibPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<Chapter2AwakeningVfxLibrary>();
                AssetDatabase.CreateAsset(lib, AwakeningVfxLibPath);
            }
            sub.TryGetValue("ch2d_vfx_sacred_pillar", out lib.sacredPillar);
            sub.TryGetValue("ch2d_vfx_botanical_mandala", out lib.botanicalMandala);
            sub.TryGetValue("ch2d_vfx_starlight_flare", out lib.starlightFlare);
            sub.TryGetValue("ch2d_vfx_spirit_leaf_a", out lib.spiritLeafEmerald);
            sub.TryGetValue("ch2d_vfx_spirit_leaf_b", out lib.spiritLeafGold);
            sub.TryGetValue("ch2d_vfx_energy_wisp", out lib.energyWisp);
            sub.TryGetValue("ch2d_vfx_petal_crown", out lib.petalCrown);

            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
        }

        public static void EnsureSceneInBuildSettings(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath) || !File.Exists(scenePath)) return;
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (string.Equals(scenes[i].path, scenePath, StringComparison.OrdinalIgnoreCase))
                {
                    if (!scenes[i].enabled)
                    {
                        scenes[i].enabled = true;
                        EditorBuildSettings.scenes = scenes.ToArray();
                    }
                    return;
                }
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
