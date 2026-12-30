using System;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;

namespace ThungLungVanMoc.Systems.Boss
{
    /// <summary>
    /// Crisp 64-PPU pixel-art procedural VFX factory and runtime runners for Map 1D's 2-phase Boss.
    /// Automatically honors Sprite overrides assigned in BossGuardianConfig when present.
    /// - Zero flat solid pink boxes/circles: ornate rune rings, chevron laser arrows, layered crescent arcs,
    ///   writhing void tendrils, cracked corrupted floor decals, towering vertical light pillars, and sparks.
    /// - Strictly Unity 6 safe: lazy MaterialPropertyBlock, null-checked renderers, and TwoConstants on all 9 ParticleSystem velocity axes.
    /// </summary>
    public static class BossTelegraphVfx
    {
        private static Sprite _runeRingSprite;
        private static Sprite _runeInnerFillSprite;
        private static Sprite _laserArrowSprite;
        private static Sprite _laserTipSprite;
        private static Sprite _crescentArcSprite;
        private static Sprite[] _voidTendrilVariants;
        private static Sprite[] _corruptedDecalVariants;
        private static Sprite _lightPillarSprite;
        private static Sprite _voidSpearSprite;
        private static Sprite _shieldShardSprite;
        private static Sprite _shockwaveDoubleSprite;
        private static Sprite _dustPuffSprite;
        private static Sprite _softShadowSprite;
        private static Material _dustParticleMat;
        private static Texture2D _dustParticleMatTex;
        private static Sprite _sparkPixelSprite;
        private static Sprite _softAuraSprite;
        private static readonly Dictionary<int, Sprite> _fanSectorCache = new Dictionary<int, Sprite>();

        private static readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private static readonly List<Sprite> _ownedSprites = new List<Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _runeRingSprite = null;
            _runeInnerFillSprite = null;
            _laserArrowSprite = null;
            _laserTipSprite = null;
            _crescentArcSprite = null;
            _voidTendrilVariants = null;
            _corruptedDecalVariants = null;
            _lightPillarSprite = null;
            _voidSpearSprite = null;
            _shieldShardSprite = null;
            _shockwaveDoubleSprite = null;
            _dustPuffSprite = null;
            _softShadowSprite = null;
            _dustParticleMat = null;
            _dustParticleMatTex = null;
            _sparkPixelSprite = null;
            _softAuraSprite = null;
            _fanSectorCache.Clear();
            _ownedTextures.Clear();
            _ownedSprites.Clear();
        }

