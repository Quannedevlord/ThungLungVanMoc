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

                // Impact damage check
                ArenPlayerController player = ArenPlayerController.Instance;
                if (player != null && !player.IsDead && Vector2.Distance(player.transform.position, transform.position) <= radius * 0.92f)
                {
                    Vector2 kb = ((Vector2)player.transform.position - (Vector2)transform.position);
                    kb = kb.sqrMagnitude > 0.01f ? kb.normalized : Vector2.down;
                    player.TakeDamage(impactDmg, kb * 5.2f);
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
                            p.TakeDamage(puddleDmg, Vector2.zero);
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
                const int orbCount = 9;
                Transform[] orbs = new Transform[orbCount];
                SpriteRenderer[] srs = new SpriteRenderer[orbCount];
                float[] phases = new float[orbCount];

                for (int i = 0; i < orbCount; i++)
                {
                    GameObject o = new GameObject($"ResonanceOrb_{i}");
                    o.transform.SetParent(transform, false);
                    SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
                    sr.sprite = orbSp != null ? orbSp : burstSp;
                    sr.sharedMaterial = GetAdditiveMat();
                    sr.sortingLayerName = "Props_High";
                    sr.sortingOrder = 9;
                    sr.color = (i % 2 == 0) ? new Color(0.36f, 1.0f, 0.78f, 0.95f) : new Color(1.0f, 0.92f, 0.56f, 0.92f);
                    o.transform.localScale = Vector3.one * (0.28f + (i % 3) * 0.08f);
                    orbs[i] = o.transform;
                    srs[i] = sr;
                    phases[i] = i / (float)orbCount;
                }

                float t = 0f;
                bool finalBurstFired = false;
                while (t < duration)
                {
                    t += Time.unscaledDeltaTime;
                    float globalF = Mathf.Clamp01(t / Mathf.Max(0.1f, duration));
                    Vector3 dst = target != null ? target.position + new Vector3(0f, 0.55f, 0f) : fromPos + Vector3.down * 6f;

                    for (int i = 0; i < orbCount; i++)
                    {
                        float f = Mathf.Clamp01((globalF * 1.35f) - phases[i] * 0.35f);
                        Vector3 baseP = Vector3.Lerp(fromPos, dst, f * f * (3f - 2f * f));
                        float arc = Mathf.Sin(f * Mathf.PI) * 1.85f * ((i % 2 == 0) ? 1f : -1f);
                        Vector3 perp = new Vector3(-(dst - fromPos).y, (dst - fromPos).x, 0f).normalized;
                        orbs[i].position = baseP + perp * arc + new Vector3(0f, Mathf.Sin(f * Mathf.PI) * 1.1f, 0f);
                        if (srs[i] != null)
                        {
                            Color c = srs[i].color;
                            c.a = Mathf.Sin(f * Mathf.PI) * 0.95f;
                            srs[i].color = c;
                        }
                    }

                    if (!finalBurstFired && globalF >= 0.80f && burstSp != null)
                    {
                        finalBurstFired = true;
                        SpawnShockwaveBurst(dst, 2.4f, 0.85f, new Color(0.42f, 1.0f, 0.80f, 0.95f), burstSp);
                        GameAudioManager.Instance?.PlayAltarSwordPull();
                    }
                    yield return null;
                }

                Destroy(gameObject);
            }
        }
    }
}
