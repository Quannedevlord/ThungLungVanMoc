using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Multi-layered breathing &amp; radiating spiritual aura ("khí tức phát sáng tỏa ra") for Map 2D's
    /// Heart Root Seal Altar (Heart_RootSeal_Altar):
    /// - Lives cleanly inside the altar's SortingGroup (Y_Sorted, order 0) so the entire altar and its
    ///   radiating aura always Y-sort properly BEHIND Aren &amp; the Boss when they stand in front of it!
    /// - Features: pulsing ground energy pool, rotating arcane rune corona, breathing crystal spirit halo,
    ///   twin staggered concentric expanding aura waves, crystal core gleam, additive spiral spirit motes,
    ///   and rhythmic Light2D illumination.
    /// - Seamlessly switches palette between Corrupted Void-Amethyst (battle) and Restored Living Emerald-Gold (victory).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeartRootSealAltarFx : MonoBehaviour
    {
        [Header("Layered Aura Renderers (Inside Altar SortingGroup)")]
        [SerializeField] private SpriteRenderer groundPoolSr;
        [SerializeField] private SpriteRenderer backCoronaSr;
        [SerializeField] private SpriteRenderer spiritHaloSr;
        [SerializeField] private SpriteRenderer pulseRingA;
        [SerializeField] private SpriteRenderer pulseRingB;
        [SerializeField] private SpriteRenderer coreGleamSr;
        [SerializeField] private Light2D altarLight;
        [SerializeField] private ParticleSystem auraMotesPs;

        private bool _isRestored;
        private float _phase;
        private float _colorBlend; // 0 = Corrupted Void-Violet, 1 = Restored Living Emerald-Gold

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
            _colorBlend = _isRestored ? 1f : 0f;
            ApplyParticlePalette(_colorBlend);
            if (auraMotesPs != null && !auraMotesPs.isPlaying) auraMotesPs.Play();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _phase += dt;

            float targetBlend = _isRestored ? 1f : 0f;
            if (!Mathf.Approximately(_colorBlend, targetBlend))
            {
                _colorBlend = Mathf.MoveTowards(_colorBlend, targetBlend, dt * 0.75f);
                ApplyParticlePalette(_colorBlend);
            }

            Color primary   = Color.Lerp(CorruptPrimary,   RestoredPrimary,   _colorBlend);
            Color secondary = Color.Lerp(CorruptSecondary, RestoredSecondary, _colorBlend);
            Color core      = Color.Lerp(CorruptCore,      RestoredCore,      _colorBlend);

            float breathA = 0.5f + 0.5f * Mathf.Sin(_phase * 2.35f);
            float breathB = 0.5f + 0.5f * Mathf.Sin(_phase * 3.80f + 1.2f);

            // 1. Ground radial energy pool gently breathing onto stone tiles
            if (groundPoolSr != null)
            {
                float s = Mathf.Lerp(1.65f, 1.92f, breathA);
                groundPoolSr.transform.localScale = new Vector3(s, s * 0.58f, 1f);
                groundPoolSr.color = new Color(primary.r, primary.g, primary.b, Mathf.Lerp(0.24f, 0.42f, breathA));
            }

            // 2. Wide soft atmospheric outer aura bloom breathing slowly behind the floating crystal
            if (backCoronaSr != null)
            {
                float cs = Mathf.Lerp(2.35f, 2.85f, breathA);
                backCoronaSr.transform.localScale = new Vector3(cs, cs * 0.96f, 1f);
                backCoronaSr.color = new Color(primary.r, primary.g, primary.b, Mathf.Lerp(0.26f, 0.46f, breathA));
            }

            // 3. Soft radiant aura wrapping the floating crystal heart
            if (spiritHaloSr != null)
            {
                float hs = Mathf.Lerp(1.38f, 1.78f, breathB);
                spiritHaloSr.transform.localScale = new Vector3(hs, hs * 1.22f, 1f);
                spiritHaloSr.color = new Color(secondary.r, secondary.g, secondary.b, Mathf.Lerp(0.42f, 0.70f, breathB));
            }

            // 4. Twin staggered expanding spiritual shock-rings ("khí tức tỏa ra"!)
            UpdateExpandingRing(pulseRingA, (_phase * 0.48f) % 1f, secondary);
            UpdateExpandingRing(pulseRingB, (_phase * 0.48f + 0.5f) % 1f, primary);

            // 5. Crisp sparkling crystal core gleam
            if (coreGleamSr != null)
            {
                float gs = Mathf.Lerp(0.54f, 0.80f, breathB);
                coreGleamSr.transform.localScale = new Vector3(gs, gs * 1.28f, 1f);
                coreGleamSr.color = new Color(core.r, core.g, core.b, Mathf.Lerp(0.48f, 0.85f, breathB));
            }

            // 6. Real URP 2D breathing Light2D
            if (altarLight != null)
            {
                altarLight.color = Color.Lerp(primary, secondary, 0.25f);
                float baseInt = Mathf.Lerp(1.22f, 1.72f, _colorBlend);
                altarLight.intensity = baseInt + (breathA - 0.5f) * 0.48f;
                altarLight.pointLightOuterRadius = Mathf.Lerp(5.8f, 6.8f, _colorBlend) + breathA * 0.65f;
            }
        }

        private static void UpdateExpandingRing(SpriteRenderer sr, float t, Color col)
        {
            if (sr == null) return;
            float ease = 1f - (1f - t) * (1f - t);
            float scale = Mathf.Lerp(0.32f, 1.18f, ease);
            sr.transform.localScale = new Vector3(scale, scale * 0.92f, 1f);

            // Smooth fade-in then graceful outward dissipation (soft ethereal wave!)
            float fadeIn = Mathf.Clamp01(t / 0.18f);
            float fadeOut = 1f - t;
            float alpha = fadeIn * fadeOut * fadeOut * 0.56f;
            sr.color = new Color(col.r, col.g, col.b, alpha);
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