        public static Sprite GetRuneRingSprite(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.vfxRuneRingSprite != null) return cfg.vfxRuneRingSprite;
            if (_runeRingSprite == null) _runeRingSprite = BuildOrnateRuneRingSprite(128);
            return _runeRingSprite;
        }

        public static Sprite GetLaserArrowSprite(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.vfxLaserArrowSprite != null) return cfg.vfxLaserArrowSprite;
            if (_laserArrowSprite == null) _laserArrowSprite = BuildLaserBeamBodySprite(64, 32);
            return _laserArrowSprite;
        }

        public static Sprite GetLaserTipSprite()
        {
            if (_laserTipSprite == null) _laserTipSprite = BuildLaserArrowTipSprite(48, 32);
            return _laserTipSprite;
        }

        public static Sprite GetCrescentArcSprite(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.vfxCrescentArcSprite != null) return cfg.vfxCrescentArcSprite;
            if (_crescentArcSprite == null) _crescentArcSprite = BuildCrescentArcSprite(128);
            return _crescentArcSprite;
        }

        public static Sprite GetVoidTendrilSprite(BossGuardianConfig cfg, int variantIdx = 0)
        {
            if (cfg != null && cfg.vfxVoidTendrilSprite != null) return cfg.vfxVoidTendrilSprite;
            if (_voidTendrilVariants == null)
            {
                _voidTendrilVariants = new[]
                {
                    BuildVoidTendrilSprite(96, 160, 0f),
                    BuildVoidTendrilSprite(96, 160, 1.35f)
                };
            }
            return _voidTendrilVariants[Mathf.Abs(variantIdx) % _voidTendrilVariants.Length];
        }

        public static Sprite GetCorruptedDecalSprite(BossGuardianConfig cfg, int variantIdx = -1)
        {
            if (cfg != null && cfg.vfxCorruptedDecalSprite != null) return cfg.vfxCorruptedDecalSprite;
            if (_corruptedDecalVariants == null)
            {
                _corruptedDecalVariants = new[]
                {
                    BuildCorruptedDecalSprite(96, 11.3f),
                    BuildCorruptedDecalSprite(96, 37.9f),
                    BuildCorruptedDecalSprite(96, 73.1f)
                };
            }
            int idx = variantIdx >= 0 ? variantIdx : UnityEngine.Random.Range(0, _corruptedDecalVariants.Length);
            return _corruptedDecalVariants[idx % _corruptedDecalVariants.Length];
        }

        public static Sprite GetLightPillarSprite(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.vfxLightPillarSprite != null) return cfg.vfxLightPillarSprite;
            if (_lightPillarSprite == null) _lightPillarSprite = BuildLightPillarSprite(96, 256);
            return _lightPillarSprite;
        }

        public static Sprite GetSoftAuraSprite()
        {
            if (_softAuraSprite == null) _softAuraSprite = BuildSoftAuraSprite(256);
            return _softAuraSprite;
        }

        public static Sprite GetPulseRingSprite(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.vfxPulseRingSprite != null) return cfg.vfxPulseRingSprite;
            if (_shockwaveDoubleSprite == null) _shockwaveDoubleSprite = BuildShockwaveDoubleSprite(256);
            return _shockwaveDoubleSprite;
        }

        public static Sprite GetDustPuffSprite(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.vfxDustPuffSprite != null) return cfg.vfxDustPuffSprite;
            if (_dustPuffSprite == null) _dustPuffSprite = BuildSoftDustPuffSprite(64);
            return _dustPuffSprite;
        }

        public static Sprite GetSoftShadowSprite(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.vfxSoftShadowSprite != null) return cfg.vfxSoftShadowSprite;
            if (_softShadowSprite == null) _softShadowSprite = BuildSoftGroundShadowSprite(128, 64);
            return _softShadowSprite;
        }

        private static Material GetDustParticleMaterial(BossGuardianConfig cfg)
        {
            Sprite puff = GetDustPuffSprite(cfg);
            Texture2D tex = puff != null ? puff.texture : null;
            if (_dustParticleMat == null)
            {
                Shader s = Shader.Find("Sprites/Default");
                if (s != null) _dustParticleMat = new Material(s);
            }
            if (_dustParticleMat != null && tex != null && _dustParticleMatTex != tex)
            {
                _dustParticleMat.mainTexture = tex;
                _dustParticleMatTex = tex;
            }
            return _dustParticleMat != null ? _dustParticleMat : EnemyVfxFactory.UnlitSpriteMaterial;
        }

        private static Sprite GetCurvedFanSectorSprite(float arcDegrees)
        {
            int quantized = Mathf.Clamp(Mathf.RoundToInt(arcDegrees / 15f) * 15, 45, 225);
            if (!_fanSectorCache.TryGetValue(quantized, out Sprite sp) || sp == null)
            {
                sp = BuildCurvedFanSectorSprite(128, quantized);
                _fanSectorCache[quantized] = sp;
            }
            return sp;
        }

        private static Sprite RuneInnerFillSprite
        {
            get
            {
                if (_runeInnerFillSprite == null) _runeInnerFillSprite = BuildRuneInnerFillSprite(256);
                return _runeInnerFillSprite;
            }
        }

        private static Sprite VoidSpearSprite
        {
            get
            {
                if (_voidSpearSprite == null) _voidSpearSprite = BuildVoidSpearSprite(64, 24);
                return _voidSpearSprite;
            }
        }

        private static Sprite ShieldShardSprite
        {
            get
            {
                if (_shieldShardSprite == null) _shieldShardSprite = BuildShieldShardSprite(20);
                return _shieldShardSprite;
            }
        }

        private static Sprite ShockwaveDoubleSprite
        {
            get
            {
                if (_shockwaveDoubleSprite == null) _shockwaveDoubleSprite = BuildShockwaveDoubleSprite(256);
                return _shockwaveDoubleSprite;
            }
        }

        private static Sprite SparkPixelSprite
        {
            get
            {
                if (_sparkPixelSprite == null) _sparkPixelSprite = BuildSparkPixelSprite(32);
                return _sparkPixelSprite;
            }
        }

        // =========================================================================
        // Spawners
        // =========================================================================

        public static BossRuneCircleTelegraph SpawnRuneCircleTelegraph(
            Transform owner,
            Vector3 worldPos,
            float radius,
            float duration,
            Color primaryColor,
            Color coreColor,
            BossGuardianConfig cfg)
        {
            GameObject go = new GameObject("VFX_BossRuneCircleTelegraph");
            go.transform.position = worldPos;
            BossRuneCircleTelegraph runner = go.AddComponent<BossRuneCircleTelegraph>();
            runner.Init(owner, radius, duration, primaryColor, coreColor, GetRuneRingSprite(cfg), RuneInnerFillSprite);
            return runner;
        }

        public static BossLaserArrowTelegraph SpawnLaserArrowTelegraph(
            Transform owner,
            Vector3 worldOrigin,
            Vector2 direction,
            float length,
            float width,
            float duration,
            Color beamColor,
            BossGuardianConfig cfg)
        {
            GameObject go = new GameObject("VFX_BossLaserArrowTelegraph");
            go.transform.position = worldOrigin;
            BossLaserArrowTelegraph runner = go.AddComponent<BossLaserArrowTelegraph>();
            bool hasCustomArrowSprite = cfg != null && cfg.vfxLaserArrowSprite != null;
            runner.Init(owner, direction, length, width, duration, beamColor,
                GetLaserArrowSprite(cfg), hasCustomArrowSprite ? null : GetLaserTipSprite());
            return runner;
        }

        public static BossConeSectorTelegraph SpawnConeSectorTelegraph(
            Transform owner,
            Vector3 worldOrigin,
            Vector2 direction,
            float range,
            float arcDegrees,
            float duration,
            Color tintColor)
        {
            GameObject go = new GameObject("VFX_BossConeTelegraph");
            go.transform.position = worldOrigin;
            BossConeSectorTelegraph runner = go.AddComponent<BossConeSectorTelegraph>();
            runner.Init(owner, direction, range, arcDegrees, duration, tintColor, GetCurvedFanSectorSprite(arcDegrees));
            return runner;
        }

        public static void SpawnCrescentArcVfx(
            Vector3 worldPos,
            Vector2 dir,
            float range,
            bool flipArc,
            Color primaryColor,
            Color coreColor,
            BossGuardianConfig cfg,
            bool isPhase2Echo = false)
        {
            GameObject go = new GameObject("VFX_BossCrescentArc");
            Vector2 d = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
            go.transform.position = worldPos + (Vector3)(d * (range * 0.22f)) + new Vector3(0f, 0.36f, 0f);
            BossCrescentArcRunner runner = go.AddComponent<BossCrescentArcRunner>();
            runner.Init(d, range, flipArc, primaryColor, coreColor, GetCrescentArcSprite(cfg), SparkPixelSprite, isPhase2Echo);
        }

        public static BossVoidSpearProjectile SpawnVoidSpearProjectile(
            Transform owner,
            Vector3 spawnPos,
            Vector2 dir,
            float speed,
            float maxRange,
            int damage,
            Color tintColor)
        {
            GameObject go = new GameObject("VFX_BossVoidSpear");
            go.transform.position = spawnPos;
            BossVoidSpearProjectile proj = go.AddComponent<BossVoidSpearProjectile>();
            proj.Init(owner, dir, speed, maxRange, damage, tintColor, VoidSpearSprite, SparkPixelSprite);
            return proj;
        }

        public static void SpawnTendrilFanSweepVfx(
            Vector3 origin,
            Vector2 centerDir,
            float range,
            float arcDegrees,
            int tendrilCount,
            float decalDuration,
            int decalTickDamage,
            BossGuardianConfig cfg)
        {
            Vector2 baseDir = centerDir.sqrMagnitude > 0.001f ? centerDir.normalized : Vector2.down;
            float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
            int count = Mathf.Clamp(tendrilCount, 5, 9);

            // Soft 256px Bilinear magenta core flash at lash origin
            GameObject coreFlashGo = new GameObject("VFX_BossTendrilCoreFlash");
            coreFlashGo.transform.position = origin + new Vector3(0f, 0.24f, 0f);
            coreFlashGo.AddComponent<BossQuickAuraFlashRunner>().Init(
                GetSoftAuraSprite(),
                startScale: 0.75f,
                endScale: 2.85f,
                duration: 0.28f,
                tint: new Color(0.56f, 0.11f, 0.23f, 0.54f));

            // Imposing central corrupted fissure beneath the sweep
            SpawnCorruptedFloorDecal(origin + (Vector3)(baseDir * 1.15f), visualDiameter: 3.4f, duration: Mathf.Min(decalDuration, 2.8f),
                tickDamage: decalTickDamage, cfg: cfg, maxAlpha: 0.78f);

            for (int i = 0; i < count; i++)
            {
                float frac = count == 1 ? 0.5f : (float)i / (count - 1);
                float ang = baseAngle + Mathf.Lerp(-arcDegrees * 0.5f, arcDegrees * 0.5f, frac);
                float rad = ang * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                GameObject go = new GameObject($"VFX_BossTendrilWhip_{i}");
                go.transform.position = origin + (Vector3)(dir * 0.45f) + new Vector3(0f, 0.16f, 0f);
                BossTendrilWhipRunner whip = go.AddComponent<BossTendrilWhipRunner>();
                // Fierce crisp outward spikes (~0.85-1.0x crisp pixel sharpness)
                whip.Init(dir, range * UnityEngine.Random.Range(0.56f, 0.68f), i * 0.016f, GetVoidTendrilSprite(cfg, i), flipX: (i % 2 == 1));

                // Deposit satellite corrupted floor rifts with small upward tendrils along the sweep fan
                if (i % 2 == 0)
                {
                    float dist = range * UnityEngine.Random.Range(0.46f, 0.76f);
                    SpawnCorruptedFloorDecal(origin + (Vector3)(dir * dist), visualDiameter: UnityEngine.Random.Range(2.2f, 2.7f),
                        duration: Mathf.Min(decalDuration, 2.5f), tickDamage: decalTickDamage, cfg: cfg, maxAlpha: 0.76f);
                }
            }

            SpawnGroundSlamStoneDust(origin + new Vector3(0f, 0.14f, 0f), cfg);
        }

        /// <summary>
        /// Dramatic 360-degree radial tendril burst + wide shockwave + fissure decal for Phase 2 Heavy Scythe
        /// Slams & Void Thrust finishes (restores and boosts the heavyweight radial burst impact feel!).
        /// </summary>
        public static void SpawnRadialTendrilBurstVfx(
            Vector3 origin,
            int tendrilCount,
            float tendrilLength,
            float decalDiameter,
            float shockwaveRadius,
            int tickDamage,
            BossGuardianConfig cfg)
        {
            int count = Mathf.Clamp(tendrilCount, 6, 10);
            float baseOffset = UnityEngine.Random.Range(0f, 360f / count);

            GameObject flashGo = new GameObject("VFX_BossRadialCoreFlash");
            flashGo.transform.position = origin + new Vector3(0f, 0.22f, 0f);
            flashGo.AddComponent<BossQuickAuraFlashRunner>().Init(
                GetSoftAuraSprite(),
                startScale: 0.85f,
                endScale: decalDiameter * 1.15f,
                duration: 0.30f,
                tint: new Color(0.90f, 0.34f, 0.78f, 0.56f));

            SpawnCorruptedFloorDecal(origin, visualDiameter: decalDiameter, duration: 2.3f, tickDamage: tickDamage, cfg: cfg, maxAlpha: 0.78f);

            for (int i = 0; i < count; i++)
            {
                float ang = baseOffset + (360f / count) * i + UnityEngine.Random.Range(-8f, 8f);
                float rad = ang * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                GameObject go = new GameObject($"VFX_BossRadialTendril_{i}");
                go.transform.position = origin + (Vector3)(dir * 0.42f) + new Vector3(0f, 0.14f, 0f);
                go.AddComponent<BossTendrilWhipRunner>().Init(
                    dir,
                    tendrilLength * UnityEngine.Random.Range(0.88f, 1.04f),
                    delay: (i % 3) * 0.015f,
                    sp: GetVoidTendrilSprite(cfg, i),
                    flipX: (i % 2 == 1));
            }

            SpawnBossShockwaveVfx(origin + new Vector3(0f, 0.10f, 0f), shockwaveRadius,
                new Color(0.92f, 0.30f, 0.70f, 0.86f), new Color(0.76f, 0.44f, 0.96f, 0.80f),
                shakeIntensity: 0.18f, cfg: cfg);
            SpawnGroundSlamStoneDust(origin + new Vector3(0f, 0.12f, 0f), cfg);
            SpawnVoidEmberRiseBurst(origin, count: 14, cfg: cfg);
        }

        /// <summary>
        /// Massive 3D-feeling floor void rift eruption: large semi-transparent corrupted fissure decal +
        /// staggered upward tentacles bursting from the crack in a crown (-25..+25 deg) + rising magenta
        /// embers & cool slate-grey stone chips. Back tendrils render behind Aren/Boss for clean readability.
        /// </summary>
        public static void SpawnFloorVoidTendrilEruption(
            Vector3 worldPos,
            float decalDiameter,
            float decalDuration,
            int upwardTendrilCount,
            int tickDamage,
            BossGuardianConfig cfg)
        {
            SpawnCorruptedFloorDecal(worldPos, visualDiameter: decalDiameter, duration: decalDuration,
                tickDamage: tickDamage, cfg: cfg, maxAlpha: 0.82f);

            int count = Mathf.Clamp(upwardTendrilCount, 2, 10);
            float spreadHalf = decalDiameter * 0.34f;
            Sprite tendrilSp = GetVoidTendrilSprite(cfg, 0);

            for (int i = 0; i < count; i++)
            {
                float frac = count == 1 ? 0.5f : (float)i / (count - 1);
                float angleDeg = Mathf.Lerp(-25f, 25f, frac) + UnityEngine.Random.Range(-4f, 4f);
                float offsetX = Mathf.Lerp(-spreadHalf, spreadHalf, frac) + UnityEngine.Random.Range(-0.18f, 0.18f);
                bool isBackRow = (i % 2 == 0);
                float offsetY = isBackRow ? UnityEngine.Random.Range(0.18f, 0.48f) : UnityEngine.Random.Range(-0.42f, -0.10f);
                float heightScale = Mathf.Lerp(1.65f, 2.35f, 1f - Mathf.Abs(frac - 0.5f) * 1.4f) * (decalDiameter / 3.4f);
                heightScale = Mathf.Clamp(heightScale, 1.55f, 2.85f);

                GameObject go = new GameObject($"VFX_FloorUpwardTendril_{i}");
                go.transform.position = worldPos + new Vector3(offsetX, offsetY, 0f);
                go.AddComponent<BossUpwardTentacleRunner>().Init(
                    tiltAngleDeg: angleDeg,
                    targetWorldHeight: heightScale,
                    delay: i * 0.022f,
                    lingerDuration: UnityEngine.Random.Range(0.46f, 0.60f),
                    sp: tendrilSp,
                    flipX: (i % 2 == 1),
                    isBackRow: isBackRow);
            }

            SpawnGroundSlamStoneDust(worldPos + new Vector3(0f, 0.10f, 0f), cfg);
            SpawnVoidEmberRiseBurst(worldPos, count: count * 3 + 4, cfg: cfg);
        }

        /// <summary>
        /// Grand Phase 2 Transition KneelSlam crown: 10 upward/radial ground tendrils erupting in a circle
        /// around the Boss + lingering 4.6u corrupted scorch circle + rising void embers.
        /// </summary>
        public static void SpawnTransitionTendrilCrown(Vector3 origin, BossGuardianConfig cfg)
        {
            SpawnCorruptedFloorDecal(origin, visualDiameter: 4.6f, duration: 3.6f, tickDamage: 0, cfg: cfg, maxAlpha: 0.80f);

            Sprite tendrilSp = GetVoidTendrilSprite(cfg, 0);
            const int count = 10;
            for (int i = 0; i < count; i++)
            {
                float ang = (360f / count) * i;
                float rad = ang * Mathf.Deg2Rad;
                Vector3 ringPos = origin + new Vector3(Mathf.Cos(rad) * 1.75f, Mathf.Sin(rad) * 1.15f, 0f);
                bool isBackRow = Mathf.Sin(rad) >= 0f;
                float tilt = -Mathf.Cos(rad) * 26f;

                GameObject go = new GameObject($"VFX_TransitionCrownTendril_{i}");
                go.transform.position = ringPos;
                go.AddComponent<BossUpwardTentacleRunner>().Init(
                    tiltAngleDeg: tilt,
                    targetWorldHeight: UnityEngine.Random.Range(2.15f, 2.75f),
                    delay: (i % 5) * 0.024f,
                    lingerDuration: 0.68f,
                    sp: tendrilSp,
                    flipX: (i % 2 == 1),
                    isBackRow: isBackRow);
            }

            SpawnVoidEmberRiseBurst(origin, count: 24, cfg: cfg);
        }

        /// <summary>
        /// Telegraphed satellite floor rift: shows fair violet-magenta crack ring + ground rubble for
        /// ~0.68s before erupting into a 2.6-3.0u corrupted rift with 3-4 upward tentacles & fair AoE hit!
        /// </summary>
        public static void SpawnSatelliteVoidRiftTelegraph(
            Transform owner,
            Vector3 worldPos,
            float radius,
            float telegraphDuration,
            int damage,
            BossGuardianConfig cfg,
            Action onEruptSfx = null)
        {
            GameObject go = new GameObject("VFX_BossSatelliteVoidRift");
            go.transform.position = worldPos;
            go.AddComponent<BossSatelliteRiftRunner>().Init(
                owner, radius, telegraphDuration, damage,
                GetRuneRingSprite(cfg), RuneInnerFillSprite, cfg, onEruptSfx);
        }

        public static void SpawnCorruptedFloorDecal(
            Vector3 worldPos,
            float visualDiameter,
            float duration,
            int tickDamage,
            BossGuardianConfig cfg,
            float maxAlpha = 0.78f,
            Color? customTint = null)
        {
            GameObject go = new GameObject("VFX_BossCorruptedDecal");
            go.transform.position = worldPos;
            BossCorruptedDecalRunner decal = go.AddComponent<BossCorruptedDecalRunner>();
            decal.Init(visualDiameter, duration, tickDamage, GetCorruptedDecalSprite(cfg), maxAlpha, customTint.HasValue ? customTint.Value : Color.white);
        }

        public static void SpawnCyanRuneCrackDecal(Vector3 worldPos, float visualDiameter, float duration, BossGuardianConfig cfg)
        {
            SpawnCorruptedFloorDecal(
                worldPos,
                visualDiameter: visualDiameter,
                duration: duration,
                tickDamage: 0,
                cfg: cfg,
                maxAlpha: 0.44f,
                customTint: new Color(0.52f, 0.90f, 1.0f, 1f));
        }

        public static void SpawnCyanImpactSparks(Vector3 worldPos, Vector2 dir, int count = 9)
        {
            GameObject go = new GameObject("VFX_BossCyanSparks");
            go.transform.position = worldPos;
            go.AddComponent<BossSparkBurstRunner>().Init(
                dir,
                count: count,
                speedMin: 2.2f,
                speedMax: 5.4f,
                lifetime: 0.30f,
                colorA: new Color(0.66f, 0.96f, 1.0f, 0.95f),
                colorB: new Color(0.92f, 0.98f, 1.0f, 0.90f),
                sprite: SparkPixelSprite,
                scale: 0.85f);
        }

        public static void SpawnVoidEmberRiseBurst(Vector3 worldPos, int count, BossGuardianConfig cfg)
        {
            SpawnAmbientBurstParticles(
                worldPos + new Vector3(0f, 0.14f, 0f),
                colorA: new Color(0.96f, 0.34f, 0.76f, 0.72f),
                colorB: new Color(0.68f, 0.28f, 0.94f, 0.58f),
                burstCount: Mathf.Clamp(count, 6, 32),
                speedMin: 1.0f,
                speedMax: 3.4f,
                lifetime: 0.62f,
                sizeMin: 0.10f,
                sizeMax: 0.20f,
                cfg: cfg);
        }

        public static BossTargetRuneBurstRunner SpawnTargetLockedRuneBurst(
            Transform owner,
            Transform target,
            Vector3 fallbackPos,
            float trackDuration,
            float lockDuration,
            float radius,
            int damage,
            BossGuardianConfig cfg,
            Action onDetonateSfx = null)
        {
            GameObject go = new GameObject("VFX_BossTargetRuneBurst");
            go.transform.position = target != null ? target.position : fallbackPos;
            BossTargetRuneBurstRunner runner = go.AddComponent<BossTargetRuneBurstRunner>();
            runner.Init(owner, target, trackDuration, lockDuration, radius, damage,
                GetRuneRingSprite(cfg), RuneInnerFillSprite, GetLightPillarSprite(cfg), cfg, onDetonateSfx);
            return runner;
        }

        public static void SpawnLightPillarVfx(
            Vector3 worldPos,
            float width,
            float height,
            float duration,
            Color primaryColor,
            Color coreColor,
            BossGuardianConfig cfg)
        {
            GameObject go = new GameObject("VFX_BossLightPillar");
            go.transform.position = worldPos;
            BossLightPillarRunner runner = go.AddComponent<BossLightPillarRunner>();
            // Use smooth 512px Bilinear pulse ring for base ring so large 6-8u expansions have ZERO stair-stepping
            runner.Init(width, height, duration, primaryColor, coreColor, GetLightPillarSprite(cfg), GetPulseRingSprite(cfg), GetSoftAuraSprite());
        }

        public static void SpawnBossShockwaveVfx(
            Vector3 worldPos,
            float radius,
            Color primaryColor,
            Color accentColor,
            float shakeIntensity = 0.22f,
            BossGuardianConfig cfg = null)
        {
            GameObject go = new GameObject("VFX_BossShockwave");
            go.transform.position = worldPos;
            BossShockwaveRingRunner runner = go.AddComponent<BossShockwaveRingRunner>();
            runner.Init(radius, primaryColor, accentColor, GetPulseRingSprite(cfg), SparkPixelSprite);

            if (shakeIntensity > 0.001f && CombatFeelManager.Instance != null)
            {
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, shakeIntensity, 0.24f);
            }
        }

        public static void SpawnFootstepDustPuff(Vector3 worldPos, BossGuardianConfig cfg = null)
        {
            // Cool muted temple-stone slate-grey / pale blue matching dark Map 1D flagstones
            SpawnAmbientBurstParticles(
                worldPos,
                colorA: new Color(0.54f, 0.60f, 0.72f, 0.36f),
                colorB: new Color(0.40f, 0.46f, 0.58f, 0.28f),
                burstCount: 5,
                speedMin: 0.45f,
                speedMax: 1.35f,
                lifetime: 0.38f,
                sizeMin: 0.16f,
                sizeMax: 0.28f,
                cfg: cfg);
        }

        public static void SpawnGroundSlamStoneDust(Vector3 worldPos, BossGuardianConfig cfg = null)
        {
            // Cool muted slate-grey / pale temple-stone blue (replaces warm tan/brown slam dust)
            SpawnAmbientBurstParticles(
                worldPos,
                colorA: new Color(0.56f, 0.62f, 0.74f, 0.40f),
                colorB: new Color(0.42f, 0.48f, 0.60f, 0.30f),
                burstCount: 16,
                speedMin: 1.4f,
                speedMax: 4.2f,
                lifetime: 0.48f,
                sizeMin: 0.18f,
                sizeMax: 0.32f,
                cfg: cfg);
        }

        public static void SpawnShieldClangSparks(Vector3 worldPos, Vector2 outwardDir)
        {
            GameObject go = new GameObject("VFX_BossShieldClang");
            go.transform.position = worldPos;
            BossSparkBurstRunner runner = go.AddComponent<BossSparkBurstRunner>();
            runner.Init(
                outwardDir,
                count: 10,
                speedMin: 2.6f,
                speedMax: 6.2f,
                lifetime: 0.34f,
                colorA: new Color(1.0f, 0.94f, 0.62f, 1f),
                colorB: new Color(0.65f, 0.92f, 1.0f, 1f),
                sprite: SparkPixelSprite,
                scale: 1.15f);
        }

        public static void SpawnShieldShatterVfx(Vector3 worldPos)
        {
            GameObject go = new GameObject("VFX_BossShieldShatter");
            go.transform.position = worldPos;
            BossSparkBurstRunner runner = go.AddComponent<BossSparkBurstRunner>();
            runner.Init(
                Vector2.up,
                count: 16,
                speedMin: 3.4f,
                speedMax: 7.8f,
                lifetime: 0.78f,
                colorA: new Color(0.84f, 0.78f, 0.96f, 1f),
                colorB: new Color(0.659f, 0.196f, 0.361f, 1f),
                sprite: ShieldShardSprite,
                scale: 1.15f,
                fullCircle: true,
                gravity: 6.2f);
        }

        public static ParticleSystem SpawnAmbientBurstParticles(
            Vector3 worldPos,
            Color colorA,
            Color colorB,
            int burstCount,
            float speedMin,
            float speedMax,
            float lifetime = 0.65f,
            float sizeMin = 0.18f,
            float sizeMax = 0.34f,
            BossGuardianConfig cfg = null)
        {
            GameObject go = new GameObject("VFX_BossParticleBurst");
            go.transform.position = worldPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = lifetime;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.55f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(burstCount, 4, 60)) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.35f;

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.95f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.55f, 0.48f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = "Props_High";
                pr.sortingOrder = 10;
                pr.sharedMaterial = GetDustParticleMaterial(cfg);
            }

            ps.Play();
            return ps;
        }

        // =========================================================================
        // Crisp Procedural 64-PPU Pixel-Art Texture Generators
        // =========================================================================

        private static Sprite MakeSprite(Texture2D tex, Vector2 pivot, float ppu, FilterMode filterMode = FilterMode.Point)
        {
            tex.filterMode = filterMode;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu, 0, SpriteMeshType.FullRect);
            _ownedTextures.Add(tex);
            _ownedSprites.Add(sp);
            return sp;
        }

        private static Sprite BuildOrnateRuneRingSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float rOut = half - 1.5f;
            float rMid = rOut - 9.5f;
            float rIn = rOut * 0.56f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float normAng = (ang + Mathf.PI) / (Mathf.PI * 2f);
                    Color c = Color.clear;

                    // Crisp outer double rim
                    if (Mathf.Abs(d - rOut) <= 1.35f)
                        c = new Color(1f, 0.96f, 0.98f, 0.98f);
                    else if (Mathf.Abs(d - (rOut - 3.0f)) <= 0.9f)
                        c = new Color(1f, 0.72f, 0.85f, 0.82f);
                    // Segmented arcane rune band between rMid and rOut-4
                    else if (d < rOut - 4.0f && d > rMid + 1.4f)
                    {
                        float runeCell = normAng * 16f;
                        int idx = Mathf.FloorToInt(runeCell);
                        float frac = runeCell - idx;
                        float radialFrac = (d - (rMid + 1.4f)) / ((rOut - 4.0f) - (rMid + 1.4f));
                        bool glyphBar = (frac > 0.22f && frac < 0.78f) && (Mathf.Abs(radialFrac - 0.5f) < 0.14f || (idx % 2 == 0 && Mathf.Abs(frac - 0.5f) < 0.10f));
                        bool diamondTick = (frac > 0.34f && frac < 0.66f) && (Mathf.Abs(frac - 0.5f) + Mathf.Abs(radialFrac - 0.5f) < 0.34f) && (idx % 2 == 1);
                        if (glyphBar || diamondTick)
                            c = new Color(1f, 0.86f, 0.92f, 0.88f);
                    }
                    // Middle crisp ring
                    else if (Mathf.Abs(d - rMid) <= 1.15f)
                        c = new Color(1f, 0.78f, 0.88f, 0.90f);
                    // Inner geometric star compass
                    else if (Mathf.Abs(d - rIn) <= 0.95f)
                    {
                        int seg = Mathf.FloorToInt(normAng * 24f);
                        if (seg % 2 == 0) c = new Color(1f, 0.68f, 0.84f, 0.68f);
                    }

                    // 8 cardinal/diagonal diamond compass pips on outer rim
                    for (int k = 0; k < 8; k++)
                    {
                        float ka = k * (Mathf.PI * 0.25f);
                        float px = Mathf.Cos(ka) * (rOut - 1.5f);
                        float py = Mathf.Sin(ka) * (rOut - 1.5f);
                        float manh = Mathf.Abs(dx - px) + Mathf.Abs(dy - py);
                        if (manh <= (k % 2 == 0 ? 4.2f : 2.8f))
                        {
                            c = new Color(1f, 1f, 1f, 0.98f);
                            break;
                        }
                    }

                    cols[y * size + x] = c;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildRuneInnerFillSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float rMax = half - 3f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > rMax + 2f) { cols[y * size + x] = Color.clear; continue; }

                    float edge = d / rMax;
                    float clip = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1.01f - edge) / 0.05f));
                    // Pure smooth Bilinear radial energy fill + soft concentric outer/mid ring (ZERO "+" crosshair spokes!)
                    float baseA = Mathf.Lerp(0.08f, 0.34f, edge * edge);
                    float outerRim = Mathf.Exp(-Mathf.Pow((edge - 0.94f) / 0.036f, 2f)) * 0.70f;
                    float midRim = Mathf.Exp(-Mathf.Pow((edge - 0.62f) / 0.026f, 2f)) * 0.24f;
                    float a = Mathf.Clamp01(Mathf.Max(baseA, Mathf.Max(outerRim, midRim)) * clip);
                    cols[y * size + x] = a > 0.004f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size, FilterMode.Bilinear);
        }

        private static Sprite BuildLaserBeamBodySprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs(y - cy);
                float ndy = dy / Mathf.Max(1f, cy);

                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    // Feather cleanly only near origin (x < 6); keep straight uniform beam edge-to-edge into tip
                    float startFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(nx / 0.10f));
                    float edgeMask = Mathf.Pow(Mathf.Clamp01(1f - ndy), 2.2f);
                    float core = Mathf.Exp(-(dy * dy) / 2.2f) * edgeMask;
                    float glow = Mathf.Exp(-(dy * dy) / 14.0f) * edgeMask;
                    float a = Mathf.Clamp01((core * 0.90f + glow * 0.38f) * startFade);

                    if (a > 0.01f)
                    {
                        float whiteMix = Mathf.Clamp01(core * 0.72f);
                        // Keep RGB restrained below HDR Bloom blowout so the beam stays razor-straight (never blooms into an oval)
                        cols[y * w + x] = new Color(
                            Mathf.Lerp(0.86f, 0.94f, whiteMix),
                            Mathf.Lerp(0.22f, 0.80f, whiteMix),
                            Mathf.Lerp(0.46f, 0.88f, whiteMix),
                            a);
                    }
                    else
                    {
                        cols[y * w + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(cols);
            // Pivot left-center (0, 0.5), PPU = w so localScale.x == exact shaft length
            return MakeSprite(tex, new Vector2(0f, 0.5f), w, FilterMode.Bilinear);
        }

        private static Sprite BuildLaserArrowTipSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs(y - cy);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    Color c = Color.clear;

                    // Crisp sharp forward triangle spanning x = 4..w-3, never stretched by beam length!
                    if (x >= 4 && x <= w - 3)
                    {
                        float tipFrac = Mathf.Clamp01((w - 3f - x) / (w - 7f));
                        float halfTipW = tipFrac * (cy * 0.76f);
                        if (dy <= halfTipW + 2.5f)
                        {
                            if (dy <= halfTipW)
                            {
                                float spine = 1f - (dy / Mathf.Max(0.8f, halfTipW));
                                float whiteMix = Mathf.Pow(spine, 1.9f) * 0.80f;
                                c = new Color(
                                    Mathf.Lerp(0.88f, 0.95f, whiteMix),
                                    Mathf.Lerp(0.24f, 0.84f, whiteMix),
                                    Mathf.Lerp(0.48f, 0.90f, whiteMix),
                                    0.96f);
                            }
                            else
                            {
                                float halo = 1f - (dy - halfTipW) / 2.5f;
                                c = new Color(0.88f, 0.24f, 0.50f, halo * halo * 0.34f);
                            }
                        }
                    }

                    // Short tapered stem blending smoothly into the LaserLine shaft
                    if (c.a <= 0.01f && x <= 10)
                    {
                        float edgeMask = Mathf.Pow(Mathf.Clamp01(1f - dy / cy), 2.0f);
                        float glow = Mathf.Exp(-(dy * dy) / 10.0f) * edgeMask * (1f - x / 11f);
                        if (glow > 0.02f) c = new Color(0.88f, 0.26f, 0.52f, glow * 0.55f);
                    }

                    cols[y * w + x] = c;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.08f, 0.5f), h, FilterMode.Bilinear);
        }

        private static Sprite BuildCrescentArcSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float outerR = half - 3.0f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float absAng = Mathf.Abs(ang);
                    Color c = Color.clear;

                    // True curved crescent wrapping ~156 deg around +X, tapering cleanly to sharp horns
                    const float maxHalfArc = 78f * Mathf.Deg2Rad;
                    if (absAng <= maxHalfArc && d <= outerR)
                    {
                        float arcFrac = 1f - (absAng / maxHalfArc); // 1 at blade apex (+X), 0 at horns
                        float thickness = outerR * (0.04f + 0.34f * Mathf.Pow(arcFrac, 0.65f));
                        float innerR = outerR - thickness;

                        if (d >= innerR)
                        {
                            float bladeFrac = (d - innerR) / Mathf.Max(1f, thickness); // 0 inner trail -> 1 outer leading edge
                            float tipSoft = Mathf.Clamp01(arcFrac * 3.4f);
                            float alpha = Mathf.Lerp(0.18f, 0.96f, Mathf.Pow(bladeFrac, 0.72f)) * tipSoft;

                            if (bladeFrac >= 0.78f)
                                c = new Color(1f, 0.95f, 0.98f, alpha);
                            else if (bladeFrac >= 0.42f)
                                c = new Color(1f, 0.38f + 0.40f * bladeFrac, 0.66f + 0.24f * bladeFrac, alpha * 0.92f);
                            else
                                c = new Color(0.76f, 0.14f, 0.48f, alpha * 0.78f);
                        }
                    }

                    cols[y * size + x] = c;
                }
            }
            tex.SetPixels(cols);
            // PPU = half so radius == 1.0 world unit at scale (1,1,1)
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), half);
        }

        private static Sprite BuildVoidTendrilSprite(int w, int h, float curvePhase)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float cx = (w - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float baseEase = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(ny * 2.2f));
                // Smooth multi-curve organic S-bend whip (no stiff zig-zag spikes)
                float sway =
                    Mathf.Sin(ny * Mathf.PI * 1.55f + curvePhase) * (w * 0.22f) * baseEase +
                    Mathf.Sin(ny * Mathf.PI * 3.10f + curvePhase * 0.6f) * (w * 0.055f) * ny;
                float halfW = Mathf.Lerp(w * 0.17f, 1.5f, Mathf.Pow(ny, 0.68f));
                float baseFade = Mathf.Clamp01(ny * 10f);
                float tipFade = Mathf.Clamp01((1f - ny) * 9f);

                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x - cx) - sway);
                    Color c = Color.clear;

                    if (dx <= halfW + 4.5f)
                    {
                        float norm = dx / Mathf.Max(1.2f, halfW);
                        if (norm <= 1.0f)
                        {
                            float edge = norm;
                            Color bodyCol;
                            if (edge > 0.78f)
                                bodyCol = new Color(0.11f, 0.05f, 0.18f, 0.94f); // deep obsidian shadow ink
                            else if (edge < 0.24f)
                                bodyCol = Color.Lerp(new Color(0.56f, 0.11f, 0.23f, 0.92f), new Color(0.66f, 0.20f, 0.36f, 0.90f), 1f - edge / 0.24f); // wine-crimson vein core
                            else
                                bodyCol = Color.Lerp(new Color(0.32f, 0.11f, 0.42f, 0.94f), new Color(0.16f, 0.06f, 0.24f, 0.94f), (edge - 0.24f) / 0.54f);
                            bodyCol.a *= baseFade * Mathf.Lerp(0.45f, 1f, tipFade);
                            c = bodyCol;
                        }
                        else
                        {
                            // Soft dark-violet misty outer aura along the tapering whip
                            float haloFrac = 1f - (dx - halfW) / 4.5f;
                            c = new Color(0.46f, 0.14f, 0.58f, haloFrac * haloFrac * 0.34f * baseFade * tipFade);
                        }
                    }

                    cols[y * w + x] = c;
                }
            }
            tex.SetPixels(cols);
            // Pivot at base (0.5, 0.03), PPU = h so localScale.y == world length
            return MakeSprite(tex, new Vector2(0.5f, 0.03f), h);
        }

        private static float Hash2D(int ix, int iy, float seed)
        {
            float n = Mathf.Sin(ix * 127.1f + iy * 311.7f + seed * 74.7f) * 43758.5453f;
            return n - Mathf.Floor(n);
        }

        private static float ValueNoise2D(float x, float y, float seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);
            float a = Hash2D(ix, iy, seed);
            float b = Hash2D(ix + 1, iy, seed);
            float c = Hash2D(ix, iy + 1, seed);
            float d = Hash2D(ix + 1, iy + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }

        private static float Fbm2D(float x, float y, float seed)
        {
            float sum = 0f;
            float amp = 0.55f;
            float freq = 1f;
            for (int o = 0; o < 3; o++)
            {
                sum += ValueNoise2D(x * freq, y * freq, seed + o * 19.3f) * amp;
                freq *= 2.05f;
                amp *= 0.48f;
            }
            return sum;
        }

        private static Sprite BuildCorruptedDecalSprite(int size, float seed)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    // Organic irregular multi-octave noise blotch perimeter (zero pinwheel/shuriken symmetry)
                    float nShape = Fbm2D((dx + 2.1f) * 2.6f, (dy + 2.1f) * 2.6f, seed);
                    float nDetail = Fbm2D((dx + 4.3f) * 6.2f, (dy + 4.3f) * 6.2f, seed + 5.7f);
                    float rimRadius = 0.58f + nShape * 0.36f + (nDetail - 0.5f) * 0.14f;
                    Color c = Color.clear;

                    if (d <= rimRadius)
                    {
                        float norm = d / Mathf.Max(0.05f, rimRadius);
                        // Soft scorched dark-obsidian blight interior with organic mottled density
                        float bodyAlpha = Mathf.Clamp01((1f - norm * norm) * (0.64f + nDetail * 0.34f));
                        c = new Color(0.11f, 0.05f, 0.18f, bodyAlpha);

                        // Subtle dusty-violet rim glow along irregular outer edge
                        if (norm > 0.72f)
                        {
                            float rimT = 1f - Mathf.Abs((norm - 0.84f) / 0.16f);
                            if (rimT > 0f)
                            {
                                c = Color.Lerp(c, new Color(0.56f, 0.22f, 0.74f, 0.52f * rimT), 0.65f);
                            }
                        }

                        // Organic irregular branching fissures from noise ridge lines (zero polar pinwheels)
                        float ridgeA = Mathf.Abs(Fbm2D((dx + 1.4f) * 5.2f, (dy - 0.8f) * 5.2f, seed + 23.1f) - 0.50f);
                        float ridgeB = Mathf.Abs(Fbm2D((dx - 2.3f) * 8.4f, (dy + 1.9f) * 8.4f, seed + 41.7f) - 0.50f);
                        if ((ridgeA < 0.030f || (ridgeB < 0.022f && norm < 0.68f)) && norm < 0.84f)
                        {
                            float glow = Mathf.Clamp01((1f - norm) * 1.15f);
                            c = Color.Lerp(new Color(0.68f, 0.16f, 0.48f, 0.86f), new Color(0.98f, 0.46f, 0.70f, 0.94f), glow);
                        }
                    }

                    cols[y * size + x] = c;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildLightPillarSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float cx = (w - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                // Keep beam full strength past viewport top (top fade only in extreme top 10%)
                float topFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - ny) / 0.10f));
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs(x - cx) / cx;
                    Color c = Color.clear;
                    if (nx < 0.92f)
                    {
                        // Smooth rounded parabolic ground fade — zero blunt square bottom cutoff
                        float botStart = nx * nx * 0.036f;
                        float baseCurve = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((ny - botStart) / 0.048f));
                        float vFade = baseCurve * topFade;

                        // Fully symmetric feathered bell-curve reaching exact 0 before texture edge (zero left-edge step or boxy Bloom clip!)
                        float edgeMask = Mathf.Pow(Mathf.Clamp01(1f - nx / 0.92f), 2.8f);
                        float outerHalo = Mathf.Exp(-nx * nx * 5.8f) * edgeMask;
                        float innerCore = Mathf.Exp(-nx * nx * 36.0f) * edgeMask;
                        float symShimmer = (0.5f + 0.5f * Mathf.Cos(nx * Mathf.PI * 10.0f)) * 0.08f * Mathf.Exp(-nx * nx * 12.0f) * edgeMask;
                        float a = Mathf.Clamp01((outerHalo * 0.72f + innerCore * 0.52f + symShimmer) * vFade);
                        if (a > 0.006f)
                        {
                            float whiteMix = Mathf.Clamp01(innerCore * 0.85f);
                            // Keep wide-layer base RGB gently below HDR Bloom threshold (0.96)
                            c = new Color(
                                Mathf.Lerp(0.84f, 0.94f, whiteMix),
                                Mathf.Lerp(0.46f, 0.86f, whiteMix),
                                Mathf.Lerp(0.80f, 0.92f, whiteMix),
                                a);
                        }
                    }
                    cols[y * w + x] = c;
                }
            }
            tex.SetPixels(cols);
            // PPU = w so native width = 1.0u, native height = h / w (~2.667u), smooth Bilinear filtering
            return MakeSprite(tex, new Vector2(0.5f, 0.02f), w, FilterMode.Bilinear);
        }

        private static Sprite BuildSoftAuraSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d2 = dx * dx + dy * dy;
                    if (d2 >= 1f) { cols[y * size + x] = Color.clear; continue; }
                    float edge = 1f - d2;
                    // Smooth 256x256 Bilinear radial glow burst + gentle feathered center core (zero blocky squares or "+" cross!)
                    float outer = Mathf.Exp(-d2 * 3.4f) * edge * edge;
                    float core = Mathf.Exp(-d2 * 14.0f) * 0.55f * edge;
                    float a = Mathf.Clamp01(outer + core);
                    cols[y * size + x] = a > 0.004f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size, FilterMode.Bilinear);
        }

        private static Sprite BuildVoidSpearSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs(y - cy);
                for (int x = 0; x < w; x++)
                {
                    Color c = Color.clear;
                    // Spearhead on right side (x >= w - 22)
                    if (x >= w - 22)
                    {
                        float tipFrac = (w - 1 - x) / 21f;
                        float halfW = tipFrac * 7.5f;
                        if (dy <= halfW)
                        {
                            c = dy <= halfW * 0.40f
                                ? new Color(1f, 0.94f, 0.98f, 1f)
                                : new Color(0.96f, 0.24f, 0.56f, 1f);
                        }
                    }
                    // Shaft & glowing void tail
                    else if (x >= 4)
                    {
                        float tailFrac = (x - 4) / (float)(w - 26);
                        if (dy <= 2.1f)
                            c = dy <= 0.9f
                                ? new Color(1f, 0.86f, 0.95f, Mathf.Lerp(0.35f, 1f, tailFrac))
                                : new Color(0.70f, 0.16f, 0.62f, Mathf.Lerp(0.25f, 0.96f, tailFrac));
                    }
                    cols[y * w + x] = c;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.62f, 0.5f), 42f);
        }

        private static Sprite BuildShieldShardSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    bool inside = Mathf.Abs(dx) * 1.15f + Mathf.Abs(dy) * 0.85f <= 0.92f;
                    bool rim = inside && (Mathf.Abs(dx) * 1.15f + Mathf.Abs(dy) * 0.85f >= 0.68f);
                    cols[y * size + x] = !inside
                        ? Color.clear
                        : (rim ? new Color(1f, 0.90f, 0.72f, 1f) : new Color(0.45f, 0.42f, 0.58f, 1f));
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 48f);
        }

        private static Sprite BuildCurvedFanSectorSprite(int size, float arcDegrees)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float rMax = half - 2.0f;
            float rInnerMin = rMax * 0.16f;
            float halfConeRad = Mathf.Clamp(arcDegrees * 0.5f, 20f, 115f) * Mathf.Deg2Rad;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Abs(Mathf.Atan2(dy, dx));
                    Color c = Color.clear;

                    if (d <= rMax && d >= rInnerMin && ang <= halfConeRad)
                    {
                        float normD = (d - rInnerMin) / Mathf.Max(1f, rMax - rInnerMin);
                        float edgeDistAng = halfConeRad - ang;
                        bool outerRim = d >= rMax - 2.6f;
                        bool midArc = Mathf.Abs(normD - 0.66f) < 0.025f && ((Mathf.FloorToInt(ang * 22f) % 2) == 0);
                        bool innerArc = Mathf.Abs(normD - 0.34f) < 0.020f;
                        bool sideEdge = edgeDistAng <= 0.042f && normD > 0.08f;

                        if (outerRim)
                            c = new Color(1f, 0.94f, 0.97f, 0.95f);
                        else if (sideEdge)
                            c = new Color(1f, 0.78f, 0.88f, Mathf.Lerp(0.35f, 0.88f, normD));
                        else if (midArc || innerArc)
                            c = new Color(1f, 0.68f, 0.84f, midArc ? 0.62f : 0.36f);
                        else
                        {
                            float edgeSoft = Mathf.Clamp01(edgeDistAng / 0.14f);
                            float radialGrad = Mathf.Lerp(0.08f, 0.34f, normD * normD);
                            c = new Color(0.66f, 0.20f, 0.36f, radialGrad * edgeSoft);
                        }
                    }
                    cols[y * size + x] = c;
                }
            }
            tex.SetPixels(cols);
            // PPU = rMax so uniform scale (range, range, 1) matches exact circular hitbox radius!
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), rMax);
        }

        private static Sprite BuildShockwaveDoubleSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r >= 0.99f) { cols[y * size + x] = Color.clear; continue; }

                    float outerCore = Mathf.Exp(-Mathf.Pow((r - 0.90f) / 0.022f, 2f));
                    float outerGlow = Mathf.Exp(-Mathf.Pow((r - 0.89f) / 0.068f, 2f)) * 0.50f;
                    float innerRing = Mathf.Exp(-Mathf.Pow((r - 0.72f) / 0.020f, 2f)) * 0.45f;
                    float edgeClip = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.985f - r) / 0.045f));
                    float a = Mathf.Clamp01((outerCore * 0.94f + outerGlow + innerRing) * edgeClip);
                    float w = 0.86f + 0.14f * Mathf.Clamp01(outerCore);
                    cols[y * size + x] = a > 0.005f ? new Color(w, w, w, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size, FilterMode.Bilinear);
        }

        private static Sprite BuildSoftDustPuffSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float d2 = nx * nx + ny * ny;
                    if (d2 >= 1f) { cols[y * size + x] = Color.clear; continue; }
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.95f - Mathf.Sqrt(d2)) / 0.35f));
                    float a = Mathf.Exp(-d2 * 2.4f) * edge * 0.82f;
                    cols[y * size + x] = new Color(0.92f, 0.92f, 0.94f, a);
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size, FilterMode.Bilinear);
        }

        private static Sprite BuildSoftGroundShadowSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - cx) / (cx - 2f);
                    float ny = (y - cy) / (cy - 2f);
                    float d2 = nx * nx + ny * ny;
                    if (d2 >= 1f) { cols[y * w + x] = Color.clear; continue; }
                    float a = Mathf.Pow(1f - d2, 1.65f) * 0.62f;
                    cols[y * w + x] = new Color(0.05f, 0.03f, 0.09f, a);
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 64f, FilterMode.Bilinear);
        }

        private static Sprite BuildSparkPixelSprite(int size)
        {
            // Smooth 32x32 Bilinear glowing ember orb (replaces 8x8 Point chunky diamond/"+" sparks!)
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d2 = dx * dx + dy * dy;
                    if (d2 >= 1f) { cols[y * size + x] = Color.clear; continue; }
                    float a = Mathf.Exp(-d2 * 4.5f) * (1f - d2);
                    cols[y * size + x] = a > 0.01f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size * 4.5f, FilterMode.Bilinear);
        }
    }

    // =========================================================================
    // Runtime Telegraph & Attack VFX Runners
    // =========================================================================

    public sealed class BossRuneCircleTelegraph : MonoBehaviour
    {
        private Transform _owner;
        private float _radius;
        private float _duration;
        private float _elapsed;
        private Color _primary;
        private Color _core;
        private SpriteRenderer _outerSr;
        private SpriteRenderer _innerSr;
        private SpriteRenderer _fillSr;
        private bool _cancelled;

        public void Init(Transform owner, float radius, float duration, Color primary, Color core, Sprite ringSp, Sprite fillSp)
        {
            _owner = owner;
            _radius = Mathf.Max(0.8f, radius);
            _duration = Mathf.Max(0.15f, duration);
            _primary = primary;
            _core = core;

            _fillSr = CreateLayer("Fill", fillSp, "GroundDetail", 14);
            _outerSr = CreateLayer("OuterRing", ringSp, "GroundDetail", 15);
            _innerSr = CreateLayer("InnerRing", ringSp, "GroundDetail", 16);

            float d = _radius * 2f;
            _outerSr.transform.localScale = new Vector3(d, d, 1f);
            _innerSr.transform.localScale = new Vector3(d * 0.62f, d * 0.62f, 1f);
            _fillSr.transform.localScale = new Vector3(d * 0.14f, d * 0.14f, 1f);
        }

        public void CancelAndDestroy()
        {
            _cancelled = true;
            Destroy(gameObject);
        }

        private void Update()
        {
            if (_cancelled) return;
            if (_owner != null) transform.position = _owner.position + new Vector3(0f, 0.06f, 0f);

            float dt = Time.deltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _duration);
            float d = _radius * 2f;

            if (_outerSr != null)
            {
                _outerSr.transform.Rotate(0f, 0f, Mathf.Lerp(55f, 165f, t) * dt);
                float flash = t > 0.78f ? (0.85f + 0.15f * Mathf.Sin(_elapsed * 42f)) : 1f;
                _outerSr.color = new Color(_primary.r, _primary.g, _primary.b, Mathf.Lerp(0.45f, 0.96f, t) * flash);
            }
            if (_innerSr != null)
            {
                _innerSr.transform.Rotate(0f, 0f, -Mathf.Lerp(75f, 210f, t) * dt);
                _innerSr.color = new Color(_core.r, _core.g, _core.b, Mathf.Lerp(0.35f, 0.92f, t));
            }
            if (_fillSr != null)
            {
                float fillD = Mathf.Lerp(d * 0.16f, d * 0.98f, t);
                _fillSr.transform.localScale = new Vector3(fillD, fillD, 1f);
                _fillSr.color = new Color(_primary.r, _primary.g, _primary.b, Mathf.Lerp(0.20f, 0.54f, t));
            }

            if (_elapsed >= _duration) Destroy(gameObject);
        }

        private SpriteRenderer CreateLayer(string n, Sprite sp, string layer, int order)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingLayerName = layer;
            sr.sortingOrder = order;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            return sr;
        }
    }

    public sealed class BossLaserArrowTelegraph : MonoBehaviour
    {
        private Transform _owner;
        private Vector2 _dir;
        private float _length;
        private float _width;
        private float _duration;
        private float _elapsed;
        private Color _beamColor;
        private SpriteRenderer _lineSr;
        private SpriteRenderer _tipSr;
        private bool _usingCustomSingleSprite;

        public void Init(Transform owner, Vector2 dir, float length, float width, float duration, Color beamColor, Sprite bodySp, Sprite tipSp)
        {
            _owner = owner;
            _dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
            _length = Mathf.Max(1.5f, length);
            _width = Mathf.Max(0.32f, width);
            _duration = Mathf.Max(0.15f, duration);
            _beamColor = beamColor;
            _usingCustomSingleSprite = (tipSp == null);

            // Child beam shaft (scales X cleanly to length without stretching arrowhead!)
            GameObject lineGo = new GameObject("LaserLine");
            lineGo.transform.SetParent(transform, false);
            _lineSr = lineGo.AddComponent<SpriteRenderer>();
            _lineSr.sprite = bodySp;
            _lineSr.sortingLayerName = "GroundDetail";
            _lineSr.sortingOrder = 16;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _lineSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

            // Child uniform-scale sharp arrowhead tip (never squashed/ovalized at any length!)
            if (!_usingCustomSingleSprite)
            {
                GameObject tipGo = new GameObject("LaserTip");
                tipGo.transform.SetParent(transform, false);
                _tipSr = tipGo.AddComponent<SpriteRenderer>();
                _tipSr.sprite = tipSp;
                _tipSr.sortingLayerName = "GroundDetail";
                _tipSr.sortingOrder = 17;
                if (EnemyVfxFactory.UnlitSpriteMaterial != null) _tipSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            }

            ApplyFrame(0f);
        }

        public void UpdateAim(Vector2 newDir)
        {
            if (newDir.sqrMagnitude > 0.001f) _dir = newDir.normalized;
        }

        public void CancelAndDestroy() => Destroy(gameObject);

        private void Update()
        {
            _elapsed += Mathf.Min(Time.deltaTime, 0.05f);
            float t = Mathf.Clamp01(_elapsed / _duration);
            if (_owner != null) transform.position = _owner.position + new Vector3(0f, 0.14f, 0f);
            ApplyFrame(t);

            if (_elapsed >= _duration) Destroy(gameObject);
        }

        private void ApplyFrame(float t)
        {
            float angle = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            transform.localScale = Vector3.one;

            // Smooth opening fade-in (zero frame-0 solid flash) + subtle lock-on warning pulse
            float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_elapsed / 0.08f));
            bool warningBlink = t > 0.72f;
            float pulse = warningBlink ? (0.82f + 0.18f * Mathf.Sin(_elapsed * 44f)) : 1f;
            // Clamp RGB below HDR Bloom threshold so the straight beam never blooms into a thick oval blob
            Color c = Color.Lerp(_beamColor, new Color(0.92f, 0.74f, 0.84f, 1f), t * 0.28f);
            c.r = Mathf.Min(c.r, 0.90f);
            c.g = Mathf.Min(c.g, 0.78f);
            c.b = Mathf.Min(c.b, 0.86f);
            c.a = Mathf.Lerp(0.54f, 0.88f, t) * fadeIn * pulse;

            if (_usingCustomSingleSprite)
            {
                if (_lineSr != null && _lineSr.sprite != null)
                {
                    float targetW = Mathf.Clamp(_width, 0.34f, 0.64f) * Mathf.Lerp(1.02f, 0.78f, t);
                    float nativeH = Mathf.Max(0.01f, _lineSr.sprite.bounds.size.y);
                    float nativeW = Mathf.Max(0.01f, _lineSr.sprite.bounds.size.x);

                    // Use 9-slice drawMode with uniform scale when right arrowhead border is configured
                    // so the arrowhead never stretches or squashes between 5.2u and 7.8u beams!
                    if (_lineSr.sprite.border.z > 0.5f)
                    {
                        float uniformScale = targetW / nativeH;
                        if (_lineSr.drawMode != SpriteDrawMode.Sliced)
                        {
                            _lineSr.drawMode = SpriteDrawMode.Sliced;
                        }
                        _lineSr.size = new Vector2(_length / Mathf.Max(0.01f, uniformScale), nativeH);
                        _lineSr.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
                    }
                    else
                    {
                        if (_lineSr.drawMode != SpriteDrawMode.Simple)
                        {
                            _lineSr.drawMode = SpriteDrawMode.Simple;
                        }
                        _lineSr.transform.localScale = new Vector3(_length / nativeW, targetW / nativeH, 1f);
                    }
                    _lineSr.color = c;
                }
                return;
            }

            float tipWorldLen = 0.78f;
            float shaftLen = Mathf.Max(0.8f, _length - tipWorldLen);
            float beamWorldWidth = Mathf.Clamp(_width, 0.34f, 0.58f) * Mathf.Lerp(1.04f, 0.76f, t);

            if (_lineSr != null)
            {
                float scaleY = beamWorldWidth / 0.5f; // BuildLaserBeamBodySprite native height = 32/64 = 0.5u
                _lineSr.transform.localPosition = Vector3.zero;
                _lineSr.transform.localScale = new Vector3(shaftLen, scaleY, 1f);
                _lineSr.color = c;
            }
            if (_tipSr != null)
            {
                float tipScale = Mathf.Clamp(beamWorldWidth * 1.18f, 0.42f, 0.68f);
                _tipSr.transform.localPosition = new Vector3(shaftLen - 0.04f, 0f, 0f);
                _tipSr.transform.localScale = new Vector3(tipScale, tipScale, 1f);
                _tipSr.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(c.a * 1.08f));
            }
        }
    }

    public sealed class BossConeSectorTelegraph : MonoBehaviour
    {
        private Transform _owner;
        private Vector2 _dir;
        private float _range;
        private float _duration;
        private float _elapsed;
        private Color _tint;
        private SpriteRenderer _sr;

        public void Init(Transform owner, Vector2 dir, float range, float arcDeg, float duration, Color tint, Sprite sp)
        {
            _owner = owner;
            _dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
            _range = Mathf.Max(1.2f, range);
            _duration = Mathf.Max(0.15f, duration);
            _tint = tint;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sp;
            _sr.sortingLayerName = "GroundDetail";
            _sr.sortingOrder = 15;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            UpdateVisual(0f);
        }

        public void CancelAndDestroy() => Destroy(gameObject);

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            if (_owner != null) transform.position = _owner.position + new Vector3(0f, 0.08f, 0f);
            UpdateVisual(t);
            if (_elapsed >= _duration) Destroy(gameObject);
        }

        private void UpdateVisual(float t)
        {
            float angle = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            // Uniform circular scale matching exact hitbox radius (zero Tan distortion!)
            float s = _range * Mathf.Lerp(0.84f, 1.00f, t);
            transform.localScale = new Vector3(s, s, 1f);

            if (_sr != null)
            {
                float pulse = t > 0.75f ? (0.82f + 0.18f * Mathf.Sin(_elapsed * 40f)) : 1f;
                _sr.color = new Color(_tint.r, _tint.g, _tint.b, Mathf.Lerp(0.32f, 0.88f, t) * pulse);
            }
        }
    }

    public sealed class BossCrescentArcRunner : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private SpriteRenderer _echoSr;
        private Vector2 _dir;
        private float _baseScale;
        private bool _flipArc;
        private Color _primary;
        private Color _core;
        private float _elapsed;
        private const float Duration = 0.24f;

        public void Init(Vector2 dir, float range, bool flipArc, Color primary, Color core, Sprite arcSp, Sprite sparkSp, bool isPhase2Echo = false)
        {
            _dir = dir;
            _baseScale = Mathf.Clamp(range * (isPhase2Echo ? 0.96f : 0.88f), 1.5f, 4.1f);
            _flipArc = flipArc;
            _primary = primary;
            _core = core;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = arcSp;
            _sr.sortingLayerName = "Props_High";
            _sr.sortingOrder = 11;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

            if (isPhase2Echo)
            {
                // Layered outer magenta echo trail for ferocious Phase 2 scythe presence
                GameObject echoGo = new GameObject("Phase2ArcEcho");
                echoGo.transform.SetParent(transform, false);
                echoGo.transform.localPosition = Vector3.zero;
                echoGo.transform.localRotation = Quaternion.Euler(0f, 0f, flipArc ? 14f : -14f);
                echoGo.transform.localScale = new Vector3(1.16f, 1.16f, 1f);
                _echoSr = echoGo.AddComponent<SpriteRenderer>();
                _echoSr.sprite = arcSp;
                _echoSr.sortingLayerName = "Props_High";
                _echoSr.sortingOrder = 10;
                _echoSr.color = new Color(primary.r, primary.g * 0.72f, primary.b, 0.50f);
                if (EnemyVfxFactory.UnlitSpriteMaterial != null) _echoSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            }

            float baseAngle = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, baseAngle + (_flipArc ? 34f : -34f));
            transform.localScale = new Vector3(_baseScale * 0.88f, _baseScale * (_flipArc ? -0.88f : 0.88f), 1f);
            _sr.color = _core;

            // Emit smooth luminous embers along the curved swing
            GameObject spGo = new GameObject("VFX_CrescentSparks");
            spGo.transform.position = transform.position + (Vector3)(_dir * (_baseScale * 0.45f));
            spGo.AddComponent<BossSparkBurstRunner>().Init(_dir, isPhase2Echo ? 10 : 6, 2.0f, 4.8f, 0.26f, _core, _primary, sparkSp, isPhase2Echo ? 1.05f : 0.85f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / Duration);

            float sweepDelta = (_flipArc ? -74f : 74f) * (dt / Duration);
            transform.Rotate(0f, 0f, sweepDelta);
            transform.position += (Vector3)(_dir * (dt * 1.15f));
            float s = Mathf.Lerp(0.88f, 1.08f, t) * _baseScale;
            transform.localScale = new Vector3(s, s * (_flipArc ? -1.0f : 1.0f), 1f);

            if (_sr != null)
            {
                Color c = Color.Lerp(_core, _primary, t * 0.82f);
                c.a = 1f - t * t;
                _sr.color = c;
            }
            if (_echoSr != null)
            {
                _echoSr.color = new Color(_primary.r, _primary.g * 0.72f, _primary.b, (1f - t) * 0.48f);
            }

            if (t >= 1f) Destroy(gameObject);
        }
    }

    public sealed class BossVoidSpearProjectile : MonoBehaviour
    {
        private Transform _owner;
        private Vector2 _dir;
        private float _speed;
        private float _maxRange;
        private float _traveled;
        private int _damage;
        private SpriteRenderer _sr;
        private Sprite _sparkSprite;
        private float _sparkTimer;
        private bool _hit;

        public void Init(Transform owner, Vector2 dir, float speed, float maxRange, int damage, Color tint, Sprite spearSp, Sprite sparkSp)
        {
            _owner = owner;
            _dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
            _speed = Mathf.Max(2f, speed);
            _maxRange = Mathf.Max(3f, maxRange);
            _damage = Mathf.Max(1, damage);
            _sparkSprite = sparkSp;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = spearSp;
            _sr.sortingLayerName = "Props_High";
            _sr.sortingOrder = 10;
            _sr.color = tint;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

            float angle = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            transform.localScale = new Vector3(1.18f, 1.18f, 1f);
        }

        private void Update()
        {
            if (_hit || EscMenuHud.IsMenuOpen) return;

            float dt = Time.deltaTime;
            float step = _speed * dt;
            Vector2 pos = transform.position;

            // Stop on solid arena boundary walls (ignore triggers, boss, and player handled below)
            RaycastHit2D[] hits = Physics2D.RaycastAll(pos, _dir, step + 0.22f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.isTrigger) continue;
                if (_owner != null && (col.transform == _owner || col.transform.IsChildOf(_owner))) continue;
                if (col.GetComponentInParent<ArenPlayerController>() != null) continue;
                if (col.GetComponentInParent<BossGuardianController>() != null) continue;

                ImpactAndDestroy(hits[i].point);
                return;
            }

            Vector2 nextPos = pos + _dir * step;
            transform.position = new Vector3(nextPos.x, nextPos.y, 0f);
            _traveled += step;

            // Check player hit
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                Vector2 playerCenter = (Vector2)player.transform.position + new Vector2(0f, 0.32f);
                if (Vector2.Distance(nextPos, playerCenter) <= 0.62f)
                {
                    player.TakeDamage(_damage, _dir * 6.4f);
                    ImpactAndDestroy(nextPos);
                    return;
                }
            }

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.06f;
                GameObject sp = new GameObject("VFX_SpearTrail");
                sp.transform.position = transform.position;
                sp.AddComponent<BossSparkBurstRunner>().Init(-_dir, 1, 0.6f, 1.6f, 0.18f,
                    new Color(0.66f, 0.20f, 0.36f, 0.9f), new Color(0.42f, 0.25f, 0.63f, 0.8f), _sparkSprite, 0.65f);
            }

            if (_traveled >= _maxRange) Destroy(gameObject);
        }

        private void ImpactAndDestroy(Vector2 pos)
        {
            _hit = true;
            GameObject sp = new GameObject("VFX_SpearImpact");
            sp.transform.position = pos;
            sp.AddComponent<BossSparkBurstRunner>().Init(-_dir, 8, 2.2f, 5.2f, 0.26f,
                new Color(1f, 0.78f, 0.92f, 1f), new Color(0.95f, 0.20f, 0.54f, 1f), _sparkSprite, 0.95f);
            Destroy(gameObject);
        }
    }

    public sealed class BossTendrilWhipRunner : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _targetLengthScale;
        private float _widthScale;
        private float _delay;
        private float _elapsed;
        private float _baseAngle;
        private float _phaseSeed;
        private const float Duration = 0.50f;

        public void Init(Vector2 dir, float length, float delay, Sprite sp, bool flipX = false)
        {
            float nativeH = (sp != null && sp.bounds.size.y > 0.05f) ? sp.bounds.size.y : 1.0f;
            float nativeW = (sp != null && sp.bounds.size.x > 0.05f) ? sp.bounds.size.x : 0.6f;
            float worldLen = Mathf.Max(1.6f, length);
            _targetLengthScale = worldLen / nativeH;
            float desiredWorldW = Mathf.Clamp(worldLen * 0.28f, 0.56f, 0.92f);
            _widthScale = (desiredWorldW / nativeW) * (flipX ? -1f : 1f);
            _delay = Mathf.Max(0f, delay);
            _baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            _phaseSeed = UnityEngine.Random.Range(0f, 6.28f);

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sp;
            _sr.sortingLayerName = "Props_High";
            _sr.sortingOrder = 7;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

            transform.rotation = Quaternion.Euler(0f, 0f, _baseAngle);
            transform.localScale = new Vector3(_widthScale * 0.55f, 0.08f, 1f);
            _sr.color = new Color(1f, 1f, 1f, 0f);
        }

        private void Update()
        {
            if (_delay > 0f) { _delay -= Time.deltaTime; return; }

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Duration);

            // Fast explosive shoot-out with overshoot (0..0.18), lively writhe (0.18..0.60), clean retract (0.60..1.0)
            float lenFactor;
            if (t < 0.14f) lenFactor = Mathf.Lerp(0.08f, 1.16f, Mathf.SmoothStep(0f, 1f, t / 0.14f));
            else if (t < 0.24f) lenFactor = Mathf.Lerp(1.16f, 1.0f, (t - 0.14f) / 0.10f);
            else if (t < 0.62f) lenFactor = 1.0f;
            else lenFactor = Mathf.Lerp(1.0f, 0.18f, (t - 0.62f) / 0.38f);

            float writhe = Mathf.Sin(_elapsed * 19f + _phaseSeed) * 6.5f;
            float alpha = t < 0.10f ? (t / 0.10f) : (t > 0.64f ? 1f - (t - 0.64f) / 0.36f : 1f);

            transform.rotation = Quaternion.Euler(0f, 0f, _baseAngle + writhe);
            transform.localScale = new Vector3(_widthScale * Mathf.Lerp(0.84f, 1.05f, Mathf.Clamp01(lenFactor)), _targetLengthScale * lenFactor, 1f);
            if (_sr != null) _sr.color = new Color(0.96f, 0.88f, 0.99f, alpha * 0.92f);

            if (t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// 3D-feeling upward void tentacle bursting vertically out of a floor rift (scaleY: 0 -> 1.18 -> 1.0 in 0.12s,
    /// gentle outward tilt & whip sway, lingers ~0.50s, then retracts cleanly back under the floor).
    /// </summary>
    public sealed class BossUpwardTentacleRunner : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _baseAngle;
        private float _targetScaleX;
        private float _targetScaleY;
        private float _delay;
        private float _lingerDuration;
        private float _elapsed;
        private float _phaseSeed;

        private const float RiseDuration = 0.12f;
        private const float SettleDuration = 0.08f;
        private const float RetractDuration = 0.22f;

        public void Init(
            float tiltAngleDeg,
            float targetWorldHeight,
            float delay,
            float lingerDuration,
            Sprite sp,
            bool flipX,
            bool isBackRow)
        {
            float nativeH = (sp != null && sp.bounds.size.y > 0.05f) ? sp.bounds.size.y : 1.0f;
            float nativeW = (sp != null && sp.bounds.size.x > 0.05f) ? sp.bounds.size.x : 0.6f;

            _baseAngle = tiltAngleDeg;
            _targetScaleY = Mathf.Max(1.1f, targetWorldHeight) / nativeH;
            float desiredW = Mathf.Clamp(targetWorldHeight * 0.42f, 0.64f, 1.12f);
            _targetScaleX = (desiredW / nativeW) * (flipX ? -1f : 1f);
            _delay = Mathf.Max(0f, delay);
            _lingerDuration = Mathf.Max(0.30f, lingerDuration);
            _phaseSeed = UnityEngine.Random.Range(0f, 6.28f);

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sp;
            // Back row renders cleanly behind Aren/Boss; front row renders crisply in front with spaced gaps!
            _sr.sortingLayerName = isBackRow ? "GroundDetail" : "Props_High";
            _sr.sortingOrder = isBackRow ? 19 : 6;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

            transform.rotation = Quaternion.Euler(0f, 0f, _baseAngle);
            transform.localScale = new Vector3(_targetScaleX * 0.72f, 0.01f, 1f);
            _sr.color = new Color(1f, 1f, 1f, 0f);
        }

        private void Update()
        {
            if (_delay > 0f) { _delay -= Time.deltaTime; return; }

            _elapsed += Time.deltaTime;
            float total = RiseDuration + SettleDuration + _lingerDuration + RetractDuration;

            float yFactor;
            float alpha = 1f;
            if (_elapsed < RiseDuration)
            {
                float r = Mathf.Clamp01(_elapsed / RiseDuration);
                yFactor = Mathf.Lerp(0.02f, 1.18f, Mathf.SmoothStep(0f, 1f, r));
                alpha = Mathf.Clamp01(r * 2.2f);
            }
            else if (_elapsed < RiseDuration + SettleDuration)
            {
                float s = (_elapsed - RiseDuration) / SettleDuration;
                yFactor = Mathf.Lerp(1.18f, 1.0f, s);
            }
            else if (_elapsed < RiseDuration + SettleDuration + _lingerDuration)
            {
                yFactor = 1.0f + Mathf.Sin(_elapsed * 11f + _phaseSeed) * 0.04f;
            }
            else
            {
                float rt = Mathf.Clamp01((_elapsed - (RiseDuration + SettleDuration + _lingerDuration)) / RetractDuration);
                yFactor = Mathf.Lerp(1.0f, 0.04f, rt * rt);
                alpha = 1f - rt;
            }

            float sway = Mathf.Sin(_elapsed * 12f + _phaseSeed) * 7.5f;
            transform.rotation = Quaternion.Euler(0f, 0f, _baseAngle + sway);
            transform.localScale = new Vector3(_targetScaleX * Mathf.Lerp(0.82f, 1.04f, Mathf.Clamp01(yFactor)), _targetScaleY * yFactor, 1f);
            if (_sr != null) _sr.color = new Color(0.96f, 0.88f, 0.99f, alpha * 0.94f);

            if (_elapsed >= total) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Fair telegraphed satellite void rift (~0.68s violet-magenta crack ring + rubble + rumble)
    /// that erupts into a 2.6-3.0u corrupted fissure with 3-4 upward tentacles & fair circular AoE hit.
    /// </summary>
    public sealed class BossSatelliteRiftRunner : MonoBehaviour
    {
        private Transform _owner;
        private float _radius;
        private float _telegraphDuration;
        private int _damage;
        private float _elapsed;
        private bool _erupted;
        private BossGuardianConfig _config;
        private SpriteRenderer _outerSr;
        private SpriteRenderer _fillSr;
        private Action _onEruptSfx;

        public void Init(
            Transform owner,
            float radius,
            float telegraphDuration,
            int damage,
            Sprite ringSp,
            Sprite fillSp,
            BossGuardianConfig cfg,
            Action onEruptSfx)
        {
            _owner = owner;
            _radius = Mathf.Max(1.0f, radius);
            _telegraphDuration = Mathf.Max(0.45f, telegraphDuration);
            _damage = Mathf.Max(1, damage);
            _config = cfg;
            _onEruptSfx = onEruptSfx;

            _fillSr = CreateLayer("SatFill", fillSp, 14);
            _outerSr = CreateLayer("SatRing", ringSp, 15);
            float d = _radius * 2f;
            _outerSr.transform.localScale = new Vector3(d, d, 1f);
            _fillSr.transform.localScale = new Vector3(d * 0.25f, d * 0.25f, 1f);

            // Subtle pre-eruption ground rubble puff
            BossTelegraphVfx.SpawnFootstepDustPuff(transform.position, _config);
        }

        private void Update()
        {
            if (_erupted || EscMenuHud.IsMenuOpen) return;

            if (_owner != null)
            {
                BossGuardianController boss = _owner.GetComponent<BossGuardianController>();
                if (boss != null && (boss.IsDead || boss.CurrentState == BossGuardianController.BossState.DeathSequence))
                {
                    Destroy(gameObject);
                    return;
                }
            }

            float dt = Time.deltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _telegraphDuration);
            float d = _radius * 2f;

            if (_outerSr != null)
            {
                _outerSr.transform.Rotate(0f, 0f, Mathf.Lerp(70f, 180f, t) * dt);
                float flash = t > 0.72f ? (0.85f + 0.15f * Mathf.Sin(_elapsed * 44f)) : 1f;
                _outerSr.color = new Color(0.92f, 0.24f, 0.78f, Mathf.Lerp(0.42f, 0.94f, t) * flash);
            }
            if (_fillSr != null)
            {
                float fd = Mathf.Lerp(d * 0.25f, d * 0.98f, t);
                _fillSr.transform.localScale = new Vector3(fd, fd, 1f);
                _fillSr.color = new Color(0.84f, 0.22f, 0.68f, Mathf.Lerp(0.18f, 0.46f, t));
            }

            if (_elapsed >= _telegraphDuration)
            {
                Erupt();
            }
        }

        private void Erupt()
        {
            _erupted = true;
            _onEruptSfx?.Invoke();

            float decalW = Mathf.Clamp(_radius * 1.95f, 2.4f, 3.0f);
            BossTelegraphVfx.SpawnFloorVoidTendrilEruption(
                transform.position,
                decalDiameter: decalW,
                decalDuration: 2.2f,
                upwardTendrilCount: UnityEngine.Random.Range(3, 5),
                tickDamage: _config != null ? _config.corruptedDecalTickDamage : 6,
                cfg: _config);

            BossTelegraphVfx.SpawnBossShockwaveVfx(
                transform.position,
                radius: _radius * 1.10f,
                primaryColor: new Color(0.90f, 0.30f, 0.72f, 0.80f),
                accentColor: new Color(0.76f, 0.48f, 0.96f, 0.74f),
                shakeIntensity: 0.09f,
                cfg: _config);

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                float dist = Vector2.Distance(player.transform.position, transform.position);
                if (dist <= _radius)
                {
                    Vector2 push = (Vector2)player.transform.position - (Vector2)transform.position;
                    push = push.sqrMagnitude > 0.001f ? push.normalized : Vector2.down;
                    player.TakeDamage(_damage, push * 6.8f);
                }
            }

            Destroy(gameObject);
        }

        private SpriteRenderer CreateLayer(string n, Sprite sp, int order)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingLayerName = "GroundDetail";
            sr.sortingOrder = order;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            return sr;
        }
    }

    public sealed class BossQuickAuraFlashRunner : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _startScale;
        private float _endScale;
        private float _duration;
        private float _elapsed;
        private Color _tint;

        public void Init(Sprite sp, float startScale, float endScale, float duration, Color tint)
        {
            _startScale = startScale;
            _endScale = endScale;
            _duration = Mathf.Max(0.10f, duration);
            _tint = tint;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sp;
            _sr.sortingLayerName = "Props_High";
            _sr.sortingOrder = 8;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            transform.localScale = new Vector3(_startScale, _startScale, 1f);
            _sr.color = new Color(_tint.r, _tint.g, _tint.b, 0f);
        }

        private void Update()
        {
            _elapsed += Mathf.Min(Time.deltaTime, 0.033f);
            float t = Mathf.Clamp01(_elapsed / _duration);
            float ease = 1f - (1f - t) * (1f - t);
            float s = Mathf.Lerp(_startScale, _endScale, ease);
            float a = t < 0.25f ? (t / 0.25f) : (1f - (t - 0.25f) / 0.75f);
            transform.localScale = new Vector3(s, s, 1f);
            if (_sr != null) _sr.color = new Color(_tint.r, _tint.g, _tint.b, _tint.a * Mathf.Clamp01(a));
            if (t >= 1f) Destroy(gameObject);
        }
    }

    public sealed class BossCorruptedDecalRunner : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _radius;
        private float _duration;
        private float _elapsed;
        private int _tickDamage;
        private float _tickTimer;
        private float _maxAlpha = 0.78f;
        private Color _baseTint = Color.white;

        public void Init(float visualDiameter, float duration, int tickDamage, Sprite sp, float maxAlpha = 0.78f, Color? tint = null)
        {
            float diam = Mathf.Max(1.2f, visualDiameter);
            _radius = diam * 0.5f;
            _duration = Mathf.Max(1.0f, duration);
            _tickDamage = Mathf.Max(0, tickDamage);
            _tickTimer = 0.55f;
            _maxAlpha = Mathf.Clamp(maxAlpha, 0.25f, 0.88f);
            _baseTint = tint.HasValue ? tint.Value : Color.white;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sp;
            _sr.sortingLayerName = "GroundDetail";
            _sr.sortingOrder = 10;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

            transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            float nativeW = (sp != null && sp.bounds.size.x > 0.05f) ? sp.bounds.size.x : 1.0f;
            float scaledDiam = diam / nativeW;
            float sx = scaledDiam * UnityEngine.Random.Range(0.94f, 1.06f);
            float sy = scaledDiam * UnityEngine.Random.Range(0.92f, 1.04f);
            transform.localScale = new Vector3(sx, sy, 1f);
            _sr.color = new Color(_baseTint.r, _baseTint.g, _baseTint.b, 0f);
        }

        private void Update()
        {
            if (EscMenuHud.IsMenuOpen) return;

            float dt = Time.deltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _duration);

            float alpha = t < 0.08f
                ? Mathf.Lerp(0f, _maxAlpha, t / 0.08f)
                : (t > 0.68f ? Mathf.Lerp(_maxAlpha, 0f, (t - 0.68f) / 0.32f) : (_maxAlpha * 0.90f + _maxAlpha * 0.10f * Mathf.Sin(_elapsed * 5.0f)));

            if (_sr != null) _sr.color = new Color(_baseTint.r, _baseTint.g, _baseTint.b, alpha);

            // Light hazard tick while decal is strongly active (first 72% of duration)
            if (_tickDamage > 0 && t < 0.72f)
            {
                _tickTimer -= dt;
                if (_tickTimer <= 0f)
                {
                    ArenPlayerController player = ArenPlayerController.Instance;
                    if (player != null && !player.IsDead)
                    {
                        float dist = Vector2.Distance(player.transform.position, transform.position);
                        if (dist <= _radius * 0.72f)
                        {
                            Vector2 push = ((Vector2)player.transform.position - (Vector2)transform.position).normalized;
                            player.TakeDamage(_tickDamage, push * 2.2f);
                            _tickTimer = 0.85f;
                        }
                    }
                }
            }

            if (t >= 1f) Destroy(gameObject);
        }
    }

    public sealed class BossTargetRuneBurstRunner : MonoBehaviour
    {
        private Transform _owner;
        private Transform _target;
        private float _trackDuration;
        private float _lockDuration;
        private float _radius;
        private int _damage;
        private float _elapsed;
        private bool _detonated;
        private BossGuardianConfig _config;
        private SpriteRenderer _outerSr;
        private SpriteRenderer _shrinkRingSr;
        private SpriteRenderer _fillSr;
        private Action _onDetonateSfx;

        public void Init(
            Transform owner,
            Transform target,
            float trackDuration,
            float lockDuration,
            float radius,
            int damage,
            Sprite ringSp,
            Sprite fillSp,
            Sprite pillarSp,
            BossGuardianConfig cfg,
            Action onDetonateSfx)
        {
            _owner = owner;
            _target = target;
            _trackDuration = Mathf.Max(0.25f, trackDuration);
            _lockDuration = Mathf.Max(0.15f, lockDuration);
            _radius = Mathf.Max(1.0f, radius);
            _damage = Mathf.Max(1, damage);
            _config = cfg;
            _onDetonateSfx = onDetonateSfx;

            _fillSr = CreateLayer("TrackFill", fillSp, 15);
            _outerSr = CreateLayer("TrackRing", ringSp, 16);
            _shrinkRingSr = CreateLayer("TrackShrinkRing", ringSp, 17);

            float d = _radius * 2f;
            _outerSr.transform.localScale = new Vector3(d, d, 1f);
            _shrinkRingSr.transform.localScale = new Vector3(d, d, 1f);
            _fillSr.transform.localScale = new Vector3(d * 0.30f, d * 0.30f, 1f);
        }

        private void Update()
        {
            if (_detonated || EscMenuHud.IsMenuOpen) return;

            // Cancel cleanly if boss died mid-track
            if (_owner != null)
            {
                BossGuardianController boss = _owner.GetComponent<BossGuardianController>();
                if (boss != null && (boss.IsDead || boss.CurrentState == BossGuardianController.BossState.DeathSequence))
                {
                    Destroy(gameObject);
                    return;
                }
            }

            float dt = Time.deltaTime;
            _elapsed += dt;

            float total = _trackDuration + _lockDuration;
            bool isTracking = _elapsed < _trackDuration;

            if (isTracking && _target != null)
            {
                // Smoothly follows Aren during tracking window
                Vector3 desired = _target.position + new Vector3(0f, 0.06f, 0f);
                transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(dt * 11.5f));
            }

            float t = Mathf.Clamp01(_elapsed / total);
            float d = _radius * 2f;
            if (_outerSr != null)
            {
                _outerSr.transform.Rotate(0f, 0f, (isTracking ? 78f : 195f) * dt);
                float pulseScale = isTracking ? (0.98f + 0.03f * Mathf.Sin(_elapsed * 10f)) : 1.0f;
                _outerSr.transform.localScale = new Vector3(d * pulseScale, d * pulseScale, 1f);
                _outerSr.color = isTracking
                    ? new Color(0.92f, 0.28f, 0.88f, 0.88f)
                    : new Color(1.0f, 0.22f, 0.44f, 0.86f + 0.14f * Mathf.Sin(_elapsed * 48f));
            }
            if (_shrinkRingSr != null)
            {
                // Crisp shrinking circular reticle converging toward center before detonation
                float shrinkD = Mathf.Lerp(d * 0.98f, d * 0.22f, t);
                _shrinkRingSr.transform.localScale = new Vector3(shrinkD, shrinkD, 1f);
                _shrinkRingSr.transform.Rotate(0f, 0f, -135f * dt);
                _shrinkRingSr.color = isTracking
                    ? new Color(1.0f, 0.68f, 0.96f, 0.78f)
                    : new Color(1.0f, 0.90f, 0.96f, 0.96f);
            }
            if (_fillSr != null)
            {
                float fillD = Mathf.Lerp(d * 0.30f, d * 0.98f, t);
                _fillSr.transform.localScale = new Vector3(fillD, fillD, 1f);
                _fillSr.color = isTracking
                    ? new Color(0.75f, 0.22f, 0.88f, 0.26f)
                    : new Color(1.0f, 0.20f, 0.42f, 0.50f);
            }

            if (_elapsed >= total)
            {
                Detonate();
            }
        }

        private void Detonate()
        {
            _detonated = true;
            _onDetonateSfx?.Invoke();

            // Wide silky Gaussian strike pillar (matches soft Death pillar look, RGB < 0.96, zero flat magenta edges!)
            BossTelegraphVfx.SpawnLightPillarVfx(
                transform.position,
                width: _radius * 1.48f,
                height: 28.0f,
                duration: 0.90f,
                primaryColor: new Color(0.78f, 0.44f, 0.84f, 0.62f),
                coreColor: new Color(0.90f, 0.80f, 0.94f, 0.68f),
                cfg: _config);

            // MASSIVE primary floor void-tendril eruption (4.2u fissure rift + 5 staggered upward tentacles!)
            BossTelegraphVfx.SpawnFloorVoidTendrilEruption(
                transform.position,
                decalDiameter: 4.2f,
                decalDuration: 2.4f,
                upwardTendrilCount: 5,
                tickDamage: _config != null ? _config.corruptedDecalTickDamage : 8,
                cfg: _config);

            BossTelegraphVfx.SpawnBossShockwaveVfx(
                transform.position,
                radius: _radius * 1.25f,
                primaryColor: new Color(0.90f, 0.34f, 0.74f, 0.84f),
                accentColor: new Color(0.82f, 0.54f, 0.96f, 0.76f),
                shakeIntensity: 0.22f,
                cfg: _config);

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                float dist = Vector2.Distance(player.transform.position, transform.position);
                if (dist <= _radius)
                {
                    Vector2 push = ((Vector2)player.transform.position - (Vector2)transform.position);
                    push = push.sqrMagnitude > 0.001f ? push.normalized : Vector2.down;
                    player.TakeDamage(_damage, push * 8.2f);
                }
            }

            Destroy(gameObject);
        }

        private SpriteRenderer CreateLayer(string n, Sprite sp, int order)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingLayerName = "GroundDetail";
            sr.sortingOrder = order;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            return sr;
        }
    }

    public sealed class BossLightPillarRunner : MonoBehaviour
    {
        private SpriteRenderer _beamSr;
        private SpriteRenderer _coreSr;
        private SpriteRenderer _baseGlowSr;
        private SpriteRenderer _baseRingSr;
        private float _width;
        private float _height;
        private float _duration;
        private float _elapsed;
        private Color _primary;
        private Color _core;
        private float _nativeSpriteWidth = 1.0f;
        private float _nativeSpriteHeight = 3.0f;
        private float _bottomPivotOffsetY;

        public void Init(float width, float height, float duration, Color primary, Color core, Sprite pillarSp, Sprite ringSp, Sprite glowSp)
        {
            _width = Mathf.Max(0.8f, width);
            _height = Mathf.Max(8f, height);
            _duration = Mathf.Max(0.25f, duration);
            // Clamp RGB strictly below HDR Bloom blowout threshold (0.96) so the beam never clips into a flat boxy rectangle
            _primary = new Color(Mathf.Min(primary.r, 0.84f), Mathf.Min(primary.g, 0.74f), Mathf.Min(primary.b, 0.86f), Mathf.Min(primary.a, 0.74f));
            _core = new Color(Mathf.Min(core.r, 0.90f), Mathf.Min(core.g, 0.84f), Mathf.Min(core.b, 0.92f), Mathf.Min(core.a, 0.70f));

            if (pillarSp != null && pillarSp.bounds.size.y > 0.01f)
            {
                _nativeSpriteWidth = Mathf.Max(0.1f, pillarSp.bounds.size.x);
                _nativeSpriteHeight = pillarSp.bounds.size.y;
                // Auto-compensate if sprite pivot is higher than bottom (e.g., center-pivoted import) so beam ALWAYS starts flush at y = 0!
                float pivotFracY = pillarSp.rect.height > 1f ? (pillarSp.pivot.y / pillarSp.rect.height) : 0.02f;
                _bottomPivotOffsetY = Mathf.Max(0f, (pivotFracY - 0.02f) * _height);
            }

            // Wide feathered outer beam
            GameObject beamGo = new GameObject("PillarBeam");
            beamGo.transform.SetParent(transform, false);
            beamGo.transform.localPosition = new Vector3(0f, _bottomPivotOffsetY, 0f);
            _beamSr = beamGo.AddComponent<SpriteRenderer>();
            _beamSr.sprite = pillarSp;
            _beamSr.sortingLayerName = "Props_High";
            _beamSr.sortingOrder = 14;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _beamSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

            // Slender luminous inner core
            GameObject coreGo = new GameObject("PillarCore");
            coreGo.transform.SetParent(transform, false);
            coreGo.transform.localPosition = new Vector3(0f, _bottomPivotOffsetY, 0f);
            _coreSr = coreGo.AddComponent<SpriteRenderer>();
            _coreSr.sprite = pillarSp;
            _coreSr.sortingLayerName = "Props_High";
            _coreSr.sortingOrder = 15;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _coreSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

            // Soft circular ground glow cap seated directly on the ground ring center so bottom edge never looks abruptly cut flat
            GameObject glowGo = new GameObject("PillarBaseGlow");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = Vector3.zero;
            _baseGlowSr = glowGo.AddComponent<SpriteRenderer>();
            _baseGlowSr.sprite = glowSp;
            _baseGlowSr.sortingLayerName = "Props_High";
            _baseGlowSr.sortingOrder = 16;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _baseGlowSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

            GameObject ringGo = new GameObject("PillarBaseRing");
            ringGo.transform.SetParent(transform, false);
            _baseRingSr = ringGo.AddComponent<SpriteRenderer>();
            _baseRingSr.sprite = ringSp;
            _baseRingSr.sortingLayerName = "GroundDetail";
            _baseRingSr.sortingOrder = 17;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _baseRingSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

            // Initialize frame 0 immediately at alpha = 0
            ApplyPillarFrame(0f, 0f);
        }

        private void Update()
        {
            // Clamp unscaledDeltaTime so a GC/shader hitch on spawn never skips the 0 -> 1 opening fade-in!
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _duration);
            ApplyPillarFrame(t, dt);

            if (t >= 1f) Destroy(gameObject);
        }

        private void ApplyPillarFrame(float t, float dt)
        {
            // Smooth X-scale pop-in (0..0.16), gentle hold (0.16..0.52), clean tapered dissolve (0.52..1.0)
            float widthFactor = t < 0.16f
                ? Mathf.Lerp(0.18f, 1.05f, Mathf.SmoothStep(0f, 1f, t / 0.16f))
                : (t < 0.52f ? Mathf.Lerp(1.05f, 0.90f, (t - 0.16f) / 0.36f) : Mathf.Lerp(0.90f, 0.08f, (t - 0.52f) / 0.48f));
            // Smooth alpha fade-in over first ~0.12s (never snaps to full opacity on frame 0!)
            float fadeInT = Mathf.Clamp01(_elapsed / 0.12f);
            float fadeIn = Mathf.SmoothStep(0f, 1f, fadeInT);
            float fadeOut = t > 0.46f ? Mathf.Clamp01(1f - (t - 0.46f) / 0.54f) : 1f;
            float alpha = fadeIn * fadeOut;

            float scaleX = (_width * widthFactor) / Mathf.Max(0.1f, _nativeSpriteWidth);
            float scaleY = _height / Mathf.Max(0.5f, _nativeSpriteHeight);
            if (_beamSr != null)
            {
                _beamSr.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                Color c = Color.Lerp(_primary, new Color(_primary.r, _primary.g * 0.88f, _primary.b, 1f), t * 0.4f);
                c.a = alpha * _primary.a;
                _beamSr.color = c;
            }
            if (_coreSr != null)
            {
                _coreSr.transform.localScale = new Vector3(scaleX * 0.32f, scaleY, 1f);
                Color cc = Color.Lerp(_core, _primary, t * 0.65f);
                cc.a = alpha * _core.a * 0.64f;
                _coreSr.color = cc;
            }
            if (_baseGlowSr != null)
            {
                // Smooth circular glow cap right on ground ring center (softens bottom base seamlessly)
                float gd = _width * Mathf.Lerp(1.05f, 1.48f, t);
                _baseGlowSr.transform.localScale = new Vector3(gd, gd * 0.96f, 1f);
                _baseGlowSr.color = new Color(_core.r, _core.g * 0.84f, _core.b, alpha * 0.42f);
            }
            if (_baseRingSr != null)
            {
                float nativeRingW = (_baseRingSr.sprite != null && _baseRingSr.sprite.bounds.size.x > 0.05f) ? _baseRingSr.sprite.bounds.size.x : 1.0f;
                float d = (_width * Mathf.Lerp(0.95f, 2.15f, t)) / nativeRingW;
                _baseRingSr.transform.localScale = new Vector3(d, d, 1f);
                if (dt > 0f) _baseRingSr.transform.Rotate(0f, 0f, 120f * dt);
                _baseRingSr.color = new Color(_primary.r, _primary.g, _primary.b, alpha * 0.66f);
            }
        }
    }

    public sealed class BossShockwaveRingRunner : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _targetRadius;
        private Color _primary;
        private float _elapsed;
        private const float Duration = 0.42f;

        public void Init(float radius, Color primary, Color accent, Sprite ringSp, Sprite sparkSp)
        {
            _targetRadius = Mathf.Max(1.0f, radius);
            _primary = primary;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = ringSp;
            _sr.sortingLayerName = "GroundDetail";
            _sr.sortingOrder = 18;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) _sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            transform.localScale = new Vector3(0.4f, 0.4f, 1f);

            GameObject spGo = new GameObject("VFX_ShockwaveSparks");
            spGo.transform.position = transform.position;
            spGo.AddComponent<BossSparkBurstRunner>().Init(Vector2.up, 12, 2.8f, 6.4f, 0.42f, primary, accent, sparkSp, 1.0f, fullCircle: true);
        }

        private void Update()
        {
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            float t = Mathf.Clamp01(_elapsed / Duration);
            float ease = 1f - (1f - t) * (1f - t);
            float d = Mathf.Lerp(0.45f, _targetRadius * 2.0f, ease);
            transform.localScale = new Vector3(d, d, 1f);

            if (_sr != null)
            {
                _sr.color = new Color(_primary.r, _primary.g, _primary.b, (1f - t) * 0.92f);
            }
            if (t >= 1f) Destroy(gameObject);
        }
    }

    public sealed class BossSparkBurstRunner : MonoBehaviour
    {
        private Transform[] _items;
        private SpriteRenderer[] _srs;
        private Vector2[] _vels;
        private float[] _spins;
        private float _lifetime;
        private float _elapsed;
        private float _gravity;

        public void Init(
            Vector2 dir,
            int count,
            float speedMin,
            float speedMax,
            float lifetime,
            Color colorA,
            Color colorB,
            Sprite sprite,
            float scale,
            bool fullCircle = false,
            float gravity = 0f)
        {
            int n = Mathf.Clamp(count, 1, 24);
            _lifetime = Mathf.Max(0.12f, lifetime);
            _gravity = gravity;
            _items = new Transform[n];
            _srs = new SpriteRenderer[n];
            _vels = new Vector2[n];
            _spins = new float[n];

            float baseAng = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < n; i++)
            {
                GameObject go = new GameObject($"Spark_{i}");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * (scale * UnityEngine.Random.Range(0.72f, 1.25f));
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingLayerName = "Props_High";
                sr.sortingOrder = 12;
                sr.color = Color.Lerp(colorA, colorB, UnityEngine.Random.value);
                if (EnemyVfxFactory.UnlitSpriteMaterial != null) sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;

                float ang = fullCircle
                    ? (i / (float)n) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.22f, 0.22f)
                    : baseAng + UnityEngine.Random.Range(-0.85f, 0.85f);
                float spd = UnityEngine.Random.Range(speedMin, speedMax);

                _items[i] = go.transform;
                _srs[i] = sr;
                _vels[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd;
                _spins[i] = UnityEngine.Random.Range(-360f, 360f);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _lifetime);

            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i] == null) continue;
                _vels[i].y -= _gravity * dt;
                _vels[i] *= Mathf.Max(0f, 1f - dt * 2.2f);
                _items[i].localPosition += (Vector3)(_vels[i] * dt);
                _items[i].Rotate(0f, 0f, _spins[i] * dt);

                Color c = _srs[i].color;
                c.a = 1f - t * t;
                _srs[i].color = c;
            }

            if (t >= 1f) Destroy(gameObject);
        }
    }
}
