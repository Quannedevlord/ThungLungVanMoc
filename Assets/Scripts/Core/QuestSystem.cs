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
        public const string QuestCh1TempleSeals = "q_ch1_temple_seals";
        public const string QuestCh1TempleBoss = "q_ch1_temple_boss";
        public const string QuestSideWolfHunt = "q_side_wolf_hunt";
        public const string QuestSideBlightSamples = "q_side_blight_samples";
        public const string QuestSideAncientEchoes = "q_side_ancient_echoes";
        public const string QuestSideAltarAnomaly = "q_side_altar_anomaly";
        public const string QuestCh2HeartOfForest = "q_ch2_heart_of_forest";
        public const string QuestCh2SideMerchantHerbs = "q_ch2_side_merchant_herbs";
        public const string QuestCh2SidePurgeWoods = "q_ch2_side_purge_woods";
        public const string QuestCh2SideForgeLegacy = "q_ch2_side_forge_legacy";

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
        private string _trackedQuestId = string.Empty;
        private bool _trackedQuestManuallyPinned;

        public IReadOnlyList<QuestEntryData> AcceptedQuests => _acceptedQuests;
        public bool IsTrackedManuallyPinned => _trackedQuestManuallyPinned;
        public string TrackedQuestId
        {
            get
            {
                NormalizeTrackedQuest();
                return _trackedQuestId;
            }
        }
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
                    new QuestObjectiveData("Đi sang Kiếm Tràng ở phía Đông làng", 1),
                    new QuestObjectiveData("Rút Thanh Kiếm Cổ khỏi bệ đá bằng [E]", 1),
                    new QuestObjectiveData("Tiêu diệt sinh vật tha hóa quanh Kiếm Tràng", 3),
                    new QuestObjectiveData("Quay về báo tin cho Trưởng làng Elen", 1)
                }
            };

            _catalog[QuestCh1TempleSeals] = () => new QuestEntryData
            {
                questId = QuestCh1TempleSeals,
                title = "Phá Vỡ 4 Ấn Tinh Thể",
                category = QuestCategory.MainCombat,
                difficultyStars = 4,
                rewardText = "Mở Trận Đồ Hộ Vệ · +420 EXP",
                summary = "Nhật ký của Mira tiết lộ nguồn sống của thung lũng đang cạn kiệt sâu trong Rừng Thì Thầm. Hãy phá vỡ 4 Ấn Tinh Thể quanh hai hồ xanh và rừng phía Bắc để đánh thức Trận Đồ trung tâm và khiêu chiến Hộ Vệ Cổ Điện.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Tìm dấu vết của Mira tại Cổng Đền Cổ", 1),
                    new QuestObjectiveData("Phá vỡ 4 Ấn Tinh Thể quanh Cổng Đền", 4),
                    new QuestObjectiveData("Bước vào Trận Đồ & hạ Hộ Vệ Cổ Điện", 1)
                }
            };

            _catalog[QuestCh1TempleBoss] = () => new QuestEntryData
            {
                questId = QuestCh1TempleBoss,
                title = "Dấu Vết Mira & Đài Thờ Cổ",
                category = QuestCategory.MainCombat,
                difficultyStars = 4,
                rewardText = "Mở Cổng Rừng Thì Thầm · +220 EXP",
                summary = "Thanh Kiếm Cổ đã cộng hưởng trong tay kẻ vô ma lực. Elen giao phó sứ mệnh lên Cổng Đền phía Bắc tìm dấu vết của Mira, phá vỡ phong ấn, đánh bại Hộ Vệ Cổ Điện và mở lối sang Rừng Thì Thầm.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Tiến vào Cổng Đền Thờ phía Bắc", 1),
                    new QuestObjectiveData("Kiểm tra Túi hành trang rách của Mira", 1),
                    new QuestObjectiveData("Đọc Trang nhật ký đầu tiên của Mira", 1),
                    new QuestObjectiveData("Vào Trận Đồ & đánh bại Hộ Vệ Cổ Điện", 1),
                    new QuestObjectiveData("Bước qua Cổng Rừng Thì Thầm (Chương 2)", 1)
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

            _catalog[QuestSideAncientEchoes] = () => new QuestEntryData
            {
                questId = QuestSideAncientEchoes,
                title = "Dư Âm Cổ Văn",
                category = QuestCategory.SideGathering,
                difficultyStars = 2,
                rewardText = "+120 Vàng · +120 EXP · 1 Thuốc Hộ Thể",
                summary = "Trinh sát Sylvi muốn thu thập ít nhất 2 trong 4 Cổ Văn ghi chép lịch sử thung lũng nằm trong các rương ẩn quanh Mộc Khê, Kiếm Tràng và Cổng Đền.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Tìm 2 Cổ Văn ẩn rải khắp Chương 1 (Túi Đồ → [Đọc])", 2),
                    new QuestObjectiveData("Quay lại báo cho Trinh sát Sylvi", 1)
                }
            };

            _catalog[QuestSideAltarAnomaly] = () => new QuestEntryData
            {
                questId = QuestSideAltarAnomaly,
                title = "Dấu Hiệu Lạ Ở Đài Kiếm",
                category = QuestCategory.SideGathering,
                difficultyStars = 3,
                rewardText = "+150 Vàng · +180 EXP · 1 Thuốc Hộ Thể",
                summary = "Trinh sát Sylvi phát hiện màn sương tím dị thường và dấu móng vuốt sắc lạnh bò trở lại quanh Đài Kiếm (Rừng Kiếm) sau khi Aren rút Kiếm Cổ. Hãy tới Đài Kiếm điều tra ngay!",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Kiểm tra dấu hiệu lạ quanh Đài Kiếm (Rừng Kiếm)", 1),
                    new QuestObjectiveData("Hạ gục Chiến Lang Hắc Sương", 1),
                    new QuestObjectiveData("Quay lại báo cho Trinh sát Sylvi", 1)
                }
            };

            // === CHƯƠNG 2: RỪNG THÌ THẦM (TUYẾN CHÍNH) ===
            _catalog[QuestCh2HeartOfForest] = () => new QuestEntryData
            {
                questId = QuestCh2HeartOfForest,
                title = "Trái Tim Khu Rừng (Heart of the Forest)",
                category = QuestCategory.MainCombat,
                difficultyStars = 4,
                rewardText = "Khôi phục Ấn Rễ · Trái Tim Cổ Thụ · +400 EXP",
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

            // === NHIỆM VỤ PHỤ CHƯƠNG 2 (LÃO DU THƯƠNG MỘC HIÊN) ===
            _catalog[QuestCh2SideMerchantHerbs] = () => new QuestEntryData
            {
                questId = QuestCh2SideMerchantHerbs,
                title = "Dược Liệu Của Lão Du Thương",
                category = QuestCategory.SideGathering,
                difficultyStars = 2,
                rewardText = "+200 Vàng · +180 EXP · 2 Thuốc Giải Độc · 1 Hổ Phách",
                summary = "Lão Du Thương Mộc Hiên dựng trại cạnh cửa Rừng Thì Thầm cần Gai Độc Rừng Sâu và Bào Tử Sương Rỗng từ quái vật Chương 2 để nấu mẻ Thuốc Giải Độc Nhựa Sống mới.",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Thu thập Gai Độc Rừng Sâu từ Kẻ Rình Rập Bụi Gai", 3),
                    new QuestObjectiveData("Thu thập Bào Tử Sương Rỗng từ U Linh Bào Tử", 3),
                    new QuestObjectiveData("Quay lại gặp Lão Du Thương Mộc Hiên (Map 2A / 2C)", 1)
                }
            };

            _catalog[QuestCh2SidePurgeWoods] = () => new QuestEntryData
            {
                questId = QuestCh2SidePurgeWoods,
                title = "Thanh Trừng Sương Rỗng Rừng Sâu",
                category = QuestCategory.SideGathering,
                difficultyStars = 3,
                rewardText = "+260 Vàng · +240 EXP · 1 Linh Dược Kháng Độc & Lửa",
                summary = "Đám sinh vật nhiễm Sương Rỗng và 3 Rễ Neo ở Rừng Sâu đang chặn đường vận chuyển dược phẩm của Lão Du Thương. Hãy quét sạch quái vật Rừng Thì Thầm và chặt đứt 3 Rễ Neo ở Map 2B!",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Tiêu diệt sinh vật tha hóa trong Rừng Thì Thầm", 6),
                    new QuestObjectiveData("Chặt đứt 3 Rễ Neo Sương Rỗng tại Rừng Sâu (Map 2B)", 3),
                    new QuestObjectiveData("Báo tin cho Lão Du Thương Mộc Hiên", 1)
                }
            };

            _catalog[QuestCh2SideForgeLegacy] = () => new QuestEntryData
            {
                questId = QuestCh2SideForgeLegacy,
                title = "Lưỡi Kiếm Mộc Linh",
                category = QuestCategory.SideGathering,
                difficultyStars = 3,
                rewardText = "+220 Vàng · +200 EXP · 1 Hổ Phách Nhựa Sống",
                summary = "Lão Du Thương Mộc Hiên mang theo chiếc đe lưu động có thể tôi luyện Kiếm Cổ lên bậc +3/+4 và chế tác Phụ Kiện Kháng Độc/Lửa từ nguyên liệu Chương 2. Hãy rèn 1 trang bị hoặc nâng kiếm thử sức mạnh mới!",
                objectives = new List<QuestObjectiveData>
                {
                    new QuestObjectiveData("Nâng Kiếm Cổ lên +3 trở lên hoặc chế tạo 1 Phụ Kiện Kháng Chương 2", 1),
                    new QuestObjectiveData("Trò chuyện với Lão Du Thương Mộc Hiên nhận thưởng", 1)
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

        public void NormalizeTrackedQuest()
        {
            // Honor explicit player manual pin as long as the pinned quest is still active
            if (_trackedQuestManuallyPinned && !string.IsNullOrEmpty(_trackedQuestId))
            {
                QuestEntryData pinned = GetQuest(_trackedQuestId);
                if (pinned != null && !pinned.isCompleted) return;
                _trackedQuestManuallyPinned = false;
            }

            // Auto-tracking (not manually pinned): ALWAYS prefer active Main Quest over Side Quest
            string fallback = string.Empty;
            for (int i = 0; i < _acceptedQuests.Count; i++)
            {
                QuestEntryData q = _acceptedQuests[i];
                if (q != null && !q.isCompleted && q.category == QuestCategory.MainCombat)
                {
                    fallback = q.questId;
                    break;
                }
            }
            if (string.IsNullOrEmpty(fallback))
            {
                for (int i = 0; i < _acceptedQuests.Count; i++)
                {
                    QuestEntryData q = _acceptedQuests[i];
                    if (q != null && !q.isCompleted)
                    {
                        fallback = q.questId;
                        break;
                    }
                }
            }
            _trackedQuestId = fallback;
        }

        public bool SetTrackedQuest(string questId, bool playSfx = true)
        {
            if (string.IsNullOrEmpty(questId)) return false;
            QuestEntryData q = GetQuest(questId);
            if (q == null || q.isCompleted) return false;
            bool changed = _trackedQuestId != questId || !_trackedQuestManuallyPinned;

            _trackedQuestId = questId;
            _trackedQuestManuallyPinned = true;
            if (changed && playSfx) GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
            OnQuestsChanged?.Invoke();
            return true;
        }

        public QuestEntryData GetPrimaryTrackedQuest()
        {
            NormalizeTrackedQuest();
            return string.IsNullOrEmpty(_trackedQuestId) ? null : GetQuest(_trackedQuestId);
        }

        public List<QuestEntryData> GetSortedQuests(out int completedDividerIndex)
        {
            NormalizeTrackedQuest();
            List<QuestEntryData> result = new List<QuestEntryData>(_acceptedQuests.Count);
            List<QuestEntryData> activeMain = new List<QuestEntryData>();
            List<QuestEntryData> activeSide = new List<QuestEntryData>();
            List<QuestEntryData> completed = new List<QuestEntryData>();

            QuestEntryData pinned = null;
            for (int i = 0; i < _acceptedQuests.Count; i++)
            {
                QuestEntryData q = _acceptedQuests[i];
                if (q == null) continue;
                if (q.isCompleted)
                {
                    completed.Add(q);
                }
                else if (q.questId == _trackedQuestId)
                {
                    pinned = q;
                }
                else if (q.category == QuestCategory.MainCombat)
                {
                    activeMain.Add(q);
                }
                else
                {
                    activeSide.Add(q);
                }
            }

            if (pinned != null) result.Add(pinned);
            result.AddRange(activeMain);
            result.AddRange(activeSide);

            completedDividerIndex = (result.Count > 0 && completed.Count > 0) ? result.Count : -1;
            result.AddRange(completed);
            return result;
        }

        public bool AcceptQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId) || GetQuest(questId) != null) return false;
            EnsureCatalogRegistered();
            if (!_catalog.TryGetValue(questId, out Func<QuestEntryData> factory)) return false;

            QuestEntryData entry = factory();
            if (entry == null) return false;
            _acceptedQuests.Add(entry);
            NormalizeTrackedQuest();
            OnQuestsChanged?.Invoke();
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Skill_Equip);
            EscMenuHud.ShowToast($"Đã nhận nhiệm vụ: {entry.title}", 2.4f);
            return true;
        }

        public bool AcceptCustomQuest(QuestEntryData quest)
        {
            if (quest == null || string.IsNullOrEmpty(quest.questId) || GetQuest(quest.questId) != null) return false;
            _acceptedQuests.Add(quest);
            NormalizeTrackedQuest();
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
            NormalizeTrackedQuest();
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

        public void LoadQuests(List<QuestEntryData> loaded, string savedTrackedId = "", bool savedManuallyPinned = false)
        {
            EnsureCatalogRegistered();
            _acceptedQuests.Clear();
            bool hasAltarAnomaly = false;
            if (loaded != null)
            {
                for (int i = 0; i < loaded.Count; i++)
                {
                    if (loaded[i] != null && loaded[i].questId == QuestSideAltarAnomaly)
                    {
                        hasAltarAnomaly = true;
                        break;
                    }
                }
                for (int i = 0; i < loaded.Count; i++)
                {
                    QuestEntryData entry = loaded[i];
                    if (entry == null || string.IsNullOrEmpty(entry.questId)) continue;
                    if (entry.objectives == null) entry.objectives = new List<QuestObjectiveData>();

                    // Backwards-compatible migration:
                    // - Completed legacy q_side_ancient_echoes stays archived cleanly (Sylvi still offers q_side_altar_anomaly).
                    // - Active incomplete q_side_ancient_echoes migrates smoothly into q_side_altar_anomaly!
                    if (entry.questId == QuestSideAncientEchoes && !entry.isCompleted && !hasAltarAnomaly &&
                        _catalog.TryGetValue(QuestSideAltarAnomaly, out Func<QuestEntryData> altarFactory))
                    {
                        _acceptedQuests.Add(altarFactory());
                        hasAltarAnomaly = true;
                        if (savedTrackedId == QuestSideAncientEchoes) savedTrackedId = QuestSideAltarAnomaly;
                        continue;
                    }
                    _acceptedQuests.Add(entry);
                }
            }
            _trackedQuestId = savedTrackedId ?? string.Empty;
            _trackedQuestManuallyPinned = savedManuallyPinned;
            NormalizeTrackedQuest();
            OnQuestsChanged?.Invoke();
        }

        public void ClearAllQuests()
        {
            _acceptedQuests.Clear();
            _trackedQuestId = string.Empty;
            _trackedQuestManuallyPinned = false;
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
