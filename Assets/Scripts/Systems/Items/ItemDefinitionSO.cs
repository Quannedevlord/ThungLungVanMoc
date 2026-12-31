using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Scalable 5-chapter item definition ScriptableObject.
    /// Zero frame redrawing required for ArmorSet visual hooks (optional tint/override reserved for future chapters).
    /// </summary>
    [CreateAssetMenu(fileName = "NewItemDefinition", menuName = "ThungLungVanMoc/Items/Item Definition")]
    public sealed class ItemDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string itemId;
        public string displayName;
        [TextArea(2, 4)] public string description;
        public ItemCategory category = ItemCategory.Material;
        public EquipSlot equipSlot = EquipSlot.None;
        public ConsumableGroup consumableGroup = ConsumableGroup.None;
        public bool allowQuickSlot;
        public ItemRarity rarity = ItemRarity.Common;
        public Sprite icon;
        public bool stackable = true;
        [Min(1)] public int maxStack = 99;

        [Header("Economy")]
        [Min(0)] public int buyPrice;
        [Min(0)] public int sellPrice;
        public bool unsellable;

        [Header("Equipment Stats")]
        public int maxHp;
        public float maxStamina;
        public float staminaRegen;
        [Range(0f, 50f)] public float damageReductionPct;
        public int atk;
        [Range(0f, 100f)] public float critRatePct;
        [Range(0f, 200f)] public float critDmgPct;
        [Range(0f, 1f)] public float attackSpeedBonus;
        public bool grantsPoisonImmunity;
        public bool grantsFireImmunity;

        [Header("ArmorSet Visual Hook (Non-Destructive)")]
        public bool useCloakTint;
        public Color cloakTintColor = Color.white;
        public Sprite[] overrideSprites;
        public Sprite[] overrideSprintRollSprites;
        public RuntimeAnimatorController overrideAnimator;

        [Header("Lore / Readable Document")]
        [TextArea(4, 12)] public string loreBodyText;

        [Header("Consumable Effects")]
        [Range(0f, 100f)] public float healHpPct;
        [Range(0f, 100f)] public float restoreStaminaPct;
        [Range(0f, 200f)] public float buffAtkPct;
        [Range(0f, 100f)] public float buffCritRatePct;
        [Range(0f, 50f)] public float buffDrPct;
        [Range(0f, 200f)] public float buffStaminaRegenPct;
        [Range(0f, 200f)] public float buffGoldGainPct;
        public bool curesStatusEffects;
        public bool buffPoisonImmunity;
        public bool buffFireImmunity;
        [Min(0f)] public float buffDuration;
        [Min(0f)] public float cooldownSeconds = 2.0f;
        public bool outOfCombatOnly;

        public bool IsQuickSlotEligible =>
            category == ItemCategory.Consumable &&
            consumableGroup == ConsumableGroup.Potion &&
            allowQuickSlot;

        public bool IsUnsellableEffective =>
            unsellable || category == ItemCategory.Quest || rarity == ItemRarity.Relic;

        public string BuildCompactEffectText()
        {
            var sb = new System.Text.StringBuilder();

            void AddPart(string text)
            {
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(text);
            }

            if (category == ItemCategory.Equipment)
            {
                if (maxHp > 0) AddPart($"+{maxHp} HP");
                if (maxStamina > 0.01f) AddPart($"+{Mathf.RoundToInt(maxStamina)} Stamina");
                if (staminaRegen > 0.01f) AddPart($"+{staminaRegen:0.#}/s Hồi ST");
                if (atk > 0) AddPart($"+{atk} ATK");
                if (buffAtkPct > 0.01f) AddPart($"+{Mathf.RoundToInt(buffAtkPct)}% ATK");
                if (damageReductionPct > 0.01f) AddPart($"+{Mathf.RoundToInt(damageReductionPct)}% Giảm ST");
                if (critRatePct > 0.01f) AddPart($"+{Mathf.RoundToInt(critRatePct)}% Chí Mạng");
                if (critDmgPct > 0.01f) AddPart($"+{Mathf.RoundToInt(critDmgPct)}% ST Chí Mạng");
                if (attackSpeedBonus > 0.001f) AddPart($"+{attackSpeedBonus:0.00}x Tốc Đánh");
                if (grantsPoisonImmunity && grantsFireImmunity) AddPart("Miễn nhiễm Độc & Lửa");
                else if (grantsPoisonImmunity) AddPart("Miễn nhiễm Độc & Làm Chậm");
                else if (grantsFireImmunity) AddPart("Miễn nhiễm Lửa & Mạch Sương");
            }
            else if (category == ItemCategory.Consumable)
            {
                if (curesStatusEffects) AddPart("Giải Độc & Làm Chậm");
                if (healHpPct > 0.01f) AddPart($"Hồi {Mathf.RoundToInt(healHpPct)}% HP");
                if (restoreStaminaPct > 0.01f) AddPart($"Hồi {Mathf.RoundToInt(restoreStaminaPct)}% Stamina");
                if (buffAtkPct > 0.01f) AddPart($"+{Mathf.RoundToInt(buffAtkPct)}% ATK");
                if (buffCritRatePct > 0.01f) AddPart($"+{Mathf.RoundToInt(buffCritRatePct)}% Chí Mạng");
                if (buffDrPct > 0.01f) AddPart($"+{Mathf.RoundToInt(buffDrPct)}% Giảm ST");
                if (buffPoisonImmunity && buffFireImmunity) AddPart("Miễn nhiễm Độc & Lửa");
                else if (buffPoisonImmunity) AddPart("Miễn nhiễm Độc");
                else if (buffFireImmunity) AddPart("Miễn nhiễm Lửa");
                if (buffStaminaRegenPct > 0.01f) AddPart($"+{Mathf.RoundToInt(buffStaminaRegenPct)}% Hồi ST");
                if (buffGoldGainPct > 0.01f) AddPart($"+{Mathf.RoundToInt(buffGoldGainPct)}% Vàng rơi");
                if (buffDuration > 0.01f) AddPart($"trong {Mathf.RoundToInt(buffDuration)}s");
                if (cooldownSeconds > 0.01f) AddPart($"CD {cooldownSeconds:0.#}s");
            }

            return sb.ToString();
        }
    }
}
