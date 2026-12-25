using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Resources-backed reference to Player_Aren.prefab so Continue / direct gameplay scene loads
    /// (Map1B, Map1C, Map1D) can instantiate Aren cleanly in both Editor Play Mode and Standalone Builds
    /// without duplicating the prefab.
    /// </summary>
    public sealed class GamePlayerConfig : ScriptableObject
    {
        public const string ResourcePath = "GamePlayerConfig";
        public const string AssetPath = "Assets/Resources/GamePlayerConfig.asset";
        public const string DefaultPlayerPrefabPath = "Assets/Prefabs/Player/Player_Aren.prefab";

        public GameObject playerPrefab;

        private static GamePlayerConfig _cached;
        private static bool _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _cached = null;
            _loaded = false;
        }

        public static GameObject LoadPlayerPrefab()
        {
            if (!_loaded)
            {
                _loaded = true;
                _cached = Resources.Load<GamePlayerConfig>(ResourcePath);
            }

            if (_cached != null && _cached.playerPrefab != null)
            {
                return _cached.playerPrefab;
            }

#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(DefaultPlayerPrefabPath);
#else
            return null;
#endif
        }
    }
}
