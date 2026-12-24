using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Map 1C return-spawn helper: places Aren cleanly OUTSIDE the central Teleport Pedestal trigger
    /// (offset ~2.65 units south of dais center, ~1.0 unit clear outside its 1.65 radius) when returning
    /// from Map1D_BossArena via the exit portal, while respecting Checkpoint spawns on death/teleport.
    /// Execution order -50 ensures repositioning runs after SceneLoaded and BEFORE CameraFollow2D.Start().
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public class Map1CReturnSpawnAnchor : MonoBehaviour
    {
        private const string Map1DSceneName = "Map1D_BossArena";
        private static readonly Vector3 SafeReturnOffsetPos = new Vector3(0.5f, -3.15f, 0f);

        private static bool _returningFromMap1D;
        private static bool _suppressNextRedirect;
        private static string _lastUnloadedScene;
        private static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _returningFromMap1D = false;
            _suppressNextRedirect = false;
            _lastUnloadedScene = null;
            _hooked = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void HookSceneEvents()
        {
            if (_hooked) return;
            _hooked = true;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        private static void HandleSceneUnloaded(Scene unloaded)
        {
            _lastUnloadedScene = unloaded.name;
            if (unloaded.name == Map1DSceneName && !_suppressNextRedirect)
            {
                _returningFromMap1D = true;
            }
            else if (unloaded.name != "Map1C_TempleGate")
            {
                _returningFromMap1D = false;
            }
        }

        public static void MarkEnteringMap1D()
        {
            _suppressNextRedirect = false;
            _returningFromMap1D = true;
        }

        public static void ClearReturnRedirect()
        {
            _returningFromMap1D = false;
            _suppressNextRedirect = true;
        }

        private void Start()
        {
            if (_suppressNextRedirect)
            {
                _suppressNextRedirect = false;
                _returningFromMap1D = false;
                return;
            }

            bool shouldRedirect = _returningFromMap1D || _lastUnloadedScene == Map1DSceneName;
            _returningFromMap1D = false;

            if (!shouldRedirect) return;
            if (ArenPlayerController.Instance == null) return;

            // Ensure Aren lands clearly outside TeleportPedestalInteractable's 1.65 radius
            Vector3 targetPos = transform.position;
            TeleportPedestalInteractable pedestal = Object.FindFirstObjectByType<TeleportPedestalInteractable>();
            if (pedestal != null && Vector2.Distance(targetPos, pedestal.transform.position) < 2.2f)
            {
                targetPos = SafeReturnOffsetPos;
            }

            Transform playerTf = ArenPlayerController.Instance.transform;
            playerTf.position = targetPos;

            Rigidbody2D rb = ArenPlayerController.Instance.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }

            Physics2D.SyncTransforms();
            if (pedestal != null)
            {
                pedestal.RefreshPlayerOverlap();
            }
        }
    }
}
