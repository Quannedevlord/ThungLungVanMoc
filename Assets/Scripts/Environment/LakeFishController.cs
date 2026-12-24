using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Animates a peaceful school of underwater pixel-art fish swimming smoothly along curved
    /// figure-8 / elliptical patrol paths strictly inside the Spirit Lake interior water bounds,
    /// complete with speed-coupled 2-frame tail wiggle and soft gravel-bed shadows.
    /// </summary>
    [DisallowMultipleComponent]
    public class LakeFishController : MonoBehaviour
    {
        [Serializable]
        public struct FishAgent
        {
            public Transform fishTransform;
            public SpriteRenderer bodySR;
            public SpriteRenderer shadowSR;
            public Sprite frame0;
            public Sprite frame1;
            public Vector2 localCenter;
            public Vector2 localRadii;
            public float angularSpeed;
            public float phase;
            public float figureEightRatio;
            public float speedWaveRate;
            public float depthOffsetY;
            public Color baseTint;
        }

        [SerializeField] private List<FishAgent> fishAgents = new List<FishAgent>();
        [SerializeField] private Vector2 shadowOffset = new Vector2(0.11f, -0.14f);
        [Range(0f, 1f)]
        [SerializeField] private float nightAmount = 0f;

        private float[] _accumPhase;
        private float[] _wiggleClock;

        public int FishCount => fishAgents != null ? fishAgents.Count : 0;

        public void SetAgents(List<FishAgent> agents)
        {
            fishAgents = agents ?? new List<FishAgent>();
            InitClocks();
            EvaluateFish(0f);
        }

        public void SetNightAmount(float value)
        {
            nightAmount = Mathf.Clamp01(value);
            ApplyTint();
        }

        private void Awake()
        {
            InitClocks();
        }

        private void OnEnable()
        {
            InitClocks();
            ApplyTint();
        }

        private void InitClocks()
        {
            int n = fishAgents != null ? fishAgents.Count : 0;
            if (_accumPhase == null || _accumPhase.Length != n)
            {
                _accumPhase = new float[n];
                _wiggleClock = new float[n];
                for (int i = 0; i < n; i++)
                {
                    _accumPhase[i] = fishAgents[i].phase;
                    _wiggleClock[i] = i * 0.37f;
                }
            }
        }

        private void Update()
        {
            if (fishAgents == null || fishAgents.Count == 0) return;
            InitClocks();
            EvaluateFish(Time.deltaTime);
        }

        private void EvaluateFish(float dt)
        {
            float now = Application.isPlaying ? Time.time : 0f;
            for (int i = 0; i < fishAgents.Count; i++)
            {
                FishAgent f = fishAgents[i];
                if (f.fishTransform == null || f.bodySR == null) continue;

                // Natural glide-and-dart speed modulation so fish feel alive, never mechanical
                float speedMod = 0.72f + 0.48f * Mathf.Sin(now * f.speedWaveRate + f.phase * 2.1f);
                _accumPhase[i] += dt * f.angularSpeed * speedMod;
                float a = _accumPhase[i];

                Vector2 pos = EvalPath(f, a);
                Vector2 next = EvalPath(f, a + 0.06f * Mathf.Sign(f.angularSpeed == 0f ? 1f : f.angularSpeed));
                Vector2 vel = next - pos;

                f.fishTransform.localPosition = new Vector3(pos.x, pos.y, 0f);

                if (vel.sqrMagnitude > 1e-6f)
                {
                    float angleDeg = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
                    f.fishTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                    // Keep dorsal lit top side facing up even when swimming left
                    f.bodySR.flipY = vel.x < 0f;
                }

                // Speed-coupled 2-frame tail wiggle
                _wiggleClock[i] += dt * (4.2f + 2.8f * speedMod);
                bool useFrame1 = ((int)_wiggleClock[i] & 1) == 1;
                if (f.frame0 != null && f.frame1 != null)
                    f.bodySR.sprite = useFrame1 ? f.frame1 : f.frame0;

                if (f.shadowSR != null)
                {
                    // Shadow sits slightly offset on the lakebed below the fish in world space (unrotated by flipY)
                    Vector3 worldFish = f.fishTransform.position;
                    f.shadowSR.transform.position = new Vector3(
                        worldFish.x + shadowOffset.x,
                        worldFish.y + shadowOffset.y - f.depthOffsetY,
                        0f);
                    f.shadowSR.transform.rotation = f.fishTransform.rotation;
                }
            }
        }

        private static Vector2 EvalPath(in FishAgent f, float a)
        {
            // Smooth Lissajous / drifting ellipse strictly bounded inside localCenter +- localRadii
            float x = f.localCenter.x + Mathf.Cos(a) * f.localRadii.x;
            float y = f.localCenter.y + Mathf.Sin(a * f.figureEightRatio) * f.localRadii.y;
            return new Vector2(x, y);
        }

        private void ApplyTint()
        {
            if (fishAgents == null) return;
            Color nightMul = new Color(0.56f, 0.72f, 0.94f, 0.78f);
            for (int i = 0; i < fishAgents.Count; i++)
            {
                FishAgent f = fishAgents[i];
                if (f.bodySR == null) continue;
                Color c = f.baseTint.a > 0.01f ? f.baseTint : Color.white;
                f.bodySR.color = Color.Lerp(c, c * nightMul, nightAmount);
            }
        }
    }
}
