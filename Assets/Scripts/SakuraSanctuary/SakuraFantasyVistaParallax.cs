using System;
using ThungLungVanMoc.Systems;
using UnityEngine;

namespace ThungLungVanMoc.SakuraSanctuary
{
    /// <summary>
    /// True multi-layered living fantasy sky-world controller for the Northern Cliff Overlook:
    /// - Clean sky &amp; alpine mountain horizon backdrop with camera parallax &amp; smooth Day/Sunset/Night grading
    /// - Three independent drifting cumulus cloud layers (high sky clouds, mid cloud-sea behind islands, foreground billowing cloud-sea)
    /// - Individual real levitating floating sakura sky-island GameObjects that bob &amp; drift gracefully at distinct phases (with child waterfall ParticleSystems)
    /// - Glowing crescent moon &amp; softly twinkling starfield that appear at twilight &amp; night
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SakuraFantasyVistaParallax : MonoBehaviour
    {
        [Serializable]
        public struct FloatingIslandActor
        {
            public Transform islandTransform;
            public SpriteRenderer spriteRenderer;
            public float parallaxFactor;
            public float bobAmplitude;
            public float bobSpeed;
            public float bobPhase;
            public float driftAmplitude;
            public float driftSpeed;
        }

        [Header("Horizon Sky & Mountains")]
        [SerializeField] private Transform skyLayer;
        [SerializeField] private SpriteRenderer[] skyRenderers;

        [Header("Drifting Cloud Layers (Seamless Wrapping)")]
        [SerializeField] private Transform highCloudsLayer;
        [SerializeField] private SpriteRenderer[] highCloudRenderers;
        [SerializeField] private float highCloudSpeed = 0.24f;
        [SerializeField] private float highCloudWrapWidth = 36f;

        [SerializeField] private Transform midCloudSeaLayer;
        [SerializeField] private SpriteRenderer[] midCloudSeaRenderers;
        [SerializeField] private float midCloudSpeed = 0.44f;
        [SerializeField] private float midCloudWrapWidth = 36f;

        [SerializeField] private Transform frontCloudSeaLayer;
        [SerializeField] private SpriteRenderer[] frontCloudSeaRenderers;
        [SerializeField] private float frontCloudSpeed = 0.72f;
        [SerializeField] private float frontCloudWrapWidth = 36f;

        [Header("Independent Levitating Floating Sakura Islands")]
        [SerializeField] private FloatingIslandActor[] floatingIslands;

        [Header("Twilight & Night Celestial Actors")]
        [SerializeField] private Transform celestialLayer;
        [SerializeField] private SpriteRenderer moonRenderer;
        [SerializeField] private SpriteRenderer[] starRenderers;

        private Camera _cam;
        private Vector3 _skyBase, _highCloudBase, _midCloudBase, _frontCloudBase, _celestialBase;
        private Vector3[] _islandBases;
        private float _highDrift, _midDrift, _frontDrift;
        private bool _basesCaptured;

        public void ConfigureLivingVista(
            Transform sky, SpriteRenderer[] skySrs,
            Transform highClouds, SpriteRenderer[] highSrs, float highSpd, float highWrap,
            Transform midClouds, SpriteRenderer[] midSrs, float midSpd, float midWrap,
            Transform frontClouds, SpriteRenderer[] frontSrs, float frontSpd, float frontWrap,
            FloatingIslandActor[] islands,
            Transform celestial, SpriteRenderer moonSr, SpriteRenderer[] starSrs)
        {
            skyLayer = sky;
            skyRenderers = skySrs;

            highCloudsLayer = highClouds;
            highCloudRenderers = highSrs;
            highCloudSpeed = highSpd;
            highCloudWrapWidth = Mathf.Max(12f, highWrap);

            midCloudSeaLayer = midClouds;
            midCloudSeaRenderers = midSrs;
            midCloudSpeed = midSpd;
            midCloudWrapWidth = Mathf.Max(12f, midWrap);

            frontCloudSeaLayer = frontClouds;
            frontCloudSeaRenderers = frontSrs;
            frontCloudSpeed = frontSpd;
            frontCloudWrapWidth = Mathf.Max(12f, frontWrap);

            floatingIslands = islands;
            celestialLayer = celestial;
            moonRenderer = moonSr;
            starRenderers = starSrs;
            _basesCaptured = false;
        }

        private void Start()
        {
            _cam = Camera.main;
            CaptureBases();
        }

        private void CaptureBases()
        {
            if (skyLayer != null) _skyBase = skyLayer.position;
            if (highCloudsLayer != null) _highCloudBase = highCloudsLayer.position;
            if (midCloudSeaLayer != null) _midCloudBase = midCloudSeaLayer.position;
            if (frontCloudSeaLayer != null) _frontCloudBase = frontCloudSeaLayer.position;
            if (celestialLayer != null) _celestialBase = celestialLayer.position;

            if (floatingIslands != null)
            {
                _islandBases = new Vector3[floatingIslands.Length];
                for (int i = 0; i < floatingIslands.Length; i++)
                {
                    if (floatingIslands[i].islandTransform != null)
                        _islandBases[i] = floatingIslands[i].islandTransform.position;
                }
            }
            _basesCaptured = true;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (!_basesCaptured) CaptureBases();
            if (_cam == null) _cam = Camera.main;

            float camX = _cam != null ? _cam.transform.position.x : 0f;
            float dt = Time.deltaTime;
            float t = Time.time;

            // 1. Distant sky & snow-capped mountain range parallax
            if (skyLayer != null)
                skyLayer.position = new Vector3(_skyBase.x + camX * 0.78f, _skyBase.y, _skyBase.z);

            if (celestialLayer != null)
                celestialLayer.position = new Vector3(_celestialBase.x + camX * 0.84f, _celestialBase.y, _celestialBase.z);

            // 2. Three distinct drifting cloud layers scrolling seamlessly across the horizon!
            _highDrift = Mathf.Repeat(_highDrift + dt * highCloudSpeed, highCloudWrapWidth);
            if (highCloudsLayer != null)
            {
                float offset = _highDrift - highCloudWrapWidth * 0.5f;
                highCloudsLayer.position = new Vector3(_highCloudBase.x + camX * 0.66f + offset, _highCloudBase.y, _highCloudBase.z);
            }

            _midDrift = Mathf.Repeat(_midDrift + dt * midCloudSpeed, midCloudWrapWidth);
            if (midCloudSeaLayer != null)
            {
                float offset = _midDrift - midCloudWrapWidth * 0.5f;
                midCloudSeaLayer.position = new Vector3(_midCloudBase.x + camX * 0.46f + offset, _midCloudBase.y, _midCloudBase.z);
            }

            _frontDrift = Mathf.Repeat(_frontDrift + dt * frontCloudSpeed, frontCloudWrapWidth);
            if (frontCloudSeaLayer != null)
            {
                float offset = _frontDrift - frontCloudWrapWidth * 0.5f;
                frontCloudSeaLayer.position = new Vector3(_frontCloudBase.x + camX * 0.24f + offset, _frontCloudBase.y, _frontCloudBase.z);
            }

            // 3. Individual real floating sakura islands bobbing & levitating smoothly!
            if (floatingIslands != null && _islandBases != null)
            {
                for (int i = 0; i < floatingIslands.Length; i++)
                {
                    FloatingIslandActor isl = floatingIslands[i];
                    if (isl.islandTransform == null) continue;
                    Vector3 b = _islandBases[i];
                    float bobY = Mathf.Sin(t * isl.bobSpeed + isl.bobPhase) * isl.bobAmplitude;
                    float swayX = Mathf.Cos(t * isl.driftSpeed + isl.bobPhase * 0.7f) * isl.driftAmplitude;
                    isl.islandTransform.position = new Vector3(
                        b.x + camX * isl.parallaxFactor + swayX,
                        b.y + bobY,
                        b.z);
                }
            }

            ApplyTimeOfDayTints(t);
        }

        private void ApplyTimeOfDayTints(float t)
        {
            float hours = GameTimeOfDayManager.Instance != null ? GameTimeOfDayManager.Instance.TimeHours : 9.5f;
            float h = Mathf.Repeat(hours, 24f);

            Color skyTint, isleTint, cloudHighTint, cloudMidTint, cloudFrontTint;
            float nightFactor;

            if (h >= 5.5f && h < 8.5f)
            {
                float f = (h - 5.5f) / 3.0f;
                skyTint = Color.Lerp(new Color(1.00f, 0.80f, 0.78f, 1f), new Color(1.00f, 0.98f, 0.96f, 1f), f);
                isleTint = Color.Lerp(new Color(0.98f, 0.86f, 0.86f, 1f), Color.white, f);
                cloudHighTint = Color.Lerp(new Color(1.00f, 0.86f, 0.82f, 0.90f), new Color(1.00f, 0.99f, 0.98f, 0.92f), f);
                cloudMidTint = Color.Lerp(new Color(1.00f, 0.84f, 0.80f, 0.94f), new Color(1.00f, 0.98f, 0.97f, 0.95f), f);
                cloudFrontTint = Color.Lerp(new Color(1.00f, 0.88f, 0.84f, 0.96f), new Color(1.00f, 0.99f, 0.98f, 0.96f), f);
                nightFactor = Mathf.Clamp01(1f - f * 1.6f);
            }
            else if (h >= 8.5f && h < 15.5f)
            {
                skyTint = Color.white;
                isleTint = Color.white;
                cloudHighTint = new Color(1.00f, 0.99f, 0.98f, 0.92f);
                cloudMidTint = new Color(1.00f, 0.98f, 0.97f, 0.95f);
                cloudFrontTint = new Color(1.00f, 0.99f, 0.98f, 0.96f);
                nightFactor = 0f;
            }
            else if (h >= 15.5f && h < 19.5f)
            {
                float f = (h - 15.5f) / 4.0f;
                Color sunsetSky = new Color(1.00f, 0.68f, 0.58f, 1f);
                Color nightSky = new Color(0.24f, 0.30f, 0.56f, 1f);
                skyTint = f < 0.5f ? Color.Lerp(Color.white, sunsetSky, f * 2f) : Color.Lerp(sunsetSky, nightSky, (f - 0.5f) * 2f);

                Color sunsetIsle = new Color(1.00f, 0.82f, 0.76f, 1f);
                Color nightIsle = new Color(0.50f, 0.56f, 0.82f, 1f);
                isleTint = f < 0.5f ? Color.Lerp(Color.white, sunsetIsle, f * 2f) : Color.Lerp(sunsetIsle, nightIsle, (f - 0.5f) * 2f);

                Color sunsetCloud = new Color(1.00f, 0.78f, 0.68f, 0.95f);
                Color nightCloud = new Color(0.46f, 0.52f, 0.78f, 0.88f);
                Color c = f < 0.5f ? Color.Lerp(Color.white, sunsetCloud, f * 2f) : Color.Lerp(sunsetCloud, nightCloud, (f - 0.5f) * 2f);
                cloudHighTint = new Color(c.r, c.g, c.b, c.a * 0.90f);
                cloudMidTint = new Color(c.r, c.g, c.b, c.a * 0.94f);
                cloudFrontTint = c;
                nightFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, f));
            }
            else
            {
                skyTint = new Color(0.24f, 0.30f, 0.56f, 1f);
                isleTint = new Color(0.50f, 0.56f, 0.82f, 1f);
                cloudHighTint = new Color(0.46f, 0.52f, 0.78f, 0.82f);
                cloudMidTint = new Color(0.44f, 0.50f, 0.76f, 0.86f);
                cloudFrontTint = new Color(0.48f, 0.54f, 0.80f, 0.90f);
                nightFactor = 1f;
            }

