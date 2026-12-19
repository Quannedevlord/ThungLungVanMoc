using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Subtle slow sine bobbing for distant floating corrupted rock shards around Map 1D's abyss perimeter.
    /// </summary>
    [DisallowMultipleComponent]
    public class Map1DFloatingShard : MonoBehaviour
    {
        [SerializeField] private float amplitude = 0.22f;
        [SerializeField] private float speed = 0.55f;
        [SerializeField] private float phase;

        private Vector3 _baseLocalPos;

        public void Configure(float bobAmp, float bobSpeed, float phaseOffset)
        {
            amplitude = bobAmp;
            speed = bobSpeed;
            phase = phaseOffset;
        }

        private void Start()
        {
            _baseLocalPos = transform.localPosition;
        }

        private void Update()
        {
            float y = Mathf.Sin(Time.time * speed + phase) * amplitude;
            transform.localPosition = _baseLocalPos + new Vector3(0f, y, 0f);
        }
    }
}
