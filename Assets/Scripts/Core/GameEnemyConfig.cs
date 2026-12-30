using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Resources-backed references to Chapter 1 enemy prefabs so RandomEnemySpawner can spawn
    /// Forest Slimes &amp; Corrupted Wolves reliably in both Editor Play Mode and Standalone Builds.
    /// </summary>
    public sealed class GameEnemyConfig : ScriptableObject
    {
        public const string ResourcePath = "GameEnemyConfig";
        public const string AssetPath = "Assets/Resources/GameEnemyConfig.asset";

        public const string DefaultSlimePrefabPath = "Assets/Prefabs/Chapter1/Monster_ForestSlime.prefab";
        public const string DefaultWolfPrefabPath = "Assets/Prefabs/Chapter1/Monster_CorruptedWolf.prefab";
        public const string DefaultBossPrefabPath = "Assets/Prefabs/Chapter1/Boss_Guardian.prefab";
        public const string DefaultCrystalEyePrefabPath = "Assets/Prefabs/Enemies/Enemy_CrystalEye.prefab";

        public GameObject forestSlimePrefab;
        public GameObject corruptedWolfPrefab;
        public GameObject bossGuardianPrefab;
        public GameObject crystalEyePrefab;

        private static GameEnemyConfig _cached;
        private static bool _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _cached = null;
            _loaded = false;
        }

        private static GameEnemyConfig LoadConfig()
        {
            if (!_loaded)
            {
                _loaded = true;
                _cached = Resources.Load<GameEnemyConfig>(ResourcePath);
            }
            return _cached;
        }

        public static GameObject LoadPrefab(EnemyArchetype archetype)
        {
            GameEnemyConfig cfg = LoadConfig();
            GameObject prefab = null;
            string editorFallbackPath = DefaultSlimePrefabPath;

            switch (archetype)
            {
                case EnemyArchetype.CorruptedWolf:
                    prefab = cfg != null ? cfg.corruptedWolfPrefab : null;
                    editorFallbackPath = DefaultWolfPrefabPath;
                    break;
                case EnemyArchetype.BossGuardian:
                    prefab = cfg != null ? cfg.bossGuardianPrefab : null;
                    editorFallbackPath = DefaultBossPrefabPath;
                    break;
                case EnemyArchetype.CrystalEye:
                    prefab = cfg != null ? cfg.crystalEyePrefab : null;
                    editorFallbackPath = DefaultCrystalEyePrefabPath;
                    break;
                default:
                    prefab = cfg != null ? cfg.forestSlimePrefab : null;
                    editorFallbackPath = DefaultSlimePrefabPath;
                    break;
            }

            if (prefab != null) return prefab;

#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(editorFallbackPath);
#else
            return null;
#endif
        }
    }
}
