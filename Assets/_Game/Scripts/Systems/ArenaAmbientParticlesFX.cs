using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Map 1D Boss Sanctum atmospheric particle controller:
    /// - Abyssal chasm rising violet embers & cool cyan-teal spirit wisps around the outer drop-offs.
    /// - Low-density drifting ambient magenta spores & dark ash flecks (keeps combat center crystal clear).
    /// - South Teleport Pedestal rim-spiraling sparks.
    /// - North Boss Shrine subtle rising arcane wisps + 8 perimeter brazier soul embers + crystal sparks.
    /// EVERY VelocityOverLifetime axis strictly uses ParticleSystemCurveMode.TwoConstants.
    /// </summary>
    [DisallowMultipleComponent]
    public class ArenaAmbientParticlesFX : MonoBehaviour
    {
        [SerializeField] private ParticleSystem chasmEmbersSystem;
        [SerializeField] private ParticleSystem chasmWispsWestSystem;
        [SerializeField] private ParticleSystem chasmWispsEastSystem;
        [SerializeField] private ParticleSystem ambientSporesSystem;
        [SerializeField] private ParticleSystem ambientAshSystem;
        [SerializeField] private ParticleSystem southDaisSparksSystem;
        [SerializeField] private ParticleSystem northShrineWispsSystem;
        [SerializeField] private ParticleSystem[] brazierEmberSystems;
        [SerializeField] private Vector3[] brazierPositions;
        [SerializeField] private ParticleSystem[] crystalSparkSystems;
        [SerializeField] private Vector3[] crystalPositions;

        [SerializeField] private Vector3 southDaisCenter = new Vector3(0.5f, -4.15f, 0f);
        [SerializeField] private Vector3 northShrineCenter = new Vector3(0.5f, 5.85f, 0f);

        private void Start()
        {
            ConfigureChasmEmbers();
            ConfigureChasmWisps(chasmWispsWestSystem, new Vector3(-12.2f, -2.5f, 0f));
            ConfigureChasmWisps(chasmWispsEastSystem, new Vector3( 13.2f, -2.5f, 0f));
            ConfigureAmbientSpores();
            ConfigureAmbientAsh();
            ConfigureSouthDaisSparks();
            ConfigureNorthShrineWisps();
            ConfigureBraziers();
            ConfigureCrystals();
        }

        public void ConfigureAll(
            ParticleSystem chasmEmbers, ParticleSystem wWisps, ParticleSystem eWisps,
            ParticleSystem midSpores, ParticleSystem ash,
            ParticleSystem daisSparks, Vector3 daisPos,
            ParticleSystem shrineWisps, Vector3 shrinePos,
            ParticleSystem[] bEmbers, Vector3[] bPos,
            ParticleSystem[] cSparks, Vector3[] cPos)
        {
            chasmEmbersSystem = chasmEmbers;
            chasmWispsWestSystem = wWisps;
            chasmWispsEastSystem = eWisps;
            ambientSporesSystem = midSpores;
            ambientAshSystem = ash;
            southDaisSparksSystem = daisSparks;
            southDaisCenter = daisPos;
            northShrineWispsSystem = shrineWisps;
            northShrineCenter = shrinePos;
            brazierEmberSystems = bEmbers;
            brazierPositions = bPos;
            crystalSparkSystems = cSparks;
            crystalPositions = cPos;
        }

        private static void ApplyMatchingVelocity(ParticleSystem ps, Vector2 vx, Vector2 vy, Vector2 orbitalZ = default)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            // ALL 9 axes MUST share ParticleSystemCurveMode.TwoConstants
            vel.x = new ParticleSystem.MinMaxCurve(vx.x, vx.y);
            vel.y = new ParticleSystem.MinMaxCurve(vy.x, vy.y);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(orbitalZ.x, orbitalZ.y);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        private static void SetSheetFrame(ParticleSystem ps, int frameIndex)
        {
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.numTilesX = 8;
            tsa.numTilesY = 1;
            tsa.animation = ParticleSystemAnimationType.SingleRow;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve((frameIndex + 0.5f) / 8f);
        }

        private static void SetSmoothFade(ParticleSystem ps, float peakAlpha)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.24f), new GradientAlphaKey(peakAlpha * 0.75f, 0.72f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        private static void Prep(ParticleSystem ps, Vector3 pos, float lMin, float lMax, float sMin, float sMax, float szMin, float szMax, Color cA, Color cB, int maxP, float rate)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.transform.position = pos;
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lMin, lMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(sMin, sMax);
            main.startSize = new ParticleSystem.MinMaxCurve(szMin, szMax);
            main.startColor = new ParticleSystem.MinMaxGradient(cA, cB);
            main.maxParticles = maxP;
            var em = ps.emission; em.enabled = true; em.rateOverTime = rate;
        }

        private void ConfigureChasmEmbers()
        {
            if (chasmEmbersSystem == null) return;
            Prep(chasmEmbersSystem, new Vector3(0.5f, -10.0f, 0f), 4.0f, 7.0f, 0.08f, 0.22f, 0.16f, 0.30f,
                new Color(0.84f, 0.36f, 1.0f, 0.85f), new Color(0.95f, 0.72f, 1.0f, 0.65f), 48, 8.5f);
            var sh = chasmEmbersSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(28f, 2.2f, 0.1f);
            ApplyMatchingVelocity(chasmEmbersSystem, new Vector2(-0.18f, 0.22f), new Vector2(0.42f, 0.92f));
            SetSmoothFade(chasmEmbersSystem, 0.84f); SetSheetFrame(chasmEmbersSystem, 6);
            chasmEmbersSystem.Play();
        }

        private static void ConfigureChasmWisps(ParticleSystem ps, Vector3 pos)
        {
            if (ps == null) return;
            Prep(ps, pos, 3.8f, 6.2f, 0.06f, 0.16f, 0.22f, 0.38f,
                new Color(0.42f, 0.90f, 0.95f, 0.82f), new Color(0.82f, 0.98f, 1.0f, 0.66f), 14, 2.4f);
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(2.8f, 10.5f, 0.1f);
            ApplyMatchingVelocity(ps, new Vector2(-0.16f, 0.16f), new Vector2(0.28f, 0.62f));
            SetSmoothFade(ps, 0.80f); SetSheetFrame(ps, 5);
            ps.Play();
        }

        private void ConfigureAmbientSpores()
        {
            if (ambientSporesSystem == null) return;
            Prep(ambientSporesSystem, new Vector3(0.5f, 0.0f, 0f), 4.5f, 7.5f, 0.06f, 0.16f, 0.13f, 0.23f,
                new Color(0.84f, 0.44f, 1.0f, 0.68f), new Color(0.72f, 0.56f, 0.92f, 0.52f), 44, 7.0f);
            var sh = ambientSporesSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(24f, 16f, 0.1f);
            ApplyMatchingVelocity(ambientSporesSystem, new Vector2(0.14f, 0.34f), new Vector2(-0.08f, 0.12f));
            SetSmoothFade(ambientSporesSystem, 0.72f); SetSheetFrame(ambientSporesSystem, 0);
            ambientSporesSystem.Play();
        }

        private void ConfigureAmbientAsh()
        {
            if (ambientAshSystem == null) return;
            Prep(ambientAshSystem, new Vector3(0.5f, 0.0f, 0f), 5.0f, 8.2f, 0.05f, 0.14f, 0.12f, 0.20f,
                new Color(0.64f, 0.54f, 0.74f, 0.58f), new Color(0.42f, 0.34f, 0.48f, 0.44f), 36, 5.5f);
            var sh = ambientAshSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(26f, 18f, 0.1f);
            ApplyMatchingVelocity(ambientAshSystem, new Vector2(0.12f, 0.28f), new Vector2(-0.22f, -0.06f));
            SetSmoothFade(ambientAshSystem, 0.66f); SetSheetFrame(ambientAshSystem, 1);
            ambientAshSystem.Play();
        }

        private void ConfigureSouthDaisSparks()
        {
            if (southDaisSparksSystem == null) return;
            Prep(southDaisSparksSystem, southDaisCenter, 1.8f, 3.0f, 0.08f, 0.20f, 0.14f, 0.26f,
                new Color(0.96f, 0.78f, 1.0f, 0.88f), new Color(0.80f, 0.38f, 1.0f, 0.74f), 28, 7.5f);
            var sh = southDaisSparksSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.56f; sh.radiusThickness = 0.14f;
            ApplyMatchingVelocity(southDaisSparksSystem, new Vector2(-0.08f, 0.08f), new Vector2(0.36f, 0.78f), new Vector2(0.85f, 1.45f));
            SetSmoothFade(southDaisSparksSystem, 0.86f); SetSheetFrame(southDaisSparksSystem, 2);
            southDaisSparksSystem.Play();
        }

        private void ConfigureNorthShrineWisps()
        {
            if (northShrineWispsSystem == null) return;
            Prep(northShrineWispsSystem, northShrineCenter, 2.2f, 3.8f, 0.06f, 0.16f, 0.18f, 0.30f,
                new Color(0.88f, 0.42f, 1.0f, 0.88f), new Color(0.95f, 0.80f, 1.0f, 0.70f), 22, 5.2f);
            var sh = northShrineWispsSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(3.6f, 0.8f, 0.1f);
            ApplyMatchingVelocity(northShrineWispsSystem, new Vector2(-0.14f, 0.14f), new Vector2(0.32f, 0.72f));
            SetSmoothFade(northShrineWispsSystem, 0.85f); SetSheetFrame(northShrineWispsSystem, 3);
            northShrineWispsSystem.Play();
        }

        private void ConfigureBraziers()
        {
            if (brazierEmberSystems == null || brazierPositions == null) return;
            for (int i = 0; i < brazierEmberSystems.Length && i < brazierPositions.Length; i++)
            {
                var ps = brazierEmberSystems[i]; if (ps == null) continue;
                Prep(ps, brazierPositions[i] + new Vector3(0f, 0.60f, 0f), 1.0f, 1.9f, 0.04f, 0.10f, 0.11f, 0.19f,
                    new Color(0.92f, 0.68f, 0.42f, 0.90f), new Color(0.80f, 0.64f, 1.0f, 0.76f), 12, 3.6f);
                var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.20f;
                ApplyMatchingVelocity(ps, new Vector2(-0.10f, 0.12f), new Vector2(0.36f, 0.80f));
                SetSmoothFade(ps, 0.86f); SetSheetFrame(ps, 7);
                ps.Play();
            }
        }

        private void ConfigureCrystals()
        {
            if (crystalSparkSystems == null || crystalPositions == null) return;
            for (int i = 0; i < crystalSparkSystems.Length && i < crystalPositions.Length; i++)
            {
                var ps = crystalSparkSystems[i]; if (ps == null) continue;
                Prep(ps, crystalPositions[i], 1.6f, 2.8f, 0.05f, 0.14f, 0.12f, 0.22f,
                    new Color(0.96f, 0.70f, 1.0f, 0.86f), new Color(0.76f, 0.28f, 1.0f, 0.70f), 10, 2.0f);
                var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.55f;
                ApplyMatchingVelocity(ps, new Vector2(-0.10f, 0.10f), new Vector2(0.28f, 0.60f));
                SetSmoothFade(ps, 0.84f); SetSheetFrame(ps, 2);
                ps.Play();
            }
        }
    }
}
