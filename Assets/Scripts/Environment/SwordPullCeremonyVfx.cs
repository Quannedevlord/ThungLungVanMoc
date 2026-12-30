using System;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Multi-layered crisp pixel-art VFX for:
    /// 1. The legendary Ancient Sword Altar extraction ceremony on Map 1B:
    ///    - Phase 1 (0.00-0.54s): Stone unseal tremor, rising sacred rune circle, levitating Ancient Sword, converging motes, surging cyan-gold altar light
    ///    - Phase 2 (0.54-0.96s): Towering Holy Light Pillar, double concentric cyan+gold rune shockwaves, 8-point starburst flare, 18 radiant sparks, impact hitstop &amp; shake
    ///    - Phase 3 (0.96-1.36s): Glowing blade arcs smoothly into Aren's hand trailing stardust -> attunement ring burst!
    /// 2. Crisp 4-point steel glint sparkle whenever Aren draws the sword in combat!
    /// </summary>
    public sealed class SwordPullCeremonyVfx : MonoBehaviour
    {
        private static Sprite _holyPillarSprite;
        private static Sprite _sacredRingSprite;
        private static Sprite _starFlareSprite;
        private static Sprite _glintSprite;
        private static Material _unlitMat;

        private static readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private static readonly List<Sprite> _ownedSprites = new List<Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _holyPillarSprite = null;
            _sacredRingSprite = null;
            _starFlareSprite = null;
            _glintSprite = null;
            _unlitMat = null;
            _ownedTextures.Clear();
            _ownedSprites.Clear();
        }

        internal static Material UnlitMat
        {
            get
            {
                if (_unlitMat == null)
                {
                    Shader s = Shader.Find("Sprites/Default");
                    if (s != null) _unlitMat = new Material(s);
                }
                return _unlitMat;
            }
        }

        internal static Sprite HolyPillarSprite => _holyPillarSprite != null ? _holyPillarSprite : (_holyPillarSprite = BuildHolyPillarSprite(48, 128));
        internal static Sprite SacredRingSprite => _sacredRingSprite != null ? _sacredRingSprite : (_sacredRingSprite = BuildSacredRingSprite(96));
        internal static Sprite StarFlareSprite => _starFlareSprite != null ? _starFlareSprite : (_starFlareSprite = BuildStarFlareSprite(48));
        internal static Sprite GlintSprite => _glintSprite != null ? _glintSprite : (_glintSprite = BuildGlintSprite(16));

        public static SwordPullCeremonyVfx PlayAltarCeremony(
            Vector3 altarPos,
            Sprite swordSprite,
            Light2D altarLight,
            Animator altarVfxAnimator,
            ArenPlayerController player,
            Action onSwordAttuned)
        {
            GameObject go = new GameObject("VFX_SwordPull_Ceremony");
            go.transform.position = altarPos;
            SwordPullCeremonyVfx vfx = go.AddComponent<SwordPullCeremonyVfx>();
            vfx.Begin(altarPos, swordSprite, altarLight, altarVfxAnimator, player, onSwordAttuned);
            return vfx;
        }

        public static void SpawnCombatDrawGlint(Vector3 worldPos, Vector2 facingDir)
        {
            GameObject go = new GameObject("VFX_CombatSwordDrawGlint");
            go.transform.position = worldPos;
            CombatDrawGlintRunner runner = go.AddComponent<CombatDrawGlintRunner>();
            runner.Init(facingDir, GlintSprite, UnlitMat);
        }

        private Vector3 _altarPos;
        private Light2D _altarLight;
        private Animator _altarVfxAnim;
        private ArenPlayerController _player;
        private Action _onSwordAttuned;
        private bool _attunementInvoked;

        private SpriteRenderer _swordSr;
        private SpriteRenderer _swordGlowSr;
        private SpriteRenderer _groundRingSr;
        private SpriteRenderer _pillarSr;
        private SpriteRenderer _starFlareSr;
        private SpriteRenderer _waveOuterSr;
        private SpriteRenderer _waveInnerSr;

        private Transform[] _sparks;
        private SpriteRenderer[] _sparkSrs;
        private Vector2[] _sparkDirs;
        private float[] _sparkSpeeds;

        private float _elapsed;
        private bool _climaxFired;
        private float _trailSpawnTimer;
        private Vector3 _swordClimaxPos;

        private const float Phase1End = 0.54f;
        private const float Phase2End = 0.96f;
        private const float TotalDuration = 1.38f;

        private void Begin(
            Vector3 altarPos,
            Sprite swordSprite,
            Light2D altarLight,
            Animator altarVfxAnimator,
            ArenPlayerController player,
            Action onSwordAttuned)
        {
            _altarPos = altarPos;
            _altarLight = altarLight;
            _altarVfxAnim = altarVfxAnimator;
            _player = player;
            _onSwordAttuned = onSwordAttuned;

            Material mat = UnlitMat;

            // 1. Sacred rotating rune magic circle on the octagonal dais (Props_Low below characters)
            GameObject ringGo = new GameObject("SacredDaisRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            _groundRingSr = ringGo.AddComponent<SpriteRenderer>();
            _groundRingSr.sprite = SacredRingSprite;
            _groundRingSr.sharedMaterial = mat;
            _groundRingSr.sortingLayerName = "Props_Low";
            _groundRingSr.sortingOrder = 12;
            _groundRingSr.color = new Color(0.48f, 0.96f, 0.96f, 0f);

            // 2. Floating radiant Ancient Sword rising out of the stone pedestal!
            if (swordSprite != null)
            {
                GameObject swordGo = new GameObject("LevitatingAncientSword");
                swordGo.transform.SetParent(transform, false);
                swordGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                _swordSr = swordGo.AddComponent<SpriteRenderer>();
                _swordSr.sprite = swordSprite;
                _swordSr.sharedMaterial = mat;
                _swordSr.sortingLayerName = "AtmosphereFX";
                _swordSr.sortingOrder = 14;
                _swordSr.color = Color.white;

                // Soft glowing cyan-gold flare nestled behind the rising sword
                GameObject glowGo = new GameObject("BladeHaloFlare");
                glowGo.transform.SetParent(swordGo.transform, false);
                _swordGlowSr = glowGo.AddComponent<SpriteRenderer>();
                _swordGlowSr.sprite = StarFlareSprite;
                _swordGlowSr.sharedMaterial = mat;
                _swordGlowSr.sortingLayerName = "AtmosphereFX";
                _swordGlowSr.sortingOrder = 13;
                _swordGlowSr.color = new Color(0.68f, 0.98f, 1.0f, 0.75f);
                glowGo.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            }

            // 3. Towering Holy Light Pillar (activates at Phase 2 Climax!)
            GameObject pillarGo = new GameObject("HolyLightPillar");
            pillarGo.transform.SetParent(transform, false);
            pillarGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            _pillarSr = pillarGo.AddComponent<SpriteRenderer>();
            _pillarSr.sprite = HolyPillarSprite;
            _pillarSr.sharedMaterial = mat;
            _pillarSr.sortingLayerName = "AtmosphereFX";
            _pillarSr.sortingOrder = 12;
            _pillarSr.color = new Color(1f, 0.96f, 0.80f, 0f);
            pillarGo.transform.localScale = new Vector3(0.4f, 0.2f, 1f);

            // 4. Blazing 8-point Starburst Flare at Climax!
            GameObject flareGo = new GameObject("ResonanceStarburst");
            flareGo.transform.SetParent(transform, false);
            flareGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            _starFlareSr = flareGo.AddComponent<SpriteRenderer>();
            _starFlareSr.sprite = StarFlareSprite;
            _starFlareSr.sharedMaterial = mat;
            _starFlareSr.sortingLayerName = "AtmosphereFX";
            _starFlareSr.sortingOrder = 15;
            _starFlareSr.color = new Color(1f, 0.96f, 0.78f, 0f);

            // 5. Dual concentric shockwave rings (cyan outer + gold inner)
            _waveOuterSr = CreateRingLayer("Shockwave_Cyan", mat, 13);
            _waveInnerSr = CreateRingLayer("Shockwave_Gold", mat, 14);

            // 6. 18 Converging -> Exploding starlight motes!
            const int sparkCount = 18;
            _sparks = new Transform[sparkCount];
            _sparkSrs = new SpriteRenderer[sparkCount];
            _sparkDirs = new Vector2[sparkCount];
            _sparkSpeeds = new float[sparkCount];
            for (int i = 0; i < sparkCount; i++)
            {
                float ang = (i / (float)sparkCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.12f, 0.12f);
                _sparkDirs[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                _sparkSpeeds[i] = UnityEngine.Random.Range(1.8f, 3.8f);

                GameObject spGo = new GameObject($"StarSpark_{i}");
                spGo.transform.SetParent(transform, false);
                SpriteRenderer sr = spGo.AddComponent<SpriteRenderer>();
                sr.sprite = GlintSprite;
                sr.sharedMaterial = mat;
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = 16;
                sr.color = (i % 3 == 0)
                    ? new Color(1.0f, 0.96f, 0.86f, 1f)
                    : (i % 2 == 0 ? new Color(0.45f, 0.98f, 0.96f, 1f) : new Color(1.0f, 0.86f, 0.42f, 1f));
                float s = UnityEngine.Random.Range(0.42f, 0.82f);
                spGo.transform.localScale = new Vector3(s, s, 1f);

                _sparks[i] = spGo.transform;
                _sparkSrs[i] = sr;
            }

            // Trigger pull_sparkle clip on Altar Animator & subtle initial stone-unseal tremor!
            if (_altarVfxAnim != null && _altarVfxAnim.isActiveAndEnabled &&
                _altarVfxAnim.HasState(0, Animator.StringToHash("pull_sparkle")))
            {
                _altarVfxAnim.Play("pull_sparkle", 0, 0f);
            }

            if (CombatFeelManager.Instance != null)
            {
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.08f, 0.36f);
            }
        }

        private SpriteRenderer CreateRingLayer(string name, Material mat, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SacredRingSprite;
            sr.sharedMaterial = mat;
            sr.sortingLayerName = "Props_Low";
            sr.sortingOrder = order;
            sr.color = new Color(1f, 1f, 1f, 0f);
            return sr;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;

            if (_elapsed < Phase1End)
            {
                UpdatePhase1_RisingUnseal(_elapsed / Phase1End, dt);
            }
            else if (_elapsed < Phase2End)
            {
                if (!_climaxFired) FirePhase2Climax();
                UpdatePhase2_ResonanceBurst((_elapsed - Phase1End) / (Phase2End - Phase1End), dt);
            }
            else if (_elapsed < TotalDuration)
            {
                if (!_climaxFired) FirePhase2Climax();
                UpdatePhase3_AttuneToAren((_elapsed - Phase2End) / (TotalDuration - Phase2End), dt);
            }
            else
            {
                FinishCeremony();
            }
        }

        private void UpdatePhase1_RisingUnseal(float t, float dt)
        {
            float ease = 1f - (1f - t) * (1f - t);

            // Rotating dais rune ring expanding & brightening
            if (_groundRingSr != null)
            {
                float d = Mathf.Lerp(0.85f, 2.35f, ease);
                _groundRingSr.transform.localScale = new Vector3(d, d * 0.78f, 1f);
                _groundRingSr.transform.Rotate(0f, 0f, 135f * dt);
                _groundRingSr.color = Color.Lerp(new Color(0.42f, 0.96f, 0.94f, 0.25f), new Color(1.0f, 0.90f, 0.56f, 0.95f), t);
            }

            // Levitating Ancient Sword sliding straight upward out of stone with subtle tension tremble!
            if (_swordSr != null)
            {
                float jitterX = Mathf.Sin(_elapsed * 52f) * 0.025f * (1f - t * 0.7f);
                float riseY = Mathf.Lerp(0.72f, 1.68f, ease);
                _swordSr.transform.localPosition = new Vector3(jitterX, riseY, 0f);
                float s = Mathf.Lerp(1.0f, 1.16f, ease);
                _swordSr.transform.localScale = new Vector3(s, s, 1f);
                _swordClimaxPos = _swordSr.transform.position;

                if (_swordGlowSr != null)
                {
                    float g = Mathf.Lerp(0.55f, 1.35f, t);
                    _swordGlowSr.transform.localScale = new Vector3(g, g, 1f);
                    _swordGlowSr.transform.Rotate(0f, 0f, -90f * dt);
                    _swordGlowSr.color = new Color(0.88f, 0.98f, 1.0f, Mathf.Lerp(0.35f, 0.95f, t));
                }
            }

            // Converging spiral starlight motes drawing into the rising blade!
            for (int i = 0; i < _sparks.Length; i++)
            {
                if (_sparks[i] == null) continue;
                float r = Mathf.Lerp(1.55f, 0.18f, ease);
                float ang = Mathf.Atan2(_sparkDirs[i].y, _sparkDirs[i].x) + _elapsed * 3.8f;
                float y = Mathf.Lerp(0.20f, 1.55f, ease) + Mathf.Sin(ang * 2f) * 0.16f;
                _sparks[i].localPosition = new Vector3(Mathf.Cos(ang) * r, y, 0f);
                Color c = _sparkSrs[i].color;
                c.a = Mathf.Clamp01(t * 2.2f);
                _sparkSrs[i].color = c;
            }

            // Surge Altar PointLight2D toward blazing climax
            if (_altarLight != null)
            {
                _altarLight.intensity = Mathf.Lerp(0.62f, 2.35f, ease);
                _altarLight.pointLightOuterRadius = Mathf.Lerp(4.8f, 7.6f, ease);
                _altarLight.color = Color.Lerp(new Color(0.43f, 0.96f, 0.93f, 1f), new Color(1.0f, 0.95f, 0.72f, 1f), t * 0.65f);
            }
        }

        private void FirePhase2Climax()
        {
            _climaxFired = true;
            if (_swordSr != null) _swordClimaxPos = _swordSr.transform.position;

            if (_altarVfxAnim != null && _altarVfxAnim.isActiveAndEnabled &&
                _altarVfxAnim.HasState(0, Animator.StringToHash("resonance_burst")))
            {
                _altarVfxAnim.Play("resonance_burst", 0, 0f);
            }

            if (CombatFeelManager.Instance != null)
            {
                CombatFeelManager.Instance.TriggerHitstop(isHeavy: true);
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.18f, 0.24f);
            }
        }

        private void UpdatePhase2_ResonanceBurst(float t, float dt)
        {
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            // Towering Holy Light Pillar blasting skyward & gracefully tapering!
            if (_pillarSr != null)
            {
                float w = Mathf.Lerp(2.15f, 0.55f, t);
                float h = Mathf.Lerp(1.4f, 4.6f, easeOut);
                _pillarSr.transform.localScale = new Vector3(w, h, 1f);
                float a = t < 0.22f ? Mathf.Lerp(0.55f, 0.96f, t / 0.22f) : Mathf.Lerp(0.96f, 0.0f, (t - 0.22f) / 0.78f);
                _pillarSr.color = Color.Lerp(new Color(1.0f, 0.98f, 0.85f, a), new Color(0.45f, 0.96f, 0.96f, a), t);
            }

            // Blazing 8-point starburst flash at blade zenith
            if (_starFlareSr != null)
            {
                float fs = Mathf.Lerp(0.6f, 3.1f, easeOut);
                _starFlareSr.transform.localScale = new Vector3(fs, fs, 1f);
                _starFlareSr.transform.Rotate(0f, 0f, 75f * dt);
                float fa = Mathf.Clamp01(1f - t * t);
                _starFlareSr.color = new Color(1.0f, 0.96f, 0.78f, fa);
            }

            // Dual concentric shockwaves sweeping across the octagonal dais!
            if (_waveOuterSr != null)
            {
                float d = Mathf.Lerp(0.9f, 5.4f, easeOut);
                _waveOuterSr.transform.localScale = new Vector3(d, d * 0.78f, 1f);
                _waveOuterSr.color = new Color(0.44f, 0.98f, 0.96f, Mathf.Clamp01(1f - t) * 0.92f);
            }
            if (_waveInnerSr != null)
            {
                float d2 = Mathf.Lerp(0.6f, 3.8f, easeOut);
                _waveInnerSr.transform.localScale = new Vector3(d2, d2 * 0.78f, 1f);
                _waveInnerSr.transform.Rotate(0f, 0f, -120f * dt);
                _waveInnerSr.color = new Color(1.0f, 0.86f, 0.42f, Mathf.Clamp01(1f - t * 1.1f) * 0.95f);
            }

            // Fade base ground ring out smoothly
            if (_groundRingSr != null)
            {
                Color c = _groundRingSr.color;
                c.a = Mathf.Clamp01(1f - t * 1.2f);
                _groundRingSr.color = c;
            }

            // Hover glowing sword majestically at zenith
            if (_swordSr != null)
            {
                float bob = Mathf.Sin(t * Mathf.PI) * 0.12f;
                _swordSr.transform.localPosition = new Vector3(0f, 1.68f + bob, 0f);
                _swordClimaxPos = _swordSr.transform.position;
                if (_swordGlowSr != null)
                {
                    _swordGlowSr.transform.Rotate(0f, 0f, 160f * dt);
                    _swordGlowSr.color = new Color(1.0f, 0.96f, 0.80f, Mathf.Lerp(1.0f, 0.65f, t));
                }
            }

            // Explode 18 radiant starlight shards outward!
            for (int i = 0; i < _sparks.Length; i++)
            {
                if (_sparks[i] == null) continue;
                float dist = easeOut * _sparkSpeeds[i] * 0.85f;
                float lift = Mathf.Sin(t * Mathf.PI) * 0.45f;
                _sparks[i].localPosition = new Vector3(_sparkDirs[i].x * dist, 1.48f + _sparkDirs[i].y * dist * 0.78f + lift, 0f);
                Color c = _sparkSrs[i].color;
                c.a = Mathf.Clamp01(1f - t * 0.95f);
                _sparkSrs[i].color = c;
            }

            if (_altarLight != null)
            {
                _altarLight.intensity = Mathf.Lerp(2.45f, 1.15f, t);
            }
        }

        private void UpdatePhase3_AttuneToAren(float t, float dt)
        {
            // Hide phase 2 remnants cleanly
            if (_pillarSr != null) _pillarSr.color = Color.clear;
            if (_starFlareSr != null) _starFlareSr.color = Color.clear;
            if (_waveOuterSr != null) _waveOuterSr.color = Color.clear;
            if (_waveInnerSr != null) _waveInnerSr.color = Color.clear;

            // Arc glowing sword gracefully from zenith directly into Aren's hand!
            Vector3 targetPos = _player != null
                ? _player.transform.position + new Vector3(0f, 0.36f, 0f)
                : _altarPos + new Vector3(0f, 0.36f, 0f);

            if (_swordSr != null)
            {
                float smooth = t * t * (3f - 2f * t);
                Vector3 pos = Vector3.Lerp(_swordClimaxPos, targetPos, smooth);
                pos.y += Mathf.Sin(smooth * Mathf.PI) * 0.55f;
                _swordSr.transform.position = pos;
                _swordSr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -360f, smooth));
                float scale = Mathf.Lerp(1.16f, 0.52f, smooth);
                _swordSr.transform.localScale = new Vector3(scale, scale, 1f);

                _trailSpawnTimer -= dt;
                if (_trailSpawnTimer <= 0f)
                {
                    _trailSpawnTimer = 0.035f;
                    SpawnCombatDrawGlint(pos, Vector2.up);
                }
            }

            if (_altarLight != null)
            {
                _altarLight.intensity = Mathf.Lerp(1.15f, 0.18f, t);
                _altarLight.pointLightOuterRadius = Mathf.Lerp(7.0f, 3.2f, t);
            }
        }

        private void FinishCeremony()
        {
            if (!_attunementInvoked)
            {
                _attunementInvoked = true;
                if (_player != null)
                {
                    SpawnCombatDrawGlint(_player.transform.position + new Vector3(0f, 0.38f, 0f), Vector2.up);
                }
                _onSwordAttuned?.Invoke();
            }

            if (_altarLight != null)
            {
                _altarLight.intensity = 0.18f;
                _altarLight.pointLightOuterRadius = 3.2f;
            }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (!_attunementInvoked && Application.isPlaying)
            {
                _attunementInvoked = true;
                _onSwordAttuned?.Invoke();
            }
        }

        private static Sprite MakeSprite(Texture2D tex, Vector2 pivot, float ppu)
        {
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu, 0, SpriteMeshType.FullRect);
            _ownedTextures.Add(tex);
            _ownedSprites.Add(sp);
            return sp;
        }

        private static Sprite BuildHolyPillarSprite(int w, int h)
        {
            // Soft tapered volumetric sanctuary light shaft (Bilinear, smooth Gaussian horizontal fade -> ZERO rigid rectangle!)
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float halfX = (w - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                float vFade = Mathf.SmoothStep(0f, 0.16f, ny) * Mathf.Pow(Mathf.SmoothStep(1f, 0.08f, ny), 1.35f);
                float sigma = Mathf.Lerp(0.52f, 0.22f, Mathf.Pow(ny, 0.75f));
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs(x - halfX) / halfX;
                    float edgeClamp = Mathf.SmoothStep(1f, 0.45f, nx);
                    float core = Mathf.Exp(-(nx * nx) / (2f * (sigma * 0.45f) * (sigma * 0.45f)));
                    float outer = Mathf.Exp(-(nx * nx) / (2f * sigma * sigma));
                    float a = Mathf.Clamp01((core * 0.62f + outer * 0.44f) * vFade * edgeClamp);
                    if (a > 0.008f)
                    {
                        Color tint = Color.Lerp(new Color(0.435f, 0.839f, 0.702f, 1f), new Color(0.973f, 0.957f, 0.890f, 1f), Mathf.Clamp01(core * 0.85f + (1f - ny) * 0.2f));
                        tint.a = a;
                        cols[y * w + x] = tint;
                    }
                    else
                    {
                        cols[y * w + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(cols);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 48f, 0, SpriteMeshType.FullRect);
            _ownedTextures.Add(tex);
            _ownedSprites.Add(sp);
            return sp;
        }

        private static Sprite BuildSacredRingSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float rOuter = half - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    Color c = Color.clear;

                    if (Mathf.Abs(d - rOuter) <= 1.6f)
                    {
                        c = new Color(1f, 1f, 1f, 0.98f);
                    }
                    else if (Mathf.Abs(d - (rOuter - 6.5f)) <= 1.3f)
                    {
                        int seg = Mathf.FloorToInt(((ang + Mathf.PI) / (Mathf.PI * 2f)) * 16f);
                        if (seg % 2 == 0) c = new Color(1f, 1f, 1f, 0.88f);
                    }
                    else if (Mathf.Abs(d - (rOuter - 12f)) <= 1.0f)
                    {
                        c = new Color(1f, 1f, 1f, 0.58f);
                    }
                    else if (d < rOuter - 12f && d > 8f)
                    {
                        // 8-point sacred temple star spokes
                        float spoke = Mathf.Abs(Mathf.Sin(ang * 4f));
                        if (spoke > 0.965f) c = new Color(1f, 1f, 1f, 0.65f);
                    }

                    cols[y * size + x] = c;
                }
            }

            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildStarFlareSprite(int size)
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
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 0f;

                    // Crisp 4-point cardinal + subtle diagonal flare beams
                    float crossH = Mathf.Clamp01(1f - Mathf.Abs(dy) * 11f) * Mathf.Clamp01(1f - Mathf.Abs(dx));
                    float crossV = Mathf.Clamp01(1f - Mathf.Abs(dx) * 11f) * Mathf.Clamp01(1f - Mathf.Abs(dy));
                    float diag1 = Mathf.Clamp01(1f - Mathf.Abs(dx - dy) * 9f) * Mathf.Clamp01(1f - r * 1.35f) * 0.65f;
                    float diag2 = Mathf.Clamp01(1f - Mathf.Abs(dx + dy) * 9f) * Mathf.Clamp01(1f - r * 1.35f) * 0.65f;
                    float core = Mathf.Clamp01(1f - r * 3.2f);
                    a = Mathf.Clamp01(Mathf.Max(Mathf.Max(crossH, crossV), Mathf.Max(Mathf.Max(diag1, diag2), core)));

                    cols[y * size + x] = a > 0.06f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }

            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildGlintSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) / half;
                    float dy = Mathf.Abs(y - half) / half;
                    // Sharp 4-point pixel sparkle diamond
                    float star = Mathf.Min(dx, dy) * 3.8f + Mathf.Max(dx, dy);
                    float a = star <= 1.0f ? Mathf.Clamp01(1.15f - star) : 0f;
                    cols[y * size + x] = a > 0.1f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }

            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 24f);
        }
    }

    internal sealed class CombatDrawGlintRunner : MonoBehaviour
    {
        private SpriteRenderer _starSr;
        private Transform[] _dots;
        private SpriteRenderer[] _dotSrs;
        private Vector2[] _vels;
        private float _elapsed;
        private const float Duration = 0.24f;

        public void Init(Vector2 dir, Sprite glintSp, Material mat)
        {
            GameObject starGo = new GameObject("BladeGlintStar");
            starGo.transform.SetParent(transform, false);
            _starSr = starGo.AddComponent<SpriteRenderer>();
            _starSr.sprite = glintSp;
            _starSr.sharedMaterial = mat;
            _starSr.sortingLayerName = "AtmosphereFX";
            _starSr.sortingOrder = 16;
            _starSr.color = new Color(1.0f, 0.97f, 0.80f, 1f);

            const int count = 4;
            _dots = new Transform[count];
            _dotSrs = new SpriteRenderer[count];
            _vels = new Vector2[count];
            Vector2 d = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;

            for (int i = 0; i < count; i++)
            {
                GameObject dotGo = new GameObject($"GlintDot_{i}");
                dotGo.transform.SetParent(transform, false);
                SpriteRenderer sr = dotGo.AddComponent<SpriteRenderer>();
                sr.sprite = glintSp;
                sr.sharedMaterial = mat;
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = 15;
                sr.color = (i % 2 == 0) ? new Color(0.52f, 0.98f, 0.98f, 1f) : new Color(1.0f, 0.88f, 0.48f, 1f);
                dotGo.transform.localScale = new Vector3(0.42f, 0.42f, 1f);

                _dots[i] = dotGo.transform;
                _dotSrs[i] = sr;
                float spread = (i - 1.5f) * 0.75f;
                Vector2 perp = new Vector2(-d.y, d.x);
                _vels[i] = (d * 1.15f + perp * spread + Vector2.up * 0.55f) * UnityEngine.Random.Range(0.7f, 1.3f);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / Duration);

            if (_starSr != null)
            {
                float s = t < 0.35f ? Mathf.Lerp(0.35f, 1.15f, t / 0.35f) : Mathf.Lerp(1.15f, 0.25f, (t - 0.35f) / 0.65f);
                _starSr.transform.localScale = new Vector3(s, s, 1f);
                _starSr.transform.Rotate(0f, 0f, 180f * dt);
                Color c = Color.Lerp(new Color(1f, 0.98f, 0.85f, 1f), new Color(0.48f, 0.96f, 0.98f, 1f), t);
                c.a = Mathf.Clamp01(1f - t * t);
                _starSr.color = c;
            }

            for (int i = 0; i < _dots.Length; i++)
            {
                if (_dots[i] == null) continue;
                _dots[i].localPosition += (Vector3)(_vels[i] * dt);
                Color dc = _dotSrs[i].color;
                dc.a = Mathf.Clamp01(1f - t);
                _dotSrs[i].color = dc;
            }

            if (_elapsed >= Duration) Destroy(gameObject);
        }
    }
}