            SetTint(skyRenderers, skyTint);
            SetTint(highCloudRenderers, cloudHighTint);
            SetTint(midCloudSeaRenderers, cloudMidTint);
            SetTint(frontCloudSeaRenderers, cloudFrontTint);

            if (floatingIslands != null)
            {
                for (int i = 0; i < floatingIslands.Length; i++)
                {
                    if (floatingIslands[i].spriteRenderer != null)
                        floatingIslands[i].spriteRenderer.color = isleTint;
                }
            }

            if (moonRenderer != null)
            {
                float moonA = Mathf.Clamp01(nightFactor * 1.1f);
                moonRenderer.color = new Color(1.00f, 0.97f, 0.86f, moonA);
            }

            if (starRenderers != null)
            {
                for (int i = 0; i < starRenderers.Length; i++)
                {
                    SpriteRenderer st = starRenderers[i];
                    if (st == null) continue;
                    float twinkle = 0.55f + 0.45f * Mathf.Sin(t * (1.8f + (i % 5) * 0.45f) + i * 1.7f);
                    st.color = new Color(0.96f, 0.98f, 1.00f, nightFactor * twinkle * 0.92f);
                }
            }
        }

        private static void SetTint(SpriteRenderer[] srs, Color col)
        {
            if (srs == null) return;
            for (int i = 0; i < srs.Length; i++)
                if (srs[i] != null) srs[i].color = col;
        }
    }
}
