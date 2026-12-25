using System;
using System.Collections.Generic;
using System.IO;
using ThungLungVanMoc.Player;
using UnityEngine;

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
        public int version = 2;
        public bool hasSword;
        public int level = 1;
        public int currentExp;
        public int unspentSkillPoints;
        public int unspentTalentPoints;
        public int currentHP = 100;
        public string lastCheckpointId = CheckpointManager.VillageCheckpointId;
        public List<string> unlockedCheckpointIds = new List<string>();
        public List<string> defeatedBossIds = new List<string>();
        public string lastSavedIsoUtc = string.Empty;

        // Phase 1 dual skill/talent ranks & 3+3 equipped loadouts (Phase 2 combat execution reads these!)
        public List<SkillRankSaveEntry> skillRanks = new List<SkillRankSaveEntry>();
        public List<string> equippedActiveSkillIds = new List<string>();
        public List<string> equippedPassiveTalentIds = new List<string>();
        public List<string> equippedPassiveSkillIds = new List<string>(); // legacy alias kept safe

        // Default-empty QuestSystem state
        public List<QuestEntryData> acceptedQuests = new List<QuestEntryData>();

        // Future-ready Step 5 inventory defaults
        public List<string> inventoryItemIds = new List<string>();
        public int gold;
    }

    /// <summary>
    /// He thong Luu / Tai tien trinh bang JSON (JsonUtility) tai Application.persistentDataPath/save_slot0.json.
    /// Tu dong tuong thich nguoc voi file save v1 (tu dong cap diem thien phu neu chua co).
    /// </summary>
    public static class SaveSystem
    {
        private const string SaveFileName = "save_slot0.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        public static string LastSavedDisplay { get; private set; } = "Chưa lưu";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            LastSavedDisplay = "Chưa lưu";
        }

        public static bool HasSaveFile()
        {
            try { return File.Exists(SavePath); }
            catch { return false; }
        }

        public static bool Save(PlayerProgressState state)
        {
            if (state == null) return false;
            try
            {
                GameSaveData data = state.ExportSaveData();
                data.version = 2;
                if (QuestSystem.HasInstance)
                {
                    data.acceptedQuests = QuestSystem.Instance.ExportQuests();
                }

                DateTime now = DateTime.UtcNow;
                data.lastSavedIsoUtc = now.ToString("o");

                string dir = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(data, prettyPrint: true);
                string tempPath = SavePath + ".tmp";
                File.WriteAllText(tempPath, json);
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tempPath, SavePath);

                LastSavedDisplay = now.ToLocalTime().ToString("HH:mm:ss dd/MM/yyyy");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Khong the luu file JSON: {ex.Message}");
                return false;
            }
        }

        public static GameSaveData Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                string json = File.ReadAllText(SavePath);
                if (string.IsNullOrWhiteSpace(json)) return null;

                GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null) return null;

                if (data.unlockedCheckpointIds == null) data.unlockedCheckpointIds = new List<string>();
                if (data.defeatedBossIds == null) data.defeatedBossIds = new List<string>();
                if (data.skillRanks == null) data.skillRanks = new List<SkillRankSaveEntry>();
                if (data.equippedActiveSkillIds == null) data.equippedActiveSkillIds = new List<string>();
                if (data.equippedPassiveTalentIds == null) data.equippedPassiveTalentIds = new List<string>();
                if (data.equippedPassiveSkillIds == null) data.equippedPassiveSkillIds = new List<string>();
                if (data.acceptedQuests == null) data.acceptedQuests = new List<QuestEntryData>();
                if (data.inventoryItemIds == null) data.inventoryItemIds = new List<string>();

                if (!string.IsNullOrEmpty(data.lastSavedIsoUtc) && DateTime.TryParse(data.lastSavedIsoUtc, out DateTime parsed))
                    LastSavedDisplay = parsed.ToLocalTime().ToString("HH:mm:ss dd/MM/yyyy");
                else
                    LastSavedDisplay = File.GetLastWriteTime(SavePath).ToString("HH:mm:ss dd/MM/yyyy");

                return data;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Khong the doc file JSON: {ex.Message}");
                return null;
            }
        }

        public static bool TryLoadInto(PlayerProgressState state)
        {
            if (state == null) return false;
            GameSaveData data = Load();
            if (data == null) return false;
            state.ApplyLoadedSaveData(data);
            return true;
        }

        public static bool DeleteCurrentSave()
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
                string tmp = SavePath + ".tmp";
                if (File.Exists(tmp)) File.Delete(tmp);
                string bak = SavePath + ".bak";
                if (File.Exists(bak)) File.Delete(bak);
                LastSavedDisplay = "Chưa lưu";
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Khong the xoa file JSON: {ex.Message}");
                return false;
            }
        }

        public static bool DeleteSave() => DeleteCurrentSave();
    }
}
