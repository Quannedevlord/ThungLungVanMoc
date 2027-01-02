using UnityEngine;

namespace ThungLungVanMoc.SakuraSanctuary
{
    /// <summary>
    /// Gently swings the hanging glass wind-chime bells and paper tanzaku strips under each WindChimePergola
    /// like real wind-driven pendulums with subtle spring gust variation and per-chime phase offset.
    /// </summary>
    public sealed class SakuraWindChimeSway : MonoBehaviour
    {
        [SerializeField] private Transform[] chimePendulums;
        [SerializeField] private float swaySpeed = 1.85f;
        [SerializeField] private float maxAngleDegrees = 9.5f;
        [SerializeField] private float gustSpeed = 0.55f;

        private float _worldPhase;

        public void Configure(Transform[] pendulums, float speed = 1.85f, float maxAngle = 9.5f)
        {
            chimePendulums = pendulums;
            swaySpeed = speed;
            maxAngleDegrees = maxAngle;
        }

        private void Awake()
        {
            Vector3 p = transform.position;
            _worldPhase = p.x * 0.67f + p.y * 0.41f;
        }

        private void Update()
        {
            if (chimePendulums == null || chimePendulums.Length == 0) return;

            float t = Time.time;
            // Gentle spring breeze waves — stronger gusts followed by soft calm rests
            float gust = 0.58f + 0.42f * Mathf.Sin(t * gustSpeed + _worldPhase * 0.5f);

            for (int i = 0; i < chimePendulums.Length; i++)
            {
                Transform tr = chimePendulums[i];
                if (tr == null) continue;

                float phase = _worldPhase + i * 1.45f;
                float primary = Mathf.Sin(t * swaySpeed + phase);
                float harmonic = Mathf.Sin(t * (swaySpeed * 2.13f) + phase * 1.3f) * 0.24f;
                // Slight constant eastward breeze lean (+2.2 deg) matching falling sakura petal drift!
                float angle = (primary + harmonic) * maxAngleDegrees * gust + 2.2f * gust;
                tr.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }
}
