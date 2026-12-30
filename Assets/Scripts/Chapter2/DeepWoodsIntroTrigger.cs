using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.UI;
using UnityEngine;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// One-shot opening story trigger when Aren steps into Map 2B ("Rừng Sâu Thì Thầm"):
    /// Signals the thickening Void Mist, the faint call of the imprisoned Forest Keeper ahead,
    /// and ensures Main Quest "Heart of the Forest" is active. 100% UGUI, zero OnGUI.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DeepWoodsIntroTrigger : MonoBehaviour
    {
        private bool _triggered;

        private void Start()
        {
            if (!Application.isPlaying) return;
            if (PlayerProgressState.HasInstance
                && (PlayerProgressState.Instance.HasStoryFlag(Chapter2Constants.StoryFlagDeepWoodsIntro2B)
                    || PlayerProgressState.Instance.HasStoryFlag(Chapter2Constants.StoryFlagRangerRescued2B)))
            {
                _triggered = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || !Application.isPlaying) return;
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null || player.IsDead) return;

            _triggered = true;
            Chapter2QuestDriver.ActivateHeartOfForestQuest();
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.MarkStoryFlag(Chapter2Constants.StoryFlagDeepWoodsIntro2B);
            }

            GameAudioManager.Instance?.PlayAltarSwordPull();

            DialogueBoxHud.Show(new DialogueSession
            {
                speakerName = "Aren",
                speakerTitle = "Rừng Sâu Thì Thầm",
                lines = new[]
                {
                    "Sương Rỗng ở sâu trong rừng đặc quánh hơn hẳn... Lưỡi kiếm cổ đang rung mạnh hướng về Thánh Đàn phía trước!",
                    "Khoan đã — có tiếng kêu cứu yếu ớt vọng ra từ giữa rừng. Chắc chắn Người Gác Rừng đang bị giam giữ quanh đây!"
                }
            });
        }
    }
}
