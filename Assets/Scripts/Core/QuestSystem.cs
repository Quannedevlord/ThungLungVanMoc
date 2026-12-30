using System;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    public enum QuestCategory
    {
        MainCombat = 0,     // Chính / Chiến đấu (ui_quest_icon_main)
        SideGathering = 1   // Phụ / Thu hoạch (ui_quest_icon_side)
    }

    [Serializable]
    public sealed class QuestObjectiveData
    {
        public string description;
        public int current;
        public int required = 1;
        public bool completed;

        public QuestObjectiveData() { }

        public QuestObjectiveData(string desc, int req)
        {
            description = desc;
            current = 0;
            required = Mathf.Max(1, req);
            completed = false;
        }
    }

    [Serializable]
    public sealed class QuestEntryData
    {
        public string questId;
        public string title;
        public QuestCategory category;
        [Range(1, 5)] public int difficultyStars = 1;
        public string rewardText;
        public string summary;
        public bool isCompleted;
        public List<QuestObjectiveData> objectives = new List<QuestObjectiveData>();
    }

    /// <summary>
    /// He thong Nhiem Vu chinh & phu cho Thung Lung Van Moc.
    /// Mac dinh rong khi bat dau game moi; nhiem vu duoc kich hoat khi doi thoai voi NPC
    /// va duoc luu/tai cung save_slot0.json.
    /// </summary>
    public sealed class QuestSystem : MonoBehaviour
    {
        public const string QuestCh1Awakening = "q_ch1_awakening";
        public const string QuestCh1TempleBoss = "q_ch1_temple_boss";
        public const string QuestSideWolfHunt = "q_side_wolf_hunt";
        public const string QuestSideBlightSamples = "q_side_blight_samples";
        public const string QuestCh2HeartOfForest = "q_ch2_heart_of_forest";

        private static QuestSystem _instance;

        public static QuestSystem Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject host = new GameObject("[QuestSystem]");
                    _instance = host.AddComponent<QuestSystem>();
                    DontDestroyOnLoad(host);
                }
                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;

        private readonly List<QuestEntryData> _acceptedQuests = new List<QuestEntryData>();
        private static readonly Dictionary<string, Func<QuestEntryData>> _catalog = new Dictionary<string, Func<QuestEntryData>>(StringComparer.Ordinal);

        public IReadOnlyList<QuestEntryData> AcceptedQuests => _acceptedQuests;
        public event Action OnQuestsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
            _catalog.Clear();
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
            EnsureCatalogRegistered();
        }

        private static void EnsureCatalogRegistered()
        {
            if (_catalog.Count > 0) return;

            // === CHƯƠNG 1: NGÔI LÀNG BỊ LÃNG QUÊN (TUYẾN CHÍNH) ===
            _catalog[QuestCh1Awakening] = () => new QuestEntryData
            {
                questId = QuestCh1Awakening,
                title = "Lời Kêu Cứu Của Mộc Khê",
                category = QuestCategory.MainCombat,
                difficultyStars = 2,
                rewardText = "Mở khóa Kiếm Cổ · +80 EXP",
                summary = "Trưởng làng Elen lo lắng vì chị gái Mira đã mất tích từ khi đi điều tra Sương Rỗng. Hãy sang Kiếm Tràng phía Đông thử rút Thanh Kiếm Cổ gia truyền và tiêu diệt quái tha hóa quanh đó, rồi về gặp Elen.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Đi sang Kiếm Tràng ở phía Đông làng (Map 1B)", 1),
                    new QuestObjectiveData("Rút Thanh Kiếm Cổ khỏi bệ đá bằng [E]", 1),
                    new QuestObjectiveData("Tiêu diệt sinh vật tha hóa quanh Kiếm Tràng", 3),
                    new QuestObjectiveData("Quay về báo tin cho Trưởng làng Elen", 1)
                }
            };

            _catalog[QuestCh1TempleBoss] = () => new QuestEntryData
            {
                questId = QuestCh1TempleBoss,
                title = "Dấu Vết Mira & Đài Thờ Cổ",
                category = QuestCategory.MainCombat,
                difficultyStars = 4,
                rewardText = "Thanh tẩy Đài Thờ Cổ · +220 EXP",
                summary = "Thanh Kiếm Cổ đã cộng hưởng trong tay kẻ vô ma lực. Elen giao phó sứ mệnh lên Cổng Đền phía Bắc tìm dấu vết của Mira, kích hoạt Trận Đồ và đánh bại Thủ Vệ Tha Hóa để thanh tẩy Đài Thờ Cổ.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Tiến lên Cổng Đền Tha Hóa ở phía Bắc (Map 1C)", 1),
                    new QuestObjectiveData("Kiểm tra Túi hành trang rách của Mira", 1),
                    new QuestObjectiveData("Đọc Trang nhật ký đầu tiên của Mira", 1),
                    new QuestObjectiveData("Vào Đấu Trường & đánh bại Boss Thủ Vệ Tha Hóa", 1),
                    new QuestObjectiveData("Quay về báo tin cho Trưởng làng Elen", 1)
                }
            };

            // === NHIỆM VỤ PHỤ CHƯƠNG 1 ===
            _catalog[QuestSideWolfHunt] = () => new QuestEntryData
            {
                questId = QuestSideWolfHunt,
                title = "Truy Quét Sói Tha Hóa",
                category = QuestCategory.SideGathering,
                difficultyStars = 2,
                rewardText = "+100 EXP · Lòng tin Vệ binh",
                summary = "Đội trưởng Vệ binh Garrick cho biết đàn Sói Tha Hóa đang áp sát bìa rừng phía Đông và lối lên Cổng Đền. Hãy hạ gục chúng để bảo vệ dân làng.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Tiêu diệt Sói Tha Hóa tại Kiếm Tràng hoặc Cổng Đền", 4),
                    new QuestObjectiveData("Báo cáo lại cho Đội trưởng Garrick", 1)
                }
            };

            _catalog[QuestSideBlightSamples] = () => new QuestEntryData
            {
                questId = QuestSideBlightSamples,
                title = "Mẫu Tinh Thể Sương Rỗng",
                category = QuestCategory.SideGathering,
                difficultyStars = 2,
                rewardText = "+80 EXP · Dược phẩm nghiên cứu",
                summary = "Dược sư Lyra cần 3 Mẫu Bụi Tha Hóa rơi ra khi đánh bại Slime Rừng và sinh vật nhiễm Sương Rỗng để bào chế thuốc giải cho dân làng.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Thu thập Mẫu Bụi Tha Hóa từ Slime Rừng & quái vật", 3),
                    new QuestObjectiveData("Mang mẫu vật về cho Dược sư Lyra", 1)
                }
            };

            // === CHƯƠNG 2: RỪNG THÌ THẦM (TUYẾN CHÍNH) ===
            _catalog[QuestCh2HeartOfForest] = () => new QuestEntryData
            {
                questId = QuestCh2HeartOfForest,
                title = "Trái Tim Khu Rừng (Heart of the Forest)",
                category = QuestCategory.MainCombat,
                difficultyStars = 4,
                rewardText = "Khôi phục Ấn Rễ · +400 EXP",
                summary = "Thanh Kiếm Cổ rung lên cộng hưởng hướng về sâu trong Rừng Thì Thầm. Hãy thu thập Tinh Thể Nhựa Sống để phá phong ấn rễ cổ, tiến sâu giải cứu Người Gác Rừng, đột phá lõi Cổ Thụ và đánh bại Boss Hộ Vệ Cổ Thụ để khôi phục Ấn Rễ.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Vào Rừng Thì Thầm & thu thập Tinh Thể Nhựa Sống", 2),
                    new QuestObjectiveData("Phá phong ấn rễ cổ mở lối sang Rừng Sâu (Map 2B)", 1),
                    new QuestObjectiveData("Tìm và giải cứu Người Gác Rừng trong Rừng Sâu (Map 2B)", 1),
                    new QuestObjectiveData("Tiến vào Lõi Cổ Thụ Thánh Địa (Map 2C)", 1),
                    new QuestObjectiveData("Hạ Boss Hộ Vệ Cổ Thụ & khôi phục Ấn Rễ (Map 2D)", 1)
                }
            };

            // Legacy compatibility aliases
            _catalog["q_main_sword"] = _catalog[QuestCh1Awakening];
            _catalog["q_main_guardian"] = _catalog[QuestCh1TempleBoss];
            _catalog["q_side_herbs"] = _catalog[QuestSideBlightSamples];
        }

        public static void RegisterQuestTemplate(string questId, Func<QuestEntryData> factory)
        {
            if (string.IsNullOrEmpty(questId) || factory == null) return;
            EnsureCatalogRegistered();
            _catalog[questId] = factory;
        }

        public QuestEntryData GetQuest(string questId)
        {
            for (int i = 0; i < _acceptedQuests.Count; i++)
            {
                if (_acceptedQuests[i].questId == questId) return _acceptedQuests[i];
            }
            return null;
        }

        public bool HasQuest(string questId) => GetQuest(questId) != null;

        public bool IsQuestCompleted(string questId)
        {
            QuestEntryData q = GetQuest(questId);
            return q != null && q.isCompleted;
        }

        public bool IsQuestActive(string questId)
        {
            QuestEntryData q = GetQuest(questId);
            return q != null && !q.isCompleted;
        }

        /// <summary>
        /// True when all objectives EXCEPT the final "turn in to NPC" objective are completed.
        /// </summary>
        public bool IsReadyToTurnIn(string questId)
        {
            QuestEntryData q = GetQuest(questId);
            if (q == null || q.isCompleted || q.objectives == null || q.objectives.Count == 0) return false;
            int checkCount = Mathf.Max(1, q.objectives.Count - 1);
            for (int i = 0; i < checkCount; i++)
            {
                if (!q.objectives[i].completed) return false;
            }
            return true;
        }

        public QuestEntryData GetPrimaryTrackedQuest()
        {
            // Priority 1: Active Main quest
            for (int i = 0; i < _acceptedQuests.Count; i++)
            {
                QuestEntryData q = _acceptedQuests[i];
                if (q != null && !q.isCompleted && q.category == QuestCategory.MainCombat) return q;
            }
            // Priority 2: Any active Side quest
            for (int i = 0; i < _acceptedQuests.Count; i++)
            {
                QuestEntryData q = _acceptedQuests[i];
                if (q != null && !q.isCompleted) return q;
            }
            return null;
        }

        public bool AcceptQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId) || GetQuest(questId) != null) return false;
            EnsureCatalogRegistered();
            if (!_catalog.TryGetValue(questId, out Func<QuestEntryData> factory)) return false;

            QuestEntryData entry = factory();
            if (entry == null) return false;
            _acceptedQuests.Add(entry);
            OnQuestsChanged?.Invoke();
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Skill_Equip);
            EscMenuHud.ShowToast($"Đã nhận nhiệm vụ: {entry.title}", 2.4f);
            return true;
        }

        public bool AcceptCustomQuest(QuestEntryData quest)
        {
            if (quest == null || string.IsNullOrEmpty(quest.questId) || GetQuest(quest.questId) != null) return false;
            _acceptedQuests.Add(quest);
            OnQuestsChanged?.Invoke();
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Skill_Equip);
            EscMenuHud.ShowToast($"Đã nhận nhiệm vụ: {quest.title}", 2.4f);
            return true;
        }

        public bool AdvanceObjective(string questId, int objectiveIndex, int amount = 1)
        {
            QuestEntryData q = GetQuest(questId);
            if (q == null || q.isCompleted || objectiveIndex < 0 || objectiveIndex >= q.objectives.Count) return false;

            QuestObjectiveData obj = q.objectives[objectiveIndex];
            int prev = obj.current;
            obj.current = Mathf.Clamp(obj.current + Mathf.Max(1, amount), 0, Mathf.Max(1, obj.required));
            obj.completed = obj.current >= obj.required;

            if (obj.current == prev) return false;
            OnQuestsChanged?.Invoke();
            return true;
        }

        public bool SetObjectiveProgress(string questId, int objectiveIndex, int value)
        {
            QuestEntryData q = GetQuest(questId);
            if (q == null || q.isCompleted || objectiveIndex < 0 || objectiveIndex >= q.objectives.Count) return false;

            QuestObjectiveData obj = q.objectives[objectiveIndex];
            int req = Mathf.Max(1, obj.required);
            int clamped = Mathf.Clamp(value, 0, req);
            bool done = clamped >= req;
            if (obj.current == clamped && obj.completed == done) return false;

            obj.current = clamped;
            obj.completed = done;
            OnQuestsChanged?.Invoke();
            return true;
        }

        public bool SetObjectiveCompleted(string questId, int objectiveIndex)
        {
            QuestEntryData q = GetQuest(questId);
            if (q == null || q.isCompleted || objectiveIndex < 0 || objectiveIndex >= q.objectives.Count) return false;

            QuestObjectiveData obj = q.objectives[objectiveIndex];
            if (obj.completed && obj.current >= obj.required) return false;

            obj.current = Mathf.Max(1, obj.required);
            obj.completed = true;
            OnQuestsChanged?.Invoke();
            return true;
        }

        public bool CompleteQuest(string questId)
        {
            return CompleteQuestWithExp(questId, 0);
        }

        public bool CompleteQuestWithExp(string questId, int expReward)
        {
            QuestEntryData q = GetQuest(questId);
            if (q == null || q.isCompleted) return false;
            q.isCompleted = true;
            for (int i = 0; i < q.objectives.Count; i++)
            {
                q.objectives[i].current = q.objectives[i].required;
                q.objectives[i].completed = true;
            }
            if (expReward > 0)
            {
                PlayerProgressState.Instance.AddExp(expReward);
            }
            OnQuestsChanged?.Invoke();
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Skill_Upgrade);
            string bonus = expReward > 0 ? $" (+{expReward} EXP)" : string.Empty;
            EscMenuHud.ShowToast($"Hoàn thành: {q.title}{bonus}", 2.8f);
            return true;
        }

        public List<QuestEntryData> ExportQuests()
        {
            return new List<QuestEntryData>(_acceptedQuests);
        }

        public void LoadQuests(List<QuestEntryData> loaded)
        {
            _acceptedQuests.Clear();
            if (loaded != null)
            {
                for (int i = 0; i < loaded.Count; i++)
                {
                    if (loaded[i] != null && !string.IsNullOrEmpty(loaded[i].questId))
                    {
                        if (loaded[i].objectives == null) loaded[i].objectives = new List<QuestObjectiveData>();
                        _acceptedQuests.Add(loaded[i]);
                    }
                }
            }
            OnQuestsChanged?.Invoke();
        }

        public void ClearAllQuests()
        {
            _acceptedQuests.Clear();
            OnQuestsChanged?.Invoke();
        }

        public static GameObject AttachOverheadQuestMarker(Transform target, Vector3 localOffset)
        {
            if (target == null) return null;
            UiThemeConfig theme = UiThemeConfig.LoadOptional();
            if (theme == null || theme.ui_minimap_pin_quest == null) return null;

            GameObject go = new GameObject("Overhead_QuestMarker");
            go.transform.SetParent(target, false);
            go.transform.localPosition = localOffset;
            go.transform.localScale = Vector3.one * 0.055f;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = theme.ui_minimap_pin_quest;
            sr.sortingLayerName = "Props_High";
            sr.sortingOrder = 10;
            return go;
        }
    }
}
