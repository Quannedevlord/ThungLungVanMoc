using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// 100% UGUI-driven scene portal trigger for Chapter 2 &amp; Map 1D -> Map 2A gateway.
    /// - Zero OnGUI, zero TextMeshPro (uses Chapter2InteractPromptHud + EscMenuHud toasts).
    /// - Supports [E] interact or walk-in transition, global 1.0s anti-ping-pong cooldown,
    ///   optional boss-defeat gate, and graceful placeholder toast when next Chapter 2 map isn't built yet.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Chapter2PortalTrigger : MonoBehaviour, IPlayerInteractable
    {
        private const float GlobalSceneLoadCooldown = 1.0f;
        private static float _globalReadyTime;
        private static bool _hooked;

        [Header("Destination")]
        [SerializeField] private string targetSceneName;
        [SerializeField] private string targetSpawnMarker;
        [SerializeField] private bool requireInteract = true;
        [SerializeField] private string interactPrompt = "[E] Tiến vào khu vực kế tiếp";
        [SerializeField] private string placeholderMessage = "Rừng Sâu Thì Thầm (Map 2B) đang được hoàn thiện — hãy khám phá Rìa Rừng trước!";

        [Header("Optional Progression Lock")]
        [SerializeField] private string requiredBossDefeatedId;
        [SerializeField] private string lockedBossMessage = "Cần đánh bại Hộ Vệ Cổ Điện trước khi bước vào Rừng Thì Thầm!";
        [SerializeField] private Color promptAccentColor = new Color(0.36f, 0.94f, 0.68f, 1f);

        private Collider2D _col;
        private bool _triggered;
        private bool _requireExitBeforeTrigger;
        private bool _playerInRange;
        private float _lastFeedbackTime = -10f;

        public string TargetSceneName => targetSceneName;
        public string TargetSpawnMarker => targetSpawnMarker;
        public bool RequireInteract => requireInteract;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _globalReadyTime = 0f;
            _hooked = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void HookSceneEvents()
        {
            if (_hooked) return;
            _hooked = true;
            SceneManager.sceneLoaded -= HandleAnySceneLoaded;
            SceneManager.sceneLoaded += HandleAnySceneLoaded;
        }

        private static void HandleAnySceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _globalReadyTime = Time.unscaledTime + GlobalSceneLoadCooldown;
        }

        public void Configure(
            string sceneName,
            string spawnMarkerName,
            bool useInteractPrompt = true,
            string promptLabel = null,
            string placeholderMsg = null,
            string requiredBossId = null)
        {
            targetSceneName = sceneName;
            targetSpawnMarker = spawnMarkerName;
            requireInteract = useInteractPrompt;
            if (!string.IsNullOrEmpty(promptLabel)) interactPrompt = promptLabel;
            if (!string.IsNullOrEmpty(placeholderMsg)) placeholderMessage = placeholderMsg;
            requiredBossDefeatedId = requiredBossId;
        }

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            if (_col != null) _col.isTrigger = true;
            _globalReadyTime = Mathf.Max(_globalReadyTime, Time.unscaledTime + GlobalSceneLoadCooldown);
        }

        private void Start()
        {
            if (!requireInteract && _col != null && ArenPlayerController.Instance != null)
            {
                Physics2D.SyncTransforms();
                if (_col.OverlapPoint(ArenPlayerController.Instance.transform.position))
                {
                    _requireExitBeforeTrigger = true;
                }
            }
        }

        private void OnDisable()
        {
            _playerInRange = false;
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        private void OnDestroy()
        {
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        private void Update()
        {
            if (!Application.isPlaying || !_playerInRange || !requireInteract) return;

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead)
            {
                _playerInRange = false;
                Chapter2InteractPromptHud.HidePrompt(this);
                return;
            }

            if (CanInteract(player))
            {
                Chapter2InteractPromptHud.ShowPrompt(this, GetInteractPrompt(), promptAccentColor);
            }
            else
            {
                Chapter2InteractPromptHud.HidePrompt(this);
            }
        }

        private bool IsBlockedByOverlay()
        {
            return EscMenuHud.IsMenuOpen
                || DialogueBoxHud.IsDialogueOpen
                || SaveSlotMenuHud.IsMenuOpen
                || SwordPullCutsceneController.IsPlaying
                || IntroCutsceneController.IsPlaying
                || BossCutsceneHud.IsPlaying;
        }

        private bool IsLockedByBoss()
        {
            if (string.IsNullOrEmpty(requiredBossDefeatedId)) return false;
            return !PlayerProgressState.HasInstance || !PlayerProgressState.Instance.IsBossDefeated(requiredBossDefeatedId);
        }

        public bool CanInteract(ArenPlayerController player)
        {
            if (!requireInteract || _triggered || player == null || player.IsDead) return false;
            if (IsBlockedByOverlay()) return false;
            if (Time.unscaledTime < _globalReadyTime) return false;
            if (string.IsNullOrEmpty(targetSceneName)) return false;
            return true;
        }

        public string GetInteractPrompt()
        {
            if (IsLockedByBoss()) return "[Bị Phong Ấn] Đánh bại Hộ Vệ Cổ Điện";
            return string.IsNullOrEmpty(interactPrompt) ? "[E] Chuyển khu vực" : interactPrompt;
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            AttemptTransition();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null) return;

            _playerInRange = true;
            if (requireInteract || _requireExitBeforeTrigger || _triggered || IsBlockedByOverlay()) return;
            if (Time.unscaledTime < _globalReadyTime) return;
            AttemptTransition();
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (requireInteract || _requireExitBeforeTrigger || _triggered || IsBlockedByOverlay()) return;
            if (Time.unscaledTime < _globalReadyTime) return;

            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null) return;
            AttemptTransition();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null) return;

            _playerInRange = false;
            _requireExitBeforeTrigger = false;
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        private void AttemptTransition()
        {
            if (string.IsNullOrEmpty(targetSceneName)) return;

            if (IsLockedByBoss())
            {
                ShowThrottledFeedback(lockedBossMessage, isError: true);
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                string msg = string.IsNullOrEmpty(placeholderMessage)
                    ? $"Khu vực {targetSceneName} chưa được mở trong bản dựng hiện tại."
                    : placeholderMessage;
                ShowThrottledFeedback(msg, isError: false);
                return;
            }

            _triggered = true;
            _globalReadyTime = Time.unscaledTime + GlobalSceneLoadCooldown;
            Chapter2InteractPromptHud.HidePrompt(this);

            PlayerProgressState stats = PlayerProgressState.Instance;
            stats.PendingCheckpointId = null;
            stats.HasPendingSpawnPosition = false;
            stats.PendingSpawnMarker = targetSpawnMarker;

            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Teleport);
            EscMenuHud.TriggerTransitionFade(0.42f);
            SceneManager.LoadScene(targetSceneName);
        }

        private void ShowThrottledFeedback(string message, bool isError)
        {
            if (Time.unscaledTime - _lastFeedbackTime < 2.2f) return;
            _lastFeedbackTime = Time.unscaledTime;
            EscMenuHud.ShowToast(message, 3.2f);
            GameAudioManager.Instance?.PlayUiSfx(isError ? UiSfxId.Error : UiSfxId.Click);
        }
    }
}
