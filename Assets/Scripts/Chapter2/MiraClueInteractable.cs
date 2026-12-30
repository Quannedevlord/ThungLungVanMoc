using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using ThungLungVanMoc.UI;
using UnityEngine;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Interactive story relic in Map 2B ("Dấu Tích Trại Tạm Của Mira"):
    /// Lets Aren inspect Mira's torn blue ribbon and diary page left beside a mossy log in the SE Deep Woods,
    /// deepening the story bridge between Chapter 1, Chapter 2 (Root Seal), and Chapter 3 (Mirror Lake).
    /// 100% UGUI (Chapter2InteractPromptHud + DialogueBoxHud), zero OnGUI, zero TextMeshPro.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MiraClueInteractable : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private string clueFlagId = Chapter2Constants.StoryFlagMiraClue2B;
        [SerializeField] private float interactRadius = 1.95f;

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
            {
                Chapter2InteractPromptHud.ShowPrompt(this, GetInteractPrompt(), new Color(0.46f, 0.80f, 1.0f, 1f));
            }
            else
            {
                Chapter2InteractPromptHud.HidePrompt(this);
            }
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
            return "[E] Kiểm tra Dấu Tích & Trang Nhật Ký của Mira";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            Chapter2InteractPromptHud.HidePrompt(this);

            bool firstTime = PlayerProgressState.HasInstance && !PlayerProgressState.Instance.HasStoryFlag(clueFlagId);
            if (firstTime)
            {
                PlayerProgressState.Instance.MarkStoryFlag(clueFlagId);
                PlayerProgressState.Instance.AddExp(60);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Skill_Equip);
                GameSaveSystem.SaveCurrentProgress();
            }

            DialogueBoxHud.Show(new DialogueSession
            {
                speakerName = "Trang Nhật Ký Của Mira",
                speakerTitle = "Dấu Vết Trong Rừng Sâu",
                lines = new[]
                {
                    "\"Dải ruy-băng xanh vướng lại trên gốc mục... Đúng là của chị Mira!\"",
                    "\"Nhật ký ngày 14: Ma lực quanh Rừng Thì Thầm không hề bị Sương Rỗng hút cạn — mà đang bị bóp nghẹt từ gốc rễ! Người Gác Rừng cố cảnh báo ta trước khi bị màn sương nuốt chửng.\"",
                    "\"Ta không đủ sức phá Kén Sương bằng ma lực nhiễu loạn lúc này. Ta phải tới Hồ Gương trước để tìm lại ký ức về Đại Phong Ấn của Edran... Aren, nếu em đọc được những dòng này, xin hãy cẩn thận!\""
                }
            });
        }
    }
}
