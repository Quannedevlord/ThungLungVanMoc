using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.SakuraSanctuary
{
    /// <summary>
    /// Coordinates gentle dappled sunlit rays through cherry blossom canopies by day,
    /// golden-rose glow during sunset, and warm lanterns + drifting meadow fireflies at dusk/night.
    /// Zero dark vignette or gloomy corner overlays — purely airy, bright, serene fantasy mood!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SakuraSanctuaryAtmosphere : MonoBehaviour
    {
        [SerializeField] private Vector3[] sunbeamWorldPositions;
        [SerializeField] private ParticleSystem nightFirefliesPs;
        [SerializeField] private ParticleSystem sunlitPollenPs;
        [SerializeField] private Light2D[] lanternLights;
        [SerializeField] private SpriteRenderer[] lanternHalos;

        private Transform[] _shaftTrs;
        private SpriteRenderer[] _shaftSrs;
        private Vector3[] _shaftBases;
        private float[] _shaftPhases;
        private Texture2D _shaftTex;
        private Sprite _shaftSprite;
        private Material _shaftMat;
        private float[] _lanternBaseIntensities;

        public void Configure(
            Vector3[] shaftPositions,
            ParticleSystem fireflies,
            ParticleSystem pollen,
            Light2D[] lanterns,
            SpriteRenderer[] halos)
        {
            sunbeamWorldPositions = shaftPositions;
            nightFirefliesPs = fireflies;
            sunlitPollenPs = pollen;
            lanternLights = lanterns;
            lanternHalos = halos;
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            BuildSoftSunbeams();

            if (lanternLights != null)
            {
                _lanternBaseIntensities = new float[lanternLights.Length];
                for (int i = 0; i < lanternLights.Length; i++)
                    _lanternBaseIntensities[i] = lanternLights[i] != null ? lanternLights[i].intensity : 0.72f;
            }
        }

        private void OnDestroy()
        {
            if (_shaftMat != null) Destroy(_shaftMat);
            if (_shaftSprite != null) Destroy(_shaftSprite);
            if (_shaftTex != null) Destroy(_shaftTex);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            float t = Time.time;
            float hours = GameTimeOfDayManager.Instance != null ? GameTimeOfDayManager.Instance.TimeHours : 9.5f;
            float h = Mathf.Repeat(hours, 24f);

            // Compute smooth day-sunbeam visibility, warm golden sunset shift, and night firefly/lantern factor
            float nightFactor = (h >= 19.2f || h < 5.4f) ? 1f
                : (h >= 17.5f ? Mathf.Clamp01((h - 17.5f) / 1.7f)
                : (h < 6.6f ? Mathf.Clamp01((6.6f - h) / 1.2f) : 0f));

            float sunsetFactor = (h >= 15.8f && h <= 19.2f)
                ? Mathf.Sin(Mathf.Clamp01((h - 15.8f) / 3.4f) * Mathf.PI)
                : (h >= 5.5f && h <= 8.0f ? Mathf.Sin(Mathf.Clamp01((h - 5.5f) / 2.5f) * Mathf.PI) * 0.7f : 0f);

            float sunStrength = Mathf.Clamp01(1f - nightFactor * 1.15f);

            // 1. Animate soft sunlit shafts drifting gently through cherry blossom foliage
            if (_shaftTrs != null)
            {
                Color dayRay = new Color(1.00f, 0.96f, 0.82f, 1f);
                Color sunsetRay = new Color(1.00f, 0.78f, 0.66f, 1f);
                Color rayCol = Color.Lerp(dayRay, sunsetRay, sunsetFactor);

                for (int i = 0; i < _shaftTrs.Length; i++)
                {
                    if (_shaftTrs[i] == null || _shaftSrs[i] == null) continue;
                    float p = _shaftPhases[i];
                    float drift = Mathf.Sin(t * 0.28f + p) * 0.42f;
                    _shaftTrs[i].position = _shaftBases[i] + new Vector3(drift, 0f, 0f);
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 0.56f + p * 1.3f);
                    float alpha = sunStrength * (0.14f + 0.10f * pulse + 0.06f * sunsetFactor);
                    _shaftSrs[i].color = new Color(rayCol.r, rayCol.g, rayCol.b, alpha);
                }
            }

            // 2. Warm stone & paper lanterns glow softly by day and shine cozily at sunset/night (subtle candle halo, never blinding!)
            float lanternMult = Mathf.Lerp(0.32f, 1.38f, Mathf.Max(nightFactor, sunsetFactor * 0.68f));
            if (lanternLights != null && _lanternBaseIntensities != null)
            {
                for (int i = 0; i < lanternLights.Length; i++)
                {
                    Light2D l = lanternLights[i];
                    if (l == null) continue;
                    float flicker = 0.95f + 0.05f * Mathf.Sin(t * 3.8f + i * 1.7f);
                    l.intensity = _lanternBaseIntensities[i] * lanternMult * flicker;
                }
            }
            if (lanternHalos != null)
            {
                float haloAlpha = Mathf.Lerp(0.10f, 0.36f, Mathf.Max(nightFactor, sunsetFactor * 0.65f));
                for (int i = 0; i < lanternHalos.Length; i++)
                {
                    if (lanternHalos[i] == null) continue;
                    Color c = lanternHalos[i].color;
                    c.a = haloAlpha * (0.94f + 0.06f * Mathf.Sin(t * 3.2f + i * 1.3f));
                    lanternHalos[i].color = c;
                }
            }

            // 3. Toggle golden fireflies magically at dusk/night & golden pollen by day!
            if (nightFirefliesPs != null)
            {
                bool wantFireflies = nightFactor > 0.25f || sunsetFactor > 0.55f;
                var em = nightFirefliesPs.emission;
                em.rateOverTime = wantFireflies ? Mathf.Lerp(8f, 26f, nightFactor) : 0f;
                if (wantFireflies && !nightFirefliesPs.isPlaying) nightFirefliesPs.Play();
            }
            if (sunlitPollenPs != null)
            {
                var em = sunlitPollenPs.emission;
                em.rateOverTime = sunStrength * 18f;
                if (sunStrength > 0.1f && !sunlitPollenPs.isPlaying) sunlitPollenPs.Play();
            }
        }

        private void BuildSoftSunbeams()
        {
            if (sunbeamWorldPositions == null || sunbeamWorldPositions.Length == 0) return;

            _shaftSprite = CreateSilkySunbeamSprite();
            Shader addSh = Shader.Find("ThungLungVanMoc/2D/Map1C_AdditiveParticle") ?? Shader.Find("Sprites/Default");
            if (addSh != null) _shaftMat = new Material(addSh);

            int n = sunbeamWorldPositions.Length;
            _shaftTrs = new Transform[n];
            _shaftSrs = new SpriteRenderer[n];
            _shaftBases = new Vector3[n];
            _shaftPhases = new float[n];

            for (int i = 0; i < n; i++)
            {
                GameObject go = new GameObject($"SakuraSunbeam_{i:00}");
                go.transform.SetParent(transform, false);
                go.transform.position = sunbeamWorldPositions[i];
                go.transform.localScale = new Vector3(2.25f + (i % 3) * 0.45f, 2.85f + (i % 2) * 0.45f, 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _shaftSprite;
                if (_shaftMat != null) sr.sharedMaterial = _shaftMat;
                sr.color = new Color(1.00f, 0.96f, 0.82f, 0.18f);
                sr.sortingLayerName = "Canopy";
                sr.sortingOrder = 10;

                _shaftTrs[i] = go.transform;
                _shaftSrs[i] = sr;
                _shaftBases[i] = sunbeamWorldPositions[i];
                _shaftPhases[i] = i * 1.43f;
            }
        }

        private Sprite CreateSilkySunbeamSprite()
        {
            const int w = 128;
            const int h = 256;
            _shaftTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                float vertFade = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(v * Mathf.PI)), 0.72f) * (0.48f + 0.52f * v);
                float centerU = Mathf.Lerp(0.74f, 0.26f, v);
                float halfW = Mathf.Lerp(0.24f, 0.14f, v);

                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    float dist = Mathf.Abs(u - centerU) / halfW;
                    float core = Mathf.Exp(-dist * dist * 2.2f);
                    float ribbon = 0.76f + 0.24f * Mathf.Sin((u - centerU) * 34f);
                    float edge = Mathf.SmoothStep(0f, 0.08f, u) * Mathf.SmoothStep(1f, 0.92f, u);
                    px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(core * vertFade * ribbon * edge));
                }
            }

            _shaftTex.SetPixels(px);
            _shaftTex.Apply(false, false);
            return Sprite.Create(_shaftTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}
