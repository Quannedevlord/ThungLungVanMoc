using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Central runtime registry for ItemDefinitionSO &amp; CraftingRecipeSO loaded from Resources/ItemDatabase.
    /// </summary>
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "ThungLungVanMoc/Items/Item Database")]
    public sealed class ItemDatabaseSO : ScriptableObject
    {
        public const string ResourcesPath = "ItemDatabase";

        public Sprite goldCoinIcon;
        public List<ItemDefinitionSO> items = new List<ItemDefinitionSO>();
        public List<CraftingRecipeSO> recipes = new List<CraftingRecipeSO>();

        private static ItemDatabaseSO _cached;
        private Dictionary<string, ItemDefinitionSO> _itemLookup;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            _cached = null;
        }

        public static ItemDatabaseSO Instance
        {
            get
            {
                if (_cached == null)
                {
                    _cached = Resources.Load<ItemDatabaseSO>(ResourcesPath);
                    if (_cached != null) _cached.RebuildLookup();
                }
                return _cached;
            }
        }

        public static ItemDefinitionSO GetItemStatic(string itemId)
        {
            ItemDatabaseSO db = Instance;
            return db != null ? db.GetItem(itemId) : null;
        }

        public void RebuildLookup()
        {
            if (_itemLookup == null)
                _itemLookup = new Dictionary<string, ItemDefinitionSO>(StringComparer.Ordinal);
            else
                _itemLookup.Clear();

            if (items == null) return;
            for (int i = 0; i < items.Count; i++)
            {
                ItemDefinitionSO def = items[i];
                if (def != null && !string.IsNullOrEmpty(def.itemId))
                    _itemLookup[def.itemId] = def;
            }
        }

        public ItemDefinitionSO GetItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (_itemLookup == null || _itemLookup.Count != (items != null ? items.Count : 0))
                RebuildLookup();
            return _itemLookup.TryGetValue(itemId, out ItemDefinitionSO def) ? def : null;
        }

        public CraftingRecipeSO GetRecipe(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId) || recipes == null) return null;
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i] != null && recipes[i].recipeId == recipeId)
                    return recipes[i];
            }
            return null;
        }
    }
}
