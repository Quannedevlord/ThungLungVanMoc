using System.Collections.Generic;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Data-only crafting / upgrade recipe definition ready for Phase 2 Forge &amp; Market UI.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCraftingRecipe", menuName = "ThungLungVanMoc/Items/Crafting Recipe")]
    public sealed class CraftingRecipeSO : ScriptableObject
    {
        public string recipeId;
        public string displayName;
        public bool isSwordUpgrade;
        [Range(0, 10)] public int targetSwordLevel;
        public string resultItemId;
        [Min(0)] public int goldCost;
        public int bonusAtkGrant;
        public List<RecipeIngredient> ingredients = new List<RecipeIngredient>();
        [TextArea(1, 3)] public string notes;
    }
}
