using System.Collections.Generic;
using ThungLungVanMoc.Player;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Dynamic random enemy spawner for combat maps (Map 1B Sword Glade &amp; Map 1C Temple Gate).
    /// - Picks random valid walkable positions inside configured map zones (avoiding walls, cliffs, ponds,
    ///   trees, checkpoints, portals, altars, and Aren's immediate safety bubble)
    /// - Materializes every monster cleanly with summoning rift VFX (no instant pop-in)
    /// - Periodically replenishes defeated enemies up to maxAliveEnemies and refreshes cleanly on Campfire Rest!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RandomEnemySpawner : MonoBehaviour
    {
        [Header("Spawn Regions (World-Space Walkable Rects)")]
        [SerializeField] private Rect[] spawnZones =
        {
            new Rect(-10.2f, 0.2f, 8.0f, 4.2f),
            new Rect(-8.8f, -8.8f, 18.2f, 8.2f),
            new Rect(1.5f, -5.0f, 8.8f, 5.0f)
        };

        [Header("Population & Pacing")]
        [SerializeField] private int initialSpawnCount = 5;
        [SerializeField] private int maxAliveEnemies = 6;
        [SerializeField] private float initialStaggerDelay = 0.35f;
        [SerializeField] private float respawnIntervalSeconds = 9.5f;

        [Header("Enemy Mix Weights")]
        [SerializeField, Range(0f, 1f)] private float slimeWeight = 0.58f;
        [SerializeField, Range(0f, 1f)] private float wolfWeight = 0.42f;

        [Header("Optional Prefab Overrides (Falls back to GameEnemyConfig in Resources)")]
        [SerializeField] private GameObject forestSlimePrefabOverride;
        [SerializeField] private GameObject corruptedWolfPrefabOverride;

        [Header("Archetype Stats for This Map")]
        [SerializeField] private int slimeHp = 55;
        [SerializeField] private float slimeSpeed = 1.60f;
        [SerializeField] private float slimeAggro = 5.4f;
        [SerializeField] private int slimeDamage = 8;

        [SerializeField] private int wolfHp = 80;
        [SerializeField] private float wolfSpeed = 2.75f;
        [SerializeField] private float wolfAggro = 6.5f;
        [SerializeField] private int wolfDamage = 14;

        [Header("Safety & Obstacle Validation")]
        [SerializeField] private float minDistanceFromPlayer = 4.4f;
        [SerializeField] private float minDistanceFromCheckpoint = 4.0f;
        [SerializeField] private float minDistanceFromInteractables = 2.8f;
        [SerializeField] private float minDistanceBetweenEnemies = 2.3f;
        [SerializeField] private float obstacleClearanceRadius = 0.65f;
        [SerializeField] private int maxPlacementAttempts = 40;

        private readonly List<RpgEnemyController> _activeEnemies = new List<RpgEnemyController>();
        private readonly List<Vector2> _avoidPoints = new List<Vector2>();
        private readonly Collider2D[] _overlapBuffer = new Collider2D[16];

        private Transform _spawnContainer;
        private int _pendingInitialSpawns;
        private float _staggerTimer;
        private float _respawnTimer;
        private int _spawnSequenceCounter;

        public int ActiveAliveCount
        {
            get
            {
                PruneDeadOrNull();
                return _activeEnemies.Count;
            }
        }

        public IReadOnlyList<RpgEnemyController> ActiveEnemies => _activeEnemies;

        public void ConfigureForMap1B()
        {
            spawnZones = new[]
            {
                new Rect(-10.2f,  0.4f,  7.8f, 4.0f),  // NW sunlit glade
                new Rect( -8.6f, -8.8f, 17.8f, 8.0f),  // Central & South meadow clearing
                new Rect(  1.6f, -5.0f,  8.6f, 4.8f)   // East approach toward Sword Shrine
            };
            initialSpawnCount = 5;
            maxAliveEnemies = 6;
            initialStaggerDelay = 0.35f;
            respawnIntervalSeconds = 9.5f;
            slimeWeight = 0.58f;
            wolfWeight = 0.42f;
            slimeHp = 55; slimeSpeed = 1.60f; slimeAggro = 5.4f; slimeDamage = 8;
            wolfHp = 80;  wolfSpeed = 2.75f;  wolfAggro = 6.5f;  wolfDamage = 14;
            minDistanceFromPlayer = 4.4f;
            minDistanceFromCheckpoint = 4.0f;
            minDistanceFromInteractables = 2.8f;
            minDistanceBetweenEnemies = 2.3f;
            obstacleClearanceRadius = 0.65f;
        }

        public void ConfigureForMap1C()
        {
            spawnZones = new[]
            {
                new Rect(-11.2f, -6.0f,  3.8f, 9.8f),  // West corrupted forest path (clear of West pond)
                new Rect(  8.4f, -6.0f,  3.2f, 9.6f),  // East corrupted forest path (clear of East pond)
                new Rect( -9.0f, -8.4f, 18.8f, 2.4f),  // South ruined approach corridor
                new Rect( -4.2f, -3.6f,  2.8f, 5.8f)   // West inner courtyard flank (clear of checkpoint & dais)
            };
            initialSpawnCount = 5;
            maxAliveEnemies = 6;
            initialStaggerDelay = 0.38f;
            respawnIntervalSeconds = 10.5f;
            slimeWeight = 0.32f;
            wolfWeight = 0.68f;
            slimeHp = 70;  slimeSpeed = 1.75f; slimeAggro = 5.8f; slimeDamage = 11;
            wolfHp = 105;  wolfSpeed = 2.95f;  wolfAggro = 6.9f;  wolfDamage = 17;
            minDistanceFromPlayer = 4.5f;
            minDistanceFromCheckpoint = 4.2f;
            minDistanceFromInteractables = 3.0f;
            minDistanceBetweenEnemies = 2.4f;
            obstacleClearanceRadius = 0.68f;
        }

        private void Awake()
        {
            GameObject containerGo = new GameObject("Spawned_Monsters_Runtime");
            containerGo.transform.SetParent(transform, false);
            _spawnContainer = containerGo.transform;
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            CacheSceneAvoidancePoints();
            BeginFreshWave(immediateFirst: true);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            PruneDeadOrNull();

            if (_pendingInitialSpawns > 0)
            {
                _staggerTimer -= Time.deltaTime;
                if (_staggerTimer <= 0f)
                {
                    _pendingInitialSpawns--;
                    _staggerTimer = initialStaggerDelay;
                    if (_activeEnemies.Count < maxAliveEnemies)
                    {
                        TrySpawnRandomEnemy();
                    }
                }
                return;
            }

            if (_activeEnemies.Count < maxAliveEnemies)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    _respawnTimer = respawnIntervalSeconds;
                    TrySpawnRandomEnemy();
                }
            }
            else
            {
                _respawnTimer = respawnIntervalSeconds;
            }
        }

        /// <summary>
        /// Called by CheckpointManager when Aren rests at a Campfire Checkpoint:
        /// clears existing spawned pack and freshly re-rolls random enemy positions with summon VFX.
        /// </summary>
        public void RefreshSpawnsAfterCheckpointRest()
        {
            for (int i = 0; i < _activeEnemies.Count; i++)
            {
                if (_activeEnemies[i] != null)
                {
                    Destroy(_activeEnemies[i].gameObject);
                }
            }
            _activeEnemies.Clear();
            CacheSceneAvoidancePoints();
            BeginFreshWave(immediateFirst: false);
        }

        /// <summary>
        /// Forces immediate wave materialization (useful for tests or scripted triggers).
        /// </summary>
        public int SpawnWaveImmediately(int count)
        {
            CacheSceneAvoidancePoints();
            int spawned = 0;
            int target = Mathf.Min(count, Mathf.Max(0, maxAliveEnemies - _activeEnemies.Count));
            for (int i = 0; i < target; i++)
            {
                if (TrySpawnRandomEnemy() != null) spawned++;
            }
            return spawned;
        }

        private void BeginFreshWave(bool immediateFirst)
        {
            _pendingInitialSpawns = Mathf.Clamp(initialSpawnCount, 0, maxAliveEnemies);
            _staggerTimer = immediateFirst ? 0.12f : 0.45f;
            _respawnTimer = respawnIntervalSeconds;
        }

        private void CacheSceneAvoidancePoints()
        {
            _avoidPoints.Clear();

            ScenePortalTrigger[] portals = FindObjectsByType<ScenePortalTrigger>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < portals.Length; i++)
            {
                if (portals[i] != null) _avoidPoints.Add(portals[i].transform.position);
            }

            SwordAltarInteractable[] altars = FindObjectsByType<SwordAltarInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < altars.Length; i++)
            {
                if (altars[i] != null) _avoidPoints.Add(altars[i].transform.position);
            }

            TeleportPedestalInteractable[] pedestals = FindObjectsByType<TeleportPedestalInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < pedestals.Length; i++)
            {
                if (pedestals[i] != null) _avoidPoints.Add(pedestals[i].transform.position);
            }
        }

        private RpgEnemyController TrySpawnRandomEnemy()
        {
            if (spawnZones == null || spawnZones.Length == 0) return null;

            EnemyArchetype chosen = PickArchetype();
            GameObject prefab = ResolvePrefab(chosen);
            if (prefab == null)
            {
                Debug.LogWarning($"[RandomEnemySpawner] Missing prefab for {chosen}. Run Enemy Prefab setup or assign GameEnemyConfig.");
                return null;
            }

            if (!TryFindValidSpawnPoint(out Vector2 pos))
            {
                return null;
            }

            GameObject inst = Instantiate(prefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity, _spawnContainer);
            _spawnSequenceCounter++;
            inst.name = chosen == EnemyArchetype.CorruptedWolf
                ? $"Spawned_CorruptedWolf_{_spawnSequenceCounter:00}"
                : $"Spawned_ForestSlime_{_spawnSequenceCounter:00}";

            RpgEnemyController ctrl = inst.GetComponent<RpgEnemyController>();
            if (ctrl == null) ctrl = inst.AddComponent<RpgEnemyController>();

            if (chosen == EnemyArchetype.CorruptedWolf)
            {
                ctrl.ConfigurePreset(wolfHp, wolfSpeed, wolfAggro, 1.72f, wolfDamage, false);
            }
            else
            {
                ctrl.ConfigurePreset(slimeHp, slimeSpeed, slimeAggro, 1.02f, slimeDamage, false);
            }

            ctrl.ConfigureArchetype(chosen, playSpawnRift: true, destroyWhenDead: true);
            ctrl.EnsureMapShadowAttached();
            ctrl.OnEnemyDefeated += HandleEnemyDefeated;

            _activeEnemies.Add(ctrl);
            return ctrl;
        }

        private void HandleEnemyDefeated(RpgEnemyController enemy)
        {
            if (enemy != null) enemy.OnEnemyDefeated -= HandleEnemyDefeated;
            _activeEnemies.Remove(enemy);
            // Reset respawn timer slightly faster when combat drops below 2 active enemies
            if (_activeEnemies.Count <= 1)
            {
                _respawnTimer = Mathf.Min(_respawnTimer, respawnIntervalSeconds * 0.65f);
            }
        }

        private EnemyArchetype PickArchetype()
        {
            float sw = Mathf.Max(0f, slimeWeight);
            float ww = Mathf.Max(0f, wolfWeight);
            float total = sw + ww;
            if (total <= 0.0001f) return EnemyArchetype.ForestSlime;

            // Gently encourage variety in early wave so player encounters both Slimes and Wolves
            if (_activeEnemies.Count == 1 && sw > 0.1f && ww > 0.1f)
            {
                EnemyArchetype firstType = _activeEnemies[0] != null ? _activeEnemies[0].ResolvedArchetype : EnemyArchetype.ForestSlime;
                return firstType == EnemyArchetype.ForestSlime ? EnemyArchetype.CorruptedWolf : EnemyArchetype.ForestSlime;
            }

            return UnityEngine.Random.value * total < sw
                ? EnemyArchetype.ForestSlime
                : EnemyArchetype.CorruptedWolf;
        }

        private GameObject ResolvePrefab(EnemyArchetype archetype)
        {
            if (archetype == EnemyArchetype.CorruptedWolf && corruptedWolfPrefabOverride != null)
                return corruptedWolfPrefabOverride;
            if (archetype == EnemyArchetype.ForestSlime && forestSlimePrefabOverride != null)
                return forestSlimePrefabOverride;
            return GameEnemyConfig.LoadPrefab(archetype);
        }

        private bool TryFindValidSpawnPoint(out Vector2 result)
        {
            float totalArea = 0f;
            for (int i = 0; i < spawnZones.Length; i++)
            {
                totalArea += Mathf.Max(0.1f, spawnZones[i].width * spawnZones[i].height);
            }

            ArenPlayerController player = ArenPlayerController.Instance;
            bool hasPlayer = player != null;
            Vector2 playerPos = hasPlayer ? (Vector2)player.transform.position : Vector2.zero;

            IReadOnlyList<CheckpointInteractable> checkpoints = CheckpointManager.SceneCheckpoints;

            for (int attempt = 0; attempt < maxPlacementAttempts; attempt++)
            {
                Rect zone = PickAreaWeightedZone(totalArea);
                Vector2 candidate = new Vector2(
                    UnityEngine.Random.Range(zone.xMin, zone.xMax),
                    UnityEngine.Random.Range(zone.yMin, zone.yMax));

                if (hasPlayer && Vector2.Distance(candidate, playerPos) < minDistanceFromPlayer)
                    continue;

                bool blocked = false;

                // Keep safe radius around all campfires/checkpoints
                if (checkpoints != null)
                {
                    for (int c = 0; c < checkpoints.Count; c++)
                    {
                        CheckpointInteractable cp = checkpoints[c];
                        if (cp != null && Vector2.Distance(candidate, cp.transform.position) < minDistanceFromCheckpoint)
                        {
                            blocked = true;
                            break;
                        }
                    }
                }
                if (blocked) continue;

                // Keep clear of portals, sword altar, and teleport dais
                for (int a = 0; a < _avoidPoints.Count; a++)
                {
                    if (Vector2.Distance(candidate, _avoidPoints[a]) < minDistanceFromInteractables)
                    {
                        blocked = true;
                        break;
                    }
                }
                if (blocked) continue;

                // Spread out enemies naturally across the map
                for (int e = 0; e < _activeEnemies.Count; e++)
                {
                    if (_activeEnemies[e] != null && !_activeEnemies[e].IsDead &&
                        Vector2.Distance(candidate, _activeEnemies[e].transform.position) < minDistanceBetweenEnemies)
                    {
                        blocked = true;
                        break;
                    }
                }
                if (blocked) continue;

                // Strict Physics2D solid collider check (rejects ponds, trees, walls, cliffs, rocks, pedestals!)
                if (OverlapsSolidCollider(candidate, obstacleClearanceRadius))
                    continue;

                result = candidate;
                return true;
            }

            result = Vector2.zero;
            return false;
        }

        private Rect PickAreaWeightedZone(float totalArea)
        {
            float roll = UnityEngine.Random.value * totalArea;
            float acc = 0f;
            for (int i = 0; i < spawnZones.Length; i++)
            {
                acc += Mathf.Max(0.1f, spawnZones[i].width * spawnZones[i].height);
                if (roll <= acc) return spawnZones[i];
            }
            return spawnZones[spawnZones.Length - 1];
        }

        private bool OverlapsSolidCollider(Vector2 point, float radius)
        {
            ContactFilter2D filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            int hitCount = Physics2D.OverlapCircle(point + new Vector2(0f, 0.22f), radius, filter, _overlapBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = _overlapBuffer[i];
                if (col != null && !col.isTrigger)
                {
                    return true;
                }
            }
            return false;
        }

        private void PruneDeadOrNull()
        {
            for (int i = _activeEnemies.Count - 1; i >= 0; i--)
            {
                if (_activeEnemies[i] == null || _activeEnemies[i].IsDead)
                {
                    _activeEnemies.RemoveAt(i);
                }
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (spawnZones == null) return;
            Gizmos.color = new Color(0.85f, 0.30f, 0.95f, 0.35f);
            for (int i = 0; i < spawnZones.Length; i++)
            {
                Rect r = spawnZones[i];
                Vector3 center = new Vector3(r.center.x, r.center.y, 0f);
                Vector3 size = new Vector3(r.width, r.height, 0.05f);
                Gizmos.DrawWireCube(center, size);
            }
        }
#endif
    }
}
