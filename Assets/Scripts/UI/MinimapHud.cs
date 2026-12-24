using UnityEngine;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Da go bo corner minimap (Step 2.5) de giai phong goc duoi-phai va loai bo camera RenderTexture phu.
    /// Giu lai class rong de khong gay thieu tham chieu neu scene/prefab nao tung gan component thu cong.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinimapHud : MonoBehaviour
    {
        public static RenderTexture SharedMinimapTexture => null;
        public static Vector2 SharedCameraCenter => Vector2.zero;
        public static float SharedOrthoSize => 10f;
        public static string CurrentMapTitle => string.Empty;

        private void Awake()
        {
            // No auto-spawn, no RenderTexture, no secondary Camera during gameplay
            enabled = false;
            Destroy(gameObject);
        }
    }
}
