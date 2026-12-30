using System;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Facade ket noi Main Menu ("Chơi mới" / "Tiếp tục"), Lua Trai va ESC Menu voi he thong
    /// 4 o luu JSON (SaveSystem).
    /// - "Chơi mới" bat dau hanh trinh sach trong bo nho ma KHONG xoa cac o da luu.
    /// - "Tải ô lưu" khoi phuc dung trang thai nhan vat, nhiem vu, ky nang, lua trai &amp; gio trong game.
    /// </summary>
    public static class GameSaveSystem
    {
        private const string LegacyPrefSaveKey = "TLVM_SaveSlot_v1";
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
            return SaveSystem.HasAnySave();
        }

        public static bool TryLoadSave(out SaveData data)
        {
            data = null;
            return false;
        }

        public static void DeleteSave()
        {
            if (PlayerPrefs.HasKey(LegacyPrefSaveKey))
            {
                PlayerPrefs.DeleteKey(LegacyPrefSaveKey);
                PlayerPrefs.Save();
            }
        }

        public static bool IsGameplayScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            return sceneName.StartsWith("Map1", StringComparison.OrdinalIgnoreCase)
                || sceneName.StartsWith("Map2", StringComparison.OrdinalIgnoreCase);
        }

        public static string GetMapDisplayName(string sceneName)
        {
            if (string.Equals(sceneName, "Map1A_MocKhe", StringComparison.OrdinalIgnoreCase)) return "Làng Mộc Khê";
            if (string.Equals(sceneName, "Map1B_SwordGlade", StringComparison.OrdinalIgnoreCase)) return "Kiếm Tràng";
            if (string.Equals(sceneName, "Map1C_TempleGate", StringComparison.OrdinalIgnoreCase)) return "Cổng Đền";
            if (string.Equals(sceneName, "Map1D_BossArena", StringComparison.OrdinalIgnoreCase)) return "Đấu Trường Hộ Vệ";
            if (string.Equals(sceneName, "Map2A_WhisperingOutskirts", StringComparison.OrdinalIgnoreCase)) return "Rìa Rừng Thì Thầm";
            if (string.Equals(sceneName, "Map2B_DeepWhisperingWoods", StringComparison.OrdinalIgnoreCase)) return "Rừng Thì Thầm Sâu";
            if (string.Equals(sceneName, "Map2C_RootSanctuaryApproach", StringComparison.OrdinalIgnoreCase)) return "Đường Vào Lõi Cổ Thụ";
            if (string.Equals(sceneName, "Map2D_AncientTreeArena", StringComparison.OrdinalIgnoreCase)) return "Thánh Địa Cổ Thụ";
            return "Làng Mộc Khê";
        }

        /// <summary>
        /// Kept as an explicit no-op: manual slot saving now happens ONLY at Campfire Checkpoints
        /// so scene transitions or sword pickup never silently overwrite player save slots.
        /// </summary>
        public static void SaveCurrentProgress(string overrideSceneName = null, Vector2? overridePos = null)
        {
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

        /// <summary>
        /// Starts a clean New Game run WITHOUT deleting any existing save slots on disk.
        /// </summary>
        public static void PrepareNewGameState()
        {
            DeleteSave(); // Clean legacy PlayerPrefs key only; NEVER touch save_slot_1..4.json!
            SaveSystem.SuppressAutoLoadOnAwake = true;
            IntroCutsceneController.PendingForNewGame = true;
            DestroyExistingPlayerImmediateRef();
            Map1CReturnSpawnAnchor.ClearReturnRedirect();
            Chapter1QuestDriver.ResetSessionClues();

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

        /// <summary>
        /// Loads a specific save slot (1..4) into PlayerProgressState, QuestSystem, CheckpointManager &amp; TimeOfDay.
        /// </summary>
        public static bool PrepareLoadSlotState(int slotIndex, out string targetSceneName)
        {
            targetSceneName = FirstGameplayScene;
            int idx = SaveSystem.ClampSlot(slotIndex);
            GameSaveData data = SaveSystem.LoadSlot(idx);
            if (data == null) return false;

            SaveSystem.SuppressAutoLoadOnAwake = true;
            IntroCutsceneController.PendingForNewGame = false;
            DestroyExistingPlayerImmediateRef();
            Map1CReturnSpawnAnchor.ClearReturnRedirect();
            Chapter1QuestDriver.ResetSessionClues();

            PlayerProgressState ps = PlayerProgressState.Instance;
            if (!SaveSystem.TryLoadSlotInto(idx, ps)) return false;

            CheckpointDefinition cp = CheckpointManager.GetDefinition(ps.LastCheckpointId);
            if (cp != null)
            {
                targetSceneName = cp.sceneName;
                ps.PendingCheckpointId = cp.checkpointId;
                ps.PendingSpawnMarker = cp.spawnMarkerName;
                ps.HasPendingSpawnPosition = false;
            }
            else
            {
                targetSceneName = !string.IsNullOrWhiteSpace(data.sceneName) ? data.sceneName : FirstGameplayScene;
                ps.PendingCheckpointId = null;
                ps.PendingSpawnMarker = null;
                ps.HasPendingSpawnPosition = false;
            }

            if (CheckpointManager.HasInstance)
            {
                for (int i = 0; i < CheckpointManager.SceneCheckpoints.Count; i++)
                {
                    if (CheckpointManager.SceneCheckpoints[i] != null)
                        CheckpointManager.SceneCheckpoints[i].RefreshVisualState();
                }
            }

            if (GameTimeOfDayManager.Instance != null)
            {
                GameTimeOfDayManager.Instance.SetPaused(false);
                GameTimeOfDayManager.Instance.SetTimeHours(data.timeHours);
            }

            if (Chapter1QuestDriver.Instance != null)
            {
                Chapter1QuestDriver.Instance.SyncRetroactiveProgress();
            }

            return true;
        }

        public static bool LoadSlotIntoGameplay(int slotIndex, string toastMessage = null)
        {
            if (!PrepareLoadSlotState(slotIndex, out string targetScene)) return false;

            if (EscMenuHud.IsMenuOpen) EscMenuHud.CloseMenu(playCloseSfx: false);
            DialogueBoxHud.CloseIfOpen();
            Time.timeScale = 1f;

            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Teleport);
            EscMenuHud.TriggerTransitionFade(0.42f);
            SceneManager.LoadScene(targetScene);

            if (!string.IsNullOrEmpty(toastMessage))
            {
                EscMenuHud.ShowToast(toastMessage, 2.5f);
            }
            return true;
        }

        public static bool PrepareContinueState(out string targetSceneName)
        {
            int latestSlot = SaveSystem.GetMostRecentSlotIndex();
            if (latestSlot <= 0)
            {
                targetSceneName = FirstGameplayScene;
                return false;
            }
            return PrepareLoadSlotState(latestSlot, out targetSceneName);
        }
    }
}
