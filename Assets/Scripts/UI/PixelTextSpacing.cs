using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Adds crisp letter spacing and extra word spacing to UnityEngine.UI.Text by directly grouping
    /// visible VertexHelper glyph quads into visual lines (100% immune to Unity skipping whitespace/newline
    /// quads on multi-line and wrapped text!). Place ABOVE Shadow/Outline in the Inspector.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.UI.Text))]
    public sealed class PixelTextSpacing : BaseMeshEffect
    {
        [Tooltip("Extra horizontal spacing (in UI units) inserted between consecutive glyphs.")]
        [SerializeField] private float characterSpacing = 1.6f;

        [Tooltip("Additional horizontal spacing (in UI units) added wherever a word space gap appears.")]
        [SerializeField] private float wordSpacing = 4.5f;

        private struct QuadInfo
        {
            public int quadIndex;
            public float minX;
            public float maxX;
            public float centerY;
        }

        private readonly List<QuadInfo> _quads = new List<QuadInfo>(128);
        private readonly List<float> _offsets = new List<float>(128);

        public float CharacterSpacing
        {
            get => characterSpacing;
            set
            {
                if (Mathf.Approximately(characterSpacing, value)) return;
                characterSpacing = value;
                if (graphic != null) graphic.SetVerticesDirty();
            }
        }

        public float WordSpacing
        {
            get => wordSpacing;
            set
            {
                if (Mathf.Approximately(wordSpacing, value)) return;
                wordSpacing = value;
                if (graphic != null) graphic.SetVerticesDirty();
            }
        }

        public void Configure(float charSpace, float wordSpace)
        {
            characterSpacing = charSpace;
            wordSpacing = wordSpace;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh == null || vh.currentVertCount < 4) return;
            if (Mathf.Abs(characterSpacing) < 0.001f && Mathf.Abs(wordSpacing) < 0.001f) return;

            UnityEngine.UI.Text txt = graphic as UnityEngine.UI.Text;
            if (txt == null) return;

            int totalQuads = vh.currentVertCount / 4;
            _quads.Clear();

            UIVertex v = new UIVertex();
            for (int q = 0; q < totalQuads; q++)
            {
                int b = q * 4;
                vh.PopulateUIVertex(ref v, b);
                float minX = v.position.x, maxX = v.position.x;
                float minY = v.position.y, maxY = v.position.y;
                for (int k = 1; k < 4; k++)
                {
                    vh.PopulateUIVertex(ref v, b + k);
                    if (v.position.x < minX) minX = v.position.x;
                    if (v.position.x > maxX) maxX = v.position.x;
                    if (v.position.y < minY) minY = v.position.y;
                    if (v.position.y > maxY) maxY = v.position.y;
                }
                // Skip degenerate 0-area quads (invisible spaces/newlines if emitted)
                if ((maxX - minX) < 0.01f && (maxY - minY) < 0.01f) continue;

                _quads.Add(new QuadInfo
                {
                    quadIndex = q,
                    minX = minX,
                    maxX = maxX,
                    centerY = (minY + maxY) * 0.5f
                });
            }

            int n = _quads.Count;
            if (n <= 1) return;

            float fontSz = Mathf.Max(8f, txt.fontSize);
            // Detect line breaks cleanly: next glyph drops down significantly OR wraps back left past previous glyph
            float lineBreakDrop = fontSz * 0.52f;
            // Detect inter-word spaces cleanly: dearpix inter-letter gap is ~0.04-0.09*em, space gap is >= 0.145*em
            float wordGapThreshold = fontSz * 0.145f;
            int alignMode = GetHorizontalAlign(txt.alignment); // 0=Left, 1=Center, 2=Right

            int lineStart = 0;
            while (lineStart < n)
            {
                int lineEnd = lineStart + 1;
                float lineAnchorY = _quads[lineStart].centerY;
                while (lineEnd < n)
                {
                    QuadInfo prev = _quads[lineEnd - 1];
                    QuadInfo cur = _quads[lineEnd];
                    bool wrappedLeft = cur.minX < prev.minX - fontSz * 0.35f;
                    bool droppedDown = (lineAnchorY - cur.centerY) > lineBreakDrop;
                    if (wrappedLeft || droppedDown) break;
                    lineEnd++;
                }

                // Accumulate per-glyph horizontal offset on this visual line
                _offsets.Clear();
                float curOffset = 0f;
                _offsets.Add(0f);

                for (int i = lineStart + 1; i < lineEnd; i++)
                {
                    float gap = _quads[i].minX - _quads[i - 1].maxX;
                    curOffset += characterSpacing;
                    if (gap >= wordGapThreshold)
                    {
                        curOffset += wordSpacing;
                    }
                    _offsets.Add(curOffset);
                }

                float lineExtra = curOffset;
                float alignShift = alignMode == 1 ? (-lineExtra * 0.5f) : (alignMode == 2 ? -lineExtra : 0f);

                for (int i = lineStart; i < lineEnd; i++)
                {
                    float dx = alignShift + _offsets[i - lineStart];
                    if (Mathf.Abs(dx) < 0.0001f) continue;

                    int vBase = _quads[i].quadIndex * 4;
                    for (int k = 0; k < 4; k++)
                    {
                        vh.PopulateUIVertex(ref v, vBase + k);
                        v.position.x += dx;
                        vh.SetUIVertex(v, vBase + k);
                    }
                }

                lineStart = lineEnd;
            }
        }

        private static int GetHorizontalAlign(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperCenter:
                case TextAnchor.MiddleCenter:
                case TextAnchor.LowerCenter:
                    return 1;
                case TextAnchor.UpperRight:
                case TextAnchor.MiddleRight:
                case TextAnchor.LowerRight:
                    return 2;
                default:
                    return 0;
            }
        }
    }
}
