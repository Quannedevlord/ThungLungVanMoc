using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Centralized runtime font registry loaded from Assets/Resources/GameFontConfig.asset
    /// so every UI Canvas, HUD, OnGUI interact prompt, and world-space combat TextMesh across
    /// all scenes shares the exact same custom pixel font (Assets/Fonts/dearpix-1-94.otf).
    /// </summary>
    [CreateAssetMenu(menuName = "ThungLungVanMoc/UI/Game Font Config", fileName = "GameFontConfig")]
    public sealed class GameFontConfig : ScriptableObject
    {
        public Font primaryFont;
    }

    public static class GameFontProvider
    {
        private static Font _cachedFont;
        private static bool _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _cachedFont = null;
            _loaded = false;
        }

        public static Font PrimaryFont
        {
            get
            {
                if (!_loaded || _cachedFont == null)
                {
                    _loaded = true;
                    GameFontConfig cfg = Resources.Load<GameFontConfig>("GameFontConfig");
                    if (cfg != null && cfg.primaryFont != null)
                    {
                        _cachedFont = cfg.primaryFont;
                    }
                    else
                    {
                        _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    }
                }
                return _cachedFont;
            }
        }

        /// <summary>
        /// Assigns PrimaryFont AND its matching font atlas material to a world-space TextMesh
        /// so glyphs never render as corrupted solid blocks.
        /// </summary>
        public static void ApplyToTextMesh(TextMesh tm)
        {
            if (tm == null) return;
            Font font = PrimaryFont;
            if (font == null) return;
            tm.font = font;
            MeshRenderer mr = tm.GetComponent<MeshRenderer>();
            if (mr != null && font.material != null)
            {
                mr.sharedMaterial = font.material;
            }
        }
    }
}
