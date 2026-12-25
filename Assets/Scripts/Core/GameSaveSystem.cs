using System;
using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Lightweight persistent JSON save system (PlayerPrefs) powering "Chơi mới" and "Tiếp tục"
    /// from the Main Menu. Automatically checkpoints player progress whenever Aren enters or
    /// transitions between gameplay maps or acquires the Ancient Sword.
    /// </summary>
    public static class GameSaveSystem
    {
        private const string SaveKey = "TLVM_SaveSlot_v1";
        public const string FirstGameplayScene = "Map1A_MocKhe";

        [Serializable]
        public sealed class SaveData
        {
            public string sceneName = FirstGameplayScene;
            public float posX;
            public float posY = -3.2f;
            public bool hasSavedPosition;
            public bool hasSword;
            public int currentHp = 100;
            public int maxHp = 100;
            public int defeatedMonsters;
            public float timeHours = 11.5f;
            public string savedAtText = string.Empty;
        }

        public static bool HasSaveData()
        {
            if (SaveSystem.HasSaveFile()) return true;
            if (!PlayerPrefs.HasKey(SaveKey)) return false;
            string raw = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (string.IsNullOrWhiteSpace(raw)) return false;
            return TryLoadSave(out _);
        }

        public static bool TryLoadSave(out SaveData data)
        {
            data = null;
            if (!PlayerPrefs.HasKey(SaveKey)) return false;
            string raw = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (string.IsNullOrWhiteSpace(raw)) return false;

            try
            {
                data = JsonUtility.FromJson<SaveData>(raw);
                if (data == null || string.IsNullOrEmpty(data.sceneName))
                {
                    data = null;
                    return false;
                }
                return true;
            }
            catch (Exception)
            {
                data = null;
                return false;
            }
        }

        public static void DeleteSave()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                PlayerPrefs.DeleteKey(SaveKey);
                PlayerPrefs.Save();
            }
        }

        public static bool IsGameplayScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            return sceneName.StartsWith("Map1", StringComparison.OrdinalIgnoreCase);
        }

        public static string GetMapDisplayName(string sceneName)
        {
            if (string.Equals(sceneName, "Map1A_MocKhe", StringComparison.OrdinalIgnoreCase)) return "Làng Mộc Khê";
            if (string.Equals(sceneName, "Map1B_SwordGlade", StringComparison.OrdinalIgnoreCase)) return "Rừng Kiếm Cổ";
            if (string.Equals(sceneName, "Map1C_TempleGate", StringComparison.OrdinalIgnoreCase)) return "Cổng Đền Cổ";
            if (string.Equals(sceneName, "Map1D_BossArena", StringComparison.OrdinalIgnoreCase)) return "Đấu Trường Thủ Hộ";
            return "Làng Mộc Khê";
        }

        public static void SaveCurrentProgress(string overrideSceneName = null, Vector2? overridePos = null)
        {
            string sceneName = !string.IsNullOrEmpty(overrideSceneName)
                ? overrideSceneName
                : SceneManager.GetActiveScene().name;
            if (!IsGameplayScene(sceneName)) return;

            SaveData data = new SaveData
            {
                sceneName = sceneName,
                savedAtText = DateTime.Now.ToString("dd/MM HH:mm")
            };

            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState ps = PlayerProgressState.Instance;
                data.hasSword = ps.HasSword;
                data.currentHp = ps.CurrentHp;
                data.maxHp = ps.MaxHp;
                data.defeatedMonsters = ps.DefeatedMonsters;
            }

            if (overridePos.HasValue)
            {
                data.posX = overridePos.Value.x;
                data.posY = overridePos.Value.y;
                data.hasSavedPosition = true;
            }
            else if (ArenPlayerController.Instance != null)
            {
                Vector3 p = ArenPlayerController.Instance.transform.position;
                data.posX = p.x;
                data.posY = p.y;
                data.hasSavedPosition = true;
            }

            if (GameTimeOfDayManager.Instance != null)
            {
                data.timeHours = GameTimeOfDayManager.Instance.TimeHours;
            }

            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private static void DestroyExistingPlayerImmediateRef()
        {
            ArenPlayerController existing = ArenPlayerController.Instance;
            if (existing != null)
            {
                ArenPlayerController.ClearInstanceReference(existing);
                existing.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(existing.gameObject);
            }
        }

        public static void PrepareNewGameState()
        {
            DeleteSave();
            SaveSystem.DeleteCurrentSave();
            DestroyExistingPlayerImmediateRef();
            Map1CReturnSpawnAnchor.ClearReturnRedirect();

            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.ResetForNewGame();
            }

            if (CheckpointManager.HasInstance)
            {
                CheckpointManager.Instance.ResetForFreshSave();
            }

            if (QuestSystem.HasInstance)
            {
                QuestSystem.Instance.ClearAllQuests();
            }

            if (GameTimeOfDayManager.Instance != null)
            {
                GameTimeOfDayManager.Instance.SetPaused(false);
                GameTimeOfDayManager.Instance.SetTimeHours(11.5f);
            }
        }

        public static bool PrepareContinueState(out string targetSceneName)
        {
            targetSceneName = FirstGameplayScene;
            bool hasJsonSave = SaveSystem.HasSaveFile();
            bool hasPrefSave = TryLoadSave(out SaveData prefData);
            if (!hasJsonSave && !hasPrefSave) return false;

            DestroyExistingPlayerImmediateRef();
            Map1CReturnSpawnAnchor.ClearReturnRedirect();

            if (hasJsonSave && SaveSystem.TryLoadInto(PlayerProgressState.Instance))
            {
                PlayerProgressState ps = PlayerProgressState.Instance;
                CheckpointDefinition cp = CheckpointManager.GetDefinition(ps.LastCheckpointId);
                if (cp != null)
                {
                    targetSceneName = cp.sceneName;
                    ps.PendingCheckpointId = cp.checkpointId;
                    ps.PendingSpawnMarker = cp.spawnMarkerName;
                    ps.HasPendingSpawnPosition = false;
                }
                else if (hasPrefSave && prefData != null)
                {
                    targetSceneName = prefData.sceneName;
                    ps.PendingCheckpointId = null;
                    ps.PendingSpawnMarker = null;
                    ps.HasPendingSpawnPosition = prefData.hasSavedPosition;
                    ps.PendingSpawnPosition = new Vector2(prefData.posX, prefData.posY);
                }

                if (GameTimeOfDayManager.Instance != null)
                {
                    GameTimeOfDayManager.Instance.SetPaused(false);
                    if (hasPrefSave && prefData != null)
                        GameTimeOfDayManager.Instance.SetTimeHours(prefData.timeHours);
                }
                return true;
            }

            if (!hasPrefSave || prefData == null) return false;

            targetSceneName = prefData.sceneName;
            PlayerProgressState.Instance.RestoreFromSave(
                prefData.hasSword,
                prefData.currentHp,
                prefData.maxHp,
                prefData.defeatedMonsters,
                new Vector2(prefData.posX, prefData.posY),
                prefData.hasSavedPosition);

            if (GameTimeOfDayManager.Instance != null)
            {
                GameTimeOfDayManager.Instance.SetPaused(false);
                GameTimeOfDayManager.Instance.SetTimeHours(prefData.timeHours);
            }

            return true;
        }
    }
}
