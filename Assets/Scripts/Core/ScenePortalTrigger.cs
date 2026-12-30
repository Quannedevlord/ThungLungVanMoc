using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Trigger chuyen scene khi nhan vat Aren di qua cac cong giua Map 1A <-> 1B <-> 1C <-> 1D.
    /// - Ho tro requireInteract ([E] thay vi tu cham la bay) de ngan ping-pong o cong thoat Map1D <-> Map1C.
    /// - Global cooldown 1.0s sau moi lan load scene + bat buoc roi khoi trigger truoc khi kich hoat lai.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ScenePortalTrigger : MonoBehaviour, IPlayerInteractable
    {
        private const float GlobalSceneLoadCooldown = 1.0f;
        private static float _globalReadyTime;
        private static bool _hooked;

        [SerializeField] private string targetSceneName;
        [SerializeField] private string targetSpawnMarker;
        [SerializeField] private bool requireSwordUnlocked;
        [SerializeField] private bool requireInteract;
        [SerializeField] private string interactPrompt = "[E] Rời khỏi đây";

        private Collider2D _col;
        private bool _triggered;
        private bool _requireExitBeforeTrigger;
        private bool _playerInRange;
        private bool _isExternallyLocked;
        private string _externalLockMessage;
        private float _lastLockedHintTime = -10f;
        private GUIStyle _promptStyle;

        public string TargetSceneName => targetSceneName;
        public string TargetSpawnMarker => targetSpawnMarker;
        public bool RequireInteract => requireInteract;
        public bool IsExternallyLocked => _isExternallyLocked;

        public void SetLocked(bool locked, string message = null)
        {
            _isExternallyLocked = locked;
            if (!string.IsNullOrEmpty(message)) _externalLockMessage = message;
        }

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

        public void Configure(string sceneName, string spawnMarkerName, bool requireSword = false, bool useInteractPrompt = false, string promptLabel = null)
        {
            targetSceneName = sceneName;
            targetSpawnMarker = spawnMarkerName;
            requireSwordUnlocked = requireSword;
            requireInteract = useInteractPrompt;
            if (!string.IsNullOrEmpty(promptLabel)) interactPrompt = promptLabel;
        }

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            if (_col != null) _col.isTrigger = true;
            _globalReadyTime = Mathf.Max(_globalReadyTime, Time.unscaledTime + GlobalSceneLoadCooldown);

            // Runtime safety guard for existing Map1D_BossArena scene:
            // Convert Portal_To_Map1C to explicit [E] exit, tighten oversized 2.8x2.8 box, and target Spawn_FromMap1D.
            string sceneName = SceneManager.GetActiveScene().name;
            if (string.Equals(sceneName, "Map1D_BossArena", System.StringComparison.OrdinalIgnoreCase) &&
                string.Equals(targetSceneName, "Map1C_TempleGate", System.StringComparison.OrdinalIgnoreCase))
            {
                requireInteract = true;
                targetSpawnMarker = "Spawn_FromMap1D";
                if (string.IsNullOrEmpty(interactPrompt) || interactPrompt == "[E] Rời khỏi đây")
                    interactPrompt = "[E] Về Cổng Đền";
                if (_col is BoxCollider2D box && (box.size.x > 1.9f || box.size.y > 1.5f))
                {
                    box.size = new Vector2(Mathf.Min(box.size.x, 1.8f), Mathf.Min(box.size.y, 1.4f));
                }
            }
        }

        private void Start()
        {
            // If Aren spawned overlapping this trigger collider, require exiting first before touch-trigger fires
            if (!requireInteract && _col != null && ArenPlayerController.Instance != null)
            {
                Physics2D.SyncTransforms();
                if (_col.OverlapPoint(ArenPlayerController.Instance.transform.position))
                {
                    _requireExitBeforeTrigger = true;
                }
            }
        }

        public bool CanInteract(ArenPlayerController player)
        {
            if (!requireInteract || _triggered || EscMenuHud.IsMenuOpen) return false;
            if (Time.unscaledTime < _globalReadyTime) return false;
            if (string.IsNullOrEmpty(targetSceneName)) return false;
            if (requireSwordUnlocked && !PlayerProgressState.Instance.HasSword) return false;
            return true;
        }

        public string GetInteractPrompt()
        {
            if (_isExternallyLocked) return "[Phong Ấn] Hạ gục Hộ Vệ Cổ Điện";
            return string.IsNullOrEmpty(interactPrompt) ? "[E] Chuyển khu vực" : interactPrompt;
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            if (_isExternallyLocked)
            {
                if (Time.unscaledTime - _lastLockedHintTime >= 2.2f)
                {
                    _lastLockedHintTime = Time.unscaledTime;
                    EscMenuHud.ShowToast(
                        string.IsNullOrEmpty(_externalLockMessage)
                            ? "Kết giới Hộ Vệ đang phong tỏa Trận Đồ!"
                            : _externalLockMessage,
                        2.8f);
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                }
                return;
            }
            TriggerTransition();
        }

        private const string ElenTurnInGateMessage =
            "Hãy quay lại gặp Trưởng làng Elen ở Làng Mộc Khê trước khi tiến lên Cổng Đền phía Bắc!";

        private static bool IsNorthGateBlockedByElen(string targetScene, bool requiresSword)
        {
            if (!requiresSword || !string.Equals(targetScene, "Map1C_TempleGate", System.StringComparison.OrdinalIgnoreCase))
                return false;
            if (!PlayerProgressState.HasInstance || !PlayerProgressState.Instance.HasSword)
                return false;

            PlayerProgressState stats = PlayerProgressState.Instance;
            if (stats.Map1CMiraDiaryFound || stats.Map1CBrokenSealCount > 0 || stats.BossMap1DDefeated || stats.Chapter1Cleared)
                return false;

            if (QuestSystem.HasInstance &&
                (QuestSystem.Instance.IsQuestCompleted(QuestSystem.QuestCh1Awakening) ||
                 QuestSystem.Instance.HasQuest(QuestSystem.QuestCh1TempleBoss)))
                return false;

            return true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            ArenPlayerController player = other.GetComponent<ArenPlayerController>();
            if (player == null) player = other.GetComponentInParent<ArenPlayerController>();
            if (player == null) return;

            _playerInRange = true;
            if (requireInteract) return;
            if (_requireExitBeforeTrigger || _triggered || EscMenuHud.IsMenuOpen) return;
            if (ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.IsEngagedInCombat) return;
            if (Time.unscaledTime < _globalReadyTime) return;
            if (string.IsNullOrEmpty(targetSceneName)) return;
            if (requireSwordUnlocked && !PlayerProgressState.Instance.HasSword)
            {
                if (Time.unscaledTime - _lastLockedHintTime >= 3.2f)
                {
                    _lastLockedHintTime = Time.unscaledTime;
                    EscMenuHud.ShowToast("Cổng Bắc phủ dày Sương Rỗng! Hãy sang Kiếm Tràng phía Đông rút Thanh Kiếm Cổ trước.", 3.0f);
                }
                return;
            }
            if (IsNorthGateBlockedByElen(targetSceneName, requireSwordUnlocked))
            {
                if (Time.unscaledTime - _lastLockedHintTime >= 2.6f)
                {
                    _lastLockedHintTime = Time.unscaledTime;
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                    EscMenuHud.ShowToast(ElenTurnInGateMessage, 3.6f);
                }
                return;
            }

            TriggerTransition();
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (requireInteract || _triggered || _requireExitBeforeTrigger || EscMenuHud.IsMenuOpen) return;
            if (ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.IsEngagedInCombat) return;
            if (Time.unscaledTime < _globalReadyTime) return;
            if (string.IsNullOrEmpty(targetSceneName)) return;

            ArenPlayerController player = other.GetComponent<ArenPlayerController>();
            if (player == null) player = other.GetComponentInParent<ArenPlayerController>();
            if (player == null) return;
            if (requireSwordUnlocked && !PlayerProgressState.Instance.HasSword)
            {
                if (Time.unscaledTime - _lastLockedHintTime >= 3.2f)
                {
                    _lastLockedHintTime = Time.unscaledTime;
                    EscMenuHud.ShowToast("Cổng Bắc phủ dày Sương Rỗng! Hãy sang Kiếm Tràng phía Đông rút Thanh Kiếm Cổ trước.", 3.0f);
                }
                return;
            }
            if (IsNorthGateBlockedByElen(targetSceneName, requireSwordUnlocked))
            {
                if (Time.unscaledTime - _lastLockedHintTime >= 2.6f)
                {
                    _lastLockedHintTime = Time.unscaledTime;
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                    EscMenuHud.ShowToast(ElenTurnInGateMessage, 3.6f);
                }
                return;
            }

            TriggerTransition();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            ArenPlayerController player = other.GetComponent<ArenPlayerController>();
            if (player == null) player = other.GetComponentInParent<ArenPlayerController>();
            if (player == null) return;

            _playerInRange = false;
            _requireExitBeforeTrigger = false;
        }

        private void TriggerTransition()
        {
            if (_triggered) return;
            _triggered = true;
            _globalReadyTime = Time.unscaledTime + GlobalSceneLoadCooldown;

            if (string.Equals(targetSceneName, "Map1C_TempleGate", System.StringComparison.OrdinalIgnoreCase) &&
                string.Equals(SceneManager.GetActiveScene().name, "Map1D_BossArena", System.StringComparison.OrdinalIgnoreCase))
            {
                Map1CReturnSpawnAnchor.MarkEnteringMap1D();
            }
            else
            {
                Map1CReturnSpawnAnchor.ClearReturnRedirect();
            }

            PlayerProgressState.Instance.PendingSpawnMarker = targetSpawnMarker;
            SceneManager.LoadScene(targetSceneName);
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !requireInteract || !_playerInRange || _triggered || EscMenuHud.IsMenuOpen) return;
            if (Time.unscaledTime < _globalReadyTime) return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = GameFontProvider.UiBoldFont,
                    fontSize = 16,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(1f, 0.96f, 0.78f, 1f);
            }

            float w = 236f;
            float h = 34f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, h), GetInteractPrompt(), _promptStyle);
        }
    }
}
