#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.MiniBoss;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Idempotent Editor generator creating Phase 1 ItemDefinitionSOs, CraftingRecipeSOs,
    /// Point-filtered sprite import settings under Assets/Sprites/Items/, and Resources/ItemDatabase.asset.
    /// </summary>
    public static class ItemDatabaseSetupEditor
    {
        private const string IconFolder = "Assets/Sprites/Items";
        private const string PropFolder = "Assets/Sprites/Environment/Props";
        private const string ArmorSheetPath = "Assets/Sprites/Player/Armors/MocKhe/aren_moc_khe_guardian_sprint_roll_sheet.png";
        private const string ArmorSmoothSheetPath = "Assets/Sprites/Player/Armors/MocKhe/aren_moc_khe_guardian_smooth_sheet.png";
        private const string ShadowFangFolder = "Assets/Sprites/Enemies/MiniBoss_ShadowFang";
        private const string ShadowFangAudioFolder = "Assets/Audio/Enemies/MiniBoss_ShadowFang";
        private const string ShadowFangLibPath = "Assets/Resources/ShadowFangAssetLibrary.asset";
        private const string ItemFolder = "Assets/ScriptableObjects/Items";
        private const string RecipeFolder = "Assets/ScriptableObjects/Recipes";
        private const string DatabasePath = "Assets/Resources/ItemDatabase.asset";

        [MenuItem("ThungLungVanMoc/Setup Phase 1 Item Database")]
        public static void SetupDatabase()
        {
            EnsureFolder("Assets/ScriptableObjects");
            EnsureFolder(ItemFolder);
            EnsureFolder(RecipeFolder);
            EnsureFolder("Assets/Resources");

            ConfigureAllItemIconImports();
            ConfigureEnvironmentPropImports();
            Sprite[] mocKheSprintRoll = ConfigureAndLoadMocKheArmorSheet();
            Sprite[] mocKheSmooth48 = ConfigureAndLoadMocKheSmoothSheet();
            ConfigureAndBuildShadowFangLibrary();
            SkillVfxAssetPostprocessor.SyncSkillVfxAndAudioLibraries(logResult: false);

            ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(DatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<ItemDatabaseSO>();
                AssetDatabase.CreateAsset(db, DatabasePath);
            }

            db.goldCoinIcon = LoadIcon("item_gold_coin");
            db.items = new List<ItemDefinitionSO>();
            db.recipes = new List<CraftingRecipeSO>();

            // === MATERIALS (7) ===
            db.items.Add(UpsertItem("mat_slime_gel", "Dịch Slime",
                "Chất dịch dẻo xanh thu từ Slime thường, dùng chế tạo và nâng cấp vũ khí.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Common,
                true, 99, 0, 6, false, iconName: "mat_slime_gel"));

            db.items.Add(UpsertItem("mat_mist_gel", "Dịch Sương Tinh Khiết",
                "Tinh chất sương mát lành tụ lại trong thân Slime Sương ở vùng đất tha hóa.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Uncommon,
                true, 99, 0, 14, false, iconName: "mat_mist_gel"));

            db.items.Add(UpsertItem("mat_wolf_fang", "Nanh Sói",
                "Chiếc nanh sắc cứng của Sói rừng Mộc Khê, nguyên liệu rèn Kiếm Cổ.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Common,
                true, 99, 0, 10, false, iconName: "mat_wolf_fang"));

            db.items.Add(UpsertItem("mat_alpha_pelt", "Da Sói Đầu Đàn",
                "Tấm da dày ánh bạc của Sói Sương Đầu Đàn canh giữ Kiếm Tràng.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Uncommon,
                true, 99, 0, 28, false, iconName: "mat_alpha_pelt"));

            db.items.Add(UpsertItem("mat_crystal_shard", "Mảnh Tinh Thể Sương",
                "Mảnh kết tinh tím nhạt vỡ ra từ Mắt Tinh Thể tại Cổng Đền.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Uncommon,
                true, 99, 0, 16, false, iconName: "mat_crystal_shard"));

            db.items.Add(UpsertItem("mat_crystal_core", "Lõi Tinh Thể Tím",
                "Lõi năng lượng cô đặc hiếm gặp trong các Mắt Tinh Thể cổ.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Rare,
                true, 99, 0, 40, false, iconName: "mat_crystal_core"));

            db.items.Add(UpsertItem("mat_guardian_core", "Lõi Cổ Điện",
                "Di vật duy nhất kết tinh từ Hộ Vệ Cổ Điện. Dùng rèn Dây Chuyền Cổ Điện.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Relic,
                false, 1, 0, 0, true, iconName: "mat_guardian_core"));

            db.items.Add(UpsertItem("mat_guardian_shard", "Mảnh Lõi Cổ Điện",
                "Mảnh tinh thể tím-vàng rơi ra từ Hộ Vệ Cổ Điện. Dùng rèn Kiếm Cổ +2 và đánh thức Kiếm Khí Xanh Lục.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Relic,
                true, 99, 0, 0, true, iconName: "mat_guardian_shard"));

            // === CHAPTER 2 MATERIALS (5 — Rừng Thì Thầm & Boss Hộ Vệ Cổ Thụ) ===
            db.items.Add(UpsertItem("mat_bramble_thorn", "Gai Độc Rừng Sâu",
                "Gai sắc rỉ nhựa độc thu từ Kẻ Rình Rập Bụi Gai trong Rừng Thì Thầm. Dùng rèn Kiếm Cổ +3 và Bùa Giải Độc.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Uncommon,
                true, 99, 0, 18, false, iconName: "mat_bramble_thorn"));

            db.items.Add(UpsertItem("mat_void_spore", "Bào Tử Sương Rỗng",
                "Túi bào tử phát sáng tím rơi từ U Linh Bào Tử. Nguyên liệu điều chế Linh Dược Kháng và rèn phụ kiện Chương 2.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Uncommon,
                true, 99, 0, 22, false, iconName: "mat_void_spore"));

            db.items.Add(UpsertItem("mat_living_amber", "Hổ Phách Nhựa Sống",
                "Khối nhựa sống kết tinh hiếm gặp từ quái rừng sâu, lưu giữ sinh lực thanh tẩy của đại cổ thụ.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Rare,
                true, 99, 0, 48, false, iconName: "mat_living_amber"));

            db.items.Add(UpsertItem("mat_ancient_bark_shard", "Mảnh Vỏ Cổ Thụ",
                "Phiến vỏ thiết mộc khắc cổ văn tách ra từ Hộ Vệ Cổ Thụ (Map 2D). Dùng rèn Kiếm Cổ +4 và Hộ Phù Cổ Thụ.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Rare,
                true, 99, 0, 65, false, iconName: "mat_ancient_bark_shard"));

            db.items.Add(UpsertItem("mat_ancient_tree_heart", "Trái Tim Cổ Thụ",
                "Di vật duy nhất kết tinh sau khi giải thoát Hộ Vệ Cổ Thụ. Dùng rèn Hộ Phù Cổ Thụ miễn nhiễm toàn diện Độc & Lửa.",
                ItemCategory.Material, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Relic,
                false, 1, 0, 0, true, iconName: "mat_ancient_tree_heart"));

            // === CONSUMABLES — POTIONS (4, allowQuickSlot = true) ===
            db.items.Add(UpsertItem("con_hp_potion_1", "Bình Máu I",
                "Thuốc hồi phục thảo mộc cơ bản, uống nhanh ngay trong giao tranh.",
                ItemCategory.Consumable, EquipSlot.None, ConsumableGroup.Potion, true, ItemRarity.Common,
                true, 20, 35, 16, false, iconName: "con_hp_potion_1",
                healHpPct: 35f, cooldownSeconds: 2.5f));

            db.items.Add(UpsertItem("con_stamina_potion_1", "Bình Stamina",
                "Nước chiết rễ rừng giúp lấy lại nhịp thở và thể lực tức thì.",
                ItemCategory.Consumable, EquipSlot.None, ConsumableGroup.Potion, true, ItemRarity.Common,
                true, 20, 25, 11, false, iconName: "con_stamina_potion_1",
                restoreStaminaPct: 65f, cooldownSeconds: 1.5f));

            db.items.Add(UpsertItem("con_atk_tonic", "Thuốc Cường Lực",
                "Dược tử kích thích sức chiến đấu trong 30 giây.",
                ItemCategory.Consumable, EquipSlot.None, ConsumableGroup.Potion, true, ItemRarity.Uncommon,
                true, 10, 60, 27, false, iconName: "con_atk_tonic",
                buffAtkPct: 20f, buffCritRatePct: 8f, buffDuration: 30f, cooldownSeconds: 2.0f));

            db.items.Add(UpsertItem("con_ward_tonic", "Thuốc Hộ Thể",
                "Dịch bảo hộ kết thành lớp sương mỏng giảm sát thương trong 30 giây.",
                ItemCategory.Consumable, EquipSlot.None, ConsumableGroup.Potion, true, ItemRarity.Uncommon,
                true, 10, 60, 27, false, iconName: "con_ward_tonic",
                buffDrPct: 15f, buffDuration: 30f, cooldownSeconds: 2.0f));

            // === CHAPTER 2 STATUS-CURE & IMMUNITY POTIONS (2, allowQuickSlot = true) ===
            db.items.Add(UpsertItem("con_antidote_sap", "Thuốc Giải Độc Nhựa Sống",
                "Lập tức giải trừ làm chậm/độc, hồi 20% HP và ban Miễn Nhiễm Độc suốt 25 giây khi đi qua Bụi Gai Độc hay vũng bào tử.",
                ItemCategory.Consumable, EquipSlot.None, ConsumableGroup.Potion, true, ItemRarity.Uncommon,
                true, 15, 55, 24, false, iconName: "con_antidote_sap",
                healHpPct: 20f, curesStatusEffects: true, buffPoisonImmunity: true, buffDuration: 25f, cooldownSeconds: 2.0f));

            db.items.Add(UpsertItem("con_elemental_ward_elixir", "Linh Dược Kháng Độc & Lửa",
                "Bí dược của Lão Du Thương Mộc Hiên: giải trạng thái bất lợi, +18% Giảm ST và Miễn Nhiễm cả Độc lẫn Lửa/Mạch Sương trong 35 giây!",
                ItemCategory.Consumable, EquipSlot.None, ConsumableGroup.Potion, true, ItemRarity.Rare,
                true, 10, 95, 42, false, iconName: "con_elemental_ward_elixir",
                buffDrPct: 18f, curesStatusEffects: true, buffPoisonImmunity: true, buffFireImmunity: true, buffDuration: 35f, cooldownSeconds: 2.5f));

            // === CONSUMABLES — FOOD (2, allowQuickSlot = false) ===
            db.items.Add(UpsertItem("con_village_bread", "Bánh Mì Nóng",
                "Ổ bánh mì thơm lừng vừa ra lò ở Mộc Khê. Chỉ ăn được khi ngoài giao tranh.",
                ItemCategory.Consumable, EquipSlot.None, ConsumableGroup.Food, false, ItemRarity.Common,
                true, 20, 18, 8, false, iconName: "con_village_bread",
                healHpPct: 25f, cooldownSeconds: 3.0f, outOfCombatOnly: true));

            db.items.Add(UpsertItem("con_moc_khe_tea", "Trà Mộc Khê",
                "Trà lá rừng ấm áp giúp hồi thể lực nhanh và tăng Vàng rơi trong 3 phút.",
                ItemCategory.Consumable, EquipSlot.None, ConsumableGroup.Food, false, ItemRarity.Common,
                true, 10, 30, 14, false, iconName: "con_moc_khe_tea",
                buffStaminaRegenPct: 15f, buffGoldGainPct: 10f, buffDuration: 180f, cooldownSeconds: 2.0f, outOfCombatOnly: false));

            // === EQUIPMENT (5) ===
            ItemDefinitionSO guardianSet = UpsertItem("set_moc_khe_guardian", "Bộ Hộ Vệ Mộc Khê",
                "Chiến lợi phẩm độc quyền từ Chiến Lang Hắc Sương tại Rừng Kiếm. Áo choàng xanh lục bảo vệ người thừa kế Mộc Khê.",
                ItemCategory.Equipment, EquipSlot.ArmorSet, ConsumableGroup.None, false, ItemRarity.Uncommon,
                false, 1, 0, 100, false, iconName: "set_moc_khe_guardian",
                maxHp: 45, maxStamina: 15f, damageReductionPct: 7f, attackSpeedBonus: 0.05f,
                useCloakTint: false, cloakTintColor: Color.white);
            bool guardianDirty = false;
            if (mocKheSprintRoll != null && mocKheSprintRoll.Length == 30)
            {
                guardianSet.overrideSprintRollSprites = mocKheSprintRoll;
                guardianDirty = true;
            }
            if (mocKheSmooth48 != null && mocKheSmooth48.Length == 48)
            {
                guardianSet.overrideSprites = mocKheSmooth48;
                guardianDirty = true;
            }
            if (guardianDirty)
                EditorUtility.SetDirty(guardianSet);
            db.items.Add(guardianSet);

            db.items.Add(UpsertItem("acc_moc_khe_charm", "Bùa Mộc Khê",
                "Mặt bùa khắc hình lá cổ đem lại sinh lực vững vàng cho lữ khách.",
                ItemCategory.Equipment, EquipSlot.Accessory, ConsumableGroup.None, false, ItemRarity.Common,
                false, 1, 110, 50, false, iconName: "acc_moc_khe_charm",
                maxHp: 20, damageReductionPct: 4f));

            db.items.Add(UpsertItem("acc_crystal_ring", "Nhẫn Tinh Thể",
                "Chiếc nhẫn bạc khảm đá tím sắc bén giúp đòn kiếm thêm uy lực.",
                ItemCategory.Equipment, EquipSlot.Accessory, ConsumableGroup.None, false, ItemRarity.Uncommon,
                false, 1, 160, 72, false, iconName: "acc_crystal_ring",
                atk: 5, critRatePct: 5f));

            db.items.Add(UpsertItem("acc_shadow_fang_ring", "Nhẫn Nanh Hắc Sương",
                "Chiến lợi phẩm từ Chiến Lang Hắc Sương. Nanh tinh thể tím ngân rung theo từng nhịp kiếm.",
                ItemCategory.Equipment, EquipSlot.Accessory, ConsumableGroup.None, false, ItemRarity.Rare,
                false, 1, 0, 0, true, iconName: "acc_shadow_fang_ring",
                atk: 8, critRatePct: 7f, staminaRegen: 2.2f));

            db.items.Add(UpsertItem("acc_guardian_pendant", "Dây Chuyền Cổ Điện",
                "Di vật cổ rèn duy nhất từ Lõi Cổ Điện, cộng hưởng trực tiếp với Kiếm Cổ.",
                ItemCategory.Equipment, EquipSlot.Accessory, ConsumableGroup.None, false, ItemRarity.Relic,
                false, 1, 0, 0, true, iconName: "acc_guardian_pendant",
                maxHp: 25, buffAtkPct: 10f, critRatePct: 6f));

            // === CHAPTER 2 IMMUNITY ACCESSORIES (3) ===
            db.items.Add(UpsertItem("acc_antidote_talisman", "Bùa Giải Độc Rừng Sâu",
                "Mặt bùa ngọc nhựa sống chặn đứng độc tính từ Bụi Gai Độc và vũng bào tử trong Rừng Thì Thầm.",
                ItemCategory.Equipment, EquipSlot.Accessory, ConsumableGroup.None, false, ItemRarity.Uncommon,
                false, 1, 210, 95, false, iconName: "acc_antidote_talisman",
                maxHp: 30, grantsPoisonImmunity: true));

            db.items.Add(UpsertItem("acc_ember_ward_ring", "Nhẫn Kháng Hỏa & Sương",
                "Chiếc nhẫn khắc cổ ấn lửa-ngọc giúp băng qua Mạch Sương Phun Trào và thiêu đốt mà không hề hấn.",
                ItemCategory.Equipment, EquipSlot.Accessory, ConsumableGroup.None, false, ItemRarity.Rare,
                false, 1, 260, 118, false, iconName: "acc_ember_ward_ring",
                atk: 6, damageReductionPct: 6f, grantsFireImmunity: true));

            db.items.Add(UpsertItem("acc_ancient_tree_amulet", "Hộ Phù Cổ Thụ",
                "Di vật tối thượng Chương 2 rèn từ Trái Tim Cổ Thụ: tăng mạnh sinh lực, công kích và Miễn Nhiễm vĩnh viễn Độc & Lửa.",
                ItemCategory.Equipment, EquipSlot.Accessory, ConsumableGroup.None, false, ItemRarity.Relic,
                false, 1, 0, 0, true, iconName: "acc_ancient_tree_amulet",
                maxHp: 55, buffAtkPct: 12f, damageReductionPct: 8f, grantsPoisonImmunity: true, grantsFireImmunity: true));

            // === LORE / READABLE RELICS (4, ItemCategory.Quest, unsellable) ===
            db.items.Add(UpsertItem("lore_valley_chronicle", "Biên Niên Thung Lũng",
                "Cuộn giấy ngả vàng ghi lại buổi đầu thành lập làng Mộc Khê bên hồ linh.",
                ItemCategory.Quest, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Common,
                false, 1, 0, 0, true, iconName: "lore_valley_chronicle",
                loreBodyText:
                    "BIÊN NIÊN THUNG LŨNG MỘC KHÊ\n\n" +
                    "Năm đầu sau Cơn Sương Trắng, ba gia tộc dựng nên cối xay gió phía Tây và khơi dòng suối từ đỉnh đá về hồ linh. " +
                    "Họ khắc giao ước giữ yên vùng đất chuyển giao: phía Đông là Kiếm Tràng, nơi cắm thanh cổ kiếm phong ấn mạch sương rỗng.\n\n" +
                    "Người chép sử già dặn lại: \"Khi gió Bắc mang theo mùi phấn tím từ Cổng Đền, hãy tìm chiếc hộp sắt cũ bên cối xay gió. " +
                    "Đừng quên rằng một ngôi làng bình yên chỉ đứng vững nhờ những người dám bước qua màn sương.\""));

            db.items.Add(UpsertItem("lore_sword_oath", "Lời Thề Kiếm Cổ",
                "Ghi chép cổ bị rách góc về giao ước rèn 10 ấn cộng hưởng của Kiếm Cổ.",
                ItemCategory.Quest, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Uncommon,
                false, 1, 0, 0, true, iconName: "lore_sword_oath",
                loreBodyText:
                    "LỜI THỀ KIẾM CỔ\n\n" +
                    "Thanh kiếm nơi Kiếm Tràng không chỉ là sắt thép — nó mang mười Ấn Cộng Hưởng (+0 đến +10) ngủ yên dọc theo sống lưỡi.\n\n" +
                    "Tại Mộc Khê, lò rèn cũ chỉ đủ đánh thức hai ấn đầu (+1 và +2) bằng nanh sói, dịch slime và mảnh tinh thể. " +
                    "Những ấn sâu hơn đòi hỏi quặng của Rừng Thì Thầm và tro cốt các vị thủ vệ xa xưa.\n\n" +
                    "\"Người cầm kiếm phải vượt qua thử thách né tránh và chứng minh ý chí qua ba nhịp phong ấn trước khi sương rỗng khuất phục.\""));

            db.items.Add(UpsertItem("lore_mira_note_2", "Mẩu Giấy Ướt Của Mira",
                "Mảnh giấy ẩm ướt rơi dưới tán hoa đào linh ở góc Đông-Bắc Cổng Đền.",
                ItemCategory.Quest, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Uncommon,
                false, 1, 0, 0, true, iconName: "lore_mira_note_2",
                loreBodyText:
                    "MẨU GIẤY ƯỚT CỦA MIRA (TRANG RỜI)\n\n" +
                    "Mực đã nhòe đi quá nửa vì sương ẩm từ tán hoa đào tím...\n\n" +
                    "\"Nếu Aren đọc được dòng này, xin đừng vội đuổi theo em một mình. Em đã nghe tiếng thì thầm phát ra phía bên kia Cổng Đền — " +
                    "từ tận sâu trong Rừng Thì Thầm (Chương 2). Có ai đó đang gọi tên những tinh thể cũ và làm chúng rỉ ra khói tím.\n\n" +
                    "Giữ chặt thanh kiếm nhé. Em để lại dấu ở đây trước khi bóng đen phía Bắc nuốt mất con đường.\""));

            db.items.Add(UpsertItem("lore_temple_seal", "Mảnh Văn Bia Cổ Điện",
                "Phiến đá tím vỡ khắc sơ đồ 4 cụm phong ấn bao quanh Đấu Trường Hộ Vệ.",
                ItemCategory.Quest, EquipSlot.None, ConsumableGroup.None, false, ItemRarity.Rare,
                false, 1, 0, 0, true, iconName: "lore_temple_seal",
                loreBodyText:
                    "VĂN BIA PHONG ẤN CỔ ĐIỆN\n\n" +
                    "Bốn cụm tinh thể bao quanh Cổng Đền là bốn khóa giữ chân Hộ Vệ Cổ Điện khỏi cơn tha hóa của Sương Rỗng:\n" +
                    "• Cụm Tây-Nam bên hồ sương.\n" +
                    "• Cụm Đông-Nam dưới vách đá.\n" +
                    "• Cụm Đông-Bắc dưới tán anh đào linh.\n" +
                    "• Cụm Tây-Bắc trong Trũng Sương Cổ.\n\n" +
                    "\"Khi cả bốn khóa vỡ tan, cánh cổng đá sẽ mở đường cho kẻ thách thức giải thoát người hộ vệ đang bị xiềng xích bởi chính lời thề của mình.\""));

            // === PROGRESSIVE FORGE RECIPES (2-Tier-Per-Chapter Sword Formula + Boss Relic Accessory) ===
            db.recipes.Add(UpsertRecipe("recipe_sword_1", "Kiếm Cổ +0 → +1", true, 1, "", 80, 8,
                new List<RecipeIngredient>
                {
                    new RecipeIngredient("mat_slime_gel", 3),
                    new RecipeIngredient("mat_wolf_fang", 4),
                    new RecipeIngredient("mat_crystal_shard", 3)
                },
                "Nâng cấp Kiếm Cổ bậc 1 (+8 ATK). Kết hợp nguyên liệu cả 3 nhóm quái Chương 1."));

            db.recipes.Add(UpsertRecipe("recipe_sword_2", "Kiếm Cổ +1 → +2", true, 2, "", 180, 10,
                new List<RecipeIngredient>
                {
                    new RecipeIngredient("mat_guardian_shard", 1),
                    new RecipeIngredient("mat_alpha_pelt", 1),
                    new RecipeIngredient("mat_mist_gel", 2),
                    new RecipeIngredient("mat_crystal_shard", 4)
                },
                "Nâng cấp Kiếm Cổ bậc 2 (+10 ATK, tổng +18 ATK) & chuyển kiếm khí sang Xanh Lục Ngọc Bích!"));

            db.recipes.Add(UpsertRecipe("recipe_acc_guardian_pendant", "Dây Chuyền Cổ Điện", false, 0, "acc_guardian_pendant", 180, 0,
                new List<RecipeIngredient>
                {
                    new RecipeIngredient("mat_guardian_core", 1),
                    new RecipeIngredient("mat_crystal_core", 2)
                },
                "Di vật rèn duy nhất từ 1 × Lõi Cổ Điện."));

            // === CHAPTER 2 FORGE RECIPES (Sword +3/+4 & Immunity Accessories) ===
            db.recipes.Add(UpsertRecipe("recipe_sword_3", "Kiếm Cổ +2 → +3", true, 3, "", 260, 10,
                new List<RecipeIngredient>
                {
                    new RecipeIngredient("mat_bramble_thorn", 4),
                    new RecipeIngredient("mat_void_spore", 4),
                    new RecipeIngredient("mat_living_amber", 2)
                },
                "Nâng cấp Kiếm Cổ bậc 3 (+10 ATK, tổng +28 ATK) bằng nguyên liệu Rừng Thì Thầm."));

            db.recipes.Add(UpsertRecipe("recipe_sword_4", "Kiếm Cổ +3 → +4", true, 4, "", 380, 11,
                new List<RecipeIngredient>
                {
                    new RecipeIngredient("mat_ancient_bark_shard", 2),
                    new RecipeIngredient("mat_living_amber", 3),
                    new RecipeIngredient("mat_void_spore", 5)
                },
                "Nâng cấp Kiếm Cổ bậc 4 (+11 ATK, tổng +39 ATK) thấm nhuần linh lực Đại Cổ Thụ!"));

            db.recipes.Add(UpsertRecipe("recipe_acc_antidote_talisman", "Bùa Giải Độc Rừng Sâu", false, 0, "acc_antidote_talisman", 120, 0,
                new List<RecipeIngredient>
                {
                    new RecipeIngredient("mat_bramble_thorn", 4),
                    new RecipeIngredient("mat_living_amber", 1)
                },
                "Chế tác phụ kiện Miễn Nhiễm Độc & Làm Chậm khi băng qua Bụi Gai Độc."));

            db.recipes.Add(UpsertRecipe("recipe_acc_ember_ward_ring", "Nhẫn Kháng Hỏa & Sương", false, 0, "acc_ember_ward_ring", 160, 0,
                new List<RecipeIngredient>
                {
                    new RecipeIngredient("mat_void_spore", 4),
                    new RecipeIngredient("mat_living_amber", 2)
                },
                "Chế tác nhẫn +6 ATK, +6% Giảm ST và Miễn Nhiễm Lửa / Mạch Sương Phun Trào."));

            db.recipes.Add(UpsertRecipe("recipe_acc_ancient_tree_amulet", "Hộ Phù Cổ Thụ", false, 0, "acc_ancient_tree_amulet", 280, 0,
                new List<RecipeIngredient>
                {
                    new RecipeIngredient("mat_ancient_tree_heart", 1),
                    new RecipeIngredient("mat_ancient_bark_shard", 2),
                    new RecipeIngredient("mat_living_amber", 2)
                },
                "Di vật tối thượng Chương 2 rèn từ Trái Tim Cổ Thụ — Miễn Nhiễm toàn diện Độc & Lửa!"));

            db.RebuildLookup();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ItemDatabaseSetupEditor] Built {db.items.Count} items & {db.recipes.Count} recipes at {DatabasePath}");
        }

        private static ItemDefinitionSO UpsertItem(
            string id, string displayName, string description,
            ItemCategory category, EquipSlot equipSlot, ConsumableGroup consumableGroup,
            bool allowQuickSlot, ItemRarity rarity,
            bool stackable, int maxStack, int buyPrice, int sellPrice, bool unsellable,
            string iconName,
            int maxHp = 0, float maxStamina = 0f, float staminaRegen = 0f, float damageReductionPct = 0f,
            int atk = 0, float critRatePct = 0f, float critDmgPct = 0f, float attackSpeedBonus = 0f,
            bool useCloakTint = false, Color cloakTintColor = default,
            float healHpPct = 0f, float restoreStaminaPct = 0f,
            float buffAtkPct = 0f, float buffCritRatePct = 0f, float buffDrPct = 0f,
            float buffStaminaRegenPct = 0f, float buffGoldGainPct = 0f,
            float buffDuration = 0f, float cooldownSeconds = 2.0f, bool outOfCombatOnly = false,
            string loreBodyText = "",
            bool grantsPoisonImmunity = false, bool grantsFireImmunity = false,
            bool curesStatusEffects = false, bool buffPoisonImmunity = false, bool buffFireImmunity = false)
        {
            string path = $"{ItemFolder}/{id}.asset";
            ItemDefinitionSO so = AssetDatabase.LoadAssetAtPath<ItemDefinitionSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<ItemDefinitionSO>();
                AssetDatabase.CreateAsset(so, path);
            }

            so.itemId = id;
            so.displayName = displayName;
            so.description = description;
            so.category = category;
            so.equipSlot = equipSlot;
            so.consumableGroup = consumableGroup;
            so.allowQuickSlot = allowQuickSlot;
            so.rarity = rarity;
            so.icon = LoadIcon(iconName);
            so.stackable = stackable;
            so.maxStack = maxStack;
            so.buyPrice = buyPrice;
            so.sellPrice = sellPrice;
            so.unsellable = unsellable;

            so.maxHp = maxHp;
            so.maxStamina = maxStamina;
            so.staminaRegen = staminaRegen;
            so.damageReductionPct = damageReductionPct;
            so.atk = atk;
            so.critRatePct = critRatePct;
            so.critDmgPct = critDmgPct;
            so.attackSpeedBonus = attackSpeedBonus;
            so.grantsPoisonImmunity = grantsPoisonImmunity;
            so.grantsFireImmunity = grantsFireImmunity;

            so.useCloakTint = useCloakTint;
            so.cloakTintColor = useCloakTint ? cloakTintColor : Color.white;

            so.healHpPct = healHpPct;
            so.restoreStaminaPct = restoreStaminaPct;
            so.buffAtkPct = buffAtkPct;
            so.buffCritRatePct = buffCritRatePct;
            so.buffDrPct = buffDrPct;
            so.buffStaminaRegenPct = buffStaminaRegenPct;
            so.buffGoldGainPct = buffGoldGainPct;
            so.curesStatusEffects = curesStatusEffects;
            so.buffPoisonImmunity = buffPoisonImmunity;
            so.buffFireImmunity = buffFireImmunity;
            so.buffDuration = buffDuration;
            so.cooldownSeconds = cooldownSeconds;
            so.outOfCombatOnly = outOfCombatOnly;
            so.loreBodyText = loreBodyText ?? string.Empty;

            EditorUtility.SetDirty(so);
            return so;
        }

        private static CraftingRecipeSO UpsertRecipe(
            string id, string displayName, bool isSwordUpgrade, int targetSwordLevel,
            string resultItemId, int goldCost, int bonusAtkGrant,
            List<RecipeIngredient> ingredients, string notes)
        {
            string path = $"{RecipeFolder}/{id}.asset";
            CraftingRecipeSO so = AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<CraftingRecipeSO>();
                AssetDatabase.CreateAsset(so, path);
            }

            so.recipeId = id;
            so.displayName = displayName;
            so.isSwordUpgrade = isSwordUpgrade;
            so.targetSwordLevel = targetSwordLevel;
            so.resultItemId = resultItemId;
            so.goldCost = goldCost;
            so.bonusAtkGrant = bonusAtkGrant;
            so.ingredients = ingredients;
            so.notes = notes;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static void ConfigureAllItemIconImports()
        {
            if (!Directory.Exists(IconFolder)) return;
            string[] files = Directory.GetFiles(IconFolder, "*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace('\\', '/');
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) continue;

                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (!Mathf.Approximately(imp.spritePixelsPerUnit, 32f)) { imp.spritePixelsPerUnit = 32f; dirty = true; }
                if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
                if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }

                if (dirty) imp.SaveAndReimport();
            }
        }

        private static Sprite LoadIcon(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return null;
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}/{iconName}.png");
        }

        private static void ConfigureEnvironmentPropImports()
        {
            if (!Directory.Exists(PropFolder)) return;
            string[] files = Directory.GetFiles(PropFolder, "*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 64f;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;

                TextureImporterSettings tis = new TextureImporterSettings();
                imp.ReadTextureSettings(tis);
                tis.spriteMeshType = SpriteMeshType.FullRect;
                tis.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                tis.spritePivot = new Vector2(0.5f, 0f);
                imp.SetTextureSettings(tis);
                imp.SaveAndReimport();
            }
        }

        /// <summary>
        /// Imports &amp; slices aren_moc_khe_guardian_sprint_roll_sheet.png with exact parity to
        /// aren_sprint_roll_sheet.png.meta (960x288, 10x3 @ 96x96, PPU=64, Point, Uncompressed,
        /// FullRect, Custom pivot {0.5, 0.19791667}). Returns 30 ordered sprites: down[0..9], right[10..19], up[20..29].
        /// </summary>
        private static Sprite[] ConfigureAndLoadMocKheArmorSheet()
        {
            if (!File.Exists(ArmorSheetPath)) return null;
            AssetDatabase.ImportAsset(ArmorSheetPath, ImportAssetOptions.ForceSynchronousImport);

            string[] rowPrefixes = { "down", "right", "up" };
            int[] unityRowY = { 192, 96, 0 };
            List<string> orderedNames = new List<string>(30);
            List<SpriteRect> specs = new List<SpriteRect>(30);
            Vector2 footPivot = new Vector2(0.5f, 0.19791667f);

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 10; c++)
                {
                    string sName = c < 6
                        ? $"aren_mk_{rowPrefixes[r]}_sprint_{c}"
                        : $"aren_mk_{rowPrefixes[r]}_roll_{c - 6}";
                    orderedNames.Add(sName);
                    specs.Add(new SpriteRect
                    {
                        name = sName,
                        rect = new Rect(c * 96, unityRowY[r], 96, 96),
                        alignment = SpriteAlignment.Custom,
                        pivot = footPivot,
                        spriteID = GUID.Generate()
                    });
                }
            }

            SliceGridSheet(ArmorSheetPath, 64f, FilterMode.Point, 2048, specs);
            return LoadOrderedSubSprites(ArmorSheetPath, orderedNames);
        }

        /// <summary>
        /// Imports &amp; slices aren_moc_khe_guardian_smooth_sheet.png with exact parity to
        /// aren_smooth_sheet.png.meta (1536x288, 16x3 @ 96x96, PPU=64, Point, Uncompressed,
        /// FullRect, Custom pivot {0.5, 0.19791667}). Returns 48 ordered sprites: down[0..15], right[16..31], up[32..47].
        /// </summary>
        private static Sprite[] ConfigureAndLoadMocKheSmoothSheet()
        {
            if (!File.Exists(ArmorSmoothSheetPath)) return null;
            AssetDatabase.ImportAsset(ArmorSmoothSheetPath, ImportAssetOptions.ForceSynchronousImport);

            string[] rowPrefixes = { "down", "right", "up" };
            int[] unityRowY = { 192, 96, 0 };
            List<string> orderedNames = new List<string>(48);
            List<SpriteRect> specs = new List<SpriteRect>(48);
            Vector2 footPivot = new Vector2(0.5f, 0.19791667f);

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 16; c++)
                {
                    string suffix = c < 4 ? $"idle_{c}"
                        : (c < 10 ? $"run_{c - 4}"
                        : (c < 14 ? $"attack_{c - 10}" : $"dash_{c - 14}"));
                    string sName = $"aren_mk_{rowPrefixes[r]}_{suffix}";
                    orderedNames.Add(sName);
                    specs.Add(new SpriteRect
                    {
                        name = sName,
                        rect = new Rect(c * 96, unityRowY[r], 96, 96),
                        alignment = SpriteAlignment.Custom,
                        pivot = footPivot,
                        spriteID = GUID.Generate()
                    });
                }
            }

            SliceGridSheet(ArmorSmoothSheetPath, 64f, FilterMode.Point, 2048, specs);
            return LoadOrderedSubSprites(ArmorSmoothSheetPath, orderedNames);
        }

        private static void ConfigureAndBuildShadowFangLibrary()
        {
            if (!Directory.Exists(ShadowFangFolder)) return;

            ShadowFangAssetLibrary lib = AssetDatabase.LoadAssetAtPath<ShadowFangAssetLibrary>(ShadowFangLibPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<ShadowFangAssetLibrary>();
                AssetDatabase.CreateAsset(lib, ShadowFangLibPath);
            }

            // Portrait (Single UI sprite preserving #1B1424 twilight-plum bg)
            string portPath = $"{ShadowFangFolder}/shadow_fang_portrait.png";
            if (File.Exists(portPath))
            {
                AssetDatabase.ImportAsset(portPath, ImportAssetOptions.ForceSynchronousImport);
                TextureImporter pi = AssetImporter.GetAtPath(portPath) as TextureImporter;
                if (pi != null)
                {
                    pi.textureType = TextureImporterType.Sprite;
                    pi.spriteImportMode = SpriteImportMode.Single;
                    pi.spritePixelsPerUnit = 100f;
                    pi.filterMode = FilterMode.Point;
                    pi.textureCompression = TextureImporterCompression.Uncompressed;
                    pi.mipmapEnabled = false;
                    pi.alphaIsTransparency = true;
                    pi.wrapMode = TextureWrapMode.Clamp;
                    pi.SaveAndReimport();
                }
                lib.portrait = AssetDatabase.LoadAssetAtPath<Sprite>(portPath);
            }

            // Idle 4x3 (128x128 @ PPU=64, Bottom-Center)
            lib.idleFront4 = SliceAndLoadRows($"{ShadowFangFolder}/shadow_fang_idle_sheet.png", 4, 3, 128, 128, 64f, new Vector2(0.5f, 0f), "sf_idle_f", 0);
            lib.idleRight4 = LoadRowSprites($"{ShadowFangFolder}/shadow_fang_idle_sheet.png", "sf_idle_r", 4);
            lib.idleBack4 = LoadRowSprites($"{ShadowFangFolder}/shadow_fang_idle_sheet.png", "sf_idle_b", 4);

            // Run 6x3 (128x128 @ PPU=64, Bottom-Center)
            lib.runFront6 = SliceAndLoadRows($"{ShadowFangFolder}/shadow_fang_run_sheet.png", 6, 3, 128, 128, 64f, new Vector2(0.5f, 0f), "sf_run_f", 0);
            lib.runRight6 = LoadRowSprites($"{ShadowFangFolder}/shadow_fang_run_sheet.png", "sf_run_r", 6);
            lib.runBack6 = LoadRowSprites($"{ShadowFangFolder}/shadow_fang_run_sheet.png", "sf_run_b", 6);

            // 3x2 Attack/Skill sheets (160x160 @ PPU=64, Bottom-Center)
            lib.biteClaw6 = SliceGridAndLoadAll($"{ShadowFangFolder}/shadow_fang_attack_bite_claw_sheet.png", 3, 2, 160, 160, 64f, new Vector2(0.5f, 0f), "sf_bite");
            lib.pounce6 = SliceGridAndLoadAll($"{ShadowFangFolder}/shadow_fang_skill_pounce_sheet.png", 3, 2, 160, 160, 64f, new Vector2(0.5f, 0f), "sf_pounce");
            lib.mistDash6 = SliceGridAndLoadAll($"{ShadowFangFolder}/shadow_fang_skill_mist_dash_sheet.png", 3, 2, 160, 160, 64f, new Vector2(0.5f, 0f), "sf_dash");
            lib.fangWave6 = SliceGridAndLoadAll($"{ShadowFangFolder}/shadow_fang_skill_fang_wave_sheet.png", 3, 2, 160, 160, 64f, new Vector2(0.5f, 0f), "sf_wave");
            lib.howl6 = SliceGridAndLoadAll($"{ShadowFangFolder}/shadow_fang_skill_howl_sheet.png", 3, 2, 160, 160, 64f, new Vector2(0.5f, 0f), "sf_howl");

            // Hurt/Death 4x2 (160x160 @ PPU=64, Bottom-Center)
            Sprite[] hd = SliceGridAndLoadAll($"{ShadowFangFolder}/shadow_fang_hurt_death_sheet.png", 4, 2, 160, 160, 64f, new Vector2(0.5f, 0f), "sf_hd");
            if (hd != null && hd.Length >= 8)
            {
                lib.hurtFall4 = new[] { hd[0], hd[1], hd[2], hd[3] };
                lib.dissolve4 = new[] { hd[4], hd[5], hd[6], hd[7] };
            }

            // VFX 3x2 (96x96 @ PPU=32, Center)
            Sprite[] vfx = SliceGridAndLoadAll($"{ShadowFangFolder}/shadow_fang_vfx_sheet.png", 3, 2, 96, 96, 32f, new Vector2(0.5f, 0.5f), "sf_vfx");
            if (vfx != null && vfx.Length >= 6)
            {
                lib.vfxCrescentWave = vfx[0];
                lib.vfxTripleClaw = vfx[1];
                lib.vfxShockwaveRing = vfx[2];
                lib.vfxSlamBurst = vfx[3];
                lib.vfxCursedRuneAltar = vfx[4];
                lib.vfxMistWispOrb = vfx[5];
            }

            // Synthesized multi-layered Direwolf Audio (Mono, DecompressOnLoad, PCM, Quality 100)
            ConfigureAndWireShadowFangAudio(lib);

            EditorUtility.SetDirty(lib);
            Debug.Log($"[ItemDatabaseSetupEditor] Built {ShadowFangLibPath} successfully.");
        }

        private static void ConfigureAndWireShadowFangAudio(ShadowFangAssetLibrary lib)
        {
            if (lib == null || !Directory.Exists(ShadowFangAudioFolder)) return;

            lib.sfxIntroHowl = ConfigureAndLoadMonoWav($"{ShadowFangAudioFolder}/shadow_fang_intro_howl.wav");
            lib.sfxHowlPhase2 = ConfigureAndLoadMonoWav($"{ShadowFangAudioFolder}/shadow_fang_howl_phase2.wav");
            lib.sfxGrowl = ConfigureAndLoadMonoWav($"{ShadowFangAudioFolder}/shadow_fang_growl.wav");
            lib.sfxBiteSnarl = ConfigureAndLoadMonoWav($"{ShadowFangAudioFolder}/shadow_fang_bite_snarl.wav");
            lib.sfxClawSlash = ConfigureAndLoadMonoWav($"{ShadowFangAudioFolder}/shadow_fang_claw_slash.wav");
            lib.sfxPounceSlam = ConfigureAndLoadMonoWav($"{ShadowFangAudioFolder}/shadow_fang_pounce_slam.wav");
            lib.sfxMistDash = ConfigureAndLoadMonoWav($"{ShadowFangAudioFolder}/shadow_fang_mist_dash.wav");

            // Mirror into legacy alias slots so zero AudioClip fields remain null in YAML
            lib.sfxHowl = lib.sfxIntroHowl;
            lib.sfxBite = lib.sfxBiteSnarl;
            lib.sfxPounce = lib.sfxPounceSlam;
            lib.sfxDash = lib.sfxMistDash;
            lib.sfxWave = lib.sfxClawSlash;
            lib.sfxDeath = lib.sfxHowlPhase2;
        }

        private static AudioClip ConfigureAndLoadMonoWav(string assetPath)
        {
            if (!File.Exists(assetPath)) return null;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            AudioImporter imp = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (imp != null)
            {
                AudioImporterSampleSettings s = imp.defaultSampleSettings;
                bool dirty = !imp.forceToMono || imp.loadInBackground ||
                             s.loadType != AudioClipLoadType.DecompressOnLoad ||
                             s.compressionFormat != AudioCompressionFormat.PCM ||
                             Mathf.Abs(s.quality - 1f) > 0.01f;
                if (dirty)
                {
                    imp.forceToMono = true;
                    imp.loadInBackground = false;
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.PCM;
                    s.quality = 1f;
                    imp.defaultSampleSettings = s;
                    imp.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        }

        private static Sprite[] SliceAndLoadRows(string path, int cols, int rows, int cw, int ch, float ppu, Vector2 pivot, string prefix0, int returnRow)
        {
            if (!File.Exists(path)) return null;
            string[] rowNames = prefix0.Contains("idle")
                ? new[] { "sf_idle_f", "sf_idle_r", "sf_idle_b" }
                : new[] { "sf_run_f", "sf_run_r", "sf_run_b" };
            List<SpriteRect> specs = new List<SpriteRect>(cols * rows);
            for (int r = 0; r < rows; r++)
            {
                int uy = (rows - 1 - r) * ch;
                for (int c = 0; c < cols; c++)
                {
                    specs.Add(new SpriteRect
                    {
                        name = $"{rowNames[r]}_{c}",
                        rect = new Rect(c * cw, uy, cw, ch),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot,
                        spriteID = GUID.Generate()
                    });
                }
            }
            SliceGridSheet(path, ppu, FilterMode.Point, 2048, specs);
            return LoadRowSprites(path, rowNames[returnRow], cols);
        }

        private static Sprite[] SliceGridAndLoadAll(string path, int cols, int rows, int cw, int ch, float ppu, Vector2 pivot, string prefix)
        {
            if (!File.Exists(path)) return null;
            List<SpriteRect> specs = new List<SpriteRect>(cols * rows);
            List<string> names = new List<string>(cols * rows);
            for (int r = 0; r < rows; r++)
            {
                int uy = (rows - 1 - r) * ch;
                for (int c = 0; c < cols; c++)
                {
                    string n = $"{prefix}_{r * cols + c}";
                    names.Add(n);
                    specs.Add(new SpriteRect
                    {
                        name = n,
                        rect = new Rect(c * cw, uy, cw, ch),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot,
                        spriteID = GUID.Generate()
                    });
                }
            }
            SliceGridSheet(path, ppu, FilterMode.Point, 2048, specs);
            return LoadOrderedSubSprites(path, names);
        }

        private static Sprite[] LoadRowSprites(string path, string rowPrefix, int count)
        {
            List<string> names = new List<string>(count);
            for (int i = 0; i < count; i++) names.Add($"{rowPrefix}_{i}");
            return LoadOrderedSubSprites(path, names);
        }

        private static void SliceGridSheet(string path, float ppu, FilterMode filter, int maxSize, List<SpriteRect> rects)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = ppu;
            imp.filterMode = filter;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = maxSize;

            TextureImporterSettings tis = new TextureImporterSettings();
            imp.ReadTextureSettings(tis);
            tis.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(tis);
            imp.SaveAndReimport();

            imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            if (dp == null) return;
            dp.InitSpriteEditorDataProvider();

            SpriteRect[] existing = dp.GetSpriteRects();
            Dictionary<string, GUID> prevIds = new Dictionary<string, GUID>(System.StringComparer.Ordinal);
            if (existing != null)
            {
                for (int i = 0; i < existing.Length; i++)
                    if (!string.IsNullOrEmpty(existing[i].name))
                        prevIds[existing[i].name] = existing[i].spriteID;
            }
            for (int i = 0; i < rects.Count; i++)
            {
                if (prevIds.TryGetValue(rects[i].name, out GUID gid) && !gid.Empty())
                    rects[i].spriteID = gid;
            }

            dp.SetSpriteRects(rects.ToArray());
            ISpriteNameFileIdDataProvider nameId = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameId != null)
            {
                List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>(rects.Count);
                for (int i = 0; i < rects.Count; i++)
                    pairs.Add(new SpriteNameFileIdPair(rects[i].name, rects[i].spriteID));
                nameId.SetNameFileIdPairs(pairs);
            }
            dp.Apply();
            imp.SaveAndReimport();
        }

        private static Sprite[] LoadOrderedSubSprites(string path, List<string> orderedNames)
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(System.StringComparer.Ordinal);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite s && !string.IsNullOrEmpty(s.name))
                    map[s.name] = s;
            }
            Sprite[] outArr = new Sprite[orderedNames.Count];
            for (int i = 0; i < orderedNames.Count; i++)
            {
                if (map.TryGetValue(orderedNames[i], out Sprite s)) outArr[i] = s;
            }
            return outArr;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(leaf))
                AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif
