using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Gently pulses a Light2D's intensity and radius to emulate a living campfire flame or cozy lantern/window glow.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light2D))]
    public class Light2DFlicker : MonoBehaviour
    {
        [SerializeField] private float intensityAmplitude = 0.14f;
        [SerializeField] private float radiusAmplitude = 0.22f;
        [SerializeField] private float flickerSpeed = 6.5f;

        private Light2D _light;
        private float _baseIntensity;
        private float _baseOuterRadius;
        private float _seed;

        public void Configure(float intAmp, float radAmp, float speed)
        {
            intensityAmplitude = intAmp;
            radiusAmplitude = radAmp;
            flickerSpeed = speed;
        }

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _baseIntensity = _light.intensity;
            _baseOuterRadius = _light.pointLightOuterRadius;
            _seed = transform.position.x * 1.73f + transform.position.y * 2.11f;
        }

        private void Update()
        {
            if (_light == null) return;
            float t = Time.time * flickerSpeed + _seed;
            float wave = Mathf.Sin(t) * 0.55f
                       + Mathf.Sin(t * 2.17f + 1.3f) * 0.30f
                       + Mathf.Sin(t * 3.83f + 2.7f) * 0.15f;

            _light.intensity = Mathf.Max(0f, _baseIntensity + wave * intensityAmplitude);
            _light.pointLightOuterRadius = Mathf.Max(0.2f, _baseOuterRadius + wave * radiusAmplitude);
        }
    }
}
