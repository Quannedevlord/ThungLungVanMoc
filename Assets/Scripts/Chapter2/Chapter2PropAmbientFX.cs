using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    public enum Chapter2PropFxKind
    {
        WhisperingLantern = 0,
        SporeMushroom = 1,
        RuneTabletOrObelisk = 2,
        HollowStump = 3,
        PortalWaystoneDais = 4,
        JadeBrazierFlame = 5,
        BossSanctuarySigil = 6
    }

    /// <summary>
    /// Lightweight per-asset ambient effect controller for all Chapter 2 environmental props &amp; waystone portals
    /// (excluding Campfire Checkpoint which already owns its fire/embers/smoke FX).
    /// - Strictly Unity 6 safe: lazy MaterialPropertyBlock and TwoConstants on all 9 ParticleSystem velocity axes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Chapter2PropAmbientFX : MonoBehaviour
    {
        [SerializeField] private Chapter2PropFxKind fxKind = Chapter2PropFxKind.WhisperingLantern;
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private SpriteRenderer secondaryOverlayRenderer;
        [SerializeField] private SpriteRenderer tertiaryAuraRenderer;
        [SerializeField] private SpriteRenderer rippleRingRenderer;
        [SerializeField] private Light2D accentLight;
        [SerializeField] private ParticleSystem ambientParticles;
        [SerializeField] private Color baseGlowColor = new Color(0.34f, 0.96f, 0.72f, 1f);
        [SerializeField] private float baseLightIntensity = 0.55f;

        private float _phase;
        private Vector3 _baseScale = Vector3.one;
        private Quaternion _baseRot = Quaternion.identity;
        private Vector3 _overlayBaseScale = Vector3.one;
        private Quaternion _overlayBaseRot = Quaternion.identity;
        private Vector3 _auraBaseScale = Vector3.one;
        private Vector3 _rippleBaseScale = Vector3.one;
        private float _portalBoost;

        public void Configure(
            Chapter2PropFxKind kind,
            SpriteRenderer mainSr,
            SpriteRenderer overlaySr,
            Light2D light2D,
            ParticleSystem ps,
            Color glowColor,
            float lightIntensity)
        {
            fxKind = kind;
            targetRenderer = mainSr;
            secondaryOverlayRenderer = overlaySr;
            accentLight = light2D;
            ambientParticles = ps;
            baseGlowColor = glowColor;
            baseLightIntensity = lightIntensity;
            ConfigureParticleProfileSafe();
        }

        public void ConfigureBossSigilExtras(SpriteRenderer auraSr, SpriteRenderer rippleSr)
        {
            tertiaryAuraRenderer = auraSr;
            rippleRingRenderer = rippleSr;
        }

        private void Awake()
        {
            _phase = transform.position.x * 1.13f + transform.position.y * 0.79f;
            _baseScale = transform.localScale;
            _baseRot = transform.localRotation;
            if (secondaryOverlayRenderer != null)
            {
                _overlayBaseScale = secondaryOverlayRenderer.transform.localScale;
                _overlayBaseRot = secondaryOverlayRenderer.transform.localRotation;
            }
            if (tertiaryAuraRenderer != null)
            {
                _auraBaseScale = tertiaryAuraRenderer.transform.localScale;
            }
            if (rippleRingRenderer != null)
            {
                _rippleBaseScale = rippleRingRenderer.transform.localScale;
            }
            ConfigureParticleProfileSafe();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            float t = Time.time + _phase;
            float dt = Time.deltaTime;

            switch (fxKind)
            {
                case Chapter2PropFxKind.WhisperingLantern:
                {
                    // Gentle organic lantern sway + flickering emerald spirit-orb glow
                    float swayDeg = Mathf.Sin(t * 1.65f) * 2.1f + Mathf.Sin(t * 3.1f) * 0.8f;
                    transform.localRotation = _baseRot * Quaternion.Euler(0f, 0f, swayDeg);
                    if (accentLight != null)
                    {
                        float flick = 0.86f + 0.14f * Mathf.Sin(t * 4.4f) + 0.06f * Mathf.Sin(t * 9.3f);
                        accentLight.intensity = baseLightIntensity * flick;
                    }
                    break;
                }
                case Chapter2PropFxKind.SporeMushroom:
                {
                    // Bioluminescent breathing glow + subtle cap pulse
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.1f);
                    float sc = 1.0f + 0.032f * pulse;
                    transform.localScale = new Vector3(_baseScale.x * sc, _baseScale.y * (1.0f + 0.045f * pulse), _baseScale.z);
                    if (accentLight != null)
                    {
                        accentLight.intensity = baseLightIntensity * (0.65f + 0.50f * pulse);
                    }
                    break;
                }
                case Chapter2PropFxKind.RuneTabletOrObelisk:
                {
                    // Steady mystical rune shimmer
                    float shimmer = 0.5f + 0.5f * Mathf.Sin(t * 1.8f);
                    if (accentLight != null)
                    {
                        accentLight.intensity = baseLightIntensity * (0.70f + 0.45f * shimmer);
                    }
                    if (secondaryOverlayRenderer != null)
                    {
                        Color c = baseGlowColor;
                        c.a = 0.20f + 0.24f * shimmer;
                        secondaryOverlayRenderer.color = c;
                    }
                    break;
                }
                case Chapter2PropFxKind.HollowStump:
                {
                    // Eerie inner twilight mist glow breathing out of the hollow trunk
                    float breath = 0.5f + 0.5f * Mathf.Sin(t * 1.45f);
                    if (accentLight != null)
                    {
                        accentLight.intensity = baseLightIntensity * (0.65f + 0.55f * breath);
                    }
                    break;
                }
                case Chapter2PropFxKind.PortalWaystoneDais:
                {
                    // Smooth proximity surge when Aren approaches or steps onto the carved stone dais
                    ArenPlayerController player = ArenPlayerController.Instance;
                    bool near = player != null && !player.IsDead && Vector2.Distance(player.transform.position, transform.position) <= 2.35f;
                    _portalBoost = Mathf.MoveTowards(_portalBoost, near ? 1f : 0f, dt * 3.4f);

                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * (2.2f + _portalBoost * 1.8f));
                    if (secondaryOverlayRenderer != null)
                    {
                        float rotSpeed = Mathf.Lerp(16f, 52f, _portalBoost);
                        secondaryOverlayRenderer.transform.Rotate(0f, 0f, rotSpeed * dt);
                        Color c = baseGlowColor;
                        c.a = Mathf.Lerp(0.46f + 0.18f * pulse, 0.84f + 0.14f * pulse, _portalBoost);
                        secondaryOverlayRenderer.color = c;
                    }
                    if (accentLight != null)
                    {
                        accentLight.intensity = baseLightIntensity * Mathf.Lerp(0.82f + 0.22f * pulse, 1.48f + 0.25f * pulse, _portalBoost);
                    }
                    if (ambientParticles != null)
                    {
                        var em = ambientParticles.emission;
                        em.rateOverTime = Mathf.Lerp(6.5f, 16.0f, _portalBoost);
                    }
                    break;
                }
                case Chapter2PropFxKind.JadeBrazierFlame:
                {
                    // Stone brazier pillar stays 100% STATIC; ONLY the jade flame child flickers & sways!
                    if (secondaryOverlayRenderer != null)
                    {
                        float swayDeg = Mathf.Sin(t * 4.6f) * 5.8f + Mathf.Sin(t * 8.9f) * 2.4f;
                        float lickY = 1.0f + 0.11f * Mathf.Sin(t * 6.8f) + 0.05f * Mathf.Sin(t * 13.4f);
                        float squashX = 1.0f - 0.05f * Mathf.Sin(t * 6.8f);
                        secondaryOverlayRenderer.transform.localRotation = _overlayBaseRot * Quaternion.Euler(0f, 0f, swayDeg);
                        secondaryOverlayRenderer.transform.localScale = new Vector3(
                            _overlayBaseScale.x * squashX,
                            _overlayBaseScale.y * lickY,
                            _overlayBaseScale.z);
                    }
                    if (accentLight != null)
                    {
                        float flick = 0.84f + 0.15f * Mathf.Sin(t * 5.6f) + 0.07f * Mathf.Sin(t * 11.7f);
                        accentLight.intensity = baseLightIntensity * flick;
                    }
                    break;
                }
                case Chapter2PropFxKind.BossSanctuarySigil:
                {
                    // Multi-layered twin counter-rotating arcane floor sigil strictly on GroundDetail (underneath Aren!)
                    ArenPlayerController player = ArenPlayerController.Instance;
                    bool near = player != null && !player.IsDead && Vector2.Distance(player.transform.position, transform.position) <= 2.65f;
                    _portalBoost = Mathf.MoveTowards(_portalBoost, near ? 1f : 0f, dt * 3.2f);

                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * (2.4f + _portalBoost * 2.0f));

                    // Outer rune circle: smooth counter-clockwise spin + emerald-cyan shimmer
                    if (targetRenderer != null)
                    {
                        float outerSpin = Mathf.Lerp(18f, 56f, _portalBoost);
                        targetRenderer.transform.Rotate(0f, 0f, outerSpin * dt);
                        Color outerCol = Color.Lerp(baseGlowColor, new Color(0.54f, 1.0f, 0.90f, 1f), 0.32f * pulse + 0.28f * _portalBoost);
                        outerCol.a = Mathf.Lerp(0.72f + 0.18f * pulse, 0.90f + 0.10f * pulse, _portalBoost);
                        targetRenderer.color = outerCol;
                    }

                    // Inner ancient druid sigil: faster CLOCKWISE counter-rotation + harmonic scale breath
                    if (secondaryOverlayRenderer != null)
                    {
                        float innerSpin = Mathf.Lerp(-34f, -92f, _portalBoost);
                        secondaryOverlayRenderer.transform.Rotate(0f, 0f, innerSpin * dt);
                        float sc = 1.0f + (0.042f + 0.032f * _portalBoost) * Mathf.Sin(t * 3.1f);
                        secondaryOverlayRenderer.transform.localScale = _overlayBaseScale * sc;
                        Color innerCol = Color.Lerp(new Color(0.32f, 0.98f, 0.78f, 1f), new Color(0.84f, 1.0f, 0.88f, 1f), 0.45f * pulse + 0.35f * _portalBoost);
                        innerCol.a = Mathf.Lerp(0.52f + 0.24f * pulse, 0.82f + 0.18f * pulse, _portalBoost);
                        secondaryOverlayRenderer.color = innerCol;
                    }

                    // Soft radial ground glow aura breathing beneath the runes
                    if (tertiaryAuraRenderer != null)
                    {
                        float auraSc = Mathf.Lerp(0.95f, 1.07f, pulse) * Mathf.Lerp(1.0f, 1.12f, _portalBoost);
                        tertiaryAuraRenderer.transform.localScale = _auraBaseScale * auraSc;
                        Color auraCol = baseGlowColor;
                        auraCol.a = Mathf.Lerp(0.20f + 0.14f * pulse, 0.34f + 0.20f * pulse, _portalBoost);
                        tertiaryAuraRenderer.color = auraCol;
                    }

                    // Concentric energy ripple expanding smoothly outward from center
                    if (rippleRingRenderer != null)
                    {
                        float speed = Mathf.Lerp(0.46f, 0.86f, _portalBoost);
                        float frac = Mathf.Repeat(t * speed, 1f);
                        float ripSc = Mathf.Lerp(0.44f, 1.18f, frac);
                        rippleRingRenderer.transform.localScale = _rippleBaseScale * ripSc;
                        float fade = Mathf.Sin(frac * Mathf.PI) * (1f - frac * 0.55f);
                        Color ripCol = Color.Lerp(baseGlowColor, new Color(0.82f, 1.0f, 0.94f, 1f), 0.45f);
                        ripCol.a = fade * Mathf.Lerp(0.46f, 0.78f, _portalBoost);
                        rippleRingRenderer.color = ripCol;
                    }

                    if (accentLight != null)
                    {
                        accentLight.intensity = baseLightIntensity * Mathf.Lerp(0.86f + 0.24f * pulse, 1.35f + 0.32f * pulse, _portalBoost);
                    }

                    if (ambientParticles != null)
                    {
                        var em = ambientParticles.emission;
                        em.rateOverTime = Mathf.Lerp(11.0f, 28.0f, _portalBoost);
                    }
                    break;
                }
            }
        }

        private void ConfigureParticleProfileSafe()
        {
            if (ambientParticles == null) return;
            ambientParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ambientParticles.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;

            var em = ambientParticles.emission;
            em.enabled = true;

            var shape = ambientParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;

            Vector2 vx = new Vector2(-0.12f, 0.12f);
            Vector2 vy = new Vector2(0.16f, 0.42f);
            Vector2 orbZ = Vector2.zero;

            switch (fxKind)
            {
                case Chapter2PropFxKind.WhisperingLantern:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.10f);
                    main.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(0.40f, 1.0f, 0.78f, 0.88f),
                        new Color(0.88f, 1.0f, 0.94f, 0.78f));
                    em.rateOverTime = 4.2f;
                    shape.radius = 0.28f;
                    orbZ = new Vector2(0.8f, 1.6f);
                    vy = new Vector2(0.04f, 0.22f);
                    break;

                case Chapter2PropFxKind.SporeMushroom:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 2.2f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.085f);
                    main.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(baseGlowColor.r, baseGlowColor.g, baseGlowColor.b, 0.80f),
                        new Color(0.55f, 1.0f, 0.84f, 0.72f));
                    em.rateOverTime = 3.5f;
                    shape.radius = 0.34f;
                    vy = new Vector2(0.14f, 0.34f);
                    break;

                case Chapter2PropFxKind.RuneTabletOrObelisk:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.3f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
                    main.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(0.38f, 0.96f, 0.80f, 0.82f),
                        new Color(0.76f, 0.62f, 1.0f, 0.72f));
                    em.rateOverTime = 3.2f;
                    shape.radius = 0.32f;
                    vy = new Vector2(0.18f, 0.44f);
                    break;

                case Chapter2PropFxKind.HollowStump:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.0f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
                    main.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(0.32f, 0.78f, 0.68f, 0.36f),
                        new Color(0.56f, 0.38f, 0.76f, 0.28f));
                    em.rateOverTime = 3.8f;
                    shape.radius = 0.26f;
                    vx = new Vector2(-0.10f, 0.16f);
                    vy = new Vector2(0.18f, 0.38f);
                    break;

                case Chapter2PropFxKind.PortalWaystoneDais:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
                    main.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(baseGlowColor.r, baseGlowColor.g, baseGlowColor.b, 0.88f),
                        new Color(0.90f, 1.0f, 0.96f, 0.78f));
                    em.rateOverTime = 6.5f;
                    shape.radius = 0.68f;
                    orbZ = new Vector2(0.9f, 1.7f);
                    vy = new Vector2(0.28f, 0.66f);
                    break;

                case Chapter2PropFxKind.JadeBrazierFlame:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.45f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
                    main.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(0.38f, 1.0f, 0.80f, 0.92f),
                        new Color(0.84f, 1.0f, 0.94f, 0.82f));
                    em.rateOverTime = 5.5f;
                    shape.radius = 0.20f;
                    vx = new Vector2(-0.14f, 0.14f);
                    vy = new Vector2(0.42f, 0.88f);
                    break;

                case Chapter2PropFxKind.BossSanctuarySigil:
                    main.maxParticles = 64;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.05f, 1.95f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.115f);
                    main.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(0.32f, 1.0f, 0.80f, 0.90f),
                        new Color(0.86f, 1.0f, 0.90f, 0.82f));
                    em.rateOverTime = 11.0f;
                    shape.radius = 0.82f;
                    orbZ = new Vector2(1.35f, 2.55f);
                    vy = new Vector2(0.38f, 0.92f);
                    break;
            }

            // Strictly TwoConstants on all 9 VelocityOverLifetime axes (Unity 6 clean!)
            var vel = ambientParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(vx.x, vx.y);
            vel.y = new ParticleSystem.MinMaxCurve(vy.x, vy.y);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(orbZ.x, orbZ.y);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            if (Application.isPlaying) ambientParticles.Play();
        }
    }
}
