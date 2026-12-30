using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Sprites;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Tu dong tao va dong bo bong do nghieng Soft Multiply tu chinh hinh dang (silhouette) cua SpriteRenderer goc.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class ProjectedSpriteShadow : MonoBehaviour
    {
        private const string ShadowChildName = "_CastShadow";

        [SerializeField] private Material shadowMaterial;
        [SerializeField] private Material cleanSourceMaterial;
        [SerializeField] private bool stripBakedBaseShadow = true;
        [SerializeField] private string shadowSortingLayer = "GroundDetail";
        [SerializeField] private int shadowSortingOrder = 4;

        [Tooltip("Khoang cach tu pivot len toi pixel dac dau tien o day sprite (loai bo phan trong suot va bong oval ve san).")]
        [SerializeField] private float groundOffsetY;

        [Range(0.25f, 1.0f)]
        [SerializeField] private float shadowOpacity = 1.0f;

        [Tooltip("Bat cho hang rao/tuong chay doc North-South de bong do song song lien mach khong bi rang cua.")]
        [SerializeField] private bool useParallelWallOffset;
        [SerializeField] private Vector2 parallelWallOffset = new Vector2(0.26f, -0.08f);
        [Tooltip("Bat cho cay/bui de bong tan la co dom nang xuyen ke la va dung dua nhe theo gio.")]
        [SerializeField] private bool isFoliageShadow;
        [Tooltip("Bat cho bui cay thap va da de bong om sat chan theo hinh dang thuc (khong lat nguoc/phinh canh).")]
        [SerializeField] private bool isGroundHuggerShadow;
        [Tooltip("Cat bo phan ngon lua o nua tren sprite (vd: 0.515 cho vong da lua trai) de lua KHONG do bong den.")]
        [Range(0.05f, 1.0f)]
        [SerializeField] private float maxShadowHeight01 = 1.0f;
        [Tooltip("Tu dong loai bo pixel lua & kinh den long phat sang khoi hinh bong do.")]
        [SerializeField] private bool excludeFirePixels;
        [Tooltip("Muc do lam mem & phai bong vao ban dem do anh lua tu phat sang (0 = khong co lua, 0.7 = lua trai).")]
        [Range(0.0f, 1.0f)]
        [SerializeField] private float fireLightAttenuation;

        [SerializeField, HideInInspector] private SpriteRenderer shadowRenderer;

        private SpriteRenderer _sourceRenderer;
        private MaterialPropertyBlock _mpb;
        private MaterialPropertyBlock _sourceMpb;
        private Sprite _lastSprite;
        private bool _lastFlipX;
        private bool _lastFlipY;
        private float _lastFlipSign;
        private Vector3 _lastLossyScale;

        private static readonly int SpriteUVRectId = Shader.PropertyToID("_SpriteUVRect");
        private static readonly int SpriteLocalBoundsId = Shader.PropertyToID("_SpriteLocalBounds");
        private static readonly int GroundOffsetId = Shader.PropertyToID("_GroundOffset");
        private static readonly int GlobalFlipSignId = Shader.PropertyToID("_GlobalFlipSign");
        private static readonly int FixedWallOffsetId = Shader.PropertyToID("_FixedWallOffset");
        private static readonly int StripBakedShadowId = Shader.PropertyToID("_StripBakedShadow");
        private static readonly int IsFoliageId = Shader.PropertyToID("_IsFoliage");
        private static readonly int IsGroundHuggerId = Shader.PropertyToID("_IsGroundHugger");
        private static readonly int MaxShadowHeight01Id = Shader.PropertyToID("_MaxShadowHeight01");
        private static readonly int ExcludeFirePixelsId = Shader.PropertyToID("_ExcludeFirePixels");
        private static readonly int FireLightAttenId = Shader.PropertyToID("_FireLightAtten");

        private void OnEnable()
        {
            CacheSource();
            EnsureShadowRenderer(allowCreate: !Application.isPlaying || shadowRenderer == null);
            RefreshProperties(force: true);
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
                CacheSource();
                if (shadowRenderer != null)
                {
                    ApplyStaticRendererSettings();
                    RefreshProperties(force: true);
                }
            };
#endif
        }

        private void LateUpdate()
        {
            if (_sourceRenderer == null || shadowRenderer == null) return;

            bool spriteChanged = _sourceRenderer.sprite != _lastSprite;
            bool flipChanged = _sourceRenderer.flipX != _lastFlipX || _sourceRenderer.flipY != _lastFlipY;
            Vector3 lossy = transform.lossyScale;
            bool scaleChanged = (lossy - _lastLossyScale).sqrMagnitude > 1e-6f;

            if (spriteChanged || flipChanged || scaleChanged)
            {
                RefreshProperties(force: false);
            }

            SyncDetachedShadowTransform();
        }

        /// <summary>
        /// Goi tu Editor Map Builder de cau hinh nhanh child shadow va groundOffsetY chinh xac.
        /// </summary>
        public void Configure(
            Material material,
            float computedGroundOffsetY,
            string sortingLayer = "GroundDetail",
            int sortingOrder = 4,
            float opacity = 1.0f,
            bool parallelWall = false,
            Vector2 wallOffset = default,
            Material cleanPropMaterial = null,
            bool stripBakedOval = true,
            bool foliageDapple = false,
            bool groundHugger = false,
            float maxHeightRatio = 1.0f,
            bool excludeFire = false,
            float fireAtten = 0.0f)
        {
            shadowMaterial = material;
            cleanSourceMaterial = cleanPropMaterial;
            stripBakedBaseShadow = stripBakedOval;
            isFoliageShadow = foliageDapple;
            isGroundHuggerShadow = groundHugger;
            maxShadowHeight01 = Mathf.Clamp(maxHeightRatio, 0.05f, 1.0f);
            excludeFirePixels = excludeFire;
            fireLightAttenuation = Mathf.Clamp01(fireAtten);
            groundOffsetY = computedGroundOffsetY;
            shadowSortingLayer = sortingLayer;
            shadowSortingOrder = sortingOrder;
            shadowOpacity = opacity;
            useParallelWallOffset = parallelWall;
            if (wallOffset != default) parallelWallOffset = wallOffset;

            CacheSource();
            EnsureShadowRenderer(allowCreate: true);
            ApplyStaticRendererSettings();
            RefreshProperties(force: true);
        }

        /// <summary>
        /// Dynamically updates lit/unlit fire shadow softness &amp; opacity at runtime (e.g. Checkpoint campfires).
        /// </summary>
        public void SetFireShadowState(float opacity, float fireAtten, float maxHeightRatio = -1f, bool? excludeFire = null)
        {
            shadowOpacity = Mathf.Clamp(opacity, 0.20f, 1.0f);
            fireLightAttenuation = Mathf.Clamp01(fireAtten);
            if (maxHeightRatio > 0.01f) maxShadowHeight01 = Mathf.Clamp(maxHeightRatio, 0.05f, 1.0f);
            if (excludeFire.HasValue) excludeFirePixels = excludeFire.Value;
            ApplyStaticRendererSettings();
            RefreshProperties(force: true);
        }

        public void RefreshProperties(bool force)
        {
            CacheSource();
            if (_sourceRenderer == null || shadowRenderer == null) return;

            Sprite sp = _sourceRenderer.sprite;
            shadowRenderer.sprite = sp;
            shadowRenderer.flipX = _sourceRenderer.flipX;
            shadowRenderer.flipY = _sourceRenderer.flipY;
            shadowRenderer.enabled = _sourceRenderer.enabled && sp != null;

            _lastSprite = sp;
            _lastFlipX = _sourceRenderer.flipX;
            _lastFlipY = _sourceRenderer.flipY;

            if (sp == null) return;

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            shadowRenderer.GetPropertyBlock(_mpb);

            Vector4 uvRect = DataUtility.GetOuterUV(sp);
            Bounds b = sp.bounds;
            Vector4 localBounds = new Vector4(b.min.x, b.min.y, b.max.x, b.max.y);
            _lastLossyScale = transform.lossyScale;
            float signX = _lastLossyScale.x < 0f ? -1f : 1f;
            _lastFlipSign = signX;

            _mpb.SetVector(SpriteUVRectId, uvRect);
            _mpb.SetVector(SpriteLocalBoundsId, localBounds);
            _mpb.SetFloat(GroundOffsetId, groundOffsetY);
            _mpb.SetFloat(GlobalFlipSignId, signX);
            _mpb.SetVector(FixedWallOffsetId, useParallelWallOffset
                ? new Vector4(parallelWallOffset.x * signX, parallelWallOffset.y, 1f, 0f)
                : Vector4.zero);
            _mpb.SetFloat(IsFoliageId, isFoliageShadow ? 1f : 0f);
            _mpb.SetFloat(IsGroundHuggerId, isGroundHuggerShadow ? 1f : 0f);
            _mpb.SetFloat(MaxShadowHeight01Id, Mathf.Clamp(maxShadowHeight01, 0.05f, 1.0f));
            _mpb.SetFloat(ExcludeFirePixelsId, excludeFirePixels ? 1f : 0f);
            _mpb.SetFloat(FireLightAttenId, Mathf.Clamp01(fireLightAttenuation));
            shadowRenderer.SetPropertyBlock(_mpb);

            if (stripBakedBaseShadow && cleanSourceMaterial != null && _sourceRenderer.sharedMaterial == cleanSourceMaterial)
            {
                if (_sourceMpb == null) _sourceMpb = new MaterialPropertyBlock();
                _sourceRenderer.GetPropertyBlock(_sourceMpb);
                _sourceMpb.SetVector(SpriteUVRectId, uvRect);
                _sourceMpb.SetFloat(StripBakedShadowId, 1f);
                _sourceRenderer.SetPropertyBlock(_sourceMpb);
            }

            if (force)
            {
                ApplyStaticRendererSettings();
            }
        }

        private void CacheSource()
        {
            if (_sourceRenderer == null) _sourceRenderer = GetComponent<SpriteRenderer>();
        }

        private void EnsureShadowRenderer(bool allowCreate)
        {
            SortingGroup sg = GetComponentInParent<SortingGroup>();
            Transform desiredParent = (sg != null && sg.transform.parent != null) ? sg.transform.parent : transform;
            // Use owner-unique shadow name when detached outside a SortingGroup so sibling props never share one shadow!
            string childName = (desiredParent != transform && gameObject.name == "_Visual" && transform.parent != null)
                ? $"{ShadowChildName}_{transform.parent.name}"
                : ShadowChildName;

            if (shadowRenderer != null)
            {
                if (shadowRenderer.transform.parent != desiredParent)
                {
                    shadowRenderer.transform.SetParent(desiredParent, false);
                }
                return;
            }

            Transform existing = desiredParent.Find(childName);
            if (existing == null && desiredParent != transform)
            {
                existing = transform.Find(ShadowChildName);
            }

            if (existing != null)
            {
                if (existing.parent != desiredParent) existing.SetParent(desiredParent, false);
                shadowRenderer = existing.GetComponent<SpriteRenderer>();
                if (shadowRenderer == null) shadowRenderer = existing.gameObject.AddComponent<SpriteRenderer>();
                return;
            }

            if (!allowCreate) return;

            GameObject child = new GameObject(childName);
            child.transform.SetParent(desiredParent, false);
            shadowRenderer = child.AddComponent<SpriteRenderer>();
            SyncDetachedShadowTransform();
        }

        private void SyncDetachedShadowTransform()
        {
            if (shadowRenderer == null || shadowRenderer.transform.parent == transform) return;
            Transform st = shadowRenderer.transform;
            st.position = transform.position;
            st.rotation = transform.rotation;

            Vector3 srcScale = transform.lossyScale;
            Transform sp = st.parent;
            if (sp != null)
            {
                Vector3 ps = sp.lossyScale;
                st.localScale = new Vector3(
                    Mathf.Abs(ps.x) > 1e-5f ? srcScale.x / ps.x : srcScale.x,
                    Mathf.Abs(ps.y) > 1e-5f ? srcScale.y / ps.y : srcScale.y,
                    Mathf.Abs(ps.z) > 1e-5f ? srcScale.z / ps.z : srcScale.z);
            }
            else
            {
                st.localScale = srcScale;
            }
        }

        private void ApplyStaticRendererSettings()
        {
            if (_sourceRenderer != null && stripBakedBaseShadow && cleanSourceMaterial != null)
            {
                _sourceRenderer.sharedMaterial = cleanSourceMaterial;
            }

            if (shadowRenderer == null) return;
            shadowRenderer.sharedMaterial = shadowMaterial;
            shadowRenderer.sortingLayerName = shadowSortingLayer;
            shadowRenderer.sortingOrder = shadowSortingOrder;
            shadowRenderer.color = new Color(1f, 1f, 1f, shadowOpacity);
            shadowRenderer.spriteSortPoint = SpriteSortPoint.Center;
            SyncDetachedShadowTransform();
        }
    }
}
