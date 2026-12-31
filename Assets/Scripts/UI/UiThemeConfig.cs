using UnityEngine;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Full Phase 1 sprite theme configuration for the warm wood / parchment ARPG ESC Menu
    /// and world Checkpoint shrine visuals. Load via Resources/UiThemeConfig.
    /// Populate automatically using menu: ThungLungVanMoc/Setup Phase 1 UI Theme &amp; Sprites.
    /// </summary>
    [CreateAssetMenu(fileName = "UiThemeConfig", menuName = "ThungLungVanMoc/UI Theme Config")]
    public sealed class UiThemeConfig : ScriptableObject
    {
        public const string ResourcesPath = "UiThemeConfig";

        [Header("Panels (3)")]
        public Sprite ui_panel_main_wood;
        public Sprite ui_panel_parchment;
        public Sprite ui_desc_icon_frame;

        [Header("Tabs (8)")]
        public Sprite ui_tab_normal;
        public Sprite ui_tab_active;
        public Sprite ui_tab_icon_character;
        public Sprite ui_tab_icon_skills;
        public Sprite ui_tab_icon_inventory;
        public Sprite ui_tab_icon_quests;
        public Sprite ui_tab_icon_map;
        public Sprite ui_tab_icon_system;

        [Header("Slots (8)")]
        public Sprite ui_slot_square_normal;
        public Sprite ui_slot_square_active;
        public Sprite ui_slot_circle_normal;
        public Sprite ui_slot_icon_helmet;
        public Sprite ui_slot_icon_mask;
        public Sprite ui_slot_icon_armor;
        public Sprite ui_slot_icon_boots;
        public Sprite ui_slot_icon_accessory;

        [Header("Active Skills (5)")]
        public Sprite skill_active_piercing_dash;
        public Sprite skill_active_whirlwind;
        public Sprite skill_active_leap_slash;
        public Sprite skill_active_guard;
        public Sprite skill_active_sword_wave;

        [Header("Passive Talents (6)")]
        public Sprite talent_passive_strength;
        public Sprite talent_passive_precision;
        public Sprite talent_passive_agility;
        public Sprite talent_passive_serenity;
        public Sprite talent_passive_fortitude;
        public Sprite talent_passive_bloodblade;

        [Header("Inventory Filters (9)")]
        public Sprite ui_filter_all;
        public Sprite ui_filter_helmet;
        public Sprite ui_filter_mask;
        public Sprite ui_filter_armor;
        public Sprite ui_filter_boots;
        public Sprite ui_filter_accessory;
        public Sprite ui_filter_consumable;
        public Sprite ui_filter_key;
        public Sprite ui_filter_material;

        [Header("Character Sheet (5)")]
        public Sprite portrait_aren;
        public Sprite ui_char_header_plate;
        public Sprite ui_char_stat_box;
        public Sprite ui_char_emblem;
        public Sprite ui_char_sticker_valley;

        [Header("Quests (7)")]
        public Sprite ui_quest_icon_main;
        public Sprite ui_quest_icon_side;
        public Sprite ui_quest_star_filled;
        public Sprite ui_quest_star_empty;
        public Sprite ui_quest_check_empty;
        public Sprite ui_quest_check_done;
        public Sprite ui_quest_icon_reward;

        [Header("System (8)")]
        public Sprite ui_sys_icon_display;
        public Sprite ui_sys_icon_audio;
        public Sprite ui_sys_icon_controls;
        public Sprite ui_sys_icon_exit;
        public Sprite ui_sys_header_ribbon;
        public Sprite ui_sys_arrow_left;
        public Sprite ui_sys_slider_track;
        public Sprite ui_sys_slider_fill;

        [Header("World Map (6)")]
        public Sprite world_map_ch1;
        public Sprite world_map_ch2;
        public Sprite ui_minimap_pin_player;
        public Sprite ui_minimap_pin_checkpoint;
        public Sprite ui_minimap_pin_boss;
        public Sprite ui_minimap_pin_quest;

        [Header("Pixel-Art Campfire Checkpoint (Reused from Map1A Training Yard)")]
        public Sprite pixel_campfire_lit;
        public Material campfire_flame_material;
        public Material campfire_glow_material;
        public Material campfire_embers_material;
        public Material campfire_smoke_material;

        [Header("Retired Legacy AI Checkpoint Slots (Unlinked)")]
        public Sprite checkpoint_inactive;
        public Sprite checkpoint_active;

        [Header("Optional Future Slots (Safe Null Fallback)")]
        public Sprite ui_stat_hp;
        public Sprite ui_stat_stamina;
        public Sprite ui_stat_atk;
        public Sprite ui_stat_crit;
        public Sprite ui_map_pin_village;
        public Sprite ui_map_pin_locked;

        public Sprite GetTabIcon(int tabIndex) => tabIndex switch
        {
            0 => ui_tab_icon_character,
            1 => ui_tab_icon_skills,
            2 => ui_tab_icon_inventory,
            3 => ui_tab_icon_quests,
            4 => ui_tab_icon_map,
            5 => ui_tab_icon_system,
            _ => null
        };

        public Sprite GetSkillIcon(string skillId) => skillId switch
        {
            "skill_piercing_dash" => skill_active_piercing_dash,
            "skill_whirlwind" => skill_active_whirlwind,
            "skill_leap_slash" => skill_active_leap_slash,
            "skill_guard" => skill_active_guard,
            "skill_sword_wave" => skill_active_sword_wave,
            "talent_strength" => talent_passive_strength,
            "talent_precision" => talent_passive_precision,
            "talent_agility" => talent_passive_agility,
            "talent_serenity" => talent_passive_serenity,
            "talent_fortitude" => talent_passive_fortitude,
            "talent_bloodblade" => talent_passive_bloodblade,
            _ => null
        };

        public Sprite GetFilterIcon(int idx) => idx switch
        {
            0 => ui_filter_all,
            1 => ui_filter_helmet,
            2 => ui_filter_mask,
            3 => ui_filter_armor,
            4 => ui_filter_boots,
            5 => ui_filter_accessory,
            6 => ui_filter_consumable,
            7 => ui_filter_key,
            8 => ui_filter_material,
            _ => null
        };

        public static UiThemeConfig LoadOptional()
        {
            return Resources.Load<UiThemeConfig>(ResourcesPath);
        }
    }
}
