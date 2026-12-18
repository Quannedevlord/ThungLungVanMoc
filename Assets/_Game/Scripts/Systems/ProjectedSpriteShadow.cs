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
        [SerializeField] private Vector2 parallelWallOffset = new Vector2(0.22f, 0.06f);

        [SerializeField, HideInInspector] private SpriteRenderer shadowRenderer;

        private SpriteRenderer _sourceRenderer;
        private MaterialPropertyBlock _mpb;
        private MaterialPropertyBlock _sourceMpb;
        private Sprite _lastSprite;
        private bool _lastFlipX;
        private bool _lastFlipY;
        private float _lastFlipSign;

        private static readonly int SpriteUVRectId = Shader.PropertyToID("_SpriteUVRect");
        private static readonly int SpriteLocalBoundsId = Shader.PropertyToID("_SpriteLocalBounds");
        private static readonly int GroundOffsetId = Shader.PropertyToID("_GroundOffset");
        private static readonly int GlobalFlipSignId = Shader.PropertyToID("_GlobalFlipSign");
        private static readonly int FixedWallOffsetId = Shader.PropertyToID("_FixedWallOffset");
        private static readonly int StripBakedShadowId = Shader.PropertyToID("_StripBakedShadow");

        private void OnEnable()
        {
            CacheSource();
            EnsureShadowRenderer(allowCreate: !Application.isPlaying || shadowRenderer == null);
            RefreshProperties(force: true);
        }

        private void OnValidate()
        {
            CacheSource();
            if (shadowRenderer != null)
            {
                ApplyStaticRendererSettings();
                RefreshProperties(force: true);
            }
        }

        private void LateUpdate()
        {
            if (_sourceRenderer == null || shadowRenderer == null) return;

            bool spriteChanged = _sourceRenderer.sprite != _lastSprite;
            bool flipChanged = _sourceRenderer.flipX != _lastFlipX || _sourceRenderer.flipY != _lastFlipY;
            float signX = transform.lossyScale.x < 0f ? -1f : 1f;
            bool scaleChanged = !Mathf.Approximately(signX, _lastFlipSign);

            if (spriteChanged || flipChanged || scaleChanged)
            {
                RefreshProperties(force: false);
            }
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
            bool stripBakedOval = true)
        {
            shadowMaterial = material;
            cleanSourceMaterial = cleanPropMaterial;
            stripBakedBaseShadow = stripBakedOval;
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
            float signX = transform.lossyScale.x < 0f ? -1f : 1f;
            _lastFlipSign = signX;

            _mpb.SetVector(SpriteUVRectId, uvRect);
            _mpb.SetVector(SpriteLocalBoundsId, localBounds);
            _mpb.SetFloat(GroundOffsetId, groundOffsetY);
            _mpb.SetFloat(GlobalFlipSignId, signX);
            _mpb.SetVector(FixedWallOffsetId, useParallelWallOffset
                ? new Vector4(parallelWallOffset.x * signX, parallelWallOffset.y, 1f, 0f)
                : Vector4.zero);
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

            if (shadowRenderer != null)
            {
                if (shadowRenderer.transform.parent != desiredParent)
                {
                    shadowRenderer.transform.SetParent(desiredParent, false);
                }
                return;
            }

            Transform existing = desiredParent.Find(ShadowChildName);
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

            GameObject child = new GameObject(ShadowChildName);
            child.transform.SetParent(desiredParent, false);
            child.transform.localPosition = Vector3.zero;
            child.transform.localRotation = Quaternion.identity;
            child.transform.localScale = Vector3.one;
            shadowRenderer = child.AddComponent<SpriteRenderer>();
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
        }
    }
}
