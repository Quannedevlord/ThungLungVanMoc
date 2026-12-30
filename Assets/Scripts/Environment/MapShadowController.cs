using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Dieukhien goc nang, do dai bong, mau bong Soft Multiply va do mem vien cho toan bo map.
    /// Chinh cac thong so trong Inspector se cap nhat ngay cho tat ca asset trong Scene.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class MapShadowController : MonoBehaviour
    {
        [Header("Materials cua Scene (dung chung cho toan bo bong trong map)")]
        public Material castShadowMaterial;
        public Material contactShadowMaterial;
        public Material contactRadialMaterial;

        [Header("Huong nang & Hinh chieu bong do")]
        [Tooltip("Goc phuong vi mat troi (do): 150 = Tay-Bac, 208 = Tay-Nam (bong do sang Phai-Tren).")]
        [Range(0f, 360f)]
        public float sunAzimuthDegrees = 208f;

        [Tooltip("Do dai bong do tong the (he so theo chieu cao asset).")]
        [Range(0.1f, 2.0f)]
        public float shadowLength = 0.78f;

        [Tooltip("He so nen chieu doc cho goc nhin top-down 2.5D.")]
        [Range(0.25f, 1.25f)]
        public float verticalProjectionScale = 0.68f;

        [Header("Mau & Do mem Soft Multiply")]
        [Tooltip("Mau nhuom bong (nen dung tong xanh lanh cho map ngay, tim tham cho map toi).")]
        public Color shadowColor = new Color(0.24f, 0.36f, 0.42f, 1f);

        [Range(0f, 1f)]
        public float shadowIntensity = 0.56f;

        [Range(0f, 0.16f)]
        public float baseSoftness = 0.024f;

        [Range(0f, 0.25f)]
        public float tipSoftness = 0.082f;

        [Range(0f, 0.85f)]
        public float tipFade = 0.34f;

        [Range(0.1f, 0.9f)]
        public float sourceAlphaCutoff = 0.68f;

        [Header("Contact Shadow (chan vach da & chan cong trinh)")]
        public Color contactShadowColor = new Color(0.18f, 0.28f, 0.34f, 1f);

        [Range(0f, 1f)]
        public float contactShadowIntensity = 0.48f;

        private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
        private static readonly int ShadowIntensityId = Shader.PropertyToID("_ShadowIntensity");
        private static readonly int SkewXId = Shader.PropertyToID("_SkewX");
        private static readonly int ShadowScaleYId = Shader.PropertyToID("_ShadowScaleY");
        private static readonly int BaseSoftnessId = Shader.PropertyToID("_BaseSoftness");
        private static readonly int TipSoftnessId = Shader.PropertyToID("_TipSoftness");
        private static readonly int TipFadeId = Shader.PropertyToID("_TipFade");
        private static readonly int AlphaCutoffId = Shader.PropertyToID("_AlphaCutoff");

        private void Awake()
        {
            if (Application.isPlaying)
            {
                ApplySettings();
            }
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
                ApplySettings();
            };
#endif
        }

        /// <summary>
        /// Tinh toan vector do bong tu sunAzimuthDegrees va day xuong Material dung chung.
        /// </summary>
        public void ApplySettings()
        {
            float castAngleRad = (sunAzimuthDegrees + 180f) * Mathf.Deg2Rad;
            Vector2 castDir = new Vector2(Mathf.Cos(castAngleRad), Mathf.Sin(castAngleRad));

            float skewX = castDir.x * shadowLength;
            float scaleY = castDir.y * shadowLength * verticalProjectionScale;

            if (castShadowMaterial != null)
            {
                castShadowMaterial.SetColor(ShadowColorId, shadowColor);
                castShadowMaterial.SetFloat(ShadowIntensityId, shadowIntensity);
                castShadowMaterial.SetFloat(SkewXId, skewX);
                castShadowMaterial.SetFloat(ShadowScaleYId, scaleY);
                castShadowMaterial.SetFloat(BaseSoftnessId, baseSoftness);
                castShadowMaterial.SetFloat(TipSoftnessId, tipSoftness);
                castShadowMaterial.SetFloat(TipFadeId, tipFade);
                castShadowMaterial.SetFloat(AlphaCutoffId, sourceAlphaCutoff);
            }

            if (contactShadowMaterial != null)
            {
                contactShadowMaterial.SetColor(ShadowColorId, contactShadowColor);
                contactShadowMaterial.SetFloat(ShadowIntensityId, contactShadowIntensity);
            }

            if (contactRadialMaterial != null)
            {
                contactRadialMaterial.SetColor(ShadowColorId, contactShadowColor);
                contactRadialMaterial.SetFloat(ShadowIntensityId, contactShadowIntensity * 0.85f);
            }
        }
    }
}
