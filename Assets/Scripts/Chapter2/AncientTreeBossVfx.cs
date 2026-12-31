using System.Collections;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEngine;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Unity 6.3 LTS safe VFX &amp; Telegraph spawners for Map 2D Boss ("Hộ Vệ Cổ Thụ"):
    /// - Strictly ZERO dynamic AddComponent&lt;Light2D&gt;() on temporary objects (prevents URP Light2DCullResult leaks).
    /// - Uses 32 PPU pixel-art sprites from boss_ancient_tree_vfx_32px.png.
    /// - Covers all 3 signature Boss skills + Phase shockwaves + Root Seal Resonance victory stream.
    /// </summary>
    public static class AncientTreeBossVfx
    {
        private static Material _unlitSpriteMat;
        private static Material _additiveMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _unlitSpriteMat = null;
            _additiveMat = null;
        }

        private static Material GetUnlitMat()
        {
            if (_unlitSpriteMat == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) _unlitSpriteMat = new Material(sh);
            }
            return _unlitSpriteMat;
        }

        private static Material GetAdditiveMat()
        {
            if (_additiveMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    _additiveMat = new Material(sh);
                    if (_additiveMat.HasProperty("_Surface")) _additiveMat.SetFloat("_Surface", 1f);
                    if (_additiveMat.HasProperty("_Blend")) _additiveMat.SetFloat("_Blend", 2f);
                    if (_additiveMat.HasProperty("_SrcBlend")) _additiveMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    if (_additiveMat.HasProperty("_DstBlend")) _additiveMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                }
            }
            return _additiveMat;
        }

        public static void SpawnEruptingRootSpike(
            Vector3 worldPos,
            float radius,
            float windupSeconds,
            int damage,
            Sprite warningRingSprite,
            Sprite emergeSprite,
            Sprite peakSprite)
        {
            GameObject host = new GameObject("VFX_EruptingRootSpike");
            host.transform.position = worldPos;
            EruptingRootSpikeRunner runner = host.AddComponent<EruptingRootSpikeRunner>();
            runner.Launch(radius, windupSeconds, damage, warningRingSprite, emergeSprite, peakSprite);
        }

        public static void SpawnSporeMeteor(
            Vector3 targetPos,
            float radius,
            float fallDuration,
            int impactDamage,
            int puddleTickDamage,
            Sprite warningRingSprite,
            Sprite meteorSprite,
            Sprite puddleSprite)
        {
            GameObject host = new GameObject("VFX_SporeMeteor");
            host.transform.position = targetPos;
            SporeMeteorRunner runner = host.AddComponent<SporeMeteorRunner>();
            runner.Launch(radius, fallDuration, impactDamage, puddleTickDamage, warningRingSprite, meteorSprite, puddleSprite);
        }

        public static GameObject SpawnConeTelegraph(Vector3 origin, Vector2 dir, float range, float arcDegrees, float duration, Color color, Sprite ringSprite)
        {
            GameObject go = new GameObject("VFX_BranchSweepTelegraph");
            go.transform.position = origin;
            ConeTelegraphRunner runner = go.AddComponent<ConeTelegraphRunner>();
            runner.Launch(dir, range, arcDegrees, duration, color, ringSprite);
            return go;
        }

        public static void SpawnBranchCleaveWave(Vector3 origin, Vector2 dir, float range, Sprite cleaveSprite, Color tint)
        {
            GameObject go = new GameObject("VFX_BranchCleaveWave");
            go.transform.position = origin + new Vector3(0f, 0.55f, 0f);
            BranchCleaveWaveRunner runner = go.AddComponent<BranchCleaveWaveRunner>();
            runner.Launch(dir, range, cleaveSprite, tint);
        }

        public static void SpawnShockwaveBurst(Vector3 center, float maxScale, float duration, Color color, Sprite burstSprite)
        {
            if (burstSprite == null) return;
            GameObject go = new GameObject("VFX_AncientShockwaveBurst");
            go.transform.position = center;
            ShockwaveBurstRunner runner = go.AddComponent<ShockwaveBurstRunner>();
            runner.Launch(maxScale, duration, color, burstSprite);
        }

        public static void SpawnResonanceStream(Vector3 fromPos, Transform targetTransform, float duration, Sprite orbSprite, Sprite burstSprite)
        {
            GameObject go = new GameObject("VFX_WoodResonanceStream");
            go.transform.position = fromPos;
            ResonanceStreamRunner runner = go.AddComponent<ResonanceStreamRunner>();
            runner.Launch(fromPos, targetTransform, duration, orbSprite, burstSprite);
        }

        /// <summary>
        /// Centerpiece Root Seal ("Ấn Rễ") Awakening Spectacle — ZERO plain circles!
        /// Unleashes a sky-piercing emerald-gold cathedral light pillar, lotus light crown,
        /// twin counter-rotating sacred botanical leaf-rune mandalas, 8-pointed crystalline starlight flare,
        /// and 24 spiraling double-helix glowing spirit leaves.
        /// </summary>
        public static void SpawnRootSealAwakeningSpectacle(Vector3 altarBasePos, float duration = 3.4f)
        {
            GameObject host = new GameObject("VFX_RootSealAwakeningSpectacle");
            host.transform.position = altarBasePos;
            RootSealAwakeningRunner runner = host.AddComponent<RootSealAwakeningRunner>();
            runner.Launch(duration);
        }

        /// <summary>
        /// Ornate purification bloom (Botanical Mandala + 8-Pointed Starlight Flare + 10 rising glowing Spirit Leaves)
        /// replacing flat expanding circles for Boss purify, dissolve, and Chapter 3 Portal awakening.
        /// </summary>
        public static void SpawnPurifyBloom(Vector3 center, Color primaryCol, Color secondaryCol, float duration = 1.25f)
        {
            GameObject host = new GameObject("VFX_PurifyBloom");
            host.transform.position = center;
            PurifyBloomRunner runner = host.AddComponent<PurifyBloomRunner>();
            runner.Launch(primaryCol, secondaryCol, duration);
        }

        // =====================================================================
        // 1. Erupting Root Spike (Telegraph Warning Ring -> Violent Root Eruption!)
        // =====================================================================
        private sealed class EruptingRootSpikeRunner : MonoBehaviour
        {
            public void Launch(float radius, float windup, int damage, Sprite ringSp, Sprite emergeSp, Sprite peakSp)
            {
                StartCoroutine(RunRoutine(radius, windup, damage, ringSp, emergeSp, peakSp));
            }

            private IEnumerator RunRoutine(float radius, float windup, int damage, Sprite ringSp, Sprite emergeSp, Sprite peakSp)
            {
                // Warning telegraph ring on GroundDetail
                GameObject ringGo = new GameObject("WarningRing");
                ringGo.transform.SetParent(transform, false);
                SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
                ringSr.sprite = ringSp;
                ringSr.sharedMaterial = GetUnlitMat();
                ringSr.sortingLayerName = "GroundDetail";
                ringSr.sortingOrder = 8;
                float ringBaseScale = (radius * 2f) / 4.0f; // 128px @ 32 PPU = 4.0u
                ringGo.transform.localScale = new Vector3(ringBaseScale, ringBaseScale * 0.68f, 1f);

                // Inner filling danger pulse ring
                GameObject fillGo = new GameObject("WarningFill");
                fillGo.transform.SetParent(transform, false);
                SpriteRenderer fillSr = fillGo.AddComponent<SpriteRenderer>();
                fillSr.sprite = ringSp;
                fillSr.sharedMaterial = GetUnlitMat();
                fillSr.sortingLayerName = "GroundDetail";
                fillSr.sortingOrder = 9;

                float t = 0f;
                while (t < windup)
                {
                    t += Time.deltaTime;
                    float frac = Mathf.Clamp01(t / Mathf.Max(0.05f, windup));
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 18f);
                    ringSr.color = Color.Lerp(new Color(0.86f, 0.24f, 0.96f, 0.72f), new Color(1.0f, 0.22f, 0.36f, 0.96f), frac);
                    float fSc = ringBaseScale * Mathf.Lerp(0.18f, 1.0f, frac);
                    fillGo.transform.localScale = new Vector3(fSc, fSc * 0.68f, 1f);
                    fillSr.color = new Color(1.0f, 0.28f, 0.58f, 0.26f + 0.34f * frac + 0.14f * pulse);
                    yield return null;
                }

                Destroy(ringGo);
                Destroy(fillGo);

                // Erupt jagged ancient root spike!
                GameObject spikeGo = new GameObject("RootSpikeVisual");
                spikeGo.transform.SetParent(transform, false);
                SpriteRenderer spSr = spikeGo.AddComponent<SpriteRenderer>();
                spSr.sprite = emergeSp != null ? emergeSp : peakSp;
                spSr.sharedMaterial = GetUnlitMat();
                spSr.sortingLayerName = "Y_Sorted";
                spSr.sortingOrder = 0;
                spSr.spriteSortPoint = SpriteSortPoint.Pivot;
                float spikeScale = Mathf.Clamp(radius * 0.72f, 0.85f, 1.45f);
                spikeGo.transform.localScale = new Vector3(spikeScale, spikeScale * 0.35f, 1f);

                GameAudioManager.Instance?.PlayCombatHit(true);

                // Fast violent upward burst (0.12s) + deal damage at peak impact!
                float bt = 0f;
                bool hitChecked = false;
                while (bt < 0.14f)
                {
                    bt += Time.deltaTime;
                    float f = Mathf.Clamp01(bt / 0.14f);
                    if (f > 0.38f && peakSp != null) spSr.sprite = peakSp;
                    float sy = Mathf.Lerp(0.35f, 1.18f, Mathf.Sin(f * Mathf.PI * 0.5f));
                    spikeGo.transform.localScale = new Vector3(spikeScale * Mathf.Lerp(1.12f, 0.96f, f), spikeScale * sy, 1f);

                    if (!hitChecked && f >= 0.30f)
                    {
                        hitChecked = true;
                        ArenPlayerController player = ArenPlayerController.Instance;
                        if (player != null && !player.IsDead)
                        {
                            float dist = Vector2.Distance(player.transform.position, transform.position);
                            if (dist <= radius * 0.94f)
                            {
                                Vector2 kb = ((Vector2)player.transform.position - (Vector2)transform.position);
                                kb = kb.sqrMagnitude > 0.01f ? kb.normalized : Vector2.down;
                                player.TakeDamage(damage, kb * 7.2f);
                            }
                        }
                    }
                    yield return null;
                }

                // Hold impaled root briefly (0.48s) then retract cleanly into the earth
                spikeGo.transform.localScale = new Vector3(spikeScale, spikeScale, 1f);
                yield return new WaitForSeconds(0.46f);

                float rt = 0f;
                while (rt < 0.28f)
                {
                    rt += Time.deltaTime;
                    float f = Mathf.Clamp01(rt / 0.28f);
                    spikeGo.transform.localScale = new Vector3(spikeScale, spikeScale * Mathf.Lerp(1f, 0.12f, f), 1f);
                    spSr.color = new Color(1f, 1f, 1f, 1f - f);
                    yield return null;
                }

                Destroy(gameObject);
            }
        }

        // =====================================================================
        // 2. Spore Rain Meteor -> Toxic Impact -> Brief Bubbling Spore Puddle
        // =====================================================================
        private sealed class SporeMeteorRunner : MonoBehaviour
        {
            public void Launch(float radius, float fallDur, int impactDmg, int puddleDmg, Sprite ringSp, Sprite meteorSp, Sprite puddleSp)
            {
                StartCoroutine(RunRoutine(radius, fallDur, impactDmg, puddleDmg, ringSp, meteorSp, puddleSp));
            }

            private IEnumerator RunRoutine(float radius, float fallDur, int impactDmg, int puddleDmg, Sprite ringSp, Sprite meteorSp, Sprite puddleSp)
            {
                GameObject ringGo = new GameObject("SporeTargetRing");
                ringGo.transform.SetParent(transform, false);
                SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
                ringSr.sprite = ringSp;
                ringSr.sharedMaterial = GetUnlitMat();
                ringSr.sortingLayerName = "GroundDetail";
                ringSr.sortingOrder = 8;
                float ringScale = (radius * 2f) / 4.0f;
                ringGo.transform.localScale = new Vector3(ringScale, ringScale * 0.68f, 1f);

                GameObject metGo = new GameObject("SporeMeteorOrb");
                metGo.transform.SetParent(transform, false);
                SpriteRenderer metSr = metGo.AddComponent<SpriteRenderer>();
                metSr.sprite = meteorSp;
                metSr.sharedMaterial = GetUnlitMat();
                metSr.sortingLayerName = "Props_High";
                metSr.sortingOrder = 9;
                metGo.transform.localScale = Vector3.one * 0.72f;

                Vector3 startOffset = new Vector3(Random.Range(-1.4f, 1.4f), 9.2f, 0f);
                float t = 0f;
                while (t < fallDur)
                {
                    t += Time.deltaTime;
                    float f = Mathf.Clamp01(t / Mathf.Max(0.08f, fallDur));
                    float ease = f * f; // Accelerating gravity fall!
                    metGo.transform.localPosition = Vector3.Lerp(startOffset, new Vector3(0f, 0.2f, 0f), ease);
                    metGo.transform.Rotate(0f, 0f, 260f * Time.deltaTime);
                    ringSr.color = Color.Lerp(new Color(0.72f, 0.28f, 0.98f, 0.42f), new Color(0.96f, 0.30f, 0.92f, 0.95f), f);
                    float rPulse = ringScale * Mathf.Lerp(0.75f, 1.02f, f);
                    ringGo.transform.localScale = new Vector3(rPulse, rPulse * 0.68f, 1f);
                    yield return null;
                }

                Destroy(ringGo);
                Destroy(metGo);

                // Impact damage check (reduced by Poison / Elemental Ward Immunity!)
                ArenPlayerController player = ArenPlayerController.Instance;
                if (player != null && !player.IsDead && Vector2.Distance(player.transform.position, transform.position) <= radius * 0.92f)
                {
                    bool pImmune = PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasPoisonImmunity;
                    bool fImmune = PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasFireImmunity;
                    if (!(pImmune && fImmune))
                    {
                        int finalImpact = (pImmune || fImmune) ? Mathf.Max(1, Mathf.RoundToInt(impactDmg * 0.5f)) : impactDmg;
                        Vector2 kb = ((Vector2)player.transform.position - (Vector2)transform.position);
                        kb = kb.sqrMagnitude > 0.01f ? kb.normalized : Vector2.down;
                        player.TakeDamage(finalImpact, kb * (pImmune ? 2.6f : 5.2f));
                    }
                }

                // Leave brief bubbling toxic spore puddle (2.6s)
                GameObject pudGo = new GameObject("SporePuddle");
                pudGo.transform.SetParent(transform, false);
                SpriteRenderer pudSr = pudGo.AddComponent<SpriteRenderer>();
                pudSr.sprite = puddleSp != null ? puddleSp : ringSp;
                pudSr.sharedMaterial = GetUnlitMat();
                pudSr.sortingLayerName = "GroundDetail";
                pudSr.sortingOrder = 7;
                float pScale = Mathf.Clamp(radius * 0.88f, 0.75f, 1.45f);
                pudGo.transform.localScale = new Vector3(pScale, pScale, 1f);

                float life = 2.65f;
                float elapsed = 0f;
                float tickCd = 0.55f;
                while (elapsed < life)
                {
                    elapsed += Time.deltaTime;
                    tickCd -= Time.deltaTime;
                    float fade = elapsed > life - 0.55f ? Mathf.Clamp01((life - elapsed) / 0.55f) : 1f;
                    float breathe = 1f + 0.05f * Mathf.Sin(elapsed * 7.5f);
                    pudGo.transform.localScale = new Vector3(pScale * breathe, pScale * (2f - breathe), 1f);
                    pudSr.color = new Color(1f, 1f, 1f, 0.84f * fade);

                    if (tickCd <= 0f && fade > 0.35f)
                    {
                        tickCd = 0.65f;
                        ArenPlayerController p = ArenPlayerController.Instance;
                        if (p != null && !p.IsDead && Vector2.Distance(p.transform.position, transform.position) <= radius * 0.78f)
                        {
                            if (!(PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasPoisonImmunity))
                            {
                                p.TakeDamage(puddleDmg, Vector2.zero);
                            }
                        }
                    }
                    yield return null;
                }

                Destroy(gameObject);
            }
        }

        // =====================================================================
        // 3. Branch Sweep Cone Telegraph & Sweeping Slash Wave
        // =====================================================================
        private sealed class ConeTelegraphRunner : MonoBehaviour
        {
            public void Launch(Vector2 dir, float range, float arcDeg, float duration, Color color, Sprite ringSp)
            {
                StartCoroutine(RunRoutine(dir, range, arcDeg, duration, color, ringSp));
            }

            private IEnumerator RunRoutine(Vector2 dir, float range, float arcDeg, float duration, Color color, Sprite ringSp)
            {
                SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = ringSp;
                sr.sharedMaterial = GetUnlitMat();
                sr.sortingLayerName = "GroundDetail";
                sr.sortingOrder = 8;

                Vector2 nd = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
                transform.position += (Vector3)(nd * (range * 0.42f));
                float sc = (range * 1.45f) / 4.0f;
                transform.localScale = new Vector3(sc, sc * 0.72f, 1f);

                float t = 0f;
                while (t < duration)
                {
                    t += Time.deltaTime;
                    float f = Mathf.Clamp01(t / Mathf.Max(0.05f, duration));
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 22f);
                    sr.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.32f, 0.90f, f) + 0.10f * pulse);
                    yield return null;
                }
                Destroy(gameObject);
            }
        }

        private sealed class BranchCleaveWaveRunner : MonoBehaviour
        {
            public void Launch(Vector2 dir, float range, Sprite cleaveSp, Color tint)
            {
                StartCoroutine(RunRoutine(dir, range, cleaveSp, tint));
            }

            private IEnumerator RunRoutine(Vector2 dir, float range, Sprite cleaveSp, Color tint)
            {
                SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = cleaveSp;
                sr.sharedMaterial = GetAdditiveMat();
                sr.sortingLayerName = "Props_High";
                sr.sortingOrder = 6;

                Vector2 nd = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
                float angle = Mathf.Atan2(nd.y, nd.x) * Mathf.Rad2Deg - 90f;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);

                Vector3 startPos = transform.position + (Vector3)(nd * 0.65f);
                Vector3 endPos = transform.position + (Vector3)(nd * (range * 0.90f));
                float baseSc = Mathf.Clamp(range * 0.24f, 0.74f, 1.24f);

                float dur = 0.26f;
                float t = 0f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float f = Mathf.Clamp01(t / dur);
                    transform.position = Vector3.Lerp(startPos, endPos, Mathf.Sin(f * Mathf.PI * 0.5f));
                    transform.localScale = new Vector3(baseSc * Mathf.Lerp(0.75f, 1.28f, f), baseSc * Mathf.Lerp(0.65f, 1.10f, f), 1f);
                    sr.color = new Color(tint.r, tint.g, tint.b, (1f - f) * 0.96f);
                    yield return null;
                }
                Destroy(gameObject);
            }
        }

        // =====================================================================
        // 4. Radiant Shockwave Burst & Sword Resonance Energy Stream
        // =====================================================================
        private sealed class ShockwaveBurstRunner : MonoBehaviour
        {
            public void Launch(float maxScale, float duration, Color color, Sprite burstSp)
            {
                StartCoroutine(RunRoutine(maxScale, duration, color, burstSp));
            }

            private IEnumerator RunRoutine(float maxScale, float duration, Color color, Sprite burstSp)
            {
                SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = burstSp;
                sr.sharedMaterial = GetAdditiveMat();
                sr.sortingLayerName = "Props_High";
                sr.sortingOrder = 8;

                float t = 0f;
                while (t < duration)
                {
                    t += Time.unscaledDeltaTime;
                    float f = Mathf.Clamp01(t / Mathf.Max(0.05f, duration));
                    float sc = Mathf.Lerp(0.25f, maxScale, 1f - Mathf.Pow(1f - f, 2.2f));
                    transform.localScale = new Vector3(sc, sc * 0.72f, 1f);
                    transform.Rotate(0f, 0f, 45f * Time.unscaledDeltaTime);
                    sr.color = new Color(color.r, color.g, color.b, (1f - f) * color.a);
                    yield return null;
                }
                Destroy(gameObject);
            }
        }

        private sealed class ResonanceStreamRunner : MonoBehaviour
        {
            public void Launch(Vector3 fromPos, Transform target, float duration, Sprite orbSp, Sprite burstSp)
            {
                StartCoroutine(RunRoutine(fromPos, target, duration, orbSp, burstSp));
            }

            private IEnumerator RunRoutine(Vector3 fromPos, Transform target, float duration, Sprite orbSp, Sprite burstSp)
            {
                Chapter2AwakeningVfxLibrary lib = Chapter2AwakeningVfxLibrary.LoadOptional();
                Sprite wispSp = lib != null && lib.energyWisp != null ? lib.energyWisp : (orbSp != null ? orbSp : burstSp);
                Sprite leafEm = lib != null ? lib.spiritLeafEmerald : null;
                Sprite leafAu = lib != null ? lib.spiritLeafGold : null;

                const int wispCount = 12;
                Transform[] wisps = new Transform[wispCount];
                SpriteRenderer[] srs = new SpriteRenderer[wispCount];
                Vector3[] prevPos = new Vector3[wispCount];
                float[] phases = new float[wispCount];
                bool[] isLeaf = new bool[wispCount];

                for (int i = 0; i < wispCount; i++)
                {
                    bool leaf = (i % 3 == 2) && leafEm != null;
                    isLeaf[i] = leaf;
                    GameObject o = new GameObject($"ResonanceWisp_{i}");
                    o.transform.SetParent(transform, false);
                    SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
                    sr.sprite = leaf ? ((i % 2 == 0) ? leafEm : (leafAu ?? leafEm)) : wispSp;
                    sr.sharedMaterial = GetAdditiveMat();
                    sr.sortingLayerName = "Props_High";
                    sr.sortingOrder = 10;
                    sr.color = (i % 2 == 0) ? new Color(0.42f, 1.0f, 0.78f, 0.96f) : new Color(1.0f, 0.92f, 0.56f, 0.94f);
                    o.transform.localScale = leaf ? Vector3.one * 0.30f : new Vector3(0.48f, 0.34f, 1f);
                    wisps[i] = o.transform;
                    srs[i] = sr;
                    prevPos[i] = fromPos;
                    phases[i] = i / (float)wispCount;
                }

                float t = 0f;
                bool finalBurstFired = false;
                while (t < duration)
                {
                    t += Time.unscaledDeltaTime;
                    float globalF = Mathf.Clamp01(t / Mathf.Max(0.1f, duration));
                    Vector3 dst = target != null ? target.position + new Vector3(0f, 0.55f, 0f) : fromPos + Vector3.down * 6f;

                    for (int i = 0; i < wispCount; i++)
                    {
                        float f = Mathf.Clamp01((globalF * 1.40f) - phases[i] * 0.40f);
                        float ease = f * f * (3f - 2f * f);
                        Vector3 baseP = Vector3.Lerp(fromPos, dst, ease);
                        float sideSign = (i % 2 == 0) ? 1f : -1f;
                        float arc = Mathf.Sin(f * Mathf.PI) * (1.55f + (i % 3) * 0.38f) * sideSign;
                        Vector3 perp = new Vector3(-(dst - fromPos).y, (dst - fromPos).x, 0f).normalized;
                        Vector3 curP = baseP + perp * arc + new Vector3(0f, Mathf.Sin(f * Mathf.PI) * 1.25f, 0f);

                        if (isLeaf[i])
                        {
                            wisps[i].Rotate(0f, 0f, sideSign * 220f * Time.unscaledDeltaTime);
                        }
                        else
                        {
                            Vector3 delta = curP - prevPos[i];
                            if (delta.sqrMagnitude > 0.0001f)
                            {
                                float ang = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                                wisps[i].rotation = Quaternion.Euler(0f, 0f, ang);
                            }
                        }

                        wisps[i].position = curP;
                        prevPos[i] = curP;
                        if (srs[i] != null)
                        {
                            Color c = srs[i].color;
                            c.a = Mathf.Sin(f * Mathf.PI) * 0.96f;
                            srs[i].color = c;
                        }
                    }

                    if (!finalBurstFired && globalF >= 0.80f)
                    {
                        finalBurstFired = true;
                        SpawnPurifyBloom(dst, new Color(0.42f, 1.0f, 0.80f, 1f), new Color(1.0f, 0.92f, 0.54f, 1f), 1.35f);
                        GameAudioManager.Instance?.PlayAltarSwordPull();
                    }
                    yield return null;
                }

                Destroy(gameObject);
            }
        }

        // =====================================================================
        // 5. Centerpiece Root Seal Awakening Spectacle (Cathedral Beam + Botanical Mandala + Spirit Leaves)
        // =====================================================================
        private sealed class RootSealAwakeningRunner : MonoBehaviour
        {
            public void Launch(float duration)
            {
                StartCoroutine(RunRoutine(duration));
            }

            private IEnumerator RunRoutine(float duration)
            {
                Chapter2AwakeningVfxLibrary lib = Chapter2AwakeningVfxLibrary.LoadOptional();
                if (lib == null)
                {
                    Destroy(gameObject);
                    yield break;
                }

                Material addMat = GetAdditiveMat();

                // 1. Sky-Piercing Emerald-Gold Cathedral Light Pillar erupting into the Ancient Tree canopy!
                SpriteRenderer pillarSr = CreateAddChild(transform, "SacredSkyPillar", lib.sacredPillar, addMat, "Props_High", 8, new Vector3(0f, -0.35f, 0f));

                // 2. Blooming 7-Petal Lotus Light Crown cradling the pillar base!
                SpriteRenderer crownSr = CreateAddChild(transform, "LotusPetalCrown", lib.petalCrown, addMat, "Props_High", 9, new Vector3(0f, -0.25f, 0f));

                // 3. Twin Counter-Rotating Sacred Botanical Leaf-Rune Mandalas in 3/4 perspective on the sanctuary floor!
                GameObject mandalaWrapA = new GameObject("BotanicalMandalaWrap_A");
                mandalaWrapA.transform.SetParent(transform, false);
                mandalaWrapA.transform.localPosition = new Vector3(0f, -0.30f, 0f);
                mandalaWrapA.transform.localScale = new Vector3(1.0f, 0.62f, 1f);
                SpriteRenderer mandalaSrA = CreateAddChild(mandalaWrapA.transform, "MandalaA", lib.botanicalMandala, addMat, "GroundDetail", 11, Vector3.zero);

                GameObject mandalaWrapB = new GameObject("BotanicalMandalaWrap_B");
                mandalaWrapB.transform.SetParent(transform, false);
                mandalaWrapB.transform.localPosition = new Vector3(0f, -0.30f, 0f);
                mandalaWrapB.transform.localScale = new Vector3(1.0f, 0.62f, 1f);
                SpriteRenderer mandalaSrB = CreateAddChild(mandalaWrapB.transform, "MandalaB", lib.botanicalMandala, addMat, "GroundDetail", 12, Vector3.zero);

                // 4. Razor-Sharp 8-Pointed Crystalline Starlight Flare gleaming over the revived Heart Crystal!
                SpriteRenderer flareSr = CreateAddChild(transform, "StarlightFlare", lib.starlightFlare, addMat, "Props_High", 11, new Vector3(0f, 0.55f, 0f));

                // 5. 24 Swirling Double-Helix Spirit Leaves ascending & fanning across the sanctuary!
                const int leafCount = 24;
                Transform[] leaves = new Transform[leafCount];
                SpriteRenderer[] leafSrs = new SpriteRenderer[leafCount];
                float[] lPhase = new float[leafCount];
                float[] lRadius = new float[leafCount];
                float[] lSpeed = new float[leafCount];
                float[] lHeight = new float[leafCount];

                for (int i = 0; i < leafCount; i++)
                {
                    Sprite lsp = (i % 2 == 0) ? lib.spiritLeafEmerald : (lib.spiritLeafGold ?? lib.spiritLeafEmerald);
                    SpriteRenderer lsr = CreateAddChild(transform, $"SpiritLeaf_{i:00}", lsp, addMat, "Props_High", 10, Vector3.zero);
                    leaves[i] = lsr.transform;
                    leafSrs[i] = lsr;
                    lPhase[i] = (i / (float)leafCount) * Mathf.PI * 2f;
                    lRadius[i] = 0.75f + (i % 4) * 0.65f;
                    lSpeed[i] = (i % 2 == 0 ? 1f : -1f) * (2.4f + (i % 3) * 0.55f);
                    lHeight[i] = 3.8f + (i % 5) * 1.15f;
                    leaves[i].localScale = Vector3.one * (0.24f + (i % 3) * 0.08f);
                }

                float t = 0f;
                while (t < duration)
                {
                    t += Time.unscaledDeltaTime;
                    float f = Mathf.Clamp01(t / Mathf.Max(0.2f, duration));
                    float openEase = 1f - Mathf.Pow(1f - Mathf.Clamp01(f / 0.22f), 2.6f);
                    float tailFade = f > 0.68f ? 1f - Mathf.Clamp01((f - 0.68f) / 0.32f) : 1f;
                    float shimmer = 0.88f + 0.12f * Mathf.Sin(t * 11f);

                    if (pillarSr != null)
                    {
                        float pW = Mathf.Lerp(0.18f, 1.18f, openEase) * (0.94f + 0.06f * Mathf.Sin(t * 9f));
                        float pH = Mathf.Lerp(0.25f, 1.66f, openEase);
                        pillarSr.transform.localScale = new Vector3(pW, pH, 1f);
                        pillarSr.color = new Color(0.56f, 0.98f, 0.78f, openEase * tailFade * shimmer * 0.74f);
                    }

                    if (crownSr != null)
                    {
                        float cW = Mathf.Lerp(0.35f, 1.48f, openEase);
                        float cH = Mathf.Lerp(0.20f, 1.28f, openEase) * (0.92f + 0.08f * Mathf.Sin(t * 6.5f));
                        crownSr.transform.localScale = new Vector3(cW, cH, 1f);
                        crownSr.color = new Color(1.0f, 0.90f, 0.56f, openEase * tailFade * 0.74f);
                    }

                    if (mandalaSrA != null)
                    {
                        float mScA = Mathf.Lerp(0.30f, 1.92f, 1f - Mathf.Pow(1f - f, 2.0f));
                        mandalaSrA.transform.localScale = Vector3.one * mScA;
                        mandalaSrA.transform.Rotate(0f, 0f, 28f * Time.unscaledDeltaTime);
                        mandalaSrA.color = new Color(0.36f, 0.96f, 0.72f, openEase * tailFade * 0.76f);
                    }

                    if (mandalaSrB != null)
                    {
                        float mScB = Mathf.Lerp(0.22f, 1.42f, openEase) * (0.96f + 0.04f * Mathf.Sin(t * 7f));
                        mandalaSrB.transform.localScale = Vector3.one * mScB;
                        mandalaSrB.transform.Rotate(0f, 0f, -42f * Time.unscaledDeltaTime);
                        mandalaSrB.color = new Color(1.0f, 0.88f, 0.44f, openEase * tailFade * 0.70f);
                    }

                    if (flareSr != null)
                    {
                        float flSc = Mathf.Lerp(0.20f, 1.56f, openEase) * (0.86f + 0.20f * Mathf.Sin(t * 10f));
                        flareSr.transform.localScale = Vector3.one * flSc;
                        flareSr.transform.Rotate(0f, 0f, 18f * Time.unscaledDeltaTime);
                        flareSr.color = new Color(1.0f, 0.94f, 0.68f, openEase * tailFade * 0.78f);
                    }

                    for (int i = 0; i < leafCount; i++)
                    {
                        if (leaves[i] == null || leafSrs[i] == null) continue;
                        float lf = Mathf.Clamp01((f * 1.25f) - (i % 6) * 0.04f);
                        float ang = lPhase[i] + t * lSpeed[i];
                        float rad = Mathf.Lerp(0.35f, lRadius[i] * 2.15f, lf);
                        float lx = Mathf.Cos(ang) * rad;
                        float ly = Mathf.Sin(ang) * rad * 0.42f + lf * lHeight[i];
                        leaves[i].localPosition = new Vector3(lx, ly, 0f);
                        leaves[i].Rotate(0f, 0f, lSpeed[i] * 75f * Time.unscaledDeltaTime);
                        float la = Mathf.Sin(lf * Mathf.PI) * tailFade;
                        leafSrs[i].color = new Color(1f, 1f, 1f, la * 0.95f);
                    }

                    yield return null;
                }

                Destroy(gameObject);
            }
        }

        private sealed class PurifyBloomRunner : MonoBehaviour
        {
            public void Launch(Color primaryCol, Color secondaryCol, float duration)
            {
                StartCoroutine(RunRoutine(primaryCol, secondaryCol, duration));
            }

            private IEnumerator RunRoutine(Color primaryCol, Color secondaryCol, float duration)
            {
                Chapter2AwakeningVfxLibrary lib = Chapter2AwakeningVfxLibrary.LoadOptional();
                if (lib == null)
                {
                    Destroy(gameObject);
                    yield break;
                }

                Material addMat = GetAdditiveMat();
                SpriteRenderer mandalaSr = CreateAddChild(transform, "BloomMandala", lib.botanicalMandala, addMat, "Props_High", 8, Vector3.zero);
                SpriteRenderer flareSr = CreateAddChild(transform, "BloomStarlight", lib.starlightFlare, addMat, "Props_High", 9, Vector3.zero);

                const int leafCount = 10;
                Transform[] leaves = new Transform[leafCount];
                SpriteRenderer[] leafSrs = new SpriteRenderer[leafCount];
                Vector2[] dirs = new Vector2[leafCount];
                for (int i = 0; i < leafCount; i++)
                {
                    Sprite lsp = (i % 2 == 0) ? lib.spiritLeafEmerald : (lib.spiritLeafGold ?? lib.spiritLeafEmerald);
                    SpriteRenderer lsr = CreateAddChild(transform, $"BloomLeaf_{i}", lsp, addMat, "Props_High", 10, Vector3.zero);
                    leaves[i] = lsr.transform;
                    leafSrs[i] = lsr;
                    float a = (i / (float)leafCount) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                    dirs[i] = new Vector2(Mathf.Cos(a) * Random.Range(1.6f, 2.8f), Mathf.Sin(a) * Random.Range(0.9f, 1.8f) + 1.4f);
                    leaves[i].localScale = Vector3.one * Random.Range(0.22f, 0.34f);
                }

                float t = 0f;
                while (t < duration)
                {
                    t += Time.unscaledDeltaTime;
                    float f = Mathf.Clamp01(t / Mathf.Max(0.1f, duration));
                    float ease = 1f - Mathf.Pow(1f - f, 2.4f);
                    float alpha = (1f - f) * Mathf.Clamp01(f / 0.14f);

                    if (mandalaSr != null)
                    {
                        float ms = Mathf.Lerp(0.24f, 1.28f, ease);
                        mandalaSr.transform.localScale = new Vector3(ms, ms * 0.72f, 1f);
                        mandalaSr.transform.Rotate(0f, 0f, 42f * Time.unscaledDeltaTime);
                        mandalaSr.color = new Color(primaryCol.r, primaryCol.g, primaryCol.b, alpha * 0.90f);
                    }
                    if (flareSr != null)
                    {
                        float fs = Mathf.Lerp(0.32f, 1.55f, ease);
                        flareSr.transform.localScale = Vector3.one * fs;
                        flareSr.transform.Rotate(0f, 0f, -26f * Time.unscaledDeltaTime);
                        flareSr.color = new Color(secondaryCol.r, secondaryCol.g, secondaryCol.b, (1f - f) * 0.98f);
                    }
                    for (int i = 0; i < leafCount; i++)
                    {
                        if (leaves[i] == null || leafSrs[i] == null) continue;
                        leaves[i].localPosition = (Vector3)(dirs[i] * ease);
                        leaves[i].Rotate(0f, 0f, (i % 2 == 0 ? 180f : -180f) * Time.unscaledDeltaTime);
                        leafSrs[i].color = new Color(secondaryCol.r, secondaryCol.g, secondaryCol.b, (1f - f) * 0.95f);
                    }
                    yield return null;
                }
                Destroy(gameObject);
            }
        }

        private static SpriteRenderer CreateAddChild(Transform parent, string name, Sprite sp, Material mat, string layer, int order, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = mat;
            sr.sortingLayerName = layer;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
