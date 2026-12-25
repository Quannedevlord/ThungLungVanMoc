using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Drop-in UnityEngine.UI.Text subclass that rasterizes glyphs in FreeType at 2x supersampled
    /// pixel density and scales mesh vertices back into exact RectTransform UI units.
    /// Zero changes to RectTransform, LayoutGroups, anchors, or wrapping — eliminates blurry small
    /// Vietnamese text at 720p, non-integer DPI scales, and zoomed Editor Game Views.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrispUiText : Text
    {
        [SerializeField, Range(1f, 3f)] private float supersampleFactor = 2.0f;

        private readonly UIVertex[] _tempVerts = new UIVertex[4];

        public float SupersampleFactor
        {
            get => supersampleFactor;
            set
            {
                float clamped = Mathf.Clamp(value, 1f, 3f);
                if (Mathf.Approximately(supersampleFactor, clamped)) return;
                supersampleFactor = clamped;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            if (font == null) return;

            float basePpu = Mathf.Max(0.01f, pixelsPerUnit);
            float factor = Mathf.Clamp(supersampleFactor, 1f, 3f);

            // Cap effective rasterized glyph size to <= 160px so giant headings don't bloat the dynamic font atlas
            float maxSafeFactor = fontSize > 0 ? Mathf.Max(1f, 160f / (fontSize * basePpu)) : 1f;
            float effectiveFactor = Mathf.Min(factor, maxSafeFactor);

            if (effectiveFactor <= 1.01f)
            {
                base.OnPopulateMesh(toFill);
                return;
            }

            m_DisableFontTextureRebuiltCallback = true;

            Vector2 extents = rectTransform.rect.size;
            TextGenerationSettings settings = GetGenerationSettings(extents);
            float effectiveScale = basePpu * effectiveFactor;
            settings.scaleFactor = effectiveScale;

            cachedTextGenerator.PopulateWithErrors(text, settings, gameObject);

            IList<UIVertex> verts = cachedTextGenerator.verts;
            float unitsPerPixel = 1f / effectiveScale;
            int vertCount = verts.Count;

            if (vertCount <= 0)
            {
                toFill.Clear();
                m_DisableFontTextureRebuiltCallback = false;
                return;
            }

            Vector2 roundingOffset = new Vector2(verts[0].position.x, verts[0].position.y) * unitsPerPixel;
            roundingOffset = PixelAdjustPoint(roundingOffset) - roundingOffset;

            toFill.Clear();
            if (roundingOffset != Vector2.zero)
            {
                for (int i = 0; i < vertCount; ++i)
                {
                    int tempVertsIndex = i & 3;
                    _tempVerts[tempVertsIndex] = verts[i];
                    _tempVerts[tempVertsIndex].position *= unitsPerPixel;
                    _tempVerts[tempVertsIndex].position.x += roundingOffset.x;
                    _tempVerts[tempVertsIndex].position.y += roundingOffset.y;
                    if (tempVertsIndex == 3)
                        toFill.AddUIVertexQuad(_tempVerts);
                }
            }
            else
            {
                for (int i = 0; i < vertCount; ++i)
                {
                    int tempVertsIndex = i & 3;
                    _tempVerts[tempVertsIndex] = verts[i];
                    _tempVerts[tempVertsIndex].position *= unitsPerPixel;
                    if (tempVertsIndex == 3)
                        toFill.AddUIVertexQuad(_tempVerts);
                }
            }

            m_DisableFontTextureRebuiltCallback = false;
        }
    }
}
