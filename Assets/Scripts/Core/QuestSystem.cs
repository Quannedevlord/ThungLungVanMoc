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
    /// He thong Nhiệm Vụ nhe nhang, MAC DINH RONG (0 quest khi bat dau game moi).
    /// Nhiem vu chi xuat hien sau khi goi AcceptQuest(questId) tu NPC, thu/ghi chep hoac su kien game.
    /// Duoc luu/tai cung save_slot0.json.
    /// </summary>
    public sealed class QuestSystem : MonoBehaviour
    {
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

        /// <summary>
        /// Registers quest templates ONLY (does NOT auto-accept any quest!).
        /// NPC dialogue / readable triggers in future steps simply call AcceptQuest(id).
        /// </summary>
        private static void EnsureCatalogRegistered()
        {
            if (_catalog.Count > 0) return;

            _catalog["q_main_sword"] = () => new QuestEntryData
            {
                questId = "q_main_sword",
                title = "Thanh Kiếm Cổ ở Kiếm Tràng",
                category = QuestCategory.MainCombat,
                difficultyStars = 2,
                rewardText = "Mở khóa Kiếm Cổ & Chiến đấu · +80 EXP",
                summary = "Đi về phía Đông Làng Mộc Khê tới Kiếm Tràng và rút thanh Kiếm Cổ khỏi bệ đá.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Tìm đường đến Kiếm Tràng (Map 1B)", 1),
                    new QuestObjectiveData("Rút thanh Kiếm Cổ bằng [E]", 1)
                }
            };

            _catalog["q_main_guardian"] = () => new QuestEntryData
            {
                questId = "q_main_guardian",
                title = "Thức Tỉnh Hộ Vệ Cổ Đền",
                category = QuestCategory.MainCombat,
                difficultyStars = 4,
                rewardText = "Phong ấn Cổng Đền · +200 EXP",
                summary = "Vượt qua Cổng Đền Tha Hóa, kích hoạt Trận Đồ Dịch Chuyển và hạ gục Hộ Vệ Cổ Đền.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Kích hoạt Checkpoint Cổng Đền (Trước Boss)", 1),
                    new QuestObjectiveData("Đánh bại Hộ Vệ Cổ Đền", 1)
                }
            };

            _catalog["q_side_herbs"] = () => new QuestEntryData
            {
                questId = "q_side_herbs",
                title = "Thu Hoạch Thảo Dược Rừng",
                category = QuestCategory.SideGathering,
                difficultyStars = 1,
                rewardText = "+60 EXP · Danh hiệu Người Hái Thuốc",
                summary = "Thu thập thảo dược quanh bìa rừng Kiếm Tràng mang về cho Dược Sư ở làng.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Thu thập lá thuốc ánh lam", 3)
                }
            };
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

        public bool AcceptQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId) || GetQuest(questId) != null) return false;
            EnsureCatalogRegistered();
            if (!_catalog.TryGetValue(questId, out Func<QuestEntryData> factory)) return false;

            QuestEntryData entry = factory();
            if (entry == null) return false;
            _acceptedQuests.Add(entry);
            OnQuestsChanged?.Invoke();
            EscMenuHud.ShowToast($"Đã nhận nhiệm vụ: {entry.title}");
            return true;
        }

        public bool AcceptCustomQuest(QuestEntryData quest)
        {
            if (quest == null || string.IsNullOrEmpty(quest.questId) || GetQuest(quest.questId) != null) return false;
            _acceptedQuests.Add(quest);
            OnQuestsChanged?.Invoke();
            EscMenuHud.ShowToast($"Đã nhận nhiệm vụ: {quest.title}");
            return true;
        }

        public bool AdvanceObjective(string questId, int objectiveIndex, int amount = 1)
        {
            QuestEntryData q = GetQuest(questId);
            if (q == null || q.isCompleted || objectiveIndex < 0 || objectiveIndex >= q.objectives.Count) return false;

            QuestObjectiveData obj = q.objectives[objectiveIndex];
            obj.current = Mathf.Clamp(obj.current + Mathf.Max(1, amount), 0, Mathf.Max(1, obj.required));
            obj.completed = obj.current >= obj.required;

            OnQuestsChanged?.Invoke();
            return true;
        }

        public bool CompleteQuest(string questId)
        {
            QuestEntryData q = GetQuest(questId);
            if (q == null || q.isCompleted) return false;
            q.isCompleted = true;
            for (int i = 0; i < q.objectives.Count; i++)
            {
                q.objectives[i].current = q.objectives[i].required;
                q.objectives[i].completed = true;
            }
            OnQuestsChanged?.Invoke();
            EscMenuHud.ShowToast($"Hoàn thành nhiệm vụ: {q.title}");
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

        /// <summary>
        /// Optional helper to spawn a crisp overhead quest "!" marker using ui_minimap_pin_quest.
        /// </summary>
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
