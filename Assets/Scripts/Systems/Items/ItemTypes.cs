using System;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    public enum ItemCategory
    {
        Equipment = 0,
        Consumable = 1,
        Material = 2,
        Quest = 3
    }

    public enum EquipSlot
    {
        None = 0,
        ArmorSet = 1,
        Accessory = 2
    }

    public enum ConsumableGroup
    {
        None = 0,
        Potion = 1,
        Food = 2
    }

    public enum ItemRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Relic = 3
    }

    [Serializable]
    public sealed class ItemStackSave
    {
        public string itemId;
        public int quantity;

        public ItemStackSave() { }

        public ItemStackSave(string id, int qty)
        {
            itemId = id;
            quantity = Mathf.Max(0, qty);
        }
    }

    [Serializable]
    public sealed class RecipeIngredient
    {
        public string itemId;
        public int quantity = 1;

        public RecipeIngredient() { }

        public RecipeIngredient(string id, int qty)
        {
            itemId = id;
            quantity = Mathf.Max(1, qty);
        }
    }

    [Serializable]
    public struct ActiveBuffState
    {
        public string itemId;
        public float remaining;
        public float duration;
        public float atkPct;
        public float critRatePct;
        public float drPct;
        public float staminaRegenPct;
        public float goldGainPct;
        public bool immunePoison;
        public bool immuneFire;

        public bool IsActive => !string.IsNullOrEmpty(itemId) && remaining > 0.001f;

        public void Clear()
        {
            itemId = string.Empty;
            remaining = 0f;
            duration = 0f;
            atkPct = 0f;
            critRatePct = 0f;
            drPct = 0f;
            staminaRegenPct = 0f;
            goldGainPct = 0f;
            immunePoison = false;
            immuneFire = false;
        }
    }

    public static class ItemUiHelpers
    {
        public static Color GetRarityColor(ItemRarity rarity, bool onLightParchment)
        {
            if (onLightParchment)
            {
                return rarity switch
                {
                    ItemRarity.Uncommon => new Color(0.14f, 0.42f, 0.22f, 1f),
                    ItemRarity.Rare => new Color(0.36f, 0.16f, 0.56f, 1f),
                    ItemRarity.Relic => new Color(0.62f, 0.36f, 0.04f, 1f),
                    _ => new Color(0.23f, 0.15f, 0.09f, 1f)
                };
            }

            return rarity switch
            {
                ItemRarity.Uncommon => new Color(0.48f, 0.88f, 0.52f, 1f),
                ItemRarity.Rare => new Color(0.76f, 0.52f, 0.98f, 1f),
                ItemRarity.Relic => new Color(0.99f, 0.80f, 0.32f, 1f),
                _ => new Color(0.94f, 0.90f, 0.82f, 1f)
            };
        }

        public static Color GetRarityFrameTint(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Uncommon => new Color(0.44f, 0.82f, 0.48f, 1f),
                ItemRarity.Rare => new Color(0.72f, 0.48f, 0.95f, 1f),
                ItemRarity.Relic => new Color(0.98f, 0.78f, 0.28f, 1f),
                _ => Color.white
            };
        }

        public static string GetRarityLabel(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Uncommon => "Tinh xảo",
            ItemRarity.Rare => "Hiếm",
            ItemRarity.Relic => "Di vật",
            _ => "Thường"
        };

        public static string GetTypeBadgeText(ItemDefinitionSO def)
        {
            if (def == null) return string.Empty;
            if (def.category == ItemCategory.Equipment)
                return def.equipSlot == EquipSlot.ArmorSet ? "Bộ Giáp" : "Phụ kiện";
            if (def.category == ItemCategory.Consumable)
            {
                if (def.consumableGroup == ConsumableGroup.Potion)
                    return def.allowQuickSlot ? "Thuốc · Ô nhanh" : "Thuốc";
                if (def.consumableGroup == ConsumableGroup.Food)
                    return def.outOfCombatOnly ? "Thức ăn · Ngoài trận" : "Thức ăn";
                return "Tiêu hao";
            }
            if (def.category == ItemCategory.Quest) return "Nhiệm vụ";
            return "Nguyên liệu";
        }
    }
}
