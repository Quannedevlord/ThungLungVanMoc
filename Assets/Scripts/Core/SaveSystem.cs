using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    [Serializable]
    public sealed class SkillRankSaveEntry
    {
        public string skillId;
        public int rank;

        public SkillRankSaveEntry() { }
        public SkillRankSaveEntry(string id, int r) { skillId = id; rank = r; }
    }

    [Serializable]
    public sealed class GameSaveData
    {
        public int version = 3;
        public int slotIndex = 1;
        public bool hasSword;
        public bool map1bCleared;
        public bool map1cMiraDiaryFound;
        public bool[] map1cSealsBroken = new bool[4];
        public bool map1cAllSealsBroken;
        public bool map1cNorthGateCutscenePlayed;
        public bool chapter1Cleared;
        public int level = 1;
        public int currentExp;
        public int unspentSkillPoints;
        public int unspentTalentPoints;
        public int currentHP = 100;
        public string lastCheckpointId = CheckpointManager.VillageCheckpointId;
        public List<string> unlockedCheckpointIds = new List<string>();
        public List<string> defeatedBossIds = new List<string>();
        public string lastSavedIsoUtc = string.Empty;

        // Multi-slot display metadata (v3+)
        public string sceneName = "Map1A_MocKhe";
        public string locationDisplayName = "Làng Mộc Khê";
        public string activeQuestTitle = string.Empty;
        public float timeHours = 11.5f;
        public int defeatedMonsters;

        // Dual skill/talent ranks & 3+3 equipped loadouts
        public List<SkillRankSaveEntry> skillRanks = new List<SkillRankSaveEntry>();
        public List<string> equippedActiveSkillIds = new List<string>();
        public List<string> equippedPassiveTalentIds = new List<string>();
        public List<string> equippedPassiveSkillIds = new List<string>();

        // QuestSystem state
        public List<QuestEntryData> acceptedQuests = new List<QuestEntryData>();
        public string trackedQuestId = string.Empty;
        public bool trackedQuestManuallyPinned;

        // Chapter 2 persistent progression (optional additive fields — 100% backward compatible with Chapter 1 saves)
        public List<string> collectedCrystalIds = new List<string>();
        public List<string> openedSealGateIds = new List<string>();
        public List<string> triggeredStoryFlags = new List<string>();

        // Inventory, Equipment, Quick-Slot & Gold (v4+)
        public List<string> inventoryItemIds = new List<string>(); // Legacy ignored cleanly
        public List<ItemStackSave> inventoryItems = new List<ItemStackSave>();
        public int gold;
        public int ancientSwordLevel;
        public string equippedArmorSetId = string.Empty;
        public string equippedAccessory1Id = string.Empty;
        public string equippedAccessory2Id = string.Empty;
        public string quickSlotItemId = string.Empty;
        public bool bossMap1DCoreGranted;
        public bool bossMap1DShardGranted;
        public bool starterItemsGranted;
        public int potionPouchTier;
        public float totalPlaySeconds;

        // Chapter 1 Exploration & Secrets (v5+, backwards-compatible defaults)
        public List<string> openedChestIds = new List<string>();
        public List<string> defeatedMiniBossIds = new List<string>();
        public List<string> discoveredLoreIds = new List<string>();
        public bool villageWellSecretClaimed;
    }

    public sealed class SaveSlotSummary
    {
        public int slotIndex;
        public bool hasData;
        public bool isMostRecent;
        public bool isActiveSlot;
        public int level;
        public bool hasSword;
        public string sceneName;
        public string locationName;
        public string activeQuestTitle;
        public string timeOfDayLabel;
        public string savedAtDisplay;
        public long savedUtcTicks;
        public int unlockedCheckpoints;
        public int completedQuests;
    }

    /// <summary>
    /// He thong Luu / Tai da o (4 o luu doc lap: save_slot_1.json .. save_slot_4.json)
    /// tai Application.persistentDataPath. Tu dong di tru file luu cu (save_slot0.json) sang O 1
    /// de bao toan tien trinh cu cua nguoi choi.
    /// </summary>
    public static class SaveSystem
    {
        public const int SlotCount = 4;
        private const string LegacyFileName = "save_slot0.json";

        private static bool _legacyChecked;

        public static int ActiveSlotIndex { get; private set; } = 1;
        public static bool SuppressAutoLoadOnAwake { get; set; }
        public static string LastSavedDisplay { get; private set; } = "Chưa lưu";

        public static string SavePath => GetSlotPath(ActiveSlotIndex);
        public static string LegacySavePath => Path.Combine(Application.persistentDataPath, LegacyFileName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _legacyChecked = false;
            ActiveSlotIndex = 1;
            SuppressAutoLoadOnAwake = false;
            LastSavedDisplay = "Chưa lưu";
        }

        public static int ClampSlot(int slotIndex) => Mathf.Clamp(slotIndex, 1, SlotCount);

        public static string GetSlotPath(int slotIndex)
        {
            int idx = ClampSlot(slotIndex);
            return Path.Combine(Application.persistentDataPath, $"save_slot_{idx}.json");
        }

        public static void EnsureLegacyMigrated()
        {
            if (_legacyChecked) return;
            _legacyChecked = true;
            try
            {
                string legacy = LegacySavePath;
                if (!File.Exists(legacy)) return;

                string slot1 = GetSlotPath(1);
                if (!File.Exists(slot1))
                {
                    string dir = Path.GetDirectoryName(slot1);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);
                    File.Copy(legacy, slot1, overwrite: false);
                }

                if (File.Exists(slot1))
                {
                    File.Delete(legacy);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Khong the di tru file save cu: {ex.Message}");
            }
        }

        public static bool HasSlot(int slotIndex)
        {
            EnsureLegacyMigrated();
            if (slotIndex < 1 || slotIndex > SlotCount) return false;
            try { return File.Exists(GetSlotPath(slotIndex)); }
            catch { return false; }
        }

        public static bool HasAnySave()
        {
            EnsureLegacyMigrated();
            for (int i = 1; i <= SlotCount; i++)
            {
                if (HasSlot(i)) return true;
            }
            return false;
        }

        public static bool HasSaveFile() => HasAnySave();

        public static int GetMostRecentSlotIndex()
        {
            EnsureLegacyMigrated();
            int bestSlot = 0;
            long bestTicks = long.MinValue;
            for (int i = 1; i <= SlotCount; i++)
            {
                SaveSlotSummary s = BuildSlotSummaryInternal(i);
                if (!s.hasData) continue;
                if (s.savedUtcTicks > bestTicks)
                {
                    bestTicks = s.savedUtcTicks;
                    bestSlot = i;
                }
            }
            return bestSlot;
        }

        public static SaveSlotSummary GetSlotSummary(int slotIndex)
        {
            EnsureLegacyMigrated();
            int idx = ClampSlot(slotIndex);
            int recent = GetMostRecentSlotIndex();
            SaveSlotSummary s = BuildSlotSummaryInternal(idx);
            s.isMostRecent = s.hasData && idx == recent;
            s.isActiveSlot = s.hasData && idx == ActiveSlotIndex;
            return s;
        }

        public static SaveSlotSummary[] GetAllSlotSummaries()
        {
            EnsureLegacyMigrated();
            SaveSlotSummary[] list = new SaveSlotSummary[SlotCount];
            int recentSlot = 0;
            long bestTicks = long.MinValue;

            for (int i = 0; i < SlotCount; i++)
            {
                SaveSlotSummary s = BuildSlotSummaryInternal(i + 1);
                list[i] = s;
                if (s.hasData && s.savedUtcTicks > bestTicks)
                {
                    bestTicks = s.savedUtcTicks;
                    recentSlot = s.slotIndex;
                }
            }

            for (int i = 0; i < SlotCount; i++)
            {
                list[i].isMostRecent = list[i].hasData && list[i].slotIndex == recentSlot;
                list[i].isActiveSlot = list[i].hasData && list[i].slotIndex == ActiveSlotIndex;
            }

            return list;
        }

        private static SaveSlotSummary BuildSlotSummaryInternal(int slotIndex)
        {
            SaveSlotSummary summary = new SaveSlotSummary
            {
                slotIndex = slotIndex,
                hasData = false,
                level = 1,
                locationName = "Ô trống",
                activeQuestTitle = string.Empty,
                timeOfDayLabel = string.Empty,
                savedAtDisplay = "Chưa có dữ liệu",
                savedUtcTicks = 0L
            };

            string path = GetSlotPath(slotIndex);
            if (!File.Exists(path)) return summary;

            GameSaveData data = LoadSlotRaw(slotIndex, updateDisplay: false);
            if (data == null) return summary;

            DateTime utcTime = ResolveSavedUtcTime(data, path);
            CheckpointDefinition cp = CheckpointManager.GetDefinition(data.lastCheckpointId);
            string locName = !string.IsNullOrWhiteSpace(data.locationDisplayName)
                ? data.locationDisplayName
                : (cp != null ? cp.displayName : CheckpointManager.GetMapDisplayName(data.sceneName));

            string questTitle = data.activeQuestTitle;
            int completedCount = 0;
            if (data.acceptedQuests != null)
            {
                for (int i = 0; i < data.acceptedQuests.Count; i++)
                {
                    QuestEntryData q = data.acceptedQuests[i];
                    if (q == null) continue;
                    if (q.isCompleted)
                    {
                        completedCount++;
                    }
                    else if (string.IsNullOrWhiteSpace(questTitle) && q.category == QuestCategory.MainCombat)
                    {
                        questTitle = q.title;
                    }
                }
                if (string.IsNullOrWhiteSpace(questTitle))
                {
                    for (int i = 0; i < data.acceptedQuests.Count; i++)
                    {
                        QuestEntryData q = data.acceptedQuests[i];
                        if (q != null && !q.isCompleted)
                        {
                            questTitle = q.title;
                            break;
                        }
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(questTitle))
            {
                bool bossDone = data.defeatedBossIds != null && data.defeatedBossIds.Contains("boss_guardian_map1d");
                questTitle = bossDone ? "Hoàn thành Chương 1" : "Chưa nhận nhiệm vụ";
            }

            summary.hasData = true;
            summary.level = Mathf.Max(1, data.level);
            summary.hasSword = data.hasSword;
            summary.sceneName = !string.IsNullOrWhiteSpace(data.sceneName)
                ? data.sceneName
                : (cp != null ? cp.sceneName : "Map1A_MocKhe");
            summary.locationName = locName;
            summary.activeQuestTitle = questTitle;
            summary.timeOfDayLabel = FormatInGameTimeLabel(data.timeHours);
            summary.savedAtDisplay = utcTime.ToLocalTime().ToString("HH:mm · dd/MM/yyyy");
            summary.savedUtcTicks = utcTime.Ticks;
            summary.unlockedCheckpoints = data.unlockedCheckpointIds != null ? data.unlockedCheckpointIds.Count : 1;
            summary.completedQuests = completedCount;
            return summary;
        }

        public static bool SaveToSlot(int slotIndex, PlayerProgressState state, string overrideSceneName = null, string overrideLocationName = null)
        {
            if (state == null) return false;
            EnsureLegacyMigrated();
            int idx = ClampSlot(slotIndex);

            try
            {
                GameSaveData data = state.ExportSaveData();
                data.version = 4;
                data.slotIndex = idx;

                if (QuestSystem.HasInstance)
                {
                    data.acceptedQuests = QuestSystem.Instance.ExportQuests();
                    data.trackedQuestId = QuestSystem.Instance.TrackedQuestId ?? string.Empty;
                    data.trackedQuestManuallyPinned = QuestSystem.Instance.IsTrackedManuallyPinned;
                    QuestEntryData primary = QuestSystem.Instance.GetPrimaryTrackedQuest();
                    data.activeQuestTitle = primary != null
                        ? primary.title
                        : (QuestSystem.Instance.IsQuestCompleted(QuestSystem.QuestCh1TempleBoss) ? "Hoàn thành Chương 1" : string.Empty);
                }

                CheckpointDefinition cp = CheckpointManager.GetDefinition(data.lastCheckpointId);
                string activeScene = !string.IsNullOrWhiteSpace(overrideSceneName)
                    ? overrideSceneName
                    : (cp != null ? cp.sceneName : SceneManager.GetActiveScene().name);
                if (!GameSaveSystem.IsGameplayScene(activeScene)) activeScene = "Map1A_MocKhe";

                data.sceneName = activeScene;
                data.locationDisplayName = !string.IsNullOrWhiteSpace(overrideLocationName)
                    ? overrideLocationName
                    : (cp != null ? cp.displayName : CheckpointManager.GetMapDisplayName(activeScene));
                data.timeHours = GameTimeOfDayManager.Instance != null ? GameTimeOfDayManager.Instance.TimeHours : 11.5f;
                data.defeatedMonsters = state.DefeatedMonsters;

                DateTime now = DateTime.UtcNow;
                data.lastSavedIsoUtc = now.ToString("o");

                string path = GetSlotPath(idx);
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(data, prettyPrint: true);
                string tempPath = path + ".tmp";
                File.WriteAllText(tempPath, json);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tempPath, path);

                ActiveSlotIndex = idx;
                LastSavedDisplay = $"Ô {idx} · {now.ToLocalTime():HH:mm dd/MM/yyyy}";
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Khong the luu file JSON (O {idx}): {ex.Message}");
                return false;
            }
        }

        public static bool Save(PlayerProgressState state)
        {
            return SaveToSlot(ActiveSlotIndex, state);
        }

        public static GameSaveData LoadSlot(int slotIndex)
        {
            EnsureLegacyMigrated();
            return LoadSlotRaw(ClampSlot(slotIndex), updateDisplay: true);
        }

        public static GameSaveData Load()
        {
            EnsureLegacyMigrated();
            int slot = GetMostRecentSlotIndex();
            if (slot <= 0) return null;
            return LoadSlotRaw(slot, updateDisplay: true);
        }

        private static GameSaveData LoadSlotRaw(int slotIndex, bool updateDisplay)
        {
            try
            {
                string path = GetSlotPath(slotIndex);
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;

                GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null) return null;

                data.slotIndex = slotIndex;
                if (data.unlockedCheckpointIds == null) data.unlockedCheckpointIds = new List<string>();
                if (data.defeatedBossIds == null) data.defeatedBossIds = new List<string>();
                if (data.skillRanks == null) data.skillRanks = new List<SkillRankSaveEntry>();
                if (data.equippedActiveSkillIds == null) data.equippedActiveSkillIds = new List<string>();
                if (data.equippedPassiveTalentIds == null) data.equippedPassiveTalentIds = new List<string>();
                if (data.equippedPassiveSkillIds == null) data.equippedPassiveSkillIds = new List<string>();
                if (data.acceptedQuests == null) data.acceptedQuests = new List<QuestEntryData>();
                if (data.trackedQuestId == null) data.trackedQuestId = string.Empty;
                if (data.inventoryItemIds == null) data.inventoryItemIds = new List<string>();
                if (data.inventoryItems == null) data.inventoryItems = new List<ItemStackSave>();
                if (data.gold < 0) data.gold = 0;
                data.ancientSwordLevel = Mathf.Clamp(data.ancientSwordLevel, 0, PlayerProgressState.MaxAncientSwordLevel);
                data.potionPouchTier = Mathf.Clamp(data.potionPouchTier, 0, PlayerProgressState.MaxPotionPouchTier);
                if (data.totalPlaySeconds < 0f || float.IsNaN(data.totalPlaySeconds)) data.totalPlaySeconds = 0f;
                if (data.equippedArmorSetId == null) data.equippedArmorSetId = string.Empty;
                if (data.equippedAccessory1Id == null) data.equippedAccessory1Id = string.Empty;
                if (data.equippedAccessory2Id == null) data.equippedAccessory2Id = string.Empty;
                if (data.quickSlotItemId == null) data.quickSlotItemId = string.Empty;
                if (data.openedChestIds == null) data.openedChestIds = new List<string>();
                if (data.defeatedMiniBossIds == null) data.defeatedMiniBossIds = new List<string>();
                if (data.discoveredLoreIds == null) data.discoveredLoreIds = new List<string>();
                if (data.map1cSealsBroken == null || data.map1cSealsBroken.Length != 4)
                {
                    bool[] fixedArr = new bool[4];
                    if (data.map1cSealsBroken != null)
                    {
                        for (int k = 0; k < 4 && k < data.map1cSealsBroken.Length; k++)
                            fixedArr[k] = data.map1cSealsBroken[k];
                    }
                    data.map1cSealsBroken = fixedArr;
                }

                if (string.IsNullOrWhiteSpace(data.sceneName))
                {
                    CheckpointDefinition cp = CheckpointManager.GetDefinition(data.lastCheckpointId);
                    data.sceneName = cp != null ? cp.sceneName : "Map1A_MocKhe";
                }
                if (string.IsNullOrWhiteSpace(data.locationDisplayName))
                {
                    CheckpointDefinition cp = CheckpointManager.GetDefinition(data.lastCheckpointId);
                    data.locationDisplayName = cp != null ? cp.displayName : CheckpointManager.GetMapDisplayName(data.sceneName);
                }
                if (data.timeHours <= 0.001f && data.version < 3)
                {
                    data.timeHours = 11.5f;
                }

                if (updateDisplay)
                {
                    DateTime utc = ResolveSavedUtcTime(data, path);
                    LastSavedDisplay = $"Ô {slotIndex} · {utc.ToLocalTime():HH:mm dd/MM/yyyy}";
                }

                return data;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Khong the doc file JSON (O {slotIndex}): {ex.Message}");
                return null;
            }
        }

        public static bool TryLoadSlotInto(int slotIndex, PlayerProgressState state)
        {
            if (state == null) return false;
            int idx = ClampSlot(slotIndex);
            GameSaveData data = LoadSlot(idx);
            if (data == null) return false;
            ActiveSlotIndex = idx;
            state.ApplyLoadedSaveData(data);
            return true;
        }

        public static bool TryLoadInto(PlayerProgressState state)
        {
            if (state == null) return false;
            int slot = GetMostRecentSlotIndex();
            if (slot <= 0) return false;
            return TryLoadSlotInto(slot, state);
        }

        public static bool DeleteSlot(int slotIndex)
        {
            EnsureLegacyMigrated();
            int idx = ClampSlot(slotIndex);
            try
            {
                string path = GetSlotPath(idx);
                if (File.Exists(path)) File.Delete(path);
                string tmp = path + ".tmp";
                if (File.Exists(tmp)) File.Delete(tmp);
                string bak = path + ".bak";
                if (File.Exists(bak)) File.Delete(bak);

                int recent = GetMostRecentSlotIndex();
                if (recent > 0)
                {
                    SaveSlotSummary s = BuildSlotSummaryInternal(recent);
                    LastSavedDisplay = $"Ô {recent} · {s.savedAtDisplay}";
                    if (ActiveSlotIndex == idx) ActiveSlotIndex = recent;
                }
                else
                {
                    LastSavedDisplay = "Chưa lưu";
                    ActiveSlotIndex = 1;
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Khong the xoa file JSON (O {idx}): {ex.Message}");
                return false;
            }
        }

        public static bool DeleteCurrentSave()
        {
            return DeleteSlot(ActiveSlotIndex);
        }

        public static bool DeleteAllSaves()
        {
            bool ok = true;
            for (int i = 1; i <= SlotCount; i++)
            {
                ok &= DeleteSlot(i);
            }
            try
            {
                if (File.Exists(LegacySavePath)) File.Delete(LegacySavePath);
            }
            catch { }
            LastSavedDisplay = "Chưa lưu";
            ActiveSlotIndex = 1;
            return ok;
        }

        public static bool DeleteSave() => DeleteCurrentSave();

        public static string FormatInGameTimeLabel(float timeHours)
        {
            float wrapped = Mathf.Repeat(timeHours, 24f);
            int h = Mathf.FloorToInt(wrapped);
            int m = Mathf.FloorToInt((wrapped - h) * 60f);
            string period;
            if (wrapped >= 5.5f && wrapped < 10.5f) period = "Sáng";
            else if (wrapped >= 10.5f && wrapped < 15.5f) period = "Trưa";
            else if (wrapped >= 15.5f && wrapped < 18.5f) period = "Chiều";
            else period = "Tối";
            return $"{period} {h:00}:{m:00}";
        }

        private static DateTime ResolveSavedUtcTime(GameSaveData data, string filePath)
        {
            if (data != null && !string.IsNullOrWhiteSpace(data.lastSavedIsoUtc) &&
                DateTime.TryParse(data.lastSavedIsoUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
            {
                return parsed.Kind == DateTimeKind.Utc ? parsed : parsed.ToUniversalTime();
            }

            try
            {
                if (File.Exists(filePath)) return File.GetLastWriteTimeUtc(filePath);
            }
            catch { }
            return DateTime.UtcNow;
        }
    }
}
