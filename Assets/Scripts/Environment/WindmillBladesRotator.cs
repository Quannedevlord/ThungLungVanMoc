using UnityEngine;
using UnityEngine.Rendering;

namespace ThungLungVanMoc.Environment
{
    /// <summary>
    /// Smoothly rotates medieval windmill sail blades with organic wind gust ebb-and-flow
    /// and projects a live synchronized foreshortened rotating shadow onto the ground below.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WindmillBladesRotator : MonoBehaviour
    {
        [Header("Rotation & Wind Feel")]
        [SerializeField] private float degreesPerSecond = 34f;
        [SerializeField] private bool clockwise = true;
        [Range(0f, 0.45f)]
        [SerializeField] private float windGustStrength = 0.18f;
        [SerializeField] private float initialAngleOffset = 22f;

        [Header("Projected Ground Blade Shadow")]
        [SerializeField] private bool castBladeShadow = true;
        [SerializeField] private Material shadowReferenceMaterial;
        [SerializeField] private Transform towerVisual;
        [SerializeField] private float towerGroundOffsetY = 0.3125f;
        [SerializeField] private string shadowSortingLayer = "GroundDetail";
        [SerializeField] private int shadowSortingOrder = 5;
        [Range(0f, 1f)]
        [SerializeField] private float bladeShadowOpacity = 0.58f;

        private static readonly int SkewXId = Shader.PropertyToID("_SkewX");
        private static readonly int ShadowScaleYId = Shader.PropertyToID("_ShadowScaleY");
        private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
        private static readonly int ShadowIntensityId = Shader.PropertyToID("_ShadowIntensity");
        private static readonly int GlobalNightAmountId = Shader.PropertyToID("_GlobalNightAmount");

        private SpriteRenderer _bladesSr;
        private Transform _shadowProjRoot;
        private SpriteRenderer _shadowSr;
        private float _windPhase;
        private float _currentAngleZ;

        private void Awake()
        {
            _bladesSr = GetComponent<SpriteRenderer>();
            _windPhase = (transform.position.x * 0.37f + transform.position.y * 0.23f);
            _currentAngleZ = transform.localEulerAngles.z;
            if (Mathf.Abs(_currentAngleZ) < 0.01f && Mathf.Abs(initialAngleOffset) > 0.01f)
            {
                _currentAngleZ = clockwise ? -initialAngleOffset : initialAngleOffset;
                transform.localRotation = Quaternion.Euler(0f, 0f, _currentAngleZ);
            }
        }

        private void OnEnable()
        {
            if (Application.isPlaying && castBladeShadow)
            {
                EnsureRuntimeBladeShadow();
                SyncBladeShadow();
            }
        }

        private void OnDisable()
        {
            if (_shadowProjRoot != null)
            {
                _shadowProjRoot.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_shadowProjRoot != null)
            {
                Destroy(_shadowProjRoot.gameObject);
                _shadowProjRoot = null;
                _shadowSr = null;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float t = Time.time + _windPhase;
            float gust = 1f + windGustStrength * (0.68f * Mathf.Sin(t * 0.48f) + 0.32f * Mathf.Sin(t * 1.23f + 1.1f));
            float dir = clockwise ? -1f : 1f;
            _currentAngleZ = Mathf.Repeat(_currentAngleZ + dir * degreesPerSecond * gust * dt, 360f);
            transform.localRotation = Quaternion.Euler(0f, 0f, _currentAngleZ);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || !castBladeShadow) return;
            SyncBladeShadow();
        }

        public void ConfigureRuntime(
            Material shadowRefMat,
            Transform visualRef,
            float groundOffsetY,
            float speedDegPerSec = 34f)
        {
            shadowReferenceMaterial = shadowRefMat;
            towerVisual = visualRef;
            towerGroundOffsetY = groundOffsetY;
            degreesPerSecond = speedDegPerSec;
        }

        private void EnsureRuntimeBladeShadow()
        {
            if (_shadowProjRoot != null)
            {
                _shadowProjRoot.gameObject.SetActive(true);
                return;
            }
            if (_bladesSr == null) _bladesSr = GetComponent<SpriteRenderer>();
            if (_bladesSr == null || _bladesSr.sprite == null) return;

            SortingGroup sg = GetComponentInParent<SortingGroup>();
            Transform hostParent = (sg != null && sg.transform.parent != null) ? sg.transform.parent : transform.parent;

            GameObject projGo = new GameObject($"_CastShadow_Blades_{(transform.parent != null ? transform.parent.name : name)}");
            projGo.hideFlags = HideFlags.DontSave;
            if (hostParent != null) projGo.transform.SetParent(hostParent, true);
            _shadowProjRoot = projGo.transform;

            GameObject spriteGo = new GameObject("SpinningSilhouette");
            spriteGo.transform.SetParent(_shadowProjRoot, false);
            _shadowSr = spriteGo.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = _bladesSr.sprite;
            _shadowSr.sortingLayerName = shadowSortingLayer;
            _shadowSr.sortingOrder = shadowSortingOrder;
            _shadowSr.spriteSortPoint = SpriteSortPoint.Center;
            Shader defaultShader = Shader.Find("Sprites/Default");
            if (defaultShader != null)
            {
                _shadowSr.sharedMaterial = new Material(defaultShader) { hideFlags = HideFlags.DontSave };
            }
        }

        private void SyncBladeShadow()
        {
            if (_shadowProjRoot == null || _shadowSr == null || _bladesSr == null) return;

            float skewX = 0.61f;
            float scaleY = -0.30f;
            float intensity = 0.72f;
            Color tint = new Color(0.08f, 0.15f, 0.19f, 1f);

            if (shadowReferenceMaterial != null)
            {
                if (shadowReferenceMaterial.HasProperty(SkewXId)) skewX = shadowReferenceMaterial.GetFloat(SkewXId);
                if (shadowReferenceMaterial.HasProperty(ShadowScaleYId)) scaleY = shadowReferenceMaterial.GetFloat(ShadowScaleYId);
                if (shadowReferenceMaterial.HasProperty(ShadowIntensityId)) intensity = shadowReferenceMaterial.GetFloat(ShadowIntensityId);
                if (shadowReferenceMaterial.HasProperty(ShadowColorId))
                {
                    Color sc = shadowReferenceMaterial.GetColor(ShadowColorId);
                    tint = new Color(sc.r * 0.42f, sc.g * 0.42f, sc.b * 0.42f, 1f);
                }
            }

            float nightAmt = Mathf.Clamp01(Shader.GetGlobalFloat(GlobalNightAmountId));
            float alpha = Mathf.Clamp01(intensity * 0.46f * bladeShadowOpacity * (1f - nightAmt * 0.50f));

            Vector3 hubWS = transform.position;
            float groundY = towerVisual != null
                ? (towerVisual.position.y + towerGroundOffsetY * Mathf.Abs(towerVisual.lossyScale.y))
                : (hubWS.y - 2.31f);
            float hubHeight = Mathf.Max(0.1f, hubWS.y - groundY);

            // Exact hub ground projection matching PixelProjectedShadow.shader!
            _shadowProjRoot.position = new Vector3(
                hubWS.x + hubHeight * skewX,
                groundY + hubHeight * scaleY,
                hubWS.z);

            Vector3 srcScale = transform.lossyScale;
            float projScaleY = Mathf.Abs(scaleY) < 0.05f ? -0.25f : scaleY;
            _shadowProjRoot.localScale = new Vector3(srcScale.x, srcScale.y * projScaleY, 1f);

            _shadowSr.transform.localRotation = transform.localRotation;
            _shadowSr.sprite = _bladesSr.sprite;
            _shadowSr.enabled = _bladesSr.enabled && alpha > 0.01f;
            _shadowSr.color = new Color(tint.r, tint.g, tint.b, alpha);
        }
    }
}
