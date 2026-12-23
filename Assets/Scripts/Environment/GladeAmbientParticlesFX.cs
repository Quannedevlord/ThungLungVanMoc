using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Map 1B enchanted glade atmosphere controller:
    /// - Drives drifting sunlit pollen motes across the glade meadow.
    /// - Drives soft mystic cyan wisps rising gently around the Sword Altar dais
    ///   (calms down softly once the ancient sword is pulled).
    /// </summary>
    [DisallowMultipleComponent]
    public class GladeAmbientParticlesFX : MonoBehaviour
    {
        [Header("Particle Systems")]
        [SerializeField] private ParticleSystem pollenSystem;
        [SerializeField] private ParticleSystem altarWispSystem;

        [Header("Sword Altar State Hook")]
        [SerializeField] private SwordAltarInteractable swordAltar;
        [SerializeField] private Vector3 altarCenter = new Vector3(8.5f, 2.55f, 0f);

        private void Start()
        {
            ConfigurePollenSystem();
            ConfigureAltarWispSystem();
        }

        private void Update()
        {
            if (altarWispSystem != null && swordAltar != null)
            {
                var em = altarWispSystem.emission;
                em.rateOverTime = swordAltar.isSwordPulled ? 1.8f : 7.5f;
            }
        }

        public void ConfigureReferences(ParticleSystem pollen, ParticleSystem wisps, SwordAltarInteractable altar, Vector3 altarPos)
        {
            pollenSystem = pollen;
            altarWispSystem = wisps;
            swordAltar = altar;
            altarCenter = altarPos;
        }

        private void ConfigurePollenSystem()
        {
            if (pollenSystem == null) return;
            pollenSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = pollenSystem.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.96f, 0.72f, 0.72f),
                new Color(0.88f, 1.0f, 0.76f, 0.56f));
            main.maxParticles = 42;

            var emission = pollenSystem.emission;
            emission.enabled = true;
            emission.rateOverTime = 6.0f;

            var shape = pollenSystem.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 20f, 0.1f);

            var vel = pollenSystem.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.08f, 0.12f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var colOverLife = pollenSystem.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.85f, 0.25f),
                    new GradientAlphaKey(0.75f, 0.75f),
                    new GradientAlphaKey(0f, 1f)
                });
            colOverLife.color = g;

            var tsa = pollenSystem.textureSheetAnimation;
            tsa.enabled = true;
            tsa.numTilesX = 4;
            tsa.numTilesY = 1;
            tsa.animation = ParticleSystemAnimationType.SingleRow;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0.625f); // frame 2: golden pollen

            pollenSystem.Play();
        }

        private void ConfigureAltarWispSystem()
        {
            if (altarWispSystem == null) return;
            altarWispSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            altarWispSystem.transform.position = altarCenter;

            var main = altarWispSystem.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.28f, 0.56f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.42f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.55f, 0.96f, 0.93f, 0.85f),
                new Color(0.84f, 1.0f, 0.98f, 0.65f));
            main.maxParticles = 32;

            var emission = altarWispSystem.emission;
            emission.enabled = true;
            emission.rateOverTime = (swordAltar != null && swordAltar.isSwordPulled) ? 1.8f : 7.5f;

            var shape = altarWispSystem.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 2.05f;
            shape.radiusThickness = 0.78f;

            var vel = altarWispSystem.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            vel.y = new ParticleSystem.MinMaxCurve(0.32f, 0.68f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var colOverLife = altarWispSystem.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.95f, 0.22f),
                    new GradientAlphaKey(0.65f, 0.68f),
                    new GradientAlphaKey(0f, 1f)
                });
            colOverLife.color = g;

            var sizeOverLife = altarWispSystem.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.25f));

            var tsa = altarWispSystem.textureSheetAnimation;
            tsa.enabled = true;
            tsa.numTilesX = 4;
            tsa.numTilesY = 1;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f);
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);

            altarWispSystem.Play();
        }
    }
}
