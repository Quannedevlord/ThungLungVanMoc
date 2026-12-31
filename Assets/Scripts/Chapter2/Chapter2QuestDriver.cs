using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Auto-bootstrapped Chapter 2 ("Rừng Thì Thầm") story &amp; quest progression driver.
    /// Tracks Main Quest "Trái Tim Khu Rừng (Heart of the Forest)" across Map 2A -> 2B -> 2C -> 2D
    /// and retroactively syncs persisted crystal, seal gate, and story-flag progress on scene load or save load.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Chapter2QuestDriver : MonoBehaviour
    {
        private static Chapter2QuestDriver _instance;
        private bool _isSyncing;

        public static Chapter2QuestDriver Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject host = new GameObject("[Chapter2QuestDriver]");
                    _instance = host.AddComponent<Chapter2QuestDriver>();
                    DontDestroyOnLoad(host);
                }
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            _ = Instance;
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
            QuestSystem.Instance.OnQuestsChanged += HandleQuestsChanged;
            PlayerProgressState.Instance.OnInventoryChanged += HandleStatsOrInventoryChanged;
            PlayerProgressState.Instance.OnStatsChanged += HandleStatsOrInventoryChanged;
            SyncRetroactiveProgress();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (QuestSystem.HasInstance)
                QuestSystem.Instance.OnQuestsChanged -= HandleQuestsChanged;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnInventoryChanged -= HandleStatsOrInventoryChanged;
                PlayerProgressState.Instance.OnStatsChanged -= HandleStatsOrInventoryChanged;
            }
        }

        private void HandleStatsOrInventoryChanged()
        {
            SyncRetroactiveProgress();
        }

        public static void NotifyChapter2EnemyDefeated(string enemyName)
        {
            if (!Application.isPlaying || !QuestSystem.HasInstance) return;
            QuestSystem qs = QuestSystem.Instance;
            if (qs.IsQuestActive(QuestSystem.QuestCh2SidePurgeWoods))
            {
                qs.AdvanceObjective(QuestSystem.QuestCh2SidePurgeWoods, 0, 1);
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            string sn = scene.name;
            if (string.Equals(sn, Chapter2Constants.SceneMap2C, System.StringComparison.OrdinalIgnoreCase))
            {
                NotifyEnteredRootSanctuary();
            }
            SyncRetroactiveProgress();
        }

        private void HandleQuestsChanged()
        {
            SyncRetroactiveProgress();
        }

        public static void ActivateHeartOfForestQuest()
        {
            if (!Application.isPlaying) return;
            Chapter2QuestDriver driver = Instance;
            QuestSystem qs = QuestSystem.Instance;
            if (!qs.HasQuest(QuestSystem.QuestCh2HeartOfForest))
            {
                qs.AcceptQuest(QuestSystem.QuestCh2HeartOfForest);
            }
            driver.SyncRetroactiveProgress();
        }

        public static void NotifyCrystalCollected(string crystalId)
        {
            if (!Application.isPlaying) return;
            Chapter2QuestDriver driver = Instance;
            QuestSystem qs = QuestSystem.Instance;
            if (!qs.HasQuest(QuestSystem.QuestCh2HeartOfForest))
            {
                qs.AcceptQuest(QuestSystem.QuestCh2HeartOfForest);
            }

            driver.SyncRetroactiveProgress();

            int count = PlayerProgressState.Instance.CountCollectedCrystals(Chapter2Constants.CrystalPrefix2A);
            int req = Chapter2Constants.RequiredCrystals2A;
            if (count >= req)
            {
                EscMenuHud.ShowToast($"Đã thu thập đủ {count}/{req} Tinh Thể Nhựa Sống! Phong ấn rễ cổ phía Bắc đang cộng hưởng.", 3.2f);
            }
            else
            {
                EscMenuHud.ShowToast($"Đã thu thập Tinh Thể Nhựa Sống ({count}/{req}).", 2.4f);
            }
        }

        public static void NotifySealGateOpened(string gateId)
        {
            if (!Application.isPlaying) return;
            Chapter2QuestDriver driver = Instance;
            QuestSystem qs = QuestSystem.Instance;
            if (!qs.HasQuest(QuestSystem.QuestCh2HeartOfForest))
            {
                qs.AcceptQuest(QuestSystem.QuestCh2HeartOfForest);
            }

            if (string.Equals(gateId, Chapter2Constants.SealGate2ATo2B, System.StringComparison.Ordinal))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 0);
                qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 1);
                EscMenuHud.ShowToast("Phong ấn rễ cổ đã tan vỡ! Lối sang Rừng Sâu (Map 2B) đã mở.", 3.2f);
            }
            else if (string.Equals(gateId, Chapter2Constants.SealGate2BTo2C, System.StringComparison.Ordinal))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 2);
                EscMenuHud.ShowToast("Rễ cổ mở lối phía Bắc! Tiến vào Đường Vào Lõi Cổ Thụ (Map 2C).", 3.2f);
            }
            driver.SyncRetroactiveProgress();
        }

        public static int CountSeveredAnchors2B()
        {
            if (!PlayerProgressState.HasInstance) return 0;
            PlayerProgressState stats = PlayerProgressState.Instance;
            int count = 0;
            if (stats.HasStoryFlag(Chapter2Constants.Anchor2BWest)) count++;
            if (stats.HasStoryFlag(Chapter2Constants.Anchor2BEast)) count++;
            if (stats.HasStoryFlag(Chapter2Constants.Anchor2BNorth)) count++;
            return count;
        }

        public static void NotifyAnchorRootSevered(string anchorFlag)
        {
            if (!Application.isPlaying) return;
            Chapter2QuestDriver driver = Instance;
            QuestSystem qs = QuestSystem.Instance;
            if (!qs.HasQuest(QuestSystem.QuestCh2HeartOfForest))
            {
                qs.AcceptQuest(QuestSystem.QuestCh2HeartOfForest);
            }

            PlayerProgressState.Instance.MarkStoryFlag(anchorFlag);
            int count = CountSeveredAnchors2B();
            int req = Chapter2Constants.RequiredAnchors2B;
            if (count >= req)
            {
                EscMenuHud.ShowToast($"Cả {count}/{req} Rễ Neo Sương Rỗng đã đứt! Hãy về Thánh Đàn [E] phá Kén cứu Người Gác Rừng!", 3.6f);
            }
            else
            {
                EscMenuHud.ShowToast($"Đã chặt đứt Rễ Neo Sương Rỗng ({count}/{req}). Kén Sương đang suy yếu!", 2.8f);
            }
            driver.SyncRetroactiveProgress();
        }

        public static void NotifyRangerRescued()
        {
            if (!Application.isPlaying) return;
            Chapter2QuestDriver driver = Instance;
            PlayerProgressState.Instance.MarkStoryFlag(Chapter2Constants.StoryFlagRangerRescued2B);
            QuestSystem qs = QuestSystem.Instance;
            if (!qs.HasQuest(QuestSystem.QuestCh2HeartOfForest))
            {
                qs.AcceptQuest(QuestSystem.QuestCh2HeartOfForest);
            }
            if (qs.IsQuestActive(QuestSystem.QuestCh2HeartOfForest))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 0);
                qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 1);
                qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 2);
                EscMenuHud.ShowToast("Đã giải cứu Người Gác Rừng! Lối sang Đường Vào Lõi Cổ Thụ (Map 2C) đã mở.", 3.2f);
            }
            ForestSealGate.NotifyCrystalProgressChanged();
            driver.SyncRetroactiveProgress();
        }

        public static void NotifyEnteredRootSanctuary()
        {
            if (!Application.isPlaying) return;
            PlayerProgressState.Instance.MarkStoryFlag(Chapter2Constants.StoryFlagEnteredSanctuary2C);
            QuestSystem qs = QuestSystem.Instance;
            if (qs.IsQuestActive(QuestSystem.QuestCh2HeartOfForest))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 3);
            }
        }

        public static void NotifyAncientTreeRestored()
        {
            if (!Application.isPlaying) return;
            PlayerProgressState stats = PlayerProgressState.Instance;
            bool firstTimeRestore = !stats.IsBossDefeated(Chapter2Constants.Map2DBossId);
            stats.MarkBossDefeated(Chapter2Constants.Map2DBossId);
            stats.MarkStoryFlag(Chapter2Constants.StoryFlagRootSealRestored2D);
            stats.MarkStoryFlag(Chapter2Constants.StoryFlagWoodResonanceUnlocked);

            QuestSystem qs = QuestSystem.Instance;
            if (!qs.HasQuest(QuestSystem.QuestCh2HeartOfForest))
            {
                qs.AcceptQuest(QuestSystem.QuestCh2HeartOfForest);
            }
            if (qs.IsQuestActive(QuestSystem.QuestCh2HeartOfForest))
            {
                for (int i = 0; i < 5; i++)
                    qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, i);
                qs.CompleteQuestWithExp(QuestSystem.QuestCh2HeartOfForest, Chapter2Constants.Map2DBossExpReward);
            }
            else if (firstTimeRestore)
            {
                stats.AddExp(Chapter2Constants.Map2DBossExpReward);
            }
            stats.RestoreFull();
        }

        public void SyncRetroactiveProgress()
        {
            if (_isSyncing || !QuestSystem.HasInstance) return;
            _isSyncing = true;
            try
            {
                QuestSystem qs = QuestSystem.Instance;
                PlayerProgressState stats = PlayerProgressState.HasInstance ? PlayerProgressState.Instance : null;
                if (stats == null) return;

                if (qs.IsQuestActive(QuestSystem.QuestCh2HeartOfForest))
                {
                    int crystals2A = stats.CountCollectedCrystals(Chapter2Constants.CrystalPrefix2A);
                    if (crystals2A > 0)
                    {
                        qs.SetObjectiveProgress(QuestSystem.QuestCh2HeartOfForest, 0, crystals2A);
                    }

                    if (stats.IsSealGateOpened(Chapter2Constants.SealGate2ATo2B))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 0);
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 1);
                    }

                    if (stats.HasStoryFlag(Chapter2Constants.StoryFlagRangerRescued2B))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 2);
                    }

                    string activeScene = SceneManager.GetActiveScene().name;
                    if (stats.HasStoryFlag(Chapter2Constants.StoryFlagEnteredSanctuary2C) ||
                        string.Equals(activeScene, Chapter2Constants.SceneMap2C, System.StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(activeScene, Chapter2Constants.SceneMap2D, System.StringComparison.OrdinalIgnoreCase))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 3);
                    }

                    if (stats.IsBossDefeated(Chapter2Constants.Map2DBossId))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh2HeartOfForest, 4);
                    }
                }

                // Chapter 2 Side Quest #1: Dược Liệu Của Lão Du Thương (3x mat_bramble_thorn + 3x mat_void_spore)
                if (qs.IsQuestActive(QuestSystem.QuestCh2SideMerchantHerbs))
                {
                    qs.SetObjectiveProgress(QuestSystem.QuestCh2SideMerchantHerbs, 0, stats.GetItemCount("mat_bramble_thorn"));
                    qs.SetObjectiveProgress(QuestSystem.QuestCh2SideMerchantHerbs, 1, stats.GetItemCount("mat_void_spore"));
                }

                // Chapter 2 Side Quest #2: Thanh Trừng Sương Rỗng Rừng Sâu (6 Ch2 monsters + 3 Void Anchor Roots in 2B)
                if (qs.IsQuestActive(QuestSystem.QuestCh2SidePurgeWoods))
                {
                    int anchors = CountSeveredAnchors2B();
                    if (anchors > 0) qs.SetObjectiveProgress(QuestSystem.QuestCh2SidePurgeWoods, 1, anchors);
                }

                // Chapter 2 Side Quest #3: Lưỡi Kiếm Mộc Linh (Sword >= +3 OR crafted/owned any Ch2 Immunity Accessory)
                if (qs.IsQuestActive(QuestSystem.QuestCh2SideForgeLegacy))
                {
                    bool hasCh2Upgrade = stats.AncientSwordLevel >= 3
                        || stats.GetItemCount("acc_antidote_talisman") > 0
                        || stats.GetItemCount("acc_ember_ward_ring") > 0
                        || stats.GetItemCount("acc_ancient_tree_amulet") > 0;
                    if (hasCh2Upgrade)
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh2SideForgeLegacy, 0);
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }
    }
}
