using System;
using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Modular Chapter 1 physical loot &amp; Gold drop spawner invoked on enemy defeat.
    /// Converts drops to bouncing, magnetized WorldLootPickup coins &amp; item icons.
    /// Boss Hộ Vệ Cổ Điện spawns 1x Lõi Cổ Điện (Relic halo, auto-collect on exit) + 6-coin Gold shower (300g).
    /// </summary>
    public static class EnemyLootSystem
    {
        public static void GrantLootForEnemyDefeat(RpgEnemyController enemy)
        {
            if (enemy == null || !Application.isPlaying) return;

            Vector3 origin = enemy.transform.position;
            PlayerProgressState stats = PlayerProgressState.Instance;

            // Boss 1-time guaranteed Relics (Lõi Cổ Điện + Mảnh Lõi Cổ Điện) + 300g coin shower (auto-collect on exit!)
            if (enemy.IsBoss || enemy.ResolvedArchetype == EnemyArchetype.BossGuardian)
            {
                if (stats.TryClaimBossMap1DWorldLoot())
                {
                    WorldLootPickup.SpawnItem(origin + new Vector3(-0.55f, 0.20f, 0f), "mat_guardian_core", 1, autoCollectOnExit: true);
                    WorldLootPickup.SpawnItem(origin + new Vector3(0.55f, 0.20f, 0f), "mat_guardian_shard", 1, autoCollectOnExit: true);
                    WorldLootPickup.SpawnGoldShower(origin, 300, 6, applyGoldBonus: false, autoCollectOnExit: true);
                }
                return;
            }

            string objName = enemy.gameObject.name;
            string sceneName = SceneManager.GetActiveScene().name;
            EnemyArchetype arch = enemy.ResolvedArchetype;

            if (arch == EnemyArchetype.CrystalEye)
            {
                int gold = UnityEngine.Random.Range(12, 19); // 12-18
                WorldLootPickup.SpawnGoldShower(origin, gold, 2);
                if (UnityEngine.Random.value < 0.70f)
                    WorldLootPickup.SpawnItem(origin, "mat_crystal_shard", 1);
                if (UnityEngine.Random.value < 0.20f)
                    WorldLootPickup.SpawnItem(origin, "mat_crystal_core", 1);
            }
            else if (arch == EnemyArchetype.CorruptedWolf)
            {
                bool isAlpha = objName.IndexOf("Alpha", StringComparison.OrdinalIgnoreCase) >= 0
                               || enemy.MaxHp >= 200;
                if (isAlpha)
                {
                    int gold = UnityEngine.Random.Range(40, 56); // 40-55
                    WorldLootPickup.SpawnGoldShower(origin, gold, 3);
                    int fangs = UnityEngine.Random.Range(1, 3); // 1-2
                    WorldLootPickup.SpawnItem(origin, "mat_wolf_fang", fangs);
                    WorldLootPickup.SpawnItem(origin, "mat_alpha_pelt", 1);
                }
                else
                {
                    int gold = UnityEngine.Random.Range(9, 15); // 9-14
                    WorldLootPickup.SpawnGoldShower(origin, gold, 1);
                    if (UnityEngine.Random.value < 0.65f)
                        WorldLootPickup.SpawnItem(origin, "mat_wolf_fang", 1);
                }
            }
            else
            {
                bool isMistSlime = string.Equals(sceneName, "Map1C_TempleGate", StringComparison.OrdinalIgnoreCase)
                                   || objName.IndexOf("Mist", StringComparison.OrdinalIgnoreCase) >= 0
                                   || objName.IndexOf("Suong", StringComparison.OrdinalIgnoreCase) >= 0
                                   || objName.IndexOf("Corrupted", StringComparison.OrdinalIgnoreCase) >= 0
                                   || enemy.MaxHp >= 80;
                if (isMistSlime)
                {
                    int gold = UnityEngine.Random.Range(6, 11); // 6-10
                    WorldLootPickup.SpawnGoldShower(origin, gold, 2);
                    if (UnityEngine.Random.value < 0.65f)
                        WorldLootPickup.SpawnItem(origin, "mat_slime_gel", 1);
                    if (UnityEngine.Random.value < 0.35f)
                        WorldLootPickup.SpawnItem(origin, "mat_mist_gel", 1);
                }
                else
                {
                    int gold = UnityEngine.Random.Range(4, 8); // 4-7
                    WorldLootPickup.SpawnGoldShower(origin, gold, 1);
                    if (UnityEngine.Random.value < 0.70f)
                        WorldLootPickup.SpawnItem(origin, "mat_slime_gel", 1);
                }
            }
        }
    }
}
