using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Auto-bootstrapped Chapter 1 story &amp; quest progression driver:
    /// - Tracks scene arrivals (Map 1B Sword Glade, Map 1C Temple Gate), Sword acquisition,
    ///   Mira's clues (backpack &amp; journal), enemy slays, and Boss Guardian defeat.
    /// - Retroactively syncs progress if Aren already completed a step earlier (prevents soft-locks!).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Chapter1QuestDriver : MonoBehaviour
    {
        public const string ClueMiraBackpack = "mira_backpack";
        public const string ClueMiraJournal = "mira_journal";

        private static Chapter1QuestDriver _instance;
        private bool _isSyncing;
        private bool _backpackInspectedSession;
        private bool _journalInspectedSession;

        public static Chapter1QuestDriver Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("[Chapter1QuestDriver]");
                    _instance = go.AddComponent<Chapter1QuestDriver>();
                    DontDestroyOnLoad(go);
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
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired -= HandleSwordAcquired;
                PlayerProgressState.Instance.OnSwordAcquired += HandleSwordAcquired;
                PlayerProgressState.Instance.OnStatsChanged -= HandleStatsChanged;
                PlayerProgressState.Instance.OnStatsChanged += HandleStatsChanged;
            }
            SyncRetroactiveProgress();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (QuestSystem.HasInstance) QuestSystem.Instance.OnQuestsChanged -= HandleQuestsChanged;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired -= HandleSwordAcquired;
                PlayerProgressState.Instance.OnStatsChanged -= HandleStatsChanged;
            }
        }

        private void HandleStatsChanged()
        {
            SyncRetroactiveProgress();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired -= HandleSwordAcquired;
                PlayerProgressState.Instance.OnSwordAcquired += HandleSwordAcquired;
            }

            string sn = scene.name;
            QuestSystem qs = QuestSystem.Instance;

            if (string.Equals(sn, "Map1B_SwordGlade", System.StringComparison.OrdinalIgnoreCase))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1Awakening, 0);
            }
            else if (string.Equals(sn, "Map1C_TempleGate", System.StringComparison.OrdinalIgnoreCase))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 0);
            }

            SyncRetroactiveProgress();
        }

        private void HandleQuestsChanged()
        {
            SyncRetroactiveProgress();
        }

        private void HandleSwordAcquired()
        {
            QuestSystem qs = QuestSystem.Instance;
            if (qs.IsQuestActive(QuestSystem.QuestCh1Awakening))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1Awakening, 0);
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1Awakening, 1);
            }
        }

        public void SyncRetroactiveProgress()
        {
            if (_isSyncing || !QuestSystem.HasInstance) return;
            _isSyncing = true;
            try
            {
                QuestSystem qs = QuestSystem.Instance;
                PlayerProgressState stats = PlayerProgressState.HasInstance ? PlayerProgressState.Instance : null;
                string activeScene = SceneManager.GetActiveScene().name;

                if (qs.IsQuestActive(QuestSystem.QuestCh1Awakening))
                {
                    if (string.Equals(activeScene, "Map1B_SwordGlade", System.StringComparison.OrdinalIgnoreCase) ||
                        (stats != null && stats.HasSword))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh1Awakening, 0);
                    }
                    if (stats != null && stats.HasSword)
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh1Awakening, 1);
                    }
                    if (stats != null && (stats.Map1BCleared || stats.DefeatedMonsters >= 3))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh1Awakening, 2);
                    }
                }

                if (stats != null && stats.BossMap1DDefeated)
                {
                    if (qs.IsQuestActive(QuestSystem.QuestCh1TempleSeals))
                    {
                        qs.CompleteQuest(QuestSystem.QuestCh1TempleSeals);
                    }
                    if (!qs.HasQuest(QuestSystem.QuestCh1TempleBoss))
                    {
                        qs.AcceptQuest(QuestSystem.QuestCh1TempleBoss);
                    }
                }

                if (qs.IsQuestActive(QuestSystem.QuestCh1TempleBoss))
                {
                    if (string.Equals(activeScene, "Map1C_TempleGate", System.StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(activeScene, "Map1D_BossArena", System.StringComparison.OrdinalIgnoreCase))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 0);
                    }
                    if (_backpackInspectedSession || (stats != null && stats.Map1CMiraDiaryFound))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 1);
                    }
                    if (_journalInspectedSession || (stats != null && stats.Map1CMiraDiaryFound))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 2);
                    }
                    if (stats != null && stats.IsBossDefeated("boss_guardian_map1d"))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 0);
                        qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 3);
                    }
                }

                // Side Quest: Dấu Hiệu Lạ Ở Đài Kiếm (retroactively syncs if Shadow Fang was already defeated!)
                if (qs.IsQuestActive(QuestSystem.QuestSideAltarAnomaly) && stats != null)
                {
                    if (stats.IsMiniBossDefeated(ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.MiniBossId))
                    {
                        qs.SetObjectiveCompleted(QuestSystem.QuestSideAltarAnomaly, 0);
                        qs.SetObjectiveCompleted(QuestSystem.QuestSideAltarAnomaly, 1);
                    }
                }

                // Legacy completed/active fallback if old save kept q_side_ancient_echoes
                if (qs.IsQuestActive(QuestSystem.QuestSideAncientEchoes) && stats != null)
                {
                    int loreCount = Mathf.Min(2, stats.DiscoveredLoreCount);
                    QuestEntryData aq = qs.GetQuest(QuestSystem.QuestSideAncientEchoes);
                    if (aq != null && aq.objectives != null && aq.objectives.Count > 0 && aq.objectives[0].current < loreCount)
                    {
                        int delta = loreCount - aq.objectives[0].current;
                        qs.AdvanceObjective(QuestSystem.QuestSideAncientEchoes, 0, delta);
                    }
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }

        public static void NotifyShadowFangEncounterStarted()
        {
            if (!Application.isPlaying) return;
            _ = Instance;
            QuestSystem qs = QuestSystem.Instance;
            if (qs.IsQuestActive(QuestSystem.QuestSideAltarAnomaly))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestSideAltarAnomaly, 0);
            }
        }

        public static void NotifyShadowFangDefeated()
        {
            if (!Application.isPlaying) return;
            Chapter1QuestDriver drv = Instance;
            QuestSystem qs = QuestSystem.Instance;
            if (qs.IsQuestActive(QuestSystem.QuestSideAltarAnomaly))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestSideAltarAnomaly, 0);
                qs.SetObjectiveCompleted(QuestSystem.QuestSideAltarAnomaly, 1);
                EscMenuHud.ShowToast("Đã hạ gục Chiến Lang Hắc Sương! Hãy quay lại báo cho Trinh sát Sylvi.", 3.2f);
            }
            drv.SyncRetroactiveProgress();
        }

        public static void NotifyBossDefeated(string bossId = "boss_guardian_map1d")
        {
            if (!Application.isPlaying) return;
            Chapter1QuestDriver drv = Instance;
            QuestSystem qs = QuestSystem.Instance;
            if (qs.IsQuestActive(QuestSystem.QuestCh1TempleSeals))
            {
                qs.CompleteQuest(QuestSystem.QuestCh1TempleSeals);
            }
            if (!qs.HasQuest(QuestSystem.QuestCh1TempleBoss))
            {
                qs.AcceptQuest(QuestSystem.QuestCh1TempleBoss);
            }
            if (qs.IsQuestActive(QuestSystem.QuestCh1TempleBoss))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 0);
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 3);
            }
            drv.SyncRetroactiveProgress();
            // Note: do NOT pop a contradictory "report to Elen" toast — Map 1C's NorthGateOpenCutscene guides Aren cleanly!
        }

        public static void NotifyEnemyDefeated(RpgEnemyController enemy)
        {
            if (enemy == null || !Application.isPlaying) return;
            _ = Instance;
            QuestSystem qs = QuestSystem.Instance;

            if (enemy.IsBoss)
            {
                NotifyBossDefeated("boss_guardian_map1d");
                return;
            }

            // Main Quest 1: Slay 3 corrupted creatures after drawing the sword (or around Sword Glade)
            if (qs.IsQuestActive(QuestSystem.QuestCh1Awakening))
            {
                bool wasReady = qs.IsReadyToTurnIn(QuestSystem.QuestCh1Awakening);
                if (qs.AdvanceObjective(QuestSystem.QuestCh1Awakening, 2, 1))
                {
                    if (!wasReady && qs.IsReadyToTurnIn(QuestSystem.QuestCh1Awakening))
                    {
                        EscMenuHud.ShowToast("Đã đủ chiến tích! Hãy quay về gặp Trưởng làng Elen.", 2.8f);
                    }
                }
            }

            // Side Quest: Wolf Hunt (4 Corrupted Wolves)
            if (enemy.ResolvedArchetype == EnemyArchetype.CorruptedWolf &&
                qs.IsQuestActive(QuestSystem.QuestSideWolfHunt))
            {
                bool wasReady = qs.IsReadyToTurnIn(QuestSystem.QuestSideWolfHunt);
                if (qs.AdvanceObjective(QuestSystem.QuestSideWolfHunt, 0, 1) && !wasReady && qs.IsReadyToTurnIn(QuestSystem.QuestSideWolfHunt))
                {
                    EscMenuHud.ShowToast("Đã dẹp xong Sói Tha Hóa! Hãy báo lại cho Đội trưởng Garrick.", 2.6f);
                }
            }

            // Side Quest: Blight Samples (100% from Forest Slime, 65% from Wolf)
            if (qs.IsQuestActive(QuestSystem.QuestSideBlightSamples) && !qs.IsReadyToTurnIn(QuestSystem.QuestSideBlightSamples))
            {
                bool dropSample = enemy.ResolvedArchetype == EnemyArchetype.ForestSlime || UnityEngine.Random.value < 0.65f;
                if (dropSample && qs.AdvanceObjective(QuestSystem.QuestSideBlightSamples, 0, 1))
                {
                    if (qs.IsReadyToTurnIn(QuestSystem.QuestSideBlightSamples))
                    {
                        EscMenuHud.ShowToast("Đã đủ 3 Mẫu Bụi Tha Hóa! Hãy mang về cho Dược sư Lyra.", 2.6f);
                    }
                    else
                    {
                        EscMenuHud.ShowToast("Thu được Mẫu Bụi Tha Hóa (+1)", 1.8f);
                    }
                }
            }
        }

        public static void NotifyStoryClueInspected(string clueId)
        {
            if (string.IsNullOrEmpty(clueId) || !Application.isPlaying) return;
            Chapter1QuestDriver drv = Instance;
            QuestSystem qs = QuestSystem.Instance;

            if (clueId == ClueMiraBackpack)
            {
                drv._backpackInspectedSession = true;
                if (qs.IsQuestActive(QuestSystem.QuestCh1TempleBoss))
                {
                    qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 0);
                    qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 1);
                }
            }
            else if (clueId == ClueMiraJournal)
            {
                drv._journalInspectedSession = true;
                if (qs.IsQuestActive(QuestSystem.QuestCh1TempleBoss))
                {
                    qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 0);
                    qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 2);
                }
            }
        }

        public static void ResetSessionClues()
        {
            if (_instance == null) return;
            _instance._backpackInspectedSession = false;
            _instance._journalInspectedSession = false;
        }
    }
}
