using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Map 1C-only return-spawn helper (avoids modifying Map1D_BossArena or ArenPlayerController).
    /// Because Map1D's Portal_To_Map1C currently sends targetSpawnMarker = "Spawn_FromSouth",
    /// this anchor intercepts returns from Map1D_BossArena and places Aren cleanly at Spawn_FromMap1D
    /// (right below the Teleport Pedestal, safely outside its trigger radius and on-camera).
    /// Execution order -50 ensures repositioning runs after SceneLoaded and BEFORE CameraFollow2D.Start().
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public class Map1CReturnSpawnAnchor : MonoBehaviour
    {
        private const string Map1DSceneName = "Map1D_BossArena";
        private static bool _returningFromMap1D;
        private static string _lastUnloadedScene;
        private static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _returningFromMap1D = false;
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
            if (unloaded.name == Map1DSceneName)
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
            _returningFromMap1D = true;
        }

        private void Start()
        {
            bool shouldRedirect = _returningFromMap1D || _lastUnloadedScene == Map1DSceneName;
            _returningFromMap1D = false;

            if (!shouldRedirect) return;
            if (ArenPlayerController.Instance == null) return;

            Transform playerTf = ArenPlayerController.Instance.transform;
            playerTf.position = transform.position;

            Rigidbody2D rb = ArenPlayerController.Instance.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }

            Physics2D.SyncTransforms();
            TeleportPedestalInteractable pedestal = Object.FindFirstObjectByType<TeleportPedestalInteractable>();
            if (pedestal != null)
            {
                pedestal.RefreshPlayerOverlap();
            }
        }
    }
}
