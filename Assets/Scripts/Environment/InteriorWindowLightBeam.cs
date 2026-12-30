using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Drives soft feathered indoor window light shafts (synced live with GameTimeOfDayManager + Inn sunrise flourish),
    /// cozy multi-frame hearth fire / bubbling cauldron / wall sconce animations, and safe 9-axis indoor dust/ember motes.
    /// ZERO ??/??= on UnityEngine.Object.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InteriorWindowLightBeam : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer beamRenderer;
        [SerializeField] private float baseAlpha = 0.56f;
        [SerializeField] private bool isEmeraldApothecaryTint;

        private float _sunriseBoost;
        private float _phase;

        public void Configure(SpriteRenderer sr, float alpha = 0.56f, bool emeraldTint = false)
        {
            beamRenderer = sr;
            baseAlpha = Mathf.Clamp(alpha, 0.1f, 1f);
            isEmeraldApothecaryTint = emeraldTint;
        }

        public void TriggerSunriseFlourish(float duration = 1.6f)
        {
            _sunriseBoost = Mathf.Max(_sunriseBoost, Mathf.Clamp(duration, 0.4f, 3.0f));
        }

        private void Awake()
        {
            if (beamRenderer == null) beamRenderer = GetComponent<SpriteRenderer>();
            _phase = transform.position.x * 0.63f + transform.position.y * 0.37f;
        }

        private void Update()
        {
            if (!Application.isPlaying || beamRenderer == null) return;

            if (_sunriseBoost > 0f)
                _sunriseBoost = Mathf.Max(0f, _sunriseBoost - Time.unscaledDeltaTime);

            TimePeriod period = GameTimeOfDayManager.Instance != null
                ? GameTimeOfDayManager.Instance.CurrentPeriod
                : TimePeriod.Trua;

            Color targetCol;
            float periodAlpha;
            switch (period)
            {
                case TimePeriod.Sang:
                    targetCol = isEmeraldApothecaryTint
                        ? new Color(0.84f, 1.00f, 0.84f, 1f)
                        : new Color(1.00f, 0.92f, 0.68f, 1f);
                    periodAlpha = baseAlpha * 1.08f;
                    break;
                case TimePeriod.Chieu:
                    targetCol = isEmeraldApothecaryTint
                        ? new Color(0.95f, 0.88f, 0.66f, 1f)
                        : new Color(1.00f, 0.78f, 0.50f, 1f);
                    periodAlpha = baseAlpha * 0.96f;
                    break;
                case TimePeriod.Toi:
                    targetCol = isEmeraldApothecaryTint
                        ? new Color(0.52f, 0.82f, 0.86f, 1f)
                        : new Color(0.54f, 0.70f, 0.96f, 1f);
                    periodAlpha = baseAlpha * 0.38f;
                    break;
                default: // Trua
                    targetCol = isEmeraldApothecaryTint
                        ? new Color(0.86f, 1.00f, 0.88f, 1f)
                        : new Color(1.00f, 0.95f, 0.78f, 1f);
                    periodAlpha = baseAlpha;
                    break;
            }

            if (_sunriseBoost > 0f)
            {
                float boostT = Mathf.Clamp01(_sunriseBoost / 1.4f);
                targetCol = Color.Lerp(targetCol, new Color(1.00f, 0.94f, 0.62f, 1f), boostT * 0.8f);
                periodAlpha += boostT * 0.28f;
            }

            float shimmer = 0.92f + 0.08f * Mathf.Sin(Time.unscaledTime * 1.35f + _phase);
            targetCol.a = Mathf.Clamp01(periodAlpha * shimmer);
            beamRenderer.color = targetCol;
        }
    }

    /// <summary>
    /// Lightweight multi-frame sprite animator for 4-frame crackling hearth fires, 4-frame bubbling cauldrons,
    /// and 2-frame flickering wall sconces inside cutaway Map 1A interiors.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InteriorSpriteLoopAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 7.5f;

        private float _t;
        private float _offset;

        public void Configure(SpriteRenderer sr, Sprite[] animFrames, float framesPerSec = 7.5f)
        {
            targetRenderer = sr;
            frames = animFrames;
            fps = Mathf.Max(1f, framesPerSec);
        }

        private void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
            _offset = Mathf.Abs(transform.position.x * 0.29f + transform.position.y * 0.17f);
        }

        private void Update()
        {
            if (!Application.isPlaying || targetRenderer == null || frames == null || frames.Length == 0) return;
            _t += Time.unscaledDeltaTime;
            int idx = Mathf.FloorToInt((_t + _offset) * fps) % frames.Length;
            Sprite sp = frames[idx];
            if (sp != null) targetRenderer.sprite = sp;
        }
    }
}
