using System.Collections.Generic;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Refined Indie Pixel-Art Arcane Boundary &amp; Ancient Root Archway Barriers for Map 1B Sword Glade:
    /// 1. DodgeTrial Chamfered-Octagon Arena Boundary (ZERO harsh neon barbed wire!):
    ///    - Layer 1: Low-opacity dark ground-etched underlay along all 8 chamfered edges.
    ///    - Layer 2: Elegant etched amethyst rune-circle ground line (#7A46A8 core + gentle shimmer).
    ///    - Layer 3: 8 low grounded weathered mossy runic boundary stones / mist vents at corners,
    ///      casting contact shadows and emitting gentle low-altitude indigo-violet smoke wisps + soft ash motes.
    ///    - Immediately collapses smoothly (0.50s) the moment DodgeTrial ends.
    ///    - Exposes exact Cyrus-Beck ClipSegmentToOctagon so NO lance or wind sweep overflows the perimeter!
    /// 2. West Exit (Map 1A) Corridor Seal (used ONLY while trial/battle is active):
    ///    - Grounded ancient stone-and-root archway strictly inside the dirt corridor (Y_Sorted, zero canopy overlap).
    ///    - Creeping dark-ash &amp; bruised-plum organic roots + low swirling indigo-grey mist +
    ///      1 small tasteful ground-level etched-stone rune sigil faintly pulsing on the dirt path.
    ///    - Supports SetCutsceneDimmed(bool) so the North seal stays subtle during Cutscene #1 &amp; #2.
    /// Strictly Unity 6.3 LTS safe: zero ??/??= on UnityEngine.Object, TwoConstants on all 9 ParticleSystem axes.
    /// </summary>
    public sealed class Map1BMistBarrier : MonoBehaviour
    {
        private readonly List<Collider2D> _colliders = new List<Collider2D>();
        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
        private readonly List<ParticleSystem> _particles = new List<ParticleSystem>();
        private readonly List<float> _baseAlphas = new List<float>();
        private readonly List<Color> _baseColors = new List<Color>();
        private readonly List<Vector3> _baseLocalPositions = new List<Vector3>();
        private readonly List<bool> _isWispFlag = new List<bool>();
        private readonly List<Vector2> _octagonVerts = new List<Vector2>();

        private SpriteRenderer _centerSigilSr;
        private Vector2 _boundsCenter;
        private Vector2 _boundsSize;
        private float _boundsChamfer;

        private bool _isActive;
        private bool _isDissolving;
        private float _dissolveElapsed;
        private float _dissolveDuration = 0.50f;
        private float _animTime;
        private float _cutsceneAlphaScale = 1f;
        private float _targetCutsceneAlphaScale = 1f;

        public bool IsActive => _isActive;

        /// <summary>
        /// Builds a refined, readable chamfered-octagon arcane boundary with grounded runic mist vents
        /// and gentle drifting smoke wisps (ZERO X-X-X neon barbed wire!).
        /// </summary>
        public void BuildChamferedOctagonArena(
            Vector2 center,
            Vector2 size,
            float chamfer,
            Map1BSwordGladeAssetLibrary lib,
            float wallThickness = 0.55f)
        {
            ClearBuiltChildren();
            transform.position = new Vector3(center.x, center.y, 0f);
            _boundsCenter = center;
            _boundsSize = size;
            _boundsChamfer = Mathf.Clamp(chamfer, 0.8f, Mathf.Min(size.x, size.y) * 0.34f);

            float hw = size.x * 0.5f;
            float hh = size.y * 0.5f;
            float c = _boundsChamfer;

            Vector2[] verts =
            {
                new Vector2(-hw + c,  hh),
                new Vector2( hw - c,  hh),
                new Vector2( hw,      hh - c),
                new Vector2( hw,     -hh + c),
                new Vector2( hw - c, -hh),
                new Vector2(-hw + c, -hh),
                new Vector2(-hw,     -hh + c),
                new Vector2(-hw,      hh - c)
            };
            _octagonVerts.Clear();
            for (int i = 0; i < verts.Length; i++) _octagonVerts.Add(verts[i]);

            Sprite stakeSp = (lib != null && lib.vfxBarrierRuneStake != null) ? lib.vfxBarrierRuneStake : null;
            Sprite wispSp = (lib != null && lib.vfxVoidMistWisp != null) ? lib.vfxVoidMistWisp : null;
            Sprite lineSp = Map1BTelegraphVfx.GetRuneBoundaryLineSprite();
            Material unlit = Map1BTelegraphVfx.UnlitMat;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector2 a = verts[i];
                Vector2 b = verts[(i + 1) % verts.Length];
                Vector2 mid = (a + b) * 0.5f;
                Vector2 diff = b - a;
                float len = diff.magnitude;
                float angleDeg = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

                // 1. Solid physical edge collider flush with octagon perimeter
                GameObject edgeGo = new GameObject($"ArenaEdge_{i}");
                edgeGo.transform.SetParent(transform, false);
                edgeGo.transform.localPosition = new Vector3(mid.x, mid.y, 0f);
                edgeGo.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                BoxCollider2D col = edgeGo.AddComponent<BoxCollider2D>();
                col.isTrigger = false;
                col.size = new Vector2(len + wallThickness * 0.45f, wallThickness);
                _colliders.Add(col);

                // 2. Layer 1: Faint dark ground-etched underlay so the dashed rune border seats naturally in grass (Props_Low below Aren!)
                GameObject underGo = new GameObject($"RuneUnderlay_{i}");
                underGo.transform.SetParent(edgeGo.transform, false);
                underGo.transform.localPosition = Vector3.zero;
                underGo.transform.localScale = new Vector3(len + 0.14f, 1.15f, 1f);
                SpriteRenderer underSr = underGo.AddComponent<SpriteRenderer>();
                underSr.sprite = lineSp;
                underSr.sharedMaterial = unlit;
                underSr.sortingLayerName = "Props_Low";
                underSr.sortingOrder = 6;
                RegisterRenderer(underSr, new Color(0.11f, 0.05f, 0.15f, 0.26f), isWisp: false);

                // 3. Layer 2: Subtle grounded dusty-violet / antique-bronze dashed rune line (~0.18u / 11px tall, alpha 0.38-0.44)
                GameObject lineGo = new GameObject($"RuneBoundaryLine_{i}");
                lineGo.transform.SetParent(edgeGo.transform, false);
                lineGo.transform.localPosition = Vector3.zero;
                lineGo.transform.localScale = new Vector3(len + 0.08f, 0.95f, 1f);
                SpriteRenderer lineSr = lineGo.AddComponent<SpriteRenderer>();
                lineSr.sprite = lineSp;
                lineSr.sharedMaterial = unlit;
                lineSr.sortingLayerName = "Props_Low";
                lineSr.sortingOrder = 7;
                Color runeLineCol = (i % 2 == 0)
                    ? new Color(0.52f, 0.36f, 0.62f, 0.44f)   // Muted dusty-violet
                    : new Color(0.60f, 0.46f, 0.30f, 0.40f);  // Muted antique-bronze
                RegisterRenderer(lineSr, runeLineCol, isWisp: false);

                // 4. Layer 3: Small low grounded stone rune stakes at all 8 chamfer corners (NO bright white dots!)
                if (stakeSp != null)
                {
                    SpawnPropCluster($"CornerMistStone_{i}", a, stakeSp, unlit, scale: 0.54f,
                        flipX: (i % 2 == 1), sortingLayer: "Y_Sorted", sortingOrder: 0, alpha: 0.92f);

                    // Barely perceptible muted bronze-violet inlay (alpha-blended, zero white bloom!)
                    if (lib != null && lib.vfxSanctuaryRadialGlow != null)
                    {
                        GameObject glGo = new GameObject($"StoneRuneGlow_{i}");
                        glGo.transform.SetParent(transform, false);
                        glGo.transform.localPosition = new Vector3(a.x, a.y + 0.28f, 0f);
                        glGo.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
                        SpriteRenderer glSr = glGo.AddComponent<SpriteRenderer>();
                        glSr.sprite = lib.vfxSanctuaryRadialGlow;
                        glSr.sharedMaterial = unlit;
                        glSr.sortingLayerName = "Props_Low";
                        glSr.sortingOrder = 8;
                        RegisterRenderer(glSr, new Color(0.58f, 0.44f, 0.42f, 0.14f), isWisp: false);
                    }
                }

                // 5. Gentle low-altitude indigo-violet smoke wisps hugging the perimeter (soft organic puffs!)
                if (wispSp != null)
                {
                    int wispCount = Mathf.Clamp(Mathf.RoundToInt(len / 3.2f), 1, 4);
                    for (int w = 0; w < wispCount; w++)
                    {
                        float frac = (w + 0.5f) / wispCount;
                        Vector2 wp = Vector2.Lerp(a, b, frac);
                        GameObject wGo = new GameObject($"EdgeMistPuff_{i}_{w}");
                        wGo.transform.SetParent(transform, false);
                        wGo.transform.localPosition = new Vector3(wp.x, wp.y + 0.04f, 0f);
                        wGo.transform.localScale = new Vector3(1.10f, 0.62f, 1f);
                        SpriteRenderer wSr = wGo.AddComponent<SpriteRenderer>();
                        wSr.sprite = wispSp;
                        wSr.sharedMaterial = unlit;
                        wSr.sortingLayerName = "AtmosphereFX";
                        wSr.sortingOrder = 6;
                        wSr.flipX = ((i + w) % 2 == 1);
                        RegisterRenderer(wSr, new Color(0.24f, 0.12f, 0.36f, 0.28f), isWisp: true);
                    }
                }

                // 6. Soft drifting indigo smoke & tiny muted lavender ash motes along the edge
                ParticleSystem smokePs = CreateLowSmokeVentParticles(edgeGo.transform, len, lib, "AtmosphereFX", 7, densityMult: 0.72f);
                if (smokePs != null) _particles.Add(smokePs);

                ParticleSystem motePs = CreateDelicateAshMoteParticles(edgeGo.transform, len, lib, "AtmosphereFX", 9, densityMult: 0.65f);
                if (motePs != null) _particles.Add(motePs);
            }
        }

        /// <summary>
        /// Builds a low, grounded ancient stone-and-root archway seal strictly inside the dirt cliff gap:
        /// - Flanking low mossy runic stones + creeping dark-ash briar roots on Y_Sorted (zero canopy overlap!).
        /// - Low swirling obsidian-indigo mist puffs across the gap.
        /// - 1 small tasteful etched-stone rune sigil flat on the ground (NEVER a floating neon diamond!).
        /// </summary>
        public void BuildCorridorRootSeal(
            Vector2 worldCenter,
            float corridorLength,
            bool vertical,
            Map1BSwordGladeAssetLibrary lib,
            float thickness = 0.65f,
            string sortingLayer = "Y_Sorted",
            int sortingOrder = -2,
            bool showCenterSigil = true)
        {
            ClearBuiltChildren();
            transform.position = new Vector3(worldCenter.x, worldCenter.y, 0f);
            _boundsCenter = worldCenter;
            _boundsSize = vertical ? new Vector2(thickness, corridorLength) : new Vector2(corridorLength, thickness);
            _boundsChamfer = 0f;

            GameObject wallGo = new GameObject("CorridorRootSeal_Core");
            wallGo.transform.SetParent(transform, false);
            BoxCollider2D col = wallGo.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = vertical ? new Vector2(thickness, corridorLength) : new Vector2(corridorLength, thickness);
            _colliders.Add(col);

            Sprite rootSp = (lib != null && lib.vfxVoidRootBarrier != null) ? lib.vfxVoidRootBarrier : null;
            Sprite stakeSp = (lib != null && lib.vfxBarrierRuneStake != null) ? lib.vfxBarrierRuneStake : null;
            Sprite sigilSp = (lib != null && lib.vfxNorthSealSigil != null) ? lib.vfxNorthSealSigil : null;
            Sprite wispSp = (lib != null && lib.vfxVoidMistWisp != null) ? lib.vfxVoidMistWisp : null;
            Material unlit = Map1BTelegraphVfx.UnlitMat;

            // 1. Grounded dark bruised-violet mist shadow band across the dirt/grass gap
            if (wispSp != null)
            {
                int puffCount = Mathf.Max(3, Mathf.RoundToInt(corridorLength / 0.72f));
                for (int w = 0; w < puffCount; w++)
                {
                    float frac = puffCount == 1 ? 0.5f : (float)w / (puffCount - 1);
                    float along = Mathf.Lerp(-corridorLength * 0.38f, corridorLength * 0.38f, frac);
                    Vector2 lp = vertical ? new Vector2(0f, along) : new Vector2(along, -0.06f);
                    GameObject pGo = new GameObject($"CorridorMist_{w}");
                    pGo.transform.SetParent(transform, false);
                    pGo.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
                    pGo.transform.localScale = new Vector3(1.06f, 0.58f, 1f);
                    SpriteRenderer pSr = pGo.AddComponent<SpriteRenderer>();
                    pSr.sprite = wispSp;
                    pSr.sharedMaterial = unlit;
                    pSr.sortingLayerName = "Props_Low";
                    pSr.sortingOrder = 4;
                    pSr.flipX = (w % 2 == 1);
                    RegisterRenderer(pSr, new Color(0.16f, 0.09f, 0.26f, 0.44f), isWisp: true);
                }
            }

            // 2. Ground-anchored dark thorny Void briar roots cleanly blocking the dirt/grass gap (Y_Sorted, ZERO canopy overlap!)
            int rootCount = vertical
                ? Mathf.Clamp(Mathf.RoundToInt(corridorLength / 0.85f), 2, 4)
                : 4;
            for (int i = 0; i < rootCount; i++)
            {
                float frac = rootCount == 1 ? 0.5f : (float)i / (rootCount - 1);
                float along = Mathf.Lerp(-corridorLength * 0.36f, corridorLength * 0.36f, frac);
                Vector2 lp = vertical
                    ? new Vector2((i % 2 == 0 ? -0.04f : 0.04f), along - 0.12f)
                    : new Vector2(along, (i % 2 == 0 ? -0.18f : -0.10f));

                if (rootSp != null)
                {
                    float sc = vertical ? 0.46f : 0.56f;
                    SpawnPropCluster($"CorridorRoot_{i}", lp, rootSp, unlit, scale: sc,
                        flipX: (i % 2 == 1), sortingLayer: sortingLayer, sortingOrder: sortingOrder, alpha: 0.96f);
                }
            }

            // 3. Pair of low weathered ancient stone gateposts strictly inside the inner edges of the dirt path
            if (stakeSp != null)
            {
                float endOff = corridorLength * 0.44f;
                Vector2 pA = vertical ? new Vector2(0f, -endOff) : new Vector2(-endOff, -0.12f);
                Vector2 pB = vertical ? new Vector2(0f,  endOff) : new Vector2( endOff, -0.12f);
                SpawnPropCluster("CorridorArchStone_A", pA, stakeSp, unlit, scale: 0.48f, flipX: false, sortingLayer: sortingLayer, sortingOrder: sortingOrder + 1, alpha: 0.95f);
                SpawnPropCluster("CorridorArchStone_B", pB, stakeSp, unlit, scale: 0.48f, flipX: true, sortingLayer: sortingLayer, sortingOrder: sortingOrder + 1, alpha: 0.95f);
            }

            // 4. 1 small tasteful etched-stone ground rune sigil lying flat on the dirt path (ZERO canopy overlap!)
            if (showCenterSigil && sigilSp != null)
            {
                Material additive = Map1BTelegraphVfx.SoftAdditiveMat;
                GameObject sigGo = new GameObject("CorridorGroundSealSigil");
                sigGo.transform.SetParent(transform, false);
                sigGo.transform.localPosition = new Vector3(0f, -0.22f, 0f);
                sigGo.transform.localScale = new Vector3(0.54f, 0.36f, 1f);
                _centerSigilSr = sigGo.AddComponent<SpriteRenderer>();
                _centerSigilSr.sprite = sigilSp;
                _centerSigilSr.sharedMaterial = additive;
                _centerSigilSr.sortingLayerName = "Props_Low";
                _centerSigilSr.sortingOrder = 6;
                RegisterRenderer(_centerSigilSr, new Color(0.66f, 0.44f, 0.84f, 0.62f), isWisp: false);
            }

            // 5. Gentle low-altitude drifting violet smoke strictly inside corridor ground gap
            GameObject psHost = new GameObject("CorridorMistHost");
            psHost.transform.SetParent(transform, false);
            if (vertical) psHost.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            ParticleSystem smokePs = CreateLowSmokeVentParticles(psHost.transform, corridorLength * 0.78f, lib, "Props_Low", 7, densityMult: 1.05f);
            if (smokePs != null) _particles.Add(smokePs);
        }

        public void SetCutsceneDimmed(bool dimmed)
        {
            _targetCutsceneAlphaScale = dimmed ? 0.18f : 1.0f;
            for (int i = 0; i < _particles.Count; i++)
            {
                ParticleSystem ps = _particles[i];
                if (ps == null) continue;
                var em = ps.emission;
                em.enabled = !dimmed && _isActive;
            }
        }

        /// <summary>
        /// Exact Cyrus-Beck half-plane clipping of line segment [a, b] against the chamfered octagon inset by margin.
        /// Guarantees NO root lance or sweeping wind blade ever overflows past the arena boundary or pokes under top HUD!
        /// </summary>
        public bool ClipSegmentToOctagon(Vector2 a, Vector2 b, float margin, out Vector2 clippedA, out Vector2 clippedB)
        {
            clippedA = a;
            clippedB = b;

            Vector2 ra = a - _boundsCenter;
            Vector2 rb = b - _boundsCenter;
            Vector2 d = rb - ra;

            float hw = Mathf.Max(0.8f, _boundsSize.x * 0.5f - margin);
            float hh = Mathf.Max(0.8f, _boundsSize.y * 0.5f - margin);
            float maxManh = (hw + hh) - Mathf.Max(0f, _boundsChamfer - margin * 0.35f);

            float tMin = 0f;
            float tMax = 1f;

            // 8 inward-facing half-planes: n · p <= k
            Vector2[] normals =
            {
                new Vector2( 1f,  0f), new Vector2(-1f,  0f),
                new Vector2( 0f,  1f), new Vector2( 0f, -1f),
                new Vector2( 1f,  1f), new Vector2(-1f,  1f),
                new Vector2( 1f, -1f), new Vector2(-1f, -1f)
            };
            float[] limits =
            {
                hw, hw, hh, hh,
                maxManh, maxManh, maxManh, maxManh
            };

            int planeCount = _boundsChamfer > 0.1f ? 8 : 4;
            for (int i = 0; i < planeCount; i++)
            {
                float num = limits[i] - Vector2.Dot(normals[i], ra);
                float den = Vector2.Dot(normals[i], d);
                if (Mathf.Abs(den) < 1e-5f)
                {
                    if (num < 0f) return false;
                }
                else
                {
                    float t = num / den;
                    if (den > 0f)
                    {
                        if (t < tMax) tMax = t;
                    }
                    else
                    {
                        if (t > tMin) tMin = t;
                    }
                    if (tMin > tMax) return false;
                }
            }

            clippedA = _boundsCenter + ra + d * tMin;
            clippedB = _boundsCenter + ra + d * tMax;
            return Vector2.Distance(clippedA, clippedB) >= 2.2f;
        }

        public Vector2 ClampInsideOctagon(Vector2 worldPos, float margin)
        {
            Vector2 rel = worldPos - _boundsCenter;
            float hw = Mathf.Max(1f, _boundsSize.x * 0.5f - margin);
            float hh = Mathf.Max(1f, _boundsSize.y * 0.5f - margin);
            rel.x = Mathf.Clamp(rel.x, -hw, hw);
            rel.y = Mathf.Clamp(rel.y, -hh, hh);

            if (_boundsChamfer > 0.1f)
            {
                float maxManh = (hw + hh) - Mathf.Max(0f, _boundsChamfer - margin * 0.35f);
                float manh = Mathf.Abs(rel.x) + Mathf.Abs(rel.y);
                if (manh > maxManh && manh > 0.001f)
                {
                    float excess = (manh - maxManh) * 0.5f;
                    rel.x -= Mathf.Sign(rel.x) * excess;
                    rel.y -= Mathf.Sign(rel.y) * excess;
                }
            }
            return _boundsCenter + rel;
        }

        public bool IsInsideOctagon(Vector2 worldPos, float margin)
        {
            Vector2 rel = worldPos - _boundsCenter;
            float hw = _boundsSize.x * 0.5f - margin;
            float hh = _boundsSize.y * 0.5f - margin;
            if (Mathf.Abs(rel.x) > hw || Mathf.Abs(rel.y) > hh) return false;
            if (_boundsChamfer > 0.1f)
            {
                float maxManh = (hw + hh) - Mathf.Max(0f, _boundsChamfer - margin * 0.35f);
                if (Mathf.Abs(rel.x) + Mathf.Abs(rel.y) > maxManh) return false;
            }
            return true;
        }

        private void SpawnPropCluster(string objName, Vector2 localPos, Sprite sp, Material mat, float scale, bool flipX, string sortingLayer, int sortingOrder, float alpha)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y - 0.10f, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = mat;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
            sr.flipX = flipX;
            RegisterRenderer(sr, new Color(1f, 1f, 1f, alpha), isWisp: false);
        }

        private void RegisterRenderer(SpriteRenderer sr, Color color, bool isWisp)
        {
            sr.color = color;
            _renderers.Add(sr);
            _baseAlphas.Add(color.a);
            _baseColors.Add(color);
            _baseLocalPositions.Add(sr.transform.localPosition);
            _isWispFlag.Add(isWisp);
        }

        private ParticleSystem CreateLowSmokeVentParticles(Transform parent, float span, Map1BSwordGladeAssetLibrary lib, string sortingLayer, int sortingOrder, float densityMult)
        {
            GameObject psGo = new GameObject("BarrierLowSmokeFX");
            psGo.transform.SetParent(parent, false);
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.14f, 0.07f, 0.22f, 0.26f),
                new Color(0.32f, 0.16f, 0.44f, 0.22f));
            main.maxParticles = 24;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = Mathf.Clamp(span * 0.55f * densityMult, 1.5f, 5.5f);

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(Mathf.Max(0.5f, span), 0.18f, 0.1f);

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
            vel.y = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.28f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = sortingLayer;
                pr.sortingOrder = sortingOrder;
                pr.sharedMaterial = Map1BTelegraphVfx.GetMistWispParticleMaterial(lib);
            }
            return ps;
        }

        private ParticleSystem CreateDelicateAshMoteParticles(Transform parent, float span, Map1BSwordGladeAssetLibrary lib, string sortingLayer, int sortingOrder, float densityMult)
        {
            GameObject psGo = new GameObject("BarrierAshMotesFX");
            psGo.transform.SetParent(parent, false);
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.56f, 0.36f, 0.62f, 0.42f),
                new Color(0.76f, 0.60f, 0.42f, 0.38f));
            main.maxParticles = 14;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = Mathf.Clamp(span * 0.32f * densityMult, 1.0f, 3.2f);

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(Mathf.Max(0.5f, span), 0.18f, 0.1f);

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            vel.y = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.88f, 0.24f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = sortingLayer;
                pr.sortingOrder = sortingOrder;
                pr.sharedMaterial = Map1BTelegraphVfx.GetSoftSparkParticleMaterial(lib);
            }
            return ps;
        }

        public void SetActiveImmediate(bool active)
        {
            _isActive = active;
            _isDissolving = false;
            _dissolveElapsed = 0f;

            for (int i = 0; i < _colliders.Count; i++)
            {
                if (_colliders[i] != null) _colliders[i].enabled = active;
            }
            for (int i = 0; i < _renderers.Count; i++)
            {
                SpriteRenderer sr = _renderers[i];
                if (sr == null) continue;
                sr.enabled = active;
                if (active)
                {
                    Color c = _baseColors[i];
                    c.a = _baseAlphas[i] * _cutsceneAlphaScale;
                    sr.color = c;
                }
            }
            for (int i = 0; i < _particles.Count; i++)
            {
                ParticleSystem ps = _particles[i];
                if (ps == null) continue;
                var em = ps.emission;
                em.enabled = active && _targetCutsceneAlphaScale > 0.5f;
                if (active) ps.Play();
                else ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public void DissolveWithVfx(Map1BSwordGladeAssetLibrary lib, float duration = 0.50f)
        {
            if (!_isActive && !_isDissolving) return;

            _isActive = false;
            _isDissolving = true;
            _dissolveElapsed = 0f;
            _dissolveDuration = Mathf.Max(0.20f, duration);

            for (int i = 0; i < _colliders.Count; i++)
            {
                if (_colliders[i] != null) _colliders[i].enabled = false;
            }
            for (int i = 0; i < _particles.Count; i++)
            {
                ParticleSystem ps = _particles[i];
                if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            int step = Mathf.Max(1, _renderers.Count / 6);
            for (int i = 0; i < _renderers.Count; i += step)
            {
                SpriteRenderer sr = _renderers[i];
                if (sr == null) continue;
                Map1BTelegraphVfx.SpawnSoftSparkBurst(
                    sr.transform.position + new Vector3(0f, 0.22f, 0f),
                    Map1BTelegraphVfx.VoidAmethyst,
                    Map1BTelegraphVfx.CeladonJade,
                    6, 0.6f, 2.0f, 0.50f, 0.14f, 0.26f, lib);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _cutsceneAlphaScale = Mathf.MoveTowards(_cutsceneAlphaScale, _targetCutsceneAlphaScale, dt * 3.5f);

            if (_isDissolving)
            {
                _dissolveElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_dissolveElapsed / _dissolveDuration);
                float smoothFade = 1f - (t * t * (3f - 2f * t));
                for (int i = 0; i < _renderers.Count; i++)
                {
                    SpriteRenderer sr = _renderers[i];
                    if (sr == null) continue;
                    Color bc = _baseColors[i];
                    sr.color = new Color(
                        Mathf.Lerp(bc.r, Map1BTelegraphVfx.CeladonJade.r, t * 0.35f),
                        Mathf.Lerp(bc.g, Map1BTelegraphVfx.CeladonJade.g, t * 0.35f),
                        Mathf.Lerp(bc.b, Map1BTelegraphVfx.CeladonJade.b, t * 0.35f),
                        _baseAlphas[i] * smoothFade);
                }
                if (t >= 1f)
                {
                    _isDissolving = false;
                    for (int i = 0; i < _renderers.Count; i++)
                    {
                        if (_renderers[i] != null) _renderers[i].enabled = false;
                    }
                }
                return;
            }

            if (!_isActive) return;

            _animTime += Time.deltaTime;
            for (int i = 0; i < _renderers.Count; i++)
            {
                SpriteRenderer sr = _renderers[i];
                if (sr == null) continue;
                Color bc = _baseColors[i];
                if (_isWispFlag[i])
                {
                    float driftX = Mathf.Sin(_animTime * 0.95f + i * 0.9f) * 0.14f;
                    float driftY = Mathf.Cos(_animTime * 1.15f + i * 0.7f) * 0.04f;
                    sr.transform.localPosition = _baseLocalPositions[i] + new Vector3(driftX, driftY, 0f);
                    float wave = 0.80f + 0.20f * Mathf.Sin(_animTime * 1.4f + i * 0.8f);
                    sr.color = new Color(bc.r, bc.g, bc.b, _baseAlphas[i] * wave * _cutsceneAlphaScale);
                }
                else
                {
                    float shimmer = 0.90f + 0.10f * Mathf.Sin(_animTime * 2.1f + i * 0.55f);
                    sr.color = new Color(bc.r, bc.g, bc.b, _baseAlphas[i] * shimmer * _cutsceneAlphaScale);
                }
            }

            if (_centerSigilSr != null && _centerSigilSr.enabled)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(_animTime * 2.2f);
                _centerSigilSr.transform.Rotate(0f, 0f, 12f * Time.deltaTime);
                _centerSigilSr.color = new Color(0.76f, 0.56f, 0.96f, 0.66f * pulse * _cutsceneAlphaScale);
            }
        }

        private void ClearBuiltChildren()
        {
            _colliders.Clear();
            _renderers.Clear();
            _particles.Clear();
            _baseAlphas.Clear();
            _baseColors.Clear();
            _baseLocalPositions.Clear();
            _isWispFlag.Clear();
            _octagonVerts.Clear();
            _centerSigilSr = null;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }
    }
}
