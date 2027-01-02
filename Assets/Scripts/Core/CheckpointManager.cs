using System;
using System.Collections;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems.MiniBoss;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    [Serializable]
    public sealed class CheckpointDefinition
    {
        public string checkpointId;
        public string displayName;
        public string sceneName;
        public string spawnMarkerName;
        public Vector3 worldPosition;
        public Vector3 spawnWorldPosition;
        public bool unlockedByDefault;
        public bool isPreBossCheckpoint;
    }

    /// <summary>
    /// Authoritative Checkpoint manager:
    /// - Runs before ArenPlayerController ([DefaultExecutionOrder(-60)])
    /// - Owns PendingCheckpointId handoff via post-load coroutine so teleport/respawn ALWAYS places Aren
    ///   right next to the campfire stone ring (zero sceneLoaded race), resets velocity, and snaps CameraFollow2D.
    /// - Enforces strict live proximity gate for teleportation and respawns regular enemies on rest.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    [DisallowMultipleComponent]
    public sealed class CheckpointManager : MonoBehaviour
    {
        public const string VillageCheckpointId = "cp_map1a_village";
        public const string GladeCheckpointId = "cp_map1b_glade";
        public const string PreBossCheckpointId = "cp_map1c_preboss";
        public const string OutskirtsCh2CheckpointId = "cp_map2a_outskirts";
        public const string DeepWoodsCh2CheckpointId = "cp_map2b_deepwoods";
        public const string PreBossCh2CheckpointId = "cp_map2c_preboss";
        public const string SakuraSanctuaryCheckpointId = "cp_sakura_sanctuary";

        public static readonly CheckpointDefinition[] Definitions =
        {
            new CheckpointDefinition
            {
                checkpointId = VillageCheckpointId,
                displayName = "Làng Mộc Khê",
                sceneName = "Map1A_MocKhe",
                spawnMarkerName = "Spawn_Checkpoint_Map1A",
                worldPosition = new Vector3(-2.4f, -3.2f, 0f),
                spawnWorldPosition = new Vector3(-2.4f, -4.02f, 0f),
                unlockedByDefault = true,
                isPreBossCheckpoint = false
            },
            new CheckpointDefinition
            {
                checkpointId = GladeCheckpointId,
                displayName = "Kiếm Tràng",
                sceneName = "Map1B_SwordGlade",
                spawnMarkerName = "Spawn_Checkpoint_Map1B",
                worldPosition = new Vector3(-10.8f, -1.95f, 0f),
                spawnWorldPosition = new Vector3(-10.8f, -2.77f, 0f),
                unlockedByDefault = false,
                isPreBossCheckpoint = false
            },
            new CheckpointDefinition
            {
                checkpointId = PreBossCheckpointId,
                displayName = "Cổng Đền",
                sceneName = "Map1C_TempleGate",
                spawnMarkerName = "Spawn_Checkpoint_Map1C",
                worldPosition = new Vector3(3.35f, -10.85f, 0f),
                spawnWorldPosition = new Vector3(3.35f, -11.67f, 0f),
                unlockedByDefault = false,
                isPreBossCheckpoint = true
            },
            new CheckpointDefinition
            {
                checkpointId = OutskirtsCh2CheckpointId,
                displayName = "Rìa Rừng Thì Thầm",
                sceneName = "Map2A_WhisperingOutskirts",
                spawnMarkerName = "Spawn_Checkpoint_Map2A",
                worldPosition = new Vector3(-6.8f, -18.2f, 0f),
                spawnWorldPosition = new Vector3(-6.8f, -19.02f, 0f),
                unlockedByDefault = false,
                isPreBossCheckpoint = false
            },
            new CheckpointDefinition
            {
                checkpointId = DeepWoodsCh2CheckpointId,
                displayName = "Rừng Sâu Thì Thầm",
                sceneName = "Map2B_DeepWhisperingWoods",
                spawnMarkerName = "Spawn_Checkpoint_Map2B",
                worldPosition = new Vector3(-6.2f, -20.0f, 0f),
                spawnWorldPosition = new Vector3(-6.2f, -20.82f, 0f),
                unlockedByDefault = false,
                isPreBossCheckpoint = false
            },
            new CheckpointDefinition
            {
                checkpointId = PreBossCh2CheckpointId,
                displayName = "Cửa Lõi Cổ Thụ",
                sceneName = "Map2C_RootSanctuaryApproach",
                spawnMarkerName = "Spawn_Checkpoint_Map2C",
                worldPosition = new Vector3(31.2f, 6.2f, 0f),
                spawnWorldPosition = new Vector3(31.2f, 5.38f, 0f),
                unlockedByDefault = false,
                isPreBossCheckpoint = true
            },
            new CheckpointDefinition
            {
                checkpointId = SakuraSanctuaryCheckpointId,
                displayName = "Thảo Nguyên Anh Đào",
                sceneName = "Map_SakuraSanctuary",
                spawnMarkerName = "Spawn_Checkpoint_Sakura",
                worldPosition = new Vector3(1.5f, -3.5f, 0f),
                spawnWorldPosition = new Vector3(1.5f, -4.32f, 0f),
                unlockedByDefault = false,
                isPreBossCheckpoint = false
            }
        };

        private static CheckpointManager _instance;
        private static readonly List<RpgEnemyController> _sceneEnemies = new List<RpgEnemyController>();
        private static readonly List<CheckpointInteractable> _sceneCheckpoints = new List<CheckpointInteractable>();

        private Coroutine _pendingSpawnRoutine;

        public static CheckpointManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("[CheckpointManager]");
                    _instance = go.AddComponent<CheckpointManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;
        public static IReadOnlyList<CheckpointInteractable> SceneCheckpoints => _sceneCheckpoints;

        /// <summary>
        /// True whenever any live, active enemy in the current scene is currently in combat/aggro/windup/strike.
        /// Used by out-of-combat Food items such as Bánh Mì Nóng.
        /// </summary>
        public static bool IsPlayerInCombat()
        {
            for (int i = 0; i < _sceneEnemies.Count; i++)
            {
                RpgEnemyController e = _sceneEnemies[i];
                if (e != null && !e.IsDead && e.gameObject.activeInHierarchy && e.IsInCombat)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Non-null only when Aren is LIVE inside the radius of an unlocked checkpoint.
        /// </summary>
        public CheckpointInteractable ActiveStandingCheckpoint { get; private set; }
        public bool IsPlayerNearActiveCheckpoint => ActiveStandingCheckpoint != null;
        public bool IsStandingAtUnlockedCheckpoint => ActiveStandingCheckpoint != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
            _sceneEnemies.Clear();
            _sceneCheckpoints.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_instance != null) return;
            CheckpointManager existing = FindFirstObjectByType<CheckpointManager>();
            if (existing != null)
            {
                _instance = existing;
                DontDestroyOnLoad(existing.gameObject);
            }
            else
            {
                _ = Instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            if (transform.parent != null) transform.SetParent(null, worldPositionStays: true);
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            string activeScene = SceneManager.GetActiveScene().name;
            EnsureSceneCheckpointPresent(activeScene);
            EnsureGameplayPlayerPresent(activeScene, null);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_pendingSpawnRoutine != null) { StopCoroutine(_pendingSpawnRoutine); _pendingSpawnRoutine = null; }
        }

        private void Update()
        {
            RefreshStandingCheckpoint();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ActiveStandingCheckpoint = null;
            _sceneEnemies.RemoveAll(e => e == null);
            _sceneCheckpoints.RemoveAll(c => c == null);
            EnsureSceneCheckpointPresent(scene.name);

            CheckpointDefinition target = null;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState stats = PlayerProgressState.Instance;
                if (!string.IsNullOrEmpty(stats.PendingCheckpointId))
                {
                    CheckpointDefinition byId = GetDefinition(stats.PendingCheckpointId);
                    if (byId != null && string.Equals(byId.sceneName, scene.name, StringComparison.OrdinalIgnoreCase))
                        target = byId;
                }
                else if (!string.IsNullOrEmpty(stats.PendingSpawnMarker))
                {
                    CheckpointDefinition byMarker = FindDefinitionBySpawnMarker(stats.PendingSpawnMarker);
                    if (byMarker != null && string.Equals(byMarker.sceneName, scene.name, StringComparison.OrdinalIgnoreCase))
                    {
                        target = byMarker;
                        stats.PendingCheckpointId = byMarker.checkpointId;
                    }
                }
            }

            // Guarantee Aren exists even when loading Map1B/Map1C/Map1D directly (e.g. MainMenu -> Continue)
            EnsureGameplayPlayerPresent(scene.name, target);

            if (target != null)
            {
                if (_pendingSpawnRoutine != null) StopCoroutine(_pendingSpawnRoutine);
                // Place immediately AND re-confirm after Start() completes so no script can overwrite player position.
                PlacePlayerAtCheckpoint(target);
                _pendingSpawnRoutine = StartCoroutine(ApplyPendingCheckpointSpawnRoutine(target));
            }
        }

        private static void EnsureGameplayPlayerPresent(string sceneName, CheckpointDefinition pendingCheckpoint)
        {
            if (!Application.isPlaying || !GameSaveSystem.IsGameplayScene(sceneName)) return;

            ArenPlayerController existing = ArenPlayerController.Instance;
            if (existing == null)
                existing = FindFirstObjectByType<ArenPlayerController>();
            if (existing != null) return;

            GameObject prefab = GamePlayerConfig.LoadPlayerPrefab();
            if (prefab == null)
            {
                Debug.LogWarning($"[CheckpointManager] Khong tim thay Player_Aren prefab de spawn trong scene {sceneName}.");
                return;
            }

            Vector3 spawnPos = ResolveInitialSpawnPosition(sceneName, pendingCheckpoint);
            GameObject spawned = Instantiate(prefab, spawnPos, Quaternion.identity);
            spawned.name = "Player_Aren";
            Physics2D.SyncTransforms();

            CameraFollow2D camFollow = Camera.main != null
                ? Camera.main.GetComponent<CameraFollow2D>()
                : FindFirstObjectByType<CameraFollow2D>();
            if (camFollow != null)
            {
                camFollow.SnapToTargetImmediate();
            }
        }

        private static Vector3 ResolveInitialSpawnPosition(string sceneName, CheckpointDefinition pendingCheckpoint)
        {
            if (pendingCheckpoint != null)
            {
                CheckpointInteractable cp = FindExistingCheckpoint(pendingCheckpoint.checkpointId);
                return cp != null ? cp.SpawnWorldPosition : pendingCheckpoint.spawnWorldPosition;
            }

            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState stats = PlayerProgressState.Instance;
                if (stats.HasPendingSpawnPosition)
                    return new Vector3(stats.PendingSpawnPosition.x, stats.PendingSpawnPosition.y, 0f);

                if (!string.IsNullOrEmpty(stats.PendingSpawnMarker))
                {
                    GameObject marker = GameObject.Find(stats.PendingSpawnMarker);
                    if (marker != null) return marker.transform.position;
                }
            }

            for (int i = 0; i < Definitions.Length; i++)
            {
                if (string.Equals(Definitions[i].sceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    CheckpointInteractable cp = FindExistingCheckpoint(Definitions[i].checkpointId);
                    return cp != null ? cp.SpawnWorldPosition : Definitions[i].spawnWorldPosition;
                }
            }

            string[] fallbackMarkers = { "Spawn_Default", "Spawn_FromMap1D", "Spawn_FromMap2A", "Spawn_FromMap2B", "Spawn_FromMap1A", "Spawn_FromMap1C", "Spawn_FromMap1B", "Spawn_FromSouth" };
            for (int i = 0; i < fallbackMarkers.Length; i++)
            {
                GameObject m = GameObject.Find(fallbackMarkers[i]);
                if (m != null) return m.transform.position;
            }

            return Vector3.zero;
        }

        private IEnumerator ApplyPendingCheckpointSpawnRoutine(CheckpointDefinition def)
        {
            yield return null;
            if (def != null && string.Equals(SceneManager.GetActiveScene().name, def.sceneName, StringComparison.OrdinalIgnoreCase))
            {
                PlacePlayerAtCheckpoint(def);
                RefreshStandingCheckpoint();
                if (EscMenuHud.IsMenuOpen) EscMenuHud.CloseMenu(playCloseSfx: false);
                Time.timeScale = 1f;
            }
            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.PendingCheckpointId == def.checkpointId)
            {
                PlayerProgressState.Instance.PendingCheckpointId = null;
                if (PlayerProgressState.Instance.PendingSpawnMarker == def.spawnMarkerName)
                    PlayerProgressState.Instance.PendingSpawnMarker = null;
            }
            _pendingSpawnRoutine = null;
        }

        private static void PlacePlayerAtCheckpoint(CheckpointDefinition def)
        {
            if (def == null) return;
            ArenPlayerController player = ArenPlayerController.Instance ?? FindFirstObjectByType<ArenPlayerController>();
            if (player == null) return;

            CheckpointInteractable cp = FindExistingCheckpoint(def.checkpointId);
            Vector3 targetPos = cp != null ? cp.SpawnWorldPosition : def.spawnWorldPosition;

            player.transform.position = targetPos;
            player.ResetMovementVelocity();
            Physics2D.SyncTransforms();

            CameraFollow2D camFollow = Camera.main != null
                ? Camera.main.GetComponent<CameraFollow2D>()
                : FindFirstObjectByType<CameraFollow2D>();
            if (camFollow != null)
            {
                camFollow.SnapToTargetImmediate();
            }
            else if (Camera.main != null)
            {
                Vector3 cpos = Camera.main.transform.position;
                Camera.main.transform.position = new Vector3(targetPos.x, targetPos.y, cpos.z);
            }
        }

        public static void RegisterEnemy(RpgEnemyController enemy)
        {
            if (enemy != null && !_sceneEnemies.Contains(enemy))
                _sceneEnemies.Add(enemy);
        }

        public static void UnregisterEnemy(RpgEnemyController enemy)
        {
            if (enemy != null) _sceneEnemies.Remove(enemy);
        }

        public static void RegisterCheckpoint(CheckpointInteractable cp)
        {
            if (cp != null && !_sceneCheckpoints.Contains(cp))
                _sceneCheckpoints.Add(cp);
        }

        public static void UnregisterCheckpoint(CheckpointInteractable cp)
        {
            if (cp != null) _sceneCheckpoints.Remove(cp);
        }

        public static CheckpointDefinition GetDefinition(string checkpointId)
        {
            if (string.IsNullOrEmpty(checkpointId)) return null;
            for (int i = 0; i < Definitions.Length; i++)
                if (Definitions[i].checkpointId == checkpointId) return Definitions[i];
            return null;
        }

        public static CheckpointDefinition FindDefinitionBySpawnMarker(string markerName)
        {
            if (string.IsNullOrEmpty(markerName)) return null;
            for (int i = 0; i < Definitions.Length; i++)
                if (Definitions[i].spawnMarkerName == markerName) return Definitions[i];
            return null;
        }

        public static string GetMapDisplayName(string sceneName) => sceneName switch
        {
            "Map1A_MocKhe" => "Làng Mộc Khê",
            "Map1B_SwordGlade" => "Kiếm Tràng",
            "Map1C_TempleGate" => "Cổng Đền",
            "Map1D_BossArena" => "Đấu Trường Hộ Vệ",
            "Map2A_WhisperingOutskirts" => "Rìa Rừng Thì Thầm",
            "Map2B_DeepWhisperingWoods" => "Rừng Thì Thầm Sâu",
            "Map2C_RootSanctuaryApproach" => "Đường Vào Lõi Cổ Thụ",
            "Map2D_AncientTreeArena" => "Thánh Địa Cổ Thụ",
            _ => sceneName
        };

        public static CheckpointDefinition ResolveDeathRespawnTarget(string currentSceneName, PlayerProgressState stats)
        {
            // RULE: Dying inside Map1D_BossArena ALWAYS forces respawn outside at cp_map1c_preboss
            if (string.Equals(currentSceneName, "Map1D_BossArena", StringComparison.OrdinalIgnoreCase))
            {
                return GetDefinition(PreBossCheckpointId) ?? Definitions[0];
            }
            // RULE: Dying inside Map2D_AncientTreeArena ALWAYS forces respawn outside at cp_map2c_preboss
            if (string.Equals(currentSceneName, "Map2D_AncientTreeArena", StringComparison.OrdinalIgnoreCase))
            {
                return GetDefinition(PreBossCh2CheckpointId) ?? GetDefinition(DeepWoodsCh2CheckpointId) ?? Definitions[0];
            }

            if (stats != null && !string.IsNullOrEmpty(stats.LastCheckpointId))
            {
                CheckpointDefinition last = GetDefinition(stats.LastCheckpointId);
                if (last != null) return last;
            }

            return GetDefinition(VillageCheckpointId) ?? Definitions[0];
        }

        public static bool IsSafeToManualSave()
        {
            if (Map1BSwordGladeController.IsActiveTrialLockingCampfire || Map1CTempleGateController.IsCampfireLockedInMap1C || ShadowFangMiniBossController.IsEngagedInCombat) return false;
            if (Instance.ActiveStandingCheckpoint != null) return true;
            string scene = SceneManager.GetActiveScene().name;
            if (string.Equals(scene, "Map1D_BossArena", StringComparison.OrdinalIgnoreCase))
                return PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsBossDefeated("boss_guardian_map1d");
            return true;
        }

        public void EnsureSceneCheckpointPresent(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            for (int i = 0; i < Definitions.Length; i++)
            {
                CheckpointDefinition def = Definitions[i];
                if (!string.Equals(def.sceneName, sceneName, StringComparison.OrdinalIgnoreCase)) continue;

                CheckpointInteractable existing = FindExistingCheckpoint(def.checkpointId);
                if (existing != null)
                {
                    EnsureSpawnMarker(def.spawnMarkerName, existing.SpawnWorldPosition);
                    existing.RefreshVisualState();
                    continue;
                }

                GameObject cpObj = new GameObject($"Checkpoint_{def.checkpointId}");
                cpObj.transform.position = def.worldPosition;
                CheckpointInteractable cp = cpObj.AddComponent<CheckpointInteractable>();
                cp.Configure(def.checkpointId, def.displayName, def.sceneName, def.spawnMarkerName, 1.65f, def.isPreBossCheckpoint);
                EnsureSpawnMarker(def.spawnMarkerName, cp.SpawnWorldPosition);
            }
        }

        private static CheckpointInteractable FindExistingCheckpoint(string checkpointId)
        {
            CheckpointInteractable[] all = FindObjectsByType<CheckpointInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].CheckpointId == checkpointId) return all[i];
            return null;
        }

        private static void EnsureSpawnMarker(string markerName, Vector3 worldPos)
        {
            if (string.IsNullOrEmpty(markerName)) return;
            GameObject existing = GameObject.Find(markerName);
            if (existing != null) { existing.transform.position = worldPos; return; }
            GameObject marker = new GameObject(markerName);
            marker.transform.position = worldPos;
        }

        public void RefreshStandingCheckpoint()
        {
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead)
            {
                ActiveStandingCheckpoint = null;
                return;
            }

            PlayerProgressState stats = PlayerProgressState.Instance;
            Vector2 pPos = player.transform.position;
            CheckpointInteractable best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < _sceneCheckpoints.Count; i++)
            {
                CheckpointInteractable cp = _sceneCheckpoints[i];
                if (cp == null || !cp.isActiveAndEnabled) continue;
                if (!stats.IsCheckpointUnlocked(cp.CheckpointId)) continue;

                float dist = Vector2.Distance(pPos, cp.transform.position);
                if ((cp.IsPlayerInsideTrigger || dist <= cp.InteractRadius + 0.35f) && dist <= cp.InteractRadius + 0.55f && dist < bestDist)
                {
                    bestDist = dist;
                    best = cp;
                }
            }

            ActiveStandingCheckpoint = best;
        }

        public void ResetForFreshSave()
        {
            if (_pendingSpawnRoutine != null)
            {
                StopCoroutine(_pendingSpawnRoutine);
                _pendingSpawnRoutine = null;
            }
            ActiveStandingCheckpoint = null;
            Map1CReturnSpawnAnchor.ClearReturnRedirect();
            Chapter1QuestDriver.ResetSessionClues();
            for (int i = 0; i < _sceneCheckpoints.Count; i++)
                if (_sceneCheckpoints[i] != null) _sceneCheckpoints[i].RefreshVisualState();
        }

        public void RestAtCheckpoint(CheckpointInteractable cp)
        {
            if (cp == null) return;
            if (Map1BSwordGladeController.IsActiveTrialLockingCampfire || Map1CTempleGateController.IsCampfireLockedInMap1C || ShadowFangMiniBossController.IsEngagedInCombat)
            {
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayUiSfx(UiSfxId.Error);
                EscMenuHud.ShowToast(
                    Map1CTempleGateController.IsCampfireLockedInMap1C
                        ? "Không thể nghỉ hoặc lưu khi đang chiến đấu!"
                        : "Không thể nghỉ hoặc lưu khi đang thử thách / chiến đấu!",
                    2.4f);
                return;
            }

            PlayerProgressState stats = PlayerProgressState.Instance;
            stats.UnlockCheckpoint(cp.CheckpointId, setAsLast: true);
            stats.RestoreFull();
            RespawnRegularEnemiesInActiveScene();
            RefreshStandingCheckpoint();

            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Campfire_Save);
            SaveSlotMenuHud.OpenCampfireMenu(cp);
        }

        public void RespawnRegularEnemiesInActiveScene()
        {
            _sceneEnemies.RemoveAll(e => e == null);
            for (int i = 0; i < _sceneEnemies.Count; i++)
            {
                RpgEnemyController enemy = _sceneEnemies[i];
                if (enemy == null) continue;
                if (enemy.IsBoss)
                {
                    if (PlayerProgressState.Instance.IsBossDefeated(enemy.BossId))
                        enemy.gameObject.SetActive(false);
                    continue;
                }
                enemy.RespawnAtHome();
            }

            RandomEnemySpawner[] spawners = FindObjectsByType<RandomEnemySpawner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < spawners.Length; i++)
            {
                if (spawners[i] != null)
                {
                    spawners[i].RefreshSpawnsAfterCheckpointRest();
                }
            }

            BreakableProp.ResetAllInActiveScene();
        }

        public bool TryTeleportToCheckpoint(string checkpointId)
        {
            if (Map1BSwordGladeController.IsActiveTrialLockingCampfire || Map1CTempleGateController.IsCampfireLockedInMap1C || ShadowFangMiniBossController.IsEngagedInCombat)
            {
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayUiSfx(UiSfxId.Error);
                EscMenuHud.ShowToast(
                    Map1CTempleGateController.IsCampfireLockedInMap1C
                        ? "Không thể nghỉ hoặc lưu khi đang chiến đấu!"
                        : "Không thể nghỉ hoặc lưu khi đang thử thách / chiến đấu!",
                    2.4f);
                return false;
            }
            RefreshStandingCheckpoint();
            if (!IsPlayerNearActiveCheckpoint)
            {
                EscMenuHud.ShowToast("Chỉ có thể dịch chuyển khi đang đứng cạnh lửa trại (Checkpoint).");
                return false;
            }

            PlayerProgressState stats = PlayerProgressState.Instance;
            if (!stats.IsCheckpointUnlocked(checkpointId))
            {
                EscMenuHud.ShowToast("Lửa trại này chưa được thắp sáng.");
                return false;
            }

            CheckpointDefinition target = GetDefinition(checkpointId);
            if (target == null) return false;

            if (ActiveStandingCheckpoint.CheckpointId == target.checkpointId &&
                string.Equals(SceneManager.GetActiveScene().name, target.sceneName, StringComparison.OrdinalIgnoreCase))
            {
                EscMenuHud.CloseMenu();
                return true;
            }

            EscMenuHud.HideToastImmediate();
            EscMenuHud.CloseMenu();
            Time.timeScale = 1f;
            Map1CReturnSpawnAnchor.ClearReturnRedirect();
            stats.SetLastCheckpoint(target.checkpointId);
            stats.RestoreFull();
            stats.PendingCheckpointId = target.checkpointId;
            stats.PendingSpawnMarker = target.spawnMarkerName;
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Teleport);
            EscMenuHud.TriggerTransitionFade(0.42f);
            SceneManager.LoadScene(target.sceneName);
            return true;
        }
    }
}
