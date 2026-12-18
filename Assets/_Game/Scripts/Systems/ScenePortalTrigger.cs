using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Trigger chuyen scene khi nhan vat Aren di qua cac cong giua Map 1A <-> 1B <-> 1C <-> 1D.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ScenePortalTrigger : MonoBehaviour
    {
        [SerializeField] private string targetSceneName;
        [SerializeField] private string targetSpawnMarker;
        [SerializeField] private bool requireSwordUnlocked;

        private float _activeTime;
        private bool _triggered;

        public void Configure(string sceneName, string spawnMarkerName, bool requireSword = false)
        {
            targetSceneName = sceneName;
            targetSpawnMarker = spawnMarkerName;
            requireSwordUnlocked = requireSword;
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
            _activeTime = Time.unscaledTime + 0.55f;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || Time.unscaledTime < _activeTime) return;
            if (string.IsNullOrEmpty(targetSceneName)) return;

            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null) return;

            if (requireSwordUnlocked && !PlayerProgressState.Instance.HasSword)
            {
                return;
            }

            _triggered = true;
            PlayerProgressState.Instance.PendingSpawnMarker = targetSpawnMarker;
            SceneManager.LoadScene(targetSceneName);
        }
    }
}
