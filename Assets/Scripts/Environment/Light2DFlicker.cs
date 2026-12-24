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
        [SerializeField] private bool isAlwaysLitFire = false;

        private Light2D _light;
        private float _baseIntensity;
        private float _baseOuterRadius;
        private float _seed;
        private float _timeScale = 1f;

        public bool IsAlwaysLitFire => isAlwaysLitFire;

        public void Configure(float intAmp, float radAmp, float speed, bool alwaysLitFire = false)
        {
            intensityAmplitude = intAmp;
            radiusAmplitude = radAmp;
            flickerSpeed = speed;
            isAlwaysLitFire = alwaysLitFire;
        }

        public void SetTimeOfDayScale(float scale)
        {
            _timeScale = isAlwaysLitFire ? 1f : Mathf.Max(0f, scale);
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

            float s = isAlwaysLitFire ? 1f : _timeScale;
            _light.intensity = Mathf.Max(0f, (_baseIntensity + wave * intensityAmplitude) * s);
            _light.pointLightOuterRadius = Mathf.Max(0.2f, _baseOuterRadius * Mathf.Lerp(0.82f, 1.18f, Mathf.Clamp01(s * 0.65f)) + wave * radiusAmplitude);
        }
    }
}
