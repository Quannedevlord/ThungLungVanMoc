using UnityEngine;
using UnityEngine.Sprites;

namespace ThungLungVanMoc.SakuraSanctuary
{
    /// <summary>
    /// Guarantees every Sakura Sanctuary tree, willow, bush and wildflower sprite always binds its exact
    /// sub-sprite UV rect (_SpriteUVRect) to MaterialPropertyBlock in both Edit Mode and Play Mode so
    /// Sprite-Sakura-LeafBreeze sways every canopy cleanly regardless of atlas row or shadow stripping settings.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SakuraFoliageSwayBinder : MonoBehaviour
    {
        private static readonly int SpriteUVRectId = Shader.PropertyToID("_SpriteUVRect");

        private SpriteRenderer _sr;
        private MaterialPropertyBlock _mpb;
        private Sprite _boundSprite;

        private void OnEnable()
        {
            ApplyUvRect();
        }

        private void LateUpdate()
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr != null && _sr.sprite != _boundSprite)
            {
                ApplyUvRect();
            }
        }

        public void ApplyUvRect()
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr == null || _sr.sprite == null) return;

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _sr.GetPropertyBlock(_mpb);
            Vector4 outerUv = DataUtility.GetOuterUV(_sr.sprite);
            _mpb.SetVector(SpriteUVRectId, outerUv);
            _sr.SetPropertyBlock(_mpb);
            _boundSprite = _sr.sprite;
        }
    }
}
