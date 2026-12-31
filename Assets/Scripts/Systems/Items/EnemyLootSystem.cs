using System;
using ThungLungVanMoc.Chapter2;
using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Modular Chapter 1 &amp; Chapter 2 physical loot &amp; Gold drop spawner invoked on enemy defeat.
    /// Converts drops to bouncing, magnetized WorldLootPickup coins &amp; item icons.
    /// - Boss Hộ Vệ Cổ Điện (Map 1D): 1x Lõi Cổ Điện + 1x Mảnh Lõi Cổ Điện + 300g coin shower.
    /// - Boss Hộ Vệ Cổ Thụ (Map 2D): 2x Mảnh Vỏ Cổ Thụ + 1x Trái Tim Cổ Thụ + 450g coin shower.
    /// </summary>
    public static class EnemyLootSystem
    {
        public static void GrantLootForChapter2Boss(Vector3 origin)
        {
            if (!Application.isPlaying) return;
            PlayerProgressState stats = PlayerProgressState.Instance;
            if (!stats.TryClaimBossMap2DWorldLoot()) return;

            WorldLootPickup.SpawnItem(origin + new Vector3(-0.65f, 0.25f, 0f), "mat_ancient_tree_heart", 1, autoCollectOnExit: true);
            WorldLootPickup.SpawnItem(origin + new Vector3(0.65f, 0.25f, 0f), "mat_ancient_bark_shard", 2, autoCollectOnExit: true);
            WorldLootPickup.SpawnGoldShower(origin, 450, 8, applyGoldBonus: false, autoCollectOnExit: true);
        }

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

            // Chapter 2 ("Rừng Thì Thầm") monster drops: BrambleStalker & SporeWraith
            bool isChapter2Scene = !string.IsNullOrEmpty(sceneName) && sceneName.StartsWith("Map2", StringComparison.OrdinalIgnoreCase);
            bool isBrambleStalker = objName.IndexOf("Bramble", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isSporeWraith = objName.IndexOf("Spore", StringComparison.OrdinalIgnoreCase) >= 0
                                 || objName.IndexOf("Wraith", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isChapter2Scene || isBrambleStalker || isSporeWraith)
            {
                Chapter2QuestDriver.NotifyChapter2EnemyDefeated(objName);

                if (isSporeWraith)
                {
                    int gold = UnityEngine.Random.Range(18, 29); // 18-28g
                    WorldLootPickup.SpawnGoldShower(origin, gold, 3);
                    if (UnityEngine.Random.value < 0.78f)
                        WorldLootPickup.SpawnItem(origin, "mat_void_spore", UnityEngine.Random.value < 0.35f ? 2 : 1);
                    if (UnityEngine.Random.value < 0.26f)
                        WorldLootPickup.SpawnItem(origin + new Vector3(0.25f, 0.1f, 0f), "mat_living_amber", 1);
                }
                else if (isBrambleStalker)
                {
                    int gold = UnityEngine.Random.Range(16, 25); // 16-24g
                    WorldLootPickup.SpawnGoldShower(origin, gold, 3);
                    if (UnityEngine.Random.value < 0.78f)
                        WorldLootPickup.SpawnItem(origin, "mat_bramble_thorn", UnityEngine.Random.value < 0.35f ? 2 : 1);
                    if (UnityEngine.Random.value < 0.22f)
                        WorldLootPickup.SpawnItem(origin + new Vector3(-0.25f, 0.1f, 0f), "mat_living_amber", 1);
                }
                else
                {
                    int gold = UnityEngine.Random.Range(15, 23);
                    WorldLootPickup.SpawnGoldShower(origin, gold, 2);
                    WorldLootPickup.SpawnItem(origin, UnityEngine.Random.value < 0.5f ? "mat_bramble_thorn" : "mat_void_spore", 1);
                    if (UnityEngine.Random.value < 0.18f)
                        WorldLootPickup.SpawnItem(origin + new Vector3(0.22f, 0.1f, 0f), "mat_living_amber", 1);
                }
                return;
            }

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
