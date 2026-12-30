using UnityEngine;
using UnityEngine.Sprites;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Dong bo _SpriteUVRect cho cac dai Contact Shadow Soft Multiply (chan vach da, chan nha, be do).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class ContactShadowElement : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private MaterialPropertyBlock _mpb;
        private static readonly int SpriteUVRectId = Shader.PropertyToID("_SpriteUVRect");

        private void OnEnable()
        {
            ApplyUVRect();
        }

        private bool _onValidateQueued;

        private void OnValidate()
        {
#if UNITY_EDITOR
            if (_onValidateQueued) return;
            _onValidateQueued = true;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                _onValidateQueued = false;
                if (this == null) return;
                ApplyUVRect();
            };
#endif
        }

        public void ApplyUVRect()
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr == null || _sr.sprite == null) return;

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _sr.GetPropertyBlock(_mpb);
            _mpb.SetVector(SpriteUVRectId, DataUtility.GetOuterUV(_sr.sprite));
            _sr.SetPropertyBlock(_mpb);
        }
    }
}
