using UnityEngine;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Reusable Chapter 2 Whispering Woods ambient particle controller:
    /// - Drifting Void Mist wisps, sickly-emerald corrupted spores, and falling dead-forest ash/leaves.
    /// - Strictly enforces ParticleSystemCurveMode.TwoConstants on ALL 9 VelocityOverLifetime axes (Unity 6 clean).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Chapter2ForestAtmosphereFX : MonoBehaviour
    {
        [SerializeField] private ParticleSystem voidMistDrifts;
        [SerializeField] private ParticleSystem corruptedSpores;
        [SerializeField] private ParticleSystem fallingWitheredLeaves;
        [SerializeField] private Vector2 areaSize = new Vector2(44f, 36f);

        public void Configure(ParticleSystem mist, ParticleSystem spores, ParticleSystem leaves, Vector2 worldAreaSize)
        {
            voidMistDrifts = mist;
            corruptedSpores = spores;
            fallingWitheredLeaves = leaves;
            areaSize = worldAreaSize;
            ApplyAll();
        }

        private void Start()
        {
            ApplyAll();
        }

        private void ApplyAll()
        {
            ConfigureSystem(
                voidMistDrifts,
                rate: 8f,
                lifeMin: 4.5f, lifeMax: 7.5f,
                sizeMin: 0.45f, sizeMax: 0.95f,
                colA: new Color(0.26f, 0.40f, 0.44f, 0.16f),
                colB: new Color(0.36f, 0.24f, 0.48f, 0.14f),
                vx: new Vector2(0.28f, 0.65f),
                vy: new Vector2(-0.08f, 0.14f));

            ConfigureSystem(
                corruptedSpores,
                rate: 16f,
                lifeMin: 2.8f, lifeMax: 5.2f,
                sizeMin: 0.06f, sizeMax: 0.14f,
                colA: new Color(0.36f, 0.92f, 0.54f, 0.72f),
                colB: new Color(0.68f, 0.40f, 0.94f, 0.62f),
                vx: new Vector2(-0.18f, 0.26f),
                vy: new Vector2(0.10f, 0.36f));

            ConfigureSystem(
                fallingWitheredLeaves,
                rate: 7f,
                lifeMin: 3.4f, lifeMax: 5.8f,
                sizeMin: 0.09f, sizeMax: 0.16f,
                colA: new Color(0.30f, 0.38f, 0.32f, 0.68f),
                colB: new Color(0.42f, 0.32f, 0.44f, 0.62f),
                vx: new Vector2(0.22f, 0.56f),
                vy: new Vector2(-0.48f, -0.22f));
        }

        private void ConfigureSystem(
            ParticleSystem ps,
            float rate,
            float lifeMin, float lifeMax,
            float sizeMin, float sizeMax,
            Color colA, Color colB,
            Vector2 vx, Vector2 vy)
        {
            if (ps == null) return;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(areaSize.x, areaSize.y, 0.1f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(vx.x, vx.y);
            vel.y = new ParticleSystem.MinMaxCurve(vy.x, vy.y);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            if (Application.isPlaying) ps.Play();
        }
    }
}
