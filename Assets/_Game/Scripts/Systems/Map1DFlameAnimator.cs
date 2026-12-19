using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Lightweight pixel-art flame cycler for Map 1D's 8 arena soul braziers & subtle bobbing for floating chasm shards.
    /// </summary>
    [DisallowMultipleComponent]
    public class Map1DFlameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 6.0f;
        [SerializeField] private float phaseOffset;

        private float _timer;

        public void Configure(SpriteRenderer sr, Sprite[] flameFrames, float framesPerSecond, float offset)
        {
            targetRenderer = sr;
            frames = flameFrames;
            fps = Mathf.Max(1f, framesPerSecond);
            phaseOffset = offset;
            if (targetRenderer != null && frames != null && frames.Length > 0)
                targetRenderer.sprite = frames[0];
        }

        private void Start()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
            _timer = phaseOffset;
        }

        private void Update()
        {
            if (targetRenderer == null || frames == null || frames.Length == 0) return;
            _timer += Time.deltaTime * fps;
            int idx = Mathf.FloorToInt(_timer) % frames.Length;
            if (idx < 0) idx += frames.Length;
            targetRenderer.sprite = frames[idx];
        }
    }
}
