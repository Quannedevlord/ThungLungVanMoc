using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Map 1C multi-layered corrupted sanctuary particle controller:
    /// - Layer 1: Pedestal spiraling diamond sparks + floating pixel rune glyphs (boosts smoothly when occupied).
    /// - Layer 2: 5 magenta crystal shard/spark emitters, 4 void-root hollow miasma & spore emitters,
    ///            4 courtyard soul-brazier ember emitters.
    /// - Layer 3: Twin abyssal-teal pool spectral mist & rising cyan-teal soul wisps + Northern Gate embers.
    /// - Layer 4: Full-map midground glowing violet spores, dark ash flecks, sparse foreground parallax motes,
    ///            and sweeping pale pink-magenta spirit blossom petals.
    /// EVERY VelocityOverLifetime axis strictly uses ParticleSystemCurveMode.TwoConstants.
    /// </summary>
    [DisallowMultipleComponent]
    public class CorruptedAmbientParticlesFX : MonoBehaviour
    {
        [Header("Layer 1 Teleport Pedestal")]
        [SerializeField] private ParticleSystem daisSparksSystem;
        [SerializeField] private ParticleSystem daisGlyphsSystem;
        [SerializeField] private Vector3 daisCenter = new Vector3(0.5f, -0.5f, 0f);

        [Header("Layer 2 Landmarks")]
        [SerializeField] private ParticleSystem[] crystalSparkSystems;
        [SerializeField] private Vector3[] crystalPositions;
        [SerializeField] private ParticleSystem[] hollowMiasmaSystems;
        [SerializeField] private ParticleSystem[] hollowSporeSystems;
        [SerializeField] private Vector3[] hollowPositions;
        [SerializeField] private ParticleSystem[] brazierEmberSystems;
        [SerializeField] private Vector3[] brazierPositions;

        [Header("Layer 3 Pools And North Gate")]
        [SerializeField] private ParticleSystem poolWestMistSystem;
        [SerializeField] private ParticleSystem poolEastMistSystem;
        [SerializeField] private ParticleSystem poolWestWispSystem;
        [SerializeField] private ParticleSystem poolEastWispSystem;
        [SerializeField] private Vector3 poolWestCenter = new Vector3(-13.2f, -1.8f, 0f);
        [SerializeField] private Vector3 poolEastCenter = new Vector3(13.8f, -1.8f, 0f);
        [SerializeField] private ParticleSystem gateEmberSystem;
        [SerializeField] private Vector3 gateCenter = new Vector3(0.5f, 7.6f, 0f);

        [Header("Layer 4 Full Map Atmosphere")]
        [SerializeField] private ParticleSystem midSporeSystem;
        [SerializeField] private ParticleSystem voidAshSystem;
        [SerializeField] private ParticleSystem foregroundMotesSystem;
        [SerializeField] private ParticleSystem blossomPetalSystem;
        [SerializeField] private Vector3 blossomCenter = new Vector3(14.5f, 3.6f, 0f);

        private bool _pedestalOccupied;
        private float _sparkRate = 10.5f;
        private float _glyphRate = 4.2f;

        private void Start()
        {
            ConfigureDaisSparks();
            ConfigureDaisGlyphs();
            ConfigureCrystals();
            ConfigureHollows();
            ConfigureBraziers();
            ConfigurePoolMist(poolWestMistSystem, poolWestCenter);
            ConfigurePoolMist(poolEastMistSystem, poolEastCenter);
            ConfigurePoolWisps(poolWestWispSystem, poolWestCenter);
            ConfigurePoolWisps(poolEastWispSystem, poolEastCenter);
            ConfigureGateEmbers();
            ConfigureMidSpores();
            ConfigureVoidAsh();
            ConfigureForegroundMotes();
            ConfigureBlossomPetals();
        }

        private void Update()
        {
            float targetSpark = _pedestalOccupied ? 24.0f : 10.5f;
            float targetGlyph = _pedestalOccupied ? 9.5f : 4.2f;
            _sparkRate = Mathf.MoveTowards(_sparkRate, targetSpark, Time.deltaTime * 22f);
            _glyphRate = Mathf.MoveTowards(_glyphRate, targetGlyph, Time.deltaTime * 10f);

            if (daisSparksSystem != null)
            {
                var em = daisSparksSystem.emission;
                em.rateOverTime = _sparkRate;
            }
            if (daisGlyphsSystem != null)
            {
                var em = daisGlyphsSystem.emission;
                em.rateOverTime = _glyphRate;
            }
        }

        public void SetPedestalOccupied(bool occupied)
        {
            _pedestalOccupied = occupied;
        }

        public void ConfigureAll(
            ParticleSystem daisSparks, ParticleSystem daisGlyphs, Vector3 daisPos,
            ParticleSystem[] crystals, Vector3[] crystalPos,
            ParticleSystem[] hMiasma, ParticleSystem[] hSpores, Vector3[] hPos,
            ParticleSystem[] bEmbers, Vector3[] bPos,
            ParticleSystem wMist, ParticleSystem eMist, ParticleSystem wWisp, ParticleSystem eWisp, Vector3 wPos, Vector3 ePos,
            ParticleSystem gEmbers, Vector3 gPos,
            ParticleSystem mSpores, ParticleSystem vAsh, ParticleSystem fgMotes, ParticleSystem petals, Vector3 blPos)
        {
            daisSparksSystem = daisSparks;
            daisGlyphsSystem = daisGlyphs;
            daisCenter = daisPos;
            crystalSparkSystems = crystals;
            crystalPositions = crystalPos;
            hollowMiasmaSystems = hMiasma;
            hollowSporeSystems = hSpores;
            hollowPositions = hPos;
            brazierEmberSystems = bEmbers;
            brazierPositions = bPos;
            poolWestMistSystem = wMist;
            poolEastMistSystem = eMist;
            poolWestWispSystem = wWisp;
            poolEastWispSystem = eWisp;
            poolWestCenter = wPos;
            poolEastCenter = ePos;
            gateEmberSystem = gEmbers;
            gateCenter = gPos;
            midSporeSystem = mSpores;
            voidAshSystem = vAsh;
            foregroundMotesSystem = fgMotes;
            blossomPetalSystem = petals;
            blossomCenter = blPos;
        }

        private static void ApplyMatchingVelocity(ParticleSystem ps, Vector2 vx, Vector2 vy, Vector2 orbitalZ = default)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            // ALL axes strictly use ParticleSystemCurveMode.TwoConstants to avoid Unity console errors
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

        private static void SetSmoothFade(ParticleSystem ps, float peakAlpha = 0.90f)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(peakAlpha, 0.22f),
                    new GradientAlphaKey(peakAlpha * 0.78f, 0.72f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = g;
        }

        private static void PrepSystem(ParticleSystem ps, Vector3 pos, float lifeMin, float lifeMax, float spdMin, float spdMax, float szMin, float szMax, Color cA, Color cB, int maxP, float rate)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.transform.position = pos;
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(spdMin, spdMax);
            main.startSize = new ParticleSystem.MinMaxCurve(szMin, szMax);
            main.startColor = new ParticleSystem.MinMaxGradient(cA, cB);
            main.maxParticles = maxP;
            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = rate;
        }

        private void ConfigureDaisSparks()
        {
            if (daisSparksSystem == null) return;
            PrepSystem(daisSparksSystem, daisCenter, 1.8f, 3.0f, 0.08f, 0.22f, 0.16f, 0.30f,
                new Color(1.0f, 0.85f, 1.0f, 0.95f), new Color(0.84f, 0.42f, 1.0f, 0.82f), 58, _sparkRate);
            var sh = daisSparksSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.62f; sh.radiusThickness = 0.14f;
            ApplyMatchingVelocity(daisSparksSystem, new Vector2(-0.08f, 0.08f), new Vector2(0.45f, 0.92f), new Vector2(0.95f, 1.65f));
            SetSmoothFade(daisSparksSystem, 0.95f);
            SetSheetFrame(daisSparksSystem, 2); // diamond spark
            daisSparksSystem.Play();
        }

        private void ConfigureDaisGlyphs()
        {
            if (daisGlyphsSystem == null) return;
            PrepSystem(daisGlyphsSystem, daisCenter + new Vector3(0f, 0.15f, 0f), 2.4f, 3.8f, 0.04f, 0.12f, 0.24f, 0.34f,
                new Color(0.92f, 0.68f, 1.0f, 0.82f), new Color(0.76f, 0.38f, 1.0f, 0.65f), 28, _glyphRate);
            var sh = daisGlyphsSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.25f; sh.radiusThickness = 0.35f;
            ApplyMatchingVelocity(daisGlyphsSystem, new Vector2(-0.06f, 0.06f), new Vector2(0.28f, 0.56f), new Vector2(-0.55f, -0.25f));
            SetSmoothFade(daisGlyphsSystem, 0.82f);
            SetSheetFrame(daisGlyphsSystem, 3); // pixel rune glyph
            daisGlyphsSystem.Play();
        }

        private void ConfigureCrystals()
        {
            if (crystalSparkSystems == null || crystalPositions == null) return;
            for (int i = 0; i < crystalSparkSystems.Length && i < crystalPositions.Length; i++)
            {
                var ps = crystalSparkSystems[i];
                if (ps == null) continue;
                PrepSystem(ps, crystalPositions[i], 1.6f, 2.8f, 0.05f, 0.15f, 0.13f, 0.24f,
                    new Color(1.0f, 0.72f, 1.0f, 0.90f), new Color(0.78f, 0.28f, 1.0f, 0.75f), 12, 2.6f);
                var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.55f;
                ApplyMatchingVelocity(ps, new Vector2(-0.10f, 0.10f), new Vector2(0.32f, 0.66f));
                SetSmoothFade(ps, 0.90f);
                SetSheetFrame(ps, 2);
                ps.Play();
            }
        }

        private void ConfigureHollows()
        {
            if (hollowPositions == null) return;
            for (int i = 0; i < hollowPositions.Length; i++)
            {
                if (hollowMiasmaSystems != null && i < hollowMiasmaSystems.Length && hollowMiasmaSystems[i] != null)
                {
                    var ms = hollowMiasmaSystems[i];
                    PrepSystem(ms, hollowPositions[i], 3.4f, 5.4f, 0.04f, 0.09f, 1.55f, 2.35f,
                        new Color(0.32f, 0.14f, 0.42f, 0.38f), new Color(0.20f, 0.10f, 0.30f, 0.28f), 16, 2.8f);
                    var sh = ms.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.35f;
                    ApplyMatchingVelocity(ms, new Vector2(-0.12f, 0.16f), new Vector2(0.10f, 0.24f));
                    SetSmoothFade(ms, 0.85f);
                    SetSheetFrame(ms, 4); // soft miasma puff
                    ms.Play();
                }
                if (hollowSporeSystems != null && i < hollowSporeSystems.Length && hollowSporeSystems[i] != null)
                {
                    var sp = hollowSporeSystems[i];
                    PrepSystem(sp, hollowPositions[i], 2.2f, 3.8f, 0.06f, 0.16f, 0.14f, 0.24f,
                        new Color(0.86f, 0.38f, 1.0f, 0.88f), new Color(1.0f, 0.56f, 0.44f, 0.72f), 14, 3.0f);
                    var sh = sp.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.25f;
                    ApplyMatchingVelocity(sp, new Vector2(-0.12f, 0.14f), new Vector2(0.22f, 0.52f));
                    SetSmoothFade(sp, 0.88f);
                    SetSheetFrame(sp, 0); // glowing spore
                    sp.Play();
                }
            }
        }

        private void ConfigureBraziers()
        {
            if (brazierEmberSystems == null || brazierPositions == null) return;
            for (int i = 0; i < brazierEmberSystems.Length && i < brazierPositions.Length; i++)
            {
                var ps = brazierEmberSystems[i];
                if (ps == null) continue;
                PrepSystem(ps, brazierPositions[i] + new Vector3(0f, 0.62f, 0f), 1.1f, 2.0f, 0.05f, 0.12f, 0.12f, 0.20f,
                    new Color(1.0f, 0.84f, 0.48f, 0.95f), new Color(0.82f, 0.68f, 1.0f, 0.82f), 14, 4.5f);
                var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.22f;
                ApplyMatchingVelocity(ps, new Vector2(-0.12f, 0.14f), new Vector2(0.38f, 0.85f));
                SetSmoothFade(ps, 0.92f);
                SetSheetFrame(ps, 7); // spectral soul flame ember
                ps.Play();
            }
        }

        private static void ConfigurePoolMist(ParticleSystem mistPs, Vector3 center)
        {
            if (mistPs == null) return;
            PrepSystem(mistPs, center, 4.0f, 6.2f, 0.03f, 0.08f, 1.65f, 2.55f,
                new Color(0.28f, 0.68f, 0.78f, 0.22f), new Color(0.28f, 0.36f, 0.62f, 0.16f), 12, 1.5f);
            var sh = mistPs.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.35f;
            ApplyMatchingVelocity(mistPs, new Vector2(-0.06f, 0.14f), new Vector2(0.02f, 0.10f));
            SetSmoothFade(mistPs, 0.82f);
            SetSheetFrame(mistPs, 4);
            mistPs.Play();
        }

        private static void ConfigurePoolWisps(ParticleSystem wispPs, Vector3 center)
        {
            if (wispPs == null) return;
            PrepSystem(wispPs, center, 2.6f, 4.2f, 0.05f, 0.14f, 0.20f, 0.34f,
                new Color(0.46f, 0.98f, 0.94f, 0.90f), new Color(0.84f, 1.0f, 1.0f, 0.74f), 12, 2.2f);
            var sh = wispPs.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.15f;
            ApplyMatchingVelocity(wispPs, new Vector2(-0.18f, 0.18f), new Vector2(0.24f, 0.50f));
            SetSmoothFade(wispPs, 0.90f);
            SetSheetFrame(wispPs, 5); // cyan-teal soul wisp
            wispPs.Play();
        }

        private void ConfigureGateEmbers()
        {
            if (gateEmberSystem == null) return;
            PrepSystem(gateEmberSystem, gateCenter, 2.4f, 4.2f, 0.06f, 0.16f, 0.15f, 0.26f,
                new Color(0.88f, 0.42f, 1.0f, 0.90f), new Color(0.64f, 0.52f, 0.74f, 0.72f), 26, 6.2f);
            var sh = gateEmberSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(4.6f, 1.2f, 0.1f);
            ApplyMatchingVelocity(gateEmberSystem, new Vector2(-0.14f, 0.16f), new Vector2(0.26f, 0.62f));
            SetSmoothFade(gateEmberSystem, 0.88f);
            SetSheetFrame(gateEmberSystem, 0);
            gateEmberSystem.Play();
        }

        private void ConfigureMidSpores()
        {
            if (midSporeSystem == null) return;
            PrepSystem(midSporeSystem, Vector3.zero, 4.5f, 7.2f, 0.08f, 0.20f, 0.14f, 0.26f,
                new Color(0.88f, 0.46f, 1.0f, 0.82f), new Color(0.76f, 0.60f, 0.95f, 0.66f), 110, 18.0f);
            var sh = midSporeSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(34f, 24f, 0.1f);
            ApplyMatchingVelocity(midSporeSystem, new Vector2(0.16f, 0.38f), new Vector2(-0.10f, 0.14f));
            SetSmoothFade(midSporeSystem, 0.86f);
            SetSheetFrame(midSporeSystem, 0);
            midSporeSystem.Play();
        }

        private void ConfigureVoidAsh()
        {
            if (voidAshSystem == null) return;
            PrepSystem(voidAshSystem, Vector3.zero, 5.5f, 8.8f, 0.06f, 0.16f, 0.13f, 0.22f,
                new Color(0.68f, 0.56f, 0.78f, 0.68f), new Color(0.45f, 0.36f, 0.52f, 0.52f), 72, 10.5f);
            var sh = voidAshSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(34f, 24f, 0.1f);
            ApplyMatchingVelocity(voidAshSystem, new Vector2(0.12f, 0.30f), new Vector2(-0.24f, -0.06f));
            SetSmoothFade(voidAshSystem, 0.74f);
            SetSheetFrame(voidAshSystem, 1); // dark void ash fleck
            voidAshSystem.Play();
        }

        private void ConfigureForegroundMotes()
        {
            if (foregroundMotesSystem == null) return;
            PrepSystem(foregroundMotesSystem, Vector3.zero, 5.5f, 8.5f, 0.12f, 0.26f, 0.42f, 0.70f,
                new Color(0.86f, 0.58f, 1.0f, 0.24f), new Color(0.68f, 0.82f, 1.0f, 0.18f), 22, 3.2f);
            var sh = foregroundMotesSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(34f, 24f, 0.1f);
            ApplyMatchingVelocity(foregroundMotesSystem, new Vector2(0.26f, 0.52f), new Vector2(-0.14f, 0.06f));
            SetSmoothFade(foregroundMotesSystem, 0.72f);
            SetSheetFrame(foregroundMotesSystem, 4); // soft translucent foreground mote
            foregroundMotesSystem.Play();
        }

        private void ConfigureBlossomPetals()
        {
            if (blossomPetalSystem == null) return;
            PrepSystem(blossomPetalSystem, blossomCenter, 4.8f, 8.4f, 0.06f, 0.14f, 0.22f, 0.34f,
                new Color(1.0f, 0.74f, 0.92f, 0.94f), new Color(1.0f, 0.88f, 0.97f, 0.84f), 46, 6.5f);
            var sh = blossomPetalSystem.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(5.6f, 3.4f, 0.1f);
            // Extended diagonal breeze carrying stray pink petals lazily toward the courtyard rim
            ApplyMatchingVelocity(blossomPetalSystem, new Vector2(-0.68f, -0.24f), new Vector2(-0.42f, -0.18f));
            SetSmoothFade(blossomPetalSystem, 0.92f);
            SetSheetFrame(blossomPetalSystem, 6); // pale pink blossom petal
            blossomPetalSystem.Play();
        }
    }
}
