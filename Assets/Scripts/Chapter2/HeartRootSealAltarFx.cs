using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Multi-layered ornate celestial aura ("khí tức phát sáng tỏa ra") for Map 2D's Heart Root Seal Altar:
    /// - Lives cleanly inside the altar's SortingGroup (Y_Sorted, order 0) so it ALWAYS Y-sorts properly
    ///   BEHIND Aren &amp; the Boss when they stand in front of it!
    /// - Replaces plain circles with: rising Sacred Cathedral Light Pillar, blooming Lotus Petal Crown,
    ///   rotating Sacred Botanical Leaf-Rune Mandala, twinkling 8-Pointed Crystalline Starlight Flare,
    ///   soft ground pool, crystal core gleam, additive spiral spirit motes, and breathing Light2D.
    /// - Seamlessly shifts palette between Corrupted Void-Amethyst (battle) and Restored Living Emerald-Gold (victory).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeartRootSealAltarFx : MonoBehaviour
    {
        [Header("Layered Aura Renderers (Inside Altar SortingGroup)")]
        [SerializeField] private SpriteRenderer groundPoolSr;
        [SerializeField] private SpriteRenderer backCoronaSr;
        [SerializeField] private SpriteRenderer spiritHaloSr;
        [SerializeField] private SpriteRenderer pulseRingA; // Upgraded to Sacred Botanical Leaf-Rune Mandala!
        [SerializeField] private SpriteRenderer pulseRingB; // Upgraded to 8-Pointed Crystalline Starlight Flare!
        [SerializeField] private SpriteRenderer coreGleamSr;
        [SerializeField] private Light2D altarLight;
        [SerializeField] private ParticleSystem auraMotesPs;

        private SpriteRenderer _sacredPillarSr;
        private SpriteRenderer _lotusCrownSr;
        private bool _upgradedVisualsBound;
        private bool _isRestored;
        private float _phase;
        private float _colorBlend; // 0 = Corrupted Void-Amethyst, 1 = Restored Living Emerald-Gold

        // Corrupted Void-Amethyst palette
        private static readonly Color CorruptPrimary   = new Color(0.76f, 0.30f, 1.00f, 1f);
        private static readonly Color CorruptSecondary = new Color(0.95f, 0.56f, 1.00f, 1f);
        private static readonly Color CorruptCore      = new Color(1.00f, 0.84f, 1.00f, 1f);

        // Restored Living Emerald-Gold palette
        private static readonly Color RestoredPrimary   = new Color(0.32f, 0.98f, 0.72f, 1f);
        private static readonly Color RestoredSecondary = new Color(1.00f, 0.92f, 0.54f, 1f);
        private static readonly Color RestoredCore      = new Color(0.92f, 1.00f, 0.86f, 1f);

        public void Configure(
            SpriteRenderer groundPool,
            SpriteRenderer backCorona,
            SpriteRenderer spiritHalo,
            SpriteRenderer ringA,
            SpriteRenderer ringB,
            SpriteRenderer coreGleam,
            Light2D light2D,
            ParticleSystem motesPs)
        {
            groundPoolSr = groundPool;
            backCoronaSr = backCorona;
            spiritHaloSr = spiritHalo;
            pulseRingA = ringA;
            pulseRingB = ringB;
            coreGleamSr = coreGleam;
            altarLight = light2D;
            auraMotesPs = motesPs;
        }

        public void SetRestored(bool restored, bool immediate = false)
        {
            _isRestored = restored;
            if (immediate)
            {
                _colorBlend = restored ? 1f : 0f;
                ApplyParticlePalette(_colorBlend);
            }
        }

        private void OnEnable()
        {
            EnsureAwakeningVisualLayers();
            _colorBlend = _isRestored ? 1f : 0f;
            ApplyParticlePalette(_colorBlend);
            if (auraMotesPs != null && !auraMotesPs.isPlaying) auraMotesPs.Play();
        }

        private void EnsureAwakeningVisualLayers()
        {
            if (_upgradedVisualsBound || !Application.isPlaying) return;
            Chapter2AwakeningVfxLibrary lib = Chapter2AwakeningVfxLibrary.LoadOptional();
            if (lib == null) return;
            _upgradedVisualsBound = true;

            Material addMat = backCoronaSr != null ? backCoronaSr.sharedMaterial : null;

            // Replace plain circles on pulseRingA & pulseRingB with Botanical Mandala + 8-Pointed Starlight Flare!
            if (pulseRingA != null && lib.botanicalMandala != null)
            {
                pulseRingA.sprite = lib.botanicalMandala;
                pulseRingA.sortingOrder = -1;
            }
            if (pulseRingB != null && lib.starlightFlare != null)
            {
                pulseRingB.sprite = lib.starlightFlare;
                pulseRingB.sortingOrder = 2;
            }

            // Spawn graceful rising Sacred Cathedral Light Pillar inside the altar's SortingGroup!
            if (_sacredPillarSr == null && lib.sacredPillar != null)
            {
                GameObject pGo = new GameObject("AltarAura_SacredPillar");
                pGo.transform.SetParent(transform, false);
                pGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                _sacredPillarSr = pGo.AddComponent<SpriteRenderer>();
                _sacredPillarSr.sprite = lib.sacredPillar;
                if (addMat != null) _sacredPillarSr.sharedMaterial = addMat;
                _sacredPillarSr.sortingLayerName = "Y_Sorted";
                _sacredPillarSr.sortingOrder = -2;
            }

            // Spawn blooming Lotus Petal Crown cradling the altar base!
            if (_lotusCrownSr == null && lib.petalCrown != null)
            {
                GameObject cGo = new GameObject("AltarAura_LotusCrown");
                cGo.transform.SetParent(transform, false);
                cGo.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                _lotusCrownSr = cGo.AddComponent<SpriteRenderer>();
                _lotusCrownSr.sprite = lib.petalCrown;
                if (addMat != null) _lotusCrownSr.sharedMaterial = addMat;
                _lotusCrownSr.sortingLayerName = "Y_Sorted";
                _lotusCrownSr.sortingOrder = 1;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _phase += dt;

            if (!_upgradedVisualsBound) EnsureAwakeningVisualLayers();

            float targetBlend = _isRestored ? 1f : 0f;
            if (!Mathf.Approximately(_colorBlend, targetBlend))
            {
                _colorBlend = Mathf.MoveTowards(_colorBlend, targetBlend, dt * 0.75f);
                ApplyParticlePalette(_colorBlend);
            }

            Color primary   = Color.Lerp(CorruptPrimary,   RestoredPrimary,   _colorBlend);
            Color secondary = Color.Lerp(CorruptSecondary, RestoredSecondary, _colorBlend);
            Color core      = Color.Lerp(CorruptCore,      RestoredCore,      _colorBlend);

            float breathA = 0.5f + 0.5f * Mathf.Sin(_phase * 2.15f);
            float breathB = 0.5f + 0.5f * Mathf.Sin(_phase * 3.60f + 1.2f);
            float twinkle = 0.5f + 0.5f * Mathf.Sin(_phase * 5.40f) * Mathf.Cos(_phase * 2.30f);

            // 1. Ground radial energy pool gently breathing onto stone tiles
            if (groundPoolSr != null)
            {
                float s = Mathf.Lerp(1.65f, 1.98f, breathA);
                groundPoolSr.transform.localScale = new Vector3(s, s * 0.58f, 1f);
                groundPoolSr.color = new Color(primary.r, primary.g, primary.b, Mathf.Lerp(0.24f, 0.44f, breathA));
            }

            // 2. Soft wide atmospheric outer aura bloom breathing behind crystal
            if (backCoronaSr != null)
            {
                float cs = Mathf.Lerp(2.15f, 2.60f, breathA);
                backCoronaSr.transform.localScale = new Vector3(cs, cs * 0.96f, 1f);
                backCoronaSr.color = new Color(primary.r, primary.g, primary.b, Mathf.Lerp(0.22f, 0.38f, breathA));
            }

            // 3. Soft radiant aura wrapping the floating crystal heart
            if (spiritHaloSr != null)
            {
                float hs = Mathf.Lerp(1.22f, 1.56f, breathB);
                spiritHaloSr.transform.localScale = new Vector3(hs, hs * 1.18f, 1f);
                spiritHaloSr.color = new Color(secondary.r, secondary.g, secondary.b, Mathf.Lerp(0.32f, 0.56f, breathB));
            }

            // 4A. Sacred Botanical Leaf-Rune Mandala rotating serenely behind the Heart Crystal (ZERO plain circles!)
            if (pulseRingA != null)
            {
                float ms = Mathf.Lerp(0.62f, 0.88f, _colorBlend) * (0.95f + 0.06f * breathA);
                pulseRingA.transform.localScale = new Vector3(ms, ms * 0.86f, 1f);
                pulseRingA.transform.Rotate(0f, 0f, (_isRestored ? 18f : -14f) * dt);
                pulseRingA.color = new Color(primary.r, primary.g, primary.b, Mathf.Lerp(0.36f, 0.76f, _colorBlend) * (0.85f + 0.15f * breathA));
            }

            // 4B. Crystalline 8-Pointed Starlight Flare sparkling gently at the Heart Crystal core!
            if (pulseRingB != null)
            {
                float fs = Mathf.Lerp(0.52f, 0.96f, _colorBlend) * (0.84f + 0.24f * twinkle);
                pulseRingB.transform.localScale = new Vector3(fs, fs, 1f);
                pulseRingB.transform.Rotate(0f, 0f, (_isRestored ? -12f : 22f) * dt);
                pulseRingB.color = new Color(secondary.r, secondary.g, secondary.b, Mathf.Lerp(0.45f, 0.96f, _colorBlend) * (0.76f + 0.24f * twinkle));
            }

            // 4C. Sky-reaching Cathedral Light Pillar rising gracefully from restored Root Seal!
            if (_sacredPillarSr != null)
            {
                float pAlpha = Mathf.Lerp(0.14f, 0.66f, _colorBlend) * (0.84f + 0.16f * breathA);
                float pWidth = Mathf.Lerp(0.42f, 0.82f, _colorBlend) * (0.95f + 0.05f * breathB);
                float pHeight = Mathf.Lerp(0.62f, 1.24f, _colorBlend);
                _sacredPillarSr.transform.localScale = new Vector3(pWidth, pHeight, 1f);
                _sacredPillarSr.color = new Color(core.r, core.g, core.b, pAlpha);
            }

            // 4D. Blooming Lotus Petal Crown cradling the altar plinth (glows warmly when restored!)
            if (_lotusCrownSr != null)
            {
                float cAlpha = Mathf.Lerp(0.12f, 0.82f, _colorBlend) * (0.88f + 0.12f * breathB);
                float cScale = Mathf.Lerp(0.58f, 0.94f, _colorBlend) * (0.96f + 0.04f * breathA);
                _lotusCrownSr.transform.localScale = new Vector3(cScale, cScale * (0.92f + 0.10f * breathB), 1f);
                _lotusCrownSr.color = new Color(secondary.r, secondary.g, secondary.b, cAlpha);
            }

            // 5. Crisp sparkling crystal core gleam
            if (coreGleamSr != null)
            {
                float gs = Mathf.Lerp(0.46f, 0.72f, breathB);
                coreGleamSr.transform.localScale = new Vector3(gs, gs * 1.24f, 1f);
                coreGleamSr.color = new Color(core.r, core.g, core.b, Mathf.Lerp(0.42f, 0.80f, breathB));
            }

            // 6. Real URP 2D breathing Light2D
            if (altarLight != null)
            {
                altarLight.color = Color.Lerp(primary, secondary, 0.30f);
                float baseInt = Mathf.Lerp(1.22f, 1.82f, _colorBlend);
                altarLight.intensity = baseInt + (breathA - 0.5f) * 0.48f;
                altarLight.pointLightOuterRadius = Mathf.Lerp(5.8f, 7.2f, _colorBlend) + breathA * 0.65f;
            }
        }

        private void ApplyParticlePalette(float blend)
        {
            if (auraMotesPs == null) return;
            var main = auraMotesPs.main;
            Color cA = Color.Lerp(CorruptPrimary, RestoredPrimary, blend);
            Color cB = Color.Lerp(CorruptCore, RestoredSecondary, blend);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(cA.r, cA.g, cA.b, 0.88f),
                new Color(cB.r, cB.g, cB.b, 0.94f));
        }
    }
}
