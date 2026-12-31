using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Northern Temple Gate trigger inside Map 1C (Temple Gate).
    /// Clean 3-stage state machine:
    /// - Stage A (&lt; 4/4 Seals): Locked by 4 Void Seal Crystals.
    /// - Stage B (4/4 Seals, !BossMap1DDefeated): Sealed by Guardian Crest; directs Aren to Central Altar.
    /// - Stage C (BossMap1DDefeated == true): Prompt "[E] Bước vào Rừng Thì Thầm (Chương 2)" transitions Aren
    ///   DIRECTLY into Map2A_WhisperingOutskirts without forcing a tedious detour through empty Map1D_BossArena!
    /// ZERO ??/??= on UnityEngine.Object.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Map1CNorthBossGateInteractable : MonoBehaviour, IPlayerInteractable
    {
        [Header("Direct Chapter 2 Gateway (Unlocked After Defeating Boss Map 1D)")]
        [SerializeField] private string chapter2SceneName = "Map2A_WhisperingOutskirts";
        [SerializeField] private string chapter2SpawnMarker = "Spawn_FromMap1D";
        [SerializeField] private string fallbackArenaSceneName = "Map1D_BossArena";
        [SerializeField] private string fallbackArenaSpawnMarker = "Spawn_FromMap1C";
        [SerializeField] private float globalReadyDelay = 0.85f;

        private bool _playerInRange;
        private bool _transitioning;
        private float _readyTime;
        private float _lastNoticeTime = -10f;
        private GUIStyle _promptStyle;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
            _readyTime = Time.unscaledTime + globalReadyDelay;
        }

        private bool AreAllSealsBroken()
        {
            if (Map1CTempleGateController.ActiveInstance != null)
                return Map1CTempleGateController.ActiveInstance.AreAllSealsBroken;
            return PlayerProgressState.HasInstance && PlayerProgressState.Instance.Map1CAllSealsBroken;
        }

        private bool IsBossDefeated()
        {
            return PlayerProgressState.HasInstance && PlayerProgressState.Instance.BossMap1DDefeated;
        }

        private int RemainingCount()
        {
            if (Map1CTempleGateController.ActiveInstance != null)
                return Map1CTempleGateController.ActiveInstance.RemainingSealCount;
            return Mathf.Clamp(4 - (PlayerProgressState.HasInstance ? PlayerProgressState.Instance.Map1CBrokenSealCount : 0), 0, 4);
        }

        public bool CanInteract(ArenPlayerController player) =>
            !_transitioning && !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen &&
            !Map1CTempleGateController.IsPlayingCutscene && Time.unscaledTime >= _readyTime;

        public string GetInteractPrompt()
        {
            if (IsBossDefeated()) return "[E] Bước vào Rừng Thì Thầm (Chương 2)";
            if (AreAllSealsBroken()) return "[Ấn Hộ Vệ] Khiêu chiến Hộ Vệ tại Trận Đồ trung tâm";
            return $"[Phong Ấn] Còn {RemainingCount()}/4 Ấn Tinh Thể";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            if (IsBossDefeated())
            {
                EnterChapter2Directly();
                return;
            }
            ShowLockedMessage();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<ArenPlayerController>() == null) return;
            _playerInRange = true;
            if (_transitioning || EscMenuHud.IsMenuOpen || Map1CTempleGateController.IsPlayingCutscene || Time.unscaledTime < _readyTime)
                return;
            if (!IsBossDefeated())
                ShowLockedMessage();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<ArenPlayerController>() == null) return;
            _playerInRange = false;
        }

        private void ShowLockedMessage()
        {
            if (Time.unscaledTime - _lastNoticeTime < 2.2f) return;
            _lastNoticeTime = Time.unscaledTime;
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);

            if (AreAllSealsBroken())
            {
                EscMenuHud.ShowToast(
                    "Bốn Ấn phụ đã vỡ, nhưng quyền năng Hộ Vệ Cổ Điện vẫn phong tỏa Cổng Đền! Hãy bước vào Trận Đồ trung tâm để khiêu chiến Hộ Vệ.",
                    4.2f);
            }
            else
            {
                EscMenuHud.ShowToast(
                    $"Phong ấn còn {RemainingCount()}/4 Ấn Tinh Thể — hãy phá đủ 4 ấn quanh hai hồ xanh và rừng phía Bắc!",
                    3.2f);
            }
        }

        private void EnterChapter2Directly()
        {
            string sceneName = string.IsNullOrEmpty(chapter2SceneName) ? "Map2A_WhisperingOutskirts" : chapter2SceneName;
            string spawnMarker = string.IsNullOrEmpty(chapter2SpawnMarker) ? "Spawn_FromMap1D" : chapter2SpawnMarker;

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                sceneName = string.IsNullOrEmpty(fallbackArenaSceneName) ? "Map1D_BossArena" : fallbackArenaSceneName;
                spawnMarker = string.IsNullOrEmpty(fallbackArenaSpawnMarker) ? "Spawn_FromMap1C" : fallbackArenaSpawnMarker;
            }

            _transitioning = true;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.MarkChapter1Cleared();
                PlayerProgressState.Instance.PendingCheckpointId = null;
                PlayerProgressState.Instance.HasPendingSpawnPosition = false;
                PlayerProgressState.Instance.PendingSpawnMarker = spawnMarker;
            }

            if (QuestSystem.HasInstance)
            {
                if (QuestSystem.Instance.IsQuestActive(QuestSystem.QuestCh1TempleSeals))
                    QuestSystem.Instance.CompleteQuest(QuestSystem.QuestCh1TempleSeals);
                if (QuestSystem.Instance.IsQuestActive(QuestSystem.QuestCh1TempleBoss))
                {
                    QuestSystem.Instance.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 3);
                    QuestSystem.Instance.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 4);
                    QuestSystem.Instance.CompleteQuest(QuestSystem.QuestCh1TempleBoss);
                }
            }

            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Teleport);
            EscMenuHud.TriggerTransitionFade(0.45f);
            SceneManager.LoadScene(sceneName);
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !_playerInRange || _transitioning || EscMenuHud.IsMenuOpen ||
                DialogueBoxHud.IsDialogueOpen || Map1CTempleGateController.IsPlayingCutscene ||
                Map1CTempleGateController.IsAnyModalOpen)
                return;
            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = GameFontProvider.UiBoldFont,
                    fontSize = 16,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(0.95f, 0.90f, 0.78f, 1f);
            }
            string txt = GetInteractPrompt();
            float w = Mathf.Clamp(txt.Length * 9.5f + 36f, 260f, 470f);
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, 34f), txt, _promptStyle);
        }
    }
}
