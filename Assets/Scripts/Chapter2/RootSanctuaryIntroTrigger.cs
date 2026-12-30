using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.UI;
using UnityEngine;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// One-shot entrance story trigger on Map 2C ("Đường Vào Lõi Cổ Thụ"):
    /// Marks Quest Objective 4/5 completed, alerts Aren to the chasm root bridges &amp; pulsing void geysers ahead,
    /// and points toward the Pre-Boss Sanctuary Terrace beneath the Ancient Tree. 100% UGUI, zero OnGUI.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RootSanctuaryIntroTrigger : MonoBehaviour
    {
        private bool _triggered;

        private void Start()
        {
            if (!Application.isPlaying) return;
            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasStoryFlag("ch2_2c_approach_intro"))
                _triggered = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || !Application.isPlaying) return;
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null || player.IsDead) return;

            _triggered = true;
            Chapter2QuestDriver.ActivateHeartOfForestQuest();
            Chapter2QuestDriver.NotifyEnteredRootSanctuary();
            if (PlayerProgressState.HasInstance)
                PlayerProgressState.Instance.MarkStoryFlag("ch2_2c_approach_intro");

            GameAudioManager.Instance?.PlayAltarSwordPull();

            DialogueBoxHud.Show(new DialogueSession
            {
                speakerName = "Aren",
                speakerTitle = "Đường Vào Lõi Cổ Thụ",
                lines = new[]
                {
                    "Phía dưới là vực sâu rễ cổ... Những cây cầu rễ khổng lồ này dẫn thẳng về phía Đông tới gốc Đại Cổ Thụ!",
                    "Mặt đất đang rung theo từng mạch sương phun trào. Mình có thể vượt cầu rễ phía Bắc hoặc men theo hẻm cổ phía Nam để tiến tới Thánh Địa!"
                }
            });
        }
    }
}
