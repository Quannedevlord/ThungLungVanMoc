using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using ThungLungVanMoc.UI;
using UnityEngine;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Map 2C Lower Gorge Lore Shrine ("Bia Cổ Truyền Thuyết Ấn Rễ"):
    /// Rewards players choosing the Lower Combat Gorge with lore about the Root Seal &amp; Ancient Tree Guardian,
    /// plus a first-time +90 EXP blessing and full HP/Stamina restoration before the Great Causeway.
    /// 100% UGUI, zero OnGUI, zero TextMeshPro.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RootSealMonolith : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private string monolithFlagId = Chapter2Constants.StoryFlagRootMonolith2C;
        [SerializeField] private float interactRadius = 2.15f;

        private bool _playerInRange;
        private CircleCollider2D _trigger;

        private void Awake()
        {
            _trigger = GetComponent<CircleCollider2D>();
            if (_trigger == null) _trigger = gameObject.AddComponent<CircleCollider2D>();
            _trigger.isTrigger = true;
            _trigger.radius = interactRadius;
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
            if (!Application.isPlaying || !_playerInRange) return;
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead || Vector2.Distance(player.transform.position, transform.position) > interactRadius + 0.65f)
            {
                _playerInRange = false;
                Chapter2InteractPromptHud.HidePrompt(this);
                return;
            }
            if (CanInteract(player))
                Chapter2InteractPromptHud.ShowPrompt(this, GetInteractPrompt(), new Color(0.36f, 0.98f, 0.78f, 1f));
            else
                Chapter2InteractPromptHud.HidePrompt(this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player != null) _playerInRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null) return;
            _playerInRange = false;
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        public bool CanInteract(ArenPlayerController player)
        {
            if (player == null || player.IsDead) return false;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen
                || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || BossCutsceneHud.IsPlaying)
                return false;
            return true;
        }

        public string GetInteractPrompt()
        {
            return "[E] Đọc Bia Cổ Truyền Thuyết Ấn Rễ";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            Chapter2InteractPromptHud.HidePrompt(this);

            bool firstTime = PlayerProgressState.HasInstance && !PlayerProgressState.Instance.HasStoryFlag(monolithFlagId);
            if (firstTime)
            {
                PlayerProgressState.Instance.MarkStoryFlag(monolithFlagId);
                PlayerProgressState.Instance.AddExp(90);
                PlayerProgressState.Instance.RestoreFull();
                GameAudioManager.Instance?.PlayAltarSwordPull();
                Chapter2EnemySkillVfx.SpawnBurstParticles(
                    player.transform.position + new Vector3(0f, 0.5f, 0f),
                    new Color(0.36f, 1.0f, 0.78f, 0.96f),
                    new Color(0.84f, 1.0f, 0.92f, 0.92f), 22, 2.5f);
                EscMenuHud.ShowToast("Hơi thở Ấn Rễ ban phước: Hồi đầy Sinh Lực & +90 EXP!", 3.0f);
                GameSaveSystem.SaveCurrentProgress();
            }

            DialogueBoxHud.Show(new DialogueSession
            {
                speakerName = "Bia Cổ Ấn Rễ",
                speakerTitle = "Khắc Văn Thời Thái Cổ",
                lines = new[]
                {
                    "\"Ba Thánh Ấn — Ấn Rễ, Ấn Nước, Ấn Gió — vốn được dựng nên để luân chuyển nhựa sống từ Cội Tâm Mạch nuôi dưỡng khắp Thung lũng Vân Mộc.\"",
                    "\"Khi Đại Phong Ấn khóa chặt dòng chảy tự nhiên, Ấn Rễ là nơi đầu tiên rỉ máu. Hộ Vệ Cổ Thụ gầm thét trong cơn đau tha hóa, khóa chặt thân mình trước Thánh Địa Cổ Thụ.\"",
                    "\"Chỉ kẻ mang lưỡi kiếm không vướng tạp ma lực mới có thể chạm vào Ấn Rễ mà không bị phản phệ, đánh thức lại nhịp đập đầu tiên của khu rừng!\""
                }
            });
        }
    }
}
