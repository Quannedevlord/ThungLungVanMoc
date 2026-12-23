using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Lightweight pixel-art sprite frame cycler for Map 1C's 4 courtyard soul braziers.
    /// Steps cleanly through 4 frames without AnimatorController overhead or strobing.
    /// </summary>
    [DisallowMultipleComponent]
    public class Map1CFlameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 6.2f;
        [SerializeField] private float phaseOffset;

        private float _timer;

        public void Configure(SpriteRenderer sr, Sprite[] flameFrames, float framesPerSecond, float offset)
        {
            targetRenderer = sr;
            frames = flameFrames;
            fps = Mathf.Max(1f, framesPerSecond);
            phaseOffset = offset;
            if (targetRenderer != null && frames != null && frames.Length > 0)
            {
                targetRenderer.sprite = frames[0];
            }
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
