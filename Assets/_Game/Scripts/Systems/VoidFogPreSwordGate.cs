using ThungLungVanMoc.Player;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Tu dong mo chan VoidFog_PreSword o cong Bac Map 1A ngay khi Aren da rut Kiem Co o Map 1B.
    /// </summary>
    public class VoidFogPreSwordGate : MonoBehaviour
    {
        private void OnEnable()
        {
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired += RefreshBarrierState;
            }
            RefreshBarrierState();
        }

        private void OnDisable()
        {
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired -= RefreshBarrierState;
            }
        }

        private void RefreshBarrierState()
        {
            bool unlocked = Application.isPlaying && PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasSword;
            Collider2D[] cols = GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                cols[i].enabled = !unlocked;
            }

            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = !unlocked;
            }
        }
    }
}
