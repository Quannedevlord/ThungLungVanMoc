using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Controls the Crystal Spirit Mirror Lake surface mood &amp; Night Moonlight Reflection.
    /// Approach A: Keeps Map 1A daytime by default (nightAmount = 0) while exposing a live
    /// Inspector slider and SetNightAmount(float) API ready for a future Day/Night cycle.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class SpiritLakeController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private SpriteRenderer bedRenderer;
        [SerializeField] private SpriteRenderer surfaceRenderer;
        [SerializeField] private LakeWaterReflector waterReflector;
        [SerializeField] private LakeFishController fishController;

        [Header("Night & Moonlight Reflection (0 = Daytime, 1 = Moonlit Night)")]
        [Range(0f, 1f)]
        [SerializeField] private float nightAmount = 0f;

        [Range(0f, 2f)]
        [SerializeField] private float moonlightStrength = 1.20f;

        [Tooltip("Offset of reflected crescent moon relative to this lake's world position.")]
        [SerializeField] private Vector2 moonLocalOffset = new Vector2(-0.75f, 0.55f);

        [Range(0.25f, 2.0f)]
        [SerializeField] private float moonRadius = 0.88f;

        private MaterialPropertyBlock _surfaceMpb;

        private static readonly int NightAmountId = Shader.PropertyToID("_NightAmount");
        private static readonly int MoonlightStrengthId = Shader.PropertyToID("_MoonlightStrength");
        private static readonly int MoonCenterId = Shader.PropertyToID("_MoonCenter");
        private static readonly int MoonRadiusId = Shader.PropertyToID("_MoonRadius");

        public float NightAmount => nightAmount;

        public void Configure(
            SpriteRenderer bed,
            SpriteRenderer surface,
            LakeWaterReflector reflector,
            LakeFishController fish,
            float initialNightAmount = 0f)
        {
            bedRenderer = bed;
            surfaceRenderer = surface;
            waterReflector = reflector;
            fishController = fish;
            nightAmount = Mathf.Clamp01(initialNightAmount);
            ApplyVisualState();
        }

        /// <summary>
        /// Sets the lake's day/night transition (0 = sunlit crystal daytime, 1 = moonlit starry night).
        /// Safe to call every frame from a future Day/Night cycle manager.
        /// </summary>
        public void SetNightAmount(float value)
        {
            nightAmount = Mathf.Clamp01(value);
            ApplyVisualState();
        }

        private void OnEnable()
        {
            ApplyVisualState();
        }

        private void OnValidate()
        {
            nightAmount = Mathf.Clamp01(nightAmount);
            ApplyVisualState();
        }

        private void LateUpdate()
        {
            // Keep world-space moon position synced if the lake is ever moved in Editor
            if (!Application.isPlaying)
                ApplyVisualState();
        }

        public void ApplyVisualState()
        {
            if (bedRenderer != null)
            {
                bedRenderer.color = Color.Lerp(Color.white, new Color(0.36f, 0.48f, 0.72f, 1f), nightAmount);
            }

            if (surfaceRenderer != null)
            {
                if (_surfaceMpb == null) _surfaceMpb = new MaterialPropertyBlock();
                surfaceRenderer.GetPropertyBlock(_surfaceMpb);
                _surfaceMpb.SetFloat(NightAmountId, nightAmount);
                _surfaceMpb.SetFloat(MoonlightStrengthId, moonlightStrength);
                Vector3 wp = transform.position;
                _surfaceMpb.SetVector(MoonCenterId, new Vector4(wp.x + moonLocalOffset.x, wp.y + moonLocalOffset.y, 0f, 0f));
                _surfaceMpb.SetFloat(MoonRadiusId, moonRadius);
                surfaceRenderer.SetPropertyBlock(_surfaceMpb);
            }

            if (waterReflector != null)
            {
                waterReflector.SetNightAmount(nightAmount);
            }

            if (fishController != null)
            {
                fishController.SetNightAmount(nightAmount);
            }
        }
    }
}
