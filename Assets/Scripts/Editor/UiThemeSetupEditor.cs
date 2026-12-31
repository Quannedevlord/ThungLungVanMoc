using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ThungLungVanMoc.UI;
using UnityEditor;
using UnityEngine;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Configures TextureImporter settings (Sprite 2D/UI, Single, Full Rect, Bilinear, Uncompressed,
    /// alphaIsTransparency, exact 9-slice spriteBorders, and Checkpoint bottom-center pivots) for all
    /// 66 imported Phase 1 UI/Checkpoint sprites, then builds/updates Assets/_Game/Resources/UiThemeConfig.asset.
    /// </summary>
    public static class UiThemeSetupEditor
    {
        private const string ThemeAssetDir = "Assets/_Game/Resources";
        private const string ThemeAssetPath = "Assets/_Game/Resources/UiThemeConfig.asset";

        private static readonly Dictionary<string, Vector4> NineSliceBorders = new Dictionary<string, Vector4>(StringComparer.Ordinal)
        {
            // Vector4(left, bottom, right, top) — tabs intentionally keep bottom = 0
            { "ui_panel_main_wood",     new Vector4(165f, 165f, 165f, 165f) },
            { "ui_panel_parchment",     new Vector4( 64f,  64f,  64f,  64f) },
            { "ui_desc_icon_frame",     new Vector4(120f, 120f, 120f, 120f) },
            { "ui_slot_square_normal",  new Vector4( 92f,  92f,  92f,  92f) },
            { "ui_slot_square_active",  new Vector4( 92f,  92f,  92f,  92f) },
            { "ui_tab_normal",          new Vector4(110f,   0f, 110f,  90f) },
            { "ui_tab_active",          new Vector4(110f,   0f, 110f,  90f) },
            { "ui_char_header_plate",   new Vector4( 96f,  48f,  96f,  48f) },
            { "ui_char_stat_box",       new Vector4( 64f,  64f,  64f,  64f) },
            { "ui_sys_slider_track",    new Vector4( 54f,  36f,  54f,  36f) },
            { "ui_sys_slider_fill",     new Vector4( 40f,  36f,  40f,  36f) }
        };

        private static readonly string[] TargetPaths =
        {
            "Assets/Sprites/UI/Panels/ui_panel_main_wood.png",
            "Assets/Sprites/UI/Panels/ui_panel_parchment.png",
            "Assets/Sprites/UI/Panels/ui_desc_icon_frame.png",
            "Assets/Sprites/UI/Tabs/ui_tab_normal.png",
            "Assets/Sprites/UI/Tabs/ui_tab_active.png",
            "Assets/Sprites/UI/Tabs/ui_tab_icon_character.png",
            "Assets/Sprites/UI/Tabs/ui_tab_icon_skills.png",
            "Assets/Sprites/UI/Tabs/ui_tab_icon_inventory.png",
            "Assets/Sprites/UI/Tabs/ui_tab_icon_quests.png",
            "Assets/Sprites/UI/Tabs/ui_tab_icon_map.png",
            "Assets/Sprites/UI/Tabs/ui_tab_icon_system.png",
            "Assets/Sprites/UI/Slots/ui_slot_square_normal.png",
            "Assets/Sprites/UI/Slots/ui_slot_square_active.png",
            "Assets/Sprites/UI/Slots/ui_slot_circle_normal.png",
            "Assets/Sprites/UI/Slots/ui_slot_icon_helmet.png",
            "Assets/Sprites/UI/Slots/ui_slot_icon_mask.png",
            "Assets/Sprites/UI/Slots/ui_slot_icon_armor.png",
            "Assets/Sprites/UI/Slots/ui_slot_icon_boots.png",
            "Assets/Sprites/UI/Slots/ui_slot_icon_accessory.png",
            "Assets/Sprites/UI/Skills/skill_active_piercing_dash.png",
            "Assets/Sprites/UI/Skills/skill_active_whirlwind.png",
            "Assets/Sprites/UI/Skills/skill_active_leap_slash.png",
            "Assets/Sprites/UI/Skills/skill_active_guard.png",
            "Assets/Sprites/UI/Skills/skill_active_sword_wave.png",
            "Assets/Sprites/UI/Talents/talent_passive_strength.png",
            "Assets/Sprites/UI/Talents/talent_passive_precision.png",
            "Assets/Sprites/UI/Talents/talent_passive_agility.png",
            "Assets/Sprites/UI/Talents/talent_passive_serenity.png",
            "Assets/Sprites/UI/Talents/talent_passive_fortitude.png",
            "Assets/Sprites/UI/Talents/talent_passive_bloodblade.png",
            "Assets/Sprites/UI/Inventory/ui_filter_all.png",
            "Assets/Sprites/UI/Inventory/ui_filter_helmet.png",
            "Assets/Sprites/UI/Inventory/ui_filter_mask.png",
            "Assets/Sprites/UI/Inventory/ui_filter_armor.png",
            "Assets/Sprites/UI/Inventory/ui_filter_boots.png",
            "Assets/Sprites/UI/Inventory/ui_filter_accessory.png",
            "Assets/Sprites/UI/Inventory/ui_filter_consumable.png",
            "Assets/Sprites/UI/Inventory/ui_filter_key.png",
            "Assets/Sprites/UI/Inventory/ui_filter_material.png",
            "Assets/Sprites/UI/Character/portrait_aren.png",
            "Assets/Sprites/UI/Character/ui_char_header_plate.png",
            "Assets/Sprites/UI/Character/ui_char_stat_box.png",
            "Assets/Sprites/UI/Character/ui_char_emblem.png",
            "Assets/Sprites/UI/Character/ui_char_sticker_valley.png",
            "Assets/Sprites/UI/Quests/ui_quest_icon_main.png",
            "Assets/Sprites/UI/Quests/ui_quest_icon_side.png",
            "Assets/Sprites/UI/Quests/ui_quest_star_filled.png",
            "Assets/Sprites/UI/Quests/ui_quest_star_empty.png",
            "Assets/Sprites/UI/Quests/ui_quest_check_empty.png",
            "Assets/Sprites/UI/Quests/ui_quest_check_done.png",
            "Assets/Sprites/UI/Quests/ui_quest_icon_reward.png",
            "Assets/Sprites/UI/System/ui_sys_icon_display.png",
            "Assets/Sprites/UI/System/ui_sys_icon_audio.png",
            "Assets/Sprites/UI/System/ui_sys_icon_controls.png",
            "Assets/Sprites/UI/System/ui_sys_icon_exit.png",
            "Assets/Sprites/UI/System/ui_sys_header_ribbon.png",
            "Assets/Sprites/UI/System/ui_sys_arrow_left.png",
            "Assets/Sprites/UI/System/ui_sys_slider_track.png",
            "Assets/Sprites/UI/System/ui_sys_slider_fill.png",
            "Assets/Sprites/UI/Map/world_map_ch1.png",
            "Assets/Sprites/UI/Map/world_map_ch2.png",
            "Assets/Sprites/UI/Map/ui_minimap_pin_player.png",
            "Assets/Sprites/UI/Map/ui_minimap_pin_checkpoint.png",
            "Assets/Sprites/UI/Map/ui_minimap_pin_boss.png",
            "Assets/Sprites/UI/Map/ui_minimap_pin_quest.png"
        };

        private const string VillageSheetPath = "Assets/Sprites/Environment/Chapter1/chapter1_moc_khe_village_64px.png";
        private const string CampfireFlameMatPath = "Assets/Materials/FX/Mat_FireFlame_Map1A.mat";
        private const string CampfireGlowMatPath = "Assets/Materials/FX/Mat_GlowFire_Map1A.mat";
        private const string CampfireEmbersMatPath = "Assets/Materials/FX/Mat_CampfireEmbers.mat";
        private const string CampfireSmokeMatPath = "Assets/Materials/FX/Mat_CampfireSmoke.mat";

        [MenuItem("ThungLungVanMoc/Setup Phase 1 UI Theme & Sprites", priority = 7)]
        public static void SetupAllUiSpritesAndTheme()
        {
            AssetDatabase.Refresh();

            int configured = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < TargetPaths.Length; i++)
                {
                    string path = TargetPaths[i];
                    if (!File.Exists(path))
                    {
                        Debug.LogWarning($"[UiThemeSetup] Missing PNG: {path}");
                        continue;
                    }

                    TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (imp == null) continue;

                    string name = Path.GetFileNameWithoutExtension(path);
                    bool isWorldMap = name == "world_map_ch1" || name == "world_map_ch2";
                    bool isCheckpoint = name == "checkpoint_inactive" || name == "checkpoint_active";

                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.filterMode = FilterMode.Bilinear;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.mipmapEnabled = false;
                    imp.alphaIsTransparency = !isWorldMap;
                    imp.maxTextureSize = isWorldMap ? 2048 : 1024;
                    imp.spritePixelsPerUnit = isCheckpoint ? 510f : 100f;

                    TextureImporterSettings texSettings = new TextureImporterSettings();
                    imp.ReadTextureSettings(texSettings);
                    texSettings.spriteMeshType = SpriteMeshType.FullRect;
                    if (isCheckpoint)
                    {
                        texSettings.spriteAlignment = (int)SpriteAlignment.Custom;
                        texSettings.spritePivot = new Vector2(0.5f, 0.14f);
                    }
                    else
                    {
                        texSettings.spriteAlignment = (int)SpriteAlignment.Center;
                        texSettings.spritePivot = new Vector2(0.5f, 0.5f);
                    }

                    if (NineSliceBorders.TryGetValue(name, out Vector4 border))
                    {
                        imp.spriteBorder = border;
                        texSettings.spriteBorder = border;
                    }
                    else
                    {
                        imp.spriteBorder = Vector4.zero;
                        texSettings.spriteBorder = Vector4.zero;
                    }

                    imp.SetTextureSettings(texSettings);
                    imp.SaveAndReimport();
                    configured++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();

            if (!AssetDatabase.IsValidFolder(ThemeAssetDir))
            {
                AssetDatabase.CreateFolder("Assets/_Game", "Resources");
            }

            UiThemeConfig cfg = AssetDatabase.LoadAssetAtPath<UiThemeConfig>(ThemeAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<UiThemeConfig>();
                AssetDatabase.CreateAsset(cfg, ThemeAssetPath);
            }

            int wired = 0;
            Type cfgType = typeof(UiThemeConfig);
            for (int i = 0; i < TargetPaths.Length; i++)
            {
                string path = TargetPaths[i];
                string fieldName = Path.GetFileNameWithoutExtension(path);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                FieldInfo fi = cfgType.GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
                if (fi != null && fi.FieldType == typeof(Sprite) && sp != null)
                {
                    fi.SetValue(cfg, sp);
                    wired++;
                }
            }

            // Wire pixel-art Map1A campfire sprite & FX materials (and unlink retired oversized AI checkpoint sprites)
            UnityEngine.Object[] villageAssets = AssetDatabase.LoadAllAssetsAtPath(VillageSheetPath);
            if (villageAssets != null)
            {
                for (int i = 0; i < villageAssets.Length; i++)
                {
                    if (villageAssets[i] is Sprite s && s.name == "campfire_ring_stone")
                    {
                        cfg.pixel_campfire_lit = s;
                        break;
                    }
                }
            }
            cfg.campfire_flame_material = AssetDatabase.LoadAssetAtPath<Material>(CampfireFlameMatPath);
            cfg.campfire_glow_material = AssetDatabase.LoadAssetAtPath<Material>(CampfireGlowMatPath);
            cfg.campfire_embers_material = AssetDatabase.LoadAssetAtPath<Material>(CampfireEmbersMatPath);
            cfg.campfire_smoke_material = AssetDatabase.LoadAssetAtPath<Material>(CampfireSmokeMatPath);
            cfg.checkpoint_inactive = null;
            cfg.checkpoint_active = null;

            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[UiThemeSetup] Configured {configured}/{TargetPaths.Length} TextureImporters and wired {wired} sprites into {ThemeAssetPath}.");
        }
    }
}
